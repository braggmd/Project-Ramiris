using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.World;

namespace Remiris.Systems;

/// <summary>v9 (OPTION, story thread 4e41680): the Field Grammar notebook. A page fills the first time its reaction happens
/// near the player (data/text/field_grammar_notebook.json). World pages come from ElementWorld's reaction events; the 18
/// power pages come from the cross-reaction code through <see cref="Fill"/>. Pages save as story flags grammar.page.&lt;id&gt;,
/// carry into New Game+ (Rebirth), and are apart from GrammarPct: the count changes no ending.</summary>
public static class GrammarNotebook
{
    public const string Path = "res://data/text/field_grammar_notebook.json", Prefix = "grammar.page.";
    public sealed record Page(string Id, string Kind, string Chapter, string Title, string Note);
    public static readonly List<Page> Pages = new();
    public static event Action<Page> Filled;
    /// <summary>How near the player a reaction must be to count (metres), when the player did not cause it.</summary>
    public static float Reach = 14f;
    static bool _loaded, _hooked;

    public static void Load(List<string> errors = null)
    {
        Pages.Clear(); _loaded = true;
        if (!FileAccess.FileExists(Path)) { errors?.Add("grammar notebook: file missing"); return; }
        var v = Json.ParseString(FileAccess.GetFileAsString(Path));
        if (v.VariantType != Variant.Type.Dictionary) { errors?.Add("grammar notebook: not JSON"); return; }
        foreach (var x in v.AsGodotDictionary()["pages"].AsGodotArray())
        {
            var d = x.AsGodotDictionary();
            string S(string k) => d.ContainsKey(k) ? d[k].AsString() : "";
            Pages.Add(new Page(S("id"), S("kind"), S("chapter"), S("title"), S("note")));
        }
        foreach (var g in Pages.GroupBy(p => p.Id).Where(g => g.Count() > 1)) errors?.Add("grammar notebook: page twice: " + g.Key);
    }

    static void Ensure() { if (!_loaded) Load(); }
    public static int Total { get { Ensure(); return Pages.Count; } }
    public static int Found => StoryFlags.All.Count(f => f.StartsWith(Prefix));
    public static bool Has(string id) => StoryFlags.Has(Prefix + id);

    /// <summary>Fill a page once. False when it is not a page or already filled.</summary>
    public static bool Fill(string id)
    {
        Ensure();
        var p = Pages.FirstOrDefault(x => x.Id == id);
        if (p == null || Has(id)) return false;
        StoryFlags.Set(Prefix + id);
        if (Found >= 10) StoryFlags.Set("achievement.grammar_ten");
        Remiris.Playtest.PlaytestLog.Ev("grammar.page", ("id", id));
        Filled?.Invoke(p);
        return true;
    }

    /// <summary>Listen to the world's reactions (once per process).</summary>
    public static void Hook()
    {
        if (_hooked) return;
        _hooked = true;
        ElementWorld.Reacted += OnReacted;
    }

    /// <summary>Where the player stands, or null (no player in the tree).</summary>
    public static Func<Vector3?> PlayerAt = () =>
    {
        var tree = Engine.GetMainLoop() as SceneTree;
        return tree?.GetFirstNodeInGroup("player") is Node3D n ? n.GlobalPosition : null;
    };

    /// <summary>Every seat's position (co-op: player 2 counts too). Null = PlayerAt only.</summary>
    public static Func<List<Vector3>> SeatsAt;

    /// <summary>True when a seat caused it: the source or one of its parents is a player (a cast spawned under player 2 too).</summary>
    public static bool ByPlayer(Node n)
    {
        for (; n != null && GodotObject.IsInstanceValid(n); n = n.GetParent()) if (n.IsInGroup("player")) return true;
        return false;
    }

    static bool NearSeat(Vector3 at)
    {
        if (SeatsAt?.Invoke() is { Count: > 0 } seats) return seats.Any(s => s.DistanceTo(at) <= Reach);
        return PlayerAt() is Vector3 p && p.DistanceTo(at) <= Reach;
    }

    static void OnReacted(ElementEvent e)
    {
        bool mine = ByPlayer(e.Source);
        if (!mine && !NearSeat(e.At)) return;
        if (PageFor(e) is string id) Fill(id);
    }

    /// <summary>The world page an element event fills, or null (the notebook's "find" rules).</summary>
    public static string PageFor(ElementEvent e)
    {
        var cell = ElementWorld.CellAt(e.At);
        bool onBody = e.Subject is StatusHost;
        Surface was = cell?.Base ?? Surface.None, now = cell?.Now ?? Surface.None;
        return e.Kind switch
        {
            ElementEventKind.Electrify when onBody => "wet_volt",
            ElementEventKind.Electrify when ElementWorld.Raining && cell?.Outdoors == true && now != Surface.Water => "rain_volt",
            ElementEventKind.Electrify when now == Surface.Metal => "metal_volt",
            ElementEventKind.Electrify when cell?.IsWet == true => "water_volt",
            ElementEventKind.Freeze when onBody => "wet_hoarfrost",
            ElementEventKind.Freeze when was == Surface.Mud || now == Surface.Mud => "mud_hoarfrost",
            ElementEventKind.Freeze => "water_hoarfrost",
            ElementEventKind.Douse => "burning_aqua",
            ElementEventKind.Shatter => "frozen_force",
            ElementEventKind.Brittle => "metal_hoarfrost",
            ElementEventKind.Thaw => "ice_pyre",
            ElementEventKind.Ignite when was == Surface.Sludge || now == Surface.Sludge => "sludge_pyre",
            ElementEventKind.Ignite when was == Surface.Mud => "mud_pyre",
            ElementEventKind.Ignite when was is Surface.Grass or Surface.Brush => "grass_pyre",
            ElementEventKind.Cleanse => "sludge_aqua",
            // fizzle (no reaction): the lesson pages (fire on mud or metal, water on bare earth)
            ElementEventKind.Fizzle when e.With == Stimulus.Heat && (e.Subject is Breakable { Mat: StructMat.Metal } || now == Surface.Metal) => "metal_pyre",
            ElementEventKind.Fizzle when e.With == Stimulus.Heat && now == Surface.Mud => "mud_pyre",
            ElementEventKind.Fizzle when e.With == Stimulus.Wet && now is Surface.None or Surface.Mud => "dirt_aqua",
            ElementEventKind.Condense => "steam_hoarfrost",
            ElementEventKind.GlyphGlow => "glyph_dawnlight",
            ElementEventKind.Overcharge => "crystal_volt",
            _ => null,
        };
    }
}
