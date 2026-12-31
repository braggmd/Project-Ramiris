using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.Characters;
using Remiris.Core;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Story;
using Remiris.World;

namespace Remiris.Debugging;

/// <summary>
/// v10 crash hunt (Oriid 12/11 playtest: the game died on NPC talks, on crouch and prone, and running up to a kid). A headless
/// bot that plays New Game the rough way a person does: in every scene it goes to each person and pickup in turn, presses
/// Use, answers talk cards (and opens the pause menu and the pack while a talk is up), crouches, goes prone, walks into them,
/// jumps, rolls, sprints and locks on. Then it moves the story on (as --campaign-bot does) and does the same in the next
/// chapter, child and grown. Every engine error and C# exception is recorded with what the bot was doing, and so is every
/// frame over Constants.CrashBotHitchMs. [DRAFT - Claude]
///   godot --headless --path . --fixed-fps 60 -- --new-game --crash-bot[=REPORT.json] [--crash-bot-chapters=N] [--crash-bot-time=S]
/// Exit code 0 = no exception or script error (missing art in the cloud box is listed but not counted), 1 otherwise.
/// </summary>
public sealed partial class CrashBot
{
    public static CrashBot Active;
    public string ReportPath = "";
    public float TimeLimit = Constants.CrashBotTimeLimit;
    public int ChapterLimit = Constants.CrashBotChapters;

    // ---- the report
    public readonly List<string> Errors = new();
    public readonly List<string> Ignored = new();
    public readonly List<string> Hitches = new();
    public readonly List<string> Lines = new();
    public readonly List<string> Chapters = new();
    public readonly ChapterClock Clock = new();
    public int Visits, Talks, Cards, Crouches, Prones, Jumps, Rolls, Menus, Steps;
    public float RunSeconds;
    public bool Done;
    public string Doing = "starting";

    readonly List<Node3D> _targets = new();
    readonly HashSet<ulong> _visited = new();
    readonly HashSet<string> _held = new();
    int _ti = -1;
    float _t, _cardT, _settleT, _stepT, _chapterT;
    string _chapter = "";
    ulong _lastUs;
    bool _advancing;
    static CrashLogger _logger;

    public static void Boot()
    {
        foreach (var a in OS.GetCmdlineUserArgs())
        {
            if (a == "--crash-bot" || a.StartsWith("--crash-bot="))
                Active ??= new CrashBot { ReportPath = a.StartsWith("--crash-bot=") ? a["--crash-bot=".Length..] : "" };
        }
        if (Active == null) return;
        foreach (var a in OS.GetCmdlineUserArgs())
        {
            if (a.StartsWith("--crash-bot-chapters=") && int.TryParse(a["--crash-bot-chapters=".Length..], out var n)) Active.ChapterLimit = n;
            if (a.StartsWith("--crash-bot-time=") && float.TryParse(a["--crash-bot-time=".Length..], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var s)) Active.TimeLimit = s;
        }
        ReadMixArgs(Active);
        try { _logger = new CrashLogger(); OS.AddLogger(_logger); } catch (Exception e) { GD.Print("[crash-bot] no log hook: " + e.Message); }
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Active?.Error("unhandled: " + e.ExceptionObject);
        GD.Print("[crash-bot] on");
    }

    /// <summary>An engine error or exception: kept with what the bot was doing (missing cloud art is set aside).</summary>
    public void Error(string msg)
    {
        string line = $"{RunSeconds:0.0}s [{_chapter}] {Doing}: {msg}";
        lock (Errors)
        {
            if (IgnoredError(msg)) { if (Ignored.Count < 200) Ignored.Add(line); return; }
            if (Errors.Count < 400) Errors.Add(line);
        }
    }

    /// <summary>Errors that are the cloud box, not the game: animation files the art fetch doesn't bring or can't import (an
    /// export then has an empty remap: "No loader found for resource: "), and the engine's
    /// exit-time leak notes.</summary>
    public static bool IgnoredError(string msg) =>
        msg.Contains("_anims.glb") || msg.Contains("No loader found for resource:  (expected") || msg.Contains("leaked at exit") || msg.Contains("Unreferenced static string") || msg.Contains("resources still in use at exit");

    void Note(string s) { Lines.Add($"{RunSeconds:0.0}s {s}"); GD.Print("[crash-bot] " + s); }

    void Hold(string action, bool on)
    {
        if (on) { if (_held.Add(action)) Input.ActionPress(action); }
        else if (_held.Remove(action)) Input.ActionRelease(action);
    }
    void ReleaseAll() { foreach (var a in _held.ToList()) Hold(a, false); }

    public void Tick(SceneTree tree, float dt)
    {
        if (Done) return;
        ulong now = Time.GetTicksUsec();
        if (_lastUs != 0)
        {
            float ms = (now - _lastUs) / 1000f;
            if (ms > Constants.CrashBotHitchMs && Hitches.Count < 300) Hitches.Add($"{RunSeconds:0.0}s [{_chapter}] {ms:0} ms after: {Doing}");
        }
        _lastUs = now;
        RunSeconds += dt;
        if (Clock.Tick(RunSeconds, cards: Cards) is { } spent) Note(spent);
        if (RunSeconds >= TimeLimit) { Finish(tree, "time limit"); return; }

        var c = Campaign.Instance;
        var p = DevTools.FindPlayer(tree);
        if (c == null || !GodotObject.IsInstanceValid(c) || p == null || !GodotObject.IsInstanceValid(p)) { Doing = "waiting for the game"; return; }
        if (StoryTick(tree, c, p, dt)) return;   // 12/13: saves, waits and reloads mixed in; stop at a story flag
        if (c.Finished || c.QuestRunDone && UntilFlag.Length == 0) { Finish(tree, "story done"); return; }   // with --crash-bot-until the run goes on past an act route into the next

        // a new place (scene, level, child or grown): settle, then list its people. Quests change often inside one place.
        string place = $"{tree.CurrentScene?.SceneFilePath?.GetFile().GetBaseName()}/{(c.Level != null && GodotObject.IsInstanceValid(c.Level) ? c.Level.Name : "-")}/{(p.ChildMode ? "child" : "grown")}";
        if (place != _chapter)
        {
            ReleaseAll();
            _chapter = place; Chapters.Add($"{place} (from {c.Chapter})");
            Note($"place {place} ({c.Chapter})");
            if (Chapters.Count > ChapterLimit) { Finish(tree, "chapter limit"); return; }
            _targets.Clear(); _ti = -1; _settleT = 0f; _advancing = false; _chapterT = 0f;
            return;
        }
        _chapterT += dt;
        if ((_settleT += dt) < Constants.CrashBotSettle) { Doing = "settling into " + _chapter; return; }

        // cards: read a moment; sometimes open the pause menu and the pack over them first
        if (c.Ui != null && c.Ui.CardOpen)
        {
            ReleaseAll();
            _cardT += dt;
            float _t = _cardT;
            if (Cards % 3 == 0 && _t > 0.3f && _t < 0.35f) { Doing = "pause menu over a talk"; p.PauseUi?.Open(); Menus++; }
            if (Cards % 3 == 0 && _t > 0.6f && _t < 0.65f) { Doing = "closing the pause menu over a talk"; p.PauseUi?.Close(); }
            if (Cards % 3 == 1 && _t > 0.3f && _t < 0.35f) { Doing = "pack over a talk"; p.Hud?.Inventory?.Open(); Menus++; }
            if (Cards % 3 == 1 && _t > 0.6f && _t < 0.65f) { Doing = "closing the pack over a talk"; p.Hud?.Inventory?.Close(); }
            if (_t >= 0.8f) { Doing = "answering a card"; c.Ui.Choice = 0; Cards++; _cardT = 0f; }
            return;
        }

        if (_advancing) { Advance(c, dt); return; }
        if (_targets.Count == 0 && _ti < 0) { if (!TakeSkipVisits()) ListTargets(tree, p); _ti = 0; _t = 0f; }
        if (_ti >= _targets.Count || _chapterT > Constants.CrashBotChapterSeconds)
        {
            Note($"  {_chapter}: visited {Math.Min(_ti, _targets.Count)}/{_targets.Count}; moving the story on");
            ReleaseAll(); _advancing = true; return;
        }
        var t = _targets[_ti];
        if (t == null || !GodotObject.IsInstanceValid(t) || !t.IsInsideTree()) { _ti++; _t = 0f; return; }
        Visit(p, t, dt);
    }

    void Advance(Campaign c, float dt)
    {
        if (_holdStory) { Doing = "holding the story for the Remember save"; return; }   // 12/13: the run's end waits for Remember
        Doing = "moving the story on (" + c.Objective + ")";
        if ((_stepT += dt) < Constants.DevBotStepSeconds) return;
        _stepT = 0f; Steps++;
        c.DebugComplete();
        var ld = LockdownDay1.Instance;
        if (ld != null && GodotObject.IsInstanceValid(ld) && ld.CampaignOwned && ld.Phase != LockdownDay1.DayPhase.Ended) ld.ForceEnd("household.none");
    }

    void ListTargets(SceneTree tree, PlayerController p)
    {
        var seen = new HashSet<ulong>();
        void Add(Node3D n)
        {
            if (n == null || !GodotObject.IsInstanceValid(n) || n == p || n.IsInGroup("enemy") || n.IsInGroup("player")) return;
            if (n.GlobalPosition.DistanceTo(p.GlobalPosition) > Constants.CrashBotReach) return;
            if (seen.Add(n.GetInstanceId()) && !_visited.Contains(n.GetInstanceId())) _targets.Add(n);
        }
        foreach (var course in tree.Root.FindChildren("*", nameof(Remiris.Levels.FestivalCourse), true, false).OfType<Remiris.Levels.FestivalCourse>())
            foreach (var kv in course.Pieces) if (Remiris.Levels.FestivalCourse.Folk.ContainsKey(kv.Key)) Add(kv.Value);
        foreach (var h in StatusHost.All.ToArray())
            if (GodotObject.IsInstanceValid(h) && h.IsInsideTree() && h.Body is Node3D b && b is not RigidBody3D) Add(b);
        foreach (var n in tree.GetNodesInGroup("ally")) if (n is Node3D a) Add(a);
        foreach (var n in tree.Root.FindChildren("*", "CharacterBody3D", true, false)) if (n is CharacterBody3D cb && cb.IsVisibleInTree()) Add(cb);   // street folk, households
        foreach (var n in tree.GetNodesInGroup("pickup").OfType<Node3D>().Take(8)) Add(n);
        // nearest first along a chain, so the walk between them stays short
        var order = new List<Node3D>(); var at = p.GlobalPosition; var left = _targets.ToList();
        while (left.Count > 0) { var nx = left.OrderBy(x => x.GlobalPosition.DistanceSquaredTo(at)).First(); order.Add(nx); left.Remove(nx); at = nx.GlobalPosition; }
        _targets.Clear(); _targets.AddRange(order.Take(Constants.CrashBotMaxTargets));
        Note($"  {_chapter}: {_targets.Count} people and things to try");
    }

    /// <summary>One visit: about four seconds of rough handling beside a person or thing.</summary>
    void Visit(PlayerController p, Node3D t, float dt)
    {
        float t0 = _t; _t += dt;
        bool At(float s) => t0 < s && _t >= s;
        string who = t.Name;
        if (At(0.01f))
        {
            Visits++; _visited.Add(t.GetInstanceId());
            var away = (p.GlobalPosition - t.GlobalPosition) with { Y = 0f };
            if (away.LengthSquared() < 0.01f) away = Vector3.Back;
            var spot = t.GlobalPosition + away.Normalized() * 1.6f;
            var to = (t.GlobalPosition - spot) with { Y = 0f };
            Doing = $"going up to {who}";
            p.Movement.Teleport(spot with { Y = t.GlobalPosition.Y + 0.1f }, Mathf.Atan2(-to.X, -to.Z));
            p.Velocity = Vector3.Zero;
        }
        if (At(0.3f)) { Doing = $"pressing Use on {who}"; Hold(InputActions.Use, true); Talks++; }
        if (At(0.4f)) Hold(InputActions.Use, false);
        if (At(1.0f)) { Doing = $"crouching beside {who}"; Hold(InputActions.Duck, true); Crouches++; }
        if (At(1.1f)) Hold(InputActions.Duck, false);
        if (At(1.3f)) { Doing = $"crouch-walking into {who}"; Hold(InputActions.MoveForward, true); }
        if (At(1.7f)) { Hold(InputActions.MoveForward, false); Doing = $"going prone beside {who}"; Hold(InputActions.Duck, true); Prones++; }
        if (At(2.4f)) Hold(InputActions.Duck, false);
        if (At(2.6f)) { Doing = $"crawling into {who}"; Hold(InputActions.MoveForward, true); }
        if (At(2.9f)) { Hold(InputActions.MoveForward, false); Doing = $"standing up beside {who}"; Hold(InputActions.Duck, true); }
        if (At(3.0f)) Hold(InputActions.Duck, false);
        if (At(3.1f)) { Doing = $"standing up beside {who}"; Hold(InputActions.Duck, true); }
        if (At(3.2f)) Hold(InputActions.Duck, false);
        if (At(3.3f)) { Doing = $"jumping on {who}"; Hold(InputActions.MoveForward, true); Hold(InputActions.Jump, true); Jumps++; }
        if (At(3.45f)) Hold(InputActions.Jump, false);
        if (At(3.8f)) { Doing = $"rolling past {who}"; Hold(InputActions.MoveForward, false); Hold(InputActions.MoveLeft, true); Hold(InputActions.Dodge, true); Rolls++; }
        if (At(3.9f)) Hold(InputActions.Dodge, false);
        if (At(4.1f)) { Hold(InputActions.MoveLeft, false); Doing = $"sprinting into {who}"; Hold(InputActions.MoveForward, true); Hold(InputActions.Sprint, true); }
        if (At(4.5f)) { Doing = $"locking on near {who}"; Hold(InputActions.LockOn, true); }
        if (At(4.6f)) Hold(InputActions.LockOn, false);
        if (At(4.8f)) { ReleaseAll(); Doing = $"opening the pack beside {who}"; p.Hud?.Inventory?.Open(); Menus++; }
        if (At(5.0f)) { p.Hud?.Inventory?.Close(); p.Lock?.Release("crash bot"); }
        if (_t >= 5.2f) { ReleaseAll(); p.ClearCrouch(); _ti++; _t = 0f; }
    }

    public void Finish(SceneTree tree, string why)
    {
        if (Done) return;
        Done = true; ReleaseAll();
        Note($"done ({why}) after {RunSeconds:0} s: chapters {string.Join(", ", Chapters)}");
        Note($"visits {Visits}, Use {Talks}, cards {Cards}, crouch {Crouches}, prone {Prones}, jumps {Jumps}, rolls {Rolls}, menus {Menus}, story steps {Steps}");
        Note($"errors {Errors.Count} (cloud-art/exit notes set aside: {Ignored.Count}), hitches over {Constants.CrashBotHitchMs:0} ms: {Hitches.Count}");
        foreach (var l in Clock.Lines) Note(l);
        lock (Errors) foreach (var e in Errors.Take(60)) GD.Print("[crash-bot] ERROR " + e.Replace("\n", " | "));
        foreach (var h in Hitches.Take(40)) GD.Print("[crash-bot] HITCH " + h);
        if (ReportPath != "")
        {
            var json = JsonSerializer.Serialize(new
            {
                passed = Errors.Count == 0, seconds = RunSeconds, chapters = Chapters, visits = Visits, use = Talks, cards = Cards,
                crouches = Crouches, prones = Prones, jumps = Jumps, rolls = Rolls, menus = Menus, steps = Steps,
                errors = Errors, ignored = Ignored.Count, hitches = Hitches, lines = Lines, story = MixReport(),
            }, new JsonSerializerOptions { WriteIndented = true });
            try { System.IO.File.WriteAllText(ReportPath, json); } catch (Exception e) { GD.PrintErr("[crash-bot] report: " + e.Message); }
        }
        GD.Print($"[crash-bot] RESULT: {(Errors.Count == 0 ? "PASS" : "FAIL")}");
        tree.Quit(Errors.Count == 0 ? 0 : 1);
    }
}

/// <summary>Engine errors and C# exceptions while the crash bot runs.</summary>
public partial class CrashLogger : Logger
{
    public override void _LogError(string function, string file, int line, string code, string rationale, bool editorNotify, int errorType, Godot.Collections.Array<ScriptBacktrace> scriptBacktraces)
    {
        if (errorType == (int)ErrorType.Warning) return;
        string msg = rationale.Length > 0 ? rationale : code;
        if (rationale.Length > 0 && code.Length > 0 && code != rationale) msg += " | " + code;
        msg += " @ " + System.IO.Path.GetFileName(file) + ":" + line + " " + function;
        CrashBot.Active?.Error(msg);
    }

    public override void _LogMessage(string message, bool error)
    {
        if (error) CrashBot.Active?.Error(message.TrimEnd());
    }
}
