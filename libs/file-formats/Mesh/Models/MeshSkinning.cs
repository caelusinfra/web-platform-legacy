namespace Aisaka.FileFormats.Mesh.Models;

public readonly record struct MeshSkinning(
    byte BoneIndex0, byte BoneIndex1, byte BoneIndex2, byte BoneIndex3,
    byte Weight0, byte Weight1, byte Weight2, byte Weight3);
