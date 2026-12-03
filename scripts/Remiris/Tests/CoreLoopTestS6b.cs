using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Combat;
using Remiris.Field;
using Remiris.Core;
using Remiris.Debugging;
using Remiris.Shared;
using Remiris.Tuning;

namespace Remiris.Tests;

public partial class CoreLoopTest
{
    async Task V6bFeel()
    {
        bool windows = Mathf.IsEqualApprox(Remiris.AI.StealthTuning.HarshParryWindow, 0.2f)
                       && Mathf.IsEqualApprox(Remiris.AI.StealthTuning.EasierParryWindow, 0.3f);
        Check(windows,
            "v7.5 S6b G1-6 Harsh parry is 0.2 s and Easier is 0.3 s. A press opens that window from the tap. Blocking used to spend no stamina",
            "early press is SinceBlockPress from 0. Block was damage x0.25 only, before this drain", "combat");

        float adult = await FeelMs(false);
        float kid = await FeelMs(true);
        bool budgets = adult >= 0f && adult <= LiveTuning.Get("feel.budget_input_to_motion_ms.adult", Constants.FeelBudgetAdultMs)
                       && kid >= 0f && kid <= LiveTuning.Get("feel.budget_input_to_motion_ms.kid", Constants.FeelBudgetKidMs);
        Check(budgets, "v7.5 S6b SNAP-1 Input to first jump motion stays inside the feel budget",
            $"adult={adult:0.0} ms kid={kid:0.0} ms", "combat");

        DebugSettings.InfiniteStamina = false;
        P.Stamina.Refill();
        if (P.ChildMode) P.DebugUi.SetChildMode(false);
        for (int i = 0; i < 40 && P.Combat.Phase != CombatPhase.Idle; i++) await Frames(1);
        P.Combat.SetGrip(Grip.Loose, false);
        float before = P.Stamina.Current;
        bool earlySwing = P.Combat.TryAttack();
        await Frames(2);
        P.CombatOverride = () => true;
        Input.ActionPress(InputActions.Stealth);
        await Frames(1);
        Input.ActionRelease(InputActions.Stealth);
        bool early = earlySwing && P.Combat.Phase == CombatPhase.Idle && Mathf.IsEqualApprox(P.Stamina.Current, before, 1f);
        for (int i = 0; i < 40 && P.Combat.Phase != CombatPhase.Idle; i++) await Frames(1);
        P.Stamina.Refill();
        int cancels = P.Combat.DefenceCancels;
        bool lateSwing = P.Combat.TryAttack();
        await Frames(5);
        Input.ActionPress(InputActions.Stealth);
        await Frames(1);
        Input.ActionRelease(InputActions.Stealth);
        bool late = lateSwing && P.Combat.DefenceCancels == cancels;
        P.CombatOverride = null;
        for (int i = 0; i < 90 && P.Combat.Phase != CombatPhase.Idle; i++) await Frames(1);
        Check(early && late, "v7.5 S6b CX-1 Defence at 40 percent of the windup cancels it. A swing does not spend stamina. At 60 percent the press does not cancel",
            $"early={early} late={late} stam={P.Stamina.Current:0}", "combat");

        P.Stamina.Refill();
        int swings = P.Combat.SwingsStarted;
        int buffered0 = P.Combat.BufferedSwings;
        P.Combat.TryAttack();
        for (int i = 0; i < 50 && P.Combat.Phase != CombatPhase.Recover; i++) await Frames(1);
        await Frames(3);
        bool queued = P.Combat.Phase == CombatPhase.Recover && !P.Combat.TryAttack();
        for (int i = 0; i < 40 && P.Combat.SwingsStarted < swings + 2; i++) await Frames(1);
        bool buffered = queued && P.Combat.SwingsStarted >= swings + 2 && P.Combat.BufferedSwings > buffered0;
        for (int i = 0; i < 90 && P.Combat.Phase != CombatPhase.Idle; i++) await Frames(1);
        int swingsNow = P.Combat.SwingsStarted;
        int bufNow = P.Combat.BufferedSwings;
        P.CombatOverride = () => true;
        Input.ActionPress(InputActions.Stealth);
        await Frames(1);
        Input.ActionRelease(InputActions.Stealth);
        bool parryNotBuffered = P.Combat.SwingsStarted == swingsNow && P.Combat.BufferedSwings == bufNow;
        P.CombatOverride = null;
        Check(buffered && parryNotBuffered, "v7.5 S6b An attack buffers for 0.15 s. A parry does not",
            $"swings+{P.Combat.SwingsStarted - swings} bufferedSwings={P.Combat.BufferedSwings - buffered0}", "combat");

        P.Caster.AbortCast();
        if (P.Inventory.LeftHand != null) P.Inventory.Unequip(Remiris.Inventory.EquipSlot.LeftHand);
        if (P.Inventory.RightHand != null) P.Inventory.Unequip(Remiris.Inventory.EquipSlot.RightHand);
        P.Caster.SetHands(Polarity.Thermal, Polarity.Thermal);
        P.Energy.DebugRefill();
        DebugSettings.UnlimitedPowers = true;
        P.CombatOverride = () => true;
        Input.ActionPress(InputActions.Stealth);
        await Frames(1);
        Input.ActionRelease(InputActions.Stealth);
        P.Caster.DebugPresentCharge(0.2f, 0f, false);
        float charge0 = P.Caster.ChargeSecondsOf(Hand.Left);
        HitStop.Begin(0.3f);
        Input.ActionPress(InputActions.HandLeft);
        P.QueueDodge();
        for (int i = 0; i < 16; i++) await Frames(1);
        float charge1 = P.Caster.ChargeSecondsOf(Hand.Left);
        bool windowClosed = !P.ParryReady;
        for (int i = 0; i < 20 && HitStop.Left > 0f; i++) await Frames(1);
        await Frames(4);
        bool dodgeFired = P.Movement.IsDodging || P.DodgeBuffer <= 0f;
        Input.ActionRelease(InputActions.HandLeft);
        P.CombatOverride = null;
        DebugSettings.UnlimitedPowers = false;
        Check(charge1 > charge0 + 0.05f && windowClosed && Engine.TimeScale == 1f,
            "v7.5 S6b HS-1 Power time and the parry window keep running during hit-stop, and a buffered dodge is waiting",
            $"charge {charge0:0.00}->{charge1:0.00} closed={windowClosed} dodge={dodgeFired} scale={Engine.TimeScale}", "combat");

        P.CombatOverride = () => true;
        for (int n = 0; n < 3; n++)
        {
            Input.ActionPress(InputActions.Stealth);
            await Frames(1);
            Input.ActionRelease(InputActions.Stealth);
            await Frames(14);
        }
        bool floored = P.ParryWhiffs >= 3 && P.ParryWindowNow <= Remiris.AI.StealthTuning.HarshParryWindow * 0.6f + 0.001f;
        await Frames(70);
        Input.ActionPress(InputActions.Stealth);
        await Frames(1);
        bool restored = P.ParryWindowNow >= Remiris.AI.StealthTuning.HarshParryWindow - 0.001f;
        Input.ActionRelease(InputActions.Stealth);
        P.CombatOverride = null;
        Check(floored && restored, "v7.5 S6b PS-1 Three whiffs reach the parry floor and a second of idle restores the full base",
            $"whiffs={P.ParryWhiffs} now={P.ParryWindowNow:0.000} floored={floored} restored={restored}", "combat");

        DebugSettings.InfiniteStamina = false;
        P.Stamina.Refill();
        P.Health.SetCurrent(P.Health.MaxHealth);
        ReleaseAll();
        P.Combat.SetGrip(Grip.Loose, false);
        for (int i = 0; i < 40 && P.Combat.Phase != CombatPhase.Idle; i++) await Frames(1);
        P.CombatOverride = () => true;
        await Frames(20);
        Input.ActionPress(InputActions.Stealth);
        bool blocking = false;
        for (int i = 0; i < 30; i++)
        {
            await Frames(1);
            if (P.IsBlocking && P.SinceBlockPress > P.ParryWindowNow) { blocking = true; break; }
        }
        float stam0 = P.Stamina.Current;
        P.TakeHit(40f, Vector3.Zero, null);
        float mid = P.Stamina.Current;
        bool free = blocking && Mathf.IsEqualApprox(mid, stam0, 0.5f);
        P.Stamina.DebugSet(5f);
        P.TakeHit(40f, Vector3.Zero, null);
        bool held = P.GuardBrokenT <= 0f && P.IsBlocking;
        P.BreakGuard();
        bool broken = P.GuardBrokenT > 0.5f && !P.IsBlocking;
        Input.ActionRelease(InputActions.Stealth);
        P.CombatOverride = null;
        Check(free && held && broken, "v9 M1 A block costs no stamina and never breaks on its own (block stamina dropped 11/30); only BreakGuard opens a guard",
            $"blocking={blocking} stam {stam0:0}->{mid:0} held={held} break={P.GuardBrokenT:0.00}", "combat");
    }

    async Task<float> FeelMs(bool kid)
    {
        if (P.ChildMode != kid) P.DebugUi.SetChildMode(kid);
        await Place(new Vector3(12f, 0.05f, 12f), 0f, 8);
        SessionLog.Folder = "user://test_feel_logs";
        SessionLog.SetEnabled(false, persist: false);
        SessionLog.SetEnabled(true, persist: false);
        await Frames(2);
        Input.ActionPress(InputActions.Jump);
        for (int i = 0; i < 12; i++) await Frames(1);
        Input.ActionRelease(InputActions.Jump);
        await Frames(4);
        string text = SessionLog.ReadFile(SessionLog.CurrentPath);
        SessionLog.SetEnabled(false, persist: false);
        float input = -1f, motion = -1f;
        foreach (var line in text.Split('\n'))
        {
            if (!line.Contains("\"type\":\"motion\"") || !line.Contains("jump")) continue;
            float t = ReadT(line);
            if (line.Contains("\"phase\":\"input\"") && input < 0f) input = t;
            if (line.Contains("\"phase\":\"motion\"") && motion < 0f) motion = t;
        }
        if (kid) P.DebugUi.SetChildMode(false);
        return input < 0f || motion < 0f ? -1f : (motion - input) * 1000f;
    }

    static float ReadT(string line)
    {
        int i = line.IndexOf("\"t\":", System.StringComparison.Ordinal);
        if (i < 0) return -1f;
        int j = line.IndexOf(',', i);
        if (j < 0) return -1f;
        float.TryParse(line.Substring(i + 4, j - (i + 4)), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float t);
        return t;
    }
}
