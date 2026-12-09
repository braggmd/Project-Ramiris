using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Combat;
using Remiris.Core;
using Remiris.Field;
using Remiris.Items;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>v9 combat pass: weapon-class strings, posture and breaks, flinches, backstabs, lunges, and weave arts
/// (Oriid's card 2026-12-03). Tag: combat2.</summary>
public partial class CoreLoopTest
{
    async Task<bool> WaitPhase(CombatPhase ph, int max = 120)
    {
        for (int i = 0; i < max; i++) { if (P.Combat.Phase == ph) return true; await Frame(); }
        return false;
    }

    /// <summary>Swing, then press again as soon as the cancel window opens; returns the step names in order.</summary>
    async Task<string[]> RunString(int swings)
    {
        var names = new System.Collections.Generic.List<string>();
        for (int i = 0; i < swings; i++)
        {
            P.Stamina.Refill();
            bool ok = false;
            for (int f = 0; f < 120 && !ok; f++) { ok = P.Combat.TryAttack(); if (!ok) await Frame(); }
            if (!ok) break;
            names.Add(P.Combat.LastStepName);
            await Frame();
        }
        await WaitPhase(CombatPhase.Idle, 200);
        return names.ToArray();
    }

    void EquipLeft(string id)
    {
        var inv = P.Inventory;
        if (inv.TwoHandedEquipped) inv.TwoHand(inv.TwoHandFrom.Value);
        var w = inv.Items.FirstOrDefault(i => i.Item.Def.Id == id)?.Item;
        if (w == null) { inv.TryAdd(ItemDatabase.Create(id)); w = inv.Items.FirstOrDefault(i => i.Item.Def.Id == id)?.Item; }
        inv.Unequip(Remiris.Inventory.EquipSlot.RightHand);
        if (w != null) inv.EquipTo(w, Remiris.Inventory.EquipSlot.LeftHand);
        P.Combat.ApplyWeapon(w?.Def);
    }

    async Task CombatDeepTests()
    {
        ReleaseAll();
        bool unlimited = DebugSettings.UnlimitedPowers;
        DebugSettings.UnlimitedPowers = true;
        await Place(new Vector3(40f, 0.05f, 40f), 0f, 10);

        // ---- the data: every class has its own string, ending in one finisher
        var classes = new[] { WeaponClass.Slash, WeaponClass.Pierce, WeaponClass.Jab, WeaponClass.Blunt, WeaponClass.None };
        bool dataOk = classes.All(c => WeaponMovesets.Strings[c].Length >= 3 && WeaponMovesets.Strings[c].Last().Finisher
                                       && WeaponMovesets.Strings[c].Count(s => s.Finisher) == 1
                                       && Mathf.IsEqualApprox(WeaponMovesets.Strings[c][0].DmgMult, 1f) && WeaponMovesets.Strings[c][0].ArcDeg == 0f);
        var finishers = classes.Select(c => WeaponMovesets.Strings[c].Last().Name).Distinct().Count();
        float bluntPost = WeaponMovesets.Strings[WeaponClass.Blunt].Sum(s => s.Posture), jabPostPerSwing = WeaponMovesets.Strings[WeaponClass.Jab].Average(s => s.Posture);
        Check(dataOk && finishers == 5 && bluntPost > WeaponMovesets.Strings[WeaponClass.Slash].Sum(s => s.Posture) && jabPostPerSwing < 8f
              && WeaponMovesets.Strings[WeaponClass.Pierce].Last().Lunge >= 2f && WeaponMovesets.Strings[WeaponClass.Jab].Length == 4,
            "combat2 every weapon class has its own string: the first swing keeps the old numbers, the last is a finisher, Blunt breaks posture fastest, Jab is quick and light, Pierce ends in a lunge",
            $"finishers={finishers} blunt posture {bluntPost} jab per swing {jabPostPerSwing:0.0}", "combat2");

        // ---- a real string: three cleaver swings chain from the cancel window, then the string starts over
        EquipLeft(ItemDatabase.StreetCleaver);
        await Frames(3);
        int f0 = P.Combat.StringFollowUps, fin0 = P.Combat.FinishersStarted;
        var slash = await RunString(3);
        await Frames(40);   // past the string window
        var again = await RunString(1);
        Check(slash.SequenceEqual(new[] { "Rising cut", "Return cut", "Cleave" }) && again.SequenceEqual(new[] { "Rising cut" })
              && P.Combat.StringFollowUps - f0 == 2 && P.Combat.FinishersStarted - fin0 == 1,
            "combat2 the cleaver chains Rising cut, Return cut and Cleave from the cancel window; a pause starts the string over",
            $"string={string.Join(" > ", slash)} after pause={string.Join(",", again)}", "combat2");

        // ---- pierce: the finisher lunge drives the body forward
        EquipLeft(ItemDatabase.GuardFlechette);
        await Place(new Vector3(40f, 0.05f, 40f), 0f, 10);
        var start = P.GlobalPosition;
        var pierce = await RunString(3);
        float moved = P.GlobalPosition.DistanceTo(start);
        Check(pierce.Last() == "Driving lunge" && P.Combat.LastLungeDistance >= 1.5f && moved >= 1.5f,
            "combat2 the flechette string ends in a driving lunge that carries the body forward",
            $"string={string.Join(" > ", pierce)} lunge={P.Combat.LastLungeDistance:0.00} m moved={moved:0.00} m", "combat2");

        // ---- posture: hits fill the meter, a full meter breaks the foe, broken foes take more and a finisher crushes
        await Place(new Vector3(40f, 0.05f, 40f), 0f, 10);
        var at = P.GlobalPosition;
        var foe = EnemyAI.Spawn(_main, "cultist", at + new Vector3(0f, 0.05f, -1.3f), 0f);
        foe.PostureOverride = true;   // v10 RAM-12: a cultist is fodder; this checks the elite meter on a test body
        await Frames(4); foe.Freeze_(true);
        foe.Health.MaxHealth = 5000f; foe.Health.Heal(99999f);
        EquipLeft(ItemDatabase.IronMaul);   // one-handed blunt
        var bash = await RunString(1);
        float afterBash = foe.Posture;
        bool bar = foe.PostureBarVisible;
        foe.AddPosture(foe.PostureMax, P);
        bool broke = foe.PostureBroken && foe.State == AiState.Staggered && foe.PostureBreaks == 1;
        float mBroken = EnemyAI.BrokenDamageMult(foe, false);
        float mCrush = EnemyAI.BrokenDamageMult(foe, true);
        await Frames(3);
        bool spent = !foe.PostureBroken && foe.Crushes == 1;
        Check(bash.SequenceEqual(new[] { "Bash" }) && afterBash >= 15f && bar && broke && Mathf.IsEqualApprox(mBroken, Constants.PostureBrokenDamageMult)
              && Mathf.IsEqualApprox(mCrush, Constants.PostureCrushMult) && spent,
            "combat2 weapon hits fill a foe's posture bar; a full bar breaks it into a stagger; broken foes take x1.5 and a finisher crushes for x2.5 and ends the break",
            $"bash posture={afterBash:0} bar={bar} broke={broke} broken x{mBroken} crush x{mCrush} spent={spent}", "combat2");

        // ---- posture drains after a rest
        foe.AddPosture(10f, P);
        float p0 = foe.Posture;
        await Frames((int)((Constants.PostureRegenDelay + 1.5f) * 60));
        Check(p0 > 0f && foe.Posture < p0 * 0.8f, "combat2 posture drains after a short rest without hits", $"{p0:0.0} -> {foe.Posture:0.0}", "combat2");

        // ---- flinch: a hit big enough for its poise interrupts the windup; a parry rocks posture; Hulks never flinch
        foe.Freeze_(false);
        foe.DebugForceWindup();
        int fl0 = foe.Flinches;
        foe.AddPosture(foe.Poise + 1f, P);
        bool flinched = foe.Flinches == fl0 + 1 && foe.State == AiState.Staggered;
        foe.Freeze_(true);
        await Frames(60);
        float before = foe.Posture;
        foe.Parried(0.3f);
        bool parryPosture = foe.Posture - before >= foe.PostureMax * Constants.PostureParryShare - 0.5f || foe.PostureBroken;
        var hulk = EnemyAI.Spawn(_main, "thrall_hulk", at + new Vector3(8f, 0.05f, -8f), 0f);
        await Frames(4);
        hulk.DebugForceWindup();
        hulk.AddPosture(60f, P);
        bool hulkHolds = hulk.Flinches == 0 && hulk.State == AiState.Windup;
        hulk.QueueFree();
        Check(flinched && parryPosture && hulkHolds,
            "combat2 a hit at or over a foe's poise flinches it out of its windup, a parry deals a big share of posture, and a Hulk never flinches",
            $"flinched={flinched} parry posture +{foe.Posture - before:0} hulk state={hulkHolds}", "combat2");

        // ---- backstab: a needle hits a foe's back for double
        EquipLeft(ItemDatabase.ShadowNeedle);
        foe.Health.Heal(99999f);
        float Hit() { float h = foe.Health.Current; return h; }
        async Task<float> StabAt(float yaw)
        {
            foe.GlobalTransform = new Transform3D(new Basis(Vector3.Up, yaw), at + new Vector3(0f, 0.05f, -1.2f));
            foe.DebugFaceYaw(yaw);
            await Frames(50);
            foe.Health.Heal(99999f);
            float h0 = Hit();
            await RunString(1);
            return h0 - foe.Health.Current;
        }
        await Place(at, 0f, 5);
        float front = await StabAt(Mathf.Pi);
        int bs0 = P.Combat.Backstabs;
        float back = await StabAt(0f);
        Check(front > 0f && back >= front * (WeaponMovesets.BackstabMult - 0.1f) && P.Combat.Backstabs == bs0 + 1,
            "combat2 a needle stab in a foe's back deals double", $"front={front:0.0} back={back:0.0}", "combat2");

        // ---- weave: weapon in the left hand, Pyre in the right; pressing the right hand mid-string turns the next swing into Flame arc
        EquipLeft(ItemDatabase.StreetCleaver);
        P.Caster.Assign(Polarity.Thermal, Hand.Right, true);
        await Frames(3);
        foe.GlobalTransform = new Transform3D(new Basis(Vector3.Up, Mathf.Pi), at + new Vector3(0f, 0.05f, -1.3f));
        foe.Host.ClearAll(); foe.Health.Heal(99999f);
        await Place(at, 0f, 5);
        int w0 = P.Weaves, casts0 = P.Caster.CastsFired, hits0 = P.Combat.WeaveHits;
        P.Combat.TryAttack();
        await Frames(4);
        await Tap(InputActions.HandRight, 2);
        bool queued = P.Combat.WeavePending || P.Combat.CurrentWeave == Polarity.Thermal;
        for (int i = 0; i < 120 && P.Combat.CurrentWeave != Polarity.Thermal; i++) await Frame();
        string art = P.Combat.LastStepName;
        await WaitPhase(CombatPhase.Idle, 200);
        ReleaseAll(); await Frames(20);
        bool burning = foe.Host.Has(StatusIds.Burn) || foe.Host.TopThermal() != null;
        Check(P.Weaves == w0 + 1 && queued && art == "Flame arc" && P.Combat.WeaveHits > hits0 && burning && P.Caster.CastsFired == casts0,
            "combat2 weave: pressing the power hand mid-string turns the next swing into that power's weapon art (Pyre: Flame arc sets the foe alight) and no cast fires",
            $"weaves={P.Weaves - w0} art={art} weaveHits={P.Combat.WeaveHits - hits0} burning={burning} casts={P.Caster.CastsFired - casts0}", "combat2");

        // ---- the same press outside a string is an ordinary cast
        await Frames(60);
        int w1 = P.Weaves;
        Check(!P.Combat.InString && !P.Combat.QueueWeave(Polarity.Thermal) && P.Weaves == w1,
            "combat2 outside a weapon string the power hand casts as before (no weave)", $"inString={P.Combat.InString}", "combat2");

        // ---- every power has its own art and its own mark
        var near = EnemyAI.Spawn(_main, "cultist", at + new Vector3(12f, 0.05f, 12f), 0f);
        await Frames(4); near.Freeze_(true);
        var marks = new System.Collections.Generic.List<string>(); bool allOk = true;
        foreach (var p in WeaveArts.Table.Keys)
        {
            near.Host.ClearAll(); near.Health.Heal(999f);
            float heal = WeaveArts.Apply(p, near, P);
            string m = p switch
            {
                Polarity.Thermal => near.Host.Has(StatusIds.Burn) ? "burn" : "",
                Polarity.Kinetic => near.Host.Has(StatusIds.Chilled) ? "chill" : "",
                Polarity.Electrostatic => near.Host.Has(StatusIds.Charged) ? "charged" : "",
                Polarity.Aqua => near.Host.Has(StatusIds.Wet) && heal > 0f ? "wet+mend" : "",
                Polarity.Resonant => near.Host.Has(StatusIds.Detuned) ? "rattled" : "",
                Polarity.Gravitational => PowerSync.Gripped(near.Host) ? "gripped" : "",
                Polarity.Luminous => near.Host.Has(StatusIds.Dazzled) && heal > 0f ? "dazzle+mend" : "",
                _ => "",
            };
            allOk &= m != "";
            marks.Add($"{WeaveArts.Table[p].Name}={m}");
        }
        Check(allOk && WeaveArts.Table.Count == 7 && WeaveArts.Table.Values.Select(a => a.Name).Distinct().Count() == 7
              && WeaveArts.Table.Values.All(a => !StoryLintHit(a.Name) && !StoryLintHit(a.Does)),
            "combat2 all seven powers have their own weave art and leave their own mark (and the names follow the writing rule)",
            string.Join(" ", marks), "combat2");

        // ---- weave arts land on the world too (World chemistry): Flame arc lights grass ahead, Shatter slam freezes water round you
        foe.GlobalPosition = at + new Vector3(30f, 0.05f, 30f); near.GlobalPosition = at + new Vector3(-30f, 0.05f, 30f);
        ElementWorld.Reset();
        await Place(at, 0f, 5);
        EquipLeft(ItemDatabase.StreetCleaver);
        var fwdW = -P.GlobalBasis.Z; fwdW.Y = 0f; fwdW = fwdW.Normalized();
        ElementWorld.Paint(P.GlobalPosition + fwdW * 1.5f, new Vector2(4f, 4f), Surface.Grass);
        P.Combat.TryAttack(); await Frames(3);
        bool wq = P.Combat.QueueWeave(Polarity.Thermal);
        await WaitPhase(CombatPhase.Idle, 200);
        bool grassLit = ElementWorld.Grid.All.Any(c => c.Burning);
        ElementWorld.Reset();
        await Frames(40);
        ElementWorld.Paint(P.GlobalPosition, new Vector2(5f, 5f), Surface.Water);
        P.Combat.TryAttack(); await Frames(3);
        bool wq2 = P.Combat.QueueWeave(Polarity.Kinetic);
        await WaitPhase(CombatPhase.Idle, 200);
        int ice = ElementWorld.Grid.All.Count(c => c.Now == Surface.Ice);
        ElementWorld.Reset();
        Check(wq && grassLit && wq2 && ice >= 4 && P.Combat.WeaveWorldCells > 0,
            "combat2 weave arts reach the world: Flame arc sets the grass ahead alight and Shatter slam freezes the water around you",
            $"lit={grassLit} ice cells={ice} cells touched={P.Combat.WeaveWorldCells}", "combat2");

        // ---- the four casts back by Oriid's card (12/03): crouched casts Load / Shroud / Weld prop, and Careless flare
        P.Inventory.Unequip(Remiris.Inventory.EquipSlot.LeftHand); P.Inventory.Unequip(Remiris.Inventory.EquipSlot.RightHand);
        near.GlobalPosition = at + new Vector3(0f, 0.05f, -6f); near.Host.ClearAll(); near.Health.Heal(999f);
        foe.GlobalPosition = at + new Vector3(30f, 0.05f, 30f);
        await Place(at, 0f, 5);
        var alt0 = P.Caster.AltCastHeld;
        P.Caster.AltCastHeld = () => true;
        async Task<string> CrouchCast(Polarity p, float hold = 0.2f)
        {
            P.Energy.DebugRefill(); P.Caster.CancelCharge();
            P.Caster.Assign(p, Hand.Right, true); await Frames(3);
            P.AimAt(near.GlobalPosition + Vector3.Up * 1.0f); await Frames(2);
            int f0 = P.Caster.CastsFired;
            Input.ActionPress(InputActions.HandRight);
            int n = 0; while (P.Caster.ChargeFor(Hand.Right) < hold && n++ < 240) { P.AimAt(near.GlobalPosition + Vector3.Up * 1.0f); await Frame(); }
            Input.ActionRelease(InputActions.HandRight);
            for (int i = 0; i < 30 && P.Caster.CastsFired == f0; i++) await Frame();
            await Frames(10);
            return P.Caster.LastAbility;
        }
        float hpNear = near.Health.Current;
        string loadAb = await CrouchCast(Polarity.Electrostatic);
        bool loaded = loadAb == "elec_load" && near.Host.Has(StatusIds.Charged) && near.Health.Current >= hpNear - 0.01f;
        string shroudAb = await CrouchCast(Polarity.Luminous);
        bool shrouded = shroudAb == "light_shroud" && FieldZone.Active.Any(z => z.Kind == FieldZoneKind.LuminousShroud);
        near.Host.ClearAll();
        string weldAb = await CrouchCast(Polarity.Resonant);
        bool welded = weldAb == "res_weld_prop" && near.Host.Has(StatusIds.Bound);
        near.Host.Remove(StatusIds.Bound);
        P.Caster.AltCastHeld = () => false;
        string normalAb = await CrouchCast(Polarity.Electrostatic);
        P.Caster.AltCastHeld = alt0;
        bool careless = P.Caster.HasAbility("light_careless") && ElementAbilities.Table.Values.SelectMany(l => l).Where(x => x.Id is "elec_load" or "light_shroud" or "light_careless" or "res_weld_prop").All(x => x.UnlockedAtStart);
        Check(loaded && shrouded && welded && normalAb != "elec_load" && careless,
            "combat2 the four casts are back (Oriid 12/03): crouched Volt loads charge without harm, crouched Dawnlight drops a Shroud, crouched Thrum welds a foe in place, standing casts are unchanged, Careless flare is on",
            $"load={loadAb}/{loaded} shroud={shroudAb}/{shrouded} weld={weldAb}/{welded} standing={normalAb} careless={careless}", "combat2");

        foe.QueueFree(); near.QueueFree();
        P.Caster.CancelCharge();
        DebugSettings.UnlimitedPowers = unlimited;
        ReleaseAll();
        await Frames(5);
    }
}
