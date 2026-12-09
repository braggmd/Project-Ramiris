using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Art;
using Remiris.World;

namespace Remiris.Levels;

/// <summary>v9 living world (OPTION, 12/04): the Azure Expanse's sea and sky creatures in the open world.
/// - Swimmers (luminous koi, reef warden, abyssal siren, trench behemoth, veil phantom) spawn only in water: the sea
///   south of the coast, the lakes, ponds and rivers. Land creatures never spawn in water (as before).
/// - The sky whale is the director's wonder, not a spawn behind the player: on a calm sky (clear, heat or mist), by day (ecology.json's row),
///   with no fight on (director Calm or Relax), one glides across the sky AHEAD of the player at WhaleHeight, slow as
///   weather, and is gone after WhaleRun metres. If the weather turns (rain, fog, storm, gale, snow) it climbs into the
///   cloud and leaves. It is never hunted and never fights (combat's ChargedFauna has no kit for it).
/// - The moment it is first in view the quests thread's Fauna.Seen("sky_whale", player) is called through
///   <see cref="FaunaSeen"/> (glue). Every wild body carries a "creature" meta, and plain bodies join the "wildlife"
///   group, so Fauna.CreatureOf and FaunaWatch find them too.
/// All numbers PROTOTYPE.</summary>
public partial class RegionKit
{
    public static readonly HashSet<string> Swimmers = new() { "luminous_koi", "reef_warden", "abyssal_siren", "trench_behemoth", "veil_phantom" };
    public static bool IsSwimmer(string creature) => Swimmers.Contains(creature ?? "");
    /// <summary>Glue for the quests thread (Systems/Fauna): <c>RegionKit.FaunaSeen = (c, p) => Remiris.Systems.Fauna.Seen(c, p as Remiris.Player.PlayerController);</c></summary>
    public static Action<string, Node> FaunaSeen;
    /// <summary>The sea starts this far past the coast line (LevelChemistryWorld paints water from coastZ + 40).</summary>
    public static float SeaFrom = 40f, SwimDepth = 0.3f;
    public static float WhaleHeight = 85f, WhaleSpeed = 7f, WhaleRun = 900f, WhaleAhead = 120f, WhaleSide = 450f, WhaleSeeReach = 250f;
    public static float WhaleLeaveClimb = 6f, WhaleGoneHeight = 300f;

    public sealed class Pass { public Node3D Body; public Vector3 Dir; public float Left; public bool Seen, Leaving; }
    public readonly List<Pass> Whales = new();
    public int WhalePasses { get; private set; }
    public int WhalesLeft { get; private set; }

    /// <summary>True on water (level frame x,z): the sea past the coast, a lake or pond, a water rect or ellipse, a river.</summary>
    public bool InWater(Vector2 p)
    {
        if (p.Y > EdgeStorm.CoastZ + SeaFrom) return true;
        foreach (var (_, at, r) in Waters) if (r > 0f) { var l = Level.ToLocal(at); if (new Vector2(l.X, l.Z).DistanceTo(p) < r) return true; }
        foreach (var rc in _waterRects) if (rc.HasPoint(p)) return true;
        foreach (var (c, r) in _ellipses) { var q = (p - c) / r; if (q.LengthSquared() < 1f) return true; }
        for (int k = 0; k < Rivers.Count; k++) if (NearLine(Rivers[k], p, _riverWidth[k] * 0.5f)) return true;
        return false;
    }

    /// <summary>The calm skies a sky whale crosses.</summary>
    public static bool CalmSky(WeatherKind k) => k is WeatherKind.Clear or WeatherKind.Heat or WeatherKind.Mist;

    static bool WhaleTime() => CityClock.Part == DayPart.Day && CalmSky(Weather.Now)
                               && (!PacingDirector.Fight.Enabled || PacingDirector.Fight.Now is PacingDirector.Fight.Phase.Calm or PacingDirector.Fight.Phase.Relax);

    /// <summary>The director's wonder: a sky whale crossing ahead of the player. False when it may not come now.</summary>
    public bool WhalePass(Vector3 me, string region = "azure_expanse")
    {
        Whales.RemoveAll(w => w.Body == null || !IsInstanceValid(w.Body));
        if (Whales.Count > 0 || !WhaleTime()) return false;
        var fwd = P != null && IsInstanceValid(P) ? -P.GlobalBasis.Z with { Y = 0 } : Level.GlobalBasis * Vector3.Forward;
        if (fwd.LengthSquared() < 0.01f) fwd = Vector3.Forward;
        fwd = fwd.Normalized();
        var side = fwd.Cross(Vector3.Up).Normalized();
        if ((_rng.Next() & 1) == 0) side = -side;
        var start = me + fwd * WhaleAhead - side * (WhaleSide * 0.5f);
        start.Y = Level.GlobalPosition.Y + WhaleHeight;
        var dir = (side + fwd * 0.15f).Normalized();   // across, drifting a little away
        var b = new MeshInstance3D { Name = $"Wild_sky_whale_{EcoTicks}", Mesh = AnimalMesh, MaterialOverride = AnimalMat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        AddChild(b);
        b.GlobalPosition = start;
        b.Rotation = new Vector3(0, Mathf.Atan2(-dir.X, -dir.Z), 0);
        if (LivingBodies.Animal("sky_whale") is { } look)
        {
            b.Mesh = null;
            b.AddChild(ProxyArt.Mark(look));
            LivingBodies.Play(look, "fly");
        }
        Mark(b, "sky_whale", plain: true);
        Wilds.Add(new Wild { Creature = "sky_whale", Region = region, Home = start, Body = b });
        Whales.Add(new Pass { Body = b, Dir = dir, Left = WhaleRun });
        WhalePasses++;
        return true;
    }

    /// <summary>Each frame: the whales glide on, climb away when the weather turns, and tell the quests thread when seen.</summary>
    public void SeaTick(float d, Vector3 me)
    {
        for (int i = Whales.Count - 1; i >= 0; i--)
        {
            var w = Whales[i];
            if (w.Body == null || !IsInstanceValid(w.Body)) { Whales.RemoveAt(i); continue; }
            if (!w.Leaving && !CalmSky(Weather.Now)) { w.Leaving = true; WhalesLeft++; }
            var p = w.Body.GlobalPosition;
            float speed = w.Leaving ? WhaleSpeed * 1.5f : WhaleSpeed;
            p += w.Dir * speed * d;
            if (w.Leaving) p.Y += WhaleLeaveClimb * d;
            w.Body.GlobalPosition = p;
            w.Left -= speed * d;
            bool looking = P != null && IsInstanceValid(P) ? InView(p) : Feet != null;   // tests: feet set and no camera = looking
            if (!w.Seen && looking && p.DistanceTo(me) <= WhaleSeeReach)
            {
                w.Seen = true;
                FaunaSeen?.Invoke("sky_whale", P);
            }
            if (w.Left <= 0f || p.Y - Level.GlobalPosition.Y >= WhaleGoneHeight)
            {
                Wilds.RemoveAll(x => x.Body == w.Body);
                w.Body.QueueFree();
                Whales.RemoveAt(i);
            }
        }
    }

    /// <summary>The "creature" meta on every wild body; plain bodies (no brain) join the "wildlife" group.</summary>
    static void Mark(Node3D body, string creature, bool plain)
    {
        body.SetMeta("creature", creature);
        if (plain) body.AddToGroup("wildlife");
    }

    /// <summary>The Azure Expanse's "near" words for the ecology rows (ecology.json), from where the player stands (level frame):
    /// coast, shore and rocks within ShoreReach of the coast line; the Shallows from the coast to ShallowsTo out (overworld.json
    /// ocean shallowsZ 2100-2700); the Veils past them [GUESS: the open sea past the Shallows, where boats stop]; the reef
    /// breaks within ReefReach of the reef (reefZ 4000); the river mouth within ShoreReach of the river's last point.</summary>
    public static float ShoreReach = 150f, ShallowsTo = 600f, ReefZ = 4000f, ReefReach = 500f;
    public string[] SeaTags(Vector3 local, string[] tags)
    {
        float z = local.Z, coast = EdgeStorm.CoastZ;
        if (z < coast - ShoreReach) return tags;
        var t = new List<string>(tags);
        if (Mathf.Abs(z - coast) <= ShoreReach) { t.Add("coast"); t.Add("shore"); t.Add("rocks"); }
        if (z >= coast - ShoreReach && z <= coast + ShallowsTo + ShoreReach) t.Add("Shallows");
        if (z >= coast + ShallowsTo - ShoreReach) t.Add("the Veils");
        if (z >= ReefZ - ReefReach) t.Add("reef breaks");
        var p = new Vector2(local.X, local.Z);
        foreach (var r in Rivers)
            if (r.Count > 0) { var m = Level.ToLocal(r[^1]); if (new Vector2(m.X, m.Z).DistanceTo(p) <= ShoreReach * 2f) { t.Add("river mouth"); break; } }
        if (!t.Contains("water") && z > coast) t.Add("water");
        return t.ToArray();
    }

    /// <summary>Tests: the ecology spawn spot for a creature (swimmers on water, the rest on land).</summary>
    public Vector3? SpawnSpotFor(Vector3 me, string creature) => SpawnSpot(me, IsSwimmer(creature));

    /// <summary>Where a swimmer may spawn: on water, at the surface less SwimDepth. Null = the spot is land.</summary>
    Vector3? SwimSpot(Vector3 at)
    {
        var l = Level.ToLocal(at);
        if (!InWater(new Vector2(l.X, l.Z))) return null;
        return at with { Y = Level.GlobalPosition.Y + 0.6f - SwimDepth };
    }
}
