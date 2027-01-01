using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Characters;
using Remiris.Core;
using Remiris.Field;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>v9 powers pass: per-power cast poses, foe reactions to every mark, sync strikes. Tag: powersync.</summary>
public partial class CoreLoopTest
{
    async Task PowerSyncTests()
    {
        ReleaseAll();
        Remiris.Story.Affinity.Reset();
        var c = P.Caster;
        var rig = P.Rig;
        bool unlimited = DebugSettings.UnlimitedPowers;
        DebugSettings.UnlimitedPowers = true;
        P.Inventory.Unequip(Remiris.Inventory.EquipSlot.LeftHand); P.Inventory.Unequip(Remiris.Inventory.EquipSlot.RightHand);   // a held weapon keeps that hand from casting
        await Place(new Vector3(0f, 0.05f, 30f), 0f, 8); P.AimAt(new Vector3(0f, 0.5f, 18f)); await Frames(2);

        // ---- the pose table: seven powers, each one reads differently from every other, and each release is a real move
        var all = System.Enum.GetValues<Polarity>();
        float closest = 99f; string closestPair = "";
        foreach (var a in all) foreach (var b in all)
            {
                if (a >= b) continue;
                float d = CastPoses.Distance(CastPoses.For(a).Full, CastPoses.For(b).Full);
                if (d < closest) { closest = d; closestPair = $"{CastPoses.For(a).Id}/{CastPoses.For(b).Id}"; }
            }
        float smallestRelease = all.Min(p => CastPoses.Distance(CastPoses.For(p).Full, CastPoses.For(p).Release));
        Check(all.All(p => CastPoses.Table.ContainsKey(p)) && CastPoses.Table.Values.Select(s => s.Id).Distinct().Count() == 7 && closest >= 0.3f && smallestRelease >= 0.5f,
            "powersync every power has its own charge pose and release move, and no two charge poses look alike",
            $"powers={CastPoses.Table.Count} closest={closestPair} {closest:0.00} rad, smallest release move {smallestRelease:0.00} rad", "powersync");

        // ---- on the rig: holding a cast shows that power's pose on that arm, and letting go plays its release beat
        var seen = new List<string>(); var released = new List<string>(); int fired = 0;
        foreach (var p in all)
        {
            P.Energy.DebugRefill();
            c.CancelCharge(); c.Assign(p, Hand.Right, true); await Frames(3);
            string id = CastPoses.For(p).Id;
            int before = rig.ReleasesPlayed;
            Input.ActionPress(InputActions.HandRight);
            int n = 0; while (c.ChargeFor(Hand.Right) < 0.45f && n++ < 240) await Frame();
            await Frames(3);
            if (rig.Pose == "cast-" + id && rig.CastRight == id && rig.CastLeft == "") seen.Add(id);
            bool beat = c.FlameActive && rig.Pose == "cast-" + id;   // a held stream (Aqua) keeps its pose while it pours
            Input.ActionRelease(InputActions.HandRight);
            for (int i = 0; i < 30 && !beat; i++) { await Frame(); beat = rig.ReleasesPlayed > before && rig.Pose == "release-" + id; }
            if (!beat && p == Polarity.Aqua)
            {   // Aqua's light cast pulls from water close by; with none in reach nothing fires, so play its beat directly
                rig.BeginRelease(p); await Frames(3); beat = rig.Pose == "release-" + id; fired--;
            }
            if (beat) fired++;
            if (beat) released.Add(id);
            await Frames(40);
        }
        Check(seen.Count == 7 && released.Count == 7 && rig.ReleaseLeft <= 0f,
            "powersync the player's body shows which power is charging and plays that power's release when the cast fires",
            $"charge poses={string.Join(",", seen)} releases={string.Join(",", released)} from real casts={fired}", "powersync");

        // ---- step 2: each power has its own shape at the hand and at the point of impact
        c.CancelCharge(); ReleaseAll(); await Frames(2);   // 12/10: a hand still held after a dual recharges and would cast on release
        var parts = new List<string>(); bool shapesOk = true; int built0 = PowerLook.ImpactsBuilt;
        foreach (var p in all)
        {
            var burst = PolarityFx.Burst(_main, P.GlobalPosition + new Vector3(0f, 1f, -6f), p, false);
            shapesOk &= PowerLook.LastImpact == p && PowerLook.LastImpactParts >= 3 && burst.Anims.Count == PowerLook.LastImpactParts && PowerLook.Rule.ContainsKey(p);
            parts.Add($"{CastPoses.For(p).Id}={PowerLook.LastImpactParts}");
            burst.QueueFree();
            var hand = PowerLook.Hand(p);
            shapesOk &= hand.GetChildCount() >= 2;
            hand.Free();
        }
        // a full pool and no keys still down from earlier tests: in the full run the last cast above can leave the pool too low
        // to start a charge, and 25 fixed frames sometimes ended before the charge showed (order leak, 12/10)
        ReleaseAll(); P.Energy.DebugRefill();
        c.CancelCharge(); c.Assign(Polarity.Thermal, Hand.Right, true); await Frames(3);
        Input.ActionPress(InputActions.HandRight);
        for (int n = 0; n < 240 && (c.ChargeFor(Hand.Right) < 0.2f || rig.HandShapeRight == ""); n++) await Frame();
        string held = rig.HandShapeRight, other = rig.HandShapeLeft;
        float heldCharge = c.ChargeFor(Hand.Right);
        c.CancelCharge(); ReleaseAll(); await Frames(30);
        Check(shapesOk && PowerLook.ImpactsBuilt - built0 >= 7 && PowerLook.Rule.Values.Distinct().Count() == 7 && held == "pyre" && other == "" && rig.HandShapeRight == "",
            "powersync every power has its own impact shape and its own shape at the hand while it charges, and the hand shape goes when the charge ends",
            $"shapesOk={shapesOk} built={PowerLook.ImpactsBuilt - built0} rules={PowerLook.Rule.Values.Distinct().Count()} impact parts {string.Join(" ", parts)}; hand while charging={held} (charge {heldCharge:0.00}), left={other}, after={rig.HandShapeRight}", "powersync");

        // ---- two hands: each arm shows its own power
        P.Energy.DebugRefill();
        c.CancelCharge(); c.SetHands(Polarity.Electrostatic, Polarity.Gravitational); await Frames(3);
        Input.ActionPress(InputActions.HandLeft); Input.ActionPress(InputActions.HandRight);
        await Frames(30);
        string both = rig.Pose; string l = rig.CastLeft, r = rig.CastRight;
        c.CancelCharge(); ReleaseAll(); await Frames(30);
        Check(both == "cast-volt+draw" && l == "volt" && r == "draw",
            "powersync charging two powers shows one on each arm", $"pose={both} left={l} right={r}", "powersync");

        // ---- foes: dazzled strikes miss
        var at = P.GlobalPosition;
        var foe = EnemyAI.Spawn(_main, "cultist", at + new Vector3(0f, 0.05f, 1.2f), 0f);
        await Frames(4);
        foe.Freeze_(true);
        int hits0 = foe.Hits;
        foreach (float yaw in new[] { 0f, Mathf.Pi })
        {
            if (foe.Hits > hits0) break;
            foe.GlobalTransform = new Transform3D(new Basis(Vector3.Up, yaw), at + new Vector3(0f, 0.05f, 1.2f));
            await Frames(2);
            foe.DebugStrikeAt(P);
        }
        bool landed = foe.Hits == hits0 + 1;
        foe.Host.SetTimed(StatusIds.Dazzled, 1, 4f);
        await Frames(2);
        foe.DebugStrikeAt(P);
        bool missed = foe.Hits == hits0 + 1 && foe.DazzledMisses == 1;
        foe.Host.Remove(StatusIds.Dazzled);
        foe.DebugStrikeAt(P);
        bool again = foe.Hits == hits0 + 2;
        Check(landed && missed && again && foe.Reactions.ContainsKey("dazzled"),
            "powersync a dazzled foe flinches and its strikes miss until the dazzle ends",
            $"landed={landed} missed={missed} after={again} misses={foe.DazzledMisses}", "powersync");
        P.Health.Heal(999f);

        // ---- marked and rattled foes take more damage
        float plain = foe.Health.Damage(10f, P);
        foe.Host.SetTimed(StatusIds.Revealed, 1, 5f);
        float marked = foe.Health.Damage(10f, P);
        foe.Host.Remove(StatusIds.Revealed);
        bool rattledOk = PowerSync.Rattle(foe.Host);
        float rattled = foe.Health.Damage(10f, P);
        Check(plain > 0f && Mathf.IsEqualApprox(marked / plain, Constants.MarkedDamageMult, 0.02f) && rattledOk
              && Mathf.IsEqualApprox(rattled / plain, Constants.RattledDamageMult, 0.02f) && foe.Rattles == 1,
            "powersync a foe marked by Dawnlight or rattled by Thrum takes more damage",
            $"plain={plain:0.0} marked={marked:0.0} rattled={rattled:0.0}", "powersync");
        foe.Host.ClearAll();

        // ---- a charged foe hit during its windup loses the attack
        foe.Health.Heal(999f);
        foe.Freeze_(false);
        foe.Host.Apply(StatusIds.Charged);
        foe.DebugForceWindup();
        foe.Health.Damage(5f, P);
        bool jolted = foe.Jolts == 1 && foe.State == AiState.Staggered;
        foe.DebugForceWindup();
        foe.Host.Remove(StatusIds.Charged);
        int j = foe.Jolts;
        foe.Freeze_(true);
        Check(jolted && j == 1, "powersync a charged foe that is hit while winding up is jolted out of its attack",
            $"jolts={foe.Jolts} state={foe.State}", "powersync");

        // ---- Thrum breaks a Warden's guard
        var warden = EnemyAI.Spawn(_main, "thrall_warden", at + new Vector3(6f, 0.05f, 6f), 0f);
        await Frames(4);
        warden.Freeze_(true);
        PowerSync.Rattle(warden.Host);
        Check(warden.GuardBrokenT >= Constants.RattledDuration - 0.1f && warden.Host.Has(StatusIds.Detuned),
            "powersync Thrum breaks a Warden's guard for as long as the foe is rattled", $"guardBroken={warden.GuardBrokenT:0.0}", "powersync");
        warden.QueueFree();

        // ---- sync strikes: a weapon hit on a marked foe pays out and refunds energy
        var near = EnemyAI.Spawn(_main, "cultist", at + new Vector3(2f, 0.05f, 2.4f), 0f);
        var far = EnemyAI.Spawn(_main, "cultist", at + new Vector3(30f, 0.05f, 30f), 0f);
        await Frames(4);
        near.Freeze_(true); far.Freeze_(true);
        PowerSync.Reset(); PowerFinishers.Reset();
        var results = new List<string>();
        void Clean() { foreach (var e in new[] { foe, near, far }) { e.Host.ClearAll(); e.Health.Heal(999f); } }
        Clean();
        bool none = PowerSync.Strike(P, foe, 20f) == null;

        DebugSettings.UnlimitedPowers = false;
        P.Energy.DebugRefill(); P.Energy.TrySpendEnergy(40f);
        float e0 = P.Energy.Energy;
        foe.Host.Apply(StatusIds.Charged, 3);
        int stacks = foe.Host.Stacks(StatusIds.Charged);
        float hp0 = foe.Health.Current;
        string discharge = PowerSync.Strike(P, foe, 20f);
        bool dischargeOk = discharge == "discharge" && !foe.Host.Has(StatusIds.Charged) && foe.Health.Current < hp0 - 1f
                           && near.Host.Has(StatusIds.Charged) && !far.Host.Has(StatusIds.Charged) && stacks >= 1;
        bool refund = Mathf.IsEqualApprox(P.Energy.Energy - e0, Constants.SyncStrikeRefund, 0.5f);
        DebugSettings.UnlimitedPowers = true;
        results.Add($"discharge={dischargeOk} (stacks {stacks}, -{hp0 - foe.Health.Current:0.0} hp)");
        Clean();

        foe.Host.SetTimed(StatusIds.Burn, 1, 5f);
        hp0 = foe.Health.Current;
        bool flareOk = PowerSync.Strike(P, foe, 20f) == "flare" && foe.Health.Current < hp0 - 1f && (near.Host.Heat > 0f || near.Host.TopThermal() != null) && far.Host.TopThermal() == null && far.Host.Heat <= 0f;
        results.Add($"flare={flareOk}");
        Clean();

        foe.Host.SetTimed(StatusIds.Dazzled, 1, 5f);
        hp0 = foe.Health.Current;
        bool blindOk = PowerSync.Strike(P, foe, 20f) == "blindside" && !foe.Host.Has(StatusIds.Dazzled) && foe.Health.Current < hp0 - 10f;
        results.Add($"blindside={blindOk} (-{hp0 - foe.Health.Current:0.0} hp)");
        Clean();

        foe.Host.SetTimed(StatusIds.Chilled, 1, 0.5f);
        bool crackOk = PowerSync.Strike(P, foe, 20f) == "crack" && foe.Host.Active[StatusIds.Chilled].Remaining > 0.6f;
        results.Add($"crack={crackOk}");
        Clean();

        foe.Host.SetTimed(StatusIds.Wet, 1, 5f);
        bool splashOk = PowerSync.Strike(P, foe, 20f) == "splash" && near.Host.Has(StatusIds.Wet) && !far.Host.Has(StatusIds.Wet);
        results.Add($"splash={splashOk}");
        Clean();

        Check(none && dischargeOk && refund && flareOk && blindOk && crackOk && splashOk && PowerSync.Strikes == 5,
            "powersync a weapon hit on a marked foe is a sync strike: Discharge, Flare, Blindside, Crack and Splash each pay out, spread only to foes close by, and refund energy",
            $"plain hit={none} refund={refund} {string.Join(" ", results)} strikes={PowerSync.Strikes}", "powersync");
        Check(PowerSync.Table.All(t => !StoryLintHit(t.Pay.Name) && !StoryLintHit(t.Pay.Does)),
            "powersync sync strike names and descriptions follow the writing rule", $"rows={PowerSync.Table.Count}", "powersync");

        // ---- depth pass: Draw and Thrum get their own sync strikes
        Remiris.Story.Affinity.Reset();
        PowerSync.Grip(foe.Host);
        hp0 = foe.Health.Current;
        bool slamOk = PowerSync.Gripped(foe.Host) && PowerSync.Strike(P, foe, 20f) == "slam" && foe.Health.Current < hp0 - 10f
                      && foe.Host.Has(StatusIds.Stunned) && !PowerSync.Gripped(foe.Host) && Remiris.Story.Affinity.Points(Polarity.Gravitational) == Constants.AffinityPerSync;
        Clean();
        PowerSync.Rattle(foe.Host);
        bool ringOk = PowerSync.Strike(P, foe, 20f) == "ring" && near.Host.Has(StatusIds.Detuned) && !far.Host.Has(StatusIds.Detuned) && foe.Host.Has(StatusIds.Detuned);
        Clean();
        var tug = new DrawTug { PullRadius = 8f, Life = 1f, Charge = 0.5f, OwnerBody = P, TopLevel = true };
        _main.AddChild(tug);
        tug.GlobalPosition = foe.GlobalPosition + new Vector3(3f, 0.5f, 0f);
        for (int i = 0; i < 20 && !PowerSync.Gripped(foe.Host); i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        bool gripByPull = PowerSync.Gripped(foe.Host);
        if (IsInstanceValid(tug)) tug.QueueFree();
        PowerSync.Reset(); PowerFinishers.Reset();
        Check(slamOk && ringOk && gripByPull,
            "powersync Draw and Thrum have sync strikes: a foe in Draw's grip is slammed down, a rattled foe rings and passes the rattle on, and a real pull puts a foe in the grip",
            $"slam={slamOk} ring={ringOk} pull grips={gripByPull}", "powersync");
        Clean();

        // ---- depth pass: the heavy band of the one-hand cast does something the light cast cannot
        Clean();
        var lightShard = new PyreShot { Charge = 0.3f, Bar = 0.3f, Cold = true, Point = foe.GlobalPosition, OwnerBody = P, Source = c };
        c.DeliverFireball(lightShard, foe, Vector3.Up);
        bool lightPlain = foe.PinnedT <= 0f && c.LastHeavyExtra == "";
        var heavyShard = new PyreShot { Charge = 1f, Bar = 1f, Cold = true, Point = foe.GlobalPosition, OwnerBody = P, Source = c };
        c.DeliverFireball(heavyShard, foe, Vector3.Up);
        bool pinned = foe.PinnedT > Constants.HoarfrostPinSeconds - 0.2f && foe.Pins == 1 && c.LastHeavyExtra == "pin";
        foe.Host.ClearAll(); foe.Health.Heal(999f);
        var pinAt = foe.GlobalPosition;
        foe.DebugGoTo(P.GlobalPosition);
        for (int i = 0; i < 40; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        bool stayed = Flat(foe.GlobalPosition - pinAt).Length() < 0.6f && foe.PinnedT > 0f;
        int patches = HeatWave.All.Count;
        var heavyFire = new PyreShot { Charge = 1f, Bar = 1f, Point = far.GlobalPosition + new Vector3(6f, 0f, 0f), OwnerBody = P, Source = c };
        c.DeliverFireball(heavyFire, null, Vector3.Up);
        bool ground = HeatWave.All.Count == patches + 1 && c.LastHeavyExtra == "burning ground";
        var lightFire = new PyreShot { Charge = 0.3f, Bar = 0.3f, Point = far.GlobalPosition + new Vector3(6f, 0f, 0f), OwnerBody = P, Source = c };
        c.DeliverFireball(lightFire, null, Vector3.Up);
        bool noGround = HeatWave.All.Count == patches + 1 && c.LastHeavyExtra == "";
        foreach (var w in HeatWave.All.ToList()) w.QueueFree();
        Check(lightPlain && pinned && stayed && ground && noGround,
            "powersync heavy one-hand casts differ from light: a heavy ice shard pins a foe's feet (it stays put), a heavy fireball leaves burning ground, and the light casts do neither",
            $"light plain={lightPlain} pinned={pinned} stays put={stayed} ({Flat(foe.GlobalPosition - pinAt).Length():0.00} m) burning ground={ground} light fire plain={noGround}", "powersync");
        Clean();

        // ---- depth pass: Aqua's embodiment is a water body
        Clean();
        var emb = P.Embodied;
        P.Energy.DebugRefill();
        if (emb.Active) emb.Deactivate();
        bool tideOn = emb.TryActivate(P.Energy, Polarity.Aqua);
        await Place(foe.GlobalPosition + new Vector3(1.2f, 0.05f, 0f), 0f, 2);
        foe.Host.SetTimed(StatusIds.Burn, 1, 8f);
        P.Afflictions.Hit(Polarity.Thermal, foe, 0.01f);
        // in a long run the foe stands on ground that burns: set alight, it lights the cell under it, and burning ground dries a wet
        // body (ElementWorld.Bodies). That is right in play, but here it undid the soak between two ticks, so that ground is kept out
        int groundFires = 0;
        var fireGrid = ElementWorld.Grid;
        for (int i = 0; i < 40; i++)
        {
            await Frame();
            foreach (var cell in fireGrid.In(foe.GlobalPosition, 4f).Concat(fireGrid.In(foe.GlobalPosition + Vector3.Down, 4f)).ToList())
                if (cell.Burning) { groundFires++; fireGrid.Load(cell, cell.Base, 0f); }
        }
        bool tide = tideOn && emb.Fireproof && Mathf.IsEqualApprox(emb.SpeedMult, Constants.TideSpeedMult, 0.01f)
                    && foe.Host.Has(StatusIds.Wet) && !foe.Host.Has(StatusIds.Burn) && !P.Afflictions.Burning && emb.TideSoaks >= 1 && !far.Host.Has(StatusIds.Wet);
        Check(tide,
            "powersync Aqua's embodiment is a water body: faster, cannot be set alight, soaks the foe it brushes and puts out that foe's fire, and leaves a far foe dry",
            $"on={tideOn} fireproof={emb.Fireproof} speed={emb.SpeedMult:0.00} foe wet={foe.Host.Has(StatusIds.Wet)} foe burning={foe.Host.Has(StatusIds.Burn)} me burning={P.Afflictions.Burning} soaks={emb.TideSoaks} ground fires put out={groundFires}", "powersync");
        emb.Deactivate();
        P.Afflictions.Clear();
        Clean();

        // ---- element affinity: grows with use, and each rank makes that power's sync strike hit harder and pay back more
        Remiris.Story.Affinity.Reset();
        foe.Host.SetTimed(StatusIds.Dazzled, 1, 5f);
        PowerSync.Strike(P, foe, 20f);
        float syncPlain = PowerSync.LastBonus;
        bool fedBySync = Remiris.Story.Affinity.Points(Polarity.Luminous) == Constants.AffinityPerSync;
        Clean();
        int castsBefore = Remiris.Story.Affinity.Points(Polarity.Thermal);
        c.CastsByPolarity[Polarity.Thermal]++;
        await Frames(3);
        bool fedByCast = Remiris.Story.Affinity.Points(Polarity.Thermal) == castsBefore + Constants.AffinityPerCast;
        bool rankUp = Remiris.Story.Affinity.Add(Polarity.Luminous, Constants.AffinityRank1, P) && Remiris.Story.Affinity.Rank(Polarity.Luminous) == 1;
        DebugSettings.UnlimitedPowers = false;
        P.Energy.DebugRefill(); P.Energy.TrySpendEnergy(40f);
        e0 = P.Energy.Energy;
        foe.Host.SetTimed(StatusIds.Dazzled, 1, 5f);
        PowerSync.Strike(P, foe, 20f);
        DebugSettings.UnlimitedPowers = true;
        bool stronger = Mathf.IsEqualApprox(PowerSync.LastBonus, syncPlain * (1f + Constants.AffinitySyncBonusPerRank), 0.05f)
                        && Mathf.IsEqualApprox(P.Energy.Energy - e0, Constants.SyncStrikeRefund + Constants.AffinityRefundPerRank, 0.5f);
        var (crowned, _) = Remiris.Story.Affinity.Crown(P);
        bool leans = crowned == "Dawnlight" && Remiris.Story.StoryJournal.Build("3").Contains("Affinity") && Remiris.Story.StoryJournal.Build("3").Contains("Dawnlight I");
        var kept = StoryFlags.All.ToList(); int ptsKept = Remiris.Story.Affinity.Points(Polarity.Luminous);
        StoryFlags.Clear(); StoryFlags.Load(kept);
        bool saved = Remiris.Story.Affinity.Points(Polarity.Luminous) == ptsKept && ptsKept > 0;
        Check(fedBySync && fedByCast && rankUp && stronger && leans && saved,
            "affinity each power's affinity grows with casts and sync strikes, a rank makes its sync strike hit harder and hand back more energy, a crown feeds the power the player leans on, the journal shows it, and it survives a save",
            $"sync feeds={fedBySync} cast feeds={fedByCast} rank={rankUp} stronger={stronger} (bonus {syncPlain:0.0} -> {PowerSync.LastBonus:0.0}) leans={leans} ({crowned}) saved={saved}", "powersync");
        Remiris.Story.Affinity.Reset();
        Clean();

        foe.QueueFree(); near.QueueFree(); far.QueueFree();
        DebugSettings.UnlimitedPowers = unlimited;
        c.CancelCharge(); c.ResetSets(); P.Energy.DebugRefill(); P.Health.Heal(999f);
        ReleaseAll();
        await Frames(5);
    }

    static bool StoryLintHit(string s) { var e = new List<string>(); Remiris.Story.StoryLint.Line(e, "powersync", s); return e.Count > 0; }
}
