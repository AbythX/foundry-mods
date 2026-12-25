using System.Collections.Generic;
using System.IO;

using ModularBuildingBlueprints.Core.Shared;

namespace ModularBuildingBlueprints.Core.Modules;

/// <summary>The modules of a building. The first one is always the base.</summary>
internal sealed class ModuleLayout
{
    /// <summary>Stored in blueprints of the players: never change the meaning of an existing number.</summary>
    private const byte FormatVersion = 1;

    private readonly Module[] _modules;

    public ModuleLayout(Module[] modules) => _modules = modules;

    public IReadOnlyList<Module> Modules => _modules;

    /// <summary>A base without modules needs no construction.</summary>
    public bool HasModules => _modules.Length > 1;

    /// <summary>Returns null if the data is damaged or from a newer version of the mod.</summary>
    public static ModuleLayout FromBytes(byte[] data)
    {
        const int headerSize = 3;
        const int moduleSize = 16;
        if (data == null || data.Length < headerSize || data[0] != FormatVersion)
        {
            return null;
        }

        using var reader = new BinaryReader(new MemoryStream(data));
        reader.ReadByte();
        var modules = new Module[reader.ReadUInt16()];
        if (data.Length != headerSize + modules.Length * moduleSize)
        {
            return null;
        }

        for (int i = 0; i < modules.Length; i++)
        {
            modules[i] = new Module(reader.ReadUInt64(), reader.ReadUInt32(), reader.ReadUInt32());
        }

        return new ModuleLayout(modules);
    }

    public byte[] ToBytes()
    {
        var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(FormatVersion);
        writer.Write(checked((ushort)_modules.Length));
        foreach (Module module in _modules)
        {
            writer.Write(module.Type);
            writer.Write(module.Parent);
            writer.Write(module.AttachmentPoint);
        }

        writer.Flush();
        return stream.ToArray();
    }

    /// <summary>
    /// The game does not check where modules are attached, and blueprints can come from other players. So check
    /// everything here. The game itself checks the number of modules and the free space.
    /// </summary>
    public LayoutCheck CheckFor(ulong baseType, IModuleCatalog catalog)
    {
        if (_modules.Length == 0 || _modules[0].Type != baseType || _modules[0].Parent != 0)
        {
            return LayoutCheck.DoesNotFit;
        }

        var usedPoints = new HashSet<(uint Parent, uint Point)>();
        bool isUnlocked = true;
        for (int i = 1; i < _modules.Length; i++)
        {
            Module module = _modules[i];
            bool parentComesFirst = module.Parent >= 1 && module.Parent <= i;
            if (!parentComesFirst
                || !usedPoints.Add((module.Parent, module.AttachmentPoint))
                || !catalog.CanAttach(_modules[module.Parent - 1].Type, module.AttachmentPoint, module.Type))
            {
                return LayoutCheck.DoesNotFit;
            }

            isUnlocked &= catalog.IsUnlocked(module.Type);
        }

        return isUnlocked ? LayoutCheck.Ok : LayoutCheck.NotUnlocked;
    }
}
