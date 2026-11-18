using System;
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
        bool shape = scene.SchemaVersion == 2 && scene.SceneId == "prologue_citadel_approach"
                     && scene.SkippableOnFirstPlay && scene.InputLock
                     && scene.Images.Count >= 4 && scene.Images.Count <= 8
                     && scene.TriggerStatus == "PLACEHOLDER"
                     && scene.Images.Any(i => i.Id == "shot_04a" && i.Locked)
                     && scene.Images.Any(i => i.Id == "shot_05" && i.Flash == false)
                     && scene.Beats.Any(b => b.Id == "wade_withdraw" && b.Event == "wade_withdraw_unseen" && b.Flash == false)
                     && !scene.Beats.Any(b => b.Id == "wade_teleport" || b.Event == "teleport_out")
                     && scene.Beats.Any(b => b.Id == "wound_child" && !b.HitCounter)
                     && scene.Beats.Any(b => b.Id == "dog_beast" && b.Count == 1 && b.Actor == "thrall_pack")
                     && scene.Beats.Any(b => b.Id == "child_safe" && b.Yield == false)
                     && scene.Doors.All(d => d.Standing == 0)
                     && scene.Lines.Any(l => l.Id == "whisper_01" && l.Text == "...Wade?")
                     && scene.Lines.Any(l => l.Id == "comfort_01" && l.Text == "Eyes on me. I've got you. See the torches? That's the gate.")
                     && scene.Lines.Any(l => l.Id == "to_guard_01" && l.Text == "This child's bleeding. Take them inside. Now!")
                     && scene.Lines.Any(l => l.Id == "guard.line_01" && l.Text == "Give 'em here. Easy, easy... Medic! We've got a little one!")
                     && scene.Lines.All(l => !string.Equals(l.Status, "DRAFT", StringComparison.OrdinalIgnoreCase) || string.IsNullOrEmpty(l.Text));
        bool tooFew = false, tooMany = false;
        try { SceneContract.Load("{\"schema_version\":2,\"scene_id\":\"x\",\"purpose\":\"placeholder\",\"skippable_on_first_play\":true,\"input_lock\":true,\"trigger\":{\"id\":\"t\",\"status\":\"PLACEHOLDER\"},\"camera\":{\"mode\":\"placeholder\"},\"images\":[{\"id\":\"a\"},{\"id\":\"b\"},{\"id\":\"c\"}]}"); }
        catch (InvalidOperationException) { tooFew = true; }
        try { SceneContract.Load("{\"schema_version\":2,\"scene_id\":\"x\",\"purpose\":\"placeholder\",\"skippable_on_first_play\":true,\"input_lock\":true,\"trigger\":{\"id\":\"t\",\"status\":\"PLACEHOLDER\"},\"camera\":{\"mode\":\"placeholder\"},\"images\":[{\"id\":\"a\"},{\"id\":\"b\"},{\"id\":\"c\"},{\"id\":\"d\"},{\"id\":\"e\"},{\"id\":\"f\"},{\"id\":\"g\"},{\"id\":\"h\"},{\"id\":\"i\"}]}"); }
        catch (InvalidOperationException) { tooMany = true; }
        StoryFlags.Clear();
        int hits = 3;
        int afterPlay = SceneContract.Play(scene, hits);
        var played = StoryFlags.All.OrderBy(s => s).ToArray();
        StoryFlags.Clear();
        int afterSkip = SceneContract.Skip(scene, hits);
        var skipped = StoryFlags.All.OrderBy(s => s).ToArray();
        bool same = afterPlay == hits && afterSkip == hits && played.SequenceEqual(skipped)
                    && played.Contains("katrina_saw_wade") && played.Contains("wade_saved_player") && played.Contains("prologue_path=citadel");
        bool noAttackFlag = !StoryFlags.Has("festival_attack_seen");
        Check(shape && tooFew && tooMany && same && noAttackFlag,
            "v7.5 S8 The citadel approach scene keeps 4 to 8 images, commits the same flags on play and on skip, and a scripted wound does not spend a hit",
            $"shape={shape} range={tooFew}/{tooMany} flags={string.Join(",", played)} hits={afterPlay} attackFlag={noAttackFlag}", "debug");
        await Frames(1);
    }
}
