using System;
using Godot;

namespace Remiris.Levels;

/// <summary>[DRAFT - Claude] 12/31. The ground plan the district map is drawn on, surveyed from the city as it stands: a square of
/// straight-down rays against the world's own collision, then inked. Nothing is laid out by hand, so a house raised by the
/// Restoration, a wall or a stair is on the plan the next time the map is opened. <see cref="Step"/> reads a few rows a frame and
/// the sheet inks itself in. Positions are map metres (the city's centre at 0,0).</summary>
public sealed class CityPlan
{
    public const int Side = 180;          // PROTOTYPE cells a side
    public const int Fine = 4;            // picture dots a cell
    const float Tall = 2.3f, Low = 0.45f, Sky = 140f;
    static readonly Color Roof = new("#A48A63"), RoofHigh = new("#7F6544"), Edge = new("#3B2E22"), Shade = new("#8F8063"), Wall = new("#B9A77F");

    public readonly Vector2 Mid; public readonly float Half;
    readonly float[] _h = new float[Side * Side];
    int _row;
    public ImageTexture Picture { get; private set; }
    /// <summary>The share of the ground that carries something as tall as a house.</summary>
    public float Built { get; private set; }
    public bool Done => _row >= Side;

    public CityPlan(Vector2 mid, float half) { Mid = mid; Half = half; }

    /// <summary>Read <paramref name="rows"/> more rows. True when the picture is new.</summary>
    public bool Step(int rows)
    {
        if (Done || !WorldHome.Open || WorldHome.Kit is not { } kit || kit.GetWorld3D()?.DirectSpaceState is not { } space) return false;
        var basis = WorldHome.Level.GlobalBasis; var c = kit.CityCentre;
        Vector3? hill = kit.CityDistricts.TryGetValue("citadel_spine", out var h) ? h : null;
        float cell = Half * 2f / Side; int was = _row;
        for (int end = Math.Min(Side, _row + rows); _row < end; _row++)
            for (int x = 0; x < Side; x++)
            {
                var at = c + basis * new Vector3(Mid.X - Half + (x + 0.5f) * cell, 0f, Mid.Y - Half + (_row + 0.5f) * cell);
                float street = hill is { } up && new Vector2(at.X - up.X, at.Z - up.Z).Length() < Shared.Constants.WorldCitadelHillRadius ? up.Y : c.Y;
                var hit = space.IntersectRay(new PhysicsRayQueryParameters3D { From = at with { Y = c.Y + Sky }, To = at with { Y = street + Low }, CollisionMask = 1 });
                if (hit.Count > 0) _h[_row * Side + x] = hit["position"].AsVector3().Y - street;
            }
        Ink(was);
        return true;
    }

    // a corner cut by the grid is a stair of cells: each mask is softened over its neighbours, then inked where it passes half
    void Soften(float over, float[] mask, int from)
    {
        for (int y = from; y < _row; y++)
            for (int x = 0; x < Side; x++)
            {
                float v = 0f;
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                        if (_h[Math.Clamp(y + dy, 0, _row - 1) * Side + Math.Clamp(x + dx, 0, Side - 1)] > over) v += (2 - Math.Abs(dx)) * (2 - Math.Abs(dy)) / 16f;
                mask[y * Side + x] = v;
            }
    }
    static float Read(float[] m, float x, float y)
    {
        x = Math.Clamp(x, 0f, Side - 1.001f); y = Math.Clamp(y, 0f, Side - 1.001f);
        int ix = (int)x, iy = (int)y, i = iy * Side + ix; float fx = x - ix, fy = y - iy;
        return (m[i] * (1f - fx) + m[i + 1] * fx) * (1f - fy) + (m[i + Side] * (1f - fx) + m[i + Side + 1] * fx) * fy;
    }

    readonly float[] _house = new float[Side * Side], _thing = new float[Side * Side];
    readonly byte[] _dots = new byte[Side * Fine * Side * Fine * 4];
    void Ink(int was)
    {
        int n = Side * Fine, from = Math.Max(0, was - 3), tall = 0;
        foreach (float v in _h) if (v > Tall) tall++;
        Built = tall / (float)_h.Length;
        Soften(Tall, _house, from); Soften(Low, _thing, from);
        for (int y = from * Fine; y < _row * Fine; y++)
            for (int x = 0; x < n; x++)
            {
                float cx = (x + 0.5f) / Fine - 0.5f, cy = (y + 0.5f) / Fine - 0.5f;
                float house = Read(_house, cx, cy); int o = (y * n + x) * 4; byte a = 255; Color k;
                if (house > 0.5f)
                {
                    float up = _h[Math.Clamp((int)Math.Round(cy), 0, Side - 1) * Side + Math.Clamp((int)Math.Round(cx), 0, Side - 1)];
                    k = house < 0.68f ? Edge : Roof.Lerp(RoofHigh, Math.Clamp((up - 6f) / 14f, 0f, 1f));
                }
                else if (Read(_thing, cx, cy) > 0.45f) k = Wall;
                else if (Read(_house, cx - 1.1f, cy - 1.1f) > 0.5f) { k = Shade; a = 130; }   // the light comes from the north-west, as on old plans
                else { _dots[o + 3] = 0; continue; }
                _dots[o] = (byte)k.R8; _dots[o + 1] = (byte)k.G8; _dots[o + 2] = (byte)k.B8; _dots[o + 3] = a;
            }
        var img = Image.CreateFromData(n, n, false, Image.Format.Rgba8, _dots);
        if (Picture == null) Picture = ImageTexture.CreateFromImage(img); else Picture.Update(img);
    }
}
