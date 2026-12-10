using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Coop;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Tests;

/// <summary>v9 co-op C2 proof: the real Act 2 crane-yard fight with two players. The cards, the talk and the labyrinth
/// are skipped; the fight itself is not. Both players land hits; foes are tougher and go after either player; player 2
/// goes down once and gets up beside player 1 without failing the fight. Tag: coop.</summary>
public partial class CoreLoopTest
{
    async Task CoopAct2Tests()
    {
        if (P == null) return;
        ReleaseAll();
        var home = P.GlobalPosition;
        StoryFlags.ClearPrefix("campaign.");
        var session = CoopSession.Make(P);
        session.GuestSavePath = "user://test_coop/guest_act2.json";
        AddChild(session);
        session.JoinNow();
        await Frames(5);
        var p2 = session.P2;
        var keepFlags = StoryFlags.All.ToList(); StoryFlags.Clear(); QuestLog.Reset();   // story lane 12/10: the act routes read scene and quest flags; start them fresh
        var c = Campaign.Begin(GetTree().CurrentScene, P, "2.1");
        // skip the talk, the labyrinth and the cards until the yard fight starts
        // (the game line now runs the Hoarfrost labyrinth first: its fights are skipped too)
        for (int i = 0; i < 3000 && IsInstanceValid(c) && !(c.Fighting && c.Objective.StartsWith("Pens on the Crane Line")); i++)
        {
            if (c.Ui != null && c.Ui.CardOpen) c.Ui.Choice = 0; else c.DebugComplete();
            await Frames(2);
        }
        await Frames(10);
        bool fightOn = IsInstanceValid(c) && c.Fighting && c.Objective.StartsWith("Pens on the Crane Line");
        var foes = c.Enemies.Where(IsInstanceValid).ToList();
        bool followed = p2.GlobalPosition.DistanceTo(P.GlobalPosition) < 4f && session.Follows >= 1;
        bool tougher = foes.Count == 3 && foes.All(f => f.HasMeta("coop_base_hp") && f.Health.MaxHealth > (float)f.GetMeta("coop_base_hp") * 1.5f);

        // player 2 walks up to the far foe; it turns to the nearer player
        var far = foes.OrderBy(f => f.GlobalPosition.DistanceTo(P.GlobalPosition)).Last();
        p2.TeleportTo(far.GlobalPosition + (P.GlobalPosition - far.GlobalPosition).Normalized() * 2f, 0f);
        bool split2 = false;
        for (int i = 0; i < 60 && !split2; i++) { await Frames(2); split2 = foes.Any(f => IsInstanceValid(f) && f.Target?.Body == p2); }

        // player 2 goes down mid-fight: the fight carries on and they get up beside player 1
        p2.Health.Damage(1e6f, null);
        await Frames(5);
        bool down = p2.Health.IsDead && session.P2Downs == 1 && c.Fighting;
        // player 1 goes over and revives them (the bleed-out fallback has its own check under coop revive)
        P.TeleportTo(p2.GlobalPosition + Vector3.Right * 1.5f, 0f); P.ScriptedUse = true;
        // since co-op round 2 the pack spreads, so more foes are on player 1 here and their hits push them; player 1 steps back in
        for (int i = 0; i < (int)(Constants.CoopReviveHold * 60f) + 20; i++)
        {
            await Frame();
            if (session.Downed(1) && p2.GlobalPosition.DistanceTo(P.GlobalPosition) > Constants.CoopReviveReach * 0.8f) P.TeleportTo(p2.GlobalPosition + Vector3.Right * 1.2f, P.Rotation.Y);
        }
        P.ScriptedUse = false;
        bool up = !p2.Health.IsDead && p2.GlobalPosition.DistanceTo(P.GlobalPosition) < 4f && c.Fighting;

        // both land the blows: player 2 finishes two foes, player 1 the third
        int turn = 0;
        for (int i = 0; i < 600 && IsInstanceValid(c) && c.Fighting; i++)
        {
            var alive = c.Enemies.Where(e => IsInstanceValid(e) && !e.Health.IsDead).ToList();
            if (alive.Count == 0) { await Frames(2); continue; }
            var who = turn++ % 3 == 2 ? (Node)P : p2;
            alive[0].Health.Damage(alive[0].Health.MaxHealth * 0.26f, who);
            P.Health.Heal(100f); p2.Health.Heal(100f);
            await Frames(6);
        }
        bool cleared = IsInstanceValid(c) && !c.Fighting && c.Objective.Length > 0 && !c.Objective.StartsWith("Pens on the Crane Line (")
                       && session.Guest.Kills >= 1 && session.Guest.Earned > 0f;
        // finish the chapter (the priest fight is skipped) and see player 2 come home with player 1
        for (int i = 0; i < 1500 && IsInstanceValid(c) && c.Chapter is "2.1" or "quest:q_main_sc_2_13"; i++)   // story lane 12/10: the yard plays after the crane runner's talk
        {
            if (c.Ui != null && c.Ui.CardOpen) c.Ui.Choice = 0; else c.DebugComplete();
            await Frames(2);
        }
        await Frames(10);
        bool nextChapter = IsInstanceValid(c) && c.Chapter is "2.2" or "quest:q_main_sc_2_14" && p2.GlobalPosition.DistanceTo(P.GlobalPosition) < 6f
                           && !StoryFlags.All.Any(f => f.StartsWith("guest.")) && session.Guest.Profile.Deeds.Deeds.Any(d => d.StartsWith("guest.witnessed.campaign"));
        string detail = $"fight={fightOn} followed={followed} (follows {session.Follows}) tougher={tougher} targetsP2={split2} down={down} up={up} cleared={cleared} (guest kills {session.Guest.Kills}, raw xp {session.Guest.Earned:0}) next={nextChapter} ({c?.Chapter})";
        if (IsInstanceValid(c)) c.Shutdown();
        StoryFlags.Load(keepFlags);
        session.QueueFree();
        await Frames(5);
        P.TeleportTo(home, 0f);
        P.Cam?.Camera?.MakeCurrent();
        StoryFlags.ClearPrefix("campaign.");
        ReleaseAll();
        Check(fightOn && followed && tougher && split2 && down && up && cleared && nextChapter,
            "coop C2 the real Act 2 crane-yard fight in co-op: player 2 travels with player 1, foes are tougher and chase either player, player 2 going down does not fail the fight, both clear it, and the story moves on for player 1 only",
            detail, "coop");
    }
}
