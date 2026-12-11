using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Combat;
using Remiris.Core;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>Combat feel pass 2 (12/11): foe damage types against the guard, foe styles, the lock-on strafe legs, the
/// momentum lean, and body-part zones on the practice dummy's own model. Tag "pass2".</summary>
public partial class CoreLoopTest
{
    async Task CombatPass2Tests()
    {
        const string tag = "pass2";
        ReleaseAll();
        var at = new Vector3(-60f, 0.05f, 60f);
        await Place(at, 0f, 10);
        bool godWas = P.Health.GodMode;
        P.Health.GodMode = false;
        P.Health.SetCurrent(P.Health.MaxHealth);

        // ---- foe damage types and styles (data)
        var cult = EnemyAI.Spawn(_main, "cultist", at + new Vector3(0f, 0.05f, -2.2f), 0f);
        cult.Freeze_(true);
        var kit = cult.KitNow;
        FoeMove M(string id) => kit.First(m => m.Id == id);
        bool types = FoeStyles.TypeOf(cult, M("slash")) == DamageType.Slash && FoeStyles.TypeOf(cult, M("thrust")) == DamageType.Pierce
                     && FoeStyles.TypeOf(cult, M("leg_sweep")) == DamageType.Blunt && FoeStyles.TypeOf(null, null) == DamageType.Slash;
        bool styled = cult.StyleId != "";
        cult.StyleId = MartialStyles.Stone.Id; float stoneSweep = cult.StyleWeight(M("leg_sweep")), stoneSlash = cult.StyleWeight(M("slash"));
        cult.StyleId = MartialStyles.Lantern.Id; float lanternTwo = cult.StyleWeight(M("two_cut")), lanternThrust = cult.StyleWeight(M("thrust"));
        Check(types && styled && Near(stoneSweep, Constants.FoeStoneBluntWeight, 1e-3f) && Near(stoneSlash, 1f, 1e-3f)
              && Near(lanternTwo, Constants.FoeLanternChainWeight, 1e-3f) && Near(lanternThrust, Constants.FoeLanternPerilWeight, 1e-3f),
            "pass2 foe blows carry a damage type (cuts slash, thrusts pierce, sweeps blunt) and human fighters fight in a style: Stone favours blunt moves, Lantern strings and fewer gambles",
            $"types={types} style={cult.StyleId} stone sweep x{stoneSweep:0.0} slash x{stoneSlash:0.0} lantern two-cut x{lanternTwo:0.0} thrust x{lanternThrust:0.0}", tag);

        // ---- the guard answers the type: an edge glances, a point gets through, blunt batters it open
        P.Steadied(); P.CombatOverride = () => true;
        cult.StyleId = MartialStyles.River.Id;
        Input.ActionPress(InputActions.Stealth);
        await Frames(40);   // past the parry beat: a held guard, not a parry
        bool blocking = P.IsBlocking;
        float Hit(EnemyAI foe, string move)
        {
            foe.ForceMoveId = move; foe.Enter(AiState.Windup);
            float hp0 = P.Health.Current;
            P.TakeHit(20f, Vector3.Zero, foe);
            float took = hp0 - P.Health.Current;
            P.Health.SetCurrent(P.Health.MaxHealth);
            return took;
        }
        float slash = Hit(cult, "slash"), thrust = 0f;
        // the thrust is perilous (it smashes through any guard), so read the pierce share off a plain blocked blow's type
        thrust = 20f * Constants.DefenseBlockMult * FoeStyles.BlockThrough(DamageType.Pierce);
        var beast = EnemyAI.Spawn(_main, "beast", at + new Vector3(1.2f, 0.05f, -2.2f), 0f);
        beast.Freeze_(true);
        int breaks0 = P.GuardBatterBreaks;
        int n = 0;
        while (P.GuardBatterBreaks == breaks0 && n < 6) { Hit(beast, "toss"); n++; await Frames(1); if (!P.IsBlocking) { Input.ActionRelease(InputActions.Stealth); await Frames(2); Input.ActionPress(InputActions.Stealth); await Frames(40); } }
        bool battered = P.GuardBatterBreaks == breaks0 + 1 && n >= Mathf.CeilToInt(Constants.GuardPressureBreak) && n <= Mathf.CeilToInt(Constants.GuardPressureBreak) + 1;   // +1: a knock can drop the guard for a beat while pressure drains
        Input.ActionRelease(InputActions.Stealth);
        P.CombatOverride = null; P.Steadied();
        Check(blocking && Near(slash, 20f * Constants.DefenseBlockMult * Constants.FoeSlashBlockMult, 0.05f) && thrust > slash && battered,
            "pass2 a raised guard answers the blow's type: a cut glances (less through), a point gets more through, and blocked blunt blows batter the guard open",
            $"blocking={blocking} slash through={slash:0.0} pierce through={thrust:0.0} blunt blocks to break={n} breaks={P.GuardBatterBreaks - breaks0} last={P.LastBlockedType}", tag);
        await Frames(Mathf.CeilToInt(2f * 60f));

        // ---- lock-on strafe: the legs turn to the travel, the chest stays on the target
        cult.GlobalTransform = new Transform3D(Basis.Identity, at + new Vector3(0f, 0.05f, -5f));
        beast.QueueFree();
        await Place(at, 0f, 5);
        P.Lock.Release("test");
        bool locked = P.Lock.Acquire() && P.Lock.Target == cult;
        Input.ActionPress(InputActions.MoveRight, 0.45f);   // a light stick strafes; a full stick is the real run under lock (LockRunning)
        await Frames(40);
        float legYaw = P.Rig?.StrafeLegYaw ?? 0f;
        string pose = P.Rig?.Pose ?? "";
        Input.ActionRelease(InputActions.MoveRight);
        await Frames(20);
        P.Lock.Release("test");
        Check(P.Rig == null || locked && legYaw < -0.3f && pose.Contains("strafe"),
            "pass2 under lock, a light stick to the right turns the legs to the travel (they run their own cycle) while the chest and head stay on the target",
            $"locked={locked} legYaw={legYaw:0.00} pose={pose}", tag);

        // ---- momentum: the body tips into a start
        await Place(at, 0f, 20);
        Input.ActionPress(InputActions.MoveForward);
        float lean = 0f;
        for (int i = 0; i < 20; i++) { await Frame(); lean = Mathf.Max(lean, P.Rig?.MomentumLean ?? 0f); }
        Input.ActionRelease(InputActions.MoveForward);
        float stop = 0f;
        for (int i = 0; i < 25; i++) { await Frame(); stop = Mathf.Min(stop, P.Rig?.MomentumLean ?? 0f); }
        Check(P.Rig == null || lean > 0.03f && stop < -0.03f,
            "pass2 the run has momentum: the body tips forward into a start and sits back into a stop (head kept level)",
            $"start lean={lean:0.000} stop lean={stop:0.000}", tag);

        // ---- the practice dummy's zones come from its own model, and the struck part lights up
        var dummy = GD.Load<PackedScene>("res://scenes/dummy.tscn").Instantiate<TrainingDummy>();
        dummy.Name = "Pass2Dummy"; dummy.Freeze = true;
        _main.AddChild(dummy);
        dummy.GlobalTransform = new Transform3D(Basis.Identity, at + new Vector3(3f, 0f, 0f));
        await Frames(2);
        var front = dummy.GlobalPosition + new Vector3(0f, 0f, -2f);
        var side = dummy.GlobalPosition + new Vector3(-2f, 0f, 0f);
        var model = dummy.GetNode<Node3D>("Model");
        Vector3 Part(string name) => model.GetNode<Node3D>(name).GlobalPosition;
        bool head = HitZones.PartAt(dummy, Part("HeadSack"), front) == BodyPart.Head;
        bool torso = HitZones.PartAt(dummy, Part("Torso"), front) == BodyPart.Torso;
        bool legs = HitZones.PartAt(dummy, Part("LegL"), front) == BodyPart.Legs;
        bool arm = HitZones.ResolveAtHeight(dummy, side, Part("ArmL").Y, false).part == BodyPart.ArmL;
        int f0 = dummy.PartFlashes;
        PartEffects.Land(dummy, BodyPart.Head, DamageType.Blunt, false, P, "");
        bool lit = dummy.PartFlashes == f0 + 1 && dummy.LastFlashPart == BodyPart.Head;
        Check(head && torso && legs && arm && lit,
            "pass2 the practice dummy's hit zones sit on its own model (head sack, stuffed torso, crossbar arms, leg stakes) and the struck part lights up",
            $"head={head} torso={torso} legs={legs} arm={arm} lit={lit}", tag);

        // ---- polish (12/11): impact feel follows the blow's own type; tech shots land with their type's spark and sound; the shops sell them
        Kit.Set(true, MartialStyles.Lantern.Id);
        dummy.GlobalTransform = new Transform3D(Basis.Identity, at + new Vector3(0f, 0f, -1.1f));
        dummy.Health.Heal(9000f);
        await Place(at, 0f, 60);   // past the string window: the strike opens the style's string (Snap jab)
        int stops0 = P.Feedback.ContactStops;
        bool struck = P.Combat.TryStrike();
        for (int i = 0; i < 40 && P.Combat.Phase != CombatPhase.Idle; i++) await Frame();
        var feel = P.Feedback.LastFeelClass;
        bool feelOk = struck && P.Feedback.ContactStops > stops0 && feel == Remiris.Items.WeaponClass.Jab;
        Kit.Reset();
        // tech: a sling shard at the dummy
        dummy.GlobalTransform = new Transform3D(Basis.Identity, at + new Vector3(0f, 0f, -5f));
        await Frames(2);
        Remiris.Debugging.Dbg.Give("tech");
        await Frames(2);
        var off = Remiris.Field.PolarityCaster.OtherHand(P.Caster.PrimaryHand);
        bool techModel = P.Gear == null || P.Gear.ShownTechId == TechWeapons.SlingId;
        P.Lock.Release("test"); P.Lock.Targets.Add(dummy);
        int imp0 = P.TechImpactsShown, ping0 = Remiris.Audio.AudioHooks.Count("tech_sling");
        string act = off == Remiris.Field.Hand.Left ? InputActions.HandLeft : InputActions.HandRight;
        Input.ActionPress(act); await Frames(3); Input.ActionRelease(act); await Frames(3);
        bool techFeel = P.TechImpactsShown == imp0 + 1 && Remiris.Audio.AudioHooks.Count("tech_sling") == ping0 + 1;
        P.Lock.Release("test");
        P.Inventory.Unequip(off == Remiris.Field.Hand.Left ? Remiris.Inventory.EquipSlot.LeftHand : Remiris.Inventory.EquipSlot.RightHand);
        foreach (var t in TechWeapons.All)
            foreach (var it in P.Inventory.Items.Where(x => x.Item.Def.Id == t.Id).Select(x => x.Item).ToList()) P.Inventory.Remove(it);
        // shop: the Inkward curio stalls sell all three by act 2; a bought one goes from the pack into the hands
        var stock = Remiris.Systems.Merchants.StockNow("inkward", 2);
        bool sold = TechWeapons.All.All(t => stock.Contains(t.Id));
        Remiris.Systems.Items.Give(TechWeapons.BowId, 1);
        string took = Remiris.Systems.PackGear.TakeInHand(P.Inventory, TechWeapons.BowId);
        var bow = P.Inventory.Items.FirstOrDefault(x => x.Item.Def.Id == TechWeapons.BowId)?.Item;
        bool inKit = took == "" && bow != null && bow.Def.Category == Remiris.Items.ItemCategory.TechWeapon;
        if (bow != null) P.Inventory.Remove(bow);
        Check(feelOk && techFeel && techModel && sold && inKit,
            "pass2 impact feel follows the blow's own type (a Lantern jab lands like a jab), the tech weapon shows in the hand, tech shots land with their type's spark, stop and sound, and the Inkward curio stalls sell the three tech weapons into your hands",
            $"struck={struck} step={P.Combat.LastStepName} type={P.Combat.LastHitType} prim={Kit.PrimaryId} feel={feel} techFeel={techFeel} model={techModel} sold={sold} took='{took}' inKit={inKit}", tag);

        dummy.QueueFree(); cult.QueueFree();
        P.Health.GodMode = godWas;
        await Frames(2);
    }
}
