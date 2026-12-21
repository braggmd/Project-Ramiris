# Law and wanted-level barks for guards and townsfolk. Numbers follow Claude/systems/Crime_and_wanted_numbers_v1_OPTION.md
# (levels 1 Noticed, 2 Wanted, 3 Hunted, 4 Manhunt, 5 Bounty; recognition; fines, bribes, hunters, the dead remember).
# One line per file, picked at random from the pool with the same <role>_<context> prefix. {fine} and {name} are filled by the game. Placeholders for Luna.
from lib import *
import lib
P=[
 # ---- Level 1 Noticed: the nearest patrol guard warns or fines ----
 ("guard","l1","Patrol guard","Oi. I saw that. Don't make me see it twice.","Level 1, the guard has eyes on the player"),
 ("guard","l1","Patrol guard","That's {fine} on the spot, or we can do this the long way. The long way has paperwork.","Level 1, the guard reaches the player"),
 ("guard","l1","Patrol guard","Not on my street, friend.","Level 1, the guard has eyes on the player"),
 # ---- Level 2 Wanted: 2 to 3 guards, non-lethal ----
 ("guard","l2","City guard","There! Hood, that way!","Level 2, a guard spots the player"),
 ("guard","l2","City guard","Batons only. The Captain wants them breathing.","Level 2, guards closing in"),
 ("guard","l2","City guard","Lost them. Check the barrels. They always try the barrels.","Level 2, the search, player hidden"),
 # ---- Level 3 Hunted: 4 to 6 guards and a baton sergeant across the district ----
 ("sergeant","l3","Baton sergeant","Close the street. Both ends. Nobody leaves without showing me their face.","Level 3, the sergeant arrives"),
 ("sergeant","l3","Baton sergeant","You've had your fun. Now you'll have a night in the cells.","Level 3, the sergeant sees the player"),
 ("guard","l3","City guard","Ring the bell! Ring the district bell!","Level 3, a guard at a bell post"),
 # ---- Level 4 Manhunt: King's Guard squads and a power-using officer; rail stations close ----
 ("kings_guard","l4","King's Guard","By order of the Council. Kneel and show your hands.","Level 4, a King's Guard squad sees the player"),
 ("kings_guard","l4","King's Guard","Stations are shut. There's nowhere to ride to.","Level 4, near a closed rail station"),
 ("officer","l4","Guard officer","They channel. Spread out. Nobody stands in a line.","Level 4, the power-using officer arrives"),
 ("officer","l4","Guard officer","I can do what you do. I just do it with a warrant.","Level 4, the officer faces the player"),
 # ---- Level 5 Bounty: hunters in the world ----
 ("hunter","l5","Bounty hunter","{bounty} on your head. Nothing personal. It's very much about the money.","Level 5, a hunter finds the player outside a safe place"),
 ("hunter","l5","Bounty hunter","The Gate Ward Office says alive is worth more. I'm not fussy.","Level 5, a hunter finds the player"),
 ("guard","l5","City guard","That's the one off the Gate Ward board. Don't be a hero. Go and get the sergeant.","Level 5, a guard recognises the player"),
 # ---- Search ended ----
 ("guard","lost","City guard","Gone. Write it up as gone.","Heat falls a level after the search ends"),
 ("guard","lost","City guard","They'll turn up. They always do.","Heat falls a level after the search ends"),
 # ---- Caught: fines, cells, hearings ----
 ("guard","caught","City guard","{fine}. Pay it and walk, or don't and sit.","Caught at level 1 or 2"),
 ("guard","caught","City guard","I'll take the goods as well. Don't look at me like that, they weren't yours.","Caught at level 2 with hot goods"),
 ("sergeant","caught","Baton sergeant","One night in the cells. The bread's stale and the company's worse.","Caught at level 3"),
 ("kings_guard","caught","King's Guard","You'll answer at the Council Hall. Or you'll work it off for the Guard. Choose.","Caught at level 4"),
 # ---- Bribes: half the fine, Wary or better Guard Standing; one in three refuses ----
 ("guard","bribe_yes","City guard","I didn't see anything. I'm very short-sighted. It's a condition.","Bribe accepted"),
 ("guard","bribe_no","City guard","Put that away before I add it to the fine.","Bribe refused (one in three)"),
 ("guard","bribe_no","City guard","I've a daughter in the Guard. I'll not have her see me take that.","Bribe refused (one in three)"),
 # ---- Recognition ----
 ("guard","unknown","City guard","Hooded, middling height, walked like they owned the street. That's half the Ring.","A crime logged as an unknown person (recognition below 40%)"),
 ("guard","watch","City guard","Somebody did a job round here last night. Keep your hood down, eyes open.","The day after an unknown-person crime, in that district"),
 ("guard","clothes","City guard","That coat. I've seen that coat. Where've I seen that coat?","Wearing clothes remembered from a crime, within 2 in-game days"),
 # ---- Witnesses ----
 ("witness","report","Townsperson","Guard! Guard! They're doing it again!","A witness runs to report"),
 ("witness","report","Townsperson","I saw your face. I'm going to the bell.","A witness runs to report"),
 ("witness","paid","Townsperson","I didn't see anything. I was looking at a pigeon.","The player pays a witness off"),
 ("witness","scared","Townsperson","All right! All right. I'm going home. I'm going home now.","The player scares a witness off"),
 # ---- Townsfolk by wanted level ----
 ("townsfolk","l1","Townsperson","Mind yourself. The guard's been looking at you.","Level 1, passing a townsperson"),
 ("townsfolk","l2","Townsperson","Don't run past my stall, don't run past my stall, don't...","Level 2, the player runs past"),
 ("townsfolk","l3","Townsperson","Inside now, and bar the door.","Level 3, townsfolk clear the street"),
 ("townsfolk","l4","Townsperson","The bells, all of them. What did they do?","Level 4, the district bells ring"),
 ("townsfolk","l5","Townsperson","That's them. Off the board. Don't look, just walk.","Level 5, a townsperson recognises the player"),
 # ---- The dead remember ----
 ("townsfolk","dead","Townsperson","You. You were the one. I woke up in the relief hall and my wife was crying.","A citizen the player killed, the next day"),
 ("townsfolk","dead_family","Townsperson","Don't come near my father again. We know what you did.","The family of a citizen the player killed, for 3 in-game days"),
 # ---- Other law ----
 ("house_retainer","l2","House retainer","This is House ground. The House answers first, and the House doesn't use batons.","A crime on a House estate"),
 ("syndicate","debt","Syndicate collector","You did that on our turf. No warrant. Just a debt. {debt}, and we're friends again.","A level 1 or 2 crime on Syndicate turf"),
 ("kings_guard","castle","King's Guard","Not here. Never here. Hands where I can see them.","Any crime in the Old Castle or the Council Hall (starts at level 3)"),
 ("fire_brigade","help","Fire brigade","You've got the water in you? Then put it here! Here!","The player helps put out a fire with Aqua"),
 ("fire_brigade","stop","Fire brigade","Out of the way! There's people in there!","The player gets in the brigade's way"),
 # ---- Standing and fame ----
 ("guard","honoured","City guard","Evening. Anything you need, just say.","Guard Standing honoured, a quiet street"),
 ("guard","hostile","City guard","I'm watching you. We're all watching you.","Guard Standing hostile, a quiet street"),
 ("townsfolk","fame_good","Townsperson","That's them. From the songs. Buy them a drink, somebody.","Act 3 on, ws.fame good"),
 ("townsfolk","fame_evil","Townsperson","Don't catch their eye. You hear what they did out on the Reach?","Act 3 on, ws.fame evil"),
 # ---- Co-op ----
 ("guard","coop","City guard","There's two of them! Get the other one!","Co-op, both players seen together with one warrant"),
]
cnt={}
for role,ctx,who,line,when in P:
    k=f"{role}_{ctx}"; cnt[k]=cnt.get(k,0)+1
    conv(f"lb_{k}_{cnt[k]}",f"Law bark ({role}, {ctx}). One line; the game picks one from the lb_{k}_* pool.","b",[N("b",who,line)],"Law barks",when,who)
lib.write(["law_barks","/mnt/project-files/v9-plan/scripts/law_barks"],"Law and wanted barks: when each plays","PLAY_WHEN.md")
