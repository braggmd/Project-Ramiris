using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Tuning;

namespace Remiris.Debugging;

/// <summary>12/29, the slice: walks the player's body along a list of points with the player's own buttons, never a teleport.
/// It holds forward, jumps at a ledge ("climb"), passes a corner that is no place to stop ("via"), crouches ("duck"), and holds Use at a barrier or the soup table ("open",
/// "cover"), and stands up to throw the cast in its right hand at a crystal lock ("cast"). Used by the slice bot and the break-in checks, so a way in that a body cannot take fails instead of being skipped.</summary>
public sealed class StepWalker
{
    public readonly List<(Vector3 At, string Act)> Steps;
    public int At { get; private set; }
    public float Seconds { get; private set; }
    /// <summary>Seconds without getting nearer to the current step.</summary>
    public float Stuck { get; private set; }
    int _slips;
    public bool Done => At >= Steps.Count;
    /// <summary>Extra "this step is finished" tests for acts that wait on the world (a barrier open, the bowl in hand).</summary>
    public System.Func<string, bool> ActDone;
    /// <summary>Crouch all the way (a quiet player), not only at the low places.</summary>
    public bool Sneak;
    /// <summary>12/30: a patient player: looks before each stretch, waits out of sight until backs are turned, and steps back when
    /// a head turns its way. Needs the building it is in.</summary>
    public BreakIn Watch;
    public float Waited { get; private set; }
    /// <summary>Who stood in the way of the longest wait, and where (for drawing a plan).</summary>
    public string LongWait { get; private set; } = ""; string Blocker = ""; float _longest;
    const float Foresee = 26f, StayFor = 7f, OpenSeconds = 3.2f, CastSeconds = 2.2f, WaitMost = 120f, ConeSlack = 8f, StepHeard = 3f, DropHeard = 7f, ClimbHeard = 8.5f, ClimbSeconds = 1f, TurnLag = 0.9f;   // PROTOTYPE walker numbers (test tooling)
    float _waitT, _lookT; bool _go, _stay; int _planTo = -1, _plannedAt = -1;
    readonly List<(Vector3 Pos, int At)> _trail = new();   // the way it came, to step back along
    /// <summary>How far above or below a step still counts as being on it.</summary>
    public float High = 1.0f;
    const float Near = 0.45f, TurnRate = 9f, GiveUp = 8f;   // PROTOTYPE walker numbers (test tooling)
    BreakIn _in;   // the building, for its coat
    bool Coated => _in != null && GodotObject.IsInstanceValid(_in) && _in.Coated;
    readonly HashSet<string> _held = new();
    float _best = 1e9f, _jumpT, _duckT;

    public StepWalker(IEnumerable<(Vector3, string)> steps) { Steps = steps.ToList(); }

    /// <summary>The walk list of one way into a break-in, in the world.</summary>
    public static StepWalker For(BreakIn b, string way)
    {
        var w = new StepWalker(b.D.Ways.First(x => x.Id == way).Walk.Select(s => (b.W(s.At), s.Act))) { _in = b };
        w.ActDone = act => act switch
        {
            "open" => b.Barriers.All(x => x.Open || x.Def.At.DistanceTo(b.ToLocal(w.Steps[w.At].At)) > 3f),
            "cast" => b.Barriers.All(x => x.Open || x.Def.Eyes.Count == 0 || x.Def.At.DistanceTo(b.ToLocal(w.Steps[w.At].At)) > 12f),
            "cover" => b.Covered || b.Seen,   // once seen, no bowl hides anybody
            "coat" => b.Coated || b.Seen,
            "cut" => b.RopeCut || b.RungBy.Length > 0,
            _ => true,
        };
        w.CastAt = at => b.Barriers.Where(x => !x.Open && x.Def.Eyes.Count > 0).OrderBy(x => b.W(x.Def.At).DistanceTo(at)).Select(x => (Vector3?)b.W(x.Def.Eyes[0])).FirstOrDefault();
        return w;
    }
    /// <summary>What a "cast" step aims at, from where the step stands.</summary>
    public System.Func<Vector3, Vector3?> CastAt;
    float _castT;

    /// <summary>The same way out again, for a player nobody has seen. Null for a way that drops in from a roof.</summary>
    public static StepWalker Back(BreakIn b, string way)
    {
        var walk = b.D.Ways.First(x => x.Id == way).Walk;
        if (walk.Any(s => s.Act == "climb")) return null;
        var back = walk.AsEnumerable().Reverse().Select(s => (b.W(s.At), s.Act == "open" ? "duck" : s.Act is "via" or "duck" ? s.Act : "")).ToList();
        int gate = back.Count - 1 - walk.FindIndex(s => s.Act == "open");   // in by another way: this one is still shut, and opens from the inside too
        if (gate > 0 && gate < back.Count && !b.Barriers.Any(x => x.Open && b.W(x.Def.At).DistanceTo(back[gate].Item1) < 2.5f)) back[gate - 1] = (back[gate - 1].Item1, "open");
        var w = new StepWalker(back) { _in = b, Sneak = true };
        w.ActDone = act => act != "open" || b.Barriers.All(x => x.Open || x.Def.At.DistanceTo(b.ToLocal(w.Steps[w.At].At)) > 3f);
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
            if (Mathf.Abs(to.Y) < floor && to.Length() < bestD && ClearLine(p, Steps[i].At)) { bestD = to.Length(); best = i; }
            if (Steps[i].Act is "open") break;   // a shut barrier is not walked round
        }
        if (bestD > 1e8f && floor <= 0.8f)   // chased out through a wall's other side: back round by the last step it can see
            for (int i = At - 1; i >= 0; i--) if (Mathf.Abs(Steps[i].At.Y - p.GlobalPosition.Y) < floor && ClearLine(p, Steps[i].At)) { best = i; break; }
        if (best == At && floor > 0.8f) return;
        At = best; _best = 1e9f; Stuck = 0f;
    }
    /// <summary>Room for a body between two points: three rays, a body's width apart.</summary>
    public static bool ClearLine(Node3D world, Vector3 a, Vector3 b)
    {
        var side = (b - a).Slide(Vector3.Up).Normalized().Rotated(Vector3.Up, Mathf.Pi / 2f) * 0.35f;
        foreach (float k in new[] { -1f, 0f, 1f })
        {
            using var ray = PhysicsRayQueryParameters3D.Create(a + side * k + Vector3.Up * 0.7f, b + side * k + Vector3.Up * 0.7f, 1);
            var hit = world.GetWorld3D().DirectSpaceState.IntersectRay(ray);
            if (hit.Count > 0 && !(hit["collider"].AsGodotObject() is Node n && (n.IsInGroup("enemy") || n is PlayerController))) return false;
        }
        return true;
    }
    static bool ClearLine(PlayerController p, Vector3 to)
    {
        using var ray = PhysicsRayQueryParameters3D.Create(p.GlobalPosition + Vector3.Up * 0.7f, to + Vector3.Up * 0.7f, 1, new Godot.Collections.Array<Rid> { p.GetRid() });
        var hit = p.GetWorld3D().DirectSpaceState.IntersectRay(ray);
        return hit.Count == 0 || hit["collider"].AsGodotObject() is Node n && n.IsInGroup("enemy");
    }
    public void HoldUse(bool on) => Hold(InputActions.Use, on);
    public void Release() { foreach (var a in _held.ToList()) Hold(a, false); }

    static bool Sees(BreakIn b, EnemyAI e, Vector3 at, Vector3 fwd, Vector3 me, out float share)
    {
        var chest = me + Vector3.Up * 0.8f; var eye = at + Vector3.Up * (e.Def.Height * 0.85f); var line = chest - eye;
        float range = e.Def.SightRange * (e.HasMeta("spotter") ? StealthWorld.SpotterSight : 1f);
        share = line.Length() / range;
        if (share > 1f) return false;
        var flat = line with { Y = 0f };
        if (line.Length() > 1f && Mathf.RadToDeg((fwd with { Y = 0f }).AngleTo(flat)) > e.Def.SightHalfAngleDeg + ConeSlack) return false;
        using var ray = PhysicsRayQueryParameters3D.Create(eye, chest, 1, new Godot.Collections.Array<Rid> { e.GetRid() });
        var hit = b.GetWorld3D().DirectSpaceState.IntersectRay(ray);
        return hit.Count == 0 || hit["collider"].AsGodotObject() is PlayerController;
    }
    /// <summary>A player who has watched the beats: would anyone notice them over the next seconds if they go on
    /// now as far as step <paramref name="stop"/> and wait there (stop before the current step = stay here)?
    /// The foes are carried along their own beats from where they stand.</summary>
    bool Clear(PlayerController p, int stop, float stay = StayFor)
    {
        const float Dt = 0.4f; int n = Mathf.CeilToInt(Foresee / Dt);
        var foes = Watch.Foes.Where(e => GodotObject.IsInstanceValid(e) && !e.Health.IsDead && !BreakIn.Hunts(e)).ToList();
        var me = new Vector3[n]; var casts = new bool[n]; var climbs = new bool[n]; int reached = stop < At ? 0 : -1; var at = p.GlobalPosition; int step = At; float held = 0f, cast = 0f, speed = LiveTuning.WalkSpeed * LiveTuning.CrouchSpeedFactor * Dt * 0.95f;   // turning and starting cost a little
        for (int i = 0; i < n; i++)
        {
            float left = Watch.OffWalls(at) ? speed * 1.9f : speed;   // upright out in the street
            while (left > 0f && step <= stop)
            {
                climbs[i] |= Steps[step].Act == "climb";   // (also one that is over within the slice)
                var to = Steps[step].At - at;
                if (to.Y < -1f && (to with { Y = 0f }).Length() is var flat && flat > 0.3f) { float go1 = Mathf.Min(flat, left); at += (to with { Y = 0f }).Normalized() * go1; left -= go1; continue; }   // off an edge: along first, then down
                if (to.Length() > left) { at += to.Normalized() * left; break; }
                left -= to.Length(); at = Steps[step].At;
                if (Steps[step].Act == "open" && !(ActDone?.Invoke("open") ?? true) && (held += Dt) < OpenSeconds) break;
                if (Steps[step].Act == "cast" && !(ActDone?.Invoke("cast") ?? true) && (casts[i] = true) && (cast += Dt) < CastSeconds) break;
                step++;
            }
            me[i] = at; climbs[i] |= step < Steps.Count && Steps[step].Act == "climb";   // a stair is walked, a ledge is jumped at
            if (step >= Steps.Count) { n = i + 1; reached = i; break; }   // got there
            if (step > stop && reached < 0) reached = i;
            if (reached >= 0 && (i - reached) * Dt >= stay) { n = i + 1; break; }
        }
        if (reached < 0) return false;
        foreach (var e in foes)
        {
            if (Watch.Covered) break;
            bool blindToCoat = Coated && !e.HasMeta("knows");
            if (blindToCoat) continue;
            float aware = e.Sense.Awareness; var f = e.GlobalPosition; var fwd = e.Forward; int wp = e.LoopAt; bool turned = e.Loop.Count < 2 || e.Forward.Dot(((e.Loop[wp] - f) with { Y = 0f }).Normalized()) > 0.6f;
            float stand = e.BeatLeft > 0f || !turned ? Mathf.Max(0f, e.BeatLeft) + TurnLag : 0f;   // a body takes a moment to come about
            for (int i = 0; i < n; i++)
            {
                if (e.Loop.Count > 1 && e.State == AiState.Patrol)
                {
                    if (((e.Loop[wp] - f) with { Y = 0f }).Length() < 0.8f) { wp = (wp + 1) % e.Loop.Count; stand = e.BeatStand + TurnLag; }
                    if (stand > 0f) stand -= Dt;
                    else { fwd = ((e.Loop[wp] - f) with { Y = 0f }).Normalized(); f += fwd * e.Def.PatrolSpeed * e.BeatPace * Dt; }
                }
                if (Coated && me[i].DistanceTo(f) > Constants.CoatKnownReach + 1f) continue;   // too far off to know the face
                if ((casts[i] || !Watch.OffWalls(me[i])) && Sees(Watch, e, f, fwd, me[i], out var share)) aware += Dt * Mathf.Lerp(e.Def.SightRateNear, e.Def.SightRateFar, share);
                else if (i > 0 && me[i].DistanceTo(me[i - 1]) > 0.1f && (climbs[i] && me[i].Y > me[i - 1].Y + 0.2f) is var up && me[i].DistanceTo(f) < (me[i].Y < me[i - 1].Y - 1f ? DropHeard : up ? ClimbHeard : StepHeard)) aware += (up ? ClimbSeconds : Dt) * e.Def.HearRate;
                if (aware >= e.Def.SuspiciousAt) { Blocker = $"foe {Watch.Foes.IndexOf(e)} at {Watch.ToLocal(f).Snapped(0.1f)} would notice at {Watch.ToLocal(me[i]).Snapped(0.1f)} in {i * Dt:0.0}s (going to step {stop + 1})"; return false; }
            }
        }
        return true;
    }
    /// <summary>True while it holds still, or steps back out of a line of sight.</summary>
    bool Wait(PlayerController p, float d)
    {
        if ((_lookT -= d) <= 0f)
        {
            _lookT = 0.15f;
            if (At > _planTo || At != _plannedAt && Steps[At - 1 < 0 ? 0 : At - 1].Act != "via")   // looked at afresh at every step of the way
            {
                int k = Enumerable.Range(At, Steps.Count - At).Reverse().FirstOrDefault(j => Steps[j].Act != "via" && Clear(p, j), -1);
                if (k >= 0) _planTo = k;
                else if (At <= _planTo && Clear(p, Mathf.Min(_planTo, Steps.Count - 1), 2f)) { }   // as planned
                else if (_waitT > WaitMost) _planTo = Steps.Count;
                else if (At > _planTo || Clear(p, At - 1) || !Clear(p, At, 0f)) _planTo = At - 1;   // hold here or step back; the old plan goes on only while its next stretch is still clear
                _plannedAt = At;
            }
            _go = At <= _planTo;
            if (_go) _waitT = 0f;
            _stay = _go || Clear(p, At - 1);
        }
        if (_go) { if (_trail.Count == 0 || _trail[^1].Pos.DistanceTo(p.GlobalPosition) > 0.8f) _trail.Add((p.GlobalPosition, At)); return false; }
        _waitT += d; Waited += d;
        if (_waitT > _longest) { _longest = _waitT; if (!Clear(p, At)) LongWait = $"{_waitT:0}s before step {At + 1}: {Blocker}"; }
        Hold(InputActions.Use, false); Hold(InputActions.Jump, false);
        while (!_stay && _trail.Count > 0 && ((_trail[^1].Pos - p.GlobalPosition) with { Y = 0f }).Length() < 0.4f) { At = _trail[^1].At; _best = 1e9f; Stuck = 0f; _trail.RemoveAt(_trail.Count - 1); }
        var back = !_stay && _trail.Count > 0 ? (_trail[^1].Pos - p.GlobalPosition) with { Y = 0f } : Vector3.Zero;
        if (back.Length() < 0.2f) { Hold(InputActions.MoveForward, false); return true; }
        float diff = Mathf.Wrap(Mathf.Atan2(-back.X, -back.Z) - p.GlobalRotation.Y, -Mathf.Pi, Mathf.Pi);
        p.RotateY(Mathf.Clamp(diff, -TurnRate * d, TurnRate * d));
        Hold(InputActions.MoveForward, Mathf.Abs(diff) < 0.6f);
        return true;
    }

    /// <summary>One physics frame. False when it has been stuck too long.</summary>
    public bool Tick(PlayerController p, float d)
    {
        if (Done) { Release(); return true; }
        Seconds += d;
        var (at, act) = Steps[At];
        var to = (at - p.GlobalPosition) with { Y = 0f };
        float gap = to.Length(), rise = at.Y - p.GlobalPosition.Y;
        if (act == "climb" && At + 1 < Steps.Count && Steps[At + 1].Act == "climb" && p.IsOnFloor() && Steps[At + 1].At - p.GlobalPosition is var on && (on with { Y = 0f }).Length() <= Near && Mathf.Abs(on.Y) < 0.4f)
        {   // 12/30: one jump took two steps of a stair: carry on from the higher one
            At++; _best = 1e9f; Stuck = 0f; return true;
        }
        bool there = gap <= Near && Mathf.Abs(rise) <= High && (act is not ("climb" or "leap") || Mathf.Abs(rise) < 0.4f && p.IsOnFloor());
        if (there && (ActDone?.Invoke(act) ?? true)) { At++; _best = 1e9f; Stuck = 0f; Hold(InputActions.Use, false); Hold(InputActions.Jump, false); if (Done) Release(); return true; }
        // Duck is a tap that latches (held, it goes prone): tap when the body is not as low as it should be
        _duckT -= d;
        bool low = act == "duck" || Sneak && !Coated && !(act == "cast" && there) && (act != "climb" || gap > 1.6f) && !(Watch?.OffWalls(p.GlobalPosition) ?? false);
        if (_held.Contains(InputActions.Duck)) { if (_duckT < 0.3f) Hold(InputActions.Duck, false); }
        else if (p.CrouchLatched != low && _duckT <= 0f) { Hold(InputActions.Duck, true); _duckT = 0.4f; }
        if (Watch != null && act != "cover" && p.IsOnFloor() && Wait(p, d)) return true;
        float total = gap + Mathf.Abs(rise);
        if (there) Stuck += d * 0.5f;   // a held Use takes its seconds
        else if (total < _best - 0.1f) { _best = total; Stuck = 0f; }
        else Stuck += d;
        if (act == "climb" && rise > 1.9f && p.IsOnFloor() && Stuck > 1f && _slips < 4 && At > 0 && Steps[At - 1].Act == "climb")
        {   // slid off the first of two crates: up that one again
            _slips++; At--; _best = 1e9f; Stuck = 0f; return true;
        }
        if (act == "climb" && rise > High && Stuck > GiveUp * 0.4f) { int was = At; Rejoin(p, 1.6f); if (At != was) return true; }   // already dropped past the sill
        if (Stuck > GiveUp) { Release(); return false; }
        if (gap > 0.05f)
        {
            float diff = Mathf.Wrap(Mathf.Atan2(-to.X, -to.Z) - p.GlobalRotation.Y, -Mathf.Pi, Mathf.Pi);
            p.RotateY(Mathf.Clamp(diff, -TurnRate * d, TurnRate * d));
            Hold(InputActions.MoveForward, !there && Mathf.Abs(diff) < 0.6f);
        }
        else Hold(InputActions.MoveForward, false);
        Hold(InputActions.Use, there && act is ("open" or "cover" or "coat" or "cut"));
        if (act == "cast" && there && CastAt?.Invoke(at) is { } target)
        {   // up on its feet (a crouched cast is another cast), eyes on the crystal, hold and let go
            Hold(InputActions.MoveForward, false);
            _castT += d;
            p.AimAt(target);
            Hold(InputActions.HandRight, !p.Movement.IsCrouching && Mathf.PosMod(_castT, 2f) is > 0.3f and < 1.1f);
        }
        else { _castT = 0f; Hold(InputActions.HandRight, false); }
        _jumpT += d;
        if (act is "leap" or "climb" && p.Traverse.Now != Remiris.Movement.Traversal.Mode.None)
        {   // caught a lip with its hands: up over it when that is the way, or let go
            Hold(InputActions.MoveForward, false); Hold(InputActions.Jump, Mathf.PosMod(_jumpT, 0.6f) < 0.2f); return true;
        }
        if (act == "leap")
        {   // 12/31: a running jump over a gap or up to a ledge: turned the right way first, one press, and forward all the way
            bool set = Mathf.Abs(Mathf.Wrap(Mathf.Atan2(-to.X, -to.Z) - p.GlobalRotation.Y, -Mathf.Pi, Mathf.Pi)) < 0.12f;
            if (p.IsOnFloor() && !there) { Hold(InputActions.MoveForward, set); if (!set) _jumpT = 0f; }
            else
            {   // in the air: as long to go as it takes to come down on the ledge, and a pull back when that is too far
                float g = Constants.Gravity, vy = p.Velocity.Y, under = vy * vy - 2f * g * rise, t = under > 0f ? (vy + Mathf.Sqrt(under)) / g : 0f;
                float go = (p.Velocity with { Y = 0f }).Dot(gap > 0.01f ? to / gap : Vector3.Zero) * t;
                Hold(InputActions.MoveForward, go < gap); Hold(InputActions.MoveBack, go > gap + 0.35f);
            }
            if (p.IsOnFloor()) Hold(InputActions.MoveBack, false);
            if (p.IsOnFloor() && rise > 2.6f) { Release(); return false; }   // fell off the way: look for it again from here
            Hold(InputActions.Jump, set && !there && (rise > 0.4f || gap > 0.8f) && Mathf.PosMod(_jumpT, 1.1f) is > 0.02f and < 0.3f);
            return true;
        }
        if (act == "climb" && rise > 0.4f && gap < 3f) Hold(InputActions.Jump, Mathf.PosMod(_jumpT, 1.1f) < 0.2f);
        else Hold(InputActions.Jump, false);
        return true;
    }
}
