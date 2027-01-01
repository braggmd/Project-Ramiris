using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Art;
using Remiris.Shared;

namespace Remiris.Levels;

/// <summary>[DRAFT - Claude] 12/31. Shop counters, homes for sale and the shelter's way down were bare slabs left from the first world, and hung in the air.
/// Each is raised here as the thing it is, once, when the world's collision can be asked: a covered counter with its trade on it, a cottage with a
/// door, a stone hatch. It turns to where there is room, and moves a few steps off when somebody's wall stands there now.</summary>
public partial class RegionKit
{
    public readonly List<(string id, string kind, Transform3D at)> Counters = new();
    /// <summary>Places that found no room (the walk over the city reports them).</summary>
    public readonly List<string> NoRoom = new();
    float _doorsT; bool _doorsUp; Vector3? _hatchAt;

    void TickDoors(float d)
    {
        if (_doorsUp || (_doorsT += d) < 0.5f || GetWorld3D()?.DirectSpaceState is not { } space) return; _doorsUp = true; Settle(space);
        foreach (var s in Shops)
            if (Room(space, s.At, new(4.8f, 2.8f, 2.6f), out var at)) { s.At = at.Origin; Raise("shop", s.Kind, s.District, s.Id, at); Keep(s, at); } else NoRoom.Add(s.Id);
        foreach (var h in Homes)
            if (Room(space, h.At, new(6.6f, 4.4f, 5.6f), out var at)) { h.At = at.Origin; Raise("home", "", h.Place, h.Id, at); } else NoRoom.Add("home_" + h.Id);
        if (_hatchAt is { } hp) if (Room(space, hp, new(3.6f, 2.6f, 3.2f), out var at)) { if (Doors.FirstOrDefault(x => x.Id == "shelter_door") is { } dr) dr.At = at.Origin; Raise("hatch", "", "warrenrow", "shelter", at); } else NoRoom.Add("shelter");
    }

    /// <summary>City places and speakers were set out by angle and distance, before the houses and the Citadel's hill: any that ended up inside a wall
    /// goes to the nearest open ground, and one left in the air comes down.</summary>
    void Settle(PhysicsDirectSpaceState3D space)
    {
        if (CityRadius <= 0f) return; bool Mine(Vector3 p) => Flat(p - CityCentre) < CityRadius;
        float Top(Vector3 p) { var q = PhysicsRayQueryParameters3D.Create(p with { Y = p.Y + 120f }, p with { Y = CityCentre.Y - 2f }, 1u); if (P != null && IsInstanceValid(P)) q.Exclude = new() { P.GetRid() }; var hit = space.IntersectRay(q); return hit.Count == 0 ? float.NaN : hit["position"].AsVector3().Y; }
        Vector3 Open(Vector3 p)
        {
            for (float r = 0f; r <= 60f; r += 2f) for (int i = 0; i < (r == 0f ? 1 : 16); i++)
                {
                    var o = p + new Vector3(Mathf.Cos(i * Mathf.Tau / 16f), 0f, Mathf.Sin(i * Mathf.Tau / 16f)) * r; float y = Top(o); if (float.IsNaN(y)) continue;
                    if (y < p.Y - 1f && r == 0f && y < CityCentre.Y + 1f) return o with { Y = CityCentre.Y };   // left in the air past the hill's edge
                    if (Mathf.Abs(y - p.Y) < 0.6f && new[] { 0f, 1.57f, 3.14f, 4.71f }.All(a => Mathf.Abs(Top(o + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 1.2f) - p.Y) < 0.6f)) return o;
                }
            return p;
        }
        foreach (var key in Places.Where(kv => Mine(kv.Value)).Select(kv => kv.Key).ToList()) { var to = Open(Places[key]); if (to == Places[key]) continue; Moved.Add($"{key} {Flat(to - Places[key]):0} m"); foreach (var s in Shops.Where(s => s.At == Places[key])) s.At = to; if (key == "warrenrow|shelter") _hatchAt = to; Places[key] = to; }
        foreach (var g in Spots.Where(s => s.Body != null && Mine(s.At) && (s.Id.StartsWith("talk_") || s.Id.StartsWith("works_"))).GroupBy(s => s.Body)) { var from = g.First().At; var to = Open(from); if (to == from) continue; Moved.Add($"{g.First().Id} {Flat(to - from):0} m"); foreach (var s in g) s.At = to; g.Key.GlobalPosition += to - from; }
    }
    /// <summary>What <see cref="Settle"/> moved and how far.</summary>
    public readonly List<string> Moved = new();

    readonly Dictionary<string, Transform3D> _counterAt = new();
    /// <summary>Counters are kept from dawn until night, as their hours are (PassTime.ShopShut).</summary>
    public static bool ShopOpen => Remiris.World.CityClock.Part != Remiris.World.DayPart.Night;
    void Keep(Shop s, Transform3D at)
    {
        _counterAt[s.District + "|" + s.Kind] = at; if (!_lifeOn) return;
        var n = new Npc { Id = "keeper_" + s.Id, District = s.District, Job = s.Kind switch { "bakery" => "bread_seller", "forge" => "smith", _ => "stall_keeper" }, Keeps = s, Word = ShopOpen ? "counter" : "home" };
        _schedules[n.Id] = Npcs.FirstOrDefault(x => x.District == s.District) is { } other ? _schedules[other.Id] : default; n.Pos = Target(n); Npcs.Add(n);
    }
    /// <summary>The keeper stands between the counter and the shelves; everybody else who comes to the shop stays on the street side.</summary>
    Vector3? CounterTarget(Npc n)
    {
        if (n.Keeps is { } s) return _counterAt[s.District + "|" + s.Kind] * new Vector3(0f, 0f, Constants.ShopKeeperIn);
        return ShopWords.Contains(n.Word) && _counterAt.TryGetValue(PlaceKey(n.District, n.Word), out var at) ? at * new Vector3(n.Jitter.X, 0f, -0.9f - Mathf.Abs(n.Jitter.Z) * 0.6f) : null;
    }
    /// <summary>A keeper looks out over the counter, and at a customer who comes up to it.</summary>
    float KeeperFacing(Npc n, Vector3 me)
    {
        var at = _counterAt[n.Keeps.District + "|" + n.Keeps.Kind]; var to = -at.Basis.Z; var l = at.AffineInverse() * me; if (l.Z < 1.4f && l.Length() < 4f) to = me - n.Pos; return Mathf.Atan2(to.X, to.Z);
    }

    /// <summary>A frame whose origin is where a customer stands and whose +Z runs into the thing, with nothing in the way of either.</summary>
    bool Room(PhysicsDirectSpaceState3D space, Vector3 want, Vector3 size, out Transform3D at)
    {
        var q = new PhysicsShapeQueryParameters3D { Shape = new BoxShape3D { Size = size with { Y = 2f } }, CollisionMask = 1 }; var man = new PhysicsShapeQueryParameters3D { Shape = new BoxShape3D { Size = new(1f, 1.4f, 1f) }, CollisionMask = 1 };
        var skip = new Godot.Collections.Array<Rid>(); if (P != null && IsInstanceValid(P)) skip.Add(P.GetRid()); q.Exclude = skip; man.Exclude = skip; bool city = CityRadius > 0f && Flat(want - CityCentre) < CityRadius;
        var home = city ? CityDistricts.Values.Select(v => v with { Y = CityCentre.Y }).MinBy(v => Flat(v - want)) : want; float face = Flat(home - want) > 1f ? Mathf.Atan2(want.X - home.X, want.Z - home.Z) : 0f;
        for (float r = 0f; r <= 24f; r += 3f) for (int i = 0; i < (r == 0f ? 1 : 12); i++)
            {
                var stand = want + new Vector3(Mathf.Cos(i * Mathf.Tau / 12f), 0f, Mathf.Sin(i * Mathf.Tau / 12f)) * r; man.Transform = new Transform3D(Basis.Identity, stand + Vector3.Up * 1.2f); if (space.IntersectShape(man, 1).Count > 0) continue;
                for (int k = 0; k < 12; k++)
                {
                    float a = face + (k % 2 == 0 ? 1f : -1f) * ((k + 1) / 2) * Mathf.Tau / 12f; var b = new Basis(Vector3.Up, a); var mid = stand + b * new Vector3(0f, 0f, size.Z * 0.5f + 0.9f);
                    q.Transform = new Transform3D(b, mid + Vector3.Up * 1.5f); if (space.IntersectShape(q, 1).Count > 0) continue;
                    if (city && OnWay(mid, size)) continue; if (Counters.Any(c => Flat(c.at * new Vector3(0f, 0f, 2f) - mid) < 7f) || Spots.Any(s => Flat(s.At - mid) < size.X * 0.5f + 1.5f) || NightWatch.Instance?.Patrols.Any(w => w.Round.Any(o => Flat(o - mid) < new Vector2(size.X, size.Z).Length() * 0.5f + 1f)) == true) continue;
                    at = new Transform3D(b, stand); return true;
                }
            }
        at = default; return false;
    }
    /// <summary>Would it stand in a lane, on a high street or on somebody's crop?</summary>
    bool OnWay(Vector3 mid, Vector3 size)
    {
        var g = Level.GlobalBasis.Inverse() * (mid - CityCentre); var p = new Vector2(g.X, g.Z); float r = Mathf.Max(size.X, size.Z) * 0.5f;
        if (!SideStreets.Off) foreach (var l in SideStreets.Lanes) for (int i = 0; i + 1 < l.Points.Count; i++) if (p.DistanceTo(Geometry2D.GetClosestPointToSegment(p, l.Points[i], l.Points[i + 1])) < SideStreets.Half + r) return true;
        if (!SideStreets.Off && SideStreets.Squares.Any(s => p.DistanceTo(new(s.X, s.Z)) < SideStreets.SquareR + r) || !CityFields.Off && CityFields.PlotAt(p.X, p.Y, r) != null) return true;
        foreach (var path in HeartStreetPaths.Values) for (int i = 0; i + 1 < path.Count; i++) if (SegmentDistance(mid, path[i], path[i + 1]) < Constants.WorldStreetHalf * 0.6f + r) return true;
        return WorldHome.HeartBlocked(mid - CityCentre, r) && Heart;
    }

    void Raise(string what, string trade, string district, string id, Transform3D at)
    {
        Counters.Add((id, what, at)); var n = new Node3D { Name = (what == "shop" ? "Counter_" : what == "home" ? "Cottage_" : "Hatch_") + id }; n.AddToGroup("no_batch"); ProxyArt.Mark(n); AddChild(n); n.GlobalTransform = at.Translated(Vector3.Up * Constants.WorldFootRise);
        var m = new Mason(id.Length * 57 + trade.Length * 7 + district.Length); var s = BlockLook.Of(district); var body = new StaticBody3D { Name = "Solid" }; n.AddChild(body);
        void Solid(Vector3 size, Vector3 mid) => body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size }, Position = mid });
        switch (what)
        {
            case "shop": BlockLook.Counter(m, s, trade); Solid(new(4f, 1.05f, 0.8f), new(0f, 0.52f, 1.4f)); Solid(new(4.4f, 2.5f, 0.2f), new(0f, 1.25f, 3.3f)); break;
            case "home": m.Frame(new Vector3(0f, 0f, 3.6f), Mathf.Pi, () => BlockLook.CityHouse(m, s, 1000 + id.Length * 14, new(6f, 4.2f, 5f))); BlockLook.ForSale(m, new(2.4f, 0f, 0.6f), s); Solid(new(6f, 4.2f, 5f), new(0f, 2.1f, 3.6f)); break;
            default: BlockLook.Hatch(m, s); Solid(new(3.4f, 2.2f, 0.4f), new(0f, 1.1f, 3.6f)); foreach (float k in new[] { -1f, 1f }) Solid(new(0.4f, 1.8f, 2.6f), new(k * 1.5f, 0.9f, 2.3f)); Solid(new(2.6f, 1.2f, 1.8f), new(0f, 0.5f, 2.7f)); break;
        }
        m.Build(n, 190f);
    }
}
