using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.Player;
using Remiris.Shared;

namespace Remiris.Story;

/// <summary>
/// Campaign progression (Oriid 12/02 "make the game better"): every King's Trial crown and every third Field Grammar fragment
/// lets the player pick one of two upgrades. Each upgrade stacks to rank 3. Ranks are story flags (upgrade.&lt;id&gt;.&lt;rank&gt;), so
/// they ride along in saves. Names and text are [DRAFT - Claude]; numbers are [GUESS] constants.
/// </summary>
public static class Upgrades
{
    public sealed record Def(string Id, string Name, string Text);

    public static readonly Def[] All =
    {
        new("heart", "Steady Heart", $"+{Constants.UpgradeHealth:0} health"),
        new("breath", "Long Breath", $"+{Constants.UpgradeStamina:0} stamina"),
        new("edge", "Keen Edge", $"+{Constants.UpgradeDamage * 100:0}% weapon damage"),
        new("skin", "Iron Skin", $"-{Constants.UpgradeArmor * 100:0}% damage taken"),
    };
    public const int MaxRank = 3;
    public const string Prefix = "upgrade.";

    public static int Rank(string id) => Enumerable.Range(1, MaxRank).Count(r => StoryFlags.Has($"{Prefix}{id}.{r}"));
    public static IEnumerable<Def> Owned() => All.Where(d => Rank(d.Id) > 0).Select(d => d with { Name = $"{d.Name} {Rank(d.Id)}" });
    public static int TotalRanks => All.Sum(d => Rank(d.Id));

    /// <summary>Two different upgrades that still have a rank left (fewer if most are maxed). Deterministic per pick count.</summary>
    public static Def[] Offer()
    {
        var open = All.Where(d => Rank(d.Id) < MaxRank).ToList();
        if (open.Count <= 2) return open.ToArray();
        int seed = TotalRanks;
        var a = open[seed % open.Count];
        var b = open[(seed + 1 + seed / open.Count) % open.Count];
        if (b == a) b = open[(open.IndexOf(a) + 1) % open.Count];
        return new[] { a, b };
    }

    public static void Take(string id, PlayerController p)
    {
        int r = Rank(id);
        if (r >= MaxRank) return;
        StoryFlags.Set($"{Prefix}{id}.{r + 1}");
        Apply(p);
        if (id == "heart" && p != null) p.Health.Heal(Constants.UpgradeHealth);
        Remiris.Audio.AudioHooks.Play("upgrade");
    }

    sealed class Base { public float Health, Stamina; }
    static readonly Dictionary<ulong, Base> Bases = new();

    /// <summary>Set the player's stats from the owned ranks. Safe to call again (it works from the stored base values).</summary>
    public static void Apply(PlayerController p)
    {
        if (p == null || !GodotObject.IsInstanceValid(p) || p.Health == null) return;
        var id = p.GetInstanceId();
        if (!Bases.TryGetValue(id, out var b))
        {
            Bases[id] = b = new Base { Health = p.Health.MaxHealth, Stamina = p.Stamina.Max };
            var dmg = p.Combat.ExtraDamageMult;
            p.Combat.ExtraDamageMult = () => (dmg?.Invoke() ?? 1f) * (1f + Constants.UpgradeDamage * Rank("edge"));
            var inc = p.Health.IncomingMultiplier;
            p.Health.IncomingMultiplier = () => (inc?.Invoke() ?? 1f) * (1f - Constants.UpgradeArmor * Rank("skin"));
        }
        p.Health.MaxHealth = b.Health + Constants.UpgradeHealth * Rank("heart");
        p.Stamina.Max = b.Stamina + Constants.UpgradeStamina * Rank("breath");
    }
}
