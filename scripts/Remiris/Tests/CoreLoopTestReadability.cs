using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.World;
using Remiris.Vfx;

namespace Remiris.Tests;

/// <summary>v9 world chemistry readability pass (OPTION, 12/04): every reaction has a sound and a visual, and the
/// element colours that carry a rule hold apart under the four colour sets (Powers/Elements/ElementPalette.cs). Tag chem.</summary>
public partial class CoreLoopTest
{
    async Task ReadabilityTests()
    {
        var au = ElementAudio.Instance; var vfx = Remiris.Vfx.VfxDirector.Instance;
        var kinds = Enum.GetValues<ElementEventKind>();
        var noSound = kinds.Where(k => !ElementAudio.Ids.ContainsKey(k) || !Remiris.Audio.AudioCatalog.Tones.ContainsKey(ElementAudio.Ids[k])).ToList();
        var noVisual = kinds.Where(k => !ElementReadability.Visual.ContainsKey(k)).ToList();
        // the one-shot reactions really play: a sound each and an effect each, far from anything else
        int heard = 0, seen = 0;
        string quiet = "";
        var oneShots = new[] { ElementEventKind.Fizzle, ElementEventKind.Ember, ElementEventKind.Crush, ElementEventKind.Hum, ElementEventKind.Shatter, ElementEventKind.Detonate };
        for (int i = 0; i < oneShots.Length; i++)
        {
            au?.Advance(1f);
            int a0 = au?.Played ?? 0, v0 = vfx?.Played ?? 0;
            var at = new Vector3(9000f + i * 30f, 0f, 9000f);
            ElementWorld.Emit(new ElementEvent(oneShots[i], at, 1, oneShots[i] == ElementEventKind.Fizzle ? P : null, null, oneShots[i] == ElementEventKind.Fizzle ? Stimulus.Heat : null));
            bool s = (au?.Played ?? 0) > a0, v = (vfx?.Played ?? 0) > v0;
            if (s) heard++; if (v) seen++;
            if (!s || !v) quiet += $"{oneShots[i]}(s={s},v={v}) ";
        }
        // the world's own steady stimuli (a lamp warming its hook every tick) fizzle quietly
        au?.Advance(1f);
        int qa = au?.Played ?? 0, qv = vfx?.Played ?? 0;
        ElementWorld.Emit(new ElementEvent(ElementEventKind.Fizzle, new Vector3(9400f, 0f, 9000f), 0, null, null, Stimulus.Heat));
        bool ambientQuiet = (au?.Played ?? 0) == qa && (vfx?.Played ?? 0) == qv;
        bool fizzles = Enum.GetValues<Stimulus>().All(st => VfxSpec.Get(ElementReadability.FizzleFx(st)) != null);
        Check(noSound.Count == 0 && noVisual.Count == 0 && heard == oneShots.Length && seen == oneShots.Length && fizzles && ambientQuiet,
            "element readability every world reaction has a sound and a visual; a power that does nothing still puffs and pfft's, so it never reads as a missed button (the world's own steady fizzles stay quiet)",
            $"noSound={string.Join(",", noSound)} noVisual={string.Join(",", noVisual)} heard={heard} seen={seen} quiet={quiet} fizzleFx={fizzles} ambientQuiet={ambientQuiet}", "chem");

        // colours: every pair that carries a rule reads apart under off, protanopia, deuteranopia and tritanopia
        var audit = ElementPalette.Audit();
        var weak = audit.Where(x => x.Delta < ElementPalette.MinDelta).ToList();
        string Worst() => string.Join("; ", audit.Take(4).Select(x => $"{ElementPalette_Name(x.Mode)} {x.Name} {x.Delta:0.0}"));
        float waterOff = ElementPalette.Delta(Stimuli.VoltTint(0.5f), new Color(0.25f, 0.62f, 0.95f));
        Check(weak.Count == 0 && waterOff > 20f,
            "element readability the colours that carry a rule (live water, ice, arc levels, fire heat, fire on grass, grass vs brush, foe marks, the seven powers) read apart in every colour set, and live water no longer matches clear water",
            $"weak={weak.Count} worst={Worst()} liveWater={waterOff:0.0}", "chem");

        // the filter reaches the ground, foe marks and the powers: brush and the stunned mark change with it, the powers'
        // colours already hold apart, and the ground redraws when the setting changes
        int modeWas = Remiris.Core.AccessOptions.ColourMode;
        try
        {
            Remiris.Core.AccessOptions.ColourMode = 0;
            Color brush0 = ElementPalette.Brush, stun0 = Remiris.Shared.PolarityVisuals.Status("stunned");
            ElementWorld.Grid.DirtyAll = false;
            Remiris.Core.AccessOptions.ColourMode = 2; Remiris.Core.AccessOptions.NotifyChanged();
            bool redraw = ElementWorld.Grid.DirtyAll;
            bool shifted = ElementPalette.Brush != brush0 && Remiris.Shared.PolarityVisuals.Status("stunned") != stun0;
            Remiris.Core.AccessOptions.ColourMode = 3;
            bool trit = Remiris.Shared.PolarityVisuals.Status("stunned") != stun0 && ElementPalette.Brush == brush0;
            bool powers = audit.Where(x => x.Name.EndsWith(" power") || x.Name.EndsWith(" HUD")).All(x => x.Delta >= ElementPalette.MinDelta);
            bool marks = audit.Where(x => x.Name.EndsWith(" mark")).All(x => x.Delta >= ElementPalette.MinDelta);
            Check(redraw && shifted && trit && powers && marks,
                "element readability the colour filter reaches the ground (dry brush paler than grass), foe marks (stunned, steam, shrouded shift where they collapse) and the seven powers' world and HUD colours, which ward shields and icons wear; the ground redraws on a change",
                $"redraw={redraw} shifted={shifted} trit={trit} powers={powers} marks={marks}", "chem");
        }
        finally
        {
            Remiris.Core.AccessOptions.ColourMode = modeWas; Remiris.Core.AccessOptions.NotifyChanged();
        }
        await Frames(1);
    }

    static string ElementPalette_Name(int m) => Remiris.Core.AccessOptions.ColourModes[m];
}
