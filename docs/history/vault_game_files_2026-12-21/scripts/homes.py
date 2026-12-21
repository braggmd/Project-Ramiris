# Home-buying lines: the seller in every settlement with a buyable home, the city's House agent (homes, businesses, loans), and the seizure path.
# Data: the systems thread's data/home/property.json (worldHomes, homes, businesses, loans). Oriid's rulings: both, shelter first (card 15:45);
# a buyable home in every decent-sized settlement, gated by faction trust and quests (15:50). The Rabbit Folk burrow is in rabbit_folk/ (rf_home_*).
# Every line is a placeholder for Luna.
from lib import *
import lib
W=[("crowns_quarry_cottage","Quarry widow","verdant_crowns","quarry_village",600,
    "My husband built it for the two of us. It's too big for one and too small for my sister. Six hundred, and you keep the roses alive.",None,
    "There's a crack in the chimney. It draws better for it. Don't ask me why."),
   ("groves_warden_lodge","Grove quartermaster","whispering_groves","warden_village",900,
    "The lodge by the high hollow. You'll hear the chimes all night. Some people can't sleep for it. The rest can't sleep without it.",
    "The lodges are for Wardens and friends of Wardens. Walk the grove road with Sorrel a while. Then come back.",
    "Leave the windows open in a storm. The Shards in the walls like to hear it."),
   ("ice_cutters_hut","Cutters' headman","ice_range","cutters_hamlet",400,
    "Four walls and a stove. The stove is the important part. Four hundred, and you help with the spring cut.",None,
    "Feed the stove before you sleep. People who wait till they wake only learn it once."),
   ("reach_clan_tent","Clan tent-keeper","endless_reach","windborne_camp","ten bundles of barter goods",
    "A Clan tent moves with the camp. You won't own the ground. Nobody does. You'll own the space under the hide, which is better.",
    "Tents go to people the Clans have ridden beside. You haven't yet. Ride with us.",
    "When the camp moves, your tent moves. Wherever we stop, you're home."),
   ("shallows_stilt_house","Reefborn net-mender","azure_shallows","reefborn_village",1200,
    "The stilt house on the end of the row. High tide comes up to the third step. Twelve hundred, and the steps are your business.",
    "The sea folk don't sell to people they don't know. Do something for the village first. The net-menders talk.",
    "At night you'll hear the koi under the floor. Don't count them. The children do that."),
   ("veil_canopy_room","Canopy weaver","verdant_veil","canopy_village",1500,
    "A room in the high branches. The tree decides where it is from season to season. Fifteen hundred, and you'll be Kin enough to climb to it.",
    "Rooms in the canopy are for Kin, and for those the Elder names. She hasn't named you. Finish what you started with her.",
    "If the tree moves your room in the night, don't panic. Follow the ropes. The tree is only showing you something.")]
# each home's "not today" in its own voice (voice pass 12/05); the tent keeps the tent joke
NO_LINE={"crowns_quarry_cottage":"The roses won't wait forever. The house will.","groves_warden_lodge":"It's not going anywhere. Trees don't.",
 "ice_cutters_hut":"It'll keep. Everything keeps up here.","shallows_stilt_house":"It's not going anywhere. The tide only pretends it is.",
 "veil_canopy_room":"It's not going anywhere. Not without a strong wind."}
for hid,who,region,place,price,offer,closed,owned in W:
    pr=price if isinstance(price,str) else f"{price} marks"
    flag=f"home.owned.{hid}.{place}"
    conv(f"hm_{hid}",f"Buying the {hid.replace('_',' ')} ({region}, {place}): price {pr} (property.json worldHomes).","offer",[
     N("offer",who,offer,options=[
      O(f"I'll take it. ({pr})","buy",set=[flag]),
      O("What's the catch?","catch"),
      O("Not today.","no")]),
     N("catch",who,"Catch? You'd have neighbours. Some of them are me.",options=[O(f"I'll take it. ({pr})","buy",set=[flag]),O("Not today.","no")]),
     N("buy",who,owned),
     N("no",who,NO_LINE.get(hid,"It's not going anywhere. Well. Unless it's a tent."))],
     f"{region} home",f"Act 2 on, talking to the {who.lower()} in {place} with the gate in property.json met. Takes {pr}","%s"%who)
    if closed:
        conv(f"hm_{hid}_closed",f"The {hid.replace('_',' ')} gate isn't met yet (property.json worldHomes gate). Points the player at what opens it.","say",[N("say",who,closed)],
         f"{region} home",f"Asking about the home before the gate is met","%s"%who)
conv("hm_outskirts_city_house","Buying a house in the outskirts city (price 2000, no gate).","offer",[
 N("offer","Outskirts clerk","Two thousand. Walls are sound. Roof is sound. The neighbours are loud. The last owner went past the storm line to see what was there.",options=[
  O("I'll take it. (2000 marks)","buy",set=["home.owned.outskirts_city_house.outskirts_city"]),
  O("Did he come back?","back"),O("Not today.","no")]),
 N("back","Outskirts clerk","Would I be selling his house?",options=[O("I'll take it. (2000 marks)","buy",set=["home.owned.outskirts_city_house.outskirts_city"]),O("Not today.","no")]),
 N("buy","Outskirts clerk","Key's on the nail. Don't go past the storm line."),
 N("no","Outskirts clerk","Suit yourself.")],
 "outskirts_city home","Act 2 on, at the outskirts clerk's office. Takes 2000","Outskirts clerk")
# ---------- The city: the House agent (homes, businesses, loans) ----------
conv("hm_city_agent","The House agent in the city sells homes and businesses from Act 2 (opensFrom act 2; the Festival ledger fair). The House lends at 10 percent a week; three missed payments and it seizes.","hello",[
 N("hello","House agent","Property. The only thing in this city that doesn't run away when the Thralls come. What are you after?",options=[
  O("A place to live.","home"),O("A business.","biz"),O("Tell me about loans.","loan"),O("Just looking.","bye")]),
 N("home","House agent","Rooms in the Ring go by the week. Flats are by the parks, and townhouses in the Civic Heart. The estates on the Crown Terraces need a House behind you. The map on the wall has prices.",next="hello"),
 N("biz","House agent","A market stall pays if food keeps coming. A workshop pays more if the metal does, and more again if you work there yourself. A tavern pays best and closes first when the streets go bad.",next="hello"),
 N("loan","House agent","The House lends at a tenth a week. Miss three payments and the House takes the property back, politely. Your shelter in the old hall is never part of it.",options=[
  O("And if I can't pay?","seize"),O("Back to the map.","hello")]),
 N("seize","House agent","Then the House will have small jobs. Unpleasant ones. Do them, and you buy it back. Most people find they can.",next="hello"),
 N("bye","House agent","Looking is free. Everything else isn't.")],
 "City, House agent","Act 2 on, at the House agent's office. The buy screens follow property.json homes and businesses","House agent")
conv("hm_city_bought","The House agent after a purchase in the city.","say",[
 N("say","House agent","Signed. The House thanks you. The street will want to know who you are now. Try to be someone it likes.")],
 "City, House agent","After any home.owned.<id>.<district> set in the city","House agent")
conv("hm_estate","The estate needs a House behind the buyer, and usually a loan (property.json estate usuallyLoan).","say",[
 N("say","House agent","The Crown Terraces don't sell to people. They sell to Houses. Find a House that will stand behind you, and I'll find you a terrace.",options=[
  O("I have one.","yes",need=["standing.house.trusted"]),O("I'll be back.","no")]),
 N("yes","House agent","Then it's ten thousand, which nobody has. Shall I draw up the loan?",options=[
  O("Draw it up.","loan",set=["home.owned.estate.crown_terraces","ws.debt.house"]),O("Not yet.","no")]),
 N("loan","House agent","Congratulations. You own a terrace with a garden. You also own a very large debt. The first payment is in seven days."),
 N("no","House agent","The terrace will wait. Terraces are patient.")],
 "City, House agent","Asking about the estate. Needs House standing (trusted); the loan sets ws.debt.<house>","House agent")
conv("hm_payment_missed","A missed loan payment. Two warnings before the seizure at three (loans.missedPaymentsToSeize).","say",[
 N("say","Narration","A runner is waiting on your step with a folded note.",next="say2"),
 N("say2","House runner","The House is disappointed. The House is still polite. That's one.")],
 "Any owned home","On the first and second missed payment (the line says 'That's two' on the second)","House runner")
conv("hm_seized","The seizure. The House takes the property and offers dirty work to buy it back (loans.seizureOffer). The shelter is never touched.","door",[
 N("door","House agent","The lock on your door is new, and it isn't yours.",next="say"),
 N("say","House agent","Three payments. The House is a creature of its word. But the House also has a problem in the Veinworks that needs a quiet person.",options=[
  O("What kind of problem?","job",set=["quest.house_buyback.on"]),O("Keep it.","keep")]),
 N("job","House agent","The kind you don't write down. Do it, and the key comes back to you."),
 N("keep","House agent","As you like. The shelter's still yours. Nobody takes that.")],
 "Any owned home","After the third missed payment. Sets home.seized.<id>; the buyback job clears it","House agent")
lib.write(["homes","/mnt/project-files/v9-plan/scripts/homes"],"Home-buying: when each conversation plays","PLAY_WHEN.md")
