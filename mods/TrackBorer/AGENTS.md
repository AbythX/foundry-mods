# Track Borer: guide for agents

The general rules are in `AGENTS.md` in the root of the repository. This file only has what is special about this mod.

- `src/Core/Jobs/LayingJob.cs` decides when to drive, lay and stop. `src/Core/UseCases/LayTrack.cs` is one piece of track, all
  or nothing. It runs in the simulation.
- `src/Game/Ui/BorerControl.cs` runs outside of the simulation and connects both. It must not send anything in
  `OnTrackTried`, because that runs during a tick.
- "Front" of a track is the name of the game for the first of its two ends. It says nothing about the direction of the train.
- Never dig without `ISite.IsLoaded`: the game crashes if terrain is missing next to a change.
- Do not use `ChunkManager.generateNewChunksBasedOnPosition`, see `TerrainLoader.Load`.
