using System.Text;
using Aisaka.FileFormats.Mesh.Models;

namespace Aisaka.FileFormats.Mesh.Parsing;

internal sealed class V5MeshParser : IMeshVersionParser
{
    public RobloxMesh Parse(Stream stream)
    {
        using var r = new BinaryReader(stream, Encoding.ASCII, leaveOpen: true);

        ushort headerSize       = r.ReadUInt16();
        r.ReadUInt16();
        uint   numVerts         = r.ReadUInt32();
        uint   numFaces         = r.ReadUInt32();
        ushort numLodOffsets    = r.ReadUInt16();
        ushort numBones         = r.ReadUInt16();
        uint   sizeof_boneNames = r.ReadUInt32();
        ushort numSubsets       = r.ReadUInt16();
        r.ReadByte();
        r.ReadByte();
        uint   facsDataFormat   = r.ReadUInt32();
        uint   facsDataSize     = r.ReadUInt32();

        if (headerSize > 32) ReadExact(r, headerSize - 32);

        if (sizeof_boneNames > 64 * 1024 * 1024)
            throw new InvalidDataException(
                $"sizeof_boneNames ({sizeof_boneNames}) exceeds 64 MiB limit.");
        if (facsDataSize > 64 * 1024 * 1024)
            throw new InvalidDataException(
                $"facsDataSize ({facsDataSize}) exceeds 64 MiB limit.");

        var mesh         = new RobloxMesh();
        bool hasSkinning = numBones > 0;

        try
        {
            for (uint i = 0; i < numVerts; i++)
                mesh.Vertices.Add(MeshBinaryIO.ReadVertex(r, hasColor: true));

            if (hasSkinning)
                for (uint i = 0; i < numVerts; i++)
                    mesh.Skinning.Add(MeshBinaryIO.ReadSkinning(r));

            for (uint i = 0; i < numFaces; i++)
                mesh.Faces.Add(MeshBinaryIO.ReadFace(r));

            for (int i = 0; i < numLodOffsets; i++)
                mesh.LodOffsets.Add(r.ReadUInt32());

            var rawBones = new (uint nameIdx, ushort parent, ushort lodParent,
                                float culling, System.Numerics.Matrix4x4 bindPose)[numBones];
            for (int i = 0; i < numBones; i++)
                rawBones[i] = MeshBinaryIO.ReadBoneStruct(r);

            byte[] nameBuffer = ReadExact(r, (int)sizeof_boneNames);

            foreach (var (nameIdx, parent, lodParent, culling, bindPose) in rawBones)
                mesh.Bones.Add(new MeshBone
                {
                    Name           = MeshBinaryIO.ReadNullTerminatedString(nameBuffer, (int)nameIdx),
                    ParentIndex    = parent,
                    LodParentIndex = lodParent,
                    Culling        = culling,
                    BindPose       = bindPose,
                });

            for (int i = 0; i < numSubsets; i++)
                mesh.Subsets.Add(MeshBinaryIO.ReadSubset(r));

            if (facsDataFormat == 1 && facsDataSize > 0)
                mesh.Facs = new FacsData { RawBytes = ReadExact(r, (int)facsDataSize) };
        }
        catch (EndOfStreamException ex)
        {
            throw new InvalidDataException("Mesh data is truncated or corrupt.", ex);
        }

        return mesh;
    }

    private static byte[] ReadExact(BinaryReader r, int count)
    {
        var buf = r.ReadBytes(count);
        if (buf.Length != count)
            throw new EndOfStreamException($"Expected {count} bytes, read {buf.Length}.");
        return buf;
    }
}
