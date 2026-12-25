using System;

using HarmonyLib;

using UnityEngine;

namespace BlueprintModularBases;

/// <summary>
/// Lets the blueprint tool select the base of a modular building. The game rejects all modular buildings.
/// Modules stay rejected, because they cannot be placed without their base.
/// </summary>
[HarmonyPatch(typeof(BlueprintSystem), "IsBuildingSelectable")]
internal static class SelectModularBasesPatch
{
    private static bool s_hasFailed;

    private static void Postfix(ulong entityId, ref bool __result)
    {
        if (__result || s_hasFailed)
        {
            return;
        }

        try
        {
            __result = IsCopyableModularBase(entityId);
        }
        catch (Exception exception)
        {
            // Runs for every building in the selected area, so stop after the first failure instead of filling the log.
            // Not an error: the game sends logged errors to its developers.
            s_hasFailed = true;
            Debug.LogWarning($"[BlueprintModularBases] Disabled until the game is restarted: {exception}");
        }
    }

    private static bool IsCopyableModularBase(ulong entityId)
    {
        BuildableEntity.BuildableEntityGeneralData data = default;
        if (BuildingManager.buildingManager_getBuildableEntityGeneralData(entityId, ref data) == IOBool.iofalse)
        {
            return false;
        }

        BuildableObjectTemplate template = ItemTemplateManager.getBuildableObjectTemplate(data.buildableObjectTemplateId);
        return template != null
            && template.isModularBuilding
            && template.modularBuildingType == BuildableObjectTemplate.ModularBuildingType.Base
            && template.canBeCopiedByBlueprintController;
    }
}
