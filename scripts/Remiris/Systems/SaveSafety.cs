using System.Collections.Generic;
using Godot;
using Remiris.Core;

namespace Remiris.Systems;

/// <summary>Self-test for the safe save write (systems thread 12/02, Settings and saves audit v1): a .tmp is moved into
/// place, the old file is kept as .bak, and a damaged slot loads its .bak. Runs in a throwaway folder under user://.</summary>
public static class SaveSafety
{
    public static List<string> Validate()
    {
        var errs = new List<string>();
        string oldDir = SaveSystem.Dir;
        string dir = "user://_selftest_saves";
        try
        {
            DirAccess.MakeDirRecursiveAbsolute(ProjectSettings.GlobalizePath(dir));
            SaveSystem.Dir = dir;
            string slot = "slot1", path = SaveSystem.JsonPath(slot);
            var a = new SaveData { Slot = slot, Location = "first" }.ToDict();
            var b = new SaveData { Slot = slot, Location = "second" }.ToDict();
            if (!SaveSystem.WriteSafely(path, EngineCalls.Json(a)) || !SaveSystem.WriteSafely(path, EngineCalls.Json(b)))
                errs.Add("save safety self-test: WriteSafely failed");
            if (FileAccess.FileExists(path + ".tmp")) errs.Add("save safety self-test: a .tmp file was left behind");
            if (SaveSystem.Read(slot)?.Location != "second") errs.Add("save safety self-test: the new save did not read back");
            using (var f = FileAccess.Open(path, FileAccess.ModeFlags.Write)) f?.StoreString("{ half a sa");
            var r = SaveSystem.Read(slot);
            if (r?.Location != "first" || !SaveSystem.FellBackToBackup) errs.Add("save safety self-test: a damaged save did not fall back to its .bak");
        }
        finally
        {
            SaveSystem.Dir = oldDir;
            var d = DirAccess.Open(dir);
            if (d != null) { foreach (var f in d.GetFiles()) d.Remove(f); }
            DirAccess.RemoveAbsolute(ProjectSettings.GlobalizePath(dir));
        }
        return errs;
    }
}
