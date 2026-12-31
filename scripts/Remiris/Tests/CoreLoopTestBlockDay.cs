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

/// <summary>12/31, tag "blockday": the people of the rebuilt blocks take a walk of their own to their district's square
/// (Levels/SideStreetsBlockDay.cs), leave by the end of their street and come home by it.</summary>
public partial class CoreLoopTest
{
    async Task BlockDayTests()
    {
        const string T = "blockday";
        StoryFlags.Clear(); Campaign.OpenedThisRun.Clear(); CityWorks.Reset(); CityClock.SkipTo(12f); WorldState.Set("act", 1); bool imm = LivingBodies.Immediate; LivingBodies.Immediate = true; var forced = Weather.Forced; Weather.Forced = WeatherKind.Clear;
        var errs = SideStreets.LoadBlockDay(true); var all = CityWorks.Blocks.SelectMany(b => b.People.Select(p => (b, p))).ToList(); var bad = new List<string>();
        foreach (var (b, p) in all) for (int kind = 0; kind < 3; kind++) if (SideStreets.BlockTrip(p.Id, kind) is not { } t) bad.Add(p.Id + " no way"); else if (t.From < Constants.BlockUpHour || t.To > Constants.SitFrom) bad.Add($"{p.Id} {t.Kind} {t.From:0.0}-{t.To:0.0}");
        int Out(int stage) => Enumerable.Range(3, 3).Sum(d => all.Count(x => SideStreets.TurnOf(x.p.Id, d, stage) >= 0)); int o0 = Out(0), o1 = Out(1), o3 = Out(3);
        int most = Enumerable.Range(3, 3).Max(d => CityWorks.Blocks.Max(b => Enumerable.Range(0, 3).Max(k => b.People.Count(p => SideStreets.TurnOf(p.Id, d, 3) == k))));
        Check(errs.Count == 0 && bad.Count == 0 && o0 < o1 && o1 < o3 && most <= 2, "blockday everybody from a rebuilt block has a walk of their own, more of them as the district fills, and never more than two of a street at once", $"walks={o0}/{o1}/{o3} most={most} {string.Join("; ", errs.Concat(bad).Take(6))}", T);

        var at = new Vector3(-3000f, 300f, -3000f); var plaza = TestPlaza(at); await Frames(2); P.TeleportTo(at + Vector3.Up * 0.3f, 0f); WorldHome.Quiet = false; WorldHome.Build(plaza, P); Campaign.RaiseBreakIns(); await Frames(3);
        var k = WorldHome.Kit; var ss = k.Lanes; k.SetPhysicsProcess(false); k.FreezeFoes = true; ss.MomentsManual = true;
        void Go(Vector3 l) => P.TeleportTo(ss.ToGlobal(l + Vector3.Up * 0.3f), 0f);
        void Step(float d) { foreach (var b in k.CityBlocks) if (b.GlobalPosition.DistanceTo(P.GlobalPosition) < 260f) b.Tick(d, P.GlobalPosition); ss.LifeTick(d, P.GlobalPosition); }
        void Run(float s, System.Func<bool> until = null) { for (float t = 0f; t < s && until?.Invoke() != true; t += 0.1f) Step(0.1f); }
        foreach (var b in CityWorks.Blocks) RegionKit.Demo(b, b.Plots.Count); for (int i = 0; i < 20; i++) ss._Process(1.1);
        while (CityClock.Day % 3 != 0) CityClock.Advance(1440); CityClock.SkipTo(5f); await Frames(3);

        // 1. a body fits every way, and nobody stands in anybody
        string What(Vector3 l) { using var qs = new PhysicsShapeQueryParameters3D { Shape = new BoxShape3D { Size = new(0.8f, 1.9f, 0.8f) }, Transform = new(Basis.Identity, ss.ToGlobal(l + Vector3.Up * 1.1f)), Exclude = new Godot.Collections.Array<Rid> { P.GetRid() } }; return string.Join(",", P.GetWorld3D().DirectSpaceState.IntersectShape(qs, 3).Select(h => (h["collider"].AsGodotObject() as Node)is Node n0 ? n0.GetParent().GetParent()?.Name + "/" + n0.GetParent().Name + "/" + n0.Name : "")); }
        string Over(Vector3 l) { var h = P.GetWorld3D().DirectSpaceState.IntersectRay(PhysicsRayQueryParameters3D.Create(ss.ToGlobal(l + Vector3.Up * Constants.WorldRoofProbe), ss.ToGlobal(l + Vector3.Up * 0.6f))); return h.Count == 0 ? "" : $"over: {(h["collider"].AsGodotObject() as Node)?.GetPath()} {ss.ToLocal(h["position"].AsVector3()).Y:0.0}"; }
        var stuck = new List<string>(); var ends = new List<(string who, string square, int kind, Vector3 at)>();
        foreach (var (b, p) in all) for (int kind = 0; kind < 3; kind++)
            {
                var way = SideStreets.BlockTrip(p.Id, kind).Way; ends.Add((p.Id, SideStreets.BlockSquare(b.Id).Id, kind, way[^1]));
                for (int i = 0; i + 1 < way.Count; i++) { int n = Mathf.Max(1, Mathf.CeilToInt(way[i].DistanceTo(way[i + 1]) / 0.5f)); for (int j = 0; j <= n; j++) { var q = way[i].Lerp(way[i + 1], j / (float)n); if (Campaign.StreetBlocked(ss.ToGlobal(q + Vector3.Up * 0.1f), 0.28f)) { stuck.Add($"{p.Id}.{kind} at {q:0.0} leg {i}/{way.Count} {What(q)} {Over(q)}"); i = 999; break; } } }
            }
        foreach (var h in SideStreets.HomeDefs) for (int c = 0; c < 3; c++) if (SideStreets.WayToSquare(h.Id, c - 1) is { Count: > 0 } w) ends.Add((h.Id, SideStreets.SquareOf(h.Id).Id, c, w[^1]));
        var close = (from a in ends from b in ends where string.CompareOrdinal(a.who, b.who) < 0 && a.square == b.square && a.kind == b.kind && all.Any(x => x.p.Id == a.who || x.p.Id == b.who) && a.at.DistanceTo(b.at) < 0.8f && (SideStreets.TurnOf(a.who, 3, 3) is var ta && SideStreets.TurnOf(b.who, 3, 3) is var tb && (ta == tb || ta < 0 || tb < 0)) select $"{a.who}+{b.who}.{a.kind} {a.at.DistanceTo(b.at):0.0}").ToList();
        Check(stuck.Count == 0 && close.Count == 0, "blockday a body fits every way from a street's end to the square, and everybody has a spot of their own there", $"stuck {stuck.Count}: {string.Join("; ", stuck.Where(x => x.Contains(".0 at")).Select(x => x.Replace("/root/CoreLoopTest/Main/TestPlaza/Blockout_world/", "")))} close {close.Count}: {string.Join("; ", close.Take(6))}", T);

        // 2. seen from the street: somebody walks off its end, over to the square and home again, never two of them and never a jump
        var walk = all.Where(x => x.b.Id == "ledger_row").Select(x => x.p.Id).First(id => SideStreets.TurnOf(id, CityClock.Day, 3) == 1); var trip = SideStreets.BlockTrip(walk, 1); var row = k.CityBlocks.First(b => b.Data.Id == "ledger_row"); var who = row.People.First(p => p.Def.Id == walk);
        float early = trip.From - Constants.BlockTripLead; CityClock.SkipTo(early - 0.15f); Go(trip.Way[0].Lerp(trip.Way[^1], 0.2f) + new Vector3(2f, 0f, 2f)); Run(3f); var g = ss.GoerOf(walk); bool home = who.Where == "home" && who.Body is { Visible: true } && g.Out == null;
        float jump = 0f, late = 0f; int beat = 0, twice = 0, none = 0; bool meal = false, there = false; Vector3? last = null;
        for (int i = 0; i < (trip.To - early + 0.9f) * 600f; i++)
        {
            if (beat++ % 10 == 0) CityClock.Advance(1); Step(0.1f); bool a = who.Body is { Visible: true }, b = g.Body is { Visible: true }; if (a && b) twice++; if (!a && !b) none++;
            var now = b ? g.Pos : ss.ToLocal(who.Body.GlobalPosition); if (last is { } l) jump = Mathf.Max(jump, new Vector2(l.X - now.X, l.Z - now.Z).Length()); last = now;
            if (CityClock.Hour > trip.There && CityClock.Hour < trip.There + 0.45f) { there |= b && g.Along >= trip.Length - 0.1f; late = g.Along / trip.Length; } meal |= b && g.Has == "parcel";
        }
        bool back = who.Where == "home" && g.Out == null && g.Body == null && who.Body is { Visible: true };
        Check(home && there && meal && back && jump < 0.6f && twice <= 6 && none <= 6, "blockday somebody watched walks off the end of their street to the square, eats there and is home again, one body all the way", $"{walk}: home={home} there={there} ({late:0.00}) meal={meal} back={back} jump={jump:0.00} two bodies {twice} no body {none} where={who.Where}", T);

        // 3. met on the square, they say so; the street is short of them meanwhile
        Go(new Vector3(-900f, 0f, -900f)); Run(1f); while (SideStreets.TurnOf(walk, CityClock.Day + 1, 3) != 1) CityClock.Advance(1440); CityClock.SkipTo(trip.There + 0.2f); foreach (var b in k.CityBlocks) b.Tick(1f, P.GlobalPosition); Go(trip.Way[^1] + new Vector3(3f, 0f, 0f)); Run(3f, () => g.Body != null); g.Said = 0; Run(0.3f);
        var others = ss.Residents.Where(r => r.Body != null).Select(r => r.Pos).OrderBy(v => v.DistanceTo(g.Pos)).FirstOrDefault(); Go(g.Pos + ((g.Pos - others) with { Y = 0f }).Normalized() * 0.8f); Run(0.2f); string by = $"others {others:0.0} g {g.Pos:0.0}";
        bool asks = ss.LifePrompt.Contains(g.First); ss.Use(P.GlobalPosition); bool said = P.LastMessage.StartsWith(who.Def.Name.Split(' ')[0]) && P.LastMessage.Length > 12; int away = row.People.Count(p => p.Where == "out");
        // 4. rain and an open beat keep them home
        bool act = Weather.Active; Weather.Active = true; Weather.Forced = WeatherKind.Rain; bool rain = SideStreets.BlockTripOf(walk) == null; Run(0.5f); g.Hold = 0f; float u0 = g.Along; Run(3f); bool turns = g.Along < u0; Weather.Forced = WeatherKind.Clear; Weather.Active = act;
        var beatOf = DistrictPosts.All.Values.First(p => p.Kind == "beat" && all.Any(x => x.p.Id == p.Who)).Who; while (SideStreets.TurnOf(beatOf, CityClock.Day, 3) != 1) CityClock.Advance(1440); bool goes = SideStreets.BlockTripOf(beatOf) != null; Purse.Earn(500, "test"); bool opened = DistrictPosts.OpenPost(beatOf, out string why); bool stays = SideStreets.BlockTripOf(beatOf) == null;
        Check(asks && said && away is 1 or 2 && rain && turns && goes && opened && stays, "blockday whoever is met there talks about being out; rain sends them home and a night beat comes first", $"{g.Out?.Kind} body={g.Body != null} at {who.Where} {g.Along:0.0} {by} prompt={ss.LifePrompt} asks={asks} said={said} \"{P.LastMessage}\" away={away} rain={rain} turns={turns} beat {beatOf} goes={goes} opened={opened} {why} stays={stays}", T);
        LivingBodies.Immediate = imm; Weather.Forced = forced; CityWorks.Reset(); StoryFlags.Clear(); P.Health.Heal(9999f); P.TeleportTo(at + Vector3.Up * 0.3f, 0f); WorldHome.Close(plaza); plaza.QueueFree(); WorldHome.Quiet = true; await Frames(3);
    }
}
