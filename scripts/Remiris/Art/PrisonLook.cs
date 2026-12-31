using System;
using System.Collections.Generic;
using Godot;

namespace Remiris.Art;

/// <summary>[DRAFT - Claude] 12/31: the shapes of the moon prison, after the art note Moon_prison_concept_v2: pale stone without a joint, black
/// stone ribs in even rows, thin white seams of light beside them, and black Cult iron bolted on by hand. Looks only; collision is the caller's.</summary>
public static class PrisonLook
{
    public static readonly Color Pale = new("#DAD3C4"), PaleLow = new("#9C9A9B"), Floor = new("#B5B0A8"), Black = new("#202024"), BlackLit = new("#34343A"), Iron = new("#2A2A2E"), Rust = new("#5A3B2C"),
        Light = new("#E6EEFF"), White = new("#D6DCE6"), Sludge = new("#0B090E"), Ember = new("#C2371E"), Warm = new("#8A5A3C");
    static readonly Vector3 Up = Vector3.Up;
    static Color Dim(Color c, float k) => new(c.R * k, c.G * k, c.B * k);

    /// <summary>A quad that shows its front to <paramref name="n"/>, whichever way its corners were given.</summary>
    public static void Face(Mason m, Vector3[] p, Vector3[] n, Color[] c, Pat pat)
    {
        if ((p[1] - p[0]).Cross(p[2] - p[0]).Dot(n[0]) + (p[2] - p[0]).Cross(p[3] - p[0]).Dot(n[0]) < 0f) { p = new[] { p[0], p[3], p[2], p[1] }; n = new[] { n[0], n[3], n[2], n[1] }; c = new[] { c[0], c[3], c[2], c[1] }; }
        var uv = new Vector2[4]; for (int i = 0; i < 4; i++) uv[i] = Mathf.Abs(n[i].Y) > 0.8f ? new(p[i].X, p[i].Z) : Mathf.Abs(n[i].X) > Mathf.Abs(n[i].Z) ? new(p[i].Z, p[i].Y) : new(p[i].X, p[i].Y);
        m.Soft(p, n, c, uv, pat);
    }
    static void Flat(Mason m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, Color low, Color high, Pat pat) => Face(m, new[] { a, b, c, d }, new[] { n, n, n, n }, new[] { low, low, high, high }, pat);

    /// <summary>The line of a nave, foot to foot over the crown: upright to the spring, then half an ellipse. Points and the way each faces in.</summary>
    public static (Vector2 p, Vector2 n)[] Line(float half, float high, float spring, int arc = 20)
    {
        var o = new List<(Vector2, Vector2)> { (new(-half, 0f), new(1f, 0f)), (new(-half, spring * 0.5f), new(1f, 0f)) };
        for (int i = 0; i <= arc; i++) { float a = Mathf.Pi * (1f - i / (float)arc); var at = new Vector2(half * Mathf.Cos(a), spring + (high - spring) * Mathf.Sin(a)); o.Add((at, -new Vector2(Mathf.Cos(a) / half, Mathf.Sin(a) / (high - spring)).Normalized())); }
        o.Add((new(half, spring * 0.5f), new(-1f, 0f))); o.Add((new(half, 0f), new(-1f, 0f)));
        return o.ToArray();
    }

    /// <summary>The walls and roof of a nave from z0 to z1, its floor following <paramref name="rise"/>. The stone gets whiter where <paramref name="skin"/> says so.</summary>
    public static void Nave(Mason m, (Vector2 p, Vector2 n)[] line, float z0, float z1, float step, Func<float, float> rise, Func<float, Color> skin)
    {
        int n = Mathf.Max(1, Mathf.RoundToInt((z1 - z0) / step)); float top = 0f; foreach (var l in line) top = Mathf.Max(top, l.p.Y);
        for (int j = 0; j < n; j++) for (int i = 0; i + 1 < line.Length; i++)
        {
            float a = Mathf.Lerp(z0, z1, j / (float)n), b = Mathf.Lerp(z0, z1, (j + 1f) / n);
            Vector3 P(int k, float z) => new(line[k].p.X, line[k].p.Y + rise(z), z); Vector3 N(int k) => new(line[k].n.X, line[k].n.Y, 0f);
            Color T(int k, float z) { float u = line[k].p.Y / top; return Dim(skin(z), Mathf.Lerp(0.78f, 1f, Mathf.Clamp(u * 4f, 0f, 1f)) * Mathf.Lerp(1f, 0.62f, u * u)); }
            Face(m, new[] { P(i, a), P(i + 1, a), P(i + 1, b), P(i, b) }, new[] { N(i), N(i + 1), N(i + 1), N(i) }, new[] { T(i, a), T(i + 1, a), T(i + 1, b), T(i, b) }, Pat.Plain);
        }
    }

    /// <summary>One black rib standing in from the nave's line, with a seam of light down each side.</summary>
    public static void Rib(Mason m, (Vector2 p, Vector2 n)[] line, float z, float wide, float deep, float lift, bool lit, float seam = 0.05f)
    {
        float h = wide * 0.5f; Vector3 O(int k, float d, float dz) => new(line[k].p.X + line[k].n.X * d, line[k].p.Y + line[k].n.Y * d + lift, z + dz);
        for (int i = 0; i + 1 < line.Length; i++)
        {
            Vector3 n0 = new(line[i].n.X, line[i].n.Y, 0f), n1 = new(line[i + 1].n.X, line[i + 1].n.Y, 0f);
            Face(m, new[] { O(i, deep, -h * 0.7f), O(i + 1, deep, -h * 0.7f), O(i + 1, deep, h * 0.7f), O(i, deep, h * 0.7f) }, new[] { n0, n1, n1, n0 }, new[] { BlackLit, BlackLit, BlackLit, BlackLit }, Pat.Plain);
            foreach (float s in new[] { -1f, 1f })
            {
                var side = new Vector3(0f, 0f, s); Vector3 s0 = (side + n0 * 0.4f).Normalized(), s1 = (side + n1 * 0.4f).Normalized();
                Face(m, new[] { O(i, 0f, s * h), O(i + 1, 0f, s * h), O(i + 1, deep, s * h * 0.7f), O(i, deep, s * h * 0.7f) }, new[] { s0, s1, s1, s0 }, new[] { Black, Black, BlackLit, BlackLit }, Pat.Plain);
                if (lit) Strip(m, O(i, 0.02f, s * (h + 0.05f)), O(i + 1, 0.02f, s * (h + 0.05f)), O(i + 1, 0.02f, s * (h + 0.05f + seam)), O(i, 0.02f, s * (h + 0.05f + seam)), n0, Light);
            }
        }
        foreach (float s in new[] { 0, line.Length - 1 }) { var f = line[(int)s]; m.Box(new(deep * 2f, 0.55f, wide * 1.35f), new(f.p.X + f.n.X * deep * 0.35f, 0.27f + lift, z), Black, Pat.Plain, 0.8f, 1.15f); }
    }
    /// <summary>A glowing quad facing <paramref name="n"/>.</summary>
    public static void Strip(Mason m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, Color col) { if ((b - a).Cross(c - a).Dot(n) < 0f) m.Shine(a, d, c, b, col, false); else m.Shine(a, b, c, d, col, false); }

    /// <summary>The wall that ends a nave: from its line in to a doorway (none: <paramref name="dw"/> 0 shuts it). It faces <paramref name="look"/> (+1 = to +z).</summary>
    public static void End(Mason m, (Vector2 p, Vector2 n)[] line, float z, float look, float dw, float dh, float sill, float lift, Color col, bool frame)
    {
        var n = new Vector3(0f, 0f, look); int N = line.Length - 1; float top = 0f; foreach (var l in line) top = Mathf.Max(top, l.p.Y);
        Vector2 Door(int i)
        {   // the same share of the way round the doorway
            float t = i / (float)N, h = dw * 0.5f; if (dw <= 0f) return new(0f, 0f);
            return t < 0.34f ? new(-h, sill + dh * t / 0.34f) : t > 0.66f ? new(h, sill + dh * (1f - t) / 0.34f) : new(Mathf.Lerp(-h, h, (t - 0.34f) / 0.32f), sill + dh);
        }
        Vector3 P(Vector2 v) => new(v.X, v.Y + lift, z); Color T(Vector2 v) => Dim(col, Mathf.Lerp(0.95f, 0.62f, Mathf.Clamp(v.Y / top, 0f, 1f)));
        for (int i = 0; i < N; i++)
        {
            Vector2 a = line[i].p, b = line[i + 1].p, c = Door(i + 1), d = Door(i); const int rings = 3;
            for (int r = 0; r < rings; r++) { Vector2 a0 = a.Lerp(d, r / (float)rings), b0 = b.Lerp(c, r / (float)rings), c0 = b.Lerp(c, (r + 1f) / rings), d0 = a.Lerp(d, (r + 1f) / rings); Face(m, new[] { P(a0), P(b0), P(c0), P(d0) }, new[] { n, n, n, n }, new[] { T(a0), T(b0), T(c0), T(d0) }, Pat.Plain); }
        }
        if (dw > 0f)
        {   // the corners of the doorway, cut by the share above, and the wall under a high sill
            float h = dw * 0.5f; foreach (float s in new[] { -1f, 1f }) Flat(m, P(new(s * h, sill + dh)), P(new(s * (h + 0.7f), sill + dh)), P(new(s * (h + 0.7f), sill + dh + 0.7f)), P(new(s * h, sill + dh + 0.7f)), n, T(new(0f, dh)), T(new(0f, dh)), Pat.Plain);
            if (sill > 0.1f) Flat(m, P(new(-line[^1].p.X, 0f)), P(new(line[^1].p.X, 0f)), P(new(h, sill)), P(new(-h, sill)), n, T(Vector2.Zero), T(new(0f, sill)), Pat.Plain);
        }
        if (frame && dw > 0f) m.Frame(new Vector3(0f, sill + lift, z), look > 0f ? 0f : Mathf.Pi, () => Portal(m, dw, dh));
    }

    /// <summary>A doorway in black stone, faces +z: two jambs, a lintel with a round boss, and the light that leaks round it.</summary>
    public static void Portal(Mason m, float w, float h)
    {
        float t = 0.7f, x = w * 0.5f + t * 0.5f;
        foreach (float s in new[] { -1f, 1f }) { m.Box(new(t, h + t, 0.5f), new(s * x, (h + t) * 0.5f, 0.2f), Black, Pat.Plain, 1.2f, 0.9f); m.Box(new(t * 1.35f, 0.7f, 0.8f), new(s * x, 0.35f, 0.3f), Black, Pat.Plain); m.Lamp(new(0.05f, h, 0.04f), new(s * (w * 0.5f + 0.06f), h * 0.5f, 0.46f), Light); }
        m.Box(new(w, t, 0.5f), new(0f, h + t * 0.5f, 0.2f), Black, Pat.Plain); m.Lamp(new(w, 0.05f, 0.04f), new(0f, h + 0.06f, 0.46f), Light);
        m.Frame(new Transform3D(Basis.FromEuler(new(Mathf.Pi * 0.5f, 0f, 0f)), new(0f, h + t * 0.5f, 0.45f)), () => { m.Drum(0.8f, 0.66f, 0.22f, Vector3.Zero, BlackLit, Pat.Plain, 16); m.Drum(0.3f, 0.24f, 0.28f, Vector3.Zero, White, Pat.Plain, 12); });
    }

    /// <summary>The floor of a nave: pale stone, a black band under each rib, and a line of light where the wall stands on it.</summary>
    public static void Ground(Mason m, float half, float z0, float z1, Func<float, float> rise, float ribs, float first, Color col, bool lit)
    {
        int n = Mathf.Max(1, Mathf.RoundToInt((z1 - z0) / 4f));
        for (int j = 0; j < n; j++) for (int i = 0; i < 4; i++)
        {
            float a = Mathf.Lerp(z0, z1, j / (float)n), b = Mathf.Lerp(z0, z1, (j + 1f) / n), u = Mathf.Lerp(-half, half, i / 4f), v = Mathf.Lerp(-half, half, (i + 1f) / 4f); Color T(float x) => Dim(col, Mathf.Lerp(1f, 0.72f, Mathf.Abs(x) / half));
            Face(m, new Vector3[] { new(u, rise(a) + 0.02f, a), new(v, rise(a) + 0.02f, a), new(v, rise(b) + 0.02f, b), new(u, rise(b) + 0.02f, b) }, new[] { Up, Up, Up, Up }, new[] { T(u), T(v), T(v), T(u) }, Pat.Plaster);
        }
        if (ribs > 0f) for (float z = first; z < z1 - 0.3f; z += ribs) Flat(m, new(-half, rise(z - 0.35f) + 0.035f, z - 0.35f), new(half, rise(z - 0.35f) + 0.035f, z - 0.35f), new(half, rise(z + 0.35f) + 0.035f, z + 0.35f), new(-half, rise(z + 0.35f) + 0.035f, z + 0.35f), Up, BlackLit, BlackLit, Pat.Plain);
        if (lit) foreach (float s in new[] { -1f, 1f }) for (int j = 0; j < n; j++)
        {
            float a = Mathf.Lerp(z0, z1, j / (float)n), b = Mathf.Lerp(z0, z1, (j + 1f) / n), x = s * (half - 0.42f), x2 = s * (half - 0.48f);
            Strip(m, new(x, rise(a) + 0.04f, a), new(x2, rise(a) + 0.04f, a), new(x2, rise(b) + 0.04f, b), new(x, rise(b) + 0.04f, b), Up, Light);
        }
    }

    /// <summary>A block the level already has, in this place's stone or iron.</summary>
    public static void Retrace(Mason m, CsgBox3D b, Node3D frame, Color c, Pat p, float low = 0.8f, float high = 1.1f) => m.Frame(frame.GlobalTransform.AffineInverse() * b.GlobalTransform, () => m.Box(b.Size, Vector3.Zero, c, p, low, high));

    /// <summary>Black that came through the stone: a run down a wall that faces +z, wide at the top, with drips.</summary>
    public static void Seep(Mason m, float high, float wide, int runs)
    {
        for (int i = 0; i < runs; i++)
        {
            float x = m.R(-wide, wide) * 0.5f, top = high * m.R(0.55f, 1f), foot = i % 3 == 0 ? 0f : high * m.R(0f, 0.4f); var pts = new List<Vector3>();
            for (int k = 0; k <= 7; k++) pts.Add(new(x + Mathf.Sin(k * 1.3f + i) * 0.12f, Mathf.Lerp(top, foot, k / 7f), 0.02f));
            m.Limb(pts, m.R(0.1f, 0.2f), 0.05f, Sludge, Pat.Glass, 5); m.Round(new(0.14f, 0.22f, 0.1f), pts[^1], Sludge, Pat.Glass, 8, 5);
        }
    }

    /// <summary>A hand pressed into the wall (faces +z): palm and fingers, dark, or alight.</summary>
    public static void Hand(Mason m, bool lit)
    {
        void Dab(Vector3 r, Vector3 at, float turn) => m.Frame(new Transform3D(Basis.FromEuler(new(0f, 0f, turn)), at), () => m.Ball(r, Vector3.Zero, lit ? Light : PaleLow.Darkened(0.35f), Pat.Plain, lit, 7, 4));
        Dab(new(0.09f, 0.1f, 0.015f), Vector3.Zero, 0f); for (int i = 0; i < 4; i++) Dab(new(0.018f, 0.075f, 0.012f), new(-0.065f + i * 0.043f, 0.15f - Mathf.Abs(i - 1.5f) * 0.014f, 0f), (1.5f - i) * 0.09f); Dab(new(0.02f, 0.06f, 0.012f), new(-0.115f, 0.03f, 0f), 0.8f);
    }

    // ------------------------------------------------------------------ the window room
    /// <summary>The dome over the window room: half a great egg lying on its side, its open end the window (z = <paramref name="deep"/>), its other end the door.
    /// a runs over it from one side of the floor to the other, t from the window back to the door.</summary>
    public static Vector3 Dome(float a, float t, float half, float high, float deep)
    {
        float s = Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Pow(t, 3f)), 1f / 3f), ang = a * Mathf.Pi; return new(half * Mathf.Cos(ang) * s, high * Mathf.Sin(ang) * s, deep * (1f - t));
    }
    /// <summary>Its stone. Returns what stands low enough to walk into.</summary>
    public static List<Vector3> DomeShell(Mason m, float half, float high, float deep, float doorW, float doorH, int A = 48, int T = 30)
    {
        var solid = new List<Vector3>(); var eye = new Vector3(0f, high * 0.25f, deep * 0.6f);
        float Tt(int j) => 1f - Mathf.Pow(1f - j / (float)T, 2.2f);   // finer towards the door, where it turns
        Vector3 N(float a, float t) { const float e = 0.004f; float t0 = Mathf.Clamp(t, 0.01f, 0.995f); var n = (Dome(a + e, t0, half, high, deep) - Dome(a - e, t0, half, high, deep)).Cross(Dome(a, t0 + e, half, high, deep) - Dome(a, t0 - e, half, high, deep)).Normalized(); return n.Dot(eye - Dome(a, t0, half, high, deep)) < 0f ? -n : n; }
        for (int j = 0; j < T; j++) for (int i = 0; i < A; i++)
        {
            var c = new (float a, float t)[] { (i / (float)A, Tt(j)), ((i + 1f) / A, Tt(j)), ((i + 1f) / A, Tt(j + 1)), (i / (float)A, Tt(j + 1)) }; var p = new Vector3[4]; var n = new Vector3[4]; var col = new Color[4];
            for (int k = 0; k < 4; k++) { p[k] = Dome(c[k].a, c[k].t, half, high, deep); n[k] = N(c[k].a, c[k].t); float u = Mathf.Clamp(p[k].Y / high, 0f, 1f); col[k] = Dim(BlackLit.Lerp(PaleLow, 0.45f), Mathf.Lerp(1.25f, 0.7f, u)); }
            bool door = true; foreach (var q in p) door &= Mathf.Abs(q.X) < doorW * 0.5f + 4f && q.Y < doorH + 4f && q.Z < 2f; if (door) continue;
            Face(m, p, n, col, Pat.Plaster);
            if (Mathf.Min(Mathf.Min(p[0].Y, p[1].Y), Mathf.Min(p[2].Y, p[3].Y)) < 9f) { solid.Add(p[0]); solid.Add(p[1]); solid.Add(p[2]); solid.Add(p[0]); solid.Add(p[2]); solid.Add(p[3]); }
        }
        return solid;
    }
    /// <summary>A rib over the dome along a, from the window's rim to the door.</summary>
    public static void DomeRib(Mason m, float a, float half, float high, float deep, float wide, float inn, bool lit)
    {
        const int n = 26; var eye = new Vector3(0f, high * 0.3f, deep * 0.55f); var pts = new Vector3[n + 1]; var ins = new Vector3[n + 1]; var side = new Vector3[n + 1]; float last = lit ? 0.985f : 0.93f;
        for (int k = 0; k <= n; k++) { float t = last * (1f - Mathf.Pow(1f - k / (float)n, 1.8f)); pts[k] = Dome(a, t, half, high, deep); var way = (Dome(a, Mathf.Min(0.999f, t + 0.004f), half, high, deep) - Dome(a, Mathf.Max(0f, t - 0.004f), half, high, deep)).Normalized(); ins[k] = (eye - pts[k]); ins[k] = (ins[k] - way * ins[k].Dot(way)).Normalized(); side[k] = way.Cross(ins[k]).Normalized(); }
        for (int k = 0; k < n; k++)
        {
            float W(int i) => wide * Mathf.Lerp(1f, 0.3f, i / (float)n); float D(int i) => inn * Mathf.Lerp(1f, 0.35f, i / (float)n);
            Vector3 P(int i, float s, float d) => pts[i] + side[i] * s * W(i) + ins[i] * d * D(i);
            Face(m, new[] { P(k, -0.35f, 1f), P(k, 0.35f, 1f), P(k + 1, 0.35f, 1f), P(k + 1, -0.35f, 1f) }, new[] { ins[k], ins[k], ins[k + 1], ins[k + 1] }, new[] { BlackLit, BlackLit, BlackLit, BlackLit }, Pat.Plain);
            foreach (float s in new[] { -1f, 1f })
            {
                Vector3 n0 = (side[k] * s + ins[k] * 0.4f).Normalized(), n1 = (side[k + 1] * s + ins[k + 1] * 0.4f).Normalized();
                Face(m, new[] { P(k, s * 0.5f, -0.3f), P(k, s * 0.35f, 1f), P(k + 1, s * 0.35f, 1f), P(k + 1, s * 0.5f, -0.3f) }, new[] { n0, n0, n1, n1 }, new[] { Black, BlackLit, BlackLit, Black }, Pat.Plain);
                if (lit) Strip(m, P(k, s * 0.56f, 0.12f), P(k, s * 0.66f, 0.12f), P(k + 1, s * 0.66f, 0.12f), P(k + 1, s * 0.56f, 0.12f), ins[k], Light);
            }
        }
    }

    /// <summary>The window's stone: a rim, two arcs inside it and spokes between them, standing in the plane z = 0 of the frame, its sill at y.</summary>
    public static void Tracery(Mason m, float half, float high, float sill)
    {
        void Bar(Vector2 a, Vector2 b, float wide, float deep) { var d = b - a; m.Frame(new Transform3D(Basis.FromEuler(new(0f, 0f, Mathf.Atan2(d.Y, d.X))), new((a.X + b.X) * 0.5f, (a.Y + b.Y) * 0.5f, 0f)), () => m.Box(new(d.Length() + wide * 0.3f, wide, deep), Vector3.Zero, Black, Pat.Plain)); }
        Vector2 On(float k, float a) => new(half * k * Mathf.Cos(a * Mathf.Pi), sill + (high - sill) * k * Mathf.Sin(a * Mathf.Pi));
        foreach (var (k, w, d) in new[] { (1f, 2.4f, 2.6f), (0.7f, 0.9f, 1.4f), (0.34f, 0.9f, 1.4f) }) for (int i = 0; i < 40; i++) Bar(On(k, i / 40f), On(k, (i + 1f) / 40f), w, d);
        for (int i = 1; i < 12; i++) Bar(On(0.34f, i / 12f), On(1f, i / 12f), 0.8f, 1.3f);
        for (int i = 0; i < 12; i++) { var c = On(0.86f, (i + 0.5f) / 12f); for (int k = 0; k < 16; k++) { Vector2 R(int q) => c + new Vector2(Mathf.Cos(q * Mathf.Tau / 16f), Mathf.Sin(q * Mathf.Tau / 16f)) * 3.4f; Bar(R(k), R(k + 1), 0.45f, 0.9f); } }
        m.Box(new(half * 2f + 3f, sill, 2.6f), new(0f, sill * 0.5f, 0f), Black, Pat.Plain, 1.2f, 1f); m.Box(new(half * 2f + 3f, 0.35f, 3.4f), new(0f, sill, -0.3f), BlackLit, Pat.Plain);
    }

    /// <summary>A broken ring of stone let into the floor.</summary>
    public static void Inlay(Mason m, Vector3 at, float r, float wide, Color c, int n = 40, float gap = 0f, bool glow = false)
    {
        for (int i = 0; i < n; i++)
        {
            float a = i * Mathf.Tau / n, b = (i + 1f - gap) * Mathf.Tau / n; Vector3 P(float ang, float rr) => at + new Vector3(Mathf.Sin(ang) * rr, 0f, Mathf.Cos(ang) * rr);
            if (glow) Strip(m, P(a, r), P(b, r), P(b, r + wide), P(a, r + wide), Up, c); else Flat(m, P(a, r), P(b, r), P(b, r + wide), P(a, r + wide), Up, c, c, Pat.Plain);
        }
    }
    public static void Path(Mason m, Vector3 a, Vector3 b, float wide, Color c) { var s = (b - a).Cross(Up).Normalized() * wide * 0.5f; Flat(m, a - s, a + s, b + s, b - s, Up, c, c, Pat.Plain); }

    /// <summary>A crack in the floor that light does not come back from.</summary>
    public static void BlackCrack(Mason m, Vector3 a, Vector3 b, float wide)
    {
        const int n = 26; var s = (b - a).Cross(Up).Normalized(); var l = new Vector3[n + 1]; var r = new Vector3[n + 1];
        for (int i = 0; i <= n; i++) { float t = i / (float)n, w = wide * 0.5f * Mathf.Pow(Mathf.Sin(Mathf.Pi * Mathf.Lerp(0.04f, 0.96f, t)), 0.4f); l[i] = a.Lerp(b, t) + s * (w * m.R(0.7f, 1.15f)); r[i] = a.Lerp(b, t) - s * (w * m.R(0.7f, 1.15f)); }
        for (int i = 0; i < n; i++)
        {
            Flat(m, l[i], r[i], r[i + 1], l[i + 1], Up, Colors.Black, Colors.Black, Pat.Earth);
            foreach (var (e, k) in new[] { (l, 1f), (r, -1f) }) if (i % 2 == 0) { var o = e[i] + s * k * m.R(0.1f, 0.4f); m.Box(new(m.R(0.5f, 1f), m.R(0.12f, 0.4f), m.R(0.5f, 0.9f)), o, Floor.Darkened(m.R(0.2f, 0.5f)), Pat.Plaster, 0.6f, 1f, new(m.R(-0.3f, 0.3f), m.R(0f, 3f), m.R(-0.3f, 0.3f))); }
            if (i % 5 == 2) { var way = s * (m.Chance(0.5f) ? 1f : -1f); var pts = new List<Vector3>(); for (int k = 0; k < 5; k++) pts.Add((way.Dot(s) > 0f ? l[i] : r[i]) + way * k * 0.8f + new Vector3(0f, 0f, m.R(-0.4f, 0.4f)) + Up * 0.01f); m.Limb(pts, 0.14f, 0.01f, Sludge, Pat.Earth, 4); }
        }
    }
}
