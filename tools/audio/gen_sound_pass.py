#!/usr/bin/env python3
"""Sound pass (12/10, Claude): procedural placeholder one-shots for footsteps per surface and the stone defeat.
No samples, no third-party audio. Writes small mono .ogg files (22.05 kHz, libvorbis q3) into audio/sfx/.
Run from the repo root:  python3 tools/audio/gen_sound_pass.py   (needs numpy and ffmpeg)."""
import os, subprocess, sys, tempfile, wave
import numpy as np

SR = 22050
OUT = os.path.join(os.path.dirname(__file__), "..", "..", "audio", "sfx")

def noise(n, rng): return rng.uniform(-1, 1, n)

def lowpass(x, a):   # one-pole, a in (0,1]: higher is brighter
    y = np.empty_like(x); acc = 0.0
    for i, v in enumerate(x):
        acc += a * (v - acc); y[i] = acc
    return y

def highpass(x, a): return x - lowpass(x, a)

def env(n, attack, decay):
    t = np.arange(n) / SR
    return np.minimum(1, t / max(attack, 1e-4)) * np.exp(-t * decay)

def tone(n, f0, f1, rng=None):
    f = np.linspace(f0, f1, n); ph = np.cumsum(f) / SR
    return np.sin(2 * np.pi * ph)

def pad(x, seconds):
    n = int(seconds * SR)
    return np.concatenate([x, np.zeros(max(0, n - len(x)))])[:n]

def at(buf, x, t):
    i = int(t * SR); j = min(len(buf), i + len(x)); buf[i:j] += x[: j - i]

def norm(x, peak_db):
    p = np.max(np.abs(x)) or 1.0
    return x / p * (10 ** (peak_db / 20))

def step(kind, rng):
    n = int(0.22 * SR); x = np.zeros(n)
    if kind == "stone":     # a hard scuff: bright click + short gritty tail
        at(x, highpass(noise(int(0.012 * SR), rng), 0.5) * env(int(0.012 * SR), 0.0005, 300), 0)
        at(x, lowpass(noise(int(0.09 * SR), rng), 0.35) * env(int(0.09 * SR), 0.002, 45) * 0.6, 0.004)
    elif kind == "wood":    # a hollow knock
        at(x, tone(int(0.12 * SR), 190, 150) * env(int(0.12 * SR), 0.001, 38), 0)
        at(x, lowpass(noise(int(0.05 * SR), rng), 0.5) * env(int(0.05 * SR), 0.001, 80) * 0.5, 0)
    elif kind == "grass":   # a soft brush
        at(x, highpass(noise(int(0.16 * SR), rng), 0.25) * env(int(0.16 * SR), 0.02, 22) * 0.7, 0)
    elif kind == "dirt":    # a dull pad
        at(x, lowpass(noise(int(0.12 * SR), rng), 0.12) * env(int(0.12 * SR), 0.003, 35), 0)
        at(x, tone(int(0.06 * SR), 90, 60) * env(int(0.06 * SR), 0.001, 60) * 0.5, 0)
    elif kind == "snow":    # a crunch: many small grains
        for k in range(14):
            g = int(0.01 * SR)
            at(x, highpass(noise(g, rng), 0.35) * env(g, 0.0005, 260) * rng.uniform(0.3, 0.8), 0.01 + k * 0.009 + rng.uniform(0, 0.004))
        x *= np.concatenate([np.linspace(0.6, 1, n // 3), np.linspace(1, 0.2, n - n // 3)])
    elif kind == "ice":     # a glassy tick with a ring
        at(x, highpass(noise(int(0.006 * SR), rng), 0.7) * env(int(0.006 * SR), 0.0003, 600), 0)
        at(x, tone(int(0.15 * SR), 2600, 2500) * env(int(0.15 * SR), 0.001, 40) * 0.25, 0.002)
    elif kind == "water":   # a splash
        at(x, lowpass(noise(int(0.2 * SR), rng), 0.45) * env(int(0.2 * SR), 0.01, 18) * 0.8, 0)
        at(x, tone(int(0.05 * SR), 900, 1500) * env(int(0.05 * SR), 0.002, 70) * 0.3, 0.02)
    elif kind == "metal":   # a clank on grating
        at(x, (tone(int(0.18 * SR), 820, 800) + 0.6 * tone(int(0.18 * SR), 1370, 1360)) * env(int(0.18 * SR), 0.0005, 28) * 0.5, 0)
        at(x, highpass(noise(int(0.01 * SR), rng), 0.5) * env(int(0.01 * SR), 0.0005, 300), 0)
    elif kind == "land":    # a jump landing: a body-weight thud
        n = int(0.3 * SR); x = np.zeros(n)
        at(x, tone(int(0.2 * SR), 110, 45) * env(int(0.2 * SR), 0.002, 20), 0)
        at(x, lowpass(noise(int(0.15 * SR), rng), 0.25) * env(int(0.15 * SR), 0.002, 30) * 0.7, 0)
    return x

def stone_defeat(rng):
    """The body turns to stone (Oriid 12/06): a creeping crackle that hardens, a grinding settle and a final dull set."""
    s = 1.8; n = int(s * SR); x = np.zeros(n)
    t = 0.0
    while t < 1.2:   # crackles speed up as the stone spreads
        g = int(rng.uniform(0.004, 0.012) * SR)
        at(x, highpass(noise(g, rng), 0.4) * env(g, 0.0003, 400) * rng.uniform(0.2, 0.6) * (0.4 + t), t)
        t += rng.uniform(0.012, 0.06) * (1.25 - t * 0.7)
    grind = lowpass(noise(int(1.0 * SR), rng), 0.08) * np.sin(np.linspace(0, np.pi, int(1.0 * SR))) * 0.9
    at(x, grind, 0.35)
    at(x, tone(int(0.5 * SR), 75, 38) * env(int(0.5 * SR), 0.003, 9) * 1.2, 1.15)
    at(x, lowpass(noise(int(0.4 * SR), rng), 0.2) * env(int(0.4 * SR), 0.002, 12) * 0.8, 1.15)
    return x

def stone_recover(rng):
    """Flesh again: the shell cracks open and flakes fall away."""
    s = 1.4; n = int(s * SR); x = np.zeros(n)
    at(x, highpass(noise(int(0.05 * SR), rng), 0.3) * env(int(0.05 * SR), 0.0005, 60), 0)
    at(x, tone(int(0.2 * SR), 160, 90) * env(int(0.2 * SR), 0.001, 25) * 0.6, 0)
    for k in range(22):
        g = int(rng.uniform(0.01, 0.03) * SR); tt = 0.08 + rng.uniform(0, 1.0) ** 1.6 * 1.1
        at(x, lowpass(noise(g, rng), rng.uniform(0.3, 0.7)) * env(g, 0.0005, 120) * rng.uniform(0.15, 0.5), tt)
    return x

def write_ogg(name, x, peak_db):
    x = norm(x, peak_db)
    pcm = (np.clip(x, -1, 1) * 32767).astype("<i2").tobytes()
    with tempfile.NamedTemporaryFile(suffix=".wav", delete=False) as f: tmp = f.name
    with wave.open(tmp, "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes(pcm)
    out = os.path.join(OUT, name + ".ogg")
    subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", tmp, "-c:a", "libvorbis", "-q:a", "3", "-map_metadata", "-1", "-fflags", "+bitexact", out], check=True)
    os.unlink(tmp)
    return out

def main():
    rng = np.random.default_rng(1210)
    made = []
    for k in ["stone", "wood", "grass", "dirt", "snow", "ice", "water", "metal", "land"]:
        made.append(write_ogg("step_" + k, step(k, rng), -3))
    made.append(write_ogg("stone_defeat", stone_defeat(rng), -2))
    made.append(write_ogg("stone_recover", stone_recover(rng), -3))
    total = sum(os.path.getsize(p) for p in made)
    print(f"{len(made)} files, {total / 1024:.0f} KB")

if __name__ == "__main__":
    sys.exit(main())
