using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Systems;

namespace Remiris.Levels;

/// <summary>[DRAFT - Claude] 12/29. The world city's corrupted blocks (Systems/CityWorksBlocks): one <see cref="DistrictBlock"/>
/// per block in the data, measured from the city's centre, and the clear spots its lost people stand on elsewhere in the
/// city. Built once with the city; each block then looks after itself.</summary>
public partial class RegionKit
{
    public readonly List<DistrictBlock> CityBlocks = new();

    void PlaceBlocks()
    {
        if (CityRadius <= 0f || CityDistricts.Count == 0) return;
        CityWorks.BlockOf("");   // reads the data once
        var demo = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--block-demo="));
        foreach (var b in CityWorks.Blocks)
        {
            var at = CityCentre + Level.GlobalBasis * new Vector3(b.X, 0f, b.Z);
            var node = new DistrictBlock { Name = "Block_" + b.Id, Kit = this, Data = b };
            AddChild(node);
            node.GlobalTransform = new Transform3D(new Basis(Vector3.Up, Level.GlobalRotation.Y + Mathf.DegToRad(b.Yaw)), at);
            if (demo != null && int.TryParse(demo["--block-demo=".Length..], out int fill)) Demo(b, fill);
            node.Raise();
            CityBlocks.Add(node);
        }
    }

    /// <summary>Dev and pictures: --block-demo=N starts with N homes filled and every other plot corrupted (their trades
    /// fitted out from the second home on).</summary>
    static void Demo(CityWorks.CityBlock b, int fill)
    {
        string[] plots = { "n2", "n1", "s1", "s2", "n3", "s3" }, who = { "betka", "dov", "janek", "lise", "wilma", "perrin" };
        CityWorks.Find(b.Id, "dov");
        for (int i = 0; i < Mathf.Min(fill, plots.Length); i++)
        {
            CityWorks.ClearPlot(b.Id, plots[i]); CityWorks.Find(b.Id, who[i]); CityWorks.Settle(b.Id, plots[i], who[i], out _); CityWorks.Dawn();
            if (fill > 1) { Purse.Earn(b.Person(who[i]).Fit.Cost, "demo"); CityWorks.FitOut(b.Id, who[i], out _); for (int d = 0; d < 3; d++) CityWorks.Dawn(); }
        }
    }

    /// <summary>A talk or a story fight has the player: nothing of a block's rises or prompts meanwhile.</summary>
    internal bool BlocksHeld => Talk.Running || HoldTalks;

    void TickBlocks(float d, Vector3 me) { foreach (var b in CityBlocks) b.Tick(d, me); }
    bool UseBlocks(Vector3 me) { foreach (var b in CityBlocks) if (b.Use(me)) return true; return false; }

    /// <summary>The clear ground nearest to a point in a district: outside every building, and away from other speakers.</summary>
    internal Vector3? ClearSpot(string district, float dx, float dz)
    {
        if (!CityDistricts.TryGetValue(district, out var c)) return null;
        var want = c + Level.GlobalBasis * new Vector3(dx, 0f, dz);
        var near = GetChildren().OfType<CsgBox3D>().Where(b => b.UseCollision && b.Size.Y > 1f && Flat(b.GlobalPosition - want) < 60f + b.Size.Length() * 0.5f).ToList();
        bool Free(Vector3 p) => !near.Any(b =>
        {
            var l = b.GlobalTransform.AffineInverse() * p;
            return Mathf.Abs(l.X) < b.Size.X * 0.5f + 1.5f && Mathf.Abs(l.Z) < b.Size.Z * 0.5f + 1.5f;
        }) && !Spots.Any(s => Flat(s.At - p) < 7f) && !Places.Values.Any(q => Flat(q - p) < 3f);
        for (int ring = 0; ring <= 12; ring++)
            for (int i = 0; i < (ring == 0 ? 1 : 12); i++)
            {
                float a = i * Mathf.Tau / 12f;
                var p = want + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * ring * 3f;
                if (Free(p)) return p;
            }
        return want;
    }
    static float Flat(Vector3 v) => new Vector2(v.X, v.Z).Length();
}
