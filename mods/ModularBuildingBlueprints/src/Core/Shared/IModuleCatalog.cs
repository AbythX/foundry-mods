namespace ModularBuildingBlueprints.Core.Shared;

/// <summary>What the game knows about the types of modules.</summary>
internal interface IModuleCatalog
{
    /// <summary>False as well if one of the types or the attachment point does not exist.</summary>
    bool CanAttach(ulong parentType, uint attachmentPoint, ulong moduleType);

    bool IsUnlocked(ulong moduleType);
}
