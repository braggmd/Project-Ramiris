using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Story;

namespace Remiris.Tests;

public partial class CoreLoopTest
{
    async Task V75Scene()
    {
        string raw = FileAccess.GetFileAsString("res://data/scenes/prologue_citadel_approach.json");
        var scene = SceneContract.Load(raw);
        var order = new[] { "01", "02", "03", "04a", "05", "06" };
        bool shotOrder = scene.Shots.Count == 6
                         && scene.Shots.Select(s => s.Id.Split('.')[^1]).SequenceEqual(order);
        var beatIds = scene.Beats.Select(b => b.Id).ToList();
        bool once = beatIds.Count == 32 && beatIds.Distinct().Count() == 32
                    && scene.Shots.All(s => s.BeatIds.All(id => scene.Beats.Count(b => b.Id == id && b.ShotId == s.Id) == 1));
        var wound = scene.Beats.First(b => b.Event == "wound_child");
        var wade = scene.Beats.First(b => b.Id == "wade_withdraw");
        bool rules = !wound.SpendsHit && wade.Event == "wade_withdraw_unseen" && !raw.Contains("Wade?")
                     && scene.Shots.Any(s => s.Id.EndsWith("04a") && s.Locked)
                     && scene.TriggerStatus == "GATED" && scene.Requires.Contains(StoryFlags.FestivalAttackSeen)
                     && scene.SkippableOnFirstPlay && scene.InputLock;
        StoryFlags.Clear();
        bool gated = !SceneContract.CanEnter(scene);
        StoryFlags.SeeFestivalAttack();
        bool open = SceneContract.CanEnter(scene);
        StoryFlags.Clear();
        bool tooFew = false, tooMany = false;
        try { SceneContract.Load("{\"schema_version\":2,\"scene_id\":\"x\",\"shots\":[{\"shot_id\":\"a\",\"beats\":[]},{\"shot_id\":\"b\",\"beats\":[]},{\"shot_id\":\"c\",\"beats\":[]}],\"beats\":[],\"trigger\":{\"id\":\"t\",\"status\":\"PLACEHOLDER\"}}"); }
        catch (System.InvalidOperationException) { tooFew = true; }
        try { SceneContract.Load("{\"schema_version\":2,\"scene_id\":\"x\",\"shots\":[{\"shot_id\":\"a\",\"beats\":[]},{\"shot_id\":\"b\",\"beats\":[]},{\"shot_id\":\"c\",\"beats\":[]},{\"shot_id\":\"d\",\"beats\":[]},{\"shot_id\":\"e\",\"beats\":[]},{\"shot_id\":\"f\",\"beats\":[]},{\"shot_id\":\"g\",\"beats\":[]},{\"shot_id\":\"h\",\"beats\":[]},{\"shot_id\":\"i\",\"beats\":[]}],\"beats\":[],\"trigger\":{\"id\":\"t\",\"status\":\"PLACEHOLDER\"}}"); }
        catch (System.InvalidOperationException) { tooMany = true; }
        var lines = SceneContract.LoadLines(FileAccess.GetFileAsString("res://data/scenes/prologue_citadel_approach.lines.json"));
        bool linesOk = lines.Count == 4
                       && lines.Any(l => l.Id.EndsWith("whisper_01") && l.Text == "...Wade?")
                       && lines.Any(l => l.Id.EndsWith("comfort_01") && l.Text.StartsWith("Eyes on me"))
                       && lines.Any(l => l.Id.EndsWith("to_guard_01") && l.Text.Contains("bleeding"))
                       && lines.Any(l => l.Id.EndsWith("line_01") && l.Text.StartsWith("Give 'em here"));
        StoryFlags.Clear();
        int hits = 3;
        int aborted = SceneContract.Abort(scene, hits);
        bool noAbort = aborted == hits && !StoryFlags.Has("katrina_saw_wade");
        int afterPlay = SceneContract.Play(scene, hits);
        var played = StoryFlags.All.OrderBy(s => s).ToArray();
        StoryFlags.Clear();
        int afterSkip = SceneContract.Skip(scene, hits);
        var skipped = StoryFlags.All.OrderBy(s => s).ToArray();
        bool same = afterPlay == hits && afterSkip == hits && played.SequenceEqual(skipped)
                    && played.Contains("katrina_saw_wade") && played.Contains("wade_saved_player") && played.Contains("prologue_path=citadel");
        Check(shotOrder && once && rules && gated && open && tooFew && tooMany && linesOk && noAbort && same,
            "v7.5 S8 The v1 citadel scene keeps six shots in order, 32 beats once, line ids only, and the same flags on play and skip",
            $"order={shotOrder} beats={beatIds.Count} rules={rules} gate={gated}/{open} range={tooFew}/{tooMany} lines={linesOk} flags={string.Join(",", played)} ignored={string.Join(",", scene.IgnoredTopLevel)}", "debug");
        await Frames(1);
    }
}
