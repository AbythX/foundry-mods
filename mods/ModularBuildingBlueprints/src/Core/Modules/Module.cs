namespace ModularBuildingBlueprints.Core.Modules;

/// <summary>One part of a modular building. Modules are numbered from 1 in the order of the layout.</summary>
internal readonly struct Module(ulong type, uint parent, uint attachmentPoint)
{
    public ulong Type { get; } = type;

    /// <summary>Number of the module it is attached to, 0 for the base.</summary>
    public uint Parent { get; } = parent;

    public uint AttachmentPoint { get; } = attachmentPoint;
}
