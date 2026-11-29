#nullable enable
using Godot;

namespace VoxelMining;

public static class VoxelLook
{
    public static StandardMaterial3D Shared()
    {
        return new StandardMaterial3D
        {
            VertexColorUseAsAlbedo = true,
            Roughness = 0.94f,
            Metallic = 0.04f,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        };
    }
}

public static class VoxelPresenter
{
    public static ArrayMesh? ToArrayMesh(MeshData data, float scale, Vector3 bias)
    {
        if (data.QuadCount == 0)
            return null;
        int count = data.VertexCount;
        var verts = new Vector3[count];
        var normals = new Vector3[count];
        var colors = new Color[count];
        for (int i = 0; i < count; i++)
        {
            verts[i] = bias + new Vector3(
                data.Positions[i * 3],
                data.Positions[i * 3 + 1],
                data.Positions[i * 3 + 2]) * scale;
            normals[i] = new Vector3(
                data.Normals[i * 3],
                data.Normals[i * 3 + 1],
                data.Normals[i * 3 + 2]);
            colors[i] = new Color(
                data.Colors[i * 3],
                data.Colors[i * 3 + 1],
                data.Colors[i * 3 + 2]);
        }

        var indices = new int[data.Indices.Count];
        for (int i = 0; i < indices.Length; i++)
            indices[i] = data.Indices[i];

        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = verts;
        arrays[(int)Mesh.ArrayType.Normal] = normals;
        arrays[(int)Mesh.ArrayType.Color] = colors;
        arrays[(int)Mesh.ArrayType.Index] = indices;
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        return mesh;
    }

    public static void ApplyChunk(MeshInstance3D meshInst, CollisionShape3D col, MeshData data, float scale, Vector3 bias)
    {
        ArrayMesh? mesh = ToArrayMesh(data, scale, bias);
        meshInst.Mesh = mesh;
        if (mesh == null)
        {
            col.Shape = null;
            return;
        }

        var shape = new ConcavePolygonShape3D();
        shape.Data = mesh.GetFaces();
        col.Shape = shape;
    }
}
