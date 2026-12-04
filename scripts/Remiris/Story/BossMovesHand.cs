using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;

namespace Remiris.Story;

/// <summary>[DRAFT - Claude, combat 12/04] Cassius's palm and the kneeling priests (archon_cassius.json "hand" and
/// "spendKneeling", the story thread's gf_cas_door_* beats). Each priest still living adds their own twisted craft to
/// his palm (a dead priest's craft is gone, by which priest, not by how many). A priest the player spared kneels in the
/// ring by the door; at each ward break while one kneels he lays a hand on them, says their name, and they go to ash:
/// the ward re-forms at once (still counted toward reformMax) and that priest's craft leaves the fight. Fight-only: a
/// retry brings every spared priest back (CANON lock in the boss file).</summary>
public partial class BossMoves
{
    /// <summary>Hand order from the boss file: priest id, the craft it lends Cassius, and the priest's name.</summary>
    public static readonly (string Id, string Craft, string Name)[] Hand =
    {
        ("shepherd", "binding_crook", "Radomir Kessel"),
        ("mender", "sludge_tide", "Baltasar Ondrák"),
        ("reader", "stolen_clause", "Konstantin Ruhl"),
        ("chandler", "dimmed_arena", "Mathilde Saur"),
        ("almoner", "hostage_ring", "Ysolde Varn"),
    };

    /// <summary>Set by the story or tests: does this priest still live (not killed in Act 3)? Default reads the campaign flags.</summary>
    public System.Func<string, bool> PriestLives;
    /// <summary>Set by the story or tests: did the player spare this priest (it kneels in the ring)? Default reads the campaign flags.</summary>
    public System.Func<string, bool> PriestKneels;
    /// <summary>Priests he has spent this fight, in order.</summary>
    public readonly List<string> Spent = new();
    /// <summary>A kneeling priest was spent (id). The level fades their body; FightBeats plays the beat.</summary>
    public event System.Action<string> PriestSpent;
    /// <summary>Dawn cuts that burned the mantle away (the door's dazzle beat).</summary>
    public int Dazzles { get; private set; }

    bool Lives(string id) => !Spent.Contains(id) && (PriestLives?.Invoke(id) ?? !StoryFlags.Has(Campaign.FlagPriestDead + id));
    bool Kneels(string id) => Lives(id) && (PriestKneels?.Invoke(id) ?? StoryFlags.Has(Campaign.FlagPriestSpared + id));

    /// <summary>The crafts in his palm now, in hand order.
    /// Elements 12/04: a priest whose brazier on the landing is doused lends nothing until the next stage relights it.</summary>
    public List<string> PalmCrafts() => Hand.Where(h => Lives(h.Id) && (Arena == null || !IsInstanceValid(Arena) || Arena.BrazierLit(h.Id))).Select(h => h.Craft).ToList();

    /// <summary>How many priests lend him a craft: the test override if set, else the living, unspent priests.</summary>
    public int PalmCount() => PriestsAlive != null ? Mathf.Clamp(PriestsAlive(), 0, 5) : PalmCrafts().Count;

    /// <summary>The craft he throws this time (null: an empty palm).</summary>
    string PickCraft()
    {
        var palm = PriestsAlive != null ? Hand.Take(Mathf.Clamp(PriestsAlive(), 0, 5)).Select(h => h.Craft).ToList() : PalmCrafts();
        return palm.Count == 0 ? null : palm[Started % palm.Count];
    }

    /// <summary>Called on each ward break: spend the next kneeling priest while a re-form remains.</summary>
    void HandOnBreak()
    {
        if (Data.Kind != "archon" || Ward == null) return;
        if (Ward.Reforms >= Ward.ReformMax) return;
        var next = Hand.FirstOrDefault(h => Kneels(h.Id));
        if (next.Id == null) return;
        Spent.Add(next.Id);
        Ward.DebugReformNow();   // instant re-form; it still counts toward reformMax
        LastTell = "he lays a hand on " + next.Name;
        LastBark = $"Thank you, {next.Name.Split(' ')[0]}.";
        _p?.Post("Cassius Thorne: " + LastBark);
        if (Remiris.Levels.BossArenaChemistry.Active is { } arena) Remiris.Levels.BossArenaChemistry.PriestLight?.Invoke(arena, next.Id, false);   // her brazier on the landing goes out
        PriestSpent?.Invoke(next.Id);
    }

    void CountDazzle() => Dazzles++;

    /// <summary>Tests: the craft his next pattern would throw (advances the move count).</summary>
    public string DebugPickCraft() { Started++; return PickCraft(); }
    /// <summary>Tests: one seal pull held by an anchor.</summary>
    public void DebugAnchorCount() => Anchored++;
}
