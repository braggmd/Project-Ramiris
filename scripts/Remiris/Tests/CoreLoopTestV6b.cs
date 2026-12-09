using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Combat;
using Remiris.Core;
using Remiris.Debugging;
using Remiris.Field;
using Remiris.Inventory;
using Remiris.Items;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Skills;
using Remiris.UI;
using Remiris.World;

namespace Remiris.Tests;

public partial class CoreLoopTest
{
    async Task V6Input()
    {
        var inv = P.Inventory; var cb = P.Combat; var c = P.Caster;
        // ---- bindings in one place (PadMap / InputActions)
        bool pad = PadOn(InputActions.Stealth, Godot.JoyButton.RightShoulder) && !PadOn(InputActions.Stealth, Godot.JoyButton.LeftShoulder)
                   && PadOn(InputActions.PolarityRadial, Godot.JoyButton.LeftShoulder) && !PadOn(InputActions.PolarityRadial, Godot.JoyButton.DpadUp)
                   && PadOn(InputActions.LockOn, Godot.JoyButton.RightStick) && !PadOn(InputActions.Duck, Godot.JoyButton.RightStick)
                   && !PadOn(InputActions.HotkeyWheelToggle, Godot.JoyButton.DpadUp) && !PadOn(InputActions.HotkeyRadial, Godot.JoyButton.DpadDown)
                   && !PadOn(InputActions.PolaritySide, Godot.JoyButton.DpadDown)
                   && InputActions.ChargeCancel == InputActions.Stealth;
        bool kb = KeyOn(InputActions.Stealth, Key.Ctrl) && KeyOn(InputActions.LockOn, Key.T) && KeyOn(InputActions.Duck, Key.C) && KeyOn(InputActions.PolarityRadial, Key.R);
        Check(pad && kb && PadMap.Buttons.Count >= 5,
            "v7.4 Pad remap: LB = power wheel, RB = stealth key, R3 = lock-on; D-pad up is not the hotkey wheel and D-pad down is not polarity swap; keyboard Ctrl / T / C / R unchanged",
            $"pad={pad} keyboard={kb}", "input");

        // ---- 5. Tight charge holds indefinitely with no stamina drain; RB / Ctrl tap cancels free
        inv.LoadDebugKit(); c.ResetSets(); cb.SetGuard(Guard.Offense); P.CombatOverride = null;
        await Place(new Vector3(0f, 0.05f, 30f), 0f, 10);
        inv.TwoHand(EquipSlot.LeftHand); await Frames(3);
        P.Stamina.Refill(); await Frames(2);
        int heavy0 = cb.MaulHeavySwings, cancels0 = P.ChargeCancels; float st0 = P.Stamina.Current;
        Input.ActionPress(InputActions.HandRight); await Frames(300);   // 5 s held at max
        bool holding = P.ChargeHeld && cb.MaulCharging && Near(P.Stamina.Current, st0, 0.01f);
        await Tap(InputActions.Stealth, 2);
        bool cancelled = !P.ChargeHeld && P.ChargeCancels == cancels0 + 1;
        Input.ActionRelease(InputActions.HandRight); await Frames(20);
        bool free = cb.MaulHeavySwings == heavy0 && Near(P.Stamina.Current, st0, 0.01f);
        Check(holding && cancelled && free,
            "v6 5. A Tight charge holds indefinitely (5 s here) with no stamina drain at max; a tap of the stealth key (RB / Left Ctrl, t75u) cancels it at no cost (no swing, no stamina)",
            $"held 5 s={holding} cancelled={cancelled} no swing / stamina {st0:0}->{P.Stamina.Current:0}={free}", "combat");
        inv.LoadDebugKit(); await Frames(3);
        // power charge: the same tap cancels without spending energy
        inv.Unequip(EquipSlot.LeftHand); inv.Unequip(EquipSlot.RightHand); c.SetHands(Polarity.Thermal, Polarity.Electrostatic); P.Energy.DebugRefill();
        await Frames(3);
        int casts0 = c.CastsFired; float en0 = P.Energy.Energy;
        Input.ActionPress(InputActions.HandRight); await Frames(30);
        bool charging = c.IsCharging;
        await Tap(InputActions.Stealth, 2);
        Input.ActionRelease(InputActions.HandRight); await Frames(10);
        bool powerFree = charging && c.CastsFired == casts0 && P.Energy.Energy >= en0 - 0.01f;
        // not charging: in combat the tap is a parry (unchanged); T / R3 is lock-on only
        P.CombatOverride = () => true; await Frames(2);
        int pt0 = P.ParryTaps, cc0 = P.ChargeCancels;
        await Tap(InputActions.Stealth, 2);
        bool parry = P.ParryTaps == pt0 + 1 && P.ChargeCancels == cc0;
        P.CombatOverride = null; await Frames(20);
        Check(powerFree && parry,
            "v6 5b. The same tap cancels a POWER charge (no cast, no energy); with nothing charging, the tap in combat stays the parry",
            $"power charge cancelled free={powerFree} parry when not charging={parry}", "combat");

        // ---- double tap = crouch; double tap + hold = prone (pad prone, Oriid)
        await Place(new Vector3(0f, 0.05f, 30f), 0f, 10);
        int dt0 = P.StealthDoubleTaps;
        await Tap(InputActions.Stealth, 2); await Tap(InputActions.Stealth, 2); await Frames(6);
        bool crouched = P.Movement.IsCrouching && !P.ProneLatched && P.StealthDoubleTaps == dt0 + 1;
        await Place(new Vector3(0f, 0.05f, 30f), 0f, 10);
        int pr0 = P.ProneCount;
        await Tap(InputActions.Stealth, 2);
        Input.ActionPress(InputActions.Stealth); await Frames(Mathf.CeilToInt(Constants.ProneHold * 60f) + 6);
        Input.ActionRelease(InputActions.Stealth); await Frames(4);
        bool prone = P.ProneLatched && P.ProneCount == pr0 + 1;
        await Place(new Vector3(0f, 0.05f, 30f), 0f, 5);
        Check(crouched && prone,
            "v6 t75u. Stealth key double tap = crouch; double tap and HOLD the second tap = prone (the pad prone, Oriid)",
            $"double tap crouch={crouched} double tap + hold prone={prone}", "input");

        // ---- R3 / T lock-on with a magnet; a right-stick flick switches to the nearest target that way (cooldown)
        var dl = NewDummy(new Vector3(-2.5f, 0f, 22f)); var dr = NewDummy(new Vector3(2.5f, 0f, 22f));
        await Place(new Vector3(0f, 0.05f, 30f), 0f, 10);
        P.AimAt(new Vector3(0f, 1f, 22f)); await Frames(2);
        await Tap(InputActions.LockOn, 2);
        var first = P.Lock.Target as Node3D;
        var other = first == dl ? dr : dl;
        int sw0 = P.Lock.Switches;
        string dir = other == dr ? InputActions.LookRight : InputActions.LookLeft;
        Input.ActionPress(dir, 1f); await Frames(3); Input.ActionRelease(dir);
        bool switched = P.Lock.Target == other && P.Lock.Switches == sw0 + 1;
        string back = other == dr ? InputActions.LookLeft : InputActions.LookRight;
        Input.ActionPress(back, 1f); await Frames(2); Input.ActionRelease(back);   // inside the cooldown: no flicker
        bool cooled = P.Lock.Switches == sw0 + 1;
        await Frames(Mathf.CeilToInt(Constants.LockSwitchCooldown * 60f) + 2);
        P.Lock.Release("test"); await Frames(2);
        Check(first != null && switched && cooled && Constants.LockMagnetStrength > 0f && Constants.LockSwitchStick > 0.5f,
            "v6 t75u. Lock-on (R3 / T) pulls the view to the target (magnet, PROTOTYPE strength) with light aim assist; a right-stick flick (or hard mouse move) switches to the nearest target that way, with a cooldown so it doesn't flicker",
            $"locked {first?.Name}, flick -> {(switched ? other.Name : "no switch")}, second flick inside cooldown ignored={cooled}", "input");
        dl.QueueFree(); dr.QueueFree();

        int spareUp = P.Energy.SpareMagazines;
        int castsUp = c.CastsFired;
        await JoyButton(Godot.JoyButton.DpadUp, true); await JoyButton(Godot.JoyButton.DpadUp, false); await Frames(2);
        bool dpadUpMag = c.CastsFired == castsUp && !P.Hud.Hotkeys.IsOpen && !P.Embodied.Active
                         && P.Energy.SpareMagazines == spareUp && P.LastMessage.Contains("No healing item");
        await SendAction(InputActions.HotkeyRadial, true); await Frames(2);
        bool zOpen = P.Hud.Hotkeys.IsOpen;
        await SendAction(InputActions.HotkeyRadial, false); await Frames(2);
        bool zClosed = !P.Hud.Hotkeys.IsOpen;
        Check(dpadUpMag && zOpen && zClosed,
            "v7.4 D-pad up does not install a magazine or open the hotkey wheel. Hold Z still opens that wheel",
            $"magazine={dpadUpMag} spare {spareUp}->{P.Energy.SpareMagazines} Z open={zOpen} Z close={zClosed}", "input");
        inv.LoadDebugKit(); c.ResetSets(); await Place(new Vector3(0f, 0.05f, 30f), 0f, 5);
    }


    async Task V6Skills()
    {
        var S = typeof(Remiris.Skills.Skills);
        Remiris.Skills.Skills.Reset();
        var at = Remiris.Skills.Skills.Attrs;
        // tiers + Soul Level + combined value with +N
        bool tiers = Attributes.Tier(9) == 0 && Attributes.Tier(10) == 1 && Attributes.Tier(24) == 1 && Attributes.Tier(25) == 2 && Attributes.Tier(50) == 3 && Attributes.Tier(75) == 4 && Attributes.Tier(95) == 5 && Attributes.Tier(99) == 5 && Attributes.Tier(100) == 6;
        at.Base[Attr.Physical] = 14; at.Temporary[Attr.Physical] = 3; at.Base[Attr.Magical] = 120;
        bool combined = at.Combined(Attr.Physical) == 17 && at.Buff(Attr.Physical) == 3 && at.Combined(Attr.Magical) == 100 && at.SoulLevel == 1 + 4 + 90;
        Remiris.Skills.Skills.Reset();
        Check(tiers && combined,
            "v6 6. Attributes 0-100 shown as ONE combined value with a small +N for buffs (layers internal); Soul Level; tiers I 10-25, II 25-50, III 50-75, IV 75-95, V 95-99, VI 100",
            $"tiers={tiers} combined/+N/clamp/soul={combined}", "skills");
        // XP: air 0.05 / dummy 0.25 / enemy 1.0 / teacher 1.5; main stat boost; dominant hand 1.25 vs off 1.0 (moves at once)
        Remiris.Skills.Skills.Of(Remiris.Skills.Skills.LooseGrip).Learned = true;
        Remiris.Skills.Skills.DominantHand = () => Hand.Right;
        float air = Remiris.Skills.Skills.Award(Remiris.Skills.Skills.LooseGrip, XpSource.Air, Hand.Left);
        float dum = Remiris.Skills.Skills.Award(Remiris.Skills.Skills.LooseGrip, XpSource.Dummy, Hand.Left);
        float en = Remiris.Skills.Skills.Award(Remiris.Skills.Skills.LooseGrip, XpSource.Enemy, Hand.Left);
        float te = Remiris.Skills.Skills.Award(Remiris.Skills.Skills.LooseGrip, XpSource.Teacher, Hand.Left);
        float dom = Remiris.Skills.Skills.Award(Remiris.Skills.Skills.LooseGrip, XpSource.Enemy, Hand.Right);
        float before = Remiris.Skills.Skills.Of(Remiris.Skills.Skills.LooseGrip).Xp;
        Remiris.Skills.Skills.DominantHand = () => Hand.Left;   // swap: the bonus moves at once, earned XP untouched
        float swapped = Remiris.Skills.Skills.Award(Remiris.Skills.Skills.LooseGrip, XpSource.Enemy, Hand.Left);
        bool noRetro = Near(Remiris.Skills.Skills.Of(Remiris.Skills.Skills.LooseGrip).Xp, before + swapped, 0.001f);
        Remiris.Skills.Skills.Attrs.Base[Attr.Physical] = 30;   // +20 over 10 -> x1.4
        float boosted = Remiris.Skills.Skills.Award(Remiris.Skills.Skills.LooseGrip, XpSource.Enemy, Hand.Right);
        Remiris.Skills.Skills.Attrs.Base[Attr.Physical] = 100;   // capped x2
        float capped = Remiris.Skills.Skills.Award(Remiris.Skills.Skills.LooseGrip, XpSource.Enemy, Hand.Right);
        Remiris.Skills.Skills.DominantHand = () => P.Caster.PrimaryHand;
        float u = Constants.XpPerUse;
        bool xp = Near(air, u * 0.05f, 1e-4f) && Near(dum, u * 0.25f, 1e-4f) && Near(en, u, 1e-4f) && Near(te, u * 1.5f, 1e-4f) && Near(dom, u * 1.25f, 1e-4f)
                  && Near(swapped, u * 1.25f, 1e-4f) && noRetro && Near(boosted, u * 1.4f, 1e-4f) && Near(capped, u * 2f, 1e-4f);
        Check(xp, "v6 6. Proficiency XP by target (air 0.05 / dummy 0.25 / enemy 1.0 / teacher 1.5), main-stat boost (+2 %/point over 10, cap x2), dominant hand x1.25 / off hand x1 - swapping moves the bonus at once, no retroactive change",
            $"air {air:0.00} dummy {dum:0.00} enemy {en:0.00} teacher {te:0.00} dominant {dom:0.00} after swap {swapped:0.00} stat+20 {boosted:0.00} capped {capped:0.00} no retro={noRetro}", "skills");
        // in-game: hitting the teacher dummy earns teacher XP through the real swing path
        Remiris.Skills.Skills.Reset();
        foreach (var id in new[] { Remiris.Skills.Skills.LooseGrip, Remiris.Skills.Skills.TightGrip, Remiris.Skills.Skills.DualWield }) Remiris.Skills.Skills.Of(id).Learned = true;
        float Tot() => Remiris.Skills.Skills.Of(Remiris.Skills.Skills.LooseGrip).Xp + Remiris.Skills.Skills.Of(Remiris.Skills.Skills.TightGrip).Xp + Remiris.Skills.Skills.Of(Remiris.Skills.Skills.DualWield).Xp;
        P.Inventory.LoadDebugKit(); await Frames(2);
        var teacher = NewDummy(new Vector3(0f, 0f, 28.6f)); teacher.IsTeacher = true; await Frames(4);
        await Place(new Vector3(0f, 0.05f, 30f), 0f, 8);
        float xp0 = Tot();
        P.Stamina.Refill();
        await Tap(InputActions.HandRight, 2); await Frames(40); if (P.Combat.SwingsStarted == 0 || Tot() == xp0) { await Tap(InputActions.HandLeft, 2); await Frames(40); }
        float gained = Tot() - xp0;
        bool viaTeacher = gained >= Constants.XpPerUse * Constants.XpTeacher * 0.99f;
        teacher.QueueFree();
        Check(viaTeacher && PlayerController.SourceOf(teacher) == XpSource.Teacher,
            "v6 6. A swing that hits the (debug placeholder) teacher dummy earns Teacher XP through the live combat path",
            $"gained {gained:0.00} XP (teacher x{Constants.XpTeacher}) swings {P.Combat.SwingsStarted} learned {Remiris.Skills.Skills.Of(Remiris.Skills.Skills.LooseGrip).Learned} grip {P.CurrentGrip}", "skills");
        // Dual Wield: unlearned = v5.7 values; learned levels raise the dual efficiency hook + tracking
        Remiris.Skills.Skills.Reset();
        var cleaver = ItemDatabase.Get(ItemDatabase.StreetCleaver);
        float e0 = WeaponEfficiency.For(cleaver, Grip.Loose, true), t0 = Remiris.Skills.Skills.DualTracking;
        Remiris.Skills.Skills.Attrs.Base[Attr.Physical] = 12;
        bool learned = Remiris.Skills.Skills.Learn(Remiris.Skills.Skills.DualWield);
        Remiris.Skills.Skills.Of(Remiris.Skills.Skills.DualWield).Xp = Constants.SkillLevelXp[5]; Remiris.Skills.Skills.SyncHooks();
        float e5 = WeaponEfficiency.For(cleaver, Grip.Loose, true), t5 = Remiris.Skills.Skills.DualTracking;
        bool levels = Remiris.Skills.Skills.LevelFor(Constants.SkillLevelXp[1]) == 1 && Remiris.Skills.Skills.IsDiscoveredOnly(3) && !Remiris.Skills.Skills.IsDiscoveredOnly(5)
                      && Near(Remiris.Skills.Skills.Potency(1), 0.6f, 0.001f) && Near(Remiris.Skills.Skills.Potency(5), 1f, 0.001f);
        Remiris.Skills.Skills.Reset();
        Check(Near(e0, 0.75f, 0.001f) && Near(t0, Constants.DualUnskilledTracking, 0.001f) && learned && e5 > e0 && t5 > t0 && levels && Remiris.Skills.Skills.ComboHook == null && Remiris.Skills.Skills.BranchHook == null,
            "v6 6. Dual Wield is a learned skill (needs Physical 12; Agility 12 and Stamina 10 before the 12/09 fold): unlearned keeps the v5.7 dual values; its level raises the dual-efficiency hook and tracking. Levels 1-5 discovered (weaker), 5-10 full. Combos / level-3 branching = hooks only",
            $"unlearned eff {e0:0.00} tracking {t0:0.00}; learned lv5 eff {e5:0.000} tracking {t5:0.00}; levels ok={levels}", "skills");
        // reveal tiers + story lock + the page
        Remiris.Skills.Skills.Reset();
        var tide = Remiris.Skills.Skills.Def("tide"); var chain = Remiris.Skills.Skills.Def("chain_lightning"); var unbind = Remiris.Skills.Skills.Def("unbind"); var ignite = Remiris.Skills.Skills.Def("ignite");
        Remiris.Skills.Skills.Attrs.Base[Attr.Magical] = 26; Remiris.Skills.Skills.Attrs.Base[Attr.Intelligence] = 20;
        var rTide = Remiris.Skills.Skills.RevealOf(tide);       // 50 - 26 = 24 short -> blacked
        var rChain = Remiris.Skills.Skills.RevealOf(chain);     // 35 - 26 = 9 short -> gray
        Remiris.Skills.Skills.Attrs.Base[Attr.Magical] = 31;
        var rChain5 = Remiris.Skills.Skills.RevealOf(chain);    // 4 short -> full
        var rUnbind = Remiris.Skills.Skills.RevealOf(unbind);   // story gate -> locked door
        bool cannot = !Remiris.Skills.Skills.Learn("unbind");
        Remiris.Skills.Skills.StoryUnlocked.Add("teacher_unbind");
        var rUnbind2 = Remiris.Skills.Skills.RevealOf(unbind);
        Remiris.Skills.Skills.StoryUnlocked.Clear();
        Check(rTide == Reveal.Blacked && rChain == Reveal.Grayed && rChain5 == Reveal.Full && rUnbind == Reveal.StoryLocked && cannot && rUnbind2 == Reveal.Full,
            "v6 6 (A-6 / A-7). Reveal: blacked out > 20 points short, gray with attribute marks within 20, full with the name within 5; a story-locked skill shows the locked door even with prerequisites met, until its quest / teacher node opens",
            $"tide {rTide}, chain lightning {rChain} -> {rChain5}, unbind {rUnbind} (learn refused={cannot}) -> {rUnbind2} once found", "skills");
        // the page: SKILLS button, glyph art, grade art, glow loop, door icon
        Remiris.Skills.Skills.Attrs.Base[Attr.Magical] = 26;
        P.PauseUi.Open(); await Frames(2);
        P.PauseUi.SkillsButton.EmitSignal(BaseButton.SignalName.Pressed); await Frames(3);
        var page = P.PauseUi.SkillsUi;
        bool shown = page.IsOpen && page.Shown["unbind"] == Reveal.StoryLocked && page.Glyphs["unbind"].Texture?.ResourcePath == SkillsPage.DoorIcon
                     && page.Shown["tide"] == Reveal.Blacked && page.Names["chain_lightning"].Text.Contains("MAG") && page.Names["ignite"].Text.Contains("Ignite");
        bool glyphs = Remiris.Skills.Skills.Defs.Where(d => d.Glyph != null).All(d => ResourceLoader.Exists(Remiris.Skills.Skills.GlyphPath(d)));
        Remiris.Skills.Skills.Attrs.Base[Attr.Magical] = 31; Remiris.Skills.Skills.Learn("repel"); Remiris.Skills.Skills.Of("repel").Xp = Constants.SkillLevelXp[5];
        bool grade = Remiris.Skills.Skills.GlyphPath(Remiris.Skills.Skills.Def("repel")).EndsWith("repel_master_230.png") && ResourceLoader.Exists(Remiris.Skills.Skills.GlyphPath(Remiris.Skills.Skills.Def("repel")));
        page.Refresh(); page.Select("ignite"); await Frames(2);
        var seen = new HashSet<string>();
        for (int i = 0; i < 30; i++) { await Frame(); seen.Add(page.Glyphs["ignite"].Texture?.ResourcePath ?? ""); }
        bool glow = seen.Count(s => s.Contains("ignite_shift_f")) == 3;
        bool soul = page.SoulLabel.Text.StartsWith("Soul Level") && page.AttrLabels[Attr.Magical].Text.Contains("Magical 31");
        page.Close(); P.PauseUi.Close(); await Frames(2);
        Remiris.Skills.Skills.Reset();
        Check(shown && glyphs && grade && glow && soul,
            "v6 6. Pause > SKILLS page: Soul Level + attributes (combined, +N), skill cards with Framer's Skill Glyphs v1.1 (placeholders), grade art where known (Repel), a 3-frame glow loop on the selected skill, the locked-door icon",
            $"page states ok={shown} all glyph files={glyphs} repel master art={grade} glow frames seen={seen.Count(s => s.Contains("shift_f"))} soul / attr text={soul}", "skills");
    }

    async Task V6Cult()
    {
        SaveFlags.Reset();
        var sd = new SaveData { EarlyPowers = true };
        var back = SaveData.FromDict(sd.ToDict());
        P.DebugUi.SetChildMode(true);
        await Frames(2);
        bool noPowers = !P.PowersAllowed;
        SaveFlags.EarlyPowers = true; bool early = P.PowersAllowed && !DebugSettings.KidHasPowers;
        SaveFlags.EarlyPowers = false; DebugSettings.KidHasPowers = true; bool kid = P.PowersAllowed;
        DebugSettings.KidHasPowers = false;
        P.DebugUi.SetChildMode(false); await Frames(2);
        var og = PrologueDirector.OriginGoals[RunOrigin.Neutral];
        bool table = og.RouteMarkers.Any(m => m.marker == "Goal_Ren_CitadelSpine" && m.route == "Ren") && og.RouteMarkers.Any(m => m.marker == "Goal_Kesh_Dustveil" && m.route == "Kesh") && PrologueDirector.OriginGoals.Count == 1;
        string src = System.IO.File.ReadAllText(ProjectSettings.GlobalizePath("res://scripts/Remiris/AI/PrologueDirector.cs"));
        bool noHard = !src.Contains("name == \"Goal_Ren_CitadelSpine\"");
        Check(back.EarlyPowers && noPowers && early && kid && table && noHard,
            "v6 7. Cult-path hooks: an EarlyPowers flag in the save (separate from the debug KidHasPowers; the kid casts if either is set); the goal check reads the OriginGoals table (route markers), not hard-coded names",
            $"save round trip={back.EarlyPowers} kid no powers={noPowers} EarlyPowers={early} KidHasPowers={kid} table={table} no hard-coded names={noHard}", "saves");
    }

    async Task V6Debug()
    {
        // Dbg: thin layer over F2
        float ts0 = (float)Engine.TimeScale;
        Dbg.TimeScale(0.5f); bool tsOk = Near((float)Engine.TimeScale, 0.5f, 0.001f); Dbg.TimeScale(1f);
        Dbg.God(true); bool godOk = DebugSettings.GodMode; Dbg.God(false);
        var sp = Dbg.Spawn("teacher", new Vector3(5f, 0f, 30f));
        bool spawnOk = sp is TrainingDummy td && td.IsTeacher;
        Dbg.SetState("difficulty", "Easier"); bool setOk = StealthTuning.Mode == Difficulty.Easier; Dbg.SetState("difficulty", "Harsh");
        Dbg.Log("v6_test", 1); bool logOk = Dbg.Logged.Any(l => l.key == "v6_test");
        sp?.QueueFree();
        Check(tsOk && godOk && spawnOk && setOk && logOk,
            "v6 8. Dbg API (Spawn / SetState / Teleport / Give / TimeScale / God / Reset / Log) is a thin layer over the F2 menu actions",
            $"timescale={tsOk} god={godOk} spawn teacher={spawnOk} set={setOk} log={logOk}", "debug");
        // the room
        var room = GD.Load<PackedScene>(DebugRoom.ScenePath).Instantiate<Node3D>();
        var holder = new Node3D(); AddChild(holder); holder.Position = new Vector3(400f, 0f, 400f);
        var roomPlayer = room.GetNodeOrNull("Player");
        bool hadPlayer = roomPlayer != null;
        if (roomPlayer != null)
        {
            room.RemoveChild(roomPlayer);
            roomPlayer.Free();
        }
        bool playerFreed = hadPlayer && room.GetNodeOrNull("Player") == null && !GodotObject.IsInstanceValid(roomPlayer);
        Check(playerFreed,
            "v6 8. The DebugRoom player is removed and freed before the room is parked",
            $"had={hadPlayer} freed={playerFreed}", "debug");
        holder.AddChild(room); await Frames(3);
        bool roomOk = room is DebugRoom dr && dr.Built && room.FindChild("Floor", true, false) is CsgBox3D fl && Near(fl.Size.X, 40f, 0.01f)
                      && room.FindChild("HubPad", true, false) != null && room.FindChild("DuelRing", true, false) != null && room.FindChild("Checkpoint_DbgHub", true, false) != null
                      && room.GetNode("DirtPatches").GetChildCount() >= 2 && room.FindChild("Teacher", true, false) is TrainingDummy { IsTeacher: true };
        // v6.2.1 Muster Yard districts grow around the core (Framer v2.1)
        bool yard = room.FindChild("MusterYard", true, false) != null
                    && room.FindChild("ParkourGym", true, false) != null && room.FindChild("WallRunStrip", true, false) != null
                    && room.FindChild("StealthLane", true, false) != null && room.FindChild("FightingRange", true, false) != null
                    && room.FindChild("PowersYard", true, false) != null && room.FindChild("ElementsAnnex", true, false) != null
                    && room.FindChild("ColdZone", true, false) is TemperatureZone cold && !cold.Hot
                    && room.FindChild("HotZone", true, false) is TemperatureZone hot && hot.Hot
                    && room.FindChild("MetronomeWardenPad", true, false) != null
                    && room.FindChild("Checkpoint_DbgParkour", true, false) != null
                    && room.FindChild("DensityLabOutline", true, false) != null;
        holder.QueueFree(); await Frames(2);
        bool f2 = P.DebugUi.Buttons.ContainsKey("debugroom") && P.DebugUi.Buttons.Keys.Count(k => k.StartsWith("scn_")) == 3;
        Check(roomOk && f2,
            "v6 8. Script-generated 40 x 40 m DebugRoom (1 m grid floor, hub pad, duel ring with 2 m ticks, dirt patches, teacher dummy) reachable from F2, which also plays the 3 scenarios",
            $"room={roomOk} F2 buttons={f2}", "debug");
        Check(yard,
            "v6.2.1 Muster Yard (Oriid greenlit): Framer v2.1 districts on DebugRoom anchors — Parkour Gym (with adult wall-run strip), Stealth Lane, Fighting Range + metronome Warden (3.2,-9), Powers Yard, Elements Annex (temp box); Density Lab outline only; hub/duel checkpoints kept",
            $"yard={yard} hub=(0,8) duel=(0,-8) +z=north", "debug");
        // live: anchors + adult wall-run strip size; kid still ParkourLocked (no run-up)
        var room2 = GD.Load<PackedScene>(DebugRoom.ScenePath).Instantiate<Node3D>();
        var hold2 = new Node3D(); AddChild(hold2); hold2.Position = new Vector3(500f, 0f, 500f); hold2.AddChild(room2); await Frames(6);
        var hubM = room2.FindChild("Checkpoint_DbgHub", true, false) as Node3D;
        var duelM = room2.FindChild("Checkpoint_DbgDuel", true, false) as Node3D;
        var strip = room2.FindChild("WallRunStrip", true, false) as CsgBox3D;
        var mw = room2.FindChild("MetronomeWardenPad", true, false) as Node3D;
        float hubZ = hubM?.Position.Z ?? -99f, duelZ = duelM?.Position.Z ?? 99f, mwX = mw?.Position.X ?? -99f, mwZ = mw?.Position.Z ?? -99f;
        var stripSize = strip?.Size ?? Vector3.Zero;
        bool coords = hubM != null && duelM != null && Near(hubZ, 8f, 0.05f) && Near(duelZ, -4f, 0.05f)
                      && hubZ > 0f && duelZ < 0f   // +z = north: hub north of origin, duel south
                      && mw != null && Near(mwX, 3.2f, 0.05f) && Near(mwZ, -9f, 0.05f)
                      && strip != null && Near(stripSize.Y, Constants.MusterWallRunStripHeight, 0.01f) && Near(stripSize.Z, Constants.MusterWallRunStripLength, 0.01f)
                      && Mathf.IsEqualApprox(DebugRoom.HubPos.Z, 8f) && Mathf.IsEqualApprox(DebugRoom.DuelPos.Z, -8f);
        hold2.QueueFree(); await Frames(2);
        Check(coords,
            "v6.2.1 Muster Yard anchors (Duke MY-4): +x east +z north → Position(x,0,z); Hub (0,8) north of origin, Duel (0,-8)/DbgDuel south; metronome Warden at (3.2,-9); adult wall-run strip 4.5x12 m in Parkour Gym",
            $"hub.z={hubZ:0.00} duel.z={duelZ:0.00} warden=({mwX:0.0},{mwZ:0.0}) strip={stripSize}", "debug");
        var ids = ScenarioRunner.AllIds().ToList();
        bool scen = ids.Contains("parry_window_harsh") && ids.Contains("grab_escape_miss_then_hit") && ids.Contains("rock_noise_10m")
                    && ids.All(id => ScenarioRunner.Load(id) is { } d && d.ContainsKey("steps") && d.ContainsKey("tags"));
        bool docs = FileAccess.FileExists("res://AGENTS.md") && FileAccess.FileExists("res://CODEMAP.md") && ResourceLoader.Exists(ScenarioRunner.ScenePath);
        Check(scen && docs && TagOn("debug"),
            "v6 8. Headless ScenarioRunner (res://debug/ScenarioRunner.tscn -- --scenario <id> / --tag <name>) with JSON scenarios (spawn / set / wait / input / expect): parry_window_harsh, grab_escape_miss_then_hit, rock_noise_10m; Check(tag) + -- --tag filter; AGENTS.md + CODEMAP.md",
            $"scenarios={string.Join(",", ids)} docs={docs}", "debug");
    }

    async Task V6Hud()
    {
        bool hideWas = RemirisHud.HideVitals;
        RemirisHud.HideVitals = true;
        P.CombatOverride = () => true;
        await Frames(2);
        string wanted = string.Join(",", P.Hud.WantedPrompts().Select(p => p.label));
        string active = string.Join(",", P.Hud.ActivePrompts);
        bool parry = P.InCombat && !P.Hidden && wanted.Contains("Parry") && active.Contains("block");
        P.CombatOverride = null;
        RemirisHud.HideVitals = hideWas;
        Check(parry, "the combat parry prompt still shows while the vitals stack is hidden",
            $"prompts=[{wanted}] active=[{active}]", "hud");
        bool pips = RemirisHud.EffPips(0.69f) == 0 && RemirisHud.EffPips(0.70f) == 1 && RemirisHud.EffPips(0.89f) == 1 && RemirisHud.EffPips(0.90f) == 2 && RemirisHud.EffPips(1.04f) == 2 && RemirisHud.EffPips(1.05f) == 3;
        var inv = P.Inventory; inv.LoadDebugKit(); P.Caster.ResetSets();
        await Place(new Vector3(0f, 0.05f, 30f), 0f, 10);
        bool minimal = P.Hud.ActivePrompts.Count == 0 && !P.Hud.EffPipsL.Visible && !P.Hud.DodgeRadial.Visible;
        P.Hud.Picker.Open(Hand.Right); await Frames(2);
        bool pipShown = P.Hud.EffPipsL.Visible && P.Hud.PipsLeft == RemirisHud.EffPips(WeaponEfficiency.For(P.HeldIn(Hand.Left).Def, P.CurrentGrip, P.DualWielding));
        P.Hud.Picker.Close(); await Frames(2);
        inv.TwoHand(EquipSlot.LeftHand); await Frames(2);
        Input.ActionPress(InputActions.HandRight); await Frames(20);
        bool cancelPrompt = P.Hud.ActivePrompts.Any(p => p.StartsWith("cancel"));
        await Tap(InputActions.Stealth, 2); Input.ActionRelease(InputActions.HandRight); await Frames(5);
        inv.LoadDebugKit(); await Frames(2);
        Input.ActionPress(InputActions.MoveLeft); await Tap(InputActions.Dodge, 2); Input.ActionRelease(InputActions.MoveLeft); await Frames(2);
        bool radial = P.Hud.DodgeRadial.Visible && P.Hud.DodgeRadial.FillMode == (int)TextureProgressBar.FillModeEnum.Clockwise && P.Hud.DodgeRadial.Value > 0;
        P.GiveRocks(3); await Frames(2);
        inv.EquipTo(inv.Items.First(i => i.Item.Def.Id == ItemDatabase.DebrisRock).Item, EquipSlot.LeftHand); await Frames(2);
        int r0 = P.Rocks; bool stack = P.Hud.StackText.Visible && P.Hud.StackText.Text.EndsWith($"x{r0}");
        var dpad = new[] { "Dup", "Ddown", "Dleft", "Dright" }.All(b => ResourceLoader.Exists($"res://textures/hud/hud_glyph_xbox_{b}.png") && ResourceLoader.Exists($"res://textures/hud/hud_glyph_ps_{b}.png"));
        inv.LoadDebugKit(); await Frames(2);
        Check(pips && minimal && pipShown && cancelPrompt && radial && stack && dpad,
            "v6 9. HUD v3.3.1: light-plate D-pad icons, efficiency pips (<0.70 = 0, 0.70-0.89 = 1, 0.90-1.04 = 2, 1.05+ = 3) while a wheel / inventory is open, dodge cooldown as an engine radial mask, live stack-count text, minimal default HUD with prompts only when relevant (e.g. RB cancel while charging)",
            $"pip rule={pips} minimal={minimal} pips on wheel={pipShown} cancel prompt={cancelPrompt} radial={radial} stack text='{P.Hud.StackText.Text}' D-pad art={dpad}", "hud");
    }
}
