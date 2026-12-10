using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Debugging;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Tests;

/// <summary>v9 M0: cutscene player, dev tools for people and AI agents, story overrides and lint, trial reach. Tag: devtools.</summary>
public partial class CoreLoopTest
{
    async Task DevToolsTests()
    {
        ReleaseAll();
        var root = GetTree().CurrentScene;

        // ---- data files: every shipped cutscene and override file is clean, and the checker catches bad ones
        var problems = DevTools.ValidateData();
        Check(problems.Count == 0 && Cutscene.Ids().Contains("festival_speech"),
            "devtools every shipped cutscene and story file passes the data check",
            $"problems={problems.Count} first={string.Join(" | ", problems.Take(8))} cutscenes={string.Join(",", Cutscene.Ids())}", "devtools");
        var bad = new List<string>();
        Cutscene.Parse("x", "{ \"id\": \"y\", \"anchor\": \"moon\", \"actors\": [ { \"id\": \"a\", \"kind\": \"dragon\" }, { \"id\": \"a\" } ], \"shots\": [ { \"seconds\": 99, \"look_actor\": \"nobody\", \"sound\": \"no_such_sound\", \"line\": \"A combo!\" } ] }", bad);
        var broken = new List<string>();
        Cutscene.Parse("z", "{ not json", broken);
        Check(bad.Count >= 8 && broken.Count == 1,
            "devtools the cutscene checker names each mistake in a bad file (wrong id, anchor, kind, duplicate actor, length, camera, look target, sound, combo)",
            $"problems={bad.Count} broken={broken.Count}: {string.Join(" | ", bad.Take(3))}", "devtools");

        // ---- the Festival speech plays shot by shot, shows its lines, locks the player and hands the camera back
        var camBefore = GetViewport().GetCamera3D();
        var task = Cutscene.Play(root, P, "festival_speech");
        await Frames(3);
        var cs = Cutscene.Instance;
        bool started = cs != null && cs.Playing && P.CutsceneLock && GetViewport().GetCamera3D() != camBefore && cs.ActorBodies >= 40;
        int bodies = cs?.ActorBodies ?? 0;
        float scale = (float)Engine.TimeScale;
        Engine.TimeScale = 8f;
        var done = await task;
        Engine.TimeScale = scale;
        await Frames(2);
        bool ended = !P.CutsceneLock && GetViewport().GetCamera3D() == camBefore && Cutscene.Instance == null;
        Check(started && ended && done != null && !done.Skipped && done.ShotsPlayed == 7 && done.LinesShown == 5 && done.AnswersShown == 3,
            "devtools the Festival speech cutscene runs all 7 shots with its 5 lines and 3 crowd answers, locks the player, then gives the camera back",
            $"started={started} ended={ended} shots={done?.ShotsPlayed} lines={done?.LinesShown} answers={done?.AnswersShown} bodies={bodies}", "devtools");

        // ---- holding skip ends it early and still restores everything
        task = Cutscene.Play(root, P, "festival_speech");
        await Frames(4);
        Cutscene.Instance?.DebugSkip();
        var skipped = await task;
        await Frames(2);
        Check(skipped != null && skipped.Skipped && skipped.ShotIndex == 0 && !P.CutsceneLock && GetViewport().GetCamera3D() == camBefore,
            "devtools a cutscene can be skipped and the player gets control and camera back",
            $"skipped={skipped?.Skipped} shot={skipped?.ShotIndex} lock={P.CutsceneLock}", "devtools");

        // ---- state dump: one JSON object with the fields the guide promises
        StoryFlags.ClearPrefix("campaign.");
        QuestLog.Reset();
        var c = Campaign.Begin(root, P, "1.2");
        await Frames(6);
        const string dumpPath = "user://test_dev/state.json";
        bool wrote = DevTools.WriteState(GetTree(), dumpPath);
        string text = wrote ? FileAccess.GetFileAsString(dumpPath) : "{}";
        using (var doc = JsonDocument.Parse(text))
        {
            var r = doc.RootElement;
            bool shape = r.GetProperty("schema").GetInt32() == 1 && r.GetProperty("player").GetProperty("pos").GetArrayLength() == 3
                         && r.GetProperty("campaign").GetProperty("chapter").GetString() is { } ch && (ch == "1.2" || ch.StartsWith("quest:"))   // story lane 12/10: acts run from quest files (a full run's leftover scene flags can carry the route on past 1_06)
                         && r.GetProperty("flags").EnumerateArray().Any(f => f.GetString().StartsWith(Campaign.FlagChapter))
                         && r.TryGetProperty("tracks", out var tr) && tr.TryGetProperty("trials_done", out _)
                         && r.TryGetProperty("cutscene", out _) && r.TryGetProperty("lockdown", out _) && r.GetProperty("scene").GetString().Length > 0;
            Check(wrote && shape, "devtools the state dump writes the scene, player, campaign chapter, tracks and flags as JSON",
                $"wrote={wrote} bytes={text.Length} shape={shape} chapter={r.GetProperty("campaign").GetProperty("chapter").GetString()}", "devtools");
        }

        // ---- the campaign bot walks to an ending with no hands
        DevTools.Reset();
        DevTools.Bot = true;
        for (int i = 0; i < 6000 && IsInstanceValid(c) && !c.Finished; i++) { DevTools.Tick(GetTree(), Constants.DevBotStepSeconds); await Frames(2); }
        DevTools.Bot = false;
        bool botDone = c.Finished && c.Ending.Length > 0 && DevTools.BotSteps > 20;
        Check(botDone, "devtools the campaign bot (--campaign-bot) reaches an ending from Act 1 on its own",
            $"finished={c.Finished} ending={c.Ending} steps={DevTools.BotSteps}", "devtools");
        c.Shutdown();
        await Frames(3);
        DevTools.Reset();

        // ---- story overlay
        DevTools.SetOverlay(GetTree(), true);
        await Frames(2);
        string overlay = DevTools.OverlayText;
        DevTools.SetOverlay(GetTree(), false);
        await Frames(2);
        Check(overlay.Contains("priests") && overlay.Contains("flags") && overlay.Contains("pos ") && DevTools.OverlayText == "",
            "devtools the story overlay shows position, tracks and the newest flags, and turns off cleanly",
            $"chars={overlay.Length} off={DevTools.OverlayText == ""}", "devtools");

        // ---- story text can be replaced from a file, bad keys are reported, and the export round-trips
        string before = StoryDraft.Get("1.2.intro").Body;
        var errs = StoryDraft.ApplyOverrides("{ \"cards\": { \"1.2.intro\": { \"body\": \"Luna's line.\" }, \"no.such.key\": { \"body\": \"x\" } }, \"barks\": { \"kessel\": [\"one\", \"two\"], \"varn\": [\"only one\"] } }", "test");
        bool replaced = StoryDraft.Get("1.2.intro").Body == "Luna's line." && StoryDraft.Get("1.2.intro").Title == "Threads of Power" && StoryDraft.Bark("kessel").Item2 == "two";
        string export = StoryDraft.ExportJson();
        StoryDraft.ClearOverrides();
        var again = StoryDraft.ApplyOverrides(export, "export");
        bool round = again.Count == 0 && StoryDraft.Get("1.2.intro").Body == "Luna's line." && StoryDraft.OverrideCount >= StoryDraft.Keys.Count();
        StoryDraft.ClearOverrides();
        Check(replaced && errs.Count == 2 && round && StoryDraft.Get("1.2.intro").Body == before,
            "devtools story text can be replaced from data/story/overrides.json without a rebuild; unknown keys are reported; the export loads back",
            $"replaced={replaced} errors={errs.Count} roundtrip={round} overrides={StoryDraft.OverrideCount}", "devtools");

        // ---- writing-rule lint
        var lint = new List<string>();
        StoryLint.Line(lint, "a", "A three-hit combo.");
        StoryLint.Line(lint, "b", "It is a door, not a wall.");
        StoryLint.Line(lint, "c", "Hunt, climb, gather.");
        StoryLint.Line(lint, "d", "Brin hands you a tunic and rolls the sleeves herself.");
        var shipped = StoryLint.Check();
        Check(lint.Count == 3 && shipped.Count == 0,
            "devtools the story lint catches combo, \"X, not Y\" and a list of three, and the shipped text is clean",
            $"caught={lint.Count} shipped={shipped.Count} first={(shipped.Count > 0 ? shipped[0] : "none")}", "devtools");

        // ---- every King's Trial course fits inside the modelled jump
        var worst = new List<string>();
        int links = 0, wallLinks = 0; bool allOk = true;
        for (int i = 0; i < StoryDraft.Trials.Length; i++)
        {
            var a = Arena.Trial(root, i);
            foreach (var l in TrialReach.Check(a.Steps))
            {
                links++;
                if (l.How == "wall-run" || l.How == "sprint + extra jump") wallLinks++;
                if (!l.Ok) { allOk = false; worst.Add($"trial {i} {l.From}->{l.To} gap {l.Gap:0.0} rise {l.Rise:0.0} reach {l.Reach:0.0} ({l.How})"); }
            }
        }
        var impossible = TrialReach.Check(new[] { new TrialReach.Step("A", Vector3.Zero, new Vector2(3, 3), false), new TrialReach.Step("B", new Vector3(0, 0, -40), new Vector2(3, 3), false), new TrialReach.Step("C", new Vector3(0, 5, -44), new Vector2(3, 3), false) });
        Check(allOk && links == 7 * 7 && wallLinks >= 7 && impossible.All(l => !l.Ok) && TrialReach.Apex > 2f && TrialReach.Apex < 2.6f,
            "devtools every gap on all seven King's Trial courses is inside the adult's modelled jump, and a 40 m gap or a 5 m step fails the check",
            $"links={links} hard={wallLinks} apex={TrialReach.Apex:0.00} m ok={allOk} {string.Join("; ", worst.Take(2))}", "devtools");
    }
}
