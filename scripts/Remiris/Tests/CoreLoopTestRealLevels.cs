using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Characters;
using Remiris.Levels;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>Elements in the real levels (OPTION, 12/04): the Act 2 encounter rooms (act2_spaces) and the Act 1 approaches
/// in the open world carry burnable, breakable and conductive setups from the fight passes, so a fight can be won with
/// fire, ice, lightning or a collapse. The setups are plain chem_* objects in the level files. Tag chem.</summary>
public partial class CoreLoopTest
{
    static readonly string[] Act2FightRooms = { "a2_household", "a2_wall_gate", "a2_trophy_market", "a2_reach_camp", "a2_dustveil_cells", "a2_listening_well", "a2_mender_lab", "a2_preview", "a2_crane_line", "a2_spine_gate" };

    /// <summary>A stand-in foe: a body with a status host and health, standing on the floor at a point.</summary>
    (StatusHost host, HealthComponent hp) RealFoe(Node3D parent, string name, Vector3 at)
    {
        var b = new Node3D { Name = name };
        parent.AddChild(b);
        b.GlobalPosition = at + Vector3.Up * 0.1f;
        var hc = new HealthComponent { Name = "HealthComponent", MaxHealth = 200f };
        b.AddChild(hc);
        var h = new StatusHost { Name = "StatusHost", Organic = true };
        b.AddChild(h);
        return (h, hc);
    }

    async Task RealLevelElementTests()
    {
        bool keepAuto = ElementWorld.AutoStep;
        ElementWorld.AutoStep = false;
        ElementWorld.ClimateOn = false;
        ElementWorld.Reset();
        var lv = Blockout.Build(this, "act2_spaces", new Vector3(42000f, 0f, -42000f), null, spawnFoes: false);
        var foes = new Node3D { Name = "RealFoes" };
        AddChild(foes);
        try
        {
            await Frames(4);
            var lc = lv.Chemistry;
            var k = (SliceKit)lv.Kit;
            Vector3 At(string id) => lv.Markers[id].GlobalPosition;
            Breakable B(string id) => lc.Blocks[id];
            void Run(float seconds) { for (float t = 0; t < seconds; t += 0.1f) { lc.TickPieces(0.1f); ElementWorld.Step(0.1f); } }

            // ---- v10 clean-up: the Dustveil bars are a grille on the slab's own collision, the shelter and gatehouse roofs are pitched
            {
                var bars = B("a2_cell_bars").GetParent();
                bool grille = bars is StaticBody3D sb && sb.GetNodeOrNull<MeshInstance3D>("Bars") is { } bm && bm.Mesh.GetAabb().Size.Z > 13f
                    && sb.GetNodeOrNull<CollisionShape3D>("Shape")?.Shape is BoxShape3D bx && bx.Size.IsEqualApprox(new Vector3(0.2f, 2.6f, 14f));
                bool roofs = B("a2_way_roof").GetParent().GetNodeOrNull<MeshInstance3D>("Gable") != null && B("a2_gatehouse_thatch").GetParent().GetNodeOrNull<MeshInstance3D>("Gable") != null;
                string[] dressed = { "a2_caravan_wagon", "a2_caravan_crystals", "a2_stall_awning_0", "a2_pen_fence", "a2_binder_nest", "a2_ledger_shelf_a", "a2_ledger_nest_a", "a2_lab_cell", "a2_skirler_nest", "a2_breach_crystals" };
                var plain = dressed.Where(id => B(id).GetParent() is not StaticBody3D { } d2 || d2.GetNodeOrNull<MeshInstance3D>("Model") == null).Where(id => !id.Contains("awning")).ToList();
                bool awning = B("a2_stall_awning_0").GetParent().GetNodeOrNull<MeshInstance3D>("Gable") != null;
                bool ghosts = lv.Markers.Values.All(m => m.GetNodeOrNull<Node3D>("Shape") is not { Visible: true } sh || !m.GetMeta("kind").AsString().StartsWith("chem_"));
                roofs = roofs && awning && plain.Count == 0 && ghosts;
                Check(grille && roofs, "elements real levels: Act 2's chemistry pieces wear real shapes on their own collision (iron cell bars, pitched shelter and gatehouse roofs, stall canvas, the wagon, crystal shards, paper nests, ledger shelves, the pen fence) and no yellow ghost box shows",
                    $"grille={grille} roofs={roofs} plain={string.Join(",", plain)}", "chem");
            }

            // ---- every Act 2 fight room has setups, the supports are wired, and no setup sits on a talk spot
            var byRoom = lv.Data.Rooms.ToDictionary(r => r.Id, r => r.Objects.Count(o => o.Kind.StartsWith("chem_")));
            var bare = Act2FightRooms.Where(id => byRoom.GetValueOrDefault(id) < 2).ToList();
            int blocks = lv.Data.Rooms.Sum(r => r.Objects.Count(o => o.Kind == "chem_block"));
            bool wired = B("a2_gatehouse_loft").SupportedBy.Count == 2 && B("a2_skirler_nest").SupportedBy.Contains(B("a2_crane_jib_c"))
                && B("a2_vent_lintel").SupportedBy.Count == 2 && B("a2_scaffold_walk_e").SupportedBy.Count == 2;
            var blocked = k.Spots.Where(s => lc.Blocks.Values.Any(b => { var bb = b.Bounds().Grow(0.5f); return bb.HasPoint(s.At + Vector3.Up * 0.5f); })).Select(s => s.Id).ToList();
            bool hasSetups = bare.Count == 0 && lc.Blocks.Count == blocks && blocks >= 40 && lc.Sources.Count == 3;
            Check(hasSetups && wired && blocked.Count == 0,
                "elements real levels: every Act 2 fight room (household, wall gate, trophy market, Reach camp, Dustveil cells, Well, Mender's lab, Preview, crane line, Spine gate) has fire, ice, lightning or collapse setups from the fight pass, their supports are wired, and none sits on a talk spot",
                $"bare={string.Join(",", bare)} blocks={lc.Blocks.Count}/{blocks} sources={lc.Sources.Count} wired={wired} blocked={string.Join(",", blocked)}", "chem");

            // ---- fire (enc_2_11): burn the gatehouse posts and the loft falls on whoever is under it
            {
                var (h, hp) = RealFoe(foes, "ShieldHulk", (At("a2_gatehouse_post_w") + At("a2_gatehouse_post_e")) * 0.5f);
                int crush0 = ElementWorld.Crushes;
                ElementWorld.ApplyStimulusAt(B("a2_gatehouse_post_w").Center, Stimulus.Heat, 1f, 0.4f);
                ElementWorld.ApplyStimulusAt(B("a2_gatehouse_post_e").Center, Stimulus.Heat, 1f, 0.4f);
                bool lit = B("a2_gatehouse_post_w").Burning && B("a2_gatehouse_post_e").Burning;
                for (int i = 0; i < 900 && !B("a2_gatehouse_loft").Broken; i++) { ElementWorld.Step(0.1f); if (i % 5 == 0) await Frames(1); }
                await Frames(2);
                bool burntThrough = B("a2_gatehouse_loft").BurnedDown;
                float hurt = hp.MaxHealth - hp.Current;
                Check(lit && B("a2_gatehouse_loft").Broken && ElementWorld.Crushes > crush0 && hurt > 0f,
                    "elements real levels (enc_2_11): fire on the burning gatehouse's two posts brings the loft down on the shield Hulk under it",
                    $"lit={lit} loft={B("a2_gatehouse_loft").Broken} burntThrough={burntThrough} posts={B("a2_gatehouse_post_w").Broken},{B("a2_gatehouse_post_e").Broken} crushes={ElementWorld.Crushes - crush0} hurt={hurt:0.#}", "chem");
                h.Body.QueueFree();
            }

            // ---- a collapse (enc_2_12): heavy blows break the cracked vent jambs and the lintel lands on the Warden stepping through
            {
                var (h, hp) = RealFoe(foes, "Warden", At("a2_vent_lintel"));
                h.Body.GlobalPosition = h.Body.GlobalPosition with { Y = At("a2_vent_jamb_l").Y + 0.1f };
                int crush0 = ElementWorld.Crushes;
                foreach (var j in new[] { "a2_vent_jamb_l", "a2_vent_jamb_r" })
                    for (int i = 0; i < 8 && !B(j).Broken; i++) ElementWorld.Ram(B(j).Center with { Y = B(j).Bounds().Position.Y, Z = B(j).Center.Z - 1.2f }, Vector3.Back, 60f);
                for (int i = 0; i < 5; i++) ElementWorld.Step(0.1f);
                await Frames(2);
                float hurt = hp.MaxHealth - hp.Current;
                Check(B("a2_vent_lintel").Broken && ElementWorld.Crushes > crush0 && hurt > 0f && h.IsStunned,
                    "elements real levels (enc_2_12): heavy blows break the last vent's cracked jambs and the lintel lands on the Warden stepping through (hurt and knocked flat: an opening, not a kill)",
                    $"lintel={B("a2_vent_lintel").Broken} crushes={ElementWorld.Crushes - crush0} hurt={hurt:0.#} stunned={h.IsStunned} alive={!hp.IsDead}", "chem");
                h.Body.QueueFree();
            }

            // ---- lightning (enc_2_13): shock the last crane's winch cell, it blows the mast, the jib and the Skirler nest come down
            {
                int crush0 = ElementWorld.Crushes;
                var cell = B("a2_crane_cell_c");
                for (int i = 0; i < 6 && cell.Overcharge < 1f && !cell.Broken; i++) ElementWorld.ApplyStimulusAt(cell.Center, Stimulus.Shock, 1.5f, 0.6f);
                for (int i = 0; i < 40; i++) { lc.TickPieces(0.1f); ElementWorld.Step(0.1f); if (i % 4 == 0) await Frames(1); }
                await Frames(3);
                Check(cell.Broken && B("a2_crane_mast_c").Broken && B("a2_crane_jib_c").Broken && B("a2_skirler_nest").Broken && ElementWorld.Crushes > crush0,
                    "elements real levels (enc_2_13): a shock fills the last crane's storm-crystal winch cell until it blows, the blast takes the mast, and the jib brings the Skirler nest down",
                    $"cell={cell.Broken} mast={B("a2_crane_mast_c").Broken} jib={B("a2_crane_jib_c").Broken} nest={B("a2_skirler_nest").Broken} crushes={ElementWorld.Crushes - crush0}", "chem");
            }

            // ---- the crane line's pylons pulse their iron pads: a foe knocked onto one is shocked, one standing off it is not
            {
                var (on, _) = RealFoe(foes, "OnPad", At("a2_pylon_pad_b") + new Vector3(0.8f, 0f, 0.8f));
                var (off, _) = RealFoe(foes, "OffPad", At("a2_pylon_pad_b") + new Vector3(4f, 0f, 0f));
                Run(3.5f);
                Check(on.Has(StatusIds.Charged) && !off.Has(StatusIds.Charged),
                    "elements real levels (enc_2_13): each Volt pylon pulses its iron pad every few seconds, shocking a foe knocked onto it and nobody off it",
                    $"on={on.Has(StatusIds.Charged)} off={off.Has(StatusIds.Charged)}", "chem");
                on.Body.QueueFree(); off.Body.QueueFree();
            }

            // ---- lightning down iron (enc_2_08): a shock at one end of the Dustveil drain walk reaches the cultist at the other end
            {
                var g = At("a2_drain_grate");
                var (far, _) = RealFoe(foes, "Cultist", g + new Vector3(0f, 0f, 8f));
                ElementWorld.ApplyElementAt(g + new Vector3(0f, 0.05f, -8f), Polarity.Electrostatic, 1f, 0.6f);
                Run(0.5f);
                Check(far.Has(StatusIds.Charged),
                    "elements real levels (enc_2_08): a shock at one end of the Dustveil cells' iron drain walk runs its length and catches the cultist at the far end",
                    $"far={far.Has(StatusIds.Charged)} cell={ElementWorld.Grid.At(g + new Vector3(0f, 0.05f, 8f))?.Now}", "chem");
                far.Body.QueueFree();
            }

            // ---- ice (enc_2_07): freeze the Reach stream with the pack wading and they're locked in it
            {
                var s = At("a2_reach_stream");
                var (wader, _) = RealFoe(foes, "PackHunter", s + new Vector3(0f, 0f, 4f));
                Run(0.3f);
                bool wet = wader.Has(StatusIds.Wet);
                ElementWorld.ApplyStimulusAt(s + new Vector3(0f, 0.05f, 4f), Stimulus.Cold, 1.5f, 2f);
                Run(0.6f);
                Check(wet && wader.Has(StatusIds.Frozen) && ElementWorld.Slippery(s + new Vector3(0f, 0.05f, 4f)),
                    "elements real levels (enc_2_07): cold on the Reach stream freezes it round a wading Pack Hunter, who is locked in the ice",
                    $"wet={wet} frozen={wader.Has(StatusIds.Frozen)} ice={ElementWorld.Slippery(s + new Vector3(0f, 0.05f, 4f))}", "chem");
                wader.Body.QueueFree();
            }

            // ---- fire down the market lane (enc_2_06): one burning awning lights the boardwalk under the cultists
            {
                var aw = B("a2_stall_awning_1");
                var (c, _) = RealFoe(foes, "MarketCultist", At("a2_stall_pole_1") + new Vector3(-1.5f, 0f, 0f));
                ElementWorld.ApplyStimulusAt(aw.Center, Stimulus.Heat, 1f, 0.4f);
                bool burnt = false;
                for (int i = 0; i < 600 && !burnt; i++) { ElementWorld.Step(0.1f); burnt = c.Has(StatusIds.Burn) || c.Has(StatusIds.HeatWrite); }
                Check(aw.Burning || aw.Broken, "elements real levels (enc_2_06): a trophy stall's awning burns", $"awning burning={aw.Burning} broken={aw.Broken}", "chem");
                Check(burnt || ElementWorld.Burning(c.Body.GlobalPosition),
                    "elements real levels (enc_2_06): the burning awning drops fire on the market boardwalk and it reaches the cultist in the lane",
                    $"burnt={burnt} groundBurning={ElementWorld.Burning(c.Body.GlobalPosition)} board={ElementWorld.Grid.At(c.Body.GlobalPosition)?.Now}", "chem");
                c.Body.QueueFree();
            }
        }
        finally
        {
            foes.QueueFree();
            lv.QueueFree();
            await Frames(2);
            ElementWorld.Reset();
            ElementWorld.ClimateOn = true;
            ElementWorld.AutoStep = keepAuto;
        }
    }

    /// <summary>The Act 1 approaches in the open world: the Pyre cellar mouth (no power yet: the weapon cuts the props) and
    /// the Hoarfrost tarn (thin ice the wolves cross). Runs inside the world-level chemistry tests.</summary>
    async Task RealLevelWorldTests(Blockout lv)
    {
        bool keepAuto = ElementWorld.AutoStep;
        ElementWorld.AutoStep = false;
        var lc = lv.Chemistry;
        var made = new Node3D { Name = "RealWorldFoes" };
        lv.AddChild(made);
        try
        {
            for (int i = 0; i < 3000 && ElementWorld.Grid.BurningCount > 0; i++) ElementWorld.Step(0.1f);
            // ---- enc_1_07: cut both cellar props with the weapon and the cracked lintel drops on the pack
            {
                var lintel = lc.Blocks["w_cellar_lintel"];
                var (h, hp) = RealFoe(made, "CellarHunter", lv.Markers["w_cellar_lintel"].GlobalPosition with { Y = lv.Markers["w_cellar_prop_n"].GlobalPosition.Y });
                int crush0 = ElementWorld.Crushes;
                lc.Blocks["w_cellar_prop_n"].Damage(1000f);
                await Frames(2);
                bool holds = !lintel.Broken;
                lc.Blocks["w_cellar_prop_s"].Damage(1000f);
                await Frames(3);
                Check(holds && lintel.Broken && ElementWorld.Crushes > crush0 && hp.Current < hp.MaxHealth,
                    "elements real levels (enc_1_07): before the player has a power, cutting both cellar-mouth props with the weapon drops the cracked lintel on the Pack Hunter under it (one prop holds it)",
                    $"holdsOnOne={holds} lintel={lintel.Broken} crushes={ElementWorld.Crushes - crush0} hp={hp.Current:0}/{hp.MaxHealth:0}", "chem");
            }
            // ---- enc_1_10: the tarn is ice at dusk; Pyre on it with a wolf crossing drops the wolf through
            {
                var t = lv.Markers["w_tarn"].GlobalPosition + new Vector3(0f, 0.05f, 0f);
                var tc = ElementWorld.Grid.At(t);
                string iceWas = $"{tc?.Now}/{tc?.Base} iceLeft={tc?.IceLeft:0}";
                bool ice = ElementWorld.Slippery(t);
                var (wolf, _) = RealFoe(made, "Wolf", t);
                int plunges0 = ElementWorld.Plunges;
                for (int i = 0; i < 6; i++) ElementWorld.Step(0.1f);   // the ground reads the bodies on it every HostTick
                for (int n = 0; n < 12 && ElementWorld.Plunges == plunges0; n++)
                {
                    ElementWorld.ApplyStimulusAt(t, Stimulus.Heat, 1.5f, 2f);
                    for (int i = 0; i < 5; i++) ElementWorld.Step(0.1f);
                }
                Check(ice && ElementWorld.Plunges > plunges0 && wolf.Has(StatusIds.Wet),
                    "elements real levels (enc_1_10): the Hoarfrost tarn starts frozen, and Pyre on the ice under a crossing wolf drops it into the water",
                    $"ice={ice} ({iceWas}) plunges={ElementWorld.Plunges - plunges0} wet={wolf.Has(StatusIds.Wet)} now={ElementWorld.Grid.At(t)?.Now}", "chem");
            }
        }
        finally
        {
            made.QueueFree();
            await Frames(1);
            ElementWorld.AutoStep = keepAuto;
        }
    }
}
