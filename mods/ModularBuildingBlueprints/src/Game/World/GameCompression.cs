using System.IO;

using ModularBuildingBlueprints.Core.Shared;

namespace ModularBuildingBlueprints.Game.World;

internal sealed class GameCompression : ICompression
{
    private const int FastestLevel = 1;

    private readonly ZSTDCompressor _zstd = new();

    public byte[] Compress(byte[] data)
    {
        byte[] buffer = new byte[ZSTDCompressor.compressBound(data.Length)];
        int size = _zstd.compressCCtx(buffer, buffer.Length, data, data.Length, FastestLevel);
        if (size <= 0 || size > buffer.Length)
        {
            throw new InvalidDataException("Compressing failed: " + size);
        }

        System.Array.Resize(ref buffer, size);
        return buffer;
    }

    public byte[] Decompress(byte[] data, int size)
    {
        byte[] buffer = new byte[size];
        int actualSize = _zstd.decompressDCtx(buffer, size, data, data.Length);
        return actualSize == size
            ? buffer
            : throw new InvalidDataException("Decompressing failed: " + actualSize + " instead of " + size);
    }
}
