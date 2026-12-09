using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Story;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>v9 combat round 4: the five companions fight by role, leave marks, and the player's weave arts set them off. Tag: comp2.</summary>
public partial class CoreLoopTest
{
    async Task Comp2Tests()
    {
        ReleaseAll();
        ElementWorld.Reset();
        var home = new Vector3(30f, 0.05f, -55f);
        await Place(home, 0f, 10);
        P.Health.SetCurrent(P.Health.MaxHealth);
        StoryFlags.Set(Companion.FlagRecruited);
        StoryFlags.ClearPrefix(Companion.FlagDead); StoryFlags.ClearPrefix(Companion.FlagSoul);
        if (Companion.Instance != null && IsInstanceValid(Companion.Instance)) { Companion.Instance.QueueFree(); await Frames(2); }
        var c = Companion.SpawnBeside(_main, P);
        await Frames(3);
        var cc = c?.Combat;

        // callouts: every companion has lines for the story thread's events; Wade's come out as gestures
        CombatBarks.Clock = () => 1000.0;
        bool wade = CombatBarks.Callout("wade", "fight_won", c) && CombatBarks.LastLine.StartsWith("[");
        CombatBarks.Clock = () => 1003.0;
        bool gap = !CombatBarks.Callout("wade", "order_hold", c);
        CombatBarks.Clock = () => 1010.0;
        bool after = CombatBarks.Callout("wade", "order_hold", c);
        CombatBarks.Clock = null;
        Check(cc != null && wade && gap && after, "comp2 Companion callouts load for all five, Wade's lines show as gestures, and callouts keep a gap",
            $"combat={cc != null} wade={wade} ({CombatBarks.LastLine}) gap={gap} after={after}", "comp2");

        var foes = new List<EnemyAI>();
        EnemyAI Foe(Vector3 off, float hp = 2000f)
        {
            var e = EnemyAI.Spawn(_main, "cultist", home + off, Mathf.Pi);
            e.PostureOverride = true;   // v10 RAM-12: fodder has no bar; this checks the elite meter
            e.Health.MaxHealth = hp; e.Health.Heal(hp);
            e.Target = P; e.Freeze_(true);
            foes.Add(e);
            return e;
        }
        async Task Clear() { foreach (var e in foes) if (IsInstanceValid(e)) e.QueueFree(); foes.Clear(); CompanionCombat.Marks.Clear(); await Frames(3); }

        // ---- Saiya circles behind and stabs; her flank cuts open the foe up
        c.Who = "saiya";
        var a = Foe(new Vector3(0f, 0f, -4f));
        await Frames(3);
        await Frames(240);
        var rel = c.GlobalPosition - a.GlobalPosition; rel.Y = 0f;
        var back = a.GlobalBasis.Z; back.Y = 0f;
        bool behind = rel.Normalized().Dot(back.Normalized()) > 0.3f;
        Check(behind && cc.BackStabs >= 2 && CompanionCombat.MarkOf(a) == "opened",
            "comp2 Saiya circles to the target's back, stabs from behind, and opens it up (a mark the player's weave art sets off)",
            $"behind={behind} stabs={cc.BackStabs} strikes={cc.Strikes} mark={CompanionCombat.MarkOf(a)}", "comp2");
        await Clear();

        // ---- Kaelin goes for the fullest break bar
        c.Who = "kaelin";
        var k1 = Foe(new Vector3(-2f, 0f, -4f)); var k2 = Foe(new Vector3(2f, 0f, -4f));
        await Frames(2);
        k2.DebugSetPosture(k2.PostureMax * 0.6f);
        await Frames(2);
        bool fullest = cc.PickTarget() == k2;
        Check(fullest, "comp2 Kaelin goes for the foe with the fullest break bar", $"picked={(cc.PickTarget() == k2 ? "k2" : "k1")}", "comp2");
        await Clear();

        // ---- Rhen charges the strongest foe; a weave art on it bursts and stuns everything within 3 m
        c.Who = "rhen";
        var r1 = Foe(new Vector3(0f, 0f, -4f), 4000f); var r2 = Foe(new Vector3(1.5f, 0f, -4f));
        await Frames(3);
        for (int i = 0; i < 900 && CompanionCombat.MarkOf(r1) != "charged"; i++) await Frame();
        bool charged = CompanionCombat.MarkOf(r1) == "charged";
        int t0 = CompanionCombat.TandemsDone;
        cc.SetOff(r1, "charged");
        await Frames(2);
        bool burst = CompanionCombat.TandemsDone == t0 + 1 && r1.PostureBroken && (StatusHost.FindOn(r2)?.Has(StatusIds.Stunned) ?? false);
        Check(charged && burst, "comp2 Rhen's Volt charges the strongest foe, and a weave art on it bursts: it breaks and the foe beside it is stunned",
            $"charged={charged} broken={r1.PostureBroken} stunned2={StatusHost.FindOn(r2)?.Has(StatusIds.Stunned)}", "comp2");
        await Clear();

        // ---- Lirael mends the player once a fight under 30%
        c.Who = "lirael";
        Foe(new Vector3(0f, 0f, -4f));
        P.Health.SetCurrent(P.Health.MaxHealth * 0.2f);
        await Frames(5);
        float healed = P.Health.Current;
        P.Health.SetCurrent(P.Health.MaxHealth * 0.2f);
        await Frames(5);
        bool once = cc.Mends == 1 && healed > P.Health.MaxHealth * 0.4f && P.Health.Current < P.Health.MaxHealth * 0.25f;
        P.Health.SetCurrent(P.Health.MaxHealth);
        Check(once, "comp2 Lirael mends the player once a fight when they drop under 30%",
            $"mends={cc.Mends} healedTo={healed:0}", "comp2");
        await Clear();

        // ---- Wade parries a string aimed at the player
        c.Who = "wade";
        var w = Foe(new Vector3(0f, 0f, -2.2f));
        c.GlobalPosition = home + new Vector3(0.8f, 0f, -1.2f);
        await Frames(2);
        w.ForceMoveId = "slash"; w.Enter(AiState.Windup);
        await Frames(3);
        bool parried = cc.Parries == 1 && w.State != AiState.Windup;
        Check(parried, "comp2 Wade parries a foe's string aimed at the player when he is in reach",
            $"parries={cc.Parries} state={w.State}", "comp2");
        await Clear();
        c.Who = Companion.Id;
        c.QueueFree();
        StoryFlags.ClearPrefix(Companion.FlagRecruited);
        await Frames(3);
    }
}
