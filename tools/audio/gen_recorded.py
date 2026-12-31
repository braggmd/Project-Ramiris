#!/usr/bin/env python3
"""12/31, Claude: recorded sounds by Kenney (kenney.nl, CC0) in place of sounds made by code: footsteps, blows, guards, things breaking, menus.
  python3 tools/audio/gen_recorded.py SOUNDS_DIR [--out DIR] [--only a,b]
SOUNDS_DIR = package/public/sounds of the npm package game-sound-effects 0.2.6 (Kenney's packs, silence trimmed). Only his folders are read:
impact-sounds, rpg-audio, interface-sounds. A sound is one or more recordings laid over each other; "old" is the sound made by code, taken from
commit BASE, kept underneath where no recording exists (the air of a swing). Every take is set to the loudness of the sound it replaces
(loudest 50 ms), so the mix stays as it was. Take 1 goes to audio/sfx/ID, the others to audio/sfx/takes/ID_2.ogg and on."""
import os, subprocess, sys, wave, io
import numpy as np
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..")); SR = 44100; BASE = "2125b3f"
IMP, RPG, UI = "impact-sounds/", "rpg-audio/", "interface-sounds/"
def I(n, g=0, s=1.0, at=0.0): return ([f"{IMP}{n}_00{k}" for k in range(5)], g, s, at)
def R(ns, g=0, s=1.0, at=0.0): return ([RPG + n for n in ns.split()], g, s, at)
def U(n, g=0, s=1.0, at=0.0): return ([UI + n], g, s, at)
OLD = lambda g=0: (["old"], g, 1.0, 0.0)
CLOTH = "cloth2 cloth4 cloth3 cloth1"
# id: (takes, seconds, layers)
RECIPES = {
    "step_stone": (5, .25, [I("footstep_concrete")]), "step_wood": (5, .3, [I("footstep_wood")]), "step_grass": (5, .3, [I("footstep_grass")]),
    "step_snow": (5, .35, [I("footstep_snow")]), "step_dirt": (5, .3, [R("footstep00 footstep01 footstep02 footstep03 footstep07")]),
    "step_metal": (5, .35, [I("footstep_concrete"), I("impactMetal_light", -7)]), "step_ice": (5, .28, [I("footstep_concrete"), I("impactGlass_light", -11, 1.2)]),
    "step_land": (4, .45, [I("impactSoft_heavy"), R(CLOTH, -8)]), "hulk_step": (4, .55, [I("impactSoft_heavy", 0, .62), I("impactMining", -8, .7)]),
    "hit_slash": (5, .32, [I("impactPunch_medium"), R("knifeSlice knifeSlice2", -2, 1.7)]), "hit_pierce": (5, .25, [I("impactSoft_medium"), R("chop", -3, 1.3)]),
    "hit_jab": (5, .18, [I("impactPunch_medium", 0, 1.35)]), "hit_unarmed": (5, .28, [I("impactPunch_medium")]),
    "hit_blunt": (5, .4, [I("impactPunch_heavy"), I("impactWood_heavy", -7)]), "hit_heavy": (5, .45, [I("impactPunch_heavy", 0, .8), I("impactSoft_heavy", -3)]),
    "block": (5, .4, [I("impactPlate_medium"), I("impactWood_medium", -4)]), "guard_clash": (4, .35, [I("impactMetal_light"), I("impactPlate_heavy", -4)]),
    "parry": (4, .75, [I("impactPlate_light", 0, 1.35), I("impactBell_heavy", -11, 1.5)]), "deflect": (4, .45, [I("impactPlate_light", 0, 1.6)]),
    "guard_up": (2, .25, [R("handleSmallLeather handleSmallLeather2"), R("metalLatch", -6, 1.2)]),
    "posture_hit": (4, .3, [I("impactSoft_medium"), I("impactWood_medium", -3)]), "posture_break": (3, .8, [I("impactPlate_heavy"), I("impactPunch_heavy", -2, .8), OLD(-9)]),
    "mat_metal": (4, .45, [I("impactMetal_medium")]), "mat_wood": (4, .35, [I("impactPlank_medium")]), "mat_stone": (4, .35, [I("impactMining", 0, 1.3)]),
    "mat_crystal": (4, .55, [I("impactGlass_medium", 0, 1.2)]), "mat_ice": (4, .3, [I("impactGlass_heavy", 0, .9)]),
    "break_glass": (3, .7, [I("impactGlass_heavy"), I("impactGlass_medium", -3, 1, .05)]), "break_crystal": (3, .8, [I("impactGlass_medium", 0, 1.3), I("impactGlass_light", -3, 1.4, .07), OLD(-12)]),
    "break_ice": (3, .6, [I("impactGlass_heavy", 0, .75), I("impactMining", -7, 1.3)]), "break_metal": (3, .9, [I("impactMetal_heavy"), I("impactPlate_heavy", -2, .8), I("impactTin_medium", -6, 1, .12)]),
    "break_stone": (4, .9, [I("impactMining", 0, .85), I("impactSoft_heavy", -5, .8)]), "break_timber": (4, .75, [I("impactPlank_medium"), I("impactWood_heavy", -2), R("chop", -4, .9, .04)]),
    "break_cloth": (3, .45, [R(CLOTH)]), "break_creak": (3, .7, [R("creak1 creak2 creak3")]), "break_rope": (2, .4, [R("beltHandle1 beltHandle2"), R("chop", -5, 1.4)]),
    "rock_impact": (5, .45, [I("impactMining", 0, 1.1)]), "rock_throw": (3, .25, [OLD(), R(CLOTH, -4, 1.4)]),
    "swing": (4, .28, [OLD(), R(CLOTH, -4, 1.5)]), "swing_slash": (4, .3, [OLD(), R("knifeSlice2 knifeSlice", -6, 1.4), R(CLOTH, -8, 1.5)]), "swing_blunt": (4, .34, [OLD(), R(CLOTH, -4, 1.2)]),
    "swing_jab": (4, .2, [OLD(), R(CLOTH, -4, 1.8)]), "swing_pierce": (4, .25, [OLD(), R(CLOTH, -5, 1.6)]), "dodge": (4, .35, [OLD(-2), R(CLOTH, 0, 1.2)]),
    "pickup": (2, .25, [R("handleSmallLeather handleSmallLeather2")]), "equip": (2, .5, [R("clothBelt beltHandle2"), R("metalLatch", -4, 1, .12)]),
    "ui_move": (1, .06, [U("tick_002")]), "ui_confirm": (1, .3, [U("select_001"), R("bookPlace3", -5)]), "ui_back": (1, .15, [U("back_002")]), "ui_denied": (1, .15, [U("error_004")]),
    "ui_open": (1, .2, [R("bookOpen")]), "ui_close": (1, .22, [R("bookClose")]), "ui_buy": (1, .4, [R("handleCoins2")]), "ui_sell": (1, .7, [R("handleCoins")]),
    "ui_codex_new": (1, .45, [R("bookFlip2")]), "save_done": (1, .55, [R("bookPlace1"), U("confirmation_002", -5, 1, .06)]),
    "bell_toll": (2, 3.2, [I("impactBell_heavy", 0, .36), I("impactBell_heavy", -8, .18)]), "hit_light": (5, .22, [I("impactPunch_medium", 0, 1.2)]), "knock_wood": (3, .3, [I("impactWood_light")]),
    "door_knock": (3, .75, [I("impactWood_medium"), I("impactWood_medium", -1, 1.03, .19), I("impactWood_medium", -2, .98, .38)]),
    "stiltwing_beak_clack": (3, .35, [I("impactWood_light", 0, 1.7), I("impactWood_light", -1, 1.8, .11)]),
    "rimeback_antler_rattle": (2, .7, [I("impactWood_light", 0, 1.3), I("impactWood_light", -2, 1.4, .1), I("impactWood_light", -1, 1.25, .19), I("impactWood_light", -3, 1.45, .3), I("impactWood_light", -2, 1.3, .41)]),
    "smith_hammer": (1, 1.0, [I("impactMetal_heavy"), I("impactBell_heavy", -9, 1.3), ([IMP + "impactMetal_heavy_001"], -1, 1.0, .32), ([IMP + "impactMetal_heavy_002"], 0, .97, .64)]),
}
NEW = {"deflect": -12.5, "equip": -16.5, "hulk_step": -10.0, "bell_toll": -9.0, "door_knock": -12.0, "knock_wood": -13.0, "hit_light": -12.0, "stiltwing_beak_clack": -11.0, "rimeback_antler_rattle": -11.0}   # no file before: a loudness like its neighbours'


def decode(data=None, path=None):
    r = subprocess.run(["ffmpeg", "-v", "error", "-i", path or "pipe:0", "-ac", "1", "-ar", str(SR), "-f", "f32le", "-"], input=data, capture_output=True, check=True)
    return np.frombuffer(r.stdout, "<f4").astype(float)


def loud(x):
    w = max(1, int(.05 * SR)); e = np.convolve(x * x, np.ones(w) / w, "valid") if len(x) > w else np.array([np.mean(x * x)])
    return 10 * np.log10(e.max() + 1e-12)


def prompt(x):   # start on the sound itself
    on = np.nonzero(np.abs(x) > .02 * np.abs(x).max())[0]; return x[max(0, on[0] - 20):]


def old(i):
    for e in ("ogg", "wav"):
        r = subprocess.run(["git", "show", f"{BASE}:audio/sfx/{i}.{e}"], cwd=ROOT, capture_output=True)
        if r.returncode == 0: return decode(r.stdout), e
    return None, "ogg"


def take(i, k, src, base, target):
    secs, layers = RECIPES[i][1:]; out = np.zeros(int(secs * SR))
    for names, g, speed, at in layers:
        n = names[k % len(names)]; x = base if n == "old" else decode(path=os.path.join(src, n + ".mp3")); x = prompt(x)
        speed *= 1 + (0, .05, -.05, .09, -.08)[k // len(names)] if n != "old" else 1
        if speed != 1: x = np.interp(np.arange(0, len(x) - 1, speed), np.arange(len(x)), x)
        x = x * 10 ** ((g - loud(x)) / 20); a = int(at * SR); m = min(len(x), len(out) - a); out[a:a + m] += x[:m]
    out -= out.mean(); f = int(min(.06, secs / 3) * SR); out[-f:] *= np.linspace(1, 0, f) ** 1.5; out[:20] *= np.linspace(0, 1, 20)
    cap = 10 ** (-3.2 / 20)
    for _ in range(12):   # loudness of the old sound; the peak bends at -3 dB instead of clipping
        out *= 10 ** ((target - loud(out)) / 20); out = np.where(np.abs(out) > .6 * cap, np.sign(out) * (.6 * cap + .4 * cap * np.tanh((np.abs(out) - .6 * cap) / (.4 * cap))), out); w = np.minimum(1, np.minimum(np.arange(len(out)), np.arange(len(out))[::-1]) / 200); out -= w * out.sum() / w.sum()
    return out


def write(p, x):
    b = io.BytesIO()
    with wave.open(b, "wb") as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((x * 32767).round().astype("<i2").tobytes())
    if p.endswith(".wav"): open(p, "wb").write(b.getvalue())
    else: subprocess.run(["ffmpeg", "-y", "-v", "error", "-i", "pipe:0", "-c:a", "libvorbis", "-q:a", "5", "-map_metadata", "-1", "-bitexact", p], input=b.getvalue(), check=True)


def rain(src, out):
    """The rain bed: one loop by rubberduck (OpenGameArt, "30 CC0 SFX loops", CC0) laid over itself at other speeds, so 4 seconds do not repeat."""
    x = decode(path=os.path.join(src, "opengameart", "rain-3.mp3")); n = 17 * SR; o = np.zeros(n)
    for speed, start in ((1, 0), (.93, 1.7), (.86, 3.1)):
        y = np.interp(np.arange(0, len(x) - 1, speed), np.arange(len(x)), x); f = SR // 2; y[:f] *= np.sqrt(np.linspace(0, 1, f)); y[-f:] *= np.sqrt(np.linspace(1, 0, f)); at = int(-start * SR)
        while at < n:
            a, b = max(0, at), min(n, at + len(y)); o[a:b] += y[a - at:b - at]; at += len(y) - f
    f = SR; k = np.sqrt(np.linspace(0, 1, f)); o[:f] = o[:f] * k + o[-f:] * k[::-1]; o = o[:-f]; o -= o.mean(); o *= 10 ** (-15 / 20) / np.sqrt(np.mean(o * o)); o = .7 * np.tanh(o / .7)
    os.makedirs(out, exist_ok=True); write(os.path.join(out, "wx_rain.ogg"), o); print(f"wx_rain {len(o) / SR:.0f} s")


def main():
    if sys.argv[2:3] == ["--rain"]: return rain(sys.argv[1], sys.argv[3])
    src = sys.argv[1]; out = sys.argv[sys.argv.index("--out") + 1] if "--out" in sys.argv else os.path.join(ROOT, "audio", "sfx"); only = sys.argv[sys.argv.index("--only") + 1].split(",") if "--only" in sys.argv else RECIPES
    os.makedirs(os.path.join(out, "takes"), exist_ok=True); size = 0
    for i in only:
        base, ext = old(i); target = loud(base) if base is not None else NEW[i]; got = []
        for k in range(RECIPES[i][0]):
            x = take(i, k, src, base, target); p = os.path.join(out, f"{i}.{ext}" if k == 0 else f"takes/{i}_{k + 1}.ogg"); write(p, x); size += os.path.getsize(p); got.append(loud(x))
        print(f"{i:14} {RECIPES[i][0]} takes, was {target:6.1f} dB, now {min(got):6.1f} to {max(got):6.1f}")
    print(f"{len(only)} sounds, {size // 1024} KB")


if __name__ == "__main__": main()
