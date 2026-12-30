using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Systems;

namespace Remiris.Levels;

/// <summary>[DRAFT - Claude] quests thread 12/04 (v10 silent content): the speakers for the written-but-silent talks.
///   Quest talks (Systems/TalkSpots): one speaker per quest or faction group, in its district of the city or at its map
///   place; walking up plays the group's talk that is ready now. Shown only while one of its talks is ready.
///   City works people (Systems/CityWorks.Spots): the clerk of works and the eight petitioners stand in their districts and
///   say whatever CityWorks.TalkOf has for them now; while they stand here CityWorks hands no talks on arrival (WalkUp).</summary>
public partial class RegionKit
{
    /// <summary>Speakers placed by talk group (quest talks) and by work id (city works people), for tests and art.</summary>
    public readonly Dictionary<string, Spot> TalkGroups = new(), WorksPeople = new();
    static readonly StandardMaterial3D QuestSpeakerMat = Mat("#B89868", 0.15f), WorksSpeakerMat = Mat("#7A8AA8", 0.15f);

    /// <summary>A map point (overworld x,z) or a city district's centre as a world position. Districts use the city the
    /// kit built (CityDistricts) so speakers stand among its houses.</summary>
    Vector3? TalkPlace(string at, float dx, float dz)
    {
        if (CityDistricts.TryGetValue(at, out var c)) return c + Level.GlobalBasis * new Vector3(dx, 0f, dz);
        if (CityRadius > 0f && TalkSpots.InCity(at)) return null;   // a district this city has no ring spot for
        return TalkSpots.PlaceAt(at) is { } p ? W(p.x + dx, p.z + dz) : null;
    }

    void PlaceTalkSpots()
    {
        foreach (var e in TalkSpots.Entries())
        {
            if (TalkPlace(e.At, e.Dx, e.Dz) is not { } at) continue;
            var entry = e;
            var s = new Spot { Id = "talk_" + e.Talk, Talk = e.Talk, Speaker = e.Who == "Narration" ? "" : e.Who, At = at, Open = () => TalkSpots.Ready(entry) };
            if (TalkGroups.TryGetValue(e.Group, out var first)) s.Body = first.Body;
            else
            {
                s.Body = Block("Speaker_" + e.Group, at + Vector3.Up * 0.9f, new Vector3(0.6f, 1.8f, 0.6f), QuestSpeakerMat, false);
                s.Body.Visible = false;
                TalkGroups[e.Group] = s;
            }
            Talker(s.Body, e.Who, e.At, e.Group);
            Spots.Add(s);
        }
        if (CityDistricts.Count == 0) return;
        foreach (var w in CityWorks.Spots())
        {
            string district = w.Work == "clerk" ? CityWorks.Hall : CityWorks.Get(w.Work)?.District ?? "";
            if (!CityDistricts.TryGetValue(district, out var c)) continue;
            var at = c + Level.GlobalBasis * new Vector3(w.X, 0f, w.Z);
            string who = w.Work;
            var s = new Spot { Id = "works_" + who, Speaker = w.Who, At = at, TalkNow = () => CityWorks.TalkOf(who) };
            s.Body = Block("Works_" + who, at + Vector3.Up * 0.9f, new Vector3(0.6f, 1.8f, 0.6f), WorksSpeakerMat, false);
            s.Body.Visible = false;
            Talker(s.Body, w.Who, district, "works_" + who);
            WorksPeople[who] = s;
            Spots.Add(s);
        }
        CityWorks.WalkUp = true;
        TreeExiting += () => CityWorks.WalkUp = false;
    }
}
