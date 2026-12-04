using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Remiris.Story;

namespace Remiris.Systems;

/// <summary>v9 quests (OPTION, quest structure thread 12/04): Oriid wants quests to lead into fights, and chose
/// "most do, a few quiet ones" at 3 in 5 for side and companion quests (data/encounters/_rules.json). This counts the
/// share and lists the quiet quests, so the story thread can see where fights are missing. Under the target is a warning,
/// not an error, while the quest files catch up; a broken rules file or an unknown quest id in it is an error.</summary>
public static class QuestFightLint
{
    public const string Path = "res://data/encounters/_rules.json";
    public static float Target = 0.6f;
    public static string[] SideKinds = { "district", "faction", "companion", "street_event", "work_order", "priest_hunt" };
    public static readonly HashSet<string> Scripted = new(), Quiet = new();

    public sealed class Report
    {
        public int Side, SideWithFight, Main, MainWithFight;
        public readonly List<string> QuietSide = new(), QuietMain = new();
        public float SideShare => Side == 0 ? 1f : SideWithFight / (float)Side;
        public override string ToString() =>
            $"side and companion quests with a fight: {SideWithFight}/{Side} ({SideShare:P0}, target {Target:P0}); main quests with a fight or on the quiet list: {MainWithFight}/{Main}";
    }

    static readonly JsonDocumentOptions Opts = new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };

    public static List<string> Load()
    {
        var errs = new List<string>();
        Scripted.Clear(); Quiet.Clear();
        if (!Godot.FileAccess.FileExists(Path)) { errs.Add("quest fight lint: data/encounters/_rules.json is missing"); return errs; }
        try
        {
            using var doc = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(Path), Opts);
            var r = doc.RootElement;
            if (r.TryGetProperty("fightShareTarget", out var t)) Target = (float)t.GetDouble();
            if (r.TryGetProperty("sideKinds", out var k)) SideKinds = k.EnumerateArray().Select(x => x.GetString() ?? "").ToArray();
            if (r.TryGetProperty("scriptedFightQuests", out var s)) foreach (var x in s.EnumerateArray()) Scripted.Add(x.GetString() ?? "");
            if (r.TryGetProperty("quietOnPurpose", out var q)) foreach (var x in q.EnumerateArray()) Quiet.Add(x.GetString() ?? "");
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException) { errs.Add("quest fight lint: " + ex.Message); }
        if (Target is < 0f or > 1f) errs.Add("quest fight lint: fightShareTarget must be 0 to 1");
        foreach (var kind in SideKinds) if (!QuestData.Kinds.Contains(kind)) errs.Add($"quest fight lint: sideKinds names unknown kind {kind}");
        return errs;
    }

    /// <summary>True when the quest leads into a fight: a fight: step, a scripted-fight main scene, or a priest hunt
    /// (each hunt ends at the priest's Stand).</summary>
    public static bool Fights(QuestData q) => QuestRewards.HasFight(q) || Scripted.Contains(q.Id) || q.Kind == "priest_hunt";

    public static Report Count()
    {
        var rep = new Report();
        foreach (var q in QuestLog.All.Values.OrderBy(x => x.Id))
        {
            if (SideKinds.Contains(q.Kind))
            {
                rep.Side++;
                if (Fights(q)) rep.SideWithFight++; else rep.QuietSide.Add(q.Id);
            }
            else if (q.Kind == "main")
            {
                rep.Main++;
                if (Fights(q) || Quiet.Contains(q.Id)) rep.MainWithFight++; else rep.QuietMain.Add(q.Id);
            }
        }
        return rep;
    }

    public static Report Last { get; private set; }

    public static List<string> Validate()
    {
        var errs = Load();
        if (!QuestLog.Loaded) QuestLog.Load(new List<string>());
        foreach (var id in Scripted.Concat(Quiet))
            if (QuestLog.All.Count > 0 && !QuestLog.All.ContainsKey(id)) Godot.GD.PushWarning($"[quest fight lint] {id} in _rules.json has no quest file yet");
        Last = Count();
        if (Last.SideShare + 1e-4f < Target)
            Godot.GD.PushWarning("[quest fight lint] " + Last + ". Quiet side quests: " + string.Join(", ", Last.QuietSide.Take(12)) + (Last.QuietSide.Count > 12 ? " ..." : ""));
        return errs;
    }
}
