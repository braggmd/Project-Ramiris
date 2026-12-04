using System.Collections.Generic;
using System.Linq;

namespace Remiris.Core;

/// <summary>v5.6 story flags (e.g. fest.brin / fest.pell / fest.rook / fest.tovik from the Calm Festival chats). Saved with the game.</summary>
public static class StoryFlags
{
    static readonly HashSet<string> _set = new();
    public static event System.Action<string> FlagSet;
    public const string FestivalAttackSeen = "festival_attack_seen";
    /// <summary>Reserved for a guest's own record. Host story flags do not use this prefix. WS0 does not store them on the host.</summary>
    public const string GuestPrefix = "guest.";
    public static bool IsGuest(string flag) => flag != null && flag.StartsWith(GuestPrefix);
    public static bool Has(string f) => _set.Contains(f);
    /// <summary>v9 perf pass: bumps on every change to the set, so readers can cache what they derive from it.</summary>
    public static int Version { get; private set; }
    public static void Set(string f) { if (_set.Add(f)) { Version++; FlagSet?.Invoke(f); Remiris.Skills.SoulProgress.NoteFlag(f); } }
    /// <summary>The festival attack has resolved. The citadel-approach hand-in reads this.</summary>
    public static void SeeFestivalAttack() => Set(FestivalAttackSeen);
    /// <summary>The whole set was replaced (new game, NG+, a load): world chemistry drops its live place.</summary>
    public static event System.Action Reloaded;
    public static void Clear() { _set.Clear(); Version++; Reloaded?.Invoke(); }
    public static void Clear(string f) { if (_set.Remove(f)) Version++; }
    public static void ClearPrefix(string p) { if (_set.RemoveWhere(x => x.StartsWith(p)) > 0) Version++; }
    public static IReadOnlyCollection<string> All => _set.OrderBy(x => x).ToList();
    /// <summary>v10 soak (12/04): the live set, unsorted and uncopied, for hot readers (WorldState's value index). Do not change flags while walking it.</summary>
    public static IEnumerable<string> Unsorted => _set;
    public static void Load(IEnumerable<string> flags) { _set.Clear(); foreach (var f in flags) _set.Add(f); Version++; Reloaded?.Invoke(); }
}
