using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.Characters;
using Remiris.Field;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.AI;

public enum AiState { Idle, Patrol, Suspicious, Search, Chase, GiveUp, Circle, Approach, Windup, Strike, Recover, Stunned, Staggered, Dead }

/// <summary>
/// v5.2 first enemy AI (graybox, data-driven by <see cref="EnemyDefs"/>, numbers PROTOTYPE).
/// A RigidBody3D (so Draw wells, Thrum repel, blasts and melee shoves move it like the dummies) with a StatusHost
/// (stun / burn / frost come from the existing status rules: burn only catches if its gear material is flammable,
/// frost damage only on organics) and a HealthComponent (lock-on, Volt chains and melee find it like any target).
///   Stealth half (shared with the Prologue Thralls): Patrol -> Suspicious -> Search -> Chase -> GiveUp -> Patrol,
///   driven by <see cref="Perception"/> (sight cone + hearing; hide spots and mist break sight).
///   Combat half (melee kinds): Chase -> Circle (strafe at CircleRadius) -> Approach -> Windup (telegraph: red glow,
///   claw raised, "!!") -> Strike -> Recover (open to punish) -> Circle.
///   Reactions: stunned / frozen = Stunned (cancels a windup); burn catching, a big shove or standing in a gravity
///   field = Staggered (no footing); chilled = slower; damage while unaware = instant chase.
/// </summary>
public partial class EnemyAI : RigidBody3D, IPushReactive
{
    /// <summary>PROTOTYPE: a power's push on an enemy is boosted so it reads on a 75-140 kg body (Thrum max 45 N*s x6).</summary>
    public const float PushGain = 6f;
    public int Pushes { get; private set; }
    public void OnPushed(Vector3 impulse, string source)
    {
        if (State == AiState.Dead) return;
        Pushes++;
        var flat = new Vector3(impulse.X, 0, impulse.Z);
        ApplyCentralImpulse(flat * (PushGain - 1f) + Vector3.Up * Mass * 1.2f);
        React("shoved", 0.6f);
    }

    public EnemyDef Def { get; private set; }
    public AiState State { get; private set; } = AiState.Patrol;
    public readonly Perception Sense = new();
    public HealthComponent Health { get; private set; }
    public StatusHost Host { get; private set; }
    public List<Vector3> Loop = new();
    public IStealthTarget Target;
    public string Tag = "";

    public event Action<EnemyAI> OnCaught;
    /// <summary>v5.3 prologue Thrall: an attack landed on the child (Lunge, or Grab on a stunned child). The director decides the cost.</summary>
    public event Action<EnemyAI, ThrallAttack> OnAttackLanded;
    /// <summary>A kit move connected: (foe, move, target, hurt = the target lost health, not blocked, parried or dodged).</summary>
    public event Action<EnemyAI, FoeMove, Node3D, bool> OnMoveHit;
    /// <summary>Added to the steering goal each physics step (a Skirler's erratic darts).</summary>
    public Vector3 SteerAdd;
    /// <summary>12/30: a beast the Cult has caught and not yet corrupted: nothing keeps it off cultists.</summary>
    public bool Unturned;
    /// <summary>12/30: asleep in the cold (Levels/BreakInCold.cs): nobody's quarry until it wakes.</summary>
    public bool Asleep;
    /// <summary>A Cult human (cultist, handler): corrupted beasts and thralls never turn on it (Oriid 12/04).</summary>
    public bool CultKin => Def != null && !Def.IsThrall && Def.Id is "cultist" or "handler" && !(Tag ?? "").Contains("raider") && !(Tag ?? "").Contains("guard");
    /// <summary>When above 0, replaces the body's acceleration (a Hulk's charge launches hard).</summary>
    public float AccelOverride;
    /// <summary>v5.3: holding a grabbed child (the director pins it; the escape prompt runs).</summary>
    public bool Holding;
    /// <summary>v5.3: thrown off by a successful escape.</summary>
    public ThrallAttack LastAttackKind { get; private set; }
    public int PullOuts { get; private set; }
    public int StuckRecoveries { get; private set; }
    /// <summary>v9 AI r9: times a foe pinned in one spot gave up on sidesteps and backed away round (all foes).</summary>
    public static int StuckEscalations { get; private set; }
    /// <summary>v9 AI r10: foes that dropped out of the world (no ground under them) and were put back where they last
    /// stood (all foes). A test that sees this go up is running its foes over a hole.</summary>
    public static int FellOut { get; private set; }
    public static float FallDepth = 25f;
    Vector3 _safeAt; bool _hasSafe; float _safeT; int _falls;
    void FallGuard(float d)
    {
        if (Freeze || State == AiState.Dead || GravityScale == 0f) return;
        var p = GlobalPosition;
        if (_hasSafe && p.Y < _safeAt.Y - FallDepth)
        {
            FellOut++; _falls++;
            AiDecisionLog.Note("stuck", $"{Name} fell out of the world at {p}; put back at {_safeAt}");
            GlobalPosition = _safeAt + Vector3.Up * 0.3f; LinearVelocity = Vector3.Zero;
            if (_falls >= 3) GravityScale = 0f;   // a hole where it stood: hold it there rather than fall for ever (logged)
            return;
        }
        if ((_safeT -= d) > 0f) return;
        _safeT = 0.5f;
        if (Mathf.Abs(LinearVelocity.Y) < 0.5f) { _safeAt = p; _hasSafe = true; }
    }
    public static float StuckPocket = 2f, StuckRunGap = 6f; public static int StuckEscalateAfter = 2;
    public static float StuckAtTarget = 1.5f;   // PROTOTYPE m past its radius: a foe this close to its target is crowding, not stuck (r11e)
    public static float StuckOutBack = 5f, StuckOutSide = 4f;
    int _stuckRun; Vector3 _stuckAnchor, _outGoal; float _sinceStuck = 99f, _outT;
    /// <summary>v5.3: the Thrall is going for the hide spot it saw the child crawl into (ignores "hidden").</summary>
    public bool PullingOut => Def.IsThrall && Target != null && Sense.SawHide != null && Target.Hidden;
    public readonly HashSet<AiState> Visited = new();
    public readonly Dictionary<string, int> Reactions = new();
    public int Attacks { get; private set; }
    public int Hits { get; private set; }
    public int Windups { get; private set; }
    public int WindupsInterrupted { get; private set; }
    public int Catches { get; private set; }
    public float StateTime { get; private set; }
    /// <summary>v9 round 5: the length of the windup now running (the animation driver lines the clip's hit up with it).</summary>
    public float WindupLen { get; private set; }
    /// <summary>Seconds of the windup still to run (0 outside one).</summary>
    public float WindupLeft => State == AiState.Windup ? Mathf.Max(0f, _t) : 0f;
    /// <summary>1/1: real seconds until the blow lands. A chilled or wet foe winds up slower, and the fight bot, counting from the start, dodged long before the blow.</summary>
    public float WindupSeconds => WindupLeft / Mathf.Max(0.05f, SpeedFactor);
    public string LastReaction { get; private set; } = "";
    public Vector3 Forward => new(-Mathf.Sin(_yaw), 0, -Mathf.Cos(_yaw));
    public Vector3 Eye => GlobalPosition + Vector3.Up * (Def.Height * 0.85f);
    public bool Telegraphing => State == AiState.Windup;
    public bool ConeDrawn => _cone != null && _cone.Visible;
    public float Yaw => _yaw;
    /// <summary>Tests: turn the body to a yaw at once.</summary>
    public void SetYawForTest(float yaw) => _yaw = yaw;

    float _yaw, _t, _cooldown, _staggerT, _searchLook;
    int _wp;
    /// <summary>The point of its beat it is walking to.</summary>
    public int LoopAt => _wp;
    /// <summary>12/30: a guard on a beat a player can learn: its pace (x PatrolSpeed) and the seconds it stands at each point.</summary>
    public float BeatPace = 1f, BeatStand;
    /// <summary>Seconds it still stands at the point it has just reached.</summary>
    public float BeatLeft { get; private set; }
    Vector3 _desired, _lastSet, _moveTarget;
    bool _drive = true, _hitDone;
    int _circleDir = 1;
    readonly RandomNumberGenerator _rng = new();
    StandardMaterial3D _mat, _coneMat;
    Label3D _label;
    MeshInstance3D _claw, _cone;
    /// <summary>M4. A parry drops the weapon on the body. 0 is ready.</summary>
    public float PostureShown => _claw == null ? 0f : _claw.Rotation.X;
    float _deathT = -1f;
    AiState _resume = AiState.Chase;

    public static EnemyAI Spawn(Node parent, string defId, Vector3 feet, float yaw, IEnumerable<Vector3> loop = null, string tag = "")
    {
        var e = new EnemyAI { Name = $"{defId}_{_serial++}" };
        e.Init(EnemyDefs.Get(defId));
        e.Tag = tag;
        if (loop != null) e.Loop = loop.ToList();
        e._yaw = yaw;
        e.Position = feet + Vector3.Up * 0.05f;
        parent.AddChild(e);
        e.GlobalPosition = feet + Vector3.Up * 0.05f;
        Remiris.Art.ProxyFoe.Dress(e);   // v9 art swap (DRAFT): animated proxy body, visuals only
        return e;
    }
    static int _serial;

    void Init(EnemyDef def)
    {
        Def = def;
        Mass = def.Mass;
        AxisLockAngularX = AxisLockAngularY = AxisLockAngularZ = true;
        CanSleep = false;
        ContinuousCd = true;
        PhysicsMaterialOverride = new PhysicsMaterial { Friction = 0.2f };
        AddToGroup("enemy");
        var shape = new CollisionShape3D { Shape = new CapsuleShape3D { Radius = def.Radius, Height = Mathf.Max(def.Height, def.Radius * 2f + 0.1f) } };
        shape.Position = Vector3.Up * Mathf.Max(def.Height, def.Radius * 2f + 0.1f) * 0.5f;
        AddChild(shape);
        _mat = new StandardMaterial3D { AlbedoColor = new Color(def.ColorHex), Roughness = 0.8f };
        if (def.IsThrall) BuildThrallBody(def);
        else
        {
            var body = new MeshInstance3D
            {
                Mesh = def.Height < 1.5f
                ? new BoxMesh { Size = new Vector3(def.Radius * 1.7f, def.Height * 0.8f, def.Radius * 3.2f) }
                : new CapsuleMesh { Radius = def.Radius, Height = def.Height },
                MaterialOverride = _mat
            };
            body.Position = Vector3.Up * def.Height * 0.5f;
            AddChild(body);
            var head = new MeshInstance3D { Mesh = new SphereMesh { Radius = def.Radius * 0.6f, Height = def.Radius * 1.2f }, MaterialOverride = _mat };
            head.Position = new Vector3(0, def.Height * 0.85f, -def.Radius * (def.Height < 1.5f ? 1.7f : 0.3f));
            AddChild(head);
            var eyeMat = new StandardMaterial3D { AlbedoColor = new Color(1f, 0.75f, 0.3f), EmissionEnabled = true, Emission = new Color(1f, 0.6f, 0.2f), EmissionEnergyMultiplier = 2f };
            foreach (float sx in new[] { -0.12f, 0.12f })
            {
                var eye = new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.05f, Height = 0.1f }, MaterialOverride = eyeMat };
                eye.Position = head.Position + new Vector3(sx, 0.05f, -def.Radius * 0.55f);
                AddChild(eye);
            }
            if (def.Id == "handler")
            {   // hood + a small hand lantern (the cult's low ranks)
                var hood = new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.02f, BottomRadius = 0.26f, Height = 0.45f }, MaterialOverride = _mat };
                hood.Position = new Vector3(0, def.Height + 0.08f, 0); AddChild(hood);
                var lantern = new MeshInstance3D
                {
                    Mesh = new SphereMesh { Radius = 0.09f, Height = 0.18f },
                    MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(1f, 0.7f, 0.3f), EmissionEnabled = true, Emission = new Color(1f, 0.6f, 0.2f), EmissionEnergyMultiplier = 3f }
                };
                lantern.Position = new Vector3(0.42f, 0.95f, -0.2f); AddChild(lantern);
            }
        }
        _claw = new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.14f, 0.14f, 0.9f) }, MaterialOverride = _mat };
        _claw.Position = new Vector3(def.Radius + 0.1f, def.Height * 0.6f, -0.3f);
        AddChild(_claw);
        _coneMat = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            AlbedoColor = new Color(1f, 0.85f, 0.3f, 0.10f),
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            NoDepthTest = false
        };
        _cone = new MeshInstance3D { Name = "SightCone", Mesh = BuildCone(def), MaterialOverride = _coneMat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false };
        _cone.Position = Vector3.Up * 0.07f;
        AddChild(_cone);
        _label = new Label3D { FontSize = 44, OutlineSize = 10, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, NoDepthTest = true, Position = Vector3.Up * (def.Height + 0.7f) };
        AddChild(_label);
        Health = new HealthComponent { Name = "HealthComponent", MaxHealth = def.MaxHealth };
        AddChild(Health);
        Host = new StatusHost { Name = "StatusHost", Material = def.Gear, Organic = def.Organic, LabelHeight = def.Height + 0.8f };   // v9 playtest: above the posture bar (H+0.35) and the tell "!" (H+0.55)
        AddChild(Host);
        _rng.Seed = (ulong)(_serial * 7919 + 17);
    }

    // ---- v5.4 Thrall of the Unknown placeholder: goat-like, sludge-coated; upright walk, on all fours to charge / lunge
    public enum ThrallPose { Upright, AllFours }
    public enum ThrallKind { None, Basic, Warden, PackHunter, Hulk }
    public ThrallKind Kind => Def.Id switch
    {
        "thrall" => ThrallKind.Basic,
        "thrall_warden" or "thrall_paviser" or "thrall_herald" => ThrallKind.Warden,   // the ranks are Warden variants
        "thrall_pack" => ThrallKind.PackHunter,
        "thrall_hulk" or "thrall_hulk_claw" or "thrall_hulk_shield" => ThrallKind.Hulk,   // Oriid 12/04: three left hands
        _ => ThrallKind.None,
    };
    /// <summary>Warden: times it was provoked by the kid inside its provoke radius (10 m sprinting, 4 m otherwise).</summary>
    public int Provoked { get; private set; }
    public float ProvokeRadius => Target != null && Target.Sprinting ? StealthTuning.WardenProvokeSprinting : StealthTuning.WardenProvokeWalking;
    /// <summary>Pack Hunter: which side of its lead it trails on (-1 / +1).</summary>
    public int FollowSide = 1;
    public int Bites { get; private set; }
    // ---- v5.4 lore hooks (placeholder behaviour)
    /// <summary>Warden (Halo-Elite placeholder): Offense advances and attacks; Defense holds, guards (crouched, spear upright) and takes reduced damage.</summary>
    public enum WardenStance { Offense, Defense }
    public WardenStance Stance { get; private set; } = WardenStance.Offense;
    public int StanceSwitches { get; private set; }
    float _guardT;
    /// <summary>Seconds this Warden has kept its guard up under blows since it last swung (capped by WardenGuardMaxHold).</summary>
    public float GuardHeld { get; private set; }
    /// <summary>v5.5.1: seconds left of a broken guard (after the kid parries a Warden) - it can't go into Defense.</summary>
    public float GuardBrokenT { get; set; }
    /// <summary>Hulk: the Warden it is chained to (null = free). While that Warden lives the Hulk stays within the leash radius.</summary>
    public EnemyAI ChainedTo;
    public bool Leashed => ChainedTo != null && IsInstanceValid(ChainedTo) && ChainedTo.State != AiState.Dead;
    /// <summary>Hulk: its Warden died - leash broken, rampaging (faster, charges the nearest target, friend or foe).</summary>
    public bool Unleashed { get; private set; }
    public int Rampages { get; private set; }
    public int RampageHits { get; private set; }
    public Node3D RampageTarget { get; private set; }
    float _rampCd;
    MeshInstance3D _chain, _looseChain, _tell;
    StandardMaterial3D _tellMat;
    public bool ChainVisible => _chain?.Visible ?? false;
    public float ChainLength => _chain != null && _chain.Visible ? _chain.Scale.Z : 0f;
    public bool LooseChainVisible => _looseChain?.Visible ?? false;
    /// <summary>Hulk: the red ground ring (its strike reach) shown during the windup.</summary>
    public bool TellVisible => _tell?.Visible ?? false;
    public float TellRadius => Def.AttackReach + 0.5f;
    public ThrallPose Pose { get; private set; } = ThrallPose.Upright;
    public int PoseSwitches { get; private set; }
    /// <summary>Forces the charge pose (cutscene: Thralls burst out of the breach on all fours).</summary>
    public bool ForceAllFours;
    Node3D _upright, _allFours;
    public bool UprightVisible => _upright?.Visible ?? false;
    public bool AllFoursVisible => _allFours?.Visible ?? false;

    void BuildThrallBody(EnemyDef def)
    {
        _mat.Roughness = 0.25f; _mat.Metallic = 0.15f;   // wet sludge sheen
        // thrall_roles_v4 (Framer): same goat skull, black sludge, violet shimmer and pale eyes across the family
        var eyeMat = new StandardMaterial3D { AlbedoColor = new Color(0.92f, 0.95f, 1f), EmissionEnabled = true, Emission = new Color(0.85f, 0.9f, 1f), EmissionEnergyMultiplier = 2.2f };
        var hornMat = new StandardMaterial3D { AlbedoColor = new Color(0.30f, 0.27f, 0.25f), Roughness = 0.75f };   // dark ridged ram horns
        var boneMat = new StandardMaterial3D { AlbedoColor = new Color(0.84f, 0.80f, 0.72f), Roughness = 0.8f };    // pale skull / boar head, tusks
        var dripMat = new StandardMaterial3D { AlbedoColor = new Color(0.32f, 0.16f, 0.48f), Roughness = 0.1f, Metallic = 0.2f, EmissionEnabled = true, Emission = new Color(0.45f, 0.2f, 0.75f), EmissionEnergyMultiplier = 0.9f };   // violet shimmer
        var coatMat = new StandardMaterial3D { AlbedoColor = new Color(0.08f, 0.075f, 0.1f), Roughness = 0.9f };     // Warden's long coat
        var ironMat = new StandardMaterial3D { AlbedoColor = new Color(0.22f, 0.22f, 0.24f), Metallic = 0.8f, Roughness = 0.45f };
        var kind = def.Id switch { "thrall_pack" => ThrallKind.PackHunter, "thrall_hulk" or "thrall_hulk_claw" or "thrall_hulk_shield" => ThrallKind.Hulk, "thrall_warden" or "thrall_paviser" or "thrall_herald" => ThrallKind.Warden, _ => ThrallKind.Basic };
        bool hulk = kind == ThrallKind.Hulk, pack = kind == ThrallKind.PackHunter;
        Node3D Build(string name, bool four)
        {
            var root = new Node3D { Name = name };
            AddChild(root);
            // upright: a tall capsule; on all fours: a lower, longer capsule lying along the body (-Z = forward).
            // Pack Hunter = leaner / smaller; Hulk = boar-like: a wide, low capsule with tusks.
            float r = hulk ? 0.55f : pack ? 0.25f : 0.3f;
            float hUp = hulk ? 1.45f : pack ? 1.45f : 1.7f, hFour = hulk ? 2.3f : pack ? 1.7f : 1.95f;
            float yFour = hulk ? 0.62f : pack ? 0.45f : 0.55f;
            var body = new MeshInstance3D { Mesh = four ? new CapsuleMesh { Radius = r + 0.02f, Height = hFour } : new CapsuleMesh { Radius = r, Height = hUp }, MaterialOverride = _mat, Name = "Body" };
            body.Position = four ? new Vector3(0, yFour, 0.05f) : new Vector3(0, hUp * 0.5f, 0);
            if (four) body.Rotation = new Vector3(Mathf.Pi / 2f, 0, 0);
            if (hulk) body.Scale = new Vector3(1.35f, 1f, 1f);
            root.AddChild(body);
            var headAt = four ? new Vector3(0, yFour + 0.23f, -(hFour * 0.5f + 0.1f)) : new Vector3(0, hUp - 0.08f, -0.1f);
            if (hulk)
            {   // boar tusks, curving up out of the snout
                foreach (float sx in new[] { -1f, 1f })
                {
                    var tusk = new MeshInstance3D { Name = sx < 0 ? "Tusk0" : "Tusk1", Mesh = new CylinderMesh { TopRadius = 0.01f, BottomRadius = 0.06f, Height = 0.42f }, MaterialOverride = boneMat };
                    tusk.Position = headAt + new Vector3(0.16f * sx, -0.08f, -0.32f);
                    tusk.Rotation = new Vector3(-0.5f, 0, 0.35f * sx);
                    root.AddChild(tusk);
                }
            }
            if (hulk)
            {   // iron collar (the Warden's chain hooks on here)
                var collar = new MeshInstance3D { Name = "Collar", Mesh = new CylinderMesh { TopRadius = 0.36f, BottomRadius = 0.36f, Height = 0.12f }, MaterialOverride = ironMat };
                collar.Position = headAt + new Vector3(0, -0.12f, 0.22f); collar.Rotation = new Vector3(four ? 1.1f : 0.3f, 0, 0);
                root.AddChild(collar);
            }
            if (kind == ThrallKind.Warden)
            {   // tall and clothed: a long coat (skirt cone) over the body
                var coat = new MeshInstance3D { Name = "Coat", Mesh = new CylinderMesh { TopRadius = 0.34f, BottomRadius = 0.5f, Height = four ? 0.9f : 1.15f }, MaterialOverride = coatMat };
                coat.Position = four ? new Vector3(0, yFour + 0.05f, 0.55f) : new Vector3(0, 0.75f, 0.02f);
                if (four) coat.Rotation = new Vector3(Mathf.Pi / 2f - 0.3f, 0, 0);
                root.AddChild(coat);
            }
            if (kind == ThrallKind.Warden)
            {   // placeholder sword / spear: a stick carried at the side, levelled forward when it charges
                var spear = new MeshInstance3D
                {
                    Name = "Spear",
                    Mesh = new BoxMesh { Size = new Vector3(0.06f, 0.06f, 2.1f) },
                    MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.45f, 0.36f, 0.25f), Roughness = 0.8f }
                };
                spear.Position = four ? new Vector3(0.38f, yFour + 0.15f, -0.6f) : new Vector3(0.42f, 1.05f, -0.1f);
                spear.Rotation = four ? Vector3.Zero : new Vector3(Mathf.Pi / 2f - 0.12f, 0, 0);
                root.AddChild(spear);
                if (!four) _spearUp = spear;
                var tip = new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.12f, 0.03f, 0.25f) }, MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.7f, 0.72f, 0.75f), Metallic = 0.8f, Roughness = 0.3f } };
                tip.Position = new Vector3(0, 0, -1.15f); spear.AddChild(tip);
            }
            var head = new MeshInstance3D { Name = "Skull", Mesh = new SphereMesh { Radius = hulk ? 0.27f : 0.2f, Height = hulk ? 0.5f : 0.4f }, MaterialOverride = boneMat, Position = headAt };
            root.AddChild(head);
            var snout = new MeshInstance3D { Mesh = new BoxMesh { Size = hulk ? new Vector3(0.3f, 0.24f, 0.3f) : new Vector3(0.14f, 0.14f, 0.3f) }, MaterialOverride = boneMat, Position = headAt + new Vector3(0, -0.06f, hulk ? -0.24f : -0.22f) };
            root.AddChild(snout);
            foreach (float sx in new[] { -1f, 1f })
            {   // simple goat horns: tapered cylinders curving up and back (Hulk: a boar head, no horns)
                if (!hulk)
                {
                    var horn = new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.012f, BottomRadius = 0.075f, Height = pack ? 0.36f : 0.52f }, MaterialOverride = hornMat };
                    horn.Position = headAt + new Vector3(0.11f * sx, 0.2f, 0.05f);
                    horn.Rotation = new Vector3(0.75f, 0, -0.45f * sx);
                    root.AddChild(horn);
                }
                var eye = new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.04f, Height = 0.08f }, MaterialOverride = eyeMat, Position = headAt + new Vector3(0.09f * sx, 0.04f, -0.17f) };
                root.AddChild(eye);
            }
            for (int i = 0; i < 4; i++)
            {   // sludge drips
                var drip = new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.07f, Height = 0.2f }, MaterialOverride = dripMat };
                drip.Position = four ? new Vector3((i % 2 == 0 ? -0.25f : 0.25f), 0.3f, -0.6f + i * 0.4f) : new Vector3((i % 2 == 0 ? -0.27f : 0.27f), 0.5f + i * 0.25f, 0.05f);
                root.AddChild(drip);
            }
            return root;
        }
        _upright = Build("Upright", false);
        _allFours = Build("AllFours", true);
        _allFours.Visible = false;
        if (hulk)
        {   // leash chain to its Warden (a top-level line stretched each frame), a loose dangling chain once unleashed,
            // and the readable-windup tell: a red ground ring showing its strike reach
            _chain = new MeshInstance3D { Name = "Chain", TopLevel = true, Visible = false, Mesh = new BoxMesh { Size = new Vector3(0.1f, 0.1f, 1f) }, MaterialOverride = ironMat };
            AddChild(_chain);
            _looseChain = new MeshInstance3D { Name = "LooseChain", Visible = false, Mesh = new BoxMesh { Size = new Vector3(0.07f, 0.9f, 0.07f) }, MaterialOverride = ironMat, Position = new Vector3(0.1f, 0.75f, -0.9f), Rotation = new Vector3(0.25f, 0, 0.2f) };
            AddChild(_looseChain);
            float tr = def.AttackReach + 0.5f;
            _tellMat = new StandardMaterial3D { AlbedoColor = new Color(1f, 0.1f, 0.05f, 0.35f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, CullMode = BaseMaterial3D.CullModeEnum.Disabled };
            _tell = new MeshInstance3D { Name = "WindupTell", Visible = false, Mesh = new CylinderMesh { TopRadius = tr, BottomRadius = tr, Height = 0.03f, RadialSegments = 32 }, MaterialOverride = _tellMat, Position = new Vector3(0, 0.06f, 0) };
            AddChild(_tell);
        }
    }
    MeshInstance3D _spearUp;

    void UpdatePose()
    {
        if (_upright == null) return;
        bool four = ForceAllFours || State is AiState.Chase or AiState.Approach or AiState.Windup or AiState.Strike or AiState.Recover;
        if (Kind == ThrallKind.Hulk && State == AiState.Windup && !ForceAllFours) four = false;   // readable: the Hulk rears up before it charges
        if (Kind == ThrallKind.Warden && Stance == WardenStance.Defense && !ForceAllFours) four = false; // guards upright, crouched
        var want = four ? ThrallPose.AllFours : ThrallPose.Upright;
        if (want != Pose) { Pose = want; PoseSwitches++; }
        _upright.Visible = Pose == ThrallPose.Upright;
        _allFours.Visible = Pose == ThrallPose.AllFours;
        if (Kind == ThrallKind.Warden)
        {   // Defense: crouched, spear held upright as a guard; Offense: tall, spear levelled forward
            bool def = Stance == WardenStance.Defense;
            _upright.Scale = new Vector3(1f, def ? 0.82f : 1f, 1f);
            if (_spearUp != null) _spearUp.Rotation = new Vector3(def ? Mathf.Pi / 2f - 0.05f : Mathf.Pi / 2f - 0.75f, 0, 0);
        }
        if (Kind == ThrallKind.Hulk)
        {
            _upright.Scale = State == AiState.Windup ? new Vector3(1.1f, 1.18f, 1.1f) : Vector3.One;
            _tell.Visible = State == AiState.Windup;
            if (_tell.Visible) _tellMat.AlbedoColor = (CurrentPeril != Remiris.AI.Peril.None ? Remiris.Core.CombatAssists.Perilous : Remiris.Core.CombatAssists.Ordinary) with { A = 0.25f + 0.2f * Mathf.Sin(StateTime * 18f) };   // 12/04: follows the tell colour set
            _looseChain.Visible = Unleashed;
            _chain.Visible = Leashed;
            if (Leashed)
            {
                var a = GlobalPosition + Vector3.Up * 1.0f; var b = ChainedTo.GlobalPosition + Vector3.Up * 1.0f;
                float len = Mathf.Max(0.05f, a.DistanceTo(b));
                _chain.GlobalPosition = (a + b) * 0.5f;
                if (len > 0.1f) _chain.LookAt(b, Mathf.Abs((b - a).Normalized().Dot(Vector3.Up)) > 0.98f ? Vector3.Forward : Vector3.Up);
                _chain.Scale = new Vector3(1f, 1f, len);
            }
        }
    }

    // ---- v5.4 groups + cult handlers
    /// <summary>Thrall group this enemy belongs to (main-path danger); "" = a hub loop Thrall.</summary>
    public string Group = "";
    /// <summary>Handler: the Thrall it escorts (follows ~3 m behind).</summary>
    public EnemyAI Lead;
    public bool IsHandler => Def.Id == "handler";
    public int Alerts { get; private set; }
    /// <summary>Handler spotted the kid: (handler, last-known position). The director wakes the handler's Thralls.</summary>
    public event Action<EnemyAI, Vector3> OnAlert;
    float _alertCd;
    /// <summary>Waypoint index this enemy starts its loop at (so a group's Thralls spread round the loop).</summary>
    public int LoopStart;

    /// <summary>Handler brain: follow the lead Thrall, watch for the kid, shout to the group when it is seen. No attacks.</summary>
    void HandlerTick(float d)
    {
        _alertCd -= d;
        if (Sense.Awareness >= 1f && Sense.Sees && _alertCd <= 0f)
        {
            Alerts++; _alertCd = StealthTuning.HandlerAlertCooldown;
            Enter(AiState.Chase);
            Remiris.Audio.AiSfx.Play(Remiris.Audio.AiSfx.Archetype(this), "alert", GlobalPosition);
            OnAlert?.Invoke(this, Sense.LastKnown);
        }
        float sp = Def.PatrolSpeed;
        if (State == AiState.Chase)
        {   // keeps pointing / closing in slowly, then back to escort duty once the kid is lost
            if (Sense.HasLastKnown) { if (Flat(Sense.LastKnown - GlobalPosition).Length() > 5f) MoveTo(Sense.LastKnown, Def.ChaseSpeed); else FaceTo(Sense.LastKnown, d); }
            if (Sense.SinceSeen > Def.LoseSightTime + 2f) Enter(AiState.Patrol);
            return;
        }
        if (Sense.Awareness >= Def.SuspiciousAt && Sense.HasLastKnown) { if (State != AiState.Suspicious) Enter(AiState.Suspicious); FaceTo(Sense.LastKnown, d); return; }
        if (State == AiState.Suspicious) Enter(AiState.Patrol);
        if (Lead != null && IsInstanceValid(Lead))
        {
            var spot = Lead.GlobalPosition - Lead.Forward * StealthTuning.HandlerFollowGap;
            if (Flat(spot - GlobalPosition).Length() > 1.0f) MoveTo(spot, Mathf.Min(sp * 1.3f, Def.ChaseSpeed)); else FaceTo(Lead.GlobalPosition, d);
        }
    }

    /// <summary>v5.4: a handler shouted - run at the spot the kid was seen (counts as a sighting at that point).</summary>
    public bool AlertTo(Vector3 p)
    {
        if (Dormant || Blind || _frozenByDirector || Holding || State is AiState.Dead or AiState.Stunned or AiState.Windup or AiState.Strike or AiState.Recover) return false;
        Sense.LastKnown = p; Sense.HasLastKnown = true; Sense.Awareness = 1f; Sense.SinceSeen = 0f;
        Alerted++;
        Remiris.Audio.AiSfx.Play(Remiris.Audio.AiSfx.Archetype(this), "alert", GlobalPosition);
        if (State != AiState.Chase) Enter(AiState.Chase);
        return true;
    }
    public int Alerted { get; private set; }

    /// <summary>v5.4: a fixed-length stun (the skill-check escape stuns the grabbing Thrall 3 s).</summary>
    public void StunFor(float seconds) { _forcedStunT = Mathf.Max(_forcedStunT, seconds); Holding = false; }
    public float ForcedStunLeft => _forcedStunT;
    float _forcedStunT;

    static ArrayMesh BuildCone(EnemyDef def)
    {
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        float half = Mathf.DegToRad(def.SightHalfAngleDeg); int n = 18; float r = def.SightRange;
        for (int i = 0; i < n; i++)
        {
            float a0 = -half + 2 * half * i / n, a1 = -half + 2 * half * (i + 1) / n;
            st.AddVertex(Vector3.Zero);
            st.AddVertex(new Vector3(Mathf.Sin(a0) * r, 0, -Mathf.Cos(a0) * r));
            st.AddVertex(new Vector3(Mathf.Sin(a1) * r, 0, -Mathf.Cos(a1) * r));
        }
        return st.Built();
    }

    /// <summary>Nearest registered player, or the single player in the group when the roster is empty.</summary>
    public IStealthTarget ChooseTarget()
    {
        var near = Remiris.Coop.PlayableRoster.Nearest(GlobalPosition);
        if (near != null) return near;
        return Remiris.Coop.PlayableRoster.Seat1(GetTree()) as IStealthTarget ?? GetTree()?.GetFirstNodeInGroup("player") as IStealthTarget;
    }

    public override void _Ready()
    {
        Health.OnDeath += _ =>
        {
            Remiris.Audio.AiSfx.Play(Remiris.Audio.AiSfx.Archetype(this), "death", GlobalPosition);
            if (Kind == ThrallKind.Warden) Morale.WardenDied(this);
            else Morale.AllyDied(this);
            Enter(AiState.Dead);
            ShakeGlints();   // plan phase 2 (12/10): beaten foes shake a few glints loose (EnemyAIGlints.cs)
        };
        Morale.Of(this);
        HookGlints();
        Health.OnDamaged += (amt, _) => { if (amt > 0f && !Health.IsDead) Remiris.Audio.AiSfx.Play(Remiris.Audio.AiSfx.Archetype(this), "hurt", GlobalPosition); };
        if (Kind == ThrallKind.Warden)
        {   // Defense stance takes reduced damage; taking damage drops it into Defense for a beat
            Health.IncomingMultiplier = WardenIncoming;   // v5.5: Defense also blocks quick casts (see EnemyAIHearing)
            Health.OnDamaged += (amt, src) => { if (GuardHeld < StealthTuning.WardenGuardMaxHold) _guardT = StealthTuning.WardenGuardTime; };
        }
        Health.OnDamaged += (amt, src) =>
        {
            if (State is AiState.Idle or AiState.Patrol or AiState.Suspicious or AiState.Search or AiState.GiveUp) { Target ??= ChooseTarget(); Sense.Awareness = 1f; if (Target != null) { Sense.LastKnown = Target.Body.GlobalPosition; Sense.HasLastKnown = true; } Enter(AiState.Chase); }
            float bonus = Remiris.World.FieldChemistry.ShatterFrozen(Host, amt);
            if (bonus > 0f) Health.Damage(bonus, src);
            if (src == this || src == null) _dotSum += amt;   // playtest r4: burn and poison ticks add up into one number a second
            else DamageNumberSafe(amt);
        };
        Host.OnStatusChanged += (h, id, added) =>
        {
            if (!added || State == AiState.Dead) return;
            Remiris.Audio.SoundPass.StatusOn(this, id);   // sound pass 12/10
            if (id == StatusIds.Burn) React("burn", 0.45f);
        };
        SetupPowerReactions();
        SetupWounds();
        EnemyRole.AttachFor(this);
        BeastTribe.AttachFor(this);
        FaunaFight.AttachFor(this);
        if (Hand != HulkHand.Bare) SetMeta("hulk_hand", Hand == HulkHand.Claw ? "claw" : "shield");   // quests thread RunStats: the Hulk's left hand
        Target ??= ChooseTarget();
        if (Loop.Count == 0) Loop.Add(GlobalPosition);
        _wp = 0;
        Enter(Def.IsThrall || Loop.Count > 1 ? AiState.Patrol : AiState.Idle);
    }

    float _dotSum, _dotT;
    /// <summary>Damage over time shown so far as one number a second (tests).</summary>
    public int DotNumbers { get; private set; }
    void DotNumbers_(float d)
    {
        _dotT += d;
        if (_dotT < Constants.DotNumberEvery) return;
        _dotT = 0f;
        if (_dotSum < 0.5f) { _dotSum = 0f; return; }
        DamageNumberSafe(_dotSum); DotNumbers++;
        _dotSum = 0f;
    }

    void DamageNumberSafe(float amt)
    {
        var world = GetTree().CurrentScene ?? GetParent();
        Remiris.Feedback.DamageNumber.Spawn(world, GlobalPosition + Vector3.Up * (Def.Height + 0.9f), amt, amt >= Remiris.Feedback.FeedbackCatalog.HeavyHitDamage);
    }

    public void Enter(AiState s)
    {
        if (State == AiState.Dead && s != AiState.Patrol) return;
        if (State == AiState.Windup && s != AiState.Strike) { WindupsInterrupted++; }
        var from = State;
        if (s != AiState.Search) _lostSight = false;
        State = s; StateTime = 0f; Visited.Add(s);
        if (s == AiState.Chase && from is AiState.Idle or AiState.Patrol or AiState.Suspicious or AiState.Search && IsInsideTree())
            AiNav.EnsureAround(this, GlobalPosition);   // v9 AI r10: any fight that starts in a level gets a mesh round it (cheap once covered)
        switch (s)
        {
            case AiState.Search:
                _t = Def.SearchTime; _searchLook = 0f; _moveTarget = Sense.HasLastKnown ? Sense.LastKnown : GlobalPosition;
                Sense.Awareness = Mathf.Max(Sense.Awareness, 0.5f); break;
            case AiState.Circle: _cooldown = _cooldown > 0f ? _cooldown : _rng.RandfRange(Def.CooldownMin, Def.CooldownMax) * 0.6f * Morale.Of(this).AttackSpacing; _circleDir = _rng.Randf() < 0.5f ? -1 : 1; break;
            case AiState.Approach: _t = 2.0f; break;
            case AiState.Windup:
                LeapReset();
                _t = BeginMoveWindup(Def.WindupTime) * Remiris.World.FieldChemistry.WindupMult(Host) * Remiris.Core.CombatAssists.LeadMult; _t += LandApart(_t); Windups++; WindupLen = _t;   // v9 combat: per-family moves
                if (from != AiState.Windup && Kind == ThrallKind.PackHunter)
                    Remiris.Audio.AiSfx.Play("pack", "tell", GlobalPosition);
                break;
            case AiState.Strike: _t = StrikeTimeNow; _hitDone = false; Attacks++; BeginMoveStrike(); break;
            case AiState.Recover: _t = RecoverTimeNow; _cooldown = _rng.RandfRange(Def.CooldownMin, Def.CooldownMax) * Morale.Of(this).AttackSpacing * WoundSpacing; break;
            case AiState.GiveUp: _wp = NearestWp(); Sense.Awareness = 0f; break;
            case AiState.Dead: _deathT = 0f; Sleeping = false; break;
        }
        OnEnterV55(from, s);
        OnEnterV56(from, s);
        OnEnterAware(from, s);
    }

    void React(string why, float stagger)
    {
        if (_packRush && why == "flinch" && State is (AiState.Chase or AiState.Windup)) stagger = 0f;   // 12/31: a Pack Hunter in full rush runs through a light cut (a heavy blow or a parry stops it)
        bool fresh = State != AiState.Staggered || LastReaction != why;   // count events, not frames
        LastReaction = why;
        if (fresh) Reactions[why] = Reactions.TryGetValue(why, out var n) ? n + 1 : 1;
        if (stagger > 0f && State is not (AiState.Dead or AiState.Stunned))
        {
            if (State is not AiState.Staggered) _resume = Def.IsThrall ? AiState.Search : AiState.Chase;
            _staggerT = Mathf.Max(_staggerT, stagger);
            Enter(AiState.Staggered);
        }
    }

    /// <summary>Prologue restart: back to the loop start, calm.</summary>
    public void ResetToLoop()
    {
        int s0 = Loop.Count > 0 ? LoopStart % Loop.Count : 0;
        var p = Loop.Count > 0 ? Loop[s0] : GlobalPosition;
        GlobalTransform = new Transform3D(Basis.Identity, p + Vector3.Up * 0.05f);
        LinearVelocity = Vector3.Zero; _lastSet = Vector3.Zero;
        Sense.Reset(); _wp = (s0 + 1) % Math.Max(1, Loop.Count); _forcedStunT = 0f; Holding = false;
        Host.ClearAll();
        EndInspect(false); _inspectCd = 0f;
        State = AiState.Idle; Enter(AiState.Patrol);
    }

    public void Freeze_(bool on) { _frozenByDirector = on; }
    public bool FrozenByDirector => _frozenByDirector;
    /// <summary>Prologue restart grace: patrols on, but can't sense (or catch) the child.</summary>
    public bool Blind;
    bool _frozenByDirector;

    /// <summary>Campaign boss phases raise this (1 = normal).</summary>
    public float BossSpeed = 1f;
    /// <summary>Beast tribes (AI/BeastTribes.cs): speed, turn and recovery scales, and the tribe's own kit and move weights.</summary>
    public float TribeSpeed = 1f, TurnMult = 1f;
    public Func<FoeMove, float> MoveRecoverScale;
    public Func<FoeMove[]> KitOverride;
    public Func<FoeMove, float> MoveWeight;
    public FoeMove[] KitNow => KitOverride?.Invoke() ?? FoeMoves.For(Def);
    float SpeedFactor => PartSpeedMult * BossSpeed * TribeSpeed * (Raging ? Constants.WardenRageSpeedMult : 1f) * (Host.Has(StatusIds.Chilled) ? 0.7f : 1f) * Host.SlowMultiplier * Remiris.World.Ground.EnemySpeedAt(GlobalPosition) * Remiris.World.Weather.FoeSpeed(Def.Id, GlobalPosition);   // v6 mud / Black Ice; v9 weather (Binders in rain and cold)

    // ------------------------------------------------------------------ brain
    public override void _PhysicsProcess(double delta) { long fc = Remiris.Playtest.FrameCost.Begin(); Timed_PhysicsProcess(delta); Remiris.Playtest.FrameCost.End(Remiris.Playtest.FrameCost.Ai, fc); }   // v9 perf pass: per-system meter
    void Timed_PhysicsProcess(double delta)
    {
        FallGuard((float)delta);
        AwareTick((float)delta);
        PartTick((float)delta);   // combat overhaul: hobbled legs, weakened arm
        Morale.Of(this).Pump((float)delta);
        DotNumbers_((float)delta);
        Squads.Frame(this, (float)delta);   // v9 AI 12/04: squads, shouts, fallen kin, the director (AI/Squads.cs)
        CoopRetarget((float)delta);
        if (Remiris.Shared.DebugSettings.AiOff)
        {
            _desired = Vector3.Zero;
            _drive = true;
            UpdateLook();
            return;
        }
        if (Remiris.Shared.DebugSettings.AiIgnorePlayer && Sense != null)
        {
            Sense.Sees = false;
            Sense.Awareness = 0f;
            if (State is AiState.Chase or AiState.Approach or AiState.Circle or AiState.Windup or AiState.Strike)
                Enter(AiState.Idle);
        }
        if (HazardTick((float)delta)) { UpdateLook(); return; }   // v9 AI r3: a cultist steps off bad ground (EnemyAIHazard.cs)
        if (Temper == WildTemper.None && LiveBrain.TryOwn(this, (float)delta))   // wildlife keeps its own temper (EnemyAIWild)
        {
            UpdateLook();
            return;
        }
        BaseTick(delta);
    }

    /// <summary>The base decision tick: runs whenever no yield, lapse, or leader order from <see cref="LiveBrain"/> owns the frame.</summary>
    void BaseTick(double delta)
    {
        float d = (float)delta;
        StateTime += d;
        _desired = Vector3.Zero; _drive = true;
        TickV55(d);
        if (State == AiState.Dead) { DeadTick(d); UpdateLook(); return; }
        if (_frozenByDirector || Dormant || Holding) { _drive = true; UpdateLook(); return; }
        if (GuardDutyTick(d, SpeedFactor)) { UpdateLook(); return; }   // v5.6 attack crowd: fighting a King's Guard

        // reactions first
        if (_forcedStunT > 0f) _forcedStunT -= d;
        bool stunned = Host.IsStunned || Host.Has(StatusIds.Frozen) || _forcedStunT > 0f;
        if (stunned && State != AiState.Stunned) { React(_forcedStunT > 0f ? (SlackT > 0f ? "slack" : "escape stun") : Host.IsStunned ? "stun" : "frozen", 0f); Enter(AiState.Stunned); }
        FieldZone field = null; var gp5 = GlobalPosition + Vector3.Up * 0.5f;   // a loop, not a LINQ closure each frame (v9 perf pass)
        foreach (var z in FieldZone.Active) if (IsInstanceValid(z) && z.IsGravity && z.Contains(gp5)) { field = z; break; }
        if (field != null)
        {   // Draw well = "pulled", Thrum hill = "repelled": no footing inside either (staggered while it lasts)
            if (State != AiState.Stunned && (State != AiState.Staggered || _staggerT < 0.2f)) React(field.Kind == FieldZoneKind.GravityHill ? "repelled" : "pulled", 0.25f);
            _drive = false;
        }

        Sense.HearingMovesTrack = !(Kind == ThrallKind.PackHunter && (State == AiState.Chase || State == AiState.Search && _lostSight));
        Sense.Engaged = State is AiState.Chase or AiState.Circle or AiState.Approach or AiState.Windup or AiState.Strike or AiState.Recover or AiState.Staggered;
        if (Target != null && IsInstanceValid(Target.Body) && !Blind) Sense.Tick(d, Def, this, Eye, Forward, Target);
        else Sense.Reset();

        if (Kind == ThrallKind.Warden && !Blind && Target != null && IsInstanceValid(Target.Body) && Target.Catchable && !Target.Hidden
            && State is AiState.Idle or AiState.Patrol or AiState.Suspicious or AiState.Search or AiState.GiveUp
            && Flat(Target.Body.GlobalPosition - GlobalPosition).Length() <= (Target.SneaksUp && !Sense.Sees ? Constants.SneakProvokeRadius : ProvokeRadius))
        {   // v5.4: the Warden is provoked inside its radius (sprinting nearby = 10 m, else 4 m), cone or not
            Provoked++;
            Sense.Awareness = 1f; Sense.LastKnown = Target.Body.GlobalPosition; Sense.HasLastKnown = true; Sense.SinceSeen = 0f;
            Enter(AiState.Chase);
        }
        float sf = SpeedFactor * (Unleashed ? StealthTuning.HulkRampageSpeedMult : 1f);
        float tf = sf;   // v10 fix: a pin holds the feet only; a swing and its recovery keep their own time (a Binder holding the player pinned itself and froze its own strike for seconds)
        if (PinnedT > 0f) { PinnedT -= d; sf = 0f; }   // v9 depth pass: Hoarfrost's heavy shard pins the feet; the foe can still turn and swing
        if (Kind == ThrallKind.Warden) StanceTick(d);
        if (Kind == ThrallKind.Hulk)
        {
            if (ChainedTo != null && !Leashed) Unleash();
            if (Unleashed) WorldRamTick(d);   // v9 world chemistry (OPTION): a rampaging Hulk smashes the structures it charges into
            if (Unleashed && Errand is null && RampageTick(d, sf)) { UpdateLook(); return; }
        }
        else if (Unturned && Unleashed && !Asleep && Errand is null && RampageTick(d, sf)) { UpdateLook(); return; }   // 12/30: a stolen beast out of its pen goes for the nearest body
        if (State is not (AiState.Stunned or AiState.Staggered) && NoiseTick(d, sf)) { UpdateLook(); return; }   // v5.5 rock noise
        if (IsHandler && State != AiState.Stunned && State != AiState.Staggered) { HandlerTick(d); UpdateLook(); return; }
        if (DuelTick(d)) { UpdateLook(); return; }   // 12/30: an elite behind its guard (EnemyAIDuellist.cs)
        if (EliteTick(d, sf)) { UpdateLook(); return; }   // Oriid 12/03-04: Wardens as proud leaders (EnemyAIElite.cs)
        if (Errand is null && BruteTick(d, sf)) { UpdateLook(); return; }   // Oriid 12/03: the Hulk as an armoured brute (EnemyAIBrute.cs)
        if (Errand is null && WildTick(d, sf)) { UpdateLook(); return; }   // v9 round 6: wildlife tempers (EnemyAIWild.cs)
        if (ErrandTick(sf)) { UpdateLook(); return; }   // 12/30: a guard on the way to the bell
        if (FleeTick(d, sf)) { UpdateLook(); return; }
        if (PackTick(d, sf)) { UpdateLook(); return; }   // 12/31: Pack Hunters hunt together (EnemyAIPack.cs)
        switch (State)
        {
            case AiState.Idle:
                if (Sense.Awareness >= Def.SuspiciousAt) Enter(AiState.Suspicious);
                break;
            case AiState.Patrol:
                if (Def.IsThrall && Lead != null && IsInstanceValid(Lead) && !Lead.Dormant)
                {   // v5.4 Pack Hunter: trails its lead (a Warden it escorts, or the pack's first hunter)
                    var right = Lead.Forward.Cross(Vector3.Up);
                    var spot = Lead.GlobalPosition - Lead.Forward * StealthTuning.PackFollowGap + right * FollowSide * 1.3f;
                    if (Flat(spot - GlobalPosition).Length() > 0.7f) MoveTo(spot, Mathf.Min(Def.PatrolSpeed * 1.4f, Def.ChaseSpeed) * sf);
                    else FaceTo(Lead.GlobalPosition + Lead.Forward * 4f, d);
                }
                else if (Loop.Count > 1)
                {
                    var wp = Loop[_wp];
                    if (Flat(wp - GlobalPosition).Length() < 0.8f) { _wp = (_wp + 1) % Loop.Count; BeatLeft = BeatStand; }
                    if (BeatLeft > 0f) { BeatLeft -= d; _stuckT = 0f; _stuckFrom = GlobalPosition; }   // stands there, looking the way it came in (standing is not being stuck)
                    else MoveTo(Loop[_wp], Def.PatrolSpeed * BeatPace * sf);
                }
                if (Sense.Awareness >= Def.SuspiciousAt) Enter(AiState.Suspicious);
                break;
            case AiState.Suspicious:
                if (Sense.HasLastKnown) FaceTo(Sense.LastKnown, d);
                if (Sense.Awareness >= 1f) Enter(AiState.Chase);
                else if (Sense.Awareness <= 0.02f) Enter(Loop.Count > 1 ? AiState.Patrol : AiState.Idle);
                else if (StateTime > 1.2f && !Sense.Sees) Enter(AiState.Search);
                break;
            case AiState.Search:
                if (Sense.Awareness >= 1f && Sense.Sees || PullingOut) { Enter(AiState.Chase); break; }
                if (InspectTick(d, sf)) break;   // v5.5: checking a hide spot near the noise
                if (SweepTick(d, sf)) break;     // 12/29: hunting a grown player it lost (EnemyAIAwareness.cs)
                if (Sense.Sees || Sense.Hears && !(Kind == ThrallKind.PackHunter && _lostSight)) _moveTarget = Sense.LastKnown;   // v5.5: a Hunter that lost sight searches the last-seen spot
                if (Flat(_moveTarget - GlobalPosition).Length() > 1.0f && StateTime < 14f) MoveTo(_moveTarget, Def.SearchSpeed * sf);
                else { _searchLook += d; _yaw += d * 1.6f; _t -= d; }
                if (_t <= 0f) Enter(AiState.GiveUp);
                break;
            case AiState.Chase:
                bool pull = PullingOut;
                if (Sense.Sees || pull) Sense.Awareness = 1f;
                if (Sense.SinceSeen > Def.LoseSightTime && !pull) { _lostSight = true; LostSightSearches++; Enter(AiState.Search); break; }
                // v5.5 (Oriid): out of sight, a Pack Hunter runs to where it last SAW the kid (hearing doesn't steer it straight to you)
                var goal = Sense.Sees || pull ? Target.Body.GlobalPosition : Sense.LastKnown;   // (a Pack Hunter's LastKnown isn't moved by hearing while it chases - Perception.HearingMovesTrack)
                float dist = Flat(Target.Body.GlobalPosition - GlobalPosition).Length();
                if (Kind == ThrallKind.Warden && Stance == WardenStance.Defense) { FaceTo(goal, d); break; }   // Defense: holds and guards
                MoveTo(goal, Def.ChaseSpeed * sf);
                if (Def.IsThrall && !Blind && !pull && dist <= StealthTuning.AttackTokenWaitRadius && !AttackToken.Free && !HasToken && !BiteExempt && Target.Catchable)
                {   // v5.6 attack token: another Thrall is attacking - hold just outside reach and wait your turn
                    _desired = Vector3.Zero; FaceTo(goal, d); TokenWaits++; break;
                }
                if (Def.IsThrall)
                {   // v5.3: the Thrall lunges (0.35 s telegraph) instead of an instant "caught"
                    if (!Blind && dist <= StealthTuning.ThrallAttackReach + Def.Radius + (pull ? 0.45f : 0f) && Target.Catchable && (Sense.Sees && !Target.Hidden || pull) && TakeAttackToken()) Enter(AiState.Windup);   // v5.6: one attacker at a time (token); pull-out: claws reach under the counter / lip
                }
                else if (dist <= EngageNow && Sense.Sees) Enter(AiState.Circle);
                break;
            case AiState.GiveUp:
                if (Loop.Count > 0) MoveTo(Loop[_wp], Def.PatrolSpeed * sf);
                EdgeStop();
                if (Loop.Count == 0 || Flat(Loop[_wp] - GlobalPosition).Length() < 1.0f) Enter(Loop.Count > 1 ? AiState.Patrol : AiState.Idle);
                else if (Sense.Awareness >= Def.SuspiciousAt) Enter(AiState.Suspicious);
                break;
            case AiState.Circle:
                {
                    var tp = Target.Body.GlobalPosition; var to = Flat(tp - GlobalPosition); float r = to.Length();
                    FaceTo(tp, d);
                    var tangent = new Vector3(-to.Z, 0, to.X).Normalized() * FlankTangent(tp);   // v9: spread round the target
                    if (StandsCasting) { _desired = Vector3.Zero; break; }   // 12/30: it stands to cast
                    var radial = r > 0.01f ? to / r * (r - (StandOff > 0f ? StandOff : Def.CircleRadius)) : Vector3.Zero;
                    _desired = (tangent * Def.CircleSpeed + radial * 2.0f).LimitLength(Def.ChaseSpeed) * sf;
                    _cooldown -= d;
                    if (Sense.SinceSeen > Def.LoseSightTime) Enter(AiState.Search);
                    else if (r > EngageNow + 3f) Enter(AiState.Chase);
                    else if (_cooldown <= 0f && TurnFree() || (!TakesTurns || AttackTickets.Fits(this)) && PunishOpening()) Enter(AiState.Approach);
                    break;
                }
            case AiState.Approach:
                {
                    var tp = Target.Body.GlobalPosition; float r = Flat(tp - GlobalPosition).Length();
                    MoveTo(tp, Def.ChaseSpeed * sf); _t -= d;
                    if (r <= Def.AttackReach || KitNow != null && ForceMoveId == null && r <= FoeMoves.LongestReach(Def, KitNow) && _rng.Randf() < d * 2f) Enter(AiState.Windup);
                    else if (_t <= 0f) Enter(AiState.Circle);
                    break;
                }
            case AiState.Windup:
                if (!LeapTick()) FaceTo(Target.Body.GlobalPosition, d);   // 12/31: committed to its line (EnemyAILeap.cs)
                _t -= d * SpeedFactor;   // a rampaging Hulk still telegraphs at the readable pace
                if (_t <= 0f) Enter(AiState.Strike);
                break;
            case AiState.Strike:
                if (!_hitDone) { _hitDone = true; StrikeCheck(); }
                _t -= d * tf;
                if (_t <= 0f) Enter(ChainOn() ? AiState.Windup : AiState.Recover);
                break;
            case AiState.Recover:
                _t -= d * tf;
                if (Def.IsThrall && Target != null && Target.Stunned && StateTime > 0.2f) { Enter(AiState.Chase); break; }   // v5.3: pounce on a stunned child
                if (_t <= 0f) Enter(Def.IsThrall ? AiState.Chase : AiState.Circle);
                break;
            case AiState.Stunned:
                _drive = true;   // feet planted (no steering)
                if (!stunned) { Sense.Awareness = Mathf.Max(Sense.Awareness, 0.8f); Enter(Def.IsThrall ? AiState.Search : AiState.Chase); }
                break;
            case AiState.Staggered:
                _drive = false;
                _staggerT -= d;
                if (_staggerT <= 0f) Enter(ResumeAfterStagger());
                break;
        }
        UpdateLook();
    }

    /// <summary>v10 polish: a foe staggered mid-attack gave up its turn while it reeled (Staggered is not Attacking), so it
    /// asks again before it goes back in; refused, it circles. A third raider used to swing at once past the budget.</summary>
    AiState ResumeAfterStagger()
    {
        if (_resume is not (AiState.Approach or AiState.Windup or AiState.Strike) || !TakesTurns || Target?.Body == null) return _resume;
        if (AttackTickets.TryTake(this)) return _resume;
        _cooldown = _rng.RandfRange(Constants.CultFightWaitMin, Constants.CultFightWaitMax);
        return AiState.Circle;
    }

    /// <summary>v5.4 Warden stance triggers: damage -> Defense for a beat; engaged with the kid farther than the offense range -> Defense (holds); else Offense.</summary>
    void StanceTick(float d)
    {
        if (_guardT > 0f) _guardT -= d;
        if (Stance == WardenStance.Defense && _guardT > 0f) GuardHeld += d;
        if (GuardHeld >= StealthTuning.WardenGuardMaxHold) _guardT = 0f;   // held long enough: the guard drops and it swings
        else if (State is AiState.Windup or AiState.Strike) GuardHeld = 0f;   // it swung: it may guard again
        if (GuardBrokenT > 0f) { GuardBrokenT -= d; _guardT = 0f; if (Stance != WardenStance.Offense) { Stance = WardenStance.Offense; StanceSwitches++; } return; }   // v5.5.1 parried: guard down
        float dist = Target != null && IsInstanceValid(Target.Body) ? Flat(Target.Body.GlobalPosition - GlobalPosition).Length() : 999f;
        bool engaged = State is AiState.Chase;
        var want = _guardT > 0f || engaged && dist > StealthTuning.WardenOffenseRange ? WardenStance.Defense : WardenStance.Offense;
        if (want != Stance) { Stance = want; StanceSwitches++; }
    }

    /// <summary>Screenshots: show a stance on a frozen Warden.</summary>
    public void DebugSetStance(WardenStance st) { Stance = st; UpdateLook(); }

    public void SnapLeash() => Unleash();

    void Unleash()
    {   // its Warden is dead: the chain snaps and the Hulk rampages
        ChainedTo = null; Lead = null;
        if (Unleashed) return;
        Unleashed = true; Rampages++;
        React("unleashed", 0f);
        if (State is not (AiState.Dead or AiState.Stunned or AiState.Staggered)) Enter(AiState.Chase);
    }

    /// <summary>Rampage: charge the nearest target, friend or foe. The kid (if sensed-able: not hidden, not blind) goes through the
    /// normal chase/lunge (instant game over); another Thrall or handler gets rammed. Returns true when it handled the frame.</summary>
    float _worldRamCd;
    /// <summary>v9 world chemistry (12/04): while it rampages, a Hulk moving at speed rams the structures in front
    /// of it twice a second (ElementWorld.Ram: timber splinters, stone cracks then gives). Guarded: Hulks only.</summary>
    void WorldRamTick(float d)
    {
        if (Kind != ThrallKind.Hulk || State is AiState.Dead or AiState.Stunned) return;
        if ((_worldRamCd -= d) > 0f) return;
        var v = LinearVelocity with { Y = 0f };
        if (v.Length() < 1.5f) return;
        _worldRamCd = 0.5f;
        Remiris.World.ElementWorld.Ram(GlobalPosition, v, StealthTuning.HulkRampageDamage, this);
    }

    bool RampageTick(float d, float sf)
    {
        if (State is AiState.Dead or AiState.Stunned or AiState.Staggered or AiState.Windup or AiState.Strike or AiState.Recover) return false;
        _rampCd -= d;
        Node3D best = null; float bd = 30f; EnemyAI bestE = null;
        if (Target != null && IsInstanceValid(Target.Body) && !Blind && !Target.Hidden)
        { float k = Flat(Target.Body.GlobalPosition - GlobalPosition).Length(); if (k < bd) { bd = k; best = Target.Body; } }
        foreach (var n in GetTree().GetNodesInGroup("enemy"))
            if (n is EnemyAI e && e != this && IsInstanceValid(e) && e.State != AiState.Dead && !e.Dormant && !e.Asleep && (!e.CultKin || Unturned))   // Oriid 12/04: the Cult's corruption keeps its beasts off cultists
            { float k = Flat(e.GlobalPosition - GlobalPosition).Length(); if (k < bd) { bd = k; best = e; bestE = e; } }
        RampageTarget = best;
        if (best == null) return false;
        if (bestE == null)
        {   // the kid: full awareness, normal chase -> lunge
            Sense.Awareness = 1f; Sense.LastKnown = Target.Body.GlobalPosition; Sense.HasLastKnown = true; Sense.SinceSeen = 0f;
            if (State != AiState.Chase) Enter(AiState.Chase);
            return false;
        }
        MoveTo(bestE.GlobalPosition, Def.ChaseSpeed * sf);
        if (bd <= Def.Radius + bestE.Def.Radius + 0.6f && _rampCd <= 0f)
        {
            _rampCd = StealthTuning.HulkRampageHitCooldown; RampageHits++; Hits++;
            bestE.Health.Damage(StealthTuning.HulkRampageDamage, this);
            var push = Flat(bestE.GlobalPosition - GlobalPosition).Normalized() * Def.AttackKnockback;
            if (bestE.State != AiState.Dead) bestE.React("rammed", 0.6f);
            bestE.LinearVelocity = new Vector3(push.X, 2f, push.Z);
        }
        return true;
    }

    /// <summary>12/16 audit: a thrall's blow on a grown player is the body's own number (EnemyDef.ThrallHit). Before, only
    /// the campaign's spawner gave thralls any damage, so labyrinth and encounter thralls hit a grown player for nothing.
    /// A child is still caught, not struck.</summary>
    float GrownHit => Target?.Body is Remiris.Player.PlayerController gp && !gp.ChildMode ? Def.ThrallHit : 0f;

    void StrikeCheck()
    {
        if (PowerMiss()) return;
        var to = Target.Body.GlobalPosition - GlobalPosition; to.Y = 0f;
        if (Def.IsThrall)
        {   // v5.3: lunge lands if the child is still in reach and in front (a dodge out of reach = miss)
            float a = Mathf.RadToDeg(Forward.AngleTo(to));
            bool pull = PullingOut;
            if (Blind || !Target.Catchable || to.Length() > Def.AttackReach + 0.5f || a > 75f || Target.Hidden && !pull) return;
            Hits++; Catches++;
            // v5.4 confirmed: the first Pack Hunter to reach the kid bites and holds (no stun needed); once the kid is held the
            // rest of the pack lunges (1 hit each)
            LastAttackKind = Target.Stunned ? ThrallAttack.Grab
                : Kind == ThrallKind.PackHunter && (GrabRules.ForceBite ?? !Target.IsHeld) ? ThrallAttack.BiteHold
                : ThrallAttack.Lunge;
            // story ruling 12/04 (the Pack Law: no child): a Warden never strikes a child; it seizes them by the collar to carry them off
            if (Kind == ThrallKind.Warden && Target.Body is Remiris.Player.PlayerController kid && kid.ChildMode) { LastAttackKind = ThrallAttack.Grab; Captures++; }
            if (LastAttackKind == ThrallAttack.BiteHold) Bites++;
            if (pull) { PullOuts++; Sense.SawHide = null; Target.DragOut(GlobalPosition); }   // v5.5: dragged out of the hide spot
            OnAttackLanded?.Invoke(this, LastAttackKind);
            if (OnAttackLanded == null && LastAttackKind == ThrallAttack.Grab && Kind == ThrallKind.Warden) { Target.TakeHit(0f, Vector3.Zero, this); OnCaught?.Invoke(this); }
            else if (OnAttackLanded == null) { Target.TakeHit(MercyDamage((EliteOn ? EliteStrikeDamage : GrownHit) * PackBite * BlowScale * PartDamageMult * Remiris.Systems.DifficultyRows.FoeDamageMult(Target.Body is not Remiris.Player.PlayerController epc || !epc.ChildMode)), to.Normalized() * Def.AttackKnockback + Vector3.Up * 2f, this); OnCaught?.Invoke(this); }
            return;
        }
        float ang = Mathf.RadToDeg(Forward.AngleTo(to));
        if (to.Length() <= TouchNow + 0.6f && OnLine(to) && ang <= (CurMove?.Id == "spine_rattle" ? 181f : CurMove?.Peril == Peril.Sweep ? 80f : CurMove?.Peril == Peril.Thrust ? Constants.FoeThrustCone : 50f))   // the Rimeback's antlers sweep all round
        {
            Hits++;
            float dmg = Def.AttackDamage * BlowScale * PartDamageMult * (CurMove?.DmgMult ?? 1f) * Remiris.Systems.DifficultyRows.FoeDamageMult(Target is not Remiris.Player.PlayerController pc || !pc.ChildMode);   // 12/04: the mode and NG+ on every foe, not only bosses
            var knock = to.Normalized() * Def.AttackKnockback * (CurMove?.KnockMult ?? 1f) + Vector3.Up * 1.5f;
            var hpOf = (Target.Body as Remiris.Player.PlayerController)?.Health;
            float hp0 = hpOf?.Current ?? 0f;
            Target.TakeHit(dmg, knock, this);
            if (CurMove != null) OnMoveHit?.Invoke(this, CurMove, Target.Body, hpOf == null || hpOf.Current < hp0);
            if (CurMove is { Chain: > 0 } && _chainLeft == 0) Remiris.Story.CombatBarks.Foe(this, "foe_finishes_string");   // v9 combat voice: the last cut of a chain landed
        }
    }

    void DeadTick(float d)
    {
        _deathT += d;
        _drive = false;
        DeathLook();
        if (_deathT > 2.5f) QueueFree();
    }

    static Vector3 Flat(Vector3 v) => new(v.X, 0, v.Z);

    void FaceTo(Vector3 p, float d)
    {
        var to = Flat(p - GlobalPosition);
        if (to.LengthSquared() < 0.01f) return;
        float want = Mathf.Atan2(-to.X, -to.Z);
        float dy = Mathf.Wrap(want - _yaw, -Mathf.Pi, Mathf.Pi);
        _yaw += Mathf.Clamp(dy, -8f * TurnMult * d, 8f * TurnMult * d);
    }

    // v5.3 stuck recovery: if steering toward a goal makes no progress for 0.6 s, slide sideways along the obstacle
    float _stuckT, _detourT; Vector3 _stuckFrom, _detourDir; int _detourSide = 1, _avoidSide = 1;

    /// <summary>v5.3 steering circles (centre on the floor, radius): the level's round obstacles (dais, fountains, the
    /// conduit, the crane post). Registered by the PrologueDirector from the plaza geometry; small obstacles that touch a big
    /// one are merged into it so a Thrall never tries to squeeze through the pinch between them.</summary>
    public static readonly List<(Vector3 c, float r)> SteerCircles = new();
    public static void SetSteerCircles(IEnumerable<(Vector3 c, float r)> circles, float clearance = 1.3f)
    {
        var list = circles.Select(x => (c: new Vector3(x.c.X, 0, x.c.Z), x.r)).OrderByDescending(x => x.r).ToList();
        for (int i = 0; i < list.Count; i++)
            for (int j = i + 1; j < list.Count; j++)
            {
                float d = list[i].c.DistanceTo(list[j].c);
                if (d < list[i].r + list[j].r + clearance && d + list[j].r > list[i].r)
                {   // the small one sits in the big one's clearance gap: grow the big one to cover it
                    list[i] = (list[i].c, d + list[j].r);
                }
            }
        // drop circles that now sit inside a bigger one (absorbed posts / props, inner dais tiers, fountain spouts)
        var keep = list.Where((x, i) => !list.Where((y, j) => j != i && (y.r > x.r || y.r == x.r && j < i)).Any(y => y.c.DistanceTo(x.c) + x.r <= y.r + 0.01f)).ToList();
        SteerCircles.Clear(); SteerCircles.AddRange(keep);
    }
    public int CircleSteers { get; private set; }
    int _steerIdx = -1, _steerSide;

    /// <summary>Tangent routing: if the straight line to the goal crosses a steering circle, head for the tangent on the
    /// side that is the shorter way round (kept until that circle no longer blocks).</summary>
    Vector3 CircleSteer(Vector3 goal)
    {
        var pos = Flat(GlobalPosition); var g = Flat(goal);
        var seg = g - pos; float L = seg.Length();
        if (L < 0.3f) return Vector3.Zero;
        var dir = seg / L;
        int best = -1; float bestT = 1e9f; float pad = Def.Radius + 0.35f;
        for (int i = 0; i < SteerCircles.Count; i++)
        {
            var (c, r0) = SteerCircles[i]; float r = r0 + pad;
            if (g.DistanceTo(c) < r) continue;                 // goal inside / at the edge: feelers handle it
            float t = (c - pos).Dot(dir);
            if (t < 0f || t > L) { if (pos.DistanceTo(c) >= r) continue; }
            var closest = pos + dir * Mathf.Clamp(t, 0f, L);
            if (closest.DistanceTo(c) >= r) continue;
            if (t < bestT) { bestT = t; best = i; }
        }
        if (best < 0) { _steerIdx = -1; return Vector3.Zero; }
        var (cc, rr0) = SteerCircles[best]; float rr = rr0 + pad;
        var v = cc - pos; float dist = v.Length();
        Vector3 Tangent(int side)
        {
            if (dist <= rr + 0.05f) return v.Normalized().Rotated(Vector3.Up, Mathf.Pi * 0.5f * side) - v.Normalized() * 0.25f;   // on the edge: walk round it (same handedness as the tangent)
            float ang = Mathf.Asin(Mathf.Clamp(rr / dist, 0f, 1f));
            return v.Normalized().Rotated(Vector3.Up, ang * side);
        }
        if (_steerIdx != best)
        {   // pick the shorter way round: the tangent closer to the goal direction (centre-to-goal side)
            var a = Tangent(1); var b2 = Tangent(-1);
            _steerSide = a.Dot(dir) + a.Dot((g - cc).Normalized()) * 0.5f >= b2.Dot(dir) + b2.Dot((g - cc).Normalized()) * 0.5f ? 1 : -1;
            _steerIdx = best; CircleSteers++;
        }
        return Tangent(_steerSide).Normalized();
    }

    /// <summary>v5.3 debug / tests: walk to a point (Search state toward it).</summary>
    /// <summary>Broken morale: run from the nearest player instead of fighting (offload 8.5 "flee below 30").
    /// Wardens hold and Hulks rampage; mid-swing states finish first. Morale.Tick clears Fleeing once the agent recovers.</summary>
    public bool FleeingNow { get; private set; }
    public int FleeFrames { get; private set; }
    /// <summary>v9 world chemistry: a fire or a lightning strike close by sends a thinking body running from that
    /// spot for a few seconds (wildlife, raiders, cultists). Thralls are mindless and never flee (canon).</summary>
    public void Spook(Vector3 from, float seconds)
    {
        // mindless Thralls and Wardens never give ground to fire (Oriid 12/04): only by kind, def or faction can a foe be spooked
        if (Kind != ThrallKind.None || Def?.IsThrall == true || Factions.IsWarden(this) || Dormant || seconds <= 0f) return;
        _spookFrom = from; _spookT = Mathf.Max(_spookT, seconds); Spooks++;
    }
    public bool SpookedNow => _spookT > 0f;
    public int Spooks { get; private set; }
    Vector3 _spookFrom;
    float _spookT;

    bool FleeTick(float d, float sf)
    {
        if (_spookT > 0f && State is not (AiState.Stunned or AiState.Staggered))
        {
            _spookT -= d;
            var off = Flat(GlobalPosition - _spookFrom);
            if (off.LengthSquared() < 0.01f) off = -Forward;
            MoveTo(GlobalPosition + off.Normalized() * 6f, Def.ChaseSpeed * sf);
            return true;
        }
        var m = Morale.Of(this);
        // Thralls are mindless corpse puppets ([Oriid Direct - 12:13 - 11/25/2026], kept by Oriid's card 12/03/2026): no morale, never flee.
        // Only cultists (and a Skirler flock's short scatter, a flock move, not fear) can run.
        // v9 AI 12/04: the hybrid lines (Skirler, Binder, plated beast) are mindless too; a leaderless Pack Hunter that routs
        // is the one exception (Oriid 12/04, Halo's Grunts: few left without their Warden, they run; AI/Squads.cs)
        bool routed = Squads.IsRouted(this);
        bool mindless = (Kind != ThrallKind.None || !Factions.MayFlee(this)) && !(EnemyRole.Of(this) is { ScatterT: > 0f }) && !routed;
        bool can = (m.Fleeing || routed) && !mindless && !Blind && !HasMeta("boss")   // v10 polish: a fight's boss never runs (boss_down could not end)
                   && State is AiState.Chase or AiState.Circle or AiState.Approach or AiState.Search or AiState.Suspicious or AiState.Recover
                   && Target?.Body != null && IsInstanceValid(Target.Body);
        if (!can)
        {
            if (FleeingNow) { FleeingNow = false; if (HasToken) AttackToken.Release(this); }
            _ranFor = Mathf.Max(0f, _ranFor - d);
            return false;
        }
        FleeingNow = true; FleeFrames++; _ranFor += d;
        if (HasToken) AttackToken.Release(this);
        var away = Flat(GlobalPosition - Target.Body.GlobalPosition);
        if (away.LengthSquared() < 0.01f) away = -Forward;
        // 01/01: nobody runs for ever. The last raider at Saiya's cart kept 20 m ahead of a locked-on player for laps of the whole city: too near to
        // have got away, too fast to catch. A runner gets his breath taken, so he is caught, or left behind and gone.
        MoveTo(GlobalPosition + away.Normalized() * 6f, Def.ChaseSpeed * sf * Winded);
        return true;
    }
    float _ranFor;
    public void DebugRanFor(float seconds) => _ranFor = seconds;
    /// <summary>A runner's pace: whole for AiFleeFresh seconds, then down to AiFleeWinded of it.</summary>
    public float Winded => Mathf.Lerp(1f, Constants.AiFleeWinded, Mathf.Clamp((_ranFor - Constants.AiFleeFresh) / Constants.AiFleeTires, 0f, 1f));

    public void DebugGoTo(Vector3 p) { Sense.LastKnown = p; Sense.HasLastKnown = true; Enter(AiState.Search); _moveTarget = p; }

    /// <summary>v5.3 Festival intro: dormant = invisible, no collision, no brain (until the Thrall attack beat).</summary>
    public bool Dormant { get; private set; }
    uint _layer = 1, _mask = 1;
    public void SetDormant(bool on)
    {
        if (on == Dormant) return;
        Dormant = on;
        if (on) { _layer = CollisionLayer; _mask = CollisionMask; CollisionLayer = 0; CollisionMask = 0; GravityScale = 0f; LinearVelocity = Vector3.Zero; }
        else { CollisionLayer = _layer; CollisionMask = _mask; GravityScale = 1f; }
        Visible = !on;
    }

    /// <summary>Steer toward a point with simple feeler avoidance (try +-35 / 70 / 110 deg when the way is blocked),
    /// plus v5.3 stuck recovery (no progress for 0.6 s -> slide sideways for 0.9 s, alternating sides).</summary>
    void MoveTo(Vector3 p, float speed)
    {
        if (Kind == ThrallKind.Hulk && Leashed)
        {   // leash: never steer outside the radius around its Warden
            var c = ChainedTo.GlobalPosition; var off = Flat(p - c);
            float R = StealthTuning.HulkLeashRadius - 0.3f;
            if (off.Length() > R) p = c + off.Normalized() * R;
        }
        float dt = (float)GetPhysicsProcessDeltaTime();
        // v9 AI r9: an escalated stuck foe walks to a point back out and round first (the way it came in, then wide)
        if (_outT > 0f)
        {
            _outT -= dt;
            if (Flat(_outGoal - GlobalPosition).Length() < 1f) _outT = 0f;
            else p = _outGoal;
        }
        else if (AiNav.Ready(GetWorld3D())) p = NavCorner(p, dt);   // r10: walk the baked mesh's path when there is one
        var to = Flat(p - GlobalPosition);
        if (to.LengthSquared() < 0.04f) return;
        _stuckT += dt; _sinceStuck += dt;
        if (_stuckT >= 0.6f)
        {   // truly pinned (under 0.2 m in 0.6 s while trying to move): slide sideways for 0.9 s, the other way round next time
            // r11e: pressed up against its own target (the crowd round a player) is not a pocket: the Winter raid's
            // Warden backed 5 m out of a fight from 1.9 m away
            bool atTarget = Target != null && IsInstanceValid(Target.Body) && _outT <= 0f && Flat(Target.Body.GlobalPosition - GlobalPosition).Length() <= Def.Radius + StuckAtTarget;
            if (speed > 1f && !atTarget && Flat(GlobalPosition - _stuckFrom).Length() < 0.2f && _detourT <= 0f)
            {
                _avoidSide = -_avoidSide; _steerSide = -_steerSide;
                // v9 AI r9: sidesteps that keep failing in the same spot (a pocket, a corner, a wall's inside
                // angle) escalate: back away and round, longer, so the next straight line starts from somewhere new
                // (a run is sidesteps in the same spot with no long free walk between: a sidestep that walks back in counts)
                if (_sinceStuck < StuckRunGap && Flat(GlobalPosition - _stuckAnchor).Length() < StuckPocket) _stuckRun++; else { _stuckRun = 1; _stuckAnchor = GlobalPosition; }
                _sinceStuck = 0f;
                bool backOff = _stuckRun >= StuckEscalateAfter;
                _detourDir = to.Normalized().Rotated(Vector3.Up, Mathf.DegToRad((backOff ? 150f : 90f) * _avoidSide));
                _detourT = backOff ? 1.6f : 0.9f; StuckRecoveries++;
                if (backOff)
                {
                    StuckEscalations++; _stuckRun = 0;
                    var back = -to.Normalized(); var side = back.Rotated(Vector3.Up, Mathf.Pi * 0.5f * _avoidSide);
                    _outGoal = GlobalPosition + back * StuckOutBack + side * StuckOutSide; _outT = 4f; _detourT = 0f;
                }
            }
            _stuckT = 0f; _stuckFrom = GlobalPosition;
        }
        var dir = to.Normalized();
        var around = CircleSteer(p);
        if (around != Vector3.Zero) dir = around;
        if (_detourT > 0f) { _detourT -= dt; dir = (_detourDir * 0.85f + dir * 0.15f).Normalized(); }
        // v5.5: never shoulder into a HIDDEN kid (it would shove the child out of its hide spot); slide past instead
        if (Target != null && IsInstanceValid(Target.Body) && Target.Hidden && !PullingOut)
        {
            var tk = Flat(Target.Body.GlobalPosition - GlobalPosition);
            float keep = Def.Radius + 0.6f;
            if (tk.Length() < keep + 0.5f && tk.LengthSquared() > 1e-4f && dir.Dot(tk.Normalized()) > 0f)
            {
                var n = tk.Normalized();
                var slid = dir - n * dir.Dot(n);
                dir = slid.LengthSquared() > 0.01f ? slid.Normalized() : n.Rotated(Vector3.Up, Mathf.Pi * 0.5f * _avoidSide);
            }
        }
        // v9 perf pass (12/04): one feeler query per foe, its exclude list rebuilt only when the target changes (was a new
        // query, exclude list and closure on every feeler of every move)
        var space = GetWorld3D().DirectSpaceState;
        var tbody = Target?.Body as CollisionObject3D;
        if (_feel == null || _feelFor != tbody)
        {
            var ex = new Godot.Collections.Array<Rid> { GetRid() };
            if (tbody != null) ex.Add(tbody.GetRid());
            foreach (var other in _passes) if (IsInstanceValid(other)) ex.Add(other.GetRid());   // 12/31: what it can't bump into is no wall to go round (the fifth cart's own men)
            _feel ??= new PhysicsRayQueryParameters3D();
            _feel.Exclude = ex; _feelFor = tbody;
        }
        var pick = Free(space, dir);
        if (pick == Vector3.Zero)
        {   // v5.3: sticky avoidance side - keep sliding the same way round an obstacle until the direct line is clear
            foreach (float a in FeelerAngles)
            {
                pick = Free(space, dir.Rotated(Vector3.Up, Mathf.DegToRad(a * _avoidSide)));
                if (pick != Vector3.Zero) { if (a < 0f) _avoidSide = -_avoidSide; break; }
            }
        }
        if (pick == Vector3.Zero) pick = dir;
        _desired = pick * speed;
        float want = Mathf.Atan2(-pick.X, -pick.Z);
        _yaw += Mathf.Clamp(Mathf.Wrap(want - _yaw, -Mathf.Pi, Mathf.Pi), -0.15f * TurnMult, 0.15f * TurnMult);
    }

    PhysicsRayQueryParameters3D _feel; CollisionObject3D _feelFor;
    /// <summary>12/31: the bodies this one passes through, kept here. Godot's own list keeps the freed ones: asking it then logs an error, returns a null and threw
    /// out of the foe's whole turn, every tick, so the comrades of a fallen man stood frozen (the plaza door, the drill yard, the fifth cart).</summary>
    readonly System.Collections.Generic.List<PhysicsBody3D> _passes = new();
    public new void AddCollisionExceptionWith(Node body) { base.AddCollisionExceptionWith(body); if (body is PhysicsBody3D b && !_passes.Contains(b)) _passes.Add(b); _feel = null; }
    public new void RemoveCollisionExceptionWith(Node body) { base.RemoveCollisionExceptionWith(body); if (body is PhysicsBody3D b) _passes.Remove(b); _feel = null; }

    // ---- v9 AI r10: navigation mesh paths (AiNav)
    Vector3[] _navPath = System.Array.Empty<Vector3>(); int _navI; Vector3 _navGoal; float _navT;
    public int NavRepaths { get; private set; }
    Vector3 NavCorner(Vector3 goal, float dt)
    {
        if ((_navT -= dt) <= 0f || Flat(goal - _navGoal).Length() > 1.5f || _navI >= _navPath.Length)
        {
            _navT = AiNav.Repath; _navGoal = goal;
            _navPath = AiNav.PathOf(GetWorld3D(), GlobalPosition, goal); _navI = 1; NavRepaths++;
        }
        while (_navI < _navPath.Length - 1 && Flat(_navPath[_navI] - GlobalPosition).Length() < AiNav.CornerReach) _navI++;
        if (_navPath.Length < 2 || _navI >= _navPath.Length) return goal;
        if (Flat(_navPath[0] - GlobalPosition).Length() > 2f) return goal;   // off the mesh (past its square): steer as before
        // the last corner is the mesh's nearest point to the goal: go for the goal itself from there
        return _navI == _navPath.Length - 1 ? goal : _navPath[_navI] with { Y = GlobalPosition.Y };
    }
    static readonly float[] FeelerAngles = { 35f, 70f, 110f, -35f, -70f, -110f };
    Vector3 Free(PhysicsDirectSpaceState3D space, Vector3 dv)
    {
        var from = GlobalPosition + Vector3.Up * 0.45f;
        // v9 world chemistry: thinking foes step round fire and live water; Thralls are mindless and walk in
        if (!Def.IsThrall && Remiris.World.ElementWorld.Hazard(GlobalPosition + dv * (Def.Radius + 0.9f))) return Vector3.Zero;
        _feel.From = from; _feel.To = from + dv * (Def.Radius + 1.3f);
        return space.IntersectRay(_feel).Count == 0 ? dv : Vector3.Zero;
    }

    /// <summary>Seconds left in which nothing may throw this body along the ground (a boss's rush and the moment after it).</summary>
    public float RushCalm;
    /// <summary>Times this body was let off gently from inside another one.</summary>
    public int Partings { get; private set; }
    public override void _IntegrateForces(PhysicsDirectBodyState3D state)
    {
        var v = state.LinearVelocity;
        var h = new Vector3(v.X, 0, v.Z);
        if (RushCalm > 0f)
        {   // 12/31: a boss's rush sets its place by hand, so it can end up inside the player, and the engine parted the two at 35 m/s (Cassius went 50 m down the ramp)
            RushCalm -= state.Step;
            h = h.LimitLength(Constants.RushCalmSpeed); v = new Vector3(h.X, v.Y, h.Z); state.LinearVelocity = v; _lastSet = h;
        }
        if (State != AiState.Dead && (h - _lastSet).Length() > Constants.OverlapThrow)
        {   // 12/31: no blow in the game throws a body this hard; two bodies were set down in one place and the engine parted them (a Pack Hunter went 100 m at 90 m/s)
            h = h.LimitLength(Constants.RushCalmSpeed); v = new Vector3(h.X, Mathf.Clamp(v.Y, -Constants.RushCalmSpeed, Constants.RushCalmSpeed), h.Z); state.LinearVelocity = v; _lastSet = h; Partings++;
        }
        var delta = h - _lastSet;
        if (State != AiState.Dead && delta.Length() > 3.5f && (h.Length() > _lastSet.Length() + 1f || h.Dot(_lastSet) < 0f))
            React("shoved", 0.6f);
        var basis = new Basis(Vector3.Up, _yaw);
        if (State == AiState.Dead) basis = basis * new Basis(Vector3.Right, Mathf.Min(_deathT * 3f, 1.4f));
        state.Transform = new Transform3D(basis, state.Transform.Origin);
        state.AngularVelocity = Vector3.Zero;
        if (_drive && State != AiState.Staggered && State != AiState.Dead)
        {
            float dt = state.Step;
            h = h.MoveToward(_desired + SteerAdd, (AccelOverride > 0f ? AccelOverride : Def.Accel) * dt);
            h = PullUp(h);
            state.LinearVelocity = new Vector3(h.X, v.Y, h.Z);
        }
        _lastSet = new Vector3(state.LinearVelocity.X, 0, state.LinearVelocity.Z);
    }

    int NearestWp()
    {
        if (Loop.Count == 0) return 0;
        int best = 0; float bd = 1e9f;
        for (int i = 0; i < Loop.Count; i++) { float dd = Flat(Loop[i] - GlobalPosition).Length(); if (dd < bd) { bd = dd; best = i; } }
        return best;
    }

    void UpdateLook()
    {
        UpdatePose();
        FeelTick((float)GetPhysicsProcessDeltaTime());
        PostureTick((float)GetPhysicsProcessDeltaTime());   // v9 combat pass
        MovesTick((float)GetPhysicsProcessDeltaTime());
        var c = State switch
        {
            AiState.Chase or AiState.Circle or AiState.Approach => new Color(1f, 0.2f, 0.2f, 0.16f),
            AiState.Windup or AiState.Strike => new Color(1f, 0.05f, 0.05f, 0.24f),
            AiState.Suspicious or AiState.Search => new Color(1f, 0.55f, 0.1f, 0.14f),
            AiState.Stunned or AiState.Staggered => new Color(0.6f, 0.7f, 1f, 0.08f),
            AiState.Dead => new Color(0, 0, 0, 0f),
            _ => new Color(1f, 0.9f, 0.35f, 0.10f),
        };
        _coneMat.AlbedoColor = c;
        bool focus = Remiris.Shared.DebugSettings.AiFocusId == (ulong)GetInstanceId();
        _cone.Visible = State != AiState.Dead && (Remiris.Shared.DebugSettings.AiCones || AiDebugOverlay.IsShown && focus);
        bool tele = State == AiState.Windup;
        _mat.EmissionEnabled = tele || State == AiState.Strike;
        _mat.Emission = new Color(1f, 0.1f, 0.05f);
        _mat.EmissionEnergyMultiplier = tele ? 1.5f + 1.5f * Mathf.Sin(StateTime * 25f) : 2.5f;
        float dropped = State == AiState.Staggered || LiveBrain.Yielded(this) ? 1.15f : 0f;
        _claw.Rotation = new Vector3(State == AiState.Windup ? -1.1f : State == AiState.Strike || GuardSwingT > 0f ? 0.9f : dropped, 0, 0);
        string icon = State switch
        {
            AiState.Suspicious => "?",
            AiState.Search => "??",
            AiState.Chase => "!",
            AiState.GiveUp => "...",
            AiState.Windup => "!!",
            AiState.Stunned => "~stunned~",
            AiState.Staggered => "*",
            AiState.Dead => "",
            _ => "",
        };
        if (IsHandler && State == AiState.Chase) icon = "\"THERE!\"";
        _label.Text = State == AiState.Dead ? "" : $"{Def.Name}\n{icon} {State}  {Health.Current:0}";
        _label.Modulate = c with { A = 1f };
        _label.Visible = Remiris.Shared.DebugSettings.DebugHud;   // v5.6: enemy name / state labels are debug HUD (F3)
    }

    /// <summary>Live brain motor. Sets the wish the legacy integrator still applies.</summary>
    public void BrainWish(Vector3 worldDir, float speed)
    {
        var dir = new Vector3(worldDir.X, 0f, worldDir.Z);
        if (dir.LengthSquared() < 0.0001f) { _desired = Vector3.Zero; _drive = true; return; }
        dir = dir.Normalized();
        _desired = dir * speed;
        _drive = true;
        float want = Mathf.Atan2(-dir.X, -dir.Z);
        _yaw += Mathf.Clamp(Mathf.Wrap(want - _yaw, -Mathf.Pi, Mathf.Pi), -0.2f, 0.2f);
    }

    public void BrainLook() => UpdateLook();

    public void BrainUnleash() => Unleash();
}
