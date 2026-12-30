using System.Numerics;

namespace Aisaka.FileFormats.Mesh.Models;

public readonly record struct MeshVertex(
    Vector3 Position,
    Vector3 Normal,
    Vector2 UV,
    Tangent4b Tangent,
    Color32? Color);

public readonly record struct Tangent4b(sbyte X, sbyte Y, sbyte Z, sbyte Sign);

public readonly record struct Color32(byte R, byte G, byte B, byte A)
{
    public static readonly Color32 White = new(255, 255, 255, 255);
}
