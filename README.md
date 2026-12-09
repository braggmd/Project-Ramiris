# Ramiris

Engine pin: Godot 4.7.2 .NET / C# (`RemirisTest.csproj`, `scripts/dev/setup.sh`). The editor project name is the v7.4 core-loop test. The window title comes from `GameTitle` (working title plus the WS0 build stamp). Sections below are the version history, newest first.

v9 art swap (DRAFT): the proxy models are fetched, not committed. Run `tools/fetch_proxy_art.sh`, then `godot --headless --path . --import` (see `docs/art_swap.md`).

# Ramiris — Core-Loop Test Run v6.1 "Power Selector" (Godot 4.7.2 .NET / C#)

v6.1 is built on v6. The v6 notes follow below.

## What's new in v6.1
| Item | What it does |
|---|---|
| **Framer's power selector (wheel option A)** | Framer's 600 px wheel parts, drawn at 420 px: the base, a faint rim tint in each power's colour, and the selection wedge (rotated to the hovered slot). Each slot has a medallion with the Elder Futhark option-A icon and its hotkey number, and the centre shows the power's name and role. Radiant is on top, Thermal on the left, Gravitic on the right and Aqua alone at the bottom. |
| **Slot and hotkey order** | Clockwise from the lower left: 1 Hoarfrost, 2 Pyre, 3 Dawnlight, 4 Volt, 5 Thrum, 6 Draw, 7 Aqua. **Power hotkeys 1-7 now default to this order** (8-9 are free). The scroll step follows the same order. |
| **Icons** | Hoarfrost, Aqua, Volt and Draw use the recoloured set; Pyre, Dawnlight and Thrum use the pass-2 Futhark set. No RemirisScript is used. Skill glyphs stay v1.1 placeholders. |
| **Palette** (one table, `Shared/PolarityVisuals.cs`, for both HUD and VFX) | Hoarfrost #EAF4FF, Aqua **#245CDC** (was #2F8FBF), Volt #C77DFF with a **#F2E6FF white-hot core** (Volt bolts and arcs now draw a white core inside the violet), Draw #2A1A4A fill with a #6B4FA8 glow, Pyre #E0442A, Dawnlight #FFE296, Thrum #3FE0B0. The status tints follow too: Charged #C77DFF, Stunned #F2E6FF. |
| **Combo glyphs** (Oriid, placeholders) | Framer's combo glyph sample v1 (420 px in game; the 840 px files are kept in `art_source/v61/combos`). **Cutting Rush** (Slash + Flash Step) is a placeholder skill combo: neither skill exists yet, so it only shows on the Skills page and is unlocked by debug (`Dbg.SetState("combo.unlock","cutting_rush")`). **Plasma burst** (Pyre + Volt) and **Storm well** (Volt + Draw) are cross reactions, and **Steam Veil** (Aqua + Pyre) is a sync. A glyph pops up (and is logged) when a reaction fires, and all four sit in a COMBOS & REACTIONS row on the Skills page. WB-G5 is still open. |

## v6.1 deviations from the mock and judgement calls
1. **Draw's colours.** The VFX and slot tint use the #6B4FA8 glow as Draw's main colour; #2A1A4A is the fill and the gravity well's core. A #2A1A4A primary would make Draw's effects invisible on dark ground.
2. **Hover hint.** The hint text under the wheel and the L / R hand tags next to the medallions are kept from v6. They are not on the mock.
3. **Fonts.** The centre text uses the game's Cinzel font, and the numbers are drawn at runtime. The medallions are drawn in code to match the mock, because the zip has no medallion layer.
4. **Selection wedge.** On a gamepad, the selected slot gets Framer's wedge at 30 % when nothing is hovered.
5. **Default hotkeys.** Power hotkeys default to 1-7 at start. In v6, all hotkeys started empty.

---

# Ramiris — Core-Loop Test Run v6 (Godot 4.7.2 .NET / C#)

v6 is built on v5.7. Every new number is a **PROTOTYPE** placeholder in `Shared/Constants.cs` (v6 block). Agents should read `AGENTS.md` and `CODEMAP.md`.

## What's new in v6
| Item | What it does |
|---|---|
| **Overload seal off** | `FeatureFlags.OverloadSeal = false`. The seal and overload HUD rows are hidden, and casting is never sealed. The code stays behind the flag. |
| **Aqua, the 7th power** | Colour #2F8FBF (v6.1: #245CDC), using Framer's art. It sprays water (14 m), applies a timed **Wet** (12 s), puts out burns and smoulder, and gives a small shove and splash. It takes the 7th wheel slot. |
| **Six Aqua reactions** (placeholders pending **WB-G11**) | **Steam Veil** (Pyre + Aqua): a cloud that blocks sight and scalds lightly. **Black Ice** (Hoarfrost + Aqua): an ice sheet where enemies slip and slow, and Wet targets freeze. **Conductive Surge** (Volt + Aqua): a longer chain through Wet targets, water and mud. **Prism Mist** (Dawnlight + Aqua): dazzles and briefly reveals hide spots and items. **Maelstrom** (Draw + Aqua): a whirlpool pull that also wets. **Breaker Wave** (Thrum + Aqua): knockback plus Wet. Wet also widens Volt arcs (×1.6). |
| **Mud** | Aqua on a dirt patch (two in the yard, two in the DebugRoom) makes mud. Mud slows walkers by 7.5 % (player and enemies). It dries at a rate set by the ambient temperature, does not dry while it is raining or for 3 s after the last spray, and fire (Pyre) dries it at once. |
| **Charge and cancel** | A Tight (maul) charge or a power charge can be held forever with no stamina drain once full. Tapping the **stealth key** (RB / Left Ctrl) cancels it with no swing, no stamina cost and no energy cost. The tap is used up, so it does not also parry. |
| **Pad remap (Oriid t75u)** | LB = power wheel. **RB**: in combat, tap = parry and hold = block; tap while charging = cancel; double tap = crouch (the quiet move); double tap and hold = prone. Reversed by Oriid direct, Nov 14, 2026. **R3 = lock-on**, with a magnet, light aim assist and a stick flick to switch targets. **D-pad up = hotkey wheel toggle.** All pad bindings live in `Core/PadMap.cs`. |
| **Offense / Defense stance removed** (Oriid) | The stance toggle and its HUD are gone. Holding RB / Ctrl in combat is the block (×0.25 damage). |
| **Skills and attributes** | 7 attributes (0-100) with base, permanent and temporary layers, shown as one value with a small **+N**. Soul Level, and tiers I-VI. XP depends on the target (air 0.05, dummy 0.25, enemy 1.0, teacher 1.5) and gets a main-stat bonus. The dominant hand earns ×1.25; the bonus moves at once when you swap hands. Skill levels 1-5 are "discovered" (weaker) and 5-10 are full. **Dual Wield** is a learned skill that raises dual efficiency and lock tracking. **A-6 reveal**: blacked out when more than 20 points short, gray with attribute marks within 20, full name within 5. **A-7**: a story-locked skill shows a locked door. Combos and level-3 branching exist only as hooks. |
| **Skills page** | Pause → **SKILLS**. It shows Soul Level, the attributes and skill cards using Framer's **Skill Glyphs v1.1** (placeholders). Grade art appears where it exists (Repel). The selected skill plays a 3-frame glow loop. |
| **Cult hooks** | An `EarlyPowers` save flag (`early_powers`). The kid can cast if either it or debug KidHasPowers is set. Route markers come from the `OriginGoals` table (Ren and Kesh), not from hard-coded names. |
| **Debug Room, phase 1** | A `Dbg` API (Spawn, SetState, Teleport, Give, TimeScale, God, Reset, Log). A 40 × 40 m script-built **DebugRoom** (F2 → Debug Room) with a grid floor, hub pad, duel ring, dirt patches, a teacher dummy and a reset pillar. A headless **ScenarioRunner** runs JSON scenarios: `parry_window_harsh`, `grab_escape_miss_then_hit` and `rock_noise_10m`. Checks are tagged and can be filtered with `-- --tag <name>`. |
| **HUD v3.3.1** (no in-world health) | Light-plate D-pad icons. Efficiency pips while a wheel or the inventory is open (<0.70 = 0, 0.70-0.89 = 1, 0.90-1.04 = 2, 1.05+ = 3). The dodge cooldown is an engine radial mask. Live stack-count text. The default HUD is minimal, and prompts appear only when relevant (cancel, switch, block, pick). |
| **"Sync"** | A two-handed reaction is now called a **sync** everywhere in the UI ("SYNC: Steam Veil"; the fallback is "Sync burst"). |

Not done, per the brief: pad hotkeys, a pad left-power button, the rune font and in-world health.

## Controls (v6 — adult and kid use the same scheme)
| Action | Keyboard / mouse | Xbox pad (PS) |
|---|---|---|
| Left hand slot (weapon / power / item) | **LMB** | **LT** |
| Right hand slot | **RMB** | **RT** |
| **Context key**: in combat **tap = parry** and **hold = block**; **tap while a weapon or power charge is held = cancel (free)**; **double tap = crouch** (the quiet move); **double tap and hold = prone**; while aiming a rock = cancel the throw; mid-grab = the skill check. Reversed by Oriid direct, Nov 14, 2026. | **Left Ctrl** | **RB** (R1) |
| Lock-on (magnet + light aim assist); **flick the right stick / move the mouse hard toward another target = switch** | **T** | **R3** |
| Crouch (tap, toggle) / prone (hold 0.4 s) | **C** | — (double tap RB) |
| Slide dodge: tap + direction (no direction = backstep) | **Q** | **B** |
| Two-hand the weapon in that hand | hold **Q** + LMB / RMB | hold **B** + LT / RT |
| Inventory | **Tab** | **Y** |
| Use (reload, pick up) | **E** | **X** |
| Jump / mantle / wall catch / wall kick | **Space** | **A** |
| Sprint | **Shift** | **L3** |
| Power wheel (hover + LMB / RMB = that hand; hover + 1-9 = hotkey) | hold **R** | hold **LB** (L1) |
| **Hotkey wheel**: on pad, **D-pad up toggles** (press = open, press again = close; A / RT picks and closes); D-pad down hold also still works | hold **Z** | **D-pad up** (toggle) / hold **D-pad down** |
| Polarity swap | **MMB** / **G** | **D-pad left** |
| Embodied | **F** | **D-pad right** |
| Hotkeys 1-9 | **1-9** | none (skipped in v6) |
| Step the right hand's power (Alt = left) | mouse wheel | — |
| Pause (→ **SKILLS**) / settings / debug menu / debug HUD / help | Esc / F4 / F2 / F3 / H | Start |

Changes from v5.7: the pad Context button moved LB → **RB**; lock-on moved RB → **R3**; pad crouch moved from R3 to an RB double tap; the power wheel moved D-pad up → **LB**; D-pad up is now the hotkey wheel toggle; the Offense / Defense toggle is removed. **If you rebound keys in F4 on v5.7, clear `user://bindings.cfg` (F4 → Reset)**, because saved overrides can bring back the old pad layout.

## PROTOTYPE numbers (v6, `Shared/Constants.cs`)
| Constant | Value | Meaning |
|---|---|---|
| `AquaRange` / `AquaSprayRadius` | 14 m / 1.6 m | spray reach, wet radius |
| `AquaDamageMin/Max`, `AquaPushMin/Max` | 2-6 / 1.5-5 m/s | splash damage, shove |
| `WetDuration` | 12 s | Wet from Aqua (puddle Wet stays permanent) |
| `WetArcRangeMult` | ×1.6 | Volt chain reach through Wet hosts, water and mud |
| `SteamVeil*` | r 4.5 m, 8 s, 2 dmg/s | |
| `BlackIce*` | r 4 m, 8 s, ×0.6 speed, slips 2.5 m/s every 0.9 s | |
| `ConductiveSurgeChainMult` | ×1.75 | |
| `PrismMist*` | r 5 m, 4 s | |
| `Maelstrom*` | r 4.5 m, 3 s, pull 6 m/s | |
| `BreakerWave*` | r 5 m, push 9 m/s, 6 dmg | |
| `MudSlowMult` | ×0.925 | 7.5 % slower |
| `MudDryRatePer10C` / `MudMinDryRate` | 0.02 / 0.005 wetness per s | 20 °C ≈ 25 s to dry |
| `MudStillWetHold` / `MudAt` / `DefaultAmbientC` | 3 s / 0.35 / 20 °C | |
| `XpAir/Dummy/Enemy/Teacher` | 0.05 / 0.25 / 1.0 / 1.5 | XP multiplier by target |
| `XpPerUse` | 10 | |
| `XpStatBonusPerPoint` / `Cap` | +2 % per point over 10 / ×2 | |
| `XpDominantHand` / `XpOffHand` | ×1.25 / ×1.0 | |
| `SkillLevelXp` | 0,10,30,60,100,150,220,300,400,520,660 | XP needed for levels 0-10 |
| `SkillDiscoverMax` / `DiscoveredPotencyAt1` | 5 / 0.6 | |
| `RevealBlackGap` / `RevealFullGap` | 20 / 5 points | A-6 reveal tiers |
| `DualSkillFactorPerLevel` / `DualTrackingPerLevel` | +3 % / +0.05 | |
| `AttributeStart` | 10 | |
| Skill requirements (Dual Wield AGI 12 + STA 10; Chain Lightning ATT 35; Tide ATT 50; …) | see `Skills.Defs` | placeholders |
| `DebugRoomSize` / `DuelRingRadius` | 40 m / 6 m | |
| `PipOne/Two/Three` | 0.70 / 0.90 / 1.05 | |
| `LockMagnetStrength` / `LockAimAssist` | ×1.0 / 20 % | |
| `LockSwitchStick` / `LockSwitchMousePx` / `Window` / `Cooldown` | 0.8 / 120 px / 0.15 s / 0.35 s | |
| `StealthDoubleTapWindow` | 0.3 s | |

## v6 judgement calls
1. Aqua is a new pair (W) and the 7th wheel wedge with no family label. Aqua's Wet is timed (12 s), and puddle Wet stays permanent.
2. Reaction effects are my placeholders until WB-G11 lands.
3. Mud forms only on DirtPatch ground, not on concrete.
4. Charge-cancel covers every weapon and power charge. The cancel tap is used up, so it does not parry.
5. Double-tap crouch works only out of combat (in combat a tap is the parry). Prone on pad is double tap and hold (Oriid).
6. The block uses the old `DefenseBlockMult` (×0.25). The Defense stance's speed and movement multipliers are gone with the stance.
7. **D-pad down hold still opens the hotkey wheel** alongside the D-pad up toggle. In toggle mode, A / RT / LMB picks, and a second D-pad up closes without picking.
8. Lock switching picks the screen-nearest target within 60° of the flick direction. Magnet ×1.0; aim assist = 20 % mouse-yaw damping.
9. Soul Level = 1 + attribute points spent above the start values (SK-N22 is open).
10. Grades by level: novice 1-4, master 5-9, legendary 10 (SK-N7 is open).
11. A story lock shows the door even when the skill would be blacked out (SK-N26 is open).
12. A glow is generated in code where Framer has no frames. The locked-door icon is procedural. The RB / R1 prompt plates are composited from Framer's v3.3 glyphs.
13. XP: each swing gives Air XP, plus XP for the target on a hit. Dual wield alternates hands for the hand multiplier.
14. Scenarios run in the plaza or the DebugRoom. `rock_noise_10m` uses kid mode (rocks in the off hand).

---

# Remiris — Core-Loop Test Run v5.7 "Demo Notes" final (Godot 4.7.2 .NET / C#)

*v5.7 final = v5.7 part 1 plus Oriid's controller + combat rework: one hand-slot scheme for adults and the kid, the
context button (stealth / parry / Offense-Defense), the Loose / Tight grips replacing the four stances, slide dodge,
two-handing with a stash, crouch / prone, hotkeys 1-9 + a hotkey wheel, rocks for everyone, lamps that break from any
damaging hit, and F2 child-mode options. Build: `Remiris_CoreLoopTest_Windows_v5.7_Demo_Notes.zip`.
Everything below this section is the older README (part 1 first).*

Automated test: **409 / 409 passed** (part 1 was 395; 14 new v5.7-final checks plus the reworked older checks:
stances -> guard / grip, power sets -> hands, crouch holds -> taps, rock limit 3 -> 10, kid sword / block / parry on the new
buttons, the maul held one-handed, the Alt-casting stopgap retired). `-- --v57-only` runs just the v5.7 block.

## Controls (v5.7)
Replaced by the **v6 controls table** at the top of this file.

## Combat (v5.7 final)

- **Grips (canon):** **Loose** = one-handed, including **dual wield** (two different weapons): each trigger is a **light**
  attack — tap = quick light, hold = charged light. **Tight** = two-handed: **LT = light** (the old maul combo, now every
  weapon's Tight moveset), **RT = heavy**, both chargeable. Charge time = the shared power charge time (1.0 s); under
  15 % charge a heavy does **×0**. Grip names live in one place: `Combat/Grips.cs` (`GripNames`).
- **Guard:** **Offense** (start) = the current attack style. **Defense** = take less damage, block better, attack
  slightly slower for the same damage, move faster backward / sideways and slightly slower forward. It stays on until you
  toggle it back.
- **Efficiency** (`WeaponEfficiency.Table`) multiplies damage; below 1.0 it also slows the swing (×(2 − eff)).
  Efficiency = grip table × skill factor (`IWeaponSkillFactor`, a per-proficiency skill level that defaults to **0 =
  unskilled**; the skill plan doc's grip × grade × requirement × armour load plugs in there).
- **Dual wield is a skill (Oriid canon), but there is no skill or XP system yet.** v5.7 uses the **unskilled** dual-wield
  values: less damage, slower swings and worse control (a locked-on dual-wield swing only turns halfway to the target).
  The exception stays: a **dual-wielded heavy hammer still beats a single one-handed hammer**. **Plan (not built):** XP
  comes from use — very little against nothing, more against a dummy, the most against enemies or a teacher — and a
  proficiency stat will add a bonus to XP gain later.

| Weapon | Loose (1H) | Tight (2H) | Dual wield (unskilled) |
|---|---|---|---|
| Street Cleaver | 1.00 | 1.10 | 0.75 |
| Guard Flechette | 1.00 | 1.05 | 0.70 |
| Shadow Needle | 1.00 | 0.90 | 0.80 |
| Iron Maul | **0.55** (poor one-handed) | 1.00 | **0.70** (> 0.55) |
| Knight's Sword | 1.00 | 1.10 | 0.75 |
| (other blunt / other) | 0.55 / 1.00 | 1.00 / 1.10 | 0.70 / 0.75 |

- **Equip rule:** equipping from the inventory (or a hotkey) always puts a weapon in **one** hand (Loose). Tight only
  comes from hold B / Q + that hand's trigger; the other hand's weapon is stashed on the player and comes back when you
  toggle back. Equipping something else ends the Tight grip first.
- **Hand rule for hotkeys:** weapons and powers go to the **dominant** hand (the *Primary hand* setting, Right by
  default); usable items (rocks) go to the **off** hand so a hotkeyed rock never drops your weapon; consumables are used.
  Putting a power in a hand (wheel click or hotkey) **stows** that hand's item to the grid.
- A hand **casts its power only while its slot is empty** (and it is not two-handing).
- **Rocks:** a stackable usable item, **one stack of 10** (adults and the kid), held in a hand slot. Hold the trigger
  = aim with the arc preview, release = throw (5 damage on a direct hit + the canon 10 m noise), LB / Ctrl while aiming
  = cancel (rock kept). E / X picks one up into the hand stack.
- **Lamps break from any damaging hit** — a weapon swing, a rock, or a power (Dawnlight's mend excluded; combos and area
  hits break lamps within 1 m / 2 m of the impact). The canon lamp-break noise is unchanged.

## The kid (Prologue)

- Same scheme: the **knight's sword goes in the right hand** (RT / RMB swings it, canon blade numbers); rocks go in the
  off / left hand. **Block / parry = the context button**: tap LB / Ctrl as a lunge lands = parry (canon windows 0.2 s
  Harsh / 0.3 s Easier); hold 0.5 s = Defense, keep holding = block. The blade tutorial counts as combat and its cards
  say so.
- No powers and no magazines by default. **F2 › Child mode options:** **Kid has powers** (off by default) and **Kid
  adult parkour** (off by default; wall run / catch and the adult ledge reach for the kid body).
- **Grab skill check (my call):** **LB / Left Ctrl or F / D-pad right** (edge-triggered, as before). LB is the kid's
  main "react" button, and F / D-pad right is free for the kid because it has no Embodied.

## Placeholder numbers (PROTOTYPE, `Shared/Constants.cs` v5.7 block unless noted)

| Constant | Value | Meaning |
|---|---|---|
| `GuardToggleHold` | 0.5 s | hold in combat: Offense → Defense |
| `GuardToggleBackHold` | 1.2 s | hold in combat: Defense → Offense (longer, so a normal block hold keeps Defense) |
| `DefenseSwingSpeed` | ×0.85 | Defense swing speed (same damage) |
| `DefenseIncomingMult` | ×0.70 | damage taken in Defense |
| `DefenseBlockMult` | ×0.25 | extra multiplier while guarding (Defense + hold) |
| `DefenseForwardMult` / `DefenseBackSideMult` | ×0.90 / ×1.20 | Defense movement forward / back + sideways |
| `DodgeTapMax` | 0.25 s | B / Q released within this (and no trigger) = dodge |
| `DodgeSpeed` / `DodgeTime` | 9 m/s / 0.28 s | slide |
| `DodgeIFrames` | 0.30 s | invulnerable |
| `DodgeStamina` / `DodgeCooldown` | 20 / 0.15 s | cost, gap between dodges (grounded only) |
| `ProneHold` | 0.4 s | R3 / C hold = prone |
| `ProneHeight` | 0.55 m (clamped: adult 0.83, kid 0.61) | prone collider |
| `ProneSpeedFactor` | ×0.30 walk | crawl speed |
| `StealthTuning.ProneVisibility` / `CrouchVisibility` | ×0.25 / ×0.5 | sight range + sight rate. Reversed by Oriid direct, Nov 14, 2026. |
| `StealthTuning.ProneSensePoint` / `ChildProneSensePoint` | 0.3 m / 0.25 m | eye-line target height while prone |
| `LightChargeMin` / `LightChargeMaxMult` | 15 % / ×1.5 | charged light: under 15 % = normal ×1.0, linear to ×1.5 |
| `DualUnskilledTracking` | 0.5 | an unskilled dual-wield swing turns this fraction toward the lock target |
| Efficiency table | see above | grip × skill (level 0) |
| `HotkeyCount` | 9 | |
| `RockStackMax` (= `StealthTuning.RockCarryMax`, was 3) | 10 | |
| `RockDamage` | 5 | direct rock hit |
| `PowerLampBreakRadius` | 1.0 m (combos ×2) | lamps broken around a damaging power impact |

Canon numbers unchanged: parry window 0.2 s Harsh / 0.3 s Easier, Warden 260 HP / 52 per blade hit, 2× counter,
corruption 0.80 for 3 s, the Tight heavy curve (×0.75 at 15 % → ×2.25 full), lamp-break noise.

## Judgement calls

1. **Defense hold vs guard hold:** Offense → Defense at 0.5 s, but Defense → Offense needs 1.2 s, so an ordinary guard
   hold in Defense never flips you back by accident.
2. **"In combat"** = locked on, or any enemy in Chase / Circle / Approach / Windup / Strike / Recover targeting you (the
   blade tutorial also counts). Outside that LB is always the stealth hold.
3. **Light attacks fire on trigger release** (so a hold can charge). A release under 15 % charge is the normal quick light.
4. **Equip is always one-handed**; Tight only via hold B / Q + trigger (stash restored on the way back).
5. **Crouch visibility stays ×1.0** (prone ×0.5 + a lower sense point) so every older stealth rule is unchanged.
6. **Rock carry = one stack of 10** (was 3); the first rocks you pick up go straight into a free off hand.
7. **Mouse wheel repurposed** to step the right hand's power (Alt = left); Q / Z freed and reused (dodge, hotkey wheel).
8. **Hotkey hand rule:** weapons + powers → dominant hand, rocks → off hand, consumables → used.
9. **Kid grab skill check** on LB / Ctrl and F / D-pad right (see above).
10. **Lock-on for the kid** is allowed now (same scheme).
11. **Dual wield** counts only for two *different* weapons in the two hands; the unskilled values are the defaults.

## Conflicts / problems to flag

- **No pad hotkey config yet** (as asked): on a pad the hotkeys are only reachable through the hotkey wheel.
- **Pad has no "Alt"**: on a pad the wheel can't step the left hand's power; use the power wheel (LT click) instead.
- **Kid blocking needs the Defense toggle first** (hold LB 0.5 s), which is slower than the old instant block; the
  parry tap is instant. If that feels bad in the Prologue, the kid could start in Defense.
- **Broken lamps keep their collider**, so a thrown rock can still clip a broken lamp head (it just lands).
- The Tight light charge reuses the light-charge curve (×1.5 max). The heavy keeps the canon ×2.25.

## New screenshots

`v5.7_06_rock_trajectory.png` (arc + landing ring), `v5.7_07_hotkey_radial.png`, `v5.7_08_crouch_vs_prone.png`,
`v5.7_09_defense_guard_hud.png`; the older v5.7 shots were regenerated on the new HUD.

---

# v5.7 "Demo Notes" part 1 (Godot 4.7.2 .NET / C#)

*v5.7 = v5.6 plus part 1 of Oriid's demo-playthrough notes: a true vault / wall catch, bounce-away from it, a Save
menu without the checkpoint row, powers out of the inventory (no Remiris Focus), click-to-assign on the power wheel,
free power mixing with three player-set pairs, the mouse-wheel pair-cycle fix and a movement / melee feel pass.
Build: `Remiris_CoreLoopTest_Windows_v5.7_Demo_Notes.zip`. Plaza layout unchanged; enemy pack AI is not in this build.
Everything below this section is the older README.*

Automated test: **395 / 395 passed** (v5.6 was 366; 28 new v5.7 checks incl. 8 for Oriid's answers; older checks updated where the notes changed a rule:
the Focus items, the Save screen rows, the locked pairs, the version). `-- --v57-only` runs just the v5.7 block (~5 s).

## What's new in v5.7 (part 1)

| Item | What it does |
|---|---|
| **1. Vault / wall catch** (`ParkourMovement`) | Jump first, then **press Jump toward a wall while in the air** (holding forward): the **feet catch** (you stick, flush to the wall), **slow steps up**, then you **grapple over the top** (mantle). Works from a **sprint** too (jump before the run-up reach, then Jump at the wall). Walls up to **2.5 m above your feet** at the catch (Oriid: was 2.4) (a 4 m wall from a normal jump). The **sprint-into-wall run-up** for short obstacles is unchanged (Space at the base while sprinting). **Adults only**: the kid's parkour stays locked and the **1.2 m ledge reach** is kept (the code treats the child body separately: `ParkourLocked`, `ChildLedgeReach`). |
| **2. Bounce-away** | While caught, **Jump again = kick away** from the wall (the existing wall kick, now from the catch; counts as a wall kick). |
| **3. Save menu** | **Pause › Save Game lists only SLOT 1–3** (the CHECKPOINT · AUTO row is gone from Save). **Pause › Load and Title › Load** still list the checkpoint first, read-only. Hint text per mode. |
| **4. Powers out of the inventory** | **No Remiris Focus** item (not in the item list, LoadDefault or a hand). The grid is **weapons + items only**. **Powers are always equipped**. Kid unchanged (no powers in the Prologue, RMB = block / parry). |
| **4b. Mouse-wheel fix** | v5.6 bug: the wheel sent press + release in one frame and the physics poll missed it. Wheel-bound actions (PairNext / PairPrev) are now **queued as input events** and consumed in physics. Cycling honours the hand (Alt = left hand only) and **says so on the HUD** when only one pair is unlocked. |
| **5. Power wheel** | Hold **R** (D-pad up), **hover a power: right-click / RT = right hand, left-click / LT = left hand** (several clicks per open). Releasing R after a click just closes it. |
| **6. Free mixing** | Pairs no longer lock: **any power in either hand** (families Thermal / Radiant / Gravitic stay as categories). **Three player-set pairs** (scroll cycles them; defaults = the old families). **Reactions for any left + right combination**: same family = the v5.1 combo (power charged first decides); the **12 cross-family combinations** have PROTOTYPE reactions (Plasma burst, Solar flare, Frozen chain…) reusing the six combo effects. |
| **7. Feel pass** | Separate ground accel / decel / turn, more air control, faster attack startup (same total swing), eased recovery + a late-recovery cancel with a 0.15 s input buffer, slightly shorter big-hit hit-stop. Canon numbers untouched. |

### Controls (v5.7 part 1, adult — superseded by the v5.7 final table above)

| Action | Keyboard / mouse | Pad |
|---|---|---|
| Weapon attack | **LMB** (with a weapon drawn) | LT |
| **Iron Maul** light swing (alternates sides) | **LMB** | LT |
| **Iron Maul** charged heavy (hold, release) | **RMB** | RT |
| Powers with the Iron Maul drawn | **Alt + LMB** = left power, **Alt + RMB** = right power | **none yet** (pad gap: Oriid to pick buttons) |
| Right-hand power (hold = charge, release = cast) | **RMB** (any weapon except the maul) | RT |
| Left-hand power | **LMB when no weapon is drawn**; **Alt + LMB** with a weapon drawn | LT (no weapon drawn) |
| Both released within 0.25 s | reaction / combo | LT + RT |
| Cycle the 3 power pairs | **Mouse wheel** / Q / Z (Alt = left hand only) | D-pad right / left |
| Swap hands | **Middle click** / G | R3 |
| Power wheel | hold **R**, hover; RMB = right, LMB = left | hold D-pad up, right stick; RT / LT |
| Vault / wall catch | Jump, then Jump again toward the wall (forward held); Jump while caught = bounce away | A |

### Oriid's answers (applied in this build)

1. **Wall catch cap 2.5 m** above the feet (was 2.4). A 2.5 m top catches, 2.6 m doesn't (test O1).
2. **Alt + scroll = left-hand power only**: kept as built.
3. **Iron Maul moveset** (two-handed; dominant hand = the *Primary hand* setting, Right by default):
   - **LMB / LT light swing.** Right-dominant: swing 1 **right → left**, recover **0.75 s**, swing 2 **left → right**, alternating while you click within **1.0 s** of the last strike. Later than that, it resets to swing 1. Left-dominant mirrors it. A click during the 0.75 s recovery is held and swings as soon as recovery ends.
   - **RMB / RT charged heavy:** hold to charge (same charge time as powers: `PolarityChargeTime` = 1.0 s), release to swing. Wider arc and longer reach. A low charge swings faster. **Under 15 % charge = ×0 damage** (it still swings).
   - With the maul drawn, **LMB / RMB never cast**; **Alt + LMB / Alt + RMB** cast the left / right power (keyboard). **Pad gap:** no pad buttons for powers while the maul is drawn; Oriid will choose them later.
4. HUD help text: **F3 = debug HUD**, refill is in the **F2 debug menu** (the old "F3 refill" text was stale).

#### Iron Maul numbers (PROTOTYPE, `Shared/Constants.cs`; base damage 32 from `ItemDatabase`, stance multipliers still apply)

| Constant | Value | Meaning |
|---|---|---|
| `MaulComboWindow` | 1.0 s | after a light strike ends: click within this = the next swing comes from the other side |
| `MaulLightRecover` | 0.75 s | recovery after every light swing (no recovery cancel on the maul) |
| `MaulLightDamageMult` | 1.0 | light = 32 (Tight) / 48 (Offensive) |
| `MaulLightArcDeg` | 110° | light swing arc |
| Light wind-up / strike | stance swing × 1.4 (maul `SwingTimeMult`) × 0.24 / 0.26 | Tight: 0.18 s / 0.20 s |
| `PolarityChargeTime` (shared) | 1.0 s | heavy charge time to 100 % |
| `MaulHeavyMinCharge` | 0.15 | under 15 % = 0 damage |
| `MaulHeavyMultAtMin` → `MaulHeavyMultAtFull` | ×0.75 → ×2.25 (linear) | Tight: 24 at 15 %, ~44 at 50 %, **72 at full**; Offensive full = 108 |
| `MaulHeavyArcDeg` | 200° | wide arc (hits a target 90° to the side; the light swing doesn't) |
| `MaulHeavyReachMult` | ×1.25 | reach vs the light swing |
| `MaulHeavyWindupMin` → `Max` | 0.18 → 0.40 s | faster when barely charged |
| `MaulHeavyActive` | 0.30 s | strike window |
| `MaulHeavyRecoverMin` → `Max` | 0.55 → 0.95 s | recovery grows with charge |
| `MaulHeavyStaminaMult` | ×1.5 | heavy stamina cost vs the stance's swing cost |

### Feel pass values (old → new)

| Constant (file) | v5.6 | v5.7 |
|---|---|---|
| `GroundAccel` (Shared/Constants.cs) | 60 m/s² (also stop + turn) | **72** (speeding up) |
| `GroundDecel` (new) | 60 (= GroundAccel) | **95** (stopping) |
| `GroundTurnAccel` (new) | 60 | **120** (stick away from motion) |
| `GroundTurnDot` (new) | — | **0.3** |
| `AirAccel` | 12 m/s² | **15** |
| `LockTurnRate` | 8 rad/s | **11** |
| `WindupFraction` (Combat/StanceProfiles.cs) | 0.30 | **0.24** |
| `ActiveFraction` | 0.25 | **0.26** |
| `RecoverFraction` | 0.45 | **0.50** (total swing time unchanged) |
| `RecoverCancelFraction` (new) | 0 | **0.40** |
| `AttackBuffer` (new) | 0 | **0.15 s** |
| Wind-up / recovery pose | linear | **smoothstep eased** |
| `HitstopBase` (Feedback/FeedbackCatalog.cs) | 0.05 s | **0.06** |
| `HitstopPerDamage` | 0.002 s | **0.0015** |
| `HitstopMax` | 0.12 s | **0.10** |
| New wall-catch values (Constants.cs) | — | Reach **2.5 m** (Oriid; first pass 2.4), ReachAhead 0.6 m, Facing 0.6, Settle 0.15 s, StepTime 0.4 s, StepSpeed 1.5 m/s, MaxTime 3 s |

Unchanged canon: parry window 0.2 s Harsh / 0.3 s Easier, Warden 260 HP / 52 per hit, 2× counter, corruption 0.80 for 3 s.


---

# Remiris — Core-Loop Test Run v5.6 "Festival + Menus" (Godot 4.7.2 .NET / C#)

*v5.6 = v5.5.1 plus the title screen, difficulty pick, tabbed Settings, Pause + save slots, Framer's HUD kit v3.2, the
Calm Festival walk before the attack, lamp-sheet lighting, the attack crowd, the one-attacker token and threat stings —
with Oriid's v5.6 answers applied. Build: `Remiris_CoreLoopTest_Windows_v5.6_Festival_Menus.zip`. The game opens on the
title screen. Every number is in `scripts/Remiris/AI/StealthTuning.cs` (crowd, lights, Warden balance) and
`scripts/Remiris/Prologue/FestivalTuning.cs` (Festival layout, people, lines). Everything below is the older README.*

Automated test: **366 / 366 passed** (v5.5.1 was 339; 27 new v5.6 checks; v5.5.1 checks updated where Oriid changed a rule: the Warden counter, the version, the v5.2 sight checks run at full light). `-- --v56-only` runs just the v5.6 block in ~10 s.

## What's new in v5.6

| Item | What it does |
|---|---|
| **Title "Dawn of Romance"** | Main scene `scenes/title.tscn`: logo, **New Game · Continue · Load · Settings · Quit** (Continue / Load greyed with no saves). |
| **Difficulty pick** | New Game → three plates: **Harsh** (default), **Easier**, **Reserved** (disabled). Picking starts the Festival. |
| **Settings (Framer tabs)** | **Controls** (mock v1.1: mouse sensitivity, controller sensitivity, invert Y mouse / controller, the stealth note, gameplay toggles, rebinds) · **Camera** FOV 60–90 (72) · **Audio** master / music / effects / ambience buses · **Display** window mode, resolution (windowed only), V-Sync, brightness · **Saves** checkpoint auto-save toggle + save slots. Saved to `user://settings.cfg`. Q / E or LB / RB switch tabs, Esc / B back. |
| **Pause + saves** | **Esc / Start** = Pause: Resume, **Save Game**, Load, Settings, Quit to Title (asks first). Save screen: **1 checkpoint slot** (auto save at the flee start and every checkpoint; load only) + **3 manual slots**, each with a thumbnail, place, date and play time. **Manual save: anywhere, anytime — no danger or combat lock** (Oriid): mid-chase, mid-cutscene, even grabbed. "Saving…" and "Checkpoint" toasts top-right. Saves in `user://saves/`. |
| **HUD kit v3.2** | Framer's v3.2 PNGs: hit pips, **grab ring with STRIKE 1 / STRIKE 2**, seen-eye (hidden / suspicious / **detected with a red pulse**), stealth icon, rocks 0–3 of 3, block state, corruption vignette, Festival talk prompt. **Prompts follow the last-used device** (keyboard / Xbox / PlayStation art, `hud_prompt_<action>_<kb|xbox|ps>_<button>.png`); the **skill ring's key layer swaps F / LB / L1**. Debug HUD (enemy labels, status lines, FPS) is **hidden — F3 toggles it**, F2 = debug menu. |
| **Calm Festival** | A walk with **no task goal** before the attack: the city-centre layout (radial fountain, stalls, shopfronts, guild-room signs, alley mouths, the park), people walking loops, **barks** as the kid passes, **talking pairs**, chatter bed, the festival tune and Tovik's chimes. **Walk-up chats** (E, or stand close): **Watch-Sergeant Brin Calder** (by the dais), **Pell's House clerk**, **Rook's runner**, **Tovik's chime-seller** — each sets a story flag (`fest.brin`, `fest.pell`, `fest.rook`, `fest.tovik`). The kid has **no weapon and no rocks**. **The attack starts** when the kid reaches the **dais area**, or **20 s after all 4 stops** are visited: the lamps flicker, the chatter cuts, then the existing cutscene plays. |
| **Lights** | From the lamp sheet: **gas** and **luminous** lamps (colour, energy, range, flicker, jitter), cracked / shattered states, **shadow pools** at the hide spots. **A kid in the dark is seen from half as far** (`DarknessSightRangeMult` 0.5). |
| **Attack crowd (item 8 — shipped)** | After the cutscene: King's Guards hold their posts around the circle; **the tougher enemies that fight them are Hulks and Wardens** (default of the swappable `StealthTuning.GuardEngagers` list — Oriid); the **Thrall pawns hunt the kid**. Extra scripted guard-vs-cultist duels; civilians run for the exits and some fall; placeholder near / distant screams. `PrologueDirector.AttackCrowdEnabled` turns it off. |
| **Attack token** | Only **one Thrall attacks the kid at a time**; the others circle. A Pack Hunter bite-hold is exempt. |
| **Threat stings** | Placeholder tones on **seen**, **chased** and **search** (Music bus). |

### Oriid's v5.6 answers applied

| Answer | Done |
|---|---|
| **Pad stealth = hold LB; sword attack stays RB / R1** | Stealth: **Left Ctrl / hold LB**. The grab skill check also stays on **LB** (it only exists mid-grab). No other binding moved. **Adult conflict:** LB is also the **adult Embodied** (F / LB). Kept LB for the kid; for an adult, holding LB is Embodied only (stealth ignores LB while Embodied is held; Left Ctrl still gives the adult the slowed silent walk). |
| **Edge-triggered grab check** | LB is shared, so the check needs a **fresh press**: LB / F already held when a grab (or the second check) starts does nothing until released and pressed again — holding it never passes or fails the check. The ring dims its key and says *release LB, then press it in the zone*. **Stealth ends while grabbed.** |
| **Guard engagers = Hulks and Wardens** | `GuardEngagers = { "thrall_hulk", "thrall_warden" }` (swappable). |
| **Manual save anywhere, anytime** | No combat / chase / cutscene / grab lock (`SaveRules` switches all off). The only refusal is "nothing to save" outside a run. |
| **Warden balance** | **A parry + counter no longer kills a Warden.** HP 260 = 5 clean hits at 52. A parry stuns **1.5 s** and **breaks Defense** for the stun. **The counter (first hit in the stun) does 2× = 104.** Typical kill: **2 parry-counters + 1 hit** (104 + 104 + 52). Defense outside the stun still takes ×0.35. **The counter instant-kill stays for Pack Hunters only.** (One counter per parry; further hits in the same stun are normal 52s.) |
| **B39: kid stealth = silence only** | The kid's stealth hold never cancels sprint; sprinting while holding it makes normal sprint noise, silence returns after. Adults keep the slowed silent walk. |

### Controls (v5.6, child / Festival run)

| Action | Keyboard / mouse | Xbox | PlayStation |
|---|---|---|---|
| Move / look | WASD / mouse | left / right stick | left / right stick |
| Sprint | Shift (toggle) | L3 | L3 |
| Jump / climb a low ledge | Space | A | Cross |
| Crouch to hide (inside a green ring) | C | B | Circle |
| **Stealth hold** (kid: silent; adult: slowed + silent) | **hold Left Ctrl** | **hold LB** | **hold L1** |
| **Grab skill check** (fresh press in the zone) | **F** | **LB** | **L1** |
| Talk (Festival) / pick up a rock / take the knight's sword | E | X | Square |
| Aim / throw a rock | hold X, release | hold RT, release | hold R2, release |
| Knight's sword attack / counter | LMB | RB | R1 |
| Block (hold) / parry (press just before a lunge) | RMB | LT | L2 |
| Skip cutscene | E | X | Square |
| **Pause** (Save Game, Load, Settings, Quit to Title) / back | **Esc** | **Start** | **Options** |
| Settings | F4 (or Pause > Settings) | Pause > Settings | Pause > Settings |
| Debug HUD on / off · debug menu | F3 · F2 | — | — |

### How to test v5.6

1. Run the game: the **title** opens. **New Game** → pick **Harsh / Easier** (Reserved is greyed).
2. **Festival:** walk around. People walk, bark as you pass, pairs chat. Walk up to Brin by the dais, Pell's clerk (north-east), Rook's runner (west) and Tovik's chime-seller (south) — press **E** or stand close. No rocks, no sword.
3. Step onto the **dais area** (or visit all 4 and wait 20 s): lamps flicker, the chatter dies, the attack cutscene plays (**E** skips).
4. **Flee:** guards fight Hulks and Wardens around the circle, civilians run and fall, screams. Thralls hunt you one attacker at a time; stings on seen / chase / search. Dark areas and shadow pools cut how far they see you.
5. **Esc / Start → Save Game** anywhere (even mid-chase) → pick slot 1–3 (thumbnail). Reach a checkpoint: *Saving… / Checkpoint* toast. **Load** or **Continue** from the title.
6. Get grabbed while **holding LB / F**: nothing happens until you **release and press again** in the white zone. Plug a pad in and the prompts switch to Xbox / PlayStation art.
7. **Sword vs a Warden:** parry (block just before its lunge) → counter (104) → it survives; parry-counter again, then one more hit kills it. A Pack Hunter still dies to one counter.
8. **Settings:** Controls (sensitivity / invert / rebinds), Camera FOV, Audio, Display, Saves.

Automated: `godot --headless --path . --fixed-fps 60 res://tests/core_loop_test.tscn` (full) or add `-- --v56-only`.

### Flags for Oriid

- **Adult LB conflict:** LB = adult Embodied. Kept LB for the kid's stealth; an adult on the pad has **no stealth hold** (keyboard Left Ctrl only). Want a pad stealth for adults (e.g. hold LB while Embodied is on cooldown, or another button)?
- **One counter per parry:** the 2× applies to the first hit in the stun; the next hits in that stun are normal (52). So one parry can be 104 + 52 + 52 = 208 if the kid lands 3 swings in 1.5 s — still not a kill. OK?
- **Basic Thralls:** a parried basic Thrall now takes the 2× counter too (not an instant kill — "instant kill for Pack Hunters only").
- **Saving mid-cutscene** loads back to the start of the cutscene; saving while grabbed loads you free at that spot.
- **Attack crowd numbers** (guard HP 18, blow every 1.6 s, cultist HP 10, scream timings) are placeholders.
- **Screams, stings, chatter** are generated placeholder tones.

# v5.5.1 "Child Refinement" (Godot 4.7.2 .NET / C#)

*v5.5.1 = v5.5 with five of Oriid's canon rulings that v5.5 had drifted on (stealth hold instead of held breath, 80 %
corruption slow, the knight's sword kills a lone Warden, parry window by difficulty + counter-kill, lamps are a 10 m noise).
v5.5 = v5.4 "Thralls + Escape" plus the child-refinement items of `remiris_gameplay_refinement.md` §4 and Oriid's
answers. Every number is in `scripts/Remiris/AI/StealthTuning.cs`. Build:
`Remiris_CoreLoopTest_Windows_v5.5.1_Child_Refinement.zip`. Everything below the v5.5 section is the older README.*

Automated test: **339 / 339 passed** (v5.5 was 334; 8 new v5.5.1 checks incl. the canon hide-spot pull-out check, 3 held-breath checks retired; existing checks updated where a rule changed).

## What's new in v5.5.1 (Oriid canon fixes)

| Item | What it does |
|---|---|
| **Stealth hold replaces held breath** | **Held breath is gone**: no Breath meter, no F / LB hold-breath, no gasp, no out-of-breath hit. **Hold Left Ctrl = stealth hold** (MGS Delta style). **Kid:** moves **silently** (noise radius **0**, no footsteps, landings or clambers heard) at **normal speed**. **Adult:** silent **and slowed** to walk speed — the old *Walk* action is folded into it and is gone. **Sprint is cancelled** while it's held. Stealth has **no effect on hiding** — see the hide-spot rule below. HUD shows *STEALTH (silent)* (placeholder for Framer's stealth indicator). The **grab skill check stays on F / LB**; F while hidden is now just the "no powers" refusal. |
| **Hide-spot rule (canon, Duke-confirmed)** | **Only a Thrall that SAW the kid go into a hide spot can pull them out** (1 hit). A Thrall that only **heard a noise** may walk up and check the nearest spot, but it **never finds or pulls out** a hidden kid — stealth held or not — it searches 4 s and goes back to its task. |
| **Corruption slow = 80 %** | Corrupted after any grab: **×0.80 speed for 3 s** (was ×0.85). Still no hit and no DoT in the Prologue. |
| **Knight's sword kills a lone Warden** | A Warden takes **×1.3 sword damage (52 a hit) → dies on the 5th clean hit**. **Defense stance keeps its ×0.35** (18 a hit, ~15 hits), so the play is: **parry → its guard is broken for 1.5 s**. A Pack Hunter still dies in 4 hits. **Hulks take no sword damage at all** (can never be killed by the kid). |
| **Parry window by difficulty + counter-kill** | Parry window **0.2 s on Harsh, 0.3 s on Easier** (a `DifficultyDef` column). **A parry stuns the Thrall (1.5 s), and the counter — the first sword hit in that stun — kills a Hunter or Warden outright.** The tutorial now ends with the counter-kill. Hulks can't be blocked, so never parried. |
| **Lamps are a 10 m noise** | A shattered lamp is a **10 m noise that draws Thralls**, the same as a rock hit (was 6 m). |

### Controls (final, child / Festival run)

| Action | Keyboard / mouse | Pad |
|---|---|---|
| Move / look | WASD / mouse | left stick / right stick |
| Sprint | Shift (toggle by default) | L3 |
| Jump / climb a low ledge (≤ 1.2 m) | Space (at the ledge) | A |
| Crouch to hide (only inside a green ring; moving stands you up) | C | B |
| **Stealth hold** (silent; adults also slowed) | **hold Left Ctrl** | **unbound** (every pad button is taken — R1/RB is lock-on + sword attack; Oriid deciding the R1 clash) |
| Grab skill check | F (Embodiment key) | LB |
| Pick up a rock / take the knight's sword | E | X |
| Aim / throw a rock | hold X = aim + arc, release = throw | hold RT, release |
| Knight's sword light attack / counter | LMB | RB |
| Block (hold) / parry (press ≤ 0.2 s Harsh / 0.3 s Easier before a lunge lands) | RMB | LT |
| Skip cutscene / Settings / debug | E / F4 / F2 | — / — / Start |

**Pad stealth:** left unbound on purpose. The pad's 14 usable buttons are all bound (A, B, X, Y, LB, RB, L3, R3, D-pad ×4,
Back, Start; Guide is reserved by the OS). Framer's prompt says R1, which is lock-on (adult) and the sword attack (kid).

**Working title:** the window title and the in-game title read **"Dawn of Romance"** (one constant: `Core/GameTitle.cs`);
project, folders, internal names, this README header and zip names stay Remiris.

**Flags still open:** stealth on the pad (R1 clash) · sprint is blocked while holding stealth (`StealthCancelsSprint`) · landings / clambers are
silent too while held (noise radius 0).

## What's new in v5.5

| Item | What it does |
|---|---|
| **1. Child body and moves** | Child-size collision capsule **1.2 × 0.3 m** (adult 1.83 × 0.41), visual scaled to match (0.66). **Ledge reach 1.2 m**, measured from the ground the kid last stood on, so a jump can't stretch it: crates and low walls of about 1.2 m or less are climbable (a few climbable crates and low walls now sit on the Festival route) with a simple **0.5 s climb-up** (Space at the ledge). A climb-up is a **4.5 m noise** (as loud as walking). **Wall-run, wall kick, sprint run-up and the vertical climb are off** in child mode, so no 6 m roofs. **Crouch-sneak** (reversed by Oriid direct, Nov 14, 2026): crouch is the quiet move, including for the child, anywhere, and moving does not cancel it. Green rings are still the hide. |
| **2. Difficulty** | Settings (F4) row **Difficulty**, or F2 → *v5.5 child refinement* → *Difficulty*. **Harsh** (default) = 3 hits and a 50° skill-check zone (~0.21 s). **Easier** = **4 hits** and a wider **80°** zone (~0.33 s). **Hulks are instantly deadly on every difficulty** (Oriid). **Noise ring** (Settings row: Auto / On / Off) shows how far the kid's steps carry; Auto = on with Easier only. The HUD shows HARSH / EASIER next to the hit pips. |
| **3. Rocks** | **8 loose rocks** (existing festival rubble, nothing is created) lie beside the main route. **E** (pad X) picks one up (prompt *E pick up rock (n/3)*); **carry up to 3**. **Hold X (pad RT)** = aim with an arc preview and landing ring; **release** = throw (≈ 12 m). The impact is a **10 m noise**. Every Thrall type **and handlers** go to the point, **search 4 s looking back and forth**, then **return to their task** (patrol loop / lead / post). A **Hulk** only goes if the point is **inside its leash**. The rock lies where it landed and can be picked up again. |
| **3b. Breakable gas lamps** | A thrown rock **shatters a gas lamp**: the glass breaks, its light goes off (placeholder), and it makes a noise (**10 m since v5.5.1**, was 6 m). Lamps are restored when a new run starts. Thrall sight now has a **LightLevel / darkness hook** (`Perception.LightLevelAt`, `StealthTuning.DarknessSightMult` = 1.0, so no effect yet). The full light and shadow system is v5.6. |
| **4. Chase presentation** | When a Thrall spots the kid: a **sting** and the camera **pulls back ~1.2 s** to show the pursuer. A **heartbeat** plays while a Thrall chases nearby (faster as it closes) and at 1 hit left. **Red screen edges** pulse at **1 hit left**. Placeholder Thrall growl / snarl / footsteps / Hulk roar / sniff. Skill-check warning tick, hit sting and miss sting. All sounds are synthesized placeholders in `AudioCatalog`. |
| **4b. Pack Hunters outrun the kid** | Hunter chase speed is **8.2 m/s**, faster than a sprinting child (~7.5 m/s), so the kid can't outrun them in the open. **Breaking line of sight or hiding** is the only escape: a Hunter that loses sight goes to **where it last saw the kid** and searches there; hearing doesn't steer it straight to the kid. |
| **5. Hide-spot inspection and held breath** (*v5.5.1: held breath REMOVED, and a noise-only check never finds the kid — see above*) | A Thrall that **heard something** may **check the hide spot nearest the sound** (60 %, within 6 m): it walks up, sniffs and looks for ~2.5 s. **Hold F** (the Embodiment key; pad LB) while hidden to **hold your breath**. The **Breath** meter (~3 s) drains while held and refills when you let go. Found while not holding breath = pulled out (a hit). **Breath runs out with an enemy up close** (inspecting, or within ~3 m) = **1 hit and pulled out**. **With no enemy close** it's only a timer: a small gasp (2 m noise for 0.5 s), the meter refills, **no penalty**. Every Thrall type can inspect (a Hulk that finds you is still game over); handlers don't. |
| **6. Knight's sword** (Dark Cloud 2 style) | A **fallen King's Guard** lies beside the main path **before CP1** with its **knight's sword** (an existing item, *Knight's Sword*). **E** takes it and starts a short tutorial with **one lone Warden**: light attack → hold block → block its lunge → **timed block (parry)**, which staggers it → hit it twice to drive it off. Afterwards the kid **keeps the sword** and can fight off **one** Pack Hunter or Warden: a Hunter dies in **4 hits**; a Warden is staggered and knocked back. Block negates a lunge (no hit, small pushback). **Block never works against a Hulk** (instant death) **or a Pack Hunter bite-hold**. While blocking the kid moves at half speed and can't sprint. The tutorial Warden can't take the kid's last hit. |
| **7. Warden spell block** | A Warden in **Defense** stance **negates spells cast below 50 % charge** (quick casts), shown with a pale **block flash** and sound. **Charged spells** (≥ 50 %) get through at **50 % damage**. Melee in Defense is still 35 %. |
| **8. Sludge corruption** | **Any Thrall grab**, including a clean escape, leaves the kid **Corrupted for 3 s**: a violet sludge burn on the body and a **slow (×0.80 since v5.5.1; was ×0.85)**. **No extra hit.** It is a slow + damage-over-time debuff; in the Prologue only the slow applies. The DoT is a hook (`CorruptedDotPerSec`, off in child mode). No HUD pip flicker (it read as damage). |
| **9. Pyre burns Thralls** | Thralls are now **black sludge** (`MaterialKind.Sludge`, flammable) instead of stone, so **Pyre sets every Thrall type on fire** (basic, Warden, Pack Hunter, Hulk). |
| **11. Grab escape second chance** (Oriid) | Grabbed at full health = skill check. **Hit it first try** = break free, **costs 1 hit**, Thrall stunned 3 s (as before). **Miss the first check** = **1 hit** and a **second check** opens at once (new zone, a warning tick, *LAST CHANCE*). **Hit the second check** = break free **for free** (no extra hit), Thrall stunned 3 s. **Miss it too** = death, back to the last checkpoint (through the `Captured` hook). If the first miss costs the last hit, it is death at once. `GrabRules.SecondChance`, `MaxSkillChecksPerGrab = 2`, `SecondEscapeCostsHit = false`. |
| **10. Hulk vs invulnerability** | The **post-hit invulnerability window blocks a Hulk strike**. Outside it, a Hulk hit still kills instantly, so a Hulk hit after the window closes is deadly. A Hulk can still kill a stunned kid. |

### Controls added in v5.5

Superseded by the final v5.5.1 control table above (held breath removed, Left Ctrl = stealth hold, Walk folded in).

### Oriid's answers applied (all flags cleared)

Easier = 4 hits + 80° zone, Hulks deadly on all difficulties · rock noise: travel, 4 s back-and-forth search, return to
task; handlers react; Hulks keep the leash · breath out: enemy close = 1 hit + pulled out, otherwise a gasp, no penalty ·
knight's sword + block / parry tutorial · breakable lamps + LightLevel hook (1.0) · a Hulk can kill a stunned kid ·
Hunters faster than a child's sprint, LOS break → search · Warden Defense negates < 50 % casts · Corrupted 3 s after any
grab (slow only in the Prologue, DoT hook, no extra hit) · Pyre burns Thralls (sludge) · i-frames block a Hulk strike ·
placeholder cutscene lines kept · grab escape: first miss = 1 hit + a second check, second-check escape free, second
miss = death.

Numbers (all in `StealthTuning`): child capsule 1.2 × 0.3 m, ledge 1.2 m, climb-up 0.5 s / 4.5 m noise; Harsh 3 hits / 50°,
Easier 4 hits / 80°; rocks carry 3, throw 11 m/s, impact noise 10 m, search 4 s, 8 rocks; lamp noise 6 m; pull-back 1.2 s;
heartbeat within 14 m; inspection 60 % within 6 m, 2.5 s look; breath 3 s, refill 0.75/s, breath-out close radius 3 m,
gasp 2 m; sword 40 dmg, reach 1.7 m, 0.45 s swing, block 75° arc / half speed, parry window 0.25 s (v5.5.1: 0.2 Harsh / 0.3 Easier) / 1.5 s stagger;
Hunter chase 8.2 m/s; Warden spell block < 50 % charge, charged ×0.5; Corrupted 3 s ×0.85 (v5.5.1: ×0.80).

Notes: basic hub Thralls also investigate rock impacts, and every Thrall type can inspect hide spots (kept as built). The
tutorial uses a Warden because a Pack Hunter's first contact is an unblockable bite-hold. The DoT and LightLevel hooks
are wired but have no effect in v5.5.

# v5.4 "Thralls + Escape"

*v5.4 = v5.3 "Festival Run" with the confirmed grab rule, a Dead-by-Daylight style skill check, the graybox city-centre
cutscene, the main-path escape to the Citadel stair, and Duke's enemy note: the Festival enemies are the
**Thralls of the Unknown** (goat-like, sludge-coated humanoids that walk upright and charge on all fours — not Beast
Tribes), escorted by low-ranking **cult handlers**. Everything below the v5.4 section is the older README.*

Automated test: **291 / 291 checks pass** (v5.3 was 258; 33 new v5.4 checks — Thrall types, bite / Hulk / stances /
leash / rampage, the opening beats, win condition, Standing stub, Shadow Needle; existing checks updated for the changed
rules, see the notes below).

## What's new in v5.4 (numbers PROTOTYPE: `scripts/Remiris/AI/StealthTuning.cs` — `StealthTuning` + `GrabRules`)

| Feature | What it does |
|---|---|
| **Grab rule** (ruled) | A kid takes **3 hits**. A Thrall **lunge** = 1 hit and can **stun** (40 %, always if you were sprinting; 2 s). Only a stunned kid can be **grabbed**. Grabbed at **full health** = one skill check to escape; grabbed after **any damage** = death (game over, back to the last checkpoint). "Full health" = the hits you had *just before* the stunning lunge (that lunge itself costs a hit) — the v5.3 reading, kept. |
| **Escape costs a hit** | Always on (the F2 toggle is gone). Full health → stunning lunge (3 → 2) → escape (2 → 1). |
| **No escape limit** | The once-per-checkpoint limit is gone; full health is the only gate. |
| **Skill check** (replaces the mash) | A ring with a white **success zone** (50°, placed at random between 110° and 330°) and a red **needle** that sweeps once round (240°/s → 1.5 s; it waits 0.35 s first, presses then are ignored). Press **F** (Embodiment; pad: its binding) with the needle in the zone ≈ a **0.21 s window** → break free, and the grabbing Thrall is **stunned 3 s**. Pressing outside the zone, or letting the needle go round = a **miss = game over**. |
| **Capture hook** | `CaptureOutcome { GameOver, TakenAsCultSlave }`, `PrologueDirector.FatalGrabOutcome` (= GameOver) and the event `Captured(thrall, outcome)` fire on every fatal grab (damaged grab or missed check), then route to the game over. `TakenAsCultSlave` is reserved for the future alternate Prologue ending (the kid taken as a cult slave) — **not built**. |
| **Cutscene** (Oriid's opening beats; replaces the text cards) | **F8** → ~32 s graybox cutscene (capsules, scripted moves, letterbox + captions, HUD hidden, kid's input locked; **E** skips at any point). ① **The child hiding** in the city centre, over the shoulder from behind a crate stack. ② **Cassius Thorne** (pale bone robes, violet stole; *Archon of the Unknown*) strikes down **three King's Guards** (royal blue + gold); each one falls. **Wade Merrick** (blood-red/black, steel blade; *Polemarch; leads the Cult's forces, no priest rank*) stands at his mark and does not swing. ③ The child overhears **Cassius Thorne**, typed out and cut off: *CASSIUS THORNE: "...and when the seal breaks, the Celestial will--"*. ④ **Commander Aldric Rowland Sterling** (King's Guard Commander, royal cousin of the First King's bloodline; royal blue, gold, red cape) runs in: *"Stand down!" - the rite fails.* ⑤ **Merrick and Sterling duel to a draw**: 8 alternating strikes with parries, 4 each, and both stay standing. ⑥ **Thorne, behind schedule, calls the retreat**: *"We're behind schedule. Merrick - fall back!"* ⑦ **The warning**: *"Enjoy your king's peace while it lasts, Sterling. The end is near."* ⑧ **Thorne and Merrick teleport out** in a violet flash. ⑨ **City-centre chaos**: the Cascade breach tears open, the hub Thralls rise and charge on all fours, the crowd scatters, *Run. Get to the Citadel stair.* → the flee. |
| **Route + danger** | Exit unchanged: the **Citadel Spine stair gap** (`Goal_FestivalExit`), Thralls from the Cascade breach. The **main path** (start → CP1 → CP2 → stair, `Prologue/Paths/Main`) now has **4 Thrall groups**, each escorted by a **cult handler**: *GroupStalls* (a Warden on a short beat + its 2 Pack Hunter escort, by the south-west stalls), *GroupFountain* (a Warden + its chained Hulk + 2 Pack Hunters, across the path before CP1), *GroupMarket* (a roaming pack of 3 Pack Hunters before CP2), *GroupStair* (a Warden posted at the stair + its chained Hulk). 12 Thralls in all. The 4 basic hub Thralls stay on their loops. **4 new hide spots** spaced along the path (2 handcarts, 2 crate stacks, each 2–3 m off the line) → a hide spot within ~10 m of every point of the path. |
| **Thralls of the Unknown** | Renamed everywhere (code `thrall` def / `IsThrall` / `ThrallAttack` / `pd.Thralls`, HUD, F2, README, tests). Placeholder (matched loosely to Framer's *thrall_roles_v4*): an **upright capsule** with a **pale goat skull** head and dark ram horns, **pale glowing eyes**, a **black sludge body with a violet shimmer** (#262130, glossy, violet-glowing drips); it **pitches onto all fours** (a lower, longer horizontal capsule) to chase, lunge or recover, and stands back up to walk / search. |
| **Cult handlers** | Low-ranking hooded cultists with a hand lantern (`handler` def). They escort their group ~3 m behind the lead Thrall, are **slower** (2.0 / 2.4 / 2.6 m/s vs the Thralls' 2.6 / 3.6 / 6.2), see 15 m / 55°, never attack. When one **spots the kid** it shouts (*"THERE!"*) and its group's Thralls charge at that spot (4 s cooldown). |
| **Thrall types** (placeholders on the Thrall base) | **Warden** (`thrall_warden`): guard-like, holds a post or a short beat, carries a spear placeholder stick (levelled forward when it charges), deliberate attack (0.6 s windup vs 0.35, 0.8 s recover, reach 2.1 m), slow patrol 1.6 m/s. **Sprint aggro**: provoked within **10 m while you sprint**, 4 m otherwise — cone or not. **Pack Hunter** (`thrall_pack`): smaller and leaner, fast (chase 7.0 m/s), light knockback (4 vs 6.5; still 1 hit per connect), roams in **packs of 2–3** trailing a lead, and escorts a Warden when its group has one. **Bite-hold (confirmed)**: the **first Hunter of a pack to reach the kid bites and holds, no stun needed** (the bite costs no hit) — routed through the same grab code (full health = the Embodiment skill check, escape costs a hit and stuns it 3 s; damaged = fatal + `Captured` hook); **the rest of the pack keeps attacking** while you are held (the next Hunter to connect lunges, 1 hit each). Being held while the pack attacks is meant to be deadly — left as is. Lore: Hunters are the Wardens' failed kin — mindless packs (stunted, bare, shorter horns). **Hulk** (`thrall_hulk`): boar-like — a wide, low capsule with a pale boar head, tusks and an iron collar; slow (patrol 1.7, chase 4.0 m/s), tanky (520 hp vs 200, mass 320). **Any Hulk hit on the kid = instant game over**, at any hits left and even inside hit invulnerability (the first big strength hurdle). **Readable windup**: 0.9 s (Warden 0.6, basic 0.35), it **rears up** and a pulsing **red ground ring** shows its strike reach (2.5 m) — step out of the ring and the strike misses. |
| **Lore hooks** (placeholder behaviour) | **Warden stances** (Halo-Elite placeholder): **Offense** = advances and attacks (tall, spear levelled); **Defense** = holds its ground, guards (crouched, spear upright) and takes **35 % damage**. Triggers: taking damage → Defense for 2.5 s; engaged with the kid farther than 8 m → Defense (holds); otherwise Offense. Tall and clothed: a long dark coat. **Hulk leash**: every Hulk is chained to its group's Warden — while the Warden lives it stays within a **5 m leash radius** (it follows behind on patrol and can't steer past the radius when it chases) and an iron **chain line** is drawn from its collar to the Warden. **Rampage**: when its Warden dies the chain snaps (a loose chain dangles from the collar), the Hulk breaks the leash and rampages — **1.6× faster**, charging the **nearest target, friend or foe** (the kid → its normal lunge = instant game over; another Thrall or handler → rammed for 60 damage). The kid can't kill a Warden yet, so F2 › *Kill nearest Warden* triggers it for testing. |
| **Win condition** (Oriid I) | The Festival run is won **only** by surviving and reaching safety through the **Citadel Spine stair gap** — the exit check is the single path to `Complete()`. Awakening does **not** end or win it (it belongs to Act I; `PrologueDirector.NotifyAwakened()` is a no-op hook that the tests verify is harmless). Success card: **YOU REACHED SAFETY AT THE CITADEL SPINE**. Rebirth (plain NG+ with the Origin carried over) is a comment hook only. No old awakened win check was wired (only a debug checkpoint marker named `Checkpoint_PostAwaken`). |
| **Standing** (Oriid L, stub) | Heroic / Infamous is a running standing that shifts over the whole game and never locks. Nothing stored it as a bool or flag before; added only a stub `PlayerController.Standing` (float, −1 Infamous … +1 Heroic) + `ShiftStanding(delta)` with a comment — the system is not built. |
| **Shadow Needle** (Oriid K) | Sera gets it at the start of **her Act I**, not in the Prologue. No Festival / Prologue seed or origin hook ever gave it out; the only copy is the dev sandbox test kit (`InventoryComponent.LoadDefault`), so the Festival run now sets it aside for the run and hands it back on Stop. Comments point to Act I. |
| **World theme** (fantasy Western, 1800s industrial) | Lean graybox props, decor only (no collision except the boiler, so navigation is unchanged; nothing on the main path line): **gas lamps** along the main path and round the hub (12, 7 lit), a **rail spur** with sleepers and an **ore wagon** in through the Veinworks freight road, a **boiler house** (riveted boiler, chimney, copper bands, firebox glow), **steam pipes** along the north-east ring wall, **iron railings** round the east fountain, **barrels** and crates by the stalls and the path carts. The plaza itself is not rebuilt. |
| **Hooks only** | `RunPath { Main }` + `PrologueDirector.PathGroups` + `Prologue/Paths/<Name>` for alternate paths later. **Cult leaders**: six priests in `PrologueDirector.CultLeaderSlots`. Slot 0 is `cassius_thorne` (`IsHeadPriest`); `cult_priest_2`..`cult_priest_6` are unnamed. `CultForcesLead` = `wade_merrick` (leads the Cult's forces, no priest rank, not a leader slot). `CultLeaderIntroduced` fires when the cutscene shows a priest in those slots (Thorne only, in the opening). **Commander**: `CommanderId` = `kings_guard_commander`, `CommanderName` = *Commander Aldric Rowland Sterling*, `CommanderTitle`, `CommanderCaption`. **Act I (comment only)**: opens after a time skip with the First King's temple visit. **Lore note (comment only)**: any youth can approach the First King's tomb but only some awaken; a non-awakened kid can show up later as a scholar. |

### Controls (Festival run)
F8 start / stop (from the yard it loads the plaza) · **E** skip the cutscene · WASD / Shift / Space / C as usual (kid: no powers) ·
C in a green ring = hidden · **F** (Embodiment; pad binding) = hit the skill check when grabbed · F2 › *Festival run (F8)*,
*Lunge stun: chance / always / never*, *Spawn handler*, *Skip cutscene*, *Hits back to 3*, *Kill nearest Warden* (its Hulk rampages). Sprinting near a Warden provokes it from 10 m. A red ring under a rearing Hulk = get out now.

### Notes / decisions to confirm
- **Full health** is judged on the hits *before* the stunning lunge (the lunge costs one), so a successful escape always
  leaves you at 1 hit. If Oriid meant "full health after the lunge", nobody could ever escape (a stun always follows a hit).
- A **missed skill check** also fires the `Captured` hook (it is a fatal grab), not just the damaged grab.
- Skill check tuning: **240°/s needle (1.5 s sweep), 50° zone (~0.21 s), zone 110–330° from 12 o'clock, 0.35 s ready.**
  That is a bit kinder than Dead by Daylight's great-skill-check feel; tune in `GrabRules`.
- The Thrall's collision / sight height stays at the upright 1.3 m in both poses (the all-fours pose is visual only).
- Pack Hunter bite-hold is **confirmed** (no stun needed); the bite itself costs no hit; "full health" for a bite is judged
  at the bite (3 hits). While held, other Thralls' attacks land as hits (they don't stun); the escape gate stays as judged
  at the grab. `GrabRules.ForceBite` (tests) overrides the rule.
- ~~Hulk instant kill goes through hit invulnerability~~ — changed in v5.5 (Oriid): the invulnerability window blocks a
  Hulk strike; outside it a Hulk hit still kills. A Hulk "grab" on a stunned kid still kills.
- Warden stance triggers (8 m / 2.5 s / 35 %) and the Hulk leash (5 m) / rampage (×1.6, 60 damage to Thralls) are
  placeholders in `StealthTuning`. A rampaging Hulk still uses the readable 0.9 s windup on the kid.
- Thrall type numbers (speeds, hp, windups, Warden provoke 10 m / 4 m) are placeholders in `EnemyDefs` / `StealthTuning`.
- The Hulk and Pack Hunter share the 1.3 m / 1.15 m collision and sight heights of the base capsule (the visuals differ).
- Handlers can't be hurt in the child run (no powers) and don't attack; their only job is spotting + alerting.
- The yard combat enemy **"Plated beast"** (`beast` def, F2 *Spawn beast*) is a separate v5.2 combat test enemy, not a
  Festival enemy, so it keeps its name.
- The v5.2 / v5.3 test suites run the plaza with only the 4 hub Thralls (`PrologueDirector.SpawnPathGroups = false`) so
  their checks stay isolated; the v5.4 suite runs with the main-path groups.
- Tests changed for the new rules: v5.3 F2–F6 (cutscene instead of text cards, no escape-cost toggle), G2/G3 (skill
  check instead of the mash), G5 (no escape limit instead of "used up"), G6 (needle runs out instead of "not mashing"),
  K1 (no escape refill at checkpoints), R1 (success card text), title v5.4. v5.4 Y6 used to expect a Hulk hit to cost 1
  (heavier knockback) — now it expects the instant game over; Y5's attacker while held is now a real second Pack Hunter
  (a Hulk there would kill); T2 checks the new sludge colour.

## v5.3 "Festival Run" (kept for reference; the Festival enemies are called Thralls since v5.4)

*v5.3 = v5.2 "Plaza Stealth + Enemy AI" plus the shared, origin-neutral **Festival run** (the child Prologue, Oriid answers
G and H, and the grab ruling). Everything below the v5.3 section is the v5.2 README.*

Automated test: **258 / 258 checks pass** (v5.2 was 235 / 235; 23 new v5.3 checks; 2 existing checks adjusted where the
design changed: v5.2 P16 "caught = restart" is now "lunge = a hit, 3rd hit = game over", and the HUD / window title now say v5.3.
v5.2 P12 now clears the "saw you hide" memory because that check models a Thrall that lost you *before* you crawled in).

## What's new in v5.3 (numbers PROTOTYPE: `scripts/Remiris/AI/StealthTuning.cs` — `StealthTuning` + `GrabRules`)

| Feature | What it does |
|---|---|
| **Festival framing** | **F8** starts the run as a graybox festival beat: lantern strings (2 rings, 100 lanterns), 48 crowd markers, text card *THE EQUINOX FESTIVAL* (5 s) → *THRALLS!* (3 s: the 4 Thralls burst out of the Cascade breach and spread to their loops, the crowd scatters) → *RUN. HIDE.* and the flee. **E** skips the intro. Story = text cards only. |
| **3 hits** (Oriid H) | HUD pips under the status line. A hit = red flash, **knockback, 0.45 s stagger, 1.5 s invulnerable** (body blinks; hits during it are ignored). 3rd hit = **GAME OVER** card (2.2 s) → restart at the last checkpoint with 3 hits back. Health 0 (any other source) also = game over. |
| **Thrall attacks** (Oriid's grab ruling) | **Lunge** (basic attack, 0.35 s telegraph '!!', reach ~1.85 m): connects = 1 hit and **can stun** (40 % chance, always if you were sprinting; 2.0 s, no input; a stunning lunge knocks you down close by). **Grab**: only on a stunned child (any Thrall attack during the stun). Grabbed with **full hits** = **one escape**: mash **Space / A ×6 within 2 s** → break free. Grabbed at **2 or fewer** = **game over at once**. |
| **Checkpoints** | Reaching CP1 / CP2 saves the restart point (CHECKPOINT card). Hits stay at what you had. The one escape comes back.* |
| **Exit / goal** | Neutral **FESTIVAL EXIT** gate (mint posts + sign) at the end of the shared path past CP2 (Citadel Spine stair gap) = placeholder goal. Reaching it = *YOU ESCAPED THE FESTIVAL* card (time, hits taken, game overs, escapes); Thralls stand down. |
| **Origin hooks** (Oriid A, not built) | `RunOrigin { Neutral, Kesh, Sera, Ren }`, `PrologueDirector.OriginGoals` (only Neutral filled), `SetGoal(marker, label)` / `SetGoal(point, …)`, events `RunStarted / FleeStarted / CheckpointSaved / GameOverShown / RunCompleted`. Kesh → Dustveil hideout, Sera → Warrenrow debt-shelter, Ren → search for the parents are commented placeholders. |
| **Child camera** | Child mode lowers the camera rig 1.55 → 1.15 m and the boom 3.5 → 2.8 m (eased ~0.5 s); back up when the run stops. |
| **Seen hiding** | A Thrall that is alert and *watches* you crawl into a hide spot remembers it (12 s) and pulls you out (a lunge that reaches under the counter / lip). Hiding still works if it didn't see you go in. |
| **Thrall navigation** | Tangent routing round the plaza's round obstacles (dais, fountains, crane post; the Cascade conduit is merged into the dais so they never try the pinch), plus the v5.2 feelers (now side-sticky) and a stuck slide. Search walks up to 14 s. |

\* = proposal, not yet ruled (see below).

### Controls (Festival run)
F8 start / stop (from the yard it loads the plaza) · E skip the intro · WASD / Shift / Space / C as usual (child: no powers) ·
C in a green ring = hidden · **Space / A mash** = break free of a grab · F2 › *Festival run (F8)*, *Lunge stun: chance / always / never*,
*Escape costs a hit\**, *Skip intro*, *Hits back to 3*.

### Decisions to confirm (GW proposals)
1. "Grabbed with all 3 hits" is judged on the hits you had **before** the lunge that stunned you (the stunning lunge itself costs a hit, so read literally the escape could never trigger).
2. A successful escape **costs 1 hit** (F2 toggle).
3. The escape is **used up until the next checkpoint**; a game-over restart also gives it back. (With rules 1 + 2 this rarely matters in play, since full hits only come back on a restart.)
4. A **failed** escape (not mashing in 2 s) = game over.
5. Stun = 40 % of connecting lunges, always when sprinting; stun 2.0 s; escape = 6 presses in 2 s; invulnerability 1.5 s; stagger 0.45 s.
6. Festival exit placed at the Citadel Spine stair gap (end of the shared path through CP1 / CP2).
7. Thralls appear out of the Cascade breach during the attack beat (3 s, they can't sense you until 2 s after the flee starts).

### Still open
Origin openings (A: Kesh / Sera / Ren goals), rune names, Hoarfrost wet-object freezing, real pathfinding (navmesh), animation / audio, remapping screen.

### Run it
```
export PATH=/workspace/tools/dotnet:/workspace/tools:$PATH DOTNET_ROOT=/workspace/tools/dotnet
godot --headless --path . --fixed-fps 60 res://tests/core_loop_test.tscn                       # 258 checks
xvfb-run -a godot --rendering-driver opengl3 --path . res://tests/screenshots.tscn -- --slice-review   # current capture sets: see the switches in ScreenshotDirector._Ready (old --v5..--v74 sets cut in v10)
```

---

# Remiris — Core-Loop Test Run v5.2 "Plaza Stealth + Enemy AI" (Godot 4.7.2 .NET / C#)

*v5.2 = v5.1 "Movement + Combos" plus (1) Framer's plaza v2 powerless-child Prologue laid over the Lumen Ring plaza
graybox and (2) the first melee enemy AI. Everything below the v5.2 section is the v5.1 README.*

Built and verified with **Godot 4.7.2-stable .NET (mono)** + **.NET SDK 8.0**. Automated test: **235 / 235 checks
pass** (v5.1 was 195 / 195; 40 new v5.2 checks, 2 existing checks adjusted where the design changed: plaza checkpoint
count 3 → 5, HUD / window title v5.1 → v5.2).

## What's new in v5.2 — every new number is **PROTOTYPE** (`scripts/Remiris/AI/StealthTuning.cs`)

### Part 1 — Prologue (powerless child) on Framer's plaza v2

Source: `lumen_ring_plaza_layout_v2_prologue.png`. Image → world: the floor-disc edge (fitted circle) = the 47 m ring
floor, so 7.8 px/m, image right = east (+X), image down = south (+Z). Everything is generated by `gen_plaza.py`
(the "v5.2 Prologue overlay" block) into `scenes/lumen_ring_plaza.tscn` under the `Prologue` node.

| Feature | What it does |
|---|---|
| **Hide spots** (10, green floor rings) | Crouch with your feet inside one (1.25 m) = hidden: Thralls can't see you even at point-blank. 4 festival stalls (crawl gap under a 1.35 m counter — the ceiling keeps you crouched), 4 basalt footings (overhang), the dais lip, the west fountain rim (1 m wall). |
| **Child mode** | No casts, no swings, no Embodiment, no lock-on (each refused with a hint); **×0.7** speed, **×0.75** jump speed (~1.35 m apex vs 2.37 m), body drawn at ×0.78. Toggle: F2 › Child mode. |
| **Prologue child entry** | **F8** (or F2 › Prologue child): child mode on, you start at the foot of the processional stair (`Checkpoint_PlazaStart`), one Thrall per patrol loop. F8 again stops it. From the yard, F8 loads the plaza and starts it there. HUD line: hidden / exposed, your noise radius, Thralls chasing / searching, restart point, fails. |
| **Thralls** (4, on the pink dashed loops North / West / Breach / South, 24 waypoints each) | Sight cone **13 m / 50° half-angle** plus a 2 m all-round "near sense"; walls, hide spots and mist block it. Hearing: you make noise **sprint 16 m, run 8 m, walk 4.5 m, crouch-walk 1.2 m, heavy landing 6 m, still 0**. States **Patrol → Suspicious** ('?', stops and turns to look) **→ Chase** ('!', red cone) **→ Search** (lost sight 2 s: goes to the last-known spot and looks around ~6 s, '??') **→ GiveUp** ('...', walks back to the nearest waypoint) **→ Patrol**. Sound alone only makes them investigate (awareness caps at 0.95); a chase needs sight. Cone colour = state. |
| **Caught = restart** | A Thrall that reaches a *visible* child (1.3 m) = "Caught!", 1.2 s later you restart at the last checkpoint with full health, Thralls reset to their loops, then 2 s of grace (Thralls can't sense you). Going down to 0 health in the Prologue also restarts. No timer, no lives. A hidden child is never caught. |
| **Ren / Kesh routes** | Faint guide lines on the floor: **white = Ren** (start → CP1 → CP2 → Citadel Spine stair), **orange = Kesh** (start → around the south-west → Dustveil). Reaching a route's end marks it done (placeholder goal, no story). |
| **Checkpoints** | Framer's 2 proposed checkpoints (tan diamond on a post, "PROPOSED CHECKPOINT" sign): **CP1** (-26.5, 15) and **CP2** (-39.6, -14.3). Walking into one (2.5 m) makes it the restart point. Also in F2 › Teleport. |
| **Mist + hide spots break sight** | A Hoarfrost-first mist cloud (the v5.1 Thermal pair combo) between a Thrall and you blocks its sight (`Detection.MistBlocks`); hide spots do too. (The child itself has no powers — mist is the hook for later Prologue beats / adult play.) |

Not built (waiting on Oriid's answers A, B, H): story beats, cutscenes, the escaped-slave run, real goals.

### Part 2 — first combat enemy AI (`scripts/Remiris/AI/EnemyAI.cs`, data rows in `EnemyDefs`)

| Feature | What it does |
|---|---|
| **Data-driven kinds** | `EnemyDefs.Table`: `cultist` (timber robes = flammable, 90 hp, 12 dmg, 0.7 s windup), `beast` (stone plates = not flammable, 140 hp, 16 dmg, 0.85 s windup), `thrall` (no attack, catches). Add a row to add an enemy. |
| **Same perception** | Uses the Prologue sight cone + hearing (`Perception.cs`), same Patrol / Suspicious / Search / Chase / GiveUp states. Hitting an unaware enemy alerts it instantly. |
| **Melee loop** | Chase → **Circle** (strafes at ~3.4–3.8 m) → **Approach** → **Windup** (telegraph: body glows pulsing red, claw raised, '!!') → **Strike** (hits if you're within reach and in front: damage + knockback) → **Recover** (open to punish) → Circle. |
| **Reactions** | **Stun (Volt)** or **Frozen** → Stunned (cancels a windup). **Burn (Pyre)** catches only on flammable gear (cultist yes, plated beast only heats) → 0.45 s stagger + burn ticks. **Frost (Hoarfrost)**, organic: Chilled = ×0.7 movement + timings, Frozen = locked up. **Pull (Draw well)** → no footing (staggered) while in the well, dragged in. **Push (Thrum repel / blast / big shove)** → staggered 0.6 s, Thrum's push is boosted ×6 so it reads on a 75–140 kg body. |
| **Lock-on** | Enemies are lock-on candidates like dummies (living, has health, not an ally). |
| **Spawning** | F2 › Spawn cultist / Spawn beast: in the plaza they cycle the 4 `EnemySpawn_*` markers; in the yard (no markers) 6 m in front of you. F2 › Clear enemies. Dead enemies drop and are removed after 2.5 s. |
| **Graybox look** | Capsule (cultist) / box (yard beast) body, glowing eyes, a claw bar, a translucent floor fan = its sight cone coloured by state, floating name + state + health label. |

**New controls:** `F8` Prologue child start / stop; F2 rows *Child mode*, *Prologue child (F8)*, *Spawn cultist*,
*Spawn beast*, *Clear enemies*; F2 teleports *Plaza: PrologueCP1 / PrologueCP2*. In child mode, crouch (`C` / pad B)
inside a green ring to hide.

**v5.2 design decisions (no ruling yet, easy to change):**
- F7 was already camera shake, so the Prologue entry is **F8** (+ the F2 button).
- The v2 fountain positions (±19.5, 2.5) replace the v1 positions; patrol waypoints that fell inside the dais / a
  fountain slide toward their loop centre, so the West and Breach loops bend around the fountains.
- Thrall sight is 13 m (not longer) so the plaza start, 14 m from the South loop, is out of sight; plus a 2 s grace after
  every (re)start so you can't be caught in a loop.
- Thralls exist only while the Prologue runs. Hidden = crouched in a hide spot, even right under a Thrall's nose.
- Hearing alone never starts a chase; only sight does.
- Enemies are RigidBody3D (like the dummies) so the existing Draw / Thrum / blast / melee physics apply unchanged.
- Goals: Ren → Citadel Spine stair, Kesh → Dustveil (both placeholders).

**v5.2 known gaps:** no pathfinding (simple feeler rays; a Thrall can snag on a stall corner, one Breach-loop leg grazes
the Cascade-1 conduit); no animation (state is shown by colour / label / claw pose); no enemy group tactics or
attack tokens (several enemies can strike at once); no audio for Thralls; the first-person camera doesn't lower for the
child (only the body shrinks); hide spots don't check whether a Thrall saw you go in; route lines are guidance only
(no failure for leaving them); no story beats / cutscenes / real goals (Oriid A, B, H); all numbers PROTOTYPE.


## What's new in v5.1 (playtest notes) — all new numbers are **PROTOTYPE** (`Constants.cs`, "v5.1" blocks)

| # | Feature | How it works |
|---|---|---|
| 1 | **Sprint + Embodiment modes** | New **Settings panel (F4, or F2 › Settings…)**, built from `GameSettings.Defs` (data-driven, saved to `user://settings.cfg`). Each of Sprint / Embodiment: **Toggle (default)** / **Hold** / **Release-slow**. Sprint toggle: tap Shift once, sprint ends when you stop moving forward or tap again. Sprint release-slow: sprint speed lasts **1 s** after release, then eases to run speed over **0.6 s**. Embodiment toggle: F starts it (10 s max), F again ends it early (no refund). Hold: embodied while F is held. Release-slow: on release the buff lingers **1 s** fading, then ends. |
| 2 | **Wall kicks** | Airborne + Space within **0.4 m** of any wall (8-direction probe, 0.15 s grace after touching) = kick away (**6.5 m/s**) and up (**0.95 × jump**), air control locked 0.2 s. The same wall can't be kicked twice in a row without landing, so two facing walls (a shaft) are a ladder, one wall isn't. Climb yard: 2.6 m shaft next to a 7.5 m roof. |
| 3 | **Sprint run-up** | Sprinting head-on (within ~45°) into a wall + Space (up to ~1.2 m out) = run straight up it at **8 m/s** for up to **4.5 m** of rise, then mantle (1.63 m reach) onto the top → **6 m max** (the plaza outer terrace height). Taller (yard 8 m block) = you fall back off (a wall kick is still available). Letting go of forward ends it. Mantle beats run-up beats ordinary jump beats wall kick. |
| 4 | **Variable jump** | Tap = the v5 jump (2.29 m). Holding Space past **0.12 s** cuts gravity to **×0.65** while rising, up to **0.45 s** → about **2.9 m** and a longer arc. Applies to ground jumps, wall jumps and wall kicks. |
| 5 | **Charge time** | Full charge **1.0 s** (v5 1.2 s). |
| 6 | **Ranges** (v5: 25 m all) | Thermal **30 m**, Gravitic **35 m**, Radiant **80 m** (`ThermalRange` / `GraviticRange` / `RadiantRange`). |
| 7 | **Charge scaling** | Potency = lerp(**0.5** tap → **1.25** full). Scales Volt shock damage (full = 25), Dawnlight heal amount (full = 37.5) and radius, Draw well / Thrum hill radius and lifetime, Thrum repel impulse. The heat / frost ladder steps already scaled with charge and are unchanged; status durations are not scaled (keeps stun / burn timings readable). |
| 8 | **Primary hand** | Settings › Primary hand: **Right (default)** / Left (VR: the primary maps to the VR dominant controller later). The primary hand's element sets the pair; the secondary always holds **the opposite side of that pair**. Wheel / Q / Z / MMB / G act on the primary; **Alt + them** picks for the secondary (the primary takes the partner). **Removed from v5:** free per-hand mixing (e.g. Pyre + Volt), same-power doubling (Pyre + Pyre ×1.6 "amplified") and the cross-pair combos (Burning shock, Frozen conduction, Sanctuary pulse). With one focus, that focus hand leads regardless of the setting. |
| 9 | **Embodiment swap** | While embodied, changing power swaps the Embodiment. One focus: **immediate**. Two foci: the primary hand's new element sets the aura; the old one keeps its visual (a fading outer shell) **and its effects** for **0.7 s** of overlap (speed / jump take the best of both), then ends. Timer is not reset. |
| 10 | **Pair combos** (both hands released within 0.25 s; **the side charged first** decides; size / damage scale with the average charge) | **Thermal:** Pyre first = **Thermal explosion** (radius 1.5→5 m, 10→45 damage, push 4→14 m/s, falls off to 50 % at the rim, heats flammables, allies spared). Hoarfrost first = **Mist cloud** (radius 2.5→6 m, 4→10 s): hosts inside are Shrouded, a lock-on loses them, you are concealed inside (`Detection.InMist / Visibility / CanSee` = the stealth hook for future enemy AI). **Radiant:** Dawnlight first = **Lightstep** teleport to the locked target (lands 1.6 m in front) or along line of sight to the aim point (10 m tap → 80 m full, finds standing room). Volt first = **Chain lightning** jumping through the air (no metal needed) to living non-allies: 25→60 total split evenly, 3→8 targets, 5→12 m hops, **every target fully stunned**; `WeatherHooks.Thunderstorm` + `SkyStrike` event = stub for the later sky strike. **Gravitic:** Draw first = **Gravity collapse**: a strong well pulls everything in (0.5→1.0 s) then an explosive repel (6→16 m/s, 5→25 damage). Thrum first = **Recoil burst** (GW proposal, unconfirmed): blast out first, then the well drags it back. Same-time press = the primary decides. |
| 11 | **Lock-on** | **T / pad RB** (pad Walk moved to light stick deflection). Locks the living non-ally nearest the view centre (40 m, 30° cone, line of sight, not in mist); press again to release. While locked: casts aim at it, Lightstep goes to it, melee swings face it, and the view eases toward it (soft lock, mouse still works). Drops when the target dies, goes beyond 50 m, is out of sight 1 s, or vanishes in mist. `LockOn.Targets` is a list with `MaxTargets` (1 today) + `Cycle()` so multi-target attacks can slot in later. |
| 12 | **Offset dual circles** | Charging both hands spreads the two hand seals 1.1 m apart and staggers them in height (first-charged higher); the two ground seals sit side by side (1.7 m) instead of stacking. |
| 13 | **Light Embodiment** | Dawnlight Embodied: **×3** move speed, **×3.5** jump speed, and **no speed loss on walls** (vertical wall-run climbs at full move speed, wall-runs keep full speed). |

**New controls:** `F4` settings panel (also F2 › Settings…), `T` / pad `RB` lock-on, hold `Space` for a higher jump,
`Shift` is now a toggle by default, `F` is now a toggle by default (press again = end early), `Alt` + wheel/Q/Z/G
picks for the secondary hand. Pad `RB` was Walk in v5 — walking on the pad is now just a light stick push.

**Climb yard (new, far west of the element yard; F2 › Checkpoint_YardClimb):** `RunUp6m` (sprint run-up and over),
`RunUp8m` (too tall, you fall back), and a wall-kick shaft (`ShaftWallW` 12 m wall + `ShaftRoof7_5m`, 2.6 m gap).

**v5.1 design decisions taken without a ruling (easy to change):** overlap = new Embodiment starts at once, old one
fades for 0.7 s (not "new starts after 0.7 s"); potency not applied to status durations; mist reuses the Shrouded
status; lightstep caps at the Radiant range; sprint toggle also ends when you stop moving forward; Recoil burst
(Thrum-first) is the GW proposal, waiting for Oriid; pad RB moved from Walk to Lock-on.

**v5.1 known gaps:** no enemy AI yet, so mist stealth only affects lock-on and `Detection` queries; thunderstorm sky
strike is an event hook only (no weather system); lock-on is single-target (structure only for multi); no in-game key
rebinding yet (bindings are data in `InputBindings`); VR primary hand is a setting only; run-up/kick numbers untuned
beyond the graybox.


## Open it

1. Install **Godot 4.7.x .NET** (the "Godot Engine - .NET" download, not the standard one) and the **.NET 8 SDK**.
2. Godot Project Manager → Import → pick `project.godot` in this folder.
3. Press **Build** (hammer, top right), then **Play (F5)**. Main scene: `scenes/main.tscn` (the element yard).
4. Click into the window to capture the mouse; `Esc` frees it. A gamepad works out of the box (see the controller table).

Command line (no editor):
```
dotnet build
godot --path .                                   # play
godot --headless --path . --fixed-fps 60 res://tests/core_loop_test.tscn   # automated test, exit 0 = pass
xvfb-run -a godot --rendering-driver opengl3 --path . res://tests/screenshots.tscn -- --slice-review   # one of the capture switches in ScreenshotDirector._Ready
xvfb-run -a godot --rendering-driver opengl3 --path . res://tests/plaza_shots.tscn -- --no-capture   # screenshots/22-26
```
Physics engine is **Jolt**, desktop renderer **Forward+** (GODOT_TRANSFER.md §1). Scenes come from `gen_scenes.py` /
`gen_plaza.py` and the Input Map from `gen_project.py` (all re-run for this build).

## Names (Oriid, v5) — one table: `scripts/Remiris/Shared/Elements.cs`

Internal ids (`Polarity` enum, save data, tests, rune spelling) did **not** change; only display names did.

| Pair (family) | Side 0 | Side 1 |
|---|---|---|
| **A — Thermal** | **Hoarfrost** — Ice (internal `Kinetic`) | **Pyre** — Fire (internal `Thermal`) |
| **B — Radiant** | **Volt** — Electricity (internal `Electrostatic`) | **Dawnlight** — Light (internal `Luminous`) |
| **C — Gravitic** | **Draw** — Gravity (internal `Gravitational`) | **Thrum** — Resonance (internal `Resonant`) |

**Embodied stays keyed to the internal slot**: Hoarfrost gets the *Kinetic* Embodied list (Momentum), Pyre the
*Thermal* list (Pyre), Volt the Electrostatic list, Dawnlight the Luminous list, Draw the Gravitational list, Thrum
the Resonant list. The HUD, wheel, help line, debug menu and screenshots use the new names everywhere.

## Controls — keyboard / mouse and gamepad

Bindings are data: `gen_project.py` (table `A`) writes the Input Map, `Core/InputBindings.cs` lists every action with
its display name and group, can `Rebind` / `ResetToDefaults`, and saves overrides to `user://bindings.cfg`
(loaded on start). Every gameplay action has a gamepad binding (asserted by the test).

| Action (Input Map name) | Keyboard / mouse | Xbox | PlayStation |
|---|---|---|---|
| Move (MoveForward/Back/Left/Right) | W A S D | Left stick | Left stick |
| Look (LookLeft/Right/Up/Down) | Mouse | Right stick | Right stick |
| Jump / mantle / wall-jump (Jump) | Space | A | Cross |
| Crouch (Duck) | C | B | Circle |
| Sprint (Sprint) | Shift | L3 (click left stick) | L3 |
| Stealth hold (v5.5.1; replaced Walk) | Left Ctrl | unbound (v5.1 pad walk = light stick push) | — |
| **Lock-on** (LockOn, v5.1) | T | RB | R1 |
| **Settings** (Settings, v5.1) | F4 | — (F2 menu › Settings…) | — |
| **Left hand** (HandLeft) | **LMB** | **LT** | **L2** |
| **Right hand** (HandRight) | **RMB** | **RT** | **R2** |
| Other side of the pair (PolaritySide) | MMB or G | R3 (click right stick) | R3 |
| Next / previous pair (PairNext / PairPrev) | Wheel up / Q, wheel down / Z | D-pad right / left | D-pad right / left |
| Radial wheel, hold (PolarityRadial) | R (aim with mouse) | D-pad up (aim with right stick) | D-pad up |
| Secondary-hand modifier (LeftHandMod; v5.1: picks for the secondary, primary takes the partner) | Alt (or hold LMB) | hold LT | hold L2 |
| Stance 1–4 direct (Stance1–4) | 1 2 3 4 | — (use toggle / pair) | — |
| Toggle stance inside pair (StanceToggle) | V | Y | Triangle |
| Swap stance pair (StancePair) | B | D-pad down | D-pad down |
| Embodied (Embodied) | F | LB | L1 |
| Fresh magazine (Use) | E | X | Square |
| Inventory (Inventory) | Tab | View / Back | Share / Create |
| **F2 debug menu** (DebugMenu) | F2 | Start / Menu | Options |
| Debug refill (Debug) | F3 | — | — |
| Help / mouse / shake / plaza / yard | H / Esc / F7 / F5 / F6 | — | — |

Dead zones: look 0.15, triggers 0.35, others 0.2. Right-stick look 3.0 rad/s yaw, 2.2 rad/s pitch (PROTOTYPE).

### Hands (dual-wielding, Oriid-approved) — *v5.1: per-hand mixing / doubling replaced by primary hand + pair combos, see the v5.1 table*

- Two hand slots, **Left Hand** and **Right Hand**; each holds a **weapon** or a **Remiris Focus**. The **Iron Maul is
  two-handed** (fills both; equipping a one-hand item afterwards frees the other hand).
- **LMB / LT uses the left item, RMB / RT the right item.** Weapon → swing; focus → hold to charge, release to cast.
- Default: Street Cleaver in the left hand, Remiris Focus in the right, a **second focus in the pack** (drag it onto
  the Left Hand slot in Tab to cast with both hands).
- **Each hand has its own element.** Scroll / Q / Z / MMB / G / the wheel act on the **right** hand; hold **Alt** (or
  hold LMB, or LT on a pad) and they act on the **left** hand. The wheel shows `[R]` / `[L]` marks and opens for the
  hand you are holding. The left hand defaults to the **other side** of the right hand's pair (R Hoarfrost → L Pyre).
- **Dual cast**: both hands release within **0.25 s** (PROTOTYPE).
  - **Same element** → one amplified cast: strength, radius and status duration **×1.6** for **×1.5** cost.
  - **Different elements** → a combo: both effect lists apply, plus bespoke touches:
    - **Burning shock** (Pyre + Volt): the arc carries fire — every struck flammable host also gets a heat step.
    - **Frozen conduction** (Hoarfrost + Volt): frozen/chilled hosts conduct like metal/wet, arc range ×1.5, and the
      arc leaves a frost step on organics it hits.
    - **Sanctuary pulse** (Dawnlight + Thrum): the heal also throws an ally-sparing repel hill that does **not** tax
      the operator's weight.
    - Any other mix: both lists apply, no bespoke extra.
- HUD: bottom-right hands panel — each hand's item, button and element with its own seal (charge/overload).

### Stances (two pairs)

| Pair | Toggle (V / Y) | Notes |
|---|---|---|
| **Movement pair**: Loose ↔ Tight | V flips Tight ↔ Loose | default Tight |
| **Combat pair**: Defensive ↔ Offensive | V flips Defensive ↔ Offensive | |

**B / D-pad down** swaps pair and returns to the stance you last used in that pair (per-pair memory). 1–4 still pick
directly. HUD stance line: `Stance: Tight (Loose / Tight)`.

## The three element pairs (one cast per element, ability lists in `Elements.cs`)

Every element has an **ability list** (`ElementAbilities.Table`: cast / passive / embodied entries with stable ids;
parked v4 verbs stay in the list as `UnlockedAtStart = false`). Each element keeps its own **magazine** (rack swaps on
selection, shared spares), base **cost**, **overload** load and **rune seal**. All world changes still go through
`StatusHost` → `StatusRules` (the only pairing table) or the Conduit verbs.

| Element | Cast (hold → release) | Passive | Rules (PROTOTYPE numbers) |
|---|---|---|---|
| **Hoarfrost** (Ice, 12) | Frost: chilled → frozen (slow) | Quench: cools the heat ladder, freezes surface water | **frost DoT only on organics** 3/s chilled, 6/s frozen; frozen ×0.5 slow, 6 s, thaws to chilled; non-organics say "not organic" (water on them still freezes) |
| **Pyre** (Fire, 15) | Ignite: heated → smolder → burn | Spread to flammable neighbours; wet → steam; oil flashes | **burn DoT only on flammables** 5/s, 8 s; metal / stone refuse ("not flammable") |
| **Volt** (Electricity, 14) | Shock: damage + **stun 1.5 s** on living hosts | Arc walk through metal / wet (4 m hops ×4) | 10–20 dmg by charge, split across struck living hosts; stunned tint #E1CDFF + "STUNNED" label |
| **Dawnlight** (Light, 10) | Mend: heals **you + allies** within 4.5 m of the aim point | Reveal / dazzle (non-allies) as a side effect | 15–30 HP by charge; the yard's **AllyDummy starts at 40/100** |
| **Draw** (Gravity, 18) | Well: pulls loose bodies to the aim point | Weld: a conduit hit is welded quiet | μ/π 0.3–0.9, G′ 60, 5 m, 3 s |
| **Thrum** (Resonance, 16) | Repel: push the hit body; on open ground a **hill** repels everything | Unbind: conduit rings, crystal detunes, welded prop released | push 8–45 N·s (v4 Kinetic push numbers); hill taxes operator gravity ×(1 + 0.6·μ/π) |

**Weld / unbind**: kept. Weld moved to Draw (a well on a conduit quiets it), unbind stays on Thrum. A ringing conduit
now also knocks the player back (7 m/s + 2 up, PROTOTYPE). Parked (in the table, disabled): Volt *load*, Dawnlight
*shroud* and *careless flare*, Thrum *weld prop*.

## Embodied (F / LB) — 10 s, cost 10, element = the selected right-hand element

Aura, particles and HUD bar in the element colour; the HUD shows `EMBODIED <name>` with the time left.

| Element (internal list) | Name | Buffs (PROTOTYPE unless Oriid's) |
|---|---|---|
| Hoarfrost (Kinetic) | Momentum | ×1.35 speed, ×1.5 jump; swings knock back 12 N·s; weapon +25 %; sprint **barges** dummies/props aside (4 m/s, 1.3 m) |
| Pyre (Thermal) | Pyre | heat trail (ember every 0.2 s, 1.6 s life); flammable aura 1.6 m ignites flammables every 0.5 s, **oil flashes** (8 self dmg); flame weapon (hits heat); warms you in the cold (+1.6 °C/s) |
| Volt (Electrostatic) | Static skin | **unlimited wall-run**; shock weapon (+6 dmg + stun); grab immunity via `PlayerController.TryGrab(attacker)` |
| Dawnlight (Luminous) | Become light | ×2.5 speed, ×3 jump (Oriid); **intangible** (no damage, but no attack/cast/items); translucent glow; **runs up walls** (6 m/s) |
| Draw (Gravitational) | Anchor | knockback taken ×0.2 (`IKnockbackable.ApplyKnockback`); props you walk into get ×4 shove (120 N base) |
| Thrum (Resonant) | Float | gravity ×0.55 (×0.35 falling), jump ×1.3 |

## F2 debug menu (F2 / Start)

Cheats: God mode, Unlimited powers (no cost / overload / magazine), Infinite stamina, Refill (= F3).
Teleport: Plaza Start / PostAwaken / Dais and Yard Spawn / Elements / Temperature / Parkour (loads the other scene if
needed). Time scale ×0.25 / 0.5 / 1 / 2. World: Spawn dummy (3 m ahead), HUD on/off, Zone + collision draw, FPS
counter, Noclip / fly (WASD + Space/C, 12 m/s). Embodied duration: default 10 s / 5 s / 30 s / infinite.
Element pairs: lock / unlock A, B, C (locked pairs are skipped by Q/Z and refused by the wheel). The menu frees the
mouse and blocks gameplay input while open. F3 refill is unchanged.

## Temperature test box (PROTOTYPE, weather groundwork)

West of spawn (x ≈ −34…−22, z ≈ 14…22, sign "TEMPERATURE TEST BOX"): a **COLD ZONE** and a **HOT ZONE**
(`World/TemperatureZone.cs`, 5.6 × 3 × 7.6 m each). The HUD "Body temp" bar shows °C and state.

| Number | Value |
|---|---|
| Neutral / range | 37 °C, clamped 32–42 °C |
| In a zone | moves toward 32 (cold) / 42 (hot) at 0.8 °C/s |
| Outside | drifts back to 37 at 0.4 °C/s |
| Cold (≤ 35 °C) | movement ×0.85 |
| Hot (≥ 39 °C) | stamina drain 4/s |
| Pyre Embodied | warms +1.6 °C/s (beats the cold zone), up to 38 °C |

## What's in the levels

- `scenes/main.tscn` — the **element yard** (meters, Y-up): spawn, 3 training dummies (100 HP, organic) + **AllyDummy**
  (ally, starts 40/100), 8 kg / 40 kg crates, wall-run lane (x −15 / −21), mantle stairs → rooftops, far tower,
  element yard (timber, wet timber, oiled crate, brass post between DummyD/E, conduit + crate), temperature box, and
  checkpoint markers `Checkpoint_YardSpawn / YardElements / YardTemperature / YardParkour`.
- `scenes/plaza.tscn` — the equinox plaza (unchanged layout; checkpoints PlazaStart / PostAwaken / Dais).

## What's implemented (verified by `tests/core_loop_test.tscn`, v5.1: 195/195 passing; results in `tests/last_test_results.txt`)

| System | Checks |
|---|---|
| Walk / run / sprint / crouch, jump, mantle, wall-run, stance melee, health, whiff (v4, unchanged) | ✅ |
| v4 Kinetic push/heavy/pull **rewritten** as Thrum repel (heavy moves less) and Draw well; refusal on empty magazine | ✅ |
| Names table, ability lists, default hands; Q / Z / wheel / G / MMB, Alt → left hand, radial wheel (6 wedges, dead zone, right stick, locked pair), HUD pair lines | ✅ |
| Pyre ladder + metal refuses; Hoarfrost "not organic" on timber, organics chill/freeze/frost DoT; wet → steam; frozen/thaw; 13 tints; runes; seals | ✅ |
| Volt damage + stun + wear-off, post arc split; Dawnlight heals self + ally, flare reveal; Draw well, Thrum hill + operator weight; conduit unbind/weld/knockback; per-element magazines | ✅ |
| Embodied ×6 (cost, duration, aura, HUD, every buff incl. `TryGrab`, `ApplyKnockback`, wall climb, expiry) | ✅ |
| Hands: default hands/orbs, 2nd focus casts left element, maul 2H (RMB swings), 1H frees the other hand, dual Pyre amplify (cost ×1.5, duration ×1.6), dual Volt amplify, slow second release = two singles, Burning shock, Frozen conduction, Sanctuary pulse | ✅ |
| Stance pairs (V / B sequence with memory) | ✅ |
| Controller: every gameplay action has a pad binding, LT/RT hands, pad jump, right-stick look, D-pad pair, R3 side, Y stance, Rebind / Reset | ✅ |
| Temperature: cold, slow, Pyre warming, drift, hot stamina drain | ✅ |
| F2 menu: open/gating, god, powers, stamina, refill, time scales, spawn dummy, HUD / draw / FPS, Embodied 5 s + infinite, lock pair, noclip, yard + plaza teleports | ✅ |
| Inventory: loadout, weight, drag focus / maul onto hand slots, crystal refused by a hand | ✅ |

## Inventory and visible equipment (Build step 2)

Doc basis: BUILD_CONTEXT §7 "Grid + weight + equip weapon/magazine. StanceCombat reads equipped weapon stats", the
9-def starter catalog and default loadout; ALPHA_SPRINT W2D1-01…05 (8×6 grid, drag-drop onto empty cells, Weapon +
Magazine equip slots, Tab toggles and blocks attacks, weight / max weight labeled and enforced, use consumables);
GODOT_TRANSFER ("Control grid with Godot drag-and-drop `_GetDragData` / `_DropData`"). The original
InventoryComponent.cs isn't on disk, so the model is rebuilt from that description.

- `Items/ItemDefinition.cs`, `Items/ItemDatabase.cs`: exactly the 9 starter ids, no invented extras.
- `Inventory/InventoryComponent.cs`: 8×6 occupancy grid, w×h footprints, stack merge, max weight, Equip
  (the old item swaps into the freed cells), Unequip, Use.
- `UI/InventoryPanel.cs`: the panel, grid view and equip slots (Godot drag-and-drop), the weight bar and an info box.
- `Player/EquipmentVisuals.cs`: shows the weapon in the hand (one placeholder silhouette per class: cleaver blade,
  flechette spike, needle stiletto, maul), the equipped crystal glowing in its polarity colour on the left hip, and up
  to 3 consumable pouches/vials on the belt.
- Equipping a weapon sets StanceCombat's damage, swing time and reach. Equipping a crystal selects its polarity.

| Item | Doc | PROTOTYPE size · kg · stats |
|---|---|---|
| Street Cleaver | Slash, Kinetic, player default | 1×3 · 3.0 · 20 dmg, swing ×1.0, reach ×1.0 (unchanged) |
| Guard Flechette | Pierce, Veiled Flame, Luminous | 1×4 · 2.2 · 17 dmg, ×0.9, reach ×1.25 |
| Shadow Needle | Jab, Syndicates, Electrostatic | 1×2 · 0.8 · 12 dmg, ×0.7, reach ×0.85 |
| Iron Maul | Blunt, Gravitational | 2×3 · 6.5 · 32 dmg, ×1.4, reach ×1.05 |
| Kinetic / Thermal crystal (basic) | magazines | 1×1 · 0.5 · 30 charge |
| Resonant crystal (refined) | magazine | 1×1 · 0.6 · 45 charge ("refined" read as bigger) |
| Echo Vial (Harmony) | consumable | 1×1 · 0.3 · stack 5 · +35 energy |
| Festival Skewers | consumable | 1×1 · 0.4 · stack 5 · +25 HP, +40 stamina |

**Default layout (PROTOTYPE).** Equipped: Street Cleaver and Kinetic crystal (the doc's loadout). Grid: Echo Vial ×3
at (0,0) and Festival Skewers ×2 at (1,0). This build also carries a **test kit** so there's something to swap:
Thermal crystal (2,0), Resonant crystal (3,0), Iron Maul (0,2), Guard Flechette (2,2), Shadow Needle (3,2).
Total 15.8 kg (v4) of a PROTOTYPE 25 kg max. Unarmed is 5 dmg, short reach (PROTOTYPE).


**v5 hands:** the Weapon slot became **Left Hand** + **Right Hand** (weapon or focus; maul fills both). New item
**Remiris Focus** (1×2 · 0.4 kg, PROTOTYPE): one is equipped in the right hand, a second sits in the pack at (4,0).
Defaults now total **16.6 kg** (10 defs). Focus orbs float beside each hand in that hand's element colour.


## Where the numbers come from

Conversion is done once in `scripts/Remiris/Shared/Constants.cs`: raw inch values ÷ 39.37 (GODOT_TRANSFER.md §2).

| Constant | Value | Source |
|---|---|---|
| Walk / Run / Sprint / Jump | 180 / 320 / 420 / 380 in/s → 4.57 / 8.13 / 10.67 / 9.65 m/s | IMPLEMENTATION.md "Tunable constants"; GODOT_TRANSFER.md §2 |
| Gravity | 800 in/s² → 20.32 m/s² (kept, not retuned to 9.8) | IMPLEMENTATION.md; GODOT_TRANSFER.md §2 |
| Wall-run min speed / duration | 220 in/s → 5.59 m/s / 1.8 s | IMPLEMENTATION.md |
| Mantle reach | 64 in → 1.63 m | IMPLEMENTATION.md; GODOT_TRANSFER.md §2 |
| Capsule | 72 × 16 in → 1.83 m tall, 0.41 m radius | GODOT_TRANSFER.md §2; IMPLEMENTATION.md (~1.83 m / ~0.4 m) |
| Embodied | speed ×1.35, jump ×1.5 (base); **10 s, cost 10 (Oriid v5; docs say 6 s)** | IMPLEMENTATION.md + Oriid |
| Energy | max 100, regen 4/s, overload at 95, magazine 30 | IMPLEMENTATION.md |
| Attack cooldown / stance switch | 0.55 s / 0.35 s | IMPLEMENTATION.md |
| Swing watchdog | 2.5 s | GODOT_TRANSFER.md (StanceCombat) |
| Polarity base costs | Kinetic 12, Thermal 15, Electrostatic 14, Gravitational 18, Luminous 10, Resonant 16 | IMPLEMENTATION.md |
| Stance roles | Loose agile/low dmg, Tight balanced, Defensive parry/reduced dmg, Offensive power/commitment | CANON.md §6 |
| Magazine + energy cost, magazine required, heavy moves less, Exploding dump | rules | CANON.md §5, ALPHA_PLAN A7, ALPHA_SPRINT W1D4/W2D3 |

**Prototype-only numbers (not in any doc — please tune or replace):**

| Stance | Swing speed | Swing time | Damage ×20 | Stamina | Reach | Incoming dmg | Move speed |
|---|---|---|---|---|---|---|---|
| Loose | 1.30 | 0.42 s | 0.75 (15) | 8 | 1.5 m | ×1.0 | ×1.10 |
| Tight | 1.00 | 0.55 s | 1.00 (20) | 12 | 1.6 m | ×1.0 | ×1.00 |
| Defensive | 0.85 | 0.65 s | 0.60 (12) | 10 | 1.5 m | ×0.5 | ×0.85 |
| Offensive | 0.70 | 0.79 s | 1.50 (30) | 20 | 1.8 m | ×1.25 | ×0.95 |

Also prototype: base weapon damage 20 (Street Cleaver stats aren't in the docs), stamina (100, regen 20/s
after 0.8 s, sprint 15/s), swing phase split 30/25/45 %, overload Critical 120 / Exploding 140, vent 5/s
after 1.5 s, dump radius 5 m / 30 N·s / 20 dmg, charge time 1.2 s, cast cost scales 50–100 % with charge,
Thrum (ex-Kinetic) impulse 8–45 N·s over 25 m, 4 spare magazines, crouch 1.2 m at half walk
speed, wall-run gravity ×0.15, wall-jump 6 m/s out + 0.8× jump up, mantle 0.3 s, camera boom 3.5 m.


**v5 PROTOTYPE numbers** (all in `Shared/Constants.cs` unless noted): dual window 0.25 s, same-element amp ×1.6 for
cost ×1.5 (`PolarityCaster`); Frozen-conduction arc range ×1.5; frost DoT 3 / 6 per s; shock 10–20 dmg, stun 1.5 s;
heal 15–30, radius 4.5 m; repel 8–45 N·s; Embodied weapon +25 %, swing knockback 12 N·s, barge 4 m/s / 1.3 m, heat aura
1.6 m / 0.5 s, trail 0.2 s / 1.6 s, oil flash self-damage 8, shock weapon +6, knockback taken ×0.2, push 120 N ×4,
wall climb 6 m/s, float gravity ×0.55 / ×0.35 falling / jump ×1.3, player mass 80 kg; conduit player knockback 7 m/s;
body temperature (table above); right-stick look 3.0 / 2.2 rad/s; noclip 12 m/s; Remiris Focus 1×2 / 0.4 kg;
AllyDummy start 40 HP. Oriid's own numbers: Embodied 10 s / cost 10, Dawnlight ×2.5 speed / ×3 jump.


## Layout of the code (v5 additions marked +)

v5.1 additions: `Core/GameSettings.cs` (settings defs, ActivationLatch, save/load), `UI/SettingsMenu.cs` (F4 panel),
`Player/LockOn.cs`, `Remiris/ComboField.cs` (gravity collapse / recoil phases), `Remiris/Detection.cs` (mist stealth
queries + WeatherHooks), `Tests/CoreLoopTestV51.cs` (the v5.1 checks). Changed: `ParkourMovement` (sprint modes,
variable jump, wall kicks, run-up, no wall speed loss), `PolarityCaster` (primary hand, potency, ranges, pair combos,
offset seals, lock aim), `EmbodiedRemiris` (swap + overlap, linger), `PlayerController`, `RemirisHud`, `DebugMenu`,
`FieldZone` (Mist), `gen_scenes.py` (climb yard), `gen_project.py` (LockOn, Settings, pad Walk).

```
scripts/Remiris/
  Shared/Constants.cs, Enums.cs          inch→meter port boundary, enums, every PROTOTYPE number
+ Shared/Elements.cs                      THE name table (pairs, display names), ability lists, DebugSettings
+ Shared/IKnockbackable.cs                knockback hook (player, Draw Embodied)
  Core/InputActions.cs                    Input Map action names (HandLeft/HandRight, PairNext/Prev, PolaritySide…)
+ Core/InputBindings.cs                   bindings as data: table, describe, rebind, reset, save/load overrides
  Player/PlayerController.cs              hands mapping, dual cast, Embodied hooks (TryGrab / ApplyKnockback), noclip
+ Player/BodyTemperature.cs               body temperature (PROTOTYPE)
  Player/EquipmentVisuals.cs              weapon per hand, focus orbs, hip crystal, belt pouches
  Movement/ParkourMovement.cs             walk/run/sprint/crouch/jump, wall-run (+unlimited / vertical), mantle
  Combat/StanceCombat.cs, StanceProfiles.cs   phase machine + per-stance table
  Remiris/RemirisEnergy.cs                energy, per-element magazines, overload ladder + dump
  Remiris/PolarityCaster.cs               per-hand charge/release, six element casts, dual amplify + combos
  Remiris/EmbodiedRemiris.cs              per-element Embodied buffs + aura
  Remiris/FieldZone.cs, PolarityFx.cs     well / hill / flare zones; VFX primitives
  World/StatusHost.cs, StatusRules.cs     status bus + the only pairing table (incl. stunned, organic/flammable gates)
+ World/TemperatureZone.cs                hot / cold zones
  World/TrainingDummy.cs, Conduit.cs      dummies (ally flag, start health), conduit
  UI/RemirisHud.cs                        HUD: pair panels, hands panel + per-hand seals, Embodied timer, body temp, FPS
  UI/PolarityPicker.cs                    radial wheel: 3 pairs × 2 sides, per hand, mouse or right stick
+ UI/DebugMenu.cs                         F2 menu
  UI/InventoryPanel.cs, Inventory/…, Items/…   grid, hand slots, drag-and-drop, item defs
  Tests/CoreLoopTest.cs, ScreenshotDirector.cs, PlazaShots.cs
```

## Known gaps / conflicts

- **Runes still spell the internal names** (KINETIC, THERMAL…): the rune atlas encodes letters, and the new names
  weren't cleared with the art lead. One-line change in `RuneScript` if wanted.
- **Hoarfrost on non-organics**: no frost on crates/posts (organics-only rule), but surface **water** still freezes, so a
  wet crate can be frozen. A dry timber crate just says "not organic".
- **Zone + collision draw** only shows collision shapes created after it is switched on (Godot limit); zones
  (temperature, wells, hills) always draw.
- Embodied's ×1.5 base jump makes the 6 m wall-run lane easy to overshoot; the test enters the wall from the side.
- Stance pairs: 1–4 have no pad buttons (pad uses Y toggle + D-pad down pair swap).
- Parked v4 verbs (Volt load, Dawnlight shroud / careless flare, Thrum prop weld) are in the ability table, disabled.
- **No animations.** Swing timing is the C# timer; AnimationPlayer hooks not wired.
- No parry / StanceMatchup counter cycle, poise, lock-on, enemy AI, or dummies that fight back; statuses (stun, slow,
  dazzle) only show and tick until AI exists.
- Headless drag-drop test: the headless display server has no mouse position, so the test presses/moves the mouse for
  real and hands the live drag data to `_CanDropData` / `_DropData`.
- No controller inventory navigation, item pickup/loot, apparel or accessory slots; no `RemirisGame` autoload.
- Feel hasn't been tuned by hand; this box has no GPU or gamepad (pad input is verified through Godot's input events).
- Screenshots were rendered with the OpenGL Compatibility fallback (llvmpipe). On a real GPU it runs Forward+.

### v6.2.1 (working tree): light / heavy syncs
A sync is LIGHT when both hands have charged together for 1.0 s or less at the first release (`LightSyncMaxDualHold`, PROTOTYPE) and HEAVY when longer. Strength still averages the two charges. Volt + Dawnlight has four syncs, picked by the HELD power: held Volt gives Chain lightning (light) or Lightning Strike + chain (heavy); held Dawnlight gives Lightstep (light) or Radiant step (heavy). A same-frame release uses the primary hand's power. Thermal: Mist (light) or Explosion (heavy). Gravitic: Recoil (light) or Collapse (heavy). For other pairs, the heavy version is a placeholder at x1.5. Solo Volt hits a single target (Oriid canon). See PENDING_FIXES.md.

### v6.2.1 (working tree): wall stick / run-up, Test Grounds
- Run head-on at a wall, jump, and hold jump: you stick for a moment. Keep holding to run up and mantle a ledge of 6 m or less. Release jump and press it again to kick away. Walls taller than 6 m: you slide down slowly and can kick off the whole time. Kids can't do this.
- Title and pause menus have **TEST GROUNDS**. It opens the DebugRoom at the hub. Quit to Title from the pause menu returns.

### v6.2.1 (working tree): Muster Yard
Test Grounds / F2 Debug Room now builds Framer's Muster Yard v2.1 around the existing hub (0,8) and duel ring (0,-8). Districts: Parkour Gym (adult wall-run strip), Stealth Lane, Fighting Range (metronome Warden), Powers Yard, Elements Annex (temperature box). Density Lab is outline-only. See PENDING_FIXES.md.

## Versioning (Oriid canon)
Every addition or tweak bumps the patch by 0.0.1 (e.g. v6.2.1 → v6.2.2 → v6.2.3). Muster Yard ships as **v6.2.3**.


### v7.0 (candidate, not tagged)
Focusing is charging. Each hand stores seconds. A single hold at or under 1.5s is light and over 1.5s is heavy, capped at 3s, and it does not fire until you let go. Both hands held past a 0.16s tap window are a dual focus, cap 4s. Seconds already charged stay: 3s on a 4s circle reads 75%. The pool is the sum of the two hands. At or under 3s is dual light; over 3s is dual heavy. Releasing one hand casts the power that is still held. Releasing both inside the tap window cancels. Quick taps, including both at once, are two solo casts. After a dual, both charges reset and the held hand starts charging again. Letting the other trigger go uses the pool as it is now. One-shot teleports do not repeat. Cleanup runs on menu, death, grab, cutscene, and fall/respawn, and a trigger still held when a menu closes does not ghost-cast.

Dawnlight: light beam, charged beam with a small burst, Flash Step, aimed teleport then a short hop and hover while that trigger stays down. Other duals are pending. The old pair names remain in the lookup tables and are not the live router. The charge ring is the hand's magic circle. See PENDING_FIXES.md.

### v6.2.10 (review, not tagged)
Responsive HUD, Auto resolution plus a confirm-or-revert display preview, F2/F3 placed in the marked regions, sustained field syncs while both hands are held, and the v6.2.10 pad chords (D-pad cycle, D-pad down polarity + reverse, L1+Triangle inventory, R1+Triangle embodiment). See PENDING_FIXES.md.

### v6.2.7 TuningExport
- F2/F3 tuning panel: **Save** writes overrides to `user://tuning_user.json` (loads on start; Reset drops that key from the save).
- **Export changes** writes a changes-only JSON (`header.version` / `timestamp` / `title` + per-key `default`/`value`) to `Documents/Remiris/tuning_exports/` when Documents resolves, else `user://tuning_exports/`. Filename: `tuning_<GameTitle.Build>_YYYY-MM-DD_HHMM.json` (adds `_2`, `_3`, … if the name exists — never overwrites). Path is toasted and copied to the clipboard.
- **Dev bake helper** (not in shipped UI): from a running debug build or test, call `Remiris.Tuning.LiveTuning.BakeExportToDefaults("/abs/path/to/export.json")` to merge the export's `changes` into `res://tuning/tuning_defaults.json`. Covered by CoreLoopTestV627 T6.

### v6.2.4 (working tree): live tuning panel + world stations
Oriid-approved live tuning (Duke brief + Researcher sample). One `LiveTuning` registry + `tuning/tuning_defaults.json`; F2 Tuning tab and five Muster Yard world stations (Fighting parry dial, Parkour wall-stick lever, Powers heavy-threshold slider, Annex mud weight, Hub stamina dial + full panel). File watcher, export-only-changed notes with build header and `[source]` tags, clipboard, A/B presets. Default launch is **borderless fullscreen**. Menus: **Cross/Xbox A = confirm**, **Circle/Xbox B = back** (Cross is the south button, not Xbox X). Test Grounds + stations stay unlocked for Oriid (TN-2/WS-2); no player lock yet. World stations use Dead Space hologram look (WS-4). See PENDING_FIXES.md.
 
