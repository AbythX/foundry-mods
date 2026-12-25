using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

using ModularBuildingBlueprints.Core.Shared;

namespace ModularBuildingBlueprints.Core.Blueprints;

/// <summary>
/// Adds own data to the buildings of a serialized blueprint. The game keeps such data in the library, in savegames and
/// when pasting, but has no function to add it.
/// </summary>
/// <remarks>
/// Format 4, all numbers little endian:
/// <code>
/// header   magic (4), version (2), offset of the content (4), offset of the labels (4), export offset (4), name, icons...
/// content  size (4), compressed size (4), uncompressed size (4), compressed buildings, tracks, terrain and power lines
/// labels   count (4), then for each: id (8), length of the name (4), name
/// building entity id (8), type (8), position (12), orientation (1 + 16), number of data entries (4),
///          then for each: index of the label (2), size (4), data
/// </code>
/// </remarks>
internal sealed class BlueprintEditor
{
    private const uint Magic = 0x42504C54;
    private const ushort SupportedVersion = 4;
    private const int LabelsOffsetPosition = 10;
    private const int BoundsSize = 24;
    private const int BuildingSizeWithoutId = 8 + 12 + 1 + 16;

    private readonly ICompression _compression;

    public BlueprintEditor(ICompression compression) => _compression = compression;

    /// <summary>Returns the new blueprint. Throws <see cref="InvalidDataException"/> if the format is not known.</summary>
    /// <param name="blueprint">The blueprint as the game serializes it.</param>
    /// <param name="labelId">The hash the game calculates for the name.</param>
    /// <param name="labelName">Name of the data.</param>
    /// <param name="dataByEntity">The data for each building, by the id of the building it was copied from.</param>
    public byte[] AddData(byte[] blueprint, ulong labelId, string labelName, IReadOnlyDictionary<ulong, byte[]> dataByEntity)
    {
        try
        {
            return AddDataUnchecked(blueprint, labelId, labelName, dataByEntity);
        }
        catch (Exception ex) when (ex is EndOfStreamException or ArgumentException or OverflowException)
        {
            throw new InvalidDataException("The blueprint is damaged or has an unknown format.", ex);
        }
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidDataException(message);
        }
    }

    private static byte[] ReadExactly(BinaryReader reader, uint count)
    {
        byte[] bytes = reader.ReadBytes(checked((int)count));
        return bytes.Length == count ? bytes : throw new EndOfStreamException();
    }

    private static byte[] AddToBuildings(byte[] content, ushort label, IReadOnlyDictionary<ulong, byte[]> dataByEntity)
    {
        using var reader = new BinaryReader(new MemoryStream(content));
        var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);

        writer.Write(ReadExactly(reader, BoundsSize));
        uint buildings = reader.ReadUInt32();
        writer.Write(buildings);
        int added = 0;
        for (uint i = 0; i < buildings; i++)
        {
            ulong entityId = reader.ReadUInt64();
            writer.Write(entityId);
            writer.Write(ReadExactly(reader, BuildingSizeWithoutId));

            uint entries = reader.ReadUInt32();
            bool hasNewData = dataByEntity.TryGetValue(entityId, out byte[] data);
            writer.Write(hasNewData ? entries + 1 : entries);
            for (uint entry = 0; entry < entries; entry++)
            {
                writer.Write(reader.ReadUInt16());
                uint size = reader.ReadUInt32();
                writer.Write(size);
                writer.Write(ReadExactly(reader, size));
            }

            if (hasNewData)
            {
                writer.Write(label);
                writer.Write((uint)data.Length);
                writer.Write(data);
                added++;
            }
        }

        Require(added == dataByEntity.Count, "Not all buildings were found in the blueprint.");
        writer.Write(ReadExactly(reader, (uint)(content.Length - reader.BaseStream.Position)));
        writer.Flush();
        return stream.ToArray();
    }

    private byte[] AddDataUnchecked(
        byte[] blueprint, ulong labelId, string labelName, IReadOnlyDictionary<ulong, byte[]> dataByEntity)
    {
        using var reader = new BinaryReader(new MemoryStream(blueprint));
        Require(reader.ReadUInt32() == Magic, "This is not a blueprint.");
        ushort version = reader.ReadUInt16();
        Require(version == SupportedVersion, "Unknown blueprint version " + version + ".");
        uint contentOffset = reader.ReadUInt32();
        uint labelsOffset = reader.ReadUInt32();
        Require(reader.ReadUInt32() == 0, "Exported blueprints are not supported.");

        reader.BaseStream.Position = 0;
        byte[] header = ReadExactly(reader, contentOffset);
        uint contentSize = reader.ReadUInt32();
        uint compressedSize = reader.ReadUInt32();
        uint uncompressedSize = reader.ReadUInt32();
        Require(contentSize == compressedSize + 8, "Unexpected size of the content.");
        byte[] content = _compression.Decompress(ReadExactly(reader, compressedSize), checked((int)uncompressedSize));

        Require(reader.BaseStream.Position == labelsOffset, "Unexpected position of the labels.");
        uint labels = reader.ReadUInt32();
        Require(labels < ushort.MaxValue, "Too many labels.");
        byte[] existingLabels = ReadExactly(reader, (uint)(blueprint.Length - reader.BaseStream.Position));

        byte[] newContent = AddToBuildings(content, (ushort)labels, dataByEntity);
        byte[] compressed = _compression.Compress(newContent);

        var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(header);
        writer.Write((uint)compressed.Length + 8);
        writer.Write((uint)compressed.Length);
        writer.Write((uint)newContent.Length);
        writer.Write(compressed);
        uint newLabelsOffset = (uint)stream.Position;
        writer.Write(labels + 1);
        writer.Write(existingLabels);
        byte[] name = Encoding.UTF8.GetBytes(labelName);
        writer.Write(labelId);
        writer.Write((uint)name.Length);
        writer.Write(name);

        stream.Position = LabelsOffsetPosition;
        writer.Write(newLabelsOffset);
        writer.Flush();
        return stream.ToArray();
    }
}
