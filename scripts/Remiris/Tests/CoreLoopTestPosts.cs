using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Shared;
using Remiris.Story;
using Remiris.Systems;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>12/30 rebuilt districts at work (Systems/DistrictPosts): stalls, beats and supply rounds, the steward, the week's money. Tag: posts.</summary>
public partial class CoreLoopTest
{
    async Task DistrictPostsTests()
    {
        if (P == null) return;
        ReleaseAll();
        await AliveAgain();
        P.CutsceneLock = false;
        var flags0 = StoryFlags.All.ToList(); var pos0 = P.GlobalPosition; float yaw0 = P.GlobalRotation.Y;
        const string War = "warrenrow", T = "tallow_lane", Dust = "dustveil";
        var told = new List<string>(); void Heard(string l) => told.Add(l);
        var errs = DistrictPosts.Validate();
        CityWorks.Install(); DistrictPosts.Install();
        DistrictPosts.Notice += Heard;
        int day = 1;
        void Fresh(int marks) { StoryFlags.Load(new List<string>()); WorldState.Set("act", 1); WorldState.Set(Purse.MoneyKey, marks); day = CityClock.Day; told.Clear(); }
        void House(string block, params string[] who)
        {
            var b = CityWorks.BlockOf(block);
            for (int i = 0; i < who.Length; i++) { CityWorks.ClearPlot(block, b.Plots[i].Id, force: true); CityWorks.Find(block, who[i]); CityWorks.Settle(block, b.Plots[i].Id, who[i], out _); }
            CityWorks.Dawn();
        }
        void Days(int n) { for (int i = 0; i < n; i++) { CityWorks.Dawn(); DistrictPosts.Dawn(++day); } }
        bool Open(string who) => DistrictPosts.OpenPost(who, out _);
        try
        {
            // ---- opening: a home first, marks once, and it grows by itself
            Fresh(1000);
            Days(20);
            bool idle = Purse.Marks == 1000 && told.Count == 0 && !DistrictPosts.Lines().Any() && DistrictPosts.Summary(War) == "";
            bool roof = !DistrictPosts.OpenPost("betka", out var why) && why.Contains("roof");
            House(T, "betka", "dov", "janek");
            bool once = Open("betka") && Purse.Marks == 1000 - Constants.PostCost && !Open("betka") && DistrictPosts.Level("betka") == 1;
            WorldState.Set(Purse.MoneyKey, 5); bool poor = !DistrictPosts.OpenPost("dov", out why) && why.Contains("5"); WorldState.Set(Purse.MoneyKey, 900);
            var sizes = new List<int>(); for (int i = 0; i < 12; i++) { Days(1); sizes.Add(DistrictPosts.Level("betka")); }
            int alone = sizes.IndexOf(3) + 1;
            Check(errs.Count == 0 && idle && roof && once && poor && sizes.SequenceEqual(sizes.OrderBy(x => x)) && alone == 11, "posts someone with a home on a rebuilt block starts work for marks, once, and the work grows through three sizes by itself",
                $"errs=[{string.Join("; ", errs.Take(4))}] idle={idle} roof={roof} once={once} poor={poor} sizes={string.Join("", sizes)}", "posts");

            // ---- it compounds: supply speeds the rest and lifts the takings, beats keep them, prices and packs feel it
            Fresh(1000); House(T, "betka", "dov", "janek");
            int shop0 = Merchants.StockNow(War, 1).Sum(i => Merchants.PriceOf(War, i));
            Open("betka"); int one = DistrictPosts.Takings(War);
            Open("dov"); int safe = DistrictPosts.Takings(War);
            Open("janek"); int fed = DistrictPosts.Takings(War);
            int with = 0; while (DistrictPosts.Level("betka") < 3 && with < 40) { Days(1); with++; }
            Days(12); int grown = DistrictPosts.Takings(War);
            int shop1 = Merchants.StockNow(War, 1).Sum(i => Merchants.PriceOf(War, i));
            bool compound = one < safe && safe < fed && grown >= one * 4 && with < alone;
            bool feels = DistrictPosts.BeatDays(War) > 0 && DistrictPosts.BeatDays(Dust) == 0 && shop1 < shop0 && DistrictPosts.PriceNote(War).Length > 0 && DistrictPosts.PriceNote(Dust) == "" && DistrictPosts.PriceMult(Dust) == 1f;
            Check(compound && feels, "posts feed each other: supply makes the rest grow faster and earn more, a beat keeps the takings safe and beaten packs away longer, and shops there ask less",
                $"takings {one}, {safe} with a beat, {fed} with supply, {grown} grown; days to thrive {alone} alone, {with} helped; pack days +{DistrictPosts.BeatDays(War)} shop {shop0}->{shop1}", "posts");

            // ---- no chores: the week's money comes by itself, one line a week, and nothing shrinks
            Fresh(1000); House(T, "betka", "dov");
            Open("betka"); int before = Purse.Marks;
            Days(6); bool held = Purse.Marks == before && told.Count == 0;
            Days(1); bool came = Purse.Marks > before && told.Count == 1 && told[0].Contains((Purse.Marks - before).ToString("N0")) && DistrictPosts.Chest(War) == 0;
            Days(21); bool weekly = told.Count == 4;
            int level = DistrictPosts.Level("betka"), m1 = Purse.Marks; DistrictPosts.Dawn(day += 60);   // a long time away, in one go
            bool away = DistrictPosts.Level("betka") == level && Purse.Marks > m1 && told.Count == 5;
            Check(held && came && weekly && away, "posts there is nothing to collect or keep up: the takings reach the purse once a week with one line, however long the player is away", $"held={held} came={came} lines={told.Count} away={away} say='{told.FirstOrDefault()}'", "posts");

            // ---- handed off: a steward opens the rest and fits out the trades from the takings alone
            Fresh(1000); House(T, "betka", "dov", "janek", "perrin", "wilma", "lise"); House("hemp_walk", "ines", "gorran", "minna", "tobiah", "odette");
            Open("betka");
            bool early = !DistrictPosts.NameSteward("betka", out why) && why.Length > 0 && !DistrictPosts.NameSteward("dov", out _) && !DistrictPosts.SetOrder(War, "city");
            Open("perrin");
            bool named = DistrictPosts.NameSteward("betka", out _) && DistrictPosts.Steward(War) == "betka" && DistrictPosts.Order(War) == "grow";
            int purse = Purse.Marks, d0 = day, allOpen = 0, allFit = 0;
            string[] folk = CityWorks.BlockOf(T).People.Concat(CityWorks.BlockOf("hemp_walk").People).Select(p => p.Id).ToArray();
            var opened = new List<string>();
            while (day - d0 < 200 && allFit == 0)
            {
                Days(1);
                foreach (var w in folk) if (DistrictPosts.Opened(w) && !opened.Contains(w)) opened.Add(w);
                if (allOpen == 0 && opened.Count == 11) { allOpen = day - d0; purse = Purse.Marks - purse; }
                if (CityWorks.BlockOf(T).People.All(p => CityWorks.Fitted(T, p.Id)) && CityWorks.BlockOf("hemp_walk").People.All(p => CityWorks.Fitted("hemp_walk", p.Id))) allFit = day - d0;
            }
            bool ran = purse == 0 && allOpen is > 5 and < 60 && allFit > allOpen && opened.Take(4).Select(w => DistrictPosts.Of(w).Kind).Distinct().Count() == 3;
            int then = Purse.Marks; told.Clear(); Days(7); int week = Purse.Marks - then;
            ran &= week > 200 && told.Count == 1;   // nothing left to build: it comes to the player
            Check(early && named && ran, "posts with two open a steward takes over: they open the rest and fit out every trade from the takings alone, a round and a beat first, and send the marks on when nothing is left to build",
                $"early={early} named={named} all open after {allOpen} days, all fitted after {allFit}, touched the purse by {purse}, then {week} a week; order {string.Join(",", opened)}", "posts");

            // ---- the other orders, a helping hand in the next district, a save, a crowded block
            WorldState.Set("act", 2); int given = CityWorks.GivenToWorks; then = Purse.Marks;
            bool city = DistrictPosts.SetOrder(War, "city") && !DistrictPosts.SetOrder(War, "gold"); Days(7);
            city &= CityWorks.GivenToWorks > given && Purse.Marks == then && DistrictPosts.Lines().Single().Contains("King's Works");
            House("elbow_row", "maud", "oswin", "pia", "orlo", "yusa");
            bool hand = DistrictPosts.Cost(Dust) == Constants.PostCostHelped && DistrictPosts.Cost(War) == Constants.PostCost;
            WorldState.Set(Purse.MoneyKey, 1000); Open("maud"); Open("oswin"); hand &= Purse.Marks == 1000 - 2 * Constants.PostCostHelped && DistrictPosts.NameSteward("maud", out _);
            CityWorks.Find("elbow_row", "dunstan"); CityWorks.Settle("elbow_row", CityWorks.PlotFor("elbow_row", "maud"), "dunstan", out _);
            bool rest = CityWorks.Lodges("elbow_row", "maud") && DistrictPosts.Steward(Dust) == "" && DistrictPosts.Open(Dust) == 1 && DistrictPosts.Opened("maud") && DistrictPosts.Steward(War) == "betka";
            var kept = StoryFlags.All.ToList(); int take = DistrictPosts.Takings(War);
            CityWorks.Reset(); bool gone = DistrictPosts.Open(War) == 0 && DistrictPosts.Steward(War) == "";
            StoryFlags.Load(kept); bool back = DistrictPosts.Takings(War) == take && DistrictPosts.Order(War) == "city" && DistrictPosts.Level("betka") == 3;
            Check(city && hand && rest && gone && back, "posts a steward can give the takings to the King's Works instead; a district that runs whole makes the next one cheaper to start; work rests with whoever loses their plot; a save carries it all",
                $"city={city} hand={hand} rest={rest} gone={gone} back={back}", "posts");

            await PostsWorldTests();
        }
        finally
        {
            DistrictPosts.Notice -= Heard;
            StoryFlags.Load(flags0);
            P.TeleportTo(pos0, yaw0); P.Health.Heal(999f);
        }
        await Frames(2);
    }

    /// <summary>On the lane itself: the page at a door, what stands by it, who walks at night, and the journal.</summary>
    async Task PostsWorldTests()
    {
        const string T = "tallow_lane";
        StoryFlags.Clear(); Campaign.OpenedThisRun.Clear(); CityClock.SkipTo(10f);
        WorldState.Set("act", 1); WorldState.Set(Purse.MoneyKey, 1000);
        var at = new Vector3(-3000f, 300f, -3000f);
        var plaza = TestPlaza(at);
        await Frames(2);
        P.TeleportTo(at + Vector3.Up * 0.3f, 0f);
        WorldHome.Quiet = false;
        WorldHome.Build(plaza, P);
        await Frames(3);
        var k = WorldHome.Kit;
        var lane = k?.CityBlocks.FirstOrDefault(x => x.Data.Id == T);
        if (lane != null)
        {
            k.SetPhysicsProcess(false); k.FreezeFoes = true;
            foreach (var p in lane.Data.Plots) CityWorks.ClearPlot(T, p.Id);
            foreach (var (plot, who) in new[] { ("n1", "dov"), ("n2", "betka"), ("s1", "janek"), ("s2", "lise"), ("n3", "wilma"), ("s3", "perrin") }) { CityWorks.Find(T, who); CityWorks.Settle(T, plot, who, out _); }
            CityWorks.Dawn();
            void Go(Vector3 local) => P.TeleportTo(lane.ToGlobal(local) + Vector3.Up * 0.3f, 0f);
            Go(new Vector3(-34f, 0f, 0f)); await Frames(2);
            for (int i = 0; i < 10; i++) k.Step(0.6f);
            k.Talk.Through();
            var page = P.PauseUi?.BlockUi;
            bool rows = false, said = false, steward = false;
            if (page != null)
            {
                page.Open(P, T, "n2"); rows = page.Rows.Contains("post:betka") && !page.Rows.Any(r => r.StartsWith("steward"));
                said = page.Take("post:betka") && page.LastSay.StartsWith("Betka Rowe:") && !page.Rows.Contains("post:betka"); page.Close();
                page.Open(P, T, "n1"); page.Take("post:dov"); steward = page.Take("steward:dov") && page.LastSay.Contains("Dov Harrow") && page.Rows.Contains("order:city") && !page.Rows.Contains("order:grow");
                steward &= page.Take("order:purse") && DistrictPosts.Order("warrenrow") == "purse" && page.Rows.Contains("order:grow"); page.Close();
            }
            DistrictPosts.OpenPost("janek", out _);
            for (int i = 0; i < 3; i++) k.Step(0.6f);
            var shown = lane.Plots.Where(n => n.Post != null).Select(n => n.PostOf).ToList();
            for (int i = 0; i < 12; i++) DistrictPosts.Dawn(CityClock.Day + i);
            k.Step(0.6f);
            bool look = shown.SequenceEqual(new[] { "dov:1", "betka:1", "janek:1" }) && lane.Plots.First(n => n.Who == "betka").PostOf == "betka:3";
            var dov = lane.People.First(p => p.Def.Id == "dov"); var betka = lane.People.First(p => p.Def.Id == "betka");
            float reach = 0f, stall = 99f; bool stray = false;
            for (int i = 0; i < 4000; i++)
            {
                k.Talk.Through(); lane.Tick(0.1f, P.GlobalPosition);
                if (i > 200) reach = Mathf.Max(reach, Mathf.Abs(dov.Pos.X));
                stall = Mathf.Min(stall, (betka.Pos - (lane.Plots.First(n => n.Who == "betka").Post.Position)).Length());
                stray |= lane.People.Any(p => p.Where == "home" && (Mathf.Abs(p.Pos.X) > lane.Data.Length * 0.5f + 1f || Mathf.Abs(p.Pos.Z) > lane.Data.Width * 0.5f));
            }
            CityClock.SkipTo(23f); k.Step(0.6f);
            bool night = dov.Where == "home" && betka.Where == "abed";
            CityClock.SkipTo(10f); k.Step(0.6f);
            Check(rows && said && steward && look && reach > 15f && stall < 2f && !stray && night, "posts on the lane: a door's page starts the work, names the steward and takes the standing order; a stall, a beat's lamps or crates stand there and grow; the beat is walked end to end, at night too",
                $"rows={rows} said={said} steward={steward} shown={string.Join(",", shown)} now={string.Join(",", lane.Plots.Select(n => n.PostOf))} reach={reach:0} stall={stall:0.0} stray={stray} night={night}", "posts");
            string book = StoryJournal.Build("");
            Check(book.Contains("Your streets at work") && book.Contains("Dov Harrow runs it"), "posts the journal says what each district's work brings and who runs it", $"has={book.Contains("Your streets at work")}", "posts");
        }
        else Check(false, "posts Tallow Lane stands in the world city", $"kit={k != null}", "posts");
        WorldHome.Close(plaza); plaza.QueueFree(); WorldHome.Quiet = true;
        await Frames(3);
    }
}
