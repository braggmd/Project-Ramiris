using System;
using System.Collections.Generic;
using Godot;

namespace Remiris.Art;

/// <summary>[DRAFT - Claude] 12/31. The room behind a rebuilt house's door: the district's walls, a table laid for two, a bed, a crystal
/// warmer (no hearth, no chimney) and the corner where the person works, which is different for every trade. The frame is
/// the plot's own: 10 by 9, front toward +Z, the door in the middle of the front.</summary>
public static partial class BlockLook
{
    public const float HomeWall = 0.35f, HomeSill = 0.2f, HomeDoorH = 2.25f;
    public static float HomeDoorW(Style s) => s.Id == "veinworks" ? 1.9f : 1.35f;
    /// <summary>How high the ground floor is under its ceiling: the same sum as in <see cref="House"/>.</summary>
    public static float HomeFirst(Style s, float tall) => s.Storey + (tall - s.Floors * s.Storey) * 0.6f;
    /// <summary>Where the table stands (Use works there) and where the person sits, in the plot's frame.</summary>
    public static readonly Vector3 HomeTable = new(-1.9f, HomeSill, 0.4f), HomeSeat = new(-1.9f, HomeSill, -0.75f);

    /// <summary>The ground floor's walls with a real doorway, in place of one solid block.</summary>
    static void Hollow(Mason m, Style s, float first, Color c)
    {
        float dw = HomeDoorW(s) * 0.5f, t = HomeWall, top = HomeDoorH + HomeSill;
        void Ring(float w, float d, float h, Color col, Pat p, float th, float lo)
        {
            m.Box(new(w, h, th), new(0f, h * 0.5f, -d * 0.5f + th * 0.5f), col, p, lo);
            foreach (float k in new[] { -1f, 1f }) { m.Box(new(th, h, d - th * 2f), new(k * (w - th) * 0.5f, h * 0.5f, 0f), col, p, lo); float side = w * 0.5f - dw; m.Box(new(side, h, th), new(k * (dw + side * 0.5f), h * 0.5f, d * 0.5f - th * 0.5f), col, p, lo); }
        }
        Ring(W, D, first, c, s.LowPat, t, 0.62f); m.Box(new(dw * 2f, first - top, t), new(0f, (first + top) * 0.5f, D * 0.5f - t * 0.5f), c, s.LowPat);
        Ring(W + 0.3f, D + 0.3f, 0.7f, C(s.Low).Darkened(0.18f), Pat.Ashlar, 0.2f, 0.6f);
        m.Box(new(dw * 2f, 0.05f, 1.1f), new(0f, HomeSill + 0.015f, D * 0.5f + 0.15f), C(s.Pave).Lightened(0.08f), Pat.Plain);   // the sill, worn flush
    }

    /// <summary>The leaf by itself, its hinge at the frame's origin and the rest toward +X.</summary>
    public static void DoorLeaf(Mason m, Style s)
    {
        float w = HomeDoorW(s), h = HomeDoorH; var leaf = C(s.Accent).Lerp(C("#4A3524"), s.Id is "inkward" or "parkside" or "civic_heart" or "citadel_spine" ? 0.15f : 0.75f);
        m.Box(new(w, h, 0.08f), new(w * 0.5f, h * 0.5f, 0f), leaf, Pat.Planks, 0.7f, 1f);
        foreach (float z in new[] { -0.06f, 0.06f }) { foreach (float y in new[] { 0.55f, h - 0.35f }) m.Box(new(w * 0.9f, 0.1f, 0.04f), new(w * 0.5f, y, z), Iron); m.Ball(new(0.06f, 0.06f, 0.06f), new(w * 0.82f, h * 0.45f, z * 1.5f), C("#C39A4A"), Pat.Metal, sides: 5, rings: 3); }
    }

    /// <summary>Everything inside. Returns what a body bumps into: middle of the base and size, in the plot's frame.</summary>
    public static List<(Vector3 at, Vector3 size)> Room(Mason m, Style s, string look, bool fitted, float first)
    {
        var solid = new List<(Vector3, Vector3)>(); float x = W * 0.5f - HomeWall - 0.02f, z = D * 0.5f - HomeWall - 0.02f, f = HomeSill, top = first - 0.06f, dw = HomeDoorW(s) * 0.5f, dh = HomeDoorH + HomeSill; const float floor = HomeSill + 0.035f;   // over the yard's own ground
        var wood = C("#6B4F34"); var pale = C(s.Up[0]).Lightened(0.08f); var trim = C(s.Trim); var accent = C(s.Accent); bool stone = s.Id is "lumen_ring" or "civic_heart" or "crown_terraces" or "citadel_spine";
        // floor, ceiling with its beams, walls: panelling below, plaster above
        m.Quad(new(-x, floor, z), new(x, floor, z), new(x, floor, -z), new(-x, floor, -z), stone ? C(s.Pave).Darkened(0.05f) : wood.Lightened(0.05f), stone ? Pat.Flags : Pat.Boards);
        m.Quad(new(-dw, floor, z + HomeWall + 0.1f), new(dw, floor, z + HomeWall + 0.1f), new(dw, floor, z - 0.02f), new(-dw, floor, z - 0.02f), stone ? C(s.Pave) : wood, stone ? Pat.Flags : Pat.Boards);
        m.Quad(new(-x, top, -z), new(x, top, -z), new(x, top, z), new(-x, top, z), pale.Darkened(0.15f), Pat.Plaster);
        for (int i = 0; i < 4; i++) m.Box(new(0.22f, 0.2f, z * 2f), new(-x + x * 2f * (i + 0.5f) / 4f, top - 0.1f, 0f), stone ? trim.Darkened(0.25f) : wood.Darkened(0.2f), Pat.Boards);
        void Wall(Vector3 a, Vector3 b, float y0, float y1)
        {   // seen from the room: a to b runs left to right
            float mid = f + 1.05f;
            if (y0 < mid) m.Quad(a with { Y = y0 }, b with { Y = y0 }, b with { Y = mid }, a with { Y = mid }, stone ? pale.Darkened(0.12f) : wood.Lightened(0.08f), stone ? Pat.Ashlar : Pat.Planks, 0.75f);
            m.Quad(a with { Y = Mathf.Max(y0, mid) }, b with { Y = Mathf.Max(y0, mid) }, b with { Y = y1 }, a with { Y = y1 }, pale, Pat.Plaster);
        }
        Wall(new(-x, 0f, -z), new(x, 0f, -z), f, top); Wall(new(-x, 0f, z), new(-x, 0f, -z), f, top); Wall(new(x, 0f, -z), new(x, 0f, z), f, top);
        Wall(new(x, 0f, z), new(dw, 0f, z), f, top); Wall(new(-dw, 0f, z), new(-x, 0f, z), f, top); Wall(new(dw, 0f, z), new(-dw, 0f, z), dh, top);
        foreach (float k in new[] { -1f, 1f }) m.Box(new(0.12f, HomeDoorH, 0.08f), new(k * (dw + 0.06f), f + HomeDoorH * 0.5f, z - 0.02f), trim); m.Box(new(dw * 2f + 0.24f, 0.14f, 0.08f), new(0f, dh + 0.07f, z - 0.02f), trim);
        m.Box(new(x * 2f, 0.07f, 0.05f), new(0f, f + 1.08f, -z + 0.03f), trim, Pat.Boards); foreach (float k in new[] { -1f, 1f }) m.Box(new(0.05f, 0.07f, z * 2f), new(k * (x - 0.03f), f + 1.08f, 0f), trim, Pat.Boards);
        foreach (float a in new[] { -1f, 1f }) foreach (float b in new[] { -1f, 1f }) m.Box(new(0.34f, top - f, 0.34f), new(a * (x - 0.1f), (top + f) * 0.5f, b * (z - 0.1f)), trim, stone ? Pat.Ashlar : Pat.Boards, 0.8f);   // corner posts
        // windows from within, curtained
        foreach (var (at, yaw) in new[] { (new Vector3(-3.1f, f + 1.75f, z), Mathf.Pi), (new Vector3(3.1f, f + 1.75f, z), Mathf.Pi), (new Vector3(-x, f + 1.75f, 1.9f), Mathf.Pi * 0.5f), (new Vector3(x, f + 1.75f, 1.2f), -Mathf.Pi * 0.5f) }) m.Frame(at, yaw, () =>
        {
            m.Box(new(1.1f, 1.15f, 0.05f), Vector3.Zero, C("#8FA3B0"), Pat.Glass); foreach (float k in new[] { -1f, 1f }) m.Box(new(0.09f, 1.3f, 0.1f), new(k * 0.58f, 0f, 0.03f), trim); foreach (float k in new[] { -0.62f, 0f, 0.62f }) m.Box(new(1.2f, 0.08f, 0.1f), new(0f, k, 0.03f), trim); m.Box(new(0.05f, 1.2f, 0.07f), new(0f, 0f, 0.03f), trim);
            foreach (float k in new[] { -1f, 1f }) for (int i = 0; i < 3; i++) m.Box(new(0.1f, 1.45f, 0.07f), new(k * (0.55f + i * 0.09f), -0.03f, 0.1f + i % 2 * 0.03f), accent.Lerp(C("#C9B89A"), 0.35f), Pat.Plaster, 0.85f); m.Box(new(1.7f, 0.05f, 0.05f), new(0f, 0.72f, 0.12f), Iron);
        });
        void Bump(Vector3 at, Vector3 size) => solid.Add((at with { Y = f }, size));
        // the table, laid for two, on its rug
        var t = HomeTable; m.Box(new(3.2f, 0.02f, 2.9f), t + new Vector3(0f, 0.045f, 0f), accent.Darkened(0.2f), Pat.Plaster); m.Box(new(2.7f, 0.02f, 2.4f), t + new Vector3(0f, 0.052f, 0f), C("#B7A27C"), Pat.Plaster); m.Box(new(1.7f, 0.02f, 1.4f), t + new Vector3(0f, 0.059f, 0f), accent.Darkened(0.05f), Pat.Plaster);
        m.Box(new(1.7f, 0.08f, 0.95f), t + new Vector3(0f, 0.76f, 0f), wood.Lightened(0.12f), Pat.Boards); foreach (float a in new[] { -1f, 1f }) foreach (float b in new[] { -1f, 1f }) m.Box(new(0.1f, 0.74f, 0.1f), t + new Vector3(a * 0.72f, 0.37f, b * 0.36f), wood, Pat.Boards); Bump(t, new(1.7f, 0.8f, 0.95f));
        foreach (float k in new[] { -1f, 1f }) { m.Drum(0.22f, 0.24f, 0.07f, t + new Vector3(0f, 0.43f, k * 0.92f), wood, Pat.Boards, 10); for (int i = 0; i < 3; i++) { float a = i * Mathf.Tau / 3f; m.Drum(0.035f, 0.03f, 0.43f, t + new Vector3(Mathf.Cos(a) * 0.15f, 0f, k * 0.92f + Mathf.Sin(a) * 0.15f), wood, Pat.Boards, 5); } }
        foreach (float k in new[] { -1f, 1f }) { m.Drum(0.09f, 0.15f, 0.08f, t + new Vector3(0.1f, 0.8f, k * 0.26f), C("#B98B58"), Pat.Plaster, 10); m.Drum(0.13f, 0.13f, 0.01f, t + new Vector3(0.1f, 0.865f, k * 0.26f), C("#8A4A2C"), Pat.Earth, 10); m.Drum(0.045f, 0.05f, 0.12f, t + new Vector3(-0.2f, 0.8f, k * 0.3f), C("#8F9298"), Pat.Metal, 8); }
        m.Round(new(0.2f, 0.11f, 0.12f), t + new Vector3(-0.5f, 0.87f, 0.05f), C("#B07A3E"), Pat.Plaster, 9, 5); m.Drum(0.1f, 0.07f, 0.24f, t + new Vector3(0.55f, 0.8f, -0.1f), C("#6E7F86"), Pat.Plaster, 9);
        Candle(m, t + new Vector3(0.55f, 0.8f, 0.2f));
        // the bed, a chest at its foot
        var bed = new Vector3(3.55f, f, -2.75f); m.Box(new(1.3f, 0.35f, 2.2f), bed + Vector3.Up * 0.25f, wood, Pat.Boards); m.Box(new(1.2f, 0.18f, 2.1f), bed + Vector3.Up * 0.5f, C("#D9CFB8"), Pat.Plaster); m.Box(new(1.26f, 0.12f, 1.45f), bed + new Vector3(0f, 0.6f, 0.36f), accent.Lerp(C("#8C7A60"), 0.3f), Pat.Plaster); m.Box(new(1.27f, 0.13f, 0.2f), bed + new Vector3(0f, 0.605f, -0.3f), C("#E2D8C0"), Pat.Plaster);
        m.Round(new(0.42f, 0.11f, 0.22f), bed + new Vector3(0f, 0.68f, -0.75f), C("#E8E0CC"), Pat.Plaster, 9, 5); m.Box(new(1.35f, 1.1f, 0.1f), bed + new Vector3(0f, 0.55f, -1.12f), wood, Pat.Planks); Bump(bed, new(1.35f, 0.65f, 2.3f));
        m.Box(new(1.1f, 0.45f, 0.55f), bed + new Vector3(0f, 0.225f, 1.55f), wood.Darkened(0.15f), Pat.Planks); m.Box(new(1.14f, 0.12f, 0.59f), bed + new Vector3(0f, 0.5f, 1.55f), wood, Pat.Boards); foreach (float k in new[] { -0.4f, 0.4f }) m.Box(new(0.06f, 0.56f, 0.6f), bed + new Vector3(k, 0.28f, 1.55f), Iron, Pat.Metal); Bump(bed + new Vector3(0f, 0f, 1.55f), new(1.1f, 0.55f, 0.6f));
        // warmth: a crystal in an iron basket
        var w = new Vector3(1.55f, f, -z + 0.55f); m.Drum(0.42f, 0.42f, 0.12f, w, stone ? trim : C(s.Low), Pat.Ashlar, 10); for (int i = 0; i < 8; i++) { float a = i * Mathf.Tau / 8f; m.Limb(new[] { w + new Vector3(Mathf.Cos(a) * 0.24f, 0.12f, Mathf.Sin(a) * 0.24f), w + new Vector3(Mathf.Cos(a) * 0.34f, 0.7f, Mathf.Sin(a) * 0.34f) }, 0.022f, 0.022f, Iron, Pat.Metal, 4); }
        m.Lamp(new(0.24f, 0.5f, 0.24f), w + Vector3.Up * 0.45f, C("#FF9A4A"), new(0f, 0.6f, 0.1f)); m.Lamp(new(0.16f, 0.34f, 0.16f), w + new Vector3(0.14f, 0.34f, 0.1f), C("#FFB56A"), new(0f, 0.2f, -0.35f)); Bump(w, new(0.8f, 0.75f, 0.8f));
        // a shelf over the back wall with the crockery, and a lamp from the beam
        for (int r = 0; r < 2; r++) { float y = f + 1.45f + r * 0.5f; m.Box(new(1.9f, 0.05f, 0.3f), new(-0.4f, y, -z + 0.16f), wood.Lightened(0.1f), Pat.Boards); for (int i = 0; i < 6; i++) { var at = new Vector3(-1.2f + i * 0.32f, y + 0.025f, -z + 0.17f); if (m.Chance(0.5f)) m.Drum(0.08f, 0.06f, m.R(0.14f, 0.26f), at, m.Chance(0.5f) ? C("#A3603A") : C("#7E8E92"), Pat.Plaster, 8); else m.Drum(0.05f, 0.1f, 0.08f, at, C("#D8CDB4"), Pat.Plaster, 9); } }
        m.Drum(0.015f, 0.015f, top - (f + 2.35f), new(0f, f + 2.35f, 0.3f), RopeCol, Pat.Plain, 4); m.Drum(0.2f, 0.05f, 0.14f, new(0f, f + 2.24f, 0.3f), Iron, Pat.Metal, 8); m.Lamp(new(0.16f, 0.16f, 0.16f), new(0f, f + 2.18f, 0.3f), C(s.Light), new(0f, 0.6f, 0f));
        // the working corner, along the left wall
        m.Frame(new(-x + 0.5f, f, -2.35f), Mathf.Pi * 0.5f, () => Work(m, s, look, fitted)); Bump(new(-x + 0.5f, f, -2.35f), new(0.95f, 1f, 2.7f));
        if (fitted)
        {   // the trade is running: stock along the right wall, something on the wall to be proud of
            for (int i = 0; i < 3; i++) m.Round(new(0.3f, 0.36f, 0.28f), new(x - 0.4f, f + 0.32f, 2.2f + i * 0.62f - 0.4f), C("#B7A074").Darkened(m.R(0f, 0.12f)), Pat.Plaster, 8, 6, 0.1f); Bump(new(x - 0.4f, f, 2.4f), new(0.65f, 0.7f, 1.9f));
            m.Box(new(0.05f, 1f, 1.5f), new(x - 0.03f, f + 1.9f, -0.75f), accent, Pat.Plaster); m.Box(new(0.06f, 0.08f, 1.7f), new(x - 0.04f, f + 2.42f, -0.75f), wood); foreach (float k in new[] { -0.4f, 0f, 0.4f }) m.Box(new(0.06f, 0.5f, 0.12f), new(x - 0.04f, f + 1.9f, -0.75f + k), C(s.Light).Darkened(0.2f), Pat.Plaster);
        }
        return solid;
    }

    static void Candle(Mason m, Vector3 at) { m.Drum(0.07f, 0.07f, 0.02f, at, C("#C39A4A"), Pat.Metal, 8); m.Drum(0.035f, 0.032f, 0.16f, at, C("#EFE6CC"), Pat.Plain, 7); m.Lamp(new(0.025f, 0.07f, 0.025f), at + Vector3.Up * 0.2f, C("#FFD07A"), new(0f, 0.7f, 0f)); }

    /// <summary>The bench and what lies on it: its back toward -Z, 2.6 wide, the room toward +Z.</summary>
    static void Work(Mason m, Style s, string look, bool fitted)
    {
        var wood = C("#7A5C3C"); const float y = 0.92f; int n = fitted ? 6 : 3; float U(int i, int of) => -1.1f + 2.2f * (of < 2 ? 0.5f : i / (of - 1f)); var clay = C("#A3603A"); var linen = C("#D9CFB8"); var brass = C("#C39A4A"); var stone = C("#9B988E");
        void Bench() { m.Box(new(2.6f, 0.09f, 0.8f), new(0f, y - 0.045f, 0f), wood.Lightened(0.08f), Pat.Boards); foreach (float a in new[] { -1f, 1f }) m.Box(new(0.12f, y - 0.09f, 0.7f), new(a * 1.15f, (y - 0.09f) * 0.5f, 0f), wood, Pat.Boards); m.Box(new(2.3f, 0.05f, 0.6f), new(0f, 0.3f, 0f), wood, Pat.Boards); }
        void Pegs(Action<float> hang) { m.Box(new(2.4f, 0.12f, 0.06f), new(0f, 1.95f, -0.42f), wood, Pat.Boards); for (int i = 0; i < n; i++) hang(U(i, n)); }
        void Books(float bx, float by, int count) { for (int i = 0; i < count; i++) { float h = m.R(0.2f, 0.3f); m.Box(new(0.055f, h, 0.2f), new(bx + i * 0.062f, by + h * 0.5f, -0.2f), new[] { C("#7E2F35"), C("#2F5F96"), C("#5E6B45"), C("#8A6A3A") }[(int)m.R(0f, 3.99f)], Pat.Plaster); } }
        switch (look)
        {
            case "post": Bench(); for (int i = 0; i < n * 2; i++) m.Box(new(0.26f, 0.04f, 0.18f), new(U(i % n, n), y + 0.03f + i / n * 0.045f, m.R(-0.1f, 0.15f)), linen.Darkened(m.R(0f, 0.12f)), Pat.Plain, 1f, 1f, new(0f, m.R(-0.4f, 0.4f), 0f)); Pegs(u => { m.Box(new(0.32f, 0.36f, 0.1f), new(u, 1.62f, -0.36f), C("#7E5A34"), Pat.Plaster); m.Box(new(0.33f, 0.16f, 0.12f), new(u, 1.74f, -0.35f), C("#6A4A2A"), Pat.Plaster); }); break;
            case "oven": Bench(); for (int i = 0; i < n; i++) m.Round(new(0.17f, 0.1f, 0.13f), new(U(i, n), y + 0.08f, 0.05f), C("#B9803F").Darkened(m.R(0f, 0.2f)), Pat.Plaster, 9, 5); m.Box(new(0.9f, 0.05f, 0.5f), new(0f, 0.36f, 0f), linen); for (int i = 0; i < 2; i++) m.Round(new(0.28f, 0.34f, 0.26f), new(-0.7f + i * 1.4f, 0.6f, 0f), linen, Pat.Plaster, 8, 6, 0.08f); Pegs(u => { m.Drum(0.02f, 0.02f, 0.5f, new(u, 1.45f, -0.36f), wood); m.Box(new(0.16f, 0.2f, 0.03f), new(u, 1.4f, -0.36f), wood, Pat.Boards); }); break;
            case "barrels": for (int i = 0; i < n; i++) { var at = new Vector3(U(i % 3, 3) * 0.8f, i / 3 * 0.85f, 0f); m.Drum(0.32f, 0.38f, 0.42f, at, C("#6A4C30"), Pat.Planks, 10); m.Drum(0.38f, 0.32f, 0.42f, at + Vector3.Up * 0.42f, C("#6A4C30"), Pat.Planks, 10); foreach (float h in new[] { 0.12f, 0.68f }) m.Drum(0.365f, 0.365f, 0.05f, at + Vector3.Up * h, Iron, Pat.Metal, 10); } break;
            case "candles": Bench(); for (int i = 0; i < n * 2; i++) Candle(m, new(U(i % n, n), y, i / n * 0.3f - 0.15f)); Pegs(u => { foreach (float k in new[] { -0.06f, 0.06f }) m.Drum(0.025f, 0.03f, 0.36f, new(u + k, 1.5f, -0.34f), C("#EFE6CC"), Pat.Plain, 6); }); break;
            case "herbs": Bench(); for (int i = 0; i < n; i++) { m.Drum(0.09f, 0.12f, 0.16f, new(U(i, n), y, 0.05f), clay, Pat.Plaster, 8); m.Ball(new(0.17f, 0.2f, 0.17f), new(U(i, n), y + 0.3f, 0.05f), Leaf.Lerp(C("#7E9A4A"), m.R(0f, 0.8f)), Pat.Earth, sides: 6, rings: 4, rough: 0.2f); } Pegs(u => m.Ball(new(0.1f, 0.24f, 0.08f), new(u, 1.7f, -0.34f), Leaf.Lerp(C("#9A8A50"), m.R(0f, 1f)), Pat.Thatch, sides: 6, rings: 4, rough: 0.2f)); break;
            case "rope": Bench(); for (int i = 0; i < n; i++) for (int k = 0; k < 3; k++) m.Drum(0.2f - k * 0.02f, 0.2f - k * 0.02f, 0.06f, new(U(i, n), y + k * 0.065f, 0f), C("#B09A6A").Darkened(k * 0.08f), Pat.Thatch, 10); Pegs(u => { foreach (float k in new[] { -0.07f, 0.07f }) m.Limb(new Vector3[] { new(u, 1.9f, -0.34f), new(u + k, 1.6f, -0.34f), new(u, 1.36f, -0.34f) }, 0.025f, 0.025f, C("#B09A6A"), Pat.Thatch, 5); }); break;
            case "hutch": for (int i = 0; i < (fitted ? 4 : 2); i++) { var at = new Vector3(i % 2 == 0 ? -0.65f : 0.65f, i / 2 * 0.75f, 0f); m.Box(new(1.15f, 0.65f, 0.7f), at + Vector3.Up * 0.35f, wood, Pat.Boards); m.Box(new(0.95f, 0.45f, 0.02f), at + new Vector3(0f, 0.36f, 0.36f), Dark); for (int k = 0; k < 7; k++) m.Box(new(0.02f, 0.5f, 0.03f), at + new Vector3(-0.45f + k * 0.15f, 0.36f, 0.37f), Iron, Pat.Metal); m.Round(new(0.17f, 0.13f, 0.1f), at + new Vector3(0.1f, 0.24f, 0.34f), linen, Pat.Plaster, 8, 5); } break;
            case "cloth": Bench(); for (int i = 0; i < n; i++) m.Box(new(0.34f, 0.12f, 0.55f), new(U(i, n), y + 0.06f, 0f), new[] { C("#8C3B34"), C("#C9B48A"), C("#3F5F7A"), C("#5E6B45") }[i % 4], Pat.Plaster); Pegs(u => m.Box(new(0.3f, 0.75f, 0.05f), new(u, 1.52f, -0.36f), new[] { C("#8C3B34"), C("#D8D0BE"), C("#3F5F7A") }[(int)m.R(0f, 2.99f)], Pat.Plaster)); break;
            case "lamps": Bench(); for (int i = 0; i < n; i++) { m.Drum(0.1f, 0.08f, 0.05f, new(U(i, n), y, 0f), brass, Pat.Metal, 8); if (i % 2 == 0) m.Lamp(new(0.13f, 0.2f, 0.13f), new(U(i, n), y + 0.16f, 0f), C(s.Light), new(0f, 0.5f, 0f)); else m.Box(new(0.13f, 0.2f, 0.13f), new(U(i, n), y + 0.16f, 0f), C("#7F9098"), Pat.Glass, 1f, 1f, new(0f, 0.5f, 0f)); m.Drum(0.1f, 0.02f, 0.1f, new(U(i, n), y + 0.27f, 0f), brass, Pat.Metal, 8); } Pegs(u => m.Drum(0.09f, 0.09f, 0.2f, new(u, 1.6f, -0.33f), brass, Pat.Metal, 8)); break;
            case "pots": Bench(); for (int i = 0; i < n; i++) { m.Drum(0.08f, 0.17f, 0.2f, new(U(i, n), y, 0f), clay.Darkened(m.R(0f, 0.2f)), Pat.Plaster, 10); m.Drum(0.17f, 0.08f, 0.16f, new(U(i, n), y + 0.2f, 0f), clay, Pat.Plaster, 10); } m.Drum(0.3f, 0.3f, 0.06f, new(0f, 0.5f, 0.55f), stone, Pat.Plain, 12); m.Drum(0.08f, 0.08f, 0.5f, new(0f, 0f, 0.55f), wood); break;
            case "glass": Bench(); for (int i = 0; i < n; i++) { var c = new[] { C("#5C9AA8"), C("#7A9A5C"), C("#B0703A") }[i % 3]; m.Drum(0.1f, 0.1f, 0.22f, new(U(i, n), y, 0f), c, Pat.Glass, 9); m.Drum(0.1f, 0.03f, 0.1f, new(U(i, n), y + 0.22f, 0f), c, Pat.Glass, 9); m.Drum(0.03f, 0.035f, 0.12f, new(U(i, n), y + 0.32f, 0f), c, Pat.Glass, 7); } Pegs(u => m.Drum(0.02f, 0.02f, 0.9f, new(u, 1.05f, -0.36f), Iron, Pat.Metal, 5)); break;
            case "locks": Bench(); for (int i = 0; i < n; i++) { m.Box(new(0.2f, 0.18f, 0.09f), new(U(i, n), y + 0.09f, 0f), brass.Darkened(m.R(0f, 0.3f)), Pat.Metal); m.Limb(new Vector3[] { new(U(i, n) - 0.06f, y + 0.18f, 0f), new(U(i, n), y + 0.3f, 0f), new(U(i, n) + 0.06f, y + 0.18f, 0f) }, 0.018f, 0.018f, Iron, Pat.Metal, 5); } Pegs(u => { m.Box(new(0.03f, 0.26f, 0.02f), new(u, 1.72f, -0.36f), Iron, Pat.Metal); m.Drum(0.05f, 0.05f, 0.02f, new(u, 1.84f, -0.36f), brass, Pat.Metal, 8); }); break;
            case "music": Bench(); for (int i = 0; i < 2; i++) { m.Round(new(0.2f, 0.09f, 0.28f), new(-0.6f + i * 1.1f, y + 0.09f, 0f), C("#8A4E28"), Pat.Boards, 10, 5); m.Box(new(0.07f, 0.05f, 0.5f), new(-0.6f + i * 1.1f, y + 0.12f, -0.2f), Dark); } Pegs(u => { m.Round(new(0.14f, 0.2f, 0.05f), new(u, 1.5f, -0.35f), C("#9A5E30"), Pat.Boards, 9, 5); m.Box(new(0.05f, 0.45f, 0.04f), new(u, 1.78f, -0.35f), Dark); }); break;
            case "shoes": Bench(); for (int i = 0; i < n; i++) foreach (float k in new[] { -0.07f, 0.07f }) { m.Box(new(0.09f, 0.08f, 0.26f), new(U(i, n) + k, y + 0.04f, 0.08f), C("#5A3A24"), Pat.Plaster); m.Drum(0.055f, 0.06f, 0.2f, new(U(i, n) + k, y + 0.06f, 0f), C("#6A472C"), Pat.Plaster, 7); } Pegs(u => m.Box(new(0.22f, 0.5f, 0.02f), new(u, 1.62f, -0.36f), C("#7E5A38").Darkened(m.R(0f, 0.3f)), Pat.Plaster)); break;
            case "hives": Bench(); for (int i = 0; i < n; i++) { m.Drum(0.09f, 0.1f, 0.2f, new(U(i, n), y, 0f), C("#D79A34"), Pat.Glass, 9); m.Drum(0.1f, 0.1f, 0.03f, new(U(i, n), y + 0.2f, 0f), linen, Pat.Plaster, 9); } for (int j = 0; j < 4; j++) m.Drum(0.34f - j * 0.07f, 0.3f - j * 0.075f, 0.14f, new(0f, 0.33f + j * 0.13f, 0f), C("#C39A54"), Pat.Thatch, 9); break;
            case "stone": Bench(); m.Box(new(0.8f, 0.5f, 0.5f), new(-0.5f, y + 0.25f, 0f), stone, Pat.Plain); m.Round(new(0.18f, 0.24f, 0.18f), new(-0.5f, y + 0.68f, 0f), stone.Lightened(0.1f), Pat.Plain, 10, 6); for (int i = 0; i < n; i++) m.Box(new(m.R(0.12f, 0.25f), 0.12f, 0.2f), new(0.2f + i * 0.17f, y + 0.06f, m.R(-0.15f, 0.2f)), stone.Darkened(m.R(0f, 0.2f)), Pat.Plain, 1f, 1f, new(0f, m.R(0f, 1.5f), 0f)); Pegs(u => { m.Drum(0.02f, 0.02f, 0.3f, new(u, 1.55f, -0.36f), wood); m.Box(new(0.07f, 0.12f, 0.07f), new(u, 1.86f, -0.36f), Iron, Pat.Metal); }); break;
            default: Bench(); for (int r = 0; r < 2; r++) { m.Box(new(2.5f, 0.05f, 0.3f), new(0f, 1.45f + r * 0.48f, -0.3f), wood, Pat.Boards); Books(-1.15f, 1.48f + r * 0.48f, fitted ? 34 : 14); } for (int i = 0; i < 3; i++) m.Box(new(0.3f, 0.02f, 0.4f), new(-0.6f + i * 0.5f, y + 0.012f + i * 0.004f, 0.05f), linen, Pat.Plain, 1f, 1f, new(0f, m.R(-0.3f, 0.3f), 0f)); Candle(m, new(1f, y, 0f)); break;
        }
    }
}
