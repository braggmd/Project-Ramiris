using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Godot;

namespace Remiris.Platform;

/// <summary>
/// Steam Deck items the code can do (Deck Verified checklist, systems 12/03, DRAFT). <see cref="IsDeck"/> says whether the
/// game runs on a Deck; <see cref="Profile"/> is the first-run settings there (owed: the game applies it once, before the
/// player's own settings exist); <see cref="ApplyRenderScale"/> sets the 3D render scale on a viewport; the small-text
/// scan reports UI font sizes that would read under Valve's 9 px at 1280 x 800.
/// </summary>
public static class DeckSupport
{
    /// <summary>SteamOS sets SteamDeck=1 for games in Game Mode; Steam itself knows too; a 1280 x 800 Linux screen is the last guess.</summary>
    public static bool IsDeck(Func<string, string> env = null, IPlatformBackend backend = null, string os = null, Vector2I? screen = null)
    {
        env ??= Godot.OS.GetEnvironment;
        if (env("SteamDeck") == "1") return true;
        if ((backend ?? PlatformHub.Backend).OnDeck) return true;
        os ??= Godot.OS.GetName();
        var size = screen ?? (Godot.DisplayServer.GetName() == "headless" ? Vector2I.Zero : Godot.DisplayServer.ScreenGetSize());
        return os == "Linux" && size == new Vector2I(1280, 800);
    }

    public sealed class Settings
    {
        public int WindowMode = 2;            // fullscreen (GameOptions.WindowModes)
        public bool ResolutionAuto = true;    // native 1280 x 800
        public bool VSync = true;
        public bool MotionBlur = false;
        public float RenderScale = 0.8f;      // 3D only, FSR 1 upscale; the UI stays sharp
        public float UiScale = 1.15f;         // HUD text bump for the 7-inch screen
        public int MaxFps = 0;                // leave the cap to Steam's quick menu
    }

    /// <summary>The Deck first-run settings. DRAFT numbers; the bench stage measures whether 0.8 holds 30 fps.</summary>
    public static Settings Profile(PlatformHub.Config c) => new() { RenderScale = c.TargetFps >= 40 ? 0.7f : 0.8f };

    public static void ApplyRenderScale(Viewport v, float scale)
    {
        if (v == null) return;
        v.Scaling3DMode = scale < 0.999f ? Viewport.Scaling3DModeEnum.Fsr : Viewport.Scaling3DModeEnum.Bilinear;
        v.Scaling3DScale = Mathf.Clamp(scale, 0.5f, 1f);
    }

    public sealed record SmallText(string File, int Line, int Px, float AtDeck);

    /// <summary>Font sizes set in UI code (font_size overrides and FontSize), scaled from the 1600 x 900 layout to the Deck's
    /// 1280 x 800 (x0.8, the HUD's own scale). Anything under <paramref name="minPx"/> at the Deck is listed.</summary>
    public static List<SmallText> ScanSmallText(int minPx, string folder = "res://scripts/Remiris/UI/", float scale = 0.8f)
    {
        var res = new List<SmallText>();
        using var d = DirAccess.Open(folder);
        if (d == null) return res;
        var rx = new Regex(@"(?:""font_size""\s*,\s*|FontSize\s*=\s*)(\d{1,3})\b");
        foreach (var f in d.GetFiles().Where(f => f.EndsWith(".cs")))
        {
            var lines = Godot.FileAccess.GetFileAsString(folder + f).Split('\n');
            for (int i = 0; i < lines.Length; i++)
                foreach (Match m in rx.Matches(lines[i]))
                {
                    int px = int.Parse(m.Groups[1].Value);
                    float at = px * scale;
                    if (at < minPx) res.Add(new SmallText(f, i + 1, px, at));
                }
        }
        return res;
    }

    public static List<string> Validate(PlatformHub.Config c)
    {
        var errs = new List<string>();
        string Env(string k) => "";
        string DeckEnv(string k) => k == "SteamDeck" ? "1" : "";
        var local = new LocalBackend("");
        if (!IsDeck(DeckEnv, local, "Windows", Vector2I.Zero)) errs.Add("deck: SteamDeck=1 should mean a Deck");
        if (IsDeck(Env, local, "Windows", new Vector2I(1280, 800))) errs.Add("deck: a 1280 x 800 Windows screen is not a Deck");
        if (!IsDeck(Env, local, "Linux", new Vector2I(1280, 800))) errs.Add("deck: a 1280 x 800 Linux screen should count as a Deck");
        if (IsDeck(Env, local, "Linux", new Vector2I(1920, 1080))) errs.Add("deck: a desktop Linux screen is not a Deck");
        var p = Profile(c);
        if (p.RenderScale < 0.5f || p.RenderScale > 1f || !p.ResolutionAuto || p.MotionBlur) errs.Add("deck: the Deck profile is out of range");
        if (c.DeckResolution.Length != 2 || c.DeckResolution[0] != 1280 || c.DeckResolution[1] != 800) errs.Add("deck: steam.json deck resolution should be 1280 x 800");
        var vp = new SubViewport();
        ApplyRenderScale(vp, p.RenderScale);
        if (Mathf.Abs(vp.Scaling3DScale - p.RenderScale) > 0.001f || vp.Scaling3DMode != Viewport.Scaling3DModeEnum.Fsr) errs.Add("deck: render scale did not apply");
        vp.Free();
        var small = ScanSmallText(c.MinTextPx);
        if (small.Count > 0)
            GD.PushWarning($"[deck] {small.Count} UI font sizes read under {c.MinTextPx} px on a Deck: " + string.Join(", ", small.Take(8).Select(s => $"{s.File}:{s.Line} ({s.Px} px)")));
        return errs;
    }
}
