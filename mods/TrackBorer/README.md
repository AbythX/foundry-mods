# Track Borer

A mod for [FOUNDRY](https://store.steampowered.com/app/983870/). It adds a train engine with a drill, which digs its way
forward and lays track in front of itself. It takes the tracks from its cargo wagons and stores the rubble there.

**Status: not released.**

- **Tried in the game with the prototype on 2026-12-26:** up to 173 km/h without stutter. New track has power at once and
  floats, tunnels are clean, the rubble gets into the wagon, and the train stops at a building and when the wagon is full.
- **Tried with version 1 on 2026-12-26:** research and icon, building and driving the engine, laying track at 173 km/h, stopping
  on a panel that the screen in the cabin has replaced since then, and continuing after loading a savegame.
- **Not tried yet:** the wagon roles and the way to a station, water, ore, unexplored terrain, low speeds with the new engine, and the rest of the list below.

## How it works

1. The research **Track Borer** comes after Trains and costs 100 science packs I and II. It unlocks the engine, which is made
   of a train engine, 100 Steel Beams and 50 Advanced Machinery Parts. It uses 2,500 kW, like the Drill Ship.
2. Place the engine at the end of a straight, level track with power, with the drill to the open side. Couple cargo wagons behind it.
   The first one is for tracks, all others are for the rubble. A single wagon is used for both.
3. The screen in the cabin sets the distance, starts, stops and resumes, and shows how far the tracks and the space for rubble
   last. **Drive** switches to the normal controls of an engine, and **Lay track** back.
4. For every piece the mod checks the tracks, terrain, liquids, obstacles and the space for the rubble. Only if all of that is
   fine, it digs, stores the rubble and places the track. So it never leaves a half finished piece.
5. The train stops with a message when it is finished or cannot continue. Any other speed set in the cabin also stops the work.
6. **Go to station** drives back to the nearest train station on the same straight track. With one loading station per wagon, the
   first wagon gets new tracks and the others lose their rubble. **Resume** then returns to the end of the track. Loading stations
   have no filter, and that is why every wagon has one purpose (`src/Core/Cargo/WagonRoles.cs`).
7. A savegame remembers the job. A train that was working continues after loading, and one that had stopped can be resumed.

The mod settings change the speed from 5 to 173 km/h, the limit of the engine, used at the next start. 5 to 20 km/h looks more
realistic: the Drill Ship moves at 2 m/s, about 7 km/h. The faster the train is, the more track it keeps in front of it, so
that it can always brake (`src/Core/Jobs/WorkingSpeed.cs`).

Unexplored terrain is created in a strip of one chunk, or two if the track is close to the border of a chunk. The game crashes
if terrain is missing within two blocks of a change (read in the code, see `src/Game/World/TrackSite.cs`).

The model and the icon are put together from those of the game when it starts, so the mod contains no files of the game.

## Build

See the [README of the repository](../../README.md). Run the commands in this folder to build only this mod.

## Tests

| Command | Checks |
| --- | --- |
| `dotnet test --project tests/TrackBorer.Core.Tests` | The rules: when to drive, lay and stop, what happens to tracks and rubble, how it brakes at a station, the texts on the screen, and what is saved. Needs no game. |
| `dotnet test --project tests/TrackBorer.Game.Tests` | That the mod still fits the installed game. Run it after every game update. |

## Test in the game

**Use a copy of your save, in single player.** Search `Player.log` for `[TrackBorer]` afterwards, and for errors at the start.

Engine and research:

1. Is **Track Borer** in the research after Trains, with an orange icon with a drill? Is the help page there after the research?
2. Craft the engine. Look at the preview while placing it, and at the finished engine: is the drill in front of the cabin, and
   does it fit to the coupling, the track and the ground?
3. Drive it like a normal engine. Remove it: do you get the item back?
4. Does the screen in the cabin show the page of the Track Borer, and in a normal engine the usual controls? Does **Drive** switch
   to the usual controls and back? Is the button for the schedule gone, and does driving by hand work?

Laying track:

5. Do all texts and buttons fit, also with the screen enlarged by the key of the game?
6. Change the distance with the buttons. Do the numbers for tracks and rubble fit to the wagon?
7. Start on flat land. Does the drill spin only while it works? Does the train drive onto the new track without stopping?
8. Run into a hill at 5, 15 and 173 km/h. Is the tunnel dug close to the drill at low speed, and is the drive smooth?
9. Press Stop and then Resume. Does the train end at the distance of the first start?
10. Press the stop button of the game under **Drive** instead. Does the work stop too, with a message?
11. Fill the wagon almost completely and run into a hill. It should stop before digging. Unload it and resume.
12. Let it run towards water, a building and ore. It should stop in front of each.
13. Try it with the engine in the middle of a train or turned around. Is the message on the screen clear?

Station: build a train station beside the straight track behind the borer, and a loading station beside it for every wagon.

14. Use two wagons. Do the tracks come only from the first one, and does all rubble go into the second?
15. Press **Go to station**. Does the engine stop beside the station, and every wagon at its loading station?
16. Do the loading stations connect? Does the first wagon fill with tracks, and does the second get empty?
17. Press Resume. Does the train return to the end of the track and continue?
18. Press Stop on the way to the station. Does it stop? Save and load on the way: does it still reach the station?
19. Try it without a station, and with a station too close to the start of the track. Is the message clear?

Saving:

20. Save while the train works, and load. Does it continue, and end at the same place?
21. Save after a stop, load, and resume.
22. Load another world or start a new one afterwards. The job must not be there.
23. With a copy of the save: turn the mod off and load it. What happens to the engine?

Last:

24. Let it run towards unexplored terrain. Watch for a crash. Then walk there: is the terrain around the track complete?

## Known limits

- The drill is open at the back, so you can look through it from behind.
- Braking takes long: about 320 m at 173 km/h, so that much track is laid in front of the train. In 100 m it only gets to
  about 60 km/h. Both are calculated from the data of the engine.
- On the way to a station the train ignores signals and other trains, and it must be on the same straight track.
- Only single player, and only straight and level track. Diagonal track is not tried.
- Trees and small rocks on the way are removed and give nothing.
- The space for rubble on the screen is a guide: it counts with stone only, and different kinds of rubble need more slots.
- It is unknown what the game does with the engine if a savegame is loaded without the mod.
