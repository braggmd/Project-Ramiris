using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Story;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>The Celestial's tier 2 in the stopped sky and the sin storm on the land (combat 12/04). Tag: celsky.</summary>
public partial class CoreLoopTest
{
    async Task CelestialSkyTests()
    {
        ReleaseAll();
        ElementWorld.Reset();
        var home = new Vector3(30f, 0.05f, -55f);
        await Place(home + new Vector3(0f, 0f, 6f), 0f, 10);
        P.Health.SetCurrent(P.Health.MaxHealth);
        P.CombatOverride = () => true;
        var errs = new List<string>();
        var sky = BossData.Load("celestial_sky", errs);
        EnemyAI body = null; BossMoves mv = null;
        async Task Boss(BossData d)
        {
            if (body != null && IsInstanceValid(body)) body.QueueFree();
            await Frames(3);
            body = EnemyAI.Spawn(_main, d.Body, home, 0f);
            body.Health.MaxHealth = d.Health; body.Health.Heal(d.Health);
            await Frames(3);
            body.Freeze_(true);
            mv = BossRunner.Attach(body, d, P, _ => true).Moves;
            mv.Calm(999f);
            await Frames(3);
        }
        async Task Run(string id) { mv.DebugStart(id); for (int i = 0; i < 900 && mv.Now != BossMoves.Step.Idle; i++) { P.Health.SetCurrent(P.Health.MaxHealth); await Frame(); } await Frames(2); }
        async Task ToActive(string id) { mv.DebugStart(id); for (int i = 0; i < 300 && mv.Now == BossMoves.Step.Windup; i++) await Frame(); }

        await Boss(sky);
        var arena = mv.BuildArena(home, "tier2");
        bool loads = errs.Count == 0 && sky.Moves.Count == 5 && sky.Phases.Count == 3;
        body.Health.SetCurrent(body.Health.MaxHealth * 0.6f); await Frames(2);
        int s1 = mv.Stage;
        body.Health.SetCurrent(body.Health.MaxHealth * 0.3f); await Frames(2);
        int s2 = mv.Stage;
        Check(loads && s1 == 1 && s2 == 2, "celsky Tier 2 loads as a fight; its phases follow its health (0.66 adds the fold and the mirror flight, 0.33 the pull down)",
            $"errs={string.Join(";", errs)} stages={s1},{s2}", "celsky");
        body.Health.SetCurrent(body.Health.MaxHealth);

        // sky tear: standing still under it, a crack opens on you; three open in all
        await Place(home + new Vector3(0f, 0f, 10f), 0f, 2);
        await Run("sky_tear");
        Check(mv.TearsOpened == 3 && mv.TearHits >= 1, "celsky Sky tear: three cracks open one after another across the line to you; stay put and one opens on you",
            $"opened={mv.TearsOpened} hits={mv.TearHits}", "celsky");

        // the seven sins motes: a cast of a mote's own power cancels it; the rest land
        await ToActive("sin_orbs");
        mv.DebugCelCast(Polarity.Electrostatic); mv.DebugCelCast(Polarity.Aqua); mv.DebugCelCast(Polarity.Luminous);
        mv.DebugCelCast(Polarity.Electrostatic);   // a second Volt has no sloth mote left to cancel
        for (int i = 0; i < 400 && mv.Now != BossMoves.Step.Idle; i++) { P.Health.SetCurrent(P.Health.MaxHealth); await Frame(); }
        bool sins = mv.MotesCancelled == 3 && mv.MotesHit == 4 && mv.SinsAnswered.SetEquals(new[] { "sloth", "envy", "wrath" });
        Check(sins, "celsky Seven sins: seven motes, one per sin; a cast of its virtue's power cancels a mote (every power has a job), the others hit",
            $"cancelled={mv.MotesCancelled} hit={mv.MotesHit} answered={string.Join(",", mv.SinsAnswered)}", "celsky");

        // horizon fold: on a perch it can't crush you
        var perch = arena.Props.First(p => p.Kind == "perch").At;
        await Place(perch, 0f, 2);
        await Run("horizon_fold");
        int perched = mv.FoldPerched;
        await Place(home + new Vector3(0f, 0f, 6f), 0f, 2);
        await Run("horizon_fold");
        Check(perched == 1 && mv.FoldCrushes == 1, "celsky Horizon fold: land on a perch (stopped birds, a cloud) before it closes, or be crushed",
            $"perched={mv.FoldPerched} crushed={mv.FoldCrushes}", "celsky");

        // mirror flight: the copy strikes where you were a beat ago: standing still it finds you, moving it doesn't
        await Run("mirror_flight");
        int stillHits = mv.EchoHits;
        mv.DebugStart("mirror_flight");
        for (int i = 0; i < 900 && mv.Now != BossMoves.Step.Idle; i++) { P.GlobalPosition += new Vector3(Mathf.Sin(i * 0.05f) * 0.15f, 0f, 0.12f * Mathf.Sign(Mathf.Cos(i * 0.02f))); P.Health.SetCurrent(P.Health.MaxHealth); await Frame(); }
        int movingHits = mv.EchoHits - stillHits;
        Check(stillHits == 3 && movingHits == 0, "celsky Mirror flight: a copy strikes where you were a beat ago; keep moving and changing course and it never finds you",
            $"still={stillHits} moving={movingHits}", "celsky");

        // a perfect dodge steps through time; the hit that would drop you under 20% is undone once a phase
        await Place(home + new Vector3(0f, 0f, 10f), 0f, 2);
        mv.DebugStart("sky_tear");
        for (int i = 0; i < 300 && mv.Now == BossMoves.Step.Windup; i++) { if (mv.StepLeft < 0.1f) P.DebugIFrames(0.3f); await Frame(); }
        bool stepped = mv.StepThroughs == 1 && body.PostureBroken;
        for (int i = 0; i < 400 && mv.Now != BossMoves.Step.Idle; i++) await Frame();
        P.DebugIFrames(0f);
        P.Health.SetCurrent(P.Health.MaxHealth * 0.25f);
        P.Health.Damage(P.Health.MaxHealth * 0.1f, body);
        float afterUndo = P.Health.Current / P.Health.MaxHealth;
        P.Health.Damage(P.Health.MaxHealth * 0.1f, body);
        float afterSecond = P.Health.Current / P.Health.MaxHealth;
        Check(stepped && mv.Undone == 1 && afterUndo > 0.24f && afterSecond < 0.2f, "celsky Outside time: a perfect dodge stops the attack and leaves it open; once a phase, the hit that would take you under 20% rewinds",
            $"steps={mv.StepThroughs} broken={stepped} undone={mv.Undone} hp={afterUndo:0.00}->{afterSecond:0.00}", "celsky");
        P.Health.SetCurrent(P.Health.MaxHealth);

        // at no health it pulls you both down: it doesn't die, tier 2 ends
        StoryFlags.Clear("celestial.pulled_down");
        bool pullEv = false; mv.OnPullDown += () => pullEv = true;
        body.Health.Damage(body.Health.MaxHealth * 2f, P);
        Check(mv.PulledDown && pullEv && !body.Health.IsDead && StoryFlags.Has("celestial.pulled_down"), "celsky At no health it doesn't die: it pulls you both down onto the land and tier 2 ends",
            $"pulled={mv.PulledDown} dead={body.Health.IsDead}", "celsky");
        arena.QueueFree();

        // tier 3: the land opens the sin storm at half health; in the colour of your leaned virtue it hurts a third as much
        var land = BossData.Load("celestial_land", errs);
        await Boss(land);
        body.Health.SetCurrent(body.Health.MaxHealth * 0.45f); await Frames(2);
        bool stormOpen = mv.Stage == 1;
        mv.VirtueMeter = p => p == "volt" ? 30f : 5f;   // leans on Diligence (Volt), sector 2
        Vector3 SectorAt(int k) { float a = (k + 0.5f) * Mathf.Tau / 7f; return home + new Vector3(Mathf.Cos(a) * 6f, 0f, Mathf.Sin(a) * 6f); }
        await Place(SectorAt(2), 0f, 2);
        float hp0 = P.Health.Current;
        await ToActive("sin_storm"); float inVirtue = hp0 - P.Health.Current;
        for (int i = 0; i < 400 && mv.Now != BossMoves.Step.Idle; i++) await Frame();
        P.Health.SetCurrent(P.Health.MaxHealth);
        await Place(SectorAt(5), 0f, 2);
        hp0 = P.Health.Current;
        await ToActive("sin_storm"); float outVirtue = hp0 - P.Health.Current;
        for (int i = 0; i < 400 && mv.Now != BossMoves.Step.Idle; i++) await Frame();
        bool sector = mv.StormSector(SectorAt(2)) == 2;
        Check(stormOpen && sector && inVirtue > 0f && inVirtue < outVirtue * 0.5f, "celsky The land's sin storm opens at half health; standing in the colour of the virtue you lean on, it hurts a third as much",
            $"stage={mv.Stage} in={inVirtue:0.0} out={outVirtue:0.0} sector={sector}", "celsky");

        // the stalemate locks both bars at 15%
        P.Health.SetCurrent(P.Health.MaxHealth);
        body.Health.SetCurrent(body.Health.MaxHealth * 0.16f);
        body.Health.Damage(body.Health.MaxHealth * 0.05f, P);
        await Frames(3);
        P.Health.Damage(P.Health.MaxHealth * 2f, body);
        Check(mv.Withdrawn && !P.Health.IsDead && P.Health.Current >= P.Health.MaxHealth * 0.149f, "celsky At the stalemate both bars lock: it stops at 15% and so does the player",
            $"withdrawn={mv.Withdrawn} player={P.Health.Current / P.Health.MaxHealth:0.00}", "celsky");
        body.QueueFree();
        P.Health.SetCurrent(P.Health.MaxHealth);
        P.CombatOverride = null;
        await Frames(2);
    }
}
