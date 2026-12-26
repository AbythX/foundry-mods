# Track Borer

A mod for [FOUNDRY](https://store.steampowered.com/app/983870/). A train digs its way forward and lays track in front of
itself. It takes the tracks from its cargo wagons and stores the rubble there.

**Status: prototype.** It uses the normal train engine, and has no model, research or panel of its own. The plan for version 1
is in [BACKLOG.md](BACKLOG.md).

- **Tried in the game on 2026-12-26:** up to 173 km/h without stutter. New track has power at once and floats, tunnels are clean,
  the rubble gets into the wagon, and the train stops at a building and when the wagon is full.
- **Not tried:** water, ore, unexplored terrain, and saving and loading.

## How it works

1. `F11` starts the nearest engine within 30 m. It lays 25 pieces of track (100 m), or 250 pieces (1 km) if
   `Shift` is pressed too. The same key stops it.
2. The train drives at 15 km/h. The mod settings of the game change that from 5 to 173 km/h, the limit of the engine, used at the
   next start. 5 to 20 km/h looks more realistic: the Drill Ship of the game moves at 2 m/s, about 7 km/h. The faster the train
   is, the more track it keeps in front of it, so that it can always brake (`src/Core/Jobs/WorkingSpeed.cs`).
3. For every piece it checks the tracks, terrain, liquids, obstacles and the space for the rubble. Only if all of that is fine,
   it digs, stores the rubble and places the track. So it never leaves a half finished piece.
4. The train stops with a message when it is finished or cannot continue.

Unexplored terrain is created in a strip of one chunk, or two if the track is close to the border of a chunk. The game crashes
if terrain is missing within two blocks of a change (read in the code, see `src/Game/World/TrackSite.cs`).

## Build

See the [README of the repository](../../README.md). Run the commands in this folder to build only this mod.

## Tests

| Command | Checks |
| --- | --- |
| `dotnet test --project tests/TrackBorer.Core.Tests` | The rules: when to drive, lay and stop, and what happens to tracks and rubble. Needs no game. |
| `dotnet test --project tests/TrackBorer.Game.Tests` | That the mod still fits the installed game. Run it after every game update. |

## Test in the game

**Use a copy of your save, in single player.** Search `Player.log` for `[TrackBorer]` afterwards.

1. Build a straight, level and powered track. Place an engine at its end with the front to the open side, and couple a cargo
   wagon behind it. Put tracks into the wagon.
2. Open, flat land: press `F11` next to the engine. Does the train drive onto the new track without stopping?
3. Does the log say `train has power: True` until the end? It also shows the power of the last piece.
4. Let it run across a dip. Does the track float?
5. Let it run into a hill. Is the tunnel free, and is the rubble in the wagon? Are there blocks or trees left?
6. Fill the wagon almost completely and run into a hill. It should stop before digging. Unload it and start again.
7. Stop it in the middle with the key, and start again.
8. Let it run towards water, a building and ore. It should stop in front of each.
9. Only when the rest works: use `Shift+F11` towards unexplored terrain. Watch for a crash. Then walk there: is
   the terrain around the track complete?
10. Save and load, then drive the train back.

## Known limits

- Braking takes long: about 320 m at 173 km/h, so that much track is laid in front of the train. In 100 m it only gets to
  about 60 km/h. Both are calculated from the data of the engine.
- Only single player, and only straight and level track. Diagonal track is not tried.
- After loading a savegame, a running job is gone. The train may keep its last speed until you stop it.
- Trees and small rocks on the way are removed and give nothing.
- The mod cannot show how much track is left. Look into the wagon.
