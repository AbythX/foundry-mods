# Guide for agents

How our FOUNDRY mods are structured. Read this before you change code, then `README.md` for the build commands,
and `AGENTS.md` and `README.md` in the folder of the mod for its own rules.

## Repository

| Path | Content |
| --- | --- |
| `mods/<Mod>` | One mod: project file with its version, `modInfo.json`, code, tests, Workshop files, README and backlog |
| `shared/src/Game` | Code for all mods that uses the game, such as `Safely`, `ModLog`, `HelpPage` and `ResearchNode` |
| `shared/tests` | Helpers for the game tests of all mods |
| `.github` | Core tests on GitHub, and the form for reporting problems |
| `Directory.Build.props`, `Directory.Build.targets` | Build settings, game version, references, `Package` and `Install` for all mods |

The paths below, such as `src/Core`, are inside the folder of a mod.

### Shared code

- It is compiled into every mod, so each mod still is one DLL. Do not make it a DLL of its own: the game loads the files of
  every mod separately, so several versions of it could be loaded at once.
- Move code there when a second mod needs it, not before.
- No Harmony patches, RPCs, settings or research in it. They would exist once per mod.
- It must not know a mod. A change there affects all mods, so build and test all of them.

## Architecture

The rules do not know the game, and the game code only translates. A game update should only require changes in
`src/Game`.

```
Harmony patch / Unity UI  ->  dialog  ->  use case  ->  rules
        src/Game                         src/Core
                                            |
                              interfaces (src/Core/Shared)
                                            ^
                              implemented by src/Game/World
```

- `Game` depends on `Core`, never the other way around.
- `Core` uses no game, Unity or Harmony types. What it needs from the game goes through a small interface in `Core`.
- Use cases do not know the dialogs. Dialogs hold state and texts, and call the use cases.
- Patches decide nothing. They pass the call on, or return the answer of a rule.

### Where code goes

| Folder | Content |
| --- | --- |
| `src/Core/UseCases` | One class per action of the player, with an `Execute` method. Includes when the action is allowed. |
| `src/Core/Dialogs` | State and texts of panels |
| `src/Core/<Topic>` | Rules and data, named after what they are about, such as `Terrain`. No `Helpers` or `Utils`. |
| `src/Core/Shared` | Interfaces to the game |
| `src/Game/Patches` | Harmony patches, one class per patched method, in a file named `*Patch.cs` |
| `src/Game/Ui` | Unity panels and input |
| `src/Game/World` | Implementations of the interfaces: read and change the world, store settings |
| `src/Game/ModServices.cs` | Creates the implementations |
| `tests/<Mod>.Core.Tests` | Tests of the rules, with fakes instead of the game |
| `tests/<Mod>.Game.Tests` | Checks that what the mod finds by name still exists in the installed game |

### Only as much structure as the mod needs

Create a folder when the first class for it exists, not before.

- **Only a patch with a simple check on game types:** the patch is enough. No `Core`, no interfaces.
- **A rule that can be described without the game** (calculations, limits, order of steps): put it in `src/Core`, with
  tests.
- **Settings, panels or several actions:** use the full structure above.

Do not add an interface, a layer or an option for something that might be needed later.

### Adding a feature

1. Write the rule or use case in `src/Core`, with tests against fakes.
2. If it needs something new from the game, extend the interface, the fake and the adapter.
3. Connect it in `src/Game`: patch, panel or input.
4. If it finds a method, field or prefab by name, cover that in the game tests.
5. Update `README.md`, including the steps to check by hand, and the texts for players.

## Rules for game code

- Code that Unity or Harmony calls must not throw, because that can break the game. Use `Safely.Run`. In a patch that
  runs very often, catch the exception and stop after the first failure.
- Log with `ModLog`, which adds the name of the mod. Never use `Debug.LogError`: the game sends logged errors, including the
  savegame, to its developers.
- Unity calls methods of a `MonoBehaviour` by name, such as `Start` or `Reset`. Never give one of these parameters: that logs an
  error, with the same result.
- Everything that changes the world goes through lockstep events or RPCs. An RPC runs for every player, so it must only
  depend on the synced game state, never on local settings, the camera or the UI. Check the conditions in the RPC again.
- Never change blocks or liquids in chunks next to unexplored terrain: the game crashes.
- Calls into the game are slow when made for every block. Read in bulk and remember answers.
- Use `nameof` for patched methods where they are accessible. Private names are strings, so they need a game test.
- Do not guess how the game behaves. Look it up in the installed game, and say what was only read in the code and what
  was tried in the game. Never commit decompiled game code.

## Code style

- `.editorconfig` holds the style, and violations fail the build.
- Namespaces match the folders, without `mods` and `src`. Shared code is in `FoundryMods.Shared`. Classes are `internal` unless the game needs them public, and `sealed` or `static` where possible.
- Comments explain why, especially quirks of the game. They do not repeat the code.
- Code, comments, documentation and commit messages are in simple English.

## Build and versions

- The code is C# 15, and the tests run on .NET 11. The mods must stay on `netstandard2.1`, because the game loads them in Unity.
  Only use language features that need no newer runtime: some compile, but could fail in the game.
- The mod and its core target `netstandard2.1`. `src/Core` is a project of its own without game references, so it does not
  compile if game types get into it. Only the core tests reference it.
- The mod compiles the files of `src/Core` into its own DLL. Do not replace that with a project reference: it would add a
  second DLL to the mod. The files are hidden in the mod project, so the IDE shows them only in `<Mod>.Core`.
- Paths of one computer belong in `Local.props`, which is not in Git.
- The name of a project decides how it is built: `<Mod>`, `<Mod>.Core`, `<Mod>.Core.Tests` or `<Mod>.Game.Tests`. A new mod also
  needs entries in `FoundryMods.slnx`, `.github/workflows/tests.yml` and `.github/ISSUE_TEMPLATE/bug_report.yml`.
- `workshop/description.txt` of every mod must link to this repository, so that players find the code.
- `MinGameVersion` and `VersionFolder` control which game versions load the build. The values for all mods are in
  `Directory.Build.props`, and a mod can set its own in its project file.
- Every mod has its own version and is released on its own. Tags look like `excavation-planner/v0.3.0`.
- Every name that the game shares between all mods starts with the author, so that it cannot clash with another mod: `abythx_`
  for the `identifier` in `modInfo.json`, research, help pages and labels in blueprints, and `AbythX` for classes with RPCs. The
  game finds RPCs without the namespace, and logs an error for duplicates.
- Never change these names after a release, nor the identifiers of settings. Players would lose their data. The game tests
  check them.

## Before you are done

- The Release build and the core tests pass. Run the game tests too if you changed `src/Game`.
- The tests do not start the game. Say clearly what was not checked in the game, and list the steps to check it.
- `-t:Install` copies the mod into the installed game. Close the game first.
- Ideas that are not part of the task go into the `BACKLOG.md` of the mod, not into the code.
