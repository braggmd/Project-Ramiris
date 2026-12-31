using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.Systems;

namespace Remiris.Levels;

/// <summary>[DRAFT - Claude] 12/29. The world city's corrupted blocks (Systems/CityWorksBlocks): one <see cref="DistrictBlock"/>
/// per block in the data, measured from the city's centre, and the clear spots its lost people stand on elsewhere in the
/// city. Built once with the city; each block then looks after itself.</summary>
public partial class RegionKit
{
    public readonly List<DistrictBlock> CityBlocks = new();
    public readonly List<DistrictDress> Dresses = new();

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
        // Oriid's canon (12/29): the Restoration mends nothing near a living root (city property, at dawn: ElementLedger)
        var centre = CityCentre; var into = Level.GlobalBasis.Inverse(); string city = Level.Data?.Scene ?? "";
        World.ElementLedger.Corrupted = (place, at) => (city.Length == 0 || place == city) && into * (at - centre) is var q && CityWorks.Blighted(q.X, q.Z);
        foreach (var q in CityWorks.Quarters)
        {
            if (!CityDistricts.ContainsKey(q.Id) || q.Street == null && !HeartStreetPaths.ContainsKey(q.Id)) continue;
            var dress = new DistrictDress { Name = "Dress_" + q.Id, Kit = this, Data = q };
            AddChild(dress);
            dress.Raise();
            Dresses.Add(dress);
        }
    }

    /// <summary>Dev and pictures: --block-demo=N starts with N homes filled and every other plot corrupted (their trades
    /// fitted out from the second home on).</summary>
    internal static void Demo(CityWorks.CityBlock b, int fill)
    {
        bool first = b.Id == "tallow_lane";
        string[] plots = first ? new[] { "n2", "n1", "s1", "s2", "n3", "s3" } : b.Plots.OrderByDescending(p => p.Id == b.Heart).Select(p => p.Id).ToArray();
        string[] who = first ? new[] { "betka", "dov", "janek", "lise", "wilma", "perrin" } : b.People.Select(p => p.Id).ToArray();
        CityWorks.Find(b.Id, b.People[0].Id);
        if (b.Rule == "petition")
        {   // nobody signs unless it suits them: the layout that suits everybody, given all at once
            foreach (var (plot, w) in Remiris.Debugging.BlockBot.Homes(b).OrderBy(x => x.Key).Take(fill)) { CityWorks.ClearPlot(b.Id, plot); CityWorks.Find(b.Id, w); CityWorks.Settle(b.Id, plot, w, out _); }
            CityWorks.Dawn(); return;
        }
        for (int i = 0; i < Mathf.Min(fill, plots.Length); i++)
        {
            CityWorks.ClearPlot(b.Id, plots[i], force: true); CityWorks.Find(b.Id, who[i]); if (b.Deed > 0) { Purse.Earn(b.Deed, "demo"); CityWorks.BuyDeed(b.Id, plots[i], out _); } CityWorks.Settle(b.Id, plots[i], who[i], out _); CityWorks.Dawn();
            if (fill > 1) { Purse.Earn(b.Person(who[i]).Fit.Cost, "demo"); CityWorks.FitOut(b.Id, who[i], out _); for (int d = 0; d < 3; d++) CityWorks.Dawn(); }
        }
        if (OS.GetCmdlineUserArgs().Contains("--word-demo")) foreach (var p in b.People.Skip(1)) StoryFlags.Set($"works.block.{b.Id}.p.{p.Id}.here");   // everyone not home yet stands at the lantern
        if (!OS.GetCmdlineUserArgs().Contains("--posts-demo")) return;   // 12/30: and everyone at home already at work, in mixed sizes
        for (int i = 0; i < Mathf.Min(fill, who.Length); i++)
        {
            Purse.Earn(200, "demo"); DistrictPosts.OpenPost(who[i], out _);
            for (int d = 0; d < 3; d++) DistrictPosts.Dawn(Remiris.World.CityClock.Day);
        }
    }

    /// <summary>A talk or a story fight has the player: nothing of a block's rises or prompts meanwhile.</summary>
    internal bool BlocksHeld => Talk.Running || HoldTalks;

    void TickBlocks(float d, Vector3 me) { foreach (var b in CityBlocks) b.Tick(d, me); foreach (var q in Dresses) q.Tick(d, me); Lanes?.LifeTick(d, me); }
    bool UseBlocks(Vector3 me) { foreach (var b in CityBlocks) if (b.Use(me)) return true; return Lanes?.Use(me) ?? false; }
    /// <summary>12/31: the lanes, yards and small squares between the high streets, and their people.</summary>
    public SideStreets Lanes { get; private set; }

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
        }) && !(Level.GlobalBasis.Inverse() * (p - CityCentre) is var q0 && SideStreets.Taken(q0.X, q0.Z, 1.5f)) && !Spots.Any(s => Flat(s.At - p) < 7f) && !Places.Values.Any(q => Flat(q - p) < 3f);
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
