using System.Collections.Generic;
using System.Linq;

namespace Remiris.Core;

/// <summary>v5.6 story flags (e.g. fest.brin / fest.pell / fest.rook / fest.tovik from the Calm Festival chats). Saved with the game.</summary>
public static class StoryFlags
{
    static readonly HashSet<string> _set = new();
    public static event System.Action<string> FlagSet;
    public const string FestivalAttackSeen = "festival_attack_seen";
    public static bool Has(string f) => _set.Contains(f);
    public static void Set(string f) { if (_set.Add(f)) { FlagSet?.Invoke(f); Remiris.Skills.SoulProgress.NoteFlag(f); } }
    /// <summary>The festival attack has resolved. The citadel-approach hand-in reads this.</summary>
    public static void SeeFestivalAttack() => Set(FestivalAttackSeen);
    public static void Clear() => _set.Clear();
    public static void ClearPrefix(string p) => _set.RemoveWhere(x => x.StartsWith(p));
    public static IReadOnlyCollection<string> All => _set.OrderBy(x => x).ToList();
    public static void Load(IEnumerable<string> flags) { _set.Clear(); foreach (var f in flags) _set.Add(f); }
}
