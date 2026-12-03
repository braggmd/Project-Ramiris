using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.Core;

namespace Remiris.Platform;

/// <summary>
/// One door to the store (systems 12/03, DRAFT). <see cref="Start"/> once at boot (owed: one line in SystemsBoot or the
/// boot scene), <see cref="Tick"/> each frame. It watches flags and talks and unlocks the store achievements
/// (data/platform/achievements.json), keeps rich presence current, and answers invites, store pages and glyphs.
/// With app id 0 (the placeholder in data/platform/steam.json) it runs on <see cref="LocalBackend"/>.
/// </summary>
public static class PlatformHub
{
    public const string ConfigPath = "res://data/platform/steam.json";
    public static IPlatformBackend Backend { get; private set; } = new LocalBackend("");
    public static bool Started { get; private set; }
    /// <summary>(achievement id, api) on each new unlock; the HUD toast can listen.</summary>
    public static event Action<string, string> Unlocked;
    /// <summary>The Steam overlay opened (true) or closed. The game pauses on true (owed: one line where the pause menu lives).</summary>
    public static event Action<bool> OverlayChanged;
    internal static void RaiseOverlay(bool active) => OverlayChanged?.Invoke(active);
    /// <summary>A text box got focus with a pad in hand: ask Steam for its keyboard (Deck). False = no Steam, type as usual.</summary>
    public static bool ShowKeyboard(Rect2I field, bool multiline = false) => Backend.ShowKeyboard(field, multiline);
    static readonly HashSet<string> _talks = new();
    static string _lastPresence = "";

    public sealed class Config
    {
        public long AppId, DemoAppId, DevAppId;
        public readonly Dictionary<string, string> Tokens = new();
        public readonly HashSet<string> HiddenPlaces = new(), HiddenLabyrinths = new();
        public readonly Dictionary<string, string[]> InputSets = new();
        public readonly List<string> CloudSync = new(), CloudSkip = new(), DevOnly = new(), KeyboardOnly = new(), PadOpen = new();
        public readonly Dictionary<string, string> PadChords = new();
        public long CloudQuota = 100L << 20; public int CloudMaxFiles = 400;
        public string DemoRoute = "slice_v1", DemoLastQuest = "q_lab_pyre", DemoSaveFlag = "save.demo", DemoEndCard = "", DemoFeature = "demo", DemoArg = "--demo";
        public int MinTextPx = 9, TargetFps = 30, DrawBudget = 400; public int[] DeckResolution = { 1280, 800 };
    }

    static Config _cfg;
    public static Config Cfg { get { if (_cfg == null) _cfg = LoadConfig(); return _cfg; } }
    public static void ReloadConfig() => _cfg = null;

    static Config LoadConfig()
    {
        var c = new Config();
        if (!Godot.FileAccess.FileExists(ConfigPath)) return c;
        using var doc = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(ConfigPath), new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        var r = doc.RootElement;
        long L(JsonElement e, string k) => e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetInt64() : 0;
        string S(JsonElement e, string k, string d) => e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? d : d;
        IEnumerable<string> A(JsonElement e, string k) => e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.Array ? v.EnumerateArray().Select(x => x.GetString() ?? "") : Array.Empty<string>();
        if (r.TryGetProperty("app", out var app)) { c.AppId = L(app, "appId"); c.DemoAppId = L(app, "demoAppId"); c.DevAppId = L(app, "devAppId"); }
        if (r.TryGetProperty("presence", out var p))
        {
            if (p.TryGetProperty("tokens", out var t)) foreach (var kv in t.EnumerateObject()) c.Tokens[kv.Name] = kv.Value.GetString() ?? "";
            foreach (var x in A(p, "hiddenPlaces")) c.HiddenPlaces.Add(x);
            foreach (var x in A(p, "hiddenLabyrinths")) c.HiddenLabyrinths.Add(x);
        }
        if (r.TryGetProperty("input", out var inp))
        {
            if (inp.TryGetProperty("sets", out var sets)) foreach (var kv in sets.EnumerateObject()) c.InputSets[kv.Name] = kv.Value.EnumerateArray().Select(x => x.GetString() ?? "").ToArray();
            c.DevOnly.AddRange(A(inp, "devOnly")); c.KeyboardOnly.AddRange(A(inp, "keyboardOnly")); c.PadOpen.AddRange(A(inp, "padOpen"));
            if (inp.TryGetProperty("padChords", out var ch)) foreach (var kv in ch.EnumerateObject()) c.PadChords[kv.Name] = kv.Value.GetString() ?? "";
        }
        if (r.TryGetProperty("cloud", out var cl))
        {
            c.CloudSync.AddRange(A(cl, "sync")); c.CloudSkip.AddRange(A(cl, "skip"));
            if (L(cl, "quotaBytes") > 0) c.CloudQuota = L(cl, "quotaBytes");
            if (L(cl, "maxFiles") > 0) c.CloudMaxFiles = (int)L(cl, "maxFiles");
        }
        if (r.TryGetProperty("demo", out var dm))
        {
            c.DemoRoute = S(dm, "route", c.DemoRoute); c.DemoLastQuest = S(dm, "lastQuest", c.DemoLastQuest); c.DemoSaveFlag = S(dm, "saveFlag", c.DemoSaveFlag);
            c.DemoEndCard = S(dm, "endCard", ""); c.DemoFeature = S(dm, "feature", c.DemoFeature); c.DemoArg = S(dm, "arg", c.DemoArg);
        }
        if (r.TryGetProperty("deck", out var dk))
        {
            if (L(dk, "minTextPx") > 0) c.MinTextPx = (int)L(dk, "minTextPx");
            if (L(dk, "targetFps") > 0) c.TargetFps = (int)L(dk, "targetFps");
            if (L(dk, "drawCallBudget") > 0) c.DrawBudget = (int)L(dk, "drawCallBudget");
            if (dk.TryGetProperty("resolution", out var res) && res.GetArrayLength() == 2) c.DeckResolution = new[] { res[0].GetInt32(), res[1].GetInt32() };
        }
        return c;
    }

    /// <summary>Pick the backend and hook the events. Safe to call twice. With <paramref name="backend"/> given (tests), uses it.</summary>
    public static void Start(IPlatformBackend backend = null)
    {
        Stop();
        long id = DemoBuild.IsDemo && Cfg.DemoAppId > 0 ? Cfg.DemoAppId : Cfg.AppId;
        Backend = backend ?? (IPlatformBackend)SteamBackend.TryStart(id) ?? new LocalBackend();
        StoryFlags.FlagSet += OnFlag;
        Remiris.Story.Dialogue.Ended += OnTalk;
        Started = true;
        CheckAll();
    }

    public static void Stop()
    {
        if (!Started) return;
        StoryFlags.FlagSet -= OnFlag;
        Remiris.Story.Dialogue.Ended -= OnTalk;
        Started = false; _talks.Clear(); _lastPresence = "";
    }

    public static void Tick() => Backend.Tick();

    static StoreAchievements.Facts Facts() => new() { TalkEnded = _talks.Contains, Unlocked = Backend.IsUnlocked };

    static void OnFlag(string flag)
    {
        var f = Facts();
        foreach (var d in StoreAchievements.All)
            if (!Backend.IsUnlocked(d.Api) && StoreAchievements.Touches(d, flag)) Try(d, f);
    }

    static void OnTalk(string talk)
    {
        _talks.Add(talk);
        var f = Facts();
        foreach (var d in StoreAchievements.All)
            if (!Backend.IsUnlocked(d.Api) && d.Rule.AllTerms.Contains("talk:" + talk)) Try(d, f);
    }

    /// <summary>Every rule against the current flags: after a load, at boot, and after an older save first meets Steam.</summary>
    public static int CheckAll()
    {
        int n = 0; var f = Facts();
        for (int pass = 0; pass < 2; pass++)   // second pass for rules that read other unlocks (en_all)
            foreach (var d in StoreAchievements.All) if (!Backend.IsUnlocked(d.Api) && Try(d, f)) n++;
        return n;
    }

    static bool Try(StoreAchievements.Def d, StoreAchievements.Facts f)
    {
        if (DemoBuild.IsDemo && !DemoBuild.AchievementAllowed(d)) return false;
        if (StoreAchievements.Holds(d.Rule, f))
        {
            if (!Backend.Unlock(d.Api)) return false;
            Unlocked?.Invoke(d.Id, d.Api);
            foreach (var other in StoreAchievements.All.Where(o => o.Rule.Kind == "achievements" && o.Rule.Terms.Contains(d.Id) && !Backend.IsUnlocked(o.Api)))
            {
                if (StoreAchievements.Holds(other.Rule, f)) { if (Backend.Unlock(other.Api)) Unlocked?.Invoke(other.Id, other.Api); }
                else Backend.Progress(other.Api, StoreAchievements.ProgressOf(other, f), other.Progress.Length);
            }
            return true;
        }
        if (d.Progress.Length > 1)
        {
            int got = StoreAchievements.ProgressOf(d, f);
            if (got > 0) Backend.Progress(d.Api, got, d.Progress.Length);
        }
        return false;
    }

    /// <summary>Push presence when it changed (the game calls this on act, place, labyrinth, menu and seat changes).</summary>
    public static string UpdatePresence(RichPresence.State s)
    {
        var (display, args) = RichPresence.For(s, Cfg);
        string key = display + "|" + string.Join(",", args.Select(kv => kv.Key + "=" + kv.Value));
        if (key == _lastPresence) return display;
        _lastPresence = key;
        Backend.ClearPresence();
        foreach (var kv in args) Backend.SetPresence(kv.Key, kv.Value);
        Backend.SetPresence("steam_display", display);
        if (s.Seats >= 2) { Backend.SetPresence("steam_player_group", "couch"); Backend.SetPresence("steam_player_group_size", s.Seats.ToString()); }
        return display;
    }

    /// <summary>Pause menu "Invite to Remote Play". False without Steam (the button then hides).</summary>
    public static bool InviteRemotePlay() => Backend.InviteRemotePlay();

    /// <summary>The demo's end card button.</summary>
    public static bool OpenFullGamePage() => Backend.OpenStorePage(Cfg.AppId);

    /// <summary>The Steamworks rich presence file (upload by hand in the partner site).</summary>
    public static string PresenceVdf()
    {
        var sb = new System.Text.StringBuilder("\"lang\"\n{\n\t\"Language\"\t\"english\"\n\t\"Tokens\"\n\t{\n");
        foreach (var kv in Cfg.Tokens) sb.Append($"\t\t\"{kv.Key}\"\t\"{kv.Value.Replace("\"", "\\\"")}\"\n");
        return sb.Append("\t}\n}\n").ToString();
    }

    public static List<string> Validate()
    {
        var errs = new List<string>();
        ReloadConfig();
        if (!Godot.FileAccess.FileExists(ConfigPath)) return errs;
        errs.AddRange(StoreAchievements.Validate());
        errs.AddRange(RichPresence.Validate(Cfg));
        errs.AddRange(CloudSaves.Validate(Cfg));
        errs.AddRange(DemoBuild.Validate(Cfg));
        errs.AddRange(InputGlyphs.Validate(Cfg));
        errs.AddRange(DeckSupport.Validate(Cfg));

        // the hub end to end on a throwaway local backend
        var saved = StoryFlags.All.ToList();
        var oldBackend = Backend; bool wasStarted = Started;
        var local = new LocalBackend("user://selftest/platform_unlocks.json"); local.Reset();
        try
        {
            StoryFlags.Clear();
            Start(local);
            var pyre = StoreAchievements.Get("st_pyre");
            if (pyre != null)
            {
                if (local.IsUnlocked(pyre.Api)) errs.Add("platform: st_pyre unlocked before its flag");
                StoryFlags.Set("labyrinth.pyre.cleared");
                if (!local.IsUnlocked(pyre.Api)) errs.Add("platform: st_pyre did not unlock on labyrinth.pyre.cleared");
            }
            var trials = StoreAchievements.Get("lb_trial_all");
            if (trials != null)
            {
                StoryFlags.Set("labyrinth.volt.trial"); StoryFlags.Set("labyrinth.aqua.trial");
                if (!local.Shown.TryGetValue(trials.Api, out var pr) || pr.Item1 != 2 || pr.Item2 != 7) errs.Add("platform: lb_trial_all should show 2 / 7");
            }
            var reborn = StoreAchievements.Get("en_reborn");
            if (reborn != null) { Remiris.Story.Dialogue.RaiseEnded("ng_wake"); if (!local.IsUnlocked(reborn.Api)) errs.Add("platform: en_reborn did not unlock when ng_wake ended"); }
            var all = StoreAchievements.Get("en_all");
            if (all != null)
            {
                foreach (var e in new[] { "ascension", "the_final_king", "redemption", "the_parting", "the_watch", "iron_seal", "the_unmaking", "damnation" }) StoryFlags.Set("campaign.ending." + e);
                if (local.IsUnlocked(all.Api)) errs.Add("platform: en_all unlocked with eight endings");
                StoryFlags.Set("campaign.ending.saiyas_ascension");
                if (!local.IsUnlocked(all.Api)) errs.Add("platform: en_all did not unlock with all nine endings");
            }
            // a load: flags already there, nothing fired
            Stop(); local.Reset(); StoryFlags.Load(new[] { "labyrinth.pyre.cleared", "quest.main_sc_p_07.done" });
            Start(local);
            if (pyre != null && !local.IsUnlocked(pyre.Api)) errs.Add("platform: CheckAll at start missed st_pyre from a loaded save");
            string disp = UpdatePresence(new RichPresence.State { Act = "2", Place = "twin_mirrors", Seats = 2 });
            if (!local.Presence.TryGetValue("steam_display", out var sd) || sd != disp || !local.Presence.ContainsKey("place")) errs.Add("platform: presence was not pushed");
            if (InviteRemotePlay()) errs.Add("platform: the local backend claims a Remote Play invite");
            if (!PresenceVdf().Contains("#Status_Act")) errs.Add("platform: presence VDF is missing tokens");
            if (Cfg.AppId != 0) Godot.GD.PushWarning("[platform] steam.json appId is set; make sure it is the real app, not 480");
        }
        finally
        {
            Stop(); local.Reset();
            StoryFlags.Load(saved);
            Backend = oldBackend; if (wasStarted) Start(oldBackend);
        }
        return errs;
    }
}
