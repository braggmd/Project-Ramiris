using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Art;
using Remiris.Characters;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Shared;
using Remiris.Story;
using Remiris.Systems;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>12/31, tag "evenings": people on the benches of the small squares, friends at each other's tables, the sitting pose.</summary>
public partial class CoreLoopTest
{
    async Task EveningTests()
    {
        const string T = "evenings";
        StoryFlags.Clear(); Campaign.OpenedThisRun.Clear(); CityWorks.Reset(); CityClock.SkipTo(12f); WorldState.Set("act", 1); bool imm = LivingBodies.Immediate; LivingBodies.Immediate = true; var forced = Weather.Forced; Weather.Forced = WeatherKind.Clear;
        var errs = SideStreets.LoadEvenings(true); var pairs = SideStreets.SitPairs;
        Check(errs.Count == 0 && pairs.Count == 16 && pairs.Select(p => p.Lane).Distinct().Count() == 16 && pairs.Select(p => p.Who).Distinct().Count() == 16 && pairs.GroupBy(p => (p.Square, p.Turn)).All(g => g.Select(p => p.Bench).Distinct().Count() == g.Count()),
            "evenings sixteen pairs, everybody in one of them, a square and a talk for each, and no bench given out twice", string.Join("; ", errs), T);
        var at = new Vector3(-3000f, 300f, -3000f); var plaza = TestPlaza(at); await Frames(2); P.TeleportTo(at + Vector3.Up * 0.3f, 0f); WorldHome.Quiet = false; WorldHome.Build(plaza, P); await Frames(3);
        var k = WorldHome.Kit; var ss = k.Lanes; k.SetPhysicsProcess(false); k.FreezeFoes = true; ss.MomentsManual = true;
        void Go(Vector3 l) => P.TeleportTo(ss.ToGlobal(l + Vector3.Up * 0.3f), 0f);
        void Run(float s, System.Func<bool> until = null) { for (float t = 0f; t < s && until?.Invoke() != true; t += 0.1f) ss.LifeTick(0.1f, P.GlobalPosition); }
        void Day(SideStreets.SitPair p, bool bench, float hour) { CityClock.SkipTo(12f); if ((CityClock.Day + p.Turn) % 2 == 0 != bench) CityClock.Advance(1440); CityClock.SkipTo(hour); }
        Vector3 Mid(SideStreets.SitPair p) { var q = SideStreets.Squares.First(s => s.Id == p.Square); return new(q.X, 0f, q.Z); }

        // 1. every way to a bench is clear for a body (seats and carts of a full district stand)
        var a = pairs[0]; Day(a, true, 17f); bool before = SideStreets.PlanOf(a) == "";   // nobody has been brought home yet
        foreach (var b in CityWorks.Blocks) RegionKit.Demo(b, b.Plots.Count); for (int i = 0; i < 20; i++) ss._Process(1.1); await Frames(3);
        var stuck = new List<string>();
        foreach (var p in pairs) for (int slot = 0; slot < 2; slot++)
            {
                var way = SideStreets.WayToBench(p, slot); if (way.Count < 4 || way[0].DistanceTo(Mid(p)) < 20f) stuck.Add($"{p.Id}.{slot} short");
                for (int i = 0; i + 1 < way.Count; i++) { int n = Mathf.Max(1, Mathf.CeilToInt(way[i].DistanceTo(way[i + 1]) / 0.5f)); for (int j = 0; j <= n; j++) { var q = way[i].Lerp(way[i + 1], j / (float)n); if (Campaign.StreetBlocked(ss.ToGlobal(q + Vector3.Up * 0.1f), 0.28f)) { stuck.Add($"{p.Id}.{slot} at {q}"); i = 999; break; } } }
            }
        Check(stuck.Count == 0, "evenings a body fits every way from the lanes across the square to a bench", string.Join("; ", stuck.Take(6)), T);

        // 2. they are on the bench when you come, they are nowhere else, and they sit on it
        Day(a, true, 17f); Go(Mid(a)); Run(3f); var two = ss.Sitters.Where(s => s.Pair == a).ToList(); var own = ss.ResidentOf(a.Lane); var block = k.CityBlocks.First(b => b.Data.Id == a.Block); for (int i = 0; i < 12; i++) block.Tick(0.1f, P.GlobalPosition);
        var other = block.People.First(p => p.Def.Id == a.Who); await Frames(40); Run(0.2f); await Frames(30); var rigs = two.Select(s => s.Body.FindChildren("*", "", true, false).OfType<HumanRig>().FirstOrDefault()).ToList();
        var high = rigs.Where(r => r != null).Select(r => r.Hips.GlobalPosition.Y - r.GlobalPosition.Y).ToList();
        Check(before && two.Count == 2 && two.All(s => s.State == "sit") && (own.Body == null || !own.Body.Visible) && other.Where == "out" && !(other.Body?.Visible ?? false), "evenings before supper the two are on the bench and not at home as well", $"before={before} {string.Join(",", two.Select(s => s.State))} own={own.At} other={other.Where}", T);
        Check(high.Count == 2 && high.All(h => h is > 0.45f and < 0.7f), "evenings they sit: the hips are at the height of a bench", string.Join(" ", high.Select(h => h.ToString("0.00"))), T);

        // 3. sit with them, make friends of them, and what it is worth
        Go(SideStreets.BenchSeat(a, 0).Lerp(Mid(a), 0.18f)); Run(0.3f); bool prompt = ss.LifePrompt.Contains("Sit with"); float hour0 = CityClock.Hour; bool took = ss.Use(P.GlobalPosition), talk = k.Talk.Running; bool was = SideStreets.HasFriend(a.Who);
        k.Talk.Through(0); Run(0.3f); bool told = P.LastMessage.Contains("friends"); float gone = CityClock.Hour - hour0; ss.Use(P.GlobalPosition); string later = P.LastMessage;
        Check(prompt && took && talk && !was && SideStreets.HasFriend(a.Who) && told && gone is > 0.2f and < 0.6f && a.Later.Any(l => later.Contains(l.line)), "evenings sitting with them plays their talk, and saying the right thing makes friends of them", $"prompt={prompt} talk={talk} told={told} gone={gone:0.00} later='{later}'", T);

        // 4. they get up and go, by the lane, and come home; the next time they are seen walking up
        CityClock.SkipTo(18.45f); Go(Mid(a)); Run(1f); bool up = ss.Sitters.Any(s => s.Pair == a && s.State == "leaving"); Run(70f, () => ss.Sitters.All(s => s.Pair != a)); bool left = ss.Sitters.All(s => s.Pair != a); for (int i = 0; i < 12; i++) block.Tick(0.1f, P.GlobalPosition); bool home = other.Where == "home";
        Day(a, true, 16f); Run(1f); CityClock.SkipTo(16.6f); Run(1f); bool walk = ss.Sitters.Any(s => s.Pair == a && s.State == "coming"); Run(70f, () => ss.Sitters.Count(s => s.Pair == a && s.State == "sit" && s.Down >= 1f) == 2); bool sat = ss.Sitters.Count(s => s.Pair == a && s.State == "sit") == 2;
        bool act = Weather.Active; Weather.Active = true; Weather.Forced = WeatherKind.Rain; bool rain = SideStreets.PlanOf(a) == ""; Weather.Forced = WeatherKind.Clear; rain &= SideStreets.PlanOf(a) == "bench"; Weather.Active = act;
        Check(up && left && home && walk && sat && rain, "evenings they go home for supper by the lane, are seen walking up the next time, and stay in when it rains", $"up={up} left={left} home={home} walk={walk} sat={sat} rain={rain}", T);

        // 5. between those days a friend is at the table; both sit; neither appears in front of anybody
        Day(a, false, 19.5f); string plan = SideStreets.PlanOf(a); Go(own.Frame * new Vector3(0f, 0f, 16f)); Run(60f, () => ss.Sitters.Any(s => s.Pair == a && s.State == "visit")); Run(0.5f); var guest = ss.Sitters.FirstOrDefault(s => s.Pair == a && s.State == "visit"); bool shut = guest != null && !guest.Body.Visible; Go(own.Frame * new Vector3(1f, 0f, 1.6f)); Run(3f);
        bool seen = guest?.Body.Visible == true && own.Sit >= 1f; bool stranger = SideStreets.PlanOf(pairs[1]) == ""; WorldState.Set("lanes.table." + a.Lane, CityClock.Day); Go(guest == null ? own.Frame.Origin : guest.Seat + own.Frame.Basis * new Vector3(0.9f, 0f, 0.6f)); Run(0.3f); ss.Use(P.GlobalPosition); string at0 = P.LastMessage;
        Check(plan == "visit" && shut && seen && stranger && at0.Contains(a.Visit.line), "evenings on the days between a friend sits at the other's table, and has a word for you", $"plan={plan} shut={shut} seen={seen} stranger={stranger} said='{at0}'", T);

        // 6. a friend helps the work along
        int Grown(string who) => WorldState.GetInt($"works.post.{who}.grown", 0); StoryFlags.Set($"works.post.{a.Who}.open"); WorldState.Set("works.posts.paid", CityClock.Day); int g0 = Grown(a.Who); DistrictPosts.Dawn(CityClock.Day + 1); int with = Grown(a.Who) - g0; StoryFlags.Clear(a.Flag); g0 = Grown(a.Who); DistrictPosts.Dawn(CityClock.Day + 2); int alone = Grown(a.Who) - g0;
        Check(with - alone == Constants.FriendGrowth && alone > 0, "evenings somebody with a friend gets on faster with their work", $"with={with} alone={alone}", T);
        LivingBodies.Immediate = imm; Weather.Forced = forced; CityWorks.Reset(); StoryFlags.Clear(); P.Health.Heal(9999f); P.TeleportTo(at + Vector3.Up * 0.3f, 0f); WorldHome.Close(plaza); plaza.QueueFree(); WorldHome.Quiet = true; await Frames(3);
    }
}
