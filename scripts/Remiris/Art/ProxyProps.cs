using System.Collections.Generic;
using Godot;

namespace Remiris.Art;

/// <summary>[DRAFT - art thread 12/04] Labyrinth interior props (pieces v3: the Lamp Cellars, the elements thread's prop list in
/// v9-elements/labyrinths2/Interior_props_for_art.md, and a KC_dais_&lt;power&gt; per Keeper chamber). ProxyLevel dresses walls and
/// floors; this dresses the props, which keep their greybox collision and logic. A prop's state is shown by its piece's named
/// child nodes: flame, smoke (doused), ash, charred, burnt, collapsed, heat, spill, arc (live), rings (ringing), glow, sigil,
/// crack, stair and heap, leaf (doors), and the seals on the r4 door. Elements calls SetState with the words it already uses.</summary>
public static class ProxyProps
{
    /// <summary>Prop id or kind (substring, first match wins) -> piece id. Order matters: specific words before general ones.</summary>
    public static readonly (string key, string piece)[] Map =
    {
        ("lamp_source", "PY_lamp_source"), ("source_lamp", "PY_lamp_source"), ("sconce", "PY_sconce"), ("niche", "PY_lamp_niche"),
        ("brazier", "PY_brazier_room"), ("cage_a", "PY_lamp_cage_a"), ("cage_b", "PY_lamp_cage_b"), ("cage_c", "PY_lamp_cage_c"),
        ("web", "PY_cobweb"), ("hang", "PY_hanging_wall"), ("fuel_smoke", "PY_bale_fuel"), ("bale", "PY_bale_fuel"),
        ("fuel_roots", "PY_root_mass"), ("wick", "PY_wick"), ("p3_oil", "PY_oil_trough"), ("trough", "PY_oil_trough"),
        ("store_sealed", "PY_store_sealed"), ("crate", "PY_crate"), ("drip", "PY_root_drip"), ("seals", "PY_door_seals"),
        ("pylon", "VL_pylon_small"), ("conductor", "VL_conductor_line"), ("switch", "VL_switch_stone"), ("charge_door", "VL_door_charge"),
        ("rising_bridge", "VL_bridge_copper"), ("strike", "VL_strike_spot"),
        ("ironbark", "TH_ironbark_trunk"), ("bell", "TH_bell_iron"), ("asking", "TH_door_living"),
        ("moss", "DW_moss_patch"), ("great_stone", "DW_stone_great"), ("rubble_stair", "DW_rubble_stair"), ("stone", "DW_stone_loose"),
        ("gravity", "DW_gravity_face"), ("light_offering", "DN_light_offering"), ("offering", "DN_light_offering"), ("dark_gap", "DN_dark_gap"),
    };

    /// <summary>The piece for a prop id or kind, or null.</summary>
    public static string For(string idOrKind)
    {
        if (string.IsNullOrEmpty(idOrKind)) return null;
        var k = idOrKind.ToLowerInvariant();
        foreach (var (key, piece) in Map) if (k.Contains(key)) return piece;
        return null;
    }

    /// <summary>Puts the prop's piece under <paramref name="prop"/> (which keeps its collision and logic) and shows its start
    /// state. Null when there is no piece or no proxy set.</summary>
    public static Node3D Dress(Node3D prop, string idOrKind, string state = null)
    {
        var id = For(idOrKind);
        if (prop == null || id == null || !ProxyArt.On || !ProxyArt.Has($"pieces/{id}.glb")) return null;
        var p = ProxyArt.Make($"pieces/{id}.glb");
        if (p == null) return null;
        p.Name = "PropLook"; ProxyArt.Mark(p);
        prop.AddChild(p);
        foreach (var c in prop.GetChildren()) if (c is MeshInstance3D m && m != p) m.Visible = false;   // the greybox mesh stops rendering
        SetState(p, state ?? (id.StartsWith("PY_") && id != "PY_lamp_source" && (id.Contains("lamp") || id.Contains("sconce") || id.Contains("brazier")) ? "unlit" : "idle"));
        return p;
    }

    static readonly string[] Alt = { "smoke", "ash", "charred", "collapsed", "burnt", "crack", "spill", "heat", "arc", "rings", "glow", "sigil", "stair", "lit", "dark" };

    /// <summary>Shows a state on a dressed piece (or a prop holding one). Words: idle, unlit, lit, relit, doused, burning,
    /// smouldering, burnt, ash, charred, gone, collapsed, heating, blown, dead, live, charged, ringing, glowing, cracked, dropped,
    /// built, dark, open, shut. Unknown words change nothing. Returns false when there is no piece.</summary>
    public static bool SetState(Node3D piece, string state)
    {
        if (piece == null) return false;
        if (piece.GetNodeOrNull<Node3D>("PropLook") is { } inner) piece = inner;
        var root = piece.GetChildCount() == 1 && piece.GetChild(0) is Node3D only && only.GetChildCount() > 0 && only.Name == piece.Name ? only : piece;   // the import wraps the glb root
        Node3D N(string n) => root.FindChild(n, true, false) as Node3D;
        void Show(string n, bool on) { if (N(n) is { } x) x.Visible = on; }
        var s = (state ?? "idle").ToLowerInvariant();
        bool dawnLit = N("lit") != null && N("dark") != null;
        foreach (var a in Alt) if (!(dawnLit && a is "lit" or "dark")) Show(a, false);
        if (dawnLit) { Show("lit", s is "lit" or "idle"); Show("dark", s == "dark"); }
        bool gone = s is "burnt" or "ash" or "charred" or "gone";
        foreach (var main in new[] { "roots", "column", "web", "cloth", "bale", "moss", "wick", "crate", "strand_a", "strand_b" }) Show(main, !gone && s != "collapsed");
        switch (s)
        {
            case "unlit" or "dead" or "dormant": Show("flame", false); break;
            case "lit" or "relit" or "burning": Show("flame", true); if (N("sigil") != null) Show("sigil", true); break;
            case "doused": Show("flame", false); Show("smoke", true); break;
            case "smouldering": Show("smoke", true); break;
            case "burnt" or "ash" or "charred" or "gone": Show("flame", false); Show("ash", true); Show("charred", true); Show("burnt", true); break;
            case "collapsed": Show("collapsed", true); break;
            case "heating": Show("heat", true); break;
            case "blown": Show("leaf_L", false); Show("leaf_R", false); Show("spill", true); break;
            case "live" or "charged": Show("arc", true); break;
            case "ringing": Show("rings", true); break;
            case "glowing": Show("glow", true); break;
            case "cracked" or "dropped": Show("crack", true); break;
            case "built": Show("heap", false); Show("stair", true); break;
            case "open": Show("leaf", false); break;
            case "shut" or "idle": Show("leaf", true); Show("heap", true); break;
        }
        return true;
    }

    /// <summary>The r4 wax seals: 0 none of its pair lit (grey), 1 one lit (amber), 2 both lit (running orange, the door locks).</summary>
    public static void Seal(Node3D door, char cage, int litOfPair)
    {
        if (door?.FindChild($"seal_{cage}", true, false) is not Node3D seal) return;
        var col = litOfPair <= 0 ? new Color("8a8a86") : litOfPair == 1 ? new Color("e0a040") : new Color("ff7a2e");
        foreach (var c in seal.FindChildren("*", "MeshInstance3D", true, false))
            if (c is MeshInstance3D m && m.GetAabb().Size.X > 0.3f)
            {
                var mat = new StandardMaterial3D { AlbedoColor = col, EmissionEnabled = litOfPair >= 2, Emission = col };
                m.MaterialOverride = mat;
            }
    }
}
