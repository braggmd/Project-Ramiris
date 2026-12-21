# Oriid's card 12/04 18:38 UTC: no oil in the world (crystal and tallow). Swaps every "oil" in player text and art notes
# for tallow (fuel for old wick lamps), pitch (the spill that flashes into fire), wax or grease (leather, locks, saddles).
# Ids (status "oil", grade "oiled", flags, page ids oil_pyre / mat_oil) stay so code and saves keep working.
# Run: python3 no_oil_pass.py <root> ...   (each root: a game checkout, or the vault Claude/scripts folder)
import os, re, sys
R = [
 ("Oiled hide pays for itself.", "Waxed hide pays for itself."),
 ("A burning foe near oil is a bigger problem for everyone.", "A burning foe near pitch is a bigger problem for everyone."),
 ("Cloth and Hide (oiled)", "Cloth and Hide (waxed)"),
 ("It's standing in oil. Burn it.", "It's standing in pitch. Burn it."),
 ("It's standing in oil. Do the honours.", "It's standing in pitch. Do the honours."),
 ("Foes stand on dry grass, oil or straw", "Foes stand on dry grass, pitch or straw"),
 ("dry brush or oil under a foe", "dry brush or pitch under a foe"),
 ("Fire spreads along anything dry or oiled", "Fire spreads along anything dry or pitch-soaked"),
 ("The oil channel's end stone", "The pitch channel's end stone"),
 ("Salty, oily, very filling.", "Salty, rich, very filling."),
 ("Oiled cloth and hide that sheds water.", "Waxed cloth and hide that sheds water."),
 ("It burns with no oil, and the dark backs away from it.", "It burns with no fuel, and the dark backs away from it."),
 ("oiled where it cracked", "waxed where it cracked"),
 ("Pyre r3, Oil Channel", "Pyre r3, Pitch Channel"),
 ('"name": "Oiled"', '"name": "Pitch-soaked"'),
 ("Coated in oil.", "Coated in pitch."),
 ('"a": "Oiled"', '"a": "Pitch-soaked"'),
 ("Oil goes up all at once.", "Pitch goes up all at once."),
 ("Oiled + Pyre → Flash fire", "Pitch-soaked + Pyre → Flash fire"),
 ('"name": "Oil and Spark"', '"name": "Pitch and Spark"'),
 ("Set an oiled foe alight.", "Set a pitch-soaked foe alight."),
 ("first oil flash on a foe", "first pitch flash on a foe"),
 ("Oil doesn't catch. It goes up, all of it, at once.", "Pitch doesn't catch. It goes up, all of it, at once."),
 ("Spilled oil, and a flame.", "Spilled pitch, and a flame."),
 ("Ignite on an oiled target or oil-soaked cell", "Ignite on a pitch-soaked target or cell"),
 ('"name": "Oil",', '"name": "Pitch",'),
 ('"unlock": "first oil seen"', '"unlock": "first pitch seen"'),
 ("Half the Ring's dark. I've no oil.", "Half the Ring's dark. I've no tallow."),
 ("like cheap oil.", "like cheap tallow."),
 ("How long can the oil last?", "How long can the tallow last?"),
 ("Oil's short, wicks are shorter.", "Tallow's short, wicks are shorter."),
 ("Take the oil for the gates instead.", "Take the tallow for the gates instead."),
 ("Oil's bought somewhere.", "Pitch is bought somewhere."),
 ("Wick and oil. My father would laugh.", "Wick and tallow. My father would laugh."),
 ("Flour and lamp oil.", "Flour and tallow."),
 ("Cheaper oil, longer wicks.", "Cheaper tallow, longer wicks."),
 ("and never lights the oil pooled under it.", "and never lights the pitch pooled under it."),
 ("at the sealed oil store he stops", "at the sealed pitch store he stops"),
 ("At the sealed oil store he laughs again", "At the sealed pitch store he laughs again"),
 ("buys four jars of lamp oil, and walks back.", "buys four bundles of tallow candles, and walks back."),
 ("Oil. In Inkward. Everything here is paper.", "Candles. In Inkward. Everything here is paper."),
 ("where someone will oil it.", "where someone will grease it."),
 ("oil-dark caves", "pitch-dark caves"),
 ("They say the lock's been oiled, though.", "They say the lock's been greased, though."),
 ("and someone oils the lock.", "and someone greases the lock."),
 ("dark oil-green plates", "dark bottle-green plates"),
 ("a long, oily, dun-brown quill", "a long, greasy, dun-brown quill"),
 ("thin as oiled paper", "thin as waxed paper"),
 ("Oil Channel", "Pitch Channel"), ("oil channels", "pitch channels"), ("Oil channels", "Pitch channels"), ("oil channel", "pitch channel"),
 ("oil trough", "pitch trough"), ("black oil", "black pitch"), ("sealed oil store", "sealed pitch store"), ("oil spill", "pitch spill"),
 ("is oiled and burns", "is pitch-soaked and burns"), ("is oiled;", "is pitch-soaked;"), ("an oiled thrall", "a pitch-soaked thrall"),
 ("anything oiled", "anything pitch-soaked"), ("it oils anyone wading", "it coats anyone wading"), ("oil-dark", "pitch-dark"),
 ("a room full of oil.", "a room full of pitch."), ("show oil bought", "show pitch bought"), ("ledgers. Oil bought", "ledgers. Pitch bought"),
]
SKIP_DIRS = {".git", ".godot", "node_modules", "archive", "_archive"}
hits = {}
for root in sys.argv[1:]:
    for dp, dns, fns in os.walk(root):
        dns[:] = [d for d in dns if d not in SKIP_DIRS]
        for fn in fns:
            if not fn.endswith((".json", ".py", ".md", ".cs")) or fn == "no_oil_pass.py": continue
            p = os.path.join(dp, fn)
            try: s = open(p, encoding="utf-8").read()
            except Exception: continue
            t = s
            for a, b in R: t = t.replace(a, b)
            if t != s: open(p, "w", encoding="utf-8").write(t); hits[p] = sum(s.count(a) for a, _ in R)
for p, n in sorted(hits.items()): print(n, p)
print(len(hits), "files")
