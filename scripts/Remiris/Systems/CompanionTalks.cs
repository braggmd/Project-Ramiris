using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.Core;
using Remiris.Story;

namespace Remiris.Systems;

/// <summary>[DRAFT - Claude] quests thread 12/04, companion quest pass: plays the companion talks nothing played before
/// (data/companions/talk_rules.json, tools/gen_companion_talks.py). Camp talks by bond tier, the personal quests' opener,
/// place scene and close, the romance track (spark, commit, one night that cuts to black), and the 20 trust-gated pair
/// conversations on the road. The queued reactions and farewells (<see cref="CompanionRules.AtRest"/>) go first at a rest.
///   rest  a "rest.*" flag is set (a bed, a camp, a shelter); one talk per rest, highest priority first
///   walk  both in the party, <see cref="WalkSeconds"/> on the road with no fight; one per <see cref="WalkGapSeconds"/>
///   at    a player reaches the rule's map place or district (<see cref="PlaceWatch"/> sets ws.place)
///   after a fight is won (or a talk ends) with that id
/// The game plays a talk through <see cref="Play"/> (glue: the level's Talk.Start); until then talks wait in <see cref="Pending"/>.</summary>
public static class CompanionTalks
{
    public const string DataPath = "res://data/companions/talk_rules.json";
    public sealed record Rule(string Id, string When, string[] Who, string[] Need, int Tier, int ActFrom, int ActTo, string At, string After, bool Romance, int Prio);
    public static readonly List<Rule> Rules = new();
    public static float WalkSeconds = 20f, WalkGapSeconds = 240f;
    /// <summary>Plays a talk now; true if it started. Null: the talk waits in <see cref="Pending"/> for the game to take.</summary>
    public static Func<string, bool> Play;
    public static readonly List<string> Pending = new();
    /// <summary>Every talk handed out, in order (tests, playtest log).</summary>
    public static readonly List<string> Handed = new();
    /// <summary>Is a fight on near the players (walk banter waits). Default: nothing hostile within 30 m.</summary>
    public static Func<bool> InFight = DefaultInFight;
    static bool _loaded, _installed;

    static void Ensure() { if (!_loaded) foreach (var e in Load()) GD.PushWarning("[companion talks] " + e); }

    public static List<string> Load(string path = DataPath)
    {
        var errs = new List<string>();
        _loaded = true; Rules.Clear();
        if (!Godot.FileAccess.FileExists(path)) { errs.Add("companion talks: " + path + " not found"); return errs; }
        try
        {
            using var doc = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(path));
            var r = doc.RootElement;
            var ru = r.GetProperty("rules");
            WalkSeconds = ru.GetProperty("walkSeconds").GetSingle(); WalkGapSeconds = ru.GetProperty("walkGapSeconds").GetSingle();
            PlaceWatch.Reach = ru.GetProperty("placeReach").GetSingle();
            static string[] A(JsonElement e, string k) => e.GetProperty(k).EnumerateArray().Select(x => x.GetString() ?? "").ToArray();
            foreach (var t in r.GetProperty("talks").EnumerateArray())
            {
                var acts = t.GetProperty("acts");
                Rules.Add(new Rule(t.GetProperty("id").GetString() ?? "", t.GetProperty("when").GetString() ?? "", A(t, "who"), A(t, "need"),
                    t.GetProperty("tier").GetInt32(), acts[0].GetInt32(), acts[1].GetInt32(), t.GetProperty("at").GetString() ?? "",
                    t.GetProperty("after").GetString() ?? "", t.GetProperty("romance").GetBoolean(), t.GetProperty("prio").GetInt32()));
            }
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException) { errs.Add("companion talks: " + ex.Message); }
        return errs;
    }

    public static int Act => Bounties.Act;
    /// <summary>Bond tier 1-4 from the trust word (Wary, Steady, Close, Sworn).</summary>
    public static int Tier(string id) => Array.IndexOf(CompanionRules.Words, CompanionRules.Word(id)) + 1;
    static string Played(string id) => "scene." + id;

    /// <summary>Could this rule's talk play now (party, tier, act, its needs and the file's own need)?</summary>
    public static bool Open(Rule r, int? act = null)
    {
        int a = act ?? Act;
        if (a < r.ActFrom || a > r.ActTo || StoryFlags.Has(Played(r.Id))) return false;
        if (!r.Who.All(CompanionRules.InParty) || r.Who.Any(w => Tier(w) < r.Tier)) return false;
        if (r.Romance && !AgeStage.RomanceAllowed()) return false;
        return r.Need.All(QuestCheck.Holds) && Dialogue.Playable(r.Id);
    }

    /// <summary>The talk to play for a trigger, or null. Rest: the queued reactions first, then the highest rule.</summary>
    public static string Pick(string when, string key = "", int? act = null)
    {
        Ensure();
        var open = Rules.Where(r => r.When == when && (when != "at" || r.At == key) && (when != "after" || r.After == key) && Open(r, act))
            .OrderBy(r => r.Prio).ThenBy(r => r.Id).ToList();
        return open.FirstOrDefault()?.Id;
    }

    /// <summary>Hand a talk to the game (or keep it pending). True if handed.</summary>
    public static bool Hand(string id)
    {
        if (string.IsNullOrEmpty(id)) return false;
        Handed.Add(id);
        Owed(id, true);   // 12/04 saves: owed until it ends, so a save between hand and end keeps it
        if (Play != null && Play(id)) return true;
        if (!Pending.Contains(id)) Pending.Add(id);
        return true;
    }

    /// <summary>12/04 save robustness: talks handed but not yet ended ride in the save (ws talks.owed). Some come from
    /// one-off triggers (after a fight, on arrival), so a save or quit between the hand and the end would lose them for
    /// good and stall a personal quest. <see cref="RestoreOwed"/> puts them back as pending after a load.</summary>
    public const string OwedKey = "talks.owed";
    public static List<string> OwedNow() => WorldState.Get(OwedKey).Split(',', StringSplitOptions.RemoveEmptyEntries).ToList();
    static void Owed(string id, bool add)
    {
        var l = OwedNow();
        if (add ? l.Contains(id) : !l.Remove(id)) return;
        if (add) l.Add(id);
        WorldState.Set(OwedKey, string.Join(",", l));
    }

    /// <summary>After a load: every owed talk not yet heard goes back to pending (the game plays them when free).</summary>
    public static List<string> RestoreOwed()
    {
        Pending.Clear();
        foreach (var id in OwedNow())
            if (!StoryFlags.Has("scene." + id) && Dialogue.Playable(id)) Pending.Add(id); else Owed(id, false);
        return Pending.ToList();
    }

    /// <summary>A rest: the queued reactions and farewells (all of them, they are short), then at most one rule talk.</summary>
    public static List<string> OnRest(int? act = null)
    {
        var got = new List<string>();
        foreach (var t in CompanionRules.AtRest()) { Hand(t); got.Add(t); }
        if (Pick("rest", "", act) is { } pick) { Hand(pick); got.Add(pick); }
        return got;
    }

    /// <summary>The flags the story files and combat read but nothing set (audit 12/04): party.with.&lt;id&gt; while a companion
    /// travels with you, and companion.&lt;id&gt;.payoff30 / payoff60 once their trust has reached 30 / 60 (kept after).</summary>
    public static void SyncFlags()
    {
        foreach (var id in CompanionRules.Ids)
        {
            string with = "party.with." + id;
            bool inParty = CompanionRules.InParty(id);
            if (inParty && !StoryFlags.Has(with)) StoryFlags.Set(with);
            else if (!inParty && StoryFlags.Has(with)) StoryFlags.Clear(with);
            float t = CompanionRules.Trust(id);
            if (t >= 30f && !StoryFlags.Has($"companion.{id}.payoff30")) StoryFlags.Set($"companion.{id}.payoff30");
            if (t >= 60f && !StoryFlags.Has($"companion.{id}.payoff60")) StoryFlags.Set($"companion.{id}.payoff60");
        }
    }

    public static string OnPlace(string place) { var t = Pick("at", place); if (t != null) Hand(t); return t; }
    public static string OnAfter(string what) { var t = Pick("after", what); if (t != null) Hand(t); return t; }
    public static string OnWalk() { SyncFlags(); var t = Pick("walk"); if (t != null) Hand(t); return t; }

    /// <summary>The game took a pending talk (or it ended).</summary>
    public static void Took(string id) { Pending.Remove(id); Owed(id, false); }

    public static void Install()
    {
        if (_installed) return;
        _installed = true;
        Ensure();
        StoryFlags.FlagSet += f =>
        {
            if (f.StartsWith("rest.")) { SyncFlags(); OnRest(); }
            // A recruit flag puts them in the party. A test_lantern / test_iron flag is the Test (+CompanionRules.TestPassed on the track they care about).
            if (f.StartsWith("companion.") && f.EndsWith(".recruited") && CompanionId(f, ".recruited") is { } joined && !InsideRulesValidate())
            {
                int act = int.TryParse(QuestLog.Act, out int a) && a > 0 ? a : WorldState.GetInt("act");
                CompanionRules.Join(joined, act < 1 ? 1 : act);
            }
            if (f.StartsWith("companion.") && (f.EndsWith(".test_lantern") || f.EndsWith(".test_iron")))
            {
                string tail = f.EndsWith(".test_lantern") ? ".test_lantern" : ".test_iron";
                if (CompanionId(f, tail) is { } tested) CompanionRules.PassTest(tested);
            }
        };
        CompanionRules.TrackChanged += (_, _, _, _) => SyncFlags();
        WorldState.Hook();
        WorldState.Changed += (key, _) => { if (key.StartsWith("party.slot")) SyncFlags(); };
        Encounters.Ended += (enc, outcome) => { if (outcome is "won" or "spared") OnAfter(enc); };
        Dialogue.Ended += id =>
        {
            Took(id);
            if (Rules.Any(r => r.Id == id)) StoryFlags.Set(Played(id));   // heard, whoever played it
            OnAfter(id);
        };
        PlaceWatch.Arrived += p => OnPlace(p);
        SaveV2.FlagsLoaded += () => { RestoreOwed(); SyncFlags(); };
    }

    /// <summary>CompanionRules.Validate sets every companion.&lt;id&gt;.recruited, then calls Join itself to check the slots.
    /// That setup is not a recruit, so the hook stays out of it.</summary>
    static bool InsideRulesValidate()
    {
        var frames = new System.Diagnostics.StackTrace(false).GetFrames();
        if (frames == null) return false;
        foreach (var fr in frames)
        {
            var m = fr.GetMethod();
            if (m != null && m.Name == "Validate" && m.DeclaringType == typeof(CompanionRules)) return true;
        }
        return false;
    }

    /// <summary>companion.&lt;id&gt;&lt;tail&gt; when id is one of the five. Null when the key is not theirs.</summary>
    static string CompanionId(string flag, string tail)
    {
        if (!flag.StartsWith("companion.") || !flag.EndsWith(tail)) return null;
        string id = flag["companion.".Length..^tail.Length];
        return System.Array.IndexOf(CompanionRules.Ids, id) >= 0 ? id : null;
    }

    static bool DefaultInFight()
    {
        if (Engine.GetMainLoop() is not SceneTree tree) return false;
        var players = tree.GetNodesInGroup("player").OfType<Node3D>().ToList();
        return tree.GetNodesInGroup("enemy").OfType<Remiris.AI.EnemyAI>().Any(e => GodotObject.IsInstanceValid(e) && e.Health != null && !e.Health.IsDead
            && players.Any(p => p.GlobalPosition.DistanceTo(e.GlobalPosition) < 30f));
    }

    /// <summary>The companion arcs: every companion has each beat, every rule's talk exists, the night cuts to black.</summary>
    public static List<string> Validate()
    {
        var errs = Load();
        if (errs.Count > 0) return errs;
        var ids = new HashSet<string>(Dialogue.Ids());
        foreach (var r in Rules)
        {
            if (!ids.Contains(r.Id)) errs.Add($"companion talks: {r.Id} has no talk file");
            if (r.When is not ("rest" or "walk" or "at" or "after")) errs.Add($"companion talks: {r.Id} when {r.When}");
            foreach (var w in r.Who) if (!CompanionRules.Ids.Contains(w)) errs.Add($"companion talks: {r.Id} names unknown companion {w}");
            if (r.When == "at" && WorldMap.Places.All(p => p.Id != r.At) && WorldMap.Districts.All(d => d.Id != r.At)) errs.Add($"companion talks: {r.Id} plays at unknown place {r.At}");
            foreach (var c in r.Need) if (QuestCheck.Problem(c) is string why) errs.Add($"companion talks: {r.Id} need {c}: {why}");
        }
        foreach (var c in CompanionRules.Ids)
        {
            // the arc: camp talks, the personal quest, the romance, and an ending payoff
            foreach (var beat in new[] { $"ct_{c}_1", $"ct_{c}_2", $"ct_{c}_3", $"ct_{c}_4", $"pq_{c}_1", $"pq_{c}_2", $"pq_{c}_3", $"rm_{c}_spark", $"rm_{c}_commit", $"rm_{c}_night" })
                if (!Rules.Any(r => r.Id == beat)) errs.Add($"companion talks: {c} has no rule for {beat}");
            foreach (var t in new[] { "dying", "taken", "claimed", "leave" }) if (!ids.Contains($"fw_{c}_{t}")) errs.Add($"companion talks: {c} has no fw_{c}_{t}");
            if (!QuestLog.Loaded || !QuestLog.All.Values.Any(q => q.Id.StartsWith("q_comp_" + c))) errs.Add($"companion talks: {c} has no personal quest file");
            if (c != "wade" && !ids.Contains($"ep_vessel_{c}")) errs.Add($"companion talks: {c} has no Parting vessel epilogue");
            var night = Dialogue.Load($"rm_{c}_night", new List<string>());
            if (night != null && !night.Nodes.ContainsKey("fade")) errs.Add($"companion talks: rm_{c}_night has no 'fade' node (romance cuts to black)");
        }
        int pairs = Rules.Count(r => r.Id.StartsWith("cb_"));
        if (pairs != 20) errs.Add($"companion talks: {pairs} pair conversations, wanted 20");
        return errs;
    }
}

/// <summary>[DRAFT - Claude] quests thread 12/04: sets ws.place to the map place or district a player reaches (within
/// <see cref="Reach"/> m), so "at:" quest steps and place talks happen. Sticky: it stays until the next place.</summary>
public partial class PlaceWatch : Node
{
    public static float Reach = 60f;
    public static event Action<string> Arrived;
    double _t, _walk, _sinceWalk = 9999;

    /// <summary>The place at a map point ("" = none).</summary>
    public static string PlaceAt(float x, float z)
    {
        string best = ""; float bd = Reach * Reach;
        foreach (var p in WorldMap.Places) { float d = (p.X - x) * (p.X - x) + (p.Z - z) * (p.Z - z); if (d <= bd) { bd = d; best = p.Id; } }
        foreach (var p in WorldMap.Districts) { float d = (p.X - x) * (p.X - x) + (p.Z - z) * (p.Z - z); if (d <= bd) { bd = d; best = p.Id; } }
        return best;
    }

    /// <summary>Note a place reached (tests call it). True when it changed.</summary>
    public static bool Reached(string place)
    {
        if (string.IsNullOrEmpty(place) || WorldState.Get("place") == place) return false;
        WorldState.Set("place", place);
        Arrived?.Invoke(place);
        QuestCampaign.Poke();
        return true;
    }

    public override void _Process(double delta)
    {
        _sinceWalk += delta;
        _t += delta;
        if (_t < 1.0) return;
        double step = _t; _t = 0;
        if (WorldMap.PlayerAt?.Invoke() is { } at) Reached(PlaceAt(at.x, at.z));
        // walk banter: 20 s with no fight, one per gap
        if (CompanionRules.Party.Length < 2 || (CompanionTalks.InFight?.Invoke() ?? false)) { _walk = 0; return; }
        _walk += step;
        if (_walk >= CompanionTalks.WalkSeconds && _sinceWalk >= CompanionTalks.WalkGapSeconds && CompanionTalks.OnWalk() != null) { _sinceWalk = 0; _walk = 0; }
    }
}
