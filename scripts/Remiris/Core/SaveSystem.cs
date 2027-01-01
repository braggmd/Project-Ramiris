using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.AI;

namespace Remiris.Core;

/// <summary>
/// v5.6 save rules - ALL in one place. Oriid (v5.6): manual save ANYWHERE, ANYTIME - no danger or combat lock. The only
/// refusal left is "there is nothing to save" (no Festival run active: title screen / test yard). The lock switches below
/// are kept (all OFF) so a later rule change is one line.
/// The checkpoint slot is written only by auto save (flee start + every checkpoint, Settings > Saves > auto save) and can
/// only be loaded.
/// </summary>
public static class SaveRules
{
    public static bool LockInCombat = false, LockInCutscene = false, LockWhenGrabbed = false;   // Oriid v5.6: all off
    public static readonly AiState[] CombatStates = { AiState.Chase, AiState.Windup, AiState.Strike, AiState.Recover, AiState.Circle, AiState.Approach };
    public const string NoRun = "Nothing to save here - start a New Game first", Cutscene = "Can't save during a cutscene",
        Held = "Can't save while grabbed or stunned", Combat = "Can't save during combat or a chase", Ok = "",
        SafeMoment = "Saved the moment before this fight";   // 12/13: a save asked for mid-fight

}

/// <summary>One save (JSON in user://saves/&lt;slot&gt;.json + a &lt;slot&gt;.png thumbnail).</summary>
public sealed class SaveData
{
    public string Slot = "", Version = "", Phase = "festival", Checkpoint = "Checkpoint_PlazaStart", Location = "", Difficulty = "Harsh";
    public long SavedUnix;
    public float PlayTime, X, Y, Z, Yaw;
    public int HitsLeft = 3, Rocks;
    public bool HasBlade;
    /// <summary>v6 cult-path hook (NG+ secret: the hidden cultist's stone wakes the powers early). Separate from the
    /// debug KidHasPowers; the kid can cast if either is set.</summary>
    public bool EarlyPowers;
    public List<string> Flags = new();
    public string SeedHex = "";
    public int SeedSchema;
    public string SeedResolved = "";
    public string SeedOverrides = "";
    public string SeedSource = "";
    /// <summary>0 means a save written before the co-op split. <see cref="Remiris.Coop.SaveSchema.Migrate"/> lifts it.</summary>
    public int Schema;
    /// <summary>v9 front end: seat 1's character in a world save (Soul XP, attributes, skills, the pack and hands) as JSON.
    /// Empty on Prologue saves (the child has no character sheet). <see cref="Remiris.Levels.WorldSaves"/> writes and reads it.</summary>
    public string Character = "";
    /// <summary>Per-slot records. Null on a single-player save, so an old file still loads.</summary>
    public List<SlotRecord> SlotRecords;
    /// <summary>12/13 saves lane: how the save was made (manual, quick, auto, zone, door, safe). Old files read "".</summary>
    public string Kind = "";
    /// <summary>12/13: true when the player's spot and facing are put back on load (a save made in free play). A chapter-start
    /// autosave or an old file leaves it false and the chapter places the player as it always did.</summary>
    public bool Exact;
    /// <summary>12/13: where the playthrough's knowledge ledger stood when this was saved (<see cref="Remiris.Systems.Knowledge"/>).
    /// A Clean load trims the ledger back to it; Remember keeps the ledger whole.</summary>
    public long KnowMark;
    /// <summary>12/13: the zone the save was made in (a level, district or room), for the slot line and the zone autosaves.</summary>
    public string Zone = "";

    public Godot.Collections.Dictionary ToDict()
    {
        var d = new Godot.Collections.Dictionary
        {
            ["slot"] = Slot,
            ["version"] = Version,
            ["phase"] = Phase,
            ["checkpoint"] = Checkpoint,
            ["location"] = Location,
            ["difficulty"] = Difficulty,
            ["saved_unix"] = SavedUnix,
            ["playtime"] = PlayTime,
            ["x"] = X,
            ["y"] = Y,
            ["z"] = Z,
            ["yaw"] = Yaw,
            ["hits"] = HitsLeft,
            ["rocks"] = Rocks,
            ["blade"] = HasBlade,
            ["early_powers"] = EarlyPowers,
            ["flags"] = new Godot.Collections.Array(Flags.Select(f => Variant.From(f))),
            ["save_schema"] = Schema,
            ["playthrough_seed"] = SeedHex,
            ["seed_schema_version"] = SeedSchema,
            ["seed_resolved"] = SeedResolved,
            ["seed_overrides"] = SeedOverrides,
            ["seed_source"] = SeedSource,
        };
        if (!string.IsNullOrEmpty(Character)) d["character"] = Character;
        if (Kind.Length > 0) d["kind"] = Kind;
        if (Exact) d["exact"] = true;
        if (KnowMark > 0) d["know_mark"] = KnowMark;
        if (Zone.Length > 0) d["zone"] = Zone;
        if (SlotRecords != null && SlotRecords.Count > 0)
        {
            var rows = new Godot.Collections.Array();
            foreach (var r in SlotRecords)
                rows.Add(new Godot.Collections.Dictionary { ["id"] = r.Id, ["profile"] = r.Profile, ["xp"] = r.Xp, ["romance_locked"] = r.RomanceLocked, ["marks"] = r.Marks });
            d["players"] = rows;
        }
        return d;
    }
    public static SaveData FromDict(Godot.Collections.Dictionary d)
    {
        string S(string k, string def = "") => d.ContainsKey(k) ? d[k].AsString() : def;
        float F(string k) => d.ContainsKey(k) ? (float)d[k].AsDouble() : 0f;
        var s = new SaveData
        {
            Slot = S("slot"),
            Version = S("version"),
            Phase = S("phase", "festival"),
            Checkpoint = S("checkpoint", "Checkpoint_PlazaStart"),
            Location = S("location"),
            Difficulty = S("difficulty", "Harsh"),
            SavedUnix = d.ContainsKey("saved_unix") ? d["saved_unix"].AsInt64() : 0,
            PlayTime = F("playtime"),
            X = F("x"),
            Y = F("y"),
            Z = F("z"),
            Yaw = F("yaw"),
            HitsLeft = d.ContainsKey("hits") ? d["hits"].AsInt32() : 3,
            Rocks = d.ContainsKey("rocks") ? d["rocks"].AsInt32() : 0,
            HasBlade = d.ContainsKey("blade") && d["blade"].AsBool(),
            EarlyPowers = d.ContainsKey("early_powers") && d["early_powers"].AsBool(),
            SeedHex = S("playthrough_seed"),
            SeedSchema = d.ContainsKey("seed_schema_version") ? d["seed_schema_version"].AsInt32() : 0,
            SeedResolved = S("seed_resolved"),
            SeedOverrides = S("seed_overrides"),
            SeedSource = S("seed_source"),
            Character = S("character"),
            Schema = d.ContainsKey("save_schema") ? d["save_schema"].AsInt32() : 0,
            Kind = S("kind"),
            Exact = d.ContainsKey("exact") && d["exact"].AsBool(),
            KnowMark = d.ContainsKey("know_mark") ? d["know_mark"].AsInt64() : 0,
            Zone = S("zone"),
        };
        if (d.ContainsKey("flags")) foreach (var f in d["flags"].AsGodotArray()) s.Flags.Add(f.AsString());
        if (d.ContainsKey("players"))
        {
            s.SlotRecords = new List<SlotRecord>();
            foreach (var row in d["players"].AsGodotArray())
            {
                var rd = row.AsGodotDictionary();
                s.SlotRecords.Add(new SlotRecord
                {
                    Id = rd.ContainsKey("id") ? rd["id"].AsString() : "",
                    Profile = rd.ContainsKey("profile") ? rd["profile"].AsString() : "",
                    Xp = rd.ContainsKey("xp") ? rd["xp"].AsInt32() : 0,
                    RomanceLocked = rd.ContainsKey("romance_locked") && rd["romance_locked"].AsBool(),
                    Marks = rd.ContainsKey("marks") ? rd["marks"].AsInt32() : 0,
                });
            }
        }
        return s;
    }
    /// <summary>12/13: the same save under another slot id (a snapshot written to the slot the player picked).</summary>
    public SaveData CopyTo(string slot) { var c = FromDict(ToDict()); c.Slot = slot; return c; }
    /// <summary>v9 front end: the purse in this save (seat 1, from ws.money), and the co-op line when two played.</summary>
    public int PurseMarks => Flags.Select(f => f.StartsWith("ws.money=") && int.TryParse(f["ws.money=".Length..], out var m) ? m : -1).FirstOrDefault(m => m >= 0, 0);
    public string CoopLine => SlotRecords?.FirstOrDefault(r => r.Id == "p2") is { } p2 ? $"Two players  ·  seat 2: {p2.Marks:N0} marks" : "";
    public string DateLine => SavedUnix <= 0 ? "" : DateTimeOffset.FromUnixTimeSeconds(SavedUnix).ToLocalTime().ToString("d MMM yyyy  HH:mm");
    public string PlayLine { get { var t = TimeSpan.FromSeconds(PlayTime); return t.TotalHours >= 1 ? $"{(int)t.TotalHours}h {t.Minutes:00}m" : $"{t.Minutes}m {t.Seconds:00}s"; } }
}

/// <summary>One player's slice of a save, keyed by slot id. Absent from single-player files.</summary>
public sealed class SlotRecord
{
    public string Id = "";
    public string Profile = "";
    public int Xp;
    public bool RomanceLocked;
    /// <summary>v9 front end: this seat's purse when the save was made (seat 1 = ws.money; seat 2 = their own purse).</summary>
    public int Marks;
}

/// <summary>v5.6 save slots: 1 checkpoint (auto save, load only) + 3 manual slots, each with a thumbnail.
/// 12/13 saves lane (Oriid's 12/13 notes): the checkpoint is the newest of three rotating autosaves (auto2 and auto3 keep
/// the two before it), and a quick save slot is written by one button. Manual slots are still SLOT 1-3.</summary>
public static class SaveSystem
{
    public const string Checkpoint = "checkpoint", Quick = "quick", Auto2 = "auto2", Auto3 = "auto3";
    /// <summary>Every slot, in the order the Load screen lists them.</summary>
    public static readonly string[] Slots = { Checkpoint, Auto2, Auto3, Quick, "slot1", "slot2", "slot3" };
    public static readonly string[] ManualSlots = { "slot1", "slot2", "slot3" };
    public static bool IsManual(string slot) => System.Array.IndexOf(ManualSlots, slot) >= 0;
    /// <summary>Written by the game only (autosaves); the player can load them but not write or delete them.</summary>
    public static bool IsAuto(string slot) => slot is Checkpoint or Auto2 or Auto3;
    public static string Dir = "user://saves";
    /// <summary>A load in flight: the plaza scene picks it up in PlazaBoot._Ready.</summary>
    public static SaveData Pending;
    /// <summary>Tests: Load only sets Pending (no scene change).</summary>
    public static bool DryRunLoad;
    public static int Saves { get; private set; }
    public static int AutoSaves { get; private set; }
    public static int QuickSaves { get; private set; }
    public static int Refusals { get; private set; }
    public static string LastRefusal { get; private set; } = "";
    /// <summary>12/13: a note on the last save that worked ("" when plain), e.g. a save asked for mid-fight wrote the safe moment.</summary>
    public static string LastNote { get; private set; } = "";
    public static event Action<string> Saving, Saved;   // slot id

    public static string JsonPath(string slot) => $"{Dir}/{slot}.json";
    public static string ThumbPath(string slot) => $"{Dir}/{slot}.png";
    public static bool Exists(string slot) => FileAccess.FileExists(JsonPath(slot));
    public static bool AnyExists => Slots.Any(Exists);

    public static SaveData Read(string slot)
    {
        if (!Exists(slot)) return null;
        var s = ReadFile(JsonPath(slot));
        if (s != null) { FellBackToBackup = false; return s; }
        // systems 12/02 (settings and saves audit): a damaged file falls back to the copy kept at the last good write.
        s = ReadFile(BackupPath(slot));
        FellBackToBackup = s != null;
        if (s != null) GD.PushWarning($"[save] {slot} could not be read; loaded the backup from the save before it");
        return s;
    }

    /// <summary>True when the last Read had to use the .bak copy (the menu can say "restored from the save before").</summary>
    public static bool FellBackToBackup { get; private set; }
    public static string BackupPath(string slot) => JsonPath(slot) + ".bak";

    static SaveData ReadFile(string path)
    {
        if (!FileAccess.FileExists(path)) return null;
        using var f = FileAccess.Open(path, FileAccess.ModeFlags.Read);
        if (f == null) return null;
        var json = new Json();   // instance parse: a damaged file is reported quietly, not as an engine error
        if (json.Parse(f.GetAsText()) != Error.Ok) return null;
        var v = json.Data;
        return v.VariantType == Variant.Type.Dictionary ? SaveData.FromDict(v.AsGodotDictionary()) : null;
    }
    public static Texture2D Thumb(string slot)
    {
        if (!FileAccess.FileExists(ThumbPath(slot))) return null;
        var img = Image.LoadFromFile(ProjectSettings.GlobalizePath(ThumbPath(slot)));
        return img == null || img.IsEmpty() ? null : ImageTexture.CreateFromImage(img);
    }
    public static void Delete(string slot)
    {
        if (IsAuto(slot)) return;
        foreach (var p in new[] { JsonPath(slot), ThumbPath(slot) }) if (FileAccess.FileExists(p)) DirAccess.RemoveAbsolute(ProjectSettings.GlobalizePath(p));
    }
    public static void DeleteAll() { foreach (var s in Slots) foreach (var p in new[] { JsonPath(s), ThumbPath(s) }) if (FileAccess.FileExists(p)) DirAccess.RemoveAbsolute(ProjectSettings.GlobalizePath(p)); }
    /// <summary>Newest save (Continue on the title screen).</summary>
    public static SaveData Latest => Slots.Select(Read).Where(x => x != null).OrderByDescending(x => x.SavedUnix).ThenByDescending(x => x.PlayTime).FirstOrDefault();

    /// <summary>v9 front end: the block-out levels' save (set by <see cref="Remiris.Levels.WorldSaves"/> while a level is up).</summary>
    public static Func<string, SaveData> WorldCapture;
    public static Func<string> WorldRefusal;
    public static bool InWorld => WorldCapture != null;

    /// <summary>12/09: the campaign chapter running now, when no world level is up (else null).</summary>
    public static Remiris.Story.Campaign CampaignHere()
    {
        if (InWorld) return null;
        var c = Remiris.Story.Campaign.Instance;
        return c != null && GodotObject.IsInstanceValid(c) && c.Chapter.Length > 0 && c.Kid != null ? c : null;
    }
    /// <summary>Why Save Game is refused here (SaveRules.Ok when it isn't), for the pause menu: the campaign, else the
    /// level the player stands in (v10: the old plaza run that once had its own rules is cut).</summary>
    public static string WhyNotHere()
    {
        if (CampaignHere() is { } c) return c.Talking ? "Can't save in the middle of a conversation" : SaveRules.Ok;
        return InWorld ? WorldRefusal?.Invoke() ?? SaveRules.Ok : SaveRules.NoRun;
    }

    /// <summary>Pause > Save Game, the one manual save path: the campaign chapter when one is running, else the level.
    /// 12/13 (Oriid: "save almost anywhere", never into the middle of a fight): a save asked for mid-fight writes the safe
    /// moment just before the fight began (the campaign's or the world's snapshot), and <see cref="LastNote"/> says so.</summary>
    public static string SaveHere(string slot, Image thumb = null)
    {
        LastNote = "";
        if (!IsManual(slot) && slot != Quick) { Refusals++; return LastRefusal = "The checkpoint slot is written by auto save only"; }
        if (CampaignHere() is { } camp)
        {   // 12/09 phase 2: the campaign's chapters save by hand too (they only auto saved at each chapter's start)
            if (camp.Talking) { Refusals++; return LastRefusal = "Can't save in the middle of a conversation"; }
            if (camp.Fighting && camp.SafeSnapshot is { } safe)
            {
                Write(safe.CopyTo(slot), thumb ?? camp.SafeThumb);
                LastNote = SaveRules.SafeMoment;
                return "";
            }
            var cs = BuildCampaign(camp.Chapter, camp.Kid, slot, slot == Quick ? "quick" : "manual", exact: true);
            if (cs == null) { Refusals++; return LastRefusal = SaveRules.NoRun; }
            Write(cs, thumb);
            return "";
        }
        if (!InWorld) { Refusals++; return LastRefusal = SaveRules.NoRun; }
        var why = WorldRefusal?.Invoke() ?? "";
        if (why != "") { Refusals++; return LastRefusal = why; }
        if (WorldSafe?.Invoke() is { } ws)
        {   // mid-fight in the world: the snapshot taken out of the fight
            Write(ws.CopyTo(slot), thumb);
            LastNote = SaveRules.SafeMoment;
            return "";
        }
        var s = WorldCapture(slot);
        if (s == null) { Refusals++; return LastRefusal = SaveRules.NoRun; }
        s.Kind = slot == Quick ? "quick" : "manual";
        Write(s, thumb);
        return "";
    }

    /// <summary>12/13: the world's out-of-fight snapshot while the player is in a fight (null when not fighting).</summary>
    public static Func<SaveData> WorldSafe;

    /// <summary>12/13 (Oriid: "quick save on one button"): the quick slot, by the same rules as Save Game. "" when written.</summary>
    public static string QuickSave()
    {
        var why = SaveHere(Quick);
        if (why == "") QuickSaves++;
        return why;
    }

    /// <summary>The world's checkpoint save (WorldSaves calls it; auto save off = nothing).</summary>
    public static bool AutoSaveWorld(Image thumb = null, string kind = "auto")
    {
        if (!GameOptions.AutoSave || !InWorld) return false;
        var s = WorldSafe?.Invoke() ?? WorldCapture(Checkpoint);   // never into a fight
        if (s == null) return false;
        s = s.CopyTo(Checkpoint); s.Kind = kind;
        WriteAuto(s, thumb);
        return true;
    }

    /// <summary>12/13: the rotating autosaves. The checkpoint moves down to auto2, auto2 to auto3, then the new one is written.</summary>
    public static void WriteAuto(SaveData s, Image thumb = null)
    {
        Rotate();
        Write(s.CopyTo(Checkpoint), thumb);
        AutoSaves++;
    }
    static void Rotate()
    {
        string G(string p) => ProjectSettings.GlobalizePath(p);
        void Move(string from, string to)
        {
            if (!Exists(from)) return;
            foreach (var (f, t) in new[] { (JsonPath(from), JsonPath(to)), (ThumbPath(from), ThumbPath(to)) })
                if (FileAccess.FileExists(f)) DirAccess.CopyAbsolute(G(f), G(t));
            if (Read(to) is { } moved && moved.Slot != to) { moved.Slot = to; WriteSafely(JsonPath(to), EngineCalls.Json(moved.ToDict(), "  ")); }
        }
        Move(Auto2, Auto3);
        Move(Checkpoint, Auto2);
    }

    /// <summary>systems 12/02: write to a .tmp file, keep the old file as .bak, then move the .tmp into place, so a crash or
    /// power cut mid-write never leaves a half-written save. Returns false (old save untouched) if the .tmp can't be written.</summary>
    public static bool WriteSafely(string path, string text)
    {
        string tmp = path + ".tmp", bak = path + ".bak";
        using (var f = FileAccess.Open(tmp, FileAccess.ModeFlags.Write))
        {
            if (f == null) { GD.PushWarning($"[save] could not open {tmp}: {FileAccess.GetOpenError()}"); return false; }
            f.StoreString(text);
            f.Flush();
        }
        string G(string p) => ProjectSettings.GlobalizePath(p);
        if (FileAccess.FileExists(path)) DirAccess.CopyAbsolute(G(path), G(bak));
        var err = DirAccess.RenameAbsolute(G(tmp), G(path));
        if (err != Error.Ok) { GD.PushWarning($"[save] could not move {tmp} into place: {err}"); return false; }
        return true;
    }

    static void Write(SaveData s, Image thumb)
    {
        if (s.KnowMark <= 0) { Remiris.Systems.Knowledge.Absorb(); s.KnowMark = Remiris.Systems.Knowledge.Mark; }
        Saving?.Invoke(s.Slot);
        DirAccess.MakeDirRecursiveAbsolute(ProjectSettings.GlobalizePath(Dir));
        WriteSafely(JsonPath(s.Slot), EngineCalls.Json(s.ToDict(), "  "));
        var img = thumb ?? GrabThumb();
        img.SavePng(ProjectSettings.GlobalizePath(ThumbPath(s.Slot)));
        Saves++;
        Remiris.Coop.GuestSaves.WriteLive();   // v9 co-op: the guest's own file stays current
        Saved?.Invoke(s.Slot);
    }

    /// <summary>320x180 grab of the current frame (a placeholder card when there is no renderer, e.g. headless tests).</summary>
    public static Image GrabThumb()
    {
        Image img = null;
        if (DisplayServer.GetName() != "headless" && Engine.GetMainLoop() is SceneTree t)
            img = t.Root.GetViewport().GetTexture()?.GetImage();
        if (img == null || img.IsEmpty())
        {
            img = Image.CreateEmpty(320, 180, false, Image.Format.Rgb8);
            img.Fill(new Color("#1B2236"));
            img.FillRect(new Rect2I(0, 120, 320, 60), new Color("#C9A44A"));
            return img;
        }
        img.Resize(320, 180, Image.Interpolation.Bilinear);
        if (img.GetFormat() != Image.Format.Rgb8) img.Convert(Image.Format.Rgb8);
        return img;
    }

    /// <summary>The campaign's save: the checkpoint at each chapter's start and each new zone (auto save), or a slot by hand.</summary>
    public static bool SaveCampaign(string chapter, Remiris.Player.PlayerController p, string slot = Checkpoint, Image thumb = null, string kind = "", bool exact = false)
    {
        bool auto = slot == Checkpoint;
        if (auto && !GameOptions.AutoSave || p == null) return false;
        var s = BuildCampaign(chapter, p, slot, kind.Length > 0 ? kind : auto ? "auto" : "manual", exact);
        if (s == null) return false;
        if (auto) WriteAuto(s, thumb); else Write(s, thumb);
        return true;
    }

    /// <summary>12/13: the campaign as a save, without writing it. Now carries the character sheet (Soul XP, skills, the pack
    /// and the hands), the seed, play time and the ledger mark, so a load comes back as it was (it used to drop them).</summary>
    public static SaveData BuildCampaign(string chapter, Remiris.Player.PlayerController p, string slot, string kind, bool exact)
    {
        if (p == null || !GodotObject.IsInstanceValid(p) || string.IsNullOrEmpty(chapter)) return null;
        Remiris.Systems.SaveV2.BeforeWrite();
        return new SaveData
        {
            Slot = slot,
            Version = GameTitle.Build,
            Phase = "campaign",
            Checkpoint = chapter,
            Location = CampaignLocation(chapter),
            Difficulty = StealthTuning.Mode.ToString(),
            SavedUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            PlayTime = Remiris.Levels.WorldSaves.PlayTime,
            X = p.GlobalPosition.X,
            Y = p.GlobalPosition.Y,
            Z = p.GlobalPosition.Z,
            Yaw = p.Rotation.Y,
            Flags = StoryFlags.All.Where(f => f != Remiris.Coop.CoopText.TwoFlag).ToList(),   // v9 co-op: "two players in" is never saved
            Schema = Remiris.Coop.SaveSchema.Current,
            SeedHex = PlaythroughSeed.Hex,
            SeedSchema = PlaythroughSeed.Schema,
            SeedResolved = PlaythroughSeed.ResolvedJson(),
            SeedOverrides = string.Join(",", PlaythroughSeed.Overrides),
            SeedSource = PlaythroughSeed.Source,
            Character = Remiris.Levels.WorldSaves.CharacterJson(p),
            Kind = kind,
            Exact = exact,
            KnowMark = Remiris.Systems.Knowledge.Absorb() >= 0 ? Remiris.Systems.Knowledge.Mark : 0,
            Zone = Remiris.Story.Campaign.Instance?.Zone ?? "",
        };
    }
    /// <summary>The slot line: the chapter the player sees (12/13), and the zone when there is one.</summary>
    static string CampaignLocation(string chapter)
    {
        var label = Remiris.Story.StoryChapters.Label(Remiris.Story.StoryChapters.OfAct(Remiris.Story.Campaign.ActOf(chapter)));
        var zone = Remiris.Story.Campaign.Instance?.ZoneName ?? "";
        return zone.Length > 0 && label.Length > 0 ? $"{label}  ·  {zone}" : label;
    }

    /// <summary>Load a slot: the plaza scene is (re)loaded and the run resumes from the save.</summary>
    public static bool Load(string slot, SceneTree tree, bool remember = false)
    {
        var s = Read(slot);
        if (s == null) return false;
        Pending = s;
        Remiris.Systems.Rewind.Pending = remember ? Remiris.Systems.Rewind.Mode.Remember : Remiris.Systems.Rewind.Mode.Clean;   // 12/13: Remember or Clean load
        tree.Paused = false;
        if (DryRunLoad) return true;
        if (s.Phase == Remiris.Levels.WorldSaves.Phase)
        {   // v9 front end: a world save loads the block-out scene, which builds the saved level and takes Pending
            if (SceneSwitcher.Instance != null) SceneSwitcher.Instance.Load(Remiris.Levels.BlockoutScene.ScenePath);
            else tree.ChangeSceneToFile(Remiris.Levels.BlockoutScene.ScenePath);
            return true;
        }
        if (SceneSwitcher.Instance != null) SceneSwitcher.Instance.Load(SceneSwitcher.PlazaPath);
        else tree.ChangeSceneToFile(SceneSwitcher.PlazaPath);
        return true;
    }
}
