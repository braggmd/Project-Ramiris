using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Godot;

namespace Remiris.Diagnostics;

/// <summary>--validate-data checks: a bundle is made in a scratch folder, opened, and read back (systems 12/03).</summary>
public static class DiagnosticsSelfTest
{
    public static List<string> Validate()
    {
        var errs = new List<string>();
        const string root = "user://selftest/diag/";
        Wipe(root);
        DirAccess.MakeDirRecursiveAbsolute(root + "logs");
        DirAccess.MakeDirRecursiveAbsolute(root + "saves/guests");
        void Write(string p, string s) { using var f = Godot.FileAccess.Open(p, Godot.FileAccess.ModeFlags.Write); f.StoreString(s); }
        Write(root + "logs/godot.log", "ERROR: res://x.cs at /home/playertest/game/x.cs\nmail tester@example.com\nC:\\Users\\playertest\\AppData\\x\n");
        Write(root + "logs/session.jsonl", "{\"t\":1}\n");
        Write(root + "saves/slot1.json", "{\"save\":3}");
        Write(root + "saves/guests/g.json", "{}");

        // redaction
        string r = LogBundle.Redact("/home/playertest/a C:\\Users\\playertest\\b playertest said hi, a@b.co", "/home/playertest", "playertest");
        if (r.Contains("playertest") || r.Contains("a@b.co")) errs.Add("diag: redaction left a name or address: " + r);
        if (!r.Contains("<HOME>/a")) errs.Add("diag: redaction lost the path tail: " + r);

        var o = new LogBundle.Options { Folder = root + "out/", LogFolder = root + "logs/", SaveFolder = root + "saves/", IncludeSave = true, SaveSlot = "slot1", Note = "fell through the bridge", Now = new DateTime(2026, 12, 3, 1, 2, 3) };
        var res = LogBundle.Make(o);
        if (!res.Ok) { errs.Add("diag: bundle failed: " + res.Error); return errs; }
        var zip = new ZipReader();
        if (zip.Open(res.Path) != Error.Ok) { errs.Add("diag: bundle is not a readable zip"); return errs; }
        var files = zip.GetFiles();
        foreach (var need in new[] { "README.txt", "system.txt", "note.txt", "logs/godot.log", "logs/session.jsonl", "saves.txt", "saves/slot1.json" })
            if (!files.Contains(need)) errs.Add("diag: bundle is missing " + need);
        string log = Encoding.UTF8.GetString(zip.ReadFile("logs/godot.log"));
        if (log.Contains("playertest") || log.Contains("tester@example.com")) errs.Add("diag: a log in the bundle still has a home path or address");
        string saves = Encoding.UTF8.GetString(zip.ReadFile("saves.txt"));
        if (!saves.Contains("guests/g.json")) errs.Add("diag: the save list does not walk subfolders");
        string sys = Encoding.UTF8.GetString(zip.ReadFile("system.txt"));
        foreach (var k in new[] { "build:", "os:", "gpu:", "ram_mb:", "steam_deck:" })
            if (!sys.Contains(k)) errs.Add("diag: system.txt has no " + k);
        string readme = Encoding.UTF8.GetString(zip.ReadFile("README.txt"));
        if (!readme.Contains("never sends")) errs.Add("diag: README must say nothing is sent");
        zip.Close();
        // without the tick, no save goes in
        o.IncludeSave = false; o.Now = o.Now.Value.AddSeconds(1);
        var res2 = LogBundle.Make(o);
        var z2 = new ZipReader(); z2.Open(res2.Path);
        if (z2.GetFiles().Any(f => f.StartsWith("saves/"))) errs.Add("diag: a save went in without the player's tick");
        z2.Close();
        // pruning keeps the newest few
        for (int i = 0; i < LogBundle.KeepBundles + 2; i++) { o.Now = o.Now.Value.AddMinutes(1); LogBundle.Make(o); }
        int kept = LogBundle.ListFiles(o.Folder).Count(f => f.EndsWith(".zip"));
        if (kept != LogBundle.KeepBundles) errs.Add($"diag: {kept} bundles kept, want {LogBundle.KeepBundles}");

        // crash marker round trip on scratch paths
        string lockWas = CrashMarker.LockPath, lastWas = CrashMarker.LastPath;
        CrashMarker.LockPath = root + "running.lock"; CrashMarker.LastPath = root + "logs/last_run.txt";
        try
        {
            CrashMarker.Begin("selftest");
            if (CrashMarker.CrashedLastTime) errs.Add("diag: a fresh start reads as a crash");
            CrashMarker.Stamp("scene", "plaza");
            CrashMarker.Begin("selftest");   // lock still there = the run before did not end
            if (!CrashMarker.CrashedLastTime || !CrashMarker.LastRun.Contains("scene: plaza")) errs.Add("diag: a left-over lock is not read as a crash");
            if (!Godot.FileAccess.FileExists(CrashMarker.LastPath)) errs.Add("diag: last_run.txt was not kept");
            CrashMarker.End();
            CrashMarker.Begin("selftest");
            if (CrashMarker.CrashedLastTime) errs.Add("diag: a clean End still reads as a crash");
            CrashMarker.End();
        }
        finally { CrashMarker.LockPath = lockWas; CrashMarker.LastPath = lastWas; }
        Wipe(root);
        return errs;
    }

    static void Wipe(string dir)
    {
        using var d = DirAccess.Open(dir);
        if (d == null) return;
        foreach (var f in d.GetFiles()) d.Remove(f);
        foreach (var s in d.GetDirectories()) Wipe(dir + s + "/");
        DirAccess.RemoveAbsolute(ProjectSettings.GlobalizePath(dir));
    }
}
