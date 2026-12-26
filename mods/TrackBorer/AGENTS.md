# Track Borer: guide for agents

The general rules are in `AGENTS.md` in the root of the repository. This file only has what is special about this mod.

- `src/Core/Jobs/LayingJob.cs` decides when to drive, lay and stop. `src/Core/UseCases/LayTrack.cs` is one piece of track, all
  or nothing. It runs in the simulation.
- `src/Game/Laying/BorerJobs.cs` runs outside of the simulation and has one `BorerRun` per engine, which connects both. They must
  not send anything in `OnTrackTried`, because that runs during a tick.
- `src/Game/World/BorerEngine.cs` creates the engine as a copy of the train engine, with the drill of the drill ship. Only this
  engine can lay track, and the RPC checks that again.
- `src/Game/Ui/CabinScreen.cs` builds the page in the cabin from copies of the parts of the screen. It finds them by name, and the
  game tests cannot check that: look at the screen after a game update.
- `src/Core/Jobs/StationTrip.cs` brakes at a station, `src/Game/World/StationFinder.cs` finds it. A trip is saved with the job,
  because the game would let the train drive backwards forever after loading.
- Jobs are saved in a hidden, save-locked mod setting. The game writes those into savegames but never reads them back, see
  `BorerSettings.LoadJobs`. The saved text has a version in front: keep reading the old ones after a release.
- "Front" of a track is the name of the game for the first of its two ends. It says nothing about the direction of the train.
- Never dig without `ISite.IsLoaded`: the game crashes if terrain is missing next to a change.
- Do not use `ChunkManager.generateNewChunksBasedOnPosition`, see `TerrainLoader.Load`.
