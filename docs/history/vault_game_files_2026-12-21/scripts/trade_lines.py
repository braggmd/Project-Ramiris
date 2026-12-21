# Trade page lines: the city merchant's yard keeper and the Verge trader. 2026-12-04, offered by the quest thread
# (UI/TraderPage.cs placeholders in v9-quests patch 0009). Writes text/trade_lines.json and a section in the item doc.
# Keys match TraderPage.Take/Fill: greet (city|verge, by purse tier), buy.<cargo>, sell.<cargo> ({marks} is the pay),
# cart.<id> on trade-up, why.<reason> for the refusals, and supply.<word> for the row hint.
# "The Verge" = the lands outside the city wall (GUESS, kept marked in the item doc).
import os, re, sys, json
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import BAD, no_three
HERE=os.path.dirname(os.path.abspath(__file__)); ROOT=os.path.dirname(HERE)
X=BAD+[re.compile(p,re.I) for p in [r"\bfavou?r\b",r"\bcolou?r\b",r"\bcombo\b",r"\bblood\b",r"\b(north|south|east|west)",
  r"\b(Celestial|prison|vessel|Unknown|Ramiris|Wade)\b",r"\b[\w']+,\s+[\w']+,\s+(and\s+|or\s+)?[\w']+\b"]]
ERR=[]
def chk(k,t):
    try:
        for b in X: assert not b.search(t),(k,t,b.pattern[:20])
        no_three(k,t); assert len(t)<=120,(k,t)
    except AssertionError as e: ERR.append(e.args)
T={
 "greet":{
  "city":["Loads for the Verge. Mind the roads, and mind your cart.","Grain's cheap this week. Out past the wall it won't be.",
          "Buying to sell outside? Smart. Half the yard's doing it."],
  "city.purse.wealthy":["Back again. You're keeping my yard in business."],
  "city.purse.rich":["Good to see you. I put the best loads aside, just in case."],
  "city.purse.kingly":["Whatever you want. I'll have the boys load it for you."],
  "verge":["City cloth? City metal? Let's see what you hauled out here.","Came up the road with a full cart? Brave. Show me.",
           "Your city marks spend thin out here. Your cargo doesn't."],
  "verge.purse.rich":["You again. Word is you buy half the city's yards."],
  "verge.short":["We've gone without for weeks. Whatever you've brought, I'll pay well."]},
 "buy":{"grain_sacks":"Grain, on your cart. Keep it dry.","cloth_bolts":"Cloth, on your cart. Out there they patch their patches.",
        "metal_ingots":"Ingots, on your cart. Heavy. Mind the axle.","medicine_chest":"Medicine, on your cart. Don't let it freeze.",
        "crystal_crate":"A crystal crate, on your cart. Pad it well."},
 "sell":{"grain_sacks":"Bread for a month. Done. {marks} marks.","cloth_bolts":"New coats before the cold. Done. {marks} marks.",
         "metal_ingots":"Nails at last. Done. {marks} marks.","medicine_chest":"You've no idea what this is worth here. Well, {marks} marks.",
         "crystal_crate":"Light for the long nights. Done. {marks} marks."},
 "cart":{"mule":"Your mule's at the yard gate. She bites.","cart":"Your cart's at the yard gate. Grease the wheels.",
         "caravan":"Your caravan's at the yard gate. You'll want guards."},
 "why":{"no_cargo":"I don't deal in that.","verge_buy":"Buy cargo in the city. Out here you sell it.",
        "cart_full":"Your cart can't take that much.","too_poor":"That's {marks} marks. Come back when you have it.",
        "city_sell":"City yards won't pay Verge prices. Take it out past the wall.","none_held":"You carry none of that.",
        "have_caravan":"You already run a caravan. There's nothing bigger.","carts_city":"Carts are sold in the city.",
        "nothing_wanted":"You carry nothing I want."},
 "supply":{"short":"they're short","scarce":"scarce here","cut_off":"none to be had","glut":"plenty here"}}
def walk(k,v):
    if isinstance(v,str): chk(k,v)
    elif isinstance(v,list): [chk(k,x) for x in v]
    else: [walk(k+"."+a,b) for a,b in v.items()]
walk("trade",T)
for e in ERR: print("LINT",e)
assert not ERR
json.dump({"draft":True,"about":"Trade page lines [DRAFT - Claude 2026-12-04] for UI/TraderPage.cs. greet.<city|verge> (+ .purse.<tier> once the purse flag is set; verge.short when the settlement is short); buy/sell/cart keyed by cargo or cart id; {marks} is filled by the page; why.* replace the refusal strings; supply.* replace Word().",
           "lines":T},open(os.path.join(HERE,"text","trade_lines.json"),"w"),indent=1,ensure_ascii=False)
print("ok")
