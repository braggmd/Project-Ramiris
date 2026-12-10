using System.Threading.Tasks;
using Godot;
using Remiris.Characters;
using Remiris.Core;
using Remiris.Shared;

namespace Remiris.Story;

/// <summary>v10 job 5 (12/10, Claude DRAFT; Oriid's defeat canon 12/06, vault Claude/plan/Genre_and_gameplay_v3.md
/// "The first death, by origin"): after the attack begins, the Cult intercepts the child, differently by origin (family:
/// the plaza where the parents wait; orphan: the shelter yard; escaped: the slavers in the alley). Corruption climbs the
/// arm; a white flash fills the screen before it reaches the heart, so the stone is never seen; a short talk with a
/// light that has no face and no name; the child wakes where they fell. Lines live in data/dialogue/pro_first_*.json.
/// Spoiler rule: nothing names her or says the child came back.
/// The beat comes after the cascade (FirstDeathCue) or on reaching the hooded alley, whichever is first, once a save.</summary>
public partial class Campaign
{
    public const string FlagFirstDeath = "prologue.first_death";
    /// <summary>The course event that cues the interception (the cascade's run east, about 0:16 on the slice script).</summary>
    public const string FirstDeathCue = "course.fest.cascade.east";
    const string FirstDeathFallbackBeat = "hooded_alley";
    bool _firstDeathDue;
    /// <summary>Tests: the talks the first death played, in order.</summary>
    public readonly System.Collections.Generic.List<string> FirstDeathTalks = new();
    /// <summary>Tests: the child was stone while the screen was white.</summary>
    public bool FirstDeathWasStone { get; private set; }

    void WireFirstDeath(Remiris.Levels.FestivalCourse course)
    {
        course.CourseEvent += (ev, _, _) => { if (ev == FirstDeathCue) CueFirstDeath(); };
        course.BeatReached += id => { if (id == FirstDeathFallbackBeat) CueFirstDeath(); };
    }

    void CueFirstDeath() { if (!StoryFlags.Has(FlagFirstDeath)) _firstDeathDue = true; }

    async Task FirstDeath(int g)
    {
        _firstDeathDue = false;
        if (StoryFlags.Has(FlagFirstDeath) || _kid == null) return;
        StoryFlags.Set(FlagFirstDeath);
        string origin = WorldState.Get("origin");
        if (origin is not ("family" or "orphan" or "escaped")) origin = "family";
        _kid.CutsceneLock = true;
        var fell = _kid.GlobalPosition; float yaw = _kid.Rotation.Y;
        await Talk(g, "pro_first_death_" + origin);
        // the flash, before the corruption reaches the heart: the stone sets behind the white
        var wash = WhiteWash();
        var tw = wash.CreateTween();
        tw.TweenProperty(wash.GetChild<ColorRect>(0), "color:a", 1f, Constants.FirstDeathFlashSeconds);
        for (float t = 0f; t < Constants.FirstDeathFlashSeconds && Alive(g); t += (float)GetProcessDeltaTime()) await Frame();
        Petrify.Stone(_kid, true, null, _kid.Cam);
        FirstDeathWasStone = Petrify.IsStone(_kid);
        await Talk(g, origin == "escaped" ? "pro_first_light_escaped" : "pro_first_light");
        // the wake: flesh again, where they fell, as if nothing happened
        if (IsInstanceValid(_kid)) _kid.RespawnAt(fell, yaw);
        if (IsInstanceValid(wash))
        {
            var o = wash.CreateTween();
            o.TweenProperty(wash.GetChild<ColorRect>(0), "color:a", 0f, Constants.FirstDeathWakeSeconds);
            o.TweenCallback(Callable.From(wash.QueueFree));
        }
        await Talk(g, "pro_first_wake");
        if (IsInstanceValid(_kid)) _kid.CutsceneLock = false;
    }

    async Task Talk(int g, string id)
    {
        FirstDeathTalks.Add(id);
        if (Alive(g) && FileAccess.FileExists(Dialogue.Folder + id + ".json")) await Scene(g, id, "");
    }

    /// <summary>A full-screen white under the story cards (StoryUi is layer 41).</summary>
    CanvasLayer WhiteWash()
    {
        var layer = new CanvasLayer { Name = "FirstDeathWash", Layer = 40 };
        var rect = new ColorRect { Color = new Color(1f, 0.98f, 0.94f, 0f), MouseFilter = Control.MouseFilterEnum.Ignore };
        rect.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        layer.AddChild(rect);
        AddChild(layer);
        return layer;
    }
}
