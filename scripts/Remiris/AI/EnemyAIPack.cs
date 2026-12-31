using System.Collections.Generic;
using Godot;
using Remiris.Player;
using Remiris.Shared;

namespace Remiris.AI;

/// <summary>[DRAFT - Claude] 12/31: Pack Hunters after the same grown player hunt together. One stays in the player's eye and
/// calls; another goes round to their back and rushes in on the call. Then they change places.
///   Go for one of them and it gives ground, yelping for the other: the back is where the danger is. It tires after a moment.
///   What answers it: strike the caller while it stands and calls and the rush never comes; both stand loose for a moment. Turn on the
///   call and the rush meets a guard. Kill the caller and the others lose heart for a beat. One alone fights as it always did.
/// A child is still hunted the old way (StealthTuning), and so is anyone a feral or routing pack goes for.
/// All numbers PROTOTYPE [GUESS].</summary>
public sealed class PackHunt
{
    public const float JoinRadius = 22f, RingRadius = 6.2f, KeepOff = 4.6f, SnapReach = 2.1f, CallTime = 0.8f, LooseTime = 1.3f, HeartLost = 0.6f, RushTime = 2.2f, BackTime = 0.8f, GapMin = 0.7f, GapMax = 1.3f, WaitMost = 1.6f;
    public const float RingSpeed = 8.4f, BackOffSpeed = 5.2f, RushSpeed = 10.4f, SnapRest = 1.8f, BehindDegrees = 105f, BackBite = 1.6f, Yelp = 0.3f, HopTime = 0.32f, HopSpeed = 11f, HopRest = 2.6f, LoneRest = 2.4f, LoneBack = 0.9f, HurriedSpeed = 7.4f, HurriedFor = 1.4f;
    public enum Beat { Ring, Call, Rush, Loose }

    public static readonly List<PackHunt> All = new();
    /// <summary>Counts since the start of the run (tests, the bot's notes).</summary>
    public static int Calls, Rushes, CallsCut, HeartsLost;
    /// <summary>Tests: false = the old single-minded pack.</summary>
    public static bool On = true;

    public readonly List<EnemyAI> Members = new();
    public PlayerController Prey; public EnemyAI Caller, Runner; public Beat Now; public float T;
    /// <summary>A short call on the run, given by one the player has turned on.</summary>
    public bool Yelping;
    /// <summary>The player is close and turned on this one.</summary>
    public bool Pressed(EnemyAI e) => e.GlobalPosition.DistanceTo(Prey.GlobalPosition) < 4.2f && Behind(e) < 50f;
    float _callerHp; bool _bit; ulong _frame; static readonly RandomNumberGenerator Rng = new();

    static bool Lives(EnemyAI e) => e != null && GodotObject.IsInstanceValid(e) && e.IsInsideTree() && !e.Health.IsDead && e.State != AiState.Dead;
    public static bool Fit(EnemyAI e) => On && e.Kind == EnemyAI.ThrallKind.PackHunter && Lives(e) && !e.Dormant && !e.FleeingNow && !e.Blind && !e.BladeProof && !e.HeldByDuel && e.Errand is null && !Squads.IsFeral(e) && !Squads.IsRouted(e)
        && e.Target?.Body is PlayerController { ChildMode: false } p && !p.Health.IsDead
        && (e.State is AiState.Chase or AiState.Windup or AiState.Strike or AiState.Recover or AiState.Staggered or AiState.Stunned || Fit2(e));
    // HeldByDuel: a Warden's honour duel and the Pack Law come before the hunt (they were ignored, tag elite)
    /// <summary>A thrall that reeled looks about for a moment first: still in the hunt.</summary>
    static bool Fit2(EnemyAI e) => e.State == AiState.Search && e.Sense.SinceSeen < 1f && e.StateTime < 0.5f;

    /// <summary>The hunt this foe is in, joined or begun if there is another beside it. Null = it hunts alone.</summary>
    public static PackHunt For(EnemyAI e)
    {
        if (!Fit(e)) return null;
        var prey = (PlayerController)e.Target.Body; PackHunt h = null;
        foreach (var x in All) if (x.Prey == prey && x.Members.Contains(e)) { h = x; break; }
        if (h == null)
        {
            foreach (var x in All) if (x.Prey == prey && x.Members.Count > 0 && Lives(x.Members[0]) && x.Members[0].GlobalPosition.DistanceTo(e.GlobalPosition) < JoinRadius) { h = x; break; }
            if (h == null) All.Add(h = new PackHunt { Prey = prey, T = Rng.RandfRange(GapMin, GapMax) });
            h.Members.Add(e);
        }
        h.Step(e); return h.Members.Count > 1 ? h : null;
    }

    void Step(EnemyAI by)
    {
        ulong f = Engine.GetPhysicsFrames(); if (f == _frame) return; float d = _frame == 0 ? 0f : Mathf.Min(0.1f, (f - _frame) / (float)Engine.PhysicsTicksPerSecond); _frame = f;
        for (int i = All.Count - 1; i >= 0; i--) if (All[i] != this && (!GodotObject.IsInstanceValid(All[i].Prey) || f - All[i]._frame > 120)) All.RemoveAt(i);
        bool callerFell = Caller != null && !Lives(Caller);
        Members.RemoveAll(m => !Lives(m) || !Fit(m) || m.Target.Body != Prey);
        if (callerFell && Members.Count > 0) { HeartsLost++; foreach (var m in Members) if (m.State == AiState.Chase && !(Now == Beat.Rush && m == Runner)) m.GoSlack(HeartLost); else m.PackLast = 1.2f; }
        if (Caller == null || !Members.Contains(Caller)) { Caller = Members.Count > 0 ? InTheEye() : null; Turn(); }
        if (Runner != null && (Runner == Caller || !Members.Contains(Runner))) Turn();
        if (Members.Count < 2) { Runner = null; return; }
        Runner ??= AtTheBack();
        T -= d;
        switch (Now)
        {
            case Beat.Ring:
                if (InTheEye() is { } eye && eye != Caller && Behind(Caller) - Behind(eye) > 40f) { Caller = eye; Runner = AtTheBack(); }   // whoever the player turns to is the one who calls
                if (Pressed(Caller) || Members.Count > 2 && Pressed(Runner)) T = Mathf.Min(T, 0.1f);   // the player goes for one: the other is wanted at once
                bool pressed = Pressed(Caller); if (T > 0f || Caller.State != AiState.Chase && !pressed || Runner.State != AiState.Chase || !Caller.Sense.Sees) break;
                if (Behind(Runner) < BehindDegrees && T > -WaitMost) break;
                Now = Beat.Call; Yelping = pressed; T = Yelping ? Yelp : CallTime; _callerHp = Caller.Health.Current; Calls++; Remiris.Audio.AiSfx.Play("pack", "alert", Caller.GlobalPosition);
                break;
            case Beat.Call:
                if (!Yelping && (Caller.State is AiState.Staggered or AiState.Stunned || Caller.Health.Current < _callerHp - 0.5f)) { CallsCut++; Now = Beat.Loose; T = LooseTime; break; }
                if (T <= 0f) { Now = Beat.Rush; T = RushTime; _bit = false; Rushes++; }
                break;
            case Beat.Rush:
                if (Runner.State is AiState.Windup or AiState.Strike) _bit = true;
                else if (_bit && Runner.State == AiState.Chase || T <= 0f || Runner.State is AiState.Staggered or AiState.Stunned) { Runner.PackBack = BackTime; Caller = InTheEye(); Turn(); }
                break;
            case Beat.Loose: if (T <= 0f) Turn(); break;
        }
    }
    /// <summary>Tests: the hunt that is on now, if any.</summary>
    public static PackHunt Current { get { foreach (var x in All) if (x.Members.Count > 1 && Lives(x.Members[0]) && Lives(x.Members[1])) return x; return null; } }
    void Turn(bool pick = true) { Now = Beat.Ring; T = Rng.RandfRange(GapMin, GapMax); if (pick) Runner = null; }

    /// <summary>Degrees between where the player looks and where this foe stands: 180 = right at their back.</summary>
    public float Behind(EnemyAI e) { var to = (e.GlobalPosition - Prey.GlobalPosition) with { Y = 0f }; return to.LengthSquared() < 0.01f ? 0f : Mathf.RadToDeg(Prey.FacingForward.AngleTo(to)); }
    EnemyAI InTheEye() { EnemyAI best = null; foreach (var m in Members) if (best == null || Behind(m) < Behind(best)) best = m; return best; }
    EnemyAI AtTheBack() { EnemyAI best = null; foreach (var m in Members) if (m != Caller && (best == null || Behind(m) > Behind(best))) best = m; return best; }
    public int Place(EnemyAI e) { int n = 0; foreach (var m in Members) { if (m == e) return n; if (m != Caller && m != Runner) n++; } return n; }
}

public partial class EnemyAI
{
    /// <summary>Seconds left darting away after its bite.</summary>
    internal float PackBack;
    /// <summary>Seconds left in which a rush already begun goes on although the caller fell.</summary>
    internal float PackLast;
    float _snapRest, _hopRest, _hurried;
    /// <summary>It holds the player's eye and is calling the other in, now.</summary>
    public bool PackCalling { get; private set; }
    /// <summary>A bite from a rush at the player's back lands harder.</summary>
    float PackBite => _packRush && Target?.Body is PlayerController p && Mathf.RadToDeg(p.FacingForward.AngleTo(Flat(GlobalPosition - p.GlobalPosition))) > 90f ? PackHunt.BackBite : 1f;
    bool _packRush;

    bool _wasPack;
    /// <summary>The last of a pack has lost its mate and learnt from it: in, one bite, and out of reach again. One that was always alone
    /// fights the plain way.</summary>
    bool LastOfPack(float d, float sf)
    {
        if (!_wasPack || State != AiState.Chase || !PackHunt.Fit(this)) return false;
        var prey = Target.Body.GlobalPosition; var from = Flat(GlobalPosition - prey); float r = Mathf.Max(0.05f, from.Length());
        if (_hopRest <= 0f && r < 2.6f) { _hopRest = PackHunt.LoneRest; PackBack = PackHunt.LoneBack; }
        if (PackBack <= 0f) return false;
        FaceTo(prey, d); _desired = r > PackHunt.RingRadius ? Vector3.Zero : (from / r + Vector3.Up.Cross(from / r) * (GetInstanceId() % 2 == 0 ? 0.8f : -0.8f)).Normalized() * PackHunt.HopSpeed * sf; EdgeStop(); return true;
    }

    /// <summary>The pack's part of the frame. False = it fights by the ordinary rules.</summary>
    bool PackTick(float d, float sf)
    {
        if (Kind != ThrallKind.PackHunter) return false;
        if (_snapRest > 0f) _snapRest -= d; if (PackBack > 0f) PackBack -= d; if (_hopRest > 0f) _hopRest -= d; PackCalling = false;
        var h = PackHunt.For(this); if (PackLast > 0f) PackLast -= d;
        if (h == null)
        {
            if (PackLast <= 0f || !_packRush || HeldByDuel) { _packRush = false; return LastOfPack(d, sf); }
            if (State != AiState.Chase) return false;
            MoveTo(Target.Body.GlobalPosition, PackHunt.RushSpeed * sf); if (Target.Catchable && Flat(Target.Body.GlobalPosition - GlobalPosition).Length() <= StealthTuning.ThrallAttackReach + Def.Radius + 0.3f) { PackLast = 0f; Enter(AiState.Windup); }
            return true;
        }
        if (State != AiState.Chase || !Sense.Sees && Sense.SinceSeen > 0.8f) return false;
        Sense.Awareness = Mathf.Max(Sense.Awareness, 0.95f);
        var prey = h.Prey.GlobalPosition; var from = Flat(GlobalPosition - prey); float r = Mathf.Max(0.05f, from.Length()); var outward = from / r;
        if (h.Now == PackHunt.Beat.Rush && h.Runner == this)
        {
            _packRush = true;
            if (r <= StealthTuning.ThrallAttackReach + Def.Radius + 0.3f) { if (Target.Catchable) Enter(AiState.Windup); else { _desired = Vector3.Zero; FaceTo(prey, d); } }
            else MoveTo(prey, PackHunt.RushSpeed * sf);
            return true;
        }
        _packRush = false; _wasPack = true; FaceTo(prey, d);
        if (h.Now == PackHunt.Beat.Loose) { _desired = Vector3.Zero; return true; }   // the call was cut: they stand, open
        // light on its feet: the first swing at it meets air, once in a while
        bool pressed = h.Pressed(this); _hurried = pressed ? _hurried + d : Mathf.Max(0f, _hurried - d * 0.7f);
        if (_hopRest <= 0f && pressed && (r < 2.3f || r < 3.4f && h.Prey.Combat is { Phase: not CombatPhase.Idle })) { _hopRest = PackHunt.HopRest; PackBack = PackHunt.HopTime; }
        if (PackBack > 0f && _hopRest > PackHunt.HopRest - PackHunt.HopTime) { _desired = (outward + Vector3.Up.Cross(outward) * (GetInstanceId() % 2 == 0 ? 0.6f : -0.6f)).Normalized() * PackHunt.HopSpeed * sf; EdgeStop(); return true; }
        // whoever is crowded snaps at once, then gives ground
        if (r < PackHunt.SnapReach && _snapRest <= 0f && PackBack <= 0f && Target.Catchable) { _snapRest = PackHunt.SnapRest; Enter(AiState.Windup); return true; }
        if (r > PackHunt.RingRadius + 5f) { MoveTo(prey, Def.ChaseSpeed * sf); return true; }
        if (h.Caller == this && h.Now == PackHunt.Beat.Call && !h.Yelping) { PackCalling = true; _desired = r < 3f ? outward * PackHunt.BackOffSpeed * 0.5f * sf : Vector3.Zero; return true; }   // planted while it calls: the opening
        // the caller drifts to where the player looks, the others to their back and beside it
        var look = h.Prey.FacingForward; bool caller = h.Caller == this; float side = h.Place(this) % 2 == 0 ? 1f : -1f;
        var want = caller ? look : (-look).Rotated(Vector3.Up, h.Runner == this ? 0f : side * 0.9f);
        float turn = outward.SignedAngleTo(want, Vector3.Up); var along = Vector3.Up.Cross(outward) * Mathf.Sign(turn) * Mathf.Min(1f, Mathf.Abs(turn) * 1.6f);
        float off = (caller ? PackHunt.RingRadius : PackHunt.RingRadius - 1.4f) - r;   // out if too near, in if too far
        float pace = caller ? (r < PackHunt.KeepOff ? (_hurried < PackHunt.HurriedFor ? PackHunt.HurriedSpeed : PackHunt.BackOffSpeed * 0.5f) : 2.6f) : PackHunt.RingSpeed;
        _desired = (along * (caller ? 2.6f : PackHunt.RingSpeed) + outward * Mathf.Clamp(off, -1f, 1f) * PackHunt.HurriedSpeed).LimitLength(PackBack > 0f ? Def.ChaseSpeed : pace) * sf;
        EdgeStop();
        return true;
    }
}
