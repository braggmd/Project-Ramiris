#nullable enable
using System;

namespace VoxelMining;

/// <summary>
/// Greedy face merge. Opaque materials cull shared faces. A face is emitted by the
/// chunk that owns the solid cell, so a neighbour chunk does not draw it twice.
/// </summary>
public static class GreedyMesher
{
    public static MeshData Build(VoxelGrid grid) => Build(grid, 0, 0, 0, grid.SizeX, grid.SizeY, grid.SizeZ);

    public static MeshData Build(VoxelGrid grid, int ox, int oy, int oz, int sx, int sy, int sz)
    {
        var mesh = new MeshData();
        int[] dims = { sx, sy, sz };
        int[] origin = { ox, oy, oz };
        for (int d = 0; d < 3; d++)
        {
            int u = (d + 1) % 3;
            int v = (d + 2) % 3;
            var mask = new int[dims[u] * dims[v]];
            for (int slice = -1; slice < dims[d]; slice++)
            {
                int n = 0;
                for (int j = 0; j < dims[v]; j++)
                {
                    for (int i = 0; i < dims[u]; i++)
                    {
                        int[] a = { 0, 0, 0 };
                        int[] b = { 0, 0, 0 };
                        a[u] = i;
                        a[v] = j;
                        a[d] = slice;
                        b[u] = i;
                        b[v] = j;
                        b[d] = slice + 1;
                        byte ma = Sample(grid, origin, a);
                        byte mb = Sample(grid, origin, b);
                        int cell = 0;
                        if (ma != 0 && mb == 0)
                            cell = ma;
                        else if (ma == 0 && mb != 0)
                            cell = -mb;
                        if (cell > 0 && (slice < 0 || slice >= dims[d]))
                            cell = 0;
                        if (cell < 0 && (slice + 1 < 0 || slice + 1 >= dims[d]))
                            cell = 0;
                        mask[n++] = cell;
                    }
                }

                n = 0;
                for (int j = 0; j < dims[v]; j++)
                {
                    for (int i = 0; i < dims[u];)
                    {
                        int c = mask[n];
                        if (c == 0)
                        {
                            i++;
                            n++;
                            continue;
                        }

                        int w = 1;
                        while (i + w < dims[u] && mask[n + w] == c)
                            w++;
                        int h = 1;
                        bool stop = false;
                        while (j + h < dims[v] && !stop)
                        {
                            for (int k = 0; k < w; k++)
                            {
                                if (mask[n + k + h * dims[u]] != c)
                                {
                                    stop = true;
                                    break;
                                }
                            }
                            if (!stop)
                                h++;
                        }

                        int[] p = { 0, 0, 0 };
                        p[u] = i;
                        p[v] = j;
                        p[d] = slice + 1;
                        int[] du = { 0, 0, 0 };
                        int[] dv = { 0, 0, 0 };
                        du[u] = w;
                        dv[v] = h;
                        Emit(mesh, origin, p, du, dv, d, c > 0, Math.Abs(c));

                        for (int l = 0; l < h; l++)
                        {
                            for (int k = 0; k < w; k++)
                                mask[n + k + l * dims[u]] = 0;
                        }

                        i += w;
                        n += w;
                    }
                }
            }
        }

        return mesh;
    }

    static byte Sample(VoxelGrid grid, int[] origin, int[] local)
    {
        int x = origin[0] + local[0];
        int y = origin[1] + local[1];
        int z = origin[2] + local[2];
        if ((uint)x >= (uint)grid.SizeX || (uint)y >= (uint)grid.SizeY || (uint)z >= (uint)grid.SizeZ)
            return 0;
        return (byte)grid.Get(x, y, z);
    }

    static void Emit(MeshData mesh, int[] origin, int[] p, int[] du, int[] dv, int axis, bool positive, int material)
    {
        float[] c0 = Corner(origin, p, null, null);
        float[] c1 = Corner(origin, p, du, null);
        float[] c2 = Corner(origin, p, du, dv);
        float[] c3 = Corner(origin, p, null, dv);

        float ex = c1[0] - c0[0];
        float ey = c1[1] - c0[1];
        float ez = c1[2] - c0[2];
        float fx = c2[0] - c0[0];
        float fy = c2[1] - c0[1];
        float fz = c2[2] - c0[2];
        float nx = ey * fz - ez * fy;
        float ny = ez * fx - ex * fz;
        float nz = ex * fy - ey * fx;
        float desired = positive ? 1f : -1f;
        float along = axis == 0 ? nx : axis == 1 ? ny : nz;
        if (along * desired < 0f)
        {
            (c1, c3) = (c3, c1);
            nx = -nx;
            ny = -ny;
            nz = -nz;
        }

        float len = MathF.Sqrt(nx * nx + ny * ny + nz * nz);
        if (len > 1e-8f)
        {
            nx /= len;
            ny /= len;
            nz /= len;
        }
        else
        {
            nx = axis == 0 ? desired : 0f;
            ny = axis == 1 ? desired : 0f;
            nz = axis == 2 ? desired : 0f;
        }

        Rgb baseCol = Materials.Color((VoxelId)material);
        int start = mesh.VertexCount;
        AddShaded(mesh, c0, nx, ny, nz, baseCol, material);
        AddShaded(mesh, c1, nx, ny, nz, baseCol, material);
        AddShaded(mesh, c2, nx, ny, nz, baseCol, material);
        AddShaded(mesh, c3, nx, ny, nz, baseCol, material);
        mesh.Indices.Add(start);
        mesh.Indices.Add(start + 1);
        mesh.Indices.Add(start + 2);
        mesh.Indices.Add(start);
        mesh.Indices.Add(start + 2);
        mesh.Indices.Add(start + 3);
        mesh.QuadCount++;
    }

    static void AddShaded(MeshData mesh, float[] p, float nx, float ny, float nz, Rgb color, int material)
    {
        int vx = (int)MathF.Floor(p[0]);
        int vy = (int)MathF.Floor(p[1]);
        int vz = (int)MathF.Floor(p[2]);
        float sun = nx * 0.35f + ny * 0.86f + nz * 0.28f;
        if (sun < 0f)
            sun = 0f;
        float light = 0.62f + 0.38f * sun;
        float noise = AsteroidGen.Hash(vx, vy, vz, 19);
        float jitter = 0.90f + noise * 0.16f;
        float r = color.R * light * jitter;
        float g = color.G * light * jitter;
        float b = color.B * light * jitter;
        if ((material == (int)VoxelId.Gold || material == (int)VoxelId.Crystal) &&
            AsteroidGen.Hash(vx, vy, vz, 91) > 0.72f)
        {
            r = MathF.Min(1f, r + 0.55f);
            g = MathF.Min(1f, g + 0.5f);
            b = MathF.Min(1f, b + 0.65f);
        }
        mesh.AddVertex(p[0], p[1], p[2], nx, ny, nz, r, g, b);
    }

    static float[] Corner(int[] origin, int[] p, int[]? du, int[]? dv)
    {
        float x = origin[0] + p[0];
        float y = origin[1] + p[1];
        float z = origin[2] + p[2];
        if (du != null)
        {
            x += du[0];
            y += du[1];
            z += du[2];
        }
        if (dv != null)
        {
            x += dv[0];
            y += dv[1];
            z += dv[2];
        }
        return new[] { x, y, z };
    }
}
