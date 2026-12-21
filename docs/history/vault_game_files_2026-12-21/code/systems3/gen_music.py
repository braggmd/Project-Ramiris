"""Adaptive music and mix data (DRAFT, systems thread 12/02): data/audio/music.json from Audio and music v1
(vault Claude/systems/Audio_and_music_v1_OPTION.md; Oriid 15:10/15:11 ET 12/02: warm retro orchestra + sparse ambience,
adaptive, energetic combat layer, MGS2 as the baseline). Usage: python3 gen_music.py REPO_ROOT [REPO_ROOT ...]"""
import json, os, sys

BOSSES = ["archon_cassius", "army_wade", "celestial", "hunt_almoner", "hunt_azure_drake", "hunt_chandler", "hunt_mender", "hunt_reader",
          "hunt_shepherd", "hunt_thunderhoof", "keeper_bellwright", "keeper_cinder_warden", "keeper_drowned_mercy", "keeper_kings_shadow",
          "keeper_last_listener", "keeper_linesman", "keeper_rime_bride"] + [f"trial_{p}" for p in ["aqua", "dawnlight", "draw", "hoarfrost", "pyre", "thrum", "volt"]]
POWERS = ["pyre", "hoarfrost", "volt", "aqua", "thrum", "draw", "dawnlight"]
ENDINGS = {"ascension": ("lucendra_whole", "choir + full orchestra, the theme whole for the first time since the Prologue"),
           "saiyas_ascension": ("lucendra_whole_aqua", "the theme whole, carried by Saiya's motif"),
           "the_watch": ("lucendra_watch", "a single horn over low strings; unresolved"),
           "the_parting": ("lucendra_parting", "harp and woodwind, the tune slowly thinning to one line"),
           "redemption": ("lucendra_redemption", "the broken Act 4 theme mended bar by bar"),
           "iron_seal": ("lucendra_iron", "snare and brass, the theme in a hard march"),
           "damnation": ("celestial_tone", "no tune: the Celestial's high cold tone, then silence")}

def boss_row(b):
    if b.startswith("trial_"):
        p = b[6:]; return {"stinger": f"sting_trial_{p}", "motif": f"motif_{p}", "step": 6, "layer": "choir_" + p}
    if b.startswith("keeper_"):
        return {"stinger": f"sting_{b}", "motif": "keeper_" + b[7:], "step": 6, "layer": "choir"}
    if b == "celestial":
        return {"stinger": "sting_celestial", "motif": "celestial_tone", "step": 6, "layer": "celestial_tone", "note": "no tune, a high cold tone (doc)"}
    if b == "archon_cassius":
        return {"stinger": "sting_cassius", "motif": "cult_choir", "step": 6, "layer": "cult_choir"}
    if b == "army_wade":
        return {"stinger": "sting_wade", "motif": "wade", "step": 6, "layer": "war_drums"}
    return {"stinger": "sting_hunt", "motif": "hunt_horns", "step": 5, "layer": "hunt_horns"}

DATA = {
    "schemaVersion": 1, "status": "DRAFT",
    "source": "Claude/systems/Audio_and_music_v1_OPTION.md; [Oriid Direct - 15:10 - 12/02/2026] sound, [Oriid Direct - 15:11 - 12/02/2026] MGS2 baseline",
    "beatSeconds": 0.5, "beatsPerBar": 4,
    "steps": [
        {"n": 0, "id": "silence", "stems": [], "mood": "calm", "note": "the silence rule: ambience only"},
        {"n": 1, "id": "ambience", "stems": ["drone", "bells", "line"], "mood": "calm"},
        {"n": 2, "id": "town", "stems": ["drone", "orchestra_soft", "line"], "mood": "calm"},
        {"n": 3, "id": "tense", "stems": ["drone", "strings_thin", "pulse"], "mood": "caution"},
        {"n": 4, "id": "chase", "stems": ["strings_thin", "pulse", "percussion"], "mood": "caution", "tempo": 1.1},
        {"n": 5, "id": "combat", "stems": ["combat_drums", "strings_drive", "brass", "percussion"], "mood": "combat", "tempo": 1.2},
        {"n": 6, "id": "big_fight", "stems": ["combat_drums", "strings_drive", "brass", "percussion", "choir", "motif"], "mood": "combat", "tempo": 1.2},
    ],
    "moves": {"riseNow": True, "jumpToCombatOnFightStart": True, "holdBarsBeforeDrop": 2, "dropOneStepEveryBars": 4,
              "aftermathSeconds": 8, "afterFightFloor": 2, "sceneTakesOver": True},
    "reads": {"awareFoeNearMeters": 25, "hitsWindowSeconds": 4, "fastSpeed": 7.0, "overloadClose": 0.8,
              "tense": ["sneaking", "a search", "night", "a warrant", "Cult signs", "a foe suspicious"],
              "chase": ["seen", "warrant 3+", "a foe hunting you within 25 m"],
              "combat": ["a fight", "hits given or taken in the last 4 s"],
              "big": ["a boss", "a priest", "a King's Trial", "a heavy combo", "overload close"]},
    "silence": {"calmPlaySeconds": 150, "restSeconds": 180, "labyrinthSilentUntil": "trial_or_boss", "afterDeathSeconds": 4,
                "storyCut": ["lamp_flicker"], "note": "about half of exploring has no music"},
    "themes": {"city": "lucendra", "districts": {d: f"lucendra_{d}" for d in ["civic_heart", "crown_terraces", "dustveil", "east_farms", "inkward", "lumen_ring", "old_castle_town", "parkside", "veinworks", "outskirts"]},
               "regions": {r: f"region_{r}" for r in ["east_farms", "verdant_crowns", "ice_range", "whispering_groves", "twin_mirrors", "endless_reach", "verdant_veil", "azure_expanse", "frostshatter_peaks", "rotting_edge", "kings_tomb"]},
               "labyrinths": {p: f"motif_{p}" for p in POWERS}, "act4City": "lucendra_broken", "moon": "celestial_tone",
               "companions": {c: f"motif_{c}" for c in ["saiya", "rhen", "kaelin", "lirael", "wade"]},
               "factionColour": {"guard": "snare_whistle", "noble_houses": "plucked_keys", "syndicates": "muted_trumpet", "clans": "skin_drums_voices",
                                 "rabbit_folk": "reed_flute", "cult": "sour_choir_backward_bells"}},
    "stingers": {"spotted": "sting_spotted", "ward_break": "sting_ward_break", "perfect_parry": "sting_parry", "priest_withdraws": "sting_priest_withdraws",
                 "labyrinth_door": "sting_labyrinth_door", "level_up": "sting_level", "death_outside": "sting_calcify",
                 **{f"first_cast_{p}": f"motif_{p}" for p in POWERS}, "quantize": "beat", "maxOnePerBars": 1},
    "bosses": {b: boss_row(b) for b in BOSSES},
    "endings": {k: {"cue": v[0], "how": v[1], "stinger": "sting_end_" + k} for k, v in ENDINGS.items()},
    "buses": [
        {"name": "Music", "defaultDb": -6}, {"name": "Ambience", "defaultDb": -8}, {"name": "Effects", "defaultDb": 0},
        {"name": "Voice", "defaultDb": 0}, {"name": "Interface", "defaultDb": -12}],
    "mixPriority": [
        {"class": "tell", "bus": "Effects", "ducks": {"Music": -8, "Ambience": -8, "Voice": -3}},
        {"class": "danger", "bus": "Effects", "ducks": {"Music": -6, "Ambience": -6}},
        {"class": "line", "bus": "Voice", "ducks": {"Music": -6, "Ambience": -4, "Effects": -3}},
        {"class": "hits", "bus": "Effects", "ducks": {"Music": -2, "Ambience": -3}},
        {"class": "music", "bus": "Music", "ducks": {"Ambience": -2}},
        {"class": "ambience", "bus": "Ambience", "ducks": {}}],
    "duckFloorDb": -14,
    "weather": {"clear": {"lowpassHz": 20000, "ambienceDb": 0}, "rain": {"lowpassHz": 9000, "ambienceDb": 2}, "fog": {"lowpassHz": 7000, "ambienceDb": -2, "reverbWet": 0.25},
                "storm": {"lowpassHz": 5000, "ambienceDb": 4}},
    "streetBand": {"stepAsideMeters": 18, "musicDb": -18},
    "coop": "one music track, set by the player in the bigger fight (the higher step); tells and danger per player at full level",
}

for out in sys.argv[1:]:
    p = os.path.join(out, "data/audio/music.json")
    os.makedirs(os.path.dirname(p), exist_ok=True)
    json.dump(DATA, open(p, "w"), indent=1, ensure_ascii=False)
    open(p, "a").write("\n")
print("music.json:", len(DATA["bosses"]), "bosses,", len(DATA["endings"]), "endings")
