using System;
using Godot;

namespace Remiris.Art;

/// <summary>[DRAFT - Claude] 12/30. The older city in the same nine styles as the rebuilt blocks: any house box, whatever its
/// size, becomes one Mason mesh and its lit panes. Lighter windows than a rebuilt house wears (these are seen by the
/// dozen), one or two of the district's signs, and everything a person can stand on stays inside the box it collides as.</summary>
public static partial class BlockLook
{
    /// <summary>`--old-city` brings the first kit houses back, for a before and after.</summary>
    public static bool OldCity { get; } = !System.Linq.Enumerable.Contains(OS.GetCmdlineUserArgs(), "--old-city");

    /// <summary><paramref name="size"/> = the box, feet at y 0, the front toward +Z.</summary>
    public static void CityHouse(Mason m, Style s, int seed, Vector3 size)
    {
        float w = size.X, d = size.Z; int no = Mathf.Abs(seed);
        var up = C(s.Up[no % s.Up.Length]).Darkened(m.R(0f, 0.08f)); var low = C(s.Low); var trim = C(s.Trim); var accent = C(s.Accent);
        var form = s.Roofs[no / 3 % s.Roofs.Length]; bool flat = form is Roof.Flat or Roof.Battle, planks = s.TrimPat == Pat.Planks;
        float narrow = Mathf.Min(w, d);
        // the roof stands inside the box's top; a low box keeps a full ground floor under it
        float roof = flat ? 1.2f : Mathf.Min(Mathf.Min(narrow * (form == Roof.Saw ? 0.2f : form == Roof.Twin ? 0.36f : 0.42f), s.Pitch * m.R(0.9f, 1.35f)), Mathf.Max(0.8f, size.Y - 3.2f));
        bool attic = s.Id == "dustveil" && size.Y > 9f && narrow > 8f; if (attic) roof = 3.2f;
        float tall = Mathf.Max(3f, size.Y - roof);
        int floors = Mathf.Max(1, Mathf.RoundToInt(tall / s.Storey)); float storey = tall / floors;
        bool jetty = s.Id is "warrenrow" or "inkward" && floors > 1 && no % 3 != 2; float push = jetty ? 0.3f : 0f;
        float first = Mathf.Min(storey, tall);
        m.Box(new(w - push * 2f, first, d - push * 2f), new(0f, first * 0.5f, 0f), low.Lerp(up, s.LowPat == s.UpPat ? 0.5f : 0f), s.LowPat, 0.62f, 1f);
        if (floors > 1) m.Box(new(w, tall - first, d), new(0f, (tall + first) * 0.5f, 0f), up, s.UpPat, 0.97f, 0.86f);
        m.Box(new(w - push * 2f + 0.24f, 0.6f, d - push * 2f + 0.24f), new(0f, 0.3f, 0f), low.Darkened(0.18f), Pat.Ashlar, 0.6f);
        float bay = s.Id switch { "veinworks" => 4.4f, "inkward" => 2.7f, "civic_heart" => 3.4f, "citadel_spine" => 4f, _ => 3.3f };
        for (int f = 0; f < floors; f++)
            for (int q = 0; q < 4; q++)
            {
                int floor = f, side = q; float y0 = storey * f; bool front = side == 0;
                Side(m, side, floor == 0 ? w - push * 2f : w, floor == 0 ? d - push * 2f : d, run =>
                {
                    int bays = Mathf.Max(1, Mathf.RoundToInt(run / bay)); float step = run / bays;
                    for (int i = 0; i < bays; i++)
                    {
                        float x = -run * 0.5f + step * (i + 0.5f);
                        if (front && floor == 0 && Mathf.Abs(x) < 1.6f) continue;   // the door
                        if (m.Chance(front ? 0.06f : 0.24f)) continue;
                        var (ww, wh, y) = s.Id switch
                        {
                            "warrenrow" => (0.95f, 1.1f, 0.52f), "dustveil" => (0.85f, 1.15f, 0.55f), "inkward" => (0.9f, 1.65f, 0.53f), "parkside" => (1.1f, 1.35f, 0.53f),
                            "veinworks" => (2.1f, 2f, 0.54f), "lumen_ring" => (1.05f, 1.6f, 0.53f), "civic_heart" => (1.1f, 2f, 0.54f), "crown_terraces" => (1.15f, 2f, 0.53f), _ => (0.6f, 1.7f, 0.56f),
                        };
                        Pane2(m, s, new(x, y0 + storey * y, 0f), Mathf.Min(ww, step * 0.6f), Mathf.Min(wh, storey * 0.6f), s.Id == "veinworks" ? C("#3B3532") : trim);
                    }
                    if (floor > 0 && s.Id is "warrenrow" or "inkward") Framing(m, run, y0, y0 + storey, bays, trim, false);
                });
            }
        bool stone = s.Id is "lumen_ring" or "civic_heart" or "crown_terraces" or "citadel_spine" or "veinworks" or "parkside";
        if (stone)
            foreach (float x in new[] { -1f, 1f }) foreach (float z in new[] { -1f, 1f })
                    m.Box(new(0.7f, tall - 0.3f, 0.7f), new(x * (w * 0.5f - 0.3f), tall * 0.5f, z * (d * 0.5f - 0.3f)), s.Id is "veinworks" or "parkside" ? low.Lightened(0.1f) : trim.Lerp(up, 0.35f), Pat.Ashlar, 0.8f);
        if (s.Id != "dustveil") Band(m, w, d, tall - 0.12f, 0.24f, 0.2f, trim, planks ? Pat.Boards : s.TrimPat);
        if (stone && floors > 1) Band(m, w, d, first, 0.18f, 0.1f, trim, planks ? Pat.Boards : s.TrimPat);
        Side(m, 0, w - push * 2f, d - push * 2f, _ => { Door(m, s, s.Id == "veinworks" ? 1.9f : 1.3f, 2.2f, trim); Lantern(m, new(1.25f, 2.45f, 0.42f), s.Light, 1.1f); });

        // the ridge runs along the longer side
        var roofed = s with { Pitch = roof - (flat ? 0f : 0.1f) }; bool turn = d > w;
        m.Frame(Vector3.Zero, turn ? Mathf.Pi * 0.5f : 0f, () => RoofOn(m, roofed, form, turn ? d : w, turn ? w : d, tall, up, trim));
        CitySign(m, s, no, w, d, first, tall, floors, attic ? roof : 0f, up, trim, accent);
    }

    /// <summary>A window for a house seen among many: the pane, its frame, one cross, and the district's habit.</summary>
    static void Pane2(Mason m, Style s, Vector3 at, float w, float h, Color trim)
    {
        float x = w * 0.5f, y = h * 0.5f; bool lit = m.Chance(0.6f);
        m.Frame(at, 0f, () =>
        {
            if (lit) m.Shine(new(-x, -y, 0.03f), new(x, -y, 0.03f), new(x, y, 0.03f), new(-x, y, 0.03f), m.Chance(0.5f) ? Pane : PaneLow, true);
            else m.Quad(new(-x, -y, 0.03f), new(x, -y, 0.03f), new(x, y, 0.03f), new(-x, y, 0.03f), C("#2A3444"), Pat.Glass);
            foreach (float k in new[] { -1f, 1f }) m.Box(new(0.13f, h, 0.14f), new(k * (x + 0.06f), 0f, 0.07f), trim);
            m.Box(new(w + 0.4f, 0.16f, 0.18f), new(0f, y + 0.08f, 0.09f), trim, Pat.Plain, 0.8f);
            m.Box(new(w + 0.46f, 0.13f, 0.26f), new(0f, -y - 0.06f, 0.13f), trim);
            m.Box(new(0.06f, h, 0.05f), new(0f, 0f, 0.05f), trim); m.Box(new(w, 0.06f, 0.05f), new(0f, y * 0.25f, 0.05f), trim);
            if (s.Id is "veinworks") foreach (float k in new[] { -0.5f, 0.5f }) m.Box(new(0.05f, h, 0.05f), new(k * x, 0f, 0.05f), trim);
            if (s.Id is "parkside" || s.Id is "warrenrow" or "inkward" && lit) foreach (float k in new[] { -1f, 1f }) m.Box(new(w * 0.44f, h, 0.06f), new(k * (x + 0.13f + w * 0.23f), 0f, 0.06f), C(s.Accent), Pat.Boards, 0.85f);
            if (s.Id is "crown_terraces" or "civic_heart") m.Box(new(w + 0.6f, 0.12f, 0.32f), new(0f, y + 0.34f, 0.16f), trim, Pat.Plain, 0.75f);
        });
    }

    /// <summary>The district's sign on an older house, scaled to its walls.</summary>
    static void CitySign(Mason m, Style s, int no, float w, float d, float first, float tall, int floors, float attic, Color up, Color trim, Color accent)
    {
        float z = d * 0.5f, x = w * 0.5f, sx = no % 2 == 0 ? 1f : -1f;
        switch (s.Id)
        {
            case "warrenrow":   // odd boards over holes, a striped awning on some
                for (int q = 0; q < 4; q++) Side(m, q, w, d, run => { for (int i = 0; i < 2; i++) m.Box(new(m.R(0.8f, 1.5f), 0.2f, 0.06f), new(m.R(-run * 0.4f, run * 0.4f), m.R(first + 0.4f, Mathf.Max(first + 0.5f, tall - 0.5f)), 0.05f), C("#7E6646").Darkened(m.R(0f, 0.3f)), Pat.Boards, 1f, 1f, new(0f, 0f, m.R(-0.3f, 0.3f))); });
                if (no % 3 != 0) Awning(m, new(sx * Mathf.Min(3f, x - 1.6f), 2.6f, z + 0.02f), 2.6f, accent, C("#C9B48A"));
                break;
            case "dustveil":   // beam ends, a room on the roof, awnings over the street
                for (int q = 0; q < 4; q++) Side(m, q, w, d, run => { for (float u = -run * 0.5f + 0.8f; u < run * 0.5f; u += 1.7f) m.Box(new(0.18f, 0.18f, 0.55f), new(u, tall - 0.35f, 0.18f), trim, Pat.Boards, 0.7f); });
                if (attic > 0f)
                {
                    float aw = Mathf.Min(w * 0.45f, 6f), ad = Mathf.Min(d * 0.45f, 6f); var at = new Vector3(sx * (x - aw * 0.5f - 0.8f), tall, -z + ad * 0.5f + 0.8f);
                    m.Box(new(aw, attic - 0.3f, ad), at + Vector3.Up * (attic - 0.3f) * 0.5f, up.Lightened(0.05f), Pat.Plaster, 0.85f); m.Box(new(aw + 0.3f, 0.2f, ad + 0.3f), at + Vector3.Up * (attic - 0.2f), up.Lightened(0.12f), Pat.Plaster);
                    m.Frame(at, 0f, () => Side(m, 0, aw, ad, _ => Pane2(m, s, new(0f, 1.4f, 0f), 0.9f, 1.2f, trim)));
                    if (no % 3 == 1) m.Ball(new(aw * 0.36f, 1.1f, aw * 0.36f), at + Vector3.Up * (attic - 0.2f), up.Lightened(0.14f), Pat.Plaster, sides: 12, rings: 6);
                    else Shade(m, new(-sx * (x - 3f), tall, 0f), 4.4f, Mathf.Min(5f, d - 2f), 2.2f, trim);
                }
                Awning(m, new(sx * Mathf.Min(3.2f, x - 1.6f), 2.65f, z + 0.02f), 2.8f, no % 2 == 0 ? accent : C("#4F7D7A"), C("#E0CDA0"));
                break;
            case "inkward":   // a bay hung over the street
                if (floors < 2) break;
                float h = Mathf.Min(tall - first - 0.4f, 5.4f), ox = sx * Mathf.Min(w * 0.25f, x - 1.6f), y0 = first + 0.2f;
                m.Box(new(2.6f, h, 0.9f), new(ox, y0 + h * 0.5f, z + 0.42f), trim.Lightened(0.05f), Pat.Planks);
                m.Frame(new(ox, 0f, z + 0.87f), 0f, () => { int n = h > 4f ? 2 : 1; for (int f = 0; f < n; f++) foreach (float k in new[] { -0.6f, 0.6f }) Pane2(m, s with { Id = "bay" }, new(k, y0 + h * (f + 0.5f) / n, 0f), 0.85f, h / n * 0.66f, C("#3A3C48")); });
                m.Slope(new(ox - 1.45f, y0 + h, z + 1f), new(ox + 1.45f, y0 + h, z + 1f), new(ox + 1.2f, y0 + h + 0.7f, z), new(ox - 1.2f, y0 + h + 0.7f, z), C(s.RoofCol), Pat.Tiles, 3);
                break;
            case "parkside":   // green up a corner, clipped bushes by the step
                for (int i = 0; i < 12; i++) { float t = m.R(0f, 1f); m.Ball(new Vector3(m.R(0.4f, 0.7f), m.R(0.35f, 0.6f), 0.18f), new(sx * (x - 0.4f - m.R(0f, 2.4f) * (1f - t * 0.6f)), 0.4f + t * (tall - 1f), z + 0.06f), Leaf.Lerp(C("#6B8A3E"), m.R(0f, 0.8f)), Pat.Earth, sides: 6, rings: 3); }
                foreach (float k in new[] { -1.6f, 1.6f }) m.Ball(new(0.45f, 0.5f, 0.42f), new(k, 0.5f, z + 0.6f), Leaf, Pat.Earth, sides: 7, rings: 4);
                break;
            case "veinworks":   // brass pipes up the front, a crystal feed
                foreach (float o in new[] { 0f, 0.3f }) m.Limb(new Vector3[] { new(sx * (x - 1f - o), 0.1f, z + 0.2f), new(sx * (x - 1f - o), tall - 0.6f - o, z + 0.2f), new(-sx * (x - 1.2f), tall - 0.6f - o, z + 0.2f) }, 0.09f, 0.09f, trim, Pat.Metal, 6);
                var c = new Vector3(-sx * (x - 1f), first * 0.55f, z + 0.3f);
                foreach (float k in new[] { 0f, 1.2f }) m.Drum(0.3f, 0.3f, 0.16f, c + Vector3.Up * k, trim, Pat.Metal, 8);
                m.Lamp(new(0.24f, 0.95f, 0.24f), c + new Vector3(0f, 0.68f, 0f), accent.Darkened(0.25f), new(0f, 0.78f, 0f));
                break;
            case "lumen_ring":   // a long stone balcony on brackets, a crystal either side of the door
                if (floors > 1) { m.Box(new(w * 0.7f, 0.2f, 1f), new(0f, first + 0.1f, z + 0.45f), trim, Pat.Plain, 0.8f); m.Box(new(w * 0.7f, 0.12f, 0.2f), new(0f, first + 0.95f, z + 0.85f), trim); for (float u = -w * 0.34f; u <= w * 0.35f; u += 0.8f) m.Drum(0.08f, 0.06f, 0.75f, new(u, first + 0.2f, z + 0.85f), trim, Pat.Plain, 5); }
                foreach (float k in new[] { -1.9f, 1.9f }) m.Lamp(new(0.16f, 0.5f, 0.16f), new(k, 2.5f, z + 0.24f), C(s.Light), new(0f, 0.78f, 0f));
                break;
            case "civic_heart":   // tall flat columns under the eaves, oxblood doors, steps
                int cols = Mathf.Max(2, Mathf.RoundToInt(w / 3.4f)); for (int i = 0; i <= cols; i++) { float px = Mathf.Lerp(-x + 0.5f, x - 0.5f, i / (float)cols); if (Mathf.Abs(px) < 1.1f) continue; m.Box(new(0.6f, tall - 1f, 0.3f), new(px, 0.5f + (tall - 1f) * 0.5f, z + 0.13f), trim, Pat.Plain, 0.78f); m.Box(new(0.84f, 0.32f, 0.44f), new(px, tall - 0.5f, z + 0.18f), trim); }
                for (int i = 0; i < 3; i++) m.Box(new(4f - i * 0.5f, 0.17f, 1.2f - i * 0.36f), new(0f, 0.1f + i * 0.13f, z + 0.6f - i * 0.18f), trim.Darkened(0.1f), Pat.Plain, 0.8f);
                break;
            case "crown_terraces":   // iron balconies on the main floor, clipped box in tubs
                if (floors > 1) for (int i = 0; i < 2; i++) { float px = (i * 2 - 1) * w * 0.25f; m.Box(new(2.4f, 0.12f, 0.8f), new(px, first + 0.15f, z + 0.4f), trim); m.Box(new(2.4f, 0.06f, 0.06f), new(px, first + 1.05f, z + 0.78f), Iron); for (float u = -1.1f; u <= 1.15f; u += 0.36f) m.Box(new(0.04f, 0.9f, 0.04f), new(px + u, first + 0.6f, z + 0.78f), Iron); }
                foreach (float k in new[] { -1.7f, 1.7f }) { m.Box(new(0.7f, 0.6f, 0.7f), new(k, 0.35f, z + 0.6f), trim, Pat.Plain, 0.75f); m.Drum(0.44f, 0.02f, 1.6f, new(k, 0.6f, z + 0.6f), C("#35502F"), Pat.Earth, 8); }
                break;
            case "citadel_spine":   // buttresses, a red enamel shield over the door
                for (int q = 0; q < 4; q++) Side(m, q, w, d, run => { int n = Mathf.Max(1, Mathf.RoundToInt(run / 8f)); for (int i = 0; i <= n; i++) { float u = Mathf.Lerp(-run * 0.5f + 0.5f, run * 0.5f - 0.5f, i / (float)n); if (q == 0 && Mathf.Abs(u) < 1.4f) continue; m.Box(new(0.8f, tall * 0.62f, 0.5f), new(u, tall * 0.31f, 0.2f), C(s.Low), Pat.Ashlar, 0.7f); } });
                if (tall > 5.4f) { m.Box(new(1.4f, 1.8f, 0.08f), new(0f, 4.3f, z + 0.1f), accent); m.Box(new(0.12f, 1.2f, 0.1f), new(0f, 4.3f, z + 0.11f), C("#CBA13F"), Pat.Metal); m.Box(new(0.9f, 0.1f, 0.1f), new(0f, 4.6f, z + 0.11f), C("#CBA13F"), Pat.Metal); }
                break;
        }
    }

    // ------------------------------------------------------------------ 12/31, found on a walk through the whole city
    /// <summary>A rock face round a round hill, its middle at the frame's origin: broken tiers that stand out from the drum behind by no more than a stride,
    /// with grass coming over the lip. <paramref name="road"/> (radians, atan2(z, x)) is where a road lies against it: the rock keeps back there.</summary>
    public static void Crag(Mason m, float radius, float high, float road)
    {
        const int n = 84; float[] up = { 0f, 0.13f, 0.17f, 0.36f, 0.4f, 0.62f, 0.67f, 0.88f, 1f }; float[] stand = { 1.5f, 1.2f, 0.7f, 1.1f, 0.5f, 1f, 0.45f, 0.8f, 0.5f }; int k = up.Length;
        var at = new Vector3[k, n]; var rock = C("#7C7464"); var grass = C("#5F6A4E");
        for (int i = 0; i < n; i++)
        {
            float a = i * Mathf.Tau / n; bool back = Mathf.Abs(Mathf.AngleDifference(a, road)) < 0.24f; float buttress = 0.7f * Mathf.Max(0f, Mathf.Sin(a * 13f)) + 0.5f * Mathf.Max(0f, Mathf.Sin(a * 29f + 1f));
            for (int j = 0; j < k; j++) { float o = back ? 0.16f : Mathf.Max(0.2f, stand[j] * m.R(0.5f, 1.15f) + buttress * (1f - up[j] * 0.6f)); at[j, i] = new(Mathf.Cos(a) * (radius + o), high * up[j] + (j is 0 or 8 || back ? 0f : m.R(-0.9f, 0.9f)), Mathf.Sin(a) * (radius + o)); }
        }
        for (int j = 0; j + 1 < k; j++) for (int i = 0; i < n; i++)
            {
                int q = (i + 1) % n; bool ledge = j % 2 == 1; var c = ledge && m.Chance(0.6f) || j == k - 2 && m.Chance(0.45f) ? grass.Darkened(m.R(0f, 0.12f)) : rock.Darkened(m.R(0f, 0.16f)).Lerp(C("#8A7A62"), j % 4 * 0.12f);
                m.Tri(at[j, q], at[j, i], at[j + 1, i], c, Pat.Earth, j == 0 ? 0.62f : 0.86f, 1f); m.Tri(at[j, q], at[j + 1, i], at[j + 1, q], c.Darkened(m.R(0f, 0.07f)), Pat.Earth, j == 0 ? 0.62f : 0.86f, 1f);
            }
        for (int i = 0; i < 60; i++)
        {   // fallen stone at the foot, and bushes that found a hold
            float a = m.R(0f, Mathf.Tau); if (Mathf.Abs(Mathf.AngleDifference(a, road)) < 0.5f) continue; var way = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            if (i % 3 != 0) m.Ball(Vector3.One * m.R(0.5f, 1.3f), way * (radius + m.R(1.2f, 2f)) + Vector3.Up * 0.3f, rock.Darkened(m.R(0f, 0.2f)), Pat.Earth, false, 6, 3, 0.25f); else m.Ball(new(m.R(0.8f, 1.5f), m.R(0.5f, 0.9f), m.R(0.8f, 1.5f)), way * (radius + 0.9f) + Vector3.Up * high * m.R(0.15f, 0.9f), C("#4B6A34").Darkened(m.R(0f, 0.2f)), Pat.Plain, false, 7, 4, 0.2f);
        }
    }

    /// <summary>A flat-roofed workshop to run over, its foot's middle at the frame's origin. The roof itself is bare and level.</summary>
    public static void RoofShed(Mason m, Style s, Vector3 size)
    {
        float w = size.X, d = size.Z, h = size.Y; var trim = C(s.Trim); var up = C(s.Up[(int)m.R(0f, s.Up.Length - 0.01f)]);
        m.Box(new(w - 0.1f, h - 0.06f, d - 0.1f), new(0f, (h - 0.06f) * 0.5f, 0f), up, s.UpPat, 0.75f, 1f); m.Box(new(w + 0.14f, 1.15f, d + 0.14f), new(0f, 0.575f, 0f), C(s.Low), s.LowPat, 0.65f, 1f);
        m.Box(new(w + 0.3f, 0.16f, d + 0.3f), new(0f, h - 0.09f, 0f), trim, Pat.Planks); m.Quad(new(-w * 0.5f, h + 0.012f, d * 0.5f), new(w * 0.5f, h + 0.012f, d * 0.5f), new(w * 0.5f, h + 0.012f, -d * 0.5f), new(-w * 0.5f, h + 0.012f, -d * 0.5f), C(s.RoofCol).Darkened(0.15f), Pat.Planks);
        for (int q = 0; q < 4; q++)
        {
            int side = q; Side(m, side, w, d, run =>
            {
                int n = Mathf.Max(2, Mathf.RoundToInt(run / 2.8f)); float step = run / n; for (int i = 0; i <= n; i++) m.Box(new(0.2f, h - 1.2f, 0.12f), new(-run * 0.5f + i * step, 1.15f + (h - 1.2f) * 0.5f - 0.05f, 0.03f), trim, Pat.Planks);
                for (int i = 0; i < n; i++) { float x = -run * 0.5f + (i + 0.5f) * step; if (side % 2 == 1 && i == n / 2) { m.Frame(new Vector3(x, 0f, 0.09f), 0f, () => Door(m, s, 1.2f, 2.2f, trim)); if (h < 4.2f) continue; } if (h > 5.5f) Window(m, new(x, h - 1.3f, 0f), 0.9f, 1.05f, s, Win.Shutters, trim); if (side % 2 == 0 || i != n / 2) Window(m, new(x, 2.3f, 0f), 0.95f, 1.1f, s, Win.Shutters, trim); }
            });
        }
    }
}
