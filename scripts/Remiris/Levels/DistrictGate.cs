using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Characters;
using Remiris.Core;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Levels;

/// <summary>12/31 [DRAFT - Claude, PROTOTYPE numbers]: the gate that Aldric had nobody left for (quest q_main_sc_4_02, encounters enc_4_02_*). One of the
/// four outer gates, by the player's answer: a lane that beasts come down in three rushes, and one piece of ground in the middle of it.
///
/// The firm rules, the same at every gate:
///   The beasts  run for the gate and look at nothing else. They turn on whoever strikes them or stands in their way.
///   The gate    holds so much. If it goes the fight goes on, and the district is lost.
///   The ground  can be used by hand (at the post) or by the power it answers to. It asks nobody whose side they are on.
/// What the ground is:
///   Lake        wet planks and a live crystal cable. Volt, or the winch that lowers it. It can be used again once it has been wound up.
///   Mountains   a shelf of snow over the pass. Any great noise: Thrum, or the gate's own gong. It takes a moment to come, and it comes once. The pass stays
///               choked for a while.
///   Plains      dry grass. Pyre, or the fire basket. The fire goes where the wind goes, and the wind turns: a fire lit at the wrong time comes home.
///   River       a bridge on two ropes. Draw, or the pin that holds them. It falls once, and whoever comes after has to wade.
/// A pocket place (Story/CampaignDistrictGate.cs). Local axes: the gate at +z, the lane down to -z. Numbers: Constants DGate*. Tests: tag districtgate.</summary>
public partial class DistrictGate : Node3D
{
    public enum Ground { Lake, Mountains, Plains, River }
    public sealed class Foe { public EnemyAI E; public string Kind; public bool Loose, Leads; public float Bite, Hit; public bool Took; }

    public const float Half = 7.5f, GateZ = 13f, End = -36f, A = -17f, B = -7f;   // A..B: the ground
    public static readonly Vector3 StartAt = new(0f, 0f, 8f), PostAt = new(5.6f, 0f, -4.2f), HomeAt = new(0f, 0f, 11.2f);
    static readonly Dictionary<Ground, string[][]> Waves = new()
    {
        [Ground.Lake] = new[] { new[] { "beast_brinejaw", "beast_brinejaw" }, new[] { "beast_stiltwing", "beast_stiltwing", "beast_brinejaw" }, new[] { "beast_brinejaw", "beast_stiltwing", "beast_brinejaw", "beast_stiltwing" } },
        [Ground.Mountains] = new[] { new[] { "beast_rimeback" }, new[] { "beast_rimeback", "beast_rimeback" }, new[] { "paviser" } },
        [Ground.Plains] = new[] { new[] { "beast_hollowhorn", "beast_hollowhorn" }, new[] { "beast_hollowhorn", "beast_hollowhorn", "beast_hollowhorn" }, new[] { "beast_hollowhorn", "herald", "beast_hollowhorn" } },
        [Ground.River] = new[] { new[] { "beast_brinejaw", "beast_brinejaw" }, new[] { "beast_brinejaw", "beast_brinejaw", "beast_brinejaw" }, new[] { "beast_brinejaw", "thrall_hulk_claw", "beast_brinejaw" } },
    };

    public Ground Here { get; private set; }
    public readonly List<Foe> Foes = new();
    public bool Live { get; private set; }
    public bool Won { get; private set; }
    /// <summary>1 whole, 0 gone.</summary>
    public float Gate { get; private set; } = 1f;
    public bool Broken => Gate <= 0f;
    public int Wave { get; private set; }
    public int Used { get; private set; }
    public int Caught { get; private set; }
    public bool CameHome { get; private set; }
    /// <summary>The wind blows from the gate down the lane (the plains).</summary>
    public bool WindOut { get; private set; } = true;
    /// <summary>s until the ground can be used again (the lake), or that the pass stays choked.</summary>
    public float Wait { get; private set; }
    public bool Spent { get; private set; }
    public float Seconds { get; private set; }
    public Func<string, Vector3, string, EnemyAI> SpawnFoe;
    public Action<string> Tell, Prompt;
    public TokenPiece BadgePiece { get; private set; }
    public bool DebugUse;
    public Polarity Answers => Here switch { Ground.Lake => Polarity.Electrostatic, Ground.Mountains => Polarity.Resonant, Ground.Plains => Polarity.Thermal, _ => Polarity.Gravitational };

    PlayerController _p; bool _useWas, _hooked; float _rest, _due = -1f, _wind, _show; readonly HashSet<string> _told = new(); readonly Node3D[] _leaf = new Node3D[2]; Node3D _before, _after, _live, _flag, _handle;

    public static DistrictGate Raise(Node parent, Vector3 at, PlayerController p, Ground here)
    {
        var r = new DistrictGate { Name = "DistrictGate", _p = p, Here = here }; parent.AddChild(r); r.GlobalPosition = at; r.Build(); return r;
    }
    public Vector3 W(Vector3 l) => ToGlobal(l);
    public Vector3 L(Node3D n) => ToLocal(n.GlobalPosition);
    Vector3 Me => L(_p);
    static float Flat(Vector3 v) => new Vector2(v.X, v.Z).Length();
    static bool Up(EnemyAI e) => e != null && IsInstanceValid(e) && !e.Health.IsDead;
    public IEnumerable<Foe> Standing => Foes.Where(f => Up(f.E));
    public static bool On(Vector3 l) => l.Z > A && l.Z < B;
    void Once(string line) { if (_told.Add(line)) Tell?.Invoke(line); }

    // ------------------------------------------------------------------ building
    StaticBody3D Solid(string name, Vector3 size, Vector3 at, Material m, Vector3 rot = default)
    {
        var b = new StaticBody3D { Name = name, Position = at, RotationDegrees = rot }; AddChild(b);
        b.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } }); b.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size, Material = m } }); return b;
    }
    static MeshInstance3D Dress(Node3D on, Mesh mesh, Vector3 at, Material m, Vector3 rot = default) { var n = new MeshInstance3D { Mesh = mesh, MaterialOverride = m, Position = at, RotationDegrees = rot }; on.AddChild(n); return n; }
    static BoxMesh Cube(float x, float y, float z) => new() { Size = new(x, y, z) };
    static CylinderMesh Pole(float r, float h) => new() { TopRadius = r, BottomRadius = r, Height = h, RadialSegments = 8 };
    static StandardMaterial3D Plain(string c, float rough = 0.9f, float metal = 0f) => new() { AlbedoColor = new Color(c), Roughness = rough, Metallic = metal };
    static StandardMaterial3D Glow(string c, float power) => new() { AlbedoColor = new Color(c), EmissionEnabled = true, Emission = new Color(c), EmissionEnergyMultiplier = power };
    Node3D Group(string name, bool shown) { var n = new Node3D { Name = name, Visible = shown }; AddChild(n); return n; }

    void Build()
    {
        var (g1, g2, w1, w2, sky, sun, power) = Here switch
        {
            Ground.Lake => ("#6E5A44", "#52412F", "#7E8488", "#5E6468", "#8FA6C8", "#FFC9A0", 2.4f), Ground.Mountains => ("#C9D0D8", "#A3ADB8", "#7A7F88", "#575C66", "#A8B8D8", "#E6EEFA", 1.9f),
            Ground.Plains => ("#8E7C48", "#6E5F36", "#7C6A4E", "#5C4D38", "#A9A8C8", "#FFC08A", 2.5f), _ => ("#6A5E4C", "#4D4438", "#6E6E66", "#51524C", "#90A4B8", "#FFD2A8", 2.3f),
        };
        var floor = BreakIn.Rough(g1, g2); var wall = BreakIn.Rough(w1, w2); var stone = BreakIn.Rough("#857E72", "#635D53"); var wood = BreakIn.Rough("#6A4A2E", "#4A3320"); var iron = Plain("#3A3A3E", 0.5f, 0.6f); var rng = new RandomNumberGenerator { Seed = (ulong)(420 + (int)Here) };
        float len = GateZ + 4f - End, mid = (GateZ + 4f + End) * 0.5f; Solid("Lane", new(Half * 2f + 24f, 1f, len + 6f), new(0f, -0.5f, mid), floor);
        foreach (float s in new[] { -1f, 1f })
        {   // the sides: air that holds, with rocks, reeds or palisade in front of it
            Solid("Side", new(1f, 9f, len + 4f), new(s * (Half + 0.9f), 4.5f, mid), wall).GetChild<MeshInstance3D>(1).Visible = false;
            for (float z = GateZ - 2f; z > End; z -= 2.3f)
            {
                float h = rng.RandfRange(0.9f, 2.2f); var at = new Vector3(s * (Half + rng.RandfRange(0.5f, 1.6f)), 0f, z + rng.RandfRange(-0.6f, 0.6f));
                switch (Here)
                {
                    case Ground.Mountains: Dress(this, Cube(2.8f, h * 3.6f, 3f), at + Vector3.Up * h * 1.5f, wall, new(rng.RandfRange(-9f, 9f), rng.RandfRange(0f, 90f), rng.RandfRange(-9f, 9f))); Dress(this, Cube(2.6f, 0.5f, 2.8f), at + Vector3.Up * h * 3.3f, floor, new(0f, rng.RandfRange(0f, 90f), 4f)); break;
                    case Ground.Plains: for (int k = 0; k < 4; k++) Dress(this, Pole(0.16f, 2.6f + k % 2 * 0.3f), new(s * (Half + 0.5f), 1.3f, z + k * 0.55f), wood); break;
                    case Ground.Lake: Dress(this, Pole(0.2f, 1.9f), new(s * (Half + 0.2f), 0.6f, z), wood); Dress(this, Cube(0.1f, 0.1f, 2.3f), new(s * (Half + 0.2f), 1.3f, z - 1.1f), Plain("#9A8A68")); break;
                    default: for (int k = 0; k < 5; k++) Dress(this, Pole(0.03f, h + 0.6f), at + new Vector3(rng.RandfRange(-0.8f, 0.8f), h * 0.5f, rng.RandfRange(-0.8f, 0.8f)), Plain(k % 2 == 0 ? "#7E8450" : "#5E6A40"), new(rng.RandfRange(-8f, 8f), 0f, rng.RandfRange(-8f, 8f))); break;
                }
            }
        }
        BadgePiece = TokenPiece.Lay(this, TokenPiece.Badges, new(-3.6f, 1.5f, GateZ - 0.68f), _p);   // 12/31: the officers this gate has already cost
        // the gate and the wall of the district behind it
        foreach (float s in new[] { -1f, 1f })
        {
            Solid("Wall", new(9f, 6.4f, 1.8f), new(s * 7.4f, 3.2f, GateZ + 0.9f), stone); Solid("GateTower", new(2f, 8.4f, 2.6f), new(s * 3.6f, 4.2f, GateZ + 0.7f), stone); Dress(this, Cube(2.4f, 0.5f, 3f), new(s * 3.6f, 8.6f, GateZ + 0.7f), wood);
            AddChild(_leaf[s < 0f ? 0 : 1] = new Node3D { Name = "Leaf", Position = new(s * 2.6f, 0f, GateZ + 0.3f) }); var leaf = _leaf[s < 0f ? 0 : 1]; Dress(leaf, Cube(2.56f, 4.2f, 0.3f), new(-s * 1.3f, 2.1f, 0f), wood); foreach (float y in new[] { 0.7f, 2.1f, 3.5f }) Dress(leaf, Cube(2.4f, 0.18f, 0.36f), new(-s * 1.3f, y, 0f), iron);
            Dress(this, new SphereMesh { Radius = 0.18f, Height = 0.36f }, new(s * 2.4f, 4.6f, GateZ - 0.4f), Glow("#FFC870", 2f)); AddChild(new OmniLight3D { Position = new(s * 2.4f, 4.4f, GateZ - 1f), LightColor = new Color("#FFC870"), LightEnergy = 1.3f, OmniRange = 9f });
        }
        Solid("GateBody", new(5.2f, 4.4f, 0.5f), new(0f, 2.2f, GateZ + 0.3f), wood).GetChild<MeshInstance3D>(1).Visible = false; Dress(this, Cube(6f, 1f, 1.8f), new(0f, 4.9f, GateZ + 0.7f), stone);
        for (int i = 0; i < 6; i++) { float h = 5f + i * 3 % 4 * 1.6f; Dress(this, Cube(5f, h, 6f), new(-14f + i * 5.6f, h * 0.5f + 2f, GateZ + 9f + i % 2 * 3f), BreakIn.Rough("#6E6A66", "#4F4C49")); Dress(this, new PrismMesh { Size = new(5.6f, 2.4f, 6.4f) }, new(-14f + i * 5.6f, h + 3.2f, GateZ + 9f + i % 2 * 3f), BreakIn.Rough("#4A3A38", "#352A29")); }
        Solid("LaneEnd", new(Half * 2f + 2f, 9f, 1f), new(0f, 4.5f, End - 1.5f), wall).GetChild<MeshInstance3D>(1).Visible = false;
        BuildGround(wood, iron, stone, floor, rng);
        AddChild(new OmniLight3D { Name = "Sun", Position = new(-15f, 19f, -26f), LightColor = new Color(sun), LightEnergy = power * 1.5f, OmniRange = 62f, OmniAttenuation = 0.5f, ShadowEnabled = true }); AddChild(new OmniLight3D { Name = "Sky", Position = new(9f, 18f, 6f), LightColor = new Color(sky), LightEnergy = power * 0.7f, OmniRange = 46f, OmniAttenuation = 0.6f });
    }
    void BuildGround(Material wood, Material iron, Material stone, Material floor, RandomNumberGenerator rng)
    {
        float mid = (A + B) * 0.5f, len = B - A; _before = Group("Before", true); _after = Group("After", false); _live = Group("Live", false);
        // the post: what a hand does
        Solid("Post", new(0.4f, 1.6f, 0.4f), PostAt + new Vector3(0.7f, 0.8f, 0f), wood); AddChild(_handle = new Node3D { Name = "Handle", Position = PostAt + new Vector3(0.7f, 1.5f, 0f) });
        switch (Here)
        {
            case Ground.Lake:
                Dress(this, Cube(60f, 0.06f, 60f), new(0f, -0.9f, -14f), Plain("#24404E", 0.06f)); foreach (float s in new[] { -1f, 1f }) Dress(this, Cube(14f, 0.05f, 50f), new(s * (Half + 8.4f), 0.03f, -12f), Plain("#2B4A5A", 0.05f, 0.1f));
                for (float z = End + 1f; z < GateZ - 1f; z += 1.1f) Dress(this, Cube(Half * 2f + 0.6f, 0.05f, 0.95f), new(0f, 0.015f, z), z % 2.2f > -1.1f ? wood : BreakIn.Rough("#7A6248", "#5A4630"));
                Dress(this, Cube(Half * 2f, 0.03f, len), new(0f, 0.06f, mid), new StandardMaterial3D { AlbedoColor = new Color(0.2f, 0.34f, 0.42f, 0.55f), Roughness = 0.03f, Metallic = 0.2f, Transparency = BaseMaterial3D.TransparencyEnum.Alpha });   // where the lake comes over the planks
                foreach (float s in new[] { -1f, 1f }) Solid("Mast", new(0.4f, 6f, 0.4f), new(s * (Half - 0.3f), 3f, mid), wood); Dress(this, Cube(Half * 2f, 0.2f, 0.2f), new(0f, 5.9f, mid), wood);
                Dress(_before, Pole(0.05f, 2.2f), new(0f, 4.8f, mid), iron); Dress(_before, new PrismMesh { Size = new(0.5f, 0.9f, 0.5f) }, new(0f, 3.4f, mid), Glow("#9AD4FF", 2.2f), new(180f, 0f, 0f));
                Dress(_live, Pole(0.05f, 5.2f), new(0f, 3.3f, mid), iron); Dress(_live, new PrismMesh { Size = new(0.5f, 0.9f, 0.5f) }, new(0f, 0.6f, mid), Glow("#CFEBFF", 4f), new(180f, 0f, 0f));
                for (int i = 0; i < 26; i++) Dress(_live, Cube(rng.RandfRange(0.8f, 2.4f), 0.05f, 0.05f), new(rng.RandfRange(-6.6f, 6.6f), 0.14f, rng.RandfRange(A + 0.5f, B - 0.5f)), Glow("#A8E0FF", 4f), new(0f, rng.RandfRange(0f, 180f), 0f));
                _live.AddChild(new OmniLight3D { Position = new(0f, 2f, mid), LightColor = new Color("#A8D8FF"), LightEnergy = 5f, OmniRange = 13f }); Dress(_handle, new TorusMesh { InnerRadius = 0.3f, OuterRadius = 0.4f, Rings = 16, RingSegments = 6 }, new(-0.3f, 0f, 0f), iron, new(0f, 0f, 90f)); break;
            case Ground.Mountains:
                foreach (float s in new[] { -1f, 1f }) Solid("Cliff", new(3f, 12f, len + 2f), new(s * (Half + 1.4f), 6f, mid), stone);
                for (int i = 0; i < 7; i++) Dress(_before, Cube(3.4f, 1.8f + i % 3 * 0.5f, 3f), new(-Half + 0.6f + i * 0.25f, 9.6f + i % 2 * 0.6f, A + 0.8f + i * 1.45f), Plain("#EEF3F8", 0.8f), new(6f, i * 17f, 12f)); Dress(_before, Cube(4.6f, 0.5f, len), new(-Half + 0.9f, 8.4f, mid), stone, new(0f, 0f, 8f));
                for (int i = 0; i < 16; i++) Dress(_after, new SphereMesh { Radius = rng.RandfRange(0.7f, 1.7f), Height = rng.RandfRange(0.9f, 1.9f), RadialSegments = 9, Rings = 5 }, new(rng.RandfRange(-6.6f, 6.6f), 0f, rng.RandfRange(A + 0.6f, B - 0.6f)), Plain("#E4EAF1", 0.85f), new(0f, i * 40f, 0f));
                Dress(this, Cube(1.6f, 0.02f, 40f), new(0.6f, 0.01f, -12f), Plain("#9FB4C6", 0.15f)); Dress(_handle, new CylinderMesh { TopRadius = 0.6f, BottomRadius = 0.6f, Height = 0.08f, RadialSegments = 18 }, new(0f, 0.75f, 0f), Plain("#B08A3A", 0.3f, 0.8f), new(90f, 0f, 0f)); break;
            case Ground.Plains:
                for (int i = 0; i < 150; i++) Dress(_before, new PrismMesh { Size = new(0.16f, rng.RandfRange(0.7f, 1.3f), 0.05f) }, new(rng.RandfRange(-7f, 7f), 0.45f, rng.RandfRange(A, B)), Plain(i % 3 == 0 ? "#C8B468" : i % 3 == 1 ? "#B09A50" : "#9A8644"), new(rng.RandfRange(-10f, 10f), rng.RandfRange(0f, 180f), rng.RandfRange(-10f, 10f)));
                Dress(_after, Cube(Half * 2f - 0.6f, 0.03f, len), new(0f, 0.02f, mid), Plain("#2A241C")); for (int i = 0; i < 34; i++) { var at = new Vector3(rng.RandfRange(-6.8f, 6.8f), 0f, rng.RandfRange(A, B)); float h = rng.RandfRange(0.8f, 1.8f); Dress(_live, new PrismMesh { Size = new(0.5f, h, 0.35f) }, at + Vector3.Up * h * 0.5f, Glow("#E0582A", 1.4f)); Dress(_live, new PrismMesh { Size = new(0.28f, h * 0.6f, 0.4f) }, at + Vector3.Up * h * 0.3f, Glow("#FFB45A", 1.8f)); }
                _live.AddChild(new OmniLight3D { Position = new(0f, 3f, mid), LightColor = new Color("#FF8A3A"), LightEnergy = 4f, OmniRange = 16f }); Dress(_handle, new PrismMesh { Size = new(0.5f, 0.7f, 0.4f) }, new(0f, 0.5f, 0f), Glow("#FF9A3A", 1.2f));
                Dress(this, Pole(0.05f, 6f), new(-5.4f, 3f, 1f), wood); AddChild(_flag = new Node3D { Position = new(-5.4f, 5.5f, 1f) }); Dress(_flag, Cube(0.04f, 0.7f, 2f), new(0f, 0f, 1f), Plain("#A33A34")); break;
            default:
                foreach (float s in new[] { -1f, 1f }) { Dress(this, Cube(5f, 0.05f, len), new(s * 5.4f, 0.03f, mid), Plain("#2E4A50", 0.06f, 0.1f)); for (int i = 0; i < 5; i++) Dress(this, Cube(0.9f, 0.04f, 0.1f), new(s * rng.RandfRange(3.4f, 7f), 0.07f, A + 1f + i * 2f), Plain("#7FA0A4", 0.1f)); Solid("RopePost", new(0.35f, 3f, 0.35f), new(s * 3.1f, 1.5f, B + 0.4f), wood); Dress(this, Pole(0.16f, 3f), new(s * 3.1f, 1.5f, A - 0.4f), wood); Dress(_before, Cube(0.07f, 0.07f, len + 0.6f), new(s * 3.1f, 2.5f, mid), Plain("#A08C60")); }
                for (float z = A; z < B; z += 0.8f) { Dress(_before, Cube(5.8f, 0.12f, 0.66f), new(0f, 0.09f, z + 0.4f), wood); Dress(_after, Cube(rng.RandfRange(2f, 4.6f), 0.12f, 0.6f), new(rng.RandfRange(-3f, 3f), rng.RandfRange(-0.02f, 0.2f), z + 0.4f), wood, new(rng.RandfRange(-16f, 16f), rng.RandfRange(-50f, 50f), rng.RandfRange(-12f, 12f))); } Dress(_after, Cube(5.8f, 0.05f, len), new(0f, 0.03f, mid), Plain("#2E4A50", 0.06f, 0.1f));
                Dress(_handle, Cube(0.6f, 0.12f, 0.12f), new(-0.2f, 0f, 0f), iron); Dress(this, Cube(0.06f, 0.06f, 5.2f), PostAt + new Vector3(-0.9f, 1.9f, -1.6f), Plain("#A08C60"), new(-9f, 24f, 0f)); break;
        }
    }

    // ------------------------------------------------------------------ the fight
    public void Begin(int from = 0, float gate = 1f)
    {
        Wave = from; Gate = gate; _rest = Constants.DGateFirst; Live = true; if (gate <= 0f) Fall(false);
        Tell?.Invoke(Here switch { Ground.Lake => StoryDraft.DGateLake, Ground.Mountains => StoryDraft.DGateMountains, Ground.Plains => StoryDraft.DGatePlains, _ => StoryDraft.DGateRiver });
    }
    public int WaveCount => Waves[Here].Length;
    void Come()
    {
        var wave = Waves[Here][Wave]; bool last = Wave == WaveCount - 1;
        for (int i = 0; i < wave.Length; i++)
        {
            var kind = wave[i]; bool leads = !kind.StartsWith("beast_"); var at = new Vector3((i - (wave.Length - 1) * 0.5f) * 3.4f, 0f, End + 2f); var e = SpawnFoe != null ? SpawnFoe(kind, W(at + Vector3.Up * 0.05f), "gate") : Body(this, kind, W(at + Vector3.Up * 0.05f));
            if (e == null) continue; var f = new Foe { E = e, Kind = kind, Leads = leads }; Foes.Add(f);
            e.DropErrand(); e.Sense.Reset(); e.Blind = true; e.Freeze_(true); e.BlowScale = Constants.DGateBlow; if (kind == "paviser") e.Health.Rescale(e.Health.MaxHealth * Constants.DGatePaviser); e.Health.OnDamaged += (a, src) => { if (a > 0f && src is PlayerController) Turn(f); };
        }
        Wave++; Tell?.Invoke(last ? Here switch { Ground.Mountains => StoryDraft.DGatePaviser, Ground.Plains => StoryDraft.DGateHerald, Ground.River => StoryDraft.DGateHulk, _ => StoryDraft.DGateLast } : StoryDraft.DGateCome);
    }
    /// <summary>A body for an encounter's kind, wherever the scene owner gives none.</summary>
    public static EnemyAI Body(Node on, string kind, Vector3 at) { var (def, tag) = EncounterStage.BodyFor(kind); return EnemyAI.Spawn(on, def, at, Mathf.Pi, null, tag); }
    void Turn(Foe f) { if (f.Loose || !Up(f.E)) return; f.Loose = true; var e = f.E; e.SteerAdd = Vector3.Zero; e.Freeze_(false); e.Blind = false; e.Target = _p; e.Sense.Awareness = 1f; e.Sense.LastKnown = _p.GlobalPosition; e.Sense.HasLastKnown = true; e.Sense.SinceSeen = 0f; if (e.State is AiState.Idle or AiState.Patrol or AiState.Search or AiState.GiveUp) e.Enter(AiState.Chase); }
    void Fall(bool now)
    {
        Gate = 0f; GetNode<StaticBody3D>("GateBody").GetChild<CollisionShape3D>(0).SetDeferred("disabled", false); if (!now) return;   // broken leaves still fill the arch: nobody follows them in
        Remiris.Audio.AudioHooks.Play("rock_impact", W(new(0f, 0f, GateZ))); Tell?.Invoke(StoryDraft.DGateBroke); foreach (var f in Standing.ToList()) Turn(f);
    }
    void FoeTick(Foe f, float d)
    {
        var e = f.E; var at = L(e); if (f.Loose) { if (Spent && Here == Ground.River && On(at)) e.SteerAdd = Vector3.Zero; return; }
        if (e.State != AiState.Idle) e.Enter(AiState.Idle); e.Sense.Reset();
        var to = (Me - at) with { Y = 0f }; if (to.Length() < Constants.DGateInWay + e.Def.Radius && to.Normalized().Dot(Vector3.Back) > 0.3f || f.Leads && to.Length() < Constants.DGateLeader || Broken) { Turn(f); return; }
        if (Here == Ground.Mountains && Wait > 0f && at.Z < A && at.Z > A - 1.6f) { e.SteerAdd = Vector3.Zero; return; }   // the pass is choked: they wait
        float lane = Mathf.Clamp(at.X, -1.8f, 1.8f); if (at.Z < GateZ - 1.4f - e.Def.Radius)
        {
            float pace = (f.Leads ? Constants.DGateWalk : Constants.DGateRun) * (Spent && Here == Ground.River && On(at) ? Constants.DGateWade : 1f); var go = new Vector3((lane - at.X) * 0.6f, 0f, 3f).Normalized();
            e.SteerAdd = GlobalBasis * go * pace; e.SetYawForTest(Mathf.LerpAngle(e.Rotation.Y, Mathf.Atan2(-go.X, -go.Z), Mathf.Min(1f, d * 6f))); return;
        }
        e.SteerAdd = Vector3.Zero; f.Bite -= d; if (f.Bite > 0f) return;
        f.Bite = Constants.DGateGap; Gate = Mathf.Max(0f, Gate - (f.Leads ? Constants.DGateBiteLeader : Constants.DGateBite)); f.Hit = 0.3f; Remiris.Audio.AudioHooks.Play("hit_heavy", W(new(0f, 0f, GateZ))); Once(StoryDraft.DGateHit); if (Broken) Fall(true);
    }

    // ------------------------------------------------------------------ the ground
    public bool Ready => !Spent && Wait <= 0f && _due < 0f;
    public bool Use()
    {
        if (!Live || !Ready) return false;
        Used++; _due = Here == Ground.Mountains ? Constants.DGateShelf : Here == Ground.River ? 0.35f : 0.05f; Tell?.Invoke(Here switch { Ground.Lake => StoryDraft.DGateCable, Ground.Mountains => StoryDraft.DGateGong, Ground.Plains => WindOut ? StoryDraft.DGateFire : StoryDraft.DGateFireHome, _ => StoryDraft.DGateRopes });
        Remiris.Audio.AudioHooks.Play(Here switch { Ground.Mountains => "bell_toll", Ground.Plains => "fire_burst", _ => "hulk_scrape" }, W(PostAt)); return true;
    }
    void Strike()
    {
        _show = Here == Ground.Plains ? Constants.DGateBurns : 1.4f; if (Here is Ground.Lake or Ground.Plains) _live.Visible = true;
        if (Here == Ground.Lake) { Wait = Constants.DGateRewind; _before.Visible = false; } else { Spent = true; _before.Visible = false; _after.Visible = true; if (Here == Ground.Mountains) Wait = Constants.DGateChoked; }
        Hit(); if (Here is Ground.Mountains or Ground.River) Remiris.Audio.AudioHooks.Play("rock_impact", W(new(0f, 0f, (A + B) * 0.5f)));
        if (Here == Ground.Plains && !WindOut) { CameHome = true; Gate = Mathf.Max(0f, Gate - Constants.DGateHome); if (Broken) Fall(true); }
    }
    void Hit()
    {
        foreach (var f in Standing.ToList())
        {
            if (!On(L(f.E)) || f.Took && Here != Ground.Lake) continue; f.Took = true; Caught++; f.E.Health.Damage(f.E.Health.MaxHealth * (f.Leads ? Constants.DGateHurtLeader : Constants.DGateHurt), null); if (Up(f.E)) f.E.StunFor(Constants.DGateDaze);
        }
        if (On(Me) && Me.Y < 2.5f && !_hitMe) { _hitMe = true; _p.TakeHit(Constants.DGateSelf, (Me.X < 0f ? Vector3.Left : Vector3.Right) * 3f, this); }
    }
    bool _hitMe;
    void OnCast(Polarity pol, Vector3 end)
    {
        if (!Live || pol != Answers) return; var l = ToLocal(end);
        if (Here == Ground.Mountains ? l.Z < 2f : l.Z > A - 1f && l.Z < B + 1.2f) Use();
    }
    public void Cast(Polarity pol, Vector3 end) => OnCast(pol, end);
    public void DebugWind(bool outward) { WindOut = outward; _wind = Constants.DGateWind; }
    public void DebugEnd() { Wave = WaveCount; foreach (var f in Standing.ToList()) f.E.Health.Damage(1e6f, null); }

    public override void _PhysicsProcess(double delta)
    {
        float d = (float)delta;
        for (int i = 0; i < 2; i++) { float s = i == 0 ? -1f : 1f; bool hit = Foes.Any(f => f.Hit > 0f); _leaf[i].Rotation = Broken ? new(-1.1f, s * 0.35f, 0f) : new(0f, s * ((1f - Gate) * 0.12f + (hit ? 0.03f : 0f)), 0f); }
        foreach (var f in Foes) f.Hit -= d;
        if (_flag != null) { _wind -= d; if (_wind <= 0f && Live) { WindOut = !WindOut; _wind = Constants.DGateWind; Once(StoryDraft.DGateWindTurns); } _flag.Rotation = new(0f, Mathf.LerpAngle(_flag.Rotation.Y, WindOut ? Mathf.Pi : 0f, Mathf.Min(1f, d * 2.5f)) + Mathf.Sin(Time.GetTicksMsec() * 0.004f) * 0.02f, 0f); }
        if (_show > 0f) { if (Here == Ground.Plains) { Hit(); float t = Time.GetTicksMsec() * 0.001f; foreach (var n in _live.GetChildren()) if (n is MeshInstance3D m) m.Scale = new(1f, 0.8f + 0.3f * Mathf.Sin(t * 9f + m.Position.X * 3f), 1f); } if ((_show -= d) <= 0f) { _live.Visible = false; _hitMe = false; } }
        if (Wait > 0f && (Wait -= d) <= 0f && Here == Ground.Lake) { _before.Visible = true; foreach (var f in Foes) f.Took = false; }
        if (_p == null || !IsInstanceValid(_p) || !Live || _p.CutsceneLock) return;
        if (!_hooked && _p.Caster is { } caster) { _hooked = true; caster.HearCasts(this, (pol, _, end, _, hit) => { if (hit) OnCast(pol, end); }); }
        Seconds += d; bool use = DebugUse || Input.IsActionPressed(InputActions.Use), pressed = use && !_useWas; _useWas = use; DebugUse = false; Hands(pressed);
        if (_due >= 0f && (_due -= d) < 0f) Strike();
        foreach (var f in Foes) if (Up(f.E)) FoeTick(f, d);
        if (Wave < WaveCount) { if (!Standing.Any() || Wave > 0 && Standing.All(f => f.Loose) && Standing.Count() == 1) _rest -= d; if (_rest <= 0f) { _rest = Constants.DGateRest; Come(); } }
        else if (!Standing.Any()) { Won = true; Live = false; Prompt?.Invoke(""); }
    }
    void Hands(bool pressed)
    {
        string prompt = "";
        if (Flat(Me - PostAt) < 2f)
        {
            if (Ready) { prompt = $"{Remiris.UI.Keys.Bracket(InputActions.Use)} {Here switch { Ground.Lake => StoryDraft.DGateUseLake, Ground.Mountains => StoryDraft.DGateUseMountains, Ground.Plains => StoryDraft.DGateUsePlains, _ => StoryDraft.DGateUseRiver }}"; if (pressed) Use(); }
            else if (Here == Ground.Lake && Wait > 0f) prompt = StoryDraft.DGateWinding;
        }
        Prompt?.Invoke(prompt);
    }
}
