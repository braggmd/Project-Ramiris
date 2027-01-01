using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Art;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Shared;
using Remiris.Story;
using Remiris.Systems;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>12/31, tag "lanetales": the families that came back walk to their square, everybody named has an opinion that follows what happened to
/// the district, and nine small stories are overheard at the food carts (Levels/SideStreetsTales.cs).</summary>
public partial class CoreLoopTest
{
    async Task LaneTalesTests()
    {
        const string T = "lanetales";
        StoryFlags.Clear(); Campaign.OpenedThisRun.Clear(); CityWorks.Reset(); CityClock.SkipTo(12f); WorldState.Set("act", 1); bool imm = LivingBodies.Immediate; LivingBodies.Immediate = true; var forced = Weather.Forced; Weather.Forced = WeatherKind.Clear; SideStreets.DayHeld = false;
        SideStreets.LoadHomes(true); var errs = SideStreets.LoadReturn(true); var bad = new List<string>(); var fams = SideStreets.FamilyHomes; var named = SideStreets.HomeDefs.Concat(fams.Select(f => f.Def)).ToList();
        void Stage(string d, int stage, int ago = 9) { for (int n = 1; n <= 3; n++) { if (n <= stage) { StoryFlags.Set($"works.district.{d}.{n}"); WorldState.Set($"works.district.{d}.day{n}", CityClock.Day - ago); } else StoryFlags.Clear($"works.district.{d}.{n}"); } }
        string Home(string id) => SideStreets.Houses[named.First(n => n.Id == id).House].District;
        Check(errs.Count == 0 && SideStreets.Tales.Count == 9 && SideStreets.Tales.All(t => t.Parts.Length == 4 && t.Parts.All(p => p.Any(l => l.Fam) && p.Any(l => !l.Fam))) && SideStreets.Views.Count == named.Count,
            "lanetales nine stories of four parts, each told by two people, and an opinion for everybody with a name", $"{string.Join("; ", errs)} tales={SideStreets.Tales.Count} views={SideStreets.Views.Count}/{named.Count}", T);

        var at = new Vector3(-3000f, 300f, -3000f); var plaza = TestPlaza(at); await Frames(2); P.TeleportTo(at + Vector3.Up * 0.3f, 0f); WorldHome.Quiet = false; WorldHome.Build(plaza, P); await Frames(3);
        var k = WorldHome.Kit; var ss = k.Lanes; k.SetPhysicsProcess(false); k.FreezeFoes = true; ss.MomentsManual = true;
        void Go(Vector3 l) => P.TeleportTo(ss.ToGlobal(l + Vector3.Up * 0.3f), 0f);
        void Run(float s, System.Func<bool> until = null) { for (float t = 0f; t < s && until?.Invoke() != true; t += 0.1f) ss.LifeTick(0.1f, P.GlobalPosition); }
        void Afresh() { Go(new Vector3(-900f, 0f, -900f)); Run(1f); }

        // 1. opinions: wary while nobody is back, and everybody can be won over by what the player does for the district
        foreach (var n in named) if (SideStreets.ViewOf(n.Id) != 0 && SideStreets.Views[n.Id].Lean < 1) bad.Add(n.Id + " glad of nothing");
        foreach (var b in CityWorks.Blocks) RegionKit.Demo(b, b.Plots.Count); for (int i = 0; i < 40; i++) ss._Process(1.1); await Frames(3);
        var full = named.ToDictionary(n => n.Id, n => SideStreets.ViewOf(n.Id));
        foreach (var p in CityWorks.Blocks.SelectMany(b => b.People)) if (DistrictPosts.Of(p.Id)?.Kind == "beat") StoryFlags.Set("works.post." + p.Id + ".open");
        var beats = CityWorks.Blocks.SelectMany(b => b.People).Where(p => DistrictPosts.Of(p.Id)?.Kind == "beat").Select(p => p.Id).ToList(); bool opened = beats.All(DistrictPosts.Opened);
        foreach (var d in named.Select(n => Home(n.Id)).Distinct()) { WorldState.Set("lanes.table." + named.First(n => Home(n.Id) == d).Id, CityClock.Day); }
        foreach (var n in named) { WorldState.Set("lanes.table." + n.Id, CityClock.Day); if (SideStreets.ViewOf(n.Id) != 2) bad.Add($"{n.Id} never glad (looks at {SideStreets.Views[n.Id].Looks}, {Deeds.Opinion(Home(n.Id))})"); if (SideStreets.ViewOf(n.Id) < full[n.Id]) bad.Add(n.Id + " went back"); }
        Check(bad.Count == 0 && opened && full.Values.Count(v => v >= 1) >= 30, "lanetales opinions start wary, rise with the district, and nobody is beyond winning over", $"full district: {full.Values.Count(v => v == 0)}/{full.Values.Count(v => v == 1)}/{full.Values.Count(v => v == 2)} beats={beats.Count} opened={opened} {string.Join("; ", bad.Take(8))}", T);

        // 2. the families' ways are clear, and none of them stands in a neighbour
        var stuck = new List<string>();
        foreach (var f in fams)
        {
            if (SideStreets.DayOf(f.Def.Id, 3).Count == 0) stuck.Add(f.Id + " never goes out, " + string.Join("/", new[] { -1, 0 }.Select(c => { var w = SideStreets.WayToSquare(f.Def.Id, c); return $"{Enumerable.Range(0, w.Count - 1).Sum(i => w[i].DistanceTo(w[i + 1])):0} m"; })));
            for (int cart = -1; cart < 2; cart++)
            {
                var way = SideStreets.WayToSquare(f.Def.Id, cart); if (way.Count < 4) stuck.Add($"{f.Id}.{cart} short"); if (SideStreets.DayOf(f.Def.Id, 3).All(t => t.Way != null && t.Kind != (cart < 0 ? "morning" : cart == 0 ? "noon" : "trade"))) continue;
                for (int i = 0; i + 1 < way.Count; i++) { int n = Mathf.Max(1, Mathf.CeilToInt(way[i].DistanceTo(way[i + 1]) / 0.5f)); for (int j = 0; j <= n; j++) { var q = way[i].Lerp(way[i + 1], j / (float)n); if (Campaign.StreetBlocked(ss.ToGlobal(q + Vector3.Up * 0.1f), 0.28f)) { stuck.Add($"{f.Id}.{cart} at {q:0.0} leg {i}/{way.Count}"); i = 999; break; } } }
                foreach (var o in named.Where(o => o.Id != f.Def.Id && SideStreets.SquareOf(o.Id) == SideStreets.SquareOf(f.Def.Id) && SideStreets.DayOf(o.Id, 3).Any(t => t.Kind == (cart < 0 ? "morning" : cart == 0 ? "noon" : "trade")))) if (SideStreets.WayToSquare(o.Id, cart)[^1].DistanceTo(way[^1]) is < 0.6f and var near) stuck.Add($"{f.Id}.{cart} {near:0.0} from {o.Id}");
            }
        }
        Check(stuck.Count == 0, "lanetales a returned family's way to its square is clear and ends beside the neighbours", $"{stuck.Count}: {string.Join("; ", stuck.Take(8))}", T);

        // 3. each story: four noons, a part each, never two in a day; then something stands on the square and both speak of it
        var wrong = new List<string>(); CityClock.Advance(1440 * 3); foreach (var j in SideStreets.Jobs) WorldState.Set(j.Key, SideStreets.Done);
        foreach (var t in SideStreets.Tales)
        {
            string say = ""; var q = SideStreets.SquareOf(t.Fam); var fam = ss.Kin.First(r => r.Def.Id == t.Fam); var lane = ss.ResidentOf(t.Lane); var spot = SideStreets.WayToSquare(t.Fam, 0)[^1].Lerp(SideStreets.WayToSquare(t.Lane, 0)[^1], 0.5f); var mid = new Vector3(q.X, spot.Y, q.Z);
            if (SideStreets.SquareOf(t.Lane) != q) { wrong.Add(t.District + ": two squares"); continue; }
            for (int part = 0; part < 4; part++)
            {
                CityClock.Advance(1440); CityClock.SkipTo(12.3f); Afresh(); Go(spot + (mid - spot).Normalized() * 2.6f); var heard = new List<string>(); P.Post(" ");
                bool faced = false; for (float s = 0f; s < 50f && t.Heard == part; s += 0.1f) { ss.LifeTick(0.1f, P.GlobalPosition); if (ss.TaleNow == t && s > 4f && fam.Body != null) faced |= fam.Body.Basis.Z.Dot((lane.Pos - fam.Pos).Normalized()) > 0.9f; if (P.LastMessage.Length > 2 && (heard.Count == 0 || heard[^1] != P.LastMessage)) heard.Add(P.LastMessage); }
                if (t.Heard != part + 1 || heard.Count(h => t.Parts[part].Any(l => h.EndsWith(l.Line))) != t.Parts[part].Length || !faced) say += $" part {part + 1}: heard={t.Heard} {heard.Count}/{t.Parts[part].Length} faced={faced} [{string.Join(" / ", heard.TakeLast(3))}] fam={fam.Out?.Kind} {fam.Along:0.0}/{fam.Out?.Length:0.0} {fam.Body != null} {fam.Walking} {fam.Hold:0.0} lane={lane.Out?.Kind} {lane.Along:0.0}/{lane.Out?.Length:0.0} {lane.Body != null} {lane.Walking} me {ss.ToLocal(P.GlobalPosition)} {fam.Pos} fight={P.InCombat}";
                P.Post(" "); Run(3f); if (ss.TaleNow != null) say += " again the same day";
                if (say.Length > 0) break;
            }
            for (int i = 0; i < 40; i++) ss._Process(1.1);
            if (t.Thing == "doors") { Run(1f); if (ss.YellowDoors < 6) say += $" {ss.YellowDoors} yellow doors"; }
            else if (t.Thing != "bunting") { Afresh(); CityClock.SkipTo(6.2f); bool seen = false; for (int i = 0; i < 12 && !seen; i++) { float a = i * Mathf.Tau / 12f; foreach (var look in ss.FindChildren("Kept", "StaticBody3D", true, false).Cast<Node3D>()) { var c = ss.ToLocal(look.GlobalPosition); if (new Vector2(c.X - q.X, c.Z - q.Z).Length() > 9f) continue; Go(c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 1.2f + Vector3.Up * 0.2f); Run(0.2f); if (ss.LifePrompt.Contains("Look at it")) { P.Post(" "); ss.Use(P.GlobalPosition); seen = P.LastMessage.Length > 5; } } } if (!seen) say += " nothing left to look at"; }
            CityClock.Advance(1440); CityClock.SkipTo(12.3f); Afresh(); Go(spot + (mid - spot).Normalized() * 1.2f); Run(6f); foreach (var (r, line) in new[] { (fam, t.AfterFam), (lane, t.AfterLane) }) { Go(r.Pos + (mid - r.Pos).Normalized() * 0.45f); bool told = false; for (int i = 0; i < 8 && !told; i++) { r.Said = i; Run(0.2f); ss.Use(P.GlobalPosition); told = P.LastMessage.Contains(line); } if (!told) say += $" {r.First} forgot (\"{P.LastMessage}\")"; }
            if (say.Length > 0) wrong.Add(t.District + ":" + say);
        }
        Check(wrong.Count == 0, "lanetales each story is heard in four parts on four noons, the two face each other, and it leaves something on the square that they speak of", $"{wrong.Count}: {string.Join("; ", wrong.Take(5))}", T);

        // 4. walking off: the part is told again, and nothing is lost
        var t0 = SideStreets.Tales[0]; WorldState.Set(t0.Key, 1); WorldState.Set(t0.Key + ".day", CityClock.Day); CityClock.Advance(1440); CityClock.SkipTo(12.25f); var at0 = SideStreets.WayToSquare(t0.Fam, 0)[^1]; var q0 = SideStreets.SquareOf(t0.Fam); var in0 = (new Vector3(q0.X, at0.Y, q0.Z) - at0).Normalized();
        Afresh(); Go(at0 + in0 * 2.6f); Run(20f, () => ss.TaleNow != null); Run(3f); bool began = ss.TaleNow == t0; Go(at0 + in0 * 20f); Run(1f); bool stopped = ss.TaleNow == null && t0.Heard == 1; Go(at0 + in0 * 2.6f); P.Post(" "); Run(12f, () => P.LastMessage.Contains(t0.Parts[1][0].Line)); bool anew = P.LastMessage.Contains(t0.Parts[1][0].Line);
        // the hint at home, a greeting in the street, a dinner somebody paid for
        Run(60f, () => t0.Heard == 2); Afresh(); var kin = ss.Kin.First(r => r.Def.Id == t0.Fam); CityClock.SkipTo(20f); Vector3 In(float x, float z) => kin.Frame * new Vector3(x, 0.2f, z); Go(In(0f, 6f)); Run(20f, () => kin.At == "table" && kin.Way.Count == 0 && kin.Body != null); Go(In(0f, 1.5f)); await Frames(2); Run(2f); bool hint = false; if (kin.Other != null) { Go(kin.OtherAt + kin.Frame.Basis * new Vector3(0.9f, 0f, 0.4f)); for (int i = 0; i < 3 && !hint; i++) { Run(0.3f); ss.Use(P.GlobalPosition); hint = P.LastMessage.Contains(t0.Hint); } }
        CityClock.Advance(1440); CityClock.SkipTo(12.3f); WorldState.Set(t0.Key + ".day", CityClock.Day); Afresh(); P.Post(" "); P.DismissPost(); Go(at0 + in0 * 4f); string call = ""; for (int i = 0; i < 80 && call == ""; i++) { ss.LifeTick(0.1f, P.GlobalPosition); P.DismissPost(); if (P.LastMessage.Contains("There you are") || P.LastMessage.Contains("how you go") || P.LastMessage.Contains("sit with us") || P.LastMessage.Contains("talking about you")) call = P.LastMessage; }
        var stall = SideStreets.CartAt(q0, 0); Go(stall + (new Vector3(q0.X, 0f, q0.Z) - stall with { Y = 0f }).Normalized() * -3.2f); Run(6f, () => ss.People.Any(w => w.Seller)); Purse.Earn(50); int before = Purse.Marks; string paid = ""; for (int i = 0; i < 3 && paid == ""; i++) { Run(0.3f); ss.Use(P.GlobalPosition); if (P.LastMessage.Contains("paid for yours")) paid = P.LastMessage; }
        Check(began && stopped && anew && hint && call != "" && paid != "" && Purse.Marks == before, "lanetales a part left half way is told again; at home somebody says where to listen; the glad call out and now and then pay for a dinner", $"began={began} stopped={stopped} anew={anew} hint={hint} call=\"{call}\" paid=\"{paid}\" \"{P.LastMessage}\" marks {before}->{Purse.Marks}", T);
        // 1/1: a trade spreads along its street in pairs (whole trades stood on one spot), and a street moment can start with anybody in the crowd
        CityClock.SkipTo(11f); for (int i = 0; i < 4; i++) { k.Step(0.6f); await Frame(); }
        var heap = k.Npcs.Where(n => n.Keeps == null && n.Errand == null && n.Word == "street").GroupBy(n => (n.District, n.Job)).Select(g => (g.Key, most: g.Max(a => g.Count(b => (RegionKit.Goal(k, a) - RegionKit.Goal(k, b)).Length() < 0.3f)))).Where(x => x.most > 3).ToList();
        Check(heap.Count == 0, "lanetales the crowd: a trade spreads along its street", string.Join("; ", heap.Take(6)), T);
        var dir = StreetDirector.Instance ?? StreetDirector.Attach(plaza, P); bool sw0 = StreetDirector.Enabled; StreetDirector.Enabled = true; string moment = ""; bool let = false; RegionKit.Npc hand = null; bool man0 = dir?.Manual ?? false;
        if (dir != null)
        {
            dir.Manual = true; var street = k.WatchPath("warrenrow"); int offered = dir.Offered;
            for (int i = 0; i < 60 && dir.Offered == offered; i++) { P.TeleportTo(street[0].Lerp(street[1], (i % 12) / 12f) + Vector3.Up * 0.2f, 0f); k.Step(0.5f); await Frames(2); for (int j = 0; j < 6; j++) dir.Step(1f, P.GlobalPosition + new Vector3(j, 0f, 0f)); }
            hand = k.Npcs.FirstOrDefault(n => n.Directed); moment = $"{dir.Active} {dir.ActiveName} ({dir.Why})"; var from = hand?.Pos ?? Vector3.Zero;
            for (int i = 0; i < 30 && dir.Active != null; i++) { dir.Step(1f, P.GlobalPosition + new Vector3(60f, 0f, 0f)); k.Step(0.1f); }
            k.Step(0.1f); let = hand is { Directed: false } && dir.Active == null && Mathf.Abs(hand.Pos.Y - from.Y) < 0.4f; dir.Manual = man0; StreetDirector.Enabled = sw0;
        }
        Check(hand != null && let, "lanetales the crowd: away from the Ring a street moment starts with one of the crowd, who goes back to their day after it", $"{moment} let={let}", T);
        // 1/1: two with a story sit over their dinner till well past two, and whoever goes by the square is told once; with nothing to tell dinner is half an hour
        CityClock.Advance(1440); WorldState.Set(t0.Key, 2); WorldState.Set(t0.Key + ".day", CityClock.Day - 1); CityClock.SkipTo(14.1f); Afresh(); P.Post(" "); P.DismissPost(); Go(at0 + in0 * 18f); string carry = ""; int carried = 0;
        for (int i = 0; i < 300; i++) { ss.LifeTick(0.1f, P.GlobalPosition); if (P.LastMessage != carry && P.LastMessage.Contains("heads together")) { carry = P.LastMessage; carried++; } if (i == 200) { P.Post(" "); carry = ""; } }
        bool late = SideStreets.TripOf(t0.Fam)?.Kind == "noon" && SideStreets.TripOf(t0.Lane)?.Kind == "noon"; WorldState.Set(t0.Key, 4); bool shortDay = SideStreets.TripOf(t0.Fam)?.Kind != "noon";
        Check(carried == 1 && late && shortDay, "lanetales a story lasts past two in the afternoon and is heard of across the square, once a day", $"carried={carried} late={late} short={shortDay} last=\"{P.LastMessage}\"", T);
        LivingBodies.Immediate = imm; Weather.Forced = forced; CityWorks.Reset(); StoryFlags.Clear(); P.Health.Heal(9999f); P.TeleportTo(at + Vector3.Up * 0.3f, 0f); WorldHome.Close(plaza); plaza.QueueFree(); WorldHome.Quiet = true; await Frames(3);
    }
}
