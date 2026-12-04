using System.Collections.Generic;
using Godot;
using Remiris.Core;
using Remiris.Shared;

namespace Remiris.World;

/// <summary>v9 world chemistry readability pass (OPTION, 12/04): the element colours a player must tell apart, and a
/// check of them under the four colour sets (AccessOptions.ColourMode: off, protanopia, deuteranopia, tritanopia).
/// Simulation: Machado, Oliveira and Fernandes 2009 (full severity) in linear RGB; difference: CIE76 delta E in Lab.
/// A pair "reads" when its delta E is at least <see cref="MinDelta"/> in every set. Colours that failed got a per-set
/// shift here (VoltCharged); everything else holds as authored. Shapes, motion and sound carry the meaning first
/// (AccessOptions.ElementShapes): colour is the second cue.</summary>
public static class ElementPalette
{
    public const float MinDelta = 10f;
    public static readonly Color VoltQuickBase = new("#6FE0FF"), VoltChargedBase = new("#8FF4FF"), VoltChargedRedGreen = new("#FFFFFF");
    public static readonly Color Hum = new(0.75f, 0.55f, 1f);
    /// <summary>The colour set in force (0 off, 1 protanopia, 2 deuteranopia, 3 tritanopia). Tests may pin it.</summary>
    public static int? ModeOverride;
    public static int Mode => ModeOverride ?? AccessOptions.ColourMode;
    public static Color VoltQuick => VoltQuickBase;
    /// <summary>Ground cover: dry brush burns faster than grass, so the two must read apart. Under a red-green filter the
    /// authored straw and green collapse (delta E 7), so brush turns a paler straw there.</summary>
    public static readonly Color GrassBase = new(0.36f, 0.58f, 0.24f), BrushBase = new(0.72f, 0.6f, 0.32f), BrushRedGreen = new(0.86f, 0.76f, 0.46f);
    public static Color Grass => GrassBase;
    public static Color Brush => Mode is 1 or 2 ? BrushRedGreen : BrushBase;
    public static Color VoltCharged => Mode is 1 or 2 or 3 ? VoltChargedRedGreen : VoltChargedBase;   // cyan reads as ice (red-green) or as the quick arc (blue-yellow)

    static bool _hooked;
    /// <summary>When the colour filter changes, the ground redraws in the new colours (ElementView reads Grass and Brush).</summary>
    public static void Hook()
    {
        if (_hooked) return;
        _hooked = true;
        AccessOptions.Changed += () => { ElementWorld.Grid.DirtyAll = true; ElementWorld.Grid.Dirty = true; };
    }

    /// <summary>The pairs that carry a rule: (name, a, b). Built for the set in force.</summary>
    public static List<(string Name, Color A, Color B)> Pairs()
    {
        var water = new Color(0.25f, 0.62f, 0.95f); var ice = new Color(0.82f, 0.93f, 1f);
        return new()
        {
            ("live water vs clear water", Stimuli.VoltTint(0.5f), water),
            ("charged arc vs ice", Stimuli.VoltTint(1f), ice),
            ("quick vs charged arc", Stimuli.VoltTint(0.5f), Stimuli.VoltTint(1f)),
            ("charged vs full arc", Stimuli.VoltTint(1f), Stimuli.VoltTint(1.5f)),
            ("storm hum vs ice", Hum, ice),
            ("dying embers vs ordinary fire", Stimuli.FireTint(0.35f), Stimuli.FireTint(0.75f)),
            ("ordinary vs hot fire", Stimuli.FireTint(0.75f), Stimuli.FireTint(1.05f)),
            ("hot vs white fire", Stimuli.FireTint(1.05f), Stimuli.FireTint(1.35f)),
            ("fire vs grass", Stimuli.FireTint(0.75f), new Color(0.36f, 0.58f, 0.24f)),
            ("embers vs grass", Stimuli.FireTint(0.35f), new Color(0.36f, 0.58f, 0.24f)),
            ("fire vs volt", Stimuli.FireTint(0.75f), Stimuli.VoltTint(0.5f)),
            ("blue-white fire vs ice", Stimuli.FireTint(1.7f), ice),
            ("grass vs dry brush", Grass, Brush),
            // foe marks (the HUD and the body tint): the ones a player acts on
            ("frozen vs chilled mark", Mark("frozen"), Mark("chilled")),
            ("stunned vs chilled mark", Mark("stunned"), Mark("chilled")),
            ("stunned vs dazzled mark", Mark("stunned"), Mark("dazzled")),
            ("wet vs charged mark", Mark("wet"), Mark("charged")),
            ("burn vs charged mark", Mark("burn"), Mark("charged")),
            ("pitch vs shrouded mark", Mark("oil"), Mark("shrouded")),
            ("steam vs stunned mark", Mark("steam"), Mark("stunned")),
        };
    }

    static Color Mark(string id) => Remiris.Shared.PolarityVisuals.Status(id);

    /// <summary>The seven powers' world and HUD colours (wards wear their power's colour; the wheel and slots the HUD's).</summary>
    public static List<(string Name, Color A, Color B)> PowerPairs()
    {
        var list = new List<(string, Color, Color)>();
        var all = System.Enum.GetValues<Polarity>();
        for (int i = 0; i < all.Length; i++)
            for (int j = i + 1; j < all.Length; j++)
            {
                list.Add(($"{all[i]} vs {all[j]} power", Remiris.Shared.PolarityVisuals.Color(all[i]), Remiris.Shared.PolarityVisuals.Color(all[j])));
                list.Add(($"{all[i]} vs {all[j]} HUD", Remiris.Shared.PolarityVisuals.Hud(all[i]), Remiris.Shared.PolarityVisuals.Hud(all[j])));
            }
        return list;
    }

    static readonly float[][][] Cvd =
    {
        null,
        new[] { new[] { 0.152286f, 1.052583f, -0.204868f }, new[] { 0.114503f, 0.786281f, 0.099216f }, new[] { -0.003882f, -0.048116f, 1.051998f } },
        new[] { new[] { 0.367322f, 0.860646f, -0.227968f }, new[] { 0.280085f, 0.672501f, 0.047413f }, new[] { -0.011820f, 0.042940f, 0.968881f } },
        new[] { new[] { 1.255528f, -0.076749f, -0.178779f }, new[] { -0.078411f, 0.930809f, 0.147602f }, new[] { 0.004733f, 0.691367f, 0.303900f } },
    };

    /// <summary>How a colour looks to a viewer with this colour set's deficiency.</summary>
    public static Color Simulate(Color c, int mode)
    {
        if (mode <= 0 || mode >= Cvd.Length) return c;
        var m = Cvd[mode];
        float r = c.SrgbToLinear().R, g = c.SrgbToLinear().G, b = c.SrgbToLinear().B;
        return new Color(Mathf.Clamp(m[0][0] * r + m[0][1] * g + m[0][2] * b, 0f, 1f), Mathf.Clamp(m[1][0] * r + m[1][1] * g + m[1][2] * b, 0f, 1f),
            Mathf.Clamp(m[2][0] * r + m[2][1] * g + m[2][2] * b, 0f, 1f)).LinearToSrgb();
    }

    static Vector3 Lab(Color c)
    {
        var l = c.SrgbToLinear();
        float x = (0.4124f * l.R + 0.3576f * l.G + 0.1805f * l.B) / 0.95047f, y = 0.2126f * l.R + 0.7152f * l.G + 0.0722f * l.B, z = (0.0193f * l.R + 0.1192f * l.G + 0.9505f * l.B) / 1.08883f;
        static float F(float t) => t > 0.008856f ? Mathf.Pow(t, 1f / 3f) : 7.787f * t + 16f / 116f;
        return new Vector3(116f * F(y) - 16f, 500f * (F(x) - F(y)), 200f * (F(y) - F(z)));
    }

    public static float Delta(Color a, Color b, int mode = 0) => Lab(Simulate(a, mode)).DistanceTo(Lab(Simulate(b, mode)));

    /// <summary>Every pair under every set, worst first: (set, pair, delta E). The set in force is used to build each pair.</summary>
    public static List<(int Mode, string Name, float Delta)> Audit()
    {
        var keep = ModeOverride; int keepAccess = AccessOptions.ColourMode; var list = new List<(int, string, float)>();
        try
        {
            for (int m = 0; m < 4; m++)
            {
                ModeOverride = m; AccessOptions.ColourMode = m;   // foe marks read the setting itself
                foreach (var (n, a, b) in Pairs()) list.Add((m, n, Delta(a, b, m)));
                foreach (var (n, a, b) in PowerPairs()) list.Add((m, n, Delta(a, b, m)));
            }
        }
        finally { ModeOverride = keep; AccessOptions.ColourMode = keepAccess; }
        list.Sort((x, y) => x.Item3.CompareTo(y.Item3));
        return list;
    }
}

/// <summary>Readability pass (12/04): what shows and sounds each world reaction. Every ElementEventKind has a sound
/// (ElementAudio.Ids) and a visual: a one-shot effect (VfxDirector) or a state the world draws (ElementView, Breakable).</summary>
public static class ElementReadability
{
    public static readonly Dictionary<ElementEventKind, string> Visual = new()
    {
        [ElementEventKind.Ignite] = "state: flames (ElementView)", [ElementEventKind.BurnOut] = "state: ash ground (ElementView)",
        [ElementEventKind.Douse] = "state: wet ground darkens, flames gone (ElementView)", [ElementEventKind.Steam] = "state: steam quads (ElementView); fx_steam on a body",
        [ElementEventKind.Freeze] = "state: ice sheet (ElementView)", [ElementEventKind.Thaw] = "state: ice gone, wet (ElementView)",
        [ElementEventKind.Shatter] = "fx_ice_shatter", [ElementEventKind.Electrify] = "state: arcs on live cells (ElementView); fx_volt_arc on a body",
        [ElementEventKind.Condense] = "state: wet ground (ElementView)", [ElementEventKind.Regrow] = "state: grass returns (ElementView)",
        [ElementEventKind.Fan] = "state: flames spread (ElementView)", [ElementEventKind.StructureIgnite] = "state: burn tint and flames (Breakable, ElementView)",
        [ElementEventKind.StructureBreak] = "ds_* stage by material", [ElementEventKind.Detonate] = "fx_crystal_blow + fx_ice_shatter",
        [ElementEventKind.GlyphGlow] = "state: glyph glow (Breakable)", [ElementEventKind.Brittle] = "state: brittle tint (Breakable)",
        [ElementEventKind.Overcharge] = "state: overcharge glow (Breakable)", [ElementEventKind.Cleanse] = "state: sludge to mud (ElementView)",
        [ElementEventKind.Fizzle] = "small puff by power (FizzleFx)", [ElementEventKind.Ember] = "fx_embers",
        [ElementEventKind.Crush] = "ds_stone_break", [ElementEventKind.Hum] = "fx_volt_arc in violet + violet cell sparks",
    };

    /// <summary>A Fizzle shows and sounds only when a body cast it (a player, a companion, a foe). The world's own steady
    /// stimuli (a labyrinth lamp warming its hook, a fire pot) fizzle every tick and must stay quiet.</summary>
    public static bool Shows(ElementEvent e) => e.Kind != ElementEventKind.Fizzle
        || e.Source is CharacterBody3D || e.Source != null && Remiris.Systems.GrammarNotebook.ByPlayer(e.Source);

    /// <summary>The small puff a power leaves where it did nothing.</summary>
    public static string FizzleFx(Stimulus? s) => s switch
    {
        Stimulus.Heat => "fx_smoke_fire", Stimulus.Cold => "fx_frost_rim", Stimulus.Wet => "fx_steam", Stimulus.Shock => "fx_volt_arc",
        Stimulus.Light => "fx_dawn_mote", Stimulus.Pull => "fx_draw_pull", Stimulus.Dark => "fx_ash_fall", Stimulus.Force or Stimulus.Sound => "fx_thrum_ring",
        _ => "fx_smoke_fire",
    };
}
