using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Coop;
using Remiris.Items;
using Remiris.Shared;
using Remiris.Story;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>v9 co-op round 2 (OPTION) B2: a Keeper fights both players. Tag: coop2.</summary>
public partial class CoreLoopTest
{
    async Task CoopKeeperTests()
    {
        if (P == null) return;
        ReleaseAll();
        ElementWorld.Reset();
        var home = new Vector3(30f, 0.05f, -55f);
        await Place(home + new Vector3(0f, 0f, 3f), 0f, 10);
        var session = CoopSession.Make(P);
        session.GuestSavePath = "user://test_coop/guest_keeper.json";
        AddChild(session);
        session.JoinNow();
        await Frames(5);
        var p2 = session.P2;
        p2.TeleportTo(home + new Vector3(0f, 0f, 12f), 0f);
        await Frames(3);

        var bride = BossData.Load("keeper_rime_bride", new System.Collections.Generic.List<string>());
        var body = EnemyAI.Spawn(_main, bride.Body, home, 0f);
        await Frames(3);
        body.Freeze_(true);
        var run = BossRunner.Attach(body, bride, P, _ => true);
        var mv = run.Moves;
        await Frames(70);
        bool keepsNear = mv.Target == P && mv.Switches == 0;
        // player 1 walks off, player 2 comes close (player 1 goes first: a teleport of player 1 brings player 2 along)
        P.TeleportTo(home + new Vector3(0f, 0f, 16f), 0f); await Frames(3);
        p2.TeleportTo(home + new Vector3(0f, 0f, 15f), 0f); await Frames(2);
        for (int i = 0; i < 80 && mv.Now != BossMoves.Step.Idle; i++) await Frame();
        await Frames(70);
        bool marginHolds = mv.Target == P;   // only 1 m nearer: no turn
        p2.TeleportTo(home + new Vector3(0f, 0f, 3f), 0f); await Frames(2);
        for (int i = 0; i < 150 && mv.Target != p2; i++) await Frame();
        bool turned = mv.Target == p2 && mv.Switches == 1;
        // the Bride's echo now watches player 2's strings
        for (int i = 0; i < 300 && mv.Now != BossMoves.Step.Idle; i++) await Frame();
        body.Freeze_(true);
        EquipAs(p2, ItemDatabase.StreetCleaver);
        p2.AimAt(body.GlobalPosition + Vector3.Up);
        await RunStringAs(p2, 3);
        await Frames(90);
        int reps = mv.Repeats();
        // player 2 leaves while it faces them: it turns back to player 1
        session.RequestLeave();
        for (int i = 0; i < 90 && mv.Target != P; i++) await Frame();
        bool back = mv.Target == P && !session.Joined;
        run.QueueFree(); body.QueueFree();
        session.QueueFree();
        await Frames(5);
        P.TeleportTo(home + new Vector3(0f, 0f, 3f), 0f);
        Check(keepsNear && marginHolds && turned && reps >= 1 && back,
            "coop2 a Keeper fights both players: it keeps the nearer one, does not turn for a small difference, turns between moves when the other player is clearly nearer, its echo then watches that player's strings, and when player 2 leaves it turns back to player 1",
            $"near={keepsNear} margin={marginHolds} turned={turned} (switches {mv.Switches}) echo={reps} back={back}", "coop2");
    }

    /// <summary>B3: a pack spreads over both players (AI held still so only the target pick runs).</summary>
    async Task CoopPackTests()
    {
        if (P == null) return;
        ReleaseAll();
        var home = new Vector3(40f, 0.05f, 40f);
        await Place(home, 0f, 10);
        var session = CoopSession.Make(P);
        session.GuestSavePath = "user://test_coop/guest_pack.json";
        AddChild(session);
        session.JoinNow();
        await Frames(5);
        var p2 = session.P2;
        p2.TeleportTo(home + new Vector3(5f, 0f, 0f), 0f);
        await Frames(3);
        bool aiOff = DebugSettings.AiOff;
        DebugSettings.AiOff = true;
        // foes left by earlier tests would count in the crowd (since the QA routes, a foe whose player left turns to player 1)
        foreach (var stray in GetTree().GetNodesInGroup("enemy").OfType<EnemyAI>().ToList()) stray.QueueFree();
        await Frames(2);
        var foes = new System.Collections.Generic.List<EnemyAI>();
        for (int i = 0; i < 4; i++)
        {
            var f = EnemyAI.Spawn(_main, "cultist", home + new Vector3(-1.5f + i * 1.0f, 0.05f, -3f), 0f);
            foes.Add(f);
        }
        await Frames(3);
        foreach (var f in foes) f.Target = P;
        int s0 = foes.Sum(f => f.Spreads);
        for (int i = 0; i < 200; i++) await Frame();
        int onP = foes.Count(f => f.Target?.Body == P), onP2 = foes.Count(f => f.Target?.Body == p2);
        int retargets = foes.Sum(f => f.Retargets), spreads = foes.Sum(f => f.Spreads) - s0;
        for (int i = 0; i < 300; i++) await Frame();
        bool stable = foes.Sum(f => f.Retargets) == retargets;
        // too far: player 2 well beyond the slack keeps the pack on player 1
        foreach (var f in foes) f.Target = P;
        p2.TeleportTo(home + new Vector3(30f, 0f, 0f), 0f);
        for (int i = 0; i < 200; i++) await Frame();
        bool far = foes.All(f => f.Target?.Body == P);
        DebugSettings.AiOff = aiOff;
        foreach (var f in foes) f.QueueFree();
        session.RequestLeave(); await Frames(3); session.QueueFree();
        await Frames(5);
        Check(onP == 2 && onP2 == 2 && spreads == 2 && stable && far,
            "coop2 a pack spreads over both players: four foes on player 1 with player 2 close by split two and two and stay split; with player 2 far off they all stay on player 1",
            $"onP={onP} onP2={onP2} spreads={spreads} retargets={retargets} stable={stable} far={far}", "coop2");
    }
}
