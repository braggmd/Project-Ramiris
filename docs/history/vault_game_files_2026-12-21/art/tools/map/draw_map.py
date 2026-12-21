#!/usr/bin/env python3
"""Ramiris world map sheet v1 (DRAFT, art thread 2026-12-04): a hand-drawn, ink-and-wash map for the in-game map screen.
Inputs (game repo): data/world/map.json (regions, places) and data/levels/world_blockout.json (water, roads, hills, woods, fields).
Outputs (out dir):
  map_sheet_2048.png   the base sheet, square, map metres -HALF..HALF on both axes (x east = right, z south = down)
  map_sheet_labels_2048.png  the same with region names in ink (for review; the game draws its own labels)
  map_fog_1024.png     tileable fog paper for unexplored land (opaque, the game masks it)
  icons/*.png          128 px icons with alpha: waystone, labyrinth, settlement, raider_camp, quest_pin, player_arrow
Rules: drawn, not scanned (ink lines wobble, washes bleed); no compass words; the marked frame is +-4000 m with the SE corner
cut along x + z = 5650 (the Warren gap stays unmarked); nothing is drawn past the frame but bare paper.
Usage: python3 draw_map.py <game_repo> <out_dir> [px]"""
import sys, os, json, math, random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont, ImageChops

HALF = 4600.0          # 4000 marked * 1.15 (MapPage)
MARK = 4000.0
CUT = 5650.0           # SE diagonal edge x + z
INK = (58, 40, 26)
INK_L = (98, 74, 52)
PAPER = (226, 208, 170)

def load(repo):
    m = json.load(open(f'{repo}/data/world/map.json'))
    g = json.load(open(f'{repo}/data/levels/world_blockout.json'))['region']
    return m, g

class Sheet:
    def __init__(self, px, seed=7):
        self.px = px; self.s = px / (2 * HALF); self.rng = random.Random(seed)
    def P(self, x, z): return ((x + HALF) * self.s, (z + HALF) * self.s)
    def M(self, m): return m * self.s
    def inside(self, x, z, pad=0): return abs(x) <= MARK - pad and abs(z) <= MARK - pad and x + z <= CUT - pad

def paper(px, seed, base=PAPER, rough=1.0):
    rng = np.random.default_rng(seed)
    img = np.zeros((px, px, 3), np.float32) + np.array(base, np.float32)
    for sc, amp in ((px // 4, 10), (px // 16, 7), (px // 64, 4), (2, 3)):
        n = rng.normal(0, 1, (max(2, px // sc), max(2, px // sc))).astype(np.float32)
        n = np.array(Image.fromarray(((n - n.min()) / (np.ptp(n) + 1e-6) * 255).astype(np.uint8)).resize((px, px), Image.BICUBIC), np.float32) / 255 - .5
        img += n[..., None] * amp * rough * np.array([1.0, .95, .85])
    # tea stains and a darker rim
    yy, xx = np.mgrid[0:px, 0:px] / px
    rim = np.clip(((xx - .5) ** 2 + (yy - .5) ** 2) ** .5 * 2 - .55, 0, 1)
    img -= rim[..., None] * 38 * np.array([1, 1.1, 1.4])
    for _ in range(5):
        cx, cy, r = rng.random(), rng.random(), .05 + rng.random() * .12
        d = ((xx - cx) ** 2 + (yy - cy) ** 2) ** .5 / r
        ring = np.exp(-((d - 1) ** 2) * 60) * 10 + np.clip(1 - d, 0, 1) * 4
        img -= ring[..., None] * np.array([.6, .8, 1.2])
    return Image.fromarray(np.clip(img, 0, 255).astype(np.uint8))

def wobble(pts, amp, rng, step=None):
    """densify and jitter a polyline so it reads hand-drawn"""
    out = []
    for i in range(len(pts) - 1):
        (x0, y0), (x1, y1) = pts[i], pts[i + 1]; L = math.hypot(x1 - x0, y1 - y0); n = max(2, int(L / (step or 6)))
        for k in range(n):
            t = k / n; out.append((x0 + (x1 - x0) * t + rng.uniform(-amp, amp), y0 + (y1 - y0) * t + rng.uniform(-amp, amp)))
    out.append(pts[-1]); return out

def smooth(pts, it=2):
    for _ in range(it):
        q = [pts[0]]
        for i in range(len(pts) - 1):
            (x0, y0), (x1, y1) = pts[i], pts[i + 1]; q += [(.75 * x0 + .25 * x1, .75 * y0 + .25 * y1), (.25 * x0 + .75 * x1, .25 * y0 + .75 * y1)]
        q.append(pts[-1]); pts = q
    return pts

def ellipse_pts(cx, cy, rx, ry, rng, n=64, j=.04):
    ph = rng.random() * 6.28
    return [(cx + math.cos(a) * rx * (1 + j * math.sin(3 * a + ph) + rng.uniform(-j, j) * .4), cy + math.sin(a) * ry * (1 + j * math.cos(2 * a + ph) + rng.uniform(-j, j) * .4)) for a in np.linspace(0, 2 * math.pi, n)]

def wash(base, mask, color, alpha, blur, rng=None, edge=True):
    """watercolour: a blurred tint with a darker drying edge"""
    m = mask.filter(ImageFilter.GaussianBlur(blur))
    a = np.array(m, np.float32) / 255
    if edge:
        e = np.array(mask.filter(ImageFilter.FIND_EDGES).filter(ImageFilter.GaussianBlur(blur * .6)), np.float32) / 255
        a = np.clip(a * .85 + e * .9, 0, 1)
    b = np.array(base, np.float32); c = np.array(color, np.float32)
    # multiply-ish tint
    tint = b * (c / 255) * 1.05
    out = b * (1 - a[..., None] * alpha) + tint * (a[..., None] * alpha)
    return Image.fromarray(np.clip(out, 0, 255).astype(np.uint8))

def draw_map(repo, out, px=2048, labels=False):
    m, g = load(repo); S = Sheet(px); rng = S.rng
    img = paper(px, 3)
    W = px
    def mask(): return Image.new('L', (W, W), 0)
    # ---------------------------------------------------------- washes (under the ink)
    sea = mask(); sd = ImageDraw.Draw(sea)
    seaw = [w for w in g['water'] if w.get('kind') == 'sea'][0]
    cx, cz = S.P(*seaw['at']); r = S.M(seaw['r'])
    SEA_PTS = ellipse_pts(cx, cz, r, r, rng, 220, .03); sd.polygon(SEA_PTS, fill=255)
    frame = mask(); fd = ImageDraw.Draw(frame)
    fpoly = [S.P(-MARK, -MARK), S.P(MARK, -MARK), S.P(MARK, CUT - MARK), S.P(CUT - MARK, MARK), S.P(-MARK, MARK)]
    fd.polygon(fpoly, fill=255)
    sea = ImageChops.multiply(sea, frame)
    img = wash(img, sea, (96, 150, 196), .6, 6)
    lakes = mask(); ld = ImageDraw.Draw(lakes)
    for w in g['water']:
        if w.get('kind') in ('sea', 'river'): continue
        x, z = S.P(*w['at'])
        rx, rz = (S.M(w['rx']), S.M(w['rz'])) if 'rx' in w else (S.M(w['r']), S.M(w['r']))
        ld.polygon(ellipse_pts(x, z, rx, rz, rng, 48, .06), fill=255)
    img = wash(img, lakes, (96, 150, 196), .62, 3)
    # climate washes per region (soft)
    tints = dict(IceRange=(236, 240, 246), Crowns=(150, 160, 110), NorthLakes=(140, 160, 120), Reach=(205, 190, 120), Canopy=(110, 140, 95),
                 AzureCoast=(230, 205, 150), Heartland=(175, 180, 120), Frostshatter=(230, 228, 240))
    for reg in m['regions']:
        if reg['offMap'] or reg['id'] == 'lucendra': continue
        mk = mask(); d = ImageDraw.Draw(mk); x, z = S.P(*reg['at']); rr = S.M(reg['radius'])
        d.polygon(ellipse_pts(x, z, rr * 1.05, rr * .95, rng, 40, .12), fill=255)
        mk = ImageChops.multiply(mk, frame); mk = ImageChops.subtract(mk, sea)
        img = wash(img, mk, tints.get(reg['climate'], (180, 170, 130)), .38 if reg['climate'] != 'IceRange' else .55, 18)
    # fields: the Reach and the farm belts get stripes of crop washes
    for gr in g.get('grass', []):
        x0, z0, x1, z1 = gr['rect']; mk = mask(); d = ImageDraw.Draw(mk)
        a, b = S.P(min(x0, x1), min(z0, z1)); c, e = S.P(max(x0, x1), max(z0, z1))
        d.rectangle([a, b, c, e], fill=110)
        img = wash(img, mk, (200, 180, 100) if gr['id'] != 'beach' else (235, 215, 165), .4, 12, edge=False)
    ink = ImageDraw.Draw(img)
    def line(pts, w=2, col=INK, amp=.8):
        ink.line(wobble(pts, amp, rng, 5), fill=col, width=w, joint='curve')
    # ---------------------------------------------------------- coast: shore line and ripple lines out to sea
    shore = SEA_PTS
    shore = [p for p in shore if frame.getpixel((int(min(W - 1, max(0, p[0]))), int(min(W - 1, max(0, p[1]))))) > 0]
    for k, off in enumerate((0, 6, 13, 22)):
        rr = r - S.M(off * 12)
        pts = [(cx + (x - cx) * rr / r, cz + (y - cz) * rr / r) for x, y in shore]
        segs, cur = [], []
        for p in pts:
            if frame.getpixel((int(min(W - 1, max(0, p[0]))), int(min(W - 1, max(0, p[1]))))) > 0 and (k == 0 or rng.random() > .06): cur.append(p)
            elif cur: segs.append(cur); cur = []
        if cur: segs.append(cur)
        for sgm in segs:
            if len(sgm) > 2: line(sgm, 2 if k == 0 else 1, INK if k == 0 else INK_L, .6)
    # little wave marks on the open sea
    for _ in range(90):
        x = rng.uniform(-MARK, MARK); z = rng.uniform(2300, MARK)
        X, Z = S.P(x, z)
        if sea.getpixel((int(X), int(Z))) < 200: continue
        w = S.M(rng.uniform(50, 90)); ink.arc([X - w, Z - w * .4, X, Z + w * .4], 200, 340, fill=INK_L, width=1); ink.arc([X, Z - w * .4, X + w, Z + w * .4], 200, 340, fill=INK_L, width=1)
    # ---------------------------------------------------------- lakes and ponds: ink rim and one inner ripple
    for w in g['water']:
        if w.get('kind') in ('sea', 'river'): continue
        x, z = S.P(*w['at']); rx, rz = (S.M(w['rx']), S.M(w['rz'])) if 'rx' in w else (S.M(w['r']), S.M(w['r']))
        line(ellipse_pts(x, z, rx, rz, rng, 64, .04), 2)
        if rx > 20: line(ellipse_pts(x, z, rx * .8, rz * .8, rng, 48, .05)[:30], 1, INK_L)
    # rivers: two banks that widen toward the sea
    for w in g['water']:
        if w.get('kind') != 'river': continue
        pts = smooth([S.P(*p) for p in w['points']], 3); wd = S.M(w['width']) * 1.6
        for side in (-1, 1):
            bank = []
            for i, (x, y) in enumerate(pts):
                a = pts[min(i + 1, len(pts) - 1)]; b = pts[max(i - 1, 0)]; dx, dy = a[0] - b[0], a[1] - b[1]; L = math.hypot(dx, dy) or 1
                k = 1 + 1.2 * i / len(pts) if w['id'] == 'river' else 1
                bank.append((x - dy / L * wd * .5 * k * side, y + dx / L * wd * .5 * k * side))
            line(bank, 2)
        mk = mask(); ImageDraw.Draw(mk).line(pts, fill=255, width=int(max(3, wd))); img2 = wash(img, mk, (96, 150, 196), .6, 1.5, edge=False); img.paste(img2); ink = ImageDraw.Draw(img)
    # ---------------------------------------------------------- mountains: inked peaks with hatched shade (west side lit)
    def peak(x, z, r, h, snow):
        X, Z = S.P(x, z); w = S.M(r) * 1.15; H = S.M(h) * .55 + w * .5
        top = (X + rng.uniform(-w * .1, w * .1), Z - H)
        left, right = (X - w, Z + w * .15), (X + w, Z + w * .15)
        ink.polygon([left, top, right], fill=(222, 206, 172) if not snow else (238, 236, 232))
        # shaded east flank hatching
        for t in np.linspace(.1, .95, int(6 + w / 3)):
            a = (top[0] + (right[0] - top[0]) * t, top[1] + (right[1] - top[1]) * t)
            b = (a[0] - w * .18 * (1 - t * .4), a[1] + w * .3)
            ink.line([a, b], fill=INK_L, width=1)
        line([left, top, right], 2, INK, .6)
        if snow:
            sl = .32; c1 = (top[0] + (left[0] - top[0]) * sl, top[1] + (left[1] - top[1]) * sl); c2 = (top[0] + (right[0] - top[0]) * sl, top[1] + (right[1] - top[1]) * sl)
            zz = [c1, ((c1[0] + top[0]) / 2, c1[1] + 2), (top[0], c1[1] - 1), ((c2[0] + top[0]) / 2, c2[1] + 3), c2]
            line(zz, 1, INK_L, .3)
    hills = sorted(g['hills'], key=lambda h: h['at'][1])
    for h in hills:
        if not S.inside(h['at'][0], h['at'][1]): continue
        peak(h['at'][0], h['at'][1], h.get('r', 200), h.get('h', 150), bool(h.get('snow')))
        # foothills: a couple of small peaks round the big ones in the west range
        if h.get('snow'):
            for _ in range(2):
                a = rng.random() * 6.28; d = h['r'] * rng.uniform(.9, 1.4)
                peak(h['at'][0] + math.cos(a) * d, h['at'][1] + math.sin(a) * d * .6 + 60, h['r'] * .45, h['h'] * .3, False)
    # ---------------------------------------------------------- woods: little tufted trees, kept off water, roads and the city
    roads = [[S.P(*p) for p in r['points']] for r in g['roads']]
    def near_road(X, Z, d):
        for rd in roads:
            for (x0, y0), (x1, y1) in zip(rd, rd[1:]):
                vx, vy = x1 - x0, y1 - y0; L2 = vx * vx + vy * vy or 1; t = max(0, min(1, ((X - x0) * vx + (Z - y0) * vy) / L2))
                if (X - x0 - vx * t) ** 2 + (Z - y0 - vy * t) ** 2 < d * d: return True
        return False
    trees = []
    for wd in g['woods']:
        n = int(wd['count'] / 9); x0, z0 = wd['at']; R = wd['r']
        for _ in range(n):
            a = rng.random() * 6.28; d = math.sqrt(rng.random()) * R; x, z = x0 + math.cos(a) * d, z0 + math.sin(a) * d
            if not S.inside(x, z, 60) or math.hypot(x, z) < 650: continue
            X, Z = S.P(x, z)
            if lakes.getpixel((int(X), int(Z))) or sea.getpixel((int(X), int(Z))) or near_road(X, Z, 6): continue
            trees.append((Z, X, wd['id']))
    for Z, X, wid in sorted(trees):
        conifer = wid in ('north_woods', 'crowns')
        s = rng.uniform(4.5, 7)
        if conifer:
            ink.polygon([(X - s * .6, Z + s * .5), (X, Z - s * 1.2), (X + s * .6, Z + s * .5)], fill=(120, 132, 92), outline=INK)
        else:
            ink.ellipse([X - s * .7, Z - s * .9, X + s * .7, Z + s * .3], fill=(128, 144, 96) if wid not in ('veil', 'elder_canopy') else (96, 120, 84), outline=INK)
            ink.line([(X, Z + s * .3), (X, Z + s * .7)], fill=INK, width=1)
    # ---------------------------------------------------------- fields: furrow strokes in the farm belts
    for gr in g.get('grass', []):
        if gr['id'] == 'beach': continue
        x0, z0, x1, z1 = gr['rect']
        for _ in range(int(abs(x1 - x0) * abs(z1 - z0) / 160000)):
            x, z = rng.uniform(min(x0, x1), max(x0, x1)), rng.uniform(min(z0, z1), max(z0, z1))
            if not S.inside(x, z, 80) or math.hypot(x, z) < 650: continue
            X, Z = S.P(x, z)
            if lakes.getpixel((int(X), int(Z))) or near_road(X, Z, 8): continue
            ang = rng.choice((0, .5, -.4)); L = rng.uniform(10, 18)
            for k in range(4):
                ink.line([(X + k * 2.6 * math.sin(ang), Z + k * 2.6), (X + L * math.cos(ang) + k * 2.6 * math.sin(ang), Z - L * math.sin(ang) + k * 2.6)], fill=INK_L, width=1)
    # ---------------------------------------------------------- roads: a fine double line, tracks dashed
    for r in g['roads']:
        pts = smooth([S.P(*p) for p in r['points']], 2)
        if r['width'] >= 10:
            for off in (-1.6, 1.6):
                q = []
                for i, (x, y) in enumerate(pts):
                    a = pts[min(i + 1, len(pts) - 1)]; b = pts[max(i - 1, 0)]; dx, dy = a[0] - b[0], a[1] - b[1]; L = math.hypot(dx, dy) or 1
                    q.append((x - dy / L * off, y + dx / L * off))
                line(q, 1, INK, .4)
        else:
            dense = wobble(pts, .4, rng, 3)
            for i in range(0, len(dense) - 3, 5): ink.line(dense[i:i + 3], fill=INK, width=1)
    # ---------------------------------------------------------- Lucendra: ring wall, districts, the river through it
    cx0, cz0 = S.P(0, 0); R = S.M(550)
    ink.ellipse([cx0 - R, cz0 - R, cx0 + R, cz0 + R], fill=(214, 194, 156))
    for k in range(int(R * 2.4)):
        X, Z = cx0 + rng.uniform(-R, R), cz0 + rng.uniform(-R, R)
        if math.hypot(X - cx0, Z - cz0) > R * .9 or math.hypot(X - cx0, Z - cz0) < R * .2: continue
        s = rng.uniform(1.5, 3.5); ink.rectangle([X - s, Z - s * .7, X + s, Z + s * .7], fill=(176, 140, 104), outline=INK_L)
    line(ellipse_pts(cx0, cz0, R, R, rng, 72, .01), 3)
    for k in range(24):
        a = k / 24 * 6.28; X, Z = cx0 + math.cos(a) * R, cz0 + math.sin(a) * R; ink.rectangle([X - 2.5, Z - 2.5, X + 2.5, Z + 2.5], fill=(214, 194, 156), outline=INK)
    ink.ellipse([cx0 - R * .2, cz0 - R * .2, cx0 + R * .2, cz0 + R * .2], outline=INK, width=2)   # the Lumen Ring
    ink.ellipse([cx0 - 4, cz0 - 4, cx0 + 4, cz0 + 4], fill=(236, 214, 140), outline=INK)
    # the Citadel hill to the west
    X, Z = S.P(-222, -60); ink.polygon([(X - 10, Z + 6), (X, Z - 9), (X + 10, Z + 6)], fill=(200, 196, 184), outline=INK)
    # Old Castle on its plateau and the ring tower in the pond
    X, Z = S.P(-800, -100); ink.rectangle([X - 9, Z - 7, X + 9, Z + 5], fill=(196, 186, 166), outline=INK, width=2)
    for dx in (-9, 9): ink.rectangle([X + dx - 3, Z - 11, X + dx + 3, Z + 5], fill=(196, 186, 166), outline=INK)
    X, Z = S.P(-800, 90); ink.ellipse([X - 4, Z - 4, X + 4, Z + 4], outline=INK, width=2)
    # the dam
    X, Z = S.P(50, -925); ink.line([(X - 12, Z), (X + 12, Z)], fill=INK, width=3)
    # ---------------------------------------------------------- the frame: double rule, cut SE corner, bare paper beyond
    out_mask = Image.eval(frame, lambda v: 255 - v).filter(ImageFilter.GaussianBlur(2))
    bare = paper(px, 11, (222, 204, 166), .8)
    img = Image.composite(bare, img, out_mask)
    ink = ImageDraw.Draw(img)
    for off, wdt in ((0, 3), (10, 1)):
        q = [S.P(-MARK + off / S.s, -MARK + off / S.s), S.P(MARK - off / S.s, -MARK + off / S.s), S.P(MARK - off / S.s, CUT - MARK - off / S.s * 1.4),
             S.P(CUT - MARK - off / S.s * 1.4, MARK - off / S.s), S.P(-MARK + off / S.s, MARK - off / S.s), S.P(-MARK + off / S.s, -MARK + off / S.s)]
        line(q, wdt, INK, .5)
    # a small seven-pointed rose in the north-west corner (no letters)
    X, Z = S.P(-MARK + 330, -MARK + 330); rr = S.M(200)
    for k in range(7):
        a = -math.pi / 2 + k * 2 * math.pi / 7; L = rr if k == 0 else rr * .6
        tip = (X + math.cos(a) * L, Z + math.sin(a) * L); l = (X + math.cos(a - .35) * rr * .18, Z + math.sin(a - .35) * rr * .18); r_ = (X + math.cos(a + .35) * rr * .18, Z + math.sin(a + .35) * rr * .18)
        ink.polygon([l, tip, r_, (X, Z)], fill=INK if k == 0 else (200, 180, 140), outline=INK)
    ink.ellipse([X - rr * .12, Z - rr * .12, X + rr * .12, Z + rr * .12], fill=PAPER, outline=INK)
    os.makedirs(out, exist_ok=True)
    img.save(f'{out}/map_sheet_{px}.png')
    if labels:
        lab = img.copy(); d = ImageDraw.Draw(lab)
        f = ImageFont.truetype('/usr/share/fonts/truetype/liberation/LiberationSerif-Italic.ttf', max(12, px // 70))
        for reg in m['regions']:
            if reg['offMap']: continue
            X, Z = S.P(*reg['at']); t = reg['name']; tw = d.textlength(t, font=f)
            d.text((X - tw / 2, Z + S.M(reg['radius']) * .55), t, fill=INK, font=f)
        lab.save(f'{out}/map_sheet_labels_{px}.png')
    return img

def fog(out, px=1024):
    """tileable fog paper: darker parchment with soft cloud blotches and faint hatching, wraps on both axes"""
    rng = np.random.default_rng(21)
    def tile_noise(cells):
        n = rng.normal(0, 1, (cells, cells)).astype(np.float32)
        n = np.tile(n, (3, 3))
        im = Image.fromarray(((n - n.min()) / (np.ptp(n) + 1e-6) * 255).astype(np.uint8)).resize((px * 3, px * 3), Image.BICUBIC)
        return np.array(im, np.float32)[px:2 * px, px:2 * px] / 255 - .5
    base = np.zeros((px, px, 3), np.float32) + np.array([176, 160, 130], np.float32)
    for cells, amp in ((4, 34), (9, 18), (24, 8), (128, 5)):
        base += tile_noise(cells)[..., None] * amp * np.array([1, .96, .9])
    img = Image.fromarray(np.clip(base, 0, 255).astype(np.uint8)); d = ImageDraw.Draw(img); r = random.Random(5)
    for _ in range(900):   # faint diagonal hatching, wrapped
        x, y = r.uniform(0, px), r.uniform(0, px); L = r.uniform(6, 14)
        for ox in (-px, 0, px):
            for oy in (-px, 0, px): d.line([(x + ox, y + oy), (x + ox + L, y + oy - L)], fill=(150, 134, 106), width=1)
    img.save(f'{out}/map_fog_{px}.png')

def icons(out, S=128):
    os.makedirs(f'{out}/icons', exist_ok=True)
    def canvas(): return Image.new('RGBA', (S * 2, S * 2), (0, 0, 0, 0))
    def done(im, name): im.resize((S, S), Image.LANCZOS).save(f'{out}/icons/{name}.png')
    ink = INK + (255,); paperc = (236, 220, 184, 255); w = 7
    # waystone: a standing stone with a lit diamond rune and a soft blue glow
    im = canvas(); d = ImageDraw.Draw(im)
    glow = Image.new('RGBA', im.size, (0, 0, 0, 0)); ImageDraw.Draw(glow).ellipse([60, 40, 196, 176], fill=(154, 208, 255, 120)); im = Image.alpha_composite(im, glow.filter(ImageFilter.GaussianBlur(18))); d = ImageDraw.Draw(im)
    d.polygon([(96, 220), (86, 70), (128, 30), (170, 70), (160, 220)], fill=(176, 180, 190, 255), outline=ink, width=w)
    d.polygon([(128, 78), (150, 112), (128, 146), (106, 112)], outline=(90, 160, 230, 255), width=8); d.ellipse([120, 104, 136, 120], fill=(150, 205, 250, 255))
    d.line([(70, 222), (186, 222)], fill=ink, width=w); done(im, 'waystone')
    # labyrinth: an arched gate with a spiral in the doorway
    im = canvas(); d = ImageDraw.Draw(im)
    d.rectangle([48, 90, 208, 226], fill=(200, 186, 160, 255), outline=ink, width=w); d.pieslice([48, 26, 208, 156], 180, 360, fill=(200, 186, 160, 255), outline=ink, width=w)
    d.rectangle([90, 120, 166, 226], fill=(40, 30, 24, 255)); d.pieslice([90, 80, 166, 156], 180, 360, fill=(40, 30, 24, 255))
    pts = [(128 + math.cos(t) * t * 3.2, 168 + math.sin(t) * t * 3.2) for t in np.linspace(0, 11, 80)]
    d.line(pts, fill=(236, 200, 110, 255), width=5); done(im, 'labyrinth')
    # settlement: three little houses
    im = canvas(); d = ImageDraw.Draw(im)
    for x, y, s in ((70, 150, 46), (150, 140, 56), (112, 190, 40)):
        d.rectangle([x - s, y - s * .5, x + s, y + s * .7], fill=(214, 186, 140, 255), outline=ink, width=w)
        d.polygon([(x - s - 8, y - s * .5), (x, y - s * 1.4), (x + s + 8, y - s * .5)], fill=(150, 80, 60, 255), outline=ink, width=w)
    done(im, 'settlement')
    # raider camp: a tent between two crossed spears
    im = canvas(); d = ImageDraw.Draw(im)
    d.line([(40, 220), (200, 40)], fill=ink, width=w + 2); d.line([(216, 220), (56, 40)], fill=ink, width=w + 2)
    for tip in ((200, 40), (56, 40)): d.polygon([(tip[0] - 12, tip[1] + 18), tip, (tip[0] + 12, tip[1] + 18)], fill=(160, 40, 36, 255), outline=ink)
    d.polygon([(60, 222), (128, 96), (196, 222)], fill=(120, 60, 48, 255), outline=ink, width=w); d.polygon([(112, 222), (128, 170), (144, 222)], fill=(40, 26, 20, 255))
    done(im, 'raider_camp')
    # quest pin: a gold-headed pin with its shadow
    im = canvas(); d = ImageDraw.Draw(im)
    d.ellipse([110, 214, 170, 230], fill=(0, 0, 0, 70)); d.line([(128, 120), (136, 222)], fill=ink, width=8)
    d.ellipse([78, 30, 178, 130], fill=(226, 180, 60, 255), outline=ink, width=w); d.ellipse([100, 50, 128, 78], fill=(250, 230, 160, 255))
    done(im, 'quest_pin')
    # player arrow: points up (rotate in game), ink edge, warm fill
    im = canvas(); d = ImageDraw.Draw(im)
    d.polygon([(128, 24), (206, 222), (128, 178), (50, 222)], fill=(236, 120, 60, 255), outline=ink, width=w)
    d.polygon([(128, 60), (128, 172), (70, 206)], fill=(200, 90, 44, 255))
    done(im, 'player_arrow')

if __name__ == '__main__':
    repo, out = sys.argv[1], sys.argv[2]; px = int(sys.argv[3]) if len(sys.argv) > 3 else 2048
    draw_map(repo, out, px, labels=True); fog(out); icons(out)
    print('ok', out)
