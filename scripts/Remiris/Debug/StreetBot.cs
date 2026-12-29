using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Levels;
using Remiris.Player;
using Remiris.Story;

namespace Remiris.Debugging;

/// <summary>12/29 open streets: how hard the street packs and the watch are for the player as they stand. Takes each post in
/// turn (Levels/StreetDangers.cs), walks up on it and lets the fight bot's pilot fight it until one side is down or 60 s
/// pass, and writes who won, how long it took and the health lost. Before each fight it crouches out of sight for a moment
/// (did the pack notice?).
///   godot --headless --path . --fixed-fps 60 -- --chapter=1.3 --street-bot[=REPORT.txt] [--street-bot-posts=id,id]
/// [--street-bot-skill=0..1] (the share of tells it answers; below 0 it only stands there) [--street-bot-shots=DIR] (a picture of each, with a window)</summary>
public sealed class StreetBot
{
    public static StreetBot Active;
    string _report = "", _shots = "";
    string[] _want = { "ring_back_lane", "ring_west_row", "ring_cellars", "warren_lookouts", "warren_crew", "warren_warden", "warren_night_pack", "warren_hulk", "crown_post", "citadel_post" };
    readonly List<string> _lines = new();
    FightBot _pilot;
    int _i = -1, _takenAt;
    float _t, _phaseT, _hpStart, _skill = 1f, _hurt, _sayT;
    string _phase = "wait";
    bool _done, _night, _noticed, _shot;

    public static void Boot()
    {
        foreach (var a in OS.GetCmdlineUserArgs())
            if (a == "--street-bot" || a.StartsWith("--street-bot=")) Active ??= new StreetBot { _report = a.Contains('=') ? a[(a.IndexOf('=') + 1)..] : "" };
        if (Active == null) return;
        foreach (var a in OS.GetCmdlineUserArgs())
        {
            if (a.StartsWith("--street-bot-posts=")) Active._want = a[(a.IndexOf('=') + 1)..].Split(',');
            if (a.StartsWith("--street-bot-shots=")) Active._shots = a[(a.IndexOf('=') + 1)..];
            if (a.StartsWith("--street-bot-skill=")) Active._skill = float.Parse(a[(a.IndexOf('=') + 1)..], System.Globalization.CultureInfo.InvariantCulture);
        }
    }

    void Note(string s) { _lines.Add(s); GD.Print("[street-bot] " + s); }

    public void Tick(SceneTree tree, float dt)
    {
        if (_done) return;
        _t += dt; _phaseT += dt;
        var s = StreetDangers.Instance;
        if (tree.GetFirstNodeInGroup("player") is not PlayerController p || s == null || !GodotObject.IsInstanceValid(s)) { if (_t > 60f) Finish(tree, "no streets after 60 s"); return; }
        if (_phase == "wait")
        {
            if (_t < 4f) return;
            if (p.GlobalPosition.Y > 700f) p.TeleportTo(s.Kit.CityCentre + Vector3.Up * 0.5f, 0f);   // a chapter can start in a pocket place
            if (s.Posts.Any(x => !x.Placed)) { if (_t > 40f) Finish(tree, "posts never placed"); return; }
            s.Busy = () => false; s.Night = () => _night;
            _pilot = new FightBot();
            FightBot.Skill = Mathf.Max(0f, _skill);
            p.Health.OnDamaged += (amt, _) => _hurt += amt;
            Note($"health {p.Health.MaxHealth:0}, skill {_skill:0.0}, places open: {string.Join(" ", Campaign.WorldDistrictOrder.Append(Campaign.Land).Where(Campaign.PlaceOpen))}");
            Next(tree, p, s);
            return;
        }
        if (_done) return;
        var post = s.Posts.First(x => x.Id.StartsWith(_want[_i]));
        p.CutsceneLock = false;
        var live = post.Live.Where(e => GodotObject.IsInstanceValid(e) && !e.Health.IsDead).ToList();
        if (p.GlobalPosition.Y > 700f) { Note($"{post.Id}: the story took the player to a pocket place, no result"); Next(tree, p, s); return; }
        switch (_phase)
        {
            case "far":   // out of the pop-in ring until it stands there
                if (live.Count > 0) { _phase = "hide"; _phaseT = 0f; }
                else if (_phaseT > 12f) { Note($"{post.Id}: never stepped out"); Next(tree, p, s); }
                break;
            case "hide":
                _noticed |= live.Any(e => e.Sense.Sees);
                if (_phaseT < 3f) break;
                p.TeleportTo(s.StandingRoom(live[0].GlobalPosition + live[0].Forward * 9f) + (Vector3.Up * 0.1f), 0f);
                var look = live[0].GlobalPosition - p.GlobalPosition;
                p.TeleportTo(p.GlobalPosition, Mathf.Atan2(-look.X, -look.Z));
                _shot = _shots.Length > 0;
                _phase = "fight"; _phaseT = 0f; _hpStart = p.Health.Current; _hurt = 0f; _takenAt = s.TakenIn;
                break;
            case "fight":
                if (_shot && _phaseT > 1.2f) { _shot = false; tree.Root.GetTexture().GetImage().SavePng($"{_shots}/{post.Id}.png"); }
                bool dead = p.Health.IsDead, taken = s.TakenIn > _takenAt;
                if (live.Count > 0 && !dead && !taken && _phaseT < (_shots.Length > 0 ? 2f : 60f))
                {
                    foreach (var e in live) if (StreetDangers.IsGuard(e) && _phaseT < 1f && s.TrespassAt(p.GlobalPosition) == "") post.Angry = 60f;
                    if (_skill < 0f && (_sayT -= dt) <= 0f)
                    {
                        _sayT = 5f;
                        foreach (var e in live) Note($"  {_phaseT:0} s {e.Def.Id} {e.State} at {e.GlobalPosition.DistanceTo(p.GlobalPosition):0.0} m, aware {e.Sense.Awareness:0.00} sees={e.Sense.Sees} blocked={e.Sense.Blocked} blind={e.Blind} dormant={e.Dormant} target={e.Target?.Body?.Name}");
                    }
                    if (_skill >= 0f) _pilot.PilotFor(p, live.OrderBy(e => e.GlobalPosition.DistanceSquaredTo(p.GlobalPosition)).ToList(), dt);
                    break;
                }
                _pilot.ReleaseAll();
                Note($"{post.Id} ({string.Join(" ", post.Foes)}): {(taken ? "taken in by the watch" : dead ? "player died" : live.Count == 0 ? "player won" : "nobody won")} in {_phaseT:0} s, {live.Count} left, health {_hpStart:0} -> {p.Health.Current:0}, damage taken {_hurt:0}, noticed from 45 m: {_noticed}");
                _phase = "rest"; _phaseT = 0f;
                break;
            case "rest":
                if (_phaseT < 4f) break;
                Next(tree, p, s);
                break;
        }
    }

    void Next(SceneTree tree, PlayerController p, StreetDangers s)
    {
        if (++_i >= _want.Length) { Finish(tree, "done"); return; }
        var post = s.Posts.First(x => x.Id.StartsWith(_want[_i]));
        _night = post.When == "night"; _noticed = false;
        if (p.Health.IsDead) p.Respawn();
        p.Health.Heal(9999f);
        var dir = (post.At - s.Kit.CityCentre with { Y = post.At.Y }).Normalized();
        p.TeleportTo(s.StandingRoom(post.At - dir * 45f) + Vector3.Up * 0.1f, 0f);
        _phase = "far"; _phaseT = 0f;
    }

    void Finish(SceneTree tree, string why)
    {
        _done = true; Note(why);
        if (_report.Length > 0) System.IO.File.WriteAllLines(_report, _lines);
        tree.Quit();
    }
}
