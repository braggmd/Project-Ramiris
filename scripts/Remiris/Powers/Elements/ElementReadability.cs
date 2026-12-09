using System.Collections.Generic;
using Godot;

namespace Remiris.World;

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
