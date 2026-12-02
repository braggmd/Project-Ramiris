using Godot;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Remiris.Core;
using Remiris.Story;

namespace Remiris.Systems;

/// <summary>
/// The private Heart's band and the major choices table (OPTION, systems thread; data/story/heart.json from the
/// systems audit v2 and the story thread's major choices v1).
/// The band lives in the world value ws.heart.band = absolute_good | good | neutral | evil | absolute_evil and is kept
/// live: it listens to WorldState.Changed, so every Heart change (Story.Heart.Note from dialogue, or <see cref="Pick"/>)
/// moves it at once, with no hook. The Rabbit Folk read it on every visit (story thread, 12/02).
/// A major choice picked through <see cref="Pick"/> writes heart.&lt;choice id&gt;=good|evil|neither once (the first pick
/// stands) and counts with its act's weight. Good and evil picks also call Story.Heart.Note, so Story.Heart stays the one
/// counter for code that already reads it. Heart.Note calls that come from no table row count with weight 1.
/// </summary>
public static class HeartBands
{
    public const string DataPath = "res://data/story/heart.json";
    public const string BandKey = "heart.band";
    public const string PickPrefix = "heart.";
    public static readonly string[] Bands = { "absolute_good", "good", "neutral", "evil", "absolute_evil" };

    /// <summary>Share of (weighted) good among good + evil picks. Thresholds match data/home/property.json heartLevels.</summary>
    public static double AbsoluteGood = 0.75, Good = 0.55, Evil = 0.45, AbsoluteEvil = 0.25;

    public sealed class Choice
    {
        public string Id, Source, Text; public int Act; public Dictionary<string, string> Options = new();
        /// <summary>The power whose virtue this stand tests (heart.json "pair"), "none" for a deliberate null (the Vow, the moon), or "" if the row has no field yet.</summary>
        public string Pair = "";
        /// <summary>A main-story stand that counts for the ending gate (heart.json "main"). Rows without the field count.</summary>
        public bool Main = true;
        /// <summary>The earlier choice this one can betray (heart.json "turnedFrom"), or "".</summary>
        public string TurnedFrom = "";
    }

    public static List<Choice> Choices { get; private set; } = new();
    /// <summary>Ending-gate weights from heart.json endingGate ([Oriid Direct - 16:35 - 12/02/2026]: +1 and -2).</summary>
    public static int GateGood = 1, GateEvil = -2;
    public static Dictionary<int, double> ActWeight { get; private set; } = new();
    static bool _loaded, _hooked, _busy;

    public static List<string> Load()
    {
        var errs = new List<string>();
        Choices = new(); ActWeight = new();
        var text = FileAccess.FileExists(DataPath) ? FileAccess.GetFileAsString(DataPath) : "";
        var v = string.IsNullOrEmpty(text) ? default : Json.ParseString(text);
        _loaded = true;
        if (v.VariantType != Variant.Type.Dictionary) { errs.Add($"{DataPath}: missing or not JSON"); return errs; }
        var d = v.AsGodotDictionary();
        if (d.ContainsKey("absoluteShare")) { AbsoluteGood = d["absoluteShare"].AsDouble(); AbsoluteEvil = 1.0 - AbsoluteGood; }
        if (d.ContainsKey("actWeight"))
            foreach (var kv in d["actWeight"].AsGodotDictionary())
                if (int.TryParse(kv.Key.AsString(), out int a)) ActWeight[a] = kv.Value.AsDouble();
        var seen = new HashSet<string>();
        if (d.ContainsKey("choices"))
            foreach (var row in d["choices"].AsGodotArray())
            {
                var o = row.AsGodotDictionary();
                var c = new Choice
                {
                    Id = o.ContainsKey("id") ? o["id"].AsString() : "",
                    Act = o.ContainsKey("act") ? o["act"].AsInt32() : 0,
                    Source = o.ContainsKey("source") ? o["source"].AsString() : "",
                    Text = o.ContainsKey("choice") ? o["choice"].AsString() : "",
                };
                if (o.ContainsKey("pair")) c.Pair = o["pair"].VariantType == Variant.Type.Nil ? "none" : o["pair"].AsString();   // null = deliberately no pair
                if (o.ContainsKey("main")) c.Main = o["main"].AsBool();
                if (o.ContainsKey("turnedFrom")) c.TurnedFrom = o["turnedFrom"].AsString();
                if (o.ContainsKey("options")) foreach (var kv in o["options"].AsGodotDictionary()) c.Options[kv.Key.AsString()] = kv.Value.AsString();
                if (string.IsNullOrEmpty(c.Id)) { errs.Add($"{DataPath}: a choice has no id"); continue; }
                if (!seen.Add(c.Id)) errs.Add($"{DataPath}: choice {c.Id} is listed twice");
                foreach (var road in c.Options.Keys) if (road is not ("good" or "evil" or "neither")) errs.Add($"{DataPath}: {c.Id} has road '{road}' (good, evil or neither)");
                if (c.Options.Count == 0) errs.Add($"{DataPath}: {c.Id} has no options");
                if (!ActWeight.ContainsKey(c.Act)) errs.Add($"{DataPath}: {c.Id} is in act {c.Act}, which has no weight");
                if (c.Pair is not ("" or "none") && Array.IndexOf(Virtues.Powers, c.Pair) < 0) errs.Add($"{DataPath}: {c.Id} has pair '{c.Pair}', not one of the seven powers");
                Choices.Add(c);
            }
        foreach (var c in Choices)
            if (c.TurnedFrom != "" && !Choices.Any(x => x.Id == c.TurnedFrom)) errs.Add($"{DataPath}: {c.Id} is turnedFrom {c.TurnedFrom}, which is not a choice");
        GateGood = 1; GateEvil = -2;
        if (d.ContainsKey("endingGate") && d["endingGate"].AsGodotDictionary() is var g && g.ContainsKey("weights"))
        {
            var w = g["weights"].AsGodotDictionary();
            if (w.ContainsKey("good")) GateGood = w["good"].AsInt32();
            if (w.ContainsKey("evil")) GateEvil = w["evil"].AsInt32();
        }
        return errs;
    }

    /// <summary>Safe to call many times. Loads the table and starts listening; the band is set at once.</summary>
    public static void Hook()
    {
        if (!_loaded) foreach (var e in Load()) GD.PushWarning("[heart] " + e);
        if (_hooked) return;
        _hooked = true;
        WorldState.Hook();
        WorldState.Changed += (key, _) =>
        {
            if (key == BandKey || _busy) return;
            if (key == Heart.Key || key == Heart.GoodKey || key == Heart.EvilKey || key.StartsWith(PickPrefix)) Refresh();
        };
        Refresh();
    }

    public static Choice Get(string id) { Hook(); return Choices.FirstOrDefault(c => c.Id == id); }

    /// <summary>The road picked for a major choice, or null.</summary>
    public static string Picked(string id)
    {
        string head = PickPrefix + id + "=";
        foreach (var f in StoryFlags.All) if (f.StartsWith(head)) return f[head.Length..];
        return null;
    }

    /// <summary>Records a major choice. The first pick stands; a second call returns false and changes nothing.</summary>
    public static bool Pick(string id, string road)
    {
        Hook();
        var c = Get(id);
        if (c == null) { GD.PushWarning($"[heart] no major choice {id}"); return false; }
        if (!c.Options.ContainsKey(road)) { GD.PushWarning($"[heart] {id} has no road {road}"); return false; }
        if (Picked(id) != null) return false;
        _busy = true;
        try
        {
            StoryFlags.Set(PickPrefix + id + "=" + road);
            if (road is "good" or "evil") Heart.Note(road == "good");
        }
        finally { _busy = false; }
        Remiris.Playtest.PlaytestLog.Choice(id, road);
        Refresh();
        return true;
    }

    /// <summary>(weighted good, weighted evil, number of good or evil picks).</summary>
    public static (double Good, double Evil, int Count) Tally()
    {
        double g = 0, e = 0;
        int gTable = 0, eTable = 0;
        foreach (var c in Choices)
        {
            var road = Picked(c.Id);
            double w = ActWeight.TryGetValue(c.Act, out var x) ? x : 1.0;
            if (road == "good") { g += w; gTable++; }
            else if (road == "evil") { e += w; eTable++; }
        }
        // Heart.Note calls from outside the table (dialogue options tagged good or evil) count with weight 1.
        int gFree = Math.Max(0, Heart.Good - gTable), eFree = Math.Max(0, Heart.Evil - eTable);
        return (g + gFree, e + eFree, gTable + eTable + gFree + eFree);
    }

    /// <summary>The good share, weighted by act. 0.5 when nothing has been tagged.</summary>
    public static double Share()
    {
        var (g, e, _) = Tally();
        return g + e <= 0 ? 0.5 : g / (g + e);
    }

    /// <summary>The band for a share and a count. Absolute bands need enough picks (Constants.HeartMinChoices).</summary>
    public static string BandFor(double share, int count)
    {
        bool enough = count >= Remiris.Shared.Constants.HeartMinChoices;
        if (share >= AbsoluteGood && enough) return "absolute_good";
        if (share <= AbsoluteEvil && enough) return "absolute_evil";
        if (share >= Good) return "good";
        if (share <= Evil) return "evil";
        return "neutral";
    }

    public static string Band { get { Hook(); return WorldState.Get(BandKey, "neutral"); } }
    public static bool AtLeast(string band) => Array.IndexOf(Bands, Band) <= Array.IndexOf(Bands, band);

    public static void Refresh()
    {
        if (_busy) return;
        _busy = true;
        try
        {
            var (_, _, n) = Tally();
            string b = BandFor(Share(), n);
            if (WorldState.Get(BandKey) != b) WorldState.Set(BandKey, b);
        }
        finally { _busy = false; }
    }

    /// <summary>For --validate-data: the table loads clean, and a scratch run moves the band the right way (live flags
    /// are put back afterwards).</summary>
    public static List<string> Validate()
    {
        var errs = Load();
        Hook();
        var saved = StoryFlags.All.ToList();
        try
        {
            StoryFlags.Clear();
            Refresh();
            if (Band != "neutral") errs.Add($"heart self-test: a new game should be neutral, is {Band}");
            var goods = Choices.Where(c => c.Options.ContainsKey("good")).Take(Remiris.Shared.Constants.HeartMinChoices).ToList();
            foreach (var c in goods) Pick(c.Id, "good");
            if (goods.Count >= Remiris.Shared.Constants.HeartMinChoices && Band != "absolute_good") errs.Add($"heart self-test: {goods.Count} good picks should be absolute_good, is {Band}");
            if (goods.Count > 0 && Pick(goods[0].Id, "good")) errs.Add("heart self-test: a second pick on the same choice was accepted");
            var evils = Choices.Where(c => c.Options.ContainsKey("evil") && Picked(c.Id) == null).Take(goods.Count + 2).ToList();
            foreach (var c in evils) Pick(c.Id, "evil");
            if (Array.IndexOf(Bands, Band) < 2) errs.Add($"heart self-test: after more evil than good picks the band is still {Band}");
            Heart.Note(true); Heart.Note(true); Heart.Note(true);
            if (WorldState.Get(BandKey) != BandFor(Share(), Tally().Count)) errs.Add("heart self-test: the band did not follow a Heart.Note from dialogue");
            if (!StoryFlags.All.Any(f => f.StartsWith(WorldState.ValuePrefix + BandKey + "="))) errs.Add("heart self-test: ws.heart.band was never written");
        }
        finally { StoryFlags.Load(saved); Refresh(); }
        return errs;
    }
}
