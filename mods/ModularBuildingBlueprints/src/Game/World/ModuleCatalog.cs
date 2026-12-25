using System.Linq;

using ModularBuildingBlueprints.Core.Shared;

namespace ModularBuildingBlueprints.Game.World;

internal sealed class ModuleCatalog : IModuleCatalog
{
    public bool CanAttach(ulong parentType, uint attachmentPoint, ulong moduleType)
    {
        BuildableObjectTemplate.ModularBuildingConnectionNode[] points =
            ItemTemplateManager.getBuildableObjectTemplate(parentType)?.modularBuildingConnectionNodes;
        return points != null
            && attachmentPoint < points.Length
            && points[attachmentPoint].nodeData != null
            && points[attachmentPoint].nodeData.Any(node => node.botId == moduleType)
            && ItemTemplateManager.getBuildableObjectTemplate(moduleType) != null;
    }

    public bool IsUnlocked(ulong moduleType)
    {
        ResearchTemplate research =
            ItemTemplateManager.getBuildableObjectTemplate(moduleType).modularBuildingModule_unlockedByResearchTemplate;
        return research == null || research.isResearched(1);
    }
}
