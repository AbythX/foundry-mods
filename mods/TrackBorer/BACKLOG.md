# Backlog

## Version 1

Agreed on 2026-12-26:

- **Vehicle:** a train engine of its own with a drill at the front, which reaches over the end of the track. First built from models
  of the game (engine, and the drill of the rail miner or drill ship), later maybe with an own model.
- **Tracks and rubble:** in normal cargo wagons. The train stops when they are full.
- **Route:** tunnels and open land, straight and level. Track over dips floats.
- **Research:** its own after Trains, and a high use of power. Suggested: 100 each of science packs I and II, and 2,500 kW like the drill ship.
- **Panel:** set the distance, start, stop and resume. It replaces the key of the prototype.

## Multiplayer

The RPC checks if the terrain is loaded, and that can differ between players. The host also has to be the one who drives the
train and creates terrain. `BorerControl` refuses to start in multiplayer until this is solved.

## Later ideas

- Fill dips with the rubble instead of letting the track float.
- Follow a planned route of ghost tracks, with curves and slopes.
- Drive to a station to unload, and continue afterwards.
- Continue a job after loading a savegame.
