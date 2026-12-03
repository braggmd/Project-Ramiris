using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Tests;

/// <summary>v9 combat voice: foe barks and Keeper fight lines on combat events. Tag: barks.</summary>
public partial class CoreLoopTest
{
    async Task BarkTests()
    {
        ReleaseAll();
        double clock = 1000.0;
        CombatBarks.Clock = () => clock;
        CombatBarks.ResetTimers();
        var spot = new Vector3(-80f, 0.05f, 60f);
        await Place(spot, 0f, 8);
        P.CombatOverride = () => true;

        var errs = new System.Collections.Generic.List<string>();
        bool intros = new[] { "cinder_warden", "rime_bride", "linesman", "drowned_mercy", "bellwright", "last_listener", "kings_shadow" }
            .All(k => Dialogue.Load("bf_" + k + "_intro", errs) != null && CombatBarks.HasKeeper(k, "finished") && (k == "last_listener" || CombatBarks.HasKeeper(k, "parried")));
        bool data = CombatBarks.KeeperCount == 7 && CombatBarks.HasFoe("cult_soldier", "player_parry") && CombatBarks.HasFoe("cult_adept", "foe_broken") && errs.Count == 0;
        Check(intros && data, "barks the story thread's foe barks, the seven Keepers' fight lines and their intros all load",
            $"intros={intros} data={data} keepers={CombatBarks.KeeperCount} errs={string.Join(";", errs)}", "barks");

        // ---- a parried cultist speaks; nobody else talks over it; each speaker waits its gap
        var a = EnemyAI.Spawn(_main, "cultist", spot + new Vector3(0f, 0.05f, -1.5f), 0f);
        var b = EnemyAI.Spawn(_main, "cultist", spot + new Vector3(1.5f, 0.05f, -1.5f), 0f);
        var t = EnemyAI.Spawn(_main, "thrall", spot + new Vector3(-1.5f, 0.05f, -1.5f), 0f);
        await Frames(3);
        a.Target = P;
        int n0 = CombatBarks.Played;
        a.ForceMoveId = "slash"; a.Enter(AiState.Windup); await Frame();
        P.DebugGuard(true, true); P.TakeHit(10f, Vector3.Zero, a);
        bool spoke = CombatBarks.Played == n0 + 1 && CombatBarks.LastEvent == "player_parry" && CombatBarks.LastSpeaker == "foe:" + a.GetInstanceId()
                     && a.GetNodeOrNull<Label3D>("Bark") != null;
        bool noOverlap = !CombatBarks.Foe(b, "foe_broken");
        clock += Constants.BarkShowSeconds + 0.1;   // the line has ended, but this speaker's 4 s gap has not
        bool sameTooSoon = !CombatBarks.Foe(a, "foe_broken");
        bool otherNow = CombatBarks.Foe(b, "foe_broken");
        clock += Constants.BarkShowSeconds + 0.1;
        bool sameLater = CombatBarks.Foe(a, "foe_broken");
        clock += Constants.BarkSpeakerGap + 1;
        bool thrallMute = !CombatBarks.Foe(t, "player_parry");
        Check(spoke && noOverlap && otherNow && sameTooSoon && sameLater && thrallMute,
            "barks a parried cultist speaks a line over its head; nobody talks over it; each speaker waits 4 s; thralls have no lines",
            $"spoke={spoke} ({CombatBarks.LastLine}) noOverlap={noOverlap} other={otherNow} tooSoon={sameTooSoon} later={sameLater} thrall={thrallMute}", "barks");

        // ---- breaks and crushes speak through the real combat code; the last cut of a chain too
        clock += 10;
        a.AddPosture(a.PostureMax * 2f, P);
        bool brokeLine = CombatBarks.LastEvent == "foe_broken" && CombatBarks.LastSpeaker == "foe:" + a.GetInstanceId();
        clock += 10;
        EnemyAI.BrokenDamageMult(a, true);
        bool crushLine = CombatBarks.LastEvent == "crushing_blow";
        Check(brokeLine && crushLine, "barks a posture break and a crushing blow make the foe speak", $"broken={brokeLine} crush={crushLine} last={CombatBarks.LastEvent}", "barks");
        a.QueueFree(); b.QueueFree(); t.QueueFree();

        // ---- the Cinder Warden: its lines follow the ward stages, a parry and its break
        clock += 10;
        var cerrs = new System.Collections.Generic.List<string>();
        var cinder = BossData.Load("keeper_cinder_warden", cerrs);
        var w = EnemyAI.Spawn(_main, cinder.Body, spot + new Vector3(0f, 0.05f, -8f), 0f);
        await Frames(3);
        w.Freeze_(true);
        var run = BossRunner.Attach(w, cinder, P, _ => true);
        await Frames(3);
        run.Moves.ForceStage(1);
        await Frames(2);
        bool phase2 = CombatBarks.LastSpeaker == "keeper:cinder_warden" && CombatBarks.LastEvent == "phase_2" && CombatBarks.LastLine.Contains("steel");
        clock += 2;   // inside the Keeper's 5 s gap
        bool gapHeld = !CombatBarks.Foe(w, "player_parry");
        clock += Constants.KeeperLineGap;
        bool parried = CombatBarks.Foe(w, "player_parry") && CombatBarks.LastEvent == "parried";
        Check(phase2 && gapHeld && parried, "barks the Cinder Warden talks on its ward stage (pointing at steel), waits 5 s between lines, and answers a parry with its own line",
            $"phase2={phase2} ({CombatBarks.LastLine}) gap={gapHeld} parried={parried}", "barks");
        w.QueueFree();
        Remiris.World.ElementWorld.Reset();

        CombatBarks.Clock = null;
        CombatBarks.ResetTimers();
        P.CombatOverride = null;
        ReleaseAll();
        await Frames(5);
    }
}
