"""Clip set 2 for the rigged player body (12/13, DRAFT, Claude). Adds to the game's data/anim/rig_clips.json:
  * HR_loco_land_hard: a long fall lands on bent knees with a hand down, then rises (0.75 s);
  * HR_mv_dodge_F / _B / _L / _R: the 0.28 s dodge as a low shoulder roll forward, a hop back, a side slip (root tilt);
  * HR_hit_F / _B / _L / _R: a light flinch away from the blow (0.4 s, played at a fading weight over whatever runs);
  * HR_hit_stagger: a heavy hit or stun, knees soft and the trunk rocking (loop);
  * HR_loco_crouch (loop) and HR_loco_crouch_walk (gait cycle): a low, balanced sneak, weight over the balls of the feet;
  * HR_loco_crawl (gait cycle): elbow-and-knee crawl under the prone root tilt the rig already sets;
  * HR_tr_hang (loop), HR_tr_shimmy (loop), HR_tr_climb_up (u = 0..1 over the climb), HR_tr_climb (loop), HR_tr_mantle
    (u = 0..1): ledges and walls;
  * HR_ST_petrify: the white flash, the body thrown back with an arm up against the light; the stone keeps this pose.
Channel signs (from the rig): SpineX/HeadX negative tips forward; ThLX/ThRX positive lifts the thigh forward; Kn negative
bends; ShLX/ShRX positive raises the arm forward (3.0 = straight up); ShLZ negative / ShRZ positive take the arm out to the
side; SpineZ negative leans right; HipDrop negative lowers the hips; root_rx negative pitches the whole body forward,
root_rz negative tips it right. Crouch hips drop 0.36 m (Constants.HumanCrouchDrop).
Safe to run twice (clips carry "pass": "1213b").  Run: python3 -I clip_set_1213b.py <game repo>/data/anim/rig_clips.json"""
import json, sys

P = sys.argv[1]
D = json.load(open(P))
clips = {c['name']: c for c in D['clips']}

STAND = dict(HipsX=0.0, SpineX=-0.01, SpineY=0.0, ChestX=0.0, HeadX=0.02, HeadY=0.0, ShLX=0.05, ShLZ=-0.1, ShRX=0.05, ShRZ=0.1,
             ElL=0.2, ElR=0.18, ThLX=0.02, ThLZ=-0.02, ThRX=-0.02, ThRZ=0.02, KnL=-0.06, KnR=-0.06, HipDrop=-0.01, SpineZ=0.0)
UPPER = ('SpineX', 'SpineY', 'ChestX', 'HeadX', 'HeadY', 'ShLX', 'ShLZ', 'ShRX', 'ShRZ', 'ElL', 'ElR', 'SpineZ', 'HipDrop')


def full(**v):
    d = dict(STAND); d.update(v); return d


def upper(**v):
    d = {k: STAND[k] for k in UPPER}; d.update(v); return d


def key(u, v, **root):
    k = {'u': u, 'v': v}
    k.update(root)
    return k


def mirror(v):
    """Left-right mirror of a pose (L and R swap; side and twist channels flip)."""
    m = dict(v)
    for a, b in (('ShLX', 'ShRX'), ('ElL', 'ElR'), ('ThLX', 'ThRX'), ('KnL', 'KnR')):
        if a in v or b in v:
            m[a], m[b] = v.get(b, STAND[b]), v.get(a, STAND[a])
    if 'ShLZ' in v or 'ShRZ' in v:
        m['ShLZ'], m['ShRZ'] = -v.get('ShRZ', STAND['ShRZ']), -v.get('ShLZ', STAND['ShLZ'])
    if 'ThLZ' in v or 'ThRZ' in v:
        m['ThLZ'], m['ThRZ'] = -v.get('ThRZ', STAND['ThRZ']), -v.get('ThLZ', STAND['ThLZ'])
    for ch in ('SpineY', 'HeadY', 'SpineZ'):
        if ch in v: m[ch] = -v[ch]
    return m


def mirror_clip(c, name, note):
    keys = []
    for k in c['keys']:
        nk = dict(k); nk['v'] = mirror(k['v'])
        if 'root_rz' in k: nk['root_rz'] = -k['root_rz']
        keys.append(nk)
    return dict(name=name, unit=c['unit'], loop=c.get('loop', False), note=note, keys=keys)


NEW = []
# ---- landing impact ----
NEW.append(dict(name='HR_loco_land_hard', unit='time', loop=False,
                note='12/13 clip set 2: a long fall: knees fold deep, right hand to the ground, head up, then rise', keys=[
    key(0.0, full(ThLX=0.95, KnL=-1.75, ThRX=0.7, KnR=-1.45, ThLZ=-0.12, ThRZ=0.1, SpineX=-0.55, HeadX=0.45, ShLX=0.2, ShLZ=-0.55,
                  ElL=0.5, ShRX=0.9, ShRZ=0.25, ElR=0.25, HipDrop=-0.34)),
    key(0.16, full(ThLX=1.05, KnL=-1.9, ThRX=0.8, KnR=-1.6, ThLZ=-0.12, ThRZ=0.1, SpineX=-0.62, HeadX=0.5, ShLX=0.25, ShLZ=-0.6,
                   ElL=0.55, ShRX=1.0, ShRZ=0.25, ElR=0.2, HipDrop=-0.38)),
    key(0.45, full(ThLX=0.45, KnL=-0.85, ThRX=0.35, KnR=-0.7, SpineX=-0.25, HeadX=0.18, ShLX=0.15, ShLZ=-0.25, ElL=0.35,
                   ShRX=0.35, ShRZ=0.15, ElR=0.3, HipDrop=-0.12)),
    key(0.75, full())]))

# ---- dodge (0.28 s slide): forward = low shoulder roll, back = hop, sides = slip ----
NEW.append(dict(name='HR_mv_dodge_F', unit='time', loop=False,
                note='12/13 clip set 2: dodge forward, tucked over the lead shoulder', keys=[
    key(0.0, full(SpineX=-0.5, HeadX=0.2, ThLX=0.9, KnL=-1.4, ThRX=0.2, KnR=-0.9, ShLX=0.9, ShRX=1.1, ElL=1.2, ElR=1.3, ShLZ=-0.2,
                  ShRZ=0.25, HipDrop=-0.2, SpineY=0.25), root_rx=-0.2, root_y=0.0),
    key(0.12, full(SpineX=-0.8, HeadX=0.15, ThLX=1.35, KnL=-2.0, ThRX=0.9, KnR=-1.7, ShLX=1.2, ShRX=1.4, ElL=1.5, ElR=1.5,
                   ShLZ=-0.15, ShRZ=0.2, HipDrop=-0.32, SpineY=0.35, SpineZ=-0.15), root_rx=-0.32, root_rz=-0.12, root_y=-0.06),
    key(0.22, full(SpineX=-0.7, HeadX=0.3, ThLX=1.2, KnL=-1.9, ThRX=0.6, KnR=-1.3, ShLX=0.7, ShRX=0.9, ElL=1.2, ElR=1.1,
                   ShLZ=-0.35, ShRZ=0.35, HipDrop=-0.32, SpineY=0.1), root_rx=-0.3, root_y=-0.08),
    key(0.28, full(SpineX=-0.35, HeadX=0.2, ThLX=0.7, KnL=-1.2, ThRX=0.15, KnR=-0.6, ShLX=0.45, ShRX=0.6, ElL=0.8, ElR=0.8,
                   ShLZ=-0.3, ShRZ=0.3, HipDrop=-0.18), root_rx=0.0, root_y=0.0)]))
NEW.append(dict(name='HR_mv_dodge_B', unit='time', loop=False,
                note='12/13 clip set 2: dodge back, a low hop with the guard up', keys=[
    key(0.0, full(SpineX=-0.25, HeadX=0.2, ThLX=0.5, KnL=-1.0, ThRX=0.45, KnR=-0.9, ShLX=1.0, ShRX=1.1, ElL=1.5, ElR=1.5, HipDrop=-0.16)),
    key(0.12, full(SpineX=-0.15, HeadX=0.15, ThLX=0.85, KnL=-1.3, ThRX=0.2, KnR=-0.5, ShLX=1.1, ShRX=1.2, ElL=1.6, ElR=1.5,
                   ShLZ=-0.3, ShRZ=0.3, HipDrop=-0.06), root_rx=0.12, root_y=0.05),
    key(0.28, full(SpineX=-0.3, HeadX=0.2, ThLX=0.55, KnL=-1.05, ThRX=-0.15, KnR=-0.6, ShLX=0.9, ShRX=1.0, ElL=1.4, ElR=1.4,
                   ShLZ=-0.25, ShRZ=0.25, HipDrop=-0.2), root_rx=0.0, root_y=0.0)]))
dR = dict(name='HR_mv_dodge_R', unit='time', loop=False,
          note='12/13 clip set 2: dodge right, a low slip off the line, lead leg reaching', keys=[
    key(0.0, full(SpineX=-0.3, HeadX=0.15, SpineZ=-0.15, ThLX=0.35, KnL=-0.9, ThRX=0.3, ThRZ=0.35, KnR=-0.6, ShLX=0.8, ShRX=0.6,
                  ElL=1.3, ElR=0.9, ShLZ=-0.2, ShRZ=0.55, HipDrop=-0.15, SpineY=-0.15)),
    key(0.12, full(SpineX=-0.45, HeadX=0.3, SpineZ=-0.3, ThLX=0.55, KnL=-1.3, ThLZ=-0.25, ThRX=0.25, ThRZ=0.55, KnR=-0.5,
                   ShLX=1.0, ShRX=0.4, ElL=1.5, ElR=0.6, ShLZ=-0.15, ShRZ=0.85, HipDrop=-0.3, SpineY=-0.25),
        root_rz=-0.3, root_y=-0.06),
    key(0.28, full(SpineX=-0.3, HeadX=0.2, SpineZ=-0.1, ThLX=0.4, KnL=-1.0, ThRX=0.35, ThRZ=0.2, KnR=-0.9, ShLX=0.7, ShRX=0.5,
                   ElL=1.2, ElR=0.8, ShLZ=-0.2, ShRZ=0.4, HipDrop=-0.18), root_rz=0.0, root_y=0.0)])
NEW.append(dR)
NEW.append(mirror_clip(dR, 'HR_mv_dodge_L', '12/13 clip set 2: dodge left (mirror of the right slip)'))

# ---- hit reacts: flinch away from the blow (played at a fading weight) ----
hF = dict(name='HR_hit_F', unit='time', loop=False,
          note='12/13 clip set 2: hit from the front: trunk snaps back, chin up, a half step back', keys=[
    key(0.0, upper(SpineX=0.05, HeadX=0.05, ShLX=0.3, ShRX=0.35, ElL=0.8, ElR=0.8, HipDrop=-0.03)),
    key(0.08, upper(SpineX=0.32, ChestX=0.1, HeadX=0.3, ShLX=0.45, ShRX=0.5, ShLZ=-0.4, ShRZ=0.45, ElL=1.0, ElR=0.95, HipDrop=-0.07)),
    key(0.22, upper(SpineX=0.12, HeadX=0.05, ShLX=0.4, ShRX=0.45, ShLZ=-0.25, ShRZ=0.3, ElL=0.9, ElR=0.9, HipDrop=-0.05)),
    key(0.4, upper())])
hB = dict(name='HR_hit_B', unit='time', loop=False,
          note='12/13 clip set 2: hit from behind: pitched forward, shoulders hunch, head whips', keys=[
    key(0.0, upper(SpineX=-0.1, HeadX=0.0, HipDrop=-0.03)),
    key(0.08, upper(SpineX=-0.45, ChestX=-0.1, HeadX=0.25, ShLX=-0.35, ShRX=-0.3, ShLZ=-0.3, ShRZ=0.3, ElL=0.5, ElR=0.5, HipDrop=-0.08)),
    key(0.22, upper(SpineX=-0.2, HeadX=0.1, ShLX=-0.1, ShRX=-0.05, ElL=0.35, ElR=0.35, HipDrop=-0.05)),
    key(0.4, upper())])
hR = dict(name='HR_hit_R', unit='time', loop=False,
          note='12/13 clip set 2: hit from the right: folds left around the blow, right arm pulls in', keys=[
    key(0.0, upper(SpineZ=0.08, SpineY=0.1, HipDrop=-0.03)),
    key(0.08, upper(SpineZ=0.3, SpineY=0.3, SpineX=-0.12, HeadX=0.1, HeadY=-0.2, ShRX=0.55, ShRZ=-0.05, ElR=1.4, ShLZ=-0.55,
                    ElL=0.5, HipDrop=-0.07)),
    key(0.22, upper(SpineZ=0.12, SpineY=0.12, SpineX=-0.05, ShRX=0.3, ElR=0.9, ShLZ=-0.3, HipDrop=-0.04)),
    key(0.4, upper())])
NEW += [hF, hB, hR, mirror_clip(hR, 'HR_hit_L', '12/13 clip set 2: hit from the left (mirror)')]
NEW.append(dict(name='HR_hit_stagger', unit='time', loop=True,
                note='12/13 clip set 2: a heavy hit or stun: knees soft, trunk rocking, arms loose and low', keys=[
    key(0.0, full(SpineX=0.15, HeadX=-0.25, SpineZ=0.12, ThLX=0.3, KnL=-0.55, ThRX=0.15, KnR=-0.4, ShLX=0.2, ShRX=0.1, ShLZ=-0.45,
                  ShRZ=0.4, ElL=0.4, ElR=0.5, HipDrop=-0.1)),
    key(0.4, full(SpineX=0.05, HeadX=-0.35, SpineZ=-0.14, ThLX=0.15, KnL=-0.4, ThRX=0.35, KnR=-0.6, ShLX=0.1, ShRX=0.25, ShLZ=-0.4,
                  ShRZ=0.5, ElL=0.5, ElR=0.4, HipDrop=-0.12)),
    key(0.8, full(SpineX=0.15, HeadX=-0.25, SpineZ=0.12, ThLX=0.3, KnL=-0.55, ThRX=0.15, KnR=-0.4, ShLX=0.2, ShRX=0.1, ShLZ=-0.45,
                  ShRZ=0.4, ElL=0.4, ElR=0.5, HipDrop=-0.1))]))

# ---- crouch, crouch walk, crawl ----
CD = -0.36
NEW.append(dict(name='HR_loco_crouch', unit='time', loop=True,
                note='12/13 clip set 2: crouched still: weight on the balls of the feet, one knee lower, hands ready', keys=[
    key(0.0, full(ThLX=1.15, KnL=-1.9, ThRX=0.9, KnR=-1.65, ThLZ=-0.1, ThRZ=0.12, SpineX=-0.5, HeadX=0.4, ShLX=0.55, ShRX=0.45,
                  ShLZ=-0.2, ShRZ=0.2, ElL=0.9, ElR=0.8, HipDrop=CD, ChestX=0.0)),
    key(1.6, full(ThLX=1.15, KnL=-1.9, ThRX=0.9, KnR=-1.65, ThLZ=-0.1, ThRZ=0.12, SpineX=-0.47, HeadX=0.36, ShLX=0.57, ShRX=0.47,
                  ShLZ=-0.2, ShRZ=0.2, ElL=0.9, ElR=0.8, HipDrop=CD - 0.01, ChestX=0.03, HeadY=0.12)),
    key(3.2, full(ThLX=1.15, KnL=-1.9, ThRX=0.9, KnR=-1.65, ThLZ=-0.1, ThRZ=0.12, SpineX=-0.5, HeadX=0.4, ShLX=0.55, ShRX=0.45,
                  ShLZ=-0.2, ShRZ=0.2, ElL=0.9, ElR=0.8, HipDrop=CD, ChestX=0.0))]))


def sneak(ph):
    import math
    s, c = math.sin(ph * math.tau), math.cos(ph * math.tau)
    a = 0.38
    return full(ThLX=round(1.05 + s * a, 3), ThRX=round(1.05 - s * a, 3),
                KnL=round(-1.75 - max(0.0, c) * 0.45, 3), KnR=round(-1.75 - max(0.0, -c) * 0.45, 3),
                ShLX=round(0.5 - s * 0.18, 3), ShRX=round(0.5 + s * 0.18, 3), ShLZ=-0.22, ShRZ=0.22, ElL=0.95, ElR=0.95,
                SpineX=-0.52, HeadX=0.4, SpineY=round(-s * 0.08, 3), SpineZ=round(s * 0.04, 3),
                HipDrop=round(CD - abs(c) * 0.025, 3))


NEW.append(dict(name='HR_loco_crouch_walk', unit='cycle', loop=True,
                note='12/13 clip set 2: sneaking: long low steps, hips level, arms close', keys=[
    key(round(i / 8, 3), sneak(i / 8)) for i in range(9)]))


def crawl(ph):
    import math
    s = math.sin(ph * math.tau)
    return dict(ShLX=round(2.6 + s * 0.45, 3), ShRX=round(2.6 - s * 0.45, 3), ElL=round(1.0 - s * 0.35, 3), ElR=round(1.0 + s * 0.35, 3),
                ShLZ=-0.35, ShRZ=0.35, ThLX=round(0.2 - s * 0.45, 3), ThRX=round(0.2 + s * 0.45, 3),
                KnL=round(-0.5 + min(0.0, s) * 0.7, 3), KnR=round(-0.5 - max(0.0, s) * 0.7, 3), ThLZ=-0.25, ThRZ=0.25,
                SpineZ=round(s * 0.08, 3), SpineY=round(s * 0.1, 3))


NEW.append(dict(name='HR_loco_crawl', unit='cycle', loop=True,
                note='12/13 clip set 2: prone crawl: elbow and opposite knee pull together (joints only; the rig keeps the root)',
                keys=[key(round(i / 8, 3), crawl(i / 8)) for i in range(9)]))

# ---- ledges and walls ----
HANG = full(ShLX=3.0, ShRX=3.0, ShLZ=-0.18, ShRZ=0.18, ElL=0.2, ElR=0.2, ThLX=0.12, ThRX=0.05, KnL=-0.3, KnR=-0.2, HeadX=0.25,
            SpineX=0.05, HipDrop=0.0)
NEW.append(dict(name='HR_tr_hang', unit='time', loop=True,
                note='12/13 clip set 2: hanging from a lip: arms long, shoulders working, legs drifting', keys=[
    key(0.0, HANG),
    key(1.2, dict(HANG, ElL=0.3, ElR=0.26, ThLX=0.18, ThRX=0.0, KnL=-0.38, KnR=-0.25, SpineZ=0.03)),
    key(2.4, HANG)]))
NEW.append(dict(name='HR_tr_shimmy', unit='time', loop=True,
                note='12/13 clip set 2: shimmy: hand over hand, hips swinging under', keys=[
    key(0.0, dict(HANG, ShLX=3.05, ShLZ=-0.4, ElL=0.15, ShRZ=0.05, ElR=0.45, SpineZ=0.08, ThLX=0.25, ThRX=-0.05, ThLZ=-0.15)),
    key(0.35, dict(HANG, ShRX=3.05, ShRZ=0.4, ElR=0.15, ShLZ=-0.05, ElL=0.45, SpineZ=-0.08, ThRX=0.25, ThLX=-0.05, ThRZ=0.15)),
    key(0.7, dict(HANG, ShLX=3.05, ShLZ=-0.4, ElL=0.15, ShRZ=0.05, ElR=0.45, SpineZ=0.08, ThLX=0.25, ThRX=-0.05, ThLZ=-0.15))]))
NEW.append(dict(name='HR_tr_climb_up', unit='time', loop=False,
                note='12/13 clip set 2: hang to standing on top (u 0..1 over Constants.ClimbUpSeconds): pull, elbows over, knee up, stand',
                keys=[
    key(0.0, dict(HANG, ElL=1.2, ElR=1.2, ShLX=2.6, ShRX=2.6, ThLX=0.3, KnL=-0.6)),
    key(0.35, full(ShLX=1.4, ShRX=1.4, ElL=2.0, ElR=2.0, ShLZ=-0.45, ShRZ=0.45, SpineX=-0.4, HeadX=0.35, ThLX=1.0, KnL=-1.8,
                   ThRX=0.1, KnR=-0.4)),
    key(0.7, full(ShLX=0.6, ShRX=0.5, ElL=1.0, ElR=1.0, SpineX=-0.45, HeadX=0.3, ThLX=1.3, KnL=-1.8, ThRX=0.5, KnR=-1.2,
                  HipDrop=-0.15)),
    key(1.0, full(SpineX=-0.12, HeadX=0.1, ThLX=0.3, KnL=-0.5, ThRX=0.1, KnR=-0.3, HipDrop=-0.06))]))
NEW.append(dict(name='HR_tr_climb', unit='time', loop=True,
                note='12/13 clip set 2: climbing a wall: opposite hand and foot reach together', keys=[
    key(0.0, full(ShLX=2.9, ShRX=2.2, ElL=0.35, ElR=1.2, ShLZ=-0.15, ShRZ=0.3, ThLX=0.3, KnL=-0.6, ThRX=1.05, KnR=-1.6,
                  SpineX=-0.1, HeadX=0.35, SpineZ=0.05)),
    key(0.45, full(ShLX=2.2, ShRX=2.9, ElL=1.2, ElR=0.35, ShLZ=-0.3, ShRZ=0.15, ThLX=1.05, KnL=-1.6, ThRX=0.3, KnR=-0.6,
                   SpineX=-0.1, HeadX=0.35, SpineZ=-0.05)),
    key(0.9, full(ShLX=2.9, ShRX=2.2, ElL=0.35, ElR=1.2, ShLZ=-0.15, ShRZ=0.3, ThLX=0.3, KnL=-0.6, ThRX=1.05, KnR=-1.6,
                  SpineX=-0.1, HeadX=0.35, SpineZ=0.05))]))
NEW.append(dict(name='HR_tr_mantle', unit='time', loop=False,
                note='12/13 clip set 2: mantle (u 0..1): hands plant, body vaults over them, legs tuck through', keys=[
    key(0.0, full(ShLX=2.4, ShRX=2.4, ElL=0.6, ElR=0.6, ShLZ=-0.3, ShRZ=0.3, SpineX=-0.2, HeadX=0.3, ThLX=0.4, KnL=-0.8,
                  ThRX=0.2, KnR=-0.5)),
    key(0.45, full(ShLX=0.9, ShRX=0.9, ElL=0.3, ElR=0.3, ShLZ=-0.5, ShRZ=0.5, SpineX=-0.6, HeadX=0.45, ThLX=1.4, KnL=-2.0,
                   ThRX=1.2, KnR=-1.9, HipDrop=-0.1)),
    key(1.0, full(SpineX=-0.25, HeadX=0.15, ThLX=0.6, KnL=-1.0, ThRX=0.3, KnR=-0.6, ShLX=0.35, ShRX=0.3, ElL=0.6, ElR=0.6,
                  HipDrop=-0.12))]))

# ---- the stone ----
NEW.append(dict(name='HR_ST_petrify', unit='time', loop=False,
                note='12/13 clip set 2: the white flash: thrown back, left forearm up against the light, right hand flung out; the stone keeps it',
                keys=[
    key(0.0, full(SpineX=0.05, HeadX=0.1, ShLX=0.6, ElL=1.0, ShRX=0.2, ShRZ=0.3)),
    key(0.12, full(SpineX=0.3, ChestX=0.12, HeadX=0.45, HeadY=-0.35, ShLX=2.1, ShLZ=0.15, ElL=1.75, ShRX=-0.35, ShRZ=0.75, ElR=0.35,
                   ThLX=0.3, KnL=-0.45, ThRX=-0.25, KnR=-0.2, ThLZ=-0.08, ThRZ=0.1, SpineY=0.2, HipDrop=-0.06)),
    key(0.25, full(SpineX=0.25, ChestX=0.1, HeadX=0.38, HeadY=-0.3, ShLX=2.0, ShLZ=0.12, ElL=1.7, ShRX=-0.3, ShRZ=0.7, ElR=0.3,
                   ThLX=0.28, KnL=-0.42, ThRX=-0.22, KnR=-0.2, ThLZ=-0.08, ThRZ=0.1, SpineY=0.18, HipDrop=-0.06))]))

for c in NEW:
    c['pass'] = '1213b'
    if c['name'] in clips:
        clips[c['name']].clear(); clips[c['name']].update(c)
    else:
        D['clips'].append(c); clips[c['name']] = c

json.dump(D, open(P, 'w'), indent=1)
print('clips', len(D['clips']), 'clip set 2:', len(NEW))
