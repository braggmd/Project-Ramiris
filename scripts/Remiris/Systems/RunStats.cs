using System;
using System.Collections.Generic;
using System.Linq;
using Remiris.AI;
using Remiris.Core;
using Remiris.Story;

namespace Remiris.Systems;

/// <summary>[DRAFT - Claude] quests thread 12/04: the run's fight record and its completion.
/// The fight record counts this life's deeds in the world state (ws.stats.*, so it rides in every save): blows deflected,
/// perilous blows cleared, finishers, weave arts, wards broken, guards broken, foes brought down by family, Hulks by their
/// left hand (bare, claw, shield), Wardens, duels with Warden captains won and lost, fights won, bounties paid, falls.
/// It listens to what the game already raises (<see cref="Achievements.Noted"/>, <see cref="Remiris.Characters.HealthComponent.AnyDeath"/>,
/// <see cref="Encounters.Ended"/>, <see cref="Bounties.Paid"/>), so no combat code changes. Thresholds set achievement.*
/// flags (achievement.parry_100, finisher_50, duel_won, hulk.&lt;hand&gt;, endings_three, ng_third_life) for the store layer.
/// A Hulk's hand is the "hulk_hand" meta on its body ("claw" or "shield"; none = bare). New Game+ starts a fresh record.</summary>
public static class RunStats
{
    public const string Prefix = "stats.";
    public const int ParryFeat = 100, FinisherFeat = 50, EndingsFeat = 3, LivesFeat = 2;
    public static readonly string[] HulkHands = { "empty", "claw", "shield" };

    /// <summary>The record's rows in the order the notebook shows them: (key, label).</summary>
    public static readonly (string Key, string Label)[] Rows =
    {
        ("deflects", "Blows deflected"), ("perilous", "Perilous blows cleared"), ("finishers", "Finishers landed"),
        ("weaves", "Weave arts landed"), ("guard_breaks", "Guards broken"), ("wards_answered", "Wards broken by their answer"),
        ("wards_broken", "Wards worn down or parried away"), ("foes_down", "Foes brought down"), ("thralls_down", "Thralls"),
        ("hulks_down", "Hulks"), ("hulk.empty", "  bare-handed"), ("hulk.claw", "  clawed"), ("hulk.shield", "  shielded"),
        ("wardens_down", "Wardens"), ("binders_down", "Binders"), ("beasts_down", "Beasts"), ("cult_down", "Cultists"),
        ("duels_won", "Duels with Warden captains won"), ("duels_lost", "Duels lost (and spared)"), ("fights_won", "Fights won"),
        ("bounties", "Bounties paid"), ("falls", "Times fallen"),
    };

    static bool _installed;
    public static int Get(string key) => WorldState.GetInt(Prefix + key);
    public static int Bump(string key, int by = 1) => WorldState.Add(Prefix + key, by);

    public static void Install()
    {
        if (_installed) return;
        _installed = true;
        Achievements.Noted += OnNoted;
        Remiris.Characters.HealthComponent.AnyDeath += (h, src) => OnDeath(h?.GetParent());
        Encounters.Ended += OnFight;
        Bounties.Paid += (_, _) => Bump("bounties");
        StoryFlags.FlagSet += f => { if (f != null && (f.StartsWith("ngplus.seen.") || f.StartsWith("campaign.ending."))) CheckFeats(); };
        WorldState.Changed += (k, _) => { if (k == DifficultyRows.RunKey) CheckFeats(); };
        CheckFeats();
    }

    static void OnNoted(string evt, string detail)
    {
        switch (evt)
        {
            case "deflect": if (Bump("deflects") >= ParryFeat) Achievements.Note("parry_100"); break;
            case "perilous": Bump("perilous"); break;
            case "finisher_landed": if (Bump("finishers") >= FinisherFeat) Achievements.Note("finisher_50"); break;   // every finisher step the player lands
            case "guard_break": Bump("guard_breaks"); break;
            case "ward_answered": Bump("wards_answered"); break;
            case "ward_broken": Bump("wards_broken"); break;
            default: if (evt != null && evt.StartsWith("weave.")) Bump("weaves"); break;
        }
    }

    /// <summary>The family a foe's body counts under.</summary>
    public static string Family(string defId) => defId switch
    {
        null or "" => "",
        "thrall_hulk" => "hulks_down",
        "thrall_warden" => "wardens_down",
        "binder" or "skirler" => "binders_down",
        _ when defId.StartsWith("beast") || defId.StartsWith("wl_") => "beasts_down",
        _ when defId.StartsWith("thrall") => "thralls_down",
        _ when defId.StartsWith("cult") || defId is "handler" or "herald" or "raider" or "retainer" => "cult_down",
        _ => "",
    };

    public static string HandOf(Godot.Node body) => body != null && body.HasMeta("hulk_hand") ? body.GetMeta("hulk_hand").AsString() : "empty";

    static void OnDeath(Godot.Node body)
    {
        if (body is Remiris.Player.PlayerController) { Bump("falls"); return; }
        if (body is not EnemyAI e || e.Def == null) return;
        Note(e.Def.Id, HandOf(e));
    }

    /// <summary>Count one foe down (the death hook calls it; tests call it with a def id).</summary>
    public static void Note(string defId, string hand = "empty")
    {
        Bump("foes_down");
        string fam = Family(defId);
        if (fam.Length > 0) Bump(fam);
        if (fam == "hulks_down")
        {
            if (!HulkHands.Contains(hand)) hand = "empty";
            Bump("hulk." + hand);
            Achievements.Note("hulk." + hand);
        }
    }

    static void OnFight(string id, string outcome)
    {
        var d = Encounters.Get(id);
        if (outcome == "won") Bump("fights_won");
        if (d?.CaptainRole != "duel") return;
        if (outcome == "won") { Bump("duels_won"); Achievements.Note("duel_won"); }
        else if (outcome == "spared") Bump("duels_lost");
    }

    /// <summary>Endings seen on this profile (by key, from the run and from past lives), never named here.</summary>
    public static int EndingsSeen => StoryFlags.All.Where(f => f.StartsWith("ngplus.seen.") || f.StartsWith("campaign.ending."))
        .Select(f => f[(f.StartsWith("ngplus.seen.") ? "ngplus.seen.".Length : "campaign.ending.".Length)..]).Distinct().Count();

    public static void CheckFeats()
    {
        if (EndingsSeen >= EndingsFeat) Achievements.Note("endings_three");
        if (DifficultyRows.Run >= LivesFeat) Achievements.Note("ng_third_life");
    }

    // ---------------------------------------------------------------- completion
    public readonly record struct Part(string Label, int Got, int Total)
    {
        public float Share => Total <= 0 ? 0f : Math.Clamp(Got / (float)Total, 0f, 1f);
        public int Percent => (int)MathF.Floor(Share * 100f);
    }

    /// <summary>Codex, people, Field Grammar, map, labyrinths, quests and feats. The overall line averages all but quests
    /// (some quests close others, so a full quest log is not reachable in one life).</summary>
    public static List<Part> Completion()
    {
        var flags = StoryFlags.All.ToHashSet();
        var parts = new List<Part>();
        Codex.Load();
        parts.Add(new Part("Foe codex", Codex.Foes.Keys.Count(id => flags.Contains(Codex.SeenPrefix + id)), Codex.Foes.Count));
        parts.Add(new Part("People met", Codex.People.Count(id => flags.Contains(Codex.MetPrefix + id)), Codex.People.Count));
        parts.Add(new Part("Field Grammar", GrammarNotebook.Found, GrammarNotebook.Total));
        WorldMap.RegionById("lucendra");   // loads the map
        var regions = WorldMap.Regions.Where(r => !r.OffMap).ToList();
        var places = WorldMap.Places.Where(p => regions.Any(r => r.Id == p.Region)).ToList();
        int mapGot = regions.Count(r => WorldMap.StateOf(r.Id) >= WorldMap.Known.Seen) + WorldMap.Waystones.Count(WorldMap.Lit) + places.Count(WorldMap.PlaceKnown);
        parts.Add(new Part("Map", mapGot, regions.Count + WorldMap.Waystones.Count + places.Count));
        var steps = new[] { "walk", "keeper", "cleared", "proving", "trial", "own_step" };
        parts.Add(new Part("Labyrinths", Labyrinths.All.Sum(l => steps.Count(s => flags.Contains(Labyrinths.Prefix + l.Id + "." + s))), Labyrinths.All.Length * steps.Length));
        if (!QuestLog.Loaded) QuestLog.Load(new List<string>());
        parts.Add(new Part("Quests finished", QuestLog.All.Keys.Count(q => QuestLog.State(q) == "done"), QuestLog.All.Count));
        var achs = Remiris.Platform.StoreAchievements.All;
        parts.Add(new Part("Feats", achs.Count(a => Remiris.Platform.PlatformHub.Backend.IsUnlocked(a.Api)), achs.Count));
        return parts;
    }

    public static int Overall(List<Part> parts = null)
    {
        parts ??= Completion();
        var counted = parts.Where(p => p.Label != "Quests finished" && p.Total > 0).ToList();
        return counted.Count == 0 ? 0 : (int)MathF.Floor(counted.Average(p => p.Share) * 100f);
    }
}
