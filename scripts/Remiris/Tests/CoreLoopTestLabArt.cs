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
        await PyreArtTests(tag);
        await HoarVoltArtTests(tag);
    }

    /// <summary>12/10 grounded look: Hoarfrost and Volt at the street-lamp ceiling. Every dressed piece hides its grey marker;
    /// Hoarfrost gets its glacier shell (cap, ribs, icicle fringes, crystal clusters); Volt's heath gets dead pylons, outcrops and
    /// copper roots off the sites and their walks, and the charge door's leaf goes when the pylon is charged.</summary>
    async Task HoarVoltArtTests(string tag)
    {
        if (!ProxyArt.On || !ProxyArt.Has("pieces/HF_statue.glb") || !ProxyArt.Has("pieces/VL_copper_roots.glb")) { Check(true, "labart Hoarfrost and Volt wear the grounded look (no proxy set: skipped)", "", tag); return; }
        var hl = Remiris.Levels.Blockout.Build(this, "hoarfrost", new Vector3(-49000f, 40f, 47000f), null, spawnFoes: false);
        await Frames(3);
        var hk = (Remiris.Levels.HoarfrostKit)hl.Kit;
        bool hGrey = hk.Looks.All(kv => !hl.Markers.TryGetValue(kv.Key, out var m) || m.GetChildren().OfType<GeometryInstance3D>().Where(g => !g.Name.ToString().StartsWith("PropLook")).All(g => g.Layers == 0));
        int statues = hk.Looks.Values.Count(l => l.Name.ToString().Contains("HF_statue"));
        int hProps = hk.Looks.Count, hShell = hk.ShellPieces;
        hl.QueueFree(); await Frames(2);
        Check(hProps >= 15 && hGrey && statues >= 4 && hShell >= 60,
            "labart Hoarfrost wears the grounded look: frozen knights, ice pillars, the frozen door, rune stones and Edda's lantern over hidden markers, and a glacier shell of cap, ribs, icicles and crystal clusters",
            $"props={hProps} greyOff={hGrey} statues={statues} shell={hShell}", tag);

        var vl = Remiris.Levels.Blockout.Build(this, "volt", new Vector3(-51000f, 40f, 47000f), null, spawnFoes: false);
        await Frames(3);
        var vk = (Remiris.Levels.VoltKit)vl.Kit;
        bool vGrey = vk.Looks.Where(kv => vl.Markers.ContainsKey(kv.Key)).All(kv => vl.Markers[kv.Key].GetChildren().OfType<GeometryInstance3D>().Where(g => !g.Name.ToString().StartsWith("PropLook")).All(g => g.Layers == 0));
        int switches = vk.Looks.Values.Count(l => l.Name.ToString().Contains("VL_switch_stone"));
        var sites = vl.Data.AllRooms.Where(r => r.Open).ToList();
        var art = vk.GetNodeOrNull<Node3D>("VoltArt");
        bool offSites = art != null && art.GetChildren().OfType<Node3D>().All(n => sites.All(r => (n.GlobalPosition with { Y = 0 }).DistanceTo(r.At with { Y = 0 } + vl.GlobalPosition with { Y = 0 }) > r.Radius));
        bool doorShut = vk.Looks.TryGetValue("v1_arch", out var door) && door.FindChild("leaf", true, false) is Node3D lf && lf.IsVisibleInTree();
        vl.SetState("v1_pylon.charged"); await Frames(1);
        bool doorOpen = door != null && door.FindChild("leaf", true, false) is Node3D lf2 && !lf2.IsVisibleInTree();
        int vProps = vk.Looks.Count, scattered = vk.Scattered;
        vl.QueueFree(); await Frames(2);
        Check(vProps >= 15 && vGrey && switches >= 9 && scattered >= 60 && offSites && doorShut && doorOpen,
            "labart Volt wears the grounded look: the dead pylon, knife switches, line posts, plaque cairn and sigil stones over hidden markers; heath scatter stays off the sites; the charge door's leaf goes when the pylon is charged",
            $"props={vProps} greyOff={vGrey} switches={switches} scattered={scattered} offSites={offSites} door={doorShut}/{doorOpen}", tag);
    }

    /// <summary>v10 art (12/04): the Lamp Cellars in their concept look. Every puzzle piece wears its kit model over a marker
    /// whose grey render is off; the rooms get vaults, shelves and caps, the furnace hall its walls, floor and great
    /// braziers; the puzzle drives the looks; the still parts merge into a few batches.</summary>
    async Task PyreArtTests(string tag)
    {
        if (!ProxyArt.On || !ProxyArt.Has("pieces/PY_vault_brick.glb")) { Check(true, "labart the Lamp Cellars wear the concept look (no proxy set: skipped)", "", tag); return; }
        var lv = Remiris.Levels.Blockout.Build(this, "pyre", new Vector3(-47000f, 40f, 47000f), null, spawnFoes: false);
        await Frames(3);
        var pk = (Remiris.Levels.PyreKit)lv.Kit;
        bool V(Node3D look, string n) => look.FindChild(n, true, false) is Node3D x && x.IsVisibleInTree();
        int props = pk.Looks.Count;
        bool greyOff = pk.Looks.All(kv => !lv.Markers.TryGetValue(kv.Key, out var m) || m.GetChildren().OfType<GeometryInstance3D>().Where(g => !g.Name.ToString().StartsWith("PropLook")).All(g => g.Layers == 0));
        var niche = pk.Looks["r3_niche_W"]; bool nicheDark = !V(niche, "flame");
        pk.Light(pk.Lamps.First(l => l.Id == "r3_niche_W")); bool nicheLit = V(niche, "flame");
        var plinth = pk.Looks["r1_lamp"]; bool plinthLit = V(plinth, "flame"); pk.TakeSource(); bool plinthTaken = !V(plinth, "flame");
        var store = pk.Looks["r6_store"]; pk.BlowStore(); bool blown = !V(store, "leaf_L") && V(store, "spill");
        int great = pk.Looks.Values.Count(l => l.Name.ToString().Contains("PY_brazier_great"));
        bool fire = great == 6 && V(pk.Looks["k_B1"], "flame");
        bool shell = pk.ShellPieces >= 40 && pk.Batch != null && pk.Batch.Batches > 0 && pk.Batch.Batches < 120;
        lv.QueueFree(); await Frames(2);
        Check(props >= 35 && greyOff && nicheDark && nicheLit && plinthLit && plinthTaken && blown && fire && shell,
            "labart the Lamp Cellars wear the concept look: every puzzle piece in its Pyre model over a hidden marker, vaults, lamp shelves and the furnace hall; lamps light, the source is taken, the store blows, the six great braziers burn, the still parts batch",
            $"props={props} greyOff={greyOff} niche={nicheDark}/{nicheLit} plinth={plinthLit}/{plinthTaken} blown={blown} great={great} fire={fire} shell={pk.ShellPieces} batches={pk.Batch?.Batches}", tag);
    }
}
