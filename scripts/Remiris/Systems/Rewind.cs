using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Systems;

/// <summary>
/// 12/13 saves lane (Oriid's 12/13 notes and cards, DRAFT - Claude): the playthrough's knowledge ledger. One file per
/// playthrough, user://knowledge/&lt;id&gt;.json, kept outside the save slots so a reload can carry it back in time.
/// A fact is a story flag under <see cref="Prefix"/> (for example know.esen_pell.wants_clasp), plus the Remember unlock
/// itself (<see cref="StoryChapters.FlagRemember"/>). Each fact gets the next number when it is first learned; every save
/// records the number the ledger stood at (<see cref="SaveData.KnowMark"/>).
/// Remember (keep knowledge) puts every fact back after a load. Clean load trims the facts learned after the save: that
/// stretch is the broken branch, a timeline that never happened.
/// The playthrough id rides in the flags (ws.playthrough), so a New Game starts a fresh ledger and every save knows its own.
/// </summary>
public static class Knowledge
{
    public const string Prefix = "know.";
    public const string IdKey = "playthrough";
    public static string Dir = "user://knowledge";
    static string _id = "";
    static Dictionary<string, long> _facts;
    static long _seq;

    /// <summary>Facts trimmed by Clean loads this playthrough (the broken branches).</summary>
    public static int BrokenBranches { get; private set; }

    public static bool Counts(string flag) => flag != null && (flag.StartsWith(Prefix, StringComparison.Ordinal) || flag.StartsWith(KnowledgeLedger.Prefix, StringComparison.Ordinal)
                                                               || flag == StoryChapters.FlagRemember);

    /// <summary>The story lane's ledger (Story/KnowledgeLedger, data/story/knowledge.json) says which facts the player knows
    /// now; each one is written here as its knows.&lt;id&gt; flag, so it survives a restart and a Clean load can trim it.
    /// Called before every save is written and before every load.</summary>
    public static int Absorb()
    {
        int n = 0;
        foreach (var id in KnowledgeLedger.Snapshot()) if (Record(KnowledgeLedger.Prefix + id)) n++;   // no flag now: knows.* is set only by a Remember
        return n;
    }

    /// <summary>This playthrough's id; made (and stored as ws.playthrough) the first time it is needed.</summary>
    public static string Playthrough
    {
        get
        {
            var id = WorldState.Get(IdKey);
            if (id.Length > 0) return id;
            id = $"{(ulong)Time.GetUnixTimeFromSystem():x}{GD.Randi() & 0xFFFF:x4}";
            WorldState.Set(IdKey, id);
            return id;
        }
    }

    static string PathOf(string id) => $"{Dir}/{id}.json";

    static bool _hooked;
    /// <summary>Safe to call many times: from now on a fact flag set anywhere is written to the ledger.</summary>
    public static void Hook()
    {
        if (_hooked) return;
        _hooked = true;
        StoryFlags.FlagSet += f => { if (Counts(f)) Learn(f); };
    }

    static void Ensure()
    {
        var id = Playthrough;
        if (_facts != null && _id == id) return;
        _id = id; _facts = new(); _seq = 0; BrokenBranches = 0;
        var path = PathOf(id);
        if (!FileAccess.FileExists(path)) return;
        var json = new Json();
        if (json.Parse(FileAccess.GetFileAsString(path)) != Error.Ok || json.Data.VariantType != Variant.Type.Dictionary)
        { GD.PushWarning($"[knowledge] {path} unreadable; starting the ledger empty"); return; }
        var d = json.Data.AsGodotDictionary();
        _seq = d.ContainsKey("seq") ? d["seq"].AsInt64() : 0;
        BrokenBranches = d.ContainsKey("broken") ? d["broken"].AsInt32() : 0;
        if (d.ContainsKey("facts"))
            foreach (var kv in d["facts"].AsGodotDictionary()) _facts[kv.Key.AsString()] = kv.Value.AsInt64();
    }

    static void Write()
    {
        DirAccess.MakeDirRecursiveAbsolute(ProjectSettings.GlobalizePath(Dir));
        var facts = new Godot.Collections.Dictionary();
        foreach (var (k, v) in _facts) facts[k] = v;
        var d = new Godot.Collections.Dictionary { ["schema"] = 1, ["playthrough"] = _id, ["seq"] = _seq, ["broken"] = BrokenBranches, ["facts"] = facts };
        SaveSystem.WriteSafely(PathOf(_id), EngineCalls.Json(d, "  "));
    }

    /// <summary>The number the ledger stands at now (a save records it).</summary>
    public static long Mark { get { Ensure(); return _seq; } }
    public static bool Knows(string fact) { Ensure(); return _facts.ContainsKey(fact); }
    public static IReadOnlyCollection<string> Facts { get { Ensure(); return _facts.OrderBy(kv => kv.Value).Select(kv => kv.Key).ToList(); } }
    /// <summary>Oriid's card 12/13: Remember is offered once Chapter 1 has ended (the dream after the writ), for this playthrough.</summary>
    public static bool RememberUnlocked => Knows(StoryChapters.FlagRemember) || StoryFlags.Has(StoryChapters.FlagRemember);

    /// <summary>12/13: may this save be loaded with Remember? Yes once its playthrough has unlocked it (the ledger file
    /// says so), or the save itself is past the unlock. Reads the file without switching the ledger in memory.</summary>
    public static bool RememberOpenFor(SaveData s)
    {
        if (s == null) return false;
        if (s.Flags.Contains(StoryChapters.FlagRemember)) return true;
        string pre = WorldState.ValuePrefix + IdKey + "=";
        var id = s.Flags.FirstOrDefault(f => f.StartsWith(pre, StringComparison.Ordinal))?[pre.Length..] ?? "";
        if (id.Length == 0) return false;
        if (_facts != null && _id == id) return _facts.ContainsKey(StoryChapters.FlagRemember);
        var path = PathOf(id);
        if (!FileAccess.FileExists(path)) return false;
        var json = new Json();
        return json.Parse(FileAccess.GetFileAsString(path)) == Error.Ok && json.Data.VariantType == Variant.Type.Dictionary
               && json.Data.AsGodotDictionary() is { } d && d.ContainsKey("facts") && d["facts"].AsGodotDictionary().ContainsKey(StoryChapters.FlagRemember);
    }

    /// <summary>Learn a fact (true when it is new). Also sets its flag, so talk files can read it at once.</summary>
    public static bool Learn(string fact)
    {
        if (!Counts(fact)) return false;
        Ensure();
        if (!StoryFlags.Has(fact)) StoryFlags.Set(fact);   // the flag hook comes back here and stops below
        return Record(fact);
    }
    /// <summary>Write a fact to the ledger without touching the flags. True when it is new.</summary>
    static bool Record(string fact)
    {
        Ensure();
        if (_facts.ContainsKey(fact)) return false;
        _facts[fact] = ++_seq;
        Write();
        return true;
    }

    /// <summary>Clean load: forget what was learned after <paramref name="mark"/> (the broken branch). Returns how many went.</summary>
    public static int TrimTo(long mark)
    {
        Ensure();
        var gone = _facts.Where(kv => kv.Value > mark).Select(kv => kv.Key).ToList();
        foreach (var f in gone) _facts.Remove(f);
        if (gone.Count > 0) BrokenBranches++;
        _seq = Math.Min(_seq, Math.Max(0, mark));
        Write();
        return gone.Count;
    }

    /// <summary>Remember: every fact in the ledger is a flag again. Returns how many were missing from the loaded save.</summary>
    public static int Recall()
    {
        Ensure();
        int n = 0;
        foreach (var f in _facts.Keys) if (!StoryFlags.Has(f)) { StoryFlags.Set(f); n++; }
        return n;
    }

    /// <summary>Tests: drop this playthrough's ledger file and the cached copy.</summary>
    public static void ForgetAll()
    {
        Ensure();
        var p = PathOf(_id);
        if (FileAccess.FileExists(p)) DirAccess.RemoveAbsolute(ProjectSettings.GlobalizePath(p));
        _facts = null; _id = "";
    }
}

/// <summary>
/// 12/13 saves lane: the vessel limit (Oriid's RuneScape scale idea, card 12/13). A Remember load carries the soul back into
/// a past body, but that body can only hold so much: the normal Soul Level for that point (data/saves/vessel.json, or the
/// save's own level when higher) plus <see cref="Constants.VesselOver"/>, and at least <see cref="Constants.VesselMinOver"/>
/// levels over. Anything above it becomes an Echo: Soul XP paid back on top of each gain until it is used up.
/// </summary>
public static class Vessel
{
    public const string EchoKey = "soul.echo";
    public const string Path = "res://data/saves/vessel.json";
    static Dictionary<string, int> _normal;

    public static int Normal(string act)
    {
        if (_normal == null)
        {
            _normal = new();
            var json = new Json();
            if (FileAccess.FileExists(Path) && json.Parse(FileAccess.GetFileAsString(Path)) == Error.Ok && json.Data.VariantType == Variant.Type.Dictionary
                && json.Data.AsGodotDictionary() is { } d && d.ContainsKey("normalByAct"))
                foreach (var kv in d["normalByAct"].AsGodotDictionary()) _normal[kv.Key.AsString()] = kv.Value.AsInt32();
        }
        return _normal.GetValueOrDefault(act ?? "", 1);
    }

    /// <summary>The highest Soul Level the body at this save can hold.</summary>
    public static int Cap(int saveLevel, string act)
    {
        int b = Math.Max(Math.Max(1, saveLevel), Normal(act));
        return Math.Max(b + Constants.VesselMinOver, (int)Math.Ceiling(b * (1f + Constants.VesselOver)));
    }

    /// <summary>Soul XP needed to reach a level (the growth table, or the flat prototype formula without it).</summary>
    public static float XpFor(int level)
    {
        if (level <= 1) return 0f;
        if (Growth.Levels.Length == 0) Growth.Load();
        return Growth.Levels.Length == 0 ? (level - 1) * Constants.SoulXpPerLevel : Growth.Levels[Math.Min(level, Growth.Levels.Length) - 1];
    }
    /// <summary>The most Soul XP a body at level <paramref name="cap"/> holds (just short of the next level).</summary>
    public static float MaxXpAt(int cap) => Growth.Levels.Length > 0 && cap >= Growth.Levels.Length ? float.MaxValue : XpFor(cap + 1) - 1f;

    // ---- the Echo: kept as a plain number while playing, mirrored to ws.soul.echo so saves carry it
    public static float Echo { get; private set; }
    static bool _installed;
    public static void Install()
    {
        if (_installed) return;
        _installed = true;
        Remiris.Skills.SoulProgress.Boost = gain =>
        {
            if (Echo <= 0f || gain <= 0f) return 0f;
            float b = Math.Min(Echo, gain * Constants.EchoRate);
            SetEcho(Echo - b);
            return b;
        };
    }
    public static void SetEcho(float v)
    {
        float before = Echo;
        Echo = Math.Max(0f, v);
        if ((int)before != (int)Echo || (Echo == 0f) != (before == 0f)) WorldState.Set(EchoKey, (int)Math.Ceiling(Echo));
    }
    /// <summary>After a load: the Echo is what the save says.</summary>
    public static void ReadFromFlags() => Echo = WorldState.GetInt(EchoKey);
}

/// <summary>
/// 12/13 saves lane: the two reloads (Oriid's card 12/13). Both put the world, items, gold and quests back to the save.
/// <b>Remember</b> (keep knowledge; offered from the end of Chapter 1) keeps the ledger and the soul's power up to the
/// vessel limit; <b>Clean load</b> is a broken branch: the ledger is trimmed back to the save and nothing comes along.
/// Each load path calls <see cref="Prepare"/> before the save's flags go in and <see cref="Finish"/> after its character
/// sheet is applied.
/// </summary>
public static class Rewind
{
    public enum Mode { Clean, Remember }
    /// <summary>Set with the save the menus are loading (SaveSystem.Load).</summary>
    public static Mode Pending = Mode.Clean;
    public static int Remembers { get; private set; }
    public static int CleanLoads { get; private set; }
    /// <summary>The last Remember: (facts recalled, levels carried over the save, Echo XP made).</summary>
    public static (int Facts, int Levels, float Echo) LastRemember { get; private set; }
    public static string LastLine { get; private set; } = "";

    static float _curXp;
    static string _curSheet = "";
    static Mode _mode;

    /// <summary>Before the save's flags load: take what the soul holds now (statics survive the scene change).</summary>
    public static void Prepare()
    {
        _mode = Pending == Mode.Remember && Knowledge.RememberUnlocked ? Mode.Remember : Mode.Clean;
        Pending = Mode.Clean;
        Knowledge.Absorb();   // what the player knows in this life goes into the ledger before the older save comes in
        _curXp = Remiris.Skills.SoulProgress.Xp;
        _curSheet = _mode == Mode.Remember ? Remiris.Levels.WorldSaves.CharacterJson(null) : "";
    }

    /// <summary>After the save's flags and character sheet are in. Returns the line the player is shown ("" for none).</summary>
    public static string Finish(SaveData s)
    {
        Knowledge.Hook(); Vessel.Install();
        Vessel.ReadFromFlags();
        if (_mode == Mode.Clean)
        {
            CleanLoads++;
            int gone = Knowledge.TrimTo(s?.KnowMark ?? 0);
            LastLine = gone > 0 ? StoryDraft.Get("rewind.clean").Body : "";
            return LastLine;
        }
        Remembers++;
        int facts = Knowledge.Recall();
        float saveXp = Remiris.Skills.SoulProgress.Xp;
        int levels = 0; float echo = 0f;
        if (_curXp > saveXp)
        {
            int saveLevel = Remiris.Skills.SoulProgress.Level;
            string act = WorldState.GetInt("act") is > 0 and var a ? a.ToString() : "prologue";
            int cap = Vessel.Cap(saveLevel, act);
            float carried = Math.Min(_curXp, Vessel.MaxXpAt(cap));
            if (carried >= _curXp && _curSheet.Length > 0) Remiris.Levels.WorldSaves.ApplyCharacter(null, _curSheet);   // all of it fits: skills and attributes come too
            else { Remiris.Skills.SoulProgress.Restore(carried); echo = _curXp - carried; Vessel.SetEcho(Vessel.Echo + echo); }
            levels = Remiris.Skills.SoulProgress.Level - saveLevel;
        }
        WorldState.Add("rewind.remembers");
        LastRemember = (facts, levels, echo);
        LastLine = StoryDraft.Get("rewind.remember").Body;
        return LastLine;
    }
}
