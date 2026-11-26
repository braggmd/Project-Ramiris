using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Field;
using Remiris.Shared;

namespace Remiris.Tests;

public partial class CoreLoopTest
{
    async Task V75CastRead()
    {
        if (P.Embodied.Active) P.EndEmbodied();
        if (P.Inventory.LeftHand != null) P.Inventory.Unequip(Remiris.Inventory.EquipSlot.LeftHand);
        if (P.Inventory.RightHand != null) P.Inventory.Unequip(Remiris.Inventory.EquipSlot.RightHand);
        P.Caster.AbortCast();
        ReleaseAll();
        P.Caster.SetHands(Polarity.Thermal, Polarity.Electrostatic);
        P.Energy.DebugRefill();
        DebugSettings.UnlimitedPowers = true;
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        for (int i = 0; i < 40 && P.Caster.SealOf(Hand.Left).StarTrace < 0.35f; i++) await Frames(1);
        var overlay = P.Caster.GetNodeOrNull("HandDialOverlay");
        float fade = P.Caster.ChargeSeal.ShaderFade;
        float bare = PolarityCaster.GroundReadability(Mathf.Max(P.Caster.SealOf(Hand.Left).StarTrace, P.Caster.SealOf(Hand.Right).StarTrace));
        bool volt = PolarityVisuals.Color(Polarity.Electrostatic).IsEqualApprox(new Color("#C77DFF"));
        bool dial = overlay != null && P.Caster.SealOf(Hand.Left).Visible && P.Caster.SealOf(Hand.Right).Visible
                    && !P.Caster.SealOf(Hand.Left).WorldDrawn && !P.Caster.SealOf(Hand.Right).WorldDrawn
                    && P.Caster.ChargeSeal.WorldDrawn
                    && Mathf.IsEqualApprox(Constants.HandDialRadiusPx, 76f)
                    && Mathf.IsEqualApprox(Constants.HandDialOffsetPx, 161f)
                    && Mathf.IsEqualApprox(Constants.HandDialBackingEdge, 0.70f)
                    && Mathf.IsEqualApprox(Constants.HandDialBodyGapPx, 12f)
                    && P.Caster.ChargeSeal.GlyphsHidden
                    && fade <= bare * Constants.HandDialGroundDim + 0.08f;
        ReleaseAll();
        P.Caster.AbortCast();
        DebugSettings.UnlimitedPowers = false;
        Check(dial && volt,
            "v7.5 S1 Hand dials keep a 76 px radius, dim the ground ring, and Volt stays #C77DFF",
            $"overlay={overlay != null} fade={fade:0.00} bare={bare:0.00} world={P.Caster.SealOf(Hand.Left).WorldDrawn} glyphs={P.Caster.ChargeSeal.GlyphsHidden} volt={volt}", "hud");
    }
}
