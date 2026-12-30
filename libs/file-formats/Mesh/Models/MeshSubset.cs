namespace Aisaka.FileFormats.Mesh.Models;

public sealed class MeshSubset
{
    public uint FacesBegin { get; init; }
    public uint FacesLength { get; init; }
    public uint VertsBegin { get; init; }
    public uint VertsLength { get; init; }
    public uint NumBoneIndices { get; init; }
    public ushort[] BoneIndices { get; init; } = Array.Empty<ushort>();
}
