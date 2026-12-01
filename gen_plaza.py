# Generates scenes/lumen_ring_plaza.tscn: Alpha 0 graybox of Framer's "Lumen Ring Plaza" blockout guide v1
# (art/lumen_ring_plaza_layout.png). North = -Z, metres, Y-up. ~120 m across including the outer ring.
import math
exec(open("gen_scenes.py").read().split("# ------------------------------------------------------------------ player.tscn")[0])

FLOOR_R, RING_IN, RING_OUT, RING_H = 46.0, 47.0, 56.0, 6.0
def P(r, deg):  # polar (deg from east, counter-clockwise, north = 90) -> x, z
    a = math.radians(deg); return r * math.cos(a), -r * math.sin(a)
def yaw_to_center(deg): return math.radians(deg) + math.pi / 2  # box local X tangential

# exits: name, angle, subtitle, direction (+1 up, -1 down, 0 level)
EXITS = [("CROWN TERRACES", 90, "appointed lifts, gated", 1), ("WARRENROW", 30, "laundry bridges, mid seam", 0),
         ("VEINWORKS MERCHANT SPINE", -25, "freight road", 0), ("PROCESSIONAL STAIR", -90, "the long public stair", -1),
         ("DUSTVEIL", -150, "service stair, unlit", -1), ("CITADEL SPINE", 160, "stair to Guard shaft", 1)]
GAP = 7.0  # half-width of an exit gap in degrees

# Era v2 look on the existing blocks: brick and dressed stone, painted wood, dark iron, brass.
# Mid paving #6A5847 and lamp glow #F1D0A0 are eyedrops, matched by eye, not a locked hex.
mats = {"floor": col("#6A5847"), "basalt": col("#3A4048"), "ring": col("#A15A46"),
        "dais": col("#C8BBA4"), "brass": col("#C6A15A"), "timber": col("#8A6246"), "guild": col("#8E4E40"),
        "stone": col("#A39E92"),
        "iron": col("#2A2E34"), "copper": col("#9A5A32"), "rust": col("#6E3B22"), "barrel": col("#6E4E38")}
boxes, cyls, lights, labels, markers, glow = [], [], [], [], [], []

cyls.append(("Floor", (0, -0.5, 0), RING_OUT + 1, 1.0, 64, "basalt"))
cyls.append(("PlazaDisc", (0, 0.01, 0), FLOOR_R + 1, 0.02, 64, "floor"))
# Outer ring = basalt terraces, tops are the permitted parkour roof edges.
seg = 6.0
a = -180.0
while a < 180.0:
    mid = a + seg / 2
    if all(abs(((mid - e[1] + 180) % 360) - 180) > GAP for e in EXITS):
        rm = (RING_IN + RING_OUT) / 2; x, z = P(rm, mid)
        L = 2 * RING_OUT * math.sin(math.radians(seg / 2)) + 0.3
        boxes.append((f"RingTerrace_{int(a+180):03d}", (x, RING_H / 2, z), (yaw_to_center(mid), 0), (L, RING_H, RING_OUT - RING_IN), "ring"))
    a += seg
# Exits: a short corridor floor out through the gap plus sign; up = ramp rising out, down = ramp falling away.
for name, deg, sub, d in EXITS:
    x, z = P(RING_OUT + 6, deg)
    pitch = {1: -0.18, -1: 0.18, 0: 0.0}[d]
    boxes.append((f"Exit_{name.split()[0].title()}", (x, -0.5 + 2.0 * d, z), (yaw_to_center(deg), pitch), (2 * RING_IN * math.sin(math.radians(GAP)) - 1, 1, 22), "stone"))
    lx, lz = P(RING_IN - 2, deg)
    labels.append((f"Sign_{name.split()[0].title()}", (lx, 4.2, lz), f"{name} {'UP' if d > 0 else 'DOWN' if d < 0 else ''}\n{sub}".replace("  ", " "), 120))
# Mantle steps up onto the terraces (1.5 m and 3 m rises, 4.5 m to the top) at four points.
for i, deg in enumerate([60, 120, -55, -120]):
    for k, h in enumerate([1.5, 3.0, 4.5]):
        x, z = P(RING_IN - 1.6 - (2 - k) * 2.0, deg)
        boxes.append((f"MantleStep{i}_{k}", (x, h / 2, z), (yaw_to_center(deg), 0), (4, h, 2.0), "stone"))
# Exposed First-era basalt footings at the inner edge.
for i, deg in enumerate([100, 175, -160, 15, -35, -110]):
    x, z = P(RING_IN - 0.8, deg); boxes.append((f"BasaltFooting{i}", (x, 0.35, z), (yaw_to_center(deg), 0), (5, 0.7, 1.6), "basalt"))
# Equinox dais: octagonal, raised 1.5 m (inside mantle reach), conduit on top.
cyls.append(("EquinoxDais", (0, 0.75, 0), 6.5, 1.5, 8, "dais"))
cyls.append(("EquinoxDaisStep", (0, 0.3, 0), 8.0, 0.6, 8, "brass"))
markers.append(("Checkpoint_Dais", (0, 1.55, 3.0)))
# Twin fountain rings, rims are seating.
# v5.2: moved out to Framer's plaza v2 positions (x +-19.5, z 2.5), rim radius 4.8.
FOUNTAINS = (("West", -19.5, 2.5), ("East", 19.5, 2.5))
FOUNTAIN_R = 4.8
for nm, sx, sz in FOUNTAINS:
    cyls.append((f"Fountain{nm}Rim", (sx, 0.25, sz), FOUNTAIN_R, 0.5, 32, "stone"))
    glow.append((f"Fountain{nm}Water", (sx, 0.52, sz), FOUNTAIN_R - 0.7, 0.04, "#4F7E97", 0.6))
    cyls.append((f"Fountain{nm}Spout", (sx, 0.9, sz), 0.8, 1.8, 16, "stone"))
# Speaker's Crane: post north-east of the dais, arm swung over the dais.
boxes.append(("SpeakersCranePost", (4, 5, -14), (0, 0), (1.2, 10, 1.2), "brass"))
boxes.append(("SpeakersCraneArm", (2, 10.2, -7.5), (math.radians(17), 0), (0.6, 0.6, 14), "brass"))
boxes.append(("SpeakersCraneHook", (0.3, 8.2, -1.2), (0, 0), (0.3, 3.5, 0.3), "brass"))
# Shuttered guild rooms behind (north of) the dais.
for i, deg in enumerate([128, 110, 92, 74, 56]):
    x, z = P(41, deg); boxes.append((f"GuildRoom{i}", (x, 2.5, z), (yaw_to_center(deg), 0), (5, 5, 4), "guild"))
# Conduits under glass: 16 radial spokes + a ring, amber, "Do not step".
for i in range(16):
    deg = i * 22.5 + 11.25; x, z = P((8.2 + 44) / 2, deg)
    glow.append((f"ConduitSpoke{i:02d}", (x, 0.03, z), (yaw_to_center(deg) + math.pi / 2, 44 - 8.2, 0.25), "#E8B060", 1.4))
for i in range(24):
    deg = i * 15; x, z = P(24, deg)
    glow.append((f"ConduitRing{i:02d}", (x, 0.03, z), (yaw_to_center(deg), 2 * 24 * math.sin(math.radians(7.5)) + 0.1, 0.25), "#E8B060", 1.4))
# Festival stalls (Integrity timber crates + counter + lantern), facing inward, ring at r 36; skips exits.
stall_angles = [d for d in range(-172, 180, 16) if all(abs(((d - e[1] + 180) % 360) - 180) > GAP + 4 for e in EXITS) and not (48 <= d <= 136)]
stalls = []
for i, deg in enumerate(stall_angles):
    x, z = P(36, deg); y = yaw_to_center(deg)
    boxes.append((f"Stall{i:02d}Counter", (x, 0.55, z), (y, 0), (2.6, 1.1, 1.0), "timber"))
    ox, oz = P(37.2, deg)
    boxes.append((f"Stall{i:02d}Canopy", (ox, 2.5, oz), (y, -0.25), (3.0, 0.12, 2.0), "iron"))
    cx, cz = P(34.8, deg + 2.2); stalls.append((f"Stall{i:02d}Crate", (cx, 0.3, cz)))
    lights.append((f"Stall{i:02d}Lantern", (ox, 2.2, oz)))
# Guard posts in dress harness (markers + small cyan pillars).
for i, (r, deg) in enumerate([(40, 100), (30, 140), (30, 40), (22, -10), (30, -60), (30, -130), (22, -100), (20, 170)]):
    x, z = P(r, deg); markers.append((f"GuardPost{i}", (x, 0, z)))
    glow.append((f"GuardPost{i}Pillar", (x, 0.9, z), 0.25, 1.8, "#5AC8F0", 0.8))
# Cascade 1 breach at the east conduit node, crack running toward the processional stair (cuts the easy exit).
markers.append(("Cascade1Breach", (8.5, 0, 1.5)))
crack = [(8.5, 1.5), (11, 6), (14, 11), (12.5, 16), (16, 21), (18.5, 25)]
for i in range(len(crack) - 1):
    (x0, z0), (x1, z1) = crack[i], crack[i + 1]
    L = math.hypot(x1 - x0, z1 - z0); yaw = math.atan2(x1 - x0, z1 - z0)
    glow.append((f"CascadeCrack{i}", ((x0 + x1) / 2, 0.035, (z0 + z1) / 2), (yaw, 0.5, L + 0.3), "#9B5CF0", 2.2))
# Observer start, foot of the processional stair; checkpoints + 4 enemy spawn points.
ox, oz = P(42, -90)
markers += [("Checkpoint_PlazaStart", (ox, 0.05, oz)), ("Checkpoint_PostAwaken", (0, 0.05, 12)),
            ("EnemySpawn_Crown", P(44, 90)[0:1] + (0,) + P(44, 90)[1:]), ("EnemySpawn_Warren", (P(44, 30)[0], 0, P(44, 30)[1])),
            ("EnemySpawn_Dustveil", (P(44, -150)[0], 0, P(44, -150)[1])), ("EnemySpawn_Citadel", (P(44, 160)[0], 0, P(44, 160)[1]))]
glow.append(("ObserverStartDisc", (ox, 0.04, oz), 0.5, 0.02, "#FFFAF0", 1.5))
dummies = [("DummyA", (-3, 0, 16)), ("DummyB", (3, 0, 16))]

# ---------------------------------------------------------------- v5.2 Prologue overlay: Framer's plaza v2
# Source: Drive "lumen_ring_plaza_layout_v2_prologue.png" (1920x1200). Image -> world mapping: the floor-disc edge
# (fitted circle, centre px 641.2,590.1, r 366.5 px) = RING_IN 47 m, so 7.80 px/m; image right = +X (east),
# image down = +Z (south). Positions below were read off the image with that mapping (rounded to 0.1 m).
HIDE_SPOTS = [  # name, (x, z), kind  (kind = the v2 legend element it sits on)
    ("HideNorthFooting", (-15.1, -41.0), "footing"), ("HideCitadelFooting", (-37.4, -25.7), "footing"),
    ("HideWestStall", (-42.0, -9.7), "stall"), ("HideEastFooting", (42.2, -6.1), "footing"),
    ("HideDaisLip", (-8.5, 1.0), "dais"), ("HideWestFountain", (-23.8, 5.8), "fountain"),
    ("HideSouthWestFooting", (-42.9, 15.4), "footing"), ("HideKeshStall", (-28.9, 31.8), "stall"),
    ("HideSouthEastStall", (24.4, 35.1), "stall"), ("HideStartStall", (-6.9, 42.3), "stall")]
PATROLS = [("LoopNorth", (-0.2, -22.0), 6.7), ("LoopWest", (-14.0, 4.9), 6.2),
           ("LoopBreach", (10.5, 5.8), 7.6), ("LoopSouth", (-0.2, 21.9), 5.7)]   # centre, radius (pink dashed loops)
ROUTE_REN = [(0, 41.5), (-6, 38.6), (-12.5, 33.5), (-18, 29.5), (-22.5, 21), (-26.5, 15), (-28.9, 4), (-30, 0),
             (-33.6, -8), (-39.6, -14.3), (-45.4, -19), (-48.9, -17.8)]   # white: Citadel Spine stair (placeholder goal)
ROUTE_KESH = [(0, 41.5), (-10, 40.3), (-20, 38.5), (-30, 34.5), (-35.3, 29.2), (-40.7, 23.5), (-43.3, 25.0)]   # orange: Dustveil
PROLOGUE_CPS = [("Checkpoint_PrologueCP1", (-26.5, 15.0)), ("Checkpoint_PrologueCP2", (-39.6, -14.3))]   # tan diamonds (proposed)
OBSTACLES = [((0, 0), 8.0 + 0.9)] + [((sx, sz), FOUNTAIN_R + 0.9) for _, sx, sz in FOUNTAINS] + [((8.5, 1.5), 1.3), ((4, -14), 1.5)]

def push_out(x, z):
    for (ox_, oz_), r in OBSTACLES:
        dx, dz = x - ox_, z - oz_; d = math.hypot(dx, dz)
        if d < r: x, z = ox_ + dx / max(d, 1e-3) * r, oz_ + dz / max(d, 1e-3) * r
    return x, z

def inside_any(x, z, pad=0.0):
    return any(math.hypot(x - ox_, z - oz_) < r + pad for (ox_, oz_), r in OBSTACLES)

def push_in(cx, cz, x, z):
    """Loop waypoint inside an obstacle: slide it toward the loop centre until clear (the Thrall walks the inside
    edge of the rim), so consecutive waypoints never straddle a fountain / the dais."""
    if inside_any(cx, cz): return push_out(x, z)
    for _ in range(200):
        if not inside_any(x, z): break
        d = math.hypot(cx - x, cz - z)
        if d < 0.15: break
        x, z = x + (cx - x) / d * 0.1, z + (cz - z) / d * 0.1
    return x, z

prologue_nodes = []   # (parent, name, type, (x,y,z), yaw, extra)
for name, (x, z), kind in HIDE_SPOTS:
    ang = math.atan2(-z, x)   # polar angle, P() convention
    r = math.hypot(x, z)
    out_yaw = math.atan2(x, z)   # yaw that faces +radial
    if kind == "stall":
        boxes.append((f"{name}Counter", (x, 1.45, z), (out_yaw, 0), (2.6, 0.2, 1.5), "timber"))
        for i, (ax, az) in enumerate([(-1.2, -0.65), (1.2, -0.65), (-1.2, 0.65), (1.2, 0.65)]):
            c, s_ = math.cos(out_yaw), math.sin(out_yaw)
            glow.append((f"{name}Leg{i}", (x + ax * c + az * s_, 0.68, z - ax * s_ + az * c), 0.06, 1.35, "#7A5A3A", 0.2))
    elif kind == "footing":
        boxes.append((f"{name}Overhang", (x, 1.5, z), (yaw_to_center(math.degrees(ang)), 0), (2.8, 0.3, 2.2), "basalt"))
    elif kind == "dais":
        boxes.append((f"{name}Lip", (x, 1.42, z), (out_yaw, 0), (2.4, 0.16, 2.4), "dais"))
    elif kind == "fountain":
        fx, fz = FOUNTAINS[0][1], FOUNTAINS[0][2]
        dx, dz = x - fx, z - fz; d = math.hypot(dx, dz)
        boxes.append((f"{name}Wall", (x + dx / d * 1.0, 0.5, z + dz / d * 1.0), (math.atan2(dx, dz), 0), (2.6, 1.0, 0.35), "stone"))
    glow.append((f"{name}Ring", (x, 0.035, z), 1.25, 0.02, "#78EBAA", 0.9))
    prologue_nodes.append(("HideSpots", name, "hide", (x, 0, z), 0, kind))
for name, (cx, cz), r in PATROLS:
    # 24 waypoints (every 15 deg) so the legs hug the dais / fountain rims instead of cutting across them
    pts = [push_in(cx, cz, cx + r * math.cos(i * math.tau / 24), cz + r * math.sin(i * math.tau / 24)) for i in range(24)]
    for i, (x, z) in enumerate(pts):
        prologue_nodes.append((f"Patrols/{name}", f"P{i:02d}", "marker", (x, 0, z), 0, None))
    for i in range(24):   # dashed loop on the floor
        a0 = i * math.tau / 24
        x, z = push_in(cx, cz, cx + r * math.cos(a0), cz + r * math.sin(a0))
        glow.append((f"{name}Dash{i:02d}", (x, 0.04, z), (math.atan2(-math.sin(a0), math.cos(a0)) , 0.12, 0.9), "#E64678", 0.5))
def route(nm, pts, colr):
    for i in range(len(pts) - 1):
        (x0, z0), (x1, z1) = pts[i], pts[i + 1]
        L = math.hypot(x1 - x0, z1 - z0)
        glow.append((f"Route{nm}{i:02d}", ((x0 + x1) / 2, 0.05, (z0 + z1) / 2), (math.atan2(x1 - x0, z1 - z0), 0.16, L + 0.1), colr, 0.35))
    for i, (x, z) in enumerate(pts):
        prologue_nodes.append((f"Routes/{nm}", f"R{i:02d}", "marker", (x, 0, z), 0, None))
route("Ren", ROUTE_REN, "#FFFFFF")
route("Kesh", ROUTE_KESH, "#FFC05B")
for name, (x, z) in PROLOGUE_CPS:
    markers.append((name, (x, 0.05, z)))
    glow.append((f"{name}Diamond", (x, 2.2, z), (math.radians(45), 0.6, 0.6), "#DBB878", 1.2))
    glow.append((f"{name}Post", (x, 1.0, z), 0.05, 2.0, "#DBB878", 0.4))
    labels.append((f"{name}Sign", (x, 3.0, z), "PROPOSED CHECKPOINT", 48))
gx, gz = P(50, 160); markers.append(("Goal_Ren_CitadelSpine", (gx, 0.05, gz)))
gx, gz = P(49, -150); markers.append(("Goal_Kesh_Dustveil", (gx, 0.05, gz)))

# ---------------------------------------------------------------- v5.3 Festival run (shared, origin-neutral)
# Neutral placeholder exit at the end of the shared path through both proposed checkpoints (Citadel Spine stair gap).
# Origin openings (Oriid A) set their own goals later through PrologueDirector.SetGoal / OriginGoals.
ex, ez = P(49.5, 160); markers.append(("Goal_FestivalExit", (ex, 0.05, ez)))
exit_yaw = yaw_to_center(160)
for k, side in enumerate((-1, 1)):
    tx, tz = math.cos(exit_yaw) * side * 2.6, -math.sin(exit_yaw) * side * 2.6
    glow.append((f"FestivalExitPost{k}", (ex + tx, 1.8, ez + tz), 0.18, 3.6, "#7CFFB0", 1.6))
glow.append(("FestivalExitLintel", (ex, 3.65, ez), (exit_yaw + math.pi / 2, 0.3, 5.6), "#7CFFB0", 1.6))
glow.append(("FestivalExitDisc", (ex, 0.04, ez), 3.5, 0.02, "#7CFFB0", 0.5))
labels.append(("FestivalExitSign", (ex, 4.6, ez), "CITADEL SPINE STAIR\nfestival exit (placeholder goal)", 72))
# Festival lantern strings: two rings of hanging lanterns on thin poles (decor only, no collision).
LANTERN_COLS = ["#FFB347", "#FF6B4A", "#7FE0D0"]
li = 0
for ring_r, n_poles, h in ((30.0, 12, 3.6), (14.5, 8, 3.2)):
    for pi_ in range(n_poles):
        a0 = pi_ * 360.0 / n_poles + 7.5
        px, pz = P(ring_r, a0)
        if any(math.hypot(px - hx, pz - hz) < 2.0 for _, (hx, hz), _ in HIDE_SPOTS): continue
        glow.append((f"FestivalPole{li:03d}", (px, h / 2, pz), 0.07, h, "#6A5A48", 0.15))
        a1 = a0 + 360.0 / n_poles
        for k in range(1, 6):   # 5 lanterns hanging in a shallow dip between this pole and the next
            t = k / 6.0
            lx, lz = P(ring_r, a0 + (a1 - a0) * t)
            ly = h - 0.15 - 0.6 * math.sin(math.pi * t)
            glow.append((f"FestivalLantern{li:03d}_{k}", (lx, ly, lz), 0.17, 0.3, LANTERN_COLS[(li + k) % 3], 2.2))
        li += 1
# Crowd markers (people at the festival before the attack; the director draws them as capsules during the intro).
import random
rng = random.Random(53)
crowd = []
clusters = [(0, 10.5, 9), (-19.5, 9.5, 5), (19.5, 9.5, 5), (0, -11, 7), (-30, -16, 4), (30, -16, 4), (-24, 26, 4), (26, 24, 4), (-38, 2, 3), (38, 4, 3)]
for cx, cz, n in clusters:
    tries = 0
    while n > 0 and tries < 400:
        tries += 1
        x, z = cx + rng.uniform(-4.5, 4.5), cz + rng.uniform(-3.5, 3.5)
        if inside_any(x, z, 0.4) or math.hypot(x - ox, z - oz) < 6 or math.hypot(x, z) > FLOOR_R - 3: continue
        if any(math.hypot(x - a, z - b) < 1.1 for a, b in crowd): continue
        crowd.append((x, z)); n -= 1
for i, (x, z) in enumerate(crowd):
    prologue_nodes.append(("Festival/Crowd", f"C{i:02d}", "marker", (x, 0, z), 0, None))
print("festival:", len(crowd), "crowd markers,", li, "lantern strings")

# ---------------------------------------------------------------- v5.4 main path danger (hub -> Citadel Spine stair)
# Thrall groups escorted by cult handlers along the MAIN path (= Ren's white route through CP1 / CP2), with extra hide
# spots spaced to match. Alternate paths later: add a Paths/<Name> marker line + its groups (PrologueDirector.PathGroups).
for i, (x, z) in enumerate(ROUTE_REN):
    prologue_nodes.append(("Paths/Main", f"M{i:02d}", "marker", (x, 0, z), 0, None))
GROUPS = [  # name, kind, centre / ends, radius
    ("GroupStalls", "loop", (-16.5, 23.5), 4.5),
    ("GroupFountain", "loop", (-29.5, 8.5), 3.2),
    ("GroupMarket", "loop", (-30.5, -9.0), 3.5),
    ("GroupStair", "line", ((-41.0, -20.5), (-36.5, -19.5)), 0),
]
for name, kind, geo, r in GROUPS:
    if kind == "loop":
        cx, cz = geo
        pts = [push_in(cx, cz, cx + r * math.cos(i * math.tau / 16), cz + r * math.sin(i * math.tau / 16)) for i in range(16)]
    else:
        (ax, az), (bx, bz) = geo
        fw = [(ax + (bx - ax) * k / 7, az + (bz - az) * k / 7) for k in range(8)]
        pts = fw + fw[-2:0:-1]   # there and back
    for i, (x, z) in enumerate(pts):
        prologue_nodes.append((f"Groups/{name}", f"P{i:02d}", "marker", (x, 0, z), 0, None))
        if kind == "loop" or i < 8:
            nx, nz = pts[(i + 1) % len(pts)]
            glow.append((f"{name}Dash{i:02d}", ((x + nx) / 2, 0.04, (z + nz) / 2), (math.atan2(nx - x, nz - z), 0.12, 0.7), "#B0304A", 0.6))
PATH_HIDES = [  # name, (x, z), kind - each >= 2 m off the path line, clear of the group loops
    ("PathHideStallsCart", (-13.5, 29.0), "cart"), ("PathHideFountainCrates", (-21.0, 17.5), "crates"),
    ("PathHideMarketCart", (-35.5, -3.0), "cart"), ("PathHideStairCrates", (-34.5, -12.5), "crates")]
def path_dir(x, z):
    """Unit vector from the nearest path point to (x, z)."""
    best = None
    for i in range(len(ROUTE_REN) - 1):
        (ax, az), (bx, bz) = ROUTE_REN[i], ROUTE_REN[i + 1]
        vx, vz = bx - ax, bz - az; t = max(0, min(1, ((x - ax) * vx + (z - az) * vz) / (vx * vx + vz * vz)))
        px, pz = ax + t * vx, az + t * vz; d = math.hypot(x - px, z - pz)
        if best is None or d < best[0]: best = (d, (x - px) / d, (z - pz) / d)
    return best[1], best[2]
for name, (x, z), kind in PATH_HIDES:
    ux, uz = path_dir(x, z); yaw = math.atan2(ux, uz)
    if kind == "cart":   # abandoned festival handcart: crawl under the bed
        boxes.append((f"{name}Bed", (x, 1.35, z), (yaw, 0), (2.6, 0.15, 1.5), "timber"))
        boxes.append((f"{name}Board", (x + ux * 0.8, 1.75, z + uz * 0.8), (yaw, 0), (2.6, 0.7, 0.1), "timber"))
        for k, (ax, az) in enumerate([(-1.2, -0.65), (1.2, -0.65), (-1.2, 0.65), (1.2, 0.65)]):
            c, s_ = math.cos(yaw), math.sin(yaw)
            glow.append((f"{name}Leg{k}", (x + ax * c + az * s_, 0.65, z - ax * s_ + az * c), 0.07, 1.3, "#7A5A3A", 0.2))
    else:                # stacked crates: duck behind them (wall on the far side from the path)
        for k, (side, h) in enumerate([(-0.9, 0.5), (0.2, 0.5), (0.2, 1.5)]):
            px_, pz_ = -uz * side, ux * side
            boxes.append((f"{name}Crate{k}", (x + ux * 1.1 + px_, h, z + uz * 1.1 + pz_), (yaw, 0), (1.0, 1.0, 1.0), "timber"))
    glow.append((f"{name}Ring", (x, 0.035, z), 1.25, 0.02, "#78EBAA", 0.9))
    prologue_nodes.append(("PathHideSpots", name, "hide", (x, 0, z), 0, kind))
labels.append(("MainPathSign", (-24.0, 3.6, 26.0), "MAIN PATH -> CITADEL STAIR", 40))
# The flee line is the existing main-path points. Short chevrons in the exit colour, no collision.
for i in range(len(ROUTE_REN) - 1):
    (x0, z0), (x1, z1) = ROUTE_REN[i], ROUTE_REN[i + 1]
    yaw = math.atan2(x1 - x0, z1 - z0)
    glow.append((f"MainPathChevron{i:02d}", (x0, 0.06, z0), (yaw, 0.28, 1.1), "#7CFFB0", 1.1))
# The attack hook is the existing dais trigger, north of the dais mesh. A floor ring marks that volume.
DAIS_X, DAIS_Z, DAIS_R = 0.0, 7.4, 2.8
for i in range(16):
    a0 = i * math.tau / 16
    x, z = DAIS_X + DAIS_R * math.cos(a0), DAIS_Z + DAIS_R * math.sin(a0)
    glow.append((f"DaisTriggerDash{i:02d}", (x, 0.045, z), (math.atan2(-math.sin(a0), math.cos(a0)), 0.16, 0.85), "#E6DCC0", 0.9))
labels.append(("DaisTriggerSign", (DAIS_X, 2.3, DAIS_Z), "THE RITE", 48))
print("v5.4:", len(GROUPS), "Thrall groups,", len(PATH_HIDES), "path hide spots")

# ---------------------------------------------------------------- v5.4 world theme: fantasy Western / 1800s industrial
# Lean graybox props: crates, barrels, gas lamps, pipes, a rail spur, a boiler, iron railings. Decor only (no collision)
# except the boiler house, so Thrall / kid navigation is unchanged; nothing sits on the main path line.
decor = []   # (name, "box"|"cyl", (x,y,z), (yaw, pitch), size (box: sx,sy,sz | cyl: r,h), mat)
def path_dist(x, z):
    best = 1e9
    for i in range(len(ROUTE_REN) - 1):
        (ax, az), (bx, bz) = ROUTE_REN[i], ROUTE_REN[i + 1]
        vx, vz = bx - ax, bz - az; t = max(0, min(1, ((x - ax) * vx + (z - az) * vz) / (vx * vx + vz * vz)))
        best = min(best, math.hypot(x - ax - t * vx, z - az - t * vz))
    return best
# Gas lamps along the main path (offset to the outer side) + round the hub: iron post, arm, glowing lamp head.
lamp_spots = [(-4.5, 42.2), (-14.8, 37.0), (-24.5, 25.5), (-31.6, 12.5), (-33.8, -0.8), (-38.0, -9.5), (-44.0, -13.0),
              (12, 30), (26, 14), (24, -14), (-10, -26), (10, -27)]
for i, (x, z) in enumerate(lamp_spots):
    decor.append((f"GasLamp{i:02d}Post", "cyl", (x, 1.65, z), (0, 0), (0.09, 3.3), "iron"))
    decor.append((f"GasLamp{i:02d}Arm", "box", (x, 3.28, z + 0.22), (0, 0), (0.05, 0.05, 0.5), "iron"))
    glow.append((f"GasLamp{i:02d}Head", (x, 3.22, z + 0.48), ("sphere", 0.22), "#F1D0A0", 2.2))
    if i < 7: lights.append((f"GasLamp{i:02d}Light", (x, 3.0, z + 0.48)))
# Bulb strings on iron wire between gas lamps that already stand near each other. Not a new mast.
for i in range(len(lamp_spots) - 1):
    (x0, z0), (x1, z1) = lamp_spots[i], lamp_spots[i + 1]
    span = math.hypot(x1 - x0, z1 - z0)
    if span > 16.0 or span < 0.5: continue
    yaw = math.atan2(x1 - x0, z1 - z0)
    decor.append((f"GasWire{i:02d}", "box", ((x0 + x1) / 2, 3.42, (z0 + z1) / 2), (yaw, 0), (0.025, 0.025, span), "iron"))
    for k in range(1, 5):
        t = k / 5.0
        sag = 0.16 * math.sin(math.pi * t)
        glow.append((f"GasBulb{i:02d}_{k}", (x0 + (x1 - x0) * t, 3.28 - sag, z0 + (z1 - z0) * t), 0.055, 0.09, "#F1D0A0", 1.8))
# Rail spur in through the Veinworks freight-road exit (-25 deg): two iron rails on timber sleepers + an ore wagon.
rail_deg = -25
ux, uz = math.cos(math.radians(rail_deg)), -math.sin(math.radians(rail_deg))
px_, pz_ = -uz, ux
ry = math.atan2(ux, uz)
for k, off in enumerate((-0.72, 0.72)):
    cx, cz = P(43, rail_deg)
    decor.append((f"Rail{k}", "box", (cx + px_ * off, 0.07, cz + pz_ * off), (ry, 0), (0.1, 0.12, 26.0), "iron"))
r_ = 30.5; n = 0
while r_ < 56:
    sx, sz = P(r_, rail_deg); decor.append((f"RailSleeper{n:02d}", "box", (sx, 0.04, sz), (ry, 0), (2.1, 0.06, 0.25), "timber")); r_ += 1.2; n += 1
wx, wz = P(40, rail_deg)
decor.append(("OreWagonBody", "box", (wx, 0.95, wz), (ry, 0), (1.5, 1.0, 2.4), "rust"))
decor.append(("OreWagonFrame", "box", (wx, 0.38, wz), (ry, 0), (1.7, 0.18, 2.6), "iron"))
for k, (a_, b_) in enumerate([(-0.75, -0.8), (0.75, -0.8), (-0.75, 0.8), (0.75, 0.8)]):
    decor.append((f"OreWagonWheel{k}", "cyl", (wx + px_ * a_ + ux * b_, 0.3, wz + pz_ * a_ + uz * b_), (ry, math.pi / 2), (0.28, 0.08), "iron"))
# Boiler house beside the spur: riveted boiler (collision), chimney, copper bands, pressure pipe.
bx_, bz_ = P(41, -37)
cyls.append(("Boiler", (bx_, 1.6, bz_), 1.6, 3.2, 20, "iron"))
decor.append(("BoilerChimney", "cyl", (bx_, 4.6, bz_), (0, 0), (0.35, 3.0), "rust"))
for k, h in enumerate((0.6, 1.6, 2.6)):
    decor.append((f"BoilerBand{k}", "cyl", (bx_, h, bz_), (0, 0), (1.66, 0.12), "copper"))
glow.append(("BoilerFirebox", (bx_ + 0.0, 0.55, bz_ - 1.62), (0, 0.7, 0.05), "#FF7A2A", 2.5))
# Steam pipes along the inner face of the ring wall (north-east arc) with drops to the floor.
a0 = 8
while a0 < 50:
    a1 = a0 + 6
    mx, mz = P(RING_IN - 0.35, (a0 + a1) / 2)
    L = 2 * (RING_IN - 0.35) * math.sin(math.radians(3)) + 0.05
    decor.append((f"SteamPipe{a0:03d}", "box", (mx, 2.6, mz), (yaw_to_center((a0 + a1) / 2), 0), (L, 0.28, 0.28), "copper"))
    if a0 % 12 == 8:
        dx, dz = P(RING_IN - 0.35, a0)
        decor.append((f"SteamPipeDrop{a0:03d}", "cyl", (dx, 1.3, dz), (0, 0), (0.12, 2.6), "copper"))
    a0 = a1
# Iron railings round the east fountain (the west one keeps its open rim for the hide spot).
fx, fz = 19.5, 2.5
for i in range(18):
    a_ = i * 20
    if 160 <= a_ <= 200: continue   # gap facing the dais
    x, z = fx + 5.4 * math.cos(math.radians(a_)), fz + 5.4 * math.sin(math.radians(a_))
    decor.append((f"FountainRailPost{i:02d}", "cyl", (x, 0.5, z), (0, 0), (0.04, 1.0), "iron"))
    x2, z2 = fx + 5.4 * math.cos(math.radians(a_ + 20)), fz + 5.4 * math.sin(math.radians(a_ + 20))
    if not (160 <= a_ + 20 <= 200):
        decor.append((f"FountainRail{i:02d}", "box", ((x + x2) / 2, 0.95, (z + z2) / 2), (math.atan2(x2 - x, z2 - z), 0), (0.05, 0.05, math.hypot(x2 - x, z2 - z)), "iron"))
# Barrels + crates stacked by the stalls / carts (kept 2.5 m+ off the main path).
barrel_spots = [(-12.0, 31.0), (-12.6, 30.2), (-22.6, 16.0), (-37.0, -2.2), (-36.4, -3.2), (-35.8, -13.8),
                (28.5, 30.0), (29.3, 29.4), (33.5, 6.0), (-6.0, -38.0), (-5.2, -38.6), (14.0, -36.0)]
for i, (x, z) in enumerate(barrel_spots):
    if path_dist(x, z) < 2.5: continue
    decor.append((f"Barrel{i:02d}", "cyl", (x, 0.45, z), (0, 0), (0.33, 0.9), "barrel"))
    decor.append((f"Barrel{i:02d}Hoop", "cyl", (x, 0.62, z), (0, 0), (0.345, 0.06), "iron"))
for i, (x, z) in enumerate([(30.0, 31.5), (34.0, 7.6), (-7.5, -39.5), (15.4, -37.0)]):
    decor.append((f"ThemeCrate{i}", "box", (x, 0.45, z), (0.3 * i, 0), (0.9, 0.9, 0.9), "timber"))
print("v5.4 theme:", len(decor), "decor props (gas lamps, rail spur, boiler, pipes, railings, barrels, crates)")

# ---------------------------------------------------------------- write
out = f"""[gd_scene format=3]

[ext_resource type="PackedScene" path="res://scenes/player.tscn" id="1"]
[ext_resource type="PackedScene" path="res://scenes/dummy.tscn" id="2"]
[ext_resource type="PackedScene" path="res://scenes/crate_light.tscn" id="3"]
[ext_resource type="Texture2D" path="res://textures/grid_1m.png" id="5"]
[ext_resource type="PackedScene" path="res://scenes/conduit.tscn" id="8"]
[ext_resource type="Script" path="res://scripts/Remiris/AI/PrologueDirector.cs" id="20"]
[ext_resource type="Script" path="res://scripts/Remiris/AI/HideSpot.cs" id="21"]

[sub_resource type="ProceduralSkyMaterial" id="skymat"]
sky_top_color = Color(0.04, 0.07, 0.16, 1)
sky_horizon_color = Color(0.10, 0.14, 0.26, 1)
ground_bottom_color = Color(0.05, 0.06, 0.09, 1)
ground_horizon_color = Color(0.12, 0.16, 0.24, 1)

[sub_resource type="Sky" id="sky"]
sky_material = SubResource("skymat")

[sub_resource type="Environment" id="env"]
background_mode = 2
sky = SubResource("sky")
ambient_light_source = 3
ambient_light_color = Color(0.10, 0.14, 0.24, 1)
ambient_light_energy = 0.36
tonemap_mode = 2
ssao_enabled = true
glow_enabled = true
fog_enabled = true
fog_light_color = Color(0.11, 0.15, 0.24, 1)
fog_density = 0.0035
"""
for k, c in mats.items():
    metal = 0.7 if k == "iron" else 0.5 if k == "brass" else 0.0
    rough = 0.4 if k in ("iron", "brass") else 0.86
    grid = "" if k in ("iron", "brass", "ring", "guild", "timber") else "\nalbedo_texture = ExtResource(\"5\")\nuv1_triplanar = true\nuv1_world_triplanar = true"
    out += f'\n[sub_resource type="StandardMaterial3D" id="m_{k}"]\nalbedo_color = Color({c}){grid}\nroughness = {rough}\nmetallic = {metal}\n'
gm = {}
for g in glow:
    key = (g[-2], g[-1])
    if key not in gm:
        gid = f"g{len(gm)}"; gm[key] = gid
        out += f'\n[sub_resource type="StandardMaterial3D" id="{gid}"]\nalbedo_color = Color({col(key[0])})\nemission_enabled = true\nemission = Color({col(key[0])})\nemission_energy_multiplier = {key[1]}\n'
out += f"""
[node name="LumenRingPlaza" type="Node3D"]

[node name="WorldEnvironment" type="WorldEnvironment" parent="."]
environment = SubResource("env")

[node name="DuskSun" type="DirectionalLight3D" parent="."]
transform = {T(0, 30, 0, yaw=math.radians(-120), pitch=math.radians(-28))}
light_energy = 0.18
light_color = Color(0.61, 0.70, 0.82, 1)
shadow_enabled = true

[node name="Level" type="Node3D" parent="."]
"""
for name, (x, y, z), (yw, pt), (sx, sy, sz), m in boxes:
    out += f'\n[node name="{name}" type="CSGBox3D" parent="Level"]\ntransform = {T(x, y, z, yaw=yw, pitch=pt)}\nuse_collision = true\nsize = Vector3({sx:.3f}, {sy:.3f}, {sz:.3f})\nmaterial = SubResource("m_{m}")\n'
for name, (x, y, z), r, h, sides, m in cyls:
    out += f'\n[node name="{name}" type="CSGCylinder3D" parent="Level"]\ntransform = {T(x, y, z, yaw=math.radians(22.5) if sides == 8 else 0)}\nuse_collision = true\nradius = {r}\nheight = {h}\nsides = {sides}\nmaterial = SubResource("m_{m}")\n'
out += '\n[node name="Glow" type="Node3D" parent="."]\n'
for g in glow:
    name, (x, y, z), shape = g[0], g[1], g[2]
    mat = gm[(g[-2], g[-1])]
    if isinstance(shape, tuple) and len(shape) == 2 and shape[0] == "sphere":
        out += f'\n[node name="{name}" type="CSGSphere3D" parent="Glow"]\ntransform = {T(x, y, z)}\nradius = {shape[1]}\nmaterial = SubResource("{mat}")\n'
    elif isinstance(shape, tuple):
        yw, sx, sz = shape
        out += f'\n[node name="{name}" type="CSGBox3D" parent="Glow"]\ntransform = {T(x, y, z, yaw=yw)}\nsize = Vector3({sx:.3f}, 0.04, {sz:.3f})\nmaterial = SubResource("{mat}")\n'
    else:
        out += f'\n[node name="{name}" type="CSGCylinder3D" parent="Glow"]\ntransform = {T(x, y, z)}\nradius = {shape}\nheight = {g[3]}\nsides = 24\nmaterial = SubResource("{mat}")\n'
out += '\n[node name="Lanterns" type="Node3D" parent="."]\n'
for name, (x, y, z) in lights:
    out += f'\n[node name="{name}" type="OmniLight3D" parent="Lanterns"]\ntransform = {T(x, y, z)}\nlight_color = Color({col("#F1D0A0")})\nlight_energy = 2.2\nomni_range = 9.0\n'
out += f'\n[node name="DaisLight" type="OmniLight3D" parent="Lanterns"]\ntransform = {T(0, 6, 0)}\nlight_color = Color({col("#FFFAF0")})\nlight_energy = 3.0\nomni_range = 18.0\n'
out += '\n[node name="Markers" type="Node3D" parent="."]\n'
for name, (x, y, z) in markers:
    out += f'\n[node name="{name}" type="Marker3D" parent="Markers"]\ntransform = {T(x, y, z)}\n'
out += '\n[node name="Signs" type="Node3D" parent="."]\n'
for name, (x, y, z), text, fs in labels:
    out += f'\n[node name="{name}" type="Label3D" parent="Signs"]\ntransform = {T(x, y, z)}\nbillboard = 1\nfont_size = {fs}\noutline_size = 12\nmodulate = Color({col("#E8D8B0")})\ntext = "{text.strip()}"\n'
out += f'\n[node name="DaisSign" type="Label3D" parent="Signs"]\ntransform = {T(0, 5.2, 0)}\nbillboard = 1\nfont_size = 64\noutline_size = 12\nmodulate = Color(1, 0.98, 0.94, 1)\ntext = "EQUINOX DAIS"\n'
out += '\n[node name="Props" type="Node3D" parent="."]\n'
for name, (x, y, z) in stalls:
    out += f'\n[node name="{name}" parent="Props" instance=ExtResource("3")]\ntransform = {T(x, y, z)}\n'
out += f'\n[node name="DaisConduit" parent="Props" instance=ExtResource("8")]\ntransform = {T(0, 1.5, 0)}\n'
out += f'\n[node name="Cascade1Conduit" parent="Props" instance=ExtResource("8")]\ntransform = {T(8.5, 0, 1.5)}\n'
out += '\n[node name="Prologue" type="Node3D" parent="."]\nscript = ExtResource("20")\n'
made = set()
for parent, name, kind, (x, y, z), yw, extra in prologue_nodes:
    path = "Prologue"
    for part in parent.split("/"):
        nxt = f"{path}/{part}"
        if nxt not in made:
            made.add(nxt); out += f'\n[node name="{part}" type="Node3D" parent="{path}"]\n'
        path = nxt
    if kind == "hide":
        out += f'\n[node name="{name}" type="Node3D" parent="{path}"]\ntransform = {T(x, y, z)}\nscript = ExtResource("21")\nKind = "{extra}"\n'
    else:
        out += f'\n[node name="{name}" type="Marker3D" parent="{path}"]\ntransform = {T(x, y, z)}\n'
out += '\n[node name="Theme" type="Node3D" parent="."]\n'
for name, kind, (x, y, z), (yw, pt), size, m in decor:
    if kind == "box":
        out += f'\n[node name="{name}" type="CSGBox3D" parent="Theme"]\ntransform = {T(x, y, z, yaw=yw, pitch=pt)}\nsize = Vector3({size[0]:.3f}, {size[1]:.3f}, {size[2]:.3f})\nmaterial = SubResource("m_{m}")\n'
    else:
        out += f'\n[node name="{name}" type="CSGCylinder3D" parent="Theme"]\ntransform = {T(x, y, z, yaw=yw, pitch=pt)}\nradius = {size[0]}\nheight = {size[1]}\nsides = 12\nmaterial = SubResource("m_{m}")\n'
out += '\n[node name="Dummies" type="Node3D" parent="."]\n'
for name, (x, y, z) in dummies:
    out += f'\n[node name="{name}" parent="Dummies" instance=ExtResource("2")]\ntransform = {T(x, y, z)}\n'
out += f'\n[node name="Player" parent="." instance=ExtResource("1")]\ntransform = {T(ox, 0.05, oz)}\n'
open("scenes/lumen_ring_plaza.tscn", "w").write(out)
print("plaza written:", len(boxes), "boxes", len(cyls), "cyls", len(glow), "glow", len(stalls), "stalls", len(lights), "lanterns")
