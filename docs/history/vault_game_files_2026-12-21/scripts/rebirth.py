# New Game+ rebirth content in full (coordinator relay 23:08Z, 12/02/2026).
# Canon: Oriid 16:35 (each ending keeps its own power) and 16:38 (rebirth in a new body, soul kept, King's Trials and Awakenings earned again),
# endings/new_game_plus.json and endings/ending_cycle.json (story), data/progression/ngplus.json (systems: scaling, freshPerRun, fastPath).
# Flags: ngplus.run=<n> (systems sets), ngplus.seen.<ending>, ngplus.body=new|same, ngplus.fresh.<n>, ngplus.seventh.* (new, below).
# Nobody remembers but the player; NPCs can only sense. A companion never says they remember. Placeholders for Luna.
# Writes rebirth/ (talk) and text/rebirth_lore.json (codex and item text for systems to merge into text/items.json and documents).
from lib import *
import lib, json, os
def seq(id, comment, lines, scene, when, speaker, **kw):
    nodes = [N(f"l{i+1}", w, l, next=(f"l{i+2}" if i+1 < len(lines) else None)) for i, (w, l) in enumerate(lines)]
    conv(id, comment, "l1", nodes, scene, when, speaker)
NAR = "Narration"

# ===== 1. The rebirth screen =====
conv("rb_choice", "Start of a New Game+ run, before ng_wake. The soul stays; the body may change (Oriid 16:38). The editor opens on 'new'.", "a", [
 N("a", NAR, "The ending is behind you. The soul is the same one, every skill, every scar of it. The body is only what you wear to meet the world.", options=[
  O("Be born in a new body.", "new", set=["ngplus.body=new"]),
  O("Keep this body.", "same", set=["ngplus.body=same"])]),
 N("new", NAR, "Something lets go of you gently. Then there's a child's body in a bed in a room you half remember, and it isn't the one you had."),
 N("same", NAR, "You wake in the body you know, small again, with every year of it folded up behind your eyes.")],
 "New Game+ start", "Before ng_wake, after choosing a finished save", NAR)

# ===== 2. One line per run: what the wake feels like =====
RUN = {
 1: "The first time back, you spend an hour checking that the world is real. It is. That's what frightens you.",
 2: "The second time, you know where the stall owner keeps the good sweets. You know which stairs will hold. It doesn't help as much as you hoped.",
 3: "By the third time the festival has a taste, something warm and fried and doomed. You breathe it in anyway.",
 4: "Four lives. The faces in the crowd are strangers to everyone but you. You nod at them, and some of them nod back, without knowing why.",
 5: "The fifth time, you stop being surprised and start being careful. Something out there is learning you too.",
 6: "The sixth time, the second moon seems to lean in as you pass under it. You pretend not to see.",
 7: "Seven. You wake without a start. The room is quiet in the way a room is quiet when it expects you.",
}
for n, l in RUN.items():
    seq(f"rb_run_{n}", f"New Game+ run {n}: the line after ng_wake, about what the wake feels like.", [(NAR, l)], "New Game+ wake", f"After ng_wake, when ngplus.run={n} (runs above 7 repeat run 7)", NAR)

# ===== 3. What the world remembers: the echo of each ending, longer than the one-liner in ng_wake =====
ECH = {
 "ascension": ("The false moon has a hairline crack in it, thin as a hair, pale as milk. Nobody else is looking up.", "ascension"),
 "saiyas_ascension": ("Saiya's cart stands at the edge of the plaza with its shutters already open. She isn't behind it. She isn't anywhere yet.", "saiyas_ascension"),
 "the_watch": ("A white seam runs across the false moon like a stitch. It wasn't there last time, and no one says a word about it.", "the_watch"),
 "the_parting": ("The Festival lamps look warmer than they should. Somewhere in the crowd someone looks at you a moment too long, then away.", "the_parting"),
 "redemption": ("A grey thread hangs across the false moon, thin as old thread. The whole sky seems to be sorry about something.", "redemption"),
 "iron_seal": ("The hooded child by the Dais flinches from you before you've made a move. They have never met you.", "iron_seal"),
 "damnation": ("As you walk through the Ring the lamps flicker, one after another, like heads turning.", "damnation"),
 "the_unmaking": ("The false moon is a little closer than it should be. Every night, a little closer.", "the_unmaking"),
}
for k, (l, e) in ECH.items():
    seq(f"rb_echo_{k}", f"What the world remembers of the {e} ending. Plays once in the Prologue's Ring on a run where ngplus.seen.{e} is set. Only the player notices.", [(NAR, l)],
        "New Game+ Ring", f"Entering the Ring plaza on a New Game+ run, if ngplus.seen.{e}", NAR)

# ===== 4. NPCs who sense it =====
S = [
 ("lamptender", "Lamp-tender", "Festival wick, any New Game+ run", "Steady hands. Steadier than yesterday's, which is a funny thing to say about a child. Who showed you?"),
 ("parent_family", "{speaker}", "pro_origin_family on a New Game+ run", "You look at me as if I might vanish. I'm not going anywhere, love. Coat, and back before the horn."),
 ("shelter_kid", "Shelter kid", "pro_origin_orphan on a New Game+ run", "You're not scared of the grates. Everyone's scared of the grates. What do you know?"),
 ("wade", "Narration", "The Citadel stair, on a New Game+ run", "The armoured man stops with his hand on your wound, one breath too long. He looks at your face the way you'd look at a name you've forgotten. Then he goes."),
 ("katrina", "Katrina", "The Citadel stair, run 2 and later", "Eyes on me. You're not crying. Nobody's ever not crying. Who are you, little one?"),
 ("hooded", "Hooded child", "The crawl-gap, run 3 and later", "Still. ...You're quiet in the way old people are quiet. How old are you?"),
 ("temple", "Temple keeper", "The Awakening, run 2 and later", "Hand on the stone. ...It already knows your hand. That doesn't happen. Go on, then."),
 ("saur", "Mathilde Saur", "Council Hall steps, run 1 and later, on ngplus.body=new", "A new face on a walk I have logged before. I do not like an entry that disagrees with itself."),
 ("varn", "Ysolde Varn", "The Almoner's hall, run 2 and later", "Eat first. ...I wrote your name in the book just now and found it already there. In my hand. Odd."),
 ("kessel", "Radomir Kessel, the Shepherd", "Before the Shepherd fight, run 2 and later", "The pens go quiet when you walk up. They didn't, the last time. ...Last time. Why did I say that?"),
 ("ondrak", "Baltasar Ondrák, the Mender", "Before the Mender fight, run 2 and later", "I have your chart. I have not written your chart. The ink is still wet, and the hand is mine."),
 ("ruhl", "Konstantin Ruhl, the Reader", "Before the Reader fight, run 3 and later", "There's a clause I don't remember writing, and it's about you. It says you will come back to this room. Sit down. Let's see how many times."),
 ("rabbit", "Rabbit Folk elder", "Any Rabbit Folk talk, run 4 and later", "An old soul in a young coat. The old stories name you. Each telling ends differently."),
]
for k, who, when, line in S:
    seq(f"rb_sense_{k}", f"An NPC senses something off about the player, without remembering. {when}.", [(who, line)], "New Game+", when, who)
conv("rb_sense_cassius", "Cassius, at the speech, on a New Game+ run of 3 or more. His eye finds the child in the crawl-gap. He says nothing more.", "a", [
 N("a", NAR, "From the Dais Cassius's eyes pass over the crowd and stop, for the length of a held breath, on the dark under the stage where you are."),
 N("b", "Cassius Thorne", "Ah. ...No. Never mind.")],
 "New Game+ speech", "During pro_speech, run 3 and later", "Narration, then Cassius Thorne")

# ===== 5. Companions and the new body =====
C = [
 ("saiya", "Saiya", "new", "I don't know you. ...I know that walk, though. Have we met? I never forget a customer."),
 ("saiya", "Saiya", "same", "That look of yours. Do I owe you something? It feels like I owe you something."),
 ("rhen", "Rhen Windmane", "new", "You're a stranger, and the horses have decided you aren't. I'll go along with the horses."),
 ("rhen", "Rhen Windmane", "same", "I've the oddest feeling I told you my best joke already. Stop me if I did."),
 ("kaelin", "Kaelin Windreed", "new", "The trees knew you before I did. They leaned. I don't know what that means."),
 ("kaelin", "Kaelin Windreed", "same", "You carry yourself like someone who's lost a great deal and kept on walking. I'd like to know how."),
 ("lirael", "Lirael Mossvein", "new", "I'll learn your shape, if you don't mind. Everything about you is new except the way you stand."),
 ("lirael", "Lirael Mossvein", "same", "You've been somewhere I haven't. I can tell from the way you hold your hands."),
 ("wade", "Narration", "new", "Wade looks you over. You stand like someone he has already fought. He does not speak."),
 ("wade", "Narration", "same", "Wade watches you set your pack down, and sets his own down beside it. That is all the greeting you get."),
]
for cid, who, body, line in C:
    seq(f"rb_comp_{cid}_{body}", f"{who} meets the player for the first time on a New Game+ run, {'after the body changed' if body=='new' else 'in the same body'}. They remember nothing and sense a little. Trust restarts at zero.",
        [(who, line)], "With the companion", f"First meeting on a New Game+ run, ngplus.body={body}", who)

# ===== 6. Bonus powers: the first time each ending's power is carried =====
P = [
 ("ascension", "Dawnlight", "dawnlight", "Light gathers in your small hands as if it had been waiting for them. It's the warmth of the whole stair at once, and you're far too small to hold it. You hold it anyway."),
 ("saiyas_ascension", "Aqua", "aqua", "Water answers you before you ask: a pulse in the wrist, a tide behind the ear. Somewhere a cart rolls home, and the sound goes with you."),
 ("the_watch", "Volt", "volt", "The hair on your arms lifts. Every wire in the city hums your name, patiently, like a long line of people waiting to be let in."),
 ("the_parting", "Hoarfrost", "hoarfrost", "Frost writes itself along the windowsill in a slow, careful hand. You know what it says. It says goodbye, and then it says stay."),
 ("redemption", "Draw", "draw", "Everything leans toward you for a moment: dust and thread, even the edge of your own shadow. You are very heavy, and very kind about it."),
 ("iron_seal", "Thrum", "thrum", "The floor sings under your feet, one low honest note. It's the note of something being held shut. You could let it go. You don't."),
 ("damnation", "Pyre", "pyre", "A single flame stands up on your palm, calm as if it had never done anything wrong. You know what it cost. It still warms you."),
]
for e, pw, key, line in P:
    seq(f"rb_unlock_{e}", f"The first New Game+ wake after the {e} ending: its power ({pw}) is carried at the highest tier reached. Plays once, on ngplus.seen.{e}, when power.{key} is first carried.",
        [(NAR, line), (NAR, f"{pw} is yours from the start. The labyrinth that taught it still waits, and its trials still have to be walked again.")],
        "New Game+ wake", f"First wake after the {e} ending, once per carried power", NAR)
seq("rb_unlock_unmaking", "After the Unmaking: nothing carries. The wake is the cold one (the false moon is closer).", [
 (NAR, "Nothing comes with you this time. The soul is whole and the hands are empty."),
 (NAR, "Somewhere very far above, the thing that won is waiting to be beaten.")],
 "New Game+ wake", "First wake after the Unmaking", NAR)
seq("rb_unlock_all_seven", "The wake of the run after all seven real endings have been seen: all seven powers carried. Opens the Final King run.", [
 (NAR, "Seven flames in the hand, seven colours in the eye. A child holding the whole sky and not yet strong enough to lift a bucket."),
 (NAR, "The window room is waiting for you. It always was.")],
 "New Game+ wake", "First wake with ngplus.seen for all seven endings", NAR)

# ===== 7. The seventh life: the child who can finish =====
seq("rb_seventh_wake", "Run 7's wake. Replaces rb_run_7's line when all seven endings are seen. The room is quiet because it expects you.", [
 (NAR, "A child's bed, a child's room. Your own breathing is slow and sure."),
 (NAR, "On the chair by the window sits a wooden sword, left there by someone who loves you and doesn't know what you've done."),
 (NAR, "It's a toy. It hits like a knight's. You have seven lives of reasons to know that.")],
 "New Game+ wake", "Run 7's wake (ngplus.run>=7 and all seven endings seen)", NAR)
conv("rb_seventh_sword", "Run 7: the child's wooden sword in the bedroom. Taking it sets ngplus.fresh.7 and arms the child body.", "a", [
 N("a", NAR, "It's a wooden sword, painted to look like steel, with a name burned into the pommel in a parent's careful hand.", options=[
  O("Take it.", "take", set=["ngplus.fresh.7"]),
  O("Leave it.", "leave")]),
 N("take", NAR, "It fits your hand as if it had been waiting for the rest of you to catch up."),
 N("leave", NAR, "You leave it where it lies. Seven lives, and you can still be gentle about a toy.")],
 "New Game+ wake", "Run 7, the child's bedroom", NAR)
seq("rb_seventh_parent", "Run 7: the parent at the door, on the child with the sword.", [
 ("{speaker}", "A sword? ...That wooden thing. Put it down before you break something, love."),
 ("{speaker}", "...On second thoughts, keep it. You hold it like it matters.")],
 "New Game+ wake", "Run 7, at the front door with the wooden sword equipped", "The parent's name from the origin")
conv("rb_seventh_dais", "Run 7, the speech. The child can hide as always, or walk up the Dais steps. Walking up sets ngplus.seventh.walked, a hint only; the ending gate reads the main story's major choices alone (Oriid 16:35).", "a", [
 N("a", NAR, "The crawl-gap is there, as always, dark and safe. The Dais steps are there too, and nobody is watching them.", options=[
  O("Hide, as before.", "hide"),
  O("Walk up the steps.", "walk", set=["ngplus.seventh.walked"])]),
 N("hide", NAR, "You hide. It's no less brave the seventh time. Some lessons are only learned by doing them again."),
 N("walk", NAR, "You climb into the lamplight with a toy sword and a face the size of a plate. The grey figures turn. The crowd goes very quiet.", next="w2"),
 N("w2", "Cassius Thorne", "A child. ...Not yet, small one. Not yet."),
 N("w3", NAR, "He lifts his hand and the speech goes on without you, and the grates open anyway.")],
 "New Game+ speech", "Run 7, before pro_speech, at the Dais", "Narration, then Cassius Thorne")
seq("rb_seventh_gate", "Run 7 with ngplus.fast_path: the child at the final gate. Plays before cs_5_door.", [
 (NAR, "A child stands at the last gate with a wooden sword and seven fires. The gate has never seen anything smaller."),
 ("The First King (voice)", "Seven times round, and you come to my door at the height of my knee. ...Go on. It has been waiting for you longest of all.")],
 "New Game+ final gate", "Run 7 with ngplus.fast_path, entering the window room", "Narration, then The First King (voice)")

# ===== 8. Fresh enemies: first sight, plus lines =====
FE = [
 ("lamp_eater", "The Lamp-eater", "Run 1", "A thing like a thin man made of burnt wicks is walking down the street. Where it passes, the lamps go out one by one, and the dark it makes is wet.", "New Game+ Ring", "Night, Festival ruins, Act 1 on, ngplus.run>=1"),
 ("echo_thrall", "The Echo-thrall", "Run 2", "At dusk something is standing at the end of the street, grey and still. It has your last body's shoulders, and your last body's way of holding a blade.", "any", "Any district at dusk, ngplus.run>=2"),
 ("thunderhoof_bull_2", "The second Thunderhoof bull", "Run 3", "A second herd moves on the far ridge, and its bull is bigger than the first. It lifts its head as you pass. It has met the first one's calm and wants no part of it.", "region_reach", "The Reach, east of the first herd, ngplus.run>=3"),
 ("cinder_king", "The Cinder King", "Run 4", "On the first day of the season something walks one district, slow and orange, and leaves it black and smoking behind. It wears a crown of coal and does not look back.", "city", "The first day of each season, ngplus.run>=4"),
 ("celestial_shard", "The Celestial shard", "Run 5", "It hunts you in the empty places, a clean shard of sky that has learned to walk. It plays one of the Celestial's games for half a minute, then drops it and picks up another.", "regions", "Regions, Act 3 on, ngplus.run>=5"),
 ("kings_shadow_roaming", "The King's Shadow, roaming", "Run 6", "At dusk, outside the last labyrinth, a long shadow detaches from the tomb's wall and stands up. It has the First King's height and his oldest anger.", "dawnlight_tomb", "Dusk outside the Dawnlight labyrinth, ngplus.run>=6"),
]
for i, name, run, line, sc, when in FE:
    seq(f"rb_seen_{i}", f"First sight of {name} ({run}). Plays once, sets ngplus.fresh.<run>.", [(NAR, line)], sc, when, NAR)
seq("rb_echo_thrall_down", "The Echo-thrall dies: a copy of the last body, and its last word.", [
 (NAR, "It folds up like a coat dropped on a floor. Its face, for a moment, is yours. It doesn't look unhappy."),
 ("Echo-thrall", "...Tired.")], "any", "Defeating an Echo-thrall", "Narration, then the Echo-thrall")
seq("rb_cinder_king_pre", "The Cinder King before the fight (kind: Keeper, roaming).", [
 ("The Cinder King", "A season turns. A street burns. It's very tidy, when you think about it."),
 ("The Cinder King", "Put the fires out, small thing. I'll light more.")], "city", "Entering the Cinder King's district", "The Cinder King")
CO = [
 ("The Celestial shard", "Wrath. ...Mine."), ("The Celestial shard", "Join... hands."), ("The Celestial shard", "Small... again.")]
for i, (w, l) in enumerate(CO):
    seq(f"rb_shard_{i+1}", "Celestial shard barks, one per game it copies. Same voice rules as the Celestial: few words, slow, monotone.", [(w, l)], "regions", "When the shard begins copying a tier-1 game", "The Celestial shard")
seq("rb_shadow_taunt_a", "The roaming King's Shadow, taunting a player with a high Wrath record. Uses ngplus.fresh.6.", [
 ("The King's Shadow", "You have such a lovely anger. I could carry it for you, if you like.")], "dawnlight_tomb", "When the player has a high Wrath record, ngplus.run>=6", "The King's Shadow")
seq("rb_shadow_taunt_b", "The roaming King's Shadow, to a player with a Shadow power (an equal; no ward).", [
 ("The King's Shadow", "Ah. One of mine. Then we may speak as equals, for a little while.")], "dawnlight_tomb", "When the player wields the Shadow, ngplus.run>=6", "The King's Shadow")

# ===== 9. Fresh items: first pickup =====
FI = [
 ("regressors_locket", "Regressor's Locket", "A silver locket you find in your pocket, warm, with last life's death places pressed into its lid like a map. Hovering over one tells you what killed you."),
 ("second_life_lantern", "Second-life Lantern", "A hand lantern that burns in the colours of the powers you carry. The seller says it was made for someone with exactly your hands."),
 ("brides_ring", "The Bride's Ring", "A thin ring of blue ice that doesn't melt. A frozen hand on the bridge once reached for it. You can't remember whose."),
 ("tide_reader_charm", "Tide-reader charm", "A shell on a cord, humming faintly. The ground looks wetter than it is. Hidden water shows pale through the walls."),
 ("warden_hide_coat", "Warden-hide coat", "A heavy coat of something that used to be a fire. It smells of smoke that has forgiven you."),
 ("shard_glass_blade", "Shard-glass blade", "A short clean blade that rings a quiet bell when it hits a ward. It was a piece of sky once."),
 ("first_kings_spare_pin", "The First King's spare pin", "A plain brass pin from a cloak, left beside page seven. Whoever left it had long ago made peace with needing a spare."),
 ("childs_wooden_sword", "A child's wooden sword", "Painted to look like steel, with a name burned in the pommel. It's the best weapon you have ever owned."),
]
for i, name, line in FI:
    seq(f"rb_item_{i}", f"First pickup of {name} (a New Game+ item). A narration card, plays once.", [(NAR, line)], "any", f"First pickup of {name}", NAR)

lib.write(["rebirth", "/mnt/project-files/v9-plan/scripts/rebirth"], "New Game+ rebirth: when each conversation plays", "PLAY_WHEN.md")

# ===== codex and item text for systems (ids from data/progression/ngplus.json freshPerRun) =====
LORE = {
 "about": "New Game+ codex entries and item text. Ids follow data/progression/ngplus.json (freshPerRun). Systems merges items into text/items.json and codex entries into the bestiary.",
 "enemies": {
  "lamp_eater": {"name": "The Lamp-eater", "codex": "A hybrid of the Cult's making that hunts lit streets. It drinks flame as a thirsty animal drinks, and what it leaves behind is wet dark. Light drives it back. Pyre and Dawnlight relight what it ruins."},
  "echo_thrall": {"name": "Echo-thrall", "codex": "A grey copy of someone's last body, left behind by the regression. It fights the way its model fought and tires the way it tired. It is not cruel. It does not know what it is."},
  "thunderhoof_bull_2": {"name": "The second Thunderhoof bull", "codex": "The Reach's herds keep to themselves. This one keeps to itself harder. It wears the same ward as the first, and calms the same way: patiently, over hours, with no hurry."},
  "cinder_king": {"name": "The Cinder King", "codex": "A roaming Keeper that walks one district on the first day of each season. It carries Pyre's old ward and a very orderly idea of ruin. Every fire it leaves can be put out by a person with a bucket and the nerve."},
  "celestial_shard": {"name": "Celestial shard", "codex": "A fragment of the prisoner on the moon, wandering the regions. It copies one of the Celestial's games for half a minute and then loses interest. It dies to any power that has walked a King's Trial."},
  "kings_shadow_roaming": {"name": "The King's Shadow, roaming", "codex": "The First King's wrath, loosed at dusk outside his tomb. It knows what you are angry about. A player who carries the Shadow meets it with no ward between them."},
 },
 "items": {
  "regressors_locket": {"name": "Regressor's Locket", "desc": "Shows last life's death places on the map, and the cause on hover."},
  "second_life_lantern": {"name": "Second-life Lantern", "desc": "A hand lantern in the colours of the powers you carry. Counts as daylight for Dawnlight."},
  "brides_ring": {"name": "The Bride's Ring", "desc": "A ring of blue ice. Hoarfrost freezes a spared target without harm."},
  "tide_reader_charm": {"name": "Tide-reader charm", "desc": "Shows wet ground and dark water through walls, and strengthens Aqua's healing."},
  "warden_hide_coat": {"name": "Warden-hide coat", "desc": "Heavy chest armour. Fire hurts less, and Wet lasts longer on the wearer."},
  "shard_glass_blade": {"name": "Shard-glass blade", "desc": "A one-hand blade that cracks a ward layer on every third strike."},
  "first_kings_spare_pin": {"name": "The First King's spare pin", "desc": "Crystal shrines heal fully and clear more of your recent habits each day."},
  "childs_wooden_sword": {"name": "A child's wooden sword", "desc": "Painted to look like steel. The child body can use it, and it hits like a knight's sword."},
 },
 "endingBonusPower": {k: {"power": p, "ending": e} for e, p, k, _ in [(e, pw, key, l) for e, pw, key, l in P]},
}
for sec in ("enemies", "items"):
    for k, v in LORE[sec].items():
        for t in v.values():
            for b in lib.BAD: assert not b.search(t), (k, t)
with open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "text", "rebirth_lore.json"), "w") as f:
    f.write("{\n  // [DRAFT - Claude] New Game+ codex entries and item text, for systems to merge. Generated by scripts/rebirth.py.\n" + json.dumps(LORE, indent=1, ensure_ascii=False)[1:])
import shutil
shutil.copy(os.path.join(os.path.dirname(os.path.abspath(__file__)), "text", "rebirth_lore.json"), "/mnt/project-files/v9-plan/scripts/text/") if os.path.isdir("/mnt/project-files/v9-plan/scripts/text") else None
