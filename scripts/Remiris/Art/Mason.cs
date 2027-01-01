using System;
using System.Collections.Generic;
using Godot;
using Remiris.Core;

namespace Remiris.Art;

/// <summary>The surface a Mason face shows (art/toon/mason.gdshader works it out; ids must match).</summary>
public enum Pat { Plain, Plaster, Ashlar, Brick, Boards, Planks, Tiles, Thatch, Setts, Metal, Earth, Flags, Glass, Bark }

/// <summary>[DRAFT - Claude] 12/30. Builds scenery straight into two surfaces: everything solid, and everything that glows.
/// A dressed house, its trim, its roof and its lamps cost two draws however much is on it. Colours ride in the vertices.
/// Set <see cref="At"/> to move the frame the next shapes are laid in. Shapes are looks only: collision is the caller's.</summary>
public sealed class Mason
{
    sealed class Surf { public readonly List<Vector3> V = new(), N = new(); public readonly List<Vector2> U = new(); public readonly List<Color> C = new(); public readonly List<int> I = new(); }
    readonly Surf _solid = new(), _glow = new();
    public Transform3D At = Transform3D.Identity;
    public readonly RandomNumberGenerator Rng;
    public Mason(int seed) { Rng = new RandomNumberGenerator { Seed = (ulong)(seed * 104729 + 11) }; }
    public int Triangles => (_solid.I.Count + _glow.I.Count) / 3;
    public float R(float a, float b) => Rng.RandfRange(a, b);
    public bool Chance(float p) => Rng.Randf() < p;

    static ShaderMaterial _solidMat, _glowMat;
    static ShaderMaterial Load(string f) => new() { Shader = EngineCalls.Load<Shader>($"res://art/toon/{f}.gdshader") };
    public static ShaderMaterial SolidMat => _solidMat ??= Load("mason");
    public static ShaderMaterial GlowMat => _glowMat ??= Load("mason_glow");
    /// <summary>The same surfaces for a CSG wall: one colour, the pattern taken from object space.</summary>
    public static ShaderMaterial Wall(Color c, Pat p)
    {
        var m = Load("mason");
        m.SetShaderParameter("base", c); m.SetShaderParameter("kind", (float)(int)p);
        return m;
    }
    static float _night = -1f;
    /// <summary>Windows light at dusk and go dark in the morning, all at once and for nothing: one number on a shared material.</summary>
    public static void Hour(float h)
    {
        float n = h < 12f ? 1f - Mathf.SmoothStep(6f, 7.5f, h) : Mathf.SmoothStep(16f, 18f, h);
        if (Mathf.Abs(n - _night) < 0.02f) return;
        _night = n; RenderingServer.GlobalShaderParameterSet("rm_night", Mathf.Lerp(0.06f, 1f, n));
    }

    public void Frame(Transform3D at, Action build) { var was = At; At = was * at; build(); At = was; }
    public void Frame(Vector3 at, float yaw, Action build) => Frame(new Transform3D(new Basis(Vector3.Up, yaw), at), build);

    void Put(Surf s, Vector3 a, Vector3 b, Vector3 c, Vector3 d, bool four, Color low, Color high, float alpha, bool unitUv)
    {   // a b c d run counter-clockwise seen from the front; a-b is the lower edge
        a = At * a; b = At * b; c = At * c; d = At * d;
        var n = (b - a).Cross((four ? c : c) - a).Normalized();
        if (n == Vector3.Zero) n = Vector3.Up;
        int i = s.V.Count;
        var u = (b - a); float len = Mathf.Max(0.0001f, u.Length()); u /= len;
        var v = n.Cross(u);
        // metres along the face, from the frame's own origin, so courses run on from one face to the next
        float ou = a.Dot(u), ov = Mathf.Abs(n.Y) > 0.98f ? a.Dot(v) : a.Y;
        Vector2 Uv(Vector3 p) => new(ou + (p - a).Dot(u), ov + (p - a).Dot(v));
        void One(Vector3 p, Color col, Vector2 unit) { s.V.Add(p); s.N.Add(n); s.U.Add(unitUv ? unit : Uv(p)); s.C.Add(col with { A = alpha }); }
        One(a, low, new(0, 0)); One(b, low, new(1, 0)); One(c, high, new(1, 1)); if (four) One(d, high, new(0, 1));
        s.I.Add(i); s.I.Add(i + 2); s.I.Add(i + 1);
        if (four) { s.I.Add(i); s.I.Add(i + 3); s.I.Add(i + 2); }
    }

    static Color Dim(Color c, float k) => new(c.R * k, c.G * k, c.B * k);
    public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color col, Pat p, float low = 1f, float high = 1f) => Put(_solid, a, b, c, d, true, Dim(col, low), Dim(col, high), (int)p / 16f, false);
    public void Tri(Vector3 a, Vector3 b, Vector3 c, Color col, Pat p, float low = 1f, float high = 1f) => Put(_solid, a, b, c, c, false, Dim(col, low), Dim(col, high), (int)p / 16f, false);
    /// <summary>A face that glows. A window goes dark by day; a lamp does not.</summary>
    public void Shine(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color col, bool window)
    {
        if (Lit == null) { Put(_glow, a, b, c, d, true, col, col, window ? 0.5f : 1f, true); return; }
        Quad(a, b, c, d, new Color("#2A3444"), Pat.Glass); var was = Lit.At; Lit.At = At; var o = (b - a).Cross(c - a).Normalized() * 0.012f; Lit.Shine(a + o, b + o, c + o, d + o, col, window); Lit.At = was;
    }
    /// <summary>12/31: set while a house is laid that may stand empty: its lights go here and dark glass goes in their place.</summary>
    public Mason Lit;
    /// <summary>Adds what glows in another one.</summary>
    public void TakeGlow(Mason o)
    {
        int n = _glow.V.Count; _glow.V.AddRange(o._glow.V); _glow.N.AddRange(o._glow.N); _glow.U.AddRange(o._glow.U); _glow.C.AddRange(o._glow.C); foreach (int i in o._glow.I) _glow.I.Add(n + i);
    }

    /// <summary>A quad with its own colour at each corner (ground that runs from burnt to mended).</summary>
    public void Blend(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color ca, Color cb, Color cc, Color cd, Pat p)
    {
        int i = _solid.V.Count;
        Put(_solid, a, b, c, d, true, ca, cc, (int)p / 16f, false);
        _solid.C[i + 1] = cb with { A = (int)p / 16f }; _solid.C[i + 3] = cd with { A = (int)p / 16f };
    }

    /// <summary>12/30: a face of a rounded thing: a normal, a colour and a place in the pattern at each corner, so the light runs on
    /// from one face to the next and no seam shows. Corners counter-clockwise seen from the front.</summary>
    public void Soft(Vector3[] at, Vector3[] n, Color[] c, Vector2[] uv, Pat p)
    {
        int i = _solid.V.Count;
        for (int k = 0; k < 4; k++) { _solid.V.Add(At * at[k]); _solid.N.Add((At.Basis * n[k]).Normalized()); _solid.U.Add(uv[k]); _solid.C.Add(c[k] with { A = (int)p / 16f }); }
        foreach (int k in SoftOrder) _solid.I.Add(i + k);
    }
    static readonly int[] SoftOrder = { 0, 2, 1, 0, 3, 2 };

    /// <summary>A box by its middle. <paramref name="low"/> darkens its foot (damp, grime, shade under eaves is 'high').</summary>
    public void Box(Vector3 size, Vector3 at, Color col, Pat p = Pat.Plain, float low = 1f, float high = 1f, Vector3 rot = default) => Solid(size, at, col, p, low, high, rot, false);
    public void Lamp(Vector3 size, Vector3 at, Color col, Vector3 rot = default) => Solid(size, at, col, Pat.Plain, 1f, 1f, rot, true);
    void Solid(Vector3 size, Vector3 at, Color col, Pat p, float low, float high, Vector3 rot, bool glow)
    {
        var was = At;
        At = was * new Transform3D(rot == default ? Basis.Identity : Basis.FromEuler(rot), at);
        var h = size * 0.5f;
        for (int s = 0; s < 6; s++)
        {
            var (n, u, v) = s switch
            {
                0 => (Vector3.Back, Vector3.Right, Vector3.Up), 1 => (Vector3.Forward, Vector3.Left, Vector3.Up),
                2 => (Vector3.Right, Vector3.Forward, Vector3.Up), 3 => (Vector3.Left, Vector3.Back, Vector3.Up),
                4 => (Vector3.Up, Vector3.Right, Vector3.Forward), _ => (Vector3.Down, Vector3.Right, Vector3.Back),
            };
            Vector3 P(float a, float b) => (n + u * a + v * b) * h;
            float lo = s == 4 ? high : s == 5 ? low * 0.7f : low, hi = s == 5 ? low * 0.7f : high;
            if (glow) Shine(P(-1, -1), P(1, -1), P(1, 1), P(-1, 1), col, false);
            else Quad(P(-1, -1), P(1, -1), P(1, 1), P(-1, 1), col, p, lo, hi);
        }
        At = was;
    }

    /// <summary>A round thing standing on its foot: <paramref name="at"/> is the middle of its base.</summary>
    public void Drum(float r0, float r1, float h, Vector3 at, Color col, Pat p = Pat.Plain, int sides = 8, float low = 1f, float high = 1f, bool cap = true)
    {
        for (int i = 0; i < sides; i++)
        {
            float a = Mathf.Tau * i / sides, b = Mathf.Tau * (i + 1) / sides;
            Vector3 A = new(Mathf.Sin(a), 0, Mathf.Cos(a)), B = new(Mathf.Sin(b), 0, Mathf.Cos(b)), up = Vector3.Up * h;
            if (r1 > 0.001f) Quad(at + A * r0, at + B * r0, at + B * r1 + up, at + A * r1 + up, col, p, low, high);
            else Tri(at + A * r0, at + B * r0, at + up, col, p, low, high);
            if (cap && r1 > 0.001f) Tri(at + up + A * r1, at + up + B * r1, at + up, col, p, high, high);
        }
    }

    /// <summary>A rounded lump by its middle: a clipped bush, a lamp globe.</summary>
    public void Ball(Vector3 r, Vector3 at, Color col, Pat p = Pat.Plain, bool glow = false, int sides = 8, int rings = 4, float rough = 0f)
    {
        var pts = new Vector3[rings + 1, sides];
        for (int j = 0; j <= rings; j++)
            for (int i = 0; i < sides; i++)
            {
                float t = Mathf.Pi * j / rings, a = Mathf.Tau * (i + (j % 2) * 0.5f) / sides, k = j == 0 || j == rings ? 1f : 1f + R(-rough, rough);
                pts[j, i] = at + new Vector3(Mathf.Sin(t) * Mathf.Sin(a), -Mathf.Cos(t), Mathf.Sin(t) * Mathf.Cos(a)) * r * k;
            }
        for (int j = 0; j < rings; j++)
            for (int i = 0; i < sides; i++)
            {
                int q = (i + 1) % sides, off = j % 2 == 0 ? 0 : 1;
                Vector3 a = pts[j, i], b = pts[j, q], c = pts[j + 1, q], d = pts[j + 1, i];
                float lo = Mathf.Lerp(0.6f, 1.05f, j / (float)rings), hi = Mathf.Lerp(0.6f, 1.05f, (j + 1f) / rings);
                if (glow) { if (j == 0) Shine(a, c, d, d, col, false); else Shine(a, b, j == rings - 1 ? d : c, d, col, false); }
                else if (j == 0) Tri(a, c, d, col, p, hi, hi);
                else if (j == rings - 1) Tri(a, b, d, col, p, lo, hi);
                else Quad(a, b, c, d, col, p, lo, hi);
            }
    }

    /// <summary>12/31: a ball with no seams, for wet and worn things: <paramref name="lumps"/> swells it in slow waves.</summary>
    public void Round(Vector3 r, Vector3 at, Color col, Pat p = Pat.Plain, int sides = 14, int rings = 8, float lumps = 0f, float low = 0.6f)
    {
        float w1 = R(0f, 6f), w2 = R(0f, 6f);
        Vector3 On(int j, int i)
        {
            float t = Mathf.Pi * j / rings, a = Mathf.Tau * i / sides, k = 1f + lumps * Mathf.Sin(t) * (Mathf.Sin(a * 3f + w1 + t * 2f) + 0.7f * Mathf.Sin(a * 2f - w2 + t * 3f));
            return at + new Vector3(Mathf.Sin(t) * Mathf.Sin(a), -Mathf.Cos(t), Mathf.Sin(t) * Mathf.Cos(a)) * r * k;
        }
        Vector3 N(int j, int i) { if (j == 0) return Vector3.Down; if (j == rings) return Vector3.Up; return (On(j, i + 1) - On(j, i - 1)).Cross(On(j + 1, i) - On(j - 1, i)).Normalized(); }
        Color Tone(int j) => col.Darkened(Mathf.Clamp(1f - Mathf.Lerp(low, 1f, j / (float)rings), 0f, 1f));
        for (int j = 0; j < rings; j++) for (int i = 0; i < sides; i++)
            Soft(new[] { On(j, i), On(j, i + 1), On(j + 1, i + 1), On(j + 1, i) }, new[] { N(j, i), N(j, i + 1), N(j + 1, i + 1), N(j + 1, i) }, new[] { Tone(j), Tone(j), Tone(j + 1), Tone(j + 1) }, new Vector2[] { new(i * 0.3f, j * 0.3f), new((i + 1) * 0.3f, j * 0.3f), new((i + 1) * 0.3f, (j + 1) * 0.3f), new(i * 0.3f, (j + 1) * 0.3f) }, p);
    }

    /// <summary>A sloping roof face in overlapping courses: a-b the eave, c-d the ridge. A triangle when c and d meet.</summary>
    public void Slope(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color col, Pat p, int courses, float lip = 0.07f)
    {
        var n = (b - a).Cross((c == b ? d : c) - a).Normalized();
        for (int i = 0; i < courses; i++)
        {
            float t = i / (float)courses, u = (i + 1f) / courses;
            Vector3 l0 = a.Lerp(d, t), r0 = b.Lerp(c, t), l1 = a.Lerp(d, u), r1 = b.Lerp(c, u), o = n * lip;
            float k = 0.9f + 0.16f * Rng.Randf();
            var tone = Dim(col, k);
            if (l1.DistanceTo(r1) < 0.02f) Tri(l0 + o, r0 + o, l1, tone, p, 1.04f, 0.94f);
            else Quad(l0 + o, r0 + o, r1, l1, tone, p, 1.04f, 0.94f);
            Quad(l0, r0, r0 + o, l0 + o, tone, Pat.Plain, 0.5f, 0.55f);
        }
    }

    /// <summary>A bent, tapering limb through the points: roots, ropes, pipes.</summary>
    public void Limb(IReadOnlyList<Vector3> pts, float r0, float r1, Color col, Pat p = Pat.Plain, int sides = 5)
    {
        Vector3[] Ring(int i)
        {
            var way = (pts[Math.Min(i + 1, pts.Count - 1)] - pts[Math.Max(i - 1, 0)]).Normalized();
            var x = way.Cross(Mathf.Abs(way.Y) > 0.9f ? Vector3.Right : Vector3.Up).Normalized(); var y = way.Cross(x);
            float r = Mathf.Lerp(r0, r1, i / (float)(pts.Count - 1));
            var o = new Vector3[sides];
            for (int k = 0; k < sides; k++) { float a = Mathf.Tau * k / sides; o[k] = pts[i] + (x * Mathf.Cos(a) + y * Mathf.Sin(a)) * r; }
            return o;
        }
        var was = Ring(0);
        for (int i = 1; i < pts.Count; i++)
        {
            var now = Ring(i);
            for (int k = 0; k < sides; k++) { int q = (k + 1) % sides; Quad(was[k], was[q], now[q], now[k], col, p); }
            was = now;
        }
    }

    /// <summary>A line of light lying on the ground or a wall.</summary>
    public void Seam(Vector3 a, Vector3 b, Vector3 up, float wide, Color col)
    {
        var s = (b - a).Cross(up).Normalized() * wide * 0.5f;
        Shine(a + s, a - s, b - s * 0.4f, b + s * 0.4f, col, false);
        // drawn from both sides: which way round the line runs is up to the caller's dice
        Shine(a - s, a + s, b + s * 0.4f, b - s * 0.4f, col, false);
    }

    /// <summary>A rope hung between two points, sagging, with lamps along it (the city's own festoon: glass and iron, no cloth).</summary>
    public void LampString(Vector3 a, Vector3 b, float sag, int lamps, Color rope, Color light)
    {
        const int n = 10;
        Vector3 P(float t) => a.Lerp(b, t) + Vector3.Down * sag * 4f * t * (1f - t);
        var pts = new Vector3[n + 1]; for (int i = 0; i <= n; i++) pts[i] = P(i / (float)n);
        Limb(pts, 0.022f, 0.022f, rope, Pat.Plain, 3);
        for (int i = 0; i < lamps; i++)
        {
            var at = P((i + 0.5f) / lamps);
            Box(new Vector3(0.1f, 0.07f, 0.1f), at + Vector3.Down * 0.06f, rope);
            Ball(new Vector3(0.115f, 0.14f, 0.115f), at + Vector3.Down * 0.22f, light, glow: true, sides: 6, rings: 4);
        }
    }

    /// <summary>The meshes, under a node. The glowing part throws no shadow.</summary>
    public MeshInstance3D Build(Node3D parent, float range = 450f)
    {
        MeshInstance3D One(Surf s, Material m, string name, bool again = false)
        {
            if (s.I.Count == 0) return null;
            var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max);
            a[(int)Mesh.ArrayType.Vertex] = s.V.ToArray(); a[(int)Mesh.ArrayType.Normal] = s.N.ToArray(); a[(int)Mesh.ArrayType.TexUV] = s.U.ToArray();
            a[(int)Mesh.ArrayType.Color] = s.C.ToArray(); a[(int)Mesh.ArrayType.Index] = s.I.ToArray();
            var mesh = new ArrayMesh(); mesh.Surface(Mesh.PrimitiveType.Triangles, a); GC.KeepAlive(a);
            // 12/31: KeepAlive because C# may free a Godot array while the engine still reads it, in optimised builds. Without it about one packaged start in
            // seven lost a piece here ("p_arrays.size() != ARRAY_MAX") and some died. Every place that makes or reads mesh arrays needs it. A lost piece is made again.
            if (mesh.GetSurfaceCount() == 0) { if (again) return null; GD.Print($"[mason] {name} came back empty, once more"); return One(s, m, name, true); }
            mesh.SurfaceSetMaterial(0, m);
            return new MeshInstance3D { Name = name, Mesh = mesh, VisibilityRangeEnd = range };
        }
        var solid = One(_solid, SolidMat, "Merged");
        var glow = One(_glow, GlowMat, "Glow");
        if (glow != null) glow.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        if (solid == null) { if (glow != null) parent.AddChild(glow); return glow; }
        parent.AddChild(solid); if (glow != null) solid.AddChild(glow);
        return solid;
    }
}
