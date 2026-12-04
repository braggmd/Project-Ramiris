#!/usr/bin/env python3
"""[DRAFT - Claude] quests thread 12/04. Writes data/economy/smith_work.json: the smith's work with foe parts.

Oriid's card 12/03: no crafting. So foe parts are not crafted into things; the smith (Garrow) works one part into one
weapon or one body armour. Each item holds one work at a time; a new work replaces the old (the old part is lost).
A work costs its parts plus marks and opens by act. "damage" and "guard" apply now (Growth reads them); every other
effect is a named number the combat code can read with SmithWork.Value(item, effect) / SmithWork.WornValue(effect, seat).

Run: python3 tools/gen_smith_work.py   (prints what each work costs against what a run's drops give)
"""
import json, os

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "data/economy/smith_work.json")

# id, line, name, parts, marks, fromAct, effects, words the smith page shows
WORKS = [
    # ---- weapons
    ("sludge_quench", "weapon", "Sludge-quenched", {"thrall_sludge": 4, "thrall_tooth": 3}, 40, 1, {"damage": 0.03},
     "Quenched in thrall sludge. It bites a little deeper."),
    ("tendon_grip", "weapon", "Tendon-wrapped grip", {"pack_hunter_tendon": 4}, 90, 1, {"heavy_stamina": 0.10},
     "Heavy blows cost a tenth less stamina."),
    ("quill_balance", "weapon", "Quill-balanced", {"stiltwing_quill": 3}, 150, 2, {"swing": 0.06},
     "Swings 6% faster."),
    ("brine_teeth", "weapon", "Brine-toothed", {"brinejaw_tooth": 3}, 200, 2, {"wet_bonus": 0.10},
     "Hits on a Wet foe deal 10% more."),
    ("shard_edge", "weapon", "Shard-edged", {"warden_blade_shard": 3}, 300, 2, {"damage": 0.06},
     "A Warden's blade shard set along the edge: 6% more damage."),
    ("venomed", "weapon", "Venomed", {"binder_venom_sac": 2, "binder_chitin": 1}, 300, 2, {"poison_on_hit": 0.20},
     "One hit in five poisons an unwarded foe."),
    ("claw_hook", "weapon", "Hooked", {"hulk_claw_hook": 1}, 400, 3, {"posture": 0.20},
     "A Hulk's claw hook on the back: guards break a fifth sooner."),
    ("cinder_core", "weapon", "Cinder-cored", {"hulk_core": 1}, 450, 3, {"pyre_long": 0.20},
     "Pyre woven into its string burns a fifth longer."),
    ("honour_cord", "weapon", "Honour-corded", {"warden_honour_cord": 1}, 600, 3, {"finisher": 0.15},
     "A Warden's honour cord knotted at the grip: finishers hit 15% harder."),
    ("queen_stinger", "weapon", "Queen's stinger", {"binder_queen_stinger": 1}, 1200, 4, {"damage": 0.10, "poison_on_hit": 0.25},
     "The nest queen's stinger set in the pommel: 10% more damage, and one hit in four poisons."),
    # ---- body armour
    ("shell_plate", "armour", "Shell-plated", {"hulk_plate": 3}, 120, 1, {"guard": 0.04},
     "Hulk shell plates riveted over the chest: 4% more guard."),
    ("chitin_lace", "armour", "Chitin-laced", {"binder_chitin": 4}, 150, 1, {"venom_short": 0.50},
     "Binder venom wears off twice as fast."),
    ("reed_stopped", "armour", "Reed-stopped", {"skirler_reed": 2}, 150, 2, {"scream_resist": 0.50},
     "A Skirler's scream staggers you half as long."),
    ("frost_lined", "armour", "Frost-hide lined", {"rimeback_frost_hide": 2}, 250, 2, {"chill_resist": 0.40},
     "Chill builds 40% slower."),
    ("horn_boss", "armour", "Horn-bossed", {"hollowhorn_horn": 2}, 250, 2, {"guard_break_resist": 0.20},
     "Your guard takes a fifth more before it breaks."),
    ("ward_glass", "armour", "Ward-glass studded", {"adept_ward_glass": 2}, 350, 3, {"cast_guard": 0.15},
     "Casts that reach you hit 15% softer."),
    ("slab_backed", "armour", "Slab-backed", {"hulk_shield_slab": 1, "hulk_plate": 2}, 500, 3, {"guard": 0.07},
     "A Hulk's shield slab across the back: 7% more guard."),
    # ---- 12/04 Azure Expanse: the charged fauna's parts
    ("barnacle_crust", "armour", "Barnacle-crusted", {"barnacle_plate": 4}, 140, 1, {"guard": 0.03, "guard_break_resist": 0.10},
     "Barnacle-hulk plates over the shoulders: 3% more guard, and your guard holds a little longer."),
    ("coral_plated", "armour", "Coral-plated", {"reef_coral_plate": 2}, 160, 1, {"guard": 0.03, "cast_guard": 0.05},
     "A reef warden's coral. 3% more guard, casts a little softer. The fishers will know where it came from."),
    ("membrane_lined", "armour", "Membrane-lined", {"drake_membrane": 3}, 260, 2, {"shock_resist": 0.40},
     "Azure drake wing-membrane under the coat: Charge builds 40% slower."),
    ("rag_wrapped", "armour", "Rag-wrapped", {"phantom_rag": 4}, 200, 2, {"stealth": 0.15},
     "Veil phantom rags over the buckles: you move 15% quieter."),
    ("horn_tipped", "weapon", "Horn-tipped", {"drake_horn": 1, "drake_scale": 2}, 320, 2, {"damage": 0.04, "posture": 0.10},
     "An azure drake's horn set at the tip: 4% more damage, guards break a tenth sooner."),
    ("siren_clawed", "weapon", "Siren-clawed", {"siren_claw": 3}, 380, 3, {"wet_bonus": 0.15},
     "Siren claws along the back edge: hits on a Wet foe deal 15% more."),
    ("lure_set", "weapon", "Lure-set", {"siren_lure": 1}, 600, 3, {"interrupt": 0.25},
     "A siren's lure in the pommel hums against a cast: your hits break foes' casts and songs a quarter more often."),
    ("phantom_cored", "weapon", "Phantom-cored", {"phantom_core": 1}, 500, 3, {"ward_wear": 0.25},
     "A veil phantom's fixed Dawnlight in the grip: your blows wear wards down a quarter faster."),
    ("behemoth_scaled", "armour", "Behemoth-scaled", {"behemoth_scale": 3}, 1400, 4, {"guard": 0.09},
     "Three of the trench behemoth's scales across the chest: 9% more guard."),
    ("trench_lantern", "weapon", "Trench-lantern", {"behemoth_lure": 1}, 1500, 4, {"reveal": 8},
     "A behemoth lure bound to the blade: hidden foes within 8 m show in its light."),
]

# what the effects mean, for the validator and the vault note
EFFECTS = {
    "damage": "weapon damage x(1+v) (applied: Growth.StatDamageMult)",
    "guard": "body armour guard +v (applied: Growth.GuardOf, under the guard cap)",
    "heavy_stamina": "heavy blow stamina cost x(1-v) [combat hook]",
    "swing": "swing time x(1-v) [combat hook]",
    "wet_bonus": "damage x(1+v) on a Wet foe [combat hook]",
    "poison_on_hit": "chance a hit poisons an unwarded foe [combat hook]",
    "posture": "posture damage x(1+v) [combat hook]",
    "pyre_long": "Pyre burn time x(1+v) when woven into this weapon's string [combat hook]",
    "finisher": "finisher damage x(1+v) [combat hook]",
    "venom_short": "venom on you lasts x(1-v) [combat hook]",
    "scream_resist": "Skirler scream stagger x(1-v) [combat hook]",
    "chill_resist": "Chill build-up x(1-v) [combat hook]",
    "guard_break_resist": "guard (block) meter x(1+v) [combat hook]",
    "cast_guard": "cast damage taken x(1-v) [combat hook]",
    "shock_resist": "Charged (Volt) build-up on you x(1-v) [combat hook]",
    "stealth": "the noise you make x(1-v) [AI hook: hearing]",
    "interrupt": "chance your hits break a foe's cast or song x(1+v) [combat hook]",
    "ward_wear": "ward wear from your blows x(1+v) [combat hook]",
    "reveal": "hidden foes within v metres show [combat hook]",
}


def main():
    loot = json.load(open(os.path.join(ROOT, "data/items/loot_items.json")))
    ids = {x["id"]: x for x in loot["items"]}
    base = json.load(open(os.path.join(ROOT, "data/items/items.json")))
    ids.update({x["id"]: x for x in base["items"]})
    out = {"_comment": "[DRAFT - Claude] generated by tools/gen_smith_work.py (quests thread 12/04). Edit the list there, not here.",
           "schemaVersion": 1, "status": "DRAFT", "effects": EFFECTS, "works": []}
    for wid, line, name, parts, marks, act, eff, text in WORKS:
        for p in parts: assert p in ids, f"{wid}: unknown part {p}"
        for e in eff: assert e in EFFECTS, f"{wid}: unknown effect {e}"
        worth = sum(ids[p].get("price", 0) * n for p, n in parts.items())
        out["works"].append({"id": wid, "line": line, "name": name, "parts": parts, "marks": marks, "fromAct": act,
                             "effects": eff, "text": text, "partsWorth": worth})
        print(f"  {wid:14s} {line:6s} act {act}  {marks:5d} marks + parts worth {worth:5d}  {eff}")
    with open(OUT, "w", encoding="utf-8") as f: json.dump(out, f, indent=2); f.write("\n")
    print("wrote", os.path.relpath(OUT, ROOT), len(WORKS), "works")


if __name__ == "__main__":
    main()
