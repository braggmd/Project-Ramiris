using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.Field;
using Remiris.Shared;

namespace Remiris.Story;

/// <summary>
/// How the full fight kit is taught (Oriid's card 12/16: keep the whole kit, teach it slower). Nothing is locked: every
/// move works from the first fight. What is staged is the TEACHING: a prompt card only shows once the story has reached
/// its stage, cards keep a gap between them, and the MOVES page lists what has been taught, what is new and what
/// comes later. Staging runs only inside a campaign (New Game or a chapter jump); test rooms and the blockout show
/// every card as before. Stage names are player text [DRAFT - Claude].
/// </summary>
public static class KitTeaching
{
    /// <summary>Off = every card shows as soon as its trigger fires (the old behaviour).</summary>
    public static bool Staged = !OS.GetCmdlineUserArgs().Contains("--teach-all");   // dev switch: every card at once, the old way
    /// <summary>Tests run the staging without a campaign.</summary>
    public static bool ForceOn;
    public static bool On => Staged && (ForceOn || Campaign.Instance != null);

    public const int Stages = 4;
    public static readonly string[] StageNames = { "", "First blade", "Reading a blow", "The power and the break", "Perilous blows and weaves" };
    /// <summary>When a later stage opens, in the player's words (the "comes later" lines on the MOVES page).</summary>
    public static readonly string[] StageWhen = { "", "", "after your first street fight", "once the power wakes", "after your first trial" };

    /// <summary>The stage each card waits for. A card not listed waits for nothing here (its own trigger already
    /// needs a second power, a partner or a place).</summary>
    public static readonly Dictionary<string, int> CardStage = new()
    {
        ["tp_string"] = 1, ["tp_dodge"] = 1, ["tp_block"] = 1, ["tp_lock"] = 1,
        ["tp_parry"] = 2, ["tp_amber"] = 2, ["tp_charge"] = 2, ["tp_grip"] = 2,
        ["pp_cast"] = 3, ["tp_break"] = 3, ["tp_finish"] = 3, ["tp_reel"] = 3, ["pp_crush"] = 3, ["tp_crimson"] = 3,
        ["pp_spread"] = 3, ["pp_wet"] = 3, ["pp_burning"] = 3, ["pp_count"] = 3, ["pp_smoke"] = 3, ["tp_wall"] = 3,
        ["tp_peril_thrust"] = 4, ["tp_peril_sweep"] = 4, ["tp_peril_grab"] = 4, ["pp_weave"] = 4, ["tp_parry_cast"] = 4,
        ["pp_ward"] = 4, ["pp_blade_ward"] = 4, ["tp_switch"] = 4,
        ["cast_build"] = 3,
    };

    /// <summary>A card that builds on another waits for it (lock after the first swing, the finish after the break).</summary>
    public static readonly Dictionary<string, string> After = new()
    {
        ["tp_lock"] = "tp_string", ["tp_finish"] = "tp_break", ["tp_reel"] = "tp_break", ["pp_crush"] = "tp_finish",
        ["tp_peril_thrust"] = "tp_crimson", ["tp_peril_sweep"] = "tp_crimson", ["tp_peril_grab"] = "tp_crimson",
    };

    /// <summary>The card that teaches each MOVES row, and so the row's stage. Rows not listed (weapon families, other
    /// powers' weaves, Tandem arts) follow their own gate.</summary>
    public static readonly Dictionary<string, string> RowCard = new()
    {
        ["ml_swing"] = "tp_string", ["ml_dodge"] = "tp_dodge", ["ml_block"] = "tp_block", ["ml_lock"] = "tp_lock",
        ["ml_parry"] = "tp_parry", ["ml_charge"] = "tp_charge", ["ml_grip"] = "tp_grip", ["ml_str_two_hand"] = "tp_grip", ["ml_tell_amber"] = "tp_amber",
        ["ml_bar"] = "tp_break", ["ml_bar_drain"] = "tp_reel", ["ml_reel"] = "tp_finish", ["ml_finisher"] = "tp_finish", ["ml_crush"] = "pp_crush",
        ["ml_tell_crimson"] = "tp_crimson", ["ml_peril_thrust"] = "tp_peril_thrust", ["ml_peril_sweep"] = "tp_peril_sweep", ["ml_peril_grab"] = "tp_peril_grab",
        ["ml_parry_cast"] = "tp_parry_cast", ["ml_weave_pyre"] = "pp_weave", ["ml_weave_finisher"] = "pp_weave",
        ["ml_weave_hoarfrost"] = "hp_weave", ["ml_weave_volt"] = "vp_weave", ["ml_weave_aqua"] = "ap_weave", ["ml_weave_thrum"] = "tp_weave",
        ["ml_weave_draw"] = "dp_weave", ["ml_weave_dawnlight"] = "lp_weave", ["ml_second_load"] = "vp_load", ["ml_second_weld"] = "tp_weld", ["ml_second_shroud"] = "lp_shroud",
        ["ml_str_slash"] = "tp_string", ["ml_str_pierce"] = "tp_string", ["ml_str_jab"] = "tp_string", ["ml_str_blunt"] = "tp_string", ["ml_str_unarmed"] = "tp_string",
    };

    /// <summary>Tests pin the stage (0 = read it from the story).</summary>
    public static int StageOverride;

    /// <summary>The teaching stage the story has reached: 1 from the first grown fight, 2 once the first street fight
    /// (the teen job) is over, won or not, 3 from the Awakening, 4 after the first trial or once most of stage 3 has been seen.</summary>
    public static int Stage
    {
        get
        {
            if (StageOverride > 0) return StageOverride;
            if (!On) return Stages;
            bool awake = StoryFlags.Has("campaign.awakened");
            if (awake && (Labyrinths.ClearedCount >= 1 || SeenIn(3) >= Constants.KitStageSeenToAdvance)) return 4;
            if (awake) return 3;
            if (StoryFlags.Has("ch1.teen_fight.won")) return 2;
            return 1;
        }
    }

    public static int StageOf(string card) => CardStage.TryGetValue(card ?? "", out var s) ? s : 0;
    public static int RowStage(string row) => RowCard.TryGetValue(row ?? "", out var c) ? StageOf(c) : 0;
    public static int SeenIn(int stage) => CardStage.Count(kv => kv.Value == stage && CombatPrompts.Seen(kv.Key));
    /// <summary>The cards of one stage, for the tests and the pacing meter.</summary>
    public static IEnumerable<string> CardsIn(int stage) => CardStage.Where(kv => kv.Value == stage).Select(kv => kv.Key);

    /// <summary>Play seconds (the prompt watcher of seat 0 counts them; a paused game does not).</summary>
    public static double Clock;
    static double _last = -1e9;
    static readonly HashSet<string> _held = new();
    /// <summary>Different cards kept back at least once (tests and the pacing meter).</summary>
    public static int Held => _held.Count;
    public static string LastHeld = "";

    /// <summary>May this card show now? No while its stage is ahead of the story, the card it builds on has not been
    /// seen, or another card showed within KitCardGapSeconds. A card kept back is not marked seen: it shows the next
    /// time its moment comes.</summary>
    public static bool Allow(string id)
    {
        if (!On) return true;
        bool ok = StageOf(id) <= Stage
            && (!After.TryGetValue(id, out var first) || CombatPrompts.Seen(first))
            && Clock - _last >= Constants.KitCardGapSeconds;
        if (!ok) { _held.Add(id); LastHeld = id; }
        return ok;
    }

    public static void Shown(string id) { if (On) _last = Clock; }
    public static void ResetPace() { _last = -1e9; _held.Clear(); LastHeld = ""; }

    /// <summary>A stage that opened since the last look: its one-line notice, once per save ("" = nothing new).</summary>
    public static string StageNotice()
    {
        if (!On) return "";
        int s = Stage;
        if (s < 2 || StoryFlags.Has("kit.stage.told." + s) || Clock - _last < Constants.KitCardGapSeconds) return "";
        for (int i = 2; i <= s; i++) StoryFlags.Set("kit.stage.told." + i);
        _last = Clock;
        return $"New in your MOVES page: {StageNames[s]}.";
    }

    /// <summary>A row's state on the MOVES page.</summary>
    public enum RowState { Taught, New, Later }
    public static RowState StateOf(string row)
    {
        if (RowStage(row) > Stage) return RowState.Later;
        return RowCard.TryGetValue(row ?? "", out var c) && !CombatPrompts.Seen(c) && On ? RowState.New : RowState.Taught;
    }
}
