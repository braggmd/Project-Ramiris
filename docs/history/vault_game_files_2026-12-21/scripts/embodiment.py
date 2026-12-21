# Embodiment and power growth: story beats and NPC reactions (coordinator relay 22:51Z, 12/02/2026).
# Canon as relayed [Oriid via coordinator - 17:51 - 12/02/2026]: an Embodiment is a surging overflow of energy, one per element,
# held for as long as the wielder can sustain it, and it grows with use, each step costing more than the last.
# Rising cost = energy drain only, as the default (coordinator 22:55Z; Oriid can change it).
# Numbers (drain, depth thresholds) belong to systems; these are the words. Flags: emb.* (new prefix, for the registry).
# Depths (DRAFT names): Spill, Run, Flood, Brim. Placeholders for Luna.
from lib import *
import lib

EL = ["pyre", "hoarfrost", "volt", "aqua", "thrum", "dawnlight", "draw"]

# ----- The first overflow: Pyre, the Cinder Warden, phase 2 -----
conv("emb_first_surge","The first Embodiment. Pyre Keeper fight, the moment the Warden's phase 2 starts (or the player's health drops under 30%, whichever first). It happens to the player before the player does it. Teaches the hold.","a",[
 N("a","Narration","The fire won't stay in your hands. It climbs your arms, and then it's everywhere, under your skin and behind your eyes, roaring.",next="b"),
 N("b","Narration","The cellar slows down. You're faster than everything in it. You could hold this. You could hold this for as long as you can stand it.",next="c"),
 N("c","Narration","Hold it. (Hold the Embodiment button. It drains while it lasts. Let go before you're empty.)")],
 "Pyre, the Keeper's cellar","Cinder Warden phase 2 start, or player health under 30%; sets emb.first and emb.pyre.known","Narration")
conv("emb_first_after","After the Warden falls, before lf_pyre_keeper_after: the First King's voice names what happened.","a",[
 N("a","The First King (voice)","It spilled. Good. A power that never spills is a power you're holding too tight.",next="b"),
 N("b","The First King (voice)","Use it and it'll grow. Every step deeper costs more of you. That's the bargain. It was mine as well.")],
 "Pyre, the Keeper's cellar","After bs_keeper_cinder_warden_defeat, if emb.first; before lf_pyre_keeper_after","The First King (voice)")

# ----- The first overflow of each later element (one narration card each) -----
FIRST={
 "hoarfrost":"The cold goes the wrong way. Out of you. Your breath hangs, then cracks and falls, and the floor rimes under your feet so you skate where you meant to step.",
 "volt":"Every hair stands. The walls stop being walls and start being roads; you run up one and nothing tells you to stop.",
 "aqua":"Your body forgets it was ever solid. You pour along the ground faster than you can run, and the fire you cross goes out with a hiss like an apology.",
 "thrum":"The air starts humming in your teeth. The ground lets go of you a little, the way a tired parent lets go of a hand.",
 "dawnlight":"You light up from the inside, and the world goes slow and gold. You're quick enough to be frightened by how quick you are.",
 "draw":"Everything leans toward you, the dust first and then the edges of the shadows. For a moment you're the lowest point in the world, and the world rolls in.",
}
for el,line in FIRST.items():
    conv(f"emb_first_{el}",f"The first time the player embodies {el.title()}. Plays once, on the first hold after the power is won.","a",[N("a","Narration",line)],
         f"Anywhere, after power.{el}",f"First Embodiment hold with {el.title()}; sets emb.{el}.known","none (narration card)")

# ----- Deepening at a crystal shrine (use fills the track; each depth costs more) -----
DEEP=[("run","Run","It runs further now. It'll cost you more to keep it running."),
 ("flood","Flood","You've used it hard. It'll come faster and stay longer, and it'll take more of you every second it stays."),
 ("brim","Brim","That's as deep as it goes in a body like yours. It'll burn like a beacon. Don't hold it a breath longer than you need.")]
for k,name,line in DEEP:
    conv(f"emb_deepen_{k}",f"Deepening an Embodiment to {name} at a crystal shrine. Needs the element's use track full; the cost is the higher drain while held. One line for every element.","a",[
     N("a","Narration",f"The shrine's crystal hums a note lower. The overflow settles a little deeper. ({name})",next="b"),
     N("b","Shrine-keeper",line)],
     "Any crystal shrine",f"Deepening any element to {name}; sets emb.<element>.depth={k}","Shrine-keeper")

# ----- Holding too long: overspent -----
conv("emb_overspent","The player holds an Embodiment until the energy runs dry. First time only; later it's a sound and a stagger.","a",[
 N("a","Narration","It goes out of you all at once. Your knees go. Faint light leaks from the scrapes on your hands, the way it does from the badly hurt.")],
 "Anywhere","First time the meter empties during a hold; sets emb.overspent_once","Narration")

# ----- Two at once (Keeper calling: Veiled Edge) -----
conv("emb_two_at_once","The Keeper calling's Veiled Edge: a second element held over the first for 10 s. First use.","a",[
 N("a","Brother Wren","Two. You're carrying two. The old knights could do it for a count of ten and then they had to lie down.",next="b"),
 N("b","Brother Wren","Lie down afterwards. I mean it.")],
 "Old Castle yard","First Veiled Edge, after the Keeper calling","Brother Wren")

# ----- NPC reactions: barks the first times people see it -----
# Powers are rare [Oriid 12/02]; most people have never seen an Embodiment. Reactions soften after the Seal Break, when people need hope.
B=[("child","Child","Do it again! Do it again, do the fire one!"),
 ("child_copy","Child","Fwoosh. ...Mine's broken."),
 ("parent","Parent","Inside, both of you. Don't look at it."),
 ("elder","Elder","My grandmother told me about people like you. She didn't say whether it was a good story."),
 ("stall","Stall-keeper","Not near the cloth! Anywhere you like, only not near the cloth!"),
 ("guard","City Guard","Put it out, citizen. Slowly. Nobody needs to get hurt over a light show."),
 ("guard_known","City Guard","Oh, it's you. Carry on. Only mind the awnings."),
 ("scholar","Scholar","Hold still. Hold still! I've only read about the colour."),
 ("drunk","Tavern regular","I've seen that before. ...No I haven't. I'm going home."),
 ("cultist","Cultist","It burns in them too! The Shepherd lied! He said only we..."),
 ("cult_adept","Cult adept","Pretty. Ours is older."),
 ("windborne","Windborne rider","The horses don't mind you. That's the best thing anyone out here can say."),
 ("rabbit","Rabbit Folk elder","The sky-touched one. We knew, before you did."),
 ("knight","Veiled knight","Quieter. You're lighting yourself up for every eye in the Cult.")]
for k,who,line in B:
    conv(f"emb_seen_{k}",f"Bark: a {who} sees the player embodied nearby. Rate-limited, never twice in a scene.","a",[N("a",who,line)],
         "Anywhere with people",f"Player embodied within 12 m of a {who.lower()} (crowd director)",who)
conv("emb_seen_after_seal","Bark set after the Seal Break: people see an Embodiment as hope.","a",[
 N("a","Townsfolk","Look! Look, it's one of them! We're not finished, then.")],
 "The city, after the Seal Break","Player embodied near a crowd, after ws.seal_broken","Townsfolk")

# The first public sight: Lower Ring, after Pyre (sc_1_08). The Chandler is watching.
conv("emb_first_public","The first time the player embodies in the city where a crowd can see. Lower Ring, after Pyre. The crowd hushes; Mathilde Saur notices.","a",[
 N("a","Narration","The street goes quiet the way a room does when someone drops a plate. Somebody's child starts to clap. Somebody's mother stops them.",next="b"),
 N("b","Mathilde Saur","Well. Aren't you a bright one. I sell lamps. And love, if you ever want something that lasts.")],
 "Lower Ring, after Pyre","First Embodiment in the city within sight of a crowd; sets emb.first_public","Narration, then Mathilde Saur")

# ----- Companions, the first time each sees it -----
CO=[("brin","Brin Calder","You're glowing in my kitchen. Is that going to happen often? I need to know about the curtains."),
 ("saiya","Saiya","Oh, that's lovely. That's worth a fortune. Don't ever let anyone tell you what it's worth."),
 ("rhen","Rhen Windmane","The horses stayed. Good. Then I will too."),
 ("kaelin","Kaelin Windreed","The trees noticed. They don't, usually. Be kind with it."),
 ("lirael","Lirael Mossvein","I'm going to remember the shape of that. Do it slower next time."),
 ("wade","Wade Merrick","Pretty. You'll need more than pretty.")]
for k,who,line in CO:
    conv(f"emb_comp_{k}",f"{who} sees the player embodied for the first time.","a",[N("a",who,line)],
         "With the companion",f"First Embodiment with {who} present; sets emb.seen_by.{k}",who)

# ----- Brim, the first time: someone the player knows is afraid -----
conv("emb_brim_fear","The first time the player holds any element at Brim in front of a companion or household member.","a",[
 N("a","Narration","When it's over, they don't come near you for a moment. Then they do. That moment is the price nobody wrote down.")],
 "Anywhere","First Brim hold with a companion present; sets emb.brim_seen","none (narration card)")

lib.write(["embodiment","/mnt/project-files/v9-plan/scripts/embodiment"],"Embodiment and power growth: when each line plays","PLAY_WHEN.md")
