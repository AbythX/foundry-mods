using System;

using TrackBorer.Core.Shared;

namespace TrackBorer.Game.World;

internal sealed class WagonAdapter(ulong inventoryId) : IWagon
{
    public int Count(ulong item) => ToInt(InventoryManager.inventoryManager_countByItemTemplateById(inventoryId, item, IOBool.iofalse));

    public int GetSpace(ulong item) =>
        ToInt(InventoryManager.inventoryManager_getCapacityForItemTemplate(inventoryId, item, IOBool.iofalse));

    /// <summary>Asks for the space first, because it is unknown if the game adds a part of them.</summary>
    public bool TryAdd(ulong item, int count) => count <= GetSpace(item)
        && InventoryManager.inventoryManager_tryAddItemAtAnyPosition(inventoryId, item, (uint)count, IOBool.iofalse) == IOBool.iotrue;

    public bool TryRemove(ulong item, int count) => count <= Count(item)
        && InventoryManager.inventoryManager_tryRemoveItem(inventoryId, item, (uint)count, IOBool.iofalse) == IOBool.iotrue;

    private static int ToInt(uint value) => (int)Math.Min(value, int.MaxValue);
}
