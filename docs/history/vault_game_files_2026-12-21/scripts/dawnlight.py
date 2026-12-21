# The First King's tomb, the Dawnlight labyrinth, scripted room by room (2026-12-03, coordinator relay 20:23Z).
# Layout: story/Labyrinth_interiors_Thrum_Draw_Dawnlight_v1_OPTION.md (rooms dawn_r1..r6). Keeper twist and look: the Keeper Fight Looks page
# (the King's Shadow fights with the player's own kit; the last phase is pure blade and parry; Cassius as he was in the First War, unlit
# black, violet haze, a long blade, a seven-colour ward; breaks only count in the light cycle).
# Existing talk kept and placed: lab_dawn_echo, lab_dawn_keeper, lab_dawn_end, lab_dawn_trial_door (labs.py), bf_kings_shadow_intro
# (boss_fights.py), bs_keeper_kings_shadow_* (boss_talk), kt_dawnlight_* (kings_trials). Onboarding cards placed: lp_glyph, lp_weave, lp_flare, lp_shroud.
# Theme: move only where the light is; rushing means waiting for the next cycle. Never punished, only slower.
# Canon kept: Cassius is just Archon (no title in these lines); Shadow only as Dawnlight's dark twin; Saiya gave up Dawn Light to escape the lab.
# Writes scripts/kings_tomb/ (talk). DRAFT.
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import N, O, conv, write, no_three
HERE=os.path.dirname(os.path.abspath(__file__))
SC="Dawnlight"
def cards(id,c,lines,when,need=None,speaker=None):
    for _,l in lines: no_three(id,l)
    conv(id,c,"n0",[N(f"n{i}",w,l,next=(f"n{i+1}" if i+1<len(lines) else None)) for i,(w,l) in enumerate(lines)],SC,when,speaker or lines[0][0],need=need)
SAIYA=["comp.saiya.state=party"]; LIRAEL=["comp.lirael.state=party"]; WADE=["companion.wade.loyal"]; S="The King's Shadow"

# ---------- the approach: the temple floor opens on the Sunstone Waste ----------
cards("ft_floor","The NW temple floor opens in Act 5 on the Sunstone Waste.",[
 ("Narration","The old temple floor has opened on a stair of pale old stone going down into warm air."),
 ("Narration","At the bottom, sand to every edge of the world, and a sun so slow you can watch it not move.")],
 "At the temple floor with labyrinth.dawnlight.known, first time",need=["labyrinth.dawnlight.known"],speaker="Narration")
cards("ft_door","The tomb door at the centre of the Waste.",[
 ("Narration","The tomb is a low dome of grey stone half buried in the sand. The door is old grey stone too, and covered in marks you can't read."),
 ("Wall plaque","WAIT FOR ME.")],
 "At the tomb door, first time",need=["labyrinth.dawnlight.known"],speaker="Narration")
cards("ft_door_saiya","At the tomb door with Saiya. She gave up Dawn Light to escape the lab.",[
 ("Saiya","The other thing I gave away. It's in there, isn't it. I can feel it, like a tooth that isn't there anymore."),
 ("Saiya","Go and get it. I'll be right behind you. Don't make me watch you wait, though. I'm no good at it.")],
 "At the tomb door with Saiya in the party",need=["labyrinth.dawnlight.known"]+SAIYA)
# ---------- r1 The Long Light ----------
cards("ft_r1","The Long Light. Light crosses the floor on a slow cycle; outside it the player is pushed back to the door.",[
 ("Narration","A bar of sunlight comes in through a slit in the roof and crawls across the floor. Everywhere else is dark and very cold."),
 ("Wall plaque","WALK WITH IT.")],
 "Entering dawn_r1",speaker="Narration")
cards("ft_r1_push","The Long Light: the dark pushes the player back to the door.",[
 ("Narration","You step out of the light and the dark leans on you, gently, all the way back to the door. The light keeps crawling. It'll come round.")],
 "The first push-back in dawn_r1",speaker="Narration")
cards("ft_r1_glyph","The Long Light: the glyphs on the old stone glow where the light touches (lp_glyph plays at r3, when Dawnlight is held).",[
 ("Narration","Where the sun crosses the wall, marks in the old stone glow for a moment and go dark again behind it.")],
 "The first time the light crosses the glyph wall in dawn_r1",speaker="Narration")
# ---------- r2 The Waiting Room ----------
cards("ft_r2","The Waiting Room. A sealed door that opens only after the player stands still in the light for one full cycle.",[
 ("Narration","A small square room with a sealed door and a patch of light on the floor exactly big enough for one person."),
 ("Wall plaque","STAND HERE. DO NOTHING. IT IS HARDER THAN IT SOUNDS.")],
 "Entering dawn_r2",speaker="Narration")
cards("ft_r2_fidget","The Waiting Room: the player moves before the cycle ends and the count starts again.",[
 ("Narration","You shift your weight. Somewhere in the door, something patient starts counting again from the beginning.")],
 "The first restart in dawn_r2",speaker="Narration")
cards("ft_r2_open","The Waiting Room: one full cycle stood still; the door opens (dawn_waited).",[
 ("Narration","The light goes all the way round you and comes back. You haven't moved. The door sighs open as if it had been holding its breath too.")],
 "One full cycle stood still in dawn_r2; sets dawn_waited",speaker="Narration")
cards("ft_r2_lirael","The Waiting Room with Lirael.",[
 ("Lirael","Sit with me, if you like. It goes quicker with two. It doesn't really, but it feels like it.")],
 "Entering dawn_r2 with Lirael in the party",need=LIRAEL)
# ---------- r3 The Open Hand: Dawnlight granted ----------
cards("ft_r3","The Open Hand. Dawnlight is held up by the First King's echo; the player takes it.",[
 ("Narration","An old man made of light stands in the middle of the room with his hand held out, open. There's light in it, the size of a sparrow."),
 ("Narration","He doesn't look at you. He's looking at the door behind you, the way he's looked at it for nine hundred years. You take the light. It's warm.")],
 "Entering dawn_r3, first time; grants power.dawnlight",speaker="Narration")
cards("ft_r3_full","The Open Hand: Dawnlight comes in full form (dawn.full).",[
 ("Narration","It doesn't stop at your hand. It goes all the way in, and for a moment you can see the shape of every bone you have, lit from inside.")],
 "In dawn_r3 with dawn.full",need=["dawn.full"],speaker="Narration")
cards("ft_r3_glyph","The Open Hand: the glyphs answer Dawnlight (lp_glyph plays here).",[
 ("Narration","You lift the light and every mark on the old walls wakes at once. They aren't decoration. They're a sentence, and it isn't finished.")],
 "The first Dawnlight cast near the glyph wall",speaker="Narration")
# ---------- r4 Making Light: a pool to stand in; a foe hides in the dark; Careless flare ----------
cards("ft_r4","Making Light. Dawnlight makes a small pool of light the player can stand in for a short time. The Cult who followed the player wait in the dark.",[
 ("Narration","The next hall has no slit in the roof at all. Somewhere in the dark ahead, robes rustle. The Cult followed you all the way down."),
 ("Wall plaque","WHEN NO LIGHT COMES, MAKE A LITTLE.")],
 "Entering dawn_r4",speaker="Narration")
cards("ft_r4_pool","Making Light: the first pool of light.",[
 ("Narration","You open your hand and a circle of morning spreads round your feet. The dark stands back from it the way a crowd stands back from a fire.")],
 "The first Dawnlight pool in dawn_r4",speaker="Narration")
cards("ft_r4_cut","Making Light: Dawn cut dazzles a hidden adept (lp_weave fits this first fight).",[
 ("Narration","Your blade comes round bright. In the flash, a robed figure you hadn't seen is suddenly very visible and very blind."),
 ("Cult adept","My eyes. What did you do to my eyes?")],
 "The first Dawn cut in dawn_r4",speaker="Narration")
cards("ft_r4_flare","Making Light: the first full-charge Mend gets the light in the player's own eyes (lp_flare plays here).",[
 ("Narration","You pour everything into the mend. It works. It also goes off in your face like the sun off a window, and for a breath you're as blind as they are.")],
 "The first full-charge Mend in the tomb",speaker="Narration")
# ---------- r5 Every Power: one short room per power held ----------
cards("ft_r5","Every Power. One room per power held, each a short puzzle from its labyrinth, done in the light.",[
 ("Narration","A round hall with a door for each power you hold. Over each door, the old marks for it. Over the doors you can't open, the marks are dark."),
 ("Wall plaque","SHOW ME WHAT THEY GAVE YOU.")],
 "Entering dawn_r5",speaker="Narration")
for el,line in [("pyre","One lamp in a dry room. Light it, and only it."),("hoarfrost","A gap and a jug of water. Make the bridge, and cross while it holds."),
 ("volt","Six switches, all open. Close them in order without stopping."),("aqua","A cracked basin, weeping. Mend it before it empties."),
 ("thrum","A wall that sounds solid everywhere but one place. Find it."),("draw","A stone too far away to reach. Ask it to come to you.")]:
    cards(f"ft_r5_{el}",f"Every Power: the {el} room (only if power.{el}).",[("Narration",line)],f"Entering the {el} door in dawn_r5",need=[f"power.{el}"],speaker="Narration")
cards("ft_r5_done","Every Power: all held rooms done.",[
 ("Narration","The last door closes behind you. In the middle of the hall, all your marks are glowing at once, and none of them is louder than the others.")],
 "Finishing every held power's room in dawn_r5",speaker="Narration")
# ---------- r6 The Last Step: the light waits at the edge; lab_dawn_echo plays after ----------
cards("ft_r6","The Last Step. The light stops at the edge of the Keeper's room and waits. The player has to wait with it.",[
 ("Narration","The light runs ahead of you down the last corridor and stops dead at a doorway, as if somebody had told it to stay."),
 ("Wall plaque","NOT YET.")],
 "Entering dawn_r6",speaker="Narration")
cards("ft_r6_rush","The Last Step: the player walks into the dark room before the light is ready.",[
 ("Narration","You step past the light into the dark. The room is very big and very cold, and something in it stands up in your shape. You step back.")],
 "The first time the player crosses into the arena before the light moves",speaker="Narration")
cards("ft_r6_wade","The Last Step with Wade.",[
 ("Narration","Wade stops beside you at the edge of the light. He folds his arms and waits with you, as long as it takes.")],
 "Entering dawn_r6 with Wade at the player's side (companion.wade.loyal). Wade never speaks until ep_wade_home",need=WADE,speaker="Narration")
# ---------- the King's Shadow: bf_kings_shadow_intro, lab_dawn_keeper, then these and the fight lines ----------
cards("ft_shadow_look","The arena: the shadow of Cassius as he was in the First War.",[
 ("Narration","He's young. That's the first thing. A man in unlit black armour with a long blade, and a haze of violet round him like breath on a cold day."),
 ("Narration","His ward turns slowly through every colour you've ever cast. All seven, if you have them all.")],
 "After bf_kings_shadow_intro, before the first strike",speaker="Narration")
cards("ft_shadow_kit","The arena: he answers with the player's own arts.",[
 ("Narration","He throws your own Flame arc back at you, the same angle, the same little hitch at the end you never noticed you did."),
 (S,"You always do that. Did you know?")],
 "The first time the Shadow uses one of the player's most-used arts",speaker="Narration")
cards("ft_shadow_dark","The arena: a break in the dark does not count.",[
 ("Narration","Your blow breaks his guard in the dark, and the dark simply hands it back to him."),
 (S,"Here, it never counts. Stay with me in here. It's easier.")],
 "The first ward break the player lands outside the light",speaker="Narration")
cards("ft_shadow_light","The arena: a break in the light counts.",[
 ("Narration","The light comes round and finds you both. Your blow lands, and this time a colour goes out of his ward and stays out.")],
 "The first ward break landed inside the light",speaker="Narration")
cards("ft_shadow_wait","The arena: the player waits for the light; he talks.",[
 (S,"Waiting again. You've waited all your life. For the bell, and then for somebody to tell you what you are."),
 (S,"I stopped waiting. Look how young I still am.")],
 "The first time the player holds back in the dark for the light to come",speaker="The King's Shadow")
cards("ft_shadow_blade","The arena: the last phase; the ward is gone and it is blade and parry only.",[
 ("Narration","The last colour goes out of him. He drops every power you lent him and lifts the long blade in both hands."),
 (S,"No more tricks. Just you and me, and whoever learned more.")],
 "The final phase begins",speaker="Narration")
cards("ft_shadow_parry","The arena: the first clean parry in the last phase.",[
 ("Narration","Steel meets steel in the light, and for a moment you can see his face clearly. He looks tired. He looks like he's been tired for a very long time.")],
 "The first clean parry in the final phase",speaker="Narration")
cards("ft_shadow_saiya","The arena with Saiya.",[
 ("Saiya","He's using your moves. So use the ones you haven't shown him yet.")],
 "The King's Shadow fight with Saiya in the party, after the first copied art",need=SAIYA)
# ---------- after the Keeper: lab_dawn_end plays, then Shroud and the way out ----------
cards("ft_shroud","After the Keeper: Shroud is learned (lp_shroud plays after this).",[
 ("Narration","Where his shadow fell, a little of the dark is left on the floor. It follows your hand when you crouch, and pools round you like a cloak.")],
 "On labyrinth.dawnlight.keeper, after lab_dawn_end, before lp_shroud",need=["labyrinth.dawnlight.keeper"],speaker="Narration")
cards("ft_exit","The way out: the slow sun moves; the moon gate is open.",[
 ("Narration","Out on the Waste, the slow sun has moved at last. A hand's width, no more. In nine hundred years it hasn't moved at all."),
 ("Narration","High up, the false moon hangs small and gold. For the first time, there's a way to it.")],
 "Leaving the tomb after labyrinth.dawnlight.keeper",need=["labyrinth.dawnlight.keeper"],speaker="Narration")
cards("ft_saiya_after","Saiya after the tomb.",[
 ("Saiya","It's yours now. Properly. Both of the things I gave away ended up in good hands. That's more than I hoped for."),
 ("Saiya","Now let's go and break something very large.")],
 "Leaving the tomb with Saiya in the party after labyrinth.dawnlight.keeper",need=["labyrinth.dawnlight.keeper"]+SAIYA)
write(["/mnt/project-files/v9-plan/scripts/kings_tomb",os.path.join(HERE,"kings_tomb")],"The First King's tomb (Dawnlight), room by room: when each plays","PLAY_WHEN.md")
