using System.Collections.Generic;
using Godot;

namespace Remiris.Story;

/// <summary>
/// Code-built blockout arenas for the campaign (Oriid 12/02: "real places instead of one plaza"). Placeholder geometry in the
/// greybox spirit of the plaza, built far from it in the same scene so the HUD, save and director stay put. Layout follows the
/// Moddz layout rules loosely (offload §8.11): a readable entrance, cover, a high route, and an exit back the way you came.
/// Places are named after canon cells; the shapes are [DRAFT - Claude].
/// </summary>
public partial class Arena : Node3D
{
    public string Kind = "";
    public Vector3 Spawn;           // player feet on arrival
    public Vector3 Center;
    /// <summary>Trial courses: every platform top in order, for the reach check (TrialReach).</summary>
    public readonly System.Collections.Generic.List<TrialReach.Step> Steps = new();
    public Vector3 Goal;            // gate to defend / boss spot / core
    public Vector3 EnemyGate;       // where waves come from
    public readonly List<Vector3> Points = new();   // extra spots (cover, perches, adds)

    public static readonly Dictionary<string, Vector3> Origins = new()
    {
        ["crane_yard"] = new(600f, 0f, 0f),
        ["citadel_gate"] = new(600f, 0f, 220f),
        ["cistern"] = new(600f, 0f, 440f),
        ["core"] = new(600f, 0f, 660f),
        ["tomb_stair"] = new(600f, 0f, 880f),
        ["trials"] = new(900f, 0f, 0f),
    };

    public static string Title(string kind) => kind switch
    {
        "crane_yard" => "Veinworks crane yard",
        "citadel_gate" => "Citadel Spine gate",
        "cistern" => "Dustveil cistern",
        "core" => "The Ramiri core",
        "tomb_stair" => "The temple stair",
        _ => kind,
    };

    /// <summary>Find the arena under <paramref name="root"/> or build it.</summary>
    public static Arena Get(Node root, string kind)
    {
        var name = "Arena_" + kind;
        if (root.GetNodeOrNull<Arena>(name) is { } a) return a;
        a = new Arena { Name = name, Kind = kind };
        root.AddChild(a);
        a.GlobalPosition = (Origins.TryGetValue(kind, out var o) ? o : new Vector3(600f, 0f, 880f)) + Remiris.Levels.WorldHome.Lift;   // 12/16: above the map while the world stands
        a.Build();
        return a;
    }

    StandardMaterial3D M(string hex, float rough = 0.9f, float emit = 0f) => new()
    {
        AlbedoColor = new Color(hex),
        Roughness = rough,
        EmissionEnabled = emit > 0f,
        Emission = new Color(hex),
        EmissionEnergyMultiplier = emit,
    };

    CsgBox3D Box(Vector3 center, Vector3 size, Material m, string name = "Block")
    {
        var b = new CsgBox3D { Name = name, Size = size, Material = m, UseCollision = true, Position = center };
        AddChild(b);
        return b;
    }

    CsgCylinder3D Cyl(Vector3 center, float r, float h, Material m, int sides = 12)
    {
        var c = new CsgCylinder3D { Radius = r, Height = h, Sides = sides, Material = m, UseCollision = true, Position = center };
        AddChild(c);
        return c;
    }

    void Lamp(Vector3 at, string hex, float energy = 2.5f, float range = 14f)
    {
        AddChild(new OmniLight3D { Position = at, LightColor = new Color(hex), LightEnergy = energy, OmniRange = range, ShadowEnabled = false });
        AddChild(new MeshInstance3D { Position = at, Mesh = new SphereMesh { Radius = 0.18f, Height = 0.36f }, MaterialOverride = M(hex, 0.5f, 3f) });
    }

    void Walls(float w, float d, float h, Material m)
    {
        Box(new Vector3(0, h / 2, -d / 2), new Vector3(w, h, 1f), m, "WallN");
        Box(new Vector3(0, h / 2, d / 2), new Vector3(w, h, 1f), m, "WallS");
        Box(new Vector3(-w / 2, h / 2, 0), new Vector3(1f, h, d), m, "WallW");
        Box(new Vector3(w / 2, h / 2, 0), new Vector3(1f, h, d), m, "WallE");
    }

    void Build()
    {
        switch (Kind)
        {
            case "crane_yard": BuildCraneYard(); break;
            case "citadel_gate": BuildGate(); break;
            case "cistern": BuildCistern(); break;
            case "core": BuildCore(); break;
            case "tomb_stair": BuildTombStair(); break;
        }
        AddChild(new Label3D
        {
            Text = Title(Kind),
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            FontSize = 64,
            PixelSize = 0.01f,
            OutlineSize = 12,
            Position = Spawn + new Vector3(0, 6f, -6f),
            Visible = Remiris.Core.DevFlag.On,   // v10 polish (12/09): floating place names are a dev aid only
            Modulate = new Color(1f, 0.9f, 0.7f, 0.85f),
        });
    }

    /// <summary>Veinworks crane yard: stacked crates in lanes, two crane legs with a catwalk between them, a water edge.</summary>
    void BuildCraneYard()
    {
        var stone = M("#4A4640"); var wood = M("#6B4A2E"); var iron = M("#3A3C42", 0.5f); var water = M("#1E3A50", 0.2f);
        Box(new Vector3(0, -0.5f, 0), new Vector3(60, 1, 50), stone, "Floor");
        Box(new Vector3(0, -1.2f, -32f), new Vector3(60, 0.4f, 14), water, "Water");
        Walls(60, 50, 6f, M("#38342E"));
        var rng = new RandomNumberGenerator { Seed = 4242 };
        for (int i = 0; i < 14; i++)
        {
            var at = new Vector3(rng.RandfRange(-24, 24), 0, rng.RandfRange(-18, 16));
            if (Mathf.Abs(at.X) < 4 && at.Z > 8) continue;   // keep the entrance lane open
            int stack = 1 + (int)rng.Randi() % 3;
            for (int k = 0; k < stack; k++) Box(at + new Vector3(0, 0.75f + k * 1.5f, 0), new Vector3(2.4f, 1.5f, 1.6f), wood, "Crate");
            if (stack >= 2) Points.Add(at + new Vector3(0, stack * 1.5f, 0));
        }
        foreach (var x in new[] { -14f, 14f })
        {
            Box(new Vector3(x, 6f, -12f), new Vector3(1.2f, 12f, 1.2f), iron, "CraneLeg");
            Box(new Vector3(x, 6f, -4f), new Vector3(1.2f, 12f, 1.2f), iron, "CraneLeg");
        }
        Box(new Vector3(0, 7f, -8f), new Vector3(30f, 0.3f, 2f), iron, "Catwalk");
        Box(new Vector3(-17f, 3.5f, -8f), new Vector3(2f, 0.3f, 10f), iron, "Ramp").RotationDegrees = new Vector3(-35f, 0, 0);
        for (int i = 0; i < 6; i++) Lamp(new Vector3(-25 + i * 10, 4.5f, i % 2 == 0 ? -20 : 20), "#F2C26B");
        Spawn = new Vector3(0, 0.05f, 21f);
        Center = new Vector3(0, 0, 0);
        Goal = new Vector3(0, 0.05f, -14f);
        EnemyGate = new Vector3(0, 0.05f, -20f);
    }

    /// <summary>Citadel Spine gate: a walled court with the great gate north, a wall-walk on both sides, barricades, and a
    /// breach in the south wall the beasts pour through.</summary>
    void BuildGate()
    {
        var stone = M("#6A6458"); var dark = M("#3E3A34"); var wood = M("#5A3E26"); var brass = M("#B08A3A", 0.4f, 0.4f);
        Box(new Vector3(0, -0.5f, 0), new Vector3(46, 1, 64), stone, "Floor");
        Box(new Vector3(0, 6f, -32f), new Vector3(46, 12, 2), dark, "GateWall");
        Box(new Vector3(0, 4f, -30.6f), new Vector3(8, 8, 0.8f), wood, "GreatGate");
        Box(new Vector3(0, 8.6f, -30.4f), new Vector3(9, 0.6f, 1f), brass, "GateBeam");
        Box(new Vector3(-23f, 4f, 0), new Vector3(1, 8, 64), dark, "WallW");
        Box(new Vector3(23f, 4f, 0), new Vector3(1, 8, 64), dark, "WallE");
        Box(new Vector3(-14f, 2f, 32f), new Vector3(18, 4, 1), dark, "WallS_W");
        Box(new Vector3(14f, 2f, 32f), new Vector3(18, 4, 1), dark, "WallS_E");   // the breach is the 10 m gap between them
        foreach (var x in new[] { -19f, 19f })
        {
            Box(new Vector3(x, 3f, -4f), new Vector3(7f, 0.4f, 44f), stone, "WallWalk");
            var ramp = Box(new Vector3(x, 1.4f, 22f), new Vector3(3f, 0.3f, 7f), stone, "WalkRamp");
            ramp.RotationDegrees = new Vector3(24f, 0, 0);
        }
        foreach (var (x, z) in new[] { (-8f, -12f), (8f, -12f), (-4f, 2f), (5f, 4f), (-10f, 14f), (10f, 12f) })
            Box(new Vector3(x, 0.6f, z), new Vector3(4f, 1.2f, 0.8f), wood, "Barricade");
        for (int i = 0; i < 4; i++) Lamp(new Vector3(-15 + i * 10, 6f, -28f), "#FFC870", 3f, 18f);
        Lamp(new Vector3(-12, 4f, 20f), "#E07040"); Lamp(new Vector3(12, 4f, 20f), "#E07040");
        Spawn = new Vector3(0, 0.05f, -24f);
        Center = new Vector3(0, 0, 0);
        Goal = new Vector3(0, 0.05f, -28.5f);
        EnemyGate = new Vector3(0, 0.05f, 36f);
        Box(new Vector3(0, -0.5f, 42f), new Vector3(16, 1, 20), stone, "Approach");
        Points.Add(new Vector3(-19f, 3.3f, -10f)); Points.Add(new Vector3(19f, 3.3f, -10f));
    }

    /// <summary>12/30: the landing below the First King's tomb. The way in is south, a wide stair climbs north to the shut
    /// door between two rows of pillars; the fight's braziers and banners come with its element setup (enc_5_01).</summary>
    void BuildTombStair()
    {
        var stone = M("#8A8478"); var worn = M("#6E695F"); var dark = M("#3A3834"); var gold = M("#B08A3A", 0.4f, 0.5f);
        Box(new Vector3(0, -0.5f, 0), new Vector3(44, 1, 76), stone, "Floor");   // long: the stair's guard stands 25 m off and has not seen the player yet
        Walls(44, 76, 7f, dark);
        for (int i = 0; i < 6; i++) Box(new Vector3(0, 0.1f + i * 0.1f, -28f - i * 1.1f), new Vector3(20f, 0.2f + i * 0.2f, 1.1f), i % 2 == 0 ? worn : stone, "Step");
        Box(new Vector3(0, 0.7f, -36f), new Vector3(20f, 1.4f, 3.8f), stone, "Sill");
        Box(new Vector3(0, 4.9f, -37.2f), new Vector3(6f, 7f, 0.6f), dark, "TombDoor");
        Box(new Vector3(0, 8.7f, -37f), new Vector3(8f, 0.6f, 1f), gold, "Lintel");
        foreach (var x in new[] { -17f, 17f })
            for (int i = 0; i < 6; i++)
            {
                Cyl(new Vector3(x, 3.5f, -26f + i * 10f), 1f, 7f, worn);
                if (i % 2 == 0) Lamp(new Vector3(x * 0.92f, 3.6f, -26f + i * 10f), "#FFC870", 2.8f, 18f);
            }
        Lamp(new Vector3(-4.6f, 4.4f, -35.4f), "#FFE296", 2.4f, 16f); Lamp(new Vector3(4.6f, 4.4f, -35.4f), "#FFE296", 2.4f, 16f);
        Spawn = new Vector3(0, 0.05f, 24f);
        Center = new Vector3(0, 0, 0);
        Goal = new Vector3(0, 0.05f, -24f);
        EnemyGate = new Vector3(0, 0.05f, -26f);
    }

    /// <summary>Dustveil cistern: a low pillared hall in the dark, shallow water, a raised confessional at the far end.</summary>
    void BuildCistern()
    {
        var stone = M("#3A3E44"); var wet = M("#22323C", 0.15f); var brick = M("#4A3A30");
        Box(new Vector3(0, -0.5f, 0), new Vector3(44, 1, 44), stone, "Floor");
        Box(new Vector3(0, 0.02f, 0), new Vector3(30, 0.04f, 30), wet, "Puddle");
        Box(new Vector3(0, 7.5f, 0), new Vector3(44, 1, 44), stone, "Ceiling");
        Walls(44, 44, 7f, brick);
        for (int x = -15; x <= 15; x += 6)
            for (int z = -15; z <= 15; z += 6)
                if (!(Mathf.Abs(x) < 4 && z > 8)) Cyl(new Vector3(x, 3.5f, z), 0.7f, 7f, brick, 8);
        Box(new Vector3(0, 0.75f, -18f), new Vector3(12f, 1.5f, 6f), brick, "Confessional");
        Box(new Vector3(0, 0.4f, -14.2f), new Vector3(4f, 0.8f, 1.6f), brick, "Step");
        foreach (var (x, z) in new[] { (-18f, -18f), (18f, -18f), (-18f, 18f), (18f, 18f), (0f, -18f) }) Lamp(new Vector3(x, 5.5f, z), "#7FA8C8", 1.8f, 12f);
        Lamp(new Vector3(0, 3f, 18f), "#F2C26B", 2f, 10f);
        Spawn = new Vector3(0, 0.05f, 19f);
        Center = Vector3.Zero;
        Goal = new Vector3(0, 1.55f, -17f);
        EnemyGate = new Vector3(0, 0.05f, -12f);
    }

    /// <summary>The Ramiri core: a round platform over the dark, a crystal at the centre, the cracked moon above.</summary>
    void BuildCore()
    {
        var stone = M("#2E2A34"); var glow = M("#9FD8FF", 0.2f, 3f); var rim = M("#B08A3A", 0.4f, 0.6f);
        Cyl(new Vector3(0, -0.5f, 0), 26f, 1f, stone, 24);
        AddChild(new MeshInstance3D { Mesh = new TorusMesh { InnerRadius = 25.6f, OuterRadius = 26.3f, Rings = 48 }, MaterialOverride = rim, Position = new Vector3(0, 0.02f, 0) });
        for (int i = 0; i < 12; i++)
        {
            float a = i * Mathf.Tau / 12f;
            Cyl(new Vector3(Mathf.Cos(a) * 24f, 2.5f, Mathf.Sin(a) * 24f), 0.6f, 5f, stone, 8);
            if (i % 3 == 0) Box(new Vector3(Mathf.Cos(a) * 14f, 0.6f, Mathf.Sin(a) * 14f), new Vector3(3f, 1.2f, 1f), stone, "Cover").RotationDegrees = new Vector3(0, -Mathf.RadToDeg(a), 0);
        }
        var crystal = new MeshInstance3D { Name = "CoreCrystal", Mesh = new PrismMesh { Size = new Vector3(2.2f, 5f, 2.2f) }, MaterialOverride = glow, Position = new Vector3(0, 3f, 0) };
        AddChild(crystal);
        AddChild(new OmniLight3D { Position = new Vector3(0, 4f, 0), LightColor = new Color("#9FD8FF"), LightEnergy = 5f, OmniRange = 32f });
        var moon = new MeshInstance3D { Mesh = new SphereMesh { Radius = 12f, Height = 24f }, MaterialOverride = M("#E8E4F0", 1f, 1.2f), Position = new Vector3(0, 70f, -120f) };
        AddChild(moon);
        AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.6f, 26f, 0.2f) }, MaterialOverride = M("#FFFFFF", 0.1f, 6f), Position = new Vector3(2f, 70f, -107.8f), RotationDegrees = new Vector3(0, 0, 18f) });
        Cyl(new Vector3(0, 0.5f, 0), 2.6f, 1f, rim, 12);
        Spawn = new Vector3(0, 0.05f, 22f);
        Center = Vector3.Zero;
        Goal = new Vector3(0, 0.05f, -6f);
        EnemyGate = new Vector3(0, 0.05f, -20f);
    }

    public Vector3 W(Vector3 local) => GlobalTransform * local;

    /// <summary>A King's Trial climbing course, one per trial (0-6): a run of floating platforms over a drop, mantle steps,
    /// a marked wall-run wall over an 8 m gap, and a crown platform. Points are the rings in order; falling resets you.</summary>
    public static Arena Trial(Node root, int i)
    {
        var name = "Arena_trial_" + i;
        if (root.GetNodeOrNull<Arena>(name) is { } a) return a;
        a = new Arena { Name = name, Kind = "trial" };
        root.AddChild(a);
        a.GlobalPosition = Origins["trials"] + Remiris.Levels.WorldHome.Lift + new Vector3(i * 90f, 0f, 0f);
        a.BuildTrial(i);
        return a;
    }

    void BuildTrial(int i)
    {
        var stone = M("#5A5650"); var gold = M("#C9A44A", 0.4f, 0.8f); var wall = M("#4A4A5A");
        const float B = 8f;   // course height over the catch floor
        Box(new Vector3(0, -0.5f, -30f), new Vector3(70, 1, 100), M("#2A2826"), "CatchFloor");
        float side = i % 2 == 0 ? 1f : -1f;
        float gap = Mathf.Min(2.2f + i * 0.15f, 3.1f);
        var pos = new Vector3(0, B, 0);
        Box(pos - new Vector3(0, 0.5f, 0), new Vector3(6, 1, 6), stone, "Start");
        Steps.Add(new TrialReach.Step("Start", pos, new Vector2(6, 6), false));
        Spawn = pos + new Vector3(0, 0.05f, 1.5f);
        float z = -3f;
        float y = B;
        // flat hops, then rising mantle steps
        for (int k = 0; k < 4; k++)
        {
            z -= gap + 1.5f;
            if (k >= 2) y += 1.1f;
            float x = side * (k % 2 == 0 ? 2.5f : -2.5f) * (i >= 3 ? 1f : 0.4f);
            var c = new Vector3(x, y, z);
            Box(c - new Vector3(0, 0.5f, 0), new Vector3(3, 1, 3), stone, "Hop");
            Steps.Add(new TrialReach.Step("Hop" + (k + 1), c, new Vector2(3, 3), false));
            Points.Add(c + new Vector3(0, 1.2f, 0));
            z -= 1.5f;
        }
        // the wall-run: a marked wall beside an 8 m gap (a sprint jump nearly makes it; the wall makes it easy)
        float wx = side * 2.6f;
        var w = Box(new Vector3(wx, y + 1.5f, z - 4f), new Vector3(0.6f, 5f, 9f), wall, "RunWall");
        w.AddToGroup(Remiris.Movement.WallRunSurface.City);
        w.AddToGroup(Remiris.Movement.WallRunSurface.Mark);
        Points.Add(new Vector3(wx * 0.5f, y + 1.6f, z - 4f));
        z -= 8f;
        Box(new Vector3(0, y - 0.5f, z - 1.5f), new Vector3(5, 1, 3), stone, "Landing");
        Steps.Add(new TrialReach.Step("Landing", new Vector3(0, y, z - 1.5f), new Vector2(5, 3), true));
        z -= 3f;
        // a mantle up to the crown
        Box(new Vector3(0, y + 0.6f, z - 1.5f), new Vector3(4, 1.2f, 3), stone, "Ledge");
        Steps.Add(new TrialReach.Step("Ledge", new Vector3(0, y + 1.2f, z - 1.5f), new Vector2(4, 3), false));
        y += 1.2f; z -= 3f;
        Box(new Vector3(0, y + 0.6f, z - 2f), new Vector3(5, 1.2f, 4), gold, "Crown");
        Steps.Add(new TrialReach.Step("Crown", new Vector3(0, y + 1.2f, z - 2f), new Vector2(5, 4), false));
        y += 1.2f;
        Goal = new Vector3(0, y, z - 2f);
        Points.Add(Goal + new Vector3(0, 1.2f, 0));
        Lamp(new Vector3(0, B + 4f, 0), "#F2C26B", 2f, 16f);
        Lamp(Goal + new Vector3(0, 3f, 0), "#FFE08A", 3f, 18f);
        Lamp(new Vector3(wx, y + 3f, z + 12f), "#C8D8FF", 2f, 14f);
        Center = new Vector3(0, B, z / 2f);
        EnemyGate = Spawn;
        AddChild(new Label3D
        {
            Text = StoryDraft.Trials[i],
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            FontSize = 64,
            PixelSize = 0.01f,
            OutlineSize = 12,
            Position = Spawn + new Vector3(0, 4f, -4f),
            Visible = Remiris.Core.DevFlag.On,   // v10 polish (12/09): floating trial names are a dev aid only
            Modulate = new Color(1f, 0.85f, 0.5f),
        });
    }
}
