using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;

namespace Remiris.Art;

/// <summary>[DRAFT - Claude] 12/31: what stands along the walls of the open labyrinths: a coral reef for the Azure Shallows, iron-barked
/// trees grown shut over a root bank for Ironroot. A wall is one lumpy bank drawn along a line, with things growing on it. Grounded
/// colours, darker and wet at the foot, paler where the light reaches. All numbers PROTOTYPE.</summary>
public static class GroundLook
{
    static Color C(string hex) => new(hex);
    public static readonly Color Reef = C("#6E625D"), ReefPale = C("#A39586"), ReefWet = C("#3B4142"), Weed = C("#56684F"), FanRust = C("#94523F"), FanPlum = C("#6E4C62"), Bone = C("#C9B79E"), Black = C("#17141B"), BlackSheen = C("#2C2735"), Sea = C("#7FC4C6"),
        Iron = C("#57504A"), IronDark = C("#35302D"), Rust = C("#7A4E36"), Root = C("#4E3F33"), RootPale = C("#6D5947"), Moss = C("#55633A"), MossDark = C("#38432A"), Ring = C("#B6E3A8");
    static readonly FastNoiseLite Big = new() { Seed = 31, Frequency = 0.045f, FractalOctaves = 2, NoiseType = FastNoiseLite.NoiseTypeEnum.Simplex }, Fine = new() { Seed = 5, Frequency = 0.55f, FractalOctaves = 2, NoiseType = FastNoiseLite.NoiseTypeEnum.Simplex }, Small = new() { Seed = 77, Frequency = 0.22f, FractalOctaves = 2, NoiseType = FastNoiseLite.NoiseTypeEnum.Simplex };

    public static float Length(IReadOnlyList<Vector2> l) { float s = 0f; for (int i = 1; i < l.Count; i++) s += l[i].DistanceTo(l[i - 1]); return s; }
    public static Vector2 Along(IReadOnlyList<Vector2> l, float s)
    {
        for (int i = 1; i < l.Count; i++) { float d = l[i].DistanceTo(l[i - 1]); if (s <= d || i == l.Count - 1) return l[i - 1].Lerp(l[i], d < 0.001f ? 0f : Mathf.Clamp(s / d, 0f, 1f)); s -= d; }
        return l[^1];
    }
    /// <summary>Level across a path at one of its points.</summary>
    public static Vector3 Side(IReadOnlyList<Vector3> p, int i)
    {
        var w = (p[Mathf.Min(i + 1, p.Count - 1)] - p[Mathf.Max(i - 1, 0)]) with { Y = 0f }; return w.LengthSquared() < 1e-6f ? Vector3.Right : Vector3.Up.Cross(w.Normalized());
    }

    static readonly (float u, float h)[] Bank = { (-1.22f, -0.04f), (-1.1f, 0.1f), (-0.98f, 0.3f), (-0.9f, 0.52f), (-0.78f, 0.74f), (-0.5f, 0.92f), (0f, 1f), (0.5f, 0.92f), (0.78f, 0.74f), (0.9f, 0.52f), (0.98f, 0.3f), (1.1f, 0.1f), (1.22f, -0.04f) };
    public delegate Color Paint(Vector3 at, float up);

    /// <summary>A lumpy bank along a line between two distances. Its ends are closed.</summary>
    static void Ridge(Mason m, Vector2[] line, float from, float to, float half, System.Func<Vector2, float> high, float rough, Paint paint, Pat pat, float step = 1.5f)
    {
        float len = Length(line); int n = Mathf.Max(2, Mathf.RoundToInt((to - from) / step)); int k = Bank.Length;
        Vector3[] At(float s)
        {   // the same distance gives the same points, so two lengths of wall meet
            var c = Along(line, Mathf.Clamp(s, 0f, len)); var w = (Along(line, Mathf.Min(len, s + 1f)) - Along(line, Mathf.Max(0f, s - 1f))).Normalized(); var side = new Vector2(w.Y, -w.X);
            float h = high(c) * (0.72f + 0.28f * Mathf.Clamp(Mathf.Min(s, len - s) / 2.5f, 0f, 1f)); var o = new Vector3[k];
            for (int j = 0; j < k; j++)
            {
                var p2 = c + side * Bank[j].u * half; var p = new Vector3(p2.X, Bank[j].h * h, p2.Y); float r = rough * (0.35f + Bank[j].h);
                o[j] = p + new Vector3(side.X * Mathf.Sign(Bank[j].u), 0.25f, side.Y * Mathf.Sign(Bank[j].u)) * Small.GetNoise3D(p.X, p.Y * 1.3f, p.Z) * r;
            }
            return o;
        }
        var g = Enumerable.Range(-1, n + 3).Select(i => At(from + (to - from) * i / n)).ToArray();
        Vector3 N(int i, int j)
        {
            var a = g[Mathf.Min(i + 1, n + 2)][j] - g[Mathf.Max(i - 1, 0)][j]; var b = g[i][Mathf.Min(j + 1, k - 1)] - g[i][Mathf.Max(j - 1, 0)]; var x = a.Cross(b); if (x.LengthSquared() < 1e-6f) return Vector3.Up;
            x = x.Normalized(); return x.Y < 0f && Mathf.Abs(x.Y) > 0.02f ? -x : x;
        }
        for (int i = 1; i <= n; i++)
            for (int j = 0; j + 1 < k; j++)
            {
                var v = new[] { g[i][j], g[i + 1][j], g[i + 1][j + 1], g[i][j + 1] }; var nn = new[] { N(i, j), N(i + 1, j), N(i + 1, j + 1), N(i, j + 1) }; float run = from + (to - from) * (i - 1) / n, u2 = (to - from) / n;
                var c = new[] { paint(v[0], Bank[j].h), paint(v[1], Bank[j].h), paint(v[2], Bank[j + 1].h), paint(v[3], Bank[j + 1].h) };
                Outward(m, (v[0] + v[2]) * 0.5f + new Vector3(0f, 0.4f, 0f) + ((v[0] + v[2]) * 0.5f - (g[i][0] + g[i][k - 1]) * 0.5f) with { Y = 0f }, v, nn, c, new Vector2[] { new(run, j * 0.8f), new(run + u2, j * 0.8f), new(run + u2, j * 0.8f + 0.8f), new(run, j * 0.8f + 0.8f) }, pat);
            }
        foreach (var (end, i) in new[] { (from < 0.01f, 1), (to > len - 0.01f, n + 1) }) if (end) for (int j = 0; j + 1 < k; j++)
        {   // the cut end, seen from beyond it
            var mid = (g[i][0] + g[i][k - 1]) * 0.5f; var o = (g[i][k / 2] - g[i == 1 ? 2 : n][k / 2]) with { Y = 0f }; var face = o.LengthSquared() > 1e-6f ? o.Normalized() : Vector3.Forward;
            Outward(m, mid + face * 50f, new[] { mid, g[i][j], g[i][j + 1], mid + Vector3.Up * 0.01f }, new[] { face, face, face, face }, new[] { paint(mid, 0.3f), paint(g[i][j], Bank[j].h), paint(g[i][j + 1], Bank[j + 1].h), paint(mid, 0.3f) }, new Vector2[] { new(0, 0), new(Bank[j].u, Bank[j].h * 4f), new(Bank[j + 1].u, Bank[j + 1].h * 4f), new(0, 0) }, pat);
        }
    }
    static void Outward(Mason m, Vector3 eye, Vector3[] v, Vector3[] n, Color[] c, Vector2[] uv, Pat p)
    {
        var f = (v[1] - v[0]).Cross(v[2] - v[0]) + (v[2] - v[0]).Cross(v[3] - v[0]); if (f.LengthSquared() < 1e-9f) return; f = f.Normalized();
        bool turn = f.Dot(eye - (v[0] + v[2]) * 0.5f) < 0f; if (turn) f = -f;
        for (int i = 0; i < 4; i++) if (n[i].Dot(f) < 0f) n[i] = -n[i];
        if (turn) { (v[1], v[3]) = (v[3], v[1]); (n[1], n[3]) = (n[3], n[1]); (c[1], c[3]) = (c[3], c[1]); (uv[1], uv[3]) = (uv[3], uv[1]); }
        m.Soft(v, n, c, uv, p);
    }
    static Color Dim(Color c, float k) => new(c.R * k, c.G * k, c.B * k);

    // ------------------------------------------------------------------ the Shallows
    public static float ReefHigh(Vector2 c) => 7.2f + 2.6f * Big.GetNoise2D(c.X, c.Y);
    static Color ReefAt(Vector3 p, float up)
    {
        float v = Small.GetNoise3D(p.X * 0.6f, p.Y, p.Z * 0.6f); var c = Reef.Lerp(ReefPale, Mathf.Clamp(up * 0.75f + v * 0.5f, 0f, 1f));
        if (v < -0.2f) c = c.Lerp(Weed, Mathf.Min(0.75f, (-0.2f - v) * 2.4f));
        float pit = Fine.GetNoise3D(p.X, p.Y * 1.6f, p.Z); c = Dim(c, 0.86f + 0.42f * pit); if (pit > 0.32f) c = c.Lerp(FanPlum, 0.35f);
        return p.Y < 1.3f ? c.Lerp(ReefWet, Mathf.Clamp((1.3f - p.Y) / 1.1f, 0f, 0.9f)) : c;
    }
    /// <summary>A length of reef: the bank, round corals crusted on it, branching fans, and now and then a rib of an old hall leaning over the flat.</summary>
    public static void ReefWall(Mason m, Vector2[] line, float from, float to, float thick)
    {
        float half = thick * 0.5f; Ridge(m, line, from, to, half, thick < 2f ? c => 8.6f : ReefHigh, thick < 2f ? 0.35f : 1.0f, ReefAt, Pat.Earth);
        float len = Length(line);
        for (float s = from + 1f; s < to; s += m.R(1.7f, 3.2f))
        {
            var c = Along(line, s); var w = (Along(line, Mathf.Min(len, s + 1f)) - Along(line, Mathf.Max(0f, s - 1f))).Normalized(); var side = new Vector2(w.Y, -w.X) * (m.Chance(0.5f) ? 1f : -1f); float h = thick < 2f ? 8.6f : ReefHigh(c);
            float end = 0.72f + 0.28f * Mathf.Clamp(Mathf.Min(s, len - s) / 2.5f, 0f, 1f);
            Vector3 On(float up)
            {   // on the bank's own skin, a little sunk
                for (int j = Bank.Length / 2; j + 1 < Bank.Length; j++) if (Bank[j + 1].h <= up) { float t = (Bank[j].h - up) / (Bank[j].h - Bank[j + 1].h), o = Mathf.Lerp(Bank[j].u, Bank[j + 1].u, t) * 0.9f; return new(c.X + side.X * half * o, h * end * up - 0.1f, c.Y + side.Y * half * o); }
                return new(c.X, 0f, c.Y);
            }
            { float r = m.R(0.3f, 0.75f); var foot = On(0.02f); m.Ball(new(r, r * 0.7f, r), foot + new Vector3(side.X, 0f, side.Y) * r * 0.4f, Reef.Lerp(ReefWet, m.R(0.3f, 0.8f)), Pat.Earth, sides: 8, rings: 5, rough: 0.12f); }
            if (thick > 2f && m.Chance(0.55f))
            {   // coral heads, grown out of the bank in knobs
                float up = m.R(0.1f, 0.82f), r = m.R(0.75f, 1.7f) * (1.15f - up * 0.5f); var p = On(up); var tone = (m.Chance(0.35f) ? C("#8A7A4E") : m.Chance(0.4f) ? C("#7E5F6A") : ReefPale).Darkened(m.R(0f, 0.25f));
                m.Ball(new(r, r * 0.82f, r), p - new Vector3(side.X, 0f, side.Y) * r * 0.45f, tone, Pat.Earth, sides: 12, rings: 7, rough: 0.035f);
                for (int q = 0; q < 3; q++) { float k = r * m.R(0.3f, 0.5f), a = m.R(-1.3f, 1.3f); var o = new Vector3(side.X, 0f, side.Y).Rotated(Vector3.Up, a) * r * 0.5f; m.Ball(new(k, k * 0.85f, k), p + o + Vector3.Up * m.R(-0.3f, 0.6f) * r, tone.Lightened(m.R(0f, 0.12f)), Pat.Earth, sides: 9, rings: 5, rough: 0.04f); }
            }
            float what = m.R(0f, 1f);
            if (what < 0.45f)
            {   // table corals, one shelf over another
                var tone = m.Chance(0.3f) ? FanPlum : m.Chance(0.3f) ? Weed.Lerp(ReefPale, 0.4f) : Bone.Darkened(m.R(0.12f, 0.35f)); float up = m.R(0.2f, 0.6f), r = m.R(0.7f, 1.5f);
                for (int q = 0; q < 3; q++) { var p = On(Mathf.Min(0.88f, up + q * 0.13f)); m.Ball(new(r, 0.13f + r * 0.06f, r), p + new Vector3(side.X, 0f, side.Y) * r * 0.35f + new Vector3(w.X, 0f, w.Y) * m.R(-0.7f, 0.7f), tone.Darkened(0.12f * (2 - q)), Pat.Plain, sides: 11, rings: 4, rough: 0.05f); r *= 0.74f; }
            }
            else if (what < 0.86f) Fan(m, On(m.R(0.6f, 0.97f)), new Vector3(side.X, 0f, side.Y), m.R(1.3f, 3f), m.Chance(0.4f) ? FanRust : m.Chance(0.5f) ? FanPlum : Bone.Darkened(0.2f));
            else if (thick > 2f) Rib(m, On(0.9f), new Vector3(side.X, 0f, side.Y), m.R(9f, 15f));
        }
    }
    /// <summary>A branching coral: every arm forks twice.</summary>
    public static void Fan(Mason m, Vector3 at, Vector3 lean, float size, Color c)
    {
        void Arm(Vector3 a, Vector3 way, float l, float r, int left)
        {
            var b = a + way * l; m.Limb(new[] { a, a.Lerp(b, 0.5f) + new Vector3(m.R(-0.08f, 0.08f), 0.03f, m.R(-0.08f, 0.08f)) * l, b }, r, r * 0.68f, left == 0 ? c.Lerp(Bone, 0.45f) : c, Pat.Plain, 5);
            if (left > 0) for (int i = 0; i < 2; i++) Arm(b, (way + new Vector3(m.R(-0.75f, 0.75f), m.R(0f, 0.45f), m.R(-0.75f, 0.75f))).Normalized(), l * m.R(0.6f, 0.8f), r * 0.68f, left - 1);
        }
        for (int i = 0; i < 3; i++) Arm(at, (lean * m.R(0.1f, 0.7f) + Vector3.Up + new Vector3(m.R(-0.6f, 0.6f), 0f, m.R(-0.6f, 0.6f))).Normalized(), size * m.R(0.32f, 0.45f), size * 0.055f, 2);
    }
    /// <summary>A rib of a coral hall: a tall curved bone leaning out over the flat.</summary>
    public static void Rib(Mason m, Vector3 foot, Vector3 lean, float high) =>
        WarrenLook.RootLimb(m, new[] { foot, foot + new Vector3(0f, high * 0.45f, 0f) - lean * 0.8f, foot + new Vector3(0f, high * 0.8f, 0f) + lean * high * 0.08f, foot + new Vector3(0f, high, 0f) + lean * high * 0.32f }, 0.62f, 0.16f, Bone.Darkened(0.12f), 7, 4);
    /// <summary>A way through a reef: two crusted posts and an arch of ribs over them.</summary>
    public static void ReefArch(Mason m, float wide, float high)
    {
        foreach (float s in new[] { -1f, 1f })
        {
            for (int i = 0; i < 5; i++) { float r = m.R(0.5f, 0.8f); m.Ball(new(r, r * 1.05f, r * 1.3f), new(s * (wide * 0.5f + 0.42f), high * (0.05f + 0.23f * i), m.R(-0.3f, 0.3f)), Reef.Lerp(ReefPale, 0.15f + i * 0.14f), Pat.Earth, sides: 8, rings: 5, rough: 0.08f); }
            foreach (float z in new[] { -2.05f, 2.05f }) WarrenLook.RootLimb(m, new Vector3[] { new(s * (wide * 0.5f + 0.55f), -1.2f, z), new(s * (wide * 0.5f + 0.3f), high * 0.7f, z), new(s * wide * 0.26f, high + 0.55f, z), new(-s * 0.2f, high + 0.85f, z) }, 0.42f, 0.2f, Bone.Darkened(0.08f), 7, 4);
        }
        Fan(m, new(-wide * 0.3f, high + 0.8f, 0f), Vector3.Zero, 1.8f, FanRust); Fan(m, new(wide * 0.28f, high + 0.8f, 0f), Vector3.Zero, 1.4f, FanPlum);
    }
    /// <summary>Half of the coral that grew across the first way: arms reaching over from its own side (x from 0 inward).</summary>
    public static void CoralArms(Mason m, float reach, float high)
    {
        for (int i = 0; i < 9; i++)
        {
            float y = 0.2f + i * high / 9f, z = m.R(-0.8f, 0.8f);
            WarrenLook.RootLimb(m, new Vector3[] { new(-0.6f, y * 0.8f, z), new(reach * 0.35f, y + m.R(-0.2f, 0.5f), z + m.R(-0.3f, 0.3f)), new(reach * 0.75f, y + m.R(0f, 0.6f), z * 0.4f), new(reach * 1.08f, y + m.R(0.1f, 0.8f), m.R(-0.3f, 0.3f)) }, 0.5f, 0.2f, i % 3 == 0 ? FanRust : Reef.Lerp(ReefPale, m.R(0.1f, 0.7f)), 7, 3);
        }
        for (int i = 0; i < 4; i++) Fan(m, new(reach * m.R(0.15f, 0.9f), m.R(0.2f, high * 0.8f), m.R(-0.9f, 0.9f)), Vector3.Zero, m.R(1.2f, 2f), m.Chance(0.5f) ? FanPlum : Bone.Darkened(0.15f));
    }
    /// <summary>The weeping door: a slab with a face in it, seen from -z. The crack is a part of its own (<see cref="FaceCrack"/>).</summary>
    public static void FaceDoor(Mason m, float w, float h, float deep)
    {
        var stone = C("#8C8A80"); m.Frame(new Vector3(0f, h * 0.5f, 0f), 0f, () => WarrenLook.Slab(m, new(w, h, deep), stone, Pat.Plain));
        float z = -deep * 0.5f; m.Ball(new(w * 0.36f, h * 0.42f, 0.42f), new(0f, h * 0.5f, z), stone.Lightened(0.06f), Pat.Plain, sides: 12, rings: 7);
        foreach (float s in new[] { -1f, 1f })
        {
            m.Ball(new(0.34f, 0.16f, 0.14f), new(s * 0.52f, h * 0.58f, z - 0.36f), stone.Darkened(0.45f), Pat.Plain, sides: 8, rings: 4);
            m.Limb(new Vector3[] { new(s * 0.92f, h * 0.63f, z - 0.26f), new(s * 0.52f, h * 0.68f, z - 0.42f), new(s * 0.14f, h * 0.63f, z - 0.45f) }, 0.1f, 0.12f, stone, Pat.Plain, 6);
        }
        m.Limb(new Vector3[] { new(0f, h * 0.64f, z - 0.42f), new(0f, h * 0.5f, z - 0.58f), new(0f, h * 0.43f, z - 0.56f) }, 0.1f, 0.2f, stone.Lightened(0.05f), Pat.Plain, 6);
        m.Limb(new Vector3[] { new(-0.42f, h * 0.31f, z - 0.36f), new(0f, h * 0.33f, z - 0.42f), new(0.42f, h * 0.31f, z - 0.36f) }, 0.07f, 0.07f, stone.Darkened(0.3f), Pat.Plain, 6);
    }
    public static void FaceCrack(Mason m, float h, float deep)
    {
        float z = -deep * 0.5f - 0.44f; var p = new Vector3[] { new(0.78f, h * 0.72f, z + 0.2f), new(0.56f, h * 0.53f, z), new(0.66f, h * 0.42f, z + 0.03f), new(0.44f, h * 0.27f, z + 0.12f), new(0.5f, 0.1f, z + 0.3f) };
        for (int i = 0; i + 1 < p.Length; i++) m.Limb(new[] { p[i], p[i + 1] }, 0.05f, 0.04f, Black, Pat.Plain, 4);
        for (int i = 0; i + 1 < p.Length; i++) m.Seam(p[i] + Vector3.Forward * 0.06f, p[i + 1] + Vector3.Forward * 0.06f, Vector3.Forward, 0.05f, Sea);
    }
    /// <summary>Black sludge heaped in the channel: high where the reef pinches it, trailing down the way.</summary>
    public static void SludgeHeap(Mason m, float w, float l, float neck)
    {
        for (int i = 0; i < 9; i++) { float t = i / 8f, z = Mathf.Lerp(-l * 0.5f, l * 0.5f, t), h = Mathf.Lerp(5.4f, 0.75f, Mathf.Clamp(Mathf.Abs(z - neck) / 3f, 0f, 1f)); m.Round(new(w * 0.58f + m.R(-0.1f, 0.3f), h, l * 0.15f), new(m.R(-0.25f, 0.25f), 0.1f, z), i % 2 == 0 ? Black : BlackSheen, Pat.Glass, 18, 10, 0.05f); }
    }
    /// <summary>A pool's skin: a flat sheet with a worn edge in place of a square one. It keeps whatever colour its surface has.</summary>
    public static ArrayMesh Pool(Vector2 size, int seed)
    {
        var pts = Shore(size, seed, 0.02f); var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles); st.SetNormal(Vector3.Up);
        // across, strip by strip, so that a long bank stays whole
        int n = pts.Count; bool wide = size.X >= size.Y; for (int i = 0; i < n; i++) { var a = pts[i]; var b = pts[(i + 1) % n]; Vector3 Mid(Vector3 v) => wide ? new(Mathf.Clamp(v.X, -(size.X - size.Y) * 0.5f, (size.X - size.Y) * 0.5f), v.Y, 0f) : new(0f, v.Y, Mathf.Clamp(v.Z, -(size.Y - size.X) * 0.5f, (size.Y - size.X) * 0.5f)); var c = Mid(a); var d = Mid(b); foreach (var v in new[] { a, c, b, b, c, d }) { st.SetNormal(Vector3.Up); st.AddVertex(v); } }
        return st.Built();
    }
    /// <summary>The worn edge itself, going round.</summary>
    public static List<Vector3> Shore(Vector2 size, int seed, float y)
    {
        var m = new Mason(seed); float w1 = m.R(0f, 6f), w2 = m.R(0f, 6f), hx = size.X * 0.5f, hz = size.Y * 0.5f, rad = Mathf.Min(hx, hz), round = Mathf.Max(0f, hx - rad), roundZ = Mathf.Max(0f, hz - rad); var o = new List<Vector3>();
        int n = Mathf.Max(28, Mathf.RoundToInt((size.X + size.Y) * 2f / 0.7f)); float straight = 4f * (round + roundZ), arc = Mathf.Tau * rad, all = straight + arc;
        for (int i = 0; i < n; i++)
        {   // a stadium: two straight sides and two round ends
            float s = all * i / n, side = straight * 0.5f; Vector2 p; Vector2 q; bool z = roundZ > 0f; float L = z ? roundZ : round;
            if (s < side) { p = new(rad, -L + s); q = new(1f, 0f); } else if (s < side + arc * 0.5f) { float a = (s - side) / rad; q = new(Mathf.Cos(a), Mathf.Sin(a)); p = q * rad + new Vector2(0f, L); }
            else if (s < side * 2f + arc * 0.5f) { p = new(-rad, L - (s - side - arc * 0.5f)); q = new(-1f, 0f); } else { float a = Mathf.Pi + (s - side * 2f - arc * 0.5f) / rad; q = new(Mathf.Cos(a), Mathf.Sin(a)); p = q * rad - new Vector2(0f, L); }
            p += q * rad * (0.12f + 0.09f * Mathf.Sin(s * 1.3f + w1) + 0.07f * Mathf.Sin(s * 2.9f + w2)); o.Add(z ? new Vector3(p.X, y, p.Y) : new Vector3(p.Y, y, -p.X));
        }
        return o;
    }
    /// <summary>What holds a tide pool: a lip of worn reef stones, a shell or two, and a little coral.</summary>
    public static void PoolRim(Mason m, Vector2 size, int seed, bool whole)
    {
        var pts = Shore(size, seed, 0f); float next = 0f, run = 0f;
        for (int i = 0; i < pts.Count; i++)
        {
            var a = pts[i]; var b = pts[(i + 1) % pts.Count]; run += a.DistanceTo(b); if (run < next) continue; next = run + m.R(0.45f, whole ? 0.7f : 2.6f); float r = m.R(0.2f, 0.42f); var outw = new Vector3((b - a).Z, 0f, -(b - a).X).Normalized();
            m.Round(new(r * 1.25f, r * m.R(0.45f, 0.8f), r), a + outw * r * 0.5f, Reef.Lerp(ReefPale, m.R(0f, 0.7f)), Pat.Earth, 9, 5, 0.06f);
            if (m.Chance(0.16f)) Fan(m, a + outw * r + Vector3.Up * r * 0.4f, (outw + Vector3.Up).Normalized(), m.R(0.4f, 0.8f), m.Chance(0.5f) ? FanRust : FanPlum);
        }
    }
    /// <summary>A bulb of glass weed on its stalk, where a sensor stands: the bulb's own light is the sensor's lamp.</summary>
    public static void WeedStalk(Mason m, float high)
    {
        WarrenLook.RootLimb(m, new[] { Vector3.Zero, new(0.07f, high * 0.4f, 0.04f), new(-0.03f, high * 0.8f, 0f), new(0f, high, 0f) }, 0.07f, 0.03f, ReefWet.Lerp(Moss, 0.5f), 7, 5);
        for (int i = 0; i < 5; i++) { float a = i * 1.3f; Fan(m, Vector3.Up * 0.02f, new Vector3(Mathf.Sin(a), 1.2f, Mathf.Cos(a)).Normalized(), m.R(0.25f, 0.5f), Moss); }
    }
    /// <summary>The spire over the Mercy's lagoon: old ribs grown together into one horn, seen from every lagoon.</summary>
    public static void Spire(Mason m, float high)
    {
        for (int i = 0; i < 7; i++)
        {
            float a = i * Mathf.Tau / 7f; var o = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)); var t = o.Rotated(Vector3.Up, 1.2f); float h = high * (i == 0 ? 1f : m.R(0.55f, 0.9f));
            WarrenLook.RootLimb(m, new[] { o * 6.5f + Vector3.Down, o * 3.6f + Vector3.Up * h * 0.25f, t * 2.2f + Vector3.Up * h * 0.6f, t.Rotated(Vector3.Up, 1f) * (i == 0 ? 0.2f : 2.2f) + Vector3.Up * h }, 2.6f, 0.35f, Bone.Darkened(m.R(0.05f, 0.28f)), 9, 5);
        }
        for (int i = 0; i < 12; i++) { float a = m.R(0f, Mathf.Tau), y = m.R(3f, high * 0.5f); Fan(m, new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * 4f + Vector3.Up * y, new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)), m.R(3f, 6f), m.Chance(0.5f) ? FanRust : FanPlum); }
    }
    /// <summary>The hurt thing in the pool: a crab as big as a cart, on its side, light leaking from a cracked claw.</summary>
    public static void Crab(Mason m)
    {
        var shell = C("#6A7C7A"); m.Ball(new(1.5f, 0.62f, 1.15f), new(0f, 0.75f, 0f), shell, Pat.Earth, sides: 14, rings: 8, rough: 0.03f); m.Ball(new(1.36f, 0.42f, 1.02f), new(0f, 0.5f, 0f), ReefPale, Pat.Plain, sides: 12, rings: 5);
        foreach (float s in new[] { -1f, 1f })
        {
            for (int i = 0; i < 4; i++) { float z = -0.7f + i * 0.5f; m.Limb(new Vector3[] { new(s * 1.1f, 0.6f, z), new(s * 1.9f, 1.05f, z * 1.3f), new(s * 2.35f, 0.05f, z * 1.6f) }, 0.15f, 0.05f, shell.Darkened(0.15f), Pat.Plain, 6); }
            m.Limb(new Vector3[] { new(s * 1f, 0.6f, -0.8f), new(s * 1.5f, 0.85f, -1.5f), new(s * 1.05f, 0.7f, -2.1f) }, 0.22f, 0.24f, shell, Pat.Plain, 7);
            m.Ball(new(0.4f, 0.32f, 0.62f), new(s * 0.95f, 0.65f, -2.5f), shell.Lightened(0.08f), Pat.Plain, sides: 9, rings: 6); m.Limb(new Vector3[] { new(s * 1.1f, 0.75f, -2.8f), new(s * 0.95f, 0.8f, -3.2f), new(s * 0.7f, 0.7f, -3.45f) }, 0.17f, 0.05f, shell, Pat.Plain, 6); m.Limb(new Vector3[] { new(s * 0.75f, 0.55f, -2.85f), new(s * 0.6f, 0.5f, -3.15f), new(s * 0.62f, 0.55f, -3.4f) }, 0.12f, 0.04f, shell, Pat.Plain, 6);
            m.Limb(new Vector3[] { new(s * 0.3f, 0.95f, -1f), new(s * 0.36f, 1.25f, -1.12f) }, 0.05f, 0.05f, shell, Pat.Plain, 5); m.Ball(Vector3.One * 0.1f, new(s * 0.36f, 1.3f, -1.13f), Black, Pat.Glass, sides: 7, rings: 5);
        }
        m.Seam(new(0.75f, 0.98f, -2.2f), new(1.02f, 0.99f, -2.55f), Vector3.Up, 0.12f, Sea); m.Seam(new(1.02f, 0.99f, -2.55f), new(0.88f, 0.96f, -2.95f), Vector3.Up, 0.1f, Sea);
    }
    /// <summary>A standing wave: a wall of water, steep on the near side and curling at its crest.</summary>
    public static Mesh Wave(float wide, float high, float deep)
    {
        var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles); const int n = 26, k = 10;
        Vector3 P(int i, int j) { float x = (i / (float)n - 0.5f) * wide, t = j / (float)k, a = Mathf.Pi * t; float h = high * (1f + 0.12f * Mathf.Sin(x * 0.9f) + 0.07f * Mathf.Sin(x * 2.3f + 1f)); return new Vector3(x, Mathf.Pow(Mathf.Max(0f, Mathf.Sin(a)), 0.55f) * h, -Mathf.Cos(a) * deep * 0.5f - (t > 0.25f && t < 0.6f ? 0.7f * Mathf.Sin((t - 0.25f) / 0.35f * Mathf.Pi) : 0f)); }
        for (int i = 0; i < n; i++) for (int j = 0; j < k; j++) foreach (var v in new[] { P(i, j), P(i + 1, j + 1), P(i + 1, j), P(i, j), P(i, j + 1), P(i + 1, j + 1) }) st.AddVertex(v);
        st.Index(); st.GenerateNormals(); return st.Built();
    }

    // ------------------------------------------------------------------ Ironroot
    static float BankHigh(Vector2 c) => 3.6f + 1.2f * Big.GetNoise2D(c.X, c.Y);
    static Color BankAt(Vector3 p, float up)
    {
        float v = Small.GetNoise3D(p.X * 0.7f, p.Y, p.Z * 0.7f); var c = Root.Lerp(IronDark, Mathf.Clamp(0.4f - up, 0f, 0.5f)); return c.Lerp(up > 0.5f ? Moss : MossDark, Mathf.Clamp(up * 0.8f + v * 0.9f, 0f, 0.9f));
    }
    /// <summary>A length of forest grown shut: a mossy root bank, iron-barked trunks standing shoulder to shoulder on it, and roots knit between them.</summary>
    public static void TreeWall(Mason m, Vector2[] line, float from, float to, float thick)
    {
        float half = thick * 0.5f; Ridge(m, line, from, to, half, BankHigh, 0.7f, BankAt, Pat.Earth, 2f);
        float len = Length(line); int n = Mathf.Max(1, Mathf.RoundToInt((to - from) / 2.9f)); Vector3? was = null;
        for (int i = 0; i <= n; i++)
        {
            float s = from + (to - from) * i / n; if (i == n && to < len - 0.01f) { } else if (i == n) s = len - 0.7f; else if (i == 0 && from < 0.01f) s = 0.7f;
            var c = Along(line, s); var w = (Along(line, Mathf.Min(len, s + 1f)) - Along(line, Mathf.Max(0f, s - 1f))).Normalized(); var o = new Vector2(w.Y, -w.X) * half * (i == 0 || i == n ? 0f : m.R(-0.45f, 0.45f));
            var at = new Vector3(c.X + o.X, 0f, c.Y + o.Y); if (i < n || to > len - 0.01f) Trunk(m, at, m.R(0.6f, 1.05f), m.R(17f, 27f), new Vector3(m.R(-1.2f, 1.2f), 0f, m.R(-1.2f, 1.2f)));
            if (was is { } b) for (int q = 0; q < 3; q++)
            {   // knit
                float y0 = m.R(1.5f, 6.8f), y1 = m.R(1.5f, 6.8f); var mid = b.Lerp(at, 0.5f) + new Vector3(w.Y, 0f, -w.X) * m.R(-0.9f, 0.9f);
                WarrenLook.RootLimb(m, new[] { b + Vector3.Up * y0, mid + Vector3.Up * ((y0 + y1) * 0.5f + m.R(-0.7f, 0.4f)), at + Vector3.Up * y1 }, m.R(0.16f, 0.32f), m.R(0.14f, 0.24f), m.Chance(0.25f) ? RootPale : Root, 5, 2);
            }
            was = at;
        }
    }
    /// <summary>An iron-barked trunk: flared foot, long clean stem, a few bare limbs high up.</summary>
    public static void Trunk(Mason m, Vector3 at, float r, float high, Vector3 lean)
    {
        var c = Iron.Lerp(m.Chance(0.3f) ? Rust : IronDark, m.R(0f, 0.45f));
        WarrenLook.RootLimb(m, new[] { at + Vector3.Down * 0.3f, at + Vector3.Up * high * 0.3f + lean * 0.3f, at + Vector3.Up * high * 0.68f + lean * 0.55f, at + Vector3.Up * high + lean }, r * 1.25f, r * 0.34f, c, 8, 3);
        int roots = 3; for (int i = 0; i < roots; i++) { float a = m.R(0f, Mathf.Tau); var o = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)); m.Limb(new[] { at + o * r * 0.7f + Vector3.Up * 1.1f, at + o * r * 1.5f + Vector3.Up * 0.35f, at + o * r * 2.2f + Vector3.Down * 0.1f }, r * 0.42f, r * 0.12f, c.Darkened(0.12f), Pat.Bark, 5); }
        for (int i = 0; i < 2; i++) { float a = m.R(0f, Mathf.Tau), y = high * m.R(0.62f, 0.86f); var o = new Vector3(Mathf.Sin(a), 0.55f, Mathf.Cos(a)); m.Limb(new[] { at + Vector3.Up * y + lean * 0.6f, at + Vector3.Up * y + lean * 0.6f + o * 2f, at + Vector3.Up * y + lean * 0.6f + o * 3.6f + Vector3.Up * 1.2f }, r * 0.34f, 0.06f, c, Pat.Bark, 5); }
    }
    /// <summary>A door's frame of living wood: two trunks that lean together over it.</summary>
    public static void WoodArch(Mason m, float wide, float high)
    {
        foreach (float s in new[] { -1f, 1f })
        {
            WarrenLook.RootLimb(m, new Vector3[] { new(s * (wide * 0.5f + 0.75f), -0.2f, 0f), new(s * (wide * 0.5f + 0.55f), high * 0.6f, 0f), new(s * wide * 0.3f, high + 0.7f, 0f), new(-s * wide * 0.2f, high + 1.5f, 0f) }, 0.95f, 0.4f, Iron, 9, 4);
            for (int i = 0; i < 3; i++) WarrenLook.RootFall(m, new(s * m.R(0.2f, wide * 0.4f), high + 0.6f, m.R(-0.5f, 0.5f)), new(s * (wide * 0.5f + 0.2f), m.R(0.4f, 1.4f), m.R(-0.7f, 0.7f)), 0.07f);
        }
    }
    /// <summary>A door that asks: living boards grown together, a hollow in the middle, and the ask cut into the bark over it (one, two or three rings).</summary>
    public static void AskingDoor(Mason m, float w, float h, float deep, int rings)
    {
        int n = 5; for (int i = 0; i < n; i++) { float x = (i + 0.5f) / n * w - w * 0.5f; WarrenLook.RootLimb(m, new Vector3[] { new(x + m.R(-0.1f, 0.1f), -0.1f, 0f), new(x + m.R(-0.14f, 0.14f), h * 0.5f, m.R(-0.08f, 0.08f)), new(x + m.R(-0.1f, 0.1f), h + 0.1f, 0f) }, w / n * 0.66f, w / n * 0.6f, i % 2 == 0 ? Root : RootPale.Darkened(0.12f), 8, 4); }
        foreach (float s in new[] { -1f, 1f })
        {
            m.Ball(new(0.52f, 0.34f, 0.3f), new(0f, 1.25f, s * (deep * 0.5f + 0.42f)), RootPale, Pat.Bark, sides: 10, rings: 5); m.Ball(new(0.36f, 0.16f, 0.2f), new(0f, 1.5f, s * (deep * 0.5f + 0.52f)), IronDark, Pat.Plain, sides: 10, rings: 4);
            for (int r = 0; r < rings; r++) { float q = 0.24f + r * 0.2f; var was = new Vector3(0f, 2.65f + q, s * (deep * 0.5f + 0.5f)); for (int i = 1; i <= 14; i++) { float a = Mathf.Tau * i / 14f; var p = new Vector3(Mathf.Sin(a) * q, 2.65f + Mathf.Cos(a) * q, s * (deep * 0.5f + 0.5f)); m.Seam(was, p, new Vector3(0f, 0f, s), 0.05f, Ring); was = p; } }
        }
    }
    /// <summary>Roots hanging shut across an opening w wide.</summary>
    public static void RootCurtain(Mason m, float w, float h)
    {
        for (int i = 0; i < 14; i++) { float x = (i + 0.5f) / 14f * w - w * 0.5f; WarrenLook.RootFall(m, new(x, h + m.R(-0.4f, 0.6f), m.R(-0.3f, 0.3f)), new(x + m.R(-0.5f, 0.5f), 0f, m.R(-0.5f, 0.5f)), m.R(0.12f, 0.24f)); }
        for (int i = 0; i < 4; i++) { float y = m.R(0.6f, h * 0.85f); WarrenLook.RootLimb(m, new Vector3[] { new(-w * 0.5f, y, 0f), new(0f, y + m.R(-0.7f, 0.7f), m.R(-0.5f, 0.5f)), new(w * 0.5f, y + m.R(-0.6f, 0.6f), 0f) }, 0.2f, 0.16f, Root, 6, 3); }
    }
    /// <summary>The hollow wall: a round patch of paler, looser roots and mortar in the thick of the wood.</summary>
    public static void HollowPatch(Mason m, float w, float h)
    {
        for (int i = 0; i < 16; i++) { float x = m.R(-w * 0.44f, w * 0.44f), y = m.R(0.3f, h * 0.92f); m.Ball(new(m.R(0.5f, 0.85f), m.R(0.35f, 0.6f), 0.35f), new(x, y, m.R(-0.15f, 0.1f)), C("#7D776C").Lerp(RootPale, m.R(0f, 0.5f)), Pat.Plain, sides: 7, rings: 4, rough: 0.12f); }
        RootCurtain(m, w, h);
    }
    /// <summary>A fallen trunk for a path: a mossy tread on a round log, with stubs of its limbs at the edges.</summary>
    public static void LogWay(Mason m, IReadOnlyList<Vector3> p, float half, int from, int to)
    {
        for (int i = from; i < to; i++)
        {
            Vector3 s0 = Side(p, i) * half, s1 = Side(p, i + 1) * half, a = p[i], b = p[i + 1]; float t0 = 0.8f + 0.2f * Small.GetNoise2D(a.X, a.Z), t1 = 0.8f + 0.2f * Small.GetNoise2D(b.X, b.Z);
            Vector3[] R0 = Round(a, s0), R1 = Round(b, s1);
            for (int k = 0; k + 1 < R0.Length; k++)
            {
                bool top = k < 2; var c0 = top ? Dim(Moss.Lerp(RootPale, 0.35f), t0) : Iron; var c1 = top ? Dim(Moss.Lerp(RootPale, 0.35f), t1) : Iron; var mid = (a + b) * 0.5f + Vector3.Down * half * 0.4f;
                var v = new[] { R0[k], R1[k], R1[k + 1], R0[k + 1] }; Vector3 N(Vector3 q, Vector3 c) => top ? Vector3.Up : (q - c - Vector3.Down * half * 0.4f).Normalized();
                Outward(m, (v[0] + v[2]) * 0.5f + ((v[0] + v[2]) * 0.5f - mid) * 9f, v, new[] { N(v[0], a), N(v[1], b), N(v[2], b), N(v[3], a) }, new[] { c0, c1, c1, c0 }, new Vector2[] { new(i, k * 0.6f), new(i + 1, k * 0.6f), new(i + 1, k * 0.6f + 0.6f), new(i, k * 0.6f + 0.6f) }, top ? Pat.Earth : Pat.Bark);
            }
            if (i % 5 == 0) { float q = m.Chance(0.5f) ? 1f : -1f; m.Limb(new[] { a + s0 * q * 0.95f + Vector3.Down * 0.2f, a + s0 * q * 1.35f + Vector3.Up * 0.7f, a + s0 * q * 1.5f + Vector3.Up * 1.6f }, 0.16f, 0.05f, Iron, Pat.Bark, 5); }
        }
        static Vector3[] Round(Vector3 c, Vector3 s) => new[] { c - s, c, c + s, c + s * 1.04f + Vector3.Down * s.Length() * 0.5f, c + s * 0.7f + Vector3.Down * s.Length() * 1.1f, c + Vector3.Down * s.Length() * 1.35f, c - s * 0.7f + Vector3.Down * s.Length() * 1.1f, c - s * 1.04f + Vector3.Down * s.Length() * 0.5f, c - s };
    }

    // ------------------------------------------------------------------ Ironroot's small things
    public static readonly Color Bronze = C("#8E6B38"), BronzeDark = C("#4F4430"), Verdigris = C("#5F8272"), Sap = C("#6A4C1E"), SapPale = C("#8E7238"), SapDark = C("#3F2412"), GreyStone = C("#A8A294");
    /// <summary>A bronze bell by its middle, r = its widest radius. Hung = the length of root it hangs from (0 = none).</summary>
    public static void Bell(Mason m, Vector3 at, float r, float hung = 0f, bool clapper = true)
    {
        var cut = new[] { (1f, -1f), (0.93f, -0.9f), (0.78f, -0.62f), (0.66f, -0.2f), (0.6f, 0.25f), (0.52f, 0.6f), (0.34f, 0.84f), (0.1f, 0.93f) }; const int n = 16;
        for (int k = 0; k + 1 < cut.Length; k++) for (int i = 0; i < n; i++)
        {
            Vector3 V(int a, int b) { float q = Mathf.Tau * a / n; return at + new Vector3(Mathf.Sin(q) * cut[b].Item1, cut[b].Item2, Mathf.Cos(q) * cut[b].Item1) * r; }
            Vector3 N(int a, int b) { float q = Mathf.Tau * a / n; return new Vector3(Mathf.Sin(q), b >= 5 ? 0.8f : 0.15f, Mathf.Cos(q)).Normalized(); }
            Color K(int a, int b) => Bronze.Lerp(BronzeDark, b == 0 ? 0.5f : 0.15f).Lerp(Verdigris, Mathf.Clamp(Small.GetNoise3D(a * 2.1f, b * 3f, r * 9f) * 1.3f + b * 0.05f, 0f, 0.65f));
            var mid = (V(i, k) + V(i + 1, k + 1)) * 0.5f; Outward(m, mid + (mid - at) * 5f, new[] { V(i, k), V(i + 1, k), V(i + 1, k + 1), V(i, k + 1) }, new[] { N(i, k), N(i + 1, k), N(i + 1, k + 1), N(i, k + 1) }, new[] { K(i, k), K((i + 1) % n, k), K((i + 1) % n, k + 1), K(i, k + 1) }, new Vector2[] { new(i, k), new(i + 1, k), new(i + 1, k + 1), new(i, k + 1) }, Pat.Metal);
            if (k < 4)
            {   // the dark inside
                var a0 = V(i, k).Lerp(at with { Y = V(i, k).Y }, 0.07f); var a1 = V(i + 1, k).Lerp(at with { Y = V(i, k).Y }, 0.07f); var b0 = V(i, k + 1).Lerp(at with { Y = V(i, k + 1).Y }, 0.07f); var b1 = V(i + 1, k + 1).Lerp(at with { Y = V(i, k + 1).Y }, 0.07f); var inw = ((at - mid) with { Y = 0f }).Normalized();
                Outward(m, at, new[] { a0, a1, b1, b0 }, new[] { inw, inw, inw, inw }, new[] { BronzeDark, BronzeDark, Black, Black }, new Vector2[] { new(0, 0), new(1, 0), new(1, 1), new(0, 1) }, Pat.Plain);
            }
        }
        foreach (float y in new[] { -0.86f, 0.42f }) for (int i = 0; i < n; i++) { float a = Mathf.Tau * i / n, b = Mathf.Tau * (i + 1) / n, w = (y < 0f ? 0.93f : 0.58f) * r; m.Limb(new[] { at + new Vector3(Mathf.Sin(a) * w, y * r, Mathf.Cos(a) * w), at + new Vector3(Mathf.Sin(b) * w, y * r, Mathf.Cos(b) * w) }, r * 0.045f, r * 0.045f, Bronze.Lightened(0.1f), Pat.Metal, 4); }
        if (clapper) { m.Limb(new[] { at + Vector3.Up * r * 0.6f, at + Vector3.Down * r * 0.85f }, r * 0.05f, r * 0.06f, BronzeDark, Pat.Metal, 5); m.Ball(new(r * 0.17f, r * 0.2f, r * 0.17f), at + Vector3.Down * r * 0.98f, BronzeDark, Pat.Metal, sides: 8, rings: 5); }
        foreach (float s in new[] { -1f, 1f }) m.Limb(new[] { at + new Vector3(s * r * 0.22f, r * 0.86f, 0f), at + new Vector3(s * r * 0.2f, r * 1.12f, 0f), at + new Vector3(0f, r * 1.24f, 0f) }, r * 0.07f, r * 0.06f, BronzeDark, Pat.Metal, 5);
        if (hung > 0f) WarrenLook.RootFall(m, at + Vector3.Up * (r * 1.2f + hung), at + Vector3.Up * r * 1.15f, r * 0.12f + 0.02f);
    }
    /// <summary>A blister of old sap gone hard as glass, in the bounds of its box: a few swollen drops run together over a root.</summary>
    public static void SapGlass(Mason m, Vector3 size)
    {
        float w = size.X * 0.5f, y0 = -size.Y * 0.5f; WarrenLook.RootLimb(m, new Vector3[] { new(-w * 1.7f, y0 - 0.15f, w * 0.9f), new(-w * 0.4f, y0 + 0.22f, w * 0.5f), new(w * 0.7f, y0 + 0.18f, -w * 0.3f), new(w * 1.8f, y0 - 0.2f, -w * 0.8f) }, 0.2f, 0.12f, Iron, 7, 3);
        // drops that ran down and set one over another
        foreach (var (x, z, r, y, h, c) in new[] { (0f, 0.1f, 0.84f, 0.36f, 0.4f, Sap), (0.24f, -0.14f, 0.62f, 0.52f, 0.34f, Sap.Lerp(SapPale, 0.35f)), (-0.2f, 0.12f, 0.5f, 0.68f, 0.28f, Sap.Lerp(SapPale, 0.7f)), (-0.5f, -0.3f, 0.4f, 0.2f, 0.26f, Sap.Lerp(SapDark, 0.4f)), (0.55f, 0.3f, 0.36f, 0.18f, 0.22f, Sap) })
            m.Round(new(w * r, size.Y * h, w * r * 0.95f), new(w * x, y0 + size.Y * y, w * z), c, Pat.Glass, 20, 12, 0.02f);
        for (int i = 0; i < 6; i++) { float a = i * 1.05f + m.R(0f, 0.4f), r = m.R(0.06f, 0.13f); m.Ball(new(r, r * m.R(0.8f, 1.3f), r), new(Mathf.Sin(a) * w * 0.9f, y0 + r * 0.6f, Mathf.Cos(a) * w * 0.9f), Sap.Lerp(SapPale, m.R(0f, 0.7f)), Pat.Glass, sides: 10, rings: 6); }
    }
    /// <summary>A standing stone in the bounds of its box, split near through: the crack is dark and runs from the head to the foot on both faces.</summary>
    public static void SplitStone(Mason m, Vector3 size, Color c, bool cult = false)
    {
        float top = size.Y * 0.5f, z = size.Z * 0.5f, w = size.X * 0.5f; float lean = m.R(-0.04f, 0.04f);
        // two halves that no longer quite meet
        m.Frame(new Transform3D(Basis.FromEuler(new(0f, 0f, lean + 0.02f)), new(-w * 0.49f, -0.02f, 0f)), () => WarrenLook.Slab(m, new(size.X * 0.52f, size.Y * 0.98f, size.Z), c));
        m.Frame(new Transform3D(Basis.FromEuler(new(0f, 0f, lean - 0.03f)), new(w * 0.5f, -size.Y * 0.045f, 0.03f)), () => WarrenLook.Slab(m, new(size.X * 0.5f, size.Y * 0.9f, size.Z * 0.94f), c.Darkened(0.07f)));
        foreach (float s in new[] { -1f, 1f })
        {
            var p = new Vector3(m.R(-0.08f, 0.08f), -top + 0.05f, s * z * 1.02f); int n = 7;
            for (int i = 1; i <= n; i++) { var q = new Vector3(m.R(-0.13f, 0.13f) * w, -top + size.Y * 0.93f * i / n, s * z * 1.02f); m.Limb(new[] { p, q }, 0.045f, 0.045f, Black, Pat.Plain, 4); if (i is 3 or 5) m.Limb(new[] { q, q + new Vector3((i == 3 ? 1f : -1f) * w * 0.6f, 0.3f, 0f) }, 0.03f, 0.012f, Black, Pat.Plain, 4); p = q; }
        }
        WarrenLook.Rubble(m, new(0f, -top, 0f), Mathf.Max(size.X, size.Z) * 0.75f, 9, c.Darkened(0.12f));
        if (cult)
        {   // a shrine put up again out of broken pieces: iron cramps across the split, a shelf with stubs of tallow
            foreach (float y in new[] { -0.2f, 0.25f }) m.Limb(new Vector3[] { new(-0.45f, y * size.Y, z * 1.06f), new(-0.4f, y * size.Y, z * 1.14f), new(0.4f, y * size.Y + 0.05f, z * 1.14f), new(0.45f, y * size.Y + 0.05f, z * 1.06f) }, 0.05f, 0.05f, IronDark, Pat.Metal, 5);
            foreach (float s in new[] { -1f, 1f }) { m.Frame(new Vector3(0f, -top + 0.5f, s * (z + 0.22f)), 0f, () => WarrenLook.Slab(m, new(size.X * 0.8f, 0.22f, 0.5f), c.Darkened(0.15f))); for (int i = 0; i < 5; i++) m.Drum(0.05f, 0.045f, m.R(0.06f, 0.2f), new(m.R(-1f, 1f) * w * 0.7f, -top + 0.61f, s * (z + 0.24f)), Bone, Pat.Plain, 6); }
        }
    }
    /// <summary>A hollow iron stump that rings: a broken bole with a dark mouth and a bright worn rim.</summary>
    public static void HollowStump(Mason m)
    {
        const int n = 14; float R(float a, float y) => (0.72f + 0.34f * Mathf.Pow(1f - y, 3f)) * (1f + 0.09f * Mathf.Sin(a * 5f + 1f)); float Rim(float a) => 1.42f + 0.2f * Mathf.Sin(a * 3f) + 0.1f * Mathf.Sin(a * 7f);
        for (int i = 0; i < n; i++)
        {
            float a = Mathf.Tau * i / n, b = Mathf.Tau * (i + 1) / n; Vector3 V(float q, float y, float k = 1f) => new(Mathf.Sin(q) * R(q, y) * k, y * Rim(q) - 0.05f, Mathf.Cos(q) * R(q, y) * k);
            for (int k = 0; k < 4; k++) { float y0 = k / 4f, y1 = (k + 1) / 4f; var o = new Vector3(Mathf.Sin((a + b) * 0.5f), 0f, Mathf.Cos((a + b) * 0.5f)); Vector3 N(float q) => new(Mathf.Sin(q), 0.2f, Mathf.Cos(q)); Outward(m, o * 9f, new[] { V(a, y0), V(b, y0), V(b, y1), V(a, y1) }, new[] { N(a), N(b), N(b), N(a) }, new[] { Iron, Iron, RootPale, RootPale }, new Vector2[] { new(i, k), new(i + 1, k), new(i + 1, k + 1), new(i, k + 1) }, Pat.Bark); }
            Outward(m, Vector3.Up * 9f, new[] { V(a, 1f), V(b, 1f), V(b, 1f, 0.78f), V(a, 1f, 0.78f) }, new[] { Vector3.Up, Vector3.Up, Vector3.Up, Vector3.Up }, new[] { Ring.Darkened(0.35f), Ring.Darkened(0.35f), Rust, Rust }, new Vector2[] { new(i, 0), new(i + 1, 0), new(i + 1, 1), new(i, 1) }, Pat.Metal);
            var inw = -new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)); Outward(m, Vector3.Up * 1.2f, new[] { V(a, 1f, 0.78f), V(b, 1f, 0.78f), V(b, 0.35f, 0.6f), V(a, 0.35f, 0.6f) }, new[] { inw, inw, inw, inw }, new[] { Rust.Darkened(0.4f), Rust.Darkened(0.4f), Black, Black }, new Vector2[] { new(i, 0), new(i + 1, 0), new(i + 1, 1), new(i, 1) }, Pat.Bark);
            Outward(m, Vector3.Up * 9f, new[] { V(a, 0.35f, 0.6f), V(b, 0.35f, 0.6f), new(0.02f, 0.45f, 0f), new(0f, 0.45f, 0f) }, new[] { Vector3.Up, Vector3.Up, Vector3.Up, Vector3.Up }, new[] { Black, Black, Black, Black }, new Vector2[] { new(0, 0), new(1, 0), new(1, 1), new(0, 1) }, Pat.Plain);
        }
        for (int i = 0; i < 5; i++) { float a = i * 1.26f + m.R(0f, 0.4f); var o = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)); m.Limb(new[] { o * 0.8f + Vector3.Up * 0.45f, o * 1.4f + Vector3.Up * 0.14f, o * 2f + Vector3.Down * 0.08f }, 0.22f, 0.07f, IronDark, Pat.Bark, 6); }
    }
    /// <summary>A living bough that lies over a gap from z 0 to l: three limbs side by side, moss on their backs, twigs at the sides.</summary>
    public static void Bough(Mason m, float half, float l)
    {
        for (int i = -1; i <= 1; i++) { float r = half * (i == 0 ? 0.42f : 0.36f), x = i * half * 0.66f; WarrenLook.RootLimb(m, new Vector3[] { new(x * 0.8f, -r - 0.02f, -0.7f), new(x, -r, l * 0.35f), new(x * 1.05f, -r, l * 0.75f), new(x * 0.95f, -r * 0.9f, l + 0.4f) }, r, r * 0.82f, i == 0 ? Moss.Lerp(RootPale, 0.3f) : Iron.Lerp(MossDark, 0.35f), 9, 4); }
        for (int i = 0; i < 7; i++) { float s = i % 2 == 0 ? 1f : -1f, z = l * (0.12f + i * 0.12f); m.Limb(new Vector3[] { new(s * half * 0.85f, -0.35f, z), new(s * half * 1.35f, -0.1f, z + 0.5f), new(s * half * m.R(1.6f, 2.1f), m.R(-0.5f, 0.35f), z + m.R(0.7f, 1.3f)) }, 0.13f, 0.03f, Iron, Pat.Bark, 5); }
    }
    /// <summary>One thing on the forest floor: a clump of fern, a stone with moss, a fallen limb, or pale shelf mushrooms on a root.</summary>
    public static void Undergrowth(Mason m, Vector3 at, float yaw)
    {
        float what = m.R(0f, 1f);
        if (what < 0.62f)
        {
            int n = 7; float r = m.R(0.6f, 1.2f), a0 = m.R(0f, Mathf.Tau); var tone = m.Chance(0.25f) ? Rust.Lerp(Moss, 0.4f) : Moss.Lightened(m.R(0.05f, 0.2f));
            for (int i = 0; i < n; i++)
            {   // a frond: up, out and over, a narrow leaf with a fold down the middle
                float a = a0 + i * Mathf.Tau / n + m.R(-0.3f, 0.3f), k = r * m.R(0.75f, 1.1f); var o = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)); var x = o.Cross(Vector3.Up) * 0.17f * k;
                var p0 = at; var p1 = at + o * k * 0.45f + Vector3.Up * k * 0.7f; var p2 = at + o * k + Vector3.Up * k * 0.62f; var p3 = at + o * k * 1.45f + Vector3.Up * k * 0.22f; var up = (Vector3.Up + o * 0.4f).Normalized(); var ns = new[] { up, up, up, up }; var dark = tone.Darkened(0.45f);
                foreach (float s in new[] { -1f, 1f }) foreach (bool under in new[] { false, true })
                {
                    var eye = under ? Vector3.Down * 60f : Vector3.Up * 60f; var fold = Vector3.Down * 0.05f * k;
                    Outward(m, at + eye, new[] { p0, p0 + x * s * 0.3f, p1 + x * s + fold, p1 }, (Vector3[])ns.Clone(), new[] { dark, dark, tone, tone }, new Vector2[4], Pat.Plain);
                    Outward(m, at + eye, new[] { p1, p1 + x * s + fold, p2 + x * s * 0.8f + fold, p2 }, (Vector3[])ns.Clone(), new[] { tone, tone, tone, tone }, new Vector2[4], Pat.Plain);
                    Outward(m, at + eye, new[] { p2, p2 + x * s * 0.8f + fold, p3 + x * s * 0.05f, p3 }, (Vector3[])ns.Clone(), new[] { tone, tone, tone.Lightened(0.1f), tone.Lightened(0.1f) }, new Vector2[4], Pat.Plain);
                }
            }
        }
        else if (what < 0.8f) { float r = m.R(0.25f, 0.6f); m.Ball(new(r, r * 0.62f, r * 0.85f), at + Vector3.Up * r * 0.2f, GreyStone.Darkened(0.2f), Pat.Earth, sides: 9, rings: 5, rough: 0.08f); m.Ball(new(r * 0.86f, r * 0.42f, r * 0.72f), at + Vector3.Up * r * 0.46f, Moss, Pat.Earth, sides: 9, rings: 4, rough: 0.08f); }
        else if (what < 0.92f) { float a = yaw + m.R(-0.7f, 0.7f), l = m.R(1.2f, 2.4f); var o = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)); WarrenLook.RootLimb(m, new[] { at - o * l + Vector3.Up * 0.05f, at + Vector3.Up * 0.16f, at + o * l + Vector3.Up * 0.04f }, 0.17f, 0.07f, Iron.Lerp(MossDark, m.R(0f, 0.6f)), 7, 3); }
        else for (int i = 0; i < 6; i++) { float h = m.R(0.12f, 0.34f), r = h * 0.55f; var p = at + new Vector3(m.R(-0.4f, 0.4f), 0f, m.R(-0.4f, 0.4f)); m.Drum(r * 0.2f, r * 0.16f, h, p, Bone, Pat.Plain, 6); m.Ball(new(r, r * 0.45f, r), p + Vector3.Up * h, Bone.Lerp(Rust, m.R(0.2f, 0.6f)), Pat.Plain, sides: 9, rings: 4); }
    }
    /// <summary>The Ringing Tree: one bole split down the middle long ago and still standing, a bright worn hollow between the halves.</summary>
    public static void RingingTree(Mason m)
    {
        foreach (float s in new[] { -1f, 1f })
        {
            WarrenLook.RootLimb(m, new Vector3[] { new(s * 0.75f, -0.4f, 0f), new(s * 0.95f, 2.4f, 0f), new(s * 1.7f, 6f, s * 0.4f), new(s * 3.1f, 11f, s * 1.1f), new(s * 3.6f, 17f, s * 0.6f) }, 1.05f, 0.32f, s < 0f ? Iron : Iron.Lerp(Rust, 0.25f), 11, 5);
            for (int i = 0; i < 5; i++) { float a = s * (0.35f + i * 0.62f); var o = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)); WarrenLook.RootLimb(m, new[] { o * 0.9f + Vector3.Up * 1.1f, o * 1.9f + Vector3.Up * 0.42f, o * m.R(3f, 4.2f) + Vector3.Down * 0.15f }, 0.42f, 0.12f, IronDark, 7, 3); }
            for (int i = 0; i < 4; i++) { float y = 7f + i * 2.4f; var from = new Vector3(s * (1.95f + i * 0.45f), y, s * 0.6f); m.Limb(new[] { from, from + new Vector3(s * 1.6f, 1.1f, m.R(-1.4f, 1.4f)), from + new Vector3(s * 3f, 2.6f, m.R(-2.6f, 2.6f)) }, 0.22f, 0.04f, Iron, Pat.Bark, 5); }
            // the split's inner face, worn pale where every hand has touched it
            for (int k = 0; k < 9; k++) { float y = 0.6f + k * 0.3f, r = 0.2f + 0.05f * Mathf.Sin(k * 2f); m.Ball(new(0.1f, 0.2f, r), new(s * (0.02f + k * 0.02f), y, -0.5f + 0.05f * Mathf.Sin(k * 1.7f)), Ring.Lerp(RootPale, 0.6f).Darkened(0.2f), Pat.Bark, sides: 8, rings: 5); }
        }
    }
}
