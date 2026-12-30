using System.Numerics;
using System.Text;
using Aisaka.FileFormats.Mesh.Models;

namespace Aisaka.FileFormats.Mesh.Parsing;

internal static class MeshBinaryIO
{
    internal static MeshVertex ReadVertex(BinaryReader r, bool hasColor)
    {
        var pos  = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
        var norm = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
        var uv   = new Vector2(r.ReadSingle(), r.ReadSingle());
        var tan  = new Tangent4b(r.ReadSByte(), r.ReadSByte(), r.ReadSByte(), r.ReadSByte());
        Color32? color = hasColor
            ? new Color32(r.ReadByte(), r.ReadByte(), r.ReadByte(), r.ReadByte())
            : null;
        return new MeshVertex(pos, norm, uv, tan, color);
    }

    internal static MeshFace ReadFace(BinaryReader r) =>
        new(r.ReadUInt32(), r.ReadUInt32(), r.ReadUInt32());

    internal static MeshSkinning ReadSkinning(BinaryReader r) =>
        new(r.ReadByte(), r.ReadByte(), r.ReadByte(), r.ReadByte(),
            r.ReadByte(), r.ReadByte(), r.ReadByte(), r.ReadByte());

    internal static (uint nameIndex, ushort parentIndex, ushort lodParentIndex,
                     float culling, Matrix4x4 bindPose) ReadBoneStruct(BinaryReader r)
    {
        uint   nameIndex      = r.ReadUInt32();
        ushort parentIndex    = r.ReadUInt16();
        ushort lodParentIndex = r.ReadUInt16();
        float  culling        = r.ReadSingle();

        float m11 = r.ReadSingle(), m12 = r.ReadSingle(), m13 = r.ReadSingle();
        float m21 = r.ReadSingle(), m22 = r.ReadSingle(), m23 = r.ReadSingle();
        float m31 = r.ReadSingle(), m32 = r.ReadSingle(), m33 = r.ReadSingle();
        float tx  = r.ReadSingle(), ty  = r.ReadSingle(), tz  = r.ReadSingle();

        var bindPose = new Matrix4x4(
            m11, m12, m13, 0,
            m21, m22, m23, 0,
            m31, m32, m33, 0,
            tx,  ty,  tz,  1);

        return (nameIndex, parentIndex, lodParentIndex, culling, bindPose);
    }

    internal static MeshSubset ReadSubset(BinaryReader r)
    {
        uint facesBegin      = r.ReadUInt32();
        uint facesLength     = r.ReadUInt32();
        uint vertsBegin      = r.ReadUInt32();
        uint vertsLength     = r.ReadUInt32();
        uint numBoneIndices  = r.ReadUInt32();
        var  boneIndices     = new ushort[26];
        for (int i = 0; i < 26; i++)
            boneIndices[i] = r.ReadUInt16();
        return new MeshSubset
        {
            FacesBegin     = facesBegin,
            FacesLength    = facesLength,
            VertsBegin     = vertsBegin,
            VertsLength    = vertsLength,
            NumBoneIndices = numBoneIndices,
            BoneIndices    = boneIndices,
        };
    }

    internal static string ReadNullTerminatedString(byte[] buffer, int offset)
    {
        int end = offset;
        while (end < buffer.Length && buffer[end] != 0) end++;
        return Encoding.UTF8.GetString(buffer, offset, end - offset);
    }
}
