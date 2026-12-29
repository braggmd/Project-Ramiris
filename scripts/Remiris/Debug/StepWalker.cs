using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Player;

namespace Remiris.Debugging;

/// <summary>12/29, the slice: walks the player's body along a list of points with the player's own buttons, never a teleport.
/// It holds forward, jumps at a ledge ("climb"), crouches ("duck"), and holds Use at a barrier or the soup table ("open",
/// "cover"). Used by the slice bot and the break-in checks, so a way in that a body cannot take fails instead of being skipped.</summary>
public sealed class StepWalker
{
    public readonly List<(Vector3 At, string Act)> Steps;
    public int At { get; private set; }
    public float Seconds { get; private set; }
    /// <summary>Seconds without getting nearer to the current step.</summary>
    public float Stuck { get; private set; }
    public bool Done => At >= Steps.Count;
    /// <summary>Extra "this step is finished" tests for acts that wait on the world (a barrier open, the bowl in hand).</summary>
    public System.Func<string, bool> ActDone;
    /// <summary>Crouch all the way (a quiet player), not only at the low places.</summary>
    public bool Sneak;
    const float Near = 0.45f, High = 1.0f, TurnRate = 9f, GiveUp = 8f;   // PROTOTYPE walker numbers (test tooling)
    readonly HashSet<string> _held = new();
    float _best = 1e9f, _jumpT, _duckT;

    public StepWalker(IEnumerable<(Vector3, string)> steps) { Steps = steps.ToList(); }

    /// <summary>The walk list of one way into a break-in, in the world.</summary>
    public static StepWalker For(BreakIn b, string way)
    {
        var w = new StepWalker(b.D.Ways.First(x => x.Id == way).Walk.Select(s => (b.W(s.At), s.Act)));
        w.ActDone = act => act switch
        {
            "open" => b.Barriers.All(x => x.Open || x.Def.At.DistanceTo(b.ToLocal(w.Steps[w.At].At)) > 3f),
            "cover" => b.Covered || b.Seen,   // once seen, no bowl hides anybody
            _ => true,
        };
        return w;
    }

    public string Where(PlayerController p) => Done ? "done" : $"step {At + 1}/{Steps.Count} '{Steps[At].Act}' gap={(Steps[At].At - p.GlobalPosition).Snapped(0.1f)}";

    void Hold(string action, bool on)
    {
        if (on) { if (_held.Add(action)) Input.ActionPress(action); }
        else if (_held.Remove(action)) Input.ActionRelease(action);
    }
    /// <summary>After a fight has pulled the body off its line: carry on from the nearest step still ahead on this floor.</summary>
    public void Rejoin(PlayerController p, float floor = 0.8f)
    {
        if (Done) return;
        int best = At; float bestD = 1e9f;
        for (int i = At; i < Steps.Count; i++)
        {
            var to = Steps[i].At - p.GlobalPosition;
            if (Mathf.Abs(to.Y) < floor && to.Length() < bestD) { bestD = to.Length(); best = i; }
            if (Steps[i].Act is "open") break;   // a shut barrier is not walked round
        }
        if (best == At && floor > 0.8f) return;
        At = best; _best = 1e9f; Stuck = 0f;
    }
    public void HoldUse(bool on) => Hold(InputActions.Use, on);
    public void Release() { foreach (var a in _held.ToList()) Hold(a, false); }

    /// <summary>One physics frame. False when it has been stuck too long.</summary>
    public bool Tick(PlayerController p, float d)
    {
        if (Done) { Release(); return true; }
        Seconds += d;
        var (at, act) = Steps[At];
        var to = (at - p.GlobalPosition) with { Y = 0f };
        float gap = to.Length(), rise = at.Y - p.GlobalPosition.Y;
        bool there = gap <= Near && Mathf.Abs(rise) <= High && (act != "climb" || Mathf.Abs(rise) < 0.4f && p.IsOnFloor());
        if (there && (ActDone?.Invoke(act) ?? true)) { At++; _best = 1e9f; Stuck = 0f; Hold(InputActions.Use, false); Hold(InputActions.Jump, false); if (Done) Release(); return true; }
        float total = gap + Mathf.Abs(rise);
        if (there) Stuck += d * 0.5f;   // a held Use takes its seconds
        else if (total < _best - 0.1f) { _best = total; Stuck = 0f; }
        else Stuck += d;
        if (act == "climb" && rise > High && Stuck > GiveUp * 0.4f) { int was = At; Rejoin(p, 1.6f); if (At != was) return true; }   // already dropped past the sill
        if (Stuck > GiveUp) { Release(); return false; }
        if (gap > 0.05f)
        {
            float diff = Mathf.Wrap(Mathf.Atan2(-to.X, -to.Z) - p.GlobalRotation.Y, -Mathf.Pi, Mathf.Pi);
            p.RotateY(Mathf.Clamp(diff, -TurnRate * d, TurnRate * d));
            Hold(InputActions.MoveForward, !there && Mathf.Abs(diff) < 0.6f);
        }
        else Hold(InputActions.MoveForward, false);
        // Duck is a tap that latches (held, it goes prone): tap when the body is not as low as it should be
        _duckT -= d;
        bool low = act == "duck" || Sneak && act != "climb";
        if (_held.Contains(InputActions.Duck)) { if (_duckT < 0.3f) Hold(InputActions.Duck, false); }
        else if (p.CrouchLatched != low && _duckT <= 0f) { Hold(InputActions.Duck, true); _duckT = 0.4f; }
        Hold(InputActions.Use, there && act is ("open" or "cover"));
        _jumpT += d;
        if (act == "climb" && rise > 0.4f && gap < 3f) Hold(InputActions.Jump, Mathf.PosMod(_jumpT, 1.1f) < 0.2f);
        else Hold(InputActions.Jump, false);
        return true;
    }
}
