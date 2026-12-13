using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Story;
using Remiris.Systems;

namespace Remiris.Debugging;

/// <summary>
/// 12/13 saves lane: the save/load soak bot. It plays New Game far enough to stand somewhere, then runs the real save and
/// load paths through real scene reloads and checks each one: a manual save and its exact reload (spot, Soul XP, pack),
/// a save asked for mid-fight (the moment before the fight is what gets written), quick save, waiting (the clock moves
/// only forward), a boss door save with two defeats and a Retreat (statue XP, given back on the win), a Remember load
/// (facts and power up to the vessel cap come back) and a Clean load (nothing comes back). [DRAFT - Claude]
///   godot --headless --path . --fixed-fps 60 -- --new-game --save-bot[=REPORT.json]
/// Exit code 0 when every check passed and no C# exception or script error was logged, 1 otherwise.
/// </summary>
public sealed class SaveBot
{
    public static SaveBot Active;
    public string ReportPath = "";
    public readonly List<string> Passed = new(), Failed = new(), Errors = new(), Lines = new();
    public bool Done;
    float _t, _stepT, _cardT;
    int _step;
    string _phase = "start";
    // what each check compares against
    Vector3 _savedAt;
    float _savedXp, _xpBefore;
    int _clock0, _loads0;
    long _mark;

    public static void Boot()
    {
        foreach (var a in OS.GetCmdlineUserArgs())
            if (a == "--save-bot" || a.StartsWith("--save-bot="))
                Active ??= new SaveBot { ReportPath = a.StartsWith("--save-bot=") ? a["--save-bot=".Length..] : "" };
        if (Active == null) return;
        try { OS.AddLogger(new SaveBotLogger()); } catch (Exception e) { GD.Print("[save-bot] no log hook: " + e.Message); }
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Active?.Error("unhandled: " + e.ExceptionObject);
        GD.Print("[save-bot] on");
    }

    public void Error(string msg)
    {
        if (CrashBot.IgnoredError(msg)) return;
        lock (Errors) if (Errors.Count < 200) Errors.Add($"{_t:0.0}s [{_phase}] {msg}");
    }
    void Note(string s) { Lines.Add($"{_t:0.0}s {s}"); GD.Print("[save-bot] " + s); }
    void Check(bool ok, string what, string detail)
    {
        (ok ? Passed : Failed).Add($"{what} :: {detail}");
        GD.Print($"[save-bot] {(ok ? "PASS" : "FAIL")} {what} :: {detail}");
    }
    void Next(string phase) { _phase = phase; _step = 0; _stepT = 0f; Note("-> " + phase); }

    public void Tick(SceneTree tree, float dt)
    {
        if (Done) return;
        _t += dt; _stepT += dt;
        if (_t > Constants.SaveBotTimeLimit) { Check(false, "the bot finished in time", $"stuck in {_phase} step {_step}"); Finish(tree); return; }
        var c = Campaign.Instance;
        var p = DevTools.FindPlayer(tree);
        if (c == null || !GodotObject.IsInstanceValid(c) || p == null || !GodotObject.IsInstanceValid(p) || tree.Paused) return;
        // cards and cutscenes in the way: take the first answer, skip the scene
        if (c.Ui != null && c.Ui.CardOpen && _phase != "boss") { if ((_cardT += dt) > 0.3f) { c.Ui.Choice = 0; _cardT = 0f; } return; }
        if (Cutscene.Instance != null && GodotObject.IsInstanceValid(Cutscene.Instance) && Cutscene.Instance.Playing) { Cutscene.Instance.DebugSkip(); return; }
        switch (_phase)
        {
            case "start":
                if (_stepT < Constants.SaveBotSettle || c.Chapter.Length == 0) return;
                p.CutsceneLock = false;
                Next("manual");
                return;

            case "manual":
            {   // a manual save carries the sheet and the spot
                p.CutsceneLock = false;
                Remiris.Skills.SoulProgress.Restore(Vessel.XpFor(4) + 30f);
                p.GlobalPosition += new Vector3(1.5f, 0f, 0f);
                _savedAt = p.GlobalPosition; _savedXp = Remiris.Skills.SoulProgress.Xp; _mark = Knowledge.Mark;
                string why = SaveSystem.SaveHere("slot1");
                var s = SaveSystem.Read("slot1");
                Check(why == "" && s != null && s.Exact && s.Character.Length > 0 && s.Phase == "campaign",
                    "manual save writes the sheet and the spot", $"why='{why}' exact={s?.Exact} sheet={s?.Character.Length} at={s?.Checkpoint}");
                // mid-fight: the moment before the fight is written
                c.DebugFighting(true);
                p.GlobalPosition += new Vector3(5f, 0f, 0f);
                string whyF = SaveSystem.SaveHere("slot2");
                var f = SaveSystem.Read("slot2");
                c.DebugFighting(false);
                Check(whyF == "" && f?.Kind == "safe" && SaveSystem.LastNote == SaveRules.SafeMoment && new Vector3(f.X, f.Y, f.Z).DistanceTo(_savedAt) < 0.5f,
                    "a save asked for mid-fight writes the moment before the fight", $"why='{whyF}' kind={f?.Kind} note='{SaveSystem.LastNote}' at=({f?.X:0.0},{f?.Z:0.0})");
                p.GlobalPosition = _savedAt;
                string q = SaveSystem.QuickSave();
                Check(q == "" && SaveSystem.Read(SaveSystem.Quick)?.Kind == "quick", "quick save writes its own slot", $"why='{q}'");
                // waiting moves the clock forward only
                PassTime.Who = p;
                _clock0 = Remiris.World.CityClock.Minutes;
                string w = PassTime.Hours(3);
                int m3 = Remiris.World.CityClock.Minutes;
                string w2 = PassTime.UntilHour(6f);
                Check(w == "" && w2 == "" && m3 == _clock0 + 180 && Remiris.World.CityClock.Minutes > m3 && Math.Abs(Remiris.World.CityClock.Hour - 6f) < 0.02f,
                    "waiting moves the city clock forward (3 hours, then until dawn)", $"why='{w}'/'{w2}' {_clock0} -> {m3} -> {Remiris.World.CityClock.Minutes}");
                c.DebugFighting(true);
                bool refused = PassTime.Hours(1) != "";
                c.DebugFighting(false);
                Check(refused, "no waiting in a fight", "");
                // the reload: a real scene change
                Remiris.Skills.SoulProgress.Restore(_savedXp + 500f);
                p.Inventory?.Clear();
                _loads0 = Remiris.Levels.PlazaBoot.Loads;
                SaveSystem.Load("slot1", tree);
                Next("loaded");
                return;
            }

            case "loaded":
                if (_stepT < 1f || Remiris.Levels.PlazaBoot.Loads == _loads0) return;
                if (c.PlacesRestored == 0 && _stepT < 20f) return;
                Check(c.PlacesRestored >= 1 && p.GlobalPosition.DistanceTo(_savedAt) < 2f && Mathf.IsEqualApprox(Remiris.Skills.SoulProgress.Xp, _savedXp),
                    "the reload puts the player back on the spot with the save's Soul XP", $"placed={c.PlacesRestored} dist={p.GlobalPosition.DistanceTo(_savedAt):0.00} xp={Remiris.Skills.SoulProgress.Xp} want {_savedXp}");
                Next("boss");
                return;

            case "boss":
                switch (_step)
                {
                    case 0:
                        if (_stepT < Constants.SaveBotSettle) return;
                        p.CutsceneLock = false;
                        Remiris.Skills.SoulProgress.Restore(Vessel.XpFor(5) + 50f);
                        _xpBefore = Remiris.Skills.SoulProgress.Xp;
                        Campaign.DebugRetreatPick = 1; Campaign.DebugWalkBack = true;
                        _ = c.DebugBossFight("bot_boss");
                        _step = 1; _stepT = 0f; return;
                    case 1 or 2:   // two defeats
                        if (_stepT < 0.5f || p.Health.IsDead) return;
                        if (_step == 2 && _stepT < Constants.DefeatRestartSeconds + 1.5f) return;
                        p.Health.Damage(1e6f);
                        _step++; _stepT = 0f; return;
                    case 3:
                        if (c.Retreats == 0 && _stepT < 15f) return;
                        int statue = WorldState.GetInt(Campaign.StatueKey + "bot_boss");
                        Check(c.Retreats == 1 && statue > 0 && Mathf.IsEqualApprox(Remiris.Skills.SoulProgress.Xp, _xpBefore - statue) && c.DoorSaves > 0,
                            "a boss writes a door save; two defeats offer Retreat, which leaves XP in the statue", $"retreats={c.Retreats} statue={statue} xp={Remiris.Skills.SoulProgress.Xp} doors={c.DoorSaves}");
                        _step = 4; _stepT = 0f; return;
                    case 4:
                        foreach (var e in c.Enemies.Where(GodotObject.IsInstanceValid)) if (!e.Health.IsDead) e.Health.Damage(1e6f);
                        if (WorldState.GetInt(Campaign.StatueKey + "bot_boss") > 0 && _stepT < 10f) return;
                        Check(WorldState.GetInt(Campaign.StatueKey + "bot_boss") == 0 && Mathf.IsEqualApprox(Remiris.Skills.SoulProgress.Xp, _xpBefore),
                            "the boss falls and the statue gives the XP back", $"xp={Remiris.Skills.SoulProgress.Xp} want {_xpBefore}");
                        Campaign.DebugRetreatPick = -1; Campaign.DebugWalkBack = false;
                        Next("remember");
                        return;
                }
                return;

            case "remember":
                if (_stepT < 1f) return;
                // this life learned a fact and reached the end of Chapter 1, and grew far past the save
                StoryFlags.Set("labyrinth.pyre.known");
                Knowledge.Learn(StoryChapters.FlagRemember);
                Remiris.Skills.SoulProgress.Restore(Vessel.XpFor(30));
                _loads0 = Remiris.Levels.PlazaBoot.Loads;
                SaveSystem.Load("slot1", tree, remember: true);
                Next("remembered");
                return;

            case "remembered":
                if (_stepT < 1f || Remiris.Levels.PlazaBoot.Loads == _loads0) return;
                {
                    int lvl = Remiris.Skills.SoulProgress.Level, cap = Vessel.Cap(Remiris.Skills.SoulProgress.LevelFor?.Invoke(_savedXp) ?? 4, WorldState.GetInt("act") is > 0 and var a ? a.ToString() : "prologue");
                    Check(StoryFlags.Has(KnowledgeLedger.Prefix + "pyre_cellars") && !StoryFlags.Has("labyrinth.pyre.known") && lvl == cap && Vessel.Echo > 0f,
                        "Remember brings back what was learned and power up to the vessel cap (the rest is Echo)", $"knows={StoryFlags.Has(KnowledgeLedger.Prefix + "pyre_cellars")} lvl={lvl} cap={cap} echo={Vessel.Echo:0}");
                }
                Next("clean");
                return;

            case "clean":
                if (_stepT < 1f) return;
                StoryFlags.Set("know.save_bot.branch");
                Remiris.Skills.SoulProgress.Restore(Vessel.XpFor(30));
                _loads0 = Remiris.Levels.PlazaBoot.Loads;
                SaveSystem.Load("slot1", tree, remember: false);
                Next("cleaned");
                return;

            case "cleaned":
                if (_stepT < 1f || Remiris.Levels.PlazaBoot.Loads == _loads0) return;
                Check(!StoryFlags.Has("know.save_bot.branch") && !Knowledge.Knows("know.save_bot.branch") && Mathf.IsEqualApprox(Remiris.Skills.SoulProgress.Xp, _savedXp) && Vessel.Echo == 0f,
                    "Clean load brings nothing back (the branch's fact is trimmed)", $"flag={StoryFlags.Has("know.save_bot.branch")} ledger={Knowledge.Knows("know.save_bot.branch")} xp={Remiris.Skills.SoulProgress.Xp} want {_savedXp} echo={Vessel.Echo}");
                Finish(tree);
                return;
        }
    }

    public void Finish(SceneTree tree)
    {
        if (Done) return;
        Done = true;
        bool ok = Failed.Count == 0 && Errors.Count == 0;
        Note($"done after {_t:0} s: {Passed.Count} passed, {Failed.Count} failed, {Errors.Count} errors");
        lock (Errors) foreach (var e in Errors.Take(40)) GD.Print("[save-bot] ERROR " + e.Replace("\n", " | "));
        if (ReportPath != "")
        {
            var json = JsonSerializer.Serialize(new { passed = ok, seconds = _t, checks_passed = Passed, checks_failed = Failed, errors = Errors, lines = Lines }, new JsonSerializerOptions { WriteIndented = true });
            try { System.IO.File.WriteAllText(ReportPath, json); } catch (Exception e) { GD.PrintErr("[save-bot] report: " + e.Message); }
        }
        GD.Print($"[save-bot] RESULT: {(ok ? "PASS" : "FAIL")}");
        tree.Quit(ok ? 0 : 1);
    }
}

/// <summary>Engine errors and C# exceptions while the save bot runs.</summary>
public partial class SaveBotLogger : Logger
{
    public override void _LogError(string function, string file, int line, string code, string rationale, bool editorNotify, int errorType, Godot.Collections.Array<ScriptBacktrace> scriptBacktraces)
    {
        if (errorType == (int)ErrorType.Warning) return;
        string msg = (rationale.Length > 0 ? rationale : code) + " @ " + System.IO.Path.GetFileName(file) + ":" + line + " " + function;
        SaveBot.Active?.Error(msg);
    }
    public override void _LogMessage(string message, bool error) { if (error) SaveBot.Active?.Error(message.TrimEnd()); }
}
