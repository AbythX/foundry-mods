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
