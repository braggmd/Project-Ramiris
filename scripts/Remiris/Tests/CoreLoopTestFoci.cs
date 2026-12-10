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
        Check(errs.Count == 0 && Foci.All.Count >= 4 && Foci.All.Values.Select(f => f.Shape).Distinct().Count() == 4 && Collectibles.RelicsIn("lower_city").Count() >= 3,
            "foci data: four Pyre foci, one of each shape (scatter, lob, lance, mine); the lower city's relic set loads",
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
            bool fociRows = fp != null && fp.Rows.Count == 4 && fp.Rows["ember_scatter"].Text.Contains("HELD");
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
