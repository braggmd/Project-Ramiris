#!/usr/bin/env python3
"""Writes data/progression/fruit_tree.json: Oriid's skill tree (soul at the core, branches Physical, Magical, Intelligence),
the fruit perks a Soul Level's fruit buys. Design C (Oriid card 12/05), plan job 8 (12/09). Every name, number and line of
text here is [DRAFT - Claude]. A perk opens when its line reaches the level given (skill lines: the skill's level 1-10;
power lines: the best level among that power's skills; Intelligence lines: the Intelligence stat).
Kinds (all summed, each read in one place): weapon_damage, guard, max_health (seat 1), power_damage, power_cost, pool,
refill, stealth, price, skill_xp."""
import json, os

SKILL_AT = [2, 5, 8]
INT_AT = [12, 16, 22]

def line(id, name, kind, src, perks, at):
    return {"id": id, "name": name, "kind": kind, "source": src,
            "perks": [{"id": f"{id}.{p[0]}", "name": p[1], "effect": p[2], "value": p[3], "text": p[4], "at": a}
                      for p, a in zip(perks, at)]}

PHYSICAL = [
    line("loose_grip", "Loose Grip", "skill", "loose_grip", [
        ("easy_swing", "Easy Swing", "weapon_damage", 0.04, "Weapons hit 4% harder."),
        ("running_cuts", "Running Cuts", "weapon_damage", 0.05, "Weapons hit 5% harder."),
        ("loose_fury", "Loose Fury", "weapon_damage", 0.06, "Weapons hit 6% harder.")], SKILL_AT),
    line("tight_grip", "Tight Grip", "skill", "tight_grip", [
        ("firm_hold", "Firm Hold", "guard", 0.03, "Take 3% less damage."),
        ("set_feet", "Set Feet", "max_health", 10, "10 more health."),
        ("iron_grip", "Iron Grip", "weapon_damage", 0.06, "Weapons hit 6% harder.")], SKILL_AT),
    line("dual_wield", "Dual Wield", "skill", "dual_wield", [
        ("two_edges", "Two Edges", "weapon_damage", 0.04, "Weapons hit 4% harder."),
        ("crossed_blades", "Crossed Blades", "guard", 0.03, "Take 3% less damage."),
        ("whirl", "Whirl", "weapon_damage", 0.06, "Weapons hit 6% harder.")], SKILL_AT),
    line("guard_parry", "Guard and Parry", "skill", "guard_parry", [
        ("steady_arm", "Steady Arm", "guard", 0.04, "Take 4% less damage."),
        ("thick_skin", "Thick Skin", "max_health", 15, "15 more health."),
        ("wall", "Wall", "guard", 0.05, "Take 5% less damage.")], SKILL_AT),
]
POW = lambda pol, name, perks: line(name.lower(), name, "power", pol, perks, SKILL_AT)
MAGICAL = [
    POW("Thermal", "Pyre", [("kindle", "Kindle", "power_damage", 0.04, "Powers hit 4% harder."),
                            ("banked_coals", "Banked Coals", "power_cost", 0.05, "Powers cost 5% less Ramiri."),
                            ("wildfire", "Wildfire", "power_damage", 0.06, "Powers hit 6% harder.")]),
    POW("Kinetic", "Hoarfrost", [("cold_bite", "Cold Bite", "power_damage", 0.04, "Powers hit 4% harder."),
                                 ("still_air", "Still Air", "power_cost", 0.05, "Powers cost 5% less Ramiri."),
                                 ("deep_winter", "Deep Winter", "pool", 0.06, "A 6% deeper Ramiri pool.")]),
    POW("Electrostatic", "Volt", [("static", "Static", "power_damage", 0.04, "Powers hit 4% harder."),
                                  ("quick_charge", "Quick Charge", "refill", 0.10, "Ramiri refills 10% faster."),
                                  ("storm_heart", "Storm Heart", "power_damage", 0.06, "Powers hit 6% harder.")]),
    POW("Luminous", "Dawnlight", [("warm_glow", "Warm Glow", "refill", 0.10, "Ramiri refills 10% faster."),
                                  ("gentle_hand", "Gentle Hand", "power_cost", 0.05, "Powers cost 5% less Ramiri."),
                                  ("dawns_store", "Dawn's Store", "pool", 0.06, "A 6% deeper Ramiri pool.")]),
    POW("Gravitational", "Draw", [("heavy_pull", "Heavy Pull", "power_damage", 0.04, "Powers hit 4% harder."),
                                  ("low_orbit", "Low Orbit", "power_cost", 0.05, "Powers cost 5% less Ramiri."),
                                  ("grave_weight", "Grave Weight", "power_damage", 0.06, "Powers hit 6% harder.")]),
    POW("Resonant", "Thrum", [("hum", "Hum", "power_damage", 0.04, "Powers hit 4% harder."),
                              ("echo", "Echo", "refill", 0.10, "Ramiri refills 10% faster."),
                              ("resonant_core", "Resonant Core", "pool", 0.06, "A 6% deeper Ramiri pool.")]),
    POW("Aqua", "Aqua", [("spray", "Spray", "power_damage", 0.04, "Powers hit 4% harder."),
                         ("spring_fed", "Spring Fed", "refill", 0.10, "Ramiri refills 10% faster."),
                         ("deep_well", "Deep Well", "pool", 0.06, "A 6% deeper Ramiri pool.")]),
]
INTELLIGENCE = [
    line("stealth", "Stealth", "stat", "Intelligence", [
        ("soft_step", "Soft Step", "stealth", 0.08, "Watchers notice you 8% slower."),
        ("shadow_sense", "Shadow Sense", "stealth", 0.10, "Watchers notice you 10% slower."),
        ("ghost", "Ghost", "stealth", 0.12, "Watchers notice you 12% slower.")], INT_AT),
    line("speech", "Speech", "stat", "Intelligence", [
        ("fair_word", "Fair Word", "price", 0.03, "Prices 3% lower."),
        ("haggle", "Haggle", "price", 0.04, "Prices 4% lower."),
        ("silver_tongue", "Silver Tongue", "price", 0.05, "Prices 5% lower.")], INT_AT),
    line("study", "Study", "stat", "Intelligence", [
        ("quick_study", "Quick Study", "skill_xp", 0.05, "Skills learn 5% faster."),
        ("margin_notes", "Margin Notes", "skill_xp", 0.07, "Skills learn 7% faster."),
        ("scholar", "Scholar", "skill_xp", 0.10, "Skills learn 10% faster.")], INT_AT),
]

out = {
    "_comment": "Generated by tools/gen_fruit_tree.py. [DRAFT - Claude] names, numbers and text (plan job 8, 12/09). Oriid's tree: soul at the core, three branches; each Soul Level gives one fruit.",
    "schemaVersion": 1, "status": "DRAFT",
    "caps": {"guard": 0.5, "stealth": 0.3, "price": 0.25, "power_cost": 0.3},
    "branches": [{"id": "Physical", "lines": PHYSICAL}, {"id": "Magical", "lines": MAGICAL}, {"id": "Intelligence", "lines": INTELLIGENCE}],
}
root = os.path.join(os.path.dirname(__file__), "..")
with open(os.path.join(root, "data/progression/fruit_tree.json"), "w") as f:
    json.dump(out, f, indent=1, ensure_ascii=False); f.write("\n")
print("perks:", sum(len(l["perks"]) for b in out["branches"] for l in b["lines"]))
