# Ambient NPC chatter: short overheard exchanges for the city areas, the region settlements and the roads, by time of day and weather.
# Pools are amb_<place>_<slot>_<n>; the game picks one when the player passes within 8 m of two idle NPCs with that place and slot.
# Slots: dawn, day, dusk, night, rain, and the region's own weather (chime, thunderstep, veil, blizzard, fog) and act4 (the dark districts).
# Districts follow Claude/systems/Districts_and_services_v1_OPTION.md; settlements follow property.json worldHomes. Placeholders for Luna.
from lib import *
import lib
A=[
 # ----- City: the seven districts -----
 ("lumen_ring","dawn",("Lamplighter","Last one. Every morning I think I'll leave one lit, just to see."),("Baker","And every morning you don't.")),
 ("lumen_ring","day",("Arcade kid","My mum says the pillars are older than the city."),("Other kid","Nothing's older than the city. That's what a city is.")),
 ("lumen_ring","night",("Old man","Second moon's bright tonight."),("Old woman","Bright enough to read by. My gran used to say that.")),
 ("lumen_ring","rain",("Stall-keeper","Under the arcade, come on, I won't charge for the dry."),("Shopper","You'll charge for something.")),
 ("citadel_spine","day",("Guard","Causeway's backed up again. Three carts and a goat."),("Guard","Fine the goat.")),
 ("citadel_spine","night",("Bell-keeper","Rang it once too often last week. Nobody noticed."),("Guard","I noticed. I just didn't say.")),
 ("citadel_spine","dusk",("Prisoner's wife","He only took bread."),("Guard","Then he'll only be in a while.")),
 ("crown_terraces","day",("House steward","The Solari want the garden moved two feet left."),("Gardener","The garden's been there two hundred years.")),
 ("crown_terraces","night",("Footman","They're dancing again. Fourth night running."),("Maid","They dance when they're frightened. Haven't you noticed?")),
 ("crown_terraces","rain",("Retainer","Keep your boots off the white stone."),("Courier","It's raining on the white stone. Tell the rain.")),
 ("inkward","day",("Student","Field Grammar again. I dream in it now."),("Student","Dream me the answer to question nine.")),
 ("inkward","night",("Astronomer","The false moon moved. A hair. Write it down."),("Apprentice","You said that last month.")),
 ("inkward","dawn",("Librarian","Someone's been in the closed stacks."),("Scholar","Someone's always been in the closed stacks. That's why they're closed.")),
 ("warrenrow","day",("Hall cook","Soup's thin again. The Almoner's people took the good pots."),("Porter","They'll bring them back with more names in the book.")),
 ("warrenrow","night",("Child","There's somebody under the street. I heard them."),("Mother","That's the pipes. Go to sleep.")),
 ("warrenrow","rain",("Stall-keeper","Rain gets in everywhere down here."),("Neighbour","So do people. Shift up.")),
 ("dustveil","day",("Trader","Three for a mark. Two if you look honest."),("Buyer","How honest?")),
 ("dustveil","night",("Runner","Undercity's closed tonight. Syndicate business."),("Fence","Syndicate business is all business.")),
 ("dustveil","dusk",("Gate guard","Last carts in. Last carts in!"),("Carter","I'm the last cart. I'm always the last cart.")),
 ("veinworks","day",("Crew boss","Crystal's coming out cloudy. Third batch."),("Cutter","It's the water. It's always the water.")),
 ("veinworks","night",("Night crew","Shift's done. My hands don't believe me."),("Night crew","Mine stopped believing anything years ago.")),
 ("veinworks","rain",("Docker","Cranes are stopped. Too slick."),("Docker","Good. I'll be in the tavern, stopping with them.")),
 # ----- City: the five areas -----
 ("civic_heart","day",("Clerk","Permits all morning, and a hearing after lunch."),("Clerk","Do you ever wonder what we're permitting?")),
 ("civic_heart","dusk",("Petitioner","Third day in the line."),("Petitioner","Fourth for me. I've made friends.")),
 ("parkside","day",("Father","Don't feed the swans."),("Child","They're feeding themselves. I'm just helping.")),
 ("parkside","night",("Courting girl","You said you'd show me the stars."),("Courting boy","They're up there. I'm getting to it.")),
 ("east_farms","dawn",("Farmer","Aqueduct's low."),("Farmer's son","Then I'll carry. Again.")),
 ("east_farms","rain",("Farmer","Finally."),("Farmer's wife","Don't say finally. It hears you and stops.")),
 ("outskirts","day",("Settler","Riders came through at dawn. Windborne. Didn't stop."),("Gate guard","They never stop. Except when they want something.")),
 ("outskirts","night",("Gate guard","You hear that out past the wall?"),("Gate guard","No. And neither do you.")),
 ("old_castle_town","day",("Pilgrim","Is the King in?"),("Townsman","The King's always in. Nobody's seen him go out.")),
 ("old_castle_town","night",("Townswoman","Lights in the castle again. Up in the high rooms."),("Townsman","Knights don't sleep. Everyone knows that.")),
 # ----- City in Act 4: the dark districts -----
 ("city","act4",("Neighbour","They've lost the farm road. My cousin's out there."),("Neighbour","Then pray, and bar the door.")),
 ("city","act4",("Lamp-tender","Half the Ring's dark. I've no tallow."),("Guard","Light what you can. Leave the rest.")),
 ("city","act4",("Child","Is it the end?"),("Grandmother","It's the middle. Ends are quieter than this.")),
 # ----- Region settlements -----
 ("quarry_village","day",("Quarryman","Mattis is up on the ridge counting smokes again."),("Quarryman","Somebody has to.")),
 ("quarry_village","dusk",("Widow","Roses need water."),("Neighbour","Everything needs something.")),
 ("warden_village","chime",("Warden","There. Did you hear the low one?"),("Warden","I hear all of them. That's the trouble.")),
 ("warden_village","night",("Old Warden","The Shards are quiet tonight."),("Young Warden","They're listening for something.")),
 ("cutters_hamlet","blizzard",("Cutter","Stove's out at the headman's."),("Cutter","Then he'll be at ours. Put the kettle on.")),
 ("cutters_hamlet","day",("Cutter","Good ice this year. Clear right through."),("Cutter's girl","You can see the fish in it. They look surprised.")),
 ("windborne_camp","thunderstep",("Rider","Feel it in your teeth? Two hours."),("Rider","One. Move the herd.")),
 ("windborne_camp","night",("Clan elder","Sing the riders' verse."),("Child","The sad one?"),),
 ("windborne_camp","dawn",("Rider","Camp moves at noon."),("Rider","Camp always moves at noon. Noon is a Clan god.")),
 ("reefborn_village","day",("Net-mender","Koi count's down."),("Diver","Everything's down. Except the Legion. They're up.")),
 ("reefborn_village","fog",("Fisher","Can't see the end of the jetty."),("Fisher","Then don't walk to the end of the jetty.")),
 ("reefborn_village","night",("Child","The bell rang under the water."),("Mother","It rings for the old fleet. Hush.")),
 ("canopy_village","veil",("Weaver","The trees moved again. My room's on the other side now."),("Kin elder","Then you've a new view. Be grateful.")),
 ("canopy_village","day",("Kin child","Bryn says the stranger's nice."),("Kin child","Bryn says everyone's nice.")),
 ("canopy_village","dusk",("Healer","The coughing's quieter tonight."),("Weaver","Don't say it out loud.")),
 ("outskirts_city","day",("Clerk","Another one went past the storm line."),("Trader","Came back?"),),
 ("outskirts_city","night",("Settler","Glass dust on the windows again."),("Settler","Wipe it before it scratches.")),
 ("deep_warren_village","day",("Listener","Footsteps on the stair. Heavy. A human."),("Listener","Let them come. They walk like they're sorry.")),
 ("deep_warren_village","night",("Warrenkin elder","Sing it shut."),("Warrenkin singer","My throat's tired."),),
 # ----- Roads -----
 ("road_crowns","day",("Pilgrim","Is it far to the observatory?"),("Quarryman","Further than it looks. Everything here is.")),
 ("road_crowns","rain",("Carter","Road's mud to the axle."),("Walker","Then walk. Like me. Smugly.")),
 ("herds_highway","day",("Trader","Caravan's two days behind."),("Rider","Caravans are always two days behind.")),
 ("herds_highway","thunderstep",("Hollis Dray","Off the road. Lightning likes the ruts."),("Carter","Lightning likes everything out here.")),
 ("herds_highway","night",("Rider","No fires tonight. Pack Hunters."),("Trader","Then I'll be cold and alive.")),
 ("coast_road","day",("Fisher","Stormcallers are out in the bay."),("Fisher's wife","Then stay in. Nobody argues with the Stormcallers.")),
 ("coast_road","rain",("Pilgrim","Is it always this wet?"),("Reefborn","Only on days ending in a tide.")),
 ("grove_road","chime",("Pilgrim","It's singing. The whole forest."),("Warden","Keep walking. Don't follow the voices.")),
 ("grove_road","dawn",("Warden","Prints on the road. Inkward boots."),("Warden","Thieves. Or students. Same thing.")),
 ("veil_floor","veil",("Kin scout","Path's changed."),("Kin scout","Path's always changed. Read the bark.")),
 ("veil_floor","night",("Kin scout","Hear that?"),("Kin scout","Nothing. The birds stopped.")),
]
cnt={}
for row in A:
    place,slot,(aw,al),(bw,bl)=row
    k=f"{place}_{slot}"; cnt[k]=cnt.get(k,0)+1
    conv(f"amb_{k}_{cnt[k]}",f"Ambient chatter ({place}, {slot}). Overheard, never addressed to the player.","a",[N("a",aw,al,next="b"),N("b",bw,bl)],"Ambient chatter",
         f"Passing two idle NPCs in {place} at {slot}"+(" (Act 4, a dark district)" if slot=="act4" else ""),f"{aw} / {bw}")
lib.write(["ambient","/mnt/project-files/v9-plan/scripts/ambient"],"Ambient chatter: where and when each exchange plays","PLAY_WHEN.md")
