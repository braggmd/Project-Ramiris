"""Remiris story and idle clips (DRAFT, art thread, 2026-12-04) for the game's own HumanRig.

HR_ST_<id>: cutscene body language (kneeling, going down, looking up at the window, the nervous Stone Day queue...).
HR_ID_<id>: the AI thread's camp and town idles (sitting at a fire, sleeping, sheltering from weather, browsing a stall).
Played through HumanRig.PlayEmote (a PoseOverlay), the same way as the co-op Signals emotes (emote_clips.py), so every
field there works here: unit 'time', loop / loop_from, root_y per key. New here: root_rx / root_rz per key (radians,
pitch and roll of the whole figure about its feet) so a body can lie on the ground (sleeping, fallen).
Rig signs as in rig_clips.py: shoulder X + raises the arm forward/up, right shoulder Z + / left Z - lifts it out,
elbow + bends, thigh X + forward, knee - bends, spine X - leans forward, head X + looks down, head Y + turns left,
spine Z + leans left, hip drop - lowers the hips.
"""
import math
from emote_clips import N, p, roots


def clip(prefix, name, length, keys, loop=False, loop_from=None, note=''):
    c = {'name': f'HR_{prefix}_{name}', 'unit': 'time', 'loop': loop, 'length': length, 'keys': []}
    for k in keys:
        t, pose = k[0], k[1]
        key = {'u': round(t, 4), 'v': {n: round(v, 4) for n, v in pose.items()}}
        if len(k) > 2: key['root_y'] = round(k[2], 4)
        if len(k) > 3:
            rx, rz = k[3]
            if rx: key['root_rx'] = round(rx, 4)
            if rz: key['root_rz'] = round(rz, 4)
        c['keys'].append(key)
    if loop_from is not None: c['loop_from'] = loop_from
    if note: c['note'] = note
    return c


def breathe(base, t0, t1, n=3, chest=.03, head=None):
    """Held-pose breathing keys between t0 and t1 (a slow rise and fall of the chest, the head drifting)."""
    out = []
    for i in range(n + 1):
        t = t0 + (t1 - t0) * i / n
        d = dict(base[1]); d['ChestX'] = d.get('ChestX', 0) + (chest if i % 2 else 0)
        if head is not None: d['HeadY'] = d.get('HeadY', 0) + head * math.sin(i * 1.7)
        out.append((t, d) + tuple(base[2:]))
    return out


# ------------------------------------------------------------------ story (cutscenes)

KNEEL = p(ThRX=1.45, KnR=-1.55, ThLX=-.05, KnL=-1.75, ThLZ=-.05, ThRZ=.06, SpineX=-.18, HeadX=.35,
          ShLX=.2, ShRX=.55, ElR=.9, ElL=.3, ShLZ=-.12, ShRZ=.15, HipDrop=0.)


def kneel():
    crouch = p(ThRX=1.1, KnR=-1.3, ThLX=.3, KnL=-1.2, SpineX=-.25, HeadX=.2, ShRX=.5, ElR=.7)
    keys = [(0, N, 0.), (.5, crouch, -.3), (1.1, KNEEL, -.52)] + breathe((0, KNEEL, -.52), 1.1, 5.1, 4, head=.08)
    return clip('ST', 'kneel', 5.1, keys, loop_from=1.1, note='goes down on one knee, head bowed (oaths, the Stone Day touch, grief); holds')


def kneel_broken():
    heels = p(ThLX=1.55, ThRX=1.55, KnL=-2.6, KnR=-2.6, ThLZ=-.1, ThRZ=.1, SpineX=-.42, HeadX=.55, ChestX=-.05,
              ShLX=-.1, ShRX=-.1, ShLZ=-.05, ShRZ=.05, ElL=.25, ElR=.25, HipDrop=0.)
    keys = [(0, N, 0.), (.6, p(KNEEL, HeadX=.2), -.5), (1.4, heels, -.86)] + breathe((0, heels, -.86), 1.4, 6.4, 5, chest=.04)
    return clip('ST', 'kneel_broken', 6.4, keys, loop_from=1.4, note='a beaten foe sinks to both knees, sits back on its heels, head hanging')


def go_down():
    """Slowly, as if remembering how: knees, then a hand to the floor, then forward onto the side."""
    knees = p(ThLX=1.2, ThRX=1.25, KnL=-2.2, KnR=-2.2, SpineX=-.3, HeadX=.3, ShLX=.4, ShRX=.3, ElL=.4, ElR=.4)
    hand = p(knees, SpineX=-.85, ShLX=1.25, ElL=.1, ShRX=.6, HeadX=.4)
    side = p(ThLX=1.0, ThRX=.7, KnL=-1.3, KnR=-.9, SpineX=-.35, HeadX=.15, ShLX=1.4, ShLZ=-.2, ElL=.5, ShRX=.3, ElR=.6, SpineZ=.1)
    keys = [(0, N, 0., (0, 0)), (1.6, knees, -.62, (0, 0)), (2.8, hand, -.7, (0, 0)), (4.2, side, .12, (0, 1.45)),
            (6.0, p(side, ChestX=.02), .12, (0, 1.5)), (8.0, side, .12, (0, 1.5))]
    return clip('ST', 'go_down', 8.0, keys, loop_from=6.0, note='goes down slowly: to the knees, a hand to the floor, then over onto the side and still')


def look_up():
    up = p(HeadX=-.55, SpineX=.12, ChestX=-.06, ShLX=.12, ShRX=.12, ElL=.25, ElR=.25, KnL=-.08, KnR=-.08)
    keys = [(0, N), (1.2, up)] + breathe((0, up), 1.2, 6.0, 4, head=.06)
    return clip('ST', 'look_up', 6.0, keys, loop_from=1.2, note='looks up at something huge (the window, the false moon, the temple); holds')


def reach_glass():
    reach = p(ShRX=1.55, ShRZ=.05, ElR=.15, HeadX=-.08, SpineX=-.06, ThRX=.25, KnR=-.12, ShLX=.1, ElL=.35)
    keys = [(0, N), (1.0, p(reach, ShRX=1.2, ElR=.6)), (2.0, reach)] + breathe((0, reach), 2.0, 6.0, 3)
    return clip('ST', 'reach_glass', 6.0, keys, loop_from=2.0, note='a palm laid flat on the great window')


def wait_queue():
    a = p(ShLX=.35, ShRX=.35, ShLZ=.12, ShRZ=-.12, ElL=1.2, ElR=1.2, HeadX=.12)   # hands clasped in front
    b = p(a, ThLZ=-.06, ThRZ=-.02, SpineZ=.03, KnL=-.12, HeadY=.2)
    c = p(a, ThLZ=.02, ThRZ=.06, SpineZ=-.03, KnR=-.12, HeadX=.25, HeadY=-.1)
    keys = [(0, a), (1.5, b), (3.0, a), (4.0, p(a, HeadX=-.05, HeadY=.35)), (5.0, c), (6.5, a)]
    return clip('ST', 'wait_queue', 6.5, keys, loop=True, note='nervous in a line: hands clasped, weight shifting, glances ahead and down')


def address():
    a = p(ShRX=.9, ShRZ=.25, ElR=.6, HeadX=-.04, SpineX=.04)
    b = p(a, ShRX=1.15, ShRZ=.4, ElR=.25, HeadY=.15)
    keys = [(0, N), (.6, a), (1.4, b), (2.4, a), (3.2, p(a, ShRX=.7, HeadY=-.1)), (4.0, a)]
    return clip('ST', 'address', 4.0, keys, loop=True, note='a man of rank speaking: chin up, one open hand making the point')


def look_back():
    tw = p(SpineY=.55, HeadY=.9, ShLX=.15, ShRX=.12, ThLX=.08, KnL=-.12, HeadX=-.06)
    keys = [(0, N), (.25, p(N, HeadY=.4)), (.9, tw), (4.0, p(tw, HeadY=.95, ChestX=.03))]
    return clip('ST', 'look_back', 4.0, keys, loop_from=.9, note='turns at a sound behind: head and chest come round over the left shoulder')


def stand_still():
    keys = [(0, p(HeadX=.05)), (3.0, p(HeadX=.05, ChestX=.02)), (6.0, p(HeadX=.05))]
    return clip('ST', 'stand_still', 6.0, keys, loop=True, note='stands very still (a Warden whose strings are about to go, a watcher on a wall)')


def bow_head():
    keys = [(0, N), (1.0, p(HeadX=.5, SpineX=-.1, ShLX=.2, ShRX=.2, ShLZ=.1, ShRZ=-.1, ElL=1.0, ElR=1.0))]
    keys += breathe((0, keys[-1][1]), 1.0, 5.0, 3)
    return clip('ST', 'bow_head', 5.0, keys, loop_from=1.0, note='head bowed, hands folded: mourning, an ending, a promise')


# ------------------------------------------------------------------ idles (camp and town, for the AI thread)

SEAT = p(ThLX=1.5, ThRX=1.45, KnL=-.25, KnR=-.55, ThLZ=-.08, ThRZ=.1, SpineX=.12, HeadX=.12, HipDrop=0.)


def sit_fire():
    hands = p(SEAT, ThLX=1.65, ThRX=1.65, KnL=-1.6, KnR=-1.6, SpineX=-.25, ShLX=1.05, ShRX=1.05, ShLZ=.1, ShRZ=-.1, ElL=.55, ElR=.55, HeadX=.25)
    rub = p(hands, ShLZ=.16, ShRZ=-.16, ElL=.65, ElR=.65)
    crouch = p(ThLX=.95, ThRX=.95, KnL=-1.55, KnR=-1.55, SpineX=-.32, ShLX=.6, ShRX=.6, ElL=.5, ElR=.5)
    keys = [(0, N, 0.), (.4, crouch, -.32), (1.1, hands, -.78), (2.0, rub, -.78), (2.6, hands, -.78), (4.0, p(hands, HeadY=.3, HeadX=.1), -.78),
            (5.5, p(hands, ChestX=.03), -.78), (6.4, rub, -.78), (7.0, hands, -.78)]
    return clip('ID', 'sit_fire', 7.0, keys, loop_from=1.1, note='sits by a fire, knees up, hands held to the warmth, now and then rubbing them, looking round the camp')


def sleep():
    curl = p(ThLX=1.05, ThRX=.95, KnL=-1.4, KnR=-1.25, SpineX=-.35, HeadX=.3, ShLX=1.2, ShRX=.9, ElL=1.6, ElR=1.4, ShLZ=-.1, ShRZ=.15)
    crouch = p(ThLX=.95, ThRX=.95, KnL=-1.55, KnR=-1.55, SpineX=-.32, ShLX=.6, ShRX=.6, ElL=.5, ElR=.5)
    keys = [(0, N, 0., (0, 0)), (.6, crouch, -.4, (0, 0)), (1.6, curl, .14, (0, 1.52)),
            (3.6, p(curl, ChestX=.035), .14, (0, 1.52)), (5.6, curl, .14, (0, 1.52)), (7.6, p(curl, ChestX=.035, HeadX=.34), .14, (0, 1.52)), (9.6, curl, .14, (0, 1.52))]
    return clip('ID', 'sleep', 9.6, keys, loop_from=1.6, note='lies down on the side, curled, slow breathing (bedroll, camp, a doorway)')


def shelter():
    huddle = p(ThLX=1.3, ThRX=1.3, KnL=-2.3, KnR=-2.3, SpineX=-.55, HeadX=.45, ShLX=.95, ShRX=.95, ShLZ=.35, ShRZ=-.35, ElL=1.9, ElR=1.9, ChestX=-.05)
    keys = [(0, N, 0.), (.7, huddle, -.55), (2.0, p(huddle, ChestX=-.02), -.55), (3.0, p(huddle, HeadY=.3, HeadX=.35), -.55), (4.2, huddle, -.55),
            (5.0, p(huddle, ShLZ=.4, ShRZ=-.4, ElL=2.0, ElR=2.0), -.55), (6.0, huddle, -.55)]
    return clip('ID', 'shelter', 6.0, keys, loop_from=.7, note='crouched under cover from rain or snow, arms wrapped round, a glance out at the weather now and then')


def browse():
    look = p(SpineX=-.18, HeadX=.4, ShRX=.55, ElR=.7, ShLX=.15, ElL=.4, KnL=-.08)
    pick = p(look, ShRX=.95, ElR=.35, HeadX=.45)
    turn = p(look, ShRX=1.05, ShRZ=.05, ElR=1.2, HeadX=.2, HeadY=.15)   # turns it over in the hand
    keys = [(0, N), (.8, look), (2.0, p(look, HeadY=.25)), (2.8, pick), (3.6, turn), (5.0, p(turn, HeadY=-.1)), (5.8, look), (7.0, p(look, HeadY=-.2)), (8.0, N)]
    return clip('ID', 'browse', 8.0, keys, loop=True, note='at a stall: leans in, looks along the goods, picks one up and turns it over, puts it back')


def warm_hands():
    a = p(ShLX=1.0, ShRX=1.0, ShLZ=.12, ShRZ=-.12, ElL=.7, ElR=.7, SpineX=-.12, HeadX=.25, KnL=-.1, KnR=-.1)
    b = p(a, ShLZ=.18, ShRZ=-.18, ElL=.8, ElR=.8)
    keys = [(0, N), (.7, a), (1.4, b), (2.0, a), (2.6, b), (3.4, p(a, HeadY=.25)), (4.6, a), (5.4, N)]
    return clip('ID', 'warm_hands', 5.4, keys, loop=True, note='standing at a fire or brazier, hands out to the heat, rubbing them')


def lean_wait():
    lean = p(SpineZ=-.08, ThRZ=.1, ThLX=.15, KnL=-.2, ShLX=.3, ShLZ=.2, ElL=1.5, ShRX=.3, ShRZ=-.2, ElR=1.5, HeadX=.1)   # arms folded
    keys = [(0, N), (.8, lean), (3.0, p(lean, HeadY=.35)), (4.5, lean), (6.0, p(lean, HeadY=-.3, HeadX=.15)), (7.5, lean), (8.3, N)]
    return clip('ID', 'lean_wait', 8.3, keys, loop=True, note='waiting about town: weight on one leg, arms folded, watching people pass')


def story():
    out = [kneel(), kneel_broken(), go_down(), look_up(), reach_glass(), wait_queue(), address(), look_back(), stand_still(), bow_head(),
           sit_fire(), sleep(), shelter(), browse(), warm_hands(), lean_wait()]
    for c in out:
        assert abs(c['keys'][-1]['u'] - c['length']) < 1e-6, c['name']
        if any('root_y' in k for k in c['keys']): assert all('root_y' in k for k in c['keys']), c['name']
    return out
