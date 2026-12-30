using System.Globalization;
using System.Numerics;
using Aisaka.FileFormats.Mesh.Models;

namespace Aisaka.FileFormats.Mesh.Parsing;

internal sealed class V1MeshParser : IMeshVersionParser
{
    private readonly bool _applyScaleFix;

    internal V1MeshParser(bool applyScaleFix) => _applyScaleFix = applyScaleFix;

    public RobloxMesh Parse(Stream stream)
    {
        using var reader = new StreamReader(stream, leaveOpen: true);

        var faceCountLine = reader.ReadLine()
            ?? throw new InvalidDataException("Missing face count line");
        if (!int.TryParse(faceCountLine.Trim(), out int faceCount))
            throw new InvalidDataException($"Invalid face count: '{faceCountLine}'");

        var dataLine = reader.ReadLine()
            ?? throw new InvalidDataException("Missing vertex data line");
        var tokens = dataLine.Split(' ', StringSplitOptions.RemoveEmptyEntries);

        int expected = faceCount * 27; // 3 verts x 9 floats per face
        if (tokens.Length < expected)
            throw new InvalidDataException($"Expected {expected} floats, got {tokens.Length}");

        float scale = _applyScaleFix ? 0.5f : 1.0f;
        var mesh = new RobloxMesh();
        int idx = 0;

        for (int f = 0; f < faceCount; f++)
        {
            uint baseIndex = (uint)mesh.Vertices.Count;
            for (int v = 0; v < 3; v++)
            {
                float px = F(tokens[idx++]) * scale;
                float py = F(tokens[idx++]) * scale;
                float pz = F(tokens[idx++]) * scale;
                float nx = F(tokens[idx++]);
                float ny = F(tokens[idx++]);
                float nz = F(tokens[idx++]);
                float tu = F(tokens[idx++]);
                float tv = 1.0f - F(tokens[idx++]);
                idx++; // skip W component

                mesh.Vertices.Add(new MeshVertex(
                    new Vector3(px, py, pz),
                    new Vector3(nx, ny, nz),
                    new Vector2(tu, tv),
                    default,
                    null));
            }
            mesh.Faces.Add(new MeshFace(baseIndex, baseIndex + 1, baseIndex + 2));
        }

        return mesh;
    }

    private static float F(string s)
    {
        if (!float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out float result))
            throw new InvalidDataException($"Invalid float token: '{s}'");
        return result;
    }
}
