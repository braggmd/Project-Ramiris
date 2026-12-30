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
///   godot --headless --path . --fixed-fps 60 -- --new-game --slice-bot=REPORT.json [--slice-ways=window,hatch] [--slice-lane] [--slice-patient] [--slice-morning]</summary>
public sealed partial class FightBot
{
    public bool Walks;
    /// <summary>--slice-patient: waits for backs to turn in a break-in instead of walking straight through.</summary>
    public bool Patient;
    /// <summary>The way to take into each break-in (the first of the place's ways that is on this list; else its first).</summary>
    public readonly List<string> Ways = new();
    public readonly List<string> WalkStucks = new(), BreakInLog = new();
    public float WalkSeconds, WalkMetres;
    bool _rejoin;
    StepWalker _walker; BreakIn _walkIn, _gaveUp; int _walkDeaths = -1;
    Vector3 _walkTo; List<Vector3> _path; int _pathAt; float _walkBest = 1e9f, _walkStuck; Vector3 _walkLast;
    static BreakIn Now => Campaign.Instance is { } c && GodotObject.IsInstanceValid(c) ? c.CurrentBreakIn : null;

    /// <summary>Someone in a break-in who is not after the player: a quiet player walks past.</summary>
    static bool LeftAlone(EnemyAI e) => Active is { Walks: true } && Now is { } b && GodotObject.IsInstanceValid(b) && b.Foes.Contains(e) && !BreakIn.Hunts(e) && e.Health.Current >= e.Health.MaxHealth;

    BreakIn.Way WayFor(BreakIn b) => b.D.Ways.FirstOrDefault(w => Ways.Contains(w.Id)) ?? b.D.Ways[0];

    /// <summary>One frame of walking. False when there is nothing to walk to (then the story is moved on as before).</summary>
    bool SliceWalk(Campaign c, PlayerController p, float dt)
    {
        HearStreet(p);
        if (p.Health.IsDead || p.IsStone || p.Downed || p.CutsceneLock || p.ChildMode) { _walker?.Release(); return false; }
        // a place comes alive while the player is still well off: walk the streets to it first
        if (Now is { Live: true } b && (b.Inside || _walkIn == b && _walker != null && _walkDeaths == Deaths || b.ToLocal(p.GlobalPosition).DistanceTo(WayFor(b).Walk[0].At) < 3f || _gaveUp == b))
        {
            if (_gaveUp == b) return false;
            _path = null;
            if (_walkIn != b || _walkDeaths != Deaths || _walker == null)
            {
                _walker?.Release(); ReleaseAll();   // the street walk lets go of its own buttons first
                _walkIn = b; _walkDeaths = Deaths;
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
            if (_rejoin) { _rejoin = false; _walker.Rejoin(p); }
            if (_walker.Done) { if (b.D.GoalUse) _walker.HoldUse(true); return true; }
            if (_walker.Tick(p, dt)) return true;
            string at = $"{b.D.Id}: stuck at {_walker.Where(p)} (local {b.ToLocal(p.GlobalPosition).Snapped(0.1f)})";
            WalkStucks.Add(at); Note("STUCK " + at);
            _walker = null; _gaveUp = b;
            return false;   // the story moves on; the report keeps the fault
        }
        if (_walker != null) { _walker.Release(); _walker = null; p.ClearCrouch(); }
        if (LaneWalk(c, p, dt)) return true;
        if (MorningWalk(c, p, dt)) return true;
        if (c.Hall is { } hall && GodotObject.IsInstanceValid(hall) && c.MarkAt is { } spot) { _path = null; WalkSeconds += dt; Steer(p, spot, 0.3f, dt, false); return true; }   // the oath's hall: straight up it, and out again
        if ((Now is { Live: true } far ? far.W(WayFor(far).Walk[0].At) : c.MarkAt) is not { } mark || c.Fighting || !WorldHome.Open || WorldHome.Away) { _path = null; return false; }
        if (_path == null || _walkTo.DistanceTo(mark) > 1f) { _walkTo = mark; _path = WayOut(p.GlobalPosition, mark); _pathAt = 0; _walkBest = 1e9f; _walkStuck = 0f; Note($"walking {(mark - p.GlobalPosition).Length():0} m to '{c.Objective}' by {_path.Count} points"); }
        WalkSeconds += dt;
        WalkMetres += Mathf.Min(1f, (p.GlobalPosition - _walkLast).Slide(Vector3.Up).Length()); _walkLast = p.GlobalPosition;
        var to = _path[_pathAt];
        float d = (to - p.GlobalPosition).Slide(Vector3.Up).Length();
        if (d < (_pathAt + 1 >= _path.Count ? 0.6f : (_path[_pathAt + 1] - to).Length() < 12f ? 0.7f : 4f)) { if (_pathAt + 1 < _path.Count) { _pathAt++; _walkBest = 1e9f; _walkStuck = 0f; Note($"  point {_pathAt}/{_path.Count} at {(p.GlobalPosition - WorldHome.Kit.CityCentre).Snapped(1f)}, {RunSeconds:0} s into the run"); } return true; }
        if (d < _walkBest - 0.5f) { _walkBest = d; _walkStuck = 0f; }
        else if ((_walkStuck += dt) > 12f)
        {
            string at = $"street: {d:0} m short of {(to - WorldHome.Kit.CityCentre).Snapped(1f)} at {(p.GlobalPosition - WorldHome.Kit.CityCentre).Snapped(0.1f)} ('{c.Objective}')";
            WalkStucks.Add(at); Note("STUCK " + at);
            p.TeleportTo(to + Vector3.Up * 0.5f, p.Rotation.Y); Teleports++; _walkBest = 1e9f; _walkStuck = 0f;
            return true;
        }
        // a player who meets a wall slides along it
        float off = _walkStuck > 1.5f ? (((int)((_walkStuck - 1.5f) / 2f)) % 2 == 0 ? 1.2f : -1.2f) : 0f;
        var dir = (to - p.GlobalPosition).Slide(Vector3.Up).Rotated(Vector3.Up, off);
        Steer(p, p.GlobalPosition + dir, 0.3f, dt, false);
        Hold(InputActions.Sprint, d > 12f);
        return true;
    }

    // ---- the rebuilt block on the way home (--slice-lane): cut a root, bring the watchman home, give him the plot
    public bool Lane;
    int _laneAt; float _laneT, _laneAll; bool _laneOver; List<Vector3> _lanePath;
    bool LaneWalk(Campaign c, PlayerController p, float dt)
    {
        if (!Lane || _laneOver || c.Fighting || c.Talking || Now != null || !StoryFlags.Has("breakin.soup_hall.done") || WorldHome.Away || WorldHome.Kit is not { } kit || kit.CityBlocks.FirstOrDefault() is not { } b) return false;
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
            float swerve = _laneT % 8f > 6.5f ? 1.1f : 0f;
            Steer(p, p.GlobalPosition + way.Rotated(Vector3.Up, swerve), 0.3f, dt, false); Hold(InputActions.Sprint, true);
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
    bool _mornOver; List<Vector3> _mornPath; float _mornT, _mornStuck, _mornBest;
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
        if (d < 3f || _mornStuck > 10f) { if (_mornStuck > 10f) Note($"morning after: gave up on a point {d:0} m off at {(p.GlobalPosition - kit.CityCentre).Round()}"); _mornPath.RemoveAt(0); _mornBest = 1e9f; _mornStuck = 0f; return true; }
        if (d < _mornBest - 0.5f) { _mornBest = d; _mornStuck = 0f; } else _mornStuck += dt;
        Steer(p, p.GlobalPosition + (_mornPath[0] - p.GlobalPosition).Slide(Vector3.Up).Rotated(Vector3.Up, _mornStuck > 2f ? 1.1f : 0f), 0.3f, dt, false);
        return true;
    }

    /// <summary>From inside a break-in's building, out by its first way (the door) before the streets.</summary>
    static List<Vector3> WayOut(Vector3 from, Vector3 to)
    {
        var b = BreakIn.Standing.Values.FirstOrDefault(x => GodotObject.IsInstanceValid(x) && x.ToLocal(from) is var l && Mathf.Abs(l.X) < x.D.Half.X && Mathf.Abs(l.Z) < x.D.Half.Y);
        if (b == null) return StreetPath(from, to);
        var steps = b.D.Ways[0].Walk.Select(s => b.W(s.At)).ToList();
        int at = Enumerable.Range(0, steps.Count).OrderBy(i => steps[i].DistanceSquaredTo(from)).First();
        var path = steps.Take(at + 1).Reverse().Append(b.W(b.D.Front)).ToList();
        path.AddRange(StreetPath(path[^1], to));
        return path;
    }

    /// <summary>Along the high street that serves the trip best, or straight there when it is near.</summary>
    static List<Vector3> StreetPath(Vector3 from, Vector3 to)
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
                    var way = StreetPath(outer, far);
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
            List<Vector3> best = null; float bestLen = 1e9f;
            for (int start = 0; start < 4; start++)
                foreach (int turn in new[] { 1, 3 })
                    for (int n = 1; n <= 3; n++)
                    {
                        var way = Enumerable.Range(0, n).Select(i => corners[(start + turn * i) % 4]).Append(z).ToList();
                        if (Crosses(a, way[0]) || Enumerable.Range(1, n).Any(i => Crosses(way[i - 1], way[i]))) continue;
                        float len = Length(a, way);
                        if (len < bestLen) { bestLen = len; best = way; }
                    }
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
        foreach (var d in BreakIn.All)
            Note($"break-in {d.Id}: way={WorldState.Get($"breakin.{d.Id}.way")} unseen={StoryFlags.Has($"breakin.{d.Id}.ghost")} down={WorldState.GetInt($"breakin.{d.Id}.down")} done={StoryFlags.Has($"breakin.{d.Id}.done")}");
        Note($"walked {WalkMetres:0} m in {WalkSeconds:0} s, stuck {WalkStucks.Count}: {string.Join(" | ", WalkStucks)}");
        Note($"reading {CardWords} words on {Cards} cards, about {CardWords / ReadWordsPerMinute:0.0} min; forced: {string.Join("; ", Campaign.Instance?.QuestForced ?? new List<string>())}");
    }
}
