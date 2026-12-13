using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.Core;
using Remiris.Inventory;
using Remiris.Items;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Skills;
using Sk = Remiris.Skills.Skills;

namespace Remiris.Levels;

/// <summary>v9 front end (12/04, quests thread [DRAFT]): saving and loading in the block-out levels (the open world, the
/// labyrinths, the slice). Before this, a save needed the plaza's Prologue run, so Pause > Save in the world said
/// "Nothing to save here" and nothing on the overworld ever autosaved.
/// A world save is an ordinary <see cref="SaveData"/> with Phase "world" and Checkpoint = the level's name, so it shares
/// the slot screen, Continue, the .bak safety and save format v2. The purse rides in the flags (ws.money); with a guest in,
/// the "players" rows carry both seats' marks (<see cref="Remiris.Coop.GuestSaves"/>).
/// Checkpoints (the CHECKPOINT · AUTO slot): on entering a level, on lighting a waystone, at a rest, and every
/// <see cref="Constants.WorldAutosaveMinutes"/> minutes out of a fight. Auto save off in Settings turns all of them off.</summary>
public partial class WorldSaves : Node
{
    public const string Phase = "world";
    public static WorldSaves Instance { get; private set; }
    /// <summary>Play time carried across world saves (seconds).</summary>
    public static float PlayTime;
    public static int Checkpoints { get; private set; }
    public static string LastWhy { get; private set; } = "";
    /// <summary>Who and where: set by <see cref="BlockoutScene"/> (tests set them directly).</summary>
    public PlayerController Player;
    public Func<Blockout> LevelOf = () => null;
    Blockout Lvl => LevelOf?.Invoke();
    float _sinceAuto;
    ulong _lastWrite;

    public override void _EnterTree()
    {
        Instance = this; SaveSystem.WorldCapture = Capture; SaveSystem.WorldRefusal = Why; SaveSystem.WorldSafe = SafeNow; StoryFlags.FlagSet += OnFlag;
        Remiris.Systems.Knowledge.Hook(); Remiris.Systems.Vessel.Install(); Remiris.Systems.Meters.Hook();   // 12/13: the ledger, the Echo, City standing
    }
    public override void _ExitTree()
    {
        StoryFlags.FlagSet -= OnFlag;
        if (Instance != this) return;
        Instance = null; SaveSystem.WorldCapture = null; SaveSystem.WorldRefusal = null; SaveSystem.WorldSafe = null;
    }

    public override void _Process(double delta)
    {
        if (Player == null || GetTree().Paused) return;
        PlayTime += (float)delta;
        _sinceAuto += (float)delta;
        if (_sinceAuto >= Constants.WorldAutosaveMinutes * 60f && !Player.InCombat && Why() == "") Checkpoint("timer");
        SafeTick((float)delta);
    }

    // ---- 12/13 saves lane: never into a fight, and a new district is a checkpoint
    SaveData _safe;
    float _safeT, _zoneT;
    string _zone = "";
    public static int ZoneCheckpoints { get; private set; }
    /// <summary>While the player is in a fight, the snapshot from just before it (a save then writes that); else null.</summary>
    public SaveData SafeNow() => Player != null && IsInstanceValid(Player) && Player.InCombat ? _safe : null;
    void SafeTick(float d)
    {
        if (Player.InCombat) return;
        _safeT -= d;
        if (_safeT <= 0f && Why() == "") { _safeT = Constants.SafeSnapshotEvery; _safe = Capture(SaveSystem.Checkpoint); if (_safe != null) _safe.Kind = "safe"; }
        _zoneT -= d;
        if (_zoneT > 0f) return;
        _zoneT = 1f;
        string z = LocationLine();
        if (z == _zone) return;
        bool first = _zone.Length > 0 && z.Length > 0 && Remiris.Story.WorldState.GetInt("zone.seen.world/" + z) == 0;
        _zone = z;
        if (!first) { if (z.Length > 0) Remiris.Story.WorldState.Set("zone.seen.world/" + z, 1); return; }
        Remiris.Story.WorldState.Set("zone.seen.world/" + z, 1);   // a new district or region: a respawn point and a checkpoint
        Player.SetReturnPoint(Player.GlobalPosition + Vector3.Up * 0.05f, Player.Rotation.Y);
        if (Checkpoint("zone")) ZoneCheckpoints++;
    }

    /// <summary>A waystone lit (travel.*) or a rest taken (rest.*) writes the checkpoint.</summary>
    void OnFlag(string f)
    {
        if (f == null || Player == null) return;
        if (f.StartsWith("travel.") || f.StartsWith("rest.")) CallDeferred(MethodName.CheckpointDeferred, f.StartsWith("travel.") ? "waystone" : "rest");
    }
    void CheckpointDeferred(string why) => Checkpoint(why);

    /// <summary>Write the checkpoint slot now (if auto save is on and nothing forbids it). True when written.</summary>
    public bool Checkpoint(string why)
    {
        _sinceAuto = 0f;
        if (!GameOptions.AutoSave || Why() != "") return false;
        ulong now = Time.GetTicksMsec();
        if (why != "timer" && _lastWrite > 0 && now - _lastWrite < 5000) return false;   // entering the city lights its station too: one write
        _lastWrite = now;
        if (!SaveSystem.AutoSaveWorld(null, why == "timer" ? "auto" : why)) return false;
        Checkpoints++; LastWhy = why;
        Remiris.UI.Toasts.Show(Remiris.UI.Toasts.Kind.Saving);
        return true;
    }

    /// <summary>"" when a save may be taken here, else the reason shown on the slot screen.</summary>
    public string Why()
    {
        var p = Player;
        if (p == null || !IsInstanceValid(p) || Lvl == null) return SaveRules.NoRun;
        if (p.CutsceneLock) return SaveRules.Cutscene;
        if (SaveRules.LockInCombat && p.InCombat) return SaveRules.Combat;
        return "";
    }

    /// <summary>The level as a save: the level's name is the checkpoint, the player's spot and facing the place.</summary>
    public SaveData Capture(string slot)
    {
        var p = Player;
        if (p == null || Lvl == null) return null;
        Remiris.World.ElementLedger.Flush();
        Remiris.Systems.SaveV2.BeforeWrite();
        return new SaveData
        {
            Slot = slot,
            Version = GameTitle.Build,
            Phase = Phase,
            Checkpoint = Lvl.Data.Name,
            Location = LocationLine(),
            Difficulty = Remiris.AI.StealthTuning.Mode.ToString(),
            SavedUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            PlayTime = PlayTime,
            X = p.GlobalPosition.X, Y = p.GlobalPosition.Y, Z = p.GlobalPosition.Z, Yaw = p.Rotation.Y,
            Flags = StoryFlags.All.Where(f => f != Remiris.Coop.CoopText.TwoFlag).ToList(),
            Schema = Remiris.Coop.SaveSchema.Current,
            SeedHex = PlaythroughSeed.Hex,
            SeedSchema = PlaythroughSeed.Schema,
            SeedResolved = PlaythroughSeed.ResolvedJson(),
            SeedOverrides = string.Join(",", PlaythroughSeed.Overrides),
            SeedSource = PlaythroughSeed.Source,
            SlotRecords = Remiris.Coop.GuestSaves.RecordsForSave(),
            Character = CharacterJson(p),
            Exact = true,   // 12/13: the world always puts the player back on the spot
            KnowMark = Remiris.Systems.Knowledge.Mark,
            Zone = Lvl.Data.Name,
        };
    }

    // ---------------------------------------------------------------- the character sheet
    public sealed class Sheet
    {
        public float Xp { get; set; }
        public Dictionary<string, int> Attrs { get; set; } = new();
        public Dictionary<string, int> Merged { get; set; } = new();
        public Dictionary<string, float> Skills { get; set; } = new();
        public List<string> Learned { get; set; } = new();
        public List<string> Story { get; set; } = new();
        public List<string> Pack { get; set; } = new();   // "id*count"
        public string Left { get; set; } = "";
        public string Right { get; set; } = "";
        public string Magazine { get; set; } = "";
        public bool TwoHanded { get; set; }
    }

    static string Stack(ItemInstance i) => i == null ? "" : i.Count > 1 ? $"{i.Def.Id}*{i.Count}" : i.Def.Id;
    static ItemInstance Unstack(string s)
    {
        if (string.IsNullOrEmpty(s)) return null;
        int star = s.IndexOf('*');
        string id = star < 0 ? s : s[..star];
        int n = star < 0 ? 1 : int.TryParse(s[(star + 1)..], out var c) ? c : 1;
        return ItemDatabase.All.ContainsKey(id) ? ItemDatabase.Create(id, n) : null;
    }

    public static string CharacterJson(PlayerController p)
    {
        var sh = new Sheet { Xp = Remiris.Skills.SoulProgress.Xp };
        foreach (var a in Enum.GetValues<Attr>()) { sh.Attrs[a.ToString()] = Sk.Attrs.Base[a]; sh.Merged[a.ToString()] = Sk.Attrs.Permanent[a]; }
        foreach (var (id, st) in Sk.State) { if (st.Xp > 0f) sh.Skills[id] = st.Xp; if (st.Learned) sh.Learned.Add(id); }
        sh.Story.AddRange(Sk.StoryUnlocked);
        var inv = p?.Inventory;
        if (inv != null)
        {
            foreach (var pl in inv.Items) sh.Pack.Add(Stack(pl.Item));
            sh.TwoHanded = inv.TwoHandedEquipped;
            sh.Left = Stack(inv.LeftHand); sh.Right = sh.TwoHanded ? "" : Stack(inv.RightHand); sh.Magazine = Stack(inv.EquippedMagazine);
        }
        return JsonSerializer.Serialize(sh);
    }

    /// <summary>Put a saved sheet back on the player: XP, attributes, skills, then the pack and the hands.</summary>
    public static bool ApplyCharacter(PlayerController p, string json)
    {
        if (string.IsNullOrEmpty(json)) return false;
        Sheet sh;
        try { sh = JsonSerializer.Deserialize<Sheet>(json); } catch (JsonException) { return false; }
        if (sh == null) return false;
        Remiris.Skills.SoulProgress.Restore(sh.Xp);
        Remiris.Skills.AttrFold.Restore(Sk.Attrs, sh.Attrs, sh.Merged);   // 12/09: a sheet from before the three-stat fold comes back with its points free
        Sk.State.Clear();
        foreach (var (id, xp) in sh.Skills) Sk.Of(id).Xp = xp;
        foreach (var id in sh.Learned) Sk.Of(id).Learned = true;
        Sk.StoryUnlocked.Clear(); foreach (var s in sh.Story) Sk.StoryUnlocked.Add(s);
        var inv = p?.Inventory;
        if (inv == null) return true;
        inv.Clear();
        foreach (var s in sh.Pack) if (Unstack(s) is { } it) inv.TryAdd(it);
        if (Unstack(sh.Left) is { } l) { inv.TryAdd(l); inv.EquipTo(l, EquipSlot.LeftHand); if (sh.TwoHanded) inv.TwoHand(EquipSlot.LeftHand); }
        if (Unstack(sh.Right) is { } r) { inv.TryAdd(r); inv.EquipTo(r, EquipSlot.RightHand); }
        if (Unstack(sh.Magazine) is { } mg) { inv.TryAdd(mg); inv.EquipTo(mg, EquipSlot.Magazine); }
        return true;
    }

    /// <summary>The slot's place line: the district or region on the overworld, else the level's own name.</summary>
    public string LocationLine()
    {
        var lvl = Lvl;
        if (lvl == null) return "";
        if (lvl.Kit is RegionKit rk && Player != null)
        {
            var at = Player.GlobalPosition;
            foreach (var (id, (c, r)) in rk.DistrictAt)
                if (new Vector2(at.X - c.X, at.Z - c.Z).Length() <= r)
                    return Remiris.Systems.WorldMap.Districts.FirstOrDefault(d => d.Id == id)?.Name ?? Pretty(id);
            var m = Remiris.Systems.WorldMap.PlayerAt?.Invoke();
            var reg = m is { } xz ? Remiris.Systems.WorldMap.RegionAt(xz.x, xz.z) : null;
            return reg?.Name ?? "The wilds";
        }
        return Pretty(lvl.Data.Name);
    }

    public static string Pretty(string id) => string.IsNullOrEmpty(id) ? "" : char.ToUpperInvariant(id[0]) + id[1..].Replace('_', ' ');

    /// <summary>Called by <see cref="BlockoutScene"/> on a save waiting to load (Phase "world"): flags, difficulty and the
    /// seed before the level is built (doors and kits read the flags), then the level the save was made in.</summary>
    public static string BeginLoad(SaveData s)
    {
        Remiris.Systems.SaveV2.AfterRead(s);
        if (Enum.TryParse<Remiris.AI.Difficulty>(s.Difficulty, out var diff)) Remiris.AI.StealthTuning.Mode = diff;
        Remiris.Systems.Rewind.Prepare();   // 12/13: Remember or Clean load reads the soul before the save goes in
        StoryFlags.Load(s.Flags);
        PlaythroughSeed.Restore(s.SeedHex, PlaythroughSeed.ParseMap(s.SeedResolved), (s.SeedOverrides ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries), s.SeedSource);
        PlayTime = s.PlayTime;
        Remiris.Coop.GuestSaves.Restore(s.SlotRecords);
        Remiris.Systems.SaveV2.NoteLoaded();   // 12/04: derived quest state resyncs (owed talks, tree tiers, party flags)
        Loads++;
        return s.Checkpoint;
    }
    public static int Loads { get; private set; }
}
