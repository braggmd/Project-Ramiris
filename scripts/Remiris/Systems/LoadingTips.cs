using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.Story;

namespace Remiris.Systems;

/// <summary>v9 (story thread 4e41680): loading-screen tips (data/text/loading_tips.json, replacing front_end.json's list).
/// A tip shows when ws.act is at least its act and every flag in its need is set; weight 2 shows twice as often; never the
/// same tip twice in a row.</summary>
public static class LoadingTips
{
    public const string Path = "res://data/text/loading_tips.json";
    public sealed record Tip(string Id, string Cat, string Text, int Act, string[] Need, int Weight);
    public static readonly List<Tip> All = new();
    static string _last = "";

    public static void Load()
    {
        All.Clear();
        if (!FileAccess.FileExists(Path)) return;
        var v = Json.ParseString(FileAccess.GetFileAsString(Path));
        if (v.VariantType != Variant.Type.Dictionary) return;
        foreach (var x in v.AsGodotDictionary()["tips"].AsGodotArray())
        {
            var d = x.AsGodotDictionary();
            string[] need = d.ContainsKey("need") ? d["need"].AsGodotArray().Select(n => n.AsString()).ToArray() : Array.Empty<string>();
            All.Add(new Tip(d["id"].AsString(), d.ContainsKey("cat") ? d["cat"].AsString() : "", d["text"].AsString(),
                d.ContainsKey("act") ? (int)d["act"].AsDouble() : 1, need, d.ContainsKey("weight") ? Math.Max(1, (int)d["weight"].AsDouble()) : 1));
        }
    }

    public static bool Open(Tip t) => Math.Max(1, WorldState.GetInt("act", 1)) >= t.Act && t.Need.All(QuestCheck.Holds);

    /// <summary>One tip for the next loading screen, or "" when none is open.</summary>
    public static string Pick(Random rng = null)
    {
        if (All.Count == 0) Load();
        var open = All.Where(t => Open(t) && t.Id != _last).ToList();
        if (open.Count == 0) open = All.Where(Open).ToList();
        if (open.Count == 0) return "";
        rng ??= new Random();
        int roll = rng.Next(open.Sum(t => t.Weight));
        foreach (var t in open) { roll -= t.Weight; if (roll < 0) { _last = t.Id; return t.Text; } }
        _last = open[^1].Id; return open[^1].Text;
    }
}
