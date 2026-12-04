using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Levels;

/// <summary>v9 world chemistry (OPTION, 12/03): the ground and props of the big boss arenas, so every fight has
/// environmental play on top of the combat thread's moves (vault Claude/story/Big_fight_scripts_v1_OPTION.md, boss data
/// in data/bosses/). One node per fight: <see cref="Build"/> paints the arena round a centre and makes its breakables;
/// <see cref="Bind"/> listens to the fight's <see cref="Remiris.Systems.FightDriver"/> (phase changes and moves); the
/// queries (<see cref="LitAt"/>, <see cref="SealBlocked"/>, <see cref="Anchored"/> ...) answer for any position, so the
/// fight asks them for every seat (co-op player 2 the same as player 1). Notes (<see cref="Noted"/>) tell the fight what
/// the world did ("regrow_lost", "row_gap", "flock_scatter" ...); damage and staggers stay the fight's.
/// Arenas: archon_cassius (door landing), army_wade (plaza duel), hunt_almoner / hunt_shepherd / hunt_mender /
/// hunt_reader / hunt_chandler (the five priests' stands), celestial part "tier2" (the stopped sky) and "tier3" (the
/// crater). Overtime's road is in LevelChemistry (OvertimeKit). All sizes and numbers PROTOTYPE.</summary>
public partial class BossArenaChemistry : Node3D
{
    public static BossArenaChemistry Active { get; private set; }
    public string BossId { get; private set; } = "";
    public string Part { get; private set; } = "";
    public Vector3 Centre { get; private set; }
    public float Radius { get; private set; } = 14f;
    public int Stage { get; private set; }
    public event Action<string> Noted;
    public readonly List<string> Notes = new();
    /// <summary>Where the boss stands (the fight sets it; ground_well and the like use it).</summary>
    public Func<Vector3> BossAt;
    /// <summary>Tests: where the seats stand.</summary>
    public List<Vector3> SeatsOverride;

    public readonly List<Breakable> Pillars = new(), Rows = new(), Tanks = new(), Shelves = new(), Mains = new(), Awnings = new(),
        Bales = new(), Cauldrons = new(), Watchtower = new();
    public readonly List<Rect2> Runnels = new(), Stretches = new();
    public readonly List<Node3D> Cover = new();
    /// <summary>The door (Cassius) or the plaza door (Wade): the seal light comes from here.</summary>
    public Vector3 Door { get; private set; }
    public bool Dark { get; private set; }
    float _darkLeft, _clock, _pillarFall = -1f;
    readonly List<(Vector3 at, float until)> _lights = new();
    readonly HashSet<int> _litStretch = new();
    public bool RegrowLost { get; private set; }

    public sealed class Prop { public string Kind; public Polarity Element; public Polarity? Extra; public float Strength = 2f; public Vector3 At; public bool Spent; public Node3D Look; }
    /// <summary>A lamp-like light the arena keeps: Cassius's five priest braziers (Id = the priest) and the window room's
    /// seven tether lamps (Id = "lamp0".."lamp6"). Lit ones count as light for <see cref="LitAt"/>.</summary>
    public sealed class Flame { public string Id; public Vector3 At; public bool Lit; }
    public readonly List<Flame> Braziers = new(), Lamps = new();
    /// <summary>The Chandler's grate walks (local rects): a surge makes the walk beside a standing main live.</summary>
    public readonly List<Rect2> Walks = new();
    float _surgeLeft;
    public bool Surging => _surgeLeft > 0f;
    /// <summary>The stopped sky's props: a frozen bolt (Volt) or wave (Aqua), or a stopped flame (Pyre).</summary>
    public readonly List<Prop> Props = new();

    public const float LightRadius = 6f, LightSeconds = 10f, DarkSeconds = 10f, PillarFallSeconds = 20f;
    // 12/04 boss elements (all PROTOTYPE): a brazier or lamp lights 4 m and a cast within 2.2 m reaches it; a surge holds
    // the walks live 3 s and comes every 14 s while the Chandler's arena is dark; ink runs 3 m off a wetted shelf; a cast
    // within 3 m of a held prop works on it; Thrum looses a held prop at the Celestial.
    public const float TetherPosture = 0.25f, FlameLight = 4f, FlameReach = 2.2f, SurgeSeconds = 3f, SurgeEvery = 14f, InkRun = 3f, PropReach = 3f;
    float _surgeClock;
    readonly HashSet<Breakable> _inked = new();

    // ------------------------------------------------------------------ build
    public static BossArenaChemistry Build(Node parent, string bossId, Vector3 centre, string part = "", float yawDeg = 0f)
    {
        var a = new BossArenaChemistry { Name = "BossArena_" + bossId, BossId = bossId, Part = part, Centre = centre };
        parent.AddChild(a);
        a.GlobalPosition = centre;
        a.RotationDegrees = new Vector3(0, yawDeg, 0);
        a.Make();
        Active = a;
        return a;
    }

    /// <summary>The door landing as the moon block-out builds it (room moon_door_landing, 36 x 30, door at z 30): the
    /// same chemistry as <see cref="Cassius"/>, on the room's own floor and its three cover pillars.</summary>
    public static BossArenaChemistry DoorLanding(Blockout level, BlockoutData.Room r)
    {
        var a = new BossArenaChemistry { Name = "BossArena_archon_cassius", BossId = "archon_cassius", Radius = 18f };
        level.AddChild(a);
        a.GlobalTransform = new Transform3D(level.GlobalBasis, level.World(r, new Vector3(0, 0, 15f)));
        a.Centre = a.GlobalPosition;
        a.Floor(0, 0, r.W - 0.5f, r.L - 0.5f, Surface.Stone, false);
        a.Floor(0, 14f, 10f, 2f, Surface.Ancient, false);
        a.Door = a.W(0, 15f, 1.5f);
        foreach (float x in new[] { -4f, 4f })
        {
            a.Floor(x, 7f, 1.5f, 12f, Surface.Water, false);
            a.Runnels.Add(new Rect2(x - 0.75f, 1f, 1.5f, 12f));
        }
        foreach (var o in r.Objects.Where(o => o.Kind == "cover_pillar"))
            if (level.Markers.TryGetValue(o.Id, out var m) && ElementWorld.FindBreakable(m) == null)
            {
                var b = new Breakable { Name = "Breakable", Mat = StructMat.Stone, Owned = false, MaxHp = 300f };
                m.AddChild(b);
                a.Pillars.Add(b);
            }
        a.PriestBraziers(15f);
        Active = a;
        return a;
    }

    public override void _EnterTree() { ElementWorld.Reacted += OnReacted; ElementWorld.Cast += OnCast; }
    public override void _ExitTree()
    {
        ElementWorld.Reacted -= OnReacted;
        ElementWorld.Cast -= OnCast;
        if (Active == this) Active = null;
        if (BossId == "celestial") ElementWorld.StartTime();
    }

    Vector3 W(float x, float z, float y = 0f) => Centre + Transform.Basis * new Vector3(x, y, z);
    void Floor(float x, float z, float w, float l, Surface s, bool outdoors) => ElementWorld.Paint(W(x, z, 0.02f), new Vector2(w, l), s, outdoors);
    void Disc(float r, Surface s, bool outdoors) { for (float x = -r; x <= r; x += 2f) { float h = Mathf.Sqrt(Mathf.Max(0f, r * r - x * x)); Floor(x, 0, 2f, h * 2f, s, outdoors); } }

    Breakable Piece(string name, float x, float z, Vector3 size, StructMat mat, float hp = 0f, bool cracked = false)
    {
        var box = new CsgBox3D { Name = name, Size = size, UseCollision = true };
        AddChild(box);
        box.GlobalPosition = W(x, z, size.Y * 0.5f);
        var b = new Breakable { Name = "Breakable", Mat = mat, Owned = false, MaxHp = hp, Cracked = cracked };
        box.AddChild(b);
        return b;
    }

    void Make()
    {
        switch (BossId)
        {
            case "archon_cassius": Cassius(); break;
            case "army_wade": Wade(); break;
            case "hunt_almoner": Almoner(); break;
            case "hunt_shepherd": Shepherd(); break;
            case "hunt_mender": Mender(); break;
            case "hunt_reader": Reader(); break;
            case "hunt_chandler": Chandler(); break;
            case "celestial": if (Part == "tier1") Window(); else if (Part == "tier2") Sky(); else Crater(); break;
        }
        Dress?.Invoke(this, BossId);   // the art thread's pieces over the stand-in boxes (ProxyProps.SwapBoxes)
    }

    /// <summary>Art hook-up, set at boot where the art code is in (art thread 12/04):
    /// Dress = Remiris.Art.ProxyProps.SwapBoxes dresses every named box (keeps its collision and Breakable);
    /// PriestLight = Remiris.Art.ProxyProps.PriestLight darkens a priest's brazier on Cassius's landing when he spends them;
    /// SetState = Remiris.Art.ProxyProps.SetState for broken / lit / dark / ink-run / burning / ash.</summary>
    public static System.Action<Node, string> Dress;
    public static System.Action<Node, string, bool> PriestLight;
    public static System.Action<Node, string> SetState;
    /// <summary>Art: ProxyProps.SkyProp(arena, kind, at, index) dresses a stopped-sky prop and returns its look (or null).</summary>
    public static System.Func<Node3D, string, Vector3, int, Node3D> SkyProp;
    /// <summary>Art: ProxyProps.DressMote(mesh) hides a sin mote's sphere and adds the crowned orb.</summary>
    public static System.Action<MeshInstance3D> DressMote;

    /// <summary>The door landing (28 m round, moon stone; the door's arc is Inheritance stone). Two runnels weep from the
    /// door: Aqua widens them, Volt in them shocks whoever stands there (him too), and Hoarfrost freezes them into ice that
    /// grips the boots of whoever froze it: standing on your own ice anchors you against the seal pull. Three stone
    /// pillars break the seal line; when the mantle opens they crack and fall 20 s later (Thrum brings a cracked one down
    /// at once). The priests' crafts: the sludge tide lays a band of sludge Aqua washes off for good and Pyre burns off
    /// (a burning band nobody should stand in); the dimmed landing goes dark for 10 s, and any Pyre cast lights 6 m.</summary>
    void Cassius()
    {
        Radius = 14f;
        Disc(14f, Surface.Stone, false);
        Door = W(0, -14f, 1.5f);
        Floor(0, -13f, 8f, 2f, Surface.Ancient, false);
        foreach (float x in new[] { -4f, 4f })
        {
            Floor(x, -6f, 1.5f, 12f, Surface.Water, false);
            Runnels.Add(new Rect2(x - 0.75f, -12f, 1.5f, 12f));
        }
        float[][] p = { new[] { -6f, -3f }, new[] { 6f, -3f }, new[] { 0f, 3f } };
        foreach (var xy in p) Pillars.Add(Piece("Pillar", xy[0], xy[1], new Vector3(1.6f, 5f, 1.6f), StructMat.Stone, 300f));
        PriestBraziers(-14f);
    }

    /// <summary>12/04: five braziers in an arc before the door, one per priest (hand order of the landing art). A brazier
    /// burns while its priest lives and lends Cassius that priest's craft; Aqua on a burning brazier puts it out for the
    /// rest of the stage ("brazier_out_&lt;priest&gt;"): his palm loses that craft until the next stage relights it. The
    /// lit braziers are also light when the landing goes dark (the Chandler's craft), so every brazier doused is a craft
    /// gone and a lamp gone.</summary>
    void PriestBraziers(float doorZ)
    {
        float dir = Mathf.Sign(doorZ);
        for (int i = 0; i < Remiris.Art.ProxyProps.Priests.Length; i++)
        {
            string pid = Remiris.Art.ProxyProps.Priests[i];
            float a = Mathf.Lerp(-0.9f, 0.9f, i / 4f);
            Braziers.Add(new Flame { Id = pid, At = W(Mathf.Sin(a) * 9f, doorZ - dir * Mathf.Cos(a) * 9f, 1.2f), Lit = PriestLives(pid) });
        }
    }

    /// <summary>Set by tests or the fight: does this priest live? Default reads the campaign flags.</summary>
    public Func<string, bool> PriestLivesOverride;
    bool PriestLives(string pid) => PriestLivesOverride?.Invoke(pid) ?? !Remiris.Core.StoryFlags.Has(Remiris.Story.Campaign.FlagPriestDead + pid);

    /// <summary>Is this priest's brazier burning (an unknown id counts as burning)?</summary>
    public bool BrazierLit(string pid) { var b = Braziers.FirstOrDefault(x => x.Id == pid); return b == null || b.Lit; }

    /// <summary>Put a priest's brazier out (doused, or Cassius spent that priest): "brazier_out_&lt;priest&gt;".</summary>
    public void PutOut(string pid)
    {
        var b = Braziers.FirstOrDefault(x => x.Id == pid && x.Lit);
        if (b == null) return;
        b.Lit = false;
        if (GetParent() != null) Remiris.Art.ProxyProps.PriestLight(GetParent(), pid, false);
        Note("brazier_out_" + pid);
    }

    /// <summary>Relight the braziers of the living (the fight sets PriestLivesOverride after building, so it calls this).</summary>
    public void RelightBraziers() { foreach (var b in Braziers) b.Lit = PriestLives(b.Id); }

    /// <summary>The plaza at Choke 4 (30 m, open sky, stone). The fountain basin holds water; rain wets the plaza. Two rows
    /// of Cult tower shields (timber, an iron rim: hp 20) stand along the sides: a Thrum slam or fire opens a gap
    /// ("row_gap"), and at his first break the rows close in 3 m. His ground well dents the plaza: water or wet ground
    /// within 8 m runs into the dent at his feet, so a Volt cast then finds him standing in a puddle in plate. Ice in his
    /// charge path sends him sliding past ("wade_slid").</summary>
    void Wade()
    {
        Radius = 15f;
        Floor(0, 0, 30f, 30f, Surface.Stone, true);
        Floor(0, 6f, 6f, 6f, Surface.Water, true);
        Door = W(0, -15f, 1.5f);
        foreach (float x in new[] { -11f, 11f })
            for (int i = 0; i < 6; i++)
            {
                var b = Piece("ShieldRow", x, -7.5f + i * 3f, new Vector3(0.4f, 2f, 2.6f), StructMat.Timber, 20f);
                b.Broke += _ => Note("row_gap");
                Rows.Add(b);
            }
    }

    /// <summary>The great relief hall (20 x 16, plank floor). Three relief tables under cloth awnings (the awnings burn
    /// fast and fall on the tables); two soup cauldrons: a heavy hit or a blast tips one ("cauldron_tipped") and the hot soup spreads
    /// a 4 m pool with steam, which carries Volt into her Binders and freezes them in place under Hoarfrost. Fire in a
    /// hall full of hostages is noted ("hall_fire").</summary>
    void Almoner()
    {
        Radius = 10f;
        Floor(0, 0, 20f, 16f, Surface.Planks, false);
        for (int i = 0; i < 3; i++)
        {
            float x = -6f + i * 6f;
            var table = Piece("ReliefTable", x, -4f, new Vector3(3f, 0.9f, 1.2f), StructMat.Timber);
            var awning = Piece("Awning", x, -4f, new Vector3(3.4f, 0.1f, 2f), StructMat.Cloth);
            awning.GetParent<Node3D>().GlobalPosition += Vector3.Up * 2.2f;
            awning.SupportedBy.Add(table);
            awning.Broke += _ => Note("awning_fell");
            Awnings.Add(awning);
        }
        foreach (float x in new[] { -5f, 5f }) Cauldrons.Add(Piece("Cauldron", x, 4f, new Vector3(1.2f, 1f, 1.2f), StructMat.Metal, 400f));
    }

    /// <summary>The pens on the Reach edge (24 m, open sky, grass). Three mud pens (Hoarfrost skins them with ice and the
    /// Hulk slides; Pyre fizzles on them), two water troughs, six straw bales that go up at a touch: a burning bale
    /// scatters the flock ("flock_scatter") and the fire runs the grass toward whoever is downwind.</summary>
    void Shepherd()
    {
        Radius = 12f;
        Floor(0, 0, 24f, 24f, Surface.Grass, true);
        foreach (var x in new[] { -7f, 0f, 7f }) Floor(x, 6f, 6f, 6f, Surface.Mud, true);
        foreach (var x in new[] { -4f, 4f }) Floor(x, -2f, 2f, 1f, Surface.Water, true);
        for (int i = 0; i < 6; i++)
        {
            var b = Piece("Bale", -10f + i * 4f, -8f, new Vector3(1.4f, 1f, 1f), StructMat.Cloth, 30f);
            Bales.Add(b);
        }
    }

    /// <summary>The lab under the Warrenrow digs (18 x 14, stone). Four glass sludge tanks along the walls: a hit breaks
    /// one and spills a 5 m pool of sludge ("tank_spilled"). The Aqua edge: washing any sludge here clean takes the
    /// Warden's regrowth away for the rest of the fight ("regrow_lost"). Pyre on a spill burns hot and oils the flock.</summary>
    void Mender()
    {
        Radius = 9f;
        Floor(0, 0, 18f, 14f, Surface.Stone, false);
        foreach (var (x, z) in new[] { (-7f, -5f), (7f, -5f), (-7f, 5f), (7f, 5f) })
        {
            var t = Piece("SludgeTank", x, z, new Vector3(1.4f, 2.2f, 1.4f), StructMat.Glass);
            float sx = x * 0.8f, sz = z * 0.8f;
            t.Broke += _ => { Floor(sx, sz, 5f, 5f, Surface.Sludge, false); Note("tank_spilled"); };
            Tanks.Add(t);
        }
    }

    /// <summary>The deep stacks under Inkward (20 m, plank floor). Eight timber shelves in two ranks with loose pages
    /// (cloth) on the floor between them, so a fire runs the aisle and brings the shelves down as cover burns away
    /// ("shelf_fell"). A brass rail rings the reading pit: Volt on it shocks everyone on the rail, the Reader at his lectern
    /// too. 12/04: every shelf holds ink. Aqua on a shelf makes its ink run ("ink_run"): a 3 m black slick in the aisle that
    /// burns hot like sludge, so Aqua then Pyre turns one aisle into a fire wall; his unwrite move spills the nearest
    /// shelf's ink at his feet, which a Pyre cast can light under him.</summary>
    void Reader()
    {
        Radius = 10f;
        Floor(0, 0, 20f, 20f, Surface.Planks, false);
        foreach (var x in new[] { -6f, 6f })
        {
            Floor(x, 0, 1.6f, 14f, Surface.Cloth, false);
            for (int i = 0; i < 4; i++)
            {
                var s = Piece("Shelf", x + (x < 0 ? -1.6f : 1.6f), -6f + i * 4f, new Vector3(0.8f, 3f, 3f), StructMat.Timber);
                s.Broke += _ => Note("shelf_fell");
                Shelves.Add(s);
            }
        }
        for (int i = 0; i < 16; i++)
        {
            float a = i / 16f * Mathf.Tau;
            ElementWorld.Paint(W(Mathf.Cos(a) * 3.5f, Mathf.Sin(a) * 3.5f, 0.03f), new Vector2(1.4f, 1.4f), Surface.Metal, false);
        }
    }

    /// <summary>A substation under the Lumen Ring (22 x 18). Iron grate walks along four crystal mains (Volt or Pyre
    /// overcharges a main and it blows), seep puddles at their feet, and three dark stretches: while the arena is dark,
    /// a Pyre cast or a fire in a stretch keeps that stretch lit for the rest of the phase (her Pyre edge). 12/04: the mains
    /// surge. Her lamps_out and false_dawn moves, a Volt cast on a standing main, and every 14 s while the arena is dark,
    /// send a surge down the walks: for 3 s a walk with a standing main beside it is live ("mains_surge"), so stand off the
    /// grates when the hum rises, and lure her onto one. A blown main kills its walk's half.</summary>
    void Chandler()
    {
        Radius = 11f;
        Floor(0, 0, 22f, 18f, Surface.Stone, false);
        foreach (var z in new[] { -6f, 6f })
        {
            Floor(0, z, 18f, 1.5f, Surface.Metal, false);
            Walks.Add(new Rect2(-9f, z - 0.75f, 18f, 1.5f));
            foreach (var x in new[] { -6f, 6f })
            {
                var m = Piece("CrystalMain", x, z + (z < 0 ? -1.4f : 1.4f), new Vector3(1f, 2.4f, 1f), StructMat.Crystal);
                m.Broke += _ => Note("main_blown");
                Mains.Add(m);
                Floor(x, z + (z < 0 ? 1.6f : -1.6f), 2f, 1.5f, Surface.Water, false);
            }
        }
        foreach (var x in new[] { -7f, 0f, 7f }) Stretches.Add(new Rect2(x - 3f, -3f, 6f, 6f));
    }

    /// <summary>Tier 1, the window room: dim, the stair of seven climbing to the seal stone, a tether line from each step's
    /// lamp up into the membrane where the puppet's threads hang. 12/04: the room is dark; a Pyre or Dawnlight cast lights
    /// a lamp for good ("lamp_lit"), a Shadow's dark puts one out; Volt on a lit lamp runs its tether up into the threads
    /// ("tether_shock": the fight fills the puppet's bar, so the thread cut comes sooner). Only the lamps are added here:
    /// the room's floor and stair are the level's.</summary>
    void Window()
    {
        Radius = 12f;
        for (int i = 0; i < 7; i++) Lamps.Add(new Flame { Id = "lamp" + i, At = W(-4.5f + i * 1.5f, -2f - i * 1.2f, 0.6f + i * 0.5f) });
        Dark = true; _darkLeft = float.MaxValue;
    }

    /// <summary>Tier 2, the stopped sky: no ground, time stopped. Frozen bolts, a stopped wave and a stopped flame hang
    /// in the air: thrown into the Celestial they land as their element at full strength (<see cref="Throw"/>). 12/04: a
    /// power cast at a held prop works on it. Volt charges the wave (thrown, it lands as Aqua and Volt at once), Pyre feeds
    /// the flame (it lands half again as strong), Aqua on the flame or Pyre on the wave spends it (a wasted prop, a
    /// lesson), and Thrum looses any held prop straight at the Celestial from range ("prop_released").</summary>
    void Sky()
    {
        Radius = 40f;
        int n = 0;
        foreach (var (k, e) in new[] { ("bolt", Polarity.Electrostatic), ("bolt", Polarity.Electrostatic), ("bolt", Polarity.Electrostatic), ("wave", Polarity.Aqua), ("flame", Polarity.Thermal) })
        {
            float a = n++ / 5f * Mathf.Tau;
            Props.Add(new Prop { Kind = k, Element = e, At = W(Mathf.Cos(a) * 18f, Mathf.Sin(a) * 18f, 12f + n * 2f) });
        }
        // combat 12/04: four perches (stopped birds and a cloud) the horizon fold can't crush. At ground height until the
        // flight prototype lands; then lift them to the flight band.
        for (int i = 0; i < 4; i++) { float a = (i + 0.5f) / 4f * Mathf.Tau; Props.Add(new Prop { Kind = "perch", At = W(Mathf.Cos(a) * 12f, Mathf.Sin(a) * 12f, 0f) }); }
        for (int i = 0; i < Props.Count; i++) Props[i].Look = SkyProp?.Invoke(this, Props[i].Kind, Props[i].At, i);   // art: ProxyProps.SkyProp
        ElementWorld.StopTime();
    }

    /// <summary>Tier 3, the crater on the Endless Reach (40 m round, time stopped). Fused glass and ash in the bowl (nothing
    /// burns), frozen grass on the rim, stopped rain lying in puddles, a cracked watchtower (Thrum brings it down:
    /// "tower_fell") and a frozen rider for cover. Nothing in the stopped world moves until a power touches it, and a
    /// touched fire cannot spread into the held grass beside it.</summary>
    void Crater()
    {
        Radius = 20f;
        Disc(20f, Surface.Grass, true);
        Disc(12f, Surface.Ash, true);
        foreach (var (x, z) in new[] { (-6f, 4f), (5f, -5f), (8f, 6f) }) Floor(x, z, 3f, 3f, Surface.Water, true);
        var t = Piece("Watchtower", 14f, -10f, new Vector3(3f, 9f, 3f), StructMat.Stone, 200f, cracked: true);
        t.Broke += _ => { Note("tower_fell"); SetState?.Invoke(t, "fell"); };
        Watchtower.Add(t);
        var rider = new CsgBox3D { Name = "FrozenRider", Size = new Vector3(1f, 2.6f, 2.4f), UseCollision = true };
        AddChild(rider);
        rider.GlobalPosition = W(-10f, -8f, 1.3f);
        Cover.Add(rider);
        ElementWorld.StopTime();
    }

    // ------------------------------------------------------------------ the fight
    /// <summary>Follow a fight: its phase changes and moves change the arena.</summary>
    public void Bind(Remiris.Systems.FightDriver d)
    {
        d.PhaseChanged += ph => SetStage(ph.Stage);
        d.MoveActive += m => OnMove(m.Id);
    }

    public void SetStage(int s)
    {
        if (s == Stage) return;
        Stage = s;
        _litStretch.Clear();
        RelightBraziers();
        switch (BossId)
        {
            case "archon_cassius" when s == 3:
                foreach (var p in Pillars.Where(p => !p.Broken)) { p.Cracked = true; }
                _pillarFall = PillarFallSeconds;
                Note("pillars_cracked");
                break;
            case "army_wade" when s == 1:
                foreach (var r in Rows.Where(r => !r.Broken))
                {
                    var n = r.GetParent<Node3D>();
                    var local = ToLocal(n.GlobalPosition);
                    n.GlobalPosition = ToGlobal(local with { X = local.X - Mathf.Sign(local.X) * 3f });
                }
                Note("rows_close");
                break;
            case "hunt_chandler" when s >= 1:
                Dim(9999f);
                break;
        }
    }

    public void OnMove(string id)
    {
        switch (id)
        {
            case "sludge_tide": SludgeTide(); break;
            case "dimmed_arena": Dim(DarkSeconds); break;
            case "ground_well": GroundWell(); break;
            case "charge" when BossAt != null && ElementWorld.Slippery(BossAt()): Note("wade_slid"); break;
            case "lamps_out" or "false_dawn" when BossId == "hunt_chandler": Surge(); break;
            case "unwrite" when BossId == "hunt_reader" && BossAt != null:
                var near = Shelves.Where(x => !x.Broken && !_inked.Contains(x)).OrderBy(x => x.DistanceTo(BossAt())).FirstOrDefault();
                if (near != null) { _inked.Add(near); var at = ToLocal(BossAt()); Floor(at.X, at.Z, InkRun, InkRun, Surface.Sludge, false); Note("ink_run"); }
                break;
        }
    }

    /// <summary>A 4 m band of sludge from the door to the kneel ring.</summary>
    public void SludgeTide()
    {
        Floor(0, 0, 4f, Radius * 1.6f, Surface.Sludge, false);
        Note("sludge_tide");
    }

    public void Dim(float seconds) { Dark = true; _darkLeft = seconds; Note("dark"); }

    /// <summary>The Chandler's mains surge: the walks beside standing mains go live for 3 s.</summary>
    public void Surge()
    {
        if (Walks.Count == 0) return;
        _surgeLeft = SurgeSeconds; _surgeClock = 0f;
        for (int w = 0; w < Walks.Count; w++)
        {
            if (!WalkFed(w)) continue;
            var r = Walks[w];
            for (float x = r.Position.X + 1f; x < r.End.X; x += 2f) ElementWorld.ApplyStimulusAt(W(x, r.GetCenter().Y, 0.05f), Stimulus.Shock, 1f, 1f, this);
        }
        Note("mains_surge");
    }

    bool WalkFed(int w)
    {
        var r = Walks[w].Grow(2f);
        return Mains.Any(m => !m.Broken && r.HasPoint(new Vector2(ToLocal(m.Center).X, ToLocal(m.Center).Z)));
    }

    /// <summary>On a live walk right now (a surge is running and a standing main feeds this walk).</summary>
    public bool LiveAt(Vector3 p)
    {
        if (!Surging) return false;
        var local = ToLocal(p); var q = new Vector2(local.X, local.Z);
        for (int w = 0; w < Walks.Count; w++) if (Walks[w].Grow(0.3f).HasPoint(q) && WalkFed(w)) return true;
        return false;
    }

    /// <summary>Wade's ground well: wet ground and water within 8 m run into the dent at his feet.</summary>
    public void GroundWell()
    {
        if (BossAt == null) return;
        var at = BossAt();
        bool wet = ElementWorld.Raining || ElementWorld.Grid.In(at, 8f).Any(c => c.Now == Surface.Water || c.Wet > 0f);
        if (!wet) return;
        ElementWorld.Paint(at with { Y = Centre.Y + 0.02f }, new Vector2(3f, 3f), Surface.Water, true);
        Note("well_puddle");
    }

    // ------------------------------------------------------------------ queries (ask them per seat)
    public List<Vector3> Seats()
    {
        if (SeatsOverride != null) return SeatsOverride;
        if (!IsInsideTree()) return new();
        return Remiris.Coop.CoopWorld.Seats(GetTree()).Where(p => IsInstanceValid(p) && p.IsInsideTree()).Select(p => p.GlobalPosition).ToList();
    }

    /// <summary>Lit while the arena is dark: within 6 m of fire, of a Pyre or Dawnlight cast in the last 10 s, or inside a
    /// stretch a Pyre cast lit this phase. Always true while the arena is not dark.</summary>
    public bool LitAt(Vector3 p)
    {
        if (!Dark) return true;
        if (_lights.Any(l => l.at.DistanceTo(p) <= LightRadius)) return true;
        if (Braziers.Concat(Lamps).Any(f => f.Lit && f.At.DistanceTo(p) <= FlameLight)) return true;
        if (ElementWorld.Grid.In(p, LightRadius).Any(c => c.Burning)) return true;
        if (Breakable.All.Any(b => b.Burning && b.DistanceTo(p) <= LightRadius)) return true;
        var local = ToLocal(p);
        for (int i = 0; i < Stretches.Count; i++) if (_litStretch.Contains(i) && Stretches[i].HasPoint(new Vector2(local.X, local.Z))) return true;
        return false;
    }

    /// <summary>The seal line from the door to this seat passes through a standing pillar.</summary>
    public bool SealBlocked(Vector3 seat)
    {
        var a = new Vector2(Door.X, Door.Z); var b = new Vector2(seat.X, seat.Z);
        foreach (var p in Pillars.Where(p => !p.Broken))
        {
            var c = p.Center; var q = new Vector2(c.X, c.Z);
            var ab = b - a; float t = Mathf.Clamp((q - a).Dot(ab) / Mathf.Max(0.001f, ab.LengthSquared()), 0f, 1f);
            if ((a + ab * t).DistanceTo(q) <= 1.1f && t < 0.98f) return true;
        }
        return false;
    }

    /// <summary>Standing on ice a player froze grips the boots: anchored against the seal pull (or Wade's well).</summary>
    public bool Anchored(Vector3 seat)
    {
        var c = ElementWorld.CellAt(seat) ?? ElementWorld.CellAt(seat + Vector3.Down * 0.3f);
        return c is { Now: Surface.Ice, By: { } by } && Remiris.Systems.GrammarNotebook.ByPlayer(by);
    }

    /// <summary>Every seat at once: how many are anchored, shielded by a pillar, in the light.</summary>
    public (int anchored, int shielded, int lit) SeatReport()
    {
        var s = Seats();
        return (s.Count(Anchored), s.Count(SealBlocked), s.Count(LitAt));
    }

    public Prop NearestProp(Vector3 seat, float reach = 4f) => Props.Where(p => !p.Spent && p.At.DistanceTo(seat) <= reach).OrderBy(p => p.At.DistanceTo(seat)).FirstOrDefault();

    /// <summary>Throw a stopped prop at a point: it lands as its element at full strength (the fight adds the damage to the
    /// Celestial). Returns the cells and structures that reacted.</summary>
    public int Throw(Prop p, Vector3 at, Node by = null)
    {
        if (p == null || p.Spent) return 0;
        p.Spent = true;
        if (p.Look != null && IsInstanceValid(p.Look)) SetState?.Invoke(p.Look, "thrown");
        Note("prop_" + p.Kind);
        int n = ElementWorld.ApplyElementAt(at, p.Element, p.Strength, 3f, by);
        if (p.Extra is { } x) n += ElementWorld.ApplyElementAt(at, x, p.Strength, 3f, by);
        return n;
    }

    // ------------------------------------------------------------------ the world's side
    void Note(string what) { Notes.Add(what); Noted?.Invoke(what); }

    /// <summary>A power cast anywhere: the arena's own pieces answer it (braziers, lamps, ink, mains, held props).</summary>
    void OnCast(Vector3 at, Polarity pol, Node src)
    {
        if (!IsInsideTree() || at.DistanceTo(Centre) > Radius + 6f) return;
        bool shadow = pol == Polarity.Luminous && ElementWorld.ShadowSide(src);
        if (pol == Polarity.Aqua) foreach (var b in Braziers.Where(b => b.Lit && b.At.DistanceTo(at) <= FlameReach).ToList()) PutOut(b.Id);
        foreach (var l in Lamps.Where(l => l.At.DistanceTo(at) <= FlameReach))
        {
            if (!l.Lit && !shadow && pol is Polarity.Thermal or Polarity.Luminous) { l.Lit = true; Note("lamp_lit"); }
            else if (l.Lit && shadow) { l.Lit = false; Note("lamp_out"); }
            else if (l.Lit && pol == Polarity.Electrostatic) Note("tether_shock");
        }
        if (BossId == "hunt_reader" && pol == Polarity.Aqua)
            foreach (var s in Shelves.Where(s => !s.Broken && !_inked.Contains(s) && s.DistanceTo(at) <= FlameReach).ToList())
            {
                _inked.Add(s);
                var c = ToLocal(s.Center);
                Floor(c.X + (c.X < 0 ? InkRun * 0.5f + 0.4f : -InkRun * 0.5f - 0.4f), c.Z, InkRun, InkRun, Surface.Sludge, false);
                Note("ink_run");
            }
        if (BossId == "hunt_chandler" && pol == Polarity.Electrostatic && !Surging && Mains.Any(m => !m.Broken && m.DistanceTo(at) <= FlameReach)) Surge();
        foreach (var p in Props.Where(p => !p.Spent && p.Kind != "perch" && p.At.DistanceTo(at) <= PropReach).ToList()) TouchProp(p, pol, src);
    }

    /// <summary>A power on a held prop: charge, feed, spend or loose it.</summary>
    void TouchProp(Prop p, Polarity pol, Node src)
    {
        switch (pol)
        {
            case Polarity.Electrostatic when p.Kind == "wave" && p.Extra == null: p.Extra = Polarity.Electrostatic; p.Kind = "charged_wave"; Note("prop_charged"); break;
            case Polarity.Thermal when p.Kind == "flame" && p.Strength < 3f: p.Strength = 3f; p.Kind = "great_flame"; Note("prop_fed"); break;
            case Polarity.Aqua when p.Kind is "flame" or "great_flame":
            case Polarity.Thermal when p.Kind is "wave" or "charged_wave":
                p.Spent = true; Note("prop_wasted"); break;
            case Polarity.Resonant when BossAt != null:
                Throw(p, BossAt(), src); Note("prop_released"); break;
        }
    }

    void OnReacted(ElementEvent e)
    {
        if (!IsInsideTree() || e.At.DistanceTo(Centre) > Radius + 4f) return;
        bool heat = e.Kind is ElementEventKind.Ignite or ElementEventKind.StructureIgnite or ElementEventKind.Steam or ElementEventKind.Thaw
                    || e.Kind == ElementEventKind.Fizzle && e.With is Stimulus.Heat or Stimulus.Light
                    || e.Kind == ElementEventKind.GlyphGlow;
        if (heat)
        {
            _lights.Add((e.At, _clock + LightSeconds));
            if (Dark)
            {
                var local = ToLocal(e.At);
                for (int i = 0; i < Stretches.Count; i++)
                    if (Stretches[i].Grow(1f).HasPoint(new Vector2(local.X, local.Z)) && _litStretch.Add(i)) Note("stretch_lit");
            }
        }
        if (BossId == "hunt_mender" && !RegrowLost && e.Kind == ElementEventKind.Cleanse) { RegrowLost = true; Note("regrow_lost"); }
        if (BossId == "hunt_almoner" && e.Kind is ElementEventKind.Ignite or ElementEventKind.StructureIgnite && !Notes.Contains("hall_fire")) Note("hall_fire");
        if (BossId == "hunt_shepherd" && e.Kind == ElementEventKind.StructureIgnite && e.Subject is Breakable b && Bales.Contains(b)) Note("flock_scatter");
    }

    public override void _PhysicsProcess(double delta) => Tick((float)delta);

    public void Tick(float d)
    {
        _clock += d;
        _lights.RemoveAll(l => l.until < _clock);
        if (Dark && (_darkLeft -= d) <= 0f) { Dark = false; _litStretch.Clear(); Note("light_back"); }
        if (_surgeLeft > 0f) _surgeLeft -= d;
        if (BossId == "hunt_chandler" && Dark && (_surgeClock += d) >= SurgeEvery) Surge();
        if (_pillarFall > 0f && (_pillarFall -= d) <= 0f)
        {
            foreach (var p in Pillars.Where(p => !p.Broken)) p.Break();
            Note("pillars_fell");
        }
        // a tipped cauldron: any heavy hit or blast that dents it tips it, and the hot soup spreads and steams
        foreach (var c in Cauldrons.Where(c => !c.Broken && c.Hp < c.MaxHp).ToList())
        {
            var at = ToLocal(c.Center);
            var spill = W(at.X, at.Z - 2f, 0.05f);
            c.Break();
            Floor(at.X, at.Z - 2f, 4f, 4f, Surface.Water, false);
            ElementWorld.ApplyStimulusAt(spill, Stimulus.Heat, 1f, 2f, this);
            Note("cauldron_tipped");
        }
    }
}
