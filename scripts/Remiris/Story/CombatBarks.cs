using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.AI;
using Remiris.Shared;

namespace Remiris.Story;

/// <summary>
/// v9 combat voice [DRAFT - Claude]: the story thread's combat barks (data/text/combat_barks.json) and Keeper fight lines
/// (data/text/boss_fight_lines.json), fired from combat events. One random line per event, never the same line twice in
/// a row; at most one bark per BarkSpeakerGap per speaker (KeeperLineGap for Keepers) and never two speakers at once.
/// Foe and companion lines float over the speaker; Keeper lines also go to the story subtitle.
/// Which foe speaks: a cultist body with a ward is a Cult adept, tagged raider / guard bodies speak as those, else a Cult
/// soldier. Beasts and thralls have no lines (sounds only).
/// </summary>
public static partial class CombatBarks
{
    static Dictionary<string, Dictionary<string, string[]>> _foes, _keepers, _companions;
    static readonly Dictionary<string, double> _lastBySpeaker = new();
    static readonly Dictionary<string, string> _lastLine = new();
    static double _busyUntil;
    static readonly RandomNumberGenerator _rng = new();
    public static int Played { get; private set; }
    public static string LastSpeaker { get; private set; } = "";
    public static string LastLine { get; private set; } = "";
    public static string LastEvent { get; private set; } = "";
    /// <summary>When anyone last spoke (the bosses' quiet taunt slot waits for a silence).</summary>
    public static double LastSpokeAt { get; private set; } = -999.0;
    public static double ClockNow => Now;
    /// <summary>Tests: a clock to drive the gaps (null = real time).</summary>
    public static System.Func<double> Clock;
    static double Now => Clock?.Invoke() ?? Time.GetTicksMsec() / 1000.0;

    public static void ResetTimers() { _lastBySpeaker.Clear(); _lastLine.Clear(); _busyUntil = 0; }
    /// <summary>A story beat must be heard: clear this foe's own gap and the shared busy window.</summary>
    public static void ResetSpeakerGap(EnemyAI e) { if (e != null) _lastBySpeaker.Remove("foe:" + e.GetInstanceId()); _busyUntil = 0; }

    static void Ensure()
    {
        if (_foes != null) return;
        _foes = new(); _keepers = new(); _companions = new();
        Read("res://data/text/combat_barks.json", r =>
        {
            Fill(r, "foes", _foes);
            Fill(r, "companions", _companions);
        });
        Read("res://data/text/boss_fight_lines.json", r => { Fill(r, "keepers", _keepers); FillBosses(r); });
    }

    internal static void Read(string path, System.Action<JsonElement> use)
    {
        using var f = FileAccess.Open(path, FileAccess.ModeFlags.Read);
        if (f == null) return;
        try
        {
            using var doc = JsonDocument.Parse(f.GetAsText(), new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
            use(doc.RootElement);
        }
        catch (JsonException ex) { GD.PushWarning("[barks] " + path + ": " + ex.Message); }
    }

    static void Fill(JsonElement root, string key, Dictionary<string, Dictionary<string, string[]>> into)
    {
        if (!root.TryGetProperty(key, out var group) || group.ValueKind != JsonValueKind.Object) return;
        foreach (var who in group.EnumerateObject())
        {
            if (!who.Value.TryGetProperty("lines", out var lines) || lines.ValueKind != JsonValueKind.Object) continue;
            var d = new Dictionary<string, string[]>();
            foreach (var ev in lines.EnumerateObject())
                d[ev.Name] = ev.Value.ValueKind == JsonValueKind.Array ? ev.Value.EnumerateArray().Select(x => x.GetString()).ToArray()
                           : ev.Value.ValueKind == JsonValueKind.String ? new[] { ev.Value.GetString() } : System.Array.Empty<string>();
            into[who.Name] = d;
        }
    }

    public static bool HasFoe(string id, string ev) { Ensure(); return _foes.TryGetValue(id, out var d) && d.ContainsKey(ev); }
    public static bool HasKeeper(string id, string ev) { Ensure(); return _keepers.TryGetValue(id, out var d) && d.ContainsKey(ev); }
    public static int KeeperCount { get { Ensure(); return _keepers.Count; } }

    /// <summary>Which bark set a foe speaks from, or null (beasts, thralls).</summary>
    public static string FoeVoice(EnemyAI e)
    {
        if (e == null || e.Def == null) return null;
        if (e.Kind == EnemyAI.ThrallKind.Warden) return e.EliteOn ? "thrall_warden" : null;   // card 12/04: Wardens keep a mind (the thralls they lead do not); the Prologue Warden stays silent
        if (e.Def.IsThrall || e.Def.Id != "cultist") return null;
        string tag = e.Tag ?? "";
        if (tag.Contains("raider")) return "raider";
        if (tag.Contains("guard")) return "city_guard";
        if (tag.Contains("pits")) return "pits_fighter";
        return EnemyWard.Of(e) != null ? "cult_adept" : "cult_soldier";
    }

    /// <summary>The Keeper key for a boss body (keeper_cinder_warden -> cinder_warden), or null.</summary>
    public static string KeeperOf(EnemyAI e)
    {
        var r = e?.GetNodeOrNull<BossRunner>("BossRunner");
        if (r == null || !r.Data.Id.StartsWith("keeper_")) return null;
        return r.Data.Id.Substring("keeper_".Length);
    }

    /// <summary>A combat event from the foe's side. Routes to the Keeper lines on a Keeper body, else the foe's voice.</summary>
    public static bool Foe(EnemyAI e, string ev)
    {
        if (e == null || !GodotObject.IsInstanceValid(e)) return false;
        Ensure();
        if (BossOf(e) is string bk)
        {   // the priests and Cassius (boss fight lines v2)
            string bev = ev switch { "player_parry" => "parried", "foe_broken" => "broken", _ => ev };
            return Boss(bk, bev, e);
        }
        if (KeeperOf(e) is string k)
        {
            string kev = ev switch { "player_parry" => "parried", "foe_broken" => "broken", "crushing_blow" => "finished", _ => ev };
            return Keeper(k, kev, e);
        }
        if (Remiris.Core.CombatAssists.FightChatter == 2) return false;   // Talk in fights: Story only (Keeper lines still play)
        var voice = FoeVoice(e);
        return voice != null && _foes.TryGetValue(voice, out var set) && Say("foe:" + e.GetInstanceId(), set, ev, e, Constants.BarkSpeakerGap * Remiris.Core.CombatAssists.ChatterGapMult, false);
    }

    public static bool Keeper(string keeper, string ev, Node3D body)
    {
        Ensure();
        return _keepers.TryGetValue(keeper, out var set) && Say("keeper:" + keeper, set, ev, body, Constants.KeeperLineGap, true);
    }

    /// <summary>The companion's line on an event, if she is with the player.</summary>
    public static bool Companion(string ev)
    {
        Ensure();
        var c = Remiris.Story.Companion.Instance;
        if (c == null || !GodotObject.IsInstanceValid(c) || !c.IsInsideTree()) return false;
        if (Remiris.Core.CombatAssists.FightChatter == 2) return false;
        return _companions.TryGetValue(Remiris.Story.Companion.Id, out var set) && Say("comp:" + Remiris.Story.Companion.Id, set, ev, c, Constants.BarkSpeakerGap * Remiris.Core.CombatAssists.ChatterGapMult, false);
    }

    // ------------------------------------------------------------------ companion callouts (v9 combat round 4)
    static Dictionary<string, Dictionary<string, string[]>> _callouts;
    static readonly Dictionary<string, string> _calloutLast = new();
    /// <summary>A companion's callout (data/text/companion_combat.json): at most one every CompanionCalloutGap, never
    /// over a foe bark or a Keeper line, never the same line twice in a row. Wade's lines are gestures, shown in brackets.</summary>
    public static bool Callout(string who, string ev, Node3D over)
    {
        Ensure();
        if (_callouts == null)
        {
            _callouts = new();
            Read("res://data/text/companion_combat.json", r =>
            {
                if (!r.TryGetProperty("companions", out var cs)) return;
                foreach (var c in cs.EnumerateObject())
                {
                    var set = new Dictionary<string, string[]>();
                    if (c.Value.TryGetProperty("lines", out var ls))
                        foreach (var l in ls.EnumerateObject())
                            set[l.Name] = l.Value.ValueKind == JsonValueKind.String ? new[] { l.Value.GetString() }   // v2: a single line may be a plain string
                                : l.Value.ValueKind == JsonValueKind.Array ? l.Value.EnumerateArray().Select(x => x.GetString()).Where(x => !string.IsNullOrEmpty(x)).ToArray() : System.Array.Empty<string>();
                    _callouts[c.Name] = set;
                }
            });
            // v9 AI (12/04): the companion head's calls (stand off, set-ups) from their own file; never over the story thread's
            Read("res://data/text/companion_tactics.json", r =>
            {
                if (!r.TryGetProperty("companions", out var cs)) return;
                foreach (var c in cs.EnumerateObject())
                {
                    if (!_callouts.TryGetValue(c.Name, out var set)) _callouts[c.Name] = set = new Dictionary<string, string[]>();
                    if (c.Value.TryGetProperty("lines", out var ls))
                        foreach (var l in ls.EnumerateObject())
                            if (!set.ContainsKey(l.Name)) set[l.Name] = l.Value.EnumerateArray().Select(x => x.GetString()).Where(x => !string.IsNullOrEmpty(x)).ToArray();
                }
            });
        }
        if (!_callouts.TryGetValue(who, out var lines)) return false;
        if (who == "wade" && lines.TryGetValue(ev, out var g) && g.Length > 0 && !g[0].StartsWith("["))
            lines[ev] = g.Select(x => "[" + x + "]").ToArray();
        if (Remiris.Core.CombatAssists.FightChatter == 2) return false;   // Talk in fights: Story only
        return Say("call:" + who, lines, ev, over, Constants.CompanionCalloutGap * Remiris.Core.CombatAssists.ChatterGapMult, false);
    }

    internal static bool Say(string speaker, Dictionary<string, string[]> set, string ev, Node3D over, float gap, bool subtitle)
    {
        if (!set.TryGetValue(ev, out var lines) || lines.Length == 0) return false;
        double now = Now;
        if (now < _busyUntil) return false;   // never two speakers at once
        if (_lastBySpeaker.TryGetValue(speaker, out var t) && now - t < gap) return false;
        var pool = lines.Length > 1 && _lastLine.TryGetValue(speaker, out var prev) ? lines.Where(l => l != prev).ToArray() : lines;
        string line = pool[_rng.RandiRange(0, pool.Length - 1)];
        _lastBySpeaker[speaker] = now; _lastLine[speaker] = line; _busyUntil = now + Constants.BarkShowSeconds;
        Played++; LastSpeaker = speaker; LastLine = line; LastEvent = ev; LastSpokeAt = now;
        bool boss = speaker.StartsWith("boss:") || speaker.StartsWith("keeper");
        if (over != null && GodotObject.IsInstanceValid(over) && over.IsInsideTree()) Bubble(over, line, boss);
        if (subtitle && Campaign.Instance is { } c && GodotObject.IsInstanceValid(c) && c.Ui != null) c.Ui.Subtitle(line);
        else if (subtitle) Fallback(over != null && GodotObject.IsInstanceValid(over) && over.IsInsideTree() ? over.GetTree() : Engine.GetMainLoop() as SceneTree)?.Subtitle(line);   // playtest r5: boss lines always reach the subtitle bar
        return true;
    }

    /// <summary>A line on the subtitle bar: the campaign's when one runs, else the fallback bar (v10 coaching reader, 12/09).</summary>
    public static void SubtitleLine(string line)
    {
        if (Campaign.Instance is { } c && GodotObject.IsInstanceValid(c) && c.Ui != null) c.Ui.Subtitle(line);
        else if (Fallback(Engine.GetMainLoop() as SceneTree) is { } f && f.IsNodeReady()) f.Subtitle(line);   // a bar made this frame has no label yet
    }

    /// <summary>The subtitle bar when no campaign is running (a lone fight, a test arena, a clip).</summary>
    static StoryUi _fallback;
    public static int FallbackSubtitles { get; private set; }
    static StoryUi Fallback(SceneTree tree)
    {
        if (tree == null) return null;
        if (_fallback == null || !GodotObject.IsInstanceValid(_fallback) || !_fallback.IsInsideTree())
        {
            _fallback = new StoryUi { Name = "BarkSubtitleUi" };
            (tree.CurrentScene ?? tree.Root).AddChild(_fallback);
        }
        FallbackSubtitles++;
        return _fallback;
    }

    public static void Bubble_(Node3D over, string line) => Bubble(over, line);
    static void Bubble(Node3D over, string line, bool boss = false)
    {
        over.GetNodeOrNull<Label3D>("Bark")?.QueueFree();
        var l = new Label3D
        {
            Name = "Bark", Text = line, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, FontSize = 30, PixelSize = 0.004f, OutlineSize = 8,
            Position = new Vector3(0f, Mathf.Max(2.55f, (Remiris.World.StatusHost.FindOn(over) is { LabelLines: > 0 } sh ? sh.LabelTop + 0.3f : 0f)), 0f),   // playtest r4: above the status words
            Modulate = new Color(1f, 0.96f, 0.88f), NoDepthTest = true,
        };
        if (boss) { l.FixedSize = true; l.PixelSize = Constants.BossBarkPixel; }   // playtest r5: a boss line keeps a readable size at fight distance
        over.AddChild(l);
        var tw = l.CreateTween();
        tw.TweenInterval(Constants.BarkShowSeconds - 0.5f);
        tw.TweenProperty(l, "modulate:a", 0f, 0.5f);
        tw.TweenCallback(Callable.From(l.QueueFree));
    }
}
