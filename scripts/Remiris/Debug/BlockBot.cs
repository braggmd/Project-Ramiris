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

/// <summary>12/30: plays the rebuilt blocks from dead to full, to tell how hard each one's rule is. On the block everything goes
/// through the player's own buttons: it walks, fights the guards, cuts the root, talks, and opens the plot's page with Use (it
/// then calls the page's row). Between places it is set down 14 m short and the trip is only added up in metres.
/// It starts each block knowing nothing: it takes the nearest root and learns the rule when the block tells it.
///   godot --headless --path . --fixed-fps 60 -- --chapter=1.3 --block-bot=REPORT.txt [--block-bot-ids=kiln_court,...]
///     [--block-bot-seek] (goes out for every neighbour instead of waiting for word to bring them)
///     [--block-bot-skill=0..1] [--block-bot-knows] (plays each rule well from the start) [--block-bot-roots] (stops when the ground is clear) [--block-bot-late=HOUR] (starts each block then; 9 if left out)
///     [--block-bot-city] (all of them in one game, looking after each at what the district got for it: BlockBotCity.cs) [--block-bot-back] (last one first)</summary>
public sealed partial class BlockBot
{
    public static BlockBot Active;
    string _report = ""; string[] _ids; float _skill = 1f, _startHour = 9f; bool _knowsAll, _rootsOnly, _seek;
    const float Short = 14f, StuckAfter = 9f, RootMost = 150f, BlockMost = 2400f;   // PROTOTYPE bot numbers (test tooling)
    readonly List<string> _lines = new();
    readonly FightBot _pilot = new();
    readonly Stack<IEnumerator<object>> _run = new();
    SceneTree _tree; PlayerController _p; RegionKit _kit; DistrictBlock _b;
    float _t, _dt, _fight, _hurt, _walked, _trip, _clockIdle; int _deaths, _stucks, _minute, _waits, _refused; bool _done, _knows; string _line = "";
    readonly Dictionary<string, int> _said = new();
    readonly HashSet<string> _fed = new();

    public static void Boot()
    {
        foreach (var a in OS.GetCmdlineUserArgs())
            if (a == "--block-bot" || a.StartsWith("--block-bot=")) Active ??= new BlockBot { _report = a.Contains('=') ? a[(a.IndexOf('=') + 1)..] : "" };
        if (Active == null) return;
        foreach (var a in OS.GetCmdlineUserArgs())
        {
            string v = a[(a.IndexOf('=') + 1)..];
            if (a.StartsWith("--block-bot-ids=")) Active._ids = v.Split(',');
            if (a.StartsWith("--block-bot-skill=")) Active._skill = v.ToFloat();
            if (a.StartsWith("--block-bot-late=")) Active._startHour = v.ToFloat();
            if (a == "--block-bot-roots") Active._rootsOnly = true;
            if (a == "--block-bot-seek") Active._seek = true;
            if (a == "--block-bot-knows") Active._knowsAll = true;
            if (a == "--block-bot-city") Active._city = true;
            if (a == "--block-bot-back") Active._back = true;
        }
    }

    void Note(string s) { _lines.Add(s); GD.Print("[block-bot] " + s); if (_report.Length > 0) System.IO.File.WriteAllLines(_report, _lines); }

    public void Tick(SceneTree tree, float dt)
    {
        if (_done) return;
        _t += dt; _dt = dt; _tree = tree;
        if (tree.GetFirstNodeInGroup("player") is not PlayerController p || WorldHome.Kit is not { } kit || kit.CityBlocks.Count == 0) { if (_t > 90f && !_away) Finish("no city after 90 s"); return; }
        if (_away) { Reattach(p, kit); return; }
        if (_run.Count == 0)
        {
            if (_t < 5f) return;
            _p = p; _kit = kit; FightBot.Skill = _skill;
            p.Health.OnDamaged += (amt, _) => _hurt += amt;
            _run.Push(All());
        }
        // the clock runs as it does for a roaming player, also where the story would hold it
        if (CityClock.Minutes == _minute) { if ((_clockIdle += dt) > 2f) CityClock.Tick(dt); } else { if (_clockIdle < 2f) _clockIdle = 0f; _minute = CityClock.Minutes; }
        if (_b != null && _b.LastLine != _line) { _line = _b.LastLine; Hear(_line); }
        if (!_run.Peek().MoveNext()) { _run.Pop(); if (_run.Count == 0) Finish("done"); }
        else if (_run.Peek().Current is IEnumerator<object> inner) _run.Push(inner);
    }

    void Finish(string why) { _done = true; _pilot.ReleaseAll(); Note(why); _tree.Quit(); }

    /// <summary>What the block says when the rule bites. The bot knows the rule from then on, as a player would.</summary>
    void Hear(string line)
    {
        foreach (var k in new[] { "fed", "knit", "asleep", "twin", "creep", "creep_now", "guard", "dark", "vigil", "lost", "petition" })
            if (_b.Data.Says.TryGetValue(k, out var s) && line.EndsWith(s[(s.LastIndexOf('}') + 1)..]))   // names are filled in where the braces were
                { _said[k] = _said.GetValueOrDefault(k) + 1; if (k is not ("guard" or "vigil")) _knows = true; if (k is "fed" or "asleep" or "dark" or "lost") _refused++; }
    }

    IEnumerator<object> All()
    {
        Note($"health {_p.Health.MaxHealth:0}, skill {_skill:0.0}, {(_knowsAll ? "knows the rules" : "learns each rule on the way")}, starts at {_startHour:0}:00");
        if (_city) { yield return City(); yield break; }
        foreach (var b in _kit.CityBlocks.Where(b => _ids == null || _ids.Contains(b.Data.Id)).ToList()) yield return Play(b);
    }

    IEnumerator<object> Play(DistrictBlock b)
    {
        _b = b; var d = b.Data; string id = d.Id;
        _said.Clear(); _fed.Clear(); _line = b.LastLine; _knows = _knowsAll; _fight = _hurt = _walked = _trip = 0f; _deaths = _stucks = _waits = 0;
        CityClock.SkipTo(_startHour); _p.Health.Heal(9999f);
        float t0 = _t, cleared = 0f, waited = 0f; int day0 = CityClock.Day, lastPlots = -1;
        var want = Homes(d);
        if (d.Deed > 0 && Purse.Marks < d.Deed * d.Plots.Count) { Note($"    {d.Name} costs {d.Deed * d.Plots.Count} marks in deeds; the bot brings them"); _brought += d.Deed * d.Plots.Count - Purse.Marks; Purse.Earn(d.Deed * d.Plots.Count - Purse.Marks); }
        // on a petition row a player who has not learnt the rule gives the plots out as they come
        string For(DistrictBlock.PlotNode n) => d.Rule == "petition" && !_knows ? d.People[d.Plots.FindIndex(p => p.Id == n.Def.Id)].Id : want[n.Def.Id];
        var rows = new List<string>();
        Hop(b.ToGlobal(new Vector3(-d.Length * 0.5f - 6f, 0f, 0f)), 0f);
        yield return null;
        while (!CityWorks.BlockFull(id) && !(_rootsOnly && cleared > 0f) && _t - t0 < BlockMost)
        {
            // the first neighbour stands at the block's mouth: a player meets them on the way in
            var who = b.People.OrderBy(x => x.Spot.At.DistanceSquaredTo(_p.GlobalPosition)).FirstOrDefault(x => x.Where == "lost" && !CityWorks.Found(id, x.Def.Id) && (x.Def.District.Length == 0 || x.Gathered || _seek && (CityWorks.PlotsClear(id) == d.Plots.Count || _knows && d.Rule is "creep" or "lamp" && _knows) && CityWorks.NeedMet(id, x.Def)));
            // a clear plot for somebody who has been found: give it at once
            var give = b.Plots.FirstOrDefault(n => (n.Shown is CityWorks.PlotState.Cleared or CityWorks.PlotState.Standing && CityWorks.PlotWho(id, n.Def.Id).Length == 0 || n.Shown == CityWorks.PlotState.Promised && d.Rule == "petition" && _knows && CityWorks.PlotWho(id, n.Def.Id) != For(n)) && CityWorks.Found(id, For(n)) && (CityWorks.PlotWho(id, n.Def.Id).Length == 0 || CityWorks.PlotFor(id, For(n)).Length > 0));
            if (give != null && (who == null || d.Rule == "creep" && CityWorks.PlotsClear(id) < d.Plots.Count)) { Home(); lastPlots = -1; yield return Give(give, For(give)); continue; }
            if (who != null) { yield return Fetch(who); continue; }
            Home();
            if (NextRoot() is { } root)
            {
                if (CityWorks.Asleep(id)) { _knows = true; _waits++; waited += Hours(NightAt); CityClock.SkipTo(NightAt); yield return Pause(3f); continue; }
                float r0 = _t, f0 = _fight, h0 = _hurt; int dead0 = _deaths; string hour = $"{CityClock.Hour:0.0}";
                var box = new bool[1];
                yield return Cut(root, box);
                GD.Print($"[block-bot] {root.Def.Id} {box[0]} t={_t - t0:0} machine={Time.GetTicksMsec() / 1000} deaths={_deaths} said={string.Join(",", _said)}");
                rows.Add($"    {root.Def.Id} ({string.Join(" ", root.Def.Guards)}) at {hour}: {(box[0] ? "clear" : "not clear")} in {_t - r0:0} s, fighting {_fight - f0:0} s, hurt {_hurt - h0:0}, deaths {_deaths - dead0}");
                if (CityWorks.PlotsClear(id) == d.Plots.Count) cleared = _t - t0;
                continue;
            }
            // nothing left to do today: wait for the dawn
            if (CityWorks.PlotsClear(id) + CityWorks.HomesFilled(id) * 10 + b.People.Count(x => CityWorks.Found(id, x.Def.Id) || CityWorks.Here(id, x.Def.Id)) * 100 is var now && now == lastPlots) { Note($"    nothing changes any more: {CityWorks.PlotsClear(id)} clear, {CityWorks.HomesFilled(id)} homes, found {b.People.Count(x => CityWorks.Found(id, x.Def.Id))}; {string.Join(", ", b.Plots.Select(n => $"{n.Def.Id} {n.Shown} {CityWorks.PlotWho(id, n.Def.Id)} (wanted {want[n.Def.Id]})"))}"); break; }
            lastPlots = now; waited += Hours(8f); _waits++;
            CityClock.SkipTo(8f); yield return Pause(4f);
        }
        Note($"[{Time.GetTicksMsec() / 1000} s of machine time]");
        Note($"{d.Name} ({(d.Rule.Length > 0 ? d.Rule : "no rule")}): {(CityWorks.BlockFull(id) ? "full" : _rootsOnly && cleared > 0f ? "ground clear" : "NOT FULL")}, {CityWorks.PlotsClear(id)}/{d.Plots.Count} clear after {cleared / 60f:0.0} min, {CityWorks.HomesFilled(id)} homes, {(_t - t0) / 60f:0.0} min played + {_trip / 5f / 60f:0.0} min of streets ({_trip:0} m), {CityClock.Day - day0} dawns, {_waits} waits ({waited:0} h), {d.People.Count(x => StoryFlags.Has($"works.block.{id}.p.{x.Id}.here"))} came by themselves");
        Note($"    fighting {_fight:0} s, hurt {_hurt:0}, deaths {_deaths}, stuck {_stucks}, wishes met {b.People.Count(x => CityWorks.WishOf(id, x.Def.Id) == CityWorks.Wish.Met)}/{b.People.Count}, the rule bit: {(_said.Count(x => x.Key != "guard") == 0 ? "never" : string.Join(" ", _said.Where(x => x.Key != "guard").Select(x => $"{x.Key} x{x.Value}")))}");
        foreach (var r in rows) Note(r);
        _pilot.ReleaseAll();
    }
    const float NightAt = Constants.BlockRootsUp + 0.2f;
    static float Hours(float to) => Mathf.PosMod(to - CityClock.Hour, 24f);

    /// <summary>A way to give every plot so that all wishes are met (the best there is).</summary>
    internal static Dictionary<string, string> Homes(CityWorks.CityBlock d)
    {
        Dictionary<string, string> best = null; int most = -1;
        void Go(int i, Dictionary<string, string> at)
        {
            if (i == d.Plots.Count)
            {
                int met = d.People.Count(p => at.FirstOrDefault(x => x.Value == p.Id).Key is { } plot && Likes(d, p, plot, at));
                if (met > most) { most = met; best = new(at); }
                return;
            }
            foreach (var p in d.People) if (!at.ContainsValue(p.Id)) { at[d.Plots[i].Id] = p.Id; Go(i + 1, at); at.Remove(d.Plots[i].Id); }
        }
        Go(0, new());
        return best;
    }
    static bool Likes(CityWorks.CityBlock d, CityWorks.Neighbour p, string plot, Dictionary<string, string> at)
    {
        var x = d.PlotOf(plot);
        return p.WishKind == "tag" ? x.Tags.Contains(p.WishOf) : x.Next.Any(n => at.GetValueOrDefault(n) == p.WishOf) == (p.WishKind == "near");
    }

    DistrictBlock.PlotNode NextRoot()
    {
        var dead = _b.Plots.Where(n => n.Shown == CityWorks.PlotState.Dead && n.Root != null).ToList();
        if (dead.Count == 0) return null;
        if (_knows && dead.FirstOrDefault(n => n.Def.Id == _b.Data.Heart) is { } heart) return heart;
        // the dark ones wait for a lit home beside them
        if (_knows && _b.Data.Rule == "lamp") { dead.RemoveAll(n => CityWorks.Dark(_b.Data.Id, n.Def.Id)); if (dead.Count == 0) return null; }
        // a broken root whose twin lives: across the lane, now
        if (dead.FirstOrDefault(n => n.Open > 0f) is { } open) return dead.First(n => n.Def.Id == CityWorks.TwinOf(_b.Data.Id, open.Def.Id));
        return dead.OrderBy(n => _fed.Contains(n.Def.Id)).ThenBy(n => _b.ToGlobal(n.At).DistanceTo(_p.GlobalPosition)).First();
    }

    // ---------------------------------------------------------------- moves, all with the player's buttons
    static bool Alive(EnemyAI e) => GodotObject.IsInstanceValid(e) && e.IsInsideTree() && !e.Health.IsDead && !e.Dormant;
    /// <summary>Whoever is after the player, and the guards of the root it stands before.</summary>
    List<EnemyAI> Foes(DistrictBlock.PlotNode at = null) => _tree.GetNodesInGroup("enemy").OfType<EnemyAI>().Where(e => Alive(e) && !StreetDangers.IsGuard(e) && e.GlobalPosition.DistanceTo(_p.GlobalPosition) < 22f && (BreakIn.Hunts(e) || at != null && at.Guards.Contains(e)))
        .OrderBy(e => e.GlobalPosition.DistanceSquaredTo(_p.GlobalPosition)).ToList();

    /// <summary>One frame of the things that come first: getting up again, a talk on the card, a fight. True when it used the frame.</summary>
    bool First(DistrictBlock.PlotNode at)
    {
        if (_p.Health.IsDead || _p.IsStone || _p.Downed)
        {
            _deaths++; _pilot.ReleaseAll(); _p.Respawn(); _p.Health.Heal(9999f);
            Hop(_b.ToGlobal(new Vector3(-_b.Data.Length * 0.5f - 6f, 0f, 0f)), 0f);
            return true;
        }
        if (_p.GlobalPosition.DistanceTo(_kit.CityCentre) > 620f) { Hop(_b.ToGlobal(new Vector3(-_b.Data.Length * 0.5f - 6f, 0f, 0f)), 0f); return true; }   // the story put the player in a pocket place
        if (_kit.Talk.Running) { _pilot.ReleaseAll(); if ((_talkT -= _dt) <= 0f) { _talkT = 0.4f; _kit.Talk.Pick(0); } return true; }
        if (!(_p.PauseUi?.BlockUi?.IsOpen ?? false)) _p.CutsceneLock = false;
        var foes = Foes(at);
        if (foes.Count == 0) { _long = 0f; return false; }
        if ((_long += _dt) > 30f)
        {   // nobody gets anywhere: say who is where, and step away from it
            _long = 0f; _stucks++;
            Note($"    LONG FIGHT on {_b.Data.Id}: me {_b.ToLocal(_p.GlobalPosition).Snapped(0.1f)} hp {_p.Health.Current:0}, {string.Join(" ", foes.Take(5).Select(e => $"{e.Def.Id}:{e.State}:{e.Health.Current:0}:{_b.ToLocal(e.GlobalPosition).Snapped(0.1f)}:{(_b.Plots.Any(n => n.Guards.Contains(e)) ? "guard" : "street")}"))}");
            Hop(_b.ToGlobal(new Vector3(-_b.Data.Length * 0.5f - 6f, 0f, 0f)), 0f);
        }
        _fight += _dt;
        if (Dither()) return true;
        if (!foes.Any(BreakIn.Hunts))
        {   // a guard that has not seen anybody waits for ever, and so would the pilot: walk up to it, round what is between, and strike
            var to = (foes[0].GlobalPosition - _p.GlobalPosition) with { Y = 0f };
            if (to.Length() < 2.4f) _pilot.SwingAt(_p, foes[0].GlobalPosition, 2.6f, _dt);
            else { _pilot.StopSwing(); _pilot.WalkTo(_p, _p.GlobalPosition + to.Rotated(Vector3.Up, _long % 6f < 3f ? 0f : (int)(_long / 6f) % 2 == 0 ? 1.4f : -1.4f), _dt); }
            return true;
        }
        _pilot.PilotFor(_p, foes, _dt);
        return true;
    }
    float _talkT, _long, _think, _stand;
    readonly RandomNumberGenerator _rng = new() { Seed = 7 };
    /// <summary>The pilot's skill is only how often it reads a blow. A weaker player also stands there a moment, deciding.</summary>
    bool Dither()
    {
        if (_stand > 0f) { _stand -= _dt; return true; }
        if ((_think -= _dt) > 0f) return false;
        _think = 1.2f;
        if (_rng.Randf() >= (1f - _skill) * 0.7f) return false;
        _stand = 0.8f; _pilot.ReleaseAll();
        return true;
    }

    void Hop(Vector3 at, float trip) { _trip += trip; _pilot.ReleaseAll(); _p.TeleportTo((StreetDangers.Instance is { } s && GodotObject.IsInstanceValid(s) ? s.StandingRoom(at) : at) + Vector3.Up * 0.3f, 0f); }

    IEnumerator<object> Pause(float s) { while ((s -= _dt) > 0f) { if (!First(null)) _pilot.ReleaseAll(); yield return null; } }

    /// <summary>Walk to a spot; fights on the way come first. Slides along what is in the way, and says so when it gets stuck.</summary>
    IEnumerator<object> Go(System.Func<Vector3> to, float near, DistrictBlock.PlotNode at = null)
    {
        var trail = new List<string>(); float best = 1e9f, stuck = 0f; var last = _p.GlobalPosition; int dead = _deaths;
        while (true)
        {
            if (First(at)) { best = 1e9f; stuck = 0f; last = _p.GlobalPosition; if (_deaths != dead) yield break; yield return null; continue; }
            if (_p.PauseUi?.BlockUi is { IsOpen: true } left) left.Close();   // a press meant for a neighbour opened the door beside them
            float d = ((to() - _p.GlobalPosition) with { Y = 0f }).Length();
            if (d < near) { _pilot.ReleaseAll(); yield break; }
            _walked += Mathf.Min(1f, last.DistanceTo(_p.GlobalPosition)); last = _p.GlobalPosition;
            if (d < best - 0.3f) { best = d; stuck = 0f; }
            else if ((stuck += _dt) > StuckAfter)
            {
                Note("    trail: " + string.Join(" | ", trail.Take(6))); trail.Clear();
                _stucks++; Note($"    STUCK {d:0.0} m short of {_b.ToLocal(to()).Snapped(0.1f)} at {_b.ToLocal(_p.GlobalPosition).Snapped(0.1f)} on {_b.Data.Id}, against {string.Join(" ", Enumerable.Range(0, _p.GetSlideCollisionCount()).Select(i => _p.GetSlideCollision(i).GetCollider() as Node).Where(x => x != null).Select(x => x.GetPath()))} lock={_p.CutsceneLock} v={_p.Velocity.Length():0.0}");
                Hop(to() + (_p.GlobalPosition - to()).Normalized() * near * 0.8f, 0f); best = 1e9f; stuck = 0f;
            }
            if (stuck == 0f) trail.Clear();
            else if (stuck > 0.3f && trail.Count < stuck * 3f) trail.Add($"{stuck:0.0}s {_b.ToLocal(_p.GlobalPosition).Snapped(0.1f)} v{_b.GlobalBasis.Inverse() * _p.Velocity:0.0} keys={string.Join("+", _pilot.HeldNames)} ducked={_p.CrouchLatched} at{_p.GlobalPosition.Y:0.0} d{d:0.0} [{string.Join(" ", Enumerable.Range(0, _p.GetSlideCollisionCount()).Select(i => (_p.GetSlideCollision(i).GetCollider() as Node)?.Name))}]");
            float off = stuck > 0.6f ? (((int)((stuck - 0.6f) / 1.2f) % 4) switch { 0 => 1.4f, 2 => -1.4f, _ => 0f }) : 0f;   // along it one way, straight on again, then the other way
            _pilot.WalkTo(_p, _p.GlobalPosition + ((to() - _p.GlobalPosition) with { Y = 0f }).Rotated(Vector3.Up, off), _dt);
            yield return null;
        }
    }

    IEnumerator<object> Cut(DistrictBlock.PlotNode n, bool[] ok)
    {
        string id = _b.Data.Id, plot = n.Def.Id; var root = n.Root; float t = 0f; int dead = _deaths, no0 = _refused;
        Vector3 At() => ((Node3D)root.GetParent()).GlobalPosition;
        // stop where the guards rise and deal with them, then the root
        yield return Go(() => _b.ToGlobal(n.At + new Vector3(0f, 0f, n.Face * 6f)), 2.5f, n);
        float look = 1.2f; while (look > 0f) { look -= _dt; First(n); yield return null; }
        while (t < RootMost && _deaths == dead && n.Root == root && GodotObject.IsInstanceValid(root) && !root.Broken && !CityWorks.Asleep(id) && _refused == no0)
        {
            t += _dt;
            if (t > 20f && (int)(t / 10f) != (int)((t - _dt) / 10f)) GD.Print($"[block-bot]   {plot} {t:0} s: at {_b.ToLocal(_p.GlobalPosition).Snapped(0.1f)}, root {_b.ToLocal(At()).Snapped(0.1f)} hp {root.Hp:0}, foes {string.Join(" ", Foes(n).Select(e => $"{e.Def.Id}:{e.State}:{e.GlobalPosition.DistanceTo(_p.GlobalPosition):0.0}:{_b.ToLocal(e.GlobalPosition).Snapped(0.1f)}"))}");
            if (First(n)) { yield return null; continue; }
            // round the well when it is in the way, then the blade
            if (((At() - _p.GlobalPosition) with { Y = 0f }).Length() > 2.4f) { _pilot.StopSwing(); yield return Go(At, 2f, n); if (_deaths != dead) break; continue; }
            if (!Dither()) _pilot.SwingAt(_p, At(), 2.5f, _dt);
            yield return null;
        }
        // vigil: stand over it while what is under it comes
        while (n.Hold > 0f && _deaths == dead && t < RootMost)
        {
            t += _dt;
            if (!First(n)) { if (((_b.ToGlobal(n.At) - _p.GlobalPosition) with { Y = 0f }).Length() > 4f) yield return Go(() => _b.ToGlobal(n.At), 3f, n); else _pilot.ReleaseAll(); }
            yield return null;
        }
        _pilot.ReleaseAll();
        float settle = 0.4f; while (settle > 0f) { settle -= _dt; yield return null; }
        ok[0] = CityWorks.PlotClear(id, plot);
        if (!ok[0] && n.Open <= 0f) _fed.Add(plot);
    }

    IEnumerator<object> Fetch(DistrictBlock.Person who)
    {
        string id = _b.Data.Id; var at = who.Spot.At; float far = at.DistanceTo(_p.GlobalPosition);
        if (far > 45f) Hop(at + (_b.GlobalPosition - at).Normalized() * Short, far);
        for (int tries = 0; tries < 4 && !CityWorks.Found(id, who.Def.Id); tries++)
        {
            yield return Go(() => CityWorks.Found(id, who.Def.Id) ? _p.GlobalPosition : who.Spot.At, 1.6f);
            yield return Press();
            for (float w = 8f; w > 0f && !CityWorks.Found(id, who.Def.Id) && (w > 7f || _kit.Talk.Running); w -= _dt) { First(null); yield return null; }
        }
        if (!CityWorks.Found(id, who.Def.Id)) { Note($"    {who.Def.Name} could not be talked home at {(at - _kit.CityCentre).Snapped(1f)}: where={who.Where} prompt='{_b.Prompt}'"); _stucks++; CityWorks.Find(id, who.Def.Id); }
        yield return null;
    }
    /// <summary>Back to the block's mouth from wherever the last neighbour was found.</summary>
    void Home() { var mouth = _b.ToGlobal(new Vector3(-_b.Data.Length * 0.5f - 6f, 0f, 0f)); if (_b.GlobalPosition.DistanceTo(_p.GlobalPosition) > 60f) Hop(mouth, mouth.DistanceTo(_p.GlobalPosition)); }

    IEnumerator<object> Give(DistrictBlock.PlotNode n, string who)
    {
        var page = _p.PauseUi?.BlockUi; bool took = false;
        for (int tries = 0; tries < 4 && !took; tries++)
        {
            yield return Go(() => _b.ToGlobal(n.At + new Vector3(0f, 0f, n.Face * 0.9f)), 1.1f);
            yield return Press();
            for (float w = 0.6f; w > 0f && page is { IsOpen: false }; w -= _dt) yield return null;
            if (page is not { IsOpen: true }) continue;
            if (CityWorks.DeedDue(_b.Data.Id, n.Def.Id) > 0) page.Take("deed:" + n.Def.Id);
            took = page.Plot == n.Def.Id && page.Take("settle:" + who);
            page.Close();
        }
        if (!took) { _stucks++; Note($"    the page of {n.Def.Id} did not take {who}: open={page?.IsOpen} prompt='{_b.Prompt}'"); CityWorks.Settle(_b.Data.Id, n.Def.Id, who, out _); }
    }

    IEnumerator<object> Press() { _pilot.ReleaseAll(); yield return null; Input.ActionPress(InputActions.Use); for (int i = 0; i < 6; i++) yield return null; Input.ActionRelease(InputActions.Use); yield return null; }
}
