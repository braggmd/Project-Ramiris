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

    async Task F3PadNav()
    {
        ReleaseAll();
        await Stick(Godot.JoyAxis.RightX, 0f);
        await Stick(Godot.JoyAxis.RightY, 0f);
        if (P.DebugMenuOpen) P.ToggleDebugMenu();
        if (!P.TuningOpen) P.TuningUi.Open();
        await Frames(4);
        var ui = P.TuningUi;
        var pos = P.GlobalPosition;
        float yaw = P.Rotation.Y;
        int casts = P.Caster.CastsFired;
        bool started = ui.PadInHeader && ui.PadHeaderText == "Save" && ui.PadHeaderCount > 8 && ui.PadRowCount > 12;
        await JoyButton(Godot.JoyButton.LeftShoulder, true);
        await JoyButton(Godot.JoyButton.LeftShoulder, false);
        bool toList = ui.PadInList && ui.PadRowIndex == 0 && P.TuningOpen && (P.Hud.Picker == null || !P.Hud.Picker.IsOpen);
        await JoyButton(Godot.JoyButton.LeftShoulder, true);
        await JoyButton(Godot.JoyButton.LeftShoulder, false);
        bool toHeader = ui.PadInHeader && ui.PadHeaderIndex == 0;
        await JoyButton(Godot.JoyButton.LeftShoulder, true);
        await JoyButton(Godot.JoyButton.LeftShoulder, false);
        await Stick(Godot.JoyAxis.RightY, -1f);
        await Stick(Godot.JoyAxis.RightY, 0f);
        bool upLeaves = ui.PadInHeader && ui.PadHeaderIndex == ui.PadHeaderCount - 1;
        await Stick(Godot.JoyAxis.RightY, 1f);
        await Stick(Godot.JoyAxis.RightY, 0f);
        bool downEnters = ui.PadInList && ui.PadRowIndex == 0;
        await Stick(Godot.JoyAxis.RightY, 1f);
        await Stick(Godot.JoyAxis.RightY, 0f);
        bool downRow = ui.PadInList && ui.PadRowIndex == 1;
        await Stick(Godot.JoyAxis.RightY, -1f);
        await Stick(Godot.JoyAxis.RightY, 0f);
        bool upRow = ui.PadRowIndex == 0;
        string key = ui.PadRowKey;
        var meta = LiveTuning.Meta(key);
        float start = LiveTuning.Get(key);
        await Stick(Godot.JoyAxis.RightX, 1f);
        await Stick(Godot.JoyAxis.RightX, 0f);
        float steppedTo = Mathf.Clamp(start + meta.Step, meta.Min, meta.Max);
        bool stepped = Mathf.IsEqualApprox(LiveTuning.Get(key), steppedTo);
        LiveTuning.Set(key, meta.Max, "menu");
        await Frames(1);
        await Stick(Godot.JoyAxis.RightX, 1f);
        await Stick(Godot.JoyAxis.RightX, 0f);
        bool hi = Mathf.IsEqualApprox(LiveTuning.Get(key), meta.Max);
        LiveTuning.Set(key, meta.Min, "menu");
        await Frames(1);
        await Stick(Godot.JoyAxis.RightX, -1f);
        await Stick(Godot.JoyAxis.RightX, 0f);
        bool lo = Mathf.IsEqualApprox(LiveTuning.Get(key), meta.Min);
        LiveTuning.Set(key, start, "menu");
        await Frames(1);
        Input.ParseInputEvent(new InputEventJoypadMotion { Axis = Godot.JoyAxis.RightX, AxisValue = 1f, Device = 0 });
        await Frames(36);
        Input.ParseInputEvent(new InputEventJoypadMotion { Axis = Godot.JoyAxis.RightX, AxisValue = 0f, Device = 0 });
        await Frames(2);
        float held = LiveTuning.Get(key);
        bool repeated = held > start + meta.Step + 0.0001f && held <= meta.Max + 0.0001f;
        await JoyButton(Godot.JoyButton.X, true);
        bool reset = Mathf.IsEqualApprox(LiveTuning.Get(key), meta.Default);
        await JoyButton(Godot.JoyButton.X, false);
        Input.ParseInputEvent(new InputEventAction { Action = "ui_down", Pressed = true });
        await Frames(2);
        Input.ParseInputEvent(new InputEventAction { Action = "ui_down", Pressed = false });
        await Frames(1);
        bool keyDown = ui.PadInList && ui.PadRowIndex == 1;
        int before = ui.PadRowIndex;
        int scrollBefore = ui.PadListScroll;
        for (int i = 0; i < 18; i++)
        {
            await Stick(Godot.JoyAxis.RightY, 1f);
            await Stick(Godot.JoyAxis.RightY, 0f);
        }
        await Frames(3);
        bool view = ui.PadRowInView;
        int scrollAfter = ui.PadListScroll;
        int rowAfter = ui.PadRowIndex;
        bool scrolled = rowAfter == before + 18 && (scrollAfter > scrollBefore || view) && view;
        bool quiet = P.GlobalPosition.DistanceTo(pos) < 0.08f
                     && Mathf.Abs(Mathf.AngleDifference(P.Rotation.Y, yaw)) < 0.03f
                     && P.Caster.CastsFired == casts && !P.Caster.IsCharging
                     && P.TuningOpen && !P.DebugMenuOpen && (P.Hud.Picker == null || !P.Hud.Picker.IsOpen);
        LiveTuning.Reset(key, "reset");
        if (P.TuningOpen) P.TuningUi.Close();
        await Stick(Godot.JoyAxis.RightX, 0f);
        await Stick(Godot.JoyAxis.RightY, 0f);
        Check(started && toList && toHeader && upLeaves && downEnters && downRow && upRow && stepped && hi && lo && repeated && reset && keyDown && scrolled && quiet,
            "v7.4 F3 controller: L1 switches the header and the list, right stick moves the row and steps its value, Square resets it, and gameplay stays blocked",
            $"start={started} list={toList} header={toHeader} up={upLeaves} down={downEnters} row={downRow}/{upRow} step={stepped} clamp={hi}/{lo} hold={repeated} ({start:0.###}->{held:0.###}) reset={reset} key={keyDown} scroll={scrolled} (idx {before}->{rowAfter} scroll {scrollBefore}->{scrollAfter} view={view}) quiet={quiet}", "input");
    }

    async Task Stick(Godot.JoyAxis axis, float value)
    {
        Input.ParseInputEvent(new InputEventJoypadMotion { Axis = axis, AxisValue = value, Device = 0 });
        await Frames(2);
    }
}
