using System.Numerics;
using Evergine.Bindings.Draco;
using Aisaka.FileFormats.Mesh.Models;

namespace Aisaka.FileFormats.Mesh.Conversion;

internal sealed class DracoDecoder
{
    public unsafe (List<MeshVertex> Vertices, List<MeshFace> Faces) Decode(byte[] dracoData)
    {
        fixed (byte* ptr = dracoData)
        {
            var mesh = Draco.Decompress((IntPtr)ptr, (UIntPtr)dracoData.Length);

            if (mesh.meshPtr == IntPtr.Zero)
                throw new InvalidDataException("Draco decompression failed, null mesh returned");

            try
            {
                return ExtractMesh(mesh);
            }
            finally
            {
                Draco.Release(mesh);
            }
        }
    }

    private static (List<MeshVertex> Vertices, List<MeshFace> Faces) ExtractMesh(Draco.Mesh mesh)
    {
        int numVerts = (int)mesh.numVertices;
        int numFaces = (int)mesh.numFaces;

        float[] positions = ReadFloatAttribute(mesh, uniqueId: 0, numComponents: 3, numVerts);
        float[] normals   = ReadFloatAttribute(mesh, uniqueId: 1, numComponents: 3, numVerts);
        float[] uvs       = ReadFloatAttribute(mesh, uniqueId: 2, numComponents: 2, numVerts);
        byte[]  tangents  = ReadByteAttribute(mesh,  uniqueId: 3, numComponents: 4, numVerts);
        byte[]  colors    = ReadByteAttribute(mesh,  uniqueId: 4, numComponents: 4, numVerts);

        var verts = new List<MeshVertex>(numVerts);
        for (int i = 0; i < numVerts; i++)
        {
            var pos  = new Vector3(positions[i * 3], positions[i * 3 + 1], positions[i * 3 + 2]);
            var norm = new Vector3(normals[i * 3],   normals[i * 3 + 1],   normals[i * 3 + 2]);
            var uv   = new Vector2(uvs[i * 2],       uvs[i * 2 + 1]);

            var tan = tangents.Length > 0
                ? new Tangent4b((sbyte)tangents[i * 4], (sbyte)tangents[i * 4 + 1],
                                (sbyte)tangents[i * 4 + 2], (sbyte)tangents[i * 4 + 3])
                : default;

            Color32? color = colors.Length > 0
                ? new Color32(colors[i * 4], colors[i * 4 + 1], colors[i * 4 + 2], colors[i * 4 + 3])
                : null;

            verts.Add(new MeshVertex(pos, norm, uv, tan, color));
        }

        var faces = ReadFaces(mesh, numFaces);
        return (verts, faces);
    }

    private static unsafe float[] ReadFloatAttribute(Draco.Mesh mesh, uint uniqueId, int numComponents, int numVerts)
    {
        var attr = mesh.GetAttributeByUniqueId(uniqueId);
        if (attr.internalPtr == IntPtr.Zero)
            return new float[numVerts * numComponents];

        var data = Draco.GetData(mesh, attr);
        try
        {
            var result = new float[numVerts * numComponents];
            var src    = (float*)data.data;
            for (int i = 0; i < result.Length; i++)
                result[i] = src[i];
            return result;
        }
        finally
        {
            Draco.Release(data);
        }
    }

    private static unsafe byte[] ReadByteAttribute(Draco.Mesh mesh, uint uniqueId, int numComponents, int numVerts)
    {
        var attr = mesh.GetAttributeByUniqueId(uniqueId);
        if (attr.internalPtr == IntPtr.Zero)
            return Array.Empty<byte>();

        var data = Draco.GetData(mesh, attr);
        try
        {
            var result = new byte[numVerts * numComponents];
            var src    = (byte*)data.data;
            for (int i = 0; i < result.Length; i++)
                result[i] = src[i];
            return result;
        }
        finally
        {
            Draco.Release(data);
        }
    }

    private static unsafe List<MeshFace> ReadFaces(Draco.Mesh mesh, int numFaces)
    {
        var data  = mesh.GetIndices();
        var faces = new List<MeshFace>(numFaces);
        try
        {
            if (data.dataType == Draco.DataType.DT_UINT32)
            {
                var idx = (uint*)data.data;
                for (int i = 0; i < numFaces; i++)
                    faces.Add(new MeshFace(idx[i * 3], idx[i * 3 + 1], idx[i * 3 + 2]));
            }
            else if (data.dataType == Draco.DataType.DT_INT32)
            {
                var idx = (int*)data.data;
                for (int i = 0; i < numFaces; i++)
                    faces.Add(new MeshFace((uint)idx[i * 3], (uint)idx[i * 3 + 1], (uint)idx[i * 3 + 2]));
            }
            else if (data.dataType == Draco.DataType.DT_UINT16)
            {
                var idx = (ushort*)data.data;
                for (int i = 0; i < numFaces; i++)
                    faces.Add(new MeshFace(idx[i * 3], idx[i * 3 + 1], idx[i * 3 + 2]));
            }
            else if (data.dataType == Draco.DataType.DT_INT16)
            {
                var idx = (short*)data.data;
                for (int i = 0; i < numFaces; i++)
                    faces.Add(new MeshFace((uint)idx[i * 3], (uint)idx[i * 3 + 1], (uint)idx[i * 3 + 2]));
            }
            else
            {
                throw new InvalidDataException(
                    $"Unexpected Draco index data type: {data.dataType}");
            }
        }
        finally
        {
            Draco.Release(data);
        }
        return faces;
    }
}
