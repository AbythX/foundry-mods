# Modular Building Blueprints: guide for agents

The general rules are in `AGENTS.md` in the root of the repository. This file only has what is special about this mod.

Modular Building Blueprints uses the full structure, but has no use cases, dialogs or `ModServices`: there is no panel, only a page in the help of the game (`src/Core/Help`), and
`src/Game/World/BlueprintLayouts.cs` connects the patches with the rules.

- Blueprints of the players contain the label in `BlueprintLayouts` and the bytes of `ModuleLayout`. Never change either in a
  way that breaks existing blueprints.
- `BlueprintEditor` depends on the native blueprint format. It must reject everything it does not know exactly.
- Layouts can come from other players through shared blueprints, and the game does not check them. Always use
  `ModuleLayout.CheckFor` before sending one.
- `modType` is `Client`: the mod changes the world only by sending an event of the game, once, from the player whose drone
  built the base. Check this again before adding anything else that changes the world.
