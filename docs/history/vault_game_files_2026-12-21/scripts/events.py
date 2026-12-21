from lib import *
# id, who, opening, [(opt, reply, set, standing)], when, tag
E=[
("ev_lumen_glasses","Pillar keeper","My glasses. I had them a moment ago.",[("Help her look.","Found, on her own head. She laughs until she coughs.",["ev.lumen_glasses"],None)],"Act 1, child, day, Lumen Ring","give; leads to sq_lumen_hours"),
("ev_lumen_race","Ring child","Round the halo and back. Last one's a Thrall.",[("Race.","You're not last.",None,None),("Not now.","Thrall, then!",None,None)],"Any act, child or teen, day","plain"),
("ev_lumen_horn","Stall-keeper","Reach trophy. Real horn. Ward off bad luck.",[("Where's it really from?","He shrugs. A man in the Terraces sells them by the crate.",["ev.lumen_horn_asked"],None),("I'll buy it.","Good luck, then.",["ev.lumen_horn_bought"],None)],"Act 2+, Lumen Ring","take; leads to sq_lumen_arcade"),
("ev_lumen_preacher","Grey-robed speaker","Bread for anyone. Patience for everyone. It's coming, friends. Wait with us.",[("Take the bread.","It's good bread. That's the trouble.",None,None),("Walk on.","She smiles after you.",None,None)],"Acts 1 to 3, Lumen Ring","plain; Almoner trail"),
("ev_lumen_lamp","Lamplighter","There goes another. Third this week on the halo.",[("Who's putting them out?","Wings, at night. Nobody sees more than that.",None,None)],"Act 3+, night","plain; leads to sq_lumen_halo"),
("ev_spine_helmet","Guard recruit","My helmet! Stop it, stop it!",[("Catch it.","He jams it on backwards. Thanks!",["ev.spine_helmet"],None)],"Act 1, child, Spine stair","give; leads to sq_spine_kit"),
("ev_spine_bell","Passer-by","Did the bell just ring once too many?",[("I counted it too.","Probably nothing. Probably.",None,None)],"Acts 2 to 3","plain; leads to sq_spine_bell"),
("ev_spine_carver","Guard widow","My hand won't do the last letter.",[("Sit with her.","You sit. After a while she finishes it herself.",["ev.spine_carver"],None)],"Any act, the names stair","give; leads to sq_spine_names"),
("ev_spine_bribe","Gate sergeant","Papers go missing all the time. For the right price.",[("Pay him.","A prisoner's papers vanish.",["ev.spine_bribe_paid"],{"undercroft":1}),("Report him.","He's moved to the night shift by morning.",["ev.spine_bribe_reported"],{"guard":1})],"Act 2+, adult","take"),
("ev_crown_letter","House son","Take this. Don't read it. Run.",[("Take the letter.","He's gone before you can ask where to.",["ev.crown_letter"],None)],"Act 2, teen","plain; leads to sq_crown_son"),
("ev_crown_duel","Bettor","Five on Solari's boy. You in?",[("Bet on Solari.","He wins. You're a little richer.",None,None),("Stop the duel.","Both sons glare at you and stalk off.",None,{"court":1})],"Act 2+, Crown Terraces","take"),
("ev_crown_gate","Gardener","I don't see any children on my gate.",[("Climb it.","The garden is very green from the top.",None,None)],"Acts 1 to 3, child","plain; leads to sq_crown_garden"),
("ev_crown_servant","Servant","The silver! Please, help me pick it up before they see.",[("Help him.","Every spoon back on the tray.",None,{"court":1}),("Pocket a spoon.","Nobody saw. Probably.",["ev.crown_spoon"],None)],"Any act, Crown Terraces","take"),
("ev_crown_carriage","Lady in a carriage","The wheel's gone. Escort me home and I'll make it worth your while.",[("Escort her.","She pays in coin and in a name you'll need later.",["ev.crown_carriage"],{"court":1}),("Not my problem.","She closes the curtain.",None,None)],"Act 2+, Crown Terraces","give"),
("ev_ink_pages","Scholar","Cut. Look at the edge. Somebody knew what they were doing.",[("Pick up the pages.","Three pages, all from the same book.",["ev.ink_pages"],None)],"Act 2+, Inkward","plain; leads to sq_ink_pages"),
("ev_ink_copyist","Old copyist","Would you sign for me? My hand won't.",[("Sign for her.","Thank you. Come back. I have work.",["ev.ink_copyist"],None)],"Act 2+, Inkward","give; leads to sq_ink_copyist"),
("ev_ink_glyph","Door glyph","A glyph on the door glows as you pass. Nobody else looks.",[("Read it.","It says: open. The door does.",["ev.ink_glyph"],None)],"Act 2+, Inkward","plain; leads to fl_scholars_door"),
("ev_ink_scholars","Scholar","He lied! The seal was never finished and he knew it.",[("Listen.","The other Scholar says he didn't lie. He stopped.",None,None)],"Act 3+, Inkward","plain"),
("ev_warren_knock","Warrenrow child","One long, two short, one long. The door shuts in your face.",[("Try the knock.","It opens a crack.",["sq.warren_shelter.known"],None)],"Act 1, child, Warrenrow","plain; leads to sq_warren_shelter"),
("ev_warren_wall","Warrenrow neighbour","There. Hear it? Scratching.",[("Put your ear to the wall.","It stops when you stop.",None,None)],"Acts 1 to 2","plain; leads to sq_warren_walls"),
("ev_warren_bread","Man in the bread line","I was here first. I was.",[("Give him your place.","He gets the last roll.",None,{"shelter":1}),("Stay in line.","He walks off without bread.",None,None)],"Acts 1 to 3, the relief hall","give; leads to sq_warren_bread"),
("ev_warren_debt","Debt collector","Out of the way. This furniture belongs to the Almoner's ledger now.",[("Pay the debt.","The family stares at you, then carries the chairs back in.",["ev.warren_debt_paid"],{"shelter":1}),("Buy the furniture cheap.","He takes your coin with a wink.",["ev.warren_debt_bought"],None)],"Any act, adult","give or take"),
("ev_dust_pickpocket","Pickpocket","You felt that. Nobody feels that.",[("Hand it back.","She does. With a card.",None,None)],"Act 1+, Dustveil","take; leads to fl_syndicate_door"),
("ev_dust_cat","Narration","The cat watches from behind a stall.",[("Sit and wait.","It comes to you, eventually.",None,None)],"Act 1, child","plain; leads to sq_dust_stair"),
("ev_dust_crews","Crew boss","You took him! No, YOU took him!",[("Who's missing?","Their fence. Nobody's seen him in four days.",None,None)],"Act 2+, night","plain; leads to sq_dust_fence"),
("ev_dust_lamp","Tapper","Light for the stalls. Free. Don't ask from where.",[("Take a chit for a stall.","You give it to the nearest stall. Their stall lights come on.",None,{"shelter":1}),("Take one for yourself.","It spends well.",None,{"undercroft":1})],"Act 2+, night","give or take; leads to sq_dust_lamps"),
("ev_dust_cells","Cell guard","Five coins and I didn't see you go in.",[("Pay.","He looks the other way.",["ev.dust_cells_paid"],None),("Walk on.","He shrugs.",None,None)],"Act 2, Dustveil cells","take"),
("ev_vein_whistle","Crane foreman","Two short! Move!",[("Dive.","The load swings past where you were.",["ev.vein_whistle"],None)],"Act 1+, Veinworks","plain; leads to sq_vein_whistle"),
("ev_vein_shift","Shift foreman","Osric. Osric? Hessel. Brant. Nobody?",[("Ask about them.","All three owed the Almoner.",None,None)],"Act 2+","plain; leads to sq_vein_shift"),
("ev_vein_winch","Gatekeeper","Move, you rust-eaten pile of bolts.",[("Lend a hand.","Together you get it half a turn.",None,None)],"Act 2, before the Beast assault","give; leads to sq_vein_gate"),
("ev_vein_payroll","Payroll guard","Keep moving. Nothing to see.",[("Keep moving.","The cart rolls on toward the refinery.",None,None),("Note the route.","Back gate, every fourth day.",["ev.vein_payroll_route"],None)],"Act 2+, adult","take"),
("ev_reach_rider","Wounded rider","Water. And my beast. Don't let it run.",[("Help the rider.","She tells you where the nearest Clan camp is.",["fl_windborne.door"],{"nomads":1}),("Take the beast.","It's a good beast. The rider shouts after you until you're out of earshot.",["ev.reach_beast_taken"],{"nomads":-2})],"Act 2+, the Reach","give or take; Windborne Door"),
("ev_reach_herd","Herder","They scattered at the laughing. Help me round them up?",[("Help.","Twelve of fourteen. Good enough.",None,{"nomads":1})],"Act 2+","plain; Windborne Errand"),
("ev_reach_storm","Storm-caller","White first. Then it's on you.",[("How do you know?","I watch it. It's the only thing out here that never sleeps.",None,None)],"Any act, storm","plain"),
("ev_grove_blight","Grove Warden","Grey blight across the road. We can't burn it. You can.",[("Burn a path.","She plants a seed where the blight was.",["fl_grove.door"],None)],"Act 2+","give; Grove Wardens Door"),
("ev_grove_shard","Whisper Shard","A crystal in the grass chimes on its own.",[("Pick it up.","It goes quiet in your hand. Someone will want to hear it.",["ev.grove_shard"],None)],"Act 3+","plain; Kaelin's meet"),
("ev_veil_spring","Kin healer","Clean water, from the spring above. My hands are too full.",[("Fetch it.","She gives you a pouch of dried leaves. For later.",["fl_verdant.door"],None)],"Act 2+","give; Verdant Kin Door"),
("ev_shore_wreck","Reefborn diver","Wreck! Before the Legion gets here!",[("Help the divers.","They pull up crates.",["ws.fl_sea.door=reefborn"],None),("Wait for the Legion.","They arrive with hooks and cannon.",["ws.fl_sea.door=legion"],None),("Help the Stormcallers bless the dead.","They sing over the water.",["ws.fl_sea.door=stormcallers"],None)],"Act 2+, the coast","plain; sea groups Door"),
("ev_band_stone","White-stone figure","A figure of white stone on the road, still holding its bag.",[("Take the bag.","It comes away easily. Inside: coins, bread gone to stone.",["ev.band_looted"],None),("Leave it.","You walk on. It watches the road.",None,None)],"Act 2+, calcification band","take"),
("ev_pens_cold","Cold door","Cold breath from a door in the hill. Chains, inside.",[("Look closer.","Frost on the chains. Old frost. Very old.",["cult.shepherd_trace"],None)],"Act 2+","plain; the Shepherd's pens"),
("ev_dark_binder","Woman, carried","Help! It won't let go!",[("Go after it.","The Binder turns down an unlit street.",["ev.dark_binder_chased"],None)],"Act 4, any dark district","give"),
("ev_dark_looters","Looter","House stores. They had it coming. Grab what you can.",[("Stop them.","They scatter. The stores stay shut.",None,{"court":1}),("Grab what you can.","Flour and tallow.",None,None),("Hand it out to the street.","The street eats tonight.",None,{"shelter":1})],"Act 4, Crown Terraces","give or take"),
("ev_dark_halo","Lamplighter","The halo's going. Help me keep it lit.",[("Light the next lamp.","It catches. The Skirlers wheel off.",None,None)],"Act 4, Lumen Ring","give"),
("ev_dark_boats","Smuggler","One more family. Room for one. Who's it going to be?",[("The family with children.","They go.",None,None),("Whoever pays.","Someone always pays.",None,{"undercroft":1})],"Act 4, Dustveil or Veinworks","give or take"),
("ev_dark_child","Lost child","One long, two short, one long. Nobody answers.",[("Take them to the right door.","The shelter door opens.",None,{"shelter":1})],"Act 4, Warrenrow","give"),
]
for id,who,line,opts,when,tag in E:
    oo=[];nodes=[]
    for i,(t,r,s,st) in enumerate(opts):
        oo.append(O(t,f"r{i+1}",set=s,standing=st)); nodes.append(N(f"r{i+1}",who,r))
    nodes.insert(0,N("open",who,line,options=oo))
    conv(id,f"Street event for the AI director ({tag}). Never moves the Heart.","open",nodes,"Street events",when+f". Director tag: {tag}",who)
write(["/mnt/project-files/v9-plan/scripts/street_events","/home/user/oriid-s-obsidian-library/Claude/scripts/street_events"],"Street events: when each conversation plays","PLAY_WHEN.md")
