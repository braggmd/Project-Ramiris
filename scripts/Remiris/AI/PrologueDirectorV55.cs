using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Audio;

namespace Remiris.AI;

/// <summary>v5.5 Festival run additions: loose rocks laid along the main route (existing debris), the chase presentation
/// (spotted sting + camera pull-back, heartbeat, red screen edges at low hits) and skill-check sounds. Numbers: StealthTuning.</summary>
public partial class PrologueDirector
{
    public readonly List<RockPickup> RouteRocks = new();
    Node3D _rockRoot;
    public int Spots { get; private set; }
    public int Heartbeats { get; private set; }
    public EnemyAI LastPursuer { get; private set; }
    public float HeartbeatInterval { get; private set; }
    public float HeartbeatIntensity { get; private set; }
    float _spotCd, _beatT;
    /// <summary>Red screen edges: on while the kid is down to StealthTuning.RedEdgesAtHitsLeft hits.</summary>
    public bool RedEdges => Active && Phase == RunPhase.Flee && HitsLeft <= StealthTuning.RedEdgesAtHitsLeft;
    /// <summary>The Thrall currently checking the hide spot the kid is in (HUD warning), or null.</summary>
    public EnemyAI InspectingMe
    {
        get
        {
            if (!Active || Child == null || !IsInstanceValid(Child) || !Child.Hidden) return null;
            var h = HideSpot.At(Child.GlobalPosition);
            return AllEnemies.FirstOrDefault(e => IsInstanceValid(e) && e.InspectTarget == h && h != null);
        }
    }

    void V55Hook(bool on)
    {
        EnemyAI.Spotted -= OnSpotted;
        Remiris.Core.GameSettings.Changed -= OnSettingsChanged;
        if (!on) return;
        EnemyAI.Spotted += OnSpotted;
        Remiris.Core.GameSettings.Changed += OnSettingsChanged;
    }

    void OnSettingsChanged()
    {   // switching Easier -> Harsh mid-run clamps the hits to the new max (switching up does not refill)
        if (HitsLeft > StealthTuning.ChildMaxHits) HitsLeft = StealthTuning.ChildMaxHits;
    }

    void V55Start()
    {
        Spots = 0; Heartbeats = 0; _spotCd = 0f; _beatT = 0f; LastPursuer = null;
        Child.DropAllRocks();
        LayRouteRocks();
        LayRouteClimbables();
        LaySqueezeSlots();
        BladeStart();
        BreakableLamp.Wire(GetParent());
        foreach (var l in BreakableLamp.All.ToList()) if (IsInstanceValid(l)) l.Repair();
    }

    void V55Stop()
    {
        ClearRouteRocks();
        foreach (var c in RouteClimbables) if (IsInstanceValid(c)) c.QueueFree();
        RouteClimbables.Clear();
        ClearSqueezeSlots();
        if (Child != null && IsInstanceValid(Child)) { Child.DropAllRocks(); Child.ClearCorruption(); }
        BladeStop();
    }

    public readonly List<StaticBody3D> RouteClimbables = new();
    /// <summary>v5.5: a 1.0 m crate and a 1.1 m low wall beside the main path (RouteClimbAt), for the kid's climb-up.</summary>
    void LayRouteClimbables()
    {
        foreach (var c in RouteClimbables) if (IsInstanceValid(c)) c.QueueFree();
        RouteClimbables.Clear();
        var pts = new List<Vector3>();
        if (Checkpoints.TryGetValue("Checkpoint_PlazaStart", out var start)) pts.Add(start);
        if (Paths.TryGetValue(Path.ToString(), out var path)) pts.AddRange(path);
        if (pts.Count < 2) return;
        float total = 0f; for (int i = 1; i < pts.Count; i++) total += Flat(pts[i] - pts[i - 1]).Length();
        var space = GetWorld3D().DirectSpaceState;
        for (int k = 0; k < StealthTuning.RouteClimbAt.Length; k++)
        {
            bool crate = k % 2 == 0;
            float h = crate ? StealthTuning.RouteCrateHeight : StealthTuning.RouteLowWallHeight;
            var size = crate ? new Vector3(1.2f, h, 1.2f) : new Vector3(2.4f, h, 0.5f);
            float want = total * StealthTuning.RouteClimbAt[k], acc = 0f;
            for (int i = 1; i < pts.Count; i++)
            {
                float seg = Flat(pts[i] - pts[i - 1]).Length();
                if (acc + seg < want) { acc += seg; continue; }
                var dir = Flat(pts[i] - pts[i - 1]).Normalized();
                var at = pts[i - 1].Lerp(pts[i], seg > 0f ? (want - acc) / seg : 0f);
                var side = new Vector3(-dir.Z, 0f, dir.X);
                foreach (float s in new[] { 1f, -1f, 1.4f, -1.4f })
                {
                    var p = at + side * StealthTuning.RouteClimbSideOffset * s;
                    var down = ThrownRock.Ray(space, p + Vector3.Up * 2.5f, p + Vector3.Down * 4f, Child.GetRid());
                    if (down.Count == 0) continue;
                    var floor = (Vector3)down["position"];
                    if (((Vector3)down["normal"]).Y < 0.8f || Mathf.Abs(floor.Y - at.Y) > 0.5f) continue;
                    using var q = new PhysicsShapeQueryParameters3D { Shape = new BoxShape3D { Size = size + new Vector3(1.4f, -0.1f, 1.4f) }, Transform = new Transform3D(Basis.Identity, floor + Vector3.Up * (h * 0.5f + 0.1f)) };
                    q.Exclude = new Godot.Collections.Array<Rid> { Child.GetRid() };
                    if (space.IntersectShape(q, 1).Count > 0) continue;
                    var body = new StaticBody3D { Name = crate ? "RouteCrate" : "RouteLowWall" };
                    body.AddToGroup("climbable");
                    body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
                    body.AddChild(new MeshInstance3D
                    {
                        Mesh = new BoxMesh { Size = size },
                        MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(crate ? "#7A5A3A" : "#6E6A66"), Roughness = 0.9f }
                    });
                    AddChild(body);
                    body.GlobalPosition = floor + Vector3.Up * (h * 0.5f);
                    RouteClimbables.Add(body);
                    break;
                }
                break;
            }
        }
    }

    void ClearRouteRocks()
    {
        foreach (var r in RockPickup.All.ToList()) if (IsInstanceValid(r)) r.QueueFree();
        RouteRocks.Clear();
        if (_rockRoot != null && IsInstanceValid(_rockRoot)) _rockRoot.QueueFree();
        _rockRoot = null;
    }

    /// <summary>Loose rocks beside the main route: StealthTuning.RockSpotsAlongPath of them, spaced along the path line,
    /// RockPathOffset to alternating sides, each dropped onto the floor (skipped if the spot is inside a wall / prop).</summary>
    void LayRouteRocks()
    {
        ClearRouteRocks();
        _rockRoot = new Node3D { Name = "RouteRocks" };
        AddChild(_rockRoot);
        var pts = new List<Vector3>();
        if (Checkpoints.TryGetValue("Checkpoint_PlazaStart", out var start)) pts.Add(start);
        if (Paths.TryGetValue(Path.ToString(), out var path)) pts.AddRange(path);
        if (pts.Count < 2) return;
        float total = 0f; for (int i = 1; i < pts.Count; i++) total += Flat(pts[i] - pts[i - 1]).Length();
        var space = GetWorld3D().DirectSpaceState;
        int n = StealthTuning.RockSpotsAlongPath;
        for (int k = 0; k < n; k++)
        {
            float want = total * (k + 0.35f) / n, acc = 0f;
            for (int i = 1; i < pts.Count; i++)
            {
                float seg = Flat(pts[i] - pts[i - 1]).Length();
                if (acc + seg < want) { acc += seg; continue; }
                var dir = Flat(pts[i] - pts[i - 1]).Normalized();
                var at = pts[i - 1].Lerp(pts[i], seg > 0f ? (want - acc) / seg : 0f);
                var side = new Vector3(-dir.Z, 0f, dir.X) * (k % 2 == 0 ? 1f : -1f);
                foreach (float s in new[] { 1f, -1f, 0.5f })
                {
                    var p = at + side * StealthTuning.RockPathOffset * s;
                    var down = ThrownRock.Ray(space, p + Vector3.Up * 2.5f, p + Vector3.Down * 4f, Child.GetRid());
                    if (down.Count == 0) continue;
                    var floor = (Vector3)down["position"];
                    if (((Vector3)down["normal"]).Y < 0.8f || Mathf.Abs(floor.Y - at.Y) > 1.0f) continue;
                    using var q = new PhysicsShapeQueryParameters3D { Shape = new SphereShape3D { Radius = 0.25f }, Transform = new Transform3D(Basis.Identity, floor + Vector3.Up * 0.35f) };
                    if (space.IntersectShape(q, 1).Count > 0) continue;
                    var r = RockPickup.Make(floor, k);
                    _rockRoot.AddChild(r);
                    RouteRocks.Add(r);
                    break;
                }
                break;
            }
        }
    }

    void OnSpotted(EnemyAI e)
    {
        if (!Active || Phase != RunPhase.Flee || Child == null || !IsInstanceValid(Child) || e.Target != Child) return;
        if (_spotCd > 0f) return;
        _spotCd = StealthTuning.SpottedStingCooldown;
        Spots++; LastPursuer = e;
        AudioHooks.Play("spotted_sting");
        Child.Cam?.PullBack(StealthTuning.ChasePullBackTime);
    }

    void V55Tick(float d)
    {
        TutorialTick(d);
        if (_spotCd > 0f) _spotCd -= d;
        float near = 999f;
        foreach (var e in AllEnemies)
            if (IsInstanceValid(e) && e.Def.IsThrall && e.State is AiState.Chase or AiState.Windup or AiState.Strike or AiState.Recover)
                near = Mathf.Min(near, Flat(e.GlobalPosition - Child.GlobalPosition).Length());
        float chase = near < StealthTuning.HeartbeatRange ? 1f - near / StealthTuning.HeartbeatRange : 0f;
        float low = HitsLeft <= StealthTuning.RedEdgesAtHitsLeft ? 0.5f : 0f;
        HeartbeatIntensity = Mathf.Max(chase, low);
        if (HeartbeatIntensity <= 0f) { _beatT = 0f; HeartbeatInterval = 0f; return; }
        HeartbeatInterval = Mathf.Lerp(StealthTuning.HeartbeatSlow, StealthTuning.HeartbeatFast, HeartbeatIntensity);
        _beatT -= d;
        if (_beatT <= 0f) { _beatT = HeartbeatInterval; Heartbeats++; AudioHooks.Play("heartbeat"); }
    }
}
