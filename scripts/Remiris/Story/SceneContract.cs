using System;
using System.Collections.Generic;
using System.Text.Json;
using Remiris.Core;

namespace Remiris.Story;

/// <summary>
/// schema_version 2 scene contract. A scene carries 4 to 8 images. Fewer or more is rejected.
/// Nothing is padded up to the minimum. Skipping on first play still commits the approved flags.
/// </summary>
public sealed class SceneDoc
{
    public int SchemaVersion { get; init; }
    public string SceneId { get; init; }
    public string Purpose { get; init; }
    public bool SkippableOnFirstPlay { get; init; }
    public bool InputLock { get; init; }
    public string TriggerId { get; init; }
    public string TriggerStatus { get; init; }
    public string CameraMode { get; init; }
    public IReadOnlyList<SceneImage> Images { get; init; }
    public IReadOnlyList<SceneBeat> Beats { get; init; }
    public IReadOnlyList<SceneFlag> Flags { get; init; }
    public IReadOnlyList<SceneLine> Lines { get; init; }
    public IReadOnlyList<SceneDoor> Doors { get; init; }
}

public sealed class SceneImage
{
    public string Id { get; init; }
    public string Path { get; init; }
    public string Text { get; init; }
    public bool Locked { get; init; }
    public bool? Flash { get; init; }
}

public sealed class SceneBeat
{
    public string Id { get; init; }
    public string Event { get; init; }
    public bool? Flash { get; init; }
    public bool? Yield { get; init; }
    public bool HitCounter { get; init; } = true;
    public string Actor { get; init; }
    public int Count { get; init; }
}

public sealed class SceneFlag
{
    public string Id { get; init; }
    public string Value { get; init; }
    public string Status { get; init; }
    public string Key => Value is "true" or null or "" ? Id : Id + "=" + Value;
}

public sealed class SceneLine
{
    public string Id { get; init; }
    public string Speaker { get; init; }
    public string Text { get; init; }
    public string Status { get; init; }
}

public sealed class SceneDoor
{
    public string Id { get; init; }
    public int Standing { get; init; }
}

public static class SceneContract
{
    public static SceneDoc Load(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        int version = root.GetProperty("schema_version").GetInt32();
        if (version != 2) throw new InvalidOperationException($"schema_version {version} is not 2");
        var images = new List<SceneImage>();
        foreach (var im in root.GetProperty("images").EnumerateArray())
            images.Add(new SceneImage
            {
                Id = im.GetProperty("id").GetString(),
                Path = im.TryGetProperty("path", out var p) ? p.GetString() : "",
                Text = im.TryGetProperty("text", out var t) ? t.GetString() : null,
                Locked = im.TryGetProperty("locked", out var l) && l.GetBoolean(),
                Flash = im.TryGetProperty("flash", out var f) ? f.GetBoolean() : null,
            });
        if (images.Count < 4 || images.Count > 8)
            throw new InvalidOperationException($"scene images must be 4 to 8, got {images.Count}");
        var beats = new List<SceneBeat>();
        if (root.TryGetProperty("beats", out var beatArr))
            foreach (var b in beatArr.EnumerateArray())
                beats.Add(new SceneBeat
                {
                    Id = b.GetProperty("id").GetString(),
                    Event = b.TryGetProperty("event", out var ev) ? ev.GetString() : null,
                    Flash = b.TryGetProperty("flash", out var fl) ? fl.GetBoolean() : null,
                    Yield = b.TryGetProperty("yield", out var y) ? y.GetBoolean() : null,
                    HitCounter = b.TryGetProperty("hit_counter", out var h) && h.GetBoolean(),
                    Actor = b.TryGetProperty("actor", out var a) ? a.GetString() : null,
                    Count = b.TryGetProperty("count", out var c) ? c.GetInt32() : 0,
                });
        var flags = ReadFlags(root);
        var lines = new List<SceneLine>();
        if (root.TryGetProperty("lines", out var lineArr))
            foreach (var ln in lineArr.EnumerateArray())
            {
                string status = ln.TryGetProperty("status", out var st) ? st.GetString() : "";
                string text = ln.TryGetProperty("text", out var tx) ? tx.GetString() : null;
                if (string.Equals(status, "DRAFT", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrEmpty(text))
                    throw new InvalidOperationException($"draft line {ln.GetProperty("id").GetString()} must not carry text");
                lines.Add(new SceneLine
                {
                    Id = ln.GetProperty("id").GetString(),
                    Speaker = ln.TryGetProperty("speaker", out var sp) ? sp.GetString() : "",
                    Text = text,
                    Status = status,
                });
            }
        var doors = new List<SceneDoor>();
        if (root.TryGetProperty("doors", out var doorArr))
            foreach (var d in doorArr.EnumerateArray())
                doors.Add(new SceneDoor { Id = d.GetProperty("id").GetString(), Standing = d.GetProperty("standing").GetInt32() });
        var trig = root.GetProperty("trigger");
        var cam = root.GetProperty("camera");
        return new SceneDoc
        {
            SchemaVersion = version,
            SceneId = root.GetProperty("scene_id").GetString(),
            Purpose = root.GetProperty("purpose").GetString(),
            SkippableOnFirstPlay = root.GetProperty("skippable_on_first_play").GetBoolean(),
            InputLock = root.GetProperty("input_lock").GetBoolean(),
            TriggerId = trig.GetProperty("id").GetString(),
            TriggerStatus = trig.GetProperty("status").GetString(),
            CameraMode = cam.GetProperty("mode").GetString(),
            Images = images,
            Beats = beats,
            Flags = flags,
            Lines = lines,
            Doors = doors,
        };
    }

    static List<SceneFlag> ReadFlags(JsonElement root)
    {
        var flags = new List<SceneFlag>();
        if (!root.TryGetProperty("flags", out var arr)) return flags;
        foreach (var f in arr.EnumerateArray())
            flags.Add(new SceneFlag
            {
                Id = f.GetProperty("id").GetString(),
                Value = f.TryGetProperty("value", out var v) ? v.GetString() : "true",
                Status = f.TryGetProperty("status", out var s) ? s.GetString() : "",
            });
        return flags;
    }

    public static void CommitFlags(SceneDoc doc)
    {
        foreach (var f in doc.Flags)
            if (string.Equals(f.Status, "approved", StringComparison.OrdinalIgnoreCase))
                StoryFlags.Set(f.Key);
    }

    /// <summary>Play the beats. A beat with hit_counter false does not spend a kid hit.</summary>
    public static int Play(SceneDoc doc, int hits)
    {
        foreach (var b in doc.Beats)
            if (b.HitCounter) hits = Math.Max(0, hits - 1);
        CommitFlags(doc);
        return hits;
    }

    public static int Skip(SceneDoc doc, int hits)
    {
        if (!doc.SkippableOnFirstPlay) throw new InvalidOperationException($"{doc.SceneId} is not skippable");
        CommitFlags(doc);
        return hits;
    }
}
