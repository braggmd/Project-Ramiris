using Godot;

namespace Remiris.UI;

/// <summary>
/// Grey health edge. Separate from the threat red edge and from the overload vignette.
/// It is not a flash, so a future reduce-flashes toggle does not hide it.
/// </summary>
public partial class HealthEdge : ColorRect
{
    const string Code = @"shader_type canvas_item;
uniform sampler2D screen_tex : hint_screen_texture, filter_linear;
uniform float drain = 0.0;
uniform float inner = 0.55;
uniform float sat_min = 0.2;
void fragment() {
    vec2 d = (UV - 0.5) * vec2(1.0, 0.75) * 2.0;
    float r = length(d);
    float edge = smoothstep(inner, 0.58, r) * drain;
    vec3 src = texture(screen_tex, SCREEN_UV).rgb;
    float mx = max(src.r, max(src.g, src.b));
    float mn = min(src.r, min(src.g, src.b));
    float sat = mx <= 0.001 ? 0.0 : (mx - mn) / mx;
    float goal = mix(sat, sat_min, edge);
    float keep = sat <= 0.001 ? 1.0 : clamp(goal / sat, 0.0, 1.0);
    float luma = dot(src, vec3(0.299, 0.587, 0.114));
    vec3 col = mix(vec3(luma), src, keep);
    COLOR = vec4(col, edge);
}";

    ShaderMaterial _mat;

    public override void _Ready()
    {
        Name = "HealthEdge";
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Color = Colors.White;
        _mat = new ShaderMaterial { Shader = new Shader { Code = Code } };
        Material = _mat;
        Visible = false;
    }

    public void Drive(float drain, float inner, float satMin, float dofDistance, float dofAmount)
    {
        if (_mat == null) return;
        _mat.SetShaderParameter("drain", drain);
        _mat.SetShaderParameter("inner", inner);
        _mat.SetShaderParameter("sat_min", satMin);
        _ = dofDistance;
        _ = dofAmount;
        Visible = drain > 0.02f;
    }
}
