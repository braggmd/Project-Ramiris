using System;
using Godot;

namespace Remiris.Art;

/// <summary>[DRAFT - Claude] 12/31. The side streets' own pieces: walled yards with what the household keeps there, lane paving, and
/// the small squares with something in the middle that people come for. Looks only; Levels/SideStreets.cs has the collision.</summary>
public static partial class BlockLook
{
    public const float YardWall = 1.45f, YardGate = 2.4f, YardThick = 0.34f;

    /// <summary>A yard, feet at y 0, the gate toward +Z.</summary>
    public static void Yard(Mason m, Style s, string kind, float w, float d)
    {
        var low = C(s.Low); var trim = C(s.Trim); var stone = low.Lightened(0.06f); float x = w * 0.5f, z = d * 0.5f, h = YardWall, t = YardThick;
        m.Quad(new(-x, 0.215f, z), new(x, 0.215f, z), new(x, 0.215f, -z), new(-x, 0.215f, -z), C(s.Earth), Pat.Earth);
        void Wall(float ax, float az, float lx, float lz) { m.Box(new(lx, h, lz), new(ax, h * 0.5f, az), stone, s.LowPat, 0.65f, 1f); m.Box(new(lx + 0.14f, 0.13f, lz + 0.14f), new(ax, h + 0.05f, az), trim.Lerp(stone, 0.5f), Pat.Plain, 0.8f); }
        Wall(0f, -z + t * 0.5f, w, t); foreach (float k in new[] { -1f, 1f }) { Wall(k * (x - t * 0.5f), 0f, t, d - t * 2f); float side = x - YardGate * 0.5f; Wall(k * (YardGate * 0.5f + side * 0.5f), z - t * 0.5f, side, t); }
        foreach (float k in new[] { -1f, 1f }) { m.Box(new(0.46f, 2.1f, 0.46f), new(k * (YardGate * 0.5f + 0.2f), 1.05f, z - t * 0.5f), stone.Darkened(0.08f), Pat.Ashlar, 0.7f); m.Box(new(0.6f, 0.14f, 0.6f), new(k * (YardGate * 0.5f + 0.2f), 2.16f, z - t * 0.5f), trim); }
        // the gate stands open against the wall inside
        m.Frame(new(-YardGate * 0.5f, 0f, z - t), Mathf.Pi * 0.5f + 0.2f, () => { m.Box(new(1.15f, 1.35f, 0.07f), new(0.6f, 0.95f, 0f), C("#5A4630"), Pat.Planks); m.Box(new(1.15f, 0.1f, 0.1f), new(0.6f, 1.3f, 0.02f), Iron, Pat.Metal); });
        float b = -z + t;   // the back wall's inner face
        switch (kind)
        {
            case "washing":
                foreach (float q in new[] { -0.15f, 0.22f }) { foreach (float k in new[] { -1f, 1f }) m.Drum(0.07f, 0.06f, 2.3f, new(k * (x - 1.2f), 0.2f, d * q), C("#5A4630"), Pat.Boards, 5); m.Box(new(w - 2.4f, 0.03f, 0.03f), new(0f, 2.4f, d * q), RopeCol); for (float u = -x + 1.8f; u < x - 1.9f; u += 1.3f) { float l = m.R(0.7f, 1.2f); m.Box(new(m.R(0.7f, 1.1f), l, 0.04f), new(u, 2.38f - l * 0.5f, d * q), m.Chance(0.4f) ? C(s.Accent).Lightened(0.15f) : C("#D6CDB6"), Pat.Plaster); } }
                break;
            case "barrels" or "ore" or "timber":
                for (int i = 0; i < 7; i++)
                {
                    float u = -x + 1.3f + i * (w - 2.6f) / 6f;
                    if (kind == "barrels") { m.Drum(0.42f, 0.5f, 0.5f, new(u, 0.2f, b + 0.8f), C("#6A4C30"), Pat.Planks, 9); m.Drum(0.5f, 0.42f, 0.5f, new(u, 0.7f, b + 0.8f), C("#6A4C30"), Pat.Planks, 9); if (i % 3 == 0) m.Drum(0.42f, 0.46f, 0.9f, new(u + 0.4f, 1.2f, b + 0.8f), C("#7A5636"), Pat.Planks, 9); }
                    else if (kind == "ore") { m.Round(new(0.75f, m.R(0.5f, 0.95f), 0.7f), new(u, 0.4f, b + 1f), C("#4A4648"), Pat.Earth, 7, 5, 0.25f); if (i % 2 == 0) m.Lamp(new(0.14f, 0.5f, 0.14f), new(u + 0.2f, 1f, b + 1.3f), C(s.Accent).Darkened(0.3f), new(0.4f, 0.78f, 0.2f)); }
                    else if (i < 3) for (int j = 0; j < 4 - i; j++) m.Box(new(w - 2.6f - i * 0.5f, 0.3f, 0.34f), new(0f, 0.35f + i * 0.31f, b + 0.55f + j * 0.4f + i * 0.2f), C("#8A6A44").Darkened(m.R(0f, 0.2f)), Pat.Boards);
                }
                break;
            case "hens" or "hives":
                for (int i = 0; i < 3; i++)
                {
                    float u = (i - 1) * w * 0.27f;
                    if (kind == "hives") { m.Box(new(0.8f, 0.5f, 0.8f), new(u, 0.45f, b + 1f), C("#6A5236"), Pat.Boards); for (int j = 0; j < 4; j++) m.Drum(0.46f - j * 0.09f, 0.42f - j * 0.1f, 0.22f, new(u, 0.7f + j * 0.21f, b + 1f), C("#C39A54"), Pat.Thatch, 9); }
                    else { m.Box(new(1.6f, 0.9f, 1.2f), new(u, 0.85f, b + 0.9f), C("#7A5E3C"), Pat.Boards); m.Slope(new(u - 0.95f, 1.3f, b + 1.7f), new(u + 0.95f, 1.3f, b + 1.7f), new(u + 0.95f, 1.75f, b + 0.2f), new(u - 0.95f, 1.75f, b + 0.2f), C(s.RoofCol), s.RoofPat, 3); m.Box(new(0.5f, 0.06f, 1.1f), new(u, 0.5f, b + 2f), C("#5A4630"), Pat.Boards, 1f, 1f, new(0.5f, 0f, 0f)); }
                }
                break;
            case "awning" or "pots" or "presses" or "carts" or "straw":
                foreach (float k in new[] { -1f, 1f }) m.Drum(0.08f, 0.07f, 2.4f, new(k * (x - 1f), 0.2f, b + 2.8f), C("#5A4630"), Pat.Boards, 5);
                m.Slope(new(-x + 0.6f, 2.5f, b + 3.1f), new(x - 0.6f, 2.5f, b + 3.1f), new(x - 0.6f, 3f, b + 0.1f), new(-x + 0.6f, 3f, b + 0.1f), kind is "awning" or "pots" ? C(s.Accent) : C(s.RoofCol), kind is "awning" or "pots" ? Pat.Plaster : s.RoofPat, 3);
                for (int i = 0; i < 5; i++)
                {
                    float u = -x + 1.6f + i * (w - 3.2f) / 4f;
                    if (kind == "straw") m.Round(new(0.8f, 0.6f, 0.7f), new(u, 0.6f, b + 1f), C("#C2A052"), Pat.Thatch, 8, 5, 0.12f);
                    else if (kind == "carts") { if (i % 2 == 0) { m.Box(new(1.5f, 0.35f, 2.2f), new(u, 0.95f, b + 1.4f), C("#7A5E3C"), Pat.Boards); foreach (float k in new[] { -1f, 1f }) m.Frame(new(u + k * 0.85f, 0.75f, b + 1.4f), 0f, () => m.Ball(new(0.06f, 0.55f, 0.55f), Vector3.Zero, C("#4A3826"), Pat.Boards, sides: 10, rings: 6)); } }
                    else if (kind == "presses") { m.Box(new(0.9f, 0.9f, 0.9f), new(u, 0.65f, b + 1f), C("#4E4450"), Pat.Boards); m.Drum(0.09f, 0.09f, 1f, new(u, 1.1f, b + 1f), Iron, Pat.Metal, 6); m.Box(new(0.8f, 0.05f, 0.7f), new(u, 1.13f, b + 1f), C("#E4DCC6")); }
                    else { m.Drum(0.2f, 0.42f, 0.5f, new(u, 0.2f, b + 0.9f), C("#A3603A").Darkened(m.R(0f, 0.25f)), Pat.Plaster, 9); m.Drum(0.42f, 0.18f, 0.45f, new(u, 0.7f, b + 0.9f), C("#A3603A"), Pat.Plaster, 9); }
                }
                break;
            case "statue": m.Box(new(1.7f, 0.9f, 1.7f), new(0f, 0.65f, -0.8f), C(s.Trim), Pat.Plain, 0.75f); Figure(m, new(0f, 1.1f, -0.8f), C(s.Trim).Darkened(0.08f), 2.2f); Beds(m, x, b, 2); break;
            default: Beds(m, x, b, kind == "beds" ? 3 : 2, kind == "herbs"); break;
        }
    }

    static void Beds(Mason m, float x, float b, int rows, bool herbs = false)
    {
        for (int r = 0; r < rows; r++)
        {
            float z = b + 1f + r * 2.1f; m.Box(new(x * 2f - 2.2f, 0.4f, 1.1f), new(0f, 0.35f, z), C("#4A3826"), Pat.Earth);
            for (float u = -x + 1.5f; u < x - 1.4f; u += 0.62f) m.Ball(new(m.R(0.22f, 0.34f), herbs ? 0.24f : m.R(0.25f, 0.5f), 0.3f), new(u, 0.72f, z + m.R(-0.2f, 0.2f)), herbs && m.Chance(0.3f) ? C("#8C7BB0") : m.Chance(0.16f) ? Blooms[(int)m.R(0f, 2.99f)] : Leaf.Lerp(C("#6E8A46"), m.R(0f, 0.7f)), Pat.Earth, sides: 5, rings: 4, rough: 0.2f);
        }
    }

    static void Figure(Mason m, Vector3 at, Color c, float h)
    {   // someone in a long coat, hands on a sword's hilt
        float k = h / 2.2f;
        m.Frame(at, 0f, () => { m.Drum(0.48f * k, 0.3f * k, 1.3f * k, Vector3.Zero, c, Pat.Plain, 9); m.Drum(0.32f * k, 0.36f * k, 0.45f * k, new(0f, 1.3f * k, 0f), c, Pat.Plain, 9); m.Round(new(0.16f * k, 0.2f * k, 0.17f * k), new(0f, 1.98f * k, 0f), c, Pat.Plain, 9, 6);
            foreach (float s in new[] { -1f, 1f }) m.Limb(new Vector3[] { new(s * 0.36f * k, 1.68f * k, 0f), new(s * 0.42f * k, 1.35f * k, 0.12f * k), new(s * 0.05f, 1.15f * k, 0.4f * k) }, 0.1f * k, 0.07f * k, c, Pat.Plain, 6); m.Box(new(0.09f * k, 1.15f * k, 0.05f), new(0f, 0.58f * k, 0.44f * k), c.Darkened(0.1f)); m.Box(new(0.36f * k, 0.06f, 0.07f), new(0f, 1.1f * k, 0.44f * k), c); });
    }

    /// <summary>A stretch of lane from a to b, laid on the ground in the frame given, worn at its edges.</summary>
    public static void Lane(Mason m, Style s, Vector3 a, Vector3 b, float half)
    {
        var way = (b - a) with { Y = 0f }; float len = way.Length(); way /= len; var side = way.Cross(Vector3.Up); var pave = C(s.Pave); var earth = C(s.Earth); int n = Mathf.Max(1, Mathf.CeilToInt(len / 4f));
        for (int i = 0; i < n; i++)
        {
            Vector3 p = a + way * (len * i / n), q = a + way * (len * (i + 1) / n); float k = m.R(0f, 0.08f);
            m.Quad(p - side * half * 0.8f, p + side * half * 0.8f, q + side * half * 0.8f, q - side * half * 0.8f, pave.Darkened(k), s.PavePat);
            foreach (float e in new[] { -1f, 1f })
            {   // the trodden edge, dropped a finger under the paving
                Vector3 i0 = p + side * e * half * 0.78f + Vector3.Down * 0.01f, i1 = q + side * e * half * 0.78f + Vector3.Down * 0.01f, o0 = p + side * e * (half + 0.9f) + Vector3.Down * 0.02f, o1 = q + side * e * (half + 0.9f) + Vector3.Down * 0.02f;
                if (e > 0f) m.Quad(i0, o0, o1, i1, earth.Darkened(k), Pat.Earth); else m.Quad(o0, i0, i1, o1, earth.Darkened(k), Pat.Earth);
            }
        }
    }

    /// <summary>A small square, its middle at the frame's origin. <paramref name="stage"/> is the district's (0 nobody has come back
    /// yet, 3 every dead house is lived in): the middle works again, lamps are lit, seats and tubs come out, a stall opens.</summary>
    public static void Square(Mason m, Style s, string kind, float r, int stage)
    {
        var pave = C(s.Pave); var trim = C(s.Trim); var low = C(s.Low); var stone = low.Lightened(0.08f); const int n = 24; bool alive = stage >= 1;
        Vector3 On(float a, float q, float y) => new(Mathf.Cos(a) * q, y, Mathf.Sin(a) * q);
        for (int i = 0; i < n; i++)
        {
            float a0 = i * Mathf.Tau / n, a1 = (i + 1) * Mathf.Tau / n;
            m.Tri(new(0f, 0.232f, 0f), On(a1, r * 0.62f, 0.232f), On(a0, r * 0.62f, 0.232f), pave.Lightened(0.05f), s.PavePat);
            m.Quad(On(a0, r * 0.62f, 0.23f), On(a1, r * 0.62f, 0.23f), On(a1, r * 0.68f, 0.23f), On(a0, r * 0.68f, 0.23f), C(s.Accent).Lerp(pave, alive ? 0.45f : 0.8f), Pat.Plain);
            m.Quad(On(a0, r * 0.68f, 0.23f), On(a1, r * 0.68f, 0.23f), On(a1, r, 0.23f), On(a0, r, 0.23f), pave.Darkened(0.05f), s.PavePat);
        }
        var water = alive ? C("#4E8792") : C("#2C2A2E");
        switch (kind)
        {
            case "well" or "oven" or "trough" or "fountain":
                if (kind == "well")
                {
                    m.Drum(1.25f, 1.2f, 0.95f, new(0f, 0.2f, 0f), stone, s.LowPat, 12, 0.7f); m.Drum(0.95f, 0.95f, 0.02f, new(0f, 1.14f, 0f), water, alive ? Pat.Glass : Pat.Earth, 12);
                    foreach (float k in new[] { -1f, 1f }) m.Box(new(0.18f, 2.5f, 0.18f), new(k * 1.1f, 1.4f, 0f), C("#5A4630"), Pat.Boards);
                    m.Drum(0.12f, 0.12f, 2.2f, new(-1.1f, 2.1f, 0f), C("#5A4630")); m.Box(new(2.2f, 0.18f, 0.18f), new(0f, 2.2f, 0f), C("#6A5236"), Pat.Boards);
                    foreach (float k in new[] { -1f, 1f }) m.Slope(k > 0f ? new(-1.6f, 2.6f, 1f) : new(1.6f, 2.6f, -1f), k > 0f ? new(1.6f, 2.6f, 1f) : new(-1.6f, 2.6f, -1f), k > 0f ? new(1.6f, 3.4f, 0f) : new(-1.6f, 3.4f, 0f), k > 0f ? new(-1.6f, 3.4f, 0f) : new(1.6f, 3.4f, 0f), C(s.RoofCol), s.RoofPat, 4);
                    if (alive) { m.Drum(0.03f, 0.03f, 0.7f, new(0f, 1.5f, 0f), RopeCol); m.Drum(0.18f, 0.23f, 0.3f, new(0f, 1.25f, 0f), C("#6A4C30"), Pat.Planks, 8); }
                }
                else if (kind == "fountain")
                {
                    m.Drum(2.3f, 2.3f, 0.7f, new(0f, 0.2f, 0f), trim.Darkened(0.06f), Pat.Ashlar, 14, 0.75f); m.Drum(2f, 2f, 0.02f, new(0f, 0.88f, 0f), water, alive ? Pat.Glass : Pat.Earth, 14); m.Drum(0.4f, 0.26f, 1.5f, new(0f, 0.8f, 0f), trim, Pat.Plain, 9); m.Drum(0.4f, 1.05f, 0.3f, new(0f, 2.2f, 0f), trim, Pat.Plain, 12);
                    if (alive) for (int i = 0; i < 6; i++) { float a = i * Mathf.Tau / 6f; m.Limb(new[] { On(a, 0.9f, 2.45f), On(a, 1.25f, 2.2f), On(a, 1.4f, 0.9f) }, 0.05f, 0.09f, C("#A9CDD2"), Pat.Glass, 5); }
                }
                else if (kind == "trough") { m.Box(new(3.6f, 0.75f, 1.2f), new(0f, 0.55f, 0f), stone, Pat.Ashlar, 0.7f); m.Box(new(3.2f, 0.02f, 0.85f), new(0f, 0.94f, 0f), water, alive ? Pat.Glass : Pat.Earth); m.Box(new(0.5f, 1.9f, 0.5f), new(-2f, 1.1f, 0f), stone.Darkened(0.05f), Pat.Ashlar); m.Limb(new Vector3[] { new(-1.8f, 1.6f, 0f), new(-1.35f, 1.6f, 0f), new(-1.25f, 1.45f, 0f) }, 0.06f, 0.06f, Iron, Pat.Metal, 6); }
                else { m.Round(new(1.7f, 1.5f, 1.6f), new(0f, 0.9f, 0f), C("#B98B58"), Pat.Plaster, 14, 8); m.Box(new(1.2f, 0.9f, 0.5f), new(0f, 0.95f, 1.4f), C("#8C5A38"), Pat.Brick); m.Box(new(0.8f, 0.55f, 0.1f), new(0f, 0.98f, 1.64f), Char); if (alive) m.Lamp(new(0.5f, 0.2f, 0.06f), new(0f, 0.85f, 1.7f), C("#FF9A3C")); }
                break;
            case "tree" or "beds":
                m.Drum(kind == "tree" ? 1.7f : 3f, kind == "tree" ? 1.7f : 3f, 0.5f, new(0f, 0.2f, 0f), stone, Pat.Ashlar, 14, 0.75f); m.Drum(kind == "tree" ? 1.4f : 2.7f, kind == "tree" ? 1.4f : 2.7f, 0.03f, new(0f, 0.69f, 0f), C("#4A3826"), Pat.Earth, 14);
                if (kind == "tree")
                {
                    m.Limb(new Vector3[] { new(0f, 0.6f, 0f), new(0.15f, 2f, 0.1f), new(-0.1f, 3.6f, 0f) }, 0.42f, 0.26f, C("#4E3B28"), Pat.Bark, 9);
                    for (int i = 0; i < 5; i++) { float a = i * Mathf.Tau / 5f + 0.4f; m.Limb(new[] { new Vector3(-0.05f, 3f + i * 0.15f, 0f), On(a, 1.1f, 4.2f), On(a, 2.1f, 5.1f) }, 0.17f, 0.05f, C("#4E3B28"), Pat.Bark, 6); if (alive) m.Round(new(1.5f, 1.1f, 1.5f), On(a, 1.7f, 5.4f), Leaf.Lerp(C("#7E9A4A"), m.R(0f, 0.6f)), Pat.Earth, 9, 6, 0.22f); }
                    if (alive) m.Round(new(1.7f, 1.3f, 1.7f), new(0f, 6.2f, 0f), Leaf.Lerp(C("#7E9A4A"), 0.4f), Pat.Earth, 9, 6, 0.22f);
                }
                else for (int i = 0; i < 26; i++) { float a = m.R(0f, Mathf.Tau), q = Mathf.Sqrt(m.R(0f, 1f)) * 2.4f; m.Ball(new(0.3f, alive ? m.R(0.3f, 0.6f) : 0.16f, 0.3f), On(a, q, 0.85f), alive ? i % 4 == 0 ? Blooms[i % 3] : Leaf.Lerp(C("#6E8A46"), m.R(0f, 0.8f)) : C("#5A4C38"), Pat.Earth, sides: 5, rings: 4, rough: 0.2f); }
                break;
            case "statue": m.Box(new(2.4f, 0.4f, 2.4f), new(0f, 0.4f, 0f), stone, Pat.Ashlar); m.Box(new(1.6f, 1.3f, 1.6f), new(0f, 1.2f, 0f), trim, Pat.Ashlar, 0.8f); Figure(m, new(0f, 1.85f, 0f), trim.Darkened(0.1f), 3f); break;
            case "clock":
                m.Box(new(1.5f, 0.5f, 1.5f), new(0f, 0.45f, 0f), stone, Pat.Ashlar); m.Box(new(0.9f, 5f, 0.9f), new(0f, 3f, 0f), trim, Pat.Ashlar, 0.8f); m.Box(new(1.5f, 1.4f, 1.5f), new(0f, 6f, 0f), stone, Pat.Ashlar);
                for (int q = 0; q < 4; q++) m.Frame(new Vector3(0f, 6f, 0f), q * Mathf.Pi * 0.5f, () => { if (alive) m.Lamp(new(1f, 1f, 0.05f), new(0f, 0f, 0.76f), C("#FFE2A0")); else m.Box(new(1f, 1f, 0.05f), new(0f, 0f, 0.76f), C("#6A6460")); m.Box(new(0.06f, 0.42f, 0.04f), new(0f, 0.17f, 0.8f), Iron); m.Box(new(0.32f, 0.06f, 0.04f), new(0.13f, 0f, 0.8f), Iron); });
                m.Drum(1.15f, 0.05f, 1.1f, new(0f, 6.7f, 0f), C(s.RoofCol), s.RoofPat, 4); break;
            case "board":
                foreach (float k in new[] { -1f, 1f }) m.Box(new(0.2f, 2.8f, 0.2f), new(k * 1.5f, 1.5f, 0f), C("#4A3826"), Pat.Boards); m.Box(new(3f, 1.6f, 0.14f), new(0f, 1.9f, 0f), C("#6A5236"), Pat.Boards);
                for (int i = 0; i < (alive ? 9 : 3); i++) foreach (float k in new[] { -1f, 1f }) m.Box(new(m.R(0.3f, 0.5f), m.R(0.35f, 0.55f), 0.02f), new(m.R(-1.2f, 1.2f), m.R(1.4f, 2.4f), k * 0.085f), C("#E4DCC6").Darkened(m.R(0f, 0.15f)), Pat.Plain, 1f, 1f, new(0f, 0f, m.R(-0.12f, 0.12f)));
                m.Slope(new(-1.9f, 2.8f, 0.7f), new(1.9f, 2.8f, 0.7f), new(1.9f, 3.3f, 0f), new(-1.9f, 3.3f, 0f), C(s.RoofCol), s.RoofPat, 3); m.Slope(new(1.9f, 2.8f, -0.7f), new(-1.9f, 2.8f, -0.7f), new(-1.9f, 3.3f, 0f), new(1.9f, 3.3f, 0f), C(s.RoofCol), s.RoofPat, 3); break;
            case "crystal":
                m.Drum(1.7f, 1.4f, 0.6f, new(0f, 0.2f, 0f), stone, Pat.Ashlar, 8);
                foreach (var (o, h, t) in new[] { (Vector3.Zero, 3.6f, 0.08f), (new Vector3(0.6f, 0f, 0.2f), 2f, -0.25f), (new Vector3(-0.55f, 0f, 0.3f), 1.7f, 0.3f) }) { var at = o + Vector3.Up * (0.7f + h * 0.5f); if (alive) m.Lamp(new(0.5f, h, 0.5f), at, C(s.Accent).Darkened(0.35f), new(0f, 0.78f, t)); else m.Box(new(0.5f, h, 0.5f), at, C("#3E4A50"), Pat.Glass, 1f, 1f, new(0f, 0.78f, t)); }
                break;
            case "crane":
                m.Box(new(2.2f, 0.7f, 2.2f), new(0f, 0.55f, 0f), stone, Pat.Ashlar); m.Box(new(0.5f, 6.4f, 0.5f), new(0f, 4f, 0f), C("#5A4630"), Pat.Boards); m.Limb(new Vector3[] { new(0f, 3.2f, 0f), new(4.4f, 7.4f, 0f) }, 0.2f, 0.16f, C("#5A4630"), Pat.Boards, 6); m.Limb(new Vector3[] { new(0f, 7f, 0f), new(4.4f, 7.4f, 0f) }, 0.05f, 0.05f, Iron, Pat.Metal, 4);
                m.Drum(0.03f, 0.03f, alive ? 3f : 5f, new(4.3f, alive ? 4.3f : 2.3f, 0f), RopeCol); m.Box(new(1.1f, 0.9f, 1.1f), new(4.3f, alive ? 3.9f : 1.9f, 0f), C("#7A5E3C"), Pat.Boards); break;
            default:   // awnings: a shaded place to sell from
                foreach (float a in new[] { 0f, 2.1f, 4.2f }) m.Frame(new Vector3(0f, 0f, 0f), a, () => { foreach (float k in new[] { -1f, 1f }) m.Drum(0.07f, 0.06f, 2.6f, new(k * 1.3f, 0.2f, 2.6f), C("#5A4630"), Pat.Boards, 5); m.Slope(new(-1.6f, 2.6f, 2.9f), new(1.6f, 2.6f, 2.9f), new(0.8f, 3.6f, 0.2f), new(-0.8f, 3.6f, 0.2f), alive ? C(s.Accent) : C(s.Accent).Lerp(C("#5A5048"), 0.7f), Pat.Plaster, 2); m.Box(new(2.2f, 0.8f, 0.7f), new(0f, 0.6f, 2.2f), C("#7A5E3C"), Pat.Boards); });
                m.Drum(0.14f, 0.1f, 3.6f, new(0f, 0.2f, 0f), C("#5A4630"), Pat.Boards, 6); break;
        }
        // round the rim, between the lanes' mouths: lamp irons always, seats and green once people are back
        for (int i = 0; i < 4; i++) m.Frame(On(i * Mathf.Pi * 0.5f + 0.5f, r * 0.74f, 0.2f), -(i * Mathf.Pi * 0.5f + 0.5f) - Mathf.Pi * 0.5f, () =>
        {
            Standard(m, s, new(1.5f, 0f, 0f), 3.4f); if (alive) m.Lamp(new(0.28f, 0.4f, 0.28f), new(1.5f, 3.75f, 0f), C(s.Light), new(0f, 0.78f, 0f)); else m.Box(new(0.28f, 0.4f, 0.28f), new(1.5f, 3.75f, 0f), Char, Pat.Glass, 1f, 1f, new(0f, 0.78f, 0f));
            m.Box(new(1.9f, 0.1f, 0.5f), new(-0.2f, 0.45f, 0f), stage >= 2 ? C("#8A6A44") : C("#5E5244"), Pat.Boards); foreach (float k in new[] { -0.75f, 0.75f }) m.Box(new(0.14f, 0.42f, 0.44f), new(k - 0.2f, 0.22f, 0f), low, Pat.Ashlar);
            if (stage >= 2) Tub(m, s, new(-1.9f, 0f, 0f));
        });
        if (stage >= 3) for (int i = 0; i < 4; i++) { Vector3 P(int k) => On(k * Mathf.Pi * 0.5f + 0.5f - 1.5f / (r * 0.74f), r * 0.74f, 3.55f); m.LampString(P(i), P(i + 1), 0.5f, 7, RopeCol, C(s.Light)); }
    }
}
