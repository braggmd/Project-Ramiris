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
        Check(CityWorks.PlotClear(B, "n2") && swings is > 1 and < 30, "block the weapon in hand cuts a root down in a handful of swings", $"clear={CityWorks.PlotClear(B, "n2")} swings={swings} frames={frames} at={lane.ToLocal(P.GlobalPosition)} hp={n2.Root?.Hp} strikes={P.Combat.WorldStrikes} guards={n2.Guards.Count} yaw={P.GlobalRotation.Y - lane.GlobalRotation.Y:0.00} dead={P.Health?.IsDead}", "block");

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
        bool grows = string.Join(" ", stages) == "2:1 3:1 4:2 5:2 6:3" && StoryFlags.Has($"works.block.{B}.full") && b.People.All(p => CityWorks.WishOf(B, p.Id) == CityWorks.Wish.Met)
                     && RegionKit.NewsNow().Any(n => n.Kind == "lane_full");
        Go(new Vector3(-34f, 0f, 0f)); await Frames(1);   // out of talking reach, near enough to see them
        k.Talk.Through();
        // they walk their rounds and stay on the lane
        var from = lane.People.Select(p => p.Pos).ToList(); bool stray = false;
        for (int i = 0; i < 900; i++) { k.Step(0.1f); stray |= lane.People.Any(p => Mathf.Abs(p.Pos.X) > b.Length * 0.5f || Mathf.Abs(p.Pos.Z) > 6.4f || p.Pos.Length() < 1.7f); }
        int moved = lane.People.Where((p, i) => p.Pos.DistanceTo(from[i]) > 0.5f).Count();
        StoryFlags.Set("scene.wb_dov_home"); StoryFlags.Set("scene.wb_dov_met");
        bool finish = CityWorks.BlockTalkOf(B, "dov") == "wb_dov_full";
        int draws = lane.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().Where(m => m.Name == "Merged").Sum(m => m.Mesh.GetSurfaceCount());
        Check(night && day && grows && !stray && moved >= 3 && finish && draws < 160, "block neighbours are out by day and behind a lit window at night; the lane changes as homes fill, up to six, and they walk their rounds on it",
            $"night={night} day={day} stages={string.Join(" ", stages)} grows={grows} stray={stray} moved={moved}/6 finish={finish} merged surfaces={draws}", "block");

        WorldHome.Close(plaza); plaza.QueueFree(); WorldHome.Quiet = true;
        await Frames(3);
    }
}
