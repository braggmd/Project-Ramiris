using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Player;
using Remiris.Story;
using Remiris.Systems;

namespace Remiris.Debugging;

/// <summary>12/29: the fight bot also WALKS the two-hour slice. Where the plain fight bot skips every walk, this one goes to the
/// story's mark on foot through the streets, takes a break-in by one of its ways with the player's own buttons, leaves
/// people who have not noticed it alone, and fights whoever hunts it. It writes down where it stuck, how long each walk
/// took, and how each break-in went. The labyrinth's puzzle rooms are still skipped (its fights are not).
///   godot --headless --path . --fixed-fps 60 -- --new-game --slice-bot=REPORT.json [--slice-ways=window,hatch] [--slice-lane] [--slice-duels] [--slice-patient] [--slice-morning]
/// 12/30: it robs the jobs in the order the story marks them (the small houses, then the Counting house) and, with --slice-duels,
/// calls out the three named fighters.</summary>
public sealed partial class FightBot
{
    public bool Walks;
    /// <summary>--slice-patient: waits for backs to turn in a break-in instead of walking straight through.</summary>
    public bool Patient;
    /// <summary>--slice-direct: skip the smaller houses round a big one, and the watch's help with it: the squad is at home.</summary>
    public bool Direct;
    /// <summary>The way to take into each break-in (the first of the place's ways that is on this list; else its first).</summary>
    public readonly List<string> Ways = new();
    public readonly List<string> WalkStucks = new(), BreakInLog = new();
    public float WalkSeconds, WalkMetres;
    bool _rejoin;
    StepWalker _walker; BreakIn _walkIn, _gaveUp; int _walkDeaths = -1;
    bool _cartTick; Vector3 _walkTo; List<Vector3> _path; int _pathAt; int _walkPlans; float _walkBest = 1e9f, _walkStuck; Vector3 _walkLast;
    static BreakIn Now => Campaign.Instance is { } c && GodotObject.IsInstanceValid(c) ? c.CurrentBreakIn : null;

    /// <summary>Someone in a break-in who is not after the player: a quiet player walks past.</summary>
    static bool LeftAlone(EnemyAI e) => e.HasMeta("fed") || Active is { Walks: true } && (e.Blind && (e.Tag ?? "").Contains("duel") || InBreakIn(e));
    static bool InBreakIn(EnemyAI e) => Now is { } b && GodotObject.IsInstanceValid(b) && (b.Beast == e && !b.BeastLoose || e.Asleep || b.Sleepers.Any(x => x.Body == e && !x.Def.Turned && e.Health.Current >= e.Health.MaxHealth && !BreakIn.Hunts(e)) || b.Foes.Contains(e) && !BreakIn.Hunts(e) && e.Health.Current >= e.Health.MaxHealth);

    /// <summary>12/30: a street foe on the other side of a break-in's wall is not a fight yet. (Taken for one, the bot was put
    /// beside it, through the wall, and then could not find its way back in.)</summary>
    static bool BehindWall(EnemyAI e, PlayerController p)
    {
        if (Active is not { Walks: true } || Now is not { Live: true } b || b.Foes.Contains(e)) return false;
        bool In(Vector3 at) => b.ToLocal(at) is var l && Mathf.Abs(l.X) < b.D.Half.X && Mathf.Abs(l.Z) < b.D.Half.Y;
        if (In(p.GlobalPosition) == In(e.GlobalPosition)) return false;
        using var ray = PhysicsRayQueryParameters3D.Create(p.GlobalPosition + Vector3.Up, e.GlobalPosition + Vector3.Up, 1, new Godot.Collections.Array<Rid> { p.GetRid(), e.GetRid() });
        return p.GetWorld3D().DirectSpaceState.IntersectRay(ray).Count > 0;
    }

    BreakIn.Way WayFor(BreakIn b) => b.D.Ways.FirstOrDefault(w => Ways.Contains(w.Id)) ?? b.D.Ways[0];

    /// <summary>One frame of walking. False when there is nothing to walk to (then the story is moved on as before).</summary>
    bool SliceWalk(Campaign c, PlayerController p, float dt)
    {
        HearStreet(p);
        if (p.Health.IsDead || p.IsStone || p.Downed || p.CutsceneLock || p.ChildMode) { _walker?.Release(); return false; }
        // a place comes alive while the player is still well off: walk the streets to it first
        if (_backing != null && (Now != _backing || _backDeaths != Deaths || _backing.ToLocal(p.GlobalPosition).DistanceTo(WayFor(_backing).Walk[0].At) < 3f)) _backing = null;
        // the three small houses before the big one, as the quest asks
        var asked = Campaign.JobQuests.FirstOrDefault(q => QuestCampaign.Current == q.Quest);
        if (Direct) foreach (var f in StoryFlags.All.Where(f => f.StartsWith("squad.") && f.Contains(".held.")).ToList()) StoryFlags.Clear(f);
        // (--slice-direct: straight to the house the quest is about)
        var small = asked != null && !Direct ? Campaign.OpenJobs.Where(x => asked.Houses.Contains(x.D.Id) && x.D.Id != asked.Final && x != _gaveUp).OrderBy(x => x.GlobalPosition.DistanceTo(p.GlobalPosition)).FirstOrDefault() : null;
        if (_backing == null && Now is { Live: true } b && (small == null || b == small || b.Inside) && (b.Inside || _walkIn == b && _walker != null && _walkDeaths == Deaths || b.ToLocal(p.GlobalPosition).DistanceTo(WayFor(b).Walk[0].At) < 3f || _gaveUp == b))
        {
            if (_gaveUp == b) return false;
            _path = null;
            if (_walkIn != b || _walkDeaths != Deaths || _walker == null)
            {
                _walker?.Release(); ReleaseAll();   // the street walk lets go of its own buttons first
                _walkIn = b; _walkDeaths = Deaths; _outPath = null;
                string way = WayFor(b).Id;
                if (WayFor(b).Walk.Any(s => s.Act == "cast"))
                {   // 12/30: a crystal lock wants a cast the player built (the page's own call; the bot does not read menus)
                    string why = Remiris.Systems.Casts.Build("pyre", "scatter", "leap");
                    p.Caster.Assign(Remiris.Shared.Polarity.Thermal, Remiris.Field.Hand.Right, true);
                    Note($"  built {Foci.Equipped("pyre")?.Name ?? "nothing"}{(why.Length > 0 ? " (" + why + ")" : "")} for the lock");
                }
                _walker = StepWalker.For(b, way);
                _walker.Sneak = way != "front";
                if (Patient && _walker.Sneak) _walker.Watch = b;
                Note($"break-in {b.D.Id}: going by the {way}");
            }
            WalkSeconds += dt;
            if (b.Reached && b.D.Leave) return LeaveWith(b, p, dt);
            if (_rejoin) { _rejoin = false; _walker.Rejoin(p); }
            if (_walker.Done) { if (b.D.GoalUse) _walker.HoldUse(true); return true; }
            if (_walker.Tick(p, dt)) return true;
            if (_backs.GetValueOrDefault(b.D.Id) < 3)
            {   // a fight has pulled it off its way in: out, round, and in again from the start
                _backs[b.D.Id] = _backs.GetValueOrDefault(b.D.Id) + 1; _backing = b; _backDeaths = Deaths; _walker.Release(); _walker = null; _walkIn = null; p.ClearCrouch(); _path = null;
                Note($"  lost its way in ({b.ToLocal(p.GlobalPosition).Snapped(0.1f)}): back round to the start of the {WayFor(b).Id}");
                return true;
            }
            string at = $"{b.D.Id}: stuck at {_walker.Where(p)} (local {b.ToLocal(p.GlobalPosition).Snapped(0.1f)})";
            WalkStucks.Add(at); Note("STUCK " + at);
            _walker = null; _gaveUp = b;
            return false;   // the story moves on; the report keeps the fault
        }
        if (_walker != null) { _walker.Release(); _walker = null; p.ClearCrouch(); }
        if (LaneWalk(c, p, dt)) return true;
        if (MorningWalk(c, p, dt)) return true;
        if (c.Hall is { } hall && GodotObject.IsInstanceValid(hall) && c.MarkAt is { } spot) { _path = null; WalkSeconds += dt; Steer(p, spot, 0.3f, dt, false); return true; }   // the oath's hall: straight up it, and out again
        if (DuelWalk(c, p, dt)) return true;
        if ((small != null ? small.W(WayFor(small).Walk[0].At) : Now is { Live: true } far ? far.W(WayFor(far).Walk[0].At) : c.MarkAt) is not { } mark || c.Fighting || !WorldHome.Open || WorldHome.Away) { _path = null; return false; }
        if (c.CartNow is { } cart && GodotObject.IsInstanceValid(cart) && (mark - p.GlobalPosition).Length() > (cart.GlobalPosition - p.GlobalPosition).Length() + 60f)
        {   // 12/31: a carter waits on the plaza for the far places: take the ride
            mark = cart.GlobalPosition;
            if ((mark - p.GlobalPosition).Slide(Vector3.Up).Length() < 2.4f) { ReleaseAll(); if ((_cartTick = !_cartTick)) Input.ActionPress(InputActions.Use); else Input.ActionRelease(InputActions.Use); return true; }
        }
        if (_path == null || _walkTo.DistanceTo(mark) > 1f) { _walkPlans = 0; _walkTo = mark; _path = WayOut(p.GlobalPosition, mark); _pathAt = 0; _walkBest = 1e9f; _walkStuck = 0f; Note($"walking {(mark - p.GlobalPosition).Length():0} m to '{c.Objective}' by {_path.Count} points"); }
        WalkSeconds += dt;
        WalkMetres += Mathf.Min(1f, (p.GlobalPosition - _walkLast).Slide(Vector3.Up).Length()); _walkLast = p.GlobalPosition;
        var to = _path[_pathAt];
        float d = (to - p.GlobalPosition).Slide(Vector3.Up).Length();
        if (d < (_pathAt + 1 >= _path.Count ? 0.6f : (_path[_pathAt + 1] - to).Length() < 12f ? 0.7f : 4f)) { if (_pathAt + 1 < _path.Count) { _walkPlans = 0; _pathAt++; _walkBest = 1e9f; _walkStuck = 0f; Note($"  point {_pathAt}/{_path.Count} at {(p.GlobalPosition - WorldHome.Kit.CityCentre).Snapped(1f)}, {RunSeconds:0} s into the run"); } return true; }
        if (d < _walkBest - 0.5f) { _walkBest = d; _walkStuck = 0f; }
        else if ((_walkStuck += dt) > 2.5f && _walkPlans < 3)
        {   // a fight pulled it off the line it had planned: look at the map again from here
            _walkPlans++; _path = WayOut(p.GlobalPosition, mark); _pathAt = 0; _walkBest = 1e9f; _walkStuck = 0f;
            return true;
        }
        else if (_walkStuck > 30f)
        {
            string at = $"street: {d:0} m short of {(to - WorldHome.Kit.CityCentre).Snapped(1f)} at {(p.GlobalPosition - WorldHome.Kit.CityCentre).Snapped(0.1f)}, in the way {InTheWay(p, to)} ('{c.Objective}')";
            WalkStucks.Add(at); Note("STUCK " + at);
            p.TeleportTo(to + Vector3.Up * 0.5f, p.Rotation.Y); Teleports++; _walkBest = 1e9f; _walkStuck = 0f;
            return true;
        }
        // a player who meets a wall slides along it
        var dir = Around(p, to, dt);
        Steer(p, p.GlobalPosition + dir, 0.3f, dt, false);
        Hold(InputActions.Sprint, d > 12f && _aroundT <= 1f);
        return true;
    }

    /// <summary>--spine-way=bell|fodder|snow|shut|stand: how it plays the road below the Spine gate (stand: fights whatever is nearest).</summary>
    public string SpineWay = "bell"; float _spineNote;
    /// <summary>12/30: the Spine road is about the carts. True: this frame went into walking or using something; false: fight the foes, first things first.</summary>
    bool SpineWalk(Campaign c, PlayerController p, ref List<EnemyAI> foes, float dt)
    {
        if (c.Spine is not { Live: true } r || !GodotObject.IsInstanceValid(r)) return false;
        var me = r.ToLocal(p.GlobalPosition);
        bool Go(Vector3 at, float near, string hold)
        {
            bool there = (at - me).Slide(Vector3.Up).Length() < near;
            p.Lock?.Release("fight bot: walking"); WalkSeconds += dt; Hold(InputActions.HandLeft, false); Hold(InputActions.Use, there && hold.Length > 0);
            if (there) { Hold(InputActions.MoveForward, false); Hold(InputActions.Sprint, false); } else { Steer(p, r.W(SpineRoad.Via(me, at)), 0.3f, dt, false); Hold(InputActions.Sprint, true); }
            return true;
        }
        if ((_spineNote -= dt) <= 0f) { _spineNote = 10f; Note($"  road {r.Seconds:0}s: {r.Through} in, {r.Lost} lost, carts at {string.Join(" ", r.Carts.Where(x => !x.Done).Select(x => $"{x.Z:0}({x.Hits:0})"))}; me {me.Snapped(0.1f)} hp {p.Health.Current:0}; bells {string.Join(" ", r.Ringers.Where(x => Alive(x.Body)).Select(x => $"{r.ToLocal(x.Body.GlobalPosition).Z:0}{(SpineRoad.Rings(x) ? "*" : "")}"))}; flock {r.Flock.Count(b => Alive(b.E))} fed {r.FedCount}; hulk {string.Join(" ", r.Ringers.Where(x => x.Hulk != null).Select(x => Alive(x.Hulk) ? $"{r.ToLocal(x.Hulk.GlobalPosition).Z:0} loose={x.Hulk.Unleashed} still={x.Hulk.FrozenByDirector} hp {x.Hulk.Health.Current:0}" : "dead"))}"); }
        if (r.SnowComing && Mathf.Abs(me.Z - SpineRoad.NarrowsZ) < 7f) return Go(new Vector3(0f, 0f, SpineRoad.NarrowsZ - 9f), 0.6f, "");
        if (r.Left == 0) return Go(SpineRoad.HomeAt, 0.6f, "");
        // somebody with its teeth in the player comes first
        if (foes.Any(e => e.GlobalPosition.DistanceTo(p.GlobalPosition) < 3f && e.Errand == null)) { Hold(InputActions.Use, false); return false; }
        if (SpineWay == "shut") return Go(SpineRoad.WinchAt + new Vector3(1.5f, 0f, 0f), 0.7f, "drop");
        if (SpineWay == "fodder" && r.Sledges.FirstOrDefault(f => !f.Open) is { } hay) return Go(hay.At + new Vector3(-Mathf.Sign(hay.At.X) * 1.7f, 0f, 0f), 0.8f, "open");
        if (SpineWay == "snow" && !r.SnowDown)
        {
            var by = SpineRoad.PropAt + new Vector3(2.2f, 0f, 0f);   // the prop from the road's side, then out from under it
            int under = r.Flock.Select(b => b.E).Concat(r.Ringers.SelectMany(x => new[] { x.Body, x.Hulk })).Count(e => Alive(e) && Mathf.Abs(r.ToLocal(e.GlobalPosition).Z - SpineRoad.NarrowsZ) < 4f);
            return Go(by, 0.7f, (under >= 2 || r.Ringers.Any(x => Alive(x.Body) && Mathf.Abs(r.ToLocal(x.Body.GlobalPosition).Z - SpineRoad.NarrowsZ) < 4f)) && !r.Carts.Any(x => !x.Done && Mathf.Abs(x.Z - SpineRoad.NarrowsZ) < 5f) ? "prop" : "");
        }
        Hold(InputActions.Use, false);
        if (SpineWay != "stand") foes = foes.OrderBy(e => r.Ringers.Any(x => x.Body == e && SpineRoad.Rings(x)) ? 0 : 1).ToList();
        else foes = foes.Where(e => r.ToLocal(e.GlobalPosition).Z < 40f).ToList();
        if (foes.Count > 0 && r.ToLocal(foes[0].GlobalPosition) is var goal && (goal - me).Length() > 8f) return Go(goal with { Y = 0f }, 2f, "");
        return foes.Count == 0 && Go(SpineRoad.HoldAt + new Vector3(0f, 0f, 12f), 1f, "");
    }

    BreakIn _backing; int _backDeaths; readonly Dictionary<string, int> _backs = new();

    // ---- 12/30: a player who meets a building keeps a hand on its wall until the way is nearer than it was
    /// <summary>For the report: the first thing between the bot and where it could not get.</summary>
    static string InTheWay(PlayerController p, Vector3 to)
    {
        using var ray = PhysicsRayQueryParameters3D.Create(p.GlobalPosition + Vector3.Up * 0.7f, (to with { Y = p.GlobalPosition.Y }) + Vector3.Up * 0.7f, uint.MaxValue, new Godot.Collections.Array<Rid> { p.GetRid() });
        var hit = p.GetWorld3D().DirectSpaceState.IntersectRay(ray);
        return hit.Count == 0 ? "nothing" : $"{(hit["collider"].AsGodotObject() as Node)?.Name} at {(hit["position"].AsVector3() - WorldHome.Kit.CityCentre).Snapped(0.1f)}";
    }
    Vector3 _navFrom; float _navT, _navOff;   // the foes' ground can lead nowhere (a closed yard): given up for a while when it gets the bot no further
    Vector3 _aroundTo; Vector3? _aroundNav; float _aroundBest, _aroundT, _aroundSide = 1f, _aroundLook, _aroundOff;
    Vector3 Around(PlayerController p, Vector3 to, float dt)
    {
        var way = (to - p.GlobalPosition).Slide(Vector3.Up);
        if (_aroundTo.DistanceTo(to) > 1f) { _aroundTo = to; _aroundBest = 1e9f; _aroundT = 0f; _aroundSide = 1f; }
        if (way.Length() < _aroundBest - 0.5f) { _aroundBest = way.Length(); _aroundT = 0f; }
        else if ((_aroundT += dt) > 1f && (int)((_aroundT - dt) / 14f) != (int)(_aroundT / 14f)) _aroundSide = -_aroundSide;   // that way round leads nowhere
        if (_aroundT <= 1f) { _navT = 0f; _navFrom = p.GlobalPosition; return way; }
        _navOff -= dt;
        if ((_navT += dt) > 2.5f) { if (_aroundNav != null && p.GlobalPosition.DistanceTo(_navFrom) < 2.5f) _navOff = 14f; _navT = 0f; _navFrom = p.GlobalPosition; }
        if ((_aroundLook -= dt) <= 0f)
        {
            _aroundLook = 0.2f; _aroundOff = 0f; _aroundNav = null;
            if (_navOff <= 0f && Remiris.AI.AiNav.EnsureAround(p, p.GlobalPosition) && Remiris.AI.AiNav.Ready(p.GetWorld3D()))
            {   // the walkable ground the foes use, where it is baked
                var path = Remiris.AI.AiNav.PathOf(p.GetWorld3D(), p.GlobalPosition, to).Where(q => (q - p.GlobalPosition).Slide(Vector3.Up).Length() > 0.6f).ToArray();
                if (path.Length > 0 && (path[^1] - to).Slide(Vector3.Up).Length() < way.Length() - 1f) { _aroundNav = path[0]; }
            }
            for (float a = 0f; a <= 2.9f; a += 0.3f)
                if (StepWalker.ClearLine(p, p.GlobalPosition, p.GlobalPosition + way.Normalized().Rotated(Vector3.Up, a * _aroundSide) * 2.5f)) { _aroundOff = a * _aroundSide; break; }
        }
        if (_aroundNav is { } corner) return (corner - p.GlobalPosition).Slide(Vector3.Up);
        return way.Rotated(Vector3.Up, _aroundOff);
    }

    // ---- 12/30: out of a house with the goods, by the front
    List<Vector3> _outPath; BreakIn _backOut; int _outAt; float _outT;
    /// <summary>The hill's shaft is a drop: nobody climbs out of it with someone in tow.</summary>
    string OutBy(BreakIn b) => b.D.Id == "cold_pens" && WayFor(b).Id == "shaft" ? "channel" : WayFor(b).Id;
    /// <summary>Out of the hill: back along the front way from its nearest corner; from outside, straight off.</summary>
    static List<Vector3> HillOut(BreakIn b, PlayerController p)
    {
        var l = b.ToLocal(p.GlobalPosition); l.Y = 0f;
        if (Mathf.Abs(l.X) > b.D.Half.X || Mathf.Abs(l.Z) > b.D.Half.Y) return new() { b.W(l.Normalized() * (b.D.Radius + 10f)) };
        var walk = b.D.Ways.First(w => w.Id == "front").Walk.Select(s => s.At).ToList();
        int near = Enumerable.Range(0, walk.Count).OrderBy(i => StepWalker.ClearLine(p, p.GlobalPosition, b.W(walk[i])) ? walk[i].DistanceTo(l) : 100f + walk[i].DistanceTo(l)).First();
        return Enumerable.Range(0, near + 1).Reverse().Select(i => b.W(walk[i])).Append(b.W(new Vector3(0f, 0f, -b.D.Radius - 10f))).ToList();
    }
    bool LeaveWith(BreakIn b, PlayerController p, float dt)
    {
        if (_outPath == null && _backOut != b && Patient && !b.Seen && WayFor(b).Id != "front" && StepWalker.Back(b, OutBy(b)) is { } same)
        {   // nobody has seen it: out the way it came
            _backOut = b; _walker?.Release(); _walker = same; _walker.Watch = b;
            Note($"  got it unseen ({b.D.Id}); back out by the {OutBy(b)}");
        }
        if (_outPath == null && _backOut == b && !b.Seen && _walker is { Done: false } && _walker.Tick(p, dt)) return true;
        if (_outPath == null) { if (_backOut == b && _walker != null) Note($"  the way back ended at {_walker.Where(p)}"); _walker?.Release(); p.ClearCrouch(); _outPath = b.D.Id == "cold_pens" ? HillOut(b, p) : WayOut(p.GlobalPosition, b.W(b.D.Front + new Vector3(0f, 0f, -8f))); _outAt = 0; _outT = 0f; Note($"  got it ({b.D.Id}, bell '{b.RungBy}', rope cut={b.RopeCut}); out by the front"); }
        _outT += dt;
        if (_outT > 40f) { WalkStucks.Add($"{b.D.Id}: not out in 40 s at {b.ToLocal(p.GlobalPosition).Snapped(0.1f)}, point {_outAt} of {string.Join(" ", _outPath.Select(q => b.ToLocal(q).Snapped(0.1f)))}, in the way {InTheWay(p, _outPath[_outAt])}"); Note("STUCK " + WalkStucks[^1]); p.TeleportTo(_outPath[^1] + Vector3.Up * 0.3f, p.Rotation.Y); Teleports++; _outT = 0f; return true; }
        var to = (_outPath[Mathf.Min(_outAt, _outPath.Count - 1)] - p.GlobalPosition).Slide(Vector3.Up);
        if (to.Length() < 0.7f && _outAt + 1 < _outPath.Count) { _outAt++; return true; }
        // in by another way, this door is still shut: it opens from the inside too
        var next = _outPath[Mathf.Min(_outAt, _outPath.Count - 1)];
        bool shut = b.Barriers.Any(x => !x.Open && x.Def.Eyes.Count == 0 && (b.W(x.Def.At) - p.GlobalPosition).Slide(Vector3.Up).Length() < Remiris.Shared.Constants.BreakInBarrierReach
            && (Geometry3D.GetClosestPointToSegment(b.W(x.Def.At), p.GlobalPosition, next) - b.W(x.Def.At)).Slide(Vector3.Up).Length() < 1f);
        Hold(InputActions.Use, shut); Hold(InputActions.Sprint, false);
        if (shut) { Hold(InputActions.MoveForward, false); return true; }
        Steer(p, p.GlobalPosition + Around(p, _outPath[Mathf.Min(_outAt, _outPath.Count - 1)], dt), 0.3f, dt, false);
        return true;
    }

    // ---- 12/30: the three named fighters (--slice-duels), once the story waits on the jobs
    public bool DuelsOn;
    public readonly List<string> DuelLog = new();
    readonly HashSet<string> _duelGone = new(); string _duelAt = ""; int _duelDied, _duelTries; float _duelT, _duelFrom, _duelHurt; List<Vector3> _duelPath;
    bool DuelWalk(Campaign c, PlayerController p, float dt)
    {
        if (!DuelsOn || c.Fighting || c.Talking || Now is { } job && (job != c.CurrentJob || job.Inside || job.Foes.Any(BreakIn.Hunts)) || WorldHome.Away || StreetDuels.Instance is not { } sd || !GodotObject.IsInstanceValid(sd) || QuestCampaign.Current != "q_tally_house") return false;
        foreach (var w in sd.Sites.Where(x => x.Won && _duelGone.Add(x.Id))) { DuelLog.Add($"{w.Id}: won in {RunSeconds - _duelFrom:0.0} s, {DamageTaken - _duelHurt:0} damage taken"); Note("  duel " + DuelLog[^1]); _duelAt = ""; }
        var s = sd.Sites.Where(x => !x.Won && !_duelGone.Contains(x.Id)).OrderBy(x => sd.W(x).DistanceTo(p.GlobalPosition)).FirstOrDefault();
        if (s == null) return false;
        if (_duelAt != s.Id) { _duelAt = s.Id; _duelT = 0f; _duelTries = 0; _duelPath = WayOut(p.GlobalPosition, sd.W(s)); Note($"to {s.Name}'s ground"); }
        if (_duelDied != Deaths || _duelPath.Count <= 1 && sd.W(s).DistanceTo(p.GlobalPosition) > 60f) { if (_duelDied != Deaths && _duelTries++ < 5) _duelT = 0f; _duelDied = Deaths; _duelPath = WayOut(p.GlobalPosition, sd.W(s)); }   // set down at a district's mouth after a defeat
        WalkSeconds += dt; _duelT += dt;
        if (_duelT > 170f || s.Now == StreetDuels.Phase.Over) { WalkStucks.Add($"duel {s.Id}: not settled ({s.Now}) at {(p.GlobalPosition - WorldHome.Kit.CityCentre).Snapped(0.1f)}, {_duelPath.Count} points left, in the way {InTheWay(p, sd.W(s))}, man {(s.Fighters.Count > 0 && GodotObject.IsInstanceValid(s.Fighters[0]) ? (s.Fighters[0].GlobalPosition - WorldHome.Kit.CityCentre).Snapped(0.1f) : Vector3.Zero)}, next {(_duelPath[0] - WorldHome.Kit.CityCentre).Snapped(0.1f)}"); Note("STUCK " + WalkStucks[^1]); _duelGone.Add(s.Id); _duelAt = ""; return true; }
        var man = s.Fighters.FirstOrDefault(e => GodotObject.IsInstanceValid(e) && !e.Health.IsDead);
        if (man == null || p.GlobalPosition.DistanceTo(man.GlobalPosition) > 12f && _duelPath.Count > 1)
        {
            var next = _duelPath[0]; var way = (next - p.GlobalPosition).Slide(Vector3.Up);
            if (way.Length() < 1.5f && _duelPath.Count > 1) { _duelPath.RemoveAt(0); return true; }
            Steer(p, p.GlobalPosition + Around(p, next, dt), 0.3f, dt, false); Hold(InputActions.Sprint, true);
            return true;
        }
        Hold(InputActions.Sprint, false);
        if (p.GlobalPosition.DistanceTo(man.GlobalPosition) > 3.2f) { Steer(p, p.GlobalPosition + Around(p, man.GlobalPosition, dt), 0.3f, dt, false); return true; }
        if (s.Now == StreetDuels.Phase.Waiting) { ReleaseAll(); _duelFrom = RunSeconds; _duelHurt = DamageTaken; sd.DebugUse = true; Note($"  calling out {s.Name}"); }
        return true;
    }

    // ---- the rebuilt block on the way home (--slice-lane): cut a root, bring the watchman home, give him the plot
    public bool Lane;
    int _laneAt; float _laneT, _laneAll; bool _laneOver; List<Vector3> _lanePath;
    bool LaneWalk(Campaign c, PlayerController p, float dt)
    {
        if (!Lane || _laneOver || c.Fighting || c.Talking || Now is { } job && (job != c.CurrentJob || job.Inside || job.Foes.Any(BreakIn.Hunts)) || !StoryFlags.Has("breakin.soup_hall.done") || WorldHome.Away || WorldHome.Kit is not { } kit || kit.CityBlocks.FirstOrDefault() is not { } b) return false;
        var plot = b.Plots.First(n => n.Def.Id == "s1"); var dov = b.People[0];
        string id = b.Data.Id;
        bool cut = CityWorks.PlotClear(id, "s1"), found = CityWorks.Found(id, dov.Def.Id);
        int at = !cut ? 0 : !found ? 1 : 2;
        if (_lanePath == null || at != _laneAt) { _laneAt = at; _laneT = 0f; _lanePath = WayOut(p.GlobalPosition, b.ToGlobal(new Vector3(-24f, 0f, 0f))); if (at > 0) _lanePath.Clear(); }
        WalkSeconds += dt; _laneT += dt; _laneAll += dt;
        if (_laneT > 90f) { WalkStucks.Add($"lane: step {at} not done in 90 s at {b.ToLocal(p.GlobalPosition).Snapped(0.1f)}"); Note("STUCK " + WalkStucks[^1]); return LaneDone(); }
        if (_lanePath.Count > 0 && b.ToLocal(p.GlobalPosition).Length() > 30f)
        {
            var next = _lanePath[0]; var way = (next - p.GlobalPosition).Slide(Vector3.Up);
            if (way.Length() < (_lanePath.Count > 1 && (_lanePath[1] - next).Length() < 12f ? 0.7f : 2f) && _lanePath.Count > 1) { _lanePath.RemoveAt(0); return true; }
            Steer(p, p.GlobalPosition + Around(p, next, dt), 0.3f, dt, false); Hold(InputActions.Sprint, true);
            return true;
        }
        Hold(InputActions.Sprint, false);
        if (at == 0)
        {   // the root, with the player's own blade
            var root = plot.Holder.GlobalTransform * new Vector3(0f, 0f, plot.Face * 5.9f);
            Steer(p, root, 1.9f, dt);
            return true;
        }
        if (at == 1)
        {
            Steer(p, dov.Spot.At, 1.4f, dt, false);
            Hold(InputActions.Use, p.GlobalPosition.DistanceTo(dov.Spot.At) < 2.2f && _laneT % 1f < 0.2f);
            return true;
        }
        Hold(InputActions.Use, false);
        CityWorks.Settle(id, "s1", dov.Def.Id, out var why);   // the page's own call: the bot does not read menus
        Note($"lane: cut the root, met {dov.Def.Name}, gave the plot {(why.Length > 0 ? "NOT (" + why + ")" : "")} in {_laneAll:0} s; quest {QuestLog.State("q_tallow_lane")} at {QuestLog.Current("q_tallow_lane")?.Id}");
        if (why.Length > 0) WalkStucks.Add("lane: " + why);
        return LaneDone();
    }
    bool LaneDone() { _laneOver = true; Hold(InputActions.Use, false); Hold(InputActions.Sprint, false); ReleaseAll(); _path = null; return true; }

    // ---- the morning after (--slice-morning): down the Warrenrow high street and once round the plaza, listening
    public bool Morning;
    BreakIn _mornOut; bool _mornOver; List<Vector3> _mornPath; float _mornT, _mornStuck, _mornBest;
    bool MorningWalk(Campaign c, PlayerController p, float dt)
    {
        if (!Morning || _mornOver || Lane && !_laneOver || c.Fighting || c.Talking || Now != null || !StoryFlags.Has("breakin.soup_hall.done") || WorldHome.Away || WorldHome.Kit is not { } kit) return false;
        if (_mornPath == null)
        {
            Remiris.World.CityClock.SkipTo(9f);
            Remiris.World.Weather.Forced = Remiris.World.WeatherKind.Clear;
            var street = kit.HeartStreetPaths["warrenrow"].AsEnumerable().Reverse().ToList();
            _mornPath = WayOut(p.GlobalPosition, street[0]); _mornPath.AddRange(street);
            if (kit.RingWalk is { } ring) { int near = Nearest(ring, street[^1]); _mornPath.AddRange(ring.Skip(near).Concat(ring.Take(near))); }
            _mornBest = 1e9f;
            Note($"morning after: {Remiris.World.CityClock.Part}, day {Remiris.World.CityClock.Day}, {_mornPath.Count} points to walk");
        }
        WalkSeconds += dt; _mornT += dt;
        if (_mornPath.Count == 0 || _mornT > 240f) { _mornOver = true; _path = null; ReleaseAll(); Note($"morning after: heard {StreetLog.Count} in {_mornT:0} s, {_mornPath.Count} points left"); return true; }
        float d = (_mornPath[0] - p.GlobalPosition).Slide(Vector3.Up).Length();
        if (_mornStuck > 10f && BreakIn.Standing.Values.Any(x => GodotObject.IsInstanceValid(x) && x != _mornOut && x.ToLocal(p.GlobalPosition) is var l && Mathf.Abs(l.X) < x.D.Half.X && Mathf.Abs(l.Z) < x.D.Half.Y))
        {   // the walk was planned before a house pulled it inside: out by the door first
            _mornOut = BreakIn.Standing.Values.First(x => GodotObject.IsInstanceValid(x) && x.ToLocal(p.GlobalPosition) is var l && Mathf.Abs(l.X) < x.D.Half.X && Mathf.Abs(l.Z) < x.D.Half.Y);
            _mornPath.InsertRange(0, WayOut(p.GlobalPosition, _mornPath[0])); _mornBest = 1e9f; _mornStuck = 0f; return true;
        }
        if (d < (_mornOut != null && _mornPath.Count > 1 && (_mornPath[1] - _mornPath[0]).Length() < 12f && BreakIn.Standing.Values.Any(x => GodotObject.IsInstanceValid(x) && x.ToLocal(_mornPath[0]).Length() < x.D.Radius + 2f) ? 0.7f : 3f) || _mornStuck > 10f) { if (_mornStuck > 10f) Note($"morning after: gave up on a point {d:0} m off at {(p.GlobalPosition - kit.CityCentre).Round()}, in the way {InTheWay(p, _mornPath[0])}"); _mornPath.RemoveAt(0); _mornBest = 1e9f; _mornStuck = 0f; return true; }
        if (d < _mornBest - 0.5f) { _mornBest = d; _mornStuck = 0f; } else _mornStuck += dt;
        Steer(p, p.GlobalPosition + (_mornPath[0] - p.GlobalPosition).Slide(Vector3.Up).Rotated(Vector3.Up, _mornStuck > 2f ? 1.1f : 0f), 0.3f, dt, false);
        return true;
    }

    /// <summary>From inside a break-in's building, out by its first way (the door) before the streets.</summary>
    static List<Vector3> WayOut(Vector3 from, Vector3 to)
    {
        var b = BreakIn.Standing.Values.FirstOrDefault(x => GodotObject.IsInstanceValid(x) && x.ToLocal(from) is var l && Mathf.Abs(l.X) < x.D.Half.X && Mathf.Abs(l.Z) < x.D.Half.Y);
        if (b == null) return StreetPath(from, to);
        var path = Through(b, from).Append(b.W(b.D.Front)).ToList();
        path.AddRange(StreetPath(path[^1], to));
        return path;
    }

    /// <summary>From where it stands to the front step, along the lines the ways in are drawn on: a shelf in between is walked round.</summary>
    static List<Vector3> Through(BreakIn b, Vector3 from)
    {
        var at = new List<Vector3>(); var next = new List<HashSet<int>>();
        foreach (var way in b.D.Ways)
        {
            int last = -1;
            foreach (var s in way.Walk)
            {
                if (s.Act == "climb") { last = -1; continue; }
                at.Add(b.W(s.At)); next.Add(new());
                if (last >= 0 && s.Act != "open") { next[last].Add(at.Count - 1); next[at.Count - 1].Add(last); }
                last = s.Act == "open" ? -1 : at.Count - 1;
            }
        }
        for (int i = 0; i < at.Count; i++) for (int j = 0; j < i; j++) if (Mathf.Abs(at[i].Y - at[j].Y) < 0.5f && at[i].DistanceTo(at[j]) < 9f && StepWalker.ClearLine(b, at[i], at[j])) { next[i].Add(j); next[j].Add(i); }
        var cost = Enumerable.Range(0, at.Count).Select(i => Mathf.Abs(from.Y - at[i].Y) < 0.8f && StepWalker.ClearLine(b, from, at[i]) ? from.DistanceTo(at[i]) : 1e9f).ToArray();
        if (cost.All(c => c > 1e8f)) { int near = Enumerable.Range(0, at.Count).OrderBy(i => at[i].DistanceSquaredTo(from)).First(); cost[near] = 0f; }
        var came = Enumerable.Repeat(-1, at.Count).ToArray(); var left = Enumerable.Range(0, at.Count).ToHashSet();
        while (left.Count > 0)
        {
            int n = left.OrderBy(i => cost[i]).First(); left.Remove(n);
            foreach (int m in next[n]) if (cost[n] + at[n].DistanceTo(at[m]) is var c && c < cost[m]) { cost[m] = c; came[m] = n; }
        }
        var path = new List<Vector3>();
        for (int n = 0; n >= 0; n = came[n]) path.Insert(0, at[n]);   // the front's first step
        return path;
    }

    /// <summary>The way there, with the rebuilt blocks walked round, or out of by an open end: their house rows are walls.</summary>
    static List<Vector3> StreetPath(Vector3 from, Vector3 to)
    {
        var l = new List<Vector3>();
        if (WorldHome.Kit is { } hk && hk.CitadelRoadTop != Vector3.Zero && (from.Y > hk.CityCentre.Y + 25f) != (to.Y > hk.CityCentre.Y + 25f))
        {   // 12/30: the Citadel stands on its hill, and one road climbs it
            var road = new List<Vector3> { hk.CitadelRoadFoot - hk.CitadelRoadOnward * 6f, hk.CitadelRoadFoot, hk.CitadelRoadTop, hk.CitadelRoadTop + hk.CitadelRoadOnward * Remiris.Shared.Constants.WorldCitadelRoadHalf };
            if (to.Y > from.Y) { l = StreetPath(from, road[0]); l.AddRange(road.Skip(1)); l.Add(to); return l; }
            road.Reverse(); l.AddRange(road); l.AddRange(StreetPath(road[^1], to)); return l;
        }
        foreach (var corner in StreetWay(from, to))
            foreach (var q in RoundBuilding(from, corner)) { l.AddRange(RoundBlocks(from, q)); from = q; }
        return l;
    }

    static List<Vector3> RoundBlocks(Vector3 from, Vector3 to)
    {
        if (WorldHome.Kit is not { } kit) return new List<Vector3> { to };
        foreach (var b in kit.CityBlocks.Where(GodotObject.IsInstanceValid))
        {
            float hx = b.Data.Length * 0.5f + 1f, hz = b.Data.Width * 0.5f + 1f;
            Vector3 a = b.ToLocal(from), z = b.ToLocal(to);
            bool In(Vector3 q) => Mathf.Abs(q.X) < hx && Mathf.Abs(q.Z) < hz;
            bool ain = In(a), zin = In(z);
            if (ain && zin || !ain && !zin && !Enumerable.Range(1, 59).Any(i => In(a.Lerp(z, i / 60f)))) continue;
            Vector3 W(float x, float y) => b.ToGlobal(new Vector3(x, 0f, y)) with { Y = to.Y };
            float ex = hx + 4f, ez = hz + 4f;
            if (ain || zin)
            {   // the lane runs the block's length and is open at both ends
                var outer = ain ? z : a;
                float end = outer.X >= 0f ? ex : -ex;
                var way = new List<Vector3> { W(end, 0f) };
                // the far side of a house row: past its corner first
                if (Mathf.Abs(outer.X) < ex && Mathf.Abs(outer.Z) >= hz) way.Add(W(end, Mathf.Sign(outer.Z) * ez));
                if (ain) way.Insert(0, W(Mathf.Clamp(a.X, -hx, hx), 0f)); else { way.Reverse(); way.Add(W(Mathf.Clamp(z.X, -hx, hx), 0f)); }
                way.Add(to);
                return way;
            }
            var corners = new[] { new Vector3(-ex, 0f, -ez), new Vector3(ex, 0f, -ez), new Vector3(ex, 0f, ez), new Vector3(-ex, 0f, ez) };
            return Round(a, z, corners, (s, e) => Enumerable.Range(1, 59).Select(i => s.Lerp(e, i / 60f)).Any(In)) is { } round
                ? round.Take(round.Count - 1).Select(q => W(q.X, q.Z)).Append(to).ToList() : new List<Vector3> { to };
        }
        return new List<Vector3> { to };
    }

    /// <summary>The shortest way round four corners from a to z that crosses nothing; null = none.</summary>
    static List<Vector3> Round(Vector3 a, Vector3 z, Vector3[] corners, System.Func<Vector3, Vector3, bool> crosses)
    {
        List<Vector3> best = null; float bestLen = 1e9f;
        for (int start = 0; start < 4; start++)
            foreach (int turn in new[] { 1, 3 })
                for (int n = 1; n <= 3; n++)
                {
                    var way = Enumerable.Range(0, n).Select(i => corners[(start + turn * i) % 4]).Append(z).ToList();
                    if (crosses(a, way[0]) || Enumerable.Range(1, n).Any(i => crosses(way[i - 1], way[i]))) continue;
                    float len = Length(a, way);
                    if (len < bestLen) { bestLen = len; best = way; }
                }
        return best;
    }

    /// <summary>Along the high street that serves the trip best, or straight there when it is near.</summary>
    static List<Vector3> StreetWay(Vector3 from, Vector3 to)
    {
        // the plaza's terraces are walls: leave it and come into it by one of its roads
        if (WorldHome.Kit is { } kit)
        {
            float rf = (from - kit.CityCentre).Slide(Vector3.Up).Length(), rt = (to - kit.CityCentre).Slide(Vector3.Up).Length();
            const float In = 40f, Out = 88f;
            if ((rf < Out - 6f) != (rt < Out - 6f))
            {
                var far = rf < rt ? to : from;
                List<Vector3> trip = null; float tripLen = 1e9f;
                foreach (var (name, lane) in WorldHome.Lanes)
                {
                    if (name == "RoofRun") continue;
                    Vector3 inner = kit.CityCentre + lane * In, outer = kit.CityCentre + lane * Out;
                    var way = StreetWay(outer, far);
                    way.InsertRange(0, new[] { inner, outer });
                    float len = Length(rf < rt ? from : to, way);
                    if (len < tripLen) { tripLen = len; trip = way; }
                }
                if (rf < rt) return trip;
                trip.Reverse(); trip.RemoveAt(0); trip.Add(to);
                return trip;
            }
        }
        var direct = RoundBuilding(from, to);
        float straight = (to - from).Slide(Vector3.Up).Length();
        if (straight < 110f || WorldHome.Kit is not { } k) return direct;
        List<Vector3> best = null; float bestLen = 1e9f;
        foreach (var (id, path) in k.HeartStreetPaths)
        {
            if (id == "citadel_road" || path.Count < 2) continue;
            int a = Nearest(path, from), b = Nearest(path, to);
            var mid = a <= b ? path.Skip(a).Take(b - a + 1).ToList() : path.Skip(b).Take(a - b + 1).Reverse().ToList();
            var all = new List<Vector3> { from }; all.AddRange(mid); all.Add(to);
            float off = (all[^1] - all[^2]).Slide(Vector3.Up).Length();
            float len = off; for (int i = 1; i < all.Count; i++) len += (all[i] - all[i - 1]).Slide(Vector3.Up).Length();   // the last leg off the street counts double
            if (len < bestLen) { bestLen = len; best = all.Skip(1).ToList(); }
        }
        return best != null && bestLen < straight * 2.5f ? best : direct;
    }
    /// <summary>Straight there, or round the corners of a break-in's building that stands in the line.</summary>
    static List<Vector3> RoundBuilding(Vector3 from, Vector3 to)
    {
        foreach (var b in BreakIn.Standing.Values.Where(GodotObject.IsInstanceValid))
        {
            Vector3 a = b.ToLocal(from), z = b.ToLocal(to);
            float hx = b.D.Half.X + 3f, hz = b.D.Half.Y + 3f;
            bool Crosses(Vector3 s, Vector3 e) => Enumerable.Range(1, 39).Select(i => s.Lerp(e, i / 40f)).Any(q => Mathf.Abs(q.X) < hx && Mathf.Abs(q.Z) < hz);
            if (!Crosses(a, z)) continue;
            float cx = b.D.Half.X + 7f, cz = b.D.Half.Y + 7f;
            var corners = new[] { new Vector3(-cx, 0f, -cz), new Vector3(cx, 0f, -cz), new Vector3(cx, 0f, cz), new Vector3(-cx, 0f, cz) };
            var best = Round(a, z, corners, Crosses);
            if (best != null) return best.Select(b.W).ToList();
        }
        return new List<Vector3> { to };
    }

    static float Length(Vector3 from, List<Vector3> path) { float l = 0f; foreach (var q in path) { l += (q - from).Slide(Vector3.Up).Length(); from = q; } return l; }
    static int Nearest(List<Vector3> path, Vector3 at) => Enumerable.Range(0, path.Count).OrderBy(i => (path[i] - at).Slide(Vector3.Up).LengthSquared()).First();

    /// <summary>12/30: what the townsfolk said about the player on the way (Systems/Deeds).</summary>
    public readonly List<string> StreetLog = new();
    int _talksWas, _crowdMost, _crowdSteps, _crowdOut; float _crowdNear = 1e9f; ulong _crowdAt; readonly HashSet<string> _crowdHours = new();
    /// <summary>Who was out in the streets the bot walked: without this a silent street and an empty one look the same.</summary>
    void CountCrowd(RegionKit k, PlayerController p)
    {
        if (Engine.GetProcessFrames() - _crowdAt < 30) return;
        _crowdAt = Engine.GetProcessFrames(); _crowdSteps++;
        _crowdHours.Add(Remiris.World.CityClock.Part.ToString());
        var me = p.GlobalPosition;
        int bodies = 0;
        foreach (var n in k.Npcs)
        {
            if (n.Word != "home" && n.Pos.DistanceTo(me) < 60f) _crowdOut++;
            if (n.Body == null || !GodotObject.IsInstanceValid(n.Body)) continue;
            bodies++; _crowdNear = Mathf.Min(_crowdNear, (n.Pos - me).Slide(Vector3.Up).Length());
        }
        _crowdMost = Mathf.Max(_crowdMost, bodies);
    }
    string CrowdLine() => $"crowd: at most {_crowdMost} people with bodies, nearest came {_crowdNear:0.0} m, {(float)_crowdOut / Mathf.Max(1, _crowdSteps):0.0} out within 60 m on average, hours {string.Join(",", _crowdHours)}";

    void HearStreet(PlayerController p)
    {
        if (WorldHome.Kit is { } kk && GodotObject.IsInstanceValid(kk)) CountCrowd(kk, p);
        if (WorldHome.Kit is not { } k || !GodotObject.IsInstanceValid(k) || k.Talks + k.Overheard == _talksWas) return;
        _talksWas = k.Talks + k.Overheard;
        StreetLog.Add($"{k.LastTalkKind}: {k.LastTalk}");
        Note($"street says ({k.LastTalkKind}) \"{k.LastTalk}\"");
    }

    void SliceReport()
    {
        _walker?.Release();
        // a break-in the bot walked into has to be remembered the way it went
        foreach (var d in BreakIn.All)
        {
            string way = WorldState.Get($"breakin.{d.Id}.way");
            if (!StoryFlags.Has($"breakin.{d.Id}.done") || way is "" or "skip") continue;
            var e = Deeds.Log().LastOrDefault(x => x.Kind == "breakin_" + d.Id);
            if (e == null || e.District != d.District || StoryFlags.Has($"breakin.{d.Id}.loud") && e.State != Deeds.Know.Known) WalkStucks.Add($"deeds: {d.Id} is not remembered as it went ({e})");
        }
        Note($"deeds: {string.Join("; ", Deeds.Log().Select(e => $"day {e.Day} {e.Kind} in {e.District} x{e.Count} {e.State}"))}; streets: {string.Join("; ", Deeds.Lines())}; City standing {Meters.CityStanding()}; heard {StreetLog.Count}, {StreetLog.Count(x => x.StartsWith("deed.") || x.StartsWith("rumour.") || x.StartsWith("overheard."))} of them about deeds");
        Note(CrowdLine());
        if (DuelLog.Count > 0) Note("duels: " + string.Join("; ", DuelLog));
        foreach (var d in BreakIn.All)
            Note($"break-in {d.Id}: way={WorldState.Get($"breakin.{d.Id}.way")} unseen={StoryFlags.Has($"breakin.{d.Id}.ghost")} down={WorldState.GetInt($"breakin.{d.Id}.down")} done={StoryFlags.Has($"breakin.{d.Id}.done")}");
        Note($"walked {WalkMetres:0} m in {WalkSeconds:0} s, stuck {WalkStucks.Count}: {string.Join(" | ", WalkStucks)}");
        Note($"reading {CardWords} words on {Cards} cards, about {CardWords / ReadWordsPerMinute:0.0} min; forced: {string.Join("; ", Campaign.Instance?.QuestForced ?? new List<string>())}");
    }
}
