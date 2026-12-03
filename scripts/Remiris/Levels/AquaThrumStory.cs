using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.Story;

namespace Remiris.Levels;

/// <summary>The Shallows (Aqua, as_*) and Ironroot (Thrum, ic_*) room scripts (story thread, vault 4098ffb: scripts/shallows
/// and scripts/ironroot, PLAY_WHEN.md) on the kits' own events, once each (LevelBeats). The gates, the keepers of the
/// pools and trees, and the way home are the campaign's. Beats for hooks the levels do not report yet (adept wards, the
/// first Binder, waves sweeping or freezing, an off-key answer, glass lanterns) wait for them. [DRAFT - Claude]</summary>
public partial class AquaKit
{
    public LevelBeats Beats { get; private set; }
    int _settledHealed, _settledFinished;

    static bool Party(string who) => StoryFlags.Has($"comp.{who}.state=party") || StoryFlags.Has($"companion.{who}.recruited");

    void StoryTick()
    {
        if (Beats == null) { Beats = new LevelBeats { Name = "AquaBeats", Player = () => P }; AddChild(Beats); }
        foreach (int i in new[] { 1, 2, 3, 4, 6 }) if (Level.Entered.Contains($"aqua_r{i}")) Beats.Play($"as_r{i}");
        if (Level.Entered.Contains("aqua_r5") && Wounded >= 0) Beats.Play(Wounded > 0 ? "as_r5" : "as_r5_empty");
        if (Level.Entered.Contains("aqua_r4") && Party("saiya")) Beats.Play("as_r4_saiya", "Saiya");
        if (Level.States.Contains("a1_crab.healed")) Beats.Play("as_r1_open", "Wall plaque");
        if (Halls != HallStep.Flooded) Beats.Play("as_r2_raise");
        if (Level.States.Contains("a3_face.healed")) Beats.Play("as_r3_healed");
        if (Segments.Any(s => s >= 1f)) Beats.Play("as_r4_clean");
        if (_settledHealed > 0) Beats.Play("as_r5_healed");
        if (_settledFinished > 0) Beats.Play("as_r5_finished");
        // the Drowned Mercy's basins
        if (BasinsCleaned >= 1) Beats.Play("as_mercy_basin");
        if (BasinsCleaned >= 3) Beats.Play("as_mercy_half");
        if (BasinsCleaned >= 5) { StoryFlags.Set("aqua_mercy_cleansed"); Beats.Play("as_mercy_clean"); }
    }

    void NoteSettled(bool healed) { if (healed) _settledHealed++; else _settledFinished++; }
}

public partial class ThrumKit
{
    public LevelBeats Beats { get; private set; }

    static bool Party(string who) => StoryFlags.Has($"comp.{who}.state=party") || StoryFlags.Has($"companion.{who}.recruited");

    void StoryTick()
    {
        if (Beats == null) { Beats = new LevelBeats { Name = "ThrumBeats", Player = () => P }; AddChild(Beats); }
        for (int i = 1; i <= 6; i++) if (Level.Entered.Contains($"thrum_r{i}")) Beats.Play($"ic_r{i}");
        if (Level.Entered.Contains("thrum_r2") && Party("kaelin")) Beats.Play("ic_r2_kaelin", "Kaelin");
        if (Level.Entered.Contains("thrum_r3") && Party("lirael")) Beats.Play("ic_r3_lirael", "Lirael");
        if (Level.Entered.Contains("thrum_r5") && Party("saiya")) Beats.Play("ic_r5_saiya", "Saiya");
        if (Level.Entered.Contains("thrum_r2") && Hum > 0f) Beats.Play("ic_r2_pulse");
        if (Level.States.Contains("t4_wall.open") && StoryFlags.Has("power.pyre")) Beats.Play("ic_r4_burn");
        if (Level.Entered.Contains("thrum_r6") && Level.Data.Keeper != null)
        {
            bool gave = StoryFlags.Has("thrum_gift_item") || StoryFlags.Has("thrum_gift_charge") || StoryFlags.Has("thrum_gift_health");
            if (Level.Arena != null && (Level.Arena.Centre - (P?.GlobalPosition ?? Level.Arena.Centre + Vector3.One * 999f)).Length() < Level.Data.Keeper.Radius + 8f)
                Beats.Play(gave ? "ic_r6_back" : "ic_r6_none");
        }
    }
}
