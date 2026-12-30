using System.Text;
using Aisaka.FileFormats.Mesh.Models;

namespace Aisaka.FileFormats.Mesh.Parsing;

internal sealed class V3MeshParser : IMeshVersionParser
{
    public RobloxMesh Parse(Stream stream)
    {
        using var r = new BinaryReader(stream, Encoding.ASCII, leaveOpen: true);

        ushort headerSize    = r.ReadUInt16();
        byte   vertSize      = r.ReadByte();
        r.ReadByte();        // sizeof_face
        uint   numVerts      = r.ReadUInt32();
        uint   numFaces      = r.ReadUInt32();
        r.ReadUInt16();      // sizeof_LodOffset
        ushort numLodOffsets = r.ReadUInt16();

        if (headerSize > 16) r.ReadBytes(headerSize - 16);

        var mesh = new RobloxMesh();
        bool hasColor = vertSize >= 40;

        try
        {
            for (uint i = 0; i < numVerts; i++)
            {
                mesh.Vertices.Add(MeshBinaryIO.ReadVertex(r, hasColor));
                int bytesRead = hasColor ? 40 : 36;
                if (vertSize > bytesRead) r.ReadBytes(vertSize - bytesRead);
            }

            for (uint i = 0; i < numFaces; i++)
                mesh.Faces.Add(MeshBinaryIO.ReadFace(r));

            for (int i = 0; i < numLodOffsets; i++)
                mesh.LodOffsets.Add(r.ReadUInt32());
        }
        catch (EndOfStreamException ex)
        {
            throw new InvalidDataException("Mesh data is truncated or corrupt.", ex);
        }

        return mesh;
    }
}
