using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Shared;

namespace Remiris.Story;

/// <summary>Design audit 12/16, job 8: the campaign opens the Lumen Ring hub (Levels/RingHub.cs) once the player is back
/// from Pyre on the plaza, and keeps it for the rest of the run. It brings the Ring's people and the law with it, the law
/// mild (wanted stops at level 2) unless --law asked for the full one. Its shrine is a rest: health back, a rest.* flag
/// (the companion rest talks and the checkpoint read it) and a save.</summary>
public partial class Campaign
{
    public Remiris.Levels.RingHub Hub { get; private set; }
    /// <summary>Tests: open the hub even off the plaza scene (it is built at the campaign's centre).</summary>
    public static bool HubAnywhere;
    /// <summary>Rest flags this run set (the shrine and the shelter shrine).</summary>
    public int RestsTaken { get; private set; }

    bool HubDue(string route) => (Hub == null || !IsInstanceValid(Hub)) && (Signs() != null || HubAnywhere)
        && FestivalLevel == null && SliceLevel == null && !SliceRoute && (route is not (Act1Route or SliceRingRoute or SliceNextRoute) || Labyrinths.Cleared("pyre"))
        && route is Act1Route or SliceRingRoute or SliceNextRoute or Act2Route or Act3Route or Act4Route or Act5Route;

    void OpenRingHub()
    {
        Hub = Remiris.Levels.RingHub.Open(_root, _kid);
        Hub.Position = Center;
        Hub.Busy = () => Fighting || Talking;
        Hub.SpawnFoe = HubFoe;
        Hub.Prompt = line => { if (Ui != null) Ui.Prompt = line; };
        Hub.Rested = () => { TakeRest("ring_shrine"); Autosave(); };
        RingFolk.Build(_root, Center);   // the Ring's people: witnesses for the law, faces on the plaza
        if (!Law.Enabled) Remiris.Systems.LawDriver.CapLevel = Constants.RingHubLawCap;   // mild unless --law
        if (Law.Current == null) Law.Attach(this, _kid).Notice += line => Ui?.Subtitle(line);
        StoryFlags.Set(FlagHubOpen);
    }
    public const string FlagHubOpen = "hub.ring.open";

    /// <summary>A rest: a fresh rest.&lt;where&gt; flag each time (the companion rest talks fire on it being set).</summary>
    void TakeRest(string where)
    {
        string f = "rest." + where;
        StoryFlags.Clear(f);
        StoryFlags.Set(f);
        RestsTaken++;
    }

    /// <summary>A hub foe: not on the story's enemy list (a story fight never waits on a pack), thrall blows land.</summary>
    EnemyAI HubFoe(string def, Vector3 at)
    {
        var e = EnemyAI.Spawn(_root, def, at, 0f, tag: "hub");
        HookThrallHits(e, def);
        return e;
    }
}
