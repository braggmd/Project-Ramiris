using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Audio;
using Remiris.Core;
using Remiris.Items;
using Remiris.Player;
using Remiris.Shared;

namespace Remiris.Tests;

/// <summary>v5.5 child refinement (plan section 4 items 1-5): child body and moves, difficulty, rocks, chase presentation,
/// hide-spot inspection + stealth hold (v5.5.1). Runs in the plaza after the v5.4 blocks (or alone with --v55-only).</summary>
public partial class CoreLoopTest
{
    string _b9 = "";
    StaticBody3D Box55(Vector3 center, Vector3 size, string name)
    {
        var b = new StaticBody3D { Name = name };
        b.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
        b.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size } });
        _main.AddChild(b);
        b.GlobalPosition = center;
        return b;
    }

    /// <summary>v5.7: the kid's sword lives in the right hand slot (RMB / RT swings it).</summary>
    void EquipBladeRight()
    {
        var b = P.Inventory.Items.FirstOrDefault(i => i.Item.Def.Id == ItemDatabase.GuardBlade)?.Item;
        if (b != null) P.Inventory.EquipTo(b, Remiris.Inventory.EquipSlot.RightHand);
    }


    async Task V55Tests()
    {
        ReleaseAll();
        DebugSettings.Reset(); Engine.TimeScale = 1f; GrabRules.Reset(); GameSettings.ResetDefaults();
        await Frames(3);

        // ================================================================ 1. child body and moves
        var lab = new Vector3(30f, 0f, -20f);
        var down = ThrownRock.Ray(P.GetWorld3D().DirectSpaceState, lab + Vector3.Up * 3f, lab + Vector3.Down * 3f, P.GetRid());
        if (down.Count > 0) lab.Y = ((Vector3)down["position"]).Y;
        var crate = Box55(lab + new Vector3(0f, 0.5f, -3f), new Vector3(1.2f, 1.0f, 1.2f), "V55Crate");          // 1.0 m crate
        var low = Box55(lab + new Vector3(5f, 0.75f, -3f), new Vector3(1.6f, 1.5f, 1.2f), "V55Wall15");           // 1.5 m wall
        var tall = Box55(lab + new Vector3(-6f, 3f, -3.3f), new Vector3(5f, 6f, 0.6f), "V55Roof6");               // 6 m wall
        await Frames(3);

        P.DebugUi.SetChildMode(true);
        await Frames(3);
        var m = P.Movement;
        var cap = (CapsuleShape3D)P.GetNode<CollisionShape3D>("CollisionShape3D").Shape;
        float visS = P.GetNode<Node3D>("Visual").Scale.X;
        bool childNums = Near(cap.Height, StealthTuning.ChildCapsuleHeight, 0.01f) && Near(cap.Radius, StealthTuning.ChildCapsuleRadius, 0.01f)
                         && Near(m.MantleReach, StealthTuning.ChildLedgeReach, 0.01f) && Near(m.MantleTime, StealthTuning.ChildClimbTime, 0.01f)
                         && m.ParkourLocked && !m.MoveCancelsCrouch && m.CrouchGate == null && Near(visS, StealthTuning.ChildVisualScale, 0.01f);
        P.DebugUi.SetChildMode(false); await Frames(2);
        bool adultBack = Near(cap.Height, Constants.CapsuleHeight, 0.01f) && Near(m.MantleReach, Constants.MantleReach, 0.01f) && !m.ParkourLocked && !m.MoveCancelsCrouch;
        Check(childNums && adultBack,
            "v5.5 C1. Child body: 1.2 x 0.3 m capsule, 1.2 m ledge reach, 0.5 s clamber, parkour locked. Crouch is not gated. Reversed by Oriid direct, Nov 14, 2026. Adult values return when child mode ends",
            $"child capsule {StealthTuning.ChildCapsuleHeight} x {StealthTuning.ChildCapsuleRadius}, reach {StealthTuning.ChildLedgeReach}, clamber {StealthTuning.ChildClimbTime}s, visual {visS:0.00}; adult back={adultBack}");

        // 1.0 m crate: climbable as a child (Space at the crate), clamber ~0.5 s and as loud as walking
        P.DebugUi.SetChildMode(true);
        await Place(lab + new Vector3(0f, 0.05f, -1.55f), 0f, 20);
        int mc0 = m.MantleCount;
        Input.ActionPress(InputActions.MoveForward); await Frames(2);
        await Tap(InputActions.Jump, 2);
        int mantleFrames = 0; float climbNoise = 0f;
        bool seen = false;
        for (int i = 0; i < 90; i++)
        {
            await Frame();
            if (m.State == MoveState.Mantle) { seen = true; mantleFrames++; climbNoise = Mathf.Max(climbNoise, P.NoiseRadius); }
            else if (seen) { Input.ActionRelease(InputActions.MoveForward); }
        }
        Input.ActionRelease(InputActions.MoveForward); await Frames(10);
        float crateTop = P.GlobalPosition.Y - lab.Y;
        float hz = Engine.PhysicsTicksPerSecond;
        Check(m.MantleCount == mc0 + 1 && crateTop > 0.9f && Near(mantleFrames / hz, StealthTuning.ChildClimbTime, 0.07f) && Near(climbNoise, StealthTuning.ChildClimbNoise, 0.01f),
            "v5.5 C2. Child climbs a 1.0 m crate with a simple 0.5 s climb-up (Space at the ledge); the clamber is a 4.5 m noise",
            $"mantles +{m.MantleCount - mc0} feet on top at {crateTop:0.00} m, clamber {mantleFrames / hz:0.00}s, noise {climbNoise}");

        // 1.5 m wall: too high for the child even with a jump; the adult still mantles it
        async Task<(int mantles, float top)> TryWall()
        {
            await Place(lab + new Vector3(5f, 0.05f, -1.55f), 0f, 20);
            int c0 = m.MantleCount; float top = 0f;
            Input.ActionPress(InputActions.MoveForward); await Frames(2);
            await Tap(InputActions.Jump, 6);
            for (int i = 0; i < 80; i++)
            {
                await Frame();
                if (m.MantleCount > c0 && m.State != MoveState.Mantle) Input.ActionRelease(InputActions.MoveForward);
                top = Mathf.Max(top, P.GlobalPosition.Y - lab.Y);
            }
            Input.ActionRelease(InputActions.MoveForward); await Frames(5);
            return (m.MantleCount - c0, m.MantleCount > c0 ? top : P.GlobalPosition.Y - lab.Y);
        }
        var cw = await TryWall();
        P.DebugUi.SetChildMode(false); await Frames(2);
        var aw = await TryWall();
        Check(cw.mantles == 0 && cw.top < 0.3f && aw.mantles >= 1 && aw.top > 1.4f,
            "v5.5 C3. Child ledge reach: a 1.5 m wall is out of reach even with a jump (ground-referenced); the adult mantles it",
            $"child mantles {cw.mantles} ends at {cw.top:0.00} m | adult mantles {aw.mantles} ends at {aw.top:0.00} m");

        // 6 m wall: sprint run-up + wall kick + wall-run all off as a child; the adult runs up the same wall
        async Task<(int runUps, int kicks, int wallRuns, float maxY)> TryRoof()
        {
            int r0 = m.RunUpCount, k0 = m.WallKickCount, w0 = m.WallRunCount; float maxY = 0f;
            await Place(lab + new Vector3(-6f, 0.05f, 1.5f), 0f, 20);
            Input.ActionPress(InputActions.MoveForward); await Frames(2);
            await Tap(InputActions.Sprint, 2);
            for (int i = 0; i < 120 && P.GlobalPosition.Z > lab.Z - 2.0f; i++) await Frame();
            await Tap(InputActions.Jump, 2);
            for (int i = 0; i < 120; i++) { await Frame(); maxY = Mathf.Max(maxY, P.GlobalPosition.Y - lab.Y); }
            ReleaseAll(); await Frames(30);
            // wall kick: jump beside the wall, Space again in the air
            await Place(lab + new Vector3(-6f, 0.05f, -2.55f), Mathf.Pi * 0.5f, 20);
            await Tap(InputActions.Jump, 2); await Frames(14);
            await Tap(InputActions.Jump, 2);
            for (int i = 0; i < 50; i++) { await Frame(); maxY = Mathf.Max(maxY, P.GlobalPosition.Y - lab.Y); }
            // wall-run: run along the wall and jump into it
            await Place(lab + new Vector3(-2.5f, 0.05f, -2.5f), Mathf.Pi * 0.5f, 20);
            Input.ActionPress(InputActions.MoveForward); await Tap(InputActions.Sprint, 2); await Frames(25);
            await Tap(InputActions.Jump, 2);
            for (int i = 0; i < 60; i++) { await Frame(); maxY = Mathf.Max(maxY, P.GlobalPosition.Y - lab.Y); }
            ReleaseAll(); await Frames(20);
            return (m.RunUpCount - r0, m.WallKickCount - k0, m.WallRunCount - w0, maxY);
        }
        var adultRoof = await TryRoof();
        P.DebugUi.SetChildMode(true); await Frames(2);
        var childRoof = await TryRoof();
        Check(childRoof.runUps == 0 && childRoof.kicks == 0 && childRoof.wallRuns == 0 && childRoof.maxY < 1.5f && adultRoof.runUps >= 1 && adultRoof.maxY > 2.5f,
            "v5.5 C4. Child mode: no sprint run-up, no wall kick, no wall-run - no 6 m roofs (the adult still runs up the same wall)",
            $"child run-ups {childRoof.runUps} kicks {childRoof.kicks} wall-runs {childRoof.wallRuns} max {childRoof.maxY:0.00} m | adult run-ups {adultRoof.runUps} kicks {adultRoof.kicks} wall-runs {adultRoof.wallRuns} max {adultRoof.maxY:0.00} m");

        // child crouch-sneak anywhere. Reversed by Oriid direct, Nov 14, 2026.
        var fount = HideSpot.All.First(h => h.Kind == "fountain");
        await Place(lab + new Vector3(2.5f, 0.05f, 3f), 0f, 15);
        int cr0 = m.CrouchRefused;
        P.DebugCrouch(true); await Frames(6);
        Input.ActionPress(InputActions.MoveForward); await Frames(20);
        bool openCrouch = m.IsCrouching && Near(P.NoiseRadius, StealthTuning.NoiseCrouch, 0.05f)
                          && Near(((IStealthTarget)P).Visibility, StealthTuning.CrouchVisibility, 0.001f);
        Input.ActionRelease(InputActions.MoveForward);
        P.DebugCrouch(false); await Frames(4);
        await Place(fount.GlobalPosition + Vector3.Up * 0.05f, 0f, 10);
        P.DebugCrouch(true); await Frames(6);
        bool inCrouch = m.IsCrouching && P.Hidden;
        int mv0 = m.CrouchCancelledByMove;
        Input.ActionPress(InputActions.MoveForward); await Frames(8);
        bool stayed = m.IsCrouching && P.Hidden && m.CrouchCancelledByMove == mv0;
        Input.ActionRelease(InputActions.MoveForward);
        P.DebugCrouch(false); await Frames(4);
        ReleaseAll(); await Frames(4);
        P.DebugUi.SetChildMode(false); await Frames(2);
        await Place(lab + new Vector3(2.5f, 0.05f, 3f), 0f, 10);
        P.DebugCrouch(true); await Frames(6);
        bool adultOpen = m.IsCrouching;
        ReleaseAll(); await Frames(8);
        Check(openCrouch && m.CrouchRefused == cr0 && inCrouch && stayed && adultOpen,
            "Child crouch-sneak in the prologue: crouch anywhere, moving keeps it, 2 m noise and visibility 0.5. A green ring still hides. Reversed by Oriid direct, Nov 14, 2026.",
            $"open sneak={openCrouch} refused={m.CrouchRefused - cr0} in spot={inCrouch} stayed={stayed} adult={adultOpen}");

        // v5.7: no Throw button - rocks are a usable item held in a hand slot; that hand's trigger aims / throws
        // (v10: the old plaza run laid route rocks to pick up; it is cut, so the debug give fills the stack)
        P.DebugUi.SetChildMode(true); await Frames(2);
        P.DropAllRocks();
        Remiris.Debugging.Dbg.Give("rocks"); await Frames(2);
        var rockHand = P.Inventory.HandWith(ItemDatabase.DebrisRock);
        bool inOffHand = rockHand == Remiris.Inventory.EquipSlot.LeftHand && InputActions.Throw == InputActions.HandLeft;
        Check(inOffHand && P.Inventory.Equipped(rockHand.Value).Count == StealthTuning.RockCarryMax,
            "v5.5 R3 (v5.7). Rocks sit in a hand slot (the kid's off / left hand first): LT / LMB aims + throws; no separate Throw button",
            $"rock hand={rockHand} stack={P.Inventory.Equipped(rockHand ?? Remiris.Inventory.EquipSlot.LeftHand)?.Count}");

        // ================================================================ 7. breakable gas lamps + light hook
        int lampCount = BreakableLamp.All.Count;
        var lamp = BreakableLamp.All.FirstOrDefault(l => !l.Broken && l.Light != null);
        bool lampBroken = false, lightOff = false, lampNoise = false, flashSeen = false;
        if (lamp != null)
        {
            var side = new Vector3(2f, 0.12f, 0f);
            var trk = new ThrownRock { Velocity = -Flat(side).Normalized() * StealthTuning.RockThrowSpeed, Ignore = P.GetRid() };
            _main.AddChild(trk);
            trk.GlobalPosition = lamp.GlobalPosition + side;
            for (int i = 0; i < 40 && !lamp.Broken; i++) await Frame();
            lampBroken = lamp.Broken && trk.HitLamp == lamp;
            await Frames(2);
            flashSeen = lamp.Light.Visible && lamp.EnergyFraction > 2f && lamp.State == LampState.Shattered;
            await Frames(20);
            lightOff = !lamp.Light.Visible || lamp.Light.LightEnergy <= 0.01f;
            lampNoise = WorldNoise.Last is { } ln && ln.Kind == "lamp" && Near(ln.Radius, StealthTuning.LampBreakNoise, 0.01f);
            if (IsInstanceValid(trk)) trk.QueueFree();
        }
        // v5.5.1 (Oriid): a shattered lamp is a 10 m noise that draws Thralls, same as a rock hit
        bool lampDraws = false, lampFarIgnores = false; string lampInfo = "no second lamp";
        var lamp2 = BreakableLamp.All.FirstOrDefault(l => !l.Broken && l.Light != null && l != lamp);
        if (lamp2 != null)
        {
            var g = new Vector3(lamp2.GlobalPosition.X, 0.05f, lamp2.GlobalPosition.Z);
            var near8 = EnemyAI.Spawn(_main, "thrall", g + new Vector3(8.5f, 0f, 0f), 0f);
            var far11 = EnemyAI.Spawn(_main, "thrall", g + new Vector3(-11.5f, 0f, 0f), 0f);
            await Frames(3);
            int n0 = near8.NoiseInvestigations, f0 = far11.NoiseInvestigations;
            lamp2.Shatter(GetTree());
            await Frames(3);
            lampDraws = near8.NoiseInvestigations == n0 + 1 && near8.LastNoiseHeard is { } lh && Flat(lh - lamp2.GlobalPosition).Length() < 1f && Near(StealthTuning.LampBreakNoise, StealthTuning.RockNoiseRadius, 0.001f);
            lampFarIgnores = far11.NoiseInvestigations == f0;
            float ld0 = Flat(near8.GlobalPosition - g).Length();
            for (int i = 0; i < 120; i++) await Frame();
            lampInfo = $"8.5 m Thrall investigates={lampDraws} active={near8.NoiseActive} closed {ld0:0.0}->{Flat(near8.GlobalPosition - g).Length():0.0} m; 11.5 m Thrall ignores={lampFarIgnores}";
            near8.QueueFree(); far11.QueueFree();
        }
        Check(lampDraws && lampFarIgnores,
            "v5.5.1 L4. A shattered lamp is a 10 m noise (= a rock hit): a Thrall 8.5 m away goes to investigate, one 11.5 m away doesn't", lampInfo);
        bool lightHook = Perception.LightLevelAt != null && StealthTuning.DarknessSightMult == 1f;   // v5.6: real light levels now (tested in V56 L3)
        Check(lampCount >= 4 && lampBroken && flashSeen && lightOff && lampNoise && lightHook,
            "v5.5 L1. A thrown rock shatters a gas lamp (light off, glass, 10 m noise - v5.5.1); Thrall sight has a LightLevel / darkness hook (v5.6: wired to real light + shadow, see v5.6 L3)",
            $"lamps={lampCount} broken={lampBroken} flash={flashSeen} then light off={lightOff} noise={lampNoise} light hook={lightHook}");
        // Framer's lamp values: gas #FFB866 / 1.2 / 5 m with a gentle flicker; cracked jitters 30-90 %
        var lit = BreakableLamp.All.FirstOrDefault(l => !l.Broken && l.Light != null && l != lamp);
        bool lampVals = false, flick = false, jitter = false; float fMin = 9f, fMax = 0f, jMin = 9f, jMax = 0f;
        if (lit != null)
        {
            lampVals = lit.Light.LightColor.ToHtml(false).ToUpperInvariant() == StealthTuning.LampGasColor.TrimStart('#') && Near(lit.Light.OmniRange, StealthTuning.LampGasRange, 0.01f) && Near(lit.BaseEnergy, StealthTuning.LampGasEnergy, 0.01f);
            for (int i = 0; i < 60; i++) { await Frame(); fMin = Mathf.Min(fMin, lit.EnergyFraction); fMax = Mathf.Max(fMax, lit.EnergyFraction); }
            flick = fMax > fMin + 0.01f && fMin > 1f - StealthTuning.LampGasFlicker - 0.01f && fMax < 1f + StealthTuning.LampGasFlicker + 0.01f;
            lit.Crack();
            for (int i = 0; i < 60; i++) { await Frame(); float ef = lit.EnergyFraction; if (ef <= 0.01f) continue; jMin = Mathf.Min(jMin, ef); jMax = Mathf.Max(jMax, ef); }   // v5.6: short dropouts to 0 are separate (V56 L2)
            jitter = lit.State == LampState.Cracked && jMin >= StealthTuning.LampCrackedMin - 0.01f && jMax <= StealthTuning.LampCrackedMax + 0.01f && jMax - jMin > 0.2f;
            lit.Repair();
        }
        Check(lampVals && flick && jitter && StealthTuning.LampLuminousColor == "#FFF1E0" && StealthTuning.LampLuminousEnergy == 1.6f && StealthTuning.LampLuminousRange == 7f,
            "v5.5 L3. Lamp light values (Framer): gas lamp #FFB866, 1.2, 5 m, gentle flicker; cracked jitters 30-90 %; shattered flashes, sparks, then dark; Luminous lamp values (#FFE296, 1.6, 7 m) in tuning",
            $"gas values={lampVals} flicker {fMin:0.00}-{fMax:0.00} cracked {jMin:0.00}-{jMax:0.00}");

        // ================================================================ 8. Pack Hunters outrun a sprinting kid; only LOS / hiding loses them
        var sky = new Vector3(0f, 60f, 0f);
        var plat = Box55(sky + new Vector3(0f, -0.5f, -20f), new Vector3(14f, 1f, 90f), "V55SkyStrip");
        await Frames(2);
        P.DebugUi.SetChildMode(true);
        await Place(sky + new Vector3(0f, 0.05f, 10f), 0f, 10);
        var hn = EnemyAI.Spawn(_main, "thrall_pack", sky + new Vector3(0f, 0.05f, 19f), 0f);
        await Frames(2);
        hn.Target = P;
        hn.Sense.Reset(); hn.Sense.Awareness = 1f; hn.Sense.LastKnown = P.GlobalPosition; hn.Sense.HasLastKnown = true; hn.Sense.SinceSeen = 0f;
        hn.Enter(AiState.Chase);
        Input.ActionPress(InputActions.MoveForward); Input.ActionPress(InputActions.Sprint);
        await Frames(20);
        float g0 = Flat(hn.GlobalPosition - P.GlobalPosition).Length(); var k0 = P.GlobalPosition; int fr = 0;
        for (; fr < 150; fr++) { await Frame(); if (Flat(hn.GlobalPosition - P.GlobalPosition).Length() < 2.2f) break; }
        float kidSpeed = Flat(P.GlobalPosition - k0).Length() / Mathf.Max(1, fr) * hz;
        float g1 = Flat(hn.GlobalPosition - P.GlobalPosition).Length();
        ReleaseAll();
        Check(StealthTuning.PackHunterChaseSpeed > Constants.SprintSpeed * StealthTuning.ChildSpeedMult && g1 < g0 - 1f && kidSpeed > 6f,
            "v5.5 K1. A sprinting kid can't outrun a Pack Hunter in open ground (chase 8.2 m/s > child sprint ~7.5)",
            $"gap {g0:0.0} -> {g1:0.0} m in {fr / hz:0.0}s, kid {kidSpeed:0.0} m/s vs hunter {StealthTuning.PackHunterChaseSpeed}");
        hn.QueueFree(); await Frames(3);
        // break line of sight: the Hunter searches where it last saw the kid instead of homing in
        var A = sky + new Vector3(0f, 0.05f, 0f);
        var wall = Box55(sky + new Vector3(0f, 1.5f, -1.5f), new Vector3(8f, 3f, 0.5f), "V55LosWall");
        await Place(A, 0f, 6);
        var hn2 = EnemyAI.Spawn(_main, "thrall_pack", sky + new Vector3(0f, 0.05f, 7f), 0f);
        await Frames(2);
        hn2.Target = P;
        hn2.Sense.Reset(); hn2.Sense.Awareness = 1f; hn2.Sense.LastKnown = A; hn2.Sense.HasLastKnown = true; hn2.Sense.SinceSeen = 0f;
        hn2.Enter(AiState.Chase);
        await Frames(6);
        var B = sky + new Vector3(0f, 0.05f, -3.2f);
        // (the hunter is held for the 2 physics frames of the teleport: a sight ray in the teleport frame would hit the
        //  kid's collider at its old spot - a test artefact, not a real sighting)
        hn2.Freeze_(true);
        P.Movement.Teleport(B, 0f);
        await Frames(2);
        hn2.Freeze_(false);
        bool searched = false; Vector3 st = Vector3.Zero; string seenLog = "";
        for (int i = 0; i < 400; i++) { await Frame(); if (hn2.Sense.Sees && seenLog.Length < 200) seenLog += $"[{i} {hn2.GlobalPosition.X:0.0},{hn2.GlobalPosition.Y:0.0},{hn2.GlobalPosition.Z:0.0} kid {P.GlobalPosition.Z:0.0} {hn2.State}]"; if (hn2.State == AiState.Search && hn2.LostSightSearches > 0) { searched = true; st = hn2.SearchTarget; break; } }
        float stToA = Flat(st - A).Length(), stToB = Flat(st - B).Length();
        Check(searched && stToA < 2f && stToB > 2f,
            "v5.5 K2. Breaking line of sight: the Hunter goes to where it last saw the kid and searches - it doesn't home in on the hidden kid",
            $"search={searched} target {stToA:0.0} m from last seen, {stToB:0.0} m from the kid; seen after the break: {seenLog}");
        hn2.QueueFree(); wall.QueueFree();

        // ================================================================ 9. Warden Defense stance blocks quick casts
        var wsp = EnemyAI.Spawn(_main, "thrall_warden", sky + new Vector3(0f, 0.05f, -25f), 0f);
        await Frames(3);
        wsp.Target = null; wsp.Freeze_(true);
        wsp.DebugSetStance(EnemyAI.WardenStance.Defense);
        float hp0 = wsp.Health.Current;
        Remiris.Field.PolarityCaster.DebugSpellCharge(0.2f); wsp.Health.Damage(30f); Remiris.Field.PolarityCaster.DebugSpellCharge(null);
        float quick = hp0 - wsp.Health.Current; bool flash = wsp.BlockFlashVisible && wsp.SpellBlocks == 1;
        wsp.DebugSetStance(EnemyAI.WardenStance.Defense);
        float hp1 = wsp.Health.Current;
        Remiris.Field.PolarityCaster.DebugSpellCharge(0.9f); wsp.Health.Damage(30f); Remiris.Field.PolarityCaster.DebugSpellCharge(null);
        float charged = hp1 - wsp.Health.Current;
        wsp.DebugSetStance(EnemyAI.WardenStance.Offense);
        float hp2 = wsp.Health.Current;
        Remiris.Field.PolarityCaster.DebugSpellCharge(0.2f); wsp.Health.Damage(30f); Remiris.Field.PolarityCaster.DebugSpellCharge(null);
        float openDmg = hp2 - wsp.Health.Current;
        Check(Near(quick, 0f, 0.01f) && flash && Near(charged, 30f * StealthTuning.WardenChargedSpellMult, 0.1f) && Near(openDmg, 30f, 0.1f) && Remiris.Field.PolarityCaster.SpellCharge == null,
            "v5.5 W1. A Warden in Defense stance negates spells cast below 50 % charge (block flash); charged spells get through at reduced damage",
            $"quick cast {quick:0.0} dmg flash={flash}; charged {charged:0.0} (x{StealthTuning.WardenChargedSpellMult}); Offense stance {openDmg:0.0}");
        wsp.QueueFree();

        // ================================================================ 10. Pyre burns Thralls (sludge is flammable)
        var burnRes = new List<string>(); bool allBurn = true; int bz = 0;
        foreach (var id in new[] { "thrall", "thrall_warden", "thrall_pack", "thrall_hulk" })
        {
            var e = EnemyAI.Spawn(_main, id, sky + new Vector3(-4f + 2.5f * bz++, 0.05f, -35f), 0f);
            await Frames(2);
            e.Target = null; e.Freeze_(true);
            e.Host.Apply(Remiris.World.StatusIds.HeatWrite, 3);   // a full-charge Ignite (Pyre)
            await Frames(2);
            bool burning = e.Host.Material == Remiris.Shared.MaterialKind.Sludge && e.Host.Profile.Flammable && e.Host.Has(Remiris.World.StatusIds.Burn);
            burnRes.Add($"{id}={burning}"); allBurn &= burning;
            e.QueueFree();
        }
        Check(allBurn && !Remiris.World.MaterialProfiles.Get(Remiris.Shared.MaterialKind.Stone).Flammable,
            "v5.5 F1. Thralls are black sludge (flammable): Pyre sets every Thrall type on fire",
            string.Join("  ", burnRes));
        plat.QueueFree();
        P.DebugUi.SetChildMode(false);
        await Frames(3);

        // difficulty is table-driven (Harsh + Easier now; a third = one enum value + one row)
        var dRow = GameSettings.Def("difficulty");
        bool table = StealthTuning.Difficulties.Length == 2 && StealthTuning.Difficulties[0].Id == Difficulty.Harsh
                     && dRow.Options.Length == StealthTuning.Difficulties.Length && StealthTuning.Difficulties.Select(x => x.Id).Distinct().Count() == 2
                     && StealthTuning.Difficulties.All(x => x.Hits >= 3 && x.SkillZoneDeg > 0f);
        Check(table, "v5.5 D3. Difficulty is one table (StealthTuning.Difficulties): Settings, F2, HUD tag, hits, zone and noise ring all read it, so a third difficulty is one row",
            string.Join("  ", StealthTuning.Difficulties.Select(x => $"{x.Label}={x.Hits} hits/{x.SkillZoneDeg} deg/ring {x.NoiseRingAuto}")));
        P.Inventory.LoadDebugKit();
        P.CutsceneLock = false;

        // naming guard + version
        string readme = FileAccess.GetFileAsString("res://README.md");
        bool noVessel = !P.Hud.PromptText.Contains("Vessel") && !P.Hud.StealthText.Contains("Vessel") && !readme.Contains("Vessel meter");
        // v5.5.1 canon naming: the found weapon is a "knight's sword" wherever the player sees it
        var swordItem = ItemDatabase.Get(ItemDatabase.GuardBlade);
        string rdTop = readme.Substring(0, System.Math.Min(readme.Length, readme.IndexOf("# v5.4") > 0 ? readme.IndexOf("# v5.4") : readme.Length));
        bool swordName = swordItem.Name == "Knight's Sword" && !rdTop.Contains("Short Blade") && !rdTop.ToLowerInvariant().Contains("corpse blade") && !rdTop.ToLowerInvariant().Contains("short blade")
            && Remiris.Core.InputBindings.Table.Any(t => t.Display.Contains("Knight's sword"));
        Check(swordName, "v5.5.1 N1. Canon naming: the found weapon is the \"knight's sword\" in the item name, prompts, bindings and README (never 'King's Guard Short Blade' / 'corpse blade')",
            $"item='{swordItem.Name}'");
        string history = readme + FileAccess.GetFileAsString("res://docs/history/README_v6_to_v9_history.md");   // 12/16: the version notes moved out of README
        string winTitle = GetWindow().Title;
        bool working = GameTitle.Name == "Dawn of Romance" && winTitle.Contains(GameTitle.Name) && P.Hud.TitleText.Contains(GameTitle.Name.ToUpperInvariant());
        Check(noVessel && working && P.Hud.TitleText.Contains(GameTitle.Build) && winTitle.Contains(GameTitle.Build) && history.Contains("v5.7") && history.Contains("v5.7_Demo_Notes"),
            "v5.5 V1 (v5.7). Version v5.7 everywhere (HUD, window, README); player-facing working title 'Dawn of Romance' (one constant, GameTitle) in the window and HUD; nothing is called Vessel",
            $"window='{winTitle}' hud='{P.Hud.TitleText}'");
        GameSettings.ResetDefaults();
        ReleaseAll();
        await Frames(3);
    }
}
