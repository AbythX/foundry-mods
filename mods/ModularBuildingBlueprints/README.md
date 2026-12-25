# Blueprint Modular Bases

A mod for [FOUNDRY](https://store.steampowered.com/app/983870/). Blueprints can include the base of modular buildings,
such as blast furnaces, hot air stoves and fluid tanks.

Only the base is copied. Configure the modules by hand after the base is built.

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
| `dotnet build -c Release -t:Package` | Creates the mod folder in `dist/BlueprintModularBases` |
| `dotnet build -c Release -t:Install` | Packages the mod and copies it into the game's `Mods` folder |

The game loads mods only at startup.

## Test in the game

Use a copy of your save.

1. Select a finished blast furnace with the blueprint tool. Only the base should be highlighted.
2. Confirm the copy. The preview should show the base.
3. Paste it on free foundations, once unrotated and once rotated, and let it be built.
4. Open the new base, configure the modules and start the construction.
5. Save the blueprint to the library, restart the game and paste it again.
6. Repeat the copy with a hot air stove and a fluid tank.

## Known limits

- The preview reserves only the space of the base. Leave room for the modules.
