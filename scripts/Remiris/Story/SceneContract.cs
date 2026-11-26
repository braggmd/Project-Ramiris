using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Remiris.Core;

namespace Remiris.Story;

public sealed class SceneDoc
{
    public int SchemaVersion { get; init; }
    public string SceneId { get; init; }
    public bool SkippableOnFirstPlay { get; init; }
    public bool InputLock { get; init; }
    public string TriggerId { get; init; }
    public string TriggerStatus { get; init; }
    public IReadOnlyList<string> Requires { get; init; }
    public IReadOnlyList<SceneShot> Shots { get; init; }
    public IReadOnlyList<SceneBeat> Beats { get; init; }
    public IReadOnlyList<SceneFlag> Flags { get; init; }
    public IReadOnlyList<string> IgnoredTopLevel { get; init; }
}

public sealed class SceneShot
{
    public string Id { get; init; }
    public string KeyImage { get; init; }
    public string Framing { get; init; }
    public bool Locked { get; init; }
    public IReadOnlyList<string> BeatIds { get; init; }
}

public sealed class SceneBeat
{
    public string Id { get; init; }
    public string ShotId { get; init; }
    public string Type { get; init; }
    public string Event { get; init; }
    public string LineId { get; init; }
    public bool SpendsHit { get; init; }
}

public sealed class SceneFlag
{
    public string Key { get; init; }
    public string Value { get; init; }
    public bool Approved { get; init; }
    public string CommitAt { get; init; }
    public string Flag => Value is "true" or "" ? Key : Key + "=" + Value;
}

public sealed class SceneLine
{
    public string Id { get; init; }
    public string Speaker { get; init; }
    public string Text { get; init; }
}

public static class SceneContract
{
    static readonly string[] ReadKeys =
    {
        "schema_version", "scene_id", "shots", "beats", "proposed_facts", "skip", "abort", "trigger", "input",
    };

    public static SceneDoc Load(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        int version = root.GetProperty("schema_version").GetInt32();
        if (version != 2) throw new InvalidOperationException($"schema_version {version} is not 2");
        var shots = new List<SceneShot>();
        foreach (var s in root.GetProperty("shots").EnumerateArray())
        {
            var ids = s.GetProperty("beats").EnumerateArray().Select(b => b.GetString()).ToList();
            shots.Add(new SceneShot
            {
                Id = s.GetProperty("shot_id").GetString(),
                KeyImage = s.TryGetProperty("key_image", out var k) ? k.GetString() : "",
                Framing = s.TryGetProperty("framing", out var f) ? f.GetString() : "",
                Locked = s.TryGetProperty("locked", out var l) && l.ValueKind == JsonValueKind.True,
                BeatIds = ids,
            });
        }
        if (shots.Count < 4 || shots.Count > 8)
            throw new InvalidOperationException($"key images must be 4 to 8, got {shots.Count}");
        var beats = new List<SceneBeat>();
        foreach (var b in root.GetProperty("beats").EnumerateArray())
        {
            string ev = null, line = null;
            if (b.TryGetProperty("params", out var p))
            {
                if (p.TryGetProperty("event", out var e)) ev = e.GetString();
                if (p.TryGetProperty("line_id", out var li)) line = li.GetString();
            }
            beats.Add(new SceneBeat
            {
                Id = b.GetProperty("id").GetString(),
                ShotId = b.GetProperty("shot_id").GetString(),
                Type = b.TryGetProperty("type", out var t) ? t.GetString() : "",
                Event = ev,
                LineId = line,
                SpendsHit = false,
            });
        }
        var flags = new List<SceneFlag>();
        if (root.TryGetProperty("proposed_facts", out var facts))
            foreach (var f in facts.EnumerateArray())
            {
                string value = f.TryGetProperty("value", out var v)
                    ? v.ValueKind == JsonValueKind.True ? "true" : v.ValueKind == JsonValueKind.False ? "false" : v.GetString()
                    : "true";
                flags.Add(new SceneFlag
                {
                    Key = f.GetProperty("key").GetString(),
                    Value = value,
                    Approved = f.TryGetProperty("approved", out var a) && a.ValueKind == JsonValueKind.True,
                    CommitAt = f.TryGetProperty("commit_at", out var c) ? c.GetString() : "",
                });
            }
        bool skip = root.TryGetProperty("skip", out var sk) && sk.TryGetProperty("allowed_on_first_view", out var av) && av.ValueKind == JsonValueKind.True;
        bool inputLock = false;
        if (root.TryGetProperty("input", out var input))
            inputLock = Truth(input, "lock_move") || Truth(input, "lock_attack") || Truth(input, "lock_cast");
        var trig = root.GetProperty("trigger");
        var requires = new List<string>();
        if (trig.TryGetProperty("requires", out var req) && req.ValueKind == JsonValueKind.Array)
            foreach (var item in req.EnumerateArray()) requires.Add(item.GetString());
        var ignored = root.EnumerateObject().Select(o => o.Name).Where(n => !ReadKeys.Contains(n)).OrderBy(n => n).ToList();
        return new SceneDoc
        {
            SchemaVersion = version,
            SceneId = root.GetProperty("scene_id").GetString(),
            SkippableOnFirstPlay = skip,
            InputLock = inputLock,
            TriggerId = trig.GetProperty("id").GetString(),
            TriggerStatus = trig.GetProperty("status").GetString(),
            Requires = requires,
            Shots = shots,
            Beats = beats,
            Flags = flags,
            IgnoredTopLevel = ignored,
        };
    }

    static bool Truth(JsonElement obj, string name) =>
        obj.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.True;

    public static IReadOnlyList<SceneLine> LoadLines(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var list = new List<SceneLine>();
        foreach (var p in doc.RootElement.EnumerateObject())
            list.Add(new SceneLine
            {
                Id = p.Name,
                Speaker = p.Value.GetProperty("speaker").GetString(),
                Text = p.Value.GetProperty("text").GetString(),
            });
        return list;
    }

    public static void CommitFlags(SceneDoc doc)
    {
        foreach (var f in doc.Flags)
            if (f.Approved) StoryFlags.Set(f.Flag);
    }

    public static int Play(SceneDoc doc, int hits)
    {
        foreach (var b in doc.Beats)
            if (b.SpendsHit) hits = Math.Max(0, hits - 1);
        CommitFlags(doc);
        return hits;
    }

    public static int Skip(SceneDoc doc, int hits)
    {
        if (!doc.SkippableOnFirstPlay) throw new InvalidOperationException($"{doc.SceneId} is not skippable");
        CommitFlags(doc);
        return hits;
    }

    public static int Abort(SceneDoc doc, int hits) => hits;

    public static bool CanEnter(SceneDoc doc)
    {
        if (doc.Requires == null) return true;
        foreach (var flag in doc.Requires)
            if (!StoryFlags.Has(flag)) return false;
        return true;
    }
}
