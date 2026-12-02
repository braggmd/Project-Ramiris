using System.Collections.Generic;
using System.Linq;
using Remiris.Core;
using Remiris.Shared;

namespace Remiris.Story;

/// <summary>Oriid, 12/02/2026: each power comes from its own labyrinth, seven in all. Two the story leads to, three
/// that show on the map once the second is cleared, one hidden with the Rabbit Folk, and the last inside the First
/// King's tomb. Which power sits where is Oriid's order (Oriid via coordinator, 12/02/2026: Pyre, Hoarfrost, Volt, Aqua, Thrum,
/// Dawnlight in the First King's tomb, Draw in the hidden Rabbit Folk labyrinth). Place names are placeholders. It lives in this one table. In this build each King's Trial course stands in for the inside of one labyrinth (Claude's reading).
/// Gating is OFF by default: with it on, a power cannot be cast until its labyrinth is cleared.</summary>
public static class Labyrinths
{
    public enum Found { Story, MapAfterSecond, RabbitFolk, FirstKingsTomb }
    public sealed record Def(string Id, string Name, Polarity Power, Found How);

    /// <summary>Order = King's Trial index 0-6.</summary>
    public static readonly Def[] All =
    {
        new("pyre", "the first labyrinth", Polarity.Thermal, Found.Story),
        new("hoarfrost", "the second labyrinth", Polarity.Kinetic, Found.Story),
        new("volt", "the Volt labyrinth", Polarity.Electrostatic, Found.MapAfterSecond),
        new("aqua", "the Aqua labyrinth", Polarity.Aqua, Found.MapAfterSecond),
        new("thrum", "the far labyrinth", Polarity.Resonant, Found.MapAfterSecond),
        new("dawnlight", "the First King's tomb", Polarity.Luminous, Found.FirstKingsTomb),
        new("draw", "the hidden labyrinth in Rabbit Folk territory", Polarity.Gravitational, Found.RabbitFolk),
    };

    public const string Prefix = "labyrinth.";
    /// <summary>Off: every power is usable (the build as it was). On: a power needs its labyrinth. --labyrinth-gating turns it on.</summary>
    public static bool Gating;
    public static int Refusals { get; private set; }

    public static Def Of(Polarity p) => All.First(d => d.Power == p);
    public static bool Cleared(string id) => StoryFlags.Has(Prefix + id + ".cleared");
    public static int ClearedCount => All.Count(d => Cleared(d.Id));
    public static void Clear(string id) { if (All.Any(d => d.Id == id)) StoryFlags.Set(Prefix + id + ".cleared"); }
    /// <summary>A King's Trial course was finished: its labyrinth is cleared.</summary>
    public static void ClearTrial(int trial) { if (trial >= 0 && trial < All.Length) Clear(All[trial].Id); }

    public static bool Holds(Polarity p) => !Gating || Cleared(Of(p).Id);

    /// <summary>Does the player know where this one is? The two story ones always; three more after the second is
    /// cleared; the Rabbit Folk's only once they trust the player; the tomb only once the story opens it.</summary>
    public static bool Known(Def d) => Cleared(d.Id) || d.How switch
    {
        Found.Story => true,
        Found.MapAfterSecond => All.Count(x => x.How == Found.Story && Cleared(x.Id)) >= 2,
        Found.RabbitFolk => StoryFlags.Has(Prefix + "rabbit_way"),
        _ => StoryFlags.Has(Prefix + "tomb_open"),
    };

    /// <summary>Called by the caster before it spends. False = the power is still sealed (and the line to show).</summary>
    public static bool Allow(Polarity p, out string why)
    {
        why = "";
        if (Holds(p)) return true;
        Refusals++;
        why = $"{Affinity.Name(p)} is still sealed in its labyrinth.";
        return false;
    }

    public static IEnumerable<string> Lines()
    {
        foreach (var d in All)
        {
            if (Cleared(d.Id)) yield return $"[color=#f2c94c]{Affinity.Name(d.Power)}[/color]  held, from {d.Name}";
            else if (Known(d)) yield return $"{Affinity.Name(d.Power)}  sealed in {d.Name}";
            else yield return "?  a labyrinth nobody has told you of";
        }
    }
}
