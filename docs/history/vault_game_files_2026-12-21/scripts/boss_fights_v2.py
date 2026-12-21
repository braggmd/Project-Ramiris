# Boss fight scripts v2: the five priests (the fingers) and Cassius, fight-focused. 2026-12-04, coordinator relay 01:56Z.
# "Six priests" = the five fingers plus Cassius (the Vestal is cut, Oriid card 12/02).
# Builds on big_fights.py (the Stand cards), boss_talk.py (pre-fight, caught and defeat talk) and the v1 one-line-per-event
# barks in encounters/big_fight_scripts_v1.json. This adds, per boss:
#   lines   plain barks per event (CombatBarks-compatible: event -> [strings]); v1's lines are kept in here
#   choice  barks that answer the player's choices and record: event -> [{line, need}]; a matching choice line plays first,
#           once per fight, then the plain pool takes over
#   companions  mid-fight reactions per companion: companion -> event -> [strings] (Wade's are gestures, written as narration)
# Writes text/boss_fight_lines_v2.json and story/Boss_fight_scripts_v2_OPTION.md.
import os, re, sys, json
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import BAD, no_three
HERE=os.path.dirname(os.path.abspath(__file__)); ROOT=os.path.dirname(HERE)
X=BAD+[re.compile(p,re.I) for p in [r"\bfavou?r\b",r"\bcolou?r\b",r"\bposture\b",r"\bcombo\b",r"\blamp-?bearer\b",r"\bblood\b",
  r"\b(temperance|chastity|diligence|kindness|charity|humility|patience)\b",r"\b(Celestial|prison|vessel|Unknown|Ramiris|Wade|regression|moons?)\b",
  r"\b(LMB|RMB|LT|RT|LB|RB|Ctrl|Shift|button)\b",r"\b[\w']+,\s+[\w']+,\s+(and\s+|or\s+)?[\w']+\b"]]
ERR=[]
def lint(where,t):
    try:
        for b in X: assert not b.search(t),(where,t,b.pattern[:24])
        no_three(where,t); assert len(t)<=150,(where,len(t),t)
    except AssertionError as e: ERR.append(e.args)
    return t

GOOD="ws.heart.band=good|ws.heart.band=absolute_good"; EVIL="ws.heart.band=evil|ws.heart.band=absolute_evil"
EVENTS={
 "start":"The fight begins (after the Stand's arena card, or the door_open card).",
 "phase_2":"Stage 1 of the boss data: the first ward re-form / phase change.",
 "phase_3":"Stage 2.","phase_4":"Stage 3 (priests: the last move added; Cassius: the mantle).",
 "taunt":"Once per stage, about 8 s in, when nobody has spoken for 6 s. Only choice lines play here; no plain pool.",
 "parried":"The player parries the boss.","broken":"The boss's break bar fills.",
 "player_down":"The player is knocked down.","player_heals":"The player drinks a tonic or is mended in sight of the boss.",
 "retry":"The fight starts again after the player fell (fires instead of start when count:tries>=2).",
 "last_quarter":"Below 25 percent health (priests: just before the withdraw).",
 "withdraw":"Act 3 priests: withdrawAt reached; the chase starts. Plays over the gf_<id>_withdraw card's first beat.",
 "act4_start":"Act 4 timed hunt (Q38/Q39): the priest's Stand at the new site near the core.",
 "killed":"Act 4 timed hunt or Cassius: the finishing blow lands. Death lines. (Act 3 kills happen in bs_hunt_<id>_caught.)",
 "pattern_<priest>":"Cassius only: he opens a spared priest's pattern (one per kneeling priest he spent).",
 "ot_start":"Cassius Overtime (sc_4_07): first farm.","ot_saved":"Overtime: the player stops him at a farm.",
 "ot_lost":"Overtime: a farm goes grey.",
 "comp:start":"Companion, as the fight starts.","comp:phase":"Companion, on any stage change.",
 "comp:withdraw":"Companion, as the priest runs (Act 3) or as Cassius folds away (Overtime).",
 "comp:killed":"Companion, after the caught talk ends with the kill (or the Act 4 death).",
 "comp:let_go":"Companion, after the caught talk ends with the priest let go."}
NEED_SYNTAX=("need is a list; every entry must hold. An entry is a flag, !flag, a|b (either), ws.key=value, or "
 "count:<name>>=N for the fight counters below. Same flag forms as the dialogue files.")
COUNTERS={"tries":"How many times this boss fight has started, this one included (kept across deaths and reloads).",
 "parries":"Parries in this fight.","player_downs":"Times the player was knocked down in this fight.",
 "priests_dead":"Count of campaign.priest.dead.<id> set.","priests_spared":"Count of campaign.priest.spared.<id> set."}
B={}
def boss(id,speaker,lines,choice,comps,data):
    for ev,ls in lines.items():
        for t in ls: lint(f"{id}.{ev}",t)
    for ev,ls in choice.items():
        for c in ls: lint(f"{id}.choice.{ev}",c["line"]); assert c["need"]
    for c,evs in comps.items():
        for ev,ls in evs.items():
            assert ev in("start","phase","withdraw","killed","let_go"),ev
            for t in ls: lint(f"{id}.{c}.{ev}",t)
    B[id]={"speaker":speaker,"data":data,"lines":lines,"choice":choice,"companions":comps}
def C(line,*need): return {"line":line,"need":list(need)}

# ======================================================================= the Almoner
boss("hunt_almoner","Ysolde Varn, the Almoner",{
 "start":["Come in out of the cold. Everyone eats in my hall. Even you.","Sit down. You look thin. We'll talk after."],
 "phase_2":["Hold them tighter.","Rings on. Let our guest see what mercy weighs."],
 "phase_3":["Then take it all.","Take every crumb I ever gave you!"],
 "phase_4":["Every name in this hall owes me. Yours too.","Pay up, love. It's the end of the month."],
 "parried":["Ungrateful.","You'd turn away a gift?","Manners. Somebody raised you."],
 "broken":["You'd hit a woman holding a ladle?","Mind the pots. Somebody has to cook tomorrow."],
 "player_down":["Lie there. I'll bring you a blanket after.","Shh. Rest. I've tucked in worse than you."],
 "player_heals":["Eat up. You'll need it.","Is that from my kitchen? It tastes like my kitchen."],
 "retry":["Back again? You always did come back for seconds."],
 "last_quarter":["Everyone in this hall owes me. Remember that.","Look at them watching. Which of us do they thank?"],
 "withdraw":["Keep the hall. I'll keep the book.","Supper's at six. Don't wait up."],
 "act4_start":["They've moved my kitchen nearer the end. I brought the ledger."],
 "killed":["Write it down. Somebody has to write it down.","Paid in full."]},
 {"start":[C("I remember you. You queued twice the first night and I let you.","record.met.ysolde_varn"),
           C("You hand out food too, I hear. Then you know what it costs.",GOOD),
           C("You take what you like and call it a wage. At least I keep a book.",EVIL)],
  "taunt":[C("You read my ledger. Did you find your name? Page forty.","almoner.ledger.found"),
           C("You paid the Warren's debts. Kind. Now they owe you instead.","ev.warren_debt_paid"),
           C("That ringing on your blade. You've been to the Cathedral. I hate that sound.","labyrinth.thrum.cleared"),
           C("Radomir fed every beast he had. You killed him for it.","campaign.priest.dead.shepherd"),
           C("You let Radomir walk away. So you can be kind. Just never to me.","campaign.priest.spared.shepherd"),
           C("Baltasar only wanted people well. You put him in the ground.","campaign.priest.dead.mender"),
           C("How many of us now? You keep count. I keep count too.","count:priests_dead>=3")],
  "parried":[C("You've practised. Who paid for the lessons?","count:parries>=5")],
  "player_down":[C("Stay down this time. I'm running out of blankets.","count:player_downs>=3")],
  "retry":[C("Sit and eat first. You'll fight better fed. I mean that.","count:tries>=4")]},
 {"saiya":{"start":["Soup and a smile. I've met her sort. The smile is the knife."],
           "phase":["She's tightening the rings! Hit them before they choke!"],
           "withdraw":["Kitchen door! Of course she has a kitchen door!"],
           "killed":["No more ledger. Good. Someone burn the pages."],
           "let_go":["She'll write to you. Don't open them. ...You'll open them."]},
  "rhen":{"start":["She fed half the lattice. And they're the ones in the rings."],
          "phase":["Hostages! Break the rings first. She can wait."],
          "withdraw":["She's running through the queue! Don't trample them!"],
          "killed":["They'll still be hungry tomorrow. Someone has to cook."],
          "let_go":["Let her go hungry for once. It might teach her something."]},
  "kaelin":{"start":["She's smiling at us. Why is she smiling at us?"],
            "phase":["The rings! They're pulling the people in!"],
            "withdraw":["She's going! The crowd won't let us through!"],
            "killed":["She looked surprised. Like nobody had ever said no before."],
            "let_go":["She didn't even look back. Just walked."]},
  "lirael":{"start":["Those people in the rings are starving. She did this slowly."],
            "phase":["Free them first! I'll see to them after!"],
            "withdraw":["Let her go! These ones need me more!"],
            "killed":["There. Now help me get these people fed."],
            "let_go":["Good. I'd sooner mend her hall than bury her."]},
  "wade":{"start":["He sets his feet among the tables and watches her hands."],
          "phase":["He breaks a ring with one blow and pushes the freed man behind him."],
          "withdraw":["He steps aside for a child in the queue. Then he runs."],
          "killed":["He looks at the ladle on the floor for a long moment."],
          "let_go":["He shrugs, and hands a bowl to the nearest hungry face."]}},
 "hunt_almoner")

# ======================================================================= the Shepherd
boss("hunt_shepherd","Radomir Kessel, the Shepherd",{
 "start":["Quiet now. You'll frighten them.","I serve them. You'll find they don't serve you."],
 "phase_2":["Easy, girl. Easy. Go on, then.","There's the crook. Come here, little one."],
 "phase_3":["The Warden's angry. I'd be angry too.","Up, my lovely. Up and at them."],
 "phase_4":["Let him off the chain. He's earned it.","Run, if you like. He likes that."],
 "parried":["Firm hands. Good. They respect firm hands.","You'd make a fair drover."],
 "broken":["Mind the pens!","Steady. Steady. I'm fine. Don't fuss."],
 "player_down":["Lie still. They only go for what moves.","Down. Good. Now stay."],
 "player_heals":["Patch yourself. They can smell it, you know."],
 "retry":["You came back. The pack remembers you."],
 "last_quarter":["Who'll feed them? Have you thought of that?","They'll starve without me. Every one."],
 "withdraw":["Mind the gate on your way out. It sticks.","Feed them for me. Or don't. They'll feed themselves."],
 "act4_start":["They gave me new pens near the end. The animals don't like it here."],
 "killed":["Open the pens. Please. Open them.","Who'll count them now?"]},
 {"start":[C("You bought my pens off a Syndicate man. He's sold you too, I'd guess.","shepherd.clue_paid"),
           C("You scared my location out of some poor fixer. The animals heard about that.","shepherd.clue_threat"),
           C("You traded something for my address. I hope it was worth it.","shepherd.clue_favor"),
           C("You look gentle. The gentle ones last longest in the pens.",GOOD),
           C("You've the look of a butcher. I know butchers.",EVIL)],
  "taunt":[C("Your rider friend wants the grass back for her herds. The grass belongs to mine.","companion.rhen.herd_rights","party.with.rhen"),
           C("You've been in the Deep Warren. The rabbits showed you my back doors. Clever rabbits.","labyrinth.draw.cleared"),
           C("Ysolde fed people. I fed animals. You killed us both.","campaign.priest.dead.almoner"),
           C("You let Ysolde go. She'll write to you. She wrote to me every week.","campaign.priest.spared.almoner"),
           C("Baltasar made half my flock. Now nobody mends them.","campaign.priest.dead.mender"),
           C("Three of us gone. The pack can count. They're restless.","count:priests_dead>=3")],
  "parried":[C("Five times now. Where did you learn to handle beasts?","count:parries>=5")],
  "player_down":[C("Stay down. I'm asking nicely. They won't.","count:player_downs>=3")],
  "retry":[C("Again? You'll wear them out. They're only young.","count:tries>=4")]},
 {"saiya":{"start":["He's talking to them like pets. They're not pets."],
           "phase":["The big one's off the chain! Move!"],
           "withdraw":["He's going through the pens! The doors are opening behind him!"],
           "killed":["Something in the pens is still crying. I hate that it's still crying."],
           "let_go":["He'll just build more pens. You know that."]},
  "rhen":{"start":["Look at them. Bred wrong and penned wrong. I'll end this."],
          "phase":["The Warden first! Without it they're only a mob!"],
          "withdraw":["He's on foot! I could ride him down in a breath!"],
          "killed":["Open every gate. Let whatever's left of them go."],
          "let_go":["The Warrenkin will pay for this. Remember that I said so."]},
  "kaelin":{"start":["He's humming to them. That's the worst part."],
            "phase":["It's loose! The big one's loose!"],
            "withdraw":["Don't follow him in there! The pens are open!"],
            "killed":["He kept saying who'll feed them. I don't know. I really don't."],
            "let_go":["He's limping. He'll be slow. ...That's not why we let him go."]},
  "lirael":{"start":["They're sick. All of them. He's kept them sick."],
            "phase":["The Warden's healing itself! Hit it harder!"],
            "withdraw":["Let him run. Help me with the pens."],
            "killed":["The animals didn't choose any of this. Remember that."],
            "let_go":["He loved them, in his way. It's a terrible way."]},
  "wade":{"start":["He looks at the chained Hulk and loosens his grip on the sword."],
          "phase":["He plants himself in the Hulk's path and grins."],
          "withdraw":["He kicks a pen gate shut on a giggling Pack Hunter."],
          "killed":["He lifts the bar off the last pen and steps back."],
          "let_go":["He watches the old man limp off, then spits."]}},
 "hunt_shepherd")

# ======================================================================= the Mender
boss("hunt_mender","Baltasar Ondrák, the Mender",{
 "start":["Gently, now. Nobody here has to be hurt.","Mind the tanks. They're sleeping."],
 "phase_2":["Up, my dears. Quietly. Up you get.","There they are. Look how well they fly."],
 "phase_3":["Hold still. This is the part that heals.","Again. Grow it back, love. Grow it back."],
 "phase_4":["Let me close that for you. Hold very still.","A stitch here. A stitch there."],
 "parried":["Careful! You'll tear something.","Steady hands. You'd make a surgeon."],
 "broken":["Oh. Oh, that hurt.","Physician, heal thyself. Yes. In a moment."],
 "player_down":["Lie back. I'll see to you after. I always do.","Shh. Shallow breaths."],
 "player_heals":["Who mended you? Badly done. I'd have used less."],
 "retry":["Back so soon? You didn't let it set."],
 "last_quarter":["Don't break the glass. Please. Not the glass.","They haven't finished healing!"],
 "withdraw":["Excuse me. I have patients.","Drain the tanks behind me. Gently. Please."],
 "act4_start":["They brought my tanks closer to the end. The patients don't travel well."],
 "killed":["Who'll look after them?","Wash your hands. After. Please."]},
 {"start":[C("You took the jars from my cache. I hope the children are well.","encounter.enc_pq_lirael.won|encounter.enc_pq_lirael.spared"),
           C("You mend people too. I can tell from your hands.",GOOD),
           C("You leave things broken and walk on. I never could.",EVIL)],
  "taunt":[C("You cleansed the drowned one. So you know my sludge. That's... rude.","labyrinth.aqua.mercy_cleansed|labyrinth.aqua.cleared"),
           C("Your friend's a healer. Ask her what I'm doing. She'll know.","party.with.lirael"),
           C("Radomir looked after my flock. Who looks after them now?","campaign.priest.dead.shepherd"),
           C("Ysolde bandaged my hands every winter. You killed her.","campaign.priest.dead.almoner"),
           C("Konstantin read to my patients. Did you know that? Of course you didn't.","campaign.priest.dead.reader"),
           C("So many of us gone. And you're the one who calls this mending.","count:priests_dead>=3")],
  "parried":[C("You've done this before. I can see the old breaks in your stance.","count:parries>=5")],
  "player_down":[C("Please stay down. I'm tired of setting you.","count:player_downs>=3")],
  "retry":[C("Again? Let me look at that shoulder first. I'm serious.","count:tries>=4")]},
 {"saiya":{"start":["Him. The gentle one. I've met gentle ones in tank rooms."],
           "phase":["The Warden's knitting shut! Burn through it!"],
           "withdraw":["He's in the tank! He's swimming out through the tank!"],
           "killed":["Look at his hands. Clean. Even now. That's what scares me."],
           "let_go":["He'll make more of them. Every one of them will be your fault."]},
  "rhen":{"start":["Half-made things in glass. My stomach's turning."],
          "phase":["The flock! Get your back to a wall!"],
          "withdraw":["The tunnels are flooding! Out, or we drown with him!"],
          "killed":["Break the glass. Let them rest."],
          "let_go":["More hybrids in the field. We'll be fighting his gentle work for months."]},
  "kaelin":{"start":["Something's moving in the tanks. Don't look at the tanks."],
            "phase":["It's growing back! Why does it keep growing back?"],
            "withdraw":["The water's rising! Go!"],
            "killed":["He said who'll look after them. I keep hearing it."],
            "let_go":["He was crying when he went. I think he was crying."]},
  "lirael":{"start":["This is my craft, turned inside out. I'm going to be sick."],
            "phase":["Aim for the stitch lines! That's where it's weakest!"],
            "withdraw":["Leave him! Help me with the tanks! Some of them are alive!"],
            "killed":["I wanted to ask him things. I'm glad I can't."],
            "let_go":["I let a man like him go. I'll have to mend everything he makes."]},
  "wade":{"start":["He taps a tank with his knuckle and something inside taps back."],
          "phase":["He cuts the regrowing limb clean off and stamps on it."],
          "withdraw":["He shoulders the tank aside as the water pours out."],
          "killed":["He closes the old man's eyes with two fingers."],
          "let_go":["He looks at the tanks. Then at the player. He says nothing."]}},
 "hunt_mender")

# ======================================================================= the Reader
boss("hunt_reader","Konstantin Ruhl, the Reader",{
 "start":["Shh. This is a library.","Open your book. We'll begin on page one."],
 "phase_2":["Clause two. Pay attention, there'll be a test.","I'll read this part aloud."],
 "phase_3":["Lend me that. I'll give it back. Probably.","Your power, in my hand. The grammar is worse than I hoped."],
 "phase_4":["Strike that. Strike the whole passage.","Unwritten. As if you never were."],
 "parried":["Ah. A correction.","Footnoted. Go on."],
 "broken":["You've creased the page!","My spine. Mind the spine."],
 "player_down":["Lie there. Read something. Improve yourself.","Fallen. Like most readers. On page three."],
 "player_heals":["A tonic. How very practical."],
 "retry":["You again. Did you take notes this time?"],
 "last_quarter":["One more line. I nearly have it.","Not now. I'm almost finished!"],
 "withdraw":["Excuse me. I've written a door.","The rest is in another volume."],
 "act4_start":["They shelved me nearer the end. I've nearly finished, you know."],
 "killed":["The last line. What was the last line?","Mark my place."]},
 {"start":[C("You let the storm show you my clause. Cheating. I'd have done the same.","labyrinth.volt.cleared"),
           C("You're the sort who returns books. I've always found that suspicious.",GOOD),
           C("You tear pages out of things. We should have been friends.",EVIL)],
  "taunt":[C("Ysolde kept a ledger. I kept notes on her ledger. Both gone now.","campaign.priest.dead.almoner"),
           C("Baltasar had no head for theory. But he was kind to me.","campaign.priest.dead.mender"),
           C("Mathilde lent me candles to read by. You put her out.","campaign.priest.dead.chandler"),
           C("You spared one of us. Cite it. It'll be the only nice thing in your record.","count:priests_spared>=1"),
           C("Four of us gone. I'm the appendix.","count:priests_dead>=4"),
           C("You read the Inkward pages too, didn't you? Then you know how this ends.","quest.hunt_reader.done|record.awakening.kept")],
  "parried":[C("Five corrections. You'd make a cruel editor.","count:parries>=5")],
  "player_down":[C("Stay down. Read the margins. They're better than the text.","count:player_downs>=3")],
  "retry":[C("Again. Like a child who wants the same story.","count:tries>=4")]},
 {"saiya":{"start":["He's reading. In the middle of a fight. I hate him already."],
           "phase":["He's got your power! Use a different one!"],
           "withdraw":["He wrote a door! Into the stacks! The shelves are moving!"],
           "killed":["His book's still open. Close it. Don't read it."],
           "let_go":["He'll finish it, you know. Whatever it is."]},
  "rhen":{"start":["Too many shelves. No room to swing."],
          "phase":["That's yours! He took your power! Hit him with something else!"],
          "withdraw":["The shelves are closing! Keep him in sight!"],
          "killed":["All those words. And not one of them helped him."],
          "let_go":["Somewhere out there he's finishing a page. I don't like it."]},
  "kaelin":{"start":["I know some of these books. He's cut pages out of them."],
            "phase":["Read it back to him! The words go backwards! Say them backwards!"],
            "withdraw":["He's in the stacks! I know the stacks. Follow me!"],
            "killed":["Can I keep his book? I won't read the bad parts."],
            "let_go":["He tripped on the way out. He was still reading."]},
  "lirael":{"start":["He's so thin. Has he eaten in weeks?"],
            "phase":["He's using your power! I can feel it from here!"],
            "withdraw":["The aisles are changing. Stay close to me!"],
            "killed":["He looked lost. Right at the end. Like he'd lost his place."],
            "let_go":["Let him read. Maybe he'll find something better."]},
  "wade":{"start":["He kicks over a lectern for room to move."],
          "phase":["He catches the copied power on the flat of his blade and grunts."],
          "withdraw":["He shoves a whole shelf over to block the moving aisle."],
          "killed":["He picks up the dropped book and puts it on the shelf, upside down."],
          "let_go":["He watches the old man trip on the threshold. Almost smiles."]}},
 "hunt_reader")

# ======================================================================= the Chandler
boss("hunt_chandler","Mathilde Saur, the Chandler",{
 "start":["You're over your allowance. Let's settle it.","Lights on. For now."],
 "phase_2":["Mains off. We'll do this in the dark.","Let's see how you manage on half."],
 "phase_3":["Morning. A cheap one. It won't last.","Here's your dawn. Don't trust it."],
 "phase_4":["I'll take the light back. I'm owed.","Every candle in the city pays me. You too."],
 "parried":["Itemised.","That's a debit."],
 "broken":["You've cost me.","Overdrawn. How embarrassing."],
 "player_down":["Lie in the dark a while. It's cheaper.","Down. No charge for that."],
 "player_heals":["That tonic cost you. I'll add it to the bill."],
 "retry":["Back again. The interest grows, you know."],
 "last_quarter":["Power was never free.","You can't afford this. Nobody can."],
 "withdraw":["Mind the step. It's dark.","Charge it to the city."],
 "act4_start":["They gave me a new substation near the end. The rates are terrible."],
 "killed":["Close the books. Please. Close them neatly.","The figures still add up."]},
 {"start":[C("You lit the arcade back up. Do you know what that cost me?","quest.sq_lumen_arcade.done"),
           C("You fixed the Halo for them. Generous. With my power.","quest.sq_lumen_halo.done"),
           C("You give things away. I can see it on you. It's a habit.",GOOD),
           C("You don't pay for anything. You just take it. We have that in common.",EVIL)],
  "taunt":[C("The Cellars taught you to tell my lines from the true ones. Expensive lesson.","labyrinth.pyre.cleared"),
           C("You've a flame in your hand. Lovely. Free light, at last.","labyrinth.pyre.known"),
           C("Konstantin owed me forty candles. Now nobody will pay.","campaign.priest.dead.reader"),
           C("Ysolde fed people on my credit. You killed my best customer.","campaign.priest.dead.almoner"),
           C("Radomir paid in eggs. I never minded. You killed him anyway.","campaign.priest.dead.shepherd"),
           C("So many debts closed by you. Who's paying for all this?","count:priests_dead>=3")],
  "parried":[C("Five parries. You're good with your money too, I expect.","count:parries>=5")],
  "player_down":[C("Stay down. Every time you stand it costs a little more.","count:player_downs>=3")],
  "retry":[C("You keep coming back. Like a bill.","count:tries>=4")]},
 {"saiya":{"start":["Credit and crystal. I know her kind of thief."],
           "phase":["Dark! Get near the light or get hit!"],
           "withdraw":["Rooftops! She's on the tether lines!"],
           "killed":["Her ledger's still open. Leave it. Somebody else can do sums."],
           "let_go":["The districts will stay dim. Hope that was worth it."]},
  "rhen":{"start":["Too many wires. Watch your feet."],
          "phase":["The mains are cutting! Wait for the surge!"],
          "withdraw":["She's on the lines! I can't follow up there!"],
          "killed":["The lights are coming back on. Look."],
          "let_go":["She'll ration someone else. Somewhere far away, I hope."]},
  "kaelin":{"start":["It's so cold in here. Why's it so cold?"],
            "phase":["The dawn's fake! Don't trust it!"],
            "withdraw":["She's running along the lines! Don't touch the lines!"],
            "killed":["The lights came back. I didn't think I'd cry."],
            "let_go":["She left her ledger. She never leaves anything."]},
  "lirael":{"start":["The sleepers in the dark districts. This is what she did to them."],
            "phase":["Light! Make light! Pyre!"],
            "withdraw":["Let her go! Help me wake the sleepers!"],
            "killed":["There. Now let's light it all back up."],
            "let_go":["Some districts will stay dark now. We'll go there with lamps."]},
  "wade":{"start":["He waits by the switch, watching the mains."],
          "phase":["He steps into the false dawn's light and stands very still."],
          "withdraw":["He pulls the switch as she runs, and the lights roar back."],
          "killed":["He picks up the ledger and drops it again without reading."],
          "let_go":["He flicks a light switch on. Then off. Then on."]}},
 "hunt_chandler")

# ======================================================================= Cassius
boss("archon_cassius","Cassius Thorne",{
 "start":["Let's begin. Slowly at first.","Come. I'll show you how it was done before."],
 "phase_2":["Now we see who wants it more.","They gave me everything. Let's spend it."],
 "phase_3":["Don't fight the pull. Nobody ever wins that.","The door's open. Lean on it."],
 "phase_4":["I'm sorry. This part isn't me.","It's looking at you now. Don't look back."],
 "taunt":[],
 "parried":["Good.","Again. Like that.","Better than the last one."],
 "broken":["Ah.","I'd forgotten that feeling."],
 "player_down":["Take a breath. I'm in no hurry. I never am.","Up. I'll wait."],
 "player_heals":["Drink. I'll wait. I'm good at waiting."],
 "retry":["You came back. They always used to."],
 "last_quarter":["You're nearly there. So was he, once.","Close. Closer than anyone in a long time."],
 "killed":["So. Someone younger.","Thank you. I mean it.","Put my coat over me. It's on the step."],
 "pattern_almoner":["Ysolde's rings. She always held on too long."],
 "pattern_shepherd":["Radomir's crook. Gentle hands. Endless waiting."],
 "pattern_mender":["Baltasar's tide. He never could leave a wound alone."],
 "pattern_reader":["Konstantin's clause. He'd want me to cite him."],
 "pattern_chandler":["Mathilde's dark. Count to ten. She always did."],
 "ot_start":["One farm at a time. I'm in no hurry."],
 "ot_saved":["One. Out of how many?","You can't stand at every gate."],
 "ot_lost":["There. Quiet. You see? It's quick."]},
 {"start":[C("You've saved a great many people to get here. I counted them. I count everything.",GOOD),
           C("You've taken a lot to get here. We're much alike. I just started earlier.",EVIL),
           C("You let some of my fingers go. They're waiting by the door. I'm sorry for what comes.","count:priests_spared>=1"),
           C("You took all my fingers. So I'll use my hands.","count:priests_dead>=5")],
  "taunt":[C("You'd make a good Archon. That's the cruelest thing I've ever said to anyone.","heart.evil_run"),
           C("You've lost people on the way up. It gets no lighter. I'd lie, but you'd know.",
             "companion.saiya.dead|companion.rhen.dead|companion.kaelin.dead|companion.lirael.dead"),
           C("You closed Ysolde's book. She'd have hated not writing the last line.","campaign.priest.dead.almoner"),
           C("Radomir is dead, then. Somebody should tell the animals.","campaign.priest.dead.shepherd"),
           C("Baltasar went gently, I hope. He'd have wanted it gentle.","campaign.priest.dead.mender"),
           C("Konstantin never finished his page. I'll finish it for him.","campaign.priest.dead.reader"),
           C("Mathilde's ledger closed. The city got its light back. Enjoy it.","campaign.priest.dead.chandler"),
           C("Twice now you've met me like this. Once in the dark on the road. Once here.","count:priests_dead>=5")],
  "parried":[C("Who taught you that turn? I'd like to thank them.","count:parries>=8")],
  "player_down":[C("Get up. I didn't climb all those stairs for this.","count:player_downs>=3")],
  "retry":[C("Again, then. I've nowhere to be. Have you?","count:tries>=4"),
           C("You keep coming back. I did too, once. Look where it got me.","count:tries>=7")]},
 # the door is fought alone (bs_archon_cassius_pre); companions speak only in Overtime (sc_4_07)
 {"saiya":{"start":["That's him? He looks like somebody's grandfather."],
           "phase":["The next farm! He's at the next farm! Run!"],
           "withdraw":["He just folded away. Like paper. I hate that."],
           "killed":["He thanked you. Why did he thank you?"]},
  "rhen":{"start":["Every farm on this road. He's putting them out one by one."],
          "phase":["Ride! I'll take the far house, you take him!"],
          "withdraw":["Gone. The road's dark both ways."],
          "killed":["It's over. ...Is it over? It doesn't feel over."]},
  "kaelin":{"start":["The lights are going out. One farm at a time."],
            "phase":["There's a dog barking in that one! Save that one!"],
            "withdraw":["He said he'd leave the door open. What door?"],
            "killed":["He looked so tired. He looked so glad."]},
  "lirael":{"start":["The ground's going grey under the houses. I can feel it dying."],
            "phase":["Stop him at the gate! Before his hand touches the earth!"],
            "withdraw":["He's gone. Help me with the ones still breathing."],
            "killed":["Let the ground rest now. Let all of it rest."]},
  "wade":{"start":["He stops in the road and sets his jaw."],
          "phase":["He sprints for the next farm without a word."],
          "withdraw":["He stares at the empty air where the old man stood."],
          "killed":["He kneels by the folded coat for a long time."]}},
 "archon_cassius")

for e in ERR: print("LINT",e)
assert not ERR, len(ERR)

out={"schemaVersion":2,"draft":True,"status":"OPTION",
 "about":("Boss fight lines v2 for the five priests and Cassius [DRAFT - Claude 2026-12-04]. Keyed by boss data id. "
  "'lines' is CombatBarks-compatible (event -> strings); v1's lines are inside. 'choice' lines answer the player's "
  "choices and record: when an event fires, a choice line whose need holds and that has not played this fight goes "
  "first; otherwise one plain line. 'taunt' has choice lines only. 'companions' are mid-fight reactions for whichever "
  "companion is in the party. Cassius at the door is fought alone, so his companion lines are for Overtime only."),
 "needSyntax":NEED_SYNTAX,"counters":COUNTERS,"events":EVENTS,"bosses":B}
p=os.path.join(HERE,"text","boss_fight_lines_v2.json"); os.makedirs(os.path.dirname(p),exist_ok=True)
json.dump(out,open(p,"w"),indent=1,ensure_ascii=False)
n_plain=sum(len(v) for b in B.values() for v in b["lines"].values())
n_choice=sum(len(v) for b in B.values() for v in b["choice"].values())
n_comp=sum(len(v) for b in B.values() for c in b["companions"].values() for v in c.values())
print("plain",n_plain,"choice",n_choice,"companion",n_comp)

# ---- the story doc
NAMES={"hunt_almoner":"Ysolde Varn, the Almoner","hunt_shepherd":"Radomir Kessel, the Shepherd","hunt_mender":"Baltasar Ondrák, the Mender",
 "hunt_reader":"Konstantin Ruhl, the Reader","hunt_chandler":"Mathilde Saur, the Chandler","archon_cassius":"Cassius Thorne (Overtime and the door)"}
D=["POSITION Boss fight scripts v2 (Claude): OPTION, paper only. Not canon until Oriid says so. Builds on "
   "`Claude/story/Priest_hunts_v1_OPTION.md`, `Claude/story/Boss_encounter_scripts_v1_OPTION.md` and the Stand cards in `Claude/scripts/big_fights/`.","",
   "# Boss fight scripts v2 (DRAFT)","","Claude · 2026-12-04. Data: `Claude/scripts/text/boss_fight_lines_v2.json` (made by `Claude/scripts/boss_fights_v2.py`).","",
   f"Fight-focused lines for the five priests and Cassius: {n_plain} plain barks, {n_choice} lines that answer the player's choices and record, "
   f"and {n_comp} companion reactions. The Vestal is cut, so the six are the five fingers plus Cassius.","",
   "## How the lines play","",
   "- **Plain lines** fire on combat events, one at a time, never the same line twice in a row (the CombatBarks rules).",
   "- **Choice lines** answer what the player did: Heart band, priests killed or let go, the clue route, side quests, labyrinth edges, the companion in the party, and the fight record (tries, parries, knock-downs). A matching choice line goes first, once per fight.",
   "- **Taunt** is a quiet-moment slot, once per stage. Only choice lines live there, so a player with no matching history hears nothing extra.",
   "- **Companion reactions** play for whoever is in the party, on start, stage change, the withdraw, and after the caught talk (kill or let go).",
   "- **Death lines** (`killed`) are for the Act 4 timed hunts and for Cassius. Act 3 kills already speak in `bs_hunt_<id>_caught`.",
   "- Cassius at the door is fought alone (his pre-fight line says so). His companion lines are for Overtime.","",
   "## Events","","| Event | When |","|---|---|"]+[f"| `{k}` | {v} |" for k,v in EVENTS.items()]+[
   "","## Conditions","",NEED_SYNTAX,"","| Counter | Meaning |","|---|---|"]+[f"| `{k}` | {v} |" for k,v in COUNTERS.items()]
for id,b in B.items():
    D+=["",f"## {NAMES[id]} (`{id}`)","","| Event | Line |","|---|---|"]
    for ev,ls in b["lines"].items():
        for t in ls: D.append(f"| {ev} | {t} |")
    D+=["","**Choice lines**","","| Event | Needs | Line |","|---|---|---|"]
    for ev,ls in b["choice"].items():
        for c in ls: D.append(f"| {ev} | `{' & '.join(c['need'])}` | {c['line']} |")
    D+=["","**Companions**","","| Who | Event | Line |","|---|---|---|"]
    for c,evs in b["companions"].items():
        for ev,ls in evs.items():
            for t in ls: D.append(f"| {c} | {ev} | {t} |")
D+=["","## For the combat thread","",
 "- `lines` loads with the existing `Fill`; add a `bosses` group next to `keepers`, keyed by `BossRunner.Data.Id` (the full id, `hunt_almoner`).",
 "- `choice` needs one small reader: test `need` with the dialogue flag checker plus the five counters, prefer an unplayed match, mark it played for this fight.",
 "- Stage changes map to `phase_2`..`phase_4`. Cassius's `pattern_<priest>` fires when `priest_pattern` opens for that priest.",
 "- Companion events go through `CombatBarks.Callout` with the companion gap, so they never talk over the boss.",
 "","## Friction","",
 "- Some cross-priest lines give the fingers small shared habits (Ysolde bandaging Baltasar's hands, Mathilde lending Konstantin candles). They are my DRAFT touches for the Cult as a family, easy to cut.",
 "- `count:` counters do not exist in the build yet; combat would add them to `BossRunner`."]
open(os.path.join(ROOT,"story","Boss_fight_scripts_v2_OPTION.md"),"w").write("\n".join(D)+"\n")
