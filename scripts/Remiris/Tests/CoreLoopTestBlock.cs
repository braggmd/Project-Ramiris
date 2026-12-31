using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Story;
using Remiris.Systems;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>12/29 rebuilding districts: Tallow Lane in Warrenrow (Systems/CityWorksBlocks, Levels/DistrictBlock, UI/BlockPage).</summary>
public partial class CoreLoopTest
{
    /// <summary>Some checks leave the player dead, or revive them with the respawn timer still running; it then pulls them
    /// away in the middle of the next check. Respawning on the spot clears both.</summary>
    async Task AliveAgain()
    {
        P.RespawnAt(P.GlobalPosition, P.GlobalRotation.Y);
        await Frames(2);
        P.Health.Heal(999f);
    }

    async Task DistrictBlockTests()
    {
        if (P == null) return;
        ReleaseAll();
        await AliveAgain();
        P.CutsceneLock = false;
        BlockLookTests(); OldStreetLookTests();
        var flags0 = StoryFlags.All.ToList(); var pos0 = P.GlobalPosition; float yaw0 = P.GlobalRotation.Y;
        StoryFlags.Clear();
        const string B = "tallow_lane";
        var errs = CityWorks.Validate();
        CityWorks.Install();
        WorldState.Set("act", 1); WorldState.Set(Purse.MoneyKey, 1000);
        var b = CityWorks.BlockOf(B);
        var said = new List<string>(); void Heard(string _, string what, string id) => said.Add($"{what}:{id}");
        CityWorks.BlockChanged += Heard;

        // ---- the rules: canon first (the Restoration only builds on clean ground, for somebody)
        bool Settle(string plot, string who) => CityWorks.Settle(B, plot, who, out _);
        CityWorks.Dawn();
        bool dead = b.Plots.All(p => CityWorks.PlotNow(B, p.Id) == CityWorks.PlotState.Dead) && !Settle("n2", "betka");
        CityWorks.ClearPlot(B, "n2"); CityWorks.Dawn();
        bool bare = CityWorks.PlotNow(B, "n2") == CityWorks.PlotState.Cleared && !Settle("n2", "betka") && CityWorks.WhyNotSettle(B, "n2", "betka").Contains("Lumen Ring");
        CityWorks.Find(B, "betka");
        bool raised = Settle("n2", "betka") && CityWorks.PlotNow(B, "n2") == CityWorks.PlotState.Promised && !CityWorks.Homed(B, "betka") && Purse.Marks == 1000;
        CityWorks.Dawn();
        raised &= CityWorks.Homed(B, "betka") && CityWorks.HomesFilled(B) == 1 && CityWorks.WishOf(B, "betka") == CityWorks.Wish.Met && said.Contains("home:n2") && said.Contains("met:betka");
        Check(errs.Count == 0 && dead && bare && raised, "block a corrupted plot stays dead at dawn until its root is broken and someone it belongs to is given it; then the next dawn raises the house, free",
            $"errs=[{string.Join("; ", errs.Take(4))}] dead={dead} bare={bare} raised={raised} said={string.Join(",", said)}", "block");

        // ---- people: conditions, swaps, moves; every wish can be met at once
        bool need = CityWorks.BlockTalkOf(B, "janek") == "wb_janek_lost" && CityWorks.BlockTalkOf(B, "lise") == "wb_lise_no" && CityWorks.BlockTalkOf(B, "dov") == "wb_dov_lost";
        foreach (var p in b.Plots) CityWorks.ClearPlot(B, p.Id);
        CityWorks.Find(B, "perrin"); CityWorks.Find(B, "dov");
        bool full1 = !Settle("n2", "perrin");   // taken, and Perrin has nowhere to swap from
        Settle("n1", "perrin"); Settle("n3", "dov"); CityWorks.Dawn();
        bool unmet = CityWorks.WishOf(B, "perrin") == CityWorks.Wish.Unmet && CityWorks.WishOf(B, "dov") == CityWorks.Wish.Unmet && CityWorks.BlockLineOf(B, "perrin").Contains("candle");
        bool swap = Settle("n3", "perrin") && CityWorks.PlotWho(B, "n1") == "dov" && CityWorks.Homed(B, "dov") && CityWorks.Homed(B, "perrin")
                    && CityWorks.WishOf(B, "dov") == CityWorks.Wish.Met && CityWorks.WishOf(B, "perrin") == CityWorks.Wish.Unmet;   // n3 is still beside the baker
        bool move = Settle("s3", "perrin") && CityWorks.WishOf(B, "perrin") == CityWorks.Wish.Waiting;   // away from her at last, once the dawn has raised it
        CityWorks.Dawn();
        move &= CityWorks.WishOf(B, "perrin") == CityWorks.Wish.Met && CityWorks.PlotUp(B, "n3") && CityWorks.PlotWho(B, "n3") == "" && CityWorks.HomesFilled(B) == 3;
        int perfect = 0, layouts = 0; var ids = b.People.Select(p => p.Id).ToArray();
        void Try(int i, Dictionary<string, string> at)
        {
            if (i == ids.Length) { layouts++; if (ids.All(w => CityWorks.WishIn(B, w, q => at.GetValueOrDefault(q, "")) == CityWorks.Wish.Met)) perfect++; return; }
            foreach (var q in b.Plots) if (!at.ContainsKey(q.Id)) { at[q.Id] = ids[i]; Try(i + 1, at); at.Remove(q.Id); }
        }
        Try(0, new());
        Check(need && full1 && unmet && swap && move && layouts == 720 && perfect is > 0 and < 100, "block people choose when to come back, homes swap and move for nothing, each has a wish about their neighbours or plot, and some layouts meet all six",
            $"need={need} taken={full1} unmet={unmet} swap={swap} move={move} perfect={perfect}/{layouts}", "block");

        // ---- money: a fitted trade costs marks, counts as given to the city, takes dawns, then works (and only with a roof)
        float buy0 = CityWorks.Mult("buy"); int total = CityWorks.Total, purse0 = Purse.Marks;
        bool paid = CityWorks.FitOut(B, "betka", out _) && purse0 - Purse.Marks == 300 && CityWorks.Given == 300 && CityWorks.GivenToWorks == 0 && !CityWorks.FitOut(B, "betka", out _) && Mathf.IsEqualApprox(CityWorks.Mult("buy"), buy0);
        CityWorks.Dawn(); CityWorks.Dawn();
        paid &= CityWorks.Fitted(B, "betka") && Mathf.IsEqualApprox(CityWorks.Mult("buy"), buy0 * 0.98f) && total == 100000;
        WorldState.Set(Purse.MoneyKey, 10);
        bool poor = !CityWorks.FitOut(B, "dov", out var why) && why.Contains("200") && Purse.Marks == 10;
        Dialogue.RaiseEnded("wb_betka_met"); Dialogue.RaiseEnded("wb_betka_met");
        bool gift = Purse.Marks == 50;
        Dialogue.RaiseEnded("wb_janek_lost");
        bool found = CityWorks.Found(B, "janek");
        Check(paid && poor && gift && found, "block a neighbour's trade is fitted out for marks: it counts as given to the city, opens after its dawns and starts its small effect; a met wish pays the player back once",
            $"paid={paid} poor={poor} gift={gift} ({Purse.Marks}) found={found}", "block");

        // ---- saves carry it, a new life starts dead
        var kept = StoryFlags.All.ToList();
        CityWorks.Reset(); bool gone = CityWorks.HomesFilled(B) == 0 && CityWorks.PlotsClear(B) == 0 && CityWorks.BlocksGiven == 0;
        StoryFlags.Load(kept); bool back = CityWorks.HomesFilled(B) == 3 && CityWorks.Fitted(B, "betka") && CityWorks.PlotWho(B, "n1") == "dov";
        Check(gone && back, "block the lane rides in the story flags: a loaded save has every plot and person back, a reset has none", $"gone={gone} back={back}", "block");
        CityWorks.BlockChanged -= Heard;
        BlockRuleTests();
        await DistrictBlockWorldTests(B, b);
        StoryFlags.Load(flags0);
        P.TeleportTo(pos0, yaw0); P.Health.Heal(999f);
        await Frames(2);
    }

    /// <summary>The lane itself, in the world city: played from the watchman's first talk to six lit windows.</summary>
    async Task DistrictBlockWorldTests(string B, CityWorks.CityBlock b)
    {
        StoryFlags.Clear(); Campaign.OpenedThisRun.Clear(); CityClock.SkipTo(10f);
        WorldState.Set("act", 1); WorldState.Set(Purse.MoneyKey, 1000);
        var at = new Vector3(-3000f, 300f, -3000f);
        var plaza = TestPlaza(at);
        await Frames(2);
        P.TeleportTo(at + Vector3.Up * 0.3f, 0f);   // on the plaza first: the storm past the map's edge kills whoever the world finds out there
        WorldHome.Quiet = false;
        WorldHome.Build(plaza, P);
        await Frames(3);
        var k = WorldHome.Kit;
        var lane = k?.CityBlocks.FirstOrDefault(x => x.Data.Id == B);
        if (lane == null) { Check(false, "block Tallow Lane stands in the world city", $"kit={k != null}", "block"); WorldHome.Quiet = true; plaza.QueueFree(); return; }
        k.SetPhysicsProcess(false);   // stepped by hand
        k.FreezeFoes = true;
        void Go(Vector3 local) => P.TeleportTo(lane.ToGlobal(local) + Vector3.Up * 0.3f, 0f);

        // ---- where it stands: nothing of the city on it, clear of the high street's last stretch and the roofs' run
        var on = new List<string>();
        foreach (var box in k.GetChildren().OfType<CsgBox3D>().Where(x => x.UseCollision && x.Size.Y > 1f))
        {
            var l = lane.ToLocal(box.GlobalPosition); float r = Mathf.Min(box.Size.X, box.Size.Z) * 0.5f;
            if (Mathf.Abs(l.X) < b.Length * 0.5f + r && Mathf.Abs(l.Z) < b.Width * 0.5f + r) on.Add(box.Name);
        }
        float street = k.HeartStreetPaths["warrenrow"].Min(q => (q - lane.GlobalPosition).Length());
        var others = k.Spots.Where(s => !s.Id.StartsWith("block_") && (lane.ToLocal(s.At) is var l) && Mathf.Abs(l.X) < b.Length * 0.5f && Mathf.Abs(l.Z) < b.Width * 0.5f).Select(s => s.Id).ToList();
        bool lost = lane.People.Where(p => p.Def.District.Length > 0).All(p => (p.Def.District == "lumen_ring" ? (p.Lost - k.CityCentre).Length() is > 80f and < 132f : k.CityDistrictOf(p.Lost) == p.Def.District) && !WorldRoofOver(WorldHome.Level, p.Lost + Vector3.Up));
        Check(on.Count == 0 && street > 30f && others.Count == 0 && lost && lane.Plots.Count == 6 && lane.People.Count == 6, "block Tallow Lane stands clear in Warrenrow, and its people are out in the open in the districts they fled to",
            $"on it=[{string.Join(",", on)}] street={street:0} talks=[{string.Join(",", others)}] lost={lost} ({string.Join(" ", lane.People.Select(p => p.Def.Id + "@" + k.CityDistrictOf(p.Lost) + ":" + (WorldRoofName(WorldHome.Level, p.Lost + Vector3.Up) ?? "open")))})", "block");

        // ---- dead: the watchman at the mouth, guards that rise by a plot, a root that blades and fire reach
        Go(new Vector3(-26f, 0f, 3f)); await Frames(2);
        k.Step(0.6f);
        bool quietOthers = lane.People.Where(p => p.Def.Id != "dov").All(p => p.Where == "away");
        bool dov = k.Talk.Running && k.Talk.Id == "wb_dov_lost" && lane.People[0].Body is { Visible: true };
        k.Talk.Through(); k.Step(0.6f);
        bool known = CityWorks.Found(B, "dov") && lane.People.Where(p => p.Def.Id != "dov").All(p => p.Where == "lost") && lane.People[0].Where == "waiting";
        var n1 = lane.Plots[0];
        Go(n1.At + new Vector3(-4f, 0f, 4.5f)); await Frames(2);
        k.Step(0.6f); await Frames(2);
        int guards = n1.Guards.Count, all = lane.Plots.Sum(x => x.Guards.Count);
        bool wardenHeld = lane.Plots[2].Guards.Count == 0;   // the far end's guard has not risen for someone at the mouth
        var body = n1.Root.GetParent();
        bool hit = ElementWorld.Strike(body, 40f, true, P) && !CityWorks.PlotClear(B, "n1");
        for (int i = 0; i < 4 && !CityWorks.PlotClear(B, "n1"); i++) { ElementWorld.Strike(body, 40f, true, P); await Frames(2); }
        k.Step(0.1f); await Frames(2);
        bool cleared = CityWorks.PlotClear(B, "n1") && n1.Shown == CityWorks.PlotState.Cleared && n1.Root == null && lane.LastLine.Contains("root dies");
        bool sank = n1.Guards.Count == 0;
        Check(quietOthers && dov && known && guards == 1 && all >= 1 && wardenHeld && hit && cleared && sank, "block the watchman meets the player at the mouth and sends them for the others; a plot's guard rises when they come near, and cutting the root cleans the ground whether the guard was fought or not",
            $"at={lane.ToLocal(P.GlobalPosition)} hp={P.Health.Current} away={quietOthers} dov={dov} known={known} guards={guards}/{all} warden held={wardenHeld} hit={hit} cleared={cleared} sank={sank} line={lane.LastLine}", "block");

        // ---- the page: Use at the stake, give the plot, dawn
        Go(n1.At); await Frames(2);
        k.Step(0.1f);
        string prompt = lane.Prompt;
        k.Step(0.1f, true); await Frames(2);
        var page = P.PauseUi?.BlockUi;
        bool opened = page is { IsOpen: true } && page.Plot == "n1" && P.CutsceneLock && page.Rows.SequenceEqual(new[] { "settle:dov", "leave" });
        bool took = page != null && page.Take("settle:dov") && page.Rows.SequenceEqual(new[] { "leave" }) && page.LastSay.Contains("dawn");
        page?.Close();
        k.Step(0.1f);
        bool stake = n1.Shown == CityWorks.PlotState.Promised && !P.CutsceneLock;
        CityWorks.Dawn(); k.Step(0.6f); k.Step(0.6f); await Frames(2);
        var dovNow = lane.People[0];
        bool stands = n1.Shown == CityWorks.PlotState.Standing && dovNow.Where == "home" && lane.LaneStage == 1 && RegionKit.NewsNow().Any(n => n.Kind == "lane_home" && n.What == "Dov Harrow");
        Check(prompt.Contains("who lives here") && opened && took && stake && stands, "block Use at a clean plot opens its page; giving it to someone puts up their ribbon, and the dawn raises the house, moves them in and makes news",
            $"prompt='{prompt}' opened={opened} rows=[{string.Join(",", page?.Rows ?? new())}] took={took} stake={stake} stands={stands}", "block");

        // ---- played for real: swings of the weapon in hand cut the next root down
        var n2 = lane.Plots[1];
        P.TeleportTo(lane.ToGlobal(n2.At + new Vector3(-2.1f, 0.3f, 0.3f)), lane.GlobalRotation.Y - Mathf.Pi * 0.5f);   // beside it, clear of the guards standing in front
        await Frames(10);
        int swings = 0, frames = 0;
        for (; frames < 900 && !CityWorks.PlotClear(B, "n2"); frames++) { if (P.Combat.TryAttack()) swings++; await Frame(); }
        k.Step(0.1f);
        Check(CityWorks.PlotClear(B, "n2") && swings > 1 && swings * 4f < CityWorks.BlockOf(B).RootHp * 1.34f, "block the weapon in hand cuts a root down in a handful of swings", $"clear={CityWorks.PlotClear(B, "n2")} swings={swings} frames={frames} at={lane.ToLocal(P.GlobalPosition)} hp={n2.Root?.Hp} strikes={P.Combat.WorldStrikes} guards={n2.Guards.Count} yaw={P.GlobalRotation.Y - lane.GlobalRotation.Y:0.00} dead={P.Health?.IsDead}", "block");

        // ---- night and day, and the lane as it fills
        CityClock.SkipTo(22f); k.Step(0.6f);
        bool night = dovNow.Where == "abed" && !(dovNow.Body?.Visible ?? false) && n1.Window.Visible;
        CityClock.SkipTo(10f); k.Step(0.6f);
        bool day = dovNow.Where == "home" && dovNow.Body.Visible && !n1.Window.Visible;
        var plan = new[] { ("n2", "betka"), ("s1", "janek"), ("s2", "lise"), ("n3", "wilma"), ("s3", "perrin") };
        var stages = new List<string>();
        foreach (var (plot, who) in plan)
        {
            CityWorks.ClearPlot(B, plot); CityWorks.Find(B, who); CityWorks.Settle(B, plot, who, out _); CityWorks.Dawn();
            for (int i = 0; i < 6; i++) k.Step(0.6f);
            stages.Add($"{lane.LaneStage}:{lane.Walkers.Count}");
        }
        bool grows = string.Join(" ", stages) == "2:1 3:1 4:2 5:2 6:4" && StoryFlags.Has($"works.block.{B}.full") && b.People.All(p => CityWorks.WishOf(B, p.Id) == CityWorks.Wish.Met)   // 12/30: the sixth home makes the district trust the player, and one more walks the lane
                     && RegionKit.NewsNow().Any(n => n.Kind == "lane_full");
        Go(new Vector3(-34f, 0f, 0f)); await Frames(1);   // out of talking reach, near enough to see them
        k.Talk.Through();
        // they walk their rounds and stay on the lane
        var from = lane.People.Select(p => p.Pos).ToList(); bool stray = false; string strayed = "";
        for (int i = 0; i < 900; i++) { k.Step(0.1f); if (strayed == "") strayed = string.Join(" ", lane.People.Where(p => !lane.AtHome(p) && (Mathf.Abs(p.Pos.Z) > 6.4f || Mathf.Abs(p.Pos.X) > b.Length * 0.5f || p.Pos.Length() < 1.7f)).Select(p => p.Def.Id + p.Pos.Snapped(0.1f))); stray |= lane.People.Any(p => !lane.AtHome(p) && (Mathf.Abs(p.Pos.X) > b.Length * 0.5f || Mathf.Abs(p.Pos.Z) > 6.4f || p.Pos.Length() < 1.7f)); }
        int moved = lane.People.Where((p, i) => p.Pos.DistanceTo(from[i]) > 0.5f).Count();
        StoryFlags.Set("scene.wb_dov_home"); StoryFlags.Set("scene.wb_dov_met");
        bool finish = CityWorks.BlockTalkOf(B, "dov") == "wb_dov_full";
        int draws = lane.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().Where(m => m.Name == "Merged").Sum(m => m.Mesh.GetSurfaceCount());
        Check(night && day && grows && !stray && moved >= 3 && finish && draws < 160, "block neighbours are out by day and behind a lit window at night; the lane changes as homes fill, up to six, and they walk their rounds on it",
            $"night={night} day={day} stages={string.Join(" ", stages)} grows={grows} stray={stray} {strayed} moved={moved}/6 finish={finish} merged surfaces={draws}", "block");

        await MoreBlocksWorldTests(k);
        WorldHome.Close(plaza); plaza.QueueFree(); WorldHome.Quiet = true;
        await Frames(3);
    }

    /// <summary>12/30: nobody has to be searched for. Word of a street brings its people to the lantern at its mouth, night by night.</summary>
    async Task WordTests(RegionKit k)
    {
        var kept = StoryFlags.All.ToList();
        const string B = "tallow_lane";
        var lane = k.CityBlocks.First(x => x.Data.Id == B); var b = lane.Data;
        CityWorks.Reset(); CityClock.SkipTo(10f);
        P.TeleportTo(lane.ToGlobal(new Vector3(-b.Length * 0.5f - 8f, 0.3f, 8f)), 0f); await Frames(2);
        void Steps(int n) { for (int i = 0; i < n; i++) k.Step(0.6f); }
        Steps(12);
        CityWorks.ClearPlot(B, "n2"); CityWorks.Dawn();
        bool nobody = CityWorks.AtLantern(B).Count == 0;   // the watchman hasn't been spoken to: there is nobody to spread it
        CityWorks.Find(B, "dov"); CityWorks.Settle(B, "n2", "dov", out _); CityWorks.Dawn();
        var first = CityWorks.AtLantern(B).Select(p => p.Id).ToList();
        bool one = string.Join(" ", first) == "betka" && !CityWorks.Settle(B, "n2", "betka", out var why) && why.Contains("lantern");   // janek waits for her, lise for two homes
        Steps(12);
        var betka = lane.People.First(p => p.Def.Id == "betka");
        bool stands = betka.Gathered && (lane.ToLocal(betka.Spot.At) - new Vector3(-b.Length * 0.5f, 0f, 0f)).Length() < 10f && betka.Body is { Visible: true } && lane.LastLine.Contains("Betka Rowe") && !WorldRoofOver(WorldHome.Level, betka.Spot.At + Vector3.Up);
        P.TeleportTo(betka.Spot.At + Vector3.Up * 0.3f, 0f); await Frames(2);
        k.Step(0.1f, true);
        bool talk = k.Talk.Running && k.Talk.Id == "wb_betka_word";
        k.Talk.Through(); k.Step(0.6f);
        bool found = CityWorks.Found(B, "betka") && betka.Where == "waiting" && !betka.Gathered;
        // a street with everything clear fills in a few nights, with nobody fetched
        foreach (var p in b.Plots) CityWorks.ClearPlot(B, p.Id);
        int nights = 0;
        for (; nights < 9 && !CityWorks.BlockFull(B); nights++)
        {
            foreach (var p in CityWorks.AtLantern(B)) Dialogue.RaiseEnded($"wb_{p.Id}_word");
            foreach (var p in b.People) if (CityWorks.Found(B, p.Id) && CityWorks.PlotFor(B, p.Id).Length == 0) CityWorks.Settle(B, b.Plots.First(q => CityWorks.PlotWho(B, q.Id).Length == 0).Id, p.Id, out _);
            CityWorks.Dawn();
        }
        // nobody sets off from under the player's eyes, and there they still have their longer talk
        CityWorks.Reset(); k.Talk.Through(); Steps(12);
        var wilma = lane.People.First(p => p.Def.Id == "wilma");
        CityWorks.Find(B, "dov"); Steps(2);
        P.TeleportTo(wilma.Lost + new Vector3(12f, 0.3f, 0f), 0f); await Frames(2);
        foreach (var p in b.Plots) CityWorks.ClearPlot(B, p.Id);
        CityWorks.Dawn(); Steps(2);
        bool stays = CityWorks.Here(B, "wilma") && !wilma.Gathered && wilma.Spot.TalkNow() == "wb_wilma_lost";
        P.TeleportTo(lane.ToGlobal(new Vector3(-b.Length * 0.5f - 8f, 0.3f, 8f)), 0f); await Frames(2); Steps(2);
        stays &= wilma.Gathered && wilma.Spot.TalkNow() == "wb_wilma_word";
        // every street's lantern stands clear, with room for everybody round it
        var bad = new List<string>();
        foreach (var x in k.CityBlocks)
        {
            CityWorks.Find(x.Data.Id, x.Data.People[0].Id);
            foreach (var p in x.Data.Plots) CityWorks.ClearPlot(x.Data.Id, p.Id, force: true);
        }
        foreach (var x in k.CityBlocks) foreach (var p in x.Data.People.Skip(1)) StoryFlags.Set($"works.block.{x.Data.Id}.p.{p.Id}.here");
        Steps(8);
        foreach (var x in k.CityBlocks)
        {
            var at = x.People.Skip(1).ToList();
            foreach (var p in at)
            {
                if (!p.Gathered || WorldRoofOver(WorldHome.Level, p.Spot.At + Vector3.Up)) bad.Add($"{x.Data.Id}: {p.Def.Id} gathered={p.Gathered} at {x.ToLocal(p.Spot.At).Snapped(0.1f)}");
                var from = x.ToGlobal(new Vector3(-x.Data.Length * 0.5f + 5f, 1f, 0f)); var ray = PhysicsRayQueryParameters3D.Create(from, p.Spot.At + Vector3.Up); ray.CollideWithAreas = false; ray.Exclude = new() { P.GetRid() };
                var hit = x.GetWorld3D().DirectSpaceState.IntersectRay(ray);
                if (hit.Count > 0) bad.Add($"{x.Data.Id}: {((Node)hit["collider"]).GetPath()} stands between the lane and {p.Def.Id}");
                foreach (var q in at) if (q != p && q.Spot.At.DistanceTo(p.Spot.At) < 0.9f) bad.Add($"{x.Data.Id}: {p.Def.Id} on top of {q.Def.Id}");
                foreach (var s in k.Spots) if (!s.Id.StartsWith("block_") && s.At.DistanceTo(p.Spot.At) < 4f) bad.Add($"{x.Data.Id}: {p.Def.Id} by talk {s.Id}");
            }
        }
        Check(nobody && one && stands && talk && found && nights <= 4 && stays && bad.Count == 0, "block word of a street brings its people home by themselves: by dawn they wait at the lantern at its mouth, a street with clean ground fills in a few nights, and on every street the lantern has room for them all",
            $"nobody={nobody} one={one} [{string.Join(",", first)}] stands={stands} talk={talk} found={found} nights={nights} stays={stays} line={lane.LastLine} {string.Join("; ", bad.Take(8))}", "block");
        CityWorks.Reset(); StoryFlags.Load(kept); k.Talk.Through(); Steps(12);
    }

    /// <summary>12/30: each new block bends the rules one way, and a district changes as its blocks fill.</summary>
    void BlockRuleTests()
    {
        StoryFlags.Clear(); WorldState.Set("act", 1); WorldState.Set(Purse.MoneyKey, 1000);
        var said = new List<string>(); void Heard(string b, string what, string id) => said.Add($"{b}.{what}:{id}");
        var grew = new List<string>(); void Grew(string d, int n) => grew.Add($"{d}:{n}");
        CityWorks.BlockChanged += Heard; CityWorks.DistrictGrew += Grew;

        // ---- Hemp Walk: the root takes back what nobody was given
        const string H = "hemp_walk";
        {   // 12/31: one of them holds out for another street; once nobody else is on the way the page says so
            var od = CityWorks.BlockOf(H).Person("odette"); var was = StoryFlags.All.ToList(); StoryFlags.Clear(); string before = CityWorks.WaitsOn(H, od);
            foreach (var p in CityWorks.BlockOf(H).Plots) CityWorks.ClearPlot(H, p.Id, force: true); foreach (var p in CityWorks.BlockOf(H).People) if (p.Id != "odette") CityWorks.Find(H, p.Id); CityWorks.Dawn();
            string held = CityWorks.WaitsOn(H, od); var t = CityWorks.BlockOf("tallow_lane"); foreach (var p in t.Plots.Take(3)) CityWorks.ClearPlot("tallow_lane", p.Id, force: true); foreach (var (p, i) in t.People.Take(3).Select((p, i) => (p, i))) { CityWorks.Find("tallow_lane", p.Id); CityWorks.Settle("tallow_lane", t.Plots[i].Id, p.Id, out _); }
            CityWorks.Dawn(); CityWorks.Dawn(); bool comes = CityWorks.Here(H, "odette") && CityWorks.WaitsOn(H, od) == "";
            Check(before == "" && held.Contains("three homes on Tallow Lane") && comes, "block a neighbour who holds out for another street says so on the page, and comes once it is lived in", $"before='{before}' held='{held}' comes={comes}", "block");
            StoryFlags.Clear(); foreach (var f in was) StoryFlags.Set(f);
        }
        CityWorks.Find(H, "ines");
        CityWorks.ClearPlot(H, "n2"); CityWorks.ClearPlot(H, "s1"); CityWorks.Settle(H, "s1", "ines", out _);
        CityWorks.Dawn();
        bool creeps = !CityWorks.PlotClear(H, "n2") && CityWorks.PlotUp(H, "s1") && said.Contains(H + ".creep:n2");
        foreach (var p in CityWorks.BlockOf(H).Plots) CityWorks.ClearPlot(H, p.Id);
        CityWorks.Dawn(); CityWorks.Dawn();
        bool allAtOnce = CityWorks.PlotsClear(H) == 5 && CityWorks.Mended(H);
        CityWorks.Find("tallow_lane", "betka"); CityWorks.ClearPlot("tallow_lane", "n2"); CityWorks.Dawn();
        bool onlyHere = CityWorks.PlotClear("tallow_lane", "n2") && !CityWorks.Mended("tallow_lane");
        Check(creeps && allAtOnce && onlyHere, "block Hemp Walk creeps: by dawn the root takes back clean ground nobody was given beside a dead plot; given ground, or a street cleared in one day, holds",
            $"creeps={creeps} allAtOnce={allAtOnce} onlyHere={onlyHere} said={string.Join(",", said)}", "block");

        // ---- Kiln Court: one root feeds the rest
        const string K = "kiln_court";
        bool fed = CityWorks.Fed(K, "s1") && !CityWorks.ClearPlot(K, "s1") && !CityWorks.PlotClear(K, "s1");
        bool fire = CityWorks.ClearPlot(K, "s1", burnt: true) && CityWorks.PlotClear(K, "s1");
        bool heart = !CityWorks.Fed(K, "n2") && CityWorks.ClearPlot(K, "n2") && said.Contains(K + ".heart:n2") && !CityWorks.Fed(K, "n1") && CityWorks.ClearPlot(K, "n1");
        Check(fed && fire && heart, "block Kiln Court is fed by one root: a blade can't finish the others while it lives, fire can, and with it dead they are only wood", $"fed={fed} fire={fire} heart={heart}", "block");

        // ---- Elbow Row: six people, five plots
        const string E = "elbow_row";
        var row = CityWorks.BlockOf(E);
        foreach (var p in row.Plots) CityWorks.ClearPlot(E, p.Id);
        foreach (var p in row.People) CityWorks.Find(E, p.Id);
        var five = new[] { "maud", "oswin", "pia", "orlo", "yusa" };
        for (int i = 0; i < 5; i++) CityWorks.Settle(E, row.Plots[i].Id, five[i], out _);
        bool early = !CityWorks.Lodges(E, "dunstan");
        CityWorks.Dawn();
        bool lodges = CityWorks.BlockFull(E) && CityWorks.Lodges(E, "dunstan") && CityWorks.LodgesAt(E, "dunstan") == "n1" && CityWorks.BlockLineOf(E, "dunstan").Contains("stair") && !CityWorks.FitOut(E, "dunstan", out _);
        bool swapped = CityWorks.Settle(E, "n1", "dunstan", out _) && CityWorks.Homed(E, "dunstan") && CityWorks.WishOf(E, "dunstan") == CityWorks.Wish.Met && CityWorks.Lodges(E, "maud")
                       && CityWorks.LodgesAt(E, "maud") == CityWorks.PlotFor(E, "oswin") && CityWorks.HomesFilled(E) == 5 && said.Contains(E + ".lodge:maud") && CityWorks.BlockTalkOf(E, "maud") == "wb_maud_full";
        Check(early && lodges && swapped, "block Elbow Row is a plot short: whoever has none lodges with a neighbour once it is full, and can be given somebody's plot at any time", $"early={early} lodges={lodges} swapped={swapped}", "block");

        // ---- Vellum Court: by day the roots are under the paving
        const string V = "vellum_court";
        CityClock.SkipTo(12f);
        bool dayShut = CityWorks.Asleep(V) && !CityWorks.ClearPlot(V, "n1", burnt: true) && !CityWorks.Asleep(K);
        CityClock.SkipTo(22f); bool late = !CityWorks.Asleep(V) && CityWorks.ClearPlot(V, "n1");
        CityClock.SkipTo(3f); late &= CityWorks.ClearPlot(V, "s1"); CityClock.SkipTo(10f);
        Check(dayShut && late, "block Vellum Court sleeps by day: its roots lie under the paving, out of reach of blade and fire, and can only be killed after dark", $"dayShut={dayShut} late={late}", "block");

        // ---- Orchard End: roots in pairs
        const string O = "orchard_end";
        bool alone = CityWorks.TwinOf(O, "n2") == "s2" && !CityWorks.ClearPlot(O, "n2", burnt: true) && CityWorks.PlotsClear(O) == 0;
        said.Clear();
        bool pair = CityWorks.ClearPair(O, "n2") && CityWorks.PlotClear(O, "n2") && CityWorks.PlotClear(O, "s2") && CityWorks.PlotsClear(O) == 2 && !CityWorks.ClearPair(O, "s2") && said.Count(x => x.StartsWith(O + ".clear")) == 1;
        Check(alone && pair, "block Orchard End grows in pairs: neither root dies alone, by blade or by fire, and both go together", $"alone={alone} pair={pair}", "block");

        // ---- Hammer Yard: all of them or none
        const string Y = "hammer_yard";
        var yard = CityWorks.BlockOf(Y); said.Clear();
        bool shy = CityWorks.BlockTalkOf(Y, "tansy") == "wb_tansy_no";
        foreach (var p in yard.Plots) CityWorks.ClearPlot(Y, p.Id);
        foreach (var w in new[] { "greta", "rufus", "agnes" }) CityWorks.Find(Y, w);
        shy &= CityWorks.BlockTalkOf(Y, "tansy") == "wb_tansy_lost";
        foreach (var p in yard.People) CityWorks.Find(Y, p.Id);
        for (int i = 0; i < 4; i++) CityWorks.Settle(Y, yard.Plots[i].Id, yard.People[i].Id, out _);
        CityWorks.Dawn(); CityWorks.Dawn();
        bool wait = CityWorks.HomesFilled(Y) == 0 && CityWorks.PlotNow(Y, "n1") == CityWorks.PlotState.Promised && !said.Contains($"{Y}.crew:{Y}");
        CityWorks.Settle(Y, yard.Plots[4].Id, yard.People[4].Id, out _);
        bool named5 = said.Contains($"{Y}.crew:{Y}");
        CityWorks.Dawn();
        bool together = CityWorks.BlockFull(Y) && said.Count(x => x == $"{Y}.together:{Y}") == 1 && CityWorks.DistrictStage("veinworks") == 3 && grew.Contains("veinworks:3");
        together &= CityWorks.Settle(Y, "n1", yard.People[1].Id, out _) && CityWorks.HomesFilled(Y) == 5;
        CityWorks.Dawn(); together &= said.Count(x => x == $"{Y}.together:{Y}") == 1;
        Check(shy && wait && named5 && together, "block Hammer Yard comes home together: no house rises while a plot is still to be given, then all five rise in one dawn, and they can swap afterwards", $"shy={shy} wait={wait} named={named5} together={together}", "block");

        // ---- Wick Lane: the dark ones can't be cut until a home beside them is lit; Livery Row: the ground has to be bought;
        // Ledger Row: nobody moves in without their wish; Old Guard Close: cutting is only half of it
        const string L = "wick_lane", D = "livery_row", G = "ledger_row", Gd = "old_guard_close";
        bool shut = CityWorks.Dark(L, "n2") && !CityWorks.Dark(L, "n1") && !CityWorks.ClearPlot(L, "n2") && CityWorks.ClearPlot(L, "n1");
        string lamp0 = CityWorks.BlockOf(L).People[0].Id;
        CityWorks.Find(L, lamp0); CityWorks.Settle(L, "n1", lamp0, out _); shut &= CityWorks.Dark(L, "n2");
        CityWorks.Dawn();
        bool light = !CityWorks.Dark(L, "n2") && CityWorks.Dark(L, "n3") && CityWorks.ClearPlot(L, "n2") && CityWorks.ClearPlot(L, "n3", burnt: true);
        Check(shut && light, "block Wick Lane is won a window at a time: a root in the dark heals from any blade until a lit home stands beside it; fire needs no light", $"shut={shut} light={light}", "block");

        string clerk = CityWorks.BlockOf(D).People[0].Id; int purse0 = Purse.Marks;
        WorldState.Set(Purse.MoneyKey, 100); CityWorks.Find(D, clerk);
        bool early2 = CityWorks.BuyDeed(D, "n1", out _); CityWorks.ClearPlot(D, "n1");
        CityWorks.Settle(D, "n1", clerk, out var due); bool owed = !early2 && CityWorks.PlotWho(D, "n1") == "" && due.Contains("150") && !CityWorks.BuyDeed(D, "n1", out _);
        WorldState.Set(Purse.MoneyKey, 200); int given0 = CityWorks.Given;
        bool bought = CityWorks.BuyDeed(D, "n1", out _) && Purse.Marks == 50 && CityWorks.Given == given0 + 150 && !CityWorks.BuyDeed(D, "n1", out _) && Purse.Marks == 50 && CityWorks.Settle(D, "n1", clerk, out _);
        WorldState.Set(Purse.MoneyKey, purse0);
        Check(owed && bought, "block Livery Row's ground belongs to a lender: a plot can't be given until its deed is paid for, once, and the marks count as given to the city", $"owed={owed} ({due}) bought={bought}", "block");

        var led = CityWorks.BlockOf(G); Dictionary<string, string> glad = null, sad = null;
        void Lay(int i, Dictionary<string, string> at)
        {
            if (glad != null && sad != null) return;
            if (i == led.Plots.Count) { int met = at.Values.Count(w => CityWorks.WishIn(G, w, q => at.GetValueOrDefault(q, "")) == CityWorks.Wish.Met); if (met == 5) glad ??= new(at); if (met is > 0 and < 4) sad ??= new(at); return; }
            foreach (var p in led.People) if (!at.ContainsValue(p.Id)) { at[led.Plots[i].Id] = p.Id; Lay(i + 1, at); at.Remove(led.Plots[i].Id); }
        }
        Lay(0, new());
        foreach (var p in led.Plots) CityWorks.ClearPlot(G, p.Id);
        foreach (var p in led.People) CityWorks.Find(G, p.Id);
        foreach (var (q, w) in sad) CityWorks.Settle(G, q, w, out _);
        int met0 = led.People.Count(p => CityWorks.Signs(G, p.Id)); CityWorks.Dawn();
        bool some = CityWorks.HomesFilled(G) == met0 && met0 < 5;
        foreach (var (q, w) in glad) CityWorks.Settle(G, q, w, out _);
        CityWorks.Dawn(); CityWorks.Dawn();
        Check(some && CityWorks.BlockFull(G), "block on Ledger Row only those who have what they asked for move in at dawn; with everybody pleased the whole row rises", $"some={some} met={met0} full={CityWorks.BlockFull(G)}", "block");

        bool stand = CityWorks.Vigil(Gd, "n1") && !CityWorks.ClearPlot(Gd, "n1") && !CityWorks.ClearPlot(Gd, "n1", burnt: true) && CityWorks.ClearPlot(Gd, "n1", force: true) && !CityWorks.Vigil(Gd, "n1");
        var ring = CityWorks.DistrictCount("lumen_ring"); var spine = CityWorks.DistrictCount("citadel_spine");
        Check(stand && ring == (1, 5, 2) && spine == (0, 5, 4) && CityWorks.Blocks.Select(b => b.District).Distinct().Count() == 9, "block a cut root in Old Guard Close isn't dead until it has been stood over; every district of the city has a block, and counts its homes and roots", $"stand={stand} ring={ring} spine={spine}", "block");

        // ---- each new block can please everybody at once (or everybody who has a plot), and its people come from other places
        var sums = new List<string>(); bool please = true;
        foreach (var b in CityWorks.Blocks.Where(b => b.Id != "tallow_lane"))
        {
            int good = 0, all = 0; var at = new Dictionary<string, string>();
            void Try(int i)
            {
                if (i == b.Plots.Count) { all++; if (at.Values.All(w => CityWorks.WishIn(b.Id, w, q => at.GetValueOrDefault(q, "")) == CityWorks.Wish.Met)) good++; return; }
                foreach (var p in b.People) if (!at.ContainsValue(p.Id)) { at[b.Plots[i].Id] = p.Id; Try(i + 1); at.Remove(b.Plots[i].Id); }
            }
            Try(0);
            sums.Add($"{b.Id} {good}/{all}"); please &= good >= 2 && good * 5 < all;
        }
        CityWorks.Find("tallow_lane", "dov");
        string odette0 = CityWorks.BlockTalkOf(H, "odette");
        foreach (var (plot, who) in new[] { ("n1", "dov"), ("s1", "janek"), ("n2", "betka") }) { CityWorks.ClearPlot("tallow_lane", plot); CityWorks.Find("tallow_lane", who); CityWorks.Settle("tallow_lane", plot, who, out _); }
        CityWorks.Dawn();
        bool across = odette0 == "wb_odette_no" && (CityWorks.BlockTalkOf(H, "odette") is "wb_odette_lost" or "wb_odette_word");
        Check(please && across, "block every new block has layouts that meet every wish, few enough to look for; and one of its people waits for another street to last", $"{string.Join("  ", sums)} across={across} ({odette0})", "block");

        // ---- the district: stages, packs that leave, more people about
        bool dust = CityWorks.DistrictStage("dustveil") == 2 && grew.Contains("dustveil:1") && grew.Contains("dustveil:2") && !grew.Contains("dustveil:3") && CityWorks.PackGone("dustveil", "dust_night") && !CityWorks.PackGone("dustveil", "dust_stalkers");
        foreach (var p in CityWorks.BlockOf(K).Plots) CityWorks.ClearPlot(K, p.Id);
        foreach (var (plot, who) in CityWorks.BlockOf(K).Plots.Zip(CityWorks.BlockOf(K).People, (p, w) => (p.Id, w.Id))) { CityWorks.Find(K, who); CityWorks.Settle(K, plot, who, out _); }
        CityWorks.Dawn();
        bool whole = CityWorks.DistrictStage("dustveil") == 3 && grew.Count(g => g == "dustveil:3") == 1 && CityWorks.PackGone("dustveil", "dust_stalkers") && CityWorks.DistrictHomes("dustveil") == (10, 10);
        bool other = CityWorks.DistrictStage("parkside") == 0 && CityWorks.DistrictStage("inkward") == 0 && !CityWorks.PackGone("inkward", "ink_cell");
        var packs = BlockJson("res://data/world/street_dangers.json").GetProperty("packs").EnumerateArray().ToDictionary(p => p.GetProperty("id").GetString(), p => p.GetProperty("district").GetString());
        bool named = CityWorks.Quarters.All(q => q.Quiet.Values.SelectMany(v => v).All(id => packs.GetValueOrDefault(id) == q.Id));
        Check(dust && whole && other && named, "block a district comes back in stages as its blocks fill: street packs leave it for good, and each stage is told once", $"dust={dust} whole={whole} other={other} named={named} grew={string.Join(",", grew)}", "block");
        CityWorks.BlockChanged -= Heard; CityWorks.DistrictGrew -= Grew;

        // ---- canon: the Restoration mends nothing near a living root
        StoryFlags.Clear();
        var tl = CityWorks.BlockOf("tallow_lane");
        bool near = CityWorks.Blighted(tl.X + 30f, tl.Z), far = !CityWorks.Blighted(286f, -165f);
        foreach (var p in tl.Plots) CityWorks.ClearPlot("tallow_lane", p.Id);
        bool freed = !CityWorks.Blighted(tl.X + 30f, tl.Z);
        Check(near && far && freed, "block corruption holds the King's Restoration off the ground round a living root, and lets go when the last root there dies", $"near={near} far={far} freed={freed}", "block");
    }

    static System.Text.Json.JsonElement BlockJson(string path) => System.Text.Json.JsonDocument.Parse(FileAccess.GetFileAsString(path)).RootElement;

    /// <summary>12/30: the three new blocks standing in the city, their own rules at the root, and the high streets.</summary>
    async Task MoreBlocksWorldTests(RegionKit k)
    {
        StoryFlags.Clear(); WorldState.Set("act", 1); WorldState.Set(Purse.MoneyKey, 1000); CityClock.SkipTo(10f);
        P.Health.Heal(999f);
        for (int i = 0; i < 30; i++) k.Step(0.6f);
        await Frames(2);
        await WordTests(k);
        // ---- where they stand
        var bad = new List<string>();
        var solid = k.GetChildren().OfType<CsgBox3D>().Where(x => x.UseCollision && x.Size.Y > 1f).ToList();
        foreach (var lane in k.CityBlocks)
        {
            var b = lane.Data; string id = b.Id;
            bool Inside(Vector3 at, float r) { var l = lane.ToLocal(at); return Mathf.Abs(l.X) < b.Length * 0.5f + r && Mathf.Abs(l.Z) < b.Width * 0.5f + r; }
            foreach (var box in solid) if (Inside(box.GlobalPosition, Mathf.Min(box.Size.X, box.Size.Z) * 0.5f)) bad.Add($"{id}: {box.Name}");
            foreach (var s in k.Spots) if (!s.Id.StartsWith("block_") && Inside(s.At, 0f)) bad.Add($"{id}: talk {s.Id}");
            foreach (var o in k.CityBlocks) if (o != lane && (o.GlobalPosition - lane.GlobalPosition).Length() < (b.Length + o.Data.Length) * 0.5f + 6f) bad.Add($"{id}: {o.Data.Id}");
            foreach (var (street, path) in k.HeartStreetPaths) for (int i = 0; i + 1 < path.Count; i++) for (float t = 0f; t <= 1f; t += 0.05f) if (Inside(path[i].Lerp(path[i + 1], t), 8f)) { bad.Add($"{id}: street {street}"); break; }
            if (b.X * b.X + b.Z * b.Z > 520f * 520f) bad.Add($"{id}: past the wall");
            foreach (var p in lane.People)
                if (WorldRoofOver(WorldHome.Level, p.Lost + Vector3.Up) || p.Def.District.Length > 0 && (p.Def.District == "lumen_ring" ? (p.Lost - k.CityCentre).Length() is < 80f or > 132f : k.CityDistrictOf(p.Lost) != p.Def.District)) bad.Add($"{id}: {p.Def.Id} at {k.CityDistrictOf(p.Lost)}");
            foreach (var n in lane.Plots) if (Mathf.Abs(n.Def.X) + 6f > b.Length * 0.5f + 1f || Mathf.Abs(n.Def.Z) > b.Width * 0.5f) bad.Add($"{id}: plot {n.Def.Id} hangs over");
        }
        Check(k.CityBlocks.Count == 11 && bad.Count == 0, "block all eleven blocks stand on open ground in their districts, clear of houses and high streets, with their people out where they were last seen", $"blocks={k.CityBlocks.Count} {string.Join("; ", bad.Distinct().Take(12))}", "block");

        // ---- a street with roots lies wrecked; the dawn after the last one dies it is mended
        var walk = k.CityBlocks.First(x => x.Data.Id == "hemp_walk"); var court = k.CityBlocks.First(x => x.Data.Id == "kiln_court"); var row = k.CityBlocks.First(x => x.Data.Id == "elbow_row");
        bool wrecked = !walk.LaneMended;
        foreach (var n in walk.Plots) CityWorks.ClearPlot("hemp_walk", n.Def.Id);
        CityWorks.Dawn();
        for (int i = 0; i < 8; i++) k.Step(0.6f);
        Check(wrecked && walk.LaneMended && walk.Plots.All(n => n.Shown == CityWorks.PlotState.Cleared), "block a street stays wrecked while a root lives on it, and the first dawn without one mends it", $"wrecked={wrecked} mended={walk.LaneMended}", "block");

        // ---- the fed root at Kiln Court: cut, it knits shut; burnt, or with the heart dead, it dies
        var s1 = court.Plots.First(n => n.Def.Id == "s1"); var heart = court.Plots.First(n => n.Def.Id == "n2");
        P.TeleportTo(court.ToGlobal(new Vector3(-30f, 0.3f, 0f)), 0f); await Frames(2);
        var root = s1.Root;
        async Task Cut(DistrictBlock lane, DistrictBlock.PlotNode n) { var r = n.Root; for (int i = 0; i < 6 && r is { Broken: false } && n.Root == r; i++) { ElementWorld.Strike(r.GetParent(), 40f, true, P); if (r.Broken) break; } await Frames(3); k.Step(0.1f); await Frames(1); }
        await Cut(court, s1);
        bool knit = !CityWorks.PlotClear("kiln_court", "s1") && s1.Root == root && !root.Broken && root.Hp > 0f && court.LastLine.Contains("knits");
        P.TeleportTo(court.ToGlobal(s1.At + new Vector3(0f, 0.3f, -1f)), 0f); await Frames(1); k.Step(0.1f);
        bool told = court.Prompt.Contains("Fire might");
        root.Ignite(P); await Cut(court, s1);   // alight when the blade finishes it
        bool burnt = CityWorks.PlotClear("kiln_court", "s1");
        P.TeleportTo(court.ToGlobal(new Vector3(-30f, 0.3f, 0f)), 0f); await Frames(1);
        await Cut(court, heart); await Cut(court, court.Plots.First(n => n.Def.Id == "n1"));
        bool slack = CityWorks.PlotClear("kiln_court", "n2") && CityWorks.PlotClear("kiln_court", "n1");
        Check(knit && told && burnt && slack, "block in the court a fed root knits shut behind the blade and says why; fire kills it, and cutting the one behind the kiln frees the rest", $"knit={knit} told={told} ('{court.Prompt}') burnt={burnt} slack={slack} line={court.LastLine}", "block");

        // ---- Vellum Court: the root sinks by day with its guards, and a blade finds it at night
        var vell = k.CityBlocks.First(x => x.Data.Id == "vellum_court"); var orch = k.CityBlocks.First(x => x.Data.Id == "orchard_end"); var yard = k.CityBlocks.First(x => x.Data.Id == "hammer_yard");
        var v1 = vell.Plots[0];
        CityClock.SkipTo(12f); P.TeleportTo(vell.ToGlobal(v1.At + new Vector3(0f, 0.3f, 9f)), 0f); await Frames(2);
        k.Talk.Through(); for (int i = 0; i < 3; i++) k.Step(0.6f); await Frames(130);
        float depth = ((Node3D)v1.Root.GetParent()).Position.Y;
        bool under = v1.Sunk && depth < -3f && v1.Guards.Count == 0;
        P.TeleportTo(vell.ToGlobal(v1.At + new Vector3(0f, 0.3f, 1f)), 0f); await Frames(1); k.Step(0.1f); under &= vell.Prompt.Contains("after dark");
        P.TeleportTo(vell.ToGlobal(v1.At + new Vector3(0f, 0.3f, 9f)), 0f); await Frames(1);
        CityClock.SkipTo(22f); for (int i = 0; i < 3; i++) k.Step(0.6f); await Frames(130);
        bool upAgain = !v1.Sunk && Mathf.Abs(((Node3D)v1.Root.GetParent()).Position.Y) < 0.01f && v1.Guards.Count == 2;
        await Cut(vell, v1);
        bool nightCut = CityWorks.PlotClear("vellum_court", "n1");
        CityClock.SkipTo(10f);
        Check(under && upAgain && nightCut, "block in Vellum Court the roots and their guards go under the paving by day and say so; after dark they come up and can be cut", $"under={under} depth={depth:0.0} up={upAgain} guards={v1.Guards.Count} cut={nightCut} prompt='{vell.Prompt}'", "block");

        // ---- Orchard End: too slow, it knits; quick enough, the pair dies
        var o1 = orch.Plots.First(n => n.Def.Id == "n1"); var o2 = orch.Plots.First(n => n.Def.Id == "s1");
        P.TeleportTo(orch.ToGlobal(new Vector3(-30f, 0.3f, 0f)), 0f); await Frames(2); k.Step(0.1f); k.Talk.Through();
        await Cut(orch, o1);
        bool hangs = o1.Root.Broken && o1.Open > 0f && !CityWorks.PlotClear("orchard_end", "n1") && orch.LastLine.Contains("twin");
        for (int i = 0; i < Shared.Constants.BlockTwinSeconds + 2; i++) k.Step(1f);
        bool knits = !o1.Root.Broken && o1.Open < 0f && orch.LastLine.Contains("Too slow");
        await Cut(orch, o1); await Cut(orch, o2); k.Step(0.1f); k.Step(0.1f);
        bool both = CityWorks.PlotClear("orchard_end", "n1") && CityWorks.PlotClear("orchard_end", "s1") && o1.Shown == CityWorks.PlotState.Cleared && o2.Shown == CityWorks.PlotState.Cleared;
        Check(hangs && knits && both, "block on Orchard End a cut root knits shut unless its twin across the lane is cut in time", $"hangs={hangs} knits={knits} both={both} line={orch.LastLine}", "block");

        // ---- Wick Lane: the dark root closes over a cut; Old Guard Close: a cut root is held, or lost
        var wick = k.CityBlocks.First(x => x.Data.Id == "wick_lane"); var close = k.CityBlocks.First(x => x.Data.Id == "old_guard_close");
        var w2 = wick.Plots.First(n => n.Def.Id == "n2"); var c1 = close.Plots.First(n => n.Def.Id == "n1");
        P.TeleportTo(wick.ToGlobal(w2.At + new Vector3(0f, 0.3f, 1f)), 0f); await Frames(2); k.Talk.Through(); k.Step(0.1f);
        bool darkSay = wick.Prompt.Contains("in the dark");
        ElementWorld.Strike(w2.Root.GetParent(), 5f, true, P); await Frames(1); k.Step(0.6f); k.Step(0.6f);   // its guards have come, and said so
        await Cut(wick, w2);
        bool closes = darkSay && !w2.Root.Broken && !CityWorks.PlotClear("wick_lane", "n2") && wick.LastLine.Contains("In the dark this root heals");
        Check(closes, "block on Wick Lane a root beyond the light closes over the cut, and says what it needs", $"closes={closes} prompt='{wick.Prompt}' line={wick.LastLine}", "block");
        P.TeleportTo(close.ToGlobal(c1.At + new Vector3(0f, 0.3f, 2f)), 0f); await Frames(2); k.Talk.Through(); k.Step(0.1f);
        await Cut(close, c1);
        bool holds = c1.Root.Broken && c1.Hold > 0f && !CityWorks.PlotClear("old_guard_close", "n1") && c1.Guards.Count >= 2 && close.Prompt.Contains("Hold this ground");
        P.TeleportTo(close.ToGlobal(c1.At + new Vector3(0f, 0.3f, 20f)), 0f); await Frames(1); for (int i = 0; i < 6; i++) k.Step(0.6f);
        bool lostIt = !c1.Root.Broken && c1.Hold < 0f && close.LastLine.Contains("grows back");
        P.TeleportTo(close.ToGlobal(c1.At + new Vector3(0f, 0.3f, 2f)), 0f); await Frames(2); await Cut(close, c1);
        for (int i = 0; i < Shared.Constants.BlockVigilSeconds + 2; i++) k.Step(1f);
        Check(holds && lostIt && CityWorks.PlotClear("old_guard_close", "n1"), "block in Old Guard Close a cut root calls its guards back and has to be stood over: walk away and it grows again, stay and it dies", $"holds={holds} lost={lostIt} clear={CityWorks.PlotClear("old_guard_close", "n1")} line={close.LastLine}", "block");

        // ---- a root that is struck calls its guards whatever the street is doing; creeping ground goes back while the player stands there
        var tal = k.CityBlocks.First(x => x.Data.Id == "tallow_lane"); var t1 = tal.Plots.First(n => n.Def.Id == "n1");
        P.TeleportTo(tal.ToGlobal(t1.At + new Vector3(0f, 0.3f, 1f)), 0f); await Frames(2); k.Talk.Through(); k.Step(0.1f);
        k.Step(0.6f); k.Step(0.6f); bool quiet = t1.Guards.Count == 0;
        ElementWorld.Strike(t1.Root.GetParent(), 10f, true, P); await Frames(1); k.Step(0.6f); k.Step(0.6f);
        bool called = t1.Guards.Count == t1.Def.Guards.Length;
        StoryFlags.ClearPrefix("works.block.hemp_walk."); StoryFlags.ClearPrefix(WorldState.ValuePrefix + "works.block.hemp_walk.");
        for (int i = 0; i < 6; i++) k.Step(0.6f);
        var h1 = walk.Plots.First(n => n.Def.Id == "n1");
        P.TeleportTo(walk.ToGlobal(new Vector3(-24f, 0.3f, 0f)), 0f); await Frames(2); k.Talk.Through();
        CityWorks.ClearPlot("hemp_walk", "n1"); for (int i = 0; i < 3; i++) k.Step(0.6f);
        bool counts = h1.Creep > 0f && CityWorks.PlotClear("hemp_walk", "n1");
        for (int i = 0; i < Shared.Constants.BlockCreepSeconds / 0.6f + 4; i++) k.Step(0.6f);
        bool took2 = !CityWorks.PlotClear("hemp_walk", "n1");
        foreach (var n in walk.Plots) CityWorks.ClearPlot("hemp_walk", n.Def.Id);
        Check(quiet && called && counts && took2, "block a struck root calls its guards at once; on Hemp Walk clean ground nobody was given goes back to the root beside it while the player is there", $"quiet={quiet} called={called} ({t1.Guards.Count}) counts={counts} took={took2}", "block");

        // ---- Hammer Yard, and the far districts dressed
        foreach (var b in new[] { "hammer_yard", "orchard_end", "vellum_court", "wick_lane", "ledger_row", "livery_row", "old_guard_close" })
        {
            var x = CityWorks.BlockOf(b);
            WorldState.Set(Purse.MoneyKey, 1000);
            foreach (var p in x.Plots) { CityWorks.ClearPlot(b, p.Id, force: true); if (x.Deed > 0) CityWorks.BuyDeed(b, p.Id, out _); }
            if (x.Rule == "petition") continue;   // people who won't sign: that one is filled in the rules test
            for (int i = 0; i < x.Plots.Count; i++) { CityWorks.Find(b, x.People[i].Id); CityWorks.Settle(b, x.Plots[i].Id, x.People[i].Id, out _); }
        }
        CityWorks.Dawn(); CityClock.SkipTo(10f);
        for (int i = 0; i < 24; i++) k.Step(0.6f);
        var far = new[] { "inkward", "parkside", "veinworks", "lumen_ring", "crown_terraces", "citadel_spine" }.Select(id => k.Dresses.FirstOrDefault(x => x.Data.Id == id)).ToList();
        bool risen = yard.Plots.All(n => n.Shown == CityWorks.PlotState.Standing) && yard.LaneStage == 5 && yard.LastLine.Contains("No root");
        bool dressed3 = far.All(x => x is { Stage: 3 });
        var filled = new[] { vell, orch, yard, wick, close, k.CityBlocks.First(x => x.Data.Id == "livery_row") };
        var wander = new HashSet<string>();
        for (int i = 0; i < 500; i++) { k.Step(0.1f); foreach (var l in filled) foreach (var p in l.People) if (!l.AtHome(p) && (Mathf.Abs(p.Pos.X) > l.Data.Length * 0.5f || Mathf.Abs(p.Pos.Z) > l.Data.Plots.Max(q => Mathf.Abs(q.Z)) - 4.5f || p.Pos.Length() < 1.7f)) wander.Add(l.Data.Id + "/" + p.Def.Id); }
        await Frames(3);
        int most = filled.Max(l => l.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().Where(m => m.Name == "Merged").Sum(m => m.Mesh.GetSurfaceCount()));
        Check(yard.Plots.All(n => n.Shown == CityWorks.PlotState.Standing) && yard.LaneStage == 5 && dressed3 && wander.Count == 0 && most < 160, "block the far blocks fill and their people keep to their streets; Inkward, Parkside, the Veinworks, the Ring, the Terraces and the Citadel are dressed as whole districts",
            $"yard={risen} line={yard.LastLine} dressed={string.Join(",", far.Select(x => x?.Stage))} astray={string.Join(",", wander)} surfaces={most}", "block");

        // ---- the row full: the lodger lives there too, and the page swaps them in
        foreach (var n in row.Plots) CityWorks.ClearPlot("elbow_row", n.Def.Id);
        foreach (var p in row.People) CityWorks.Find("elbow_row", p.Def.Id);
        for (int i = 0; i < 5; i++) CityWorks.Settle("elbow_row", row.Plots[i].Def.Id, row.People[i].Def.Id, out _);
        CityWorks.Dawn();
        for (int i = 0; i < 8; i++) k.Step(0.6f);
        var cobbler = row.People[5];
        bool lives = cobbler.Where == "home" && row.LaneStage == 5;
        var page = P.PauseUi?.BlockUi; page?.Open(P, "elbow_row", "n1");
        bool offer = page != null && page.Rows.Contains("settle:dunstan") && page.Take("settle:dunstan"); page?.Close();
        k.Step(0.6f); k.Step(0.6f);
        bool swap = row.People[0].Where == "home" && CityWorks.PlotWho("elbow_row", "n1") == "dunstan" && row.Plots[0].Who == "dunstan";
        Check(lives && offer && swap, "block on Elbow Row the sixth neighbour lives with a host, and the page gives them a plot", $"lives={lives} ({cobbler.Where}) offer={offer} swap={swap} rows={string.Join(",", page?.Rows ?? new())}", "block");

        // ---- neighbours stay on their streets
        P.TeleportTo(row.ToGlobal(new Vector3(-30f, 0.3f, 0f)), 0f); await Frames(1); k.Talk.Through();
        foreach (var n in court.Plots) CityWorks.ClearPlot("kiln_court", n.Def.Id);
        for (int i = 0; i < 5; i++) { CityWorks.Find("kiln_court", court.People[i].Def.Id); CityWorks.Settle("kiln_court", court.Plots[i].Def.Id, court.People[i].Def.Id, out _); CityWorks.Find("hemp_walk", walk.People[i].Def.Id); CityWorks.Settle("hemp_walk", walk.Plots[i].Def.Id, walk.People[i].Def.Id, out _); }
        CityWorks.Dawn(); CityClock.SkipTo(10f);
        for (int i = 0; i < 8; i++) k.Step(0.6f);
        var astray = new HashSet<string>(); var lanes = new[] { walk, court, row };
        for (int i = 0; i < 600; i++) { k.Step(0.1f); foreach (var l in lanes) foreach (var p in l.People) if (!l.AtHome(p) && (Mathf.Abs(p.Pos.X) > l.Data.Length * 0.5f || Mathf.Abs(p.Pos.Z) > l.Data.Plots.Max(q => Mathf.Abs(q.Z)) - 4.5f || p.Pos.Length() < 1.7f)) astray.Add(l.Data.Id + "/" + p.Def.Id + p.Pos.Snapped(0.1f)); }
        await Frames(3);   // rebuilt pieces are gone
        var dress = k.Dresses.FirstOrDefault(x => x.Data.Id == "dustveil"); var warren = k.Dresses.FirstOrDefault(x => x.Data.Id == "warrenrow");
        int draws = lanes.Max(l => l.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().Where(m => m.Name == "Merged").Sum(m => m.Mesh.GetSurfaceCount()));
        int dressed = dress?.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().Where(m => m.Name == "Merged").Sum(m => m.Mesh.GetSurfaceCount()) ?? 0;
        Check(astray.Count == 0 && draws < 160, "block neighbours on the new blocks walk their rounds on their own street, round its middle", $"astray={string.Join(",", astray)} merged surfaces={draws}", "block");
        Check(dress is { Stage: 3 } && warren is { Stage: 1 } && dress.LastLine.Contains("Dustveil") && dressed is > 0 and < 40 && RegionKit.NewsNow().Any(n => n.Kind == "district_whole"), "block the high streets show it: Dustveil's is dressed as a whole district, Warrenrow's is still dark beyond its first lamps",
            $"dust={dress?.Stage} warren={warren?.Stage} surfaces={dressed} line={dress?.LastLine}", "block");

        // ---- the city sheet of the map: every district's share and where its roots live, in marks and in words
        var map = UI.MapPage.Make(); AddChild(map); await Frames(1); map.Open(); await Frames(2);
        bool sheet = map.City && map.Draws > 0 && map.About.Contains("Dustveil: 100% restored. Every house has somebody in it.") && map.About.Contains("Warrenrow: ") && map.About.Contains("on Tallow Lane.") == false && map.About.Contains("Tallow Lane.");
        string words = map.About; int d0 = map.Draws;
        map.TurnButton.EmitSignal(BaseButton.SignalName.Pressed); await Frames(2);
        bool turned = !map.City && map.Draws > d0 && !map.About.Contains("restored");
        map.TurnButton.EmitSignal(BaseButton.SignalName.Pressed); await Frames(1);
        await MapUpClose(map);
        map.QueueFree();
        Check(sheet && turned, "block inside the city the map opens on the city sheet: each district's restored share and which streets still have living roots; one button turns it to the whole world", $"sheet={sheet} turned={turned} words={words.Replace("\n", " / ")}", "block");

        // ---- the Restoration, for real: a city piece broken near a living root stays broken over the dawn
        bool At(float x, float z) => ElementLedger.Corrupted?.Invoke(WorldHome.Level.Data?.Scene ?? "", k.CityCentre + WorldHome.Level.GlobalBasis * new Vector3(x, 0f, z)) ?? false;
        var tl = CityWorks.BlockOf("tallow_lane");
        bool held = At(tl.X, tl.Z) && !At(286f, -165f) && !At(CityWorks.BlockOf("kiln_court").X, CityWorks.BlockOf("kiln_court").Z);
        Check(held, "block the dawn's repairs ask the city's blocks: ground by Tallow Lane's roots is refused, a cleared court's is not", $"held={held}", "block");
    }

    /// <summary>12/31: the map one step closer (a district) and two (a street): the plan is the city as it stands, and the words follow the state.</summary>
    async System.Threading.Tasks.Task MapUpClose(UI.MapPage map)
    {
        async System.Threading.Tasks.Task Survey() { for (int i = 0; i < 40 && !map.Plan.Done; i++) await Frames(1); }
        bool offer = map.CloserButton.Visible && map.CloserButton.Text.StartsWith("LOOK CLOSER AT ");
        var bad = new List<string>(); var seen = new HashSet<string>(); float least = 1f, most = 0f; ulong t0 = Time.GetTicksMsec();
        map.CloserButton.EmitSignal(BaseButton.SignalName.Pressed); await Frames(1);
        for (int i = 0; i < WorldMap.Districts.Count; i++)
        {
            await Survey();
            if (!seen.Add(map.District)) bad.Add("again " + map.District);
            if (!map.Plan.Done || map.Plan.Picture == null) bad.Add("no plan " + map.District);
            least = Mathf.Min(least, map.Plan.Built); most = Mathf.Max(most, map.Plan.Built);
            if (GetViewport().GuiGetFocusOwner() is not Button f || !f.IsVisibleInTree()) bad.Add("no focus " + map.District);
            int streets = CityWorks.Blocks.Count(b => b.District == map.District);
            if (map.Rows.Count < streets || map.TravelButtons.Count > 0) bad.Add($"rows {map.District} {map.Rows.Count}");
            map.CloserButton.EmitSignal(BaseButton.SignalName.Pressed); await Frames(1);
        }
        Check(offer && bad.Count == 0 && seen.Count == WorldMap.Districts.Count && least > 0.02f && most < 0.6f,
            "block from the city sheet every district can be looked at up close, one button after another, on a plan surveyed from the houses that stand there", $"offer={offer} bad={string.Join(",", bad)} built={least:0.000}-{most:0.000} ms={Time.GetTicksMsec() - t0}", "block");

        // a street: what its roots do, who is ready, who is still out there and where
        bool look = map.Look("warrenrow", "tallow_lane"); await Frames(1);
        string lane = map.About; bool wrong = map.Look("dustveil", "tallow_lane");
        CityWorks.Find("hemp_walk", "ines"); map.Look("warrenrow", "hemp_walk"); await Survey();
        string walk = map.About; float street = map.Plan.Built;
        bool full = CityWorks.BlockFull("kiln_court"); map.Look("dustveil", "kiln_court"); string court = map.About;
        bool back = map.StepOut() && map.District == "dustveil" && map.Street == "" && map.StepOut() && map.City && map.District == "" && !map.StepOut();
        Check(look && !wrong && full && !court.Contains("root") && court.Contains("5 of 5") && walk.Contains("5 of 5") && lane.Contains("houses lived in") && back && street > 0.05f,
            "block one street up close: its homes, the rule its roots follow while any lives, and who is still looking for a home; stepping out goes street, district, city", $"look={look} wrong={wrong} full={full} back={back} built={street:0.000} lane={lane.Replace("\n", " / ")} walk={walk.Replace("\n", " / ")} court={court.Replace("\n", " / ")}", "block");

        var asked = CityWorks.Blocks.Select(b => (b, l: UI.MapPage.StreetLines(b.Id))).ToList();
        var silent = asked.Where(x => CityWorks.PlotsClear(x.b.Id) < x.b.Plots.Count && x.l.Count < 2).Select(x => x.b.Id).ToList();
        bool waits = UI.MapPage.SeenIn("lumen_ring").All(x => UI.MapPage.PersonKnown(x.Block, x.Who) && !CityWorks.Found(x.Block.Id, x.Who.Id));
        int before = UI.MapPage.SeenIn("civic_heart").Count(); CityWorks.Find("ledger_row", CityWorks.BlockOf("ledger_row").People[0].Id); int after = UI.MapPage.SeenIn("civic_heart").Count();
        Check(silent.Count == 0 && waits, "block the map says the rule of every street that still has a root, and marks only people the player has been told about", $"silent={string.Join(",", silent)} waits={waits} heart {before}->{after}", "block");
    }
}
