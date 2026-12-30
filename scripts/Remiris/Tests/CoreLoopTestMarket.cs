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

namespace Remiris.Tests;

/// <summary>12/30, Chapter 3: three houses in Dustveil that share one squad (Levels/BreakInSquad.cs) and the quest about them.
/// Tag: market. The ways in are walked under tag breakin.</summary>
public partial class CoreLoopTest
{
    async Task MarketTests()
    {
        ReleaseAll();
        var kept = StoryFlags.All.ToList();
        const string Loft = "horn_loft", Toll = "toll_house", Buyer = "buyers_rooms", Sq = "dust", Dust = "dustveil";
        var yard = new Node3D { Name = "MarketYard" }; _main.AddChild(yard);
        var floor = new CsgBox3D { Name = "MarketFloor", Size = new Vector3(110f, 1f, 110f), UseCollision = true }; yard.AddChild(floor);
        var c = new Vector3(6000f, 300f, 5000f); floor.GlobalPosition = c + Vector3.Down * 0.5f;
        var told = new List<string>();
        void Fresh() { StoryFlags.Clear(); told.Clear(); WorldState.Set(Purse.MoneyKey, 0); }
        async Task<BreakIn> Up(string id) { var d = BreakIn.Get(id); var b = BreakIn.Build(yard, d, c - d.At); b.Tell = told.Add; await Frames(4); P.ClearCrouch(); P.TeleportTo(b.W(d.Front + new Vector3(0f, 0.06f, -24f)), 0f); await Frames(2); return b; }
        async Task Gone(BreakIn b) { b.End(); b.QueueFree(); await Frames(3); }
        int Men(BreakIn b) => b.Foes.Count(e => IsInstanceValid(e) && !e.Health.IsDead && e.HasMeta("squad"));
        async Task RingIt(BreakIn b)
        {   // struck by a player nobody has seen
            foreach (var e in b.Foes) e.Freeze_(true);
            P.TeleportTo(b.W(b.D.Bell.Ropes[0]) + Vector3.Up * 0.06f, 0f); await Frames(2);
            b.DebugBlade = true; b.Tick(0.016f);
            for (int i = 0; i < 60 * (Constants.BellAnswerSeconds + 1f); i++) { P.Health.Heal(999f); await Frames(1); }
        }

        // ---- one squad: it sits with the buyer, a bell at the toll house takes it there, and there it stays
        Fresh();
        {
            var b = await Up(Buyer); b.Begin(P); int home = Men(b), all = b.Foes.Count; string sat = b.ArriveLine(); await Gone(b);
            b = await Up(Toll); b.Begin(P); int quiet = Men(b); string away = b.ArriveLine(); await RingIt(b); int came = Men(b); string at = BreakIn.SquadAt(Sq); await Gone(b);
            b = await Up(Buyer); b.Begin(P); int left = Men(b); await Gone(b);
            b = await Up(Toll); b.Begin(P); int stays = Men(b); await Gone(b);
            Check(home == 4 && quiet == 0 && came == 4 && at == Toll && left == 0 && stays == 4 && all == 4 + BreakIn.Get(Buyer).Foes.Count && sat == StoryDraft.SquadIn && away.Contains("buyer's house"),
                "market squad: it sits in the buyer's house, a bell at the toll house empties that house, and the squad stays where it was called", $"home={home} quiet={quiet} came={came} at={at} left={left} stays={stays} '{away}'", "market");
        }
        // ---- its dead stay dead, and with the last of them the bells mean nothing
        Fresh();
        {
            var b = await Up(Buyer); b.Begin(P);
            foreach (var e in b.Foes.Where(e => e.HasMeta("squad")).Take(2).ToList()) e.Health.Damage(99999f, P);
            await Frames(2); await Gone(b);
            b = await Up(Buyer); b.Begin(P); int two = Men(b);
            foreach (var e in b.Foes.Where(e => e.HasMeta("squad")).ToList()) e.Health.Damage(99999f, P);
            await Frames(2); bool said = told.Contains(StoryDraft.SquadBeaten); await Gone(b);
            b = await Up(Loft); b.Begin(P); await RingIt(b); int none = Men(b); bool nobody = told.Contains(StoryDraft.SquadNone); await Gone(b);
            Check(two == 2 && said && none == 0 && nobody && StoryFlags.Has("squad.dust.left.none"), "market squad: its dead stay dead between visits, and a bell with nobody left to hear it brings nobody", $"two={two} said={said} none={none} nobody={nobody}", "market");
            BreakIn.HireSquad(Sq);
            Check(BreakIn.SquadLeft(Sq) == 4 && BreakIn.SquadAt(Sq) == Buyer && !StoryFlags.Has("squad.dust.left.none"), "market squad: a buyer with money hires four more", $"left={BreakIn.SquadLeft(Sq)} at={BreakIn.SquadAt(Sq)}", "market");
        }
        // ---- the writ: the watch holds one street, and that house is alone
        Fresh();
        {
            StoryFlags.Set("squad.dust.held.buyers_rooms");
            var b = await Up(Buyer); b.Begin(P); int inside = Men(b); await RingIt(b); int came = Men(b); bool said = told.Contains(StoryDraft.SquadStopped); await Gone(b);
            Check(inside == 0 && came == 0 && said, "market writ: with the watch in its street the buyer's house has no squad, and its bell brings none", $"inside={inside} came={came} said={said}", "market");
        }
        // ---- how Dustveil feels: a friend's way in, extra men, and a neighbour's beat
        {
            async Task<(bool open, int men, int squad)> Mood(int opinion) { Fresh(); WorldState.Set("deeds.op." + Dust, opinion); var b = await Up(Loft); b.Begin(P); BreakIn.MoveSquad(Sq, Buyer); var r = (b.Barriers.First(x => x.Def.Id == b.D.Friend).Open, b.Foes.Count, Men(b)); await Gone(b); return r; }
            var plain = await Mood(0); var liked = await Mood(Constants.DeedWarm); var hated = await Mood(-Constants.DeedWarm);
            Check(!plain.open && liked.open && !hated.open && liked.men == plain.men && hated.men == plain.men + 1, "market mood: where Dustveil likes the player a way in stands open, and where it doesn't there is one more man", $"plain={plain} liked={liked} hated={hated}", "market");
            Fresh(); CityWorks.Install(); DistrictPosts.Install(); WorldState.Set(Purse.MoneyKey, 9000);
            string who = "", block = "";
            foreach (var x in CityWorks.Blocks.Where(x => x.District == Dust)) foreach (var p in x.People) if (who == "" && DistrictPosts.Of(p.Id)?.Kind == "beat") { who = p.Id; block = x.Id; }
            int full = BreakIn.SquadStrength(Sq, Dust); bool shut = !BreakIn.Liked(Dust);
            if (who.Length > 0)
            {
                CityWorks.ClearPlot(block, CityWorks.BlockOf(block).Plots[0].Id, force: true); CityWorks.Find(block, who); CityWorks.Settle(block, CityWorks.BlockOf(block).Plots[0].Id, who, out _); CityWorks.Dawn();
                DistrictPosts.OpenPost(who, out _);
            }
            Check(who.Length > 0 && full == 4 && BreakIn.SquadStrength(Sq, Dust) == 3 && BreakIn.SquadLeft(Sq) == 4 && shut, "market district work: somebody the player brought home to Dustveil walks a beat, and it keeps one of the four busy", $"who={who} {full}->{BreakIn.SquadStrength(Sq, Dust)}", "market");
        }
        // ---- the shelf is wired: lifting the book calls the squad back from wherever it was drawn to, unless the rope is cut
        Fresh();
        {
            BreakIn.MoveSquad(Sq, Loft);
            var b = await Up(Buyer); b.Begin(P); int before = Men(b); foreach (var e in b.Foes) e.Freeze_(true);
            P.TeleportTo(b.W(b.D.Goal) + Vector3.Up * 0.06f, 0f); await Frames(2); b.DebugUse = true; b.Tick(0.016f); b.Tick(0.016f);
            for (int i = 0; i < 60 * (Constants.BellAnswerSeconds + 1f); i++) { P.Health.Heal(999f); await Frames(1); }
            int back = Men(b); bool gotIt = b.Reached; await Gone(b);
            Check(before == 0 && gotIt && back == 4 && BreakIn.SquadAt(Sq) == Buyer, "market book: the wired shelf rings the bell and brings the squad home", $"before={before} got={gotIt} back={back}", "market");
        }
        // ---- a ramp's top is flush with the floor it leads to: a raised lip lets a player up and never down again
        {
            Fresh(); var bad = new List<string>(); int tried = 0;
            foreach (var d in BreakIn.All.Where(d => d.Shapes.Any(s => s.Width > 0f)))
            {
                var b = await Up(d.Id);
                foreach (var r in d.Shapes.Where(s => s.To != null).Select(s => (From: s.From!.Value, To: s.To!.Value)))
                {
                    tried++; var on = (r.To - r.From).Slide(Vector3.Up).Normalized();
                    using var ray = PhysicsRayQueryParameters3D.Create(b.W(r.To + on * 0.5f + Vector3.Up * 1f), b.W(r.To + on * 0.5f + Vector3.Down * 2f), 1u, new Godot.Collections.Array<Rid> { P.GetRid() });
                    var hit = P.GetWorld3D().DirectSpaceState.IntersectRay(ray);
                    float gap = hit.Count == 0 ? 9f : r.To.Y - b.ToLocal(hit["position"].AsVector3()).Y;
                    if (Mathf.Abs(gap) > 0.1f) bad.Add($"{d.Id} lip {gap:0.00}");
                }
                await Gone(b);
            }
            Check(tried >= 4 && bad.Count == 0, "market ramps: every ramp ends flush with the floor above, so a player can walk down as well as up", $"tried={tried} {string.Join("; ", bad)}", "market");
        }
        // ---- whoever stands upstairs can come down to a player in the hall, and go up after one
        {
            Fresh(); var bad = new List<string>(); int tried = 0;
            foreach (var d in BreakIn.All.Where(d => d.Foes.Any(f => f.Loop[0].Y > 2f)))
            {
                var b = await Up(d.Id); var (mesh, _, _) = AiNav.BakeAround(yard, b.GlobalPosition, Constants.BreakInNavHalf); await Frames(8);
                var hall = b.W((d.Ways.FirstOrDefault(w => w.Id == "front") ?? d.Ways[0]).Walk[1].At);
                foreach (var f in d.Foes.Where(f => f.Loop[0].Y > 2f))
                {
                    tried++; var up = b.W(f.Loop[0]);
                    var down = AiNav.PathOf(P.GetWorld3D(), up, hall); var back = AiNav.PathOf(P.GetWorld3D(), hall, up);
                    if (down.Length == 0 || down[^1].DistanceTo(hall) > 1.2f) bad.Add($"{d.Id} {f.Name} down ends {(down.Length == 0 ? "nowhere" : b.ToLocal(down[^1]).Snapped(0.1f).ToString())}");
                    if (back.Length == 0 || back[^1].DistanceTo(up) > 1.2f) bad.Add($"{d.Id} {f.Name} up ends {(back.Length == 0 ? "nowhere" : b.ToLocal(back[^1]).Snapped(0.1f).ToString())}");
                }
                mesh.QueueFree(); await Gone(b);
            }
            Check(tried > 0 && bad.Count == 0, "market stairs: in every house with an upper floor, whoever stands up there can come down after the player and go back up", $"tried={tried} {string.Join("; ", bad)}", "market");
        }
        // ---- the quest: nobody is home before Joan has spoken; both kinds of player are offered a way round the squad; what is done with the book
        {
            Fresh(); var errs = new List<string>();
            var stand = new List<BreakIn>(); foreach (var id in new[] { Loft, Toll, Buyer }) stand.Add(await Up(id));
            int before = Campaign.OpenJobs.Count(b => b.D.District == Dust); StoryFlags.Set("scene.ch3_market"); int after = Campaign.OpenJobs.Count(b => b.D.District == Dust);
            foreach (var b in stand) await Gone(b);
            var rule = Dialogue.Load("ch3_market", errs).Nodes["rule"];
            Fresh(); var walked = rule.Options.Where(o => o.Need.All(Dialogue.Session.Met)).Select(o => o.Goto).ToList();
            StoryFlags.Set("veiled_flame.sworn"); var sworn = rule.Options.Where(o => o.Need.All(Dialogue.Session.Met)).Select(o => o.Goto).ToList();
            var act2 = QuestData.LoadRoute(Campaign.Act2Route, errs, null)?.Quests.ToList() ?? new List<string>();
            var next = QuestData.LoadRoute(Campaign.SliceNextRoute, errs, null)?.Quests.ToList() ?? new List<string>();
            var ring = QuestData.LoadRoute(Campaign.SliceRingRoute, errs, null)?.Quests.ToList() ?? new List<string>();
            bool order = act2.IndexOf("q_main_ch3_market") == act2.IndexOf("q_main_ch3_orders") + 1 && next.Take(ring.Count).SequenceEqual(ring) && next.IndexOf("q_main_ch3_market") == next.IndexOf("q_main_ch3_orders") + 1 && next.Contains(Campaign.SliceNextFrom);
            Check(before == 0 && after == 3 && walked.Contains("decoy") && !walked.Contains("held") && sworn.Contains("held") && !sworn.Contains("decoy") && order && errs.Count == 0,
                "market quest: the houses wake once Joan has told the rule; a sworn player can use the writ, one who walked out can have a bell rung; it follows the winter writ", $"open {before}->{after} walked={string.Join(",", walked)} sworn={string.Join(",", sworn)} order={order} errs={string.Join(";", errs.Take(3))}", "market");

            string Settle(string how) { Fresh(); WorldState.Set("squad.dust.left", 1); StoryFlags.Set("ch3.book." + how); return Campaign.MarketSettled(); }
            string p1 = Settle("pinned"); int op1 = Deeds.Opinion(Dust), m1 = Purse.Marks, l1 = BreakIn.SquadLeft(Sq); bool once = Campaign.MarketSettled() == "";
            string p2 = Settle("flame"); int op2 = Deeds.Opinion(Dust), m2 = Purse.Marks;
            string p3 = Settle("sold"); int op3 = Deeds.Opinion(Dust), m3 = Purse.Marks, l3 = BreakIn.SquadLeft(Sq);
            Check(op1 >= Constants.DeedWarm && m1 == 0 && l1 == 1 && once && op2 == 0 && m2 == Constants.BookFlamePay && op3 < 0 && m3 == Constants.BookSoldPay && l3 == 4 && new[] { p1, p2, p3 }.All(x => x.Length > 0) && new[] { p1, p2, p3 }.Distinct().Count() == 3,
                "market book: read aloud it wins Dustveil over, with the Flame it pays a little, sold back it pays most and costs the street's trust and the squad's losses", $"opinion {op1}/{op2}/{op3} marks {m1}/{m2}/{m3} squad {l1}/{l3} once={once}", "market");
        }
        yard.QueueFree();
        StoryFlags.Load(kept); P.Health.Heal(999f); ReleaseAll();
        await Frames(2);
    }
}
