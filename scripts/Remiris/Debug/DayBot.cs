using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Levels;
using Remiris.Player;
using Remiris.Story;
using Remiris.Systems;
using Remiris.World;

namespace Remiris.Debugging;

/// <summary>1/1: one day among the people of a district, as somebody spends it who only walks about. Up the high street, over the small squares, through the lanes and the rebuilt
/// block, round and round from dawn to midnight, a minute of the clock a second. It writes down every line anybody says and how often, everyone who stands still in
/// the open and for how long, knots of people on one spot, and which of the things that can happen did.
///   godot --headless --path . --fixed-fps 60 -- --chapter=2 --block-demo=9 --clock=5 --weather=clear --day-bot=REPORT [--day-bot-in=dustveil] [--day-bot-to=24] [--day-bot-square]
/// It turns aside for a story it hears across a square, and goes on once it is told. `--day-bot-square` starts the round at the district's first square.</summary>
public static class DayBot
{
    const float Walk = 3.2f, Near = 30f, Still = 0.25f, Every = 1f;   // PROTOTYPE (test tooling)
    static float _t, _sample, _at, _idle, _to = 24f; static int _minute; static bool _done, _on; static string _in = "warrenrow", _file, _line = "", _post = "";
    static readonly List<Vector3> _way = new(); static readonly List<(float h, string who, string line)> _said = new(); static readonly List<string> _notes = new();
    sealed class Seen { public Vector3 At; public float Stood, Longest, Near; public string Word = "", Where = ""; public int Moves; }
    static readonly Dictionary<string, Seen> _seen = new(); static readonly Dictionary<string, int> _knots = new(); static readonly Dictionary<int, (int n, int bodies, int still, int alone)> _hours = new();
    static int _moments, _overheard, _offered, _squareAt; static SideStreets.Tale _ear; static float _earT;

    static string Arg(string k) => OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith(k))?[k.Length..];

    public static void Tick(SceneTree tree, float dt)
    {
        if (_done || (_file ??= Arg("--day-bot=")) == null || !WorldHome.Open || WorldHome.Kit is not { Lanes: { } ss } kit || tree.GetFirstNodeInGroup("player") is not PlayerController p) return;
        if ((_t += dt) < 6f) return;
        if (!_on)
        {
            _on = true; _in = Arg("--day-bot-in=") ?? _in; if (Arg("--day-bot-to=") is { } to) _to = float.Parse(to, System.Globalization.CultureInfo.InvariantCulture);
            for (int n = 1; n <= 3; n++) if (WorldState.GetInt($"works.district.{_in}.day{n}", -1) >= 0) WorldState.Set($"works.district.{_in}.day{n}", CityClock.Day - 9);   // the demo builds it all today, and nobody goes out on the day they move in
            Route(kit, ss); p.Health.GodMode = false; _moments = ss.MomentsHeld; _overheard = kit.Overheard; _offered = StreetDirector.Instance?.Offered ?? 0;
            if (OS.GetCmdlineUserArgs().Contains("--day-bot-square")) for (int i = 1; i <= _squareAt; i++) _at += _way[i - 1].DistanceTo(_way[i]);
            GD.Print($"[day] {_in}: a round of {Length():0} m, from {CityClock.Hour:0.0} to {_to:0.0}, stage {CityWorks.DistrictStage(_in)}");
        }
        if (CityClock.Minutes == _minute) { if ((_idle += dt) > 2f) CityClock.Tick(dt); } else { if (_idle < 2f) _idle = 0f; _minute = CityClock.Minutes; }   // a clock given on the command line stands still
        p.CutsceneLock = false; if (kit.Talk.Running) kit.Talk.Pick(0);
        if (_ear != null)
        {
            var q = SideStreets.SquareOf(_ear.Fam); var spot = SideStreets.WayToSquare(_ear.Fam, 0)[^1].Lerp(SideStreets.WayToSquare(_ear.Lane, 0)[^1], 0.5f); var to = ss.ToGlobal(spot + (new Vector3(q.X, spot.Y, q.Z) - spot).Normalized() * 2.6f) with { Y = p.GlobalPosition.Y };
            p.GlobalPosition = p.GlobalPosition.MoveToward(to, Walk * dt); p.Velocity = Vector3.Zero; if (!_ear.Due || (_earT += dt) > 120f) { _notes.Add($"  {CityClock.Hour:0.0}: heard across the square, listened {_earT:0} s, {_ear.Heard} of {_ear.Parts.Length} parts told"); _ear = null; }
        }
        else _at += Walk * dt;
        var (here, ahead) = _ear != null ? (p.GlobalPosition, p.GlobalPosition) : Point(_at); p.GlobalPosition = here; p.Velocity = Vector3.Zero; if ((ahead - here).LengthSquared() > 0.01f) p.LookAt(here + (ahead - here), Vector3.Up);
        p.Health.SetCurrent(p.Health.MaxHealth);
        if (kit.LastLine != _line) { _line = kit.LastLine; Said("street", _line); }
        if (p.LastMessageAge < 0.5f && p.LastMessage != _post) { _post = p.LastMessage; Said("card", _post); if (_post.Contains("heads together") && SideStreets.Tales.FirstOrDefault(t => t.District == _in && t.Due) is { } tale) { _ear = tale; _earT = 0f; } }
        if (p.LastMessageAge > 6f) _post = "";
        if ((_sample -= dt) <= 0f) { _sample = Every; Look(kit, ss, p); }
        float h = CityClock.Hour; if (h >= _to || h < 4f || _t > 1500f) { _done = true; Write(kit, ss); tree.Quit(); }
    }

    static void Said(string how, string line) { if (line.Length > 0) { _said.Add((CityClock.Hour, how, line)); GD.Print($"[day] {CityClock.Hour:00.0} {how}: {line}"); } }

    static void Route(RegionKit kit, SideStreets ss)
    {
        float y = kit.CityCentre.Y + Remiris.Shared.Constants.WorldFootRise; void Add(Vector3 v) => _way.Add(v with { Y = y });
        if (kit.WatchPath(_in) is { } street) foreach (var v in street) Add(v);
        foreach (var b in kit.CityBlocks.Where(b => b.Data.District == _in)) { Add(b.ToGlobal(new Vector3(-b.Data.Length * 0.5f, 0f, 0f))); Add(b.ToGlobal(new Vector3(b.Data.Length * 0.5f, 0f, 0f))); }
        foreach (var q in SideStreets.Squares.Where(q => q.District == _in)) { if (_squareAt == 0 || SideStreets.Tales.Any(t => t.District == _in && SideStreets.SquareOf(t.Fam) is { } own && own.X == q.X && own.Z == q.Z)) _squareAt = System.Math.Max(0, _way.Count - 1); Add(ss.ToGlobal(new Vector3(q.X + 2f, 0f, q.Z + 2f))); }
        foreach (var l in SideStreets.Lanes.Where(l => kit.CityDistrictOf(ss.ToGlobal(new Vector3(l.Points[0].X, 0f, l.Points[0].Y))) == _in)) foreach (var v in l.Points) Add(ss.ToGlobal(new Vector3(v.X, 0f, v.Y)));
        _way.Add(_way[0]);
    }
    static float Length() { float l = 0f; for (int i = 1; i < _way.Count; i++) l += _way[i - 1].DistanceTo(_way[i]); return l; }
    static (Vector3, Vector3) Point(float at)
    {
        at %= Length();
        for (int i = 1; i < _way.Count; i++) { float l = _way[i - 1].DistanceTo(_way[i]); if (at <= l && l > 0.01f) return (_way[i - 1].Lerp(_way[i], at / l), _way[i]); at -= l; }
        return (_way[0], _way[1]);
    }

    /// <summary>Everybody with a body near the walker: who it is, where, and what they are meant to be at.</summary>
    static IEnumerable<(string id, Vector3 at, string word)> Folk(RegionKit kit, SideStreets ss)
    {
        foreach (var n in kit.Npcs) if (n.Body != null) yield return ($"{n.Id}", n.Pos, n.Keeps != null ? "keeps" : n.Word);
        foreach (var r in ss.Residents.Concat(ss.Kin)) if (r.Body is { Visible: true } && r.Home?.Open != false && r.Out != null) yield return ("lane " + r.Def.Id, ss.ToGlobal(r.Pos), "out " + r.Out.Kind);
        foreach (var w in ss.People) if (w.Body is { Visible: true }) yield return ("yard " + w.Who + " " + w.Yard + w.Slot, ss.ToGlobal(w.Pos), w.Seller ? "sells" : "yard " + w.State);
        foreach (var b in kit.CityBlocks) foreach (var q in b.People) if (q.Body is { Visible: true }) yield return ("block " + q.Def.Id, b.ToGlobal(q.Pos), "block " + q.Where);
    }

    static void Look(RegionKit kit, SideStreets ss, PlayerController p)
    {
        var all = Folk(kit, ss).Select(f => (f.id, at: f.at with { Y = 0f }, f.word)).Where(f => f.at.DistanceTo(p.GlobalPosition with { Y = 0f }) < Near).ToList(); int still = 0, alone = 0;
        foreach (var (id, at, word) in all)
        {
            if (!_seen.TryGetValue(id, out var s)) _seen[id] = s = new Seen { At = at };
            s.Near += Every; if (s.At.DistanceTo(at) > Still) { s.At = at; s.Stood = 0f; s.Moves++; } else s.Stood += Every;
            if (s.Stood > s.Longest) { s.Longest = s.Stood; s.Word = word; var q = ss.ToLocal(at); s.Where = $"{q.X:0},{q.Z:0}"; }
            if (s.Stood >= 8f) still++; if (!all.Any(o => o.id != id && o.at.DistanceTo(at) < 4f)) alone++;
            int close = all.Count(o => o.at.DistanceTo(at) < 1.6f); if (close >= 4) _knots[$"{word} {close} together"] = _knots.GetValueOrDefault($"{word} {close} together") + 1;
        }
        if (SideStreets.Tales.FirstOrDefault(t => t.District == _in) is { } tale && (int)(CityClock.Hour * 4f) is var now && now != _toldAt)
        {
            _toldAt = now; string Of(string id) => (ss.ResidentOf(id) ?? ss.Kin.FirstOrDefault(x => x.Def.Id == id)) is { } r ? $"{r.First}: day={SideStreets.TripOf(id)?.Kind ?? "-"} out={r.Out?.Kind ?? "-"} {r.Along:0}/{r.Out?.Length ?? 0f:0} body={r.Body != null}" : id + " not here";
            var q = SideStreets.SquareOf(tale.Fam); _notes.Add($"  {CityClock.Hour:0.0}: {Flat(ss.ToLocal(p.GlobalPosition), q.X, q.Z):0} m from the story, due={tale.Due}, {Of(tale.Lane)}, {Of(tale.Fam)}, combat={p.InCombat} scene={p.CutsceneLock} held={kit.BlocksHeld} card {p.LastMessageAge:0} s old");
        }
        int h = (int)CityClock.Hour; var was = _hours.GetValueOrDefault(h); _hours[h] = (was.n + 1, was.bodies + all.Count, was.still + still, was.alone + alone);
    }

    static int _toldAt; static float Flat(Vector3 v, float x, float z) => new Vector2(v.X - x, v.Z - z).Length();
    static void Write(RegionKit kit, SideStreets ss)
    {
        var l = new List<string> { $"{_in}, {_said.Count} lines said, {_said.Select(s => s.line).Distinct().Count()} different" };
        l.Add("SAID MOST"); foreach (var g in _said.GroupBy(s => s.line).OrderByDescending(g => g.Count()).Take(25)) l.Add($"  {g.Count()} x [{g.First().who}] {g.Key}  (at {string.Join(" ", g.Take(12).Select(x => $"{x.h:0.0}"))})");
        l.Add("HOURS (people near, standing 8 s and more, with nobody by them)"); foreach (var (h, v) in _hours.OrderBy(x => x.Key)) l.Add($"  {h:00}: {v.bodies / (float)v.n:0.0} near, {v.still / (float)v.n:0.0} standing, {v.alone / (float)v.n:0.0} alone");
        l.Add("WORDS (seen seconds, still seconds at longest, never moved)"); foreach (var g in _seen.GroupBy(s => s.Value.Word).OrderByDescending(g => g.Sum(x => x.Value.Near))) l.Add($"  {g.Key}: {g.Count()} people, {g.Sum(x => x.Value.Near):0} s seen, longest {g.Max(x => x.Value.Longest):0} s, {g.Count(x => x.Value.Moves == 0)} never moved");
        l.Add("STILL LONGEST"); foreach (var (id, s) in _seen.OrderByDescending(s => s.Value.Longest).Take(30)) l.Add($"  {id}: {s.Longest:0} s at '{s.Word}' {s.Where}, seen {s.Near:0} s");
        l.Add("KNOTS"); foreach (var (k, n) in _knots.OrderByDescending(k => k.Value).Take(12)) l.Add($"  {k}: {n} s");
        l.Add($"HAPPENED: lane moments {ss.MomentsHeld - _moments} (last {ss.LastMoment}), overheard {kit.Overheard - _overheard}, street moments offered {(StreetDirector.Instance?.Offered ?? 0) - _offered} ({StreetDirector.Instance?.Why}), story on the square {string.Join(" ", SideStreets.Tales.Where(t => t.District == _in).Select(t => $"{t.Heard}/{t.Parts.Length}"))}, lane jobs {string.Join(" ", SideStreets.Jobs.Where(j => SideStreets.Houses[SideStreets.DefOf(j.Giver).House].District == _in).Select(j => $"{j.Id}={SideStreets.StateOf(j)}"))}");
        l.AddRange(_notes); foreach (var x in l) GD.Print("[day] " + x); System.IO.File.WriteAllLines(_file, l);
    }
}
