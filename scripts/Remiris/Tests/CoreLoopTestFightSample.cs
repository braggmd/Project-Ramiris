using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Items;
using Remiris.Shared;

namespace Remiris.Tests;

/// <summary>v10 polish (12/09): a headless sample of the first two hours' foes against the grown player's starter cleaver,
/// played with real swing timing. Fodder should drop in a few seconds; elites should outlast plain hits until their guard
/// breaks. Prints a table ([fight-sample] lines). Tag: fightsample.</summary>
public partial class CoreLoopTest
{
    public readonly record struct FightSample(string Kind, bool Elite, int Swings, float Seconds, int Breaks, bool Dead);

    async Task<FightSample> SampleFoe(string kind, string def, string tag, bool boss, float maxSeconds = 30f)
    {
        await Place(new Vector3(70f, 0.05f, 70f), 0f, 10);
        var foe = EnemyAI.Spawn(_main, def, P.GlobalPosition + new Vector3(0f, 0.05f, -1.4f), Mathf.Pi, null, tag);
        if (boss)
        {   // as EncounterStage.BossScale does
            foe.SetMeta("boss", "true");
            bool heavy = foe.Kind is EnemyAI.ThrallKind.Hulk or EnemyAI.ThrallKind.Warden;
            foe.Health.Rescale(foe.Health.MaxHealth * (heavy ? Constants.EncounterBossHealthHeavy : Constants.EncounterBossHealth));
        }
        await Frames(3); foe.Freeze_(true);
        var spot = foe.GlobalPosition;
        int swings = 0, frames = 0, max = (int)(maxSeconds * 60);
        while (!foe.Health.IsDead && frames < max)
        {
            P.Stamina.Refill();
            if (IsInstanceValid(foe) && !foe.Health.IsDead) foe.GlobalPosition = spot;   // pinned: a darting Binder stays in reach
            if (P.Combat.TryAttack()) swings++;
            await Frame(); frames++;
            if (!IsInstanceValid(foe)) break;
        }
        bool dead = !IsInstanceValid(foe) || foe.Health.IsDead;
        var s = new FightSample(kind, IsInstanceValid(foe) && foe.HasPosture, swings, frames / 60f, IsInstanceValid(foe) ? foe.PostureBreaks : 0, dead);
        GD.Print($"[fight-sample] {kind,-18} elite={s.Elite,-5} swings={swings,3} seconds={s.Seconds,5:0.0} breaks={s.Breaks} dead={dead}");
        if (IsInstanceValid(foe)) foe.QueueFree();
        await Frames(2);
        return s;
    }

    async Task FightSampleTests()
    {
        ReleaseAll();
        bool wasChild = P.ChildMode;
        P.SetChildMode(false);
        EquipLeft(ItemDatabase.StreetCleaver);
        await Frames(3);
        // the first two hours' encounter kinds (enc_1_06..11, the Pyre Proving, the first companion quests)
        var kinds = new (string kind, bool boss)[]
        {
            ("thrall", false), ("thrall_pack", false), ("raider", false), ("cult_adept", false), ("wl_grey_wolf", false), ("binder", false),
            ("sparring_partner", true), ("cult_adept", true), ("wl_bear", false), ("thrall_warden", false), ("thrall_hulk_claw", false),
        };
        var res = new List<FightSample>();
        foreach (var (kind, boss) in kinds)
        {
            var (def, tag) = Remiris.Story.EncounterStage.BodyFor(kind);
            res.Add(await SampleFoe(kind + (boss ? " (boss)" : ""), def, tag, boss));
        }
        var fodder = res.Where(r => !r.Elite).ToList();
        var elites = res.Where(r => r.Elite).ToList();
        string Table(IEnumerable<FightSample> rs) => string.Join(" ", rs.Select(r => $"{r.Kind}:{r.Swings}/{r.Seconds:0.0}s{(r.Dead ? "" : "(alive)")}"));
        Check(fodder.All(r => r.Dead && r.Seconds <= Constants.FodderSampleMaxSeconds),
            "fightsample every first-two-hours fodder foe drops to the starter cleaver within FodderSampleMaxSeconds of plain swings",
            Table(fodder), "fightsample");
        float fodderAvg = fodder.Average(r => r.Seconds);
        Check(elites.Count >= 4 && elites.All(r => r.Dead || r.Seconds >= 20f) && elites.All(r => r.Seconds >= fodderAvg * 1.5f),
            "fightsample every elite (Warden, Hulk, bear, a fight's boss) outlasts fodder by at least half again the time on plain swings (a passive dummy: no guard, no dodge)",
            Table(elites) + $" fodderAvg={fodderAvg:0.0}s", "fightsample");
        P.SetChildMode(wasChild);
    }
}
