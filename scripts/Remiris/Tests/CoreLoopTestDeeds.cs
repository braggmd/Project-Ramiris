using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Shared;
using Remiris.Story;
using Remiris.Systems;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>12/30 people simulation: what each district remembers of the player and what that changes (Systems/Deeds). Tag: deeds.</summary>
public partial class CoreLoopTest
{
    async Task DeedsTests()
    {
        if (P == null) return;
        ReleaseAll();
        await AliveAgain();
        var flags0 = StoryFlags.All.ToList(); bool time0 = WorldTime.Enabled; var clock0 = CityClock.StartOverride;
        const string Ring = "lumen_ring", War = "warrenrow", B = "tallow_lane";
        var notices = new List<string>(); void Heard(string l) => notices.Add(l);
        void Fresh(int day = 3) { StoryFlags.Load(new List<string>()); WorldState.Set("act", 1); CityClock.Reset(); CityClock.StartOverride = (day - 1) * 1440 + 12 * 60; notices.Clear(); }
        var errs = Deeds.Validate();
        Deeds.Install(); CityWorks.Install();
        Deeds.Notice += Heard;
        var law = Law.Attach(this, P); law.SetProcess(false);
        RingFolk made = null;
        Blockout lv = null;
        try
        {
            // ---- known, secret, and the unsolved ones pinned on whoever is caught
            Fresh();
            int city0 = Meters.CityStanding();
            Deeds.Note("breakin_guardhouse", Ring, Deeds.Know.Secret);
            Deeds.Note("theft", Ring, Deeds.Know.Secret);
            bool secret = Deeds.Opinion(Ring) == 0 && Deeds.Nerves(Ring) == 3 && Deeds.OnEdge(Ring) && Meters.CityStanding() == city0 && notices.Count == 1 && Deeds.Lines().Single().Contains("2 things");
            var rumour = Deeds.StreetLine(Ring, false, 0);
            var over = Deeds.Overheard(Ring, 0);
            secret &= rumour.Kind == "rumour.theft" && over?.Kind == "theft";
            Deeds.Note("shadow_kill", Ring, Deeds.Know.Secret);
            bool good = Deeds.Nerves(Ring) == 3;   // nobody minds a dead thrall
            LawDriver.Report("theft", Ring, CityClock.Day);
            bool pinned = Deeds.Opinion(Ring) == -6 && Deeds.Band(Ring) == "wary" && !Deeds.OnEdge(Ring) && Deeds.Opinion(War) == 0 && Meters.CityStanding() < city0
                          && Deeds.Log().Count(e => e.State == Deeds.Know.Known) == 3 && Deeds.Log().Single(e => e.State == Deeds.Know.Secret).Kind == "shadow_kill" && notices.Any(n => n.Contains("worked out"));
            Deeds.Note("theft", Ring, Deeds.Know.Known); int twice = Deeds.Opinion(Ring); Deeds.Note("theft", Ring, Deeds.Know.Known);
            pinned &= twice == Deeds.Opinion(Ring);   // a spree counts twice a day at most
            Check(errs.Count == 0 && secret && good && pinned, "deeds an unsolved break-in puts the district on edge and costs the player nothing, until they are caught at something there: then all of it is put down to them",
                $"errs=[{string.Join("; ", errs.Take(4))}] secret={secret} good={good} pinned={pinned} op={Deeds.Opinion(Ring)} city {city0}->{Meters.CityStanding()} notices={string.Join(" / ", notices)}", "deeds");

            // ---- the days: news travels in one, feelings fade, a victim who saw the player tells at dawn, old deeds drop out
            Fresh();
            Deeds.Note("breakin_guardhouse", Ring, Deeds.Know.Known); Deeds.Note("breakin_soup_hall", War, Deeds.Know.Known); Deeds.Note("guard_down", "crown_terraces", Deeds.Know.Wakes);
            bool local = Deeds.StreetLine("inkward", false, 1).Line == "" && Deeds.StreetLine(War, false, 0).Kind == "deed.breakin_soup_hall" && Deeds.Opinion("crown_terraces") == 0;
            CityClock.StartOverride = null; CityClock.Reset(); CityClock.StartOverride = 3 * 1440 + 12 * 60;
            Deeds.Dawn(4);
            bool spread = Deeds.StreetLine("inkward", false, 1).Kind is "deed.breakin_guardhouse" or "deed.guard_down" && Deeds.Opinion(War) == -3 && Deeds.Opinion("crown_terraces") == -5 && Deeds.Log().All(e => e.State == Deeds.Know.Known);
            bool noSoup = !Enumerable.Range(0, 12).Any(_ => Deeds.StreetLine("inkward", false, 1).Kind.Contains("soup"));
            for (int d = 5; d <= 24; d++) Deeds.Dawn(d);
            bool faded = Deeds.Log().Count == 0 && WorldMap.Districts.All(d => Deeds.Opinion(d.Id) == 0 && Deeds.Nerves(d.Id) == 0) && !Deeds.Lines().Any();
            Check(local && spread && noSoup && faded, "deeds a street talks the same day and the city a day later (small things stay local), a guard cut down alone names the player at dawn, and feelings fade a point a dawn",
                $"local={local} spread={spread} noSoup={noSoup} faded={faded}", "deeds");

            // ---- prices, on the counter
            Fresh();
            int PriceIn(string d) => Merchants.StockNow(d, 1).Sum(i => Merchants.PriceOf(d, i));
            int usual = PriceIn(War), ring = PriceIn(Ring);
            WorldState.Set(Deeds.OpKey + War, 10); int dear = PriceIn(War); bool noteLow = Deeds.PriceNote(War).Length > 0;
            WorldState.Set(Deeds.OpKey + War, -10); int steep = PriceIn(War);
            bool price = usual > 0 && dear < usual && steep > usual && PriceIn(Ring) >= ring && noteLow && Deeds.PriceNote(War).Length > 0 && Deeds.PriceNote("inkward") == "";
            Check(price, "deeds shops in a district ask less of a player it trusts and more of one it has turned its back on, and the counter says why", $"usual={usual} trusted={dear} shut={steep} ring={ring}->{PriceIn(Ring)}", "deeds");

            // ---- witnesses and the law
            Fresh();
            made = RingFolk.Instance is { } there && IsInstanceValid(there) ? null : RingFolk.Build(this, new Vector3(9000f, 0f, 9000f));
            var folk = RingFolk.Instance;
            await Frames(2);
            var tam = folk.BodyOf("Tam"); var dace = folk.BodyOf("Dace"); var perrin = folk.BodyOf("Perrin");
            var at = tam.GlobalPosition + new Vector3(0.3f, 0f, 0f);
            bool guardFar = folk.NearestOut(at, 100f) is { } nearest && !nearest.who.Role.Contains("Guard");
            WorldState.Set(Deeds.OpKey + Ring, 12);
            bool away = law.Commit("theft", at) && law.LookedAway == 1 && law.Pending == 0 && LawDriver.Heat == 0f && !law.Last.Contains("fetch");
            bool worse = law.Commit("assault", at) && law.Pending == 1;   // friends still won't watch somebody beaten
            law.DebugReportNow(); law.Step(0.1f);
            worse &= Deeds.Log().Any(e => e.Kind == "fight" && e.State == Deeds.Know.Known) && LawDriver.Heat > 0f;
            Fresh();
            bool unseen = !law.Commit("theft", at + new Vector3(4000f, 0f, 0f)) && Deeds.Log().Single() is { Kind: "theft", State: Deeds.Know.Secret } && LawDriver.Heat == 0f;
            WorldState.Set(Deeds.OpKey + Ring, -8); Deeds.Amends(Ring);
            unseen &= Deeds.Opinion(Ring) == -4;
            Check(guardFar && away && worse && unseen, "deeds a street that trusts the player lets a small theft go but still reports a beating; a theft nobody saw becomes a rumour; a fine settles half of what a street holds against them",
                $"guardFar={guardFar} away={away} worse={worse} unseen={unseen} last={law.Last}", "deeds");

            // ---- named people have their own words, once
            Fresh();
            Deeds.Note("breakin_guardhouse", Ring, Deeds.Know.Secret);
            string g1 = TalkRing.Greet("Dace", "guard"), g2 = TalkRing.Greet("Dace", "guard");
            bool named = g1.Contains("draught") && !g2.Contains("draught");
            // ---- Bonds and Heart: the party was there whatever the city knows
            Fresh();
            StoryFlags.Set("companion.saiya.recruited"); WorldState.Set("party.slot1", "saiya");
            int lan = CompanionRules.Track("saiya", "lantern"); float thrum = Virtues.Recent("thrum");
            Deeds.Note("theft", Ring, Deeds.Know.Secret);
            bool party = CompanionRules.Track("saiya", "lantern") < lan && Virtues.Recent("thrum") < thrum;
            Check(named && party, "deeds a named regular has their own words for a deed, once; a companion who was there and the player's own habits count a theft the city never solved", $"named={named} party={party} g1={g1}", "deeds");

            // ---- the rebuilt lane: homes stand in the memory, people come back by themselves, or won't
            Fresh();
            var block = CityWorks.BlockOf(B);
            foreach (var p in block.Plots) CityWorks.ClearPlot(B, p.Id);
            CityWorks.Find(B, "dov"); CityWorks.Find(B, "betka");
            CityWorks.Settle(B, "n1", "dov", out _); CityWorks.Settle(B, "n2", "betka", out _); CityWorks.Dawn();
            bool stands = Deeds.Built(War) == 5 && Deeds.Band(War) == "warm" && StoryFlags.Has("deeds.homed.tallow_lane.betka");
            Deeds.Dawn(4); int found1 = block.People.Count(p => CityWorks.Found(B, p.Id));
            Deeds.Dawn(5); int found2 = block.People.Count(p => CityWorks.Found(B, p.Id));
            Deeds.Dawn(6); int found3 = block.People.Count(p => CityWorks.Found(B, p.Id));
            bool back = found1 == 3 && found2 == 3 && found3 == 4 && Deeds.Opinion(War) == 5 && notices.Count(n => n.Contains("walked back")) == 2;
            string newcomer = block.People.First(p => CityWorks.Found(B, p.Id) && !CityWorks.Homed(B, p.Id)).Id;
            WorldState.Set(Deeds.OpKey + War, -14);
            bool refuse = !CityWorks.Settle(B, "s1", newcomer, out var why) && why.Contains("unpack") && CityWorks.WhyNotSettle(B, "s1", "dov") == "";   // those who live there may still move house
            bool nobody = true; { int f = block.People.Count(p => CityWorks.Found(B, p.Id)); Deeds.Dawn(9); nobody = f == block.People.Count(p => CityWorks.Found(B, p.Id)); }
            for (int d = 10; d < 16; d++) Deeds.Dawn(d);
            bool passes = CityWorks.Settle(B, "s1", newcomer, out _);
            Check(stands && back && refuse && nobody && passes, "deeds homes on a rebuilt lane stand in the district's memory; word gets round and the lost walk home by themselves, one every two days; after bad deeds they won't move in until the street calms",
                $"stands={stands} ({Deeds.Built(War)}) back={back} ({found1},{found2},{found3}) refuse={refuse} ({why}) nobody={nobody} passes={passes}", "deeds");

            // ---- on the street: a passer-by says it, two of them talk about it, and a save carries it
            Fresh();
            Remiris.Art.LivingBodies.Immediate = true;
            lv = Blockout.Build(this, "world", new Vector3(-68000f, 0f, -64000f), null, spawnFoes: false);
            await Frames(3);
            var k = (RegionKit)lv.Kit; k.FreezeFoes = true;
            PacingDirector.Fight.Force(PacingDirector.Fight.Phase.Calm, 60f);
            RegionKit.ResetNews();
            Deeds.Note("breakin_soup_hall", War, Deeds.Know.Known);
            var kept = StoryFlags.All.ToList(); StoryFlags.Clear(); bool gone = Deeds.Log().Count == 0; StoryFlags.Load(kept);
            var c = k.DistrictAt[War].at;
            k.Feet = c + Vector3.Up * 0.5f;
            for (int i = 0; i < 8; i++) k.LifeStep(c, 0.25f);
            var npc = k.Npcs.Where(n => n.District == War && n.Body != null && n.Word != "home").OrderBy(n => n.Pos.DistanceTo(c)).FirstOrDefault();
            int t0 = k.Talks;
            for (int i = 0; i < 4 && npc != null && k.Talks == t0; i++) { k.Feet = npc.Pos; k.LifeStep(npc.Pos, 0.25f); }
            bool says = k.LastTalkKind == "deed.breakin_soup_hall";
            string said = k.LastTalk;
            bool saved = gone && Deeds.Opinion(War) == -4;
            Deeds.Note("theft", War, Deeds.Know.Secret);
            var other = k.Npcs.FirstOrDefault(n => n != npc && n.District == War && n.Body != null && n.Word != "home");
            int o0 = k.Overheard;
            if (npc != null && other != null)
            {
                var me = npc.Pos + new Vector3(0f, 0f, 6f); k.Feet = me;
                for (int i = 0; i < 300 && k.Overheard == o0; i++) { other.Pos = npc.Pos + new Vector3(1f, 0f, 0f); k.LifeStep(me, 0.01f); }
            }
            bool overheard = k.Overheard == o0 + 1 && k.LastTalkKind == "overheard.theft";
            Check(says && saved && overheard, "deeds a passer-by brings up the break-in as the player walks up, two others talk about a theft nobody has solved while the thief walks by, and a save carries it all",
                $"says={says} ({said}) saved={saved} overheard={overheard} ({k.LastTalk})", "deeds");
            k.Feet = null;
        }
        finally
        {
            Deeds.Notice -= Heard;
            Remiris.Art.LivingBodies.Immediate = false;
            law.QueueFree(); made?.QueueFree(); lv?.QueueFree();
            await Frames(2);
            CityClock.StartOverride = clock0; CityClock.Reset(); WorldTime.Enabled = time0;
            StoryFlags.Load(flags0);
        }
    }
}
