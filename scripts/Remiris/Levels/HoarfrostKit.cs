using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.Player;
using Remiris.Shared;
using Remiris.World;
using Remiris.Characters;
using Hand = Remiris.Field.Hand;

namespace Remiris.Levels;

/// <summary>v9.0 M5: the Hoarfrost labyrinth's puzzle pieces on top of the block-out, from
/// hoarfrost_blockout.json. Powers act through the game's own statuses (StatusHost), so any Hoarfrost or Pyre cast
/// that reaches a piece works, and tests can apply the status directly.
/// - Frost lips at every gap: chilling one grows an ice bridge 4 m across that lasts 5 s (half over a warm draft);
///   each bridge piece has its own lip at the far end, so chained casts cross a long gap.
/// - Frost veins (freeze_spots): chilling one makes a ledge that lasts 10 s.
/// - The frozen door: Pyre on it for 4 s (heat statuses) melts it open.
/// - Statues (statue_mover): move toward the player only while out of the camera's view; frozen by Hoarfrost for 8 s;
///   one that reaches the player shoves them back 6 m and never hurts.
/// - Edda's lantern (carry_item): Use near it picks it up (sets hoar_lantern_carried), Use again sets it down; set down
///   in the lantern niche it sets hoar_lantern_delivered. The left squeeze in r4 is too narrow while carrying it.
/// Talks, the power grant and the Keeper stay with the game thread. Numbers come from the file where it gives them.</summary>
public partial class HoarfrostKit : Node3D
{
    public Blockout Level;
    PlayerController P => Level?.Player;

    public sealed class Lip { public StaticBody3D Body; public StatusHost Host; public BlockoutData.Room Room; public Vector3 At; public Vector3 Dir; public float LeftOfGap; public bool Warm; public int Depth; public bool Grown; }
    public sealed class Bridge { public StaticBody3D Body; public float Left; public Lip Next; public BlockoutData.Room Room; }
    public sealed class Vein { public StaticBody3D Body; public StatusHost Host; public CollisionShape3D Ledge; public MeshInstance3D Mesh; public float Left; }
    public sealed class Statue { public Node3D Body; public StatusHost Host; public float Speed, FrozenFor, Frozen; public Vector3 Home; }

    public readonly List<Lip> Lips = new();
    public readonly List<Bridge> Bridges = new();
    public readonly List<Vein> Veins = new();
    public readonly List<Statue> Statues = new();
    public float BridgeLength = 4f, BridgeSeconds = 5f;
    public Node3D Lantern { get; private set; }
    public bool Carrying { get; private set; }
    /// <summary>v9 co-op: who carries the lantern (null = seat 1, as solo).</summary>
    public Remiris.Player.PlayerController LanternCarrier { get; set; }
    Remiris.Player.PlayerController Holder => LanternCarrier != null && IsInstanceValid(LanternCarrier) ? LanternCarrier : P;
    public int Shoves { get; private set; }
    public float DoorHeat { get; private set; }
    /// <summary>The r4 squeeze's mouth: solid only while the lantern is carried ("too narrow with the lantern").</summary>
    public StaticBody3D SqueezeGate { get; private set; }
    public bool SqueezeBlocked => _gateShape != null && !_gateShape.Disabled;
    public int SqueezeTurnedBack { get; private set; }
    /// <summary>The hook by the squeeze where the lantern can hang (r4_lantern_hook).</summary>
    public Node3D Hook { get; private set; }
    public EddaScene Edda { get; private set; }
    /// <summary>r3's warm trench (hazard_warm): too warm to stand in; a Hoarfrost bridge over it lasts half as long.</summary>
    public sealed class Trench { public BlockoutData.Room Room; public float Z0, Z1, HalfW; public Vector3 Back; }
    public readonly List<Trench> Trenches = new();
    float _warmRest;
    public int WarmPushes { get; private set; }
    /// <summary>The hand the lantern is in while carried: the secondary hand. It cannot cast; the other hand casts both
    /// (r3_lantern_gap: bridge with one hand, then melt with the same hand, setting nothing down).</summary>
    public Hand LanternHand { get; private set; } = Hand.Left;
    System.Func<Hand, bool> _handWas;
    bool _carrierSet; Vector3 _carrierLast;
    /// <summary>Times the lantern fell from a player who left mid-labyrinth.</summary>
    public int LanternDropped { get; private set; }
    CollisionShape3D _gateShape;
    bool _gateWarned;
    /// <summary>Tests: what the camera sees (default: the player's camera frustum).</summary>
    public System.Func<Vector3, bool> Seen;
    StatusHost _doorHost;
    bool _useWas;

    static readonly StandardMaterial3D Ice = new() { AlbedoColor = new Color(0.78f, 0.9f, 1f, 0.8f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, Roughness = 0.1f };
    static readonly StandardMaterial3D Frost = new() { AlbedoColor = new Color(0.85f, 0.95f, 1f, 0.5f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
    static readonly StandardMaterial3D Rust = new() { AlbedoColor = new Color("#6A3E26"), Roughness = 0.9f, Metallic = 0.4f };
    static readonly StandardMaterial3D Brittle = new() { AlbedoColor = new Color("#9AA6AE"), Roughness = 1f };
    /// <summary>12/16: r3's rusted grille (null when the level has none), brittle once frost has touched it, gone once broken.</summary>
    public StaticBody3D Grille { get; private set; }
    public bool GrilleBrittle { get; private set; }
    public bool GrilleBroken { get; private set; }
    StatusHost _grilleHost;
    MeshInstance3D _grilleMesh;
    /// <summary>Tests: frost on the grille, as a cast would leave it.</summary>
    public void DebugChillGrille() => _grilleHost?.Apply(StatusIds.Chilled);
    static readonly StandardMaterial3D Brass = new() { AlbedoColor = new Color("#C9A24A"), EmissionEnabled = true, Emission = new Color("#FFB24A"), EmissionEnergyMultiplier = 0.8f };

    public static HoarfrostKit Attach(Blockout b)
    {
        var k = new HoarfrostKit { Name = "HoarfrostKit", Level = b };
        b.AddChild(k);
        return k;
    }

    static StaticBody3D Solid(Node parent, string name, Vector3 levelPos, Vector3 size, Material mat, bool collide, out MeshInstance3D mesh, out CollisionShape3D shape)
    {
        var body = new StaticBody3D { Name = name };
        parent.AddChild(body);
        body.Position = levelPos;
        mesh = new MeshInstance3D { Mesh = new BoxMesh { Size = size }, MaterialOverride = mat };
        body.AddChild(mesh);
        shape = new CollisionShape3D { Shape = new BoxShape3D { Size = size }, Disabled = !collide };
        body.AddChild(shape);
        return body;
    }

    public override void _Ready()
    {
        if (Level.Data.Ice is { } ice) { BridgeLength = ice.length; BridgeSeconds = ice.seconds; }
        foreach (var r in Level.Data.Rooms)
        {
            bool warm = r.Objects.Any(o => o.Kind == "warm_draft");
            foreach (var o in r.Objects)
            {
                switch (o.Kind)
                {
                    case "gap":
                        MakeLip(r, Blockout.Local(r, o.Pos + new Vector3(0, 0, -0.2f)), o.Num("width", 3f) + 0.4f, warm, 0);
                        break;
                    case "grille_brittle":
                        {   // 12/16: r3's optional grille to the adept's ledge (hf_r3_gate): frost makes it brittle, a touch shatters it
                            Grille = Solid(this, $"Grille_{o.Id}", Blockout.Local(r, o.Pos) + Vector3.Up * 1.25f, new Vector3(2.4f, 2.5f, 0.2f), Rust, true, out _grilleMesh, out _);
                            _grilleHost = new StatusHost { Name = "StatusHost", Material = MaterialKind.Metal };
                            Grille.AddChild(_grilleHost);
                            break;
                        }
                    case "hazard_warm":
                        {
                            float wdt = o.Num("width", 3f);
                            MakeLip(r, Blockout.Local(r, o.Pos with { Y = 0 } + new Vector3(0, 0, -0.2f)), wdt + 0.4f, true, 0);
                            Trenches.Add(new Trench { Room = r, Z0 = o.Pos.Z, Z1 = o.Pos.Z + wdt, HalfW = r.W * 0.5f, Back = new Vector3(o.Pos.X, 0.2f, o.Pos.Z - 1.5f) });
                            break;
                        }
                    case "freeze_spots" when o.Points.TryGetValue("spots", out var spots):
                        foreach (var p in spots)
                        {
                            var body = Solid(this, $"Vein_{Veins.Count}", Blockout.Local(r, p) + Vector3.Down * 0.15f, new Vector3(2.2f, 0.3f, 1.4f), Frost, false, out var mesh, out var shape);
                            var host = new StatusHost { Name = "StatusHost", Material = MaterialKind.Stone };
                            body.AddChild(host);
                            shape.Disabled = true;
                            Veins.Add(new Vein { Body = body, Host = host, Ledge = shape, Mesh = mesh });
                            // the vein itself must be hittable: a thin always-on strip against the wall
                            body.AddChild(new CollisionShape3D { Name = "VeinHit", Shape = new BoxShape3D { Size = new Vector3(2.2f, 0.3f, 0.05f) }, Position = new Vector3(0, 0, 0.7f) });
                        }
                        break;
                    case "statue_mover":
                        if (Level.Markers.TryGetValue(o.Id, out var st))
                        {
                            var host = new StatusHost { Name = "StatusHost", Material = MaterialKind.Stone };
                            st.GetNodeOrNull("Shape")?.AddChild(host);
                            Statues.Add(new Statue { Body = st, Host = host, Speed = o.Num("speed", 1.5f), FrozenFor = o.Num("frozenByHoarfrost", 8f), Home = st.Position });
                        }
                        break;
                    case "path_squeeze":
                        {
                            // the squeeze is walled on both sides; a gate across its mouth is solid while the lantern is carried
                            float len = Mathf.Min(o.Num("length", 10f), r.L - o.Pos.Z - 0.5f), wdt = o.Num("width", 0.7f);
                            var mouth = Blockout.Local(r, o.Pos);
                            foreach (float side in new[] { -1f, 1f })
                                Solid(this, $"SqueezeWall_{o.Id}_{side}", mouth + new Vector3(side * (wdt * 0.5f + 0.2f), 1.25f, len * 0.5f), new Vector3(0.4f, 2.5f, len), Frost, true, out _, out _);
                            SqueezeGate = Solid(this, $"SqueezeGate_{o.Id}", mouth + new Vector3(0, 1.25f, -0.1f), new Vector3(wdt + 0.4f, 2.5f, 0.2f), Frost, false, out _, out _gateShape);
                            break;
                        }
                    case "hook":
                        if (Level.Markers.TryGetValue(o.Id, out var hook)) Hook = hook;
                        break;
                    case "carry_item":
                        if (Level.Markers.TryGetValue(o.Id, out var lantern))
                        {
                            Lantern = lantern;
                            if (lantern.GetNodeOrNull<CsgBox3D>("Shape") is { } s) s.Material = Brass;
                            lantern.AddChild(new OmniLight3D { Name = "Glow", LightColor = new Color("#FFB070"), OmniRange = 6f, LightEnergy = 1.2f, Position = Vector3.Up * 0.3f });
                        }
                        break;
                }
            }
        }
        if (Level.Data.Rooms.SelectMany(r => r.Objects).Any(o => o.Id == "hg_edda") || Level.Markers.ContainsKey("hg_edda"))
        {
            Edda = new EddaScene { Name = "EddaScene", Kit = this };
            AddChild(Edda);
        }
        var frozen = Level.Doors.Values.FirstOrDefault(d => d.Kind == "door_frozen");
        if (frozen?.Body != null)
        {
            _doorHost = new StatusHost { Name = "StatusHost", Material = MaterialKind.Stone };
            frozen.Body.AddChild(_doorHost);
        }
        DressArt();   // 12/10 grounded look (HoarfrostArt.cs)
    }

    Lip MakeLip(BlockoutData.Room r, Vector3 at, float gapLeft, bool warm, int depth)
    {
        var body = Solid(this, $"FrostLip_{Lips.Count}", at + new Vector3(0, -0.1f, 0), new Vector3(Mathf.Min(r.W, 3f), 0.2f, 0.4f), Frost, true, out _, out _);
        var host = new StatusHost { Name = "StatusHost", Material = MaterialKind.Stone };
        body.AddChild(host);
        var lip = new Lip { Body = body, Host = host, Room = r, At = at, Dir = Vector3.Back, LeftOfGap = gapLeft, Warm = warm, Depth = depth };
        Lips.Add(lip);
        return lip;
    }

    static bool Cold(StatusHost h) => h != null && (h.Has(StatusIds.Chilled) || h.Has(StatusIds.Frozen));
    static bool Hot(StatusHost h) => h != null && (h.Has(StatusIds.Heated) || h.Has(StatusIds.Smolder) || h.Has(StatusIds.Burn));
    static void Clear(StatusHost h) { foreach (var id in h.Active.Keys.ToList()) h.Remove(id); }

    public override void _PhysicsProcess(double delta) => Step((float)delta * Remiris.Core.AccessOptions.PuzzleTimeScale);   // 12/04: puzzle timing assist

    /// <summary>12/31, the Long Fall: "a missed ledge drops the player to the last ledge they made". Before, a missed one dropped them the
    /// whole way to the lantern's place, unhurt, and the shaft could be passed without a single ledge.</summary>
    void ShaftFall(float d)
    {
        if (P == null || !IsInstanceValid(P) || Veins.Count == 0 || Level.CurrentRoom != "hoar_r6") { _shaftStood = null; return; }
        var at = Level.ToLocal(P.GlobalPosition);
        if (P.IsOnFloor()) { _shaftFrom = Veins.FirstOrDefault(v => v.Left > 0f && (v.Body.Position - at) is var g && Mathf.Abs(g.Y) < 0.6f && Mathf.Abs(g.X) < 1.4f && Mathf.Abs(g.Z) < 1f); _shaftStood = at; return; }
        if (_shaftStood is not { } stood || at.Y > stood.Y - LevelTuning.VeinMissed) return;
        if (_shaftFrom != null) { _shaftFrom.Left = LevelTuning.VeinLedgeSeconds; _shaftFrom.Ledge.Disabled = false; stood = _shaftFrom.Body.Position + Vector3.Up * 0.2f; }
        ShaftMisses++; P.TeleportTo(Level.ToGlobal(stood), P.GlobalRotation.Y); P.Velocity = Vector3.Zero; _shaftStood = stood;
    }
    Vector3? _shaftStood; Vein _shaftFrom; public int ShaftMisses { get; private set; }

    /// <summary>One slice of puzzle time (tests call it).</summary>
    public void Step(float d)
    {
        StoryTick();
        GrilleTick();
        // ice bridges
        foreach (var lip in Lips.ToList())
        {
            if (!IsInstanceValid(lip.Host) || !Cold(lip.Host)) continue;
            Clear(lip.Host);
            if (lip.Grown) continue;   // its bridge is still standing
            lip.Grown = true;
            float len = Mathf.Min(BridgeLength, lip.LeftOfGap);
            var body = Solid(this, $"IceBridge_{Bridges.Count}", lip.At + lip.Dir * (len * 0.5f) + Vector3.Down * 0.25f, new Vector3(2f, 0.5f, len), Ice, true, out _, out _);
            var b = new Bridge { Body = body, Left = BridgeSeconds * (lip.Warm ? 0.5f : 1f), Room = lip.Room };
            if (lip.LeftOfGap - len > 0.3f) b.Next = MakeLip(lip.Room, lip.At + lip.Dir * len, lip.LeftOfGap - len, lip.Warm, lip.Depth + 1);
            Bridges.Add(b);
        }
        foreach (var b in Bridges.ToList())
        {
            b.Left -= d;
            if (b.Left > 0f) continue;
            if (IsInstanceValid(b.Body)) b.Body.QueueFree();
            foreach (var l in Lips) if (l.Grown && (l.At + l.Dir * 0.1f).DistanceTo(b.Body.Position) <= BridgeLength * 0.5f + 0.2f) l.Grown = false;
            if (b.Next != null) { Lips.Remove(b.Next); if (IsInstanceValid(b.Next.Body)) b.Next.Body.QueueFree(); }
            Bridges.Remove(b);
        }
        // frost veins
        foreach (var v in Veins)
        {
            if (Cold(v.Host)) { Clear(v.Host); v.Left = LevelTuning.VeinLedgeSeconds; }
            if (v.Left > 0f) v.Left -= d;
            bool on = v.Left > 0f;
            v.Ledge.Disabled = !on;
            v.Mesh.MaterialOverride = on ? Ice : Frost;
        }
        ShaftFall(d);
        // the frozen door
        if (_doorHost != null && IsInstanceValid(_doorHost))
        {
            DoorHeat = Hot(_doorHost) ? DoorHeat + d : Mathf.Max(0f, DoorHeat - d * 0.5f);
            var door = Level.Doors.Values.FirstOrDefault(x => x.Kind == "door_frozen");
            if (door != null && !door.Open && DoorHeat >= LevelTuning.FrozenDoorSeconds) Level.OpenDoor(door.Id);
        }
        // statues
        var player = P != null && IsInstanceValid(P) ? P.GlobalPosition : (Vector3?)null;
        foreach (var s in Statues)
        {
            if (Cold(s.Host)) { Clear(s.Host); s.Frozen = s.FrozenFor; }
            if (s.Frozen > 0f) { s.Frozen -= d; continue; }
            if (player == null) continue;
            var at = s.Body.GlobalPosition;
            if (Level.RoomAt(Level.ToLocal(player.Value)) != (string)s.Body.GetMeta("room")) continue;
            if (IsSeen(at)) continue;
            var to = player.Value - at; to.Y = 0f;
            if (to.Length() <= LevelTuning.StatueReach)
            {
                var back = (P.GlobalPosition - at) with { Y = 0f };
                back = back.LengthSquared() > 0.01f ? back.Normalized() : Vector3.Back;
                var room = Level.Data.RoomById((string)s.Body.GetMeta("room"));
                // shoved back toward the room's entry, never damage
                var entry = Level.World(room, new Vector3(0, 0.1f, 1.2f));
                var dir = (entry - P.GlobalPosition) with { Y = 0f };
                var dest = P.GlobalPosition + (dir.LengthSquared() > 0.01f ? dir.Normalized() : back) * Mathf.Min(LevelTuning.StatueShove, dir.Length());
                P.TeleportTo(dest, P.Rotation.Y);
                Shoves++;
                continue;
            }
            s.Body.GlobalPosition += to.Normalized() * Mathf.Min(to.Length(), s.Speed * d);
        }
        // the lantern
        if (P != null && IsInstanceValid(P) && Lantern != null)
        {
            // v9 co-op polish: its carrier dropped out mid-labyrinth. The lantern stays where they stood (their hand went with them).
            if (Carrying && _carrierSet && (LanternCarrier == null || !IsInstanceValid(LanternCarrier)))
            {
                Carrying = false; _handWas = null; LanternCarrier = null; _carrierSet = false; LanternDropped++;
                Lantern.GlobalPosition = _carrierLast + Vector3.Up * 0.2f;
            }
            if (Carrying && LanternCarrier != null && IsInstanceValid(LanternCarrier)) { _carrierSet = LanternCarrier != P; _carrierLast = LanternCarrier.GlobalPosition; }
            bool use = InputMap.HasAction(InputActions.Use) && Input.IsActionPressed(InputActions.Use);
            // v9 co-op: either player picks it up or sets it down; it rides with whoever took it
            var by = Remiris.Coop.CoopWorld.TwoIn(GetTree()) ? Remiris.Coop.CoopWorld.UserNear(GetTree(), Lantern.GlobalPosition, LevelTuning.LanternReach + 1.5f, use, P) : (use ? P : null);
            bool any = by != null;
            if (any && !_useWas) { if (!Carrying) LanternCarrier = by; ToggleLantern(); }
            _useWas = any;
            var carrier = LanternCarrier != null && IsInstanceValid(LanternCarrier) ? LanternCarrier : P;
            if (Carrying) Lantern.GlobalPosition = carrier.GlobalPosition + carrier.GlobalBasis.X * 0.45f + Vector3.Up * 1.0f;
        }
        // the warm trench: off a bridge, it pushes the player back with a stagger and a minor burn
        _warmRest -= d;
        if (P != null && IsInstanceValid(P))
            foreach (var t in Trenches)
            {
                var me = Level.ToLocal(P.GlobalPosition);
                var c = Blockout.Local(t.Room, new Vector3(0, 0, t.Z0));
                var rel = me - c;
                float along = rel.Z, len = t.Z1 - t.Z0;
                if (along < 0f || along > len || Mathf.Abs(rel.X) > t.HalfW || rel.Y > 2f) continue;
                if (OnBridge(P.GlobalPosition)) continue;
                WarmPushes++;
                if (_warmRest <= 0f) { P.Health?.Damage(LevelTuning.WarmBurn, this, DamageKind.Fire); _warmRest = LevelTuning.WarmBurnRest; }
                P.Velocity = Vector3.Zero;
                P.TeleportTo(Level.ToGlobal(Blockout.Local(t.Room, t.Back)), P.Rotation.Y);
                P.Post("Too hot to stand in. Freeze a way across.");
            }
        // the squeeze: shut while the lantern is in hand
        if (_gateShape != null)
        {
            _gateShape.Disabled = !Carrying;
            bool near = P != null && IsInstanceValid(P) && P.GlobalPosition.DistanceTo(SqueezeGate.GlobalPosition) < 1.6f;
            if (near && Carrying && !_gateWarned) { _gateWarned = true; SqueezeTurnedBack++; P.Post("Too narrow with the lantern. Hang it on the hook, or take the ice road."); }
            if (!near) _gateWarned = false;
        }
    }

    /// <summary>True when a standing ice bridge is under this point.</summary>
    public bool OnBridge(Vector3 world)
    {
        foreach (var b in Bridges)
        {
            if (!IsInstanceValid(b.Body) || b.Left <= 0f) continue;
            var rel = b.Body.GlobalTransform.AffineInverse() * world;
            var size = ((BoxShape3D)b.Body.GetChild<CollisionShape3D>(1).Shape).Size;
            if (Mathf.Abs(rel.X) <= size.X * 0.5f + 0.3f && Mathf.Abs(rel.Z) <= size.Z * 0.5f + 0.3f && rel.Y > -0.5f && rel.Y < 3f) return true;
        }
        return false;
    }

    /// <summary>The lantern takes the secondary hand: that hand cannot cast while it is carried.</summary>
    void HoldHand(bool carry)
    {
        var h = Holder; var caster = h != null && IsInstanceValid(h) ? h.Caster : null;
        if (caster == null) return;
        if (carry && _handWas == null)
        {
            LanternHand = caster.SecondaryHand;
            _handWas = caster.HandCanCast;
            var was = _handWas;
            caster.HandCanCast = h => h != LanternHand && was(h);
        }
        else if (!carry && _handWas != null) { caster.HandCanCast = _handWas; _handWas = null; }
    }

    public override void _ExitTree() => HoldHand(false);

    bool IsSeen(Vector3 at)
    {
        if (Seen != null) return Seen(at);
        if (Remiris.Coop.CoopViews.Cameras().Count > 0) return Remiris.Coop.CoopViews.SeenByAny(at, GetViewport().GetVisibleRect().Size);   // v9 co-op: seen by either view
        var cam = GetViewport()?.GetCamera3D();
        if (cam == null) return false;
        return !cam.IsPositionBehind(at) && GetViewport().GetVisibleRect().HasPoint(cam.UnprojectPosition(at));
    }

    /// <summary>Edda hands the lantern over: in the player's hand wherever it was.</summary>
    public void GiveLantern()
    {
        if (Lantern == null) return;
        Carrying = true;
        StoryFlags.Set("hoar_lantern_carried");
        HoldHand(true);
    }

    /// <summary>Pick the lantern up if near it, or set it down. Returns true when something changed.</summary>
    public bool ToggleLantern()
    {
        if (Lantern == null) return false;
        if (!Carrying)
        {
            if (Holder == null || Holder.GlobalPosition.DistanceTo(Lantern.GlobalPosition) > LevelTuning.LanternReach) { LanternCarrier = null; return false; }
            Carrying = true;
            StoryFlags.Set("hoar_lantern_carried");
            StoryFlags.Clear("hoar_lantern_hung");   // taken back off the hook
            HoldHand(true);
            return true;
        }
        Carrying = false;
        HoldHand(false);
        if (Holder != null) Lantern.GlobalPosition = Holder.GlobalPosition + Holder.GlobalBasis.X * 0.6f;
        LanternCarrier = null;
        if (Hook != null && Hook.GlobalPosition.DistanceTo(Lantern.GlobalPosition) <= LevelTuning.LanternReach)
        {
            Lantern.GlobalPosition = Hook.GlobalPosition;
            StoryFlags.Set("hoar_lantern_hung");
        }
        var niche = Level.Markers.Values.FirstOrDefault(m => (string)m.GetMeta("kind") == "lantern_niche");
        if (niche != null && niche.GlobalPosition.DistanceTo(Lantern.GlobalPosition) <= LevelTuning.LanternReach)
        {
            Lantern.GlobalPosition = niche.GlobalPosition + Vector3.Up * 1.1f;
            StoryFlags.Set("hoar_lantern_delivered");
        }
        return true;
    }

    void GrilleTick()
    {
        if (Grille == null || GrilleBroken || !IsInstanceValid(Grille)) return;
        if (!GrilleBrittle && Cold(_grilleHost)) { GrilleBrittle = true; if (_grilleMesh != null) _grilleMesh.MaterialOverride = Brittle; }
        if (GrilleBrittle && Holder is { } who && IsInstanceValid(who) && who.GlobalPosition.DistanceTo(Grille.GlobalPosition) < Remiris.Shared.Constants.HoarGrilleBreakReach)
        {   // a shoulder or a blow: grey iron goes like old bread
            GrilleBroken = true;
            Grille.QueueFree(); Grille = null;
        }
    }
}
