using HarmonyLib;

namespace BlueprintModularBases;

/// <summary>
/// Lets the blueprint tool select the base of a modular building. The game rejects all modular buildings.
/// Modules stay rejected, because they cannot be placed without their base.
/// </summary>
[HarmonyPatch(typeof(BlueprintSystem), "IsBuildingSelectable")]
internal static class SelectModularBasesPatch
{
    private static void Postfix(ulong entityId, ref bool __result)
    {
        if (!__result)
        {
            __result = IsCopyableModularBase(entityId);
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
