using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Characters;
using Remiris.Combat;
using Remiris.Field;
using Remiris.Items;
using Remiris.Shared;
using Remiris.Story;
using Remiris.Systems;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>The fruit perks as build choices (12/29, Systems/Builds): every rule is checked with real swings, casts, parries
/// and deaths, with the perk and without it. Tag: builds.</summary>
public partial class CoreLoopTest
{
    static void Perks(params string[] ids) { WorldState.Set(Growth.FruitTakenKey, string.Join(",", ids)); Builds.Reset(); }

    async Task<EnemyAI> BuildFoe(Vector3 off, string def = "cultist", float health = 5000f)
    {
        var f = EnemyAI.Spawn(_main, def, P.GlobalPosition + off, 0f);
        await Frames(3);
        f.Freeze_(true); f.Health.Rescale(health);
        return f;
    }

    /// <summary>Opens a fresh string on the foe with one light blow; the health it cost.</summary>
    async Task<float> OneBlow(EnemyAI foe, int swings = 1)
    {
        await WaitPhase(CombatPhase.Idle, 200); await Frames(40);
        float hp0 = foe.Health.Current;
        await RunString(swings);
        return hp0 - foe.Health.Current;
    }

    async Task BuildsTests()
    {
        const string T = "builds";
        ReleaseAll();
        bool child = P.ChildMode, god = P.Health.GodMode, unlimited = DebugSettings.UnlimitedPowers;
        string taken0 = WorldState.Get(Growth.FruitTakenKey);
        var over0 = P.CombatOverride; P.CombatOverride = () => true;
        P.SetChildMode(false); P.Health.GodMode = false; DebugSettings.UnlimitedPowers = false;
        P.Lock.Release("builds");
        PowerSync.Reset(); PowerFinishers.Reset(); Affinity.Reset();
        P.Energy.DebugRefill(); P.Health.Heal(9999f);
        await Place(new Vector3(70f, 0.05f, 70f), 0f, 12);
        var spawned = new List<EnemyAI>();
        async Task<EnemyAI> Foe(Vector3 off, string def = "cultist", float hp = 5000f) { var f = await BuildFoe(off, def, hp); spawned.Add(f); return f; }
        void ClearFoes() { foreach (var f in spawned) if (IsInstanceValid(f)) f.QueueFree(); spawned.Clear(); }
        void See(EnemyAI f) { f.Sense.Awareness = 1f; f.Sense.Sees = true; }

        // ---- the data: 42 perks, each a rule or a trade, and an old save's perks give their fruit back
        var errs = FruitTree.Validate();
        Perks("loose_grip.easy_swing", "pyre.kindle", "pyre.fever");
        Check(errs.Count == 0 && FruitTree.Perks.Count == 42 && FruitTree.Perks.Values.All(p => p.Rule || p.Mods.Count >= 2) && Growth.FruitTaken.Length == 1 && Growth.HasPerk("pyre.fever"),
            "Builds: all 42 fruit perks are a rule or a trade (no plain bonus left), and perks from an old save hand their fruit back",
            $"errs=[{string.Join("; ", errs.Take(3))}] perks={FruitTree.Perks.Count} rules={Builds.Rules.Count} kept={string.Join(",", Growth.FruitTaken)}", T);

        // ---- one-handed blade
        EquipLeft(ItemDatabase.StreetCleaver); await Frames(3);
        var foe = await Foe(new Vector3(0f, 0f, -1.5f)); See(foe);
        Perks(); float plain = await OneBlow(foe);
        Perks("loose_grip.glass_edge"); See(foe); float glass = await OneBlow(foe);
        P.DebugGuard(false, false);
        Remiris.Core.CombatAssists.Drop();
        bool noBlock = Builds.NoBlock(P);
        Perks("dawnlight.no_shadow"); See(foe); foe.Host.SetTimed(StatusIds.Revealed, 1, 20f); int stabs = P.Combat.Backstabs; await OneBlow(foe); bool front = P.Combat.Backstabs > stabs; foe.Host.ClearAll();
        Perks("hoarfrost.glass_winter"); foe.Host.SetTimed(StatusIds.Frozen, 1, 20f); float iced = await OneBlow(foe); foe.Host.ClearAll();   // frozen: no sync strike adds to it
        Perks(); foe.Host.SetTimed(StatusIds.Frozen, 1, 20f); float icedPlain = await OneBlow(foe); foe.Host.ClearAll();
        Check(plain > 5f && Near(glass / plain, Constants.PerkGlassEdge, 0.05f) && noBlock && front && Near(iced / icedPlain, Constants.PerkGlassWinter, 0.05f),
            "Builds: Glass Edge hits 60% harder with no block, No Shadow stabs any dazzled or revealed foe in the back, Glass Winter doubles hits on frozen foes",
            $"plain={plain:0.0} glass={glass:0.0} noBlock={noBlock} backstab={front} iced={icedPlain:0.0}->{iced:0.0}", T);

        // First Blood (on top of the ambush every player has, EnemyAI.Ambush) / Vanish
        var post = await Foe(new Vector3(20f, 0f, -1.7f), "thrall_warden"); post.Freeze_(false); post.StandWatch(P, new[] { post.GlobalPosition }, 0f);
        float Ambush(params string[] perks) { Perks(perks); return EnemyAI.Ambush(post, P, 10f, post.Health) is { foe: not null } a ? a.damage : 0f; }
        float ambush = Ambush(), first = Ambush("stealth.first_blood");   // the rule itself: a swing lands on the head or the body by chance
        post.QueueFree();
        Perks("stealth.first_blood", "stealth.vanish");
        See(foe); float seen = await OneBlow(foe);
        var quiet = await Foe(new Vector3(6f, 0f, 0f)); quiet.Sense.Reset(); quiet.Health.Damage(99999f, P);
        bool gone = Builds.Unseen(P) && ((IStealthTarget)P).Hidden && !P.Hidden;
        await Frames((int)(Constants.PerkVanishSeconds * 60f) + 30); bool back = !Builds.Unseen(P);
        Check(ambush > 10f && Near(first / ambush, Constants.PerkFirstBlood, 0.01f) && Near(seen, plain, 1f) && gone && back,
            "Builds: First Blood makes an ambush four times as hard, and Vanish hides you for a moment after an unseen kill",
            $"ambush={ambush:0.0} with First Blood={first:0.0} aware={seen:0.0}/{plain:0.0} gone={gone} back={back}", T);

        // Red Thread, Know Thy Foe, Polymath
        WorldState.Set(Builds.FoeStudyKey + "cultist", 0);
        Perks("loose_grip.red_thread", "study.know_thy_foe"); await Frames(2);
        for (int i = 0; i < 5; i++) { var f = await Foe(new Vector3(8f + i, 0f, 8f)); f.Health.Damage(99999f, P); }
        int thread = Builds.Thread, studied = Builds.Studied(foe);
        See(foe); float threaded = await OneBlow(foe);
        float want = (1f + 5 * Constants.PerkThreadPerKill) * (1f + 5 * Constants.PerkFoeStudy);
        P.Health.Damage(1f, foe); bool cut = Builds.Thread == 0;
        Perks("study.polymath", "pyre.fever", "volt.live_wire"); bool wide = Near(Builds.PolymathMult, 1f + 3 * Constants.PerkPolymath, 0.001f) && Near(P.Caster.ScalePower(10f) / 10f / (P.Caster.PowerDualActive || P.Caster.SelectedFor(Hand.Left) == P.Caster.SelectedFor(Hand.Right) ? Constants.DualPowerDamage : 1f), Builds.PolymathMult, 0.01f);
        WorldState.Set(Builds.FoeStudyKey + "cultist", 0);
        Check(thread == 5 && studied == 5 && Near(threaded / plain, want, 0.05f) && cut && wide,
            "Builds: Red Thread grows with every kill until a hit cuts it, Know Thy Foe learns each kind for good, Polymath pays by lines of the tree",
            $"thread={thread} studied={studied} hit x{threaded / plain:0.00} (want {want:0.00}) cut={cut} polymath={wide}", T);

        // Gather In, Shared Weight, White Heat, Kindling
        var mid = await Foe(new Vector3(-4.5f, 0f, -1f)); See(mid);   // west: the floor ends to the east
        Perks("draw.gather_in", "draw.shared_weight"); See(foe); PowerSync.Reset();
        float d0 = mid.GlobalPosition.DistanceTo(P.GlobalPosition), mhp = mid.Health.Current;
        int fin0 = P.Combat.FinishersLanded; int hauled = mid.Reactions.GetValueOrDefault("hauled");
        void Loose() { if (P.Combat.CurrentStep.Finisher && P.Combat.Phase != CombatPhase.Idle) mid.Freeze_(false); }   // it stands where it was put until the last swing, so it can't walk out of reach
        GetTree().PhysicsFrame += Loose;
        await OneBlow(foe, WeaponMovesets.For(P.Combat.Weapon).Length);
        GetTree().PhysicsFrame -= Loose;
        float d1 = mid.GlobalPosition.DistanceTo(P.GlobalPosition); bool haul = mid.Reactions.GetValueOrDefault("hauled") > hauled;
        PowerSync.Grip(foe.Host); PowerSync.Grip(mid.Host); mhp = mid.Health.Current; foe.Health.Damage(100f, P); float shared = mhp - mid.Health.Current;
        Check(haul && d1 < d0 - 1f && Near(shared, 50f, 1f),
            "Builds: Gather In drags a foe to you on a string's last hit, and Shared Weight passes half of any hit between foes in Draw's grip",
            $"haul={haul} finishers={P.Combat.FinishersLanded - fin0} last={P.Combat.LastStepName} mid={mid.State}/{string.Join(",", mid.Reactions.Select(x => x.Key + x.Value))} distance {d0:0.0}->{d1:0.0} shared={shared:0.0} of 100", T);
        Perks("pyre.white_heat", "pyre.kindling"); await Frames(2); foe.Host.ClearAll(); See(foe); await OneBlow(foe); bool lit = foe.Host.Has(StatusIds.Burn);
        ClearFoes(); await Frames(3);
        var a = await Foe(new Vector3(0f, 0f, -10f), "cultist", 30f); var b = await Foe(new Vector3(3f, 0f, -10f), "cultist", 30f); var c3 = await Foe(new Vector3(6f, 0f, -10f), "cultist", 30f); var d4 = await Foe(new Vector3(20f, 0f, -10f), "cultist", 30f);
        a.Host.SetTimed(StatusIds.Burn, 1, 5f); int bursts = Builds.Bursts; a.Health.Damage(999f, P); await Frames(60);
        bool chain = b.Health.IsDead && c3.Health.IsDead && !d4.Health.IsDead && Builds.Bursts - bursts == 3;
        Check(lit && chain, "Builds: White Heat sets the foe alight on every weapon hit, and Kindling's bursts chain from one burning body to the next",
            $"lit={lit} chain={chain} bursts={Builds.Bursts - bursts} far one alive={!d4.Health.IsDead}", T);
        ClearFoes(); await Frames(3);

        // ---- the price of a cast
        float Cost(Polarity p) { P.Energy.DebugRefill(); float e = P.Energy.Energy; P.Energy.TrySpend(p, 10f); return e - P.Energy.Energy; }
        Perks(); P.Health.Heal(9999f); P.Afflictions.Clear();
        float baseCost = Cost(Polarity.Thermal);
        Perks("pyre.fever", "hoarfrost.glass_winter"); float php = P.Health.Current; float fever = Cost(Polarity.Thermal), paid = php - P.Health.Current;
        P.Health.SetCurrent(1f); bool refuses = !P.Energy.TrySpend(Polarity.Thermal, 10f) && P.Health.Current >= 1f; P.Health.Heal(9999f);
        Perks("pyre.white_heat"); float dear = Cost(Polarity.Kinetic), same = Cost(Polarity.Electrostatic);
        Perks("aqua.rain_child"); float dry = Cost(Polarity.Thermal); Cost(Polarity.Aqua); float soaked = Cost(Polarity.Thermal); bool silent = Builds.Noise(P, 6f) == 0f; P.Afflictions.Clear();
        Perks("thrum.third_note"); Cost(Polarity.Thermal); Cost(Polarity.Kinetic); float third = Cost(Polarity.Aqua); float after = Builds.PowerMult(P.Caster); float fourth = Cost(Polarity.Thermal);
        Check(baseCost > 5f && fever < 0.01f && Near(paid, 10f * Constants.PerkFeverHealth, 0.01f) && refuses && Near(dear, baseCost * 2f, 0.1f) && Near(same, baseCost, 0.1f)
              && Near(dry, baseCost * 1.25f, 0.1f) && Near(soaked, baseCost * 0.5f, 0.1f) && silent && third < 0.01f && Near(after, 2f, 0.01f) && Near(fourth, baseCost, 0.1f),
            "Builds: Fever pays for Pyre in health (even past Glass Winter's price) and never the last of it, White Heat and Rain Child move other prices, Third Note's third power is free and doubled",
            $"base={baseCost:0.0} fever={fever:0.0}/hp {paid:0.0} refuses={refuses} opposed={dear:0.0} volt={same:0.0} dry={dry:0.0} soaked={soaked:0.0} silent={silent} third={third:0.0} x{after:0.0} then {fourth:0.0}", T);
        Perks("dawnlight.martyrs_lamp"); P.Health.SetCurrent(P.Health.MaxHealth * 0.5f); float lamp = Builds.PowerMult(P.Caster); float h0 = P.Health.Current; P.Health.Heal(10f); float half = P.Health.Current - h0;
        Perks("aqua.overflow"); P.Health.Heal(9999f); P.Energy.DebugRefill(); P.Energy.TrySpendEnergy(50f); float en = P.Energy.Energy; P.Health.Heal(20f); float spill = P.Energy.Energy - en;
        Perks("hoarfrost.still_heart"); await Frames(80); P.Movement.ForceStand(); bool still = Builds.NoticeMult() < 1f; Cost(Polarity.Thermal); bool twice = Near(Builds.PowerMult(P.Caster), 2f, 0.01f);
        Perks("dawnlight.white_out", "thrum.loud_soul"); await Frames(2);
        EquipNothing(); P.Caster.Unlocked.Add(Polarity.Luminous); P.Caster.Assign(Polarity.Luminous, Hand.Right, true); P.Energy.DebugRefill();
        var glare = await Foe(new Vector3(0f, 0f, -6f)); P.AimAt(glare.GlobalPosition + Vector3.Up * 1.1f); await Frames(2);
        Input.ActionPress(Remiris.Core.InputActions.HandRight); await Frames(12); Input.ActionRelease(Remiris.Core.InputActions.HandRight); await Frames(6);
        bool white = Builds.Unseen(P) && glare.Host.Has(StatusIds.Dazzled), loud = Near(P.NoiseRadius, Constants.PerkLoudRadius, 0.1f);
        Check(Near(lamp, 1f + Constants.PerkLampMax * 0.5f, 0.02f) && Near(half, 5f, 0.1f) && Near(spill, 10f * P.Energy.PoolScale, 0.6f) && still && twice && white && loud,
            "Builds: Martyr's Lamp trades healing for power near death, Overflow turns spare healing into Ramiri, Still Heart doubles the next cast, a real Dawnlight cast whites out, Loud Soul is heard",
            $"lamp x{lamp:0.00} heal 10->{half:0.0} spill={spill:0.0} still={still} twice={twice} whiteout={white} loud={loud} ({P.NoiseRadius:0})", T);
        ClearFoes(); await Frames(80);

        // ---- dodge, charge, water
        Perks("volt.live_wire", "volt.storm_conductor", "hoarfrost.cold_trail"); await Frames(2);
        var w1 = await Foe(new Vector3(1.6f, 0f, 0.6f)); var w2 = await Foe(new Vector3(-1.6f, 0f, 0.6f)); var w3 = await Foe(new Vector3(9f, 0f, 0f));
        int cold = HeatWave.All.Count(x => x.Sign < 0); bool dodged = P.TryDodge(Vector2.Zero); await Frames(20);
        bool wired = w1.Host.Has(StatusIds.Charged) && w2.Host.Has(StatusIds.Charged) && !w3.Host.Has(StatusIds.Charged), trail = HeatWave.All.Count(x => x.Sign < 0) > cold;
        w3.Host.Apply(StatusIds.Charged); float w3hp = w3.Health.Current; PowerSync.Strike(P, w1, 40f); float arc = w3hp - w3.Health.Current;
        bool spent = !w1.Host.Has(StatusIds.Charged) && !w3.Host.Has(StatusIds.Charged);
        Perks("aqua.one_water"); foreach (var w in new[] { w1, w2, w3 }) { w.Host.ClearAll(); w.Host.SetTimed(StatusIds.Wet, 1, 20f); }
        w1.Host.SetTimed(StatusIds.Detuned, 1, 5f); await Frames(30);
        bool shares = w2.Host.Has(StatusIds.Detuned) && w2.Host.Active[StatusIds.Detuned].Remaining <= 5f;
        Check(dodged && wired && trail && Near(arc, 20f, 1f) && spent && shares,
            "Builds: Live Wire charges foes you dodge past, Cold Trail leaves frost, Storm Conductor sets off every charged foe near, One Water shares a mark between soaked foes",
            $"dodged={dodged} wired={wired} trail={trail} arc={arc:0.0} spent={spent} shares={shares}", T);
        ClearFoes(); await Frames(70);

        // ---- two weapons
        await Place(new Vector3(70f, 0.05f, 70f), 0f, 12);
        EquipLeft(ItemDatabase.StreetCleaver);
        P.Inventory.TryAdd(ItemDatabase.Create(ItemDatabase.GuardFlechette));
        var second = P.Inventory.Items.First(i => i.Item.Def.Id == ItemDatabase.GuardFlechette).Item; P.Inventory.EquipTo(second, Remiris.Inventory.EquipSlot.RightHand); await Frames(5);
        bool dual = P.DualWielding && P.Combat.DualWield;
        foe = await Foe(new Vector3(0f, 0f, -1.5f)); See(foe);
        Perks(); float twoPlain = await OneBlow(foe);
        Perks("dual_wield.echo_blade", "dual_wield.blood_tempo"); P.Health.SetCurrent(50f); var hits = new List<float>(); for (int i = 0; i < 3; i++) { See(foe); hits.Add(await OneBlow(foe)); }
        float gained = P.Health.Current - 50f; float hpT = P.Health.Current; P.Health.Damage(10f, foe); float took = hpT - P.Health.Current;
        Perks("dual_wield.twin_marks"); foe.Host.ClearAll(); foe.Host.Apply(StatusIds.Charged, 3); int st = foe.Host.Stacks(StatusIds.Charged); PowerSync.Strike(P, foe, 20f); bool stays = foe.Host.Stacks(StatusIds.Charged) == st;
        Check(dual && Near(hits[0], twoPlain, 1f) && Near(hits[2], twoPlain * 2f, 2f) && Near(gained, 3 * Constants.PerkTempoHeal, 0.6f) && took > 10f * 1.1f && stays,
            "Builds: with two weapons Echo Blade's third blow lands twice, Blood Tempo heals on every blow and costs defence, Twin Marks keeps the mark after a sync strike",
            $"dual={dual} plain={twoPlain:0.0} blows={string.Join("/", hits.Select(x => x.ToString("0.0")))} healed={gained:0.0} took={took:0.0} of 10 stays={stays} ({st})", T);
        ClearFoes(); await Frames(3);

        // ---- the two-handed heavy
        EquipLeft(ItemDatabase.IronMaul); if (P.Inventory.HandWith(ItemDatabase.IronMaul) is { } slot) P.Inventory.TwoHand(slot); await Frames(5);
        foe = await Foe(new Vector3(0f, 0f, -1.6f)); See(foe); var by = await Foe(new Vector3(0f, 0f, -5.5f)); See(by);
        Perks("tight_grip.aftershock", "tight_grip.overcommit"); P.Health.Heal(9999f); await Frames(30);
        float byHp = by.Health.Current, fHp = foe.Health.Current;
        float braced = 0f; bool charging = false;
        Input.ActionPress(Remiris.Core.InputActions.HandRight);
        for (int i = 0; i < 400 && P.Combat.MaulCharge < 0.99f; i++) { await Frame(); if (i == 10) { charging = P.Combat.MaulCharging; float x = P.Health.Current; P.TakeHit(20f, Vector3.Right * 5f, foe); braced = x - P.Health.Current; } }
        Input.ActionRelease(Remiris.Core.InputActions.HandRight); await WaitPhase(CombatPhase.Recover, 200); await Frames(3);
        float quake = byHp - by.Health.Current, blow = fHp - foe.Health.Current; bool rattled = by.Host.Has(StatusIds.Detuned);
        Check(charging && braced > 0f && braced <= 10.01f && blow > 20f && quake > 5f && rattled,
            "Builds: Overcommit halves a blow taken in a two-handed wind-up, and a full heavy's Aftershock hurts and rattles the foes around",
            $"charging={charging} braced={braced:0.0} of 20 blow={blow:0.0} quake={quake:0.0} rattled={rattled}", T);
        ClearFoes(); await Frames(60);

        // ---- guard, last stand, waves, dread
        EquipLeft(ItemDatabase.StreetCleaver); await Frames(5);
        foe = await Foe(new Vector3(0f, 0f, -1.5f)); See(foe);
        Perks("guard_parry.mirror_guard", "guard_parry.returned_blow"); P.Health.Heal(9999f); P.Energy.DebugRefill(); P.Energy.TrySpendEnergy(60f); en = P.Energy.Energy; fHp = foe.Health.Current;
        P.DebugGuard(false, true); P.TakeHit(12f, Vector3.Zero, foe); float ram = P.Energy.Energy - en, returned = fHp - foe.Health.Current;
        en = P.Energy.Energy; P.DebugGuard(true, false, 1f); P.TakeHit(12f, Vector3.Zero, foe); float drain = en - P.Energy.Energy;
        P.Energy.DebugRestoreHeld(0f, 30f, 1); P.DebugGuard(true, false, 1f); float g0 = P.Health.Current; P.TakeHit(12f, Vector3.Zero, foe); float through = g0 - P.Health.Current;
        P.DebugGuard(false, false); g0 = P.Health.Current; P.TakeHit(12f, Vector3.Zero, foe); float open = g0 - P.Health.Current; await Frames(120);   // past the parry window and River Step's
        var guard0 = P.Health.LethalGuard; P.Health.LethalGuard = null;
        Perks("guard_parry.stand_fast"); await Frames(2); P.Health.Damage(9999f, foe); bool stood = !P.Health.IsDead && Near(P.Health.Current, 1f, 0.5f) && Builds.StandFastReady; See(foe); foe.Health.Heal(9999f); float strike = await OneBlow(foe); bool once = Builds.StandFastSpent && !Builds.StandFastReady;
        P.Health.LethalGuard = guard0; P.Health.Heal(9999f);
        Check(Near(ram, Constants.PerkMirrorGain * P.Energy.PoolScale, 0.6f) && returned > 30f && drain > 1f && open > 5f && Near(through, open, 0.1f) && stood && Near(strike / plain, Constants.PerkStandFastHit, 0.3f) && once,
            "Builds: a parry gives Ramiri and throws the blow back, a block drains Ramiri and fails with none, Stand Fast survives one killing blow a fight and strikes five times as hard",
            $"parry +{ram:0.0} returned={returned:0.0} block -{drain:0.0} empty block took {through:0.0}, no block {open:0.0} stood={stood} strike x{strike / plain:0.0} once={once}", T);
        ClearFoes(); await Frames(3);
        var wa = await Foe(new Vector3(0f, 0f, -8f), "thrall_warden"); var wb = await Foe(new Vector3(3f, 0f, -8f), "thrall_warden"); var wc = await Foe(new Vector3(-3f, 0f, -8f), "thrall_warden");
        Perks("thrum.standing_wave"); PowerSync.Rattle(wb.Host); wa.ForceBreak(2f); bool wave = wa.PostureBroken && wb.PostureBroken && !wc.PostureBroken;
        ClearFoes(); await Frames(3);
        foe = await Foe(new Vector3(0f, 0f, -1.5f), "cultist", 5000f); See(foe); var coward = await Foe(new Vector3(3f, 0f, -4f)); var brave = await Foe(new Vector3(-3f, 0f, -4f), "thrall");
        Perks("speech.dread_name"); int len = WeaponMovesets.For(P.Combat.Weapon).Length; await OneBlow(foe, len - 1 > 0 ? 1 : 1); await Frames(40);
        for (int i = 0; i < len; i++)
        {   // the last hit of the string is the one that kills
            bool ok = false; for (int f = 0; f < 120 && !ok; f++) { ok = P.Combat.TryAttack(); if (!ok) await Frame(); }
            if (P.Combat.CurrentStep.Finisher) foe.Health.SetCurrent(1f);
            await Frame();
        }
        await WaitPhase(CombatPhase.Idle, 200);
        bool ran = Morale.Of(coward).Fleeing, held = !Morale.Of(brave).Fleeing;
        Check(wave && foe.Health.IsDead && ran && held,
            "Builds: Standing Wave breaks every rattled foe when one guard breaks, and Dread Name sends Cultists running from a finisher while thralls hold",
            $"wave={wave} dead={foe.Health.IsDead} cultist ran={ran} thrall held={held}", T);
        ClearFoes(); await Frames(3);

        // ---- trades and a tied weave
        Perks(); await Frames(20); float pool = P.Energy.MaxEnergy, hpMax = P.Health.MaxHealth;
        Perks("volt.overclock", "study.both_ends", "speech.captains_voice"); await Frames(20);
        bool trades = Near(P.Energy.MaxEnergy, pool * 0.5f, 0.5f) && Near(Growth.RegenMult, 3f, 0.01f) && Near(P.Health.MaxHealth, hpMax * 0.75f, 0.5f) && Growth.XpMult >= 2f && Near(FruitTree.Bonus("companion_damage"), 1f, 0.01f) && Near(Growth.StatDamageMult(null) , 0.75f * StatPlain(), 0.01f);
        Perks("loose_grip.open_hand"); bool free = Builds.FreeWeave(P) == P.Combat.NextIsLast;
        P.SetChildMode(true); Perks("loose_grip.red_thread", "aqua.overflow"); bool kid = !Builds.FreeWeave(P) && !Builds.NoBlock(P); P.SetChildMode(false);
        Check(trades && free && kid, "Builds: Overclock, Both Ends and Captain's Voice each give a lot and take something back; the child has no perks",
            $"pool {pool:0}->{P.Energy.MaxEnergy:0} trades={trades} free={free} child={kid}", T);
        float StatPlain() { var keep = WorldState.Get(Growth.FruitTakenKey); WorldState.Set(Growth.FruitTakenKey, ""); float m = Growth.StatDamageMult(null); WorldState.Set(Growth.FruitTakenKey, keep); return m; }

        // ---- put it all back
        ReleaseAll(); WorldState.Set(Growth.FruitTakenKey, taken0); Builds.Reset();
        PowerSync.Reset(); PowerFinishers.Reset(); Affinity.Reset();
        P.CombatOverride = over0; P.SetChildMode(child); P.Health.GodMode = god; DebugSettings.UnlimitedPowers = unlimited;
        P.Afflictions.Clear();
        P.Inventory.Unequip(Remiris.Inventory.EquipSlot.RightHand); EquipLeft(ItemDatabase.StreetCleaver); P.Caster.ResetSets();
        await Frames(20); P.Health.Heal(9999f); P.Energy.DebugRefill();
    }

    void EquipNothing() { P.Inventory.Unequip(Remiris.Inventory.EquipSlot.LeftHand); P.Inventory.Unequip(Remiris.Inventory.EquipSlot.RightHand); }
}
