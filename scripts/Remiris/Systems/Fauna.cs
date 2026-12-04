using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Story;

namespace Remiris.Systems;

/// <summary>[DRAFT - Claude] quests thread 12/04: what the Azure Expanse's charged fauna leave in the story. Three flags a
/// creature can raise, read by quest steps and the codex:
///   fauna.seen.&lt;creature&gt;    the player came near one (FaunaWatch; the sky whale from far off: it is a sight, not a target)
///   fauna.calmed.&lt;creature&gt;  Aqua calmed it (the combat thread's fauna kit calls <see cref="Calmed"/>; the reef warden)
///   fauna.killed.&lt;creature&gt;  one died (the death hook)
/// Creatures are named without the "wl_" body prefix (reef_warden, sky_whale). The sky whale is never hunted (ecology.json,
/// canon): no drop table, no bounty, and seeing it is the "whale road" wonder.</summary>
public static class Fauna
{
    public const string SeenPrefix = "fauna.seen.", CalmedPrefix = "fauna.calmed.", KilledPrefix = "fauna.killed.";
    public const string WonderFlag = "wonder.sky_whale.seen";
    /// <summary>Never hunted, never on a board, never a drop.</summary>
    public static readonly string[] NeverHunted = { "sky_whale" };
    /// <summary>Never on a board: Aqua calms the reef warden (its quest), the trench behemoth is one set piece.</summary>
    public static readonly string[] NeverPosted = { "sky_whale", "reef_warden", "trench_behemoth" };
    public static readonly string[] Charged = { "luminous_koi", "reef_warden", "azure_drake", "barnacle_hulk", "sky_whale", "veil_phantom", "abyssal_siren", "trench_behemoth" };
    public static float SeeReach = 35f;
    public static readonly Dictionary<string, float> Reach = new() { ["sky_whale"] = 160f, ["trench_behemoth"] = 70f, ["azure_drake"] = 50f };
    public const string WonderLine = "A sky whale passes over, slow as weather. Nobody hunts them. You can see why.";

    public static event Action<string> FirstSeen, FirstCalmed, Died;
    static bool _installed;

    /// <summary>The creature a body is ("" = not charged fauna): its "creature" meta, its "kind" meta or its def id, without "wl_".</summary>
    public static string CreatureOf(Node n)
    {
        if (n == null) return "";
        string id = n.HasMeta("creature") ? n.GetMeta("creature").AsString() : n.HasMeta("kind") ? n.GetMeta("kind").AsString() : n is EnemyAI e && e.Def != null ? e.Def.Id : "";
        if (id.StartsWith("wl_")) id = id[3..];
        return Charged.Contains(id) ? id : "";
    }

    public static bool HasSeen(string c) => StoryFlags.Has(SeenPrefix + c);

    /// <summary>Note a creature seen. True the first time.</summary>
    public static bool Seen(string c, Remiris.Player.PlayerController p = null)
    {
        if (string.IsNullOrEmpty(c) || HasSeen(c)) return false;
        StoryFlags.Set(SeenPrefix + c);
        Codex.Seen(c);
        if (c == "sky_whale") { StoryFlags.Set(WonderFlag); p?.Post(WonderLine); Achievements.Note("wonder.sky_whale"); }
        FirstSeen?.Invoke(c);
        return true;
    }

    /// <summary>Aqua calmed it (the combat thread's fauna kit calls this). True the first time.</summary>
    public static bool Calmed(string c)
    {
        if (c != null && c.StartsWith("wl_")) c = c[3..];
        if (string.IsNullOrEmpty(c)) return false;
        Seen(c);
        RunStats.Bump("calmed");
        if (StoryFlags.Has(CalmedPrefix + c)) return false;
        StoryFlags.Set(CalmedPrefix + c);
        FirstCalmed?.Invoke(c);
        return true;
    }

    public static void Killed(string c)
    {
        if (string.IsNullOrEmpty(c)) return;
        StoryFlags.Set(KilledPrefix + c);
        Died?.Invoke(c);
    }

    public static void Install()
    {
        if (_installed) return;
        _installed = true;
        Remiris.Characters.HealthComponent.AnyDeath += (h, src) => { var b = h?.GetParent(); string c = CreatureOf(b); if (c.Length > 0) Killed(c); };
        Died += c =>
        {   // the siren's lure always comes for its quest (the drop table only gives it half the time)
            if (c == "abyssal_siren" && QuestLog.Loaded && QuestLog.All.ContainsKey("q_az_siren") && QuestLog.State("q_az_siren") == "active" && !Items.Has("siren_lure"))
                Items.Give("siren_lure", 1);
        };
    }

    public static List<string> Validate()
    {
        var errs = new List<string>();
        Loot.Ensure();
        foreach (var c in NeverHunted) if (Loot.Foes.ContainsKey("wl_" + c)) errs.Add($"fauna: {c} is never hunted, but has a drop table");
        Bounties.Load();
        foreach (var t in Bounties.Templates.Values)
            foreach (var w in t.Waves)
                foreach (var f in w)
                    if (NeverPosted.Contains(f.Kind.StartsWith("wl_") ? f.Kind[3..] : f.Kind)) errs.Add($"fauna: bounty {t.Id} posts {f.Kind}, which is never on a board");
        foreach (var c in Charged) if (c != "luminous_koi" && !NeverHunted.Contains(c) && !Loot.Foes.ContainsKey("wl_" + c)) errs.Add($"fauna: {c} has no drop table");
        return errs;
    }
}

/// <summary>[DRAFT - Claude] quests thread 12/04: notes charged fauna the players come near (twice a second, over the
/// "enemy" and "wildlife" groups). SystemsBoot adds one.</summary>
public partial class FaunaWatch : Node
{
    double _t;
    public override void _Process(double delta)
    {
        _t += delta;
        if (_t < 0.5) return;
        _t = 0;
        var tree = GetTree();
        if (tree == null) return;
        var players = tree.GetNodesInGroup("player").OfType<Remiris.Player.PlayerController>().Where(IsInstanceValid).ToList();
        if (players.Count == 0) return;
        foreach (var g in new[] { "enemy", "wildlife" })
            foreach (var n in tree.GetNodesInGroup(g))
            {
                if (n is not Node3D b || !IsInstanceValid(b)) continue;
                string c = Fauna.CreatureOf(b);
                if (c.Length == 0 || Fauna.HasSeen(c)) continue;
                float reach = Fauna.Reach.GetValueOrDefault(c, Fauna.SeeReach);
                var p = players.FirstOrDefault(pl => pl.GlobalPosition.DistanceTo(b.GlobalPosition) <= reach);
                if (p != null) Fauna.Seen(c, p);
            }
    }
}
