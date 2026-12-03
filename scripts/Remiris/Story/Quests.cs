using System.Collections.Generic;
using System.Linq;
using Remiris.Core;

namespace Remiris.Story;

/// <summary>v9 M1: the Q01 to Q51 quest list from the vault design pass of 09/24 (titles, acts and tracks are the
/// vault's; nothing here is invented). The journal shows these titles. A quest's state is read from story flags and
/// the current chapter, so there is no second save to keep in step.
/// Only quests this build can actually play are wired (Wire below). The rest are listed as "not in this build yet"
/// by count, so the journal never promises content that is missing. Q51 stays hidden until the whistle.</summary>
public static class Quests
{
    public sealed record Quest(string Id, string Title, string Act, string Track, bool Hidden = false);

    public static readonly IReadOnlyList<Quest> All = new List<Quest>
    {
        new("Q01", "The Morning After", "1", "Spine"), new("Q02", "Names on the Roll", "1", "Guard"), new("Q03", "Pell Guest-Child", "1", "Noble"),
        new("Q04", "The Unnumbered Chip", "1", "Syndicate"), new("Q05", "Shelter Without a Roof", "1", "World"), new("Q06", "Muster Stair", "1", "Guard"),
        new("Q07", "Clasp and Ledger", "1", "Noble"), new("Q08", "Stall That Hid", "1", "Syndicate"), new("Q09", "Overflow Bunks", "1", "World"),
        new("Q10", "Second Cascade Builds", "1", "Spine"), new("Q11", "Choke: The Larger Rupture", "1", "Spine"),
        new("Q12", "Household Winter", "2", "Spine"), new("Q13", "Missing Caravan", "2", "World"), new("Q14", "Trophy Market", "2", "Faction"),
        new("Q15", "Handler in Idealism", "2", "Spine"), new("Q16", "Who You House", "2", "Bond"), new("Q17", "Preview Chamber", "2", "Skill"),
        new("Q18", "Choke: Beasts at the Face", "2", "Spine"),
        new("Q19", "Open Cells", "3", "World"), new("Q20", "Warren Key", "3", "Vault"), new("Q21", "Whispering Veil", "3", "Vault"),
        new("Q22", "Sunscar Depths", "3", "Vault"), new("Q23", "Abyssal Mire", "3", "Vault"), new("Q24", "Lattice Shift", "3", "Faction"),
        new("Q25", "Solari Line", "3", "House"), new("Q26", "Veyra Line", "3", "House"), new("Q27", "Thalor Line", "3", "House"),
        new("Q28", "Six Faces", "3", "Hunt"), new("Q29", "Inkward Sentence", "3", "Grammar"), new("Q30", "First King Scrap", "3", "Myth"),
        new("Q31", "Warrior or Soldier", "3", "Guard"), new("Q32", "Vein Court Due", "3", "Syndicate"), new("Q33", "Cadet Debts", "3", "Noble"),
        new("Q34", "Windborne Return", "3", "Outsider"), new("Q35", "Pull the Lever", "3", "Spine"),
        new("Q36", "The Counter Starts", "4", "Spine"), new("Q37", "District Price", "4", "World"), new("Q38", "Leader Two", "4", "Hunt"),
        new("Q39", "Leader Three", "4", "Hunt"), new("Q40", "Unknown Pressure", "4", "Spine"), new("Q41", "Choke: Seal Break", "4", "Spine"),
        new("Q42", "Approach", "5", "Spine"), new("Q43", "Trials Account", "5", "Trials"), new("Q44", "Grammar Account", "5", "Grammar"),
        new("Q45", "Ascend or Bind", "5", "Spine"),
        new("Q46", "Afterlight", "Epi", "Spine"), new("Q47", "Crown or Council", "Epi", "Lead"), new("Q48", "Parent Thread", "Epi", "Bond"),
        new("Q49", "Rebuild the Ring", "Epi", "World"), new("Q50", "Loose Ends", "Epi", "Bond"),
        new("Q51", "The Fourth Parent", "1", "Hidden", Hidden: true),
    };

    public enum State { Unseen, Active, Done }

    /// <summary>Where a quest lives in this build: the chapter it opens in, the chapter after which it counts as done,
    /// and an optional flag that must be set for it to show at all (household quests, the hidden door).</summary>
    sealed record Wiring(string OpensIn, string DoneAfter, string NeedsFlag = null, System.Func<bool> DoneWhen = null);

    static readonly Dictionary<string, Wiring> Wire = new()
    {
        ["Q01"] = new("lockdown", "lockdown"),
        ["Q02"] = new("lockdown", "lockdown", "household.brin"),
        ["Q03"] = new("lockdown", "lockdown", "household.pell"),
        ["Q04"] = new("lockdown", "lockdown", "household.rook"),
        ["Q05"] = new("lockdown", "lockdown", LockdownDay1.FlagNone),
        ["Q51"] = new("lockdown", "1.1", LockdownDay1.FlagNomad),
        ["Q06"] = new("1.1", "1.1", "household.brin"),
        ["Q07"] = new("1.1", "1.1", "household.pell"),
        ["Q08"] = new("1.1", "1.1", "household.rook"),
        ["Q09"] = new("1.1", "1.1", LockdownDay1.FlagNone),
        ["Q10"] = new("1.2", "1.2"),
        ["Q11"] = new("1.3", "1.3"),
        ["Q14"] = new("2.1", "2.1"),
        ["Q18"] = new("2.2", "2.2"),
        ["Q19"] = new("3", "3"),
        ["Q28"] = new("3", null, DoneWhen: () => Campaign.PriestsDown() + StoryDraft.Priests.Count(p => StoryFlags.Has(Campaign.FlagPriestSpared + p.Id)) >= Campaign.PriestCount),
        ["Q29"] = new("3", null, DoneWhen: () => Campaign.GrammarPct() >= 100),
        ["Q35"] = new("3", "3"),
        ["Q36"] = new("4", "4"),
        ["Q41"] = new("4", "4"),
        ["Q42"] = new("5", "5"),
        ["Q43"] = new("5", null, DoneWhen: () => Campaign.TrialsDone() >= 7),
        ["Q44"] = new("5", null, DoneWhen: () => Campaign.GrammarPct() >= 100),
        ["Q45"] = new("5", "5"),
        ["Q46"] = new("end", "end"),
    };

    public static bool Wired(string id) => Wire.ContainsKey(id);
    public static int WiredCount => Wire.Count;

    static int Index(string chapter) => System.Array.IndexOf(Campaign.Order, chapter);

    /// <summary>State of one quest given the chapter the campaign is in now ("" = no campaign running).</summary>
    public static State StateOf(string id, string currentChapter)
    {
        if (!Wire.TryGetValue(id, out var w)) return State.Unseen;
        if (w.NeedsFlag != null && !StoryFlags.Has(w.NeedsFlag)) return State.Unseen;
        int cur = Index(currentChapter), open = Index(w.OpensIn);
        bool reached = cur >= open && cur >= 0 || StoryFlags.Has(Campaign.FlagChapter + w.OpensIn);
        if (!reached) return State.Unseen;
        if (w.DoneWhen != null) return w.DoneWhen() ? State.Done : State.Active;
        int done = Index(w.DoneAfter);
        bool finished = StoryFlags.Has(Campaign.FlagChapter + w.DoneAfter) && (cur > done || cur < 0);
        return finished ? State.Done : State.Active;
    }

    /// <summary>Quests the journal may list now, in Q order: seen ones only, hidden ones only once their flag is set.</summary>
    public static IEnumerable<(Quest Q, State S)> Visible(string currentChapter) =>
        All.Select(q => (q, StateOf(q.Id, currentChapter))).Where(x => x.Item2 != State.Unseen);

    public static string Label(Quest q) => $"{q.Id} {q.Title}";
}
