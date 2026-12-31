using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Art;
using Remiris.Core;
using Remiris.Debugging;
using Remiris.Levels;
using Remiris.Shared;
using Remiris.Story;
using Remiris.Systems;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>12/31, tag "lanehomes": sixteen lane houses are somebody's. A body walks through every door to the table and out again, the
/// people keep their hours, and each of the eight jobs at the doors can be done, spoiled and asked for again.</summary>
public partial class CoreLoopTest
{
    async Task LaneHomeTests()
    {
        const string T = "lanehomes"; SideStreets.DayHeld = true;
        StoryFlags.Clear(); Campaign.OpenedThisRun.Clear(); CityWorks.Reset(); CityClock.SkipTo(11f); WorldState.Set("act", 1); WorldState.Set(Purse.MoneyKey, 1000); bool imm = LivingBodies.Immediate; LivingBodies.Immediate = true; var forced = Weather.Forced; Weather.Forced = WeatherKind.Clear;
        var errs = SideStreets.LoadHomes(true); foreach (var j in SideStreets.Jobs) WorldState.Set(j.Key, 0); foreach (var h in SideStreets.HomeDefs) WorldState.Set("lanes.table." + h.Id, 0);
        Check(errs.Count == 0 && SideStreets.HomeDefs.Count == 18 && SideStreets.Jobs.Count(j => j.Stage == 0) == 9, "lanehomes the homes, jobs and talks load", string.Join("; ", errs.Take(6)), T);
        var at = new Vector3(-3000f, 300f, -3000f); var plaza = TestPlaza(at); await Frames(2); P.TeleportTo(at + Vector3.Up * 0.3f, 0f);
        WorldHome.Quiet = false; WorldHome.Build(plaza, P); await Frames(3); var k = WorldHome.Kit; var ss = k?.Lanes;
        Check(ss != null && ss.Residents.Count == 18, "lanehomes eighteen lane houses stand open", $"{ss?.Residents.Count}", T); if (ss == null) { WorldHome.Close(plaza); plaza.QueueFree(); WorldHome.Quiet = true; return; }
        k.SetPhysicsProcess(false); k.FreezeFoes = true; ss.MomentsManual = true;
        var mixed = SideStreets.HomeDefs.Where(h => Remiris.Characters.CrowdLooks.For(h.Job, SideStreets.Houses[h.House].District, h.Seed).Woman != h.She).Select(h => h.Id).ToList(); Check(mixed.Count == 0, "lanehomes everybody looks the way the others speak of them", string.Join(",", mixed), T);
        var hides = ss.Residents.Where(r => SideStreets.Jobs.Any(j => j.Kind == "search" && j.Giver == r.Def.Id)).Select(r => ss.HidingPlaces(r).Count).ToList(); Check(hides.Count == 2 && hides.All(n => n >= 5), "lanehomes there are enough places near a door for something to be lost in", string.Join(",", hides), T);
        void Go(Vector3 l) => P.TeleportTo(ss.ToGlobal(l + Vector3.Up * 0.3f), 0f);
        void Run(float s, System.Func<bool> until = null) { for (float t = 0f; t < s && until?.Invoke() != true; t += 0.1f) ss.LifeTick(0.1f, P.GlobalPosition); }
        Vector3 At(SideStreets.Resident r, float x, float z) => r.Frame * new Vector3(x, 0.2f, z);

        // 1. every door, on foot
        var bad = new List<string>(); float seconds = 0f;
        foreach (var r in ss.Residents)
        {
            Go(At(r, 0f, 6.3f)); P.ClearCrouch(); P.Health.Heal(999f); Run(1.5f); await Frames(4);
            if (!r.Home.Open || r.Home.Room == null) { bad.Add($"{r.Def.Id} door shut body={r.Body != null}"); continue; }
            Vector3 G(float x, float z) => ss.ToGlobal(At(r, x, z)); bool ok = true, in_ = false;
            var walk = new StepWalker(new List<(Vector3, string)> { (G(0f, 5.2f), ""), (G(0f, 3f), ""), (G(-0.35f, 1.6f), ""), (G(0f, 3f), ""), (G(0f, 6.2f), "") }) { High = 1.2f };
            for (int i = 0; i < 60 * 25 && ok && !walk.Done; i++) { ok = walk.Tick(P, 1f / 60f); if (i % 6 == 0) ss.LifeTick(0.1f, P.GlobalPosition); in_ |= ss.HomeWith(ss.ToLocal(P.GlobalPosition)) == r; await Frames(1); }
            walk.Release(); seconds += walk.Seconds; if (!ok || !walk.Done || !in_) bad.Add($"{r.Def.Id}: {walk.Where(P)} at {(r.Frame.AffineInverse() * ss.ToLocal(P.GlobalPosition)).Snapped(0.1f)} in={in_}");
        }
        Check(bad.Count == 0, "lanehomes a body walks from the lane through every door to the table and out again", $"{seconds:0} s; {string.Join("; ", bad.Take(8))}", T);

        // 2. their hours, and nobody goes to bed on a guest
        CityClock.SkipTo(11f); foreach (var r in ss.Residents) { Go(At(r, 2.5f, 6.3f)); Run(2f); if (r.Body is not { Visible: true } || Mathf.Abs(r.Pos.Y) > 1f) bad.Add(r.Def.Id + " not at the door by day"); }
        var mab = ss.ResidentOf("mabet"); Go(At(mab, 0f, 7f)); CityClock.SkipTo(20f); Run(40f); bool table = mab.At == "table" && mab.Way.Count == 0; Go(At(mab, 0f, 2f)); CityClock.SkipTo(23.6f); Run(3f); bool stays = mab.Body.Visible && mab.Home.Open;
        Go(At(mab, 0f, 9f)); Run(4f); Go(At(mab, 0f, 6.2f)); Run(2f); await Frames(3); bool shut = !mab.Home.Open && !mab.Body.Visible; P.Post(" "); bool said = ss.Use(P.GlobalPosition);
        Check(bad.Count == 0 && table && stays && shut && said, "lanehomes by day at the door, in the evening at the table, and the door is shut at night once a guest has gone", $"table={table} stays={stays} shut={shut} said={said} {string.Join("; ", bad.Take(6))}", T);

        // 3. the jobs
        SideStreets.LaneJob J(string id) => SideStreets.Jobs.First(j => j.Id == id); string talkErr = "";
        void By(SideStreets.Resident r) { for (int i = 0; i < 30; i++) { Go(r.Pos + r.Frame.Basis * new Vector3(0f, 0f, 0.9f)); ss.LifeTick(0.1f, P.GlobalPosition); if (r.Way.Count == 0 && r.Body is { Visible: true }) return; } }
        bool Talk(string who, int pick)
        {
            var r = ss.ResidentOf(who); P.ClearCrouch(); Run(0.2f); for (int i = 0; i < 60 && r.Body == null; i++) { Go(At(r, 1.4f, 6.4f)); Run(0.5f); } By(r); if (!ss.Use(P.GlobalPosition) || !k.Talk.Running) { talkErr += $" {who}: no talk (errand={SideStreets.Errand?.Id} fight={P.InCombat} at={r.At}/{r.Body?.Visible} way={r.Way.Count} off={r.Pos.DistanceTo(ss.ToLocal(P.GlobalPosition)):0.0} prompt={ss.LifePrompt} post={P.LastMessage})"; return false; }
            talkErr += $" [{who}: {k.Talk.Id}]"; k.Talk.Through(pick); ss.LifeTick(0.02f, P.GlobalPosition); return !k.Talk.Running;
        }
        int S(string id) => SideStreets.StateOf(J(id)); int purse;
        CityClock.SkipTo(11f);
        Talk("mabet", 0); bool took = S("soup") == 1 && P.GetNodeOrNull("LaneErrand") != null; var hask = ss.ResidentOf("hask"); float gap = mab.Frame.Origin.DistanceTo(hask.Frame.Origin); purse = Purse.Marks; Talk("hask", 0); await Frames(1);
        Check(took && S("soup") == 3 && Purse.Marks == purse + J("soup").Marks && P.GetNodeOrNull("LaneErrand") == null && gap * 1.6f / 4f < J("soup").Seconds * 0.8f, "lanehomes the soup is carried to its door while warm, with time to spare on foot", $"took={took} state={S("soup")} earned={Purse.Marks - purse} gap={gap:0} m{talkErr}", T);
        purse = Purse.Marks; P.Health.Damage(30f, null, default); float hp = P.Health.Current; CityClock.SkipTo(19.5f); Go(At(mab, 0f, 2f)); mab.At = ""; mab.Way.Clear(); Run(20f, () => ss.CanShare(mab)); Go(mab.Frame * BlockLook.HomeTable + mab.Frame.Basis * new Vector3(1f, 0f, 0.8f)); ss.LifeTick(0.1f, P.GlobalPosition); bool ate = ss.Use(P.GlobalPosition); bool twice = ss.CanShare(mab);
        Check(ate && P.Health.Current > hp && !twice, "lanehomes whoever was helped shares the table, once a day", $"ate={ate} hp={hp:0}->{P.Health.Current:0}", T); CityClock.SkipTo(11f);

        Talk("ruda", 0); Run(1f); bool holds = S("jar") == 1; await Frames(60); ss.LifeTick(0.1f, P.GlobalPosition); P.Health.Damage(5f, null, default); ss.LifeTick(0.1f, P.GlobalPosition); bool broke = S("jar") == 0 && P.GetNodeOrNull("LaneErrand") == null; By(ss.ResidentOf("ruda")); ss.Use(P.GlobalPosition); bool again = S("jar") == 1 && !k.Talk.Running; Run(1f); Talk("fenn", 0);
        Check(holds && broke && again && S("jar") == 3, "lanehomes a blow breaks the jar, another is handed over without the whole talk, and it arrives", $"holds={holds} broke={broke} again={again} state={S("jar")}{talkErr}", T);

        Talk("tibb", 0); var tibb = ss.ResidentOf("tibb"); Run(0.2f); int runs = 0; bool prompt = false;
        for (int i = 0; i < 20 && S("cat") == 1; i++) { var was = ss.FoundAt; Go(was + new Vector3(0.6f, 0f, 0f)); ss.LifeTick(0.1f, P.GlobalPosition); prompt = ss.LifePrompt.Contains("Duchess"); if (prompt) break; Run(6f, () => ss.LifePrompt.Contains("Duchess") || ss.FoundAt == was); if (ss.FoundAt != was) runs++; }
        for (int i = 0; i < 5 && S("cat") == 1; i++) { Go(ss.FoundAt + new Vector3(0.6f, 0f, 0f)); ss.LifeTick(0.1f, P.GlobalPosition); ss.Use(P.GlobalPosition); } bool cat = S("cat") == 2; ss.LifeTick(0.1f, P.GlobalPosition); bool held = P.GetNodeOrNull("LaneErrand") != null; Talk("tibb", 0);
        Check(cat && held && runs > 0 && S("cat") == 3, "lanehomes the cat bolts from anyone upright, tires, and is carried home", $"cat={cat} runs={runs} held={held} state={S("cat")}{talkErr}", T);

        Talk("ilse", 0); Run(0.2f); var ring = ss.FoundAt; float away = ring.DistanceTo(ss.ResidentOf("ilse").Frame.Origin); Go(ring + new Vector3(0.6f, 0f, 0f)); ss.LifeTick(0.1f, P.GlobalPosition); ss.Use(P.GlobalPosition); bool found = S("earring") == 2; Talk("ilse", 0);
        Check(found && away is > 10f and < 70f && S("earring") == 3, "lanehomes the earring lies in the lane near the door", $"found={found} {away:0} m state={S("earring")}{talkErr}", T);

        Talk("amry", 0); Talk("lorne", 1); Check(S("notice") == 4 && SideStreets.Helped(ss.ResidentOf("lorne")), "lanehomes the notice can be lost on the way", $"{S("notice")}{talkErr}", T);

        Talk("sib", 0); await Frames(1); Run(0.2f); var box = J("lost_box"); bool has = S("lost_box") == 1 && P.GetNodeOrNull("LaneErrand") != null; int wrong = 0, right = 0; string offers = "";
        void By2(SideStreets.JobPlace p) { Go(SideStreets.PlaceAt(p)); ss.LifeTick(0.1f, P.GlobalPosition); if (offers.Length < 60) offers += ss.LifePrompt + "; "; }
        foreach (var stop in box.Stops)
        {
            foreach (var p in box.Places.Where(p => p != box.Places[stop.At])) { By2(p); ss.Use(P.GlobalPosition); if (SideStreets.ThingNow == stop) wrong++; }
            By2(box.Places[stop.At]); if (ss.LifePrompt.Contains(stop.Name)) ss.Use(P.GlobalPosition); if (SideStreets.ThingNow != stop) right++;
        }
        float apart = box.Places.SelectMany((p, i) => box.Places.Skip(i + 1).Select(q => SideStreets.PlaceAt(p).DistanceTo(SideStreets.PlaceAt(q)))).Min(); bool full = S("lost_box") == 2; Talk("sib", 0);
        Check(has && wrong == 9 && right == 3 && full && S("lost_box") == 3 && apart > Constants.LaneLeaveReach * 2f, "lanehomes each lost thing is taken in one place only, and the empty box goes home", $"has={has} wrong={wrong} right={right} full={full} apart={apart:0.0} state={S("lost_box")} {offers}{talkErr}", T);

        // the three with a fight
        async Task<string> Stand(string id, float hour)
        {
            var j = J(id); var r = ss.ResidentOf(j.Giver); bool ok = Talk(j.Giver, 0); if (j.Night) { CityClock.SkipTo(12f); Go(At(r, 0f, 8f)); Run(12f); if (ss.JobFoes.Count > 0) return "came by day"; }
            CityClock.SkipTo(hour); Go(At(r, 3f, 7f)); Run(Constants.LaneGuardWait + 1f, () => ss.JobFoes.Count > 0); await Frames(3); var foes = ss.JobFoes.ToList(); var from = foes.Select(f => f.GlobalPosition.DistanceTo(P.GlobalPosition)).ToList();
            if (foes.Count != j.Foes.Length || from.Any(f => f is < 12f or > 60f)) return $"foes={foes.Count} from={string.Join(",", from.Select(f => $"{f:0}"))} asked={ok}";
            var stuck = foes.Where(f => P.GetWorld3D().DirectSpaceState.IntersectShape(new PhysicsShapeQueryParameters3D { Shape = new SphereShape3D { Radius = 0.35f }, Transform = new Transform3D(Basis.Identity, f.GlobalPosition + Vector3.Up * 1.1f), CollisionMask = 1, Exclude = new() { f.GetRid(), P.GetRid() } }, 1).Count > 0).ToList(); if (stuck.Count > 0) return "a foe stands in something";
            if (id == "hounds") { Go(At(r, 0f, 6f) + r.Frame.Basis * new Vector3(0f, 0f, 110f)); Run(9f); await Frames(3); if (ss.JobFoes.Count > 0 || S(id) != 1) return "left alone they stay"; Go(At(r, 3f, 7f)); Run(40f, () => ss.JobFoes.Count > 0); await Frames(2); foes = ss.JobFoes.ToList(); if (foes.Count == 0) return "they never came back"; }
            foreach (var f in foes) f.Health.Damage(99999f, null, default); await Frames(3); Run(0.5f); if (S(id) != 2) return $"won but state {S(id)}";
            Talk(j.Giver, 0); return S(id) == 3 ? "" : $"state {S(id)}{talkErr}";
        }
        foreach (var (id, hour, name) in new[] { ("scratching", 22f, "what scratches at the door comes by night, and is gone when it is beaten"), ("collectors", 12f, "the collectors come down the lane"), ("hounds", 22f, "the beasts come by night, wait for nobody who leaves, and come again") }) { string e = await Stand(id, hour); Check(e == "", "lanehomes " + name, e, T); }
        WorldState.Set(J("collectors").Key, 0); StoryFlags.Clear(J("collectors").Key + ".yes"); purse = Purse.Marks; CityClock.SkipTo(12f); Talk("korrin", 1); Check(S("collectors") == 4 && Purse.Marks == purse - 30, "lanehomes the debt can be paid instead", $"state={S("collectors")} paid={purse - Purse.Marks}{talkErr}", T);
        Check(SideStreets.Errand == null && ss.ErrandDoor() == null && SideStreets.Jobs.All(j => j.Stage > 0 || SideStreets.StateOf(j) >= 3), "lanehomes nothing is left hanging when all nine are done", string.Join(" ", SideStreets.Jobs.Select(j => j.Id + SideStreets.StateOf(j))), T);

        foreach (var j in SideStreets.Jobs) WorldState.Set(j.Key, 0); SideStreets.DayHeld = false; LivingBodies.Immediate = imm; Weather.Forced = forced; CityWorks.Reset(); StoryFlags.Clear(); P.Health.Heal(9999f); P.TeleportTo(at + Vector3.Up * 0.3f, 0f); WorldHome.Close(plaza); plaza.QueueFree(); WorldHome.Quiet = true; await Frames(3);
    }
}
