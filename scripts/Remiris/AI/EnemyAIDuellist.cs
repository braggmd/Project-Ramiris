using Godot;
using Remiris.Shared;

namespace Remiris.AI;

/// <summary>12/30 [DRAFT - Claude]: how an elite duels. Measured before this: a crew lead, the named fighters and a Warden all
/// stood and took whole strings, and fell in 6 to 10 seconds almost without a blow (the foe bot, skill 1 and 0.4 alike).
/// Now an elite guards and answers:
///   Guard    two blade blows in a row and it raises its guard. The front turns the blade almost whole.
///   Answer   struck into the guard, or left alone behind it, it comes back at once with a blow no light hit stops.
/// What opens it: hold the string and parry the answer (the long opening a parry gives), get round to its back, break its
/// posture, or use a power, which drops the guard. Fodder has none of this. Story bosses keep their own files.
/// Numbers PROTOTYPE (Constants Duel*).</summary>
public partial class EnemyAI
{
    /// <summary>Duels like an elite: the streets' leads and guards, the named fighters (set there), and any Warden met by a grown player.</summary>
    public bool DuelsAsElite;
    public bool Duellist => (DuelsAsElite || EliteOn) && TargetGrown && !Raging && !HasMeta("boss") && !HasMeta("story_boss") && Tag != "captain" && GetNodeOrNull("BossRunner") == null;
    public bool GuardUp => _dGuardT > 0f;
    public bool Answering { get; private set; }
    public int GuardsRaised { get; private set; }
    public int GuardHits { get; private set; }
    public int Answers { get; private set; }

    float _dGuardT, _dGuardCd, _dRunT; int _dRun, _dBlocked; bool _duelHooked;

    static bool BladeOf(Node src) => src is Remiris.Player.PlayerController { ChildMode: false, BladeInMotion: true };
    bool Fronts(Node3D who) { var to = Flat(who.GlobalPosition - GlobalPosition); return to.LengthSquared() < 0.01f || Forward.Dot(to.Normalized()) > Constants.DuelGuardArc; }

    void DuelHook()
    {
        _duelHooked = true;
        if (Kind == ThrallKind.Warden) PostureTakenMult *= Constants.DuelWardenPosture;
        var prev = Health.SourceMultiplier;
        Health.SourceMultiplier = src =>
        {
            float m = prev?.Invoke(src) ?? 1f;
            if (_dGuardT <= 0f || src is not Remiris.Player.PlayerController p) return m;
            if (!BladeOf(p)) { DropGuard(); return m; }   // a power goes straight through, and the guard with it
            if (!Fronts(p)) { DropGuard(); return m; }
            _dBlocked++; GuardHits++; FlashBlock();
            return m * Constants.DuelGuardThrough;
        };
        Health.OnDamaged += (amt, src) =>
        {
            if (amt <= 0f || Health.IsDead || !BladeOf(src as Node) || _dGuardT > 0f || !Duellist) return;
            _dRun = _dRunT > 0f ? _dRun + 1 : 1; _dRunT = Constants.DuelRunGap;
            if (_dRun >= Constants.DuelRunBlows && _dGuardCd <= 0f && !PostureBroken && CounterOpenT <= 0f && State is AiState.Chase or AiState.Circle or AiState.Approach or AiState.Recover or AiState.Staggered) RaiseGuard();
        };
    }

    void RaiseGuard()
    {
        _dGuardT = Constants.DuelGuardSeconds; _dBlocked = 0; _dRun = 0; GuardsRaised++;
        _staggerT = 0f; if (HasToken) AttackToken.Release(this);
        Enter(AiState.Circle);
    }
    void DropGuard() { _dGuardT = 0f; _dGuardCd = Constants.DuelGuardAgain; }

    /// <summary>True when the guard owned the frame.</summary>
    bool DuelTick(float d)
    {
        if (!Duellist) { _dGuardT = 0f; Answering = false; return false; }
        if (!_duelHooked) DuelHook();
        _dRunT -= d; _dGuardCd -= d;
        if (Answering && State is not (AiState.Windup or AiState.Strike)) Answering = false;
        if (_dGuardT <= 0f) return false;
        if (PostureBroken || State is AiState.Stunned or AiState.Staggered or AiState.Dead) { DropGuard(); return false; }
        _dGuardT -= d;
        FaceTo(Target.Body.GlobalPosition, d);
        var to = Flat(Target.Body.GlobalPosition - GlobalPosition); float r = to.Length();
        _desired = r > Def.AttackReach ? to / r * Def.CircleSpeed : Vector3.Zero;
        if (_dBlocked >= Constants.DuelAnswerAfter && r <= Def.AttackReach + 1.2f || _dGuardT <= 0f)
        {
            bool near = r <= Def.AttackReach + 1.2f;
            DropGuard();
            if (near) { Answering = true; Answers++; Enter(AiState.Windup); _t *= Constants.DuelAnswerWindup; WindupLen = _t; }
            else Enter(AiState.Approach);
        }
        return true;
    }

    /// <summary>Behind its guard, or on the way back at the player, light hits do not move it.</summary>
    bool DuelSteady => GuardUp || Answering;
}
