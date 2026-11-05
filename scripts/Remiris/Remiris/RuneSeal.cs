using Godot;
using Remiris.Shared;

namespace Remiris.Field;

/// <summary>
/// Cast / charge seal: a flat quad running the shared rune shader (shaders/remiris_rune.gdshader). The ring of runes
/// spells the polarity's name in Elder Futhark (RuneScript), tinted by the polarity color from PolarityVisuals.
/// Parameters: Reveal (ring writes itself as charge builds), Charge (glow), OverloadStage (sheet's overload row).
/// Lifetime &gt; 0 = transient impact seal that fades out and frees itself.
/// </summary>
public partial class RuneSeal : MeshInstance3D
{
    public const string ShaderPath = "res://shaders/remiris_rune.gdshader";
    static Shader _shader;
    static Texture2D _atlas;

    public Polarity Polarity { get; private set; }
    public bool Negative { get; private set; }
    public float Reveal { get; private set; } = 1f;
    public float Charge { get; private set; }
    public int OverloadStage { get; private set; }
    public float Lifetime;
    public int[] Glyphs { get; private set; } = System.Array.Empty<int>();

    ShaderMaterial _mat;
    float _age;

    public static RuneSeal Create(float radius, Polarity p, bool negative = false)
    {
        _shader ??= GD.Load<Shader>(ShaderPath);
        _atlas ??= GD.Load<Texture2D>(RuneScript.AtlasPath);
        var s = new RuneSeal
        {
            Mesh = new QuadMesh { Size = new Vector2(radius * 2f, radius * 2f) },
            CastShadow = ShadowCastingSetting.Off,
        };
        s._mat = new ShaderMaterial { Shader = _shader };
        s._mat.SetShaderParameter("atlas", _atlas);
        s._mat.SetShaderParameter("atlas_cols", RuneScript.Cols);
        s._mat.SetShaderParameter("atlas_rows", RuneScript.Rows);
        s._mat.SetShaderParameter("rim_color", PolarityVisuals.SealGold);
        s.MaterialOverride = s._mat;
        s.SetPolarity(p, negative);
        return s;
    }

    public void SetPolarity(Polarity p, bool negative = false)
    {
        if (Glyphs.Length > 0 && p == Polarity && negative == Negative) return;
        Polarity = p; Negative = negative;
        Glyphs = RuneScript.SealGlyphs(p);
        var arr = new int[32];
        for (int i = 0; i < Glyphs.Length && i < 32; i++) arr[i] = Glyphs[i];
        _mat.SetShaderParameter("glyphs", arr);
        _mat.SetShaderParameter("glyph_count", Glyphs.Length);
        // Thermal cold, gravity hill etc. tint with the negative color, except the dark shroud (rune ring stays legible gold-white).
        var c = negative && p != Polarity.Luminous ? PolarityVisuals.Color(p, true) : PolarityVisuals.Color(p);
        _mat.SetShaderParameter("axis_color", c);
        // Gravity spins inward (counter-clockwise reads as "pulled"), the rest clockwise. Resonant spins in strict slow rhythm.
        _mat.SetShaderParameter("spin", p switch { Polarity.Gravitational => -0.35f, Polarity.Resonant => 0.12f, Polarity.Kinetic => 0.5f, _ => 0.25f });
    }

    public void SetState(float reveal, float charge, OverloadState stage)
    {
        Reveal = Mathf.Clamp(reveal, 0f, 1f); Charge = Mathf.Clamp(charge, 0f, 1f); OverloadStage = (int)stage;
        _mat.SetShaderParameter("reveal", Reveal);
        _mat.SetShaderParameter("charge", Charge);
        _mat.SetShaderParameter("overload_stage", OverloadStage);
        _mat.SetShaderParameter("stage_color", PolarityVisuals.Overload(stage));
    }

    public float ShaderReveal => _mat.GetShaderParameter("reveal").AsSingle();
    public int ShaderStage => _mat.GetShaderParameter("overload_stage").AsInt32();
    public Color ShaderAxisColor => _mat.GetShaderParameter("axis_color").AsColor();

    public override void _Process(double delta)
    {
        if (Lifetime <= 0f) return;
        _age += (float)delta;
        _mat.SetShaderParameter("fade", Mathf.Clamp(1f - _age / Lifetime, 0f, 1f));
        if (_age >= Lifetime) QueueFree();
    }
}
