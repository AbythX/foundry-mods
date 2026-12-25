using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

using ModularBuildingBlueprints.Core.Shared;

namespace ModularBuildingBlueprints.Core.Tests;

/// <summary>Reverses the bytes and adds one, so that a missing or wrong call is noticed.</summary>
internal sealed class FakeCompression : ICompression
{
    public byte[] Compress(byte[] data) => Enumerable.Reverse(data).Append((byte)99).ToArray();

    public byte[] Decompress(byte[] data, int size) =>
        data.Length == size + 1 ? Enumerable.Reverse(data.Take(size)).ToArray() : throw new InvalidDataException();
}

internal sealed class FakeCatalog : IModuleCatalog
{
    public HashSet<(ulong Parent, uint Point, ulong Module)> Fitting { get; } = new();

    public HashSet<ulong> Locked { get; } = new();

    public bool CanAttach(ulong parentType, uint attachmentPoint, ulong moduleType) =>
        Fitting.Contains((parentType, attachmentPoint, moduleType));

    public bool IsUnlocked(ulong moduleType) => !Locked.Contains(moduleType);
}

/// <summary>Writes and reads blueprints like the native code of the game.</summary>
internal sealed class TestBlueprint
{
    public List<(ulong EntityId, List<(string Label, byte[] Data)> Data)> Buildings { get; } = new();

    public byte[] Rest { get; private set; } = { 7, 8, 9 };

    public static ulong Hash(string label) => (ulong)label.Length * 1000 + label[0];

    public static TestBlueprint Read(byte[] bytes, ICompression compression)
    {
        using var reader = new BinaryReader(new MemoryStream(bytes));
        reader.ReadBytes(6);
        uint contentOffset = reader.ReadUInt32();
        uint labelsOffset = reader.ReadUInt32();

        reader.BaseStream.Position = labelsOffset;
        var labels = new List<string>();
        for (uint count = reader.ReadUInt32(); count > 0; count--)
        {
            ulong id = reader.ReadUInt64();
            string name = Encoding.UTF8.GetString(reader.ReadBytes((int)reader.ReadUInt32()));
            labels.Add(id == Hash(name) ? name : throw new InvalidDataException("wrong label id"));
        }

        if (reader.BaseStream.Position != bytes.Length)
        {
            throw new InvalidDataException("bytes left");
        }

        reader.BaseStream.Position = contentOffset;
        uint contentSize = reader.ReadUInt32();
        int compressedSize = (int)reader.ReadUInt32();
        int size = (int)reader.ReadUInt32();
        if (contentSize != compressedSize + 8 || contentOffset + 4 + contentSize != labelsOffset)
        {
            throw new InvalidDataException("wrong size");
        }

        byte[] content = compression.Decompress(reader.ReadBytes(compressedSize), size);
        using var buildings = new BinaryReader(new MemoryStream(content));
        buildings.ReadBytes(24);
        var result = new TestBlueprint();
        for (uint count = buildings.ReadUInt32(); count > 0; count--)
        {
            ulong entityId = buildings.ReadUInt64();
            if (buildings.ReadBytes(37).Any(value => value != (byte)entityId))
            {
                throw new InvalidDataException("building changed");
            }

            var data = new List<(string, byte[])>();
            for (uint entries = buildings.ReadUInt32(); entries > 0; entries--)
            {
                string label = labels[buildings.ReadUInt16()];
                data.Add((label, buildings.ReadBytes((int)buildings.ReadUInt32())));
            }

            result.Buildings.Add((entityId, data));
        }

        result.Rest = buildings.ReadBytes(content.Length);
        return result;
    }

    public byte[] Write(ICompression compression, ushort version = 4)
    {
        List<string> labels = Buildings.SelectMany(building => building.Data.Select(data => data.Label)).Distinct().ToList();
        byte[] content = Build(writer =>
        {
            writer.Write(new byte[24]);
            writer.Write((uint)Buildings.Count);
            foreach ((ulong entityId, List<(string Label, byte[] Data)> entries) in Buildings)
            {
                writer.Write(entityId);
                writer.Write(Enumerable.Repeat((byte)entityId, 37).ToArray());
                writer.Write((uint)entries.Count);
                foreach ((string label, byte[] data) in entries)
                {
                    writer.Write((ushort)labels.IndexOf(label));
                    writer.Write((uint)data.Length);
                    writer.Write(data);
                }
            }

            writer.Write(Rest);
        });
        byte[] compressed = compression.Compress(content);
        byte[] names = Encoding.UTF8.GetBytes("id, name and icons");
        uint contentOffset = (uint)(18 + names.Length);
        return Build(writer =>
        {
            writer.Write(0x42504C54u);
            writer.Write(version);
            writer.Write(contentOffset);
            writer.Write(contentOffset + 12 + (uint)compressed.Length);
            writer.Write(0u);
            writer.Write(names);
            writer.Write((uint)compressed.Length + 8);
            writer.Write((uint)compressed.Length);
            writer.Write((uint)content.Length);
            writer.Write(compressed);
            writer.Write((uint)labels.Count);
            foreach (string label in labels)
            {
                writer.Write(Hash(label));
                writer.Write((uint)label.Length);
                writer.Write(Encoding.UTF8.GetBytes(label));
            }
        });
    }

    private static byte[] Build(Action<BinaryWriter> write)
    {
        var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        write(writer);
        writer.Flush();
        return stream.ToArray();
    }
}
