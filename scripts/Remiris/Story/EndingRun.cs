using System.Collections.Generic;
using System.Linq;
using Remiris.Core;

namespace Remiris.Story;

/// <summary>v9 (continuity pass 12/03): what happens after an ending is chosen. It names the cycle ending
/// (ending_places.json "cycle": ws.ending keeps best/good/temp/iron_seal/damnation/redemption, ws.ending.cycle names one of
/// the nine), fires the Unmaking with its cause, picks Ramiris's shape, and lists the files that play in order, from the
/// place's own talk through the cutscene and the Epilogue (story thread's Endings_read_through_v1). Each listed talk is
/// still gated by its own file-level need when it plays.</summary>
public static class EndingRun
{
    public const string CycleKey = "ending.cycle", ShapeKey = "ramiris.shape", CauseKey = "ending.unmaking.cause";
    public static readonly string[] Nine =
        { "ascension", "saiyas_ascension", "the_watch", "the_parting", "redemption", "iron_seal", "damnation", "the_unmaking", "the_final_king" };
    public static readonly string[] Companions = { "saiya", "rhen", "kaelin", "lirael" };

    public static string Cycle => WorldState.Get(CycleKey);

    /// <summary>Name the cycle ending from what the place set. Call once, right after EndingPlaces.Act commits.</summary>
    public static string Commit()
    {
        string ws = WorldState.Get("ending");
        string vessel = WorldState.Get("seal.vessel");
        string cycle = ws switch
        {
            "best" when Remiris.Systems.Virtues.SevenSeen() => "the_final_king",
            "best" when StoryFlags.Has("ending.ascender=saiya") => "saiyas_ascension",
            "best" => "ascension",
            "good" or "temp" => vessel is "" or "player" ? "the_watch" : "the_parting",
            "iron_seal" => "iron_seal",
            "damnation" => "damnation",
            "redemption" => "redemption",
            "unmaking" => "the_unmaking",
            "final_king" => "the_final_king",
            _ => "",
        };
        if (cycle == "the_final_king") WorldState.Set("ending", "final_king");
        if (cycle.Length > 0) { WorldState.Set(CycleKey, cycle); StoryFlags.Set("ending.cycle." + cycle); }
        if (ws == "best") RamirisShape();
        return cycle;
    }

    /// <summary>Saiya climbs instead of the player (ending_places.json companionVersion). The caller has the stair answer.</summary>
    public static string SaiyaClimbs()
    {
        if (EndingPlaces.Chosen.Length > 0) return null;
        if (!(StoryFlags.Has("companion.saiya.oath") && StoryFlags.Has("saiya.mastered"))) return null;
        WorldState.Set("ending", "best");
        StoryFlags.Set("ending.ascender.saiya"); StoryFlags.Set("ending.ascender=saiya");
        StoryFlags.Set("ending.chosen");
        return Commit();
    }

    /// <summary>Which of the three Unmaking triggers holds now, or "" (ending_places.json "unmaking.fires").</summary>
    public static string UnmakingCause(bool noPlaceAnswered = false)
    {
        var districts = StoryFlags.All.Where(f => f.StartsWith("ws.district.") && f.Contains(".state=")).ToList();
        if (districts.Count > 0 && districts.All(f => f.EndsWith("=lost"))) return "city";
        int alive = WorldState.GetInt("seal_break.priests_alive", -1);
        if (alive < 0) alive = Campaign.PriestCount - Campaign.PriestsDown();
        if (alive >= 4 && WorldState.GetInt(Remiris.Systems.DistrictPrice.OvertimeLostKey) > 0) return "seal";
        if (noPlaceAnswered) return "window";
        return "";
    }

    /// <summary>The Celestial stops playing. Sets the run's ending and the cause the next run's wake will name.</summary>
    public static void Unmaking(string cause)
    {
        WorldState.Set("ending", "unmaking");
        WorldState.Set(CycleKey, "the_unmaking");
        StoryFlags.Set("ending.cycle.the_unmaking");
        StoryFlags.Set("ending.chosen");
        WorldState.Set(CauseKey, cause is "city" or "seal" ? cause : "window");
    }

    /// <summary>Ramiris takes the shape of the one the player loves ([Oriid Direct - 16:43 - 12/02/2026]).</summary>
    public static string RamirisShape()
    {
        string shape = "default";
        foreach (var id in new[] { "saiya", "kaelin", "lirael" }) if (StoryFlags.Has("romance." + id)) shape = id;
        // a female player romancing Rhen or Wade: Ramiris takes the player's own shape (story thread, 12/03); unset counts as male
        if (shape == "default" && WorldState.Get("player.body") == "female" && (StoryFlags.Has("romance.rhen") || StoryFlags.Has("romance.wade"))) shape = "player";
        WorldState.Set(ShapeKey, shape);
        return shape;
    }

    /// <summary>12/31: what the ones left standing at the window saw, which was one blink (a5c_*_after, written long ago and never played).
    /// Whoever lent Ramiris a shape says something else, and so does everybody when the shape was the player's own. When Saiya climbed
    /// there is only what she left behind.</summary>
    public static List<string> Blinked(bool saiyaClimbed)
    {
        if (saiyaClimbed) return new() { "a5c_saiya_ascend_after" };
        string shape = WorldState.Get(ShapeKey, "default");
        return Companions.Where(id => Campaign.Along(id) && !StoryFlags.Has($"companion.{id}.dead")).Select(id => shape == id ? $"a5c_{id}_after_self" : shape == "player" ? $"a5c_{id}_after_you" : $"a5c_{id}_after").ToList();
    }

    /// <summary>The files that play after the commit, in order (talk ids, and cutscene ids starting cs_). Talks whose
    /// file-level need fails are skipped when played. Empty for an unknown cycle.</summary>
    public static List<string> Sequence(string cycle)
    {
        string vessel = WorldState.Get("seal.vessel");
        var s = new List<string>();
        void Epilogue(string opening, string evening, params string[] after)
        {
            s.Add(opening); s.Add("ep_afterlight_unlit");
            s.Add("ep_crown_council"); s.Add("ec_crown_redemption");
            s.Add("ep_wade_home"); s.Add("ec_wade_home_romance");
            s.Add(evening);
            foreach (var c in Companions) s.Add($"ec_evening_{c}_romance");
            s.Add("ec_evening_kaelin_romance_glass");
            s.AddRange(after);
            s.AddRange(Slides(cycle));
            LastImage();
        }
        void LastImage() { s.Add("mb_rebuild"); s.Add("mb_last_image_ended"); s.Add("mb_last_image_sealed"); }
        switch (cycle)
        {
            case "ascension":
                s.AddRange(new[] { "a5_echo_ready", "a5_ramiris_" + WorldState.Get(ShapeKey, "default"), "a5_stair_climb", "cs_end_ascension" });
                s.AddRange(Blinked(StoryFlags.Has("ending.ascender=saiya")));   // 12/31: back in the window room, before the way down
                s.Add("ep_stair_descent");
                Epilogue("ep_afterlight", "ep_evening", "ep_charter", "ep_nomad");
                break;
            case "saiyas_ascension":
                s.AddRange(new[] { "a5_echo_ready", "a5_ramiris_" + WorldState.Get(ShapeKey, "default"), "a5_stair_saiya", "cs_end_saiya" });
                s.AddRange(Blinked(true));
                Epilogue("ep_afterlight", "ep_evening", "ep_saiya_visit");
                break;
            case "the_watch":
                s.AddRange(new[] { "a5_vessel_player", "cs_end_watch" });
                Epilogue("ep_afterlight", "ep_evening", "ep_vessel_player", "ep_vessel_dusk_player");
                break;
            case "the_parting":
                s.AddRange(new[] { "a5_vessel_" + vessel, "cs_end_parting" });
                Epilogue("ep_afterlight", "ep_evening", "ep_vessel_" + vessel, "ep_vessel_dusk_companion");
                break;
            case "redemption":
                s.AddRange(new[] { "a5_black_seam", "cs_end_redemption", "ep_afterlight_late", "ep_crown_council", "ec_crown_redemption" });
                s.AddRange(Slides(cycle));
                LastImage();
                break;
            case "iron_seal":
                s.AddRange(new[] { "a5_iron_ring", "cs_end_iron", "ep_afterlight_cold", "ep_crown_council", "ep_evening_iron" });
                s.AddRange(Slides(cycle));
                LastImage();
                break;
            case "damnation":
                s.AddRange(new[] { "a5_tether_line", "cs_end_damnation" });
                s.AddRange(Slides(cycle));
                break;
            case "the_unmaking":
                s.AddRange(new[] { "a5_unmaking", "cs_end_unmaking" });
                s.AddRange(Slides(cycle));
                break;
            case "the_final_king":
                s.AddRange(new[] { "a5_final_king", "a5_echo_ready", "a5_ramiris_" + WorldState.Get(ShapeKey, "default"), "cs_end_final_king" });
                Epilogue("ep_afterlight", "ep_evening", "ep_final_king");
                break;
        }
        return s;
    }

    public const string SlidesFile = "res://data/endings/epilogue_slides.json";
    static Dictionary<string, List<string>> _order;
    static Dictionary<string, List<string>> _groups;

    /// <summary>The ending slides (story thread, Endings_slides_v1): for each of the ending's slide groups in order, the
    /// FIRST slide whose file-level need holds now, or nothing for that group. Read once from epilogue_slides.json.</summary>
    public static List<string> Slides(string cycle)
    {
        var s = new List<string>();
        if (_order == null) LoadSlides();
        if (_order == null || !_order.TryGetValue(cycle ?? "", out var groups)) return s;
        foreach (var g in groups)
            if (_groups.TryGetValue(g, out var ids) && ids.FirstOrDefault(Dialogue.Playable) is { } id) s.Add(id);
        return s;
    }

    static void LoadSlides()
    {
        _order = new(); _groups = new();
        if (!Godot.FileAccess.FileExists(SlidesFile)) return;
        var v = Godot.Json.ParseString(Godot.FileAccess.GetFileAsString(SlidesFile));
        if (v.VariantType != Godot.Variant.Type.Dictionary) return;
        var d = v.AsGodotDictionary();
        static Dictionary<string, List<string>> Lists(Godot.Variant x)
        {
            var r = new Dictionary<string, List<string>>();
            if (x.VariantType != Godot.Variant.Type.Dictionary) return r;
            foreach (var kv in x.AsGodotDictionary())
                r[kv.Key.AsString()] = kv.Value.AsGodotArray().Select(a => a.AsString()).ToList();
            return r;
        }
        if (d.ContainsKey("order")) _order = Lists(d["order"]);
        if (d.ContainsKey("groups")) _groups = Lists(d["groups"]);
    }

    /// <summary>Credits roll after every ending but the Unmaking, which goes straight to the next wake.</summary>
    public static bool Credits(string cycle) => cycle != "the_unmaking";
    /// <summary>New Game+ follows every ending but the Final King.</summary>
    public static bool Rebirths(string cycle) => cycle != "the_final_king";

    /// <summary>The next run's wake: ng_wake, then the Unmaking's cause card when the last run ended in it.</summary>
    public static List<string> Wake() => new() { "ng_wake", "ec_unmaking_why_window", "ec_unmaking_why_city", "ec_unmaking_why_seal" };
}
