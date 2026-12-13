#!/usr/bin/env python3
"""[DRAFT - Claude] systems lane 12/10: writes data/world/ambient_lines.json, the table that tells Systems/AmbientLines
when each short written line plays. Covers the files nothing played before (story read-through 12/10): companion barks
(bk_), walking pair banter (bt_), law barks (lb_) and the street lines after main beats (lh_, mh_, fh_).

Row fields:
  talk   the dialogue file id (data/dialogue/<talk>.json)
  kind   bark | banter | law | street
  on     what starts it:
           deed      key good | evil      a virtue deed (Virtues.Acted)
           track     key lantern | iron   a companion's trust track rose (CompanionRules.TrackChanged)
           hurt                           the player is low on health with no fight near
           arrive    key <place>          the player reaches a place, district or region (see "at" words below)
           weather   key <kind>           the weather turns (Storm, Blizzard ...)
           echo                           an Echo vision starts
           road                           a road event ends won or helped
           spotted   key <foe word>       a foe whose kind holds the word starts a fight
           spared                         a foe or person is spared (a Spared deed)
           pulledup                       a companion pulls the player up (the defeat rule)
           stone                          a body near the player turns to stone
           relic     key <relic kind>     a relic of that kind is picked up
           talk      key <talk id>        that talk just ended
           law       key <role>_<state>   the law moment (pool: every lb_<role>_<state>_N file)
           street                         any time the player is where "at" says and the file's need holds
           walk      key <pair>           both companions in the party, walking with no fight (in order)
           wait      key wait | sleep     the player waited (Wait page) or slept (Systems/PassTime.Passed; round 6, 12/13)
  who    the companion who speaks (barks, banter), or the law role, or "" (a passer-by)
  at     where it may play: "" anywhere, "city" any Lucendra district, "wild" outside the city, "settlement" a farm or
         village place, or a district, region or map place id
  gap    seconds before the same row may play again; 0 = once ever (marked scene.<talk>)
  order  banter only: exchanges unlock in this order
Run from the repo root: python3 tools/gen_ambient_lines.py
"""
import json
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DIALOGUE = os.path.join(ROOT, "data", "dialogue")
OUT = os.path.join(ROOT, "data", "world", "ambient_lines.json")

COMPANIONS = ["saiya", "rhen", "kaelin", "lirael", "wade"]
BARK_GAP = 600      # PROTOTYPE [GUESS]: a repeatable companion bark waits ten minutes before it can come back
LAW_GAP = 20        # PROTOTYPE [GUESS]: one law pool line every 20 s at most

# companion barks: bk_<who>_<what> -> (on, key, at, gap)
BARK = {
    "evil": ("deed", "evil", "", BARK_GAP),
    "good": ("deed", "good", "", BARK_GAP),
    "lantern": ("track", "lantern", "", BARK_GAP),
    "iron": ("track", "iron", "", BARK_GAP),
    "hurt": ("hurt", "", "", BARK_GAP),
    "waited": ("wait", "wait", "", BARK_GAP),   # dialogue round 6 (12/13): after a wait; alts follow the hour
    "slept": ("wait", "sleep", "", BARK_GAP),   # after a night's sleep
    # Kaelin
    "inkward": ("arrive", "inkward", "inkward", BARK_GAP),
    "ironroot": ("arrive", "w_lab_thrum", "w_lab_thrum", 0),
    "shard": ("relic", "whisper_shard", "", BARK_GAP),
    "tomb": ("arrive", "kings_tomb", "kings_tomb", 0),
    # Lirael
    "aqua": ("arrive", "w_lab_aqua", "w_lab_aqua", 0),
    "burned": ("arrive", "settlement", "settlement", BARK_GAP),
    "city": ("arrive", "city", "city", 0),
    "stone": ("stone", "", "", BARK_GAP),
    "wound": ("arrive", "gr_blight", "gr_blight", BARK_GAP),
    # Rhen
    "echo": ("echo", "", "", BARK_GAP),
    "edge": ("arrive", "frostshatter_peaks", "frostshatter_peaks", 0),
    "laugh": ("spotted", "skirler", "", BARK_GAP),
    "road": ("road", "", "", BARK_GAP),
    "storm": ("weather", "Storm", "", BARK_GAP),
    # Saiya
    "cult_lamp": ("arrive", "cult_camp", "cult_camp", BARK_GAP),
    "monastery": ("arrive", "whispering_groves", "whispering_groves", 0),
    # Wade (gesture cards: he never speaks)
    "katrina": ("talk", "katrina", "", BARK_GAP),
    "names": ("arrive", "citadel_spine", "citadel_spine", 0),
    "spare": ("spared", "", "", BARK_GAP),
    "symbol": ("arrive", "cult_camp", "cult_camp", BARK_GAP),
    "wound": ("pulledup", "", "", BARK_GAP),
}
# Saiya's "road" line is her trade opener, not Rhen's wind: same trigger, both fine. Lirael's "burned" needs a burned
# settlement (extra need below); Wade's "wound" is the pull-up, Lirael's "wound" the Verdant blight.
BARK_OVERRIDE = {("wade", "wound"): ("pulledup", "", "", BARK_GAP), ("lirael", "wound"): ("arrive", "gr_blight", "gr_blight", BARK_GAP)}
EXTRA_NEED = {"bk_lirael_burned": ["ws.settle.last=burned"]}
# banter that waits on a moment (dialogue round 6, 12/13): the writ, the hour, Remember
BANTER_NEED = {"bt_saiya_rhen_1": ["flame.writ.taken"], "bt_lirael_saiya_1": ["time:night"], "bt_kaelin_wade_1": ["remember.unlocked"]}

# street lines: where each one may play (from its own comment), and a trigger when it is not "any time there"
STREET_AT = {
    # lh: late-game street lines
    "lh_after_accounts": "city", "lh_after_seal": "city", "lh_before_door": "city", "lh_clock_bell": "civic_heart",
    "lh_hunts_board": "city", "lh_ka_archive": "inkward", "lh_ka_clock": "city", "lh_ka_draw_door": "w_lab_draw",
    "lh_ka_first_walk": "wild", "lh_ka_lost_district": "city", "lh_ka_split_moon": "", "lh_ka_tavern": "city",
    "lh_ka_tomb": "kings_tomb", "lh_ka_trials": "", "lh_late_key": "city", "lh_li_burned": "settlement",
    "lh_li_city": "city", "lh_li_first_walk": "wild", "lh_li_infected": "gr_blight", "lh_li_peaks": "frostshatter_peaks",
    "lh_li_sludge": "wild", "lh_li_tense": "city", "lh_li_tomb": "kings_tomb", "lh_li_trials": "",
    "lh_li_wound": "verdant_veil", "lh_lockdown_any": "city", "lh_overtime_ready": "veinworks", "lh_tense_any": "city",
    "lh_tomb_road": "kings_tomb",
    "lh_lost_citadel_spine": "city", "lh_lost_crown_terraces": "city", "lh_lost_dustveil": "city", "lh_lost_inkward": "city",
    "lh_lost_lumen_ring": "city", "lh_lost_veinworks": "city", "lh_lost_warrenrow": "city",
    # mh: mid-game street lines
    "mh_archive_after": "inkward", "mh_board_raid_burned": "", "mh_board_raid_safe": "", "mh_board_raid_watched": "",
    "mh_caravan_widow": "crown_terraces", "mh_cells_open": "city", "mh_crane_line": "veinworks", "mh_handler_after": "dustveil",
    "mh_kaelin_market": "whispering_groves", "mh_lirael_veil": "verdant_veil", "mh_old_castle_town": "old_castle",
    "mh_peaks_road": "frostshatter_peaks", "mh_rh_aqua_door": "w_lab_aqua", "mh_rh_board": "", "mh_rh_burned": "settlement",
    "mh_rh_city": "city", "mh_rh_first_ride": "wild", "mh_rh_herd": "er_scattered_herd", "mh_rh_saiya": "",
    "mh_rh_tavern": "city", "mh_rh_thrum_door": "w_lab_thrum", "mh_rh_volt_door": "w_lab_volt", "mh_rh_watched": "settlement",
    "mh_rh_white_wall": "frostshatter_peaks", "mh_spine_after": "citadel_spine", "mh_trophy_stall": "city",
    "mh_wade_rumour": "city", "mh_warrenrow_quiet": "warrenrow", "mh_warrenrow_shut": "warrenrow",
    # fh: first-hours street lines (fh_board_*, fh_saiya_* belong to their quests)
    "fh_city_gates_open": "city", "fh_city_lamps": "city", "fh_cutters_welcome": "ice_range", "fh_road_west": "wild",
    "fh_sy_aqua_door": "w_lab_aqua", "fh_sy_azure": "azure_expanse", "fh_sy_board": "", "fh_sy_cap": "",
    "fh_sy_gate_out": "wild", "fh_sy_lead_marked": "", "fh_sy_market": "", "fh_sy_reach": "endless_reach",
    "fh_sy_rumour": "city", "fh_sy_thrum_door": "w_lab_thrum", "fh_sy_volt_door": "w_lab_volt", "fh_sy_watched": "settlement",
    "fh_tavern_first": "city",
}
# street lines that wait for a moment, not just a place
STREET_ON = {
    "lh_ka_shard_road": ("relic", "whisper_shard"),
    "mh_rh_storm": ("weather", "Storm"),
    "fh_sy_first_statue": ("talk", "a2_open_map_warden"),
    "fh_sy_road": ("road", ""),
}
STREET_NEED = {
    "lh_ka_clock": ["time:night"], "lh_ka_split_moon": ["time:night"], "lh_before_door": ["time:dusk|time:night"],
}
# dialogue round 9 (12/13): echoes (ec_) play as street lines where the deed is remembered; each file's own need picks the
# run that did it. Embodiment moments (emb_) answer the "embody" moment: the first of each power once, and each
# companion's first look while they travel with you.
ECHO_AT = {
    "ec_awakening_kept": "city", "ec_awakening_told": "city", "ec_choke3_gate_early": "citadel_spine",
    "ec_handler_broken": "dustveil", "ec_handler_sister_taken": "dustveil", "ec_handler_talked_down": "dustveil",
    "ec_house_tasted_brin": "city", "ec_house_tasted_pell": "city", "ec_house_tasted_rook": "city", "ec_house_tasted_tovik": "city",
    "ec_hunt_kessel_escaped": "city", "ec_hunt_saur_family": "city", "ec_hunt_varn_orphan": "city",
    "ec_job_bell_rung": "lumen_ring", "ec_job_played_tag": "lumen_ring", "ec_job_tam_raced": "lumen_ring",
    "ec_origin_escaped_counted": "warrenrow", "ec_origin_escaped_marked": "warrenrow", "ec_origin_family": "city", "ec_origin_orphan": "warrenrow",
    "ec_rf_hooded_child": "frostshatter_peaks", "ec_rhen_herd_credit": "endless_reach", "ec_rhen_herd_shared": "endless_reach",
    "ec_rhen_herd_taken": "endless_reach",
    "ec_road1_iron": "wild", "ec_road1_lantern": "wild", "ec_road2_iron": "wild", "ec_road2_lantern": "wild",
    "ec_road3_iron": "wild", "ec_road3_lantern": "wild",
    "ec_romance_kaelin_camp": "wild", "ec_romance_lirael_camp": "wild", "ec_romance_rhen_camp": "wild",
    "ec_romance_saiya_camp": "wild", "ec_romance_wade_camp": "wild",
    "ec_varn_mercy_left": "city", "ec_varn_mercy_public": "city", "ec_winter_crowd_shield": "city",
    "ec_word_dropped": "lumen_ring", "ec_word_kept": "lumen_ring", "ec_word_sold": "lumen_ring",
}
for _p in ("kessel", "ondrak", "ruhl", "saur", "varn"):
    for _k in ("dark", "iron", "lantern"):
        ECHO_AT[f"ec_witness_{_p}_{_k}"] = "city"
for _p in ("almoner", "chandler", "mender", "reader", "shepherd"):
    for _k in ("iron", "lantern"):
        ECHO_AT[f"ec_hunt_{_p}_{_k}"] = "city"
# overheard chatter (amb_<place>_<when>_<n>): a street line where it is set; dawn/day/dusk/night wait for that time,
# the weather ones answer the weather turning there, act4 waits for the late game.
AMB_AT = {
    "canopy_village": "verdant_veil", "citadel_spine": "citadel_spine", "city": "city", "civic_heart": "civic_heart",
    "coast_road": "azure_expanse", "crown_terraces": "crown_terraces", "cutters_hamlet": "ice_range",
    "deep_warren_village": "w_warren_falls", "dustveil": "dustveil", "east_farms": "east_farms", "grove_road": "gr_road",
    "herds_highway": "endless_reach", "inkward": "inkward", "lumen_ring": "lumen_ring", "old_castle_town": "old_castle",
    "outskirts_city": "wild", "outskirts": "east_farms", "parkside": "parkside", "quarry_village": "verdant_crowns",
    "reefborn_village": "w_saltmouth", "road_crowns": "verdant_crowns", "veil_floor": "verdant_veil", "veinworks": "veinworks",
    "warden_village": "whispering_groves", "warrenrow": "warrenrow", "windborne_camp": "w_riders_camp",
}
AMB_WEATHER = {"rain": "Rain", "fog": "Fog", "blizzard": "Blizzard", "thunderstep": "Storm"}
EMBODY_FIRST = ("aqua", "dawnlight", "draw", "hoarfrost", "thrum", "volt")
EMBODY_COMPANION = ("kaelin", "lirael", "rhen", "saiya", "wade")

# the quests play these
QUEST_OWNED = {"fh_board_first_paid", "fh_board_intro", "fh_saiya_book", "fh_saiya_join"}
# the moon prison's room lines are the moon level's (MoonKit), not street lines
MOON = re.compile(r"^mh_(gate_|h[123]_)")


def load(path):
    with open(path, encoding="utf-8") as f:
        text = f.read()
    return json.loads(re.sub(r"^\s*//.*$", "", text, flags=re.M))


def main():
    ids = sorted(f[:-5] for f in os.listdir(DIALOGUE) if f.endswith(".json"))
    rows = []
    for t in ids:
        if t.startswith("bk_"):
            who, what = t[3:].split("_", 1)
            on, key, at, gap = BARK_OVERRIDE.get((who, what), BARK.get(what, (None,) * 4))
            if on is None:
                sys.exit(f"gen_ambient_lines: no trigger for {t}")
            rows.append(dict(talk=t, kind="bark", on=on, key=key, who=who, at=at, gap=gap, order=0, need=EXTRA_NEED.get(t, [])))
        elif t.startswith("bt_"):
            m = re.match(r"bt_([a-z]+)_([a-z]+)_(\d+)$", t)
            rows.append(dict(talk=t, kind="banter", on="walk", key=f"{m.group(1)}+{m.group(2)}", who=f"{m.group(1)}+{m.group(2)}",
                             at="", gap=0, order=int(m.group(3)), need=BANTER_NEED.get(t, [])))
        elif t.startswith("lb_"):
            m = re.match(r"lb_(.+)_(\d+)$", t)
            pool = m.group(1)
            role = next(r for r in ("fire_brigade", "house_retainer", "kings_guard", "townsfolk", "syndicate", "sergeant", "officer",
                                    "witness", "hunter", "guard") if pool.startswith(r + "_"))
            rows.append(dict(talk=t, kind="law", on="law", key=pool, who=role, at="", gap=LAW_GAP, order=0, need=[]))
        elif t[:3] in ("lh_", "mh_", "fh_"):
            if t in QUEST_OWNED or MOON.match(t):
                continue
            on, key = STREET_ON.get(t, ("street", ""))
            if t not in STREET_AT and t not in STREET_ON:
                sys.exit(f"gen_ambient_lines: no place for {t}")
            rows.append(dict(talk=t, kind="street", on=on, key=key, who="", at=STREET_AT.get(t, ""), gap=0, order=0,
                             need=STREET_NEED.get(t, [])))
    for t in sorted(ECHO_AT):
        if t in ids:
            rows.append(dict(talk=t, kind="street", on="street", key="", who="", at=ECHO_AT[t], gap=0, order=0, need=[]))
    for t in ids:
        m = re.match(r"amb_(.+)_([a-z0-9]+)_(\d+)$", t)
        if not m:
            continue
        place, when = m.group(1), m.group(2)
        if place not in AMB_AT:
            sys.exit(f"gen_ambient_lines: no place for {t}")
        on, key, need = "street", "", []
        if when in ("dawn", "day", "dusk", "night"):
            need = [f"time:{when}"]
        elif when in AMB_WEATHER:
            on, key = "weather", AMB_WEATHER[when]
        elif when == "act4":
            need = ["ws.act>=4"]
        rows.append(dict(talk=t, kind="street", on=on, key=key, who="", at=AMB_AT[place], gap=0, order=0, need=need))
    for pw in EMBODY_FIRST:
        if f"emb_first_{pw}" in ids:
            rows.append(dict(talk=f"emb_first_{pw}", kind="street", on="embody", key=pw, who="", at="", gap=0, order=0, need=[]))
    for c in EMBODY_COMPANION:
        if f"emb_comp_{c}" in ids:
            rows.append(dict(talk=f"emb_comp_{c}", kind="bark", on="embody", key="", who=c, at="", gap=0, order=0, need=[]))
    out = {
        "_comment": "[DRAFT - Claude] systems lane 12/10: when each short line plays (Systems/AmbientLines). Made by tools/gen_ambient_lines.py; edit the script, not this file.",
        "schemaVersion": 1,
        "rules": {
            "lineSeconds": 3.2, "streetGapSeconds": 75, "barkGapSeconds": 40, "walkSeconds": 25, "walkGapSeconds": 180,
            "hurtShare": 0.3, "speakerReach": 18,
        },
        "settlements": ["w_hollin_farm", "w_two_wells", "w_millbrook", "w_redfield", "w_kettle_ford", "w_ashby_cross", "w_saltmouth",
                        "vv_band_village", "w_warren_falls"],
        "cultCamps": ["w_camp_ash_hounds", "w_camp_grey_choir", "w_camp_tallow_men", "w_camp_redcaps"],
        "lines": rows,
    }
    with open(OUT, "w", encoding="utf-8") as f:
        json.dump(out, f, indent=1, ensure_ascii=False)
        f.write("\n")
    kinds = {}
    for r in rows:
        kinds[r["kind"]] = kinds.get(r["kind"], 0) + 1
    print(f"wrote {OUT}: {len(rows)} lines {kinds}")


if __name__ == "__main__":
    main()
