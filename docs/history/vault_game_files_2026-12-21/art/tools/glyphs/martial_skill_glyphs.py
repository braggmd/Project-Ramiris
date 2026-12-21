import math, sys
from PIL import Image, ImageDraw, ImageFilter, ImageChops
SRC = '/root/game/textures/v6/glyphs/remiris_skill_repel_420.png'
TINT = (188, 194, 204)      # Physical: tempered steel (no power hue)
LIGHT = (242, 244, 247, 255)
base = Image.open(SRC).convert('RGBA'); W = base.width
r, g, b, a = base.split()
lum = Image.merge('RGB', (r, g, b)).convert('L')
lo, hi = lum.getextrema()
def tint(v):
    return v
col = Image.merge('RGB', [lum.point(lambda v, t=t: int(min(255, t * (0.55 + 0.6 * (v / 255.0))))) for t in TINT])
# remove the repel symbol: the centre disk gets a soft plate of the base colour
cx, cy, R = 210, 212, 128
plate = Image.new('RGB', (W, W), tuple(int(t * 0.92) for t in TINT))
mask = Image.new('L', (W, W), 0); ImageDraw.Draw(mask).ellipse((cx - R, cy - R, cx + R, cy + R), 255)
mask = mask.filter(ImageFilter.GaussianBlur(14))
col = Image.composite(plate, col, mask)
a = ImageChops.multiply(a, mask.point(lambda v: 255 - v))
out = Image.merge('RGBA', (*col.split(), a))

def blade(d, x0, y0, x1, y1, w):
    dx, dy = x1 - x0, y1 - y0; L = math.hypot(dx, dy); ux, uy = dx / L, dy / L; nx, ny = -uy, ux
    tip = (x1 + ux * w * 2.2, y1 + uy * w * 2.2)
    d.polygon([(x0 + nx * w, y0 + ny * w), (x1 + nx * w, y1 + ny * w), tip, (x1 - nx * w, y1 - ny * w), (x0 - nx * w, y0 - ny * w)], fill=LIGHT)
def guard(d, x, y, ang, half, w):
    c, s = math.cos(ang), math.sin(ang)
    d.line([(x - c * half, y - s * half), (x + c * half, y + s * half)], fill=LIGHT, width=int(w)); 
    for e in (-1, 1): d.ellipse((x + e * c * half - w * .7, y + e * s * half - w * .7, x + e * c * half + w * .7, y + e * s * half + w * .7), fill=LIGHT)
def sword(d, x, y, ang, L, S):
    # pommel at (x, y), blade toward ang
    c, s = math.cos(ang), math.sin(ang)
    hx, hy = x + c * 42 * S, y + s * 42 * S
    d.line([(x, y), (hx, hy)], fill=LIGHT, width=int(14 * S)); d.ellipse((x - 12 * S, y - 12 * S, x + 12 * S, y + 12 * S), fill=LIGHT)
    guard(d, hx, hy, ang + math.pi / 2, 34 * S, 11 * S)
    blade(d, hx, hy, x + c * L * S, y + s * L * S, 10 * S)
    return hx, hy

def symbol(kind):
    S = 4; big = Image.new('RGBA', (W * S, W * S), (0, 0, 0, 0)); d = ImageDraw.Draw(big)
    C = lambda v: v * S
    if kind == 'dual_wield':
        sword(d, C(150), C(290), math.radians(-60), 205, S); sword(d, C(270), C(290), math.radians(-120), 205, S)
    elif kind == 'tight_grip':
        hx, hy = sword(d, C(210), C(300), math.radians(-90), 210, S)
        for k in (0, 1): d.ellipse((C(210 - 24), C(276 - k * 0), C(210 + 24), C(276 + 20)), outline=LIGHT, width=C(7))   # a closed fist ring on the grip
        d.line([(C(186), C(268)), (C(234), C(268))], fill=LIGHT, width=C(6)); d.line([(C(186), C(298)), (C(234), C(298))], fill=LIGHT, width=C(6))
    elif kind == 'loose_grip':
        sword(d, C(205), C(300), math.radians(-78), 210, S)
        for k, (a0, a1) in enumerate(((120, 160), (175, 215), (230, 270))):        # three loose fingers, open, off the grip
            d.arc((C(150), C(230), C(262), C(342)), a0, a1, fill=LIGHT, width=C(9))
    elif kind == 'guard_parry':
        d.arc((C(110), C(150), C(310), C(330)), 200, 340, fill=LIGHT, width=C(12))   # the guard arc
        sword(d, C(118), C(246), math.radians(-30), 215, S)                          # the blade turned aside across it
        for e in (-1, 1): d.line([(C(210 + e * 18), C(176)), (C(210 + e * 34), C(150))], fill=LIGHT, width=C(6))   # the spark where it meets
        d.line([(C(210), C(172)), (C(210), C(140))], fill=LIGHT, width=C(6))
    sym = big.resize((W, W), Image.LANCZOS)
    sa0 = sym.split()[3]
    glow = ImageChops.lighter(sa0.filter(ImageFilter.GaussianBlur(5)).point(lambda v: min(255, int(v * 1.6))), sa0.filter(ImageFilter.GaussianBlur(16)).point(lambda v: min(255, int(v * 2.2))))
    gl = Image.new('RGBA', (W, W), TINT + (0,)); gl.putalpha(glow)
    sa = sym.split()[3].point(lambda v: int(v * .92)); sym.putalpha(sa)
    return gl, sym

for kind in sys.argv[2:]:
    gl, sym = symbol(kind)
    o = out.copy(); o.alpha_composite(gl); o.alpha_composite(sym)
    o.putalpha(ImageChops.lighter(a, sym.split()[3]))
    o.save(f'{sys.argv[1]}/remiris_skill_{kind}_420.png')
