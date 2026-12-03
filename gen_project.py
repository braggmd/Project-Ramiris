# Generates project.godot (with the Input Map). Kept in repo so bindings are reproducible.
# Frozen: the writer below still emits config/name v6.2.3 and only the SceneSwitcher autoload.
# Running it would overwrite the live project.godot. Delete the next three lines to generate again.
import sys
sys.stderr.write("gen_project.py refused to run: it would overwrite project.godot with a stale v6.2.3 project and drop autoloads.\n")
sys.exit(1)
K = {c: ord(c) for c in "ABCDEFGHIJKLMNOPQRSTUVWXYZ"}
SPECIAL = 1 << 22
KEYS = dict(SPACE=32, SHIFT=SPECIAL + 21, CTRL=SPECIAL + 22, ALT=SPECIAL + 24, ESC=SPECIAL + 1, F1=SPECIAL + 28, F2=SPECIAL + 29, F3=SPECIAL + 30,
            F4=SPECIAL + 31, F5=SPECIAL + 32, F6=SPECIAL + 33, F7=SPECIAL + 34, F8=SPECIAL + 35, TAB=SPECIAL + 2, ONE=49, TWO=50, THREE=51, FOUR=52, FIVE=53, SIX=54, SEVEN=55, EIGHT=56, NINE=57)
def key(code, loc=0): return f'Object(InputEventKey,"resource_local_to_scene":false,"resource_name":"","device":-1,"window_id":0,"alt_pressed":false,"shift_pressed":false,"ctrl_pressed":false,"meta_pressed":false,"pressed":false,"keycode":0,"physical_keycode":{code},"key_label":0,"unicode":0,"location":{loc},"echo":false,"script":null)'
def mb(i): return f'Object(InputEventMouseButton,"resource_local_to_scene":false,"resource_name":"","device":-1,"window_id":0,"alt_pressed":false,"shift_pressed":false,"ctrl_pressed":false,"meta_pressed":false,"button_mask":0,"position":Vector2(0, 0),"global_position":Vector2(0, 0),"factor":1.0,"button_index":{i},"canceled":false,"pressed":false,"double_click":false,"script":null)'
# Joypad (SDL / Godot JoyButton + JoyAxis numbering; Godot maps Xbox and PlayStation pads onto the same layout:
# A=Cross, B=Circle, X=Square, Y=Triangle, Back/View=Share, Start=Options, LB/RB=L1/R1, LT/RT=L2/R2).
JB = dict(A=0, B=1, X=2, Y=3, BACK=4, GUIDE=5, START=6, L3=7, R3=8, LB=9, RB=10, DUP=11, DDOWN=12, DLEFT=13, DRIGHT=14)
JA = dict(LX=0, LY=1, RX=2, RY=3, LT=4, RT=5)
def jb(i): return f'Object(InputEventJoypadButton,"resource_local_to_scene":false,"resource_name":"","device":-1,"button_index":{i},"pressure":0.0,"pressed":false,"script":null)'
def ja(axis, val): return f'Object(InputEventJoypadMotion,"resource_local_to_scene":false,"resource_name":"","device":-1,"axis":{axis},"axis_value":{val},"script":null)'

# THE binding table: action -> (events, deadzone). InputBindings.cs mirrors the action list for a later remap screen.
A = {
 "MoveForward": [key(K['W']), ja(JA['LY'], -1.0)], "MoveBack": [key(K['S']), ja(JA['LY'], 1.0)],
 "MoveLeft": [key(K['A']), ja(JA['LX'], -1.0)], "MoveRight": [key(K['D']), ja(JA['LX'], 1.0)],
 "LookLeft": [ja(JA['RX'], -1.0)], "LookRight": [ja(JA['RX'], 1.0)], "LookUp": [ja(JA['RY'], -1.0)], "LookDown": [ja(JA['RY'], 1.0)],
 "Jump": [key(KEYS['SPACE']), jb(JB['A'])], "Sprint": [key(KEYS['SHIFT']), jb(JB['L3'])],
 # v5.7 (Oriid final): LB / Left Ctrl = CONTEXT. Out of combat the stealth hold; in combat tap = parry, hold = Offense / Defense
 # (Defense: hold = guard). Embodied moved off LB (to D-pad right / F), which fixes the adult pad stealth bug.
 "Stealth": [key(KEYS['CTRL'], loc=1), jb(JB['RB'])],   # v6 t75u (see Core/PadMap.cs)
 "Duck": [key(K['C'])],   # v6 t75u: pad crouch = double tap RB; pad prone open   # v5.7: tap = crouch toggle, hold = prone (was pad B)
 "HandLeft": [mb(1), ja(JA['LT'], 1.0)], "HandRight": [mb(2), ja(JA['RT'], 1.0)],
 "PolaritySide": [mb(3), key(K['G']), jb(JB['DLEFT'])],   # v5.7: polarity swap (was R3)
 "PairNext": [mb(4)], "PairPrev": [mb(5)],   # v5.7: power sets are gone; the mouse wheel cycles a hand's power (Alt = left). Q / Z / D-pad freed
 "LeftHandMod": [key(KEYS['ALT'])],
 "PolarityRadial": [key(K['R']), jb(JB['LB'])],   # v6 t75u
 "HotkeyRadial": [key(K['Z']), jb(JB['DDOWN'])],   # v5.7: hold = hotkey wheel (1-9)
 "Dodge": [key(K['Q']), jb(JB['B'])],               # v5.7: tap + direction = slide dodge; hold + LT / RT = two-hand that weapon
 "Hotkey1": [key(KEYS['ONE'])], "Hotkey2": [key(KEYS['TWO'])], "Hotkey3": [key(KEYS['THREE'])], "Hotkey4": [key(KEYS['FOUR'])], "Hotkey5": [key(KEYS['FIVE'])],
 "Hotkey6": [key(KEYS['SIX'])], "Hotkey7": [key(KEYS['SEVEN'])], "Hotkey8": [key(KEYS['EIGHT'])], "Hotkey9": [key(KEYS['NINE'])],
 "Embodied": [key(K['F']), jb(JB['DRIGHT'])], "Use": [key(K['E']), jb(JB['X'])],
 "LockOn": [key(K['T']), jb(JB['R3'])],   # v6 t75u "Settings": [key(KEYS['F4'])],
 "Debug": [key(KEYS['F3'])], "DebugMenu": [key(KEYS['F2'])], "DebugGodmode": [key(KEYS['F1'])],  # F1 = Debug Godmode preset. F2 opens the menu that contains the same row.
 "ToggleHelp": [key(K['H'])], "ReleaseMouse": [key(KEYS['ESC']), jb(JB['START'])], "Inventory": [key(KEYS['TAB']), jb(JB['Y'])],
 "ToggleShake": [key(KEYS['F7'])], "Prologue": [key(KEYS['F8'])], "LoadPlaza": [key(KEYS['F5'])], "AiDebugView": [key(KEYS['F5'])], "LoadTestYard": [key(KEYS['F6'])],
}
DEADZONE = {"LookLeft": 0.15, "LookRight": 0.15, "LookUp": 0.15, "LookDown": 0.15, "HandLeft": 0.35, "HandRight": 0.35}
out = """; Engine configuration file. Generated by gen_project.py (safe to edit in the Godot editor afterwards).
config_version=5

[application]

config/name="Remiris Core-Loop Test v6.2.3"
config/description="v5.7 mechanics test (demo notes part 1: wall catch / vault, free power mixing, save menu, feel pass; title / settings / pause + saves, Calm Festival, lights, attack crowd): parkour, stance melee, Remiris element pairs and combos, lock-on, the powerless-child Prologue stealth plaza, the first melee enemy AI and the shared Festival run (child Prologue: cutscene, 3 hits, lunge / stun / grab + skill check, Thralls of the Unknown with cult handlers on the main path to the Citadel stair; v5.5 child body, difficulty, rock distraction, chase presentation, hide-spot inspection; v5.5.1 stealth hold replaces held breath)."
run/main_scene="res://scenes/title.tscn"
config/features=PackedStringArray("4.7", "C#", "Forward Plus")

[autoload]

SceneSwitcher="*res://scripts/Remiris/Core/SceneSwitcher.cs"

[display]

window/size/viewport_width=1600
window/size/viewport_height=900

[dotnet]

project/assembly_name="RemirisTest"

[input]

"""
for name, evs in A.items():
    out += f'{name}={{\n"deadzone": {DEADZONE.get(name, 0.2)},\n"events": [{", ".join(evs)}]\n}}\n'
out += """
[physics]

3d/physics_engine="Jolt Physics"
common/physics_ticks_per_second=60

[rendering]

renderer/rendering_method="forward_plus"
renderer/rendering_method.mobile="mobile"
anti_aliasing/quality/msaa_3d=2
limits/opengl/max_lights_per_object=32
"""
open("project.godot", "w").write(out)
print("project.godot written")
