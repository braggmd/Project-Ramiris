using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Story;
using Remiris.Systems;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>v9 living world (12/04): the Cult's strength and heat answer the player; it recruits, hunts and raids. Tag: cult.</summary>
public partial class CoreLoopTest
{
    async Task CultLifeTests()
    {
        var saved = StoryFlags.All.ToList();
        var region0 = CultLife.RegionHere; var stage0 = RoadEvents.Stage; var act0 = QuestLog.Act;
        bool keepAuto = ElementWorld.AutoStep;
        CultLife.Install(); RegionKit.HookNews(); RoadEvents.Load(); Bounties.Load(); RaidCycle.Load();
        CultLife.Reset(); RegionKit.ResetNews(); RoadEvents.Reset();
        EnemyAI hunter = null;
        try
        {
            QuestLog.Act = "2";
            const string R = "endless_reach";
            CultLife.RegionHere = () => R;
            bool start = CultLife.Strength(R) == CultLife.StartStrength && CultLife.Heat(R) == 0f && !CultLife.Hunting(R);
            float w0 = CultLife.Weight(R);

            // ---- burning the sludge (the player's fire on sludge cells): strength down, heat up, news
            ElementWorld.AutoStep = false; ElementWorld.Reset();
            var at = new Vector3(-60f, 0.05f, 60f);
            ElementWorld.Grid.Paint(at, new Vector2(10f, 10f), Surface.Sludge, true);
            for (int i = 0; i < 3; i++) CultLife.OnElement(new ElementEvent(ElementEventKind.Ignite, at, 6, P));
            bool sludge = CultLife.Strength(R) == CultLife.StartStrength - 1 && CultLife.Heat(R) >= 1f && RegionKit.NewsNow().Any(n => n.Kind == "sludge");
            int s1 = CultLife.Strength(R);
            // somebody else's fire on the sludge is not the player's deed
            CultLife.OnElement(new ElementEvent(ElementEventKind.Ignite, at, 30, null));
            bool notMine = CultLife.Strength(R) == s1;

            // ---- freeing the prisoners from a Cult patrol: strength -2, no recruiting there for a while
            RoadEvents.Stage = (root, enc, p, pl) => null;
            RoadEvents.Start("cult_prisoners", this, Vector3.Zero, null, 2, CityClock.Day);
            RoadEvents.Finish("won");
            bool freed = CultLife.Strength(R) == s1 - 2 && RegionKit.NewsNow().Any(n => n.Kind == "hostages_freed");

            // ---- a priest slain: the Cult's wrath, heat everywhere, doubled patrols
            float h0 = CultLife.Heat("verdant_veil");
            StoryFlags.Set("campaign.priest.dead.cultlife_test");
            bool wrath = CultLife.Wrath() && CultLife.Heat("verdant_veil") >= h0 + 3f && CultLife.Weight("verdant_veil") > 1.5f * (0.4f + CultLife.Strength("verdant_veil") / 6f);

            // ---- dawn: heat cools, the Cult recruits (not where the prisoners went free), a hot region is hunted (cult watch posted)
            CultLife.AddHeat(R, 10f, "test");
            int sR = CultLife.Strength(R), sV = CultLife.Strength("verdant_veil");
            // the raid party answers the heat: its target's quiet days shorten
            WorldState.Set("raid.ash_hounds.target", "hollin_farm");
            WorldState.Set("settle.hollin_farm.state", "thriving"); WorldState.Set("settle.hollin_farm.days", 4);
            int day = CityClock.Day + (CityClock.Day % 2 == 0 ? 2 : 1);   // an even day: a recruiting day
            CultLife.Dawn(day);
            bool cools = CultLife.Heat(R) == 9f;
            bool recruit = CultLife.Strength(R) == sR && CultLife.Strength("verdant_veil") == sV + 1;
            bool hunted = Bounties.BoardIds(R).Contains("cult_watch");
            bool sooner = WorldState.GetInt("settle.hollin_farm.days") == 3;
            // a weak Cult waits a day more
            CultLife.Hurt(R, 10, 0f, "test"); CultLife.AddHeat(R, -10f, "test");
            CultLife.Dawn(day + 1);
            bool waits = WorldState.GetInt("settle.hollin_farm.days") == 4;

            // ---- while it hunts, a new Cult patrol comes looking for the player
            CultLife.AddHeat(R, 10f, "test");
            hunter = EnemyAI.Spawn(_main, "cultist", P.GlobalPosition + new Vector3(30f, 0f, 0f), 0f);
            bool looks = CultLife.OnSpawn(hunter, R, P.GlobalPosition) && !CultLife.OnSpawn(hunter, R, new Vector3(1e6f, 0f, 0f));

            Check(start && sludge && notMine && freed && wrath,
                "cult life: burning the sludge weakens the Cult where it burns (and is news), others' fires don't count; freeing a patrol's prisoners costs it 2; a slain priest brings the Cult's wrath (heat everywhere, doubled patrols)",
                $"start={start} w0={w0:0.00} sludge={sludge} notMine={notMine} freed={freed} wrath={wrath} why={CultLife.LastWhy}", "cult");
            Check(cools && recruit && hunted && sooner && waits && looks,
                "cult life: at dawn the heat cools, the Cult recruits (not where prisoners went free), a hot region is hunted (cult watch posted, new patrols come looking), and a raid comes a day sooner where it runs hot, a day later where it is weak",
                $"cools={cools} ({CultLife.Heat(R)}) recruit={recruit} hunted={hunted} sooner={sooner} waits={waits} looks={looks}", "cult");
        }
        finally
        {
            if (hunter != null && IsInstanceValid(hunter)) hunter.QueueFree();
            await Frames(2);
            CultLife.RegionHere = region0; RoadEvents.Stage = stage0; QuestLog.Act = act0;
            ElementWorld.Reset(); ElementWorld.AutoStep = keepAuto;
            CultLife.Reset(); RoadEvents.Reset();
            StoryFlags.Load(saved);
        }
    }
}
