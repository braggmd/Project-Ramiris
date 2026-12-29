#!/usr/bin/env python3
"""Writes data/progression/fruit_tree.json: Oriid's skill tree (soul at the core, branches Physical, Magical, Intelligence),
the fruit perks a Soul Level's fruit buys. Design C (Oriid card 12/05). Rebuilt 12/29: no perk is a plain bonus any more.
Every perk is a new rule, a trade, or both (Oriid's 12/29 direction: firm rules a clever player can break, strong mixes stay in).
All names, numbers and text are [DRAFT - Claude]. A perk opens when its line reaches the level given (skill lines: the
skill's level 1-10; power lines: the best level among that power's skills; Intelligence lines: the Intelligence stat).

A perk is: id, name, text, mods, pairs, rule.
  rule   True = Systems/Builds.cs holds its code under the perk's id (numbers in Shared/Constants.cs, PERKS block)
  mods   plain shifts, summed by kind over the taken perks; a minus is the price paid (read by FruitTree.Bonus)
  pairs  perks it works well with (shown on the tree)
"""
import json, os

SKILL_AT = [2, 5, 8]
INT_AT = [12, 16, 22]


def line(id, name, kind, src, perks, at):
    out = []
    for (pid, pname, text, rule, mods, pairs), a in zip(perks, at):
        out.append({"id": f"{id}.{pid}", "name": pname, "text": text, "rule": rule, "mods": mods, "pairs": pairs, "at": a})
    return {"id": id, "name": name, "kind": kind, "source": src, "perks": out}


PHYSICAL = [
    line("loose_grip", "Loose Grip", "skill", "loose_grip", [
        ("open_hand", "Open Hand", "Weaving a power into the last hit of a weapon string costs no Ramiri.", True, {}, ["draw.gather_in", "thrum.loud_soul"]),
        ("red_thread", "Red Thread", "Each kill makes your weapons hit 12% harder, with no limit. Taking a hit, or 20 seconds without a kill, cuts the thread.", True, {}, ["stealth.vanish", "pyre.kindling"]),
        ("glass_edge", "Glass Edge", "One-handed weapons hit 60% harder. You can no longer hold a block; you can still parry.", True, {}, ["guard_parry.returned_blow", "loose_grip.red_thread"]),
    ], SKILL_AT),
    line("tight_grip", "Tight Grip", "skill", "tight_grip", [
        ("overcommit", "Overcommit", "While you wind up a two-handed heavy, blows do half damage and can't move you.", True, {}, ["tight_grip.aftershock", "dawnlight.martyrs_lamp"]),
        ("quarry_frame", "Quarry Frame", "Your body grows much heavier, with 50 more health. Ramiri refills 20% slower.", False, {"body_heavier": 0.5, "max_health": 50, "refill": -0.2}, ["draw.borne_up", "tight_grip.overcommit"]),
        ("aftershock", "Aftershock", "A fully charged two-handed heavy that lands shakes the ground: every other foe within 5 metres takes half the blow and is rattled.", True, {}, ["thrum.standing_wave", "draw.gather_in"]),
    ], SKILL_AT),
    line("dual_wield", "Dual Wield", "skill", "dual_wield", [
        ("echo_blade", "Echo Blade", "With two weapons, every third blow you land strikes twice.", True, {}, ["dual_wield.twin_marks", "loose_grip.red_thread"]),
        ("blood_tempo", "Blood Tempo", "With two weapons, every blow you land gives back 3 health, but you take 25% more damage.", True, {}, ["aqua.overflow", "pyre.fever"]),
        ("twin_marks", "Twin Marks", "With two weapons, a sync strike leaves its mark on the foe, ready to be struck again.", True, {}, ["volt.live_wire", "aqua.one_water"]),
    ], SKILL_AT),
    line("guard_parry", "Guard and Parry", "skill", "guard_parry", [
        ("returned_blow", "Returned Blow", "A parry throws the blow back: the foe takes three times what it meant for you.", True, {}, ["loose_grip.glass_edge", "guard_parry.mirror_guard"]),
        ("mirror_guard", "Mirror Guard", "A parry gives back 20 Ramiri. A plain block now drains 8, and with none left it stops nothing.", True, {}, ["volt.overclock", "guard_parry.returned_blow"]),
        ("stand_fast", "Stand Fast", "Once a fight, a blow that would kill you leaves you at 1 health, and your next weapon hit lands five times as hard.", True, {}, ["dawnlight.martyrs_lamp", "tight_grip.aftershock"]),
    ], SKILL_AT),
]
POW = lambda pol, name, perks: line(name.lower(), name, "power", pol, perks, SKILL_AT)
MAGICAL = [
    POW("Thermal", "Pyre", [
        ("kindling", "Kindling", "A foe that dies burning bursts, hurting every foe within 4 metres and setting them alight. Bursts can chain.", True, {}, ["pyre.white_heat", "draw.gather_in"]),
        ("fever", "Fever", "Pyre costs no Ramiri. It burns your health instead, and never your last.", True, {}, ["dawnlight.martyrs_lamp", "dual_wield.blood_tempo"]),
        ("white_heat", "White Heat", "Every weapon hit sets the foe alight. Hoarfrost and Aqua cost double.", True, {}, ["pyre.kindling", "dual_wield.twin_marks"]),
    ]),
    POW("Kinetic", "Hoarfrost", [
        ("cold_trail", "Cold Trail", "Your dodge leaves a sheet of frost behind that chills foes who cross it.", True, {}, ["hoarfrost.glass_winter", "aqua.one_water"]),
        ("still_heart", "Still Heart", "Stand still for a second: foes are half as quick to notice you, and your next cast hits twice as hard.", True, {}, ["thrum.third_note", "stealth.slip_frame"]),
        ("glass_winter", "Glass Winter", "Weapons do double damage to chilled and frozen foes. Pyre costs double.", True, {}, ["hoarfrost.cold_trail", "pyre.fever"]),
    ]),
    POW("Electrostatic", "Volt", [
        ("live_wire", "Live Wire", "Dodging close past a foe leaves it charged.", True, {}, ["volt.storm_conductor", "dual_wield.twin_marks"]),
        ("overclock", "Overclock", "Ramiri refills three times as fast, but you hold half as much.", False, {"refill": 2.0, "pool": -0.5}, ["guard_parry.mirror_guard", "aqua.overflow"]),
        ("storm_conductor", "Conductor", "Striking a charged foe sets off every charged foe within 12 metres.", True, {}, ["volt.live_wire", "aqua.one_water"]),
    ]),
    POW("Luminous", "Dawnlight", [
        ("white_out", "White Out", "Where a Dawnlight cast lands, foes within 4 metres are dazzled, and no one can see you for 2 seconds.", True, {}, ["dawnlight.no_shadow", "stealth.first_blood"]),
        ("martyrs_lamp", "Martyr's Lamp", "The nearer you are to death, the harder your powers hit, up to two and a half times. Healing does half as much for you.", True, {}, ["pyre.fever", "guard_parry.stand_fast"]),
        ("no_shadow", "No Shadow", "A dazzled or revealed foe has no front: every weapon hit on it counts as a stab in the back.", True, {}, ["dawnlight.white_out", "dual_wield.echo_blade"]),
    ]),
    POW("Gravitational", "Draw", [
        ("gather_in", "Gather In", "The last hit of a weapon string drags every foe within 7 metres to you, in Draw's grip. A Hulk is gripped but won't budge.", True, {}, ["draw.shared_weight", "tight_grip.aftershock"]),
        ("borne_up", "Borne Up", "Ramiri carries your weight: a heavy body loses only half as much speed. Ramiri refills 25% slower.", False, {"athletics": 0.5, "refill": -0.25}, ["tight_grip.quarry_frame", "volt.overclock"]),
        ("shared_weight", "Shared Weight", "Hurting one foe in Draw's grip hurts every foe in Draw's grip, for half as much.", True, {}, ["draw.gather_in", "loose_grip.red_thread"]),
    ]),
    POW("Resonant", "Thrum", [
        ("third_note", "Third Note", "Cast three different powers one after another: the third is free and hits twice as hard.", True, {}, ["hoarfrost.still_heart", "study.polymath"]),
        ("loud_soul", "Loud Soul", "Your powers hit 40% harder, and every cast can be heard from 25 metres away.", True, {"power_damage": 0.4}, ["thrum.third_note", "dawnlight.martyrs_lamp"]),
        ("standing_wave", "Standing Wave", "When a foe's guard breaks, every rattled foe within 10 metres breaks with it.", True, {}, ["tight_grip.aftershock", "guard_parry.returned_blow"]),
    ]),
    POW("Aqua", "Aqua", [
        ("overflow", "Overflow", "Healing past full health fills your Ramiri instead, two for one.", True, {}, ["dual_wield.blood_tempo", "volt.overclock"]),
        ("rain_child", "Rain Child", "While you're soaked, by rain, water or your own Aqua, powers cost half and your steps make no sound. While you're dry, powers cost 25% more.", True, {}, ["stealth.first_blood", "aqua.one_water"]),
        ("one_water", "One Water", "Soaked foes near each other share their marks: charge, chill, dazzle or rattle one and you've marked them all.", True, {}, ["volt.storm_conductor", "hoarfrost.glass_winter"]),
    ]),
]
INTELLIGENCE = [
    line("stealth", "Stealth", "stat", "Intelligence", [
        ("first_blood", "First Blood", "A weapon hit on a foe that hasn't noticed you lands four times as hard.", True, {}, ["stealth.vanish", "aqua.rain_child"]),
        ("slip_frame", "Slip Frame", "Your body grows lighter and foes are 30% slower to notice you. You have 15% less health.", False, {"body_lighter": 0.5, "stealth": 0.3, "health_mult": -0.15}, ["stealth.first_blood", "hoarfrost.still_heart"]),
        ("vanish", "Vanish", "Kill a foe that hasn't noticed you and no one can see you for 4 seconds.", True, {}, ["stealth.first_blood", "loose_grip.red_thread"]),
    ], INT_AT),
    line("speech", "Speech", "stat", "Intelligence", [
        ("hard_bargain", "Hard Bargain", "Everything costs you 20% less, and traders pay you 30% less for what you sell.", False, {"price": 0.2, "sell": -0.3}, ["speech.captains_voice", "study.both_ends"]),
        ("dread_name", "Dread Name", "Finish a foe with the last hit of a string or a heavy, and Cultists nearby lose their nerve and run. Thralls and Wardens don't.", True, {}, ["draw.gather_in", "loose_grip.red_thread"]),
        ("captains_voice", "Captain's Voice", "Companions hit twice as hard. Your own weapons and powers hit 25% softer.", False, {"companion_damage": 1.0, "weapon_damage": -0.25, "power_damage": -0.25}, ["thrum.standing_wave", "hoarfrost.cold_trail"]),
    ], INT_AT),
    line("study", "Study", "stat", "Intelligence", [
        ("know_thy_foe", "Know Thy Foe", "Every foe you kill teaches you its kind: your weapons hit that kind 1% harder for good, up to 50%.", True, {}, ["pyre.kindling", "study.polymath"]),
        ("both_ends", "Both Ends", "Your skills grow twice as fast. You have 25% less health.", False, {"skill_xp": 1.0, "health_mult": -0.25}, ["study.polymath", "tight_grip.quarry_frame"]),
        ("polymath", "Polymath", "Your weapons and powers hit 5% harder for every line of the tree that holds one of your fruits.", True, {}, ["thrum.third_note", "study.both_ends"]),
    ], INT_AT),
]

out = {
    "_comment": "Generated by tools/gen_fruit_tree.py. [DRAFT - Claude] names, numbers and text (perks rebuilt as build choices, 12/29). Oriid's tree: soul at the core, three branches; each Soul Level gives one fruit.",
    "schemaVersion": 2, "status": "DRAFT",
    "caps": {"guard": 0.5, "stealth": 0.3, "price": 0.25, "athletics": 1.0},
    "branches": [{"id": "Physical", "lines": PHYSICAL}, {"id": "Magical", "lines": MAGICAL}, {"id": "Intelligence", "lines": INTELLIGENCE}],
}
root = os.path.join(os.path.dirname(__file__), "..")
with open(os.path.join(root, "data/progression/fruit_tree.json"), "w") as f:
    json.dump(out, f, indent=1, ensure_ascii=False); f.write("\n")
print("perks:", sum(len(l["perks"]) for b in out["branches"] for l in b["lines"]))
