using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Story;
using Remiris.Systems;
using Remiris.World;

namespace Remiris.Levels;

/// <summary>[DRAFT - Claude] 12/30. The city's rail (overworld.json: "rail stations early", decided 12/02). Each high street has a
/// line with a stop at the Ring and one at the district's mouth: Use at either rides to the other for a fare by the line's
/// length (prices.json railFare, less the King's Works' and the trades' share, CityWorks "rail"). The last car goes at eleven,
/// so the hours of the watch are walked. No ride with a warrant of two or more, in a fight, or to a district shut to the player.
/// It also tells the elements how well the city puts its fires out (CityWorks "fire_douse").</summary>
public partial class CityRail : Node3D
{
    public sealed class Stop { public string District = ""; public bool Ring; public Vector3 At; public Stop Other; public float Metres; }
    public readonly List<Stop> Stops = new();
    public RegionKit Kit;
    public static CityRail Instance { get; private set; }
    public int Rides { get; private set; }
    public string Prompt { get; private set; } = "";
    public Func<bool> Busy = () => false;
    float _slow, _age; bool _laid;

    public static CityRail Attach(RegionKit k, Func<bool> busy)
    {
        if (Instance != null && IsInstanceValid(Instance)) Instance.QueueFree();
        var r = new CityRail { Name = "CityRail", Kit = k, Busy = busy ?? (() => false) };
        k.Level.AddChild(r);
        return r;
    }
    public override void _EnterTree() => Instance = this;
    public override void _ExitTree() { if (Instance == this) { Instance = null; ElementWorld.Grid.DouseIn(Vector3.Zero, 0f, 1f); } }

    void Lay()
    {
        foreach (var (d, path) in Kit.HeartStreetPaths)
        {
            if (!Kit.CityDistricts.ContainsKey(d) || path.Count < 2) continue;   // the Citadel's road has no rail
            float len = RegionKit.PathLength(path);
            if (Spot(path, 14f, 1f) is not { } a || Spot(path, len - 14f, -1f) is not { } b) continue;
            var ring = new Stop { District = d, Ring = true, At = a, Metres = len }; var end = new Stop { District = d, At = b, Metres = len, Other = ring };
            ring.Other = end;
            Stops.Add(ring); Stops.Add(end);
            Raise(ring); Raise(end);
            Cars.Add(Hang(d, path, len, ring, end));
        }
    }

    static Vector3? Spot(List<Vector3> path, float at, float step)
    {
        for (int i = 0; i < 16; i++)
        {
            var p = RegionKit.PathPoint(path, at + i / 2 * 3f * step, i % 2 == 0 ? -7.4f : 7.4f);
            if (!Campaign.StreetBlocked(p + Vector3.Up * 0.1f, 1.2f)) return p;
        }
        return null;
    }

    static StandardMaterial3D _deck, _iron, _sign;
    void Raise(Stop s)
    {
        _deck ??= new StandardMaterial3D { AlbedoColor = new Color("#6A5640"), Roughness = 0.9f };
        _iron ??= new StandardMaterial3D { AlbedoColor = new Color("#3C4650"), Metallic = 0.5f, Roughness = 0.5f };
        _sign ??= new StandardMaterial3D { AlbedoColor = new Color("#C9A24A"), Roughness = 0.6f };
        var root = new Node3D { Name = $"RailStop_{s.District}_{(s.Ring ? "ring" : "end")}" };
        AddChild(root); root.GlobalPosition = s.At;
        void Part(Vector3 size, Vector3 at, Material m) => root.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size }, Position = at, MaterialOverride = m, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        Part(new Vector3(2.4f, 0.08f, 2.4f), new Vector3(0f, 0.22f, 0f), _deck);
        Part(new Vector3(0.12f, 2.9f, 0.12f), new Vector3(0.9f, 1.45f, 0.9f), _iron);
        Part(new Vector3(0.9f, 0.5f, 0.06f), new Vector3(0.9f, 2.6f, 0.9f), _sign);
        root.AddChild(new Label3D { Text = s.Ring ? Campaign.PlaceName(s.District) + " line" : "Ring line", Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, FontSize = 40, PixelSize = 0.006f, OutlineSize = 10, Position = new Vector3(0.9f, 3.2f, 0.9f), VisibilityRangeEnd = 45f });
    }

    // ------------------------------------------------------------------ the cars (looks only: a ride is still the fare and a fade)
    public sealed class Car { public string District = ""; public Node3D Body; public List<Vector3> Way = new(); public float Len, At, Wait; public bool Back; public MeshInstance3D Lamps; }
    public readonly List<Car> Cars = new();
    static StandardMaterial3D _paint, _glow, _cable;

    /// <summary>A cable over the middle of the street from stop to stop, down to the deck at both ends, and one car that hangs from it.
    /// Up there nothing on the ground is in its way.</summary>
    Car Hang(string d, List<Vector3> path, float len, Stop ring, Stop end)
    {
        _paint ??= new StandardMaterial3D { AlbedoColor = new Color("#5B2F2A"), Roughness = 0.7f };
        _glow ??= new StandardMaterial3D { AlbedoColor = new Color("#FFD99A"), EmissionEnabled = true, Emission = new Color("#FFC36B"), EmissionEnergyMultiplier = 0.9f };
        _cable ??= new StandardMaterial3D { AlbedoColor = new Color("#22262B"), Metallic = 0.4f, Roughness = 0.6f };
        var c = new Car { District = d, Wait = Constants.RailCarWait * (Cars.Count * 0.37f % 1f) };
        c.Way.Add(ring.At);
        for (float t = 14f + Constants.RailCarRise; t <= len - 14f - Constants.RailCarRise; t += 12f) c.Way.Add(RegionKit.PathPoint(path, t) + Vector3.Up * Constants.RailCarHeight);
        c.Way.Add(end.At);
        c.Len = RegionKit.PathLength(c.Way);
        // the cable, one mesh a line
        const float roof = 2.75f, half = 0.035f;
        var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles);
        for (int i = 1; i < c.Way.Count; i++)
        {
            var a = c.Way[i - 1] + Vector3.Up * roof; var b = c.Way[i] + Vector3.Up * roof; var box = new BoxMesh { Size = new Vector3(half * 2f, half * 2f, a.DistanceTo(b)) };
            st.AppendFrom(box, 0, new Transform3D(Basis.LookingAt((b - a).Normalized(), Vector3.Up), (a + b) * 0.5f));
        }
        AddChild(new MeshInstance3D { Name = "Cable_" + d, Mesh = st.Commit(), MaterialOverride = _cable, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, TopLevel = true });
        // the car: its body in one mesh, its windows in another
        Mesh Boxes(params (Vector3 Size, Vector3 At)[] parts)
        {
            var s = new SurfaceTool(); s.Begin(Mesh.PrimitiveType.Triangles);
            foreach (var (size, at) in parts) s.AppendFrom(new BoxMesh { Size = size }, 0, new Transform3D(Basis.Identity, at));
            return s.Commit();
        }
        c.Body = new Node3D { Name = "RailCar_" + d }; c.Body.AddToGroup("no_batch"); AddChild(c.Body);
        c.Body.AddChild(new MeshInstance3D { Mesh = Boxes((new(1.8f, 0.9f, 3.6f), new(0f, 0.75f, 0f)), (new(2f, 0.16f, 3.9f), new(0f, 2.15f, 0f)), (new(0.14f, 0.8f, 0.14f), new(0.83f, 1.6f, 1.73f)), (new(0.14f, 0.8f, 0.14f), new(-0.83f, 1.6f, 1.73f)),
            (new(0.14f, 0.8f, 0.14f), new(0.83f, 1.6f, -1.73f)), (new(0.14f, 0.8f, 0.14f), new(-0.83f, 1.6f, -1.73f)), (new(0.12f, 0.6f, 0.12f), new(0f, 2.45f, 1.1f)), (new(0.12f, 0.6f, 0.12f), new(0f, 2.45f, -1.1f))), MaterialOverride = _paint, VisibilityRangeEnd = 170f });
        c.Lamps = new MeshInstance3D { Mesh = Boxes((new(1.6f, 0.75f, 3.3f), new(0f, 1.6f, 0f))), MaterialOverride = _glow, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeEnd = 170f };
        c.Body.AddChild(c.Lamps);
        Place(c);
        return c;
    }

    static void Place(Car c)
    {
        var at = RegionKit.PathPoint(c.Way, c.At); var on = Flat(RegionKit.PathPoint(c.Way, Mathf.Min(c.Len, c.At + 1f)) - RegionKit.PathPoint(c.Way, Mathf.Max(0f, c.At - 1f)));
        c.Body.GlobalPosition = at + Vector3.Up * 0.26f;
        if (on.LengthSquared() > 0.01f) c.Body.GlobalRotation = new Vector3(0f, Mathf.Atan2(on.X, on.Z), 0f);
    }

    void CarTick(Car c, float d, bool runs)
    {
        c.Lamps.Visible = runs;
        if (!runs && c.At <= 0f) return;   // the last car sleeps at the Ring
        if (c.Wait > 0f) { c.Wait -= d; return; }
        c.At = Mathf.Clamp(c.At + (c.Back ? -d : d) * Constants.RailCarPace, 0f, c.Len);
        if (c.At <= 0f || c.At >= c.Len) { c.Back = c.At > 0f; c.Wait = Constants.RailCarWait; }
        Place(c);
    }

    /// <summary>What a ride on this line costs now.</summary>
    public static int Fare(float metres) => Mathf.Max(1, Mathf.RoundToInt(Purse.Service("railFare", 3) * Mathf.Ceil(metres / Constants.RailFarePer) * CityWorks.Mult("rail")));

    public string WhyNot(Stop s)
    {
        float h = CityClock.Hour;
        if (h >= Constants.RailLastCar || h < Constants.RailFirstCar) return "The last car has gone. The first one leaves at five";
        if (LawDriver.FastTravelBlocked) return "The clerk looks at you, then at the notice by the window. No ticket";
        if (StreetDangers.IsGuarded(s.District) && !Campaign.PlaceOpen(s.District)) return "Residents only on this line";
        int fare = Fare(s.Metres);
        return Purse.CanPay(fare) ? "" : $"The fare is {fare} marks";
    }

    public bool Ride(Stop s)
    {
        var p = Kit.Level.Player;
        if (WhyNot(s) is { Length: > 0 } no) { p.Post(no + "."); return false; }
        int fare = Fare(s.Metres);
        Purse.Pay(fare, "rail");
        Rides++;
        CityClock.Advance(Constants.RailMinutes);
        var to = Flat(s.Ring ? s.Other.At - s.At : Kit.CityCentre - s.Other.At);
        p.TeleportTo(Campaign.GroundUnder(s.Other.At + Vector3.Up * 2f, 6f) + Vector3.Up * 0.1f, Mathf.Atan2(-to.X, -to.Z));
        p.Velocity = Vector3.Zero;
        p.Post($"The car rattles up the line. {(s.Ring ? Campaign.PlaceName(s.District) : "The Lumen Ring")}, {fare} marks.");
        return true;
    }
    static Vector3 Flat(Vector3 v) => new(v.X, 0f, v.Z);

    public Stop Near(Vector3 at) { foreach (var s in Stops) if (Flat(s.At - at).Length() < Constants.BlockUseReach && Mathf.Abs(s.At.Y - at.Y) < 2.5f) return s; return null; }

    public override void _PhysicsProcess(double delta) => Tick((float)delta);
    public void Tick(float d)
    {
        if (!_laid) { if ((_age += d) < 0.4f) return; _laid = true; Lay(); }   // the city's bodies are in the physics space first
        if ((_slow -= d) <= 0f) { _slow = 1f; ElementWorld.Grid.DouseIn(Kit.CityCentre, Kit.CityRadius, CityWorks.Mult("fire_douse")); }
        bool runs = CityClock.Hour < Constants.RailLastCar && CityClock.Hour >= Constants.RailFirstCar;
        foreach (var c in Cars) CarTick(c, d, runs);
        Prompt = "";
        var p = Kit.Level.Player;
        if (p == null || !IsInstanceValid(p) || p.ChildMode || p.CutsceneLock || p.InCombat || Busy() || Near(p.GlobalPosition) is not { } s) return;
        Prompt = WhyNot(s) is { Length: > 0 } no ? no : $"{Remiris.UI.Keys.Bracket(InputActions.Use)}  Ride to {(s.Ring ? Campaign.PlaceName(s.District) : "the Lumen Ring")}, {Fare(s.Metres)} marks";
        p.Hud?.SetRingPrompt(Prompt);
        if (InputMap.HasAction(InputActions.Use) && Input.IsActionJustPressed(InputActions.Use)) Ride(s);
    }
}
