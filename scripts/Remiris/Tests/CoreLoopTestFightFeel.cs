using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Items;
using Remiris.Shared;

namespace Remiris.Tests;

/// <summary>Combat feel probe (12/16, "fights feel responsive and readable"): a headless measure of what the hands and
/// eyes get in a first-two-hours fight, played through the real input actions. It prints a table ([fight-feel] lines) and
/// checks the floors: press-to-blade time, which presses are kept, where a dodge gets out of a swing, the swing's pull
/// onto a foe in front, foe tell lead against a reaction, the signal for a strike from out of view, and whether fodder
/// reels when hit. Tag: fightfeel.</summary>
public partial class CoreLoopTest
{
    static void FeelLine(string s) => GD.Print("[fight-feel] " + s);

    async Task<EnemyAI> FeelFoe(string kind, Vector3 offset, bool frozen = true)
    {
        var (def, tag) = Remiris.Story.EncounterStage.BodyFor(kind);
        var foe = EnemyAI.Spawn(_main, def, P.GlobalPosition + offset, Mathf.Pi, null, tag);
        await Frames(3);
        foe.Freeze_(frozen);
        return foe;
    }

    async Task FeelReset(float yaw = 0f)
    {
        ReleaseAll();
        await WaitPhase(CombatPhase.Idle, 240);
        await Place(new Vector3(70f, 0.05f, 70f), yaw, 12);
        P.Stamina.Refill();
        await Frames(40);   // past the string window, so the next press opens a string
    }

    /// <summary>Frames from the press to the first frame the swing moves, and to the first frame the blade can hit.</summary>
    async Task<(int motion, int active)> PressToBlade(string action, int holdFrames)
    {
        int swings0 = P.Combat.SwingsStarted, motion = -1, active = -1;
        Input.ActionPress(action);
        for (int f = 1; f <= 90; f++)
        {
            await Frame();
            if (f == holdFrames) Input.ActionRelease(action);
            if (motion < 0 && (P.Combat.SwingsStarted > swings0 || P.Combat.LightCharging || P.Combat.Phase != CombatPhase.Idle)) motion = f;
            if (P.Combat.SwingsStarted > swings0 && P.Combat.Phase == CombatPhase.Active) { active = f; break; }
        }
        Input.ActionRelease(action);
        return (motion, active);
    }

    async Task FightFeelTests()
    {
        const string tag = "fightfeel";
        ReleaseAll();
        bool wasChild = P.ChildMode, wasGod = P.Health.GodMode;
        P.SetChildMode(false);
        P.Lock.Release("fightfeel");
        var oldOverride = P.CombatOverride;
        P.CombatOverride = () => true;
        EquipLeft(ItemDatabase.StreetCleaver);
        await FeelReset();
        string hand = Remiris.Core.InputActions.HandLeft;

        // ---------------------------------------------------------------- 1. press to blade
        float windup = Constants.AttackCooldown * Remiris.Combat.StanceProfiles.WindupFraction * P.Combat.SwingTimeMult;
        int windupFrames = Mathf.CeilToInt(windup * 60f);
        var lat = new List<string>();
        int worstExtra = 0, tap8Active = 0;
        foreach (int hold in new[] { 1, 3, 5, 8 })
        {
            await FeelReset();
            var (motion, active) = await PressToBlade(hand, hold);
            lat.Add($"hold{hold}f: moves@{motion} blade@{active}");
            if (hold <= 8) worstExtra = Mathf.Max(worstExtra, active - windupFrames);
            if (hold == 8) tap8Active = active;
            await WaitPhase(CombatPhase.Idle, 240);
        }
        FeelLine($"press-to-blade cleaver windup={windupFrames}f :: {string.Join(" | ", lat)}");
        foreach (var (id, name) in new[] { (ItemDatabase.GuardFlechette, "flechette"), (ItemDatabase.ShadowNeedle, "needle") })
        {   // the other one-hand families share the floor
            EquipLeft(id);
            await FeelReset();
            int wf = Mathf.CeilToInt(Constants.AttackCooldown * Remiris.Combat.StanceProfiles.WindupFraction * P.Combat.SwingTimeMult * Remiris.Combat.WeaponEfficiency.TimeMult(P.Combat.Efficiency) * 60f);
            var (_, a1) = await PressToBlade(hand, 1);
            await FeelReset();
            var (_, a5) = await PressToBlade(hand, 5);
            lat.Add($"{name}: windup={wf}f tap1@{a1} tap5@{a5}");
            FeelLine($"press-to-blade {name} windup={wf}f tap1f blade@{a1} tap5f blade@{a5} credit={P.Combat.LastTapCredit:0.000}s");
            if (a5 > 0) worstExtra = Mathf.Max(worstExtra, a5 - Mathf.Max(wf, 5));
            await WaitPhase(CombatPhase.Idle, 240);
        }
        EquipLeft(ItemDatabase.StreetCleaver);
        await FeelReset();
        Check(worstExtra <= Constants.FeelTapSlackFrames && tap8Active > 0,
            "fightfeel a tapped light swings from the PRESS: the blade is out one wind-up after the finger goes down, however long the tap (the hold before the release counts toward the wind-up)",
            $"windup={windupFrames}f {string.Join(" | ", lat)} worst extra={worstExtra}f (max {Constants.FeelTapSlackFrames})", tag);

        // ---------------------------------------------------------------- 2. which presses are kept (a second tap at each point of a swing)
        await FeelReset();
        int total = Mathf.CeilToInt(P.Combat.Profile.SwingDuration * P.Combat.SwingTimeMult * 60f);
        var kept = new List<int>(); var dropped = new List<int>();
        for (int at = 2; at <= total; at += 2)
        {
            await FeelReset();
            int s0 = P.Combat.SwingsStarted;
            await Tap(hand, 2);
            await Frames(Mathf.Max(0, at - 3));
            await Tap(hand, 2);
            await Frames(total + 20);
            if (P.Combat.SwingsStarted - s0 >= 2) kept.Add(at); else dropped.Add(at);
            await WaitPhase(CombatPhase.Idle, 240);
        }
        FeelLine($"second press kept at frames [{string.Join(",", kept)}] dropped at [{string.Join(",", dropped)}] of a {total}f swing");
        Check(dropped.Count(f => f >= Constants.FeelBufferFromFrame) == 0,
            "fightfeel a second press anywhere from the blade's first hit frame to the end of the swing is kept and swings the next step (mashing never loses a press)",
            $"kept=[{string.Join(",", kept)}] dropped=[{string.Join(",", dropped)}] swing={total}f keepFrom={Constants.FeelBufferFromFrame}f", tag);

        // ---------------------------------------------------------------- 3. where a dodge gets out of a swing
        var outAt = new List<int>(); var stuckAt = new List<int>(); var swingOn = new List<int>();
        for (int at = 2; at <= total; at += 3)
        {
            await FeelReset();
            await Tap(hand, 2);
            await Frames(Mathf.Max(0, at - 3));
            int d0 = P.Movement.Dodges;
            bool ok = P.TryDodge(new Vector2(0f, 1f));
            await Frames(2);
            if (ok && P.Movement.Dodges > d0) { outAt.Add(at); if (P.Combat.Phase is CombatPhase.Windup or CombatPhase.Active) swingOn.Add(at); } else stuckAt.Add(at);
            await Frames(40);
        }
        FeelLine($"dodge out of a swing at frames [{string.Join(",", outAt)}] refused at [{string.Join(",", stuckAt)}]; blade still swinging through the slide at [{string.Join(",", swingOn)}]");
        Check(stuckAt.Count == 0 && swingOn.Count == 0,
            "fightfeel a dodge gets out of a swing at any point, and the slide never carries a live blade (the swing drops when the dodge starts)",
            $"out=[{string.Join(",", outAt)}] refused=[{string.Join(",", stuckAt)}] bladeLive=[{string.Join(",", swingOn)}]", tag);

        // ---------------------------------------------------------------- 4. the swing's pull onto a foe in front (no lock)
        var mag = new List<string>(); int magHits = 0, magTried = 0;
        foreach (float deg in new[] { 0f, 25f, 45f, 60f })
        {
            await FeelReset();
            float r = Mathf.DegToRad(deg);
            var foe = await FeelFoe("thrall", new Vector3(Mathf.Sin(r) * 1.9f, 0.05f, -Mathf.Cos(r) * 1.9f));
            int h0 = P.Combat.HitsLanded;
            await Tap(hand, 2);
            await WaitPhase(CombatPhase.Idle, 240);
            bool hit = P.Combat.HitsLanded > h0;
            mag.Add($"{deg:0}deg:{(hit ? "hit" : "miss")}");
            if (deg <= Constants.AttackMagnetAngle) { magTried++; if (hit) magHits++; }
            if (IsInstanceValid(foe)) foe.QueueFree();
            await Frames(2);
        }
        FeelLine($"swing pull, no lock, foe at 1.9 m: {string.Join(" ", mag)} (magnet cone {Constants.AttackMagnetAngle:0} deg, range {Constants.AttackMagnetRange:0.0} m)");
        Check(magHits == magTried && magTried >= 3,
            "fightfeel with no lock, a swing turns onto the nearest foe inside the magnet cone and lands (the fighter does not cut the air beside a foe in front)",
            $"{string.Join(" ", mag)} cone={Constants.AttackMagnetAngle:0}", tag);

        // ---------------------------------------------------------------- 4b. the magnet step: a foe a little out of reach
        var gaps = new List<string>(); int gapHits = 0; float worstStep = 0f, closest = 99f;
        foreach (float dist in new[] { 1.6f, 2.2f, 2.5f, 2.75f, 3.4f })
        {
            await FeelReset();
            var foe = await FeelFoe("thrall", new Vector3(0f, 0.05f, -dist));
            int h0 = P.Combat.HitsLanded; var from = P.GlobalPosition;
            await Tap(hand, 2);
            await WaitPhase(CombatPhase.Idle, 240);
            bool hit = P.Combat.HitsLanded > h0;
            float moved = new Vector2(P.GlobalPosition.X - from.X, P.GlobalPosition.Z - from.Z).Length();
            float left = IsInstanceValid(foe) ? new Vector2(P.GlobalPosition.X - foe.GlobalPosition.X, P.GlobalPosition.Z - foe.GlobalPosition.Z).Length() : 9f;
            gaps.Add($"{dist:0.0}m:{(hit ? "hit" : "miss")}(step {moved:0.00})");
            if (dist <= Constants.AttackMagnetRange) { if (hit) gapHits++; worstStep = Mathf.Max(worstStep, moved); closest = Mathf.Min(closest, left); }
            else if (moved > 0.6f) worstStep = 9f;   // past the magnet's range the swing stays where it is (the string's own lunge aside)
            if (IsInstanceValid(foe)) foe.QueueFree();
            await Frames(2);
        }
        FeelLine($"magnet step, no lock, foe dead ahead: {string.Join(" ", gaps)} closest end gap {closest:0.00} m");
        Check(gapHits == 4 && worstStep <= Constants.MagnetStepMax + 0.5f && closest > 0.6f,
            "fightfeel a swing at a foe a little out of reach steps in so the blade arrives (up to MagnetStepMax), never into the foe, and not at all past the magnet's range",
            $"{string.Join(" ", gaps)} worstStep={worstStep:0.00} closest={closest:0.00}", tag);

        // ---------------------------------------------------------------- 5. foe tell lead against a reaction
        float need = Constants.FeelReactionSeconds + 2f / 60f;   // the reaction, then the press is read and the slide's safe time starts
        var tells = new List<string>(); float worstTell = 99f; string worstName = "";
        var firstHours = new[] { "thrall", "thrall_pack", "raider", "cult_adept", "wl_grey_wolf", "binder", "thrall_warden", "thrall_hulk_claw", "wl_bear" };
        foreach (var kind in firstHours)
        {
            await FeelReset();
            var foe = await FeelFoe(kind, new Vector3(0f, 0.05f, -6f));
            float lo = foe.DebugShortestTell(out string which);
            tells.Add($"{kind}:{lo:0.00}s({which})");
            if (lo < worstTell) { worstTell = lo; worstName = kind + "/" + which; }
            foe.QueueFree();
            await Frames(2);
        }
        FeelLine($"shortest tell per foe: {string.Join(" ", tells)} need>={need:0.00}s");
        Check(worstTell >= need + Constants.FeelTellMargin,
            "fightfeel every first-two-hours foe attack shows its tell for a reaction plus the dodge's start, with a margin (nothing lands faster than a person can answer)",
            $"shortest={worstTell:0.00}s ({worstName}) need={need:0.00}+{Constants.FeelTellMargin:0.00} :: {string.Join(" ", tells)}", tag);

        // ---------------------------------------------------------------- 6. a strike from out of view gives a signal
        await FeelReset();
        {
            var behind = await FeelFoe("raider", new Vector3(0f, 0.05f, 2.2f));   // behind the camera
            int sig0 = Remiris.Feedback.OffscreenTell.Shown;
            behind.Target = P;
            behind.DebugForceWindup();
            await Frames(8);
            int shown = Remiris.Feedback.OffscreenTell.Shown - sig0;
            float bearing = Remiris.Feedback.OffscreenTell.LastBearingDeg;
            FeelLine($"strike from behind: edge signals={shown} bearing={bearing:0} deg");
            var front = await FeelFoe("raider", new Vector3(0f, 0.05f, -2.2f));
            int sig1 = Remiris.Feedback.OffscreenTell.Shown;
            front.Target = behind.Target;
            front.DebugForceWindup();
            await Frames(8);
            int shownFront = Remiris.Feedback.OffscreenTell.Shown - sig1;
            Check(shown >= 1 && Mathf.Abs(Mathf.Abs(bearing) - 180f) < 35f && shownFront == 0,
                "fightfeel a foe winding up out of view puts a mark on the screen edge toward it (Settings > Off-screen tells); a foe in view shows only its own ring",
                $"behind signals={shown} bearing={bearing:0} front signals={shownFront} setting={Remiris.Core.CombatAssists.OffscreenTells}", tag);
            behind.QueueFree(); front.QueueFree();
            await Frames(2);
        }

        // ---------------------------------------------------------------- 7. fodder reels when hit; elites hold
        await FeelReset();
        {
            P.Health.GodMode = true;
            var home = P.GlobalPosition;
            async Task<(int hits, int reels, float reel, int stood)> Beat(EnemyAI foe, int blows)
            {
                int hits = 0, reels = 0, stood = 0; float reel = 0f;
                for (int i = 0; i < blows && IsInstanceValid(foe) && !foe.Health.IsDead; i++)
                {
                    await Place(home, 0f, 2);
                    foe.GlobalPosition = home + new Vector3(0f, 0.05f, -1.5f); foe.LinearVelocity = Vector3.Zero;
                    int hBefore = P.Combat.HitsLanded;
                    await Tap(hand, 2);
                    for (int f = 0; f < 50 && P.Combat.HitsLanded == hBefore; f++) await Frame();
                    if (P.Combat.HitsLanded > hBefore)
                    {
                        hits++;
                        await Frames(2);
                        if (foe.State == AiState.Staggered && foe.LastReaction is "reel" or "flinch") reels++;
                        reel = Mathf.Max(reel, foe.HitReelLeft);
                        if (foe.State is not (AiState.Staggered or AiState.Stunned)) stood++;
                    }
                    await WaitPhase(CombatPhase.Idle, 240);
                    await Frames(30);
                }
                return (hits, reels, reel, stood);
            }
            var raider = await FeelFoe("raider", new Vector3(0f, 0.05f, -1.5f), frozen: false);
            raider.Health.Rescale(4000f);
            raider.Target = P;
            var fod = await Beat(raider, 4);
            FeelLine($"fodder (raider) hit {fod.hits}x: reeled {fod.reels}x, reel {fod.reel:0.00}s, stood through {fod.stood}; reels total {raider.Reels}");
            if (IsInstanceValid(raider)) raider.QueueFree();
            await FeelReset();
            var warden = await FeelFoe("thrall_warden", new Vector3(0f, 0.05f, -1.5f), frozen: false);
            warden.Target = P;
            var eli = await Beat(warden, 3);
            FeelLine($"elite (warden) hit {eli.hits}x: reels {warden.Reels}, guard broken={warden.PostureBroken}");
            Check(fod.hits >= 3 && fod.reels == fod.hits && fod.reel > 0f && fod.reel <= Constants.FodderReelSeconds + 0.02f && eli.hits >= 1 && warden.Reels == 0,
                "fightfeel every landed blow reels a fodder foe for a beat (it stops, it cannot start a swing mid-string); a Warden never reels (it holds until its guard breaks)",
                $"raider hits={fod.hits} reels={fod.reels} reel={fod.reel:0.00}s; warden hits={eli.hits} reels={warden.Reels}", tag);
            if (IsInstanceValid(warden)) warden.QueueFree();
            P.Health.GodMode = wasGod;
            await Frames(2);
        }

        // ---------------------------------------------------------------- 8. a whiff: how long until the hands are free again
        await FeelReset();
        {
            int f = 0, idleAt = -1, nextAt = -1, s0 = P.Combat.SwingsStarted;
            await Tap(hand, 2); f += 3;
            for (; f < 120 && idleAt < 0; f++) { await Frame(); if (P.Combat.Phase == CombatPhase.Idle && P.Combat.SwingsStarted > s0) idleAt = f; }
            await FeelReset();
            s0 = P.Combat.SwingsStarted; f = 0;
            for (; f < 120 && nextAt < 0; f += 3) { await Tap(hand, 2); if (P.Combat.SwingsStarted - s0 >= 2) nextAt = f + 3; }
            FeelLine($"whiff: hands free (idle) {idleAt}f after the press; mashing starts the next swing at {nextAt}f");
            Check(idleAt > 0 && idleAt <= Constants.FeelWhiffMaxFrames && nextAt > 0 && nextAt < idleAt,
                "fightfeel a missed cleaver swing frees the hands within FeelWhiffMaxFrames, and a mashed follow-up starts before the full recovery (the cancel window)",
                $"idle@{idleAt}f next@{nextAt}f max={Constants.FeelWhiffMaxFrames}f", tag);
        }

        ReleaseAll();
        await WaitPhase(CombatPhase.Idle, 240);
        P.CombatOverride = oldOverride;
        P.Health.GodMode = wasGod;
        P.SetChildMode(wasChild);
    }
}
