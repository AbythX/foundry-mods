# Guide for agents

How our FOUNDRY mods are structured. Read this before you change code, then `README.md` for the build commands and
what this mod does.

The part up to "This project" is the same in `foundry-excavation-planner` and `foundry-modular-building-blueprints`.
Change it in both.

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
| `src/Game/Safely.cs` | Runs code that must not throw |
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
- Never use `Debug.LogError`: the game sends logged errors, including the savegame, to its developers. Use
  `Debug.LogWarning` with the name of the mod in square brackets.
- Everything that changes the world goes through lockstep events or RPCs. An RPC runs for every player, so it must only
  depend on the synced game state, never on local settings, the camera or the UI. Check the conditions in the RPC again.
- Never change blocks or liquids in chunks next to unexplored terrain: the game crashes.
- Calls into the game are slow when made for every block. Read in bulk and remember answers.
- Use `nameof` for patched methods where they are accessible. Private names are strings, so they need a game test.
- Do not guess how the game behaves. Look it up in the installed game, and say what was only read in the code and what
  was tried in the game. Never commit decompiled game code.

## Code style

- `.editorconfig` holds the style, and violations fail the build. It is the same file in both projects, like
  `Directory.Build.props`, `.gitignore` and `.gitattributes`.
- Namespaces match the folders, without `src`. Classes are `internal` unless the game needs them public, and `sealed` or `static` where possible.
- Comments explain why, especially quirks of the game. They do not repeat the code.
- Code, comments, documentation and commit messages are in simple English.

## Build and versions

- The mod targets `netstandard2.1`. The core tests compile `src/Core` again for `net8.0` without game references, so they
  fail if game types get into it.
- Paths of one computer belong in `Local.props`, which is not in Git.
- `MinGameVersion` and `VersionFolder` in the project file control which game versions load the build.
- Never change after a release: `identifier` in `modInfo.json`, and the identifiers of settings and research. Players
  would lose their data.

## Before you are done

- The Release build and the core tests pass. Run the game tests too if you changed `src/Game`.
- The tests do not start the game. Say clearly what was not checked in the game, and list the steps to check it.
- `-t:Install` copies the mod into the installed game. Close the game first.
- Ideas that are not part of the task go into `BACKLOG.md`, not into the code.

## This project

Excavation Planner uses the full structure. The folders, use cases and extra rules are in `README.md` under
"Code structure". Start reading in `src/Core/UseCases`.

- The mod only marks and deletes terrain and liquids. It gives no advice about buildings, pumps or production.
- Deleting is only possible with its own button, and only if "Allow deleting" is on in the mod settings. No other action
  may delete anything.
- Harvesting trees and rocks also has its own button, asks first, and gives the items to the player. Mark never does it,
  because the game has no marks for them.
- `src/Game/Deletion` holds the RPCs that delete terrain and liquids. `WorldEdge` finds chunks next to unexplored terrain.
