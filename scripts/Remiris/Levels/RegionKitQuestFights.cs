using System.Collections.Generic;
using Godot;

namespace Remiris.Levels;

/// <summary>[DRAFT - Claude] quests thread 12/04 (v10 clean-up): stages side quest fights (Systems/QuestFights) the first
/// time the player comes within Bounties.StageNear of the step's place, again after going past StageFar.</summary>
public partial class RegionKit
{
    readonly HashSet<string> _questFightArmed = new(), _questFightSeen = new();
    public readonly List<string> QuestFightsStaged = new();

    void QuestFightTick(Vector3 local)
    {
        foreach (var f in Remiris.Systems.QuestFights.Now())
        {
            // world home (12/16): round the campaign's plaza the campaign plays its own labyrinths and priest hunts
            if (Heart && Remiris.Story.QuestLog.All.TryGetValue(f.Quest, out var q) && q.Kind is "labyrinth" or "priest_hunt") continue;
            float dist = new Vector2(f.X - local.X, f.Z - local.Z).Length();
            if (_questFightSeen.Add(f.Encounter)) _questFightArmed.Add(f.Encounter);   // a step that just came due is live at once
            if (dist > Remiris.Systems.Bounties.StageFar) { _questFightArmed.Add(f.Encounter); continue; }
            if (dist <= Remiris.Systems.Bounties.StageNear && _questFightArmed.Remove(f.Encounter))
            {
                QuestFightsStaged.Add(f.Encounter);
                Remiris.Systems.Bounties.Call(Level, f.Encounter, Level.ToGlobal(new Vector3(f.X, local.Y, f.Z)), Level.Player);
            }
        }
    }
}
