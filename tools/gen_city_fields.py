#!/usr/bin/env python3
"""[DRAFT - Claude] 12/31. The ground inside the city wall that no street has: orchards, strips of beans, pasture, clay pits, a burial
ground, with field paths between and a road along the wall. Every quarter's edge grows or makes what that quarter lives on.
Writes data/world/city_fields.json (Levels/CityFields.cs builds it).

  godot --headless --path . --fixed-fps 60 -- --chapter=2 --no-city-fields --city-survey=/tmp/city.json
  python3 tools/gen_city_fields.py /tmp/city.json [--picture=/tmp/fields.png]

Run both again when a lane, a block or a high street moves (tag `fields` says so). Metres from the plaza's middle, x east, z south."""
import json, math, random, re, sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "data/world/city_fields.json"
WALL_R = 550
DISTRICTS = {"lumen_ring": (0, 0), "citadel_spine": (-222, -59), "crown_terraces": (286, -165), "inkward": (286, 165), "warrenrow": (-286, -165), "dustveil": (-312, 180),
             "veinworks": (0, 330), "civic_heart": (80, -139), "parkside": (-100, -173)}
# what a quarter's ground is used for: wide plots, then what goes in the small gaps
WIDE = {"parkside": ["orchard", "orchard", "beds", "meadow", "hives"], "warrenrow": ["strips", "beans", "strips", "rick", "meadow"], "citadel_spine": ["pasture", "pasture", "butts", "rick", "meadow"],
        "dustveil": ["clay", "bricks", "pasture", "melons", "meadow"], "veinworks": ["slag", "timber", "pond", "slag", "meadow"], "inkward": ["reeds", "flax", "frames", "flax", "meadow"],
        "crown_terraces": ["park", "vines", "park", "vines", "meadow"], "civic_heart": ["graves", "park", "strips", "graves", "meadow"], "lumen_ring": ["park", "meadow"]}
SMALL = {"parkside": ["trees", "meadow"], "warrenrow": ["beans", "trees"], "citadel_spine": ["trees", "rick"], "dustveil": ["bricks", "melons"], "veinworks": ["timber", "trees"], "inkward": ["frames", "trees"],
         "crown_terraces": ["trees", "park"], "civic_heart": ["trees", "park"], "lumen_ring": ["trees", "meadow"]}
# who works there, when, and what they say (drafts): job for the clothes, "rain" = they stay out in it
FOLK = {
    "orchard": ("gardener", "Picker", 6.5, 17.5, False, ["Reach from the ladder and you'll eat today. Shake the tree and you'll answer to me.", "The low ones go to whoever walks past. That's older than the Council."]),
    "beds": ("gardener", "Flower grower", 6, 16, False, ["Cut before sunrise, on a stall by eight, dead by supper. It's a living.", "The red ones sell best after a funeral. I don't ask."]),
    "strips": ("yard_keeper", "Digger", 6, 18, True, ["Twelve strips, twelve families, and one good spade between us.", "Turnips don't care who's on the Council."]),
    "beans": ("yard_keeper", "Bean picker", 7, 17, False, ["You can hide a whole child in these rows. I've lost two this morning.", "They climb whatever you give them. Sensible plant."]),
    "rick": ("stable_hand", "Hay cutter", 6, 17.5, False, ["Keep your fire away from here. I mean it kindly, once.", "It smells sweet for a week. After that it's work."]),
    "pasture": ("stable_hand", "Shepherd", 5.5, 19.5, True, ["They know the wall better than the guard does. Nothing gets past a bored sheep.", "Count them with me. I got a different number twice."]),
    "butts": ("stable_hand", "Range hand", 8, 17, False, ["Wait until they've all put them down. Then wait a bit longer.", "The new ones hit the bank. The good ones hit the bank on purpose."]),
    "clay": ("dock_porter", "Clay digger", 6, 17, True, ["Half of Dustveil came out of this hole. You're looking at my grandfather's street.", "Wet clay's twice the weight and half the trouble."]),
    "bricks": ("dock_porter", "Brick maker", 7, 18, False, ["Knock two together. If it rings, build with it.", "Three days of sun and it's a brick. One night of rain and it's a puddle."]),
    "melons": ("yard_keeper", "Melon grower", 6, 17, False, ["Thump it. Hear that? Two more days.", "The crows get the first one. I've stopped arguing."]),
    "slag": ("crane_worker", "Tip hand", 6, 18, True, ["Mind the bright bits. They're still thinking about being hot.", "People come through here at night with sacks. There's crystal in it, if you've got the patience."]),
    "timber": ("dock_porter", "Sawyer", 6.5, 17.5, True, ["Pit props, mostly. The mine eats a forest a year.", "Don't sit on that end."]),
    "pond": ("yard_keeper", "Pond keeper", 6, 18, True, ["The dye works want it clear by Friday. The ducks have other views.", "It was a quarry. Nobody's found the bottom, and I've stopped offering."]),
    "reeds": ("yard_keeper", "Reed cutter", 6, 16.5, True, ["Every book in the Archive started with wet feet. Mine, usually.", "Cut low and it thanks you. Cut high and it sulks for a year."]),
    "flax": ("gardener", "Flax puller", 6.5, 17, False, ["You pull it. You never cut it. My mother would rise up out of the ground.", "Blue until noon, then it shuts. Clerks could learn from that."]),
    "frames": ("clerk", "Paper maker", 8, 17, False, ["Breathe on it and I'll know.", "By spring there'll be somebody's debts on that sheet. Today it's clean."]),
    "vines": ("gardener", "Vine dresser", 7, 17, False, ["The Terraces drink it and say it came from somewhere else.", "Old wood, new wood. Cut the wrong one and you wait three years."]),
    "graves": ("gardener", "Grave keeper", 7, 19, True, ["Stay as long as you like. They do.", "There's a stone in the third row with no name. Somebody still brings flowers."]),
    "park": ("gardener", "Hedge cutter", 7, 16, False, ["Straight lines. That's all the Terraces ever ask of a bush.", "Sit if you want to. The bench isn't theirs, whatever they tell you."]),
    "hives": ("gardener", "Bee keeper", 8, 16.5, False, ["Tell them your news before you tell anybody else. It's only manners.", "They were out past the wall yesterday. I could taste it."]),
}
SIZES = [(36, 26), (28, 26), (28, 20), (20, 18), (14, 14)]   # wide (along the wall), deep


def main():
    args = [a for a in sys.argv[1:] if not a.startswith("--")]
    city = json.loads(Path(args[0]).read_text()); side, cell = city["side"], city["cell"]; off = side * cell / 2
    rng = random.Random(3112)
    hill = (-222.2, -59.5, 97)
    keep, paved = [], []                                    # (x, z, r) and (a, b, half)
    text = re.sub(r"^\s*//.*$", "", (ROOT / "data/world/street_dangers.json").read_text(), flags=re.M)
    for k in json.loads(text)["keepOut"]: keep.append((k["x"], k["z"], k["radius"] + 3))
    streets = {}
    for p in city["pts"]:
        kind, x, z = p[0], p[2], p[3]
        if kind == "post": keep.append((x, z, p[5] + 9))
        elif kind == "spot": keep.append((x, z, 7))
        elif kind == "place": keep.append((x, z, 5))
        elif kind == "OmniLight3D": keep.append((x, z, 2.5))
        elif kind == "street": streets.setdefault(p[1], []).append((x, z))
    for name, path in streets.items():
        paved += [(a, b, 15 if "citadel" in name else 13) for a, b in zip(path, path[1:])]
        keep += [(*path[0], 26), (*path[-1], 26)]
    keep.append((0, 0, 92))
    for deg in (90, 45, 0, -90, 180): a = math.radians(deg); keep.append((math.cos(a) * WALL_R, -math.sin(a) * WALL_R, 58))
    paved.append(((0, 0), (138, 0), 16))
    ss = json.loads((ROOT / "data/world/side_streets.json").read_text())
    for l in ss["lanes"]: paved += [(tuple(a), tuple(b), 5.2) for a, b in zip(l["points"], l["points"][1:])]
    for q in ss["squares"]: keep.append((q["x"], q["z"], 14))
    for d in json.loads((ROOT / "data/economy/district_blocks.json").read_text())["districts"]:
        if d.get("street"): paved.append((tuple(d["street"][0]), tuple(d["street"][1]), 13))
    for w in json.loads((ROOT / "data/world/block_ways.json").read_text())["ways"].values(): paved += [(tuple(a), tuple(b), 2.2) for a, b in zip(w["way"], w["way"][1:])]

    def seg(p, a, b):
        dx, dz = b[0] - a[0], b[1] - a[1]; l = dx * dx + dz * dz
        t = 0 if l == 0 else max(0, min(1, ((p[0] - a[0]) * dx + (p[1] - a[1]) * dz) / l))
        return math.hypot(p[0] - a[0] - dx * t, p[1] - a[1] - dz * t)
    # taken ground on a 2 m grid: 1 = nothing may stand here, 2 = a path may cross
    INF = 1e9
    dist = [[INF] * side for _ in range(side)]
    for j in range(side):
        for i in range(side):
            x, z = (i + .5) * cell - off, (j + .5) * cell - off
            if city["rows"][j][i] != "0" or math.hypot(x, z) > WALL_R - 6 or math.hypot(x - hill[0], z - hill[1]) < hill[2]: dist[j][i] = 0
    for s, order in ((1, range(side)), (-1, range(side - 1, -1, -1))):
        for j in order:
            for i in order:
                d = dist[j][i]
                for di, dj, w in ((-s, 0, 1), (0, -s, 1), (-s, -s, 1.414), (s, -s, 1.414)):
                    a, b = i + di, j + dj
                    if 0 <= a < side and 0 <= b < side: d = min(d, dist[b][a] + w)
                dist[j][i] = d
    full = [[False] * side for _ in range(side)]
    def mark(x0, x1, z0, z1, test):
        for j in range(max(0, int((z0 + off) // cell)), min(side, int((z1 + off) // cell) + 1)):
            for i in range(max(0, int((x0 + off) // cell)), min(side, int((x1 + off) // cell) + 1)):
                if test((i + .5) * cell - off, (j + .5) * cell - off): full[j][i] = True
    for x, z, r in keep: mark(x - r, x + r, z - r, z + r, lambda u, v: math.hypot(u - x, v - z) < r)
    for a, b, h in paved: mark(min(a[0], b[0]) - h, max(a[0], b[0]) + h, min(a[1], b[1]) - h, max(a[1], b[1]) + h, lambda u, v: seg((u, v), a, b) < h)
    used = [[False] * side for _ in range(side)]
    def at(g, x, z):
        i, j = int((x + off) // cell), int((z + off) // cell); return g[j][i] if 0 <= i < side and 0 <= j < side else True
    def free(cx, cz, yaw, w, d, gap):
        s, c = math.sin(yaw), math.cos(yaw); n, m = int(w / 1.9) + 1, int(d / 1.9) + 1
        for a in range(n + 1):
            for b in range(m + 1):
                u, v = (a / n - .5) * w, (b / m - .5) * d; x, z = cx + u * c + v * s, cz - u * s + v * c
                if at(dist, x, z) * cell < gap or at(full, x, z) or at(used, x, z): return False
        return True
    def take(cx, cz, yaw, w, d):
        s, c = math.sin(yaw), math.cos(yaw)
        for a in range(int(w) + 1):
            for b in range(int(d) + 1):
                u, v = a - w / 2, b - d / 2; x, z = cx + u * c + v * s, cz - u * s + v * c
                used[int((z + off) // cell)][int((x + off) // cell)] = True

    spokes = []                                             # cart ways from the last lanes out to the wall road
    for i in range(26):
        a = i * math.tau / 26 + .06; l = [(math.cos(a) * r, math.sin(a) * r) for r in range(100, 540, 6)]; spokes.append(l)
        for (x0, z0), (x1, z1) in zip(l, l[1:]): mark(min(x0, x1) - 3, max(x0, x1) + 3, min(z0, z1) - 3, max(z0, z1) + 3, lambda u, v: seg((u, v), (x0, z0), (x1, z1)) < 2.4)

    near = lambda x, z: min(DISTRICTS, key=lambda d: math.hypot(x - DISTRICTS[d][0], z - DISTRICTS[d][1]) + {"lumen_ring": 90, "civic_heart": -10}.get(d, 0))
    plots, last = [], {}
    BAND = 34
    turn = {d: rng.randrange(5) for d in DISTRICTS}
    bands = [524 - BAND * i for i in range(13)]            # the middle of each band of fields, from the wall inward
    for size in SIZES:
        w, d = size
        for bi, r in enumerate(bands):
            step = 5 if w > 14 else 4; a = rng.random() * .1; end = a + math.tau
            while a < end:
                x, z = math.cos(a) * (r - 4 + (26 - d) / 2), math.sin(a) * (r - 4 + (26 - d) / 2); yaw = math.pi / 2 - a   # a plot's +Z faces the wall
                if free(x, z, yaw, w, d, 3.2):
                    who = near(x, z); pool = WIDE[who] if w >= 20 else SMALL[who]; kind = pool[turn[who] % len(pool)]; turn[who] += 1
                    if w >= 28 and kind == last.get(who): kind = pool[turn[who] % len(pool)]; turn[who] += 1
                    last[who] = kind
                    plots.append(dict(kind=kind, x=round(x, 1), z=round(z, 1), yaw=round(math.degrees(yaw) % 360, 1), w=w, d=d, district=who)); take(x, z, yaw, w + 2.4, d + 2.4)
                    a += (w + 4) / r
                else: a += step / r
    # field paths: in the 6 m between two bands, wherever plots lie along them; and the road along the wall
    paths = []
    def runs(pts, half, least, name):
        cur = []
        for p in pts + [None]:
            ok = p and at(dist, *p) * cell > half + .8 and not at(used, *p)
            if ok: cur.append(p); continue
            if len(cur) >= 2 and sum(math.dist(a, b) for a, b in zip(cur, cur[1:])) >= least: paths.append(dict(id=f"{name}{len(paths)}", half=half, points=[[round(x, 1), round(z, 1)] for x, z in cur]))
            cur = []
    def by_plot(p): return any(math.hypot(p[0] - q["x"], p[1] - q["z"]) < 24 for q in plots)
    arc = lambda r, step=6: [(math.cos(i * step / r) * r, math.sin(i * step / r) * r) for i in range(int(math.tau * r / step) + 1)]
    runs(arc(541 - 3.5), 2.2, 30, "wall_road_")
    for r in bands[1:]: runs([p if by_plot(p) else None for p in arc(r + 13)], 1.3, 24, "path_")
    for l in spokes: runs([p if by_plot(p) else None for p in l], 1.3, 24, "way_")
    json.dump(dict(status="DRAFT - Claude 12/31. The ground inside the city wall: fields and work plots by quarter, field paths, the road along the wall. City metres (x east, z south). Made by tools/gen_city_fields.py; built by Levels/CityFields.cs.",
                   folk={k: dict(job=j, who=w, **{"from": a, "to": b}, rain=r, lines=l) for k, (j, w, a, b, r, l) in FOLK.items()}, plots=plots, paths=paths), OUT.open("w"), separators=(",", ":"))
    count = {}
    for p in plots: count[p["kind"]] = count.get(p["kind"], 0) + 1
    print(f"{len(plots)} plots, {sum(p['w'] * p['d'] for p in plots)} m2, {len(paths)} paths, {sum(math.dist(a, b) for l in paths for a, b in zip(l['points'], l['points'][1:])):.0f} m", count)
    pic = next((a.split("=", 1)[1] for a in sys.argv if a.startswith("--picture=")), None)
    if pic:
        from PIL import Image, ImageDraw
        im = Image.new("RGB", (1120, 1120), "#3d4a33"); g = ImageDraw.Draw(im); P = lambda x, z: (x + 560, z + 560)
        for j in range(side):
            for i in range(side):
                if city["rows"][j][i] != "0": x, z = P(i * cell - off, j * cell - off); g.rectangle((x, z, x + 1, z + 1), fill="#111")
        for a, b, h in paved: g.line([P(*a), P(*b)], fill="#8a8070", width=int(h if h < 6 else 12))
        cols = dict(orchard="#5fa04a", trees="#5fa04a", beds="#c96f8f", meadow="#9fbf5f", hives="#e0b040", strips="#a07a40", beans="#7fbf40", rick="#e0c060", pasture="#80b070", butts="#c04040", clay="#c07040", bricks="#e07040", melons="#50c080",
                    slag="#605060", timber="#a0703a", pond="#4090d0", reeds="#50a0a0", flax="#7080e0", frames="#e0e0d0", park="#30d090", vines="#8040a0", graves="#c0c0c0")
        for p in plots:
            s, c = math.sin(math.radians(p["yaw"])), math.cos(math.radians(p["yaw"]))
            g.polygon([P(p["x"] + u * c + v * s, p["z"] - u * s + v * c) for u, v in ((-p["w"] / 2, -p["d"] / 2), (p["w"] / 2, -p["d"] / 2), (p["w"] / 2, p["d"] / 2), (-p["w"] / 2, p["d"] / 2))], fill=cols[p["kind"]])
        for l in paths: g.line([P(*q) for q in l["points"]], fill="#e0d0a0", width=2)
        im.save(pic)


main()
