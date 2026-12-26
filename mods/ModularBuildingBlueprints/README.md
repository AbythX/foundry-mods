# Modular Building Blueprints

A mod for [FOUNDRY](https://store.steampowered.com/app/983870/). Blueprints can include modular buildings, such as blast
furnaces, hot air stoves and fluid tanks, with the configuration of their modules.

See [workshop/description.txt](workshop/description.txt) for the player documentation and [BACKLOG.md](BACKLOG.md) for
ideas.

**Status: copying modular buildings with their modules was tested in the game, also rotated. Not every step under
"Test in the game" was checked yet.**

## How it works

1. When the player confirms a copy, the mod reads the modules of every selected base.
2. The game creates the blueprint. The mod adds the modules to it as custom data, the way the game stores settings of other
   buildings. Going by the code, the library, exports, pasted ghosts and savegames then keep them.
3. When a drone of the player has built the base, the mod sends the same event as the button "Start Construction". It waits
   for the end of the tick, because the game deletes events that are added during a tick.

The game has no function to add custom data, so `BlueprintEditor` changes the serialized blueprint. The format was read from
the native code. If it is not exactly as expected, the blueprint stays as it is and only has the bases.

## Build

See the [README of the repository](../../README.md). Run the commands in this folder to build only this mod.

## Tests

| Command | Checks |
| --- | --- |
| `dotnet test --project tests/ModularBuildingBlueprints.Core.Tests` | The rules: changing a blueprint, and storing and checking modules. Needs no game. |
| `dotnet test --project tests/ModularBuildingBlueprints.Game.Tests` | That the mod still fits the installed game. Run it after every game update. |

Neither starts the game. They cannot check that the game accepts a changed blueprint.

## Test in the game

Use a copy of your save.

1. Select a finished blast furnace with the blueprint tool and confirm the copy. Only the base is highlighted and shown.
2. Paste it on free foundations with room for the modules, once unrotated and once rotated. After a drone has built the
   base, the construction of the modules should start on its own, with the same layout.
3. Save the blueprint to the library, restart the game and paste it again.
4. Paste it, then save and load the game before the drones have built the base.
5. Paste it where something blocks the modules. The base should be built, a message shows the reason, and the
   base can be configured by hand.
6. Paste it exactly over the finished furnace. The furnace must not change.
7. Repeat the copy with a hot air stove and a fluid tank, and with a base that has no modules.
8. Open the help of the game. The page "Modular Building Blueprints" is under General and is not marked as unread.
9. Search `Player.log` for `[ModularBuildingBlueprints]`. There should be no warnings.

Not tested yet: the other modular buildings, and multiplayer. Going by the code of the game, everything the mod sends is an
event of the game, so only the player who copies and builds should need the mod. If the drone of a player without the mod
builds the base, the modules must be configured by hand.

## Known limits

- The preview reserves only the space of the base. Leave room for the modules.
- If the space is blocked, the construction does not start. The mod shows the reason, but does not try again.
- The operating mode of a blast furnace is not copied.
- Blueprints made with a test build from before 2026-12-26 only have the base, because the label of the stored modules was
  renamed before the release. Copy the building again.

## Publishing

1. Close the game and run the `Package` target.
2. Create the item with the Workshop Uploader of **FOUNDRY: Mod Kit**, and copy the contents of `dist/ModularBuildingBlueprints` in the root of the repository
   into its folder.
3. Use `workshop/description.txt` as description and `thumbnail.png` as preview. Keep the link to the repository, so that
   players find the code and can report problems.

Do not change these after the release: `identifier` in `modInfo.json`, because the game would treat it as a different mod, the
label in `BlueprintLayouts`, because existing blueprints would lose their modules, and the identifier of the help page in
`ContentPatch`.
`python tools/make_thumbnail.py` draws the thumbnail again.

## License

[MIT](../../LICENSE)
