using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Remiris.Art;

/// <summary>[DRAFT - Claude] 12/30. How each district builds. One style per district (stone, roof, trim, what is on the
/// front), and the four looks a rebuilt plot goes through in it: ruin, cleared shell, promised frame, house. Also the ground
/// of a block and what its lane wears as it fills, and the outside of the buildings the player breaks into.
/// Rules kept: grounded stylized realism, lamps on ropes and enamel plates in place of cloth flags, no chimneys, no oil.
/// Frame of a plot: the middle of the house on the ground, its front toward +Z, 10 wide and 9 deep.</summary>
public static partial class BlockLook
{
    public enum Roof { Gable, Cross, Twin, Hip, Mansard, Flat, Saw, Battle }
    public sealed record Style(string Id, string Low, Pat LowPat, string[] Up, Pat UpPat, string Trim, Pat TrimPat, string RoofCol, Pat RoofPat, Roof[] Roofs,
        string Accent, string Pave, Pat PavePat, string Earth, int Floors, float Storey, float Pitch, string Light = "#FFC46B");

    static readonly Dictionary<string, Style> Styles = new[]
    {
        new Style("warrenrow", "#7B6A55", Pat.Setts, new[] { "#B39A72", "#A88A62", "#BCA684" }, Pat.Plaster, "#44321F", Pat.Planks, "#94793F", Pat.Thatch, new[] { Roof.Gable, Roof.Cross }, "#A5562C", "#7A6A54", Pat.Setts, "#5A4834", 2, 3.0f, 4.2f),
        new Style("dustveil", "#C09A66", Pat.Plaster, new[] { "#CBA873", "#B98B58", "#D4B683" }, Pat.Plaster, "#6A4C2E", Pat.Planks, "#A5814E", Pat.Boards, new[] { Roof.Flat }, "#B8582E", "#B39A70", Pat.Flags, "#8C744E", 2, 3.1f, 1f),
        new Style("inkward", "#4B4C57", Pat.Brick, new[] { "#9FA3AB", "#8E949F", "#ABA79F" }, Pat.Plaster, "#23242D", Pat.Planks, "#4D4057", Pat.Tiles, new[] { Roof.Twin }, "#2F5F96", "#5F6470", Pat.Setts, "#3E4048", 3, 2.95f, 4.4f),
        new Style("parkside", "#A08C70", Pat.Ashlar, new[] { "#E0CFA6", "#E2C79A", "#D9D2B4" }, Pat.Plaster, "#7A5033", Pat.Planks, "#A84F35", Pat.Tiles, new[] { Roof.Hip, Roof.Cross }, "#4F7F4A", "#A3957C", Pat.Setts, "#5F6B3E", 2, 3.2f, 3f),
        new Style("veinworks", "#5C4A44", Pat.Ashlar, new[] { "#944C34", "#874430", "#9C5A3E" }, Pat.Brick, "#B58E48", Pat.Metal, "#474B54", Pat.Tiles, new[] { Roof.Saw }, "#66D4E8", "#5D5856", Pat.Setts, "#3A3634", 2, 3.7f, 2f),
        new Style("lumen_ring", "#C6B78F", Pat.Ashlar, new[] { "#D9CBA6", "#D2C09A", "#DED3B4" }, Pat.Ashlar, "#EDE3C8", Pat.Plain, "#4F9382", Pat.Tiles, new[] { Roof.Hip, Roof.Cross }, "#FFE0A0", "#B0A48A", Pat.Flags, "#7E765F", 3, 3.1f, 2.6f),
        new Style("civic_heart", "#8D887C", Pat.Ashlar, new[] { "#ADA796", "#A39D8E", "#B5AE9C" }, Pat.Ashlar, "#CFC8B4", Pat.Plain, "#4C5868", Pat.Tiles, new[] { Roof.Gable }, "#7E2F35", "#97938A", Pat.Flags, "#6A675E", 2, 3.9f, 2.6f),
        new Style("crown_terraces", "#B3B6B8", Pat.Ashlar, new[] { "#DAD9D2", "#D2D3D2", "#E0DBCD" }, Pat.Plain, "#F0ECDF", Pat.Plain, "#3B465C", Pat.Tiles, new[] { Roof.Mansard }, "#CBA13F", "#BDB9AE", Pat.Flags, "#6B7560", 2, 3.7f, 3.4f),
        new Style("citadel_spine", "#3E414B", Pat.Ashlar, new[] { "#575B68", "#50535F", "#5F626C" }, Pat.Ashlar, "#7C808C", Pat.Plain, "#33363F", Pat.Tiles, new[] { Roof.Battle }, "#A23A2A", "#64666F", Pat.Flags, "#46474D", 2, 3.7f, 1.2f, "#FFB058"),
    }.ToDictionary(s => s.Id);
    public static Style Of(string district) => Styles.GetValueOrDefault(district) ?? Styles["warrenrow"];
    public static IEnumerable<string> Known => Styles.Keys;

    static Color C(string hex) => new(hex);
    static readonly Color Char = C("#1A151D"), Violet = C("#8A45E0"), Iron = C("#26282D"), Fresh = C("#C29A62"), Pane = C("#F2AE58"), PaneLow = C("#DB9444"), Leaf = C("#4C6A34"), Dark = C("#17191F"), RopeCol = C("#2F2A24");
    static readonly Color[] Blooms = { C("#C9483E"), C("#E3B64A"), C("#D8CDE0") };
    const float W = 10f, D = 9f, Slab = 0.17f;

    /// <summary>How tall this plot's walls stand (its collision too): neighbours differ.</summary>
    public static float Tall(Style s, int seed) => s.Floors * s.Storey + 0.6f + (seed / 50 % 3) switch { 1 => 0.55f, 2 => -0.35f, _ => 0f };

    // ------------------------------------------------------------------ a wall's furniture
    /// <summary>Lay the next shapes on one side of a building: x along the wall (0 = its middle), y up, z out from the face.</summary>
    static void Side(Mason m, int side, float w, float d, Action<float> build)
    {
        float yaw = side * Mathf.Pi * 0.5f, run = side % 2 == 0 ? w : d, off = (side % 2 == 0 ? d : w) * 0.5f;
        m.Frame(new Transform3D(new Basis(Vector3.Up, yaw), new Basis(Vector3.Up, yaw) * new Vector3(0f, 0f, off)), () => build(run));
    }

    [Flags] enum Win { None = 0, Shutters = 1, Box = 2, Hood = 4, Balcony = 8, Bars = 16, Arch = 32, Grid = 64, Dark = 128 }

    static void Window(Mason m, Vector3 at, float w, float h, Style s, Win f, Color trim)
    {
        bool lit = (f & Win.Dark) == 0 && m.Chance(0.78f);
        float x = w * 0.5f, y = h * 0.5f, t = 0.13f;
        m.Frame(at, 0f, () =>
        {
            // the pane sits just proud of the wall, inside a frame that stands out further, so it reads as set back
            if (lit) m.Shine(new(-x, -y, 0.03f), new(x, -y, 0.03f), new(x, y, 0.03f), new(-x, y, 0.03f), m.Chance(0.5f) ? Pane : PaneLow, true);
            else m.Quad(new(-x, -y, 0.03f), new(x, -y, 0.03f), new(x, y, 0.03f), new(-x, y, 0.03f), C("#2A3444"), Pat.Glass);
            foreach (float k in new[] { -1f, 1f }) m.Box(new(t, h + t, 0.16f), new(k * (x + t * 0.5f), 0f, 0.08f), trim);
            m.Box(new(w + t * 2.6f, t * 1.2f, 0.2f), new(0f, y + t * 0.5f, 0.1f), trim, Pat.Plain, 0.8f);
            m.Box(new(w + t * 3.4f, t, 0.3f), new(0f, -y - t * 0.5f, 0.14f), trim);
            m.Box(new(0.06f, h, 0.07f), new(0f, 0f, 0.05f), trim); m.Box(new(w, 0.06f, 0.07f), new(0f, y * 0.28f, 0.05f), trim);
            if ((f & Win.Grid) != 0) { foreach (float k in new[] { -0.5f, 0.5f }) m.Box(new(0.05f, h, 0.06f), new(k * x, 0f, 0.05f), trim); m.Box(new(w, 0.05f, 0.06f), new(0f, -y * 0.4f, 0.05f), trim); }
            if ((f & Win.Bars) != 0) for (int i = 0; i < 4; i++) m.Box(new(0.05f, h, 0.05f), new(-x + w * (i + 0.5f) / 4f, 0f, 0.2f), Iron);
            if ((f & Win.Shutters) != 0) foreach (float k in new[] { -1f, 1f })
                {
                    m.Box(new(w * 0.46f, h + 0.06f, 0.07f), new(k * (x + t + w * 0.24f), 0f, 0.07f), C(s.Accent), Pat.Boards, 0.85f, 1f);
                    foreach (float q in new[] { -0.3f, 0.3f }) m.Box(new(w * 0.46f, 0.08f, 0.04f), new(k * (x + t + w * 0.24f), h * q, 0.12f), C(s.Accent).Darkened(0.25f));
                }
            if ((f & Win.Box) != 0)
            {
                m.Box(new(w + 0.3f, 0.24f, 0.3f), new(0f, -y - 0.3f, 0.2f), C(s.Trim), Pat.Boards);
                for (int i = 0; i < 5; i++) m.Ball(new(0.17f, 0.15f, 0.15f), new(-x + w * (i + 0.5f) / 5f, -y - 0.1f, 0.24f), i % 2 == 0 ? Leaf : Blooms[(i + (int)(at.X * 3f) + 9) % 3], Pat.Earth, sides: 5, rings: 3, rough: 0.2f);
            }
            if ((f & Win.Hood) != 0)
            {   // a small stone pediment on brackets
                foreach (float k in new[] { -1f, 1f }) m.Box(new(0.14f, 0.26f, 0.24f), new(k * (x + 0.1f), y + 0.22f, 0.12f), trim);
                m.Box(new(w + 0.6f, 0.1f, 0.34f), new(0f, y + 0.38f, 0.17f), trim, Pat.Plain, 0.75f);
                Wedge(m, new(0f, y + 0.43f, 0f), w + 0.6f, 0.34f, 0.3f, trim);
            }
            if ((f & Win.Arch) != 0)
            {   // half-round light over the window
                const int n = 8;
                for (int i = 0; i < n; i++)
                {
                    float a = Mathf.Pi * i / n, b = Mathf.Pi * (i + 1) / n; float ro = x + 0.2f;
                    Vector3 P(float q, float r, float z) => new(Mathf.Cos(q) * r, y + Mathf.Sin(q) * r, z);
                    if (lit) m.Shine(new(0f, y, 0.035f), P(a, x, 0.035f), P(b, x, 0.035f), P(b, x, 0.035f), Pane, true);
                    else m.Tri(new(0f, y, 0.035f), P(a, x, 0.035f), P(b, x, 0.035f), C("#2A3444"), Pat.Glass);
                    m.Quad(P(b, x, 0.17f), P(a, x, 0.17f), P(a, ro, 0.17f), P(b, ro, 0.17f), trim, Pat.Plain);
                    m.Quad(P(b, ro, 0.17f), P(a, ro, 0.17f), P(a, ro, 0f), P(b, ro, 0f), trim, Pat.Plain);
                }
            }
            if ((f & Win.Balcony) != 0)
            {
                m.Box(new(w + 1.1f, 0.12f, 0.85f), new(0f, -y - 0.12f, 0.42f), trim, Pat.Plain, 0.7f);
                foreach (float k in new[] { -1f, 1f }) m.Box(new(0.14f, 0.4f, 0.5f), new(k * w * 0.4f, -y - 0.36f, 0.25f), trim, Pat.Plain, 0.7f);
                float bx = w * 0.5f + 0.5f;
                m.Box(new(bx * 2f, 0.06f, 0.06f), new(0f, -y + 0.86f, 0.8f), Iron);
                foreach (float k in new[] { -1f, 1f }) m.Box(new(0.06f, 0.06f, 0.8f), new(k * bx, -y + 0.86f, 0.4f), Iron);
                for (int i = 0; i <= 8; i++) m.Box(new(0.035f, 0.9f, 0.035f), new(Mathf.Lerp(-bx, bx, i / 8f), -y + 0.42f, 0.8f), Iron);
                for (int i = 0; i <= 2; i++) m.Ball(new(0.06f, 0.08f, 0.06f), new(Mathf.Lerp(-bx, bx, i / 2f), -y + 0.95f, 0.8f), C("#CBA13F"), Pat.Metal, sides: 5, rings: 3);
            }
        });
    }

    /// <summary>A low triangular block: base middle, width, height, depth.</summary>
    static void Wedge(Mason m, Vector3 at, float w, float h, float d, Color c, Pat p = Pat.Plain)
    {
        float x = w * 0.5f;
        Vector3 l = at + new Vector3(-x, 0, d), r = at + new Vector3(x, 0, d), t = at + new Vector3(0, h, d), L = l with { Z = at.Z }, R = r with { Z = at.Z }, T = t with { Z = at.Z };
        m.Tri(l, r, t, c, p); m.Tri(R, L, T, c, p);
        m.Quad(r, R, T, t, c, p); m.Quad(L, l, t, T, c, p);
    }

    static void Lantern(Mason m, Vector3 at, string light, float size = 1f)
    {
        m.Box(new Vector3(0.07f, 0.07f, 0.42f) * size, at + new Vector3(0f, 0.3f * size, -0.2f * size), Iron);
        m.Box(new Vector3(0.26f, 0.06f, 0.26f) * size, at + Vector3.Up * 0.19f * size, Iron); m.Box(new Vector3(0.22f, 0.05f, 0.22f) * size, at + Vector3.Down * 0.19f * size, Iron);
        foreach (float x in new[] { -0.09f, 0.09f }) foreach (float z in new[] { -0.09f, 0.09f }) m.Box(new Vector3(0.025f, 0.34f, 0.025f) * size, at + new Vector3(x, 0f, z) * size, Iron);
        m.Lamp(new Vector3(0.15f, 0.27f, 0.15f) * size, at, C(light));
    }

    static void Door(Mason m, Style s, float w, float h, Color trim, bool open = false)
    {
        float x = w * 0.5f; var leaf = C(s.Accent).Lerp(C("#4A3524"), s.Id is "inkward" or "parkside" or "civic_heart" or "citadel_spine" ? 0.15f : 0.75f);
        if (!open)
        {
        m.Box(new(w, h, 0.08f), new(0f, h * 0.5f + 0.2f, 0.04f), leaf, Pat.Planks, 0.7f, 1f);
        foreach (float y in new[] { 0.55f, h - 0.35f }) m.Box(new(w * 0.9f, 0.1f, 0.04f), new(0f, y + 0.2f, 0.1f), Iron);
        m.Ball(new(0.06f, 0.06f, 0.06f), new(w * 0.32f, h * 0.45f + 0.2f, 0.13f), C("#C39A4A"), Pat.Metal, sides: 5, rings: 3);
        }
        foreach (float k in new[] { -1f, 1f }) m.Box(new(0.24f, h + 0.25f, 0.26f), new(k * (x + 0.12f), h * 0.5f + 0.2f, 0.13f), trim, s.TrimPat == Pat.Planks ? Pat.Planks : Pat.Plain, 0.75f);
        m.Box(new(w + 0.72f, 0.28f, 0.32f), new(0f, h + 0.38f, 0.16f), trim, Pat.Plain, 0.8f);
        if (!open) for (int i = 0; i < 2; i++) m.Box(new(w + 0.9f - i * 0.4f, 0.16f, 0.75f - i * 0.35f), new(0f, 0.2f + i * 0.14f, 0.36f - i * 0.17f), C(s.Pave).Lightened(0.08f), Pat.Plain, 0.75f);
    }

    static void Corners(Mason m, float w, float d, float y0, float y1, Color c, bool blocks)
    {
        foreach (float x in new[] { -1f, 1f }) foreach (float z in new[] { -1f, 1f })
            {
                if (!blocks) { m.Box(new(0.3f, y1 - y0, 0.3f), new(x * (w * 0.5f - 0.08f), (y0 + y1) * 0.5f, z * (d * 0.5f - 0.08f)), c, Pat.Planks, 0.75f); continue; }
                int n = Mathf.Max(3, Mathf.RoundToInt((y1 - y0) / 0.5f)); float h = (y1 - y0) / n;
                for (int i = 0; i < n; i++) { float a = i % 2 == 0 ? 0.72f : 0.44f, b = i % 2 == 0 ? 0.44f : 0.72f; m.Box(new(a, h * 0.94f, b), new(x * (w * 0.5f - a * 0.5f + 0.06f), y0 + h * (i + 0.5f), z * (d * 0.5f - b * 0.5f + 0.06f)), c, Pat.Plain, 0.9f); }
            }
    }

    static void Band(Mason m, float w, float d, float y, float h, float outBy, Color c, Pat p = Pat.Plain, float low = 0.75f)
    {
        foreach (float z in new[] { -1f, 1f }) m.Box(new(w + outBy * 2f, h, outBy + 0.1f), new(0f, y, z * (d * 0.5f + outBy * 0.5f - 0.05f)), c, p, low);
        foreach (float x in new[] { -1f, 1f }) m.Box(new(outBy + 0.1f, h, d), new(x * (w * 0.5f + outBy * 0.5f - 0.05f), y, 0f), c, p, low);
    }

    /// <summary>Exposed framing on one wall: posts, a rail and a brace or two.</summary>
    static void Framing(Mason m, float run, float y0, float y1, int bays, Color c, bool braces)
    {
        float h = y1 - y0;
        for (int i = 0; i <= bays; i++) m.Box(new(0.2f, h, 0.1f), new(Mathf.Lerp(-run * 0.5f + 0.1f, run * 0.5f - 0.1f, i / (float)bays), (y0 + y1) * 0.5f, 0.04f), c, Pat.Planks);
        foreach (float y in new[] { y0 + 0.1f, y1 - 0.1f }) m.Box(new(run, 0.2f, 0.12f), new(0f, y, 0.05f), c, Pat.Boards);
        if (!braces) return;
        float step = run / bays, len = Mathf.Sqrt(step * step * 0.3f + h * h * 0.62f);
        foreach (int i in new[] { 0, bays - 1 })
            m.Box(new(0.16f, len, 0.08f), new(-run * 0.5f + step * (i + 0.5f) + (i == 0 ? -1f : 1f) * step * 0.22f, (y0 + y1) * 0.5f, 0.03f), c, Pat.Planks, 1f, 1f, new Vector3(0f, 0f, (i == 0 ? -1f : 1f) * 0.42f));
    }

    // ------------------------------------------------------------------ roofs
    /// <summary>A pitched roof with its ridge along X.</summary>
    static void Pitched(Mason m, float w, float d, float y, float h, float over, Color col, Pat p, Color wall, Pat wallPat, Color trim, int courses)
    {
        float x = w * 0.5f + over, z = d * 0.5f + over * 0.8f, drop = h * over * 0.8f / (d * 0.5f), e = y - drop;
        Vector3 L = new(-x, y + h, 0f), R = new(x, y + h, 0f);
        m.Slope(new(-x, e, z), new(x, e, z), R, L, col, p, courses);
        m.Slope(new(x, e, -z), new(-x, e, -z), L, R, col, p, courses);
        // the soffit, dark, and the barge boards
        m.Quad(new(-x, e, z), L, R, new(x, e, z), trim, Pat.Plain, 0.4f, 0.4f); m.Quad(new(x, e, -z), R, L, new(-x, e, -z), trim, Pat.Plain, 0.4f, 0.4f);
        float gx = w * 0.5f;
        m.Tri(new(gx, y, d * 0.5f), new(gx, y, -d * 0.5f), new(gx, y + h, 0f), wall, wallPat, 1f, 0.8f); m.Tri(new(-gx, y, -d * 0.5f), new(-gx, y, d * 0.5f), new(-gx, y + h, 0f), wall, wallPat, 1f, 0.8f);
        float len = Mathf.Sqrt(z * z + (y + h - e) * (y + h - e)), tilt = Mathf.Atan2(y + h - e, z);
        foreach (float q in new[] { -1f, 1f }) foreach (float k in new[] { -1f, 1f })
                m.Box(new(0.14f, 0.26f, len + 0.1f), new(q * x, (e + y + h) * 0.5f - 0.02f, k * z * 0.5f), trim, Pat.Boards, 0.9f, 1f, new Vector3(k * tilt, 0f, 0f));
        m.Box(new(w + over * 2f + 0.1f, 0.2f, 0.34f), new(0f, y + h + 0.03f, 0f), col.Darkened(0.2f));
        foreach (float k in new[] { -1f, 1f }) m.Box(new(w + over * 2f, 0.14f, 0.12f), new(0f, e - 0.02f, k * z), trim, Pat.Boards);
    }

    /// <summary>Four slopes from one rectangle up to a smaller one: hips, mansards, skirts.</summary>
    static void Hipped(Mason m, float w0, float d0, float w1, float d1, float y0, float y1, Color col, Pat p, int courses, bool lid)
    {
        Vector3 P(float w, float d, float x, float z, float y) => new(w * 0.5f * x, y, d * 0.5f * z);
        for (int i = 0; i < 4; i++)
        {
            var (ax, az, bx, bz) = i switch { 0 => (-1f, 1f, 1f, 1f), 1 => (1f, 1f, 1f, -1f), 2 => (1f, -1f, -1f, -1f), _ => (-1f, -1f, -1f, 1f) };
            m.Slope(P(w0, d0, ax, az, y0), P(w0, d0, bx, bz, y0), P(w1, d1, bx, bz, y1), P(w1, d1, ax, az, y1), col, p, courses);
        }
        if (lid) m.Quad(P(w1, d1, -1, 1, y1), P(w1, d1, 1, 1, y1), P(w1, d1, 1, -1, y1), P(w1, d1, -1, -1, y1), col, Pat.Metal, 0.8f, 0.8f);
        m.Quad(P(w0, d0, -1, -1, y0), P(w0, d0, 1, -1, y0), P(w0, d0, 1, 1, y0), P(w0, d0, -1, 1, y0), col, Pat.Plain, 0.35f, 0.35f);
    }

    static void Dormer(Mason m, Style s, Vector3 at, Color wall, Color trim, float w = 1.5f, float h = 1.5f)
    {   // at = the sill's middle on the roof, facing +Z; its body runs back into the slope
        m.Frame(at, 0f, () =>
        {
            m.Box(new(w, h, 2.4f), new(0f, h * 0.5f, -1.2f), wall, s.UpPat);
            Window(m, new(0f, h * 0.52f, 0f), w * 0.55f, h * 0.62f, s, Win.None, trim);
            m.Frame(new(0f, h, -1.1f), Mathf.Pi * 0.5f, () => Pitched(m, 2.5f, w + 0.1f, 0f, w * 0.5f, 0.18f, C(s.RoofCol), s.RoofPat, wall, s.UpPat, trim, 3));
        });
    }

    static void Parapet(Mason m, float w, float d, float y, float h, float thick, Color c, Pat p, bool battle, Color cap)
    {
        void Run(Vector3 at, float len, bool alongX)
        {
            if (!battle) { m.Box(alongX ? new(len, h, thick) : new(thick, h, len), at + Vector3.Up * h * 0.5f, c, p); m.Box(alongX ? new(len + 0.12f, 0.12f, thick + 0.16f) : new(thick + 0.16f, 0.12f, len + 0.12f), at + Vector3.Up * (h + 0.05f), cap); return; }
            m.Box(alongX ? new(len, h * 0.5f, thick) : new(thick, h * 0.5f, len), at + Vector3.Up * h * 0.25f, c, p);
            int n = Mathf.Max(3, Mathf.RoundToInt(len / 1.5f)); float step = len / n;
            for (int i = 0; i < n; i++)
            {
                float u = -len * 0.5f + step * (i + 0.5f); var o = alongX ? new Vector3(u, 0f, 0f) : new Vector3(0f, 0f, u);
                m.Box(alongX ? new(step * 0.58f, h * 0.55f, thick) : new(thick, h * 0.55f, step * 0.58f), at + o + Vector3.Up * h * 0.76f, c, p);
                m.Box(alongX ? new(step * 0.66f, 0.12f, thick + 0.14f) : new(thick + 0.14f, 0.12f, step * 0.66f), at + o + Vector3.Up * h * 1.06f, cap);
            }
        }
        float x = w * 0.5f - thick * 0.5f + 0.06f, z = d * 0.5f - thick * 0.5f + 0.06f;
        Run(new(0f, y, z), w + 0.12f, true); Run(new(0f, y, -z), w + 0.12f, true); Run(new(x, y, 0f), d + 0.12f, false); Run(new(-x, y, 0f), d + 0.12f, false);
    }

    static void RoofOn(Mason m, Style s, Roof form, float w, float d, float y, Color wall, Color trim)
    {
        var col = C(s.RoofCol); float h = s.Pitch;
        switch (form)
        {
            case Roof.Gable: Pitched(m, w, d, y, h, 0.6f, col, s.RoofPat, wall, s.UpPat, trim, 6); break;
            case Roof.Cross:
                Pitched(m, w, d, y, h, 0.55f, col, s.RoofPat, wall, s.UpPat, trim, 6);
                m.Frame(new(m.Chance(0.5f) ? w * 0.2f : -w * 0.2f, 0f, d * 0.25f + 0.3f), Mathf.Pi * 0.5f, () =>
                {   // a wing's gable toward the lane
                    m.Box(new(d * 0.5f, 1f, w * 0.42f), new(0f, y - 0.5f, 0f), wall, s.UpPat);
                    Pitched(m, d * 0.5f, w * 0.42f, y, h * 0.86f, 0.4f, col, s.RoofPat, wall, s.UpPat, trim, 5);
                });
                break;
            case Roof.Twin:
                foreach (float k in new[] { -1f, 1f }) m.Frame(new(k * w * 0.25f, 0f, 0f), Mathf.Pi * 0.5f, () => Pitched(m, d, w * 0.5f - 0.1f, y, h * (k < 0f ? 1f : 0.86f), 0.4f, col, s.RoofPat, wall, s.UpPat, trim, 7));
                break;
            case Roof.Hip: Hipped(m, w + 1.2f, d + 1.2f, w - d + 1.4f, 0.1f, y - 0.05f, y + h, col, s.RoofPat, 6, false); m.Box(new(w - d + 1.8f, 0.2f, 0.32f), new(0f, y + h + 0.02f, 0f), col.Darkened(0.2f)); break;
            case Roof.Mansard:
                Hipped(m, w + 0.7f, d + 0.7f, w - 1.3f, d - 1.3f, y, y + h * 0.78f, col, s.RoofPat, 6, false);
                Band(m, w - 1.3f, d - 1.3f, y + h * 0.78f, 0.16f, 0.12f, trim);
                Hipped(m, w - 1.3f, d - 1.3f, w - d + 1f, 0.6f, y + h * 0.78f, y + h * 1.08f, col.Lightened(0.06f), Pat.Metal, 2, true);
                break;
            case Roof.Flat:
                m.Quad(new(-w * 0.5f, y + 0.03f, d * 0.5f), new(w * 0.5f, y + 0.03f, d * 0.5f), new(w * 0.5f, y + 0.03f, -d * 0.5f), new(-w * 0.5f, y + 0.03f, -d * 0.5f), C(s.Pave), Pat.Earth);
                Parapet(m, w, d, y, 0.75f, 0.4f, wall, s.UpPat, false, wall.Lightened(0.12f));
                break;
            case Roof.Saw:
                m.Quad(new(-w * 0.5f, y + 0.02f, d * 0.5f), new(w * 0.5f, y + 0.02f, d * 0.5f), new(w * 0.5f, y + 0.02f, -d * 0.5f), new(-w * 0.5f, y + 0.02f, -d * 0.5f), col, Pat.Plain);
                for (int i = 0; i < 3; i++)
                {   // three north lights: glass standing to the left, a slope falling to the right
                    float a = -w * 0.5f + w * i / 3f, b = a + w / 3f, z = d * 0.5f - 0.05f;
                    m.Slope(new(b, y, z), new(b, y, -z), new(a, y + h, -z), new(a, y + h, z), col, s.RoofPat, 5, 0.05f);
                    m.Shine(new(a - 0.02f, y + 0.25f, -z + 0.2f), new(a - 0.02f, y + 0.25f, z - 0.2f), new(a - 0.02f, y + h - 0.2f, z - 0.2f), new(a - 0.02f, y + h - 0.2f, -z + 0.2f), PaneLow, true);
                    for (int k = 0; k <= 5; k++) m.Box(new(0.1f, h, 0.1f), new(a - 0.04f, y + h * 0.5f, Mathf.Lerp(-z, z, k / 5f)), trim, s.TrimPat);
                    m.Box(new(0.22f, 0.2f, d + 0.2f), new(a, y + h, 0f), trim, s.TrimPat); m.Box(new(0.12f, 0.24f, d), new(a - 0.02f, y + 0.12f, 0f), wall, s.UpPat);
                    m.Tri(new(a, y, z), new(b, y, z), new(a, y + h, z), wall, s.UpPat); m.Tri(new(b, y, -z), new(a, y, -z), new(a, y + h, -z), wall, s.UpPat);
                }
                break;
            default:
                m.Quad(new(-w * 0.5f, y + 0.03f, d * 0.5f), new(w * 0.5f, y + 0.03f, d * 0.5f), new(w * 0.5f, y + 0.03f, -d * 0.5f), new(-w * 0.5f, y + 0.03f, -d * 0.5f), C(s.Pave), Pat.Flags);
                Parapet(m, w + 0.5f, d + 0.5f, y - 0.1f, 1.5f, 0.45f, wall, s.UpPat, true, trim);
                break;
        }
    }

    // ------------------------------------------------------------------ a house, standing
    public static void House(Mason m, Style s, int seed, float tall, bool open = false)
    {
        int no = seed / 50 % 14;
        var up = C(s.Up[no % s.Up.Length]); var low = C(s.Low); var trim = C(s.Trim); var accent = C(s.Accent);
        var form = s.Roofs[no % s.Roofs.Length];
        bool timber = s.TrimPat == Pat.Planks, jetty = s.Id is "warrenrow" or "inkward" && no % 3 != 2;
        float first = s.Storey + (tall - s.Floors * s.Storey) * 0.6f, storey = (tall - first) / Mathf.Max(1, s.Floors - 1), push = jetty ? 0.34f : 0f;
        if (open) Hollow(m, s, first, low.Lerp(up, s.LowPat == s.UpPat ? 0.5f : 0f));   // 12/31: there is a room behind the door (BlockLookRooms.cs)
        else m.Box(new(W, first, D), new(0f, first * 0.5f, 0f), low.Lerp(up, s.LowPat == s.UpPat ? 0.5f : 0f), s.LowPat, 0.62f, 1f);
        m.Box(new(W + push * 2f, tall - first, D + push * 2f), new(0f, (tall + first) * 0.5f, 0f), up, s.UpPat, 0.97f, 0.84f);
        float w = W + push * 2f, d = D + push * 2f;
        if (!open) m.Box(new(W + 0.3f, 0.7f, D + 0.3f), new(0f, 0.35f, 0f), low.Darkened(0.18f), Pat.Ashlar, 0.6f);   // the plinth
        if (jetty) for (int q = 0; q < 4; q++) Side(m, q, W, D, run => { for (float x = -run * 0.5f + 0.5f; x < run * 0.5f; x += 1.15f) m.Box(new(0.2f, 0.24f, 0.62f), new(x, first - 0.13f, 0.18f), trim, Pat.Boards, 0.8f); });

        // windows, by the district's habit
        for (int f = 0; f < s.Floors; f++)
            for (int q = 0; q < 4; q++)
            {
                int side = q, floor = f; bool face = side == 0;
                bool out_ = f > 0;
                float y0 = f == 0 ? 0f : first + storey * (f - 1), h = f == 0 ? first : storey, mid = y0 + h * (f == 0 ? 0.56f : 0.53f);
                Side(m, side, out_ ? w : W, out_ ? d : D, run =>
                {
                    int bays = s.Id is "veinworks" ? 3 : s.Id is "inkward" ? 4 : side % 2 == 0 ? 3 : 2;
                    for (int i = 0; i < bays; i++)
                    {
                        float x = -run * 0.5f + run * (i + 0.5f) / bays;
                        if (face && floor == 0 && Mathf.Abs(x) < 1.7f && s.Id != "inkward") continue;
                        if (face && floor == 0 && s.Id == "inkward" && (i == 1 || i == 2)) continue;
                        if (!face && (i + side + no + floor) % 4 == 3) continue;
                        bool mainFloor = floor == 1;
                        switch (s.Id)
                        {
                            case "warrenrow": Window(m, new(x + m.R(-0.2f, 0.2f), mid + m.R(-0.08f, 0.08f), 0f), 0.95f, 1.1f, s, m.Chance(0.5f) ? Win.Shutters : Win.None, trim); break;
                            case "dustveil": Window(m, new(x, mid + 0.1f, 0f), 0.85f, floor == 0 ? 0.95f : 1.25f, s, floor > 0 ? Win.Arch : Win.None, trim); break;
                            case "inkward": Window(m, new(x, mid, 0f), 0.86f, 1.7f, s, (floor > 0 && face ? Win.Shutters : Win.None) | Win.Grid, trim); break;
                            case "parkside": Window(m, new(x, mid, 0f), 1.15f, 1.35f, s, Win.Shutters | (face || floor == 1 ? Win.Box : Win.None), C("#F0E8D2")); break;
                            case "veinworks": Window(m, new(x, mid, 0f), 2.1f, h * 0.58f, s, Win.Grid | (floor > 0 ? Win.None : Win.Bars), C("#3B3532")); break;
                            case "lumen_ring": if (!(face && floor == 0)) Window(m, new(x, mid, 0f), 1.0f, 1.45f, s, floor == s.Floors - 1 ? Win.None : Win.Arch, trim); break;
                            case "civic_heart": Window(m, new(x, mid, 0f), 1.15f, 2.0f, s, mainFloor ? Win.Hood : Win.Bars, trim); break;
                            case "crown_terraces": Window(m, new(x, mid, 0f), 1.15f, 2.1f, s, (mainFloor && face ? Win.Balcony : Win.None) | Win.Hood, trim); break;
                            default: Window(m, new(x, mid + 0.3f, 0f), 0.6f, 1.8f, s, Win.Bars, trim); break;
                        }
                    }
                    if (timber && floor > 0 && s.Id != "dustveil" && s.Id != "parkside") Framing(m, run, y0, y0 + h, bays, trim, s.Id == "warrenrow" || side % 2 == 1);
                });
            }
        if (s.Id is "lumen_ring" or "civic_heart" or "crown_terraces" or "citadel_spine" or "veinworks") Corners(m, w, d, 0.7f, tall - 0.2f, s.Id == "veinworks" ? low.Lightened(0.1f) : trim.Lerp(up, 0.35f), true);
        else if (s.Id is "parkside") Corners(m, w, d, 0.7f, tall - 0.2f, low.Lightened(0.15f), true);
        if (s.Id is not "dustveil") Band(m, w, d, tall - 0.12f, 0.24f, 0.22f, trim, s.TrimPat == Pat.Planks ? Pat.Boards : s.TrimPat);
        if (s.Id is not ("warrenrow" or "dustveil" or "inkward")) Band(m, w, d, first, 0.18f, 0.12f, trim, s.TrimPat == Pat.Planks ? Pat.Boards : s.TrimPat);

        Side(m, 0, W, D, _ => Door(m, s, HomeDoorW(s), HomeDoorH, trim, open));
        Lantern(m, new(1.3f, 2.5f, D * 0.5f + 0.42f), s.Light, 1.2f);
        RoofOn(m, s, form, w, d, tall, up, trim);
        Signature(m, s, no, w, d, first, tall, up, trim, accent, form, open);
    }

    /// <summary>What a person would name the district by.</summary>
    static void Signature(Mason m, Style s, int no, float w, float d, float first, float tall, Color up, Color trim, Color accent, Roof form, bool open = false)
    {
        float z = d * 0.5f, x = w * 0.5f;
        switch (s.Id)
        {
            case "warrenrow":
                {   // mended with whatever was to hand: odd boards on the walls, a lean-to, patches on the thatch
                    foreach (int side in new[] { 0, 1, 3 }) Side(m, side, w, d, run => { for (int i = 0; i < 2; i++) { float px = m.R(-run * 0.4f, run * 0.4f), py = m.R(1f, first - 0.6f); if (side != 0 || Mathf.Abs(px) > 2f) for (int k = 0; k < 3; k++) m.Box(new(m.R(1f, 1.6f), 0.2f, 0.07f), new(px, py + k * 0.22f, 0.03f), Fresh.Darkened(m.R(0.2f, 0.5f)), Pat.Boards, 1f, 1f, new(0f, 0f, m.R(-0.06f, 0.06f))); } });
                    float side2 = no % 2 == 0 ? 1f : -1f;
                    m.Frame(new(side2 * (W * 0.5f + 0.55f), 0f, -1.2f), side2 * Mathf.Pi * 0.5f, () =>
                    {
                        m.Box(new(4f, 1.9f, 1.1f), new(0f, 0.95f, 0f), C("#7E6646"), Pat.Planks, 0.7f);
                        m.Slope(new(-2.3f, 1.8f, 0.9f), new(2.3f, 1.8f, 0.9f), new(2.3f, 2.7f, -0.6f), new(-2.3f, 2.7f, -0.6f), C(s.RoofCol).Darkened(0.15f), Pat.Boards, 3);
                    });
                    if (form == Roof.Gable) Dormer(m, s, new(-1.8f, tall + 0.7f, d * 0.5f - 1f), up, trim, 1.7f, 1.4f);
                    Awning(m, new(-2.9f, 2.5f, z + 0.02f), 2.6f, accent, C("#C9B48A"));
                    break;
                }
            case "dustveil":
                {   // beam ends through the wall, a second smaller block on the roof, reed shade over the terrace, water butts
                    for (int q = 0; q < 4; q++) Side(m, q, w, d, run => { for (float u = -run * 0.5f + 0.7f; u < run * 0.5f; u += 1.2f) m.Box(new(0.18f, 0.18f, 0.6f), new(u, tall - 0.35f, 0.2f), trim, Pat.Boards, 0.7f); });
                    float sx = no % 2 == 0 ? 1f : -1f;
                    m.Box(new(4.2f, 2.5f, 4.4f), new(sx * 2.6f, tall + 1.25f, -1.6f), up.Lightened(0.05f), Pat.Plaster, 0.85f);
                    m.Frame(new(sx * 2.6f, tall, -1.6f), 0f, () => { Side(m, 0, 4.2f, 4.4f, _ => Window(m, new(0f, 1.3f, 0f), 0.9f, 1.2f, s, Win.Arch, trim)); Side(m, 1, 4.2f, 4.4f, _ => Window(m, new(0f, 1.3f, 0f), 0.8f, 1.1f, s, Win.None, trim)); Parapet(m, 4.2f, 4.4f, 2.5f, 0.35f, 0.3f, up, Pat.Plaster, false, up.Lightened(0.1f)); });
                    if (no % 3 == 1) { m.Ball(new(1.7f, 1.5f, 1.7f), new(sx * 2.6f, tall + 2.7f, -1.6f), up.Lightened(0.12f), Pat.Plaster, sides: 12, rings: 6); m.Drum(0.08f, 0.02f, 0.8f, new(sx * 2.6f, tall + 4.1f, -1.6f), C("#B8904A"), Pat.Metal, 5); }
                    Shade(m, new(-sx * 2.3f, tall, 0.4f), 4.6f, 5.4f, 2.3f, trim);
                    Awning(m, new(-2.9f, 2.65f, z + 0.02f), 3f, accent, C("#E0CDA0")); Awning(m, new(3.2f, 2.65f, z + 0.02f), 2.4f, C("#4F7D7A"), C("#E0CDA0"));
                    foreach (float k in new[] { 0f, 0.95f }) m.Drum(0.42f, 0.36f, 1.05f, new(sx * (x + 0.55f), 0f, 1.2f + k), C("#8A6038"), Pat.Planks, 9);
                    break;
                }
            case "inkward":
                {   // an oriel up two floors under the taller gable, a reading lamp in every top window, blue enamel house plate
                    float ox = -w * 0.25f, y0 = first + 0.35f, h = tall - first - 0.5f;
                    m.Box(new(2.7f, h, 1.05f), new(ox, y0 + h * 0.5f, z + 0.5f), trim.Lightened(0.05f), Pat.Planks);
                    m.Frame(new(ox, 0f, z + 1.02f), 0f, () => { for (int f = 0; f < 2; f++) for (int i = 0; i < 2; i++) Window(m, new(-0.62f + i * 1.24f, y0 + h * (0.27f + f * 0.48f), 0f), 0.92f, h * 0.34f, s, Win.Grid, C("#3A3C48")); });
                    foreach (float k in new[] { -1f, 1f }) m.Box(new(0.22f, 1.1f, 0.9f), new(ox + k * 1.1f, y0 - 0.35f, z + 0.35f), trim, Pat.Planks, 0.7f, 1f, new(0.5f, 0f, 0f));
                    m.Slope(new(ox - 1.5f, y0 + h, z + 1.2f), new(ox + 1.5f, y0 + h, z + 1.2f), new(ox + 1.2f, y0 + h + 0.8f, z), new(ox - 1.2f, y0 + h + 0.8f, z), C(s.RoofCol), Pat.Tiles, 3);
                    m.Box(new(0.9f, 0.5f, 0.06f), new(1.9f, 2.6f, D * 0.5f + 0.05f), accent); m.Box(new(0.7f, 0.05f, 0.08f), new(1.9f, 2.6f, D * 0.5f + 0.06f), C("#E8E2D0"));
                    foreach (float k in new[] { -0.25f, 0.25f }) { m.Drum(0.1f, 0.02f, 1.1f, new(k * w, tall + s.Pitch * (k < 0f ? 1f : 0.86f), z + 0.3f), Iron, Pat.Metal, 5); m.Ball(new(0.13f, 0.13f, 0.13f), new(k * w, tall + s.Pitch * (k < 0f ? 1f : 0.86f) + 0.55f, z + 0.3f), accent.Lightened(0.2f), Pat.Metal, sides: 6, rings: 4); }
                    break;
                }
            case "parkside":
                {   // climbing green up one corner, a trellis porch, clipped bushes by the step, a round attic light
                    float sx = no % 2 == 0 ? 1f : -1f;
                    for (int i = 0; i < 26; i++) { float t = m.R(0f, 1f), u = m.R(0f, 1f); m.Ball(new Vector3(m.R(0.3f, 0.55f), m.R(0.28f, 0.5f), 0.18f), new(sx * (x - 0.3f - u * 2.2f * (1f - t * 0.6f)), 0.4f + t * (tall - 0.9f), z + 0.06f), Leaf.Lerp(C("#6B8A3E"), m.R(0f, 0.8f)), Pat.Earth, sides: 5, rings: 3, rough: 0.25f); }
                    for (int i = 0; i < 12; i++) m.Ball(new Vector3(0.18f, m.R(0.3f, 0.5f), m.R(0.3f, 0.55f)), new(sx * (x + 0.06f), 0.4f + m.R(0f, 1f) * (tall - 1.5f), z - m.R(0.2f, 2f)), Leaf.Lerp(C("#6B8A3E"), m.R(0f, 0.8f)), Pat.Earth, sides: 5, rings: 3, rough: 0.25f);
                    foreach (float k in new[] { -1f, 1f }) { m.Box(new(0.14f, 2.6f, 0.14f), new(k * 1.25f, 1.3f, z + 1.15f), C("#F0E8D2"), Pat.Plain, 0.8f); m.Ball(new(0.42f, 0.5f, 0.42f), new(k * 1.75f, 0.55f, z + 0.75f), Leaf, Pat.Earth, sides: 7, rings: 5, rough: 0.12f); }
                    m.Frame(new(0f, 0f, z + 0.6f), Mathf.Pi * 0.5f, () => Pitched(m, 1.3f, 2.8f, 2.6f, 0.8f, 0.14f, C(s.RoofCol), Pat.Tiles, up, Pat.Plaster, C("#F0E8D2"), 3));
                    if (form == Roof.Hip) Dormer(m, s, new(-sx * 1.6f, tall + 0.55f, z - 0.9f), up, C("#F0E8D2"), 1.6f, 1.35f);
                    break;
                }
            case "veinworks":
                {   // brass pipes up the front and across, a crystal feed in a glass, a loading beam
                    float sx = no % 2 == 0 ? 1f : -1f; var brass = trim;
                    foreach (float o in new[] { 0f, 0.3f }) m.Limb(new Vector3[] { new(sx * (x - 0.5f - o), 0.1f, z + 0.2f), new(sx * (x - 0.5f - o), first + 0.35f + o, z + 0.2f), new(sx * (x - 0.55f - o), first + 0.42f + o, z + 0.2f), new(-sx * (x - 1f), first + 0.45f + o, z + 0.2f) }, 0.09f, 0.09f, brass, Pat.Metal, 7);
                    for (float u = -x + 1.2f; u < x - 1f; u += 1.6f) m.Box(new(0.1f, 0.6f, 0.26f), new(u, first + 0.6f, z + 0.13f), Iron);
                    var c = new Vector3(-sx * (x - 0.9f), first + 0.1f, z + 0.3f);
                    m.Drum(0.3f, 0.3f, 0.16f, c, brass, Pat.Metal, 8); m.Drum(0.3f, 0.3f, 0.16f, c + Vector3.Up * 1.25f, brass, Pat.Metal, 8);
                    foreach (float k in new[] { 0f, 1f }) m.Lamp(new(0.22f, 0.95f, 0.22f), c + new Vector3(0f, 0.7f, 0f), accent.Darkened(0.25f), new(0f, k * 0.78f, 0f));
                    m.Box(new(0.24f, 0.3f, 2.2f), new(0f, tall - 0.6f, z + 0.9f), Iron, Pat.Metal); m.Limb(new Vector3[] { new(0f, tall - 0.75f, z + 1.7f), new(0f, tall - 2.2f, z + 1.7f) }, 0.03f, 0.03f, Iron); m.Drum(0.16f, 0.05f, 0.3f, new(0f, tall - 2.5f, z + 1.7f), brass, Pat.Metal, 6);
                    Band(m, w, d, 1.2f, 0.12f, 0.08f, brass, Pat.Metal);
                    break;
                }
            case "lumen_ring":
                {   // an arcade across the ground floor, with crystal in brackets between the arches
                    const int n = 3; float step = W / n;
                    for (int i = 0; i <= n; i++) { float px = -W * 0.5f + 0.25f + (W - 0.5f) * i / n; m.Box(new(0.5f, first - 0.9f, 0.55f), new(px, (first - 0.9f) * 0.5f, z + 0.95f), trim, Pat.Ashlar, 0.72f); m.Box(new(0.68f, 0.16f, 0.7f), new(px, first - 0.95f, z + 0.95f), trim); }
                    for (int i = 0; i < n; i++)
                    {
                        float cx = -W * 0.5f + step * (i + 0.5f), r = step * 0.5f - 0.3f, yb = first - 1.35f; const int k = 9;
                        for (int j = 0; j < k; j++)
                        {
                            float a = Mathf.Pi * j / k, b = Mathf.Pi * (j + 1) / k; float zf = z + 1.22f, top = first + 0.35f, flat = 0.82f;
                            Vector3 A = new(cx + Mathf.Cos(a) * r, yb + Mathf.Sin(a) * r * flat, zf), B = new(cx + Mathf.Cos(b) * r, yb + Mathf.Sin(b) * r * flat, zf);
                            m.Quad(B, A, A with { Y = top }, B with { Y = top }, C(s.Low).Lightened(0.08f), Pat.Ashlar);
                            m.Quad(A, B, B with { Z = z }, A with { Z = z }, trim, Pat.Plain, 0.55f, 0.55f);
                        }
                        m.Box(new(0.3f, 0.5f, 0.12f), new(cx, first - 0.42f, z + 1.27f), trim);
                    }
                    m.Box(new(W + 0.3f, 0.22f, 1.5f), new(0f, first + 0.42f, z + 0.65f), trim, Pat.Plain, 0.8f);
                    for (int i = 0; i < 12; i++) m.Drum(0.09f, 0.07f, 0.6f, new(-W * 0.5f + 0.4f + i * (W - 0.8f) / 11f, first + 0.53f, z + 1.2f), trim, Pat.Plain, 6);
                    m.Box(new(W + 0.1f, 0.12f, 0.24f), new(0f, first + 1.18f, z + 1.2f), trim);
                    foreach (float k in new[] { -1f, 1f }) { var at = new Vector3(k * step * 0.5f, first - 1.55f, z + 1.45f); m.Drum(0.16f, 0.1f, 0.2f, at, C("#4F9382"), Pat.Metal, 6); foreach (float q in new[] { 0f, 0.8f }) m.Lamp(new(0.13f, 0.42f, 0.13f), at + Vector3.Up * 0.38f, C("#FFF1D0"), new(0.1f, q, 0.1f)); }
                    m.Drum(0.5f, 0.42f, 0.7f, new(0f, tall + s.Pitch, 0f), trim, Pat.Plain, 8); m.Ball(new(0.5f, 0.42f, 0.5f), new(0f, tall + s.Pitch + 0.8f, 0f), C(s.RoofCol), Pat.Metal, sides: 8, rings: 5); m.Drum(0.06f, 0.01f, 0.9f, new(0f, tall + s.Pitch + 1.1f, 0f), C("#C9A24A"), Pat.Metal, 5);
                    break;
                }
            case "civic_heart":
                {   // four tall pilasters under a pediment, a flight of steps, oxblood doors, a carved roundel
                    for (int i = 0; i < 4; i++) { float px = -3.9f + i * 2.6f; m.Box(new(0.62f, tall - 1.5f, 0.34f), new(px, 0.7f + (tall - 1.5f) * 0.5f, z + 0.15f), trim, Pat.Plain, 0.78f); m.Box(new(0.86f, 0.36f, 0.5f), new(px, 0.85f, z + 0.2f), trim); m.Box(new(0.86f, 0.3f, 0.5f), new(px, tall - 0.85f, z + 0.2f), trim); }
                    m.Box(new(w + 0.5f, 0.5f, 0.7f), new(0f, tall - 0.4f, z + 0.25f), trim, Pat.Plain, 0.8f);
                    m.Frame(new(0f, 0f, z - 1.6f), Mathf.Pi * 0.5f, () => { m.Box(new(4.2f, 0.2f, w + 0.4f), new(0f, tall - 0.06f, 0f), trim); Pitched(m, 4f, w + 0.2f, tall, 2.3f, 0.35f, C(s.RoofCol), Pat.Tiles, up, Pat.Ashlar, trim, 5); });
                    m.Frame(new Transform3D(Basis.FromEuler(new(Mathf.Pi * 0.5f, 0f, 0f)), new(0f, tall + 0.95f, z + 0.4f)), () => { m.Drum(0.72f, 0.72f, 0.12f, Vector3.Zero, trim, Pat.Plain, 14); m.Drum(0.5f, 0.42f, 0.2f, Vector3.Zero, accent, Pat.Plain, 14); });
                    if (!open) for (int i = 0; i < 3; i++) m.Box(new(4.4f - i * 0.5f, 0.17f, 1.3f - i * 0.4f), new(0f, 0.25f + i * 0.13f, z + 0.65f - i * 0.2f), trim.Darkened(0.1f), Pat.Plain, 0.8f);
                    break;
                }
            case "crown_terraces":
                {   // gilt along the roof, dormers in the slate, clipped box in tubs, iron rails before the door
                    foreach (float k in new[] { -2.9f, 0f, 2.9f }) Dormer(m, s, new(k, tall + 0.35f, z - 0.15f), up, trim, 1.45f, 1.5f);
                    float ry = tall + s.Pitch * 0.78f;
                    for (int i = 0; i <= 14; i++) foreach (float k in new[] { -1f, 1f }) m.Drum(0.06f, 0.01f, 0.45f, new(Mathf.Lerp(-w * 0.5f + 0.7f, w * 0.5f - 0.7f, i / 14f), ry + 0.08f, k * (d * 0.5f - 0.65f)), accent, Pat.Metal, 4);
                    foreach (float k in new[] { -1f, 1f }) { m.Drum(0.12f, 0.02f, 1.5f, new(k * 0.9f, tall + s.Pitch * 1.08f, 0f), accent, Pat.Metal, 6); m.Ball(new(0.2f, 0.2f, 0.2f), new(k * 0.9f, tall + s.Pitch * 1.08f + 0.5f, 0f), accent, Pat.Metal, sides: 7, rings: 5); }
                    foreach (float k in new[] { -1.7f, 1.7f }) { m.Box(new(0.7f, 0.6f, 0.7f), new(k, 0.45f, z + 0.65f), trim, Pat.Plain, 0.75f); m.Drum(0.46f, 0.02f, 1.7f, new(k, 0.7f, z + 0.65f), C("#35502F"), Pat.Earth, 8); }
                    foreach (float k in new[] { -1f, 1f }) { m.Box(new(2.4f, 0.5f, 0.5f), new(k * 3.7f, 0.42f, z + 0.42f), C("#3C5934"), Pat.Earth, 0.7f, 1.1f); }
                    m.Box(new(3.2f, 0.22f, 1.5f), new(0f, 3.05f, z + 0.7f), trim, Pat.Plain, 0.75f); foreach (float k in new[] { -1f, 1f }) m.Drum(0.16f, 0.13f, 2.85f, new(k * 1.35f, 0.15f, z + 1.25f), trim, Pat.Plain, 9, 0.8f);
                    break;
                }
            case "citadel_spine":
                {   // buttresses that lean into the wall, a square tower at one corner, fire baskets that burn pitch
                    foreach (int side in new[] { 0, 1, 2, 3 }) Side(m, side, w, d, run => { foreach (float u in side % 2 == 0 ? new[] { -run * 0.5f + 0.5f, -1.75f, 1.75f, run * 0.5f - 0.5f } : new[] { -run * 0.5f + 0.5f, 0f, run * 0.5f - 0.5f }) { m.Box(new(0.8f, tall * 0.42f, 0.8f), new(u, tall * 0.21f, 0.3f), up.Darkened(0.12f), Pat.Ashlar, 0.7f); m.Quad(new(u - 0.4f, tall * 0.42f, 0.7f), new(u + 0.4f, tall * 0.42f, 0.7f), new(u + 0.4f, tall * 0.62f, 0f), new(u - 0.4f, tall * 0.62f, 0f), trim, Pat.Plain); foreach (float q in new[] { -1f, 1f }) m.Tri(new(u + q * 0.4f, tall * 0.42f, q > 0 ? 0.7f : 0f), new(u + q * 0.4f, tall * 0.42f, q > 0 ? 0f : 0.7f), new(u + q * 0.4f, tall * 0.62f, 0f), up.Darkened(0.12f), Pat.Ashlar); } });
                    float sx = no % 2 == 0 ? 1f : -1f; float th = tall + 3.4f + no % 3 * 0.6f;
                    m.Box(new(3.6f, 4.5f, 3.6f), new(sx * (x - 1.6f), th - 2.25f, -z + 1.6f), up, Pat.Ashlar); m.Frame(new(sx * (x - 1.6f), 0f, -z + 1.6f), 0f, () => { Parapet(m, 4f, 4f, th, 1.2f, 0.4f, up, Pat.Ashlar, true, trim); Side(m, 0, 3.6f, 3.6f, _ => Window(m, new(0f, th - 1.3f, 0f), 0.5f, 1.5f, s, Win.None, trim)); });
                    foreach (float k in new[] { -1f, 1f }) { m.Drum(0.07f, 0.07f, 1.5f, new(k * 1.45f, 0.1f, z + 1.05f), Iron, Pat.Metal, 5); m.Drum(0.12f, 0.32f, 0.35f, new(k * 1.45f, 1.55f, z + 1.05f), Iron, Pat.Metal, 7); m.Ball(new(0.22f, 0.32f, 0.22f), new(k * 1.45f, 1.98f, z + 1.05f), C("#FF9A3C"), glow: true, sides: 6, rings: 4); }
                    m.Box(new(1.5f, 1.9f, 0.08f), new(0f, 4.6f, z + 0.12f), accent); m.Box(new(1.3f, 0.09f, 0.1f), new(0f, 5.2f, z + 0.13f), C("#CBA13F"), Pat.Metal); m.Box(new(0.12f, 1.2f, 0.1f), new(0f, 4.5f, z + 0.13f), C("#CBA13F"), Pat.Metal);
                    break;
                }
        }
    }

    /// <summary>A striped awning on two iron arms: at = the middle of its top edge on the wall.</summary>
    static void Awning(Mason m, Vector3 at, float w, Color a, Color b)
    {
        const int n = 6;
        for (int i = 0; i < n; i++)
        {
            float l = -w * 0.5f + w * i / n, r = l + w / n; var c = i % 2 == 0 ? a : b;
            Vector3 A = at + new Vector3(l, -0.62f, 1.25f), B = at + new Vector3(r, -0.62f, 1.25f), T = at + new Vector3(r, 0f, 0f), S = at + new Vector3(l, 0f, 0f);
            m.Quad(A, B, T, S, c, Pat.Plain); m.Quad(B, A, S, T, c, Pat.Plain, 0.55f, 0.45f);
            m.Quad(A + Vector3.Down * 0.24f, B + Vector3.Down * 0.24f, B, A, c, Pat.Plain); m.Quad(B + Vector3.Down * 0.24f, A + Vector3.Down * 0.24f, A, B, c, Pat.Plain, 0.6f, 0.6f);
        }
        foreach (float k in new[] { -1f, 1f }) m.Limb(new[] { at + new Vector3(k * w * 0.48f, -1f, 0f), at + new Vector3(k * w * 0.48f, -0.65f, 1.22f) }, 0.03f, 0.03f, Iron, Pat.Plain, 4);
    }

    /// <summary>Poles and reeds over a flat roof.</summary>
    static void Shade(Mason m, Vector3 at, float w, float d, float h, Color wood)
    {
        foreach (float x in new[] { -1f, 1f }) foreach (float z in new[] { -1f, 1f }) m.Drum(0.08f, 0.07f, h, at + new Vector3(x * w * 0.45f, 0f, z * d * 0.45f), wood, Pat.Plain, 5);
        foreach (float z in new[] { -1f, 1f }) m.Box(new(w, 0.12f, 0.12f), at + new Vector3(0f, h, z * d * 0.45f), wood, Pat.Boards);
        for (int i = 0; i < 13; i++) m.Box(new(m.R(0.2f, 0.3f), 0.05f, d + m.R(-0.3f, 0.3f)), at + new Vector3(-w * 0.5f + w * (i + 0.5f) / 13f, h + 0.1f, m.R(-0.1f, 0.1f)), C("#B39A5E").Darkened(m.R(0f, 0.3f)), Pat.Thatch, 1f, 1f, new(0f, m.R(-0.04f, 0.04f), 0f));
    }

    // ------------------------------------------------------------------ before there is a house
    /// <summary>Burnt walls standing at whatever height the night left them, roof timbers down among them, roots over the top.</summary>
    public static void Ruin(Mason m, Style s, int seed)
    {
        int no = seed / 50 % 14;
        Color Burn(string hex, float k) => C(hex).Lerp(Char, k);
        var wall = Burn(s.Up[no % s.Up.Length], 0.72f); var low = Burn(s.Low, 0.6f); var wood = C("#241A17");
        float phase = m.R(0f, 6f);
        for (int q = 0; q < 4; q++)
        {
            int side = q;
            Side(m, side, W, D, run =>
            {
                int n = Mathf.RoundToInt(run / 0.9f); float step = run / n;
                for (int i = 0; i < n; i++)
                {
                    float u = -run * 0.5f + step * (i + 0.5f), k = Mathf.Abs(u) / (run * 0.5f);
                    float h = 2.1f + 2.3f * k * k + 1.1f * Mathf.Sin(u * 1.3f + phase + side * 1.9f) + m.R(-0.5f, 0.6f);
                    h = Mathf.Clamp(h, 1.2f, 5.4f);
                    bool hole = i % 3 == 1 && k < 0.85f;   // a window with nothing behind it
                    if (hole) { m.Box(new(step + 0.02f, 1.0f, 0.5f), new(u, 0.5f, -0.25f), low, s.LowPat, 0.55f, 0.9f); if (h > 2.7f) m.Box(new(step + 0.02f, h - 2.4f, 0.5f), new(u, 2.4f + (h - 2.4f) * 0.5f, -0.25f), wall, s.UpPat, 0.6f, 1.1f, new(0f, 0f, 0f)); continue; }
                    m.Box(new(step + 0.02f, h, 0.5f), new(u, h * 0.5f, -0.25f), h < 2.4f ? low : wall, h < 2.4f ? s.LowPat : s.UpPat, 0.5f, 1.05f);
                    if (m.Chance(0.6f)) m.Box(new(step * m.R(0.3f, 0.6f), m.R(0.2f, 0.5f), 0.45f), new(u + m.R(-0.2f, 0.2f), h + 0.1f, -0.25f), wall.Lightened(0.05f), s.UpPat, 1f, 1f, new(0f, 0f, m.R(-0.3f, 0.3f)));
                }
            });
        }
        // what fell inside: a heap that fills the shell, the ridge across it, rafters every way
        m.Ball(new(4.6f, 1.7f, 4.1f), new(0f, 0.3f, 0f), Char.Lightened(0.03f), Pat.Earth, sides: 12, rings: 6, rough: 0.16f);
        for (int i = 0; i < 9; i++)
        {
            Vector3 a = new(m.R(-4f, 4f), m.R(0.8f, 1.6f), m.R(-3.4f, 3.4f)), b = new(m.R(-4.6f, 4.6f), m.R(2.6f, 5.6f), m.R(-3.8f, 3.8f));
            m.Limb(new[] { a, b }, 0.16f, 0.13f, wood, Pat.Plain, 4);
        }
        for (int i = 0; i < 4; i++)
        {   // half the roof's bones still stand over one end
            float x = (no % 2 == 0 ? 1f : -1f) * (4.6f - i * 1.15f), peak = 6.8f - i * 0.35f;
            foreach (float k in new[] { -1f, 1f }) if (i < 3 || k > 0f) m.Limb(new Vector3[] { new(x, 3.6f - i * 0.5f, k * 4.3f), new(x, peak, 0f) }, 0.13f, 0.12f, wood, Pat.Plain, 4);
        }
        m.Limb(new Vector3[] { new((no % 2 == 0 ? 1f : -1f) * 4.9f, 6.8f, 0f), new((no % 2 == 0 ? 1f : -1f) * 0.6f, 5.4f, 0.2f) }, 0.16f, 0.1f, wood, Pat.Plain, 4);
        for (int i = 0; i < 16; i++) { float a = m.R(0f, Mathf.Tau), r = m.R(1f, 1.32f), z = m.R(0.25f, 0.7f); m.Box(new(z, z * 0.7f, z * 0.8f), new(Mathf.Sin(a) * r * W * 0.5f, 0.2f, Mathf.Cos(a) * r * D * 0.5f), i % 3 == 0 ? low : wall, i % 2 == 0 ? s.UpPat : Pat.Plain, 0.8f, 1f, new(m.R(-0.5f, 0.5f), m.R(0f, 3f), m.R(-0.5f, 0.5f))); }
        // the growth: out of the ground by the door, up the walls and over
        for (int i = 0; i < 9; i++)
        {
            float a = i < 5 ? m.R(-0.9f, 0.9f) : m.R(0f, Mathf.Tau); var dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
            var foot = new Vector3(dir.X * 6.6f, 0f, dir.Z * 6.1f);
            var lip = new Vector3(dir.X * 5.1f, m.R(2.4f, 4.4f), dir.Z * 4.6f); var turn = new Vector3(dir.Z, 0f, -dir.X) * m.R(-1.6f, 1.6f);
            var pts = new[] { foot, foot.Lerp(lip, 0.35f) + dir * 0.7f + turn * 0.3f, foot.Lerp(lip, 0.75f) + dir * 0.35f + turn * 0.7f, lip + turn, lip * 0.62f + turn * 1.2f + Vector3.Up * (lip.Y * 0.38f + 0.7f), lip * 0.3f + turn + Vector3.Up * lip.Y * 0.3f };
            m.Limb(pts, m.R(0.26f, 0.4f), 0.06f, C("#2C1C36"), Pat.Earth, 6);
            for (int k = 0; k < 3; k++) { var o = pts[1 + k]; m.Limb(new[] { o, o + dir * 0.5f + Vector3.Up * m.R(0.3f, 0.7f) + turn * 0.3f }, 0.07f, 0.005f, C("#3A2348"), Pat.Plain, 4); }
            if (i % 2 == 0) m.Ball(new(0.13f, 0.18f, 0.13f), pts[2] + dir * 0.3f, Violet, glow: true, sides: 6, rings: 4);
        }
    }

    /// <summary>Swept and squared off: the old walls cut to a course with clean stone on them, scaffold up, the new house's stuff
    /// stacked by. Promised: its frame stands already, in fresh timber.</summary>
    public static void Cleared(Mason m, Style s, int seed, bool promised)
    {
        int no = seed / 50 % 14; var wall = C(s.Up[no % s.Up.Length]); var old = wall.Lerp(C("#5D5650"), 0.45f); var low = C(s.Low).Lerp(C("#5D5650"), 0.3f);
        for (int q = 0; q < 4; q++)
        {
            int side = q;
            Side(m, side, W, D, run =>
            {
                int n = Mathf.RoundToInt(run / 1.25f); float step = run / n;
                for (int i = 0; i < n; i++)
                {
                    float u = -run * 0.5f + step * (i + 0.5f), h = side == 0 && Mathf.Abs(u) < 0.95f ? 0.3f : 1.5f + (i * 7 + side * 3) % 4 * 0.28f + (promised ? 0.7f : 0f);
                    m.Box(new(step, Mathf.Min(h, 1.3f), 0.46f), new(u, Mathf.Min(h, 1.3f) * 0.5f, -0.23f), low, s.LowPat, 0.75f, 1f);
                    if (h > 1.3f) m.Box(new(step, h - 1.3f, 0.44f), new(u, 1.3f + (h - 1.3f) * 0.5f, -0.23f), wall.Lightened(0.1f), s.UpPat);
                }
            });
        }
        m.Quad(new(-W * 0.48f, 0.24f, D * 0.48f), new(W * 0.48f, 0.24f, D * 0.48f), new(W * 0.48f, 0.24f, -D * 0.48f), new(-W * 0.48f, 0.24f, -D * 0.48f), C("#8E8068"), Pat.Boards);
        // scaffold across the front corner and one end
        foreach (int side in new[] { 0, no % 2 == 0 ? 1 : 3 })
            Side(m, side, W, D, run =>
            {
                float from = side == 0 ? (no % 2 == 0 ? 0.6f : -run * 0.5f) : -run * 0.5f, len = side == 0 ? run * 0.5f - 0.6f : run;
                int n = Mathf.Max(2, Mathf.RoundToInt(len / 2.2f));
                for (int i = 0; i <= n; i++) foreach (float z in new[] { 0.35f, 1.35f }) m.Drum(0.065f, 0.055f, 5.3f + (i + no) % 3 * 0.35f, new(from + len * i / n, 0.1f, z), Fresh.Darkened(0.15f), Pat.Plain, 5);
                foreach (float y in new[] { 2.15f, 4.2f })
                {
                    foreach (float z in new[] { 0.35f, 1.35f }) m.Box(new(len + 0.5f, 0.09f, 0.09f), new(from + len * 0.5f, y - 0.1f, z), Fresh.Darkened(0.2f), Pat.Boards);
                    for (int i = 0; i < 4; i++) m.Box(new(len + m.R(-0.3f, 0.4f), 0.06f, 0.26f), new(from + len * 0.5f, y, 0.42f + i * 0.29f), Fresh.Darkened(m.R(0f, 0.25f)), Pat.Boards);
                }
                m.Limb(new Vector3[] { new(from, 0.2f, 1.4f), new(from + len / n, 4.2f, 1.4f) }, 0.05f, 0.05f, Fresh.Darkened(0.25f), Pat.Plain, 4);
            });
        // stacks: the district's stone, and boards
        float sx = no % 2 == 0 ? -1f : 1f;
        for (int j = 0; j < 3; j++) for (int i = 0; i < 4 - j; i++) m.Box(new(0.62f, 0.3f, 0.5f), new(sx * 3.3f + (i - (3 - j) * 0.5f) * 0.68f, 0.35f + j * 0.32f, D * 0.5f + 1.1f), wall.Lightened(m.R(0f, 0.12f)), Pat.Plain, 0.85f);
        for (int j = 0; j < 4; j++) m.Box(new(2.6f, 0.11f, 0.85f), new(-sx * 1.2f, 0.3f + j * 0.13f, -D * 0.5f - 0.9f), Fresh.Darkened(m.R(0f, 0.2f)), Pat.Boards);
        if (!promised) return;
        float eave = 4.4f, peak = 7f;
        for (int i = 0; i <= 4; i++)
        {
            float x = -W * 0.5f + 0.25f + (W - 0.5f) * i / 4f;
            foreach (float k in new[] { -1f, 1f }) { m.Box(new(0.2f, eave - 1.6f, 0.2f), new(x, 1.6f + (eave - 1.6f) * 0.5f, k * (D * 0.5f - 0.24f)), Fresh, Pat.Planks); m.Limb(new Vector3[] { new(x, eave, k * (D * 0.5f - 0.1f)), new(x, peak, 0f) }, 0.11f, 0.11f, Fresh, Pat.Plain, 4); }
            m.Box(new(0.16f, 0.18f, D - 0.4f), new(x, eave, 0f), Fresh, Pat.Boards);
        }
        foreach (var (y, z) in new[] { (eave, D * 0.5f - 0.24f), (eave, -D * 0.5f + 0.24f), (peak, 0f) }) m.Box(new(W, 0.2f, 0.2f), new(0f, y, z), Fresh, Pat.Boards);
        Lantern(m, new(3.4f, 1.72f, D * 0.5f + 1.62f), "#FFE0A0", 1f);
    }

    // ------------------------------------------------------------------ the ground and the lane
    /// <summary>One thing the ground is asked about: 0 = blighted, 0.5 = cleared, 1 = lived in, by the plot nearest a spot.</summary>
    public static void Ground(Mason m, Style s, float length, float side, IReadOnlyList<(Vector2 at, float life)> plots, float top, bool full)
    {
        float hx = length * 0.5f, reach = plots.Max(p => Mathf.Abs(p.at.Y)) + 6f; const float step = 1.25f;
        float Life(float x, float z)
        {   // near neighbours blend; the whole lane counts once the street is full
            float sum = 0f, all = 0f;
            foreach (var (at, life) in plots) { float d = (at - new Vector2(x, z)).LengthSquared(), k = 1f / (d * d + 60f); sum += k * life; all += k; }
            return full ? 1f : sum / all;
        }
        // how far outside the paved shape (lane and yards) a spot is
        float Out(float x, float z)
        {   // and the corner by the lantern, where people coming home wait
            float lane = Mathf.Max(Mathf.Abs(x) - hx, Mathf.Abs(z) - side), best = Mathf.Min(lane, new Vector2(x + hx - 0.8f, z + side + 1.4f).Length() - 3f);
            foreach (var (at, _) in plots) best = Mathf.Min(best, Mathf.Max(Mathf.Abs(x - at.X) - 6f, Mathf.Abs(z - at.Y) - 5.6f));
            return best;
        }
        var burnt = C("#17121A"); var earth = C(s.Earth); var bare = earth.Lerp(C("#6A6258"), 0.5f);
        Color Tone(float life) => life < 0.5f ? burnt.Lerp(bare, life * 2f) : bare.Lerp(earth.Lightened(0.05f), life * 2f - 1f);
        int nx = Mathf.CeilToInt((hx + 5f) / step), nz = Mathf.CeilToInt((reach + 5f) / step);
        float Hash(int a, int b) => Mathf.PosMod(Mathf.Sin(a * 12.99f + b * 78.23f) * 43758.55f, 1f);
        var pts = new (Vector3 p, Color c, float o)[nx * 2 + 1, nz * 2 + 1];
        for (int i = 0; i <= nx * 2; i++) for (int j = 0; j <= nz * 2; j++)
            {
                float x = (i - nx) * step, z = (j - nz) * step, o = Out(x, z) + (Hash(i, j) - 0.5f) * 0.7f, life = Life(x, z);
                float y = o < 1.6f ? top - 0.008f : Mathf.Lerp(top - 0.008f, -0.1f, Mathf.Clamp((o - 1.6f) / 1.2f, 0f, 1f));
                pts[i, j] = (new Vector3(x, y, z), Tone(life).Lerp(C("#3E4A2B"), Mathf.Clamp(o - 0.6f, 0f, 1.6f) * 0.4f * Mathf.Min(1f, life * 1.4f)).Darkened(Hash(j, i) * 0.12f), o);
            }
        for (int i = 0; i < nx * 2; i++) for (int j = 0; j < nz * 2; j++)
            {
                var (a, b, c, d) = (pts[i, j + 1], pts[i + 1, j + 1], pts[i + 1, j], pts[i, j]);
                if (Mathf.Min(Mathf.Min(a.o, b.o), Mathf.Min(c.o, d.o)) > 3.8f) continue;
                m.Blend(a.p, b.p, c.p, d.p, a.c, b.c, c.c, d.c, Pat.Earth);
            }
        // the lane's paving, a strip at a time: clean where somebody lives beside it, cracked and black where nobody can
        var pave = C(s.Pave); int cols = Mathf.RoundToInt(length / 2f); float sw = length / cols, zed = side - 0.5f;
        for (int i = 0; i < cols; i++)
        {
            float x0 = -hx + sw * i, x1 = x0 + sw;
            foreach (float k in new[] { -1f, 1f })
            {
                float life = Life((x0 + x1) * 0.5f, k * side * 0.9f), l0 = Life(x0, k * side * 0.9f), l1 = Life(x1, k * side * 0.9f), z0 = k > 0f ? zed : 0f, z1 = k > 0f ? 0f : -zed;
                Color P(float l) => pave.Lerp(C("#241E28"), Mathf.Clamp(1f - l * 1.25f, 0f, 0.88f));
                m.Blend(new(x0, top, z0), new(x1, top, z0), new(x1, top, z1), new(x0, top, z1), P(l0), P(l1), P(l1), P(l0), s.PavePat);
                if (life < 0.38f)
                {   // it has split, and what is under it shows
                    var p = new Vector3(m.R(x0, x1), top + 0.02f, k * m.R(0.6f, side - 1f));
                    float turn = m.R(0f, Mathf.Tau);
                    for (int q = 0; q < 6; q++)
                    {   // a split runs on, a little off its line each time
                        turn += m.R(-0.7f, 0.7f);
                        var n = p + new Vector3(Mathf.Sin(turn), 0f, Mathf.Cos(turn)) * m.R(0.35f, 0.8f);
                        if (Mathf.Abs(n.X) > hx - 0.2f || Mathf.Abs(n.Z) > zed - 0.2f) break;
                        m.Seam(p, n, Vector3.Up, 0.075f - q * 0.008f, Violet.Darkened(0.2f + q * 0.09f)); p = n;
                    }
                    if (m.Chance(0.6f)) m.Box(new(m.R(0.5f, 1f), 0.16f, m.R(0.5f, 0.8f)), new(m.R(x0, x1), top + 0.07f, k * m.R(0.8f, side - 0.8f)), P(0.1f), Pat.Plain, 0.7f, 1f, new(m.R(-0.2f, 0.2f), m.R(0f, 3f), m.R(-0.2f, 0.2f)));
                }
                else
                {   // a kerb of cut stone comes back with the people
                    m.Box(new(sw * 0.96f, 0.16f, 0.34f), new((x0 + x1) * 0.5f, top + 0.03f, k * zed), pave.Lightened(life > 0.7f ? 0.22f : 0.02f), Pat.Plain, 0.8f);
                }
            }
        }
        if (full)
        {   // the district's own line down the middle of a street that is whole
            var line = C(s.Accent).Lerp(pave.Lightened(0.2f), 0.45f);
            foreach (float k in new[] { -1f, 1f }) for (int i = 0; i < cols * 2; i++) { float x = -hx + sw * 0.5f * (i + 0.5f); if (Mathf.Abs(x) > 3.2f) m.Box(new(sw * 0.46f, 0.03f, 0.16f), new(x, top + 0.012f, k * 0.55f), line); }
        }
    }

    /// <summary>What hangs over and stands in a street that is lived in again: lamps on ropes, tubs and trees, each district's own.</summary>
    public static void Festoon(Mason m, Style s, float length, float side, float top)
    {
        float k = length / 46f, y = top + 5.3f;
        var xs = new[] { -20f, -12.5f, -4.5f, 4.5f, 12.5f, 20f };
        for (int i = 0; i < xs.Length; i++) foreach (float z in new[] { -1f, 1f }) if ((i % 2 == 0) == (z < 0f) || i is 0 or 5) Standard(m, s, new(xs[i] * k, top, z * (side - 0.55f)), 5.4f);
        for (int i = 0; i + 1 < xs.Length; i++) { float z = i % 2 == 0 ? -1f : 1f; m.LampString(new(xs[i] * k, y, z * (side - 0.55f)), new(xs[i + 1] * k, y, -z * (side - 0.55f)), 0.75f, 8, RopeCol, C(s.Light)); }
        foreach (int i in new[] { 0, 5 }) m.LampString(new(xs[i] * k, y, -(side - 0.55f)), new(xs[i] * k, y, side - 0.55f), 0.6f, 7, RopeCol, C(s.Light));
        foreach (float x in new[] { -16f, -9.5f, 9.5f, 16f }) foreach (float z in new[] { -1f, 1f }) if ((x > 0f) == (z > 0f)) Tub(m, s, new(x * k, top, z * (side - 0.75f)));
    }

    /// <summary>An iron post the ropes hang from, with the district's enamel plate on it.</summary>
    public static void Standard(Mason m, Style s, Vector3 at, float h)
    {
        m.Drum(0.2f, 0.13f, 0.5f, at, Iron.Lightened(0.05f), Pat.Metal, 8); m.Drum(0.075f, 0.055f, h, at, Iron, Pat.Metal, 6);
        m.Ball(new(0.11f, 0.16f, 0.11f), at + Vector3.Up * (h + 0.08f), C("#B08A48"), Pat.Metal, sides: 6, rings: 4);
        m.Box(new(0.52f, 0.68f, 0.05f), at + new Vector3(0f, 2.9f, 0f), C("#E9E1CC")); m.Box(new(0.43f, 0.59f, 0.07f), at + new Vector3(0f, 2.9f, 0f), Plate(s));
    }
    static Color Plate(Style s) => s.Id switch { "veinworks" => C("#1F6F80"), "lumen_ring" => C("#2F7566"), "crown_terraces" => C("#2B3B5C"), _ => C(s.Accent) };

    static void Tub(Mason m, Style s, Vector3 at)
    {
        switch (s.Id)
        {
            case "crown_terraces" or "lumen_ring" or "civic_heart":
                m.Box(new(0.95f, 0.75f, 0.95f), at + Vector3.Up * 0.37f, C(s.Trim), Pat.Plain, 0.75f); m.Box(new(1.08f, 0.1f, 1.08f), at + Vector3.Up * 0.75f, C(s.Trim));
                if (s.Id == "crown_terraces") { m.Drum(0.05f, 0.05f, 0.9f, at + Vector3.Up * 0.75f, C("#5A4630")); m.Ball(new(0.58f, 0.58f, 0.58f), at + Vector3.Up * 1.95f, C("#3C5934"), Pat.Earth, sides: 9, rings: 6, rough: 0.05f); }
                else for (int i = 0; i < 7; i++) m.Ball(new(0.26f, 0.3f, 0.26f), at + new Vector3(m.R(-0.3f, 0.3f), 0.95f + m.R(0f, 0.3f), m.R(-0.3f, 0.3f)), i % 3 == 0 ? C("#E3B64A") : Leaf, Pat.Earth, sides: 5, rings: 4, rough: 0.2f);
                break;
            case "veinworks" or "citadel_spine":   // no soil to spare here: a crystal in a cage, or a fire basket
                m.Drum(0.5f, 0.42f, 0.55f, at, C(s.Low), Pat.Ashlar, 8);
                if (s.Id == "veinworks") foreach (var (o, h) in new[] { (Vector3.Zero, 1.1f), (new Vector3(0.2f, 0f, 0.1f), 0.7f), (new Vector3(-0.18f, 0f, 0.12f), 0.6f) }) m.Lamp(new(0.17f, h, 0.17f), at + o + Vector3.Up * (0.5f + h * 0.5f), C(s.Accent).Darkened(0.25f), new(o.Z * 1.2f, 0.6f, -o.X * 1.2f));
                else { m.Drum(0.2f, 0.46f, 0.5f, at + Vector3.Up * 0.55f, Iron, Pat.Metal, 8); m.Ball(new(0.32f, 0.42f, 0.32f), at + Vector3.Up * 1.15f, C("#FF9A3C"), glow: true, sides: 7, rings: 4); }
                break;
            default:   // a half barrel or a clay pot with something growing in it
                m.Drum(0.4f, 0.5f, 0.55f, at, s.Id == "dustveil" ? C("#A3603A") : C("#6A4C30"), s.Id == "dustveil" ? Pat.Plaster : Pat.Planks, 9);
                if (s.Id == "parkside") { m.Drum(0.09f, 0.06f, 1.7f, at + Vector3.Up * 0.5f, C("#5A4630")); for (int i = 0; i < 6; i++) m.Ball(new(0.55f, 0.5f, 0.55f), at + new Vector3(m.R(-0.45f, 0.45f), 2.3f + m.R(-0.3f, 0.5f), m.R(-0.45f, 0.45f)), Leaf.Lerp(C("#7A9A44"), m.R(0f, 0.7f)), Pat.Earth, sides: 6, rings: 4, rough: 0.2f); }
                else for (int i = 0; i < 8; i++) m.Limb(new[] { at + Vector3.Up * 0.5f, at + new Vector3(m.R(-0.25f, 0.25f), m.R(0.9f, 1.2f), m.R(-0.25f, 0.25f)), at + new Vector3(m.R(-0.6f, 0.6f), m.R(1f, 1.5f), m.R(-0.6f, 0.6f)) }, 0.07f, 0.02f, Leaf.Lerp(s.Id == "dustveil" ? C("#9AA05A") : C("#5E7A3A"), m.R(0.2f, 1f)), Pat.Earth, 3);
                break;
        }
    }

    /// <summary>The street's name on an enamel plate between two iron posts, facing whoever walks in from -X.</summary>
    public static void NamePlate(Mason m, Style s, Vector3 at, float wide, bool full)
    {
        foreach (float z in new[] { -1f, 1f }) { m.Drum(0.13f, 0.09f, 0.4f, at + new Vector3(0f, 0f, z * wide * 0.5f), Iron, Pat.Metal, 7); m.Drum(0.055f, 0.045f, 2.75f, at + new Vector3(0f, 0f, z * wide * 0.5f), Iron, Pat.Metal, 6); m.Ball(new(0.08f, 0.1f, 0.08f), at + new Vector3(0f, 2.8f, z * wide * 0.5f), full ? C("#CBA13F") : Iron, Pat.Metal, sides: 6, rings: 4); }
        m.Box(new(0.05f, 0.74f, wide + 0.04f), at + Vector3.Up * 2.2f, full ? C("#E9E1CC") : C("#6A6460")); m.Box(new(0.08f, 0.62f, wide - 0.1f), at + Vector3.Up * 2.2f, full ? Plate(s) : Plate(s).Lerp(Char, 0.6f));
    }

    // ------------------------------------------------------------------ buildings to break into
    /// <summary>The outside of a building the player gets into, in its district's stone. The shell's walls are CSG with real holes in
    /// them: whatever would cover a hole (<paramref name="holes"/>, in the building's frame) is left off. Front faces -Z.</summary>
    public static void Outside(Mason m, Style s, string kind, float w, float d, float h, float roof, IReadOnlyList<float> rows, IReadOnlyList<Aabb> holes, Aabb? door)
    {
        var trim = C(s.Trim); var up = C(s.Up[0]); var low = C(s.Low); float baseH = Mathf.Min(0.9f, h * 0.2f);
        bool Clear(Aabb b, float room) => !holes.Any(c => c.Grow(room).Intersects(b));
        for (int q = 0; q < 4; q++)
        {
            int side = q; float yaw = q * Mathf.Pi * 0.5f; var b = new Basis(Vector3.Up, yaw); float off = (q % 2 == 0 ? d : w) * 0.5f;
            Aabb World(Vector3 at, Vector3 size) { var c = b * (at + new Vector3(0f, 0f, off)); var e = (b * size).Abs(); return new Aabb(c - e * 0.5f, e); }
            Side(m, side, w, d, run =>
            {
                void Try(Vector3 at, Vector3 size, Color c, Pat p, float room = 0.02f, float lo = 0.8f) { if (Clear(World(at, size), room)) m.Box(size, at, c, p, lo); }
                int n = Mathf.RoundToInt(run / 0.8f); float st = run / n;
                for (int i = 0; i < n; i++)
                {   // plinth, a course at mid height, a cornice: in short lengths, so a door only takes what it needs
                    float u = -run * 0.5f + st * (i + 0.5f);
                    Try(new(u, baseH * 0.5f, 0.09f), new(st, baseH, 0.18f), low.Darkened(0.15f), Pat.Ashlar, 0.02f, 0.6f);
                    if (h > 5f) Try(new(u, h * 0.5f, 0.07f), new(st, 0.2f, 0.14f), trim, s.TrimPat == Pat.Planks ? Pat.Boards : s.TrimPat);
                    Try(new(u, h - 0.17f, 0.12f), new(st, 0.3f, 0.24f), trim, s.TrimPat == Pat.Planks ? Pat.Boards : s.TrimPat);
                }
                int bays = Mathf.Max(2, Mathf.RoundToInt(run / 3.1f)); float bay = run / bays;
                for (int i = 0; i <= bays; i++)
                {   // piers: timber posts, or stone ones that stand out
                    float u = Mathf.Lerp(-run * 0.5f + 0.2f, run * 0.5f - 0.2f, i / (float)bays); bool stone = s.TrimPat != Pat.Planks; int cuts = Mathf.CeilToInt(h / 0.6f);
                    for (int k = 0; k < cuts; k++) Try(new(u, h * (k + 0.5f) / cuts, stone ? 0.1f : 0.05f), new(stone ? (k % 2 == 0 ? 0.62f : 0.5f) : 0.24f, h / cuts, stone ? 0.2f : 0.12f), stone ? low.Lightened(0.1f) : trim, stone ? Pat.Plain : Pat.Planks, 0.02f, stone ? 0.88f : 1f);
                }
                foreach (float y in rows) for (int i = 0; i < bays; i++)
                    {
                        float u = -run * 0.5f + bay * (i + 0.5f); if ((i + side) % 4 == 2) continue;
                        float ww = s.Id == "veinworks" ? 1.7f : 1.05f, wh = Mathf.Min(1.35f, (h - y) * 1.5f);
                        if (!Clear(World(new(u, y, 0.1f), new(ww + 1.3f, wh + 0.6f, 0.4f)), 0.15f)) continue;
                        Window(m, new(u, y, 0f), ww, wh, s, s.Id == "veinworks" ? Win.Grid : kind is "guardhouse" or "tally_house" or "weigh_house" or "vein_tally" ? Win.Bars : Win.Shutters, trim);
                    }
            });
        }
        if (door is { } g)
        {   // the way in everybody uses: a frame, a hood over it, a lamp to each side
            m.Frame(new Vector3(g.GetCenter().X, g.Position.Y, -d * 0.5f), Mathf.Pi, () =>
            {
                float x = g.Size.X * 0.5f, y = g.Size.Y;
                foreach (float k in new[] { -1f, 1f }) { m.Box(new(0.34f, y + 0.1f, 0.34f), new(k * (x + 0.18f), y * 0.5f, 0.14f), trim, s.TrimPat == Pat.Planks ? Pat.Planks : Pat.Plain, 0.75f); Lantern(m, new(k * (x + 0.72f), y * 0.78f, 0.45f), s.Light, 1.15f); }
                m.Box(new(g.Size.X + 1.1f, 0.34f, 0.42f), new(0f, y + 0.18f, 0.18f), trim, s.TrimPat == Pat.Planks ? Pat.Boards : Pat.Plain, 0.8f);
            });
        }
        if (roof > 0f)
        {   // eaves, courses of tile, two small gabled lights in the slope
            Pitched(m, w, d, h, roof, 0.8f, C(s.RoofCol), s.RoofPat, up, s.UpPat, trim, 8);
            foreach (float x in new[] { -w * 0.24f, w * 0.24f }) m.Frame(new(x, 0f, 0f), Mathf.Pi, () => Dormer(m, s, new(0f, h + roof * 0.28f, d * 0.5f * 0.74f), up, trim, 1.6f, 1.3f));
        }
        else
        {   // a flat roof people walk on: only a coping, outside the edge and under the walking height
            foreach (int q in new[] { 0, 1, 2, 3 })
            {
                float run = q % 2 == 0 ? w : d, off = (q % 2 == 0 ? d : w) * 0.5f; var b = new Basis(Vector3.Up, q * Mathf.Pi * 0.5f); int n = Mathf.RoundToInt(run / 1.6f); float st = (run + 0.5f) / n;
                for (int i = 0; i < n; i++)
                {
                    Vector3 at = new(-run * 0.5f - 0.25f + st * (i + 0.5f), h - 0.02f, 0.2f), size = new(st, 0.16f, 0.3f), c = b * (at + new Vector3(0f, 0f, off)), e = (b * size).Abs();
                    if (Clear(new Aabb(c - e * 0.5f, e), 0.01f)) Side(m, q, w, d, _ => m.Box(size, at, trim.Darkened(0.1f), s.TrimPat == Pat.Planks ? Pat.Boards : Pat.Plain, 0.7f));
                }
            }
        }
        Trade(m, s, kind, w, d, h, at => Clear(at, 0.1f));
    }

    /// <summary>What the place does, told from the street.</summary>
    static void Trade(Mason m, Style s, string kind, float w, float d, float h, Func<Aabb, bool> clear)
    {
        void Hung(int side, float u, Vector3 size, float y, float z, Color c, Pat p) { var b = new Basis(Vector3.Up, side * Mathf.Pi * 0.5f); var at = b * new Vector3(u, y, z + (side % 2 == 0 ? d : w) * 0.5f); var e = (b * size).Abs(); if (clear(new Aabb(at - e * 0.5f, e))) Side(m, side, w, d, _ => m.Box(size, new(u, y, z), c, p, 0.8f)); }
        switch (kind)
        {
            case "guardhouse":   // the Ring watch: green enamel shields along the front, iron crest on the ridge
                foreach (float u in new[] { -5.6f, 5.6f }) { Hung(2, u, new(1.1f, 1.5f, 0.08f), 3f, 0.26f, C("#E9E1CC"), Pat.Plain); Hung(2, u, new(0.94f, 1.34f, 0.1f), 3f, 0.27f, C("#2F7566"), Pat.Plain); Hung(2, u, new(0.12f, 0.9f, 0.13f), 3f, 0.27f, C("#CBA13F"), Pat.Metal); }
                break;
            case "soup_hall":   // long awnings and stacked bowls' worth of warmth: striped shade over the queue
                m.Frame(new(0f, 0f, -d * 0.5f), Mathf.Pi, () => { foreach (float u in new[] { -5.2f, 5.2f }) Awning(m, new(u, 3.55f, 0.02f), 4.6f, C("#A5562C"), C("#D9C79E")); });
                break;
            case "dye_yard":   // drying frames stand up over the wall with the day's colour on them
                foreach (int side in new[] { 0, 1, 2, 3 }) for (int i = 0; i < 4; i++)
                    {
                        float u = -9f + i * 5.4f; string dye = new[] { "#4F6F96", "#9C4F5C", "#B08A3E", "#6F7A84", "#4E7D6C" }[(i * 2 + side) % 5];
                        var b = new Basis(Vector3.Up, side * Mathf.Pi * 0.5f); var at = b * new Vector3(u, 2.9f, 0.35f + (side % 2 == 0 ? d : w) * 0.5f); var e = (b * new Vector3(3f, 5.4f, 0.3f)).Abs();
                        if (!clear(new Aabb(at - e * 0.5f, e))) continue;
                        Side(m, side, w, d, _ =>
                        {
                            foreach (float k in new[] { -1f, 1f }) m.Drum(0.09f, 0.07f, 5.3f, new(u + k * 1.4f, 0f, 0.35f), C("#5A4430"), Pat.Planks, 5);
                            foreach (float y in new[] { 5.1f, 3.6f }) m.Box(new(3.1f, 0.1f, 0.1f), new(u, y, 0.35f), C("#5A4430"), Pat.Boards);
                            for (int k = 0; k < 3; k++) m.Box(new(0.78f, m.R(1.7f, 2.3f), 0.05f), new(u - 0.86f + k * 0.86f, 4.05f, 0.35f + (k % 2) * 0.05f), C(dye).Lightened(k * 0.07f), Pat.Plain, 0.8f, 1.05f);
                        });
                    }
                break;
            case "pens":   // sharpened stakes over the wall and iron hoops: something strong is kept here
                foreach (int side in new[] { 0, 1, 2, 3 })
                {
                    float run = side % 2 == 0 ? w : d;
                    for (float u = -run * 0.5f + 0.4f; u < run * 0.5f; u += 0.8f)
                    {
                        float top = h + m.R(0.35f, 1.15f), lean = m.R(-0.05f, 0.05f); var size = new Vector3(0.4f, top, 0.4f);
                        var b = new Basis(Vector3.Up, side * Mathf.Pi * 0.5f); var at = b * new Vector3(u, top * 0.5f, 0.3f + (side % 2 == 0 ? d : w) * 0.5f);
                        if (!clear(new Aabb(at - size * 0.5f, size))) continue;
                        var wood = C("#6A5038").Darkened(m.R(0f, 0.35f));
                        Side(m, side, w, d, _ => { m.Drum(0.2f, 0.16f, top - 0.45f, new(u, 0f, 0.3f), wood, Pat.Planks, 6, 0.65f, 1f, false); m.Drum(0.16f, 0.01f, 0.45f, new(u + lean, top - 0.45f, 0.3f), Fresh.Darkened(0.15f), Pat.Plain, 6); });
                        Hung(side, u, new(0.86f, 0.12f, 0.06f), h * 0.72f, 0.52f, Iron, Pat.Metal);
                    }
                }
                break;
            case "horn_loft":   // horns by the pair along the top of the wall, hides stretched on frames between them
                foreach (int side in new[] { 0, 1, 2, 3 })
                {
                    float run = side % 2 == 0 ? w : d; int i = 0;
                    for (float u = -run * 0.5f + 1.5f; u < run * 0.5f - 0.8f; u += 2.5f, i++)
                    {
                        var b = new Basis(Vector3.Up, side * Mathf.Pi * 0.5f); var at = b * new Vector3(u, 2.6f, 0.4f + (side % 2 == 0 ? d : w) * 0.5f); var e = (b * new Vector3(2.2f, 3.6f, 0.6f)).Abs();
                        if (!clear(new Aabb(at - e * 0.5f, e))) continue;
                        bool hide = i % 2 == 1; var bone = C("#D8C8A2").Darkened(m.R(0f, 0.25f)); float x = u;
                        Side(m, side, w, d, _ =>
                        {
                            if (hide)
                            {
                                foreach (float k in new[] { -1f, 1f }) m.Drum(0.07f, 0.06f, 3.9f, new(x + k * 0.95f, 0f, 0.3f), C("#5A4430"), Pat.Planks, 5);
                                foreach (float y in new[] { 1.1f, 3.75f }) m.Box(new(2.1f, 0.09f, 0.09f), new(x, y, 0.3f), C("#5A4430"), Pat.Boards);
                                m.Box(new(1.35f, 2.2f, 0.05f), new(x, 2.42f, 0.32f), C(i % 4 == 1 ? "#8A5A3C" : "#A98A66"), Pat.Plain, 0.75f, 1f);
                                m.Box(new(0.75f, 2.5f, 0.055f), new(x, 2.42f, 0.325f), C(i % 4 == 1 ? "#7A4C32" : "#977853"), Pat.Plain, 0.75f, 1f);
                                return;
                            }
                            m.Drum(0.13f, 0.11f, 3.5f, new(x, 0f, 0.3f), C("#5A4430"), Pat.Planks, 6);
                            foreach (float k in new[] { -1f, 1f }) m.Limb(new Vector3[] { new(x + k * 0.05f, 3.35f, 0.3f), new(x + k * 0.55f, 3.4f, 0.36f), new(x + k * 0.92f, 3.75f, 0.4f), new(x + k * 0.86f, 4.3f, 0.32f) }, 0.17f, 0.02f, bone, Pat.Plain, 6);
                        });
                    }
                }
                break;
            case "toll_house":   // the bar that shuts a road, stood up against the front, and its big seal
                m.Frame(new(0f, 0f, -d * 0.5f), Mathf.Pi, () =>
                {
                    const float u = 6.6f, z = 0.42f, len = 7.2f, step = len / 9f;
                    if (!clear(new Aabb(new(-u - 0.6f, 0f, -d * 0.5f - 0.9f), new(1.2f, len, 0.7f)))) return;
                    m.Box(new(0.7f, 1.1f, 0.6f), new(u, 0.55f, z), C("#8A8274"), Pat.Ashlar, 0.6f);
                    for (int i = 0; i < 9; i++) m.Box(new(0.24f, step, 0.2f), new(u, 0.9f + step * (i + 0.5f), z), i % 2 == 0 ? C("#D9CDB4") : C("#8E3B34"), Pat.Plain, 0.8f);
                    m.Lamp(new(0.26f, 0.34f, 0.26f), new(u, 0.9f + len + 0.2f, z), C(s.Light));
                });
                foreach (float u in new[] { -3.6f, 3.6f }) { Hung(2, u, new(0.95f, 0.95f, 0.08f), 3.35f, 0.24f, Iron, Pat.Metal); Hung(2, u, new(0.74f, 0.74f, 0.12f), 3.35f, 0.25f, C("#8E3B34"), Pat.Plain); Hung(2, u, new(0.5f, 0.12f, 0.15f), 3.35f, 0.26f, C("#CBA13F"), Pat.Metal); }
                break;
            case "buyers_rooms":   // money that would rather not be asked about: a dark canopy with lamps under it, polished brass
                m.Frame(new(2f, 0f, -d * 0.5f), Mathf.Pi, () =>
                {   // a flat canopy between the door and the plate, brass at the edge, small lamps under it
                    m.Box(new(6.4f, 0.12f, 1.5f), new(0f, 3.86f, 0.75f), C("#2E3F5C"), Pat.Plain, 0.7f); m.Box(new(6.5f, 0.09f, 1.56f), new(0f, 3.78f, 0.77f), C("#CBA13F"), Pat.Metal, 0.8f);
                    for (int i = 0; i < 5; i++) m.Lamp(new(0.13f, 0.08f, 0.13f), new(-2.4f + i * 1.2f, 3.7f, 1.3f), C(s.Light));
                });
                foreach (float u in new[] { -9.4f, 5.4f }) { Hung(2, u, new(1.15f, 0.8f, 0.06f), 2.1f, 0.22f, C("#CBA13F"), Pat.Metal); Hung(2, u, new(0.95f, 0.6f, 0.08f), 2.1f, 0.22f, C("#2E3F5C"), Pat.Plain); }
                Hung(2, 0f, new(w - 0.6f, 0.16f, 0.12f), 6.35f, 0.24f, C("#CBA13F"), Pat.Metal);
                break;
            case "vein_warehouse" or "vein_tally":   // brass feed along the wall with crystal in glass
                foreach (float u in new[] { -w * 0.5f + 1.2f, w * 0.5f - 1.2f }) { Hung(2, u, new(0.5f, 0.16f, 0.5f), 2.2f, 0.4f, C(s.Trim), Pat.Metal); Hung(2, u, new(0.5f, 0.16f, 0.5f), 3.5f, 0.4f, C(s.Trim), Pat.Metal); m.Frame(new(-u, 0f, -d * 0.5f), Mathf.Pi, () => { foreach (float q in new[] { 0f, 0.78f }) m.Lamp(new(0.2f, 1.05f, 0.2f), new(0f, 2.85f, 0.4f), C(s.Accent).Darkened(0.25f), new(0f, q, 0f)); foreach (float q in new[] { -0.22f, 0.22f }) m.Box(new(0.05f, 1.3f, 0.05f), new(q, 2.85f, 0.62f), Iron, Pat.Metal); }); }
                break;
            case "weigh_house" or "tally_house":   // a great pair of brass scales standing over the front, seen from streets away
                m.Frame(new(0f, h, -d * 0.5f - 0.12f), Mathf.Pi, () =>
                {
                    var brass = C("#CBA13F"); const float u = 4.4f, up = 2.7f;
                    m.Drum(0.34f, 0.2f, 0.4f, new(u, 0f, 0f), C(s.Trim), Pat.Plain, 8); m.Drum(0.1f, 0.08f, up, new(u, 0.1f, 0f), Iron, Pat.Metal, 7); m.Ball(new(0.17f, 0.22f, 0.17f), new(u, up + 0.25f, 0f), brass, Pat.Metal, sides: 7, rings: 5);
                    m.Box(new(3.3f, 0.13f, 0.13f), new(u, up - 0.1f, 0f), brass, Pat.Metal, 1f, 1f, new(0f, 0f, 0.09f));
                    foreach (float k in new[] { -1f, 1f }) { var e = new Vector3(u + k * 1.58f, up - 0.1f + k * 0.14f, 0f); foreach (float q in new[] { -0.45f, 0.45f }) m.Limb(new[] { e, e + new Vector3(q, -1.1f, 0f) }, 0.022f, 0.022f, Iron, Pat.Plain, 3); m.Drum(0.2f, 0.58f, 0.2f, e + Vector3.Down * 1.3f, brass, Pat.Metal, 10); }
                });
                break;
        }
    }

    /// <summary>What a shape inside or on a break-in building is made of, in the district's terms.</summary>
    static readonly Dictionary<string, ShaderMaterial> _walls = new();
    public static ShaderMaterial WallMat(Style s, string mat, bool shell, bool cut)
    {
        string key = $"{s.Id}/{mat}/{shell}/{cut}";
        if (_walls.TryGetValue(key, out var m)) return m;
        var (c, p) = cut ? (C("#8A8072"), Pat.Plaster)
            : shell ? mat == "timber" ? (C("#6E5238"), Pat.Planks) : mat == "brick" ? s.Id is "veinworks" or "lumen_ring" or "dustveil" ? (C(s.Up[0]), s.UpPat) : (C("#7E5440"), Pat.Brick) : (C(s.Up[0]), s.UpPat)
            : mat switch { "timber" => (C("#775A3C"), Pat.Boards), "brick" => (C("#7A4A38"), Pat.Brick), "cloth" => (C("#B8A888"), Pat.Plain), "plaster" => (C("#B8AC94"), Pat.Plaster), _ => (C("#8A8274"), Pat.Ashlar) };
        return _walls[key] = Mason.Wall(c, p);
    }
}
