# Excavation Planner

A mod for [FOUNDRY](https://store.steampowered.com/app/983870/). Click an ore patch, reservoir or ore vein on the map
to mark the terrain around it for excavation, or to delete it. Or select chunks and level them down to a baseline height.
See [workshop/description.txt](workshop/description.txt) for the player documentation.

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
| `dotnet build -c Release -t:Package` | Creates the Workshop files in `dist/ExcavationPlanner` |
| `dotnet build -c Release -t:Install` | Packages the mod and copies it into the game's `Mods` folder |

The game loads mods only at startup.

## Code structure

| Folder | Content |
| --- | --- |
| `src/Core` | All rules: pit size, terrain scan, popup state and texts. Uses no game, Unity or Harmony types. |
| `src/Game` | Adapters: Harmony patches, popup view, and the implementations of the interfaces in `src/Core/Ports.cs` |

`Game` depends on `Core`, never the other way around. A game update should only require changes in `src/Game`.

## Tests

| Command | Checks | Needs the game |
| --- | --- | --- |
| `dotnet test tests/ExcavationPlanner.Core.Tests` | The rules in `src/Core` | No |
| `dotnet test tests/ExcavationPlanner.Game.Tests` | Patched methods, private fields and constants still exist in the installed game | Yes |

Run the game tests after every game update. They do not start the game, so check these by hand before a release:

1. Open the map and click an ore patch, a reservoir, an ore vein and one of its drill points. The popup opens and all buttons work.
2. Mark, then unmark, up to the surface and with a fixed height.
3. Mark, reduce the blocks around the deposit, then unmark. No marks are left.
   Mark again and reload the savegame: the popup no longer mentions a larger area.
4. Click a map panel that covers a marker. The popup stays closed.
5. The research appears after Construction Industry and unlocks the popup.
6. Delete (use a copy of the savegame): with "Allow deleting" off in the mod settings, the button and its checkboxes are hidden. With it on, nothing happens before the second click. Ore, veins and buildings stay, trees do not float.
7. Ore vein: the pit reaches the bottom of the world. Without the mining level for deep rock, the popup warns about it.
8. Delete with liquids: a pond inside the pit disappears, also above the ground. Without the checkbox it stays.
9. Walls: a pit at the edge of a lake stays dry, also with a fixed height below the lake. A machine in the way stays intact.
10. Select area: the button only appears after the research and covers nothing. Drag, Ctrl + drag and click select the chunks under
    the cursor at every zoom level. The highlight follows the map, and dragging or clicking the panel selects nothing.
11. Area marks: the baseline starts at the ground below the player and stays, everything above is marked. Unmark removes all of it,
    also right after Mark. A large area causes no long freeze. Buildings above the baseline and unloaded chunks cause warnings.
12. Area delete (use a copy of the savegame): only visible with "Allow deleting". Terrain disappears chunk by chunk, no trees float,
    also in chunks far away. Lakes across several chunks disappear at once, with walls only around the area, not inside it.
13. Close the panel: dragging moves the map again, and deposits can be clicked.
14. Multiplayer: marks, deleted terrain, deleted liquids and walls appear for all players, without a desync.

## Game versions

The game loads the subfolder with the newest `version.txt` that is not newer than the game itself.
`MinGameVersion` and `VersionFolder` in the project file control this. Older game versions do not load the mod.

## Publishing

1. Install **FOUNDRY: Mod Kit** from the Tools section of the Steam library. It needs Unity 2022.3.51f1.
2. Close the game, run the `Package` target and start the Workshop Uploader from the Mod Kit.
3. Create the item. (The official guide does not describe updating an existing item.)
4. Copy the contents of `dist/ExcavationPlanner` into the item's folder (**Browse Files**).
5. Fill in the description from `workshop/description.txt`, add `thumbnail.png` as preview, and submit.

Official guides: <https://modkit.foundry-game.com/>

## Do not change after release

- `identifier` in `modInfo.json`: the game would treat it as a different mod.
- The class and field names in `src/Game/PitSettings.cs`: players would lose their settings.
- The research identifier in `src/Game/ExcavationResearch.cs`: players would lose the finished research.

## License

[MIT](LICENSE)
