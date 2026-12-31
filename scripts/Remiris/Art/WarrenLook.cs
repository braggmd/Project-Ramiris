using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Remiris.Art;

/// <summary>[DRAFT - Claude] 12/30. The Deep Warren valley built in code (Mason: two surfaces however much is on it): peaks, snow
/// and trodden paths, the great burrow with its homes in a ring, the wall with its one round gate, the Listeners' posts,
/// Nim's lean-to, the falls and the old round door down to the Draw labyrinth. All numbers PROTOTYPE.
/// Rules kept: grounded stylized realism, warm lamps in blue snow, lamps on ropes in place of cloth flags, no chimneys.
/// Frames: x east, z south, y 0 the ground, in the level's own frame. A front faces +Z.</summary>
public static partial class WarrenLook
{
    static Color C(string hex) => new(hex);
    public static readonly Color Snow = C("#BAC4D0"), SnowShade = C("#98A8BD"), SnowEdge = C("#AEBAC9"), Rock = C("#6B6F7C"), RockDark = C("#4C505E"), Stone = C("#8B857B"), StoneDark = C("#635E58"), Timber = C("#5C4330"), Root = C("#4A3526"),
        Trod = C("#9A8C7C"), Ice = C("#A9C9DA"), IceDeep = C("#6E9DB8"), Lamp = C("#FFC46B"), Glass = C("#F2AE58"), Straw = C("#B49A5E"), Iron = C("#2A2B30"), Cairn = C("#D8CCB4"), Turf = C("#6E7050"), Old = C("#D3D7DE");
    static readonly Color[] Doors = { C("#7A3F2C"), C("#3F6460"), C("#8A6A34"), C("#51603C"), C("#59496A") };
    static readonly Vector3 Up = Vector3.Up;
    static Vector3 Polar(float a, float r, float y = 0f) => new(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r);

    // ------------------------------------------------------------------ round things: a face that looks along +Z
    static Vector3 Rim(Vector3 c, float r, float a) => c + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f);
    static void Disc(Mason m, Vector3 c, float r, Color col, Pat p, int n = 18)
    {
        for (int i = 0; i < n; i++) m.Tri(c, Rim(c, r, Mathf.Tau * i / n), Rim(c, r, Mathf.Tau * (i + 1) / n), col, p);
    }
    static void Pane(Mason m, Vector3 c, float r, Color col, int n = 12)
    {
        for (int i = 0; i < n; i++) { var b = Rim(c, r, Mathf.Tau * (i + 1) / n); m.Shine(c, Rim(c, r, Mathf.Tau * i / n), b, b, col, true); }
    }
    /// <summary>A stone or timber ring: its front at c.Z, going back by depth.</summary>
    static void Hoop(Mason m, Vector3 c, float r0, float r1, float depth, Color col, Pat p, int n = 18, bool stones = false)
    {
        var back = Vector3.Forward * depth;
        for (int i = 0; i < n; i++)
        {
            float a = Mathf.Tau * i / n, b = Mathf.Tau * (i + 1) / n, o = stones ? r1 + m.R(-0.04f, 0.09f) * r1 * 0.5f : r1; var k = stones ? col.Darkened(m.R(0f, 0.2f)) : col;
            m.Quad(Rim(c, r0, a), Rim(c, o, a), Rim(c, o, b), Rim(c, r0, b), k, p);
            m.Quad(Rim(c, o, a), Rim(c, o, a) + back, Rim(c, o, b) + back, Rim(c, o, b), k, p, 0.85f, 0.85f);
            m.Quad(Rim(c, r0, a) + back, Rim(c, r0, a), Rim(c, r0, b), Rim(c, r0, b) + back, k, p, 0.6f, 0.6f);
        }
    }
    /// <summary>A block with a round head: legs up to y, then half a circle. Front at z1.</summary>
    static void Arch(Mason m, float r, float legs, float z0, float z1, Color col, Pat p, Color top, List<Vector3> solid = null)
    {
        var pts = new List<Vector2> { new(r, 0f) }; const int n = 12;
        for (int i = 0; i <= n; i++) { float a = Mathf.Pi * i / n; pts.Add(new(Mathf.Cos(a) * r, legs + Mathf.Sin(a) * r)); }
        pts.Add(new(-r, 0f));
        Vector3 V(Vector2 q, float z) => new(q.X, q.Y, z);
        for (int i = 0; i + 1 < pts.Count; i++)
        {
            m.Tri(new(0f, 0f, z1), V(pts[i], z1), V(pts[i + 1], z1), col, p, 0.82f, 1f);
            bool roof = pts[i].Y > legs * 0.6f && pts[i + 1].Y > legs * 0.6f; float lift = roof ? 0.16f : 0f; var o0 = pts[i] + new Vector2(0f, lift); var o1 = pts[i + 1] + new Vector2(0f, lift);
            m.Quad(V(o0, z1 + lift), V(o0, z0), V(o1, z0), V(o1, z1 + lift), roof ? top : col, roof ? Pat.Plain : p);
            if (roof) m.Quad(V(pts[i], z1 + lift), V(o0, z1 + lift), V(o1, z1 + lift), V(pts[i + 1], z1 + lift), top.Darkened(0.12f), Pat.Plain);
            if (solid != null) { foreach (var v in new[] { V(pts[i], z1), V(pts[i], z0), V(pts[i + 1], z0), V(pts[i], z1), V(pts[i + 1], z0), V(pts[i + 1], z1), new Vector3(0f, 0f, z1), V(pts[i], z1), V(pts[i + 1], z1) }) solid.Add(m.At * v); }
        }
    }

    /// <summary>A mound of earth under snow: bare stone and turf at its foot, white above.</summary>
    static void Mound(Mason m, float r, float h, int sides, int rings, float rough, float foot, List<Vector3> solid)
    {
        var p = new Vector3[rings + 1, sides];
        for (int j = 0; j <= rings; j++)
            for (int i = 0; i < sides; i++)
            {
                float skirt = foot > 0f ? Mathf.Asin(foot * 0.8f) : 0f, t = foot <= 0f ? Mathf.Pi * 0.5f * j / rings : j == 0 ? 0f : Mathf.Lerp(skirt, Mathf.Pi * 0.5f, (j - 1f) / (rings - 1f)), k = 1f + (j == rings ? 0f : m.R(-rough, rough) * (j < 2 ? 0.5f : 1f));
                p[j, i] = Polar(Mathf.Tau * (i + j % 2 * 0.5f) / sides, r * Mathf.Pow(Mathf.Max(0f, Mathf.Cos(t)), 0.72f) * k, h * Mathf.Sin(t) * (j == 0 ? 0f : 1f));
            }
        for (int j = 0; j < rings; j++)
            for (int i = 0; i < sides; i++)
            {
                int q = (i + 1) % sides; Vector3 a = p[j, i], b = p[j, q], c = p[j + 1, q], d = p[j + 1, i];
                if (j % 2 == 0) { Face(a, b, d, j); Face(b, c, d, j); } else { Face(a, b, c, j); Face(a, c, d, j); }
            }
        void Face(Vector3 a, Vector3 b, Vector3 c, int j)
        {
            if (a.DistanceTo(c) < 0.01f || b.DistanceTo(c) < 0.01f) return;
            bool low = foot > 0f && j == 0; var col = low ? (m.Chance(0.5f) ? StoneDark : Turf) : Snow.Lerp(SnowShade, m.R(0f, 0.55f));
            m.Tri(a, b, c, col, low ? Pat.Earth : Pat.Plain, low ? 0.8f : 1f, 1f);
            if (solid != null) { solid.Add(m.At * a); solid.Add(m.At * b); solid.Add(m.At * c); }
        }
    }
    static void Drift(Mason m, Vector3 at, float r, float h) => m.Frame(at, m.R(0f, 6f), () => Mound(m, r, h, 9, 3, 0.12f, -1f, null));
    static void Lantern(Mason m, Vector3 at, float s = 1f)
    {
        m.Box(new Vector3(0.3f, 0.06f, 0.3f) * s, at + Up * 0.21f * s, Iron, Pat.Metal); m.Box(new Vector3(0.24f, 0.05f, 0.24f) * s, at + Up * -0.2f * s, Iron, Pat.Metal);
        m.Lamp(new Vector3(0.17f, 0.34f, 0.17f) * s, at, Lamp);
        foreach (float x in new[] { -1f, 1f }) foreach (float z in new[] { -1f, 1f }) m.Box(new Vector3(0.025f, 0.38f, 0.025f) * s, at + new Vector3(x, 0f, z) * 0.1f * s, Iron, Pat.Metal);
    }
    /// <summary>A bent post with a lamp hung from its crook.</summary>
    static void LampPost(Mason m, Vector3 foot, float yaw, float h = 2.9f) => m.Frame(foot, yaw, () =>
    {
        m.Limb(new Vector3[] { new(0f, -0.2f, 0f), new(0.05f, h * 0.6f, 0f), new(0.02f, h, 0.05f), new(0.05f, h + 0.25f, 0.4f), new(0f, h + 0.1f, 0.75f) }, 0.12f, 0.05f, Timber, Pat.Planks);
        m.Limb(new Vector3[] { new(0f, h + 0.1f, 0.72f), new(0f, h - 0.15f, 0.72f) }, 0.012f, 0.012f, Iron, Pat.Plain, 3);
        Lantern(m, new(0f, h - 0.4f, 0.72f)); m.Ball(new(0.34f, 0.14f, 0.34f), new(0f, 0.02f, 0f), Snow, sides: 7, rings: 3);
    });
    public static void LampAt(Mason m, Vector3 foot, float yaw) => LampPost(m, foot, yaw);
    /// <summary>A round door of planks in a ring of stones, its sill a little under the snow.</summary>
    static void RoundDoor(Mason m, float r, float y, float z, Color wood, Color ring, bool lamp = true)
    {
        var c = new Vector3(0f, y, z);
        Hoop(m, c + Vector3.Back * 0.22f, r, r * 1.27f, 0.4f, ring, Pat.Plain, 16, true);
        Disc(m, c + Vector3.Back * 0.06f, r, wood, Pat.Planks);
        Hoop(m, c + Vector3.Back * 0.1f, r * 0.55f, r * 0.63f, 0.05f, Iron, Pat.Metal, 16);
        foreach (float k in new[] { -0.3f, 0.3f }) m.Box(new(r * 1.86f, r * 0.09f, 0.05f), c + new Vector3(0f, r * k, 0.09f), Iron, Pat.Metal);
        m.Ball(Vector3.One * r * 0.08f, c + new Vector3(r * 0.42f, 0f, 0.16f), C("#B08A48"), Pat.Metal, sides: 6, rings: 3);
        if (lamp) Lantern(m, c + new Vector3(-r * 1.5f, r * 0.55f, 0.35f), Mathf.Clamp(r, 0.8f, 1.8f));
    }
    static void RoundWindow(Mason m, Vector3 c, float r)
    {
        Hoop(m, c + Vector3.Back * 0.14f, r, r * 1.32f, 0.5f, Stone, Pat.Plain, 12, true); Pane(m, c + Vector3.Back * 0.02f, r, Glass);
        m.Box(new(r * 2f, 0.05f, 0.05f), c + Vector3.Back * 0.06f, Timber); m.Box(new(0.05f, r * 2f, 0.05f), c + Vector3.Back * 0.06f, Timber);
    }

    // ------------------------------------------------------------------ homes
    /// <summary>One family's burrow: middle of the mound on the ground, door toward +Z at about r - 0.3.</summary>
    public static void Home(Mason m, int no, float r, float h, List<Vector3> solid)
    {
        Mound(m, r, h, 14, 5, 0.05f, 0.2f, solid);
        float z = r + 0.45f; var wall = no % 3 == 0 ? Stone : no % 3 == 1 ? C("#7E7466") : C("#94897A");
        Arch(m, 2.35f, 0.75f, 0.5f, z, wall, Pat.Setts, Snow, solid);
        RoundDoor(m, 1.02f, 1.0f, z, Doors[no % Doors.Length], C("#A59C8C"));
        m.Box(new(2.3f, 0.12f, 0.9f), new(0f, 0.06f, z + 0.6f), StoneDark, Pat.Flags);
        foreach (float k in new[] { -1f, 1f })
        {   // a window each side, looking out of its own little hood
            if (k > 0 && no % 4 == 2) continue;
            m.Frame(Polar(k * 0.86f, r - 0.5f), k * 0.86f, () => { Arch(m, 0.86f, 0.75f, -1.2f, 0.9f, wall, Pat.Setts, Snow); RoundWindow(m, new(0f, 0.98f, 0.92f), 0.42f); });
        }
        // roots grow down either side of the door
        foreach (float k in new[] { -1f, 1f }) m.Limb(new Vector3[] { new(k * 0.7f, h + 0.05f, 0.6f), new(k * 1.7f, 3.25f, z * 0.62f), new(k * 2.6f, 2.0f, z - 0.05f), new(k * 2.95f, 0.7f, z + 0.35f), new(k * 3.5f, -0.1f, z + 0.75f) }, 0.1f, 0.2f, Root, Pat.Planks);
        switch (no % 4)
        {
            case 0:   // split wood under a lean-to of boards
                m.Frame(new Vector3(3.6f, 0f, z - 1.1f), 0.5f, () => { for (int j = 0; j < 4; j++) for (int i = 0; i < 6 - j % 2; i++) Log(m, new(-0.9f + i * 0.33f + j % 2 * 0.16f, 0.16f + j * 0.28f, 0f), 0.15f, 1.1f); m.Box(new(2.3f, 0.06f, 1.5f), new(0f, 1.62f, 0.05f), Timber, Pat.Boards, rot: new(0.2f, 0f, 0f)); m.Box(new(2.3f, 0.14f, 1.45f), new(0f, 1.72f, 0.03f), Snow, rot: new(0.2f, 0f, 0f)); foreach (float x in new[] { -1.1f, 1.1f }) m.Box(new(0.09f, 1.6f, 0.09f), new(x, 0.8f, 0.6f), Timber); });
                break;
            case 1: m.Frame(new Vector3(-3.7f, 0f, z + 0.4f), -0.6f, () => Sledge(m)); break;
            case 2: m.Frame(new Vector3(3.5f, 0f, z + 0.3f), 0.35f, () => Rack(m)); break;
            default: foreach (var (x, dz, s) in new[] { (-3.3f, 0.2f, 1f), (-3.9f, -0.5f, 0.8f), (3.5f, 0.1f, 0.9f) }) Jar(m, new(x, 0f, z + dz), s); break;
        }
    }
    static void Log(Mason m, Vector3 at, float r, float len) => m.Frame(new Transform3D(Basis.FromEuler(new(Mathf.Pi * 0.5f, 0f, 0f)), at + Vector3.Forward * len * 0.5f), () => m.Drum(r, r, len, Vector3.Zero, Timber.Lightened(m.R(0f, 0.25f)), Pat.Planks, 6));
    static void Sledge(Mason m)
    {
        foreach (float x in new[] { -0.45f, 0.45f }) m.Limb(new Vector3[] { new(x, 0.08f, -1.1f), new(x, 0.06f, 0.7f), new(x, 0.2f, 1.1f), new(x, 0.55f, 1.25f) }, 0.05f, 0.04f, Timber, Pat.Planks);
        for (int i = 0; i < 6; i++) m.Box(new(1.05f, 0.05f, 0.2f), new(0f, 0.34f, -0.95f + i * 0.33f), Timber.Lightened(0.12f), Pat.Boards);
        m.Box(new(0.8f, 0.45f, 0.7f), new(0f, 0.6f, -0.5f), C("#8C7A5C"), Pat.Thatch); m.Box(new(0.7f, 0.35f, 0.5f), new(0f, 0.55f, 0.25f), C("#6A5240"), Pat.Boards);
    }
    static void Rack(Mason m)
    {   // roots and herbs drying under a rail
        foreach (float x in new[] { -1.1f, 1.1f }) { m.Box(new(0.1f, 2f, 0.1f), new(x, 1f, 0f), Timber); m.Box(new(0.08f, 1.2f, 0.08f), new(x, 0.5f, 0.35f), Timber, rot: new(-0.6f, 0f, 0f)); }
        foreach (float y in new[] { 1.9f, 1.3f }) { m.Box(new(2.5f, 0.07f, 0.07f), new(0f, y, 0f), Timber); for (int i = 0; i < 7; i++) m.Drum(0.02f, 0.09f, 0.42f, new(-0.9f + i * 0.3f, y - 0.46f, 0f), i % 3 == 0 ? C("#A8552E") : i % 3 == 1 ? C("#7C7A44") : C("#C2A871"), Pat.Plain, 5); }
    }
    static void Jar(Mason m, Vector3 at, float s) { m.Drum(0.24f * s, 0.38f * s, 0.45f * s, at, C("#8A5A40"), Pat.Plain, 8, 0.75f, 1f, false); m.Drum(0.38f * s, 0.2f * s, 0.32f * s, at + Up * 0.45f * s, C("#8A5A40"), Pat.Plain, 8); m.Drum(0.26f * s, 0.24f * s, 0.07f * s, at + Up * 0.77f * s, Timber, Pat.Planks, 8); }

    // ------------------------------------------------------------------ the great burrow
    public const float GreatR = 16.5f, GreatH = 12.5f;
    public static void Great(Mason m, List<Vector3> solid)
    {
        Mound(m, GreatR, GreatH, 26, 8, 0.03f, 0.1f, solid);
        float z = GreatR + 0.9f;
        Arch(m, 5.4f, 1.9f, 6f, z, Stone, Pat.Setts, Snow, solid);
        RoundDoor(m, 2.75f, 2.6f, z, C("#7A3F2C"), C("#B5AB98"));
        Lantern(m, new(3.95f, 4.1f, z + 0.35f), 1.8f);
        // a ring of small stones round the ring of big ones, and three steps
        Hoop(m, new(0f, 2.6f, z + 0.06f), 3.6f, 3.85f, 0.1f, Timber, Pat.Planks, 22);
        for (int i = 0; i < 3; i++) m.Box(new(7.6f - i * 1.1f, 0.16f, 2.6f - i * 0.75f), new(0f, 0.08f + i * 0.16f, z + 1.1f - i * 0.3f), StoneDark.Lightened(0.05f * i), Pat.Flags);
        // eight great roots run over the mound and meet at the crown
        for (int i = 0; i < 9; i++)
        {
            float a = Mathf.Tau * (i + 0.5f) / 9f; var pts = new List<Vector3>();
            for (int j = 0; j <= 8; j++) { float t = Mathf.Pi * 0.5f * (1f - j / 8f); pts.Add(Polar(a + Mathf.Sin(j * 0.9f + i) * 0.06f, GreatR * Mathf.Pow(Mathf.Max(0f, Mathf.Cos(t)), 0.72f) + 0.12f + (j == 8 ? 1.6f : 0f), GreatH * Mathf.Sin(t) + (j == 8 ? -0.3f : 0.15f))); }
            m.Limb(pts, 0.3f, 0.75f, Root, Pat.Planks, 6);
        }
        // the listening crown: tall bent staves like laid-back ears, a ring of lamps under them
        for (int i = 0; i < 6; i++)
        {
            float a = Mathf.Tau * i / 6f; var y0 = GreatH - 0.4f;
            m.Limb(new[] { Polar(a, 1.9f, y0), Polar(a, 2.2f, y0 + 1.8f), Polar(a, 1.9f, y0 + 3.6f), Polar(a, 1.1f, y0 + 5f), Polar(a, 0.1f, y0 + 5.8f) }, 0.26f, 0.07f, Root.Lightened(0.08f), Pat.Planks);
            Lantern(m, Polar(a + 0.52f, 1.7f, y0 + 1.7f), 1.2f);
        }
        m.Drum(2.4f, 2.2f, 0.4f, Up * (GreatH - 0.35f), Stone, Pat.Setts, 12); m.Limb(new Vector3[] { new(-2f, GreatH + 1.9f, 0f), new(0f, GreatH + 1.75f, 0f), new(2f, GreatH + 1.9f, 0f) }, 0.03f, 0.03f, Timber);
        // windows: a low row and a high one
        for (int i = 0; i < 13; i++)
        {
            float a = Mathf.Tau * (i + 1.35f) / 15f + 0.12f; bool high = i % 2 == 1; float r = high ? 0.6f : 0.75f, y = high ? 6.4f : 2.5f, off = GreatR * Mathf.Pow(Mathf.Max(0f, 1f - y * y / (GreatH * GreatH)), 0.36f);
            m.Frame(Polar(a, off - 0.35f), a, () => { m.Frame(new Vector3(0f, y - 1.1f, 0f), 0f, () => Arch(m, r * 1.75f, 1.1f, -2.4f, 0.75f, Stone, Pat.Setts, Snow)); RoundWindow(m, new(0f, y, 0.78f), r); });
        }
        // four more doors, for whoever lives on that side
        foreach (float d in new[] { 78f, 142f, 218f, 282f }) m.Frame(Polar(Mathf.DegToRad(d), GreatR - 5.2f), Mathf.DegToRad(d), () => { Arch(m, 2.2f, 0.8f, 0f, 5.4f, Stone, Pat.Setts, Snow, solid); RoundDoor(m, 1.05f, 1f, 5.4f, Doors[(int)d % 5], C("#A59C8C")); });
        for (int i = 0; i < 9; i++) { float a = Mathf.Tau * (i + 0.3f) / 9f; if (Mathf.Cos(a) < 0.8f) Drift(m, Polar(a, GreatR + 0.3f), m.R(1.6f, 2.8f), m.R(0.5f, 0.9f)); }
    }

    /// <summary>The yard round the great burrow: lamp ropes to a ring of poles, the kettle fire's bench ring, the anchor stone.</summary>
    public static void Yard(Mason m, Vector3 anchor)
    {
        var tops = new List<Vector3>();
        for (int i = 0; i < 10; i++)
        {
            float a = Mathf.Tau * (i + 0.5f) / 10f; var foot = Polar(a, 32.5f);
            m.Limb(new[] { foot + Up * -0.2f, foot * 1.004f + Up * 2.8f, foot * 0.995f + Up * 5.2f }, 0.17f, 0.1f, Timber, Pat.Planks); m.Ball(new(0.5f, 0.2f, 0.5f), foot, Snow, sides: 7, rings: 3);
            tops.Add(foot * 0.995f + Up * 5.1f);
        }
        for (int i = 0; i < 10; i++) { m.LampString(tops[i], tops[(i + 1) % 10], 1.3f, 5, Timber, Lamp); m.LampString(tops[i], Polar(Mathf.Tau * (i + 0.5f) / 10f, 9.5f, GreatH - 2.2f), 1.1f, 4, Timber, Lamp); }
        // the anchor stone the Warren sings to through a storm: old white stone, cracked, bound with a rope
        m.Frame(anchor, 0.4f, () =>
        {
            m.Drum(1.9f, 1.7f, 0.35f, Vector3.Zero, StoneDark, Pat.Flags, 10);
            m.Frame(new Transform3D(Basis.FromEuler(new(0.05f, 0f, -0.07f)), Up * 0.3f), () =>
            {
                m.Drum(0.85f, 0.95f, 1.7f, Vector3.Zero, Old, Pat.Plain, 7, 0.7f, 1f, false); m.Drum(0.95f, 0.45f, 1.5f, Up * 1.7f, Old, Pat.Plain, 7, 1f, 1.05f);
                m.Limb(new Vector3[] { new(0.2f, 0.1f, 0.9f), new(-0.05f, 0.9f, 0.96f), new(0.22f, 1.5f, 0.96f), new(0.02f, 2.3f, 0.8f) }, 0.05f, 0.03f, RockDark, Pat.Plain, 4);
                foreach (float y in new[] { 1.05f, 1.2f, 1.35f }) m.Drum(1f, 1f, 0.09f, Up * y, C("#8A6E46"), Pat.Plain, 9, cap: false);
            });
            for (int i = 0; i < 6; i++) Lantern(m, Polar(Mathf.Tau * i / 6f, 1.75f, 0.55f), 0.7f);
        });
        // benches of split logs with a stone hearth between them: a low bowl of glowing crystal
        foreach (var (a, r) in new[] { (0.75f, 24.5f), (-0.75f, 24.5f), (-2.3f, 25f) }) m.Frame(Polar(a, r + 5.5f), a, () =>
        {
            m.Drum(0.75f, 0.9f, 0.5f, Vector3.Zero, Stone, Pat.Setts, 9); for (int i = 0; i < 5; i++) m.Lamp(new(0.12f, 0.4f, 0.12f), Polar(i * 1.3f, 0.3f, 0.6f), Lamp, new(m.R(-0.5f, 0.5f), i, m.R(-0.5f, 0.5f)));
            foreach (float b in new[] { 0.6f, 2.7f, 4.8f }) m.Frame(Polar(b, 1.9f), b, () => { m.Box(new(1.7f, 0.14f, 0.42f), Up * 0.44f, Timber.Lightened(0.15f), Pat.Boards); foreach (float x in new[] { -0.6f, 0.6f }) m.Drum(0.17f, 0.17f, 0.38f, new(x, 0f, 0f), Timber, Pat.Planks, 6); });
        });
    }
    /// <summary>The warm wall: a low curved wall with the heat of the runs behind it, a bench along its foot.</summary>
    public static void WarmWall(Mason m, float from, float to, float r)
    {
        int n = Mathf.CeilToInt(Mathf.Abs(to - from) * r / 2.2f);
        for (int i = 0; i < n; i++)
        {
            float a = Mathf.Lerp(from, to, (i + 0.5f) / n), w = Mathf.Abs(to - from) * r / n + 0.12f;
            m.Frame(Polar(a, r), a + Mathf.Pi, () =>
            {
                m.Box(new(w, 2.1f, 0.8f), Up * 1.05f, Stone.Darkened(m.R(0f, 0.12f)), Pat.Setts, 0.75f); m.Box(new(w, 0.2f, 1f), Up * 2.16f, Snow);
                m.Box(new(w, 0.12f, 0.55f), new(0f, 0.48f, 0.66f), Timber.Lightened(0.12f), Pat.Boards); m.Box(new(0.3f, 0.44f, 0.4f), new(0f, 0.22f, 0.62f), StoneDark);
                m.Shine(new(-0.55f, 1.12f, 0.41f), new(0.55f, 1.12f, 0.41f), new(0.55f, 1.24f, 0.41f), new(-0.55f, 1.24f, 0.41f), C("#E88A3C"), false);
            });
        }
    }

    // ------------------------------------------------------------------ the wall and its gate
    public const float HoleR = 4.6f, HoleY = 3.6f, WallH = 9f, Thick = 3f;
    public static void Wall(Mason m, float x0, float x1)
    {
        for (float x = x0; x < x1 - 0.1f;)
        {
            float w = Mathf.Min(m.R(5f, 8f), x1 - x), mid = x + w * 0.5f, h = WallH + m.R(-0.35f, 0.5f), d = Thick + m.R(0f, 0.5f);
            m.Box(new(w + 0.02f, h, d), new(mid, h * 0.5f, 0f), Stone.Darkened(m.R(0.05f, 0.2f)), Pat.Setts, 0.6f, 1f);
            m.Box(new(w + 0.1f, 0.35f, d + 0.35f), new(mid, h + 0.14f, 0f), Snow); m.Box(new(w, 1.1f, d + 1f), new(mid, 0.4f, 0f), StoneDark, Pat.Setts, 0.7f);
            if (m.Chance(0.55f)) foreach (float s in new[] { -1f, 1f }) { m.Box(new(1.3f, 5.2f, 1.1f), new(x, 2.6f, s * (d * 0.5f + 0.3f)), StoneDark.Lightened(0.06f), Pat.Setts, 0.7f); m.Box(new(1.4f, 0.22f, 1.2f), new(x, 5.3f, s * (d * 0.5f + 0.3f)), Snow); }
            if (m.Chance(0.6f)) Drift(m, new(mid, 0f, 2.6f), m.R(1.8f, 3.4f), m.R(0.6f, 1.5f)); if (m.Chance(0.6f)) Drift(m, new(mid, 0f, -2.6f), m.R(1.8f, 3.4f), m.R(0.6f, 1.3f));
            x += w;
        }
    }
    /// <summary>The gatehouse: one round hole through a tall block of wall, stones round it, a lamp each side, listening horns above.</summary>
    public static void GateHouse(Mason m)
    {
        const float hw = 9f, top = 11.5f, hz = 2.1f; var c = new Vector3(0f, HoleY, 0f); const int n = 28;
        Vector3 Edge(float a)
        {   // where the ray at this angle meets the block's outline
            float cx = Mathf.Cos(a), sy = Mathf.Sin(a), t = Mathf.Min(Mathf.Abs(cx) < 1e-3f ? 1e9f : hw / Mathf.Abs(cx), sy > 1e-3f ? (top - HoleY) / sy : sy < -1e-3f ? HoleY / -sy : 1e9f);
            return c + new Vector3(cx, sy, 0f) * Mathf.Max(t, HoleR);
        }
        foreach (float s in new[] { 0f, Mathf.Pi }) m.Frame(Vector3.Zero, s, () =>
        {
            var z = Vector3.Back * hz;
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.Tau * i / n, b = Mathf.Tau * (i + 1) / n; Vector3 p = Rim(c, HoleR, a), q = Rim(c, HoleR, b);
                if (p.Y < 0f && q.Y < 0f) continue;
                m.Quad(p + z, Edge(a) + z, Edge(b) + z, q + z, Stone.Darkened(0.08f), Pat.Setts); m.Quad(p, p + z, q + z, q, StoneDark, Pat.Setts, 0.7f, 0.7f);
            }
            Hoop(m, c + z + Vector3.Back * 0.35f, HoleR, HoleR + 0.95f, 0.5f, C("#A9A091"), Pat.Plain, 24, true);
            foreach (float k in new[] { -1f, 1f }) { m.Box(new(1.5f, 8f, 1.2f), new(k * 7.4f, 4f, hz + 0.4f), StoneDark.Lightened(0.05f), Pat.Setts, 0.7f); m.Box(new(1.7f, 0.25f, 1.4f), new(k * 7.4f, 8.1f, hz + 0.4f), Snow); Lantern(m, new(k * 6f, 3.4f, hz + 0.75f), 2.4f); m.Box(new(0.12f, 0.12f, 0.9f), new(k * 6f, 4f, hz + 0.4f), Iron, Pat.Metal); }
        });
        foreach (float s in new[] { -1f, 1f }) m.Box(new(0.05f, top, hz * 2f), new(s * hw, top * 0.5f, 0f), Stone, Pat.Setts);
        m.Box(new(hw * 2f + 0.5f, 0.45f, hz * 2f + 0.6f), Up * (top + 0.1f), Snow);
        // the gate walk's roof of straw, and two horns that catch what comes up the valley
        foreach (float x in new[] { -6f, -2f, 2f, 6f }) foreach (float z in new[] { -1.4f, 1.4f }) m.Box(new(0.25f, 2.6f, 0.25f), new(x, top + 1.3f, z), Timber);
        foreach (float s in new[] { 0f, Mathf.Pi }) m.Frame(Up * (top + 2.6f), s, () => m.Slope(new(-7.6f, -0.9f, 3.3f), new(7.6f, -0.9f, 3.3f), new(6.4f, 3.4f, 0f), new(-6.4f, 3.4f, 0f), Straw, Pat.Thatch, 5, 0.16f));
        foreach (float s in new[] { -1f, 1f }) m.Tri(new(s * 7.6f, top + 1.7f, s * 3.3f), new(s * 7.6f, top + 1.7f, -s * 3.3f), new(s * 6.4f, top + 6f, 0f), Straw.Darkened(0.2f), Pat.Thatch);
        foreach (float s in new[] { 0f, Mathf.Pi }) m.Frame(Up * (top + 2.6f), s, () => m.Slope(new(-7f, 1.3f, 1.78f), new(7f, 1.3f, 1.78f), new(6.5f, 3.5f, 0.1f), new(-6.5f, 3.5f, 0.1f), Snow, Pat.Plain, 1, 0.3f));
        foreach (float x in new[] { -4f, 4f }) Horn(m, new(x, top + 0.9f, 1.5f), x * 0.04f, 1.2f);
    }
    static void Horn(Mason m, Vector3 at, float yaw, float s) => m.Frame(new Transform3D(new Basis(Up, yaw) * Basis.FromEuler(new(Mathf.Pi * 0.5f - 0.12f, 0f, 0f)), at), () =>
    { m.Drum(0.08f * s, 0.2f * s, 0.8f * s, Vector3.Zero, C("#7A5A3A"), Pat.Planks, 9, cap: false); m.Drum(0.2f * s, 0.55f * s, 0.7f * s, Up * 0.8f * s, C("#8A6844"), Pat.Planks, 9, cap: false); Hollow(m, Up * 1.42f * s, 0.5f * s); });
    static void Hollow(Mason m, Vector3 at, float r) => m.Drum(r, 0.3f * r, 0.01f, at, C("#4A3726"), Pat.Plain, 9);
    /// <summary>The round door itself, standing on its rim: planks both sides, a rim of iron. Middle at the origin.</summary>
    public static void Wheel(Mason m)
    {
        const float r = 5.1f, t = 0.45f;
        foreach (float s in new[] { 0f, Mathf.Pi }) m.Frame(Vector3.Zero, s, () =>
        {
            Disc(m, Vector3.Back * t, r, C("#6B4A32"), Pat.Planks, 24); Hoop(m, Vector3.Back * (t + 0.12f), r - 0.45f, r, t + 0.12f, C("#4E3726"), Pat.Planks, 24); Hoop(m, Vector3.Back * (t + 0.1f), 1.3f, 1.65f, 0.1f, Iron, Pat.Metal, 18);
            for (int i = 0; i < 6; i++) m.Box(new(3.1f, 0.34f, 0.14f), Rim(Vector3.Back * (t + 0.05f), 3.1f, Mathf.Tau * i / 6f), C("#4E3726"), Pat.Boards, rot: new(0f, 0f, Mathf.Tau * i / 6f));
            // two long ears cut into the middle of it: the Warren's own mark
            foreach (float k in new[] { -1f, 1f }) m.Box(new(0.26f, 1.5f, 0.08f), new(k * 0.32f, 0.12f, t + 0.06f), C("#C9B48A"), rot: new(0f, 0f, -k * 0.22f));
        });
    }

    // ------------------------------------------------------------------ the outer runs
    /// <summary>A Listener's post: four legs, a platform at 3.5 m, straw round the rail, a horn. Its foot at the origin.</summary>
    public static void Post(Mason m)
    {
        foreach (float x in new[] { -1f, 1f }) foreach (float z in new[] { -1f, 1f }) m.Limb(new Vector3[] { new(x * 1.15f, -0.2f, z * 1.15f), new(x * 0.85f, 3.4f, z * 0.85f) }, 0.13f, 0.1f, Timber, Pat.Planks);
        foreach (float y in new[] { 1.3f, 2.4f }) for (int s = 0; s < 4; s++) m.Frame(Vector3.Zero, s * Mathf.Pi * 0.5f, () => m.Box(new(2.2f - y * 0.12f, 0.1f, 0.08f), new(0f, y, 1.12f - y * 0.09f), Timber, Pat.Boards, rot: new(0f, 0f, y > 2f ? 0.16f : -0.16f)));
        m.Box(new(2.6f, 0.16f, 2.6f), Up * 3.42f, Timber.Lightened(0.12f), Pat.Boards);
        for (int s = 0; s < 4; s++) m.Frame(Vector3.Zero, s * Mathf.Pi * 0.5f, () => { m.Box(new(2.6f, 0.08f, 0.08f), new(0f, 4.45f, 1.26f), Timber); m.Box(new(0.1f, 1f, 0.1f), new(1.26f, 3.98f, 1.26f), Timber); if (s != 2) m.Box(new(2.4f, 0.72f, 0.16f), new(0f, 3.88f, 1.3f), Straw, Pat.Thatch, 0.8f); });
        m.Frame(new Vector3(0f, 0f, -1.35f), 0f, () => { foreach (float x in new[] { -0.28f, 0.28f }) m.Box(new(0.07f, 3.8f, 0.07f), new(x, 1.8f, -0.12f), Timber, rot: new(0.07f, 0f, 0f)); for (int i = 0; i < 9; i++) m.Box(new(0.5f, 0.05f, 0.05f), new(0f, 0.35f + i * 0.38f, -0.24f + i * 0.026f), Timber.Lightened(0.15f)); });
        Horn(m, new(0.9f, 4.5f, 1.1f), 0.2f, 0.9f); Drift(m, new(0.3f, 0f, 0.2f), 2.1f, 0.45f);
    }
    public static void Kerb(Mason m, float x, float z0, float z1)
    {
        for (float z = z0; z < z1; z += 2.6f) { if (m.Chance(0.12f)) continue; float h = m.R(0.6f, 1.15f), w = m.R(0.8f, 1.2f); m.Box(new(w, h, 2.5f), new(x + m.R(-0.15f, 0.15f), h * 0.5f, z + 1.3f), StoneDark.Lightened(m.R(0f, 0.12f)), Pat.Setts, 0.7f, rot: new(0f, m.R(-0.08f, 0.08f), 0f)); m.Box(new(w + 0.1f, 0.16f, 2.5f), new(x, h + 0.05f, z + 1.3f), Snow); }
    }

    // ------------------------------------------------------------------ the ends of the valley
    /// <summary>The frozen falls the player climbs in by: a curtain of ice between shoulders of rock, a dark crack at its foot. Its face at the origin.</summary>
    public static void Falls(Mason m)
    {
        for (int i = 0; i < 46; i++)
        {
            float x = m.R(-15f, 15f), h = m.R(18f, 40f), r = m.R(0.7f, 2.1f), z = m.R(-1.2f, 0.4f); if (Mathf.Abs(x) < 2.4f) h = m.R(30f, 36f);
            var col = Ice.Lerp(m.Chance(0.4f) ? IceDeep : Snow, m.R(0.1f, 0.6f));
            if (Mathf.Abs(x) < 2.2f) m.Drum(0.05f, r, h, new(x, 40f - h, z), col, Pat.Glass, 6, 0.9f, 1.05f); else m.Drum(r * 0.75f, r, 40f, new(x, 0f, z), col, Pat.Glass, 6, 0.85f, 1.1f);
        }
        m.Box(new(34f, 2.4f, 7f), new(0f, 40.4f, -1f), Snow); m.Quad(new(-2.1f, 0f, 0.1f), new(2.1f, 0f, 0.1f), new(1.3f, 6.5f, 0f), new(-1.5f, 6f, 0f), C("#14161E"), Pat.Plain);
        foreach (float s in new[] { -1f, 1f }) for (int i = 0; i < 6; i++) m.Ball(new(m.R(3.5f, 6f), m.R(5f, 10f), m.R(3f, 5f)), new(s * (17f + m.R(-1f, 4f)), 3f + i * 6.4f, -2f + m.R(-1f, 1f)), i % 2 == 0 ? Rock : RockDark, Pat.Earth, sides: 7, rings: 4, rough: 0.18f);
        for (int i = 0; i < 9; i++) Drift(m, new(m.R(-15f, 15f) is var q && Mathf.Abs(q) < 3f ? q + 6f : q, 0f, m.R(0.5f, 2.5f)), m.R(1.5f, 3f), m.R(0.5f, 1.4f));
    }
    /// <summary>Nim's lean-to: hides and boards against two forked poles, a bedroll, one lamp.</summary>
    public static void LeanTo(Mason m)
    {
        foreach (float x in new[] { -2f, 2f }) m.Limb(new Vector3[] { new(x, -0.2f, 1.2f), new(x * 1.02f, 2.5f, 1.15f) }, 0.12f, 0.08f, Timber, Pat.Planks);
        m.Limb(new Vector3[] { new(-2.5f, 2.45f, 1.15f), new(2.5f, 2.5f, 1.15f) }, 0.09f, 0.08f, Timber, Pat.Planks);
        for (int i = 0; i < 6; i++) { float x = -2.3f + i * 0.92f; m.Box(new(0.95f, 0.09f, 3.9f), new(x, 1.2f, -0.45f), i % 2 == 0 ? C("#6E5541") : C("#7E6A52"), Pat.Boards, rot: new(-0.7f, 0f, 0f)); }
        m.Box(new(5.4f, 0.16f, 3.2f), new(0f, 1.18f, -0.75f), Snow, rot: new(-0.7f, 0f, 0f));
        m.Box(new(1.9f, 0.2f, 0.8f), new(-0.8f, 0.12f, -0.1f), C("#6A5240"), Pat.Thatch); m.Ball(new(0.3f, 0.2f, 0.36f), new(-1.6f, 0.3f, -0.1f), C("#8C7A5C")); Jar(m, new(1.5f, 0f, 0.2f), 0.8f); m.Box(new(0.8f, 0.5f, 0.5f), new(1.4f, 0.25f, -0.5f), Timber.Lightened(0.1f), Pat.Boards);
        Lantern(m, new(1.5f, 2.05f, 1.15f)); m.Frame(new Vector3(-3.6f, 0f, 0.6f), 0.4f, () => Sledge(m)); Drift(m, new(0f, 0f, -2.4f), 3.4f, 0.9f);
    }
    /// <summary>A split in the rock with cold air in it. Faces +Z.</summary>
    public static void Crack(Mason m)
    {
        foreach (float s in new[] { -1f, 1f }) for (int i = 0; i < 4; i++) m.Ball(new(m.R(1.3f, 1.7f), m.R(1.6f, 2.4f), 1.7f), new(s * (2.5f - i * 0.12f + i % 2 * 0.3f), 0.8f + i * 1.5f, -0.6f), i % 2 == 0 ? Rock : RockDark, Pat.Earth, sides: 7, rings: 4, rough: 0.14f);
        m.Ball(new(4.6f, 7f, 3.6f), new(0f, 1.5f, -4.6f), RockDark, Pat.Earth, sides: 8, rings: 5, rough: 0.12f); m.Ball(new(3f, 1.3f, 1.9f), new(0f, 6.9f, -0.6f), Rock, Pat.Earth, sides: 7, rings: 4, rough: 0.14f); m.Ball(new(2.7f, 0.5f, 1.6f), new(0f, 7.9f, -0.6f), Snow, sides: 8, rings: 3);
        m.Quad(new(-1.7f, -0.1f, 0.1f), new(1.7f, -0.1f, 0.1f), new(1.1f, 6.4f, 0f), new(-1.2f, 6.4f, 0f), C("#0F1016"), Pat.Plain); foreach (float s in new[] { -1f, 1f }) Drift(m, new(s * 2.9f, 0f, 1.1f), 1.5f, 0.6f);
        m.Box(new(0.5f, 0.09f, 0.06f), new(-0.9f, 1.5f, 1.02f), Cairn, rot: new(0f, 0f, 0.5f)); m.Box(new(0.5f, 0.09f, 0.06f), new(-0.9f, 1.75f, 1.02f), Cairn, rot: new(0f, 0f, -0.5f));
    }
    /// <summary>A stack of winter hay, 2 m across, under its own cap of snow. Foot at the origin.</summary>
    public static void Hay(Mason m)
    {
        m.Ball(new(1.2f, 1.15f, 1.2f), Up * 0.72f, Straw.Lerp(C("#8F8562"), 0.5f), Pat.Thatch, sides: 13, rings: 6, rough: 0.05f); m.Ball(new(0.98f, 0.42f, 0.98f), Up * 1.62f, Snow, sides: 11, rings: 4, rough: 0.05f);
        m.Limb(new Vector3[] { new(0f, 1.6f, 0f), new(0.05f, 2.6f, 0f) }, 0.05f, 0.04f, Timber, sides: 4);
    }
    /// <summary>The burrow mouth: the First King's white stone set in a barrow, older than anything else here. The door's face at the origin.</summary>
    public static void Mouth(Mason m, List<Vector3> solid)
    {
        m.Frame(new Vector3(0f, 0f, -14.6f), 0f, () => Mound(m, 13f, 9.5f, 18, 6, 0.05f, 0.08f, solid));
        m.Frame(new Vector3(0f, 0f, -6.4f), 0f, () => Arch(m, 5.2f, 1.6f, 0f, 6f, Old.Darkened(0.12f), Pat.Ashlar, Snow, solid));
        var c = new Vector3(0f, 2.75f, -0.35f);
        Hoop(m, c + Vector3.Back * 0.45f, 2.55f, 3.3f, 0.6f, Old, Pat.Plain, 20, true); Disc(m, c + Vector3.Back * 0.05f, 2.55f, Old.Darkened(0.28f), Pat.Plain, 24);
        foreach (float r in new[] { 0.75f, 1.45f, 2.1f }) Hoop(m, c + Vector3.Back * 0.13f, r, r + 0.14f, 0.1f, Old.Darkened(0.08f), Pat.Plain, 22);
        for (int i = 0; i < 9; i++) m.Box(new(0.5f, 0.09f, 0.06f), Rim(c + Vector3.Back * 0.1f, 1.12f, Mathf.Tau * i / 9f), Old.Darkened(0.05f), rot: new(0f, 0f, Mathf.Tau * i / 9f + 0.7f));
        for (int i = 0; i < 4; i++) m.Box(new(8.6f - i * 0.8f, 0.14f, 1.5f), new(0f, 0.07f - i * 0.0f, 0.9f + i * 1.5f), Old.Darkened(0.2f + 0.05f * i), Pat.Flags);
        // cairns the Listeners build, a lamp on each; the walk between them leads to the door
        for (int i = 0; i < 5; i++) foreach (float s in new[] { -1f, 1f }) CairnAt(m, new(s * (4.6f + i * 0.35f), 0f, 3.5f + i * 5.2f), 1.25f - i * 0.08f);
        foreach (float s in new[] { -1f, 1f }) { m.Frame(new Transform3D(Basis.FromEuler(new(0f, s * 0.3f, s * 0.05f)), new(s * 8.6f, 0f, -0.5f)), () => { m.Drum(1.15f, 0.8f, 5.6f, Up * -0.2f, Old.Darkened(0.1f), Pat.Plain, 6, 0.75f, 1f); m.Drum(0.85f, 0.3f, 0.35f, Up * 5.38f, Snow, Pat.Plain, 6); }); Drift(m, new(s * 9f, 0f, 1f), 2.6f, 0.9f); }
    }
    static void CairnAt(Mason m, Vector3 at, float s)
    {
        float y = 0f; for (int i = 0; i < 5; i++) { float r = (0.62f - i * 0.1f) * s, h = (0.34f - i * 0.03f) * s; m.Ball(new(r, h * 0.62f, r * 0.9f), at + new Vector3(m.R(-0.05f, 0.05f), y + h * 0.5f, m.R(-0.05f, 0.05f)), Cairn.Darkened(m.R(0f, 0.18f)), Pat.Plain, sides: 7, rings: 4, rough: 0.08f); y += h; }
        Lantern(m, at + Up * (y + 0.22f * s), 0.8f * s);
    }
    public static void RunHole(Mason m) { m.Frame(new Vector3(0f, 0f, -3.4f), 0f, () => Mound(m, 4.4f, 2.6f, 11, 4, 0.12f, 0.3f, null)); Hoop(m, new(0f, 0.8f, 0.9f), 0.95f, 1.35f, 1f, StoneDark, Pat.Plain, 12, true); Disc(m, new(0f, 0.8f, 0.6f), 0.97f, C("#0F1016"), Pat.Plain, 12); }

    // ------------------------------------------------------------------ the land
    public sealed record Hill(Vector2 At, float R, float H);
    static readonly FastNoiseLite Ridge = new() { Seed = 71, Frequency = 0.011f, FractalOctaves = 4, NoiseType = FastNoiseLite.NoiseTypeEnum.Simplex }, Small = new() { Seed = 9, Frequency = 0.045f, FractalOctaves = 2, NoiseType = FastNoiseLite.NoiseTypeEnum.Simplex };
    /// <summary>The peaks' height: the blockout's cones, joined and broken up. Their foot stays where the cones put it (they are the collision).</summary>
    public static float Height(IReadOnlyList<Hill> hills, float x, float z)
    {
        float best = 0f, sum = 0f; var p = new Vector2(x, z);
        foreach (var h in hills) { float k = 1f - h.At.DistanceTo(p) / h.R; if (k <= 0f) continue; best = Mathf.Max(best, h.H * k); sum += h.H * k * k; }
        if (best <= 0f) return 0f;
        float deep = Mathf.SmoothStep(8f, 90f, best);
        return best * (1f + deep * Ridge.GetNoise2D(x, z) * 0.55f) + deep * (sum * 0.22f + Small.GetNoise2D(x, z) * 16f);
    }
    public static void Peaks(Mason m, IReadOnlyList<Hill> hills, Rect2 land, float step)
    {
        int nx = (int)(land.Size.X / step), nz = (int)(land.Size.Y / step); var y = new float[nx + 1, nz + 1];
        Vector3 P(int i, int k) => new(land.Position.X + i * step, y[i, k], land.Position.Y + k * step);
        for (int i = 0; i <= nx; i++) for (int k = 0; k <= nz; k++) { float h = Height(hills, land.Position.X + i * step, land.Position.Y + k * step); y[i, k] = h > 0f ? h - 5f : -6f; }   // a little under the cones, so nobody at their foot stands in the snow to the neck
        for (int i = 0; i < nx; i++)
            for (int k = 0; k < nz; k++)
            {
                Vector3 a = P(i, k + 1), b = P(i + 1, k + 1), c = P(i + 1, k), d = P(i, k);
                if (Mathf.Max(Mathf.Max(a.Y, b.Y), Mathf.Max(c.Y, d.Y)) < 0f) continue;
                if ((i + k) % 2 == 0) { Face(a, b, c); Face(a, c, d); } else { Face(a, b, d); Face(b, c, d); }
            }
        void Face(Vector3 a, Vector3 b, Vector3 c)
        {
            var n = (b - a).Cross(c - a).Normalized(); float at = (a.Y + b.Y + c.Y) / 3f, bare = 0.5f + Small.GetNoise2D(a.X * 0.7f, a.Z * 0.7f) * 0.3f - at * 0.0006f;
            bool rock = n.Y < bare; m.Tri(a, b, c, rock ? Rock.Lerp(RockDark, m.R(0f, 0.8f)) : Snow.Lerp(SnowShade, m.R(0f, 0.5f)), rock ? Pat.Earth : Pat.Plain);
        }
    }
    public static void SnowField(Mason m, Rect2 land, float step, Func<Vector2, bool> skip)
    {
        Color At(float x, float z) => Snow.Lerp(SnowShade, Mathf.Clamp(0.32f + Small.GetNoise2D(x * 0.8f, z * 0.8f) * 0.7f, 0f, 0.8f));
        for (float x = land.Position.X; x < land.End.X; x += step) for (float z = land.Position.Y; z < land.End.Y; z += step)
            { if (skip(new(x + step * 0.5f, z + step * 0.5f))) continue; m.Blend(new(x, 0.02f, z + step), new(x + step, 0.02f, z + step), new(x + step, 0.02f, z), new(x, 0.02f, z), At(x, z + step), At(x + step, z + step), At(x + step, z), At(x, z), Pat.Plain); }
    }
    /// <summary>A strip along the ground through the points: its own colour in the middle, the snow's at its edges.</summary>
    public static void Strip(Mason m, IReadOnlyList<Vector2> way, float half, float y, Color mid, Color edge, Pat p, float wander = 0.8f)
    {
        var pts = new List<Vector2>();
        for (int i = 0; i + 1 < way.Count; i++) { int n = Mathf.Max(1, Mathf.RoundToInt(way[i].DistanceTo(way[i + 1]) / 5f)); for (int j = 0; j < n; j++) pts.Add(Bend(way, i, j / (float)n)); }
        pts.Add(way[^1]);
        Vector3[] Row(int i)
        {
            var d = (pts[Math.Min(i + 1, pts.Count - 1)] - pts[Math.Max(i - 1, 0)]).Normalized(); var s = new Vector2(-d.Y, d.X); var c = pts[i]; float a = half + m.R(-wander, wander) * 0.5f, b = half + m.R(-wander, wander) * 0.5f;
            Vector3 V(float o) => new(c.X + s.X * o, y, c.Y + s.Y * o); return new[] { V(-a), V(-a * 0.45f), V(b * 0.45f), V(b) };
        }
        var was = Row(0); Color Mid() => mid.Darkened(m.R(0f, 0.12f)); Color ma = Mid(), mb = Mid();
        for (int i = 1; i < pts.Count; i++)
        {   // s points to the right of the way seen from above with z down: the rows run left to right
            var now = Row(i); Color na = Mid(), nb = Mid();
            Lay(was[0], was[1], now[1], now[0], edge, ma, na, edge); Lay(was[1], was[2], now[2], now[1], ma, mb, nb, na); Lay(was[2], was[3], now[3], now[2], mb, edge, edge, nb);
            was = now; ma = na; mb = nb;
        }
        void Lay(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color ca, Color cb, Color cc, Color cd) { if ((b - a).Cross(c - a).Y >= 0f) m.Blend(a, b, c, d, ca, cb, cc, cd, p); else m.Blend(b, a, d, c, cb, ca, cd, cc, p); }
    }
    static Vector2 Bend(IReadOnlyList<Vector2> w, int i, float t) => w[i].CubicInterpolate(w[i + 1], w[Math.Max(i - 1, 0)], w[Math.Min(i + 2, w.Count - 1)], t);
    /// <summary>Trodden ground in a ring (the yard).</summary>
    public static void Trodden(Mason m, Vector2 c, float r0, float r1, float fade)
    {
        const int n = 48; var o = new float[n]; for (int i = 0; i < n; i++) o[i] = m.R(-1.4f, 1.4f);
        for (int i = 0; i < n; i++)
        {
            float a = Mathf.Tau * i / n, b = Mathf.Tau * (i + 1) / n; Vector3 V(float t, float r) => Polar(t, r, 0.055f) + new Vector3(c.X, 0f, c.Y);
            float ra = r1 + o[i], rb = r1 + o[(i + 1) % n]; var k = Trod.Darkened(m.R(0f, 0.1f));
            m.Blend(V(a, ra), V(b, rb), V(b, r0), V(a, r0), Trod, Trod, k, k, Pat.Earth); m.Blend(V(a, ra + fade), V(b, rb + fade), V(b, rb), V(a, ra), SnowEdge, SnowEdge, Trod, Trod, Pat.Earth);
        }
    }
    /// <summary>A fir with snow on its boughs, about 11 m: one surface, so a whole wood is one draw.</summary>
    public static Mesh Fir(int seed)
    {
        var m = new Mason(seed); m.Drum(0.32f, 0.2f, 2.4f, Vector3.Zero, Timber, Pat.Planks, 6, cap: false);
        for (int i = 0; i < 5; i++)
        {
            float r = 2.7f - i * 0.48f, y = 1.5f + i * 1.85f, h = 3.1f - i * 0.18f; int n = 9; var g = C("#33463E").Lightened(i * 0.02f);
            for (int j = 0; j < n; j++)
            {
                float a = Mathf.Tau * (j + i * 0.4f) / n, b = Mathf.Tau * (j + 1 + i * 0.4f) / n, mid = (a + b) * 0.5f; float k = m.R(0.85f, 1.12f), drop = m.R(0.1f, 0.5f);
                Vector3 A = Polar(a, r * 0.72f, y), B = Polar(b, r * 0.72f, y), T = Polar(mid, r * k, y - drop), top = Up * (y + h);
                m.Tri(A, T, top, g, Pat.Earth, 0.75f, 1.1f); m.Tri(T, B, top, g, Pat.Earth, 0.75f, 1.1f);
                Vector3 S(Vector3 v, float t) => v.Lerp(top, t) + Polar(mid, 0.05f, 0.06f); float s = m.R(0.12f, 0.4f);
                m.Tri(S(A, s + 0.12f), S(T, s), S(top, 0f), Snow, Pat.Plain, 0.95f, 1f); if (m.Chance(0.75f)) m.Tri(S(T, s), S(B, s + 0.12f), S(top, 0f), Snow, Pat.Plain, 0.9f, 1f);
            }
        }
        return Take(m);
    }
    public static Mesh Boulder(int seed) { var m = new Mason(seed); m.Ball(new(1.7f, 1.3f, 1.4f), Up * 0.5f, Rock, Pat.Earth, sides: 8, rings: 5, rough: 0.16f); m.Ball(new(1.5f, 0.45f, 1.2f), Up * 1.45f, Snow, sides: 8, rings: 3, rough: 0.06f); return Take(m); }
    /// <summary>Shatter-glass from the peaks: a clutch of leaning blades.</summary>
    public static Mesh Shards(int seed) { var m = new Mason(seed); for (int i = 0; i < 6; i++) { float a = i * 1.1f, h = m.R(1.8f, 5.2f); m.Frame(new Transform3D(Basis.FromEuler(new(m.R(-0.4f, 0.4f), a, m.R(-0.4f, 0.4f))), Polar(a, m.R(0.1f, 0.8f), -0.3f)), () => { m.Drum(0.34f, 0.42f, h * 0.7f, Vector3.Zero, Ice.Lerp(C("#A79BD0"), m.R(0f, 0.6f)), Pat.Glass, 5, 0.7f, 1f, false); m.Drum(0.42f, 0f, h * 0.3f, Up * h * 0.7f, Ice, Pat.Glass, 5); }); } return Take(m); }
    static Mesh Take(Mason m) { var home = new Node3D(); var mesh = m.Build(home).Mesh; home.Free(); return mesh; }
}
