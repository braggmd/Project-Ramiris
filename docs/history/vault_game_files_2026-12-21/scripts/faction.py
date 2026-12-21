from lib import *
def test(id,comment,who,line,opts,scene,when):
    nodes=[];oo=[]
    for i,(t,r,kw) in enumerate(opts):
        nid=f"r{i+1}"; oo.append(O(t,nid,**kw)); nodes.append(N(nid,who,r))
    nodes.insert(0,N("open",who,line,options=oo))
    conv(id,comment,"open",nodes,scene,when,who)
# Doors (no Heart)
test("fl_guard_door","Guard line, Door. Aldric notices the player.","Aldric Sterling","You ran the right way on the Spine, that night. The Guard keeps a roll for people like that.",
 [("Put my name on it.","He writes it himself.",dict(set=["fl_guard.door"],standing={"guard":1})),("Not yet.","The roll will be there.",{})],"Guard line","Act 1, at the Muster Stair, if Known with the Guard or household.brin")
test("fl_syndicate_door","Syndicate line, Door. A pickpocket offers a job instead.","Pickpocket","You felt that. Nobody feels that. Want work that pays better than your pockets?",
 [("What kind of work?","The kind with a door at the end of it.",dict(set=["fl_syndicate.door"],standing={"undercroft":1})),("Give it back.","She does, with a grin, and a card with no name on it.",{})],"Syndicate line","Act 1 onward, after ev_dust_pickpocket")
test("fl_houses_door","Houses line, Door. A clerk job in the New Castle.","House clerk","We need a hand that counts and a mouth that doesn't. The pay is honest. Mostly.",
 [("I'll take it.","Desk by the window. Don't open the red ledgers.",dict(set=["fl_houses.door"],standing={"court":1})),("No thanks.","Suit yourself.",{})],"Houses line","Act 1, at the New Castle, if household.pell or Known with the court")
test("fl_scholars_door","Scholars line, Door. The player reads a glyph nobody else can.","Scholar","You read that? Nobody's read that line in a hundred years. Sit. Please sit.",
 [("What does it say?","You tell me. Then we'll talk about the deep stacks.",dict(set=["fl_scholars.door"],standing={"court":1}))],"Scholars line","Act 2, after ev_ink_glyph")
test("fl_tappers_door","Tappers line opens with the first heist.","Tapper","The Houses keep the city's power in a vault. We'd like to borrow some.",
 [("I'm in.","First job's Thalor's vault. Wear soft shoes.",dict(set=["fl_tappers.door"],standing={"undercroft":1})),("Not this time.","There'll be another vault.",{})],"Tappers","Act 2 (Act 1 for a Rogue), after the Syndicate Errand")
# Tappers take split (neutral)
test("fl_tappers_take","Tappers job end. Where the take goes. Neutral except the last job.","Tapper","Take's on the table. Where does it go?",
 [("Down to Warrenrow and Dustveil.","Power back in the lower lattice. The Houses double their guards.",dict(set=["ws.lt.take=poor"],standing={"shelter":1})),
  ("To the Syndicate.","The crew gets bigger jobs.",dict(set=["ws.lt.take=syndicate"],standing={"undercroft":2})),
  ("To me.","You've got the gear now. They noticed.",dict(set=["ws.lt.take=self"])),
  ("Sell it to a rival House.","The robbed House falls a little further.",dict(set=["ws.lt.take=rival"],standing={"court":1}))],"Tappers","After each Tappers job except the last")
# Major tests
test("fl_guard_fence","Guard line, Test. The Syndicate fence. Major choice row 21.","Aldric Sterling","Bring him in alive. What you do with his ledger is your business, until it isn't.",
 [("Turn him in, ledger and all.","He nods. Clean work.",dict(set=["fl_guard.fence_honest"],heart="good",major=21,standing={"guard":2})),
  ("Keep the ledger and pin it on a rival.","He signs the arrest. He doesn't ask whose name is on the frame.",dict(set=["fl_guard.fence_framed"],heart="evil",major=21,adult=True,standing={"guard":1}))],"Guard line","Act 2 to 3, Trusted with the Guard, after catching the fence")
test("fl_tappers_last","Tappers, the last job: the Chandler's power ledger. Major choice row 22.","Tapper","The Chandler's ledger. Every crystal line in the city, on credit. What do we do with it?",
 [("Burn the debts. Give the light back to the lower city.","Half the city wakes up lit and nobody knows why.",dict(set=["ws.fl_tappers.last=gave"],heart="good",major=22,standing={"shelter":2})),
  ("Sell it to the Chandler's buyers.","The buyers wear grey. They pay in full.",dict(set=["ws.fl_tappers.last=sold"],heart="evil",major=22,adult=True))],"Tappers","Act 3, the last Tappers job; opens the Chandler's hunt early")
test("fl_scholars_fragment","Scholars line, Turn. The seal fragment. Major choice row 23.","Scholar","With this, anyone could finish a seal. Anyone.",
 [("Burn it.","She holds it over the lamp for a long time before she lets it catch.",dict(set=["fl_scholars.fragment_burned"],heart="good",major=23)),
  ("I'll keep it.","She hands it over very slowly.",dict(set=["fl_scholars.fragment_kept"],heart="evil",major=23,adult=True))],"Scholars line","Act 3 to 4, Sworn as a Reader")
test("fl_flame_surrendered","Veiled Flame, Test. The surrendered cultist. Major choice row 26.","Veiled knight","He's surrendered. He knows nothing. The Flame doesn't keep prisoners.",
 [("Then the Flame learns to.","She looks at you for a long time. Then she cuts his ropes.",dict(set=["fl_flame.refused"],heart="good",major=26)),
  ("Then I'll do it.","It's quick. She watches the whole time, and nods once.",dict(set=["fl_flame.killed"],heart="evil",major=26,adult=True))],"Veiled Flame","Act 3 to 4, after the Old Castle invite and the Flame's errand")
test("fl_houses_dark","Houses line, Turn. The dark districts. Major choice row 27.","House steward","The House can keep its own districts lit. The rest go dark. Sign here.",
 [("Spend the House's credit on the poor districts instead.","The seal's gone from your hand by morning. The lower lattice stays lit a day longer.",dict(set=["fl_houses.spent_on_poor"],heart="good",major=27)),
  ("Sign.","The Terraces blaze all night. Below them, nothing.",dict(set=["fl_houses.kept_own"],heart="evil",major=27,adult=True,standing={"court":2}))],"Houses line","Act 4, Sworn as a Factor, when the districts start going dark")
test("fl_double_agent","Double agent. Aldric and Rook in the same room.","Aldric Sterling","He wants your name. So do I. One of us is going to be disappointed.",
 [("I'm Guard.","Rook smiles and leaves. You won't see that door again.",dict(set=["ws.fl.double=guard"],standing={"guard":1,"undercroft":-3})),
  ("I'm Syndicate.","Aldric takes your name off the roll himself.",dict(set=["ws.fl.double=syndicate"],standing={"undercroft":1,"guard":-3})),
  ("Lie to them both.","Neither of them believes you. Both of them remember.",dict(set=["ws.fl.double=lied"],standing={"guard":-2,"undercroft":-2}))],"Double agent","When the player is Trusted with both the Guard and the Syndicate")
# Outsiders
test("fl_sea_wreck","Sea groups, Test. One wreck, three groups. Major choice row 35.","Reefborn diver","Legion on the left, Stormcallers on the right, us in the middle. Say something.",
 [("It's shared. All three.","Nobody's happy. Nobody's dead.",dict(set=["fl_sea.truce"],heart="good",major=35,standing={"nomads":1})),
  ("Reefborn salvaged it. It's theirs.","The Legion sails off swearing.",dict(set=["ws.fl_sea.sided=reefborn"],major=35)),
  ("The Legion has guns. Let them take it, and the rest.","The Legion's guns open up on the other boats.",dict(set=["fl_sea.sold_out"],heart="evil",major=35,adult=True))],"Sea groups","Act 3, at the shared wreck")
test("fl_grove_shards","Grove Wardens, Turn. The Shards. Major choice row 36.","Matron Silverwhisper","The city should hear what the seal cost. Or no one should. You decide where these go.",
 [("To the Inkward archive. Everyone hears them.","She bows her head. Carry them gently.",dict(set=["fl_grove.shards_city"],heart="good",major=36)),
  ("Keep them hidden in the groves.","Then we keep them.",dict(set=["fl_grove.shards_hidden"],major=36)),
  ("Sell them to the Reader.","She takes them back out of your hands before you finish the sentence.",dict(set=["fl_grove.shards_sold"],heart="evil",major=36,adult=True))],"Grove Wardens","Act 4, Sworn with the Grove Wardens")
test("fl_windborne_run","Windborne, Turn. The outskirts run. Major choice row 37.","Khaness Stormrider","Clan camps or the city farms. You can't reach both before he does.",
 [("Whoever's in more danger. Look at the sky.","She looks, and points.",dict(set=["ws.fl_windborne.run=danger"],heart="good",major=37,standing={"nomads":1})),
  ("The camps.","She's already riding.",dict(set=["ws.fl_windborne.run=camps"],major=37,standing={"nomads":1})),
  ("The farms.","She doesn't argue. She doesn't wait for you, either.",dict(set=["ws.fl_windborne.run=farms"],major=37)),
  ("A House will pay for the Clans' route. Sell it.","She hears it. The Clans ride somewhere you'll never find.",dict(set=["ws.fl_windborne.run=sold"],heart="evil",major=37,adult=True))],"Windborne","Overtime, at the second stop")
write(["/mnt/project-files/v9-plan/scripts/faction_lines","/home/user/oriid-s-obsidian-library/Claude/scripts/faction_lines"],"Faction lines: when each conversation plays","PLAY_WHEN.md")
