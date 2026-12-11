#!/usr/bin/env python3
"""[DRAFT - Claude] quests and progression thread 12/04. Loot and item content, end to end.

Writes:
  data/items/loot_items.json     new items: foe materials and trophies (vile, never colourful), body armour on the money
                                 scale, the seven labyrinths' rewards (a Keeper weapon, a King's Trial armour, a Proving
                                 keepsake each), the Warden captains' marks, and the luxury sinks toward "kingly".
  data/economy/drop_tables.json  what each foe drops, by kind (Hulk by left hand, Binder and its queen, Wardens and the
                                 three captains, the four beast tribes, the Cult), with region extras and act grades.
  data/economy/merchants.json    one merchant per district: stock, price lean, act gates, a rotating rare slot.
  and re-prices the weapons in data/items/items.json onto the 100,000 scale (they were priced for the old ~2,200 game).

Systems/Loot.cs and Systems/Merchants.cs read them. Run: python3 tools/gen_loot.py (prints the income model).

Money scale (Oriid 12/03): comfortable 3,000, wealthy 8,000, rich 20,000, kingly 100,000. Smith steps cost 30 to 900,
bounties pay ~30 to ~2,200, homes 20,000 to 50,000. Loot is the fighter's side income: a player who fights everything
should bank roughly 12,000 to 15,000 from drops over a full run if they sell everything: about a hunter's bounty income, far less than trade.
"""
import json, os, re

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
P = lambda *a: os.path.join(ROOT, *a)


def load(path):
    t = open(path, encoding="utf-8").read()
    return json.loads(re.sub(r"^\s*//.*$", "", t, flags=re.M))


def item(id, name, kind, price, weight=0.5, stack=20, **kw):
    return {"id": id, "name": name, "kind": kind, "price": price, "weight": weight, "stack": stack, **kw, "by": "[DRAFT - Claude] loot 12/04"}


# ---------------------------------------------------------------------------------------------------------- foe materials
# art notes: Oriid 12/02-12/04: foes are evil, vile abominations, not colourful. Binder dark shiny green (wasp), Hulk keeps
# its orange glow, thralls are sludge-black. Colour only where the foe already glows.
FOE_ITEMS = [
    item("thrall_sludge", "Jar of Thrall Sludge", "material", 4, 0.6, good="medicine",
         art="black, tar-thick, a skin forms on it; it moves a little in the jar", use="apothecaries buy it for purges; the Veiled Flame burns it"),
    item("thrall_tooth", "Thrall Tooth", "material", 2, 0.05, good="medicine", art="grey, too long, root still wet"),
    item("pack_hunter_tendon", "Pack Hunter Tendon", "material", 18, 0.2, good="cloth", art="grey-black cord, stretches and snaps back; smells of rot"),
    item("skirler_reed", "Skirler Throat-reed", "material", 35, 0.1, good="medicine", art="a split bone reed slick with mucus; it still whistles if you breathe on it"),
    item("binder_chitin", "Binder Chitin", "material", 30, 0.4, good="cloth", art="dark bottle-green plates with a wet sheen, edges serrated"),
    item("binder_venom_sac", "Binder Venom Sac", "material", 70, 0.2, good="medicine", art="a swollen grey-green bladder; handle with tongs"),
    item("binder_queen_stinger", "Binder Queen's Stinger", "material", 650, 1.2, 5, good="medicine", art="a forearm-long black barb, still beading venom"),
    item("hulk_plate", "Hulk Shell Plate", "material", 60, 3.0, 10, good="metal", art="scorched black slab fused to flesh, dull orange seams that cool slowly"),
    item("hulk_core", "Hulk Cinder Core", "material", 300, 1.5, 5, good="crystal", art="a fist of embered slag that keeps its orange glow for days; warm to hold, smells of burnt hair"),
    item("hulk_claw_hook", "Hulk Claw Hook", "material", 260, 2.0, 5, good="metal", art="a black hooked talon grown through a gauntlet"),
    item("hulk_shield_slab", "Hulk Shield Slab", "material", 260, 4.0, 5, good="metal", art="a slab of fused plate and bone, gouged from many blades"),
    item("warden_honour_cord", "Warden's Honour Cord", "material", 320, 0.1, 10, good="cloth", art="knotted grey sinew a Warden wears; each knot a kill it counted worthy"),
    item("warden_blade_shard", "Warden Blade Shard", "material", 140, 0.8, 10, good="metal", art="a dark, pitted shard of a Warden's blade, still keen"),
    item("rimeback_frost_hide", "Rimeback Frost-hide", "material", 90, 2.0, 10, good="cloth", art="matted grey-white hide crusted with dirty ice"),
    item("stiltwing_quill", "Stiltwing Quill", "material", 60, 0.1, 20, good="cloth", art="a long, greasy, dun-brown quill with a hooked tip"),
    item("hollowhorn_horn", "Hollowhorn Horn", "material", 110, 1.5, 10, good="medicine", art="a cracked, hollow grey horn that moans in wind"),
    item("brinejaw_tooth", "Brinejaw Tooth", "material", 95, 0.3, 20, good="medicine", art="a yellowed serrated tooth crusted with salt"),
    item("cult_sigil_ring", "Cult Sigil Ring", "material", 45, 0.05, 20, good="metal", fenceOnly=True, art="tarnished iron, the Cult's mark scratched in; no honest shop will take it"),
    item("adept_ward_glass", "Adept's Ward-glass", "material", 180, 0.2, 10, good="crystal", art="a cloudy lens an adept wore; it holds a faint smear of its ward"),
]
# 12/04 Azure Expanse: the charged fauna (art thread's sea set, combat kits). Living creatures, not the Cult's abominations:
# they keep their own glow. The sky whale is never hunted and drops nothing; the trench behemoth is one set piece.
SEA_ITEMS = [
    item("drake_membrane", "Drake Wing-membrane", "material", 80, 0.3, 10, good="cloth", art="blue membrane, thin as waxed paper, a glowing vein still faintly lit"),
    item("drake_horn", "Azure Drake Horn", "material", 150, 0.8, 10, good="medicine", art="a swept-back blue-black horn, ridged, cold to the touch"),
    item("siren_claw", "Siren Claw", "material", 90, 0.3, 20, good="metal", art="a long hooked claw, eel-grey, sharp enough to shave with"),
    item("siren_lure", "Siren's Lure", "material", 240, 0.4, 5, good="crystal", art="the glowing bulb from a siren's brow; it pulses slower out of the water and hums when held to the ear"),
    item("phantom_rag", "Veil Phantom Rag", "material", 45, 0.1, 20, good="cloth", art="pale, rotten-looking cloth that is really skin; it makes no sound however you crumple it"),
    item("phantom_core", "Veil Phantom Core", "material", 280, 0.5, 5, good="crystal", art="a pale bead of fixed Dawnlight that never dims; it warms what it touches"),
    item("barnacle_plate", "Barnacle-hulk Plate", "material", 40, 2.0, 10, good="metal", art="a slab of barnacled shell, rock-grey outside, raw red inside"),
    item("reef_coral_plate", "Reef Warden's Coral", "material", 120, 2.5, 10, good="crystal", art="a plate of living coral off a reef warden's shell; its tide lines fade by the day"),
    item("behemoth_scale", "Trench Behemoth Scale", "material", 420, 4.0, 10, good="metal", art="an armoured scale the size of a shield, black with a dull blue sheen"),
    item("behemoth_lure", "Behemoth Lure", "material", 1200, 2.0, 3, good="crystal", art="one of the three great lures; it still pulses on the beat of the bite"),
]
FOE_ITEMS = FOE_ITEMS + SEA_ITEMS

# ---------------------------------------------------------------------------------------------------------- body armour
# guard = share of incoming damage taken off before smith grades (Growth.Guard; cap 0.5)
ARMOUR = [
    item("padded_jack", "Padded Jack", "armour", 90, 3.0, 1, slot="body", guard=0.04, act=1),
    item("leather_brigandine", "Leather Brigandine", "armour", 420, 5.0, 1, slot="body", guard=0.07, act=1),
    item("guard_mail", "Guard Mail Shirt", "armour", 1400, 8.0, 1, slot="body", guard=0.10, act=2),
    item("scale_hauberk", "Scale Hauberk", "armour", 3200, 10.0, 1, slot="body", guard=0.12, act=3),
    item("chitin_lamellar", "Chitin Lamellar", "armour", 4800, 6.0, 1, slot="body", guard=0.13, act=3, art="Binder chitin laced in rows; it looks like what it was"),
    item("citadel_half_plate", "Citadel Half-plate", "armour", 9000, 12.0, 1, slot="body", guard=0.15, act=4),
    item("terrace_gilded_plate", "Terrace Gilded Plate", "armour", 24000, 13.0, 1, slot="body", guard=0.18, act=4, art="the only bright armour in the city; nobles' work"),
]

# ---------------------------------------------------------------------------------------------------------- labyrinths
# Keeper -> weapon, King's Trial -> armour, Proving -> keepsake (trinket). All unsellable. Weapons are "built": false
# until the combat thread gives them a moveset (they use their family's).
LABS = [
    # id, act, weapon (id, name, family, does), armour (id, name, guard, does), keepsake (id, name, does)
    ("pyre", 1, ("cinder_brand", "Cinder Warden's Brand", "slash", "Pyre woven into its string burns 30% longer; it never dulls in heat"),
                ("lampwright_coat", "Lampwright's Coat", 0.09, "Fire and heat take 20% less"),
                ("banked_ember", "Banked Ember", "The first Pyre cast after a rest costs nothing")),
    ("hoarfrost", 1, ("rime_needle", "Rime Bride's Needle", "jab", "Hits on a Chilled foe count as backstabs"),
                ("frostbound_mantle", "Frostbound Mantle", 0.10, "Cold and Chilled wear off twice as fast"),
                ("unmelting_bead", "Unmelting Bead", "Ice you make lasts 25% longer")),
    ("volt", 2, ("linesman_hook_pike", "Linesman's Hook-pike", "pierce", "Carries Volt along its length: a Charged foe in reach takes the arc too"),
                ("copper_laced_jack", "Copper-laced Jack", 0.12, "You never conduct a shock to yourself in water"),
                ("spark_counter", "Spark Counter", "Shows how many foes stand in water or on metal near you")),
    ("aqua", 2, ("mercy_oar_blade", "Drowned Mercy's Oar-blade", "blunt", "A finisher on a Wet foe heals you a little"),
                ("tidewrack_coat", "Tidewrack Coat", 0.12, "Wet no longer slows you"),
                ("mercy_shell", "Mercy's Shell", "Aqua heals on others are 15% stronger")),
    ("thrum", 3, ("bell_clapper", "Bellwright's Clapper", "blunt", "Guard breaks ring: nearby foes flinch"),
                ("ironroot_ringmail", "Ironroot Ringmail", 0.14, "Thrum's push does not move you on a parry"),
                ("tuning_fork", "Tuning Fork", "Detuned foes stay detuned 2 s longer")),
    ("draw", 3, ("listener_staff", "Last Listener's Staff", "blunt", "Draw's well also slows foes caught in it"),
                ("warren_felt", "Warren Felt", 0.13, "Falls hurt half as much"),
                ("low_road_pebble", "Pebble of the Low Road", "Sneaking makes no sound on stone")),
    ("dawnlight", 5, ("shadow_kings_blade", "The King's Shadow-blade", "slash", "Light it with Dawnlight to reveal hidden foes in 12 m"),
                ("tombward_plate", "Tombward Plate", 0.18, "The first blow after you stand still for 3 s takes nothing"),
                ("dawn_glass", "Dawn-glass", "Dawnlight's heal also cleans Cult sludge from you")),
]

LAB_ITEMS, LAB_REWARDS = [], {}
for lid, act, (wid, wname, fam, wdoes), (aid, aname, guard, ados), (kid, kname, kdoes) in LABS:
    LAB_ITEMS += [
        item(wid, wname, "weapon", 0, 2.5, 1, family=fam, material="metal", conducts=fam != "blunt", burns=False, slots=1, unsellable=True, built=False, does=wdoes, source=f"labyrinth.{lid}.keeper"),
        item(aid, aname, "armour", 0, 6.0, 1, slot="body", guard=guard, act=act, unsellable=True, does=ados, source=f"labyrinth.{lid}.trial"),
        item(kid, kname, "gear", 0, 0.1, 1, slot="trinket", unsellable=True, does=kdoes, source=f"labyrinth.{lid}.proving"),
    ]
    LAB_REWARDS[lid] = {"labyrinth.%s.keeper" % lid: wid, "labyrinth.%s.trial" % lid: aid, "labyrinth.%s.proving" % lid: kid}

# ---------------------------------------------------------------------------------------------------------- captains
CAPTAINS = {
    "ysgar": item("ysgar_cleaver", "Ysgar's Cleaver", "weapon", 0, 4.0, 1, family="slash", material="metal", conducts=True, burns=False, slots=1, unsellable=True, built=False,
                  does="Heavy: each blow a Warden would call worthy", art="a notched black cleaver, honour cords knotted round the grip"),
    "hessa": item("hessa_cord", "Hessa's Last Cord", "gear", 0, 0.1, 1, slot="trinket", unsellable=True, does="Wardens fight you one at a time while you wear it", art="one long grey cord, more knots than any other"),
    "korrund": item("korrund_mantle", "Korrund's Mantle", "armour", 0, 9.0, 1, slot="body", guard=0.16, act=4, unsellable=True, does="Pack Hunters hesitate before closing", art="a stitched cloak of Pack Hunter hide, grey and stinking"),
}

# ---------------------------------------------------------------------------------------------------------- luxuries (the long sink)
LUXURY = [
    item("gilt_signet", "Gilt Signet", "vanity", 2500, 0.05, 1, wear="ring"),
    item("court_silk_coat", "Court Silk Coat", "vanity", 6000, 1.0, 1, wear="coat"),
    item("kings_vintage", "Bottle of the King's Vintage", "vanity", 4000, 1.0, 5, wear="none"),
    item("terrace_portrait", "A Portrait Sitting", "vanity", 9000, 0, 1, wear="home", note="hangs in an owned home"),
    item("crystal_chandelier", "Crystal Chandelier", "vanity", 15000, 0, 1, wear="home", note="hangs in an owned estate or townhouse"),
    item("first_war_blade", "Blade of the First War", "vanity", 9500, 3.0, 1, wear="wall", note="an old relic, too worn to fight with; hangs on a wall"),
    item("star_chart_folio", "Star Chart Folio", "vanity", 3200, 1.0, 1, wear="home"),
]

# 12/04 combat patch 0015: Ysgar's last duel on a clean record gives his cloth (warden.ysgar.worthy); a keepsake, not a drop
CAPTAIN_GIFTS = [item("ysgar_cloth", "Ysgar's Cloth", "gear", 0, 0.1, 1, slot="trinket", unsellable=True,
                      does="A Warden who sees it salutes before it charges", art="a strip of black war-cloth, one honour cord knotted through it")]
# 12/11 Ramiris tech weapons (Oriid card: crystal-tech ranged, no firearms; combat lane, Combat/TechWeapons.cs holds the
# hand item with the same id). Sold at the Inkward curio stalls beside the crystal goods.
TECH = [
    item("tech_shard_sling", "Shard Sling", "weapon", 450, 0.9, 1, family="pierce", material="crystal", conducts=False, burns=False, slots=0, built=True,
         does="A palm sling of tuned crystal: each press throws one fast shard. Its cell hums back on its own.",
         art="a palm-sized cradle of brass wire round a pale crystal, a leather loop for the fingers"),
    item("tech_hum_bow", "Hum Bow", "weapon", 950, 1.4, 1, family="pierce", material="crystal", conducts=False, burns=False, slots=0, built=True,
         does="Hold to draw while the hum rises; a full draw goes through the first body.",
         art="a short recurve of dark horn with a crystal rod for a string; it hums when drawn"),
    item("tech_scatter_bell", "Scatter Bell", "weapon", 700, 0.9, 1, family="slash", material="crystal", conducts=False, burns=False, slots=0, built=True,
         does="Struck, it sheds a short cone of shards that knocks fodder back.",
         art="a fist-sized bell of cloudy crystal on an iron handle, a hammer on a cord"),
]

NEW_ITEMS = FOE_ITEMS + ARMOUR + LAB_ITEMS + list(CAPTAINS.values()) + CAPTAIN_GIFTS + LUXURY + TECH

# ---------------------------------------------------------------------------------------------------------- weapon re-price
WEAPON_PRICES = {
    "street_cleaver": 0, "quarterstaff": 60, "masons_mallet": 90, "knuckle_spikes": 70, "hunters_javelin": 25, "rondel_dagger": 120,
    "guard_pike": 220, "thalor_boarding_spear": 380, "lamplighters_hookblade": 340, "clan_sickle_sword": 450, "knights_sword": 600,
    "guard_flechette": 520, "iron_maul": 520, "twin_stilettos": 700, "shadow_needle": 650, "shock_baton": 1200,
    "veyra_ore_hammer": 1600, "solari_sunsabre": 2400,
}

# ---------------------------------------------------------------------------------------------------------- drop tables
# marks: only foes that carry a purse (the Cult). [lo, hi] by act 1..5, then the drop rows: item, chance, count [lo, hi].
def row(i, chance, lo=1, hi=1, fromAct=1):
    return {"item": i, "chance": chance, "count": [lo, hi], **({"fromAct": fromAct} if fromAct > 1 else {})}

DROPS = {
    "thrall":        {"marks": None, "rows": [row("thrall_sludge", 0.30), row("thrall_tooth", 0.25, 1, 2)]},
    "thrall_pack":   {"marks": None, "rows": [row("thrall_sludge", 0.25), row("pack_hunter_tendon", 0.40)]},
    "skirler":       {"marks": None, "rows": [row("skirler_reed", 0.50), row("thrall_sludge", 0.20)]},
    "binder":        {"marks": None, "rows": [row("binder_chitin", 0.60), row("binder_venom_sac", 0.25)]},
    "binder_queen":  {"marks": None, "rows": [row("binder_queen_stinger", 1.0), row("binder_chitin", 1.0, 3, 5), row("binder_venom_sac", 1.0, 1, 2)]},
    "thrall_hulk.empty":  {"marks": None, "rows": [row("hulk_plate", 1.0, 1, 2), row("hulk_core", 0.35)]},
    "thrall_hulk.claw":   {"marks": None, "rows": [row("hulk_plate", 1.0, 1, 2), row("hulk_claw_hook", 0.8), row("hulk_core", 0.40)]},
    "thrall_hulk.shield": {"marks": None, "rows": [row("hulk_plate", 1.0, 2, 3), row("hulk_shield_slab", 0.8), row("hulk_core", 0.40)]},
    "thrall_warden": {"marks": None, "rows": [row("warden_honour_cord", 0.4), row("warden_blade_shard", 0.5), row("thermal_shard_chip", 0.15, fromAct=2)]},
    "cultist":       {"marks": [6, 14, 24, 34, 40], "rows": [row("cult_sigil_ring", 0.30), row("field_bandage", 0.15), row("cult_token", 0.10)]},
    "cult_adept":    {"marks": [20, 40, 70, 100, 120], "rows": [row("adept_ward_glass", 0.5), row("cult_sigil_ring", 0.5), row("healers_draught", 0.2)]},
    "handler":       {"marks": [10, 20, 35, 50, 60], "rows": [row("cult_sigil_ring", 0.4), row("pack_hunter_tendon", 0.3)]},
    "raider":        {"marks": [8, 18, 30, 44, 50], "rows": [row("cult_sigil_ring", 0.2), row("clan_jerky", 0.3), row("ore_scrap", 0.3)]},
    "beast_rimeback":   {"marks": None, "rows": [row("rimeback_frost_hide", 0.8), row("cloth_and_hide_woven", 0.4)]},
    "beast_stiltwing":  {"marks": None, "rows": [row("stiltwing_quill", 0.9, 2, 4), row("feather_fine", 0.3)]},
    "beast_hollowhorn": {"marks": None, "rows": [row("hollowhorn_horn", 0.7), row("cloth_and_hide_rough", 0.5)]},
    "beast_brinejaw":   {"marks": None, "rows": [row("brinejaw_tooth", 0.8, 1, 3), row("shell", 0.4)]},
    "beast":            {"marks": None, "rows": [row("cloth_and_hide_rough", 0.6), row("beast_trophy", 0.05)]},
    # 12/04 Azure Expanse charged fauna (keys are the creatures' def ids; a boss rolls twice)
    "wl_luminous_koi":    {"marks": None, "rows": [row("fish_glow", 1.0)]},
    "wl_barnacle_hulk":   {"marks": None, "rows": [row("barnacle_plate", 0.9, 2, 3), row("shell", 0.5), row("pearl", 0.3)]},
    "wl_reef_warden":     {"marks": None, "rows": [row("reef_coral_plate", 1.0, 1, 2), row("shell", 1.0, 2, 3)]},
    "wl_azure_drake":     {"marks": None, "rows": [row("drake_scale", 0.9, 1, 2), row("drake_membrane", 0.6), row("drake_horn", 0.25)]},
    "wl_veil_phantom":    {"marks": None, "rows": [row("phantom_rag", 0.8, 1, 2), row("phantom_core", 0.3), row("veilshard", 0.15)]},
    "wl_abyssal_siren":   {"marks": None, "rows": [row("siren_claw", 0.8, 1, 2), row("siren_lure", 0.5)]},
    "wl_trench_behemoth": {"marks": None, "rows": [row("behemoth_scale", 1.0, 3, 5), row("behemoth_lure", 1.0, 1, 3), row("pearl", 1.0, 2, 4)]},
}
# never hunted (ecology.json, canon): no drop table, no bounty
NEVER_HUNTED = ["wl_sky_whale"]
# the three named Warden captains drop their mark only when they finally fall (they are rivals before that)
CAPTAIN_DROPS = {c: {"item": it["id"], "once": True} for c, it in CAPTAINS.items()}
# a pack's biggest or a nest's queen (an encounter's "boss" foe) rolls twice
BOSS_ROLLS = 2
# region extras: a small chance of what the land is known for, on any foe there
REGION_EXTRAS = {
    "ice_range": row("kinetic_shard_chip", 0.05), "frostshatter_peaks": row("kinetic_shard_cut", 0.03, fromAct=3),
    "verdant_crowns": row("timber_seasoned", 0.08), "verdant_veil": row("glow_moss", 0.08), "whispering_groves": row("herb", 0.10),
    "twin_mirrors": row("aqua_shard_chip", 0.05), "endless_reach": row("ore_iron", 0.06), "azure_expanse": row("pearl", 0.04),
    "east_farms": row("timber_green", 0.10),
}
# shards grade up with the act
SHARD_GRADE_BY_ACT = ["chip", "chip", "cut", "cut", "flawless"]

# ---------------------------------------------------------------------------------------------------------- merchants
def stock(i, fromAct=1, n=None):
    return {"item": i, **({"fromAct": fromAct} if fromAct > 1 else {}), **({"count": n} if n else {})}

MERCHANTS = [
    {"district": "lumen_ring", "name": "Garrow's yard counter", "kind": "smith", "lean": 1.0,
     "stock": [stock("ore_scrap"), stock("ore_iron"), stock("ore_fine", 3), stock("timber_green"), stock("timber_seasoned"), stock("timber_heartwood", 3),
               stock("cloth_and_hide_rough"), stock("cloth_and_hide_woven", 2), stock("cloth_and_hide_oiled", 3), stock("whetstone"),
               stock("knights_sword"), stock("iron_maul"), stock("padded_jack"), stock("leather_brigandine")],
     "rare": ["veilshard", "ore_fine", "guard_mail"]},
    {"district": "citadel_spine", "name": "The Guard armoury", "kind": "armourer", "lean": 1.0,
     "stock": [stock("guard_pike"), stock("guard_flechette"), stock("rondel_dagger"), stock("guard_mail", 2), stock("scale_hauberk", 3),
               stock("citadel_half_plate", 4), stock("field_bandage"), stock("stitch_kit")],
     "rare": ["thalor_boarding_spear", "shock_baton"]},
    {"district": "civic_heart", "name": "The Apothecaries' Hall", "kind": "apothecary", "lean": 1.0,
     "stock": [stock("field_bandage"), stock("linen_wrap"), stock("herbal_salve"), stock("menders_poultice"), stock("healers_draught", 2),
               stock("antidote"), stock("smelling_salts"), stock("sludge_purge", 2), stock("warming_tea"), stock("cooling_salve"), stock("drying_powder")],
     "rare": ["echo_vial_harmony", "echo_vial_steady", "echo_vial_surge"], "buys": ["thrall_sludge", "binder_venom_sac", "skirler_reed", "hollowhorn_horn", "brinejaw_tooth", "binder_queen_stinger"]},
    {"district": "crown_terraces", "name": "The Terrace jewellers and tailors", "kind": "luxury", "lean": 1.35,
     "stock": [stock("gilt_signet"), stock("kings_vintage"), stock("court_silk_coat", 2), stock("star_chart_folio", 2), stock("terrace_portrait", 3),
               stock("crystal_chandelier", 4), stock("terrace_gilded_plate", 4), stock("gilded_honey_wine"), stock("spun_lantern_sugar")],
     "rare": ["pearl", "drake_scale"], "needs": "purse.comfortable"},
    {"district": "dustveil", "name": "Dustveil noodle row", "kind": "food", "lean": 0.9,
     "stock": [stock("dustveil_noodles"), stock("festival_skewers"), stock("ring_bread"), stock("smoked_eel"), stock("roast_chestnuts"), stock("clan_jerky")],
     "rare": ["lantern_pie"]},
    {"district": "east_farms", "name": "The farm gate", "kind": "general", "lean": 0.85,
     "stock": [stock("plains_milk"), stock("honey_cakes"), stock("grove_berries"), stock("timber_green"), stock("cloth_and_hide_rough"), stock("quarterstaff"), stock("hunters_javelin")],
     "rare": ["honey"]},
    {"district": "inkward", "name": "The Inkward curio stalls", "kind": "curio", "lean": 1.1,
     "stock": [stock("focus_incense"), stock("crystal_dust_tea"), stock("charge_salts"), stock("overload_ward", 2), stock("star_chart_folio", 2),
               stock("thermal_shard_chip"), stock("kinetic_shard_chip"), stock("electrostatic_shard_chip", 2), stock("aqua_shard_chip", 2),
               stock("tech_shard_sling"), stock("tech_scatter_bell", 2), stock("tech_hum_bow", 2)],
     "rare": ["resonant_shard_chip", "gravitational_shard_chip", "luminous_shard_chip"], "buys": ["adept_ward_glass", "hulk_core", "siren_lure", "phantom_core"]},
    {"district": "old_castle_town", "name": "The relic dealer under the old walls", "kind": "relics", "lean": 1.2,
     "stock": [stock("lamplighters_hookblade"), stock("clan_sickle_sword"), stock("twin_stilettos", 2), stock("veyra_ore_hammer", 3),
               stock("solari_sunsabre", 3), stock("first_war_blade", 3)],
     "rare": ["shadow_needle", "chitin_lamellar"], "buys": ["warden_honour_cord", "warden_blade_shard"]},
    {"district": "outskirts", "name": "No name, back of the carters' sheds", "kind": "fence", "lean": 1.1,
     "stock": [stock("lockpick_set_bent"), stock("lockpick_set_steel"), stock("lockpick_set_master", 3), stock("night_drops"), stock("ear_plugs"), stock("knuckle_spikes")],
     "rare": ["shadow_needle", "flamebrandy"], "fence": True, "buys": ["cult_sigil_ring"]},
    {"district": "parkside", "name": "Parkside greengrocers", "kind": "food", "lean": 0.95,
     "stock": [stock("grove_berries"), stock("root_truffles"), stock("herb"), stock("mushroom"), stock("honey"), stock("radiant_tea")],
     "rare": ["glow_moss"]},
    {"district": "veinworks", "name": "Veinworks foundry stores", "kind": "metal", "lean": 0.95,
     "stock": [stock("ore_scrap"), stock("ore_iron"), stock("ore_fine", 2), stock("masons_mallet"), stock("iron_maul"), stock("shock_baton", 2),
               stock("veyra_ore_hammer", 3), stock("iron_stout"), stock("orebread")],
     "rare": ["teraforge", "aetherium"], "buys": ["hulk_plate", "hulk_claw_hook", "hulk_shield_slab", "binder_chitin"]},
    {"district": "warrenrow", "name": "Pell's pawn", "kind": "pawn", "lean": 0.85,
     "stock": [stock("rondel_dagger"), stock("quarterstaff"), stock("padded_jack"), stock("linen_wrap"), stock("whetstone"), stock("lockpick_set_bent")],
     "rare": ["leather_brigandine", "guard_pike", "twin_stilettos"]},
]
# 12/04 Verge trade posts (quests thread): one counter per Verge region where people live, priced in Verge marks (prices.json
# verge.regionWorth: the farther from the wall, the less a city mark buys). "at" is a map place or waystone; "settlement"
# shuts the post while the raid cycle has it raided or burned; "needs" is a flag (the Warren's hatch: a way into the Warren).
POSTS = [
    {"district": "post_two_wells", "post": True, "region": "endless_reach", "at": "w_two_wells", "settlement": "two_wells",
     "name": "The Two Wells trading yard", "kind": "trade_post", "lean": 1.0,
     "stock": [stock("clan_jerky"), stock("plains_milk"), stock("cloth_and_hide_rough"), stock("horn"), stock("tusk"), stock("quarterstaff"), stock("hunters_javelin")],
     "rare": ["storm_horn"], "buys": ["salt", "herbal_salve", "ore_iron"]},
    {"district": "post_saltmouth", "post": True, "region": "azure_expanse", "at": "w_saltmouth",
     "name": "Saltmouth quay market", "kind": "trade_post", "lean": 1.0,
     "stock": [stock("smoked_eel"), stock("frost_oysters"), stock("fish_glow"), stock("shell"), stock("sea_salt_essence", 2), stock("salt")],
     "rare": ["pearl"], "buys": ["timber_seasoned", "ore_iron", "linen_wrap"]},
    {"district": "post_quarry", "post": True, "region": "verdant_crowns", "at": "waystone_verdant_crowns",
     "name": "The quarry village store", "kind": "trade_post", "lean": 1.0,
     "stock": [stock("quarry_cheese"), stock("stone_baked_roast"), stock("ore_scrap"), stock("ore_iron"), stock("masons_mallet")],
     "rare": ["ore_fine"], "buys": ["herbal_salve", "timber_seasoned", "honey"]},
    {"district": "post_cutters", "post": True, "region": "ice_range", "at": "waystone_ice_range",
     "name": "The cutters' hamlet store", "kind": "trade_post", "lean": 1.0,
     "stock": [stock("warming_tea"), stock("ice_wine"), stock("glacier_trout"), stock("snow_sorbet", 2), stock("cloth_and_hide_oiled", 2), stock("antler")],
     "rare": ["mist_liqueur"], "buys": ["timber_green", "honey", "ore_scrap"]},
    {"district": "post_grove", "post": True, "region": "whispering_groves", "at": "waystone_whispering_groves",
     "name": "The warden village barter table", "kind": "trade_post", "lean": 1.0,
     "stock": [stock("herb"), stock("glow_moss"), stock("mushroom"), stock("honey"), stock("grove_berries"), stock("feather_fine"), stock("antidote")],
     "rare": ["radiant_tea"], "buys": ["ore_iron", "whetstone", "salt"]},
    {"district": "post_dam", "post": True, "region": "twin_mirrors", "at": "waystone_twin_mirrors",
     "name": "The dam-keepers' store", "kind": "trade_post", "lean": 1.0,
     "stock": [stock("fish_glow"), stock("feather"), stock("timber_seasoned"), stock("drying_powder"), stock("smoked_eel")],
     "rare": ["feather_storm"], "buys": ["tallow", "salt", "linen_wrap"]},
    {"district": "post_canopy", "post": True, "region": "verdant_veil", "at": "waystone_verdant_veil",
     "name": "The canopy village swap", "kind": "trade_post", "lean": 1.0,
     "stock": [stock("root_truffles", 2), stock("menders_poultice"), stock("sludge_purge"), stock("glow_moss"), stock("mushroom")],
     "rare": ["feather_storm"], "buys": ["ore_iron", "linen_wrap", "cloth_and_hide_woven"]},
    {"district": "post_warren", "post": True, "region": "frostshatter_peaks", "at": "w_warren_falls", "needs": "labyrinth.rabbit_way",
     "name": "The Warren's hatch", "kind": "trade_post", "lean": 1.0,
     "stock": [stock("deep_mushroom_pie", 3), stock("root"), stock("warming_tea"), stock("cloth_and_hide_oiled", 3)],
     "rare": ["root_truffles"], "buys": ["herbal_salve", "ring_bread", "meat", "salt", "field_bandage"]},
]

MERCHANT_RULES = {"rareSlots": 1, "rotateDays": 3, "openFrom": "dawn", "closeAt": "night", "buysAt": "Purse.ShopBuyRate (0.3); a merchant's 'buys' list pays 0.5; a fence pays FenceBuyRate (0.2) for anything not unsellable",
                  "specialistRate": 0.5, "darkDistrictsShut": True}

# ---------------------------------------------------------------------------------------------------------- the income model
KILLS = {  # a player who fights what they meet, per act 1..5
    "thrall": [40, 50, 50, 40, 20], "thrall_pack": [15, 30, 40, 40, 20], "skirler": [0, 10, 15, 15, 8], "binder": [0, 8, 14, 16, 8],
    "binder_queen": [0, 1, 2, 2, 1], "thrall_hulk.empty": [0, 2, 3, 3, 2], "thrall_hulk.claw": [0, 0, 2, 3, 2], "thrall_hulk.shield": [0, 0, 2, 3, 2],
    "thrall_warden": [0, 3, 6, 8, 4], "cultist": [20, 30, 30, 30, 15], "cult_adept": [1, 4, 6, 6, 3], "handler": [2, 4, 4, 4, 2], "raider": [0, 10, 10, 5, 0],
    "beast_rimeback": [0, 4, 6, 6, 2], "beast_stiltwing": [0, 4, 6, 6, 2], "beast_hollowhorn": [0, 4, 6, 6, 2], "beast_brinejaw": [0, 4, 6, 6, 2],
    "wl_barnacle_hulk": [2, 3, 3, 3, 1], "wl_azure_drake": [0, 2, 3, 3, 1], "wl_veil_phantom": [0, 2, 4, 4, 2], "wl_abyssal_siren": [0, 0, 1, 2, 1],
    "wl_trench_behemoth": [0, 0, 0, 1, 0],
}


def model(prices):
    total, by = 0.0, []
    for a in range(5):
        s = 0.0
        for k, per in KILLS.items():
            d = DROPS[k]
            m = d["marks"]
            s += per[a] * ((m[a] * 0.75) if m else 0)
            for r in d["rows"]:
                if r.get("fromAct", 1) > a + 1: continue
                s += per[a] * r["chance"] * (sum(r["count"]) / 2) * prices.get(r["item"], 0) * 0.3   # sold at the shop rate
        by.append(round(s)); total += s
    return round(total), by


def main():
    base = load(P("data/items/items.json"))
    have = {i["id"] for i in base["items"]}
    for i in base["items"]:
        if i["id"] in WEAPON_PRICES: i["price"] = WEAPON_PRICES[i["id"]]
    with open(P("data/items/items.json"), "w", encoding="utf-8") as f:
        json.dump(base, f, indent=1, ensure_ascii=False); f.write("\n")
    clash = [i["id"] for i in NEW_ITEMS if i["id"] in have]
    assert not clash, clash
    ids = have | {i["id"] for i in NEW_ITEMS}
    out = {"_comment": "[DRAFT - Claude] generated by tools/gen_loot.py (quests thread 12/04). Edit the tool. Items.cs loads this after items.json.",
           "schemaVersion": 1, "status": "DRAFT", "items": NEW_ITEMS}
    with open(P("data/items/loot_items.json"), "w", encoding="utf-8") as f:
        json.dump(out, f, indent=1, ensure_ascii=False); f.write("\n")
    for k, d in DROPS.items():
        for r in d["rows"]: assert r["item"] in ids, (k, r["item"])
    for r in REGION_EXTRAS.values(): assert r["item"] in ids, r
    prices = {i["id"]: i["price"] for i in base["items"]} | {i["id"]: i["price"] for i in NEW_ITEMS}
    lifetime, by_act = model(prices)
    drops = {"_comment": out["_comment"], "schemaVersion": 1, "status": "DRAFT",
             "rules": {"autoLoot": "a foe's drops go straight to the pack when it falls (no corpse search); marks only from foes with a purse",
                       "bossRolls": BOSS_ROLLS, "shardGradeByAct": SHARD_GRADE_BY_ACT, "hulkHandMeta": "hulk_hand", "captainMeta": "captain"},
             "foes": DROPS, "captains": CAPTAIN_DROPS, "regionExtras": REGION_EXTRAS, "labyrinthRewards": LAB_REWARDS,
             "model": {"lifetimeMarksFromDrops": lifetime, "byAct": by_act, "note": "a fighter who sells every drop at the shop rate; bounties ~14k-28k, trade far more"}}
    with open(P("data/economy/drop_tables.json"), "w", encoding="utf-8") as f:
        json.dump(drops, f, indent=1, ensure_ascii=False); f.write("\n")
    districts = {os.path.splitext(n)[0] for n in os.listdir(P("data/world/districts"))}
    for m in POSTS:
        for st in m["stock"]: assert st["item"] in ids, (m["district"], st["item"])
        for r in m.get("rare", []) + m.get("buys", []): assert r in ids, (m["district"], r)
    for m in MERCHANTS:
        assert m["district"] in districts, m["district"]
        for s in m["stock"]: assert s["item"] in ids, (m["district"], s["item"])
        for r in m.get("rare", []) + m.get("buys", []): assert r in ids, (m["district"], r)
    assert {m["district"] for m in MERCHANTS} == districts
    sink = sum(prices[s["item"]] for m in MERCHANTS for s in m["stock"] if m["kind"] in ("luxury", "relics", "armourer"))
    merch = {"_comment": out["_comment"], "schemaVersion": 1, "status": "DRAFT", "rules": MERCHANT_RULES, "merchants": MERCHANTS + POSTS,
             "model": {"oneOfEachLuxuryRelicArmour": sink, "note": "buying one of everything the luxury, relic and armour counters sell is the long sink toward kingly (100,000)"}}
    with open(P("data/economy/merchants.json"), "w", encoding="utf-8") as f:
        json.dump(merch, f, indent=1, ensure_ascii=False); f.write("\n")
    # pacing: a labyrinth's armour should beat the best armour a shop sells in that act, and the shop's new armour each
    # act should cost no more than about the fight income banked so far (drops + a keen hunter's bounties)
    bounty_keen_by_act = [400, 2000, 3500, 5000, 3000]   # tools/gen_bounties.py model, keen, rounded
    shop_armour = {a: max([i["guard"] for i in ARMOUR if i["act"] <= a and i["price"] < 20000] or [0]) for a in range(1, 6)}
    pacing, banked = [], 0
    for a in range(1, 6):
        banked += by_act[a - 1] + bounty_keen_by_act[a - 1]
        labs = [(lid, g) for lid, act, _, (_, _, g, _), _ in LABS if act == a]
        for lid, g in labs:
            assert g >= shop_armour[a], f"{lid}'s armour ({g}) is worse than the shop's in act {a} ({shop_armour[a]})"
        new_shop = [i for i in ARMOUR if i["act"] == a and i["price"] < 20000]
        dear = max([i["price"] for i in new_shop] or [0])
        assert dear <= banked * 1.25, f"act {a}: shop armour {dear} but only ~{banked} banked"
        pacing.append({"act": a, "fightIncomeBanked": banked, "bestShopGuard": shop_armour[a], "labyrinthArmour": {lid: g for lid, g in labs}, "dearestNewShopArmour": dear})
    drops["pacing"] = pacing
    with open(P("data/economy/drop_tables.json"), "w", encoding="utf-8") as f:
        json.dump(drops, f, indent=1, ensure_ascii=False); f.write("\n")
    for row_ in pacing: print("  pacing", row_)
    print(f"{len(NEW_ITEMS)} new items; drops: lifetime ~{lifetime} marks {by_act}; luxury+relic+armour sink {sink}")


if __name__ == "__main__":
    main()
