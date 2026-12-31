using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Remiris.Art;

/// <summary>[DRAFT - Claude] 12/30. The inside of the Draw labyrinth, built in code after the paper kit (vault
/// art/Deep_warren_kit_v1_OPTION.md): earth dug by hand and held by roots, pale cairns with a small lamp, no sky, and one cold white
/// place, the Throne Well. Violet shows only where something pulls. A room is a shell seen from inside: walls and roof in one
/// surface, and the same triangles are what a body and the camera meet. All numbers PROTOTYPE.
/// Frame of a room: x across, z the way on, y 0 the floor, the entry at the origin.</summary>
public static partial class WarrenLook
{
    public static readonly Color Earth = C("#675142"), EarthDark = C("#392C24"), EarthPale = C("#8E775F"), RootDeep = C("#54402E"), Pull = C("#6B4FA8"), PullPale = C("#B9A2EA"), White = C("#D9DCE2"), WhiteShade = C("#7C8290"), MossC = C("#5A6A3C"), Foot = C("#F2E6C8"), Drip = C("#A9D2EA");
    static readonly FastNoiseLite Dig = new() { Seed = 44, Frequency = 0.16f, FractalOctaves = 2, NoiseType = FastNoiseLite.NoiseTypeEnum.Simplex }, Vein = new() { Seed = 12, Frequency = 0.09f, FractalOctaves = 2, NoiseType = FastNoiseLite.NoiseTypeEnum.Simplex };

    /// <summary>A way through a wall: 0 the near wall, 1 the far wall, 2 the left, 3 the right. U = its middle along the wall, Y its sill.</summary>
    public readonly record struct Hole(int Side, float U, float Y, float W, float H);
    /// <summary>What the walls are made of at a point (the room's own frame).</summary>
    public delegate Color Skin(Vector3 p);

    static Color EarthAt(Vector3 w, float shade)
    {
        float v = Vein.GetNoise3D(w.X, w.Y * 2.4f, w.Z);   // beds of paler and darker soil
        var c = v > 0.25f ? Earth.Lerp(EarthPale, Mathf.Min(1f, (v - 0.25f) * 2f)) : v < -0.15f ? Earth.Lerp(EarthDark, Mathf.Min(1f, (-0.15f - v) * 1.8f)) : Earth;
        return Dim2(c, shade);
    }
    static Color Dim2(Color c, float k) => new(c.R * k, c.G * k, c.B * k);
    static void Solid4(Mason m, List<Vector3> solid, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
    {
        if (solid == null) return;
        foreach (var v in new[] { a, b, c, a, c, d }) solid.Add(m.At * v);
    }
    /// <summary>A quad turned so that it is seen from a point.</summary>
    static void Toward(Mason m, List<Vector3> solid, Vector3 eye, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color ca, Color cb, Color cc, Color cd, Pat p)
    {
        if (a.DistanceSquaredTo(b) < 1e-5f && c.DistanceSquaredTo(d) < 1e-5f) return;
        var n = (b - a).Cross(c - a); if (n.LengthSquared() < 1e-8f) n = (c - a).Cross(d - a);
        if (n.Dot(eye - (a + c) * 0.5f) < 0f) { (b, d) = (d, b); (cb, cd) = (cd, cb); }
        m.Blend(a, b, c, d, ca, cb, cc, cd, p); Solid4(m, solid, a, b, c, d);
    }
    /// <summary>The same with light that runs on over the edges.</summary>
    static void SoftToward(Mason m, List<Vector3> solid, Vector3 eye, Vector3[] v, Vector3[] n, Color[] c, Vector2[] uv, Pat p)
    {
        var f = (v[1] - v[0]).Cross(v[2] - v[0]) + (v[2] - v[0]).Cross(v[3] - v[0]); if (f.LengthSquared() < 1e-9f) return;
        f = f.Normalized(); var mid = (v[0] + v[2]) * 0.5f; bool turn = f.Dot(eye - mid) < 0f; if (turn) f = -f;
        for (int i = 0; i < 4; i++) { n[i] = n[i].LengthSquared() < 1e-9f ? f : n[i].Normalized(); if (n[i].Dot(f) < 0f) n[i] = -n[i]; }
        if (turn) { (v[1], v[3]) = (v[3], v[1]); (n[1], n[3]) = (n[3], n[1]); (c[1], c[3]) = (c[3], c[1]); (uv[1], uv[3]) = (uv[3], uv[1]); }
        m.Soft(v, n, c, uv, p); Solid4(m, solid, v[0], v[1], v[2], v[3]);
    }
    /// <summary>A root: a bent, tapering limb, round to the light.</summary>
    public static void RootLimb(Mason m, IReadOnlyList<Vector3> pts, float r0, float r1, Color col, int sides = 7, int fine = 3)
    {
        var p = new List<Vector3>();
        for (int i = 0; i + 1 < pts.Count; i++) for (int k = 0; k < fine; k++) p.Add(pts[i].CubicInterpolate(pts[i + 1], pts[Math.Max(0, i - 1)], pts[Math.Min(pts.Count - 1, i + 2)], k / (float)fine));
        p.Add(pts[^1]); var x = Vector3.Zero; Vector3[] was = null, wasN = null; float run = 0f;
        for (int i = 0; i < p.Count; i++)
        {
            var way = (p[Math.Min(i + 1, p.Count - 1)] - p[Math.Max(i - 1, 0)]).Normalized(); if (x == Vector3.Zero) x = way.Cross(Mathf.Abs(way.Y) > 0.9f ? Vector3.Right : Up); x = (x - way * x.Dot(way)).Normalized(); var y = way.Cross(x);
            float t = i / (float)(p.Count - 1), r = Mathf.Lerp(r0, r1, t) * (1f + 0.12f * Mathf.Sin(i * 1.9f + r0 * 40f)) * (r1 < r0 * 0.5f ? Mathf.Min(1f, 0.3f + t * 7f) : 1f); var now = new Vector3[sides + 1]; var nn = new Vector3[sides + 1];
            for (int k = 0; k <= sides; k++) { float a = Mathf.Tau * (k % sides) / sides; nn[k] = x * Mathf.Cos(a) + y * Mathf.Sin(a); now[k] = p[i] + nn[k] * r * (1f + 0.14f * Mathf.Sin(a * 3f)); }
            if (was != null)
            {
                float len = p[i].DistanceTo(p[i - 1]);
                for (int k = 0; k < sides; k++) SoftToward(m, null, p[i] + nn[k] * 9f, new[] { was[k], was[k + 1], now[k + 1], now[k] }, new[] { wasN[k], wasN[k + 1], nn[k + 1], nn[k] }, new[] { col, col, col, col }, new Vector2[] { new(k * 0.09f, run), new((k + 1) * 0.09f, run), new((k + 1) * 0.09f, run + len), new(k * 0.09f, run + len) }, Pat.Bark);
                run += len;
            }
            was = now; wasN = nn;
        }
    }
    static float[] Breaks(float from, float to, float step, IEnumerable<float> also)
    {
        var s = new SortedSet<float> { from, to }; foreach (var x in also) if (x > from + 0.05f && x < to - 0.05f) s.Add(x);
        var must = s.ToList(); var o = new List<float> { must[0] };
        for (int i = 1; i < must.Count; i++) { int n = Mathf.Max(1, Mathf.RoundToInt((must[i] - must[i - 1]) / step)); for (int k = 1; k <= n; k++) o.Add(Mathf.Lerp(must[i - 1], must[i], k / (float)n)); }
        return o.ToArray();
    }

    /// <summary>A dug room from inside: walls and roof, corners rounded, cut where the ways go through. The walls stand on or
    /// inside the box they are given, never outside it.</summary>
    public static void Shell(Mason m, List<Vector3> solid, Vector3 size, float round, float rough, IReadOnlyList<Hole> holes, float y0 = 0f, float step = 0.8f, bool roof = true, Pat pat = Pat.Earth, Skin skin = null)
    {
        float hw = size.X * 0.5f, h = size.Y, l = size.Z;
        var xs = Breaks(-hw, hw, step, holes.Where(o => o.Side < 2).SelectMany(o => new[] { o.U - o.W * 0.5f, o.U + o.W * 0.5f }));
        var zs = Breaks(0f, l, step, holes.Where(o => o.Side > 1).SelectMany(o => new[] { o.U - o.W * 0.5f, o.U + o.W * 0.5f }));
        var ys = Breaks(y0, h, step, holes.SelectMany(o => new[] { o.Y, o.Y + o.H }));
        float Edge(Vector3 p)
        {   // how far from a way through: the wall runs true at its edge
            float best = 1f;
            foreach (var o in holes)
            {
                float across = o.Side < 2 ? p.X : p.Z, off = o.Side switch { 0 => p.Z, 1 => l - p.Z, 2 => p.X + hw, _ => hw - p.X };
                if (off > 0.6f) continue;
                float du = Mathf.Max(0f, Mathf.Abs(across - o.U) - o.W * 0.5f), dv = Mathf.Max(0f, Mathf.Max(o.Y - p.Y, p.Y - o.Y - o.H));
                best = Mathf.Min(best, Mathf.Sqrt(du * du + dv * dv) / 1.2f);
            }
            return best;
        }
        Vector3 Map(Vector3 p)
        {
            if (round >= hw && roof)
            {   // a round hall: upright walls, then a dome
                float rise = h * 0.5f, over = Mathf.Clamp((p.Y - h + rise) / rise, 0f, 1f); var flat = new Vector3(p.X, 0f, p.Z - l * 0.5f); float f = Mathf.Max(Mathf.Abs(flat.X), Mathf.Abs(flat.Z)) / hw, th = (f > 0.999f ? over : 2f - f) * Mathf.Pi * 0.25f;
                var way = flat.LengthSquared() < 1e-6f ? Vector3.Right : flat.Normalized(); var at = new Vector3(0f, 0f, l * 0.5f) + way * (hw * Mathf.Cos(th)) + Up * (p.Y > h - rise ? h - rise + rise * Mathf.Sin(th) : p.Y);
                var o = m.At * at; float bump = (Dig.GetNoise3D(o.X * 1.7f, o.Y * 1.7f, o.Z * 1.7f) * 0.5f + 0.5f) * rough * Edge(p); return at + (new Vector3(0f, h * 0.35f, l * 0.5f) - at).Normalized() * bump;
            }
            var c = new Vector3(Mathf.Clamp(p.X, -hw + round, hw - round), roof ? Mathf.Min(p.Y, h - round) : p.Y, Mathf.Clamp(p.Z, round, l - round));
            if (round >= hw) c.X = 0f; if (round >= l * 0.5f) c.Z = l * 0.5f;
            var d = p - c; float len = d.Length(); if (len < 0.001f) return p; d /= len;
            var w = m.At * p; float n = (Dig.GetNoise3D(w.X * 1.7f, w.Y * 1.7f, w.Z * 1.7f) * 0.5f + 0.5f) * rough * Edge(p);
            return c + d * (round - n);
        }
        var eye = new Vector3(0f, 0f, l * 0.5f);
        Color Tone(Vector3 p, Vector3 q)
        {   // darker into the corners and up under the roof
            float up = Mathf.Clamp((p.Y - Mathf.Max(y0, 0f)) / Mathf.Max(1f, h), 0f, 1f), shade = Mathf.Lerp(1.02f, 0.6f, up * up);
            float cx = Mathf.Min(hw - Mathf.Abs(p.X), 1.4f), cz = Mathf.Min(Mathf.Min(p.Z, l - p.Z), 1.4f); shade *= Mathf.Lerp(0.72f, 1f, Mathf.Clamp((cx + cz) / 1.4f, 0f, 1f));
            return skin != null ? Dim2(skin(p), shade) : EarthAt(m.At * q, shade);
        }
        const float E = 0.12f;
        void Face(Vector3 eyeAt, Func<float, float, Vector3> at, float u0, float u1, float v0, float v1)
        {
            var uv = new Vector2[] { new(u0, v0), new(u1, v0), new(u1, v1), new(u0, v1) }; var ps = uv.Select(o => at(o.X, o.Y)).ToArray(); var q = ps.Select(Map).ToArray();
            var ns = uv.Select(o => (Map(at(o.X + E, o.Y)) - Map(at(o.X - E, o.Y))).Cross(Map(at(o.X, o.Y + E)) - Map(at(o.X, o.Y - E)))).ToArray();
            SoftToward(m, solid, eyeAt, q, ns, ps.Select((p, n) => Tone(p, q[n])).ToArray(), uv, pat);
        }
        void Panel(int side, float[] us, Func<float, float, Vector3> at, Func<float, Vector3> middle)
        {
            for (int j = 0; j + 1 < ys.Length; j++)
                for (int i = 0; i + 1 < us.Length; i++)
                {
                    float mu = (us[i] + us[i + 1]) * 0.5f, mv = (ys[j] + ys[j + 1]) * 0.5f;
                    if (holes.Any(o => o.Side == side && Mathf.Abs(mu - o.U) < o.W * 0.5f && mv > o.Y && mv < o.Y + o.H)) continue;
                    Face(middle(mv), at, us[i], us[i + 1], ys[j], ys[j + 1]);
                }
        }
        Vector3 Mid(float v) => new(0f, Mathf.Max(0.2f, Mathf.Min(v, h - round)), l * 0.5f);
        Panel(0, xs, (u, v) => new(u, v, 0f), Mid); Panel(1, xs, (u, v) => new(u, v, l), Mid);
        Panel(2, zs, (u, v) => new(-hw, v, u), Mid); Panel(3, zs, (u, v) => new(hw, v, u), Mid);
        if (!roof) return;
        for (int i = 0; i + 1 < xs.Length; i++)
            for (int j = 0; j + 1 < zs.Length; j++) Face(eye with { Y = Mathf.Max(0.2f, Mathf.Min(1f, h - round)) }, (u, v) => new(u, h, v), xs[i], xs[i + 1], zs[j], zs[j + 1]);
    }

    /// <summary>A beaten floor, paler where feet go. The collision is the block-out's.</summary>
    public static void Ground(Mason m, float x0, float x1, float z0, float z1, IReadOnlyList<Vector2> way, float half, float y = 0.02f, float step = 0.9f, Func<Vector2, bool> skip = null)
    {
        var xs = Breaks(x0, x1, step, Array.Empty<float>()); var zs = Breaks(z0, z1, step, Array.Empty<float>());
        float Off(Vector2 p) { float b = 99f; for (int i = 0; way != null && i + 1 < way.Count; i++) b = Mathf.Min(b, Geometry2D.GetClosestPointToSegment(p, way[i], way[i + 1]).DistanceTo(p)); return b; }
        (Vector3 at, Color c) P(float x, float z)
        {
            var w = m.At * new Vector3(x, 0f, z); float n = Dig.GetNoise3D(w.X * 2.3f, w.Y, w.Z * 2.3f), t = Mathf.SmoothStep(half + 1.1f, half * 0.4f, Off(new(x, z)) + n * 0.8f);
            return (new(x, y + (1f - t) * 0.05f * (n + 1f), z), EarthDark.Lerp(Earth, 0.35f + 0.2f * n).Lerp(EarthPale, t * 0.8f));
        }
        for (int i = 0; i + 1 < xs.Length; i++)
            for (int j = 0; j + 1 < zs.Length; j++)
            {
                if (skip != null && skip(new((xs[i] + xs[i + 1]) * 0.5f, (zs[j] + zs[j + 1]) * 0.5f))) continue;
                var a = P(xs[i], zs[j]); var b = P(xs[i], zs[j + 1]); var c = P(xs[i + 1], zs[j + 1]); var d = P(xs[i + 1], zs[j]);
                Toward(m, null, (a.at + c.at) * 0.5f + Up * 5f, a.at, b.at, c.at, d.at, a.c, b.c, c.c, d.c, Pat.Earth);
            }
    }

    /// <summary>A tunnel through the points (the middle of its floor): an arched roof on a flat floor, a hoop of root every so often.
    /// Pits take the floor's outer strip away on one side for one step.</summary>
    public static void Tunnel(Mason m, List<Vector3> solid, IReadOnlyList<Vector3> pts, float half, float high, float rough, float hoops, Func<int, int> pit = null, bool plain = false)
    {
        const int n = 9; const float Lip = 0.1f;
        var ring = new Vector3[pts.Count][]; var side = new Vector3[pts.Count];
        for (int i = 0; i < pts.Count; i++)
        {
            var t = (pts[Math.Min(i + 1, pts.Count - 1)] - pts[Math.Max(i - 1, 0)]) with { Y = 0f }; t = t.Normalized(); side[i] = new Vector3(t.Z, 0f, -t.X);   // +x when it runs along +z
            ring[i] = new Vector3[n + 1];
            for (int k = 0; k <= n; k++)
            {
                float a = Mathf.Pi * k / n, c = Mathf.Cos(a), s = Mathf.Sin(a); var at = pts[i] + side[i] * (Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), 0.7f) * half) + Up * (Mathf.Pow(Mathf.Max(0f, s), 0.75f) * high);
                var w = m.At * at; float ends = Mathf.Clamp(Mathf.Min(i, pts.Count - 1 - i) / 1.5f, 0f, 1f); float inw = (Dig.GetNoise3D(w.X * 2f, w.Y * 2f, w.Z * 2f) * 0.5f + 0.5f) * rough * ends;
                ring[i][k] = at.Lerp(pts[i] + Up * high * 0.45f, k == 0 || k == n ? 0f : inw / Mathf.Max(half, high));
            }
        }
        var far = new float[pts.Count]; for (int i = 1; i < pts.Count; i++) far[i] = far[i - 1] + pts[i].DistanceTo(pts[i - 1]);
        Color T(int i, int k) => EarthAt(m.At * ring[i][k], Mathf.Lerp(1f, 0.62f, Mathf.Sin(Mathf.Pi * k / n)));
        for (int i = 0; i + 1 < pts.Count; i++)
        {
            var eye = (pts[i] + pts[i + 1]) * 0.5f + Up * high * 0.45f;
            Vector3 N(int a, int k) => (ring[Math.Min(a + 1, pts.Count - 1)][k] - ring[Math.Max(a - 1, 0)][k]).Cross(ring[a][Math.Min(k + 1, n)] - ring[a][Math.Max(k - 1, 0)]);
            float g0 = far[i], g1 = far[i + 1], arc = Mathf.Pi * half / n;
            for (int k = 0; k < n; k++) SoftToward(m, solid, eye, new[] { ring[i][k], ring[i + 1][k], ring[i + 1][k + 1], ring[i][k + 1] }, new[] { N(i, k), N(i + 1, k), N(i + 1, k + 1), N(i, k + 1) }, new[] { T(i, k), T(i + 1, k), T(i + 1, k + 1), T(i, k + 1) }, new Vector2[] { new(g0, k * arc), new(g1, k * arc), new(g1, (k + 1) * arc), new(g0, (k + 1) * arc) }, Pat.Earth);
            int gone = pit?.Invoke(i) ?? 0;
            Vector3 F(int j, float x) => pts[j] + side[j] * x + Up * 0.015f;
            void Floor(float a, float b, bool path) { var ca = path ? EarthPale.Lerp(Earth, 0.35f) : EarthDark.Lerp(Earth, 0.4f); var cb = b > 0f && a >= 0f ? EarthDark.Lerp(Earth, 0.4f) : EarthPale.Lerp(Earth, 0.35f); if (plain) ca = cb = Earth; Toward(m, solid, eye, F(i, a), F(i + 1, a), F(i + 1, b), F(i, b), a < 0f ? EarthDark.Lerp(Earth, 0.4f) : ca, a < 0f ? EarthDark.Lerp(Earth, 0.4f) : ca, cb, cb, Pat.Earth); }
            if (gone >= 0) Floor(-half, 0f, false); else Floor(-Lip, 0f, true);
            if (gone <= 0) Floor(0f, half, true); else Floor(0f, Lip, true);
        }
        if (hoops <= 0f) return;
        float run = 0f, next = hoops * 0.5f;
        for (int i = 1; i < pts.Count - 1; i++)
        {
            run += pts[i].DistanceTo(pts[i - 1]); if (run < next) continue; next += hoops * m.R(0.7f, 1.3f);
            var t = side[i].Cross(Up); var bow = new List<Vector3>();
            for (int k = 0; k <= n; k++) bow.Add(ring[i][k].Lerp(pts[i] + Up * high * 0.45f, 0.03f) + t * m.R(-0.18f, 0.18f) + (k == 0 || k == n ? Vector3.Down * 0.2f : Vector3.Zero));
            if (m.Chance(0.5f)) bow.Reverse(); float r = Mathf.Min(0.16f, high * 0.07f); RootLimb(m, bow, r * 1.35f, r * 0.7f, RootDeep.Darkened(m.R(0f, 0.25f)), 7, 2);
        }
    }

    /// <summary>Straight points with a step between them, for a tunnel.</summary>
    public static List<Vector3> Line(Vector3 a, Vector3 b, float step) { int n = Mathf.Max(2, Mathf.RoundToInt(a.DistanceTo(b) / step)); return Enumerable.Range(0, n + 1).Select(i => a.Lerp(b, i / (float)n)).ToList(); }

    /// <summary>A bow of twisted root round a way through a wall. The way's sill at the origin, seen from +Z or -Z.</summary>
    public static void RootArch(Mason m, float w, float h, float thick = 0.2f)
    {
        for (int s = 0; s < 3; s++)
        {
            var p = new List<Vector3>(); float o = thick * (0.5f + s * 0.55f), z = (s - 1) * thick * 0.7f;
            for (int i = 0; i <= 10; i++) { float a = Mathf.Pi * i / 10f, c = Mathf.Cos(a), y = Mathf.Pow(Mathf.Sin(a), 0.6f); p.Add(new(Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), 0.45f) * (w * 0.5f + o) + m.R(-0.05f, 0.05f), i is 0 or 10 ? -0.25f : y * (h + o) + m.R(-0.05f, 0.05f), z + m.R(-0.08f, 0.08f))); }
            if (s == 1) p.Reverse(); RootLimb(m, p, thick * 1.05f, thick * 0.6f, RootDeep.Darkened(s * 0.1f), 8, 2);
        }
    }
    /// <summary>Roots that come through a roof and hang, or run down a wall to the floor.</summary>
    public static void RootFall(Mason m, Vector3 top, Vector3 foot, float r, int kinks = 6)
    {
        var p = new List<Vector3>(); for (int i = 0; i <= kinks; i++) { float t = i / (float)kinks; p.Add(top.Lerp(foot, t) + new Vector3(m.R(-0.2f, 0.2f), 0f, m.R(-0.2f, 0.2f)) * (i == 0 ? 0f : 1f)); }
        RootLimb(m, p, r, r * 0.3f, RootDeep.Darkened(m.R(0f, 0.3f)), r < 0.06f ? 4 : 7, r < 0.06f ? 2 : 3);
    }
    public static void Rootlets(Mason m, Vector3 at, float spread, int n, float len) { for (int i = 0; i < n; i++) { var o = at + new Vector3(m.R(-spread, spread), 0f, m.R(-spread, spread)); RootFall(m, o + Up * 0.3f, o + new Vector3(m.R(-0.3f, 0.3f), -len * m.R(0.4f, 1f), m.R(-0.3f, 0.3f)), 0.035f, 3); } }
    /// <summary>A Listener's cairn. Lit ones carry a lamp.</summary>
    public static void DeepCairn(Mason m, Vector3 at, float s, bool lit = true)
    {
        if (lit) { CairnAt(m, at, s); return; }
        float y = 0f; for (int i = 0; i < 5; i++) { float r = (0.6f - i * 0.1f) * s, h = (0.32f - i * 0.03f) * s; m.Ball(new(r, h * 0.62f, r * 0.9f), at + new Vector3(m.R(-0.05f, 0.05f), y + h * 0.5f, m.R(-0.05f, 0.05f)), Cairn.Darkened(m.R(0.05f, 0.25f)), Pat.Plain, sides: 7, rings: 4, rough: 0.05f); y += h; }
    }
    /// <summary>A lamp on an iron bracket, for a wall that faces +Z.</summary>
    public static void Bracket(Mason m, Vector3 at, float yaw) => m.Frame(at, yaw, () => { m.Box(new(0.16f, 0.5f, 0.05f), new(0f, 0f, 0.03f), Iron, Pat.Metal); m.Limb(new Vector3[] { new(0f, 0.1f, 0f), new(0f, 0.32f, 0.2f), new(0f, 0.28f, 0.42f) }, 0.03f, 0.025f, Iron, Pat.Metal, 4); Lantern(m, new(0f, 0.02f, 0.42f), 0.8f); });
    public static void Rubble(Mason m, Vector3 at, float r, int n, Color c) { for (int i = 0; i < n; i++) { float s = m.R(0.12f, 0.42f); m.Ball(new(s, s * 0.7f, s * 0.85f), at + new Vector3(m.R(-r, r), s * 0.35f, m.R(-r, r)), c.Darkened(m.R(0f, 0.3f)), Pat.Earth, sides: 6, rings: 3, rough: 0.12f); } }
    public static void MossBed(Mason m, float w, float l, int n) { for (int i = 0; i < n; i++) { float s = m.R(0.6f, 1.5f); m.Ball(new(s, s * 0.35f, s * 0.9f), new(m.R(-w, w), 0.05f, m.R(-l, l)), MossC.Darkened(m.R(0f, 0.35f)), Pat.Earth, sides: 8, rings: 4, rough: 0.12f); } }

    // ------------------------------------------------------------------ what pulls
    /// <summary>A split that glows. Runs up the wall that faces +Z.</summary>
    public static void Split(Mason m, float high, float wide, Color c)
    {
        var p = new Vector3(0f, -high * 0.5f, 0.05f); int n = Mathf.Max(5, (int)(high / 0.7f));
        for (int i = 0; i < n; i++)
        {
            var q = new Vector3(m.R(-0.35f, 0.35f), -high * 0.5f + high * (i + 1f) / n, 0.05f); float k = Mathf.Sin(Mathf.Pi * (i + 0.7f) / (n + 0.4f)); m.Seam(p, q, Vector3.Back, wide * (0.35f + k), c);
            if (m.Chance(0.6f)) m.Seam(q, q + new Vector3(m.R(0.5f, 1.4f) * (m.Chance(0.5f) ? 1f : -1f), m.R(-0.7f, 0.7f), 0f), Vector3.Back, wide * 0.4f, c.Lerp(Pull, 0.5f)); p = q;
        }
        foreach (float s in new[] { -1f, 1f }) for (int i = 0; i < 6; i++) m.Ball(new(0.3f, 0.45f, 0.18f), new(s * m.R(0.5f, 0.9f), -high * 0.45f + high * i / 6f, 0f), C("#4A4152"), Pat.Earth, sides: 6, rings: 3, rough: 0.15f);
    }
    /// <summary>Marks that point: a chevron on a wall that faces +Z, its tip toward <paramref name="way"/>.</summary>
    public static void Chevron(Mason m, Vector3 at, Vector2 way, float s, Color c)
    {
        way = way.Normalized(); var side = new Vector2(-way.Y, way.X); Vector3 V(Vector2 p) => at + new Vector3(p.X, p.Y, 0f) * s;
        foreach (float k in new[] { -1f, 1f }) m.Seam(V(way * 0.5f), V(-way * 0.25f + side * k * 0.6f), Vector3.Back, 0.09f * s, c);
    }

    // ------------------------------------------------------------------ stones, seats, the King's white well
    public static void Slab(Mason m, Vector3 size, Color c, Pat p = Pat.Earth)
    {   // a stone in the shape of its box, worn round at the edges
        var h = size * 0.5f; float shy = Mathf.Min(size.X, Mathf.Min(size.Y, size.Z)) * 0.09f; var off = new Vector3(m.R(-50f, 50f), m.R(-50f, 50f), m.R(-50f, 50f)); int n = Mathf.Max(size.X, size.Z) > 2.5f ? 6 : 4;
        Vector3 At(Vector3 q) { var o = q.Lerp(q.Normalized() * 1.12f, 0.3f) * h; return o - q.Normalized() * shy * (Dig.GetNoise3D((o.X + off.X) * 5f, (o.Y + off.Y) * 5f, (o.Z + off.Z) * 5f) + 0.6f); }
        Vector3 Out(Vector3 q) => new(q.X * q.X * q.X * q.X * q.X / h.X, q.Y * q.Y * q.Y * q.Y * q.Y / h.Y, q.Z * q.Z * q.Z * q.Z * q.Z / h.Z);
        foreach (var (o, u, v) in new[] { (Up, Vector3.Right, Vector3.Back), (-Up, Vector3.Right, Vector3.Back), (Vector3.Right, Vector3.Back, Up), (Vector3.Left, Vector3.Back, Up), (Vector3.Back, Vector3.Right, Up), (Vector3.Forward, Vector3.Right, Up) })
            for (int i = 0; i < n; i++) for (int j = 0; j < n; j++)
            {
                Vector3 Q(int a, int b) => o + u * (a * 2f / n - 1f) + v * (b * 2f / n - 1f); var q = new[] { Q(i, j), Q(i + 1, j), Q(i + 1, j + 1), Q(i, j + 1) };
                SoftToward(m, null, q[0] * h * 9f, q.Select(At).ToArray(), q.Select(Out).ToArray(), q.Select(k => c.Darkened(Mathf.Clamp(0.22f - k.Y * 0.22f, 0f, 0.5f))).ToArray(), q.Select(k => new Vector2(k.Dot(u) * Mathf.Abs(h.Dot(u)), k.Dot(v) * Mathf.Abs(h.Dot(v))) + new Vector2(off.X, off.Y)).ToArray(), p);
            }
    }
    /// <summary>A seated Listener in stone, one hand out to the right (+X). For those who come with nobody to ask.</summary>
    public static void StoneListener(Mason m)
    {
        var c = C("#9A9488"); m.Drum(0.62f, 0.55f, 0.35f, Vector3.Zero, c.Darkened(0.25f), Pat.Earth, 8); m.Ball(new(0.5f, 0.3f, 0.45f), new(0f, 0.5f, 0.05f), c, Pat.Earth, sides: 8, rings: 4, rough: 0.05f);
        m.Drum(0.34f, 0.2f, 0.62f, new(0f, 0.6f, -0.05f), c, Pat.Earth, 8); m.Ball(new(0.17f, 0.21f, 0.18f), new(0f, 1.38f, -0.02f), c, sides: 8, rings: 5);
        foreach (float s in new[] { -1f, 1f }) m.Limb(new Vector3[] { new(s * 0.09f, 1.5f, -0.05f), new(s * 0.14f, 1.62f, 0.12f), new(s * 0.17f, 1.4f, 0.3f), new(s * 0.18f, 1.15f, 0.34f) }, 0.06f, 0.025f, c.Darkened(0.08f));
        m.Limb(new Vector3[] { new(0.22f, 1.12f, 0f), new(0.55f, 1.0f, -0.12f), new(1.02f, 1.08f, -0.18f) }, 0.08f, 0.04f, c); m.Limb(new Vector3[] { new(-0.22f, 1.12f, 0f), new(-0.36f, 0.82f, -0.12f), new(-0.12f, 0.66f, -0.32f) }, 0.08f, 0.05f, c);
    }
    public static void ListenersSeat(Mason m)
    {
        m.Drum(1.05f, 0.95f, 0.28f, Vector3.Zero, RootDeep, Pat.Planks, 10); m.Drum(0.8f, 0.72f, 0.2f, Up * 0.28f, C("#7A5A48"), Pat.Thatch, 10);
        for (int i = 0; i < 9; i++) { float a = Mathf.Lerp(-1.25f, 1.25f, i / 8f); RootFall(m, Polar(a, 1.25f, 1.9f + 0.5f * Mathf.Sin(i / 8f * Mathf.Pi)), Polar(a, 1.02f, -0.1f), 0.09f, 4); }
    }
    /// <summary>The Warren Corps' roll: names cut in planks, a lamp over them. Faces +Z.</summary>
    public static void RollBoard(Mason m)
    {
        foreach (float x in new[] { -1.25f, 1.25f }) m.Limb(new Vector3[] { new(x, -0.2f, 0f), new(x * 0.98f, 2.4f, 0.04f) }, 0.11f, 0.08f, Timber, Pat.Planks);
        for (int i = 0; i < 5; i++) m.Box(new(2.7f, 0.34f, 0.08f), new(0f, 0.6f + i * 0.36f, 0f), Timber.Lightened(0.06f * (i % 2)), Pat.Boards);
        for (int i = 0; i < 5; i++) for (int k = 0; k < 4; k++) m.Box(new(m.R(0.3f, 0.5f), 0.045f, 0.02f), new(-0.95f + k * 0.63f, 0.66f + i * 0.36f, 0.05f), Cairn.Darkened(0.1f)); Bracket(m, new(0f, 2.35f, 0.06f), 0f);
    }
    /// <summary>The kerb round the well's mouth, white stone, with the dark in it.</summary>
    public static void WellMouth(Mason m, float r)
    {
        for (int i = 0; i < 12; i++) { float a = Mathf.Tau * i / 12f; m.Box(new(r * 0.56f, 0.42f, 0.5f), Polar(a, r + 0.2f, 0.2f), White.Darkened(m.R(0.02f, 0.16f)), Pat.Plain, 0.8f, 1f, new(0f, a, 0f)); }
        for (int i = 0; i < 12; i++) { float a = Mathf.Tau * i / 12f, b = Mathf.Tau * (i + 1) / 12f; m.Tri(Up * 0.05f, Polar(a, r, 0.05f), Polar(b, r, 0.05f), C("#0C0A10"), Pat.Plain); }
        for (int i = 0; i < 6; i++) { float a = Mathf.Tau * (i + 0.5f) / 6f; m.Seam(Polar(a, r * 0.95f, 0.07f), Polar(a + 0.5f, r * 0.35f, 0.07f), Up, 0.07f, Pull); }
    }
    /// <summary>The Throne Well from inside: dressed white courses, no lamp in it. The floor's middle at the origin.</summary>
    public static void Well(Mason m, List<Vector3> solid, float r, float deep)
    {
        const int n = 20; float course = 3f; int rows = Mathf.CeilToInt((deep + 5f) / course);
        for (int j = 0; j < rows; j++)
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.Tau * i / n, b = Mathf.Tau * (i + 1) / n, y = j * course, k = Mathf.Lerp(0.42f, 1f, j / (float)rows), k2 = Mathf.Lerp(0.42f, 1f, (j + 1f) / rows); var c = White.Lerp(WhiteShade, 0.25f + m.R(0f, 0.2f)); bool rib = i % 5 == 0;
                Toward(m, solid, new(0f, y, 0f), Polar(b, r, y), Polar(a, r, y), Polar(a, r, y + course), Polar(b, r, y + course), Dim2(c, k), Dim2(c, k), Dim2(c, k2), Dim2(c, k2), Pat.Ashlar);
                if (rib) m.Box(new(0.5f, course, 0.3f), Polar(a, r - 0.1f, y + course * 0.5f), Dim2(White, k2), Pat.Plain, 0.95f, 1f, new(0f, a, 0f));
                if (rib && j % 3 == 2) m.Seam(Polar(a, r - 0.27f, y + 0.3f), Polar(a, r - 0.27f, y + 2.6f), -Polar(a, 1f), 0.09f, Pull);
            }
        float top = rows * course; for (int i = 0; i < n; i++) { float a = Mathf.Tau * i / n, b = Mathf.Tau * (i + 1) / n; m.Tri(Up * top, Polar(b, r, top), Polar(a, r, top), WhiteShade.Darkened(0.4f), Pat.Plain); m.Tri(Up * 0.02f, Polar(a, r, 0.02f), Polar(b, r, 0.02f), Dim2(WhiteShade, 0.7f), Pat.Flags); }
        Rubble(m, Vector3.Zero, r * 0.6f, 14, WhiteShade);
    }
    /// <summary>The First King's empty throne. Its seat faces -Z (out over the well); foot at the origin.</summary>
    public static void Throne(Mason m)
    {
        m.Box(new(2.7f, 0.3f, 2.4f), Up * 0.15f, White, Pat.Plain); m.Box(new(1.7f, 0.75f, 1.2f), new(0f, 0.6f, -0.1f), White, Pat.Ashlar, 0.8f, 1f); m.Box(new(1.8f, 3.4f, 0.32f), new(0f, 1.9f, 0.55f), White, Pat.Ashlar, 0.85f, 1.05f);
        foreach (float s in new[] { -1f, 1f }) { m.Box(new(0.3f, 0.55f, 1.25f), new(s * 0.95f, 1.15f, -0.1f), White, Pat.Plain); m.Drum(0.2f, 0.06f, 1.1f, new(s * 0.75f, 3.55f, 0.55f), White, Pat.Plain, 6); }
        m.Drum(0.26f, 0.05f, 1.9f, new(0f, 3.6f, 0.55f), White, Pat.Plain, 6); m.Seam(new(0f, 1.2f, 0.37f), new(0f, 3.3f, 0.37f), Vector3.Forward, 0.12f, PullPale);
        Slab(m, new(3f, 0.6f, 3f), WhiteShade); 
    }
    /// <summary>The stone at the mouth where a trial begins: pale, waist high and a little more, a pull mark cut in it.</summary>
    public static void OathStone(Mason m)
    {
        m.Ball(new(0.55f, 0.2f, 0.5f), Up * 0.06f, StoneDark, Pat.Earth, sides: 8, rings: 4, rough: 0.12f); m.Drum(0.36f, 0.24f, 1.15f, Vector3.Zero, Cairn.Darkened(0.28f), Pat.Earth, 7); m.Ball(new(0.25f, 0.16f, 0.24f), Up * 1.16f, Cairn.Darkened(0.2f), Pat.Earth, sides: 7, rings: 4, rough: 0.06f);
        for (int i = 0; i < 3; i++) m.Frame(new Vector3(0f, 0.62f, 0f), Mathf.Tau * i / 3f, () => { foreach (float y in new[] { 0.3f, 0.02f }) Chevron(m, new(0f, y, 0.32f), new(0f, -1f), 0.24f, Pull); });
    }
    /// <summary>A round stone hatch in a wall that faces +Z.</summary>
    public static void Hatch(Mason m, float r)
    {
        Hoop(m, Vector3.Back * 0.3f, r, r * 1.22f, 0.5f, Old, Pat.Plain, 20, true); Disc(m, Vector3.Back * 0.1f, r, Old.Darkened(0.3f), Pat.Plain, 22);
        foreach (float k in new[] { 0.35f, 0.62f, 0.86f }) Hoop(m, Vector3.Back * 0.16f, r * k, r * k + 0.1f, 0.08f, Old.Darkened(0.12f), Pat.Plain, 20);
    }
}
