using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Story;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>Boss fight lines v2 for the five priests and Cassius: choice lines by need, fight counters, the withdraw,
/// the companion's reactions. Tag: bosslines.</summary>
public partial class CoreLoopTest
{
    const string WadeFile = "army_wade";
    async Task BossLinesTests()
    {
        ReleaseAll();
        ElementWorld.Reset();
        var home = new Vector3(30f, 0.05f, -55f);
        await Place(home, 0f, 8);
        P.Health.SetCurrent(P.Health.MaxHealth);
        P.Health.GodMode = true;
        double clock = 9000.0;
        CombatBarks.Clock = () => clock;
        void Next() { clock += 60.0; CombatBarks.ResetTimers(); }
        var errs = new System.Collections.Generic.List<string>();
        string[] ids = { "hunt_almoner", "hunt_shepherd", "hunt_mender", "hunt_reader", "hunt_chandler", "archon_cassius" };
        bool data = CombatBarks.BossCount == 6 && ids.All(i => BossData.Load(i, errs) != null && CombatBarks.HasBoss(i, "start") && CombatBarks.HasBoss(i, "taunt"));
        bool need = CombatBarks.NeedHolds(new[] { "count:parries>=2" }, k => k == "parries" ? 2 : 0) && !CombatBarks.NeedHolds(new[] { "count:parries>=3" }, k => 2)
            && CombatBarks.NeedHolds(System.Array.Empty<string>(), null);
        Check(data && need && errs.Count == 0, "bosslines The five priests and Cassius have v2 lines (choice and plain); need reads flags and count:<name>>=N",
            $"bosses={CombatBarks.BossCount} data={data} need={need} errs={errs.Count}", "bosslines");

        // ---- Cassius with a spared priest: the choice line for it opens the fight; the same fight never repeats it
        WorldState.Set("heart.band", "");
        StoryFlags.ClearPrefix(Campaign.FlagPriestSpared); StoryFlags.ClearPrefix(Campaign.FlagPriestDead);
        StoryFlags.Set(Campaign.FlagPriestSpared + "reader");
        WorldState.Set("boss.archon_cassius.tries", 0);
        Next();
        var cb = EnemyAI.Spawn(_main, "thrall_warden", home + new Vector3(0f, 0f, -8f), Mathf.Pi);
        await Frames(2); cb.Freeze_(true);
        BossRunner.Attach(cb, BossData.Load("archon_cassius", errs), P, _ => true);
        for (int i = 0; i < 10 && CombatBarks.LastSpeaker != "boss:archon_cassius"; i++) await Frame();
        string first = CombatBarks.LastLine;
        bool choice = first.StartsWith("You let some of my fingers go");
        Next();
        CombatBarks.Boss("archon_cassius", "start", cb);
        bool plainNext = CombatBarks.LastLine != first && CombatBarks.LastEvent == "start";
        cb.QueueFree();
        await Frames(3);
        // a second try opens with retry
        Next();
        var cb2 = EnemyAI.Spawn(_main, "thrall_warden", home + new Vector3(0f, 0f, -8f), Mathf.Pi);
        await Frames(2); cb2.Freeze_(true);
        var r2 = BossRunner.Attach(cb2, BossData.Load("archon_cassius", errs), P, _ => true);
        for (int i = 0; i < 10 && CombatBarks.LastEvent != "retry"; i++) await Frame();
        bool retry = r2.Tries == 2 && CombatBarks.LastEvent == "retry";
        // 12/31: his step and thrust ends a blade's length off, and nothing flings him away; a broken ward leaves him reeling
        cb2.GlobalPosition = P.GlobalPosition + new Vector3(0f, 0.1f, -5f); await Frames(3);
        r2.Moves.DebugStart("thrust_step"); float fast = 0f;
        for (int i = 0; i < 200 && r2.Moves.Now != BossMoves.Step.Recover; i++) await Frame();
        for (int i = 0; i < 40; i++) { await Frame(); fast = Mathf.Max(fast, (cb2.LinearVelocity with { Y = 0f }).Length()); }
        float apart = (cb2.GlobalPosition - P.GlobalPosition).Slide(Vector3.Up).Length();
        Check(apart > 0.8f && apart < 5f && fast < 9f, "bosslines Cassius's thrust stops in front of the player, and he is still there afterwards", $"apart={apart:0.0} fastest={fast:0.0}", "bosslines");
        r2.Moves.DebugStart("first_war_blade"); bool wardUp = r2.Ward is { Up: true }; r2.Ward?.Break("test"); await Frames(3);
        bool reels = r2.Moves.ReelLeft > r2.Data.StaggerSeconds - 0.5f && r2.Moves.Now == BossMoves.Step.Idle; int begun = r2.Moves.Started; await Frames(150);
        Check(wardUp && reels && r2.Moves.Started == begun, "bosslines Cassius reels when his ward breaks, and starts nothing until it is over", $"ward={wardUp} reels={reels} left={r2.Moves.ReelLeft:0.0} started={r2.Moves.Started - begun}", "bosslines");
        cb2.QueueFree();
        await Frames(3);
        // 12/31: priests and the King's Trials reel the same way; Wade does not
        string reeled = "";
        foreach (var (id, should) in new[] { ("hunt_almoner", true), ("trial_pyre", true), (WadeFile, false) })
        {
            var rb = EnemyAI.Spawn(_main, "thrall_warden", home + new Vector3(0f, 0f, -8f), Mathf.Pi);
            await Frames(2); rb.Freeze_(true);
            var rr = BossRunner.Attach(rb, BossData.Load(id, errs), P, _ => true);
            for (int i = 0; i < 20 && rr.Ward is not { Up: true }; i++) await Frame();
            bool wore = rr.Ward is { Up: true }; rr.Ward?.Break("test"); await Frames(3);
            bool down = rr.Moves != null && rr.Moves.ReelLeft > 0.5f;
            if (!wore || down != should) reeled += $" {id}(ward={wore} reels={down})";
            rb.QueueFree(); await Frames(3);
        }
        Check(reeled == "", "bosslines A priest and a King's Trial reel when their ward breaks, and Wade does not", reeled, "bosslines");
        Check(choice && plainNext && retry, "bosslines Cassius opens with the line for a spared priest (once a fight); the second try opens with retry",
            $"first='{first}' plainNext={plainNext} retry={retry} tries={r2.Tries}", "bosslines");

        // ---- a priest's withdraw speaks; the caught talk's end brings the companion's reaction
        StoryFlags.Set(Companion.FlagRecruited);
        StoryFlags.ClearPrefix(Companion.FlagDead); StoryFlags.ClearPrefix(Companion.FlagSoul);
        if (Companion.Instance != null && IsInstanceValid(Companion.Instance)) { Companion.Instance.QueueFree(); await Frames(2); }
        var c = Companion.SpawnBeside(_main, P);
        await Frames(3);
        c.Who = "rhen";
        Next();
        var pb = EnemyAI.Spawn(_main, "thrall_warden", home + new Vector3(0f, 0f, -8f), Mathf.Pi);
        await Frames(2); pb.Freeze_(true);
        var pr = BossRunner.Attach(pb, BossData.Load("hunt_almoner", errs), P, _ => true);
        await Frames(4);
        Next();
        pb.Health.SetCurrent(pb.Health.MaxHealth * 0.2f);
        bool withdrew = false;
        for (int i = 0; i < 20 && !withdrew; i++) { await Frame(); withdrew = CombatBarks.LastSpeaker == "boss:hunt_almoner" && CombatBarks.LastEvent == "withdraw"; }
        Next();
        StoryFlags.Set(Campaign.FlagPriestDead + "almoner");
        BossMoves.OnTalkEnded("bs_hunt_almoner_caught");
        bool killed = CombatBarks.LastSpeaker == "call:rhen" && CombatBarks.LastEvent == "killed";
        Next();
        StoryFlags.ClearPrefix(Campaign.FlagPriestDead);
        BossMoves.OnTalkEnded("bs_hunt_almoner_caught");
        bool letGo = CombatBarks.LastSpeaker == "call:rhen" && CombatBarks.LastEvent == "let_go";
        Check(withdrew && killed && letGo, "bosslines A priest speaks as it withdraws; after the caught talk the companion reacts to the kill or the letting go",
            $"withdrew={withdrew} wdAt={pr.Data.WithdrawAt} hp={pb.Health.Current:0}/{pb.Health.MaxHealth:0} moves={pr.Moves != null} killed={killed} letGo={letGo}", "bosslines");
        pb.QueueFree(); c.QueueFree();
        await Frames(3);
        StoryFlags.ClearPrefix(Campaign.FlagPriestSpared); StoryFlags.ClearPrefix(Campaign.FlagPriestDead);
        WorldState.Set("boss.archon_cassius.tries", 0); WorldState.Set("boss.hunt_almoner.tries", 0);
        CombatBarks.Clock = null;
        P.Health.GodMode = false;
    }
}
