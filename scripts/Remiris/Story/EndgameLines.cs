using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.Core;

namespace Remiris.Story;

/// <summary>[DRAFT - Claude, combat 12/04] The story thread's endgame fight lines (data/text/endgame_fight_lines.json,
/// vault Claude/scripts/text/, story commit 7adebaf) on the Keeper daises' rules and the captain duels. Spoken through
/// CombatBarks.Say, so the gaps, the one-speaker rule, the bubble and the subtitle bar all apply. "Narration: " lines go
/// to the subtitle bar only. Captains pick by the record (Record).</summary>
public static class EndgameLines
{
    public const string Path = "res://data/text/endgame_fight_lines.json";
    static JsonDocument _doc;
    static readonly Dictionary<string, Dictionary<string, string[]>> _sets = new();
    public static int Spoken { get; private set; }
    public static string Last { get; private set; } = "";

    static JsonElement Root
    {
        get
        {
            if (_doc == null && FileAccess.FileExists(Path)) _doc = JsonDocument.Parse(FileAccess.GetFileAsString(Path));
            return _doc?.RootElement ?? default;
        }
    }

    static string[] Lines(JsonElement e) => e.ValueKind switch
    {
        JsonValueKind.String => new[] { e.GetString() },
        JsonValueKind.Array => e.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString()).ToArray(),
        _ => System.Array.Empty<string>(),
    };

    static bool Speak(string speaker, string ev, string[] lines, Node3D over)
    {
        if (lines == null || lines.Length == 0) return false;
        bool narr = lines.All(l => l.StartsWith("Narration: "));
        if (!_sets.TryGetValue(speaker, out var set)) _sets[speaker] = set = new();
        set[ev] = narr ? lines.Select(l => l["Narration: ".Length..]).ToArray() : lines;
        bool said = CombatBarks.Say(speaker, set, ev, narr ? null : over, Remiris.Shared.Constants.KeeperLineGap, true);
        if (said) { Spoken++; Last = CombatBarks.LastLine; }
        return said;
    }

    // ---- Keepers: keepers.<labyrinth>.<event>
    public static bool Keeper(string labyrinth, string ev, Node3D over = null)
    {
        var r = Root;
        if (r.ValueKind != JsonValueKind.Object || !r.TryGetProperty("keepers", out var k) || !k.TryGetProperty(labyrinth ?? "", out var lab) || !lab.TryGetProperty(ev, out var e)) return false;
        return Speak("keeper:" + labyrinth + (Lines(e).All(l => l.StartsWith("Narration: ")) ? ":narr" : ""), ev, Lines(e), over);
    }

    // ---- the Last Listener's chapters
    public static int ChapterOf(string node)
    {
        var r = Root;
        if (r.ValueKind == JsonValueKind.Object && r.TryGetProperty("listener", out var l) && l.TryGetProperty("chapters", out var c) && c.TryGetProperty(node ?? "", out var n) && n.TryGetInt32(out var i)) return i;
        return 0;
    }
    public static bool Listener(string ev)
    {
        var r = Root;
        if (r.ValueKind != JsonValueKind.Object || !r.TryGetProperty("listener", out var l) || !l.TryGetProperty(ev, out var e)) return false;
        return Speak("listener", ev, Lines(e), null);
    }

    // ---- captains: captains.<id>.<event>[.<record>]
    static readonly string[] RecordOrder = { "clean_stood", "clean", "spared", "struck_first" };
    /// <summary>The captain's record key (story file): clean_stood if never struck first and stood for the weak, clean if
    /// never struck first, spared if it spared the player, else struck_first.</summary>
    public static string Record(string id)
    {
        if (!StoryFlags.Has($"warden.{id}.struck_first")) return StoryFlags.Has($"warden.{id}.stood") ? "clean_stood" : "clean";
        return StoryFlags.Has($"warden.{id}.spared_player") ? "spared" : "struck_first";
    }

    static string[] ByRecord(JsonElement e, string record, bool first = false)
    {
        if (e.ValueKind != JsonValueKind.Object) return Lines(e);
        if (first && e.TryGetProperty("first", out var f)) return Lines(f);
        int at = System.Array.IndexOf(RecordOrder, record);
        for (int i = System.Math.Max(0, at); i < RecordOrder.Length; i++) if (e.TryGetProperty(RecordOrder[i], out var x)) return Lines(x);
        foreach (var p in e.EnumerateObject()) return Lines(p.Value);
        return System.Array.Empty<string>();
    }

    public static bool Captain(string id, string ev, Node3D over, bool firstMeeting = false, bool last = false, string record = null)
    {
        var r = Root;
        if (r.ValueKind != JsonValueKind.Object || !r.TryGetProperty("captains", out var cs) || !cs.TryGetProperty(id ?? "", out var c)) return false;
        JsonElement e;
        if (ev == "open")
        {
            if (!c.TryGetProperty("open", out var o) || !o.TryGetProperty(last && !firstMeeting ? "last" : "meet", out e)) return false;   // 12/16: a first meeting that is also the last opens with the meeting line
            return Speak("captain:" + id, "open", ByRecord(e, record ?? Record(id), firstMeeting), over);
        }
        if (!c.TryGetProperty(ev, out e)) return false;
        var lines = ByRecord(e, record ?? Record(id));
        return Speak("captain:" + id + (lines.All(l => l.StartsWith("Narration: ")) ? ":narr" : ""), ev, lines, over);
    }

    /// <summary>A Hessa wave call: wave[n] in order.</summary>
    public static bool CaptainIndexed(string id, string ev, int n, Node3D over)
    {
        var r = Root;
        if (r.ValueKind != JsonValueKind.Object || !r.TryGetProperty("captains", out var cs) || !cs.TryGetProperty(id ?? "", out var c) || !c.TryGetProperty(ev, out var e)) return false;
        var all = Lines(e);
        if (all.Length == 0) return false;
        return Speak("captain:" + id, ev + "_" + n, new[] { all[Mathf.Clamp(n, 0, all.Length - 1)] }, over);
    }

    /// <summary>The companion in the party says one line as a captain falls.</summary>
    public static bool CompanionOnFall(string captain)
    {
        var r = Root;
        if (r.ValueKind != JsonValueKind.Object || !r.TryGetProperty("captain_fall_companions", out var f) || !f.TryGetProperty(captain ?? "", out var c)) return false;
        foreach (var p in c.EnumerateObject())
            if (StoryFlags.Has($"comp.{p.Name}.state=party") || StoryFlags.Has($"companion.{p.Name}.recruited"))
            { CombatBarks.ResetTimers(); return Speak("companion:" + p.Name, "captain_fall_" + captain, Lines(p.Value), null); }
        return false;
    }
}
