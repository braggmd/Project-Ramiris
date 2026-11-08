using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Tuning;
using Remiris.UI;

namespace Remiris.Tests;

public partial class CoreLoopTest
{
    async Task V72F3Checks()
    {
        string suiteRoot = LiveTuning.DocumentsRootOverride;
        string root = Path.Combine(Path.GetTempPath(), "remiris-f3-dedicated");
        if (Directory.Exists(root)) Directory.Delete(root, true);
        LiveTuning.DocumentsRootOverride = root;
        LiveTuning.LegacyPresetDirOverride = Path.Combine(root, "no-legacy");
        Directory.CreateDirectory(LiveTuning.LegacyPresetDirOverride);
        LiveTuning.ResetChoiceRestoreForTests();
        float parry = LiveTuning.Get("combat.parry_window");
        try
        {
            await F3RegistryAndTags();
            await F3PresetFiles(parry);
            F3AbPreserved();
            await F3Chords();
        }
        finally
        {
            LiveTuning.UnregisterForTests("test.f3_probe");
            LiveTuning.ResetToDefaults("reset");
            LiveTuning.DocumentsRootOverride = suiteRoot;
            LiveTuning.LegacyPresetDirOverride = "";
            LiveTuning.ResetChoiceRestoreForTests();
            if (P.DebugMenuOpen) P.ToggleDebugMenu();
            if (P.TuningOpen) P.TuningUi.Close();
            ReleaseAll();
            await JoyButton(Godot.JoyButton.LeftShoulder, false);
            await JoyButton(Godot.JoyButton.RightShoulder, false);
            await JoyButton(Godot.JoyButton.LeftStick, false);
            await JoyButton(Godot.JoyButton.RightStick, false);
        }
    }

    async Task F3RegistryAndTags()
    {
        string problems = LiveTuning.ValidateRegistry();
        bool badKey = !LiveTuning.TryRegister("", "F3 Probe", "Probe", "u", 1f, 0f, 2f, 0.1f, out _);
        bool badRange = !LiveTuning.TryRegister("test.f3_bad", "F3 Probe", "Probe", "u", 1f, 5f, 1f, 0.1f, out _);
        bool added = LiveTuning.TryRegister("test.f3_probe", "F3 Probe", "Probe row", "u", 1f, 0f, 2f, 0.1f, out var addErr);
        P.TuningUi.Open();
        await Frames(2);
        P.TuningUi.ClearAllTags();
        P.TuningUi.ToggleTag("F3 Probe", true);
        bool probeRow = P.TuningUi.VisibleRowKeys.Contains("test.f3_probe") && P.TuningUi.TagHighlighted("F3 Probe");
        P.TuningUi.ClearAllTags();
        bool none = !P.TuningUi.VisibleRowKeys.Any() && !P.TuningUi.TagHighlighted("Combat");
        P.TuningUi.ToggleTag("Combat", true);
        P.TuningUi.ToggleTag("Movement", true);
        var cats = P.TuningUi.VisibleRowKeys.Select(k => LiveTuning.Meta(k).Category).Distinct().ToList();
        bool union = P.TuningUi.TagHighlighted("Combat") && P.TuningUi.TagHighlighted("Movement") && !P.TuningUi.TagHighlighted("Stamina")
                     && cats.Count == 2 && cats.Contains("Combat") && cats.Contains("Movement")
                     && P.TuningUi.VisibleRowKeys.Any(k => LiveTuning.Meta(k).Category == "Combat")
                     && P.TuningUi.VisibleRowKeys.Any(k => LiveTuning.Meta(k).Category == "Movement");
        P.TuningUi.SelectAllTags();
        bool all = LiveTuning.Categories.All(P.TuningUi.TagHighlighted) && P.TuningUi.VisibleRowKeys.Count() == LiveTuning.All.Count();
        bool fields = P.TuningUi.TagNameField != null && P.TuningUi.TuningNameField != null;
        Check(problems == "" && badKey && badRange && added && addErr == "" && probeRow && none && union && all && fields,
            "v7.2 F3 rows come from the tuning registry. Selected tags stay highlighted and the rows are the union of those groups",
            $"problems='{problems}' bad={badKey}/{badRange} added={added} probe={probeRow} none={none} union={union} all={all} fields={fields}", "debug");
    }

    async Task F3PresetFiles(float parry)
    {
        LiveTuning.EnsurePresetFolders();
        bool folders = Directory.Exists(LiveTuning.TagGroupFolder) && Directory.Exists(LiveTuning.TuningPresetFolder);
        bool emptyLists = LiveTuning.ListTagGroups().Count == 0 && LiveTuning.ListTuningPresets().Count == 0;
        var blank = LiveTuning.SaveTagGroupNew("   ", new[] { "Combat" });
        var slash = LiveTuning.SaveTagGroupNew("a/b", new[] { "Combat" });
        var dots = LiveTuning.SaveTagGroupNew("../nope", new[] { "Combat" });
        var savedTags = LiveTuning.SaveTagGroupNew("Course Tags", new[] { "Combat", "Movement" });
        var again = LiveTuning.SaveTagGroupNew("Course Tags", new[] { "Stamina" });
        string tagPath = Path.Combine(LiveTuning.TagGroupFolder, "Course Tags.json");
        string tagBytes = File.Exists(tagPath) ? File.ReadAllText(tagPath) : "";
        bool tagFile = tagBytes.Contains("f3-tag-group") && tagBytes.Contains("Combat") && !tagBytes.Contains("combat.parry_window");
        bool loadedTags = LiveTuning.LoadTagGroup("Course Tags", out var tags) && tags.Contains("Combat") && tags.Contains("Movement") && !tags.Contains("Stamina");
        LiveTuning.Set("combat.parry_window", 0.22f, "menu");
        var savedValues = LiveTuning.SaveTuningPresetNew("Yard Values");
        LiveTuning.Reset("combat.parry_window");
        bool loadedValues = LiveTuning.LoadTuningPreset("Yard Values") && Mathf.IsEqualApprox(LiveTuning.Get("combat.parry_window"), 0.22f);
        bool lists = LiveTuning.ListTagGroups().Contains("Course Tags") && !LiveTuning.ListTagGroups().Contains("Yard Values")
                     && LiveTuning.ListTuningPresets().Contains("Yard Values") && !LiveTuning.ListTuningPresets().Contains("Course Tags");
        File.Copy(tagPath, Path.Combine(LiveTuning.TuningPresetFolder, "Course Tags.json"), true);
        bool isolated = !LiveTuning.ListTuningPresets().Contains("Course Tags") && !LiveTuning.LoadTuningPreset("Course Tags")
                        && Mathf.IsEqualApprox(LiveTuning.Get("combat.parry_window"), 0.22f);
        File.WriteAllText(Path.Combine(LiveTuning.TuningPresetFolder, "Broken.json"), "{{{{");
        float beforeBad = LiveTuning.Get("combat.parry_window");
        bool skipped = !LiveTuning.ListTuningPresets().Contains("Broken") && !LiveTuning.LoadTuningPreset("Broken")
                       && Mathf.IsEqualApprox(LiveTuning.Get("combat.parry_window"), beforeBad);
        P.TuningUi.RefreshPresetLists();
        await Frames(1);
        bool shown = P.TuningUi.ListsPreset("Course Tags", true) && P.TuningUi.ListsPreset("Yard Values", false)
                     && !P.TuningUi.ListsPreset("Yard Values", true);
        LiveTuning.Set("combat.parry_window", 0.11f, "menu");
        LiveTuning.ResetChoiceRestoreForTests();
        LiveTuning.RestoreSavedChoices(out var restoredTuning, out var restoredTags);
        bool restart = restoredTuning == "Yard Values" && Mathf.IsEqualApprox(LiveTuning.Get("combat.parry_window"), 0.22f)
                       && restoredTags != null && restoredTags.Contains("Combat") && restoredTags.Contains("Movement");
        string presetDir = LiveTuning.TuningPresetFolder;
        var info = new DirectoryInfo(presetDir);
        info.Attributes |= FileAttributes.ReadOnly;
        foreach (var f in info.GetFiles()) f.Attributes |= FileAttributes.ReadOnly;
        var io = LiveTuning.SaveTuningPresetNew("Io Block");
        foreach (var f in info.GetFiles()) f.Attributes &= ~FileAttributes.ReadOnly;
        info.Attributes &= ~FileAttributes.ReadOnly;
        bool ioOk = io == LiveTuning.PresetSaveResult.IoError || io == LiveTuning.PresetSaveResult.Exists;
        // A read-only directory still allows a new name on some filesystems. Force the failure by replacing the folder with a file.
        if (!ioOk)
        {
            Directory.Delete(presetDir, true);
            File.WriteAllText(presetDir, "not a directory");
            io = LiveTuning.SaveTuningPresetNew("Io Block");
            File.Delete(presetDir);
            ioOk = io == LiveTuning.PresetSaveResult.IoError;
        }
        Check(folders && emptyLists && blank == LiveTuning.PresetSaveResult.EmptyName && slash == LiveTuning.PresetSaveResult.InvalidName
              && dots == LiveTuning.PresetSaveResult.InvalidName && savedTags == LiveTuning.PresetSaveResult.Saved
              && again == LiveTuning.PresetSaveResult.Exists && tagFile && loadedTags && savedValues == LiveTuning.PresetSaveResult.Saved
              && loadedValues && lists && isolated && skipped && shown && restart && ioOk,
            "v7.2 F3 tag groups and tuning presets are separate files. Blank, unsafe, and duplicate names are refused. A bad file is skipped, and the last choice comes back",
            $"folders={folders} empty={emptyLists} names={blank}/{slash}/{dots}/{again} files={tagFile}/{loadedTags}/{loadedValues} lists={lists} isolated={isolated} bad={skipped} shown={shown} restart={restart} io={io}", "debug");
        LiveTuning.Set("combat.parry_window", parry, "reset");
    }

    void F3AbPreserved()
    {
        int filesBefore = Directory.Exists(LiveTuning.TuningPresetFolder) ? Directory.GetFiles(LiveTuning.TuningPresetFolder, "*.json").Length : 0;
        LiveTuning.Reset("combat.parry_window");
        LiveTuning.Set("combat.parry_window", 0.18f, "menu");
        LiveTuning.CaptureAb(false);
        bool captureKeeps = Mathf.IsEqualApprox(LiveTuning.Get("combat.parry_window"), 0.18f);
        LiveTuning.Set("combat.parry_window", 0.30f, "menu");
        LiveTuning.CaptureAb(true);
        bool captureBKeeps = Mathf.IsEqualApprox(LiveTuning.Get("combat.parry_window"), 0.30f);
        LiveTuning.ToggleAb();
        bool toB = LiveTuning.AbOnB && Mathf.IsEqualApprox(LiveTuning.Get("combat.parry_window"), 0.30f);
        LiveTuning.ToggleAb();
        bool toA = !LiveTuning.AbOnB && Mathf.IsEqualApprox(LiveTuning.Get("combat.parry_window"), 0.18f);
        int filesAfter = Directory.Exists(LiveTuning.TuningPresetFolder) ? Directory.GetFiles(LiveTuning.TuningPresetFolder, "*.json").Length : 0;
        Check(captureKeeps && captureBKeeps && toB && toA && filesBefore == filesAfter,
            "v7.2 Capture A, Capture B, and A/B toggle still swap the two session snapshots and do not write a file",
            $"keep={captureKeeps}/{captureBKeeps} toB={toB} toA={toA} files={filesBefore}->{filesAfter}", "debug");
        LiveTuning.Reset("combat.parry_window");
    }

    async Task F3Chords()
    {
        if (P.DebugMenuOpen) P.ToggleDebugMenu();
        if (P.TuningOpen) P.TuningUi.Close();
        await Frames(2);
        int parries = P.ParryTaps;
        bool locked0 = P.Lock.Locked;
        await JoyButton(Godot.JoyButton.LeftShoulder, true);
        await JoyButton(Godot.JoyButton.RightShoulder, true);
        await JoyButton(Godot.JoyButton.LeftStick, true);
        bool f2 = P.DebugMenuOpen && !P.TuningOpen && !P.Sprinting && P.ParryTaps == parries && !P.Lock.Locked
                  && (P.Hud.Picker == null || !P.Hud.Picker.IsOpen);
        await Frames(12);
        bool held = P.DebugMenuOpen;
        await JoyButton(Godot.JoyButton.LeftStick, false);
        await JoyButton(Godot.JoyButton.RightShoulder, false);
        await JoyButton(Godot.JoyButton.LeftShoulder, false);
        await Frames(4);
        bool released = P.DebugMenuOpen && !P.Sprinting && P.ParryTaps == parries && P.Lock.Locked == locked0;
        if (P.DebugMenuOpen) P.ToggleDebugMenu();
        await Frames(2);
        await JoyButton(Godot.JoyButton.LeftShoulder, true);
        await JoyButton(Godot.JoyButton.RightShoulder, true);
        await JoyButton(Godot.JoyButton.RightStick, true);
        bool f3 = P.TuningOpen && P.TuningUi.PowersMode && !P.DebugMenuOpen && !P.Lock.Locked && P.ParryTaps == parries;
        await JoyButton(Godot.JoyButton.RightStick, false);
        await JoyButton(Godot.JoyButton.RightShoulder, false);
        await JoyButton(Godot.JoyButton.LeftShoulder, false);
        await Frames(2);
        P.TuningUi.TagNameField.GrabFocus();
        await Frames(2);
        var pos = P.GlobalPosition;
        Input.ActionPress(Remiris.Core.InputActions.MoveForward);
        Input.ActionPress(Remiris.Core.InputActions.HandLeft);
        await JoyButton(Godot.JoyButton.LeftShoulder, true);
        await JoyButton(Godot.JoyButton.RightShoulder, true);
        await JoyButton(Godot.JoyButton.LeftStick, true);
        await Frames(4);
        bool quiet = P.GlobalPosition.DistanceTo(pos) < 0.08f && !P.Caster.IsCharging && !P.DebugMenuOpen && P.TuningOpen;
        Input.ActionRelease(Remiris.Core.InputActions.MoveForward);
        Input.ActionRelease(Remiris.Core.InputActions.HandLeft);
        await JoyButton(Godot.JoyButton.LeftStick, false);
        await JoyButton(Godot.JoyButton.RightShoulder, false);
        await JoyButton(Godot.JoyButton.LeftShoulder, false);
        if (P.TuningOpen) P.TuningUi.Close();
        if (P.DebugMenuOpen) P.ToggleDebugMenu();
        Check(f2 && held && released && f3 && quiet,
            "v7.2 L1+R1+L3 opens the debug menu and L1+R1+R3 opens tuning, once per press. The chord does not sprint, parry, or lock on, and a text field does not take gameplay input",
            $"f2={f2} held={held} release={released} f3={f3} quiet={quiet} parries={P.ParryTaps - parries}", "input");
    }
}
