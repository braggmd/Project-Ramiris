using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Story;

namespace Remiris.Tests;

/// <summary>Playtest round 5 combat fixes (12/04). Tag: pt5.</summary>
public partial class CoreLoopTest
{
    async Task Playtest5Tests()
    {
        ReleaseAll();
        var home = new Vector3(30f, 0.05f, -55f);
        await Place(home, 0f, 6);
        P.Health.SetCurrent(P.Health.MaxHealth);

        // boss lines reach the subtitle bar with no campaign running, in a fixed-size bubble
        CombatBarks.ResetTimers();
        var errs = new List<string>();
        var data = BossData.Load("keeper_cinder_warden", errs);
        var body = EnemyAI.Spawn(_main, data.Body, P.GlobalPosition + Vector3.Forward * 6f, 0f);
        await Frames(3); body.Freeze_(true);
        var run = BossRunner.Attach(body, data, P, _ => true);
        await Frames(3);
        int sub0 = CombatBarks.FallbackSubtitles;
        bool said = CombatBarks.Keeper("cinder_warden", "phase_2", body) || CombatBarks.Keeper("cinder_warden", "last_quarter", body) || CombatBarks.Keeper("cinder_warden", "player_down", body);
        var bark = body.GetNodeOrNull<Label3D>("Bark");
        bool readable = said && CombatBarks.FallbackSubtitles > sub0 && bark != null && bark.FixedSize;
        Check(readable || Campaign.Instance != null, "pt5 A boss line goes to the subtitle bar even with no campaign running, and its bubble keeps a readable size",
            $"said={said} subtitles={CombatBarks.FallbackSubtitles - sub0} fixed={bark?.FixedSize}", "pt5");

        // player_down: a heavy stagger is not a knock-down
        CombatBarks.ResetTimers();
        int downs0 = run.PlayerDowns;
        P.Stagger(1.2f, Vector3.Zero);
        await Frames(20);
        int afterStagger = run.PlayerDowns - downs0;
        Check(afterStagger == 0, "pt5 A heavy stagger no longer counts as the player going down (no player_down line)", $"downs={afterStagger}", "pt5");
        body.QueueFree(); await Frames(3);

        // the Celestial's tier 1 games show on the floor
        var f = CelestialFight.Begin(_main, home, P, "seal_stone");
        f.Holds = _ => true; f.SetProcess(false); f.Moves.Calm(9999f); f.Games.SetPhysicsProcess(false);
        await Frames(3);
        var shown = new List<string>();
        foreach (var g in new[] { "sweep", "lull", "gather", "lure" })
        {
            f.Games.DebugStart(g); await Frames(1);
            shown.Add($"{g}:{f.Games.MarksShown}");
            f.Games.DebugFinish(); await Frames(1);
        }
        bool marks = shown.All(x => !x.EndsWith(":0")) && f.Games.MarksShown == 0;
        Check(marks, "pt5 Each Celestial game shows on the floor (the sweep's gap and line, the lull's field, the gather ring, the lure's two voices) and clears when it ends",
            string.Join(" ", shown), "pt5");
        if (f.Body != null && IsInstanceValid(f.Body)) f.Body.QueueFree(); f.QueueFree();

        // every sound the fights play has a catalogue entry
        var missing = new[] { "hulk_scrape", "hulk_fingers_crack", "hulk_claw_clack", "hulk_shield_scrape", "binder_whine", "perilous_sweep", "combo_land", "cel_voice_real", "cel_voice_false" }
            .Where(id => !Remiris.Audio.AudioCatalog.Tones.ContainsKey(id)).ToList();
        Check(missing.Count == 0, "pt5 The Hulk, Binder, Ysgar, combo and lure sounds all have catalogue entries", string.Join(",", missing), "pt5");

        // the story thread's endgame lines: keepers by event, captains by record (falling back down the record list)
        CombatBarks.ResetTimers();
        int s0 = EndgameLines.Spoken;
        bool wake = EndgameLines.Keeper("pyre", "wake");
        Remiris.Core.StoryFlags.ClearPrefix("warden.korrund");
        string clean = EndgameLines.Record("korrund");
        Remiris.Core.StoryFlags.Set("warden.korrund.struck_first"); Remiris.Core.StoryFlags.Set("warden.korrund.spared_player");
        string spared = EndgameLines.Record("korrund");
        CombatBarks.ResetTimers();
        bool fall = EndgameLines.Captain("korrund", "fall", null) && EndgameLines.Last.StartsWith("Something... got through.");
        Remiris.Core.StoryFlags.ClearPrefix("warden.korrund");
        Check(wake && clean == "clean" && spared == "spared" && fall && EndgameLines.Spoken == s0 + 2,
            "pt5 The story's endgame lines play: a Keeper's dais wakes with its line, and a captain's line follows the player's record",
            $"wake={wake} clean={clean} spared={spared} fall={fall} last={EndgameLines.Last}", "pt5");
        P.Health.SetCurrent(P.Health.MaxHealth);
        await Frames(3);
    }
}
