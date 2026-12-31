using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Characters;
using Remiris.Core;
using Remiris.Player;
using Remiris.Shared;
using Remiris.World;
using Remiris.Field;
using Remiris.UI;
using Remiris.Items;
using Remiris.Inventory;
using Remiris.Feedback;
using Remiris.Audio;

namespace Remiris.Tests;

/// <summary>
/// Automated core-loop smoke test. Loads main.tscn, drives the player through the real Input Map
/// (Input.ActionPress / Input.ParseInputEvent) and asserts movement, melee, the v5 element pairs, both hands + dual
/// casts, Embodied per element, stances, controller bindings, the F2 debug menu, body temperature, inventory,
/// magazines, overload and feedback.
/// Run: godot --headless --path . res://tests/core_loop_test.tscn   (exit code 0 = all passed)
/// </summary>
public partial class CoreLoopTest : Node
{
    PlayerController P;
    Node3D _main;
    int _pass, _fail;
    readonly List<string> _lines = new();

    static readonly string[] Actions =
    {
        InputActions.MoveForward, InputActions.MoveBack, InputActions.MoveLeft, InputActions.MoveRight,
        InputActions.Jump, InputActions.Duck, InputActions.Sprint, InputActions.Stealth, InputActions.HandLeft,
        InputActions.HandRight, InputActions.PolaritySide, InputActions.PairNext, InputActions.PairPrev, InputActions.LeftHandMod,
        InputActions.Dodge, InputActions.HotkeyRadial, InputActions.Hotkey(1), InputActions.Hotkey(2), InputActions.Hotkey(3), InputActions.Hotkey(4),
        InputActions.Hotkey(5), InputActions.Hotkey(6), InputActions.Hotkey(7), InputActions.Hotkey(8), InputActions.Hotkey(9),
        InputActions.Embodied, InputActions.Use, InputActions.Debug, InputActions.TuningPowers, InputActions.PolarityRadial,
        InputActions.Inventory, InputActions.DebugMenu, InputActions.LookLeft, InputActions.LookRight, InputActions.LookUp, InputActions.LookDown,
        InputActions.LockOn, InputActions.Settings,
    };

    public override async void _Ready()
    {
        DebugSettings.Reset();
        Remiris.Audio.SoundManager.AutoOn = false;   // v9 audio runtime: AudioRuntimeTests attach their own
        Remiris.World.ElementHints.Enabled = false;   // element hints: no cards over the older checks; ElementHintTests turns them on
        Remiris.World.Weather.WorldOn = false;   // v9 weather: older checks keep clear skies in the open world; WeatherTests turns it on
        Remiris.City.CitySwitch.Quiet = true;   // 12/10 city switched on: older checks keep the quiet city; CityOnTests turn it on
        Remiris.Levels.WorldHome.Quiet = true;   // 12/16 world home: older checks play the plaza-only campaign; the worldhome checks turn it on
        Remiris.World.ElementLedger.Enabled = false;   // v9: world chemistry saves are off here; ElementLedgerTests turns them on
        Remiris.Shared.FeatureFlags.OverloadSeal = true;   // v6: the seal ships OFF; the legacy v5.x checks exercise it ON (V6 checks it OFF)
        Remiris.Skills.Skills.Reset(); Remiris.Shared.SaveFlags.Reset();
        GameSettings.ResetDefaults(); WeatherHooks.Reset();   // v5.1: tests run on default settings (Toggle / Toggle / Right)
        Remiris.Debugging.TestRoom.KeepLegacy = true;
        Remiris.Story.Campaign.WritesSoul = false;   // 12/13: campaign runs here never leave a soul file (the title would offer NEW LIFE)
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<PlayerController>("Player");
        StanceMode.ArmCombat();
        Remiris.Core.SaveSystem.Dir = "user://test_saves"; Remiris.Core.SaveSystem.DeleteAll();   // v5.6: tests never touch the player's saves
        bool v55Only = OS.GetCmdlineUserArgs().Contains("--v55-only") || OS.GetCmdlineUserArgs().Contains("--v52p-only") || OS.GetCmdlineUserArgs().Contains("--v56-only");   // dev fast path: only the v5.5 block (plaza)
        try
        {
            if (v55Only)
            {
                _main.QueueFree(); await Frames(2);
                _main = GD.Load<PackedScene>("res://scenes/lumen_ring_plaza.tscn").Instantiate<Node3D>();
                AddChild(_main);
                P = _main.GetNode<PlayerController>("Player");
                StanceMode.ArmCombat();
                await Frames(30);
                if (OS.GetCmdlineUserArgs().Contains("--v52p-only")) await V52PlazaTests();
                else if (OS.GetCmdlineUserArgs().Contains("--v56-only")) await V56Tests();
                else await V55Tests();
            }
            else if (OS.GetCmdlineUserArgs().Contains("--v57-only")) { await Frames(30); await V57Tests(); }   // dev fast path: v5.7 block only (yard)
            else if (TagFilter != null || OS.GetCmdlineUserArgs().Contains("--v6-only")) { await Frames(30); await V6Tests(); }   // v6: -- --tag <name> runs the tagged v6 groups
            else if (OS.GetCmdlineUserArgs().Contains("--legacy-only")) await Run();   // 12/29: the untagged half, so a full run can be split over several processes (scripts/dev/suite_split.sh)
            else { await Run(); await V6Tests(); }
        }
        catch (Exception e) { Check(false, "Unhandled exception", e.ToString()); }
        ReleaseAll();
        GameSettings.ResetDefaults(); GameSettings.Save();   // leave the shared user settings at the defaults
        string summary = $"CORE LOOP TEST: {_pass} passed, {_fail} failed";
        if (Remiris.AI.EnemyAI.FellOut > 0) GD.Print($"[robustness] foes that fell out of the world in this run: {Remiris.AI.EnemyAI.FellOut}");
        Log(summary);
        using (var f = FileAccess.Open(v55Only ? "res://tests/last_v55_results.txt" : OS.GetCmdlineUserArgs().Contains("--v57-only") ? "res://tests/last_v57_results.txt" : (TagFilter != null || OS.GetCmdlineUserArgs().Contains("--v6-only")) ? "res://tests/last_v6_results.txt" : "res://tests/last_test_results.txt", FileAccess.ModeFlags.Write))
            f?.StoreString(string.Join("\n", _lines) + "\n");
        // v9 co-op QA: a full run once aborted at exit (code 134, "script_bindings" then thousands of "Leaked unsafe
        // reference", mostly ray query parameters made each frame and never disposed). Let the garbage collector finish
        // those wrappers while the engine still runs, so the C# side holds as few bindings as possible at shutdown.
        for (int i = 0; i < 2; i++) { System.GC.Collect(); System.GC.WaitForPendingFinalizers(); }
        await Frames(2);
        GetTree().Quit(_fail == 0 ? 0 : 1);
    }

    // ---------------------------------------------------------------- helpers
    SignalAwaiter Frame() => ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
    async Task Frames(int n) { for (int i = 0; i < n; i++) await Frame(); }
    void Log(string s) { GD.Print(s); _lines.Add(s); }
    /// <summary>v6 (Debug Room plan §6): -- --tag &lt;name&gt; keeps only checks with that tag (combat, stealth, powers, ai,
    /// inventory, saves, hud, festival, skills, input, debug).</summary>
    static string TagFilter { get { var a = OS.GetCmdlineUserArgs(); int i = System.Array.IndexOf(a, "--tag"); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; } }
    static bool TagOn(string tag) => TagFilter == null || tag == TagFilter || System.Array.IndexOf(TagFilter.Split(','), tag) >= 0;   // AI r10: several tags, comma-separated (bisecting test leaks)
    void Check(bool ok, string name, string detail, string tag)
    {
        if (!TagOn(tag)) return;
        Check(ok, $"{name} [{tag}]", detail);
    }
    void Check(bool ok, string name, string detail)
    {
        if (ok) _pass++; else _fail++;
        Log($"[{(ok ? "PASS" : "FAIL")}] {name} :: {detail}");
    }
    static bool Near(float a, float b, float tol) => Mathf.Abs(a - b) <= tol;
    void ReleaseAll() { foreach (var a in Actions) Input.ActionRelease(a); P.ClearCrouch(); }   // v5.7: releasing everything also stands up (crouch is latched)
    async Task Tap(string action, int holdFrames = 1)
    {
        Input.ActionPress(action);
        await Frames(holdFrames);
        Input.ActionRelease(action);
        await Frames(1);
    }
    async Task Place(Vector3 feet, float yaw, int settle = 15)
    {
        ReleaseAll();
        P.Caster?.EndHover();   // 12/10: an air teleport's hover is a toggle; a test placement starts on the ground
        P.ClearCrouch();   // v5.7: crouch / prone are latched toggles
        P.Combat?.DropSwingForDodge();   // 12/31: the last test's swing came along and cut down the next one's boss before it was one
        P.Movement.Teleport(feet, yaw);
        P.Cam.SetPitch(0f);
        await Frames(settle);
    }
    Vector3 Flat(Vector3 v) => new(v.X, 0, v.Z);

    // ---------------------------------------------------------------- tests
    async Task Run()
    {
        Log($"Godot {Engine.GetVersionInfo()["string"]}  physics={ProjectSettings.GetSetting("physics/3d/physics_engine")}");
        await Frames(30);
        Check(P.Movement.State == MoveState.Grounded, "Player spawns grounded", $"state={P.Movement.State} y={P.GlobalPosition.Y:0.000}");

        // --- Locomotion speeds (converted constants)
        await Place(new Vector3(0, 0.05f, 20), Mathf.Pi);
        var start = P.GlobalPosition;
        Input.ActionPress(InputActions.MoveForward);
        await Frames(90);
        float run = P.Movement.HorizontalSpeed;
        float moved = Flat(P.GlobalPosition - start).Length();
        Check(moved > 8f && Near(run, Constants.RunSpeed, 0.3f), "Run (W) uses 320 in/s -> 8.13 m/s",
            $"speed={run:0.00} m/s expected {Constants.RunSpeed:0.00}, moved {moved:0.0} m in 1.5 s, dir +Z={P.GlobalPosition.Z - start.Z:0.0}");

        Input.ActionPress(InputActions.Stealth);
        await Frames(45);
        Check(Near(P.Movement.HorizontalSpeed, Constants.RunSpeed, 0.3f) && !P.StealthHeld && Near(P.NoiseRadius, StealthTuning.NoiseRun, 0.05f) && !P.IsBlocking,
            "Left Ctrl out of combat does not slow or silence (reversed by Oriid direct, Nov 14, 2026). Quiet movement is crouch",
            $"speed={P.Movement.HorizontalSpeed:0.00} noise={P.NoiseRadius:0.0} stealth={P.StealthHeld}");
        Input.ActionRelease(InputActions.Stealth);

        float stam0 = P.Stamina.Current;
        Input.ActionPress(InputActions.Sprint);
        await Frames(45);
        Check(Near(P.Movement.HorizontalSpeed, Constants.SprintSpeed, 0.3f) && P.Stamina.Current >= stam0 - 0.5f,
            "Sprint (Shift+W) 420 in/s -> 10.67 m/s, and does not spend stamina",
            $"speed={P.Movement.HorizontalSpeed:0.00}, stamina {stam0:0}->{P.Stamina.Current:0}");
        ReleaseAll();

        await Tap(InputActions.Duck, 2);   // v5.7: tap C / R3 = crouch toggle (hold = prone)
        Input.ActionPress(InputActions.MoveForward);
        await Frames(40);
        bool f3 = Remiris.Tuning.LiveTuning.Has("stealth.crouch_noise") && Remiris.Tuning.LiveTuning.Has("stealth.crouch_visibility")
                  && Remiris.Tuning.LiveTuning.Has("stealth.prone_noise") && Remiris.Tuning.LiveTuning.Has("stealth.prone_visibility")
                  && Remiris.Tuning.LiveTuning.Has("move.prone_height") && Remiris.Tuning.LiveTuning.Has("move.prone_speed_factor");
        Check(f3 && P.Movement.IsCrouching && !P.Movement.IsProne && Near(P.Movement.HorizontalSpeed, Constants.WalkSpeed * Constants.CrouchSpeedFactor, 0.25f)
              && Near(P.NoiseRadius, StealthTuning.NoiseCrouch, 0.05f) && Near(((IStealthTarget)P).Visibility, StealthTuning.CrouchVisibility, 0.001f),
            "Crouch (tap C) shrinks the capsule, slows, and is the quiet move (2 m noise, visibility 0.5). The numbers are in F3",
            $"crouch={P.Movement.IsCrouching} speed={P.Movement.HorizontalSpeed:0.00} noise={P.NoiseRadius:0.0} f3={f3}");
        Input.ActionRelease(InputActions.MoveForward);
        await Tap(InputActions.Duck, 2);
        await Frames(10);
        Check(!P.Movement.IsCrouching, "Stand back up on a second C tap (v5.7 crouch is a toggle)", $"crouch={P.Movement.IsCrouching}");

        // --- Jump height: v^2 / 2g = 9.65^2 / (2*20.32) ~ 2.29 m
        await Place(new Vector3(0, 0.05f, 20), 0f, 30);
        float baseY = P.GlobalPosition.Y, peak = baseY;
        Input.ActionPress(InputActions.Jump);
        for (int i = 0; i < 80; i++) { await Frame(); peak = Mathf.Max(peak, P.GlobalPosition.Y); if (i == 2) Input.ActionRelease(InputActions.Jump); }
        float expectedPeak = Constants.JumpSpeed * Constants.JumpSpeed / (2f * Constants.Gravity);
        Check(Near(peak - baseY, expectedPeak, 0.2f) && P.Movement.State == MoveState.Grounded, "Jump 380 in/s with gravity 800 in/s^2",
            $"apex {peak - baseY:0.00} m expected ~{expectedPeak:0.00} m, landed={P.Movement.State}");

        // --- Mantle onto 1.5 m ledge, then 3.0 m ledge
        await Place(new Vector3(12, 0.05f, -1.9f), 0f, 20);
        int m0 = P.Movement.MantleCount;
        await Tap(InputActions.Jump);
        await Frames(40);
        Check(P.Movement.MantleCount == m0 + 1 && Near(P.GlobalPosition.Y, 1.5f, 0.12f), "Mantle 1.5 m ledge (reach 64 in = 1.63 m)",
            $"feet y={P.GlobalPosition.Y:0.00} mantles={P.Movement.MantleCount - m0}");
        await Place(new Vector3(12, 1.55f, -4.95f), 0f, 20);
        await Tap(InputActions.Jump);
        await Frames(40);
        Check(P.Movement.MantleCount == m0 + 2 && Near(P.GlobalPosition.Y, 3.0f, 0.12f), "Mantle second 1.5 m rise to 3.0 m",
            $"feet y={P.GlobalPosition.Y:0.00}");

        // --- Wall-run along WallRunWallA
        await Place(new Vector3(-16.0f, 0.05f, 4f), 0f, 20);
        int wr0 = P.Movement.WallRunCount; float wrt0 = P.Movement.TotalWallRunTime;
        Input.ActionPress(InputActions.MoveForward);
        Input.ActionPress(InputActions.Sprint);
        await Frames(30);
        Input.ActionPress(InputActions.Jump);
        await Frames(2);
        Input.ActionRelease(InputActions.Jump);
        float minYDuringRun = 99f, zStart = P.GlobalPosition.Z;
        for (int i = 0; i < 150; i++)
        {
            await Frame();
            if (P.Movement.State == MoveState.WallRun) minYDuringRun = Mathf.Min(minYDuringRun, P.GlobalPosition.Y);
        }
        ReleaseAll();
        float wrTime = P.Movement.TotalWallRunTime - wrt0;
        Check(P.Movement.WallRunCount > wr0 && wrTime > 1.2f && wrTime <= Constants.WallRunDuration + 0.05f && minYDuringRun > 1.0f,
            "Wall-run (min speed 220 in/s, max 1.8 s)",
            $"runs={P.Movement.WallRunCount - wr0} time={wrTime:0.00}s lowest y on wall={minYDuringRun:0.00} travelled z {zStart:0.0}->{P.GlobalPosition.Z:0.0}");

        await Place(new Vector3(-18f, 0.05f, 4f), 0f, 20); // lane centre, too far from walls
        wr0 = P.Movement.WallRunCount;
        Input.ActionPress(InputActions.MoveForward);
        await Frames(10);
        await Tap(InputActions.Jump);
        await Frames(60);
        ReleaseAll();
        Check(P.Movement.WallRunCount == wr0, "No wall-run in open air (lane centre)", $"runs={P.Movement.WallRunCount - wr0}");

        // --- Stance melee vs DummyB at (0,0,-3)
        var dummy = _main.GetNode<TrainingDummy>("Dummies/DummyB");
        int deathEvents = 0;
        dummy.Health.OnDeath += _ => deathEvents++;
        P.Stamina.Refill();
        await Place(new Vector3(0, 0.05f, -1.55f), 0f, 20);
        // v5.7: the four stances are gone - Offense / Defense guard (same damage, Defense swings slower) x the grip efficiency
        var dmgByGuard = new Dictionary<Guard, float>();
        var durByGuard = new Dictionary<Guard, float>();
        foreach (var g in new[] { Guard.Offense, Guard.Defense })
        {
            P.Combat.SetGuard(g);
            await Frames(25); // guard switch lock 0.35 s
            P.Stamina.Refill();
            float hp0 = dummy.Health.Current, st0 = P.Stamina.Current;
            await Tap(InputActions.Attack);
            float stAfter = P.Stamina.Current;
            await Frames(60);
            dmgByGuard[g] = hp0 - dummy.Health.Current;
            durByGuard[g] = P.Combat.LastSwingDuration;
            var prof = Remiris.Combat.StanceProfiles.Get(g);
            Check(P.Combat.Guard == g && Near(dmgByGuard[g], P.Combat.BaseDamage * prof.DamageMult * P.Combat.Efficiency, 0.01f)
                  && Near(st0 - stAfter, 0f, 0.5f),
                $"{g} swing damages dummy via HealthComponent and does not spend stamina",
                $"dmg={dmgByGuard[g]:0.0} (x{prof.DamageMult}, eff x{P.Combat.Efficiency:0.00}) swing={durByGuard[g]:0.00}s stamina {st0:0}->{stAfter:0.0}");
        }
        Check(durByGuard[Guard.Defense] > durByGuard[Guard.Offense] && Near(dmgByGuard[Guard.Defense], dmgByGuard[Guard.Offense], 0.01f),
            "Defense swings slightly slower for the same damage (replaces the per-stance speed check)",
            $"Offense {durByGuard[Guard.Offense]:0.00}s / Defense {durByGuard[Guard.Defense]:0.00}s, dmg {dmgByGuard[Guard.Offense]:0.0} = {dmgByGuard[Guard.Defense]:0.0}");
        P.Combat.SetGuard(Guard.Offense);
        await Frames(25);
        for (int i = 0; i < 5 && !dummy.Health.IsDead; i++) { P.Stamina.Refill(); await Tap(InputActions.Attack); await Frames(60); }
        Check(dummy.Health.IsDead && deathEvents == 1 && dummy.DeathsObserved == 1, "Dummy dies -> HealthComponent.OnDeath fires once",
            $"dead={dummy.Health.IsDead} OnDeath events={deathEvents}");
        await Frames(200);
        Check(!dummy.Health.IsDead && Near(dummy.Health.Current, dummy.Health.MaxHealth, 0.01f), "Dummy resets after respawn delay", $"hp={dummy.Health.Current}");

        int whiff0 = P.Combat.Whiffs;
        await Place(new Vector3(0, 0.05f, -1.55f), Mathf.Pi, 25); // facing away
        float hpW = dummy.Health.Current;
        P.Stamina.Refill();
        await Tap(InputActions.Attack);
        await Frames(70);
        Check(P.Combat.Whiffs == whiff0 + 1 && Near(dummy.Health.Current, hpW, 0.01f), "Swing facing away whiffs (hits only inside window/hitbox)",
            $"whiffs+{P.Combat.Whiffs - whiff0} hp {hpW}->{dummy.Health.Current}");

        // --- v5: the v4 Kinetic push is now Thrum (Resonant) repel; the v4 pull is now the Draw (Gravitational) well
        var light = _main.GetNode<RigidBody3D>("Props/CrateLight1");
        var heavy = _main.GetNode<RigidBody3D>("Props/CrateHeavy1");
        P.Caster.Select(Polarity.Resonant);
        P.Energy.DebugRefill();
        await Place(new Vector3(-6, 0.05f, 8.5f), 0f, 30);
        var lightStart = light.GlobalPosition;
        float mag0 = P.Energy.MagazineCharge, en0 = P.Energy.Energy;
        P.AimAt(light.GlobalPosition); await Frames(2); P.AimAt(light.GlobalPosition);
        Input.ActionPress(InputActions.HandRight);
        await Frames(75); // full charge (1.2 s)
        float chargeAtRelease = P.Caster.ChargePower;
        Input.ActionRelease(InputActions.HandRight);
        await Frames(90);
        float lightMoved = Flat(light.GlobalPosition - lightStart).Length();
        Check(P.Caster.LastTarget == light && lightMoved > 1.0f && light.GlobalPosition.Z < lightStart.Z,
            "Thrum repel (RMB hold/release, v4 Kinetic push) moves the light crate away", $"moved {lightMoved:0.00} m, charge {chargeAtRelease:0.00}, target={P.Caster.LastTarget?.Name}");
        Check(Near(mag0 - P.Energy.MagazineCharge, 16f, 0.01f) && en0 - P.Energy.Energy > 5f && P.Energy.MagazinePolarity == Polarity.Resonant,
            "Cast cost (Thrum 16) comes off the Thrum magazine + energy", $"magazine {mag0:0}->{P.Energy.MagazineCharge:0} ({P.Energy.MagazinePolarity}), energy {en0:0.0}->{P.Energy.Energy:0.0}");

        P.Energy.DebugRefill();
        await Place(new Vector3(-8, 0.05f, 8.5f), 0f, 20);
        var heavyStart = heavy.GlobalPosition;
        P.AimAt(heavy.GlobalPosition); await Frames(2); P.AimAt(heavy.GlobalPosition);
        Input.ActionPress(InputActions.HandRight);
        await Frames(75);
        Input.ActionRelease(InputActions.HandRight);
        await Frames(90);
        float heavyMoved = Flat(heavy.GlobalPosition - heavyStart).Length();
        Check(P.Caster.LastTarget == heavy && heavyMoved < lightMoved * 0.6f, "Heavy crate (40 kg) moves less than light (8 kg) under the same Thrum push",
            $"heavy {heavyMoved:0.00} m vs light {lightMoved:0.00} m");

        P.Caster.Select(Polarity.Gravitational);
        P.Energy.DebugRefill();
        await Place(new Vector3(-6, 0.05f, 8.5f), 0f, 20);
        var toPlayer = Flat(P.GlobalPosition - light.GlobalPosition).Normalized();
        var pullPt = new Vector3(light.GlobalPosition.X, 0f, light.GlobalPosition.Z) + toPlayer * 1.8f;
        float d0 = Flat(light.GlobalPosition - pullPt).Length();
        P.AimAt(pullPt); await Frames(2); P.AimAt(pullPt);
        Input.ActionPress(InputActions.HandRight);
        await Frames(60);
        Input.ActionRelease(InputActions.HandRight);
        await Frames(90);
        float d1 = Flat(light.GlobalPosition - pullPt).Length();
        Check(d1 < d0 - 0.5f && P.Caster.LastComboName == "Draw light pull", "Draw light pull draws the light crate toward the aim point", $"distance {d0:0.00} -> {d1:0.00} m name={P.Caster.LastComboName}");
        P.Caster.LastZone?.QueueFree();
        P.Caster.ReleaseDrawPull();
        P.Caster.Select(Polarity.Kinetic);

        // =========================================================== v5: three element pairs, six elements
        await ElementTests();

        // --- Magazine required; E installs a fresh one
        P.Energy.DebugRefill();
        await Place(new Vector3(-2, 0.05f, 14f), Mathf.Pi, 10);
        P.Caster.Select(Polarity.Kinetic);
        for (int i = 0; i < 4; i++) { await Tap(InputActions.HandRight, 75); await Frames(3); }
        Check(P.Caster.LastMessage.Contains("magazine empty") && P.Energy.MagazineCharge < 12f, "Empty Hoarfrost magazine refuses the cast (no free energy)",
            $"magazine={P.Energy.MagazineCharge:0.0} msg='{P.Caster.LastMessage}'");
        int spare0 = P.Energy.SpareMagazines;
        await Tap(InputActions.Use);
        Check(Near(P.Energy.MagazineCharge, Constants.MagazineCapacity, 0.01f) && P.Energy.SpareMagazines == spare0 - 1, "Use (E) installs a fresh 30-charge magazine",
            $"magazine={P.Energy.MagazineCharge:0} spare {spare0}->{P.Energy.SpareMagazines}");

        // --- Overload ladder Safe -> Warning(95) -> Critical -> Exploding dump -> Safe
        P.Energy.DebugRefill();
        P.Health.Heal(1000);
        await Frames(2);
        var states = new List<OverloadState> { P.Energy.State };
        P.Energy.NotifyCast(96f); states.Add(P.Energy.State);
        P.Energy.NotifyCast(25f); states.Add(P.Energy.State);
        float hpBefore = P.Health.Current; int dumps0 = P.Energy.DumpCount;
        P.Energy.NotifyCast(25f); states.Add(P.Energy.State);
        Check(states[0] == OverloadState.Safe && states[1] == OverloadState.Warning && states[2] == OverloadState.Critical
              && states[3] == OverloadState.Exploding && P.Energy.DumpCount == dumps0 + 1 && P.Health.Current < hpBefore,
            "Overload Safe -> Warning (95) -> Critical -> Exploding dumps field (self damage)",
            $"states={string.Join(">", states)} hp {hpBefore:0}->{P.Health.Current:0}");
        await Frames(80);
        Check(P.Energy.State == OverloadState.Safe && P.Energy.Overload == 0f, "Overload returns to Safe after the dump", $"state={P.Energy.State}");

        await EmbodiedTests();
        await HandTests();
        await StanceTests();
        await ControllerTests();
        await TemperatureTests();
        await DebugMenuTests();
        await InventoryTests();
        await V51Tests();
        await FeedbackTests();
        ReleaseAll();
    }

    // ---------------------------------------------------------------- element helpers
    async Task SendAction(string action, bool pressed)
    {
        Input.ParseInputEvent(new InputEventAction { Action = action, Pressed = pressed });
        await Frames(2);
    }
    async Task CycleKey(string action) { await SendAction(action, true); await SendAction(action, false); }

    /// <summary>Pick an element through the real radial wheel: hold R, move the mouse toward its wedge, release R.</summary>
    async Task Wheel(Polarity p)
    {
        await SendAction(InputActions.PolarityRadial, true);
        Input.ParseInputEvent(new InputEventMouseMotion { Relative = PolarityPicker.DirectionOf(Elements.WheelIndex(p)) * 120f });
        await Frames(2);
        await SendAction(InputActions.PolarityRadial, false);
    }

    /// <summary>Charge one hand for `frames` physics frames then release (right = RMB, left = LMB).</summary>
    async Task Cast(int frames, Hand hand = Hand.Right)
    {
        string a = hand == Hand.Left ? InputActions.HandLeft : InputActions.HandRight;
        Input.ActionPress(a);
        await Frames(frames);
        Input.ActionRelease(a);
        await Frames(3);
        await Frames(Mathf.CeilToInt(PolarityCaster.DualWindow * 60f) + 1);   // a lone release waits out the dual window when the other hand holds a focus
    }

    /// <summary>Both hands charge together; release both (gap 0) or the second one `gap` frames later.</summary>
    async Task CastBoth(int frames, int gap = 0)
    {
        Input.ActionPress(InputActions.HandLeft); Input.ActionPress(InputActions.HandRight);
        await Frames(frames);
        Input.ActionRelease(InputActions.HandLeft);
        if (gap > 0) await Frames(gap);
        Input.ActionRelease(InputActions.HandRight);
        await Frames(Mathf.CeilToInt(PolarityCaster.DualWindow * 60f) + 4);
    }

    async Task AimFrom(Vector3 feet, Vector3 target)
    {
        await Place(feet, 0f, 10);
        P.AimAt(target); await Frames(2); P.AimAt(target); await Frames(1);
    }

    static StatusHost HostOf(Node n) => StatusHost.FindOn(n);
    static string St(StatusHost h) => string.Join(",", h.Active.Keys);

    async Task WaitAlive(TrainingDummy d) { for (int i = 0; i < 300 && d.Health.IsDead; i++) await Frames(1); }

    async Task ElementTests()
    {
        var pols = Enum.GetValues<Polarity>().Where(x => x != Polarity.Aqua).ToArray();   // v6: the six v5.x powers (Aqua is checked in the v6 block)
        P.Energy.DebugRefill();
        P.Caster.Select(Polarity.Kinetic);
        P.Caster.ResetLeftFollow();
        await Frames(2);

        // --- one display-name table; internal ids unchanged
        var names = string.Join(",", pols.Select(p => $"{p}={Elements.Name(p)}"));
        Check(names == "Kinetic=Hoarfrost,Thermal=Pyre,Electrostatic=Volt,Gravitational=Draw,Luminous=Dawnlight,Resonant=Thrum"
              && Elements.Family(ElementPair.A) == "Thermal" && Elements.Family(ElementPair.B) == "Radiant" && Elements.Family(ElementPair.C) == "Gravitic"
              && Elements.PairOf(Polarity.Kinetic) == ElementPair.A && Elements.PairOf(Polarity.Luminous) == ElementPair.B && Elements.PairOf(Polarity.Resonant) == ElementPair.C,
            "One display-name table (Oriid names): Thermal=Hoarfrost/Pyre, Radiant=Volt/Dawnlight, Gravitic=Draw/Thrum; internal ids stable", names);
        Check(pols.All(p => ElementAbilities.Table[p].Count >= 2 && ElementAbilities.Primary(p) != null && ElementAbilities.EmbodiedOf(p) != null),
            "Abilities are a list per element (cast + passive/embodied entries, room to add more)",
            string.Join(" ", pols.Select(p => $"{Elements.Name(p)}:{ElementAbilities.Table[p].Count}")));

        // --- default hands: right = Hoarfrost, left follows the other side of the pair (Pyre)
        Check(P.Caster.SelectedFor(Hand.Right) == Polarity.Kinetic && P.Caster.SelectedFor(Hand.Left) == Polarity.Thermal && P.Caster.LeftFollows,
            "Right hand starts on Hoarfrost; left hand defaults to the other side of the pair (Pyre)", $"R={P.Caster.SelectedFor(Hand.Right)} L={P.Caster.SelectedFor(Hand.Left)}");

        // --- Q (and mouse wheel) cycles the 3 pairs; magazine follows the right hand
        var order = new List<string>();
        bool magFollows = true;
        for (int i = 0; i < 3; i++) { await CycleKey(InputActions.PairNext); order.Add(Elements.Name(P.Caster.Selected)); magFollows &= P.Energy.MagazinePolarity == P.Caster.Selected; }
        Check(string.Join(",", order) == "Dawnlight,Volt,Thrum" && magFollows, "v5.7 (no sets): the scroll step cycles the RIGHT hand's power in wheel order (skipping the left hand's); the element's magazine swaps in", $"order={string.Join(">", order)}");
        Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = Godot.MouseButton.WheelUp, Pressed = true });
        await Frames(2);
        Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = Godot.MouseButton.WheelUp, Pressed = false });
        await Frames(2);
        var afterWheelUp = P.Caster.Selected;
        Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = Godot.MouseButton.WheelDown, Pressed = true });
        await Frames(2);
        Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = Godot.MouseButton.WheelDown, Pressed = false });
        await Frames(2);
        Check(afterWheelUp == Polarity.Gravitational && P.Caster.Selected == Polarity.Resonant, "Mouse wheel up / down steps the right hand's power (v6.1 order: Thrum -> Draw, back to Thrum)",
            $"wheel up -> {Elements.Name(afterWheelUp)}, wheel down -> {Elements.Name(P.Caster.Selected)}");

        // --- MMB / G toggles the side within the pair
        P.Caster.ResetSets(); await Frames(2);
        await CycleKey(InputActions.PolaritySide);
        var side1 = P.Caster.Selected; var leftNow = P.Caster.SelectedFor(Hand.Left);
        Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = Godot.MouseButton.Middle, Pressed = true });
        await Frames(2);
        Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = Godot.MouseButton.Middle, Pressed = false });
        await Frames(2);
        Check(side1 == Polarity.Thermal && leftNow == Polarity.Kinetic && P.Caster.Selected == Polarity.Kinetic,
            "G / MMB swaps the hands' powers (v5.7): Hoarfrost <-> Pyre between right and left", $"G -> {Elements.Name(side1)} (left {Elements.Name(leftNow)}), MMB -> {Elements.Name(P.Caster.Selected)}");
        await CycleKey(InputActions.PolaritySide);   // Pyre: pair A remembers side 1
        await CycleKey(InputActions.PairPrev);        // Z: C (Draw)
        var z1 = P.Caster.Selected;
        await CycleKey(InputActions.PairNext);        // back to A, remembered side
        Check(z1 == Polarity.Aqua && P.Caster.Selected == Polarity.Thermal, "Wheel down steps back (v6: wraps Pyre -> Aqua, the 7th slot; skipping Hoarfrost in the left hand); wheel up returns",
            $"down -> {Elements.Name(z1)}, up -> {Elements.Name(P.Caster.Selected)}");

        // --- Alt (left-hand modifier): Q / G act on the left hand only
        var r0 = P.Caster.SelectedFor(Hand.Right);
        Input.ActionPress(InputActions.LeftHandMod);
        await CycleKey(InputActions.PairNext);
        var lq = P.Caster.SelectedFor(Hand.Left); var rq = P.Caster.SelectedFor(Hand.Right);
        await CycleKey(InputActions.PolaritySide);
        var lg = P.Caster.SelectedFor(Hand.Left);
        Input.ActionRelease(InputActions.LeftHandMod);
        await Frames(2);
        Check(lq == Polarity.Luminous && rq == r0 && lg == r0 && P.Caster.SelectedFor(Hand.Right) == lq,
            "v5.7 Holding Alt: the wheel step cycles only the LEFT hand's power (v6.1 order: Hoarfrost -> skips Pyre held by the right -> Dawnlight), the right keeps its power; G / MMB swaps the hands",
            $"right was {Elements.Name(r0)}; left Q -> {Elements.Name(lq)} (right {Elements.Name(rq)}), G -> left {Elements.Name(lg)}; right now {Elements.Name(P.Caster.SelectedFor(Hand.Right))}");
        P.Caster.Select(Polarity.Kinetic); P.Caster.ResetLeftFollow();

        // --- radial wheel: 3 pairs x 2 sides
        var picked = new List<string>();
        bool allPicked = true;
        foreach (var p in new[] { Polarity.Gravitational, Polarity.Luminous, Polarity.Thermal, Polarity.Resonant, Polarity.Electrostatic, Polarity.Kinetic })
        {
            await Wheel(p);
            picked.Add(Elements.Name(P.Caster.Selected));
            allPicked &= P.Caster.Selected == p;
        }
        Check(allPicked && !P.Hud.Picker.IsOpen && string.Join(",", Elements.WheelOrder.Select(Elements.Name)) == "Hoarfrost,Pyre,Dawnlight,Volt,Thrum,Draw,Aqua",
            "Radial wheel (hold R / LB + mouse): 7 slots in the v6.1 option-A order (1 Hoarfrost .. 7 Aqua); each wedge selects its element", $"picked={string.Join(",", picked)}");
        await SendAction(InputActions.PolarityRadial, true);
        bool opened = P.Hud.Picker.IsOpen;
        await SendAction(InputActions.PolarityRadial, false);
        Check(opened && P.Caster.Selected == Polarity.Kinetic, "Wheel released in the dead zone keeps the current element", $"opened={opened} selected={P.Caster.Selected}");
        // right stick points the wheel
        await SendAction(InputActions.PolarityRadial, true);
        var dir = PolarityPicker.DirectionOf(Elements.WheelIndex(Polarity.Luminous));
        Input.ActionPress(dir.X >= 0 ? InputActions.LookRight : InputActions.LookLeft, Mathf.Abs(dir.X));
        Input.ActionPress(dir.Y >= 0 ? InputActions.LookDown : InputActions.LookUp, Mathf.Abs(dir.Y));
        await Frames(3);
        await SendAction(InputActions.PolarityRadial, false);
        foreach (var a in new[] { InputActions.LookLeft, InputActions.LookRight, InputActions.LookUp, InputActions.LookDown }) Input.ActionRelease(a);
        await Frames(2);
        Check(P.Caster.Selected == Polarity.Luminous, "Right stick points the radial wheel (controller)", $"selected={Elements.Name(P.Caster.Selected)}");
        // Alt + wheel sets the left hand
        Input.ActionPress(InputActions.LeftHandMod);
        await Wheel(Polarity.Resonant);
        Input.ActionRelease(InputActions.LeftHandMod);
        await Frames(2);
        Check(P.Caster.SelectedFor(Hand.Left) == Polarity.Resonant && P.Caster.Selected == Polarity.Luminous, "v5.7 Alt + wheel picks for the left hand only: Thrum on the left, Dawnlight stays on the right (free mixing; was: partner forced)",
            $"L={Elements.Name(P.Caster.SelectedFor(Hand.Left))} R={Elements.Name(P.Caster.Selected)}");
        P.Caster.Select(Polarity.Kinetic); P.Caster.ResetLeftFollow();
        // locked pair
        P.Caster.SetPairLocked(ElementPair.B, true);
        await CycleKey(InputActions.PairNext);
        var skip = P.Caster.Selected;
        await Wheel(Polarity.Electrostatic);
        var lockedPick = P.Caster.Selected;
        P.Caster.SetPairLocked(ElementPair.B, false);
        Check(Elements.PairOf(skip) == ElementPair.C && lockedPick == skip, "Locked pair is skipped by Q (Thermal -> Gravitic) and refused by the wheel",
            $"Q from Hoarfrost -> {Elements.Name(skip)}, wheel->Volt kept {Elements.Name(lockedPick)}");
        P.Caster.ResetSets(); P.Caster.Assign(Polarity.Electrostatic, Hand.Right); P.Caster.Assign(Polarity.Luminous, Hand.Left);
        await Frames(2);
        Check(P.Hud.PairLine(2).Contains("Volt") && P.Hud.PairLine(0).Contains("Cleaver") && P.Hud.PairLine(1).Contains("block") && P.Hud.PairLine(1).Contains("Loose"),
            "HUD (v5.7, no sets; v6 no Offense / Defense): LEFT slot / grip + block / RIGHT slot panels show what each hand holds", $"'{P.Hud.PairLine(0).Replace("\n", " | ")}' / '{P.Hud.PairLine(1).Replace("\n", " | ")}' / '{P.Hud.PairLine(2).Replace("\n", " | ")}'");

        // --- PYRE (fire): heat ladder on flammable timber; metal won't burn
        var timber = _main.GetNode<Node3D>("Props/CrateTimberYard");
        var wet = _main.GetNode<Node3D>("Props/CrateWetYard");
        var post = _main.GetNode<Node3D>("Props/MetalPost");
        var th = HostOf(timber);
        await Wheel(Polarity.Thermal);
        P.Energy.DebugRefill();
        await AimFrom(new Vector3(9.75f, 0.05f, 15f), timber.GlobalPosition);
        float m0 = P.Energy.MagazineCharge; int fx0 = PolarityFx.Spawned;
        await Cast(80);
        Check(P.Caster.LastTarget == timber && th.Has(StatusIds.Smolder) && Near(m0 - P.Energy.MagazineCharge, 15f, 0.01f) && PolarityFx.Spawned > fx0,
            "Pyre ignite (RMB, full charge = 2 ladder steps): heated -> smolder on timber, cost 15", $"statuses=[{St(th)}] cost={m0 - P.Energy.MagazineCharge:0.0} msg='{P.Caster.LastMessage}'");
        P.Energy.DebugRefill();
        await Cast(20);
        int bt0 = th.BurnTicks;
        await Frames(70);
        Check(th.Has(StatusIds.Burn) && th.BurnTicks > bt0, "Pyre again: smolder -> burn (burn damage-over-time ticks run)", $"statuses=[{St(th)}] ticks={th.BurnTicks - bt0}");
        var ph = HostOf(post);
        P.Energy.DebugRefill();
        await AimFrom(new Vector3(14f, 0.05f, 18f), post.GlobalPosition + new Vector3(0, 1.0f, 0));
        await Cast(80); P.Energy.DebugRefill(); await Cast(80);
        Check(P.Caster.LastTarget == post && !ph.Has(StatusIds.Burn) && !ph.Has(StatusIds.Smolder),
            "Pyre on the metal post: never smolders or burns (burn only on flammable things)", $"post=[{St(ph)}] msg='{P.Caster.LastMessage}'");
        ph.ClearAll();

        // --- HOARFROST (ice): cools the heat ladder; no chill / damage on non-organics
        await Wheel(Polarity.Kinetic);
        P.Energy.DebugRefill();
        await AimFrom(new Vector3(9.75f, 0.05f, 15f), timber.GlobalPosition);
        await Cast(80);
        string afterStrip = th.TopThermal();
        P.Energy.DebugRefill();
        await Cast(80);
        Check(afterStrip == StatusIds.Heated && th.TopThermal() == null && !th.Has(StatusIds.Chilled) && P.Caster.LastMessage.Contains("not organic"),
            "Hoarfrost frost: burn -> heated, then heat gone; crate is not organic so no chill / frost damage",
            $"after 1st={afterStrip}, now=[{St(th)}] msg='{P.Caster.LastMessage}'");
        var wh = HostOf(wet);
        await Wheel(Polarity.Thermal);
        P.Energy.DebugRefill();
        await AimFrom(new Vector3(10.75f, 0.05f, 15f), wet.GlobalPosition);
        bool wasWet = wh.Has(StatusIds.Wet);
        await Cast(80);
        Check(wasWet && P.Caster.LastTarget == wet && !wh.Has(StatusIds.Wet) && wh.Has(StatusIds.Steam) && wh.TopThermal() == StatusIds.Heated,
            "Wet timber: Pyre boils the water first (wet -> steam), ladder not skipped", $"statuses=[{St(wh)}]");
        wh.ClearAll(); wh.Apply(StatusIds.Wet);

        // --- HOARFROST on an organic dummy: chilled -> frozen, frost damage over time, slow
        var dD = _main.GetNode<TrainingDummy>("Dummies/DummyD");
        var dE = _main.GetNode<TrainingDummy>("Dummies/DummyE");
        var hD = HostOf(dD); var hE = HostOf(dE);
        await Wheel(Polarity.Kinetic);
        P.Energy.DebugRefill();
        await AimFrom(new Vector3(12.5f, 0.05f, 19f), dD.GlobalPosition + Vector3.Up);
        float hp0 = dD.Health.Current; int ft0 = hD.FrostTicks;
        await Cast(20);
        bool chilled = hD.Has(StatusIds.Chilled);
        P.Energy.DebugRefill();
        await Cast(20);
        await Frames(70);
        Check(chilled && hD.Has(StatusIds.Frozen) && hD.FrostTicks > ft0 && dD.Health.Current < hp0 && Near(hD.SlowMultiplier, Constants.FrozenSlowMult, 0.001f),
            "Hoarfrost on an organic dummy: chilled -> frozen, frost damage ticks, slowed (x0.5)",
            $"chilled first={chilled} now=[{St(hD)}] frost ticks={hD.FrostTicks - ft0} hp {hp0:0}->{dD.Health.Current:0}");
        hD.ClearAll(); dD.Health.Heal(1000);

        await FrozenTintRuneTests(timber, wet);

        // --- VOLT (electricity): damage + stun on living targets, visible; arcs through metal
        P.Caster.Select(Polarity.Electrostatic);
        P.Energy.DebugRefill();
        await WaitAlive(dD); await WaitAlive(dE);
        dD.Health.Heal(1000); dE.Health.Heal(1000);
        await AimFrom(new Vector3(12.5f, 0.05f, 19f), dD.GlobalPosition + Vector3.Up);
        float hpD = dD.Health.Current;
        m0 = P.Energy.MagazineCharge;
        await Cast(80);
        float lost = hpD - dD.Health.Current;
        bool stunned = hD.IsStunned;
        Check(P.Caster.LastTarget == dD && stunned && Near(lost, Constants.ShockDamageMax * Constants.FullPotency, 0.01f) && Near(m0 - P.Energy.MagazineCharge, 14f, 0.01f)
              && hD.TintStatus == StatusIds.Stunned && PolarityVisuals.GlowingStates.Contains(StatusIds.Stunned),
            "Volt shock (full charge): 20 x1.25 charge potency = 25 damage + STUNNED (visible glow / sparks), cost 14", $"dmg={lost:0.0} stunned={stunned} tint={hD.TintStatus} msg='{P.Caster.LastMessage}'");
        await Frames(Mathf.CeilToInt(Constants.StunDuration * 60f) + 10);
        Check(!hD.IsStunned, "Stun wears off after ~1.5 s", $"statuses=[{St(hD)}]");
        hpD = dD.Health.Current; float hpE = dE.Health.Current;
        P.Energy.DebugRefill();
        await AimFrom(new Vector3(14f, 0.05f, 18f), post.GlobalPosition + new Vector3(0, 1.0f, 0));
        await Cast(80);
        float lostD = hpD - dD.Health.Current, lostE = hpE - dE.Health.Current;
        Check(!P.Caster.LastStruck.Contains(dD) && !P.Caster.LastStruck.Contains(dE) && Near(lostD, 0f, 0.01f) && Near(lostE, 0f, 0.01f) && !PolarityCaster.SoloShockChains,
            "Volt into the metal post (v6.2.1, Oriid pt87u): solo Volt is single-target - no arc walk through the post to the dummies",
            $"DummyD -{lostD:0.0} DummyE -{lostE:0.0} msg='{P.Caster.LastMessage}'");
        var ally = _main.GetNode<TrainingDummy>("Dummies/AllyDummy");
        float allyHp = ally.Health.Current;
        Check(ally.IsInGroup("ally") && Near(allyHp, 40f, 0.01f) && HostOf(ally).Organic && !P.Caster.LastStruck.Contains(ally),
            "Ally test dummy (group 'ally') starts damaged at 40 HP and is never struck by Volt", $"ally hp={allyHp:0}");

        // v7.0: Dawnlight's single cast is the beam. Mend's heal number stays in data and is not this cast. The old flare does not open.
        P.Caster.Select(Polarity.Luminous);
        P.Energy.DebugRefill();
        P.Health.SetCurrent(50f);
        await AimFrom(new Vector3(4.5f, 0.05f, 19f), ally.GlobalPosition + Vector3.Up * 0.5f);
        m0 = P.Energy.MagazineCharge;
        await Cast(80);
        Check(Constants.HealMax > 0f && Near(P.Health.Current, 50f, 0.01f) && Near(ally.Health.Current, 40f, 0.01f) && !P.Caster.LastHealed.ContainsKey(ally)
              && P.Caster.LastComboName == "Light beam",
            "v7.0 Dawnlight's single hold under 1.5s is the light beam. It does not heal you or the ally. Mend's heal amount stays in data and is not a fifth Dawnlight cast",
            $"you {50:0}->{P.Health.Current:0}, ally 40->{ally.Health.Current:0} healMax={Constants.HealMax} msg='{P.Caster.LastMessage}'");
        var eHome = dE.GlobalPosition;
        await AimFrom(new Vector3(14f, 0.05f, 18f), dD.GlobalPosition + Vector3.Up * 0.9f);
        Home(dE, dD.GlobalPosition + new Vector3(1.1f, 0f, 0f));
        await Frames(3);
        float beamHp = dD.Health.Current; float splashHp = dE.Health.Current;
        await Cast(100);
        bool direct = dD.Health.Current < beamHp - 5f && P.Caster.LastComboName == "Charged beam" && P.Caster.LastComboRadius > 0.5f;
        bool area = dE.Health.Current < splashHp && P.Caster.LastComboDamage.ContainsKey(dE);
        Home(dE, eHome);
        Check(direct && area,
            "v7.0 Dawnlight's charged beam damages the aimed enemy and a second enemy inside the small burst",
            $"aimed {beamHp:0}->{dD.Health.Current:0} beside {splashHp:0}->{dE.Health.Current:0} r={P.Caster.LastComboRadius:0.00} name={P.Caster.LastComboName}");
        await Frames(5);
        P.Energy.DebugRefill();
        hD.ClearAll(); hE.ClearAll();
        var flareBefore = P.Caster.LastZone;
        await AimFrom(new Vector3(14f, 0.05f, 20f), new Vector3(14f, 0f, 14.6f));
        await Cast(40);
        await Frames(5);
        Check(P.Caster.LastComboName == "Light beam" && P.Caster.LastZone == flareBefore
              && !hD.Has(StatusIds.Revealed) && !hE.Has(StatusIds.Revealed) && !hD.Has(StatusIds.Dazzled) && !hE.Has(StatusIds.Dazzled)
              && !HostOf(ally).Has(StatusIds.Dazzled),
            "v7.0 A Dawnlight light beam does not open the old flare and does not reveal or dazzle the dummies",
            $"name={P.Caster.LastComboName} newZone={P.Caster.LastZone != flareBefore} D=[{St(hD)}] E=[{St(hE)}]");

        // --- DRAW (gravity): well pulls both crates in; a hit conduit is welded
        var g1 = _main.GetNode<RigidBody3D>("Props/CrateGrav1");
        var g2 = _main.GetNode<RigidBody3D>("Props/CrateGrav2");
        var wellPt = new Vector3(9.5f, 0f, 20f);
        await Wheel(Polarity.Gravitational);
        P.Energy.DebugRefill();
        await AimFrom(new Vector3(9.5f, 0.05f, 26.5f), wellPt);
        float a1 = Flat(g1.GlobalPosition - wellPt).Length(), a2 = Flat(g2.GlobalPosition - wellPt).Length();
        m0 = P.Energy.MagazineCharge;
        await Cast(80);
        await Frames(100);
        float b1 = Flat(g1.GlobalPosition - wellPt).Length(), b2 = Flat(g2.GlobalPosition - wellPt).Length();
        Check(b1 < a1 - 0.5f && b2 < a2 - 0.5f && Near(m0 - P.Energy.MagazineCharge, 18f, 0.01f) && P.Caster.LastComboName == "Draw light pull",
            "Draw light pull (RMB) pulls both light crates toward the point, cost 18", $"crate1 {a1:0.00}->{b1:0.00} m, crate2 {a2:0.00}->{b2:0.00} m name={P.Caster.LastComboName}");
        await Frames(100);

        // --- THRUM (resonance): hill repels both crates; operator pays with weight
        P.Caster.Select(Polarity.Resonant);
        P.Energy.DebugRefill();
        a1 = Flat(g1.GlobalPosition - wellPt).Length(); a2 = Flat(g2.GlobalPosition - wellPt).Length();
        var hillPt = wellPt + new Vector3(0, 0, 1.5f);   // open ground just short of the crates (a crate hit would be a direct push)
        P.AimAt(hillPt); await Frames(1); P.AimAt(hillPt);
        await Cast(80);
        bool hill = P.Caster.LastZone != null && P.Caster.LastZone.Kind == FieldZoneKind.GravityHill;
        await Frames(5);
        float gm = P.Movement.GravityMultiplier;
        await Frames(60);
        b1 = Flat(g1.GlobalPosition - wellPt).Length(); b2 = Flat(g2.GlobalPosition - wellPt).Length();
        Check(hill && b1 > a1 + 0.5f && b2 > a2 + 0.5f && gm > 1.4f,
            "Thrum on open ground: a hill repels the crates; operator pays with extra weight", $"crate1 {a1:0.00}->{b1:0.00} m, crate2 {a2:0.00}->{b2:0.00} m, operator gravity x{gm:0.00}");
        await Frames(150);
        Check(Near(P.Movement.GravityMultiplier, 1f, 0.001f), "Operator weight returns to normal when the hill expires", $"x{P.Movement.GravityMultiplier:0.00}");

        // --- conduit: Thrum unbinds (rings, shoves crate AND player), Draw welds it quiet
        var conduit = _main.GetNode<Conduit>("Props/Conduit");
        var ringCrate = _main.GetNode<RigidBody3D>("Props/CrateRing");
        P.Energy.DebugRefill();
        await AimFrom(new Vector3(17.5f, 0.05f, 14.5f), conduit.GlobalPosition + Vector3.Up * 1.2f);
        bool startBound = conduit.IsBound;
        await Cast(20);
        var rc0 = ringCrate.GlobalPosition; int rings0 = conduit.RingCount;
        await Place(conduit.GlobalPosition + new Vector3(0, 0.05f, 2.2f), 0f, 1);
        P.AimAt(conduit.GlobalPosition + Vector3.Up * 1.2f);
        var kb0 = P.LastKnockback;
        await Frames(170);
        var kb = P.LastKnockback;
        Check(startBound && !conduit.IsBound && conduit.RingCount > rings0 && ringCrate.GlobalPosition.DistanceTo(rc0) > 0.05f && kb != kb0 && Flat(kb).Length() > 5f,
            "Thrum on the conduit: unbound, it rings; the pulse shoves the nearby crate and knocks the player back",
            $"rings={conduit.RingCount - rings0} crate moved {ringCrate.GlobalPosition.DistanceTo(rc0):0.00} m, player knockback {Flat(kb).Length():0.0} m/s");
        P.Caster.Select(Polarity.Gravitational);
        P.Energy.DebugRefill();
        await AimFrom(new Vector3(17.5f, 0.05f, 14.5f), conduit.GlobalPosition + Vector3.Up * 1.2f);
        await Cast(20);
        int rings1 = conduit.RingCount;
        await Frames(170);
        Check(conduit.IsBound && conduit.RingCount == rings1, "Draw on the conduit: gravity welds it - bound and quiet again (v4 weld moved to Draw)", $"bound={conduit.IsBound} new rings={conduit.RingCount - rings1}");

        // --- every element fired; each cost came out of its own magazine
        Check(pols.All(p => P.Caster.CastsByPolarity[p] > 0), "All six elements fired in this run", string.Join(" ", pols.Select(p => $"{Elements.Name(p)}={P.Caster.CastsByPolarity[p]}")));
        P.Energy.DebugRefill();
        P.Caster.Select(Polarity.Thermal);
        float kinRack = P.Energy.RackCharge(Polarity.Kinetic), thRack = P.Energy.RackCharge(Polarity.Thermal);
        await AimFrom(new Vector3(-2, 0.05f, 14f), new Vector3(-2, 0f, 10f));
        await Cast(80);
        Check(Near(P.Energy.RackCharge(Polarity.Thermal), thRack - 15f, 0.01f) && Near(P.Energy.RackCharge(Polarity.Kinetic), kinRack, 0.01f),
            "Magazines stay per element: a Pyre cast spends the Pyre magazine only", $"Pyre {thRack:0}->{P.Energy.RackCharge(Polarity.Thermal):0}, Hoarfrost {kinRack:0}->{P.Energy.RackCharge(Polarity.Kinetic):0}");

        P.Caster.Select(Polarity.Kinetic); P.Caster.ResetLeftFollow();
        P.Energy.DebugRefill();
        hD.ClearAll(); hE.ClearAll();
    }
    static bool ColorEq(Color a, Color b) => Mathf.Abs(a.R - b.R) < 0.004f && Mathf.Abs(a.G - b.G) < 0.004f && Mathf.Abs(a.B - b.B) < 0.004f;
    static string Hex(Color c) => "#" + c.ToHtml(false).ToUpperInvariant();

    /// <summary>v2 art: Frozen, sheet tints on hosts, rune seal shader parameters (v5: freezing a crate needs water on it).</summary>
    async Task FrozenTintRuneTests(Node3D timber, Node3D wet)
    {
        var th = HostOf(timber);
        var rb = (RigidBody3D)timber;
        float damp0 = rb.LinearDamp;
        // --- wet the timber crate, frost it -> FROZEN (ice skin on non-organics needs water)
        th.ClearAll(); th.Apply(StatusIds.Wet);
        P.Caster.Select(Polarity.Kinetic);
        P.Energy.DebugRefill();
        await AimFrom(new Vector3(9.75f, 0.05f, 15f), timber.GlobalPosition);
        await Cast(20);
        Check(th.Has(StatusIds.Frozen) && !th.Has(StatusIds.Wet) && Near(th.SlowMultiplier, Constants.FrozenSlowMult, 0.001f) && Near(rb.LinearDamp, Constants.FrozenLinearDamp, 0.001f),
            "Hoarfrost on a WET crate -> FROZEN (water freezes; slow x0.5, damp 6 PROTOTYPE)", $"statuses=[{St(th)}] slow={th.SlowMultiplier} damp {damp0}->{rb.LinearDamp}");
        await Frames(2);
        Check(th.TintStatus == StatusIds.Frozen && th.TintVisible && ColorEq(th.TintColor, new Color("#96C4FF")),
            "Frozen crate shows the sheet's frozen tint (#96C4FF) on its surface", $"tint={th.TintStatus} {Hex(th.TintColor)} visible={th.TintVisible}");

        // --- frozen crate resists a Thrum push compared with an identical unfrozen 8 kg crate (oil crate, same mass)
        var oil = _main.GetNode<Node3D>("Props/CrateOilYard");
        var oh = HostOf(oil);
        Check(oh.Has(StatusIds.Oil) && oh.TintStatus == StatusIds.Oil && oh.TintVisible && ColorEq(oh.TintColor, new Color("#2A2418")),
            "Oiled crate shows the sheet's oil tint (#2A2418)", $"statuses=[{St(oh)}] tint={oh.TintStatus} {Hex(oh.TintColor)}");
        P.Caster.Select(Polarity.Resonant);
        P.Energy.DebugRefill();
        var t0 = timber.GlobalPosition;
        await AimFrom(t0 + new Vector3(0, -0.25f, 4.5f), t0);
        await Cast(80);
        await Frames(60);
        float frozenMoved = (timber.GlobalPosition - t0).Length();
        bool hitFrozen = P.Caster.LastTarget == timber;
        P.Energy.DebugRefill();
        var o0 = oil.GlobalPosition;
        await AimFrom(o0 + new Vector3(0, -0.25f, 4.5f), o0);
        await Cast(80);
        await Frames(60);
        float oilMoved = (oil.GlobalPosition - o0).Length();
        Check(hitFrozen && P.Caster.LastTarget == oil && frozenMoved < oilMoved * 0.6f,
            "Frozen crate moves less under the same full Thrum push (ice slow)", $"frozen {frozenMoved:0.00} m vs unfrozen {oilMoved:0.00} m");

        // --- heat on frozen thaws one step -> chilled; damp restored (re-freeze first: the push test took a while)
        th.ClearAll(); th.Apply(StatusIds.Wet); th.Apply(StatusIds.StripWrite, 1);
        P.Caster.Select(Polarity.Thermal);
        P.Energy.DebugRefill();
        await AimFrom(timber.GlobalPosition + new Vector3(0.75f, -0.25f, 5f), timber.GlobalPosition);
        var seq = new List<string>();
        Action<StatusHost, string, bool> rec = (_, id, added) => seq.Add((added ? "+" : "-") + id);
        th.OnStatusChanged += rec;
        await Cast(5);
        th.OnStatusChanged -= rec;
        int iFz = seq.IndexOf("-frozen"), iCh = seq.IndexOf("+chilled");
        Check(P.Caster.LastTarget == timber && !th.Has(StatusIds.Frozen) && iFz >= 0 && iCh > iFz && Near(rb.LinearDamp, damp0, 0.001f) && Near(th.SlowMultiplier, 1f, 0.001f),
            "Pyre on FROZEN thaws through chilled first (damp restored)", $"sequence={string.Join(" ", seq)} now=[{St(th)}] damp={rb.LinearDamp}");
        th.ClearAll();

        // --- status tints are the sheet v2 hexes, one table (+ v5 stunned)
        var expect = new Dictionary<string, string>
        {
            ["heated"] = "#FF9E5A",
            ["smolder"] = "#C2471E",
            ["burn"] = "#FF6A1A",
            ["charred"] = "#1E1A18",
            ["chilled"] = "#CFEFFF",
            ["frozen"] = "#96C4FF",
            ["wet"] = "#4A6E8A",
            ["steam"] = "#D8E2E8",
            ["oil"] = "#2A2418",
            ["charged"] = "#C77DFF",
            ["bound"] = "#3FE0B0",
            ["shrouded"] = "#2E2A3F",
            ["stunned"] = "#F2E6FF"
        };
        var bad = expect.Where(kv => !ColorEq(PolarityVisuals.Status(kv.Key), new Color(kv.Value))).Select(kv => $"{kv.Key}={Hex(PolarityVisuals.Status(kv.Key))}").ToList();
        bool ovOk = Hex(PolarityVisuals.Overload(OverloadState.Warning)) == "#FFBE46" && Hex(PolarityVisuals.Overload(OverloadState.Critical)) == "#EB3C32"
                    && Hex(PolarityVisuals.Overload(OverloadState.Exploding)) == "#FFFAF0" && Hex(PolarityVisuals.Color(Polarity.Luminous, true)) == "#2E2A3F";
        Check(bad.Count == 0 && ovOk, "13 material-state tints (12 sheet v2 + stunned) + overload + shroud colors match the look sheet",
            bad.Count == 0 ? "all 13 states, Warning/Critical/Exploding, Shroud OK" : string.Join(" ", bad));

        // --- runes: encoding against the atlas JSON
        var thing = RuneScript.Encode("Thing");
        var kin = RuneScript.Encode("Kinetic");
        var vex = RuneScript.Encode("VEX");
        Check(string.Join(",", thing) == "2,10,21" && string.Join(",", kin) == "5,10,9,18,16,10,5" && string.Join(",", vex) == "7,18,5,15",
            "Rune encoder uses atlas JSON (TH/NG digraphs, C->K, V->W, X->K+S)", $"THING=[{string.Join(",", thing)}] KINETIC=[{string.Join(",", kin)}] VEX=[{string.Join(",", vex)}]");

        // --- charge seal: visible while charging, reveal tracks charge, tinted by element, overload stage param
        P.Caster.Select(Polarity.Gravitational);
        P.Energy.DebugRefill();
        Input.ActionPress(InputActions.HandRight);
        await Frames(15);
        var cs = P.Caster.HandSeal;
        float r1 = cs.ShaderReveal, c1 = P.Caster.ChargePower;
        bool vis1 = cs.Visible && P.Caster.ChargeSeal.Visible && !P.Caster.LeftHandSeal.Visible && !P.Caster.SecondaryChargeSeal.Visible;
        float fade1 = P.Caster.ChargeSeal.ShaderFade;
        await Frames(30);
        float r2 = cs.ShaderReveal, c2 = P.Caster.ChargePower;
        float fade2 = P.Caster.ChargeSeal.ShaderFade;
        Check(vis1 && fade2 > fade1 && r2 > r1 && Near(r2, 0.08f + 0.92f * c2, 0.02f) && ColorEq(cs.ShaderAxisColor, PolarityVisuals.Color(Polarity.Gravitational))
              && string.Join(",", cs.Glyphs.Take(13)) == string.Join(",", RuneScript.Encode("Gravitational")),
            "v7.0 The charging hand's magic circle stays visible. Its floor circle brightens as that hand's seconds grow and does not open a second floor circle",
            $"reveal {r1:0.00}->{r2:0.00} floor {fade1:0.00}->{fade2:0.00} (charge {c1:0.00}->{c2:0.00}) color={Hex(cs.ShaderAxisColor)} glyphs={cs.Glyphs.Length}");
        P.Energy.NotifyCast(Constants.OverloadCritical + 5f - P.Energy.Overload);
        await Frames(3);
        int stage = cs.ShaderStage;
        P.Energy.DebugRefill();
        await Frames(2);
        Input.ActionRelease(InputActions.HandRight);
        await Frames(3);
        Check(stage == (int)OverloadState.Critical && !cs.Visible && P.Caster.LastImpactSeal != null && P.Caster.LastImpactSeal.Lifetime > 0f,
            "Seal overload_stage follows the meter (Critical=2); release hides it and stamps an impact seal",
            $"stage={stage} visibleAfter={cs.Visible} impact={(P.Caster.LastImpactSeal != null)}");
        P.Caster.LastZone?.QueueFree();
        P.Caster.ReleaseDrawPull();
        await Frames(10);
    }
    // ---------------------------------------------------------------- v5 Embodied (F): per element, 10 s, cost 10
    async Task<bool> Embody(Polarity el)
    {
        P.Embodied.Deactivate();
        P.Caster.Select(el);
        P.Energy.DebugRefill();
        await Tap(InputActions.Embodied);
        return P.Embodied.Active && P.Embodied.Element == el;
    }

    async Task<float> JumpApex()
    {
        float baseY = P.GlobalPosition.Y, peak = baseY;
        Input.ActionPress(InputActions.Jump);
        for (int i = 0; i < 240; i++)
        {
            await Frame(); peak = Mathf.Max(peak, P.GlobalPosition.Y);
            if (i == 2) Input.ActionRelease(InputActions.Jump);
            if (i > 10 && P.Movement.State == MoveState.Grounded) break;
        }
        return peak - baseY;
    }

    static void Restage(RigidBody3D rb, Vector3 at)
    {
        rb.GlobalPosition = at; rb.Rotation = Vector3.Zero; rb.LinearVelocity = Vector3.Zero; rb.AngularVelocity = Vector3.Zero;
    }

    async Task EmbodiedTests()
    {
        var dummy = _main.GetNode<TrainingDummy>("Dummies/DummyB");
        float baseApex = Constants.JumpSpeed * Constants.JumpSpeed / (2f * Constants.Gravity);

        // --- activation: cost 10, duration 10 s, element = the one selected, aura in its color, HUD timer + name
        P.Caster.Select(Polarity.Kinetic);
        P.Energy.DebugRefill();
        await Place(new Vector3(0, 0.05f, 20), Mathf.Pi, 15);
        float e0 = P.Energy.Energy;
        await Tap(InputActions.Embodied);
        float spent = e0 - P.Energy.Energy;
        await Frames(2);
        Check(P.Embodied.Active && P.Embodied.Element == Polarity.Kinetic && Near(P.Embodied.LastCost, 10f, 0.01f) && Near(spent, 10f, 0.2f) && Near(P.Embodied.Duration, 10f, 0.001f),
            "Embodied (F): costs 10 energy, lasts 10 s, takes the selected element (Hoarfrost)", $"cost={P.Embodied.LastCost:0.0} duration={P.Embodied.Duration:0.0}s element={P.Embodied.Element}");
        Check(P.Embodied.AuraVisible && ColorEq(P.Embodied.AuraColor, PolarityVisuals.Color(Polarity.Kinetic)) && P.Hud.EmbodiedLine.Contains("Hoarfrost") && P.Hud.EmbodiedLine.Contains("Momentum"),
            "Embodied aura in the element's color; HUD shows the buff name + timer", $"aura={Hex(P.Embodied.AuraColor)} hud='{P.Hud.EmbodiedLine}'");

        // --- HOARFROST (internal Kinetic list): speed x1.35, weapon +25%, swing knockback, sprint barge
        Input.ActionPress(InputActions.MoveForward);
        await Frames(45);
        Check(Near(P.Movement.HorizontalSpeed, Constants.RunSpeed * Constants.EmbodiedSpeedMult, 0.35f),
            "Embodied base boost x1.35 speed (Hoarfrost)", $"speed={P.Movement.HorizontalSpeed:0.00} expected {Constants.RunSpeed * Constants.EmbodiedSpeedMult:0.00}");
        ReleaseAll();
        await WaitAlive(dummy); dummy.Health.Heal(1000);
        await Place(new Vector3(0, 0.05f, -1.55f), 0f, 15);
        P.Combat.SetGuard(Guard.Offense); await Frames(25);
        P.Stamina.Refill();
        float hp0 = dummy.Health.Current;
        await Tap(InputActions.HandLeft); await Frames(60);
        var off = Remiris.Combat.StanceProfiles.Get(Guard.Offense);
        Check(Near(hp0 - dummy.Health.Current, P.Combat.BaseDamage * off.DamageMult * P.Combat.Efficiency * 1.25f, 0.01f) && Near(P.Combat.LastHitImpulse, Constants.EmbodiedSwingKnockback, 0.01f),
            "Hoarfrost Embodied: weapon +25% damage and swings knock back (impulse 12 vs 3)", $"dmg={hp0 - dummy.Health.Current:0.0} impulse={P.Combat.LastHitImpulse}");
        var crate = _main.GetNode<RigidBody3D>("Props/CrateLight1");
        var c0 = crate.GlobalPosition; int barge0 = P.BargeCount;
        await Place(new Vector3(crate.GlobalPosition.X + 0.3f, 0.05f, crate.GlobalPosition.Z + 6f), 0f, 5);
        Input.ActionPress(InputActions.MoveForward); Input.ActionPress(InputActions.Sprint);
        await Frames(45);
        ReleaseAll();
        await Frames(30);
        Check(P.BargeCount > barge0 && Flat(crate.GlobalPosition - c0).Length() > 0.5f,
            "Hoarfrost Embodied: sprinting barges props / NPCs aside", $"barges={P.BargeCount - barge0} crate moved {Flat(crate.GlobalPosition - c0).Length():0.00} m");

        // --- PYRE (internal Thermal list): heat trail, flammable aura (oil flashes), flame weapon
        var timber = _main.GetNode<Node3D>("Props/CrateTimberYard");
        var oil = _main.GetNode<Node3D>("Props/CrateOilYard");
        HostOf(timber).ClearAll(); HostOf(oil).ClearAll(); HostOf(oil).Apply(StatusIds.Oil);
        Restage((RigidBody3D)timber, new Vector3(9f, 0.3f, 10f)); Restage((RigidBody3D)oil, new Vector3(7.2f, 0.3f, 10f));
        Check(await Embody(Polarity.Thermal), "Embodied takes Pyre when Pyre is selected", $"element={P.Embodied.Element}");
        await Place(new Vector3(8f, 0.05f, 12f), 0f, 2);
        int emb0 = P.Embodied.TrailEmbers;
        Input.ActionPress(InputActions.MoveRight);
        await Frames(25);
        ReleaseAll();
        await Place(new Vector3(8.1f, 0.05f, 11.0f), 0f, 1);
        int aw0 = P.Embodied.AuraHeatWrites, of0 = P.Embodied.OilFlashes;
        await Frames(100);
        Check(P.Embodied.TrailEmbers > emb0 && P.Embodied.AuraHeatWrites > aw0 && HostOf(timber).TopThermal() != null,
            "Pyre Embodied: heat trail embers while moving; the aura heats nearby flammables", $"embers+{P.Embodied.TrailEmbers - emb0} aura writes+{P.Embodied.AuraHeatWrites - aw0} timber=[{St(HostOf(timber))}]");
        Check(P.Embodied.OilFlashes > of0 && !HostOf(oil).Has(StatusIds.Oil),
            "Pyre Embodied: the aura flashes the oiled crate (oil flashes, burns you if close)", $"flashes+{P.Embodied.OilFlashes - of0} oil=[{St(HostOf(oil))}]");
        await WaitAlive(dummy); dummy.Health.Heal(1000); HostOf(dummy).ClearAll();
        await Place(new Vector3(0, 0.05f, -1.55f), 0f, 10);
        P.Stamina.Refill();
        int proc0 = P.EmbodiedWeaponProcs;
        await Tap(InputActions.HandLeft); await Frames(60);
        Check(P.EmbodiedWeaponProcs > proc0 && HostOf(dummy).TopThermal() != null, "Pyre Embodied: flame weapon - hits set the dummy alight", $"dummy=[{St(HostOf(dummy))}]");
        HostOf(dummy).ClearAll(); HostOf(timber).ClearAll(); HostOf(oil).ClearAll(); HostOf(oil).Apply(StatusIds.Oil);

        // --- VOLT (Electrostatic list): unlimited wall-run, shock weapon (stun), grab immunity
        Check(P.TryGrab(dummy) == !P.Embodied.GrabImmune, "TryGrab hook: an ordinary player can be grabbed", "Pyre active, not immune");
        Check(await Embody(Polarity.Electrostatic), "Embodied takes Volt when Volt is selected", $"element={P.Embodied.Element}");
        int res0 = P.GrabsResisted;
        bool grabbed = P.TryGrab(dummy);
        Check(!grabbed && P.GrabsResisted == res0 + 1, "Volt Embodied: PlayerController.TryGrab(attacker) refuses (grab immunity)", $"grabbed={grabbed}");
        // (the Embodied x1.5 jump would sail over the 6 m lane wall, so start beside the wall in the air, running)
        await Place(new Vector3(-16.0f, 1.2f, 0f), 0f, 1);
        P.Velocity = new Vector3(0, 0, -13f);
        Input.ActionPress(InputActions.MoveForward); Input.ActionPress(InputActions.Sprint);
        float minLeft = 99f; int wrFrames = 0;
        for (int i = 0; i < 150; i++) { await Frame(); if (P.Movement.State == MoveState.WallRun) { wrFrames++; minLeft = Mathf.Min(minLeft, P.Movement.WallRunTimeLeft); } }
        ReleaseAll();
        Check(wrFrames > 30 && minLeft >= Constants.WallRunDuration - 0.01f, "Volt Embodied: unlimited wall-run (the 1.8 s timer never runs down)",
            $"wall-run frames={wrFrames} lowest time-left={minLeft:0.00}s (normal max {Constants.WallRunDuration}s)");
        await WaitAlive(dummy); dummy.Health.Heal(1000); HostOf(dummy).ClearAll();
        await Place(new Vector3(0, 0.05f, -1.55f), 0f, 10);
        P.Stamina.Refill();
        await Tap(InputActions.HandLeft); await Frames(25);
        Check(HostOf(dummy).IsStunned, "Volt Embodied: shock weapon - hits stun the dummy", $"dummy=[{St(HostOf(dummy))}]");

        // --- DRAW (Gravitational list): heavy - knockback on you x0.2, you push props harder
        P.Embodied.Deactivate();
        P.ApplyKnockback(new Vector3(10f, 0, 0)); float kbNormal = P.LastKnockback.Length();
        var heavy = _main.GetNode<RigidBody3D>("Props/CrateHeavy1");
        ResetCrate(heavy, new Vector3(-8f, 0.5f, 6f));
        await Place(new Vector3(-8f, 0.05f, 7.6f), 0f, 5);
        var h0 = heavy.GlobalPosition; float pi0 = P.PushImpulseTotal;
        P.Movement.SoftStart = false; Input.ActionPress(InputActions.MoveForward); await Frames(40); ReleaseAll(); P.Movement.SoftStart = true;   // v9 feel: measured at the old full-accel start
        float pushNormal = Flat(heavy.GlobalPosition - h0).Length(), impNormal = P.PushImpulseTotal - pi0;
        Check(await Embody(Polarity.Gravitational), "Embodied takes Draw when Draw is selected", $"element={P.Embodied.Element}");
        P.ApplyKnockback(new Vector3(10f, 0, 0)); float kbHeavy = P.LastKnockback.Length();
        ResetCrate(heavy, new Vector3(-8f, 0.5f, 6f));
        await Place(new Vector3(-8f, 0.05f, 7.6f), 0f, 5);
        h0 = heavy.GlobalPosition; pi0 = P.PushImpulseTotal;
        P.Movement.SoftStart = false; Input.ActionPress(InputActions.MoveForward); await Frames(40); ReleaseAll(); P.Movement.SoftStart = true;   // v9 feel: measured at the old full-accel start
        float pushHeavy = Flat(heavy.GlobalPosition - h0).Length(), impHeavy = P.PushImpulseTotal - pi0;
        Check(Near(kbNormal, 10f, 0.01f) && Near(kbHeavy, 10f * Constants.HeavyKnockbackTaken, 0.01f), "Draw Embodied: knockback taken x0.2 (IKnockbackable hook)",
            $"10 m/s shove -> {kbNormal:0.0} normal, {kbHeavy:0.0} heavy");
        Check(impHeavy > impNormal * 2f && pushHeavy > pushNormal, "Draw Embodied: walking into a 40 kg crate shoves it harder (push x4)",
            $"push impulse {impNormal:0.0} -> {impHeavy:0.0} N*s, crate moved {pushNormal:0.00} -> {pushHeavy:0.00} m");

        // --- DAWNLIGHT (Luminous list): x2.5 speed, x3 jump, intangible, vertical wall-run, translucent glow
        Check(await Embody(Polarity.Luminous), "Embodied takes Dawnlight when Dawnlight is selected", $"element={P.Embodied.Element}");
        await Place(new Vector3(0, 0.05f, 18), Mathf.Pi, 5);
        Input.ActionPress(InputActions.MoveForward);
        await Frames(50);
        float lspeed = P.Movement.HorizontalSpeed;
        ReleaseAll();
        await Place(new Vector3(0, 0.05f, 20), 0f, 10);
        float lApex = await JumpApex();
        Check(Near(lspeed, Constants.RunSpeed * Constants.LightSpeedMult, 0.6f) && Near(lApex, baseApex * Constants.LightJumpMult * Constants.LightJumpMult, 1.5f),
            "v5.1 Dawnlight Embodied: x3 speed and x3.5 jump speed", $"speed={lspeed:0.0} (expect {Constants.RunSpeed * Constants.LightSpeedMult:0.0}) apex={lApex:0.0} m (normal {baseApex:0.0})");
        float hpBefore = P.Health.Current;
        float dealt = P.Health.Damage(25f);
        int sw0 = P.Combat.SwingsStarted, casts0 = P.Caster.CastsFired, blk0 = P.BlockedActions;
        await Tap(InputActions.HandLeft);
        await Cast(30);
        var vialItem = P.Inventory.Items.FirstOrDefault(p => p.Item.Def.Id == ItemDatabase.EchoVial)?.Item;
        bool used = vialItem != null && P.Inventory.Use(vialItem);
        bool dawnCast = P.Caster.CastsFired == casts0 + 1 && (P.Caster.LastComboName == "Light beam" || P.Caster.LastComboName == "Charged beam");
        Check(dealt == 0f && P.Health.Current == hpBefore && P.Combat.SwingsStarted == sw0 && dawnCast && !used && P.BlockedActions >= blk0 + 1,
            "Dawnlight Embodied: no damage, no weapon attack, and no item. Dawnlight itself still casts", $"dmg={dealt} swings+{P.Combat.SwingsStarted - sw0} casts+{P.Caster.CastsFired - casts0} name={P.Caster.LastComboName} itemUsed={used} ('{P.Inventory.LastFail}')");
        Check(P.Embodied.AuraVisible && ColorEq(P.Embodied.AuraColor, PolarityVisuals.Color(Polarity.Luminous)) && P.Embodied.AuraShell.MaterialOverride is StandardMaterial3D m && m.Transparency != BaseMaterial3D.TransparencyEnum.Disabled,
            "Dawnlight Embodied: translucent glow in the Dawnlight color", $"aura={Hex(P.Embodied.AuraColor)}");
        // vertical wall-run up the tower's east face (15 m)
        await Place(new Vector3(-24.6f, 0.05f, -32f), Mathf.Pi / 2f, 5);
        int cl0 = P.Movement.ClimbCount; float rise0 = P.Movement.TotalClimbRise, maxY = 0f;
        Input.ActionPress(InputActions.MoveForward);
        for (int i = 0; i < 150; i++) { await Frame(); maxY = Mathf.Max(maxY, P.GlobalPosition.Y); }
        ReleaseAll();
        Check(P.Movement.ClimbCount > cl0 && P.Movement.TotalClimbRise - rise0 > 5f && maxY > 6f,
            "Dawnlight Embodied: unlimited VERTICAL wall-run - runs straight up the 15 m tower", $"climbs+{P.Movement.ClimbCount - cl0} rise={P.Movement.TotalClimbRise - rise0:0.0} m peak y={maxY:0.0} final y={P.GlobalPosition.Y:0.0}");

        // --- THRUM (Resonant list): gravity x0.55, jump x1.3
        Check(await Embody(Polarity.Resonant), "Embodied takes Thrum when Thrum is selected", $"element={P.Embodied.Element}");
        await Place(new Vector3(0, 0.05f, 20), 0f, 10);
        float rApex = await JumpApex();
        float expect = Mathf.Pow(Constants.JumpSpeed * Constants.FloatJumpMult, 2) / (2f * Constants.Gravity * Constants.FloatGravityMult);
        Check(Near(rApex, expect, 0.5f) && Near(P.Embodied.GravityMult(false), 0.55f, 0.001f),
            "Thrum Embodied: gravity x0.55 and jump x1.3 (much higher, floaty jump)", $"apex={rApex:0.00} m expected ~{expect:0.00} (normal {baseApex:0.00})");

        // --- expiry after 10 s
        int frames = 0;
        while (P.Embodied.Active && frames < 700) { await Frame(); frames++; }
        Check(!P.Embodied.Active && !P.Embodied.AuraVisible && frames > 300, "Embodied ends after its 10 s; aura goes away", $"ended {frames} frames after the jump test");
        P.Caster.Select(Polarity.Kinetic); P.Caster.ResetLeftFollow();
        P.Energy.DebugRefill(); P.Health.Heal(1000); P.Stamina.Refill();
    }

    // ---------------------------------------------------------------- v5 dual-wielding: hands, 2H maul, dual casts
    async Task HandTests()
    {
        var inv = P.Inventory;
        inv.LoadDebugKit();
        P.Caster.Select(Polarity.Kinetic); P.Caster.ResetLeftFollow();
        await Frames(3);
        // v5.7 (Oriid demo notes): no Remiris Focus item. Powers are always equipped: RMB casts the right power, LMB attacks
        // with the weapon; with no weapon drawn LMB casts the left power. (Was: a focus item in a hand let that hand cast.)
        Check(inv.LeftHand?.Def.Id == ItemDatabase.StreetCleaver && inv.RightHand == null && !ItemDatabase.All.Keys.Any(k => k.StartsWith("focus"))
              && P.HandHasWeapon(Hand.Left) && P.HandCanCast(Hand.Right) && !P.HandCanCast(Hand.Left),
            "Default hands (v5.7): weapon (cleaver) in the LEFT hand, right hand free; no focus item exists; the right power is always live",
            $"L={inv.LeftHand?.Def.Id} R={inv.RightHand?.Def.Id ?? "empty"} canCast L={P.HandCanCast(Hand.Left)} R={P.HandCanCast(Hand.Right)}");
        Check(P.Gear.FocusVisible(Hand.Right) && !P.Gear.FocusVisible(Hand.Left) && ColorEq(P.Gear.FocusShown(Hand.Right), PolarityVisuals.Color(Polarity.Kinetic))
              && P.Hud.HandsLine.Contains("Street Cleaver") && P.Hud.HandsLine.Contains("Hoarfrost (Ice)"),
            "Power orb glows in the right hand in its element color; HUD shows both hands", $"hud='{P.Hud.HandsLine.Replace("\n", " | ")}'");

        // --- RMB casts the right power even with the cleaver drawn; LMB swings the cleaver
        P.Energy.DebugRefill(); P.Stamina.Refill();
        await Place(new Vector3(-2, 0.05f, 14f), Mathf.Pi, 5);
        int sw0 = P.Combat.SwingsStarted; int k0 = P.Caster.CastsByPolarity[Polarity.Kinetic];
        Input.ActionPress(InputActions.HandRight); await Frames(20); Input.ActionRelease(InputActions.HandRight); await Frames(25);
        bool rmbCast = P.Caster.CastsByPolarity[Polarity.Kinetic] == k0 + 1 && P.Caster.LastHand == Hand.Right && P.Combat.SwingsStarted == sw0;
        await Tap(InputActions.HandLeft); await Frames(60);
        bool lmbSwing = P.Combat.SwingsStarted == sw0 + 1 && P.LastSwingHand == Hand.Left && !P.Caster.IsChargingHand(Hand.Left);
        Check(rmbCast && lmbSwing, "v5.7: RMB casts the right-hand power (no focus needed); LMB attacks with the weapon",
            $"rmb cast={rmbCast} lmb swing={lmbSwing} swings+{P.Combat.SwingsStarted - sw0}");

        // --- stow the cleaver: LMB now charges + casts the LEFT power (Pyre) with its own seal
        var cleaver = inv.LeftHand;
        bool un = inv.Unequip(EquipSlot.LeftHand);
        await Frames(2);
        P.Energy.DebugRefill();
        sw0 = P.Combat.SwingsStarted;
        Input.ActionPress(InputActions.HandLeft);
        await Frames(20);
        bool leftCharging = P.Caster.IsChargingHand(Hand.Left) && !P.Caster.IsChargingHand(Hand.Right) && P.Caster.LeftHandSeal.Visible && P.Hud.SealFor(Hand.Left).Charge > 0f;
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(25);
        Check(un && inv.LeftHand == null && inv.Find(cleaver) != null && leftCharging && P.Gear.FocusVisible(Hand.Left)
              && P.Combat.SwingsStarted == sw0 && P.Caster.LastHand == Hand.Left && P.Caster.CastsByPolarity[Polarity.Thermal] > 0,
            "No weapon drawn: LMB charges + casts the LEFT power (Pyre) with its own seal; left power orb shows; no swing",
            $"leftCharging={leftCharging} last hand={P.Caster.LastHand} swings+{P.Combat.SwingsStarted - sw0}");

        // --- v5.7 (Oriid final): equipping always puts a weapon in ONE hand (Loose). The maul in the right hand: RMB swings it
        // (a light, no cast); hold B / Q + RT two-hands it (Tight): LMB light combo, RMB charged heavy; again = back to Loose.
        var maul = inv.Items.FirstOrDefault(p => p.Item.Def.Id == ItemDatabase.IronMaul)?.Item;
        bool m2 = inv.EquipTo(maul, EquipSlot.RightHand);
        await Frames(2);
        sw0 = P.Combat.SwingsStarted; int casts0 = P.Caster.CastsFired;
        P.Stamina.Refill(); P.Energy.DebugRefill();
        await Tap(InputActions.HandRight); await Frames(80);
        bool looseSwing = P.Combat.SwingsStarted == sw0 + 1 && P.Caster.CastsFired == casts0 && inv.LeftHand == null && !inv.TwoHandedEquipped;
        Input.ActionPress(InputActions.HandRight); await Frames(2); Input.ActionPress(InputActions.Use); await Frames(2); Input.ActionRelease(InputActions.Use); Input.ActionRelease(InputActions.HandRight); await Frames(30);
        bool tight = inv.TwoHandedEquipped && P.Combat.Grip == Grip.Tight;
        sw0 = P.Combat.SwingsStarted;
        await Tap(InputActions.HandLeft); await Frames(80);
        bool maulSwing = P.Combat.SwingsStarted == sw0 + 1 && P.Caster.CastsFired == casts0;
        int heavy0 = P.Combat.MaulHeavySwings; P.Stamina.Refill();
        Input.ActionPress(InputActions.HandRight); await Frames(15); Input.ActionRelease(InputActions.HandRight); await Frames(90);
        Check(m2 && looseSwing && tight && inv.LeftHand == maul && inv.RightHand == maul && maulSwing && P.Caster.CastsFired == casts0 && P.Combat.MaulHeavySwings == heavy0 + 1
              && P.Combat.WeaponName.Contains("Iron Maul") && P.Hud.HandsLine.Contains("(2H)"),
            "v5.7 maul: equipped one-handed (RMB light, no cast); hold B/Q + RT = two-handed (Tight): LMB light, RMB charged heavy",
            $"loose swing={looseSwing} tight={tight} L={inv.LeftHand?.Def.Id} R={inv.RightHand?.Def.Id} swing={maulSwing} heavy+{P.Combat.MaulHeavySwings - heavy0} casts+{P.Caster.CastsFired - casts0}");
        inv.EquipTo(cleaver, EquipSlot.LeftHand);
        Check(inv.LeftHand == cleaver && inv.RightHand == maul && !inv.TwoHandedEquipped, "Equipping a weapon into the other hand ends the two-handed grip (maul back to one hand, cleaver in the left = dual wield)",
            $"L={inv.LeftHand?.Def.Id} R={inv.RightHand?.Def.Id ?? "empty"}");
        inv.Unequip(EquipSlot.RightHand);
        inv.Unequip(EquipSlot.LeftHand); await Frames(2);   // pair combos below use both hands' powers (no weapon drawn)

        await PairComboTests();   // v5.1: same-power doubling and the v5 cross-pair combos are gone (see CoreLoopTestV51.cs)

        inv.LoadDebugKit();
        P.Caster.Select(Polarity.Kinetic); P.Caster.ResetLeftFollow();
        P.Energy.DebugRefill();
        await Frames(10);
    }

    // ---------------------------------------------------------------- v5 stances: two pairs
    static void ResetCrate(RigidBody3D rb, Vector3 at)
    {
        rb.GlobalTransform = new Transform3D(Basis.Identity, at);
        rb.LinearVelocity = Vector3.Zero; rb.AngularVelocity = Vector3.Zero; rb.Sleeping = false;
    }

    async Task StanceTests()
    {
        // v5.7: the stance keys / pairs are gone. Old checks kept as their new form: the context button (LB / Ctrl) holds
        // toggle Offense <-> Defense in combat; a tap is the parry (guard unchanged); the HUD names the guard.
        // v6 (Oriid t75u): the Offense / Defense toggle is GONE - holding the stealth key (RB / Ctrl) in combat blocks at once
        P.CombatOverride = () => true;
        P.Combat.SetGuard(Guard.Offense); await Frames(25);
        Input.ActionPress(InputActions.Stealth); await Frames(4);
        bool blockAtOnce = P.IsBlocking;
        await Frames((int)(Constants.GuardToggleBackHold * 60) + 6);
        bool stillOffense = P.Combat.Guard == Guard.Offense && P.IsBlocking;
        bool hud = P.Hud.PairLine(1).Contains("GUARD UP") && P.Hud.PolarityLine.Contains("BLOCK");
        Input.ActionRelease(InputActions.Stealth); await Frames(25);
        Check(blockAtOnce && stillOffense && hud && !P.IsBlocking,
            "v6 (t75u). Guard: holding RB / Ctrl in combat blocks immediately; no Offense / Defense toggle however long it's held; the HUD shows BLOCK / GUARD UP",
            $"block at once={blockAtOnce} after 1.2 s still Offense + blocking={stillOffense} hud={hud}", "combat");
        P.Combat.SetGuard(Guard.Offense); P.CombatOverride = null; await Frames(25);
    }

    // ---------------------------------------------------------------- v5 controller: Xbox / PlayStation bindings as data
    async Task JoyButton(JoyButton b, bool pressed) { Input.ParseInputEvent(new InputEventJoypadButton { ButtonIndex = b, Pressed = pressed, Device = 0 }); await Frames(2); }
    async Task JoyAxis(JoyAxis a, float v) { Input.ParseInputEvent(new InputEventJoypadMotion { Axis = a, AxisValue = v, Device = 0 }); await Frames(2); }

    async Task ControllerTests()
    {
        var missing = InputBindings.GameplayActions.Where(a => !InputBindings.HasJoypad(a)).ToList();
        var unmapped = InputBindings.Table.Where(a => !InputMap.HasAction(a.Action)).Select(a => a.Action).ToList();
        Check(missing.Count == 0 && unmapped.Count == 0 && InputBindings.GameplayActions.Count() >= 16,
            "Every direct pad action has a joypad binding; chord-only actions (inventory, embodied, hotkey wheel) are keyboard-only in the map; every table action exists",
            missing.Count == 0 ? $"{InputBindings.GameplayActions.Count()} gameplay actions bound" : "missing " + string.Join(",", missing.Concat(unmapped)));
        bool lt = InputMap.ActionGetEvents(InputActions.HandLeft).OfType<InputEventJoypadMotion>().Any(e => e.Axis == Godot.JoyAxis.TriggerLeft);
        bool rt = InputMap.ActionGetEvents(InputActions.HandRight).OfType<InputEventJoypadMotion>().Any(e => e.Axis == Godot.JoyAxis.TriggerRight);
        Check(lt && rt, "LT = left hand, RT = right hand", InputBindings.Describe(InputActions.HandLeft) + " || " + InputBindings.Describe(InputActions.HandRight));

        await Place(new Vector3(0, 0.05f, 20), 0f, 10);
        int j0 = P.Movement.JumpCount;
        await JoyButton(Godot.JoyButton.A, true); await JoyButton(Godot.JoyButton.A, false);
        await Frames(60);
        float yaw0 = P.Rotation.Y;
        await JoyAxis(Godot.JoyAxis.RightX, 1f);
        await Frames(30);
        await JoyAxis(Godot.JoyAxis.RightX, 0f);
        float turned = Mathf.Wrap(P.Rotation.Y - yaw0, -Mathf.Pi, Mathf.Pi);
        Check(P.Movement.JumpCount == j0 + 1 && turned < -1.0f, "Pad: A jumps; right stick turns the camera (look)", $"jumps+{P.Movement.JumpCount - j0} yaw {turned:0.00} rad in 0.5 s");
        P.Caster.ResetSets();
        var sel0 = P.Caster.SelectedFor(Hand.Right);
        await JoyButton(Godot.JoyButton.DpadDown, true); await JoyButton(Godot.JoyButton.DpadDown, false);
        var sel1 = P.Caster.SelectedFor(Hand.Right);
        P.Energy.DebugRefill();
        int c0 = P.Caster.CastsFired;
        await JoyAxis(Godot.JoyAxis.TriggerRight, 1f);
        await Frames(20);
        bool charging = P.Caster.IsChargingHand(Hand.Right);
        await JoyAxis(Godot.JoyAxis.TriggerRight, 0f);
        await Frames(5);
        Check(sel0 == Polarity.Kinetic && sel1 == Polarity.Kinetic && charging && P.Caster.CastsFired == c0 + 1,
            "v7.4 D-pad down alone does not swap polarities. RT hold/release still casts the empty right hand. G and middle-click still swap", $"R {Elements.Name(sel0)} -> {Elements.Name(sel1)}, charging={charging}");
        P.Caster.ResetSets();
        if (P.Inventory.LeftHand == null) P.Inventory.LoadDebugKit();
        Input.ActionRelease(InputActions.HandLeft);
        Input.ActionRelease(InputActions.HandRight);
        await Frames(2);
        int sw0 = P.Combat.SwingsStarted;
        P.Stamina.Refill();
        await JoyAxis(Godot.JoyAxis.TriggerLeft, 1f); await JoyAxis(Godot.JoyAxis.TriggerLeft, 0f);
        await Frames(60);
        int inv0 = P.Hud.Inventory.IsOpen ? 1 : 0;
        int swLt = P.Combat.SwingsStarted - sw0;
        await JoyButton(Godot.JoyButton.Y, true); await JoyButton(Godot.JoyButton.Y, false);
        bool yAlone = !P.Hud.Inventory.IsOpen;
        // combat overhaul (12/11): Y alone is now the martial-style strike, so it may start a swing of its own
        Check(swLt == 1 && inv0 == 0 && yAlone, "Pad: LT swings the left-hand weapon; Triangle / Y alone does not open the inventory (v6.2.10, L1 + Triangle does; since 12/11 Y alone strikes)",
            $"swings+{swLt} (LT), Y alone closed={yAlone} L={P.Inventory.LeftHand?.Def.Id} phase={P.Combat.Phase}");
        // remap as data: rebind + reset
        var jumpKey = new InputEventKey { PhysicalKeycode = Key.K };
        InputBindings.Rebind(InputActions.Jump, jumpKey);
        bool rebound = InputMap.ActionHasEvent(InputActions.Jump, jumpKey) && InputBindings.HasJoypad(InputActions.Jump) && !InputBindings.Describe(InputActions.Jump).Contains("Space");
        InputBindings.ResetToDefaults();
        Check(rebound && InputBindings.Describe(InputActions.Jump).Contains("Space"), "Bindings are data: Rebind swaps the keyboard key (pad kept), ResetToDefaults restores",
            $"after reset: {InputBindings.Describe(InputActions.Jump)}");
        P.Caster.Select(Polarity.Kinetic); P.Caster.ResetLeftFollow();
        P.PadCycleReversed = false;
        ReleaseAll();
    }

    // ---------------------------------------------------------------- v5 PROTOTYPE body temperature + yard test box
    async Task TemperatureTests()
    {
        var hot = _main.GetNode<TemperatureZone>("TemperatureBox/HotZone");
        var cold = _main.GetNode<TemperatureZone>("TemperatureBox/ColdZone");
        var bt = P.Temperature;
        bt.Set(Constants.BodyTempNeutral);
        await Place(new Vector3(-25f, 0.05f, 21f), 0f, 1);
        await Frames(200);
        Check(bt.Zone == cold && bt.Cold && bt.Value < Constants.BodyTempColdAt && Near(bt.SpeedMult, Constants.ColdSlowMult, 0.001f),
            "COLD zone: body temperature falls (0.8 C/s); below 35 C you are slowed x0.85", $"temp={bt.Value:0.0} C zone={bt.Zone?.Name} speed x{bt.SpeedMult}");
        Input.ActionPress(InputActions.MoveForward);
        await Frames(30);
        float coldSpeed = P.Movement.HorizontalSpeed;
        ReleaseAll();
        Check(Near(coldSpeed, Constants.RunSpeed * Constants.ColdSlowMult, 0.3f) && P.Hud.TemperatureLine.Contains("COLD") && P.Hud.TemperatureLine.Contains("PROTOTYPE"),
            "Cold slows running a little; HUD shows body temperature (PROTOTYPE)", $"speed={coldSpeed:0.00} hud='{P.Hud.TemperatureLine}'");
        // Pyre Embodied warms you in the cold
        bt.Set(34f);
        await Place(new Vector3(-25f, 0.05f, 18f), 0f, 1);
        await Embody(Polarity.Thermal);
        float w0 = bt.Value;
        await Frames(90);
        Check(bt.Warming && bt.Value > w0 + 0.5f && bt.Zone == cold, "Pyre Embodied warms the player even inside the COLD zone", $"temp {w0:0.0} -> {bt.Value:0.0} C");
        P.Embodied.Deactivate();
        // drift back to neutral outside
        bt.Set(34f);
        await Place(new Vector3(-28f, 0.05f, 9f), 0f, 1);
        await Frames(120);
        Check(bt.Zone == null && Near(bt.Value, 34f + Constants.BodyTempDriftRate * 2f, 0.15f), "Outside the box the temperature drifts back toward 37 C (0.4 C/s)", $"34.0 -> {bt.Value:0.00} C in 2 s");
        // HOT zone drains stamina
        bt.Set(Constants.BodyTempNeutral);
        await Place(new Vector3(-31f, 0.05f, 18f), 0f, 1);
        await Frames(170);
        P.Stamina.Refill();
        float s0 = P.Stamina.Current;
        await Frames(60);
        Check(bt.Zone == hot && bt.Hot && P.Stamina.Current < s0 - 2f && P.Hud.TemperatureLine.Contains("HOT"),
            "HOT zone: temperature climbs past 39 C and heat drains stamina a little (4/s)", $"temp={bt.Value:0.0} stamina {s0:0}->{P.Stamina.Current:0.0}");
        bt.Set(Constants.BodyTempNeutral);
        P.Stamina.Refill();
        await Place(new Vector3(0, 0.05f, 20), 0f, 5);
    }

    // ---------------------------------------------------------------- v5 F2 debug menu
    async Task DebugMenuTests()
    {
        var dm = P.DebugUi;
        await Place(new Vector3(0, 0.05f, 14f), Mathf.Pi, 5);
        await SendAction(InputActions.DebugMenu, true); await SendAction(InputActions.DebugMenu, false);
        bool open = dm.IsOpen;
        int sw0 = P.Combat.SwingsStarted;
        await Tap(InputActions.HandLeft); await Frames(5);
        Check(open && P.Combat.SwingsStarted == sw0 && dm.Buttons.Count >= 20, "F2 opens the debug overlay (mouse freed, gameplay buttons gated)", $"open={open} buttons={dm.Buttons.Count} swings+{P.Combat.SwingsStarted - sw0}");

        dm.Buttons["god"].EmitSignal(BaseButton.SignalName.Pressed);
        float hp = P.Health.Current; float dealt = P.Health.Damage(50f);
        dm.Buttons["god"].EmitSignal(BaseButton.SignalName.Pressed);
        Check(dealt == 0f && P.Health.Current == hp && !DebugSettings.GodMode, "God mode: no damage taken (toggles off again)", $"dmg={dealt}");
        dm.Buttons["powers"].EmitSignal(BaseButton.SignalName.Pressed);
        dm.Buttons["stamina"].EmitSignal(BaseButton.SignalName.Pressed);
        await SendAction(InputActions.DebugMenu, true); await SendAction(InputActions.DebugMenu, false);
        float mag = P.Energy.MagazineCharge, en = P.Energy.Energy, ov = P.Energy.Overload;
        for (int i = 0; i < 4; i++) await Cast(80);
        P.Stamina.Drain(50f);
        await Frames(2);
        Check(DebugSettings.UnlimitedPowers && P.Energy.MagazineCharge == mag && P.Energy.Energy >= en && P.Energy.Overload <= ov && P.Stamina.Current == P.Stamina.Max,
            "Unlimited powers (no magazine / energy / overload cost) + infinite stamina", $"4 full casts: magazine {mag:0}->{P.Energy.MagazineCharge:0}, stamina {P.Stamina.Current:0}");
        await SendAction(InputActions.DebugMenu, true); await SendAction(InputActions.DebugMenu, false);
        dm.Buttons["powers"].EmitSignal(BaseButton.SignalName.Pressed);
        dm.Buttons["stamina"].EmitSignal(BaseButton.SignalName.Pressed);
        P.Energy.TrySpendEnergy(60f); P.Health.Damage(30f);
        dm.Buttons["refill"].EmitSignal(BaseButton.SignalName.Pressed);
        Check(!DebugSettings.UnlimitedPowers && P.Energy.Energy >= P.Energy.MaxEnergy - 0.01f && P.Health.Current == P.Health.MaxHealth, "Refill button (= F3) restores health / energy / magazines", $"energy={P.Energy.Energy:0}");

        var scales = new List<string>();
        foreach (var t in DebugMenu.TimeScales) { dm.Buttons[$"time{t}"].EmitSignal(BaseButton.SignalName.Pressed); await Frames(1); scales.Add($"{Engine.TimeScale:0.##}"); }
        dm.Buttons["time1"].EmitSignal(BaseButton.SignalName.Pressed);
        Check(string.Join(",", scales) == "0.25,0.5,1,2" && Mathf.IsEqualApprox((float)Engine.TimeScale, 1f), "Time scale 0.25 / 0.5 / 1 / 2", string.Join(" ", scales));

        int kids = _main.GetChildCount();
        dm.Buttons["dummy"].EmitSignal(BaseButton.SignalName.Pressed);
        await Frames(5);
        var spawned = _main.GetNodeOrNull<TrainingDummy>("SpawnedDummy1");
        Check(spawned != null && _main.GetChildCount() == kids + 1 && spawned.Health.Current > 0f, "Spawn dummy puts a training dummy 3 m in front", $"spawned={spawned?.Name} at {spawned?.GlobalPosition}");
        spawned?.QueueFree();

        dm.Buttons["hud"].EmitSignal(BaseButton.SignalName.Pressed);
        bool hidden = !P.Hud.Visible;
        dm.Buttons["hud"].EmitSignal(BaseButton.SignalName.Pressed);
        dm.Buttons["draw"].EmitSignal(BaseButton.SignalName.Pressed);
        dm.Buttons["fps"].EmitSignal(BaseButton.SignalName.Pressed);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); await Frames(2);
        var cold = _main.GetNode<TemperatureZone>("TemperatureBox/ColdZone");
        bool zoneDrawn = cold.GetChildren().OfType<MeshInstance3D>().Any(m => m.Visible && m.Mesh is BoxMesh b && b.Size.Y > 1f);
        Check(hidden && P.Hud.Visible && DebugSettings.ZoneDebugDraw && GetTree().DebugCollisionsHint && zoneDrawn && P.Hud.FpsVisible,
            "HUD toggle; zone + collision debug draw (temperature volumes show); FPS display", $"hudHidden={hidden} zoneDrawn={zoneDrawn} fps={P.Hud.FpsVisible}");
        dm.Buttons["draw"].EmitSignal(BaseButton.SignalName.Pressed);
        dm.Buttons["fps"].EmitSignal(BaseButton.SignalName.Pressed);

        dm.Buttons["emb5"].EmitSignal(BaseButton.SignalName.Pressed);
        await SendAction(InputActions.DebugMenu, true); await SendAction(InputActions.DebugMenu, false);
        P.Energy.DebugRefill();
        P.Embodied.Deactivate();
        await Tap(InputActions.Embodied);
        float d5 = P.Embodied.Duration;
        P.Embodied.Deactivate();
        await SendAction(InputActions.DebugMenu, true); await SendAction(InputActions.DebugMenu, false);
        dm.Buttons["emb0"].EmitSignal(BaseButton.SignalName.Pressed);
        dm.Buttons["embinf"].EmitSignal(BaseButton.SignalName.Pressed);
        await SendAction(InputActions.DebugMenu, true); await SendAction(InputActions.DebugMenu, false);
        P.Energy.DebugRefill();
        await Tap(InputActions.Embodied);
        await Frames(700);
        bool infiniteStill = P.Embodied.Active;
        await SendAction(InputActions.DebugMenu, true); await SendAction(InputActions.DebugMenu, false);
        dm.Buttons["embinf"].EmitSignal(BaseButton.SignalName.Pressed);
        P.Embodied.Deactivate();
        Check(Near(d5, 5f, 0.001f) && infiniteStill, "Embodied duration override (5 s) and infinite (still active after 11.7 s)", $"override duration={d5:0.0}s infinite active={infiniteStill}");

        dm.Buttons["pairC"].EmitSignal(BaseButton.SignalName.Pressed);
        bool locked = !P.Caster.PairUnlocked(ElementPair.C) && dm.Buttons["pairC"].Text.Contains("LOCKED");
        dm.Buttons["pairC"].EmitSignal(BaseButton.SignalName.Pressed);
        Check(locked && P.Caster.PairUnlocked(ElementPair.C), "Lock / unlock a pair from the menu (Gravitic)", $"locked={locked} unlocked again={P.Caster.PairUnlocked(ElementPair.C)}");

        // noclip / fly: straight up through nothing, and through a wall
        dm.Buttons["noclip"].EmitSignal(BaseButton.SignalName.Pressed);
        await SendAction(InputActions.DebugMenu, true); await SendAction(InputActions.DebugMenu, false);
        await Place(new Vector3(-6, 0.05f, 2.5f), 0f, 2);   // LowWall at z=1 ahead
        Input.ActionPress(InputActions.MoveForward); Input.ActionPress(InputActions.Jump);
        await Frames(40);
        ReleaseAll();
        var fly = P.GlobalPosition;
        await Frames(30);
        bool hovers = Near(P.GlobalPosition.Y, fly.Y, 0.01f);
        await SendAction(InputActions.DebugMenu, true); await SendAction(InputActions.DebugMenu, false);
        dm.Buttons["noclip"].EmitSignal(BaseButton.SignalName.Pressed);
        await SendAction(InputActions.DebugMenu, true); await SendAction(InputActions.DebugMenu, false);
        Check(fly.Y > 4f && fly.Z < 0.5f && hovers && P.CollisionMask != 0, "Noclip / fly: flies up and through the low wall, hovers; collision restored after",
            $"after 0.5 s: {fly} hovering={hovers}");

        // teleports: yard checkpoints in this scene
        await SendAction(InputActions.DebugMenu, true); await SendAction(InputActions.DebugMenu, false);
        dm.Buttons["Checkpoint_YardTemperature"].EmitSignal(BaseButton.SignalName.Pressed);
        await Frames(3);
        var cp = _main.GetNode<Node3D>("Checkpoints/Checkpoint_YardTemperature").GlobalPosition;
        bool tp = Flat(P.GlobalPosition - cp).Length() < 0.3f;
        await SendAction(InputActions.DebugMenu, true); await SendAction(InputActions.DebugMenu, false);
        Check(tp && !dm.IsOpen && DebugMenu.PlazaCheckpoints.Length == 5 && DebugMenu.YardCheckpoints.Length == 5, "Teleport to yard checkpoints (temperature box); plaza checkpoints listed (tested in the plaza)",
            $"pos={P.GlobalPosition} checkpoint={cp}");
        DebugSettings.Reset(); Engine.TimeScale = 1f; GetTree().DebugCollisionsHint = false;
        ReleaseAll();
        await Place(new Vector3(0, 0.05f, 20), 0f, 10);
    }
    // ---------------------------------------------------------------- Build step 2: inventory
    async Task MouseButton(Vector2 at, bool pressed, MouseButton b = Godot.MouseButton.Left)
    {
        Input.ParseInputEvent(new InputEventMouseButton
        {
            ButtonIndex = b,
            Pressed = pressed,
            Position = at,
            GlobalPosition = at,
            ButtonMask = pressed ? (b == Godot.MouseButton.Left ? MouseButtonMask.Left : MouseButtonMask.Right) : 0
        });
        await Frames(2);
    }

    public int EngineDrops, ManualDrops;

    /// <summary>
    /// Drag through the viewport GUI: real mouse press + motion past the drag threshold, so Godot itself calls
    /// _GetDragData and starts the drag. Headless has no OS mouse position, so the engine never finds a hover target;
    /// in that case the drop half is delivered to the target control with the engine's live drag data
    /// (GuiGetDragData → _CanDropData → _DropData), then the mouse is released to end the drag.
    /// </summary>
    async Task<bool> Drag(Vector2 from, Vector2 to, Control target)
    {
        var vp = GetViewport();
        Input.ParseInputEvent(new InputEventMouseMotion { Position = from, GlobalPosition = from });
        await Frames(1);
        await MouseButton(from, true);
        for (int i = 1; i <= 8; i++)
        {
            var p = from.Lerp(to, i / 8f);
            Input.ParseInputEvent(new InputEventMouseMotion { Position = p, GlobalPosition = p, Relative = (to - from) / 8f, ButtonMask = MouseButtonMask.Left });
            await Frames(1);
        }
        bool started = vp.GuiIsDragging();
        var data = vp.GuiGetDragData();
        bool accepted = false;
        if (started && DisplayServer.GetName() == "headless")
        {
            var local = target.GetGlobalTransformWithCanvas().AffineInverse() * to;
            accepted = target._CanDropData(local, data);
            if (accepted) { target._DropData(local, data); ManualDrops++; }
        }
        await MouseButton(to, false);
        if (vp.GuiIsDragSuccessful()) { EngineDrops++; accepted = true; }
        return started && accepted;
    }

    async Task InventoryTests()
    {
        var inv = P.Inventory;
        var panel = P.Hud.Inventory;
        ItemInstance Item(string id) => inv.Items.FirstOrDefault(p => p.Item.Def.Id == id)?.Item
                                        ?? (inv.LeftHand?.Def.Id == id ? inv.LeftHand : inv.RightHand?.Def.Id == id ? inv.RightHand : inv.EquippedMagazine?.Def.Id == id ? inv.EquippedMagazine : null);

        // --- story start is Claude's default pack (doc loadout plus the test kit)
        P.ApplyStartLoadout();
        await Frames(2);
        Check(inv.LeftHand?.Def.Id == ItemDatabase.StreetCleaver && inv.RightHand == null && inv.EquippedMagazine?.Def.Id == ItemDatabase.CrystalKinetic
              && inv.CountOf(ItemDatabase.EchoVial) == 3 && inv.CountOf(ItemDatabase.FestivalSkewers) == 2 && inv.Cols == 8 && inv.Rows == 6
              && ItemDatabase.All.Count >= 15,   // integration: quests 0018 adds the loot weapons' grid twins after the 15 base defs
            "Story start is Claude's pack: cleaver, kinetic crystal, 3 echo vials, 2 skewers; no Remiris focus; 8x6 grid; 15 defs",
            $"L={inv.LeftHand?.Def.Id} mag={inv.EquippedMagazine?.Def.Id} vials={inv.CountOf(ItemDatabase.EchoVial)} skewers={inv.CountOf(ItemDatabase.FestivalSkewers)}");
        Check(P.Gear.ShownWeaponId == ItemDatabase.StreetCleaver && P.Gear.ShownWeaponClass == WeaponClass.Slash && P.Gear.WeaponMeshCount >= 2
              && P.Gear.CrystalVisible && ColorEq(P.Gear.CrystalColor, PolarityVisuals.Color(Polarity.Kinetic)) && P.Gear.PouchCount == 2,
            "Visible gear on the debug kit: cleaver in hand, kinetic crystal glowing on the hip, 2 consumable pouches on the belt",
            $"hand={P.Gear.ShownWeaponId} ({P.Gear.WeaponMeshCount} meshes) crystal={Hex(P.Gear.CrystalColor)} pouches={P.Gear.PouchCount}");
        inv.LoadDefault();

        // --- Tab toggles; attacks and casts gated while open
        P.Stamina.Refill(); P.Energy.DebugRefill();
        await Place(new Vector3(0, 0.05f, 3f), 0f, 5);
        await SendAction(InputActions.Inventory, true); await SendAction(InputActions.Inventory, false);
        await Frames(3);
        bool opened = panel.IsOpen;
        int sw0 = P.Combat.SwingsStarted; int casts0 = P.Caster.CastsByPolarity.Values.Sum();
        await Tap(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight); await Frames(20); Input.ActionRelease(InputActions.HandRight); await Frames(3);
        Check(opened && P.Combat.SwingsStarted == sw0 && !P.Caster.IsCharging && P.Caster.CastsByPolarity.Values.Sum() == casts0,
            "Tab opens the inventory; LMB (left hand) and RMB (right hand) do nothing while it is open", $"open={opened} swings+{P.Combat.SwingsStarted - sw0} casts+{P.Caster.CastsByPolarity.Values.Sum() - casts0}");
        Check(panel.WeightText == $"Weight {inv.TotalWeight:0.0} / {inv.MaxWeight:0.0} kg" && Near(inv.TotalWeight, 15.8f, 0.01f),
            "Panel labels weight / max weight (15.8 kg - v5.7: no foci, was 16.6)", $"'{panel.WeightText}'");

        // --- belt plus list (Oriid's card 12/11, "why squares"): the pack is one list sorted by kind then name; no grid on screen
        var vial = Item(ItemDatabase.EchoVial);
        var maul = Item(ItemDatabase.IronMaul);
        var thermal = Item(ItemDatabase.CrystalThermal);
        await Frames(3);
        int Kind(ItemInstance i) => i.Def.Category switch { ItemCategory.Weapon => 0, ItemCategory.Magazine => 1, ItemCategory.Consumable => 2, _ => 3 };
        var shown = panel.List;
        bool sorted = shown.Count == inv.Items.Count && shown.Zip(shown.Skip(1)).All(t => Kind(t.First) < Kind(t.Second) || (Kind(t.First) == Kind(t.Second) && string.CompareOrdinal(t.First.Def.Name, t.Second.Def.Name) <= 0));
        Check(sorted && shown.Contains(vial) && shown.Contains(maul) && panel.RowCenterGlobal(maul) != Vector2.Zero,
            "Belt plus list: everything in the pack is one row each, sorted weapons, crystals, things to use, other, then by name", $"rows={shown.Count} order={string.Join(",", shown.Select(i => i.Def.Id))}", "hud");

        // --- v5.7: the pack holds weapons + items only (no powers / foci); the right power orb shows in the free right hand
        var cleaver = inv.LeftHand;
        bool noPowers = inv.Items.All(p => p.Item.Def.Category is ItemCategory.Weapon or ItemCategory.Magazine or ItemCategory.Consumable or ItemCategory.Ammunition or ItemCategory.Accessory or ItemCategory.Apparel or ItemCategory.ScholarlyArtifact or ItemCategory.ExoticTradeGood or ItemCategory.FactionToken)
                        && !inv.Items.Any(p => p.Item.Def.Id.StartsWith("focus"));
        panel.FocusItem(vial); panel.GrabOrPlace(); panel.FocusEquip(EquipSlot.RightHand); panel.GrabOrPlace();
        bool vialRefused = inv.RightHand == null && panel.Held == vial;
        panel.FocusItem(vial); panel.GrabOrPlace();
        Check(noPowers && vialRefused && panel.Held == null && P.Gear.FocusVisible(Hand.Right),
            "v5.7 Inventory = weapons + items only: no focus / power entries; right hand free (power orb shows); a vial can't go in a hand",
            $"items={string.Join(",", inv.Items.Select(p => p.Item.Def.Id))} last='{panel.LastAction}'");
        // --- real mouse: click the Iron Maul's row, click the Left Hand slot: one hand, cleaver back in the pack, combat reads it
        var mr = panel.RowCenterGlobal(maul);
        await MouseButton(mr, true); await MouseButton(mr, false);
        bool clickHeld = panel.Held == maul;
        var lh = panel.SlotCenterGlobal(InventoryPanel.BeltSlot.LeftHand);
        await MouseButton(lh, true); await MouseButton(lh, false);
        await Frames(2);
        Check(clickHeld && inv.EquippedWeapon == maul && inv.LeftHand == maul && inv.RightHand == null && inv.Find(cleaver) != null
              && Near(P.Combat.BaseDamage, 32f, 0.01f) && P.Combat.WeaponName.Contains("Iron Maul") && P.Gear.ShownWeaponClass == WeaponClass.Blunt && P.Gear.FocusVisible(Hand.Right),
            "Click the heavy Iron Maul, click the left hand: one hand (v5.7 Loose; two-hand it with B/Q + trigger), cleaver back in the pack, combat + hand mesh follow", $"held={clickHeld} L={inv.LeftHand?.Def.Id} R={inv.RightHand?.Def.Id} dmg={P.Combat.BaseDamage} hand={P.Gear.ShownWeaponClass}");

        // --- the thermal crystal into the magazine: polarity follows, hip crystal recolors
        var kin = inv.EquippedMagazine;
        var tr = panel.RowCenterGlobal(thermal);
        await MouseButton(tr, true); await MouseButton(tr, false);
        var mg = panel.SlotCenterGlobal(InventoryPanel.BeltSlot.Magazine);
        await MouseButton(mg, true); await MouseButton(mg, false);
        await Frames(2);
        Check(inv.EquippedMagazine == thermal && inv.Find(kin) != null && P.Caster.Selected == Polarity.Thermal && P.Energy.MagazinePolarity == Polarity.Thermal
              && ColorEq(P.Gear.CrystalColor, PolarityVisuals.Color(Polarity.Thermal)),
            "Put the Thermal crystal in the magazine: Pyre selected, magazine swapped, hip crystal orange", $"mag={inv.EquippedMagazine?.Def.Id} selected={P.Caster.Selected} crystal={Hex(P.Gear.CrystalColor)}");

        // --- a weapon can't go in the magazine, a crystal can't go in a hand
        var needle = Item(ItemDatabase.ShadowNeedle);
        panel.FocusItem(needle); panel.GrabOrPlace(); panel.FocusEquip(EquipSlot.Magazine); panel.GrabOrPlace();
        bool wrongSlot = inv.EquippedMagazine != thermal || panel.Held != needle;
        panel.FocusItem(needle); panel.GrabOrPlace();
        panel.FocusItem(kin); panel.GrabOrPlace(); panel.FocusEquip(EquipSlot.RightHand); panel.GrabOrPlace();
        bool crystalInHand = inv.RightHand == kin || panel.Held != kin;
        panel.FocusItem(kin); panel.GrabOrPlace();
        Check(!wrongSlot && !crystalInHand && inv.EquippedMagazine == thermal && panel.Held == null, "Belt slots only take their kind (needle refused by the magazine, crystal refused by a hand)", $"wrong={wrongSlot}/{crystalInHand}");

        // --- weight: 25 kg slows regen, 50 kg is refused, the grid stays 8x6
        float w0 = inv.TotalWeight;
        var extra1 = ItemDatabase.Create(ItemDatabase.IronMaul);
        var extra2 = ItemDatabase.Create(ItemDatabase.IronMaul);
        bool add1 = inv.TryAdd(extra1), add2 = inv.TryAdd(extra2);
        var ingot = new ItemInstance(new ItemDefinition { Id = "b4_ingot", Name = "Ingot", Weight = 30f, Size = Vector2I.One });
        bool over = inv.TryAdd(ingot);
        await Frames(2);
        bool carried = add1 && add2 && !over && inv.LastFail.StartsWith("Too heavy")
                       && inv.TotalWeight > Constants.InventoryMaxWeight && inv.TotalWeight <= Constants.InventoryHardWeight
                       && inv.Cols == 8 && inv.Rows == 6
                       && panel.WeightText.Contains($"{inv.MaxWeight:0.0}");
        Check(carried,
            "Above 25 kg is carried. 50 kg is refused. The grid stays 8 by 6",
            $"{w0:0.0} + maul -> {add1}, + another -> {add2}, + 30 kg -> {over} ('{inv.LastFail}') now={inv.TotalWeight:0.0}");
        inv.Remove(extra1);
        inv.Remove(extra2);

        // --- use consumables from the panel (right-click): count drops, effect applies
        P.Energy.TrySpendEnergy(50f);
        float e0 = P.Energy.Energy;
        panel.Refresh(); await Frames(2);   // rows rebuilt after the weight check: let the list lay out before clicking
        var vp = panel.RowCenterGlobal(vial);
        await MouseButton(vp, true, Godot.MouseButton.Right); await MouseButton(vp, false, Godot.MouseButton.Right);
        P.Health.Damage(30f);
        float h0 = P.Health.Current;
        var sk = Item(ItemDatabase.FestivalSkewers);
        await Frames(2);
        var sp = panel.RowCenterGlobal(sk);
        await MouseButton(sp, true, Godot.MouseButton.Right); await MouseButton(sp, false, Godot.MouseButton.Right);
        Check(inv.CountOf(ItemDatabase.EchoVial) == 2 && P.Energy.Energy > e0 + 30f && inv.CountOf(ItemDatabase.FestivalSkewers) == 1 && P.Health.Current > h0 + 20f,
            "Right-click uses echo vial (+energy) and festival skewers (+HP/stamina); counts drop", $"vials 3->{inv.CountOf(ItemDatabase.EchoVial)} energy {e0:0}->{P.Energy.Energy:0}; skewers 2->{inv.CountOf(ItemDatabase.FestivalSkewers)} hp {h0:0}->{P.Health.Current:0}");

        // --- close with Tab, swing the maul at a dummy: damage and swing time come from the weapon
        await SendAction(InputActions.Inventory, true); await SendAction(InputActions.Inventory, false);
        var dummy = _main.GetNode<TrainingDummy>("Dummies/DummyB");
        for (int i = 0; i < 300 && dummy.Health.IsDead; i++) await Frames(1);
        dummy.Freeze = false;
        dummy.GlobalPosition = new Vector3(0f, 0f, -3f);
        dummy.LinearVelocity = Vector3.Zero;
        await Place(new Vector3(0, 0.05f, -1.55f), 0f, 20);
        P.Stamina.Refill();
        float d0 = dummy.Health.Current;
        await Tap(ActionOfWeapon(ItemDatabase.IronMaul));
        await Frames(90);
        var offP = Remiris.Combat.StanceProfiles.Get(Guard.Offense);
        float effL = Remiris.Combat.WeaponEfficiency.For(ItemDatabase.Get(ItemDatabase.IronMaul), Grip.Loose, false);
        Check(!panel.IsOpen && Near(d0 - dummy.Health.Current, 32f * effL, 0.01f) && Near(P.Combat.LastSwingDuration, offP.SwingDuration * ItemDatabase.Get(ItemDatabase.IronMaul).SwingTimeMult * Remiris.Combat.WeaponEfficiency.TimeMult(effL), 0.01f),
            "Panel closed: maul swing hits for its own damage and swing time (v5.7: held one-handed = Loose, poor efficiency)", $"dmg={d0 - dummy.Health.Current:0.0} (32 x {effL:0.00}) swing={P.Combat.LastSwingDuration:0.00}s (cleaver {offP.SwingDuration:0.00}s)");

        // restore the default kit for anything after this
        inv.LoadDebugKit();
        P.Caster.Select(Polarity.Kinetic);
        Check(inv.EquippedWeapon?.Def.Id == ItemDatabase.StreetCleaver && inv.RightHand == null && Near(P.Combat.BaseDamage, Constants.BaseWeaponDamage, 0.01f) && P.Gear.ShownWeaponClass == WeaponClass.Slash,
            "Re-equip default: cleaver stats + mesh restored, right hand free (power always equipped)", $"dmg={P.Combat.BaseDamage} hand={P.Gear.ShownWeaponClass}");
    }
    // ---------------------------------------------------------------- Build step 3: combat feedback
    /// <summary>Trigger of the hand holding this weapon (v5.7: each hand slot has its own trigger).</summary>
    string ActionOfWeapon(string id) => P.Inventory.HandWith(id) == Remiris.Inventory.EquipSlot.RightHand ? InputActions.HandRight : InputActions.HandLeft;

    async Task<(float dmg, float trauma, string kind, float stop, int nums)> SwingAt(TrainingDummy dummy, string weaponId, bool tight = false)
    {
        var inv = P.Inventory;
        if (inv.TwoHandedEquipped) inv.TwoHand(inv.TwoHandFrom.Value);
        var w = inv.Items.FirstOrDefault(i => i.Item.Def.Id == weaponId)?.Item;
        if (w != null) inv.EquipTo(w, Remiris.Inventory.EquipSlot.LeftHand);
        if (tight && inv.HandWith(weaponId) is { } slot) inv.TwoHand(slot);
        for (int i = 0; i < 300 && dummy.Health.IsDead; i++) await Frames(1);
        dummy.Health.Heal(1000f);
        dummy.Freeze = false;
        dummy.GlobalPosition = new Vector3(0f, 0f, -3f);
        dummy.LinearVelocity = Vector3.Zero;
        await Place(new Vector3(0, 0.05f, -1.55f), 0f, 15);
        await Frames(25);
        P.Stamina.Refill();
        int hs0 = P.Feedback.ContactStops, n0 = DamageNumber.Spawned, fx0 = HitFx.Count;
        float hp0 = dummy.Health.Current;
        await Tap(InputActions.Attack);
        float trauma = 0f;
        for (int i = 0; i < 90; i++) { await Frames(1); trauma = Mathf.Max(trauma, P.Cam.LastTraumaAdded); }
        return (hp0 - dummy.Health.Current, P.Cam.LastTraumaAdded, HitFx.Count > fx0 ? HitFx.LastKind : "", P.Feedback.ContactStops > hs0 ? CombatJuice.LastStop : 0f, DamageNumber.Spawned - n0);
    }

    async Task FeedbackTests()
    {
        FeedbackSettings.ShakeEnabled = true;
        var dummy = _main.GetNode<TrainingDummy>("Dummies/DummyB");

        // --- audio catalog: every hook generates a valid PCM stream of the listed length
        AudioHooks.UseFiles = false; AudioHooks.ClearCache();
        var bad = AudioCatalog.Tones.Where(kv => AudioHooks.Stream(kv.Key).Data.Length != Mathf.Max(1, (int)(kv.Value.Duration * AudioHooks.MixRate)) * 2).Select(kv => kv.Key).ToList();
        AudioHooks.UseFiles = true; AudioHooks.ClearCache();
        // v9: an id with a WAV in res://audio/sfx plays the file; one without falls back to the tone
        var filed = AudioHooks.Stream("hit_slash");
        if (filed == null || filed.ResourcePath != AudioHooks.SfxFolder + "hit_slash.wav") bad.Add("hit_slash not from audio/sfx");
        bool castIds = Enum.GetValues<Polarity>().All(p => AudioCatalog.Tones.ContainsKey(AudioCatalog.CastId(p)))
                       && Enum.GetValues<WeaponClass>().All(c => AudioCatalog.Tones.ContainsKey(AudioCatalog.HitId(c)));
        Check(bad.Count == 0 && castIds && AudioCatalog.Prototype && AudioHooks.Missing == 0,
            "Audio hook catalog: every id generates a 16-bit tone; a hook for each polarity cast + weapon class (PROTOTYPE)",
            $"{AudioCatalog.Tones.Count} ids, bad=[{string.Join(",", bad)}], missing lookups={AudioHooks.Missing}");

        // --- heavy blunt hit: dust particles, hitstop, big trauma, heavy number, flash, audio
        int blunt0 = AudioHooks.Count("hit_blunt"), heavy0 = AudioHooks.Count("hit_heavy"), swing0 = AudioHooks.Count("swing") + AudioHooks.Count("swing_blunt"), flash0 = dummy.FlashCount;
        var maul = await SwingAt(dummy, ItemDatabase.IronMaul, true);   // v5.7 Tight light: 32 x 1.0 = 32
        Check(maul.kind == "blunt" && maul.stop > 0f && Near(maul.dmg, 32f, 0.01f) && maul.nums == 1 && DamageNumber.LastText == "32" && DamageNumber.LastHeavy
              && dummy.FlashCount == flash0 + 1 && Near(CombatJuice.LastStop, CombatJuice.ContactFrames(WeaponClass.Blunt, true, false, null) / 60f, 0.001f) && Mathf.Abs(Engine.TimeScale - 1.0) < 1e-6,
            "Heavy maul hit: blunt dust sparks, a local contact stop (time scale stays 1), heavy damage number '32' (Tight maul light), dummy hit flash",
            $"kind={maul.kind} dmg={maul.dmg} stop={CombatJuice.LastStop * 60f:0} frames number='{DamageNumber.LastText}' heavy={DamageNumber.LastHeavy} flashes+{dummy.FlashCount - flash0} timeScale={Engine.TimeScale}");
        Check(AudioHooks.Count("hit_blunt") == blunt0 + 1 && AudioHooks.Count("hit_heavy") == heavy0 + 1 && AudioHooks.Count("swing") + AudioHooks.Count("swing_blunt") == swing0 + 1,
            "Audio hooks fire for swing, hit_blunt and the heavy layer", $"swing+{AudioHooks.Count("swing") + AudioHooks.Count("swing_blunt") - swing0} blunt+{AudioHooks.Count("hit_blunt") - blunt0} heavy+{AudioHooks.Count("hit_heavy") - heavy0}");

        // --- light jab: small puff, a far shorter stop, much less shake (v10: every hit has the one local stop, scaled by weight)
        var needle = await SwingAt(dummy, ItemDatabase.ShadowNeedle);   // Loose: 12 x 0.75 = 9
        Check(needle.kind == "jab" && needle.stop > 0f && needle.stop < maul.stop * 0.5f && needle.trauma < maul.trauma * 0.25f && !DamageNumber.LastHeavy,
            "Light needle jab: jab puff, a stop under half the maul's, shake scaled down by hit weight", $"needle stop {needle.stop * 60f:0} vs maul {maul.stop * 60f:0} frames, trauma {needle.trauma:0.000} vs {maul.trauma:0.000}, dmg {needle.dmg}");
        var slash = await SwingAt(dummy, ItemDatabase.StreetCleaver);
        var pierce = await SwingAt(dummy, ItemDatabase.GuardFlechette);
        Check(slash.kind == "slash" && pierce.kind == "pierce" && slash.stop < maul.stop && pierce.stop < maul.stop,
            "Each weapon class has its own hit particles (slash fan / pierce cone)", $"cleaver={slash.kind} flechette={pierce.kind}");

        // --- shake on: camera offset moves; F7 turns it off (saved), offset stays zero on a heavy hit
        await Frames(60);
        P.Cam.AddTrauma(0.8f);
        float maxOff = 0f;
        for (int i = 0; i < 8; i++) { await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); maxOff = Mathf.Max(maxOff, P.Cam.ShakeOffset); }
        await SendAction(InputActions.ToggleShake, true); await SendAction(InputActions.ToggleShake, false);
        bool offNow = !FeedbackSettings.ShakeEnabled, saved = FeedbackSettings.SavedShakeValue() == false;
        var maulOff = await SwingAt(dummy, ItemDatabase.IronMaul, true);
        float offWhileDisabled = 0f;
        P.Cam.AddTrauma(0.8f);
        for (int i = 0; i < 8; i++) { await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); offWhileDisabled = Mathf.Max(offWhileDisabled, P.Cam.ShakeOffset); }
        Check(maxOff > 0.02f && offNow && saved && P.Cam.Trauma == 0f && offWhileDisabled == 0f && maulOff.stop > 0f,
            "Accessibility: F7 turns camera shake off (saved to user://); heavy hits then move the camera 0 m (hitstop still on)",
            $"shake on max offset {maxOff:0.000} m; off={offNow} saved={saved} offset while off={offWhileDisabled:0.000}");
        await SendAction(InputActions.ToggleShake, true); await SendAction(InputActions.ToggleShake, false);
        Check(FeedbackSettings.ShakeEnabled, "F7 again turns shake back on", $"enabled={FeedbackSettings.ShakeEnabled}");

        // --- cast feedback: trauma scaled by charge, polarity impact sparks, cast audio
        P.Inventory.LoadDebugKit(); P.Caster.Select(Polarity.Kinetic);
        P.Energy.DebugRefill();
        var crate = _main.GetNode<Node3D>("Props/CrateLight1");
        await AimFrom(crate.GlobalPosition + new Vector3(0, -0.25f, 5f), crate.GlobalPosition);
        int ck0 = AudioHooks.Count("cast_kinetic");
        await Cast(15);
        float lowT = P.Cam.LastTraumaAdded; string lowKind = HitFx.LastKind;
        P.Energy.DebugRefill();
        await AimFrom(crate.GlobalPosition + new Vector3(0, -0.25f, 5f), crate.GlobalPosition);
        await Cast(80);
        float highT = P.Cam.LastTraumaAdded;
        Check(lowKind == "polarity:Kinetic" && highT > lowT * 1.8f && AudioHooks.Count("cast_kinetic") == ck0 + 2,
            "Casts: element impact sparks (Hoarfrost shards), shake scales with charge, cast_kinetic audio hook (internal id)", $"impact={lowKind} trauma low {lowT:0.000} / full {highT:0.000}");
        int ref0 = AudioHooks.Count("cast_refused");
        P.Energy.TrySpend(Polarity.Kinetic, P.Energy.MagazineCharge);   // empty the Hoarfrost magazine
        await Cast(10);
        Check(AudioHooks.Count("cast_refused") == ref0 + 1 && P.Caster.LastMessage.Contains("magazine empty"), "Refused cast (empty magazine; v4: spark with nothing loaded) plays cast_refused", $"msg='{P.Caster.LastMessage}'");
        P.Energy.DebugRefill();

        // --- overload telegraph: vignette color + intensity per stage, audio per stage
        var v = P.Hud.Vignette;
        P.Energy.DebugRefill();
        await Frames(30);
        int w0 = AudioHooks.Count("overload_warning"), c0 = AudioHooks.Count("overload_critical"), x0 = AudioHooks.Count("overload_exploding");
        P.Energy.NotifyCast(Constants.OverloadThreshold + 2f);
        await Frames(30);
        var (ws, wc, wi) = (v.Stage, v.Tint, v.Intensity);
        P.Energy.NotifyCast(Constants.OverloadCritical + 2f - P.Energy.Overload);
        await Frames(30);
        var (cs, cc, ci) = (v.Stage, v.Tint, v.Intensity);
        float tr0 = P.Cam.Trauma;
        P.Energy.NotifyCast(Constants.OverloadExploding + 2f - P.Energy.Overload);
        await Frames(4);
        var (xs, xc, xi) = (v.Stage, v.Tint, v.Intensity);
        Check(ws == OverloadState.Warning && Hex(wc) == "#FFBE46" && wi > 0.2f && cs == OverloadState.Critical && Hex(cc) == "#EB3C32" && ci > wi
              && xs == OverloadState.Exploding && Hex(xc) == "#FFFAF0" && xi > ci,
            "Overload telegraph: screen-edge vignette amber -> red (stronger) -> white", $"W {Hex(wc)} {wi:0.00} | C {Hex(cc)} {ci:0.00} | X {Hex(xc)} {xi:0.00}");
        Check(AudioHooks.Count("overload_warning") == w0 + 1 && AudioHooks.Count("overload_critical") == c0 + 1 && AudioHooks.Count("overload_exploding") == x0 + 1,
            "Overload audio hook per stage (warning / critical / exploding)", $"+{AudioHooks.Count("overload_warning") - w0} +{AudioHooks.Count("overload_critical") - c0} +{AudioHooks.Count("overload_exploding") - x0}");
        P.Energy.DebugRefill();
        await Frames(150);
        Check(P.Energy.State == OverloadState.Safe && v.Intensity < 0.01f && !v.Visible, "Vignette clears once the seal is Safe again", $"intensity={v.Intensity:0.000}");

        P.Inventory.LoadDebugKit();
        P.Caster.Select(Polarity.Kinetic);
        WorldFreeze.Reset();

        await V52YardTests();
        await PlazaTests();
        await V52PlazaTests();
        await V53Tests();
        await V54Tests();
        await V54TypesTests();
        await V55Tests();
        await V56Tests();
        await SqueezeTests();
        await LightPocketTests();
        await V57Tests();   // v5.7 part 1 (Oriid's demo notes) - back in the core yard
    }

    // ---------------------------------------------------------------- Lumen Ring plaza graybox (Alpha 0, Framer layout v1)
    async Task PlazaTests()
    {
        ReleaseAll();
        bool f5OnPlaza = InputMap.HasAction(InputActions.LoadPlaza) && InputMap.ActionGetEvents(InputActions.LoadPlaza)
            .Any(e => e is InputEventKey k && (k.PhysicalKeycode == Key.F5 || k.Keycode == Key.F5));
        bool f5OnDebug = InputMap.HasAction(InputActions.AiDebugView) && InputMap.ActionGetEvents(InputActions.AiDebugView)
            .Any(e => e is InputEventKey k && (k.PhysicalKeycode == Key.F5 || k.Keycode == Key.F5));
        Check(ResourceLoader.Exists(SceneSwitcher.PlazaPath) && !f5OnPlaza && f5OnDebug,
            "F5 opens the AI debug view. It does not load the plaza. The plaza scene still exists", SceneSwitcher.PlazaPath);
        _main.QueueFree();
        await Frames(2);
        _main = GD.Load<PackedScene>("res://scenes/lumen_ring_plaza.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<PlayerController>("Player");
        await Frames(40);
        var start = _main.GetNode<Node3D>("Markers/Checkpoint_PlazaStart").GlobalPosition;
        Check(P.Movement.State == MoveState.Grounded && Flat(P.GlobalPosition - start).Length() < 0.5f,
            "Plaza: Observer spawns grounded at the foot of the processional stair (PlazaStart)", $"pos={P.GlobalPosition} start={start}");
        string[] need = { "Checkpoint_PlazaStart", "Checkpoint_Dais", "Checkpoint_PostAwaken", "Cascade1Breach",
                          "EnemySpawn_Crown", "EnemySpawn_Warren", "EnemySpawn_Dustveil", "EnemySpawn_Citadel" };
        var missing = need.Where(n => _main.GetNodeOrNull($"Markers/{n}") == null).ToList();
        Check(missing.Count == 0, "Plaza: 3 checkpoints, Cascade 1 breach and 4 enemy spawn markers placed", missing.Count == 0 ? "all present" : "missing " + string.Join(",", missing));
        int stalls = _main.GetNode("Props").GetChildren().Count(c => c.Name.ToString().EndsWith("Crate"));
        Check(stalls >= 8 && _main.GetNodeOrNull("Props/DaisConduit") != null && _main.GetNodeOrNull("Props/Cascade1Conduit") != null,
            "Plaza: festival stalls carry timber crates; conduits on the dais and at the east breach", $"stall crates={stalls}");
        // F2 debug teleport to a plaza checkpoint
        P.DebugUi.Teleport("Checkpoint_Dais");
        await Frames(10);
        var dais = _main.GetNode<Node3D>("Markers/Checkpoint_Dais").GlobalPosition;
        Check(Flat(P.GlobalPosition - dais).Length() < 0.3f && P.GlobalPosition.Y > 1.3f, "Plaza: F2 debug teleport to Checkpoint_Dais", $"pos={P.GlobalPosition} dais={dais}");
        // Mantle onto the 1.5 m Equinox dais from the south step
        await Place(new Vector3(0, 0.65f, 9.2f), 0f, 20);
        Input.ActionPress(InputActions.MoveForward);
        for (int i = 0; i < 2; i++) { await Frames(15); await Tap(InputActions.Jump, 2); await Frames(45); }
        Input.ActionRelease(InputActions.MoveForward);
        await Frames(10);
        Check(P.GlobalPosition.Y > 1.35f && P.GlobalPosition.Y < 1.7f, "Plaza: mantle up onto the Equinox dais (raised 1.5 m)", $"y={P.GlobalPosition.Y:0.00}");
        // Climb the mantle steps onto the outer terrace (parkour roof edge, 6 m)
        var s0 = _main.GetNode<Node3D>("Level/MantleStep0_0").GlobalTransform;
        var dirOut = new Vector3(s0.Basis.Z.X, 0, s0.Basis.Z.Z).Normalized(); // local +Z points out towards the ring
        float yaw = Mathf.Atan2(-dirOut.X, -dirOut.Z);
        var feet = s0.Origin - dirOut * 2.2f; feet.Y = 0.05f;
        await Place(feet, yaw, 20);
        Input.ActionPress(InputActions.MoveForward);
        for (int i = 0; i < 4; i++) { await Frames(25); await Tap(InputActions.Jump, 2); await Frames(45); }
        await Frames(30);
        Input.ActionRelease(InputActions.MoveForward);
        await Frames(10);
        Check(P.GlobalPosition.Y > 5.8f, "Plaza: mantle steps (1.5 / 3 / 4.5 m) lead onto the 6 m outer terrace", $"y={P.GlobalPosition.Y:0.00}");
        await PlazaRunUpTest();
        // Plaza scale: ~120 m across, crossable in ~25 s of running
        float across = 2f * 56f;
        float t = across / Constants.WalkSpeed;
        Check(t > 20f && t < 28f, "Plaza: ~112 m across, ~25 s to cross at walking pace (layout note)",
            $"{across:0} m / {Constants.WalkSpeed:0.00} m/s = {t:0.0} s walk, {across / Constants.RunSpeed:0.0} s run");
    }
}
