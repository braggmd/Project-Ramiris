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
        // Keeper chamber daises (combat's Keeper fights, 12/04)
        ("dais_pyre", "KC_dais_pyre"), ("dais_hoarfrost", "KC_dais_hoarfrost"), ("dais_volt", "KC_dais_volt"), ("dais_aqua", "KC_dais_aqua"),
        ("dais_thrum", "KC_dais_thrum"), ("dais_draw", "KC_dais_draw"), ("dais_dawn", "KC_dais_dawn"),
        // the Azure Expanse coast (12/04): world_blockout landmarks and the sea quests' props
        ("w_light", "AZ_lighthouse"), ("w_reef_rocks", "AZ_reef_arch"), ("waystone_azure", "AZ_waystone"), ("koi", "AZ_koi_buoy"), ("skiff", "AZ_skiff"),
        ("coral_head", "AZ_coral_head"), ("dive_platform", "AZ_dive_platform"), ("wreck", "AZ_wreck"), ("net_rack", "AZ_net_rack"), ("cargo", "AZ_cargo"),
        ("reef_break", "AZ_reef_break"), ("dumper_boat", "AZ_dumper_boat"), ("sludge_boat", "AZ_dumper_boat"), ("drowned_hull", "AZ_drowned_hull"), ("trench", "AZ_trench_ledge"), ("windwatch", "AZ_windwatch_post"),
        // the Verge (12/04): trade posts outside the wall, the Rabbit Folk warren, the Cult on the roads
        ("toll_bar", "VG_toll_bar"), ("trade_post", "VG_trade_post"), ("traderstall", "VG_trade_post"), ("burrow", "VG_rf_burrow"), ("prisoner_cart", "VG_prisoner_cart"),
        ("cult_banner", "VG_cult_banner"), ("roadblock", "VG_cult_roadblock"), ("hay_wagon", "VG_hay_wagon"), ("milestone", "VG_milestone"),
    };

    /// <summary>Whole coast places (pieces/AZ_*.glb, sea at +Z): a world site or village id -> its assembled place.</summary>
    public static readonly Dictionary<string, string> Places = new()
    {
        ["w_saltmouth"] = "AZ_saltmouth", ["reefborn_village"] = "AZ_reefborn_village", ["cliff_cove"] = "AZ_cliff_cove", ["drowned_fleet"] = "AZ_drowned_fleet",
        // the Verge (12/04): road along X, +Z the near verge
        ["verge_trade_post"] = "VG_verge_trade_post", ["rabbit_warren"] = "VG_rabbit_warren", ["warren"] = "VG_rabbit_warren", ["farm_settlement"] = "VG_farm_settlement",
        ["refugee_camp"] = "VG_refugee_camp",
    };

    /// <summary>The quests thread's roadside events (data/world/road_events.json) -> the scene set down where the event starts
    /// (pieces/VG_*.glb). Events with no scene (migrations in the open, fog, the Warden's hunt) are left out.</summary>
    public static readonly Dictionary<string, string> RoadScenes = new()
    {
        ["caravan_hollowhorns"] = "VG_caravan_ambush", ["caravan_tithe"] = "VG_cult_checkpoint", ["caravan_thrall_night"] = "VG_caravan_camp", ["caravan_towpath"] = "VG_towpath",
        ["caravan_axle"] = "VG_cart_axle", ["migration_rimebacks"] = "VG_herders_camp", ["migration_bear_wake"] = "VG_woodcutters", ["cult_patrol"] = "VG_patrol_gear",
        ["cult_prisoners"] = "VG_prisoner_cart", ["cult_heralds"] = "VG_herald_bell", ["storm_fire"] = "VG_storm_hay", ["dry_grassfire"] = "VG_drovers_camp",
        ["flooded_ford"] = "VG_ford_crossing", ["fog_lost"] = "VG_milestone", ["snow_stranded"] = "VG_sledge_over", ["refugees_hunted"] = "VG_refugee_column",
    };

    /// <summary>Sets a road event's scene down under <paramref name="parent"/> at <paramref name="at"/> (global; the road runs along
    /// the scene's X, so turn it with <paramref name="yawDeg"/> to the road). Look only, no collision. Null when the event has no scene
    /// or the proxy set is off. A burning event (storm_fire, dry_grassfire) starts with its wagons alight; call
    /// <c>SetAll(scene, "doused")</c> or <c>"burnt"</c> as it ends.</summary>
    public static Node3D RoadScene(Node parent, string eventId, Vector3 at, float yawDeg = 0f)
    {
        if (parent == null || !RoadScenes.TryGetValue(eventId ?? "", out var id) || !ProxyArt.On || !ProxyArt.Has($"pieces/{id}.glb")) return null;
        var p = ProxyArt.Make($"pieces/{id}.glb");
        if (p == null) return null;
        p.Name = "RoadScene_" + eventId; ProxyArt.Mark(p); parent.AddChild(p); Rest(p);
        p.GlobalPosition = at; p.RotationDegrees = new Vector3(0f, yawDeg, 0f);
        if (eventId == "storm_fire") SetAll(p, "burning");
        if (eventId == "flooded_ford") SetAll(p, "flooding");
        return p;
    }

    /// <summary>Calls <see cref="SetState"/> on every piece in an assembled place or scene (its direct children). Returns how many.</summary>
    public static int SetAll(Node3D place, string state)
    {
        if (place == null) return 0;
        var root = place.GetChildCount() == 1 && place.GetChild(0) is Node3D only && only.GetChildCount() > 0 ? only : place;
        int n = 0;
        foreach (var c in root.GetChildren()) if (c is Node3D x && SetState(x, state)) n++;
        return n;
    }

    /// <summary>A raid-cycle settlement's look (settle.&lt;id&gt;.state): thriving, watched, safe and growing stand whole; raided burns
    /// every other house and smoulders the rest; burned leaves charred shells and ash; rebuilding puts scaffold on the shells.</summary>
    public static void SettleLook(Node3D place, string state)
    {
        if (place == null) return;
        var root = place.GetChildCount() == 1 && place.GetChild(0) is Node3D only && only.GetChildCount() > 0 ? only : place;
        int i = 0;
        foreach (var c in root.GetChildren())
        {
            if (c is not Node3D x) continue;
            string w = state switch { "raided" => i++ % 2 == 0 ? "burning" : "smouldering", "burned" => "burnt", "rebuilding" => "rebuilding", _ => "idle" };
            SetState(x, w);
        }
    }

    /// <summary>Places a coast place under <paramref name="parent"/> (at its origin; the caller sets the site centre and the
    /// turn so +Z faces the sea). Returns it, or null when the id has no place or the proxy set is off.</summary>
    public static Node3D Place(Node3D parent, string siteId)
    {
        if (parent == null || !Places.TryGetValue(siteId ?? "", out var id) || !ProxyArt.On || !ProxyArt.Has($"pieces/{id}.glb")) return null;
        var p = ProxyArt.Make($"pieces/{id}.glb");
        if (p == null) return null;
        p.Name = "PlaceLook"; ProxyArt.Mark(p); parent.AddChild(p); Rest(p);
        return p;
    }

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

    static readonly string[] Alt = { "smoke", "ash", "charred", "collapsed", "burnt", "crack", "spill", "heat", "arc", "rings", "glow", "sigil", "stair", "lit", "dark",
        // boss arenas (art 12/04): alternate phase states
        "overturned", "found", "lifted", "torn", "broken", "loosed", "cleansed", "smashed", "run", "surge", "dim", "floodline", "rising", "open", "rubble",
        // story's arena props (12/04)
        "swung", "kicked", "drain", "flood", "pulled", "cut", "grey", "cancel", "dropped", "slick",
        // the Verge (12/04)
        "fire", "raised", "fixed", "grown", "scaffold", "s1", "s2", "s3" };

    /// <summary>Boss id -> assembled arena piece (pieces/AR_*.glb, about 32 x 32 m, boss at the centre, the way in at -Z).</summary>
    public static readonly Dictionary<string, string> Arenas = new()
    {
        ["hunt_almoner"] = "AR_almoner_arena", ["hunt_shepherd"] = "AR_shepherd_arena", ["hunt_mender"] = "AR_mender_arena",
        ["hunt_reader"] = "AR_reader_arena", ["hunt_chandler"] = "AR_chandler_arena", ["archon_cassius"] = "AR_cassius_landing", ["archon_cassius_overtime"] = "AR_cassius_overtime",
        // the Celestial's three tiers (art 12/04): "celestial_" + combat's Part
        ["celestial_tier1"] = "CE_window_room", ["celestial_tier2"] = "CE_sky_arena", ["celestial_tier3"] = "CE_crater_arena",
        // the Warden captains' last duels (art 12/04)
        ["duel_ysgar"] = "AR_duel_ysgar", ["duel_hessa"] = "AR_duel_hessa", ["duel_korrund"] = "AR_duel_korrund",
    };

    /// <summary>Places a boss's assembled arena under <paramref name="parent"/> at its start state (every alternate-state node
    /// hidden). Arena pieces keep their names (AR_alm_hostage_17...), so a fight finds them with FindChild and calls SetState.</summary>
    public static Node3D Arena(Node3D parent, string bossId)
    {
        if (parent == null || !Arenas.TryGetValue(bossId ?? "", out var id) || !ProxyArt.On || !ProxyArt.Has($"pieces/{id}.glb")) return null;
        var a = ProxyArt.Make($"pieces/{id}.glb");
        if (a == null) return null;
        a.Name = "ArenaLook"; ProxyArt.Mark(a); parent.AddChild(a); Rest(a);
        return a;
    }

    /// <summary>BossArenaChemistry stand-in box name -> arena piece (combat 12/04). Pillar picks the moon pillar in Cassius's landing.</summary>
    public static readonly Dictionary<string, string> Boxes = new()
    {
        ["Pillar"] = "AR_alm_pillar", ["ReliefTable"] = "AR_alm_table", ["Cauldron"] = "AR_alm_cauldron", ["Awning"] = "AR_shp_awning",
        ["Bale"] = "AR_shp_bale", ["Watchtower"] = "AR_shp_watchtower", ["ShieldRow"] = "AR_wade_shield_row", ["SludgeTank"] = "AR_mnd_vat",
        ["Shelf"] = "AR_rdr_shelf", ["CrystalMain"] = "AR_chd_mains_lamp", ["FrozenRider"] = "CE_frozen_rider",
    };

    /// <summary>Dresses one of combat's named CsgBox3D stand-ins with its arena piece: the box keeps its collision and its Breakable,
    /// only its render is switched off, and the piece (child "PropLook") is turned and scaled to fill the box. Returns the piece.</summary>
    public static Node3D SwapBox(CsgBox3D box, string bossId = null)
    {
        if (box == null || !Boxes.TryGetValue(box.Name, out var id)) return null;
        if (id == "AR_alm_pillar" && bossId == "archon_cassius") id = "AR_cas_pillar";
        if (id == "AR_shp_watchtower" && bossId == "celestial") id = "CE_reach_watchtower";   // the cracked Reach tower in the crater
        if (box.GetNodeOrNull<Node3D>("PropLook") is { } had) return had;
        if (!ProxyArt.On || !ProxyArt.Has($"pieces/{id}.glb")) return null;
        var look = ProxyArt.Make($"pieces/{id}.glb");
        if (look == null) return null;
        look.Name = "PropLook"; ProxyArt.Mark(look); box.AddChild(look); Rest(look);
        var bb = Bounds(look); var size = box.Size;
        bool turn = (bb.Size.X > bb.Size.Z) != (size.X > size.Z) && Mathf.Abs(size.X - size.Z) > 0.2f;   // long side along the box's long side
        var fit = turn ? new Vector3(bb.Size.Z, bb.Size.Y, bb.Size.X) : bb.Size;
        var k = new Vector3(size.X / Mathf.Max(fit.X, 0.01f), size.Y / Mathf.Max(fit.Y, 0.01f), size.Z / Mathf.Max(fit.Z, 0.01f));
        look.Basis = (turn ? new Basis(Vector3.Up, Mathf.Pi / 2f) : Basis.Identity) * Basis.FromScale(turn ? new Vector3(k.Z, k.Y, k.X) : k);
        look.Position = new Vector3(0, -size.Y * 0.5f - bb.Position.Y * k.Y, 0);   // the box is centred, the piece stands on its floor
        box.MaterialOverride = null; box.Visible = true; Remiris.World.LayerSwap.Set(box, 0);   // collision stays, the grey render goes
        return look;
    }

    /// <summary>v10 (Act 2 rooms): piece <paramref name="id"/> over a greybox CsgBox3D that keeps its collision. The piece is made at
    /// the box's size, so it is only stretched on an axis that is off by more than 30% (a box reused at another size); it is
    /// turned a quarter when its long side lies across the box's. The box stops rendering. Returns the piece (child "PropLook").</summary>
    public static Node3D OverBox(CsgBox3D box, string id)
    {
        if (box == null) return null;
        if (box.GetNodeOrNull<Node3D>("PropLook") is { } had) return had;
        if (!ProxyArt.On || !ProxyArt.Has($"pieces/{id}.glb") || ProxyArt.Make($"pieces/{id}.glb") is not { } look) return null;
        look.Name = "PropLook"; ProxyArt.Mark(look); box.AddChild(look); Rest(look);
        var bb = Bounds(look); var size = box.Size;
        bool turn = (bb.Size.X > bb.Size.Z) != (size.X > size.Z) && Mathf.Abs(size.X - size.Z) > 0.2f && Mathf.Abs(bb.Size.X - bb.Size.Z) > 0.2f;
        var fit = turn ? new Vector3(bb.Size.Z, bb.Size.Y, bb.Size.X) : bb.Size;
        static float K(float want, float have) { float k = want / Mathf.Max(have, 0.01f); return Mathf.Abs(k - 1f) < 0.3f ? 1f : k; }
        var k = new Vector3(K(size.X, fit.X), K(size.Y, fit.Y), K(size.Z, fit.Z));
        look.Basis = (turn ? new Basis(Vector3.Up, Mathf.Pi / 2f) : Basis.Identity) * Basis.FromScale(turn ? new Vector3(k.Z, k.Y, k.X) : k);
        look.Position = new Vector3(0, -size.Y * 0.5f - bb.Position.Y * k.Y, 0);
        Remiris.World.LayerSwap.Set(box, 0); box.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        return look;
    }

    /// <summary>The Celestial's stopped sky (tier 2): the piece for one of combat's arena props by kind. Perches alternate a stopped
    /// flock and a stopped cloud; bolt, wave and flame are the held things the player throws (SetState "thrown" empties them).</summary>
    public static string SkyPiece(string kind, int index = 0) => kind switch
    {
        "perch" => index % 2 == 0 ? "CE_perch_birds" : "CE_perch_cloud",
        "bolt" => "CE_held_bolt", "wave" => "CE_held_wave", "flame" => "CE_held_flame", _ => null,
    };

    /// <summary>Places a sky prop's piece under <paramref name="parent"/> at <paramref name="at"/> (global). Returns it, or null.</summary>
    public static Node3D SkyProp(Node3D parent, string kind, Vector3 at, int index = 0)
    {
        var id = SkyPiece(kind, index);
        if (parent == null || id == null || !ProxyArt.On || !ProxyArt.Has($"pieces/{id}.glb")) return null;
        var look = ProxyArt.Make($"pieces/{id}.glb");
        if (look == null) return null;
        look.Name = $"Sky_{kind}_{index}"; ProxyArt.Mark(look); parent.AddChild(look); Rest(look);
        if (look.IsInsideTree()) look.GlobalPosition = at; else look.Position = at;
        return look;
    }

    /// <summary>Dresses one of combat's sin motes (a MeshInstance3D named SinMote_&lt;sin id&gt;) with its crowned orb: the sphere's
    /// render goes, the piece rides along as child "PropLook". SetState(mote, "cancel") shows the virtue's burst.</summary>
    public static Node3D DressMote(MeshInstance3D mote)
    {
        if (mote == null || !mote.Name.ToString().StartsWith("SinMote_")) return null;
        if (mote.GetNodeOrNull<Node3D>("PropLook") is { } had) return had;
        var id = "CE_sin_mote_" + mote.Name.ToString().Substring(8);
        if (!ProxyArt.On || !ProxyArt.Has($"pieces/{id}.glb")) return null;
        var look = ProxyArt.Make($"pieces/{id}.glb");
        if (look == null) return null;
        look.Name = "PropLook"; ProxyArt.Mark(look); mote.AddChild(look); Rest(look);
        look.Position = new Vector3(0, -0.35f, 0);   // the orb's centre on the mote's
        Remiris.World.LayerSwap.Set(mote, 0);
        return look;
    }

    /// <summary>Dresses every named stand-in under an arena node. Returns how many boxes got a piece.</summary>
    public static int SwapBoxes(Node arena, string bossId)
    {
        int n = 0;
        if (arena != null) foreach (var c in arena.GetChildren()) if (c is CsgBox3D b && SwapBox(b, bossId) != null) n++;
        return n;
    }

    static Aabb Bounds(Node3D root)
    {
        Aabb? a = null;
        foreach (var n in root.FindChildren("*", "MeshInstance3D", true, false))
            if (n is MeshInstance3D m && m.Mesh != null)
            {
                var t = Transform3D.Identity; bool shown = true;
                for (Node x = m; x != null && x != root; x = x.GetParent()) if (x is Node3D d) { t = d.Transform * t; shown &= d.Visible; }
                if (!shown) continue;
                var b = t * m.GetAabb(); a = a == null ? b : a.Value.Merge(b);
            }
        return a ?? new Aabb(Vector3.Zero, Vector3.One);
    }

    /// <summary>Hides every alternate-state node under <paramref name="root"/> (and the Cassius priest lights): the start state.</summary>
    /// <summary>The city works (art 12/04, the gold sink): work id (city_works.json) -> its piece pieces/CW_&lt;id&gt;.glb, about 16 x 16 m,
    /// street side +Z. Children: ruined (stage 0), s1..s3 (each stage adds to the ones before), scaffold (while a stage builds).</summary>
    public static readonly string[] Works = { "lamps", "wells", "market", "harbour", "roads", "mending", "walls", "archive" };

    /// <summary>Puts (or updates) a funded work's look under <paramref name="parent"/>: stage 0 shows it ruined, stage n shows stages
    /// 1..n, and word "scaffold" (or "building") adds the scaffold while the next stage goes up. Same signature as the quests
    /// thread's CityWorks.Look, so <c>CityWorks.Look = ProxyProps.Work</c> (or a lambda round it) wires it. Look only, no collision.
    /// Returns the look, or null when the proxy set is off or the work has no piece.</summary>
    public static Node3D Work(Node parent, string workId, int stage, string word = null)
    {
        if (parent == null || !ProxyArt.On || string.IsNullOrEmpty(workId) || !ProxyArt.Has($"pieces/CW_{workId}.glb")) return null;
        string name = "Work_" + workId;
        var look = parent.GetNodeOrNull<Node3D>(name);
        if (look == null)
        {
            look = ProxyArt.Make($"pieces/CW_{workId}.glb");
            if (look == null) return null;
            look.Name = name; ProxyArt.Mark(look); parent.AddChild(look); Rest(look);
        }
        WorkStage(look, stage, word is "scaffold" or "building");
        return look;
    }

    /// <summary>Shows a work look's stage: ruined at 0, s1..s<paramref name="stage"/> after, scaffold while building.</summary>
    public static void WorkStage(Node3D look, int stage, bool building)
    {
        if (look == null) return;
        void Show(string n, bool on) { if (look.FindChild(n, true, false) is Node3D x) x.Visible = on; }
        Show("ruined", stage <= 0);
        for (int k = 1; k <= 3; k++) Show($"s{k}", stage >= k);
        Show("scaffold", building);
    }

    public static void Rest(Node root)
    {
        if (root == null) return;
        foreach (var n in root.FindChildren("*", "", true, false))
            if (n is Node3D d && (System.Array.IndexOf(Alt, d.Name.ToString()) >= 0 && d.Name != "lit" && d.Name != "dark" || d.Name.ToString().StartsWith("light_"))) d.Visible = false;
    }

    /// <summary>The five fingers in brazier order round Cassius's landing (brazier k burns for priest k).</summary>
    public static readonly string[] Priests = { "almoner", "shepherd", "mender", "reader", "chandler" };

    /// <summary>Cassius's priest braziers: brazier k shows priest k's colour while that priest lives, and goes dark when spent.
    /// Returns how many lights changed (1 per arena).</summary>
    public static int PriestLight(Node root, string priest, bool on)
    {
        int k = System.Array.IndexOf(Priests, priest), n = 0;
        if (root == null || k < 0) return 0;
        var braziers = new List<Node>();
        foreach (var x in root.FindChildren("AR_cas_priest_light*", "", true, false)) braziers.Add(x);
        braziers.Sort((a, b) => string.CompareOrdinal(a.Name, b.Name));
        if (k >= braziers.Count) return 0;
        foreach (var x in braziers[k].FindChildren("light_*", "", true, false))
            if (x is Node3D d && d.Name.ToString().StartsWith("light_" + priest)) { d.Visible = on; n++; }
        return n;
    }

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
        foreach (var main in new[] { "roots", "column", "web", "cloth", "bale", "moss", "wick", "crate", "strand_a", "strand_b", "whole" }) Show(main, !gone && s != "collapsed" && s != "rebuilding");
        switch (s)
        {
            case "unlit" or "dead" or "dormant": Show("flame", false); break;
            case "lit" or "relit" or "burning": Show("flame", true); if (s == "burning") { Show("fire", true); Show("smoke", true); } if (N("sigil") != null) Show("sigil", true); break;
            case "doused": Show("flame", false); Show("smoke", true); break;
            case "smouldering": Show("smoke", true); break;
            case "burnt" or "ash" or "charred" or "gone": Show("flame", false); Show("ash", true); Show("charred", true); Show("burnt", true); break;
            case "collapsed": Show("collapsed", true); break;
            case "heating": Show("heat", true); break;
            case "blown": Show("leaf_L", false); Show("leaf_R", false); Show("spill", true); break;
            case "live" or "charged": Show("arc", true); break;
            case "ringing": Show("rings", true); break;
            case "glowing": Show("glow", true); break;
            case "cracked" or "dropped": Show("crack", true); Show("dropped", true); break;
            case "built": Show("heap", false); Show("stair", true); break;
            case "open" or "opening": Show("leaf", false); Show("swung", true); if (N("closed") == null) Show("open", true); if (s == "opening") Show("glow", true); break;
            case "shut" or "idle": Show("whole", true); Show("bare", true); Show("leaf", true); Show("heap", true); Show("set", true); Show("figure", true); Show("coil", true); Show("chain", true); Show("bar", true); foreach (var m in new[] { "stand", "lever", "line", "sludge", "stack", "held", "membrane", "tower" }) Show(m, true); break;
            // boss arenas (art 12/04)
            case "found": Show("found", true); Show("book", false); break;
            case "freed": Show("figure", false); Show("coil", false); Show("chain", false); if (N("chain") != null) { Show("leaf", false); Show("open", true); } break;
            case "overturned": Show("set", false); Show("overturned", true); break;
            case "lifted": Show("lifted", true); break;
            case "torn": Show("cloth", false); Show("torn", true); break;
            case "unbarred" or "released" or "raised": Show("bar", false); Show("leaf", false); Show("raised", true); break;
            case "loosed": Show("chain", false); Show("loosed", true); break;
            case "cleansed": Show("sludge", false); Show("cleansed", true); break;
            case "smashed": Show("rack", false); Show("smashed", true); break;
            case "running": Show("run", true); break;
            case "rubbed": Show("spines", false); Show("run", false); break;
            case "read_back": Show("clause", false); Show("broken", true); break;
            case "written": Show("glow", true); break;
            case "dying" or "out": Show("lamp", false); Show("hum", false); break;
            case "surging": Show("lamp", false); Show("surge", true); Show("arc", true); break;
            case "drunk": Show("flame", false); Show("dim", true); break;
            case "pulling": Show("floodline", true); break;
            case "rising": Show("rising", true); break;
            case "mantle": Show("open", true); Show("closed", false); break;
            case "kneeling": Show("glow", true); break;
            case "broken": foreach (var m in new[] { "pillar", "pot", "awning", "bale", "tower", "row", "rack", "lamp", "set" }) Show(m, false); Show("rubble", true); Show("broken", true); break;
            case "dark": if (!dawnLit) { Show("lamp", false); Show("flame", false); Show("hum", false); } break;
            case "ink-run" or "ink_run": Show("run", true); break;
            // story's props (12/04)
            case "draining": Show("sludge", false); Show("drain", true); break;
            case "flooding": Show("flood", true); break;
            case "kicked": Show("stand", false); Show("clause", false); Show("kicked", true); break;
            case "pulled": Show("lever", false); Show("pulled", true); break;
            case "cut": Show("line", false); Show("cut", true); break;
            case "greying": Show("grey", true); break;
            // the Celestial (12/04)
            case "thrown" or "spent": Show("held", false); break;
            case "cancel" or "cancelled": Show("cancel", true); break;
            case "fell": Show("tower", false); Show("leaf", false); Show("broken", true); break;
            case "tied" or "lost": Show("glow", true); break;
            case "bloom" or "touched" or "koi_run" or "singing" or "lures": Show("glow", true); break;
            case "slick": Show("slick", true); break;   // the reef break while the sludge-dumpers live ("clean" or "idle" clears it)   // coast: dusk blooms, the waystone, the Koi channel
            case "socket_lit" or "set" or "held_down": Show("glow", true); break;
            case "parted": Show("membrane", false); Show("open", true); break;
            case "dimmed": Show("dim", true); break;
            // the Verge (12/04)
            case "rebuilding": Show("burnt", true); Show("scaffold", true); break;
            case "fixed" or "mended": Show("set", false); Show("fixed", true); break;
            case "grown" or "gifted": Show("bare", false); Show("grown", true); break;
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
