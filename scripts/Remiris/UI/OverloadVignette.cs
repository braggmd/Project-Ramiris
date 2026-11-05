using Godot;
using Remiris.Feedback;
using Remiris.Shared;

namespace Remiris.UI;

/// <summary>
/// Overload telegraph: screen-edge vignette that eases toward the current stage — Warning amber #FFBE46 slow pulse,
/// Critical red #EB3C32 fast pulse and wider, Exploding white #FFFAF0 full edge. Stage colors are the art sheet's;
/// intensities / pulse rates are PROTOTYPE (FeedbackCatalog.VignetteFor).
/// </summary>
public partial class OverloadVignette : ColorRect
{
    const string Code = @"shader_type canvas_item;
uniform vec4 tint : source_color = vec4(1.0);
uniform float intensity = 0.0;
uniform float inner = 0.6;
uniform float pulse_hz = 0.0;
void fragment() {
    vec2 d = (UV - 0.5) * vec2(1.0, 0.75) * 2.0;
    float r = length(d);
    float edge = smoothstep(inner, 1.25, r);
    float pulse = pulse_hz > 0.0 ? 0.7 + 0.3 * sin(TIME * pulse_hz * 6.2831) : 1.0;
    COLOR = vec4(tint.rgb, edge * intensity * pulse);
}";
    ShaderMaterial _mat;
    public OverloadState Stage { get; private set; }
    public float Intensity { get; private set; }
    public Color Tint { get; private set; }

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Color = Colors.White;
        _mat = new ShaderMaterial { Shader = new Shader { Code = Code } };
        Material = _mat;
    }

    /// <summary>Called each frame by the HUD with the live overload state.</summary>
    public void Drive(OverloadState s, float delta)
    {
        if (s != OverloadState.Safe) { Stage = s; Tint = PolarityVisuals.Overload(s); }
        var v = FeedbackCatalog.VignetteFor(s);
        Intensity = Mathf.MoveToward(Intensity, v.Intensity, delta * (s == OverloadState.Exploding ? 8f : 1.5f));
        if (s == OverloadState.Safe && Intensity <= 0.001f) Stage = OverloadState.Safe;
        _mat.SetShaderParameter("tint", Tint);
        _mat.SetShaderParameter("intensity", Intensity);
        _mat.SetShaderParameter("inner", v.Inner);
        _mat.SetShaderParameter("pulse_hz", v.PulseHz);
        Visible = Intensity > 0.001f;
    }
}
