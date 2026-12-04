using Godot;
using Remiris.Shared;

namespace Remiris.AI;

/// <summary>v9 AI (12/04): the foe's side of the group layer (<see cref="Squads"/>): shouting a sighting to its kin,
/// hearing a shout, reading a fallen kin's body, and the leaderless pack's slack moment.</summary>
public partial class EnemyAI
{
    /// <summary>Seconds left standing slack (strings gone loose after its Warden died). Shown as "slack".</summary>
    public float SlackT { get; private set; }
    public int Callouts { get; private set; }
    public int CalloutsCut { get; private set; }
    public int CalloutsHeard { get; private set; }
    public int CorpsesFound { get; private set; }
    float _calloutT = -1f;
    Vector3 _calloutAt;
    bool _wasHunting;

    /// <summary>The strings go loose: it stands, open, for <paramref name="seconds"/>.</summary>
    public void GoSlack(float seconds)
    {
        if (State == AiState.Dead || seconds <= 0f) return;
        SlackT = Mathf.Max(SlackT, seconds);
        StunFor(seconds);
        _calloutT = -1f;
    }

    /// <summary>A kin's shout: it comes looking where the shout said, at once (no slow build of awareness).</summary>
    public void HearCallout(Vector3 at)
    {
        if (State is AiState.Dead or AiState.Stunned or AiState.Staggered || Dormant) return;
        if (State is AiState.Chase or AiState.Circle or AiState.Approach or AiState.Windup or AiState.Strike or AiState.Recover) return;
        CalloutsHeard++;
        Sense.Awareness = Mathf.Max(Sense.Awareness, 0.9f);
        Sense.LastKnown = at; Sense.HasLastKnown = true;
        _moveTarget = at;
        Enter(AiState.Search);
    }

    /// <summary>It sees a fallen kin: it goes to the body, wary, and (if it has a mind) shouts it.</summary>
    public void FindCorpse(Vector3 at)
    {
        if (State is AiState.Dead or AiState.Stunned or AiState.Staggered || Dormant) return;
        CorpsesFound++;
        Sense.Awareness = Mathf.Max(Sense.Awareness, 0.6f);
        Sense.LastKnown = at; Sense.HasLastKnown = true;
        _moveTarget = at;
        Enter(AiState.Search);
        if (Factions.Minded(this)) { _calloutAt = at; _calloutT = Constants.AiCalloutDelay; }
    }

    /// <summary>Called once a frame by <see cref="Squads.Frame"/>.</summary>
    internal void SquadTick(float d)
    {
        if (SlackT > 0f) SlackT = Mathf.Max(0f, SlackT - d);
        bool hunting = State is AiState.Chase or AiState.Circle or AiState.Approach or AiState.Windup or AiState.Strike or AiState.Recover;
        // a minded foe that has just spotted its prey winds up a shout; a mindless one keeps its find to itself
        if (hunting && !_wasHunting && Factions.Minded(this) && Sense.HasLastKnown && _calloutT < 0f)
        { _calloutAt = Sense.LastKnown; _calloutT = Constants.AiCalloutDelay; }
        _wasHunting = hunting;
        if (_calloutT < 0f) return;
        if (State is AiState.Dead or AiState.Stunned or AiState.Staggered || Health == null || Health.IsDead)
        { _calloutT = -1f; CalloutsCut++; return; }   // cut down or stunned mid-shout: nobody hears
        _calloutT -= d;
        if (_calloutT > 0f) return;
        _calloutT = -1f;
        Callouts++;
        Squads.Callout(this, _calloutAt);
    }
}
