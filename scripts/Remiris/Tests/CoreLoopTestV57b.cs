using System.Threading.Tasks;
using Godot;
using Remiris.Combat;
using Remiris.Core;
using Remiris.Field;
using Remiris.Items;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>v5.7 part 1, Oriid's answers: wall catch cap 2.5 m, the Iron Maul moveset (alternating light combo with a
/// 1.0 s window and 0.75 s recovery, charged wide heavy on RMB, Alt+click casts), the F3 help text fix.
/// Runs inside V57Tests (core yard).</summary>
public partial class CoreLoopTest
{
    /// <summary>Hang in the air (feet at feetY) right in front of a wall at x, then press forward + jump in one frame.</summary>
    async Task<(bool caught, float top)> CatchAgainst(float x, float wallTop)
    {
        var wall = SpawnBox($"V57CatchWall_{wallTop:0.0}", new Vector3(x, wallTop * 0.5f, 14f), new Vector3(3f, wallTop, 2f));
        await Frames(2);
        const float feetY = 1.0f;
        var m = P.Movement;
        var pin = new Vector3(x, feetY, VaultFaceZ + m.CapRadius + 0.15f);
        int c0 = m.CatchCount;
        for (int i = 0; i < 20; i++) { m.Teleport(pin, 0f); await Frame(); }   // airborne long enough for coyote time to run out
        m.Teleport(pin, 0f);
        Input.ActionPress(InputActions.MoveForward); Input.ActionPress(InputActions.Jump);
        await Frame();
        Input.ActionRelease(InputActions.Jump);
        bool caught = m.CatchCount == c0 + 1;
        float top = m.LastCatchTopAbove;
        await Frames(4);
        ReleaseAll();
        for (int i = 0; i < 240 && !(P.IsOnFloor() && m.State == MoveState.Grounded); i++) await Frame();
        wall.QueueFree();
        await Place(new Vector3(x, 0.05f, VaultFaceZ + 4f), 0f, 10);
        return (caught, top);
    }

    async Task V57OriidTests()
    {
        // ================================================================ O1. wall catch cap: 2.5 m above the feet
        var ok25 = await CatchAgainst(-54f, 1.0f + 2.5f);
        var no26 = await CatchAgainst(-60f, 1.0f + 2.6f);
        Check(Mathf.IsEqualApprox(Constants.WallCatchReach, 2.5f) && ok25.caught && Near(ok25.top, 2.5f, 0.03f) && !no26.caught,
            "v5.7 O1 (Oriid). Wall catch cap is 2.5 m above the feet: a wall top 2.5 m up catches, 2.6 m up does not",
            $"reach={Constants.WallCatchReach} 2.5 m: caught={ok25.caught} (top {ok25.top:0.00} m above feet); 2.6 m: caught={no26.caught}");

        // ================================================================ Maul setup
        var inv = P.Inventory; var cb = P.Combat;
        var dummy = _main.GetNode<TrainingDummy>("Dummies/DummyB");
        var maul = System.Linq.Enumerable.FirstOrDefault(inv.Items, i => i.Item.Def.Id == ItemDatabase.IronMaul)?.Item;
        bool equipped = maul != null && inv.Equip(maul); await Frames(3);
        if (!equipped) Log("[WARN] v5.7 O: could not equip the Iron Maul");
        if (inv.HandWith(ItemDatabase.IronMaul) is { } mslot) inv.TwoHand(mslot);   // v5.7: Tight = the old maul moveset
        await Frames(30);
        GameSettings.PrimaryHand = Hand.Right;
        async Task ResetDummy()
        {
            for (int i = 0; i < 300 && dummy.Health.IsDead; i++) await Frame();
            dummy.Health.Heal(1000f); dummy.LinearVelocity = Vector3.Zero; dummy.GlobalPosition = new Vector3(0f, 0f, -3f); dummy.Rotation = Vector3.Zero;
        }
        async Task WaitPhase(CombatPhase ph, int max = 200) { for (int i = 0; i < max && cb.Phase != ph; i++) await Frame(); }

        // ================================================================ O2/O3. light combo: alternate within 1.0 s, 0.75 s recovery, reset after
        await ResetDummy();
        await Place(new Vector3(0f, 0.05f, -1.55f), 0f, 15);
        P.Stamina.Refill();
        int l0 = cb.MaulLightSwings, f0 = cb.MaulComboFollowUps, r0 = cb.MaulComboResets, cast0 = P.Caster.CastsFired;
        await Tap(InputActions.HandLeft);
        string d1 = cb.LastMaulDirection;
        await WaitPhase(CombatPhase.Recover);
        await Frames(5);
        await Tap(InputActions.HandLeft);          // clicked during the 0.75 s recovery: held, swings when recovery ends
        int frames = 0; while (cb.MaulLightSwings == l0 + 1 && frames < 120) { await Frame(); frames++; }
        float rec1 = cb.LastMaulRecoverMeasured, recLen = cb.LastRecoverLength;
        string d2 = cb.LastMaulDirection;
        P.Stamina.Refill();
        await WaitPhase(CombatPhase.Recover); await WaitPhase(CombatPhase.Idle);
        await Frames(6);                             // ~0.85 s after the strike: still inside the 1.0 s window
        float since3 = cb.SinceMaulStrike;
        await Tap(InputActions.HandLeft);
        string d3 = cb.LastMaulDirection;
        P.Stamina.Refill();
        await WaitPhase(CombatPhase.Recover); await WaitPhase(CombatPhase.Idle);
        await Frames(30);                            // ~1.25 s after the strike: window gone
        float since4 = cb.SinceMaulStrike;
        await Tap(InputActions.HandLeft);
        string d4 = cb.LastMaulDirection; int step4 = cb.MaulComboStep;
        await WaitPhase(CombatPhase.Idle);
        bool combo = d1 == "right-to-left" && d2 == "left-to-right" && d3 == "right-to-left" && d4 == "right-to-left" && step4 == 0
                     && cb.MaulLightSwings == l0 + 4 && cb.MaulComboFollowUps == f0 + 2 && cb.MaulComboResets == r0 + 1 && since3 < Constants.MaulComboWindow && since4 > Constants.MaulComboWindow
                     && P.Caster.CastsFired == cast0;
        Check(combo,
            "v5.7 O2 (Oriid). Maul LMB light combo (right-hand dominant): R->L, then L->R if clicked within 1.0 s, alternating; past 1.0 s it resets to the opening R->L swing",
            $"dirs {d1} / {d2} / {d3} (click {since3:0.00} s after strike) / {d4} (click {since4:0.00} s after strike) follow-ups+{cb.MaulComboFollowUps - f0} resets+{cb.MaulComboResets - r0} casts+{P.Caster.CastsFired - cast0}");
        Check(Mathf.IsEqualApprox(Constants.MaulLightRecover, 0.75f) && Near(recLen, 0.75f, 0.001f) && Near(rec1, 0.75f, 1.5f / 60f),
            "v5.7 O3 (Oriid). Maul light swing recovers for 0.75 s; a click during recovery swings the moment it ends",
            $"recover length {recLen:0.000} s, measured {rec1:0.000} s, swing 2 started {frames} frames after the buffered click");
        // left-hand dominant mirrors it
        GameSettings.PrimaryHand = Hand.Left;
        await Frames(80);
        P.Stamina.Refill();
        await Tap(InputActions.HandLeft); string m1 = cb.LastMaulDirection;
        await WaitPhase(CombatPhase.Recover); await Frames(3);
        await Tap(InputActions.HandLeft);
        for (int i = 0; i < 120 && cb.MaulComboStep == 0; i++) await Frame();
        string m2 = cb.LastMaulDirection;
        await WaitPhase(CombatPhase.Idle); await WaitPhase(CombatPhase.Recover); await WaitPhase(CombatPhase.Idle);
        GameSettings.PrimaryHand = Hand.Right;
        Check(m1 == "left-to-right" && m2 == "right-to-left",
            "v5.7 O4 (Oriid). Left-hand dominant (primary hand = Left) mirrors the maul combo: L->R, then R->L",
            $"left-dominant dirs {m1} / {m2}");

        // ================================================================ O5. charged heavy: curve, 0 under 15 %, full = max, wider arc
        bool curve = StanceCombat.HeavyMultFor(0f) == 0f && StanceCombat.HeavyMultFor(0.10f) == 0f && StanceCombat.HeavyMultFor(0.149f) == 0f
                     && Near(StanceCombat.HeavyMultFor(0.15f), Constants.MaulHeavyMultAtMin, 1e-4f) && Near(StanceCombat.HeavyMultFor(1f), Constants.MaulHeavyMultAtFull, 1e-4f)
                     && StanceCombat.HeavyMultFor(0.5f) > StanceCombat.HeavyMultFor(0.3f) && StanceCombat.HeavyMultFor(1f) > StanceCombat.HeavyMultFor(0.9f)
                     && StanceCombat.HeavyMultFor(1.5f) == StanceCombat.HeavyMultFor(1f);
        // full charge: hold RMB for the power charge time
        await Frames(60);
        await ResetDummy(); await Place(new Vector3(0f, 0.05f, -1.55f), 0f, 15); P.Stamina.Refill();
        float hp0 = dummy.Health.Current; int h0 = cb.MaulHeavySwings; cast0 = P.Caster.CastsFired;
        Input.ActionPress(InputActions.HandRight);
        await Frames(Mathf.CeilToInt(Constants.PolarityChargeTime * 60f) + 4);
        float fullCharge = cb.MaulCharge; bool chargingShown = P.Hud.StanceLine.Contains("HEAVY CHARGE");
        Input.ActionRelease(InputActions.HandRight);
        await Frames(2); float fullWindup = cb.LastMaulWindup;
        await WaitPhase(CombatPhase.Idle);
        float fullDmg = hp0 - dummy.Health.Current, fullMult = cb.LastHeavyMult;
        // tap: well under 15 % -> still swings, 0 damage, faster
        await Frames(30);
        await ResetDummy(); await Place(new Vector3(0f, 0.05f, -1.55f), 0f, 15); P.Stamina.Refill();
        hp0 = dummy.Health.Current; int z0 = cb.MaulZeroHits;
        await Tap(InputActions.HandRight, 3);
        await Frames(2); float tapWindup = cb.LastMaulWindup, tapCharge = cb.LastHeavyCharge;
        await WaitPhase(CombatPhase.Idle);
        float tapDmg = hp0 - dummy.Health.Current;
        // half charge
        await Frames(30);
        await ResetDummy(); await Place(new Vector3(0f, 0.05f, -1.55f), 0f, 15); P.Stamina.Refill();
        hp0 = dummy.Health.Current;
        Input.ActionPress(InputActions.HandRight); await Frames(30); Input.ActionRelease(InputActions.HandRight);
        await Frames(2); await WaitPhase(CombatPhase.Idle);
        float halfDmg = hp0 - dummy.Health.Current, halfCharge = cb.LastHeavyCharge;
        float maxDmg = 32f * Constants.MaulHeavyMultAtFull;   // Tight stance x1.0
        Check(curve && fullCharge > 0.99f && Near(fullMult, Constants.MaulHeavyMultAtFull, 1e-3f) && Near(fullDmg, maxDmg, 0.5f)
              && tapCharge < Constants.MaulHeavyMinCharge && tapDmg == 0f && cb.MaulZeroHits == z0 + 1 && tapWindup < fullWindup
              && halfDmg > 0f && halfDmg < fullDmg && cb.MaulHeavySwings == h0 + 3 && P.Caster.CastsFired == cast0 && chargingShown,
            "v5.7 O5 (Oriid). Maul RMB charged heavy (charge time = the power charge time): <15% charge swings for 0 damage (faster), damage grows with charge, full charge hits hardest; RMB never casts with the maul",
            $"curve ok={curve} (0.15 -> x{StanceCombat.HeavyMultFor(0.15f):0.00}, 0.5 -> x{StanceCombat.HeavyMultFor(0.5f):0.00}, 1.0 -> x{StanceCombat.HeavyMultFor(1f):0.00}); full {fullCharge:P0} = {fullDmg:0} dmg (max {maxDmg:0}), half {halfCharge:P0} = {halfDmg:0}, tap {tapCharge:P0} = {tapDmg:0} dmg; windup tap {tapWindup:0.00} s vs full {fullWindup:0.00} s; casts+{P.Caster.CastsFired - cast0}");
        // wider arc: a dummy 90 degrees to the side - the light swing misses, the heavy hits
        await Frames(30);
        await ResetDummy(); await Place(new Vector3(1.3f, 0.05f, -3f), 0f, 15); P.Stamina.Refill();
        hp0 = dummy.Health.Current;
        await Tap(InputActions.HandLeft); await WaitPhase(CombatPhase.Idle, 200);
        float sideLight = hp0 - dummy.Health.Current;
        await Frames(70);
        await ResetDummy(); await Place(new Vector3(1.3f, 0.05f, -3f), 0f, 15); P.Stamina.Refill();
        hp0 = dummy.Health.Current;
        Input.ActionPress(InputActions.HandRight); await Frames(40); Input.ActionRelease(InputActions.HandRight);
        await Frames(2); await WaitPhase(CombatPhase.Idle, 200);
        float sideHeavy = hp0 - dummy.Health.Current;
        Check(Constants.MaulHeavyArcDeg > Constants.MaulLightArcDeg && Constants.MaulHeavyReachMult > 1f && sideLight == 0f && sideHeavy > 0f,
            "v5.7 O6 (Oriid). The heavy swing has a wider arc: a target 90 degrees to the side is missed by the light swing and hit by the heavy",
            $"arc light {Constants.MaulLightArcDeg} deg / heavy {Constants.MaulHeavyArcDeg} deg, reach x{Constants.MaulHeavyReachMult}; side target: light {sideLight:0} dmg, heavy {sideHeavy:0} dmg");

        // ================================================================ O7 (v5.7 final). Two-handed (Tight): both triggers are the weapon; nothing casts
        // (the Alt-casting stopgap is superseded: a hand casts only while its slot is empty)
        await Frames(60);
        await Place(new Vector3(0f, 0.05f, 30f), 0f, 15); P.Energy.DebugRefill(); P.Stamina.Refill();
        int sw0 = cb.SwingsStarted; cast0 = P.Caster.CastsFired;
        Input.ActionPress(InputActions.LeftHandMod);
        await Tap(InputActions.HandLeft, 2); await WaitPhase(CombatPhase.Idle, 200); await Frames(10);
        Input.ActionRelease(InputActions.LeftHandMod); await Frames(3);
        bool noCast = P.Caster.CastsFired == cast0 && cb.SwingsStarted == sw0 + 1;
        bool plainNoCast = !P.HandCanCast(Hand.Left) && !P.HandCanCast(Hand.Right) && P.MaulDrawn && cb.Grip == Grip.Tight;
        Check(noCast && plainNoCast && P.Hud.HandsLine.Contains("(2H)"),
            "v5.7 O7 (final). Maul two-handed (Tight): LMB / RMB are the weapon (Alt no longer casts); a hand casts only while its slot is empty",
            $"casts+{P.Caster.CastsFired - cast0} swings+{cb.SwingsStarted - sw0} hands='{P.Hud.HandsLine.Replace("\n", " ")}'");

        // ================================================================ O8. help text: F3 = debug HUD, refill in the F2 menu
        var help = Remiris.UI.RemirisHud.Help;
        Check(!help.Contains("F3 refill") && help.Contains("F3 powers tuning") && help.Contains("F9 debug HUD") && help.Contains("F2 debug menu (refill)"),
            "v5.7 O8 / v6.2.6. HUD help: F3 powers tuning, F9 debug HUD; refill lives in the F2 debug menu",
            $"help F-keys: '{help.Substring(help.IndexOf("F4 settings"), 80)}'");

        await Frames(60);
        inv.LoadDefault(); P.Caster.ResetSets();
        await ResetDummy();
        ReleaseAll(); await Frames(3);
    }
}
