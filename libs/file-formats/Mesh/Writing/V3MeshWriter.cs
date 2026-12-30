using System.Text;
using Aisaka.FileFormats.Mesh.Models;

namespace Aisaka.FileFormats.Mesh.Writing;

public static class V3MeshWriter
{
    private static readonly byte[] Header = Encoding.ASCII.GetBytes("version 3.00\n");

    public static void Write(RobloxMesh mesh, Stream output)
    {
        using var w = new BinaryWriter(output, Encoding.ASCII, leaveOpen: true);

        var lodOffsets = mesh.LodOffsets.Count > 0
            ? mesh.LodOffsets
            : new List<uint> { 0u, (uint)mesh.Faces.Count };

        output.Write(Header);

        w.Write((ushort)16);                // sizeof_header
        w.Write((byte)40);                  // sizeof_vertex
        w.Write((byte)12);                  // sizeof_face
        w.Write((uint)mesh.Vertices.Count);
        w.Write((uint)mesh.Faces.Count);
        w.Write((ushort)4);                 // sizeof_LodOffset
        w.Write((ushort)lodOffsets.Count);

        foreach (var v in mesh.Vertices)
            WriteVertex(w, v);

        foreach (var f in mesh.Faces)
        {
            w.Write(f.A);
            w.Write(f.B);
            w.Write(f.C);
        }

        foreach (var lod in lodOffsets)
            w.Write(lod);
    }

    private static void WriteVertex(BinaryWriter w, MeshVertex v)
    {
        w.Write(v.Position.X); w.Write(v.Position.Y); w.Write(v.Position.Z);
        w.Write(v.Normal.X);   w.Write(v.Normal.Y);   w.Write(v.Normal.Z);
        w.Write(v.UV.X);       w.Write(v.UV.Y);
        w.Write(v.Tangent.X);  w.Write(v.Tangent.Y);
        w.Write(v.Tangent.Z);  w.Write(v.Tangent.Sign);
        Color32 c = v.Color ?? Color32.White;
        w.Write(c.R); w.Write(c.G); w.Write(c.B); w.Write(c.A);
    }
}
