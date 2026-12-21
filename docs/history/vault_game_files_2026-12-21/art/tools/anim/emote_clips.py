"""Remiris co-op Signals emotes (DRAFT, art thread, 2026-12-04): HR_EM_<id> clips for the game's own HumanRig.

The co-op thread's wheel ("Signals", Oriid 12/03) plays these through CoopInteract.ClipPlayer -> HumanRig.PlayEmote.
Its code poses stay as the fallback when a clip is missing.

All clips are unit 'time' (seconds from the emote's start), root motion off (the body never travels; only 'root_y'
lifts or lowers the whole body: the cheer hop and sitting down).
Extra fields (read by HumanRigClips.cs):
  upper      true = upper body only (replies): the legs keep the rig's own pose.
  loop_from  seconds: once past the end, loop from here to the end (an intro, then a held loop: sit, the pair offers).
  pair       paired emotes: partner distance (m) and facing ('face' = toward each other, 'away' = back to back).
  root_y     per key: body height offset (m).
Rig signs as in rig_clips.py: shoulder X + raises the arm forward/up (2.8 = straight up), right shoulder Z + / left Z -
lifts it out to the side, elbow + bends, thigh X + forward, knee - bends, spine X - leans forward, head X + looks down,
head Y + turns left, spine Z + leans left, hip drop - lowers the hips. The partner stands in front (-Z, the rig's face).
"""
import math

UPPER = {'SpineX', 'SpineY', 'ChestX', 'HeadX', 'HeadY', 'ShLX', 'ShLZ', 'ShRX', 'ShRZ', 'ElL', 'ElR', 'SpineZ'}

# standing, relaxed (close to HR_loco_idle's rest)
N = {'HipsX': 0., 'SpineX': -.01, 'SpineY': 0., 'ChestX': 0., 'HeadX': .02, 'HeadY': 0., 'ShLX': .05, 'ShLZ': -.1,
     'ShRX': .05, 'ShRZ': .1, 'ElL': .2, 'ElR': .18, 'ThLX': .02, 'ThLZ': -.02, 'ThRX': -.02, 'ThRZ': .02,
     'KnL': -.06, 'KnR': -.06, 'HipDrop': -.01, 'SpineZ': 0.}
NU = {k: v for k, v in N.items() if k in UPPER}


def p(base=None, **k):
    d = dict(N if base is None else base)
    d.update(k)
    return d


def u(base=None, **k):
    """An upper-body-only pose (replies)."""
    d = dict(NU if base is None else base)
    d.update(k)
    return {n: v for n, v in d.items() if n in UPPER}


def em(name, length, keys, loop=False, loop_from=None, upper=False, events=None, pair=None, note=''):
    c = {'name': 'HR_EM_' + name, 'unit': 'time', 'loop': loop, 'length': length, 'keys': []}
    for k in keys:
        t, pose = k[0], k[1]
        key = {'u': round(t, 4), 'v': {n: round(v, 4) for n, v in pose.items()}}
        if len(k) > 2: key['root_y'] = round(k[2], 4)
        c['keys'].append(key)
    if upper: c['upper'] = True
    if loop_from is not None: c['loop_from'] = loop_from
    if events: c['events'] = events
    if pair: c['pair'] = pair
    if note: c['note'] = note
    return c


def roots(keys):
    """A clip that keys root_y anywhere keys it everywhere (0 = standing)."""
    if any(len(k) > 2 for k in keys):
        return [k if len(k) > 2 else (k[0], k[1], 0.) for k in keys]
    return keys


# ------------------------------------------------------------------ solo emotes (2.4 s, CoopTuning.EmoteTime)
def wave():
    up = p(ShRX=2.55, ShRZ=.35, ElR=.6, HeadX=-.08, SpineZ=.05, HeadY=.05, KnR=-.12, ThRZ=.04)
    keys = [(0, N), (.32, up)]
    t = .32
    for i in range(5):   # the forearm swings side to side from the elbow
        t += .26
        keys.append((t, p(up, ShRZ=.62 if i % 2 == 0 else .14, ElR=.85 if i % 2 == 0 else .45)))
    keys += [(1.95, p(up, ShRZ=.3, ElR=.55)), (2.4, N)]
    return em('wave', 2.4, keys, note='right hand up, forearm waves five times from the elbow')


def bow():
    hand = dict(ShRX=.95, ShRZ=-.4, ElR=2.25, ShLX=-.35, ShLZ=-.12, ElL=.15)   # right fist to the heart, left arm back
    keys = [(0, N), (.35, p(SpineX=.04, HeadX=-.04, ThLX=0., ThRX=0., ThLZ=0., ThRZ=0., **hand)),
            (.95, p(SpineX=-.78, HeadX=.32, ChestX=-.04, KnL=-.1, KnR=-.1, **hand)),
            (1.45, p(SpineX=-.8, HeadX=.36, ChestX=-.04, KnL=-.1, KnR=-.1, **hand)),
            (1.95, p(SpineX=.02, HeadX=0., **hand)), (2.4, N)]
    return em('bow', 2.4, keys, note='courtly bow from the waist, right fist to the heart')


def cheer():
    crouch = p(KnL=-.55, KnR=-.55, ThLX=.35, ThRX=.35, HipDrop=-.14, SpineX=-.25, ShLX=-.3, ShRX=-.3, ElL=.5, ElR=.5, HeadX=.1)
    up = p(ShLX=2.9, ShRX=2.9, ShLZ=-.42, ShRZ=.42, ElL=.25, ElR=.25, HeadX=-.38, SpineX=.12, ChestX=-.06)
    pump = p(up, ShLX=2.55, ShRX=2.55, ElL=1.05, ElR=1.05)
    keys = [(0, N, 0.), (.25, crouch, -.06), (.48, up, .13), (.68, p(up, KnL=-.25, KnR=-.25), 0.), (.9, pump, 0.), (1.1, up, 0.),
            (1.3, pump, 0.), (1.5, up, 0.), (1.95, p(N, ShLX=.6, ShRX=.6, ElL=.8, ElR=.8, HeadX=-.1), 0.), (2.4, N, 0.)]
    return em('cheer', 2.4, keys, note='crouch, hop with both arms up, two fist pumps')


def laugh():
    belly = dict(ShLX=.15, ShRX=.15, ShLZ=-.2, ShRZ=.2, ElL=1.45, ElR=1.45)
    keys = [(0, N), (.3, p(SpineX=.16, HeadX=-.42, **belly))]
    t = .3
    for i in range(8):   # the chest shakes with the laugh
        t += .14
        keys.append((t, p(SpineX=.1 if i % 2 == 0 else .2, HeadX=-.3 if i % 2 == 0 else -.46, ChestX=.03 if i % 2 == 0 else -.02, **belly)))
    keys += [(1.75, p(SpineX=-.3, HeadX=.12, KnL=-.15, KnR=-.15, **belly)), (2.05, p(SpineX=-.22, HeadX=.06, **belly)), (2.4, N)]
    return em('laugh', 2.4, keys, note='head back, shoulders shaking, hands at the belly, doubles over at the end')


def shrug():
    s = p(ShLX=.35, ShRX=.35, ShLZ=-.55, ShRZ=.55, ElL=1.6, ElR=1.6, SpineZ=.08, HeadY=.16, HeadX=-.05, ChestX=-.08, ThLZ=-.05)
    keys = [(0, N), (.35, s), (.55, p(s, ShLZ=-.62, ShRZ=.62)), (1.15, p(s, ShLZ=-.5, ShRZ=.5)), (1.6, p(N, ElL=.6, ElR=.6)), (2.4, N)]
    return em('shrug', 2.4, keys, note='shoulders up, forearms out, palms up, head tilts')


def point():
    pt = p(ShRX=1.55, ShRZ=.05, ElR=.02, SpineY=-.15, HeadX=-.05, ShLX=.15, ElL=.35, ThRX=.12, KnR=-.12)
    keys = [(0, N), (.22, p(pt, ShRX=1.7)), (.32, pt), (1.2, pt)]
    return em('point', 1.2, keys, note='the ping: a straight arm at the mark (CoopInteract stops it at 1.2 s)')


def salute():
    s = p(ShRX=.95, ShRZ=-.55, ElR=2.45, SpineX=.06, HeadX=-.06, ChestX=-.05, ThLZ=0., ThRZ=0., KnL=0., KnR=0.)
    keys = [(0, N), (.3, s), (.6, p(s, HeadX=.18)), (.95, s), (1.95, s), (2.4, N)]
    return em('salute', 2.4, keys, note="the Guard's salute: a fist to the chest, a short nod")


def sit():
    crouch = p(ThLX=.95, ThRX=.95, KnL=-1.55, KnR=-1.55, SpineX=-.32, ShLX=.6, ShRX=.6, ElL=.5, ElR=.5, HeadX=.05)
    reach = p(ThLX=1.25, ThRX=1.2, KnL=-.9, KnR=-1.0, SpineX=.05, ShLX=-.35, ShRX=-.35, ShLZ=-.25, ShRZ=.25, ElL=.2, ElR=.2)
    seated = p(ThLX=1.5, ThRX=1.45, KnL=-.25, KnR=-.55, ThLZ=-.08, ThRZ=.1, ShLX=-.45, ShRX=-.45, ShLZ=-.25, ShRZ=.25,
               ElL=.1, ElR=.1, SpineX=.25, HeadX=.1, HipDrop=0.)
    knee = p(seated, ThRX=1.75, KnR=-1.45, ShRX=.55, ShRZ=.15, ElR=.9, HeadY=-.25, SpineY=-.06)   # right knee drawn up, arm on it
    keys = [(0, N, 0.), (.35, crouch, -.32), (.7, reach, -.62), (1.0, seated, -.78),
            (2.0, p(seated, ChestX=.03, HeadY=.3), -.78), (3.0, p(seated, HeadY=-.1), -.78), (3.6, knee, -.78),
            (5.0, p(knee, HeadY=.15, ChestX=.03), -.78), (5.6, p(seated, HeadY=-.2), -.78), (7.0, seated, -.78)]
    return em('sit', 7.0, keys, loop_from=1.0, note='sits down on the ground, then rests: looks round, draws a knee up; loops from 1.0 s')


def sit_up():
    seated = sit()['keys'][3]
    crouch = p(ThLX=.95, ThRX=.95, KnL=-1.55, KnR=-1.55, SpineX=-.35, ShLX=.5, ShRX=.5, ElL=.4, ElR=.4)
    return em('sit_up', .9, [(0, p(**seated['v']), -.78), (.4, crouch, -.3), (.9, N, 0.)], note='gets up from HR_EM_sit')


# ------------------------------------------------------------------ replies and calls (upper body only)
def nod():
    keys = [(0, NU), (.18, u(HeadX=.3, SpineX=-.04)), (.36, u(HeadX=-.02)), (.54, u(HeadX=.26, SpineX=-.03)), (.75, u(HeadX=.02)), (1.4, NU)]
    return em('nod', 1.4, keys, upper=True, note='yes / thanks / trade done: two nods')


def shake():
    keys = [(0, NU)]
    for i, y in enumerate((.35, -.36, .3, -.26, .12)):
        keys.append((.15 + i * .2, u(HeadY=y, HeadX=.06)))
    keys.append((1.4, NU))
    return em('shake', 1.4, keys, upper=True, note='no: the head shakes')


def hang():
    slump = u(HeadX=.46, SpineX=-.14, ChestX=.1, ShLX=-.04, ShRX=-.04, ShLZ=-.04, ShRZ=.04, ElL=.12, ElR=.12)
    keys = [(0, NU), (.35, slump), (.7, u(slump, HeadY=.12)), (1.05, u(slump, HeadY=-.1)), (1.4, slump)]
    return em('hang', 1.4, keys, upper=True, note='sorry / left hanging: the head drops, shoulders slump')


def thumb():
    t = u(ShRX=.65, ShRZ=.15, ElR=1.35, HeadX=-.05, HeadY=.08)
    keys = [(0, NU), (.28, t), (.48, u(t, ShRX=.78, ElR=1.25)), (.66, t), (1.4, t)]
    return em('thumb', 1.4, keys, upper=True, note='well done: thumb up with a small pump')


def after_you():
    keys = [(0, NU), (.3, u(ShRX=.75, ShRZ=.2, ElR=.7)), (.7, u(ShRX=.55, ShRZ=.85, ElR=.25, SpineX=-.16, HeadX=.16)),
            (1.1, u(ShRX=.55, ShRZ=.8, ElR=.25, SpineX=-.1, HeadX=.08)), (1.4, u(ShRX=.3, ShRZ=.4, ElR=.3))]
    return em('after_you', 1.4, keys, upper=True, note='go on: an open-hand sweep to the side and a small bow')


def beckon():
    base = u(ShRX=1.15, ShRZ=.2, ElR=.3, HeadX=-.05, HeadY=.06)
    keys = [(0, NU), (.3, base)]
    for i in range(3):
        keys += [(.5 + i * .5, u(base, ElR=1.45, SpineX=.03)), (.75 + i * .5, base)]
    keys.append((2.4, base))
    return em('beckon', 2.4, keys, upper=True, note='come here: the forearm curls in three times')


def palm():
    o = u(ShRX=1.6, ShRZ=.1, ElR=.35, SpineX=-.04, HeadX=.08)
    keys = [(0, NU), (.3, o), (1.3, u(o, ShRX=1.52, ElR=.42, ChestX=.02)), (2.3, o)]
    return em('palm', 2.3, keys, upper=True, loop_from=.3, note='trade ask: an open palm held out (loops)')


# ------------------------------------------------------------------ paired emotes (the partner stands in front)
def offer(name, pose, sway, note):
    keys = [(0, N), (.35, pose), (1.35, p(pose, **sway)), (2.35, pose)]
    return em(name + '_offer', 2.35, keys, loop_from=.35, note=note + ' (loops while waiting for the partner)')


def high_five():
    ready = p(ShRX=2.4, ShRZ=.2, ElR=.95, HeadX=-.15, SpineX=-.04)
    reach = p(ShRX=2.95, ShRZ=.15, ElR=.25, SpineX=-.12, HeadX=-.2, ThLX=.28, KnL=-.22, KnR=-.12, HipDrop=-.03)
    hit = p(reach, ShRX=2.6, ElR=.18, SpineX=-.16)
    keys = [(0, ready), (.28, reach), (.38, hit), (.5, p(hit, ShRX=2.35, ElR=.55, SpineX=-.06)), (.9, p(N, ShRX=1.0, ElR=.45, HeadX=-.05)), (1.3, N)]
    return em('high_five', 1.3, keys, events={'hands_meet': .38}, pair={'gap': 1.05, 'facing': 'face'},
              note='a step in, palms meet overhead at 0.38 s')


def arm_clasp():
    grip = p(ShRX=1.4, ShRZ=-.12, ElR=.55, SpineX=-.08, ThLX=.22, KnL=-.18)
    keys = [(0, p(ShRX=1.3, ShRZ=.05, ElR=.4)), (.35, grip), (.6, p(grip, ShRX=1.5, ShLX=1.25, ShLZ=-.18, ElL=.95, HeadX=.28)),
            (.9, p(grip, ShRX=1.3, ShLX=1.3, ShLZ=-.2, ElL=.9, HeadX=.05)), (1.35, p(grip, ShLX=1.3, ShLZ=-.2, ElL=.9)),
            (1.65, p(N, ShRX=.9, ElR=.5)), (2.0, N)]
    return em('arm_clasp', 2.0, keys, events={'clasp': .35}, pair={'gap': .95, 'facing': 'face'},
              note="forearms clasp at 0.35 s, a pull in, left hand on the partner's shoulder, a nod")


def embrace():
    wrap = p(ShLX=1.35, ShRX=1.35, ShLZ=.35, ShRZ=-.35, ElL=1.25, ElR=1.25, SpineX=-.12, HeadY=.35, HeadX=.08, ThLX=.18, KnL=-.15)
    keys = [(0, p(ShLX=1.1, ShRX=1.1, ShLZ=-.55, ShRZ=.55, ElL=.3, ElR=.3)), (.4, wrap)]
    for i in range(3):   # three pats on the back with the right hand
        keys += [(.8 + i * .25, p(wrap, ElR=1.75)), (.92 + i * .25, wrap)]
    keys += [(1.65, p(N, ShLX=.8, ShRX=.8, ElL=.5, ElR=.5)), (2.0, N)]
    return em('embrace', 2.0, keys, events={'hold': .25}, pair={'gap': .5, 'facing': 'face'},
              note="arms around, heads to each one's left, three pats on the back")


def toast():
    keys = [(0, p(ShRX=1.0, ShRZ=.1, ElR=1.05)), (.4, p(ShRX=1.2, ShRZ=.06, ElR=.7, SpineX=-.06)), (.55, p(ShRX=1.28, ShRZ=.04, ElR=.6, SpineX=-.08)),
            (.75, p(ShRX=1.05, ShRZ=.1, ElR=1.0)), (1.05, p(ShRX=1.45, ShRZ=-.3, ElR=2.3, HeadX=-.45, SpineX=.1)),
            (1.9, p(ShRX=1.5, ShRZ=-.3, ElR=2.35, HeadX=-.5, SpineX=.12)), (2.25, p(ShRX=1.0, ElR=1.1, HeadX=0.)), (2.6, p(ShRX=.6, ElR=.8))]
    return em('toast', 2.6, keys, events={'clink': .55}, pair={'gap': .95, 'facing': 'face'},
              note='cups knock at 0.55 s, then a long drink')


def back_to_back():
    g = p(ShRX=1.25, ShRZ=.1, ElR=1.35, ShLX=.95, ElL=1.55, HipDrop=-.1, ThLX=.25, ThRX=-.12, KnL=-.35, KnR=-.25, SpineX=-.06)
    keys = [(0, N), (.3, g), (1.0, p(g, HeadY=.55, SpineY=.15)), (1.6, g), (2.2, p(g, HeadY=-.55, SpineY=-.15)), (3.0, g)]
    return em('back_to_back', 3.0, keys, events={'touch': .25}, pair={'gap': .55, 'facing': 'away'},
              note='guards up, backs together, looks over each shoulder in turn')


def emotes():
    out = [wave(), bow(), cheer(), laugh(), shrug(), point(), salute(), sit(), sit_up(),
           nod(), shake(), hang(), thumb(), after_you(), beckon(), palm(),
           offer('high_five', p(ShRX=2.65, ShRZ=.2, ElR=.45, HeadX=-.15), {'ShRZ': .3, 'SpineZ': .03}, 'a hand up, palm out'),
           offer('arm_clasp', p(ShRX=1.35, ShRZ=.05, ElR=.35, SpineX=-.04), {'ShRX': 1.42, 'ChestX': .02}, 'a forearm held out'),
           offer('embrace', p(ShLX=1.1, ShRX=1.1, ShLZ=-.6, ShRZ=.6, ElL=.3, ElR=.3, HeadX=-.1), {'ShLZ': -.66, 'ShRZ': .66, 'HeadX': -.14}, 'arms open'),
           offer('toast', p(ShRX=1.0, ShRZ=.1, ElR=1.05), {'ShRX': 1.08, 'ElR': .95, 'HeadY': .06}, 'a cup held out'),
           offer('back_to_back', p(ShRX=1.2, ElR=1.3, ShLX=.9, ElL=1.5, HeadX=-.1, ThLX=.18, KnL=-.25, KnR=-.2, HipDrop=-.06),
                 {'HeadY': .45, 'SpineY': .1}, 'guards up, looking back for the partner'),
           high_five(), arm_clasp(), embrace(), toast(), back_to_back()]
    for c in out:
        c['keys'] = roots([(k['u'], k['v'], k['root_y']) if 'root_y' in k else (k['u'], k['v']) for k in c['keys']])
        c['keys'] = [{'u': k[0], 'v': k[1], **({'root_y': k[2]} if len(k) > 2 else {})} for k in c['keys']]
        assert abs(c['keys'][-1]['u'] - c['length']) < 1e-6, c['name']
        if c.get('upper'): assert all(set(k['v']) <= UPPER for k in c['keys']), c['name']
    return out
