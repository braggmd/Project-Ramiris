using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Combat;
using Remiris.Core;
using Remiris.Field;
using Remiris.Items;
using Remiris.Player;
using Remiris.Shared;

namespace Remiris.Tests;

public partial class CoreLoopTest
{
    async Task V74Melee()
    {
        var c = P.Caster;
        var inv = P.Inventory;
        StanceMode.ArmCombat();
        inv.LoadDefault();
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
        bool two = hadWeapon && inv.TwoHandedEquipped && P.Combat.Grip == Grip.Tight && !P.Hud.Picker.IsOpen && c.SelectedFor(Hand.Left) == left0;
        await JoyButton(Godot.JoyButton.DpadDown, false);
        await Frames(2);
        bool held = inv.TwoHandedEquipped && !P.Hud.Picker.IsOpen && !P.IsBlocking;
        await JoyButton(Godot.JoyButton.LeftShoulder, false);
        await Frames(3);
        bool released = inv.TwoHandedEquipped && !P.Hud.Picker.IsOpen;

        await JoyButton(Godot.JoyButton.DpadDown, true);
        await Frames(2);
        Input.ParseInputEvent(new InputEventJoypadButton { ButtonIndex = Godot.JoyButton.LeftShoulder, Pressed = true, Device = 0 });
        Input.ParseInputEvent(new InputEventJoypadButton { ButtonIndex = Godot.JoyButton.RightShoulder, Pressed = true, Device = 0 });
        await Frames(3);
        bool ambiguous = inv.TwoHandedEquipped && !P.DebugMenuOpen && !P.TuningOpen;
        await JoyButton(Godot.JoyButton.LeftShoulder, false);
        await JoyButton(Godot.JoyButton.RightShoulder, false);
        await JoyButton(Godot.JoyButton.DpadDown, false);
        await Frames(2);

        await JoyButton(Godot.JoyButton.LeftShoulder, true);
        await Frames(2);
        bool wheel = P.Hud.Picker.IsOpen;
        await JoyButton(Godot.JoyButton.DpadDown, true);
        await Frames(3);
        bool closed = wheel && !P.Hud.Picker.IsOpen && inv.TwoHandedEquipped && c.SelectedFor(Hand.Right) == c.SelectedFor(Hand.Right);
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
            "v7.4 Down alone is inert. Down then one shoulder two-hands and does not open the wheel. Both shoulders and an already-held shoulder do not toggle. Down plus Square reloads. Square alone still reloads. D-pad up bandages once at the end and a menu cancels it. Normal sheathes a swing and Combat allows it",
            $"alone={alone} bad={invalid} two={two} held={held} rel={released} both={ambiguous} wheel={closed} reload={reloaded}/{squareStill} msg={squareMsg} heal={noHeal}/{waiting}/{applied}/{cancelled} sheath={sheathed}/{armed}", "input");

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
}
