using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Player;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Levels;

/// <summary>v9.0 M5: shared base for the open-scale labyrinths' puzzle pieces (Volt, Aqua, Thrum), from each
/// block-out's objects and notes. A power reaches a piece through the player's caster (PolarityCaster.OnCast: the
/// element and where the cast ended), so any real cast works; tests call Hit(polarity, point) directly. "Held" casts
/// (hum back, hold a break, hold the tide) count while casts of that power keep landing within HoldWindow seconds.
/// Touch pieces (the source of each power) work by walking up. Use pieces read the Use button.
/// Puzzle states are written with Level.SetState("&lt;object id&gt;.&lt;state&gt;"), so doors whose opensWhen names them open.
/// The Keepers' own fights (Linesman switches, Drowned Mercy sores, Bellwright bells) are the game thread's.</summary>
public abstract partial class SiteKit : Node3D
{
    public Blockout Level;
    protected PlayerController P => Level?.Player;
    public sealed class Piece
    {
        public string Id = "", Kind = "", Room = "";
        public Vector3 At;
        public float Reach = 2f;
        /// <summary>A piece that wants the power held on it: the button kept down counts, not only casts let go.</summary>
        public bool Held;
        public Action<Polarity, Vector3> OnHit;
        public Node3D Node;
    }
    public readonly List<Piece> Pieces = new();
    public readonly List<string> Log = new();
    readonly Dictionary<Polarity, float> _lastCast = new();
    bool _useWas;
    protected bool UsePressed { get; private set; }
    protected bool UseHeld { get; private set; }
    /// <summary>Tests: the player's feet when there is no player.</summary>
    public Vector3? Feet;
    protected Vector3 PlayerAt => Feet ?? (P != null && IsInstanceValid(P) ? P.GlobalPosition : new Vector3(1e6f, 1e6f, 1e6f));
    protected static readonly StandardMaterial3D Copper = Mat("#B8733A", 0.2f), Lit = Mat("#FFE08A", 1.2f), Water = Mat("#4A8A96", 0f, 0.55f),
        Sludge = Mat("#1C1822"), Coral = Mat("#D9A08A"), Bark = Mat("#4A3A2A"), Glow = Mat("#BFE8FF", 1f, 0.5f), Dead = Mat("#5A5A60");

    public static StandardMaterial3D Mat(string hex, float emit = 0f, float alpha = 1f)
    {
        var m = new StandardMaterial3D { AlbedoColor = new Color(hex) { A = alpha }, Roughness = 0.7f };
        if (alpha < 1f) m.Transparency = BaseMaterial3D.TransparencyEnum.Alpha;
        if (emit > 0f) { m.EmissionEnabled = true; m.Emission = new Color(hex); m.EmissionEnergyMultiplier = emit; }
        return m;
    }

    public static T Attach<T>(Blockout b) where T : SiteKit, new()
    {
        var k = new T { Name = typeof(T).Name, Level = b };
        b.AddChild(k);
        return k;
    }

    protected BlockoutData.Room Room(string id) => Level.Data.RoomById(id);
    protected Vector3 At(string room, Vector3 local) => Level.World(Room(room), local);
    protected BlockoutData.Obj Obj(string id) => Level.Data.AllRooms.SelectMany(r => r.Objects).FirstOrDefault(o => o.Id == id);
    protected Vector3 ObjAt(string id, Vector3 offset = default)
    {
        var r = Level.Data.AllRooms.FirstOrDefault(x => x.Objects.Any(o => o.Id == id));
        return r == null ? GlobalPosition : Level.World(r, r.Objects.First(o => o.Id == id).Pos + offset);
    }

    protected Piece Add(string id, string kind, Vector3 world, float reach, Action<Polarity, Vector3> onHit, Node3D node = null)
    {
        var p = new Piece { Id = id, Kind = kind, At = world, Reach = reach, OnHit = onHit, Node = node };
        Pieces.Add(p);
        return p;
    }

    protected CsgBox3D Block(string name, Vector3 world, Vector3 size, Material mat, bool collide = true)
    {
        var b = new CsgBox3D { Name = name, Size = size, Material = mat, UseCollision = collide };
        AddChild(b);
        b.GlobalPosition = world + Vector3.Up * size.Y * 0.5f;
        return b;
    }

    /// <summary>What the player is after here, for the objective line ("" = the campaign's own words).</summary>
    public virtual string Goal => "";

    protected void Say(string line) { Log.Add(line); P?.Post(line); }

    /// <summary>A cast of this power ended here (the caster hook; tests call it).</summary>
    public void Hit(Polarity power, Vector3 world)
    {
        _lastCast[power] = 0f;
        foreach (var p in Pieces.ToList())
            if (p.OnHit != null && (p.At with { Y = 0 }).DistanceTo(world with { Y = 0 }) <= p.Reach && Mathf.Abs(p.At.Y - world.Y) < p.Reach + 4f)
                p.OnHit(power, world);
    }

    /// <summary>The player keeps a Dawnlight or Draw button down, aimed here.</summary>
    public void HeldOn(Polarity power, Vector3 world)
    {
        foreach (var p in Pieces.ToList())
            if (p.Held && p.OnHit != null && (p.At with { Y = 0 }).DistanceTo(world with { Y = 0 }) <= p.Reach && Mathf.Abs(p.At.Y - world.Y) < p.Reach + 4f) p.OnHit(power, world);
    }

    /// <summary>True while casts of this power keep landing (a held cast).</summary>
    public bool Holding(Polarity power) => _lastCast.TryGetValue(power, out var t) && t <= LevelTuning.HoldWindow;

    public override void _Ready()
    {
        var caster = P != null && IsInstanceValid(P) ? P.FindChildren("*", "", true, false).OfType<Remiris.Field.PolarityCaster>().FirstOrDefault() : null;
        caster?.HearCasts(this, (pol, _, end, _, _) => Hit(pol, end));
        caster?.HearHolds(this, HeldOn);
        Build();
    }

    protected abstract void Build();
    protected abstract void Tick(float d);

    public override void _PhysicsProcess(double delta)
    {
        bool use = InputMap.HasAction(InputActions.Use) && Input.IsActionPressed(InputActions.Use)
                   || Remiris.Coop.CoopWorld.OtherSeatUse(GetTree());   // v9 co-op: either player works a piece
        HookSeatCasts();
        Step((float)delta * Remiris.Core.AccessOptions.PuzzleTimeScale, use);   // 12/04: the puzzle timing assist
    }

    /// <summary>One step (tests drive it with their own Use state).</summary>
    public void Step(float d, bool use = false)
    {
        UsePressed = use && !_useWas; UseHeld = use; _useWas = use;
        foreach (var k in _lastCast.Keys.ToList()) _lastCast[k] += d;
        Tick(d);
    }

    protected bool Near(Vector3 world, float reach)
    {   // 12/16 soak: a plain loop (the lambda's captured state was made on every call, hundreds a frame)
        if (NearOne(PlayerAt, world, reach)) return true;
        if (Feet != null || !IsInsideTree() || !Remiris.Coop.CoopWorld.TwoIn(GetTree())) return false;
        foreach (var s in Remiris.Coop.PlayableRoster.View(GetTree()))
            if (!s.IsSeat1 && NearOne(s.GlobalPosition, world, reach)) return true;
        return false;
    }
    static bool NearOne(Vector3 at, Vector3 world, float reach) => (at with { Y = 0 }).DistanceTo(world with { Y = 0 }) <= reach && Mathf.Abs(at.Y - world.Y) < 3f;

    // v9 co-op: player 2's casts hit the puzzle pieces too (seat 1's caster is hooked in _Ready)
    readonly HashSet<Remiris.Field.PolarityCaster> _seatCasters = new();
    public int SeatCastersHooked => _seatCasters.Count;
    void HookSeatCasts()
    {
        if (!IsInsideTree()) return;
        foreach (var s in Remiris.Coop.PlayableRoster.Players(GetTree()))
        {
            if (s == P || s.Caster == null || !_seatCasters.Add(s.Caster)) continue;
            s.Caster.HearCasts(this, (pol, _, end, _, _) => { if (IsInstanceValid(this)) Hit(pol, end); }); s.Caster.HearHolds(this, HeldOn);
        }
    }

    /// <summary>Walk up to a power's source: it jumps to the hands (sets power.&lt;name&gt;) once.</summary>
    protected void Source(string objId, string power, string line)
    {
        var at = ObjAt(objId);
        if (Level.ToLocal(at) is var low && low.Y < 0f && Room(Level.Data.AllRooms.First(r => r.Objects.Any(o => o.Id == objId)).Id) is { } site && low.Y < site.At.Y) at = Level.ToGlobal(low with { Y = site.At.Y });   // 12/31: the Shallows' source lies three metres down in a pool the level never dug, a hair out of reach for good
        Add(objId, "source", at, 3f, null);
        _sources.Add((at, power, line));
    }
    readonly List<(Vector3 at, string power, string line)> _sources = new();
    protected void TickSources()
    {
        foreach (var (at, power, line) in _sources)
            if (!StoryFlags.Has(power) && Near(at, LevelTuning.SourceReach)) { StoryFlags.Set(power); Say(line); }
    }
}

// ============================================================================ Volt
/// <summary>Stormheart (volt_blockout.json): the pylon source and charge arch, the copper wire with its break, the order
/// board, the wet floor, the storm gallery's strikes and the long circuit.</summary>
public partial class VoltKit : SiteKit
{
    public bool WireLive { get; private set; }
    public int IceFails { get; private set; }
    public readonly List<bool> Board = new();
    public int BoardResets { get; private set; }
    public int[] Order = { 3, 1, 4, 2, 5 };
    public int Shocked { get; private set; }
    public bool PlayerShocked { get; private set; }
    public readonly Dictionary<int, float> FrozenPools = new();
    public readonly bool[] RidgeSwitches = new bool[3];
    public int Strike { get; private set; } = -1;
    public float BeatT { get; private set; }
    public int StrikesTaken { get; private set; }
    public int CircuitAt { get; private set; }      // breaks passed (0..3)
    public float CircuitHeld { get; private set; }
    public float WetBridge { get; private set; }
    public int CircuitDrops { get; private set; }
    float _wireT = -1f;
    readonly List<Vector3> _pools = new(), _strikeSpots = new(), _ridge = new(), _breaks = new();
    float _poolR = 4f;
    CsgBox3D _bridge;

    bool _wireCut;
    int _poolsFrozen;

    protected override void Build()
    {
        MakeBeats();
        Source("v1_pylon", "power.volt", "The dead pylon wakes under your hand. Volt jumps to your hands.");
        Add("v1_pylon_cast", "pylon", ObjAt("v1_pylon"), 3f, (pol, _) => { if (pol == Polarity.Electrostatic && !Level.States.Contains("v1_pylon.charged")) { Level.SetState("v1_pylon.charged"); Say("The pylon hums. The copper arch opens."); } });
        // r2: the wire, its break, the switch and the bridge over the crevasse
        if (Obj("v2_wire") is { } wire && wire.To is Vector3 wto)
        {
            var a = ObjAt("v2_wire"); var b = Level.World(Room("volt_r2"), wto);
            for (int i = 0; i <= 8; i++)
            {
                Add($"v2_wire_{i}", "wire", a.Lerp(b, i / 8f), 2f, (pol, _) => WireHit(pol));
                Remiris.World.ElementWorld.Paint(a.Lerp(b, i / 8f) + Vector3.Up * 0.02f, new Vector2(1f, 1f), Remiris.World.Surface.Metal);   // copper carries
            }
        }
        var gap = ObjAt("v2_break");
        Add("v2_break", "conductor_gap", gap, 1.6f, (pol, _) => { if (pol == Polarity.Kinetic) { IceFails++; Say("The ice holds the gap, but the charge stops at it. Ice doesn't carry."); } else WireHit(pol); });
        _bridge = Block("V2Bridge", ObjAt("v2_bridge") + Vector3.Down * 0.5f, new Vector3(3f, 0.5f, 8f), Copper, false);
        _bridge.Visible = false;
        // r3: five switches on a board, 3 m apart, order from the plaque
        if (Obj("v3_board") is { } board)
        {
            int n = (int)board.Num("count", 5f);
            var ord = board.Str("order").Split(',', StringSplitOptions.RemoveEmptyEntries).Select(s => int.TryParse(s.Trim(), out var v) ? v : 0).Where(v => v > 0).ToArray();
            if (ord.Length == n) Order = ord;
            for (int i = 0; i < n; i++)
            {
                int k = i + 1;
                var at = ObjAt("v3_board", new Vector3((i - (n - 1) * 0.5f) * 3f, 0, 0));
                var post = Block($"V3Switch{k}", at, new Vector3(0.5f, 1.2f, 0.5f), Copper);
                Board.Add(false);
                Add($"v3_switch_{k}", "switch", at, 1.4f, (pol, _) => { if (pol == Polarity.Electrostatic) Throw(k); });
            }
        }
        if (Obj("v3_plaque") is { } plaque)
        {
            var l = new Label3D { Text = plaque.Str("text"), FontSize = 32, PixelSize = 0.005f, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled };
            AddChild(l); l.GlobalPosition = ObjAt("v3_plaque") + Vector3.Up * 1.4f;
        }
        // r4: the pools
        if (Obj("v4_pools") is { } pools)
        {
            int n = (int)pools.Num("count", 5f); _poolR = pools.Num("radius", 4f);
            for (int i = 0; i < n; i++)
            {
                var at = ObjAt("v4_pools", new Vector3((i - (n - 1) * 0.5f) * (_poolR * 2.4f + 1f), 0, 0));
                _pools.Add(at);
                // world chemistry: the pool is real water (Volt shocks what stands in it, Hoarfrost freezes it)
                Remiris.World.ElementWorld.Paint(at + Vector3.Up * 0.02f, new Vector2(_poolR * 1.4f, _poolR * 1.4f), Remiris.World.Surface.Water);
                int idx = i;
                Add($"v4_pool_{i}", "water_pool", at, _poolR, (pol, _) => PoolHit(idx, pol));
            }
        }
        // r5: the storm gallery. Eight strike spots along the ridge and three switches away from them (the lightning's rule: VoltLines.cs)
        if (Room("volt_r5") is { } r5)
        {
            int spots = (int)(Obj("v5_strikes")?.Num("spots", 8f) ?? 8f);
            for (int i = 0; i < spots; i++) _strikeSpots.Add(Level.World(r5, new Vector3(i % 2 == 0 ? -3f : 3f, 0, -r5.Radius * 0.8f + i * (r5.Radius * 1.6f / (spots - 1)))));
            foreach (var i in new[] { 1, 4, 6 })
            {
                var at = _strikeSpots[i] + Vector3.Right * (i % 2 == 0 ? 6f : -6f);   // 12/30: across the ridge from the beat's own spots: a bolt has to be brought here
                _ridge.Add(at);
                int k = _ridge.Count - 1;
                Block($"V5Switch{k}", at, new Vector3(0.5f, 1.2f, 0.5f), Copper);
                Add($"v5_switch_{k}", "switch", at, 1.4f, (pol, _) => { if (pol == Polarity.Electrostatic) ChargeRidge(k, false); });
            }
        }
        // r6: the long circuit. Six pylons round the hill, a break after every second one
        if (Room("volt_r6") is { } r6)
        {
            float rr = r6.Radius * 0.6f;
            for (int i = 0; i < 6; i++)
            {
                var at = Level.World(r6, new Vector3(Mathf.Sin(i * Mathf.Tau / 6) * rr, 0, Mathf.Cos(i * Mathf.Tau / 6) * rr));
                Block($"V6Pylon{i}", at, new Vector3(0.6f, 4f, 0.6f), Copper);
                if (i % 2 == 1)
                {
                    var next = Level.World(r6, new Vector3(Mathf.Sin((i + 0.5f) * Mathf.Tau / 6) * rr, 0, Mathf.Cos((i + 0.5f) * Mathf.Tau / 6) * rr));
                    _breaks.Add(next);
                    Block($"V6Break{_breaks.Count - 1}", next, new Vector3(1.4f, 0.05f, 1.4f), Glow, false);
                }
            }
            for (int i = 0; i < _breaks.Count; i++)
            {
                int k = i;
                Add($"v6_break_{i}", "circuit_break", _breaks[i], 1.6f, (pol, _) => { if (pol == Polarity.Aqua && k == CircuitAt) WetBridge = LevelTuning.WetBridgeSeconds; });
            }
        }
        BuildLines();
        DressArt();   // 12/10 grounded look (VoltArt.cs)
    }

    void WireHit(Polarity pol)
    {
        if (pol != Polarity.Electrostatic || WireLive || _wireT >= 0f) return;
        // the break carries only while the player stands in it, casting
        if (!Near(ObjAt("v2_break"), 1.6f)) { _wireCut = true; Say("The charge runs down the wire and stops at the break."); return; }
        _wireT = 0f;
    }

    public void Throw(int k)
    {
        int done = Board.Count(b => b);
        if (done >= Order.Length || Board[k - 1]) return;
        if (Order[done] == k)
        {
            Board[k - 1] = true;
            if (Board.All(b => b)) { Level.SetState("v3_board.done"); Say("The board locks. The way on opens."); }
        }
        else
        {
            for (int i = 0; i < Board.Count; i++) Board[i] = false;
            BoardResets++; Say("Crack. All five switches drop.");
        }
    }

    void PoolHit(int i, Polarity pol)
    {
        if (pol == Polarity.Kinetic) { FrozenPools[i] = LevelTuning.PoolFreezeSeconds; _poolsFrozen++; Say("The pool freezes over. It won't carry now."); return; }
        if (pol != Polarity.Electrostatic || FrozenPools.ContainsKey(i)) return;
        var c = _pools[i];
        foreach (var e in GetTree().GetNodesInGroup("enemy").OfType<EnemyAI>())
            if (IsInstanceValid(e) && (e.GlobalPosition with { Y = 0 }).DistanceTo(c with { Y = 0 }) <= _poolR)
            {
                Remiris.World.StatusHost.FindOn(e)?.Apply(Remiris.World.StatusIds.Stunned);
                Shocked++;
            }
        if ((PlayerAt with { Y = 0 }).DistanceTo(c with { Y = 0 }) <= _poolR) { PlayerShocked = true; Say("The shock runs through the water, and through you."); }
    }

    /// <summary>The sky's charge stays. One from the hand runs out after a few seconds.</summary>
    public void ChargeRidge(int k, bool sky)
    {
        if (RidgeSwitches[k] && !sky) { if (_ridgeLeft[k] < 1e6f) _ridgeLeft[k] = Constants.VoltHandCharge; return; }
        if (RidgeSwitches[k] && _ridgeLeft[k] > 1e6f) return;
        RidgeSwitches[k] = true; _ridgeLeft[k] = sky ? float.MaxValue : Constants.VoltHandCharge;
        if (!RidgeSwitches.All(x => x)) Say(sky ? "The bolt fills the switch, and it stays full." : "The switch takes your charge, but it is leaking away already. The sky's would stay.");
        if (RidgeSwitches.All(x => x)) { Level.SetState("v5_switches.done"); Say("The third switch catches. The ridge gate grinds open."); }
    }

    protected override void Tick(float d)
    {
        TickSources();
        StoryTick();
        // the wire runs to the switch in 1 s
        if (_wireT >= 0f && !WireLive)
        {
            _wireT += d;
            if (_wireT >= LevelTuning.WireSeconds)
            {
                WireLive = true; _bridge.Visible = true; _bridge.UseCollision = true;
                Level.SetState("v2_switch.closed"); Say("The far switch snaps shut. A copper bridge rises over the crevasse.");
            }
        }
        foreach (var k in FrozenPools.Keys.ToList()) { FrozenPools[k] -= d; if (FrozenPools[k] <= 0f) FrozenPools.Remove(k); }
        StormTick(d);
        LinesTick(d);
        // the long circuit: hold each break for 4 s (casting Volt, or an Aqua wet bridge for 6 s); leaving early drops it
        if (_breaks.Count > 0 && CircuitAt < _breaks.Count)
        {
            if (WetBridge > 0f) WetBridge -= d;
            bool inBreak = Near(_breaks[CircuitAt], 1.6f);
            bool holding = WetBridge > 0f || inBreak && Holding(Polarity.Electrostatic);
            if (holding)
            {
                CircuitHeld += d;
                float need = Obj("v6_circuit")?.Num("holdSeconds", 4f) ?? 4f;
                if (CircuitHeld >= need)
                {
                    CircuitAt++; CircuitHeld = 0f; WetBridge = 0f;
                    if (CircuitAt == _breaks.Count) { Level.SetState("v6_circuit.done"); Say("The circuit closes all the way round the hill."); }
                }
            }
            else if (CircuitHeld > 0f || CircuitAt > 0)
            {
                if (CircuitHeld > 0f) { CircuitDrops++; Say("The chain drops back to the start."); CircuitAt = 0; }
                CircuitHeld = 0f;
            }
        }
    }
}

// ============================================================================ Aqua
/// <summary>The Azure Shallows (aqua_blockout.json): the crab source, the two halls, the wounded door, the sludge channel,
/// the wounded hall's count, the tide gate, and the slow 4-minute tide over the whole flat.</summary>
public partial class AquaKit : SiteKit
{
    public bool CrabHealed { get; private set; }
    public enum HallStep { Flooded, Lowered, LeverPulled, Raised }
    public HallStep Halls { get; private set; } = HallStep.Flooded;
    public float FaceHeal { get; private set; }
    public readonly List<float> Segments = new();   // cleanse progress per segment (>= 1 cleansed)
    public int Carried { get; private set; }
    public int Wounded { get; private set; } = -1;
    public float WaveOpen { get; private set; }
    public string WaveHow { get; private set; } = "";
    public float TideT { get; set; }
    public float TideLevel { get; private set; }
    public int SoresHealed { get; private set; }
    float _frostAt = -99f, _aquaAt = -99f, _clock;
    MeshInstance3D _hallWater;
    CsgBox3D _wave, _face;
    readonly List<CsgBox3D> _segBlocks = new();
    readonly List<Vector3> _segAt = new();
    readonly List<Node3D> _woundedMarks = new();
    MeshInstance3D _tide;
    readonly Vector3 _channelDir = Vector3.Back;
    static readonly StandardMaterial3D HeldWater = Mat("#4A8A96", 0f, 0.15f);

    protected override void Build()
    {
        Source("a1_crab", "power.aqua", "You reach the glowing thing at the bottom. Aqua runs into your hands.");
        Add("a1_crab_heal", "heal", ObjAt("a1_crab"), 4f, (pol, _) => { if (Heals(pol) && !CrabHealed) { CrabHealed = true; Level.SetState("a1_crab.healed"); Say("It climbs out of the pool. The coral ahead parts."); } });
        // r2: hall A (left, flooded) and hall B (right, dry); the lever on A's floor; the exit high in A
        if (Room("aqua_r2") is { } r2)
        {
            var a = Level.World(r2, new Vector3(-10f, 0, 0));
            _hallWater = new MeshInstance3D { Name = "HallAWater", Mesh = new BoxMesh { Size = new Vector3(14f, 1f, 24f) }, MaterialOverride = Water };
            AddChild(_hallWater);
            SetHallWater(LevelTuning.HallFlooded);
            Block("HallALever", Level.World(r2, new Vector3(-10f, 0, 6f)), new Vector3(0.3f, 1.1f, 0.3f), Copper);
            Block("HallAHighExit", Level.World(r2, new Vector3(-10f, LevelTuning.HallFlooded - 0.5f, 12.75f)), new Vector3(4f, 0.4f, 1.5f), Coral);   // 12/31: in the reef itself, the way over
            Add("a2_hall_a", "water_level", a, 8f, (pol, _) => { if (pol == Polarity.Aqua) Pump(); });
        }
        // r3: the wounded door heals open; hitting it does nothing
        _face = Block("A3Face", ObjAt("a3_face", new Vector3(0, -2f, 0)), new Vector3(4f, 4f, 0.6f), Coral);
        Add("a3_face", "heal_target", ObjAt("a3_face"), 3f, (pol, _) =>
        {
            if (!Heals(pol)) return;
            // world chemistry pass: the face will not close while the sludge basins at its feet are fouled
            if (FaceBasinsFouled) { if (!_faceWarned) { _faceWarned = true; Say("The face weeps black. The basins at its feet are fouled."); } return; }
            FaceHeal += LevelTuning.HealPerCast;
        });
        // r4: the sludge channel, six segments along +z through the site
        if (Room("aqua_r4") is { } r4 && Obj("a4_sludge") is { } sl)
        {
            int n = (int)sl.Num("segments", 6f);
            float len = r4.Radius * 1.6f / n;
            for (int i = 0; i < n; i++)
            {
                var at = Level.World(r4, new Vector3(0, 0, -r4.Radius * 0.8f + len * (i + 0.5f)));
                _segAt.Add(at);
                _segBlocks.Add(Block($"A4Sludge{i}", at, new Vector3(4f, 1.2f, len - 0.4f), Sludge));
                Segments.Add(0f);
                int k = i;
                Add($"a4_seg_{i}", "sludge_block", at, len * 0.6f, (pol, _) => { if (pol == Polarity.Aqua && Segments[k] < 1f) Segments[k] += LevelTuning.HealPerCast / (sl.Num("cleanseSeconds", 3f)); });
            }
        }
        // r6: the tide gate, a standing wave across the gap
        if (Room("aqua_r6") is { } r6)
        {
            float w = Obj("a6_wave")?.Num("width", 25f) ?? 25f;
            _wave = Block("A6Wave", Level.World(r6, Vector3.Zero), new Vector3(w, 3f, 2f), Water);
            Add("a6_wave", "tide_push", Level.World(r6, Vector3.Zero), w * 0.5f, (pol, _) =>
            {
                if (pol == Polarity.Aqua) _aquaAt = _clock;
                if (pol == Polarity.Kinetic) _frostAt = _clock;
                if (Mathf.Abs(_aquaAt - _frostAt) <= LevelTuning.ComboWindow) { WaveOpen = LevelTuning.ArchSeconds; WaveHow = "arch"; Say("Held and frozen: an arch of ice over the gap."); }
                else if (pol == Polarity.Kinetic) { WaveOpen = Mathf.Max(WaveOpen, LevelTuning.WaveFreezeSeconds); WaveHow = "frozen"; }
            });
        }
        // the keeper's sores
        foreach (var o in Level.Data.Keeper?.Objects.Where(o => o.Kind == "heal_target") ?? Enumerable.Empty<BlockoutData.Obj>())
            for (int i = 0; i < (int)o.Num("count", 1f); i++)
            {
                int k = i;
                var at = Level.World(Level.Data.Keeper, new Vector3(Mathf.Sin(i * Mathf.Tau / 5f) * 3f, 2f, Mathf.Cos(i * Mathf.Tau / 5f) * 3f));
                bool healed = false;
                void Heal() { if (healed) return; healed = true; SoresHealed++; if (SoresHealed == 5) { StoryFlags.Set("labyrinth.aqua.mercy_cleansed"); Say("The Drowned Mercy sinks, and rests."); } }
                _soreHeal.Add(Heal);
                // world chemistry pass (12/03, art and story): the cleanse comes from the basins round the lagoon, not her body
                Add($"ak_sore_{i}", "sore", at, 1.5f, (pol, _) => { if (Heals(pol) && !_soreWarned) { _soreWarned = true; Say("The water runs off the wound. The black is coming from the basins."); } });
            }
        _tide = Level.Markers.TryGetValue("tide", out var t) ? t as MeshInstance3D : null;
        BuildGround();
    }

    static bool Heals(Polarity p) => p is Polarity.Aqua or Polarity.Luminous;

    // ---- world chemistry pass (12/03): sludge basins
    readonly List<Action> _soreHeal = new();
    bool _faceWarned, _basinsHooked, _soreWarned;
    /// <summary>True while any r3 basin (chem_sensor a3_basin_*) still holds sludge.</summary>
    public bool FaceBasinsFouled => Level.Chemistry?.Sensors.Any(x => x.Id.StartsWith("a3_basin") && !x.On) == true;
    /// <summary>Basins cleaned in the Keeper's lagoon: each one cleaned heals the matching sore (story: a black vein fades).</summary>
    public int BasinsCleaned { get; private set; }

    void HookBasins()
    {
        if (_basinsHooked || Level.Chemistry == null) return;
        _basinsHooked = true;
        Level.Chemistry.SensorChanged += OnBasin;
        foreach (var x in Level.Chemistry.Sensors.Where(x => x.On).ToList()) OnBasin(x.Id);   // any cleaned before the hook
    }

    readonly HashSet<string> _basinsDone = new();
    void OnBasin(string id)
    {
        if (!id.StartsWith("ak_basin_") || !id.EndsWith("_clear") || Level.Chemistry.SensorById(id) is not { On: true } || !_basinsDone.Add(id)) return;
        if (!int.TryParse(id["ak_basin_".Length..^"_clear".Length], out int i)) return;
        BasinsCleaned++;
        if (BasinsCleaned == 1) Say("The basin runs clear.");
        if (i >= 0 && i < _soreHeal.Count) _soreHeal[i]();
    }

    void SetHallWater(float level)
    {
        if (_hallWater == null) return;
        var r2 = Room("aqua_r2");
        _hallWater.GlobalPosition = Level.World(r2, new Vector3(-10f, level * 0.5f - 0.5f, 0));
        _hallWater.Scale = new Vector3(1f, Mathf.Max(0.05f, level + 1f), 1f);
    }

    /// <summary>Aqua on hall A: lower it, or (after the lever) raise it.</summary>
    public void Pump()
    {
        if (Halls == HallStep.Flooded) { Halls = HallStep.Lowered; _sinceTurn = 0f; SetHallWater(0f); Say("The water drains into hall B. Hall A's floor is clear."); }
        else if (Halls == HallStep.LeverPulled) { Halls = HallStep.Raised; _sinceTurn = 0f; if (OpenPlace == null) SetHallWater(LevelTuning.HallFlooded); Level.SetState("a2_halls.done"); Say("Hall A fills again. The water bears you up to the high ledge."); }
        // 12/31: whoever was outside when it filled can ask it down again and stand in it this time
        else if (Halls == HallStep.Raised && _sinceTurn > HallTurn && PlayerAt.Y < Level.GlobalPosition.Y + 2f) { Halls = HallStep.LeverPulled; _sinceTurn = 0f; Say("The hall drains. Stand in it, and ask the water back."); }
    }

    /// <summary>Use on the lever in hall A, with the water down.</summary>
    public bool PullLever()
    {
        if (Halls != HallStep.Lowered) return false;
        Halls = HallStep.LeverPulled; Say("Clunk. Somewhere high in hall A, a ledge swings out.");
        return true;
    }

    /// <summary>The wounded hall: one wounded thrall per thrall left wounded in r2 and r4, 2 to 5.</summary>
    public void SetWounded(int left)
    {
        foreach (var m in _woundedMarks) m.QueueFree();
        _woundedMarks.Clear();
        Wounded = Mathf.Clamp(left, LevelTuning.WoundedMin, LevelTuning.WoundedMax);
        for (int i = 0; i < Wounded; i++)
        {
            var at = ObjAt("a5_count", new Vector3((i - (Wounded - 1) * 0.5f) * 2.5f, 0, -12f));
            var m = Block($"A5Wounded{i}", at, new Vector3(1.4f, 0.5f, 0.8f), Dead, false);
            _woundedMarks.Add(m);
            int k = i;
            Add($"a5_wounded_{i}", "wounded", at, 1.6f, (pol, _) => { if (Heals(pol)) Settle(k, healed: true); });
        }
        if (Wounded == 0) { Level.SetState("a5_count.zero"); Level.OpenDoor("a5_count"); }
    }

    /// <summary>One wounded thrall healed (it gets up to fight) or finished: the count goes down either way.</summary>
    public void Settle(int k, bool healed)
    {
        if (k < 0 || k >= _woundedMarks.Count || !IsInstanceValid(_woundedMarks[k]) || !_woundedMarks[k].Visible) return;
        _woundedMarks[k].Visible = false;
        NoteSettled(healed);
        if (healed && Level.SpawnFoes) EnemyAI.Spawn(Level, "thrall", _woundedMarks[k].GlobalPosition, 0f, null, "aqua:healed");
        Wounded--;
        if (Wounded == 0) { Level.SetState("a5_count.zero"); Level.OpenDoor("a5_count"); Say("The count on the door reaches nothing. It opens."); }
    }

    protected override void Tick(float d)
    {
        StoryTick();
        _clock += d;
        TickSources();
        if (Wounded < 0 && Level.Entered.Contains("aqua_r5")) SetWounded(WorldState.GetInt("aqua.wounded_left", 0));
        // the lever
        if (Halls == HallStep.Lowered && UsePressed && Near(Level.World(Room("aqua_r2"), new Vector3(-10f, 0, 6f)), 2f)) PullLever();
        HookBasins();
        // the face
        if (FaceHeal >= (Obj("a3_face")?.Num("healSeconds", 4f) ?? 4f) && _face.Visible)
        {
            _face.Visible = false; _face.UseCollision = false; Level.SetState("a3_face.healed"); Say("The cracked face closes over, and the door opens.");
        }
        // sludge: a cleansed segment is current that carries the player 10 m
        for (int i = 0; i < Segments.Count; i++)
        {
            if (Segments[i] >= 1f && _segBlocks[i].Visible) { _segBlocks[i].Visible = false; _segBlocks[i].UseCollision = false; if (Segments.All(s => s >= 1f)) Level.SetState("a4_sludge.clean"); }
        }
        Current(d);   // 12/31: it carries, it does not jump: the old ten metres at once went through the next plug
        // the wave: open while Aqua is held, frozen for 6 s, an arch for 20 s
        if (_wave != null)
        {
            if (_clock - _aquaAt <= LevelTuning.HoldWindow && WaveHow != "arch")   // 12/31: held here, not anywhere
                { WaveOpen = Mathf.Max(WaveOpen, LevelTuning.HoldWindow); WaveHow = WaveHow == "frozen" ? "frozen" : "held"; }
            if (WaveOpen > 0f) WaveOpen -= d;
            bool open = WaveOpen > 0f;
            _wave.UseCollision = !open;
            _wave.Material = open ? (WaveHow == "held" ? HeldWater : Glow) : Water;
            GroundTick(d);
            if (!open) WaveHow = "";
        }
        // the tide: a slow 4-minute rise and fall over the whole flat, ankle to knee deep
        TideT += d;
        TideLevel = LevelTuning.TideLow + (LevelTuning.TideHigh - LevelTuning.TideLow) * (0.5f - 0.5f * Mathf.Cos(TideT * Mathf.Tau / LevelTuning.TideSeconds));
        if (_tide != null && IsInstanceValid(_tide)) _tide.Position = _tide.Position with { Y = TideLevel };
    }
}

// ============================================================================ Thrum
/// <summary>Ironroot (thrum_blockout.json): the ringing tree, the moving trees and their pulse paths, the three asking
/// doors (an item, a power charge, health; refusing takes the long way), and the hollow wall.</summary>
public partial class ThrumKit : SiteKit
{
    public float Hum { get; private set; }
    /// <summary>A cast button held (tests set HeldOverride).</summary>
    public static bool? HeldOverride;
    static bool HandsHeld() => HeldOverride ?? (Input.IsActionPressed(Remiris.Core.InputActions.HandRight) || Input.IsActionPressed(Remiris.Core.InputActions.HandLeft));
    public bool Answered { get; private set; }
    public int Rotation { get; private set; }
    public float Shown { get; private set; }
    public int OpenGap => Rotation % LevelTuning.TreeGaps;
    public readonly Dictionary<string, string> Given = new();
    public bool WallFound { get; private set; }
    public bool WallOpen { get; private set; }
    float _shift;
    readonly List<CsgCylinder3D> _trees = new();
    readonly List<MeshInstance3D> _rings = new();
    CsgBox3D _wall;

    protected override void Build()
    {
        Add("t1_tree", "source", ObjAt("t1_tree"), 3f, (pol, _) => { if (pol == Polarity.Resonant) Hum += LevelTuning.HealPerCast; });
        // r2: a ring of trees with gaps that move every 20 s
        if (Room("thrum_r2") is { } r2)
        {
            int n = LevelTuning.TreeRing;
            float rr = r2.Radius * 0.75f;
            for (int i = 0; i < n; i++)
            {
                var t = new CsgCylinder3D { Name = $"T2Tree{i}", Radius = 1.2f, Height = 14f, Sides = 8, Material = Bark, UseCollision = true };
                AddChild(t);
                t.GlobalPosition = Level.World(r2, new Vector3(Mathf.Sin(i * Mathf.Tau / n) * rr, 7f, Mathf.Cos(i * Mathf.Tau / n) * rr));
                _trees.Add(t);
                var ring = new MeshInstance3D { Name = $"T2Path{i}", Mesh = new TorusMesh { InnerRadius = 1.3f, OuterRadius = 1.6f }, MaterialOverride = Glow, Visible = false };
                AddChild(ring);
                ring.GlobalPosition = t.GlobalPosition with { Y = Level.World(r2, Vector3.Zero).Y + 0.05f };
                _rings.Add(ring);
            }
            Add("t2_trees", "moving_trees", Level.World(r2, Vector3.Zero), r2.Radius, (pol, _) => { if (pol == Polarity.Resonant) { Shown = LevelTuning.PulseSeconds; } });
            Shift();
        }
        // the three doors
        foreach (var id in new[] { "t3_door", "t5_door", "t6_door" })
        {
            if (Obj(id) is not { } o) continue;
            string ask = o.Str("asks");
            Add(id, "door_asks", ObjAt(id), 2.5f, (pol, _) => { if (ask == "power_charge") Give(id, pol.ToString()); });
        }
        // r4: the hollow wall
        if (Obj("t4_wall") != null)
        {
            _wall = Level.Markers.TryGetValue("t4_wall", out var w) ? w.GetNodeOrNull<CsgBox3D>("Shape") : null;
            Add("t4_wall", "hollow_wall", ObjAt("t4_wall"), 4f, (pol, _) =>
            {
                if (pol == Polarity.Resonant && !WallFound) { WallFound = true; Say("The wall hums. It's hollow."); if (_wall != null) _wall.Material = Glow; }
                // 12/31: the wall is the only way on, so the hum alone must do it in the end
                if (pol == Polarity.Resonant && WallFound && !WallOpen && ++_shaken == ShakeHits / 2) Say("Dust runs out of the roots. It is coming loose.");
                if ((pol is Polarity.Thermal or Polarity.Electrostatic || _shaken >= ShakeHits) && !WallOpen) { WallOpen = true; Level.SetState("t4_wall.open"); if (_wall != null) { _wall.Visible = false; _wall.UseCollision = false; } Say("The roots give way."); }
            });
        }
        BuildGround();
    }

    void Shift()
    {
        // every third tree stands aside in a different set each shift: TreeGaps open ways, one of them leads on
        for (int i = 0; i < _trees.Count; i++)
        {
            bool gap = i % (_trees.Count / LevelTuning.TreeGaps) == OpenGap;
            _trees[i].UseCollision = !gap; _trees[i].Visible = !gap;   // (12/31: what a body meets and what is drawn is ThrumGround's)
            _rings[i].Visible = gap && Shown > 0f;
        }
    }

    /// <summary>Give the door what it asks (Use for an item or health, a cast for a power charge). The door opens.</summary>
    public bool Give(string door, string what = "")
    {
        if (Given.ContainsKey(door) || Obj(door) is not { } o) return false;
        string ask = o.Str("asks");
        switch (ask)
        {
            case "item":
                {
                    var inv = P?.Inventory;
                    var item = inv?.Items.FirstOrDefault()?.Item;
                    if (inv != null && item != null) { inv.Remove(item); what = item.Def.Id; _itemGiven = item; }
                    what = what == "" ? "an item" : what;
                    WorldState.Set("thrum.given.item", what);
                    break;
                }
            case "power_charge":
                if (what == "") return false;
                WorldState.Set("thrum.weak." + what.ToLowerInvariant(), 1);   // that power at half strength until the labyrinth ends
                WorldState.Set("thrum.given.power", what); _powerGiven = what;
                break;
            case "health":
                {
                    var h = P?.Health;
                    float half = h != null ? h.Current * 0.5f : 0f;
                    if (h != null) h.SetCurrent(h.Current - half);
                    _healthGiven = half;
                    WorldState.Set("thrum.given.health", Mathf.RoundToInt(half));
                    what = $"{half:0}";
                    break;
                }
        }
        Given[door] = what; StoryFlags.Set(ask switch { "item" => "thrum_gift_item", "power_charge" => "thrum_gift_charge", _ => "thrum_gift_health" });
        Level.OpenDoor(door);
        Say(ask switch { "item" => "The bowl takes it. The door opens.", "power_charge" => "The door drinks the charge. That power feels thinner.", _ => "It takes its share. You walk on hurt." });
        return true;
    }

    protected override void Tick(float d)
    {
        StoryTick();
        // the tree: touch rings it; humming back (held Thrum) answers it
        // 12/16: in the story Thrum is still sealed here (the tree is where it comes from), so a refused cast could never
        // hum: holding either hand's cast at the tree hums the note back with the hands alone
        bool handHum = !Answered && !Remiris.Story.Labyrinths.Holds(Polarity.Resonant) && Near(ObjAt("t1_tree"), 3f) && HandsHeld();
        if (handHum) Hum += d;
        if (!Answered && Near(ObjAt("t1_tree"), 3f) && Hum >= LevelTuning.HumSeconds)
        {
            Answered = true; StoryFlags.Set("power.thrum"); Level.SetState("t1_tree.answered"); Say("You hum the note back. Thrum is in your hands, and the trees lean apart.");
        }
        else if (!Answered && Hum > 0f && !handHum && !Holding(Polarity.Resonant)) Hum = 0f;   // a hum broken off starts again
        if (_trees.Count > 0)
        {
            _shift += d;
            if (Shown > 0f) Shown -= d;
            if (_shift >= LevelTuning.TreeShiftSeconds) { _shift = 0f; Rotation++; }
            Shift();
        }
        // Use at an item or health door gives
        if (UsePressed)
            foreach (var id in new[] { "t3_door", "t6_door" })
                if (Obj(id) != null && Near(ObjAt(id), 2.5f)) Give(id);
        GroundTick(d);
    }
}
