# Backlog

## Remember marked areas across game restarts

Unmark also clears earlier, larger marks around the same deposit, but only until the world is loaded again
(`src/Core/Deposits/MarkMemory.cs`). After that, the player has to raise the settings to unmark a larger area.

A solution has to handle:

- **Backups and older savegames:** the memory must match the loaded savegame. Otherwise Unmark clears an area that was
  never marked in it, including marks made by hand.
- **Multiplayer:** marks are shared by all players, so the memory should be too. Only the host saves the game.
- **Safety:** an error in the mod must never stop the game from saving or loading, also after the mod was removed.

Options looked at so far (game version 0.6.0.29665):

- **Own file per player, keyed by world and deposit:** built and removed again. It does not know which savegame was
  loaded, and every player only has their own marks.
- **Savegame, through a game system with `IHasSystemSaveData`:** matches backups, and joining players receive the
  host's savegame. The game skips data of systems it does not know, so removing the mod looks safe. Open: whether mod types
  can be serialized, what happens if that fails while saving, and how to keep all players in sync after joining.

## Show only one side panel next to the map

The panels of the mod sit in the same row as the waypoint list and the train info of the game, and make the map smaller
while they are open (`src/Game/Ui/MapSidebar.cs`). The mod does not close the panels of the game. Calculated from the
layout of the game (version 0.6.0.29665), not tested in the game:

| Open next to the map | Width of the map |
| --- | --- |
| Nothing | 1260 |
| One panel (450 + 10 spacing) | 800 |
| Panel of the mod and waypoint list | 340 |

The map window scales with the height of the screen, so these proportions are the same at every resolution. With two
panels, little space is left to drag in Select area.

Idea: opening a panel of the mod closes those of the game, and the other way round. Keep the width of 450, because it
matches the game and the labels need the space.

Kept as it is for now. Worth doing if players report that the map gets too small.
