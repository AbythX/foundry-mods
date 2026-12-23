# Deposit Digger

A mod for [FOUNDRY](https://store.steampowered.com/app/983870/). Click an ore patch or reservoir on the map
to mark the terrain around it for excavation. See [workshop/description.txt](workshop/description.txt) for the player documentation.

## Build

Requires the .NET SDK and an installed copy of the game. If the game is not in the default Steam folder,
create `Local.props` next to the project file (it is ignored by Git):

```xml
<Project>
  <PropertyGroup>
    <GameDir>X:\SteamLibrary\steamapps\common\FOUNDRY</GameDir>
  </PropertyGroup>
</Project>
```

| Command | Result |
| --- | --- |
| `dotnet build -c Release` | Compiles the mod |
| `dotnet build -c Release -t:Package` | Creates the Workshop files in `dist/DepositDigger` |
| `dotnet build -c Release -t:Install` | Packages the mod and copies it into the game's `Mods` folder |

The game loads mods only at startup.

## Game versions

The game loads the subfolder with the newest `version.txt` that is not newer than the game itself.
`MinGameVersion` and `VersionFolder` in the project file control this. Older game versions do not load the mod.

## Publishing

1. Install **FOUNDRY: Mod Kit** from the Tools section of the Steam library. It needs Unity 2022.3.51f1.
2. Close the game, run the `Package` target and start the Workshop Uploader from the Mod Kit.
3. Create the item. (The official guide does not describe updating an existing item.)
4. Copy the contents of `dist/DepositDigger` into the item's folder (**Browse Files**).
5. Fill in the description from `workshop/description.txt`, add `thumbnail.png` as preview, and submit.

Official guides: <https://modkit.foundry-game.com/>

## Do not change after release

- `identifier` in `modInfo.json`: the game would treat it as a different mod.
- The research identifier in `src/ExcavationResearch.cs`: players would lose the finished research.

## License

[MIT](LICENSE)
