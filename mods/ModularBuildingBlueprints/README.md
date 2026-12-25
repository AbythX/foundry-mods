# Blueprint Modular Bases

A mod for [FOUNDRY](https://store.steampowered.com/app/983870/). Blueprints can include the base of modular buildings,
such as blast furnaces, hot air stoves and fluid tanks.

Only the base is copied. Configure the modules by hand after the base is built.
See [workshop/description.txt](workshop/description.txt) for the player documentation and [BACKLOG.md](BACKLOG.md) for
ideas, such as copying the configuration too.

**Status: prototype. All steps under "Test in the game" passed by hand on December 25, 2026.**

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
| `dotnet build -c Release -t:Package` | Creates the Workshop files in `dist/BlueprintModularBases` |
| `dotnet build -c Release -t:Install` | Packages the mod and copies it into the game's `Mods` folder |

The game loads mods only at startup.

## Tests

`dotnet test tests/BlueprintModularBases.Game.Tests` checks that the patched method still exists in the installed game, and
that all modular bases can be copied. Run it after every game update. It does not start the game.

## Test in the game

Use a copy of your save.

1. Select a finished blast furnace with the blueprint tool. Only the base should be highlighted.
2. Confirm the copy. The preview should show the base.
3. Paste it on free foundations, once unrotated and once rotated, and let it be built.
4. Open the new base, configure the modules and start the construction.
5. Save the blueprint to the library, restart the game and paste it again.
6. Repeat the copy with a hot air stove and a fluid tank.

Not tested yet: the other modular buildings, and multiplayer. Going by the code of the game, a server does not check for
client mods, and pasting uses an event of the game that contains the buildings. So only the player who copies should need
the mod.

## Known limits

- The preview reserves only the space of the base. Leave room for the modules.

## Publishing

1. Close the game and run the `Package` target.
2. Create the item with the Workshop Uploader of **FOUNDRY: Mod Kit**, and copy the contents of `dist/BlueprintModularBases`
   into its folder.
3. Use `workshop/description.txt` as description and `thumbnail.png` as preview.

Do not change `identifier` in `modInfo.json` after the release: the game would treat it as a different mod.
`python tools/make_thumbnail.py` draws the thumbnail again.

## License

[MIT](LICENSE)
