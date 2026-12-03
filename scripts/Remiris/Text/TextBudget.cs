using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Remiris.Text;

/// <summary>
/// UI overflow check (systems 12/03, DRAFT). data/text/budgets.json gives a width in pixels (at the 1600 x 900 layout) and a
/// font size for each key pattern ("ui.pause.tabs.*" = a tab label). Every matching line is measured with the default font,
/// in English and in the pseudo-locale (the long-language stand-in: German and French run 30-40% longer). Lines that do not
/// fit are listed; wrapped boxes give a line count instead of a single line.
/// </summary>
public static class TextBudget
{
    public sealed record Budget(string Pattern, int Width, int FontSize, int Lines);
    public sealed record Over(string Key, string Pattern, float English, float Pseudo, int Width, int Lines);

    public static List<Budget> Load(string path = "res://data/text/budgets.json")
    {
        var res = new List<Budget>();
        if (!Godot.FileAccess.FileExists(path)) return res;
        var root = Json.ParseString(Godot.FileAccess.GetFileAsString(path)).AsGodotDictionary();
        foreach (var b in root["budgets"].AsGodotArray())
        {
            var d = b.AsGodotDictionary();
            res.Add(new Budget(d["match"].AsString(), d["width"].AsInt32(), d["fontSize"].AsInt32(), d.ContainsKey("lines") ? d["lines"].AsInt32() : 1));
        }
        return res;
    }

    /// <summary>Same wildcard as the achievements: '*' is one or more key parts.</summary>
    public static bool Matches(string pattern, string key)
    {
        if (!pattern.Contains('*')) return pattern == key;
        var p = pattern.Split('*');
        return key.StartsWith(p[0]) && key.EndsWith(p[^1]) && key.Length > p[0].Length + p[^1].Length;
    }

    public static float Measure(string s, int fontSize, Font font = null)
    {
        font ??= ThemeDB.FallbackFont;
        // {braces} are filled at run time: measure a 10-character stand-in, the usual name or number length
        s = GameText.Fill(System.Text.RegularExpressions.Regex.Replace(s, @"\{[A-Za-z_][A-Za-z0-9_]*\}", "WWWWWWWWWW"));
        return font.GetStringSize(s, HorizontalAlignment.Left, -1, fontSize).X;
    }

    static int LinesFor(string s, int width, int fontSize, Font font)
    {
        font ??= ThemeDB.FallbackFont;
        // Greedy word wrap, the same rule Label autowrap uses closely enough for a budget
        int lines = 1; float x = 0, space = font.GetStringSize(" ", HorizontalAlignment.Left, -1, fontSize).X;
        foreach (var w in s.Split(' '))
        {
            float ww = Measure(w, fontSize, font);
            if (x > 0 && x + space + ww > width) { lines++; x = ww; }
            else x += (x > 0 ? space : 0) + ww;
        }
        return lines;
    }

    public static List<Over> Check(IReadOnlyDictionary<string, string> en, List<Budget> budgets, Font font = null)
    {
        var res = new List<Over>();
        foreach (var (k, v) in en)
        {
            var b = budgets.FirstOrDefault(b => Matches(b.Pattern, k));
            if (b == null) continue;
            string p = GameText.PseudoOf(v);
            float we = Measure(v, b.FontSize, font), wp = Measure(p, b.FontSize, font);
            if (b.Lines <= 1) { if (wp > b.Width) res.Add(new Over(k, b.Pattern, we, wp, b.Width, 1)); }
            else
            {
                int n = LinesFor(p, b.Width, b.FontSize, font);
                if (n > b.Lines) res.Add(new Over(k, b.Pattern, we, wp, b.Width, n));
            }
        }
        return res;
    }
}
