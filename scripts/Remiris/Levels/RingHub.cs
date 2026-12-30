using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Player;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Levels;

/// <summary>Design audit 12/16, job 8 [DRAFT - Claude]: the Lumen Ring plaza as the Chapter 1 hub, so the hours between
/// story talks have something to play (Jak-style: orbs on routes, a few rare finds, fights that come back, a course).
///   Glint trails: round the Ring floor, up a new stair to the east terrace, and along the terrace tops (climb rewards).
///   Relics: three Ring finds (collectibles.json region lumen_ring): two on terrace tops, one at the end of the roof run.
///   The roof run: the Warrenrow roofs course (data/world/rooftop_runs.json) leaves the east terrace outward.
///   The shrine: a crystal shrine by the dais. Use rests (health back, a rest.* flag for the companion rest talks, a save).
///   Two packs that come back: Cult stragglers at two spots from dusk; beaten, they stay gone until the next evening.
/// The law (mild: the wanted level stops at <see cref="Constants.RingHubLawCap"/>) and the Ring's people are attached by the
/// campaign (Story/CampaignRingHub.cs). The plaza is centred on the origin; every spot here is in plaza space.</summary>
public partial class RingHub : Node3D
{
    public static RingHub Instance { get; private set; }
    public PlayerController P;
    /// <summary>A story talk or fight is on: no pack steps out and the shrine waits.</summary>
    public Func<bool> Busy = () => false;
    /// <summary>The campaign's foe maker (thrall blows land on the player); null spawns a plain foe.</summary>
    public Func<string, Vector3, EnemyAI> SpawnFoe;
    /// <summary>The rest itself (flag, save); the hub heals and posts the line.</summary>
    public Action Rested;
    /// <summary>The prompt line under the HUD (the campaign's Ui.Prompt).</summary>
    public Action<string> Prompt;
    /// <summary>Tests can drive the clock: is it pack time, and which evening is it.</summary>
    public Func<bool> PackTime = () => CityClock.Part is DayPart.Dusk or DayPart.Night;
    public Func<int> Evening = () => CityClock.Hour < 5f ? CityClock.Day - 1 : CityClock.Day;
    /// <summary>Tests: press Use at the shrine this frame.</summary>
    public bool DebugUse;

    public RooftopRun Run { get; private set; }
    public Vector3 ShrineAt { get; private set; }
    public int Rests { get; private set; }
    public int GlintsPlaced { get; private set; }
    public readonly List<RelicPickup> Relics = new();

    public sealed class Pack
    {
        public string Id = ""; public Vector3 At; public string[] Foes = Array.Empty<string>();
        public readonly List<EnemyAI> Live = new();
        public bool Out => Live.Any(e => IsInstanceValid(e) && !e.Health.IsDead);
        public int Beaten;
    }
    public readonly List<Pack> Packs = new();
    float _calm;

    // ---- plaza space: terraces at radius 51.5 are 6 m tall; the east run of them (angles -18..18 deg) has no climb
    public static readonly Vector3 RunStart = new(54.6f, 2f, 0f);      // the outer edge of the east terrace, 4 m below its top
    public static readonly Vector3 ShrineSpot = new(-6.5f, 0f, 8f);    // beside the dais, clear of the speech line
    static readonly (string Id, Vector3 At, string[] Foes)[] PackSpots =
    {
        ("crown_steps", new Vector3(6f, 0.05f, -31f), new[] { "thrall", "thrall", "thrall" }),
        ("dustveil_stalls", new Vector3(-30f, 0.05f, 18f), new[] { "thrall", "thrall", "thrall_pack" }),
    };
    public static readonly string[] RelicIds = { "rl_ring_terrace_west", "rl_ring_terrace_east", "rl_ring_roof_end" };

    public static RingHub Open(Node root, PlayerController p)
    {
        if (Instance != null && IsInstanceValid(Instance)) return Instance;
        var h = new RingHub { Name = "RingHub", P = p };
        root.AddChild(h);
        h.Build();
        return h;
    }

    public override void _EnterTree() => Instance = this;
    public override void _ExitTree()
    {
        if (Instance == this) Instance = null;
        Remiris.Systems.LawDriver.CapLevel = Remiris.Systems.LawDriver.NoCap;   // the mild law is the hub's; it goes with it
        foreach (var pk in Packs) foreach (var e in pk.Live) if (IsInstanceValid(e)) e.QueueFree();
    }

    static StandardMaterial3D _stone, _crystal;

    void Build()
    {
        _stone ??= new StandardMaterial3D { AlbedoColor = new Color("#6E6258"), Roughness = 0.95f };
        _crystal ??= new StandardMaterial3D { AlbedoColor = new Color("#9CD8CF"), EmissionEnabled = true, Emission = new Color("#9CD8CF"), EmissionEnergyMultiplier = 1.6f };
        EastStair();
        RoofRun();
        Trails();
        PlaceRelics();
        Shrine();
        foreach (var (id, at, foes) in PackSpots) Packs.Add(new Pack { Id = id, At = at, Foes = foes, Beaten = Remiris.Story.WorldState.GetInt(BeatenKey(id), -1) });
    }

    static string BeatenKey(string id) => $"hub.pack.{id}.beaten";

    Node3D Box(string name, Vector3 at, Vector3 size, Material mat, bool collide = true)
    {
        var b = new CsgBox3D { Name = name, Size = size, Material = mat, UseCollision = collide };
        AddChild(b);
        b.Position = at;
        return b;
    }

    /// <summary>Four 1.5 m steps up the inside of the east terrace (the mantle steps' rise), at z -5.</summary>
    void EastStair()
    {
        for (int i = 0; i < 4; i++)
        {
            float top = 1.5f * (i + 1);
            Box($"HubStair{i}", new Vector3(47.1f - (3 - i) * 2f, top * 0.5f, -5f), new Vector3(2f, top, 3f), _stone);
        }
        Dress((m, look) => { for (int i = 0; i < 4; i++) look(m, new Vector3(47.1f - (3 - i) * 2f, 0f, -5f), new Vector3(2f, 1.5f * (i + 1), 3f)); }, "HubStair");
    }

    /// <summary>The Ring's stone over plain boxes whose names begin with <paramref name="over"/> (they keep their collision).</summary>
    void Dress(Action<Remiris.Art.Mason, Action<Remiris.Art.Mason, Vector3, Vector3>> build, string over)
    {
        if (!Remiris.Art.BlockLook.OldCity || !Remiris.Art.ProxyArt.On) return;
        foreach (var g in GetChildren().OfType<GeometryInstance3D>().Where(g => g.Name.ToString().StartsWith(over))) Remiris.Art.PlazaDress.Hide(g);
        var m = new Remiris.Art.Mason(960); build(m, Remiris.Art.BlockLook.Step); m.Build(this, 260f).Name = over + "Look";
    }

    /// <summary>The roof run leaves the east terrace outward (+X): its first roof meets the terrace top.</summary>
    void RoofRun()
    {
        Run = RooftopRun.Spawn(this, "warrenrow_roofs", Vector3.Zero, P);
        if (Run == null) return;
        Run.GlobalPosition = GlobalPosition + RunStart;
        Run.Rotation = new Vector3(0f, Mathf.Pi * 0.5f, 0f);   // course +Z runs along world +X
        AddChild(new Label3D { Name = "RunSign", Text = Run.Data.Name, Position = new Vector3(50f, 8.2f, 0f), Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, FontSize = 64, PixelSize = 0.006f, OutlineSize = 10, Modulate = new Color("#F2DDA4") });
    }

    void Trails()
    {
        int n = 0;
        void T(Vector3 a, Vector3 b, int count) { Glint.Trail(this, $"ring_hub_t{n++}", a, b, count); GlintsPlaced += count; }
        // angles are atan2(z, x) in degrees; the district gates sit at -90 Crown, -30 Warrenrow, 25 Veinworks, 90 Processional,
        // 150 Dustveil, -160 Citadel, and the terraces run unbroken between them
        // the Ring floor: four arcs between the gates, each walked as two chords
        foreach (var (from, to) in new[] { (-80f, -40f), (-20f, 15f), (35f, 80f), (100f, 140f) })
            for (int k = 0; k < 2; k++) T(Ring(from + (to - from) * k * 0.5f, 33f), Ring(from + (to - from) * (k + 1) * 0.5f, 33f), 5);
        T(new Vector3(36f, 0f, -5f), new Vector3(39.6f, 0f, -5f), 3);                  // to the new stair's foot
        T(new Vector3(48.6f, 6.2f, -5f), new Vector3(53.8f, 6.2f, -3f), 4);            // on the terrace top: the way to the roof run
        T(Ring(-14f, 51.5f, 6.2f), Ring(12f, 51.5f, 6.2f), 5);                          // the east terrace tops
        T(Ring(-45f, 51.5f, 6.2f), Ring(-76f, 51.5f, 6.2f), 8);                         // north-east terraces (up the mantle steps)
        T(Ring(-104f, 51.5f, 6.2f), Ring(-142f, 51.5f, 6.2f), 8);                       // north-west terraces (up the mantle steps)
        T(Ring(38f, 51.5f, 6.2f), Ring(76f, 51.5f, 6.2f), 6);                           // south-east terraces
    }

    void PlaceRelics()
    {
        var spots = new[] { Ring(-135f, 51.5f, 6.5f), Ring(-70f, 51.5f, 6.5f), RunStart + new Vector3(70f, 7.6f, 0f) };
        for (int i = 0; i < RelicIds.Length; i++)
        {
            if (Remiris.Systems.Collectibles.GetRelic(RelicIds[i]) == null) continue;
            var r = new RelicPickup { Name = "Relic_" + RelicIds[i], Id = RelicIds[i] };
            AddChild(r);
            r.Position = spots[i];
            Relics.Add(r);
        }
    }

    void Shrine()
    {
        ShrineAt = ShrineSpot;
        Box("ShrineBase", ShrineSpot + new Vector3(0f, 0.3f, 0f), new Vector3(1.6f, 0.6f, 1.6f), _stone);
        var c = new MeshInstance3D { Name = "ShrineCrystal", Mesh = new PrismMesh { Size = new Vector3(0.6f, 1.5f, 0.6f) }, MaterialOverride = _crystal, Position = ShrineSpot + new Vector3(0f, 1.35f, 0f) };
        AddChild(c);
        if (Remiris.Art.BlockLook.OldCity && Remiris.Art.ProxyArt.On) { c.Visible = false; if (GetNodeOrNull<GeometryInstance3D>("ShrineBase") is { } old) Remiris.Art.PlazaDress.Hide(old); var m = new Remiris.Art.Mason(961); Remiris.Art.BlockLook.Shrine(m, ShrineSpot); m.Build(this, 260f).Name = "ShrineLook"; }
        AddChild(new OmniLight3D { Name = "ShrineLight", Position = ShrineSpot + new Vector3(0f, 1.6f, 0f), LightColor = new Color("#9CD8CF"), LightEnergy = 0.9f, OmniRange = 6f });
    }

    public override void _Process(double delta) => Tick((float)delta);

    bool _prompted;
    /// <summary>One frame of the hub (tests call it).</summary>
    public void Tick(float d)
    {
        if (P == null || !IsInstanceValid(P)) return;
        bool busy = Busy();
        // the shrine
        bool near = !busy && Flat(P.GlobalPosition - (GlobalPosition + ShrineAt)) <= Constants.RingHubShrineReach;
        if (near != _prompted) { _prompted = near; Prompt?.Invoke(near ? $"{Remiris.UI.Keys.Bracket(InputActions.Use)} Rest at the shrine" : ""); }
        if (near && (DebugUse || Input.IsActionJustPressed(InputActions.Use))) RestHere();
        DebugUse = false;
        // the packs: out from the evening, gone at dawn, back the next evening once beaten
        int evening = Evening();
        // 12/16 route run: a pack must never wander into a story fight or a talk (the fight bot met hub thralls in the
        // raided road). While the story is busy the packs step back over the walls, and they wait a while after it.
        _calm = busy ? Constants.RingHubPackCalmSeconds : Mathf.Max(0f, _calm - d);
        foreach (var pk in Packs)
        {
            pk.Live.RemoveAll(e => !IsInstanceValid(e));
            if (busy && pk.Live.Count > 0 && pk.Live.Any(e => !e.Health.IsDead))
            {
                foreach (var e in pk.Live) if (IsInstanceValid(e)) e.QueueFree();
                pk.Live.Clear();
                continue;
            }
            if (pk.Live.Count > 0 && pk.Live.All(e => e.Health.IsDead))
            {
                pk.Beaten = evening; Remiris.Story.WorldState.Set(BeatenKey(pk.Id), evening);
                pk.Live.Clear();
                continue;
            }
            if (!PackTime())
            {   // dawn: whoever is left slinks back over the walls
                foreach (var e in pk.Live) if (IsInstanceValid(e) && !e.Health.IsDead && Flat(e.GlobalPosition - P.GlobalPosition) > 20f) e.QueueFree();
                continue;
            }
            if (pk.Live.Count == 0 && pk.Beaten != evening && !busy && _calm <= 0f && Flat(GlobalPosition + pk.At - P.GlobalPosition) > Constants.RingHubPackPopIn) StepOut(pk);
        }
    }

    void StepOut(Pack pk)
    {
        for (int i = 0; i < pk.Foes.Length; i++)
        {
            float a = Mathf.Tau * i / pk.Foes.Length;
            var at = GlobalPosition + pk.At + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 2.5f;
            var e = SpawnFoe != null ? SpawnFoe(pk.Foes[i], at) : EnemyAI.Spawn(GetParent(), pk.Foes[i], at, a, tag: "hub");
            if (e != null) pk.Live.Add(e);
        }
    }

    public void RestHere()
    {
        Rests++;
        P.Health.Heal(P.Health.MaxHealth);
        Rested?.Invoke();
        P.Post(Remiris.Story.StoryDraft.Get("hub.shrine_rest").Body);
    }

    /// <summary>Tests: a pack steps out now, whatever the hour.</summary>
    public void DebugStepOut(int i) { if (i >= 0 && i < Packs.Count && Packs[i].Live.Count == 0) StepOut(Packs[i]); }

    static float Flat(Vector3 v) => new Vector2(v.X, v.Z).Length();
    /// <summary>A plaza spot by its angle (atan2(z, x), degrees), radius and height.</summary>
    static Vector3 Ring(float deg, float r, float y = 0f) => new(Mathf.Cos(Mathf.DegToRad(deg)) * r, y, Mathf.Sin(Mathf.DegToRad(deg)) * r);
}
