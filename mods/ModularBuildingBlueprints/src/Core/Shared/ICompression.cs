namespace ModularBuildingBlueprints.Core.Shared;

/// <summary>The compression the game uses for blueprints.</summary>
internal interface ICompression
{
    byte[] Compress(byte[] data);

    byte[] Decompress(byte[] data, int size);
}
