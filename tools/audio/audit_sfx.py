#!/usr/bin/env python3
"""Sound audit (12/16, Claude): measures every file in audio/sfx/ and lists what the code can and cannot reach.
Run from the repo root:  python3 tools/audio/audit_sfx.py [--fix] [--json OUT]
  per file  peak dBFS, RMS dBFS (over the loudest 50 ms-hop window run), clipped samples, DC offset,
            leading silence in ms (latency before the sound starts)
  ids       catalog ids (C# AudioCatalog + SoundPass + other Tones adds) with no Play call anywhere, files with no
            catalog entry (never loaded), Play("...") calls whose id has no catalog entry (they warn and stay silent)
  --fix     rewrites files in place: trims leading silence past 3 ms (5 ms fade kept out), removes DC, and pulls a
            file whose peak is over -1 dBFS down to -1 dBFS. Lossless .wav only; .ogg files come from their generator.
Needs numpy; ffmpeg only for .ogg. No file is made louder: levels between sounds are the catalog's VolumeDb."""
import json, os, re, subprocess, sys, wave
import numpy as np

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SFX = os.path.join(ROOT, "audio", "sfx")
SRC = os.path.join(ROOT, "scripts", "Remiris")
SILENCE = 10 ** (-50 / 20)      # below this the file has not started yet
LEAD_KEEP_MS = 3.0              # latency we accept before the first audible sample
PEAK_MAX_DB = -1.0


def read_wav(path):
    with wave.open(path, "rb") as w:
        sr, ch, sw, n = w.getframerate(), w.getnchannels(), w.getsampwidth(), w.getnframes()
        raw = w.readframes(n)
    if sw != 2:
        raise ValueError(f"{path}: {sw * 8}-bit not handled")
    x = np.frombuffer(raw, dtype="<i2").astype(np.float64) / 32768.0
    if ch > 1:
        x = x.reshape(-1, ch).mean(axis=1)
    return x, sr, ch


def read_ogg(path):
    raw = subprocess.run(["ffmpeg", "-v", "error", "-i", path, "-f", "s16le", "-ac", "1", "-ar", "22050", "-"],
                         capture_output=True, check=True).stdout
    return np.frombuffer(raw, dtype="<i2").astype(np.float64) / 32768.0, 22050, 1


def db(v):
    return -120.0 if v <= 1e-6 else 20 * np.log10(v)


def measure(x, sr):
    if len(x) == 0:
        return dict(peak=-120.0, rms=-120.0, clipped=0, dc=0.0, lead_ms=0.0, seconds=0.0)
    peak = float(np.max(np.abs(x)))
    loud = np.nonzero(np.abs(x) > SILENCE)[0]
    lead = int(loud[0]) if len(loud) else len(x)
    win = max(1, int(0.05 * sr))
    if len(x) <= win:
        rms = float(np.sqrt(np.mean(x * x)))
    else:   # the loudest 50 ms: what the ear takes as the sound's level
        c = np.concatenate([[0.0], np.cumsum(x * x)])
        rms = float(np.sqrt(np.max(c[win:] - c[:-win]) / win))
    return dict(peak=round(db(peak), 2), rms=round(db(rms), 2), clipped=int(np.sum(np.abs(x) >= 0.999)),
                dc=round(float(np.mean(x)), 5), lead_ms=round(lead * 1000.0 / sr, 2), seconds=round(len(x) / sr, 3))


def group_of(name):
    for g in ("ai_sfx", "coop_trade", "coop_wheel", "el_struct"):
        if name.startswith(g + "_"):
            return g
    return name.split("_")[0]


def fix_wav(path, x, sr):
    """Trim the silent lead, remove DC, cap the peak. Returns the list of things done."""
    did = []
    m = measure(x, sr)
    if abs(m["dc"]) > 0.002:
        x = x - np.mean(x); did.append(f"dc {m['dc']:+.4f} removed")
    keep = int(LEAD_KEEP_MS / 1000.0 * sr)
    loud = np.nonzero(np.abs(x) > SILENCE)[0]
    if len(loud) and loud[0] > keep:
        cut = int(loud[0]) - keep // 2
        x = x[cut:].copy()
        ramp = min(len(x), max(1, keep // 2))
        x[:ramp] *= np.linspace(0.0, 1.0, ramp)
        did.append(f"lead {m['lead_ms']:.1f} ms trimmed")
    peak = float(np.max(np.abs(x))) if len(x) else 0.0
    cap = 10 ** (PEAK_MAX_DB / 20)
    if peak > cap:
        x = x * (cap / peak); did.append(f"peak {db(peak):+.2f} dBFS -> {PEAK_MAX_DB:.0f}")
    if did:
        with wave.open(path, "wb") as w:
            w.setnchannels(1); w.setsampwidth(2); w.setframerate(sr)
            w.writeframes((np.clip(x, -1, 1) * 32767.0).round().astype("<i2").tobytes())
    return did


def source_ids():
    """(catalog ids, ids some code plays, ids played but not in the catalog)."""
    text = {}
    for d, _, fs in os.walk(SRC):
        for f in fs:
            if f.endswith(".cs"):
                with open(os.path.join(d, f), encoding="utf-8", errors="replace") as h:
                    text[os.path.join(d, f)] = h.read()
    cat = set()
    for p, t in text.items():
        if "/Tests/" in p:
            continue
        cat.update(re.findall(r'\["([a-z0-9_.]+)"\]\s*=\s*new\(Wave\.', t))
        cat.update(re.findall(r'\bAdd\("([a-z0-9_.]+)",\s*new\(Wave\.', t))
        cat.update(re.findall(r'Tones\.TryAdd\("([a-z0-9_.]+)"', t))
    played, literal = set(), set()
    for p, t in text.items():
        if "/Tests/" in p or p.endswith("AudioCatalog.cs"):
            continue
        played.update(re.findall(r'AudioHooks\.Play\(\s*"([a-z0-9_.]+)"', t))
        literal.update(re.findall(r'"([a-z0-9_.]+)"', t))
    return cat, played, literal


def main():
    fix = "--fix" in sys.argv
    out = sys.argv[sys.argv.index("--json") + 1] if "--json" in sys.argv else None
    rows, fixed = {}, {}
    for f in sorted(os.listdir(SFX)):
        path = os.path.join(SFX, f)
        if f.endswith(".wav"):
            x, sr, _ = read_wav(path)
            if fix:
                did = fix_wav(path, x, sr)
                if did:
                    fixed[f] = did; x, sr, _ = read_wav(path)
        elif f.endswith(".ogg"):
            x, sr, _ = read_ogg(path)
        else:
            continue
        rows[f] = measure(x, sr) | dict(group=group_of(os.path.splitext(f)[0]))
    groups = {}
    for f, m in rows.items():
        groups.setdefault(m["group"], []).append(m["rms"])
    med = {g: float(np.median(v)) for g, v in groups.items()}
    for m in rows.values():
        m["vs_group"] = round(m["rms"] - med[m["group"]], 2)

    cat, played, literal = source_ids()
    files = {os.path.splitext(f)[0] for f in rows}
    clipped = sorted(f for f, m in rows.items() if m["clipped"] > 0)
    hot = sorted(f for f, m in rows.items() if m["peak"] > PEAK_MAX_DB + 0.05)
    late = sorted((f for f, m in rows.items() if m["lead_ms"] > LEAD_KEEP_MS + 0.5), key=lambda f: -rows[f]["lead_ms"])
    dc = sorted(f for f, m in rows.items() if abs(m["dc"]) > 0.002)
    outl = sorted((f for f, m in rows.items() if abs(m["vs_group"]) > 6.0 and len(groups[m["group"]]) >= 3),
                  key=lambda f: -abs(rows[f]["vs_group"]))
    no_catalog = sorted(files - cat)                  # a file nothing can load
    # an id counts as reachable when its literal appears outside the catalog, or its prefix is built in code
    built = ("st_", "weave_", "ai_sfx_", "step_", "el_", "break_", "cast_", "swing_", "hit_", "perilous_horn", "mat_", "rx_", "coop_", "ui_")
    unplayed = sorted(i for i in cat & files if i not in literal and not i.startswith(built))
    silent = sorted(i for i in played if i not in cat)

    print(f"files {len(rows)} | catalog ids {len(cat)} | files with no catalog entry {len(no_catalog)}")
    print(f"clipped {len(clipped)} | peak over {PEAK_MAX_DB:.0f} dBFS {len(hot)} | lead over {LEAD_KEEP_MS:.0f} ms {len(late)} | dc {len(dc)} | 6 dB group outliers {len(outl)}")
    for name, lst, show in (("clipped", clipped, lambda f: f"{f} x{rows[f]['clipped']}"),
                            ("late", late, lambda f: f"{f} {rows[f]['lead_ms']:.0f}ms"),
                            ("dc", dc, lambda f: f"{f} {rows[f]['dc']:+.3f}"),
                            ("outliers", outl, lambda f: f"{f} {rows[f]['vs_group']:+.1f}dB"),
                            ("no catalog entry", no_catalog, str), ("catalog+file, never played by a literal id", unplayed, str),
                            ("played, not in catalog (silent)", silent, str)):
        if lst:
            print(f"  {name}: " + ", ".join(show(f) for f in lst[:40]) + (" ..." if len(lst) > 40 else ""))
    if fixed:
        print(f"fixed {len(fixed)} files")
        for f, did in fixed.items():
            print(f"  {f}: " + "; ".join(did))
    if out:
        with open(out, "w") as h:
            json.dump(dict(files=rows, group_median_rms=med, no_catalog=no_catalog, unplayed=unplayed, silent=silent, fixed=fixed), h, indent=1)
    return 0


if __name__ == "__main__":
    sys.exit(main())
