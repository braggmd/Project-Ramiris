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

/// <summary>v9 living world (12/04): the townsfolk talk about the player's deeds and react to their name on the street. Tag: town.</summary>
public partial class CoreLoopTest
{
    async Task TownTalkTests()
    {
        var saved = StoryFlags.All.ToList();
        Remiris.Art.LivingBodies.Immediate = true;   // the talk needs a regular with a body on the first life steps (0013 makes them over a few steps in play)
        var lv = Blockout.Build(this, "world", new Vector3(-64000f, 0f, -64000f), null, spawnFoes: false);
        await Frames(3);
        var k = (RegionKit)lv.Kit;
        k.FreezeFoes = true;
        try
        {
            PacingDirector.Fight.Force(PacingDirector.Fight.Phase.Calm, 60f);
            RegionKit.ResetNews(); RegionKit.HookNews();
            // ---- lines: every news kind has its lines; the story thread's street lines are there
            string[] kinds = { "bounty_paid", "road_helped", "road_left", "slew_warden", "slew_hulk", "slew_binder", "slew_captain", "calmed", "sky_whale", "arson" };
            bool lines = kinds.All(x => RegionKit.TalkLines("news." + x + ".any") >= 2 || RegionKit.TalkLines("news." + x) >= 2) && LivingWorldText.Count("player.greet") > 0 && LivingWorldText.Count("player.known_hero") > 0;

            // ---- news spreads: its own district the same day, the rest of the city a day later, gone after NewsDays
            int d0 = CityClock.Day;
            RegionKit.Tell("bounty_paid", "Canal rats", fame: 1, district: "warrenrow");
            bool here = RegionKit.HeardIn("warrenrow", d0).Any(n => n.Kind == "bounty_paid");
            bool notYet = !RegionKit.HeardIn("lumen_ring", d0).Any();
            bool spread = RegionKit.HeardIn("lumen_ring", d0 + 1).Any(n => n.What == "Canal rats");
            bool old = !RegionKit.HeardIn("warrenrow", d0 + RegionKit.NewsDays + 1).Any();
            // a roadside event helped is news from the road
            RoadEvents.Load(); RoadEvents.Reset();
            var calm = RoadEvents.All.Values.First(e => !e.Fight);
            RoadEvents.Start(calm.Id, this, Vector3.Zero, null, 2, d0);
            RoadEvents.Finish("helped");
            var last = RegionKit.NewsNow().Last();
            bool road = last.Kind == "road_helped" && last.District == "" && last.What == calm.Title;

            // ---- talk: walk up to a Warrenrow regular; they tell the news, then keep quiet a while
            RegionKit.ResetNews();
            RegionKit.Tell("bounty_paid", "Canal rats", fame: 1, district: "warrenrow");
            var c = k.DistrictAt["warrenrow"].at;
            k.Feet = c + Vector3.Up * 0.5f;
            for (int i = 0; i < 8; i++) k.LifeStep(c, 0.25f);
            var npc = k.Npcs.Where(n => n.District == "warrenrow" && n.Body != null && n.Word != "home").OrderBy(n => n.Pos.DistanceTo(c)).FirstOrDefault();
            int t0 = k.Talks;
            string said = "", kind = "";
            if (npc != null)
            {
                for (int i = 0; i < 4 && k.Talks == t0; i++) { k.Feet = npc.Pos; k.LifeStep(npc.Pos, 0.25f); }
                said = k.LastTalk; kind = k.LastTalkKind;
            }
            bool talked = k.Talks == t0 + 1 && kind == "news.bounty_paid" && said.Contains("Canal rats");
            for (int i = 0; i < 4 && npc != null; i++) { k.Feet = npc.Pos; k.LifeStep(npc.Pos, 0.25f); }
            bool gap = k.Talks == t0 + 1;

            // ---- overheard: two regulars standing together trade the news (the story thread's pairs), the second answers
            bool overheard = false;
            var npc2 = npc == null ? null : k.Npcs.FirstOrDefault(n => n != npc && n.District == "warrenrow" && n.Body != null && n.Word != "home");
            if (npc2 != null)
            {
                RegionKit.ResetNews();
                RegionKit.Tell("road_helped", "the axle caravan", district: "warrenrow");
                npc2.Pos = npc.Pos + new Vector3(1f, 0f, 0f);
                int o0 = k.Overheard;
                var me2 = npc.Pos + new Vector3(0f, 0f, 6f);
                k.Feet = me2;
                for (int i = 0; i < 300 && k.Overheard == o0; i++) { npc2.Pos = npc.Pos + new Vector3(1f, 0f, 0f); k.LifeStep(me2, 0.01f); }
                overheard = k.Overheard == o0 + 1 && k.LastTalkKind == "overheard.road_helped" && k.LastTalk.Contains("the axle caravan");
            }
            // ---- the city works: a finished work is news for the whole city, and lit lanes bring people out at night
            RegionKit.ResetNews();
            RegionKit.WorksFinished("lamps", 1);
            bool works = RegionKit.WorkDone("lamps") && RegionKit.NewsNow().Last().Kind == "works_lamps" && RegionKit.TalkLines("news.works_lamps.good") > 0;

            // ---- standing: a known hero is greeted as one; a feared one is given room; a wanted one makes people cower
            RegionKit.ResetNews();
            WorldState.Set(RegionKit.FameKey, RegionKit.FameNeeded);
            bool hero = npc != null && RegionKit.Standing() == "hero" && k.LineFor(npc).kind == "hero";
            WorldState.Set(RegionKit.FameKey, 0); WorldState.Set(RegionKit.FearKey, 5);
            bool aside = false;
            if (npc != null)
            {
                var me = npc.Pos + new Vector3(1f, 0f, 0f);
                float before = (npc.Pos - me).Length();
                k.Feet = me;
                for (int i = 0; i < 4; i++) k.LifeStep(me, 0.25f);
                aside = RegionKit.Standing() == "feared" && k.AsideNow > 0 && (npc.Pos - me).Length() > before + 0.5f;
            }
            WorldState.Set("wanted", 1);
            bool cower = npc != null && k.PoseOf(npc) == "cower" && k.LineFor(npc).kind is "wanted" or "guard";
            WorldState.Set("wanted", 0);

            Check(lines && here && notYet && spread && old && road,
                "town news: every deed kind has lines; a district hears its own news the same day and the rest of the city a day later; old news is dropped; a roadside event helped is news from the road",
                $"lines={lines} here={here} notYet={notYet} spread={spread} old={old} road={road} ({last.Kind}/{last.District}/{last.What})", "town");
            Check(talked && gap && overheard && works && hero && aside && cower,
                "town talk: a regular tells the player the district's news as they walk up, then keeps quiet a while; two regulars trade the news between them; a finished city work is news for the whole city; a known hero is greeted as one, a feared one is given room, and people cower near a wanted one",
                $"npc={npc?.Id}/{npc?.Job} talked={talked} ({kind}: {said}) gap={gap} overheard={overheard} ({k.LastTalk}) works={works} hero={hero} aside={aside} cower={cower}", "town");
        }
        finally
        {
            k.Feet = null;
            Remiris.Art.LivingBodies.Immediate = false;
            lv.QueueFree(); await Frames(2);
            RoadEvents.Reset();
            PacingDirector.Fight.Force(PacingDirector.Fight.Phase.Calm, 0.1f);
            StoryFlags.Load(saved);
        }
    }
}
