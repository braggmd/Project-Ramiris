using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;

namespace Remiris.Platform;

/// <summary>
/// The store layer (systems 12/03; Steam integration plan v1). Game code never talks to a store: it sets flags,
/// ends talks and asks <see cref="PlatformHub"/> for presence, glyphs and invites. One backend answers at a time:
/// <see cref="SteamBackend"/> when the GodotSteam extension is loaded and Steam started, else <see cref="LocalBackend"/>
/// (dev, tests, a DRM-free build). Nothing here needs Steamworks credentials to build or test.
/// </summary>
public interface IPlatformBackend
{
    string Name { get; }
    /// <summary>The store is up (Steam running and initialised). Local is always ready.</summary>
    bool Ready { get; }
    bool IsUnlocked(string api);
    /// <summary>Unlock once. Returns true the first time.</summary>
    bool Unlock(string api);
    void Progress(string api, int current, int max);
    void SetPresence(string key, string value);
    void ClearPresence();
    /// <summary>Steam overlay: Remote Play Together invite. False when there is no overlay.</summary>
    bool InviteRemotePlay();
    /// <summary>Steam overlay store page (the demo's wishlist button). False when there is no overlay.</summary>
    bool OpenStorePage(long appId);
    /// <summary>A glyph image path for an action from the store's input layer, or "" (the game's own glyphs then).</summary>
    string GlyphFor(string action);
    /// <summary>Running on a Steam Deck (Steam's own answer; the game also checks the OS).</summary>
    bool OnDeck { get; }
    /// <summary>Steam's on-screen keyboard over a text box (Deck Verified: no physical keyboard needed). False without Steam.</summary>
    bool ShowKeyboard(Rect2I field, bool multiline);
    void Tick();
}

/// <summary>Keeps unlocks in a small JSON file (user://platform/local_unlocks.json), so dev builds, tests and a
/// DRM-free build behave like the store. Presence is kept in memory for the HUD and tests.</summary>
public sealed class LocalBackend : IPlatformBackend
{
    public string Name => "local";
    public bool Ready => true;
    public bool OnDeck => false;
    public string FilePath;
    readonly HashSet<string> _unlocked = new();
    public readonly Dictionary<string, string> Presence = new();
    public readonly Dictionary<string, (int, int)> Shown = new();
    public int Invites, StoreOpens;

    public LocalBackend(string filePath = "user://platform/local_unlocks.json") { FilePath = filePath; Load(); }

    void Load()
    {
        _unlocked.Clear();
        if (string.IsNullOrEmpty(FilePath) || !Godot.FileAccess.FileExists(FilePath)) return;
        var v = Json.ParseString(Godot.FileAccess.GetFileAsString(FilePath));
        if (v.VariantType == Variant.Type.Array) foreach (var s in v.AsGodotArray()) _unlocked.Add(s.AsString());
    }

    void Save()
    {
        if (string.IsNullOrEmpty(FilePath)) return;
        int slash = FilePath.LastIndexOf('/');
        if (slash > "user://".Length) DirAccess.MakeDirRecursiveAbsolute(FilePath[..slash]);
        using var f = Godot.FileAccess.Open(FilePath, Godot.FileAccess.ModeFlags.Write);
        f?.StoreString(EngineCalls.Json(new Godot.Collections.Array(_unlocked.OrderBy(x => x).Select(x => Variant.From(x)))));
    }

    public bool IsUnlocked(string api) => _unlocked.Contains(api);
    public bool Unlock(string api) { if (!_unlocked.Add(api)) return false; Save(); return true; }
    public void Progress(string api, int current, int max) => Shown[api] = (current, max);
    public void SetPresence(string key, string value) { if (string.IsNullOrEmpty(value)) Presence.Remove(key); else Presence[key] = value; }
    public void ClearPresence() => Presence.Clear();
    public bool InviteRemotePlay() { Invites++; return false; }
    public bool OpenStorePage(long appId) { StoreOpens++; return false; }
    public string GlyphFor(string action) => "";
    public int Keyboards;
    public bool ShowKeyboard(Rect2I field, bool multiline) { Keyboards++; return false; }
    public void Tick() { }
    public void Reset() { _unlocked.Clear(); Presence.Clear(); Shown.Clear(); Save(); }
}

/// <summary>
/// Steam through the GodotSteam GDExtension, called by name so the game builds and runs without it. PLACEHOLDER until
/// the Steamworks partner account exists: the app id in data/platform/steam.json is 0, so this never starts and the local
/// backend answers. For a dev test with Valve's sample app set appId 480 (Spacewar) there and install GodotSteam.
/// Method names are GodotSteam 4.x; check them against the pinned version (one table, <see cref="M"/>).
/// </summary>
public sealed class SteamBackend : IPlatformBackend
{
    /// <summary>GodotSteam method names in one place (verify on the pinned GodotSteam release).</summary>
    public static class M
    {
        public const string Init = "steamInitEx", Running = "isSteamRunning", Callbacks = "run_callbacks",
            SetAch = "setAchievement", GetAch = "getAchievement", Store = "storeStats", Progress = "indicateAchievementProgress",
            SetRp = "setRichPresence", ClearRp = "clearRichPresence", RemotePlay = "activateGameOverlayRemotePlayTogetherInviteDialog",
            ToStore = "activateGameOverlayToStore", OnDeck = "isSteamRunningOnSteamDeck",
            InputInit = "inputInit", Keyboard = "showFloatingGamepadTextInput", OverlaySignal = "overlay_toggled", ActionSet = "getActionSetHandle", ActivateSet = "activateActionSet",
            DigitalAction = "getDigitalActionHandle", Origins = "getDigitalActionOrigins", GlyphPng = "getGlyphPNGForActionOrigin";
    }

    readonly GodotObject _s;
    public string Name => "steam";
    public bool Ready { get; private set; }
    bool _storeDirty;

    SteamBackend(GodotObject s) { _s = s; }

    /// <summary>Start Steam when the extension is loaded and an app id is set. Returns null otherwise (then local).</summary>
    public static SteamBackend TryStart(long appId)
    {
        if (appId <= 0 || !Engine.HasSingleton("Steam")) return null;
        var s = Engine.GetSingleton("Steam");
        var b = new SteamBackend(s);
        if (!s.HasMethod(M.Init)) return null;
        var r = s.Call(M.Init, false);   // embed_callbacks off: Tick() runs them
        int status = r.VariantType == Variant.Type.Dictionary && r.AsGodotDictionary().ContainsKey("status") ? r.AsGodotDictionary()["status"].AsInt32() : -1;
        b.Ready = status == 0 && (!s.HasMethod(M.Running) || s.Call(M.Running).AsBool());
        if (b.Ready && s.HasMethod(M.InputInit)) s.Call(M.InputInit);
        // Deck good practice: pause when the Steam overlay opens (PlatformHub.OverlayChanged; the game owes the pause)
        if (b.Ready && s.HasSignal(M.OverlaySignal))
            s.Connect(M.OverlaySignal, Callable.From((bool active, bool userInitiated, long appId) => PlatformHub.RaiseOverlay(active)));
        return b.Ready ? b : null;
    }

    Variant Try(string method, params Variant[] args) => _s.HasMethod(method) ? _s.Call(method, args) : default;

    public bool OnDeck => Ready && Try(M.OnDeck).AsBool();
    public bool IsUnlocked(string api)
    {
        var r = Try(M.GetAch, api);
        return r.VariantType == Variant.Type.Dictionary && r.AsGodotDictionary().TryGetValue("achieved", out var a) && a.AsBool();
    }
    public bool Unlock(string api)
    {
        if (!Ready || IsUnlocked(api)) return false;
        Try(M.SetAch, api); _storeDirty = true;
        return true;
    }
    public void Progress(string api, int current, int max) { if (Ready && current < max) Try(M.Progress, api, current, max); }
    public void SetPresence(string key, string value) { if (Ready) Try(M.SetRp, key, value ?? ""); }
    public void ClearPresence() { if (Ready) Try(M.ClearRp); }
    public bool InviteRemotePlay() { if (!Ready) return false; Try(M.RemotePlay, 0); return true; }
    public bool ShowKeyboard(Rect2I r, bool multiline) { if (!Ready || !_s.HasMethod(M.Keyboard)) return false; return Try(M.Keyboard, multiline ? 1 : 0, r.Position.X, r.Position.Y, r.Size.X, r.Size.Y).AsBool(); }
    public bool OpenStorePage(long appId) { if (!Ready || appId <= 0) return false; Try(M.ToStore, appId, 0); return true; }
    public string GlyphFor(string action)
    {
        if (!Ready) return "";
        var h = Try(M.DigitalAction, action);
        if (h.VariantType == Variant.Type.Nil) return "";
        var set = Try(M.ActionSet, SteamInputSets.Current);
        var o = Try(M.Origins, 0, set, h);   // 0 = all controllers
        if (o.VariantType != Variant.Type.Array || o.AsGodotArray().Count == 0) return "";
        return Try(M.GlyphPng, o.AsGodotArray()[0], 1, 0).AsString();   // medium size, no flags
    }
    public void Tick()
    {
        if (!Ready) return;
        Try(M.Callbacks);
        if (_storeDirty) { Try(M.Store); _storeDirty = false; }
    }
}

/// <summary>The Steam Input action set the game is in (data/platform/steam.json input.sets). PlatformHub moves it.</summary>
public static class SteamInputSets
{
    public static string Current { get; private set; } = "OnFoot";
    public static event Action<string> Changed;
    public static void Use(string set) { if (string.IsNullOrEmpty(set) || set == Current) return; Current = set; Changed?.Invoke(set); }
}
