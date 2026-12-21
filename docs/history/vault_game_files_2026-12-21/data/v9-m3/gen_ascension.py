import json, sys, os
OUT = sys.argv[1]
P = ["pyre","hoarfrost","volt","aqua","thrum","dawnlight","draw"]
d = {
 "schemaVersion": 1, "status": "DRAFT",
 "source": "Claude/systems/Ascension_and_Awakening_v1_OPTION.md; Oriid 16:15, 16:23, 15:50 12/02/2026; total power = Field Grammar (Oriid 12/02)",
 "fieldGrammar": {
   "flagPrefix": "campaign.grammar.", "fragments": 10, "pctPerFragment": 10,
   "sources": [{"flag": "campaign.grammar.%d" % i, "at": "labyrinth.%s.trial" % p, "note": "end of the King's Trial"} for i, p in enumerate(P)] + [
     {"flag": "campaign.grammar.7", "at": "old_castle_archive", "note": "Veiled Flame vault; Reader calling or story key"},
     {"flag": "campaign.grammar.8", "at": "labyrinth.draw", "note": "Draw labyrinth, Rabbit Folk mountains"},
     {"flag": "campaign.grammar.9", "at": "first_kings_tomb", "note": "before Dawnlight's Keeper"}],
   "perStep": {"powerDamagePct": 3, "embodimentLengthPct": 5},
   "marks": [{"pct": 30, "gain": "ward_reading"}, {"pct": 60, "gain": "twin_cast_window", "fromSeconds": 0.35, "toSeconds": 0.5},
             {"pct": 90, "gain": "seam_sight"}, {"pct": 100, "gain": "seed_complete"}]},
 "awakening": {
   "first": {"scene": "sc_1_06", "flag": "campaign.awakening.first", "grants": ["channel", "embodiment_meter", "grammar_ring_hud"]},
   "full": {"place": "stair_of_seven.top_step", "flag": "campaign.awakening.full", "byFlag": "campaign.awakening.by",
            "seeds": {"kingsTrials": ["labyrinth.%s.trial" % p for p in P], "ownSteps": ["labyrinth.%s.own_step" % p for p in P],
                      "fieldGrammarPct": 100, "virtues": "PENDING Oriid card (seventh pair answered: pride/humility is the First King's; seven meters open). Until then the seven own steps stand for the seven virtues"},
            "sceneSeconds": 20, "missingSeedHint": "echo_first_king"}},
 "ultraEmbodiment": {
   "tier": 2, "allSevenEmbodiments": True, "timer": None, "healthMult": 1.5, "damageMultVsGround": 2.0,
   "flight": {"cruise": 22, "boost": 40}, "dash": {"metres": 12, "seconds": 0.18, "gap": 0.6, "chain": 3, "rest": 1.5},
   "lockOnMetres": 80,
   "stepThroughTime": {"window": {"easier": 0.25, "normal": 0.15, "harsh": 0.10}, "freezeSeconds": 3, "limbDamageMult": 2.0},
   "undo": {"perPhase": 1, "rewindSeconds": 2, "hold": 0.5},
   "ultimates": {"needMeter": False, "cooldownEach": 6},
   "powersGivenUp": "after the fight, in the ending scene (any two, Dawnlight included)"},
 "redForm": {"route": "damnation", "undo": 0, "stepThroughTimeFreezeSeconds": 2, "ultimatesUnlockedByDistrict": True, "districts": 6},
 "timeStop": {"frozenPeopleInvulnerable": True, "perch": {"healPctPerSecond": 10, "maxPctPerPerch": 40, "uses": 1},
              "noStandingHeartWantedChange": True, "autosavePerTier": True,
              "retry": {"hintAfter": 2, "assistAfter": 4, "assist": {"stepWindowPlus": 0.05, "celestialSlowPct": 20}},
              "stalemate": {"lockAtPct": 15, "playerLockAtPct": 15, "seconds": 8}, "coopGuest": "frozen_spectator"},
 "routes": {
   "best_player": {"place": "stair_of_seven", "heartBandNot": ["evil", "absolute_evil"], "needs": "awakening.full seeds", "tiers": [1, 2, 3], "remiris": True},
   "best_saiya": {"place": "stair_of_seven", "heartBandNot": ["evil", "absolute_evil"], "needs": ["companion.saiya.oath", "labyrinth.dawnlight.own_step"], "tiers": [1], "offscreen": [2, 3], "remiris": True},
   "good_temp": {"place": "seal_stone", "heartBandNot": ["evil", "absolute_evil"], "tiers": [1]},
   "iron_seal": {"place": "iron_ring", "heartBand": ["evil", "absolute_evil"], "tiers": [1]},
   "damnation": {"place": "lamp_line", "heartBand": ["evil", "absolute_evil"], "tiers": [1, 2, 3], "form": "red", "remiris": False},
   "redemption": {"place": "black_seam", "heartBand": ["evil", "absolute_evil"], "tiers": [1]}}
}
p = os.path.join(OUT, "data/story/ascension.json"); os.makedirs(os.path.dirname(p), exist_ok=True)
json.dump(d, open(p, "w"), indent=2); print("wrote", p)
