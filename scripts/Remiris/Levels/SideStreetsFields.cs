using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Art;
using Remiris.City;
using Remiris.Shared;
using Remiris.Systems;
using Remiris.World;

namespace Remiris.Levels;

/// <summary>[DRAFT - Claude] 12/31. The people of the fields inside the wall (CityFields.cs): on two wide plots in three somebody is at work for the hours that
/// work keeps. They come and go by the field path, and the few bodies the lanes may have are shared with them.</summary>
public partial class SideStreets
{
    static CityFields.Plot FieldOf(Worker w) => CityFields.Plots[w.Field];
    static bool FieldHours(CityFields.Plot p) => CityFields.Hands.TryGetValue(p.Kind, out var h) && Open(CityClock.Hour, h.From, h.To) && (h.Rain || !Wet);
    /// <summary>Does anybody ever work here?</summary>
    public static bool Worked(int plot) => CityFields.Plots[plot] is var p && p.W >= 20f && plot % 3 != 2 && CityFields.Hands.ContainsKey(p.Kind);

    IEnumerable<(string id, float d, Func<Worker> make)> FieldHands(Vector3 me)
    {
        if (CityFields.Off) yield break;
        for (int i = 0; i < CityFields.Plots.Count; i++)
        {
            var p = CityFields.Plots[i]; float d = new Vector2(p.X - me.X, p.Z - me.Z).Length(); if (d > Constants.LaneFolkSee || !Worked(i) || !FieldHours(p)) continue;
            int no = i; var h = CityFields.Hands[p.Kind]; yield return ($"field{i}", d, () => new Worker { Field = no, Who = h.Who, Job = h.Job, District = p.District, Lines = h.Lines, Seed = 5200 + no });
        }
    }

    /// <summary>Where a plot is worked from, clear of what stands on it, in its own frame (its way in is toward -Z).</summary>
    public static Vector3[] FieldStands(CityFields.Plot p, int seed)
    {
        var solid = BlockLook.TreesIn(p.Kind, p.W, p.D); var (r, _) = BlockLook.Bulk(p.Kind); float need = r <= 0f ? 3.6f : r + 0.7f; var rng = new Random(seed); var all = new List<Vector3>();
        bool water = p.Kind is "pond" or "reeds", pit = p.Kind == "clay", tents = p.Kind == "butts";
        for (int t = 0; t < 200 && all.Count < 3; t++)
        {
            float x = (float)(rng.NextDouble() - 0.5) * (p.W - 4f), z = (float)(rng.NextDouble() - 0.5) * (p.D - 5f); if (tents) z = -p.D * 0.5f + 3.6f; if (p.Kind is "graves" or "park") x = Mathf.Clamp(x, -0.7f, 0.7f);
            if (p.Kind == "graves") z = Mathf.Min(z, p.D * 0.5f - 5f); if (p.Kind is "beans" or "vines") z = -p.D * 0.5f + 0.7f; if (p.Kind == "frames") z = Mathf.Round(z / 3.6f) * 3.6f + (-p.D * 0.5f + 4.2f) % 3.6f;
            if (water && Sq(x / (p.W * 0.5f - 1.8f)) + Sq(z / (p.D * 0.5f - 1.8f)) < 1f || pit && Sq((x + p.W * 0.06f) / (p.W * 0.44f)) + Sq(z / (p.D * 0.44f)) < 1f || pit && x > p.W * 0.5f - 4f) continue;
            if (solid.Any(s => s.DistanceTo(new(x, z)) < need) || all.Any(a => Flat(a, new(x, 0f, z)) < 2.5f)) continue; all.Add(new(x, Floor, z));
        }
        if (all.Count == 0) all.Add(new(0f, Floor, -p.D * 0.5f + 0.9f)); return all.ToArray();
        static float Sq(float v) => v * v;
    }

    void PlaceInField(Worker w, bool walkIn)
    {
        var p = FieldOf(w); var f = p.Frame; w.Stands = FieldStands(p, w.Seed).Select(q => f * q).ToArray(); w.Pos = w.Stands[0]; w.Face = f.Basis * (p.Kind is "beans" or "vines" or "butts" ? Vector3.Back : new Vector3(w.Seed % 2 == 0 ? 1f : -1f, 0f, 0.2f)); if (!walkIn) return;
        var way = FieldWay(w, w.Stands[0]); way.Reverse(); w.State = "coming"; w.Pos = way[0]; foreach (var q in way.Skip(1)) w.Way.Enqueue(q); w.Way.Enqueue(w.Stands[0]);
    }
    /// <summary>Out by the near side and along the path to the next cart way.</summary>
    static List<Vector3> FieldWay(Worker w, Vector3 from)
    {
        var p = FieldOf(w); var f = p.Frame; float z = -p.D * 0.5f, side = w.Seed % 2 == 0 ? 1f : -1f; var l = f.AffineInverse() * from;
        return new() { f * new Vector3(BlockLook.Fenced(p.Kind) ? 0f : l.X, Floor, z + 1f), f * new Vector3(BlockLook.Fenced(p.Kind) ? 0f : l.X, Floor, z - 3f), f * new Vector3(side * (p.W * 0.5f + 14f), Floor, z - 3.2f) };
    }
}
