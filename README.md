# FOUNDRY mods

Mods for [FOUNDRY](https://store.steampowered.com/app/983870/).

| Mod | What it does |
| --- | --- |
| [Excavation Planner](mods/ExcavationPlanner/README.md) | Mark the terrain around ore patches, reservoirs and ore veins, or whole areas of the map, for excavation |
| [Modular Building Blueprints](mods/ModularBuildingBlueprints/README.md) | Blueprints can include modular buildings with the configuration of their modules |
| [Track Borer](mods/TrackBorer/README.md) | A train engine with a drill, which digs its way forward and lays track in front of itself |

Every mod has its own version and is published on its own. They share the build and the code in [shared](shared).
[AGENTS.md](AGENTS.md) explains the structure.

## Report a problem

Please use the [form for problems](https://github.com/AbythX/foundry-mods/issues/new/choose). It asks for what we need, and explains
where to find the log of the game.

## Build

Requires the .NET SDK 11 or newer, see `global.json`, and an installed copy of the game. If the game is not in the
default Steam folder, create `Local.props` next to this file (it is ignored by Git):

```xml
<Project>
  <PropertyGroup>
    <GameDir>X:\SteamLibrary\steamapps\common\FOUNDRY</GameDir>
  </PropertyGroup>
</Project>
```

Run the commands in this folder for all mods, or in the folder of a mod for only that one:

| Command | Result |
| --- | --- |
| `dotnet build -c Release` | Compiles |
| `dotnet build -c Release -t:Package` | Creates the Workshop files in `dist/<Mod>` in this folder |
| `dotnet build -c Release -t:Install` | Packages and copies into the game's `Mods` folder. Close the game first. |

The game loads mods only at startup.

## Tests

`dotnet test` in this folder runs all tests. The game tests (`<Mod>.Game.Tests`) need the installed game. The core tests
(`<Mod>.Core.Tests`) do not, and also run on GitHub for every push. None of them start the game, so every mod has a list of
steps to check by hand in its README.

## After a game update

1. Run all tests. The game tests show what no longer fits.
2. Fix `src/Game` of the mods, or `shared`.
3. If a build no longer works with older game versions, change `MinGameVersion` and `VersionFolder` in `Directory.Build.props`, or
   in the project file of a mod if only that one changes. The game loads the subfolder with the newest `version.txt` that
   is not newer than the game itself.
4. Go through the steps to check by hand, then release each mod.

## License

[MIT](LICENSE)
