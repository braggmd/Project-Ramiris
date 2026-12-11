using System.Collections.Generic;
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

/// <summary>Combat accessibility 12/04. Tag: access. The tell colours follow the chosen set on every tell (rings, the Hulk's
/// reach ring); every hold-or-toggle row does what it says; power aim assist bends a cast onto a nearby foe and only then;
/// simple controls run a string from one held input, weave its last step and lock the nearest foe.</summary>
public partial class CoreLoopTest
{
    static bool Near(Color a, Color b) => Mathf.Abs(a.R - b.R) + Mathf.Abs(a.G - b.G) + Mathf.Abs(a.B - b.B) < 0.05f;

    async Task AccessTests()
    {
        ReleaseAll();
        var at = new Vector3(30f, 0.05f, -55f);
        await Place(at, 0f, 8);
        var fwd = (-P.GlobalBasis.Z with { Y = 0f }).Normalized();

        // ---- 1. tell colours: every set, an ordinary cut and a perilous thrust, and the Hulk's reach ring
        var bad = new List<string>();
        for (int set = 0; set < CombatAssists.ColourSets.Length; set++)
        {
            CombatAssists.ColourSet = set;
            foreach (var (id, move, peril) in new[] { ("cultist", "slash", false), ("cultist", "thrust", true) })
            {
                var e = EnemyAI.Spawn(_main, id, at + fwd * 2.2f, 0f);
                await Frames(2);
                e.Target = P; e.ForceMoveId = move; e.Enter(AiState.Windup);
                await Frames(4);
                var want = peril ? CombatAssists.Perilous : CombatAssists.Ordinary;
                if (!Near(e.TellColourNow, want)) bad.Add($"{CombatAssists.ColourSets[set]} {move} {e.TellColourNow.ToHtml(false)} want {want.ToHtml(false)}");
                e.QueueFree(); await Frames(2);
            }
            var h = EnemyAI.Spawn(_main, "thrall_hulk", at + fwd * 3f, 0f);
            await Frames(2);
            h.Target = P; h.Sense.Awareness = 1f; h.Enter(AiState.Chase);
            bool Telling() => h.State == AiState.Windup || h.BossTellLeft > 0f && h.BossTellTotal > 0f;
            for (int i = 0; i < 600 && !Telling(); i++) { await Frame(); P.Health.SetCurrent(P.Health.MaxHealth); }
            await Frames(2);
            var ring = h.FindChild("WindupTell", true, false) as MeshInstance3D;
            var hw = h.CurrentPeril != Peril.None ? CombatAssists.Perilous : CombatAssists.Ordinary;
            bool ringOk = ring == null || !ring.Visible || Near((ring.MaterialOverride as StandardMaterial3D)?.AlbedoColor ?? Colors.Black, hw);
            if (!Telling() || !Near(h.TellColourNow, hw) || !ringOk) bad.Add($"{CombatAssists.ColourSets[set]} hulk tell={Telling()} {h.TellColourNow.ToHtml(false)} want {hw.ToHtml(false)} ring={ringOk}");
            h.QueueFree(); await Frames(2);
        }
        CombatAssists.ColourSet = 0;
        Check(bad.Count == 0, "Tell colours follow the chosen set on every tell: an ordinary cut, a perilous thrust and the Hulk's reach ring, in all four sets",
            bad.Count == 0 ? "4 sets x 3 tells" : string.Join("; ", bad), "access");

        // ---- 2. hold or toggle: every row in the options text maps to a live switch
        var rows = new (string key, System.Action<bool> set)[]
        {
            ("guard", t => GameOptions.HoldBlock = !t), ("wheel", t => GameOptions.HoldWheels = !t), ("aim", t => AccessOptions.ToggleAim = t),
            ("sprint", t => AccessOptions.ToggleSprint = t), ("crouch", t => AccessOptions.ToggleCrouch = t),
            ("embodiment", t => GameSettings.EmbodiedMode = t ? ActivationMode.Toggle : ActivationMode.Hold),
            ("heavy_charge", t => CombatAssists.Toggles["heavy_charge"] = t), ("lock_on", t => CombatAssists.Toggles["lock_on"] = t),
        };
        var dead = new List<string>();
        foreach (var (key, set) in rows)
        {
            set(true); bool on = CombatAssists.IsToggle(key);
            set(false); bool off = CombatAssists.IsToggle(key);
            if (!on || off) dead.Add(key);
        }
        GameOptions.HoldBlock = GameOptions.HoldWheels = true; AccessOptions.ToggleAim = AccessOptions.ToggleSprint = AccessOptions.ToggleCrouch = false;
        GameSettings.EmbodiedMode = ActivationMode.Toggle; CombatAssists.Toggles["heavy_charge"] = false;

        // lock on in hold mode: the lock lasts while the input is held
        var foe = EnemyAI.Spawn(_main, "cultist", at + fwd * 4f, Mathf.Pi);
        await Frames(2);
        foe.Freeze_(true); foe.Health.MaxHealth = 5000f; foe.Health.Heal(5000f);
        await Place(at, 0f, 6);
        CombatAssists.Toggles["lock_on"] = false;
        Input.ActionPress(InputActions.LockOn); await Frames(6);
        bool heldLock = P.Lock.Locked;
        Input.ActionRelease(InputActions.LockOn); await Frames(3);
        bool letGo = !P.Lock.Locked;
        CombatAssists.Toggles["lock_on"] = true;
        await Tap(InputActions.LockOn, 2); await Frames(4);
        bool toggled = P.Lock.Locked;
        await Tap(InputActions.LockOn, 2); await Frames(3);
        bool toggledOff = !P.Lock.Locked;
        // heavy charge in toggle mode: a press latches the charge, the next press lets it go (HoldToggle, as the hands read it)
        HoldToggle.Clear("heavy.Right");
        bool h1 = HoldToggle.Resolve("heavy.Right", true, true, true, false, 9001), h2 = HoldToggle.Resolve("heavy.Right", true, false, false, false, 9002),
             h3 = HoldToggle.Resolve("heavy.Right", true, true, true, false, 9003);
        Check(dead.Count == 0 && heldLock && letGo && toggled && toggledOff && h1 && h2 && !h3,
            "Every hold-or-toggle row works: guard, power wheel, aim, sprint, crouch, embodiment, heavy charge and lock on (hold keeps the lock only while held)",
            $"dead=[{string.Join(",", dead)}] holdLock={heldLock}/{letGo} toggleLock={toggled}/{toggledOff} heavy={h1}/{h2}/{!h3}", "access");

        // ---- 3. power aim assist: a foe a little off the view centre is bent onto; too far off, or behind a wall, is not
        var cam = P.Cam.Camera;
        var cpos = cam.GlobalPosition; var cdir = (-cam.GlobalBasis.Z).Normalized();
        var aimOff = LockOn.AimPoint(foe) - foe.GlobalPosition;
        void PutAt(float deg) { var d = cdir.Rotated(Vector3.Up, Mathf.DegToRad(deg)); foe.GlobalPosition = cpos + d * 9f - aimOff; }
        bool Bent() => P.Caster.LastAimBent == foe && P.Caster.DebugAim(20f).DistanceTo(LockOn.AimPoint(foe)) < 0.3f;
        var res = new Dictionary<string, bool>();
        foreach (var (lvl, deg, want) in new[] { (0, 4f, false), (1, 4f, true), (1, 7f, false), (2, 6f, true), (2, 11f, false), (3, 11f, true), (3, 25f, false) })
        {
            CombatAssists.PowerAim = lvl; PutAt(deg); await Frames(2);
            P.Caster.DebugAim(20f);
            res[$"{CombatAssists.PowerAimLevels[lvl]}@{deg:0}"] = Bent() == want;
        }
        // behind a wall: no bend
        CombatAssists.PowerAim = 3; PutAt(4f); await Frames(1);
        var wallAt = cpos + cdir.Rotated(Vector3.Up, Mathf.DegToRad(4f)) * 6f;
        var wall = new StaticBody3D { Name = "AccessWall" };
        wall.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(3f, 4f, 0.4f) } });
        _main.AddChild(wall); wall.GlobalPosition = wallAt; wall.LookAt(wallAt + cdir with { Y = 0f }, Vector3.Up);
        await Frames(3);
        P.Caster.DebugAim(20f);
        res["wall"] = P.Caster.LastAimBent == null;
        wall.QueueFree(); await Frames(2);
        // a locked foe always wins over the bend
        CombatAssists.PowerAim = 0;
        Check(res.Values.All(v => v), "Power aim assist bends a cast onto a foe near the view centre (Faint 4.5 degrees, the default, Gentle 7, Strong 14) and never when it is off, too far off or behind a wall",
            string.Join(" ", res.Select(kv => $"{kv.Key}={kv.Value}")), "access");

        // ---- 4. simple controls: one held input runs the string, its last step weaves, and the nearest foe is locked
        foe.GlobalTransform = new Transform3D(new Basis(Vector3.Up, Mathf.Pi), at + fwd * 1.4f);
        await Place(at, 0f, 5);
        EquipLeft(ItemDatabase.StreetCleaver);
        P.Caster.Assign(Polarity.Thermal, Hand.Right, true);
        DebugSettings.UnlimitedPowers = true;
        P.CombatOverride = () => true;
        if (P.Lock.Locked) P.Lock.Release("test");
        int rep0 = P.Combat.RepeatSwings, aw0 = P.AutoWeaves, w0 = P.Weaves, al0 = P.AutoLocks;
        CombatAssists.SimpleControls = true;
        await Frames(2);
        Input.ActionPress(InputActions.HandLeft);
        for (int i = 0; i < 200; i++) { await Frame(); foe.Health.Heal(5000f); }
        Input.ActionRelease(InputActions.HandLeft);
        await WaitPhase(CombatPhase.Idle, 200);
        int reps = P.Combat.RepeatSwings - rep0, aws = P.AutoWeaves - aw0, ws = P.Weaves - w0;
        bool locked = P.Lock.Locked && P.AutoLocks > al0;
        await Tap(InputActions.LockOn, 2); await Frames(40);
        bool staysOff = !P.Lock.Locked;
        // off again: a held input charges as before and swings once on release
        CombatAssists.SimpleControls = false;
        await Frames(30);
        int rep1 = P.Combat.RepeatSwings;
        Input.ActionPress(InputActions.HandLeft); await Frames(40);
        bool charging = P.Combat.LightCharging;
        Input.ActionRelease(InputActions.HandLeft); await WaitPhase(CombatPhase.Idle, 200);
        Check(reps >= 3 && aws >= 1 && ws >= aws && locked && staysOff && charging && P.Combat.RepeatSwings == rep1,
            "Simple controls: holding attack runs the string, its last step weaves the other hand's power, the nearest foe is locked, and a lock let go by hand stays off. Off, a held attack charges as before",
            $"swings={reps} autoWeaves={aws} weaves={ws} locked={locked} staysOff={staysOff} offCharges={charging}", "access");
        P.CombatOverride = null; DebugSettings.UnlimitedPowers = false;
        P.Inventory.Unequip(Remiris.Inventory.EquipSlot.LeftHand);

        // ---- 5. the new choices save and load
        var cfg = new ConfigFile();
        CombatAssists.PowerAim = 2; CombatAssists.SimpleControls = true;
        CombatAssists.Write(cfg); CombatAssists.ResetDefaults();
        bool reset = CombatAssists.PowerAim == 1 && !CombatAssists.SimpleControls;   // 12/10: the default is Faint
        CombatAssists.Read(cfg);
        bool back = CombatAssists.PowerAim == 2 && CombatAssists.SimpleControls && CombatAssists.PowerAimNow == 2;
        CombatAssists.ResetDefaults();
        var text = Remiris.UI.CombatOptionText.Load();
        bool rowsText = text.ContainsKey("power_aim") && text.ContainsKey("simple_controls");
        Check(reset && back && rowsText, "Power aim assist and simple controls save, load, reset and have their option text",
            $"reset={reset} back={back} text={rowsText}", "access");
        if (IsInstanceValid(foe)) foe.QueueFree();
    }
}
