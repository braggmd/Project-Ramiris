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

/// <summary>12/31, tag "lanereturn": as a district is rebuilt its empty lane houses are moved into, its prices ease and its lane neighbours
/// have new jobs (Levels/SideStreetsReturn.cs, SideStreetsJobs.cs).</summary>
public partial class CoreLoopTest
{
    async Task LaneReturnTests()
    {
        const string T = "lanereturn", War = "warrenrow", Dust = "dustveil";
        StoryFlags.Clear(); Campaign.OpenedThisRun.Clear(); CityWorks.Reset(); CityClock.SkipTo(12f); WorldState.Set("act", 1); bool imm = LivingBodies.Immediate; LivingBodies.Immediate = true; var forced = Weather.Forced; Weather.Forced = WeatherKind.Clear; SideStreets.DayHeld = true;
        var errs = SideStreets.LoadReturn(true); SideStreets.LoadHomes(true); foreach (var j in SideStreets.Jobs) WorldState.Set(j.Key, 0); var districts = SideStreets.Houses.Select(h => h.District).Distinct().ToList();
        int Empties(string d) => Enumerable.Range(0, SideStreets.Houses.Count).Count(i => SideStreets.Houses[i].District == d && SideStreets.Empty(i));
        var none = districts.Where(d => Enumerable.Range(1, 3).Sum(n => SideStreets.Families(d, n)) != Empties(d) || Empties(d) == 0).ToList();
        Check(errs.Count == 0 && none.Count == 0, "lanereturn every district has empty lane houses, and its three stages fill all of them", $"{string.Join("; ", errs)} {string.Join(" ", none)} empties {string.Join(" ", districts.Select(d => $"{d} {Empties(d)}={string.Join("+", Enumerable.Range(1, 3).Select(n => SideStreets.Families(d, n)))}"))}", T);

        var at = new Vector3(-3000f, 300f, -3000f); var plaza = TestPlaza(at); await Frames(2); P.TeleportTo(at + Vector3.Up * 0.3f, 0f); WorldHome.Quiet = false; WorldHome.Build(plaza, P); await Frames(3);
        var k = WorldHome.Kit; var ss = k.Lanes; k.SetPhysicsProcess(false); k.FreezeFoes = true; ss.MomentsManual = true;
        Vector3 At(int no, float x, float out_) { var h = SideStreets.Houses[no]; return ss.ToGlobal(new Vector3(h.X, 0.3f, h.Z) + new Basis(Vector3.Up, Mathf.DegToRad(h.Yaw)) * new Vector3(x, 0f, h.D * 0.5f + out_)); }
        void Run(float s, System.Func<bool> until = null) { for (float t = 0f; t < s && until?.Invoke() != true; t += 0.1f) ss.LifeTick(0.1f, P.GlobalPosition); }

        // 1. an empty house is nailed up and nobody answers; the price is what it always was
        int house = Enumerable.Range(0, SideStreets.Houses.Count).First(i => SideStreets.Houses[i].District == War && SideStreets.Families(War, 1) > 0 && SideStreets.Empty(i) && ComesAt(i) == 1);
        int ComesAt(int i) { for (int n = 1; n <= 3; n++) { StoryFlags.Set($"works.district.{SideStreets.Houses[i].District}.{n}"); if (SideStreets.CameBack(i) == n) { for (int q = 1; q <= n; q++) StoryFlags.Clear($"works.district.{SideStreets.Houses[i].District}.{q}"); return n; } } for (int q = 1; q <= 3; q++) StoryFlags.Clear($"works.district.{SideStreets.Houses[i].District}.{q}"); return 0; }
        CityClock.SkipTo(20.5f); P.TeleportTo(At(house, 0f, 1f), 0f); Run(1f); int nailed0 = ss.NailedUp; bool tryIt = ss.LifePrompt.Contains("Try the door"); P.Post(" "); ss.Use(P.GlobalPosition); Run(2f); string shut = P.LastMessage; bool silent = !shut.StartsWith("Behind the door") && shut.Length > 10;
        string item = Merchants.StockNow(War, 1).OrderByDescending(i => Merchants.PriceOf(War, i)).First(); int p0 = Merchants.PriceOf(War, item), d0 = Merchants.PriceOf(Dust, item == "" ? "" : Merchants.StockNow(Dust, 1)[0]); bool quiet = SideStreets.StreetPriceNote(War) == "";
        // 2. two homes on its blocks: families come that day, with their things, and say so
        string told = ""; var b = CityWorks.BlockOf("tallow_lane"); RegionKit.Demo(b, 2); int day = WorldState.GetInt($"works.district.{War}.day1", -9); bool counted = SideStreets.ReturnLine(War, 1).StartsWith(SideStreets.Families(War, 1).ToString());
        WorldState.Set($"works.district.{War}.day1", CityClock.Day + 1); CityClock.SkipTo(10f); WorldState.Set($"works.district.{War}.day1", CityClock.Day); P.TeleportTo(At(house, 0.4f, 3.2f), 0f); Run(6f, () => ss.People.Count(w => w.House == house) == 2); Run(1f);
        var family = ss.People.Where(w => w.House == house).ToList(); bool things = ss.FindChild("Belongings_" + house, true, false) != null; int nailed1 = ss.NailedUp;
        if (family.Count > 0) { P.TeleportTo(ss.ToGlobal(family[0].Pos + Vector3.Up * 0.2f + (family[0].Face * 1.1f)), 0f); Run(0.3f); ss.Use(P.GlobalPosition); told = P.LastMessage; }
        bool speaks = SideStreets.MovingLines.Any(told.Contains), stuck = family.Any(w => w.Stands.Any(v => Campaign.StreetBlocked(ss.ToGlobal(v + Vector3.Up * 0.1f), 0.25f)));
        Check(nailed0 > nailed1 && nailed1 > 0 && tryIt && silent && day >= 0 && counted && family.Count == 2 && things && speaks && !stuck, "lanereturn an empty house is nailed up until people come back; then a family stands at its door with what it carried", $"nailed {nailed0}->{nailed1} try={tryIt} \"{shut}\" day={day} counted={counted} family={family.Count} things={things} \"{told}\" stuck={stuck}", T);
        // 3. a week later the things are in, and the door answers
        CityClock.Advance(1440 * 7); CityClock.SkipTo(12f); Run(3f); bool away = ss.FindChild("Belongings_" + house, true, false) is not { } old || old.IsQueuedForDeletion(); bool one = ss.People.Count(w => w.House == house && w.State == "work") <= 1;
        P.TeleportTo(At(house, 0f, 1f), 0f); Run(1f); foreach (var w in ss.People.Where(w => w.House == house).ToList()) Run(4f); P.Post(" "); bool heard = false; for (int i = 0; i < 3 && !heard; i++) { ss.Use(P.GlobalPosition); Run(2.2f); heard = P.LastMessage.StartsWith("Behind the door") || SideStreets.StepLines.Any(P.LastMessage.Contains); }
        // 4. prices ease a step a stage, and the counter says why
        int p1 = Merchants.PriceOf(War, item); float m1 = SideStreets.StreetPrice(War); foreach (var x in CityWorks.Blocks.Where(x => x.District == War)) RegionKit.Demo(x, x.Plots.Count); float m3 = SideStreets.StreetPrice(War); int p3 = Merchants.PriceOf(War, item); bool says = SideStreets.StreetPriceNote(War).Length > 0; Run(1f); int left = Empties(War);
        Check(away && one && heard && quiet && says && m1 < 1f && m3 < m1 && p3 < p0 && SideStreets.StreetPrice(Dust) == 1f && left == 0, "lanereturn a week on their things are indoors, and a fuller district sells for less and says so", $"away={away} one={one} heard={heard} \"{P.LastMessage}\" {item} {p0}/{p1}/{p3} x{m1:0.00}/{m3:0.00} quiet={quiet} says={says} still empty {left}", T);

        // 4b. every family has a name of its own and one of each of two stages has a room; an empty house shows no light
        var back = Enumerable.Range(0, SideStreets.Houses.Count).Where(i => SideStreets.FamilyName(i).Length > 0).ToList(); int names = back.Select(SideStreets.FamilyName).Distinct().Count(); 
        CityWorks.Reset(); StoryFlags.Clear(); Run(1f); int dark = ss.LitHouses; var homes = ss.Kin.ToList(); var hopeless = new List<string>();
        foreach (var r in homes)
        {   // before: nailed, dark, no way in. The day they come: one at the door. Later: the door opens, both are in, the table is laid, and it all fits
            string d = r.House.District; Vector3 In(float x, float z) => ss.ToGlobal(r.Frame * new Vector3(x, 0.4f, z)); string bad = ""; int st = r.Fam.Stage; CityWorks.Reset(); StoryFlags.Clear(); CityClock.SkipTo(12f);
            P.TeleportTo(In(0f, 5.3f), 0f); Run(1f); if (r.Home.Swing > 0f || r.Body != null || !ss.LifePrompt.Contains("Try the door")) bad += " open while empty"; int lit0 = ss.LitHouses;
            for (int n = 1; n <= st; n++) { StoryFlags.Set($"works.district.{d}.{n}"); WorldState.Set($"works.district.{d}.day{n}", CityClock.Day); }
            P.TeleportTo(In(2.4f, 7f), 0f); Run(8f, () => r.Body != null && ss.People.Any(w => w.House == r.Def.House)); Run(0.6f); if (r.Body is not { Visible: true } || r.At != "door" || !ss.People.Any(w => w.House == r.Def.House && w.Who.StartsWith(r.Fam.With.First))) bad += $" not at the door on the day ({r.At}, {ss.People.Count(w => w.House == r.Def.House)})"; if (ss.LitHouses <= lit0) bad += " still dark";
            P.TeleportTo(ss.ToGlobal(r.Pos + Vector3.Up * 0.2f + r.Frame.Basis * new Vector3(0.3f, 0f, 1f)), 0f); Run(0.3f); r.Said = 0; ss.Use(P.GlobalPosition); if (!P.LastMessage.Contains(r.Fam.Moving)) bad += $" said \"{P.LastMessage}\"";
            P.TeleportTo(In(0f, 30f), 0f); Run(2f); CityClock.Advance(1440 * 5); CityClock.SkipTo(20f); WorldState.Set("lanes.table." + r.Def.Id, 0); P.TeleportTo(In(0f, 6f), 0f); Run(40f, () => r.At == "table" && r.Way.Count == 0 && ss.People.All(w => w.House != r.Def.House)); P.TeleportTo(In(0f, 1.5f), 0f); await Frames(2); Run(1.5f); if (!r.Home.Open || !r.Settled || r.Other is not { Visible: true } || r.Body is not { Visible: true }) bad += $" not both in ({r.Home.Open} {r.Settled} {r.Other?.Visible} {r.Body?.Visible} {r.At})";
            P.Health.Damage(5f, null, default); P.TeleportTo(In(-0.7f, 0.6f), 0f); Run(0.3f); float hp = P.Health.Current; bool eats = ss.LifePrompt.Contains("Eat with " + r.First); ss.Use(P.GlobalPosition); if (!eats || P.Health.Current <= hp) bad += $" no table \"{ss.LifePrompt}\"";
            if (r.Other != null) { P.TeleportTo(ss.ToGlobal(r.OtherAt + Vector3.Up * 0.2f + r.Frame.Basis * new Vector3(0.9f, 0f, 0.4f)), 0f); Run(0.3f); ss.Use(P.GlobalPosition); if (!r.Fam.With.Lines.Any(P.LastMessage.Contains)) bad += $" the other said \"{P.LastMessage}\""; }
            if (Campaign.StreetBlocked(In(0f, 6.2f), 0.3f)) bad += " something stands before the door"; if (bad.Length > 0) hopeless.Add(r.Def.Id + ":" + bad);
        }
        Check(back.Count == names && back.Count == districts.Sum(d => Enumerable.Range(1, 3).Sum(n => SideStreets.Families(d, n))) && dark == 0 && homes.Count == 18 && homes.GroupBy(r => r.House.District).All(g => g.Count() == 2) && hopeless.Count == 0, "lanereturn every family that comes back has a name, their windows light again, and eighteen of them have a room to walk into", $"{names} names for {back.Count}, lit at first {dark}, homes {homes.Count} {string.Join("; ", hopeless)}", T);
        CityWorks.Reset(); StoryFlags.Clear(); CityClock.SkipTo(12f);

        // 5. new jobs open with the district, and each can be asked for once it has come that far
        var late = SideStreets.Jobs.Where(j => j.Stage > 0).ToList(); var wrong = new List<string>();
        foreach (var j in late)
        {
            var r = ss.ResidentOf(j.Giver); string d = r.House.District; for (int n = 1; n <= 3; n++) StoryFlags.Clear($"works.district.{d}.{n}");
            for (int n = 0; n <= 3; n++) { if (n > 0) StoryFlags.Set($"works.district.{d}.{n}"); if (SideStreets.OfferOf(r)?.Id == j.Id != n >= j.Stage) wrong.Add($"{j.Id}@{n}"); }
        }
        // the round: each of Fenn's orders goes to whoever it was written for
        var sp = SideStreets.Jobs.First(j => j.Id == "spices"); WorldState.Set(sp.Key, SideStreets.Asked); Run(0.3f); int stops = 0, spots = 0;
        foreach (var pl in sp.Places) if (!Campaign.StreetBlocked(ss.ToGlobal(SideStreets.PlaceAt(pl) + Vector3.Up * 0.1f), 0.28f) || pl.Square.Length > 0) spots++;
        P.TeleportTo(ss.ToGlobal(SideStreets.PlaceAt(sp.Places[3]) + Vector3.Up * 0.2f), 0f); Run(0.3f); ss.Use(P.GlobalPosition); bool no = P.LastMessage.StartsWith(sp.Places[3].No);
        while (SideStreets.ThingNow is { } s && stops < 5) { P.TeleportTo(ss.ToGlobal(SideStreets.PlaceAt(sp.Places[s.At]) + Vector3.Up * 0.2f), 0f); Run(0.3f); ss.Use(P.GlobalPosition); stops++; }
        Check(late.Count == 5 && wrong.Count == 0 && spots == sp.Places.Length && no && stops == 3 && SideStreets.StateOf(sp) == SideStreets.Got, "lanereturn five more jobs open as their districts fill, and Fenn's orders can be worked out", $"late={late.Count} wrong={string.Join(" ", wrong)} spots={spots} no={no} stops={stops} state={SideStreets.StateOf(sp)}", T);
        foreach (var j in SideStreets.Jobs) WorldState.Set(j.Key, 0); SideStreets.DayHeld = false; LivingBodies.Immediate = imm; Weather.Forced = forced; CityWorks.Reset(); StoryFlags.Clear(); P.Health.Heal(9999f); P.TeleportTo(at + Vector3.Up * 0.3f, 0f); WorldHome.Close(plaza); plaza.QueueFree(); WorldHome.Quiet = true; await Frames(3);
    }
}
