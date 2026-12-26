using System.Collections.Generic;

using ExcavationPlanner.Core.Terrain;

namespace ExcavationPlanner.Game.World;

/// <summary>Finds buildings, trees and rocks, also those too far away to be displayed.</summary>
internal static class EntityQuery
{
    /// <summary>Returns the entity IDs of trees and rocks.</summary>
    public static List<ulong> FindDecor(BlockBox box) => FindAll(box).FindAll(entityId => IsDecor(entityId) == true);

    /// <summary>True if there is anything else than trees and rocks. Stops at the first one.</summary>
    public static bool HasBuildings(BlockBox box) => FindAll(box).Exists(entityId => IsDecor(entityId) == false);

    private static unsafe List<ulong> FindAll(BlockBox box)
    {
        var area = new AABB3D(box.Min.X, box.Min.Y, box.Min.Z, box.SizeX, box.SizeY, box.SizeZ);
        ulong* results = StreamingSystem.buildingManager_queryAABB3D(area, out int count);

        // Copied first, because the game owns the buffer.
        List<ulong> entityIds = [with(capacity: count)];
        for (int i = 0; i < count; i++)
        {
            entityIds.Add(results[i]);
        }

        return entityIds;
    }

    /// <summary>Returns null if the entity is unknown.</summary>
    public static bool? IsDecor(ulong entityId)
    {
        BuildableEntity.BuildableEntityGeneralData data = default;
        if (BuildingManager.buildingManager_getBuildableEntityGeneralData(entityId, ref data) == IOBool.iofalse)
        {
            return null;
        }

        BuildableObjectTemplate template = ItemTemplateManager.getBuildableObjectTemplate(data.buildableObjectTemplateId);
        return template == null
            ? (bool?)null
            : template.type == BuildableObjectTemplate.BuildableObjectType.WorldDecorMineAble;
    }
}
