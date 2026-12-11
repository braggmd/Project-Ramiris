using System.Collections.Generic;
using Godot;
using Remiris.Characters;
using Remiris.Combat;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Tuning;

namespace Remiris.AI;

/// <summary>
/// v7.4 test-room people. Careful and fragile start ready to fight. A guard and a civilian start neutral.
/// They read distance and the body's phase, not the player's buttons. Enemy parry is not in this slice.
/// </summary>
public partial class YardActor : CharacterBody3D
{
    public enum Kind { Careful, Fragile, Guard, Civilian }
    public enum Relation { Neutral, Warned, Hostile, Fleeing }
    public enum Step { Idle, Windup, Active, Recover, Guard }

    public static readonly List<YardActor> Live = new();
    public Kind Role { get; private set; }
    public Relation Standing { get; private set; }
    public Step Phase { get; private set; } = Step.Idle;
    public bool Open => Phase == Step.Recover;
    public bool Guarding => Phase == Step.Guard;
    public int Strikes { get; private set; }
    public int Witnessed { get; private set; }
    public Vector3 Home { get; private set; }
    public float Unseen { get; private set; }

    public void Restore()
    {
        if (_hp != null)
        {
            if (_hp.IsDead) _hp.Revive();
            else _hp.Heal(_hp.MaxHealth);
        }
        GlobalPosition = Home;
        Velocity = Vector3.Zero;
        Standing = Role is Kind.Careful or Kind.Fragile ? Relation.Hostile : Relation.Neutral;
        Phase = Step.Idle;
        Unseen = 0f;
        _phaseT = 0f;
        TokenGrid.Release(this);
        if (_tag != null) _tag.Text = Role.ToString();
    }

    HealthComponent _hp;
    PlayerController _player;
    float _phaseT, _guardDelay;
    bool _hitDone;
    Label3D _tag;

    public static void ClearAll()
    {
        foreach (var a in Live.ToArray())
            if (GodotObject.IsInstanceValid(a)) a.QueueFree();
        Live.Clear();
        TokenGrid.Reset();
    }

    public static YardActor Spawn(Node parent, Kind kind, Vector3 at, PlayerController player)
    {
        var a = new YardActor { Name = "Yard" + kind, Role = kind };
        a.Standing = kind is Kind.Careful or Kind.Fragile ? Relation.Hostile : Relation.Neutral;
        parent.AddChild(a);
        a.GlobalPosition = at;
        a.Home = at;
        a._player = player;
        a.Build();
        return a;
    }

    /// <summary>Four people east of the setup pad. They stay on a short leash.</summary>
    public static void PlaceRoster(Node parent, PlayerController player)
    {
        if (parent.GetNodeOrNull("YardRoster") != null) return;
        var root = new Node3D { Name = "YardRoster" };
        parent.AddChild(root);
        var pad = Remiris.Debugging.TestRoom.SetupPad;
        float feet = Remiris.Debugging.TestRoom.FloorTop + 0.05f;
        Spawn(root, Kind.Careful, new Vector3(pad.X + 16f, feet, pad.Z + 6f), player);
        Spawn(root, Kind.Fragile, new Vector3(pad.X + 19f, feet, pad.Z + 6f), player);
        Spawn(root, Kind.Guard, new Vector3(pad.X + 16f, feet, pad.Z + 10f), player);
        Spawn(root, Kind.Civilian, new Vector3(pad.X + 19f, feet, pad.Z + 10f), player);
    }

    public override void _EnterTree() => Live.Add(this);
    public override void _ExitTree()
    {
        Live.Remove(this);
        TokenGrid.Release(this);
        LiveBrain.Forget(this);
    }

    void Build()
    {
        _hp = new HealthComponent { Name = "HealthComponent", MaxHealth = Role == Kind.Fragile ? 28f : Role == Kind.Civilian ? 40f : 90f };
        AddChild(_hp);
        _hp.IncomingMultiplier = () => Guarding ? LiveTuning.Get("yard.guard_mult", Constants.YardGuardMult) : 1f;
        _hp.OnDamaged += OnDamaged;
        var col = Role == Kind.Careful ? new Color(0.25f, 0.45f, 0.75f) : Role == Kind.Fragile ? new Color(0.75f, 0.35f, 0.3f) : Role == Kind.Guard ? new Color(0.35f, 0.55f, 0.4f) : new Color(0.75f, 0.7f, 0.55f);
        AddChild(new CollisionShape3D { Position = new Vector3(0f, 0.9f, 0f), Shape = new CapsuleShape3D { Radius = 0.35f, Height = 1.6f } });
        // combat overhaul (Oriid 12/10: no more pills): a dressed human body in the role's colour (guard tabard, civilian coat)
        var look = Role switch
        {
            Kind.Guard => new Remiris.Characters.HumanRig.Look { Shirt = new Color("#5E6066"), Pants = new Color("#2A2A30"), Tabard = col },
            Kind.Civilian => new Remiris.Characters.HumanRig.Look { Shirt = col, Pants = new Color("#3A3028"), Coat = col.Darkened(0.3f) },
            _ => new Remiris.Characters.HumanRig.Look { Shirt = col, Pants = new Color("#2A2A30") },
        };
        Remiris.Characters.HumanRig.MakeNpc(this, Role == Kind.Fragile ? 1.68f : 1.8f, look);
        _tag = new Label3D { Position = new Vector3(0f, 2.1f, 0f), FontSize = 28, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, Text = Role.ToString(), Visible = false };
        AddChild(_tag);
    }

    void OnDamaged(float amt, Node src)
    {
        if (Role == Kind.Civilian) { Standing = Relation.Fleeing; NoteWitness(src); return; }
        if (Role != Kind.Guard || Standing == Relation.Fleeing) return;
        float serious = LiveTuning.Get("yard.serious_damage", Constants.YardSeriousDamage);
        if (Standing == Relation.Neutral && amt >= serious) Standing = Relation.Hostile;
        else if (Standing == Relation.Neutral && amt >= LiveTuning.Get("yard.warn_damage", Constants.YardWarnDamage)) Standing = Relation.Warned;
        else if (Standing == Relation.Warned) Standing = Relation.Hostile;
        NoteWitness(src);
    }

    void NoteWitness(Node src)
    {
        foreach (var other in Live)
        {
            if (other == this || !GodotObject.IsInstanceValid(other)) continue;
            if (other.GlobalPosition.DistanceTo(GlobalPosition) > LiveTuning.Get("yard.sight", Constants.YardSight)) continue;
            if (!MeleeStrike.Clear(this, GlobalPosition + Vector3.Up, other.GlobalPosition + Vector3.Up, other)) continue;
            other.Witnessed++;
            if (other.Role == Kind.Civilian) other.Standing = Relation.Fleeing;
            else if (other.Role == Kind.Guard && other.Standing == Relation.Neutral) other.Standing = Relation.Warned;
        }
    }

    public bool TagDrawn => _tag != null && _tag.Visible;

    public override void _PhysicsProcess(double delta)
    {
        ShowTag();
        if (Remiris.Shared.DebugSettings.AiOff) { Velocity = Vector3.Zero; return; }
        if (LiveBrain.TryOwn(this, (float)delta))
            return;
        BaseTick(delta);
    }

    void ShowTag()
    {
        if (_tag == null) return;
        bool focus = Remiris.Shared.DebugSettings.AiFocusId == (ulong)GetInstanceId();
        _tag.Visible = Remiris.Shared.DebugSettings.AiYardLabels || AiDebugOverlay.IsShown && focus;
    }

    /// <summary>The base decision tick when <see cref="LiveBrain"/> does not own the frame. TickFight is the hostile choice.</summary>
    void BaseTick(double delta)
    {
        float d = (float)delta;
        if (_hp.IsDead) { _tag.Text = "down"; TokenGrid.Release(this); return; }
        if (Remiris.Field.FrostMist.Holding(this))
        {
            _tag.Text = "stunned";
            Phase = Step.Idle;
            TokenGrid.Release(this);
            return;
        }
        var player = Remiris.Shared.DebugSettings.AiIgnorePlayer ? null : _player;
        float sight = LiveTuning.Get("yard.sight", Constants.YardSight);
        float dist = player == null ? 99f : GlobalPosition.DistanceTo(player.GlobalPosition);
        bool sees = player != null && dist <= sight
                    && !Remiris.Field.FrostMist.BlocksSight(GlobalPosition + Vector3.Up * 1.2f, player.GlobalPosition + Vector3.Up * 1.2f)
                    && MeleeStrike.Clear(this, GlobalPosition + Vector3.Up * 1.2f, player.GlobalPosition + Vector3.Up * 1.2f, player);
        Unseen = sees ? 0f : Unseen + d;
        if (Standing == Relation.Hostile && !sees && Unseen > LiveTuning.Get("yard.forget", Constants.YardForget) && GlobalPosition.DistanceTo(Home) < 1.2f && Role == Kind.Guard)
            Standing = Relation.Warned;
        if (Standing == Relation.Fleeing) { StepAway(player, d); _tag.Text = "flee"; return; }
        if (GlobalPosition.DistanceTo(Home) > LiveTuning.Get("yard.leash", Constants.YardLeash)) { StepToward(Home, d); Phase = Step.Idle; return; }
        if (Standing != Relation.Hostile || player == null) { _tag.Text = Standing.ToString(); Phase = Step.Idle; return; }
        TickFight(player, dist, sees, d);
        _tag.Text = Phase == Step.Recover ? "open" : Phase == Step.Guard ? "guard" : Phase == Step.Windup ? "tell" : Role.ToString();
    }

    /// <summary>LEGACY hostile choice. Bypassed while the live brain owns the frame.</summary>
    void TickFight(PlayerController player, float dist, bool sees, float d)
    {
        float reach = LiveTuning.Get("yard.reach", Constants.YardReach);
        bool careful = Role == Kind.Careful || (Role == Kind.Guard && Standing == Relation.Hostile);
        if (Phase is Step.Windup or Step.Active or Step.Recover)
        {
            _phaseT -= d;
            if (Phase == Step.Active && !_hitDone) { _hitDone = true; Strikes++; TryHit(player, reach); }
            if (_phaseT > 0f) { Face(player.GlobalPosition); return; }
            Phase = Phase == Step.Windup ? Step.Active : Phase == Step.Active ? Step.Recover : Step.Idle;
            _phaseT = Phase == Step.Active
                ? (careful ? Constants.CarefulActive : Constants.FragileActive)
                : Phase == Step.Recover
                    ? LiveTuning.Get(careful ? "yard.careful_recover" : "yard.fragile_recover", careful ? Constants.CarefulRecover : Constants.FragileRecover)
                    : 0f;
            _hitDone = Phase != Step.Active ? _hitDone : false;
            if (Phase == Step.Idle) TokenGrid.Release(this);
            return;
        }
        Face(player.GlobalPosition);
        if (!sees || dist > reach + 0.4f) { StepToward(player.GlobalPosition, d); Phase = Step.Idle; _guardDelay = 0f; return; }
        bool playerSwinging = player.Combat.Phase is CombatPhase.Windup or CombatPhase.Active;
        if (careful && playerSwinging)
        {
            _guardDelay += d;
            if (_guardDelay > 0.15f) Phase = Step.Guard;
            return;
        }
        _guardDelay = 0f;
        Phase = Step.Idle;
        if (!TokenGrid.TryTake(this, _player == null ? 0UL : (ulong)_player.GetInstanceId(), _player != null && _player.ChildMode)) return;
        Phase = Step.Windup;
        _phaseT = LiveTuning.Get(careful ? "yard.careful_windup" : "yard.fragile_windup", careful ? Constants.CarefulWindup : Constants.FragileWindup);
        _hitDone = false;
    }

    void TryHit(PlayerController player, float reach)
    {
        var to = player.GlobalPosition - GlobalPosition; to.Y = 0f;
        if (to.Length() > reach + 0.4f) return;
        var fwd = -GlobalBasis.Z; fwd.Y = 0f;
        if (fwd.LengthSquared() > 0.01f && Mathf.RadToDeg(fwd.Normalized().AngleTo(to.Normalized())) > 55f) return;
        if (!MeleeStrike.Clear(this, GlobalPosition + Vector3.Up * 1.2f, player.GlobalPosition + Vector3.Up * 1.1f, player)) return;
        player.TakeHit(LiveTuning.Get("yard.damage", Constants.YardDamage), to.Normalized() * 3f, this);
    }

    void Face(Vector3 p)
    {
        var to = p - GlobalPosition; to.Y = 0f;
        if (to.LengthSquared() < 0.01f) return;
        LookAt(GlobalPosition + to, Vector3.Up);
    }

    void StepToward(Vector3 p, float d) => Nudge((p - GlobalPosition).Normalized(), d);
    void StepAway(PlayerController player, float d)
    {
        var away = player == null ? Vector3.Right : (GlobalPosition - player.GlobalPosition);
        away.Y = 0f;
        if (away.LengthSquared() < 0.01f) away = Vector3.Right;
        Nudge(away.Normalized(), d);
    }

    void Nudge(Vector3 dir, float d)
    {
        dir.Y = 0f;
        Velocity = dir.Normalized() * 2.2f;
        MoveAndSlide();
    }
}
