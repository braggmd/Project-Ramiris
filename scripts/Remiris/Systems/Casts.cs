using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.Story;

namespace Remiris.Systems;

/// <summary>Build your own casts (Oriid's card 12/29): a cast = power + shape + twist, and overpowered mixes stay in.
/// Every power (12/30), four shapes, three twists (data/items/casts.json [DRAFT - Claude]). A built cast is a focus the
/// player made: it is held in the same slot (ws.focus.on.&lt;power&gt; = own_&lt;power&gt;), grows with use the same way and is thrown by
/// the same code (PolarityCasterFoci.cs, twists in PolarityCasterTwists.cs). A shape is known once any focus of that shape is
/// owned, for every power; every twist is open from the start. Saved as ws.cast.shape.&lt;power&gt; and ws.cast.twist.&lt;power&gt;.</summary>
public static class Casts
{
    public const string DataPath = "res://data/items/casts.json";
    public const string IdPrefix = "own_";

    public sealed class Power { public string Id = "", Word = "", Text = ""; }
    public sealed class Shape { public string Id = "", Name = "", Text = ""; public float Damage = 1f, Spread = 12f, Range = 20f, Radius = 3f; public int Count = 1; }
    public sealed class Twist { public string Id = "", Name = "", Text = ""; public int Jumps; public float Range, Keep = 1f, Delay, Refund, Heal; }

    static readonly List<Power> _powers = new();
    static readonly List<Shape> _shapes = new();
    static readonly List<Twist> _twists = new();
    static readonly Dictionary<string, Foci.Def> _built = new();
    public static IReadOnlyList<Power> Powers { get { Load(); return _powers; } }
    public static IReadOnlyList<Shape> Shapes { get { Load(); return _shapes; } }
    public static IReadOnlyList<Twist> Twists { get { Load(); return _twists; } }

    /// <summary>Every shape known, whatever foci are owned (the test world turns it on).</summary>
    public static bool AllKnown;

    static void Load()
    {
        if (_powers.Count > 0 || !FileAccess.FileExists(DataPath)) return;
        using var doc = JsonDocument.Parse(FileAccess.GetFileAsString(DataPath), new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        var root = doc.RootElement;
        static string S(JsonElement e, string k) => e.TryGetProperty(k, out var v) ? v.GetString() ?? "" : "";
        static float F(JsonElement e, string k, float or) => e.TryGetProperty(k, out var v) ? v.GetSingle() : or;
        foreach (var e in root.GetProperty("powers").EnumerateArray()) _powers.Add(new Power { Id = S(e, "id"), Word = S(e, "word"), Text = S(e, "text") });
        foreach (var e in root.GetProperty("shapes").EnumerateArray())
            _shapes.Add(new Shape { Id = S(e, "id"), Name = S(e, "name"), Text = S(e, "text"), Damage = F(e, "damage", 1f), Spread = F(e, "spread", 12f), Range = F(e, "range", 20f), Radius = F(e, "radius", 3f), Count = (int)F(e, "count", 1f) });
        foreach (var e in root.GetProperty("twists").EnumerateArray())
            _twists.Add(new Twist { Id = S(e, "id"), Name = S(e, "name"), Text = S(e, "text"), Jumps = (int)F(e, "jumps", 0f), Range = F(e, "range", 0f), Keep = F(e, "keep", 1f), Delay = F(e, "delay", 0f), Refund = F(e, "refund", 0f), Heal = F(e, "heal", 0f) });
    }

    public static Shape GetShape(string id) => Shapes.FirstOrDefault(s => s.Id == id);
    public static Twist GetTwist(string id) => Twists.FirstOrDefault(t => t.Id == id);
    public static string IdOf(string power) => IdPrefix + power;
    public static bool IsBuilt(string id) => id != null && id.StartsWith(IdPrefix) && Buildable(id[IdPrefix.Length..]);
    /// <summary>Can this power be built with (all seven, 12/30)?</summary>
    public static bool Buildable(string power) => Powers.Any(p => p.Id == power);

    /// <summary>A shape is known once any focus of that shape is owned, whatever its power.</summary>
    public static bool Knows(string shape) => GetShape(shape) != null && (AllKnown || Foci.All.Values.Any(f => f.Shape == shape && Foci.Owns(f.Id)));
    public static bool AnyKnown => Shapes.Any(s => Knows(s.Id));

    /// <summary>Shapes known, and a power held to throw them with, but no cast built yet: time for the card that tells the
    /// player the page is there (CombatPromptWatch).</summary>
    public static bool Untried => !AllKnown && AnyKnown && Powers.Any(p => Labyrinths.Holds(Foci.PolarityOf(p.Id))) && Powers.All(p => ShapeOf(p.Id) == "");

    public static string ShapeOf(string power) => WorldState.Get("cast.shape." + power);
    public static string TwistOf(string power) => WorldState.Get("cast.twist." + power);

    /// <summary>The cast built for a power as a focus definition, or null when none is built (or its shape is not known).</summary>
    public static Foci.Def DefOf(string power)
    {
        if (!Buildable(power)) return null;
        string shape = ShapeOf(power), twist = TwistOf(power);
        return Knows(shape) ? Mix(power, shape, twist) : null;
    }

    /// <summary>One mix as a focus definition. Null when a part is unknown to the data.</summary>
    public static Foci.Def Mix(string power, string shape, string twist)
    {
        var p = Powers.FirstOrDefault(x => x.Id == power);
        var s = GetShape(shape);
        var t = GetTwist(twist);
        if (p == null || s == null || t == null) return null;
        string key = $"{power}/{shape}/{twist}";
        if (_built.TryGetValue(key, out var d)) return d;
        return _built[key] = new Foci.Def
        {
            Id = IdOf(power), Name = $"{t.Name} {p.Word} {s.Name}", Power = power, Shape = shape, Twist = t, Found = "Your own.",
            Text = $"{p.Text} {s.Text} {t.Text}",
            Damage = s.Damage, Spread = s.Spread, Range = s.Range, Radius = s.Radius, Count = s.Count,
        };
    }

    /// <summary>Builds a cast for a power and holds it. Returns "" or why not.</summary>
    public static string Build(string power, string shape, string twist)
    {
        if (Mix(power, shape, twist) == null) return "That can't be built.";
        if (!Labyrinths.Holds(Foci.PolarityOf(power))) return $"Needs {Remiris.Shared.Elements.Label(Foci.PolarityOf(power))} first.";
        if (!Knows(shape)) return $"The {GetShape(shape).Name} needs a focus that throws one. Find or buy one first.";
        WorldState.Set("cast.shape." + power, shape);
        WorldState.Set("cast.twist." + power, twist);
        Foci.Equip(power, IdOf(power));
        return "";
    }

    /// <summary>Data check for --validate-data.</summary>
    public static List<string> Validate()
    {
        var errs = new List<string>();
        if (Powers.Count == 0 || Shapes.Count == 0 || Twists.Count == 0) errs.Add("casts: needs powers, shapes and twists in " + DataPath);
        foreach (var p in Powers) if (!Foci.KnownPower(p.Id) || p.Word == "") errs.Add($"casts: power '{p.Id}' is unknown or has no word");
        foreach (var lab in Labyrinths.All) if (!Buildable(lab.Id)) errs.Add($"casts: {lab.Id} can't be built with");
        foreach (var s in Shapes)
        {
            if (s.Id is not ("scatter" or "lob" or "lance" or "mine") || s.Name == "" || s.Text == "") errs.Add($"casts: shape '{s.Id}' is unknown or needs a name and text");
            if (!Foci.All.Values.Any(f => f.Shape == s.Id)) errs.Add($"casts: no focus teaches the shape '{s.Id}'");
        }
        foreach (var t in Twists)
        {
            if (t.Name == "" || t.Text == "") errs.Add($"casts: twist '{t.Id}' needs a name and text");
            bool ok = t.Id switch { "leap" => t.Jumps > 0 && t.Range > 0f, "echo" => t.Delay > 0f, "drink" => t.Refund > 0f, _ => false };
            if (!ok) errs.Add($"casts: twist '{t.Id}' is unknown or missing its numbers");
        }
        return errs;
    }
}
