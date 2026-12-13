using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Characters;
using Remiris.Core;
using Remiris.Field;
using Remiris.Shared;
using Remiris.Story;
using Remiris.World;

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

        // ---- 7. round 2: Dawnlight's beam is a clean shaft of light that snaps open, then thins and fades
        c.AbortCast(); ReleaseAll(); P.Energy.DebugRefill();
        await AimFrom(origin, origin + new Vector3(0f, 0.6f, -14f));
        c.Assign(Polarity.Luminous, Hand.Right, true); await Frames(3);
        int beams0 = PowerFlair.BeamsBuilt;
        Input.ActionPress(InputActions.HandRight); await Frames(20);
        Input.ActionRelease(InputActions.HandRight);
        BeamFx beam = null; float openMax = 0f, openLate = 1f;
        for (int n = 0; n < 40; n++)
        {
            await Frame();
            beam ??= GetTree().Root.FindChildren("FlairBeam_*", "", true, false).OfType<BeamFx>().FirstOrDefault();
            if (beam != null && IsInstanceValid(beam)) { openMax = Mathf.Max(openMax, beam.Open); if (beam.Age > beam.Life * 0.8f) { openLate = beam.Open; break; } }
        }
        Check(PowerFlair.BeamsBuilt > beams0 && beam != null && openMax > 0.8f && openLate < openMax * 0.6f,
            "flair Dawnlight's beam is a shaft of light from the hand circle that snaps open, then thins and fades",
            $"beams+{PowerFlair.BeamsBuilt - beams0} open max={openMax:0.00} late={openLate:0.00} last={c.LastComboName}", "flair");

        // ---- 8. round 2: Draw's pull is seen (a lens, grit winding in) and ends in an implode-pop
        c.AbortCast(); ReleaseAll(); P.Energy.DebugRefill(); await Frames(30);
        c.Assign(Polarity.Gravitational, Hand.Right, true); await Frames(3);
        int fields0 = PowerFlair.FieldsBuilt, pops0 = PowerFlair.PopsPlayed;
        Input.ActionPress(InputActions.HandRight); await Frames(20);
        Input.ActionRelease(InputActions.HandRight);
        PullFx pull = null;
        for (int n = 0; n < 30 && pull == null; n++) { await Frame(); pull = GetTree().Root.FindChildren("FlairPull", "", true, false).OfType<PullFx>().FirstOrDefault(); }
        bool grit = pull != null && pull.GetNodeOrNull<GpuParticles3D>("Grit") is { Emitting: true };
        float life = pull?.Life ?? 0f;
        for (int n = 0; n < Mathf.CeilToInt((life + 0.5f) * 60f) && PowerFlair.PopsPlayed == pops0; n++) await Frame();
        Check(PowerFlair.FieldsBuilt > fields0 && pull != null && grit && PowerFlair.PopsPlayed > pops0,
            "flair Draw's pull shows a dark lens with grit winding in from the edge, and implodes with a pop when it ends",
            $"fields+{PowerFlair.FieldsBuilt - fields0} grit={grit} life={life:0.0}s pops+{PowerFlair.PopsPlayed - pops0} name={c.LastComboName}", "flair");

        // ---- 9. round 2: Thrum's push is a wave of pressed air that stays ahead of the caster, with dust thrown off the ground
        var wo = P.GlobalPosition + Vector3.Up;
        FxPulse.DebugHoldK = 0f;
        var wave = PowerFlair.ThrumWave(GetTree().CurrentScene ?? _main, wo, Vector3.Forward, 10f);
        await Frames(2);
        FxPulse.DebugHoldK = 0.95f; await Frames(2);
        var shell = wave?.GetNodeOrNull<Node3D>("Shell");
        float nearEnd = shell != null ? shell.GlobalPosition.DistanceTo(wo) : 0f;
        FxPulse.DebugHoldK = null;
        Check(shell != null && nearEnd > 5f && wave.GetChildren().OfType<GpuParticles3D>().Any(),
            "flair Thrum's push shows as a wave of pressed air travelling ahead of the caster, with dust thrown off the ground",
            $"shell={shell != null} far={nearEnd:0.0} m", "flair");
        wave?.QueueFree();

        // ---- 10. round 2: the world answers: fire catches, frost cracks out, current races over water, flame hisses out
        WorldFlair.Played.Clear();
        bool flairOn = WorldFlair.Instance != null;
        var g = P.GlobalPosition + new Vector3(4f, 0.02f, -6f);
        Remiris.World.ElementWorld.Paint(g, new Vector2(4f, 4f), Remiris.World.Surface.Water);
        Remiris.World.ElementWorld.ApplyStimulusAt(g, Remiris.World.Stimulus.Shock, 1.2f, 1.5f);
        var g2 = g + new Vector3(-8f, 0f, 0f);
        Remiris.World.ElementWorld.Paint(g2, new Vector2(4f, 4f), Remiris.World.Surface.Water);
        Remiris.World.ElementWorld.ApplyStimulusAt(g2, Remiris.World.Stimulus.Cold, 1.4f, 1.5f);
        var g3 = g + new Vector3(0f, 0f, -6f);
        Remiris.World.ElementWorld.Paint(g3, new Vector2(4f, 4f), Remiris.World.Surface.Grass);
        Remiris.World.ElementWorld.ApplyStimulusAt(g3, Remiris.World.Stimulus.Heat, 1.5f, 1.2f);
        Remiris.World.ElementWorld.ApplyStimulusAt(g3, Remiris.World.Stimulus.Wet, 1.5f, 1.2f);
        await Frames(3);
        int Got(Remiris.World.ElementEventKind k) => WorldFlair.Played.TryGetValue(k, out int v) ? v : 0;
        string got = string.Join(" ", WorldFlair.Played.Select(kv => $"{kv.Key}={kv.Value}"));
        bool cracks = GetTree().Root.FindChildren("FlairFrostCrack*", "", true, false).Count > 0;
        Check(flairOn && Got(Remiris.World.ElementEventKind.Electrify) > 0 && Got(Remiris.World.ElementEventKind.Freeze) > 0 && cracks
              && Got(Remiris.World.ElementEventKind.Ignite) > 0 && Got(Remiris.World.ElementEventKind.Douse) > 0,
            "flair the world answers the powers: grass catches with a lick of flame, frost cracks out over water, current races across the pool, and doused flame hisses",
            $"on={flairOn} {got} cracks={cracks}", "flair");
        Remiris.World.ElementWorld.Reset();

        // ---- 11. round 3: embodying any power wraps the body in that power's aura: it opens with an overshoot (the
        // peak), stays within 4 draws, and fades away when the embodiment ends
        var em = P.Embodied;
        float lvWas = EmbodiedRemiris.LevelOverride;
        EmbodiedRemiris.LevelOverride = 0.4f;
        bool allAuras = true; var auraLog = new List<string>();
        foreach (var p in all)
        {
            em.Deactivate(); await Frames(2); P.Energy.DebugRefill();
            bool on = em.TryActivate(P.Energy, p);
            await Frames(12);
            var a = em.Aura;
            bool ok = on && a != null && a.Power == p && !a.Dark && a.Draws is >= 2 and <= 4 && a.Peak > 1.02f && a.GetParent() != null;
            allAuras &= ok;
            auraLog.Add($"{p}:{(ok ? "ok" : $"on={on} aura={a?.Power} draws={a?.Draws} peak={a?.Peak:0.00}")}");
        }
        var lastAura = em.Aura;
        em.Deactivate(); await Frames(2);
        bool auraFading = lastAura != null && IsInstanceValid(lastAura) && lastAura.Fading && em.Aura == null;
        await Frames(45);
        bool auraGone = lastAura == null || !IsInstanceValid(lastAura);
        Check(allAuras && auraFading && auraGone,
            "flair embodying a power wraps the body in that power's aura (embers and flame, ice diamonds, arcs, a water column, rings, orbiting stones, sunburst), opening with a peak and fading when it ends",
            $"{string.Join(" ", auraLog)} auraFading={auraFading} auraGone={auraGone}", "flair");

        // ---- 12. a stronger caster looks stronger: at Brim depth the same powers carry more and bigger parts than at Spill
        var lo = BodyAura.Create(Polarity.Kinetic, 0.4f); var hi = BodyAura.Create(Polarity.Kinetic, 1f);
        var vlo = BodyAura.Create(Polarity.Electrostatic, 0.4f); var vhi = BodyAura.Create(Polarity.Electrostatic, 1f);
        var glo = BodyAura.Create(Polarity.Gravitational, 0.4f); var ghi = BodyAura.Create(Polarity.Gravitational, 1f);
        var tlo = BodyAura.Create(Polarity.Resonant, 0.4f); var thi = BodyAura.Create(Polarity.Resonant, 1f);
        var dlo = BodyAura.Create(Polarity.Luminous, 0.4f); var dhi = BodyAura.Create(Polarity.Luminous, 1f);
        float Ray(BodyAura b) => b.GetNodeOrNull<MeshInstance3D>("Rays")?.Mesh is QuadMesh q ? q.Size.X : 0f;
        bool deepFrost = hi.GetNodeOrNull("Frost") != null && lo.GetNodeOrNull("Frost") == null;
        Check(hi.Diamonds > lo.Diamonds && vhi.Arcs > vlo.Arcs && ghi.Stones > glo.Stones && thi.Rings > tlo.Rings && Ray(dhi) > Ray(dlo) * 1.5f && deepFrost,
            "flair a deeper power has a stronger aura: more ice diamonds and frosted ground, more arcs, more stones, more rings, longer sunburst rays",
            $"diamonds {lo.Diamonds}->{hi.Diamonds} arcs {vlo.Arcs}->{vhi.Arcs} stones {glo.Stones}->{ghi.Stones} rings {tlo.Rings}->{thi.Rings} rays {Ray(dlo):0.0}->{Ray(dhi):0.0} deepFrost={deepFrost}", "flair");
        foreach (var b in new[] { lo, hi, vlo, vhi, glo, ghi, tlo, thi, dlo, dhi }) b.Free();

        // ---- 13. Shadow is Dawnlight's dark twin: after the sacrifice the Dawnlight aura is a pool of dark with winding
        // bands and no light, and the hand circle is the dark one
        Remiris.Core.StoryFlags.Set("power.shadow");
        em.Deactivate(); await Frames(2); P.Energy.DebugRefill();
        em.TryActivate(P.Energy, Polarity.Luminous);
        await Frames(10);
        var sa = em.Aura;
        bool sLight = sa != null && sa.FindChildren("*", "OmniLight3D", true, false).Count == 0;
        bool sParts = sa != null && sa.GetNodeOrNull("Pool") != null && sa.GetNodeOrNull("Bands") != null && sa.GetNodeOrNull("Rays") == null;
        float embLight = P.GetNode<Node3D>("Visual").FindChildren("*", "OmniLight3D", false, false).OfType<OmniLight3D>().Sum(l => l.LightEnergy);
        em.Deactivate(); await Frames(2);
        c.AbortCast(); ReleaseAll(); P.Energy.DebugRefill();
        c.Assign(Polarity.Luminous, Hand.Right, true); await Frames(3);
        Input.ActionPress(InputActions.HandRight);
        HandSigil ss = null;
        for (int n = 0; n < 90 && (ss = rig.SigilRight) == null; n++) await Frame();
        bool sDarkHand = ss != null && ss.Dark;
        Input.ActionRelease(InputActions.HandRight); await Frames(20);
        Remiris.Core.StoryFlags.Clear("power.shadow");
        Check(sa != null && sa.Dark && sParts && sLight && embLight < 0.01f && sDarkHand,
            "flair Shadow is Dawnlight's dark twin on the body: a pool of dark under the feet, dark bands winding round, no light given off, and a dark hand circle",
            $"aura={sa != null} dark={sa?.Dark} parts={sParts} noLight={sLight} bodyLight={embLight:0.00} darkHand={sDarkHand}", "flair");

        // ---- 14. not embodied, a power deepened to Flood spills a faint aura while charged hard; at Spill nothing shows
        c.AbortCast(); ReleaseAll(); P.Energy.DebugRefill(); await Frames(10);
        EmbodiedRemiris.LevelOverride = 0.4f;
        c.Assign(Polarity.Thermal, Hand.Right, true); await Frames(3);
        Input.ActionPress(InputActions.HandRight); await Frames(80);
        bool spillQuiet = em.Aura == null;
        c.AbortCast(); ReleaseAll(); await Frames(30);
        EmbodiedRemiris.LevelOverride = 0.8f;
        Input.ActionPress(InputActions.HandRight); await Frames(80);
        var ov = em.Aura;
        bool floodShows = ov != null && ov.Power == Polarity.Thermal && ov.Strength < 0.75f && ov.Strength > 0.1f;
        c.AbortCast(); ReleaseAll(); await Frames(30);
        bool overGone = em.Aura == null;
        Check(spillQuiet && floodShows && overGone,
            "flair a power deepened to Flood spills a faint aura of itself while charged hard, even unembodied; at Spill the body stays quiet",
            $"spillQuiet={spillQuiet} flood={ov?.Power} strength={ov?.Strength:0.00} after={overGone}", "flair");
        EmbodiedRemiris.LevelOverride = lvWas;

        // ---- 15. round 4: the Aqua bubble is a faint film of water (clear face-on, an edge side-on), not a blue ball in a cage
        em.Deactivate(); await Frames(2); P.Energy.DebugRefill();
        em.TryActivate(P.Energy, Polarity.Aqua);
        await Frames(6);
        var bub = AquaBubble.Live;
        bool film = bub != null && bub.GetNodeOrNull<MeshInstance3D>("Film")?.MaterialOverride is ShaderMaterial;
        float shellA = bub != null && bub.FindChildren("*", "MeshInstance3D", false, false).OfType<MeshInstance3D>()
            .Select(m => m.MaterialOverride as StandardMaterial3D).Where(m => m != null).Select(m => m.AlbedoColor.A).DefaultIfEmpty(1f).Min() is float a0 ? a0 : 1f;
        bool shellUp = bub != null && bub.ShellUp;
        em.Deactivate(); await Frames(3);
        Check(film && shellUp && shellA <= 0.2f,
            "flair the Aqua embodiment bubble reads as a faint film of water over the droplet column, its shield still up",
            $"film={film} shellUp={shellUp} faintest={shellA:0.00}", "flair");

        // ---- 16. foes: the Cult's creatures drip sludge and seep embers; the Binder drips green ichor; people do not
        FoeFlair.DebugAlwaysNear = true;
        var fz = P.GlobalPosition + new Vector3(30f, 0.05f, 30f);
        var thrall = EnemyAI.Spawn(_main, "thrall", fz, 0f);
        var warden = EnemyAI.Spawn(_main, "thrall_warden", fz + new Vector3(3f, 0f, 0f), 0f);
        var hulk = EnemyAI.Spawn(_main, "thrall_hulk", fz + new Vector3(6f, 0f, 0f), 0f);
        var binder = EnemyAI.Spawn(_main, "binder", fz + new Vector3(9f, 0f, 0f), 0f);
        var cultist = EnemyAI.Spawn(_main, "cultist", fz + new Vector3(12f, 0f, 0f), 0f);
        await Frames(6);
        FoeFlair F(EnemyAI e) => e.GetNodeOrNull<FoeFlair>("FoeFlair");
        bool corrupt = F(thrall) is { } ft && ft.GetNodeOrNull("Drip") != null && ft.GetNodeOrNull("Embers") != null
                       && F(warden) != null && F(hulk) != null && F(binder) is { Binder: true } fb && fb.GetNodeOrNull("Drip") != null && F(cultist) == null;
        Check(corrupt,
            "flair the Cult's creatures wear its corruption: sludge drips off thralls, Wardens and Hulks with embers seeping out; the Binder drips green ichor; cultists (people) wear none",
            $"thrall={F(thrall) != null} warden={F(warden) != null} hulk={F(hulk) != null} binder={F(binder)?.Binder} cultist={F(cultist) != null}", "flair");

        // ---- 17. the telegraph: embers build through the wind-up, a glint flares at the striking side just before the hit
        int glints0 = FoeFlair.GlintsPlayed;
        thrall.Target = P;
        thrall.DebugForceWindup();
        float earlyGlint = -1f, maxGlint = 0f, maxEmber = 0f, firstK = -1f;
        for (int n = 0; n < 120; n++)
        {
            await Frame();
            var fl = F(thrall);
            if (fl == null) break;
            if (thrall.TellOn && firstK < 0f) firstK = thrall.TellK;
            if (thrall.TellOn && thrall.TellK < 0.4f) earlyGlint = Mathf.Max(earlyGlint, fl.Glint);
            maxGlint = Mathf.Max(maxGlint, fl.Glint); maxEmber = Mathf.Max(maxEmber, fl.EmberRatio);
            if (!thrall.TellOn && maxGlint > 0f) break;
        }
        Check(earlyGlint <= 0.01f && maxGlint > 0.8f && maxEmber > Remiris.Shared.Constants.FoeFlairEmberIdle + 0.2f && FoeFlair.GlintsPlayed > glints0,
            "flair a foe's blow is telegraphed on its body too: embers build through the wind-up and a glint flares at the striking side just before the hit",
            $"early={earlyGlint:0.00} max={maxGlint:0.00} embers={maxEmber:0.00} glints+{FoeFlair.GlintsPlayed - glints0}", "flair");

        // ---- 18. powering up: a Warden's Rage and an unleashed Hulk burst, pour dark smoke and stand in a ring of embers
        int fury0 = FoeFlair.FuriesPlayed;
        warden.DebugRage();
        hulk.SnapLeash();
        await Frames(8);
        bool wFury = F(warden) is { Fury: true } fw && fw.GetNodeOrNull("FurySmoke") != null && fw.GetNodeOrNull("FuryRing") != null;
        bool hFury = F(hulk) is { Fury: true } fh && fh.GetNodeOrNull("FurySmoke") != null;
        Check(wFury && hFury && FoeFlair.FuriesPlayed >= fury0 + 2,
            "flair a Warden in its Rage and a Hulk off its chain power up visibly: a burst of embers, dark smoke pouring up, a ring of embers at their feet",
            $"warden={wFury} hulk={hFury} furies+{FoeFlair.FuriesPlayed - fury0}", "flair");
        foreach (var e in new[] { thrall, warden, hulk, binder, cultist }) if (IsInstanceValid(e)) e.QueueFree();
        await Frames(2);

        // ---- 19. budget: only the foes nearest the camera wear the flair
        FoeFlair.DebugAlwaysNear = false;
        var crowd = new List<EnemyAI>();
        var cam0 = GetViewport().GetCamera3D();
        var cz = (cam0?.GlobalPosition ?? P.GlobalPosition) + new Vector3(0f, 0f, 0f);
        for (int i = 0; i < 12; i++) crowd.Add(EnemyAI.Spawn(_main, "thrall", new Vector3(cz.X + 4f + i * 1.2f, P.GlobalPosition.Y + 0.05f, cz.Z + 3f), 0f));
        foreach (var e in crowd) e.SetDormant(false);
        await Frames(40);
        int shown = crowd.Count(e => F(e) is { Shown: true });
        int worn = crowd.Count(e => F(e) != null);
        foreach (var e in crowd) e.QueueFree();
        Check(worn == 12 && shown <= Remiris.Shared.Constants.FoeFlairMax && shown >= Remiris.Shared.Constants.FoeFlairMax - 1,
            "flair foe flair keeps to its budget: in a crowd of twelve only the eight nearest the camera wear it",
            $"worn={worn} shown={shown}", "flair");
        await Frames(2);

        // ---- 20. weather: rain splashes, a near bolt forks and scorches, wind drifts grit and streaks, mist lies low, snow by kind
        {
            bool wxActive = Weather.Active; var wxForced = Weather.Forced; var wxZone = Weather.ForcedZone; var wxLead = Weather.Lead;
            Weather.Active = true; Weather.Lead = P; Weather.ForcedZone = ClimateZone.Heartland;
            var sky = SkyDriver.Attach(_main, P);
            await Frames(2);
            var wf = sky.Flair;
            async Task Wx(WeatherKind k, Vector2 wind) { Weather.Forced = k; Weather.Tick(0.01f); ElementWorld.Grid.Wind = wind; await Frames(4); }
            await Wx(WeatherKind.Rain, Vector2.Zero);
            bool rainSplash = wf != null && wf.Splashing && !wf.Misting;
            await Wx(WeatherKind.Clear, Vector2.Zero);
            bool clearQuiet = wf != null && !wf.Splashing && !wf.Drifting && !wf.Streaking && !wf.Misting;
            await Wx(WeatherKind.Storm, new Vector2(1f, 0.2f));
            int bolts0 = LightningBolt.Bolts;
            LightningBolt.DebugHold = 0.05f;
            Weather.RaiseLightning(P.GlobalPosition + new Vector3(12f, 0f, 4f));
            await Frames(2);
            var bolt = LightningBolt.Last;
            bool near = bolt != null && IsInstanceValid(bolt) && !bolt.Far && bolt.Branches >= 3 && bolt.GetNodeOrNull("Scorch") != null;
            bool stormDrift = wf.Splashing && wf.Drifting;
            Check(rainSplash && clearQuiet && near && stormDrift && LightningBolt.Bolts > bolts0,
                "flair weather: rain splashes on the ground, a lightning strike is a forked bolt from the cloud that scorches where it lands, and clear weather shows none of it",
                $"rain={rainSplash} clear={clearQuiet} near={near} branches={bolt?.Branches} storm drift={stormDrift}", "flair");
            LightningBolt.DebugHold = -1f;

            await Wx(WeatherKind.Gale, new Vector2(1.3f, 0f));
            bool gale = wf.Drifting && wf.Streaking && !wf.Splashing;
            await Wx(WeatherKind.Mist, Vector2.Zero);
            bool misty = wf.Misting && !wf.Streaking;
            Check(gale && misty, "flair weather: a gale blows grit and leaves and streaks of wind across the view, mist lies low on the ground",
                $"gale={gale} mist={misty}", "flair");

            var looks = new List<string>();
            foreach (var k in new[] { WeatherKind.Flurry, WeatherKind.Snow, WeatherKind.HeavySnow, WeatherKind.Blizzard, WeatherKind.Sleet })
            {
                Weather.ForcedZone = ClimateZone.IceRange;
                await Wx(k, k == WeatherKind.Blizzard ? new Vector2(1.3f, 0f) : Vector2.Zero);
                looks.Add($"{wf.SnowLook}:{sky.SnowEmitter?.Amount}");
            }
            bool snowKinds = looks.Select(s => s.Split(':')[0]).SequenceEqual(new[] { "flurry", "snow", "heavy", "blizzard", "sleet" })
                && int.Parse(looks[0].Split(':')[1]) < int.Parse(looks[2].Split(':')[1]);
            Check(snowKinds, "flair weather: each snow kind looks its own (a few big flakes in a flurry, thick heavy snow, a fast blizzard, grey sleet)",
                string.Join(" ", looks), "flair");

            // wind carries fire: flame and smoke particles lean downwind
            var vfx = Remiris.Vfx.VfxDirector.Instance;
            bool lean = false; string leanInfo = "no director";
            if (vfx != null)
            {
                var fp = vfx.Play("fx_fire_s", P.GlobalPosition + new Vector3(3f, 0f, 0f));
                int n = vfx.Lean(new Vector2(1.2f, 0f));
                var gv = (fp?.ProcessMaterial as ParticleProcessMaterial)?.Gravity ?? Vector3.Zero;
                lean = n > 0 && gv.X > 1f;
                leanInfo = $"pools leaned={n} gravity={gv}";
                vfx.Lean(Vector2.Zero);
            }
            Check(lean, "flair weather: wind carries fire, flames and smoke lean downwind", leanInfo, "flair");

            sky.QueueFree();
            Weather.Active = wxActive; Weather.Forced = wxForced; Weather.ForcedZone = wxZone; Weather.Lead = wxLead;
            Weather.Tick(0.01f);   // clears WeatherHooks.Raining, which would damp every fire after this
            ElementWorld.Reset();
            await Frames(2);
        }

        // ---- 21. the labyrinth Keepers: the power's aura deepens each stage, each big move has its own look
        {
            async Task<(EnemyAI body, BossMoves mv, KeeperFlair kf)> Keeper(string id)
            {
                var errs = new List<string>();
                var d = BossData.Load(id, errs);
                var body = EnemyAI.Spawn(_main, d.Body, P.GlobalPosition + new Vector3(0f, 0.05f, 7f), Mathf.Pi);
                body.Health.MaxHealth = d.Health; body.Health.Heal(d.Health);
                await Frames(3);
                body.Freeze_(true);
                var mv = BossRunner.Attach(body, d, P, _ => true).Moves;
                mv.Calm(999f);
                await Frames(4);
                return (body, mv, body.GetChildren().OfType<KeeperFlair>().FirstOrDefault());
            }
            async Task<HashSet<string>> Move((EnemyAI body, BossMoves mv, KeeperFlair kf) k, string move)
            {
                var seen = new HashSet<string>();
                k.mv.DebugStart(move);
                for (int i = 0; i < 400 && (i < 3 || k.mv.Now != BossMoves.Step.Idle); i++)
                {
                    await Frame();
                    if (k.kf != null) { seen.Add(k.kf.LastFx); if (k.kf.Trail != null && IsInstanceValid(k.kf.Trail)) seen.Add("trail"); }
                }
                await Frames(3);
                return seen;
            }

            var cw = await Keeper("keeper_cinder_warden");
            bool cwAura = cw.kf != null && cw.kf.Aura is { Power: Polarity.Thermal } && cw.body.GetNodeOrNull<FoeFlair>("FoeFlair") == null
                && cw.body.GetChildren().OfType<FoeFlair>().Count() == 0;
            float lv0 = cw.kf?.Aura?.Level ?? 0f;
            cw.mv.ForceStage(cw.mv.Stage + 1);
            await Frames(4);
            float lv1 = cw.kf?.Aura?.Level ?? 0f;
            var drink = await Move(cw, "drink_fire");
            var rush = await Move(cw, "cinder_rush");
            var slam = await Move(cw, "lamp_slam");
            Check(cwAura && lv1 > lv0 && drink.Contains("drink") && rush.Contains("rush") && rush.Contains("trail") && slam.Contains("slam"),
                "flair the Cinder Warden burns with the Pyre aura, deeper each stage; drinking fire pulls a ring of flame in, his rush leaves a fire trail, the lamp slam bursts",
                $"aura={cwAura} level {lv0:0.00}->{lv1:0.00} drink=[{string.Join(",", drink)}] rush=[{string.Join(",", rush)}] slam=[{string.Join(",", slam)}]", "flair");
            cw.body.QueueFree();
            await Frames(2);

            var rb = await Keeper("keeper_rime_bride");
            bool rbAura = rb.kf != null && rb.kf.Aura is { Power: Polarity.Kinetic } && rb.body.GetChildren().OfType<FoeFlair>().Count() == 0;
            var veil = await Move(rb, "frost_veil");
            var lance = await Move(rb, "ice_lance");
            Check(rbAura && veil.Contains("veil_wind") && veil.Contains("veil") && lance.Contains("lance_wind") && lance.Contains("lance"),
                "flair the Rime Bride wears the Hoarfrost aura; her frost veil shows a growing ring then cracks the ground, her ice lance marks its line then splits it with frost",
                $"aura={rbAura} veil=[{string.Join(",", veil)}] lance=[{string.Join(",", lance)}]", "flair");
            rb.body.QueueFree();
            ElementWorld.Reset();
            await Frames(2);
        }

        // ---- 22. round 6: every other Keeper, Cassius and the Celestial wear their power, and their moves read by kind
        {
            var looks = new List<string>();
            var costs = new List<string>(); var overBudget = new List<string>();
            bool deckWas6 = Remiris.Vfx.VfxDirector.Deck;
            Remiris.Vfx.VfxDirector.Deck = true;   // the Deck budget: counts halve, no flair lights
            bool everyOk = true;
            foreach (var (id, move, want, power, darkTwin) in new (string, string, string, Polarity, bool)[]
            {
                ("keeper_linesman", "line_whip", "line_wind", Polarity.Electrostatic, false),
                ("keeper_drowned_mercy", "undertow", "pull_wind", Polarity.Aqua, false),
                ("keeper_bellwright", "toll", "ring_wind", Polarity.Resonant, false),
                ("keeper_kings_shadow", "shadow_step", "flash", Polarity.Luminous, true),
                ("trial_draw", "strung_lunge", "trail", Polarity.Gravitational, false),
                ("archon_cassius", "seal_pull", "pull_wind", Polarity.Luminous, true),
                ("celestial_puppet", "slap", "glint", Polarity.Luminous, false),
                ("celestial_sky", "sky_tear", "line_wind", Polarity.Luminous, false),
            })
            {
                var errs = new List<string>();
                var d = BossData.Load(id, errs);
                var body = EnemyAI.Spawn(_main, d.Body == "none" ? "thrall_warden" : d.Body, P.GlobalPosition + new Vector3(0f, 0.05f, 8f), Mathf.Pi);
                if (d.Health > 0) { body.Health.MaxHealth = d.Health; body.Health.Heal(d.Health); }
                await Frames(3);
                body.Freeze_(true);
                var mv = BossRunner.Attach(body, d, P, _ => true).Moves;
                mv.Calm(999f);
                await Frames(4);
                var kf = body.GetChildren().OfType<KeeperFlair>().FirstOrDefault();
                bool aura = kf?.Aura is { } au && au.Power == power && kf.Dark == darkTwin;
                var seen = new HashSet<string>();
                mv.DebugStart(move);
                int peakDraws = 0, peakLights = 0;
                for (int i = 0; i < 400 && (i < 3 || mv.Now != BossMoves.Step.Idle); i++)
                {
                    await Frame();
                    if (kf != null && IsInstanceValid(kf)) seen.Add(kf.LastFx);
                    var (dr, li) = FlairCost(body);
                    peakDraws = System.Math.Max(peakDraws, dr); peakLights = System.Math.Max(peakLights, li);
                }
                costs.Add($"{id} {peakDraws}d/{peakLights}l");
                if (peakDraws > 9) overBudget.Add(id);
                bool ok = aura && seen.Contains(want);
                everyOk &= ok;
                looks.Add($"{id}:{(aura ? "aura" : "NO-AURA")}/{string.Join("+", seen.Where(x => x != ""))}");
                body.QueueFree();
                ElementWorld.Reset();
                await Frames(3);
            }
            Check(everyOk,
                "flair every Keeper, Cassius and the Celestial wear their power (the King's Shadow and Cassius its dark Shadow twin), and their big moves telegraph: pulls draw the world in, lines mark the floor, areas grow a ring, blows glint, rushes trail",
                string.Join(" ", looks), "flair");
            Remiris.Vfx.VfxDirector.Deck = deckWas6;
            Check(overBudget.Count == 0,
                "flair perf (Deck): a boss's aura plus its biggest tell stays within 9 draws on the body (no shadows, no flair lights on a Deck)",
                string.Join(", ", costs), "flair");

            // the moon climb: each step lit burns its power's flame; seven lit send light up the stair; a power given up goes out
            int lit0 = StairFlair.Lit, col0 = StairFlair.Columns;
            var foot = P.GlobalPosition + new Vector3(4f, 0f, 4f);
            var pols = new[] { Polarity.Thermal, Polarity.Kinetic, Polarity.Electrostatic, Polarity.Aqua, Polarity.Resonant, Polarity.Gravitational, Polarity.Luminous };
            for (int i = 0; i < 7; i++) StairFlair.StepLit(_main, foot + new Vector3(0f, i * 0.4f, i * 1f), pols[i], i == 6, foot + new Vector3(0f, 2.4f, 6f));
            await Frames(3);
            bool allBurn = pols.All(StairFlair.Burning);
            StairFlair.GiveUp(_main, foot + new Vector3(0f, 2.4f, 6f), Polarity.Aqua);
            bool out1 = !StairFlair.Burning(Polarity.Aqua) && StairFlair.Burning(Polarity.Thermal);
            var column = _main.GetNodeOrNull("StairColumn");
            Check(StairFlair.Lit == lit0 + 7 && StairFlair.Columns == col0 + 1 && allBurn && out1 && column != null,
                "flair the moon climb: each step of the Stair of Seven flares and keeps its power's flame, the seventh sends a column of light up the stair, and a power given up at the top goes out",
                $"lit+{StairFlair.Lit - lit0} columns+{StairFlair.Columns - col0} burning={allBurn} givenOut={out1} column={column != null}", "flair");
            foreach (var n in _main.FindChildren("Stair*", "", false, false)) n.QueueFree();
            await Frames(2);

            // the Last Listener's room: motes drift out to the walls, faster when you let go
            StoryFlags.ClearPrefix("labyrinth.draw"); StoryFlags.Clear("draw_listener_left_early");
            var lv = Remiris.Levels.Blockout.Build(this, "draw", P.GlobalPosition + new Vector3(200f, 0f, 200f), null, spawnFoes: false);
            await Frames(3);
            var a = lv.Arena;
            bool hold = true; a.HeldOverride = () => hold;
            a.Sit(); a.Pick(0);
            a.Step(0.5f);
            bool drift = a.MotesDrifting; float slow = a.MotesSpeed;
            hold = false; a.Step(0.3f);
            float fast = a.MotesSpeed;
            Check(drift && fast > slow,
                "flair the Last Listener's room visibly draws: motes in Draw's colour drift from her seat out to the walls, faster when you let go",
                $"drift={drift} held={slow:0.00} letGo={fast:0.00}", "flair");
            StoryFlags.ClearPrefix("labyrinth.draw"); StoryFlags.Clear("draw_listener_left_early");
            lv.QueueFree(); await Frames(2);
        }

        c.AbortCast(); ReleaseAll();
        foreach (var kv in fociWere) Remiris.Systems.Foci.Equip(kv.Key, kv.Value);
        CombatAssists.PowerAim = aimWas;
        DebugSettings.UnlimitedPowers = unlimited;
    }

    /// <summary>Draws the flair on a boss adds (visible pass; flair casts no shadows): one per particle draw pass or mesh
    /// surface under its KeeperFlair, BodyAura and trail, plus the release flashes it left in the world near it; and lights.</summary>
    static (int draws, int lights) FlairCost(Node3D body)
    {
        int d = 0, l = 0;
        var roots = body.GetChildren().Where(n => n is KeeperFlair or BodyAura || n.Name.ToString().StartsWith("Trail")).ToList();
        foreach (var r in roots)
            foreach (var n in r.FindChildren("*", "", true, false).Append(r))
            {
                if (n is GpuParticles3D g && g.Visible && g.Emitting) d += g.DrawPasses;
                else if (n is MeshInstance3D m && m.Visible && m.Mesh != null) d += m.Mesh.GetSurfaceCount();
                else if (n is MultiMeshInstance3D mm && mm.Visible) d += 1;
                else if (n is Light3D li && li.Visible) l++;
            }
        return (d, l);
    }

    static FxPulse FindFx(Node root, string name)
    {
        foreach (var n in root.FindChildren(name + "*", "", true, false))
            if (n is FxPulse fx && !fx.IsQueuedForDeletion()) return fx;
        return null;
    }
}
