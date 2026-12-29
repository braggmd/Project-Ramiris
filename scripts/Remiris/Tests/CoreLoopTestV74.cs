using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Characters;
using Remiris.Combat;
using Remiris.Core;
using Remiris.Field;
using Remiris.Items;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Tuning;
using Remiris.World;

namespace Remiris.Tests;

public partial class CoreLoopTest
{
    async Task V74Melee()
    {
        var c = P.Caster;
        var inv = P.Inventory;
        StanceMode.ArmCombat();
        inv.LoadDebugKit();
        c.ResetSets();
        P.PadCycleReversed = false;
        var left0 = c.SelectedFor(Hand.Left);
        var right0 = c.SelectedFor(Hand.Right);
        await JoyButton(Godot.JoyButton.DpadDown, true);
        await JoyButton(Godot.JoyButton.DpadDown, false);
        await Frames(2);
        bool alone = c.SelectedFor(Hand.Left) == left0 && c.SelectedFor(Hand.Right) == right0 && !P.PadCycleReversed && !P.DownMod && !inv.TwoHandedEquipped;

        inv.Unequip(Remiris.Inventory.EquipSlot.RightHand);
        await Frames(2);
        int swings0 = P.Combat.SwingsStarted;
        await JoyButton(Godot.JoyButton.DpadDown, true);
        await Frames(2);
        await JoyButton(Godot.JoyButton.RightShoulder, true);
        await Frames(2);
        bool invalid = !inv.TwoHandedEquipped && c.SelectedFor(Hand.Right) == right0 && P.Combat.SwingsStarted == swings0;
        await JoyButton(Godot.JoyButton.RightShoulder, false);
        await JoyButton(Godot.JoyButton.DpadDown, false);
        await Frames(2);

        bool hadWeapon = inv.LeftHand?.Def.Id == ItemDatabase.StreetCleaver;
        await JoyButton(Godot.JoyButton.DpadDown, true);
        await Frames(2);
        await JoyButton(Godot.JoyButton.LeftShoulder, true);
        await Frames(3);
        bool two = hadWeapon && !inv.TwoHandedEquipped && P.Combat.Grip != Grip.Tight && !P.Hud.Picker.IsOpen && c.SelectedFor(Hand.Left) == left0;
        await JoyButton(Godot.JoyButton.DpadDown, false);
        await Frames(2);
        bool held = !inv.TwoHandedEquipped && !P.Hud.Picker.IsOpen && !P.IsBlocking;
        await JoyButton(Godot.JoyButton.LeftShoulder, false);
        await Frames(3);
        bool released = !inv.TwoHandedEquipped && !P.Hud.Picker.IsOpen;

        await JoyButton(Godot.JoyButton.DpadDown, true);
        await Frames(2);
        Input.ParseInputEvent(new InputEventJoypadButton { ButtonIndex = Godot.JoyButton.LeftShoulder, Pressed = true, Device = 0 });
        Input.ParseInputEvent(new InputEventJoypadButton { ButtonIndex = Godot.JoyButton.RightShoulder, Pressed = true, Device = 0 });
        await Frames(3);
        bool ambiguous = !inv.TwoHandedEquipped && !P.DebugMenuOpen && !P.TuningOpen;
        await JoyButton(Godot.JoyButton.LeftShoulder, false);
        await JoyButton(Godot.JoyButton.RightShoulder, false);
        await JoyButton(Godot.JoyButton.DpadDown, false);
        await Frames(2);

        await JoyButton(Godot.JoyButton.LeftShoulder, true);
        await Frames(2);
        bool wheel = P.Hud.Picker.IsOpen;
        await JoyButton(Godot.JoyButton.DpadDown, true);
        await Frames(3);
        bool closed = wheel && !P.Hud.Picker.IsOpen && !inv.TwoHandedEquipped;
        await JoyButton(Godot.JoyButton.LeftShoulder, false);
        await JoyButton(Godot.JoyButton.DpadDown, false);
        await Frames(2);

        int spare = P.Energy.SpareMagazines;
        await JoyButton(Godot.JoyButton.DpadDown, true);
        await Frames(1);
        await JoyButton(Godot.JoyButton.X, true);
        await JoyButton(Godot.JoyButton.X, false);
        await Frames(2);
        bool reloaded = spare > 0 && P.Energy.SpareMagazines == spare - 1 && !P.DebugMenuOpen;
        await JoyButton(Godot.JoyButton.DpadDown, false);
        await Frames(2);
        await Place(new Vector3(0f, 0.05f, 80f), 0f, 6);
        P.Energy.DebugRefill();
        int spare2 = P.Energy.SpareMagazines;
        await JoyButton(Godot.JoyButton.X, true);
        await JoyButton(Godot.JoyButton.X, false);
        await Frames(3);
        string squareMsg = P.LastMessage;
        bool squareStill = squareMsg.Contains("Installed fresh") && P.Energy.SpareMagazines == spare2 - 1;

        int refuse0 = P.HealRefusals;
        int spare3 = P.Energy.SpareMagazines;
        await JoyButton(Godot.JoyButton.DpadUp, true);
        await JoyButton(Godot.JoyButton.DpadUp, false);
        await Frames(2);
        bool noHeal = P.HealRefusals == refuse0 + 1 && P.Energy.SpareMagazines == spare3 && !P.HealCommitting;
        P.GiveBandages(2);
        P.Health.SetCurrent(40f);
        float hp0 = P.Health.Current;
        int stacks = inv.CountOf(ItemDatabase.FieldBandage);
        await JoyButton(Godot.JoyButton.DpadUp, true);
        await JoyButton(Godot.JoyButton.DpadUp, false);
        await Frames(8);
        bool waiting = P.HealCommitting && Mathf.IsEqualApprox(P.Health.Current, hp0, 0.1f) && inv.CountOf(ItemDatabase.FieldBandage) == stacks;
        await JoyButton(Godot.JoyButton.DpadUp, true);
        await JoyButton(Godot.JoyButton.DpadUp, false);
        await Frames(40);
        bool applied = !P.HealCommitting && P.Health.Current > hp0 + 20f && inv.CountOf(ItemDatabase.FieldBandage) == stacks - 1 && P.HealApplies >= 1;

        P.Health.SetCurrent(40f);
        await JoyButton(Godot.JoyButton.DpadUp, true);
        await JoyButton(Godot.JoyButton.DpadUp, false);
        await Frames(4);
        P.ToggleDebugMenu();
        await Frames(8);
        bool cancelled = !P.HealCommitting && inv.CountOf(ItemDatabase.FieldBandage) == stacks - 1 && P.Health.Current <= 41f;
        if (P.DebugMenuOpen) P.ToggleDebugMenu();
        await Frames(2);

        int beforeSheath = P.Combat.SwingsStarted;
        StanceMode.Reset();
        Input.ActionPress(InputActions.HandLeft);
        await Frames(8);
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(4);
        bool sheathed = StanceMode.Sheathed && P.Combat.SwingsStarted == beforeSheath && c.CastsFired >= 0;
        StanceMode.ArmCombat();
        if (inv.TwoHandedEquipped) { await JoyButton(Godot.JoyButton.DpadDown, true); await Frames(1); await JoyButton(Godot.JoyButton.LeftShoulder, true); await Frames(2); await JoyButton(Godot.JoyButton.LeftShoulder, false); await JoyButton(Godot.JoyButton.DpadDown, false); await Frames(2); }
        Input.ActionPress(InputActions.HandLeft);
        await Frames(10);
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(8);
        bool armed = P.Combat.SwingsStarted > beforeSheath;

        Check(alone && invalid && two && held && released && ambiguous && closed && reloaded && squareStill && noHeal && waiting && applied && cancelled && sheathed && armed,
            "v7.4 Down alone is inert. Down then one shoulder does not two-hand and does not open the wheel. Down plus Square reloads. Square alone still reloads. D-pad up bandages once at the end and a menu cancels it. Normal sheathes a swing and Combat allows it",
            $"alone={alone} bad={invalid} two={two} held={held} rel={released} both={ambiguous} wheel={closed} reload={reloaded}/{squareStill} msg={squareMsg} heal={noHeal}/{waiting}/{applied}/{cancelled} sheath={sheathed}/{armed}", "input");

        int lockStarts = P.HealStarts;
        int lockStacks = inv.CountOf(ItemDatabase.FieldBandage);
        P.CutsceneLock = true;
        await JoyButton(Godot.JoyButton.DpadUp, true);
        await JoyButton(Godot.JoyButton.DpadUp, false);
        await Frames(8);
        bool talkHolds = P.CutsceneLock && !P.HealCommitting && P.HealStarts == lockStarts && inv.CountOf(ItemDatabase.FieldBandage) == lockStacks;
        P.CutsceneLock = false;
        await JoyButton(Godot.JoyButton.DpadUp, true);
        await JoyButton(Godot.JoyButton.DpadUp, false);
        await Frames(8);
        bool talkClear = !P.CutsceneLock && P.HealCommitting && P.HealStarts == lockStarts + 1 && inv.CountOf(ItemDatabase.FieldBandage) == lockStacks;
        P.ToggleDebugMenu();
        await Frames(4);
        if (P.DebugMenuOpen) P.ToggleDebugMenu();
        await Frames(2);
        Check(talkHolds && talkClear && !P.HealCommitting && !P.CutsceneLock,
            "v7.4 a bandage cannot start while a talk locks the player, and D-pad up still starts one once that lock is clear",
            $"held={talkHolds} clear={talkClear} committing={P.HealCommitting} stacks={inv.CountOf(ItemDatabase.FieldBandage)}/{lockStacks} starts={P.HealStarts}", "input");

        await JoyButton(Godot.JoyButton.DpadDown, true);
        await Frames(2);
        bool downOpen = P.DownMod;
        P.CutsceneLock = true;
        await Frames(2);
        bool downHeld = !P.DownMod;
        P.CutsceneLock = false;
        await Frames(2);
        bool downBack = P.DownMod;
        await JoyButton(Godot.JoyButton.DpadDown, false);
        await Frames(2);
        Check(downOpen && downHeld && downBack && !P.DownMod,
            "v7.4 D-pad Down is blocked while a talk holds CutsceneLock, and it works again when that lock is clear",
            $"open={downOpen} held={downHeld} back={downBack}", "input");

        var talkUi = new Remiris.Story.StoryUi { Name = "LockTalk" };
        AddChild(talkUi);
        var card = new Remiris.Levels.TalkCard(() => talkUi);
        P.CutsceneLock = true;
        bool cardOn = card.Start("a2_thrum_door") && P.CutsceneLock;
        card.Through();
        bool cardKept = !card.Running && P.CutsceneLock;
        P.CutsceneLock = false;
        bool cardSet = card.Start("a2_thrum_door") && P.CutsceneLock;
        card.Through();
        bool cardCleared = !card.Running && !P.CutsceneLock;
        talkUi.QueueFree();
        Remiris.Core.StoryFlags.Clear("thrum.gift_given");
        P.CutsceneLock = false;
        P.Inventory.LoadDebugKit();
        Check(cardOn && cardKept && cardSet && cardCleared,
            "a talk card sets CutsceneLock and puts back the lock the player already had when the card closes",
            $"prior held={cardOn} restored={cardKept} fresh set={cardSet} cleared={cardCleared}", "input");

        ReleaseAll();
        await Frames(30);
        YardActor.ClearAll();
        var careful = YardActor.Spawn(_main, YardActor.Kind.Careful, P.GlobalPosition + new Vector3(1.6f, 0.05f, 0f), P);
        var fragile = YardActor.Spawn(_main, YardActor.Kind.Fragile, P.GlobalPosition + new Vector3(-8f, 0.05f, 0f), P);
        var guard = YardActor.Spawn(_main, YardActor.Kind.Guard, P.GlobalPosition + new Vector3(0f, 0.05f, 4f), P);
        var civilian = YardActor.Spawn(_main, YardActor.Kind.Civilian, P.GlobalPosition + new Vector3(6f, 0.05f, 4f), P);
        var witness = YardActor.Spawn(_main, YardActor.Kind.Guard, guard.GlobalPosition + new Vector3(1.1f, 0f, 0f), P);
        await Frames(10);
        bool telling = careful.Phase == YardActor.Step.Windup && careful.Strikes == 0;
        await Frames(80);
        bool opened = careful.Strikes >= 1 && (careful.Open || careful.Phase == YardActor.Step.Idle || careful.Phase == YardActor.Step.Guard);
        fragile.GlobalPosition = P.GlobalPosition + new Vector3(1.4f, 0.05f, 0f);
        await Frames(50);
        bool fragileHit = fragile.Strikes >= 1;
        float g0 = guard.GetNode<Remiris.Characters.HealthComponent>("HealthComponent").Current;
        guard.GetNode<Remiris.Characters.HealthComponent>("HealthComponent").Damage(10f, P);
        bool warned = guard.Standing == YardActor.Relation.Warned && witness.Standing == YardActor.Relation.Warned && witness.Witnessed > 0;
        guard.GetNode<Remiris.Characters.HealthComponent>("HealthComponent").Damage(24f, P);
        await Frames(2);
        bool fighting = guard.Standing == YardActor.Relation.Hostile && guard.GetNode<Remiris.Characters.HealthComponent>("HealthComponent").Current < g0;
        civilian.GetNode<Remiris.Characters.HealthComponent>("HealthComponent").Damage(10f, P);
        await Frames(8);
        bool fled = civilian.Standing == YardActor.Relation.Fleeing && civilian.Strikes == 0;
        bool parrySame = Mathf.IsEqualApprox(Remiris.AI.StealthTuning.HarshParryWindow, 0.2f) && Mathf.IsEqualApprox(Remiris.AI.StealthTuning.EasierParryWindow, 0.3f);
        YardActor.ClearAll();
        await Frames(2);
        Check(telling && opened && fragileHit && warned && fighting && fled && parrySame,
            "v7.4 A careful fighter telegraphs before the hit. A fragile fighter commits. A guard warns, a witness only warns, a serious hit makes that guard fight, and a civilian flees without attacking. Parry windows stay 0.2 and 0.3",
            $"tell={telling} open={opened} fragile={fragileHit} warn={warned} ({guard.Standing}/{witness.Standing}/{witness.Witnessed}) fight={fighting} flee={fled} parry={parrySame}", "ai");
    }

    async Task V74Manager()
    {
        var room = _main.GetNode<Remiris.Debugging.TestRoom>("TestRoom");
        if (room.GetNodeOrNull("Shell") == null) room.EnsureShell();
        await Frames(2);
        int casts = P.Caster.CastsFired;
        int dodges = P.Movement.Dodges;
        if (P.DebugMenuOpen) P.ToggleDebugMenu();
        if (P.SettingsOpen) P.ToggleSettings();
        P.GetViewport().GuiReleaseFocus();
        Input.ActionPress(InputActions.Manager);
        await Frames(2);
        Input.ActionRelease(InputActions.Manager);
        bool opened = Remiris.Debugging.TestRoomPanel.IsOpen && P.Caster.CastsFired == casts;
        string managerNote = P.LastManagerNote;
        Input.ParseInputEvent(new InputEventJoypadButton { ButtonIndex = Godot.JoyButton.B, Pressed = true, Device = 0 });
        await Frames(2);
        Input.ParseInputEvent(new InputEventJoypadButton { ButtonIndex = Godot.JoyButton.B, Pressed = false, Device = 0 });
        await Frames(2);
        bool closed = !Remiris.Debugging.TestRoomPanel.IsOpen && P.Movement.Dodges == dodges;
        var bot = YardActor.Spawn(_main, YardActor.Kind.Careful, P.GlobalPosition + new Vector3(3f, 0.05f, 0f), P);
        bot.GetNode<Remiris.Characters.HealthComponent>("HealthComponent").Damage(500f, P);
        await Frames(2);
        bool down = bot.GetNode<Remiris.Characters.HealthComponent>("HealthComponent").IsDead;
        int stood = room.ResetBots();
        await Frames(2);
        bool up = stood > 0 && !bot.GetNode<Remiris.Characters.HealthComponent>("HealthComponent").IsDead && bot.GlobalPosition.DistanceTo(bot.Home) < 1.5f;
        P.Health.SetCurrent(30f);
        P.Movement.Teleport(new Vector3(40f, 0.05f, 40f), 0f);
        room.ResetPlayer();
        await Frames(2);
        bool player = P.Health.Current > 90f && P.GlobalPosition.DistanceTo(Remiris.Debugging.TestRoom.SetupPad) < 0.6f;
        room.Select("combat");
        await Frames(2);
        bool world = room.ResetWorld() && room.CurrentId == "empty";
        await Frames(2);
        world = world && room.GetNodeOrNull("Config_combat") == null;
        P.Movement.Teleport(new Vector3(12f, 0.05f, 12f), 0.4f);
        P.DebugUi.Buttons["testroom"].EmitSignal(BaseButton.SignalName.Pressed);
        await Frames(3);
        bool tp = P.GlobalPosition.DistanceTo(Remiris.Debugging.TestRoom.SetupPad) < 0.6f && Remiris.UI.SettingsMenu.TabNames[^1] == "DEBUG";
        await Frames(4);
        var floor = room.GetNode<Node3D>("Shell/RoomFloor");
        var ring = room.GetNode<Node3D>("Shell/CenterRing");
        float floorTop = Remiris.Debugging.TestRoom.FloorTop;
        bool floorOrigin = Mathf.Abs(floor.GlobalPosition.X) < 0.02f && Mathf.Abs(floor.GlobalPosition.Z) < 0.02f
                           && Mathf.Abs(floor.GlobalPosition.Y + 0.5f - floorTop) < 0.02f;
        float ringTop = ring.GlobalPosition.Y + Remiris.Debugging.TestRoom.CenterRingHeight * 0.5f;
        bool ringOk = Mathf.Abs(ring.GlobalPosition.X) < 0.02f && Mathf.Abs(ring.GlobalPosition.Z) < 0.02f
                    && Mathf.Abs(ringTop) < 0.03f
                    && Mathf.Abs(ringTop - floorTop - Remiris.Debugging.TestRoom.CenterRingHeight) < 0.03f;
        var at = P.GlobalPosition;
        bool spawn = Mathf.Abs(at.X) < 0.2f && Mathf.Abs(at.Y) < 0.08f && Mathf.Abs(at.Z) < 0.2f;
        var pinkPad = room.GetNode<Node3D>("Shell/TestWorldPad");
        bool pink = pinkPad.GlobalPosition.DistanceTo(Vector3.Zero) > 8f && at.DistanceTo(pinkPad.GlobalPosition) > 5f;
        var single = room.GetNode<TrainingDummy>("Shell/PracticeSingle");
        var quiet = room.GetNode<TrainingDummy>("Shell/PracticeQuiet");
        var ally = room.GetNode<TrainingDummy>("Shell/PracticeAlly");
        var foeA = room.GetNode<TrainingDummy>("Shell/FoeA");
        var foeB = room.GetNode<TrainingDummy>("Shell/FoeB");
        var home = single.GlobalPosition;
        int resetsBefore = single.PracticeResets;
        single.Health.Damage(single.Health.Current, P);
        int guard = 0;
        while (single.Health.IsDead && guard++ < 90) await Frames(1);
        float downDist = single.GlobalPosition.DistanceTo(home);
        bool deadAtDown = single.Health.IsDead;
        float hpAtDown = single.Health.Current;
        int resetsAtDown = single.PracticeResets;
        bool downReset = !deadAtDown && hpAtDown > 90f && downDist < 1.5f && resetsAtDown > resetsBefore;
        single.Health.Damage(12f, P);
        bool touched = single.PracticeTouched && single.Health.Current < 90f;
        single.AdvancePractice(59f);
        bool holding = touched && single.PracticeTouched && single.Health.Current < 90f;
        single.AdvancePractice(2f);
        await Frames(3);
        bool idleReset = holding && single.PracticeResets > resetsAtDown && single.Health.Current > 90f && !single.PracticeTouched;
        int quietResets = quiet.PracticeResets;
        quiet.AdvancePractice(180f);
        await Frames(2);
        bool untouched = !quiet.PracticeTouched && quiet.PracticeResets == quietResets && quiet.Health.Current > 90f;
        float allyHome = ally.Health.Current;
        ally.Health.Heal(15f);
        bool allyTouched = ally.PracticeTouched && ally.Health.Current > allyHome + 1f;
        ally.AdvancePractice(60f);
        await Frames(3);
        bool allyBack = allyTouched && !ally.PracticeTouched && Mathf.Abs(ally.Health.Current - allyHome) < 1.5f;
        foeA.Health.Damage(18f, P);
        bool groupArmed = foeA.PracticeTouched && foeB.PracticeTouched && foeB.Health.Current > 90f;
        foeA.AdvancePractice(61f);
        await Frames(3);
        bool groupReset = groupArmed && foeA.Health.Current > 90f && foeB.Health.Current > 90f && !foeA.PracticeTouched && !foeB.PracticeTouched;
        Check(floorOrigin && ringOk && spawn && pink && downReset && idleReset && untouched && allyBack && groupReset,
            "v7.4 The player spawns at the origin on a ring raised 0.2 m. The grey marker pad is a test-world marker. Dummies and allies reset on death, and the 1 minute idle reset runs only after they are touched",
            $"floor={floorOrigin} ring={ringOk} top={ringTop:0.00} spawn={spawn} at={at} pink={pink} down={downReset} dist={downDist:0.00} atDown={deadAtDown}/{hpAtDown:0}/r{resetsAtDown} idle={idleReset} quiet={untouched} ally={allyBack} group={groupReset}", "hud");
        P.ToggleSettings();
        await Frames(1);
        P.SettingsUi.ShowTab(System.Array.IndexOf(Remiris.UI.SettingsMenu.TabNames, "DEBUG"));
        await Frames(1);
        bool tab = P.SettingsOpen && P.SettingsUi.Tab == "DEBUG";
        if (P.SettingsOpen) P.ToggleSettings();
        YardActor.ClearAll();
        await V74Crystal();
        Check(opened && closed && down && up && player && world && tp && tab,
            "v7.4 Select or F10 opens the test room manager and Circle closes it without a dodge. Reset bots stands a downed fighter up. Reset player returns you to the pad. Reset world clears the module. F2 teleports to the 300 m room. Settings has a Debug tab",
            $"open={opened} close={closed} down={down} up={up} player={player} world={world} tp={tp} tab={tab} note={managerNote}", "hud");
    }

    async Task V74Crystal()
    {
        var inv = P.Inventory;
        inv.LoadDebugKit();
        await Frames(2);
        var power = P.Caster.Selected;
        float baseline = P.Energy.MaxEnergy;
        var kinetic = inv.EquippedMagazine;
        var max = ItemDatabase.Create(ItemDatabase.RamirisMax);
        var child = ItemDatabase.Create(ItemDatabase.RamirisChild);
        inv.TryAdd(max);
        inv.TryAdd(child);
        bool handRefused = !inv.EquipTo(max, Remiris.Inventory.EquipSlot.LeftHand);
        bool equipped = inv.Equip(max) && inv.EquippedMagazine == max && inv.Find(kinetic) != null
                        && Mathf.IsEqualApprox(P.Energy.MaxEnergy, Constants.RamirisMaxCapacity)
                        && P.Caster.Selected == power;
        P.Energy.DebugRefill();
        bool filled = Mathf.IsEqualApprox(P.Energy.Energy, Constants.RamirisMaxCapacity, 0.1f);
        bool childCap = inv.Equip(child) && Mathf.IsEqualApprox(P.Energy.MaxEnergy, Constants.RamirisChildCapacity)
                        && P.Energy.Energy <= Constants.RamirisChildCapacity + 0.1f && inv.EquippedMagazine != max;
        bool oneSlot = inv.EquippedMagazine == child && inv.Find(max) != null;
        DebugSettings.KidHasPowers = false;
        SaveFlags.EarlyPowers = false;
        P.SetChildMode(true);
        bool childStill = !P.PowersAllowed;
        P.SetChildMode(false);
        inv.Unequip(Remiris.Inventory.EquipSlot.LeftHand);
        inv.Unequip(Remiris.Inventory.EquipSlot.RightHand);
        P.Caster.AbortCast();
        P.Caster.SetHands(Polarity.Gravitational, Polarity.Kinetic);
        P.Energy.DebugRefill();
        int frostCasts = P.Caster.CastsFired;
        Input.ActionPress(InputActions.HandRight);
        await Frames(3);
        Input.ActionRelease(InputActions.HandRight);
        await Frames(4);
        bool frostOk = P.Caster.CastsFired == frostCasts + 1;
        int wellCasts = P.Caster.CastsFired;
        Input.ActionPress(InputActions.HandLeft);
        await Frames(3);
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(4);
        bool wellRefused = P.Caster.CastsFired == wellCasts && P.LastMessage.Contains("Ramiri pool") && P.LastMessage.Contains("Well");
        bool maxMeets = inv.Equip(max) && P.Energy.MaxEnergy + 0.01f >= Constants.PoolReqWell
                        && P.Energy.MaxEnergy + 0.01f >= Constants.PoolReqIgnite
                        && P.Energy.MaxEnergy + 0.01f >= Constants.PoolReqRepel
                        && Mathf.IsEqualApprox(Remiris.Field.RamirisPools.Required("grav_well"), Constants.PoolReqWell);
        P.Energy.DebugRefill();
        P.Caster.AbortCast();
        int wellAgain = P.Caster.CastsFired;
        Input.ActionPress(InputActions.HandLeft);
        await Frames(3);
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(4);
        bool wellCast = maxMeets && P.Caster.CastsFired == wellAgain + 1;
        bool back = inv.Unequip(Remiris.Inventory.EquipSlot.Magazine) && inv.EquippedMagazine?.Def.Id == null
                    && Mathf.IsEqualApprox(P.Energy.MaxEnergy, baseline);
        if (kinetic != null) inv.Equip(kinetic);
        Check(handRefused && equipped && filled && childCap && oneSlot && childStill && frostOk && wellRefused && wellCast && back,
            "v7.4 A Ramiris crystal fits only the crystal slot and sets the Ramiris pool. It does not grant powers. The child crystal is the low pool, so Well refuses, and Frost does not. The Max crystal meets every requirement. Taking the crystal off restores the baseline",
            $"hand={handRefused} max={equipped} filled={filled} child={childCap} one={oneSlot} kid={childStill} frost={frostOk} wellNo={wellRefused} msg={P.LastMessage} wellYes={wellCast} base={P.Energy.MaxEnergy:0}/{baseline:0} back={back}", "hud");
        await V74ChargeBars();
        await V74InventoryPad();
    }

    async Task V74ChargeBars()
    {
        var c = P.Caster;
        ReleaseAll();
        c.AbortCast();
        P.Inventory.Unequip(Remiris.Inventory.EquipSlot.LeftHand);
        P.Inventory.Unequip(Remiris.Inventory.EquipSlot.RightHand);
        c.SetHands(Polarity.Thermal, Polarity.Aqua);
        await Frames(2);
        Input.ActionPress(InputActions.HandLeft);
        await Frames(30);
        float leftOnly = c.ChargeSecondsOf(Hand.Left);
        float rightIdle = c.ChargeSecondsOf(Hand.Right);
        float combinedHalf = c.CombinedCharge;
        Input.ActionPress(InputActions.HandRight);
        await Frames(12);
        float leftAhead = c.ChargeSecondsOf(Hand.Left);
        float rightLater = c.ChargeSecondsOf(Hand.Right);
        await Frames(1);
        var leftCol = PolarityVisuals.Hud(Polarity.Thermal);
        var rightCol = PolarityVisuals.Hud(Polarity.Aqua);
        bool hud = P.Hud.ChargeRowNames == "Left/Right/Both"
                   && Mathf.IsEqualApprox(P.Hud.ChargeLeftShown, c.ChargeFor(Hand.Left) * 100f, 1.5f)
                   && Mathf.IsEqualApprox(P.Hud.ChargeRightShown, c.ChargeFor(Hand.Right) * 100f, 1.5f)
                   && Mathf.IsEqualApprox(P.Hud.ChargeBothShown, c.CombinedCharge * 100f, 1.5f)
                   && P.Hud.ChargeLeftFill.IsEqualApprox(leftCol)
                   && P.Hud.ChargeRightFill.IsEqualApprox(rightCol)
                   && P.Hud.ChargeBothFill.IsEqualApprox(leftCol.Lerp(rightCol, 0.5f));
        ReleaseAll();
        await Frames(3);
        c.AbortCast();
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        int fill = 0;
        while ((c.ChargeFor(Hand.Left) < 0.98f || c.ChargeFor(Hand.Right) < 0.98f) && fill++ < 400)
            await Frames(1);
        bool bothFull = c.ChargeFor(Hand.Left) > 0.98f && c.ChargeFor(Hand.Right) > 0.98f
                        && c.CombinedCharge > 0.98f && P.Hud.ChargeBothShown > 98f
                        && c.ChargeSecondsOf(Hand.Left) <= Constants.DualChargeCap + 0.05f;
        ReleaseAll();
        await Frames(2);
        c.AbortCast();
        bool times = Mathf.IsEqualApprox(Constants.SingleChargeCap, 2f) && Mathf.IsEqualApprox(Constants.DualChargeCap, 3f)
                     && Mathf.IsEqualApprox(Constants.PolarityChargeTime, 1f);
        bool independent = leftOnly > 0.35f && rightIdle < 0.02f && combinedHalf < leftOnly / Constants.SingleChargeCap
                           && leftAhead > rightLater + 0.1f && rightLater > 0.1f;
        Check(independent && hud && bothFull && times,
            "v7.4 Each hand has its own charge bar, colored with that hand's power. The third bar is their average and is full only when both are full. The fill caps are 2s and 3s, one second under the old 3s and 4s. Weapon charge time stays 1.0s",
            $"L={leftOnly:0.00}->{leftAhead:0.00} R={rightIdle:0.00}->{rightLater:0.00} both={combinedHalf:0.00} hud={hud} rows={P.Hud.ChargeRowNames} full={bothFull} cap={Constants.SingleChargeCap:0}/{Constants.DualChargeCap:0} weapon={Constants.PolarityChargeTime:0.0}", "hud");
    }

    async Task V74InventoryPad()
    {
        var inv = P.Inventory;
        inv.LoadDebugKit();
        var crystal = ItemDatabase.Create(ItemDatabase.RamirisMax);
        inv.TryAdd(crystal);
        if (!P.InventoryOpen) P.ToggleInventory();
        await Frames(2);
        var ui = P.Hud.Inventory;
        // belt plus list (12/11): right off the list lands on the belt; left off the belt returns to the list
        ui.FocusList(0);
        int powers = P.Caster.CastsFired;
        var leftPower = P.Caster.SelectedFor(Hand.Left);
        await JoyButton(Godot.JoyButton.DpadRight, true);
        await JoyButton(Godot.JoyButton.DpadRight, false);
        await Frames(2);
        bool crossed = ui.OnBelt && ui.OnEquip && ui.EquipFocus == Remiris.Inventory.EquipSlot.LeftHand && P.Caster.SelectedFor(Hand.Left) == leftPower && P.Caster.CastsFired == powers;
        await JoyButton(Godot.JoyButton.DpadLeft, true);
        await JoyButton(Godot.JoyButton.DpadLeft, false);
        await Frames(2);
        bool back = !ui.OnBelt;
        ui.FocusItem(crystal);
        await JoyButton(Godot.JoyButton.A, true);
        await JoyButton(Godot.JoyButton.A, false);
        bool grabbed = ui.Held == crystal;
        ui.FocusEquip(Remiris.Inventory.EquipSlot.Magazine);
        ui.GrabOrPlace();
        bool inSlot = inv.EquippedMagazine == crystal && ui.Held == null;
        ui.FocusEquip(Remiris.Inventory.EquipSlot.Magazine);
        ui.GrabOrPlace();
        bool holdingOff = ui.Held == crystal;
        ui.FocusList(0);
        ui.GrabOrPlace();
        bool backInPack = ui.Held == null && inv.EquippedMagazine != crystal && inv.Find(crystal) != null;
        var weapon = inv.LeftHand;
        ui.FocusEquip(Remiris.Inventory.EquipSlot.LeftHand);
        await JoyButton(Godot.JoyButton.X, true);
        await JoyButton(Godot.JoyButton.X, false);
        bool stowed = weapon != null && inv.LeftHand == null && inv.Find(weapon) != null;
        ui.FocusItem(weapon);
        ui.GrabOrPlace();
        ui.FocusEquip(Remiris.Inventory.EquipSlot.LeftHand);
        ui.GrabOrPlace();
        bool rehand = inv.LeftHand == weapon;
        // a quick slot: Cross on a thing, Cross on slot 5 sets hotkey 5; Square clears it
        var vial = inv.Items.First(p => p.Item.Def.Category == ItemCategory.Consumable).Item;
        ui.FocusItem(vial); ui.GrabOrPlace(); ui.FocusQuick(5); ui.GrabOrPlace();
        bool quick = P.Hotkeys[4].Kind == PlayerController.HotkeyKind.Item && P.Hotkeys[4].Item == vial && ui.ItemIn(Remiris.UI.InventoryPanel.BeltSlot.QuickSlot(5)) == vial;
        ui.UseFocused();
        bool cleared = P.Hotkeys[4].Kind == PlayerController.HotkeyKind.None;
        ui.FocusItem(crystal);
        ui.GrabOrPlace();
        await JoyButton(Godot.JoyButton.B, true);
        await JoyButton(Godot.JoyButton.B, false);
        bool cancelled = ui.Held == null && P.InventoryOpen && inv.Find(crystal) != null;
        // tap = one step, hold = repeat (D-pad held down the list)
        ui.FocusList(0);
        int before = ui.ListIndex;
        Input.ParseInputEvent(new InputEventJoypadButton { ButtonIndex = Godot.JoyButton.DpadDown, Pressed = true, Device = 0 });
        await Frames(2);
        int afterTap = ui.ListIndex;
        await Frames(Mathf.CeilToInt((Constants.StickRepeatDelay + Constants.StickRepeatRate * 2.5f) * 60f));
        int afterHold = ui.ListIndex;
        Input.ParseInputEvent(new InputEventJoypadButton { ButtonIndex = Godot.JoyButton.DpadDown, Pressed = false, Device = 0 });
        await Frames(2);
        bool repeat = afterTap == (before + 1) % Mathf.Max(1, ui.List.Count) && (afterHold - afterTap + ui.List.Count) % ui.List.Count >= 2;
        if (P.InventoryOpen) P.ToggleInventory();
        Check(crossed && back && grabbed && inSlot && holdingOff && backInPack && stowed && rehand && quick && cleared && cancelled && repeat,
            "Belt plus list on the controller: right off the list reaches the belt and left comes back. Cross picks up and puts into the magazine, a hand and quick slot 5. Square takes a hand off and clears a quick slot. Circle drops a held thing back and leaves the pack open. Tap moves one row, hold repeats",
            $"cross={crossed} back={back} grab={grabbed} slot={inSlot} off={holdingOff} pack={backInPack} stow={stowed} hand={rehand} quick={quick} clear={cleared} cancel={cancelled} repeat={before}->{afterTap}->{afterHold} action={ui.LastAction}", "hud");
        await V74Frost();
    }

    async Task WaitMist(Remiris.Field.FrostMist mist, float age)
    {
        int guard = 0;
        while (mist != null && GodotObject.IsInstanceValid(mist) && mist.IsInsideTree() && mist.Age < age && guard++ < 900)
            await Frames(1);
    }

    async Task V74Frost()
    {
        var help = Remiris.UI.RemirisHud.HelpKeyboard;
        bool helpOk = help.Contains("F2 debug menu (refill)") && help.Contains("F3 tuning") && help.Contains("F9 debug HUD")
                      && help.Contains("F6 test room") && help.Contains("F10 test room manager") && help.Contains("Down + Square")
                      && !help.Contains("F5 plaza") && !help.Contains("F6 yard") && !help.Contains("E use / reload") && !help.Contains("hold Q + LMB / RMB = two-hand");
        bool listed = P.DebugUi.Buttons.ContainsKey("testroom") && Remiris.UI.SettingsMenu.TabNames[^1] == "DEBUG";
        bool ranges = Mathf.IsEqualApprox(Constants.HoarfrostHeavyRange, 100f) && Mathf.IsEqualApprox(Constants.KineticRange, 25f)
                      && Mathf.IsEqualApprox(Remiris.Field.PolarityCaster.RangeOf(Polarity.Kinetic), 25f);
        var room = _main.GetNode<Remiris.Debugging.TestRoom>("TestRoom");
        if (room.GetNodeOrNull("Shell") == null) room.EnsureShell();
        Remiris.Field.FrostMist.ClearAll();
        P.Inventory.Unequip(Remiris.Inventory.EquipSlot.LeftHand);
        P.Inventory.Unequip(Remiris.Inventory.EquipSlot.RightHand);
        var c = P.Caster;
        c.AbortCast();
        c.SetHands(Polarity.Kinetic, Polarity.Kinetic);
        DebugSettings.UnlimitedPowers = true;
        P.TeleportTo(new Vector3(0f, 0.05f, 20f), 0f);
        P.AimAt(P.GlobalPosition + Vector3.Up * 40f);
        await Frames(2);
        c.DebugPresentCharge(Constants.DualChargeCap, Constants.DualChargeCap, true);
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        await Frames(Mathf.CeilToInt(Constants.CastTapWindow * 60f) + 8);
        Input.ActionRelease(InputActions.HandRight);
        await Frames(Mathf.CeilToInt(Constants.CastTapWindow * 60f) + 12);
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(4);
        var shot = Remiris.Field.FrostMist.Active.Count > 0 ? Remiris.Field.FrostMist.Active[0] : null;
        float dist = shot == null ? 0f : shot.GlobalPosition.DistanceTo(P.GlobalPosition);
        bool reached = shot != null && dist > 70f && dist < 130f && c.LastComboName == "Frost mist"
                       && Mathf.IsEqualApprox(c.LastRange, Constants.HoarfrostHeavyRange, 1.5f);
        Remiris.Field.FrostMist.ClearAll();
        ReleaseAll();
        c.AbortCast();

        var at = new Vector3(36f, 0.05f, 36f);
        var dummy = NewDummy(at);
        await Frames(2);
        var host = Remiris.World.StatusHost.FindOn(dummy);
        var mist = Remiris.Field.FrostMist.Spawn(_main, at + Vector3.Up * 0.4f, Constants.HoarfrostDeepRadius, P);
        await Frames(2);
        var throughA = at + new Vector3(0f, 1.5f, -16f);
        var throughB = at + new Vector3(0f, 1.5f, 16f);
        var sideA = at + new Vector3(18f, 1.5f, 0f);
        var sideB = at + new Vector3(18f, 1.5f, 6f);
        bool blocked = Remiris.Field.FrostMist.BlocksSight(throughA, throughB);
        bool openLane = !Remiris.Field.FrostMist.BlocksSight(sideA, sideB);
        bool blind = Remiris.Field.FrostMist.BlocksSight(at + Vector3.Up, throughB);
        P.TeleportTo(at, 0f);
        P.Temperature.Set(Constants.BodyTempNeutral);
        await WaitMist(mist, 1.5f);
        float cold = P.Temperature.Value;
        bool chill = cold < Constants.BodyTempNeutral - 0.5f;
        bool fog = P.Hud.FrostFogAlpha > 0.5f;
        bool stunned = host != null && host.IsStunned && mist.EffectsActive && mist.VisualAlpha > 0.9f;
        await WaitMist(mist, 4f);
        bool extended = host != null && host.IsStunned && mist.EffectsActive;
        dummy.GlobalPosition = at + new Vector3(22f, 0f, 0f);
        await WaitMist(mist, 4.4f);
        bool tail = host != null && host.IsStunned;
        await WaitMist(mist, 5.5f);
        bool solid = mist.EffectsActive && mist.VisualAlpha > 0.95f && GodotObject.IsInstanceValid(mist);
        await WaitMist(mist, 6.5f);
        bool fading = mist.EffectsActive && mist.VisualAlpha < 0.9f && mist.VisualAlpha > 0.45f && GodotObject.IsInstanceValid(mist);
        await WaitMist(mist, 7.25f);
        bool effectsOff = !mist.EffectsActive && GodotObject.IsInstanceValid(mist) && mist.IsInsideTree() && !host.IsStunned;
        await WaitMist(mist, 8.3f);
        bool gone = !GodotObject.IsInstanceValid(mist) || !mist.IsInsideTree();
        dummy.QueueFree();
        P.Temperature.Set(Constants.BodyTempNeutral);
        P.TeleportTo(Remiris.Debugging.TestRoom.SetupPad, 0f);
        DebugSettings.UnlimitedPowers = false;
        Remiris.Field.FrostMist.ClearAll();
        Check(helpOk && listed && ranges && reached && blocked && openLane && blind && chill && fog && stunned && extended && tail && solid && fading && effectsOff && gone,
            "v7.4 Hoarfrost's heavy dual reaches 100 m, then the frost mist blocks sight through it and blinds anyone inside. It chills body temperature. A burst stun is 3 s and does not run out while the NPC stays in the cloud. The fade starts at 6 s while effects are still on. Effects stop at 7 s. The cloud is removed at 8 s. Single-hand range stays 25 m. Help no longer says F6 yard or E use/reload",
            $"help={helpOk} menu={listed} range={ranges} shot={reached} dist={dist:0} name={c.LastComboName} last={c.LastRange:0} block={blocked} open={openLane} blind={blind} temp={cold:0.0} fog={fog} stun={stunned} ext={extended} tail={tail} solid={solid} fade={fading} off={effectsOff} gone={gone}", "powers");
        await V74Pyre();
    }

    async Task V74Pyre()
    {
        var c = P.Caster;
        DebugSettings.UnlimitedPowers = true;
        DebugSettings.GodMode = true;
        c.AbortCast();
        ReleaseAll();
        P.Inventory.Unequip(Remiris.Inventory.EquipSlot.LeftHand);
        P.Inventory.Unequip(Remiris.Inventory.EquipSlot.RightHand);
        c.SetHands(Polarity.Aqua, Polarity.Thermal);
        await Frames(2);
        Input.ActionPress(InputActions.HandRight);
        await Frames(15);
        float small = c.ChargeFor(Hand.Right);
        await Frames(40);
        float bigger = c.ChargeFor(Hand.Right);
        bool grew = small > 0.05f && bigger > small + 0.05f && c.PyreBallScale(Hand.Right) == 0f && !c.FlameActive;
        int guard = 0;
        while (!c.FlameActive && guard++ < 260) await Frames(1);
        bool atCap = c.FlameActive;
        Input.ActionRelease(InputActions.HandRight);
        await Frames(6);
        bool earlyStop = !c.FlameActive;
        Input.ActionPress(InputActions.HandRight);
        guard = 0;
        while (!c.FlameActive && guard++ < 260) await Frames(1);
        guard = 0;
        while (c.FlameActive && guard++ < 420) await Frames(1);
        bool five = !c.FlameActive && guard < 400;
        Input.ActionRelease(InputActions.HandRight);
        await Frames(4);
        c.AbortCast();
        ReleaseAll();
        c.SetHands(Polarity.Thermal, Polarity.Thermal);
        await JoyAxis(Godot.JoyAxis.TriggerLeft, 1f);
        await JoyAxis(Godot.JoyAxis.TriggerRight, 1f);
        await Frames(200);
        bool dualHeld = !c.FlameActive && c.ChargeFor(Hand.Left) > 0.9f && c.ChargeFor(Hand.Right) > 0.9f;
        await JoyAxis(Godot.JoyAxis.TriggerLeft, 0f);
        await Frames(Mathf.CeilToInt(Constants.CastTapWindow * 60f) + 6);
        string nukeName = c.LastComboName;
        bool nuke = nukeName == "Mininuke" || c.LastMessage.Contains("MININUKE");
        await JoyAxis(Godot.JoyAxis.TriggerRight, 0f);
        await Frames(4);
        c.AbortCast();
        ReleaseAll();

        var aim = new Vector3(70f, 0.9f, 70f);
        var direct = MakeProp("SplashCore", aim, 8f, MaterialKind.Timber);
        var near = MakeProp("SplashNear", aim + new Vector3(1.4f, 0f, 0f), 8f, MaterialKind.Timber);
        var far = MakeProp("SplashFar", aim + new Vector3(3.6f, 0f, 0f), 8f, MaterialKind.Stone);
        foreach (var b in new[] { direct, near, far }) { b.GravityScale = 0f; b.AxisLockLinearY = true; }
        await Frames(2);
        await AimFrom(aim + new Vector3(0f, -0.8f, -6f), aim);
        c.SetHands(Polarity.Aqua, Polarity.Thermal);
        Input.ActionPress(InputActions.HandRight);
        await Frames(110);
        bool stillBall = !c.FlameActive && c.ChargeFor(Hand.Right) > 0.5f && c.PyreBallScale(Hand.Right) == 0f;
        Input.ActionRelease(InputActions.HandRight);
        var shot = new PyreShot { Charge = 0.9f, Velocity = Vector3.Right, OwnerBody = P, Source = c, TopLevel = true };
        _main.AddChild(shot);
        shot.GlobalPosition = aim;
        c.DeliverFireball(shot, direct, Vector3.Left);
        shot.QueueFree();
        var nearHost = StatusHost.FindOn(near);
        var farHost = StatusHost.FindOn(far);
        bool splash = c.LastSplashed > 0 && nearHost.Has(StatusIds.Heated) && !farHost.Has(StatusIds.Heated);

        var spot = new Vector3(80f, 0.4f, 80f);
        var metal = MakeProp("HeatMetal", spot, 8f, MaterialKind.Metal);
        var stone = MakeProp("HeatStone", spot + new Vector3(1f, 0f, 0f), 8f, MaterialKind.Stone);
        var wood = MakeProp("HeatWood", spot + new Vector3(0f, 0f, 1f), 8f, MaterialKind.Timber);
        foreach (var b in new[] { metal, stone, wood }) { b.GravityScale = 0f; b.AxisLockLinearY = true; }
        var bar = ThermalBar.Spawn(_main, spot + new Vector3(2f, 0.4f, 0f));
        await Frames(2);
        var mHost = StatusHost.FindOn(metal);
        var sHost = StatusHost.FindOn(stone);
        var wHost = StatusHost.FindOn(wood);
        var barHost = StatusHost.FindOn(bar);
        for (int i = 0; i < 80; i++)
        {
            mHost.AbsorbHeat(0.05f, Constants.PyreHeatRate);
            sHost.AbsorbHeat(0.05f, Constants.PyreHeatRate);
            wHost.AbsorbHeat(0.05f, Constants.PyreHeatRate);
            barHost.AbsorbHeat(0.05f, Constants.PyreHeatRate);
        }
        bool rates = mHost.Heat > sHost.Heat + 0.25f && mHost.Expanded && bar.Tripped;
        bool woodBurn = wHost.Has(StatusIds.Burn) && !sHost.Has(StatusIds.Burn);
        float m0 = mHost.Heat, s0 = sHost.Heat;
        await Frames(60);
        bool cools = m0 - mHost.Heat > s0 - sHost.Heat + 0.05f;
        metal.QueueFree(); stone.QueueFree(); wood.QueueFree(); bar.QueueFree(); direct.QueueFree(); near.QueueFree(); far.QueueFree();
        DebugSettings.GodMode = false;
        DebugSettings.UnlimitedPowers = false;
        c.AbortCast();
        ReleaseAll();
        Check(grew && atCap && earlyStop && five && dualHeld && nuke && stillBall && splash && rates && woodBurn && cools,
            "v7.4 A Pyre charge grows and the filled hand disc stays hidden while the dial is up. Above 80% it splashes 2 m. At 100% it becomes a flamethrower and stops at 5 s. Holding both Pyre hands does not start that thrower, and the release is the mininuke. Metal heats and cools faster than stone, wood ignites, and a metal bar expands",
            $"grew={grew} {small:0.00}->{bigger:0.00} cap={atCap} early={earlyStop} five={five} dual={dualHeld} nuke={nuke}/{nukeName} ball={stillBall} splash={splash} near={nearHost?.Heat:0.00} far={farHost?.Heat:0.00} metal={mHost?.Heat:0.00} stone={sHost?.Heat:0.00} expand={bar.Tripped} burn={woodBurn} cool={cools}", "powers");
    }

    async Task V74PowerDual()
    {
        ReleaseAll();
        if (P.Embodied.Active) P.Embodied.Deactivate();
        DebugSettings.GodMode = false;
        var c = P.Caster;
        var inv = P.Inventory;
        if (inv.TwoHandedEquipped) inv.TwoHand(inv.TwoHandFrom ?? Remiris.Inventory.EquipSlot.LeftHand);
        var keepL = inv.LeftHand;
        var keepR = inv.RightHand;
        if (keepL != null) inv.Unequip(Remiris.Inventory.EquipSlot.LeftHand);
        if (keepR != null) inv.Unequip(Remiris.Inventory.EquipSlot.RightHand);
        c.SetHands(Polarity.Thermal, Polarity.Kinetic);
        bool godPreset = DebugSettings.GodmodePreset;
        DebugSettings.GodmodePreset = false;
        if (P.Energy.SpareMagazines < 1) P.Energy.DebugRefill();
        int spares0 = P.Energy.SpareMagazines;
        int reloads0 = P.ReloadChords;
        float energy = P.Energy.Energy;
        int casts = c.CastsFired;
        await JoyAxis(Godot.JoyAxis.TriggerLeft, 1f);
        await JoyButton(Godot.JoyButton.X, true);
        await Frames(2);
        bool leftOn = c.PowerDualActive && c.PowerDualHand == Hand.Left
                      && c.CastPower(Hand.Left) == Polarity.Thermal && c.CastPower(Hand.Right) == Polarity.Thermal
                      && c.SelectedFor(Hand.Left) == Polarity.Thermal && c.SelectedFor(Hand.Right) == Polarity.Kinetic
                      && !P.Embodied.Active && Mathf.IsEqualApprox(P.Embodied.SpeedMult, 1f) && Mathf.IsEqualApprox(P.Energy.Energy, energy)
                      && !inv.TwoHandedEquipped;
        await JoyButton(Godot.JoyButton.X, false);
        await JoyAxis(Godot.JoyAxis.TriggerLeft, 0f);
        await Frames(6);
        bool leftClean = leftOn && c.CastsFired == casts && !c.IsCharging
                         && P.ReloadChords == reloads0 && P.Energy.SpareMagazines == spares0;
        await JoyAxis(Godot.JoyAxis.TriggerLeft, 1f);
        await JoyButton(Godot.JoyButton.X, true);
        await Frames(2);
        bool leftOff = !c.PowerDualActive && c.SelectedFor(Hand.Left) == Polarity.Thermal && c.SelectedFor(Hand.Right) == Polarity.Kinetic;
        await JoyButton(Godot.JoyButton.X, false);
        await JoyAxis(Godot.JoyAxis.TriggerLeft, 0f);
        await Frames(4);
        await JoyAxis(Godot.JoyAxis.TriggerRight, 1f);
        await JoyButton(Godot.JoyButton.X, true);
        await Frames(2);
        bool rightOn = c.PowerDualActive && c.PowerDualHand == Hand.Right && c.CastPower(Hand.Right) == Polarity.Kinetic
                       && c.SelectedFor(Hand.Left) == Polarity.Thermal && c.SelectedFor(Hand.Right) == Polarity.Kinetic
                       && P.ReloadChords == reloads0 && P.Energy.SpareMagazines == spares0;
        await JoyButton(Godot.JoyButton.X, false);
        await JoyAxis(Godot.JoyAxis.TriggerRight, 0f);
        await Frames(4);
        c.EndPowerDual();
        c.SetHands(Polarity.Thermal, Polarity.Kinetic);
        Input.ActionPress(InputActions.HandRight);
        await Frames(2);
        Input.ActionPress(InputActions.Use);
        await Frames(2);
        bool keyOn = c.PowerDualActive && c.CastPower(Hand.Right) == Polarity.Kinetic
                     && c.SelectedFor(Hand.Left) == Polarity.Thermal && c.SelectedFor(Hand.Right) == Polarity.Kinetic;
        int midCasts = c.CastsFired;
        Input.ActionRelease(InputActions.Use);
        Input.ActionRelease(InputActions.HandRight);
        await Frames(6);
        bool keyClean = keyOn && c.CastsFired == midCasts && !c.IsCharging;
        await JoyAxis(Godot.JoyAxis.TriggerLeft, 1f);
        await JoyAxis(Godot.JoyAxis.TriggerRight, 1f);
        await JoyButton(Godot.JoyButton.X, true);
        await Frames(2);
        bool both = c.PowerDualActive && c.PowerDualHand == Hand.Left && c.CastPower(Hand.Left) == Polarity.Thermal
                    && c.SelectedFor(Hand.Right) == Polarity.Kinetic;
        await JoyButton(Godot.JoyButton.X, false);
        await JoyAxis(Godot.JoyAxis.TriggerLeft, 0f);
        await JoyAxis(Godot.JoyAxis.TriggerRight, 0f);
        await Frames(4);
        c.EndPowerDual();
        c.SetHands(Polarity.Thermal, Polarity.Kinetic);
        await JoyButton(Godot.JoyButton.DpadDown, true);
        await JoyAxis(Godot.JoyAxis.TriggerLeft, 1f);
        await JoyButton(Godot.JoyButton.X, true);
        await Frames(2);
        bool downLeft = c.PowerDualActive && c.PowerDualHand == Hand.Left
                        && P.ReloadChords == reloads0 && P.Energy.SpareMagazines == spares0;
        await JoyButton(Godot.JoyButton.X, false);
        await JoyAxis(Godot.JoyAxis.TriggerLeft, 0f);
        await Frames(3);
        c.EndPowerDual();
        await JoyAxis(Godot.JoyAxis.TriggerRight, 1f);
        await JoyButton(Godot.JoyButton.X, true);
        await Frames(2);
        bool downRight = c.PowerDualActive && c.PowerDualHand == Hand.Right
                         && c.SelectedFor(Hand.Left) == Polarity.Thermal && c.SelectedFor(Hand.Right) == Polarity.Kinetic
                         && P.ReloadChords == reloads0 && P.Energy.SpareMagazines == spares0;
        await JoyButton(Godot.JoyButton.X, false);
        await JoyButton(Godot.JoyButton.DpadDown, false);
        await JoyAxis(Godot.JoyAxis.TriggerRight, 0f);
        c.AbortCast();
        ReleaseAll();
        await Frames(3);
        DebugSettings.GodmodePreset = godPreset;
        c.SetHands(Polarity.Thermal, Polarity.Kinetic);
        float mixed = c.ScalePower(10f);
        c.SetHands(Polarity.Thermal, Polarity.Thermal);
        float equipped = c.ScalePower(10f);
        c.SetHands(Polarity.Thermal, Polarity.Kinetic);
        c.TogglePowerDual(Hand.Left);
        float toggled = c.ScalePower(10f);
        bool toggleSame = c.PowerDualActive && c.CastPower(Hand.Left) == Polarity.Thermal
                          && c.SelectedFor(Hand.Left) == Polarity.Thermal && c.SelectedFor(Hand.Right) == Polarity.Kinetic;
        c.EndPowerDual();
        float restored = c.ScalePower(10f);
        bool scale = Mathf.IsEqualApprox(mixed, 10f) && Mathf.IsEqualApprox(equipped, 11f) && toggleSame && Mathf.IsEqualApprox(toggled, 11f)
                     && Mathf.IsEqualApprox(restored, 10f)
                     && Mathf.IsEqualApprox(Remiris.Tuning.LiveTuning.Get("power.dual_damage", 0f), Constants.DualPowerDamage);
        bool chips = Remiris.Tuning.TagGroups.InGroup(Remiris.Tuning.TagGroups.Kind.Powers, new[] { "Dual power" }).Contains("Dual power")
                     && Remiris.Tuning.TagGroups.InGroup(Remiris.Tuning.TagGroups.Kind.Damage, new[] { "Dual power" }).Contains("Dual power");
        c.SetHands(Polarity.Thermal, Polarity.Thermal);
        c.TogglePowerDual(Hand.Left);
        P.Energy.DebugRefill();
        int fired = c.CastsFired;
        await Cast(8, Hand.Right);
        bool spl = c.PowerDualActive && c.CastsFired > fired && c.LastComboName == "Pyre fireball";
        await HoldDual(24);
        bool dpl = c.LastComboName == "Range heat";
        Input.ActionRelease(InputActions.HandLeft);
        c.AbortCast();
        ReleaseAll();
        var before = c.SelectedFor(Hand.Left);
        await JoyButton(Godot.JoyButton.DpadRight, true);
        await JoyButton(Godot.JoyButton.DpadRight, false);
        bool cycled = c.PowerDualActive && c.SelectedFor(Hand.Left) == before && c.SelectedFor(Hand.Right) != before;
        bool slots = CastMap.For(Polarity.Thermal, CastMap.Slot.SingleLight) == CastMap.Effect.PyreFireball
                     && CastMap.For(Polarity.Thermal, CastMap.Slot.SingleHeavy) == CastMap.Effect.PyreFireball
                     && CastMap.For(Polarity.Thermal, CastMap.Slot.DualLight) == CastMap.Effect.PyreBurst
                     && CastMap.For(Polarity.Thermal, CastMap.Slot.DualHeavy) == CastMap.Effect.PyreMassive;
        float embEnergy = P.Energy.Energy;
        bool emb = P.Embodied.TryActivate(P.Energy, Polarity.Aqua) && P.Embodied.Active && P.Embodied.SpeedMult > 1.05f && P.Energy.Energy < embEnergy - 0.5f;
        P.Embodied.Deactivate();
        bool embOff = !P.Embodied.Active && Mathf.IsEqualApprox(P.Embodied.SpeedMult, 1f);
        var room = _main.GetNode<Remiris.Debugging.TestRoom>("TestRoom");
        if (room.GetNodeOrNull("Shell") == null) room.EnsureShell();
        c.SetHands(Polarity.Thermal, Polarity.Kinetic);
        c.TogglePowerDual(Hand.Left);
        room.ResetPlayer();
        bool reset = !c.PowerDualActive && c.SelectedFor(Hand.Left) == Polarity.Thermal && c.SelectedFor(Hand.Right) == Polarity.Kinetic;
        c.TogglePowerDual(Hand.Right);
        P.TeleportTo(P.GlobalPosition + new Vector3(1f, 0f, 0f), 0f);
        await Frames(2);
        bool tele = !c.PowerDualActive && c.SelectedFor(Hand.Right) == Polarity.Kinetic;
        c.TogglePowerDual(Hand.Left);
        P.Health.Damage(P.Health.MaxHealth * 2f, P);
        await Frames(2);
        bool down = !c.PowerDualActive && c.SelectedFor(Hand.Left) == Polarity.Thermal;
        if (P.Health.IsDead || P.Health.Current < 50f) P.Respawn();
        P.DebugRefill();
        c.EndPowerDual();
        c.AbortCast();
        ReleaseAll();
        if (keepL != null) inv.EquipTo(keepL, Remiris.Inventory.EquipSlot.LeftHand);
        if (keepR != null) inv.EquipTo(keepR, Remiris.Inventory.EquipSlot.RightHand);
        Check(leftClean && leftOff && rightOn && keyClean && both && downLeft && downRight && scale && chips && cycled && spl && dpl && slots && emb && embOff && reset && tele && down,
            "v7.4 L2 or R2 plus Square puts that hand's power in both and again restores them. While a trigger is held, Square does not reload or spend a magazine, including with D-pad Down. Power damage is 1.10 whenever both hands have the same power equipped, from a normal equip or from that toggle, and 1.00 again when the hands differ. Embodiment buffs stay off",
            $"left={leftClean}/{leftOff} right={rightOn} key={keyClean} both={both} down={downLeft}/{downRight} spares={P.Energy.SpareMagazines}/{spares0} reloads={P.ReloadChords}/{reloads0} scale={mixed:0.00}/{equipped:0.00}/{toggled:0.00}/{restored:0.00} chips={chips} cycle={cycled} spl={spl} dpl={dpl} slots={slots} emb={emb}/{embOff} reset={reset} tele={tele} dead={down}", "input");
    }

    async Task V74Hoarfrost()
    {
        ReleaseAll();
        if (P.Embodied.Active) P.Embodied.Deactivate();
        var c = P.Caster;
        var inv = P.Inventory;
        if (inv.TwoHandedEquipped) inv.TwoHand(inv.TwoHandFrom ?? Remiris.Inventory.EquipSlot.LeftHand);
        var keepL = inv.LeftHand;
        var keepR = inv.RightHand;
        if (keepL != null) inv.Unequip(Remiris.Inventory.EquipSlot.LeftHand);
        if (keepR != null) inv.Unequip(Remiris.Inventory.EquipSlot.RightHand);
        c.AbortCast();
        c.SetHands(Polarity.Aqua, Polarity.Kinetic);
        DebugSettings.UnlimitedPowers = true;
        P.Energy.DebugRefill();
        Input.ActionPress(InputActions.HandRight);
        int guard = 0;
        while (c.ChargeFor(Hand.Right) < 0.25f && guard++ < 90) await Frames(1);
        float small = c.ChargeFor(Hand.Right);
        while (c.ChargeFor(Hand.Right) < 0.65f && guard++ < 180) await Frames(1);
        float bigger = c.ChargeFor(Hand.Right);
        bool grew = small > 0.15f && bigger > small + 0.2f && c.PyreBallScale(Hand.Right) == 0f && !c.FlameActive;
        Input.ActionRelease(InputActions.HandRight);
        await Frames(8);
        bool shard = c.LastComboName == "Ice shard" && c.LastSplashed == 0;
        c.AbortCast();
        ReleaseAll();
        var at = new Vector3(30f, 0.6f, -40f);
        var near = MakeProp("IceNear", at + new Vector3(1.2f, 0f, 0f), 8f, MaterialKind.Timber);
        var far = MakeProp("IceFar", at + new Vector3(4.5f, 0f, 0f), 8f, MaterialKind.Timber);
        await Frames(2);
        c.DeliverFireball(new PyreShot { Cold = true, Charge = 0.4f, Bar = 0.5f, Point = at, OwnerBody = P }, null, Vector3.Up);
        bool under = c.LastSplashed == 0;
        c.DeliverFireball(new PyreShot { Cold = true, Charge = 1f, Bar = 0.9f, Point = at, OwnerBody = P }, null, Vector3.Up);
        var nearHost = StatusHost.FindOn(near);
        var farHost = StatusHost.FindOn(far);
        bool splash = c.LastSplashed >= 1 && nearHost.Heat < -0.05f && farHost.Heat > -0.02f;
        Input.ActionPress(InputActions.HandRight);
        int arm = 0;
        while (!c.FlameActive && arm++ < 200) await Frames(1);
        bool thrower = c.FlameActive && c.FlameCold;
        int ran = 0;
        while (c.FlameActive && ran++ < 400) await Frames(1);
        bool cap = thrower && !c.FlameActive && c.FlameSpent && ran > 250 && ran < 360;
        Input.ActionRelease(InputActions.HandRight);
        c.AbortCast();
        ReleaseAll();
        var metal = MakeProp("ColdMetal", at + new Vector3(0f, 0f, 6f), 8f, MaterialKind.Metal);
        var stone = MakeProp("ColdStone", at + new Vector3(2f, 0f, 6f), 8f, MaterialKind.Stone);
        var wood = MakeProp("ColdWood", at + new Vector3(4f, 0f, 6f), 8f, MaterialKind.Timber);
        var bar = ThermalBar.Spawn(_main, at + new Vector3(6f, 0.4f, 6f));
        var wet = MakeDummy("ColdWet", at + new Vector3(0f, 0f, 8f), 60f);
        await Frames(2);
        var m = StatusHost.FindOn(metal);
        var s = StatusHost.FindOn(stone);
        var w = StatusHost.FindOn(wood);
        var barHost = StatusHost.FindOn(bar);
        var wetHost = StatusHost.FindOn(wet);
        AquaField.AquaWet(wetHost);
        float rate = Constants.HoarfrostColdRate;
        for (int i = 0; i < 50; i++)
        {
            m.AbsorbCold(0.05f, rate);
            s.AbsorbCold(0.05f, rate);
            w.AbsorbCold(0.05f, rate);
            barHost.AbsorbCold(0.05f, rate);
        }
        wetHost.AbsorbCold(1.5f, 1f);
        bool mats = m.Heat < s.Heat - 0.4f && m.Heat < -0.7f && m.Contracted && bar.Contracted;
        bool stoneHolds = s.Heat > -0.25f && !s.Contracted;
        bool froze = w.Has(StatusIds.Chilled) || w.Has(StatusIds.Frozen);
        bool wetFrozen = wetHost.Has(StatusIds.Frozen) && !wetHost.Has(StatusIds.Wet);
        float coldMetal = m.Heat;
        for (int i = 0; i < 20; i++) m.AbsorbHeat(0.05f, Constants.PyreHeatRate);
        bool offset = m.Heat > coldMetal + 0.4f;
        for (int i = 0; i < 200 && !w.Has(StatusIds.Burn); i++) w.AbsorbHeat(0.05f, Constants.PyreHeatRate);
        bool burned = w.Has(StatusIds.Burn);
        w.AbsorbCold(2f, 1f);
        bool quenched = burned && !w.Has(StatusIds.Burn) && w.Heat < 0.15f;
        bool heavy = CastMap.For(Polarity.Kinetic, CastMap.Slot.DualHeavy) == CastMap.Effect.DeepFreeze
                     && CastMap.Name(CastMap.Effect.DeepFreeze) == "Frost mist"
                     && Mathf.IsEqualApprox(Constants.HoarfrostHeavyRange, 100f)
                     && CastMap.For(Polarity.Kinetic, CastMap.Slot.SingleLight) == CastMap.Effect.IceShard;
        metal.QueueFree(); stone.QueueFree(); wood.QueueFree(); bar.QueueFree(); near.QueueFree(); far.QueueFree(); wet.QueueFree();
        DebugSettings.UnlimitedPowers = false;
        c.AbortCast();
        ReleaseAll();
        if (keepL != null) inv.EquipTo(keepL, Remiris.Inventory.EquipSlot.LeftHand);
        if (keepR != null) inv.EquipTo(keepR, Remiris.Inventory.EquipSlot.RightHand);
        Check(grew && shard && under && splash && cap && mats && stoneHolds && froze && wetFrozen && offset && quenched && heavy,
            "v7.4 Hoarfrost mirrors Pyre. The charge grows, the filled disc stays hidden, and it splashes cold above 80%. The frost thrower stops at 5 s. A cold wave chills by material, freezes what is wet, and cold offsets heat",
            $"grew={grew} {small:0.00}->{bigger:0.00} shard={shard} splash={under}/{splash} thrower={cap} ran={ran} metal={m?.Heat:0.00} stone={s?.Heat:0.00} wet={wetFrozen} offset={offset} quench={quenched} heavy={heavy}", "powers");
    }

    async Task V74Aqua()
    {
        ReleaseAll();
        if (P.Embodied.Active) P.Embodied.Deactivate();
        var c = P.Caster;
        c.AbortCast();
        c.StopFlame();
        P.Lock.Release("aqua");
        foreach (var w in AquaWard.All.ToArray()) if (GodotObject.IsInstanceValid(w)) w.QueueFree();
        foreach (var d in AquaDome.All.ToArray()) if (GodotObject.IsInstanceValid(d)) d.QueueFree();
        await Place(new Vector3(40f, 0.05f, -80f), 0f, 4);
        c.SetHands(Polarity.Aqua, Polarity.Aqua);
        DebugSettings.UnlimitedPowers = true;
        P.Energy.DebugRefill();
        bool chips = TagGroups.InGroup(TagGroups.Kind.Powers, new[] { "Aqua" }).Contains("Aqua")
                     && TagGroups.InGroup(TagGroups.Kind.Effects, new[] { "Aqua" }).Contains("Aqua")
                     && TagGroups.InGroup(TagGroups.Kind.Mechanics, new[] { "Aqua" }).Contains("Aqua")
                     && LiveTuning.Get("aqua.heal_rate", -1f) > 0f
                     && Mathf.IsEqualApprox(LiveTuning.Get("aqua.dome_radius", 0f), 8f)
                     && Mathf.IsEqualApprox(LiveTuning.Get("aqua.dome_active", 0f), 6f)
                     && Mathf.IsEqualApprox(LiveTuning.Get("aqua.dome_effects", 0f), 7f)
                     && Mathf.IsEqualApprox(LiveTuning.Get("aqua.dome_gone", 0f), 8f)
                     && Mathf.IsEqualApprox(LiveTuning.Get("aqua.ward_life", 0f), 7f)
                     && Mathf.IsEqualApprox(LiveTuning.Get("aqua.ward_shield", 0f), 60f)
                     && Mathf.IsEqualApprox(LiveTuning.Get("aqua.hose_gate", 0f), 2f);

        var ally = MakeDummy("AquaHealAlly", P.GlobalPosition + new Vector3(0f, 0f, 4.2f), 60f);
        ally.AddToGroup("ally");
        ally.Freeze = true;
        await Frames(3);
        ally.Health.SetCurrent(50f);
        P.AimAt(ally.GlobalPosition + Vector3.Up);
        int casts = c.CastsFired;
        Input.ActionPress(InputActions.HandRight);
        await Frames(36);
        float apart = new Vector3(P.GlobalPosition.X - ally.GlobalPosition.X, 0f, P.GlobalPosition.Z - ally.GlobalPosition.Z).Length();
        bool glow = c.AquaGlowOn && !c.FlameActive && c.CastsFired == casts && c.AquaPull < 0.01f && apart > 4f;   // 12/10: no magnet
        ally.GlobalPosition = P.GlobalPosition + new Vector3(0f, 0f, 1.5f);
        ally.Health.SetCurrent(40f);
        await Frames(30);
        bool healed = ally.Health.Current > 44f && !c.FlameActive && c.LastHealTarget == ally && c.CastsFired == casts;
        Input.ActionRelease(InputActions.HandRight);
        await Frames(8);
        bool released = c.CastsFired == casts && c.LastComboName == "Healing water" && !c.FlameWater;
        Check(chips && glow && healed && released,
            "v7.4 Aqua under 100% fires nothing. The hands glow, nobody is pulled (no magnet), and an ally in front is healed while in reach",
            $"chips={chips} glow={glow} pull={c.AquaPull:0.00} apart={apart:0.00} hp={ally.Health.Current:0.0} released={released} name={c.LastComboName}", "powers");

        ally.GlobalPosition = P.GlobalPosition + new Vector3(0f, 0f, 18f);
        var soaked = MakeProp("AquaHose", P.GlobalPosition + new Vector3(0f, 0.8f, 4f), 8f, MaterialKind.Timber);
        soaked.Freeze = true;
        await Frames(3);
        P.AimAt(soaked.GlobalPosition + Vector3.Up * 0.2f);
        var hoseHost = StatusHost.FindOn(soaked);
        float allyHp = ally.Health.Current;
        Input.ActionPress(InputActions.HandRight);
        int open = 0;
        while (!c.FlameWater && open++ < 200) await Frames(1);
        await Frames(8);
        bool hose = c.FlameWater && open < 160 && hoseHost.Has(StatusIds.Wet) && ally.Health.Current >= allyHp - 0.1f;
        Input.ActionRelease(InputActions.HandRight);
        await Frames(6);

        ally.GlobalPosition = P.GlobalPosition + new Vector3(0f, 0f, 1.4f);
        ally.Health.SetCurrent(30f);
        Input.ActionPress(InputActions.HandRight);
        await Frames(150);
        bool gated = !c.FlameWater && c.SecondsSinceAllyHeal < 1.2f;
        int wait = 0;
        while (!c.FlameWater && wait++ < 180) await Frames(1);
        bool later = c.FlameWater && ally.Health.Current >= 30f;
        Input.ActionRelease(InputActions.HandRight);
        c.AbortCast();
        ReleaseAll();
        soaked.QueueFree();
        Check(hose && gated && later,
            "v7.4 The water stream starts at 100% only after 2 s without an ally heal. It wets and does not hurt the ally",
            $"hose={hose} frames={open} wet={hoseHost?.Has(StatusIds.Wet)} gated={gated} since={c.SecondsSinceAllyHeal:0.00} later={later} wait={wait} ally={ally.Health.Current:0.0}", "powers");

        var npc = MakeDummy("AquaNpc", P.GlobalPosition + new Vector3(0.4f, 0f, 7f), 60f);
        npc.Freeze = true;
        ally.GlobalPosition = P.GlobalPosition + new Vector3(-1.3f, 0f, 7.2f);
        await Frames(3);
        P.AimAt(npc.GlobalPosition + Vector3.Up);
        Input.ActionPress(InputActions.HandRight);
        await Frames(3);
        P.Lock.Release("aqua");
        bool prefer = P.Lock.PreferAllies && P.Lock.NpcMagnet < 0.7f;
        P.Lock.Acquire();
        bool allyFirst = prefer && P.Lock.Target == ally;
        ally.GlobalPosition = P.GlobalPosition + new Vector3(0f, 0f, -12f);
        await Frames(2);
        P.Lock.Release("aqua");
        P.AimAt(npc.GlobalPosition + Vector3.Up);
        await Frames(2);
        P.Lock.Acquire();
        bool npcSecond = P.Lock.Target == npc;
        ally.GlobalPosition = P.GlobalPosition + new Vector3(-1.3f, 0f, 7.2f);
        await Frames(2);
        P.Lock.Release("aqua");
        P.AimAt(ally.GlobalPosition + Vector3.Up);
        await Frames(2);
        P.Lock.Acquire();
        Input.ActionRelease(InputActions.HandRight);
        ReleaseAll();
        await Frames(4);
        var near = MakeDummy("AquaNear", P.GlobalPosition + new Vector3(2.2f, 0f, 0.4f), 60f);
        near.AddToGroup("ally");
        near.Freeze = true;
        var mid = MakeDummy("AquaMid", P.GlobalPosition + new Vector3(-2.4f, 0f, 3.2f), 60f);
        mid.AddToGroup("ally");
        mid.Freeze = true;
        var far = MakeDummy("AquaFarShield", P.GlobalPosition + new Vector3(0.6f, 0f, 9.5f), 60f);
        far.AddToGroup("ally");
        far.Freeze = true;
        await Frames(2);
        LiveTuning.Set("cast.dual_heavy_pool", 6f, "test");
        AquaWard.Grant(_main, near, 1f, AquaShieldRanks.Spl, P, sent: true);
        Input.ActionRelease(InputActions.HandLeft); await Frames(3); await HoldDual(170);   // 12/10: the held hand now recharges, so let it go between casts
        var ward = AquaWard.On(ally);
        var nearWard = AquaWard.On(near);
        var midWard = AquaWard.On(mid);
        float shield = ward != null ? ward.Shield : -1f;
        float expect = Constants.AquaWardShield * LiveTuning.Get("power.dual_damage", Constants.DualPowerDamage);
        bool granted = c.LastComboName == "Water shield" && c.LastSentShields == 3 && ward != null && nearWard != null && midWard != null
                       && AquaWard.On(far) == null && AquaWard.On(P) == null
                       && ward.Rank == AquaShieldRanks.Dpl && nearWard.Rank == AquaShieldRanks.Dpl
                       && P.Lock.Target == ally && Mathf.IsEqualApprox(shield, expect, 0.6f);
        int beforeSecond = AquaWard.SentBy(P);
        Input.ActionRelease(InputActions.HandLeft); await Frames(3); await HoldDual(170);   // 12/10: the held hand now recharges, so let it go between casts
        bool waiting = c.ShieldSendBlocked && c.LastSentShields == 0 && AquaWard.SentBy(P) == beforeSecond && AquaWard.On(far) == null;
        Input.ActionRelease(InputActions.HandLeft);
        ReleaseAll();
        ally.Health.SetCurrent(70f);
        float hp0 = ally.Health.Current;
        float chip = ally.Health.Damage(30f, P);
        bool soakedHit = ward != null && chip == 0f && ally.Health.Current == hp0 && ward.Shield < shield - 20f && !ward.Splashed;
        float broke = ally.Health.Damage(90f, P);
        bool splash = broke == 0f && ally.Health.Current == hp0 && GodotObject.IsInstanceValid(ward) && ward.Broken && ward.Splashed;
        await Frames(2);
        bool gone = AquaWard.On(ally) == null;
        var greater = AquaWard.Grant(_main, ally, 1f, AquaShieldRanks.Dph, P, sent: true);
        Input.ActionRelease(InputActions.HandLeft); await Frames(3); await HoldDual(170);   // 12/10: the held hand now recharges, so let it go between casts
        bool kept = c.ShieldSendBlocked && AquaWard.On(ally) == greater && greater.Rank == AquaShieldRanks.Dph;
        greater.QueueFree();
        await Frames(3);
        Input.ActionRelease(InputActions.HandLeft); await Frames(3); await HoldDual(170);   // 12/10: the held hand now recharges, so let it go between casts
        var timed = AquaWard.On(ally);
        bool again = !c.ShieldSendBlocked && c.LastSentShields > 0 && timed != null && timed.Rank == AquaShieldRanks.Dpl;
        await Frames(330);
        bool holding = timed != null && GodotObject.IsInstanceValid(timed) && !timed.Splashed && timed.Age > 5f && timed.Age < 7.2f;
        await Frames(120);
        bool ended = AquaWard.SentBy(P) == 0;
        foreach (var w in AquaWard.All.ToArray()) if (GodotObject.IsInstanceValid(w)) w.QueueFree();
        await Frames(2);
        AquaBubble.Sync(P, true);
        int bubbles = AquaBubble.Live != null ? AquaBubble.Live.Impacts : -1;
        float embHit = P.Health.Damage(12f, npc);
        bool embodiment = AquaBubble.Live != null && AquaBubble.Live.Impacts == bubbles + 1 && embHit == 0f;
        AquaBubble.Sync(P, false);
        near.QueueFree();
        mid.QueueFree();
        far.QueueFree();
        Check(allyFirst && npcSecond && granted && waiting && soakedHit && splash && gone && holding && ended && kept && again && embodiment,
            "v7.4 A full dual light sends up to three shields, allies first, and waits until they finish. A short release does not. A greater shield is kept. The embodiment bubble still blocks",
            $"allyFirst={allyFirst} npc={npcSecond} sent={c.LastSentShields} shield={shield:0.0}/{expect:0.0} name={c.LastComboName} pool={c.LastPooledSeconds:0.00} msg={c.LastMessage} wait={waiting} hit={soakedHit} splash={splash} gone={gone} hold={holding} end={ended} kept={kept} again={again} emb={embodiment}", "powers");

        foreach (var w in AquaWard.All.ToArray()) if (GodotObject.IsInstanceValid(w)) w.QueueFree();
        LiveTuning.Set("cast.dual_heavy_pool", Constants.DualHeavyPool, "test");
        await AimFrom(new Vector3(40f, 0.05f, -110f), new Vector3(40f, 1.2f, -100f));
        c.SetHands(Polarity.Aqua, Polarity.Aqua);
        int walls = AquaWall.All.Count;
        await HoldDual(130);
        var dome = AquaDome.All.LastOrDefault();
        Input.ActionRelease(InputActions.HandLeft);
        ReleaseAll();
        if (dome == null)
        {
            ally.QueueFree();
            npc.QueueFree();
            Check(false, "v7.4 The bubble dome effects last 7 s. The dissolve shows from 6 s to 8 s, one second of warning and one second after", $"no dome name={c.LastComboName}", "powers");
            return;
        }
        bool placed = c.LastComboName == "Bubble dome" && Mathf.IsEqualApprox(dome.Radius, 8f, 0.05f) && AquaWall.All.Count == walls;
        var lesser = AquaWard.Grant(_main, ally, 1f, AquaShieldRanks.Dpl, P, sent: true);
        ally.GlobalPosition = dome.GlobalPosition + new Vector3(2f, 0f, 0f);
        npc.GlobalPosition = dome.GlobalPosition + new Vector3(-1.2f, 0.4f, 0f);
        var allyHost = StatusHost.FindOn(ally);
        var npcHost = StatusHost.FindOn(npc);
        allyHost.Apply(StatusIds.Burn);
        allyHost.Apply(StatusIds.Frozen);
        allyHost.AbsorbHeat(1f, 1f);
        npcHost.Apply(StatusIds.Chilled);
        npcHost.AbsorbCold(1f, 1f);
        ally.Health.SetCurrent(40f);
        float allyAt = ally.Health.Current;
        var allySpot = ally.GlobalPosition;
        P.Movement.Teleport(dome.GlobalPosition, 0f);
        await Frames(10);
        float foeOut = npc.GlobalPosition.DistanceTo(dome.GlobalPosition);
        float allyIn = ally.GlobalPosition.DistanceTo(allySpot);
        float healedTo = 0f;
        float playerIn = P.GlobalPosition.DistanceTo(dome.GlobalPosition);
        bool overwritten = lesser == null || !GodotObject.IsInstanceValid(lesser) || lesser.Splashed || AquaWard.On(ally) == null;
        bool blocked = placed && overwritten && foeOut > dome.Radius - 0.05f && dome.Ejected > 0
                       && allyIn < 2f && playerIn < dome.Radius - 0.5f;
        bool calmed = !allyHost.Has(StatusIds.Burn) && !allyHost.Has(StatusIds.Frozen) && !npcHost.Has(StatusIds.Chilled)
                      && Mathf.Abs(allyHost.Heat) < 0.05f && Mathf.Abs(npcHost.Heat) < 0.05f;
        await Frames(40);
        bool domeHeal = ally.Health.Current > allyAt + 2f;
        healedTo = ally.Health.Current;
        int guard = 0;
        while (GodotObject.IsInstanceValid(dome) && dome.Age < 5.3f && guard++ < 500) await Frames(1);
        npc.GlobalPosition = dome.GlobalPosition + new Vector3(1.1f, 0.3f, 0f);
        int midEject = dome.Ejected;
        await Frames(6);
        bool midActive = GodotObject.IsInstanceValid(dome) && dome.EffectsOn && !dome.Dissolving && dome.Age < 6.05f && dome.Ejected > midEject;
        while (GodotObject.IsInstanceValid(dome) && dome.Age < 6.45f && guard++ < 800) await Frames(1);
        npc.GlobalPosition = dome.GlobalPosition + new Vector3(1.1f, 0.3f, 0f);
        int warnEject = GodotObject.IsInstanceValid(dome) ? dome.Ejected : 0;
        await Frames(6);
        bool warning = GodotObject.IsInstanceValid(dome) && dome.Dissolving && dome.EffectsOn
                       && dome.VisualAlpha < 0.9f && dome.VisualAlpha > 0.4f
                       && dome.Ejected > warnEject && AquaDome.BlocksAllySend(P);
        while (GodotObject.IsInstanceValid(dome) && dome.Age < 7.35f && guard++ < 1000) await Frames(1);
        float tail = GodotObject.IsInstanceValid(dome) ? dome.VisualAlpha : 1f;
        npc.GlobalPosition = dome.GlobalPosition + new Vector3(1.1f, 0.3f, 0f);
        await Frames(8);
        bool after = GodotObject.IsInstanceValid(dome) && dome.Dissolving && !dome.EffectsOn
                     && tail < 0.55f && tail > 0.02f
                     && npc.GlobalPosition.DistanceTo(dome.GlobalPosition) < dome.Radius - 0.4f
                     && !AquaDome.BlocksAllySend(P);
        while (GodotObject.IsInstanceValid(dome) && !dome.Splashed && guard++ < 1400) await Frames(1);
        bool domeEnd = !GodotObject.IsInstanceValid(dome) || dome.Splashed;
        bool still = midActive && warning && after;
        LiveTuning.Set("cast.dual_heavy_pool", Constants.DualHeavyPool, "test");
        ReleaseAll();
        c.AbortCast();
        await Frames(4);
        c.SetHands(Polarity.Aqua, Polarity.Aqua);
        P.Energy.DebugRefill();
        await HoldDual(130);
        AquaDome dome2 = null;
        for (int i = AquaDome.All.Count - 1; i >= 0; i--)
        {
            var candidate = AquaDome.All[i];
            if (GodotObject.IsInstanceValid(candidate) && !candidate.Splashed) { dome2 = candidate; break; }
        }
        if (dome2 != null) ally.GlobalPosition = dome2.GlobalPosition + new Vector3(dome2.Radius + 2.5f, 0f, 0f);
        ally.Health.SetCurrent(80f);
        var sent = AquaWard.Grant(_main, ally, 1f, AquaShieldRanks.Dpl, P, sent: true);
        await Frames(4);
        float quietHp = ally.Health.Current;
        float leaked = ally.Health.Damage(18f, npc);
        bool quiet = dome2 != null && leaked > 0f && ally.Health.Current < quietHp - 5f
                     && GodotObject.IsInstanceValid(sent) && sent.Shield > 50f;
        LiveTuning.Set("cast.dual_heavy_pool", 6f, "test");
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(4);
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        await Frames(20);
        bool heldDuringDome = c.AquaHeldOn && AquaWard.On(P) is { Held: true };
        await Frames(150);
        Input.ActionRelease(InputActions.HandRight);
        await Frames(Mathf.CeilToInt(Constants.CastTapWindow * 60f) + 6);
        bool blockedSend = c.ShieldSendBlocked && c.LastSentShields == 0 && AquaWard.SentBy(P) == 1
                           && P.LastMessage.Contains("Ally shields blocked") && P.LastMessage.Contains("dome");
        Input.ActionRelease(InputActions.HandLeft);
        ReleaseAll();
        await Frames(4);
        P.Health.SetCurrent(80f);
        AquaBubble.Sync(P, true);
        int impacts = AquaBubble.Live != null ? AquaBubble.Live.Impacts : -1;
        float domeEmbHit = P.Health.Damage(12f, npc);
        bool embStill = AquaBubble.Live != null && AquaBubble.Live.Impacts == impacts + 1 && domeEmbHit == 0f;
        AquaBubble.Sync(P, false);
        LiveTuning.Set("cast.dual_heavy_pool", Constants.DualHeavyPool, "test");
        if (dome2 != null && GodotObject.IsInstanceValid(dome2)) dome2.QueueFree();
        if (sent != null && GodotObject.IsInstanceValid(sent)) sent.QueueFree();
        await Frames(2);
        Check(quiet && heldDuringDome && blockedSend && embStill,
            "v7.4 While the dome is up, ally shields do not block or heal and a new send is refused on the HUD. The held shield and the embodiment bubble still work",
            $"quiet={quiet} leaked={leaked:0.0} held={heldDuringDome} blocked={blockedSend} hud={P.LastMessage} emb={embStill}", "powers");
        ally.QueueFree();
        npc.QueueFree();
        c.AbortCast();
        ReleaseAll();
        DebugSettings.UnlimitedPowers = false;
        Check(blocked && calmed && domeHeal && still && domeEnd,
            "v7.4 The bubble dome effects last 7 s. The dissolve shows from 6 s to 8 s, one second of warning and one second after",
            $"placed={placed} out={foeOut:0.00} ally={allyIn:0.00} you={playerIn:0.00} ejected={dome?.Ejected} calm={calmed} heal={healedTo:0.0} mid={midActive} warn={warning} tail={tail:0.00} after={after} end={domeEnd}", "powers");
    }

    async Task V74Volt()
    {
        var c = P.Caster;
        DebugSettings.UnlimitedPowers = true;
        P.Inventory.Unequip(Remiris.Inventory.EquipSlot.LeftHand);
        P.Inventory.Unequip(Remiris.Inventory.EquipSlot.RightHand);
        c.AbortCast();
        ReleaseAll();
        if (P.Embodied.Active) P.Embodied.Deactivate();
        c.SetHands(Polarity.Luminous, Polarity.Electrostatic);
        P.Energy.DebugRefill();
        bool items = ItemDatabase.Get(ItemDatabase.StreetCleaver).Magnetic
                     && ItemDatabase.Get(ItemDatabase.IronMaul).Magnetic
                     && ItemDatabase.Get(ItemDatabase.PlateVest).Magnetic
                     && !ItemDatabase.Get(ItemDatabase.DebrisRock).Magnetic;
        bool chips = TagGroups.InGroup(TagGroups.Kind.Powers, new[] { "Volt" }).Contains("Volt")
                     && TagGroups.InGroup(TagGroups.Kind.Effects, new[] { "Volt" }).Contains("Volt")
                     && TagGroups.InGroup(TagGroups.Kind.Damage, new[] { "Volt" }).Contains("Volt")
                     && TagGroups.InGroup(TagGroups.Kind.Mechanics, new[] { "Volt" }).Contains("Volt");
        Check(items && chips,
            "v7.4 Weapons and plate are magnetic. A rock is not. Volt tuning is in Powers, Effects, Damage, and Mechanics",
            $"items={items} chips={chips}", "powers");

        var origin = new Vector3(60f, 0.05f, 40f);
        void Pin(Node3D n)
        {
            if (n is RigidBody3D rb) { rb.Freeze = true; rb.CanSleep = false; }
        }
        async Task ChargeBand(float band)
        {
            Input.ActionPress(InputActions.HandRight);
            int guard = 0;
            while (c.ChargeFor(Hand.Right) < band && !c.FlameActive && guard++ < 240)
                await Frames(1);
            Input.ActionRelease(InputActions.HandRight);
            await Frames(20);
        }

        var soft = MakeDummy("VoltSoft", origin + new Vector3(0f, 0f, 8f), 40f);
        Pin(soft);
        await Frames(3);
        await AimFrom(origin, soft.GlobalPosition + Vector3.Up * 0.9f);
        float softHp = soft.Health.Current;
        await ChargeBand(0.30f);
        float softHit = softHp - soft.Health.Current;
        var softHost = StatusHost.FindOn(soft);
        bool arcLight = c.LastComboName == "Arc flash" && c.LastSplashed == 0 && c.LastStruck.Count == 1 && c.LastStruck.Contains(soft)
                        && softHit > 1f && softHost.IsStunned;

        var hard = MakeDummy("VoltHard", origin + new Vector3(3f, 0f, 8f), 40f);
        Pin(hard);
        await Frames(2);
        await AimFrom(origin, hard.GlobalPosition + Vector3.Up * 0.9f);
        float hardHp = hard.Health.Current;
        await ChargeBand(0.70f);
        float hardHit = hardHp - hard.Health.Current;
        bool scales = hardHit > softHit + 2f && c.LastSplashed == 0;
        soft.QueueFree();
        hard.QueueFree();

        var splashA = MakeDummy("VoltSplash", origin + new Vector3(0f, 0f, 8f), 40f);
        var splashB = MakeDummy("VoltSplashB", origin + new Vector3(1.3f, 0f, 8f), 40f);
        Pin(splashA); Pin(splashB);
        await Frames(2);
        await AimFrom(origin, splashA.GlobalPosition + Vector3.Up * 0.9f);
        float splashBHp = splashB.Health.Current;
        await ChargeBand(0.86f);
        int splashed = c.LastSplashed;
        float splashDrop = splashBHp - splashB.Health.Current;
        bool splash = splashed >= 1 && splashDrop > 1f
                      && StatusHost.FindOn(splashA).IsStunned && StatusHost.FindOn(splashB).IsStunned;

        splashA.QueueFree();
        splashB.QueueFree();
        var wetBody = MakeDummy("VoltWet", origin + new Vector3(0f, 0f, 12f), 40f);
        var dryBody = MakeDummy("VoltDry", origin + new Vector3(3.5f, 0f, 12f), 40f);
        Pin(wetBody); Pin(dryBody);
        await Frames(2);
        float wetHp = wetBody.Health.Current;
        await AimFrom(origin, wetBody.GlobalPosition + Vector3.Up * 0.9f);
        var wetHost = StatusHost.FindOn(wetBody);
        wetHost.SetTimed(StatusIds.Wet, 1, 12f);
        await ChargeBand(0.45f);
        bool wasWet = wetHost.Has(StatusIds.Wet);
        float wetHit = c.LastImpactDamage;
        float wetDrop = wetHp - wetBody.Health.Current;
        await AimFrom(origin, dryBody.GlobalPosition + Vector3.Up * 0.9f);
        await ChargeBand(0.45f);
        float dryHit = c.LastImpactDamage;
        bool wetMore = wetHit > dryHit * 1.25f && wetHit < dryHit * 1.8f;
        Check(arcLight && scales && splash && wetMore,
            "v7.4 Arc flash damage rises with charge, splashes above 80% of the bar, and a wet target takes extra shock",
            $"light={softHit:0.0} hard={hardHit:0.0} splash={splashed}/{splashDrop:0.0} wet={wetHit:0.0}/{wetDrop:0.0} dry={dryHit:0.0} wetOn={wasWet} at={(IsInstanceValid(c.LastTarget) ? c.LastTarget.Name : "gone")}", "powers");
        foreach (var d in new[] { wetBody, dryBody }) if (GodotObject.IsInstanceValid(d)) d.QueueFree();

        var bolt = MakeDummy("VoltBolt", origin + new Vector3(0f, 0f, 6f), 40f);
        var jump = MakeDummy("VoltJump", origin + new Vector3(2.2f, 0f, 6.8f), 40f);
        var far = MakeDummy("VoltFar", origin + new Vector3(8f, 0f, 6f), 40f);
        Pin(bolt); Pin(jump); Pin(far);
        await Frames(3);
        await AimFrom(origin, bolt.GlobalPosition + Vector3.Up * 0.9f);
        float boltHp = bolt.Health.Current, jumpHp = jump.Health.Current, farHp = far.Health.Current;
        Input.ActionPress(InputActions.HandRight);
        int arm = 0;
        while (!c.FlameVolt && arm++ < 220) await Frames(1);
        await Frames(24);
        bool chained = c.FlameVolt && bolt.Health.Current < boltHp - 1f && jump.Health.Current < jumpHp - 1f
                       && Mathf.IsEqualApprox(far.Health.Current, farHp, 0.05f) && c.LastChainJumps >= 1;
        float peak = c.FlameTime;
        bool sawCap = c.FlameSpent;
        int life = 0;
        while (life++ < 420)
        {
            peak = Mathf.Max(peak, c.FlameTime);
            if (c.FlameSpent) sawCap = true;
            if (!c.FlameActive && life > 40) break;
            await Frames(1);
        }
        bool capped = sawCap && peak >= 4.6f && peak <= 5.25f;
        Input.ActionRelease(InputActions.HandRight);
        await Frames(4);
        Check(chained && capped,
            "v7.4 Force lightning chains once to a nearby target and stops at 5 s while the trigger is still held",
            $"chain={chained} jumps={c.LastChainJumps} bolt={boltHp - bolt.Health.Current:0.0}@{bolt.GlobalPosition} jump={jumpHp - jump.Health.Current:0.0}@{jump.GlobalPosition} far={farHp - far.Health.Current:0.0} peak={peak:0.00} cap={sawCap}", "powers");
        bolt.QueueFree(); jump.QueueFree(); far.QueueFree();

        var metal = MakeProp("VoltMetal", origin + new Vector3(0f, 0.45f, 4f), 6f, MaterialKind.Metal, 0.35f);
        Magnetic.Mark(metal);
        Pin(metal);
        await Frames(4);
        await AimFrom(origin, metal.GlobalPosition + Vector3.Up * 0.2f);
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        await Frames(8);
        float nearDet = c.DetectorStrength;
        float nearRumble = c.RumbleStrong;
        var readout = P.Hud.FindChild("MetalReadout", true, false) as Label;
        bool hudNear = readout != null && readout.Text.Contains("METAL DETECTOR") && nearDet > 0.55f;
        metal.GlobalPosition = origin + new Vector3(0f, 0.45f, 14f);
        await Frames(6);
        float farDet = c.DetectorStrength;
        bool detector = hudNear && nearDet > farDet + 0.25f && nearRumble > c.RumbleStrong && P.Lock.MagneticOnly;
        Input.ActionRelease(InputActions.HandLeft);
        Input.ActionRelease(InputActions.HandRight);
        await Frames(4);
        Check(detector,
            "v7.4 With nothing locked, the metal detector HUD and the rumble strength rise when the metal is closer",
            $"near={nearDet:0.00} far={farDet:0.00} rumble={nearRumble:0.00} hud={readout?.Text} lock={P.Lock.MagneticOnly}", "powers");

        var bystander = MakeDummy("VoltBystander", origin + new Vector3(4.5f, 0f, 7f), 40f);
        Pin(bystander);
        await Frames(2);
        metal.GlobalPosition = origin + new Vector3(0f, 0.45f, -6f);
        await AimFrom(origin, bystander.GlobalPosition + Vector3.Up * 0.9f);
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        await Frames(3);
        if (P.Lock.Locked) P.Lock.Release("test");
        await Tap(InputActions.LockOn);
        bool refused = !P.Lock.Locked && P.Lock.MagneticOnly;
        metal.GlobalPosition = origin + new Vector3(0f, 0.45f, 6f);
        P.AimAt(metal.GlobalPosition + Vector3.Up * 0.3f);
        await Frames(3);
        await Tap(InputActions.LockOn);
        bool lockedMetal = P.Lock.Locked && P.Lock.Target == metal && P.Lock.Target != bystander;
        if (P.Lock.Locked) P.Lock.Release("test");
        Input.ActionRelease(InputActions.HandLeft);
        Input.ActionRelease(InputActions.HandRight);
        await Frames(4);
        Check(refused && lockedMetal,
            "v7.4 While Volt's dual is held, lock-on takes a magnetic object and refuses a living target that is not magnetic",
            $"refused={refused} metal={lockedMetal} target={P.Lock.Target?.Name}", "powers");

        await AimFrom(origin, metal.GlobalPosition + Vector3.Up * 0.3f);
        await Frames(8);
        float before = metal.GlobalPosition.DistanceTo(P.GlobalPosition);
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        int pullGuard = 0;
        while (metal.GlobalPosition.DistanceTo(P.GlobalPosition) > before - 0.35f && c.CapturedCount == 0 && pullGuard++ < 200)
            await Frames(1);
        bool pulled = c.CapturedCount == 0 && metal.GlobalPosition.DistanceTo(P.GlobalPosition) < before - 0.35f;
        int grabGuard = 0;
        while (c.CapturedCount < 1 && grabGuard++ < 220) await Frames(1);
        var mark = Magnetic.Find(metal);
        bool stored = c.CapturedCount == 1 && mark != null && mark.Captured;

        var armored = MakeDummy("VoltArmored", origin + new Vector3(2.4f, 0f, 6.2f), 40f);
        Pin(armored);
        await Frames(3);
        var plateMat = new StandardMaterial3D { AlbedoColor = new Color(0.62f, 0.68f, 0.74f), Metallic = 0.9f };
        var plate = new MeshInstance3D { Name = "Plate", Mesh = new BoxMesh { Size = new Vector3(0.45f, 0.55f, 0.12f) }, Position = new Vector3(0f, 1.25f, 0.85f), MaterialOverride = plateMat };
        armored.AddChild(plate);
        Magnetic.Mark(plate, armor: true);
        armored.AttachGear(armor: true);
        int armorGuard = 0;
        while (armored.HasArmor && armorGuard++ < 260)
        {
            P.AimAt(plate.GlobalPosition);
            await Frames(1);
        }
        string plateGaze = $"{c.GazeName}/{c.GazeAge:0.00}";
        int loose = Magnetic.All.Count(m => GodotObject.IsInstanceValid(m) && !m.Captured && m.Subject != null && m.Subject.GlobalPosition.DistanceTo(P.GlobalPosition) < 12f);
        var blade = new MeshInstance3D { Name = "Blade", Mesh = new BoxMesh { Size = new Vector3(0.08f, 0.7f, 0.08f) }, Position = new Vector3(0.5f, 1.05f, 0.15f), MaterialOverride = plateMat };
        armored.AddChild(blade);
        Magnetic.Mark(blade, weapon: true);
        armored.AttachGear(armor: false);
        int bladeGuard = 0;
        while (armored.HasWeapon && bladeGuard++ < 260)
        {
            P.AimAt(blade.GlobalPosition);
            await Frames(1);
        }
        bool stripped = !armored.HasArmor && !armored.HasWeapon && c.CapturedCount == 3;
        Check(pulled && stored && stripped,
            "v7.4 Looking at metal pulls it after 1 s and stores it after 2 s. Armor and a weapon on a dummy can be stripped. Stored metal lasts 12 s unless it is fired",
            $"pulled={pulled} stored={stored} count={c.CapturedCount} armor={armored.HasArmor} weapon={armored.HasWeapon} plateGaze={plateGaze} loose={loose}", "powers");
        await Tap(InputActions.Stealth, 2);
        Input.ActionRelease(InputActions.HandLeft);
        Input.ActionRelease(InputActions.HandRight);
        await Frames(6);
        bool kept = c.CapturedCount == 3;

        var line = new TrainingDummy[3];
        for (int i = 0; i < 3; i++)
        {
            line[i] = MakeDummy("VoltLine" + i, origin + new Vector3(0f, 0f, 9f + i * 1.15f), 40f);
            Pin(line[i]);
        }
        await Frames(3);
        await AimFrom(origin, line[0].GlobalPosition + Vector3.Up * 1.1f);
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        await Frames(110);
        uint railLayer = P.CollisionLayer, railMask = P.CollisionMask;
        P.CollisionLayer = 0;
        P.CollisionMask = 0;
        P.Movement.Teleport(origin, 0f);
        await Frames(1);
        var muzzle = P.GlobalPosition + Vector3.Up * 1.2f + P.GlobalBasis.X * 0.3f;
        var railDir = Vector3.Forward;
        for (int i = 0; i < 3; i++)
        {
            line[i].Freeze = false;
            line[i].LinearVelocity = Vector3.Zero;
            line[i].GlobalPosition = muzzle + railDir * (6f + i * 1.2f);
            line[i].Freeze = true;
        }
        c.RailAim = line[0].GlobalPosition;
        c.UseRailAim = true;
        await Frames(1);
        float[] lineHp = { line[0].Health.Current, line[1].Health.Current, line[2].Health.Current };
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(Mathf.CeilToInt(Constants.CastTapWindow * 60f) + 6);
        int railPieces = c.LastRailPieces;
        int railPierce = c.LastRailPierce;
        float railDamage = c.LastRailDamage;
        float drop0 = lineHp[0] - line[0].Health.Current;
        float drop1 = lineHp[1] - line[1].Health.Current;
        float drop2 = lineHp[2] - line[2].Health.Current;
        bool rail3 = kept && c.LastComboName == "Rail gun" && railPieces == 3 && c.CapturedCount == 0 && railPierce == 3
                     && railDamage > 40f && drop0 > 30f && drop1 > 30f && drop2 > 30f;
        Input.ActionRelease(InputActions.HandRight);
        P.CollisionLayer = railLayer;
        P.CollisionMask = railMask;
        await Frames(4);
        foreach (var d in line)
        {
            if (!GodotObject.IsInstanceValid(d)) continue;
            d.GetParent()?.RemoveChild(d);
            d.QueueFree();
        }

        var one = MakeProp("VoltOne", origin + new Vector3(0f, 0.45f, 5f), 6f, MaterialKind.Metal, 0.3f);
        Magnetic.Mark(one);
        Pin(one);
        var oneTarget = MakeDummy("VoltOneTarget", origin + new Vector3(0f, 0f, 11f), 40f);
        var oneSide = MakeDummy("VoltOneSide", origin + new Vector3(4f, 0f, 11f), 40f);
        Pin(oneTarget); Pin(oneSide);
        await Frames(3);
        await AimFrom(origin, one.GlobalPosition + Vector3.Up * 0.2f);
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        int oneGuard = 0;
        while (c.CapturedCount < 1 && oneGuard++ < 260) await Frames(1);
        var oneMuzzle = P.GlobalPosition + Vector3.Up * 1.2f + P.GlobalBasis.X * 0.3f;
        oneTarget.Freeze = false;
        oneTarget.GlobalPosition = oneMuzzle + new Vector3(0f, -0.15f, 8f);
        oneTarget.Freeze = true;
        oneSide.Freeze = false;
        oneSide.GlobalPosition = oneTarget.GlobalPosition + new Vector3(4f, 0f, 0f);
        oneSide.Freeze = true;
        c.RailAim = oneTarget.GlobalPosition;
        c.UseRailAim = true;
        await Frames(1);
        float oneHp = oneTarget.Health.Current, sideHp = oneSide.Health.Current;
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(Mathf.CeilToInt(Constants.CastTapWindow * 60f) + 6);
        bool rail1 = c.LastRailPieces == 1 && c.LastRailPierce == 1 && c.CapturedCount == 0
                     && oneTarget.Health.Current < oneHp - 10f
                     && oneTarget.Health.Current > oneHp - 28f
                     && Mathf.IsEqualApprox(oneSide.Health.Current, sideHp, 0.05f)
                     && c.LastRailDamage < 30f;
        int onePieces = c.LastRailPieces;
        int onePierce = c.LastRailPierce;
        float oneDmg = c.LastRailDamage;
        float oneDrop = oneHp - oneTarget.Health.Current;
        float sideDrop = sideHp - oneSide.Health.Current;
        Input.ActionRelease(InputActions.HandRight);
        await Frames(4);
        Check(rail3 && rail1,
            "v7.4 The rail gun damage and pierce scale with 1 to 3 stored pieces",
            $"three={railPieces} pierce={railPierce} dmg={railDamage:0.0} drops={drop0:0.0}/{drop1:0.0}/{drop2:0.0} onePieces={onePieces} onePierce={onePierce} oneDmg={oneDmg:0.0} oneDrop={oneDrop:0.0} side={sideDrop:0.0}", "powers");

        await AimFrom(origin, origin + new Vector3(0f, 1.2f, 20f));
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        await Frames(110);
        float quietHp = oneTarget.Health.Current;
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(Mathf.CeilToInt(Constants.CastTapWindow * 60f) + 6);
        bool empty = c.LastComboName == "Rail gun" && c.LastRailPieces == 0 && c.LastMessage.Contains("needs metal")
                     && Mathf.IsEqualApprox(oneTarget.Health.Current, quietHp, 0.05f);
        Input.ActionRelease(InputActions.HandRight);
        await Frames(4);
        Check(empty,
            "v7.4 A rail gun with no stored metal does not fire",
            $"name={c.LastComboName} pieces={c.LastRailPieces} say={c.LastMessage}", "powers");

        P.Health.SetCurrent(P.Health.MaxHealth);
        P.Energy.DebugRefill();
        bool embodied = P.Embodied.TryActivate(P.Energy, Polarity.Electrostatic);
        float safeHp = P.Health.Current;
        int deflects = c.Deflects;
        var rock = new ThrownRock { Damage = 18f, Thrower = bystander, Velocity = Vector3.Back * 10f };
        _main.AddChild(rock);
        rock.GlobalPosition = P.GlobalPosition + Vector3.Up * 1.1f + Vector3.Forward * 1.1f;
        await Frames(6);
        bool stopped = embodied && P.Health.Current == safeHp && c.Deflects > deflects;
        float beforeMelee = P.Health.Current;
        P.TakeHit(20f, Vector3.Zero, bystander);
        float reduced = beforeMelee - P.Health.Current;
        bool melee = Mathf.Abs(reduced - 20f * Constants.VoltEmbodyMelee) < 0.15f;
        P.Embodied.Deactivate();
        await Frames(2);
        P.Health.SetCurrent(P.Health.MaxHealth);
        float openHp = P.Health.Current;
        var rock2 = new ThrownRock { Damage = 18f, Thrower = bystander, Velocity = Vector3.Forward * -10f };
        _main.AddChild(rock2);
        rock2.GlobalPosition = P.GlobalPosition + Vector3.Up * 1.1f + Vector3.Back * 1.5f;
        rock2.Velocity = (P.GlobalPosition + Vector3.Up * 1.1f - rock2.GlobalPosition).Normalized() * 14f;
        await Frames(10);
        bool landed = P.Health.Current < openHp - 5f;
        P.Health.SetCurrent(P.Health.MaxHealth);
        float fullBefore = P.Health.Current;
        P.TakeHit(20f, Vector3.Zero, bystander);
        float full = fullBefore - P.Health.Current;
        bool fullMelee = Mathf.Abs(full - 20f) < 0.15f;
        P.Health.SetCurrent(P.Health.MaxHealth);
        Check(stopped && melee && landed && fullMelee,
            "v7.4 Volt embodiment stops an incoming projectile. Melee still lands at 65% (F3 volt.embody_melee). Headless play cannot feel the controller rumble",
            $"stop={stopped} deflects={c.Deflects} melee={reduced:0.00} rock={openHp - P.Health.Current:0.0} full={full:0.00}", "powers");

        c.SetHands(Polarity.Electrostatic, Polarity.Electrostatic);
        var dualHit = MakeDummy("VoltDualHit", origin + new Vector3(0f, 0f, 8f), 40f);
        Pin(dualHit);
        await Frames(2);
        await AimFrom(origin, dualHit.GlobalPosition + Vector3.Up * 0.9f);
        await ChargeBand(0.40f);
        float both = c.LastImpactDamage;
        c.SetHands(Polarity.Luminous, Polarity.Electrostatic);
        var singleHit = MakeDummy("VoltSingleHit", origin + new Vector3(3f, 0f, 8f), 40f);
        Pin(singleHit);
        await Frames(2);
        await AimFrom(origin, singleHit.GlobalPosition + Vector3.Up * 0.9f);
        await ChargeBand(0.40f);
        float alone = c.LastImpactDamage;
        bool samePower = both > alone * 1.05f && both < alone * 1.2f;
        Check(samePower,
            "v7.4 Same power in both hands still multiplies Volt hit damage by 1.10",
            $"both={both:0.00} one={alone:0.00}", "powers");

        foreach (var d in new[] { bystander, armored, oneTarget, oneSide, dualHit, singleHit }) d.QueueFree();
        foreach (var d in line) if (GodotObject.IsInstanceValid(d)) d.QueueFree();
        if (GodotObject.IsInstanceValid(metal)) metal.QueueFree();
        if (GodotObject.IsInstanceValid(one)) one.QueueFree();
        c.AbortCast();
        ReleaseAll();
        if (P.Embodied.Active) P.Embodied.Deactivate();
        DebugSettings.UnlimitedPowers = false;
        c.ResetSets();
    }

    async Task V74CastClock()
    {
        var c = P.Caster;
        DebugSettings.UnlimitedPowers = true;
        DebugSettings.GodMode = true;
        c.AbortCast();
        ReleaseAll();
        P.Inventory.Unequip(Remiris.Inventory.EquipSlot.LeftHand);
        P.Inventory.Unequip(Remiris.Inventory.EquipSlot.RightHand);
        c.SetHands(Polarity.Thermal, Polarity.Thermal);
        await Frames(2);
        Input.ActionPress(InputActions.HandRight);
        await Frames(30);
        float halfCharge = c.ChargeFor(Hand.Right);
        float halfStar = c.SealOf(Hand.Right).StarTrace;
        bool half = !c.FlameActive && halfCharge > 0.15f && halfCharge < 0.4f
                    && Mathf.IsEqualApprox(halfStar, halfCharge, 0.05f);
        int guard = 0;
        while (!c.FlameActive && guard++ < 200) await Frames(1);
        bool together = c.FlameActive && c.ChargeFor(Hand.Right) > 0.98f && c.SealOf(Hand.Right).StarTrace > 0.98f;
        Input.ActionRelease(InputActions.HandRight);
        await Frames(4);
        c.AbortCast();
        ReleaseAll();

        async Task<bool> HeldQuiet(Polarity left, Polarity right)
        {
            c.SetHands(left, right);
            c.AbortCast();
            ReleaseAll();
            await Frames(2);
            int casts = c.CastsFired;
            Input.ActionPress(InputActions.HandLeft);
            Input.ActionPress(InputActions.HandRight);
            await Frames(150);
            bool quiet = !c.FlameActive && !c.FlameVolt && !c.FlameWater && !c.FlameCold
                         && c.CastsFired == casts
                         && c.ChargeFor(Hand.Left) > 0.55f && c.ChargeFor(Hand.Right) > 0.55f
                         && Mathf.IsEqualApprox(c.SealOf(Hand.Left).StarTrace, c.ChargeFor(Hand.Left), 0.06f)
                         && Mathf.IsEqualApprox(c.SealOf(Hand.Right).StarTrace, c.ChargeFor(Hand.Right), 0.06f);
            c.AbortCast();
            ReleaseAll();
            await Frames(3);
            return quiet;
        }

        bool pyrePair = await HeldQuiet(Polarity.Thermal, Polarity.Thermal);
        bool mixed = await HeldQuiet(Polarity.Electrostatic, Polarity.Thermal);
        bool frost = await HeldQuiet(Polarity.Kinetic, Polarity.Kinetic);
        bool aqua = await HeldQuiet(Polarity.Aqua, Polarity.Aqua);
        bool volt = await HeldQuiet(Polarity.Electrostatic, Polarity.Electrostatic);

        var aim = new Vector3(110f, 1.15f, 24f);
        var mark = new StaticBody3D { Name = "PyreAimMark" };
        mark.AddChild(new CollisionShape3D { Shape = new SphereShape3D { Radius = 0.45f } });
        _main.AddChild(mark);
        mark.GlobalPosition = aim;
        await Frames(2);
        await AimFrom(new Vector3(110f, 0.05f, 16f), aim);
        c.SetHands(Polarity.Electrostatic, Polarity.Thermal);
        P.Energy.DebugRefill();
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        int full = 0;
        while ((c.ChargeFor(Hand.Left) < 0.995f || c.ChargeFor(Hand.Right) < 0.995f) && full++ < 320)
            await Frames(1);
        bool circles = c.SealOf(Hand.Left).StarTrace > 0.99f && c.SealOf(Hand.Right).StarTrace > 0.99f && !c.FlameActive;
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(Mathf.CeilToInt(Constants.CastTapWindow * 60f) + 6);
        bool nuke = (c.LastComboName == "Mininuke" || c.LastMessage.Contains("MININUKE")) && !c.FlameActive
                    && c.LastHitPoint.DistanceTo(aim) < 1.6f;
        float aimGap = c.LastHitPoint.DistanceTo(aim);
        string mixedName = c.LastComboName;
        Input.ActionRelease(InputActions.HandRight);
        await Frames(3);
        c.AbortCast();
        ReleaseAll();

        await AimFrom(new Vector3(110f, 0.05f, 16f), aim);
        c.SetHands(Polarity.Thermal, Polarity.Thermal);
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        full = 0;
        while ((c.ChargeFor(Hand.Left) < 0.995f || c.ChargeFor(Hand.Right) < 0.995f) && full++ < 320)
            await Frames(1);
        Input.ActionRelease(InputActions.HandRight);
        await Frames(Mathf.CeilToInt(Constants.CastTapWindow * 60f) + 6);
        bool same = (c.LastComboName == "Mininuke" || c.LastMessage.Contains("MININUKE")) && !c.FlameActive
                    && c.LastHitPoint.DistanceTo(aim) < 1.6f;
        float sameGap = c.LastHitPoint.DistanceTo(aim);
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(3);
        mark.QueueFree();
        c.AbortCast();
        ReleaseAll();

        var origin = new Vector3(96f, 0.05f, -20f);
        var scrap = MakeProp("RailScrap", origin + new Vector3(1.4f, 0.4f, 1.2f), 4f, MaterialKind.Metal, 0.25f);
        Magnetic.Mark(scrap);
        scrap.Freeze = true;
        var behind = MakeDummy("RailBehind", origin + new Vector3(0f, 0f, 14f), 40f);
        behind.Freeze = true;
        await Frames(2);
        await AimFrom(origin, scrap.GlobalPosition + Vector3.Up * 0.2f);
        c.SetHands(Polarity.Electrostatic, Polarity.Electrostatic);
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        int got = 0;
        while (c.CapturedCount < 1 && got++ < 260) await Frames(1);
        var muzzle = P.GlobalPosition + Vector3.Up * 1.2f + P.GlobalBasis.X * 0.3f;
        var target = muzzle + new Vector3(0f, 0.1f, 12f);
        behind.Freeze = false;
        behind.GlobalPosition = target - Vector3.Up * 0.9f;
        behind.LinearVelocity = Vector3.Zero;
        behind.Freeze = true;
        var wall = new StaticBody3D { Name = "RailWall", Position = muzzle + new Vector3(0f, 0.4f, 6f) };
        wall.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(12f, 8f, 1f) } });
        _main.AddChild(wall);
        await Frames(3);
        var space = P.GetWorld3D().DirectSpaceState;
        using var probe = PhysicsRayQueryParameters3D.Create(muzzle, target);
        probe.Exclude = new Godot.Collections.Array<Rid> { P.GetRid() };
        var probed = space.IntersectRay(probe);
        string probeName = probed.Count > 0 && probed["collider"].AsGodotObject() is Node pn ? pn.Name.ToString() : "none";
        c.RailAim = target;
        c.UseRailAim = true;
        float behindHp = behind.Health.Current;
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(Mathf.CeilToInt(Constants.CastTapWindow * 60f) + 6);
        bool stopped = c.LastRailPieces == 1 && c.LastRailPierce == 0
                       && Mathf.IsEqualApprox(behind.Health.Current, behindHp, 0.05f)
                       && c.LastRailWall > 3f && c.LastRailWall < 14f;
        float wallAt = c.LastRailWall;
        float behindDrop = GodotObject.IsInstanceValid(behind) ? behindHp - behind.Health.Current : -1f;
        Input.ActionRelease(InputActions.HandRight);
        await Frames(2);
        c.AbortCast();
        ReleaseAll();
        DebugSettings.UnlimitedPowers = false;
        c.ResetSets();

        Check(half && together && pyrePair && mixed && frost && aqua && volt && circles && nuke && same && stopped,
            "v7.4 The charge circle matches the bar, and a thrower starts only when that circle is full. A two-hand hold of Pyre, mixed Volt/Pyre, Hoarfrost, Aqua, or Volt does not start the thrower. A full dual fires at the reticle. The rail gun stops at a wall",
            $"half={halfCharge:0.00}/{halfStar:0.00} full={together} quiet={pyrePair}/{mixed}/{frost}/{aqua}/{volt} circles={circles} mixed={mixedName} gap={aimGap:0.00} sameGap={sameGap:0.00} probe={probeName} wall={wallAt:0.00} behind={behindDrop:0.0}", "powers");
    }

    async Task V74Audit()
    {
        var c = P.Caster;
        DebugSettings.UnlimitedPowers = true;
        DebugSettings.GodMode = true;
        var room = _main.GetNode<Remiris.Debugging.TestRoom>("TestRoom");
        if (room.GetNodeOrNull("Shell") == null) room.EnsureShell();
        await Frames(2);

        bool keys = LiveTuning.Has("power.dual_damage") && LiveTuning.Has("pyre.heat_radius") && LiveTuning.Has("pyre.heat_rate")
                    && LiveTuning.Has("hoarfrost.cold_rate") && LiveTuning.Has("aqua.magnet_strength") && LiveTuning.Has("volt.arc_speed")
                    && LiveTuning.Has("volt.conduct_radius") && LiveTuning.Has("mat.metal.elec") && LiveTuning.Has("mat.metal.heat_conductivity")
                    && LiveTuning.Has("mat.stone.elec") && LiveTuning.Has("mat.timber.heat_capacity") && LiveTuning.Has("mat.wet.elec");
        bool chips = TagGroups.Of("Materials") == TagGroups.Kind.Mechanics
                     && TagGroups.InGroup(TagGroups.Kind.Mechanics, LiveTuning.Categories).Contains("Materials")
                     && TagGroups.InGroup(TagGroups.Kind.Powers, LiveTuning.Categories).Contains("Volt");
        bool ab = true;
        float dual = LiveTuning.Get("power.dual_damage");
        LiveTuning.CaptureAb(false);
        LiveTuning.Set("power.dual_damage", dual + 0.05f, "test");
        LiveTuning.CaptureAb(true);
        ab = false;
        for (int i = 0; i < 2 && !ab; i++)
        {
            LiveTuning.ToggleAb();
            ab = Mathf.IsEqualApprox(LiveTuning.Get("power.dual_damage"), dual);
        }
        LiveTuning.Set("power.dual_damage", dual, "test");
        var pink = room.GetNode<Node3D>("Shell/TestWorldPad");
        bool pinkAt = Mathf.Abs(pink.GlobalPosition.X - (-14f)) < 0.25f && Mathf.Abs(pink.GlobalPosition.Z - (-8f)) < 0.25f;
        bool park = room.GetNodeOrNull("Shell/ParkourStep") != null && room.GetNodeOrNull("Shell/ParkourWallRun") != null
                    && room.GetNodeOrNull("Shell/ParkourCrouch") != null && room.GetNodeOrNull("Shell/PracticeSingle") != null
                    && room.GetNodeOrNull("Shell/FoeA") != null && room.GetNodeOrNull("Shell/AllyA") != null;
        room.OpenPanel();
        await Frames(1);
        var manager = string.Join("|", room.Panel.FindChildren("*", "Button", true, false).OfType<Button>().Select(b => b.Text));
        bool rows = manager.Contains("Reset World") && manager.Contains("Reset Bots") && manager.Contains("Reset Player");
        room.Panel.Close();
        var f2 = new List<string>();
        void Walk(Node n)
        {
            if (n is Label lab && lab.Text == lab.Text.ToUpperInvariant() && lab.Text.Length > 3) f2.Add("S:" + lab.Text);
            if (n is Button btn) f2.Add("B:" + btn.Text);
            foreach (var child in n.GetChildren()) Walk(child);
        }
        Walk(P.DebugUi);
        int testing = f2.IndexOf("S:TESTING");
        int teleports = f2.IndexOf("S:TELEPORTS");
        int roomBtn = f2.IndexOf("B:Test room 300 m");
        bool menuOrder = testing >= 0 && teleports > testing && roomBtn == teleports + 1;
        if (P.SettingsOpen) P.ToggleSettings();
        P.ToggleSettings();
        await Frames(1);
        P.SettingsUi.ShowTab(System.Array.IndexOf(Remiris.UI.SettingsMenu.TabNames, "DEBUG"));
        await Frames(1);
        var dbg = P.SettingsUi.FindChildren("*", "Button", true, false).OfType<Button>().Where(b => b.IsVisibleInTree()).Select(b => b.Text).ToList();
        int god = dbg.IndexOf("Debug Godmode");
        int resetP = dbg.IndexOf("Reset player");
        int tune = dbg.IndexOf("Open Tuning");
        int roomTp = dbg.IndexOf("Test room 300 m");
        int refill = dbg.IndexOf("Refill");
        bool debugOrder = god >= 0 && god < resetP && resetP < refill && refill < tune && tune < roomTp;
        if (P.SettingsOpen) P.ToggleSettings();
        await Frames(1);
        P.GetViewport().GuiReleaseFocus();
        Input.ActionPress(InputActions.Manager);
        await Frames(2);
        Input.ActionRelease(InputActions.Manager);
        bool selectOpens = Remiris.Debugging.TestRoomPanel.IsOpen;
        if (selectOpens) room.Panel.Close();
        P.ToggleSettings();
        await Frames(1);
        Input.ActionPress(InputActions.Manager);
        await Frames(2);
        Input.ActionRelease(InputActions.Manager);
        bool selectBlocked = P.SettingsOpen && !Remiris.Debugging.TestRoomPanel.IsOpen;
        if (P.SettingsOpen) P.ToggleSettings();
        var downed = YardActor.Spawn(_main, YardActor.Kind.Careful, new Vector3(8f, 0.05f, 8f), P);
        downed.GetNode<HealthComponent>("HealthComponent").Damage(500f, P);
        await Frames(20);
        bool stays = downed.GetNode<HealthComponent>("HealthComponent").IsDead;
        room.ResetBots();
        await Frames(2);
        bool stood = !downed.GetNode<HealthComponent>("HealthComponent").IsDead;
        YardActor.ClearAll();
        Check(keys && chips && ab && pinkAt && park && rows && menuOrder && debugOrder && selectOpens && selectBlocked && stays && stood,
            "v7.4 F3 has the v7.4 power and material rows, including electrical conductivity, under Mechanics. The test room marker pad is at (-14, -8) and the parkour and practice dummies are present. The manager, F2, and the Settings Debug tab keep testing before teleports. Select opens the manager in the test room and does nothing while Settings is open. A downed roster bot stays down until reset",
            $"keys={keys} chips={chips} ab={ab} pink={pink.GlobalPosition} park={park} rows={rows} f2={testing}/{teleports}/{roomBtn} debug={string.Join(",", dbg)} select={selectOpens}/{selectBlocked} down={stays}/{stood}", "powers");

        c.AbortCast();
        ReleaseAll();
        c.SetHands(Polarity.Kinetic, Polarity.Aqua);
        var pullAlly = MakeDummy("PullAlly", P.GlobalPosition + new Vector3(0f, 0f, 4.2f), 80f);
        pullAlly.AddToGroup("ally");
        pullAlly.Freeze = true;
        var allyAt = pullAlly.GlobalPosition;
        float startGap = new Vector3(P.GlobalPosition.X - allyAt.X, 0f, P.GlobalPosition.Z - allyAt.Z).Length();
        await Frames(2);
        Input.ActionPress(InputActions.HandRight);
        await Frames(8);
        P.AimAt(pullAlly.GlobalPosition + Vector3.Up);
        await Frames(2);
        P.Lock.Release("audit");
        bool locked = P.Lock.Acquire() && P.Lock.Target == pullAlly;
        var startPos = P.GlobalPosition;
        startGap = new Vector3(startPos.X - allyAt.X, 0f, startPos.Z - allyAt.Z).Length();
        await Frames(20);
        float endGap = new Vector3(P.GlobalPosition.X - allyAt.X, 0f, P.GlobalPosition.Z - allyAt.Z).Length();
        float allyShift = pullAlly.GlobalPosition.DistanceTo(allyAt);
        bool pulled = locked && P.Lock.Target == pullAlly && Mathf.Abs(endGap - startGap) < 0.15f && allyShift < 0.2f && c.LastHealTarget == pullAlly;
        Input.ActionRelease(InputActions.HandRight);
        c.AbortCast();
        ReleaseAll();
        Check(pulled,
            "Playtest 12/10: holding Aqua on a locked ally in front heals them without moving the player or the ally (no magnet)",
            $"gap {startGap:0.00}->{endGap:0.00} ally={allyShift:0.00} pull={c.AquaPull:0.00} lock={P.Lock.Target == pullAlly}", "powers");

        var spot = new Vector3(124f, 0.4f, -36f);
        var metal = MakeProp("CondMetal", spot, 8f, MaterialKind.Metal, 0.35f);
        metal.Freeze = true;
        var byMetal = MakeDummy("CondByMetal", spot + new Vector3(1.15f, -0.3f, 0f), 80f);
        byMetal.Freeze = true;
        var stone = MakeProp("CondStone", spot + new Vector3(0f, 0f, 8f), 8f, MaterialKind.Stone, 0.35f);
        stone.Freeze = true;
        var byStone = MakeDummy("CondByStone", stone.GlobalPosition + new Vector3(1.15f, -0.3f, 0f), 80f);
        byStone.Freeze = true;
        await Frames(2);
        float metalHp = byMetal.Health.Current;
        float stoneHp = byStone.Health.Current;
        var arc = new PyreShot { Volt = true, Charge = 1f, Bar = 0.4f, Point = metal.GlobalPosition, OwnerBody = P, Source = c };
        c.DeliverArc(arc, metal, Vector3.Up);
        bool metalPass = c.LastConducted >= 1 && byMetal.Health.Current < metalHp - 1f && Mathf.IsEqualApprox(byStone.Health.Current, stoneHp, 0.05f);
        float afterStone = byStone.Health.Current;
        StatusHost.FindOn(stone).SetTimed(StatusIds.Wet, 1, 8f);
        var wetArc = new PyreShot { Volt = true, Charge = 1f, Bar = 0.4f, Point = stone.GlobalPosition, OwnerBody = P, Source = c };
        c.DeliverArc(wetArc, stone, Vector3.Up);
        bool wetPass = c.LastConducted >= 1 && byStone.Health.Current < afterStone - 0.5f;
        StatusHost.FindOn(stone).Remove(StatusIds.Wet);
        float dryHp = byStone.Health.Current;
        var dryArc = new PyreShot { Volt = true, Charge = 1f, Bar = 0.4f, Point = stone.GlobalPosition, OwnerBody = P, Source = c };
        c.DeliverArc(dryArc, stone, Vector3.Up);
        bool stoneQuiet = c.LastConducted == 0 && Mathf.IsEqualApprox(byStone.Health.Current, dryHp, 0.05f);
        Check(metalPass && stoneQuiet && wetPass,
            "v7.4 Volt conducts through metal and through a wet material, and does not conduct through dry stone",
            $"metal={metalPass} drop={metalHp - byMetal.Health.Current:0.00} stone={stoneQuiet} wet={wetPass} wetDrop={afterStone - byStone.Health.Current:0.00} cond={c.LastConducted}", "powers");

        c.AbortCast();
        ReleaseAll();
        DebugSettings.UnlimitedPowers = false;
        c.ResetSets();
    }

    async Task V74ResetCasts()
    {
        var room = _main.GetNode<Remiris.Debugging.TestRoom>("TestRoom");
        if (room.GetNodeOrNull("Shell") == null) room.EnsureShell();
        var nuke = MiniNuke.Spawn(_main, P.GlobalPosition + new Vector3(2f, 1f, 4f), 6f, P);
        var dome = AquaDome.Spawn(_main, P.GlobalPosition + new Vector3(0f, 1f, 3f), 5f, 1f, P);
        var shot = new PyreShot { VisualOnly = true, Velocity = Vector3.Forward * 8f, TopLevel = true, OwnerBody = P };
        _main.AddChild(shot);
        shot.GlobalPosition = P.GlobalPosition + Vector3.Up;
        await Frames(2);
        bool live = MiniNuke.All.Contains(nuke) && AquaDome.All.Contains(dome) && shot.IsInGroup("remiris_cast");
        room.ResetWorld();
        await Frames(3);
        int left = 0;
        foreach (var n in GetTree().GetNodesInGroup("remiris_cast")) left++;
        bool cleared = live && MiniNuke.All.Count == 0 && AquaDome.All.Count == 0 && left == 0;
        var again = MiniNuke.Spawn(_main, P.GlobalPosition + Vector3.Up * 1.2f, 4f, P);
        await Frames(1);
        room.ResetPlayer();
        await Frames(3);
        bool player = MiniNuke.All.Count == 0 && !MiniNuke.All.Contains(again);
        Check(cleared && player,
            "v7.4 Reset world and reset player remove a live mininuke, dome, and projectile. They do not stay in the room",
            $"live={live} nukes={MiniNuke.All.Count} domes={AquaDome.All.Count} shots={left} player={player}", "hud");
    }

    async Task V74Jumps()
    {
        bool rows = LiveTuning.Has("jump.buffer_time") && LiveTuning.Has("jump.fall_gravity_mult")
            && LiveTuning.Has("jump.fall_speed_cap") && LiveTuning.Has("jump.kid_height")
            && LiveTuning.Has("jump.double_enabled") && LiveTuning.Has("jump.double_kid_enabled")
            && Mathf.IsEqualApprox(LiveTuning.DefaultOf("jump.double_kid_enabled"), 0f)
            && LiveTuning.Has("jump.double_count")
            && LiveTuning.Has("jump.double_velocity_mult")
            && Mathf.IsEqualApprox(LiveTuning.DefaultOf("jump.buffer_time"), 0.1f)
            && Mathf.IsEqualApprox(LiveTuning.DefaultOf("jump.fall_gravity_mult"), 1.5f)
            && Mathf.IsEqualApprox(LiveTuning.DefaultOf("jump.fall_speed_cap"), 25f)
            && Mathf.IsEqualApprox(LiveTuning.DefaultOf("jump.kid_height"), 1.2f)
            && Mathf.IsEqualApprox(LiveTuning.DefaultOf("jump.double_count"), 1f)
            && Mathf.IsEqualApprox(LiveTuning.DefaultOf("jump.double_velocity_mult"), 0.85f)
            && Mathf.IsEqualApprox(Constants.CoyoteTime, 0.12f);
        Check(rows, "v7.4 Jump rows are on F3, and coyote time stays 0.12 s",
            $"buffer={LiveTuning.JumpBufferTime:0.00} fall={LiveTuning.JumpFallGravityMult:0.00} cap={LiveTuning.JumpFallSpeedCap:0.0} kid={LiveTuning.KidJumpHeight:0.00} double={LiveTuning.JumpDoubleCount} x{LiveTuning.JumpDoubleVelocityMult:0.00}", "input");

        await Place(new Vector3(20f, 0.05f, 40f), 0f, 15);
        float adultBase = P.GlobalPosition.Y;
        float tap = adultBase;
        Input.ActionPress(InputActions.Jump);
        for (int i = 0; i < 80; i++) { await Frame(); tap = Mathf.Max(tap, P.GlobalPosition.Y); if (i == 2) Input.ActionRelease(InputActions.Jump); }
        await Frames(8);
        float held = adultBase;
        Input.ActionPress(InputActions.Jump);
        for (int i = 0; i < 80; i++) { await Frame(); held = Mathf.Max(held, P.GlobalPosition.Y); }
        Input.ActionRelease(InputActions.Jump);
        await Frames(10);
        float tapRise = tap - adultBase, holdRise = held - adultBase;
        float expectTap = Constants.JumpSpeed * Constants.JumpSpeed / (2f * Constants.Gravity);
        Check(Near(tapRise, expectTap, 0.2f) && holdRise > tapRise + 0.4f,
            "v7.4 Adult jump is unchanged: a tap stays near 2.29 m and holding still goes higher",
            $"tap={tapRise:0.00} hold={holdRise:0.00}", "input");

        int doubles = P.Movement.DoubleJumps;
        int jumps = P.Movement.JumpCount;
        int logAt = Remiris.Debugging.Dbg.Logged.Count;
        await Place(new Vector3(24f, 0.05f, 40f), 0f, 12);
        Input.ActionPress(InputActions.Jump);
        await Frames(3);
        Input.ActionRelease(InputActions.Jump);
        bool second = false;
        float secondAt = 0f, secondPeak = 0f;
        for (int i = 0; i < 90; i++)
        {
            if (!second && !P.IsOnFloor() && P.Velocity.Y < -0.5f)
            {
                secondAt = P.GlobalPosition.Y;
                Input.ActionPress(InputActions.Jump);
                second = true;
            }
            else if (second) Input.ActionRelease(InputActions.Jump);
            await Frame();
            if (second) secondPeak = Mathf.Max(secondPeak, P.GlobalPosition.Y);
            if (second && P.IsOnFloor() && i > 8) break;
        }
        Input.ActionRelease(InputActions.Jump);
        await Frames(8);
        bool sawDouble = Remiris.Debugging.Dbg.Logged.Skip(logAt).Any(e => e.key == "jump.double");
        bool sawLand = Remiris.Debugging.Dbg.Logged.Skip(logAt).Any(e => e.key == "jump.land");
        bool oneExtra = P.Movement.DoubleJumps == doubles + 1 && P.Movement.JumpCount >= jumps + 2
            && secondPeak > secondAt + 0.6f && P.IsOnFloor() && P.Movement.AirJumpsLeft == 1 && sawDouble && sawLand;
        Check(oneExtra, "v7.4 One extra mid-air jump, then it resets on landing",
            $"doubles+{P.Movement.DoubleJumps - doubles} jumps+{P.Movement.JumpCount - jumps} rise={secondPeak - secondAt:0.00} left={P.Movement.AirJumpsLeft} log={sawDouble}/{sawLand}", "input");

        LiveTuning.Set("jump.double_enabled", 0f, "test");
        int buffered = P.Movement.BufferedJumps;
        logAt = Remiris.Debugging.Dbg.Logged.Count;
        P.Movement.Teleport(new Vector3(28f, 2.4f, 40f), 0f);
        bool armed = false, fired = false;
        float pressY = 0f, after = 0f;
        int airFrames = 0;
        for (int i = 0; i < 180; i++)
        {
            if (!P.IsOnFloor()) airFrames++;
            if (!armed && airFrames > 12 && !P.IsOnFloor() && P.GlobalPosition.Y < 0.5f && P.Velocity.Y < -2f)
            {
                pressY = P.GlobalPosition.Y;
                Input.ActionPress(InputActions.Jump);
                armed = true;
            }
            else if (armed) Input.ActionRelease(InputActions.Jump);
            await Frame();
            if (armed) after = Mathf.Max(after, P.GlobalPosition.Y);
            if (P.Movement.BufferedJumps > buffered) fired = true;
            if (fired && P.IsOnFloor() && after > pressY + 0.35f) break;
        }
        Input.ActionRelease(InputActions.Jump);
        bool sawBuffered = Remiris.Debugging.Dbg.Logged.Skip(logAt).Any(e => e.key == "jump.buffered");
        bool sawPress = Remiris.Debugging.Dbg.Logged.Skip(logAt).Any(e => e.key == "jump.press");
        LiveTuning.Reset("jump.double_enabled", "test", persistUser: false);
        Check(armed && P.Movement.BufferedJumps == buffered + 1 && after > pressY + 0.35f && sawBuffered && sawPress,
            "v7.4 A jump press in the last 0.1 s before landing fires on landing",
            $"armed={armed} y={pressY:0.00}->{after:0.00} buffered+{P.Movement.BufferedJumps - buffered} press={sawPress} event={sawBuffered}", "input");

        var lip = MakeBox(new Vector3(34f, 2.8f, 40f), new Vector3(5f, 0.4f, 5f));
        await Place(new Vector3(34f, 3.1f, 38.15f), 0f, 15);
        int coyotes = P.Movement.CoyoteJumps;
        Input.ActionPress(InputActions.MoveForward);
        bool off = false;
        float offY = P.GlobalPosition.Y;
        for (int i = 0; i < 40; i++)
        {
            await Frame();
            if (!P.IsOnFloor()) { off = true; offY = P.GlobalPosition.Y; break; }
        }
        await Frames(3);
        Input.ActionPress(InputActions.Jump);
        await Frames(8);
        Input.ActionRelease(InputActions.Jump);
        Input.ActionRelease(InputActions.MoveForward);
        bool coyote = off && P.Movement.CoyoteJumps == coyotes + 1 && P.GlobalPosition.Y > offY + 0.4f;
        Check(coyote, "v7.4 Coyote time still allows a jump just after leaving a ledge",
            $"off={off} coyote+{P.Movement.CoyoteJumps - coyotes} y={offY:0.00}->{P.GlobalPosition.Y:0.00}", "input");
        lip.QueueFree();

        P.Movement.Teleport(new Vector3(20f, 36f, 48f), 0f);
        float minFall = 0f;
        bool capped = false;
        for (int i = 0; i < 200 && P.GlobalPosition.Y > 2f; i++)
        {
            await Frame();
            if (P.Velocity.Y < minFall) minFall = P.Velocity.Y;
            if (P.Velocity.Y <= -24.5f) capped = true;
        }
        Check(capped && minFall >= -25.4f,
            "v7.4 A long fall speeds up, then holds at the 25 m/s cap",
            $"slowest={minFall:0.00} capped={capped}", "input");

        if (P.ChildMode) P.SetChildMode(false);
        P.SetChildMode(true);
        int kidDoubles = P.Movement.DoubleJumps;
        await Place(new Vector3(40f, 0.05f, 40f), 0f, 15);
        float kidBase = P.GlobalPosition.Y, kidPeak = kidBase;
        Input.ActionPress(InputActions.Jump);
        for (int i = 0; i < 70; i++)
        {
            await Frame();
            kidPeak = Mathf.Max(kidPeak, P.GlobalPosition.Y);
            if (i == 18) { Input.ActionRelease(InputActions.Jump); }
            if (i == 22) Input.ActionPress(InputActions.Jump);
        }
        Input.ActionRelease(InputActions.Jump);
        await Frames(20);
        float kidRise = kidPeak - kidBase;
        var crate = MakeBox(new Vector3(40f, 0.65f, 36.2f), new Vector3(3f, 1.3f, 1.4f));
        await Place(new Vector3(40f, 0.05f, 38.4f), 0f, 12);
        Input.ActionPress(InputActions.MoveForward);
        Input.ActionPress(InputActions.Jump);
        float cratePeak = P.GlobalPosition.Y;
        for (int i = 0; i < 110; i++)
        {
            if (i == 20) { Input.ActionRelease(InputActions.Jump); }
            if (i == 24) Input.ActionPress(InputActions.Jump);
            await Frame();
            cratePeak = Mathf.Max(cratePeak, P.GlobalPosition.Y);
        }
        Input.ActionRelease(InputActions.Jump);
        Input.ActionRelease(InputActions.MoveForward);
        await Frames(15);
        bool underCap = kidRise <= 1.22f && kidRise > 0.8f;
        bool blocked = cratePeak < 1.25f && P.GlobalPosition.Y < 1.05f;
        bool kidNoDouble = P.Movement.DoubleJumps == kidDoubles && P.Movement.AirJumpsLeft == 0;
        Check(underCap && blocked && kidNoDouble,
            "v7.4 The kid has no extra jump, stays at or under 1.2 m, and does not clear a 1.3 m box",
            $"rise={kidRise:0.00} cratePeak={cratePeak:0.00} endY={P.GlobalPosition.Y:0.00} doubles+{P.Movement.DoubleJumps - kidDoubles} air={P.Movement.AirJumpsLeft}", "input");
        crate.QueueFree();
        P.SetChildMode(false);
        await Frames(5);

        await Place(new Vector3(44f, 0.05f, 46f), 0f, 10);
        var shadow = P.GetNodeOrNull<Remiris.Movement.LandingShadow>("LandingShadow");
        if (shadow == null)
        {
            Check(false, "v7.4 The landing blob sits under the body and shrinks as the jump rises", "missing", "input");
        }
        else
        {
            await Frames(3);
            float groundSize = shadow.BlobSize, groundStrength = shadow.Strength;
            bool onFeet = shadow.OnGround && shadow.GroundDistance < 0.4f && groundStrength > 0.4f;
            Input.ActionPress(InputActions.Jump);
            await Frames(2);
            Input.ActionRelease(InputActions.Jump);
            float airSize = groundSize, airStrength = groundStrength, airDrop = 0f;
            for (int i = 0; i < 50; i++)
            {
                await Frame();
                if (shadow.GroundDistance > airDrop) { airDrop = shadow.GroundDistance; airSize = shadow.BlobSize; airStrength = shadow.Strength; }
            }
            Input.ActionRelease(InputActions.Jump);
            Check(onFeet && airDrop > 1.4f && airSize < groundSize - 0.08f && airStrength < groundStrength && shadow.OnGround,
                "v7.4 The landing blob sits under the body and shrinks as the jump rises",
                $"ground={groundSize:0.00}/{groundStrength:0.00} air={airSize:0.00}/{airStrength:0.00} drop={airDrop:0.00}", "input");
        }
    }

    static float DistToSeg(Vector3 p, Vector3 a, Vector3 b)
    {
        var ab = b - a;
        float t = Mathf.Clamp((p - a).Dot(ab) / Mathf.Max(ab.LengthSquared(), 1e-4f), 0f, 1f);
        return p.DistanceTo(a + ab * t);
    }

    async Task<bool> HoldBeam(Polarity left, Polarity right, bool useLeft, TrainingDummy dummy, Vector3 aim)
    {
        var c = P.Caster;
        c.AbortCast();
        ReleaseAll();
        await Frames(3);
        c.SetHands(left, right);
        await AimFrom(new Vector3(aim.X, 0.05f, aim.Z + 8f), aim);
        var hand = useLeft ? Hand.Left : Hand.Right;
        Input.ActionPress(useLeft ? InputActions.HandLeft : InputActions.HandRight);
        int guard = 0;
        while (!c.FlameActive && guard++ < 280) await Frames(1);
        P.Movement.Teleport(new Vector3(aim.X, 0.05f, aim.Z + 8f), 0f);
        P.AimAt(aim);
        await Frames(20);
        var chest = dummy.GlobalPosition + Vector3.Up * 1.05f;
        float gap = DistToSeg(chest, c.BeamFrom, c.BeamTo);
        var circle = c.CircleCenter(hand);
        float fromCircle = c.BeamFrom.DistanceTo(circle);
        bool side = useLeft ? c.BeamFrom.X < P.GlobalPosition.X - 0.35f : c.BeamFrom.X > P.GlobalPosition.X + 0.35f;
        var beam = _main.GetNodeOrNull<MeshInstance3D>("FlameBeam");
        bool thin = beam != null && beam.Visible && beam.Scale.X < 0.35f && beam.Scale.Y < 0.35f && beam.Scale.Z > 1.5f;
        bool ok = c.FlameActive && gap < 1.1f && fromCircle < 0.55f && side && thin;
        Input.ActionRelease(useLeft ? InputActions.HandLeft : InputActions.HandRight);
        await Frames(3);
        c.AbortCast();
        ReleaseAll();
        return ok;
    }

    async Task V74BeamFixes()
    {
        var c = P.Caster;
        DebugSettings.UnlimitedPowers = true;
        DebugSettings.GodMode = true;
        var aim = new Vector3(80f, 1.15f, 12f);
        var dummy = MakeDummy("BeamDummy", new Vector3(80f, 0f, 12f), 400f);
        dummy.Freeze = true;
        await Frames(2);

        float hp0 = dummy.Health.Current;
        bool pyre = await HoldBeam(Polarity.Thermal, Polarity.Aqua, true, dummy, aim);
        bool pyreHit = dummy.Health.Current < hp0 - 1f;
        float hp1 = dummy.Health.Current;
        bool volt = await HoldBeam(Polarity.Luminous, Polarity.Electrostatic, false, dummy, aim);
        bool voltHit = dummy.Health.Current < hp1 - 1f;
        bool aqua = await HoldBeam(Polarity.Thermal, Polarity.Aqua, false, dummy, aim);
        bool frost = await HoldBeam(Polarity.Kinetic, Polarity.Thermal, true, dummy, aim);
        Check(pyre && pyreHit && volt && voltHit && aqua && frost,
            "v7.4 A charged beam runs from that hand's circle to the aim point, on either hand",
            $"pyre={pyre}/{pyreHit} volt={volt}/{voltHit} aqua={aqua} frost={frost}", "powers");

        await AimFrom(new Vector3(80f, 0.05f, 20f), aim);
        c.SetHands(Polarity.Thermal, Polarity.Gravitational);
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        int full = 0;
        while ((c.ChargeFor(Hand.Left) < 0.99f || c.ChargeFor(Hand.Right) < 0.99f) && full++ < 320)
            await Frames(1);
        Input.ActionRelease(InputActions.HandRight);
        await Frames(Mathf.CeilToInt(Constants.CastTapWindow * 60f) + 6);
        bool leftOrigin = c.LastHand == Hand.Left && c.LastCastFrom.X < P.GlobalPosition.X - 0.35f
                          && (c.LastComboName == "Mininuke" || c.LastMessage.Contains("MININUKE"));
        int casts = c.CastsFired;
        await Frames(36);
        bool stayed = c.ChargeFor(Hand.Left) < 0.08f && c.CastsFired == casts && !c.FlameActive;
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(4);
        Input.ActionPress(InputActions.HandLeft);
        await Frames(24);
        bool again = c.ChargeFor(Hand.Left) > 0.12f;
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(3);
        c.AbortCast();
        ReleaseAll();

        await AimFrom(new Vector3(80f, 0.05f, 20f), aim);
        c.SetHands(Polarity.Gravitational, Polarity.Thermal);
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        full = 0;
        while ((c.ChargeFor(Hand.Left) < 0.99f || c.ChargeFor(Hand.Right) < 0.99f) && full++ < 320)
            await Frames(1);
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(Mathf.CeilToInt(Constants.CastTapWindow * 60f) + 6);
        bool rightOrigin = c.LastHand == Hand.Right && c.LastCastFrom.X > P.GlobalPosition.X + 0.35f
                           && (c.LastComboName == "Mininuke" || c.LastMessage.Contains("MININUKE"));
        Input.ActionRelease(InputActions.HandRight);
        await Frames(3);
        c.AbortCast();
        ReleaseAll();
        dummy.QueueFree();
        DebugSettings.UnlimitedPowers = false;
        Check(leftOrigin && rightOrigin,
            "v7.4 A dual heavy starts at the circle of the hand that fired it, and the other hand mirrors it",
            $"left={c.LastCastFrom} rightHand={rightOrigin} leftHand={leftOrigin}", "powers");
        Check(stayed && again,
            "v7.4 After a dual heavy, holding the trigger does not start another charge until it is released and pressed again",
            $"quiet={stayed} restart={again}", "powers");
    }
}
