# Backlog

## Copy the operating mode of blast furnaces

The mode is set by its own event (`BlastFurnaceSetModeEvent`). Open: can it be set before the construction is finished? If
not, the mod has to remember it until then.

## Try again when the space was blocked

If the space is blocked when the base is built, the mod shows the reason once. It could try again after the space is free.

## Reserve the space of the modules

The preview only reserves the base. If something stands in the way of the modules, the player only notices when the
construction does not start. The blueprint now contains the layout, so a warning or a larger preview is possible.
