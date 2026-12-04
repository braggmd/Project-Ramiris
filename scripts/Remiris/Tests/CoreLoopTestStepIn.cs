using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Story;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>Progression's trust-30 payoff (companion.&lt;id&gt;.payoff30): a companion steps in when the player is down.
/// Tag: stepin.</summary>
public partial class CoreLoopTest
{
    async Task StepInTests()
    {
        ReleaseAll();
        ElementWorld.Reset();
        var home = new Vector3(30f, 0.05f, -55f);
        await Place(home, 0f, 10);
        P.Health.SetCurrent(P.Health.MaxHealth);
        P.Health.GodMode = true;
        StoryFlags.Set(Companion.FlagRecruited);
        StoryFlags.ClearPrefix(Companion.FlagDead); StoryFlags.ClearPrefix(Companion.FlagSoul);
        if (Companion.Instance != null && IsInstanceValid(Companion.Instance)) { Companion.Instance.QueueFree(); await Frames(2); }
        var c = Companion.SpawnBeside(_main, P);
        await Frames(3);
        var cc = c.Combat;
        c.Who = "kaelin";
        c.GlobalPosition = home + new Vector3(6f, 0f, 4f);   // off to the side, so the rush shows
        var foe = EnemyAI.Spawn(_main, "cultist", home + new Vector3(0f, 0f, -1.8f), Mathf.Pi);
        await Frames(3);
        foe.Health.MaxHealth = 3000f; foe.Health.Heal(3000f);
        foe.Target = P; foe.Freeze_(true);

        // without the payoff it stays on its own target
        StoryFlags.ClearPrefix("companion.kaelin.payoff30");
        P.Stun(2f);
        await Frames(40);
        bool noneWithout = cc.StepIns == 0;
        P.Stun(0f);
        await Frames(5);

        // with it: the player is held down, a foe is on them; it rushes between, breaks the foe's swing, frees the player
        StoryFlags.Set("companion.kaelin.payoff30");
        c.GlobalPosition = home + new Vector3(6f, 0f, 4f);
        foe.Enter(AiState.Windup);
        P.Stun(3f);
        for (int i = 0; i < 120 && cc.StepInsLanded == 0; i++) await Frame();
        var between = (c.GlobalPosition - foe.GlobalPosition) with { Y = 0f };
        var toP = (P.GlobalPosition - foe.GlobalPosition) with { Y = 0f };
        bool placed = between.Length() < toP.Length() + 0.5f && between.Normalized().Dot(toP.Normalized()) > 0.5f;
        bool freed = !P.Stunned;
        Check(noneWithout && cc.StepIns == 1 && cc.StepInsLanded == 1 && cc.StepInFoe == foe && placed && freed && foe.State != AiState.Windup,
            "stepin Trust 30: when the player is down, the companion rushes in between, breaks the foe's swing and frees the player",
            $"without={noneWithout} stepIns={cc.StepIns} landed={cc.StepInsLanded} placed={placed} freed={freed} foe={foe.State}", "stepin");

        // once a while: a second knockdown right after gets no second step-in
        await Frames(160);
        P.Stun(2f);
        await Frames(40);
        Check(cc.StepIns == 1, "stepin It steps in once every half minute, not on every knockdown", $"stepIns={cc.StepIns}", "stepin");
        P.Stun(0f);
        foe.QueueFree();
        StoryFlags.ClearPrefix("companion.kaelin.payoff30");
        c.QueueFree();
        await Frames(3);
        P.Health.GodMode = false;
    }
}
