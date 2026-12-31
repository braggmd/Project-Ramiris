#!/usr/bin/env python3
"""Behind the lanes' closed doors at night (12/31, Claude): short procedural sounds, all of them muffled by a wall.
No samples, no third-party audio. Writes small mono .ogg files into audio/sfx/.
Run from the repo root:  python3 tools/audio/gen_lane_night.py   (needs numpy and ffmpeg)."""
import numpy as np
from gen_sound_pass import SR, noise, lowpass, env, tone, at, write_ogg

def wall(x, a=0.16): return lowpass(lowpass(x, a), a * 1.6)          # what a boarded door lets through

def voiced(seconds, f, rng, open_=0.5):
    """A sung or spoken vowel: a buzz with two soft peaks."""
    n = int(seconds * SR); t = np.arange(n) / SR; f = np.interp(t, np.linspace(0, seconds, len(f)), f) * (1 + 0.012 * np.sin(2 * np.pi * 5.2 * t)); ph = 2 * np.pi * np.cumsum(f) / SR
    x = sum(np.sin(k * ph) / k * (1.0 if k < 3 else open_) for k in range(1, 9)); e = np.minimum(1, t / 0.05) * np.minimum(1, (seconds - t) / 0.09); return x * np.clip(e, 0, 1)

def supper(rng):
    x = np.zeros(int(3.4 * SR)); t = 0.1
    while t < 3.0:
        f = rng.uniform(1500, 2600); n = int(0.16 * SR); at(x, (tone(n, f, f * 0.995) + 0.5 * tone(n, f * 2.4, f * 2.4)) * env(n, 0.001, 32) * rng.uniform(0.2, 0.7), t); t += rng.choice([0.11, 0.24, 0.5, 0.7])
    for s in (0.6, 1.9): at(x, voiced(0.35, [rng.uniform(120, 200), 130], rng) * 0.35, s); at(x, voiced(0.25, [170, 150], rng) * 0.3, s + 0.4)
    return wall(x, 0.3)

def lullaby(rng):
    x = np.zeros(int(5.2 * SR)); t = 0.05
    for f, d in [(262, .6), (311, .55), (349, .9), (311, .5), (262, .55), (233, .5), (262, 1.2)]: at(x, voiced(d, [f * 0.985, f, f], rng, 0.15), t); t += d * 0.96
    return wall(x, 0.2)

def snore(rng):
    x = np.zeros(int(4.2 * SR))
    for t0 in (0.1, 2.3):
        n = int(1.1 * SR); t = np.arange(n) / SR; x_in = lowpass(noise(n, rng), 0.12) * (0.5 + 0.5 * np.sign(np.sin(2 * np.pi * 27 * t))) * np.sin(np.pi * t / 1.1) ** 1.5; at(x, x_in * 3, t0)
        n = int(0.8 * SR); t = np.arange(n) / SR; at(x, lowpass(noise(n, rng), 0.3) * np.sin(np.pi * t / 0.8) * 0.35, t0 + 1.2)
    return wall(x, 0.3)

def quarrel(rng):
    x = np.zeros(int(4.0 * SR)); t = 0.05; low = True
    while t < 3.5:
        for _ in range(rng.integers(3, 6)):
            d = rng.uniform(0.09, 0.2); b = rng.uniform(105, 150) if low else rng.uniform(190, 270); at(x, voiced(d, [b * 1.15, b], rng, 0.8) * rng.uniform(0.6, 1), t); t += d + 0.03
            if t > 3.6: break
        low = not low; t += rng.uniform(0.05, 0.25)
    return wall(x, 0.13)

def baby(rng):
    x = np.zeros(int(3.6 * SR)); t = 0.05
    for d in (0.8, 0.95, 0.6): at(x, voiced(d, [390, 520, 500, 360], rng, 1.0) * 0.9, t); t += d + 0.28
    return wall(x, 0.24)

def loom(rng):
    x = np.zeros(int(4.0 * SR))
    for i in range(5):
        t = 0.05 + i * 0.78; n = int(0.14 * SR); at(x, lowpass(noise(n, rng), 0.4) * env(n, 0.001, 40), t); at(x, tone(n, 150, 95) * env(n, 0.001, 30) * 1.2, t + 0.32); m = int(0.2 * SR); at(x, lowpass(noise(m, rng), 0.5) * np.sin(np.linspace(0, np.pi, m)) * 0.15, t + 0.08)
    return wall(x, 0.35)

def dog(rng):
    x = np.zeros(int(1.9 * SR))
    for t in (0.05, 0.36, 1.05):
        n = int(0.19 * SR); at(x, (voiced(0.19, [330, 420, 210], rng, 1.0) + lowpass(noise(n, rng), 0.5) * 1.2) * env(n, 0.008, 9), t)
    return wall(x, 0.3)

def knock(rng):
    x = np.zeros(int(0.75 * SR))
    for t in (0.0, 0.17, 0.36): n = int(0.13 * SR); at(x, (tone(n, 210, 140) + lowpass(noise(n, rng), 0.45) * 0.7) * env(n, 0.001, 38), t)
    return x

def puff(rng): n = int(0.4 * SR); return lowpass(noise(n, rng), 0.35) * env(n, 0.01, 11)

def main():
    rng = np.random.default_rng(1231); made = [write_ogg("lane_" + f.__name__, f(rng), -3) for f in (supper, lullaby, snore, quarrel, baby, loom, dog, knock, puff)]; print(len(made), "files")

if __name__ == "__main__": main()
