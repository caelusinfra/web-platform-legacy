namespace Aisaka.FileFormats.Mesh.Models;

public sealed class RobloxMesh
{
    public List<MeshVertex> Vertices { get; } = new();
    public List<MeshFace> Faces { get; } = new();
    public List<uint> LodOffsets { get; } = new();
    public List<MeshBone> Bones { get; } = new();
    public List<MeshSkinning> Skinning { get; } = new();
    public List<MeshSubset> Subsets { get; } = new();
    public FacsData? Facs { get; set; }
}
