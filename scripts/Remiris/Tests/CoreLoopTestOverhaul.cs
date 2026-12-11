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

/// <summary>Combat overhaul (Oriid playtest 12/10): martial styles and the kit, damage types per attack, body-part hit zones
/// and their effects, the melee line check, the attack magnet, lock-on candidates, the detailed dummy.
/// Tag: overhaul.</summary>
public partial class CoreLoopTest
{
    async Task OverhaulTests()
    {
        ReleaseAll();
        Kit.Reset();
        var at = new Vector3(-60f, 0.05f, 60f);
        await Place(at, 0f, 10);

        // ---- data: three styles, each a fist string ending in one finisher, an art, a passive; weapon steps carry types
        bool styles = MartialStyles.All.Length == 3 && MartialStyles.All.All(s => s.Fists.Length >= 3 && s.Fists[^1].Step.Finisher
            && s.Fists.Count(m => m.Step.Finisher) == 1 && s.Art.Step.Name.Length > 0 && s.Passive.Length > 0);
        bool types = MartialStyles.WeaponHeavy(WeaponClass.Slash).type == DamageType.Pierce && MartialStyles.WeaponHeavy(WeaponClass.Pierce).line == StrikeLine.Low
            && MartialStyles.WeaponHeavy(WeaponClass.Jab).line == StrikeLine.Hand && MartialStyles.WeaponStep(WeaponClass.Blunt, 0, false).type == DamageType.Blunt;
        bool neutral = Kit.Primary == MartialStyles.River && MartialStyles.River.WeaponTime == 1f && MartialStyles.River.WeaponDmg == 1f && MartialStyles.River.WeaponPosture == 1f;
        Check(styles && types && neutral,
            "overhaul three martial styles with fist strings, arts and passives; attacks carry damage types (sword heavy thrusts, spear heavy sweeps low, knife heavy cuts the hand); the default hands style leaves weapon numbers alone",
            $"styles={styles} types={types} neutral={neutral}", "overhaul");

        // ---- kit: set, swap (the other slot's style swaps), the page puts a style in the slot being edited
        Kit.Set(true, MartialStyles.Lantern.Id);
        bool set = Kit.PrimaryId == "lantern" && Kit.SecondaryId == "stone";
        Kit.Set(true, MartialStyles.Stone.Id);
        bool swapByPick = Kit.PrimaryId == "stone" && Kit.SecondaryId == "lantern";
        P.SwapStyles();
        bool swapped = Kit.PrimaryId == "lantern" && Kit.SecondaryId == "stone";
        var page = P.PauseUi?.KitUi;
        bool pageOk = false;
        if (page != null)
        {
            page.Open(); page.SetSlot(false); page.Pick(MartialStyles.River.Id);
            pageOk = Kit.SecondaryId == "river" && page.Rows.Count == 3 && page.Detail.Text.Contains("Wrist breaker");
            page.Close();
        }
        Kit.Reset();
        Check(set && swapByPick && swapped && pageOk,
            "overhaul the kit holds two styles, putting the other slot's style in swaps them, Down + Strike swaps, and PAUSE > KIT edits either slot",
            $"set={set} swapPick={swapByPick} swap={swapped} page={pageOk}", "overhaul");

        // ---- hit zones on a plain body (the dummy): high = head, body = torso, low = legs, hand = an arm, a blow from the side = the arm
        var dummy = GD.Load<PackedScene>("res://scenes/dummy.tscn").Instantiate<TrainingDummy>();
        dummy.Name = "OverhaulDummy"; dummy.Freeze = true;
        _main.AddChild(dummy);
        dummy.GlobalTransform = new Transform3D(Basis.Identity, at + new Vector3(0f, 0f, -1.5f));
        await Frames(3);
        var from = at;
        var high = HitZones.Resolve(dummy, from, 1.8f, StrikeLine.High).part;
        var mid = HitZones.Resolve(dummy, from, 1.8f, StrikeLine.Mid).part;
        var low = HitZones.Resolve(dummy, from, 1.8f, StrikeLine.Low).part;
        var hand = HitZones.Resolve(dummy, from, 1.8f, StrikeLine.Hand).part;
        var side = HitZones.Resolve(dummy, dummy.GlobalPosition + new Vector3(1.5f, 0f, 0f), 1.8f, StrikeLine.Mid).part;
        var kid = HitZones.Resolve(dummy, from, 1.0f, StrikeLine.Mid).part;   // a short attacker's body blow lands low
        Check(high == BodyPart.Head && mid == BodyPart.Torso && low == BodyPart.Legs && DamageTypes.IsArm(hand) && DamageTypes.IsArm(side) && kid == BodyPart.Legs,
            "overhaul body-part zones: a high blow meets the head, a body blow the torso, a low blow the legs, a hand strike an arm, a body blow from the side the arm, and a short attacker's body blow the legs",
            $"high={high} mid={mid} low={low} hand={hand} side={side} kid={kid}", "overhaul");

        // ---- the detailed dummy: a figure, not a pill
        Check(dummy.ModelParts >= 25 && dummy.GetNodeOrNull<Node3D>("Model/HeadSack") != null && dummy.GetNodeOrNull<MeshInstance3D>("Body")?.Visible == false,
            "overhaul the training dummy is a straw-and-timber figure (stand, post, legs, torso plate, arms, sack head), not a pill",
            $"parts={dummy.ModelParts}", "overhaul");

        // ---- rigged foes: the zones follow the skeleton's bones
        var rigged = EnemyAI.Spawn(_main, "cultist", at + new Vector3(4f, 0.05f, -1.5f), Mathf.Pi);
        rigged.Freeze_(true);
        await Frames(6);
        var sk = HitZones.SkeletonOf(rigged);
        bool bones = sk == null || HitZones.ZonesOf(rigged).Count >= 6 && HitZones.Resolve(rigged, rigged.GlobalPosition + rigged.Forward * 1.5f, 1.8f, StrikeLine.High).part == BodyPart.Head;
        Check(bones, "overhaul a rigged foe's zones come from its bones (head, torso, both arms, both legs) and a high blow meets its head",
            $"skeleton={(sk != null)} zones={HitZones.ZonesOf(rigged).Count}", "overhaul");

        // ---- part effects on fodder: legs hobble, a blunt head blow dazes, the weapon arm weakens and a hand strike stops a swing
        var foe = EnemyAI.Spawn(_main, "thrall", at + new Vector3(-4f, 0.05f, -1.5f), 0f);
        foe.Freeze_(true);
        await Frames(4);
        PartEffects.Land(foe, BodyPart.Legs, DamageType.Slash, false, P, "");
        bool hobbled = foe.Hobbled;
        PartEffects.Land(foe, BodyPart.Head, DamageType.Blunt, false, P, "");
        bool dazed = foe.ForcedStunLeft > 0f;
        foe.Freeze_(false); await Frames(80); foe.Freeze_(true);
        foe.DebugForceWindup();
        PartEffects.Land(foe, BodyPart.ArmR, DamageType.Pierce, false, P, MartialStyles.River.Id);
        bool weak = foe.ArmWeak && foe.State == AiState.Staggered;
        var lunge = new FoeMove("t_lunge", "Lunge", 0f, 0f, 0f, 0f, 1f, 1f, Peril.Thrust, 2f, 0, 0f, 1f, 0f);
        bool wounds = foe.WoundWeight(lunge) <= Constants.WoundLungeWeight * Constants.WoundPerilWeight + 0.001f;
        Check(hobbled && dazed && weak && wounds,
            "overhaul part effects: a cut to the legs hobbles, a blunt blow to the head dazes fodder, Wrist breaker on the weapon arm weakens it and stops its swing, and a wounded foe stops lunging and gambling on perilous blows",
            $"hobbled={hobbled} dazed={dazed} weak={foe.ArmWeak} state={foe.State} wounds={wounds}", "overhaul");

        // ---- the melee line check: another body in between does not block, a wall between does, a wall behind a short target does not
        var wall = new StaticBody3D { Name = "OverhaulWall" };
        wall.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(4f, 3f, 0.3f) } });
        _main.AddChild(wall);
        var chest = at + Vector3.Up * 1.1f;
        wall.GlobalPosition = dummy.GlobalPosition + new Vector3(0f, 1.5f, -0.8f);   // behind the dummy
        await Frames(2);
        bool behindOk = MeleeStrike.Clear(P, chest, dummy.GlobalPosition + Vector3.Up * 1.1f, dummy);
        wall.GlobalPosition = at + new Vector3(0f, 1.5f, -0.7f);   // between
        await Frames(2);
        bool betweenBlocks = !MeleeStrike.Clear(P, chest, dummy.GlobalPosition + Vector3.Up * 1.1f, dummy);
        wall.QueueFree();
        var blocker = GD.Load<PackedScene>("res://scenes/dummy.tscn").Instantiate<TrainingDummy>();
        blocker.Name = "OverhaulBlocker"; blocker.Freeze = true; _main.AddChild(blocker);
        blocker.GlobalTransform = new Transform3D(Basis.Identity, at + new Vector3(0f, 0f, -0.75f));
        await Frames(2);
        bool bodyNoBlock = MeleeStrike.Clear(P, chest, dummy.GlobalPosition + Vector3.Up * 1.1f, dummy);
        blocker.QueueFree();
        Check(behindOk && betweenBlocks && bodyNoBlock,
            "overhaul the melee line check: a wall behind the target no longer blocks, a wall between still does, and another body in between never does",
            $"behind={behindOk} between={betweenBlocks} body={bodyNoBlock}", "overhaul");

        // ---- strike: the Strike plays the primary style's fists (types and aim from the style), a held Strike plays the secondary's art
        Kit.Reset();
        dummy.Health.Heal(9999f);
        await Place(at, 0f, 5);
        int s0 = P.Combat.StrikesStarted, h0 = P.Combat.HitsLanded;
        bool started = P.Combat.TryStrike();
        bool fist = P.Combat.StrikeSwing && P.Combat.LastStepName == MartialStyles.River.Fists[0].Step.Name && P.Combat.CurrentType == DamageType.Pierce;
        await WaitPhase(CombatPhase.Idle, 120);
        bool landed = P.Combat.HitsLanded > h0;
        int a0 = P.Combat.ArtsStarted;
        P.Combat.StrikeInput(true, 0.016f);
        P.Combat.StrikeInput(true, Constants.StyleArtHold + 0.05f);
        P.Combat.StrikeInput(false, 0.016f);
        bool art = P.Combat.ArtsStarted == a0 + 1 && P.Combat.ArtId == "stone" && P.Combat.LastStepName == "Root throw";
        await WaitPhase(CombatPhase.Idle, 160);
        Check(started && fist && landed && art,
            "overhaul Strike plays the hands style's first fist strike with its own damage type and lands on a dummy in front; a held Strike plays the art style's art",
            $"started={started} fist={fist} landed={landed} art={art} last={P.Combat.LastStepName} type={P.Combat.CurrentType}", "overhaul");

        // ---- attack magnet: a swing with a foe 40 degrees off the view turns the fighter to it and lands
        dummy.Health.Heal(9999f);
        var off = new Basis(Vector3.Up, Mathf.DegToRad(40f)) * new Vector3(0f, 0f, -1.4f);
        dummy.GlobalTransform = new Transform3D(Basis.Identity, at + off);
        dummy.AddToGroup("enemy");
        await Place(at, 0f, 5);
        int m0 = P.MagnetTurns; h0 = P.Combat.HitsLanded;
        P.Combat.TryStrike();
        bool aimed = P.Combat.AimDir is Vector3 ad && ad.AngleTo(off.Normalized()) < 0.05f;
        await WaitPhase(CombatPhase.Idle, 120);
        bool magnetHit = P.Combat.HitsLanded > h0 && P.MagnetTurns == m0 + 1;
        dummy.RemoveFromGroup("enemy");
        Check(aimed && magnetHit, "overhaul the attack magnet turns a swing onto a foe close in front but off the view, and it lands",
            $"aimed={aimed} hit={magnetHit}", "overhaul");

        // ---- lock-on: a hidden body is never locked; a foe beats a dummy at the same angle
        await Place(at, 0f, 5);
        dummy.GlobalTransform = new Transform3D(Basis.Identity, at + new Vector3(0f, 0f, -4f));
        dummy.Visible = false;
        await Frames(3);
        P.Lock.Release("test");
        bool hiddenRefused = !P.Lock.Acquire() || P.Lock.Target != dummy;
        P.Lock.Release("test");
        dummy.Visible = true;
        foe.GlobalTransform = new Transform3D(Basis.Identity, at + new Vector3(0.6f, 0.05f, -6f));
        await Frames(3);
        bool foeFirst = P.Lock.Acquire() && P.Lock.Target == foe;
        P.Lock.Release("test");
        int rc0 = P.Recenters;
        P.RecenterCamera();
        Check(hiddenRefused && foeFirst && P.Recenters == rc0 + 1,
            "overhaul lock-on never picks a hidden body, prefers a foe over a dummy, and a lock press with nothing to lock recenters the camera",
            $"hidden={hiddenRefused} foeFirst={foeFirst} target={P.Lock.Target?.Name}", "overhaul");

        // ---- yard sparring bodies wear a human rig
        YardActor.ClearAll();
        var ya = YardActor.Spawn(_main, YardActor.Kind.Guard, at + new Vector3(6f, 0.05f, 4f), P);
        await Frames(2);
        bool human = ya.GetNodeOrNull("Human") != null;
        YardActor.ClearAll();
        Check(human, "overhaul yard sparring people are dressed human bodies, not pills", $"human={human}", "overhaul");

        // ---- Ramiris tech weapons (Oriid card 12/11): crystal-tech ranged, own cell, tBody-part hits, no firearms
        bool rows = TechWeapons.All.All(t => ItemDatabase.Has(t.Id) && ItemDatabase.Get(t.Id).Category == ItemCategory.TechWeapon && ItemDatabase.Get(t.Id).Holdable);
        await Place(at, 0f, 5);
        dummy.GlobalTransform = new Transform3D(Basis.Identity, at + new Vector3(8f, 0f, 8f));   // out of the line of fire
        foe.Freeze_(true);
        foe.Health.Heal(9000f);
        foe.GlobalTransform = new Transform3D(new Basis(Vector3.Up, Mathf.Pi), at + new Vector3(0f, 0.05f, -7f));
        await Frames(3);
        TechWeapons.ResetCounters();
        var zs = HitZones.ZonesOf(foe);
        var tz = zs.First(z => z.Part == BodyPart.Torso); var hz = zs.First(z => z.Part == BodyPart.Head);
        var tChest = (tz.A + tz.B) * 0.5f;
        var tHead = (hz.A + hz.B) * 0.5f;
        var tFrom = new Vector3(at.X, tChest.Y, at.Z - 0.5f);
        float hpT = foe.Health.Current;
        var tBody = TechWeapons.Fire(P, TechWeapons.Sling, tFrom, tChest);
        float bodyDmg = hpT - foe.Health.Current; var bodyPart = TechWeapons.LastPart;
        hpT = foe.Health.Current;
        TechWeapons.Fire(P, TechWeapons.Sling, tFrom, tHead);
        float headDmg = hpT - foe.Health.Current; var headPart = TechWeapons.LastPart;
        bool parts = tBody.Count == 1 && tBody[0].Hit == foe && bodyDmg > 0f && headPart == BodyPart.Head && headDmg > bodyDmg;
        // bow: a weak draw hurts less than a full one; bell: a cone of shards that hits once per body
        hpT = foe.Health.Current; TechWeapons.Fire(P, TechWeapons.Bow, tFrom, tChest, 0f); float tWeak = hpT - foe.Health.Current;
        hpT = foe.Health.Current; TechWeapons.Fire(P, TechWeapons.Bow, tFrom, tChest, 1f); float tFull = hpT - foe.Health.Current;
        var bell = TechWeapons.Fire(P, TechWeapons.Bell, at + new Vector3(0f, 1.1f, -4.5f), tChest);
        bool kinds = tFull > tWeak && tWeak > 0f && bell.Count == Constants.TechBellShards && bell.Count(b => b.Hit == foe) == 1;
        // in the hand: the trigger throws, the cell drains, then hums back
        Remiris.Debugging.Dbg.Give("tech");
        await Frames(2);
        var tOff = PolarityCaster.OtherHand(P.Caster.PrimaryHand);
        var slingItem = P.HeldIn(tOff);
        bool inHand = P.TechIn(tOff) == TechWeapons.Sling;
        P.Lock.Release("test"); P.Lock.Targets.Add(foe);
        int shots0 = P.TechShots; float cell0 = slingItem?.Charge ?? 0f;
        string act = tOff == Hand.Left ? InputActions.HandLeft : InputActions.HandRight;
        Input.ActionPress(act); await Frames(3); Input.ActionRelease(act); await Frames(3);
        float cellAfter = slingItem?.Charge ?? 0f;
        bool fired = P.TechShots == shots0 + 1 && cellAfter < cell0 && P.LastTechShots.Count == 1 && P.LastTechShots[0].Hit == foe;
        await Frames(Mathf.CeilToInt((Constants.TechRechargeDelay + Constants.TechRechargeTime) * 60f) + 10);
        bool refilled = slingItem != null && slingItem.Charge >= slingItem.Def.MagazineCapacity - 0.01f;
        string slotText = P.HandSlotText(tOff);
        P.Lock.Release("test");
        P.Inventory.Unequip(tOff == Hand.Left ? Remiris.Inventory.EquipSlot.LeftHand : Remiris.Inventory.EquipSlot.RightHand);
        foreach (var t in TechWeapons.All)
            foreach (var it in P.Inventory.Items.Where(x => x.Item.Def.Id == t.Id).Select(x => x.Item).ToList()) P.Inventory.Remove(it);
        Check(rows && parts && kinds && inHand && fired && refilled && slotText.Contains("cell"),
            "overhaul Ramiris tech weapons (Oriid card 12/11): Shard Sling, Hum Bow and Scatter Bell are hand items with a crystal cell; shots land on body parts (a head shot hits harder), a full bow draw beats a weak one, the bell bursts a cone that hits a body once, the trigger throws and the cell hums back",
            $"rows={rows} body={bodyDmg:0.0}({bodyPart}) head={headDmg:0.0}({headPart}) bow {tWeak:0.0}/{tFull:0.0} bell={bell.Count} inHand={inHand} fired={fired} cell {cell0:0}->{cellAfter:0} refilled={refilled} '{slotText.Replace("\n", " / ")}'", "overhaul");

        dummy.QueueFree(); foe.QueueFree(); rigged.QueueFree();
        Kit.Reset();
        await Frames(2);
    }
}
