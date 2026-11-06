using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Characters;
using Remiris.Core;
using Remiris.Player;
using Remiris.Shared;
using Remiris.World;
using Remiris.Field;
using Remiris.UI;
using Remiris.Items;
using Remiris.Inventory;

namespace Remiris.Tests;

/// <summary>v5.1 tests (movement + combos playtest notes). One block per numbered item in the v5.1 brief.</summary>
public partial class CoreLoopTest
{
    // ---------------------------------------------------------------- helpers
    /// <summary>Charge `first` hand, start the other `lead` frames later, release both together.</summary>
    async Task CastPair(Hand first, int frames, int lead = 8)
    {
        string a = first == Hand.Left ? InputActions.HandLeft : InputActions.HandRight;
        string b = first == Hand.Left ? InputActions.HandRight : InputActions.HandLeft;
        Input.ActionPress(a);
        await Frames(lead);
        Input.ActionPress(b);
        await Frames(Mathf.Max(1, frames - lead));
        Input.ActionRelease(a); Input.ActionRelease(b);
        await Frames(Mathf.CeilToInt(PolarityCaster.DualWindow * 60f) + 4);
    }

    void TwoFoci()
    {
        var inv = P.Inventory;
        inv.LoadDefault();
        // v5.7: no focus items - both hands' powers are live once the weapon is stowed (LMB = left power, RMB = right)
        inv.Unequip(EquipSlot.LeftHand);
        P.Caster.ResetSets();
    }

    static void Home(RigidBody3D rb, Vector3 at)
    {
        rb.GlobalTransform = new Transform3D(Basis.Identity, at);
        rb.LinearVelocity = Vector3.Zero; rb.AngularVelocity = Vector3.Zero; rb.Sleeping = false;
    }

    async Task<float> HoldJumpApex(int holdFrames)
    {
        float baseY = P.GlobalPosition.Y, peak = baseY;
        Input.ActionPress(InputActions.Jump);
        for (int i = 0; i < 240; i++)
        {
            await Frame(); peak = Mathf.Max(peak, P.GlobalPosition.Y);
            if (i == holdFrames) Input.ActionRelease(InputActions.Jump);
            if (i > 10 && P.Movement.State == MoveState.Grounded) break;
        }
        Input.ActionRelease(InputActions.Jump);
        return peak - baseY;
    }

    /// <summary>Sprint (toggle tap) toward a wall, press Space once within ~1 m, then wait. Returns the peak feet height.</summary>
    string LastRunUpTrace = "";
    async Task<float> RunUpAt(Vector3 feet, float yaw, Vector3 wallPoint, int wait = 120, bool sprint = true)
    {
        await Place(feet, yaw, 15);
        Input.ActionPress(InputActions.MoveForward);
        if (sprint) await Tap(InputActions.Sprint);
        float peak = P.GlobalPosition.Y; bool pressed = false; int pressAt = 0;
        for (int i = 0; i < 200 + wait; i++)
        {
            await Frame();
            peak = Mathf.Max(peak, P.GlobalPosition.Y);
            if (!pressed && Flat(wallPoint - P.GlobalPosition).Length() < Constants.CapsuleRadius + 0.9f) { pressed = true; pressAt = i; await Tap(InputActions.Jump, 2); }
            if (pressed && i > pressAt + 10 && !P.Movement.IsRunningUp && P.Movement.State == MoveState.Grounded) { Input.ActionRelease(InputActions.MoveForward); break; }
        }
        LastRunUpTrace = $"pressed={pressed} state={P.Movement.State} rise={P.Movement.LastRunUpRise:0.00}";
        ReleaseAll();
        await Frames(10);
        return peak;
    }

    // ---------------------------------------------------------------- 10 / 8: pair combos + primary / secondary
    async Task PairComboTests()
    {
        TwoFoci();
        await Frames(2);
        var c = P.Caster;
        var dD = _main.GetNode<TrainingDummy>("Dummies/DummyD");
        var dE = _main.GetNode<TrainingDummy>("Dummies/DummyE");
        var ally = _main.GetNode<TrainingDummy>("Dummies/AllyDummy");
        var homeD = dD.GlobalPosition; var homeE = dE.GlobalPosition; var homeA = ally.GlobalPosition;
        var hD = HostOf(dD); var hE = HostOf(dE);
        async Task ResetYard()
        {
            foreach (var d in new[] { dD, dE, ally }) await WaitAlive(d);
            Home(dD, homeD); Home(dE, homeE); Home(ally, homeA);
            dD.Health.Heal(1000); dE.Health.Heal(1000); hD.ClearAll(); hE.ClearAll();
            P.Energy.DebugRefill(); P.Health.Heal(1000);
            await Frames(3);
        }

        // --- 8 (v5.7 update, Oriid demo notes): FREE MIXING - any power in either hand; picks no longer drag the partner along
        // (was v5.1: the primary's pick set the pair and the secondary could only hold the opposite side)
        c.ResetSets();
        bool free = true;
        foreach (var p in System.Enum.GetValues<Polarity>())
        {
            var leftBefore = c.SelectedFor(Hand.Left);
            c.Select(p, Hand.Right);
            free &= c.SelectedFor(Hand.Right) == p && (leftBefore != p ? c.SelectedFor(Hand.Left) == leftBefore : c.SelectedFor(Hand.Left) != p);
        }
        c.SetHands(Polarity.Thermal, Polarity.Gravitational);
        c.Select(Polarity.Electrostatic, Hand.Left);   // picking for the LEFT hand leaves the right alone
        bool secPick = c.SelectedFor(Hand.Left) == Polarity.Electrostatic && c.SelectedFor(Hand.Right) == Polarity.Gravitational && c.PrimaryHand == Hand.Right;
        Check(c.TwoHanded && free && secPick && c.SelectedFor(Hand.Left) != c.SelectedFor(Hand.Right),
            "8 (v5.7). Free mixing: any power in either hand; a pick for one hand never changes the other (picking the other hand's power swaps them)",
            $"after left-pick Volt: R={Elements.Name(c.SelectedFor(Hand.Right))} L={Elements.Name(c.SelectedFor(Hand.Left))}");
        // the real input: Alt + wheel picks for the left hand
        Input.ActionPress(InputActions.LeftHandMod);
        await Wheel(Polarity.Kinetic);
        Input.ActionRelease(InputActions.LeftHandMod);
        await Frames(2);
        Check(c.SelectedFor(Hand.Left) == Polarity.Kinetic && c.SelectedFor(Hand.Right) == Polarity.Gravitational,
            "8 (v5.7). Alt + wheel (left hand): Hoarfrost goes in the left hand, the right keeps Draw (cross-family pair allowed)",
            $"R={Elements.Name(c.SelectedFor(Hand.Right))} L={Elements.Name(c.SelectedFor(Hand.Left))}");

        // --- 10 Thermal: Pyre charged first = explosion, size + damage scale with charge
        await ResetYard();
        c.SetHands(Polarity.Kinetic, Polarity.Thermal);   // R Pyre, L Hoarfrost
        await AimFrom(new Vector3(12.5f, 0.05f, 21f), dD.GlobalPosition + Vector3.Up * 0.9f);
        float hp0 = dD.Health.Current; int dual0 = c.DualCasts;
        await CastPair(Hand.Right, 75, 4);   // v6.2.1: > 1 s together = HEAVY (explosion is the heavy Thermal sync)
        float smallR = c.LastComboRadius, smallDmg = hp0 - dD.Health.Current; string smallName = c.LastComboName;
        await ResetYard();
        await AimFrom(new Vector3(12.5f, 0.05f, 21f), dD.GlobalPosition + Vector3.Up * 0.9f);
        hp0 = dD.Health.Current; float eHp0 = dE.Health.Current;
        await CastPair(Hand.Right, 80, 10);
        float bigR = c.LastComboRadius, bigDmg = hp0 - dD.Health.Current;
        Check(smallName == "Thermal explosion" && c.LastComboName == "Thermal explosion" && c.DualCasts == dual0 + 2
              && bigR >= smallR && bigDmg >= smallDmg * 0.9f && smallDmg > 0f && dE.Health.Current < eHp0 && !c.LastComboDamage.ContainsKey(ally),
            "10. THERMAL heavy (v6.2.1: > 15 %) -> EXPLOSION: low heavy = small, full charge = big (r 5 m) hitting the neighbour too; allies spared",
            $"tap r={smallR:0.0} dmg={smallDmg:0.0} | full r={bigR:0.0} dmg={bigDmg:0.0}, DummyE -{eHp0 - dE.Health.Current:0.0}, hurt=[{string.Join(",", c.LastComboDamage.Keys.Select(k => k.Name))}]");

        // --- 10 Thermal: Hoarfrost charged first = mist cloud (stealth)
        await ResetYard();
        await AimFrom(new Vector3(12.5f, 0.05f, 21f), dD.GlobalPosition + Vector3.Up * 0.9f);
        P.Lock.Release("test"); bool locked = P.Lock.Acquire();
        await CastPair(Hand.Left, 6, 4);   // v6.2.1: light Thermal sync
        await Frames(25);
        var mist = c.LastZone;
        bool hidden = mist != null && mist.Kind == FieldZoneKind.Mist && Detection.InMist(dD.GlobalPosition + Vector3.Up) && hD.Has(StatusIds.Shrouded);
        bool lockLost = locked && !P.Lock.Locked && P.Lock.LastDrop == "lost in mist";
        await Place(dD.GlobalPosition + new Vector3(0, 0.05f, 1.6f), 0f, 10);
        bool playerHidden = P.Concealed && Detection.Visibility(P) < 0.5f;
        Check(c.LastComboName == "Mist cloud" && hidden && lockLost && playerHidden && c.LastComboRadius > 0f,
            "10. THERMAL light (v6.2.1: <= 15 %) -> MIST CLOUD: hosts inside are shrouded, a lock-on loses them, you are hidden inside (stealth hook: Detection)",
            $"zone={mist?.Kind} r={c.LastComboRadius:0.0} dummy=[{St(hD)}] lock drop='{P.Lock.LastDrop}' player concealed={P.Concealed}");
        mist?.QueueFree();
        await Frames(3);

        // --- 10 Radiant: Volt first = chain lightning (more targets = less each, all stunned) + thunderstorm stub
        await ResetYard();
        c.SetHands(Polarity.Luminous, Polarity.Electrostatic);   // R Volt, L Dawnlight
        await AimFrom(new Vector3(12.5f, 0.05f, 21f), dD.GlobalPosition + Vector3.Up * 0.9f);
        WeatherHooks.Thunderstorm = true; int sky0 = WeatherHooks.SkyStrikeRequests;
        hp0 = dD.Health.Current; eHp0 = dE.Health.Current;
        await CastPair(Hand.Right, 6, 4);   // v6.2.1: light Radiant sync
        WeatherHooks.Thunderstorm = false;
        int struck = c.LastStruck.Count;
        Check(c.LastComboName == "Chain lightning" && struck == 2 && c.LastStruck.Contains(dD) && c.LastStruck.Contains(dE) && !c.LastStruck.Contains(ally)
              && Near(c.LastBoltEach, c.LastShockTotal / 2f, 0.01f) && Near(hp0 - dD.Health.Current, c.LastBoltEach, 0.5f) && hD.IsStunned && hE.IsStunned
              && WeatherHooks.SkyStrikeRequests == sky0 + 1,
            "10. RADIANT light (v6.2.1: <= 15 %) -> CHAIN LIGHTNING jumps to the 2nd dummy (no metal), total split evenly, both fully stunned; thunderstorm sky-strike hook fires",
            $"struck={struck} total={c.LastShockTotal:0.0} each={c.LastBoltEach:0.0} D-{hp0 - dD.Health.Current:0.0} E-{eHp0 - dE.Health.Current:0.0} stun D={hD.IsStunned} E={hE.IsStunned} sky+{WeatherHooks.SkyStrikeRequests - sky0}");
        float twoEach = c.LastBoltEach;
        // one target alone takes the whole bolt
        await ResetYard();
        Home(dE, homeE + new Vector3(30f, 0f, 0f));
        await Frames(2);
        await AimFrom(new Vector3(12.5f, 0.05f, 21f), dD.GlobalPosition + Vector3.Up * 0.9f);
        await CastPair(Hand.Right, 6, 4);
        Check(c.LastStruck.Count == 1 && c.LastBoltEach > twoEach * 1.9f,
            "10. Chain lightning: fewer targets = more damage each (1 target takes the full bolt)", $"1 target each={c.LastBoltEach:0.0} vs 2 targets each={twoEach:0.0}");
        Home(dE, homeE);

        // --- 10 Radiant: Dawnlight first = Lightstep teleport (line of sight)
        await ResetYard();
        var floorPt = new Vector3(4f, 0f, 30f);
        await AimFrom(new Vector3(4f, 0.05f, 44f), floorPt);
        var from = P.GlobalPosition;
        await CastPair(Hand.Left, 80, 10);   // left = Dawnlight
        await Frames(5);
        Check(c.LastComboName == "Lightning Strike" && Flat(P.GlobalPosition - from).Length() < 0.5f,
            "10. RADIANT heavy (v6.2.1, Oriid pt87u) = LIGHTNING STRIKE, so Lightstep is no longer reachable from the Radiant sync (Lightstep parked in code, flagged for Oriid)",
            $"from {from} to {P.GlobalPosition} (aim {floorPt}) msg='{c.LastMessage}'");
        // ... or to the locked target
        await ResetYard();
        await AimFrom(new Vector3(12.5f, 0.05f, 30f), dD.GlobalPosition + Vector3.Up);
        P.Lock.Release("test"); bool lk = P.Lock.Acquire();
        P.AimAt(dD.GlobalPosition + new Vector3(4f, 3f, 0f)); await Frames(1);
        await CastPair(Hand.Left, 80, 10);
        await Frames(3);
        float toDummy = Flat(P.GlobalPosition - dD.GlobalPosition).Length();
        Check(lk && c.LastComboName == "Lightning Strike" && c.LastStruck.Contains(dD),
            "10/11. LIGHTNING STRIKE with lock-on: strikes the locked target (v6.2.1; was Lightstep)", $"dist to dummy={toDummy:0.0} msg='{c.LastMessage}'");
        P.Lock.Release("test");

        // --- 10 Gravitic: Draw first = collapse then repel
        await ResetYard();
        var g1 = _main.GetNode<RigidBody3D>("Props/CrateGrav1"); var g2 = _main.GetNode<RigidBody3D>("Props/CrateGrav2");
        var g1Home = g1.GlobalPosition; var g2Home = g2.GlobalPosition;
        var mid = (g1.GlobalPosition + g2.GlobalPosition) * 0.5f; mid.Y = 0f;
        c.SetHands(Polarity.Resonant, Polarity.Gravitational);  // R Draw, L Thrum
        await AimFrom(new Vector3(mid.X, 0.05f, mid.Z + 9f), mid);
        float gap0 = g1.GlobalPosition.DistanceTo(g2.GlobalPosition);
        await CastPair(Hand.Right, 75, 6);   // v6.2.1: heavy Gravitic
        var cf = c.LastComboField;
        float minGap = gap0; bool sawBlast = false; float pullAt = 0f;
        for (int i = 0; i < 90; i++)
        {
            await Frame();
            if (cf != null && IsInstanceValid(cf) && cf.Blasted && !sawBlast) { sawBlast = true; pullAt = minGap; }
            if (!sawBlast) minGap = Mathf.Min(minGap, g1.GlobalPosition.DistanceTo(g2.GlobalPosition));
        }
        float after = g1.GlobalPosition.DistanceTo(g2.GlobalPosition);
        Check(c.LastComboName == "Gravity collapse" && sawBlast && minGap < gap0 - 0.4f && after > minGap + 1f,
            "10. GRAVITIC heavy (v6.2.1) -> COLLAPSE (crates drawn together) then explosive REPEL (thrown apart)",
            $"gap {gap0:0.0} -> collapsed {minGap:0.0} -> after blast {after:0.0} m");
        await Frames(30);
        Home(g1, g1Home); Home(g2, g2Home);
        await ResetYard();
        await AimFrom(new Vector3(mid.X, 0.05f, mid.Z + 9f), mid);
        await CastPair(Hand.Left, 6, 4);   // v6.2.1: light Gravitic sync
        cf = c.LastComboField;
        bool blastFirst = cf != null && cf.Blasted && cf.BlastAge < 0.05f;
        await Frames(20);
        bool wellAfter = cf != null && IsInstanceValid(cf) && cf.Well != null;
        Check(c.LastComboName == "Recoil burst" && blastFirst && wellAfter,
            "10. GRAVITIC light (v6.2.1) -> RECOIL BURST (GW proposal): blast out first, then a well drags things back",
            $"blast at {cf?.BlastAge:0.00}s well spawned={wellAfter}");
        await Frames(90);
        Home(g1, g1Home); Home(g2, g2Home);

        // --- window rules kept from v5: 0.1 s apart still a combo, 0.5 s apart two single casts
        await ResetYard();
        c.SetHands(Polarity.Luminous, Polarity.Electrostatic);
        await AimFrom(new Vector3(12.5f, 0.05f, 21f), dD.GlobalPosition + Vector3.Up * 0.9f);
        dual0 = c.DualCasts;
        await CastBoth(80, gap: 6);
        bool win = c.DualCasts == dual0 + 1 && c.LastDual == "combo" && c.LastComboName == "Lightning Strike";   // v6.2.1: long hold = heavy
        await ResetYard();
        int cf0 = c.CastsFired; dual0 = c.DualCasts;
        await CastBoth(80, gap: 30);
        Check(win && c.DualCasts == dual0 + 1 && c.CastsFired == cf0 + 1 && c.LastDual == "combo",
            "Pair combo on dual release (v6.2.1, Oriid: 0.1 s or 0.5 s apart both = ONE sync fired by the held hand on the first release, never two solo casts); long hold = heavy Lightning Strike",
            $"window combo={win} late: casts+{c.CastsFired - cf0} duals+{c.DualCasts - dual0}");

        await ResetYard();
        P.Inventory.LoadDefault();
        c.Select(Polarity.Kinetic);
        await Frames(5);
    }

    // ---------------------------------------------------------------- the rest of v5.1
    async Task V51Tests()
    {
        P.Embodied.Deactivate();
        DebugSettings.Reset();
        P.Inventory.LoadDefault();
        P.Caster.Select(Polarity.Kinetic);
        GameSettings.ResetDefaults();
        P.Stamina.Refill();
        await Frames(5);
        Check(GameSettings.SprintMode == ActivationMode.Toggle && GameSettings.EmbodiedMode == ActivationMode.Toggle && GameSettings.PrimaryHand == Hand.Right
              && P.Hud.TitleText.Contains(GameTitle.Build) && GameTitle.Build.StartsWith("v6.2.") && ((string)ProjectSettings.GetSetting("application/config/name")).Contains(GameTitle.Build),
            "v5.1 defaults: sprint Toggle, Embodiment Toggle, primary hand Right; HUD + window title say the current build (GameTitle.Build)",
            $"sprint={GameSettings.SprintMode} emb={GameSettings.EmbodiedMode} hand={GameSettings.PrimaryHand} title='{P.Hud.TitleText}'");

        // ---- 1: settings panel (data-driven) + modes
        await SendAction(InputActions.Settings, true); await SendAction(InputActions.Settings, false);
        var sm = P.SettingsUi;
        bool open = P.SettingsOpen && sm.Rows.Count == GameSettings.Defs.Length && sm.Rows["sprint_mode"].Length == 3 && sm.Rows["embodied_mode"].Length == 3 && sm.Rows["primary_hand"].Length == 2;
        sm.Rows["sprint_mode"][(int)ActivationMode.ReleaseSlow].EmitSignal(BaseButton.SignalName.Pressed);
        sm.Rows["embodied_mode"][(int)ActivationMode.Hold].EmitSignal(BaseButton.SignalName.Pressed);
        await Frames(2);
        var cfg = new ConfigFile(); cfg.Load(GameSettings.Path);
        bool saved = (int)cfg.GetValue("settings", "sprint_mode", -1) == (int)ActivationMode.ReleaseSlow && (int)cfg.GetValue("settings", "embodied_mode", -1) == (int)ActivationMode.Hold;
        GameSettings.SprintMode = ActivationMode.Toggle; GameSettings.EmbodiedMode = ActivationMode.Toggle;
        GameSettings.Load();
        bool loaded = GameSettings.SprintMode == ActivationMode.ReleaseSlow && GameSettings.EmbodiedMode == ActivationMode.Hold && sm.Highlighted("sprint_mode") == 2 && sm.Highlighted("embodied_mode") == 1;
        await SendAction(InputActions.ReleaseMouse, true); await SendAction(InputActions.ReleaseMouse, false);
        bool closed = !P.SettingsOpen;
        P.DebugUi.Toggle(); await Frames(1);
        P.DebugUi.Buttons["settings"].EmitSignal(BaseButton.SignalName.Pressed);
        await Frames(3);
        bool viaF2 = P.SettingsOpen && !P.DebugMenuOpen;
        P.ToggleSettings(); await Frames(2);
        Check(open && saved && loaded && closed && viaF2 && !P.SettingsOpen,
            "1. Settings panel (F4, or F2 > Settings): rows built from GameSettings.Defs (Toggle / Hold / Release-slow x2, Right / Left); saved to user://settings.cfg and reloaded; Esc closes",
            $"open={open} saved={saved} loaded={loaded} esc closed={closed} via F2={viaF2} summary='{sm.Summary}'");
        GameSettings.ResetDefaults();

        // sprint: Toggle (default) - one tap latches sprint
        await Place(new Vector3(0, 0.05f, 30), Mathf.Pi, 10);
        Input.ActionPress(InputActions.MoveForward);
        await Tap(InputActions.Sprint);
        await Frames(45);
        bool tglOn = Near(P.Movement.HorizontalSpeed, Constants.SprintSpeed, 0.3f) && !Input.IsActionPressed(InputActions.Sprint);
        Input.ActionRelease(InputActions.MoveForward);
        await Frames(25);
        Input.ActionPress(InputActions.MoveForward);
        await Frames(45);
        bool tglOff = Near(P.Movement.HorizontalSpeed, Constants.RunSpeed, 0.3f);
        await Tap(InputActions.Sprint); await Frames(40);
        await Tap(InputActions.Sprint); await Frames(40);
        bool tglTap2 = Near(P.Movement.HorizontalSpeed, Constants.RunSpeed, 0.3f);
        ReleaseAll();
        Check(tglOn && tglOff && tglTap2, "1. Sprint TOGGLE (default): tap Shift once = sprint without holding; stopping (or a 2nd tap) ends it",
            $"latched speed ok={tglOn}, after stop run={tglOff}, 2nd tap off={tglTap2}");
        // Hold
        GameSettings.SprintMode = ActivationMode.Hold;
        await Place(new Vector3(0, 0.05f, 30), Mathf.Pi, 10);
        Input.ActionPress(InputActions.MoveForward);
        await Tap(InputActions.Sprint); await Frames(40);
        bool holdTap = Near(P.Movement.HorizontalSpeed, Constants.RunSpeed, 0.3f);
        Input.ActionPress(InputActions.Sprint); await Frames(40);
        bool holdOn = Near(P.Movement.HorizontalSpeed, Constants.SprintSpeed, 0.3f);
        Input.ActionRelease(InputActions.Sprint); await Frames(30);
        bool holdOff = Near(P.Movement.HorizontalSpeed, Constants.RunSpeed, 0.3f);
        ReleaseAll();
        Check(holdTap && holdOn && holdOff, "1. Sprint HOLD: sprint only while Shift is held", $"tap={holdTap} held={holdOn} released={holdOff}");
        // Release-slow
        GameSettings.SprintMode = ActivationMode.ReleaseSlow;
        await Place(new Vector3(0, 0.05f, 30), Mathf.Pi, 10);
        Input.ActionPress(InputActions.MoveForward);
        Input.ActionPress(InputActions.Sprint); await Frames(40);
        Input.ActionRelease(InputActions.Sprint);
        await Frames(48);   // 0.8 s after release
        float rsGrace = P.Movement.HorizontalSpeed;
        await Frames(30);   // 1.3 s: easing down
        float rsEase = P.Movement.HorizontalSpeed;
        await Frames(45);   // 2.05 s: normal
        float rsEnd = P.Movement.HorizontalSpeed;
        ReleaseAll();
        Check(Near(rsGrace, Constants.SprintSpeed, 0.3f) && rsEase < Constants.SprintSpeed - 0.3f && rsEase > Constants.RunSpeed + 0.3f && Near(rsEnd, Constants.RunSpeed, 0.3f),
            "1. Sprint RELEASE-SLOW: after letting go, sprint speed for 1 s, then eases down to run speed over 0.6 s",
            $"0.8 s {rsGrace:0.00}  1.3 s {rsEase:0.00}  2.05 s {rsEnd:0.00} m/s");
        GameSettings.SprintMode = ActivationMode.Toggle;

        // Embodiment modes
        P.Caster.Select(Polarity.Thermal);
        P.Energy.DebugRefill();
        await Tap(InputActions.Embodied); await Frames(10);
        bool eOn = P.Embodied.Active; int early0 = P.EmbodiedEndedEarly;
        await Tap(InputActions.Embodied); await Frames(2);
        bool eOff = !P.Embodied.Active && P.EmbodiedEndedEarly == early0 + 1;
        Check(eOn && eOff, "1. Embodiment TOGGLE (default): F starts it (10 s max), F again ends it early", $"on={eOn} ended early={eOff}");
        GameSettings.EmbodiedMode = ActivationMode.Hold;
        P.Energy.DebugRefill();
        Input.ActionPress(InputActions.Embodied); await Frames(40);
        bool hOn = P.Embodied.Active;
        Input.ActionRelease(InputActions.Embodied); await Frames(2);
        bool hOff = !P.Embodied.Active;
        Check(hOn && hOff, "1. Embodiment HOLD: embodied while F is held, ends on release", $"held={hOn} released={hOff}");
        GameSettings.EmbodiedMode = ActivationMode.ReleaseSlow;
        P.Energy.DebugRefill();
        Input.ActionPress(InputActions.Embodied); await Frames(40);
        Input.ActionRelease(InputActions.Embodied); await Frames(30);
        bool rsLinger = P.Embodied.Active && P.Embodied.Lingering && P.Embodied.Remaining <= Constants.EmbodiedReleaseLinger;
        await Frames(40);
        bool rsGone = !P.Embodied.Active;
        Check(rsLinger && rsGone, "1. Embodiment RELEASE-SLOW: on release the buff lingers 1 s (fading), then ends", $"0.5 s after release lingering={rsLinger}, 1.2 s gone={rsGone}");
        GameSettings.EmbodiedMode = ActivationMode.Toggle;
        P.Embodied.Deactivate();

        // ---- 4: variable jump
        await Place(new Vector3(0, 0.05f, 30), 0f, 20);
        int bj0 = P.Movement.BoostedJumps;
        float tap = await HoldJumpApex(2);
        await Frames(10);
        float held = await HoldJumpApex(40);
        Check(Near(tap, Constants.JumpSpeed * Constants.JumpSpeed / (2f * Constants.Gravity), 0.2f) && held > tap + 0.4f && P.Movement.BoostedJumps == bj0 + 1,
            "4. Variable jump: a tap = the v5 jump (2.29 m); holding Space = higher, longer arc",
            $"tap apex {tap:0.00} m, held apex {held:0.00} m");

        // ---- 3: sprint run-up: 6 m block = up and over; 8 m block = falls back; walking = no run-up
        int ru0 = P.Movement.RunUpCount, rv0 = P.Movement.RunUpVaults;
        float peak6 = await RunUpAt(new Vector3(-46f, 0.05f, 2f), 0f, new Vector3(-46f, 0f, -10f));
        Check(P.Movement.RunUpCount == ru0 + 1 && P.Movement.RunUpVaults == rv0 + 1 && P.GlobalPosition.Y > 5.8f,
            "3. Sprint head-on into a 6 m wall + Space = runs up it and over the top (plaza terrace height)",
            $"run-ups+{P.Movement.RunUpCount - ru0} vaults+{P.Movement.RunUpVaults - rv0} feet y={P.GlobalPosition.Y:0.00} peak {peak6:0.00} {LastRunUpTrace} at {P.GlobalPosition}");
        int rf0 = P.Movement.RunUpFalls;
        float peak8 = await RunUpAt(new Vector3(-52f, 0.05f, 2f), 0f, new Vector3(-52f, 0f, -10f));
        Check(P.Movement.RunUpFalls == rf0 + 1 && P.GlobalPosition.Y < 0.5f && peak8 > 4f && peak8 < 7.5f,
            "3. An 8 m wall is too tall: the run-up tops out (~4.5 m) and you fall back down",
            $"falls+{P.Movement.RunUpFalls - rf0} peak {peak8:0.00} m, back on the ground y={P.GlobalPosition.Y:0.00}");
        ru0 = P.Movement.RunUpCount;
        float peakRun = await RunUpAt(new Vector3(-46f, 0.05f, 2f), 0f, new Vector3(-46f, 0f, -10f), 60, sprint: false);
        Check(P.Movement.RunUpCount == ru0 && peakRun < 3f, "3. Without sprint, Space at the wall is just a jump (no run-up)", $"peak {peakRun:0.00} m");

        // ---- 2: wall kicks: chain up the 2.6 m shaft onto the 7.5 m block
        await Place(new Vector3(-62.05f, 0.05f, -12f), -Mathf.Pi / 2f, 20);   // against the west shaft wall, facing east
        int wk0 = P.Movement.WallKickCount;
        float topY = 0f; bool forward = false;
        for (int i = 0; i < 360; i++)
        {
            if (!forward && i % 2 == 0) Input.ActionPress(InputActions.Jump); else Input.ActionRelease(InputActions.Jump);
            await Frame();
            topY = Mathf.Max(topY, P.GlobalPosition.Y);
            if (!forward && P.GlobalPosition.Y > 7.0f) { forward = true; Input.ActionRelease(InputActions.Jump); Input.ActionPress(InputActions.MoveForward); }
            if (forward && P.Movement.State == MoveState.Grounded && i > 30) break;
        }
        ReleaseAll(); await Frames(10);
        int kicks = P.Movement.WallKickCount - wk0;
        Check(kicks >= 3 && P.GlobalPosition.Y > 7.3f && P.GlobalPosition.X > -60f,
            "2. Wall kicks chain between two facing walls: kick-kick-kick up the shaft onto the 7.5 m roof",
            $"kicks={kicks} top {topY:0.0} m, now at {P.GlobalPosition} ");
        // one wall alone is not a ladder
        await Place(new Vector3(-46f, 0.05f, -9.45f), Mathf.Pi, 20);   // back to the 6 m block's face
        wk0 = P.Movement.WallKickCount;
        for (int i = 0; i < 80; i++) { if (i % 2 == 0) Input.ActionPress(InputActions.Jump); else Input.ActionRelease(InputActions.Jump); await Frame(); }
        ReleaseAll(); await Frames(60);
        Check(P.Movement.WallKickCount - wk0 <= 1 && P.GlobalPosition.Y < 0.5f, "2. One wall alone can't be kicked twice in a row without landing (not a free ladder)",
            $"kicks={P.Movement.WallKickCount - wk0}");

        // ---- 5: charge time slightly lower
        P.Caster.Select(Polarity.Electrostatic);
        P.Energy.DebugRefill();
        await Place(new Vector3(0, 0.05f, 30), Mathf.Pi, 5);
        Input.ActionPress(InputActions.HandRight);
        await Frames(54);
        float at09 = P.Caster.ChargeFor(Hand.Right);
        await Frames(8);
        float at103 = P.Caster.ChargeFor(Hand.Right);
        P.Caster.CancelCharge(); Input.ActionRelease(InputActions.HandRight); await Frames(5);
        Check(Constants.PolarityChargeTime < 1.2f && Near(Constants.PolarityChargeTime, 1.0f, 0.001f) && at09 < 1f && at09 > 0.85f && at103 >= 0.999f,
            "5. Full charge takes 1.0 s (v5: 1.2 s)", $"charge after 0.9 s {at09:0.00}, after 1.03 s {at103:0.00}");

        // ---- 6: ranges
        float rT = PolarityCaster.RangeOf(Polarity.Thermal), rG = PolarityCaster.RangeOf(Polarity.Resonant), rR = PolarityCaster.RangeOf(Polarity.Luminous);
        await Place(new Vector3(0, 0.05f, 30), Mathf.Pi, 5);
        P.Cam.SetPitch(0.5f); await Frames(1);
        var seen = new System.Collections.Generic.Dictionary<Polarity, float>();
        foreach (var p in new[] { Polarity.Thermal, Polarity.Gravitational, Polarity.Electrostatic })
        { P.Caster.Select(p); P.Energy.DebugRefill(); await Cast(20); seen[p] = P.Caster.LastRange; }
        Check(rT > Constants.PolarityRange && rT < rG && rG < rR && rR >= 3f * Constants.PolarityRange && Near(seen[Polarity.Thermal], rT, 0.01f)
              && Near(seen[Polarity.Gravitational], rG, 0.01f) && Near(seen[Polarity.Electrostatic], rR, 0.01f),
            "6. Ranges (v5: 25 m all): Thermal a bit more, Gravitic more, Radiant extreme", $"Thermal {rT} m, Gravitic {rG} m, Radiant {rR} m (casts used {string.Join(", ", seen.Select(kv => $"{kv.Key} {kv.Value}"))})");
        // a real long shot: Volt shock on a dummy 60 m away
        var dB = _main.GetNode<TrainingDummy>("Dummies/DummyB");
        await WaitAlive(dB);
        P.Caster.Select(Polarity.Electrostatic); P.Energy.DebugRefill();
        await AimFrom(dB.GlobalPosition + new Vector3(0, 0.05f, 60f), dB.GlobalPosition + Vector3.Up);
        float bHp = dB.Health.Current;
        await Cast(70);
        Check(P.Caster.LastTarget == dB && dB.Health.Current < bHp, "6. Radiant reaches far: Volt shock hits a dummy 60 m away", $"target={P.Caster.LastTarget?.Name} dmg={bHp - dB.Health.Current:0.0}");
        await WaitAlive(dB); dB.Health.Heal(1000);

        // ---- 7: quick tap = weaker, full charge = stronger
        var dC = _main.GetNode<TrainingDummy>("Dummies/DummyC");
        await WaitAlive(dC); dC.Health.Heal(1000);
        await AimFrom(dC.GlobalPosition + new Vector3(0, 0.05f, 8f), dC.GlobalPosition + Vector3.Up);
        float cHp = dC.Health.Current; P.Energy.DebugRefill();
        await Cast(4);
        float tapDmg = cHp - dC.Health.Current, tapPot = P.Caster.LastPotency;
        await Frames(60); await WaitAlive(dC); dC.Health.Heal(1000); HostOf(dC).ClearAll(); cHp = dC.Health.Current; P.Energy.DebugRefill();
        await Cast(70);
        float fullDmg = cHp - dC.Health.Current, fullPot = P.Caster.LastPotency;
        P.Caster.Select(Polarity.Gravitational); P.Energy.DebugRefill();
        await AimFrom(new Vector3(0, 0.05f, 30f), new Vector3(0, 0, 24f));
        await Cast(4); float wellTap = P.Caster.LastZone?.Radius ?? 0f; P.Caster.LastZone?.QueueFree();
        P.Energy.DebugRefill();
        await Cast(70); float wellFull = P.Caster.LastZone?.Radius ?? 0f; P.Caster.LastZone?.QueueFree();
        Check(tapDmg > 0f && fullDmg > tapDmg * 2f && Near(fullPot, Constants.FullPotency, 0.01f) && tapPot < 0.6f && wellFull > wellTap * 1.8f,
            "7. Charge scales the effect: tap = weaker (x0.5), full = stronger (x1.25): Volt shock damage, Draw well size",
            $"shock tap {tapDmg:0.0} (x{tapPot:0.00}) vs full {fullDmg:0.0} (x{fullPot:0.00}); well r {wellTap:0.0} vs {wellFull:0.0} m");
        await WaitAlive(dC); dC.Health.Heal(1000); HostOf(dC).ClearAll();

        // ---- 8: primary hand Left
        TwoFoci(); await Frames(2);
        GameSettings.SetIndex("primary_hand", 1, save: false);
        await Frames(1);
        var rightKeep = P.Caster.SelectedFor(Hand.Right);
        await Wheel(Polarity.Luminous);
        bool leftPrim = P.Caster.PrimaryHand == Hand.Left && P.Caster.SelectedFor(Hand.Left) == Polarity.Luminous && P.Caster.Selected == Polarity.Luminous && P.Caster.SelectedFor(Hand.Right) == rightKeep;
        P.Inventory.LoadDefault(); await Frames(2);
        GameSettings.SetIndex("primary_hand", 0, save: false);
        bool backRight = P.Caster.PrimaryHand == Hand.Right && P.Caster.SelectedFor(Hand.Right) == P.Caster.Selected;
        Check(leftPrim && backRight, "8 (v5.7 update). Primary hand setting = Left: the wheel picks for the LEFT hand and the HUD / Embodiment follow it; the right hand keeps its own power",
            $"L={Elements.Name(P.Caster.SelectedFor(Hand.Left))} R={Elements.Name(P.Caster.SelectedFor(Hand.Right))} (kept {Elements.Name(rightKeep)}); back to right primary={backRight}");

        // ---- 9: Embodiment swap (v5.7: "one hand" = a weapon drawn, so only the right power is live)
        P.Caster.ResetSets(); P.Caster.Select(Polarity.Thermal);
        await Embody(Polarity.Thermal);
        await Tap(InputActions.PolaritySide); await Frames(2);
        bool oneSwap = P.Embodied.Active && P.Embodied.Element == Polarity.Kinetic && !P.Embodied.Overlapping && !P.Embodied.HasBuff(Polarity.Thermal);
        P.Embodied.Deactivate();
        TwoFoci(); await Frames(2);
        P.Caster.SetHands(Polarity.Kinetic, Polarity.Thermal);
        await Embody(Polarity.Thermal);
        await Tap(InputActions.PairNext); await Frames(2);
        var newEl = P.Caster.Selected;
        bool overlap = P.Embodied.Element == newEl && Elements.PairOf(newEl) != ElementPair.A && P.Embodied.Previous == Polarity.Thermal && P.Embodied.Overlapping
                       && P.Embodied.HasBuff(Polarity.Thermal) && P.Embodied.HasBuff(newEl) && P.Embodied.OldAuraVisible && P.Embodied.HeatAura;
        float ovl = P.Embodied.OverlapRemaining;
        await Frames(45);
        bool overlapDone = !P.Embodied.Overlapping && !P.Embodied.HasBuff(Polarity.Thermal) && P.Embodied.HasBuff(newEl) && !P.Embodied.OldAuraVisible;
        Check(oneSwap, "9. Embodied + one hand (v5.7: weapon drawn, right power only): switching power swaps the Embodiment immediately", $"now {Elements.Name(P.Embodied.Element)} overlap={P.Embodied.Overlapping}");
        Check(overlap && ovl > 0.6f && ovl <= Constants.EmbodiedSwapOverlap && overlapDone,
            "9. Embodied + two hands: the primary's new pair sets the aura; old + new visuals and effects overlap for 0.7 s, then the old one ends",
            $"new={Elements.Name(newEl)} overlap left {ovl:0.00}s; after 0.75 s overlapping={P.Embodied.Overlapping} old buff={P.Embodied.HasBuff(Polarity.Thermal)}");
        P.Embodied.Deactivate();

        // ---- 12: dual circles offset
        P.Caster.SetHands(Polarity.Kinetic, Polarity.Thermal);
        P.Energy.DebugRefill();
        await Place(new Vector3(0, 0.05f, 30), Mathf.Pi, 5);
        Input.ActionPress(InputActions.HandRight); await Frames(20);
        var singleSeal = P.Caster.SealOf(Hand.Right).GlobalPosition; var singleGround = P.Caster.ChargeSeal.GlobalPosition;
        Input.ActionPress(InputActions.HandLeft); await Frames(20);
        var sl = P.Caster.SealOf(Hand.Left).GlobalPosition; var sr = P.Caster.SealOf(Hand.Right).GlobalPosition;
        var g1p = P.Caster.ChargeSeal.GlobalPosition; var g2p = P.Caster.SecondaryChargeSeal.GlobalPosition;
        bool bothVis = P.Caster.SealOf(Hand.Left).Visible && P.Caster.SealOf(Hand.Right).Visible && P.Caster.ChargeSeal.Visible && P.Caster.SecondaryChargeSeal.Visible;
        P.Caster.CancelCharge(); ReleaseAll(); await Frames(20);
        Check(bothVis && sl.DistanceTo(sr) > 1.0f && Mathf.Abs(sl.Y - sr.Y) > 0.2f && Flat(g1p - g2p).Length() > 1.5f && Flat(singleGround - P.GlobalPosition).Length() < 0.1f,
            "12. Dual wield: the two hand circles spread apart (and stagger in height), the two ground circles sit side by side instead of stacking",
            $"hand seals {sl.DistanceTo(sr):0.00} m apart (dy {sl.Y - sr.Y:0.00}); ground seals {Flat(g1p - g2p).Length():0.00} m apart; single-hand ground seal centred");

        // ---- 11: lock-on (T / pad RB), soft-turn, aim, structured for multi-target
        P.Inventory.LoadDefault(); await Frames(2);
        var dA = _main.GetNode<TrainingDummy>("Dummies/DummyA");
        await WaitAlive(dA); await WaitAlive(dC); await WaitAlive(dB);
        await AimFrom(new Vector3(0, 0.05f, 9f), dB.GlobalPosition + Vector3.Up);
        await SendAction(InputActions.LockOn, true); await SendAction(InputActions.LockOn, false);
        bool lockT = P.Lock.Locked && P.Lock.Target == dB;
        P.RotateY(0.45f); await Frames(40);
        var toB = (LockOn.AimPoint(dB) - P.Cam.Camera.GlobalPosition).Normalized();
        float off = Mathf.RadToDeg((-P.Cam.Camera.GlobalBasis.Z).AngleTo(toB));
        P.Caster.Select(Polarity.Electrostatic); P.Energy.DebugRefill();
        P.RotateY(0.3f); await Frames(1);
        await Cast(30);
        bool aimed = P.Caster.LastAimedAtLock && P.Caster.LastTarget == dB;
        await JoyButton(Godot.JoyButton.RightStick, true); await JoyButton(Godot.JoyButton.RightStick, false);   // v6 t75u: R3
        bool padRelease = !P.Lock.Locked;
        P.Lock.MaxTargets = 3; P.AimAt(dB.GlobalPosition + Vector3.Up); await Frames(1);
        bool multi = P.Lock.Acquire() && P.Lock.Targets.Count >= 2;
        P.Lock.MaxTargets = 1; P.Lock.Release("test");
        Check(lockT && off < 6f && aimed && padRelease && multi && InputBindings.Describe(InputActions.LockOn).Contains("T"),
            "11. Lock-on: T (pad R3, v6) locks the dummy in view, the view eases back to it, casts aim at it; R3 releases; Targets list ready for multi-target",
            $"locked={lockT} view off {off:0.0} deg after turning away, cast aimed at lock={aimed}, pad release={padRelease}, multi (Max 3) got {P.Lock.Targets.Count}");
        // drops when the target dies
        await AimFrom(new Vector3(0, 0.05f, 9f), dB.GlobalPosition + Vector3.Up);
        P.Lock.Acquire();
        dB.Health.Damage(1000, null); await Frames(3);
        Check(!P.Lock.Locked && P.Lock.LastDrop == "target down", "11. Lock drops when the target goes down", $"drop='{P.Lock.LastDrop}'");
        await WaitAlive(dB);

        // ---- 13: Light Embodiment x3 speed, x3.5 jump, no wall speed loss
        P.Caster.Select(Polarity.Luminous);
        await Place(new Vector3(0, 0.05f, 30), 0f, 10);
        bool emb = await Embody(Polarity.Luminous);
        Check(emb && Near(P.Embodied.SpeedMult, 3f, 0.001f) && Near(P.Embodied.JumpMult, 3.5f, 0.001f) && P.Movement.NoWallSpeedLoss,
            "13. Light Embodiment: x3 move speed, x3.5 jump, no wall speed loss", $"speed x{P.Embodied.SpeedMult} jump x{P.Embodied.JumpMult} noWallLoss={P.Movement.NoWallSpeedLoss}");
        await Place(new Vector3(-30f, 0.05f, -20f), 0f, 10);   // tower south face at z -28
        Input.ActionPress(InputActions.MoveForward);
        float groundSpd = 0f, climbVy = 0f;
        for (int i = 0; i < 120; i++)
        {
            await Frame();
            if (!P.Movement.IsClimbing) groundSpd = Mathf.Max(groundSpd, P.Movement.HorizontalSpeed);
            else climbVy = Mathf.Max(climbVy, P.Velocity.Y);
        }
        ReleaseAll();
        Check(climbVy > groundSpd * 0.9f && climbVy > Constants.WallClimbSpeed * 2f, "13. Light Embodiment runs up walls at full speed (no slow-down on the wall)",
            $"ground {groundSpd:0.0} m/s, climbing {climbVy:0.0} m/s (normal climb {Constants.WallClimbSpeed} m/s)");
        P.Embodied.Deactivate();
        await Frames(60);

        P.Caster.Select(Polarity.Kinetic);
        GameSettings.ResetDefaults();
        await Place(new Vector3(0, 0.05f, 8f), 0f, 10);
    }

    /// <summary>3 (plaza): sprint run-up onto the 6 m outer terrace.</summary>
    async Task PlazaRunUpTest()
    {
        float deg = -3f, a = Mathf.DegToRad(deg);
        var dir = new Vector3(Mathf.Cos(a), 0f, -Mathf.Sin(a));
        float yaw = Mathf.Atan2(-dir.X, -dir.Z);
        int ru0 = P.Movement.RunUpCount;
        float peak = await RunUpAt(dir * 38.5f + Vector3.Up * 0.05f, yaw, dir * 47f);
        Check(P.Movement.RunUpCount == ru0 + 1 && P.GlobalPosition.Y > 5.8f && P.Movement.RunUpVaults > 0,
            "3. Plaza: sprint head-on into the outer terrace + Space = run up onto the 6 m terrace (the max run-up height)",
            $"feet y={P.GlobalPosition.Y:0.00} peak {peak:0.00} at r={Flat(P.GlobalPosition).Length():0.0} m {LastRunUpTrace}");
    }
}
