using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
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

        // ---- the bot's powers: what a player holds at a labyrinth, and the ward rule reads it
        {
            var bot = new Remiris.Debugging.FightBot();
            var keepHolds = EnemyWard.Holds;
            Remiris.Debugging.FightBot.PowerMode = "held";
            bot.SetPowersFor("volt", null);
            bool held = bot.PowersHeld.SetEquals(new[] { Polarity.Thermal, Polarity.Kinetic, Polarity.Electrostatic }) && !EnemyWard.Holds(Polarity.Aqua) && EnemyWard.Holds(Polarity.Electrostatic);
            Remiris.Debugging.FightBot.PowerMode = "none";
            bot.SetPowersFor("volt", null);
            bool none = bot.PowersHeld.Count == 0;
            Remiris.Debugging.FightBot.PowerMode = "held";
            EnemyWard.Holds = keepHolds;
            Check(held && none, "fightbot the bot holds the powers a player has at that labyrinth (Volt: Pyre, Hoarfrost, Volt), or none when told",
                $"held={held} none={none}", "fightbot");
        }

        // ---- the Warden duels: a grown parry reels it briefly, a mashed string can't hold it in its windup
        {
            var at = P.GlobalPosition + P.GlobalBasis * new Vector3(0f, 0f, -3f);
            var w = EnemyAI.Spawn(_main, "thrall_warden", at, 0f);
            var c = EnemyAI.Spawn(_main, "cultist", at + new Vector3(3f, 0f, 0f), 0f);
            await Frames(3);
            float rw = P.ParryStaggerOn(w), rc = P.ParryStaggerOn(c);
            P.SetChildMode(true); float rChild = P.ParryStaggerOn(w); P.SetChildMode(false);
            w.Target = P; w.Enter(AiState.Windup); w.AddPosture(Constants.WardenPoise + 1f, P);
            int f1 = w.Flinches;
            await Frames(20);
            w.Enter(AiState.Windup); w.AddPosture(Constants.WardenPoise + 1f, P);
            int f2 = w.Flinches;
            w.Enter(AiState.Windup); w.AddPosture(Constants.WardenPoise - 2f, P, finisher: true);
            int f3 = w.Flinches;
            Check(Mathf.IsEqualApprox(rw, Constants.EliteParryStagger) && Mathf.IsEqualApprox(rc, StealthTuning.ParryStagger) && Mathf.IsEqualApprox(rChild, StealthTuning.ParryStagger)
                  && f1 == 1 && f2 == 1 && f3 == 1,
                "fightbot a grown parry reels a Warden briefly (fodder and the child keep the long stun), and a Warden flinched out of a windup can't be flinched again at once (a string's finisher alone never does)",
                $"reel warden={rw} cultist={rc} child={rChild} flinches={f1}/{f2}/{f3}", "fightbot");
            w.QueueFree(); c.QueueFree(); await Frames(3);
        }

        // ---- a Hulk wheels round on a player who stays at its back, leading with its left hand
        {
            var back = P.GlobalBasis.Z; back.Y = 0f; back = back.Normalized();
            var h = EnemyAI.Spawn(_main, "thrall_hulk", P.GlobalPosition - back * 2.4f, Mathf.Atan2(back.X, back.Z));   // facing away from the player
            await Frames(3);
            h.Target = P; h.Enter(AiState.Chase);
            int t0 = h.Turnabouts, hm0 = h.HandMoves;
            var y0 = P.GlobalPosition.Y;
            for (int i = 0; i < 150 && h.Turnabouts == t0; i++)
            {   // the player keeps to its back as it turns
                P.Health.SetCurrent(P.Health.MaxHealth); P.Velocity = Vector3.Zero;
                P.GlobalPosition = (h.GlobalPosition - h.Forward * 2.2f) with { Y = y0 };
                await Frame();
            }
            bool wheeled = h.Turnabouts > t0 && h.HandMoves > hm0;
            for (int i = 0; i < 90 && h.TurningAbout; i++) { P.Health.SetCurrent(P.Health.MaxHealth); await Frame(); }
            var to = (P.GlobalPosition - h.GlobalPosition) with { Y = 0f };
            bool faces = h.Forward.Dot(to.Normalized()) > 0.5f;
            Check(wheeled && faces, "fightbot a Hulk wheels round with its left hand on a player who stays at its back (the back is not safe forever)",
                $"turnabouts={h.Turnabouts - t0} handMoves={h.HandMoves - hm0} faces={faces}", "fightbot");
            h.QueueFree(); await Frames(3);
            P.Health.SetCurrent(P.Health.MaxHealth);
        }

        // ---- the Bellwright's bells are solid, so a Thrum cast aimed at one ends on it
        {
            var lv = Remiris.Levels.Blockout.Build(this, "thrum", new Vector3(620f, 0f, 620f), null, spawnFoes: false);
            await Frames(3);
            var bell = lv.Arena?.FindChild("Bell_1", true, false) as CsgBox3D;
            var bellCatch = lv.Arena?.FindChild("Bell_1_Catch", true, false) as StaticBody3D;   // 12/16: a still catch body; the box only leans
            Check(bell != null && bellCatch != null, "fightbot the Bellwright's bells are solid, so a Thrum cast aimed at a bell ends on it and can answer it",
                $"bell={bell != null} catch={bellCatch != null}", "fightbot");
            lv.QueueFree(); await Frames(3);
        }
        await Frames(2);
    }
}
