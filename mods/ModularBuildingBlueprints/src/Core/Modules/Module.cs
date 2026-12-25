namespace ModularBuildingBlueprints.Core.Modules;

/// <summary>One part of a modular building. Modules are numbered from 1 in the order of the layout.</summary>
internal readonly struct Module
{
    public Module(ulong type, uint parent, uint attachmentPoint)
    {
        Type = type;
        Parent = parent;
        AttachmentPoint = attachmentPoint;
    }

    public ulong Type { get; }

    /// <summary>Number of the module it is attached to, 0 for the base.</summary>
    public uint Parent { get; }

    public uint AttachmentPoint { get; }
}
