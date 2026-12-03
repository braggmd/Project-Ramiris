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

    async Task WaitGrace(PrologueDirector pd) { for (int i = 0; i < 300 && (pd.InGrace || pd.Failing); i++) await Frame(); }

    async Task V55Tests()
    {
        ReleaseAll();
        DebugSettings.Reset(); Engine.TimeScale = 1f; GrabRules.Reset(); GameSettings.ResetDefaults();
        var pd = PrologueDirector.Instance;
        if (pd.Active) pd.Stop();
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
        crate.QueueFree(); low.QueueFree(); tall.QueueFree();

        // ================================================================ 2. difficulty
        var sm = P.SettingsUi;
        bool row = sm.Rows.ContainsKey("difficulty") && sm.Rows["difficulty"].Length == 2 && sm.Rows.ContainsKey("noise_ring") && sm.Rows["noise_ring"].Length == 3;
        bool harsh = StealthTuning.Mode == Difficulty.Harsh && StealthTuning.ChildMaxHits == 3 && GrabRules.SkillZoneDeg == 50f;
        sm.Rows["difficulty"][1].EmitSignal(BaseButton.SignalName.Pressed);
        await Frames(2);
        float easierZone = StealthTuning.EasierSkillZoneDeg + (Constants.GrabAssistOnEasier ? Constants.GrabAssistZone : 0f);
        bool easier = StealthTuning.Mode == Difficulty.Easier && StealthTuning.ChildMaxHits == 4 && Near(GrabRules.SkillZoneDeg, easierZone, 0.01f)
                      && Near(GrabRules.SkillZoneDeg / GrabRules.SkillNeedleDegPerSec, easierZone / GrabRules.SkillNeedleDegPerSec, 0.01f) && sm.Highlighted("difficulty") == 1;
        PrologueDirector.SpawnPathGroups = true;
        pd.Start(intro: false);
        await Frames(4);
        bool fourHits = pd.HitsLeft == 4 && P.Hud.PipText == "4/4" && P.Hud.DifficultyText == "EASIER";
        await WaitGrace(pd);
        var hulk = pd.Thralls.First(x => x.Kind == EnemyAI.ThrallKind.Hulk);
        pd.DebugAttack(hulk, ThrallAttack.Lunge);
        await Frames(2);
        bool hulkKills = pd.Phase == RunPhase.GameOver && pd.HulkKills >= 1;
        for (int i = 0; i < 300 && pd.Failing; i++) await Frame();
        P.DebugUi.Buttons["difficulty"].EmitSignal(BaseButton.SignalName.Pressed);
        await Frames(2);
        bool f2Back = StealthTuning.Mode == Difficulty.Harsh && pd.HitsLeft == 3 && P.DebugUi.Buttons["difficulty"].Text.Contains("Harsh");
        Check(row && harsh && easier && fourHits && hulkKills && f2Back,
            "v5.5 D1. Difficulty (Settings + F2): Harsh default = 3 hits, 50 deg zone; Easier = 4 hits, 80 deg zone plus the grab-assist default; Hulks stay instantly deadly on every difficulty (Oriid)",
            $"row={row} harsh={harsh} easier={easier} pips={P.Hud.PipText} tag ok={fourHits} hulk on Easier -> game over={hulkKills} F2 back to Harsh (hits clamp 3)={f2Back}");

        // noise ring: Auto = only on Easier; On / Off override
        await WaitGrace(pd);
        FreezeAllBut(pd);
        await Place(lab + new Vector3(0f, 0.05f, 4f), 0f, 5);
        Input.ActionPress(InputActions.MoveForward); await Frames(25);
        bool harshRing = P.NoiseRingVisible;
        GameSettings.SetIndex("difficulty", 1, save: false); await Frames(15);
        bool easyRing = P.NoiseRingVisible && Near(P.NoiseRingRadius, StealthTuning.NoiseRun, 0.6f);
        GameSettings.SetIndex("noise_ring", 2, save: false); await Frames(3);
        bool offRing = !P.NoiseRingVisible;
        GameSettings.SetIndex("difficulty", 0, save: false); GameSettings.SetIndex("noise_ring", 1, save: false); await Frames(3);
        bool onRing = P.NoiseRingVisible;
        ReleaseAll(); GameSettings.SetIndex("noise_ring", 0, save: false); await Frames(30);
        bool stillHidden = !P.NoiseRingVisible;
        Check(!harshRing && easyRing && offRing && onRing && stillHidden,
            "v5.5 D2. Noise ring: Auto shows the kid's hearing radius on Easier only (8 m running); Settings can force it On / Off",
            $"harsh auto={harshRing} easier auto={easyRing} (r={P.NoiseRingRadius:0.0}) off={!offRing} forced on={onRing}");

        // ================================================================ 3. rocks
        var main = pd.Paths["Main"];
        var lying = pd.RouteRocks.Where(r => IsInstanceValid(r)).ToList();
        float worst = lying.Count == 0 ? 99f : lying.Max(r => DistToPath(main, r.GlobalPosition));
        Check(lying.Count >= 6 && worst < 3.0f && ItemDatabase.Get(ItemDatabase.DebrisRock).MaxStack == Constants.RockStackMax && Constants.RockStackMax == 10,
            "v5.5 R1 (v5.7). Loose rocks (existing debris) lie beside the main route at run start; the rock item stacks to 10",
            $"{lying.Count} rocks, farthest {worst:0.0} m from the route line");

        // pickup with E (prompt), carry cap 3
        var rk = lying[0];
        await Place(rk.GlobalPosition + new Vector3(0.6f, 0.05f, 0f), 0f, 6);
        string prompt = P.Hud.PromptText;
        int rocks0 = P.Rocks;
        await Tap(InputActions.Use, 2); await Frames(2);
        bool picked = P.Rocks == rocks0 + 1 && !IsInstanceValid(rk) || P.Rocks == rocks0 + 1 && rk.Taken;
        P.DebugUi.GiveRocks(); await Frames(1);
        var rk2 = pd.RouteRocks.First(r => IsInstanceValid(r) && !r.Taken);
        await Place(rk2.GlobalPosition + new Vector3(0.6f, 0.05f, 0f), 0f, 6);
        int ref0 = P.PickupRefusals;
        string fullPrompt = P.Hud.PromptText;
        await Tap(InputActions.Use, 2); await Frames(2);
        bool capped = P.Rocks == StealthTuning.RockCarryMax && P.PickupRefusals == ref0 + 1 && IsInstanceValid(rk2) && !rk2.Taken;
        Check(prompt.Contains("pick up rock") && picked && capped && fullPrompt.Contains("Hands full") && P.Hud.RockText.StartsWith($"ROCKS {StealthTuning.RockCarryMax}/{StealthTuning.RockCarryMax}"),
            "v5.5 R2 (v5.7). Shared E pickup with a prompt: a rock goes into a hand stack; carry one stack of 10 (an 11th is refused)",
            $"prompt='{prompt}' picked={picked} full prompt='{fullPrompt}' refused 4th={capped} hud='{P.Hud.RockText}'");

        // v5.7: no Throw button - rocks are a usable item held in a hand slot; that hand's trigger aims / throws
        var rockHand = P.Inventory.HandWith(ItemDatabase.DebrisRock);
        bool inOffHand = rockHand == Remiris.Inventory.EquipSlot.LeftHand && InputActions.Throw == InputActions.HandLeft;
        Check(inOffHand && P.Inventory.Equipped(rockHand.Value).Count == StealthTuning.RockCarryMax,
            "v5.5 R3 (v5.7). Rocks sit in a hand slot (the kid's off / left hand first): LT / LMB aims + throws; no separate Throw button",
            $"rock hand={rockHand} stack={P.Inventory.Equipped(rockHand ?? Remiris.Inventory.EquipSlot.LeftHand)?.Count}");

        // aim (arc preview) + throw ~12 m; the rock lands, makes a 10 m noise and lies there again (nothing created)
        await WaitGrace(pd);
        FreezeAllBut(pd);
        var open = lab + new Vector3(0f, 0.05f, 8f);
        await Place(open, 0f, 8);
        int refusals0 = P.ChildRefusals;
        Input.ActionPress(InputActions.Throw); await Frames(6);
        bool aiming = P.Aiming && P.ArcVisible && P.AimArc.Count > 5;
        var predicted = P.AimLanding; float range = Flat(predicted - P.GlobalPosition).Length();
        int lyingBefore = RockPickup.All.Count(r => IsInstanceValid(r) && !r.Taken);
        int carried0 = P.Rocks; int imp0 = AudioHooks.Count("rock_impact"); int thrown0 = P.RocksThrown;
        Input.ActionRelease(InputActions.Throw); await Frames(2);
        bool flying = IsInstanceValid(P.LastThrown) && !P.LastThrown.Landed && P.Rocks == carried0 - 1 && P.RocksThrown == thrown0 + 1;
        for (int i = 0; i < 200 && P.LastRockImpact == null; i++) await Frame();
        await Frames(3);
        var impact = P.LastRockImpact ?? Vector3.Zero;
        int lyingAfter = RockPickup.All.Count(r => IsInstanceValid(r) && !r.Taken);
        var lastNoise = WorldNoise.Last;
        Check(aiming && range > 10f && range < 14.5f && flying && P.LastRockImpact != null && Flat(impact - predicted).Length() < 1.5f && lyingAfter == lyingBefore + 1
              && AudioHooks.Count("rock_impact") == imp0 + 1 && lastNoise != null && lastNoise.Value.Radius == StealthTuning.RockNoiseRadius && P.ChildRefusals == refusals0,
            "v5.5 R4. Hold X / RT = aim with an arc preview, release = throw (~12 m); the impact is a 10 m noise and the rock lies there again (nothing created)",
            $"arc pts={P.AimArc.Count} predicted {range:0.0} m, landed {Flat(impact - predicted).Length():0.00} m from the preview, lying {lyingBefore}->{lyingAfter}, noise r={lastNoise?.Radius}");
        pd.Stop(); await Frames(3);

        // who reacts to an impact (Oriid): every Thrall type AND handlers travel to the point, look round ~4 s, then return to
        // their task; a Hulk only goes if the point is inside its leash
        var c = lab + new Vector3(0f, 0.05f, 20f);
        var ww = EnemyAI.Spawn(_main, "thrall_warden", c + new Vector3(6f, 0, 0), 0f);
        var ph = EnemyAI.Spawn(_main, "thrall_pack", c + new Vector3(-6f, 0, 0), 0f);
        var hbLoop = new List<Vector3> { c + new Vector3(0, 0, 6f), c + new Vector3(4f, 0, 7f) };
        var hb = EnemyAI.Spawn(_main, "thrall", hbLoop[0], 0f, hbLoop, "test");
        var hd = EnemyAI.Spawn(_main, "handler", c + new Vector3(0, 0, -6f), 0f);
        var hulkOut = EnemyAI.Spawn(_main, "thrall_hulk", c + new Vector3(8f, 0, 0), 0f); hulkOut.ChainedTo = ww;            // leash centre 6 m from the noise
        var hulkIn = EnemyAI.Spawn(_main, "thrall_hulk", c + new Vector3(-4f, 0, 7f), 0f);
        var far = EnemyAI.Spawn(_main, "thrall_pack", c + new Vector3(0f, 0, 16f), 0f);
        var w3 = EnemyAI.Spawn(_main, "thrall_warden", c + new Vector3(-3f, 0, 3f), 0f); hulkIn.ChainedTo = w3;              // leash centre 4.2 m from the noise
        var all = new[] { ww, ph, hb, hd, hulkOut, hulkIn, far, w3 };
        foreach (var e in all) e.Target = null;
        await Frames(20);
        int n = WorldNoise.Emit(GetTree(), c, StealthTuning.RockNoiseRadius, "rock");
        await Frames(2);
        bool wardenS = ww.NoiseActive, packS = ph.NoiseActive && ph.State == AiState.Search, basicS = hb.NoiseActive;
        bool handlerReacts = hd.NoiseActive && hd.NoiseInvestigations == 1;
        bool hulkOutIgnores = !hulkOut.NoiseActive && hulkOut.NoiseIgnored == 1;
        bool hulkInReacts = hulkIn.NoiseActive;
        bool farIgnores = !far.NoiseActive;
        float d0 = Flat(ph.GlobalPosition - c).Length(), hd0 = Flat(hd.GlobalPosition - c).Length();
        int lookStart = -1, doneAt = -1;
        for (int i = 0; i < 1200; i++)
        {
            await Frame();
            if (lookStart < 0 && ph.NoisePhase == 1) lookStart = i;
            if (lookStart >= 0 && !ph.NoiseActive) { doneAt = i; break; }
        }
        float arrived = Flat(ph.GlobalPosition - c).Length();
        float lookSecs = (doneAt - lookStart) / hz;
        for (int i = 0; i < 400 && (hb.NoiseActive || hd.NoiseActive); i++) await Frame();
        bool handlerWent = Flat(hd.GlobalPosition - c).Length() < hd0 - 2f && hd.NoiseSearchesDone == 1;
        bool hbBack = hb.NoiseSearchesDone == 1 && hb.State is AiState.GiveUp or AiState.Patrol;
        Check(wardenS && packS && basicS && handlerReacts && hulkOutIgnores && hulkInReacts && farIgnores && arrived < 1.6f && Near(lookSecs, StealthTuning.RockSearchTime, 0.3f)
              && ph.NoiseYawSpread > 1.5f && handlerWent && hbBack,
            "v5.5 R5. Rock impact (Oriid): enemies (incl. handlers) travel to the point, look back and forth ~4 s, then return to their task; a Hulk only goes inside its leash",
            $"reacted={n} warden={wardenS} pack={packS} basic={basicS} handler={handlerReacts} (went {hd0:0.0}->{Flat(hd.GlobalPosition - c).Length():0.0} m) hulk outside leash ignores={hulkOutIgnores} inside goes={hulkInReacts} 16 m away ignores={farIgnores} | pack {d0:0.0}->{arrived:0.0} m, looked {lookSecs:0.0}s, sweep {ph.NoiseYawSpread:0.0} rad, looper back to task={hbBack} ({hb.State})");
        foreach (var e in all) e.QueueFree();
        await Frames(3);

        // ================================================================ 4. chase presentation
        string[] ids = { "spotted_sting", "heartbeat", "thrall_growl", "thrall_snarl", "hulk_roar", "thrall_step", "hulk_step", "thrall_sniff",
                         "skill_warning", "skill_hit", "skill_miss", "rock_throw", "rock_impact", "pickup", "stealth_on" };
        bool cat = ids.All(AudioCatalog.Tones.ContainsKey);
        GrabRules.Reset();
        pd.Start(intro: false);
        await Frames(4);
        await WaitGrace(pd);
        var bt = pd.Thralls.First(x => x.Kind == EnemyAI.ThrallKind.Basic);
        FreezeAllBut(pd, bt);
        await Place(lab + new Vector3(0f, 0.05f, 6f), 0f, 3);
        bt.GlobalPosition = P.GlobalPosition + new Vector3(0, 0.05f, -9f); bt.LinearVelocity = Vector3.Zero;
        bt.Enter(AiState.Patrol); bt.Sense.Reset();
        await Frames(2);
        int sp0 = pd.Spots, st0 = AudioHooks.Count("spotted_sting"), gr0 = bt.Growls, steps0 = bt.Steps, hbeat0 = pd.Heartbeats;
        float boomBase = P.Cam.BoomLength, boomPeak = 0f; bool pulled = false;
        bt.Sense.Awareness = 1f; bt.Sense.LastKnown = P.GlobalPosition; bt.Sense.HasLastKnown = true; bt.Sense.SinceSeen = 0f;
        bt.Enter(AiState.Chase);
        for (int i = 0; i < 40; i++) { await Frame(); boomPeak = Mathf.Max(boomPeak, P.Cam.BoomLength); pulled |= P.Cam.PullingBack; }
        bt.Freeze_(true);
        await Frames((int)(StealthTuning.ChasePullBackTime * hz) + 30);
        bool settled = !P.Cam.PullingBack && Near(P.Cam.BoomLength, StealthTuning.ChildCamBoom, 0.3f);
        bt.Freeze_(false);
        for (int i = 0; i < 60; i++) await Frame();
        float beatIv = pd.HeartbeatInterval;
        Check(cat && pd.Spots == sp0 + 1 && AudioHooks.Count("spotted_sting") == st0 + 1 && pulled && boomPeak > StealthTuning.ChildCamBoom + 1.5f && settled,
            "v5.5 P1. Spotted: a sound sting and the camera pulls back ~1.2 s (boom +2.5 m, lifted) to show the pursuer, then eases back",
            $"spots +{pd.Spots - sp0} sting +{AudioHooks.Count("spotted_sting") - st0} boom {boomBase:0.0} -> peak {boomPeak:0.0} -> {P.Cam.BoomLength:0.0} m, settled={settled}");
        Check(pd.Heartbeats > hbeat0 && beatIv > 0f && beatIv < 0.95f && bt.Growls == gr0 + 1 && bt.Steps > steps0,
            "v5.5 P2. Heartbeat while a Thrall chases (faster as it closes); placeholder Thrall growl on the chase and footsteps nearby",
            $"beats +{pd.Heartbeats - hbeat0} interval {beatIv:0.00}s growls +{bt.Growls - gr0} steps +{bt.Steps - steps0}");
        // red edges at 1 hit left
        bt.Freeze_(true);
        await Place(lab + new Vector3(0f, 0.05f, 6f), 0f, 3);
        bool edges3 = P.Hud.RedEdgesVisible;
        pd.DebugSetHits(1); await Frames(3);
        bool edges1 = P.Hud.RedEdgesVisible && pd.RedEdges;
        int beats1 = pd.Heartbeats; await Frames(90);
        bool lowBeat = pd.Heartbeats > beats1;
        pd.DebugSetHits(3); await Frames(3);
        Check(!edges3 && edges1 && lowBeat && !P.Hud.RedEdgesVisible,
            "v5.5 P3. Red screen edges (and a heartbeat) at 1 hit left; gone at full hits",
            $"at 3 hits={edges3} at 1 hit={edges1} heartbeat at low hits={lowBeat}");
        // skill-check sounds: warning tick on the grab, hit sting on an escape, miss sting on a miss
        int sw0 = AudioHooks.Count("skill_warning"), sh0 = AudioHooks.Count("skill_hit"), sx0 = AudioHooks.Count("skill_miss");
        GrabRules.ForceZoneStart = 120f;
        bt.Freeze_(false);
        await PinThrall(pd, bt, lab + new Vector3(0f, 0.05f, 6f));
        pd.DebugAttack(bt, ThrallAttack.BiteHold); await Frames(2);
        bool grabbed = pd.Grabbed;
        for (int i = 0; i < 200 && !pd.NeedleInZone; i++) await Frame();
        pd.SkillPress(); await Frames(2);
        // v5.5 (Oriid) sludge corruption: 3 s after any grab (incl. this clean escape) - violet burn, slight slow, pips flicker, no hit
        int corr0 = P.Corruptions;
        await Frames(2);
        float dot0 = P.CorruptionDotDealt, hp0c = P.Health.Current;
        bool corrupted = P.Corrupted && P.CorruptedT > StealthTuning.CorruptedTime - 0.3f && !P.Hud.Pips.Corrupted && P.GetNodeOrNull<Node3D>("Visual/SludgeBurn") != null;
        float slowMult = P.Movement.SpeedMultiplier;
        int hitsDuring = pd.HitsLeft;
        for (int i = 0; i < (int)(StealthTuning.CorruptedTime * hz) + 20; i++) await Frame();
        bool cleared = !P.Corrupted && pd.HitsLeft == hitsDuring && P.CorruptionDotDealt == dot0 && P.Health.Current >= hp0c && !StealthTuning.CorruptedDotOn(true) && StealthTuning.CorruptedDotOn(false);
        Check(corrupted && cleared && Near(StealthTuning.CorruptedSlowMult, 0.80f, 0.001f) && Near(slowMult, StealthTuning.ChildSpeedMult * StealthTuning.CorruptedSlowMult, 0.03f) && !StealthTuning.CorruptedCostsHit,
            "v5.5 G1. Sludge corruption (Oriid): any Thrall grab, even a clean escape, leaves 3 s Corrupted - violet burn + slow to 80 % speed (v5.5.1 canon) only in the Prologue (DoT hook off in child mode, no extra hit, no pip flicker)",
            $"corrupted={corrupted} speed mult {slowMult:0.000} hits {hitsDuring}->{pd.HitsLeft} cleared after 3 s={cleared}");
        for (int i = 0; i < 240 && (pd.Invulnerable || pd.Grabbed); i++) await Frame();
        bool escaped = !pd.Grabbed && AudioHooks.Count("skill_hit") == sh0 + 1;
        int hitsAfterEscape = pd.HitsLeft;
        pd.DebugSetHits(3);
        await PinThrall(pd, bt, lab + new Vector3(0f, 0.05f, 6f));
        pd.DebugAttack(bt, ThrallAttack.BiteHold); await Frames(2);
        for (int i = 0; i < 60 && pd.SkillT < GrabRules.SkillReady + 0.02f; i++) await Frame();
        pd.SkillPress(); await Frames(2);   // zone is at 120 deg: pressing early misses
        bool missed = AudioHooks.Count("skill_miss") == sx0 + 1;
        // (v5.5: the miss opened a second check - another warning tick; let it run out to end the grab)
        Check(grabbed && AudioHooks.Count("skill_warning") == sw0 + 3 && escaped && missed,
            "v5.5 P4. Skill check sounds: a warning tick when it opens, a hit sting on an escape, a miss sting on a miss",
            $"warning +{AudioHooks.Count("skill_warning") - sw0} hit +{AudioHooks.Count("skill_hit") - sh0} miss +{AudioHooks.Count("skill_miss") - sx0}");
        for (int i = 0; i < 300 && pd.Grabbed; i++) await Frame();
        for (int i = 0; i < 300 && pd.Failing; i++) await Frame();

        // v5.5 (Oriid) second chance, Harsh: a stunning lunge (3 -> 2), grabbed, first check missed (-1 -> 1), second check
        // hit = FREE escape, the Thrall stunned 3 s, the kid survives on 1 hit
        GameSettings.ResetDefaults();
        pd.DebugSetHits(StealthTuning.ChildMaxHits);
        for (int i = 0; i < 300 && (pd.Invulnerable || pd.Failing || pd.Grabbed); i++) await Frame();
        GrabRules.ForceStun = true; GrabRules.ForceZoneStart = 200f;
        await PinThrall(pd, bt, lab + new Vector3(0f, 0.05f, 6f));
        bt.Freeze_(true);
        int fe0 = pd.FreeEscapes, fl0 = pd.Fails;
        pd.DebugAttack(bt, ThrallAttack.Lunge); await Frames(2);
        bool stunnedAt2 = P.Stunned && pd.HitsLeft == 2;
        pd.DebugAttack(bt, ThrallAttack.Grab); await Frames(2);
        bool check1 = pd.Grabbed && pd.SkillAttempt == 1;
        for (int i = 0; i < 60 && pd.SkillT < GrabRules.SkillReady + 0.02f; i++) await Frame();
        pd.SkillPress(); await Frames(2);   // early = miss
        bool check2 = pd.Grabbed && pd.SkillAttempt == 2 && pd.HitsLeft == 1 && pd.Fails == fl0;
        await SkillHit(pd); await Frames(2);
        bool freeEsc = !pd.Grabbed && pd.HitsLeft == 1 && pd.FreeEscapes == fe0 + 1 && pd.Fails == fl0 && bt.ForcedStunLeft > 2.5f && pd.Phase == RunPhase.Flee;
        Check(StealthTuning.Mode == Difficulty.Harsh && stunnedAt2 && check1 && check2 && freeEsc,
            "v5.5 G2. Grab escape second chance (Oriid), Harsh: stunning lunge 3 -> 2, grabbed, first check missed = -1 hit (1 left) and a second check; hitting it = FREE escape, Thrall stunned 3 s, the kid survives on 1 hit",
            $"lunge stun at 2={stunnedAt2} check1={check1} after miss: attempt {pd.SkillAttempt} hits {pd.HitsLeft} second check={check2} free escape={freeEsc} thrall stun {bt.ForcedStunLeft:0.0}s");
        // and a first-try success still costs 1 hit; two misses = death
        pd.DebugSetHits(StealthTuning.ChildMaxHits);
        for (int i = 0; i < 300 && (pd.Invulnerable || pd.Failing || pd.Grabbed || P.Stunned); i++) await Frame();
        bt.Freeze_(false);
        await PinThrall(pd, bt, lab + new Vector3(0f, 0.05f, 6f));
        bt.Freeze_(true);
        pd.DebugAttack(bt, ThrallAttack.BiteHold); await Frames(2);
        await SkillHit(pd); await Frames(2);
        bool firstCosts = !pd.Grabbed && pd.HitsLeft == StealthTuning.ChildMaxHits - 1;
        pd.DebugSetHits(StealthTuning.ChildMaxHits);
        for (int i = 0; i < 300 && (pd.Invulnerable || pd.Failing || pd.Grabbed || P.Stunned); i++) await Frame();
        bt.Freeze_(false);
        await PinThrall(pd, bt, lab + new Vector3(0f, 0.05f, 6f));
        bt.Freeze_(true);
        int fl1 = pd.Fails;
        pd.DebugAttack(bt, ThrallAttack.BiteHold); await Frames(2);
        for (int i = 0; i < 60 && pd.SkillT < GrabRules.SkillReady + 0.02f; i++) await Frame();
        pd.SkillPress(); await Frames(2);
        for (int i = 0; i < 60 && pd.SkillT < GrabRules.SkillReady + 0.02f; i++) await Frame();
        pd.SkillPress(); await Frames(2);
        bool twoMissDeath = pd.Fails == fl1 + 1 && pd.SkillAttempt == 2 && pd.Phase == RunPhase.GameOver;
        Check(firstCosts && twoMissDeath,
            "v5.5 G3. A first-check escape still costs 1 hit; missing both checks = death (checkpoint restart)",
            $"first-try escape leaves {StealthTuning.ChildMaxHits - 1}={firstCosts}; two misses -> game over={twoMissDeath} reason='{pd.LastFailReason}'");
        for (int i = 0; i < 300 && pd.Failing; i++) await Frame();
        bt.Freeze_(false);
        GrabRules.Reset();

        // ================================================================ 5. hide-spot inspection + stealth hold (v5.5.1: held breath removed)
        await WaitGrace(pd);
        FreezeAllBut(pd);
        await Place(lab + new Vector3(0f, 0.05f, 8f), 0f, 6);
        Input.ActionPress(InputActions.MoveForward); await Frames(40);
        float runSp = P.Movement.HorizontalSpeed, runNoise = P.NoiseRadius;
        Input.ActionPress(InputActions.Stealth); await Frames(20);
        bool keyQuiet = !P.StealthHeld && !P.IsBlocking && Near(P.NoiseRadius, runNoise, 0.05f) && Near(P.Movement.HorizontalSpeed, runSp, 0.3f);
        Input.ActionRelease(InputActions.Stealth);
        P.DebugCrouch(true); await Frames(30);
        bool sneak = P.Movement.IsCrouching && Near(P.NoiseRadius, StealthTuning.NoiseCrouch, 0.05f) && P.Hud.StealthText.Contains("CROUCH");
        P.DebugCrouch(false); await Frames(20);
        bool noiseBack = !P.Movement.IsCrouching && P.NoiseRadius > StealthTuning.NoiseCrouch;
        ReleaseAll(); await Frames(10);
        Check(runNoise > 0f && keyQuiet && sneak && noiseBack,
            "Prologue crouch-sneak: Left Ctrl does not silence the kid. Crouch does, at the 2 m tier. Standing brings the noise back. Reversed by Oriid direct, Nov 14, 2026.",
            $"run {runSp:0.00} m/s noise {runNoise:0.0}; key stays loud={keyQuiet}; crouch={sneak} hud='{P.Hud.StealthText}'; stood={noiseBack}");
        // F while hidden is no longer anything (no breath) - it's the 'no powers' refusal; no meter exists
        await Place(fount.GlobalPosition + Vector3.Up * 0.05f, 0f, 6);
        P.DebugCrouch(true); await Frames(6);
        int cref = P.ChildRefusals, ht0 = pd.HitsTaken;
        await TapF(); await Frames(5);
        bool noMeter = typeof(StealthTuning).GetField("BreathMax") == null && typeof(PlayerController).GetProperty("Breath") == null
            && !AudioCatalog.Tones.ContainsKey("breath_gasp");
        Check(P.Hidden && P.ChildRefusals == cref + 1 && pd.HitsTaken == ht0 && noMeter,
            "v5.5.1 H1b. Held breath is gone: no Breath meter, no gasp, no out-of-breath hit; F / LB while hidden is just the 'no powers' refusal (F stays the grab skill check)",
            $"hidden={P.Hidden} refusals +{P.ChildRefusals - cref} hits +{pd.HitsTaken - ht0} no breath code={noMeter}");
        ReleaseAll();

        // inspection: the Thrall heard something near the spot, checks it; a kid not keeping the stealth hold is pulled out (a hit)
        StealthTuning.ForceInspect = true; GrabRules.ForceStun = false; GrabRules.ForceBite = false;
        async Task<(bool picked, bool found, bool hit, bool dragged, bool cleared, bool hidden, bool backToTask)> Inspect(bool holdStealth, float holdFor = -1f)
        {
            pd.DebugSetHits(3);
            for (int i = 0; i < 300 && (pd.Failing || pd.Invulnerable); i++) await Frame();
            bt.ResetToLoop();
            FreezeAllBut(pd, bt);
            ReleaseAll();
            await Place(fount.GlobalPosition + Vector3.Up * 0.05f, 0f, 4);
            P.DebugCrouch(true); await Frames(6);
            bt.GlobalPosition = fount.GlobalPosition + new Vector3(5.5f, 0.05f, 0f); bt.LinearVelocity = Vector3.Zero;
            bt.Sense.Reset(); bt.Enter(AiState.Patrol); bt.Freeze_(true);
            await Frames(3);
            bt.Freeze_(false);
            int hits0 = pd.HitsTaken, drag0 = P.DraggedOut, finds0 = bt.InspectFinds, clr0 = bt.InspectionsCleared;
            WorldNoise.Emit(GetTree(), fount.GlobalPosition + new Vector3(1.8f, 0f, 0f), StealthTuning.RockNoiseRadius, "rock");
            await Frames(2);
            bool picked = bt.InspectTarget == fount;
            bool hit = false;
            for (int i = 0; i < 600; i++)
            {
                await Frame();
                if (holdStealth && (bt.InspectLooking || Flat(bt.GlobalPosition - fount.GlobalPosition).Length() < 3f)) Input.ActionPress(InputActions.Stealth);
                if (pd.HitsTaken > hits0) { hit = true; break; }
                if (bt.InspectionsCleared > clr0) break;
            }
            await Frames(3);
            bool res = bt.InspectFinds > finds0, dragged = P.DraggedOut > drag0 && !P.Hidden, cleared = bt.InspectionsCleared > clr0;
            bool hiddenEnd = P.Hidden;
            for (int i = 0; i < 400 && bt.NoiseActive; i++) await Frame();   // the 4 s look-around ends
            bool back = !bt.NoiseActive && bt.State != AiState.Chase && bt.State != AiState.Windup && pd.HitsTaken == hits0 && P.Hidden;
            ReleaseAll();
            return (picked, res, hit, dragged, cleared, hiddenEnd, back);
        }
        var noStealth = await Inspect(false);
        Check(noStealth.picked && !noStealth.found && !noStealth.hit && !noStealth.dragged && noStealth.cleared && noStealth.hidden && noStealth.backToTask,
            "v5.5 H2 (v5.5.1 canon). A noise-only Thrall walks up and checks the hide spot, but the kid hidden WITHOUT the stealth hold stays safe: no find, no pull-out, no hit; it searches 4 s and goes back to its task",
            $"picked spot={noStealth.picked} found={noStealth.found} hit={noStealth.hit} dragged out={noStealth.dragged} cleared={noStealth.cleared} still hidden={noStealth.hidden} back to task={noStealth.backToTask} state={bt.State}");
        int sh1 = P.StealthHolds;
        var held = await Inspect(true);
        Check(held.picked && !held.found && !held.hit && held.cleared && held.hidden && P.StealthHolds == sh1,
            "v5.5 H3. Holding Left Ctrl through a noise-only check still leaves the kid safe, and it is not a silent hold",
            $"picked={held.picked} found={held.found} hit={held.hit} cleared={held.cleared} holds={P.StealthHolds - sh1}");
        // no timer: hold it hidden for 6 s with a Thrall 2 m away - nothing runs out, no hit
        pd.DebugSetHits(3);
        for (int i = 0; i < 300 && (pd.Failing || pd.Invulnerable); i++) await Frame();
        FreezeAllBut(pd);
        ReleaseAll();
        await Place(fount.GlobalPosition + Vector3.Up * 0.05f, 0f, 4);
        P.DebugCrouch(true); await Frames(6);
        bt.GlobalPosition = fount.GlobalPosition + new Vector3(2.2f, 0.05f, 0f); bt.LinearVelocity = Vector3.Zero; bt.Sense.Reset(); bt.Enter(AiState.Patrol); bt.Freeze_(true);
        int ht1 = pd.HitsTaken, dr1 = P.DraggedOut;
        Input.ActionPress(InputActions.Stealth);
        await Frames((int)(6 * hz));
        bool noTimer = pd.HitsTaken == ht1 && P.DraggedOut == dr1 && P.Hidden && !P.StealthHeld && P.NoiseRadius == 0f;
        ReleaseAll(); bt.Freeze_(false); await Frames(3);
        Check(noTimer, "v5.5.1 H4. The stealth hold has no timer: held 6 s while hidden with a Thrall 2 m away - still hidden, silent, no hit, no pull-out",
            $"hits +{pd.HitsTaken - ht1} dragged +{P.DraggedOut - dr1} hidden={P.Hidden}");
        // v5.5.1 canon: only a Thrall that SAW the kid go into the hide spot pulls them out (also with stealth held)
        StealthTuning.ForceInspect = false;
        pd.DebugSetHits(3);
        for (int i = 0; i < 300 && (pd.Failing || pd.Invulnerable || P.Stunned); i++) await Frame();
        FreezeAllBut(pd, bt);
        ReleaseAll();
        var outside5 = fount.GlobalPosition + new Vector3(fount.Radius + 1.2f, 0.05f, 0f);
        await Place(outside5, 0f, 4);
        bt.ResetToLoop();
        bt.GlobalPosition = fount.GlobalPosition + new Vector3(fount.Radius + 6f, 0.05f, 0f); bt.LinearVelocity = Vector3.Zero;
        bt.Target = P; bt.Sense.Reset(); bt.Sense.Awareness = 1f; bt.Sense.LastKnown = outside5; bt.Sense.HasLastKnown = true; bt.Sense.SinceSeen = 0f;
        bt.Enter(AiState.Chase);
        for (int i = 0; i < 60 && !bt.Sense.Sees; i++) await Frame();
        bt.Freeze_(true);
        bool saw5 = bt.Sense.Sees;
        P.Movement.Teleport(fount.GlobalPosition + Vector3.Up * 0.05f, 0f);
        await Frames(2); P.DebugCrouch(true); await Frames(3);
        Input.ActionPress(InputActions.Stealth);
        bt.Freeze_(false);
        await Frames(4);
        bool remembered5 = P.Hidden && bt.Sense.SawHide == fount;
        int h5 = pd.HitsTaken, po5 = bt.PullOuts, dr5 = P.DraggedOut;
        await WaitRun(pd, 400, () => pd.HitsTaken > h5);
        bool pulled5 = pd.HitsTaken == h5 + 1 && bt.PullOuts == po5 + 1 && P.DraggedOut == dr5 + 1;
        ReleaseAll(); await Frames(3);
        Check(saw5 && remembered5 && pulled5,
            "v5.5.1 H6 (canon). A Thrall that SAW the kid go into the hide spot pulls them out (1 hit) - stealth held or not; that is the only way out of a hide spot",
            $"saw={saw5} remembered spot={remembered5} pulled out +{bt.PullOuts - po5} hits +{pd.HitsTaken - h5} dragged +{P.DraggedOut - dr5}");
        StealthTuning.ForceInspect = true;
        // adult: Left Ctrl = slowed + silent (the old Walk is folded in) - covered by the adult movement check ('Adult stealth hold')
        pd.Stop(); await Frames(3);

        // every Thrall type can inspect (flag); handlers never do
        var kinds = new[] { "thrall", "thrall_warden", "thrall_pack", "thrall_hulk", "handler" };
        var tests = new List<string>();
        bool allInspect = true;
        int k = 0;
        foreach (var id in kinds)
        {
            var e = EnemyAI.Spawn(_main, id, fount.GlobalPosition + new Vector3(4f, 0.05f, 2f * k++), 0f);
            e.Target = null;
            await Frames(10);
            WorldNoise.Emit(GetTree(), fount.GlobalPosition + new Vector3(1f, 0f, 0f), StealthTuning.RockNoiseRadius, "rock");
            await Frames(2);
            bool insp = e.InspectTarget == fount;
            tests.Add($"{id}={insp}");
            allInspect &= id == "handler" ? !insp : insp;
            e.QueueFree();
            await Frames(2);
        }
        Check(allInspect && StealthTuning.AllThrallsInspect,
            "v5.5 H5. Every Thrall type can inspect a hide spot (v5.5.1: a check never finds a kid it didn't see hide); handlers don't",
            string.Join("  ", tests));
        StealthTuning.ForceInspect = null; GrabRules.Reset();

        // ================================================================ 6. corpse weapon (Oriid; Dark Cloud 2 style)
        GameSettings.ResetDefaults();
        pd.Start(intro: false); await Frames(3); await WaitGrace(pd);
        FreezeAllBut(pd);
        var corpse = pd.Corpse;
        var cpA = pd.Checkpoints["Checkpoint_PlazaStart"]; var cpB = pd.Checkpoints["Checkpoint_PrologueCP1"];
        float along = corpse != null ? Flat(corpse.GlobalPosition - cpA).Dot(Flat(cpB - cpA)) / Flat(cpB - cpA).LengthSquared() : -1f;
        bool noBladeYet = !P.HasBlade;
        if (corpse != null) await Place(corpse.GlobalPosition + Flat(corpse.BladePos - corpse.GlobalPosition) + new Vector3(0.5f, 0.05f, 0.5f), 0f, 6);
        string bPrompt = P.BladePrompt;
        await Tap(InputActions.Use, 2); await Frames(3);
        bool took = P.HasBlade && corpse != null && corpse.BladeTaken && pd.Tutorial == BladeTutorialStep.Attack && P.Hud.TutorialText.Length > 0;
        Check(corpse != null && along > 0.25f && along < 0.85f && noBladeYet && bPrompt.Length > 0 && took && ItemDatabase.Get(ItemDatabase.GuardBlade) != null,
            "v5.5 B1. Corpse weapon: a fallen King's Guard lies beside the path before CP1; E / X takes its knight's sword (an existing item) and starts the tutorial",
            $"corpse at {along:0.00} of start->CP1, prompt='{bPrompt}', has blade={P.HasBlade}, tutorial={pd.Tutorial}, hud='{P.Hud.TutorialText}'");

        // tutorial: swing -> hold block -> a lone Warden: block its lunge -> timed block (parry) -> drive it off
        await Tap(InputActions.ChildAttack, 2); await Frames(30);
        bool stepBlock = pd.Tutorial == BladeTutorialStep.Block;
        Input.ActionPress(InputActions.Block); await Frames(40 + (int)(Constants.GuardToggleHold * 60));   // v5.7: 0.5 s hold = Defense, then the hold guards
        bool slowBlock = P.IsBlocking && P.Movement.SpeedMultiplier < StealthTuning.ChildSpeedMult * 0.6f;
        Input.ActionRelease(InputActions.Block); await Frames(2);
        var tw = pd.TutorialThrall;
        bool spawned = pd.Tutorial == BladeTutorialStep.BlockLunge && tw != null && tw.Kind == EnemyAI.ThrallKind.Warden;
        FreezeAllBut(pd);
        var fwdK = -P.GlobalBasis.Z; fwdK.Y = 0f; fwdK = fwdK.Normalized();
        if (tw != null) { tw.GlobalPosition = P.GlobalPosition + fwdK * 1.4f + Vector3.Up * 0.05f; tw.LinearVelocity = Vector3.Zero; }
        int bl0 = pd.Blocks, ht2 = pd.HitsTaken;
        Input.ActionPress(InputActions.Block); await Frames(30);
        bool lungeHit = tw != null && pd.DebugLunge(tw);
        await Frames(3);
        bool blockedLunge = !lungeHit && pd.Blocks == bl0 + 1 && pd.HitsTaken == ht2 && pd.Tutorial == BladeTutorialStep.Parry;
        Input.ActionRelease(InputActions.Block); await Frames(6);
        if (tw != null) { tw.GlobalPosition = P.GlobalPosition + fwdK * 1.4f + Vector3.Up * 0.05f; tw.LinearVelocity = Vector3.Zero; }
        int pa0 = pd.Parries;
        Input.ActionPress(InputActions.Block); await Frames(3);
        bool parryHit = tw != null && pd.DebugLunge(tw);
        await Frames(2);
        bool parried = !parryHit && pd.Parries == pa0 + 1 && tw.State == AiState.Staggered && tw.ParriedCount == 1 && pd.Tutorial == BladeTutorialStep.DriveBack;
        Input.ActionRelease(InputActions.Block); await Frames(2);
        Check(spawned && blockedLunge,
            "v5.5 B2. Block: hold RMB / LT (half speed) and a Warden's lunge is negated (no hit), with a small pushback",
            $"step after swing={stepBlock} blocking slow={slowBlock} warden spawned={spawned} lunge hit={lungeHit} blocks +{pd.Blocks - bl0} hits +{pd.HitsTaken - ht2} step={pd.Tutorial}");
        Check(parried,
            $"v5.5 B3. Parry: pressing block within {StealthTuning.ParryWindow} s of the lunge staggers the Warden ({StealthTuning.ParryStagger} s)",
            $"parries +{pd.Parries - pa0} state={tw?.State} step={pd.Tutorial}");
        int ck0 = P.Counters;
        for (int i = 0; i < StealthTuning.TutorialDriveHits; i++)
        {
            if (tw != null && IsInstanceValid(tw) && !tw.Health.IsDead) { tw.GlobalPosition = P.GlobalPosition + fwdK * 1.2f + Vector3.Up * 0.05f; tw.LinearVelocity = Vector3.Zero; }
            await Tap(InputActions.ChildAttack, 2); await Frames(30);
        }
        bool done = pd.TutorialComplete && P.HasBlade && P.Hud.TutorialText.Contains("keep the knight's sword");
        bool countered = P.Counters == ck0 + 1;
        await Frames(170);
        bool gone = tw == null || !IsInstanceValid(tw) || !pd.Thralls.Contains(tw);
        Check(stepBlock && slowBlock && done && gone && countered,
            "v5.5 B4 (v5.6). Tutorial completes: attack, block, block a lunge, parry (it's stunned), COUNTER (2x, the Warden survives) + a hit drives it off; the kid keeps the blade",
            $"done={pd.TutorialComplete} keeps blade={P.HasBlade} warden removed={gone} card='{P.Hud.TutorialText}'");

        // control: an unblocked lunge from a path Warden lands; blocked it doesn't (B2 above); Hulk / bite-hold ignore block
        // v5.7: frozen Thralls don't pursue, so the test marks the kid as in combat (context = guard, not stealth) and in Defense
        P.CombatOverride = () => true; P.Combat.SetGuard(Guard.Defense);
        var pw = pd.Thralls.First(x => x.Kind == EnemyAI.ThrallKind.Warden && x != tw);
        FreezeAllBut(pd);
        await Place(P.GlobalPosition + Vector3.Up * 0.05f, 0f, 3);
        fwdK = -P.GlobalBasis.Z; fwdK.Y = 0f; fwdK = fwdK.Normalized();
        pw.GlobalPosition = P.GlobalPosition + fwdK * 1.4f + Vector3.Up * 0.05f; pw.LinearVelocity = Vector3.Zero;
        for (int i = 0; i < 200 && pd.InvulnT > 0f; i++) await Frame();
        bool unblockedLands = pd.DebugLunge(pw);
        for (int i = 0; i < 200 && (pd.InvulnT > 0f || P.Stunned); i++) await Frame();
        pw.GlobalPosition = P.GlobalPosition + fwdK * 1.4f + Vector3.Up * 0.05f;
        Input.ActionPress(InputActions.Block); await Frames(30);
        bool blockedPath = !pd.DebugLunge(pw);
        var pk = pd.Thralls.First(x => x.Kind == EnemyAI.ThrallKind.PackHunter);
        pk.GlobalPosition = P.GlobalPosition + fwdK * 1.4f + Vector3.Up * 0.05f; pk.LinearVelocity = Vector3.Zero;
        int grB = pd.Grabs, bl1 = pd.Blocks;
        pd.DebugAttack(pk, ThrallAttack.BiteHold); await Frames(2);
        bool biteThrough = pd.Grabs == grB + 1 && pd.Blocks == bl1;
        Input.ActionRelease(InputActions.Block);
        pd.Stop(); await Frames(3);
        pd.Start(intro: false); await Frames(3); await WaitGrace(pd);
        FreezeAllBut(pd);
        await Place(pd.Corpse.GlobalPosition + Flat(pd.Corpse.BladePos - pd.Corpse.GlobalPosition) + new Vector3(0.5f, 0.05f, 0.5f), 0f, 6);
        await Tap(InputActions.Use, 2); await Frames(3);
        var hk2 = pd.Thralls.First(x => x.Kind == EnemyAI.ThrallKind.Hulk);
        fwdK = -P.GlobalBasis.Z; fwdK.Y = 0f; fwdK = fwdK.Normalized();
        hk2.GlobalPosition = P.GlobalPosition + fwdK * 1.6f + Vector3.Up * 0.05f; hk2.LinearVelocity = Vector3.Zero;
        Input.ActionPress(InputActions.Block); await Frames(30);
        int hkK0 = pd.HulkKills;
        bool blkBefore = P.IsBlocking && P.HasBlade;
        pd.DebugAttack(hk2, ThrallAttack.Lunge); await Frames(2);
        bool hulkThrough = pd.Failing && pd.HulkKills == hkK0 + 1;
        Input.ActionRelease(InputActions.Block);
        Check(unblockedLands && blockedPath && biteThrough && blkBefore && hulkThrough,
            "v5.5 B5. Block only works on a lunge: unblocked it lands, blocked it doesn't; a Hulk strike (instant death) and a Pack Hunter bite-hold go straight through",
            $"unblocked lands={unblockedLands} blocked={blockedPath} bite grabs through block={biteThrough} hulk kills through block={hulkThrough}");
        // v5.5 item 6 (Oriid, unchanged): a Hulk can kill a stunned kid
        await WaitRun(pd, 300, () => !pd.Failing); await Frames(3);
        FreezeAllBut(pd);
        for (int i = 0; i < 300 && pd.InvulnT > 0f; i++) await Frame();
        P.Stun(GrabRules.ChildStunTime); await Frames(2);
        int hkK1 = pd.HulkKills;
        pd.DebugAttack(hk2, ThrallAttack.Grab); await Frames(2);
        Check(pd.Failing && pd.HulkKills == hkK1 + 1,
            "v5.5 B6. A Hulk can kill a stunned kid (instant game over, as before)",
            $"hulk kills +{pd.HulkKills - hkK1} reason='{pd.LastFailReason}'");
        await WaitRun(pd, 300, () => !pd.Failing); await Frames(3);

        // the kid can fight off ONE Hunter / Warden: a Pack Hunter dies in 4 blade hits, a Warden is driven back / staggered
        if (!P.HasBlade) P.Inventory.TryAdd(ItemDatabase.Create(ItemDatabase.GuardBlade));
        EquipBladeRight();
        P.CombatOverride = () => true; P.Combat.SetGuard(Guard.Defense);
        FreezeAllBut(pd);
        await Place(P.GlobalPosition + Vector3.Up * 0.05f, 0f, 3);
        fwdK = -P.GlobalBasis.Z; fwdK.Y = 0f; fwdK = fwdK.Normalized();
        var hunter = pd.Thralls.First(x => x.Kind == EnemyAI.ThrallKind.PackHunter && x.State != AiState.Dead);
        int hitsToKill = 0; bool aliveAt3 = false;
        for (int i = 0; i < 6 && hunter.State != AiState.Dead; i++)
        {
            hunter.GlobalPosition = P.GlobalPosition + fwdK * 1.2f + Vector3.Up * 0.05f; hunter.LinearVelocity = Vector3.Zero;
            await Tap(InputActions.ChildAttack, 2); await Frames(30);
            hitsToKill++;
            if (hitsToKill == 3) aliveAt3 = hunter.State != AiState.Dead;
        }
        var wd = pd.Thralls.First(x => x.Kind == EnemyAI.ThrallKind.Warden && x.State != AiState.Dead);
        wd.Freeze_(false); wd.Target = null; wd.Enter(AiState.Idle);
        wd.GlobalPosition = P.GlobalPosition + fwdK * 1.2f + Vector3.Up * 0.05f; wd.LinearVelocity = Vector3.Zero;
        await Frames(3);
        var wd0 = wd.GlobalPosition; int ws0 = wd.BladeStruckCount;
        await Tap(InputActions.ChildAttack, 2); await Frames(8);
        bool wardenStag = wd.State == AiState.Staggered;
        await Frames(12);
        float pushed = Flat(wd.GlobalPosition - P.GlobalPosition).Length() - Flat(wd0 - P.GlobalPosition).Length();
        Check(hunter.State == AiState.Dead && hitsToKill == 4 && aliveAt3 && wd.BladeStruckCount == ws0 + 1 && (pushed > 0.3f || wardenStag),
            "v5.5 B7. With the blade the kid can fight off a single Thrall: a Pack Hunter dies in 4 hits, a Warden is staggered / driven back (and see B8: it can be killed)",
            $"hunter dead after {hitsToKill} hits (alive at 3={aliveAt3}); warden struck={wd.BladeStruckCount - ws0} staggered={wardenStag} pushed {pushed:0.00} m");

        // v5.5.1 (Oriid): the blade can KILL a lone Warden. Defense keeps its reduction; a parry breaks its guard for
        // WardenGuardBreakTime, and 5 clean hits (52 each) kill it. A Hulk takes nothing.
        var w8 = EnemyAI.Spawn(_main, "thrall_warden", P.GlobalPosition + fwdK * 1.2f + Vector3.Up * 0.05f, 0f);
        w8.Blind = true; w8.Freeze_(true);
        await Frames(4);
        w8.DebugSetStance(EnemyAI.WardenStance.Defense);
        float hpA = w8.Health.Current;
        await Tap(InputActions.ChildAttack, 2); await Frames(30);
        float defDmg = hpA - w8.Health.Current;
        w8.Health.SetCurrent(w8.Health.MaxHealth);
        w8.Freeze_(false);
        int clean = 0; bool guardStayedDown = true; bool aliveAt4 = false;
        for (int i = 0; i < 10 && w8.State != AiState.Dead && !w8.Health.IsDead; i++)
        {
            if (w8.GuardBrokenT <= 0.6f) w8.GuardBrokenT = StealthTuning.WardenGuardBreakTime;   // guard down without a parry (clean hits only; counters: v5.6 W tests)
            await Frames(1);
            w8.GlobalPosition = P.GlobalPosition + fwdK * 1.2f + Vector3.Up * 0.05f; w8.LinearVelocity = Vector3.Zero;
            await Tap(InputActions.ChildAttack, 2); await Frames(14);
            if (w8.Stance == EnemyAI.WardenStance.Defense && !w8.Health.IsDead) guardStayedDown = false;
            await Frames(16);
            clean++;
            if (clean == StealthTuning.BladeHitsToKillWarden - 1) aliveAt4 = !w8.Health.IsDead;
        }
        bool wardenDead = w8.Health.IsDead || w8.State == AiState.Dead;
        // a Hulk: no damage at all
        var hk8 = EnemyAI.Spawn(_main, "thrall_hulk", P.GlobalPosition + fwdK * 1.2f + Vector3.Up * 0.05f, 0f);
        hk8.Blind = true; hk8.Freeze_(true);
        await Frames(4);
        float hkHp = hk8.Health.Current;
        await Tap(InputActions.ChildAttack, 2); await Frames(30);
        bool hulkUnhurt = hk8.Health.Current == hkHp && P.LastBladeTarget == hk8;
        hk8.QueueFree(); if (IsInstanceValid(w8)) w8.QueueFree();
        Check(wardenDead && clean == StealthTuning.BladeHitsToKillWarden && aliveAt4 && guardStayedDown
              && Near(defDmg, StealthTuning.BladeDamage * StealthTuning.BladeWardenMult * StealthTuning.WardenDefenseDamageMult, 0.5f) && hulkUnhurt,
            "v5.5.1 B8. The blade can kill a lone Warden: Defense still cuts a hit to x0.35 (18 dmg); a parry breaks its guard for 1.5 s and 5 clean hits (52) kill it. A Hulk takes no blade damage",
            $"defense hit {defDmg:0.0}; dead after {clean} clean hits (alive at 4={aliveAt4}) guard stayed down={guardStayedDown}; hulk unhurt={hulkUnhurt}");

        // v5.5.1 (Oriid): parry window 0.2 s on Harsh, 0.3 s on Easier; a parry stuns, then the counter kills (Hunter or Warden)
        _b9 = "";
        async Task<(bool parried, bool killed, bool countered, float hp)> ParryTrial(string id, Difficulty mode, int leadFrames)
        {
            StealthTuning.Mode = mode;
            pd.DebugSetHits(StealthTuning.ChildMaxHits);
            FreezeAllBut(pd); GrabRules.ForceStun = false;
            for (int i = 0; i < 400 && (pd.Failing || pd.Invulnerable || P.Stunned || P.StaggerT > 0f || pd.Grabbed); i++) await Frame();
            var th = EnemyAI.Spawn(_main, id, P.GlobalPosition + fwdK * 1.3f + Vector3.Up * 0.05f, 0f);
            th.Blind = true; th.Freeze_(true);
            await Frames(3);
            int pa = pd.Parries, kills = P.CounterKills, ctr = P.Counters;
            Input.ActionPress(InputActions.Block); await Frames(leadFrames);
            _b9 += $" [{mode} lead {leadFrames}f since={P.SinceBlockPress:0.000} blocking={P.IsBlocking} stun={P.Stunned} stag={P.StaggerT:0.00} win={StealthTuning.ParryWindow}";
            int bl9 = pd.Blocks;
            pd.DebugLunge(th);
            _b9 += $" blocks+{pd.Blocks - bl9} parries+{pd.Parries - pa} state={th.State}]";
            await Frames(2);
            bool par = pd.Parries == pa + 1 && th.State == AiState.Staggered;
            Input.ActionRelease(InputActions.Block); await Frames(2);
            th.GlobalPosition = P.GlobalPosition + fwdK * 1.2f + Vector3.Up * 0.05f; th.LinearVelocity = Vector3.Zero;
            await Tap(InputActions.ChildAttack, 2); await Frames(30);
            bool kill = P.CounterKills == kills + 1 && (th.Health.IsDead || th.State == AiState.Dead);
            bool ctrd = P.Counters == ctr + 1; float hpLeft = th.Health.Current;
            if (IsInstanceValid(th)) th.QueueFree();
            await Frames(2);
            return (par, kill, ctrd, hpLeft);
        }
        float hz2 = Engine.PhysicsTicksPerSecond;
        int lead = Mathf.RoundToInt(0.25f * hz2);   // block pressed 0.25 s before the lunge: outside Harsh's 0.2, inside Easier's 0.3
        var harshLate = await ParryTrial("thrall_warden", Difficulty.Harsh, lead);
        var easyLate = await ParryTrial("thrall_warden", Difficulty.Easier, lead);
        var harshTight = await ParryTrial("thrall_pack", Difficulty.Harsh, Mathf.RoundToInt(0.1f * hz2));
        StealthTuning.Mode = Difficulty.Harsh; GrabRules.Reset();
        bool windows = Near(StealthTuning.Difficulties[0].ParryWindow, 0.2f, 0.001f) && Near(StealthTuning.Difficulties[1].ParryWindow, 0.3f, 0.001f);
        Check(windows && !harshLate.parried && easyLate.parried && easyLate.countered && !easyLate.killed && harshTight.parried && harshTight.killed,
            "v5.5.1 B9 (v5.6). Parry window 0.2 s on Harsh, 0.3 s on Easier (a block 0.25 s early parries only on Easier); a parry stuns, the counter lands on a Warden (not a kill, v5.6) and kills a Pack Hunter in one hit",
            $"windows ok={windows}; 0.25 s early: Harsh parry={harshLate.parried}, Easier parry={easyLate.parried} countered={easyLate.countered} warden killed={easyLate.killed} hp={easyLate.hp:0}; Harsh 0.1 s Pack Hunter parry={harshTight.parried} counter-kill={harshTight.killed}" + _b9);
        pd.DebugSetHits(StealthTuning.ChildMaxHits);
        P.CombatOverride = null; P.Combat.SetGuard(Guard.Offense);

        // climbables on the Festival route: the kid climbs the route crate
        var climbs = pd.RouteClimbables.Where(c => IsInstanceValid(c)).ToList();
        bool climbOk = false; string climbInfo = "";
        var rc = climbs.FirstOrDefault(c => c.Name.ToString().StartsWith("RouteCrate"));
        if (rc != null)
        {
            FreezeAllBut(pd);
            float ch = ((BoxShape3D)rc.GetChild<CollisionShape3D>(0).Shape).Size.Y;
            var baseY = rc.GlobalPosition.Y - ch * 0.5f;
            await Place(new Vector3(rc.GlobalPosition.X, baseY + 0.05f, rc.GlobalPosition.Z + 0.95f), 0f, 10);
            int mc1 = P.Movement.MantleCount; float topY = -9f;
            Input.ActionPress(InputActions.MoveForward); await Frames(2);
            await Tap(InputActions.Jump, 2);
            for (int i = 0; i < 80; i++)
            {
                await Frame();
                if (P.Movement.MantleCount > mc1 && P.Movement.State != MoveState.Mantle) Input.ActionRelease(InputActions.MoveForward);
                topY = Mathf.Max(topY, P.GlobalPosition.Y - baseY);
            }
            ReleaseAll(); await Frames(5);
            climbOk = P.Movement.MantleCount == mc1 + 1 && topY > ch - 0.1f;
            climbInfo = $"crate h {ch:0.0} m: mantles +{P.Movement.MantleCount - mc1}, feet reached {topY:0.00} m [phase={pd.Phase} stun={P.Stunned} stag={P.StaggerT:0.0} grab={pd.Grabbed} cut={P.CutsceneLock} y={P.GlobalPosition.Y:0.00} baseY={baseY:0.00}]";
        }
        bool heights = climbs.Count == 2 && climbs.All(c => ((BoxShape3D)c.GetChild<CollisionShape3D>(0).Shape).Size.Y <= StealthTuning.ChildLedgeReach);
        Check(heights && climbOk,
            "v5.5 C6. Festival route climbables: a 1.0 m crate and a 1.1 m low wall beside the main path (StealthTuning.RouteClimbAt); the kid climbs up (Space at the ledge)",
            $"{climbs.Count} placed ({string.Join(", ", climbs.Select(c => c.Name))}); {climbInfo}");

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
        Check(lampVals && flick && jitter && StealthTuning.LampLuminousColor == "#FFE296" && StealthTuning.LampLuminousEnergy == 1.6f && StealthTuning.LampLuminousRange == 7f,
            "v5.5 L3. Lamp light values (Framer): gas lamp #FFB866, 1.2, 5 m, gentle flicker; cracked jitters 30-90 %; shattered flashes, sparks, then dark; Luminous lamp values (#FFE296, 1.6, 7 m) in tuning",
            $"gas values={lampVals} flicker {fMin:0.00}-{fMax:0.00} cracked {jMin:0.00}-{jMax:0.00}");
        pd.Stop(); await Frames(3);
        pd.Start(intro: false); await Frames(2);
        bool repaired = lamp == null || !lamp.Broken;
        pd.Stop(); await Frames(3);
        Check(repaired, "v5.5 L2. Broken lamps are restored when a new run starts", $"lamp broken after restart={!repaired}");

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

        // ================================================================ 11. no adult test gear on the kid
        P.Inventory.LoadDebugKit(); await Frames(2);
        int kitItems = P.Inventory.Items.Count + (P.Inventory.LeftHand != null ? 1 : 0) + (P.Inventory.RightHand != null ? 1 : 0) + (P.Inventory.EquippedMagazine != null ? 1 : 0);
        var kitWeapon = P.Inventory.EquippedWeapon;
        pd.Start(intro: false); await Frames(4);
        bool bare = P.Inventory.Items.Count == 0 && P.Inventory.LeftHand == null && P.Inventory.RightHand == null && P.Inventory.EquippedMagazine == null;
        bool hudBare = !P.Hud.AdultGearVisible && P.Hud.PipText.Length > 0;
        int stashedGear = pd.AdultGearStashed;
        pd.Stop(); await Frames(3);
        bool back = P.Inventory.EquippedWeapon == kitWeapon && P.Inventory.Items.Count + (P.Inventory.LeftHand != null ? 1 : 0) + (P.Inventory.RightHand != null && P.Inventory.RightHand != P.Inventory.LeftHand ? 1 : 0) + (P.Inventory.EquippedMagazine != null ? 1 : 0) >= kitItems - 1;
        P.DebugUi.SetChildMode(false); await Frames(2);
        Check(bare && hudBare && stashedGear > 0 && back && P.Hud.AdultGearVisible,
            "v5.5 A1. Festival run: the kid carries none of the adult test gear (weapon, magazines, foci) and the adult HUD (vitals, pairs, hands) is hidden; it all comes back on Stop",
            $"kit items={kitItems} stashed={stashedGear} kid bare={bare} hud hidden={hudBare} back={back} adult hud back={P.Hud.AdultGearVisible}");
        P.Inventory.LoadDefault(); await Frames(2);
        pd.Start(intro: false); await Frames(4);
        pd.Stop(); await Frames(3);
        bool cleaverOnly = P.Inventory.LeftHand?.Def.Id == ItemDatabase.StreetCleaver && P.Inventory.RightHand == null && P.Inventory.EquippedMagazine == null
            && P.Inventory.Items.Count == 0 && P.Inventory.CountOf(ItemDatabase.CrystalKinetic) == 0 && P.Inventory.CountOf(ItemDatabase.EchoVial) == 0
            && P.Inventory.CountOf(ItemDatabase.FestivalSkewers) == 0 && P.Inventory.CountOf(ItemDatabase.ShadowNeedle) == 0;
        P.DebugUi.SetChildMode(false); await Frames(2);
        Check(cleaverOnly,
            "Festival Stop restores the Cleaver-only pack it set aside, and does not load the debug kit",
            $"L={P.Inventory.LeftHand?.Def.Id} mag={P.Inventory.EquippedMagazine?.Def.Id} grid={P.Inventory.Items.Count} crystal={P.Inventory.CountOf(ItemDatabase.CrystalKinetic)} vials={P.Inventory.CountOf(ItemDatabase.EchoVial)}");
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
        string winTitle = GetWindow().Title;
        bool working = GameTitle.Name == "Dawn of Romance" && winTitle.Contains(GameTitle.Name) && P.Hud.TitleText.Contains(GameTitle.Name.ToUpperInvariant());
        Check(noVessel && working && P.Hud.TitleText.Contains(GameTitle.Build) && winTitle.Contains(GameTitle.Build) && readme.Contains("v5.7") && readme.Contains("v5.7_Demo_Notes"),
            "v5.5 V1 (v5.7). Version v5.7 everywhere (HUD, window, README); player-facing working title 'Dawn of Romance' (one constant, GameTitle) in the window and HUD; nothing is called Vessel",
            $"window='{winTitle}' hud='{P.Hud.TitleText}'");
        GameSettings.ResetDefaults();
        ReleaseAll();
        await Frames(3);
    }
}
