using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;

namespace Remiris.Art;

/// <summary>[DRAFT - Claude] 12/30. The Lumen Ring plaza in the Ring's stone. Reads the scene's own boxes (Level, Theme, Glow) and
/// builds what stands on each of them: the ring of houses with its arcade, the guild rooms, the paving, the dais, the
/// fountains, the stalls and carts, the lamps and lanterns, six named gates. Every box keeps its place, its name and its collision;
/// only its own drawing stops. Six slices of the ring, the middle and the ground: about sixteen draws for all of it.</summary>
public static partial class BlockLook
{
    public const string PlazaRoot = "PlazaLook", GateGroup = "plaza_gate";
    const float Face = 47f, Edge = 56f, Top = 6f, Deck = 0.022f;   // the ring of houses: inner and outer face, roof walk; the paving's top
    static readonly Color Copper = C("#4F9382"), Brass = C("#B08A48"), Timber = C("#6E5238"), Lumen = C("#FFE0A0"), Rope = C("#4A3C30");

    static Vector3 Round(float deg, float r, float y = 0f) => new(Mathf.Cos(Mathf.DegToRad(deg)) * r, y, Mathf.Sin(Mathf.DegToRad(deg)) * r);
    static float Deg(Vector3 v) => Mathf.RadToDeg(Mathf.Atan2(v.Z, v.X));
    static float Inward(Vector3 v) => Mathf.Atan2(-v.X, -v.Z);   // the yaw that turns +Z to the middle
    /// <summary>The middle of the ring bay nearest an angle (the bays stand every six degrees).</summary>
    public static float Bay(float deg) => Mathf.Round((deg - 3f) / 6f) * 6f + 3f;
    static float Apart(float a, float b) => Mathf.Abs(Mathf.PosMod(a - b + 180f, 360f) - 180f);

    public static Node3D Plaza(Node3D root, PlazaDress.Report rep)
    {
        var level = root.GetNodeOrNull<Node3D>("Level"); if (level == null) return null;
        var theme = root.GetNodeOrNull<Node3D>("Theme"); var glow = root.GetNodeOrNull<Node3D>("Glow");
        var home = new Node3D { Name = PlazaRoot }; home.AddToGroup("no_batch"); root.AddChild(home);
        var s = Of("lumen_ring"); var cut = Enumerable.Range(0, 6).Select(i => new Mason(910 + i)).ToArray(); var mid = new Mason(920); var ground = new Mason(921);
        Mason At(Vector3 p) => new Vector2(p.X, p.Z).Length() < 12f ? mid : cut[(int)(Mathf.PosMod(Deg(p) + 30f, 360f) / 60f) % 6];
        IEnumerable<GeometryInstance3D> Boxes(Node3D n) => n == null ? Array.Empty<GeometryInstance3D>() : n.GetChildren().OfType<GeometryInstance3D>().Where(g => g is CsgBox3D or CsgCylinder3D or CsgSphere3D);
        var exits = level.GetChildren().OfType<CsgBox3D>().Where(b => b.Name.ToString().StartsWith("Exit_")).ToList();
        var ends = exits.Select(e => Deg(e.Position)).ToList(); var shops = Remiris.AI.FestivalTuning.Shopfronts.Select(x => Bay(-x.deg)).Concat(Remiris.AI.FestivalTuning.AlleyMouths.Select(x => Bay(-x))).ToList();

        foreach (var g in Boxes(level).ToList())
        {
            string n = g.Name; var p = g.Position;
            if (g is CsgBox3D b)
            {
                if (n.StartsWith("RingTerrace"))
                {
                    float deg = Deg(p); var m = At(p); int no = rep.Terraces;
                    m.Frame(p with { Y = 0f }, Inward(p), () => RingHouse(m, s, no, b.Size, shops.Any(q => Apart(q, deg) < 1f), PlazaDress.OpenEdge(b)));
                    PlazaDress.ParapetBody(b); rep.Terraces++; rep.Arches++;
                }
                else if (n.StartsWith("GuildRoom")) { var m = At(p); int no = rep.Guilds++; m.Frame(p with { Y = 0f }, Inward(p), () => CityHouse(m, s with { Up = new[] { "#CDB98F", "#C7AE86", "#D6C6A2" }, Roofs = new[] { Roof.Hip } }, 5 + no * 3, b.Size)); }
                else if (n.StartsWith("Exit_")) { RoadOut(b, s); rep.Pieces++; }
                else if (n.StartsWith("Stall") && n.EndsWith("Counter"))
                {
                    if (level.GetNodeOrNull<CsgBox3D>(n.Replace("Counter", "Canopy")) is not { } canopy) continue;
                    var m = At(p); int no = rep.Stalls++; var q = canopy.Position - p;
                    m.Frame(p with { Y = 0f }, Mathf.Atan2(-q.X, -q.Z), () => MarketStall(m, no, q with { Y = 0f }));
                }
                else if (n.StartsWith("Stall")) { }   // the canopy goes with its counter
                else if (n.StartsWith("SpeakersCrane")) { if (n.EndsWith("Post")) { SpeakersCrane(mid, level); rep.Props++; } }
                else { Plain(At(p), b, n); rep.Props++; }
            }
            else if (g is CsgCylinder3D c)
            {
                if (n == "EquinoxDais") EquinoxDais(mid, s);
                else if (n is "EquinoxDaisStep" or "Floor" or "PlazaDisc") { }
                else if (n.EndsWith("Rim")) Fountain(At(p), s, p with { Y = 0f });
                else if (n.EndsWith("Spout")) { }
                else if (n == "Boiler") Boiler(At(p), p with { Y = 0f });
                else Plain(At(p), c, n);
                rep.Props++;
            }
            PlazaDress.Hide(g); rep.Pieces++;
        }
        foreach (var g in Boxes(theme).ToList())
        {
            string n = g.Name;
            if (!(n.StartsWith("Boiler") || n.EndsWith("Hoop") || n.EndsWith("Arm") || n.StartsWith("FountainRail") || n.StartsWith("SteamPipe")))   // the steam pipe ran at head height across shop doors and a gate
            {
                if (n.EndsWith("Post") && n.StartsWith("GasLamp")) LampPost(At(g.Position), g.Position with { Y = 0f }, theme.GetNodeOrNull<Node3D>(n.Replace("Post", "Arm")), glow?.GetNodeOrNull<Node3D>(n.Replace("Post", "Head")));
                else if (n.StartsWith("Barrel") && g is CsgCylinder3D k) Barrel(At(g.Position), g.Position + Vector3.Down * k.Height * 0.5f, k.Radius, k.Height);
                else Plain(At(g.Position), g, n);
                rep.Props++;
            }
            PlazaDress.Hide(g); rep.Pieces++;
        }
        foreach (var g in Boxes(glow).ToList())
        {
            string n = g.Name; var p = g.Position; var m = At(p);
            if (n.StartsWith("Conduit") || n.EndsWith("Water") || n.StartsWith("FestivalLantern") || n.StartsWith("Checkpoint") || n.StartsWith("FestivalExit") || n == "BoilerFirebox") { }   // laid with the paving, the fountains, the strings; the last are layout marks nobody should see
            else if (n.StartsWith("FestivalPole") && g is CsgCylinder3D pole) StringOf(m, glow, n, p with { Y = 0f }, pole.Height);
            else if (n.EndsWith("Ring") && (n.StartsWith("Hide") || n.StartsWith("PathHide"))) ChalkRing(ground, p with { Y = Deck + 0.012f });
            else if (n.Contains("Leg")) Plain(m, g, n);
            else if (n.StartsWith("GasBulb") && g is CsgCylinder3D) m.Ball(new(0.07f, 0.09f, 0.07f), p, Lumen, glow: true, sides: 5, rings: 3);
            else continue;
            PlazaDress.Hide(g); rep.Pieces++;
        }
        Paving(ground, s, ends);
        foreach (var e in exits) { var m = At(e.Position); GateLabel(home, root, e, m, s); }
        foreach (float d in new[] { -86f, -34f, -26f, 21f, 29f, 86f, 94f, 146f, 154f, -164f, -156f, -94f }) { var at = Round(d, 44.2f, Deck); Tub(At(at), s, at); }

        int i = 0;
        foreach (var m in cut.Append(mid)) { var o = m.Build(home, 0f); if (o != null) o.Name = $"Ring{i++}"; rep.Triangles += m.Triangles; }
        var floor = ground.Build(home, 0f); floor.Name = "Paving"; floor.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; rep.Triangles += ground.Triangles;
        return home;
    }

    // ------------------------------------------------------------------ the ring of houses
    /// <summary>One bay of the ring. Its feet at y 0, +Z toward the plaza; the wall is the box's own face, the arcade stands 0.35 m proud of it.</summary>
    static void RingHouse(Mason m, Style s, int no, Vector3 box, bool shop, bool openEdge)
    {
        float w = box.X, d = box.Z, z = d * 0.5f, W = w * Face / 51.5f + 0.04f; int house = no / 3;   // three bays make one house
        var up = new[] { C("#D9CBA6"), C("#CDB68E"), C("#DED3B4"), C("#C9A98A"), C("#D2C7B2") }[house * 7 % 5]; var trim = C(s.Trim); var low = C("#B8A67E");
        m.Box(new(w, Top, d), new(0f, Top * 0.5f, 0f), up, Pat.Ashlar, 0.72f, 0.98f);
        m.Box(new(w - 0.1f, 0.03f, d), new(0f, Top + 0.012f, 0f), C("#A2957C"), Pat.Flags);   // the walk along the roofs
        // the arcade: piers on the joints, one flat arch across the bay
        const float proud = 0.35f, spring = 2.15f, rise = 1f, first = 3.6f; float half = W * 0.5f - 0.42f;
        foreach (float k in new[] { -1f, 1f })
        {
            m.Box(new(0.46f, first, proud + 0.12f), new(k * (W * 0.5f - 0.2f), first * 0.5f, z + proud * 0.5f), low, Pat.Ashlar, 0.62f);
            m.Box(new(0.6f, 0.5f, proud + 0.26f), new(k * (W * 0.5f - 0.2f), 0.25f, z + proud * 0.5f), low.Darkened(0.12f), Pat.Plain, 0.7f);
            m.Box(new(0.58f, 0.15f, proud + 0.24f), new(k * (W * 0.5f - 0.2f), spring, z + proud * 0.5f), trim);
        }
        const int n = 12;
        for (int j = 0; j < n; j++)
        {
            float a = Mathf.Pi * j / n, b = Mathf.Pi * (j + 1) / n, zf = z + proud;
            Vector3 A = new(Mathf.Cos(a) * half, spring + Mathf.Sin(a) * rise, zf), B = new(Mathf.Cos(b) * half, spring + Mathf.Sin(b) * rise, zf);
            m.Quad(B, A, A with { Y = first }, B with { Y = first }, low, Pat.Ashlar);
            m.Quad(A, B, B with { Z = z }, A with { Z = z }, trim, Pat.Plain, 0.5f, 0.5f);
        }
        m.Box(new(0.34f, 0.55f, 0.12f), new(0f, first - 0.3f, z + proud + 0.04f), trim);
        // the wall behind the arch is in shade
        m.Quad(new(-half, 0.02f, z + 0.015f), new(half, 0.02f, z + 0.015f), new(half, spring + rise, z + 0.015f), new(-half, spring + rise, z + 0.015f), up.Darkened(0.3f), Pat.Plaster, 0.75f, 0.6f);
        if (!shop) switch (no % 5)
            {
                case 0 or 3:
                    m.Frame(new Vector3(no % 5 == 0 ? -1.1f : 1.1f, 0f, z), 0f, () => Door(m, s, 1.25f, 2.15f, trim));
                    m.Frame(new Vector3(0f, 0f, z), 0f, () => Pane2(m, s, new(no % 5 == 0 ? 1.1f : -1.1f, 1.65f, 0f), 1.3f, 1.35f, trim));
                    break;
                case 1:   // a stone bench under two windows
                    foreach (float k in new[] { -1f, 1f }) m.Frame(new Vector3(0f, 0f, z), 0f, () => Pane2(m, s, new(k * 1.15f, 1.85f, 0f), 1.05f, 1.3f, trim));
                    m.Box(new(3f, 0.12f, 0.36f), new(0f, 0.5f, z + 0.18f), trim); foreach (float k in new[] { -1f, 0f, 1f }) m.Box(new(0.22f, 0.46f, 0.3f), new(k * 1.3f, 0.23f, z + 0.16f), low);
                    break;
                case 2:   // a shop shut for the night
                    m.Box(new(3.3f, 2.2f, 0.1f), new(0f, 1.25f, z + 0.05f), C("#3E5C55"), Pat.Planks, 0.75f); for (int k = 0; k < 4; k++) m.Box(new(3.3f, 0.07f, 0.06f), new(0f, 0.5f + k * 0.52f, z + 0.12f), Iron);
                    foreach (float k in new[] { -1f, 1f }) m.Box(new(0.14f, 2.4f, 0.16f), new(k * 1.7f, 1.2f, z + 0.08f), Timber, Pat.Planks); m.Box(new(3.7f, 0.34f, 0.18f), new(0f, 2.52f, z + 0.09f), Timber, Pat.Boards);
                    break;
                default:   // a wall crystal in a copper dish, and what somebody left under it
                    m.Drum(0.12f, 0.34f, 0.3f, new(0f, 1.7f, z + 0.16f), Copper, Pat.Metal, 8); foreach (float k in new[] { 0f, 0.8f }) m.Lamp(new(0.16f, 0.62f, 0.16f), new(0f, 2.2f, z + 0.18f), Lumen, new(0.08f, k, 0.08f));
                    m.Box(new(0.8f, 0.7f, 0.34f), new(1.2f, 0.35f, z + 0.17f), Timber, Pat.Planks, 0.8f); m.Box(new(0.6f, 0.45f, 0.3f), new(1.1f, 0.92f, z + 0.16f), Timber.Lightened(0.08f), Pat.Boards);
                    break;
            }
        // upstairs: a string course, two arched windows, and a cornice under the walk
        m.Box(new(W + 0.02f, 0.2f, proud + 0.2f), new(0f, first + 0.08f, z + proud * 0.5f), trim, Pat.Plain, 0.78f);
        foreach (float k in new[] { -1f, 1f }) m.Frame(new Vector3(0f, 0f, z), 0f, () => Window(m, new(k * W * 0.235f, 4.72f, 0f), 0.95f, 1.35f, s, Win.Arch | (house % 3 == 1 ? Win.Shutters : Win.None), trim));
        if (house % 2 == 0) m.Box(new(0.3f, 1.7f, 0.1f), new(0f, 4.6f, z + 0.05f), trim.Darkened(0.05f), Pat.Ashlar);
        else { m.Box(new(0.9f, 1.25f, 0.06f), new(0f, 4.6f, z + 0.05f), C(new[] { "#2F7566", "#7E3B35", "#2B3B5C" }[house % 3])); m.Box(new(0.95f, 0.07f, 0.09f), new(0f, 5.2f, z + 0.06f), Brass, Pat.Metal); }
        m.Box(new(W + 0.02f, 0.18f, 0.24f), new(0f, 5.55f, z + 0.1f), trim, Pat.Plain, 0.8f); m.Box(new(W + 0.02f, 0.27f, 0.42f), new(0f, Top - 0.14f, z + 0.18f), trim, Pat.Plain, 0.72f);
        for (int k = 0; k < 7; k++) m.Box(new(0.2f, 0.16f, 0.22f), new((k - 3f) * W / 7f, 5.7f, z + 0.22f), trim.Darkened(0.06f));
        // the city side: plain work, and a parapet along the walk
        m.Frame(new Vector3(0f, 0f, -z), Mathf.Pi, () => { foreach (float k in new[] { -1f, 1f }) foreach (float y in new[] { 1.7f, 4.5f }) if (m.Chance(0.8f)) Pane2(m, s, new(k * 1.5f, y, 0f), 0.95f, 1.35f, trim); });
        m.Box(new(w + 0.1f, 0.22f, 0.2f), new(0f, 3.2f, -z - 0.05f), trim, Pat.Plain, 0.8f); m.Box(new(w + 0.1f, 0.3f, 0.3f), new(0f, 5.8f, -z - 0.08f), trim, Pat.Plain, 0.75f);
        if (openEdge) return;
        m.Box(new(w + 0.3f, 0.68f, 0.34f), new(0f, Top + 0.34f, -z + 0.2f), up, Pat.Ashlar); m.Box(new(w + 0.4f, 0.12f, 0.5f), new(0f, Top + 0.74f, -z + 0.2f), trim);
        if (no % 3 == 1) { m.Drum(0.2f, 0.3f, 0.4f, new(0f, Top + 0.8f, -z + 0.2f), trim, Pat.Plain, 8); m.Ball(new(0.3f, 0.34f, 0.3f), new(0f, Top + 1.35f, -z + 0.2f), Leaf, Pat.Earth, sides: 7, rings: 5, rough: 0.15f); }
    }

    /// <summary>A lit shopfront set into one bay's arch: +Z to the plaza, the wall's face at z 0.</summary>
    public static void Shopfront(Mason m, int no)
    {
        var paint = C(new[] { "#7A2E2A", "#2E4A6A", "#5A6A2E", "#7A5A2A", "#4A2E5A", "#2E5A52", "#6A3A2A" }[no % 7]); var s = Of("lumen_ring");
        m.Box(new(4.6f, 2.75f, 0.24f), new(0f, 1.38f, 0.1f), paint, Pat.Planks, 0.7f);
        foreach (float k in new[] { -1f, 1f })
        {   // a wide window in small panes over a panelled sill
            m.Frame(new Vector3(k * 1.45f, 1.55f, 0.22f), 0f, () =>
            {
                m.Shine(new(-0.68f, -0.62f, 0.02f), new(0.68f, -0.62f, 0.02f), new(0.68f, 0.62f, 0.02f), new(-0.68f, 0.62f, 0.02f), Pane, true);
                for (int i = 0; i <= 3; i++) m.Box(new(0.07f, 1.3f, 0.08f), new(-0.68f + i * 0.453f, 0f, 0.04f), paint.Lightened(0.15f)); for (int i = 0; i <= 2; i++) m.Box(new(1.43f, 0.07f, 0.08f), new(0f, -0.62f + i * 0.62f, 0.04f), paint.Lightened(0.15f));
                m.Box(new(1.6f, 0.1f, 0.24f), new(0f, -0.72f, 0.08f), C(s.Trim));
            });
            m.Box(new(0.16f, 2.75f, 0.32f), new(k * 2.28f, 1.38f, 0.14f), paint.Darkened(0.2f), Pat.Planks);
        }
        m.Frame(new Vector3(0f, 0f, 0.16f), 0f, () => Door(m, s with { Accent = "#3A2A1E" }, 1.05f, 2.05f, paint.Lightened(0.12f)));
        Awning(m, new(0f, 3.05f, 0.3f), 4.7f, paint.Lightened(0.06f), C("#D9CBA6"));
        m.Box(new(4.3f, 0.72f, 0.16f), new(0f, 3.72f, 0.42f), C("#2A2018"), Pat.Boards); foreach (float y in new[] { 3.33f, 4.1f }) m.Box(new(4.4f, 0.07f, 0.2f), new(0f, y, 0.43f), Brass, Pat.Metal);
        foreach (float k in new[] { -1f, 1f }) Lantern(m, new(k * 2.35f, 2.35f, 0.62f), "#FFD089", 1.15f);
    }

    /// <summary>The mouth of a side street: a dark arch, boarded low, with crates against it.</summary>
    public static void AlleyMouth(Mason m)
    {
        m.Box(new(2.7f, 3.1f, 0.1f), new(0f, 1.55f, 0.06f), C("#14110F")); foreach (float k in new[] { -1f, 1f }) m.Box(new(0.34f, 3.2f, 0.4f), new(k * 1.45f, 1.6f, 0.16f), C("#A89A78"), Pat.Ashlar, 0.7f);
        m.Box(new(3.3f, 0.4f, 0.44f), new(0f, 3.35f, 0.18f), C("#EDE3C8"), Pat.Plain, 0.8f);
        for (int i = 0; i < 3; i++) m.Box(new(2.7f, 0.24f, 0.07f), new(0f, 0.55f + i * 0.5f, 0.3f), Timber.Darkened(0.1f * i), Pat.Boards, 1f, 1f, new(0f, 0f, 0.05f * (i - 1)));
        Crate(m, new(-0.6f, 0f, 0.85f), 0.9f, 0.1f); Crate(m, new(0.55f, 0f, 0.95f), 0.7f, -0.35f); m.Box(new(2.3f, 0.45f, 0.1f), new(0f, 3.75f, 0.42f), C("#2A2018"), Pat.Boards);
    }

    // ------------------------------------------------------------------ the ground
    /// <summary>Paving in rings, so it turns with the plaza: warm flags round the dais, cool setts where the carts go, the lumen
    /// lines sunk in brass, and a wheel of darker stone under the walkers' ring.</summary>
    static void Paving(Mason m, Style s, List<float> exits)
    {
        var flags = C("#A89A80"); var setts = C("#857C70"); var dark = C("#5C5854"); var pale = C("#CDBF9E");
        void Band(float r0, float r1, float y, Color c, Pat p, float chord, float vary, int fixedN = 0)
        {
            int n = fixedN > 0 ? fixedN : Mathf.Max(24, Mathf.RoundToInt(Mathf.Tau * (r0 + r1) * 0.5f / chord));
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.Tau * i / n, b = Mathf.Tau * (i + 1) / n, k = 1f + m.R(-vary, vary);
                Vector3 A = new(Mathf.Sin(a), 0f, Mathf.Cos(a)), B = new(Mathf.Sin(b), 0f, Mathf.Cos(b)), up = Vector3.Up * y;
                m.Quad(A * r1 + up, B * r1 + up, B * r0 + up, A * r0 + up, new(c.R * k, c.G * k, c.B * k), p);
            }
        }
        Band(6f, 60f, -0.02f, dark, Pat.Plain, 6f, 0f);   // what shows in a joint
        Band(7.6f, 11.6f, Deck, pale, Pat.Flags, 3.4f, 0.05f); Band(11.6f, 15.8f, Deck, flags, Pat.Flags, 3.4f, 0.07f); Band(15.8f, 19.7f, Deck, setts, Pat.Setts, 3.1f, 0.05f); Band(19.7f, 23.6f, Deck, setts, Pat.Setts, 3.1f, 0.05f);
        Band(23.4f, 24.6f, Deck + 0.006f, pale, Pat.Plain, 1.7f, 0.06f, 88);
        Band(24.4f, 28.4f, Deck, flags, Pat.Flags, 3.4f, 0.07f); Band(28.4f, 32.6f, Deck, flags.Darkened(0.05f), Pat.Flags, 3.4f, 0.07f); Band(32.6f, 38f, Deck, setts, Pat.Setts, 3.1f, 0.05f); Band(38f, 43f, Deck, setts.Darkened(0.06f), Pat.Setts, 3.1f, 0.05f);
        Band(43f, 47.4f, Deck, pale.Darkened(0.12f), Pat.Flags, 3.4f, 0.06f); Band(47.4f, 57f, 0.004f, dark.Lightened(0.08f), Pat.Setts, 3.1f, 0.05f);
        foreach (var (r, w, c) in new[] { (11.6f, 0.34f, dark), (15.8f, 0.42f, pale.Darkened(0.1f)), (28.4f, 0.2f, dark), (32.6f, 0.5f, dark), (43f, 0.6f, pale) }) Band(r - w * 0.5f, r + w * 0.5f, Deck + 0.01f, c, Pat.Plain, 1.7f, 0.05f, 96);
        // sixteen spokes: a brass channel with the light running in it, as the scene's own lines lay
        for (int i = 0; i < 16; i++)
        {
            float a = 360f / 16f * i; bool gate = exits.Any(e => Apart(e, a) < 5f);
            m.Frame(Vector3.Up * (Deck + 0.016f), Mathf.DegToRad(-a) + Mathf.Pi * 0.5f, () =>
            {
                float r0 = 8.1f, r1 = 43.4f;
                m.Quad(new(-0.26f, 0f, r1), new(0.26f, 0f, r1), new(0.26f, 0f, r0), new(-0.26f, 0f, r0), pale.Darkened(0.18f), Pat.Plain);
                m.Quad(new(-0.13f, 0.004f, r1), new(0.13f, 0.004f, r1), new(0.13f, 0.004f, r0), new(-0.13f, 0.004f, r0), Brass.Darkened(0.25f), Pat.Metal);
                m.Shine(new(-0.05f, 0.009f, r1), new(0.05f, 0.009f, r1), new(0.05f, 0.009f, r0), new(-0.05f, 0.009f, r0), C("#E8B060"), false);
                m.Drum(0.62f, 0.56f, 0.03f, new(0f, 0f, 24f), pale, Pat.Plain, 14); m.Drum(0.4f, 0.4f, 0.036f, new(0f, 0f, 24f), Brass, Pat.Metal, 14); m.Drum(0.4f, 0.4f, 0.03f, new(0f, 0f, r1), Brass, Pat.Metal, 12);
            });
        }
        for (int i = 0; i < 96; i++)
        {
            float a = Mathf.Tau * i / 96f, b = Mathf.Tau * (i + 1) / 96f; var up = Vector3.Up * (Deck + 0.022f); Vector3 A = new(Mathf.Sin(a), 0f, Mathf.Cos(a)), B = new(Mathf.Sin(b), 0f, Mathf.Cos(b));
            m.Quad(A * 24.14f + up, B * 24.14f + up, B * 23.86f + up, A * 23.86f + up, Brass.Darkened(0.25f), Pat.Metal); up += Vector3.Up * 0.005f;
            m.Shine(A * 24.05f + up, B * 24.05f + up, B * 23.95f + up, A * 23.95f + up, C("#E8B060"), false);
        }
    }

    /// <summary>The mark street children chalk where a body can hide.</summary>
    static void ChalkRing(Mason m, Vector3 at)
    {
        for (int i = 0; i < 20; i++)
        {
            if (i % 5 == 4) continue; float a = Mathf.Tau * i / 20f, b = Mathf.Tau * (i + 0.86f) / 20f; Vector3 A = new(Mathf.Sin(a), 0f, Mathf.Cos(a)), B = new(Mathf.Sin(b), 0f, Mathf.Cos(b));
            m.Quad(at + A * 1.22f, at + B * 1.22f, at + B * 1.14f, at + A * 1.14f, C("#B9D6CC"), Pat.Plaster);
        }
        m.Box(new(0.5f, 0.004f, 0.07f), at, C("#B9D6CC"), Pat.Plaster, 1f, 1f, new(0f, 0.7f, 0f)); m.Box(new(0.5f, 0.004f, 0.07f), at + Vector3.Up * 0.002f, C("#B9D6CC"), Pat.Plaster, 1f, 1f, new(0f, -0.7f, 0f));
    }

    // ------------------------------------------------------------------ the middle
    static void EquinoxDais(Mason m, Style s)
    {
        var stone = C("#D6C8A4"); var trim = C(s.Trim); const int n = 48;
        m.Drum(8f, 7.96f, 0.2f, Vector3.Zero, C("#8C8170"), Pat.Plain, n); m.Drum(7.6f, 7.56f, 0.6f, Vector3.Zero, trim, Pat.Ashlar, n, 0.7f);
        m.Drum(6.5f, 6.5f, 1.5f, Vector3.Zero, stone, Pat.Ashlar, n, 0.68f, 1f, false); m.Drum(6.66f, 6.66f, 0.16f, Vector3.Up * 1.3f, trim, Pat.Plain, n, 0.8f); m.Drum(6.58f, 6.58f, 0.14f, Vector3.Up * 0.6f, trim, Pat.Plain, n, 0.8f);
        void Disc(float r0, float r1, float y, Color c, Pat p, int k) { for (int i = 0; i < k; i++) { float a = Mathf.Tau * i / k, b = Mathf.Tau * (i + 1) / k; Vector3 A = new(Mathf.Sin(a), 0f, Mathf.Cos(a)), B = new(Mathf.Sin(b), 0f, Mathf.Cos(b)), up = Vector3.Up * y; m.Quad(A * r1 + up, B * r1 + up, B * r0 + up, A * r0 + up, c.Darkened(m.R(0f, 0.08f)), p); } }
        Disc(4.4f, 6.5f, 1.505f, stone, Pat.Flags, 12); Disc(4.2f, 4.5f, 1.513f, Brass, Pat.Metal, n); Disc(1.2f, 4.2f, 1.506f, C("#7F8F88"), Pat.Flags, 16); Disc(0f, 1.3f, 1.513f, trim, Pat.Plain, 16);
        // day and night in equal halves: a star of eight, pale rays and dark
        for (int i = 0; i < 8; i++)
            m.Frame(Vector3.Up * 1.518f, Mathf.Tau * i / 8f, () => { float l = i % 2 == 0 ? 4.1f : 2.9f; m.Tri(new(0f, 0f, l), new(0.42f, 0f, 1.1f), new(0f, 0f, 0f), i % 2 == 0 ? C("#E9DDBB") : C("#3B4450"), Pat.Plain); m.Tri(new(0f, 0f, l), new(0f, 0f, 0f), new(-0.42f, 0f, 1.1f), i % 2 == 0 ? C("#C9A65A") : C("#566270"), Pat.Plain); });
        // carved panels between brass studs round the drum
        for (int i = 0; i < 16; i++) m.Frame(new Transform3D(new Basis(Vector3.Up, Mathf.Tau * i / 16f), new Basis(Vector3.Up, Mathf.Tau * i / 16f) * new Vector3(0f, 1.02f, 6.47f)), () => { m.Box(new(1.7f, 0.42f, 0.08f), Vector3.Zero, stone.Darkened(0.18f), Pat.Plain); m.Box(new(0.5f, 0.24f, 0.12f), Vector3.Zero, i % 2 == 0 ? Copper : trim, Pat.Metal); });
    }

    static void Fountain(Mason m, Style s, Vector3 at)
    {
        var trim = C(s.Trim); var stone = C("#C6B78F"); const int n = 24; var water = C("#3E7E8C");
        m.Drum(4.95f, 4.9f, 0.12f, at, C("#8C8170"), Pat.Plain, n); m.Drum(4.8f, 4.8f, 0.42f, at, stone, Pat.Ashlar, n, 0.65f, 1f, false);
        for (int i = 0; i < n; i++)
        {
            float a = Mathf.Tau * i / n, b = Mathf.Tau * (i + 1) / n; Vector3 A = new(Mathf.Sin(a), 0f, Mathf.Cos(a)), B = new(Mathf.Sin(b), 0f, Mathf.Cos(b)); Vector3 P(Vector3 v, float r, float y) => at + v * r + Vector3.Up * y;
            m.Quad(P(A, 4.9f, 0.4f), P(B, 4.9f, 0.4f), P(B, 4.9f, 0.52f), P(A, 4.9f, 0.52f), trim, Pat.Plain, 0.8f); m.Quad(P(A, 4.9f, 0.52f), P(B, 4.9f, 0.52f), P(B, 4.2f, 0.52f), P(A, 4.2f, 0.52f), trim, Pat.Plain);
            m.Quad(P(B, 4.2f, 0.3f), P(A, 4.2f, 0.3f), P(A, 4.2f, 0.52f), P(B, 4.2f, 0.52f), trim, Pat.Plain, 0.5f, 0.6f);
            m.Tri(P(A, 4.22f, 0.44f), P(B, 4.22f, 0.44f), at + Vector3.Up * 0.44f, water.Lightened(i % 2 * 0.05f), Pat.Glass);
            m.Quad(P(A, 2.3f, 0.45f), P(B, 2.3f, 0.45f), P(B, 2.22f, 0.45f), P(A, 2.22f, 0.45f), C("#A9D3D6"), Pat.Plain);
        }
        m.Drum(0.8f, 0.55f, 1.2f, at, stone, Pat.Ashlar, 10, 0.7f); m.Drum(0.5f, 1.7f, 0.42f, at + Vector3.Up * 1.15f, trim, Pat.Plain, 14, 0.7f); m.Drum(1.52f, 1.52f, 0.02f, at + Vector3.Up * 1.56f, water.Lightened(0.1f), Pat.Glass, 14);
        m.Drum(0.3f, 0.22f, 0.8f, at + Vector3.Up * 1.55f, stone, Pat.Plain, 8); m.Drum(0.2f, 0.75f, 0.24f, at + Vector3.Up * 2.3f, trim, Pat.Plain, 10, 0.75f); foreach (float k in new[] { 0f, 0.8f }) m.Lamp(new(0.24f, 0.9f, 0.24f), at + Vector3.Up * 2.95f, C("#A6E4DC"), new(0.06f, k, 0.06f));
        for (int i = 0; i < 6; i++) { float a = Mathf.Tau * i / 6f; var o = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)); m.Limb(new[] { at + o * 1.66f + Vector3.Up * 1.53f, at + o * 1.95f + Vector3.Up * 1.3f, at + o * 2.2f + Vector3.Up * 0.46f }, 0.05f, 0.09f, C("#CFE8EA"), Pat.Glass, 4); }
    }

    static void SpeakersCrane(Mason m, Node3D level)
    {
        Vector3 P(string n) => level.GetNodeOrNull<Node3D>(n)?.Position ?? Vector3.Zero; var post = P("SpeakersCranePost") with { Y = 0f }; var hook = P("SpeakersCraneHook"); var iron = C("#4A4038"); float h = 10.2f;
        m.Drum(1.1f, 0.95f, 0.5f, post, C("#8C8170"), Pat.Ashlar, 8); m.Drum(0.95f, 0.8f, 0.4f, post + Vector3.Up * 0.5f, Brass, Pat.Metal, 8);
        foreach (float x in new[] { -1f, 1f }) foreach (float z in new[] { -1f, 1f }) m.Limb(new[] { post + new Vector3(x * 0.55f, 0.8f, z * 0.55f), post + new Vector3(x * 0.32f, h, z * 0.32f) }, 0.09f, 0.07f, Brass, Pat.Metal, 4);
        for (int i = 0; i < 9; i++) { float y = 1.2f + i, r = Mathf.Lerp(0.55f, 0.32f, i / 9f); foreach (var (a, b) in new[] { (new Vector3(-r, y, r), new Vector3(r, y + 1f, r)), (new Vector3(r, y, r), new Vector3(r, y + 1f, -r)), (new Vector3(r, y, -r), new Vector3(-r, y + 1f, -r)), (new Vector3(-r, y, -r), new Vector3(-r, y + 1f, r)) }) m.Limb(new[] { post + a, post + b }, 0.035f, 0.035f, iron, Pat.Metal, 3); }
        var tip = hook with { Y = h + 0.1f }; var back = post + (post - tip with { Y = 0f }).Normalized() * 3.2f + Vector3.Up * (h + 0.1f); var peak = post + Vector3.Up * (h + 2.1f); var topP = post + Vector3.Up * h;
        m.Drum(0.75f, 0.6f, 0.35f, topP, Brass, Pat.Metal, 10); m.Limb(new[] { back, tip }, 0.16f, 0.1f, Brass, Pat.Metal, 6); m.Limb(new[] { back + Vector3.Up * 0.5f, tip.Lerp(back, 0.1f) + Vector3.Up * 0.35f }, 0.07f, 0.06f, Brass, Pat.Metal, 5);
        for (int i = 0; i < 14; i++) { var a = back.Lerp(tip, i / 14f); var b = back.Lerp(tip, (i + 1f) / 14f); m.Limb(new[] { a + Vector3.Up * (i % 2 == 0 ? 0f : 0.45f), b + Vector3.Up * (i % 2 == 0 ? 0.45f : 0f) }, 0.03f, 0.03f, iron, Pat.Metal, 3); }
        m.Limb(new[] { topP, peak }, 0.14f, 0.07f, Brass, Pat.Metal, 6); foreach (var e in new[] { back, tip.Lerp(back, 0.25f) }) m.Limb(new[] { peak, e }, 0.025f, 0.025f, iron, Pat.Metal, 3);
        m.Box(new(1f, 1.1f, 1f), back + Vector3.Down * 0.6f, C("#5B5148"), Pat.Metal); m.Limb(new[] { tip, tip with { Y = hook.Y } }, 0.03f, 0.03f, iron, Pat.Plain, 4);
        // the brass horn the speakers' words come out of
        m.Drum(0.75f, 0.18f, 1.1f, tip with { Y = hook.Y - 1.4f }, Brass, Pat.Metal, 12); m.Drum(0.7f, 0.7f, 0.03f, tip with { Y = hook.Y - 1.41f }, C("#2A2018"), Pat.Plain, 12); m.Ball(new(0.24f, 0.24f, 0.24f), tip with { Y = hook.Y - 0.2f }, Brass, Pat.Metal);
    }

    // ------------------------------------------------------------------ what stands about
    static void Crate(Mason m, Vector3 foot, float size, float yaw)
        => m.Frame(foot, yaw, () => { float h = size * 0.5f, t = size * 0.09f; m.Box(Vector3.One * size * 0.94f, Vector3.Up * h, C("#7A5C3C"), Pat.Planks, 0.75f); foreach (float x in new[] { -1f, 1f }) foreach (float z in new[] { -1f, 1f }) m.Box(new(t, size, t), new(x * (h - t * 0.4f), h, z * (h - t * 0.4f)), Timber); foreach (float y in new[] { t * 0.5f, size - t * 0.5f }) { foreach (float k in new[] { -1f, 1f }) { m.Box(new(size, t, t), new(0f, y, k * (h - t * 0.4f)), Timber, Pat.Boards); m.Box(new(t, t, size), new(k * (h - t * 0.4f), y, 0f), Timber); } } });

    static void Barrel(Mason m, Vector3 foot, float r, float h)
    {
        var wood = C("#74543A"); m.Drum(r * 0.84f, r, h * 0.5f, foot, wood, Pat.Planks, 10, 0.7f, 1f, false); m.Drum(r, r * 0.84f, h * 0.5f, foot + Vector3.Up * h * 0.5f, wood, Pat.Planks, 10);
        foreach (float y in new[] { 0.12f, 0.34f, 0.62f, 0.84f }) { float k = r * (1f - 0.16f * Mathf.Abs(y - 0.48f) * 2f) + 0.015f; m.Drum(k, k, h * 0.05f, foot + Vector3.Up * h * y, Iron, Pat.Metal, 10, 1f, 1f, false); }
    }

    /// <summary>+Z = the side the buyer stands on, the counter at the origin, the seller's side under the canopy.</summary>
    static void MarketStall(Mason m, int no, Vector3 to)
    {
        var cloth = C(new[] { "#8A3A32", "#2F6B62", "#8C6A2C", "#3A4F78", "#74415F" }[no % 5]); var cream = C("#DCCFAE"); float dz = -new Vector2(to.X, to.Z).Length();
        m.Box(new(2.6f, 0.9f, 0.86f), new(0f, 0.45f, 0f), Timber.Lightened(0.05f), Pat.Planks, 0.7f); m.Box(new(2.8f, 0.09f, 1.08f), new(0f, 1.0f, 0f), Timber.Lightened(0.15f), Pat.Boards); m.Box(new(2.62f, 0.34f, 0.03f), new(0f, 0.8f, 0.45f), cloth);
        foreach (float x in new[] { -1.42f, 1.42f }) { m.Drum(0.065f, 0.055f, 2.35f, new(x, 0f, 0.62f), Timber, Pat.Planks, 6); m.Drum(0.065f, 0.055f, 2.95f, new(x, 0f, dz - 0.7f), Timber, Pat.Planks, 6); }
        const int n = 8; float zf = 0.95f, zb = dz - 0.85f;
        for (int i = 0; i < n; i++)
        {
            float l = -1.6f + 3.2f * i / n, r = l + 3.2f / n; var c = i % 2 == 0 ? cloth : cream; Vector3 A = new(l, 2.28f, zf), B = new(r, 2.28f, zf), D = new(l, 2.95f, zb), E = new(r, 2.95f, zb);
            m.Quad(A, B, E, D, c, Pat.Plaster); m.Quad(B, A, D, E, c, Pat.Plain, 0.5f, 0.45f); m.Quad(A + Vector3.Down * 0.26f, B + Vector3.Down * 0.26f, B, A, c, Pat.Plaster); m.Quad(B + Vector3.Down * 0.26f, A + Vector3.Down * 0.26f, A, B, c, Pat.Plain, 0.55f, 0.55f);
        }
        // three trays of whatever this stall sells, and a lantern
        for (int t = 0; t < 3; t++)
        {
            float x = -0.86f + t * 0.86f; m.Box(new(0.74f, 0.14f, 0.7f), new(x, 1.12f, 0.02f), Timber.Darkened(0.1f), Pat.Boards); var good = C(new[] { "#B5532E", "#C99A3A", "#6B7F3C", "#8E3B46", "#B9A987", "#5C7F8C" }[(no * 2 + t) % 6]);
            for (int i = 0; i < 7; i++) m.Ball(new(0.12f, 0.11f, 0.12f), new(x + m.R(-0.26f, 0.26f), 1.23f + (i > 4 ? 0.1f : 0f), 0.02f + m.R(-0.24f, 0.24f)), good.Darkened(m.R(0f, 0.2f)), sides: 6, rings: 4);
        }
        Lantern(m, new(1.1f, 1.95f, 0.72f), "#FFC777", 1f); Crate(m, new(-1f, 0f, dz - 0.4f), 0.6f, 0.3f);
    }

    static void LampPost(Mason m, Vector3 foot, Node3D arm, Node3D head)
    {
        m.Drum(0.24f, 0.17f, 0.3f, foot, Iron, Pat.Metal, 8); m.Drum(0.14f, 0.1f, 0.5f, foot + Vector3.Up * 0.3f, Iron, Pat.Metal, 8); m.Drum(0.065f, 0.05f, 2.6f, foot + Vector3.Up * 0.7f, Iron, Pat.Metal, 6); m.Ball(new(0.09f, 0.12f, 0.09f), foot + Vector3.Up * 3.42f, Brass, Pat.Metal, sides: 6, rings: 4);
        if (head == null) return; var h = head.Position; var top = foot + Vector3.Up * 3.3f;
        m.Limb(new[] { top + Vector3.Down * 0.45f, top.Lerp(h, 0.5f) + Vector3.Up * 0.12f, h + Vector3.Up * 0.34f }, 0.03f, 0.025f, Iron, Pat.Metal, 5); m.Drum(0.3f, 0.06f, 0.16f, h + Vector3.Up * 0.2f, Copper, Pat.Metal, 8); m.Drum(0.1f, 0.14f, 0.05f, h + Vector3.Down * 0.26f, Iron, Pat.Metal, 8);
        for (int i = 0; i < 4; i++) { float a = Mathf.Tau * (i + 0.5f) / 4f; var o = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)); m.Limb(new[] { h + o * 0.13f + Vector3.Down * 0.24f, h + o * 0.25f + Vector3.Up * 0.2f }, 0.012f, 0.012f, Iron, Pat.Metal, 3); }
    }

    /// <summary>A block of the Ring's stone with a worn lip: at = the middle of its foot.</summary>
    public static void Step(Mason m, Vector3 at, Vector3 size) { m.Box(size, at + Vector3.Up * size.Y * 0.5f, C("#C6B78F"), Pat.Ashlar, 0.7f); m.Box(new(size.X + 0.1f, 0.14f, size.Z + 0.16f), at + Vector3.Up * (size.Y - 0.066f), C("#EDE3C8")); }

    /// <summary>The post under a lumen crystal; the crystal itself is the breakable lamp's.</summary>
    public static void LumenPost(Mason m, Vector3 foot)
    {
        m.Drum(0.36f, 0.3f, 0.22f, foot, C("#CDBF9E"), Pat.Plain, 8, 0.8f); m.Drum(0.17f, 0.11f, 0.55f, foot + Vector3.Up * 0.22f, Copper, Pat.Metal, 8); m.Drum(0.08f, 0.065f, 2.4f, foot + Vector3.Up * 0.77f, Iron.Lightened(0.1f), Pat.Metal, 6);
        m.Drum(0.07f, 0.24f, 0.2f, foot + Vector3.Up * 3.14f, Copper, Pat.Metal, 6); for (int i = 0; i < 3; i++) { float a = Mathf.Tau * i / 3f; var o = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)); m.Limb(new[] { foot + o * 0.22f + Vector3.Up * 3.3f, foot + o * 0.3f + Vector3.Up * 3.65f, foot + o * 0.2f + Vector3.Up * 3.95f }, 0.02f, 0.012f, Brass, Pat.Metal, 4); }
    }

    /// <summary>The resting place by the dais: three rounds of stone and a cluster of crystal in a brass ring.</summary>
    public static void Shrine(Mason m, Vector3 at)
    {
        m.Drum(1.15f, 1.1f, 0.18f, at, C("#A2957C"), Pat.Plain, 8, 0.8f); m.Drum(0.92f, 0.86f, 0.24f, at + Vector3.Up * 0.18f, C("#CDBF9E"), Pat.Ashlar, 8, 0.8f); m.Drum(0.7f, 0.62f, 0.2f, at + Vector3.Up * 0.42f, C("#EDE3C8"), Pat.Plain, 8, 0.85f); m.Drum(0.56f, 0.56f, 0.07f, at + Vector3.Up * 0.62f, Brass, Pat.Metal, 12);
        foreach (var (x, z, h, w, t) in new[] { (0f, 0f, 1.35f, 0.3f, 0f), (0.24f, 0.08f, 0.8f, 0.2f, -0.22f), (-0.22f, 0.12f, 0.9f, 0.2f, 0.2f), (0.05f, -0.24f, 0.65f, 0.18f, 0.05f), (-0.1f, 0.3f, 0.45f, 0.14f, 0.12f) })
            m.Frame(new Transform3D(new Basis(Vector3.Back, t), at + new Vector3(x, 0.62f, z)), () =>
            {
                for (int i = 0; i < 6; i++)
                {   // a six-sided crystal with a point: each face its own shade, so it reads as cut stone
                    float a = Mathf.Tau * i / 6f, b = Mathf.Tau * (i + 1) / 6f; Vector3 A = new(Mathf.Sin(a) * w, 0f, Mathf.Cos(a) * w), B = new(Mathf.Sin(b) * w, 0f, Mathf.Cos(b) * w), up = Vector3.Up * h * 0.72f; var c = C("#6FC4B8").Darkened(i % 3 * 0.16f);
                    m.Shine(A * 0.8f, B * 0.8f, B + up, A + up, c, false); m.Shine(A + up, B + up, Vector3.Up * h, Vector3.Up * h, c.Lightened(0.18f), false);
                }
            });
    }

    /// <summary>A festival pole and the lanterns strung from it to the next one.</summary>
    static void StringOf(Mason m, Node3D glow, string pole, Vector3 foot, float h)
    {
        string no = pole["FestivalPole".Length..]; m.Drum(0.18f, 0.12f, 0.35f, foot, C("#8C8170"), Pat.Plain, 8); m.Drum(0.07f, 0.05f, h + 0.25f, foot, C("#7A3B30"), Pat.Planks, 6); m.Ball(new(0.11f, 0.15f, 0.11f), foot + Vector3.Up * (h + 0.36f), Brass, Pat.Metal, sides: 6, rings: 4);
        foreach (float y in new[] { 0.9f, 1.7f, 2.5f }) if (y < h) m.Drum(0.085f, 0.082f, 0.14f, foot + Vector3.Up * y, C("#D9B45A"), Pat.Plain, 6);
        var on = Enumerable.Range(1, 9).Select(i => glow.GetNodeOrNull<CsgCylinder3D>($"FestivalLantern{no}_{i}")).Where(x => x != null).ToList(); if (on.Count == 0) return;
        var last = glow.GetChildren().OfType<Node3D>().Where(x => x.Name.ToString().StartsWith("FestivalPole") && x.Name != pole).OrderBy(x => (x.Position with { Y = 0f }).DistanceTo(on[^1].Position with { Y = 0f })).First();
        var pts = new List<Vector3> { foot + Vector3.Up * h }; pts.AddRange(on.Select(x => x.Position + Vector3.Up * 0.26f)); pts.Add(last.Position with { Y = (last as CsgCylinder3D)?.Height ?? h }); m.Limb(pts, 0.018f, 0.018f, Rope, Pat.Plain, 3);
        foreach (var l in on)
        {   // a paper lantern: two caps, a round belly, a tassel
            var c = (l.Material as StandardMaterial3D)?.AlbedoColor ?? Lumen; c = c.Lerp(C("#FF9A4A"), 0.35f); var p = l.Position;
            m.Ball(new(0.2f, 0.22f, 0.2f), p, c, glow: true, sides: 8, rings: 5); m.Drum(0.1f, 0.08f, 0.06f, p + Vector3.Up * 0.19f, C("#3A2A20"), Pat.Plain, 6); m.Drum(0.07f, 0.1f, 0.05f, p + Vector3.Down * 0.25f, C("#3A2A20"), Pat.Plain, 6); m.Box(new(0.03f, 0.2f, 0.03f), p + Vector3.Down * 0.36f, C("#B8432F"));
        }
    }

    /// <summary>A copper boiler on a stone bed. Its smoke stack is gone (no chimneys in this world): a valve wheel and a pipe stand there now.</summary>
    static void Boiler(Mason m, Vector3 at)
    {
        m.Drum(2f, 1.95f, 0.3f, at, C("#8C8170"), Pat.Ashlar, 14); m.Drum(1.6f, 1.6f, 2.7f, at + Vector3.Up * 0.3f, C("#8A5438"), Pat.Metal, 16, 0.7f, 1f, false); m.Ball(new(1.6f, 0.75f, 1.6f), at + Vector3.Up * 3f, C("#8A5438"), Pat.Metal, sides: 16, rings: 6);
        foreach (float y in new[] { 0.5f, 1.6f, 2.8f }) m.Drum(1.66f, 1.66f, 0.13f, at + Vector3.Up * y, Copper, Pat.Metal, 16); for (int i = 0; i < 16; i++) { float a = Mathf.Tau * i / 16f; m.Ball(new(0.05f, 0.05f, 0.05f), at + new Vector3(Mathf.Sin(a) * 1.67f, 2.86f, Mathf.Cos(a) * 1.67f), Brass, Pat.Metal, sides: 5, rings: 3); }
        m.Drum(0.24f, 0.2f, 0.7f, at + Vector3.Up * 3.6f, Copper, Pat.Metal, 8); m.Drum(0.45f, 0.45f, 0.06f, at + Vector3.Up * 4.25f, Brass, Pat.Metal, 10);
        m.Frame(at, Inward(at), () => { m.Box(new(0.95f, 0.75f, 0.12f), new(0f, 0.95f, 1.6f), Iron, Pat.Metal); m.Shine(new(-0.32f, 0.72f, 1.67f), new(0.32f, 0.72f, 1.67f), new(0.32f, 1.16f, 1.67f), new(-0.32f, 1.16f, 1.67f), C("#FF8A3A"), false); for (int i = 0; i < 4; i++) m.Box(new(0.05f, 0.5f, 0.05f), new(-0.24f + i * 0.16f, 0.94f, 1.69f), Iron); m.Drum(0.2f, 0.2f, 0.06f, new(0f, 2f, 1.62f), Brass, Pat.Metal, 10); });
    }

    /// <summary>Everything else keeps its shape and takes a surface: stone steps with a lip, planked carts, iron rails.</summary>
    static void Plain(Mason m, GeometryInstance3D g, string n)
    {
        var x = g.Transform; string k = n;
        bool stone = k.StartsWith("MantleStep") || k.EndsWith("Wall"), basalt = k.Contains("Footing"), iron = k.StartsWith("Rail") && !k.StartsWith("RailSleeper") || k.StartsWith("GasWire") || k.StartsWith("OreWagonFrame") || k.StartsWith("OreWagonWheel");
        var (c, p) = stone ? (C("#C6B78F"), Pat.Ashlar) : basalt ? (C("#77716A"), Pat.Ashlar) : iron ? (Iron, Pat.Metal) : k.StartsWith("HideDaisLip") ? (C("#EDE3C8"), Pat.Plain) : k.StartsWith("OreWagon") ? (C("#7A4630"), Pat.Metal) : (Timber.Lightened(0.06f), Pat.Boards);
        m.Frame(x, () =>
        {
            if (g is CsgBox3D b)
            {
                if (n.Contains("Crate")) { Crate(m, Vector3.Down * b.Size.Y * 0.5f, b.Size.X, 0f); return; }
                m.Box(b.Size, Vector3.Zero, c, p, stone || basalt ? 0.7f : 0.85f);
                if (n.StartsWith("MantleStep")) m.Box(new(b.Size.X + 0.16f, 0.14f, b.Size.Z + 0.1f), Vector3.Up * (b.Size.Y * 0.5f - 0.066f), C("#EDE3C8"), Pat.Plain);
                if (n == "OreWagonBody") { foreach (float s in new[] { -1f, 1f }) { m.Box(new(0.08f, b.Size.Y + 0.06f, 0.12f), new(s * b.Size.X * 0.5f, 0f, 0.7f), Iron); m.Box(new(0.08f, b.Size.Y + 0.06f, 0.12f), new(s * b.Size.X * 0.5f, 0f, -0.7f), Iron); } for (int i = 0; i < 12; i++) m.Ball(new(0.3f, 0.24f, 0.3f), new(m.R(-0.45f, 0.45f), b.Size.Y * 0.5f + m.R(0f, 0.2f), m.R(-0.9f, 0.9f)), i % 4 == 0 ? C("#5FA8B0") : C("#5A5450"), Pat.Earth, sides: 5, rings: 3, rough: 0.3f); }
                if (n.EndsWith("CartBed")) foreach (float s in new[] { -1f, 1f }) m.Frame(new Transform3D(new Basis(Vector3.Right, Mathf.Pi * 0.5f), new Vector3(0f, -0.75f, s * (b.Size.Z * 0.5f + 0.1f) - 0.04f)), () => { m.Drum(0.6f, 0.6f, 0.08f, Vector3.Zero, Timber, Pat.Planks, 14); m.Drum(0.14f, 0.14f, 0.16f, Vector3.Down * 0.04f, Iron, Pat.Metal, 8); });
            }
            else if (g is CsgCylinder3D r) m.Drum(r.Radius, r.Radius, r.Height, Vector3.Down * r.Height * 0.5f, c, p, r.Radius > 0.2f ? 12 : 6);
        });
    }

    // ------------------------------------------------------------------ the six ways out
    /// <summary>A road out: its paving moves with the road's own box (the open world lays it down as a ramp).</summary>
    static void RoadOut(CsgBox3D b, Style s)
    {
        var m = new Mason(931); var h = b.Size * 0.5f; m.Box(b.Size, Vector3.Zero, C("#8E8474"), Pat.Setts, 0.8f);
        foreach (float k in new[] { -1f, 1f }) m.Box(new(0.42f, 0.2f, b.Size.Z), new(k * (h.X - 0.2f), h.Y + 0.02f, 0f), C("#CDBF9E"), Pat.Plain, 0.8f);
        var o = m.Build(b, 420f); if (o != null) o.Name = "Road";
    }

    /// <summary>Two stone posts with copper caps where the road leaves the ring, an iron arch between them, and the name of where it goes.</summary>
    static void GateLabel(Node3D home, Node3D root, CsgBox3D exit, Mason m, Style s)
    {
        float deg = Deg(exit.Position); var at = Round(deg, Face - 0.4f); const float side = 4.75f; var trim = C(s.Trim); string sign = exit.Name.ToString().Replace("Exit_", "Sign_");
        m.Frame(at, Inward(at), () =>
        {
            foreach (float k in new[] { -1f, 1f })
            {
                var p = new Vector3(k * side, 0f, 0f); m.Box(new(1.1f, 0.5f, 1.1f), p + Vector3.Up * 0.25f, C("#8C8170"), Pat.Plain, 0.75f); m.Box(new(0.86f, 6.4f, 0.86f), p + Vector3.Up * 3.4f, C("#D2C09A"), Pat.Ashlar, 0.7f);
                foreach (float y in new[] { 3.6f, 6.5f }) m.Box(new(1.12f, 0.2f, 1.12f), p + Vector3.Up * y, trim, Pat.Plain, 0.8f); m.Drum(0.78f, 0.12f, 1.2f, p + Vector3.Up * 6.6f, Copper, Pat.Tiles, 8); m.Ball(new(0.14f, 0.2f, 0.14f), p + Vector3.Up * 7.95f, Brass, Pat.Metal, sides: 6, rings: 4);
                foreach (float q in new[] { 0f, 0.8f }) m.Lamp(new(0.2f, 0.7f, 0.2f), p + new Vector3(0f, 4.55f, 0.62f), Lumen, new(0.06f, q, 0.06f)); m.Drum(0.1f, 0.26f, 0.22f, p + new Vector3(0f, 4.05f, 0.62f), Copper, Pat.Metal, 7);
            }
            Vector3 Arc(float t, float r) => new(Mathf.Cos(Mathf.Pi * t) * side, 5.3f + Mathf.Sin(Mathf.Pi * t) * r, 0f); const int n = 16;
            foreach (float r in new[] { 1.5f, 2.1f }) m.Limb(Enumerable.Range(0, n + 1).Select(i => Arc(i / (float)n, r)).ToArray(), 0.055f, 0.055f, Iron, Pat.Metal, 5);
            for (int i = 1; i < n; i++) m.Limb(new[] { Arc(i / (float)n, 1.5f), Arc((i + (i % 2 == 0 ? 0.5f : -0.5f)) / n, 2.1f) }, 0.025f, 0.025f, Iron, Pat.Metal, 3);
            m.Box(new(5.4f, 0.86f, 0.1f), new(0f, 6.35f, 0f), C("#E9E1CC")); m.Box(new(5.24f, 0.7f, 0.14f), new(0f, 6.35f, 0f), Plate(s)); foreach (float k in new[] { -1f, 1f }) m.Limb(new[] { new Vector3(k * 2.4f, 6.75f, 0f), new Vector3(k * 2.4f, 7.1f, 0f) }, 0.03f, 0.03f, Iron, Pat.Metal, 4);
        });
        var body = new StaticBody3D { Name = "Gate" + exit.Name, Position = at, Rotation = new(0f, Inward(at), 0f) }; home.AddChild(body);
        foreach (float k in new[] { -1f, 1f }) body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new(0.9f, 7f, 0.9f) }, Position = new(k * side, 3.5f, 0f) });
        foreach (float f in new[] { 1f, -1f })
        {
            var l = new Label3D { Name = f > 0f ? "In" : "Out", Text = root.GetNodeOrNull<Label3D>($"Signs/{sign}")?.Text ?? "", FontSize = 72, PixelSize = 0.0052f, Position = new(0f, 6.35f, f * 0.09f), Rotation = new(0f, f > 0f ? 0f : Mathf.Pi, 0f), Modulate = C("#F2E7C9"), OutlineSize = 0, Width = 990f, VisibilityRangeEnd = 75f, DoubleSided = false };
            if (EngineCalls.Load<FontFile>("res://fonts/Cinzel.ttf") is { } font) l.Font = font; l.SetMeta("sign", sign); l.AddToGroup(GateGroup); body.AddChild(l);
        }
    }
}
