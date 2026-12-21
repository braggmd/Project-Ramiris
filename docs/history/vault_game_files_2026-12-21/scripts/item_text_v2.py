# Item text v2: quality tiers, smith grades and reforging, armour, relics, and the merchant and haggling talk.
# 2026-12-04, coordinator relay 01:45Z, for the progression and loot thread (code/progression/growth.json, patch 0004).
# Oriid 12/04 (in the quest thread): "have 20,000 be the rich, the king would be around 100,000 gold. so 100,000 would be what
# we need the player to aspire to if the financial game suits them ... the citys gold is a universal resource, even if it may be
# devalued in the verge". The coin is the gold mark. "The verge" is read here as the lands outside the city wall (GUESS, marked).
# Writes text/item_text_v2.json (quality, grades, reforge, armour, relics, consumable groups), text/merchant_barks.json,
# merchants/ (conversations, lib format) and story/Item_text_and_merchants_v1_OPTION.md. Numbers stay the loot thread's.
import json, os, re, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import N, O, conv, write, BAD, no_three
HERE=os.path.dirname(os.path.abspath(__file__)); ROOT=os.path.dirname(HERE)
X=BAD+[re.compile(p,re.I) for p in [r"\bfavou?r\b",r"\bcolou?r\b",r"\bposture\b",r"\bcombo\b",r"\blamp-?bearer\b",r"\bblood\b",
  r"\b(temperance|chastity|diligence|kindness|charity|humility|patience)\b",r"\b(Celestial|prison|vessel|Unknown|Ramiris|Wade|regression|moons?)\b",
  r"\b[\w']+,\s+[\w']+,\s+(and\s+|or\s+)?[\w']+\b"]]
ERR=[]
def lint(t,w,cap=170):
    try:
        for b in X: assert not b.search(t),(w,t,b.pattern[:20])
        no_three(w,t); assert len(t)<=cap,(w,len(t),t)
    except AssertionError as e: ERR.append(e.args)
    return t

# ---------- quality tiers (growth.json quality: common, fine, master, relic) ----------
QUALITY={
 "common":dict(label="Common",tip="Street work. The smith can take it as far as Balanced."),
 "fine":dict(label="Fine",tip="Made by someone who cared. The smith can take it to Masterwork."),
 "master":dict(label="Master-made",tip="A maker's mark under the grip. The smith can take it all the way to Storied."),
 "relic":dict(label="Relic",tip="Old, and older than the city's records. It takes every grade, and it remembers each one.")}
# one line per weapon per quality it can be reforged into (common weapons get fine and master; fine weapons get master)
FORM={
 "street_cleaver":{"fine":"Rebalanced, the tip lightened. It still chops, but now it chooses where.",
                   "master":"Garrow folded new steel along the spine. It rings when it cuts, like a good bell."},
 "quarterstaff":{"fine":"Iron caps on both ends. It still walks well. It hits better.",
                 "master":"Banded heartwood, oiled dark. It flexes and comes back faster than the hand that swings it."},
 "masons_mallet":{"fine":"A truer head on a longer haft. Rebuilt stone gives way at the first knock.",
                  "master":"Dense stone cut with the grain. Still no current, and now it barely jars the arm."},
 "knuckle_spikes":{"fine":"The spikes are filed even and the iron fits the fingers.",
                   "master":"Shaped to your own knuckles. Nothing slips, and the spikes go in clean."},
 "hunters_javelin":{"fine":"A seasoned shaft and a barbed head. It flies straight and stays where it lands.",
                    "master":"Weighted for the throw by someone who has hunted with it. It comes back to the hand like a habit."},
 "rondel_dagger":{"fine":"A new point on an old Guard blade. Mail parts for it.",
                  "master":"The spike is hardened twice. It finds the gap in plate before you look for it."},
 "guard_pike":{"fine":"Seasoned ash and a fresh head. It holds the line a step further out.",
               "master":"The head is socketed deep and the shaft is straight as a plumb line. A wall of one."},
 "knights_sword":{"master":"The old sun on the guard is recut. The edge holds through a whole night's fighting."},
 "guard_flechette":{"master":"Narrow as a reed and stiff as a bar. It goes through the joint and out the other side."},
 "iron_maul":{"master":"The head is reset on a heartwood haft. Doors stop being a question."},
 "lamplighters_hookblade":{"master":"The curve is honed along its whole length. It still trims a wick, very neatly."},
 "clan_sickle_sword":{"master":"New bronze over the old, and a Clan name scratched on the tang. It cuts from the saddle like wind."},
 "thalor_boarding_spear":{"master":"The hook is barbed and the haft is tarred. What it catches stays caught."},
 "shadow_needle":{"master":"Blacked and balanced. One quiet strike, and it never needs another."},
 "twin_stilettos":{"master":"Matched to the gram. Your two hands stop arguing over which goes first."}}
DEF={"common":["street_cleaver","quarterstaff","masons_mallet","knuckle_spikes","hunters_javelin","rondel_dagger","guard_pike"],
     "fine":["knights_sword","guard_flechette","iron_maul","lamplighters_hookblade","clan_sickle_sword","thalor_boarding_spear","shadow_needle","twin_stilettos"],
     "master":["solari_sunsabre","shock_baton","veyra_ore_hammer"]}
for w,m in FORM.items():
    for q,t in m.items(): lint(t,f"form.{w}.{q}")
for q,d in QUALITY.items(): lint(d["tip"],"quality."+q)

# ---------- smith grades (smith.json gradeNames) and reforging ----------
GRADES=[("Plain","As it came. Nothing wrong with it, and nothing done for it."),
 ("Honed","The edge or the face is dressed. It bites a little deeper."),
 ("Tempered","Heat-treated and settled. One more blow fits in the string before the finisher."),
 ("Balanced","Weighted to your hand. It moves where you mean it to."),
 ("Masterwork","Everything a smith knows, in one piece. The finisher carries on into a second blow."),
 ("Storied","It has a history now, and the smith has told it into the steel. Nothing in the city is better.")]
ARMOUR_GRADES=[("Plain","As it came."),("Honed","Straps refitted and seams doubled."),("Tempered","Hardened where blows land most."),
 ("Balanced","Fitted to you. You forget you are wearing it."),("Masterwork","It turns a blow that should have broken a rib."),
 ("Storied","It has kept you alive long enough to have a story. The smith has stitched that story into it.")]
REFORGE=[("common","fine","From Act 3. Garrow strips it back to the core and remakes it as a Fine piece. It keeps its grade."),
 ("fine","master","From Act 4. A Fine piece is remade with fine ore and a veilshard. It becomes Master-made and can reach Storied.")]
for n,t in GRADES+ARMOUR_GRADES: lint(t,"grade."+n)
for a,b,t in REFORGE: lint(t,"reforge")

# ---------- armour (one body slot; growth.json baseGuard). New ids beyond the two built are PROPOSED for the loot thread ----------
ARMOUR=[
 ("padded_jack","common","Padded Jack","Quilted cloth stuffed with wool. It stops a knife skidding off a rib, and not much more.","PROPOSED"),
 ("plate_vest","common","Plate Vest","Iron plates sewn into a leather vest. Guard surplus, heavy at the shoulders.","built"),
 ("dustveil_leathers","fine","Dustveil Leathers","Oiled hide with pockets in places nobody checks. It moves without a sound.","PROPOSED"),
 ("clan_riding_coat","fine","Clan Riding Coat","A Windborne long coat, split for the saddle and lined against the plains wind.","PROPOSED"),
 ("warden_hide_coat","fine","Warden-hide Coat","Cured from the plates of a fallen Warden. It still smells faintly of goo when it rains.","built"),
 ("guard_officers_brigandine","fine","Guard Officer's Brigandine","Small plates riveted inside red cloth. Officers wear it under the coat so the street can't count the plates.","PROPOSED"),
 ("house_duelling_doublet","master","House Duelling Doublet","A Terrace doublet with steel in the lining. Made to look like silk and fight like mail.","PROPOSED"),
 ("veyra_ore_mail","master","Veyra Ore Mail","Mail of ringing ore-iron. It hums when struck and warns you a breath before the next blow.","PROPOSED")]
for i,q,n,d,s in ARMOUR: lint(d,i)

# ---------- relics (quality relic, cap Storied). PROPOSED names, one per family, found and never bought ----------
RELIC=[
 ("relic_first_watch_blade","slash","The First Watch","A Guard blade older than the Guard. The crossguard shows a sun with every ray still on it.","the Old Castle knight halls, Reckoning or oath"),
 ("relic_drowned_bell_spear","pierce","Bell-Ringer's Spear","A chapel spear pulled from the drowned nave. Strike stone with it and the bay answers.","the Drowned Bell (region quest)"),
 ("relic_last_stitch","jab","The Last Stitch","A surgeon's spike from the First War. It goes in so neatly the wound forgets to bleed.","the Mender's cache (Lirael's quest)"),
 ("relic_anchor_maul","blunt","Anchor-Song Maul","A Warrenkin maul with a groove worn by the anchor song. It hums the note when it lands.","A Door of Your Own (Frostshatter Peaks)"),
 ("relic_riders_knot","slash","Rider's Knot","Nine bronze knots wound on the grip of a Clan blade that came back without its rider.","The Riders' Road (Rhen's quest)")]
for i,f,n,d,w in RELIC: lint(d,i)

# ---------- consumable groups (the 55 consumables keep their v1 text; these are the shop tab and tooltip headers) ----------
GROUPS={"healing":"Bandages and salves. They close a wound over a few breaths.",
 "energy":"Echo vials and charge salts. They give a power back what you spent.",
 "food":"Meals heal slowly and last a while. Better food lasts longer.",
 "remedy":"Each remedy answers one trouble, like the cold or the sludge.",
 "feast":"House and region delicacies. They heal well and give one small edge for the hour."}
for k,t in GROUPS.items(): lint(t,"group."+k)

# ---------- merchant barks (text/merchant_barks.json) ----------
# kinds: general (Ring stalls), smith (Garrow), fence (Dustveil), house (Terrace jeweller), verge (outskirts trader: GUESS)
B={}
def bark(key,*lines):
    B[key]=[lint(l,key,90) for l in lines]
bark("general.greet","Fresh in today. Some of it.","Look all you like. Touching costs nothing either.","Mind the crates. The crates are for sale too.")
bark("general.buy","Good choice. I'd have bought it myself.","Done. Spend the change on something hot.","Pleasure. Come back before the price goes up.")
bark("general.sell","I'll give you a third. A third's honest.","Used, is it? Used is cheaper.","I can move that. Not quickly.")
bark("general.short","You're short. Count again, slower.","That's not enough gold, friend.","Come back when your purse is heavier.")
bark("general.supply_short","Nothing's coming in by road. Prices went up with the dust.","The Cult hit the carts again. Everything costs more today.")
bark("general.supply_glut","Too much of it in the city this week. Take it off my hands.","Cheap today. Cheap won't last.")
bark("smith.greet","Garrow's forge. Put it on the bench.","Show me the edge. ...Who's been chopping wood with this?","Ore, marks and a little time. That's all a better blade costs.")
bark("smith.upgrade","There. One grade better than it was.","Mind it now. It'll cut you if you're careless.","Come back tomorrow. Good steel doesn't hurry.")
bark("smith.cap","That's as far as this one goes. Bring me better metal, or a better blade.","It's all the grade it can take. Any more and it cracks.")
bark("smith.reforge","Down to the core and back up. It'll be a better make than it was born.","Fine ore and a veilshard. Expensive. Worth it.")
bark("smith.short_materials","No ore, no grade. I don't make metal out of good intentions.","Bring me the materials. I'll find the marks in your purse.")
bark("fence.greet","Quiet voice. What've you got?","Don't tell me where it's from. I already know.")
bark("fence.sell","A fifth. Hot goods, cold price.","I'll take it. You were never here.")
bark("fence.warrant","There's a warrant on your face. Prices just doubled.","The Guard's looking for you. That costs extra.")
bark("house.greet","The Terrace counter. Do you have an appointment? ...Of course you do.","Everything here is priced in hundreds. Some things in thousands.")
bark("house.poor","Perhaps the stalls in the Ring would suit.","We do have a smaller window. It faces the street.")
bark("house.rich","Ah. A purse like that opens doors. And the back room.","For you, the private case. Mind the glass.")
bark("verge.greet","City gold? Out here it buys less. Goods buy more.","Coin's coin, but it's a long walk to anywhere that wants it.","I'll take your gold. At the wall rate.")
bark("verge.devalued","Out here your gold's worth two-thirds of what it buys inside the wall. Take it or trade.","A charged crystal's worth more to me than a handful of marks.")
bark("verge.barter","Now that's trade. A bundle like that, I can use.","Food for food, hide for hide. That's how it's done this side of the wall.")
# purse tiers: what people say about the player's wealth (Oriid: rich ~20,000, the king ~100,000)
bark("purse.comfortable","Look at you, buying for two.","You've a full purse for a street kid.")
bark("purse.wealthy","People say you've more gold than a guild master.","You're buying like a merchant prince.")
bark("purse.rich","Twenty thousand, they say. That's House money.","They whisper about your purse in the Terraces now.")
bark("purse.kingly","They say you're worth what the King is worth.","A hundred thousand in gold. There isn't a vault in the city that big.")
# property (progression thread 12/04, patch 0008: estate 20,000, trading house 12,000, shipping charter 30,000, counting house 50,000)
bark("property.estate.offer","A Terrace estate. Gardens, a gate and a name on the door. Twenty thousand.","Owning a house up here makes you a neighbour. That's worth more than the house.")
bark("property.estate.bought","Your keys. The gardener comes with it. He doesn't see anything.","Welcome to the Terraces. Wipe your boots on someone else's step.")
bark("property.trading_house.offer","A trading house in the Ring. Twelve thousand, and it pays you back if you're clever.","Stalls rent. A trading house collects.")
bark("property.trading_house.bought","It's yours. The clerks will pretend they always worked for you.","Sign here. Now the rents come to you.")
bark("property.shipping_charter.offer","A charter from Saltmouth. Thirty thousand. Ships go out, gold comes back. Usually.","The sea pays well. It also sinks things.")
bark("property.shipping_charter.bought","Your flag flies in Saltmouth now. Don't look too pleased. Sailors notice.","Chartered. May your ships be dull and come home.")
bark("property.counting_house.offer","A counting house. Fifty thousand. You lend to the city, and the city owes you.","The Houses started with one of these. Look at them now.")
bark("property.counting_house.bought","You're a lender now. Half the city will love you, and the other half will owe you.","Your ledgers. Keep them better than the Almoner kept hers.")
# haggling outcomes (PROPOSED: one try per purchase, read from Presence and Standing)
bark("haggle.win","Fine! Fine. You've a tongue like a file.","Take it at that and stop looking at me.","Agreed. Don't tell anyone what you paid.")
bark("haggle.lose","No. That's the price.","I've children. They eat. No.","Try that at the House counter and see where it gets you.")
bark("haggle.insult","Now it's dearer. Keep going.","That's an insult. The price just went up for the day.")
bark("haggle.standing_high","For you? I'll knock some off. You've done right by this street.")
bark("haggle.standing_low","I know who you are. Full price, and I'm counting the coins twice.")

# ---------- conversations (merchants/) ----------
NA="Narration"
def C(fid,comment,nodes,when,speaker,need=None):
    for n in nodes:
        for t in [n["line"]]+[o["text"] for o in n.get("options",[])]: lint(t,fid)
    conv(fid,comment,nodes[0]["id"],nodes,"merchants",when,speaker,need=need)
C("mt_haggle_intro","The first haggle (teaches the haggle). Any stall-keeper, the first time the player buys something over 50 marks.",[
 N("a","Stall-keeper","That's the price on the tag. Of course, a tag's only an opening offer.",options=[
   O("Then here's mine. Less.","b",set=["haggle.taught"]),O("The tag's fine.","c",set=["haggle.taught"])]),
 N("b","Stall-keeper","Ha! You can try once. Do it well and you'll pay less. Do it badly and I remember your face."),
 N("c","Stall-keeper","An honest customer. My favourite kind, and the rarest.")],
 "The first purchase over 50 marks at any stall","Stall-keeper")
C("mt_garrow_intro","Garrow the Ring smith, first visit. Teaches grades, quality and reforging in his voice.",[
 N("a","Garrow","Put it on the bench. ...Common steel, honestly made. I can take it so far, and then it'll take no more.",next="b"),
 N("b","Garrow","Each grade costs ore and marks. A better make goes higher. A Fine blade takes Masterwork. Master-made takes everything I've got.",options=[
   O("And if my blade's common?","c"),O("What's a grade worth?","d")]),
 N("c","Garrow","Then one day I'll strip it to the core and remake it. That's reforging. It's dear, and it's the best gold you'll spend."),
 N("d","Garrow","Tempered gives you another swing before the finisher. Masterwork carries the finisher on into a second blow. Ask your arms whether that's worth it.")],
 "First visit to the Ring forge","Garrow")
C("mt_verge_trader","An outskirts trader beyond the wall, first meeting. City gold is good here, at a worse rate (Oriid 12/04; 'the verge' is a GUESS for the lands outside the wall).",[
 N("a","Outskirts trader","City gold. Yes, I'll take it. Everyone takes it. But out here it's a long walk to anywhere that wants it.",next="b"),
 N("b","Outskirts trader","So I give you two-thirds of what it'd buy inside the wall. Or bring me goods. Goods I can eat.",options=[
   O("That's robbery.","c"),O("What goods do you want?","d")]),
 N("c","Outskirts trader","It's distance. Robbery's what the Pack Hunters do to the carts."),
 N("d","Outskirts trader","Whatever the weather's short of. Hides before winter, salt before the rains. Ask me again next week, it'll be different.")],
 "First trade at any outskirts camp or village","Outskirts trader")
C("mt_house_vault","The House counter's private case: shown once the player carries 20,000 marks (Oriid: 20,000 is rich).",[
 N("a","House factor","Twenty thousand in gold. You're carrying a House's worth on your belt. That's not safe, and it's not wise.",options=[
   O("What would you suggest?","b"),O("I like it on my belt.","c")]),
 N("b","House factor","A strongroom. A seat at the counting table. Some of my clients buy a street. You could buy a street."),
 N("c","House factor","Then walk in the middle of the road, and never at night.")],
 "Once the purse reaches 20,000 (purse.rich)","House factor",need=["purse.rich"])
C("mt_kings_purse","Rumour when the player reaches 100,000, the King's wealth (Oriid's aspiration ceiling).",[
 N("a","Ring gossip","Did you hear? Somebody in the Ring has as much gold as the King. A hundred thousand. In one purse.",next="b"),
 N("b","Ring gossip","They say the Council wants a word, and the Houses want a marriage, and the Syndicate wants the address.")],
 "Once the purse reaches 100,000 (purse.kingly), a street rumour","Ring gossip",need=["purse.kingly"])

for e in ERR: print("LINT",e)
assert not ERR
OUT={"schemaVersion":1,"draft":True,"status":"DRAFT, story thread (Claude) 2026-12-04",
 "about":"Item text v2: quality labels and tooltips, the reforged form line for each weapon, smith grade tooltips, reforge text, armour and relic items (ids marked PROPOSED need the loot thread), consumable group headers. The 120 v1 item names and descriptions in text/items.json stay as they are.",
 "quality":QUALITY,"weaponQualityDefault":DEF,"weaponForms":FORM,
 "grades":{"weapon":[dict(name=n,tip=t) for n,t in GRADES],"armour":[dict(name=n,tip=t) for n,t in ARMOUR_GRADES]},
 "reforge":[dict(**{"from":a,"to":b,"text":t}) for a,b,t in REFORGE],
 "armour":[dict(id=i,quality=q,name=n,desc=d,status=s) for i,q,n,d,s in ARMOUR],
 "relics":[dict(id=i,family=f,name=n,desc=d,found=w,status="PROPOSED") for i,f,n,d,w in RELIC],
 "consumableGroups":GROUPS}
json.dump(OUT,open(os.path.join(HERE,"text","item_text_v2.json"),"w"),indent=1,ensure_ascii=False)
json.dump({"schemaVersion":1,"draft":True,"about":"Merchant barks by merchant kind and moment, plus purse-tier remarks (Oriid 12/04: rich about 20,000, the King about 100,000) and haggle outcomes. Pick one line at random.","barks":B},open(os.path.join(HERE,"text","merchant_barks.json"),"w"),indent=1,ensure_ascii=False)
write([os.path.join(HERE,"merchants"),"/mnt/project-files/v9-plan/scripts/merchants"],"Merchant conversations: when each file plays","PLAY_WHEN.md")
# ---------- doc ----------
L=["POSITION Item text and merchants v1 (Claude): OPTION, paper only. Words are DRAFT for Luna; numbers are the loot thread's.","",
"# Item text and merchant talk (v1, DRAFT)","",
"Claude, story thread, 2026-12-04 (coordinator relay 01:45Z). Made by `scripts/item_text_v2.py`. Writes `scripts/text/item_text_v2.json`, `scripts/text/merchant_barks.json` and `scripts/merchants/`.","",
"**Oriid's economy (12/04):** \"have 20,000 be the rich, the king would be around 100,000 gold. so 100,000 would be what we need the player to aspire to if the financial game suits them ... the citys gold is a universal resource, even if it may be devalued in the verge\".","",
"- **The coin.** Gold, minted as the mark. Merchants say \"gold\" or \"marks\" for the same coin.",
"- **The verge (GUESS).** The lands outside the city wall. City gold is good there, at a worse rate: prices there are 1.5 times the city's, so city gold buys two-thirds as much. Verge traders pay 85% of that for city goods, and goods buy more (progression patch 0008).",
"- **Wealth talk.** People react to the player's purse at four tiers. `purse.rich` (20,000) opens the House private case, and `purse.kingly` (100,000) starts the King's-purse rumour. The comfortable and wealthy thresholds are 3,000 and 8,000 (progression patch 0008), counted by net worth.","",
"## Quality","","| Quality | Label | Tooltip | Weapons that start here |","|---|---|---|---|"]
for q,d in QUALITY.items(): L.append(f"| {q} | {d['label']} | {d['tip']} | {', '.join(DEF.get(q,[])) or 'relics only'} |")
L+=["","## Reforged forms","","Each weapon keeps its v1 description at its starting quality. When the smith reforges it, the new line replaces the description.","","| Weapon | Fine | Master-made |","|---|---|---|"]
for w,m in FORM.items(): L.append(f"| `{w}` | {m.get('fine','(starts Fine)')} | {m.get('master','')} |")
L+=["","## Smith grades","","| Grade | Weapon | Armour |","|---|---|---|"]
for (n,t),(n2,t2) in zip(GRADES,ARMOUR_GRADES): L.append(f"| {n} | {t} | {t2} |")
L+=["","Reforging:",""]+[f"- **{a} to {b}.** {t}" for a,b,t in REFORGE]
L+=["","## Armour","","| Id | Quality | Name | Description | Status |","|---|---|---|---|---|"]+[f"| `{i}` | {q} | {n} | {d} | {s} |" for i,q,n,d,s in ARMOUR]
L+=["","## Relics (PROPOSED)","","One per weapon family, found and never bought. Each sits at a quest the player already finishes.","","| Id | Family | Name | Description | Found |","|---|---|---|---|---|"]+[f"| `{i}` | {f} | {n} | {d} | {w} |" for i,f,n,d,w in RELIC]
L+=["","## Consumables","","The 55 consumables keep their names and descriptions from `text/items.json`. New shop tab headers:",""]+[f"- **{k}:** {t}" for k,t in GROUPS.items()]
L+=["","## Merchant barks","",f"{sum(len(v) for v in B.values())} lines in {len(B)} moments, in `text/merchant_barks.json`.","","| Moment | Lines |","|---|---|"]
for k,v in B.items(): L.append(f"| `{k}` | {' / '.join(v)} |")
L+=["","## Conversations","","- `mt_haggle_intro`: the first haggle, at any stall.","- `mt_garrow_intro`: Garrow explains grades, quality and reforging.","- `mt_verge_trader`: the first outskirts trade, where city gold buys less.","- `mt_house_vault`: once the purse reaches 20,000.","- `mt_kings_purse`: the street rumour at 100,000.","",
"## Hooks for the loot thread","",
"- **Haggle (PROPOSED).** One try per purchase. The outcome comes from Presence and Standing: a win takes about 10% off, a loss keeps the price, and a bad try (low Presence, Wary or worse) raises that merchant's prices for the day. The flag `haggle.taught` is set by `mt_haggle_intro`. `RabbitFolk.cs` already reads `skill.haggle` for the smuggler.",
"- **Purse flags.** `purse.comfortable` (3,000), `purse.wealthy` (8,000), `purse.rich` (20,000) and `purse.kingly` (100,000), set once by net worth (progression patch 0008).",
"- **Property barks.** `property.<id>.offer` and `.bought` for the estate (20,000), trading house (12,000), shipping charter (30,000) and counting house (50,000).",
"- **Verge rate.** A trader kind `verge` with a sell rate below the city's (two-thirds in the text; the number is yours).",
"- **Ids.** Six armour ids and five relic ids are PROPOSED. Rename freely and tell me; the text follows.",""]
open(os.path.join(ROOT,"story","Item_text_and_merchants_v1_OPTION.md"),"w").write("\n".join(L))
print("forms",sum(len(m) for m in FORM.values()),"armour",len(ARMOUR),"relics",len(RELIC),"barks",sum(len(v) for v in B.values()))
