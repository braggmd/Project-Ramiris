using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Tests;

/// <summary>Oriid 12/03-04: Wardens as proud leaders with a mind (challenge, rally, contempt, respect and a duel, rage). Tag: elite.</summary>
public partial class CoreLoopTest
{
    async Task EliteTests()
    {
        ReleaseAll();
        var home = new Vector3(80f, 0.05f, -40f);
        await Place(home, 0f, 8);
        P.Health.SetCurrent(P.Health.MaxHealth);
        CombatBarks.ResetTimers();
        var w = EnemyAI.Spawn(_main, "thrall_warden", home + new Vector3(0f, 0f, -7f), Mathf.Pi);
        var h1 = EnemyAI.Spawn(_main, "thrall_pack", home + new Vector3(-3f, 0f, -12f), Mathf.Pi);
        var h2 = EnemyAI.Spawn(_main, "thrall_pack", home + new Vector3(3f, 0f, -12f), Mathf.Pi);
        var hulk = EnemyAI.Spawn(_main, "thrall_hulk", home + new Vector3(0f, 0f, -16f), Mathf.Pi);
        await Frames(3);
        Morale.Link(h1, w); Morale.Link(h2, w);
        hulk.ChainedTo = w;
        hulk.Freeze_(true);

        // ---- leader: on first sight it calls its pack in (rally); it speaks from its own lines
        w.Target = P; w.Enter(AiState.Chase);
        await Frames(4);
        bool voice = CombatBarks.FoeVoice(w) == "thrall_warden" && CombatBarks.HasFoe("thrall_warden", "challenge");
        bool rally = w.Challenges == 1 && CombatBarks.LastEvent == "rally" && h1.Target == (IStealthTarget)P && h1.State is AiState.Chase or AiState.Approach or AiState.Circle;
        Check(voice && rally, "elite A Warden speaks (it keeps a mind) and on first sight calls its pack onto the player",
            $"voice={CombatBarks.FoeVoice(w)} challenges={w.Challenges} event={CombatBarks.LastEvent} h1={h1.State}/{h1.Target?.Body?.Name}", "elite");

        // ---- honour: two parries in a row earn its respect, and the pack holds back while it duels
        CombatBarks.ResetTimers();
        w.Parried(0.05f); w.Parried(0.05f);
        await Frames(2);
        bool respect = w.Dueling && w.Duels == 1 && CombatBarks.LastEvent == "respect";
        h1.GlobalPosition = P.GlobalPosition + new Vector3(-1.4f, 0f, -0.8f); h2.GlobalPosition = P.GlobalPosition + new Vector3(1.4f, 0f, -0.8f);
        bool packStruck = false;
        for (int i = 0; i < 120; i++)
        {
            await Frame();
            if (h1.State is AiState.Windup or AiState.Strike || h2.State is AiState.Windup or AiState.Strike) packStruck = true;
        }
        Check(respect && !packStruck && w.Dueling, "elite Two parries in a row earn its respect: it calls a duel and its pack holds back",
            $"duel={w.Dueling} duels={w.Duels} event={CombatBarks.LastEvent} packStruck={packStruck}", "elite");

        // ---- contempt: a failing player is mocked
        CombatBarks.ResetTimers();
        P.Health.SetCurrent(P.Health.MaxHealth * 0.2f);
        await Frames(3);
        bool contempt = CombatBarks.LastEvent == "contempt";
        P.Health.SetCurrent(P.Health.MaxHealth);
        Check(contempt, "elite It mocks a player under a quarter health", $"event={CombatBarks.LastEvent}", "elite");

        // ---- rage: under half health it ends the duel, slips its Hulk, and rushes (a perilous thrust)
        CombatBarks.ResetTimers();
        hulk.Freeze_(false);
        await Place(home, 0f, 1);
        w.GlobalPosition = home + new Vector3(0f, 0.05f, -6f);
        w.Health.Damage(w.Health.MaxHealth * 0.6f, P);
        await Frames(3);
        bool rage = w.Raging && !w.Dueling && w.RageRushes == 1 && CombatBarks.LastEvent == "wounded_rage" && hulk.ChainedTo == null && !hulk.Unleashed;
        bool peril = w.PerilTellShown;
        float hp0 = P.Health.Current;
        for (int i = 0; i < 150 && w.RageRushHits == 0; i++) await Frame();
        Check(rage && peril && w.RageRushHits == 1 && P.Health.Current < hp0, "elite Under half health it rages: the duel ends, it slips its Hulk's chain, and it rushes with a perilous tell",
            $"rage={w.Raging} duel={w.Dueling} rushes={w.RageRushes} event={CombatBarks.LastEvent} hulkFree={hulk.ChainedTo == null} peril={peril} rushHits={w.RageRushHits} dmg={hp0 - P.Health.Current:0}", "elite");

        foreach (var e in new[] { w, h1, h2, hulk }) if (IsInstanceValid(e)) e.QueueFree();
        await Frames(3);
        P.Health.SetCurrent(P.Health.MaxHealth);
        CombatBarks.ResetTimers();
    }
}
