using System.Numerics;
using System.Text;
using Aisaka.FileFormats.Mesh.Models;

namespace Aisaka.FileFormats.Mesh.Writing;

public static class V4MeshWriter
{
    private static readonly byte[] Header = Encoding.ASCII.GetBytes("version 4.01\n");

    public static void Write(RobloxMesh mesh, Stream output)
    {
        byte[] nameBuffer = BuildNameBuffer(mesh.Bones, out uint[] nameOffsets);
        bool hasSkinning  = mesh.Bones.Count > 0;
        List<uint> lodOffsets = mesh.LodOffsets.Count > 0
            ? mesh.LodOffsets
            : new List<uint> { 0u, (uint)mesh.Faces.Count };

        using var w = new BinaryWriter(output, Encoding.ASCII, leaveOpen: true);

        output.Write(Header);

        w.Write((ushort)24);                        // sizeof_header
        w.Write((ushort)0);                         // lodType
        w.Write((uint)mesh.Vertices.Count);
        w.Write((uint)mesh.Faces.Count);
        w.Write((ushort)lodOffsets.Count);
        w.Write((ushort)mesh.Bones.Count);
        w.Write((uint)nameBuffer.Length);           // sizeof_boneNames
        w.Write((ushort)mesh.Subsets.Count);
        w.Write((byte)0);                           // numHighQualityLODs
        w.Write((byte)0);                           // unused

        foreach (var v in mesh.Vertices)
        {
            Color32 c = v.Color ?? Color32.White;
            w.Write(v.Position.X); w.Write(v.Position.Y); w.Write(v.Position.Z);
            w.Write(v.Normal.X);   w.Write(v.Normal.Y);   w.Write(v.Normal.Z);
            w.Write(v.UV.X);       w.Write(v.UV.Y);
            w.Write(v.Tangent.X);  w.Write(v.Tangent.Y);
            w.Write(v.Tangent.Z);  w.Write(v.Tangent.Sign);
            w.Write(c.R); w.Write(c.G); w.Write(c.B); w.Write(c.A);
        }

        if (hasSkinning)
        {
            if (mesh.Skinning.Count != mesh.Vertices.Count)
                throw new InvalidOperationException(
                    $"Skinning count ({mesh.Skinning.Count}) does not match vertex count ({mesh.Vertices.Count})");
            foreach (var s in mesh.Skinning)
            {
                w.Write(s.BoneIndex0); w.Write(s.BoneIndex1);
                w.Write(s.BoneIndex2); w.Write(s.BoneIndex3);
                w.Write(s.Weight0);    w.Write(s.Weight1);
                w.Write(s.Weight2);    w.Write(s.Weight3);
            }
        }

        foreach (var f in mesh.Faces)
        {
            w.Write(f.A); w.Write(f.B); w.Write(f.C);
        }

        foreach (var lod in lodOffsets)
            w.Write(lod);

        for (int i = 0; i < mesh.Bones.Count; i++)
        {
            var b = mesh.Bones[i];
            Matrix4x4 m = b.BindPose;
            w.Write(nameOffsets[i]);
            w.Write(b.ParentIndex);
            w.Write(b.LodParentIndex);
            w.Write(b.Culling);
            w.Write(m.M11); w.Write(m.M12); w.Write(m.M13);
            w.Write(m.M21); w.Write(m.M22); w.Write(m.M23);
            w.Write(m.M31); w.Write(m.M32); w.Write(m.M33);
            w.Write(m.M41); w.Write(m.M42); w.Write(m.M43);
        }

        w.Write(nameBuffer);

        foreach (var s in mesh.Subsets)
        {
            w.Write(s.FacesBegin);
            w.Write(s.FacesLength);
            w.Write(s.VertsBegin);
            w.Write(s.VertsLength);
            w.Write(s.NumBoneIndices);
            foreach (ushort bi in s.BoneIndices)
                w.Write(bi);
        }
    }

    private static byte[] BuildNameBuffer(List<MeshBone> bones, out uint[] nameOffsets)
    {
        nameOffsets = new uint[bones.Count];
        if (bones.Count == 0)
            return Array.Empty<byte>();

        using var ms = new MemoryStream();
        for (int i = 0; i < bones.Count; i++)
        {
            nameOffsets[i] = (uint)ms.Position;
            byte[] encoded = Encoding.UTF8.GetBytes(bones[i].Name);
            ms.Write(encoded);
            ms.WriteByte(0);
        }
        return ms.ToArray();
    }
}
