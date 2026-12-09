using System.Collections.Generic;
using Godot;
using Remiris.Shared;
using Remiris.Tuning;
using Remiris.World;

namespace Remiris.Field;

/// <summary>
/// Hoarfrost dual-heavy. A frost cloud at the impact. Effects run until mist_life (7s).
/// From mist_fade (6s) the cloud sinks and its opacity eases toward mist_fade_alpha (30%).
/// At mist_life (7s) the sight block, chill, and stun extension stop. The mesh keeps fading until mist_gone (8s).
/// </summary>
public partial class FrostMist : Node3D
{
    public static readonly List<FrostMist> Active = new();
    public float Radius { get; private set; }
    public float Age { get; private set; }
    public float VisualAlpha { get; private set; } = 1f;
    public bool EffectsActive { get; private set; } = true;
    public Node Caster { get; private set; }

    readonly Dictionary<ulong, float> _stunBudget = new();
    readonly List<MeshInstance3D> _puffs = new();
    StandardMaterial3D _mat;
    Vector3 _origin;
    bool _placed;
    float _life = Constants.HoarfrostMistLife;
    float _fade = Constants.HoarfrostMistFade;
    float _gone = Constants.HoarfrostMistGone;

    public static void ClearAll()
    {
        foreach (var z in Active.ToArray())
            if (GodotObject.IsInstanceValid(z)) z.QueueFree();
    }

    public static FrostMist Spawn(Node parent, Vector3 at, float radius, Node caster)
    {
        var mist = new FrostMist { Name = "FrostMist", Radius = radius, Caster = caster };
        parent.AddChild(mist);
        mist.GlobalPosition = at;
        mist._origin = mist.GlobalPosition;
        mist._placed = true;
        mist.MarkBurst();
        return mist;
    }

    public static FrostMist Containing(Vector3 world)
    {
        foreach (var z in Active)
            if (GodotObject.IsInstanceValid(z) && z.IsInsideTree() && z.EffectsActive && z.Contains(world)) return z;
        return null;
    }

    /// <summary>Inside the cloud, or a segment that passes through it, while effects are on. No close-range exception.</summary>
    public static bool BlocksSight(Vector3 eye, Vector3 at)
    {
        foreach (var z in Active)
        {
            if (!GodotObject.IsInstanceValid(z) || !z.IsInsideTree() || !z.EffectsActive) continue;
            if (z.Contains(eye) || z.Contains(at)) return true;
            var ab = at - eye;
            float denom = Mathf.Max(ab.LengthSquared(), 1e-4f);
            float t = Mathf.Clamp((z.GlobalPosition - eye).Dot(ab) / denom, 0f, 1f);
            if ((eye + ab * t).DistanceTo(z.GlobalPosition) <= z.Radius) return true;
        }
        return false;
    }

    public static float FogAlpha(Vector3 eye)
    {
        float best = 0f;
        foreach (var z in Active)
        {
            if (!GodotObject.IsInstanceValid(z) || !z.IsInsideTree() || !z.Contains(eye)) continue;
            float a = z.EffectsActive ? 0.72f : z.VisualAlpha * 0.4f;
            if (a > best) best = a;
        }
        return best;
    }

    /// <summary>True while this body should stay stunned by a live cloud or an unspent burst budget.</summary>
    public static bool Holding(Node3D body)
    {
        if (body == null) return false;
        ulong id = body.GetInstanceId();
        foreach (var z in Active)
        {
            if (!GodotObject.IsInstanceValid(z) || !z.IsInsideTree()) continue;
            if (z.EffectsActive && z.Contains(body.GlobalPosition)) return true;
            if (z._stunBudget.TryGetValue(id, out var left) && left > 0.02f) return true;
        }
        return false;
    }

    public bool Contains(Vector3 world) => world.DistanceTo(GlobalPosition) <= Radius;

    public override void _EnterTree() => Active.Add(this);
    public override void _ExitTree() => Active.Remove(this);

    public override void _Ready()
    {
        _origin = GlobalPosition;
        var ice = new Color(0.82f, 0.92f, 1f);
        _mat = new StandardMaterial3D
        {
            AlbedoColor = new Color(ice, 0.85f),
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        };
        AddPuff(Radius, Vector3.Zero);
        AddPuff(Radius * 0.72f, new Vector3(Radius * 0.28f, 0.3f, 0f));
        AddPuff(Radius * 0.66f, new Vector3(-Radius * 0.24f, 0.15f, Radius * 0.2f));
        AddPuff(Radius * 0.5f, new Vector3(0f, Radius * 0.25f, -Radius * 0.2f));
    }

    void AddPuff(float radius, Vector3 offset)
    {
        var mesh = new MeshInstance3D
        {
            Mesh = new SphereMesh { Radius = radius, Height = radius * 1.35f },
            MaterialOverride = _mat,
            Position = offset,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        AddChild(mesh);
        _puffs.Add(mesh);
    }

    void MarkBurst()
    {
        float stun = LiveTuning.Get("hoarfrost.mist_stun", Constants.HoarfrostMistStun);
        foreach (var host in StatusHost.All.ToArray())
        {
            if (!GodotObject.IsInstanceValid(host) || host.Body == null || host.Body == Caster || host.Body is Remiris.Player.PlayerController) continue;
            if (!Contains(host.Body.GlobalPosition)) continue;
            _stunBudget[host.Body.GetInstanceId()] = stun;
            host.EnsureStun(stun);
            if (host.Organic) host.Apply(StatusIds.StripWrite);
        }
        foreach (var actor in Remiris.AI.YardActor.Live.ToArray())
        {
            if (!GodotObject.IsInstanceValid(actor) || actor == Caster) continue;
            if (!Contains(actor.GlobalPosition)) continue;
            _stunBudget[actor.GetInstanceId()] = stun;
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!_placed) return;
        float d = (float)delta;
        Age += d;
        _fade = LiveTuning.Get("hoarfrost.mist_fade", Constants.HoarfrostMistFade);
        _life = LiveTuning.Get("hoarfrost.mist_life", Constants.HoarfrostMistLife);
        _gone = Mathf.Max(_life, LiveTuning.Get("hoarfrost.mist_gone", Constants.HoarfrostMistGone));
        EffectsActive = Age < _life;
        float floor = LiveTuning.Get("hoarfrost.mist_fade_alpha", Constants.HoarfrostMistFadeAlpha);
        if (Age < _fade) VisualAlpha = 1f;
        else VisualAlpha = Mathf.Lerp(1f, floor, Mathf.Clamp((Age - _fade) / Mathf.Max(0.05f, _gone - _fade), 0f, 1f));
        float sinkU = Age < _fade ? 0f : Mathf.Clamp((Age - _fade) / Mathf.Max(0.05f, _gone - _fade), 0f, 1f);
        float sink = LiveTuning.Get("hoarfrost.mist_sink", Constants.HoarfrostMistSink);
        GlobalPosition = _origin + Vector3.Down * sink * sinkU;
        Scale = new Vector3(1f + 0.12f * sinkU, Mathf.Lerp(1f, 0.28f, sinkU), 1f + 0.12f * sinkU);
        if (_mat != null) _mat.AlbedoColor = new Color(_mat.AlbedoColor, 0.85f * VisualAlpha);
        TickStun(d);
        if (Age >= _gone) QueueFree();
    }

    void TickStun(float d)
    {
        var seen = new HashSet<ulong>();
        void Hold(Node3D body, ulong id)
        {
            if (body == null || body == Caster || body is Remiris.Player.PlayerController) return;
            seen.Add(id);
            bool inside = EffectsActive && Contains(body.GlobalPosition);
            _stunBudget.TryGetValue(id, out var budget);
            if (inside)
            {
                var host = StatusHost.FindOn(body);
                host?.EnsureStun(Mathf.Max(0.2f, budget));
            }
            else if (budget > 0f)
            {
                budget = Mathf.Max(0f, budget - d);
                _stunBudget[id] = budget;
                StatusHost.FindOn(body)?.EnsureStun(budget);
            }
        }
        foreach (var host in StatusHost.All.ToArray())
        {
            if (!GodotObject.IsInstanceValid(host) || host.Body == null) continue;
            Hold(host.Body, host.Body.GetInstanceId());
        }
        foreach (var actor in Remiris.AI.YardActor.Live.ToArray())
        {
            if (!GodotObject.IsInstanceValid(actor)) continue;
            Hold(actor, actor.GetInstanceId());
        }
        var drop = new List<ulong>();
        foreach (var pair in _stunBudget)
            if (!seen.Contains(pair.Key) || pair.Value <= 0f && !EffectsActive) drop.Add(pair.Key);
        foreach (var id in drop) _stunBudget.Remove(id);
    }
}
