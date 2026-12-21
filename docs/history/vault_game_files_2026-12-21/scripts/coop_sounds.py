# Co-op wheel, emote and trade placeholder sounds (2026-12-04, coordinator: "add the sounds").
# Same numpy synth as the placeholder pack (audio_synth.py): no samples, nothing licensed, PLACEHOLDER quality.
# Writes <out>/<id>.wav (44.1 kHz mono 16-bit) and <out>/coop_sounds.json. The game plays them through AudioHooks
# (Coop/CoopSounds.cs registers a tone fallback for each id, so a missing file still makes a sound).
# Usage: python3 coop_sounds.py <out dir>      (binaries never go in the vault: AGENTS.md house rule 5)
import os, sys, json, hashlib
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np
import audio_synth as S

def coins(d=0.45, k=7):
    return S.mix(*[S.at(S.metal(S._rng.uniform(2800, 4600), 0.18, 30, 0.7) * S._rng.uniform(0.4, 1), S._rng.uniform(0, d * 0.55)) for _ in range(k)])
def cloth(d=0.3, lo=500, hi=3000): return S.band(S.noise(d), lo, hi) * np.sin(np.pi * np.linspace(0, 1, S.n(d))) ** 1.5
def blip(f, d=0.07, dec=40): return S.glide(f, f, d) * S.env(d, 0.002, dec)

# id, group, bus, positional, what it is, generator
SOUNDS = [
    ("coop_wheel_open", "Wheel", "Interface", False, "The Signals wheel opens (held co-op HUD button)", lambda: S.mix(S.glide(420, 640, 0.12) * S.env(0.12, 0.004, 18), 0.25 * cloth(0.12, 1500, 5000))),
    ("coop_wheel_tick", "Wheel", "Interface", False, "The pointer moves onto another wedge", lambda: S.mix(S.click(0.018, 2500, 9000), 0.4 * blip(1500, 0.02, 120))),
    ("coop_wheel_page", "Wheel", "Interface", False, "A page wedge swaps in its ring (Replies, Emotes, Together)", lambda: S.mix(blip(700, 0.06), S.at(blip(940, 0.08), 0.05))),
    ("coop_wheel_pick", "Wheel", "Interface", False, "Letting go picks a wedge", lambda: S.chime(740, 1110, 0.1)),
    ("coop_call", "Calls", "Interface", False, "A call is made (Follow me, Come here, Wait, Cover me, Tandem now, Revive me): a two-note signal both players hear",
     lambda: S.mix(S.glide(880, 880, 0.09) * S.env(0.09, 0.003, 14), S.at(S.glide(1320, 1320, 0.14) * S.env(0.14, 0.003, 12), 0.08))),
    ("coop_mark", "Calls", "Effects", True, "Mark: a bright ping where the marker lands (foe or ground)", lambda: S.mix(S.bell(1760, 0.5, 6), 0.3 * blip(3520, 0.05, 60))),
    ("coop_reply", "Replies", "Interface", False, "A reply line (Yes, No, Thanks, Sorry, Well done, You first)", lambda: blip(1050, 0.08, 30) * 0.9),
    ("coop_emote", "Emotes", "Effects", True, "An emote starts: cloth and gear shifting on the body", lambda: S.mix(cloth(0.32), 0.25 * S.click(0.03, 1500, 6000))),
    ("coop_offer", "Together", "Effects", True, "A paired emote or a trade is asked: a soft rising call", lambda: S.mix(S.glide(520, 780, 0.22) * S.env(0.22, 0.01, 7), 0.3 * cloth(0.2))),
    ("coop_left_hanging", "Together", "Effects", True, "Nobody joined in time", lambda: S.glide(600, 380, 0.35, "tri") * S.env(0.35, 0.01, 5)),
    ("coop_clap", "Together", "Effects", True, "High five: the hands meet", lambda: S.mix(S.band(S.noise(0.09), 900, 7000) * S.env(0.09, 0.0005, 45), 0.5 * S.body_hit(0.07))),
    ("coop_clasp", "Together", "Effects", True, "Arm clasp: forearms lock, leather and a thump", lambda: S.mix(S.thud(140, 70, 0.18, 16), 0.6 * cloth(0.15, 300, 2000))),
    ("coop_embrace", "Together", "Effects", True, "Embrace: cloth pressed together", lambda: S.mix(cloth(0.55, 300, 2500), 0.4 * S.thud(90, 60, 0.3, 10))),
    ("coop_clink", "Together", "Effects", True, "Toast: two cups clink", lambda: S.mix(S.metal(2400, 0.45, 9, 0.9), 0.7 * S.at(S.metal(2650, 0.4, 10, 0.8), 0.012))),
    ("coop_back_to_back", "Together", "Effects", True, "Back to back: two backs meet and gear settles", lambda: S.mix(S.thud(110, 55, 0.25, 12), 0.5 * S.at(cloth(0.25), 0.04))),
    ("coop_trade_open", "Trade", "Interface", False, "The trade windows open", lambda: S.mix(S.glide(500, 700, 0.1) * S.env(0.1, 0.003, 20), 0.5 * S.at(coins(0.25, 3), 0.05))),
    ("coop_trade_offer", "Trade", "Interface", False, "An offer changes (one more or one less)", lambda: S.mix(S.click(0.02, 2000, 9000), 0.5 * S.metal(3600, 0.08, 45, 0.5))),
    ("coop_trade_ready", "Trade", "Interface", False, "A player says Ready", lambda: S.chime(880, 1320, 0.12)),
    ("coop_trade_unready", "Trade", "Interface", False, "Ready is cleared (an offer changed, or the swap could not happen)", lambda: S.chime(880, 587, 0.12)),
    ("coop_trade_done", "Trade", "Interface", False, "The swap went through", lambda: S.mix(coins(0.5, 9), 0.6 * S.at(S.chime(784, 1175, 0.14), 0.12))),
    ("coop_trade_close", "Trade", "Interface", False, "The trade was called off", lambda: S.glide(700, 470, 0.12) * S.env(0.12, 0.003, 18)),
]

def main(out):
    os.makedirs(out, exist_ok=True)
    rows = []
    for sid, group, bus, pos, desc, gen in SOUNDS:
        S.seed(int(hashlib.md5(sid.encode()).hexdigest()[:8], 16))
        dur = S.write(os.path.join(out, sid + ".wav"), gen(), -9.0 if bus == "Interface" else -4.0)
        rows.append(dict(id=sid, file=sid + ".wav", seconds=round(dur, 3), group=group, bus=bus, positional=pos, desc=desc))
    json.dump(dict(schemaVersion=1, status="PLACEHOLDER", source="Claude/scripts/coop_sounds.py + audio_synth.py (numpy, no samples)", count=len(rows), sounds=rows),
              open(os.path.join(out, "coop_sounds.json"), "w"), indent=1)
    print(len(rows), "sounds,", round(sum(r["seconds"] for r in rows), 2), "s")

if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else "coop_sfx")
