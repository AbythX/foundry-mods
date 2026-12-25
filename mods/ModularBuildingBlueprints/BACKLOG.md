# Backlog

## Copy the module configuration

Only the base is copied today, and the player configures every copy by hand. Looked at on 2026-12-25 for game version
0.6.0.29665. Everything here was only read in the code, nothing was tried in the game.

What helps:

- The layout is a list of modules: number, type, parent module and attachment point. The game can read it from a finished
  building (`modularEntityBase_getTotalModuleCount`, `modularEntityBase_getModuleDataForModuleId`).
- The button "Start Construction" sends the whole layout in one event (`SetModularEntityConstructionStateDataEvent`).
  The mod can send the same event. It is part of the game, so other players should not need the mod.
- `modularEntityBase_validateStartConstruction` tells why construction cannot start, for example because the space is
  blocked. It checks the layout stored in the building, so it does not check a new layout before it is sent.

What does not help:

- `BuildEntityEvent` can configure a new building, but only for types that are fixed in its code. Modular buildings are
  not among them.
- The native code writes the settings into a blueprint. We found no function to add own data to it.

| Option | Player | Effort and risk |
| --- | --- | --- |
| **A. Copy and paste the configuration** | Copies it from a finished building and pastes it onto a base with a key | Smallest. One event, nothing to store. Works for bases from the library too. |
| **B. Automatic after pasting a blueprint** | Does nothing | Larger. Remember the layout for every pasted position until the drones have built the base. Lost when the world is reloaded, unless it is stored. |
| **C. Stored in the blueprint library** | Does nothing, also after a restart | Largest. Needs an own file next to the library, or text in the description of the blueprint. |

Recommended: A first. B and C need the same code to read and send a layout, so nothing is wasted.

Open, to try in the game before building any of it:

- Does construction start when the event is sent right after the base was built?
- What happens if a layout is sent that does not fit, is not researched yet, or has no space? The event does not check it
  in the managed code.
- The operating mode of a blast furnace is set by a different event (`BlastFurnaceSetModeEvent`). Can it be set before the
  construction is finished?

## Reserve the space of the modules

The preview only reserves the base. If something stands in the way of the modules, the player only notices when starting the
construction. A warning would need the layout, so this comes after the topic above.
