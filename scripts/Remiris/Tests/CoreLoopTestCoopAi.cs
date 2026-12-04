using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Coop;
using Remiris.Core;
using Remiris.Story;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>v9 living world r8 (OPTION, 12/04): AI for two players (AI/CoopAi.cs, EnemyAICoopThreat.cs). Tag coopai.</summary>
public partial class CoreLoopTest
{
    async Task CoopAiTests()
    {
        if (P == null) return;
        ReleaseAll();
        ElementWorld.Reset();
        CoopAi.Install(); CoopAi.ResetCounts();
        var home = new Vector3(-30f, 0.05f, 95f);
        await Place(home, 0f, 10);
        var session = CoopSession.Make(P);
        session.GuestSavePath = "user://test_coop/guest_coopai.json";
        AddChild(session);
        session.JoinNow();
        await Frames(5);
        var p2 = session.P2;
        P.DebugIFrames(600f); p2.DebugIFrames(600f);
        var reviverWas = CoopAi.Reviver; var downedWas = CoopAi.DownedNow;
        var made = new List<Node>();
        var floor = PerfFloor(home, 60f);   // r10: part of this spot had no ground
        EnemyAI Foe(string def, Vector3 at) { var e = EnemyAI.Spawn(_main, def, at, 0f); e.Freeze_(true); made.Add(e); return e; }
        try
        {
            P.TeleportTo(home + new Vector3(0f, 0f, 3f), 0f); await Frames(2);
            p2.TeleportTo(home + new Vector3(0f, 0f, -9f), 0f); await Frames(3);

            // ---- threat: player 2 hits it hard from farther off; it turns on them and does not flip back to the nearer one
            var cult = Foe("cultist", home);
            await Frames(2);
            cult.Target = P; cult.Enter(AiState.Chase);
            await Frames(30);
            bool startsNear = cult.Target == (IStealthTarget)P;
            cult.Health.Damage(30f, p2);
            await Frames(30);
            bool turned = cult.Target == (IStealthTarget)p2 && CoopAi.ThreatTurns >= 1 && cult.ThreatOf(p2) > 20f;
            await Frames(150);
            bool stays = cult.Target == (IStealthTarget)p2;
            Check(startsNear && turned && stays, "co-op AI a foe on the nearer player turns on the partner who hit it hard, and does not flip back to the nearer one at once",
                $"near={startsNear} turned={turned} stays={stays} threat={cult.ThreatOf(p2):0} turns={CoopAi.ThreatTurns}", "coopai");

            // ---- the reviver: a Cult foe goes for the player kneeling to revive; a mindless thrall does not read it
            P.TeleportTo(home + new Vector3(0f, 0f, 3f), 0f); await Frames(2);
            p2.TeleportTo(home + new Vector3(0f, 0f, -9f), 0f); await Frames(3);
            var cult2 = Foe("cultist", home + new Vector3(6f, 0f, 0f));
            var thrall = Foe("thrall_pack", home + new Vector3(-6f, 0f, 0f));
            await Frames(2);
            cult2.Target = p2; cult2.Enter(AiState.Chase); thrall.Target = p2; thrall.Enter(AiState.Chase);
            CoopAi.Reviver = _ => P;
            int r0 = CoopAi.ReviverTurns;
            await Frames(30);
            bool reviver = cult2.Target == (IStealthTarget)P && thrall.Target == (IStealthTarget)p2 && CoopAi.ReviverTurns > r0;
            CoopAi.Reviver = reviverWas;
            Check(reviver, "co-op AI a Cult foe turns on the player kneeling to get their partner up; a mindless thrall does not read it",
                $"cult={cult2.Target?.Body?.Name} thrall={thrall.Target?.Body?.Name} d={cult2.GlobalPosition.DistanceTo(P.GlobalPosition):0.0}", "coopai");
            foreach (var n in made) if (IsInstanceValid(n)) n.QueueFree();
            made.Clear();
            await Frames(2);

            // ---- the director for two: the team's average health; a partner down and the other hurt is a breather
            P.Health.SetCurrent(P.Health.MaxHealth * 0.25f); p2.Health.SetCurrent(p2.Health.MaxHealth * 0.9f);
            var team = CoopAi.Team(GetTree());
            bool avgOk = Mathf.Abs(team.avg - 0.575f) < 0.02f && !CoopAi.Mercy(GetTree(), Remiris.Shared.Constants.AiDirectorMercyHp);   // solo rule (lowest 0.25) would have called it
            CoopAi.DownedNow = _ => p2;
            P.Health.SetCurrent(P.Health.MaxHealth * 0.45f);
            bool downMercy = CoopAi.Mercy(GetTree(), Remiris.Shared.Constants.AiDirectorMercyHp);
            P.Health.SetCurrent(P.Health.MaxHealth * 0.8f);
            bool fineAlone = !CoopAi.Mercy(GetTree(), Remiris.Shared.Constants.AiDirectorMercyHp);
            CoopAi.DownedNow = downedWas;
            P.Health.SetCurrent(P.Health.MaxHealth); p2.Health.SetCurrent(p2.Health.MaxHealth);
            Check(avgOk && downMercy && fineAlone, "co-op AI the director reads the team: one player hurt while the other is fine is no breather; a partner down with the other under half is",
                $"avg={team.avg:0.00} avgOk={avgOk} downMercy={downMercy} fineAlone={fineAlone}", "coopai");

            // ---- the companion: anchors on seat 1, goes to seat 2 when only they are in a fight, guards a downed player, and yields her slot
            bool wasRecruited = StoryFlags.Has(Companion.FlagRecruited);
            StoryFlags.Set(Companion.FlagRecruited);
            StoryFlags.ClearPrefix(Companion.FlagDead); StoryFlags.ClearPrefix(Companion.FlagSoul);
            if (Companion.Instance != null && IsInstanceValid(Companion.Instance)) { Companion.Instance.QueueFree(); await Frames(2); }
            var c = Companion.SpawnBeside(_main, P);
            made.Add(c);
            await Frames(3);
            var anchor = CompanionCombat.PlayerNear;
            bool seat1 = anchor?.Invoke(c) == P;
            var hunter = Foe("cultist", p2.GlobalPosition + new Vector3(4f, 0f, 0f));
            await Frames(2);
            hunter.Target = p2; hunter.Enter(AiState.Chase);
            await Frame();
            bool toSeat2 = anchor?.Invoke(c) == p2;
            hunter.QueueFree(); made.Remove(hunter);
            await Frames(2);
            CoopAi.DownedNow = _ => P;
            await Frame();
            bool guards = anchor?.Invoke(c) == P;
            CoopAi.DownedNow = downedWas;
            var fwd = P.FacingForward; var right = -fwd.Cross(Vector3.Up);
            p2.TeleportTo(P.GlobalPosition - right * 1.6f - fwd * 1.1f, 0f);   // into her slot (Kaelin's side)
            await Frames(2);
            int y0 = c.Combat.SlotYields;
            var slot = c.Combat.FollowSlot();
            bool yields = c.Combat.SlotYields > y0 && (slot - p2.GlobalPosition).Length() > 2f;
            if (!wasRecruited) StoryFlags.Clear(Companion.FlagRecruited);
            Check(seat1 && toSeat2 && guards && yields, "co-op AI the companion keeps to player 1, goes to player 2 when only they are in a fight, guards a downed player, and takes the other side when player 2 stands in her place",
                $"seat1={seat1} toSeat2={toSeat2} guards={guards} yields={yields}", "coopai");
        }
        finally
        {
            P.DebugIFrames(0f); if (IsInstanceValid(p2)) p2.DebugIFrames(0f);   // elements thread 12/04: i-frames leaked into later combat checks
            CoopAi.Reviver = reviverWas; CoopAi.DownedNow = downedWas;
            foreach (var n in made) if (IsInstanceValid(n)) n.QueueFree();
            session.RequestLeave(); await Frames(3); session.QueueFree();
            floor.QueueFree();
            await Frames(3);
        }
    }
}
