using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Field;
using Remiris.Shared;
using Remiris.Story;
using Remiris.Systems;

namespace Remiris.Tests;

/// <summary>Build your own casts (Oriid's card 12/29): power + shape + twist. Tag: foci.</summary>
public partial class CoreLoopTest
{
    async Task OwnCastTests()
    {
        if (P == null) return;
        ReleaseAll();
        var flags0 = StoryFlags.All.ToList(); var home = P.GlobalPosition; bool child0 = P.ChildMode;
        if (child0) P.SetChildMode(false);
        bool gating = Labyrinths.Gating, known0 = Casts.AllKnown, unlimited0 = DebugSettings.UnlimitedPowers;
        Labyrinths.Gating = false; Casts.AllKnown = false; DebugSettings.UnlimitedPowers = false;
        StoryFlags.Load(flags0.Where(f => !f.StartsWith("ws.focus.") && !f.StartsWith("ws.cast.") && !f.StartsWith(Labyrinths.Prefix)).ToList());

        // ---- the parts: a focus teaches its shape, for every buildable power
        var errs = Casts.Validate();
        bool none = !Casts.AnyKnown && Casts.Build("pyre", "scatter", "echo") != "" && Foci.Equipped("pyre") == null;
        Foci.Give("rime_scatter");
        bool taught = Casts.Knows("scatter") && !Casts.Knows("lance") && Casts.Build("pyre", "scatter", "echo") == "" && Foci.Equipped("pyre") is { Id: "own_pyre", Name: "Echoing Fire Fan" };
        bool refused = Casts.Build("pyre", "lance", "echo").Contains("focus") && Casts.Build("shadow", "scatter", "echo") != "" && Casts.Build("volt", "scatter", "echo") == "" && Foci.Equipped("volt")?.Name == "Echoing Lightning Fan";
        bool apart = Foci.Equipped("hoarfrost")?.Id == "rime_scatter";
        Check(errs.Count == 0 && Casts.Powers.Count == 7 && Labyrinths.All.All(l => Casts.Buildable(l.Id)) && Casts.Shapes.Count == 4 && Casts.Twists.Count == 3 && none && taught && refused && apart,
            "own casts: all seven powers, four shapes, three twists; a focus of any power teaches its shape to every power; an unknown shape or power is refused",
            $"errs=[{string.Join(" | ", errs)}] none={none} taught={taught} refused={refused} apart={apart}", "foci");
        Foci.Give("kiln_lob"); Foci.Give("cinder_lance"); Foci.Give("ash_mine");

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
        float Lost(EnemyAI e) => 5000f - e.Health.Current;

        // ---- all 84 mixes throw their shape, hurt the foe aimed at and do their twist
        // the front foe is the target; the second stands to the side, out of every shape, for leaps
        var bad = new List<string>();
        foreach (var pw in Casts.Powers)
            foreach (var sh in Casts.Shapes)
                foreach (var tw in Casts.Twists)
                {
                    var front = Foe(new Vector3(0f, 0f, -7f)); var side = Foe(new Vector3(5f, 0f, -7f));
                    await Frames(4);
                    string built = Casts.Build(pw.Id, sh.Id, tw.Id);
                    int echo0 = cast.EchoesFired;
                    await CastAs(P, Foci.PolarityOf(pw.Id), front.GlobalPosition + Vector3.Up * (sh.Id is "lob" or "mine" ? 0.2f : 1f));
                    for (int i = 0; i < 120 && cast.LastFocusHits < 1; i++) await Frame();
                    float first = Lost(front);
                    bool ok = built == "" && cast.LastFocusShape == sh.Id && cast.LastFocusHits == 1 && first > 0f;
                    if (tw.Id == "leap") ok &= Lost(side) > 0f && Lost(side) < first && cast.LastTwistHits >= 1;
                    else ok &= Lost(side) <= 0f;
                    if (tw.Id == "echo")
                    {
                        for (int i = 0; i < 90 && cast.EchoesFired == echo0; i++) await Frame();
                        ok &= cast.EchoesFired == echo0 + 1 && Lost(front) > first;
                    }
                    if (tw.Id == "drink") ok &= cast.LastDrink > 0f;
                    if (!ok) bad.Add($"{pw.Id}/{sh.Id}/{tw.Id} built='{built}' last={cast.LastFocusShape} hits={cast.LastFocusHits} twist={cast.LastTwistHits} lost={first:0}->{Lost(front):0}/{Lost(side):0} drink={cast.LastDrink:0.0}");
                    await Clear();
                    foreach (var h in HeatWave.All.ToArray()) if (IsInstanceValid(h)) h.QueueFree();
                    await Frames(2);
                }
        Check(bad.Count == 0, "own casts: all 84 mixes throw their shape and do their twist (leaps reach a foe the shape missed, echoes go off once more, drinks pay back)",
            $"bad=[{string.Join(" | ", bad)}]", "foci");

        // ---- the gravity powers move bodies (12/30): Thrum throws a foe back from the hand, Draw drags the line onto the first body
        Casts.Build("thrum", "lance", "drink");
        var thrown = Foe(new Vector3(0f, 0f, -6f));
        await Frames(4);
        float z0 = thrown.GlobalPosition.Z; int throws0 = cast.BuiltThrows;
        await CastAs(P, Polarity.Resonant, thrown.GlobalPosition + Vector3.Up);
        float far = 0f; for (int i = 0; i < 40; i++) { await Frame(); far = Mathf.Max(far, z0 - thrown.GlobalPosition.Z); }
        bool pushed = cast.BuiltThrows > throws0 && far > 1f;
        await Clear();
        Casts.Build("draw", "lance", "drink");
        var near = Foe(new Vector3(0f, 0f, -6f)); var back = Foe(new Vector3(0f, 0f, -9f));
        await Frames(4);
        float gap0 = near.GlobalPosition.DistanceTo(back.GlobalPosition), gap = gap0; int wells0 = cast.FocusWells;
        await CastAs(P, Polarity.Gravitational, near.GlobalPosition + Vector3.Up);
        for (int i = 0; i < 70; i++) { await Frame(); gap = Mathf.Min(gap, near.GlobalPosition.DistanceTo(back.GlobalPosition)); }
        bool drawn = cast.FocusWells == wells0 + 1 && gap < gap0 - 1f;
        await Clear();
        Check(pushed && drawn, "own casts: a built Thrum cast throws the foe back; a built Draw lance opens a well on the first body and drags the next one onto it",
            $"back={far:0.00} throws={cast.BuiltThrows - throws0} | gap {gap0:0.00}->{gap:0.00} wells={cast.FocusWells - wells0}", "foci");

        // ---- in normal play (12/30): clearing the Pyre is enough to start building, and a card says where, once
        {
            var keep = StoryFlags.All.ToList(); bool mutedWas = CombatPrompts.Muted; CombatPrompts.Muted = true;
            Labyrinths.Gating = true;
            StoryFlags.Load(keep.Where(f => !f.StartsWith("ws.focus.") && !f.StartsWith("ws.cast.") && !f.StartsWith(Labyrinths.Prefix) && f != "prompt.cast_build").ToList());
            await Frames(8);
            bool quiet = !Casts.Untried && !CombatPrompts.Seen("cast_build") && Casts.Build("pyre", "scatter", "leap") != "";
            Labyrinths.Clear("pyre");
            bool fan = Casts.Knows("scatter") && Casts.Untried;
            KitTeaching.ResetPace();
            for (int i = 0; i < 30 && !CombatPrompts.Seen("cast_build"); i++) await Frame();
            bool told = CombatPrompts.Seen("cast_build");
            bool built = Casts.Build("pyre", "scatter", "leap") == "" && Casts.Build("volt", "scatter", "leap").StartsWith("Needs") && !Casts.Untried;
            Labyrinths.Clear("volt");
            built &= Casts.Build("volt", "scatter", "leap") == "" && Casts.Build("volt", "lance", "leap") == "";
            Labyrinths.Gating = false; CombatPrompts.Muted = mutedWas;
            StoryFlags.Load(keep);
            Check(quiet && fan && told && built, "own casts in normal play: nothing to build before a focus; clearing the Pyre teaches the Fan, a card points at the page, and each power opens with its labyrinth",
                $"quiet={quiet} fan={fan} told={told} built={built}", "foci");
        }

        // ---- a leap never goes through a wall
        Casts.Build("pyre", "lance", "leap");
        var a = Foe(new Vector3(0f, 0f, -7f)); var hid = Foe(new Vector3(5f, 0f, -7f));
        var wall = new StaticBody3D { Name = "LeapWall" };
        wall.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.4f, 4f, 6f) } });
        _main.AddChild(wall); wall.GlobalPosition = C + new Vector3(2.5f, 2f, -7f);
        await Frames(4);
        await CastAs(P, Polarity.Thermal, a.GlobalPosition + Vector3.Up);
        bool walled = Lost(a) > 0f && Lost(hid) <= 0f;
        wall.QueueFree();
        await Clear();

        // ---- the strong mix stays in: a drinking fan on a crowd gives back more than it cost, and mends
        Casts.Build("pyre", "lob", "drink");
        foreach (var x in new[] { -1f, -0.4f, 0.4f, 1f }) Foe(new Vector3(x, 0f, -8f));
        P.DebugIFrames(0f); P.Health.Damage(40f, null); P.DebugIFrames(600f);
        await Frames(4);
        float hp0 = P.Health.Current;
        await CastAs(P, Polarity.Thermal, C + new Vector3(0f, 0.1f, -8f));
        float cost = P.Energy.PoolCost(cast.LastCost);
        for (int i = 0; i < 120 && cast.LastFocusHits < 1; i++) await Frame();
        bool profit = cast.LastFocusHits >= 3 && cast.LastDrink > cost && cost > 0f && P.Health.Current > hp0;
        string pd = $"hits={cast.LastFocusHits} cost={cost:0.0} back={cast.LastDrink:0.0} hp {hp0:0}->{P.Health.Current:0}";
        await Clear();
        Check(walled && profit, "own casts: a leap never goes through a wall; a drinking cast on a crowd gives back more Ramiri than it cost and mends (overpowered on purpose)",
            $"walled={walled} {pd}", "foci");

        // ---- a burning foe glows on its body only (its sight cone used to glow too, 25 m of floor)
        var lit = Foe(new Vector3(0f, 0f, -7f));
        await Frames(6);
        var cone = lit.GetNodeOrNull<MeshInstance3D>("SightCone");
        int coneShells = lit.GetChildren().OfType<MeshInstance3D>().Count(m => m != cone && m.Mesh == cone?.Mesh);
        // layers changed through LayerSwap land on the node and leave it shown (the renderer side needs a Vulkan run: --own-casts)
        var piece = lit.GetChildren().OfType<MeshInstance3D>().First(m => m != cone);
        uint was = piece.Layers; bool shown = piece.Visible;
        Remiris.World.LayerSwap.Set(piece, 4); bool swapped = piece.Layers == 4 && piece.Visible == shown; Remiris.World.LayerSwap.Set(piece, was);
        await Clear();
        Check(cone != null && coneShells == 0 && swapped, "foes: a burning or frozen foe's glow stays off its sight cone; LayerSwap changes a piece's layers and leaves it shown",
            $"cone={cone != null} shells={coneShells} swapped={swapped}", "foci");

        // ---- the page: Foci > your own cast > pick, hold; it survives a save
        bool page = false; string gd = "no pause menu";
        if (P.PauseUi != null)
        {
            P.PauseUi.Open(); await Frames(2);
            P.PauseUi.SkillsButton.EmitSignal(BaseButton.SignalName.Pressed); await Frames(3);
            var skills = P.PauseUi.SkillsUi;
            skills.OpenFoci(); await Frames(2);
            var fp = skills.FociUi; fp.ShowPower("hoarfrost"); await Frames(2);
            bool rowOk = fp.OwnButton.Visible;
            fp.OwnButton.EmitSignal(BaseButton.SignalName.Pressed); await Frames(2);
            var cp = fp.CastUi;
            bool open = cp is { Visible: true, Power: "hoarfrost" } && cp.IsAncestorOf(GetViewport().GuiGetFocusOwner());
            cp.Press(cp.ShapeButtons, "lob"); cp.Press(cp.TwistButtons, "leap");
            var last = cp.PowerButtons.Values.Last(); bool fits = cp.PowerButtons.Count == 7 && cp.PowerButtons.Values.All(b => b.Size.X >= b.GetMinimumSize().X - 0.5f) && last.GlobalPosition.X + last.Size.X <= cp.HoldButton.GlobalPosition.X + 1110f;
            string name = cp.NameLabel.Text;
            cp.HoldButton.EmitSignal(BaseButton.SignalName.Pressed); await Frames(1);
            bool heldNow = Foci.Equipped("hoarfrost")?.Name == "Leaping Frost Bell" && cp.HoldButton.Text == "HELD";
            cp.Close(); await Frames(2);
            bool rowHeld = fp.Visible && fp.OwnButton.Text.Contains("Leaping Frost Bell") && fp.OwnButton.Text.Contains("HELD");
            fp.ShowPower("volt"); bool every = fp.OwnButton.Visible;
            fp.ShowPower("pyre");
            fp.Close(); skills.Close(); P.PauseUi.Close(); await Frames(3);
            var saved = StoryFlags.All.ToList();
            Foci.Equip("hoarfrost", "");
            StoryFlags.Load(saved);
            bool kept = Foci.Equipped("hoarfrost")?.Name == "Leaping Frost Bell";
            page = rowOk && open && name == "Leaping Frost Bell" && heldNow && rowHeld && every && fits && kept;
            gd = $"row={rowOk} open={open} name='{name}' held={heldNow} rowHeld={rowHeld} every={every} fits={fits} kept={kept}";
        }
        Check(page, "own casts page: Skills > Foci > your own cast; pick a shape and a twist, HOLD it, and the foci page and a save keep it", gd, "foci");

        EnemyAI.GlintsOff = false;
        Labyrinths.Gating = gating; Casts.AllKnown = known0; DebugSettings.UnlimitedPowers = unlimited0;
        floor.QueueFree();
        P.DebugIFrames(0f);
        StoryFlags.Load(flags0);
        if (child0) P.SetChildMode(true);
        P.TeleportTo(home, 0f);
        ReleaseAll();
    }
}
