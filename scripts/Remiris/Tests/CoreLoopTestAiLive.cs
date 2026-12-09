using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Audio;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Tests;

public partial class CoreLoopTest
{
    async Task V75AiLive()
    {
        // v10: the gym-only GymMind copy of the brain is gone; the live brain's yield and lapse checks are in V75LiveBrain (N6).
        // Here three live handlers yield so the silent audio hooks below still get exercised.
        int yields0 = AudioHooks.Count("ai.sfx.guard.yield");
        int missing0 = AudioHooks.Missing;
        var ys = new EnemyAI[3];
        for (int i = 0; i < 3; i++) ys[i] = EnemyAI.Spawn(_main, "handler", P.GlobalPosition + new Vector3(24f + 2f * i, 0.05f, -24f), 0f);
        LiveBrain.Offer(ys[0], YieldChoice.Spare); LiveBrain.Offer(ys[1], YieldChoice.Disarm); LiveBrain.Offer(ys[2], YieldChoice.Kill);
        await Frames(8);
        foreach (var y in ys) if (IsInstanceValid(y)) y.QueueFree();

        var foe = EnemyAI.Spawn(_main, "thrall", P.GlobalPosition + new Vector3(6f, 0.05f, 4f), 0f);
        await Frames(2);
        foe.Parried(1.2f);
        await Frames(2);
        bool paid = foe.State == AiState.Staggered && foe.ParriedCount == 1 && foe.PostureShown > 0.5f;
        foe.QueueFree();
        Check(paid, "v7.5 N1 A parry staggers the body and drops the weapon",
            $"state={foe.State} posture={foe.PostureShown:0.00}", "ai");

        // v10: the leader-order checks run on live enemies in V75LiveBrain (N6 "Live leader orders").

        StoryFlags.Clear();
        bool bare = !StoryFlags.Has(StoryFlags.FestivalAttackSeen);
        StoryFlags.SeeFestivalAttack();
        bool set = StoryFlags.Has(StoryFlags.FestivalAttackSeen);
        StoryFlags.Clear();
        EncounterSpike.ResolveFestival();
        bool through = StoryFlags.Has(EncounterSpike.Done) && StoryFlags.Has(StoryFlags.FestivalAttackSeen);
        StoryFlags.Clear();
        Check(bare && set && through,
            "v7.5 N2 festival_attack_seen has a setter, and the encounter path sets it",
            $"bare={bare} set={set} through={through}", "debug");

        bool bands = HumanMorale.Band(1.4f, 1f, 0f) == MoraleBand.Reckless
                     && HumanMorale.Band(1.3f, 1f, 0f) == MoraleBand.Reckless
                     && HumanMorale.Band(1.0f, 1f, 0f) == MoraleBand.Steady
                     && HumanMorale.Band(0.9f, 1f, 0f) == MoraleBand.Steady
                     && HumanMorale.Band(0.7f, 1f, 0f) == MoraleBand.Defensive
                     && HumanMorale.Band(0.6f, 1f, 0f) == MoraleBand.Defensive
                     && HumanMorale.Band(0.4f, 1f, 0f) == MoraleBand.Broken;
        bool hunt = AiRelations.MayHuntCivilian(AiFaction.GymWild)
                    && !AiRelations.MayHuntCivilian(AiFaction.GymA)
                    && !AiRelations.MayHuntCivilian(AiFaction.GymB)
                    && AiRelations.Between(AiFaction.GymA, AiFaction.GymB) == AiStanding.Enemy;
        bool delay = Mathf.IsEqualApprox(Remiris.Tuning.LiveTuning.Get("ai.despawn_delay"), Constants.AiDespawnDelay);
        bool silent = AudioHooks.Count("ai.sfx.guard.yield") >= yields0 + 3 && AudioHooks.Missing == missing0;
        Check(bands && hunt && delay && silent,
            "v7.5 N1 Morale is Reckless, Steady, Defensive, Broken. Only Gym-Wild hunts civilians. Despawn delay is 5 s. Audio stays a silent hook",
            $"bands={bands} hunt={hunt} delay={Remiris.Tuning.LiveTuning.Get("ai.despawn_delay"):0.0} silent={silent}", "ai");

        var hunter = EnemyAI.Spawn(_main, "thrall_pack", P.GlobalPosition + new Vector3(5f, 0.05f, 3f), 0f);
        await Frames(2);
        int tell0 = AudioHooks.Count("ai.sfx.pack.tell");
        LiveBrain.Command(hunter, "duel");
        bool toldPack = AudioHooks.Count("ai.sfx.pack.tell") == tell0 + 1;
        int tell1 = AudioHooks.Count("ai.sfx.pack.tell");
        hunter.Enter(AiState.Windup);
        bool pounce = hunter.Kind == EnemyAI.ThrallKind.PackHunter && hunter.State == AiState.Windup
                      && AudioHooks.Count("ai.sfx.pack.tell") == tell1 + 1;
        var basic = EnemyAI.Spawn(_main, "thrall", P.GlobalPosition + new Vector3(7f, 0.05f, 3f), 0f);
        await Frames(1);
        int tell2 = AudioHooks.Count("ai.sfx.pack.tell");
        basic.Enter(AiState.Windup);
        bool notBasic = AudioHooks.Count("ai.sfx.pack.tell") == tell2;
        hunter.QueueFree();
        basic.QueueFree();
        Check(toldPack && pounce && notBasic,
            "v7.5 N6 ai.sfx.pack.tell fires on a Pack Hunter duel order and on the pounce windup",
            $"duel={toldPack} pounce={pounce} basic={notBasic} count={AudioHooks.Count("ai.sfx.pack.tell")}", "ai");
        await Frames(1);
    }

}
