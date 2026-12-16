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
    public static int ClearedCount
    {   // v10 clean-up (12/04): read every frame by the HUD; counted again only when a flag changes
        get
        {
            if (_clearedVersion != StoryFlags.Version) { _cleared = All.Count(d => Cleared(d.Id)); _clearedVersion = StoryFlags.Version; }
            return _cleared;
        }
    }
    static int _cleared, _clearedVersion = -1;

    // Second pass (Oriid 12/02: the Best ending needs every labyrinth done on the first pass and the second pass).
    // labyrinth.<id>.trial = the scored King's Trial; labyrinth.<id>.own_step = the personal step behind the tier 5 gate.
    public static bool TrialDone(string id) => StoryFlags.Has(Prefix + id + ".trial");
    public static bool OwnStepDone(string id) => StoryFlags.Has(Prefix + id + ".own_step");
    public static int TrialCount => All.Count(d => TrialDone(d.Id));
    public static int OwnStepCount => All.Count(d => OwnStepDone(d.Id));
    public const string DataPath = "res://data/labyrinths/labyrinths.json";
    static int? _ownSteps;
    /// <summary>How many own steps the Best ending asks for. One number, read from endings.best.ownSteps (open card with Oriid: 7 or 2).</summary>
    public static int BestOwnStepsNeeded
    {
        get
        {
            if (_ownSteps != null) return _ownSteps.Value;
            int fallback = Remiris.Shared.Constants.BestOwnStepsDefault;
            int value = fallback;
            if (Godot.FileAccess.FileExists(DataPath))
            {
                value = ReadOwnSteps(Godot.FileAccess.GetFileAsString(DataPath), fallback, out string warning);
                if (warning.Length > 0) Godot.GD.PushWarning("[labyrinths] " + DataPath + ": " + warning);
            }
            _ownSteps = value;
            return value;
        }
        set => _ownSteps = value;
    }
    /// <summary>endings.best.ownSteps. A missing field keeps <paramref name="fallback"/>. Broken JSON keeps the fallback
    /// and explains why in <paramref name="warning"/> (empty when the read was fine).</summary>
    public static int ReadOwnSteps(string json, int fallback, out string warning)
    {
        warning = "";
        try
        {
            using var doc = System.Text.Json.JsonDocument.Parse(json);
            if (doc.RootElement.TryGetProperty("endings", out var e) && e.TryGetProperty("best", out var b) && b.TryGetProperty("ownSteps", out var n)
                && n.ValueKind == System.Text.Json.JsonValueKind.Number)
                return n.GetInt32();
            return fallback;
        }
        catch (System.Text.Json.JsonException ex)
        {
            warning = "endings.best.ownSteps unreadable (" + ex.Message + "); using " + fallback;
            return fallback;
        }
    }

    public static bool BestReady => ClearedCount == All.Length && TrialCount == All.Length && OwnStepCount >= BestOwnStepsNeeded;
    public static void Clear(string id) { if (All.Any(d => d.Id == id)) StoryFlags.Set(Prefix + id + ".cleared"); }
    /// <summary>A King's Trial course was finished: its labyrinth is cleared.</summary>
    public static void ClearTrial(int trial) { if (trial >= 0 && trial < All.Length) Clear(All[trial].Id); }

    /// <summary>12/16: a power is held once its labyrinth is cleared, or once its source inside the labyrinth gave it
    /// (power.thrum at the singing tree, power.volt at the pylon...). Before, the source's flag was never read, so the
    /// Keeper's own puzzle (the Bellwright's bells, answered with Thrum) asked for a power the story still held sealed.</summary>
    public static bool Holds(Polarity p) => !Gating || Cleared(Of(p).Id) || StoryFlags.Has("power." + Of(p).Id);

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
