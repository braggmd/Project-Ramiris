"""Ramiris in-game icons v1 (DRAFT, art thread, 2026-12-04): every item, skill, weave art, power and co-op Signal, in the
Workshop toon look of the icon sets page (Claude/art/Icons_and_Steam_key_art_v1_OPTION.md): three hard light bands per
colour, no outlines, a dark walnut plaque. The plaque shape says the kind: square = item, round = power or weave,
shield = skill, diamond = Signal. Rim: brass for most, rust for harmful, the power's colour on shards and weaves, the
tree's colour on skills.

Glyphs are drawn once and shared by rule (a bottle, a cup, a crystal...), tinted per item, so the 290 ids stay one family.
build(out) -> jobs for svg_render.js (128 px cells) and icons.json (id -> kind, glyph, colour).
"""
import json, re

POWER = {'Thermal': '#ff7a2e', 'Kinetic': '#96C4FF', 'Electrostatic': '#C77DFF', 'Aqua': '#245CDC', 'Resonant': '#3FE0B0', 'Gravitational': '#6B4FA8', 'Luminous': '#FFE296'}
POWER_NAME = {'Thermal': 'Pyre', 'Kinetic': 'Hoarfrost', 'Electrostatic': 'Volt', 'Aqua': 'Aqua', 'Resonant': 'Thrum', 'Gravitational': 'Draw', 'Luminous': 'Dawnlight'}
SHARD_POWER = {'thermal': 'Thermal', 'kinetic': 'Kinetic', 'electrostatic': 'Electrostatic', 'aqua': 'Aqua', 'resonant': 'Resonant', 'gravitational': 'Gravitational', 'luminous': 'Luminous'}
TREE = {'shared': '#b8903a', 'duelist': '#c8ccd6', 'bruiser': '#a0482e', 'rogue': '#5a6a5a', 'tinker': '#b8703a', 'warden': '#2e4a6b', 'shade': '#4a3a5a',
        'factor': '#d8b050', 'reader': '#3a4a6a', 'keeper': '#8a3a1e', 'outrider': '#6a8a4a'}
COMP = {'saiya': '#3a3a7a', 'rhen': '#a5533a', 'kaelin': '#b8ad84', 'lirael': '#56723f', 'wade': '#5a5e68'}
BRASS, RUST, WALNUT, DARK = '#c8a050', '#a0482e', '#2c2622', '#4a3f37'

def tones(h):
    n = int(h[1:], 16); r, g, b = n >> 16, n >> 8 & 255, n & 255
    f = lambda k: '#' + ''.join(f'{max(0, min(255, round(v + (255 - v) * (k - 1) if k > 1 else v * k))):02x}' for v in (r, g, b))
    return f(1.45), h, f(.62)

class Pal:
    """3-band gradient fills, defined once per icon."""
    def __init__(self): self.defs = []; self.ids = {}
    def __call__(self, h):
        if h not in self.ids:
            i = f'g{len(self.ids)}'; self.ids[h] = i; l, m, d = tones(h)
            self.defs.append(f'<linearGradient id="{i}" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="{l}"/><stop offset=".36" stop-color="{l}"/>'
                             f'<stop offset=".36" stop-color="{m}"/><stop offset=".7" stop-color="{m}"/><stop offset=".7" stop-color="{d}"/><stop offset="1" stop-color="{d}"/></linearGradient>')
        return f'url(#{self.ids[h]})'

def plaque(kind, rim):
    if kind == 'sq': return f'<rect x="4" y="4" width="92" height="92" rx="14" fill="{rim}"/><rect x="9" y="9" width="82" height="82" rx="10" fill="{WALNUT}"/>'
    if kind == 'ci': return f'<circle cx="50" cy="50" r="46" fill="{rim}"/><circle cx="50" cy="50" r="41" fill="{WALNUT}"/>'
    if kind == 'sh': return f'<path d="M50 3L92 14V48C92 72 74 88 50 97C26 88 8 72 8 48V14Z" fill="{rim}"/><path d="M50 9L86 18V48C86 69 70 83 50 91C30 83 14 69 14 48V18Z" fill="{WALNUT}"/>'
    if kind == 'di': return f'<polygon points="50,2 98,50 50,98 2,50" fill="{rim}"/><polygon points="50,9 91,50 50,91 9,50" fill="{WALNUT}"/>'
    return ''

# ------------------------------------------------------------------ glyphs: f(g, c, c2) -> svg body; c main colour, c2 accent
def _bottle(g, c, c2): return f'<rect x="44" y="12" width="12" height="10" rx="2" fill="{g("#8a6a44")}"/><path d="M42 24H58V36C68 42 70 50 70 60V78C70 82 66 86 62 86H38C34 86 30 82 30 78V60C30 50 32 42 42 36Z" fill="{g(c2)}"/><path d="M32 56H68V78C68 82 64 84 62 84H38C36 84 32 82 32 78Z" fill="{g(c)}"/>'
def _vial(g, c, c2): return f'<rect x="42" y="14" width="16" height="9" rx="2" fill="{g("#8a6a44")}"/><path d="M40 24H60V40C70 46 72 54 72 62C72 76 62 84 50 84C38 84 28 76 28 62C28 54 30 46 40 40Z" fill="{g("#d0c8b8")}"/><path d="M30 58H70C70 72 62 80 50 80C38 80 30 72 30 58Z" fill="{g(c)}"/>'
def _flask(g, c, c2): return f'<path d="M44 14H56V36L74 76C76 82 72 86 66 86H34C28 86 24 82 26 76L44 36Z" fill="{g("#d0c8b8")}"/><path d="M34 62H66L72 78C73 82 70 84 66 84H34C30 84 27 82 28 78Z" fill="{g(c)}"/><rect x="42" y="10" width="16" height="8" rx="2" fill="{g("#8a6a44")}"/>'
def _cup(g, c, c2): return f'<path d="M24 40H70V58C70 72 60 80 47 80C34 80 24 72 24 58Z" fill="{g(c2)}"/><path d="M70 46C82 46 82 64 70 64" stroke="{g(c2)}" stroke-width="6" fill="none"/><ellipse cx="47" cy="42" rx="22" ry="5" fill="{g(c)}"/>' + ''.join(f'<path d="M{x} 34C{x-4} 28 {x+4} 24 {x} 16" stroke="{g("#e8dcc0")}" stroke-width="3" fill="none" stroke-linecap="round"/>' for x in (38, 50))
def _mug(g, c, c2): return f'<rect x="26" y="28" width="40" height="54" rx="6" fill="{g(c2)}"/><path d="M66 38C80 38 80 64 66 64" stroke="{g(c2)}" stroke-width="7" fill="none"/><path d="M24 24C28 16 62 16 68 24C70 30 64 34 46 34C28 34 22 30 24 24Z" fill="{g(c)}"/><rect x="26" y="44" width="40" height="5" fill="{g("#6a5038")}"/>'
def _loaf(g, c, c2): return f'<path d="M20 62C20 42 36 30 50 30C64 30 80 42 80 62C80 70 74 74 50 74C26 74 20 70 20 62Z" fill="{g(c)}"/>' + ''.join(f'<path d="M{x-6} 44L{x+4} 52" stroke="#6a4020" stroke-width="4" stroke-linecap="round"/>' for x in (36, 50, 64))
def _ringbread(g, c, c2): return f'<circle cx="50" cy="54" r="28" fill="{g(c)}"/><circle cx="50" cy="54" r="11" fill="{WALNUT}"/>' + ''.join(f'<circle cx="{50 + 19 * __import__("math").cos(a)}" cy="{54 + 19 * __import__("math").sin(a)}" r="2" fill="#f0e8d0"/>' for a in (0, 1.2, 2.4, 3.6, 4.8))
def _pie(g, c, c2): return f'<path d="M16 58H84L76 78H24Z" fill="{g("#a87a48")}"/><path d="M18 58C18 40 34 32 50 32C66 32 82 40 82 58Z" fill="{g(c)}"/>' + ''.join(f'<path d="M{x} 40L{x+6} 52" stroke="#6a4020" stroke-width="3"/>' for x in (34, 48, 62))
def _cake(g, c, c2): return ''.join(f'<rect x="{24 + i * 18}" y="{50 - (i % 2) * 6}" width="16" height="26" rx="4" fill="{g(c)}"/><rect x="{24 + i * 18}" y="{48 - (i % 2) * 6}" width="16" height="7" rx="3" fill="{g(c2)}"/>' for i in range(3))
def _plate(g, c, c2): return f'<ellipse cx="50" cy="70" rx="36" ry="10" fill="{g("#d8d0c0")}"/><path d="M24 66C24 46 36 36 50 36C64 36 76 46 76 66Z" fill="{g(c)}"/><path d="M34 52C40 46 48 44 54 46" stroke="{g(c2)}" stroke-width="5" fill="none" stroke-linecap="round"/>'
def _bird(g, c, c2): return f'<ellipse cx="50" cy="70" rx="36" ry="10" fill="{g("#d8d0c0")}"/><path d="M22 62C22 44 38 36 54 38C66 40 78 48 78 62Z" fill="{g(c)}"/><path d="M66 44C74 36 80 40 80 46" stroke="{g(c)}" stroke-width="7" fill="none" stroke-linecap="round"/>'
def _fish(g, c, c2): return f'<path d="M18 50C30 32 58 30 72 50C58 70 30 68 18 50Z" fill="{g(c)}"/><path d="M70 50L86 36V64Z" fill="{g(c)}"/><circle cx="30" cy="46" r="3" fill="#1a1414"/><path d="M40 40C46 46 46 54 40 60" stroke="{g(c2)}" stroke-width="3" fill="none"/>'
def _shell(g, c, c2): return f'<path d="M50 20L80 70C70 82 30 82 20 70Z" fill="{g(c)}"/>' + ''.join(f'<path d="M50 22L{x} 76" stroke="{g(c2)}" stroke-width="3"/>' for x in (30, 40, 50, 60, 70))
def _pearl(g, c, c2): return f'{_shell(g, "#c8b8a8", "#a89888")}<circle cx="50" cy="56" r="13" fill="{g(c)}"/>'
def _cheese(g, c, c2): return f'<path d="M18 70L82 70L82 46L18 62Z" fill="{g(c)}"/><path d="M18 62L82 46L62 36Z" fill="{g(c2)}"/>' + ''.join(f'<circle cx="{x}" cy="{y}" r="4" fill="#a8802a"/>' for x, y in ((40, 62), (60, 60), (70, 52)))
def _jar(g, c, c2): return f'<rect x="30" y="22" width="40" height="10" rx="3" fill="{g(c2)}"/><path d="M28 34H72V76C72 82 68 86 62 86H38C32 86 28 82 28 76Z" fill="{g("#d0c8b8")}"/><path d="M30 48H70V76C70 80 66 84 62 84H38C34 84 30 80 30 76Z" fill="{g(c)}"/>'
def _sack(g, c, c2): return f'<path d="M34 30C30 24 38 18 50 22C62 18 70 24 66 30C80 40 82 62 76 76C70 86 30 86 24 76C18 62 20 40 34 30Z" fill="{g(c)}"/><rect x="36" y="26" width="28" height="6" rx="3" fill="{g(c2)}"/>'
def _pepper(g, c, c2): return ''.join(f'<path d="M{x} 30C{x+10} 34 {x+12} 56 {x+2} 80C{x-6} 64 {x-8} 42 {x} 30Z" fill="{g(c)}"/><rect x="{x-2}" y="22" width="5" height="10" fill="{g("#5a8a3a")}"/>' for x in (36, 58))
def _skewer(g, c, c2): return f'<rect x="20" y="48" width="64" height="4" rx="2" fill="{g("#a87a48")}" transform="rotate(-30 50 50)"/>' + ''.join(f'<rect x="{x}" y="42" width="11" height="16" rx="4" fill="{g(c if i % 2 == 0 else c2)}" transform="rotate(-30 50 50)"/>' for i, x in enumerate((30, 43, 56)))
def _noodles(g, c, c2): return f'<path d="M18 50H82C82 70 68 82 50 82C32 82 18 70 18 50Z" fill="{g(c2)}"/>' + ''.join(f'<path d="M{x} 50C{x+4} 40 {x-4} 32 {x+2} 22" stroke="{g(c)}" stroke-width="3" fill="none"/>' for x in (36, 44, 52, 60)) + f'<rect x="58" y="14" width="4" height="40" fill="{g("#a87a48")}" transform="rotate(20 60 34)"/>'
def _chestnut(g, c, c2): return ''.join(f'<path d="M{x} {y+16}C{x-14} {y+14} {x-14} {y-4} {x} {y-10}C{x+14} {y-4} {x+14} {y+14} {x} {y+16}Z" fill="{g(c)}"/><path d="M{x-8} {y+8}H{x+8}" stroke="{g(c2)}" stroke-width="4"/>' for x, y in ((38, 46), (62, 50), (50, 66)))
def _milk(g, c, c2): return f'<path d="M36 18H64L62 30C72 40 74 50 74 62V80C74 84 70 86 66 86H34C30 86 26 84 26 80V62C26 50 28 40 38 30Z" fill="{g(c2)}"/><path d="M28 50H72V80C72 82 68 84 66 84H34C32 84 28 82 28 80Z" fill="{g(c)}"/>'
def _sugar(g, c, c2): return f'<path d="M50 14L72 78H28Z" fill="{g(c)}"/><path d="M36 54H64M32 66H68" stroke="{g(c2)}" stroke-width="4"/>'
def _berry(g, c, c2): return ''.join(f'<circle cx="{x}" cy="{y}" r="10" fill="{g(c)}"/>' for x, y in ((40, 56), (60, 56), (50, 40), (50, 70), (36, 72), (64, 72))) + f'<path d="M50 30C46 20 56 14 62 18" stroke="{g("#5a8a3a")}" stroke-width="4" fill="none"/>'
def _honey(g, c, c2): return _jar(g, c, c2) + f'<path d="M64 22L82 10" stroke="{g("#a87a48")}" stroke-width="5"/>'
def _mushroom(g, c, c2): return f'<rect x="42" y="50" width="16" height="30" rx="6" fill="{g("#e8dcc0")}"/><path d="M18 54C18 34 34 22 50 22C66 22 82 34 82 54Z" fill="{g(c)}"/>' + ''.join(f'<circle cx="{x}" cy="{y}" r="4" fill="{g(c2)}"/>' for x, y in ((36, 40), (56, 34), (66, 46)))
def _root(g, c, c2): return f'<path d="M50 20C62 30 62 50 56 66L50 88L44 66C38 50 38 30 50 20Z" fill="{g(c)}"/><path d="M44 18C40 8 48 6 50 16C52 6 60 8 56 18" stroke="{g("#5a8a3a")}" stroke-width="4" fill="none"/>'
def _herb(g, c, c2): return f'<rect x="47" y="50" width="6" height="32" rx="2" fill="{g("#6a8a3a")}"/>' + ''.join(f'<ellipse cx="{x}" cy="{y}" rx="8" ry="14" fill="{g(c)}" transform="rotate({r} {x} {y})"/>' for x, y, r in ((36, 40, -30), (64, 40, 30), (40, 58, -40), (60, 58, 40), (50, 26, 0)))
def _moss(g, c, c2): return f'<path d="M14 78C18 58 30 52 40 58C44 44 60 42 66 54C76 50 86 62 86 78Z" fill="{g(c)}"/>' + ''.join(f'<circle cx="{x}" cy="{y}" r="3" fill="#ffffff" opacity=".8"/>' for x, y in ((34, 66), (52, 58), (68, 68), (44, 74)))
def _meat(g, c, c2): return f'<path d="M28 30C44 18 72 26 74 46C76 64 60 74 44 70C30 66 18 44 28 30Z" fill="{g(c)}"/><path d="M60 64L80 84" stroke="{g("#e8dcc0")}" stroke-width="8" stroke-linecap="round"/><circle cx="82" cy="86" r="6" fill="{g("#e8dcc0")}"/>'
def _bandage(g, c, c2): return f'<rect x="20" y="40" width="60" height="22" rx="10" fill="{g(c)}" transform="rotate(-30 50 51)"/><rect x="42" y="40" width="16" height="22" fill="{g(c2)}" transform="rotate(-30 50 51)"/>'
def _wrap(g, c, c2): return f'<circle cx="44" cy="52" r="24" fill="{g(c)}"/><circle cx="44" cy="52" r="8" fill="{WALNUT}"/><path d="M60 70L84 82" stroke="{g(c)}" stroke-width="12"/>'
def _tin(g, c, c2): return f'<ellipse cx="50" cy="64" rx="30" ry="14" fill="{g(c2)}"/><rect x="20" y="50" width="60" height="14" fill="{g(c2)}"/><ellipse cx="50" cy="50" rx="30" ry="14" fill="{g(c)}"/>'
def _needle(g, c, c2): return f'<rect x="20" y="20" width="60" height="60" rx="8" fill="{g(c2)}"/><path d="M30 70L70 30" stroke="{g("#c8ccd6")}" stroke-width="4" stroke-linecap="round"/><path d="M66 34C80 40 70 64 50 60C34 58 30 74 40 78" stroke="{g(c)}" stroke-width="3" fill="none"/>'
def _splint(g, c, c2): return f'<rect x="24" y="22" width="12" height="60" rx="3" fill="{g(c2)}"/><rect x="64" y="22" width="12" height="60" rx="3" fill="{g(c2)}"/>' + ''.join(f'<rect x="20" y="{y}" width="60" height="8" rx="2" fill="{g(c)}"/>' for y in (32, 62))
def _pouch(g, c, c2): return _sack(g, c, c2) + f'<circle cx="50" cy="60" r="6" fill="{g("#f0e8d8")}"/>'
def _chalk(g, c, c2): return f'<rect x="40" y="16" width="20" height="62" rx="4" fill="{g(c)}" transform="rotate(30 50 47)"/><path d="M20 82H80" stroke="{g(c)}" stroke-width="4" stroke-dasharray="6 6"/>'
def _plugs(g, c, c2): return ''.join(f'<path d="M{x} 30C{x+12} 30 {x+14} 46 {x+8} 54L{x+6} 74H{x-6}L{x-8} 54C{x-14} 46 {x-12} 30 {x} 30Z" fill="{g(c)}"/>' for x in (36, 64))
def _dropper(g, c, c2): return f'<rect x="42" y="12" width="16" height="22" rx="7" fill="{g(c2)}"/><path d="M44 34H56L54 70L50 78L46 70Z" fill="{g("#d0c8b8")}"/><path d="M50 82C54 86 54 90 50 92C46 90 46 86 50 82Z" fill="{g(c)}"/>'
def _incense(g, c, c2): return f'<path d="M30 70H70L64 84H36Z" fill="{g(c2)}"/><rect x="48" y="36" width="4" height="36" fill="{g("#8a5a30")}"/>' + f'<path d="M50 34C42 26 58 22 50 12" stroke="{g(c)}" stroke-width="4" fill="none" stroke-linecap="round"/>'
def _shield(g, c, c2): return f'<path d="M50 16L78 26V48C78 66 66 78 50 86C34 78 22 66 22 48V26Z" fill="{g(c)}"/><path d="M50 26L68 32V48C68 60 60 70 50 76Z" fill="{g(c2)}"/>'
def _crystal(g, c, c2, k=1.0):
    s = k; pts = f'50,{50 - 34 * s} {50 + 18 * s},{50 - 14 * s} {50 + 12 * s},{50 + 32 * s} {50 - 12 * s},{50 + 32 * s} {50 - 18 * s},{50 - 14 * s}'
    return f'<polygon points="{pts}" fill="{g(c)}"/><polygon points="50,{50 - 34 * s} {50 + 6 * s},{50 - 10 * s} 50,{50 + 32 * s} {50 - 6 * s},{50 - 10 * s}" fill="{g("#ffffff")}" opacity=".45"/>'
def _chip(g, c, c2): return _crystal(g, c, c2, .55)
def _cut(g, c, c2): return _crystal(g, c, c2, .85)
def _flawless(g, c, c2): return _crystal(g, c, c2, 1.08) + ''.join(f'<path d="M{x} {y-5}L{x+2} {y}L{x} {y+5}L{x-2} {y}Z" fill="#fff4d0"/>' for x, y in ((22, 22), (78, 26), (76, 76)))
def _ore(g, c, c2): return f'<path d="M22 70L30 40L50 30L72 38L80 66L60 78H36Z" fill="{g(c)}"/>' + ''.join(f'<rect x="{x}" y="{y}" width="9" height="6" fill="{g(c2)}" transform="rotate(30 {x} {y})"/>' for x, y in ((42, 48), (60, 56), (48, 64)))
def _log(g, c, c2): return f'<rect x="16" y="36" width="56" height="34" rx="6" fill="{g(c)}"/><ellipse cx="72" cy="53" rx="12" ry="17" fill="{g(c2)}"/>' + ''.join(f'<ellipse cx="72" cy="53" rx="{r}" ry="{r * 1.4}" fill="none" stroke="#5a3a22" stroke-width="2"/>' for r in (8, 4))
def _bolt(g, c, c2): return f'<rect x="20" y="30" width="54" height="40" rx="6" fill="{g(c)}"/><ellipse cx="74" cy="50" rx="8" ry="20" fill="{g(c2)}"/><path d="M20 70L12 84H40L34 70" fill="{g(c)}"/>'
def _ingot(g, c, c2): return f'<path d="M22 64L32 42H72L82 64Z" fill="{g(c)}"/><path d="M22 64H82V74H22Z" fill="{g(c2)}"/>'
def _picks(g, c, c2): return ''.join(f'<rect x="47" y="14" width="5" height="62" rx="2" fill="{g(c)}" transform="rotate({a} 50 50)"/>' for a in (-24, 0, 24)) + f'<rect x="30" y="64" width="40" height="14" rx="4" fill="{g(c2)}"/>'
def _whetstone(g, c, c2): return f'<path d="M18 62L66 34L84 44L36 72Z" fill="{g(c)}"/><path d="M18 62L36 72V80L18 70Z" fill="{g(c2)}"/>'
def _bundle(g, c, c2): return _sack(g, c, c2) + f'<path d="M30 46L70 70M70 46L30 70" stroke="{g("#8a6a44")}" stroke-width="4"/>'
def _bone(g, c, c2): return f'<rect x="26" y="44" width="48" height="12" rx="6" fill="{g(c)}" transform="rotate(-30 50 50)"/>' + ''.join(f'<circle cx="{x}" cy="{y}" r="8" fill="{g(c)}"/>' for x, y in ((26, 58), (30, 68), (70, 32), (74, 42)))
def _candle(g, c, c2): return f'<rect x="38" y="36" width="24" height="46" rx="4" fill="{g(c)}"/><path d="M50 14C56 22 56 28 50 32C44 28 44 22 50 14Z" fill="{g("#ffb04a")}"/>'
def _gland(g, c, c2): return f'<ellipse cx="50" cy="54" rx="26" ry="22" fill="{g(c)}"/><path d="M32 46C44 54 56 44 68 52" stroke="{g(c2)}" stroke-width="4" fill="none"/>'
def _antler(g, c, c2): return f'<path d="M30 84C34 60 40 40 60 18" stroke="{g(c)}" stroke-width="8" fill="none" stroke-linecap="round"/><path d="M38 56L22 40M46 40L36 22M52 28L70 20" stroke="{g(c)}" stroke-width="6" stroke-linecap="round"/>'
def _horn(g, c, c2): return f'<path d="M30 80C30 54 46 30 74 18C64 36 56 56 54 80Z" fill="{g(c)}"/>' + (f'<path d="M58 30L50 46H58L52 60" stroke="{c2}" stroke-width="4" fill="none"/>' if c2 != c else '')
def _tusk(g, c, c2): return f'<path d="M24 78C34 46 56 24 82 20C64 34 50 54 40 82Z" fill="{g(c)}"/>'
def _fang(g, c, c2): return f'<path d="M36 18H64L56 70L50 86L44 70Z" fill="{g(c)}"/>'
def _claw(g, c, c2): return ''.join(f'<path d="M{x} 20C{x+18} 30 {x+20} 56 {x+4} 80C{x+8} 58 {x+4} 38 {x-6} 26Z" fill="{g(c)}"/>' for x in (26, 46, 62)[:3])
def _scale(g, c, c2): return f'<path d="M50 16C72 26 80 50 74 70C66 84 34 84 26 70C20 50 28 26 50 16Z" fill="{g(c)}"/><path d="M50 22V78" stroke="{g(c2)}" stroke-width="3"/>'
def _feather(g, c, c2): return f'<path d="M72 16C40 22 22 50 26 82C52 74 72 48 72 16Z" fill="{g(c)}"/><path d="M26 82L66 26" stroke="{g(c2)}" stroke-width="3"/>'
def _trophy(g, c, c2): return f'<path d="M30 20H70V40C70 56 60 64 50 64C40 64 30 56 30 40Z" fill="{g(c)}"/><rect x="44" y="64" width="12" height="10" fill="{g(c)}"/><rect x="32" y="74" width="36" height="8" rx="2" fill="{g(c2)}"/>'
def _token(g, c, c2): return f'<circle cx="50" cy="50" r="30" fill="{g(c)}"/><circle cx="50" cy="50" r="22" fill="none" stroke="{g(c2)}" stroke-width="3"/>'
def _hand_token(g, c, c2): return _token(g, c, c2) + ''.join(f'<rect x="{40 + k * 5}" y="{38 + abs(k - 2) * 3}" width="3" height="{20 - abs(k - 2) * 3}" fill="#7a2030"/>' for k in range(5))
def _bead(g, c, c2): return f'<path d="M30 20C40 40 60 40 70 20" stroke="{g("#8a6a44")}" stroke-width="3" fill="none"/><circle cx="50" cy="56" r="20" fill="{g(c)}"/><circle cx="44" cy="50" r="5" fill="#ffffff" opacity=".6"/>'
def _seed(g, c, c2): return f'<path d="M50 20C70 34 72 60 50 82C28 60 30 34 50 20Z" fill="{g(c)}"/><path d="M50 26V76" stroke="{g(c2)}" stroke-width="3"/>'
def _seal(g, c, c2): return f'<circle cx="50" cy="56" r="28" fill="{g(c)}"/><path d="M36 30L28 14M64 30L72 14" stroke="{g(c)}" stroke-width="8"/><circle cx="50" cy="56" r="14" fill="{g(c2)}"/>'
def _ring(g, c, c2): return f'<circle cx="50" cy="58" r="24" fill="none" stroke="{g(c)}" stroke-width="9"/><polygon points="50,18 60,30 50,40 40,30" fill="{g(c2)}"/>'
def _badge(g, c, c2): return ''.join(f'<path d="M{x} 22H{x+24}V52L{x+12} 64L{x} 52Z" fill="{g(c)}"/><circle cx="{x+12}" cy="38" r="5" fill="{g(c2)}"/>' for x in (22, 54))
def _lamp(g, c, c2): return f'<rect x="44" y="12" width="12" height="8" rx="3" fill="{g("#3a3634")}"/><rect x="34" y="22" width="32" height="8" rx="2" fill="{g(c2)}"/><rect x="36" y="30" width="28" height="38" fill="{g(c)}"/><rect x="34" y="68" width="32" height="10" rx="2" fill="{g(c2)}"/><path d="M50 40C54 46 56 50 54 56C53 60 47 60 46 56C44 50 48 46 50 40Z" fill="#fff4d0"/>'
def _locket(g, c, c2): return f'<path d="M50 14V30" stroke="{g(c)}" stroke-width="3"/><circle cx="50" cy="56" r="26" fill="{g(c)}"/><path d="M50 40V56L60 64" stroke="{g(c2)}" stroke-width="4" fill="none" stroke-linecap="round"/>'
def _charm(g, c, c2): return f'<path d="M50 14V26" stroke="{g("#c8a050")}" stroke-width="3"/><path d="M50 26C64 40 66 56 50 80C34 56 36 40 50 26Z" fill="{g(c)}"/><path d="M40 60C46 54 54 66 60 60" stroke="{g(c2)}" stroke-width="3" fill="none"/>'
def _pin(g, c, c2): return f'<rect x="20" y="48" width="56" height="4" rx="2" fill="{g("#c8ccd6")}" transform="rotate(-30 50 50)"/><circle cx="66" cy="40" r="12" fill="{g(c)}"/><path d="M66 32C70 38 70 42 66 46C62 42 62 38 66 32Z" fill="{g(c2)}"/>'
def _coat(g, c, c2): return f'<path d="M34 16L50 26L66 16L84 30L76 46L70 42V86H30V42L24 46L16 30Z" fill="{g(c)}"/><path d="M50 26V86" stroke="{g(c2)}" stroke-width="3"/>'
def _sword(g, c, c2): return f'<path d="M68 16L78 22L46 62L40 56Z" fill="{g(c)}"/><rect x="26" y="56" width="26" height="7" rx="2" fill="{g(c2)}" transform="rotate(-45 39 59)"/><path d="M28 74L36 66L40 70L32 78Z" fill="{g("#5b4231")}"/><circle cx="26" cy="78" r="5" fill="{g(c2)}"/>'
def _coin(g, c, c2): return _token(g, c, c2) + f'<path d="M44 50H56M50 44V56" stroke="{g(c2)}" stroke-width="3"/>'
# v1.1 (12/04, loot): armour, relics, luxuries and the foe materials (vile, not colourful)
def _cuirass(g, c, c2): return f'<path d="M30 20L42 16Q50 22 58 16L70 20L78 34L72 40V78Q50 88 28 78V40L22 34Z" fill="{g(c)}"/><path d="M42 16Q50 22 58 16L56 30Q50 34 44 30Z" fill="{g(c2)}"/><path d="M50 34V80" stroke="{g(c2)}" stroke-width="3"/>' + ''.join(f'<path d="M30 {y}Q50 {y + 6} 70 {y}" stroke="{g(c2)}" stroke-width="2.5" fill="none"/>' for y in (50, 62))
def _mail(g, c, c2): return _cuirass(g, c, c2) + ''.join(f'<circle cx="{x}" cy="{y}" r="2.2" fill="none" stroke="{g(c2)}" stroke-width="1.2"/>' for y in range(42, 76, 6) for x in range(34, 68, 6))
def _scales(g, c, c2): return _cuirass(g, c, c2) + ''.join(f'<path d="M{x - 4} {y}Q{x} {y + 6} {x + 4} {y}" stroke="{g(c2)}" stroke-width="1.6" fill="none"/>' for y in range(42, 78, 6) for x in range(34 + (y // 6 % 2) * 3, 68, 7))
def _cloak(g, c, c2): return f'<path d="M36 18H64L70 30L84 84H16L30 30Z" fill="{g(c)}"/><path d="M36 18H64L60 30H40Z" fill="{g(c2)}"/><path d="M40 30L34 84M60 30L66 84" stroke="{g(c2)}" stroke-width="2"/>'
def _ember(g, c, c2): return f'<path d="M30 70C24 52 36 34 50 30C64 34 76 52 70 70C62 82 38 82 30 70Z" fill="{g("#2a2220")}"/><path d="M38 64C36 52 44 44 50 42C56 44 64 52 62 64C58 72 42 72 38 64Z" fill="{g(c)}"/><path d="M46 58C46 52 50 48 50 48C50 48 54 52 54 58Z" fill="{g(c2)}"/>'
def _gauge(g, c, c2): return f'<circle cx="50" cy="54" r="28" fill="{g(c)}"/><circle cx="50" cy="54" r="21" fill="{g("#f0e8d0")}"/><path d="M50 54L62 40" stroke="{g(c2)}" stroke-width="4" stroke-linecap="round"/><rect x="44" y="18" width="12" height="10" rx="2" fill="{g(c)}"/>' + ''.join(f'<path d="M{50 + 17 * __import__("math").cos(a)} {54 + 17 * __import__("math").sin(a)}L{50 + 21 * __import__("math").cos(a)} {54 + 21 * __import__("math").sin(a)}" stroke="#3a3028" stroke-width="2"/>' for a in (-3.4, -2.6, -1.8, -1.0, -.2))
def _fork(g, c, c2): return f'<path d="M40 16V48Q40 60 50 60Q60 60 60 48V16" stroke="{g(c)}" stroke-width="7" fill="none"/><rect x="47" y="58" width="6" height="28" fill="{g(c)}"/><circle cx="50" cy="86" r="5" fill="{g(c2)}"/>' + ''.join(f'<path d="M{x} 24Q{x + 6} 30 {x} 36" stroke="{g(c2)}" stroke-width="2" fill="none" opacity=".8"/>' for x in (28, 70))
def _pebble(g, c, c2): return f'<path d="M24 60C22 44 36 34 52 34C68 34 80 44 78 60C76 72 64 78 50 78C34 78 26 72 24 60Z" fill="{g(c)}"/><path d="M38 50C46 46 58 48 64 54" stroke="{g(c2)}" stroke-width="3" fill="none"/>'
def _lens(g, c, c2): return f'<circle cx="50" cy="52" r="26" fill="{g(c2)}"/><circle cx="50" cy="52" r="20" fill="{g(c)}"/><path d="M38 44Q44 36 54 38" stroke="#ffffff" stroke-width="3" fill="none" opacity=".7"/>'
def _cord(g, c, c2): return f'<path d="M20 30C40 20 60 40 50 52C40 64 60 80 80 70" stroke="{g(c)}" stroke-width="6" fill="none" stroke-linecap="round"/>' + ''.join(f'<circle cx="{x}" cy="{y}" r="5" fill="{g(c2)}"/>' for x, y in ((32, 26), (54, 40), (46, 62), (66, 76)))
def _reed(g, c, c2): return f'<path d="M24 80L70 20L78 26L32 86Z" fill="{g(c)}"/>' + ''.join(f'<circle cx="{x}" cy="{y}" r="2.5" fill="{WALNUT}"/>' for x, y in ((40, 64), (48, 54), (56, 44))) + f'<path d="M30 84C26 90 36 92 34 84" fill="{g(c2)}"/>'
def _plates(g, c, c2): return ''.join(f'<path d="M{24 + i * 4} {28 + i * 16}L{74 - i * 4} {24 + i * 16}L{70 - i * 4} {38 + i * 16}L{28 + i * 4} {42 + i * 16}Z" fill="{g(c)}"/><path d="M{74 - i * 4} {24 + i * 16}L{80 - i * 4} {30 + i * 16}L{70 - i * 4} {38 + i * 16}" fill="{g(c2)}"/>' for i in range(3))
def _slab(g, c, c2): return f'<path d="M22 30L60 20L80 40L74 76L34 82L18 58Z" fill="{g(c)}"/>' + ''.join(f'<path d="{d}" stroke="{g(c2)}" stroke-width="3" fill="none"/>' for d in ('M30 40L50 52L46 70', 'M50 52L70 46'))
def _coal(g, c, c2): return f'<path d="M26 56L34 34L56 28L74 40L76 62L60 78L36 76Z" fill="{g(c)}"/>' + ''.join(f'<path d="{d}" stroke="{g(c2)}" stroke-width="4" fill="none"/>' for d in ('M36 46L50 54L48 68', 'M50 54L66 48', 'M56 34L58 46'))
def _hookclaw(g, c, c2): return f'<rect x="26" y="52" width="30" height="30" rx="4" fill="{g(c2)}"/><path d="M40 54C40 30 60 16 80 22C66 26 56 36 54 56Z" fill="{g(c)}"/>'
def _shard(g, c, c2): return f'<path d="M30 80L44 22L70 30L58 84Z" fill="{g(c)}"/><path d="M44 22L70 30L66 40L46 34Z" fill="{g(c2)}"/>' + ''.join(f'<circle cx="{x}" cy="{y}" r="2" fill="{WALNUT}"/>' for x, y in ((52, 52), (56, 66), (48, 70)))
def _hide(g, c, c2): return f'<path d="M24 26C36 20 64 20 76 26L72 44L82 62L70 80H30L18 62L28 44Z" fill="{g(c)}"/>' + ''.join(f'<path d="M{x} 36L{x + 4} 44" stroke="{g(c2)}" stroke-width="3"/>' for x in (34, 46, 58))
def _frame(g, c, c2): return f'<rect x="22" y="16" width="56" height="70" rx="3" fill="{g(c)}"/><rect x="30" y="24" width="40" height="54" fill="{g(c2)}"/><circle cx="50" cy="44" r="8" fill="{g("#c98f6a")}"/><path d="M36 78C36 62 64 62 64 78Z" fill="{g("#5a2a2a")}"/>'
def _chandelier(g, c, c2): return f'<path d="M50 10V30" stroke="{g(c)}" stroke-width="3"/><path d="M20 44Q50 64 80 44" stroke="{g(c)}" stroke-width="5" fill="none"/>' + ''.join(f'<path d="M{x} {y}L{x + 4} {y + 10}L{x} {y + 18}L{x - 4} {y + 10}Z" fill="{g(c2)}"/><path d="M{x} {y - 10}C{x + 3} {y - 6} {x + 3} {y - 4} {x} {y - 2}C{x - 3} {y - 4} {x - 3} {y - 6} {x} {y - 10}Z" fill="#ffd27a"/>' for x, y in ((24, 48), (37, 55), (50, 58), (63, 55), (76, 48)))
def _folio(g, c, c2): return f'<rect x="22" y="20" width="56" height="64" rx="3" fill="{g(c)}"/><circle cx="50" cy="52" r="16" fill="none" stroke="{g(c2)}" stroke-width="2"/>' + ''.join(f'<circle cx="{x}" cy="{y}" r="2.5" fill="{g(c2)}"/>' for x, y in ((44, 44), (58, 50), (48, 60), (36, 34), (64, 70)))
GLYPH = {k[1:]: v for k, v in globals().items() if k.startswith('_') and callable(v) and k not in ('_crystal',)}

# ------------------------------------------------------------------ items: rule tables
ITEM = {   # id: (glyph, colour, accent) ; anything missing falls back by kind/group
 'sunfire_peppers': ('pepper', '#e0482a', '#ffb04a'), 'ember_glazed_duck': ('bird', '#c8683a', '#ffb04a'), 'gilded_honey_wine': ('bottle', '#e8b850', '#d0c8b8'),
 'spun_lantern_sugar': ('sugar', '#ffd27a', '#ffffff'), 'radiant_tea': ('cup', '#ffe296', '#b8903a'), 'solar_loaf': ('loaf', '#e0a050', '#ffd27a'), 'flamebrandy': ('bottle', '#c8582a', '#d0c8b8'),
 'frost_oysters': ('shell', '#b8c8d8', '#96C4FF'), 'ice_wine': ('bottle', '#d8e8f8', '#d0c8b8'), 'pearl_custard': ('cup', '#f0e8d0', '#c8c0b0'), 'sea_salt_essence': ('vial', '#5ab0b8', '#d0c8b8'),
 'snow_sorbet': ('cup', '#eaf4ff', '#96C4FF'), 'glacier_trout': ('fish', '#8aa8c0', '#e8f0f8'), 'mist_liqueur': ('bottle', '#a8b8c8', '#d0c8b8'), 'stone_baked_roast': ('plate', '#8a4a2a', '#c8683a'),
 'orebread': ('loaf', '#7a6a5a', '#a89888'), 'deep_mushroom_pie': ('pie', '#a87a48', '#6a5a7a'), 'iron_stout': ('mug', '#3a2a20', '#6a6c76'), 'root_truffles': ('chestnut', '#4a3a2a', '#7a6a5a'), 'quarry_cheese': ('cheese', '#e8c878', '#d8b050'),
 'echo_vial_harmony': ('vial', '#3FE0B0', ''), 'echo_vial_steady': ('vial', '#96C4FF', ''), 'echo_vial_surge': ('vial', '#C77DFF', ''), 'crystal_dust_tea': ('cup', '#9ac8e0', '#b8903a'),
 'charge_salts': ('jar', '#C77DFF', '#6a6c76'), 'overload_ward': ('shield', '#a0482e', '#ffb04a'),
 'herb': ('herb', '#7aa848', ''), 'berry': ('berry', '#8a2a4a', ''), 'honey': ('honey', '#e8b030', '#8a6a44'), 'mushroom': ('mushroom', '#a8542a', '#f0e8d0'), 'root': ('root', '#a87a48', ''),
 'glow_moss': ('moss', '#5ae0b0', ''), 'meat_small': ('meat', '#b85a4a', ''), 'meat': ('meat', '#a04a3a', ''), 'fish_glow': ('fish', '#5ac8d8', '#e8fff8'),
 'field_bandage': ('bandage', '#e8e0d0', '#c8483a'), 'linen_wrap': ('wrap', '#e8e0d0', ''), 'herbal_salve': ('tin', '#7aa848', '#b8903a'), 'menders_poultice': ('pouch', '#8a9a6a', '#5a4a30'),
 'stitch_kit': ('needle', '#c8483a', '#6a4a2a'), 'shrine_water': ('flask', '#9ac8e0', ''), 'healers_draught': ('vial', '#c8483a', ''), 'bone_set_splint': ('splint', '#e8e0d0', '#8a6a44'),
 'drying_powder': ('pouch', '#d8c8a0', '#8a6a44'), 'warming_tea': ('cup', '#c86a2a', '#8a6a44'), 'cooling_salve': ('tin', '#96C4FF', '#6a6c76'), 'grounding_chalk': ('chalk', '#e8e4da', ''),
 'sludge_purge': ('vial', '#5a7a2a', ''), 'smelling_salts': ('jar', '#e8e4da', '#6a6c76'), 'antidote': ('bottle', '#7ac86a', '#d0c8b8'), 'ear_plugs': ('plugs', '#d8b080', ''), 'night_drops': ('dropper', '#3a4a8a', '#6a6c76'), 'focus_incense': ('incense', '#c8b8e8', '#8a6a44'),
 'festival_skewers': ('skewer', '#c8683a', '#7aa848'), 'ring_bread': ('ringbread', '#d8a050', ''), 'lantern_pie': ('pie', '#c8904a', '#ffd27a'), 'dustveil_noodles': ('noodles', '#f0d890', '#a8885a'),
 'smoked_eel': ('fish', '#5a4a3a', '#a87a48'), 'honey_cakes': ('cake', '#d8a050', '#e8b030'), 'clan_jerky': ('meat', '#7a3a2a', ''), 'grove_berries': ('berry', '#4a3a8a', ''), 'roast_chestnuts': ('chestnut', '#8a4a2a', '#e8c878'),
 'plains_milk': ('milk', '#f4f0e8', '#c8b890'), 'lantern_sugar': ('sugar', '#ff9a40', '#ffffff'),
 'warden_hide_coat': ('coat', '#5a4a3a', '#2a2420'), 'second_life_lantern': ('lamp', '#ffc46b', '#5a5250'), 'regressors_locket': ('locket', '#c8a050', '#2a2420'), 'brides_ring': ('ring', '#d8e8f8', '#96C4FF'),
 'tide_reader_charm': ('charm', '#245CDC', '#9AB8F0'), 'first_kings_spare_pin': ('pin', '#d9a23a', '#ffd27a'), 'shard_glass_blade': ('sword', '#b8e4ff', '#6a6c76'), 'childs_wooden_sword': ('sword', '#a87a48', '#7a5a3a'),
 'council_seal': ('seal', '#8a2a2a', '#d9a23a'), 'flame_signet': ('ring', '#d9a23a', '#ff7a2e'), 'officer_badges': ('badge', '#2e4a6b', '#d9a23a'), 'first_kings_lamp': ('lamp', '#fff4d0', '#d9a23a'),
 'ore_scrap': ('ore', '#5a5450', '#8a6a5a'), 'ore_iron': ('ore', '#6a625c', '#a8a8b0'), 'ore_fine': ('ore', '#6a625c', '#d8a050'),
 'timber_green': ('log', '#6a7a4a', '#a8b878'), 'timber_seasoned': ('log', '#8a6a44', '#c8a878'), 'timber_heartwood': ('log', '#6a3a22', '#b8703a'),
 'cloth_and_hide_rough': ('bolt', '#8a7a5a', '#a89878'), 'cloth_and_hide_woven': ('bolt', '#5a6a8a', '#8a9ab8'), 'cloth_and_hide_oiled': ('bolt', '#4a3a2a', '#8a6a44'),
 'aetherium': ('ingot', '#9ac8e0', '#5a8aa8'), 'veilshard': ('cut', '#4a3a6a', ''), 'teraforge': ('ingot', '#b8703a', '#6a3a22'),
 'lockpick_set_bent': ('picks', '#8a7a6a', '#5a4a3a'), 'lockpick_set_steel': ('picks', '#c8ccd6', '#4a3628'), 'lockpick_set_master': ('picks', '#d9a23a', '#2a2420'), 'whetstone': ('whetstone', '#8a8a90', '#5a5a60'),
 'barter_bundle': ('bundle', '#a88a5a', '#6a4a2a'), 'salt': ('sack', '#e8e4da', '#8a6a44'), 'calcified_bone': ('bone', '#e8e4da', ''), 'tallow': ('candle', '#e8dcb0', ''), 'fat': ('jar', '#f0e0a8', '#8a6a44'),
 'sludge': ('jar', '#2a2418', '#5a7a2a'), 'hybrid_part': ('gland', '#6a4a5a', '#e02030'),
 'antler': ('antler', '#d8c8a0', ''), 'horn': ('horn', '#d8ccb0', '#d8ccb0'), 'tusk': ('tusk', '#e8e0cc', ''), 'fang': ('fang', '#f0ece0', ''), 'claw': ('claw', '#3a2e26', ''), 'storm_horn': ('horn', '#d8ccb0', '#C77DFF'),
 'drake_scale': ('scale', '#2a7a8a', '#5ab0b8'), 'pearl': ('pearl', '#f4f0f8', ''), 'shell': ('shell', '#e8c8a8', '#c8a888'), 'feather': ('feather', '#8a7a6a', '#e8e0d0'), 'feather_fine': ('feather', '#e8e0d0', '#b8903a'),
 'feather_storm': ('feather', '#4a3a6a', '#C77DFF'), 'beast_trophy': ('trophy', '#8a6a44', '#4a3a2a'), 'cult_token': ('hand_token', '#2a2024', '#7a2030'), 'trophy_azure_drake': ('scale', '#245CDC', '#9AB8F0'),
 'trophy_thunderhoof': ('horn', '#d8d0e8', '#C77DFF'), 'keepsake_saiya_coin': ('coin', '#d9a23a', '#C77DFF'), 'keepsake_rhen_bead': ('bead', '#5ab0d8', ''), 'keepsake_kaelin_shard': ('chip', '#b8ad84', ''),
 'keepsake_lirael_seed': ('seed', '#56723f', '#8aaa5e'), 'keepsake_wade_whetstone': ('whetstone', '#5a5e68', '#3a3638'),
}
ITEM.update({   # v1.1 loot (quest thread's loot_items.json): foe materials are vile, never colourful
 'thrall_sludge': ('jar', '#141210', '#3a3a2a'), 'thrall_tooth': ('fang', '#8a8680', ''), 'pack_hunter_tendon': ('cord', '#3a3634', '#5a5450'), 'skirler_reed': ('reed', '#c8c0a8', '#8a8a6a'),
 'binder_chitin': ('plates', '#1e3a24', '#3a5a3a'), 'binder_venom_sac': ('gland', '#4a5a48', '#2a3a2a'), 'binder_queen_stinger': ('fang', '#141414', ''),
 'hulk_plate': ('slab', '#1e1a18', '#ff7a2e'), 'hulk_core': ('coal', '#2a1a14', '#ff8a2e'), 'hulk_claw_hook': ('hookclaw', '#141210', '#3a3230'), 'hulk_shield_slab': ('slab', '#3a3430', '#8a8070'),
 'warden_honour_cord': ('cord', '#6a6660', '#4a4640'), 'warden_blade_shard': ('shard', '#3a3a40', '#6a6a72'), 'rimeback_frost_hide': ('hide', '#9a9a94', '#c8d0d4'), 'stiltwing_quill': ('feather', '#6a5a40', '#3a3020'),
 'hollowhorn_horn': ('horn', '#8a8a84', '#8a8a84'), 'brinejaw_tooth': ('fang', '#c8b880', ''), 'cult_sigil_ring': ('ring', '#5a5048', '#2a2420'), 'adept_ward_glass': ('lens', '#8a9aa0', '#4a4440'),
 'padded_jack': ('cuirass', '#a8946a', '#6a5a40'), 'leather_brigandine': ('cuirass', '#6a4a30', '#c8a050'), 'guard_mail': ('mail', '#8a8e96', '#5a5e66'), 'scale_hauberk': ('scales', '#8a8a7a', '#4a4a40'),
 'chitin_lamellar': ('cuirass', '#1e3a24', '#0e1a10'), 'citadel_half_plate': ('cuirass', '#a8acb4', '#5a5e68'), 'terrace_gilded_plate': ('cuirass', '#d9a23a', '#fff0c0'),
 'lampwright_coat': ('coat', '#5a3a2a', '#ff9a40'), 'banked_ember': ('ember', '#ff7a2e', '#ffd070'), 'frostbound_mantle': ('cloak', '#c8d8e8', '#96C4FF'), 'unmelting_bead': ('bead', '#d8ecff', ''),
 'copper_laced_jack': ('cuirass', '#4a3a3a', '#c87a3a'), 'spark_counter': ('gauge', '#b8703a', '#C77DFF'), 'tidewrack_coat': ('coat', '#2a4a5a', '#5a8aa8'), 'mercy_shell': ('shell', '#d8ecf4', '#9AB8F0'),
 'ironroot_ringmail': ('mail', '#5a5a52', '#3FE0B0'), 'tuning_fork': ('fork', '#c8ccd6', '#3FE0B0'), 'warren_felt': ('coat', '#5a4a6a', '#8E72C8'), 'low_road_pebble': ('pebble', '#4a3a6a', '#8E72C8'),
 'tombward_plate': ('cuirass', '#e8dcc0', '#b8903a'), 'dawn_glass': ('lens', '#FFE296', '#b8903a'), 'hessa_cord': ('cord', '#6a6660', '#3a3634'), 'korrund_mantle': ('cloak', '#4a4644', '#2a2624'),
 'gilt_signet': ('ring', '#d9a23a', '#8a2a2a'), 'court_silk_coat': ('coat', '#6a2a4a', '#d9a23a'), 'kings_vintage': ('bottle', '#5a1a2a', '#d9a23a'), 'terrace_portrait': ('frame', '#d9a23a', '#3a4a5a'),
 'crystal_chandelier': ('chandelier', '#d9a23a', '#d8ecff'), 'first_war_blade': ('sword', '#8a8e96', '#d9a23a'), 'star_chart_folio': ('folio', '#2a3a5a', '#ffe296'),
})
ITEM.update({   # v1.2 sea fauna parts (quests 0021, 12/04): charged sea beasts, muted and salt-grey, the lures faintly lit
 'drake_membrane': ('hide', '#3a5a6a', '#6a8a9a'), 'drake_horn': ('horn', '#c8ccc4', '#5ab0b8'), 'siren_claw': ('claw', '#2a3a40', ''), 'siren_lure': ('bead', '#7ad8c8', ''),
 'phantom_rag': ('hide', '#6a6a72', '#3a3a42'), 'phantom_core': ('coal', '#2a2a34', '#a8a0d8'), 'barnacle_plate': ('slab', '#5a5a52', '#a8a090'), 'reef_coral_plate': ('plates', '#9a7a6c', '#5e4a44'),
 'behemoth_scale': ('scale', '#1e2a30', '#4a6a74'), 'behemoth_lure': ('bead', '#a8e8d8', ''),
})
RELIC = '#e8dcc0'   # labyrinth and captain uniques (unsellable): one bone-white relic rim
GRADES = {'plain': '#6a625a', 'honed': '#a8acb4', 'tempered': '#4a7ab0', 'balanced': '#3a9a78', 'masterwork': '#d9a23a', 'storied': '#a04a6a', 'relic': RELIC}
HARMFUL = set()
EXTRA_ITEMS = None   # optional second items file (the loot thread's loot_items.json) until its patch lands

def item_spec(it):
    i = it['id']
    if it['kind'] == 'weapon': return dict(kind='item', plaque='sq', rim=RELIC if it.get('relic') else BRASS, glyph='weapon:' + i, c='', c2='')
    if i in ITEM: g, c, c2 = ITEM[i]
    elif i.startswith('oath_token_'): g, c, c2 = 'token', COMP[i[11:]], '#d9a23a'
    elif '_shard_' in i:
        p = SHARD_POWER[i.split('_shard_')[0]]; g, c, c2 = i.split('_shard_')[1], POWER[p], ''
        return dict(kind='item', plaque='sq', rim=POWER[p], glyph=g, c=c, c2=c2 or c)
    else: g, c, c2 = 'sack', '#8a7a5a', '#6a4a2a'
    rim = RELIC if it.get('relic') else BRASS if it['kind'] in ('key', 'gear', 'armour') else DARK
    return dict(kind='item', plaque='sq', rim=rim, glyph=g, c=c, c2=c2 or c)

# ------------------------------------------------------------------ powers and weave arts
def _pyre(g): return f'<path d="M50 16C58 32 72 38 70 60C69 74 60 82 50 82C38 82 29 73 30 60C31 50 38 46 40 38C44 46 46 50 50 52C52 42 48 30 50 16Z" fill="{g("#ff7a2e")}"/><path d="M50 56C55 62 58 66 57 72C56 77 53 79 50 79C46 79 43 76 43 72C43 66 48 64 50 56Z" fill="{g("#ffd070")}"/>'
def _frost(g): return f'<g fill="{g("#96C4FF")}">' + ''.join(f'<rect x="46" y="16" width="8" height="68" rx="2" transform="rotate({a} 50 50)"/>' for a in (0, 60, 120)) + ''.join(f'<path d="M50 24L58 32L50 30L42 32Z" transform="rotate({a} 50 50)"/>' for a in range(0, 360, 60)) + f'</g><polygon points="50,40 59,50 50,60 41,50" fill="{g("#EAF4FF")}"/>'
def _volt(g): return f'<path d="M58 12L28 54H48L40 88L74 42H53Z" fill="{g("#C77DFF")}"/>'
def _aqua(g): return f'<path d="M50 14C60 32 72 44 72 60C72 73 62 82 50 82C38 82 28 73 28 60C28 44 40 32 50 14Z" fill="{g("#245CDC")}"/><path d="M36 62C44 56 52 68 64 60C62 70 56 76 50 76C42 76 37 70 36 62Z" fill="{g("#9AB8F0")}"/>'
def _thrum(g): return f'<circle cx="50" cy="50" r="9" fill="{g("#C8FFEE")}"/>' + ''.join(f'<path d="M{50-r} 50A{r} {r} 0 0 1 {50+r} 50" stroke="{g("#3FE0B0")}" stroke-width="{6-i}" fill="none" stroke-linecap="round"/><path d="M{50-r} 50A{r} {r} 0 0 0 {50+r} 50" stroke="{g("#1FA07C")}" stroke-width="{6-i}" fill="none" stroke-linecap="round" opacity=".7"/>' for i, r in enumerate((18, 27, 36)))
def _draw(g): return f'<circle cx="50" cy="50" r="30" fill="{g("#2A1A4A")}"/><path d="M50 22A28 28 0 0 1 78 50A20 20 0 0 1 58 70A12 12 0 0 1 46 58A6 6 0 0 1 52 52" stroke="{g("#8E72C8")}" stroke-width="6" fill="none" stroke-linecap="round"/><circle cx="50" cy="50" r="5" fill="#120e1c"/>'
def _dawn(g): return f'<g fill="{g("#FFE296")}">' + ''.join(f'<path d="M50 10L54 28H46Z" transform="rotate({i * 30} 50 50)"/>' for i in range(12)) + f'</g><circle cx="50" cy="50" r="18" fill="{g("#fff4d0")}"/>'
PGLYPH = {'Thermal': _pyre, 'Kinetic': _frost, 'Electrostatic': _volt, 'Aqua': _aqua, 'Resonant': _thrum, 'Gravitational': _draw, 'Luminous': _dawn}
WEAVES = {'Thermal': 'flame_arc', 'Kinetic': 'shatter_slam', 'Electrostatic': 'lightning_lunge', 'Aqua': 'undertow', 'Resonant': 'ringing_blow', 'Gravitational': 'reeling_hook', 'Luminous': 'dawn_cut'}

def mini(fn, s, x=50, y=50): return lambda g: f'<g transform="translate({x - 50 * s} {y - 50 * s}) scale({s})">{fn(g)}</g>'

def weave_body(p, g):
    blade = f'<path d="M74 18L82 24L40 70L34 64Z" fill="{g("#c8ccd6")}"/><path d="M24 80L34 70L38 74L28 84Z" fill="{g("#5b4231")}"/>'
    arc = {'Thermal': f'<path d="M20 60A34 34 0 0 1 72 26" stroke="{g(POWER[p])}" stroke-width="7" fill="none" stroke-linecap="round"/>',
           'Kinetic': f'<path d="M14 82H86" stroke="{g(POWER[p])}" stroke-width="6"/>' + ''.join(f'<path d="M{x} 82L{x+6} 66L{x+12} 82Z" fill="{g("#EAF4FF")}"/>' for x in (16, 62)),
           'Electrostatic': f'<path d="M16 54H30L26 62H44" stroke="{g(POWER[p])}" stroke-width="5" fill="none"/>',
           'Aqua': f'<path d="M14 66C26 56 36 76 50 66C62 58 72 74 86 64" stroke="{g(POWER[p])}" stroke-width="7" fill="none" stroke-linecap="round"/>',
           'Resonant': ''.join(f'<path d="M{70-r} {30+r}A{r} {r} 0 0 1 {70} {30}" stroke="{g(POWER[p])}" stroke-width="4" fill="none"/>' for r in (12, 22)),
           'Gravitational': f'<path d="M78 70C60 82 30 76 24 56" stroke="{g("#8E72C8")}" stroke-width="7" fill="none" stroke-linecap="round"/><path d="M18 60L24 50L32 60Z" fill="{g("#8E72C8")}"/>',
           'Luminous': f'<path d="M20 60A34 34 0 0 1 72 26" stroke="{g(POWER[p])}" stroke-width="7" fill="none" stroke-linecap="round"/><circle cx="22" cy="24" r="8" fill="{g("#fff4d0")}"/>'}[p]
    return arc + blade + mini(PGLYPH[p], .34, 70, 72)(g)

# ------------------------------------------------------------------ skills (shield plaque, tree colour rim) and Signals
def S(path, fill=True): return lambda g, c: f'<path d="{path}" fill="{g(c)}"/>' if fill else f'<path d="{path}" stroke="{g(c)}" stroke-width="6" fill="none" stroke-linecap="round" stroke-linejoin="round"/>'
SK = {   # small skill glyph library
 'shield': S('M50 20L74 28V48C74 64 64 74 50 80C36 74 26 64 26 48V28Z'), 'blade': S('M70 18L80 24L44 66L38 60ZM26 76L36 66L40 70L30 80Z'),
 'twoblades': lambda g, c: S('M70 18L80 24L44 66L38 60Z')(g, c) + S('M30 18L20 24L56 66L62 60Z')(g, c),
 'fist': S('M30 40H70V66C70 76 62 82 50 82C38 82 30 76 30 66ZM30 30H70V40H30Z'), 'boot': S('M36 18H56V58L80 66V80H30V58Z'),
 'eye': lambda g, c: f'<path d="M14 50Q50 20 86 50Q50 80 14 50Z" fill="{g(c)}"/><circle cx="50" cy="50" r="12" fill="{WALNUT}"/><circle cx="50" cy="50" r="5" fill="{g(c)}"/>',
 'lock': lambda g, c: f'<path d="M36 44V34C36 20 64 20 64 34V44" stroke="{g(c)}" stroke-width="7" fill="none"/><rect x="28" y="44" width="44" height="36" rx="6" fill="{g(c)}"/><circle cx="50" cy="60" r="5" fill="{WALNUT}"/>',
 'coin': lambda g, c: _coin(g, c, '#8a6a20'), 'hand': S('M30 84V48C30 42 38 42 38 48V30C38 24 46 24 46 30V26C46 20 54 20 54 26V30C54 24 62 24 62 30V52C66 44 74 46 72 54L64 76C62 82 58 84 54 84Z'),
 'crystal': lambda g, c: _crystal(g, c, c, .8), 'gear': lambda g, c: ''.join(f'<rect x="45" y="14" width="10" height="72" rx="2" fill="{g(c)}" transform="rotate({a} 50 50)"/>' for a in (0, 45, 90, 135)) + f'<circle cx="50" cy="50" r="24" fill="{g(c)}"/><circle cx="50" cy="50" r="9" fill="{WALNUT}"/>',
 'book': S('M18 26C30 22 42 24 50 30C58 24 70 22 82 26V78C70 74 58 76 50 82C42 76 30 74 18 78Z'), 'scroll': S('M26 20H70C76 20 78 26 74 30V78C74 84 70 86 66 86H24C18 86 18 78 24 78H30V28C30 24 28 20 26 20Z'),
 'house': S('M16 50L50 20L84 50H74V84H26V50Z'), 'road': lambda g, c: S('M40 86L46 14H54L60 86Z')(g, c) + ''.join(f'<rect x="48" y="{y}" width="4" height="8" fill="{WALNUT}"/>' for y in (24, 44, 64)),
 'smoke': lambda g, c: ''.join(f'<circle cx="{x}" cy="{y}" r="{r}" fill="{g(c)}" opacity=".9"/>' for x, y, r in ((36, 60, 18), (56, 50, 20), (66, 66, 14), (46, 36, 12))),
 'chain': lambda g, c: ''.join(f'<rect x="{x}" y="{y}" width="24" height="14" rx="7" fill="none" stroke="{g(c)}" stroke-width="6" transform="rotate(-40 {x+12} {y+7})"/>' for x, y in ((18, 56), (38, 40), (58, 24))),
 'flame': lambda g, c: _pyre(g), 'lamp': lambda g, c: _lamp(g, c, '#5a5250'), 'horn': lambda g, c: _horn(g, c, c),
 'people': lambda g, c: ''.join(f'<circle cx="{x}" cy="34" r="10" fill="{g(c)}"/><path d="M{x-16} 80C{x-16} 58 {x+16} 58 {x+16} 80Z" fill="{g(c)}"/>' for x in (34, 66)),
 'pot': lambda g, c: f'<path d="M20 44H80V64C80 76 68 84 50 84C32 84 20 76 20 64Z" fill="{g(c)}"/><rect x="16" y="40" width="68" height="8" rx="3" fill="{g(c)}"/>' + ''.join(f'<path d="M{x} 34C{x-4} 28 {x+4} 24 {x} 16" stroke="{g("#e8dcc0")}" stroke-width="3" fill="none"/>' for x in (40, 60)),
 'paw': lambda g, c: f'<ellipse cx="50" cy="62" rx="18" ry="15" fill="{g(c)}"/>' + ''.join(f'<ellipse cx="{x}" cy="{y}" rx="7" ry="9" fill="{g(c)}"/>' for x, y in ((28, 42), (42, 30), (58, 30), (72, 42))),
 'storm': lambda g, c: f'<path d="M24 50C16 50 16 34 28 34C30 22 48 20 54 30C64 24 78 32 74 44C84 46 82 60 72 60H28Z" fill="{g(c)}"/><path d="M50 60L42 74H52L46 88" stroke="{g("#C77DFF")}" stroke-width="4" fill="none"/>',
 'wall': lambda g, c: ''.join(f'<rect x="{x}" y="{y}" width="22" height="12" fill="{g(c)}"/>' for y in (26, 40, 54, 68) for x in ((18, 42, 66) if y % 28 == 26 else (30, 54))),
 'arrow': S('M14 50H66M52 34L70 50L52 66', False), 'target': lambda g, c: ''.join(f'<circle cx="50" cy="50" r="{r}" fill="none" stroke="{g(c)}" stroke-width="5"/>' for r in (30, 18)) + f'<circle cx="50" cy="50" r="6" fill="{g(c)}"/>',
 'dagger': S('M58 14L64 18L44 60L38 56ZM30 70L38 60L42 64L34 74Z'), 'drop': S('M50 14C62 34 72 46 72 60C72 74 62 82 50 82C38 82 28 74 28 60C28 46 38 34 50 14Z'),
 'mantle': S('M20 30H80V40H20ZM36 40H48V60L60 72V84H44V68L36 60Z'), 'grade': lambda g, c: SK['book'](g, c) + f'<path d="M40 50L48 58L62 42" stroke="{WALNUT}" stroke-width="5" fill="none"/>',
 'turret': lambda g, c: _lamp(g, c, '#6a6c76') + f'<path d="M72 50H90" stroke="{g("#ffd27a")}" stroke-width="4"/>',
}
SKILL_GLYPH = {
 'guard_and_parry': 'shield', 'loose_grip': 'blade', 'tight_grip': 'fist', 'dual_wield': 'twoblades', 'wall_run': 'boot', 'mantle': 'mantle', 'soft_fall': 'drop',
 'riposte': 'twoblades', 'feint': 'smoke', 'measure': 'eye', 'lunge': 'arrow', 'bind_the_blade': 'chain', 'off_hand_dagger': 'dagger', 'counter_step': 'boot', 'disarm': 'hand', 'perfect_line': 'blade',
 'guard_break': 'shield', 'wild_swing': 'fist', 'shoulder_check': 'fist', 'grapple': 'hand', 'throw': 'arrow', 'brace': 'shield', 'wall_slam': 'wall', 'heavy_armour_training': 'shield', 'unstoppable': 'arrow',
 'quiet_step': 'boot', 'pickpocket': 'hand', 'lockpick': 'lock', 'backstab': 'dagger', 'smoke_and_vanish': 'smoke', 'climb_fast': 'mantle', 'mark_a_target': 'target', 'poisoned_edge': 'drop', 'ghost': 'smoke',
 'field_repair': 'gear', 'crystal_trap': 'crystal', 'read_a_conduit': 'eye', 'overcharge_a_crystal': 'crystal', 'turret_lamp': 'turret', 'magazine_juggling': 'crystal', 'rig': 'gear', 'salvage': 'gear', 'grammar_engine': 'book',
 'arrest': 'chain', 'baton_training': 'blade', 'call_for_backup': 'horn', 'read_a_crowd': 'people', 'contract_knives': 'dagger', 'pin': 'chain', 'shield_wall': 'wall', 'kings_writ': 'scroll',
 'fence': 'coin', 'forged_papers': 'scroll', 'safehouse_network': 'house', 'bribe': 'coin', 'heist_planning': 'scroll', 'crew_call': 'people', 'smugglers_routes': 'road', 'vanish': 'smoke',
 'haggle': 'coin', 'house_credit': 'coin', 'hire_retainers': 'people', 'buy_a_shop': 'house', 'trade_routes': 'road', 'make_charges_disappear': 'scroll', 'patron': 'people',
 'read_glyphs': 'book', 'identify_relics': 'eye', 'field_grammar_hint': 'book', 'resonant_crafting_at_grade_2': 'grade', 'ancient_tech': 'gear', 'lore_of_foes': 'book', 'deep_reading': 'book',
 'silent_oath': 'hand', 'flame_sight': 'eye', 'knightly_forms': 'blade', 'hunt_the_cult': 'flame', 'purge': 'flame', 'hold_the_line': 'shield', 'veiled_edge': 'blade',
 'tracking': 'paw', 'mounts_or_rails_off_road': 'road', 'barter': 'coin', 'field_cooking': 'pot', 'beast_lore': 'paw', 'survive_the_storms': 'storm', 'guide_caravans': 'road', 'edge_walker': 'storm',
}
SIG = {   # Signals: (glyph builder on the diamond)
 'ping': lambda g, c: f'<path d="M50 22C62 22 70 30 70 42C70 56 50 76 50 76C50 76 30 56 30 42C30 30 38 22 50 22Z" fill="{g(c)}"/><circle cx="50" cy="42" r="8" fill="{WALNUT}"/>',
 'follow_me': lambda g, c: SK['arrow'](g, c), 'come_here': lambda g, c: f'<circle cx="50" cy="50" r="9" fill="{g(c)}"/>' + ''.join(f'<path d="M{50 + 34 * x} {50 + 34 * y}L{50 + 18 * x} {50 + 18 * y}M{50 + 18 * x + 8 * y} {50 + 18 * y + 8 * x}L{50 + 18 * x} {50 + 18 * y}L{50 + 18 * x - 8 * y} {50 + 18 * y - 8 * x}" stroke="{g(c)}" stroke-width="6" fill="none" stroke-linecap="round"/>' for x, y in ((1, 0), (-1, 0), (0, 1), (0, -1))),
 'wait': lambda g, c: SK['hand'](g, c), 'revive': lambda g, c: f'<path d="M50 78C20 58 22 30 38 28C46 28 50 36 50 36C50 36 54 28 62 28C78 30 80 58 50 78Z" fill="{g("#c8483a")}"/><path d="M50 40V64M38 52H62" stroke="#fff4d0" stroke-width="5"/>',
 'tandem_now': lambda g, c: f'<circle cx="40" cy="50" r="16" fill="none" stroke="{g(c)}" stroke-width="6"/><circle cx="60" cy="50" r="16" fill="none" stroke="{g("#3FA8A0")}" stroke-width="6"/>',
 'cover_me': lambda g, c: SK['shield'](g, c), 'trade': lambda g, c: f'<path d="M22 38H72M60 26L74 38L60 50" stroke="{g(c)}" stroke-width="6" fill="none" stroke-linecap="round"/><path d="M78 62H28M40 50L26 62L40 74" stroke="{g("#3FA8A0")}" stroke-width="6" fill="none" stroke-linecap="round"/>',
 'yes': lambda g, c: f'<path d="M26 52L42 68L74 32" stroke="{g("#7ac86a")}" stroke-width="9" fill="none" stroke-linecap="round"/>', 'no': lambda g, c: f'<path d="M30 30L70 70M70 30L30 70" stroke="{g("#c8483a")}" stroke-width="9" stroke-linecap="round"/>',
 'thanks': lambda g, c: f'<path d="M50 74C24 56 26 32 40 30C46 30 50 36 50 36C50 36 54 30 60 30C74 32 76 56 50 74Z" fill="{g(c)}"/>', 'sorry': lambda g, c: f'<circle cx="50" cy="40" r="12" fill="{g(c)}"/><path d="M30 80C30 60 70 60 70 80Z" fill="{g(c)}"/><path d="M42 38H46M54 38H58" stroke="{WALNUT}" stroke-width="3"/>',
 'well_done': lambda g, c: f'<polygon points="50,18 58,40 82,40 62,54 70,78 50,64 30,78 38,54 18,40 42,40" fill="{g(c)}"/>', 'go_on': lambda g, c: f'<path d="M20 62C40 62 52 50 60 34M50 34H62V46" stroke="{g(c)}" stroke-width="6" fill="none" stroke-linecap="round"/>',
}
def _fig(arms, legs='M44 62L40 84M56 62L60 84', head=(50, 28), extra=''):
    return lambda g, c: f'<circle cx="{head[0]}" cy="{head[1]}" r="9" fill="{g(c)}"/><path d="M50 38V62" stroke="{g(c)}" stroke-width="9" stroke-linecap="round"/><path d="{arms}" stroke="{g(c)}" stroke-width="6" fill="none" stroke-linecap="round"/><path d="{legs}" stroke="{g(c)}" stroke-width="7" fill="none" stroke-linecap="round"/>' + extra
SIG.update({
 'wave': _fig('M50 44L34 56M50 44L66 30L64 16'), 'bow': _fig('M50 44L40 60M50 44L60 60', head=(42, 34)), 'cheer': _fig('M50 44L34 22M50 44L66 22'), 'laugh': _fig('M50 46L38 54L44 62M50 46L62 54L56 62', extra='<path d="M44 30Q50 36 56 30" stroke="#2c2622" stroke-width="2" fill="none"/>'),
 'shrug': _fig('M50 44L34 40L30 30M50 44L66 40L70 30'), 'point': _fig('M50 44L84 40M50 44L38 58'), 'sit': _fig('M50 44L38 56M50 44L62 56', 'M44 62H64L64 80M44 62L40 70', head=(50, 30)), 'salute': _fig('M50 44L40 34L48 24M50 44L38 58'),
 'high_five': lambda g, c: SK['hand'](g, c) + f'<g transform="translate(100 0) scale(-1 1)" opacity=".85">{SK["hand"](g, "#3FA8A0")}</g>',
 'arm_clasp': lambda g, c: f'<path d="M14 66L46 44M86 66L54 44" stroke="{g(c)}" stroke-width="10" stroke-linecap="round"/><circle cx="50" cy="42" r="10" fill="{g("#3FA8A0")}"/>',
 'embrace': lambda g, c: _fig('M50 44L64 56M50 44L36 56', head=(40, 28))(g, c) + f'<circle cx="62" cy="28" r="9" fill="{g("#3FA8A0")}"/>',
 'back_to_back': lambda g, c: f'<circle cx="38" cy="26" r="9" fill="{g(c)}"/><path d="M40 36V64" stroke="{g(c)}" stroke-width="9"/><circle cx="62" cy="26" r="9" fill="{g("#3FA8A0")}"/><path d="M60 36V64" stroke="{g("#3FA8A0")}" stroke-width="9"/>',
 'toast': lambda g, c: f'<g transform="rotate(-16 40 50)">{_mug(g, "#e8b030", c)}</g>'.replace('<rect x="26" y="28"', '<rect x="26" y="28"'),
})

def build():
    """-> list of (id, kind, svg body builder(g), plaque, rim) for every icon the game names."""
    out = []
    items = json.load(open(ITEMS_PATH))['items']
    if EXTRA_ITEMS:
        have = {x['id'] for x in items}
        for x in json.load(open(EXTRA_ITEMS))['items']:
            if x['id'] not in have: items.append(dict(x, relic=str(x.get('source', '')).startswith('labyrinth.') or x['id'] in ('ysgar_cleaver', 'hessa_cord', 'korrund_mantle')))
    for it in items:
        sp = item_spec(it); out.append(dict(id='item:' + it['id'], **sp))
    for p, col in POWER.items():
        out.append(dict(id='power:' + POWER_NAME[p].lower(), kind='power', plaque='ci', rim=col, glyph='power:' + p, c=col, c2=col))
        out.append(dict(id='weave:' + WEAVES[p], kind='weave', plaque='ci', rim=col, glyph='weave:' + p, c=col, c2=col))
    sk = json.load(open(SKILLS_PATH))['skills']
    for sid, s in sk.items():
        out.append(dict(id='skill:' + sid, kind='skill', plaque='sh', rim=TREE[s['tree']], glyph='skill:' + SKILL_GLYPH.get(sid, 'book'), c=TREE[s['tree']] if s['tree'] not in ('warden', 'shade', 'reader', 'rogue') else '#d8ccb0', c2=''))
    cw = json.load(open(WHEEL_PATH))
    for sec in ('calls', 'replies', 'emotes', 'paired'):
        for x in cw[sec]: out.append(dict(id='signal:' + x['id'], kind='signal', plaque='di', rim=BRASS, glyph='signal:' + x['id'], c='#e8d098', c2=''))
    return out

def svg_of(e, size=128):
    g = Pal(); gl = e['glyph']
    if gl.startswith('weapon:'): body = mini(lambda gg: WEAPON[gl[7:]](gg), .9, 50, 50)(g)
    elif gl.startswith('power:'): body = PGLYPH[gl[6:]](g)
    elif gl.startswith('weave:'): body = weave_body(gl[6:], g)
    elif gl.startswith('skill:'): body = mini(lambda gg: SK[gl[6:]](gg, e['c']), .78, 50, 50)(g)
    elif gl.startswith('signal:'): body = mini(lambda gg: SIG[gl[7:]](gg, e['c']), .74, 50, 50)(g)
    else: body = mini(lambda gg: GLYPH[gl](gg, e['c'], e['c2']), .86, 50, 50)(g)
    # a stroke on a straight line has a zero-width box, where a box-relative gradient paints nothing: strokes use the icon's space
    body = re.sub(r'stroke="url\(#(g\d+)\)"', r'stroke="url(#\1u)"', body)
    defs = ''.join(g.defs) + ''.join(d.replace(f'id="{i}"', f'id="{i}u" gradientUnits="userSpaceOnUse"').replace('x2="1" y2="1"', 'x2="100" y2="100"') for d, i in zip(g.defs, g.ids.values()))
    return f'<svg width="{size}" height="{size}" viewBox="0 0 100 100" xmlns="http://www.w3.org/2000/svg"><defs>{defs}</defs>{plaque(e["plaque"], e["rim"])}{body}</svg>'

# ------------------------------------------------------------------ weapons, one drawing per id (diagonal, hilt bottom-left)
STEEL, BRONZE, WOOD, GRIP, GOLD = '#c8ccd6', '#c08a48', '#a87a48', '#5b4231', '#d9a23a'
def _blade(g, tip, edge, col=STEEL, guard=BRASS, wide=7):
    return (f'<path d="M30 70L{tip[0]} {tip[1]}L{edge[0]} {edge[1]}L{30 + wide} {70 + wide}Z" fill="{g(col)}"/>'
            f'<rect x="20" y="66" width="30" height="7" rx="2" fill="{g(guard)}" transform="rotate(-45 35 69)"/><path d="M14 86L28 72L32 76L18 90Z" fill="{g(GRIP)}"/><circle cx="14" cy="88" r="5" fill="{g(guard)}"/>')
def _haft(g, col=WOOD, x0=14, y0=88, x1=70, y1=32, w=6): return f'<path d="M{x0} {y0}L{x1} {y1}" stroke="{g(col)}" stroke-width="{w}" stroke-linecap="round"/>'
WEAPON = {
 'street_cleaver': lambda g: _blade(g, (66, 18), (84, 34), '#a8acb6', '#6a6c76', 14),
 'knights_sword': lambda g: _blade(g, (82, 14), (86, 18)),
 'lamplighters_hookblade': lambda g: _blade(g, (74, 20), (80, 26)) + f'<path d="M74 20C86 10 92 26 80 30" stroke="{g(STEEL)}" stroke-width="5" fill="none"/><circle cx="86" cy="12" r="5" fill="{g("#ffc46b")}"/>',
 'solari_sunsabre': lambda g: f'<path d="M30 70C48 40 62 24 86 14C70 34 56 54 37 77Z" fill="{g("#e8d8a8")}"/>' + _blade(g, (30, 70), (37, 77), STEEL, GOLD) + f'<circle cx="70" cy="30" r="6" fill="{g("#ffe296")}"/>',
 'clan_sickle_sword': lambda g: f'<path d="M30 70L54 44C62 34 80 30 86 40C76 36 66 42 60 50L37 77Z" fill="{g(BRONZE)}"/>' + _blade(g, (30, 70), (37, 77), BRONZE, '#7a5a3a'),
 'guard_flechette': lambda g: _haft(g, '#6a6c76', 14, 88, 62, 40, 8) + f'<path d="M58 30L86 14L70 42Z" fill="{g(STEEL)}"/><rect x="40" y="54" width="14" height="10" fill="{g("#2e4a6b")}" transform="rotate(-45 47 59)"/>',
 'guard_pike': lambda g: _haft(g) + f'<path d="M66 36L90 10L72 42Z" fill="{g(STEEL)}"/><rect x="58" y="38" width="12" height="6" fill="{g("#2e4a6b")}" transform="rotate(-45 64 41)"/>',
 'thalor_boarding_spear': lambda g: _haft(g) + f'<path d="M66 36L90 10L72 42Z" fill="{g(STEEL)}"/><path d="M68 34L58 30M68 34L72 44" stroke="{g(STEEL)}" stroke-width="5" stroke-linecap="round"/>',
 'hunters_javelin': lambda g: _haft(g, WOOD, 20, 82, 74, 28, 4) + f'<path d="M72 30L88 12L78 34Z" fill="{g("#8a8a90")}"/><path d="M20 82L12 84M20 82L18 90" stroke="{g("#a8542a")}" stroke-width="4"/>',
 'shadow_needle': lambda g: f'<path d="M36 64L84 16L42 70Z" fill="{g("#4a4458")}"/><path d="M22 78L36 64L42 70L28 84Z" fill="{g("#2a2420")}"/><circle cx="22" cy="84" r="4" fill="{g("#6a5a8a")}"/>',
 'rondel_dagger': lambda g: f'<path d="M40 60L74 26L46 66Z" fill="{g(STEEL)}"/><circle cx="40" cy="64" r="8" fill="{g(BRASS)}"/><path d="M24 76L36 66L40 70L28 82Z" fill="{g(GRIP)}"/><circle cx="24" cy="80" r="7" fill="{g(BRASS)}"/>',
 'twin_stilettos': lambda g: ''.join(f'<g transform="{t}"><path d="M40 60L76 24L46 66Z" fill="{g(STEEL)}"/><rect x="32" y="58" width="18" height="5" fill="{g(BRASS)}" transform="rotate(-45 41 60)"/><path d="M24 76L38 62L42 66L28 80Z" fill="{g(GRIP)}"/></g>' for t in ('', 'translate(100 0) scale(-1 1)')),
 'knuckle_spikes': lambda g: f'<rect x="22" y="44" width="56" height="22" rx="10" fill="{g("#6a6c76")}"/>' + ''.join(f'<circle cx="{x}" cy="55" r="5" fill="{WALNUT}"/><path d="M{x-5} 44L{x} 28L{x+5} 44Z" fill="{g(STEEL)}"/>' for x in (32, 44, 56, 68)),
 'iron_maul': lambda g: _haft(g, WOOD, 16, 86, 60, 42, 7) + f'<rect x="52" y="12" width="26" height="40" rx="4" fill="{g("#6a6c76")}" transform="rotate(45 65 32)"/>',
 'shock_baton': lambda g: _haft(g, '#3a3634', 18, 82, 70, 30, 9) + f'<rect x="62" y="20" width="14" height="14" rx="3" fill="{g("#C77DFF")}" transform="rotate(45 69 27)"/><path d="M80 14L74 22H82L76 32" stroke="{g("#C77DFF")}" stroke-width="3" fill="none"/><path d="M18 82L30 70" stroke="{g(BRASS)}" stroke-width="10"/>',
 'veyra_ore_hammer': lambda g: _haft(g, '#5a4a3a', 16, 86, 60, 42, 7) + f'<path d="M48 22L64 8L84 28L70 44Z" fill="{g("#6a625c")}"/><rect x="66" y="22" width="8" height="5" fill="{g("#d8a050")}" transform="rotate(30 70 24)"/>',
 'quarterstaff': lambda g: _haft(g, WOOD, 12, 88, 88, 12, 8) + ''.join(f'<path d="M{a} {100 - a - 6}L{a + 6} {100 - a}" stroke="{g(BRASS)}" stroke-width="9"/>' for a in (20, 74)),
 'masons_mallet': lambda g: _haft(g, WOOD, 16, 86, 56, 46, 7) + f'<rect x="44" y="18" width="40" height="24" rx="3" fill="{g("#a89888")}" transform="rotate(45 64 30)"/>',
}

WEAPON.update({   # v1.1 loot: the seven Keepers' weapons and Ysgar's cleaver
 'cinder_brand': lambda g: _blade(g, (80, 14), (86, 20), '#3a3230', '#ff7a2e', 9) + f'<path d="M40 60L78 20" stroke="{g("#ff7a2e")}" stroke-width="2"/>',
 'rime_needle': lambda g: f'<path d="M36 64L86 14L42 70Z" fill="{g("#d8ecff")}"/><path d="M22 78L36 64L42 70L28 84Z" fill="{g("#5a6a7a")}"/><circle cx="34" cy="68" r="6" fill="{g("#96C4FF")}"/>',
 'linesman_hook_pike': lambda g: _haft(g, '#3a3634') + f'<path d="M66 36L90 10L72 42Z" fill="{g("#c87a3a")}"/><path d="M70 34C80 36 84 46 76 50" stroke="{g("#c87a3a")}" stroke-width="5" fill="none"/>' + ''.join(f'<path d="M{a} {100 - a}L{a + 4} {96 - a}" stroke="{g("#C77DFF")}" stroke-width="3"/>' for a in (30, 42, 54)),
 'mercy_oar_blade': lambda g: _haft(g, '#5a6a6a', 14, 88, 56, 46, 6) + f'<path d="M50 52L74 12C84 10 92 18 90 26L58 58Z" fill="{g("#7a9aa8")}"/>',
 'bell_clapper': lambda g: _haft(g, '#3a3634', 16, 86, 54, 48, 6) + f'<circle cx="64" cy="36" r="17" fill="{g("#a8885a")}"/><circle cx="64" cy="36" r="8" fill="{g("#3FE0B0")}"/>',
 'listener_staff': lambda g: _haft(g, '#4a3a5a', 12, 88, 80, 20, 6) + f'<circle cx="82" cy="18" r="9" fill="none" stroke="{g("#8E72C8")}" stroke-width="4"/><circle cx="82" cy="18" r="3" fill="{g("#2A1A4A")}"/>',
 'shadow_kings_blade': lambda g: _blade(g, (82, 14), (86, 18), '#2a2630', '#FFE296') + f'<path d="M38 66L80 18" stroke="{g("#4a3a5a")}" stroke-width="2"/>',
 'ysgar_cleaver': lambda g: _blade(g, (66, 18), (84, 34), '#1e1c1c', '#3a3634', 15) + f'<path d="M24 74L30 80M20 80L26 86" stroke="{g("#6a6660")}" stroke-width="3"/><path d="M60 30L64 34M70 38L74 42" stroke="{g("#5a5a5e")}" stroke-width="3"/>',
})

ITEMS_PATH = SKILLS_PATH = WHEEL_PATH = None
