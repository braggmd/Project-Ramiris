using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Tests;

/// <summary>combat 12/04: the companion kits review. Tag: compkit. A companion goes down rather than dying in an ordinary
/// fight and gets up (helped, or when it ends); wounds close between fights; and each role's numbers are checked against
/// the roster: how long it lasts against each foe, and how long it takes alone to fell one. Writes user://companion_kits.md.</summary>
public partial class CoreLoopTest
{
    public const float KitDownMin = 25f;         // no companion should go down to one ordinary foe in under 25 s
    public const float KitSoloMin = 6f, KitSoloMax = 60f;   // a companion alone fells a cultist in 6-60 s: help, not a replacement

    async Task CompKitTests()
    {
        const string tag = "compkit";
        var home = new Vector3(30f, 0.05f, -55f);
        await Place(home, 0f, 8);
        bool wasRecruited = StoryFlags.Has(Companion.FlagRecruited);
        StoryFlags.Set(Companion.FlagRecruited);
        StoryFlags.ClearPrefix(Companion.FlagDead); StoryFlags.ClearPrefix(Companion.FlagSoul);
        if (Companion.Instance != null && IsInstanceValid(Companion.Instance)) { Companion.Instance.QueueFree(); await Frames(2); }
        var c = Companion.SpawnBeside(_main, P);
        await Frames(3);
        var foe = EnemyAI.Spawn(_main, "cultist", home + new Vector3(0f, 0f, -3f), Mathf.Pi);
        await Frames(2);
        foe.Health.MaxHealth = 9000f; foe.Health.Heal(9000f); foe.Target = P; foe.Freeze_(true);

        // ---- 1. down, not dead; helped up; up on their own when the fight ends; story deaths still kill
        c.TakeHit(9999f, Vector3.Zero, foe);
        bool down = c.Down && c.Alive && !StoryFlags.Has(Companion.FlagDead) && !StoryFlags.Has(Companion.FlagSoul);
        int s0 = c.Strikes; await Frames(60);
        bool still = c.Strikes == s0 && c.Down;
        c.TakeHit(50f, Vector3.Zero, foe);
        bool noKick = c.Down && c.Alive;
        c.GlobalPosition = P.GlobalPosition + new Vector3(1f, 0f, 0f);
        c.ReviveInput = () => true;
        for (int i = 0; i < 120 && c.Down; i++) await Frame();
        bool helped = !c.Down && Mathf.IsEqualApprox(c.Health, c.MaxHealth * Constants.CompanionReviveShare);
        c.ReviveInput = () => false;
        c.TakeHit(9999f, Vector3.Zero, foe);
        bool downAgain = c.Down;
        foe.Target = null; foe.Freeze_(true);
        for (int i = 0; i < 60 * 6 && c.Down; i++) await Frame();
        bool rose = !c.Down;
        Check(down && still && noKick && helped && downAgain && rose,
            "compkit A companion at zero health in a fight goes down (no stone, no flag), sits out, is not hit while down, is helped up by holding Use beside them, and rises alone when the fight ends",
            $"down={down} sitsOut={still} noKick={noKick} helped={helped} ({c.Health:0}) again={downAgain} rose={rose}", tag);

        // ---- 2. wounds close between fights
        float h0 = c.Health;
        for (int i = 0; i < 60 * 6; i++) await Frame();
        Check(c.Health > h0 + 20f, "compkit Out of a fight a companion's wounds close (3 s, then 8% a second)", $"{h0:0} -> {c.Health:0}", tag);

        // ---- 3. the old rule still holds where it should: a story death (no source) and Oriid's other card answer
        Companion.DeathInFights = true;
        c.TakeHit(9999f, Vector3.Zero, foe);
        bool hardcore = !c.Alive;
        Companion.DeathInFights = false;
        StoryFlags.ClearPrefix(Companion.FlagDead); StoryFlags.ClearPrefix(Companion.FlagSoul);
        c.QueueFree(); await Frames(2);
        c = Companion.SpawnBeside(_main, P); await Frames(2);
        c.DebugKill();
        bool story = !c.Alive;
        StoryFlags.ClearPrefix(Companion.FlagDead); StoryFlags.ClearPrefix(Companion.FlagSoul);
        c.QueueFree(); await Frames(2);
        Check(hardcore && story, "compkit A story death still turns a companion to stone, and so does any fight when DeathInFights is on",
            $"story={story} anyFight={hardcore}", tag);

        // ---- 4. the kits against the roster numbers
        var md = new StringBuilder("| role | swing (s) | dmg | posture | power every (s) | fells a cultist alone (s) | shortest time to go down (s), foe |\n|---|---|---|---|---|---|---|\n");
        var bad = new List<string>();
        var cult = EnemyDefs.Table["cultist"];
        foreach (var (who, r) in CompanionCombat.Roles)
        {
            float dps = r.Damage / r.SwingEvery * (who == "saiya" ? 1.5f : 1f);   // Saiya: about half her cuts land from behind
            float solo = cult.MaxHealth / dps;
            float worst = 9999f; string by = "-";
            foreach (var (id, d) in EnemyDefs.Table)
            {
                if (id is "wl_small" or "wl_trench_behemoth" or "handler") continue;
                if (who == "saiya") break;   // she never trades hits
                float rate = Constants.CompanionHitBackChance * Constants.CompanionHitBackShare * d.AttackDamage / r.SwingEvery;
                float t = rate <= 0f ? 9999f : Constants.CompanionHealth / rate;
                if (t < worst) { worst = t; by = id; }
            }
            md.Append($"| {who} | {r.SwingEvery:0.00} | {r.Damage:0} | {r.Posture:0} | {r.PowerEvery:0} | {solo:0.0} | {(worst >= 9999f ? "never (no trades)" : $"{worst:0} ({by})")} |\n");
            if (solo < KitSoloMin || solo > KitSoloMax) bad.Add($"{who} solo {solo:0.0}s");
            if (worst < KitDownMin) bad.Add($"{who} down in {worst:0}s to {by}");
        }
        var path = ProjectSettings.GlobalizePath("user://companion_kits.md");
        System.IO.File.WriteAllText(path, md.ToString());
        Check(bad.Count == 0, "compkit Each companion helps without replacing the player (fells a cultist alone in 6-60 s) and lasts 25 s or more against any one foe",
            bad.Count == 0 ? path : string.Join("; ", bad), tag);
        foe.QueueFree(); await Frames(2);
        if (!wasRecruited) StoryFlags.Clear(Companion.FlagRecruited);
    }
}
