using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Field;
using Remiris.Shared;
using Remiris.Core;
using Remiris.UI;

namespace Remiris.Tests;

public partial class CoreLoopTest
{
    async Task V61Tests()
    {
        // ---- slot order + option-A layout
        string order = string.Join(",", Elements.WheelOrder.Select(Elements.Name));
        bool orderOk = order == "Hoarfrost,Pyre,Dawnlight,Volt,Thrum,Draw,Aqua" && PolarityPicker.N == 7;
        Vector2 D(Polarity p) => PolarityPicker.DirectionOf(Elements.WheelIndex(p));
        bool layout = D(Polarity.Aqua).Y > 0.99f                                   // Aqua alone at the bottom
                      && D(Polarity.Luminous).Y < -0.6f && D(Polarity.Electrostatic).Y < -0.6f && D(Polarity.Luminous).X < 0 && D(Polarity.Electrostatic).X > 0   // Radiant on top
                      && D(Polarity.Thermal).X < -0.9f && D(Polarity.Kinetic).X < 0 && D(Polarity.Kinetic).Y > 0               // Thermal on the left
                      && D(Polarity.Resonant).X > 0.9f && D(Polarity.Gravitational).X > 0 && D(Polarity.Gravitational).Y > 0;   // Gravitic on the right
        bool cw = Enumerable.Range(0, 7).All(i => Mathf.IsEqualApprox(Mathf.PosMod(PolarityPicker.SlotAngle((i + 1) % 7) - PolarityPicker.SlotAngle(i), Mathf.Tau), Mathf.Tau / 7f, 1e-3f));
        bool round = Enumerable.Range(0, 7).All(i => PolarityPicker.IndexFromVector(PolarityPicker.DirectionOf(i) * 100f) == i && PolarityPicker.ElementAt(i) == Elements.WheelOrder[i]);
        Check(orderOk && layout && cw && round,
            "v6.1 Wheel option A (Framer): Radiant on top, Thermal left, Gravitic right, Aqua alone at the bottom; clockwise slots 1 Hoarfrost, 2 Pyre, 3 Dawnlight, 4 Volt, 5 Thrum, 6 Draw, 7 Aqua",
            $"order={order} layout={layout} clockwise={cw} pointer round trip={round}", "hud");

        // ---- power hotkeys 1-7 follow the slot order
        P.LoadDefaultPowerHotkeys();
        bool map = Enumerable.Range(0, 7).All(i => P.Hotkeys[i].Kind == Remiris.Player.PlayerController.HotkeyKind.Power && P.Hotkeys[i].Power == Elements.WheelOrder[i]);
        P.Inventory.Unequip(Remiris.Inventory.EquipSlot.LeftHand); P.Inventory.Unequip(Remiris.Inventory.EquipSlot.RightHand); await Frames(2);
        P.ActivateHotkey(3); await Frames(2);
        bool k3 = P.Caster.SelectedFor(Hand.Left) == Polarity.Luminous || P.Caster.SelectedFor(Hand.Right) == Polarity.Luminous;
        P.ActivateHotkey(7); await Frames(2);
        bool k7 = P.Caster.SelectedFor(Hand.Left) == Polarity.Aqua || P.Caster.SelectedFor(Hand.Right) == Polarity.Aqua;
        P.Inventory.LoadDebugKit(); P.Caster.ResetSets(); await Frames(2);
        Check(map && k3 && k7,
            "v6.1 Power hotkeys 1-7 match the wheel slots (1 Hoarfrost ... 7 Aqua); pressing 3 picks Dawnlight, 7 picks Aqua",
            $"table={map} key3 Dawnlight={k3} key7 Aqua={k7}", "hud");

        // ---- palette (one table: Shared/PolarityVisuals.cs)
        string H(Color c) => "#" + c.ToHtml(false).ToUpperInvariant();
        bool pal = H(PolarityVisuals.Color(Polarity.Kinetic)) == "#EAF4FF" && H(PolarityVisuals.Color(Polarity.Aqua)) == "#245CDC"
                   && H(PolarityVisuals.Color(Polarity.Electrostatic)) == "#C77DFF" && H(PolarityVisuals.Core(Polarity.Electrostatic)) == "#F2E6FF"
                   && H(PolarityVisuals.Fill(Polarity.Gravitational)) == "#2A1A4A" && H(PolarityVisuals.Color(Polarity.Gravitational)) == "#6B4FA8"
                   && H(PolarityVisuals.Color(Polarity.Thermal)) == "#E0442A" && H(PolarityVisuals.Color(Polarity.Luminous)) == "#FFE296" && H(PolarityVisuals.Color(Polarity.Resonant)) == "#3FE0B0"
                   && H(PolarityVisuals.Status("charged")) == "#C77DFF";
        var fx1 = PolarityFx.Arc(_main, new Vector3(0, 1, 30), new Vector3(3, 1, 30), PolarityVisuals.Color(Polarity.Electrostatic)); int voltCore = PolarityFx.LastArcCoreSegments;
        var fx2 = PolarityFx.Arc(_main, new Vector3(0, 1, 30), new Vector3(3, 1, 30), PolarityVisuals.Color(Polarity.Resonant)); int otherCore = PolarityFx.LastArcCoreSegments;
        fx1.QueueFree(); fx2.QueueFree();
        string src = System.IO.File.ReadAllText(ProjectSettings.GlobalizePath("res://scripts/Remiris/Remiris/PolarityCaster.cs")) + System.IO.File.ReadAllText(ProjectSettings.GlobalizePath("res://scripts/Remiris/UI/PolarityPicker.cs"));
        bool noHex = !System.Text.RegularExpressions.Regex.IsMatch(src, "#(2F8FBF|78DCFF|B57CFF|5C48C8|FF7A2E)", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        Check(pal && voltCore > 0 && otherCore == 0 && noHex,
            "v6.1 Palette (Framer final, HUD + VFX from one table): Hoarfrost #EAF4FF, Aqua #245CDC, Volt #C77DFF with a #F2E6FF white-hot core drawn inside its bolts, Draw #2A1A4A fill / #6B4FA8 glow, Pyre #E0442A, Dawnlight #FFE296, Thrum #3FE0B0",
            $"values={pal} volt bolt core segments={voltCore} (other arcs {otherCore}) no stray old hex={noHex}", "hud");

        // ---- art: Framer's wheel layers + Futhark option-A icons, a rim tint per slot; no RemirisScript
        bool art = ResourceLoader.Exists(PolarityPicker.BaseTex) && ResourceLoader.Exists(PolarityPicker.RimTex) && ResourceLoader.Exists(PolarityPicker.WedgeTex)
                   && Elements.WheelOrder.All(p => ResourceLoader.Exists(PolarityPicker.IconPath(p)) && PolarityPicker.IconPath(p).EndsWith("_futhark_128.png"));
        bool rims = Enumerable.Range(0, 7).All(i => PolarityPicker.RimTint(i).A < 0.5f && PolarityPicker.RimTint(i).A > 0f);
        bool noScript = !src.Contains("RemirisScript") && !DirAccess.DirExistsAbsolute("res://textures/v61/remirisscript");
        P.Hud.Picker.Open(Hand.Right); P.Hud.Picker.Point(PolarityPicker.DirectionOf(6)); await Frames(3);
        bool hov = P.Hud.Picker.Hovered == 6 && P.Hud.Picker.DrawnSelected == 6;
        P.Hud.Picker.Close(); await Frames(2);
        Check(art && rims && noScript && hov,
            "v6.1 Power selector uses Framer's wheel parts (base, per-power rim tint, selection wedge) and Elder Futhark option-A icons; no RemirisScript",
            $"art={art} faint rim tints={rims} no RemirisScript={noScript} hover Aqua draws its wedge={hov}", "hud");
    }
}

public partial class CoreLoopTest
{
    async Task V61Combos()
    {
        Remiris.Skills.ComboGlyphs.Reset();
        var G = Remiris.Skills.ComboGlyphs.Defs;
        bool loads = G.Length == 4 && G.All(d => ResourceLoader.Exists(d.GlyphPath) && d.GlyphPath.EndsWith("_420.png") && UiKit.Tex(d.GlyphPath)?.GetWidth() == 420);
        bool src = G.All(d => System.IO.File.Exists(ProjectSettings.GlobalizePath("res://art_source/v61/combos/" + d.Glyph + "_840.png")));
        bool map = PolarityCaster.ReactionFor(Polarity.Thermal, Polarity.Electrostatic).Name == Remiris.Skills.ComboGlyphs.ForPair(Polarity.Electrostatic, Polarity.Thermal)?.Name && Remiris.Skills.ComboGlyphs.ForPair(Polarity.Thermal, Polarity.Electrostatic).Id == "plasma_burst"
                   && PolarityCaster.ReactionFor(Polarity.Electrostatic, Polarity.Gravitational).Name == Remiris.Skills.ComboGlyphs.ForPair(Polarity.Gravitational, Polarity.Electrostatic)?.Name && Remiris.Skills.ComboGlyphs.ForPair(Polarity.Gravitational, Polarity.Electrostatic).Id == "storm_well"
                   && PolarityCaster.ReactionFor(Polarity.Aqua, Polarity.Thermal).Name == Remiris.Skills.ComboGlyphs.ForPair(Polarity.Aqua, Polarity.Thermal)?.Name && Remiris.Skills.ComboGlyphs.ForPair(Polarity.Thermal, Polarity.Aqua).Id == "steam_veil"
                   && Remiris.Skills.ComboGlyphs.ForName("Cutting Rush") is { Kind: Remiris.Skills.ComboKind.SkillCombo } cr && cr.Parts.SequenceEqual(new[] { "Slash", "Flash Step" });
        bool locked = !Remiris.Skills.ComboGlyphs.IsUnlocked(Remiris.Skills.ComboGlyphs.ForName("Cutting Rush"));
        Remiris.Debugging.Dbg.SetState("combo.unlock", "cutting_rush");
        bool unlocked = Remiris.Skills.ComboGlyphs.IsUnlocked(Remiris.Skills.ComboGlyphs.ForName("Cutting Rush"));
        Check(loads && src && map && locked && unlocked,
            "v6.1 Combo glyphs (Framer sample v1, placeholders): Cutting Rush (Slash + Flash Step, placeholder skill combo, debug unlock), Plasma burst (Pyre + Volt), Storm well (Volt + Draw), Steam Veil (Aqua + Pyre sync); 420 px in game, 840 px kept as source",
            $"420 px load={loads} 840 source={src} mapping={map} cutting rush locked -> debug unlock={locked}->{unlocked}", "skills");

        // Live Pyre + Volt is Pending and must not pop the Plasma burst glyph. The Skills page still lists the historical art.
        DebugSettings.UnlimitedPowers = true;
        P.Inventory.Unequip(Remiris.Inventory.EquipSlot.LeftHand); P.Inventory.Unequip(Remiris.Inventory.EquipSlot.RightHand); await Frames(2);
        P.Caster.SetHands(Polarity.Thermal, Polarity.Electrostatic);
        await Place(new Vector3(0f, 0.05f, 30f), 0f, 8); P.AimAt(new Vector3(0f, 0.5f, 20f)); await Frames(2);
        Remiris.Skills.ComboGlyphs.Reset();
        Input.ActionPress(InputActions.HandLeft); Input.ActionPress(InputActions.HandRight); await Frames(40);
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(Mathf.CeilToInt(Constants.CastTapWindow * 60f) + 6);
        var last = Remiris.Skills.ComboGlyphs.LastFired;
        bool noPlasma = P.Caster.LastComboName == "Magnetic control" && P.Caster.LastSyncHeldPower == Polarity.Electrostatic
                        && last?.Id != "plasma_burst" && !P.Hud.ReactionPopup.Visible
                        && !Remiris.Skills.ComboGlyphs.Log.Any(l => l.StartsWith("Plasma burst"));
        Input.ActionRelease(InputActions.HandRight);
        await Frames(4);
        DebugSettings.UnlimitedPowers = false; P.Inventory.LoadDebugKit(); P.Caster.ResetSets(); await Frames(20);
        P.PauseUi.Open(); await Frames(2); P.PauseUi.SkillsButton.EmitSignal(BaseButton.SignalName.Pressed); await Frames(3);
        var page = P.PauseUi.SkillsUi;
        bool shown = G.All(d => page.ComboIcons[d.Id].Texture?.ResourcePath == d.GlyphPath) && page.ComboNames["cutting_rush"].Text.Contains("placeholder");
        page.Close(); P.PauseUi.Close(); await Frames(2);
        bool hidden = !P.Hud.ReactionPopup.Visible;
        Remiris.Skills.ComboGlyphs.Reset();
        Check(noPlasma && shown && hidden,
            "v7.3 A live Pyre + Volt dual fires the provisional Volt arc and does not pop the Plasma burst glyph. The historical glyphs stay on the Skills page",
            $"pending={noPlasma} last={last?.Name} skills page row={shown} popup hidden={hidden}", "skills");
    }
}
