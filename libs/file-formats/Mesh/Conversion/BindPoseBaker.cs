using System.Numerics;
using Aisaka.FileFormats.Mesh.Models;

namespace Aisaka.FileFormats.Mesh.Conversion;

public static class BindPoseBaker
{
    public static RobloxMesh Bake(RobloxMesh mesh)
    {
        if (mesh.Bones.Count == 0)
            return mesh;

        if (mesh.Skinning.Count != mesh.Vertices.Count)
            throw new InvalidOperationException(
                $"Mesh has {mesh.Bones.Count} bones but Skinning.Count ({mesh.Skinning.Count}) " +
                $"does not match Vertices.Count ({mesh.Vertices.Count}).");

        var bakedVerts = new List<MeshVertex>(mesh.Vertices.Count);

        for (int i = 0; i < mesh.Vertices.Count; i++)
        {
            var v    = mesh.Vertices[i];
            var skin = mesh.Skinning[i];
            var m    = BlendMatrix(mesh.Bones, skin);

            var pos  = Vector3.Transform(v.Position, m);
            var norm = Vector3.Normalize(Vector3.TransformNormal(v.Normal, m));
            var tan  = RecomputeTangent(norm);

            bakedVerts.Add(new MeshVertex(pos, norm, v.UV, tan, v.Color));
        }

        var result = new RobloxMesh();
        result.Vertices.AddRange(bakedVerts);
        result.Faces.AddRange(mesh.Faces);
        result.LodOffsets.AddRange(mesh.LodOffsets);
        // Bones, skinning, subsets, facs strippped by downconversion
        return result;
    }

    private static Matrix4x4 BlendMatrix(List<MeshBone> bones, MeshSkinning skin)
    {
        var m = default(Matrix4x4); // zero matrix
        m += bones[skin.BoneIndex0].BindPose * (skin.Weight0 / 255f);
        m += bones[skin.BoneIndex1].BindPose * (skin.Weight1 / 255f);
        m += bones[skin.BoneIndex2].BindPose * (skin.Weight2 / 255f);
        m += bones[skin.BoneIndex3].BindPose * (skin.Weight3 / 255f);
        return m;
    }

    private static Tangent4b RecomputeTangent(Vector3 normal)
    {
        Vector3 up  = MathF.Abs(normal.Y) < 0.99f ? Vector3.UnitY : Vector3.UnitX;
        Vector3 tan = Vector3.Normalize(Vector3.Cross(up, normal));
        return new Tangent4b(
            (sbyte)(tan.X * 127),
            (sbyte)(tan.Y * 127),
            (sbyte)(tan.Z * 127),
            127);
    }
}
