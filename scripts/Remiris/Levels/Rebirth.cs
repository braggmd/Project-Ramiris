using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.Core;
using Remiris.Story;
using Remiris.Skills;
using SkillBook = Remiris.Skills.Skills;

namespace Remiris.Levels;

/// <summary>v9.0 M5: New Game+ as a rebirth (data/endings/new_game_plus.json; Oriid 16:38 and the power card
/// 16:35). At an ending the soul is gathered (Gather) and written to its own file, apart from the run's save, which stays
/// as it was. The next run starts on the Festival night: the rebirth screen offers a new body (build, face, height, voice)
/// or the old one, then Apply restores the soul and the carries and resets the rest.
///   carries   Soul XP, every skill (xp, learned), attributes (base and permanent), story-unlocked skills; each real ending
///             seen adds its power (ending_cycle.json), kept for good (carried.&lt;power&gt; and power.&lt;power&gt;);
///             ngplus.seen.&lt;ending&gt;; ngplus.memory.&lt;key&gt; for each major choice of the last run; marks up to 1000;
///             the run count (ngplus.run).
///   resets    every other story flag and world value: the Heart, standings, homes, trust, Field Grammar, Trials and
///             Awakenings. The body changes only on the rebirth screen.
/// Gear and the codex carry too in the doc; their stores are the game thread's (GearCarry / CodexCarry hooks).</summary>
public static class Rebirth
{
    public const string SoulPath = "user://soul/soul_carry.json";
    public const string CyclePath = "res://data/endings/ending_cycle.json";
    public const int MarksCap = 1000;

    public sealed class Body
    {
        public string Build = "average", Face = "1", Voice = "1";
        /// <summary>female or male (ws.player.body; unset counts as male). Ramiris's shape reads it.</summary>
        public string Sex = "male";
        public float Height = 1f;
        public Body Copy() => (Body)MemberwiseClone();
        public override string ToString() => $"{Build}/{Face}/{Height:0.00}/{Voice}";
    }

    public sealed class Carry
    {
        public int Run;
        public float SoulXp;
        public Dictionary<string, float> SkillXp = new();
        public List<string> Learned = new(), StoryUnlocked = new();
        public Dictionary<string, int> AttrBase = new(), AttrPermanent = new();
        public List<string> Powers = new(), Seen = new();
        public Dictionary<string, string> Memory = new();
        public int Marks;
        public Body Body = new();
        public string LastEnding = "";
        /// <summary>window, city or seal when the last run ended in the Unmaking (the wake's cause card reads it).</summary>
        public string UnmakingCause = "";
        /// <summary>Field Grammar notebook pages (grammar.page.&lt;id&gt;): the notebook carries into the next life.</summary>
        public List<string> Grammar = new();
        /// <summary>Foe Codex and People codex flags (codex.seen/known.&lt;id&gt;, people.met.&lt;id&gt;): both carry.</summary>
        public List<string> Codex = new();
        /// <summary>Gear and map memory from GearCarry (Systems/NgPlus: smith grades, weapon quality, worn armour, regions seen).</summary>
        public string Gear = "";
        /// <summary>12/04: everything every life finished (Systems/Completion keys); the record counts them in later lives.
        /// Souls written before 12/04 have none: the next rebirth starts the ledger from that life.</summary>
        public List<string> Ever = new();
        /// <summary>12/13 After chapter: the knowledge ledger's facts (knows.&lt;id&gt;), carried like a Remember reload; the
        /// next life knows them from the Festival night, and the Remember reload is open from the start.</summary>
        public List<string> Knows = new();
    }

    public static readonly string[] Sexes = { "male", "female" };
    public static readonly string[] BodyBuilds = { "slight", "average", "broad", "tall_lean", "short_stocky" };
    public static readonly string[] Faces = { "1", "2", "3", "4", "5", "6" };
    public static readonly float[] Heights = { 0.92f, 0.96f, 1f, 1.04f, 1.08f };
    public static readonly string[] Voices = { "1", "2", "3", "4" };

    /// <summary>Hooks for the stores this class doesn't own: gear and codex as plain strings, read and restored.</summary>
    public static Func<string> GearCarry = () => "";
    public static Action<string> GearRestore = _ => { };

    /// <summary>The power each real ending keeps (ending_cycle.json: id to power).</summary>
    public static Dictionary<string, string> EndingPowers()
    {
        var map = new Dictionary<string, string>();
        if (!FileAccess.FileExists(CyclePath)) return map;
        using var doc = JsonDocument.Parse(FileAccess.GetFileAsString(CyclePath), new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        foreach (var e in doc.RootElement.GetProperty("endings").EnumerateArray())
            if (e.TryGetProperty("id", out var id) && e.TryGetProperty("power", out var pw) && pw.ValueKind == JsonValueKind.String)
                map[id.GetString()] = pw.GetString();
        return map;
    }

    /// <summary>The soul at the end of a run (the ending that closed it, by its ending_cycle id).</summary>
    public static Carry Gather(string endingId, Body body = null, Carry last = null)
    {
        var c = new Carry
        {
            Run = (last?.Run ?? WorldState.GetInt("ngplus.run")) + 1,
            SoulXp = SoulProgress.Xp,
            LastEnding = string.IsNullOrEmpty(endingId) ? Remiris.Story.EndingRun.Cycle : endingId,
            Body = body?.Copy() ?? last?.Body?.Copy() ?? CurrentBody(),
            Marks = Mathf.Min(MarksCap, WorldState.GetInt(Remiris.Systems.Purse.MoneyKey)),
            Gear = GearCarry?.Invoke() ?? "",
        };
        foreach (var (id, st) in SkillBook.State) { c.SkillXp[id] = st.Xp; if (st.Learned) c.Learned.Add(id); }
        c.StoryUnlocked.AddRange(SkillBook.StoryUnlocked);
        foreach (var a in Enum.GetValues<Attr>()) { c.AttrBase[a.ToString()] = SkillBook.Attrs.Base[a]; c.AttrPermanent[a.ToString()] = SkillBook.Attrs.Permanent[a]; }
        if (c.LastEnding == "the_unmaking") c.UnmakingCause = WorldState.Get(Remiris.Story.EndingRun.CauseKey, "window");
        endingId = c.LastEnding;
        var powers = EndingPowers();
        c.Powers.AddRange(StoryFlags.All.Where(f => f.StartsWith("carried.")).Select(f => f["carried.".Length..]));
        c.Seen.AddRange(StoryFlags.All.Where(f => f.StartsWith("ngplus.seen.")).Select(f => f["ngplus.seen.".Length..]));
        c.Grammar.AddRange(StoryFlags.All.Where(f => f.StartsWith(Remiris.Systems.GrammarNotebook.Prefix)).Select(f => f[Remiris.Systems.GrammarNotebook.Prefix.Length..]));
        if (last != null) foreach (var p in last.Grammar.Where(p => !c.Grammar.Contains(p))) c.Grammar.Add(p);
        c.Codex.AddRange(StoryFlags.All.Where(f => f.StartsWith(Remiris.Systems.Codex.SeenPrefix) || f.StartsWith(Remiris.Systems.Codex.KnownPrefix) || f.StartsWith(Remiris.Systems.Codex.MetPrefix)));
        if (last != null) foreach (var f in last.Codex.Where(f => !c.Codex.Contains(f))) c.Codex.Add(f);
        if (!string.IsNullOrEmpty(endingId))
        {
            if (!c.Seen.Contains(endingId)) c.Seen.Add(endingId);
            if (powers.TryGetValue(endingId, out var pw) && !c.Powers.Contains(pw)) c.Powers.Add(pw);
        }
        string head = WorldState.ValuePrefix + "heart.major.";
        foreach (var f in StoryFlags.All.Where(f => f.StartsWith(head)))
        {
            int eq = f.IndexOf('=');
            if (eq > head.Length) c.Memory[f[head.Length..eq]] = f[(eq + 1)..];
        }
        if (last != null) foreach (var p in last.Powers.Where(p => !c.Powers.Contains(p))) c.Powers.Add(p);
        if (last != null) foreach (var s in last.Seen.Where(s => !c.Seen.Contains(s))) c.Seen.Add(s);
        c.Powers.Sort(); c.Seen.Sort();
        c.Ever = Remiris.Systems.Completion.Gather(last?.Ever);
        c.Knows.AddRange(Remiris.Story.KnowledgeLedger.Snapshot());
        if (last != null) foreach (var k in (last.Knows ?? new()).Where(k => !c.Knows.Contains(k))) c.Knows.Add(k);
        c.Knows.Sort();
        return c;
    }

    public static Body CurrentBody() => new()
    {
        Build = WorldState.Get("body.build", "average"),
        Sex = WorldState.Get("player.body", "male"),
        Face = WorldState.Get("body.face", "1"),
        Voice = WorldState.Get("body.voice", "1"),
        Height = float.TryParse(WorldState.Get("body.height", "1"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var h) ? h : 1f,
    };

    static readonly JsonSerializerOptions Json = new() { IncludeFields = true, WriteIndented = true };

    public static bool Write(Carry c, string path = SoulPath)
    {
        DirAccess.MakeDirRecursiveAbsolute(path.GetBaseDir());
        using var f = FileAccess.Open(path, FileAccess.ModeFlags.Write);
        if (f == null) return false;
        f.StoreString(JsonSerializer.Serialize(c, Json));
        return true;
    }

    public static Carry Read(string path = SoulPath)
    {
        if (!FileAccess.FileExists(path)) return null;
        try { return JsonSerializer.Deserialize<Carry>(FileAccess.GetFileAsString(path), Json); }
        catch (JsonException) { return null; }
    }

    /// <summary>Start the next life: everything not carried resets, the soul comes back whole, the body is the chosen one.</summary>
    public static void Apply(Carry c)
    {
        StoryFlags.Clear();
        SoulProgress.Reset();
        SoulProgress.Restore(c.SoulXp);
        SkillBook.Attrs.Reset();
        Remiris.Skills.AttrFold.Restore(SkillBook.Attrs, c.AttrBase, c.AttrPermanent);   // 12/09: old seven-attribute souls fold
        foreach (var (id, xp) in c.SkillXp)
        {
            if (!SkillBook.State.TryGetValue(id, out var st)) SkillBook.State[id] = st = new SkillState();
            st.Xp = xp; st.Learned = c.Learned.Contains(id);
        }
        SkillBook.StoryUnlocked.Clear();
        foreach (var id in c.StoryUnlocked) SkillBook.StoryUnlocked.Add(id);
        foreach (var p in c.Powers) { StoryFlags.Set("carried." + p); StoryFlags.Set("power." + p); }
        foreach (var s in c.Seen) StoryFlags.Set("ngplus.seen." + s);
        foreach (var p in c.Grammar ?? new()) StoryFlags.Set(Remiris.Systems.GrammarNotebook.Prefix + p);
        foreach (var f in c.Codex ?? new()) StoryFlags.Set(f);
        Remiris.Systems.Completion.Restore(c.Ever);
        foreach (var (k, v) in c.Memory) WorldState.Set("ngplus.memory." + k, v);
        WorldState.Set("ngplus.run", c.Run);
        GearRestore?.Invoke(c.Gear ?? "");
        WakeFlags(c);
        Remiris.Story.KnowledgeLedger.CarryBack(c.Knows ?? new());
        StoryFlags.Set(Remiris.Story.StoryChapters.FlagRemember);   // the reborn know what the echo is: Remember is open from the Festival
        WorldState.Set(Remiris.Systems.Purse.MoneyKey, c.Marks);
        WorldState.Set("body.build", c.Body.Build);
        WorldState.Set("player.body", c.Body.Sex is "female" ? "female" : "male");
        WorldState.Set("body.face", c.Body.Face);
        WorldState.Set("body.voice", c.Body.Voice);
        WorldState.Set("body.height", c.Body.Height.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture));
        Applied?.Invoke(c);
    }
    public static event Action<Carry> Applied;

    /// <summary>What the next wake reads about the last run: its ending, and the Unmaking's cause.</summary>
    public static void WakeFlags(Carry c)
    {
        if (c.LastEnding.Length > 0) WorldState.Set("ngplus.last", c.LastEnding);
        if (c.LastEnding == "the_unmaking") StoryFlags.Set("ngplus.unmaking." + (c.UnmakingCause.Length > 0 ? c.UnmakingCause : "window"));
    }
}

/// <summary>The rebirth screen at the start of a New Game+: keep the old body, or change the whole look (build, face,
/// height, voice). The soul is the same either way; the screen says so. Placeholder look; the art thread owns the real one.</summary>
public partial class RebirthScreen : CanvasLayer
{
    public Rebirth.Carry Carry;
    public Rebirth.Body Pick { get; private set; }
    public bool Done { get; private set; }
    public bool Reborn { get; private set; }
    public event Action<Rebirth.Body> Chosen;
    readonly Dictionary<string, Label> _values = new();
    readonly Dictionary<string, int> _at = new();
    public static readonly string[] Parts = { "Body", "Build", "Face", "Height", "Voice" };

    public override void _Ready()
    {
        Layer = 50;
        Pick = Carry?.Body?.Copy() ?? new Rebirth.Body();
        _at["Body"] = Math.Max(0, Array.IndexOf(Rebirth.Sexes, Pick.Sex));
        _at["Build"] = Math.Max(0, Array.IndexOf(Rebirth.BodyBuilds, Pick.Build));
        _at["Face"] = Math.Max(0, Array.IndexOf(Rebirth.Faces, Pick.Face));
        _at["Height"] = Math.Max(0, Array.FindIndex(Rebirth.Heights, h => Mathf.IsEqualApprox(h, Pick.Height)));
        _at["Voice"] = Math.Max(0, Array.IndexOf(Rebirth.Voices, Pick.Voice));
        var bg = new ColorRect { Color = new Color(0.05f, 0.04f, 0.07f, 0.92f), AnchorRight = 1, AnchorBottom = 1 };
        AddChild(bg);
        var box = new VBoxContainer { Position = new Vector2(80, 70), CustomMinimumSize = new Vector2(520, 0) };
        box.AddThemeConstantOverride("separation", 12);
        AddChild(box);
        box.AddChild(Text($"The Festival night, again. Life {(Carry?.Run ?? 1) + 1}.", 30, "#F0C890"));
        box.AddChild(Text("You remember. Nobody else does. Your soul is the same: every skill, every level"
            + (Carry != null && Carry.Powers.Count > 0 ? ", and " + string.Join(", ", Carry.Powers) : "") + ". Only the body can change.", 18, "#D8D0C8"));
        foreach (var part in Parts)
        {
            var row = new HBoxContainer();
            row.AddChild(Text(part, 20, "#B8B0A8", 120));
            var prev = new Button { Text = "<" }; prev.Pressed += () => Cycle(part, -1); row.AddChild(prev);
            var v = Text("", 20, "#FFFFFF", 160); _values[part] = v; row.AddChild(v);
            var next = new Button { Text = ">" }; next.Pressed += () => Cycle(part, 1); row.AddChild(next);
            box.AddChild(row);
        }
        var buttons = new HBoxContainer();
        var keep = new Button { Text = "Keep this body" }; keep.Pressed += () => Confirm(false); buttons.AddChild(keep);
        var reborn = new Button { Text = "Be reborn" }; reborn.Pressed += () => Confirm(true); buttons.AddChild(reborn);
        box.AddChild(buttons);
        if (Remiris.Core.DevFlag.On) box.AddChild(Text(StoryDraft.Tag, 14, "#B08A3A"));   // v10: writers only
        Show();
    }

    static Label Text(string s, int size, string hex, float width = 0f)
    {
        var l = new Label { Text = s, AutowrapMode = width == 0f ? TextServer.AutowrapMode.WordSmart : TextServer.AutowrapMode.Off, CustomMinimumSize = new Vector2(width == 0f ? 520 : width, 0) };
        l.AddThemeFontSizeOverride("font_size", size);
        l.AddThemeColorOverride("font_color", new Color(hex));
        return l;
    }

    new void Show()
    {
        Pick.Sex = Rebirth.Sexes[_at["Body"]];
        Pick.Build = Rebirth.BodyBuilds[_at["Build"]];
        Pick.Face = Rebirth.Faces[_at["Face"]];
        Pick.Height = Rebirth.Heights[_at["Height"]];
        Pick.Voice = Rebirth.Voices[_at["Voice"]];
        if (_values.Count == 0) return;
        _values["Body"].Text = Pick.Sex;
        _values["Build"].Text = Pick.Build.Replace('_', ' ');
        _values["Face"].Text = "face " + Pick.Face;
        _values["Height"].Text = $"{Pick.Height * 100f:0}%";
        _values["Voice"].Text = "voice " + Pick.Voice;
    }

    /// <summary>Step one part of the body (the arrows; tests call it).</summary>
    public void Cycle(string part, int by)
    {
        if (Done || !_at.ContainsKey(part)) return;
        int n = part switch { "Body" => Rebirth.Sexes.Length, "Build" => Rebirth.BodyBuilds.Length, "Face" => Rebirth.Faces.Length, "Height" => Rebirth.Heights.Length, _ => Rebirth.Voices.Length };
        _at[part] = ((_at[part] + by) % n + n) % n;
        Show();
    }

    /// <summary>Keep the old body, or take the one on screen. Either way the carry is applied.</summary>
    public void Confirm(bool reborn)
    {
        if (Done) return;
        Done = true; Reborn = reborn;
        var body = reborn ? Pick.Copy() : Carry?.Body?.Copy() ?? new Rebirth.Body();
        if (Carry != null) { Carry.Body = body; Rebirth.Apply(Carry); }
        Chosen?.Invoke(body);
        QueueFree();
    }
}
