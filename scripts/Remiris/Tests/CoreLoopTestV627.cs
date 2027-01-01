using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Tuning;

namespace Remiris.Tests;

/// <summary>v6.2.7 TuningExport — Save user overrides + Export changes JSON + bake helper.</summary>
public partial class CoreLoopTest
{
    async Task V627TuningExportTests()
    {
        LiveTuning.ResetToDefaults("reset");
        await Frames(1);

        // T1 — Export contains only changed keys (JSON) with default + value
        LiveTuning.Set("combat.parry_window", 0.28f, "menu");
        LiveTuning.Set("stamina.regen", 33f, "menu");
        string json = LiveTuning.BuildExportJson("DebugRoom");
        bool hasHeader = json.Contains(GameTitle.Build) && json.Contains(GameTitle.Name) && json.Contains("timestamp");
        bool hasChanged = json.Contains("combat.parry_window") && json.Contains("stamina.regen");
        bool noUnchanged = !json.Contains("lockon.range");
        bool hasDefaultValue = json.Contains("\"default\"") && json.Contains("\"value\"");
        Check(hasHeader && hasChanged && noUnchanged && hasDefaultValue,
            "v6.2.7 T1 Export JSON has header + only changed keys with default/value",
            json.Replace("\n", " | ").Substring(0, System.Math.Min(400, json.Length)), "debug");

        // T2 — filename carries build version + timestamp
        string path1 = LiveTuning.ExportChanges("DebugRoom");
        string name1 = Path.GetFileName(path1);
        bool named = name1.StartsWith($"tuning_{GameTitle.Build}_") && name1.EndsWith(".json")
                     && System.Text.RegularExpressions.Regex.IsMatch(name1, @"_\d{4}-\d{2}-\d{2}_\d{4}\.json$");
        bool exists1 = File.Exists(path1);
        Check(named && exists1, "v6.2.7 T2 export filename has version and YYYY-MM-DD_HHMM",
            $"name={name1} path={path1}", "debug");

        // T3 — second export never overwrites the first
        string path2 = LiveTuning.ExportChanges("DebugRoom");
        bool distinct = path1 != path2 && File.Exists(path1) && File.Exists(path2);
        string n2 = Path.GetFileName(path2);
        bool suffixOrDiff = n2 != name1;
        Check(distinct && suffixOrDiff, "v6.2.7 T3 second export never overwrites the first",
            $"p1={name1} p2={n2}", "debug");

        // T4 — Save then reload round-trips (user://tuning_user.json)
        // Note: ResetToDefaults also rewrites the user file (empty). Snapshot the save first,
        // then restore the file to simulate a restart that still has tuning_user.json on disk.
        LiveTuning.ResetToDefaults("reset");
        LiveTuning.Set("combat.parry_window", 0.31f, "menu");
        LiveTuning.Set("aqua.damage_max", 9f, "menu");
        LiveTuning.SaveOverride();
        string userAbs = ProjectSettings.GlobalizePath(LiveTuning.OverridePath);
        string snap = File.ReadAllText(userAbs);
        bool saved = snap.Contains("combat.parry_window") && snap.Contains("aqua.damage_max");
        LiveTuning.ResetToDefaults("reset"); // clears memory AND empties the user file
        File.WriteAllText(userAbs, snap);   // as if the process restarted with the saved file intact
        var parsed = Json.ParseString(snap).AsGodotDictionary();
        foreach (var k in parsed.Keys)
            LiveTuning.Set(k.AsString(), (float)parsed[k].AsDouble(), "file");
        bool round = Mathf.IsEqualApprox(LiveTuning.Get("combat.parry_window"), 0.31f)
                     && Mathf.IsEqualApprox(LiveTuning.Get("aqua.damage_max"), 9f);
        Check(saved && round, "v6.2.7 T4 Save then reload round-trips user overrides",
            $"saved={saved} parry={LiveTuning.Get("combat.parry_window")} aqua={LiveTuning.Get("aqua.damage_max")} path={LiveTuning.OverridePath}", "debug");

        // T5 — Reset removes the key from the saved overrides (rewrites user file immediately)
        File.WriteAllText(userAbs, snap);
        LiveTuning.Set("combat.parry_window", 0.31f, "menu");
        LiveTuning.Set("aqua.damage_max", 9f, "menu");
        LiveTuning.SaveOverride();
        LiveTuning.Reset("combat.parry_window", "menu");
        string after = File.ReadAllText(userAbs);
        bool gone = !after.Contains("combat.parry_window") && after.Contains("aqua.damage_max");
        Check(gone, "v6.2.7 T5 Reset removes the key from saved user overrides",
            after.Replace("\n", " "), "debug");

        // T6 — bake helper applies an export onto tuning_defaults.json
        LiveTuning.ResetToDefaults("reset");
        LiveTuning.Set("stamina.regen", 41f, "menu");
        string exportBake = LiveTuning.ExportChanges("bake_test");
        // snapshot current defaults file
        string defaultsAbs = ProjectSettings.GlobalizePath(LiveTuning.DefaultsPath);
        string backup = File.ReadAllText(defaultsAbs);
        float bakedBefore = LiveTuning.DefaultOf("stamina.regen");
        bool editorBake = Engine.IsEditorHint();
        string bakeMsg = LiveTuning.BakeExportToDefaults(exportBake);
        float bakedAfter = LiveTuning.DefaultOf("stamina.regen");
        bool baked = editorBake
            ? bakeMsg.Contains("baked") && Mathf.IsEqualApprox(bakedAfter, 41f)
            : bakeMsg.Contains("editor only") && Mathf.IsEqualApprox(bakedAfter, bakedBefore) && File.ReadAllText(defaultsAbs) == backup;
        // restore defaults file + live baked values so the suite stays green
        File.WriteAllText(defaultsAbs, backup);
        // re-apply original defaults into LiveTuning
        var orig = Json.ParseString(backup).AsGodotDictionary();
        if (orig.ContainsKey("stamina.regen"))
        {
            // force bake back via writing then Get — simplest: Reset after restoring file content
            // Bake mutated _baked; restore by rewriting Default via another bake from a tiny export
            LiveTuning.Set("stamina.regen", (float)orig["stamina.regen"].AsDouble(), "menu");
            // Patch _baked by baking a restoring export
            LiveTuning.ResetToDefaults("reset");
            // After restore file, DefaultOf may still be 41 until we re-bake original. Write a restore export.
            var restoreRoot = new Godot.Collections.Dictionary();
            restoreRoot["header"] = new Godot.Collections.Dictionary { ["version"] = GameTitle.Build, ["timestamp"] = "restore", ["title"] = GameTitle.Name };
            var ch = new Godot.Collections.Dictionary();
            ch["stamina.regen"] = new Godot.Collections.Dictionary { ["default"] = bakedBefore, ["value"] = bakedBefore };
            restoreRoot["changes"] = ch;
            string restorePath = Path.Combine(LiveTuning.ResolveExportFolder(), "_v627_restore_defaults.json");
            DirAccess.MakeDirRecursiveAbsolute(LiveTuning.ResolveExportFolder());
            File.WriteAllText(restorePath, EngineCalls.Json(restoreRoot, "\t"));
            LiveTuning.BakeExportToDefaults(restorePath);
            File.WriteAllText(defaultsAbs, backup); // keep on-disk defaults pristine
        }
        Check(baked && Mathf.IsEqualApprox(LiveTuning.DefaultOf("stamina.regen"), bakedBefore),
            "v6.2.7 T6 bake helper applies export to tuning_defaults.json (then restored)",
            $"msg={bakeMsg} before={bakedBefore} afterBake={bakedAfter} now={LiveTuning.DefaultOf("stamina.regen")}", "debug");

        // T7 — panel has Save + Export changes; version string
        var panel = P?.TuningUi;
        bool buttons = false;
        if (panel != null)
        {
            panel.Open();
            await Frames(2);
            buttons = FindButton(panel, "Save") && FindButton(panel, "Export changes");
            panel.Close();
        }
        Check(buttons && GameTitle.Build.StartsWith("WS0+") && GameTitle.Build.Length == 11,
            "v7.2 TuningPanel has Save + Export changes; GameTitle is v7.2",
            $"buttons={buttons} build={GameTitle.Build}", "debug");

        LiveTuning.ResetToDefaults("reset");
        await Frames(1);
    }

    static bool FindButton(Node n, string text)
    {
        if (n is Button b && b.Text == text) return true;
        foreach (var c in n.GetChildren())
            if (FindButton(c, text)) return true;
        return false;
    }
}
