using Godot;
using Remiris.Shared;

namespace Remiris.AI;

/// <summary>12/31 [DRAFT - Claude]: a blow that crosses ground takes its body along. Measured before this (tag foeread): a
/// Hollowhorn's charge hurt a player 7.8 m away and only then began to move, a Binder's dive landed from 5.4 m, a raider's
/// thrust from 3.6 m. Now the foe plants itself, picks its line, and comes in during the last part of the windup, so it is
/// there when the ring is full. It cannot turn once it has gone: a step to the side beats it.
///   Leap     moves with a way to go (reach or lunge past the body's own): the launch is timed so the body arrives with the blow
///   Commit   every other move: the last moment of the windup no longer turns after the player (a thrust stops sooner)
/// Timings of the blows themselves did not change.</summary>
public partial class EnemyAI
{
    /// <summary>This windup's body has left the ground it stood on (or went as far as it needed to).</summary>
    public bool Leapt { get; private set; }
    public int Leaps { get; private set; }
    Vector3 _leapV;

    void LeapReset() { Leapt = false; _leapV = Vector3.Zero; }

    /// <summary>How far the blow itself lands from the body, once the body has come in.</summary>
    float TouchNow => Leapt ? Def.AttackReach + Mathf.Min(CurMove?.ReachAdd ?? 0f, 0.4f) : ReachNow;

    /// <summary>A body that leapt or charged hurts whoever is on its line, not whoever stepped off it.</summary>
    bool OnLine(Vector3 to)
    {
        if (!Leapt) return true;
        var f = (Forward with { Y = 0f }).Normalized();
        return (to - f * to.Dot(f)).Length() <= Def.Radius + Constants.FoeLeapWide;
    }

    /// <summary>How near its middle may come to the player's after a leap: its own nose, and room for the player. The long bodies are
    /// far longer than the round shape they push with, so they ended up with the player inside them.</summary>
    public float NoseRoom => Constants.FoeStandRoom + ((Tag ?? "").Contains("hollowhorn") ? 1.35f : (Tag ?? "").Contains("brinejaw") ? 1.15f : Def.Id switch
    {
        "wl_bear" or "wl_thunderhoof" => 1.15f, "wl_wolf" or "wl_boar" or "wl_deer" => 1.1f, "beast" => 1.15f, "binder" => 0.55f, _ => 0.65f,
    });
    /// <summary>After the blow the body pulls up short of whoever stands in its way, and gives back a step if it came too near.
    /// Someone who stepped off its line is not in its way: it goes past them as before.</summary>
    Vector3 PullUp(Vector3 h)
    {
        if (!Leapt || State is not (AiState.Strike or AiState.Recover) || Target?.Body is not { } b || !IsInstanceValid(b)) return h;
        var to = Flat(b.GlobalPosition - GlobalPosition); float gap = to.Length();
        if (gap < 0.05f || !OnLine(to) && gap > NoseRoom) return h;
        var dir = to / gap; float into = h.Dot(dir), room = gap - NoseRoom;
        float most = room > 0f ? room * Constants.FoePullUp : Mathf.Max(room * Constants.FoePullUp, -Constants.FoeStepBack);
        return into <= most ? h : h + dir * (most - into);
    }

    public int LandWaits { get; private set; }
    /// <summary>Two foes never land on a grown player in the same instant: the later one to start holds its blow a moment longer,
    /// so each can be answered. Returns the seconds to add.</summary>
    float LandApart(float mine)
    {
        if (Target?.Body is not Remiris.Player.PlayerController { ChildMode: false } || !IsInsideTree() || mine <= Constants.FoeChainWindup + 0.01f) return 0f;
        float at = mine; var pack = GetTree().GetNodesInGroup("enemy");
        for (int pass = 0; pass < 3; pass++)
        {
            bool moved = false;
            foreach (var n in pack)
            {
                if (n is not EnemyAI e || e == this || !IsInstanceValid(e) || e.Target?.Body != Target.Body) continue;
                float lands = e.BossTellLeft > 0f ? e.BossTellLeft : e.State == AiState.Windup && !e.FrozenByDirector ? e._t : -1f;
                if (lands < 0f || Mathf.Abs(lands - at) >= Constants.FoeLandGap - 0.001f) continue;
                at = lands + Constants.FoeLandGap; moved = true;
            }
            if (!moved) break;
        }
        if (at <= mine || at - mine > Constants.FoeLandWaitMost) return 0f;
        LandWaits++;
        return at - mine;
    }

    /// <summary>One frame of a windup. True: the foe is committed and does not turn.</summary>
    bool LeapTick()
    {
        if (Leapt) { _desired = _leapV; LinearVelocity = new Vector3(_leapV.X, LinearVelocity.Y, _leapV.Z); _lastSet = _leapV; return true; }
        var m = CurMove;
        if (m == null || Target?.Body is Remiris.Player.PlayerController { ChildMode: true }) return false;   // thralls have no moves: the child's Prologue stays as it was
        float left = _t / Mathf.Max(0.1f, SpeedFactor);
        var to = Flat(Target.Body.GlobalPosition - GlobalPosition);
        float way = Mathf.Min(to.Length() - Mathf.Max(Def.AttackReach * 0.85f, NoseRoom), m.ReachAdd + m.Lunge + 0.3f);
        if (m.ReachAdd + m.Lunge * 0.6f >= Constants.FoeLeapFrom && m.Lunge > 0f)
        {
            float need = Mathf.Min(Mathf.Max(way, 0f) / Constants.FoeLeapSpeed, WindupLen * Constants.FoeLeapShare);
            if (left > Mathf.Max(need, Constants.FoeCommit)) return false;
            Leapt = true; Leaps++;
            var f = Forward with { Y = 0f };
            _leapV = way <= 0f ? Vector3.Zero : f.Normalized() * (way / Mathf.Max(0.05f, left));
            return true;
        }
        return left <= Mathf.Min(m.Peril == Peril.Thrust ? Constants.FoeThrustCommit : Constants.FoeCommit, WindupLen * 0.4f);
    }
}
