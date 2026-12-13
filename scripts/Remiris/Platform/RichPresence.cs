using System.Collections.Generic;
using System.Linq;

namespace Remiris.Platform;

/// <summary>What friends see in the Steam list. Pure: state in, token and values out (data/platform/steam.json presence).
/// No spoilers (late places and the last two labyrinths are masked) and no meters (Heart, virtues, endings never shown).</summary>
public static class RichPresence
{
    public sealed class State
    {
        public bool Menu, Demo;
        public string Act = "prologue", Place = "city", Labyrinth = "";
        /// <summary>Chapter id (before, 1 to 5, after). Empty: read from <see cref="Act"/> (Oriid's chapter map, 12/13).</summary>
        public string Chapter = "";
        public int Seats = 1;
    }

    public static (string display, Dictionary<string, string> args) For(State s, PlatformHub.Config c)
    {
        var a = new Dictionary<string, string>();
        if (s.Menu) return ("#Status_Menu", a);
        string act = System.Array.IndexOf(Remiris.Story.QuestData.ActNames, s.Act) >= 0 ? s.Act : "prologue";
        a["ch"] = Remiris.Story.StoryChapters.Known(s.Chapter) ? s.Chapter : Remiris.Story.StoryChapters.OfAct(act);
        if (s.Demo) return ("#Status_Demo", a);
        if (!string.IsNullOrEmpty(s.Labyrinth))
        {
            a["lab"] = c.HiddenLabyrinths.Contains(s.Labyrinth) || !c.Tokens.ContainsKey("#Lab_" + s.Labyrinth) ? "old" : s.Labyrinth;
            return ("#Status_Labyrinth", a);
        }
        string place = string.IsNullOrEmpty(s.Place) ? "city" : s.Place;
        a["place"] = c.HiddenPlaces.Contains(place) || !c.Tokens.ContainsKey("#Place_" + place) ? "wilds" : place;
        return (s.Seats >= 2 ? "#Status_Coop" : "#Status_Act", a);
    }

    /// <summary>The string Steam would show, with tokens filled (tests and the HUD's own "what friends see" line).</summary>
    public static string Render(string display, Dictionary<string, string> args, PlatformHub.Config c)
    {
        string Fill(string text, int depth)
        {
            if (depth > 4) return text;
            foreach (var kv in args) text = text.Replace("%" + kv.Key + "%", kv.Value);
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] == '{' && i + 1 < text.Length && text[i + 1] == '#')
                {
                    int end = text.IndexOf('}', i);
                    if (end > i) { string tok = text.Substring(i + 1, end - i - 1); sb.Append(c.Tokens.TryGetValue(tok, out var v) ? Fill(v, depth + 1) : tok); i = end; continue; }
                }
                sb.Append(text[i]);
            }
            return sb.ToString();
        }
        return c.Tokens.TryGetValue(display, out var t) ? Fill(t, 0) : display;
    }

    public static List<string> Validate(PlatformHub.Config c)
    {
        var errs = new List<string>();
        if (c.Tokens.Count == 0) return errs;
        foreach (var kv in c.Tokens)
        {
            if (!kv.Key.StartsWith("#")) errs.Add($"presence: token {kv.Key} must start with #");
            string low = kv.Value.ToLowerInvariant();
            foreach (var bad in new[] { "heart", "virtue", "evil", "good path", "ending", "celestial", "moon", "cassius" })
                if (low.Contains(bad)) errs.Add($"presence: {kv.Key} gives away '{bad}'");
        }
        foreach (var ch in Remiris.Story.StoryChapters.Ids) if (!c.Tokens.ContainsKey("#Chapter_" + ch)) errs.Add("presence: no token for chapter " + ch);
        foreach (var r in Remiris.Systems.Achievements.Regions)
            if (!c.HiddenPlaces.Contains(r) && !c.Tokens.ContainsKey("#Place_" + r)) errs.Add("presence: region has no place token: " + r);
        var cases = new (State s, string want)[]
        {
            (new State { Menu = true }, "In the menus"),
            (new State { Chapter = "1", Place = "city" }, "Chapter 1: Nobody, the city"),
            (new State { Act = "4", Place = "kings_tomb" }, "Chapter 5: The Break, the wilds"),
            (new State { Act = "3", Labyrinth = "draw" }, "Chapter 4: The Open Board, in an old labyrinth"),
            (new State { Act = "2", Labyrinth = "volt" }, "Chapter 3: Pressure, in the Volt labyrinth"),
            (new State { Act = "2", Place = "twin_mirrors", Seats = 2 }, "Chapter 3: Pressure, the Twin Mirrors, two players"),
            (new State { Demo = true, Act = "prologue" }, "Playing the demo: The Festival"),
        };
        foreach (var (s, want) in cases)
        {
            var (d, a) = For(s, c);
            string got = Render(d, a, c);
            if (got != want) errs.Add($"presence: expected '{want}', got '{got}'");
            if (got.Length > 256) errs.Add("presence: longer than Steam's 256");
        }
        return errs;
    }
}
