using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.Json;
using Godot;

namespace Remiris.AI;

/// <summary>v9 AI r10 (OPTION, 12/04): one file for the AI's prototype numbers (data/ai/ai_tuning.json), so tuning after
/// a playtest is data only. Each group names a class and the public static fields it sets; the file is read at boot
/// (SystemsBoot). A missing file leaves the code's own values; an unknown group or field is reported, never guessed.
/// The file is written from the code's values (<see cref="Dump"/>) and a test keeps the two in step.</summary>
public static class AiTuning
{
    public const string Path = "res://data/ai/ai_tuning.json";

    /// <summary>Group name to (class, fields). Only these are tunable from the file.</summary>
    public static readonly (string group, Type type, string[] fields)[] Groups =
    {
        ("stealth", typeof(StealthWorld), new[] { "ShroudSight", "SpotterSight", "LitFireReach", "LampPool", "AlertRadius", "AlarmRadius", "AlarmDelay", "WarySeconds", "SearchSeconds", "WaryRate", "SearchRate", "AlarmTension" }),
        ("slip_past", typeof(StealthGates), new[] { "Approach", "InsideReach", "GuardReach", "Far", "HeardAware" }),
        ("coop", typeof(CoopAi), new[] { "ThreatSwitch", "ThreatFloor", "ThreatReach", "ThreatFade", "ReviverReach", "DownedMercyHp" }),
        ("navigation", typeof(AiNav), new[] { "Repath", "CornerReach", "AgentRadius", "FightHalf" }),
        ("stuck", typeof(EnemyAI), new[] { "StuckPocket", "StuckRunGap", "StuckEscalateAfter", "StuckOutBack", "StuckOutSide", "FallDepth", "StuckAtTarget" }),
        ("companion_life", typeof(Remiris.Story.CompanionCombat), new[] { "IdleAfter", "RestAfter", "SleepAfter", "SneakBack", "FireRing", "FireLook", "ShelterLook", "TownFollow", "IdleOff", "PlaceReach", "SettlementReach", "CampReach", "WarmFirst" }),
        ("crowds", typeof(Remiris.Levels.RegionKit), new[] { "BodiesPerStep" }),
        // r11c: the squad, attack-turn, director and companion-fight numbers moved here from code. The turn budget
        // itself (ai.ticket_budget), witness memory and morale stay on the in-game tuning panel (LiveTuning).
        ("squads", typeof(Remiris.Shared.Constants), new[] { "AiSquadRadius", "AiCalloutRadius", "AiCalloutDelay", "AiWhiteoutCallout", "AiCorpseSight", "AiCorpseSeconds", "AiSlackSeconds", "AiPackPanicSeconds", "AiPackRoutAtOrBelow", "AiFleeDespawn", "AiHazardLook", "AiSetupWary" }),
        ("attack_turns", typeof(AttackTickets), new[] { "WeightHulk", "WeightBinder", "WeightWarden", "WeightBeast", "WeightSkirler" }),
        ("director", typeof(Remiris.Shared.Constants), new[] { "AiDirectorPeakBonus", "AiDirectorMercyHp", "AiDirectorMercySeconds", "AiDirectorRelaxSeconds", "AiStormTension", "AiFireTension", "AiFireTensionReach", "AiFogAmbushReach", "AiFogAmbushMax" }),
        ("director_pacing", typeof(PacingDirector.Fight), new[] { "LullTickets", "BreatherTickets", "PeakAfter", "PeakHp", "PeakCalmDamage", "PeakSeconds", "PeakEndDamage", "LullSeconds", "MercyCooldown" }),
        ("road", typeof(PacingDirector.Road), new[] { "RoadQuietSeconds" }),
        ("townsfolk", typeof(Remiris.Shared.Constants), new[] { "LifePanicSeconds", "LifePanicSpeed", "LifeScreamReach", "LifeHazardReach" }),
        ("companion_fight", typeof(Remiris.Shared.Constants), new[] { "CompanionStandOff", "CompanionTargetHold", "CompanionThreatReach", "CompanionSwingClear", "CompanionSetupEvery", "CompanionSetupCallGap", "CompanionShockReach" }),
    };

    public static readonly List<string> Problems = new();
    public static int Set { get; private set; }

    static FieldInfo Field(Type t, string name) => t.GetField(name, BindingFlags.Public | BindingFlags.Static);

    /// <summary>Read the file (or the given text) and set the fields. Returns how many were set.</summary>
    public static int Load(string text = null)
    {
        Problems.Clear(); Set = 0;
        if (text == null)
        {
            if (!FileAccess.FileExists(Path)) return 0;
            text = FileAccess.GetFileAsString(Path);
        }
        JsonDocument doc;
        try { doc = JsonDocument.Parse(text, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true }); }
        catch (Exception ex) { Problems.Add("ai_tuning.json: " + ex.Message); GD.PushWarning("[ai] " + Problems[^1]); return 0; }
        foreach (var g in doc.RootElement.EnumerateObject())
        {
            if (g.Name.StartsWith("_")) continue;   // _note and the like
            int gi = Array.FindIndex(Groups, x => x.group == g.Name);
            if (gi < 0) { Problems.Add($"unknown group '{g.Name}'"); continue; }
            var (_, type, fields) = Groups[gi];
            foreach (var f in g.Value.EnumerateObject())
            {
                var fi = Array.IndexOf(fields, f.Name) >= 0 ? Field(type, f.Name) : null;
                if (fi == null || f.Value.ValueKind != JsonValueKind.Number) { Problems.Add($"unknown or bad field '{g.Name}.{f.Name}'"); continue; }
                if (fi.FieldType == typeof(float)) fi.SetValue(null, (float)f.Value.GetDouble());
                else if (fi.FieldType == typeof(int)) fi.SetValue(null, (int)Math.Round(f.Value.GetDouble()));
                else { Problems.Add($"'{g.Name}.{f.Name}' is not a number field"); continue; }
                Set++;
            }
        }
        foreach (var p in Problems) GD.PushWarning("[ai] tuning: " + p);
        return Set;
    }

    /// <summary>The code's current values as the file's text.</summary>
    public static string Dump()
    {
        var root = new SortedDictionary<string, object> { ["_note"] = "v9 AI tuning (OPTION, PROTOTYPE numbers). Read at boot by AI/AiTuning.cs; unknown keys are reported." };
        foreach (var (group, type, fields) in Groups)
        {
            var o = new Dictionary<string, object>();
            foreach (var f in fields)
            {
                var fi = Field(type, f);
                if (fi == null) { Problems.Add($"code has no field {type.Name}.{f}"); continue; }
                o[f] = fi.GetValue(null);
            }
            root[group] = o;
        }
        return JsonSerializer.Serialize(root, new JsonSerializerOptions { WriteIndented = true }) + "\n";
    }
}
