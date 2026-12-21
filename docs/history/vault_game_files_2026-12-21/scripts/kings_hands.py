# The King's hands: the ten fingers of the King's guard, the mirror of Cassius's hand (his five priests) [Oriid via coordinator - 17:03 - 12/02/2026].
# Each finger is weaker than a priest; 3 or 4 fight at priest level (Claude's reading, confirmed by the coordinator 17:09). Ids: king_finger.<id>.
# Design: Claude/story/Kings_hands_v1_OPTION.md. Names other than Aldric Sterling (Seats of power) are Claude's placeholders for Luna.
import json, os
F=[
 # id, name, hand, finger, tier, weapon or power, role, fate
 ("sterling","Aldric Sterling","right","thumb","priest","A Kinetic-forged tower shield and a short sword; no power. Fights like a wall that moves",
  "Commands the public King's Guard from the Citadel Spine. Knows the left hand exists and does not command it (Seats of power)",
  "Holds the Citadel stair in Act 4. Lives if the Spine survives the District Price; otherwise falls on the stair, and the names stair gains his"),
 ("brand","Sela Brand","right","index","priest","A long Volt-touched lance. One of the rare wielders: she was struck by a Thunderstep storm as a child and kept a little of it",
  "The Guard's field captain; first to ride out. Leads the walls in the Act 2 Beast assault",
  "Can die in the Beast assault if the player doesn't reach the east wall in time (Act 2). If she lives, she leads the Overtime run with Rhen (Act 4)"),
 ("holt","Garran Holt","right","middle","lesser","Two-handed mace and a drillmaster's whistle",
  "Trains the Guard's recruits in the Spine yard. Offers the player sparring and the Guard's first work orders",
  "Lives through the game. Retires in every Epilogue except Damnation, where the yard is empty"),
 ("rook","Tamsin Horne","right","ring","lesser","Halberd and a herald's horn",
  "The King's herald at the Festival Dais",
  "Killed by Cassius on the Dais in the Prologue. Her horn is found on the names stair in Act 1"),
 ("arden","Pip Arden","right","little","lesser","A runner's knife",
  "The youngest finger, a message runner, sixteen",
  "Killed by Cassius on the Dais in the Prologue, shielding the herald. A Festival child can be told his name"),
 ("vale","Dame Ysra Vale","left","thumb","priest","The King's Guard Flechette (canon): marked knives she blinks to. Hoarfrost wielder, one of the rare ones",
  "Head of the Order of the Veiled Flame in the Old Castle. The Veiled knight who invites the player (a3_old_castle_invite)",
  "On the Iron Seal she kneels to the player and rules beside them through the Flame. On a good run she survives and returns the Flechette to the King's vault. She dies at the Seal Break only if four or more priests live"),
 ("mask","Orren Mask","left","index","priest","Flechette and smoke vials; no power. The Flame's hunter of Cult cells",
  "Has hunted the Cult for twenty years and never caught a priest. Carries his grandfather's signet ring",
  "The ring is one of Cassius's eyes (Oriid 17:03): the Unknown has watched the Flame through it for generations, and Orren never knew. Revealed in Act 4 by the Reader's ledger or the Shepherd's kill board. The player can tell him (he breaks it and lives, shamed, and fights at the moon gate) or keep it quiet and feed the Cult false moves through it (Iron road, major choice). If neither, the Cult learns the Flame's Act 4 plan and he dies at the Seal Break"),
 ("wren","Brother Callum Wren","left","middle","lesser","A staff and a reading glass; no power",
  "The Flame's archivist. Keeps the King's records and the First King's real letters",
  "Gives the player Field Grammar page .3 after the Flame's Test. Dies at the Seal Break if any priest lives; otherwise teaches at Inkward in the Epilogue"),
 ("hesk","Hesk","left","ring","lesser","A jailer's chain and keys",
  "Keeper of the jail island off the Citadel Spine. Speaks only to prisoners",
  "Opens the jail in Act 4 so its prisoners can fight for their districts, if the player asks. Lives"),
 ("fane","Nell Fane","left","little","lesser","A Flechette, only one knife",
  "A novice of the Flame, guarding the Dais from the crowd in plain clothes",
  "Killed by Cassius on the Dais in the Prologue. Her one knife is the first Flechette the player sees, left on the Dais stone"),
]
out={"schemaVersion":1,"status":"DRAFT","source":"[Oriid via coordinator - 17:03 - 12/02/2026] the King's guard has ten fingers for two hands, each weaker than a priest, 3 to 4 at priest level. Names are Claude's placeholders except Aldric Sterling",
 "idPrefix":"king_finger.","hands":{"right":"The open hand: the public King's Guard, the Citadel Spine","left":"The hidden hand: the Order of the Veiled Flame, the Old Castle"},
 "tiers":{"priest":"Fights at a priest's level (tier 3 adapting ward if ever fought). Four fingers","lesser":"Weaker than a priest: a tier 2 fixed ward at most. Six fingers"},
 "prologueDead":["rook","arden","fane"],"eyeHolder":"mask",
 "fingers":[{"id":i,"flag":f"king_finger.{i}","name":n,"hand":h,"finger":fi,"tier":t,"arms":a,"role":r,"fate":fa} for i,n,h,fi,t,a,r,fa in F]}
assert sum(1 for x in F if x[4]=="priest")==4 and len(F)==10
for d in ["kings_hands","/mnt/project-files/v9-plan/scripts/kings_hands"]:
    os.makedirs(d,exist_ok=True); json.dump(out,open(os.path.join(d,"kings_hands.json"),"w"),indent=1,ensure_ascii=False)
print("fingers",len(F))
