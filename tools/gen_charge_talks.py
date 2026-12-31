#!/usr/bin/env python3
"""[DRAFT - Claude] 12/30: later talks remember how well a fight's charge came through (Story/Charges.cs).

Each row gives one later line two other wordings ("alts"): one for encounter.<id>.kept_whole (70% or more left) and one for
encounter.<id>.kept_hurt (under 40% left, or lost). In between, the line says what it always said.
Writes into data/dialogue/*.json in place, comments kept, and may be run again any time (it takes its own alts out first).
Run it after a talk generator, then tools/merge_dialogue_chains.py --check.

  python3 tools/gen_charge_talks.py           # write
  python3 tools/gen_charge_talks.py --check   # exit 1 if a file is out of date
"""
import json
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ROWS = [  # encounter, talk, node, whole, hurt
    ("enc_1_11", "a1_saiya_stall", "sell",
     "I've counted the cart twice and nothing's missing, which means I owe you, and I hate owing. So. Everything on this table is for sale, and today you may haggle. People in plain grey cloaks never do. Pick something.",
     "Half of this table was on the cart when it went over, so mind the splinters. It's all still for sale. That cloak is plain grey, which is clever, and the raiders found me anyway, which wasn't. Pick something."),
    ("enc_1_11", "a3_oath_saiya", "sworn",
     "Done. No refunds. You stood in front of my cart once, before you even knew what I charged. I'm writing this in the ledger where I keep the things I can't sell.",
     "Done. No refunds. You lost me most of a cart once and I still came to you with this, so think about what that says. I'm writing it in the ledger where I keep the things I can't sell."),
    ("enc_2_07", "a2_rhen_test", "ask",
     "Both windstriders came through that without a mark on them, and the whole camp has heard it from me twice. So I'll ask you before I ask anyone else. The city wants our grass for its winter herds. What do the Clans get, and don't tell me a letter.",
     "We buried what the Hunters left of the windstriders this morning. I don't say it to shame you. I say it so you know what a herd is worth here. The city wants our grass for its winter herds. What do the Clans get, and don't tell me a letter."),
    ("enc_2_08", "bs_hunt_almoner_ledger_call", "l",
     "My handler talked to you, and then he walked out on his own two feet. He's in my book. So are you.",
     "You broke my handler open and then you let him go to stone. I still have his name. I have yours as well."),
    ("enc_2_10", "a2_mender_sickbed", "lab",
     "The captives are already on the stair behind you, holding on to each other. Past the last of the Mender's flock, the digs open into a dark lab. Baltasar Ondrák bends over a cot, tending something that breathes too slowly.",
     "You leave the captives where they stopped, grey and still, until somebody can carry them up. Past the last of the Mender's flock, the digs open into a dark lab. Baltasar Ondrák bends over a cot, tending something that breathes too slowly."),
    ("enc_2_11", "a2_who_you_house", "rescue",
     "You leave the map on the table, between the good plates that came through without a chip, and take your coat. Past the Veinworks there's one set of cart tracks in the snow, and they stop at a hill with a door in its side.",
     "You leave the map on the one chair that still stands and take your coat. Past the Veinworks there's one set of cart tracks in the snow, and they stop at a hill with a door in its side."),
    ("enc_2_14", "ch3_after_spine", "wall",
     "The Spine gate stands scorched to the hinges. A knight in grey plate is watching the last families off the stair, every one of them walking. When she turns it is Dame Ysra Vale, her cloak thrown back, the seams of her armor lit faintly teal in the cold.",
     "The Spine gate stands scorched to the hinges. On the stair the Guard has put a blanket round each of the stone ones, and a knight in grey plate is tying the last knot herself. When she turns it is Dame Ysra Vale, the seams of her armor lit faintly teal in the cold."),
    ("enc_3_03", "a3_oath_kaelin", "sworn",
     "I'll keep the sound of you saying that. I'll put it next to the grove, when the birds came down and I never lost my place, because you were there. ...It rings clean. I'd hoped it would.",
     "I'll keep the sound of you saying that. I still can't hear the end of the memory from the grove. There's only wings where it should be. So come sooner, next time. ...It rings clean. I'd hoped it would."),
    ("enc_3_04", "a3_oath_lirael", "sworn",
     "Then it's planted. You kept that swarm off me long enough for the Wound to take the stitch, and I never once had to look up. Things that are promised grow best when nobody pokes them.",
     "Then it's planted. The Wound has a scar where I had to let go of it. It'll hold. So will this, if you don't dig it up to check on it."),
    ("enc_3_08_almoner", "a3_stand_varn", "after",
     "The fight is over. The people she held in front of her are standing with the others now, every one of them. What's left is the choice, and they are all waiting for you to make it.",
     "The fight is over. Between the tables stand the ones she held in front of her, gone to stone with their hands still up. What's left is the choice, and everyone who can still move is waiting for you to make it."),
    ("enc_3_09", "a3_first_king_scrap", "why",
     "Nobody knows. The page after it is blank. It's clean, as if he meant to come back and finish it. An hour ago I'd have said we'd never find out. But the shelves are standing, so now I can look.",
     "Nobody knows. The page after it is blank. There was a shelf of his letters that might have said. You can still smell it."),
    ("enc_3_10", "qd_hessa_captives", "n0",
     "You're the one from the packs' ground. We all came home, did they tell you? All of us. My neighbour has started setting your place at the table, and you don't even know where we live.",
     "You're the one from the packs' ground. They stood the others in the square till the thaw takes the stone off them. I bring a chair and sit with mine. Sit, if you like. You were the last face they saw that wasn't hers."),
    ("enc_4_04", "a4_between_doors_a", "go",
     "Come back and tell the city it was worth it. Start with the street by the drains. They all lived. They'll listen to you.",
     "Come back and tell the city it was worth it. Leave the street by the drains for last. There's nobody there to tell until somebody wakes them."),
    ("enc_pq_saiya", "qd_enc_pq_saiya_after", "n0",
     "Not a scratch on him. He went straight back to checking the valves, did you see that? He's shaking. ...Good. Let him shake. I want him awake for this.",
     "He's alive. Barely. Hold that cloth there, harder. No, he doesn't get to die in the middle of a sentence. I want him awake for this."),
    ("enc_rf_sq_hungry", "qd_enc_rf_sq_hungry_after", "n0",
     "They're gone? They didn't touch me! Not once! ...You're not going to drag us back, are you? We were hungry. Everybody's hungry.",
     "They're gone? It hurts. It's all right. It hurts less than being hungry. ...You're not going to drag us back, are you?"),
    ("enc_rf_sq_left", "qd_rf_sq_left_gate", "n2",
     "We went down so the stores would last. Every mark we earned came back up this mountain. And this one stood in the mill yard till every one of us was out. Ask your Elders who they'd rather have at the gate.",
     "We went down so the stores would last. Every mark we earned came back up this mountain. We left two of ours standing in that yard, gone to stone. Leave us out here and you'll have more."),
    ("enc_rf_sq_snares", "qd_rf_sq_snares_turn", "n1",
     "Not a mark on him. I've looked twice. You're human. I keep forgetting that. ...I'll try to keep forgetting it.",
     "He's hurt. He's home. I'll be angry about the first one when I've finished being glad about the second. You're human. I keep forgetting that."),
    ("enc_sq_faction_grove_wardens", "qd_fac_grove_oath", "b",
     "The Wardens have kept this for a long time. My carrier says nobody on that road got within a blade's length of her. Now you've heard it too. That makes you one of us, whether you swear or not.",
     "The Wardens have kept this for a long time. My carrier paid to bring you the last of it, and she still says your name kindly. Now you've heard it too. That makes you one of us, whether you swear or not."),
    ("enc_sq_faction_guard", "qd_fac_guard_oath", "a",
     "The Muster Stair. Every Guard who ever served climbed it once to swear and once to be carried down. Six wagons went out with you, and six came in. You brought the fence in too. Take the knife. Cut your name into the roll.",
     "The Muster Stair. Every Guard who ever served climbed it once to swear and once to be carried down. We're still fishing that caravan out of the ditch, and I'd still rather have had you there than not. You brought the fence in. Take the knife. Cut your name into the roll."),
    ("enc_sq_faction_verdant_kin", "fl_kin_turn", "b",
     "They need until dusk. Hold the edge till then. The medicine you carried got to the village dry, so there are fewer stretchers today than I'd planned for. Fire burns the grey back and the green won't catch. Go on. I'll be on the stair, counting. I'm good at counting.",
     "They need until dusk. Hold the edge till then. There'd be fewer stretchers if that medicine had come through whole, and we both know it, so I'll only say it once. Fire burns the grey back and the green won't catch. Go on. I'll be on the stair, counting."),
    ("enc_sq_faction_windborne", "qd_fac_wind_oath", "a",
     "Both of the windstriders you stood over are carrying riders again. They ride for the Spine gate with us at first light. After, the Sky Sentinel ridge. Ride with us, and you're Clan.",
     "We're two windstriders short, so some of us will walk to the Spine gate. We leave at first light. After, the Sky Sentinel ridge. You lost those two in front of me and you didn't look away. Ride with us, and you're Clan."),
    ("enc_sq_rc_foal", "rc_foal_2", "l1",
     "The foal trots straight at you without a scratch on her, sniffs your hand, and a small blue spark jumps between you.",
     "The foal limps over with one side torn from the Hollowhorns and leans on you to stay up. A small blue spark jumps between you."),
    ("enc_sq_rc_post", "rc_post_3", "c",
     "The medicine too. And Petrus sent word from the hut that he's walking home on his own feet, for the first time in years. Sit. You'll have soup. Nobody comes over that ridge and leaves without soup.",
     "The medicine too. They told me what the ridge did to Petrus. I'll go up with blankets when the wind drops. Sit first. You'll have soup. Nobody comes over that ridge and leaves without soup."),
    ("enc_sq_rq_crowns_kids", "qd_enc_sq_rq_crowns_kids_after", "n0",
     "Are they gone? They never even got up the steps! I counted, and none of them did! ...Can we come down now? We can't, actually. That's the other problem.",
     "Are they gone? One of them had my sleeve. It had my sleeve. ...Can we come down now? We can't, actually. That's the other problem."),
    ("enc_sq_rq_peaks_runner", "qd_enc_sq_rq_peaks_runner_after", "n0",
     "You didn't let me run. You didn't let them near me either. ...Thank you. Is it much further? Is the city loud?",
     "I should have run. I'm very fast. I'd have been fine. ...I'm not crying, it's the wind. Is it much further? Is the city loud?"),
    ("enc_sq_rq_reach_birds", "qd_enc_sq_rq_reach_birds_after", "n0",
     "The storm's breaking. They've gone. She's still sitting, and all the eggs are there. I can see them from here! All of them!",
     "The storm's breaking. They've gone. She's pushing the broken shells out over the edge. ...She's still sitting. There must be one left. She wouldn't sit for nothing."),
    ("enc_sq_rq_sea_whale", "qd_enc_sq_rq_sea_whale_after", "n0",
     "The water's rising. Not one bite in her, and she's twice the size of my boat. Nobody at home will believe that. Now, about floating her...",
     "The water's rising, and there's too much red in it. She's still breathing. If she's going, she should go from the sky and not from here. Now, about floating her..."),
    ("enc_sq_sq_ink_reading", "qd_sq_ink_reading_turn", "a",
     "The door isn't even scorched. The primer's still open at the page we left it. Twelve children went home and not one of them knows how close it was.",
     "The benches are gone, and most of the wall. I got the primer out under my coat. Twelve children went home smelling of smoke, and every one of them knows how close it was."),
]
FLAGS = ("kept_whole", "kept_hurt")


def blocks(enc, whole, hurt):
    return [json.dumps({"need": [f"encounter.{enc}.{f}"], "line": l}, ensure_ascii=False, indent=2) for f, l in zip(FLAGS, (whole, hurt))]


def write(text, talk, node, rows):
    """The file's text with this node's own alts first and every older charge alt taken out."""
    m = re.search(r'^( *)"id": "%s",?$' % re.escape(node), text, re.M)
    if not m:
        raise SystemExit(f"{talk}: no node {node}")
    pad = m.group(1)
    # the node's end: the closing brace two spaces further out
    end = re.compile(r"^%s\}" % pad[:-2], re.M).search(text, m.end()).start()
    body = text[m.end():end]
    # out with our own
    body = re.sub(r'\n%s  \{\n%s    "need": \[\n%s      "encounter\.[a-z0-9_]+\.kept_(?:whole|hurt)"\n%s    \],\n%s    "line": "(?:[^"\\]|\\.)*"\n%s  \},?' % ((pad,) * 6), "", body)
    body = re.sub(r',\n%s"alts": \[\n%s\]' % (pad, pad), "", body)
    new = ",".join("\n" + "\n".join(pad + "  " + ln for ln in b.split("\n")) for r in rows for b in blocks(*r))
    if f'\n{pad}"alts": [' in body:
        body = body.replace(f'\n{pad}"alts": [', f'\n{pad}"alts": [{new},', 1)
    else:
        body = body.rstrip() + f',\n{pad}"alts": [{new}\n{pad}]\n'
    return text[:m.end()] + body + text[end:]


def main():
    by = {}
    for enc, talk, node, whole, hurt in ROWS:
        by.setdefault((talk, node), []).append((enc, whole, hurt))
    stale = []
    for (talk, node), rows in by.items():
        p = os.path.join(ROOT, "data", "dialogue", talk + ".json")
        old = open(p, encoding="utf-8").read()
        new = write(old, talk, node, rows)
        json.loads(re.sub(r"^\s*//.*$", "", new, flags=re.M))
        if new != old:
            stale.append(talk)
            if "--check" not in sys.argv:
                open(p, "w", encoding="utf-8", newline="").write(new)
    print(f"charge talks: {len(by)} lines, {len(stale)} files " + ("out of date" if "--check" in sys.argv else "written"))
    if "--check" in sys.argv and stale:
        sys.exit(1)


if __name__ == "__main__":
    main()
