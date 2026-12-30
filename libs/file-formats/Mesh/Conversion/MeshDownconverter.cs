using System.Text;
using Aisaka.FileFormats.Mesh.Writing;
using Aisaka.FileFormats.Mesh.Parsing;

namespace Aisaka.FileFormats.Mesh.Conversion;

public static class MeshDownconverter
{
    private static readonly HashSet<string> PassThroughVersions = new()
    {
        "version 1.00",
        "version 1.01",
        "version 2.00",
        "version 3.00",
        "version 3.01",
        "version 4.00",
        "version 4.01",
    };

    public static void Convert(Stream input, Stream output)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(output);

        byte[] headerBytes = new byte[13];
        input.ReadExactly(headerBytes);
        string version = Encoding.ASCII.GetString(headerBytes, 0, 12);

        if (PassThroughVersions.Contains(version))
        {
            output.Write(headerBytes);
            input.CopyTo(output);
            return;
        }

        var mesh = Parsing.MeshParser.ParseWithKnownVersion(version, input);
        V3MeshWriter.Write(mesh, output);
    }
}
