using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Items;
using Remiris.Combat;
using Remiris.Field;
using Remiris.Shared;
using Remiris.Systems;

namespace Remiris.Tests;

/// <summary>v9 combat round 5: combat achievement flags (story thread's Achievements v1, Combat rows). Tag: ach.</summary>
public partial class CoreLoopTest
{
    async Task AchTests()
    {
        ReleaseAll();
        StoryFlags.ClearPrefix(Achievements.Prefix);
        var home = new Vector3(30f, 0.05f, -55f);
        await Place(home + new Vector3(0f, 0f, 2f), 0f, 10);
        P.Health.SetCurrent(P.Health.MaxHealth);
        P.CombatOverride = () => true;
        bool Has(string a) => StoryFlags.Has(Achievements.Prefix + a);

        var c = EnemyAI.Spawn(_main, "cultist", home + new Vector3(0f, 0.05f, 0.3f), 0f);
        c.Health.MaxHealth = 3000f; c.Health.Heal(3000f);
        await Frames(4);
        async Task Parry(string move)
        {
            await Place(home + new Vector3(0f, 0f, 2f), Mathf.Pi, 2);
            c.Target = P; c.ForceMoveId = move; c.Enter(AiState.Windup);
            int n = 0; bool pressed = false;
            while (c.State == AiState.Windup && n++ < 200)
            {
                if (!pressed && c.StateTime >= (c.CurMove is { Windup: > 0f } m ? m.Windup : c.Def.WindupTime) * CombatAssists.LeadMult - 0.08f) { pressed = true; Input.ActionPress(InputActions.Stealth); }
                await Frame();
            }
            await Frames(20); Input.ActionRelease(InputActions.Stealth);
            c.Enter(AiState.Recover); await Frames(40);
        }
        await Parry("slash");
        bool first = Has("deflect") && !Has("perilous");
        await Parry("thrust");
        Check(first && Has("perilous"), "ach A parried blow sets achievement.deflect; deflecting a perilous thrust sets achievement.perilous",
            $"deflect={Has("deflect")} perilous={Has("perilous")} n={P.FightDeflects}", "ach");
        for (int i = 0; i < 12 && !Has("deflect_ten"); i++) await Parry("slash");
        Check(Has("deflect_ten") && P.FightDeflects >= 10, "ach Ten deflects in one fight without a hit sets achievement.deflect_ten", $"n={P.FightDeflects}", "ach");
        int before = P.FightDeflects;
        P.Health.Damage(1f, c);
        Check(P.FightDeflects == 0 && before > 0, "ach A hit taken starts the deflect count again", $"before={before} after={P.FightDeflects}", "ach");

        c.AddPosture(c.PostureMax * 2f, c);
        bool notByFoe = !Has("guard_break");
        for (int i = 0; i < 200 && c.PostureBroken; i++) await Frame();
        c.AddPosture(c.PostureMax * 2f, P);
        Check(notByFoe && Has("guard_break"), "ach Breaking a foe's guard sets achievement.guard_break (only when the player does it)", $"{notByFoe}", "ach");

        // a weave art (Pyre, Flame arc) on a foe at its last breath: weave.pyre and finisher_weave
        for (int i = 0; i < 200 && c.PostureBroken; i++) await Frame();
        EquipLeft(ItemDatabase.StreetCleaver);
        P.Caster.Assign(Polarity.Thermal, Hand.Right, true);
        await Frames(3);
        c.Freeze_(true);
        c.GlobalTransform = new Transform3D(new Basis(Vector3.Up, Mathf.Pi), home + new Vector3(0f, 0.05f, -1.3f));
        await Place(home, 0f, 5);
        P.Combat.TryAttack();
        await Frames(4);
        await Tap(InputActions.HandRight, 2);
        for (int i = 0; i < 120 && P.Combat.CurrentWeave != Polarity.Thermal; i++) await Frame();
        c.Health.SetCurrent(1f);
        for (int i = 0; i < 200 && P.Combat.Phase != CombatPhase.Idle; i++) await Frame();
        ReleaseAll(); await Frames(10);
        Check(Has("weave.pyre") && Has("finisher_weave"), "ach A weave art landing sets achievement.weave.pyre; one that finishes the foe sets finisher_weave",
            $"pyre={Has("weave.pyre")} fin={Has("finisher_weave")} dead={c.Health.IsDead}", "ach");
        if (IsInstanceValid(c)) c.QueueFree();

        // twin cast and two hands' reaction
        var cs = P.Caster;
        if (P.Inventory.LeftHand != null) P.Inventory.Unequip(Remiris.Inventory.EquipSlot.LeftHand);
        if (P.Inventory.RightHand != null) P.Inventory.Unequip(Remiris.Inventory.EquipSlot.RightHand);
        await Frames(3);
        cs.SetHands(Polarity.Thermal, Polarity.Thermal);
        cs.TogglePowerDual(Hand.Right);
        await Frames(2);
        await Tap(InputActions.HandRight, 2);
        await Frames(Mathf.CeilToInt(Constants.CastTapWindow * 60f) + 10);
        cs.EndPowerDual();
        Check(Has("twin_cast"), "ach Casting the same power from both hands sets achievement.twin_cast", $"twin={Has("twin_cast")} casts={cs.CastsFired}", "ach");

        var d = EnemyAI.Spawn(_main, "cultist", home + new Vector3(0f, 0.05f, -8f), 0f);
        d.Health.MaxHealth = 3000f; d.Health.Heal(3000f);
        await Frames(4); d.Freeze_(true);
        // a pair reaction on a foe (a full charge meeting wet stuns): counts only with a different power in each hand
        var host = Remiris.World.StatusHost.FindOn(d);
        int cap = Remiris.World.StatusRules.Lookup(Remiris.World.StatusIds.Charged).MaxStacks;
        cs.SetHands(Polarity.Aqua, Polarity.Aqua);
        host.Set(Remiris.World.StatusIds.Charged, cap, 10f);
        Remiris.World.FieldChemistry.Douse(host);
        bool sameNo = !Has("cross_hands");
        host.ClearAll(); await Frames(2);
        cs.SetHands(Polarity.Aqua, Polarity.Electrostatic);
        host.Set(Remiris.World.StatusIds.Charged, cap, 10f);
        Remiris.World.FieldChemistry.Douse(host);
        Check(sameNo && Has("cross_hands"), "ach With a different power in each hand, a pair reaction landing on a foe sets achievement.cross_hands",
            $"same={sameNo} cross={Has("cross_hands")} host={host != null}", "ach");
        if (IsInstanceValid(d)) d.QueueFree();

        // the Cinder Warden beaten with at most one fire hit
        var errs = new System.Collections.Generic.List<string>();
        var wd = Remiris.Story.BossData.Load("keeper_cinder_warden", errs);
        var w = EnemyAI.Spawn(_main, wd.Body, home + new Vector3(0f, 0.05f, -6f), 0f);
        await Frames(3); w.Freeze_(true);
        var run = Remiris.Story.BossRunner.Attach(w, wd, P, _ => true);
        run.Moves.Calm(999f);
        await Frames(5);
        P.Health.Damage(2f, null, Remiris.Characters.DamageKind.Fire);
        int fire1 = run.Moves.FireHitsTaken;
        w.Health.Damage(999999f, P);
        await Frames(3);
        Check(fire1 == 1 && Has("warden_clean"), "ach The Cinder Warden beaten with one fire hit taken sets achievement.warden_clean", $"fire={fire1}", "ach");
        if (IsInstanceValid(w)) w.QueueFree();

        P.CombatOverride = null;
        ReleaseAll();
        await Frames(3);
    }
}
