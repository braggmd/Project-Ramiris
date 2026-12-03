using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Remiris.Text;

/// <summary>--validate-data checks for the text loader, the pseudo-locale and the overflow budgets (systems 12/03).</summary>
public static class TextSelfTest
{
    public static List<string> Validate()
    {
        var errs = new List<string>();
        var en = GameText.LoadFolder(GameText.Folder);
        if (en.Count < 1000) errs.Add($"text: only {en.Count} lines flattened from data/text (expected 1200+)");
        foreach (var k in new[] { "ui.pause.tabs.journal" })
            if (!en.ContainsKey(k)) errs.Add($"text: key {k} missing (key scheme changed?)");
        if (en.Keys.Any(k => k.Contains(' '))) errs.Add("text: a key has a space in it: " + en.Keys.First(k => k.Contains(' ')));
        // brace fill
        if (GameText.Fill("{a} of {b} {c}", "a", 1, "b", "two") != "1 of two {c}") errs.Add("text: brace fill is wrong");
        // pseudo keeps braces and bbcode, lengthens, and is deterministic
        foreach (var s in new[] { "Press {button} to [b]open[/b] the door", "Journal", "Rest at the Lamplit Workshop" })
        {
            var p = GameText.PseudoOf(s);
            if (p != GameText.PseudoOf(s)) errs.Add("text: pseudo is not deterministic");
            if (!GameText.BracesIn(s).SequenceEqual(GameText.BracesIn(p))) errs.Add($"text: pseudo broke braces in '{s}'");
            if (s.Contains("[b]") && !(p.Contains("[b]") && p.Contains("[/b]"))) errs.Add($"text: pseudo broke bbcode in '{s}'");
            if (p.Length < s.Length * 1.3) errs.Add($"text: pseudo of '{s}' is not ~40% longer");
        }
        // every English line keeps its braces in each translation folder
        using (var d = DirAccess.Open(GameText.Folder))
            foreach (var loc in d?.GetDirectories() ?? new string[0])
                foreach (var (k, v) in GameText.LoadFolder(GameText.Folder + loc + "/"))
                {
                    if (!en.TryGetValue(k, out var e)) { GD.PushWarning($"[text] {loc}: {k} is not an English key"); continue; }
                    if (!GameText.BracesIn(e).OrderBy(x => x).SequenceEqual(GameText.BracesIn(v).OrderBy(x => x)))
                        errs.Add($"text: {loc}/{k} does not keep the English braces");
                }
        // budgets: patterns must match something; overflow is a warning list (the UI owner decides: shorten, wrap or widen)
        var budgets = TextBudget.Load();
        if (budgets.Count == 0) errs.Add("text: data/text/budgets.json has no budgets");
        foreach (var b in budgets)
            if (!en.Keys.Any(k => TextBudget.Matches(b.Pattern, k))) errs.Add($"text: budget {b.Pattern} matches no key");
        if (TextBudget.Measure("WWWW", 16) <= TextBudget.Measure("iiii", 16)) errs.Add("text: font measure is not working");
        var over = TextBudget.Check(en, budgets);
        var english = over.Where(o => o.English > o.Width && o.Lines <= 1).ToList();
        if (english.Count > 0)
            GD.PushWarning($"[text] {english.Count} lines overflow in ENGLISH: " + string.Join(", ", english.Take(6).Select(o => $"{o.Key} {o.English:0}/{o.Width}px")));
        if (over.Count > 0)
            GD.PushWarning($"[text] {over.Count} lines overflow in the pseudo-locale (+40%): " + string.Join(", ", over.Take(6).Select(o => o.Lines > 1 ? $"{o.Key} {o.Lines} lines" : $"{o.Key} {o.Pseudo:0}/{o.Width}px")));
        return errs;
    }
}
