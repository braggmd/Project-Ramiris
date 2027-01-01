using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;

namespace Remiris.Coop;

/// <summary>Save split for co-op. The live festival save is still <see cref="SaveData"/>. These types are the contract a guest carries to Steam unchanged.</summary>
public static class SaveSchema
{
    public const int Current = 1;
    public const string GuestPrefix = "guest.";
    public static bool IsGuestFlag(string flag) => flag != null && flag.StartsWith(GuestPrefix);

    public readonly record struct Bundle(WorldSave World, CharacterSave Host, GuestProfile Guest);

    /// <summary>Old saves have no save_schema key and load as schema 0. The hook lifts them to <see cref="Current"/>.</summary>
    public static Bundle Migrate(SaveData data)
    {
        data ??= new SaveData();
        var worldFlags = new List<string>();
        var guestDeeds = new List<string>();
        foreach (var flag in data.Flags)
        {
            if (IsGuestFlag(flag)) guestDeeds.Add(flag);
            else worldFlags.Add(flag);
        }
        var hostLoot = new List<string>();
        if (data.HasBlade) hostLoot.Add("blade");
        if (data.Rocks > 0) hostLoot.Add("rocks:" + data.Rocks);
        var world = new WorldSave
        {
            Schema = Current,
            Flags = worldFlags,
            Checkpoint = data.Checkpoint,
            Phase = data.Phase,
            Difficulty = data.Difficulty,
        };
        var host = new CharacterSave { Schema = Current, ProfileId = "host", Loot = hostLoot, TravellerRecord = new List<string>() };
        var deeds = new DeedsRecord();
        foreach (var deed in guestDeeds) deeds.Append(deed);
        var guest = new GuestProfile
        {
            Schema = Current,
            ProfileId = "local-guest",
            Loot = new GuestLoot(),
            Deeds = deeds,
        };
        return new Bundle(world, host, guest);
    }
}

public sealed class WorldSave
{
    public int Schema = SaveSchema.Current;
    public string Checkpoint = "";
    public string Phase = "festival";
    public string Difficulty = "Harsh";
    public List<string> Flags = new();
}

/// <summary>One person's loot and deeds. A local guest and a remote Steam guest use this same shape.</summary>
public sealed class CharacterSave
{
    public int Schema = SaveSchema.Current;
    public string ProfileId = "";
    public int Xp;
    public List<string> Skills = new();
    public List<string> Loot = new();
    public List<string> TravellerRecord = new();
    /// <summary>v9 co-op Trade: this character's own purse (seat 2; seat 1 uses the world's).</summary>
    public int Marks;
    /// <summary>Null means 1. A later option may lower this outside the guest's own save. Not applied anywhere yet.</summary>
    public float? XpMultiplier = 1f;
    public float XpRate => XpMultiplier ?? 1f;

    public Godot.Collections.Dictionary ToDict() => new()
    {
        ["schema"] = Schema,
        ["profile_id"] = ProfileId,
        ["xp"] = Xp,
        ["marks"] = Marks,
        ["xp_multiplier"] = XpRate,
        ["skills"] = new Godot.Collections.Array(Skills.Select(x => Variant.From(x))),
        ["loot"] = new Godot.Collections.Array(Loot.Select(x => Variant.From(x))),
        ["traveller_record"] = new Godot.Collections.Array(TravellerRecord.Select(x => Variant.From(x))),
    };

    public static CharacterSave FromDict(Godot.Collections.Dictionary d)
    {
        var save = new CharacterSave
        {
            Schema = d.ContainsKey("schema") ? d["schema"].AsInt32() : 0,
            ProfileId = d.ContainsKey("profile_id") ? d["profile_id"].AsString() : "",
            Xp = d.ContainsKey("xp") ? d["xp"].AsInt32() : 0,
            Marks = d.ContainsKey("marks") ? d["marks"].AsInt32() : 0,
            XpMultiplier = d.ContainsKey("xp_multiplier") ? (float)d["xp_multiplier"].AsDouble() : 1f,
        };
        if (d.ContainsKey("skills")) foreach (var item in d["skills"].AsGodotArray()) save.Skills.Add(item.AsString());
        if (d.ContainsKey("loot")) foreach (var item in d["loot"].AsGodotArray()) save.Loot.Add(item.AsString());
        if (d.ContainsKey("traveller_record")) foreach (var item in d["traveller_record"].AsGodotArray()) save.TravellerRecord.Add(item.AsString());
        return save;
    }

    public bool SameAs(CharacterSave other)
        => other != null && Schema == other.Schema && ProfileId == other.ProfileId && Xp == other.Xp && Marks == other.Marks
           && XpRate == other.XpRate && Skills.SequenceEqual(other.Skills)
           && Loot.SequenceEqual(other.Loot) && TravellerRecord.SequenceEqual(other.TravellerRecord);
}

/// <summary>Ordinary loot the guest takes home. The exported list is the remote character's loot.</summary>
public sealed class GuestLoot
{
    public List<string> Items = new();
}

/// <summary>
/// Read-only guest.* log for flavour and achievements. Story and quest logic must not read these as flags.
/// <see cref="VisibleToStory"/> is always false so a deed is never a story flag.
/// </summary>
public sealed class DeedsRecord
{
    readonly List<string> _deeds = new();
    public IReadOnlyList<string> Deeds => _deeds;
    public bool VisibleToStory => false;

    public void Append(string entry)
    {
        if (string.IsNullOrEmpty(entry) || !entry.StartsWith(SaveSchema.GuestPrefix) || _deeds.Contains(entry)) return;
        _deeds.Add(entry);
    }
}

/// <summary>Local split-screen seat. <see cref="ExportUnchanged"/> is the remote guest's <see cref="CharacterSave"/>.</summary>
public sealed class GuestProfile
{
    public int Schema = SaveSchema.Current;
    public string ProfileId = "";
    public int Xp;
    public int Marks;
    public List<string> Skills = new();
    public GuestLoot Loot = new();
    public DeedsRecord Deeds = new();
    /// <summary>Null means 1. Reserved for a later reduced rate outside the guest's own save. Not applied yet.</summary>
    public float? XpMultiplier = 1f;
    public float XpRate => XpMultiplier ?? 1f;

    /// <summary>Host story flags and quest state are never stored. Character progress only.</summary>
    public bool NoteHostWorld(string flag) => false;

    public CharacterSave ExportUnchanged() => new()
    {
        Schema = Schema,
        ProfileId = ProfileId,
        Xp = Xp,
        Marks = Marks,
        XpMultiplier = XpRate,
        Skills = new List<string>(Skills),
        Loot = new List<string>(Loot?.Items ?? new List<string>()),
        TravellerRecord = new List<string>(Deeds?.Deeds ?? new List<string>()),
    };

    public static GuestProfile FromCharacter(CharacterSave character)
    {
        var profile = new GuestProfile
        {
            Schema = character?.Schema ?? 0,
            ProfileId = character?.ProfileId ?? "",
            Xp = character?.Xp ?? 0,
            Marks = character?.Marks ?? 0,
            XpMultiplier = character?.XpMultiplier ?? 1f,
            Skills = new List<string>(character?.Skills ?? new List<string>()),
            Loot = new GuestLoot { Items = new List<string>(character?.Loot ?? new List<string>()) },
            Deeds = new DeedsRecord(),
        };
        if (character != null) foreach (var deed in character.TravellerRecord) profile.Deeds.Append(deed);
        return profile;
    }

    public bool SameAs(GuestProfile other)
        => other != null && ExportUnchanged().SameAs(other.ExportUnchanged());

    public void Write(string path)
    {
        var dir = path.GetBaseDir();
        if (!string.IsNullOrEmpty(dir)) DirAccess.MakeDirRecursiveAbsolute(ProjectSettings.GlobalizePath(dir));
        using var file = FileAccess.Open(path, FileAccess.ModeFlags.Write);
        file?.StoreString(EngineCalls.Json(ExportUnchanged().ToDict(), "  "));
    }

    public static GuestProfile Read(string path)
    {
        if (!FileAccess.FileExists(path)) return null;
        using var file = FileAccess.Open(path, FileAccess.ModeFlags.Read);
        if (file == null) return null;
        return Parse(file.GetAsText(), out _);
    }

    /// <summary>KI-18: a guest save goes through the same lift as the world save. Old files (no schema) come up to
    /// <see cref="SaveSchema.Current"/>; a newer schema than this build knows, a broken or truncated file, or wrong value
    /// types give null (the guest starts fresh and the file is left alone) with the reason; out-of-range values are
    /// clamped (XP never below 0, the XP rate 0..1, no empty or duplicate entries, no deeds without the guest prefix).</summary>
    public static GuestProfile Parse(string text, out string why)
    {
        why = "";
        if (string.IsNullOrWhiteSpace(text)) { why = "empty"; return null; }
        var json = new Json();
        if (json.Parse(text) != Error.Ok || json.Data.VariantType != Variant.Type.Dictionary) { why = "not a guest save (broken or truncated)"; return null; }
        var d = json.Data.AsGodotDictionary();
        CharacterSave c;
        try
        {
            foreach (var key in new[] { "skills", "loot", "traveller_record" })
                if (d.ContainsKey(key) && d[key].VariantType != Variant.Type.Array) { why = key + " is not a list"; return null; }
            foreach (var key in new[] { "schema", "xp", "xp_multiplier", "marks" })
                if (d.ContainsKey(key) && d[key].VariantType is not (Variant.Type.Int or Variant.Type.Float)) { why = key + " is not a number"; return null; }
            c = CharacterSave.FromDict(d);
        }
        catch (System.Exception e) { why = "unreadable: " + e.Message; return null; }
        if (c.Schema > SaveSchema.Current) { why = $"made by a newer build (schema {c.Schema})"; return null; }
        c.Schema = SaveSchema.Current;
        c.Xp = System.Math.Max(0, c.Xp);
        c.Marks = System.Math.Max(0, c.Marks);
        c.XpMultiplier = Mathf.Clamp(float.IsFinite(c.XpRate) ? c.XpRate : 1f, 0f, 1f);
        c.Skills = c.Skills.Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().ToList();
        c.Loot = c.Loot.Where(x => !string.IsNullOrWhiteSpace(x)).ToList();
        c.TravellerRecord = c.TravellerRecord.Where(SaveSchema.IsGuestFlag).Distinct().ToList();
        if (string.IsNullOrWhiteSpace(c.ProfileId)) c.ProfileId = "local-guest";
        return FromCharacter(c);
    }
}
