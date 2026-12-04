using System.Collections.Generic;
using System.Linq;
using Remiris.Story;

namespace Remiris.Systems;

/// <summary>
/// [DRAFT - Claude] quests thread 12/04 (v10 clean-up): side quest fights in the open world.
///
/// A side quest step that ends on "fight:&lt;encounter&gt;" opens that encounter (Encounters.IsOpen), but nothing in the
/// overworld ever staged it, so those steps (and the NG+ ambush steps, and the talks that need the fight won) could not
/// be finished. The overworld (Levels/RegionKit) now stages each due fight the first time the player comes near the
/// step's place, the same way it stages a taken bounty (Bounties.Call, StageNear/StageFar). Main quest fights stay with
/// the campaign's own scenes.
/// </summary>
public static class QuestFights
{
    public sealed record Due(string Quest, string Encounter, float X, float Z);

    /// <summary>Fights due now: an active side quest whose current step ends on a fight not yet won or spared, at a
    /// place the map knows (the step's place, else the quest's). Region-only quests have no spot to stage at.</summary>
    public static List<Due> Now()
    {
        var due = new List<Due>();
        if (!QuestLog.Loaded) return due;
        foreach (var q in QuestLog.All.Values)
        {
            if (q.Kind == "main" || QuestLog.State(q.Id) != "active") continue;
            var s = QuestLog.Current(q.Id);
            if (s == null) continue;
            var fight = s.Done.FirstOrDefault(c => c.StartsWith("fight:"));
            if (fight == null) continue;
            string enc = fight[6..];
            if (Encounters.Over(enc) || Encounters.Get(enc) == null) continue;
            var at = WorldMap.Resolve(s.Where.Length > 0 ? s.Where : q.Where);
            if (at is not { place: true } p) continue;
            due.Add(new Due(q.Id, enc, p.x, p.z));
        }
        return due;
    }
}
