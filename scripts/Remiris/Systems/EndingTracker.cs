using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Remiris.Core;
using Remiris.Story;

namespace Remiris.Systems;

/// <summary>[DRAFT - Claude] endings thread 12/04. One read of the nine endings: for each, the gates it needs (from the
/// quests, the Moments' heart picks, the trials, the Field Grammar and the profile's seen endings) and which are met now.
/// The gates themselves stay in <see cref="Virtues.EndingOpen"/>; this only explains them (validate checks the two agree).
/// Canon: there is no ending menu and the player is never told about the Final King, so the player-facing text
/// (<see cref="Roads"/>) lists only endings this profile has already seen. <see cref="Report"/> is for QA and the debug page.</summary>
public static class EndingTracker
{
    public record Need(string Label, bool Met);
    public record Ending(string Id, string Name, string Power, string Virtue, string Heart);

    public static readonly Ending[] All =
    {
        new("ascension", "Ascension", "dawnlight", "Patience", "good"),
        new("saiyas_ascension", "Saiya's Ascension", "aqua", "Kindness", "good"),
        new("the_watch", "The Watch", "volt", "Diligence", "good"),
        new("the_parting", "The Parting", "hoarfrost", "Chastity", "good"),
        new("redemption", "Redemption", "draw", "Humility", "evil"),
        new("iron_seal", "The Iron Seal", "thrum", "Charity", "evil"),
        new("damnation", "Damnation", "pyre", "Temperance", "evil"),
        new("the_final_king", "The Final King", "", "", "good"),
        new("the_unmaking", "The Unmaking", "", "", "any"),
    };

    public static Ending Get(string id) => All.FirstOrDefault(e => e.Id == id);
    public static bool Seen(string id) => StoryFlags.Has("ngplus.seen." + id) || StoryFlags.Has("ending.cycle." + id);
    public static int SeenCount => All.Count(e => Seen(e.Id));

    static bool Shadow => StoryFlags.Has(Virtues.FlagShadow) || StoryFlags.Has(Virtues.FlagDawnSacrificed);
    static bool AnyOath => StoryFlags.All.Any(f => f.StartsWith("companion.") && f.EndsWith(".oath"));

    /// <summary>What an ending needs, in the order a run meets them. Same logic as Virtues.EndingOpen.</summary>
    public static List<Need> Needs(string id)
    {
        var (score, good, evil, turned) = Virtues.Gate();
        bool isEvil = Virtues.EvilRun, best = StoryFlags.Has(Virtues.FlagBestReady);
        int fg = Virtues.GrammarPct();
        string heart = $"heart {score:+0;-0;0} ({good} kind, {evil} cruel Moments, {turned} turned)";
        var goodHeart = new Need("a kind heart: " + heart, !isEvil);
        var noShadow = new Need("Dawnlight kept (no Shadow)", !Shadow);
        var bestNeed = new Need($"Best ready: seven Trials ({Labyrinths.TrialCount}/7), Field Grammar 100 ({fg}), own steps ({Labyrinths.OwnStepCount}/{Labyrinths.BestOwnStepsNeeded})", best);
        var notBest = new Need("Best not ready", !best);
        var fg60 = new Need($"Field Grammar 60+ ({fg})", fg >= 60);
        switch (id)
        {
            case "ascension": return new() { noShadow, goodHeart, bestNeed };
            case "saiyas_ascension": return new() { noShadow, goodHeart, bestNeed, new("Saiya sworn (oath)", StoryFlags.Has("companion.saiya.oath")), new("Saiya mastered (her rite at the tomb)", StoryFlags.Has("saiya.mastered")) };
            case "the_watch": return new() { noShadow, goodHeart, notBest, fg60 };
            case "the_parting": return new() { noShadow, goodHeart, notBest, fg60, new("a companion sworn (oath)", AnyOath) };
            case "redemption":
            case "iron_seal":
            case "damnation": return new() { new("a cruel heart, or the Shadow taken: " + heart, isEvil || Shadow) };
            case "the_final_king":
                return new() { noShadow, goodHeart, bestNeed, new($"all seven real endings seen ({All.Take(7).Count(e => Seen(e.Id))}/7)", Virtues.SevenSeen()) };
            case "the_unmaking": return new() { noShadow, goodHeart, notBest, new($"Field Grammar under 60 ({fg})", fg < 60) };
            default: return new();
        }
    }

    public static bool Open(string id) => Needs(id) is { Count: > 0 } n && n.All(x => x.Met);

    /// <summary>What a run is heading for: the open endings, plus the old four-way path (best/good/temp/bad by priests).</summary>
    public static string Heading()
    {
        var open = All.Where(e => Virtues.EndingOpen(e.Id)).Select(e => e.Name).ToList();
        string path = Campaign.EndingFor(Campaign.PriestsDown(), Labyrinths.TrialCount, Virtues.GrammarPct());
        return $"path {path} (priests down {Campaign.PriestsDown()}/{Campaign.PriestCount}); open: " + (open.Count == 0 ? "none" : string.Join(", ", open));
    }

    /// <summary>QA text: every ending, open or not, with what is missing.</summary>
    public static string Report()
    {
        var sb = new StringBuilder();
        sb.Append(Heading()).Append('\n');
        foreach (var e in All)
        {
            var n = Needs(e.Id);
            sb.Append(Open(e.Id) ? "[open] " : "[shut] ").Append(e.Name).Append(Seen(e.Id) ? " (seen)" : "");
            var miss = n.Where(x => !x.Met).Select(x => x.Label).ToList();
            if (miss.Count > 0) sb.Append(" - missing: ").Append(string.Join("; ", miss));
            sb.Append('\n');
        }
        return sb.ToString();
    }

    /// <summary>Player-facing ROADS text (notebook tab): only endings already seen on this profile, with the power each
    /// left in your hands. Unseen roads are blank lines, never named; the Final King is not counted or hinted.</summary>
    public static (string count, string body) Roads()
    {
        var sb = new StringBuilder();
        var real = All.Take(7).ToList();
        foreach (var e in real)
        {
            if (Seen(e.Id)) sb.Append("[b]").Append(e.Name).Append("[/b]  ").Append($"You carried {Cap(e.Power)} out of it. {e.Virtue}.").Append('\n');
            else sb.Append("[color=#777066]— a road not walked —[/color]\n");
        }
        if (Seen("the_unmaking")) sb.Append("\n[b]The Unmaking[/b]  The window stayed dark.\n");
        if (Seen("the_final_king")) sb.Append("\n[b]The Final King[/b]  The sentence is finished.\n");
        int n = real.Count(e => Seen(e.Id));
        return (n == 0 ? "No road walked yet" : $"{n} of 7 roads walked", sb.ToString());
    }

    static string Cap(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s[1..];

    /// <summary>Validate: the tracker and Virtues.EndingOpen agree on a spread of seeded states, and Roads never names an unseen ending.</summary>
    public static List<string> Validate()
    {
        var errs = new List<string>();
        var flags = StoryFlags.All.ToList();
        var grammar = Virtues.GrammarPct;
        try
        {
            void Check(string label)
            {
                foreach (var e in All)
                    if (Open(e.Id) != Virtues.EndingOpen(e.Id)) errs.Add($"endings: tracker and gates disagree on {e.Id} ({label})");
            }
            void Reset() => StoryFlags.ClearPrefix("");
            int[] fgs = { 0, 59, 60, 100 };
            foreach (int fg in fgs)
            {
                Virtues.GrammarPct = () => fg;
                Reset(); Check($"new, fg {fg}");
                StoryFlags.Set(Virtues.FlagBestReady); Check($"best, fg {fg}");
                StoryFlags.Set("companion.saiya.oath"); StoryFlags.Set("saiya.mastered"); Check($"best+saiya, fg {fg}");
                StoryFlags.Clear(Virtues.FlagBestReady); Check($"oath, fg {fg}");
                StoryFlags.Set(Virtues.FlagDawnSacrificed); Check($"shadow, fg {fg}");
                Reset(); foreach (var e in All.Take(7)) StoryFlags.Set("ngplus.seen." + e.Id); StoryFlags.Set(Virtues.FlagBestReady); Check($"seven seen, fg {fg}");
            }
            Reset();
            var (c0, b0) = Roads();
            if (b0.Contains("Ascension") || b0.Contains("Final King") || b0.Contains("Unmaking")) errs.Add("endings: ROADS names an unseen ending");
            StoryFlags.Set("ngplus.seen.the_watch");
            var (c1, b1) = Roads();
            if (!b1.Contains("The Watch") || !b1.Contains("Volt") || b1.Contains("Ascension") || c1 != "1 of 7 roads walked") errs.Add("endings: ROADS should show the Watch only");
            if (!Report().Contains("missing:")) errs.Add("endings: the QA report lists nothing missing on a fresh run");
        }
        catch (Exception ex) { errs.Add("endings: " + ex.Message); }
        finally
        {
            Virtues.GrammarPct = grammar;
            StoryFlags.Load(flags);
        }
        return errs;
    }

}
