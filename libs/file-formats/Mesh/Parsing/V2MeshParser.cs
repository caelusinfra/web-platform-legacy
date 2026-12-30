using System.Text;
using Aisaka.FileFormats.Mesh.Models;

namespace Aisaka.FileFormats.Mesh.Parsing;

internal sealed class V2MeshParser : IMeshVersionParser
{
    public RobloxMesh Parse(Stream stream)
    {
        using var r = new BinaryReader(stream, Encoding.ASCII, leaveOpen: true);

        ushort headerSize = r.ReadUInt16();
        byte   vertSize   = r.ReadByte();
        r.ReadByte();     // sizeof_face
        uint   numVerts   = r.ReadUInt32();
        uint   numFaces   = r.ReadUInt32();

        SkipHeaderRemainder(r, headerSize, 12);

        var mesh = new RobloxMesh();
        bool hasColor = vertSize >= 40;

        if (stream.CanSeek)
        {
            long expectedBytes = (long)numVerts * vertSize + (long)numFaces * 12;
            long remaining = stream.Length - stream.Position;
            if (remaining < expectedBytes)
                throw new InvalidDataException(
                    $"Stream too short: need {expectedBytes} bytes for mesh data, have {remaining}.");
        }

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
        }
        catch (EndOfStreamException ex)
        {
            throw new InvalidDataException("Mesh data is truncated or corrupt.", ex);
        }

        return mesh;
    }

    internal static void SkipHeaderRemainder(BinaryReader r, int headerSize, int bytesAlreadyRead)
    {
        if (headerSize > bytesAlreadyRead)
            r.ReadBytes(headerSize - bytesAlreadyRead);
    }
}
