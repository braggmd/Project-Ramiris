using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.World;
using Remiris.Core;
using Remiris.Field;
using Remiris.Inventory;
using Remiris.Items;
using Remiris.Movement;
using Remiris.Player;
using Remiris.Shared;
using Remiris.UI;

namespace Remiris.Tests;

/// <summary>v5.7 part 1 (Oriid's demo notes): wall catch / true vault + bounce-away, Save menu without the checkpoint
/// row, powers out of the inventory (no Focus), wheel click-assign, free power mixing + player-set pairs, the mouse-wheel
/// pair-cycle fix, and the feel pass (canon numbers untouched). Runs in the core yard (main.tscn) after v5.6, or alone
/// with --v57-only.</summary>
public partial class CoreLoopTest
{
    // test wall for the vault catch: 4.0 m tall (above the 1.63 m adult mantle reach from a 2.29 m tap-jump apex, so
    // only a catch gets you up), face toward +Z at z = VaultFaceZ, spawned at runtime in the empty north-west yard
    static readonly Vector3 VaultWallCenter = new(-48f, 2.0f, 14f);
    const float VaultWallH = 4.0f, VaultFaceZ = 15f;
    StaticBody3D _vaultWall;

    StaticBody3D SpawnBox(string name, Vector3 center, Vector3 size, bool wall = true)
    {
        var b = new StaticBody3D { Name = name };
        b.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
        b.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size }, MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.42f, 0.45f, 0.5f) } });
        if (wall)
        {
            b.AddToGroup(Remiris.Movement.WallRunSurface.City);
            b.AddToGroup(Remiris.Movement.WallRunSurface.Mark);
        }
        _main.AddChild(b);
        b.GlobalPosition = center;
        return b;
    }

    /// <summary>Run (or sprint) at the vault wall from startZ; jump at jumpZ (feet); if catchPress, press jump again in
    /// the air once within reach of the face. Returns (max feet y, saw the catch state, frames stuck with ~0 velocity).</summary>
    async Task<(float maxY, bool sawCatch, int stuck)> VaultRun(float startZ, float jumpZ, bool sprint, bool catchPress, int wait = 150, float x = -48f)
    {
        await Place(new Vector3(x, 0.05f, startZ), 0f, 15);
        Input.ActionPress(InputActions.MoveForward);
        if (sprint) await Tap(InputActions.Sprint);
        float maxY = 0f; bool jumped = false, pressed = false, saw = false; int stuck = 0; var last = P.GlobalPosition;
        for (int i = 0; i < 120 + wait; i++)
        {
            await Frame();
            var pos = P.GlobalPosition;
            maxY = Mathf.Max(maxY, pos.Y);
            if (!jumped && pos.Z <= jumpZ) { jumped = true; await Tap(InputActions.Jump, 2); continue; }
            if (jumped && catchPress && !pressed && !P.IsOnFloor() && pos.Z - VaultFaceZ < P.Movement.CapRadius + 0.45f) { pressed = true; await Tap(InputActions.Jump, 2); }
            if (P.Movement.IsWallCatching) { saw = true; if ((pos - last).Length() < 0.01f) stuck++; }   // feet caught: the body holds still on the wall
            last = pos;
            if (jumped && i > 60 && P.Movement.State == MoveState.Grounded && !P.Movement.IsWallCatching) break;
        }
        ReleaseAll(); await Frames(10);
        return (maxY, saw, stuck);
    }

    async Task WheelClick(Polarity p, string handAction)
    {
        Input.ParseInputEvent(new InputEventMouseMotion { Relative = -P.Hud.Picker.Pointer + PolarityPicker.DirectionOf(Elements.WheelIndex(p)) * 120f });
        await Frames(2);
        await SendAction(handAction, true); await SendAction(handAction, false);
    }

    async Task WheelTick(Godot.MouseButton b)
    {
        // a real wheel tick: press AND release in the same frame (that is what the v5.6 poll missed)
        Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = b, Pressed = true, Factor = 1f });
        Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = b, Pressed = false, Factor = 1f });
        await Frames(2);
    }

    async Task V57Tests()
    {
        ReleaseAll();
        DebugSettings.Reset(); Engine.TimeScale = 1f; GameSettings.ResetDefaults();
        if (!_main.SceneFilePath.EndsWith("main.tscn"))
        {
            _main.QueueFree(); await Frames(2);
            _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>();
            AddChild(_main);
            P = _main.GetNode<PlayerController>("Player");
            await Frames(20);
        }
        if (P.ChildMode) { P.DebugUi.SetChildMode(false); await Frames(2); }
        P.Inventory.LoadDebugKit(); P.Caster.ResetSets(); P.Energy.DebugRefill(); P.Stamina.Refill(); P.Health.Heal(1000);
        _vaultWall = SpawnBox("V57VaultWall4m", VaultWallCenter, new Vector3(4f, VaultWallH, 2f));
        await Frames(3);
        var m = P.Movement;

        // ================================================================ 1. wall catch / true vault (adults)
        // control: one jump into the 4 m wall, no second press -> no catch, can't get up (mantle reach 1.63 m)
        int c0 = m.CatchCount, v0 = m.CatchVaults, ru0 = m.RunUpCount;
        var plain = await VaultRun(21f, 18.2f, sprint: false, catchPress: false);
        Check(m.CatchCount == c0 && P.GlobalPosition.Y < 0.5f && plain.maxY < 2.6f,
            "v5.7 W1. Control: a single jump into a 4 m wall (no second press) doesn't stick - too tall for the mantle, you drop back",
            $"catches+{m.CatchCount - c0} max feet {plain.maxY:0.00} m, now y={P.GlobalPosition.Y:0.00}");
        // jump BEFORE the wall, press jump toward it in the air: feet catch, stick, slow steps, grapple over
        c0 = m.CatchCount; v0 = m.CatchVaults; int st0 = m.CatchSteps;
        var run = await VaultRun(21f, 18.2f, sprint: false, catchPress: true);
        bool onTop = P.GlobalPosition.Y > VaultWallH - 0.1f && P.GlobalPosition.Z < VaultFaceZ;
        Check(m.CatchCount == c0 + 1 && m.CatchVaults == v0 + 1 && run.sawCatch && run.stuck >= 3 && m.CatchSteps > st0 && onTop && m.RunUpCount == ru0,
            "v5.7 W2. TRUE VAULT: jump before the wall, press jump toward it in the air -> the feet catch (stick), slow steps up, then grapple over the top",
            $"catches+{m.CatchCount - c0} vaults+{m.CatchVaults - v0} stuck frames={run.stuck} steps+{m.CatchSteps - st0} top above feet at catch {m.LastCatchTopAbove:0.00} m, climbed {m.LastCatchRise:0.00} m, feet now {P.GlobalPosition}");
        // the same from a sprint: jump well before the run-up reach, then jump at the wall
        c0 = m.CatchCount; v0 = m.CatchVaults; ru0 = m.RunUpCount;
        var spr = await VaultRun(25f, 19.2f, sprint: true, catchPress: true);
        bool onTop2 = P.GlobalPosition.Y > VaultWallH - 0.1f;
        Check(m.CatchCount == c0 + 1 && m.CatchVaults == v0 + 1 && onTop2 && m.RunUpCount == ru0 && spr.sawCatch,
            "v5.7 W3. Works when SPRINTING into the wall: sprint, jump early, press jump at the wall -> catch + vault (not a run-up)",
            $"catches+{m.CatchCount - c0} vaults+{m.CatchVaults - v0} run-ups+{m.RunUpCount - ru0} feet now {P.GlobalPosition}");
        // the old sprint-into-wall climb still works for short obstacles: Space within ~1 m while sprinting = run-up
        ru0 = m.RunUpCount; int rv0 = m.RunUpVaults; c0 = m.CatchCount;
        float peak = await RunUpAt(new Vector3(-48f, 0.05f, 23f), 0f, new Vector3(-48f, 0f, VaultFaceZ));
        Check(m.RunUpCount == ru0 + 1 && m.RunUpVaults == rv0 + 1 && m.CatchCount == c0 && P.GlobalPosition.Y > VaultWallH - 0.1f,
            "v5.7 W4. Kept: sprint into the wall + Space at the base = the v5.1 run-up climb (no catch involved)",
            $"run-ups+{m.RunUpCount - ru0} vaults+{m.RunUpVaults - rv0} catches+{m.CatchCount - c0} peak {peak:0.00} {LastRunUpTrace}");
        // the kid: parkour locked, 1.2 m ledge reach kept -> no catch on the same wall
        P.DebugUi.SetChildMode(true); await Frames(3);
        c0 = m.CatchCount;
        var kid = await VaultRun(21f, 18.6f, sprint: false, catchPress: true);
        bool kidReach = Mathf.IsEqualApprox(m.MantleReach, StealthTuning.ChildLedgeReach) && Mathf.IsEqualApprox(StealthTuning.ChildLedgeReach, 1.2f);
        P.DebugUi.SetChildMode(false); await Frames(3);
        Check(m.CatchCount == c0 && kid.maxY < 1.6f && !kid.sawCatch && kidReach,
            "v5.7 W5. Child (Prologue) keeps the 1.2 m climb limit: no wall catch (parkour stays locked for the kid)",
            $"kid catches+{m.CatchCount - c0} max {kid.maxY:0.00} m reach={StealthTuning.ChildLedgeReach}");

        // ================================================================ 2. bounce-away from the catch
        await Place(new Vector3(-48f, 0.05f, 21f), 0f, 15);
        Input.ActionPress(InputActions.MoveForward);
        int b0 = m.CatchBounces, k0 = m.WallKickCount; c0 = m.CatchCount;
        bool jumped = false, caught = false; Vector3 vAfter = Vector3.Zero; MoveState stAfter = MoveState.Grounded; float zCatch = 0f;
        for (int i = 0; i < 160; i++)
        {
            await Frame();
            if (!jumped && P.GlobalPosition.Z <= 18.2f) { jumped = true; await Tap(InputActions.Jump, 2); continue; }
            if (jumped && !caught && !P.IsOnFloor() && P.GlobalPosition.Z - VaultFaceZ < m.CapRadius + 0.45f) { await Tap(InputActions.Jump, 2); caught = m.IsWallCatching; zCatch = P.GlobalPosition.Z; if (caught) { await Frames(12); await Tap(InputActions.Jump, 2); vAfter = P.Velocity; stAfter = m.State; await Frames(10); break; } }
        }
        float zAway = P.GlobalPosition.Z;
        ReleaseAll(); await Frames(60);
        Check(caught && m.CatchBounces == b0 + 1 && m.WallKickCount == k0 + 1 && stAfter == MoveState.Airborne && vAfter.Z > 3f && vAfter.Y > 3f && zAway > zCatch + 0.8f,
            "v5.7 W6. Bounce-away: while caught on the wall, jump again = kick away from it (the wall kick, now working from the catch)",
            $"caught={caught} bounces+{m.CatchBounces - b0} kicks+{m.WallKickCount - k0} v after=({vAfter.X:0.0},{vAfter.Y:0.0},{vAfter.Z:0.0}) state={stAfter} z {zCatch:0.00} -> {zAway:0.00}");

        // ================================================================ 3. Save menu: no checkpoint row in SAVE, kept in LOAD
        SaveSystem.DeleteAll();
        var pm = P.PauseUi;
        pm.Open(); await Frames(2);
        pm.SaveGame.EmitSignal(BaseButton.SignalName.Pressed); await Frames(2);
        var sl = pm.Slots;
        bool saveRows = sl.Visible && sl.Current == SaveSlotsScreen.Mode.Save && sl.VisibleRows == 3 && !sl.CheckpointRowShown
                        && SaveSystem.ManualSlots.All(m => sl.SlotButtons[System.Array.IndexOf(SaveSystem.Slots, m)].Visible)   // 12/13: seven rows, three listed in Save
                        && sl.SlotButtons[System.Array.IndexOf(SaveSystem.Slots, SaveSystem.ManualSlots[0])].HasFocus() && !sl.Hint.ToLower().Contains("checkpoint");
        sl.Close(); await Frames(2);
        pm.LoadGame.EmitSignal(BaseButton.SignalName.Pressed); await Frames(2);
        bool loadRows = sl.Visible && sl.Current == SaveSlotsScreen.Mode.Load && sl.VisibleRows == 4 && sl.CheckpointRowShown && sl.Hint.Contains("read only");
        sl.DeleteFocused();
        sl.SlotButtons[0].GrabFocus(); sl.DeleteFocused();
        bool cpReadOnly = sl.Status.Contains("can't be deleted");
        sl.Close(); pm.Close(); await Frames(2);
        Check(saveRows && loadRows && cpReadOnly,
            "v5.7 S1. Pause > Save Game lists only SLOT 1-3 (no CHECKPOINT · AUTO row, hint has no checkpoint text); Pause > Load still lists the checkpoint first, read-only",
            $"save rows={saveRows} load rows={loadRows} checkpoint read-only={cpReadOnly} hint='{sl.Hint}'");
        TitleScreen.DryRun = true;
        var title = GD.Load<PackedScene>("res://scenes/title.tscn").Instantiate<TitleScreen>();
        AddChild(title); await Frames(4);
        title.Load.EmitSignal(BaseButton.SignalName.Pressed); await Frames(2);
        bool titleLoad = title.Slots.Visible && title.Slots.Current == SaveSlotsScreen.Mode.Load && title.Slots.CheckpointRowShown && title.Slots.VisibleRows == 4;
        title.QueueFree(); TitleScreen.DryRun = false; Remiris.Story.Campaign.PendingChapter = null;
        await Frames(3);
        Check(titleLoad, "v5.7 S2. Title > Load keeps the CHECKPOINT · AUTO row (load-only)", $"title load rows={(titleLoad ? 4 : -1)}");

        // ================================================================ 4. powers out of the inventory
        var inv = P.Inventory;
        inv.LoadDebugKit(); P.Caster.ResetSets(); await Frames(2);
        bool noFocusDef = !ItemDatabase.All.Keys.Any(k => k.Contains("focus")) && !System.Enum.GetNames<ItemCategory>().Contains("Focus");
        bool gridOnly = inv.Items.All(p => p.Item.Def.Category is ItemCategory.Weapon or ItemCategory.Magazine or ItemCategory.Consumable)
                        && inv.LeftHand?.Def.Category == ItemCategory.Weapon && inv.RightHand == null;
        Check(noFocusDef && gridOnly,
            "v5.7 P1. No Remiris Focus: not an item, not in LoadDefault, not in a hand; the grid holds weapons + items only",
            $"items={string.Join(",", inv.Items.Select(p => p.Item.Def.Id))} L={inv.LeftHand?.Def.Id} R={inv.RightHand?.Def.Id ?? "empty"}");
        // powers always equipped: empty both hands entirely (no item in any equip slot) and RMB still casts
        inv.Unequip(EquipSlot.LeftHand); await Frames(2);
        await Place(new Vector3(0, 0.05f, 30f), Mathf.Pi, 5);
        P.Energy.DebugRefill();
        int cR = P.Caster.CastsByPolarity[Polarity.Kinetic], cL = P.Caster.CastsByPolarity[Polarity.Thermal];
        Input.ActionPress(InputActions.HandRight); await Frames(15); Input.ActionRelease(InputActions.HandRight); await Frames(25);
        Input.ActionPress(InputActions.HandLeft); await Frames(15); Input.ActionRelease(InputActions.HandLeft); await Frames(25);
        bool castsNoItems = inv.LeftHand == null && inv.RightHand == null && P.Caster.CastsByPolarity[Polarity.Kinetic] == cR + 1 && P.Caster.CastsByPolarity[Polarity.Thermal] == cL + 1;
        inv.LoadDebugKit(); await Frames(2);
        // weapon drawn: LMB attacks with it; the free right hand still casts. v5.7 final: Alt + LMB no longer casts - a hand
        // with a weapon swings it; to cast with that hand, put a power in it (wheel click / hotkey) - the weapon is stowed.
        P.Stamina.Refill(); P.Energy.DebugRefill();
        int sw0 = P.Combat.SwingsStarted; cL = P.Caster.CastsByPolarity[Polarity.Thermal];
        await Tap(InputActions.HandLeft); await Frames(60);
        bool lmbSwing = P.Combat.SwingsStarted == sw0 + 1;
        bool powerStows = P.PutPowerInHand(Polarity.Thermal, Hand.Left) && inv.LeftHand == null;
        Input.ActionPress(InputActions.HandLeft); await Frames(15); Input.ActionRelease(InputActions.HandLeft); await Frames(25);
        bool leftCast = P.Caster.CastsByPolarity[Polarity.Thermal] == cL + 1 && P.Combat.SwingsStarted == sw0 + 1;
        inv.LoadDebugKit(); await Frames(2);
        Check(castsNoItems && lmbSwing && powerStows && leftCast,
            "v5.7 P2 (final). Empty hands cast their power (RMB right, LMB left); a hand with a weapon swings it; putting a power in that hand stows the weapon and it casts",
            $"no-item casts={castsNoItems} lmb swing={lmbSwing} power stows weapon={powerStows} left cast={leftCast}");
        // kid: no powers by default (F2 > Child mode options > Kid has powers turns them on)
        P.DebugUi.SetChildMode(true); await Frames(3);
        inv.Unequip(EquipSlot.LeftHand); await Frames(2);
        int casts0 = P.Caster.CastsFired;
        Input.ActionPress(InputActions.HandRight); await Frames(15); Input.ActionRelease(InputActions.HandRight); await Frames(20);
        bool kidNoCast = P.Caster.CastsFired == casts0 && !P.HandCanCast(Hand.Right) && !P.HandCanCast(Hand.Left) && !DebugSettings.KidHasPowers;
        P.DebugUi.SetChildMode(false); inv.LoadDebugKit(); await Frames(3);
        Check(kidNoCast, "v5.7 P3 (final). The kid has no powers by default (empty hands refuse; the F2 'Kid has powers' toggle is off)", $"casts+{P.Caster.CastsFired - casts0}");

        // ================================================================ 5. the wheel: hover + RMB = right hand, LMB = left hand
        P.Caster.ResetSets(); await Frames(2);
        int clicks0 = P.Hud.Picker.TotalClickAssigns; casts0 = P.Caster.CastsFired;
        await SendAction(InputActions.PolarityRadial, true);
        bool open = P.Hud.Picker.IsOpen;
        await WheelClick(Polarity.Electrostatic, InputActions.HandRight);
        var r1 = P.Caster.SelectedFor(Hand.Right); var l1 = P.Caster.SelectedFor(Hand.Left);
        await WheelClick(Polarity.Resonant, InputActions.HandLeft);
        var r2 = P.Caster.SelectedFor(Hand.Right); var l2 = P.Caster.SelectedFor(Hand.Left);
        await SendAction(InputActions.PolarityRadial, false);
        await Frames(2);
        Check(open && r1 == Polarity.Electrostatic && l1 == Polarity.Thermal && r2 == Polarity.Electrostatic && l2 == Polarity.Resonant
              && P.Caster.SelectedFor(Hand.Right) == Polarity.Electrostatic && P.Caster.SelectedFor(Hand.Left) == Polarity.Resonant
              && P.Hud.Picker.TotalClickAssigns == clicks0 + 2 && !P.Hud.Picker.IsOpen && P.Caster.CastsFired == casts0 && !P.Caster.IsCharging,
            "v5.7 R1. Wheel: hover Volt + right-click -> RIGHT hand; hover Thrum + left-click -> LEFT hand; releasing R keeps both (no cast fired)",
            $"after RMB: R={Elements.Name(r1)} L={Elements.Name(l1)}; after LMB: R={Elements.Name(r2)} L={Elements.Name(l2)}; clicks+{P.Hud.Picker.TotalClickAssigns - clicks0}");
        // pad: RT / LT are the same HandRight / HandLeft actions
        Check(PadAxisOn(InputActions.HandRight, Godot.JoyAxis.TriggerRight) && PadAxisOn(InputActions.HandLeft, Godot.JoyAxis.TriggerLeft),
            "v5.7 R2. On a pad the wheel assigns with RT (right hand) / LT (left hand)", "HandRight=RT, HandLeft=LT");

        // ================================================================ 6. free mixing + player-set pairs
        var c = P.Caster;
        c.ResetSets();
        var all = System.Enum.GetValues<Polarity>();
        int combos = 0; var names = new HashSet<string>();
        foreach (var a in all) foreach (var b in all) if (a != b) { var rx = PolarityCaster.ReactionFor(a, b); if (!string.IsNullOrEmpty(rx.Name)) { combos++; names.Add(rx.Name); } }
        bool symmetric = all.SelectMany(a => all.Where(b => b != a && Elements.PairOf(a) != Elements.PairOf(b)).Select(b => PolarityCaster.ReactionFor(a, b) == PolarityCaster.ReactionFor(b, a))).All(x => x);
        Check(combos == 42 && PolarityCaster.CrossReactions.Count == 12 && PolarityCaster.AquaReactions.Count == 6 && names.Count == 21 && symmetric,
            "v5.7 M1 (v6). Reaction lookup works for ANY left + right combination: 42 ordered pairs (7 powers) -> light syncs: 3 same-family (v6.2.1 order-free; heavy split checked in V62b) + 12 cross-family reactions + 6 Aqua reactions (WB-G11 proposed)",
            $"combos={combos} distinct names={names.Count} cross={PolarityCaster.CrossReactions.Count} symmetric={symmetric}");
        // Historical Plasma burst stays in the table. A live Pyre + Volt release does not fire it.
        inv.Unequip(EquipSlot.LeftHand); await Frames(2);
        c.SetHands(Polarity.Thermal, Polarity.Electrostatic);
        var dummyD = _main.GetNode<TrainingDummy>("Dummies/DummyD");
        await AimFrom(new Vector3(12.5f, 0.05f, 21f), dummyD.GlobalPosition + Vector3.Up * 0.9f);
        P.Energy.DebugRefill();
        int dual0 = c.DualCasts; int pending0 = c.PendingCasts; int castsBefore = c.CastsFired;
        float hpD = dummyD.Health.Current;
        bool tablePlasma = PolarityCaster.ReactionFor(Polarity.Thermal, Polarity.Electrostatic).Name == "Plasma burst";
        Input.ActionPress(InputActions.HandLeft); Input.ActionPress(InputActions.HandRight);
        await Frames(40);
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(Mathf.CeilToInt(Constants.CastTapWindow * 60f) + 6);
        bool livePending = tablePlasma && c.LastComboName == "Magnetic control" && c.LastSyncHeldPower == Polarity.Electrostatic
                           && c.PendingCasts == pending0 && c.DualCasts == dual0 + 1 && c.CastsFired == castsBefore + 1
                           && !c.LastMessage.Contains("Plasma");
        Input.ActionRelease(InputActions.HandRight);
        await Frames(4);
        Check(livePending,
            "v7.3 Pyre left + Volt right does not fire Plasma burst. The hand still held is the provisional Volt arc, and the historical table still names Plasma burst",
            $"table={tablePlasma} name='{c.LastComboName}' held={c.LastSyncHeldPower} duals+{c.DualCasts - dual0} hp={dummyD.Health.Current:0}");
        // v5.7 final: no power sets. Each hand holds one power; the wheel / scroll changes a hand; MMB swaps the hands
        c.ResetSets();
        c.SetHands(Polarity.Gravitational, Polarity.Kinetic);
        await CycleKey(InputActions.PairNext); var s3 = c.Current;
        await CycleKey(InputActions.PairPrev);
        bool kept = c.SelectedFor(Hand.Left) == Polarity.Gravitational && c.SelectedFor(Hand.Right) == Polarity.Kinetic
                    && s3.Left == Polarity.Gravitational && s3.Right != Polarity.Kinetic;
        await CycleKey(InputActions.PolaritySide);
        bool swapped = c.SelectedFor(Hand.Left) == Polarity.Kinetic && c.SelectedFor(Hand.Right) == Polarity.Gravitational;
        Check(kept && swapped, "v5.7 M3 (sets removed, v6.2.10). Scroll changes only the right hand's power (and back); middle-click / G / D-pad down swaps the two hands",
            $"after next R={Elements.Name(s3.Right)}, back kept={kept} swapped={swapped}");
        inv.LoadDebugKit(); c.ResetSets(); await Frames(2);

        // ================================================================ 4b. bug fix: real mouse-wheel ticks cycle the power (now: the right hand's)
        c.ResetSets(); await Frames(2);
        int q0 = P.WheelStepsQueued;
        var w0 = c.SelectedFor(Hand.Right);
        await WheelTick(Godot.MouseButton.WheelUp);
        var w1 = c.SelectedFor(Hand.Right);
        await WheelTick(Godot.MouseButton.WheelUp);
        var w2 = c.SelectedFor(Hand.Right);
        await WheelTick(Godot.MouseButton.WheelDown);
        var w3 = c.SelectedFor(Hand.Right);
        await WheelTick(Godot.MouseButton.WheelDown);
        Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = Godot.MouseButton.WheelUp, Pressed = true, Factor = 1f });
        Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = Godot.MouseButton.WheelUp, Pressed = false, Factor = 1f });
        Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = Godot.MouseButton.WheelUp, Pressed = true, Factor = 1f });
        Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = Godot.MouseButton.WheelUp, Pressed = false, Factor = 1f });
        await Frames(2);
        var w4 = c.SelectedFor(Hand.Right);
        Check(w1 != w0 && w2 != w1 && w3 == w1 && w4 == w2 && P.WheelStepsQueued == q0 + 6,
            "v5.7 B1 (bug fix). Real mouse-wheel ticks (press + release in the same frame) cycle the right hand's power: up, up, down, then 2 ticks in one frame = 2 steps",
            $"{Elements.Name(w0)}->{Elements.Name(w1)}->{Elements.Name(w2)}->{Elements.Name(w3)}, 2-in-1 -> {Elements.Name(w4)}; wheel events +{P.WheelStepsQueued - q0}");
        // Alt + wheel = the left hand only
        c.ResetSets(); await Frames(2);
        var l0 = c.SelectedFor(Hand.Left);
        Input.ActionPress(InputActions.LeftHandMod);
        await WheelTick(Godot.MouseButton.WheelUp);
        Input.ActionRelease(InputActions.LeftHandMod); await Frames(2);
        bool leftOnly = c.SelectedFor(Hand.Right) == Polarity.Kinetic && c.SelectedFor(Hand.Left) != l0;
        c.ResetSets();
        Check(leftOnly,
            "v5.7 B2. Cycling honours the hand: Alt + wheel cycles only the LEFT power (right keeps Hoarfrost)",
            $"left {Elements.Name(l0)} -> {Elements.Name(c.SelectedFor(Hand.Left))} left-only={leftOnly}");

        // ================================================================ 7. feel pass: values in tuning constants, canon untouched
        bool canon = Mathf.IsEqualApprox(StealthTuning.HarshParryWindow, 0.2f) && Mathf.IsEqualApprox(StealthTuning.EasierParryWindow, 0.3f)
                     && Mathf.IsEqualApprox(StealthTuning.CounterDamageMult, 2f) && Mathf.IsEqualApprox(StealthTuning.CorruptedSlowMult, 0.80f) && Mathf.IsEqualApprox(StealthTuning.CorruptedTime, 3f)
                     && Mathf.IsEqualApprox(StealthTuning.BladeDamage * StealthTuning.BladeWardenMult, 52f);
        bool split = Constants.GroundDecel > Constants.GroundAccel && Constants.GroundTurnAccel > Constants.GroundAccel && Mathf.IsEqualApprox(Remiris.Combat.StanceProfiles.WindupFraction + Remiris.Combat.StanceProfiles.ActiveFraction + Remiris.Combat.StanceProfiles.RecoverFraction, 1f);
        // stop distance from a run is shorter than v5.6 (60 m/s^2 decel -> RunSpeed^2 / 120 = 0.55 m)
        await Place(new Vector3(0f, 0.05f, 40f), 0f, 10);
        Input.ActionPress(InputActions.MoveForward); await Frames(50);
        float zStop0 = P.GlobalPosition.Z;
        Input.ActionRelease(InputActions.MoveForward); await Frames(40);
        float stop = zStop0 - P.GlobalPosition.Z;
        float oldStop = Constants.RunSpeed * Constants.RunSpeed / (2f * 60f);
        // attack startup: the first hit window opens earlier, total swing time unchanged
        float startup = P.Combat.Profile.SwingDuration * Remiris.Combat.StanceProfiles.WindupFraction, oldStartup = P.Combat.Profile.SwingDuration * 0.30f;
        Check(canon && split && stop < oldStop && startup < oldStartup,
            "v5.7 F1. Feel pass: separate ground accel / decel / turn, more air control, faster attack startup, recovery cancel; canon parry 0.2/0.3 s, Warden 52/hit, 2x counter, corruption 0.80 x 3 s unchanged",
            $"stop {stop:0.00} m (v5.6 {oldStop:0.00}) startup {startup:0.000} s (v5.6 {oldStartup:0.000}) canon={canon}");
        // recovery blending: a press late in Recover starts the next swing (buffer); an early press is ignored
        await Place(new Vector3(0f, 0.05f, 40f), 0f, 10);
        P.Stamina.Refill();
        int sw1 = P.Combat.SwingsStarted, rc0 = P.Combat.RecoverCancels;
        await Tap(InputActions.HandLeft);
        while (P.Combat.Phase != Remiris.Shared.CombatPhase.Recover) await Frame();
        await Tap(InputActions.HandLeft);   // early in recover: dropped
        int early = P.Combat.SwingsStarted - sw1;
        float rec = P.Combat.LastSwingDuration * Remiris.Combat.StanceProfiles.RecoverFraction;
        await Frames(Mathf.CeilToInt(rec * (1f - Remiris.Combat.StanceProfiles.RecoverCancelFraction) * 60f) - 4);
        await Tap(InputActions.HandLeft);   // just before the cancel window: buffered
        await Frames(20);
        Check(early == 1 && P.Combat.SwingsStarted == sw1 + 2 && P.Combat.RecoverCancels == rc0 + 1,
            "v5.7 F2. Recovery blending: an attack pressed early in recovery is ignored; pressed near its end it is buffered and chains into the next swing",
            $"after early press swings+{early}; total swings+{P.Combat.SwingsStarted - sw1} cancels+{P.Combat.RecoverCancels - rc0}");
        await Frames(60);

        await V57OriidTests();   // v5.7 part 1
        await V57FinalTests();   // v5.7 final: Oriid's controller + combat rework
        await V62MovementTests();   // v6.2.1 wall stick / run-up
        _vaultWall.QueueFree();
        P.Inventory.LoadDebugKit(); P.Caster.ResetSets();
        ReleaseAll(); await Frames(3);
    }

    static bool PadAxisOn(string action, Godot.JoyAxis axis) => InputMap.ActionGetEvents(action).OfType<InputEventJoypadMotion>().Any(e => e.Axis == axis);
}
