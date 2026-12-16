using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Core;

namespace Remiris.Systems;

/// <summary>v9 (story thread 93de43b and 1562164): the Foe Codex and the People codex.
/// Foes: codex.seen.&lt;id&gt; on first sight, codex.known.&lt;id&gt; on first kill or harvest; a boss is known on its onWin
/// flag, a priest also on being let go. People: people.met.&lt;id&gt; the first time a talk line plays with a matching speaker.
/// Hidden entries stay off the list until seen. Both carry into New Game+ (Rebirth).</summary>
public static class Codex
{
    public const string FoePath = "res://data/text/foe_codex.json", PeoplePath = "res://data/text/people_codex.json";
    public const string SeenPrefix = "codex.seen.", KnownPrefix = "codex.known.", MetPrefix = "people.met.";
    public sealed record Foe(string Id, string Name, bool Hidden, string Source);
    public static readonly Dictionary<string, Foe> Foes = new();
    /// <summary>Speaker name to person id.</summary>
    public static readonly Dictionary<string, string> Speakers = new();
    public static readonly HashSet<string> People = new();
    /// <summary>A boss's onWin flag to its codex id (and a priest's let-go flag).</summary>
    public static readonly Dictionary<string, string> KnownOn = new();
    /// <summary>12/04 completion: people with no speakers (the remembered dead) count as met when their first page opens.</summary>
    public static readonly Dictionary<string, string> MetOn = new();
    static bool _loaded, _hooked;

    /// <summary>The enemy table ids that are codex entries under another name.</summary>
    public static readonly Dictionary<string, string> DefToFoe = new()
    {
        ["thrall_pack"] = "thrall_pack_hunter", ["thrall_warden"] = "thrall_warden", ["thrall_hulk"] = "thrall_hulk",
        ["skirler"] = "thrall_skirler", ["binder"] = "thrall_binder", ["cultist"] = "cultist",
    };

    static Godot.Collections.Dictionary Read(string path, List<string> errs)
    {
        if (!FileAccess.FileExists(path)) { errs?.Add(path + " missing"); return null; }
        var v = Json.ParseString(FileAccess.GetFileAsString(path));
        if (v.VariantType != Variant.Type.Dictionary) { errs?.Add(path + " is not JSON"); return null; }
        return v.AsGodotDictionary();
    }

    public static void Load(List<string> errs = null)
    {
        Foes.Clear(); Speakers.Clear(); People.Clear(); KnownOn.Clear(); MetOn.Clear(); _loaded = true;
        if (Read(FoePath, errs) is { } f)
            foreach (var x in f["entries"].AsGodotArray())
            {
                var d = x.AsGodotDictionary();
                string id = d["id"].AsString(), src = d.ContainsKey("source") ? d["source"].AsString() : "";
                Foes[id] = new Foe(id, d["name"].AsString(), d.ContainsKey("hidden") && d["hidden"].AsBool(), src);
                if (src.StartsWith("data/bosses/") && FileAccess.FileExists("res://" + src)
                    && Json.ParseString(FileAccess.GetFileAsString("res://" + src)) is { VariantType: Variant.Type.Dictionary } b)
                {
                    var bd = b.AsGodotDictionary();
                    if (bd.ContainsKey("onWin")) foreach (var w in bd["onWin"].AsGodotArray()) KnownOn[w.AsString()] = id;
                    if (id.StartsWith("hunt_")) KnownOn["campaign.priest.spared." + id[5..]] = id;
                }
            }
        if (Read(PeoplePath, errs) is { } p)
            foreach (var x in p["entries"].AsGodotArray())
            {
                var d = x.AsGodotDictionary();
                string id = d["id"].AsString();
                People.Add(id);
                if (d.ContainsKey("speakers") && d["speakers"].VariantType == Variant.Type.Array)
                    foreach (var s in d["speakers"].AsGodotArray()) Speakers[s.AsString()] = id;
                else if (d.ContainsKey("stages") && d["stages"].AsGodotArray() is { Count: > 0 } st && st[0].AsGodotDictionary() is { } s0 && s0.ContainsKey("gate"))
                    MetOn[id] = s0["gate"].AsString();   // person -> the flag that opens their first page
            }
    }

    static void Ensure() { if (!_loaded) Load(); }

    public static bool Seen(string id) { Ensure(); if (!Foes.ContainsKey(id ?? "") || StoryFlags.Has(SeenPrefix + id)) return false; StoryFlags.Set(SeenPrefix + id); Remiris.Audio.SoundFeel.Shop("note", true); return true; }   // sound feel 12/16: a new Field Note chimes
    public static bool Known(string id)
    {
        Ensure();
        if (!Foes.ContainsKey(id ?? "") || StoryFlags.Has(KnownPrefix + id)) return false;
        StoryFlags.Set(SeenPrefix + id); StoryFlags.Set(KnownPrefix + id);
        return true;
    }
    /// <summary>A talk line plays with this speaker.</summary>
    public static bool Met(string speaker)
    {
        Ensure();
        if (string.IsNullOrEmpty(speaker) || !Speakers.TryGetValue(speaker, out var id) || StoryFlags.Has(MetPrefix + id)) return false;
        StoryFlags.Set(MetPrefix + id);
        return true;
    }
    /// <summary>Shown on the list: a hidden entry only once seen.</summary>
    public static bool Listed(string id) { Ensure(); return Foes.TryGetValue(id, out var f) && (!f.Hidden || StoryFlags.Has(SeenPrefix + id)); }

    /// <summary>The codex id for an enemy: its ecology creature when the world spawned it, else its table id.</summary>
    public static string FoeOf(EnemyAI e)
    {
        if (e == null) return "";
        if (e.Tag != null && e.Tag.StartsWith("eco:")) return e.Tag[4..];
        return e.Def != null && DefToFoe.TryGetValue(e.Def.Id, out var id) ? id : e.Def?.Id ?? "";
    }

    /// <summary>Listen for sightings, deaths and boss flags (once per process).</summary>
    public static void Hook()
    {
        if (_hooked) return;
        _hooked = true;
        EnemyAI.Spotted += e =>
        {
            string id = FoeOf(e);
            Seen(id);
            if (e.Health != null) e.Health.OnDeath += _ => Known(id);
        };
        StoryFlags.FlagSet += f =>
        {
            Ensure();
            if (KnownOn.TryGetValue(f, out var id)) Known(id);
            foreach (var kv in MetOn) if (kv.Value == f && !StoryFlags.Has(MetPrefix + kv.Key)) StoryFlags.Set(MetPrefix + kv.Key);
        };
    }
}
