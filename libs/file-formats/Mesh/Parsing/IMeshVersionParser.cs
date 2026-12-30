using Aisaka.FileFormats.Mesh.Models;

namespace Aisaka.FileFormats.Mesh.Parsing;

internal interface IMeshVersionParser
{
    RobloxMesh Parse(Stream stream);
}
