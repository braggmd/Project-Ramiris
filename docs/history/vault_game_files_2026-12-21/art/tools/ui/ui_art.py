"""Ramiris Workshop UI art v1 (DRAFT, art thread, 2026-12-04).

Oriid's direction (design/shared/UI_dialogue_and_menu_direction_oriid_2026-12-02.md): floaty, part of the world, not a
computer interface, but readable. So menus are text on a feathered walnut haze with brass rules, no boxes; brass has three
hard light bands like everything in the Workshop look; amber marks the choice. Paper pages (smith, trader, work board,
skills) are a ledger sheet.

Writes, under <out>:
  textures/ui/workshop/<same name as Framer's or the wheel's file>.png  twins UiKit swaps in (same size, same 9-slice margins)
  textures/ui/workshop/hud_*.png, tell_*.png, ui_ledger_*.png       new HUD, tell and ledger pieces
  textures/ui/icons/icons_<sheet>.png + data/ui/icons.json          every item, skill, weave, power and Signal icon
Usage: python3 ui_art.py <game_repo> <out> [--sheet <preview.png>]
"""
import json, os, subprocess, sys, math
from PIL import Image
sys.path.insert(0, os.path.dirname(__file__))
import ui_icons as I

HERE = os.path.dirname(os.path.abspath(__file__))
WAL, HAZE = '#1a1512', '#14100d'
B_L, B_M, B_D = '#ecd08e', '#c8a050', '#7c6230'      # brass light / mid / dark
AMBER, CREAM, CRIMSON = '#f5d76e', '#ffe8b0', '#b0182c'

def svg(w, h, body, defs=''):
    return (f'<svg width="{w}" height="{h}" viewBox="0 0 {w} {h}" xmlns="http://www.w3.org/2000/svg"><defs>'
            f'<linearGradient id="bv" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="{B_L}"/><stop offset=".34" stop-color="{B_L}"/><stop offset=".34" stop-color="{B_M}"/>'
            f'<stop offset=".68" stop-color="{B_M}"/><stop offset=".68" stop-color="{B_D}"/><stop offset="1" stop-color="{B_D}"/></linearGradient>'
            f'<linearGradient id="av" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#fff0b8"/><stop offset=".34" stop-color="#fff0b8"/><stop offset=".34" stop-color="{AMBER}"/>'
            f'<stop offset=".68" stop-color="{AMBER}"/><stop offset=".68" stop-color="#c89a3a"/><stop offset="1" stop-color="#c89a3a"/></linearGradient>'
            f'<linearGradient id="fadeX" x1="0" y1="0" x2="1" y2="0"><stop offset="0" stop-color="#fff" stop-opacity="0"/><stop offset=".04" stop-color="#fff"/><stop offset=".96" stop-color="#fff"/><stop offset="1" stop-color="#fff" stop-opacity="0"/></linearGradient>'
            f'<filter id="fe" x="-20%" y="-20%" width="140%" height="140%"><feGaussianBlur stdDeviation="{max(3, min(w, h) * .09):.1f}"/></filter>'
            f'<filter id="fs" x="-50%" y="-50%" width="200%" height="200%"><feGaussianBlur stdDeviation="3"/></filter>{defs}</defs>{body}</svg>')

def haze(w, h, m, a):
    """the feathered walnut haze: soft inside the 9-slice margin m, flat in the middle"""
    return f'<rect x="{m * .55:.1f}" y="{m * .55:.1f}" width="{w - m * 1.1:.1f}" height="{h - m * 1.1:.1f}" rx="{m * .4:.1f}" fill="{HAZE}" opacity="{a}" filter="url(#fe)"/>'

def rule(x0, x1, y, t=4, fill='url(#bv)'):
    """a brass rule whose ends fade out within the corner (so 9-slice stretching never smears the fade)"""
    return f'<mask id="m{y}{x0}"><rect x="{x0}" y="{y - 2}" width="{x1 - x0}" height="{t + 4}" fill="url(#fadeX)"/></mask><rect x="{x0}" y="{y}" width="{x1 - x0}" height="{t}" fill="{fill}" mask="url(#m{y}{x0})"/>'

def diamond(cx, cy, r, fill='url(#bv)'):
    return f'<polygon points="{cx},{cy - r} {cx + r},{cy} {cx},{cy + r} {cx - r},{cy}" fill="{fill}"/>'

# ------------------------------------------------------------------ menu twins (Framer's sizes and margins)
def frames():
    J = {}
    J['ui_button_normal_464x96.png'] = svg(464, 96, haze(464, 96, 16, .3))
    J['ui_button_hover_464x96.png'] = svg(464, 96, haze(464, 96, 16, .78) + rule(4, 460, 10, 3) + rule(4, 460, 83, 3) + f'<rect x="16" y="20" width="432" height="56" fill="{AMBER}" opacity=".08"/>')
    J['ui_button_disabled_464x96.png'] = svg(464, 96, haze(464, 96, 16, .22))
    J['ui_tab_inactive_230x60.png'] = svg(230, 60, haze(230, 60, 10, .3))
    J['ui_tab_active_230x60.png'] = svg(230, 60, haze(230, 60, 10, .7) + rule(2, 228, 52, 5))
    J['ui_panel_1400x820.png'] = svg(1400, 820, haze(1400, 820, 28, .74) + rule(2, 1398, 12, 4) + rule(2, 1398, 804, 4))
    for k, a, extra in (('normal', .6, ''), ('selected', .85, 'sel'), ('empty', .3, 'dash'), ('checkpoint', .7, 'amber')):
        b = haze(1160, 200, 24, a)
        if extra == 'sel': b += rule(2, 1158, 8, 4) + rule(2, 1158, 188, 4) + diamond(14, 100, 9, 'url(#av)')
        elif extra == 'dash': b += f'<path d="M30 188H1130" stroke="{B_D}" stroke-width="2" stroke-dasharray="10 10" opacity=".7"/>'
        elif extra == 'amber': b += rule(2, 1158, 188, 3, 'url(#av)')
        else: b += rule(2, 1158, 188, 2)
        J[f'ui_saveslot_frame_{k}_1160x200.png'] = svg(1160, 200, b)
    J['ui_toggle_off_120x52.png'] = svg(120, 52, f'<rect x="6" y="12" width="108" height="28" rx="14" fill="url(#bv)"/><rect x="10" y="16" width="100" height="20" rx="10" fill="{WAL}"/>' + diamond(28, 26, 14, f'{B_D}') + diamond(28, 26, 9, '#3a3028'))
    J['ui_toggle_on_120x52.png'] = svg(120, 52, f'<rect x="6" y="12" width="108" height="28" rx="14" fill="url(#bv)"/><rect x="10" y="16" width="100" height="20" rx="10" fill="#3a2c14"/><rect x="14" y="20" width="76" height="12" rx="6" fill="url(#av)" opacity=".75"/>' + diamond(92, 26, 15) + diamond(92, 26, 8, 'url(#av)'))
    J['ui_slider_track_520x36.png'] = svg(520, 36, f'<rect x="4" y="12" width="512" height="12" rx="6" fill="url(#bv)"/><rect x="7" y="15" width="506" height="6" rx="3" fill="{WAL}"/>')
    J['ui_slider_fill_layer_520x36.png'] = svg(520, 36, f'<rect x="7" y="14" width="506" height="8" rx="4" fill="url(#av)"/>')
    J['ui_slider_knob_44.png'] = svg(44, 44, diamond(22, 22, 20) + diamond(22, 22, 10, 'url(#av)'))
    chev = lambda x, d: f'<polygon points="{x},{26} {x + 16 * d},{12} {x + 16 * d},{40}" fill="url(#bv)"/>'
    J['ui_selector_arrows_360x52.png'] = svg(360, 52, haze(360, 52, 12, .5) + chev(8, 1) + chev(352, -1))
    J['ui_toast_saving_560x96.png'] = svg(560, 96, haze(560, 96, 16, .75) + rule(4, 556, 82, 3))
    J['ui_toast_checkpoint_reached_560x96.png'] = svg(560, 96, haze(560, 96, 16, .75) + rule(4, 556, 82, 3, 'url(#av)') + diamond(30, 48, 10, 'url(#av)'))
    J['ui_toast_saving_layer_spinner_72.png'] = svg(72, 72, f'<circle cx="36" cy="36" r="26" stroke="{B_D}" stroke-width="6" fill="none" opacity=".5"/><path d="M36 10A26 26 0 0 1 62 36" stroke="url(#av)" stroke-width="7" fill="none" stroke-linecap="round"/>' + diamond(36, 36, 6))
    # ledger paper (UiKit.Ledger): parchment in three soft bands, a brass head rule, deckled edge
    deck = ''.join(f'<circle cx="{x}" cy="{y}" r="{r}" fill="#E9DFC8"/>' for x, y, r in ((40, 30, 9), (300, 27, 7), (620, 31, 8), (830, 520, 9), (420, 523, 7), (120, 519, 8)))
    J['ui_ledger_paper_860x540.png'] = svg(860, 540, f'<linearGradient id="pp" x1="0" y1="0" x2=".3" y2="1"><stop offset="0" stop-color="#EFE6D1"/><stop offset=".4" stop-color="#EFE6D1"/><stop offset=".4" stop-color="#E9DFC8"/><stop offset=".78" stop-color="#E9DFC8"/><stop offset=".78" stop-color="#E2D7BC"/><stop offset="1" stop-color="#E2D7BC"/></linearGradient>'
                                           f'<rect x="14" y="20" width="832" height="506" rx="6" fill="#000" opacity=".45" filter="url(#fs)"/><rect x="8" y="10" width="844" height="514" rx="4" fill="url(#pp)"/>{deck}'
                                           f'<rect x="8" y="10" width="844" height="7" fill="url(#bv)"/>' + ''.join(diamond(x, 13, 7) for x in (18, 842)))
    return J

# ------------------------------------------------------------------ HUD, posture and tells
def hud():
    J = {}
    J['hud_bar_tube_400x28.png'] = svg(400, 28, f'<rect x="1" y="1" width="398" height="26" rx="7" fill="url(#bv)"/><rect x="4" y="4" width="392" height="20" rx="5" fill="{WAL}" opacity=".92"/>')
    J['hud_bar_sheen_400x28.png'] = svg(400, 28, '<rect x="4" y="4" width="392" height="6" rx="3" fill="#fff" opacity=".32"/><rect x="4" y="17" width="392" height="7" rx="3" fill="#000" opacity=".28"/>')
    # the overlay RemirisHud lays over each ProgressBar: brass rim and the light bands, see-through inside, so fill colours stay code's
    J['hud_bar_overlay_400x28.png'] = svg(400, 28, '<rect x="5" y="5" width="390" height="6" fill="#fff" opacity=".3"/><rect x="5" y="17" width="390" height="6" fill="#000" opacity=".26"/>'
                                          f'<rect x="2.5" y="2.5" width="395" height="23" rx="6" stroke="url(#bv)" stroke-width="5" fill="none"/>')
    J['hud_posture_back_256x32.png'] = svg(256, 32, f'<rect x="10" y="8" width="236" height="16" rx="3" fill="{WAL}" opacity=".85"/><rect x="10" y="6" width="236" height="3" fill="url(#bv)"/><rect x="10" y="23" width="236" height="3" fill="url(#bv)"/>'
                                              + diamond(10, 16, 9) + diamond(246, 16, 9) + f'<rect x="127" y="4" width="2" height="24" fill="{B_L}"/>')
    J['hud_posture_fill_256x16.png'] = svg(256, 16, '<rect x="0" y="0" width="256" height="16" fill="#ffffff"/><rect x="0" y="0" width="256" height="5" fill="#ffffff"/><rect x="0" y="11" width="256" height="5" fill="#b8b0a0"/>')
    ring = lambda r, w, c: f'<circle cx="128" cy="128" r="{r}" stroke="{c}" stroke-width="{w}" fill="none"/>'
    J['tell_ring_ordinary_256.png'] = svg(256, 256, ring(118, 8, '#1a1512') + ring(112, 5, '#ffffff') + ring(104, 10, AMBER) + ring(100, 3, '#fff0b8'))
    J['tell_ring_perilous_256.png'] = svg(256, 256, ring(118, 10, '#1a1512') + ring(111, 6, '#ffffff') + ring(100, 16, CRIMSON) + ring(100, 5, '#e03a4a') + ring(84, 4, '#ffffff') + ring(76, 10, CRIMSON))
    J['tell_mark_ordinary_64.png'] = svg(64, 64, f'<path d="M26 6H38L35 40H29Z" fill="#1a1512" transform="translate(1 2)"/><path d="M26 6H38L35 40H29Z" fill="url(#av)"/><circle cx="33" cy="52" r="6" fill="#1a1512"/><circle cx="32" cy="50" r="6" fill="url(#av)"/>')
    J['tell_mark_perilous_64.png'] = svg(64, 64, diamond(32, 32, 30, '#1a1512') + diamond(32, 32, 26, '#ffffff') + diamond(32, 32, 14, CRIMSON))
    # grade rims (smith gradeNames) and the relic rim, laid over an item icon by UiKit.IconRect(id, size, grade)
    for k, col in I.GRADES.items():
        extra = '' if k != 'relic' else ''.join(diamond(x, y, 7, col) for x, y in ((14, 14), (114, 14), (14, 114), (114, 114)))
        J[f'icon_rim_{k}_128.png'] = svg(128, 128, f'<rect x="5" y="5" width="118" height="118" rx="18" stroke="{col}" stroke-width="7" fill="none"/>'
                                         f'<rect x="5" y="5" width="118" height="118" rx="18" stroke="#ffffff" stroke-width="2" fill="none" opacity=".35"/>' + extra)
    return J

def wheel():
    """twins of the power wheel's three layers (600 px) and its seven medallion icons"""
    J = {}; c = 300
    order = ['Kinetic', 'Thermal', 'Luminous', 'Electrostatic', 'Resonant', 'Gravitational', 'Aqua']
    ang = lambda i: math.pi + (i + 1) * math.tau / 7      # PolarityPicker.SlotAngle; dir = (sin a, -cos a)
    pt = lambda a, r: (c + r * math.sin(a), c - r * math.cos(a))
    spokes = ''.join(f'<path d="M{pt(ang(i) + math.pi / 7, 150)[0]:.1f} {pt(ang(i) + math.pi / 7, 150)[1]:.1f}L{pt(ang(i) + math.pi / 7, 292)[0]:.1f} {pt(ang(i) + math.pi / 7, 292)[1]:.1f}" stroke="url(#bv)" stroke-width="3" opacity=".7"/>' for i in range(7))
    J['hud_wheel7p2_layer_base_600.png'] = svg(600, 600, f'<circle cx="300" cy="300" r="296" fill="{HAZE}" opacity=".72"/><circle cx="300" cy="300" r="292" stroke="url(#bv)" stroke-width="6" fill="none"/>'
                                                         f'<circle cx="300" cy="300" r="150" stroke="url(#bv)" stroke-width="4" fill="none"/><circle cx="300" cy="300" r="146" fill="{WAL}" opacity=".6"/>{spokes}' + diamond(300, 300, 14))
    seg = ''
    for i, p in enumerate(order):
        a0, a1 = ang(i) - math.pi / 7 + .03, ang(i) + math.pi / 7 - .03
        (x0, y0), (x1, y1) = pt(a0, 282), pt(a1, 282)
        seg += f'<path d="M{x0:.1f} {y0:.1f}A282 282 0 0 1 {x1:.1f} {y1:.1f}" stroke="{I.POWER[p]}" stroke-width="10" fill="none" stroke-linecap="round"/>'
    J['hud_wheel7p2_layer_rim_tint_per_power_600.png'] = svg(600, 600, seg)
    a0, a1 = math.pi - math.pi / 7, math.pi + math.pi / 7
    (x0, y0), (x1, y1), (x2, y2), (x3, y3) = pt(a0, 156), pt(a0, 288), pt(a1, 288), pt(a1, 156)
    J['hud_wheel7p2_layer_select_wedge_aqua_bottom_600.png'] = svg(600, 600, f'<path d="M{x0:.1f} {y0:.1f}L{x1:.1f} {y1:.1f}A288 288 0 0 1 {x2:.1f} {y2:.1f}L{x3:.1f} {y3:.1f}A156 156 0 0 0 {x0:.1f} {y0:.1f}Z" fill="{AMBER}" opacity=".55"/>'
                                                                       f'<path d="M{x1:.1f} {y1:.1f}A288 288 0 0 1 {x2:.1f} {y2:.1f}" stroke="url(#av)" stroke-width="8" fill="none"/>')
    for p, name in I.POWER_NAME.items():
        g = I.Pal(); body = I.PGLYPH[p](g)
        J[f'hud_item_icon_{name.lower()}_futhark_128.png'] = f'<svg width="128" height="128" viewBox="0 0 100 100" xmlns="http://www.w3.org/2000/svg"><defs>{"".join(g.defs)}</defs>{body}</svg>'
    return J

# ------------------------------------------------------------------ build
SIZES = {}
def jobs_of(J, sub):
    out = []
    for name, s in J.items():
        w = int(s.split('width="')[1].split('"')[0]); h = int(s.split('height="')[1].split('"')[0])
        out.append(dict(file=f'{sub}/{name}', w=w, h=h, svg=s))
    return out

def render(jobs, out):
    os.makedirs(out, exist_ok=True); jp = os.path.join(out, '_jobs.json'); json.dump(jobs, open(jp, 'w'))
    subprocess.run(['node', os.path.join(HERE, 'svg_render.js'), jp, out], check=True); os.remove(jp)

def icons(game, out, cell=128):
    I.ITEMS_PATH = f'{game}/data/items/items.json'; I.EXTRA_ITEMS = os.environ.get('RAMIRIS_LOOT_ITEMS', '/mnt/project-files/v9-quests/loot/loot_items.json') if os.path.exists(os.environ.get('RAMIRIS_LOOT_ITEMS', '/mnt/project-files/v9-quests/loot/loot_items.json')) else None; I.SKILLS_PATH = f'{game}/data/text/skills.json'; I.WHEEL_PATH = f'{game}/data/text/coop_wheel.json'
    es = I.build(); tmp = os.path.join(out, '_icons')
    render([dict(file=e['id'].replace(':', '/') + '.png', w=cell, h=cell, svg=I.svg_of(e, cell)) for e in es], tmp)
    sheets = {'items': [e for e in es if e['kind'] == 'item'], 'skills': [e for e in es if e['kind'] == 'skill'],
              'marks': [e for e in es if e['kind'] in ('power', 'weave', 'signal')]}
    index = {'about': 'Ramiris icons v1 (DRAFT, art thread): id -> sheet and cell. Built by vault Claude/art/tools/ui/ui_art.py.', 'cell': cell, 'sheets': {}, 'icons': {}}
    for name, lst in sheets.items():
        cols = math.ceil(math.sqrt(len(lst))); rows = math.ceil(len(lst) / cols)
        im = Image.new('RGBA', (cols * cell, rows * cell), (0, 0, 0, 0))
        for i, e in enumerate(lst):
            im.paste(Image.open(os.path.join(tmp, e['id'].replace(':', '/') + '.png')), ((i % cols) * cell, (i // cols) * cell))
            index['icons'][e['id']] = [name, i % cols, i // cols]
        p = f'{out}/textures/ui/icons/icons_{name}.png'; os.makedirs(os.path.dirname(p), exist_ok=True); im.save(p, optimize=True)
        index['sheets'][name] = f'res://textures/ui/icons/icons_{name}.png'
    os.makedirs(f'{out}/data/ui', exist_ok=True); json.dump(index, open(f'{out}/data/ui/icons.json', 'w'), indent=0)
    subprocess.run(['rm', '-rf', tmp]); return es

def sheet(out, path):
    """one preview page: menu pieces on a dusk backdrop, HUD and tells, then every icon"""
    from PIL import ImageDraw
    W = 2000; im = Image.new('RGB', (W, 2600), (58, 48, 44)); d = ImageDraw.Draw(im)
    for y in range(900): d.line([(0, y), (W, y)], fill=(int(40 + 60 * y / 900), int(34 + 30 * y / 900), int(48 + 10 * y / 900)))
    ws = f'{out}/textures/ui/workshop/'
    def put(n, x, y, s=1.0):
        t = Image.open(ws + n); t = t.resize((int(t.width * s), int(t.height * s))) if s != 1 else t; im.paste(t, (x, y), t)
    put('ui_panel_1400x820.png', 30, 30, .62)
    for i, n in enumerate(('normal', 'hover', 'normal', 'disabled')): put(f'ui_button_{n}_464x96.png', 260, 110 + i * 84, .9)
    put('ui_tab_active_230x60.png', 70, 50); put('ui_tab_inactive_230x60.png', 300, 50); put('ui_tab_inactive_230x60.png', 530, 50)
    put('ui_ledger_paper_860x540.png', 960, 30, .9)
    for i, n in enumerate(('selected', 'normal', 'empty', 'checkpoint')): put(f'ui_saveslot_frame_{n}_1160x200.png', 30 + (i % 2) * 980, 560 + (i // 2) * 130, .6)
    put('ui_toggle_on_120x52.png', 60, 840); put('ui_toggle_off_120x52.png', 200, 840); put('ui_slider_track_520x36.png', 340, 848); put('ui_slider_fill_layer_520x36.png', 340, 848)
    put('ui_slider_knob_44.png', 640, 844); put('ui_selector_arrows_360x52.png', 900, 840); put('ui_toast_checkpoint_reached_560x96.png', 1300, 820, .9)
    put('hud_wheel7p2_layer_base_600.png', 40, 920, .75); put('hud_wheel7p2_layer_rim_tint_per_power_600.png', 40, 920, .75); put('hud_wheel7p2_layer_select_wedge_aqua_bottom_600.png', 40, 920, .75)
    for i, p in enumerate(['hoarfrost', 'pyre', 'dawnlight', 'volt', 'thrum', 'draw', 'aqua']):
        a = math.pi + (i + 1) * math.tau / 7; put(f'hud_item_icon_{p}_futhark_128.png', int(265 + 168 * math.sin(a) - 32), int(1145 - 168 * math.cos(a) - 32), .5)
    for i, (n, f) in enumerate((('Health', (217, 51, 51)), ('Stamina', (77, 204, 77)), ('Ramiris', (77, 153, 255)))):
        y = 960 + i * 50; d.rounded_rectangle([540, y + 4, 540 + 300 - i * 60, y + 24], 4, fill=f); put('hud_bar_tube_400x28.png', 536, y); d.rounded_rectangle([540, y + 4, 540 + 300 - i * 60, y + 24], 4, fill=f); put('hud_bar_sheen_400x28.png', 536, y)
    put('hud_posture_back_256x32.png', 560, 1130); fill = Image.open(ws + 'hud_posture_fill_256x16.png').resize((150, 16)).convert('RGBA'); tint = Image.new('RGBA', fill.size, (255, 200, 90, 255)); from PIL import ImageChops
    im.paste(ImageChops.multiply(fill, tint), (613, 1138))
    put('tell_ring_ordinary_256.png', 960, 950); put('tell_ring_perilous_256.png', 1240, 950); put('tell_mark_ordinary_64.png', 1056, 1046); put('tell_mark_perilous_64.png', 1336, 1046)
    idx = json.load(open(f'{out}/data/ui/icons.json')); y0 = 1380; x = 30; y = y0; s = 72
    sh = {k: Image.open(f'{out}/textures/ui/icons/icons_{k}.png') for k in idx['sheets']}
    for iid, (k, cx, cy) in idx['icons'].items():
        t = sh[k].crop((cx * 128, cy * 128, cx * 128 + 128, cy * 128 + 128)).resize((s, s)); im.paste(t, (x, y), t); x += s + 4
        if x > W - s - 30: x = 30; y += s + 4
    im = im.crop((0, 0, W, y + s + 30)); im.save(path, quality=88)

if __name__ == '__main__':
    game, out = sys.argv[1], sys.argv[2]
    render(jobs_of(frames(), 'textures/ui/workshop') + jobs_of(hud(), 'textures/ui/workshop') + jobs_of(wheel(), 'textures/ui/workshop'), out)
    es = icons(game, out)
    print('icons', len(es))
    if '--sheet' in sys.argv: sheet(out, sys.argv[sys.argv.index('--sheet') + 1])
