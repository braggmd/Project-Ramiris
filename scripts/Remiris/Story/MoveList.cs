using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.Coop;
using Remiris.Core;
using Remiris.Field;
using Remiris.Player;
using Remiris.Shared;

namespace Remiris.Story;

/// <summary>
/// The in-game move list (pause > NOTEBOOK > MOVES) [DRAFT - Claude], from the story thread's data/text/move_list.json
/// (vault Claude/scripts/text/move_list.json, onboarding v2). Sections in order; each row shows its name, the glyphs of
/// its 'inputs' (resolved like the prompt cards) and its text. A row with a 'gate' shows once the gate is met:
///   power.&lt;name&gt; / "&lt;Name&gt; tier 1"   the player holds that power (no per-power tier yet: held = shown)
///   first power                    any power held
///   a &lt;slash|pierce|jab|blunt&gt; weapon   a weapon of that family held at some point (moves.held.&lt;class&gt;)
///   co-op                          co-op played (moves.coop)
///   co-op, seen once               that Tandem art went off once with this player in it (tandem.seen.&lt;name&gt;)
/// 'build' is for the team and is used only to name a Tandem art; it is never shown.
/// </summary>
public static class MoveList
{
    public sealed record Section(string Id, string Title);
    public sealed record Row(string Section, string Id, string Name, string[] Inputs, string Text, string Gate, string Build);
    public static readonly List<Section> Sections = new();
    public static readonly List<Row> Rows = new();
    static bool _loaded;

    public static readonly Dictionary<string, Polarity> PowerNames = new()
    {
        ["pyre"] = Polarity.Thermal, ["hoarfrost"] = Polarity.Kinetic, ["volt"] = Polarity.Electrostatic, ["aqua"] = Polarity.Aqua,
        ["thrum"] = Polarity.Resonant, ["draw"] = Polarity.Gravitational, ["dawnlight"] = Polarity.Luminous,
    };

    public static void Ensure()
    {
        if (_loaded) return;
        _loaded = true;
        using var f = FileAccess.Open("res://data/text/move_list.json", FileAccess.ModeFlags.Read);
        if (f == null) return;
        try
        {
            using var doc = JsonDocument.Parse(f.GetAsText(), new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
            static string S(JsonElement e, string k) => e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : "";
            foreach (var s in doc.RootElement.GetProperty("sections").EnumerateArray()) Sections.Add(new Section(S(s, "id"), S(s, "title")));
            foreach (var r in doc.RootElement.GetProperty("rows").EnumerateArray())
            {
                var ins = r.TryGetProperty("inputs", out var a) && a.ValueKind == JsonValueKind.Array ? a.EnumerateArray().Select(x => x.GetString() ?? "").Where(x => x.Length > 0).ToArray() : System.Array.Empty<string>();
                Rows.Add(new Row(S(r, "section"), S(r, "id"), S(r, "name"), ins, S(r, "text"), S(r, "gate"), S(r, "build")));
            }
        }
        catch (JsonException ex) { GD.PushWarning("[moves] " + ex.Message); }
    }

    static Polarity? Power(string name) => PowerNames.TryGetValue(name.Trim().ToLowerInvariant(), out var p) ? p : null;
    static Polarity? PowerByWord(string w)
    {
        if (Power(w) is Polarity p) return p;
        return System.Enum.TryParse<Polarity>(w.Trim(), true, out var q) ? q : null;
    }

    /// <summary>The Tandem art a co-op row names through its 'build' ("Pyre + Hoarfrost", "TandemArts.Echo(Thermal)").</summary>
    public static string TandemName(Row r)
    {
        var b = r.Build ?? "";
        if (b.StartsWith("TandemArts.Echo(") && PowerByWord(b[16..].TrimEnd(')')) is Polarity e) return TandemArts.Echo(e).Name;
        var parts = b.Split('+');
        if (parts.Length == 2 && PowerByWord(parts[0]) is Polarity a && PowerByWord(parts[1]) is Polarity c) return TandemArts.For(a, c)?.Name ?? "";
        return "";
    }

    public static bool Open(Row r, PlayerController p = null)
    {
        var g = (r.Gate ?? "").Trim();
        if (g.Length == 0) return true;
        if (g.StartsWith("power.")) return Power(g[6..]) is Polarity pw && Labyrinths.Holds(pw);
        if (g.EndsWith(" tier 1")) return Power(g[..^7]) is Polarity pt && Labyrinths.Holds(pt);
        if (g == "first power") return PowerNames.Values.Any(Labyrinths.Holds);
        if (g.StartsWith("a ") && g.EndsWith(" weapon"))
        {
            var cls = g[2..^7];
            return StoryFlags.Has("moves.held." + cls) || p?.Inventory?.EquippedWeapon?.Def.Class.ToString().ToLowerInvariant() == cls;
        }
        if (g == "co-op") return StoryFlags.Has("moves.coop");
        if (g == "co-op, seen once") { var n = TandemName(r); return n.Length > 0 && StoryFlags.Has("tandem.seen." + CombatPromptWatch.Slug(n)); }
        return false;
    }

    static string Esc(string s) => (s ?? "").Replace("[", "[lb]");

    /// <summary>The MOVES tab: (count line, bbcode body). Inside a campaign (KitTeaching.On) a row is Taught, New
    /// (its stage is open but its card has not come up in play yet: marked) or Later (named only, under "Comes later",
    /// with when it opens). Rows behind their own gate (other powers, weapon families, Tandem arts) stay unnamed.</summary>
    public static (string count, string body) Page(PlayerController p = null)
    {
        Ensure();
        p ??= (Engine.GetMainLoop() as SceneTree)?.GetFirstNodeInGroup("player") as PlayerController;
        var sb = new System.Text.StringBuilder();
        int shown = 0, fresh = 0, gated = 0;
        var later = new SortedDictionary<int, List<string>>();
        foreach (var s in Sections)
        {
            var open = Rows.Where(r => r.Section == s.Id && Open(r, p)).ToList();
            gated += Rows.Count(r => r.Section == s.Id) - open.Count;
            foreach (var r in open.Where(r => KitTeaching.StateOf(r.Id) == KitTeaching.RowState.Later))
            {
                int st = KitTeaching.RowStage(r.Id);
                if (!later.TryGetValue(st, out var l)) later[st] = l = new List<string>();
                l.Add(r.Name);
            }
            var rows = open.Where(r => KitTeaching.StateOf(r.Id) != KitTeaching.RowState.Later).ToList();
            if (rows.Count == 0) continue;
            sb.Append("[b][color=#c9a24a]").Append(Esc(s.Title)).Append("[/color][/b]\n");
            foreach (var r in rows)
            {
                shown++;
                bool isNew = KitTeaching.StateOf(r.Id) == KitTeaching.RowState.New;
                if (isNew) { fresh++; sb.Append("[color=#e8c56a]NEW[/color] "); }
                sb.Append("[b]").Append(Esc(r.Name)).Append("[/b]  ");
                foreach (var g in CombatPrompts.Glyphs(p, r.Inputs))
                    sb.Append(g == "+" ? "+ " : $"[bgcolor=#f5ead0][color=#141210] {Esc(CombatPrompts.ChipText(g))} [/color][/bgcolor] ");
                sb.Append(" ").Append(Esc(r.Text)).Append('\n');
            }
            sb.Append('\n');
        }
        if (later.Count > 0 || (KitTeaching.On && gated > 0))
        {
            sb.Append("[b][color=#8a8474]Comes later[/color][/b]\n");
            foreach (var (st, names) in later)
                sb.Append("[color=#8a8474]").Append(Esc(KitTeaching.StageNames[st])).Append(" (").Append(Esc(KitTeaching.StageWhen[st])).Append("): ")
                  .Append(Esc(string.Join(", ", names))).Append("[/color]\n");
            if (KitTeaching.On && gated > 0)
                sb.Append("[color=#8a8474]And ").Append(gated).Append(" more that come with other powers, other weapons and a partner.[/color]\n");
        }
        string count = KitTeaching.On
            ? $"{shown} of {Rows.Count} moves" + (fresh > 0 ? $", {fresh} new" : "") + $"  ·  {KitTeaching.StageNames[KitTeaching.Stage]}"
            : $"{shown} of {Rows.Count} moves";
        return (count, sb.ToString());
    }
}
