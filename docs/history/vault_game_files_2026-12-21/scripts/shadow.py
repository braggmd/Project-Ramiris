# The Shadow path: the Cult's use of Shadow, and the dark-path player's scenes in the Dawnlight tomb [Oriid Direct - 16:45 - 12/02/2026].
# Design: Claude/story/Cult_and_the_Shadow_v2_OPTION.md. Block-out: levels/dawnlight_blockout.json (shadowPath). Every line is a placeholder for Luna.
from lib import *
import lib
# ---------- The Open Hand (dawn_r3): the second prompt, on the dark path only. No lamps [Oriid via coordinator - 17:03 - 12/02/2026] ----------
conv("a5_shadow_lamp","The Open Hand room on the dark path (heart.evil_run). The Echo holds Dawnlight out in his open palm. A second prompt opens: offer it up. Dawnlight given as a sacrifice is the Shadow [Oriid Direct - 16:45 - 12/02/2026]. Sacrifice is what first drew the Celestial (Oriid 17:03), so its attention fills the empty place (DRAFT). File id kept for the systems registry.","hold",[
 N("hold","The First King","He holds the light out in his open hand, the way he did for six others before you. His hand doesn't shake. It never did.",next="feel"),
 N("feel","The First King","The light leans toward you. Far above it, something else leans too. Something that has always answered an offering.",options=[
  O("Take the light.","take",set=["power.dawnlight"]),
  O("Offer it up.","close",need=["heart.evil_run"],set=["power.shadow","dawn.sacrificed"],heart="evil",major="shadow_lamp")]),
 N("take","The First King","Carry it further than I did."),
 N("close","The First King","You lift it, and let go. It goes up and doesn't come down. Where it was, there's a cool weight in your palm, and the feeling of being looked at from very far away.",next="echo"),
 N("echo","The First King","He looks at your empty hand a long time. The last man who gave something up to that killed the world. Don't make me watch it twice.")],
 "dawn_r3","In the Open Hand room. The offer option shows only on heart.evil_run; for everyone else this file plays as the take path","The First King")
conv("a5_shadow_saiya","Saiya leaves when the light is offered up. Her rite was meant to play here.","see",[
 N("see","Saiya","She's halfway through the first words of the rite when the light goes out of the room.",next="pin"),
 N("pin","Saiya","I sold two of the seven to get out of a lab. I never sold that one. I never would.",next="go"),
 N("go","Saiya","Don't follow me. I'm good at not being found. You taught me some of it.")],
 "dawn_r3","After a5_shadow_lamp's offer path, if Saiya is present. Sets companion.saiya.left and clears romance.saiya","Saiya")
# ---------- The tomb hall: the King's Shadow greets the player as kin ----------
conv("a5_shadow_kin","The tomb hall on the Shadow path. The King's Shadow is the First King's own wrath, the part he could not carry up (DRAFT; the lamp-bearer reading is dropped, Oriid 17:03). It knows an empty hand.","turn",[
 N("turn","The King's Shadow","The thing over the sleeping king stops mid-blow and turns its head. It has no face. It knows you anyway.",next="kin"),
 N("kin","The King's Shadow","Ah. Another one with an empty hand.",next="who"),
 N("who","The King's Shadow","I'm what he couldn't take up the stair. His temper. His last order. He left me here to keep it.",options=[
  O("What order?","name"),
  O("Stand aside.","aside"),
  O("I didn't come to talk.","fight")]),
 N("name","The King's Shadow","End it. All of it. The man who woke the thing above us. The ones who followed that man. He never gave the order. He sealed it away instead, and me with it.",next="aside"),
 N("aside","The King's Shadow","Go up, then. That man is waiting for you at a door. He's been waiting a long time.",next="end"),
 N("fight","The King's Shadow","Good. He never would either.",next="end"),
 N("end","The King's Shadow","Behind it, the First King sleeps on. One shaft of sun comes round and finds nobody standing in it.")],
 "dawn_keeper","Entering the tomb hall with power.shadow. The Keeper fight follows on both paths (the Shadow fights at half its adapting ward's tiers when the player stood aside, DRAFT)","The King's Shadow")
conv("a5_shadow_echo","The Echo's line at the tomb win on the Shadow path. He finishes one line, as on the light path, but a different one.","line",[
 N("line","The First King","He wakes long enough to see your empty hand.",next="end"),
 N("end","The First King","Two of you, then. I sealed what the first one called. You'll have to live with what you've called.")],
 "dawn_keeper","At the tomb hall win with power.shadow (replaces the Echo's one finished line). The moon gate opens to darkness","The First King")
# ---------- The moon door: Cassius meets a Shadow wielder ----------
conv("a5_shadow_cassius","The moon door landing, if the player carries the Shadow. Cassius made the first offering (Oriid 17:03): the world's strongest, gathered at one meeting. He thought it was good. He never taunts, begs or bargains.","see",[
 N("see","Cassius Thorne","He looks at your hand before he looks at your face.",next="say"),
 N("say","Cassius Thorne","You gave it up. I know the feeling. The first time, I thought I was saving everyone.",next="mantle"),
 N("mantle","Cassius Thorne","It's looking at you now. It never stops, once it's started. Shall we begin?")],
 "sc_5_04","At the moon door landing before the fight, with power.shadow (replaces his opening line). The mantle can't be answered with Dawnlight on this path; clean parries only","Cassius Thorne")
lib.write(["shadow","/mnt/project-files/v9-plan/scripts/shadow"],"The Shadow path: when each conversation plays","PLAY_WHEN.md")
