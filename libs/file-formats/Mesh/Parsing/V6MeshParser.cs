using System.Text;
using Aisaka.FileFormats.Mesh.Models;

namespace Aisaka.FileFormats.Mesh.Parsing;

internal sealed class V6MeshParser : IMeshVersionParser
{
    private static readonly byte[] CoreMeshTag = Encoding.ASCII.GetBytes("COREMESH");
    private static readonly byte[] LodsTag     = Encoding.ASCII.GetBytes("LODS    ");
    private static readonly byte[] SkinningTag = Encoding.ASCII.GetBytes("SKINNING");
    private static readonly byte[] FacsTag     = Encoding.ASCII.GetBytes("FACS    ");

    public RobloxMesh Parse(Stream stream)
    {
        var chunks = ReadAllChunksInternal(stream);
        var mesh   = new RobloxMesh();

        if (chunks.TryGetValue(CoreMeshTag, out var coreEntry))
            ParseCoreMeshChunkInternal(coreEntry.data, mesh);

        if (chunks.TryGetValue(LodsTag, out var lodsEntry))
            ParseLodsChunkInternal(lodsEntry.data, mesh);

        if (chunks.TryGetValue(SkinningTag, out var skinEntry))
            ParseSkinningChunkInternal(skinEntry.data, mesh);

        if (chunks.TryGetValue(FacsTag, out var facsEntry))
            mesh.Facs = new FacsData { RawBytes = facsEntry.data };

        return mesh;
    }

    internal static Dictionary<byte[], (uint version, byte[] data)> ReadAllChunksInternal(Stream stream)
    {
        var result = new Dictionary<byte[], (uint, byte[])>(ByteArrayComparer.Instance);
        using var r = new BinaryReader(stream, Encoding.ASCII, leaveOpen: true);

        while (true)
        {
            byte[] type;
            try { type = r.ReadBytes(8); }
            catch (EndOfStreamException) { break; }
            if (type.Length < 8) break;

            uint   version = r.ReadUInt32();
            uint   size    = r.ReadUInt32();
            byte[] data    = r.ReadBytes((int)size);
            result[type]   = (version, data);
        }

        return result;
    }

    internal static void ParseCoreMeshChunkInternal(byte[] data, RobloxMesh mesh)
    {
        using var r   = new BinaryReader(new MemoryStream(data), Encoding.ASCII);
        uint numVerts = r.ReadUInt32();
        for (uint i = 0; i < numVerts; i++)
            mesh.Vertices.Add(MeshBinaryIO.ReadVertex(r, hasColor: true));
        uint numFaces = r.ReadUInt32();
        for (uint i = 0; i < numFaces; i++)
            mesh.Faces.Add(MeshBinaryIO.ReadFace(r));
    }

    internal static void ParseLodsChunkInternal(byte[] data, RobloxMesh mesh)
    {
        using var r = new BinaryReader(new MemoryStream(data), Encoding.ASCII);
        r.ReadUInt16(); // lodType
        r.ReadByte();   // numHighQualityLODs
        uint count = r.ReadUInt32();
        for (uint i = 0; i < count; i++)
            mesh.LodOffsets.Add(r.ReadUInt32());
    }

    internal static void ParseSkinningChunkInternal(byte[] data, RobloxMesh mesh)
    {
        using var r        = new BinaryReader(new MemoryStream(data), Encoding.ASCII);
        uint numSkinnings  = r.ReadUInt32();

        for (uint i = 0; i < numSkinnings; i++)
            mesh.Skinning.Add(MeshBinaryIO.ReadSkinning(r));

        uint numBones = r.ReadUInt32();
        var rawBones  = new (uint nameIdx, ushort parent, ushort lodParent,
                             float culling, System.Numerics.Matrix4x4 bindPose)[numBones];
        for (uint i = 0; i < numBones; i++)
            rawBones[i] = MeshBinaryIO.ReadBoneStruct(r);

        uint   namesBufSize = r.ReadUInt32();
        byte[] nameBuffer   = r.ReadBytes((int)namesBufSize);

        foreach (var (nameIdx, parent, lodParent, culling, bindPose) in rawBones)
            mesh.Bones.Add(new MeshBone
            {
                Name           = MeshBinaryIO.ReadNullTerminatedString(nameBuffer, (int)nameIdx),
                ParentIndex    = parent,
                LodParentIndex = lodParent,
                Culling        = culling,
                BindPose       = bindPose,
            });

        uint numSubsets = r.ReadUInt32();
        for (uint i = 0; i < numSubsets; i++)
            mesh.Subsets.Add(MeshBinaryIO.ReadSubset(r));
    }

    internal sealed class ByteArrayComparer : IEqualityComparer<byte[]>
    {
        public static readonly ByteArrayComparer Instance = new();
        public bool Equals(byte[]? x, byte[]? y) =>
            x != null && y != null && x.AsSpan().SequenceEqual(y);
        public int GetHashCode(byte[] obj)
        {
            var hash = new HashCode();
            foreach (byte b in obj) hash.Add(b);
            return hash.ToHashCode();
        }
    }
}
