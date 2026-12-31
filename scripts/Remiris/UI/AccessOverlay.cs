using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.Core;

namespace Remiris.UI;

/// <summary>[DRAFT - Claude] 12/04: the ACCESS options that draw on screen. Sound captions ("[growl, left]") from
/// data/text/sound_captions.json, the beat ring (the Bellwright's bells and any rhythm a level calls <see cref="Beat"/> for),
/// and text size (the interface scale). One layer on the tree root, made by SystemsBoot.</summary>
public partial class AccessOverlay : CanvasLayer
{
    public const string CaptionPath = "res://data/text/sound_captions.json";
    public const float CaptionSeconds = 2.5f, BeatSeconds = 0.6f;
    static AccessOverlay _inst;
    static readonly Dictionary<string, string> _captions = new();
    static bool _loaded, _hooked;
    public static readonly List<(string Text, float Left)> Lines = new();
    public static int Beats { get; private set; }
    public static float BeatLeft { get; private set; }
    float _scale = -1f;
    Label _label;
    BeatDraw _ring;

    public static void Install(Node anyNode)
    {
        if (!_hooked) { _hooked = true; Remiris.Audio.AudioHooks.PlayedAt += OnSound; }
        if (_inst != null && IsInstanceValid(_inst)) return;
        _inst = new AccessOverlay { Name = "AccessOverlay", Layer = 90 };
        anyNode.GetTree().Root.CallDeferred(Node.MethodName.AddChild, _inst);
    }

    static void Load()
    {
        _loaded = true; _captions.Clear();
        if (!Godot.FileAccess.FileExists(CaptionPath)) return;
        try
        {
            using var doc = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(CaptionPath));
            foreach (var p in doc.RootElement.GetProperty("captions").EnumerateObject()) _captions[p.Name] = p.Value.GetString() ?? "";
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException) { GD.PushWarning("[access] captions: " + ex.Message); }
    }

    public static string CaptionFor(string id) { if (!_loaded) Load(); return _captions.GetValueOrDefault(id ?? "", ""); }

    /// <summary>Which side a sound is on, from the active camera: "left", "right", "behind" or "" (ahead or not placed).</summary>
    public static string SideOf(Vector3? at)
    {
        if (at == null || _inst == null || !IsInstanceValid(_inst) || !_inst.IsInsideTree()) return "";
        var cam = _inst.GetViewport()?.GetCamera3D();
        if (cam == null) return "";
        var local = cam.GlobalTransform.AffineInverse() * at.Value;
        if (local.Length() < 2f) return "";
        if (local.Z > 0f && Mathf.Abs(local.X) < local.Z) return "behind";
        if (Mathf.Abs(local.X) < -local.Z * 0.5f) return "";
        return local.X < 0 ? "left" : "right";
    }

    static void OnSound(string id, Vector3? at)
    {
        if (!AccessOptions.SoundCaptions) return;
        string words = CaptionFor(id);
        if (words.Length == 0) return;
        string side = SideOf(at);
        string text = "[" + words + (side.Length > 0 ? ", " + side : "") + "]";
        Lines.RemoveAll(l => l.Text == text);
        Lines.Add((text, CaptionSeconds));
        while (Lines.Count > 3) Lines.RemoveAt(0);
        _inst?.Refresh();
    }

    /// <summary>A beat a player should see as well as hear (the Bellwright's bells). Shows a ring when the option is on.</summary>
    public static void Beat(bool force = false)
    {
        if (!AccessOptions.VisualBeatRing && !force) return;
        Beats++; BeatLeft = BeatSeconds;
        _inst?._ring?.QueueRedraw();
    }

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        _label = new Label { MouseFilter = Control.MouseFilterEnum.Ignore };
        _label.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomLeft);
        _label.OffsetLeft = 40; _label.OffsetTop = -260; _label.OffsetRight = 640; _label.OffsetBottom = -150;
        _label.VerticalAlignment = VerticalAlignment.Bottom;
        _label.AddThemeFontSizeOverride("font_size", 22);
        _label.AddThemeColorOverride("font_outline_color", new Color(0, 0, 0, 0.9f));
        _label.AddThemeConstantOverride("outline_size", 6);
        AddChild(_label);
        _ring = new BeatDraw { MouseFilter = Control.MouseFilterEnum.Ignore };
        _ring.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(_ring);
    }

    void Refresh() { if (_label != null) _label.Text = string.Join("\n", Lines.Select(l => l.Text)); }

    public override void _Process(double delta)
    {
        float d = (float)delta;
        if (Lines.Count > 0)
        {
            for (int i = 0; i < Lines.Count; i++) Lines[i] = (Lines[i].Text, Lines[i].Left - d);
            int n = Lines.RemoveAll(l => l.Left <= 0f);
            if (n > 0) Refresh();
        }
        if (BeatLeft > 0f) { BeatLeft = Mathf.Max(0f, BeatLeft - d); _ring.QueueRedraw(); }
        // text size: the interface scale (menus, HUD, notes). 3D is unchanged.
        // 12/09 clean-up: menus are laid out for 1600x900; on a smaller window they shrink to fit instead of being cut off
        float want = AccessOptions.TextScale[Math.Clamp(AccessOptions.TextSize, 0, AccessOptions.TextScale.Length - 1)] * (DisplayServer.GetName() == "headless" ? 1f : WindowFit(GetTree().Root.Size));   // headless runs keep 1:1 so tests' mouse points stay in window pixels
        if (!Mathf.IsEqualApprox(want, _scale)) { _scale = want; GetTree().Root.ContentScaleFactor = want; }
    }

    /// <summary>The menus' design size (project.godot viewport 1600x900).</summary>
    public static readonly Vector2 DesignSize = new(1600, 900);
    /// <summary>1 at the design size or larger; below it, the factor that makes the design size fit the window.</summary>
    public static float WindowFit(Vector2I win) => win.X <= 0 || win.Y <= 0 ? 1f : Mathf.Min(1f, Mathf.Min(win.X / DesignSize.X, win.Y / DesignSize.Y));

    partial class BeatDraw : Control
    {
        public override void _Draw()
        {
            if (BeatLeft <= 0f) return;
            float k = 1f - BeatLeft / BeatSeconds;
            var c = Size * 0.5f;
            float r = 40f + 140f * k;
            DrawArc(c, r, 0, Mathf.Tau, 64, new Color(1f, 0.95f, 0.7f, 1f - k), 6f);
        }
    }
}
