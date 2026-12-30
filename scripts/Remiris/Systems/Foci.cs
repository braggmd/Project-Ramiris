using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.Story;

namespace Remiris.Systems;

/// <summary>Foci (Oriid's genre lock 12/05, O2; plan phase 2, 12/10): the ranged play. A focus is held in the casting
/// hand and only SHAPES the Ramiri the player holds (it bends it, never makes it): scatter, lob, lance, mine. Found or
/// bought (for glints); each levels with use. Data: data/items/foci.json [DRAFT - Claude]. Every power has foci (12/10):
/// a power's first focus waits in its labyrinth's Keeper room (given when the labyrinth is cleared), the second is bought
/// for glints once the power is held. A focus's power is its labyrinth id (pyre, hoarfrost, volt, aqua, thrum, draw, dawnlight).
/// State is world values, so it saves with everything else: ws.focus.own.&lt;id&gt; = 1, ws.focus.xp.&lt;id&gt;, ws.focus.on.&lt;power&gt; = id.
/// The shapes are cast by PolarityCaster (PolarityCasterFoci.cs).</summary>
public static class Foci
{
    public const string DataPath = "res://data/items/foci.json";

    public sealed class Def
    {
        public string Id = "", Name = "", Power = "", Shape = "", Found = "", Text = "", Labyrinth = "";
        public Remiris.Shared.Polarity Polarity => PolarityOf(Power);
        public float Damage = 1f, Spread = 12f, Range = 20f, Radius = 3f;
        public int Count = 1, Price;
        /// <summary>Set on a cast the player built (Casts.cs, Oriid 12/29); null on a found focus.</summary>
        public Casts.Twist Twist;
    }

    static readonly Dictionary<string, Def> _defs = new();
    static int[] _levels = { 0, 8, 20, 40, 70 };
    static float _levelBonus = 0.08f;
    public static IReadOnlyDictionary<string, Def> All { get { Load(); return _defs; } }
    public static event System.Action Changed;

    public static void Load()
    {
        if (_defs.Count > 0 || !FileAccess.FileExists(DataPath)) return;
        using var doc = JsonDocument.Parse(FileAccess.GetFileAsString(DataPath), new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        var root = doc.RootElement;
        if (root.TryGetProperty("levels", out var lv)) _levels = lv.EnumerateArray().Select(x => x.GetInt32()).ToArray();
        if (root.TryGetProperty("levelBonus", out var lb)) _levelBonus = lb.GetSingle();
        foreach (var f in root.GetProperty("foci").EnumerateArray())
        {
            string S(string k) => f.TryGetProperty(k, out var v) ? v.GetString() ?? "" : "";
            float F(string k, float or) => f.TryGetProperty(k, out var v) ? v.GetSingle() : or;
            var d = new Def
            {
                Id = S("id"), Name = S("name"), Power = S("power"), Shape = S("shape"), Found = S("found"), Text = S("text"), Labyrinth = S("labyrinth"),
                Damage = F("damage", 1f), Spread = F("spread", 12f), Range = F("range", 20f), Radius = F("radius", 3f),
                Count = (int)F("count", 1f), Price = (int)F("price", 0f),
            };
            _defs[d.Id] = d;
        }
    }

    public static Def Get(string id) { Load(); return id != null && _defs.TryGetValue(id, out var d) ? d : Casts.IsBuilt(id) ? Casts.DefOf(id[Casts.IdPrefix.Length..]) : null; }
    /// <summary>The power id a focus names for a polarity: its labyrinth's id ("pyre" for Thermal).</summary>
    public static string PowerOf(Remiris.Shared.Polarity p) => Labyrinths.Of(p).Id;
    public static Remiris.Shared.Polarity PolarityOf(string power) => Labyrinths.All.FirstOrDefault(d => d.Id == power)?.Power ?? Remiris.Shared.Polarity.Thermal;
    public static bool KnownPower(string power) => Labyrinths.All.Any(d => d.Id == power);
    public static IEnumerable<Def> For(string power) { Load(); return _defs.Values.Where(d => d.Power == power); }

    /// <summary>Owned: found, bought, or waiting in a labyrinth already cleared (an old save picks it up on load).</summary>
    public static bool Owns(string id) => Casts.IsBuilt(id) ? Get(id) != null : WorldState.GetInt("focus.own." + id) > 0 || (Get(id) is { Labyrinth: not "" } d && Labyrinths.Cleared(d.Labyrinth));

    /// <summary>Clearing a labyrinth gives the focus waiting in its Keeper room. Call once at boot; safe to call again.</summary>
    public static System.Action<string> Post;
    static bool _watching;
    public static void Watch()
    {
        if (_watching) return;
        _watching = true;
        Remiris.Core.StoryFlags.FlagSet += f =>
        {
            if (!f.StartsWith(Labyrinths.Prefix) || !f.EndsWith(".cleared")) return;
            var lab = f.Substring(Labyrinths.Prefix.Length, f.Length - Labyrinths.Prefix.Length - ".cleared".Length);
            foreach (var d in All.Values.Where(d => d.Labyrinth == lab).ToList()) Give(d.Id, Post);
        };
    }
    public static int Xp(string id) => WorldState.GetInt("focus.xp." + id);
    public static int MaxLevel => _levels.Length;
    /// <summary>1 .. MaxLevel by use.</summary>
    public static int Level(string id) { Load(); int xp = Xp(id), l = 1; for (int i = 1; i < _levels.Length; i++) if (xp >= _levels[i]) l = i + 1; return l; }
    /// <summary>Uses needed for the next level, or 0 at the top.</summary>
    public static int ToNext(string id) { int l = Level(id); return l >= _levels.Length ? 0 : _levels[l] - Xp(id); }
    /// <summary>Damage multiplier from the focus's level (level 1 = x1).</summary>
    public static float LevelMult(string id) => 1f + _levelBonus * (Level(id) - 1);

    /// <summary>The focus held for <paramref name="power"/> ("pyre"), or null for a bare hand (the plain cast).</summary>
    public static Def Equipped(string power)
    {
        var id = WorldState.Get("focus.on." + power, "");
        return id != "" && Owns(id) ? Get(id) : null;
    }

    /// <summary>The player gets a focus (found or bought). The first focus for a power is held at once.</summary>
    public static bool Give(string id, System.Action<string> post = null)
    {
        var d = Get(id);
        if (d == null || WorldState.GetInt("focus.own." + id) > 0) return false;
        bool newShape = !Casts.Knows(d.Shape);   // 12/30: a first focus of a shape opens it for every power
        WorldState.Set("focus.own." + id, 1);
        bool first = Equipped(d.Power) == null;
        if (first) WorldState.Set("focus.on." + d.Power, id);
        post?.Invoke($"Focus found: {d.Name}. {(first ? "Held in the casting hand." : "Change foci in Skills > Foci.")}{(newShape && Casts.GetShape(d.Shape) is { } sh ? $" You can build your own casts with the {sh.Name} now." : "")}");
        Changed?.Invoke();
        return true;
    }

    /// <summary>Holds <paramref name="id"/> for its power, or a bare hand when <paramref name="id"/> is "" (with <paramref name="power"/>).</summary>
    public static void Equip(string power, string id)
    {
        if (id != "" && (!Owns(id) || Get(id)?.Power != power)) return;
        WorldState.Set("focus.on." + power, id);
        Changed?.Invoke();
    }

    /// <summary>Buys a focus for glints. Returns "" or why not.</summary>
    public static string Buy(string id)
    {
        var d = Get(id);
        if (d == null) return "No such focus.";
        if (Owns(id)) return "Already yours.";
        if (d.Price <= 0) return "Not for sale. " + d.Found;
        if (!Labyrinths.Holds(d.Polarity)) return $"Needs {Remiris.Shared.Elements.Label(d.Polarity)} first.";
        if (!Collectibles.SpendGlints(d.Price)) return $"Needs {d.Price} glints.";
        Give(id);
        return "";
    }

    /// <summary>A shaped cast that hit at least one foe: one use toward the next level. Returns true on a level up.</summary>
    public static bool Used(string id)
    {
        int l0 = Level(id);
        WorldState.Set("focus.xp." + id, Xp(id) + 1);
        bool up = Level(id) > l0;
        if (up) Changed?.Invoke();
        return up;
    }

    /// <summary>Data check for --validate-data.</summary>
    public static List<string> Validate()
    {
        var errs = new List<string>();
        Load();
        if (_defs.Count == 0) errs.Add("foci: no foci in " + DataPath);
        foreach (var d in _defs.Values)
        {
            if (d.Shape is not ("scatter" or "lob" or "lance" or "mine")) errs.Add($"foci: {d.Id} has unknown shape '{d.Shape}'");
            if (!KnownPower(d.Power)) errs.Add($"foci: {d.Id} shapes unknown power '{d.Power}'");
            if (d.Labyrinth != "" && d.Labyrinth != d.Power) errs.Add($"foci: {d.Id} waits in the {d.Labyrinth} labyrinth but shapes {d.Power}");
            if (d.Labyrinth == "" && d.Price <= 0 && !d.Found.StartsWith("The Pyre") && !d.Found.StartsWith("Won")) errs.Add($"foci: {d.Id} can't be had (no labyrinth, price or place)");
            if (d.Name == "" || d.Text == "") errs.Add($"foci: {d.Id} needs a name and text");
        }
        foreach (var lab in Labyrinths.All)
            if (!_defs.Values.Any(d => d.Power == lab.Id)) errs.Add($"foci: no focus for {lab.Id}");
        return errs;
    }
}
