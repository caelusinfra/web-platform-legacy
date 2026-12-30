using System.Text;
using Aisaka.FileFormats.Mesh.Conversion;
using Aisaka.FileFormats.Mesh.Models;

namespace Aisaka.FileFormats.Mesh.Parsing;

public static class MeshParser
{
    public static RobloxMesh Parse(Stream stream)
    {
        string version = ReadVersionHeader(stream);
        return GetVersionParser(version).Parse(stream);
    }

    public static string ReadVersionHeader(Stream stream)
    {
        Span<byte> buf = stackalloc byte[13]; // "version x.xx\n"
        stream.ReadExactly(buf);
        return Encoding.ASCII.GetString(buf[..12]);
    }

    internal static IMeshVersionParser GetVersionParser(string version) => version switch
    {
        "version 1.00" => new V1MeshParser(applyScaleFix: true),
        "version 1.01" => new V1MeshParser(applyScaleFix: false),
        "version 2.00" => new V2MeshParser(),
        "version 3.00" => new V3MeshParser(),
        "version 3.01" => new V3MeshParser(),
        "version 4.00" => new V4MeshParser(),
        "version 4.01" => new V4MeshParser(),
        "version 5.00" => new V5MeshParser(),
        "version 6.00" => new V6MeshParser(),
        "version 7.00" => new V7MeshParser(),
        _ => throw new NotSupportedException(
            $"Unsupported mesh version: {version.Replace("version ", "")}")
    };

    internal static RobloxMesh ParseWithKnownVersion(string version, Stream stream) =>
        GetVersionParser(version).Parse(stream);
}
