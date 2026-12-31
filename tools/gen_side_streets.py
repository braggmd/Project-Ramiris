#!/usr/bin/env python3
"""[DRAFT - Claude] 12/31. Lays the city's side streets: lanes, rows of houses, walled yards and small squares, in the ground that
is still open. Writes data/world/side_streets.json (Levels/SideStreets.cs builds it).

  godot --headless --path . --fixed-fps 60 -- --chapter=2 --no-side-streets --city-survey=/tmp/city.json
  python3 tools/gen_side_streets.py /tmp/city.json [--picture=/tmp/lanes.png]

The survey is the city WITHOUT the side streets. Run both again when a block, a break-in or a high street moves: the game's
tests (tag `lanes`) say so if a new thing stands in a lane. Metres from the plaza's middle, x east, z south.
Edit NODES and EDGES to move a lane; everything along it follows."""
import heapq, json, math, random, re, sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "data/world/side_streets.json"

# name: x, z, square kind ("" = lanes only meet here)
NODES = {
    # Warrenrow and the foot of the Citadel's hill
    "warren_hub": (-303, -205, ""), "tallow_mouth": (-190, -205, ""), "warren_low": (-420, -178, ""), "warren_well": (-245, -285, "well"),
    "west_foot": (-345, -40, "trough"), "guard_mouth": (-318, 20, ""), "warren_north": (-330, -300, ""),
    # Parkside, the north
    "orchard_west": (-150, -245, "tree"), "park_mid": (-118, -170, ""), "north_green": (-10, -215, "tree"), "north_far": (-20, -300, "beds"), "park_far": (-120, -310, ""),
    "ring_north": (-5, -125, ""),
    # Civic Heart, Crown Terraces
    "heart_east": (165, -190, "statue"), "heart_north": (70, -265, ""), "crown_west": (220, -235, "fountain"), "crown_hub": (285, -188, ""), "crown_north": (235, -320, ""),
    "crown_south": (345, -75, "fountain"), "crown_far": (385, -190, ""),
    # the east, Inkward
    "east_cross": (235, -15, "clock"), "ring_east": (165, 45, ""), "ink_north": (330, 45, "board"), "ink_hub": (285, 155, ""), "ink_far": (420, 130, ""), "ink_west": (215, 170, ""),
    "ink_south": (255, 275, "well"),
    # Veinworks and the south
    "vein_east": (150, 215, "crystal"), "vein_yard": (165, 300, ""), "vein_mid": (75, 270, ""), "vein_south": (95, 410, "crane"), "vein_west": (-95, 300, "trough"), "vein_low": (-60, 420, ""), "vein_back": (190, 385, ""),
    # Dustveil
    "kiln_mouth": (-175, 260, "oven"), "ring_south": (-85, 175, ""), "kiln_south": (-250, 365, ""), "dust_mid": (-290, 235, ""), "dust_hub": (-335, 125, ""), "elbow_mouth": (-355, 60, ""),
    "dust_west": (-435, 140, "well"), "dust_south": (-370, 325, "awnings"), "dust_low": (-165, 355, ""),
}
EDGES = """warren_hub-tallow_mouth warren_hub-warren_low warren_hub-warren_well warren_well-orchard_west tallow_mouth-orchard_west warren_well-warren_north warren_low-west_foot
west_foot-guard_mouth guard_mouth-elbow_mouth orchard_west-park_mid orchard_west-park_far park_far-north_far park_mid-ring_north north_green-ring_north north_green-north_far north_green-heart_north
heart_north-heart_east heart_east-crown_west crown_west-crown_hub crown_west-crown_north crown_hub-crown_far crown_far-crown_south crown_south-east_cross crown_hub-crown_south east_cross-ring_east
east_cross-ink_north crown_south-ink_north ink_north-ink_hub ink_north-ink_far ink_hub-ink_west ink_west-vein_east ink_hub-ink_south ink_south-vein_east vein_east-vein_yard
vein_east-vein_mid vein_yard-vein_back vein_yard-vein_south vein_back-vein_south vein_south-vein_low vein_low-vein_west vein_mid-vein_west vein_west-kiln_mouth kiln_mouth-ring_south kiln_mouth-dust_mid
kiln_mouth-dust_low dust_low-kiln_south dust_low-vein_west kiln_south-dust_south dust_south-dust_mid dust_mid-dust_hub dust_hub-elbow_mouth dust_hub-dust_west elbow_mouth-dust_west dust_west-dust_south""".split()

# Laid after everything above is standing, so nothing that is there moves or changes its number. The district is said outright.
LATE_NODES = {"ring_wells": (61, 199, "well", "lumen_ring"), "ring_foot": (14, 267, "", "lumen_ring"), "ring_court": (112, 178, "", "lumen_ring")}   # the Ring's own paved street comes down to the well
LATE_EDGES = "ring_wells-ring_foot ring_wells-ring_court".split()
LATE_YARDS = {"lumen_ring": ["washing", "carts", "barrels", "washing"]}   # dealt out in this order, so a job can count on them (gen_lane_homes.py, "lost_box")
# the paved streets of the districts too near the Ring to have a high street (tools/district_blocks_*.py, "street"): the survey does not see them
PAVED = {d["id"]: d["street"] for d in json.loads((ROOT / "data/economy/district_blocks.json").read_text())["districts"] if d.get("street")}

DISTRICTS = {"lumen_ring": (0, 0), "citadel_spine": (-222, -59), "crown_terraces": (286, -165), "inkward": (286, 165), "warrenrow": (-286, -165), "dustveil": (-312, 180),
             "veinworks": (0, 330), "civic_heart": (80, -139), "parkside": (-100, -173)}
# wide (along the lane), deep, floors in metres (low, high), chance of a yard at each place in the row
SHAPE = {"warrenrow": ((8, 11), (8, 11), (6.5, 10), .16), "dustveil": ((9, 13), (9, 12), (5, 9.5), .22), "inkward": ((8, 11), (9, 12), (9, 13), .12), "parkside": ((9, 12), (9, 11), (6, 9), .34),
         "veinworks": ((11, 16), (10, 14), (7, 12), .22), "civic_heart": ((11, 15), (10, 13), (9, 13), .12), "crown_terraces": ((12, 16), (11, 14), (9, 14), .28), "citadel_spine": ((10, 13), (9, 12), (8, 12), .16),
         "lumen_ring": ((10, 13), (10, 12), (9, 13), .3)}
YARDS = {"warrenrow": ["washing", "barrels", "hens"], "dustveil": ["awning", "pots", "barrels"], "inkward": ["presses", "washing", "herbs"], "parkside": ["beds", "hives", "herbs"], "veinworks": ["ore", "timber", "barrels"],
         "civic_heart": ["herbs", "carts"], "crown_terraces": ["beds", "statue"], "citadel_spine": ["straw", "carts"], "lumen_ring": ["carts", "washing"]}
HALF = 3.4          # half a lane's width
WALL_R = 550


def main():
    args = [a for a in sys.argv[1:] if not a.startswith("--")]
    city = json.loads(Path(args[0]).read_text())
    side, cell = city["side"], city["cell"]
    off = side * cell / 2
    rng = random.Random(1231)
    solid = [[ord(ch) - 48 for ch in r] for r in city["rows"]]
    keep = []  # x, z, r: nobody builds here; a lane may pass if through
    def add(x, z, r, through): keep.append((x, z, r, through))
    text = re.sub(r"^\s*//.*$", "", (ROOT / "data/world/street_dangers.json").read_text(), flags=re.M)
    for k in json.loads(text)["keepOut"]: add(k["x"], k["z"], k["radius"] + 3, k["id"].startswith("duel"))
    streets = {}
    for p in city["pts"]:
        kind, x, z = p[0], p[2], p[3]
        if kind == "post": add(x, z, p[5] + 7, True)
        elif kind == "spot": add(x, z, 7, True)
        elif kind == "place": add(x, z, 5, True)
        elif kind == "OmniLight3D": add(x, z, 2, True)
        elif kind == "street": streets.setdefault(p[1], []).append((x, z))
    lines = []
    for name, path in streets.items():
        for a, b in zip(path, path[1:]): lines.append((a, b, 15 if "citadel" in name else 13))
        for e in (path[0], path[-1]): add(*e, 26, True)      # the story meets the player where a high street comes in
    add(0, 0, 88, False)
    for deg in (90, 45, 0, -90, 180):                         # the wall's gates and the ground just inside them
        a = math.radians(deg); add(math.cos(a) * WALL_R, -math.sin(a) * WALL_R, 62, True)
    lines.append(((0, 0), (138, 0), 16))                      # the roof run
    hill = (-222.2, -59.5, 95)

    def seg(p, a, b):
        dx, dz = b[0] - a[0], b[1] - a[1]; l = dx * dx + dz * dz
        t = 0 if l == 0 else max(0, min(1, ((p[0] - a[0]) * dx + (p[1] - a[1]) * dz) / l))
        return math.hypot(p[0] - a[0] - dx * t, p[1] - a[1] - dz * t)
    def cellof(x, z): return int((x + off) // cell), int((z + off) // cell)
    # how far each cell is from something solid (two passes of a chamfer)
    INF = 1e9
    on_hill = lambda x, z: math.hypot(x - hill[0], z - hill[1]) < hill[2] + 1
    dist = [[0 if solid[j][i] > 0 else INF for i in range(side)] for j in range(side)]
    for j in range(side):
        for i in range(side):
            x, z = (i + .5) * cell - off, (j + .5) * cell - off
            if math.hypot(x, z) > WALL_R - 14 or on_hill(x, z): dist[j][i] = 0
    for order in (range(side), range(side - 1, -1, -1)):
        s = 1 if order.step > 0 else -1
        for j in order:
            for i in order:
                d = dist[j][i]
                for di, dj, w in ((-s, 0, 1), (0, -s, 1), (-s, -s, 1.414), (s, -s, 1.414)):
                    a, b = i + di, j + dj
                    if 0 <= a < side and 0 <= b < side: d = min(d, dist[b][a] + w)
                dist[j][i] = d
    clear = lambda x, z: dist[cellof(x, z)[1]][cellof(x, z)[0]] * cell

    # ---- lanes: the cheapest way over open ground, then pulled straight
    def blocked_lane(x, z):
        if clear(x, z) < HALF + 1.2: return True
        if any(inside(x, z, h, HALF + .5) for h in standing): return True
        if standing and any(seg((x, z), a, b) < 13.5 for a, b in PAVED.values()): return True
        return any(not thr and math.hypot(x - kx, z - kz) < r for kx, kz, r, thr in keep)
    standing = []   # what the first pass put up (the late lanes go round it)
    def inside(x, z, h, gap):
        a = math.radians(h['yaw']); f = (math.sin(a), math.cos(a)); dx, dz = x - h['x'], z - h['z']
        return abs(dx * f[1] - dz * f[0]) < h['w'] / 2 + gap and abs(dx * f[0] + dz * f[1]) < h['d'] / 2 + gap
    memo = {}
    def bad(i, j):
        if (i, j) not in memo: memo[i, j] = blocked_lane((i + .5) * cell - off, (j + .5) * cell - off)
        return memo[i, j]
    worn = set()
    def route(a, b):
        s, g = cellof(*a), cellof(*b)
        best = {s: 0}; came = {}; heap = [(0, s)]
        while heap:
            f, c = heapq.heappop(heap)
            if c == g: break
            for di in (-1, 0, 1):
                for dj in (-1, 0, 1):
                    n = (c[0] + di, c[1] + dj)
                    if n == c or not (0 <= n[0] < side and 0 <= n[1] < side) or bad(*n) and n not in (s, g): continue
                    w = best[c] + math.hypot(di, dj) * (0.55 if n in worn else 1)
                    if w < best.get(n, INF): best[n] = w; came[n] = c; heapq.heappush(heap, (w + math.hypot(n[0] - g[0], n[1] - g[1]) * .55, n))
        if g not in came: return None
        path = [g]
        while path[-1] != s: path.append(came[path[-1]])
        path.reverse()
        pts = [((i + .5) * cell - off, (j + .5) * cell - off) for i, j in path]; pts[0] = a; pts[-1] = b
        def sees(p, q):
            n = int(math.hypot(q[0] - p[0], q[1] - p[1]) / 1.5) + 1
            return all(not bad(*cellof(p[0] + (q[0] - p[0]) * t / n, p[1] + (q[1] - p[1]) * t / n)) for t in range(1, n))
        out = [pts[0]]; i = 0
        while i < len(pts) - 1:
            k = len(pts) - 1
            while k > i + 1 and not sees(pts[i], pts[k]): k -= 1
            out.append(pts[k]); i = k
        for c in path: worn.update((c[0] + x, c[1] + y) for x in (-1, 0, 1) for y in (-1, 0, 1))
        return out
    nodes = {}
    def settle(n, x, z, kind):      # a node in somebody's way moves to the nearest open ground
        r = 0
        need = 13 if kind else HALF + 2
        while True:
            spots = [(x + math.cos(t) * r, z + math.sin(t) * r) for t in [i * math.tau / 16 for i in range(16)]] if r else [(x, z)]
            ok = [p for p in spots if clear(*p) > need and not any(math.hypot(p[0] - kx, p[1] - kz) < kr + (9 if kind and not thr else 0) for kx, kz, kr, thr in keep if not thr or kind)
                  and not (kind and not standing and any(seg(p, a, b) < w + 10 for a, b, w in lines))]
            if ok: nodes[n] = (round(ok[0][0], 1), round(ok[0][1], 1)); break
            r += 3
            if r > 90: sys.exit(f"no room for {n}")
        if r > 24: print(f"  {n} moved {r} m")
    for n, (x, z, kind) in NODES.items(): settle(n, x, z, kind)
    lanes = []
    for e in EDGES:
        a, b = e.split("-"); p = route(nodes[a], nodes[b])
        if p is None: print("  no way", e); continue
        lanes.append((e, p))
    segs = [(a, b) for _, p in lanes for a, b in zip(p, p[1:])]
    squares = [(n, *nodes[n], NODES[n][2]) for n in NODES if NODES[n][2]]
    R = 11.0

    # ---- rows: along both sides of every lane, wherever a house's whole footprint is free
    def corners(cx, cz, ux, uz, w, d): return [(cx + ux * a * w / 2 - uz * b * d / 2, cz + uz * a * w / 2 + ux * b * d / 2) for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    placed = []
    def overlap(c1, u1, c2, u2, gap):
        for (ux, uz) in ((u1), (-u1[1], u1[0]), (u2), (-u2[1], u2[0])):
            a = [x * ux + z * uz for x, z in c1]; b = [x * ux + z * uz for x, z in c2]
            if max(a) + gap <= min(b) or max(b) + gap <= min(a): return False
        return True
    def free(cx, cz, ux, uz, w, d, gap):
        rad = math.hypot(w, d) / 2
        nx, nz = int(w // 2) + 2, int(d // 2) + 2
        cs = corners(cx, cz, ux, uz, w, d)
        pts = []
        for i in range(nx + 1):
            for j in range(nz + 1):
                a, b = (i / nx - .5) * w, (j / nz - .5) * d
                pts.append((cx + ux * a - uz * b, cz + uz * a + ux * b))
        for x, z in pts:
            if math.hypot(x, z) > WALL_R - 22 or clear(x, z) < 3.4: return False
            if any(math.hypot(x - kx, z - kz) < kr for kx, kz, kr, _ in keep): return False
            if any(seg((x, z), a, b) < hw for a, b, hw in lines): return False
            if any(math.hypot(x - sx, z - sz) < R + .6 for _, sx, sz, _ in squares): return False
            if any(seg((x, z), a, b) < HALF + .35 for a, b in segs): return False
        for cs2, u2, r2, c2 in placed:
            if math.hypot(cx - c2[0], cz - c2[1]) < rad + r2 + gap and overlap(cs, (ux, uz), cs2, u2, gap): return False
        placed.append((cs, (ux, uz), rad, (cx, cz)))
        return True
    said = None
    def district(x, z): return said or min(DISTRICTS, key=lambda d: math.hypot(x - DISTRICTS[d][0], z - DISTRICTS[d][1]))
    houses, yards, dealt = [], [], []
    def row(a, b, left, lane):
        ln = math.hypot(b[0] - a[0], b[1] - a[1])
        if ln < 8: return
        ux, uz = (b[0] - a[0]) / ln, (b[1] - a[1]) / ln
        nx, nz = (-uz, ux) if left else (uz, -ux)
        t = 1.0; run = 0
        while t < ln - 6:
            x, z = a[0] + ux * t, a[1] + uz * t; d = district(x, z)
            (w0, w1), (d0, d1), (h0, h1), yard = SHAPE[d]
            is_yard = rng.random() < yard
            w, dp = (rng.uniform(11, 15), rng.uniform(10, 13)) if is_yard else (rng.uniform(w0, w1), rng.uniform(d0, d1))
            back = 0 if is_yard else rng.choice((0, .3, .6, 1.2))
            t2 = t + w / 2; o = HALF + .45 + back + dp / 2
            cx, cz = a[0] + ux * t2 + nx * o, a[1] + uz * t2 + nz * o
            # the frame: +z local = the front, toward the lane
            fx, fz = -nx, -nz
            if t2 + w / 2 < ln + 3 and free(cx, cz, ux, uz, w, dp, .25):
                yaw = round(math.degrees(math.atan2(fx, fz)), 1)
                item = dict(x=round(cx, 1), z=round(cz, 1), yaw=yaw, w=round(w - .2, 1), d=round(dp, 1), district=d)
                if is_yard: yards.append(item | dict(kind=dealt.pop(0) if dealt else rng.choice(YARDS[d])))
                else: houses.append(item | dict(h=round(rng.uniform(h0, h1), 1)))
                run += 1; t += w + .1
                if run >= rng.choice((3, 4, 5)): t += 3.4; run = 0      # a passage through to the backs
            else: t += 2; run = 0
    def fill(squares, lanes):
        for i, (n, sx, sz, _) in enumerate(squares):       # the squares' own fronts first
            a0 = rng.random()
            for k in range(8):
                an = (k + a0) * math.tau / 8; ux, uz = -math.sin(an), math.cos(an); d = district(sx, sz); (w0, w1), (d0, d1), (h0, h1), _ = SHAPE[d]
                w, dp = rng.uniform(w0, min(w1, 11)), rng.uniform(d0, d1); o = R + 1 + dp / 2
                cx, cz = sx + math.cos(an) * o, sz + math.sin(an) * o
                if free(cx, cz, ux, uz, w, dp, .3): houses.append(dict(x=round(cx, 1), z=round(cz, 1), yaw=round(math.degrees(math.atan2(-math.cos(an), -math.sin(an))), 1), w=round(w, 1), d=round(dp, 1), district=d, h=round(rng.uniform(h0, h1), 1)))
        for name, p in lanes:
            for a, b in zip(p, p[1:]):
                for left in (True, False): row(a, b, left, name)
    named = [dict(id=n, x=x, z=z, kind=k, district=district(x, z)) for n, x, z, k in squares]
    fill(squares, lanes)
    lines += [(a, b, 13.5) for a, b in PAVED.values()]; standing += houses + yards; memo.clear(); rng = random.Random(1236)
    late = []
    for n, (x, z, kind, d) in LATE_NODES.items(): settle(n, x, z, kind)
    for e in LATE_EDGES:
        a, b = e.split("-"); p = route(nodes[a], nodes[b])
        if p is None: print("  no way", e); continue
        late.append((e, p)); segs += list(zip(p, p[1:]))
    more = [(n, *nodes[n], k) for n, (_, _, k, _) in LATE_NODES.items() if k]; squares += more; lanes += late
    for d in {v[3] for v in LATE_NODES.values()}:
        said = d; dealt[:] = LATE_YARDS.get(d, []); named += [dict(id=n, x=x, z=z, kind=k, district=d) for n, x, z, k in more if LATE_NODES[n][3] == d]
        fill([q for q in more if LATE_NODES[q[0]][3] == d], [l for l in late if LATE_NODES[l[0].split("-")[0]][3] == d])
    said = None
    data = dict(schemaVersion=1, status="DRAFT - Claude", source="tools/gen_side_streets.py: edit NODES and EDGES there, never this file", half=HALF, squareR=R,
                squares=named,
                lanes=[dict(id=n, points=[[round(x, 1), round(z, 1)] for x, z in p]) for n, p in lanes], houses=houses, yards=yards)
    rows = {k: "[\n  " + ",\n  ".join(json.dumps(v, ensure_ascii=False) for v in data[k]) + "\n ]" for k in ("squares", "lanes", "houses", "yards")}
    OUT.write_text("{\n" + ",\n".join(f' "{k}": ' + (rows[k] if k in rows else json.dumps(v)) for k, v in data.items()) + "\n}\n")
    total = sum(math.hypot(b[0] - a[0], b[1] - a[1]) for a, b in segs)
    print(f"{len(lanes)} lanes, {total:.0f} m, {len(squares)} squares, {len(houses)} houses, {len(yards)} yards")
    for d in DISTRICTS: print(f"  {d}: {sum(h['district'] == d for h in houses)} houses, {sum(h['district'] == d for h in yards)} yards")
    pic = next((a.split("=")[1] for a in sys.argv if a.startswith("--picture=")), None)
    if pic: draw(pic, city, data, keep, lines, solid)


def draw(path, city, data, keep, lines, solid):
    from PIL import Image, ImageDraw
    S, K = city["side"], 3
    im = Image.new("RGB", (S * K, S * K), (230, 220, 195)); dr = ImageDraw.Draw(im)
    P = lambda x, z: ((x / 2 + S / 2) * K, (z / 2 + S / 2) * K)
    for l in data["lanes"]: dr.line([P(*p) for p in l["points"]], fill=(200, 180, 140), width=10, joint="curve")
    for a, b, w in lines: dr.line([P(*a), P(*b)], fill=(240, 240, 150), width=int(w * 2 * K / 2))
    for z, r in enumerate(solid):
        for x, h in enumerate(r):
            if h and not 24 <= h <= 28: dr.rectangle([x * K, z * K, x * K + K - 1, z * K + K - 1], fill=(120, 90, 60))
    def rect(h, fill):
        a = math.radians(h["yaw"]); fx, fz = math.sin(a), math.cos(a); ux, uz = fz, -fx
        dr.polygon([P(h["x"] + ux * i * h["w"] / 2 + fx * j * h["d"] / 2, h["z"] + uz * i * h["w"] / 2 + fz * j * h["d"] / 2) for i, j in ((-1, -1), (1, -1), (1, 1), (-1, 1))], fill=fill, outline=(40, 30, 20))
    for h in data["houses"]: rect(h, (170, 110, 80))
    for h in data["yards"]: rect(h, (150, 180, 120))
    for q in data["squares"]:
        a, b = P(q["x"] - data["squareR"], q["z"] - data["squareR"]), P(q["x"] + data["squareR"], q["z"] + data["squareR"]); dr.ellipse([*a, *b], fill=(215, 190, 150), outline=(80, 60, 40)); dr.text(P(q["x"] - 8, q["z"]), q["id"], fill=0)
    im.save(path)


if __name__ == "__main__":
    main()
