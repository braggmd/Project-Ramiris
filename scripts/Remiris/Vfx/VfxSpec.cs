using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using Godot;

namespace Remiris.Vfx;

/// <summary>One effect row of the art thread's VFX build spec (data/vfx/vfx_spec_v1.json, vault
/// Claude/art/VFX_build_spec_v1_OPTION.md): look (shader, core / mid / edge ramp, mask), life, amount, the pool cap
/// ("Max live" = Inst), size range, where it emits, how it moves, and its light if it has one.</summary>
public sealed class VfxRow
{
    public string Id = "", Group = "", Name = "", Shader = "add", Shape = "puff", Emit = "", Motion = "", Note = "";
    public Color[] Ramp = { Colors.White, Colors.White, Colors.White };
    public float Life = 1f, SizeMin = 0.2f, SizeMax = 0.4f;
    public int Amount = 10, Inst = 4;
    public bool HasLight;
    public Color LightColor = Colors.White;
    public float LightEnergy = 1f, LightRange = 4f;
    public string Flicker = "";
    /// <summary>A fire light: counts toward the 6 fire lights per view, never the 2 shared ones.</summary>
    public bool FireLight => HasLight && Flicker == "fire";
    /// <summary>Plays once and is done (bursts, shatters, breaks); the rest run while their source lasts.</summary>
    public bool OneShot =>
        Motion.Contains("burst") || Motion.StartsWith("out") || Motion.StartsWith("scale pop") || Motion.StartsWith("3 rings")
        || Group == "destroy" && Id is not ("ds_wood_burning" or "ds_fence_live" or "ds_fence_brittle" or "ds_ice_melt");
    /// <summary>Seconds a flash light stays on ("flash 0.15 s"); 0 = steady.</summary>
    public float FlashSeconds
    {
        get
        {
            if (!Flicker.StartsWith("flash")) return 0f;
            var parts = Flicker.Split(' ');
            return parts.Length > 1 && float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var s) ? s : 0.12f;
        }
    }
}

public static class VfxSpec
{
    public const string Path = "res://data/vfx/vfx_spec_v1.json";
    public static readonly Dictionary<string, VfxRow> Rows = new();
    public static int FireLights = 6, OtherLights = 2, LivePc = 3000, LiveSplit = 1800, LiveDeck = 1500;
    public static float GpuMs = 1.5f;
    public static bool Loaded { get; private set; }

    public static VfxRow Get(string id) { if (!Loaded) Load(); return Rows.GetValueOrDefault(id); }

    public static void Load(List<string> errors = null)
    {
        Loaded = true;
        Rows.Clear();
        if (!FileAccess.FileExists(Path)) { errors?.Add("vfx: no spec at " + Path); return; }
        try
        {
            using var doc = JsonDocument.Parse(FileAccess.GetFileAsString(Path));
            var root = doc.RootElement;
            if (root.TryGetProperty("caps", out var caps))
            {
                if (caps.TryGetProperty("lights", out var l)) { FireLights = Int(l, "fire", 6); OtherLights = Int(l, "other_effect", 2); }
                if (caps.TryGetProperty("particles_live_per_view", out var p)) { LivePc = Int(p, "pc", 3000); LiveSplit = Int(p, "split_pc", 1800); LiveDeck = Int(p, "deck", 1500); }
                if (caps.TryGetProperty("gpu_ms", out var g)) GpuMs = g.GetSingle();
            }
            foreach (var grp in root.GetProperty("groups").EnumerateArray())
            {
                string gid = grp.GetProperty("id").GetString();
                foreach (var r in grp.GetProperty("rows").EnumerateArray())
                {
                    var row = new VfxRow
                    {
                        Id = Str(r, "id"), Group = gid, Name = Str(r, "name"), Shader = Str(r, "shader", "add"), Shape = Str(r, "shape", "puff"),
                        Emit = Str(r, "emit"), Motion = Str(r, "motion"), Note = Str(r, "note"),
                        Life = r.TryGetProperty("life", out var lf) ? lf.GetSingle() : 1f, Amount = Int(r, "amount", 10), Inst = Int(r, "inst", 4),
                    };
                    if (r.TryGetProperty("ramp", out var ramp)) row.Ramp = ramp.EnumerateArray().Select(c => new Color(c.GetString())).ToArray();
                    if (r.TryGetProperty("size", out var sz) && sz.GetArrayLength() == 2) { row.SizeMin = sz[0].GetSingle(); row.SizeMax = sz[1].GetSingle(); }
                    if (r.TryGetProperty("light", out var li) && li.ValueKind == JsonValueKind.Object)
                    {
                        row.HasLight = true;
                        row.LightColor = new Color(Str(li, "color", "#ffffff"));
                        row.LightEnergy = li.TryGetProperty("energy", out var e) ? e.GetSingle() : 1f;
                        row.LightRange = li.TryGetProperty("range", out var rg) ? rg.GetSingle() : 4f;
                        row.Flicker = Str(li, "flicker");
                        if (row.Flicker == "none") row.Flicker = "";
                    }
                    if (row.Ramp.Length != 3) errors?.Add($"vfx {row.Id}: ramp needs 3 colours");
                    if (row.Shader is not ("add" or "mix" or "shadow")) errors?.Add($"vfx {row.Id}: unknown shader {row.Shader}");
                    if (!VfxMasks.Known(row.Shape)) errors?.Add($"vfx {row.Id}: unknown mask {row.Shape}");
                    Rows[row.Id] = row;
                }
            }
        }
        catch (System.Exception ex) when (ex is JsonException or KeyNotFoundException or System.InvalidOperationException) { errors?.Add("vfx: " + ex.Message); }
    }

    static string Str(JsonElement e, string k, string or = "") => e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : or;
    static int Int(JsonElement e, string k, int or) => e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetInt32() : or;
}
