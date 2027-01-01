using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;

namespace Remiris.Art;

/// <summary>v9 art swap (art thread 12/03): the proxy models (low-poly glTF, toon-band materials) replace the
/// greybox capsules, weapons and level boxes. Visuals only: colliders, hitboxes, timings and numbers are untouched.
/// The .glb files are not in git. <c>tools/fetch_proxy_art.sh</c> unpacks them into <c>res://art/proxy/</c>
/// (gitignored); without them, or with <c>-- --greybox</c> or REMIRIS_GREYBOX=1, everything stays greybox.
/// The greybox meshes stay in the tree (tests and systems read them) and render on no layer.</summary>
public static class ProxyArt
{
    public const string Root = "res://art/proxy";
    static bool? _on;
    static readonly Dictionary<string, PackedScene> Cache = new();

    /// <summary>True when the proxy set is unpacked and not switched off.</summary>
    public static bool On => _on ??= Probe();
    static bool Probe()
    {
        if (OS.GetCmdlineUserArgs().Contains("--greybox")) return false;
        if (System.Environment.GetEnvironmentVariable("REMIRIS_GREYBOX") == "1") return false;
        return ResourceLoader.Exists(Root + "/cast/player.glb");
    }
    /// <summary>Screens and tests: force the swap on or off (null = decide from the files again).</summary>
    public static void Force(bool? on) => _on = on;

    /// <summary>Proxy cast bodies over the player, companions and NPCs. Off by default: Oriid prefers the game's own
    /// character bodies (HumanRig) to the proxy cast meshes (comment on the before-and-after, 12/03). Weapons, foes,
    /// Keepers and level pieces still swap. <c>-- --proxy-cast</c> turns the cast bodies back on.</summary>
    public static bool CastBodies => _cast ??= OS.GetCmdlineUserArgs().Contains("--proxy-cast");
    static bool? _cast;
    public static void ForceCast(bool? on) => _cast = on;

    public static bool Has(string rel) => On && ResourceLoader.Exists($"{Root}/{rel}");

    /// <summary>A fresh instance of <c>res://art/proxy/&lt;rel&gt;</c>, or null when the swap is off or the file is missing.</summary>
    public static Node3D Make(string rel)
    {
        if (!On) return null;
        var path = $"{Root}/{rel}";
        if (!Cache.TryGetValue(path, out var ps))
        {
            ps = ResourceLoader.Exists(path) ? EngineCalls.Load<PackedScene>(path) : null;
            Cache[path] = ps;
        }
        var n = ps?.Instantiate() as Node3D;
        if (n != null) Toon(n);
        return n;
    }

    // ------------------------------------------------------------------ the combat thread's clip hookup
    /// <summary>The model goes under the actor as a child named "Look"; then the combat thread's
    /// <c>Remiris.Combat.CombatAnim.Hook(Node body, Node3D look)</c> picks the clip driver (bosses by BossRunner id, foes
    /// by EnemyDef id, companions by Who, wildlife by eco tag, the player by PlayerController). It is looked up at run
    /// time, so this builds before combat's patch lands; until then foes use <c>CombatAnimDriver.AttachFoe</c>.
    /// Returns the driver, or null when nothing is mapped.</summary>
    public static Node HookAnim(Node body, Node3D look, bool foeFallback = true)
    {
        _hook ??= typeof(Remiris.Combat.CombatAnim).GetMethod("Hook", new[] { typeof(Node), typeof(Node3D) });
        if (_hook != null) return _hook.Invoke(null, new object[] { body, look }) as Node;
        if (foeFallback && body is Remiris.AI.EnemyAI e && FoeLook(e.Def.Id, e.Tag) is { } fl)
        {   // older combat build: AttachFoe adds the model itself
            look.GetParent()?.RemoveChild(look);
            return Remiris.Combat.CombatAnimDriver.AttachFoe(e, look, fl.family);
        }
        return null;
    }
    static System.Reflection.MethodInfo _hook;
    public const string LookName = "Look";

    /// <summary>No driver yet: loop the model's idle (or stance / guard) clip so it is not frozen in its rest pose.</summary>
    public static void LoopIdle(Node3D look)
    {
        if (Remiris.Combat.CombatAnim.FindPlayer(look) is not AnimationPlayer ap) return;
        var idle = ap.GetAnimationList().FirstOrDefault(n => n.Contains("idle") || n.Contains("stance") || n.EndsWith("_guard"));
        if (idle == null) return;
        ap.GetAnimation(idle).LoopMode = Animation.LoopModeEnum.Linear;
        ap.Play(idle);
    }

    // ------------------------------------------------------------------ toon bands
    public const string ToonShaderPath = "res://art/toon/toon_band.gdshader";
    static Shader _toon;
    static readonly Color Dusk = new("3a3448");
    static readonly Dictionary<Material, ShaderMaterial> ToonCache = new();

    /// <summary>Swap every toon_* material under <paramref name="root"/> for the toon band shader (the same rule as
    /// art/toon/apply_toon.gd, done at run time so it holds whatever import settings a file has). Returns slots changed.</summary>
    public static int Toon(Node root)
    {
        _toon ??= ResourceLoader.Exists(ToonShaderPath) ? EngineCalls.Load<Shader>(ToonShaderPath) : null;
        if (_toon == null) return 0;
        int n = 0;
        void Walk(Node node)
        {
            if (node is MeshInstance3D mi && mi.Mesh != null)
                for (int i = 0; i < mi.Mesh.GetSurfaceCount(); i++)
                {
                    var m = mi.Mesh.SurfaceGetMaterial(i);
                    if (m is not BaseMaterial3D b || !b.ResourceName.StartsWith("toon_")) continue;
                    if (!ToonCache.TryGetValue(m, out var t))
                    {
                        var a = b.AlbedoColor;
                        var shade = new Color(a.R * 0.47f + Dusk.R * 0.22f, a.G * 0.47f + Dusk.G * 0.22f, a.B * 0.47f + Dusk.B * 0.22f);
                        if (b.HasMeta("extras") && b.GetMeta("extras").VariantType == Variant.Type.Dictionary)
                        {
                            var ex = b.GetMeta("extras").AsGodotDictionary();
                            if (ex.ContainsKey("ramiris_toon") && ex["ramiris_toon"].VariantType == Variant.Type.Dictionary)
                            {
                                var rt = ex["ramiris_toon"].AsGodotDictionary();
                                if (rt.ContainsKey("shade")) shade = new Color((string)rt["shade"]);
                            }
                        }
                        t = new ShaderMaterial { Shader = _toon, ResourceName = b.ResourceName };
                        t.SetShaderParameter("albedo", a);
                        t.SetShaderParameter("shade", shade);
                        if (b.EmissionEnabled) t.SetShaderParameter("emission", b.Emission);
                        ToonCache[m] = t;
                    }
                    mi.SetSurfaceOverrideMaterial(i, t);
                    n++;
                }
            foreach (var c in node.GetChildren()) Walk(c);
        }
        Walk(root);
        return n;
    }

    /// <summary>Hide a greybox body: opaque, lit geometry under <paramref name="root"/> stops rendering (layer 0, no
    /// shadow). Transparent and unshaded things (tells, cones, VFX, labels) and anything under <paramref name="skip"/>
    /// keep showing. Returns how many were hidden.</summary>
    public static int HideGreybox(Node root, System.Func<Node, bool> skip = null)
    {
        int n = 0;
        void Walk(Node node)
        {
            if (skip != null && skip(node)) return;
            if (node.HasMeta(ProxyMeta)) return;
            if (node is GeometryInstance3D g && !(node is Label3D) && Opaque(g))
            {
                Remiris.World.LayerSwap.Set(g, 0);
                g.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
                n++;
            }
            foreach (var c in node.GetChildren()) Walk(c);
        }
        Walk(root);
        return n;
    }

    /// <summary>Set on every proxy instance, so a second hide pass leaves it alone.</summary>
    public const string ProxyMeta = "proxy_art";
    public static T Mark<T>(T n) where T : Node { n.SetMeta(ProxyMeta, true); return n; }

    static bool Opaque(GeometryInstance3D g)
    {
        if (g.MaterialOverride != null) return Lit(g.MaterialOverride);
        if (g is CsgShape3D csg) return csg.Get("material").As<Material>() is not Material m || Lit(m);
        if (g is MeshInstance3D mi && mi.Mesh != null)
        {
            for (int i = 0; i < mi.Mesh.GetSurfaceCount(); i++)
                if (!Lit(mi.GetActiveMaterial(i))) return false;
            return true;
        }
        return false;
    }
    static bool Lit(Material m) => m == null || m is StandardMaterial3D s
        && s.Transparency == BaseMaterial3D.TransparencyEnum.Disabled
        && s.ShadingMode != BaseMaterial3D.ShadingModeEnum.Unshaded;

    // ------------------------------------------------------------------ what wears what
    /// <summary>Weapon item id -> proxy weapon file (weapons/&lt;id&gt;.glb).</summary>
    public static string WeaponFile(string itemId)
    {
        if (string.IsNullOrEmpty(itemId)) return null;
        string id = itemId switch
        {
            "lamplighters_hookblade" => "hookblade",
            "solari_sunsabre" => "sunsabre",
            "clan_sickle_sword" => "sickle_sword",
            "guard_flechette" => "flechette",
            "thalor_boarding_spear" => "boarding_spear",
            "hunters_javelin" => "javelin",
            "rondel_dagger" => "rondel",
            "veyra_ore_hammer" => "ore_hammer",
            "masons_mallet" => "mason_mallet",
            _ => itemId,
        };
        return $"weapons/{id}.glb";
    }

    /// <summary>Companion id -> (cast model, default weapon).</summary>
    public static readonly Dictionary<string, (string model, string weapon)> Cast = new()
    {
        ["player"] = ("player", null),
        ["saiya"] = ("saiya", "twin_stilettos"),
        ["rhen"] = ("rhen", "sickle_sword"),
        ["kaelin"] = ("kaelin", "quarterstaff"),
        ["lirael"] = ("lirael", "boarding_spear"),
        ["wade"] = ("wade", "knights_sword"),
        ["holm"] = ("holm", null),
        ["yard_knight"] = ("yard_knight", "knights_sword"),
        ["cassius"] = ("cassius", null),
    };

    /// <summary>Enemy kind -> foe family in anim/clips.json (EN_&lt;family&gt;_* clips, anim/&lt;file&gt;).</summary>
    public static readonly Dictionary<string, (string family, string file)> Foes = new()
    {
        ["cultist"] = ("cultist", "cult_cultist"),
        ["handler"] = ("handler", "cult_handler"),
        ["adept"] = ("adept", "cult_adept"),
        ["thrall"] = ("thrall", "cult_thrall"),
        ["thrall_pack"] = ("hunter", "cult_pack_hunter"),
        ["thrall_warden"] = ("warden", "cult_warden"),
        ["thrall_paviser"] = ("warden", "cult_warden"), ["thrall_herald"] = ("warden", "cult_warden"),   // the ranks wear the Warden body until art adds the pavise and horn
        ["thrall_hulk"] = ("hulk", "cult_hulk"),
        ["skirler"] = ("skirler", "cult_skirler"),
        ["binder"] = ("binder", "cult_binder"),
        ["thrall_hulk_claw"] = ("hulk_claw", "cult_hulk_claw"),
        ["thrall_hulk_shield"] = ("hulk_shield", "cult_hulk_shield"),
        ["beast"] = ("beast_hollowhorn", "beast_hollowhorn"),
    };

    /// <summary>Beast tribes all fight as the "beast" EnemyDef; the tribe (spawn tag "eco:beast_&lt;tribe&gt;") picks the body.</summary>
    public static readonly string[] BeastTribes = { "beast_hollowhorn", "beast_stiltwing", "beast_rimeback", "beast_brinejaw" };

    /// <summary>The clip family (EN_&lt;family&gt;_*) and anim file for a foe. Beasts read their tribe from the spawn tag; a
    /// Hulk tagged "claw" or "shield" wears that variant (Oriid 12/03: empty hand, claw, shield) until combat adds its own defs.
    /// Null when the foe has no proxy.</summary>
    public static (string family, string file)? FoeLook(string defId, string tag)
    {
        tag ??= "";
        if (defId == "beast")
        {
            foreach (var t in BeastTribes) if (tag.Contains(t)) return (t, $"{t}_anims.glb");
            return ("beast_hollowhorn", "beast_hollowhorn_anims.glb");
        }
        if (tag.StartsWith("eco:") && Remiris.Combat.CombatAnim.Section("wildlife", Remiris.AI.EnemyAI.WildArtKeyOf(tag[4..])) is { } wl && wl.TryGetProperty("set", out var ws))
            return (ws.GetString(), $"{ws.GetString()}_anims.glb");   // art 12/04: a wild animal that fights wears its own model (combat's wildlife driver plays it)
        if (defId == "thrall_hulk" && tag.Contains("claw")) defId = "thrall_hulk_claw";
        else if (defId == "thrall_hulk" && tag.Contains("shield")) defId = "thrall_hulk_shield";
        if (!Foes.TryGetValue(defId, out var f)) return null;
        return (f.family, $"{f.file}_anims.glb");
    }

    /// <summary>Boss id -> animated model (anim/&lt;file&gt;_anims.glb) and the weapon in its right hand.</summary>
    public static readonly Dictionary<string, (string file, string weapon)> Bosses = new()
    {
        ["keeper_cinder_warden"] = ("keeper_cinder_warden", null),
        ["keeper_rime_bride"] = ("keeper_rime_bride", null),
        ["keeper_linesman"] = ("keeper_linesman", null),
        ["keeper_drowned_mercy"] = ("keeper_drowned_mercy", null),
        ["keeper_bellwright"] = ("keeper_bellwright", null),
        ["keeper_last_listener"] = ("keeper_last_listener", null),
        ["keeper_kings_shadow"] = ("keeper_kings_shadow", null),
        ["archon_cassius"] = ("cassius", "knights_sword"),
        ["army_wade"] = ("wade_boss", "knights_sword"),
        // the five priests, Cassius's five fingers (art thread 12/04): props are part of each model
        ["hunt_almoner"] = ("priest_almoner", null),
        ["hunt_shepherd"] = ("priest_shepherd", null),
        ["hunt_mender"] = ("priest_mender", null),
        ["hunt_reader"] = ("priest_reader", null),
        ["hunt_chandler"] = ("priest_chandler", null),
        // the Celestial's puppet (story playtest 12/04: it showed the plain cultist body): moon-stone body in Cult rags, threads up
        ["celestial_puppet"] = ("celestial_puppet", null),
    };

    /// <summary>Labyrinth -> (wall piece, floor piece, pit piece) and each piece's footprint (w, h, d) in metres.</summary>
    public static readonly Dictionary<string, (string wall, string floor, string pit)> Kits = new()
    {
        ["hoarfrost"] = ("HF_wall_stone", "HF_floor_snow", "HF_floor_ice"),
        ["pyre"] = ("PY_wall_brick", "PY_floor_brick", "PY_floor_grate"),   // art 12/04: the Lamp Cellars are low brick vaults (v1 basalt kept for the furnace hall)
        ["aqua"] = ("AQ_wall_reef", null, null),
        ["thrum"] = ("TH_wall_root", "TH_floor_moss", null),
        ["draw"] = (null, "DW_floor_earth", null),
        ["dawnlight"] = (null, "DN_floor_temple", null),
        ["moon"] = ("MH_wall_pale", "MH_floor_pale", "MH_floor_black"),
        // v10 (12/04): Act 1 city rooms (shelter, Muster Stair, relief hall, shrine, temple, Observatory): timber-framed walls, brick floors
        ["slice_spaces"] = ("LU_timber_wall_plain", "PY_floor_brick", null),
        // v10 (12/04): Act 2's talk and hub spaces: old city stone and brick, until each place gets its own dressing
        ["act2_spaces"] = ("LU_old_wall_plain", "PY_floor_brick", null),
    };
    public static readonly Dictionary<string, Vector3> PieceSize = new()
    {
        ["HF_wall_stone"] = new(4f, 6f, 0.8f), ["HF_floor_snow"] = new(2f, 0.2f, 2f), ["HF_floor_ice"] = new(2f, 0.2f, 2f),
        ["PY_wall_basalt"] = new(4f, 6f, 0.8f), ["PY_floor_flag"] = new(2f, 0.2f, 2f), ["PY_wall_brick"] = new(4f, 4.5f, 0.6f), ["PY_floor_brick"] = new(2f, 0.12f, 2f), ["PY_floor_grate"] = new(2f, 0.2f, 2f),
        ["AQ_wall_reef"] = new(6f, 5.67f, 2f), ["TH_wall_root"] = new(6f, 5f, 1.1f), ["TH_floor_moss"] = new(10f, 0.5f, 10f),
        ["DW_floor_earth"] = new(10f, 0.4f, 10f), ["DN_floor_temple"] = new(16f, 1.8f, 16f),
        ["LU_timber_wall_plain"] = new(3f, 3.5f, 0.4f), ["LU_old_wall_plain"] = new(3f, 3.5f, 0.4f),   // v10: ProxyCity's wall module
        ["MH_wall_pale"] = new(4f, 8f, 1f), ["MH_floor_pale"] = new(4f, 0.3f, 4f), ["MH_floor_black"] = new(4f, 0.3f, 4f),
    };
}
