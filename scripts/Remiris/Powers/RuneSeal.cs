using Godot;
using Remiris.Core;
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
        _shader ??= EngineCalls.Load<Shader>(ShaderPath);
        _atlas ??= EngineCalls.Load<Texture2D>(RuneScript.AtlasPath);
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
        s._mat.SetShaderParameter("draw_world", 1f);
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

    /// <summary>v3 state art in the hole of this circle. Upright. The shader ring remains the charge.</summary>
    public void SetFocusMark(Texture2D tex, bool show)
    {
        float side = 0.42f;
        if (Mesh is QuadMesh q) side = q.Size.X * 0.50f;
        // Negative local Z is toward the player camera once the seal faces that camera.
        var veil = EnsureQuad("FocusVeil", side * 0.92f, -0.012f);
        var outline = EnsureQuad("FocusOutline", side * 1.06f, -0.02f);
        var mark = EnsureQuad("FocusMark", side, -0.03f);
        bool on = show && tex != null && Visible;
        veil.Visible = on;
        // A dark copy of the whole combined image reads as a hard plate on the body. The only dark backing is the radial veil.
        outline.Visible = false;
        mark.Visible = on;
        if (!on || tex == null) return;
        if (veil.MaterialOverride is StandardMaterial3D veilMat)
        {
            veilMat.AlbedoTexture = Veil();
            veilMat.AlbedoColor = Colors.White;
        }
        if (mark.MaterialOverride is StandardMaterial3D m)
        {
            m.AlbedoTexture = tex;
            m.AlbedoColor = Colors.White;
            m.TextureFilter = BaseMaterial3D.TextureFilterEnum.Nearest;
        }
    }

    MeshInstance3D EnsureQuad(string name, float side, float z)
    {
        var node = GetNodeOrNull<MeshInstance3D>(name);
        if (node == null)
        {
            node = new MeshInstance3D
            {
                Name = name,
                Mesh = new QuadMesh { Size = new Vector2(side, side) },
                Position = new Vector3(0f, 0f, z),
                CastShadow = ShadowCastingSetting.Off,
            };
            node.MaterialOverride = new StandardMaterial3D
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            };
            AddChild(node);
        }
        else if (node.Mesh is QuadMesh mesh)
            mesh.Size = new Vector2(side, side);
        return node;
    }

    static Texture2D _veil;
    static Texture2D Veil()
    {
        if (_veil != null && GodotObject.IsInstanceValid(_veil)) return _veil;
        var img = Image.CreateEmpty(64, 64, false, Image.Format.Rgba8);
        for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
            {
                float d = new Vector2(x - 31.5f, y - 31.5f).Length() / 31.5f;
                float a = d >= 1f ? 0f : (1f - d) * (1f - d) * 0.42f;
                img.SetPixel(x, y, new Color(0f, 0f, 0f, a));
            }
        _veil = ImageTexture.CreateFromImage(img);
        return _veil;
    }

    public void SetState(float reveal, float charge, OverloadState stage)
    {
        Reveal = Mathf.Clamp(reveal, 0f, 1f); Charge = Mathf.Clamp(charge, 0f, 1f); OverloadStage = (int)stage;
        _mat.SetShaderParameter("reveal", Reveal);
        _mat.SetShaderParameter("charge", Charge);
        _mat.SetShaderParameter("overload_stage", OverloadStage);
        _mat.SetShaderParameter("stage_color", PolarityVisuals.Overload(stage));
    }

    /// <summary>Additive intensity of this seal. Impact seals drive their own fade from lifetime.</summary>
    public void SetFade(float fade)
    {
        if (Lifetime > 0f) return;
        _mat.SetShaderParameter("fade", Mathf.Clamp(fade, 0f, 1f));
    }

    public bool Stored { get; private set; }

    /// <summary>v7.1 stored charge. The arc is dashed. A live focus leaves this off.</summary>
    public void SetStored(bool stored)
    {
        Stored = stored;
        _mat.SetShaderParameter("stored_mark", stored ? 1f : 0f);
    }

    public void SetGlyphsHidden(bool hidden) => _mat.SetShaderParameter("glyph_count", hidden ? 0 : Glyphs.Length);
    public bool GlyphsHidden => _mat.GetShaderParameter("glyph_count").AsInt32() <= 0;

    public float StarTrace { get; private set; }
    public bool HandCircle { get; private set; }

    /// <summary>v7.2 hand circle. Outer rim stays. The centre mark and the inner charge arc are off.
    /// The star trace is whatever fraction the caller passes. Notches stay off until that mapping is approved.</summary>
    public void SetHandCircle(float starTrace)
    {
        HandCircle = true;
        StarTrace = Mathf.Clamp(starTrace, 0f, 1f);
        _mat.SetShaderParameter("inner_arc", 0f);
        _mat.SetShaderParameter("star_mode", 1f);
        _mat.SetShaderParameter("star_trace", StarTrace);
        _mat.SetShaderParameter("star_points", 5);
        _mat.SetShaderParameter("show_notches", 0f);
        // The screen overlay is the dial the player sees. This quad stays in the world for beam origins.
        _mat.SetShaderParameter("draw_world", 0f);
    }

    public bool WorldDrawn => _mat.GetShaderParameter("draw_world").AsSingle() > 0.5f;

    public float ShaderReveal => _mat.GetShaderParameter("reveal").AsSingle();
    public float ShaderFade => _mat.GetShaderParameter("fade").AsSingle();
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
