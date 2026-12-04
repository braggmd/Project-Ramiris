using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Art;

namespace Remiris.Tests;

/// <summary>v9 labyrinth interiors (DRAFT, art thread 12/04): the elements thread's props map to pieces, and a dressed prop shows
/// its state through the piece's named child nodes. Tag: labart.</summary>
public partial class CoreLoopTest
{
    static readonly string[] LabProps = { "p1_web", "p5_hang", "fuel_smoke", "fuel_roots", "p3_oil", "fuel_store_sealed", "p6_crate", "p2_drip", "sconce_3", "niche_1",
        "brazier_2", "lamp_source", "v1_pylon", "conductor_gap", "switch_a", "charge_door", "strike_4", "t2_ironbark", "bell_hub", "d5_moss", "stone_3", "great_stone",
        "rubble_stair", "gravity_face_2", "light_offering", "dark_gap_1" };

    async Task LabArtTests()
    {
        const string tag = "labart";
        ReleaseAll();
        var unmapped = LabProps.Where(p => ProxyProps.For(p) == null).ToList();
        Check(unmapped.Count == 0, "labart every prop on the elements thread's labyrinth list has a piece", $"unmapped=[{string.Join(", ", unmapped)}]", tag);

        bool files = true, states = true; string fs = "no proxy set", ss = "no proxy set";
        if (ProxyArt.On && ProxyArt.Has("pieces/PY_sconce.glb"))
        {
            var missing = LabProps.Select(ProxyProps.For).Distinct().Concat(new[] { "KC_dais_pyre", "KC_dais_hoarfrost", "KC_dais_volt", "KC_dais_aqua", "KC_dais_thrum", "KC_dais_draw", "KC_dais_dawn",
                "PY_vault_brick", "PY_stair_unlit", "PY_door_seals", "PY_furnace_wall", "PY_vent_round" }).Where(id => !ProxyArt.Has($"pieces/{id}.glb")).ToList();
            files = missing.Count == 0; fs = $"missing=[{string.Join(", ", missing)}]";
            var holder = new Node3D { Name = "Prop" }; _main.AddChild(holder); holder.AddChild(new MeshInstance3D { Mesh = new BoxMesh() });
            var sc = ProxyProps.Dress(holder, "sconce_3"); await Frames(1);
            bool V(string n) => sc.FindChild(n, true, false) is Node3D x && x.IsVisibleInTree();
            bool unlit = !V("flame") && !V("smoke");
            ProxyProps.SetState(sc, "lit"); bool lit = V("flame") && !V("smoke");
            ProxyProps.SetState(sc, "doused"); bool doused = !V("flame") && V("smoke");
            bool grey = holder.GetChildren().OfType<MeshInstance3D>().All(m => !m.Visible);
            var h2 = new Node3D(); _main.AddChild(h2); var cr = ProxyProps.Dress(h2, "p6_crate"); ProxyProps.SetState(cr, "collapsed");
            bool collapsed = cr.FindChild("collapsed", true, false) is Node3D c1 && c1.Visible && cr.FindChild("crate", true, false) is Node3D c2 && !c2.Visible;
            states = unlit && lit && doused && grey && collapsed;
            ss = $"unlit={unlit} lit={lit} doused={doused} greyHidden={grey} crateCollapsed={collapsed}";
            holder.QueueFree(); h2.QueueFree(); await Frames(1);
        }
        Check(files, "labart the props' pieces, the Lamp Cellars shell and a Keeper dais per power are in the proxy set (when unpacked)", fs, tag);
        Check(states, "labart a dressed prop hides its greybox and shows its state: a sconce unlit, lit and doused (smoking); a crate collapses (when unpacked)", ss, tag);
    }
}
