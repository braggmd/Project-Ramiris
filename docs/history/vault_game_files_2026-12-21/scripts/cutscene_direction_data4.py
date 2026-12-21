# Direction data, part 4 (2026-12-03): Wade's duel cards (bs_army_wade_*), Cassius on the Spine roof (a4c_rooftop) and Cassius's last words (a5m_cassius_last).
# The art thread's boards (Wade's Fight Intro, 7 frames; Cassius: Roof and Last Words, 12 frames) proposed notes for all of these. Story thread: CONFIRMED where the note
# matches canon, REPLACED where it needed a change. Changes are listed in the Changes dict at the bottom and printed in the finals doc.
from cutscene_direction_data1 import TALK
from cutscene_direction_data3 import FIGHTS
ART_W=["art/tools/cast_lineup.html (Wade: brown hair, blue eyes, no face scars; here dark plate, grey Cult tabard, long coat with a ragged half-cape, one longsword, heavy armoured left gauntlet, helm on)","art/Environments_Wade_embodiment_art_v1_OPTION.md","art/tools/lumen_ring_crowds.html (the Ring, emptied)"]
ART_C=["art/tools/cast_lineup.html (Cassius: about thirty to look at, 6 ft 3, silver hair, scarlet pupils, high collar)","art/Tomb_moon_approach_priests_art_v1_OPTION.md (acid scars on the left of the neck; small lit red notches up both forearms, one per life given to the seal)","art/tools/dialogue_portraits.html (Cassius: neutral only)","art/tools/moon_prison.html"]
WSCENE="Wade's duel at the plaza door (sc_4_06, Choke 4); the same cards play at his other duel meetings"
def W(id,job,camera_rule,light,music,beat,length="About 6 s"):
    TALK[id]=dict(title=f"Wade's duel: {id.replace('bs_army_wade_','')}",kind="talk",scene=WSCENE,job=job,length=length,camera_rule=camera_rule,light=light,music=music,art=ART_W,cues=["army_wade"],beats={"l":beat})
WRULE="Gesture card: Wade never speaks in his fight. The camera holds the gesture for at least 4 s with no cut inside the card, full figure, locked. No close-up of the helm."
WLIGHT="The plaza at dusk with the moon still whole (it splits only after the duel, in cs_4_seal_break). Banners and shield rows in cult grey at the edges of the field; the civilians are gone. Wade dark and cool; the sky catches the blade."
W("bs_army_wade_pre","The salute: a knight's courtesy, held until the player answers. It is the only thing Wade says before the fight.",WRULE,WLIGHT,
  dict(cue="army_wade",step="drone only",plan="Wade's low cello drone, never a tune, enters on the arena door and holds under the salute. `sting_wade` does not play: he has met the player before. The 48-bar loop `army_wade` starts at step 5 on the first blow."),
  dict(cam="Normal 45 deg, eye level, locked, full figure",light="Dusk key from the left; helm in shadow, blade catching the sky",block="Sword up, hilt at the helm; he holds it until the player answers (any raised weapon or the answer prompt ends the card)",sfx="One ring of steel as the blade comes up",music="army_wade drone holds"))
W("bs_army_wade_pre_good","The salute when the Heart band is good: the same courtesy, slower, and a look held a beat longer.",WRULE,WLIGHT+" A little more amber on the helm.",
  dict(cue="army_wade",step="drone only, one warm note",plan="The same drone with one added bowed cello harmonic on the lingering look, then back to the drone."),
  dict(cam="Same frame as `bs_army_wade_pre`, a 2 percent slower push",light="A little more amber on the helm",block="The salute is slower; the helm lingers on the player a moment longer",sfx="Breath inside the helm",music="army_wade drone, one warmer note"))
W("bs_army_wade_pre_evil","No salute when the Heart band is evil: he sets his feet and waits, and the courtesy is withdrawn.",WRULE,WLIGHT+" Cooler: the amber is gone from the helm.",
  dict(cue="army_wade",step="drone, a tone lower",plan="The drone drops a tone and nothing else is added. No harmonic."),
  dict(cam="Same frame as `bs_army_wade_pre`, locked, no push",light="Cooler: the amber gone from the helm",block="Feet set wide, blade low in both hands; he does not look away",sfx="Boots grinding into dirt",music="army_wade drone drops a tone"))
W("bs_army_wade_formation_call","His one command: the army locks shields on a raised fist. The player sees the Cult behind him at last.",WRULE+" Exception: this card's camera sits behind him.",WLIGHT+" The shield line reads as a single grey wall against the dusk.",
  dict(cue="army_wade",step="step 5 on the lock",plan="Step 5 of `army_wade` enters on the shield lock and stays for the phase."),
  dict(cam="Wide 60 deg from behind Wade, raised, locked",light="The shield line in grey against the dusk; Wade a dark shape in front",block="One fist up; the shields lock in a single beat",sfx="One crash of locking shields",music="army_wade step 5 on the lock"),length="About 5 s")
W("bs_army_wade_ward","The ward re-forms against the power that broke it. Wade adjusts his grip: he has done this before.",WRULE,WLIGHT+" The ward shows as a faint ring round him, tinted with the colour of the power that broke it. Whether this ring is fixed (tier 2) or adapting (tier 3) is a systems call; the bark's comment says adapting.",
  dict(cue="army_wade",step="step 5 or 6 continues",plan="No change: the fight layer carries on under the card. A single drone beat drops out for the creak of the grip and returns."),
  dict(cam="Normal 45 deg, eye level, locked",light="The re-formed ward shows as a faint ring round him in the colour of the answering power",block="A small change of grip; nothing else",sfx="Leather creak on the grip",music="army_wade fight layer continues"),length="About 4 s")
W("bs_army_wade_defeat","The kneel. He is not beaten, he is done: the sword is laid down and the field goes quiet. The choice that follows (`a4_wade_door`) begins in this silence.",WRULE+" The helm stays on until the player chooses.",WLIGHT+" The last dusk on the plate; the cult grey at the edges goes still.",
  dict(cue="army_wade",step="drop to silence",plan="The fight layer cuts on the kneel. The drone holds one bar after the sword touches stone, then stops. The following narration and the choice play on silence. A finisher's own sting, if one fired, ends before the kneel."),
  dict(cam="Normal 45 deg, low, locked",light="Last dusk on the plate; the field goes quiet",block="He kneels, the sword laid flat on the ground in front of him, both hands open on his knees",sfx="The sword set down on stone; the drone stops one bar later",music="army_wade cuts, drone one bar, then silence"),length="About 6 s")

# ---- Cassius on the Spine roof (sc_4_07a, after the Seal Break and the Overtime race) ----
TALK["a4c_rooftop"]=dict(
 title="Cassius on the Spine roof", kind="talk", scene="sc_4_07a, the Spine roof after the Overtime race, either result (the moon has already split)",
 job="The only time Cassius talks before the end. He is courteous, level and never threatening, and he tells the player the one true thing that damns him: it began as an attempt to protect people.",
 length="About 45 s",
 camera_rule="Mostly locked and a little low, so he stands against the sky. No cut to a wide of the city. When the player's replies come, the camera stays on Cassius. His face is never in tears and never pleading: the staging must stay cold even when the words are almost kind.",
 light="Dusk on the Spine roof, the city lamps small below, the split moon behind him with its clean white seam. His silver hair is the bright note; scarlet pupils a faint warm point. Frost grows on the tile under his boots during the scene and is the only trace left at the end.",
 music=dict(cue="sting_cassius",step="none, then four soft bells",plan="Silence rule: nothing plays under the talk. On line e ('Lately it listens to you') his motif enters once, very soft: four bells a tritone apart with no choir. It does not resolve. The last beat has no music, only wind."),
 art=ART_C,cues=["sting_cassius"],
 beats={
 "a":dict(cam="Normal 45 deg, eye level, locked; the player at frame left, Cassius on the ridge",light="Dusk on the Spine roof, the split moon behind him; the tile at his boots clear of frost",block="The player has a blade half-drawn; he lifts one open hand: no",sfx="His voice close and level; the city below muffled",music="none"),
 "b":dict(cam="Normal 40 deg, slow push 3 percent over 8 s, on Cassius",light="Dusk key from behind; silver hair the bright note",block="He looks out over the city and keeps his eyes off the player",sfx="His voice close and level; the city below muffled",music="none"),
 "b_s2":dict(cam="Hold the push; the player's reply prompt appears at frame left",light="The same; a faint rime begins at the edge of the tile under his boots",block="He waits, patient, for the reply, with his hands behind him",sfx="Wind; a tile ticks as it cools",music="none"),
 "c":dict(cam="Long 30 deg, locked; Cassius small against the split moon",light="The moon behind him, its white seam straight through his silhouette",block="He does not turn",sfx="His voice close and level; the city below muffled",music="none"),
 "c_s2":dict(cam="Close 35 deg, locked on his hands and then his face",light="His face in blue shadow; the lit red notches up both forearms show as his sleeves slide back",block="His hands open, palms up, the notches glowing faintly, then close",sfx="His voice close and level; a soft click of the rime spreading across the tile",music="none"),
 "d":dict(cam="Normal 40 deg, locked, on Cassius",light="Dusk key from behind; scarlet pupils a faint warm point",block="He inclines his head once, as if the answer were a fair point",sfx="His voice dry; nothing else",music="none"),
 "e":dict(cam="Normal 40 deg, locked, on Cassius; the moon over his shoulder",light="The scarlet pupils a faint warm point; the rime now a hand's width round his boots",block="He finally looks at the player",sfx="His voice close and level",music="sting_cassius motif: four tritone bells, very soft, no choir"),
 "f":dict(cam="Normal-wide 55 deg, locked, on the empty ridge; the player enters frame left and stops short of the tile",light="The tile where he stood is frosted pale blue; the moon's seam above it",block="He is gone, with no flash and no sound of leaving; the player alone on the roof",sfx="Wind; a tile ticks as it cools",music="none")})

TALK["a5m_cassius_last"]=dict(
 title="Cassius: last words at the prison door", kind="talk", scene="sc_5_02a, the prison door landing, when Cassius's health breaks (non-Shadow runs)",
 job="The end of a man who is not redeemed and does not ask to be. He asks for one thing, to be known, and the player may give it or refuse. He dies the way the First War's last survivor should: tired, and the walls of the prison hear it.",
 length="About 55 s",
 camera_rule="Locked, eye level, on the landing. He starts on one knee and stays low; the camera does not go lower than the player's eye. His forearm notches are the clock of the scene: each beat one more goes dark. No close-up on a wound, and none is shown.",
 light="Void violet. The black seam is open behind him, the pillars cracked, and the door line of cold white light stands between him and the player. The grey light that comes off him at the end is the first warm tone in the room.",
 music=dict(cue="cult_choir",step="fade out on the break, then one held tone",plan="`cult_choir` (the fight loop) is cut by the health break and fades out over two bars. Silence for lines a to d. On e_s2 ('the walls start to remember') one `celestial_moon` tone enters, held, and carries into the stair of seven; the walls hearing him die is the first sign the thing inside is awake."),
 art=ART_C,cues=["cult_choir","celestial_moon"],
 beats={
 "a":dict(cam="Normal 45 deg, eye level, locked, at the prison door landing",light="The black seam open; pillars cracked; the door line of light behind him",block="He is down on one knee, one hand on his blade, the lit notches on both forearms uneven",sfx="His breathing; the door tone",music="cult_choir fades out over two bars"),
 "a_s2":dict(cam="Close 35 deg, slow push 3 percent",light="Cold white from the door line",block="His face looks his real age for a moment, then not; the notches flicker and one goes dark",sfx="His breathing; the door tone",music="none"),
 "b":dict(cam="Normal-wide 50 deg, two-shot, locked",light="The door line of light stands between them",block="He looks at the player and turns his back on the door; the player's blade is lowered but still in hand",sfx="His breathing; the door tone",music="none"),
 "b_s2":dict(cam="Close 35 deg, locked on his face; the reply prompt at frame left",light="The door light is now on his face",block="He waits for the answer, with no plea in the face",sfx="His breathing; the door tone",music="none"),
 "c":dict(cam="Close 35 deg, locked, a half second slower than b_s2",light="The door light; the warm tone of the grey light not yet in the room",block="He is quietly surprised, then it passes",sfx="His voice dry, a little amused at being granted something",music="none"),
 "d":dict(cam="Close 35 deg, locked",light="The door light; his face goes still",block="He nods once, a man accepting a fair price",sfx="His voice close, level",music="none"),
 "e":dict(cam="Normal 45 deg, locked, on the whole figure",light="Grey light comes off him, the first warm tone in the room; every notch on his forearms goes dark, one by one",block="He comes apart into grey light, with no flash and no body left",sfx="His breathing slows and stops; the door tone drops away",music="none"),
 "e_s2":dict(cam="Wide 70 deg, slow tilt up the walls",light="The grey light runs down the pillars and they turn Inheritance-stone pale, the cracks closing",block="The walls start to remember: old marks on the stone glow for one second each",sfx="A very faint high sound from the walls, like a throat clearing",music="celestial_moon tone enters, one held note")})

Changes={
 "Wade intro":["Replaced the art board's invented cue names (`mus_wade_in`, `mus_wade_full`, `stg_finisher`) with the cue sheet's `army_wade` (drone, step 5 on the shield lock, silence on the kneel) because the board's ids do not exist.",
   "Replaced the arena: the duel is at the plaza door in Choke 4 (sc_4_06) before the moon splits, so the moon is whole and the civilians are gone. The board had a field with low walls.",
   "Added: the helm stays on until the player chooses after the kneel; he rests both hands open on his knees (the board had the sword laid flat only).",
   "Kept: the salute card, the slower push for the good band, the cooler frame for evil, the shield lock from behind, the leather creak on the ward, the kneel with the sword laid flat.",
   "Open question for Systems: whether Wade's ward is fixed (tier 2) or adapting (tier 3). The board said tier 2, the bark says adapting; the direction describes the ring only."],
 "Cassius roof":["Confirmed the board's order and camera. The moon is cracked on the roof because the Seal Break (sc_4_06) comes before the Overtime race (sc_4_07) and the roof (sc_4_07a).",
   "Replaced the frosting tile at the start: the frost now grows under his boots through the scene and is the only trace after he is gone. The tile is clear in line a.",
   "Added the lit red notches up both forearms to line c_s2 (the art bible's own detail), so the hands-open beat reads as proof of what he paid.",
   "Added beats for the two player replies and `d` (the board omitted them), and kept his staging cold: no pleading, no tears.",
   "Replaced `Cassius motif, four tritone bells` with the cue sheet's description of his motif (four notes a tritone apart, bells struck backwards, no choir); it plays once, on line e."],
 "Cassius last words":["Confirmed the door-line framing and the kneel.",
   "Added the notches as the clock of the scene: one goes dark on a_s2 and all of them on e, which is how 'keeping young is easy' reads on screen.",
   "Replaced `A single held note as the walls remember` with `celestial_moon`'s tone, which carries into the stair of seven: the prison walls hear him die, and that is the first sign the thing inside is awake.",
   "Added beats for both replies (`c`, `d`) and made the grey light the first warm tone in the room, not a flash.",
   "Kept staging irredeemable: he asks to be known and does not ask to be forgiven, and nothing in the staging softens the Cult leader."]}
