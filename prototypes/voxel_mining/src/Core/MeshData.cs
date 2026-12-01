#nullable enable
using System.Collections.Generic;

namespace VoxelMining;

public sealed class MeshData
{
    public List<float> Positions { get; } = new();
    public List<float> Normals { get; } = new();
    public List<float> Colors { get; } = new();
    public List<int> Indices { get; } = new();
    public int QuadCount { get; set; }
    public int VertexCount => Positions.Count / 3;

    public void AddVertex(float x, float y, float z, float nx, float ny, float nz, float r, float g, float b)
    {
        Positions.Add(x);
        Positions.Add(y);
        Positions.Add(z);
        Normals.Add(nx);
        Normals.Add(ny);
        Normals.Add(nz);
        Colors.Add(r);
        Colors.Add(g);
        Colors.Add(b);
    }
}
