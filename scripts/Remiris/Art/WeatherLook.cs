using System;
using System.Collections.Generic;
using Godot;

namespace Remiris.Art;

/// <summary>v9 regional art (DRAFT, art thread 12/04): what weather looks like on the ground, beside the weather thread's
/// SkyDriver (which owns rain and snow particles, the lightning flash, the moons, light and fog numbers).
///   * wet ground: the toon shader's rm_wet global (darker, cooler, a faint sky sheen on up-facing faces), dries slowly;
///   * settled snow: rm_snow whitens up-facing faces in snow and blizzard, and always a little in the ice range and Frostshatter;
///   * fog banks: soft low billboards drifting round the camera in fog, storms and blizzards (they work on the
///     Compatibility renderer, unlike FogVolume);
///   * blizzard sheets: wind-blown snow curtains crossing the view.
/// Reads the weather thread's Weather (kind, intensity) and Climate zones. It also restyles SkyDriver's rain, snow and moons
/// once per SkyDriver (<see cref="Restyle"/>); SkyDriver keeps their motion, placement and visibility. Kinds: Clear, Rain, Fog, Storm, Snow, Blizzard, Heat, and the variants Mist, Flurry, HeavySnow, Sleet, Gale (weather 0003). PROTOTYPE numbers.</summary>
public partial class WeatherLook : Node3D
{
    public static Func<(string kind, float intensity)> Source = () =>
        Remiris.World.Weather.Active ? (Remiris.World.Weather.Now.ToString(), Remiris.World.Weather.Intensity) : ("Clear", 0f);
    public static Func<Vector3, string> ZoneAt = p => Remiris.World.Climate.ZoneAt(p).ToString();
    /// <summary>Forces a look (screenshots, tests). Null = follow <see cref="Source"/>.</summary>
    public static (string kind, float intensity)? Forced;

    public float Wet { get; private set; }
    public float Snow { get; private set; }
    public float Banks { get; private set; }
    public float Sheets { get; private set; }
    public bool Snap = true;   // first frame jumps straight to the target

    readonly List<MeshInstance3D> _banks = new();
    readonly List<MeshInstance3D> _sheets = new();
    readonly RandomNumberGenerator _rng = new() { Seed = 77 };
    static ShaderMaterial _bankMat, _sheetMat;

    const string BankShader = @"shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_mix;
uniform vec4 tint : source_color = vec4(0.82, 0.84, 0.88, 1.0);
uniform float amount = 0.0;
void vertex() { MODELVIEW_MATRIX = VIEW_MATRIX * mat4(INV_VIEW_MATRIX[0], INV_VIEW_MATRIX[1], INV_VIEW_MATRIX[2], MODEL_MATRIX[3]); MODELVIEW_MATRIX = MODELVIEW_MATRIX * mat4(vec4(length(MODEL_MATRIX[0].xyz),0,0,0), vec4(0,length(MODEL_MATRIX[1].xyz),0,0), vec4(0,0,1,0), vec4(0,0,0,1)); }
void fragment() {
	vec2 q = UV * 2.0 - 1.0;
	float r = length(q * vec2(1.0, 1.6));
	float wob = sin(UV.x * 9.0 + TIME * 0.2) * 0.04 + sin(UV.x * 23.0 - TIME * 0.13) * 0.02;
	float a = smoothstep(1.0, 0.2, r + wob) * smoothstep(-1.0, -0.2, q.y + 0.4);
	ALBEDO = tint.rgb;
	ALPHA = a * amount * 0.55;
}";
    const string SheetShader = @"shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_mix;
uniform float amount = 0.0;
uniform vec2 wind = vec2(1.6, -0.35);
float h(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
float n(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f);
	return mix(mix(h(i), h(i + vec2(1, 0)), f.x), mix(h(i + vec2(0, 1)), h(i + vec2(1, 1)), f.x), f.y); }
void fragment() {
	vec2 p = UV * vec2(6.0, 3.0) - wind * TIME;
	float s = n(p) * 0.6 + n(p * 2.7 + 3.1) * 0.3 + n(p * 7.0 - 1.7) * 0.1;
	float streak = smoothstep(0.55, 0.85, n(vec2(UV.x * 40.0 - TIME * wind.x * 9.0, UV.y * 4.0 - TIME * wind.y * 9.0)));
	float edge = smoothstep(0.0, 0.25, UV.x) * smoothstep(1.0, 0.75, UV.x) * smoothstep(0.0, 0.3, UV.y) * smoothstep(1.0, 0.6, UV.y);
	ALBEDO = vec3(0.93, 0.95, 1.0);
	ALPHA = clamp(s * 0.7 + streak * 0.5, 0.0, 1.0) * edge * amount * 0.75;
}";

    public override void _Ready()
    {
        Name = "WeatherLook";
        _bankMat ??= new ShaderMaterial { Shader = new Shader { Code = BankShader } };
        _sheetMat ??= new ShaderMaterial { Shader = new Shader { Code = SheetShader } };
        for (int i = 0; i < 14; i++)
        {
            var m = new MeshInstance3D { Name = $"FogBank{i}", Mesh = new QuadMesh { Size = new Vector2(1f, 1f) }, MaterialOverride = (Material)_bankMat.Duplicate(), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false };
            AddChild(m); _banks.Add(m);
        }
        for (int i = 0; i < 4; i++)
        {
            var m = new MeshInstance3D { Name = $"BlizzardSheet{i}", Mesh = new QuadMesh { Size = new Vector2(1f, 1f) }, MaterialOverride = (Material)_sheetMat.Duplicate(), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false };
            AddChild(m); _sheets.Add(m);
        }
    }

    public override void _ExitTree()
    {
        RenderingServer.GlobalShaderParameterSet("rm_wet", 0f);
        RenderingServer.GlobalShaderParameterSet("rm_snow", 0f);
    }

    /// <summary>Targets for a kind and intensity in a zone: (wet, snow, fog banks, blizzard sheets), all 0..1.</summary>
    public static (float wet, float snow, float banks, float sheets) Targets(string kind, float i, string zone)
    {
        float snowBase = zone is "IceRange" or "Frostshatter" ? 0.55f : zone == "Crowns" ? 0.15f : 0f;
        return kind switch
        {
            "Rain" => (0.75f * i, snowBase * 0.6f, 0.1f * i, 0f),
            "Storm" => (1f * i, snowBase * 0.6f, 0.45f * i, 0f),
            "Fog" => (0.15f * i, snowBase, 1f * i, 0f),
            "Snow" => (0.1f * i, Mathf.Max(snowBase, 0.65f * i), 0.25f * i, 0.15f * i),
            "Blizzard" => (0.1f * i, Mathf.Max(snowBase, 1f * i), 0.4f * i, 0.8f * i),
            "Heat" => (0f, 0f, 0f, 0f),
            // weather 0003 variants (12/04): their own looks, not just a weaker family
            "Mist" => (0.1f * i, snowBase, 0.45f * i, 0f),                                        // a thin low haze: a few banks, no wall
            "Flurry" => (0.05f * i, Mathf.Max(snowBase, 0.3f * i), 0.1f * i, 0.05f * i),        // a dusting
            "HeavySnow" => (0.1f * i, Mathf.Max(snowBase, 0.95f * i), 0.35f * i, 0.3f * i),     // deep and still: little drift
            "Sleet" => (0.7f * i, Mathf.Max(snowBase * 0.6f, 0.2f * i), 0.15f * i, 0f),         // wet ground with a grey slush
            "Gale" => (0f, snowBase, 0f, snowBase > 0.3f ? 0.35f * i : 0f),                       // clear sky; in the snow lands it lifts spindrift
            _ => (0f, snowBase, zone == "NorthLakes" ? 0.25f : 0f, 0f),   // the lakes keep a little mist at any hour
        };
    }

    Remiris.World.SkyDriver _styled;
    public override void _Process(double delta)
    {
        float d = (float)delta;
        if (Remiris.World.SkyDriver.Instance is { } sky && sky != _styled && IsInstanceValid(sky)) { Restyle(sky); _styled = sky; }
        var cam = GetViewport()?.GetCamera3D();
        if (cam == null) return;
        var (kind, inten) = Forced ?? Source();
        var zone = ZoneAt(cam.GlobalPosition);
        var t = Targets(kind, Mathf.Clamp(inten, 0f, 1f), zone);
        // wet comes on in about 20 s and dries over about 2 minutes; snow settles in about 40 s
        float Ease(float v, float to, float up, float down) => Snap ? to : Mathf.MoveToward(v, to, d / (to > v ? up : down));
        Wet = Ease(Wet, t.wet, 20f, 120f); Snow = Ease(Snow, t.snow, 40f, 90f); Banks = Ease(Banks, t.banks, 8f, 8f); Sheets = Ease(Sheets, t.sheets, 4f, 4f);
        Snap = false;
        RenderingServer.GlobalShaderParameterSet("rm_wet", Wet);
        RenderingServer.GlobalShaderParameterSet("rm_snow", Snow);
        var at = cam.GlobalPosition;
        var fwd = -cam.GlobalBasis.Z with { Y = 0f };
        fwd = fwd.LengthSquared() > 0.001f ? fwd.Normalized() : Vector3.Forward;
        for (int i = 0; i < _banks.Count; i++)
        {
            var b = _banks[i];
            b.Visible = Banks > 0.01f;
            if (!b.Visible) continue;
            // each bank keeps a slot in a fan ahead of the camera, wraps round when it falls behind
            float a = (i / (float)_banks.Count - 0.5f) * 2.4f + Mathf.Sin(i * 3.1f) * 0.15f;
            float dist = 28f + (i * 37 % 90);
            var dir = fwd.Rotated(Vector3.Up, a);
            var want = at + dir * dist + Vector3.Up * (-at.Y + 2.5f + (i % 3) * 2f) + Vector3.Right * Mathf.Sin((float)Time.GetTicksMsec() * 0.00005f + i) * 6f;
            if (b.GlobalPosition.DistanceSquaredTo(want) > 2500f) b.GlobalPosition = want; else b.GlobalPosition = b.GlobalPosition.Lerp(want, d * 0.5f);
            float w = 40f + (i * 13 % 30);
            b.Scale = new Vector3(w, w * 0.32f, 1f);
            ((ShaderMaterial)b.MaterialOverride).SetShaderParameter("amount", Banks);
            ((ShaderMaterial)b.MaterialOverride).SetShaderParameter("tint", zone is "IceRange" or "Frostshatter" ? new Color(0.88f, 0.91f, 0.96f) : zone == "NorthLakes" ? new Color(0.74f, 0.8f, 0.78f) : new Color(0.8f, 0.82f, 0.86f));
        }
        for (int i = 0; i < _sheets.Count; i++)
        {
            var s = _sheets[i];
            s.Visible = Sheets > 0.01f;
            if (!s.Visible) continue;
            float dist = 9f + i * 11f;
            s.GlobalPosition = at + fwd * dist + Vector3.Up * (-at.Y + 6f + i);
            s.GlobalBasis = Basis.LookingAt(-fwd, Vector3.Up).Scaled(new Vector3(18f + dist * 1.4f, 12f + i * 3f, 1f));
            ((ShaderMaterial)s.MaterialOverride).SetShaderParameter("amount", Sheets * (1f - i * 0.12f));
        }
    }

    // ------------------------------------------------------------------ SkyDriver restyle
    const string MoonShader = @"shader_type spatial;
render_mode unshaded, fog_disabled, shadows_disabled, depth_draw_never, cull_back;
// Moon surface (art thread 12/04): same uniforms as SkyDriver's, so it keeps driving light, visibility and glow.
// Large dark maria, ringed craters and a soft limb; seed sets the face, maria how much sea it shows.
uniform vec4 tint : source_color = vec4(1.0);
uniform vec3 light_dir = vec3(0.0, 1.0, 0.0);
uniform float vis = 1.0;
uniform float glow = 0.0;
uniform float seed = 1.0;
uniform float maria = 0.55;
uniform vec3 sea_tint : source_color = vec3(0.72, 0.70, 0.68);
varying vec3 wn;
varying vec3 vn;
void vertex() { wn = normalize((MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz); vn = NORMAL; }
float h3(vec3 p) { return fract(sin(dot(p, vec3(127.1, 311.7, 74.7))) * 43758.5453); }
float n3(vec3 p) { vec3 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f);
	return mix(mix(mix(h3(i), h3(i + vec3(1,0,0)), f.x), mix(h3(i + vec3(0,1,0)), h3(i + vec3(1,1,0)), f.x), f.y),
	           mix(mix(h3(i + vec3(0,0,1)), h3(i + vec3(1,0,1)), f.x), mix(h3(i + vec3(0,1,1)), h3(i + vec3(1,1,1)), f.x), f.y), f.z); }
float craters(vec3 p) {
	vec3 i = floor(p), f = fract(p); float best = 1.0, rim = 0.0;
	for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++) for (int z = -1; z <= 1; z++) {
		vec3 g = vec3(float(x), float(y), float(z)); vec3 o = vec3(h3(i + g), h3(i + g + 7.1), h3(i + g + 3.3));
		float r = 0.18 + 0.22 * h3(i + g + 11.0); float d = length(g + o - f) / r;
		if (d < 1.0 && h3(i + g + 5.0) > 0.45) { best = min(best, d); rim = max(rim, smoothstep(0.75, 0.95, d) * smoothstep(1.0, 0.95, d)); }
	}
	return (1.0 - smoothstep(0.0, 0.8, 1.0 - best)) * 0.0 + rim * 0.6 - (1.0 - smoothstep(0.55, 0.85, best)) * 0.35;
}
void fragment() {
	vec3 n = normalize(wn); vec3 p = normalize(vn) * 2.2 + seed * 3.7;
	float sea = smoothstep(0.52, 0.62, n3(p * 0.9) * 0.65 + n3(p * 2.1) * 0.35) * maria;
	float c = craters(normalize(vn) * 5.0 + seed) + 0.5 * craters(normalize(vn) * 11.0 + seed * 2.0);
	vec3 base = mix(tint.rgb, tint.rgb * sea_tint, sea) * (1.0 + c * 0.35) * (0.94 + 0.06 * n3(p * 9.0));
	float lit = smoothstep(-0.015, 0.035, dot(n, normalize(light_dir)));   // weather 0003: a sharp terminator
	float limb = mix(0.82, 1.0, pow(clamp(dot(normalize(vn), vec3(0.0, 0.0, 1.0)) * 0.5 + 0.5, 0.0, 1.0), 0.4));
	ALBEDO = base * limb * mix(0.09, 1.0, lit) + tint.rgb * glow;   // the dark side keeps a faint earthshine
	ALPHA = clamp(vis * tint.a * mix(0.85, 1.0, lit), 0.0, 1.0);   // nearly opaque: the disc edge stays sharp
}";
    static Shader _moonShader;
    static Texture2D _soft;
    /// <summary>SkyDriver's rain, snow and moons in the art's look. Materials only; the driver keeps everything else.</summary>
    public static void Restyle(Remiris.World.SkyDriver sky)
    {
        _moonShader ??= new Shader { Code = MoonShader };
        foreach (var (name, seed, maria, sea) in new[] { ("TrueMoon", 1.3f, 0.6f, new Color(0.70f, 0.68f, 0.66f)), ("FalseMoon", 4.1f, 0.25f, new Color(0.86f, 0.74f, 0.5f)) })
        {
            if (sky.GetNodeOrNull<MeshInstance3D>(name) is not { MaterialOverride: ShaderMaterial m } mi) continue;
            m.Shader = _moonShader;
            m.SetShaderParameter("seed", seed); m.SetShaderParameter("maria", maria); m.SetShaderParameter("sea_tint", sea);
            if (mi.Mesh is SphereMesh sp) { sp.RadialSegments = 48; sp.Rings = 24; }
        }
        _soft ??= new GradientTexture2D { Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new Vector2(0.5f, 0.5f), FillTo = new Vector2(1f, 0.5f), Width = 32, Height = 32,
            Gradient = new Gradient { Offsets = new[] { 0f, 1f }, Colors = new[] { new Color(1f, 1f, 1f, 1f), new Color(1f, 1f, 1f, 0f) } } };
        if (sky.GetNodeOrNull<CpuParticles3D>("Rain") is { } rain)
        {
            // long thin streaks along their fall, pale and cool, more of them
            rain.Mesh = new QuadMesh { Size = new Vector2(0.018f, 0.85f) };
            rain.ParticleFlagAlignY = true;
            rain.Amount = 900;
            rain.MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.78f, 0.86f, 0.98f, 0.32f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, BillboardMode = BaseMaterial3D.BillboardModeEnum.FixedY, CullMode = BaseMaterial3D.CullModeEnum.Disabled };
        }
        if (sky.GetNodeOrNull<CpuParticles3D>("Snow") is { } snow)
        {
            // soft round flakes of a few sizes
            snow.Mesh = new QuadMesh { Size = new Vector2(0.1f, 0.1f) };
            snow.ScaleAmountMin = 0.6f; snow.ScaleAmountMax = 1.6f;
            snow.Amount = 1100;
            snow.MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.97f, 0.98f, 1f, 0.9f), AlbedoTexture = _soft, Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled };
        }
    }
}
