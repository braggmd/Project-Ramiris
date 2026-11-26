using System.Collections.Generic;
using System.Linq;

namespace Remiris.Tuning;

/// <summary>F3 tag chips, grouped by kind instead of alphabetically.</summary>
public static class TagGroups
{
    public enum Kind { Powers, Effects, Damage, Mechanics }

    public static readonly Kind[] Order = { Kind.Powers, Kind.Effects, Kind.Damage, Kind.Mechanics };

    static readonly string[] Powers =
    {
        "Pyre", "Aqua", "Hoarfrost", "Volt", "Thrum", "Dawnlight", "Draw", "Shared", "Ranges", "Dual power",
    };
    static readonly string[] Effects = { "Heal", "AI / Stealth", "Aqua", "Volt" };
    static readonly string[] Damage = { "Combat", "Dual power", "Hoarfrost", "Volt" };
    static readonly string[] Mechanics =
    {
        "Movement", "Stamina", "Lock-on", "Wall-run", "Time", "Syncs", "Environment", "Cast", "Pool", "AI", "Aqua", "Volt", "Materials",
    };

    public static Kind Of(string category)
    {
        if (Powers.Contains(category)) return Kind.Powers;
        if (Effects.Contains(category)) return Kind.Effects;
        if (Damage.Contains(category)) return Kind.Damage;
        return Kind.Mechanics;
    }

    public static string Label(Kind kind) => kind switch
    {
        Kind.Powers => "Powers",
        Kind.Effects => "Effects",
        Kind.Damage => "Damage",
        _ => "Mechanics",
    };

    public static IEnumerable<string> InGroup(Kind kind, IEnumerable<string> categories)
    {
        var have = new HashSet<string>(categories);
        var preferred = kind switch
        {
            Kind.Powers => Powers,
            Kind.Effects => Effects,
            Kind.Damage => Damage,
            _ => Mechanics,
        };
        foreach (var name in preferred)
            if (have.Contains(name)) yield return name;
        foreach (var name in have.OrderBy(s => s))
            if (Of(name) == kind && !preferred.Contains(name)) yield return name;
    }
}
