using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Field;
using Remiris.Items;
using Remiris.Player;
using Remiris.Shared;
using Remiris.UI;

namespace Remiris.Debugging;

/// <summary>
/// v6 Debug Room phase 1 (Researcher's plan §2, GW's call): ONE stable debug API, a thin layer over the existing F2
/// DebugMenu functions - the menu, the room's buttons and the ScenarioRunner all call the same code. Once a function
/// exists its name and meaning don't change (scenarios and notes keep working).
/// </summary>
public static class Dbg
{
    public static readonly List<(string key, string value)> Logged = new();
    static PlayerController P => Remiris.Coop.PlayableRoster.Seat1(Engine.GetMainLoop() as SceneTree);
    static DebugMenu Menu => P?.DebugUi;

    /// <summary>Spawn an enemy def id ("thrall_warden", "pack_hunter"...) or "dummy" / "teacher". pos is world feet.
    /// state: "Idle" (live) / "Frozen"; aiMode: "Live" / "Blind".</summary>
    public static Node3D Spawn(string id, Vector3 pos, string state = "Idle", string aiMode = "Live")
    {
        var p = P; if (p == null) return null;
        if (id is "dummy" or "teacher")
        {
            var d = Menu.SpawnDummy();
            if (d == null) return null;
            d.GlobalPosition = pos + Vector3.Up * 0.05f;
            if (id == "teacher" && d is Remiris.World.TrainingDummy td) { td.IsTeacher = true; td.Name = "Teacher" + td.Name; }
            return d;
        }
        var root = p.Owner ?? p.GetParent();
        var to = p.GlobalPosition - pos;
        var e = EnemyAI.Spawn(root, id, pos + Vector3.Up * 0.05f, Mathf.Atan2(-to.X, -to.Z));
        e.Target = p;
        if (state == "Frozen") e.Freeze_(true);
        if (aiMode == "Blind") e.Blind = true;
        return e;
    }

    /// <summary>Set a named value: kid.health / kid.hits, player.health, difficulty (Harsh / Easier), child (bool),
    /// kid_powers, early_powers, grab.zone_start (deg), grab.stun (true / false / chance), overload_seal, ambient_c,
    /// raining, attr.&lt;Name&gt;, skill.learn.</summary>
    public static bool SetState(string path, Variant value)
    {
        var p = P;
        switch (path)
        {
            case "difficulty": StealthTuning.Mode = value.AsString() == "Easier" ? Difficulty.Easier : Difficulty.Harsh; return true;
            case "child": Menu?.SetChildMode(value.AsBool()); return true;
            case "kid_powers": Menu?.SetKidPowers(value.AsBool()); return true;
            case "early_powers": SaveFlags.EarlyPowers = value.AsBool(); return true;
            case "kid.health": case "player.health": p?.Health.SetCurrent((float)value.AsDouble()); return true;
            case "grab.zone_start": GrabRules.ForceZoneStart = (float)value.AsDouble(); return true;
            case "grab.stun": GrabRules.ForceStun = value.AsString() switch { "true" or "True" => true, "false" or "False" => false, _ => null }; return true;
            case "overload_seal": FeatureFlags.OverloadSeal = value.AsBool(); return true;
            case "ambient_c": Remiris.World.Ground.AmbientC = (float)value.AsDouble(); return true;
            case "raining": WeatherHooks.Raining = value.AsBool(); return true;
            case "skill.learn": return Remiris.Skills.Skills.Learn(value.AsString());
            case "combo.unlock": Remiris.Skills.ComboGlyphs.Unlocked.Add("combo." + value.AsString()); return true;   // v6.1 placeholder combos (debug unlock)
            case "blade": if (p != null && !p.HasBlade) p.Inventory.TryAdd(ItemDatabase.Create(ItemDatabase.GuardBlade)); return true;
        }
        if (path.StartsWith("attr.") && System.Enum.TryParse<Remiris.Skills.Attr>(path[5..], out var a)) { Remiris.Skills.Skills.Attrs.Base[a] = value.AsInt32(); return true; }
        GD.PushWarning($"[Dbg] unknown SetState path '{path}'");
        return false;
    }

    /// <summary>A checkpoint / pad name ("Checkpoint_DbgHub", "Checkpoint_DbgDuel", any yard / plaza checkpoint) or
    /// "x,y,z".</summary>
    public static bool Teleport(string padOrPos)
    {
        var parts = padOrPos.Split(',');
        if (parts.Length == 3 && P != null) { P.TeleportTo(new Vector3(parts[0].ToFloat(), parts[1].ToFloat(), parts[2].ToFloat()), P.Rotation.Y); return true; }
        return Menu?.Teleport(padOrPos) ?? false;
    }

    /// <summary>Loadouts: "rocks" (a full stack), "refill" (health / stamina / energy), "blade", "default".</summary>
    public static void Give(string loadoutId)
    {
        var p = P; if (p == null) return;
        switch (loadoutId)
        {
            case "rocks":
                Menu.GiveRocks();
                {   // put the stack in the off hand so the throw works at once (the scenario / room loadout)
                    var off = p.Caster.PrimaryHand == Remiris.Field.Hand.Right ? Remiris.Inventory.EquipSlot.LeftHand : Remiris.Inventory.EquipSlot.RightHand;
                    var st = p.Inventory.Items.FirstOrDefault(i => i.Item.Def.Id == ItemDatabase.DebrisRock)?.Item;
                    if (st != null && p.Inventory.Equipped(off)?.Def.Id != ItemDatabase.DebrisRock) p.Inventory.EquipTo(st, off);
                }
                break;
            case "refill": p.DebugRefill(); break;
            case "tech":   // 12/11 Ramiris tech weapons: all three into the pack, the Shard Sling in the off hand
                foreach (var t in Remiris.Combat.TechWeapons.All)
                    if (p.Inventory.CountOf(t.Id) == 0) p.Inventory.TryAdd(ItemDatabase.Create(t.Id));
                {
                    var off = p.Caster.PrimaryHand == Remiris.Field.Hand.Right ? Remiris.Inventory.EquipSlot.LeftHand : Remiris.Inventory.EquipSlot.RightHand;
                    var sl = p.Inventory.Items.FirstOrDefault(i => i.Item.Def.Id == Remiris.Combat.TechWeapons.SlingId)?.Item;
                    if (sl != null) p.Inventory.EquipTo(sl, off);
                }
                break;
            case "blade": SetState("blade", true); break;
            case "default": p.Inventory.LoadDefault(); break;
        }
    }
    public static void TimeScale(float s) => Menu?.SetTimeScale(s);
    public static void God(bool on) => Menu?.SetGod(on);
    /// <summary>"me" (refill + hub), "pen" (clear enemies), "arena" (both + reset statics + dry the mud).</summary>
    public static void Reset(string tier)
    {
        if (tier is "pen" or "arena") Menu?.ClearEnemies();
        if (tier is "me" or "arena") { Give("refill"); Teleport("Checkpoint_DbgHub"); }
        if (tier == "arena")
        {
            GrabRules.Reset(); WeatherHooks.Reset(); Remiris.World.Ground.Reset();
            foreach (var d in Remiris.World.DirtPatch.All.ToArray()) d.Dry();
        }
    }
    public static void Log(string key, Variant value) { Logged.Add((key, value.ToString())); GD.Print($"[Dbg] {key} = {value}"); }
}
