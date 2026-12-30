using System.Text;
using Aisaka.FileFormats.Mesh.Conversion;
using Aisaka.FileFormats.Mesh.Models;

namespace Aisaka.FileFormats.Mesh.Parsing;

internal sealed class V7MeshParser : IMeshVersionParser
{
    private static readonly byte[] CoreMeshTag = Encoding.ASCII.GetBytes("COREMESH");
    private static readonly byte[] LodsTag     = Encoding.ASCII.GetBytes("LODS    ");
    private static readonly byte[] SkinningTag = Encoding.ASCII.GetBytes("SKINNING");
    private static readonly byte[] FacsTag     = Encoding.ASCII.GetBytes("FACS    ");

    public RobloxMesh Parse(Stream stream)
    {
        var chunks = V6MeshParser.ReadAllChunksInternal(stream);
        var mesh   = new RobloxMesh();

        if (chunks.TryGetValue(CoreMeshTag, out var coreEntry))
        {
            if (coreEntry.version == 2)
                ParseDracoCoreMesh(coreEntry.data, mesh);
            else
                V6MeshParser.ParseCoreMeshChunkInternal(coreEntry.data, mesh);
        }

        if (chunks.TryGetValue(LodsTag,     out var lodsEntry)) V6MeshParser.ParseLodsChunkInternal(lodsEntry.data, mesh);
        if (chunks.TryGetValue(SkinningTag, out var skinEntry)) V6MeshParser.ParseSkinningChunkInternal(skinEntry.data, mesh);
        if (chunks.TryGetValue(FacsTag,     out var facsEntry)) mesh.Facs = new FacsData { RawBytes = facsEntry.data };

        return mesh;
    }

    private void ParseDracoCoreMesh(byte[] data, RobloxMesh mesh)
    {
        using var r = new BinaryReader(new MemoryStream(data), Encoding.ASCII);
        uint size   = r.ReadUInt32();

        if (size > 64 * 1024 * 1024)
            throw new InvalidDataException(
                $"Draco bitstream size ({size}) exceeds 64 MiB limit.");

        byte[] draco = r.ReadBytes((int)size);
        if (draco.Length != size)
            throw new InvalidDataException(
                $"Draco chunk truncated: expected {size} bytes, got {draco.Length}.");

        var (verts, faces) = new DracoDecoder().Decode(draco);
        mesh.Vertices.AddRange(verts);
        mesh.Faces.AddRange(faces);
    }
}
