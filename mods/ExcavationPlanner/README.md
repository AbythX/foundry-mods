# Excavation Planner

A mod for [FOUNDRY](https://store.steampowered.com/app/983870/). Click an ore patch, reservoir or ore vein on the map
to mark the terrain around it for excavation, or to delete it. Or select chunks and level them down to a baseline height.
See [workshop/description.txt](workshop/description.txt) for the player documentation.

## Build

See the [README of the repository](../../README.md). Run the commands in this folder to build only this mod.

## Code structure

The code follows the idea of clean architecture: the rules do not know the game, and the game code only translates.
`Game` depends on `Core`, never the other way around, and the core project fails to compile otherwise. A game update should
only require changes in `src/Game`.

| Folder | Content |
| --- | --- |
| `src/Core` | All rules and texts. Uses no game, Unity or Harmony types. |
| `src/Core/UseCases` | What the player can do with the mod, one class per use case. Start reading here. |
| `src/Core/Dialogs` | State and texts of the popup and the area panel. They call the use cases. `HelpText` explains every option, in the panels and in the mod settings, `HelpPageText` is the page in the help of the game. |
| `src/Core/Terrain` | Blocks, chunks and fast scans of the terrain |
| `src/Core/Liquids` | Where walls are needed, and where liquid can flow in |
| `src/Core/Deposits` | Ore patches, reservoirs and ore veins: pit size and remembered marks |
| `src/Core/Areas` | Selected chunks and what is above the baseline |
| `src/Core/Shared` | What the core needs from the game (`IGame`, `ISettings`) |
| `src/Game` | Adapters for the game. `ModServices` creates the implementations of the interfaces. |
| `src/Game/Patches` | Harmony patches. They only pass calls on. |
| `src/Game/Ui` | Panels and mouse input on the map, connected by `MapUi`. `UiBuilder` uses the UI prefabs of the game. |
| `src/Game/World` | Reads the world, places marks, stores settings, and adds the research and the help page |
| `src/Game/Deletion` | Deletes terrain and liquids for all players |

### Use cases

| Use case | Deposit | Selected chunks |
| --- | --- | --- |
| Select the chunks to work on | | `SelectArea` |
| See what would be dug, before anything changes | `PlanPit` | `PlanArea` |
| Mark it for drones and ships | `MarkPit` | `MarkArea` |
| Remove the marks | `UnmarkPit` | `UnmarkArea` |
| Harvest trees and rocks above the baseline | | `HarvestArea` |
| Delete the terrain right away | `DeletePit` | `DeleteArea` |

### Rules for changes

- A new action of the player gets its own class in `src/Core/UseCases` and a row in the table above. Rules about when
  it is allowed belong there, texts and clicks belong in the dialogs. Use cases do not know the dialogs.
- Code style is in `.editorconfig` (the .NET defaults). Violations such as missing curly brackets fail the build.
  `dotnet format ExcavationPlanner.csproj --severity error` fixes most of them.
- Code that Unity or Harmony calls must not throw: use `Safely.Run`. Log with `ModLog`, never with `Debug.LogError`, because the game sends
  logged errors, including the savegame, to its developers.
- Everything that changes the world goes through lockstep events or RPCs, and must only depend on the synced game state.
- Never change blocks or liquids in chunks next to unexplored terrain: the game crashes. `WorldEdge` finds them. Check it in
  the RPC too.
- Do not ask the game for every single block. `BlockTypes` remembers the answers, `BlockSpans` reads eight blocks at a time.

## Tests

| Command | Checks | Needs the game |
| --- | --- | --- |
| `dotnet test --project tests/ExcavationPlanner.Core.Tests` | The rules in `src/Core`. Also runs on GitHub for every push. | No |
| `dotnet test --project tests/ExcavationPlanner.Game.Tests` | Patched methods, private fields and constants still exist in the installed game | Yes |

Run the game tests after every game update. They do not start the game, so check these by hand before a release:

1. Open the map and click an ore patch, a reservoir, an ore vein and one of its drill points. The popup opens and all buttons work.
2. Mark, then unmark, up to the surface and with a fixed height. "Use my height" sets the height the compass shows, and
   switching between both keeps it. Type a height: no keyboard shortcuts react, Enter does not open the chat, and Mark uses it right away.
3. Mark, reduce the blocks around the deposit, then unmark. No marks are left.
   Mark again and reload the savegame: the popup no longer mentions a larger area.
4. Click a panel on the map that covers a marker, for example the layers. The popup stays closed. Both panels look like the
   game's own: next to the map, with a close icon at the top right. Escape closes the panel first, then the map. No text is cut off,
   also with several warnings and with the waypoint list open.
5. The research appears after Construction Industry and unlocks the popup. It also shows a notification and unlocks the page
   "Excavation Planner" under General in the help of the game. In a savegame where it is already finished, the page is there after loading.
6. Delete (use a copy of the savegame): with "Allow deleting" off in the mod settings, the button and its checkboxes are hidden. With it on, nothing happens before the second click, also with many fast clicks. After it, the button shows the progress and stays locked until it is done, also if you select other chunks or change something meanwhile. Mark does the same. "Cancel" only shows while something runs, and stops it, also after changing something or opening another deposit. Unmark is not cancelled. Ore, veins and buildings stay, trees do not float.
7. Ore vein: the pit reaches the bottom of the world. Without the Mining Force for deep rock, the popup warns about it.
8. Delete with liquids: a pond inside the pit disappears, also above the ground. Without the checkbox it stays.
9. Walls: a pit at the edge of a lake stays dry, also with a fixed height below the lake. A machine in the way stays intact.
   Delete the terrain first, then turn on liquids and walls and delete again: the walls are visible right away.
10. Select area: the button only appears after the research, with the other buttons at the bottom right of the map, and also closes the panel. Drag, Ctrl + drag and click select the chunks under
    the cursor at every zoom level. The highlight follows the map, and dragging or clicking the panel selects nothing.
11. Area marks: the baseline starts at the ground below the player and stays, everything above is marked. Unmark removes all of it,
    also right after Mark. A large area causes no long freeze, and Mark counts up to 100%, also after closing and opening the map. Buildings above the baseline and unloaded chunks cause warnings.
12. Area delete (use a copy of the savegame): only visible with "Allow deleting". Terrain disappears chunk by chunk, no trees float,
    also in chunks far away. Lakes across several chunks disappear at once, with walls only around the area, not inside it.
    Trees and rocks above the baseline disappear too, also in chunks without anything to dig.
13. Harvest (use a copy of the savegame): in a forest whose ground is below the baseline, the panel counts the trees and rocks that reach
    above it. After the second click they disappear, also far away, and the items are in the inventory. Lower ones stay. With a full
    inventory it stops with a warning, and goes on after making room. Cancel stops it.
14. Close the panel: dragging moves the map again, and deposits can be clicked.
15. Mark a large area, then unmark a deposit inside it right away. No marks are left around the deposit.
16. Leave the world and load another one: the popup and the area panel work, and nothing is selected.
17. Edge of the explored map (use a copy of the savegame): select chunks next to unexplored terrain, also one that only touches it at a corner. The panel warns about
    them, and Delete and Harvest skip them without a crash, with and without liquids and walls.
18. Multiplayer: marks, harvested trees, deleted terrain, deleted liquids and walls appear for all players, without a desync.

## Game versions

The game loads the subfolder with the newest `version.txt` that is not newer than the game itself.
`MinGameVersion` and `VersionFolder` in `Directory.Build.props` control this, or in the project file for only this mod. Going by the code of the game, older versions do not load the mod (not tested).

The players see the tested versions at the top of `workshop/description.txt`. Add a version there only after the game tests
and the checklist above passed on it, and update the description on the Workshop too.

## Publishing

1. Install **FOUNDRY: Mod Kit** from the Tools section of the Steam library. It needs Unity 2022.3.51f1.
2. Close the game, run the `Package` target and start the Workshop Uploader from the Mod Kit.
3. Create the item. (The official guide does not describe updating an existing item.)
4. Copy the contents of `dist/ExcavationPlanner` in the root of the repository into the item's folder (**Browse Files**).
5. Fill in the description from `workshop/description.txt`, add `thumbnail.png` as preview, and submit.

The description has to keep the link to the repository, so that players find the code and can report problems.

Official guides: <https://modkit.foundry-game.com/>

## Do not change after release

- `identifier` in `modInfo.json`: the game would treat it as a different mod.
- The class name and the identifiers in `src/Game/World/PitSettings.cs`: players would lose their settings.
- The research identifier in `src/Game/World/ExcavationResearch.cs`: players would lose the finished research.
- The identifier of the help page in `src/Game/World/ExcavationHelp.cs`: the page would be unread again.

## License

[MIT](../../LICENSE)
