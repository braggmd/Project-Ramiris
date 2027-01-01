using System;
using Godot;

namespace Remiris.Art;

/// <summary>[DRAFT - Claude] 12/31. What stands on the ground inside the city wall (Levels/CityFields.cs): one plot at a time, its middle at the
/// frame's origin, wide along X, its far side toward +Z. Low, few triangles and one material, so a hillside of them is a handful of draws.</summary>
public static partial class BlockLook
{
    const float FieldY = 0.2f;
    static readonly Color Soil = new("#4C3A28"), Grass = new("#5C6B38"), Sprig = new("#4B6A34"), Post = new("#5E4A33"), Straw = new("#BFA055"), Stone1 = new("#8C877B"), WaterCol = new("#3F6E78");

    static void Bed(Mason m, float w, float d, Color c, Pat p = Pat.Earth) => m.Quad(new(-w * 0.5f, FieldY + 0.004f, d * 0.5f), new(w * 0.5f, FieldY + 0.004f, d * 0.5f), new(w * 0.5f, FieldY + 0.004f, -d * 0.5f), new(-w * 0.5f, FieldY + 0.004f, -d * 0.5f), c, p);
    /// <summary>A raised row, a long low prism from x0 to x1.</summary>
    static void Row(Mason m, float x0, float x1, float z, float half, float high, Color c, Pat p = Pat.Earth)
    {
        m.Quad(new(x0, FieldY, z + half), new(x1, FieldY, z + half), new(x1, FieldY + high, z), new(x0, FieldY + high, z), c, p, 0.75f, 1.05f);
        m.Quad(new(x1, FieldY, z - half), new(x0, FieldY, z - half), new(x0, FieldY + high, z), new(x1, FieldY + high, z), c, p, 0.75f, 1.05f);
    }
    /// <summary>A clump of leaves: thin blades leaning out of one foot, drawn from both sides.</summary>
    static Mason _small;
    static void Tuft(Mason m, Vector3 at, float r, float h, Color c, int blades = 5)
    {
        float a = m.R(0f, Mathf.Tau); var o = _small ?? m; var was = o.At; o.At = m.At;
        for (int i = 0; i < blades; i++)
        {
            float t = a + i * Mathf.Tau / blades + m.R(-0.25f, 0.25f), wide = Mathf.Max(0.035f, r * 0.2f), out0 = r * m.R(0.45f, 1f); Vector3 way = new(Mathf.Cos(t), 0f, Mathf.Sin(t)), s = new(-way.Z * wide, 0f, way.X * wide);
            var foot = at + way * r * 0.12f; var tip = at + way * out0 + Vector3.Up * h * m.R(0.7f, 1.1f); o.Tri(foot - s, foot + s, tip, c, Pat.Plain, 0.62f, 1.18f); o.Tri(foot + s, foot - s, tip, c.Darkened(0.08f), Pat.Plain, 0.62f, 1.1f);
        }
        o.At = was;
    }
    /// <summary>A small flower: four faces of a flat pyramid.</summary>
    static void Petal(Mason m, Vector3 at, float r, Color c)
    {
        var o = _small ?? m; var was = o.At; o.At = m.At; float a = m.R(0f, Mathf.Tau); Vector3 P(int i) => at + new Vector3(Mathf.Sin(a + i * Mathf.Tau / 4f) * r, 0f, Mathf.Cos(a + i * Mathf.Tau / 4f) * r);
        for (int i = 0; i < 4; i++) o.Tri(P(i), P(i + 1), at + Vector3.Up * r * 0.6f, c, Pat.Plain, 0.85f, 1.15f); o.At = was;
    }
    /// <summary>A leafy column on a pole.</summary>
    static void Climber(Mason m, Vector3 at, float h, Color c) { for (int i = 0; i < 3; i++) m.Ball(new(0.34f - i * 0.06f, h * 0.22f, 0.3f - i * 0.05f), at + new Vector3(m.R(-0.08f, 0.08f), h * (0.2f + i * 0.29f), m.R(-0.08f, 0.08f)), c.Darkened(m.R(0f, 0.12f)), Pat.Plain, false, 6, 3, 0.22f); }
    static void Tree(Mason m, Vector3 at, float h, Color leaf, Color? fruit = null)
    {
        float r = h * 0.3f; var bark = new Color("#54432F"); var lean = new Vector3(m.R(-0.25f, 0.25f), 0f, m.R(-0.25f, 0.25f));
        m.Limb(new[] { at, at + lean * 0.5f + Vector3.Up * h * 0.3f, at + lean + Vector3.Up * h * 0.62f }, h * 0.045f, h * 0.025f, bark, Pat.Bark, 5);
        for (int i = 0; i < 3; i++) { float a = i * Mathf.Tau / 3f + m.R(0f, 1f); m.Ball(new(r * m.R(0.75f, 1f), r * m.R(0.6f, 0.8f), r * m.R(0.75f, 1f)), at + lean + new Vector3(Mathf.Cos(a) * r * 0.55f, h * m.R(0.62f, 0.74f), Mathf.Sin(a) * r * 0.55f), leaf.Darkened(m.R(0f, 0.18f)), Pat.Plain, false, 7, 4, 0.12f); }
        m.Ball(new(r * 0.8f, r * 0.65f, r * 0.8f), at + lean + Vector3.Up * h * 0.86f, leaf.Lightened(0.05f), Pat.Plain, false, 7, 4, 0.12f);
        if (fruit is { } f) for (int i = 0; i < 6; i++) { float a = m.R(0f, Mathf.Tau); m.Box(Vector3.One * 0.13f, at + lean + new Vector3(Mathf.Cos(a) * r * 1.2f, h * m.R(0.5f, 0.75f), Mathf.Sin(a) * r * 1.2f), f, rot: new(a, a, 0f)); }
    }
    /// <summary>Post and rail round a plot with a way in on the near side (-Z), or a clipped hedge.</summary>
    public const float FieldGate = 3.2f;
    static void Fence(Mason m, float w, float d, bool hedge, Color c)
    {
        float x = w * 0.5f, z = d * 0.5f, g = FieldGate * 0.5f;
        void Side(Vector3 a, Vector3 b)
        {
            float len = a.DistanceTo(b), yaw = Mathf.Atan2(b.X - a.X, b.Z - a.Z); var mid = (a + b) * 0.5f;
            if (hedge) { m.Frame(mid, yaw, () => { m.Box(new(0.8f, 1f, len), new(0f, FieldY + 0.5f, 0f), c, Pat.Plain, 0.55f, 1f); m.Box(new(0.6f, 0.16f, len - 0.2f), new(0f, FieldY + 1.07f, 0f), c.Lightened(0.07f), Pat.Plain); }); return; }
            m.Frame(mid, yaw, () => { foreach (float y in new[] { 0.5f, 0.95f }) m.Box(new(0.06f, 0.1f, len), new(0f, FieldY + y, 0f), c, Pat.Boards); });
            int n = Mathf.Max(1, Mathf.RoundToInt(len / 3f)); for (int i = 0; i <= n; i++) m.Box(new(0.13f, 1.2f, 0.13f), a.Lerp(b, i / (float)n) + Vector3.Up * (FieldY + 0.55f), c.Darkened(0.1f), Pat.Boards, rot: new(m.R(-0.05f, 0.05f), 0f, m.R(-0.05f, 0.05f)));
        }
        Side(new(-x, 0f, z), new(x, 0f, z)); Side(new(-x, 0f, -z), new(-x, 0f, z)); Side(new(x, 0f, -z), new(x, 0f, z)); Side(new(-x, 0f, -z), new(-g, 0f, -z)); Side(new(g, 0f, -z), new(x, 0f, -z));
    }
    public static void Sheep(Mason m, bool grazing)
    {
        var wool = new Color("#CFC7B2").Darkened(m.R(0f, 0.12f)); var dark = new Color("#3A332C");
        m.Ball(new(0.3f, 0.3f, 0.5f), new(0f, 0.62f, 0f), wool, Pat.Plaster, false, 7, 4, 0.08f); foreach (float x in new[] { -0.16f, 0.16f }) foreach (float z in new[] { -0.28f, 0.28f }) m.Box(new(0.08f, 0.4f, 0.08f), new(x, 0.2f, z), dark);
        var head = grazing ? new Vector3(0f, 0.24f, 0.66f) : new Vector3(0f, 0.86f, 0.62f); m.Limb(new[] { new Vector3(0f, 0.68f, 0.36f), head }, 0.13f, 0.1f, wool, Pat.Plaster, 5); m.Box(new(0.16f, 0.17f, 0.28f), head + new Vector3(0f, 0f, 0.08f), dark, rot: new(grazing ? 0.9f : 0.25f, 0f, 0f));
    }

    /// <summary>One plot's look. Leaves and blossom go into <paramref name="small"/>, which has no far copy. The colours that carry a quarter's stamp come from its style.</summary>
    public static void Field(Mason m, Mason small, Style s, string kind, float w, float d) { _small = small; Field(m, s, kind, w, d); _small = null; }
    static void Field(Mason m, Style s, string kind, float w, float d)
    {
        float x = w * 0.5f, z = d * 0.5f, F = FieldY; var accent = C(s.Accent);
        switch (kind)
        {
            case "orchard" or "trees":
                Bed(m, w, d, Grass.Darkened(0.08f)); bool fruit = kind == "orchard"; float gap = fruit ? 6.5f : 7.5f;
                foreach (var p in TreesIn(kind, w, d)) { var at = new Vector3(p.X, F, p.Y); Tree(m, at, m.R(3.6f, 4.8f) * (fruit ? 1f : 1.35f), fruit ? Sprig : Sprig.Lerp(new("#7A6A34"), m.R(0f, 0.5f)), fruit ? new Color("#B4472E") : null); }
                if (fruit) { m.Drum(0.3f, 0.36f, 0.4f, new(gap * 0.5f, F, gap * 0.5f), Post, Pat.Planks, 7); m.Ball(new(0.3f, 0.14f, 0.3f), new(gap * 0.5f, F + 0.42f, gap * 0.5f), new("#B4472E"), Pat.Plain, false, 6, 3); m.Frame(new(gap * 0.5f + 0.8f, F, gap * 0.5f), 0.5f, () => { foreach (float k in new[] { -0.22f, 0.22f }) m.Box(new(0.06f, 2.6f, 0.06f), new(k, 1.25f, 0.4f), Post, Pat.Boards, rot: new(0.3f, 0f, 0f)); for (int i = 0; i < 6; i++) m.Box(new(0.46f, 0.05f, 0.05f), new(0f, 0.3f + i * 0.4f, 0.13f + i * 0.12f), Post, Pat.Boards); }); }
                Scatter(m, x, z, 10, 0.3f, Grass.Lightened(0.06f)); break;
            case "strips" or "beds" or "flax" or "melons":
            {
                Bed(m, w, d, Soil); int n = Mathf.FloorToInt((d - 1.4f) / 1.9f); float z0 = -(n - 1) * 0.95f;
                var crops = kind == "strips" ? new[] { new Color("#6B8A3E"), new("#8A9A48"), new("#4F6E3A"), new("#7A5E46") } : kind == "flax" ? new[] { new Color("#7E93B8"), new("#8AA06A"), new("#7E93B8") } : kind == "melons" ? new[] { new Color("#5B7A3A"), new("#6B8A3E") } : new[] { new Color("#B4675E"), new("#C9A24A"), new("#8C7BB0"), new("#D8CDB4") };
                for (int i = 0; i < n; i++)
                {
                    float at = z0 + i * 1.9f; var c = crops[(i / (kind == "beds" ? 1 : 3)) % crops.Length].Darkened(m.R(0f, 0.08f)); Row(m, -x + 0.8f, x - 0.8f, at, 0.7f, 0.26f, Soil.Lightened(0.05f));
                    float step = kind == "flax" ? 1.25f : kind == "melons" ? 2.1f : 1.5f;
                    for (float u = -x + 1.4f; u < x - 1f; u += step)
                    {
                        var p = new Vector3(u + m.R(-0.15f, 0.15f), F + 0.2f, at + m.R(-0.1f, 0.1f));
                        if (kind == "flax") { Tuft(m, p, 0.3f, 0.75f, new("#7C9460"), 5); if (c.B > c.G) for (int k = 0; k < 4; k++) Petal(m, p + new Vector3(m.R(-0.24f, 0.24f), m.R(0.56f, 0.78f), m.R(-0.24f, 0.24f)), 0.075f, c); } else if (kind == "melons" && m.Chance(0.4f)) m.Ball(new(0.27f, 0.22f, 0.27f), p + Vector3.Up * 0.1f, new("#5E8A48"), Pat.Plain, false, 6, 3); else { Tuft(m, p, 0.42f, kind == "beds" ? 0.36f : 0.44f, kind == "beds" ? Sprig : c); if (kind == "beds") for (int k = 0; k < 2; k++) Petal(m, p + new Vector3(m.R(-0.2f, 0.2f), m.R(0.34f, 0.46f), m.R(-0.2f, 0.2f)), 0.13f, c); }
                    }
                }
                if (kind == "strips") { var sc = new Vector3(x * 0.4f, F, z0 + 1.9f * (n / 2) + 0.95f); m.Box(new(0.1f, 2f, 0.1f), sc + Vector3.Up, Post, Pat.Boards); m.Box(new(1.5f, 0.09f, 0.09f), sc + Vector3.Up * 1.45f, Post, Pat.Boards); m.Box(new(0.62f, 0.8f, 0.2f), sc + Vector3.Up * 1.2f, accent.Darkened(0.3f), Pat.Plaster, 0.8f); m.Ball(new(0.19f, 0.22f, 0.19f), sc + Vector3.Up * 1.85f, Straw, Pat.Thatch, false, 6, 4); }
                break;
            }
            case "beans" or "vines":
            {
                bool vine = kind == "vines"; Bed(m, w, d, vine ? Soil.Lerp(Grass, 0.5f) : Soil); int n = Mathf.FloorToInt((d - 2f) / 3.1f); float z0 = -(n - 1) * 1.55f;
                for (int i = 0; i < n; i++)
                {
                    float at = z0 + i * 3.1f; for (float u = -x + 1f; u <= x - 0.9f; u += vine ? 4f : 1.6f)
                    {
                        if (vine) m.Box(new(0.12f, 1.7f, 0.12f), new(u, F + 0.8f, at), Post, Pat.Boards);
                        else { foreach (float k in new[] { -0.45f, 0.45f }) m.Box(new(0.05f, 2.1f, 0.05f), new(u, F + 0.95f, at + k * 0.5f), Post, Pat.Boards, rot: new(-k * 0.45f, 0f, 0f)); Climber(m, new(u, F, at), 1.8f, Sprig.Lightened(m.R(0f, 0.12f))); }
                    }
                    if (!vine) { m.Box(new(w - 2f, 0.05f, 0.05f), new(0f, F + 1.9f, at), Post, Pat.Boards); continue; }
                    foreach (float y in new[] { 0.85f, 1.4f }) m.Box(new(w - 2f, 0.03f, 0.03f), new(0f, F + y, at), RopeCol);
                    for (float u = -x + 2f; u < x - 1.4f; u += 2f) { m.Ball(new(1.02f, m.R(0.4f, 0.55f), 0.3f), new(u, F + 1.15f, at), Sprig.Darkened(m.R(0f, 0.15f)), Pat.Plain, false, 7, 4, 0.14f); if (m.Chance(0.55f)) m.Ball(new(0.1f, 0.2f, 0.1f), new(u + 0.3f, F + 0.75f, at + 0.26f), new("#4E2F55"), Pat.Plain, false, 5, 3); }
                }
                break;
            }
            case "pasture":
                Bed(m, w, d, Grass); Fence(m, w, d, false, Post); Scatter(m, x - 1f, z - 1f, 26, 0.3f, Grass.Lightened(0.08f)); m.Box(new(2.2f, 0.5f, 0.8f), new(x - 3f, F + 0.25f, z - 2f), Post, Pat.Boards); m.Box(new(1.9f, 0.02f, 0.55f), new(x - 3f, F + 0.44f, z - 2f), WaterCol, Pat.Glass);
                for (int i = 0; i < 7; i++) m.Frame(new(m.R(-x + 2f, x - 5f), F, m.R(-z + 3f, z - 3f)), m.R(0f, Mathf.Tau), () => Sheep(m, i % 3 != 0)); break;
            case "meadow":
                Bed(m, w, d, Grass.Lightened(0.03f)); Scatter(m, x - 0.5f, z - 0.5f, (int)(w * d / 14f), 0.42f, new("#7D8446")); for (int i = 0; i < w * d / 22f; i++) Tuft(m, new(m.R(-x + 1f, x - 1f), F, m.R(-z + 1f, z - 1f)), 0.1f, 0.5f, Blooms[(int)m.R(0f, 2.99f)]);
                foreach (var p in TreesIn(kind, w, d)) Tree(m, new(p.X, F, p.Y), m.R(5f, 6.5f), Sprig.Lerp(new("#7A6A34"), m.R(0f, 0.4f))); break;
            case "hives":
                Bed(m, w, d, Grass); Scatter(m, x - 1f, z - 1f, 40, 0.3f, new("#8C7BB0"));
                for (int r = 0; r < 2; r++) for (float u = -x + 3f; u < x - 2f; u += 4.2f) { var p = new Vector3(u + r * 2f, F, r * 5f - 2.5f); if (p.X > x - 1.4f) continue; m.Box(new(0.9f, 0.45f, 0.9f), p + Vector3.Up * 0.3f, Post, Pat.Boards); for (int j = 0; j < 4; j++) m.Drum(0.46f - j * 0.09f, 0.42f - j * 0.1f, 0.22f, p + Vector3.Up * (0.52f + j * 0.21f), Straw, Pat.Thatch, 8); } break;
            case "rick":
                Bed(m, w, d, new("#8A7B46")); for (float v = -z + 1f; v < z - 0.6f; v += 1.5f) Row(m, -x + 0.8f, x - 0.8f, v, 0.35f, 0.12f, Straw.Darkened(0.15f), Pat.Thatch);
                foreach (var p in TreesIn(kind, w, d)) { var at = new Vector3(p.X, F, p.Y); m.Drum(1.9f, 2.25f, 2f, at, Straw, Pat.Thatch, 10, 0.7f, 1f, false); m.Drum(2.35f, 0.05f, 1.9f, at + Vector3.Up * 2f, Straw.Darkened(0.12f), Pat.Thatch, 10); m.Box(new(0.08f, 0.9f, 0.08f), at + Vector3.Up * 4f, Post); } break;
            case "butts":
                Bed(m, w, d, Grass.Darkened(0.05f)); for (float u = -x + 4f; u < x - 2f; u += 5.5f) { var p = new Vector3(u, F, z - 2f); m.Round(new(1.9f, 1.5f, 1.1f), p + new Vector3(0f, 0.3f, 0.6f), Grass.Darkened(0.2f), Pat.Earth, 9, 5, 0.08f); m.Frame(p + new Vector3(0f, 1f, -0.75f), 0f, () => { for (int k = 0; k < 3; k++) m.Drum(0.72f - k * 0.24f, 0.7f - k * 0.24f, 0.1f, Vector3.Zero, k == 1 ? accent : Straw, Pat.Thatch, 12); }); }
                Ring(m, new(0f, F, z - 2.9f), x - 3f, 5.5f, accent, Straw); m.Box(new(w - 6f, 0.06f, 0.3f), new(0f, F + 0.03f, -z + 3f), Stone1); for (int i = 0; i < 3; i++) { var p = new Vector3(-x + 5f + i * 6f, F, -z + 1.6f); m.Box(new(0.12f, 1.1f, 0.12f), p + Vector3.Up * 0.55f, Post, Pat.Boards); m.Box(new(0.9f, 0.1f, 0.12f), p + Vector3.Up * 1.05f, Post, Pat.Boards); } break;
            case "clay":
                Bed(m, w, d, new("#9A6A44")); for (int i = 0; i < 3; i++) { float k = 1f - i * 0.24f; m.Frame(new(-x * 0.12f, 0f, 0f), 0f, () => Bank(m, x * 0.72f * k, z * 0.74f * k, 0.55f, i * 0.02f, new Color("#8A5A38").Darkened(i * 0.12f))); }
                for (int i = 0; i < 5; i++) m.Round(new(m.R(0.8f, 1.4f), m.R(0.5f, 0.9f), m.R(0.8f, 1.3f)), new(x - 2.6f, F + 0.2f, -z + 2.5f + i * (d - 5f) / 4f), new Color("#A5714A").Darkened(m.R(0f, 0.2f)), Pat.Earth, 8, 5, 0.12f); break;
            case "bricks":
                Bed(m, w, d, C(s.Earth)); foreach (var p in TreesIn(kind, w, d)) for (int j = 0; j < 4; j++) m.Box(new(2.6f - j * 0.12f, 0.3f, 1.3f - j * 0.1f), new(p.X, F + 0.16f + j * 0.31f, p.Y), new Color("#A5603C").Darkened(m.R(0f, 0.22f)), Pat.Brick);
                for (float u = -x + 2f; u < x - 2f; u += 1.1f) for (int j = 0; j < 3; j++) m.Box(new(0.5f, 0.14f, 0.26f), new(u, F + 0.08f, -z + 1.6f + j * 0.6f), new("#B9845C")); break;
            case "slag":
                Bed(m, w, d, new("#4A4442")); foreach (var p in TreesIn(kind, w, d)) { m.Drum(m.R(3f, 3.8f), 0.4f, m.R(1.7f, 2.6f), new(p.X, F, p.Y), new Color("#3C383C").Lightened(m.R(0f, 0.08f)), Pat.Earth, 9, 0.8f, 1.1f); for (int i = 0; i < 3; i++) { float a = m.R(0f, 6f); m.Lamp(new(0.1f, m.R(0.2f, 0.45f), 0.1f), new(p.X + Mathf.Cos(a) * 1.9f, F + 1f, p.Y + Mathf.Sin(a) * 1.9f), accent.Darkened(0.45f), new(0.4f, a, 0.3f)); } }
                foreach (float k in new[] { -0.4f, 0.4f }) m.Box(new(w - 2f, 0.08f, 0.08f), new(0f, F + 0.08f, -z + 1.6f + k), Iron, Pat.Metal); for (float u = -x + 1.5f; u < x - 1f; u += 1.4f) m.Box(new(0.2f, 0.06f, 1.3f), new(u, F + 0.03f, -z + 1.6f), Post, Pat.Boards); break;
            case "timber":
                Bed(m, w, d, new("#5E5040")); foreach (var p in TreesIn(kind, w, d)) for (int j = 0; j < 3; j++) for (int i = 0; i < 4 - j; i++) { var c = new Color("#7A5C3C").Darkened(m.R(0f, 0.2f)); m.Frame(new Transform3D(new Basis(Vector3.Back, Mathf.Pi * 0.5f), new(p.X + 2.8f, F + 0.3f + j * 0.5f, p.Y + (i - (3 - j) * 0.5f) * 0.6f)), () => m.Drum(0.29f, 0.27f, 5.6f, Vector3.Zero, c, Pat.Bark, 7)); } break;
            case "pond" or "reeds":
            {
                bool reed = kind == "reeds"; Bed(m, w, d, Grass.Darkened(0.12f)); Bank(m, x - 2.2f, z - 2.2f, 0.12f, 0f, Soil); const int n = 16; Vector3 E(int i) { float a = i * Mathf.Tau / n; return new(Mathf.Cos(a) * (x - 2.6f), F + 0.05f, Mathf.Sin(a) * (z - 2.6f)); }
                for (int i = 0; i < n; i++) m.Tri(new(0f, F + 0.05f, 0f), E(i + 1), E(i), WaterCol, Pat.Glass);
                for (int i = 0; i < (reed ? 90 : 26); i++) { float a = m.R(0f, Mathf.Tau), r = reed ? Mathf.Sqrt(m.R(0.12f, 1f)) : m.R(0.93f, 1.06f); Tuft(m, new(Mathf.Cos(a) * (x - 2.6f) * r, F, Mathf.Sin(a) * (z - 2.6f) * r), 0.3f, m.R(1.1f, 1.9f), new Color("#8A8A4C").Darkened(m.R(0f, 0.2f))); }
                m.Box(new(1.3f, 0.1f, 5f), new(0f, F + 0.35f, -z + 3.2f), Post, Pat.Planks); foreach (float k in new[] { -0.55f, 0.55f }) foreach (float q in new[] { 1.4f, 5.4f }) m.Box(new(0.14f, 0.9f, 0.14f), new(k, F + 0.3f, -z + q), Post, Pat.Boards); break;
            }
            case "frames":
                Bed(m, w, d, C(s.Earth).Lerp(Grass, 0.4f)); for (float v = -z + 2.4f; v < z - 1.4f; v += 3.6f) for (float u = -x + 2.4f; u < x - 1.6f; u += 3f) { m.Frame(new(u, F + 0.9f, v), 0f, () => { foreach (float k in new[] { -1.15f, 1.15f }) m.Box(new(0.08f, 1.8f, 0.08f), new(k, 0f, 0f), Post, Pat.Boards); foreach (float y in new[] { 0f, 0.85f }) m.Box(new(2.3f, 0.06f, 0.06f), new(0f, y, 0f), Post, Pat.Boards); }); if (m.Chance(0.8f)) foreach (float t in new[] { 1f, -1f }) m.Quad(new(u - t * 1.05f, F + 0.98f, v + t * 0.03f), new(u + t * 1.05f, F + 0.98f, v + t * 0.03f), new(u + t * 1.05f, F + 1.7f, v + t * 0.03f), new(u - t * 1.05f, F + 1.7f, v + t * 0.03f), new Color("#DDD5BE").Darkened(m.R(0f, 0.1f)), Pat.Plaster); } break;
            case "graves":
                Bed(m, w, d, Grass.Darkened(0.05f)); Fence(m, w, d, true, Sprig.Darkened(0.2f)); m.Quad(new(-1f, F + 0.012f, z - 1.6f), new(1f, F + 0.012f, z - 1.6f), new(1f, F + 0.012f, -z), new(-1f, F + 0.012f, -z), C(s.Pave), s.PavePat);
                for (float v = -z + 3f; v < z - 2f; v += 3.2f) for (float u = 2.6f; u < x - 1.4f; u += 2.1f) foreach (float k in new[] { -1f, 1f }) if (m.Chance(0.82f)) { float h = m.R(0.7f, 1.15f); m.Box(new(0.7f, h, 0.16f), new(k * u, F + h * 0.5f, v), Stone1.Darkened(m.R(0f, 0.2f)), Pat.Plain, 0.65f, 1f, new(m.R(-0.09f, 0.06f), m.R(-0.08f, 0.08f), m.R(-0.05f, 0.05f))); if (m.Chance(0.25f)) Tuft(m, new(k * u, F, v - 0.4f), 0.16f, 0.4f, Blooms[(int)m.R(0f, 2.99f)]); }
                m.Box(new(1.5f, 0.8f, 1.5f), new(0f, F + 0.4f, z - 2.4f), C(s.Trim), Pat.Plain, 0.75f); Figure(m, new(0f, F + 0.8f, z - 2.4f), Stone1, 2.3f); break;
            default:   // park
                Bed(m, w, d, Grass.Lightened(0.02f)); Fence(m, w, d, true, Sprig.Darkened(0.12f)); m.Quad(new(-1.2f, F + 0.012f, z - 1f), new(1.2f, F + 0.012f, z - 1f), new(1.2f, F + 0.012f, -z), new(-1.2f, F + 0.012f, -z), C(s.Pave), s.PavePat);
                foreach (var p in TreesIn(kind, w, d)) { m.Drum(0.12f, 0.1f, 1.3f, new(p.X, F, p.Y), new("#54432F"), Pat.Bark, 6); m.Ball(new(1.15f, 1.3f, 1.15f), new(p.X, F + 2.3f, p.Y), Sprig.Darkened(m.R(0f, 0.12f)), Pat.Plain, false, 8, 5, 0.05f); }
                foreach (float k in new[] { -1f, 1f }) { m.Box(new(0.5f, 0.45f, 2.2f), new(k * 2.1f, F + 0.23f, 0f), C(s.Trim), Pat.Plain, 0.8f); for (float v = -z + 2.4f; v < z - 2f; v += 1.3f) Tuft(m, new(k * 1.8f, F, v), 0.22f, 0.45f, Blooms[(int)m.R(0f, 2.99f)]); } break;
        }
    }
    static void Ring(Mason m, Vector3 mid, float x, float step, Color a, Color b) { for (float u = -x; u <= x; u += step) m.Box(new(0.05f, 0.05f, 0.9f), mid + new Vector3(u + 0.12f, 0.95f, -0.2f), b, Pat.Boards, rot: new(-0.1f, 0.05f, 0f)); }
    /// <summary>A low bank round an oval, its crest a little above the ground.</summary>
    static void Bank(Mason m, float x, float z, float high, float lift, Color c)
    {
        const int n = 16; Vector3 P(int i, float k, float y) { float a = i * Mathf.Tau / n; return new(Mathf.Cos(a) * x * k, FieldY + lift + y, Mathf.Sin(a) * z * k); }
        for (int i = 0; i < n; i++) { m.Quad(P(i + 1, 1.12f, 0f), P(i, 1.12f, 0f), P(i, 1f, high), P(i + 1, 1f, high), c, Pat.Earth, 0.8f, 1.05f); m.Quad(P(i + 1, 1f, high), P(i, 1f, high), P(i, 0.9f, 0.01f), P(i + 1, 0.9f, 0.01f), c.Darkened(0.1f), Pat.Earth, 1f, 0.7f); }
    }
    static void Scatter(Mason m, float x, float z, int n, float r, Color c) { for (int i = 0; i < n; i++) Tuft(m, new(m.R(-x, x), FieldY, m.R(-z, z)), r, m.R(0.3f, 0.62f), c.Darkened(m.R(0f, 0.15f))); }

    /// <summary>Where a plot's upright things stand (trees, ricks, stacks, heaps), in its own frame; the collision reads the same list.</summary>
    public static System.Collections.Generic.List<Vector2> TreesIn(string kind, float w, float d)
    {
        var all = new System.Collections.Generic.List<Vector2>(); var (gx, gz) = kind switch { "orchard" => (6.5f, 6.5f), "trees" => (7.5f, 7f), "rick" => (9f, 9f), "bricks" => (5.4f, 5f), "slag" => (9.5f, 10f), "timber" => (8f, 5f), "park" => (7f, 9f), "meadow" => (20f, 20f), _ => (0f, 0f) };
        if (gx == 0f) return all; int nx = Mathf.Max(1, Mathf.FloorToInt((w - 3f) / gx)), nz = Mathf.Max(1, Mathf.FloorToInt((d - (kind is "bricks" or "slag" ? 7f : 3f)) / gz)); float off = kind is "bricks" or "slag" ? 1.8f : 0f;
        for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++) { float u = (i - (nx - 1) * 0.5f) * gx, v = (j - (nz - 1) * 0.5f) * gz + off; if (kind is "meadow") { u += w * 0.22f; v += d * 0.18f; } if (kind is "park" && Mathf.Abs(u) < 2.6f) continue; all.Add(new(u, v)); }
        return all;
    }
    /// <summary>Is this kind walled round (hedge or rail), with one way in on its near side?</summary>
    public static bool Fenced(string kind) => kind is "pasture" or "graves" or "park";
    /// <summary>What blocks a body at an upright thing: radius and height.</summary>
    public static (float r, float h) Bulk(string kind) => kind switch { "orchard" or "park" => (0.25f, 2.4f), "trees" or "meadow" => (0.32f, 3f), "rick" => (2f, 3f), "slag" => (1.7f, 1.2f), "bricks" => (0f, 1.4f), "timber" => (0f, 1.6f), _ => (0f, 0f) };

    /// <summary>A trodden way over the fields.</summary>
    public static void FieldPath(Mason m, Vector2 a, Vector2 b, float half, float y)
    {
        var side = (b - a).Normalized().Orthogonal() * half; var c = new Color("#7A6748").Darkened(m.R(0f, 0.07f)); Vector3 P(Vector2 p) => new(p.X, y, p.Y); var up = (P(b) - P(a)).Cross(P(a + side) - P(a)).Y;
        if (up > 0f) m.Quad(P(a - side), P(b - side), P(b + side), P(a + side), c, Pat.Earth); else m.Quad(P(a + side), P(b + side), P(b - side), P(a - side), c, Pat.Earth);
    }
}
