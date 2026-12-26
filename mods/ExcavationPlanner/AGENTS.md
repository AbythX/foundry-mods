# Excavation Planner: guide for agents

The general rules are in `AGENTS.md` in the root of the repository. This file only has what is special about this mod.

Excavation Planner uses the full structure. The folders, use cases and extra rules are in `README.md` under
"Code structure". Start reading in `src/Core/UseCases`.

- The mod only clears terrain: it marks and deletes it, deletes liquids, and harvests trees and rocks. It gives no
  advice about buildings, pumps or production.
- Deleting is only possible with its own button, and only if "Allow deleting" is on in the mod settings. No other action
  may delete anything.
- Harvesting trees and rocks also has its own button, asks first, and gives the items to the player. Mark never does it,
  because the game has no marks for them.
- `src/Game/Deletion` holds the RPCs that delete terrain and liquids. `WorldEdge` finds chunks next to unexplored terrain.
