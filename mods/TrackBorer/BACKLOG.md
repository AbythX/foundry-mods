# Backlog

## Before the release

- Do the steps under "Test in the game" in [README.md](README.md), and fix what they find.
- A better model: the drill of the drill ship is open at the back, and it shows on the engine.
- Pictures for the Workshop page: the engine at work, a tunnel, and the screen in the cabin.

## Automatic supply trips

Next step after **Go to station** works in the game: when the tracks run out or the wagons are full, drive to the station, wait until
the wagons are empty or full, return at a higher speed than for laying track, and continue. With a switch on the screen.

## Multiplayer

The RPC checks if the terrain is loaded, and that can differ between players. The host also has to be the one who drives the
train and creates terrain. `BorerJobs` refuses to start in multiplayer until this is solved.

## Later ideas

- Fill dips with the rubble instead of letting the track float.
- Follow a planned route of ghost tracks, with curves and slopes.
- Drive to any station in the network with the autopilot. It only drives forward, so a dead end needs a second engine.
- Sound and dust for the drill.
- Start and stop from the train info on the map too.
