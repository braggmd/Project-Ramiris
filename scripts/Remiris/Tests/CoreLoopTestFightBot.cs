using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Items;
using Remiris.Levels;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Tests;

/// <summary>v10 fight bot (12/09): the game bugs the headless fight bot (Debug/FightBot.cs, --fight-bot) found on its way
/// from the Festival to the Cinder Warden. Tag: fightbot.</summary>
public partial class CoreLoopTest
{
    async Task FightBotFixTests()
    {
        ReleaseAll();

        // 1. pyre_r3's kennel and store foes are placed past the room's far wall; they spawned in the void and popped up
        //    onto the corridor roof, out of reach. They now stand just inside the room.
        var pyre = BlockoutData.Load("pyre");
        var r3 = pyre.RoomById("pyre_r3");
        var placed = r3.Foes.Select(f => Blockout.InsideRoom(r3, f.Pos)).ToList();
        bool inside = placed.All(q => q.Z <= r3.L - Constants.BlockoutFoeWallMargin + 0.01f && Mathf.Abs(q.X) <= r3.W * 0.5f - Constants.BlockoutFoeWallMargin + 0.01f);
        var mid = new Vector3(1f, 0f, 5f);
        bool kept = Blockout.InsideRoom(r3, mid) == mid;
        Check(r3.Foes.Count == 5 && inside && kept,
            "fightbot a level foe the file puts past a box room's walls spawns just inside it (pyre_r3's kennel and store foes were on the corridor roof)",
            $"foes={r3.Foes.Count} placed={string.Join(" ", placed.Select(q => q.Snapped(0.1f)))} midKept={kept}", "fightbot");

        // 2. a grown player's weapon string puts a Keeper's brazier out (only the child's guard blade did before)
        bool wasChild = P.ChildMode;
        P.SetChildMode(false);
        EquipLeft(ItemDatabase.StreetCleaver);
        await Place(new Vector3(-40f, 0.05f, 40f), 0f, 10);
        Remiris.Player.StanceMode.ArmCombat();
        for (int i = 0; i < 180 && (P.BladeInMotion || P.Combat.Phase != CombatPhase.Idle || P.Combat.SwitchLock > 0f); i++) await Frames(1);   // an earlier test's swing finishes first
        var b = Brazier.Make(_main, P.GlobalPosition + P.GlobalTransform.Basis.Z * -1.2f, P);
        await Frames(3);
        bool litBefore = b.Lit, motionIdle = P.BladeInMotion;
        bool sawMotion = false;
        bool started = false;
        for (int i = 0; i < 90 && b.Lit; i++) { if (!started) started = P.Combat.TryAttack(); await Frames(1); sawMotion |= P.BladeInMotion; }
        bool outAfter = !b.Lit;
        b.QueueFree();
        P.SetChildMode(wasChild);
        Check(litBefore && !motionIdle && sawMotion && outAfter,
            "fightbot a grown player's weapon swing beside a brazier puts it out (BladeInMotion counts the weapon string, not only the child's blade)",
            $"litBefore={litBefore} idleMotion={motionIdle} started={started} phase={P.Combat.Phase} sawMotion={sawMotion} out={outAfter}", "fightbot");

        // 3. the story starts armed: Campaign.Begin draws the weapons (the bot's swings did nothing while sheathed)
        string src = FileAccess.GetFileAsString("res://scripts/Remiris/Story/Campaign.cs");
        Check(src.Contains("StanceMode.ArmCombat()"),
            "fightbot the campaign arms combat when the story starts, so the first press swings",
            $"armsInBegin={src.Contains("StanceMode.ArmCombat()")}", "fightbot");

        // 4. job 7: Keeper health and blow damage go through one tuned pair (the Keeper bot's lever), only for Keepers
        var errs = new System.Collections.Generic.List<string>();
        var bride = BossData.Load("keeper_rime_bride", errs);
        var hunt = BossData.Load("hunt_almoner", errs);
        BossRunner.KeeperHealthTry = 1.5f; BossRunner.KeeperDamageTry = 0.5f;
        bool tuned = Mathf.IsEqualApprox(BossRunner.KindHealthMult(bride), 1.5f) && Mathf.IsEqualApprox(BossRunner.KindDamageMult(bride), 0.5f)
            && Mathf.IsEqualApprox(BossRunner.KindHealthMult(hunt), 1f) && Mathf.IsEqualApprox(BossRunner.KindDamageMult(hunt), 1f);
        BossRunner.KeeperHealthTry = null; BossRunner.KeeperDamageTry = null;
        bool plain = Mathf.IsEqualApprox(BossRunner.KindDamageMult(bride), Constants.KeeperDamageMult) && Mathf.IsEqualApprox(BossRunner.OutgoingMult(null), 1f);
        bool brideEased = bride != null && bride.Moves.Max(m => m.Damage) <= 12f;
        Check(errs.Count == 0 && tuned && plain && brideEased,
            "fightbot Keeper health and blow damage follow one tuned pair that touches only Keepers, and the Rime Bride's blows are eased (the Keeper bot's job 7 numbers)",
            $"tuned={tuned} plain={plain} brideMax={bride?.Moves.Max(m => m.Damage)} errs={string.Join(";", errs)}", "fightbot");
        await Frames(2);
    }
}
