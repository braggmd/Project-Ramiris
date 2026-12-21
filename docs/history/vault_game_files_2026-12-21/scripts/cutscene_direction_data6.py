# Direction data, part 6 (story thread, 2026-12-04): Stone Day, the Act 2 to 3 turn, the five priest falls, Cassius falls, the window.
# Light rules as part 1: dusk key, amber lamps against blue-violet shadow, shadows never black, flat materials, no outlines.
from cutscene_direction_data2 import D, ENV, POR, CAST
D("cs_1_stone_day","Act 1 opens at the temple (Oriid 12/03). An ordinary rite on an ordinary morning; nobody in the line expects to be chosen.",
 "Early morning, cool and clear; the temple stone pale gold where the low sun hits it, blue-violet in the porch shadow. The youths in plain holiday clothes, the only warm hues.",
 "region_verdant_crowns","step 1","Light morning strings over a bird or two; the music thins to one held note as the camera reaches the Stone.",
 ["art/tools/tomb_moon_priests.html (temple)",CAST],["region_verdant_crowns"],[
 ("Wide from the road, the temple small against the mountain, the city haze below","The temple on its shelf of rock; a few figures on the steps","Wind, a far bell, birds"),
 ("Side-light along the queue, long morning shadows","Youths shuffle, fidget, one is scared and hides it badly","Low chatter, a nervous laugh"),
 ("The Stone in shade with one bar of sun on it","The keeper waits beside it, patient, bored","Chatter ducks; one footstep","music thins to one note")])
D("cs_3_six_faces","The act turn from Pressure to the open board. The enemy finally has faces, and the city hands the player the hunt.",
 "Civic Heart morning, grey-gold; the board lit flat by a high window. The drawings are charcoal on cream; Cassius's face is the only one drawn with care.",
 "lucendra_civic_heart","step 2","The Civic Heart theme at half strength; it drops out under Aldric's line and comes back fuller on the last shot.",
 ["art/tools/keepers_priests.html (priests)",POR+" (Aldric neutral)","art/tools/city_viewer.html (Council Hall)"],["lucendra_civic_heart"],[
 ("Wide on the Hall steps, morning crowd, paper everywhere","Clerks pin sheets; people crowd the board","Paper, pins, a crowd murmuring"),
 ("Flat light on the board; six charcoal faces in a row","Camera slides along the row and stops on Cassius","The murmur falls away; one pin pushed in"),
 ("Aldric half-lit by the window, tired, steady","He speaks only to the player; the crowd hears anyway","His line clean over room tone","music out under the line"),
 ("The player in front of the board; the crowd parts a little","The player turns from the board toward the doors","Doors open; street noise rises","theme returns fuller")])
FALLS={
 "almoner":("Relief hall, cots in rows, warm lamp-amber gone thin; her crimson sash the only strong hue.","Her ledger open on the floor, names in a neat hand."),
 "shepherd":("Pens at dusk, iron and straw, the light low and orange-grey; his grey robe blends into the fence.","The crook across his knees; empty pens behind."),
 "mender":("Lab light, cold green-white from the tanks; the sludge inside still and black.","He sits against the tanks; his hands in his lap, palms up."),
 "reader":("Stacks and lamplight, warm and dusty; the stolen pages pale as they spill.","Pages fan across the floor; he reaches for the nearest."),
 "chandler":("A dimmed hall coming back up to amber, one fixture at a time; her face lit from below as each lamp returns.","Her hand slides off the valve; she counts the lights."),
}
for pid,(light,block) in FALLS.items():
    D(f"cs_hunt_{pid}_fall",f"The {pid.title()} beaten: a priest kneels, and the room shows what they twisted. The take-or-kill choice comes after, in talk.",
     light+" No wound is ever shown; the priest is whole and diminished.",
     "sting_priest_withdraws","step 0","The hunt cue cuts on the first shot. A single low string under the priest's line; silence on the last shot, held for the choice.",
     ["art/tools/keepers_priests.html (priests)","art/tools/bosses_fight_looks.html"],["sting_priest_withdraws","hunt_horns"],[
     ("Wide from above, the arena quiet, dust settling","The priest goes down to one knee","The fight's last echo, then quiet","hunt cue cuts"),
     ("Close on the thing they twisted",block,"One small sound of the object; breath"),
     ("The priest's face, eye level, lit by the room","They speak to the player, or past them","The line, quiet; a low string under it"),
     ("The player, held","The player stands over them; the choice waits","Silence","none")])
D("cs_5_cassius_falls","Cassius falls in every ending. A long life ends without ceremony, and his corruption lets go of the Wardens across the land.",
 "The door's grey-green core light; Cassius's candle guttering amber to nothing. The far wall shot is dusk, the Warden a dull grey shape against the sky.",
 "cult_choir","step 5 to 0","The choir loses voices one by one over the first two shots until only the low note is left; it stops dead on the Warden's fall. The last shot is room tone.",
 ["art/tools/tomb_moon_priests.html",POR+" (Cassius neutral)","art/tools/slice_cast.html (Warden)"],["cult_choir","sting_cassius"],[
 ("Cassius in candle-amber, the core dim behind","He sinks to his knees, then sits back on his heels","Cloth, a long breath","choir loses voices"),
 ("Tight on the candle","The flame shrinks to a bead and goes out","A small hiss; the last choir note"),
 ("Dusk on a far wall, wind; a lone Warden in silhouette","It stands very still, then drops straight down like cut rope","Wind; one heavy fall far off","choir stops dead"),
 ("The player before the open door, cold light beyond","The player looks past the body to the door","Room tone only","none")])
D("cs_5_window","The Celestial reveal. The player learns where they are and what the world is: dead, except home. Then it notices them.",
 "Inside the hall: cold moon-stone white with bruise-violet shadow. Through the window: a black world with a wet sheen, and one green spot glowing like a coal. The only warm light is the player's.",
 "celestial_moon","steps 0, 3","The Celestial's tone only, very low, from the first shot; it swells on the green shot and stops on the last line, leaving silence.",
 ["art/tools/moon_prison.html","art/tools/moon_halls_kit.html","art/Final_boss_Celestial_art_v1_OPTION.md"],["celestial_moon","sting_celestial"],[
 ("Ultra wide, the hall dwarfing the player, the window a wall of black","The player steps in","Footsteps with a long echo","celestial_moon tone in, low"),
 ("Through the glass: the black planet filling the frame","Nothing moves out there","Silence under the tone"),
 ("Long lens on the one green spot","Slow push toward it","The tone swells; a faint warm chord under it, only here"),
 ("The player from behind, the hall vast and dark beyond","The player turns, slowly","Everything stops","sting_celestial on the cut")])
