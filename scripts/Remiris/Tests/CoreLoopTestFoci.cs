using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Field;
using Remiris.Levels;
using Remiris.Shared;
using Remiris.Story;
using Remiris.Systems;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>Plan phase 2 (12/10): foci (the ranged play) and collectibles (glints, relics, the Collector's book). Tag: foci.</summary>
public partial class CoreLoopTest
{
    async Task FociTests()
    {
        if (P == null) return;
        ReleaseAll();
        var flags0 = StoryFlags.All.ToList(); var home = P.GlobalPosition; bool child0 = P.ChildMode;
        if (child0) P.SetChildMode(false);
        bool gating = Labyrinths.Gating; Labyrinths.Gating = false;   // Pyre held without the labyrinth
        var errs = Foci.Validate().Concat(Collectibles.Validate()).ToList();
        Check(errs.Count == 0 && Foci.All.Count >= 16 && Foci.For("pyre").Select(f => f.Shape).Distinct().Count() == 4 && Labyrinths.All.All(l => Foci.For(l.Id).Count() >= 2) && Collectibles.RelicsIn("lower_city").Count() >= 3,
            "foci data: four Pyre foci (scatter, lob, lance, mine), at least two for every other power; the lower city's relic set loads",
            $"errs=[{string.Join(" | ", errs)}] foci={Foci.All.Count}", "foci");

        var C = new Vector3(-300f, 0.05f, 300f);
        var floor = PerfFloor(C, 60f);
        await Place(C, 0f, 8);
        P.Health.Heal(999f); P.DebugIFrames(600f);
        var foes = new List<EnemyAI>();
        EnemyAI Foe(Vector3 off)
        {
            var e = EnemyAI.Spawn(_main, "cultist", C + off, Mathf.Pi);
            e.Health.MaxHealth = 5000f; e.Health.Heal(5000f);
            e.Target = P; e.Freeze_(true);
            foes.Add(e);
            return e;
        }
        async Task Clear() { foreach (var e in foes) if (IsInstanceValid(e)) e.QueueFree(); foes.Clear(); await Frames(3); }
        var cast = P.Caster;
        EnemyAI.GlintsOff = true;

        // ---- bare hand: the plain fireball, no shape
        Foci.Equip("pyre", "");
        int fc0 = cast.FocusCasts;
        var a = Foe(new Vector3(0f, 0f, -7f));
        await Frames(4);
        bool plain = await CastAs(P, Polarity.Thermal, a.GlobalPosition + Vector3.Up) && cast.FocusCasts == fc0;
        await Clear();

        // ---- scatter: a fan hits several foes at once; the cast levels the focus
        Foci.Give("ember_scatter");
        bool held = Foci.Equipped("pyre")?.Id == "ember_scatter";
        var fan = new[] { Foe(new Vector3(0f, 0f, -6f)), Foe(new Vector3(-1.4f, 0f, -6f)), Foe(new Vector3(1.4f, 0f, -6f)) };
        await Frames(4);
        float before = fan.Sum(f => f.Health.Current);
        int xp0 = Foci.Xp("ember_scatter");
        await CastAs(P, Polarity.Thermal, fan[0].GlobalPosition + Vector3.Up);
        float dealt = before - fan.Sum(f => f.Health.Current);
        bool scatter = cast.LastFocusShape == "scatter" && cast.LastFocusHits >= 2 && dealt > 0f && Foci.Xp("ember_scatter") == xp0 + 1;
        string sd = $"hits={cast.LastFocusHits} dealt={dealt:0} xp={Foci.Xp("ember_scatter")}";
        await Clear();
        Check(plain && held && scatter,
            "foci scatter: a bare hand casts the plain fireball; the first focus found is held at once; Ember Fan sprays a fan that hits several foes and counts a use",
            $"plain={plain} held={held} {sd}", "foci");

        // ---- lance: bought with glints; one line through every body, stopped by a wall
        int glints0 = Collectibles.Glints;
        WorldState.Set("glints", 0);   // earlier tags may have picked some up
        string poor = Foci.Buy("cinder_lance");
        Collectibles.TakeGlint("", 130);
        string bought = Foci.Buy("cinder_lance");
        Foci.Equip("pyre", "cinder_lance");
        var line = new[] { Foe(new Vector3(0f, 0f, -5f)), Foe(new Vector3(0f, 0f, -8f)), Foe(new Vector3(0f, 0f, -14f)) };
        var wall = new StaticBody3D { Name = "LanceWall" };
        wall.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(4f, 4f, 0.4f) } });
        _main.AddChild(wall); wall.GlobalPosition = C + new Vector3(0f, 2f, -11f);
        await Frames(4);
        await CastAs(P, Polarity.Thermal, line[1].GlobalPosition + Vector3.Up);
        bool behindSafe = line[2].Health.Current >= 5000f;
        bool lance = poor.StartsWith("Needs") && bought == "" && Collectibles.Glints == 10 && cast.LastFocusShape == "lance" && cast.LastFocusHits == 2 && behindSafe;
        string ld = $"poor='{poor}' bought='{bought}' glints={Collectibles.Glints} hits={cast.LastFocusHits} behind={line[2].Health.Current:0}";
        wall.QueueFree();
        await Clear();
        Check(lance,
            "foci lance: Cinder Lance costs glints (refused when short); its line passes through every foe in it and stops at a wall",
            ld, "foci");

        // ---- lob: an arc onto a group, a burst and burning ground
        Foci.Give("kiln_lob"); Foci.Equip("pyre", "kiln_lob");
        var group = new[] { Foe(new Vector3(0.6f, 0f, -10f)), Foe(new Vector3(-0.6f, 0f, -10.5f)) };
        await Frames(4);
        await CastAs(P, Polarity.Thermal, group[0].GlobalPosition + Vector3.Up * 0.2f);
        for (int i = 0; i < 120 && cast.LastFocusHits < 2; i++) await Frame();
        bool lob = cast.LastFocusShape == "lob" && cast.LastFocusHits >= 2 && HeatWave.All.Count > 0;
        string bd = $"hits={cast.LastFocusHits} heat={HeatWave.All.Count}";
        await Clear();

        // ---- mine: two at most; a foe walking in sets one off
        Foci.Give("ash_mine"); Foci.Equip("pyre", "ash_mine");
        for (int i = 0; i < 3; i++) { await CastAs(P, Polarity.Thermal, C + new Vector3(i - 1f, 0f, -4f)); await Frames(4); }
        int live = cast.Mines.Count(m => IsInstanceValid(m) && !m.Burst);
        var mine = cast.Mines.LastOrDefault(m => IsInstanceValid(m));
        await Frames(45);   // armed
        bool fired = false;
        if (mine != null)
        {
            var walker = Foe(new Vector3(8f, 0f, 0f));
            await Frames(2);
            walker.GlobalPosition = mine.GlobalPosition + Vector3.Right * 0.8f;
            for (int i = 0; i < 30 && IsInstanceValid(mine) && !mine.Burst; i++) await Frame();
            fired = (!IsInstanceValid(mine) || mine.Burst) && cast.LastFocusHits >= 1 && walker.Health.Current < 5000f;
        }
        await Clear();
        Check(lob && live == 2 && fired,
            "foci lob and snare: Kiln Bell's arc bursts on a group and leaves burning ground; Ash Snare keeps two snares at most and one bursts when a foe walks in",
            $"lob {bd} | mines live={live} fired={fired}", "foci");

        // ---- every power (12/10): a labyrinth cleared gives its focus; each power marks what its focus hits its own way
        foreach (var l in Labyrinths.All) Foci.Equip(l.Id, "");
        Labyrinths.Clear("hoarfrost");
        bool won = Foci.Owns("rime_scatter") && Foci.Equipped("hoarfrost")?.Id == "rime_scatter";
        var cold = new[] { Foe(new Vector3(0f, 0f, -6f)), Foe(new Vector3(-1.4f, 0f, -6f)), Foe(new Vector3(1.4f, 0f, -6f)) };
        await Frames(4);
        await CastAs(P, Polarity.Kinetic, cold[0].GlobalPosition + Vector3.Up);
        int chilled = cold.Count(e => e.Host.Has(StatusIds.Chilled) || e.Host.Has(StatusIds.Frozen));
        bool frost = cast.LastFocusShape == "scatter" && cast.LastFocusHits >= 2 && chilled >= 2;
        string fd = $"won={won} hits={cast.LastFocusHits} chilled={chilled} st=[{string.Join(" / ", cold.Select(e => $"{e.Host.Heat:0.00}:{string.Join(",", e.Host.Active.Keys)}:{HeatWave.Chilling(e.GlobalPosition)}:{e.Host.Living}"))}] last={cast.LastFocusShape}";
        await Clear();
        Foci.Give("fork_lance");
        var row = new[] { Foe(new Vector3(0f, 0f, -5f)), Foe(new Vector3(0f, 0f, -9f)) };
        await Frames(4);
        await CastAs(P, Polarity.Electrostatic, row[0].GlobalPosition + Vector3.Up);
        bool volt = cast.LastFocusShape == "lance" && cast.LastFocusHits == 2 && row.All(e => e.Host.Has(StatusIds.Charged));
        string vd = $"hits={cast.LastFocusHits} charged={row.Count(e => e.Host.Has(StatusIds.Charged))}";
        await Clear();
        Foci.Give("dawn_lance");
        var lit = new[] { Foe(new Vector3(0f, 0f, -6f)), Foe(new Vector3(0f, 0f, -11f)) };
        await Frames(4);
        await CastAs(P, Polarity.Luminous, lit[0].GlobalPosition + Vector3.Up);
        bool dawn = cast.LastFocusShape == "lance" && cast.LastFocusHits == 2 && lit.All(e => e.Host.Has(StatusIds.Dazzled));
        string dd = $"hits={cast.LastFocusHits} dazzled={lit.Count(e => e.Host.Has(StatusIds.Dazzled))}";
        await Clear();
        Check(won && frost && volt && dawn,
            "foci for every power: clearing a labyrinth gives the focus in its Keeper room, held at once; Rime Comb's spray chills a crowd, Forked Rod's bolt charges each foe in line, Dawn Needle dazzles each",
            $"frost {fd} | volt {vd} | dawn {dd}", "foci");

        // Aqua's gourd soaks foes and mends a friend in the splash; Draw's weight drops a well; Thrum's stone detunes who walks in
        Foci.Give("tide_lob");
        P.DebugIFrames(0f); P.Health.Damage(30f, null); P.DebugIFrames(600f);
        float hp0 = P.Health.Current;
        var wet = new[] { Foe(new Vector3(0.8f, 0f, -2.6f)), Foe(new Vector3(-0.8f, 0f, -2.8f)) };
        await Frames(4);
        await CastAs(P, Polarity.Aqua, C + new Vector3(0f, 0f, -2.2f));
        for (int i = 0; i < 120 && wet.Count(e => e.Host.Has(StatusIds.Wet)) < 2; i++) await Frame();
        bool aqua = cast.LastFocusShape == "lob" && wet.Count(e => e.Host.Has(StatusIds.Wet)) >= 2 && P.Health.Current > hp0;
        string ad = $"shape={cast.LastFocusShape} hits={cast.LastFocusHits} wet={wet.Count(e => e.Host.Has(StatusIds.Wet))} hp {hp0:0}->{P.Health.Current:0}";
        await Clear();
        Foci.Give("well_lob");
        var heap = new[] { Foe(new Vector3(1f, 0f, -10f)), Foe(new Vector3(-1f, 0f, -10.5f)) };
        await Frames(4);
        await CastAs(P, Polarity.Gravitational, heap[0].GlobalPosition + Vector3.Up * 0.2f);
        int wells0 = cast.FocusWells; bool well = false;
        for (int i = 0; i < 120 && !well; i++) { well = cast.FocusWells > wells0; await Frame(); }
        string wd = $"shape={cast.LastFocusShape} hits={cast.LastFocusHits}";
        await Clear();
        Foci.Give("hum_mine");
        await CastAs(P, Polarity.Resonant, C + new Vector3(0f, 0f, -4f));
        var stone = cast.Mines.LastOrDefault(m => IsInstanceValid(m) && m.Def.Power == "thrum");
        await Frames(45);
        bool thrum = false;
        if (stone != null)
        {
            var w = Foe(new Vector3(8f, 0f, 0f));
            await Frames(2);
            w.GlobalPosition = stone.GlobalPosition + Vector3.Right * 0.8f;
            for (int i = 0; i < 30 && IsInstanceValid(stone) && !stone.Burst; i++) await Frame();
            thrum = w.Host.Has(StatusIds.Detuned);
        }
        await Clear();
        Check(aqua && well && thrum,
            "foci for every power: Tide Gourd soaks foes and mends a friend in the splash, Well Weight drops a short well where it lands, Hum Stone detunes the foe that walks in",
            $"aqua {ad} | well={well} {wd} | thrum={thrum} (stone={stone != null})", "foci");

        // a cast aimed at a wall with a non-bolt power stays plain (fittings keep working); buying waits for the power
        Foci.Give("rain_scatter"); Foci.Equip("aqua", "rain_scatter");
        var wall2 = new StaticBody3D { Name = "FociWall" };
        wall2.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(6f, 4f, 0.4f) } });
        _main.AddChild(wall2); wall2.GlobalPosition = C + new Vector3(0f, 2f, -5f);
        await Frames(3);
        int fcw = cast.FocusCasts;
        await CastAs(P, Polarity.Aqua, C + new Vector3(0f, 1.5f, -4.8f));
        bool plainWall = cast.FocusCasts == fcw;
        wall2.QueueFree();
        Labyrinths.Gating = true;
        WorldState.Set("glints", 999);
        string locked = Foci.Buy("spark_mine");
        Labyrinths.Gating = false;
        WorldState.Set("glints", 0);
        foreach (var l in Labyrinths.All) Foci.Equip(l.Id, "");
        Foci.Equip("pyre", "ember_scatter");
        Check(plainWall && locked.StartsWith("Needs Volt"),
            "foci: Aqua's spray aimed at a wall gives the plain cast back (fittings keep working); a power's bought focus waits until the power is held",
            $"plainWall={plainWall} locked='{locked}'", "foci");

        // ---- levels with use; the HUD card names the held focus
        Foci.Equip("pyre", "ember_scatter");
        WorldState.Set("focus.xp.ember_scatter", 7);
        bool up = Foci.Used("ember_scatter") && Foci.Level("ember_scatter") == 2 && Mathf.IsEqualApprox(Foci.LevelMult("ember_scatter"), 1.08f);
        P.Caster.Assign(Polarity.Thermal, Hand.Right, true);
        bool card = P.HandSlotText(Hand.Right).Contains("Ember Fan");
        Check(up && card,
            "foci level with use (8 hits to level 2, +8% damage a level) and the hand card names the focus held",
            $"up={up} lvl={Foci.Level("ember_scatter")} card='{P.HandSlotText(Hand.Right).Replace("\n", " / ")}'", "foci");

        // ---- collectibles: a glint flies to the player; a placed glint is taken once; a relic set pays a fruit
        int g0 = Collectibles.Glints;
        var gl = new Glint { Id = "test_glint_0" };
        _main.AddChild(gl); gl.GlobalPosition = P.GlobalPosition + new Vector3(2f, 0.8f, 0f);
        for (int i = 0; i < 90 && IsInstanceValid(gl); i++) await Frame();
        bool flew = !IsInstanceValid(gl) && Collectibles.Glints == g0 + 1;
        var again = new Glint { Id = "test_glint_0" };
        _main.AddChild(again); again.GlobalPosition = P.GlobalPosition + new Vector3(6f, 0.8f, 0f);
        await Frames(2);
        bool once = !IsInstanceValid(again) || again.IsQueuedForDeletion();
        int bonus0 = WorldState.GetInt(Growth.FruitBonusKey);
        var set = Collectibles.RelicsIn("lower_city").ToList();
        foreach (var r in set.Take(set.Count - 1)) Collectibles.TakeRelic(r.Id);
        var last = new RelicPickup { Id = set[^1].Id };
        _main.AddChild(last); last.GlobalPosition = P.GlobalPosition + Vector3.Up * 0.8f;
        await Frames(4);
        bool whole = Collectibles.FoundIn("lower_city") == set.Count && WorldState.GetInt(Growth.RelicSetKey + "lower_city") == 1 && last.LastLine.Contains("one more fruit");
        Check(flew && once && whole,
            "collectibles: a glint flies to a player in reach; a placed glint is taken once (saved); the last relic of a region's set grows one more fruit",
            $"flew={flew} once={once} whole={whole} line='{last.LastLine}' bonus0={bonus0}", "foci");

        // ---- fodder shakes glints loose; the Collector's book and the foci screen show it all
        EnemyAI.GlintsOff = false;
        var fod = Foe(new Vector3(0f, 0f, -3f));
        fod.Health.MaxHealth = 10f; fod.Health.Heal(10f);
        await Frames(2);
        int loose0 = GetTree().GetNodesInGroup("pickup").Count;
        fod.Health.Damage(50f, P);
        await Frames(2);
        int loose = GetTree().GetNodesInGroup("pickup").OfType<Glint>().Count(x => x.Loose);
        await Clear();
        var skills = P.PauseUi?.SkillsUi;
        bool pages = false; string pd = "no skills page";
        if (P.PauseUi != null)
        {
            P.PauseUi.Open(); await Frames(2);
            P.PauseUi.SkillsButton.EmitSignal(BaseButton.SignalName.Pressed); await Frames(3);
            skills = P.PauseUi.SkillsUi;
            skills?.OpenFoci(); await Frames(3);
            var fp = skills?.FociUi;
            bool fociRows = fp != null && fp.Rows.Count(r => r.Value.Visible) == 4 && fp.Rows["ember_scatter"].Text.Contains("HELD");
            fp?.ShowPower("hoarfrost"); await Frames(2);
            fociRows = fociRows && fp.Rows["rime_scatter"].Visible && !fp.Rows["ember_scatter"].Visible && fp.Tabs["hoarfrost"].Visible;
            fp?.ShowPower("pyre"); await Frames(2);
            string pick = fp?.Pick("kiln_lob") ?? "x";
            fp?.Close(); await Frames(2);
            skills?.OpenCollector(); await Frames(3);
            var cp = skills?.CollectorUi;
            bool book = cp != null && cp.RegionLabels.TryGetValue("lower_city", out var rl) && rl.Text.Contains("SET WHOLE") && cp.Glints.Text.Contains("Glints");
            cp?.Close(); await Frames(2);
            skills?.Close(); P.PauseUi.Close(); await Frames(3);
            pages = fociRows && pick == "" && Foci.Equipped("pyre")?.Id == "kiln_lob" && book;
            pd = $"rows={fociRows} pick='{pick}' book={book}";
        }
        Check(loose >= Collectibles.FodderMin && pages,
            "collectibles and foci screens: a beaten foe shakes glints loose; Skills > Foci holds a focus; Skills > Collector's book shows glints and each region's relic set",
            $"loose={loose} (pickups before {loose0}) {pd}", "foci");

        foreach (var n in GetTree().GetNodesInGroup("pickup")) if (n is Glint g && g.Loose) g.QueueFree();
        foreach (var m in cast.Mines) if (IsInstanceValid(m)) m.QueueFree();
        EnemyAI.GlintsOff = false;
        Labyrinths.Gating = gating;
        WorldState.Set("glints", glints0);
        floor.QueueFree();
        P.DebugIFrames(0f);
        StoryFlags.Load(flags0);
        if (child0) P.SetChildMode(true);
        P.TeleportTo(home, 0f);
        ReleaseAll();
    }
}

public partial class CoreLoopTest
{
    /// <summary>12/10 glint sinks: the Smith (a grade's materials in glints; foci for sale), the shrine (health, Ramiri,
    /// attuning a held focus), the merchant (Leads to relics). Tag: foci.</summary>
    async Task GlintSinkTests()
    {
        if (P == null) return;
        ReleaseAll();
        var flags0 = StoryFlags.All.ToList();
        var shrine0 = Growth.AtShrine;
        bool gating = Labyrinths.Gating; Labyrinths.Gating = false;
        var errs = GlintSinks.Validate();

        // ---- the Smith: crystal in place of the ore and timber (the marks still paid); foci sold for glints
        string blade = Remiris.Items.ItemDatabase.StreetCleaver;
        WorldState.Set(Smith.GradeKey + blade, 0);
        Purse.Earn(500, "test");
        WorldState.Set("glints", 100);
        int marks0 = Purse.Marks, g0 = Collectibles.Glints, gp = GlintSinks.SmithGlints(Smith.Line.Weapon, 0);
        int ore0 = Remiris.Systems.Items.Count("ore_scrap");
        bool up = Smith.TryUpgrade(blade, Smith.Line.Weapon, out var why, glints: true);
        bool smith = up && Smith.Grade(blade) == 1 && Collectibles.Glints == g0 - gp && Purse.Marks < marks0 && Remiris.Systems.Items.Count("ore_scrap") == ore0;
        WorldState.Set("glints", 0);
        bool poor = !Smith.TryUpgrade(blade, Smith.Line.Weapon, out var why2, glints: true) && why2.Contains("glints");
        bool sells = GlintSinks.SmithFoci().Any(f => f.Id == "cinder_lance");
        var page = new Remiris.UI.SmithPage();
        AddChild(page); await Frames(2);
        page.Open(P); await Frames(2);
        bool row = page.ExtraRows.Any(r => r.Kind == "glints" && r.Id == blade) || !page.Rows.Any(r => r.Id == blade);
        bool focusRow = page.ExtraRows.Any(r => r.Kind == "focus" && r.Id == "cinder_lance");
        WorldState.Set("glints", 150);
        bool bought = page.BuyFocus("cinder_lance") && Foci.Owns("cinder_lance");
        page.Close(); page.QueueFree(); await Frames(2);
        Check(errs.Count == 0 && smith && poor && sells && focusRow && bought,
            "glints at the Smith: a grade's ore and timber paid in glints instead (the marks still paid, the materials untouched; refused when short); the Smith sells foci for glints",
            $"errs=[{string.Join(" | ", errs)}] up={up} why='{why}' grade={Smith.Grade(blade)} glints {g0}->{g0 - gp} poor={poor} ('{why2}') sells={sells} row={row} focusRow={focusRow} bought={bought}", "foci");

        // ---- the shrine: health, Ramiri pool, a held focus attuned; only at a lit shrine
        WorldState.Set("glints", 300);
        Growth.AtShrine = () => false;
        string away = GlintSinks.Offer("health", Growth.AtShrine());
        Growth.AtShrine = () => true;
        Growth.SyncVitals(P);
        float max0 = P.Health.MaxHealth, pool0 = Growth.PoolMult;
        string h = GlintSinks.Offer("health", true);
        Growth.SyncVitals(P);
        string pl = GlintSinks.Offer("pool", true);
        Foci.Give("ember_scatter"); Foci.Equip("pyre", "ember_scatter");
        int lv0 = Foci.Level("ember_scatter");
        string at = GlintSinks.Offer("attune", true);
        bool shrineOk = away != "" && h == "" && Mathf.IsEqualApprox(P.Health.MaxHealth, max0 + GlintSinks.HealthPer) && pl == "" && Growth.PoolMult > pool0 && at == "" && Foci.Level("ember_scatter") == lv0 + 1;
        string sd = $"away='{away}' h='{h}' max {max0:0}->{P.Health.MaxHealth:0} pool {pool0:0.00}->{Growth.PoolMult:0.00} attune='{at}' lvl {lv0}->{Foci.Level("ember_scatter")}";
        // the Skills page shows the offerings at the shrine
        bool shown = false;
        if (P.PauseUi != null)
        {
            P.PauseUi.Open(); await Frames(2);
            P.PauseUi.SkillsButton.EmitSignal(BaseButton.SignalName.Pressed); await Frames(3);
            var sk = P.PauseUi.SkillsUi;
            shown = sk != null && sk.OfferButtons["health"].Visible && sk.OfferButtons["health"].Text.Contains("glints") && sk.Offer("pool") == "";
            sk?.Close(); P.PauseUi.Close(); await Frames(3);
        }
        Check(shrineOk && shown,
            "glints at a shrine: offerings for more health, a deeper Ramiri pool, and a held focus attuned to its next level; refused away from a shrine; the Skills page shows them there",
            $"{sd} shown={shown}", "foci");

        // ---- the merchant: a Lead to a relic; the Collector's book shows where it lies only then
        WorldState.Set("glints", 60);
        var forSale = GlintSinks.LeadsForSale().ToList();
        var rel = forSale.FirstOrDefault();
        string lead = rel != null ? GlintSinks.BuyLead(rel.Id) : "none for sale";
        bool merchant = rel != null && lead == "" && GlintSinks.HasLead(rel.Id) && Collectibles.Glints == 60 - GlintSinks.LeadPrice && !GlintSinks.LeadsForSale().Any(r => r.Id == rel.Id);
        string again = rel != null ? GlintSinks.BuyLead(rel.Id) : "";
        Check(merchant && again != "",
            "glints at a merchant: a Lead to a relic not yet found (once each); the Collector's book then shows where it lies",
            $"forSale={forSale.Count} lead='{lead}' again='{again}' glints={Collectibles.Glints}", "foci");

        Growth.AtShrine = shrine0;
        Labyrinths.Gating = gating;
        StoryFlags.Load(flags0);
        Growth.SyncVitals(P);
        ReleaseAll();
    }
}
