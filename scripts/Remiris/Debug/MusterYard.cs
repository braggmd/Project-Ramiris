using System.Collections.Generic;
using Godot;
using Remiris.AI;
using Remiris.Shared;
using Remiris.Tuning;
using Remiris.World;

namespace Remiris.Debugging;

/// <summary>
/// v6.2.1 Muster Yard (Oriid greenlit Nov 4 ~10:54 PM): Framer v2.1 geometry on DebugRoom.cs anchors
/// (+x east, +z north → Position(x,0,z); Hub (0,8) north of origin, Duel (0,-8) south). Researcher systems
/// (kit/save/HUD stubs, metronome Warden, material posts, temp box, parkour colour coding). Density Lab is
/// outline-only this pass. Called from DebugRoom.Build after the phase-1 core.
/// </summary>
public static class MusterYard
{
    // ---- Framer v2.1 district rects (x0,z0,x1,z1), metres
    public static readonly Vector4 Core = new(-20, -20, 20, 20);
    public static readonly Vector4 Parkour = new(-50, 20, -10, 44);      // NW 40x24
    public static readonly Vector4 Stealth = new(-82, 6, -22, 20);       // W 60x14
    public static readonly Vector4 Density = new(-82, -62, -22, -2);     // SW 60x60 — NOT IN YET
    public static readonly Vector4 Fight = new(20, -18, 56, 18);         // E 36x36
    public static readonly Vector4 Powers = new(-16, -54, 20, -26);      // S 36x28
    public static readonly Vector4 Annex = new(20, -54, 42, -26);        // SE Elements Annex 22x28

    public static readonly Vector3 MetronomeWardenPos = new(3.2f, 0f, -9f);   // Framer / Oriid canon
    public const float WallRunStripHeight = Constants.MusterWallRunStripHeight;   // PROTOTYPE adult wall-run strip (kid has no run-up)
    public const float WallRunStripLength = Constants.MusterWallRunStripLength;

    static StandardMaterial3D Mat(Color c, float rough = 0.9f) => new() { AlbedoColor = c, Roughness = rough };
    static readonly Color Floor = new(0.22f, 0.23f, 0.29f);
    static readonly Color FloorTintMove = new(0.22f, 0.32f, 0.30f);
    static readonly Color FloorTintCombat = new(0.32f, 0.22f, 0.22f);
    static readonly Color FloorTintPow = new(0.26f, 0.24f, 0.34f);
    static readonly Color Wall = new(0.66f, 0.67f, 0.73f);
    static readonly Color Gold = new(0.86f, 0.72f, 0.47f);
    static readonly Color Green = new(0.38f, 0.77f, 0.47f);
    static readonly Color Orange = new(0.91f, 0.59f, 0.24f);
    static readonly Color Red = new(0.84f, 0.28f, 0.24f);

    public static void Build(Node3D room, Node3D level)
    {
        var my = new Node3D { Name = "MusterYard" }; room.AddChild(my);
        DistrictFloor(my, "ParkourFloor", Parkour, FloorTintMove);
        DistrictFloor(my, "StealthFloor", Stealth, FloorTintMove);
        DistrictFloor(my, "FightFloor", Fight, FloorTintCombat);
        DistrictFloor(my, "PowersFloor", Powers, FloorTintPow);
        DistrictFloor(my, "AnnexFloor", Annex, FloorTintPow);
        // Density Lab: dashed outline only (later phase)
        OutlinePad(my, "DensityLabOutline", Density, new Color(0.55f, 0.56f, 0.61f, 0.35f));
        Label(my, "DENSITY LAB  60x60 m\nNOT IN YET (later phase)", Mid(Density) + new Vector3(0, 2.4f, 0), 48);

        WallsAround(my, Parkour, "ParkWall");
        WallsAround(my, Stealth, "StealthWall");
        WallsAround(my, Fight, "FightWall");
        WallsAround(my, Powers, "PowWall");
        WallsAround(my, Annex, "AnnexWall");
        // corridors / doors (4 m openings into the core)
        Door(my, -16f, 19.5f, -12f, 20.5f);          // hub -> parkour
        Door(my, -27f, 19.6f, -23f, 20.4f);          // parkour -> stealth
        Door(my, 19.6f, -12.5f, 20.4f, -6.5f);       // duel bay -> fight
        Door(my, 19.6f, -42f, 20.4f, -38f);          // powers <-> annex
        Door(my, -14f, -26f, -10f, -20f);            // hub south -> powers

        BuildHubStations(my);
        BuildParkour(my);
        BuildStealth(my);
        BuildCombat(my, room);
        BuildPowers(my);
        BuildAnnex(my);
        BuildTuningStations(my);

        // district plaques
        Label(my, "MOVEMENT & STEALTH", new Vector3(-30f, 3.2f, 48f), 56, new Color(0.41f, 0.77f, 0.70f));
        Label(my, "COMBAT DISTRICT", new Vector3(38f, 3.2f, 22f), 56, new Color(0.87f, 0.41f, 0.36f));
        Label(my, "POWERS & ELEMENTS", new Vector3(2f, 3.2f, -58f), 56, new Color(0.63f, 0.55f, 0.94f));
        Label(my, "SYSTEMS HUB", new Vector3(0f, 3.2f, 22f), 48, Gold);
        Label(my, "MUSTER YARD v2.1", new Vector3(0f, 4.5f, 0f), 40, Gold);
    }


    // ---------- v6.2.4 world tuning stations (Researcher sample; grey placeholders until Framer dresses) ----------
    static void BuildTuningStations(Node3D my)
    {
        if (!LiveTuning.StationsVisibleInTestGrounds) return;
        var root = new Node3D { Name = "TuningStations" }; my.AddChild(root);

        // Fighting Range: parry dial beside Metronome Warden
        root.AddChild(TuningStation.Make("ParryDial", "combat.parry_window", "Fighting", TuningStationKind.Dial,
            MetronomeWardenPos + new Vector3(2.2f, 0f, 1.5f), -30f));

        // Parkour: floor lever at base of wall-run strip (-14, 0, 32)
        root.AddChild(TuningStation.Make("WallStickLever", "wallrun.stick_time", "Parkour", TuningStationKind.Lever,
            new Vector3(-12.5f, 0f, 30.5f), 90f));

        // Powers: vertical heavy-threshold slider (SE powers yard)
        root.AddChild(TuningStation.Make("HeavySyncSlider", "sync.heavy_threshold", "Powers", TuningStationKind.Slider,
            new Vector3(2f, 0f, -40f), 180f));

        // Mud slow: sliding weight at Annex mud patch (26, 0, -45) — NOT Density Lab
        root.AddChild(TuningStation.Make("MudWeight", "env.mud_slow", "Annex", TuningStationKind.Weight,
            new Vector3(28.5f, 0f, -45f), -90f));

        Label(root, "WORLD TUNING STATIONS  (team sample)", new Vector3(0f, 5.5f, 8f), 28, Gold);
    }

    static Vector3 Mid(Vector4 r) => new((r.X + r.Z) * 0.5f, 0f, (r.Y + r.W) * 0.5f);
    static Vector3 SizeOf(Vector4 r) => new(Mathf.Abs(r.Z - r.X), 0f, Mathf.Abs(r.W - r.Y));

    static void DistrictFloor(Node parent, string name, Vector4 r, Color tint)
    {
        var s = SizeOf(r);
        parent.AddChild(new CsgBox3D
        {
            Name = name,
            Size = new Vector3(s.X, 0.2f, s.Z),
            Position = Mid(r) + new Vector3(0, -0.1f, 0),
            UseCollision = true,
            Material = Mat(tint),
        });
    }

    static void OutlinePad(Node parent, string name, Vector4 r, Color c)
    {
        var s = SizeOf(r);
        parent.AddChild(new MeshInstance3D
        {
            Name = name,
            Mesh = new BoxMesh { Size = new Vector3(s.X, 0.04f, s.Z) },
            Position = Mid(r) + new Vector3(0, 0.02f, 0),
            MaterialOverride = Mat(c),
        });
    }

    static void WallsAround(Node parent, Vector4 r, string prefix, float h = 3f)
    {
        float x0 = Mathf.Min(r.X, r.Z), x1 = Mathf.Max(r.X, r.Z);
        float z0 = Mathf.Min(r.Y, r.W), z1 = Mathf.Max(r.Y, r.W);
        float cx = (x0 + x1) * 0.5f, cz = (z0 + z1) * 0.5f, sx = x1 - x0, sz = z1 - z0;
        void AddWall(string n, Vector3 size, Vector3 pos) =>
            parent.AddChild(new CsgBox3D { Name = n, Size = size, Position = pos, UseCollision = true, Material = Mat(Wall) });
        AddWall(prefix + "N", new Vector3(sx, h, 0.4f), new Vector3(cx, h * 0.5f, z1));
        AddWall(prefix + "S", new Vector3(sx, h, 0.4f), new Vector3(cx, h * 0.5f, z0));
        AddWall(prefix + "E", new Vector3(0.4f, h, sz), new Vector3(x1, h * 0.5f, cz));
        AddWall(prefix + "W", new Vector3(0.4f, h, sz), new Vector3(x0, h * 0.5f, cz));
    }

    /// <summary>Cut a door by placing a short floor slab that marks the opening (walls stay; CSG subtract is overkill for gym feel).</summary>
    static void Door(Node parent, float x0, float z0, float x1, float z1)
    {
        float cx = (x0 + x1) * 0.5f, cz = (z0 + z1) * 0.5f;
        parent.AddChild(new MeshInstance3D
        {
            Name = "DoorMark",
            Mesh = new BoxMesh { Size = new Vector3(Mathf.Abs(x1 - x0) + 0.2f, 0.05f, Mathf.Abs(z1 - z0) + 0.2f) },
            Position = new Vector3(cx, 0.03f, cz),
            MaterialOverride = Mat(Gold),
        });
    }

    static void Block(Node parent, string name, Vector3 center, Vector3 size, Color c, string label = null, int font = 28)
    {
        parent.AddChild(new CsgBox3D { Name = name, Size = size, Position = center + new Vector3(0, size.Y * 0.5f, 0), UseCollision = true, Material = Mat(c) });
        if (label != null) Label(parent, label, center + new Vector3(0, size.Y + 0.5f, 0), font);
    }

    static void Label(Node parent, string text, Vector3 at, int size, Color? col = null) =>
        parent.AddChild(new Label3D
        {
            Text = text,
            FontSize = size,
            OutlineSize = 10,
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            Position = at,
            Modulate = col ?? new Color(1f, 0.95f, 0.8f),
        });

    // ---------- Systems Hub stations (Researcher) ----------
    static void BuildHubStations(Node3D my)
    {
        var hub = new Node3D { Name = "HubStations" }; my.AddChild(hub);
        // kit rack, save desk, master terminal, HUD pedestal (PLACEHOLDER props around the hub pad)
        Block(hub, "KitRack", new Vector3(-6.5f, 0f, 12.5f), new Vector3(2.4f, 1.6f, 0.6f), Gold, "KIT RACK\n(placeholder)", 24);
        Block(hub, "SaveDesk", new Vector3(-4f, 0f, 14.5f), new Vector3(1.8f, 1.0f, 0.8f), Gold, "SAVE DESK\n(placeholder)", 24);
        Block(hub, "MasterTerminal", new Vector3(5.5f, 0f, 13.5f), new Vector3(1.4f, 1.8f, 0.8f), Gold, "MASTER\nTERMINAL", 24);
        Block(hub, "HudPedestal", new Vector3(7.5f, 0f, 6.5f), new Vector3(1.0f, 1.2f, 1.0f), new Color(0.55f, 0.56f, 0.61f), "HUD PEDESTAL\n(later)", 22);
        // toggle pillars: god / reset / wake (Researcher)
        Block(hub, "ToggleGod", new Vector3(-8f, 0f, 5f), new Vector3(0.5f, 2.0f, 0.5f), Green, "GOD", 22);
        Block(hub, "ToggleReset", new Vector3(-8f, 0f, 3.5f), new Vector3(0.5f, 2.0f, 0.5f), Orange, "RESET", 22);
        Block(hub, "ToggleWake", new Vector3(-8f, 0f, 2f), new Vector3(0.5f, 2.0f, 0.5f), Red, "WAKE", 22);
        // v6.2.4 hub tuning pillar: stamina.regen dial + open full panel (filtered to LastWing)
        var tune = new TuningPillar { Name = "TuningPillar" };
        hub.AddChild(tune);
        tune.Position = new Vector3(-5.5f, 0f, 6.5f);
        Label(hub, "TUNING  ·  stamina dial + full panel", new Vector3(-5.5f, 2.7f, 6.5f), 20, Gold);
        Label(hub, "loadout presets (placeholder · Dbg.Give)", new Vector3(14.9f, 1.2f, 16.7f), 22, new Color(0.55f, 0.56f, 0.61f));
    }

    // ---------- Parkour Gym (Framer NW + Researcher colour coding + adult wall-run strip) ----------
    static void BuildParkour(Node3D my)
    {
        var g = new Node3D { Name = "ParkourGym" }; my.AddChild(g);
        Label(g, "PARKOUR GYM  40x24 m", new Vector3(-30f, 3.0f, 42f), 48, new Color(0.41f, 0.77f, 0.70f));

        // ledge ladder: 1.0 (kid), 1.2 (kid limit), 1.5, 2.5 (catch), 3.0 (over) — colour coded
        float[] heights = { 1.0f, 1.2f, 1.5f, 2.5f, 3.0f };
        Color[] cols = { Green, Green, Orange, Orange, Red };
        for (int i = 0; i < heights.Length; i++)
        {
            float x = -48f + i * 3f;
            Block(g, $"Ledge{heights[i]:0.0}", new Vector3(x, 0f, 40f), new Vector3(2f, heights[i], 2f), cols[i], $"{heights[i]:0.0} m", 32);
        }
        Label(g, "ledge ladder  (green ≤1.2 kid · orange adult · red over)", new Vector3(-42f, 0.8f, 37.5f), 22);

        // 1.0 m vault wall
        Block(g, "VaultWall1m", new Vector3(-30f, 0f, 41f), new Vector3(6f, 1.0f, 0.5f), Wall, "vault 1.0 m", 24);

        // kick walls 3 m apart
        Block(g, "KickWallA", new Vector3(-20f, 0f, 36f), new Vector3(0.5f, 3.0f, 0.5f), Orange, "kick", 20);
        Block(g, "KickWallB", new Vector3(-17f, 0f, 36f), new Vector3(0.5f, 3.0f, 0.5f), Orange, "3 m", 20);

        // adult climb yard (mantle 1.5 → 3 m)
        float[] climb = { 1.5f, 2.0f, 2.5f, 3.0f };
        for (int i = 0; i < climb.Length; i++)
        {
            var c = climb[i] <= 2.5f ? Orange : Red;
            Block(g, $"AdultClimb{climb[i]:0.0}", new Vector3(-48f + i * 3.1f, 0f, 28f), new Vector3(2.2f, climb[i], 2f), c, $"{climb[i]:0.0}", 24);
        }
        Label(g, "adult climb yard (mantle 1.5→3 m)", new Vector3(-43f, 0.6f, 25.5f), 22);

        // crate field
        foreach (var p in new[] { new Vector3(-36f, 0f, 26f), new Vector3(-34.5f, 0f, 27.5f), new Vector3(-37.5f, 0f, 28.5f), new Vector3(-35f, 0f, 30f), new Vector3(-33f, 0f, 25.5f) })
            Block(g, "Crate", p, new Vector3(1.2f, 1.2f, 1.2f), new Color(0.59f, 0.45f, 0.27f));
        Label(g, "crate field", new Vector3(-35f, 1.8f, 31.5f), 22);

        // gaps module (after alpha) — dashed pad
        OutlinePad(g, "GapsModule", new Vector4(-18f, 34f, -12f, 42f), new Color(0.55f, 0.56f, 0.61f, 0.25f));
        Label(g, "gaps module\n(after alpha)", new Vector3(-15f, 1.5f, 38f), 22, new Color(0.55f, 0.56f, 0.61f));

        // adult wall-run strip (Oriid confirmed this pass; kid has no run-up / ParkourLocked)
        // A long wall along +z so a sprinting adult can wall-run beside it (side-on), facing north.
        Block(g, "WallRunStrip", new Vector3(-14f, 0f, 32f), new Vector3(0.6f, WallRunStripHeight, WallRunStripLength),
            new Color(0.41f, 0.77f, 0.70f), $"wall-run strip\n{WallRunStripHeight:0.0} m x {WallRunStripLength:0} m\n(adult only)", 22);
        g.GetNodeOrNull<Node>("WallRunStrip")?.AddToGroup(Remiris.Movement.WallRunSurface.City);
        g.GetNodeOrNull<Node>("WallRunStrip")?.AddToGroup(Remiris.Movement.WallRunSurface.Mark);
        Label(g, "ADULT WALL-RUN  (kid: no run-up)", new Vector3(-14f, WallRunStripHeight + 1.2f, 32f), 28, new Color(0.41f, 0.77f, 0.70f));

        // timed-loop gate marker at hub door
        Block(g, "TimedLoopGate", new Vector3(-14f, 0f, 20f), new Vector3(4f, 0.15f, 0.6f), Gold, "timed-loop gate", 20);
    }

    // ---------- Stealth & Light Lane ----------
    static void BuildStealth(Node3D my)
    {
        var s = new Node3D { Name = "StealthLane" }; my.AddChild(s);
        Label(s, "STEALTH & LIGHT LANE  60x14 m", new Vector3(-52f, 2.8f, 18f), 44, new Color(0.41f, 0.77f, 0.70f));
        // 2 m markers from the hub (east) end westward
        for (int k = 0; k <= 60; k += 2)
        {
            float x = -22f - k;
            float L = k % 10 == 0 ? 1.2f : 0.6f;
            s.AddChild(new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = new Vector3(0.08f, 0.02f, L) },
                Position = new Vector3(x, 0.03f, 13f),
                MaterialOverride = Mat(Colors.White),
            });
            if (k % 10 == 0) Label(s, $"{k}", new Vector3(x, 0.5f, 14.2f), 20);
        }
        // gas lamp every 8 m (simple lit pillars; BreakableLamp needs plaza head meshes)
        for (int k = 4; k < 60; k += 8)
        {
            float x = -22f - k;
            Block(s, $"GasLamp{k}", new Vector3(x, 0f, 16.5f), new Vector3(0.3f, 2.4f, 0.3f), new Color(1f, 0.72f, 0.4f), null);
            var light = new OmniLight3D { LightColor = new Color(1f, 0.72f, 0.4f), LightEnergy = 1.2f, OmniRange = 5f, Position = new Vector3(x, 2.2f, 16.5f) };
            s.AddChild(light);
        }
        // hide props
        Block(s, "Stall", new Vector3(-40f, 0f, 10f), new Vector3(3f, 1.8f, 2f), new Color(0.59f, 0.45f, 0.27f), "stall", 20);
        Block(s, "Handcart", new Vector3(-55f, 0f, 10.5f), new Vector3(2f, 1.0f, 1.2f), new Color(0.55f, 0.43f, 0.31f), "handcart", 18);
        Label(s, "Thrall sight 13 m  ·  START →", new Vector3(-28f, 1.0f, 8.5f), 22, new Color(1f, 0.6f, 0.6f));
    }

    // ---------- Combat / Fighting Range ----------
    static void BuildCombat(Node3D my, Node3D room)
    {
        var c = new Node3D { Name = "FightingRange" }; my.AddChild(c);
        Label(c, "FIGHTING RANGE  36x36 m", new Vector3(38f, 3.0f, 16f), 48, new Color(0.87f, 0.41f, 0.36f));

        // Group Pit 20x20
        OutlinePad(c, "GroupPit", new Vector4(22f, -4f, 42f, 16f), new Color(0.84f, 0.28f, 0.24f, 0.18f));
        Label(c, "GROUP PIT 20x20 m\nThrall stun/grab · Hunter bite", new Vector3(32f, 2.2f, 6f), 32, new Color(0.94f, 0.59f, 0.55f));
        // Hulk Lane
        OutlinePad(c, "HulkLane", new Vector4(22f, -16f, 46f, -8f), new Color(0.84f, 0.28f, 0.24f, 0.18f));
        Label(c, "HULK LANE 8x24 m", new Vector3(34f, 1.8f, -12f), 28, new Color(0.94f, 0.59f, 0.55f));
        foreach (float cx in new[] { 28f, 36f, 42f })
        {
            c.AddChild(new MeshInstance3D
            {
                Mesh = new TorusMesh { InnerRadius = 2.4f, OuterRadius = 2.5f },
                Position = new Vector3(cx, 0.04f, -12f),
                MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(1f, 0.78f, 0.47f), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded },
            });
        }
        Label(c, "2.5 m strike rings", new Vector3(36f, 0.6f, -15f), 20);

        // weapon rack + strips
        Block(c, "WeaponRack", new Vector3(50.5f, 0f, 11f), new Vector3(9f, 1.2f, 0.5f), Gold, "weapon rack 1H/2H/dual", 22);
        Block(c, "ParryBar", new Vector3(50.5f, 0f, 4.5f), new Vector3(9f, 0.15f, 0.4f), new Color(1f, 0.89f, 0.59f), "parry timing bar", 20);
        Block(c, "DodgeStrip", new Vector3(50.5f, 0f, -1f), new Vector3(9f, 0.1f, 1.5f), new Color(0.47f, 0.78f, 1f), "dodge i-frame strip", 20);

        // Metronome Warden pad at Framer (3.2, -9). Live Warden only when the room is played (has a Player);
        // disposable test instantiations keep the pad so freeing the room does not dispose an AI mid-tick.
        c.AddChild(new Marker3D { Name = "MetronomeWardenPad", Position = MetronomeWardenPos + new Vector3(0, 0.05f, 0) });
        Label(c, "METRONOME WARDEN\n(3.2, -9) · frozen placeholder", MetronomeWardenPos + new Vector3(0, 2.8f, 0), 24, new Color(0.78f, 0.49f, 1f));
        if (room.GetNodeOrNull("Player") != null)
        {
            var warden = EnemyAI.Spawn(room, "thrall_warden", MetronomeWardenPos + Vector3.Up * 0.05f, Mathf.Pi);   // face +z (north) toward hub
            if (warden != null) { warden.Name = "MetronomeWarden"; warden.Freeze_(true); }
        }
    }

    // ---------- Powers Yard ----------
    static void BuildPowers(Node3D my)
    {
        var p = new Node3D { Name = "PowersYard" }; my.AddChild(p);
        Label(p, "POWERS YARD  36x28 m", new Vector3(2f, 2.8f, -28f), 48, new Color(0.63f, 0.55f, 0.94f));
        // material target posts
        var mats = new (string name, Color c)[]
        {
            ("organic", new Color(0.43f, 0.67f, 0.35f)), ("metal", new Color(0.71f, 0.73f, 0.76f)),
            ("wet", new Color(0.31f, 0.55f, 0.86f)), ("oil", new Color(0.27f, 0.24f, 0.20f)),
            ("frozen", new Color(0.59f, 0.77f, 1f)), ("sludge", new Color(0.47f, 0.59f, 0.24f)),
        };
        for (int i = 0; i < mats.Length; i++)
        {
            float x = -12f + i * 4.5f;
            Block(p, $"Post_{mats[i].name}", new Vector3(x, 0f, -36f), new Vector3(0.5f, 1.8f, 0.5f), mats[i].c, mats[i].name, 20);
        }
        Label(p, "material target posts · firing line 7.5 m", new Vector3(2f, 0.5f, -39f), 22, Gold);
        // field-sync clearance pads
        foreach (var (name, cx, cz, r, col) in new[] {
            ("SteamVeil", -8f, -48f, 4.5f, new Color(0.86f, 0.90f, 0.94f)),
            ("Maelstrom", 2f, -48f, 4.5f, new Color(0.14f, 0.36f, 0.86f)),
            ("BlackIce", 12f, -48.5f, 3.8f, new Color(0.59f, 0.77f, 1f)),
        })
        {
            p.AddChild(new MeshInstance3D
            {
                Name = name,
                Mesh = new CylinderMesh { TopRadius = r, BottomRadius = r, Height = 0.04f },
                Position = new Vector3(cx, 0.03f, cz),
                MaterialOverride = Mat(new Color(col.R, col.G, col.B, 0.35f)),
            });
            Label(p, name, new Vector3(cx, 0.8f, cz), 22);
        }
    }

    // ---------- Elements Annex (temp box moved here) ----------
    static void BuildAnnex(Node3D my)
    {
        var a = new Node3D { Name = "ElementsAnnex" }; my.AddChild(a);
        Label(a, "ELEMENTS ANNEX  22x28 m", new Vector3(31f, 2.8f, -28f), 40, new Color(0.63f, 0.55f, 0.94f));
        // Temperature box: cold 5.6x7.6, 3 m buffer, hot 5.6x7.6 (Researcher / Framer)
        float tx = 24.5f, tz = -35.2f;
        var cold = new TemperatureZone { Name = "ColdZone", Hot = false, Size = new Vector3(5.6f, 3f, 7.6f), Position = new Vector3(tx + 2.8f, 0f, tz) };
        var hot = new TemperatureZone { Name = "HotZone", Hot = true, Size = new Vector3(5.6f, 3f, 7.6f), Position = new Vector3(tx + 2.8f + 5.6f + 3f, 0f, tz) };
        a.AddChild(cold); a.AddChild(hot);
        Label(a, "TEMPERATURE BOX", new Vector3(tx + 7.1f, 3.6f, tz - 5f), 28, new Color(0.63f, 0.55f, 0.94f));
        // mud + wet surface patches (Aqua syncs)
        var mud = new DirtPatch { Name = "AnnexMud", Size = 4f, Position = new Vector3(26f, 0f, -45f) }; a.AddChild(mud);
        Label(a, "mud", new Vector3(26f, 0.8f, -45f), 22);
        a.AddChild(new MeshInstance3D
        {
            Name = "WetPad",
            Mesh = new BoxMesh { Size = new Vector3(4f, 0.04f, 4f) },
            Position = new Vector3(34f, 0.02f, -45f),
            MaterialOverride = Mat(new Color(0.24f, 0.43f, 0.75f, 0.7f)),
        });
        Label(a, "wet", new Vector3(34f, 0.8f, -45f), 22);
        Label(a, "Aqua syncs · mud dries by temp · Pyre dries instantly", new Vector3(30f, 0.5f, -48.5f), 20);
        OutlinePad(a, "RainStrip", new Vector4(22f, -53f, 40f, -50f), new Color(0.55f, 0.56f, 0.61f, 0.25f));
        Label(a, "rain strip (debug flag · placeholder)", new Vector3(31f, 0.6f, -51.5f), 18, new Color(0.55f, 0.56f, 0.61f));
    }
}
