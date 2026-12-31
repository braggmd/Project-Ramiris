using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Story;
using Remiris.Systems;
using Remiris.World;

namespace Remiris.Debugging;

/// <summary>12/30: crosses the city after the curfew bell, to tell how fair the watch is (Levels/NightWatch). It walks a stretch of
/// every patrolled street with the player's own buttons while the patrol comes the other way, once for each way of playing:
///   careless  down the middle, upright, deaf to the guards                    should be stopped
///   bolter    the same, but runs back the way it came when they call          may get away, and they learn it
///   behind    comes running up on their backs                               should be heard
///   creep     crouches along the side of the open street, no trick          should be called
///   hider     steps out of sight when it sees the lantern, goes on behind it  should get through
///   lamp      puts the lantern out from cast range and creeps by at the side  should get through
///   noise     throws a stone to one side, waits for them to turn, creeps by   should get through
/// For each: stopped or not, how far off they called, how long it had from the call until the guard was there, and the time it
/// cost. A lantern is put out by the stimulus a cast would bring, a stone is the player's own throw.
///   godot --headless --path . --fixed-fps 60 -- --chapter=quest:q_main_ch1_papers --night-bot=REPORT.txt
///     [--night-bot-ways=hider,lamp] [--night-bot-streets=warrenrow] [--night-bot-knows=lamp,slip] (what the watch has learnt)
///     [--night-bot-twice] (two stretches on the long streets)</summary>
public sealed class NightBot
{
    public static NightBot Active;
    string _report = ""; string[] _ways = { "careless", "bolter", "behind", "creep", "hider", "lamp", "lamps", "noise" }, _streets, _knows = System.Array.Empty<string>();
    const float Stretch = 90f, Ahead = 50f, Most = 80f, Spots = 45f;   // PROTOTYPE bot numbers (test tooling)
    readonly List<string> _lines = new();
    readonly FightBot _pilot = new();
    readonly Stack<IEnumerator<object>> _run = new();
    readonly Dictionary<string, List<bool>> _through = new();
    SceneTree _tree; PlayerController _p; RegionKit _kit; NightWatch _w; NightWatch.Patrol _pat; List<Vector3> _path;
    float _t, _dt, _duckT, _sinceCall, _callGap, _turn, _nearest, _sideAt; int _calls, _stuck, _night = 3; bool _done, _low, _wasStopping, _trace, _far; Vector3 _last;

    public static void Boot()
    {
        foreach (var a in OS.GetCmdlineUserArgs())
            if (a == "--night-bot" || a.StartsWith("--night-bot=")) Active ??= new NightBot { _report = a.Contains('=') ? a[(a.IndexOf('=') + 1)..] : "" };
        if (Active == null) return;
        foreach (var a in OS.GetCmdlineUserArgs())
        {
            string v = a[(a.IndexOf('=') + 1)..];
            if (a.StartsWith("--night-bot-ways=")) Active._ways = v.Split(',');
            if (a.StartsWith("--night-bot-streets=")) Active._streets = v.Split(',');
            if (a.StartsWith("--night-bot-knows=")) Active._knows = v.Split(',');
            if (a == "--night-bot-twice") Active._far = true;
            if (a == "--night-bot-trace") Active._trace = true;
        }
    }

    void Note(string s) { _lines.Add(s); GD.Print($"[night-bot] ({Time.GetTicksMsec() / 1000} s) {s}"); if (_report.Length > 0) System.IO.File.WriteAllLines(_report, _lines); }

    public void Tick(SceneTree tree, float dt)
    {
        if (_done) return;
        _t += dt; _dt = dt; _tree = tree;
        if (tree.GetFirstNodeInGroup("player") is not PlayerController p || WorldHome.Kit is not { } kit || NightWatch.Instance is not { } w || w.Patrols.Count == 0) { if (_t > 90f) Finish("no watch after 90 s"); return; }
        if (_run.Count == 0)
        {
            if (_t < 4f) return;
            _p = p; _kit = kit; _w = w; w.Always = true; w.Streets.Busy = () => false;
            _run.Push(All());
        }
        p.CutsceneLock = false; if (kit.Talk.Running) kit.Talk.Pick(0);
        foreach (var q in w.Streets.Posts.Where(q => !q.Watch)) foreach (var e in q.Live) if (NightWatch.Up(e)) e.QueueFree();   // the street packs are StreetBot's business
        Watch();
        if (!_run.Peek().MoveNext()) { _run.Pop(); if (_run.Count == 0) Finish("done"); }
        else if (_run.Peek().Current is IEnumerator<object> inner) _run.Push(inner);
    }
    readonly bool _lanes = OS.GetCmdlineUserArgs().Contains("--night-bot-lanes");   // the rounds through the side streets
    void Finish(string why) { _done = true; _pilot.ReleaseAll(); Duck(false); Input.ActionRelease(InputActions.Sprint); Note(why); _tree.Quit(); }

    // ---------------------------------------------------------------- what the watch does, from outside
    EnemyAI Lead => _pat.Up.FirstOrDefault()?.E;
    float Gap => _pat.Up.Any() ? _pat.Up.Min(g => Flat(g.E.GlobalPosition - _p.GlobalPosition).Length()) : 999f;
    static Vector3 Flat(Vector3 v) => new(v.X, 0f, v.Z);
    void Watch()
    {
        if (_pat == null) return;
        _nearest = Mathf.Min(_nearest, Gap);
        bool stopping = _pat.Now == NightWatch.Doing.Stopping;
        if (stopping && !_wasStopping) { _calls++; _sinceCall = 0f; _callGap = Gap; }
        if (stopping) _sinceCall += _dt;
        _wasStopping = stopping;
        if (_trace && (int)(_t * 2f) != (int)((_t - _dt) * 2f)) GD.Print($"[night-bot]   {_t:0.0} me={At(_p.GlobalPosition):0} gap={Gap:0.0} {_pat.Now} sees={_pat.Sees} notice={_pat.Notice:0.00} dark={_pat.Dark} low={_p.Movement.IsCrouching} prone={_p.Movement.IsProne} up={_pat.Up.Count()} blocked={Lead?.Sense.Blocked} state={Lead?.State} y={(Lead == null ? 0f : _p.GlobalPosition.Y - Lead.GlobalPosition.Y):0.0} blind={Lead?.Blind} errand={Lead?.Errand != null} target={Lead?.Target?.Body?.Name} on={_w.On} hr={CityClock.Hour:0.0} can={Can()}");
    }
    string Can() { if (Lead is not { } e) return "-"; bool c = e.Sense.CanSee(e.Def, e, e.Eye, e.Forward, e.Target, out float d); return $"{c} {d:0} {e.Sense.Blocked} x{e.Sense.LastRangeMult:0.00}"; }
    float At(Vector3 v) { float best = 1e9f, at = 0f; for (float t = 0f; t < _pat.Len; t += 1f) if (Flat(RegionKit.PathPoint(_path, t) - v).LengthSquared() is var r && r < best) { best = r; at = t; } return at; }

    // ---------------------------------------------------------------- the crossings
    IEnumerator<object> All()
    {
        Note($"ways {string.Join(" ", _ways)}, the watch knows {(_knows.Length == 0 ? "nothing yet" : string.Join(" ", _knows))}");
        foreach (var way in _ways)
        {
            _through[way] = new();
            foreach (var pat in _w.Patrols.Where(x => x.Lane == _lanes && (_streets == null || _streets.Contains(x.District))).ToList())
            {
                int n = _far ? pat.Len > 2f * Stretch + 40f ? 2 : 1 : 1;
                for (int i = 0; i < n; i++) yield return Cross(way, pat, n == 1 ? Mathf.Max(8f, (pat.Len - Stretch) * 0.6f) : 20f + i * (pat.Len - Stretch - 40f));
            }
            Note($"== {way}: never called {_through[way].Count(x => x)} of {_through[way].Count}");
        }
    }

    IEnumerator<object> Cross(string way, NightWatch.Patrol pat, float from)
    {
        _pat = null; _pilot.ReleaseAll(); Duck(false); Input.ActionRelease(InputActions.Sprint);
        // a night of its own: nothing learnt but what was asked for, no warrant, no stops
        _night += 5; StoryFlags.ClearPrefix("ws.night."); LawDriver.Clean(); WorldState.Set(Purse.FinesKey, 0);
        ulong m0 = Time.GetTicksMsec();
        CityClock.StartOverride = null; while (CityClock.Day < _night) CityClock.SkipTo(12f); CityClock.SkipTo(23f);
        foreach (var h in _knows) WorldState.Set($"night.knows.{pat.District}.{h}", CityClock.Day + 1);
        foreach (var x in _w.Patrols) _w.DebugFree(x);
        bool ring = pat.District == "lumen_ring", behind = way == "behind";   // the Ring's patrol goes round one way: walk against it
        _path = ring && !behind ? Enumerable.Reverse(pat.Path).ToList() : pat.Path; float len = pat.Len, to = Mathf.Min(from + Stretch, len - 6f);
        _p.Health.Heal(9999f);
        _p.TeleportTo(RegionKit.PathPoint(_path, from) + Vector3.Up * 0.3f, 0f);
        float where = Mathf.Min(from + (behind ? 30f : Ahead), len - 6f); pat.At = ring && !behind ? len - where : where; pat.Back = !behind;   // coming this way, or going it
        _w.DebugStepOut(pat);
        ulong m1 = Time.GetTicksMsec();
        for (int i = 0; i < 20; i++) yield return null;
        GD.Print($"[night-bot]   set up in {m1 - m0} ms, first frames {Time.GetTicksMsec() - m1} ms");
        _pat = pat; _calls = 0; _callGap = 0f; _wasStopping = false; _nearest = 999f; _stuck = 0; _last = _p.GlobalPosition;
        int stops = _w.Stops, lost = _w.Lost; float t0 = _t; bool used = false; Vector3? hide = null; int douse = 0; float cast = 0f, hold = 0f, side = 0f;
        _sideAt = from + 8f;
        float at = from, best = from, idle = 0f; string how = "";
        while ((at < to || pat.Now == NightWatch.Doing.Stopping && at < len - 8f) && _t - t0 < Most && _w.Stops == stops)
        {
            at = At(_p.GlobalPosition);
            if (at > best + 0.5f) { best = at; idle = 0f; } else idle += _dt;
            var lead = Lead; float gap = Gap, lat = lead == null ? 0f : At(lead.GlobalPosition);
            bool ahead = lead != null && lat > at - 3f, called = pat.Now == NightWatch.Doing.Stopping;
            bool sprint = false, low = false;
            var go = RegionKit.PathPoint(_path, at + 6f, side);
            switch (way)
            {
                case "bolter":
                    if (called) { hold = 5f; } else hold -= _dt;
                    if (hold > 0f && lead != null) { sprint = true; go = _p.GlobalPosition + Flat(_p.GlobalPosition - lead.GlobalPosition).Normalized() * 6f; }
                    break;
                case "hider":
                    if (ahead && gap < 48f && hide == null) { hide = Cover(at, lat); if (hide == null) how = "no cover found"; else how = $"cover {Flat(hide.Value - _p.GlobalPosition).Length():0} m off"; }
                    if (hide is { } h)
                    {
                        if (lead != null && (lat < at - 9f || gap > 60f)) { hide = null; break; }
                        go = h; if (!StepWalker.ClearLine(_p, _p.GlobalPosition, h)) go = RegionKit.PathPoint(_path, _turn);
                        if (Flat(h - _p.GlobalPosition).Length() < 0.7f) { low = true; go = _p.GlobalPosition; idle = 0f; }
                        else if (gap < 30f) low = true;
                    }
                    break;
                case "creep":
                    if (ahead && gap < 40f || gap < 20f) { side = Side(at); low = true; }
                    break;
                case "lamp":
                    if (ahead && gap < 40f || gap < 20f) { side = Side(at); low = true; }
                    if (ahead && gap < 24f && !used && pat.Guards.FirstOrDefault(g => g.Lit) is { } lamp) { used = true; ElementWorld.ApplyStimulusAt(lamp.Lamp.GlobalPosition, Stimulus.Wet, 0.3f, 1f, _p); how = $"lantern out at {gap:0} m"; }
                    break;
                case "lamps":   // against a watch that has learnt it: both lanterns, close together in time, as near as the light allows
                    if (ahead && gap < 40f || gap < 20f) { side = Side(at); low = true; }
                    if (ahead && gap < (douse == 0 ? 18f : 99f) && !used && (cast -= _dt) <= 0f && pat.Guards.FirstOrDefault(g => g.Lit) is { } one)
                    {
                        ElementWorld.ApplyStimulusAt(one.Lamp.GlobalPosition, Stimulus.Wet, 0.3f, 1f, _p); cast = 1.5f; douse++; used = pat.Dark;
                        how = $"{douse} put out, the last at {gap:0} m";
                    }
                    break;
                case "noise":
                    if (ahead && gap < 40f || gap < 20f) { side = Side(at); low = true; }
                    if (ahead && gap < 19f && !used)
                    {   // a stone past them on the far side of the street
                        used = true; float s = side == 0f ? 7f : side;
                        var land = RegionKit.PathPoint(_path, Mathf.Min(at + 11f, len - 2f), -s);
                        var aim = Flat(land - _p.GlobalPosition); _p.RotateY(Mathf.Wrap(Mathf.Atan2(-aim.X, -aim.Z) - _p.GlobalRotation.Y, -Mathf.Pi, Mathf.Pi));
                        var stone = RockPickup.Make(_p.GlobalPosition); _kit.AddChild(stone);   // as if from the heap by the last bell
                        bool threw = _p.TryTakeRock(stone) && _p.ThrowRock(); how = threw ? "" : "NO THROW, "; how += $"stone at {gap:0} m, {pat.Now}";
                    }
                    break;
            }
            Duck(low);
            if (hide == null) go = Clear(go, at, side);
            var dir = Flat(go - _p.GlobalPosition);
            float off = idle > 0.8f && dir.Length() > 0.5f ? ((int)((idle - 0.8f) / 2f) % 2 == 0 ? 1.3f : -1.3f) : 0f;
            if (idle > 14f) { _stuck++; idle = 0f; _p.TeleportTo(RegionKit.PathPoint(_path, at + 5f, side) + Vector3.Up * 0.3f, 0f); }
            if (sprint) Input.ActionPress(InputActions.Sprint); else Input.ActionRelease(InputActions.Sprint);
            if (dir.Length() > 0.5f) _pilot.WalkTo(_p, _p.GlobalPosition + dir.Rotated(Vector3.Up, off), _dt); else _pilot.ReleaseAll();
            yield return null;
        }
        bool stopped = _w.Stops > stops;
        _through[way].Add(!stopped && at >= to - 1f && _calls == 0);
        var learnt = NightRules.Habits.Where(h => WorldState.Get($"night.seen.{pat.District}.{h}") != "").ToList();
        Note($"{way,-8} {pat.District,-13} from {from:0}: {(stopped ? $"stopped, {_sinceCall:0.0} s after the call" : at >= to - 1f ? _calls > 0 ? "got away" : "through unseen" : $"not through, at {at:0} of {to:0}")} in {_t - t0:0} s; calls {_calls}{(_calls > 0 ? $" (last from {_callGap:0} m)" : "")}, lost {_w.Lost - lost}, nearest {_nearest:0} m{(learnt.Count > 0 ? ", they learnt " + string.Join(" ", learnt) : "")}{(how.Length > 0 ? ", " + how : "")}{(_stuck > 0 ? $", STUCK {_stuck}" : "")}");
        _pat = null;
    }

    // ---------------------------------------------------------------- finding a way
    void Duck(bool low)
    {   // a tap that latches
        if (_p == null) return;
        _duckT -= _dt;
        if (Input.IsActionPressed(InputActions.Duck)) { if (_duckT < 0.3f) Input.ActionRelease(InputActions.Duck); }
        else if (_p.CrouchLatched != low && _duckT <= 0f) { Input.ActionPress(InputActions.Duck); _duckT = 0.4f; }
        _low = low;
    }
    /// <summary>The side of the street with room to walk, away from the patrol's line.</summary>
    float Side(float at) => new[] { 8.5f, -8.5f }.OrderBy(s => Enumerable.Range(0, 9).Count(i => Campaign.StreetBlocked(RegionKit.PathPoint(_path, _sideAt + i * 5f, s) + Vector3.Up * 0.1f, 0.5f))).First();
    Vector3 Clear(Vector3 go, float at, float side)
    {
        if (!Campaign.StreetBlocked(go + Vector3.Up * 0.1f, 0.5f)) return go;
        foreach (float o in new[] { 1.5f, -1.5f, 3f, -3f, 5f, -5f }) if (RegionKit.PathPoint(_path, at + 6f, side + o) is var q && !Campaign.StreetBlocked(q + Vector3.Up * 0.1f, 0.5f)) return q;
        return go;
    }
    /// <summary>The nearest spot that no guard walking this street from there to a little past here can see.</summary>
    Vector3? Cover(float at, float lat)
    {
        Vector3? best = null; float least = Spots;
        for (float t = Mathf.Max(3f, at - 24f); t < at + 14f; t += 2f)
            for (float o = 5f; o <= 24f; o += 1.5f)
                foreach (float s in new[] { o, -o })
                {
                    var q = RegionKit.PathPoint(_path, t, s); float d = Flat(q - _p.GlobalPosition).Length();
                    if (d >= least || Campaign.StreetBlocked(q + Vector3.Up * 0.1f, 0.6f) ) continue;
                    if (!StepWalker.ClearLine(_p, _p.GlobalPosition, q)) { var turn = RegionKit.PathPoint(_path, t); if (!StepWalker.ClearLine(_p, _p.GlobalPosition, turn) || !StepWalker.ClearLine(_p, turn, q)) continue; }
                    bool seen = false;
                    for (float g = t - 4f; g <= Mathf.Max(lat, at + 10f) && !seen; g += 5f) seen = Flat(RegionKit.PathPoint(_path, g) - q).Length() < 21f && !Hit(RegionKit.PathPoint(_path, g) + Vector3.Up * 1.6f, q + Vector3.Up * 0.9f);   // a player keeping low is out of their sight past that
                    if (!seen) { best = q; least = d; _turn = t; }
                }
        return best;
    }
    bool Hit(Vector3 a, Vector3 b)
    {
        using var ray = PhysicsRayQueryParameters3D.Create(a, b, 1, new Godot.Collections.Array<Rid> { _p.GetRid() });
        return _p.GetWorld3D().DirectSpaceState.IntersectRay(ray).Count > 0;
    }
}
