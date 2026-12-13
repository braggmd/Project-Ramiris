using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Characters;
using Remiris.Core;
using Remiris.Field;
using Remiris.Shared;

namespace Remiris.Tests;

/// <summary>12/13 power flair pass: hand circles in the world, wind-up, peak flash, fade, trails. Tag: flair.</summary>
public partial class CoreLoopTest
{
    async Task FlairTests()
    {
        var c = P.Caster;
        var rig = P.Rig;
        bool unlimited = DebugSettings.UnlimitedPowers;
        DebugSettings.UnlimitedPowers = true;
        int aimWas = CombatAssists.PowerAim;
        CombatAssists.PowerAim = 0;
        var fociWere = new Dictionary<string, string>();
        foreach (Polarity pw in System.Enum.GetValues(typeof(Polarity)))
        {
            string pid = Remiris.Systems.Foci.PowerOf(pw);
            if (!Remiris.Systems.Foci.KnownPower(pid) || fociWere.ContainsKey(pid)) continue;
            fociWere[pid] = Remiris.Systems.Foci.Equipped(pid)?.Id ?? "";
            Remiris.Systems.Foci.Equip(pid, "");
        }
        ReleaseAll();
        P.Inventory.Unequip(Remiris.Inventory.EquipSlot.LeftHand); P.Inventory.Unequip(Remiris.Inventory.EquipSlot.RightHand);
        var origin = new Vector3(-60f, 0.05f, 60f);
        await AimFrom(origin, origin + new Vector3(0f, 0.6f, -14f));
        var all = System.Enum.GetValues<Polarity>();

        // ---- 1. every power has its own circle: a motif, a picture that is not empty, and no two pictures alike
        var sums = new List<long>(); bool texOk = true;
        foreach (var p in all)
        {
            var img = PowerFlair.SigilTexture(p).GetImage();
            long sum = 0; int litPx = 0;
            for (int y = 0; y < img.GetHeight(); y += 2)
                for (int x = 0; x < img.GetWidth(); x += 2)
                {
                    float a = img.GetPixel(x, y).A;
                    if (a > 0.5f) litPx++;
                    sum = sum * 31 + (long)(a * 255f);
                }
            texOk &= litPx > 200 && PowerFlair.Motif.ContainsKey(p);
            sums.Add(sum);
        }
        var dark = PowerFlair.SigilTexture(Polarity.Luminous, dark: true);
        Check(texOk && sums.Distinct().Count() == all.Length && PowerFlair.Motif.Values.Distinct().Count() == all.Length && dark != null,
            "flair every power has its own hand circle (its own motif and picture), plus a dark Shadow circle",
            $"ok={texOk} distinct pictures={sums.Distinct().Count()}/{all.Length} motifs={PowerFlair.Motif.Values.Distinct().Count()}", "flair");

        // ---- 2. wind-up: charging Pyre opens a circle at the casting hand, facing the aim; it grows with the charge
        c.AbortCast(); P.Energy.DebugRefill();
        c.Assign(Polarity.Thermal, Hand.Right, true); await Frames(3);
        int built0 = PowerFlair.SigilsBuilt;
        Input.ActionPress(InputActions.HandRight);
        HandSigil sg = null;
        for (int n = 0; n < 120 && (sg = rig.SigilRight) == null; n++) await Frame();
        await Frames(4);
        float shownEarly = sg?.Shown ?? 0f, scaleEarly = sg?.GlobalBasis.Scale.X ?? 0f;
        await Frames(30);
        float scaleLate = sg != null && IsInstanceValid(sg) ? sg.GlobalBasis.Scale.X : 0f;
        var cam = GetViewport().GetCamera3D();
        float facingDot = sg != null && cam != null ? sg.Facing.Dot(-cam.GlobalBasis.Z) : 1f;
        float fromHand = sg != null && rig.HandR != null ? sg.GlobalPosition.DistanceTo(rig.HandR.GlobalPosition) : 99f;
        bool winding = sg != null && sg.GetNodeOrNull<GpuParticles3D>("WindUp") is { Emitting: true };
        Check(sg != null && sg.Power == Polarity.Thermal && rig.SigilLeft == null && PowerFlair.SigilsBuilt > built0 && shownEarly > 0.3f
              && scaleLate > scaleEarly && fromHand < 0.7f && facingDot > 0.95f && winding,
            "flair charging a power opens that power's circle at the casting hand, facing the aim, with wind-up particles flowing in, and it grows with the charge",
            $"sigil={sg?.Power} left={rig.SigilLeft != null} shown={shownEarly:0.00} scale {scaleEarly:0.000}->{scaleLate:0.000} fromHand={fromHand:0.00} m facing={facingDot:0.00} windUp={winding}", "flair");

        // ---- 3. peak: the cast fires, the circle blows out with a flash and light; the shot carries a fire trail
        int flashes0 = PowerFlair.FlashesPlayed, trails0 = PowerFlair.TrailsBuilt, left0 = PowerFlair.TrailsLeft, casts0 = c.CastsFired;
        Input.ActionRelease(InputActions.HandRight);
        PyreShot shot = null; FxPulse flash = null;
        for (int n = 0; n < 20 && (shot == null || flash == null); n++)
        {
            await Frame();
            shot ??= GetTree().GetNodesInGroup("remiris_cast").OfType<PyreShot>().FirstOrDefault(s => !s.VisualOnly || s.Velocity.LengthSquared() > 1f);
            flash ??= FindFx(GetTree().Root, "FlairRelease_Thermal");
        }
        bool trailed = shot != null && IsInstanceValid(shot) && shot.GetChildren().Any(ch => ch.Name.ToString().StartsWith("FlairTrail_Thermal"));
        bool lit = flash != null && flash.FadeLight != null;
        bool gone = sg == null || !IsInstanceValid(sg) || sg.IsQueuedForDeletion();
        await Frames(90);
        Check(c.CastsFired > casts0 && PowerFlair.FlashesPlayed > flashes0 && PowerFlair.LastFlash == Polarity.Thermal && PowerFlair.LastFlashParts >= 4 && lit
              && trailed && PowerFlair.TrailsBuilt > trails0 && PowerFlair.TrailsLeft > left0 && gone && rig.SigilRight == null,
            "flair the cast fires: the hand circle blows out with a light flash (the peak), the fireball streams a fire trail, and the trail is left to fade when it lands",
            $"cast={c.CastsFired - casts0} flashes={PowerFlair.FlashesPlayed - flashes0} last={PowerFlair.LastFlash} parts={PowerFlair.LastFlashParts} light={lit} trail={trailed} left={PowerFlair.TrailsLeft - left0} circleGone={gone}", "flair");

        // ---- 4. fade: a charge let go without a cast fades out; it never pops
        c.AbortCast(); ReleaseAll(); P.Energy.DebugRefill();
        c.Assign(Polarity.Kinetic, Hand.Right, true); await Frames(3);
        Input.ActionPress(InputActions.HandRight);
        HandSigil frost = null;
        for (int n = 0; n < 120 && (frost = rig.SigilRight) == null; n++) await Frame();
        await Frames(20);
        bool mist = frost?.GetNodeOrNull<GpuParticles3D>("FallingMist") != null;
        c.AbortCast(); ReleaseAll();   // let go without a cast
        await Frames(2);
        bool fading = frost != null && IsInstanceValid(frost) && frost.Fading;
        await Frames(Mathf.CeilToInt(Constants.FlairSigilFade * 60f * 0.5f));
        float mid = frost != null && IsInstanceValid(frost) ? frost.Shown : -1f;
        await Frames(Mathf.CeilToInt((Constants.FlairSigilFade + 0.8f) * 60f));
        bool freed = frost == null || !IsInstanceValid(frost);
        Check(frost != null && frost.Power == Polarity.Kinetic && mist && fading && mid > 0.05f && mid < 0.95f && freed,
            "flair Hoarfrost's circle drips falling cold mist while it charges, and a charge let go fades the circle out instead of popping it",
            $"sigil={frost?.Power} mist={mist} fading={fading} halfway shown={mid:0.00} freed={freed}", "flair");

        // ---- 5. Hoarfrost throws a spinning shard of ice with a glitter trail, not a glowing ball
        c.AbortCast(); ReleaseAll(); P.Energy.DebugRefill();
        c.Assign(Polarity.Kinetic, Hand.Right, true); await Frames(3);
        Input.ActionPress(InputActions.HandRight); await Frames(25);
        Input.ActionRelease(InputActions.HandRight);
        PyreShot shard = null;
        for (int n = 0; n < 20 && shard == null; n++) { await Frame(); shard = GetTree().GetNodesInGroup("remiris_cast").OfType<PyreShot>().FirstOrDefault(s => s.Cold); }
        bool isShard = shard != null && shard.GetNodeOrNull("Shard") != null && shard.GetChildren().Any(ch => ch.Name.ToString().StartsWith("FlairTrail_Kinetic"));
        Basis b0 = shard != null && shard.GetNodeOrNull<Node3D>("Shard") is { } sn0 ? sn0.Basis : Basis.Identity;
        await Frames(3);
        Basis b1 = shard != null && IsInstanceValid(shard) && shard.GetNodeOrNull<Node3D>("Shard") is { } sn1 ? sn1.Basis : b0;
        bool spins = !b0.IsEqualApprox(b1);
        await Frames(60);
        Check(isShard && spins && PowerFlair.LastFlash == Polarity.Kinetic,
            "flair Hoarfrost throws a spinning ice shard with a glitter and mist trail, after its own circle's flash",
            $"shard={isShard} spins={spins} lastFlash={PowerFlair.LastFlash}", "flair");

        // ---- 6. every power (and Shadow) has a peak and a trail, and particle counts follow the Deck budget
        var w = GetTree().CurrentScene ?? _main;
        bool allOk = true; var parts = new List<string>();
        foreach (var p in all)
        {
            var fx = PowerFlair.Release(w, P.GlobalPosition + Vector3.Up * 1.2f, Vector3.Forward, p, 1f);
            var tr = PowerFlair.Trail(p, 0.3f);
            allOk &= fx != null && PowerFlair.LastFlashParts >= 3 && tr.GetChildCount() >= 1;
            parts.Add($"{p}={PowerFlair.LastFlashParts}/{tr.GetChildCount()}");
            fx?.QueueFree(); tr.Free();
            var s = HandSigil.Create(p);
            allOk &= s.GetNodeOrNull<GpuParticles3D>("WindUp") != null;
            s.Free();
        }
        var shadow = PowerFlair.Release(w, P.GlobalPosition + Vector3.Up * 1.2f, Vector3.Forward, Polarity.Luminous, 1f, dark: true);
        allOk &= shadow != null && shadow.FadeLight == null;   // Shadow throws no light
        shadow?.QueueFree();
        bool deckWas = Remiris.Vfx.VfxDirector.Deck;
        Remiris.Vfx.VfxDirector.Deck = true;
        int deck = PowerFlair.N(20);
        Remiris.Vfx.VfxDirector.Deck = deckWas;
        Check(allOk && deck == 10,
            "flair every power has a wind-up, a peak flash and a trail; Shadow's peak darkens instead of lighting; a Steam Deck gets half the particles",
            $"{string.Join(" ", parts)} deck N(20)={deck}", "flair");

        c.AbortCast(); ReleaseAll();
        foreach (var kv in fociWere) Remiris.Systems.Foci.Equip(kv.Key, kv.Value);
        CombatAssists.PowerAim = aimWas;
        DebugSettings.UnlimitedPowers = unlimited;
    }

    static FxPulse FindFx(Node root, string name)
    {
        foreach (var n in root.FindChildren(name + "*", "", true, false))
            if (n is FxPulse fx && !fx.IsQueuedForDeletion()) return fx;
        return null;
    }
}
