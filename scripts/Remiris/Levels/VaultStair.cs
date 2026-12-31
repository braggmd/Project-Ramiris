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

/// <summary>12/30 [DRAFT - Claude, PROTOTYPE numbers]: the vault stair under the city (quest q_main_sc_3_02, "The vaults"). It was three
/// arena fights at a street sign. Now a round hall with three vault doors, and one key.
///
/// The hall's firm rule is the key's own: EVERY KEY OPENS TWO DOORS. Each vault door shares its lock with a cell in the hall, and the
/// two move as one. There is one key, so one pair can stand open at a time. How a clever player breaks it:
///   shut it behind you   the cell shuts too, with its hunters still inside.
///   shut it on them      let them follow you in, walk out, and turn the key.
///
/// Each vault holds a line of the Field Grammar and a rule of its own (VaultStairRooms.cs):
///   the Veil     six curtains whisper halves of three lines. The flock flies to whatever spoke last, and so does anyone caught there.
///   the Sunscar  a spot of light walks the glass and lights the letters. It burns whoever stands in it.
///   the Mire     the Brinejaws hear feet and the Stiltwings see stillness.
/// Nothing in a vault has to be killed. A pocket place (Story/CampaignVaults.cs). Local axes: the stair is at +z.
/// Numbers: Constants Vault*. Tests: tag vaults.</summary>
public partial class VaultStair : Node3D
{
    public enum Kind { Veil, Sunscar, Mire }
    public const float HallR = 8f, RoomR = 11f, High = 7f, DoorHigh = 3.4f, DoorAtR = 9.4f, RoomAt = 24f;
    public static readonly Vector3 StartAt = new(0f, 0f, 4.2f), StairAt = new(0f, 0f, 6.9f);
    public const string ScholarWho = "Inkward Scholar";

    public sealed class Vault
    {
        public Kind Kind; public Vector3 Dir, CellDir; public bool Open, Read, Called;
        public Node3D Slab, Bars; public CollisionShape3D SlabShape, BarsShape; public StandardMaterial3D Lamp;
        public float Wake; public readonly List<EnemyAI> Pack = new();
        /// <summary>The vault's own keepers.</summary>
        public readonly List<EnemyAI> Keepers = new();
        public Vector3 Centre => Dir * RoomAt;
        public Vector3 DoorAt => Dir * DoorAtR;
    }
    public readonly List<Vault> Vaults = new();
    public Vault this[Kind k] => Vaults[(int)k];
    public Vault OpenNow => Vaults.FirstOrDefault(v => v.Open);
    public int ReadCount => Vaults.Count(v => v.Read);
    public bool Live { get; private set; }
    public bool Gone { get; private set; }
    public float Seconds { get; private set; }
    /// <summary>Times the key shut a door on hunters that were still in their cell, or had followed the player into a vault.</summary>
    public int ShutIn { get; private set; }
    public TokenPiece SealPiece { get; private set; }
    public Node3D Scholar;
    public Func<string, Vector3, string, EnemyAI> SpawnFoe;
    public Action<string> Tell, Prompt;
    /// <summary>A vault's line is read (the campaign plays its talk).</summary>
    public Action<Kind> OnRead;
    public bool DebugUse, DebugBlade, Still;

    PlayerController _p; bool _hooked, _useWas, _bladeWas, _toldPair; float _think;

    public static VaultStair Raise(Node parent, Vector3 at, PlayerController p)
    {
        var r = new VaultStair { Name = "VaultStair", _p = p };
        parent.AddChild(r);
        r.GlobalPosition = at;
        r.Build();
        return r;
    }
    public Vector3 W(Vector3 l) => ToGlobal(l);
    static float Flat(Vector3 v) => new Vector2(v.X, v.Z).Length();
    static Vector3 Ring(float deg, float r) => new(Mathf.Sin(Mathf.DegToRad(deg)) * r, 0f, Mathf.Cos(Mathf.DegToRad(deg)) * r);
    static bool Up(EnemyAI e) => e != null && IsInstanceValid(e) && !e.Health.IsDead;

    // ------------------------------------------------------------------ building
    void Solid(string name, Vector3 size, Vector3 at, float yawDeg, Material m, Node3D on = null)
    {
        var b = new StaticBody3D { Name = name, Position = at, RotationDegrees = new(0f, yawDeg, 0f) }; (on ?? this).AddChild(b);
        b.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
        b.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size, Material = m } });
    }
    static MeshInstance3D Dress(Node3D on, Mesh mesh, Vector3 at, Material m, Vector3 rot = default) { var n = new MeshInstance3D { Mesh = mesh, MaterialOverride = m, Position = at, RotationDegrees = rot }; on.AddChild(n); return n; }
    static StandardMaterial3D Glow(Color c, float e) => new() { AlbedoColor = c, EmissionEnabled = true, Emission = c, EmissionEnergyMultiplier = e };
    Label3D Text(string t, Vector3 at, float yaw, Color c, float px, Node3D on = null) { var l = new Label3D { Text = t, FontSize = 48, PixelSize = px, Modulate = c, DoubleSided = false, Width = 2.9f / px, AutowrapMode = TextServer.AutowrapMode.WordSmart, NoDepthTest = false, Position = at, RotationDegrees = new(0f, yaw, 0f) }; (on ?? this).AddChild(l); return l; }

    /// <summary>A round room: floor, roof, a wall of 24 flat pieces with doorways left out at the given bearings (a lintel over each).</summary>
    void Round(Vector3 c, float r, Material a, Material b, Material floor, params float[] gaps)
    {
        const int N = 24; float w = Mathf.Tau * r / N + 0.5f;
        Dress(this, new CylinderMesh { TopRadius = r + 0.6f, BottomRadius = r + 0.6f, Height = 0.02f, RadialSegments = 48 }, c + Vector3.Up * 0.005f, floor);
        for (int i = 0; i < N; i++)
        {
            float deg = 360f * i / N; bool gap = gaps.Any(g => Mathf.Abs(Mathf.Wrap(g - deg, -180f, 180f)) < 1f);
            float low = gap ? DoorHigh : 0f;
            Solid(gap ? "Lintel" : "Wall", new(w, High - low, 1f), c + Ring(deg, r + 0.5f) + Vector3.Up * (low + High) * 0.5f, deg, i % 2 == 0 ? a : b);
        }
    }

    static StandardMaterial3D _brass;
    static StandardMaterial3D Brass => _brass ??= new StandardMaterial3D { AlbedoColor = new Color("#8A6A3A"), Roughness = 0.45f, Metallic = 0.6f };

    void Build()
    {
        var stone = BreakIn.Rough("#6E675C", "#4C473F"); var dark = BreakIn.Rough("#45403B", "#2E2B29");
        Solid("Ground", new(74f, 1f, 56f), new(0f, -0.5f, -14f), 0f, dark);
        Solid("Roof", new(74f, 0.6f, 56f), new(0f, High + 0.3f, -14f), 0f, dark);
        Round(Vector3.Zero, HallR, stone, dark, stone, 90f, 180f, 270f, 45f, 225f, 315f);
        AddChild(new OmniLight3D { Position = new(0f, 5.8f, 0f), LightColor = new Color("#FFD9A0"), LightEnergy = 2f, OmniRange = 15f });

        // the stair the player came down by, and goes up again
        for (int i = 0; i < 7; i++) Dress(this, new BoxMesh { Size = new(3f, 0.3f + i * 0.3f, 0.32f) }, new(0f, 0.15f + i * 0.15f, 7.25f + i * 0.1f), stone);

        var steps = new StaticBody3D { Name = "Stair", Position = new(0f, 1.05f, 7.6f) }; AddChild(steps); steps.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new(3f, 2.1f, 0.9f) } });   // the camera must not end up inside the treads
        // the plinth the key came from
        Dress(this, new CylinderMesh { TopRadius = 0.45f, BottomRadius = 0.6f, Height = 1f, RadialSegments = 8 }, new(0f, 0.5f, 0f), dark);
        var plinth = new StaticBody3D { Name = "Plinth", Position = Vector3.Up * 0.5f }; AddChild(plinth); plinth.AddChild(new CollisionShape3D { Shape = new CylinderShape3D { Radius = 0.55f, Height = 1f } });
        foreach (float yaw in new[] { 0f, 180f }) Text(StoryDraft.VaultPlaque, new Vector3(0f, 1.5f, 0f), yaw, new Color("#F0E2C0"), 0.0045f);

        foreach (var (kind, deg, cell, tint) in new[] { (Kind.Veil, 270f, 315f, "#B58AF0"), (Kind.Sunscar, 180f, 225f, "#FFC46A"), (Kind.Mire, 90f, 45f, "#7FD0C0") })
        {
            var v = new Vault { Kind = kind, Dir = Ring(deg, 1f), CellDir = Ring(cell, 1f) }; Vaults.Add(v);
            var side = v.Dir.Cross(Vector3.Up).Normalized();
            foreach (float s in new[] { -1f, 1f }) Solid("Passage", new(0.6f, DoorHigh, RoomAt - RoomR - HallR), v.Dir * (HallR + (RoomAt - RoomR - HallR) * 0.5f + 0.1f) + side * s * 1.5f + Vector3.Up * DoorHigh * 0.5f, deg, dark);
            Solid("PassageRoof", new(3.6f, 0.5f, RoomAt - RoomR - HallR), v.Dir * (HallR + (RoomAt - RoomR - HallR) * 0.5f + 0.1f) + Vector3.Up * (DoorHigh + 0.25f), deg, dark);
            v.Lamp = Glow(new Color(tint), 0.9f);
            // the vault's door: a brass slab that goes up into the lintel
            (v.Slab, v.SlabShape) = Leaf("VaultDoor", v.DoorAt, deg, new(2.4f, DoorHigh, 0.35f));
            Dress(v.Slab, new BoxMesh { Size = new(2.4f, DoorHigh, 0.35f) }, Vector3.Zero, Brass);
            foreach (float s in new[] { -1f, 1f }) Dress(v.Slab, new TorusMesh { InnerRadius = 0.42f, OuterRadius = 0.56f, Rings = 28, RingSegments = 8 }, new(0f, 0.2f, s * 0.2f), v.Lamp, new(90f, 0f, 0f));
            Text(StoryDraft.VaultName(kind), v.Dir * (HallR - 0.45f) + Vector3.Up * 4.5f, deg + 180f, new Color(tint), 0.0055f);
            // its cell: the same lamp, so anybody can see which two belong together
            var cs = v.CellDir.Cross(Vector3.Up).Normalized();
            foreach (float s in new[] { -1f, 1f }) Solid("CellSide", new(0.4f, DoorHigh, 3.6f), v.CellDir * (HallR + 2.6f) + cs * s * 1.6f + Vector3.Up * DoorHigh * 0.5f, cell, dark);
            Solid("CellBack", new(3.6f, DoorHigh, 0.5f), v.CellDir * (HallR + 4.4f) + Vector3.Up * DoorHigh * 0.5f, cell, dark);
            Solid("CellRoof", new(3.6f, 0.4f, 4.4f), v.CellDir * (HallR + 2.8f) + Vector3.Up * (DoorHigh + 0.2f), cell, dark);
            (v.Bars, v.BarsShape) = Leaf("CellBars", v.CellDir * (HallR + 0.5f), cell, new(2.5f, DoorHigh, 0.2f));
            for (int i = 0; i < 7; i++) Dress(v.Bars, new CylinderMesh { TopRadius = 0.05f, BottomRadius = 0.05f, Height = DoorHigh, RadialSegments = 6 }, new(-1.05f + i * 0.35f, 0f, 0f), Brass);
            Dress(v.Bars, new BoxMesh { Size = new(2.4f, 0.16f, 0.14f) }, Vector3.Up * 0.3f, Brass);
            Dress(this, new TorusMesh { InnerRadius = 0.3f, OuterRadius = 0.42f, Rings = 24, RingSegments = 8 }, v.CellDir * (HallR - 0.12f) + Vector3.Up * 3.9f, v.Lamp, new(90f, cell, 0f));
        }
        SealPiece = TokenPiece.Lay(this, TokenPiece.Seal, new(0f, 1f, 0f), _p);   // 12/31: the Council locked this stair, and its seal has lain here since
        BuildVeil(); BuildSunscar(); BuildMire();

        Scholar = new Node3D { Name = "ScholarBody", Position = new(-1.6f, 0f, 2.4f), Rotation = new(0f, Mathf.Atan2(-1.5f, -1.6f), 0f) }; Scholar.SetMeta("who", ScholarWho); AddChild(Scholar);
        HumanRig.MakeNpc(Scholar, 1.68f, new HumanRig.Look { Shirt = new Color("#CFC4A8"), Coat = new Color("#3E4A5A"), Pants = new Color("#35322E"), Hair = new Color("#8A8478") });
    }
    (Node3D, CollisionShape3D) Leaf(string name, Vector3 at, float deg, Vector3 size)
    {
        var b = new AnimatableBody3D { Name = name, SyncToPhysics = false, Position = at + Vector3.Up * DoorHigh * 0.5f, RotationDegrees = new(0f, deg, 0f) }; AddChild(b);
        var s = new CollisionShape3D { Shape = new BoxShape3D { Size = size } }; b.AddChild(s);
        return (b, s);
    }

    // ------------------------------------------------------------------ the key
    public void Begin()
    {
        Live = true; Seconds = 0f;
        if (!_hooked && _p?.Caster is { } caster) { _hooked = true; caster.HearCasts(this, OnCast); }
    }
    void OnCast(Polarity pol, float charge, Vector3 end, Vector3 normal, bool hit) { if (IsInstanceValid(this) && Live) Cast(pol, end); }

    /// <summary>A vault read on an earlier visit, or before a defeat: its line is known and nothing in it stirs.</summary>
    public void Known(Kind k) { var v = this[k]; v.Read = true; v.Lamp.EmissionEnergyMultiplier = 0.15f; Quiet(v); }

    public bool Turn(Vault v)
    {
        if (!v.Open)
        {
            if (OpenNow is { } other) { Tell?.Invoke(string.Format(StoryDraft.VaultKeyBusy, StoryDraft.VaultShort(other.Kind))); return false; }
            v.Open = true;
            if (!v.Called && !v.Read)
            {
                v.Called = true; v.Wake = Constants.VaultPackWake;
                if (!Still) for (int i = 0; i < Constants.VaultPack; i++)
                {
                    var e = Foe("thrall_pack", v.CellDir * (HallR + 2f + i % 2 * 1.3f) + v.CellDir.Cross(Vector3.Up).Normalized() * (i - 1) * 0.8f + Vector3.Up * 0.05f, "vaultpack");
                    if (e == null) continue;
                    e.BlowScale = Constants.VaultPackBlow; e.Health.Rescale(e.Health.MaxHealth * Constants.VaultPackHealth); e.Freeze_(true); v.Pack.Add(e);
                }
                if (!Still) Tell?.Invoke(_toldPair ? StoryDraft.VaultPairAgain : StoryDraft.VaultPair);
                _toldPair = true;
            }
            Enter(v);
        }
        else
        {
            if (Bodies().Any(b => Mathf.Abs(b.Dot(v.Dir) - DoorAtR) < 0.75f && Flat(b - v.Dir * b.Dot(v.Dir)) < 1.6f)) { Tell?.Invoke(StoryDraft.VaultBlocked); return false; }
            v.Open = false;
            // a hunter in the doorway of its cell goes back in: the bars are quicker than it is
            var kept = v.Pack.Where(e => Up(e) && (InCell(v, ToLocal(e.GlobalPosition)) || Area(ToLocal(e.GlobalPosition)) == v && Area(Me) != v)).ToList();
            if (kept.Count > 0) { ShutIn++; Tell?.Invoke(StoryDraft.VaultShutIn); }
        }
        v.SlabShape.SetDeferred("disabled", v.Open); v.BarsShape.SetDeferred("disabled", v.Open);
        return true;
    }
    IEnumerable<Vector3> Bodies() { yield return Me; foreach (var e in Vaults.SelectMany(v => v.Pack.Concat(v.Keepers))) if (Up(e)) yield return ToLocal(e.GlobalPosition); }
    Vector3 Me => _p != null && IsInstanceValid(_p) ? ToLocal(_p.GlobalPosition) : Vector3.Zero;

    /// <summary>The vault a point is in (past its door), or null for the hall and the cells.</summary>
    public Vault Area(Vector3 l) => Vaults.FirstOrDefault(v => l.Dot(v.Dir) > DoorAtR && Flat(l - v.Dir * l.Dot(v.Dir)) < RoomR + 0.5f && (l.Dot(v.Dir) > RoomAt - RoomR - 0.5f || Flat(l - v.Dir * l.Dot(v.Dir)) < 1.8f));
    static bool InCell(Vault v, Vector3 l) => l.Dot(v.CellDir) > HallR - 0.2f && Flat(l - v.CellDir * l.Dot(v.CellDir)) < 1.8f;
    /// <summary>Is the player on this vault's own floor?</summary>
    bool OnFloor(Vault v) => Flat(Me - v.Centre) < RoomR + 0.3f;

    EnemyAI Foe(string def, Vector3 local, string tag)
    {
        var e = SpawnFoe != null ? SpawnFoe(def, W(local), tag) : EnemyAI.Spawn(this, def, W(local), 0f, null, tag);
        if (e != null) e.Target = _p;
        return e;
    }
    public IEnumerable<EnemyAI> Foes() => Vaults.SelectMany(v => v.Pack.Concat(v.Keepers)).Where(Up);
    /// <summary>Awake and able to come for the player where they stand.</summary>
    public IEnumerable<EnemyAI> Loose() => Foes().Where(e => !e.FrozenByDirector && !e.HasMeta("calm"));

    void Know(EnemyAI e)
    {
        if (e.Errand != null) e.DropErrand();
        e.RemoveMeta("calm");
        e.Sense.Awareness = 1f; e.Sense.LastKnown = _p.GlobalPosition; e.Sense.HasLastKnown = true; e.Sense.SinceSeen = 0f;
        if (e.State is AiState.Idle or AiState.Patrol or AiState.Suspicious or AiState.GiveUp or AiState.Search) e.Enter(AiState.Chase);
    }
    static void Go(EnemyAI e, Vector3 world, float pace) { e.SetMeta("calm", true); e.ErrandPace = pace; e.RunTo(world); }

    /// <summary>The next point on the way between two places here: everything leads through the hall.</summary>
    public Vector3 Via(Vector3 from, Vector3 to)
    {
        Vault a = Area(from), b = Area(to);
        if (Vaults.FirstOrDefault(v => InCell(v, from) && Area(from) == null) is { } cell && !InCell(cell, to)) return cell.CellDir * (HallR - 1.6f);
        if (a == b) return to;
        if (a != null)
        {
            float t = from.Dot(a.Dir), off = Flat(from - a.Dir * t);
            return t > RoomAt - RoomR + 1.6f && off > 0.7f ? a.Dir * (RoomAt - RoomR + 1.2f) : a.Dir * (HallR - 1.4f);
        }
        float u = from.Dot(b.Dir), o = Flat(from - b.Dir * u);
        return u > HallR - 2.2f && o < 0.8f ? b.Dir * (RoomAt - RoomR + 1.6f) : b.Dir * (HallR - 1.4f);
    }

    public override void _PhysicsProcess(double delta)
    {
        float d = (float)delta;
        foreach (var v in Vaults)
        {
            float to = DoorHigh * (v.Open ? 1.42f : 0.5f);
            v.Slab.Position = v.Slab.Position with { Y = Mathf.MoveToward(v.Slab.Position.Y, to, d * 5f) };
            v.Bars.Position = v.Bars.Position with { Y = Mathf.MoveToward(v.Bars.Position.Y, to, d * 5f) };
        }
        if (_p == null || !IsInstanceValid(_p)) return;
        Looks(d);
        if (!Live || _p.CutsceneLock) return;
        Seconds += d; _think -= d;
        bool think = _think <= 0f; if (think) _think = 0.2f;
        bool use = DebugUse || Input.IsActionPressed(InputActions.Use), pressed = use && !_useWas; _useWas = use;
        bool blade = DebugBlade || _p.BladeInMotion, struck = blade && !_bladeWas; _bladeWas = blade;
        DebugUse = DebugBlade = false;
        foreach (var v in Vaults) PackTick(v, d, think);
        string prompt = "";
        foreach (var v in Vaults)
        {
            if (OnFloor(v) && !v.Read)
            {   // open or shut: a player may turn the key behind them
                switch (v.Kind) { case Kind.Veil: VeilTick(v, d, think); break; case Kind.Sunscar: SunTick(v, d, think, pressed, struck, ref prompt); break; default: MireTick(v, d, think); break; }
            }
            else if (think) foreach (var e in v.Keepers.Where(Up)) if (!e.FrozenByDirector) Go(e, W(v.Centre), 0.6f);   // they keep their own floor
        }
        KeyTick(pressed, ref prompt);
        if (ReadCount == Vaults.Count && Flat(Me - StairAt) < 1.6f) { Gone = true; Live = false; prompt = ""; Dry(); }
        Prompt?.Invoke(prompt);
    }

    void KeyTick(bool pressed, ref string prompt)
    {
        var me = Me;
        var v = Vaults.FirstOrDefault(x => Mathf.Abs(me.Dot(x.Dir) - DoorAtR) < 3f && Flat(me - x.Dir * me.Dot(x.Dir)) < 1.7f);
        if (v == null) return;
        prompt = $"{Remiris.UI.Keys.Bracket(InputActions.Use)} {(v.Open ? StoryDraft.VaultTurnShut : StoryDraft.VaultTurnOpen)}";
        if (pressed) Turn(v);
    }

    void PackTick(Vault v, float d, bool think)
    {
        if (v.Pack.Count == 0) return;
        if (v.Wake > 0f && v.Open && (v.Wake -= d) <= 0f) foreach (var e in v.Pack.Where(Up)) e.Freeze_(false);
        if (!think) return;
        var me = Me; var mine = Area(me);
        foreach (var e in v.Pack.Where(Up))
        {
            if (e.FrozenByDirector) continue;
            var l = ToLocal(e.GlobalPosition); var at = Area(l); bool celled = InCell(v, l) && at == null;
            bool cut = celled && !v.Open || at != mine && (at is { Open: false } || mine is { Open: false });
            if (cut) { Go(e, W(celled ? v.CellDir * (HallR + 2.4f) : at == null ? Vector3.Zero + v.Dir * 3f : at.Centre), 0.5f); continue; }
            if (at == mine && !celled) { Know(e); continue; }
            var next = Via(l, me);
            if (next == me) Know(e); else Go(e, W(next), 1f);
        }
    }

    /// <summary>The line is read: the vault is done with the player, and everything it kept goes still.</summary>
    void Finish(Vault v)
    {
        if (v.Read) return;
        Known(v.Kind);
        Dry();
        OnRead?.Invoke(v.Kind);
    }
    void Quiet(Vault v)
    {
        foreach (var e in v.Keepers.Where(Up)) { e.DropErrand(); e.Freeze_(true); e.Blind = true; e.LinearVelocity = Vector3.Zero; e.SetMeta("calm", true); e.SetMeta("vault_quiet", true); if (_p != null) e.AddCollisionExceptionWith(_p); }
    }
    void Dry() { if (_slowed && _p != null && IsInstanceValid(_p)) _p.HoldSpeedMult = 1f; _slowed = false; }

    /// <summary>Story skip: every line read, the way out open.</summary>
    public void DebugSettle() { foreach (var v in Vaults) Known(v.Kind); Gone = true; Live = false; Dry(); }

    public override void _ExitTree()
    {
        Dry();
        if (_hooked && _p != null && IsInstanceValid(_p) && _p.Caster is { } caster) caster.OnCast -= OnCast;
    }
}
