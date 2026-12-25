using System.Collections.Generic;

using ModularBuildingBlueprints.Core.Modules;

using UnityEngine;

namespace ModularBuildingBlueprints.Game.World;

/// <summary>Finds the bases of modular buildings, reads their modules and starts their construction.</summary>
internal static class ModularBases
{
    /// <summary>The configured modules, also while they are still under construction.</summary>
    private const uint SavedLayout = 0;

    private const uint StartConstruction = 0;

    private const uint NoError = 0;
    private const uint AlreadyUnderConstruction = 3;

    public static bool IsCopyable(ulong entityId)
    {
        BuildableObjectTemplate template = TemplateOf(entityId, out _);
        return template != null
            && template.isModularBuilding
            && template.modularBuildingType == BuildableObjectTemplate.ModularBuildingType.Base
            && template.canBeCopiedByBlueprintController;
    }

    public static ModuleLayout ReadLayout(ulong entityId)
    {
        var modules = new Module[ModularBuildingManagerFrame.modularEntityBase_getTotalModuleCount(entityId, SavedLayout)];
        for (uint i = 0; i < modules.Length; i++)
        {
            ulong type = 0;
            uint parent = 0;
            uint attachmentPoint = 0;
            ModularBuildingManagerFrame.modularEntityBase_getModuleDataForModuleId(
                entityId, i + 1, ref type, ref parent, ref attachmentPoint, SavedLayout);
            modules[i] = i == 0 ? new Module(TemplateOf(entityId, out _).id, 0, 0) : new Module(type, parent, attachmentPoint);
        }

        return new ModuleLayout(modules);
    }

    /// <summary>Returns 0 if there is no such building.</summary>
    public static unsafe ulong FindAt(Vector3Int position, ulong templateId)
    {
        ulong* entities = StreamingSystem.buildingManager_queryAABB3D(
            new AABB3D(position.x, position.y, position.z, 1, 1, 1), out int count);
        for (int i = 0; i < count; i++)
        {
            ulong entityId = entities[i];
            BuildableObjectTemplate template = TemplateOf(entityId, out Vector3Int entityPosition);
            if (template != null && template.id == templateId && entityPosition == position)
            {
                return entityId;
            }
        }

        return 0;
    }

    /// <summary>Does the same as the button of the game. The event is synchronized, so other players do not need the mod.</summary>
    public static void Construct(ulong entityId, ModuleLayout layout)
    {
        var nodes = new List<SetModularEntityConstructionStateDataEvent.SerializedMBMFData>();
        for (int i = 0; i < layout.Modules.Count; i++)
        {
            Module module = layout.Modules[i];
            nodes.Add(new SetModularEntityConstructionStateDataEvent.SerializedMBMFData(
                (uint)i + 1, module.Type, module.Parent, module.AttachmentPoint));
        }

        GameRoot.addLockstepEvent(new SetModularEntityConstructionStateDataEvent(
            GameRoot.getClientUsernameHash(), StartConstruction, entityId, nodes));
    }

    /// <summary>
    /// Call this after the event was processed. The game ignores a layout it cannot build without telling anyone, but it
    /// keeps the layout and can still check it. Returns null if the construction has started.
    /// </summary>
    public static string WhyNotStarted(ulong entityId)
    {
        uint code = NoError;
        ModularBuildingManagerFrame.modularEntityBase_validateStartConstruction(entityId, ref code);
        return code switch
        {
            AlreadyUnderConstruction => null,
            2 => "the number of modules is not allowed",
            4 => "the space for the modules is blocked",
            5 => "the building is enabled",
            6 => "the modules would be outside of the buildable height",
            _ => "unknown reason " + code,
        };
    }

    private static BuildableObjectTemplate TemplateOf(ulong entityId, out Vector3Int position)
    {
        BuildableEntity.BuildableEntityGeneralData data = default;
        if (BuildingManager.buildingManager_getBuildableEntityGeneralData(entityId, ref data) == IOBool.iofalse)
        {
            position = default;
            return null;
        }

        position = data.pos;
        return ItemTemplateManager.getBuildableObjectTemplate(data.buildableObjectTemplateId);
    }
}
