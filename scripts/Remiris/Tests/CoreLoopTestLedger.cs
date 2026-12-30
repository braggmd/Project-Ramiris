using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Story;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>v9 world chemistry (OPTION, 12/03): what the elements did to a place survives save, quit and reload, the
/// player being away (regrowth, thaw), the King's Restoration at dawn, and is gone in a new life (ElementLedger).</summary>
public partial class CoreLoopTest
{
    static readonly Vector3 LedgerAt = new(-7000f, 0f, 7000f);

    // one small place: a grass field, a pond, a sludge pool, snow, a city crate (owned) and a camp crate (not owned)
    (Node3D root, Breakable city, Breakable camp) LedgerPlace()
    {
        var root = new Node3D { Name = "LedgerPlace" };
        AddChild(root);
        ElementWorld.Paint(LedgerAt + new Vector3(0, 0.02f, 0), new Vector2(12, 12), Surface.Grass, outdoors: true);
        ElementWorld.Paint(LedgerAt + new Vector3(20, 0.02f, 0), new Vector2(4, 4), Surface.Water, outdoors: false);
        ElementWorld.Paint(LedgerAt + new Vector3(30, 0.02f, 0), new Vector2(3, 3), Surface.Sludge, outdoors: false);
        ElementWorld.Paint(LedgerAt + new Vector3(40, 0.02f, 0), new Vector2(3, 3), Surface.Snow, outdoors: false);
        Breakable Crate(string name, float x, bool owned)
        {
            var box = new CsgBox3D { Name = name, Size = new Vector3(1, 1, 1), UseCollision = true };
            root.AddChild(box);
            box.GlobalPosition = LedgerAt + new Vector3(x, 0.5f, 20f);
            var b = new Breakable { Name = "Breakable", Mat = StructMat.Timber, Owned = owned };
            box.AddChild(b);
            return b;
        }
        return (root, Crate("CityCrate", 0f, true), Crate("CampCrate", 4f, false));
    }

    async Task<(Node3D root, Breakable city, Breakable camp)> Reload(List<string> flags, Node3D old, float away = 0f)
    {
        old.QueueFree();   // the scene goes: the place is written as it leaves
        await Frames(1);
        ElementWorld.Reset();
        // played elsewhere for a while, then saved there
        if (away > 0f) { ElementLedger.Advance(away); ElementLedger.Flush(); flags = StoryFlags.All.ToList(); }
        StoryFlags.Load(flags);   // Continue: the save's flags come back
        var p = LedgerPlace();
        await Frames(1);
        ElementLedger.Enter("ledger_test", p.root);
        return p;
    }

    async Task ElementLedgerTests()
    {
        var keep = StoryFlags.All.ToList();
        ElementLedger.Enabled = true;
        ElementWorld.Reset();
        StoryFlags.ClearPrefix(WorldState.ValuePrefix + ElementLedger.Prefix);
        int daySaved = WorldState.GetInt("time.dawn_day", 0);
        var p = LedgerPlace();
        await Frames(1);
        try
        {
            ElementLedger.Enter("ledger_test", p.root);
            var field = LedgerAt + new Vector3(0, 0.05f, 0);
            ElementWorld.ApplyStimulusAt(field, Stimulus.Heat, 1.5f, 1.5f, P);
            for (int i = 0; i < 400 && ElementWorld.Grid.BurningCount > 0; i++) ElementWorld.Step(0.1f);
            int ash = ElementWorld.Grid.In(field, 8f).Count(c => c.Now == Surface.Ash);
            ElementWorld.ApplyStimulusAt(LedgerAt + new Vector3(20, 0.05f, 0), Stimulus.Cold, 1.5f, 2.5f, P);
            for (int i = 0; i < 3; i++) ElementWorld.ApplyStimulusAt(LedgerAt + new Vector3(30, 0.05f, 0), Stimulus.Wet, 1f, 2f, P);
            ElementWorld.ApplyStimulusAt(LedgerAt + new Vector3(40, 0.05f, 0), Stimulus.Heat, 1f, 2f, P);
            p.city.Break(); p.camp.Break();
            ElementLedger.Flush();   // what SaveSystem.Capture does before every save
            var save = StoryFlags.All.ToList();
            string row = WorldState.Get(ElementLedger.Prefix + "ledger_test");
            bool written = row.Length > 0 && save.Any(f => f.StartsWith(WorldState.ValuePrefix + ElementLedger.ClockKey + "="));

            // ---- save, quit, reload: the burn, the ice, the clean pool, the melted snow and both crates come back, quietly
            var events = ElementWorld.Events;
            p = await Reload(save, p.root);
            int ashBack = ElementWorld.Grid.In(field, 8f).Count(c => c.Now == Surface.Ash && c.Regrow > 0f);
            bool ice = ElementWorld.Slippery(LedgerAt + new Vector3(20, 0.05f, 0));
            bool clean = ElementWorld.CellAt(LedgerAt + new Vector3(30, 0.05f, 0)) is { Cleaned: true, Now: Surface.Water };
            bool mud = ElementWorld.CellAt(LedgerAt + new Vector3(40, 0.05f, 0)) is { Now: Surface.Mud, Base: Surface.Snow };
            bool crates = p.city.Broken && p.camp.Broken;
            bool quiet = ElementWorld.Events == 0 || ElementWorld.Recent.All(e => e.Kind != ElementEventKind.StructureBreak);
            Check(written && ash > 20 && ashBack == ash && ice && clean && mud && crates && quiet,
                "chemistry saves a place's burnt field (with its regrowth time), frozen pond, washed sludge, melted snow and broken crates go into the save's flags and come back on reload, quietly (no break events)",
                $"row={row.Length} chars ash={ash}->{ashBack} ice={ice} clean={clean} mud={mud} crates={crates} quiet={quiet}", "chem");

            // ---- away long enough: the field regrows and the pond thaws while the player is elsewhere
            p = await Reload(null, p.root, ElementTuning.RegrowSeconds + ElementTuning.IceSeconds * 2f + 30f);
            int ashLater = ElementWorld.Grid.In(field, 8f).Count(c => c.Now == Surface.Ash);
            bool thawed = !ElementWorld.Slippery(LedgerAt + new Vector3(20, 0.05f, 0));
            bool stillClean = ElementWorld.CellAt(LedgerAt + new Vector3(30, 0.05f, 0)) is { Cleaned: true };

            // ---- dawn: the King's Restoration stands the city crate again; the camp crate stays broken
            var corrupted = ElementLedger.Corrupted;
            ElementLedger.Corrupted = (place, at) => place == "ledger_test";   // 12/30: near a living root the dawn mends nothing
            ElementLedger.Dawn(daySaved + 1);
            bool heldBack = p.city.Broken;
            ElementLedger.Corrupted = null;
            ElementLedger.Dawn(daySaved + 1);
            ElementLedger.Corrupted = corrupted;
            bool cityLive = heldBack && !p.city.Broken && p.camp.Broken;
            ElementLedger.Flush();
            var afterDawn = StoryFlags.All.ToList();
            p = await Reload(afterDawn, p.root);
            bool cityKept = !p.city.Broken && p.camp.Broken;
            Check(ashLater == 0 && thawed && stillClean && cityLive && cityKept,
                "chemistry saves time away counts: a burnt field regrows and ice thaws on the chemistry clock while the player is elsewhere, washed sludge stays clean, and at dawn the King's Restoration rebuilds city property but not a camp's, and nothing while a living root holds the ground",
                $"ash={ashLater} thawed={thawed} clean={stillClean} dawn={cityLive}/{cityKept}", "chem");

            // ---- a new life (NG+ or New Game clears the flags): the place is whole
            StoryFlags.Clear();
            p.root.QueueFree(); await Frames(1);
            bool noWrite = WorldState.Get(ElementLedger.Prefix + "ledger_test").Length == 0;
            ElementWorld.Reset();
            p = LedgerPlace(); await Frames(1);
            ElementLedger.Enter("ledger_test", p.root);
            bool whole = !p.camp.Broken && ElementWorld.CellAt(LedgerAt + new Vector3(30, 0.05f, 0)) is { Now: Surface.Sludge };

            // ---- size: a 60 m field burnt black packs into a short row
            ElementWorld.Paint(LedgerAt + new Vector3(0, 0.02f, -80f), new Vector2(60, 60), Surface.Grass, outdoors: true);
            foreach (var c in ElementWorld.Grid.In(LedgerAt + new Vector3(0, 0.02f, -80f), 30f).ToList()) ElementWorld.Grid.Load(c, Surface.Ash, ElementTuning.RegrowSeconds);
            ElementLedger.Capture();
            bool small = ElementLedger.LastChars < 3000;
            Check(noWrite && whole && small,
                "chemistry saves a new life (NG+, New Game) starts from a whole world and the old place is not written into it; a 60 m burnt field packs into a few kilobytes",
                $"noWrite={noWrite} whole={whole} big={ElementLedger.LastRows} rows/{ElementLedger.LastChars} chars", "chem");
        }
        finally
        {
            if (IsInstanceValid(p.root)) p.root.QueueFree();
            await Frames(1);
            ElementLedger.Forget();
            ElementWorld.Reset();
            ElementLedger.Enabled = false;
            StoryFlags.Load(keep);
        }
    }
}

/// <summary>v9 world chemistry CPU pass (OPTION, 12/03): the bench's budget, and sleeping cells keep their timing.</summary>
public partial class CoreLoopTest
{
    async Task ElementPerfTests()
    {
        // sleeping cells: a burnt patch regrows on time, a frozen pond thaws on time, a fire beside the ice still melts it
        ElementWorld.Reset();
        var at = new Vector3(-7500f, 0f, 7500f);
        ElementWorld.Paint(at + new Vector3(0, 0.02f, 0), new Vector2(3, 3), Surface.Grass, outdoors: false);
        ElementWorld.ApplyStimulusAt(at + Vector3.Up * 0.05f, Stimulus.Heat, 1.5f, 2f);
        float t = 0f;
        while (ElementWorld.Grid.BurningCount > 0 && t < 60f) { ElementWorld.Step(0.1f); t += 0.1f; }
        var cell = ElementWorld.CellAt(at + Vector3.Up * 0.05f);
        float left = ElementWorld.Grid.RegrowLeft(cell);
        for (int i = 0; i < 100; i++) ElementWorld.Step(0.1f);
        bool asleep = ElementWorld.Grid.Sleeping > 0 && !ElementWorld.Grid.Active.Contains(cell);
        float waited = 10f;
        while (cell.Now == Surface.Ash && waited < left + 5f) { ElementWorld.Step(0.1f); waited += 0.1f; }
        bool onTime = cell.Now == Surface.Grass && Mathf.Abs(waited - left) <= 0.35f;
        var pond = at + new Vector3(10f, 0.02f, 0);
        ElementWorld.Paint(pond, new Vector2(3, 3), Surface.Water, outdoors: false);
        ElementWorld.ApplyStimulusAt(pond + Vector3.Up * 0.03f, Stimulus.Cold, 1f, 2f);
        var ice = ElementWorld.CellAt(pond + Vector3.Up * 0.03f);
        for (int i = 0; i < 30; i++) ElementWorld.Step(0.1f);
        float iceLeft = ElementWorld.Grid.IceLeftOf(ice);
        float w2 = 3f;
        while (ice.Now == Surface.Ice && w2 < iceLeft + 10f) { ElementWorld.Step(0.1f); w2 += 0.1f; }
        bool thawOnTime = ice.Now == Surface.Water && Mathf.Abs((w2 - 3f) - iceLeft) <= 0.35f;
        ElementWorld.Reset();
        Check(asleep && onTime && thawOnTime,
            "chemistry CPU a burnt patch and a frozen pond sleep out of the tick while only their timers run, and still regrow and thaw on time",
            $"asleep={asleep} regrow={waited:0.0}/{left:0.0} thaw={w2 - 3f:0.0}/{iceLeft:0.0}", "chem");

        // the budget: big grass fire, then a storm, two players casting, 40 bodies (shorter run than the bench)
        var r = ElementPerf.Run(this, fireSeconds: 15f, stormSeconds: 15f);
        await Frames(1);
        Check(r.MeanMs <= ElementPerf.BudgetMeanMs && r.P99Ms <= ElementPerf.BudgetPeakMs && r.PeakBurning <= ElementTuning.MaxBurning && r.Strikes > 20,
            $"chemistry CPU a wind-driven grass fire 300 m across then a storm, two players casting and 40 bodies stays inside the budget: mean <= {ElementPerf.BudgetMeanMs} ms and the worst 1% <= {ElementPerf.BudgetPeakMs} ms per frame, fire capped at {ElementTuning.MaxBurning} cells",
            r.ToString(), "chem");
    }
}

/// <summary>v9 VFX (OPTION, 12/03): the world's effects are built at level load, not on the first fire.</summary>
public partial class CoreLoopTest
{
    async Task VfxPrewarmTests()
    {
        var fx = Remiris.Vfx.VfxDirector.Instance;
        if (fx == null) { Check(false, "vfx prewarm needs the director", "none", "vfx"); return; }
        fx.Prewarm();
        bool all = Remiris.Vfx.VfxDirector.WorldIds.All(id => fx.PoolSize(id) >= 1);
        var sizes = Remiris.Vfx.VfxDirector.WorldIds.ToDictionary(id => id, fx.PoolSize);
        var sw = System.Diagnostics.Stopwatch.StartNew();
        fx.Play("ds_wood_burnt", new Vector3(5000f, 0f, 5300f));
        fx.Play("fx_ice_shatter", new Vector3(5000f, 0f, 5310f));
        sw.Stop();
        bool reused = fx.PoolSize("ds_wood_burnt") == sizes["ds_wood_burnt"] && fx.PoolSize("fx_ice_shatter") == sizes["fx_ice_shatter"];
        bool again = fx.Prewarm() == 0;
        fx.Clear();
        await Frames(1);
        Check(all && reused && again && sw.Elapsed.TotalMilliseconds < 5.0,
            "vfx prewarm: at level load every world effect (fires, steam, live water and metal, shatters, blasts, the destruction stages) has an emitter built, so the first break plays from the pool without building one",
            $"all={all} reused={reused} again={again} firstPlay={sw.Elapsed.TotalMilliseconds:0.00} ms", "vfx");
    }
}
