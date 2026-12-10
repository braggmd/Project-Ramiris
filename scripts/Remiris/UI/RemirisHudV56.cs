using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Shared;
using Remiris.Player;
using Remiris.Core;

namespace Remiris.UI;

/// <summary>v5.6 HUD art (Framer's HUD v3.1): seen-eye (hidden / suspicious / detected + a red pulse every ~0.6 s), stealth
/// icon (silent / noise / off), rocks counter, key-cap prompts, corruption vignette + status, block state, the festival
/// talk prompt + chat subtitle. The debug HUD (vitals panel in child mode, Prologue status line, enemy state labels, FPS) is
/// hidden unless DebugSettings.DebugHud (F3, or the F2 menu) - off by default.</summary>
public partial class RemirisHud
{
    public const float EyePulsePeriod = 0.6f;
    TextureRect _eye, _eyePulse, _stealthIcon, _rocksIcon, _promptIcon, _corrVignette, _corrIcon, _blockIcon;
    HBoxContainer _talk;
    Label _talkText, _festLine;
    TextureRect _talkCap;
    public string TalkGlyph { get; private set; } = "";
    float _eyeT;
    public string EyeState { get; private set; } = "";
    public float EyePulse { get; private set; }
    public string StealthIcon { get; private set; } = "";
    public string RocksIcon { get; private set; } = "";
    public string PromptIcon { get; private set; } = "";
    public string BlockIcon { get; private set; } = "";
    public bool CorruptionVisible => _corrVignette != null && _corrVignette.Visible;
    public bool DebugHudVisible => _prologue != null && _prologue.Visible;
    public bool VitalsVisible => _vitals != null && _vitals.Visible;
    public string TalkPrompt => _talk != null && _talk.Visible ? _talkText.Text : "";
    public string FestivalLine => _festLine != null && _festLine.Visible ? _festLine.Text : "";

    static TextureRect Icon(Control root, Vector2 size)
    {
        var t = new TextureRect { Visible = false, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, MouseFilter = Control.MouseFilterEnum.Ignore, Size = size, CustomMinimumSize = size };
        root.AddChild(t);
        return t;
    }

    void BuildV56Ui()
    {
        var root = _root;
        if (root == null) return;
        _corrVignette = Icon(root, Vector2.Zero);
        _corrVignette.Texture = UiKit.Tex("res://textures/hud/hud_corruption_vignette_1920x1080.png");
        _corrVignette.StretchMode = TextureRect.StretchModeEnum.Scale;
        _corrVignette.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        root.MoveChild(_corrVignette, 0);
        // eye (top-right under the toasts)
        _eye = Icon(root, new Vector2(96, 96));
        _eye.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopRight);
        _eye.OffsetLeft = -128; _eye.OffsetRight = -32; _eye.OffsetTop = 130; _eye.OffsetBottom = 226;
        _eyePulse = Icon(root, new Vector2(96, 96));
        _eyePulse.Texture = UiKit.Tex("res://textures/hud/hud_eye_detected_layer_pulse.png");
        _eyePulse.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopRight);
        _eyePulse.OffsetLeft = -128; _eyePulse.OffsetRight = -32; _eyePulse.OffsetTop = 130; _eyePulse.OffsetBottom = 226;
        _eyePulse.PivotOffset = new Vector2(48, 48);
        // stealth (bottom-centre, left of the prompt) + rocks + block (bottom-right)
        _stealthIcon = Icon(root, new Vector2(80, 80));
        _stealthIcon.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomLeft);
        _stealthIcon.OffsetLeft = 32; _stealthIcon.OffsetRight = 112; _stealthIcon.OffsetTop = -120; _stealthIcon.OffsetBottom = -40;
        _rocksIcon = Icon(root, new Vector2(150, 54));
        _rocksIcon.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomLeft);
        _rocksIcon.OffsetLeft = 124; _rocksIcon.OffsetRight = 274; _rocksIcon.OffsetTop = -107; _rocksIcon.OffsetBottom = -53;
        _blockIcon = Icon(root, new Vector2(80, 80));
        _blockIcon.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomLeft);
        _blockIcon.OffsetLeft = 286; _blockIcon.OffsetRight = 366; _blockIcon.OffsetTop = -120; _blockIcon.OffsetBottom = -40;
        _corrIcon = Icon(root, new Vector2(80, 80));
        _corrIcon.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomLeft);
        _corrIcon.OffsetLeft = 376; _corrIcon.OffsetRight = 456; _corrIcon.OffsetTop = -120; _corrIcon.OffsetBottom = -40;
        _promptIcon = Icon(root, new Vector2(300, 54));
        _promptIcon.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterBottom);
        _promptIcon.OffsetLeft = -150; _promptIcon.OffsetRight = 150; _promptIcon.OffsetTop = -240; _promptIcon.OffsetBottom = -186;
        // festival talk prompt: [E] talk to ...
        _talk = new HBoxContainer { Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore, Alignment = BoxContainer.AlignmentMode.Center };
        _talk.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterBottom);
        _talk.OffsetLeft = -300; _talk.OffsetRight = 300; _talk.OffsetTop = -240; _talk.OffsetBottom = -186;
        _talk.AddThemeConstantOverride("separation", 10);
        _talkCap = new TextureRect { CustomMinimumSize = new Vector2(67, 48), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered };
        _talk.AddChild(_talkCap);   // v5.6 HUD kit v3.2 glyph (E / X / Square) for the last-used device
        _talkText = UiKit.Text("", 26, UiKit.Ink); _talkText.VerticalAlignment = VerticalAlignment.Center;
        _talkText.AddThemeColorOverride("font_outline_color", Colors.Black); _talkText.AddThemeConstantOverride("outline_size", 6);
        _talk.AddChild(_talkText);
        root.AddChild(_talk);
        _festLine = UiKit.Text("", 28, new Color(1f, 0.95f, 0.85f), false, HorizontalAlignment.Center);
        _festLine.Visible = false; _festLine.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _festLine.AddThemeColorOverride("font_outline_color", Colors.Black); _festLine.AddThemeConstantOverride("outline_size", 7);
        _festLine.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterBottom);
        _festLine.OffsetLeft = -560; _festLine.OffsetRight = 560; _festLine.OffsetTop = -170; _festLine.OffsetBottom = -90;
        root.AddChild(_festLine);
    }

    void UpdateV56Ui(float d)
    {
        if (_eye == null) { BuildV56Ui(); if (_eye == null) return; }
        bool child = _p != null && _p.ChildMode;
        // ---- debug HUD (F3)
        bool dbg = DebugSettings.DebugHud;
        _prologue.Visible = dbg;
        if (_vitals != null && !_leftPanelHold) _vitals.Visible = dbg || !child;
        if (dbg && !_fps.Visible) { _fps.Visible = true; _fps.Text = $"{Engine.GetFramesPerSecond():0} FPS"; }
        // v10 recenter: the eye, stealth, rocks, block and corruption icons and the festival talk line read the cut plaza
        // run's state, so they stay off; the Festival course and the campaign use the main HUD's own prompts.
        EyeState = ""; _eye.Visible = false; _eyeT = 0f; EyePulse = 0f; _eyePulse.Visible = false;
        StealthIcon = ""; _stealthIcon.Visible = false;
        RocksIcon = ""; _rocksIcon.Visible = false;
        // ---- key-cap prompts (art for the known prompts; the text label stays as the fallback)
        string pp = child ? _p.PickupPrompt : "";
        PromptIcon = pp == "" ? "" : pp.Contains("sword") ? InputDevice.PromptId("take_sword") : pp.StartsWith("E") && !pp.Contains("carry") ? InputDevice.PromptId("pickup") : "";   // v5.6 HUD kit v3.2: last-used device
        _promptIcon.Visible = PromptIcon != "";
        if (_promptIcon.Visible) _promptIcon.Texture = UiKit.Tex($"res://textures/hud/hud_prompt_{PromptIcon}.png");
        if (_prompt != null) _prompt.SelfModulate = _promptIcon.Visible ? new Color(1, 1, 1, 0) : Colors.White;
        BlockIcon = ""; _blockIcon.Visible = false;
        _corrVignette.Visible = false; _corrIcon.Visible = false;
        _talk.Visible = false; TalkGlyph = "";
        _festLine.Visible = false;
    }
}
