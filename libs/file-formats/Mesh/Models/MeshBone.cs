using System.Numerics;

namespace Aisaka.FileFormats.Mesh.Models;

public readonly record struct MeshBone
{
    public const ushort NoParent = 0xFFFF;

    public string Name { get; init; }
    public ushort ParentIndex { get; init; }
    public ushort LodParentIndex { get; init; }
    public float Culling { get; init; }
    public Matrix4x4 BindPose { get; init; }
}
