using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Characters;
using Remiris.Shared;
using Remiris.World;
using Remiris.Tuning;

namespace Remiris.Field;

public enum AquaFieldKind { SteamVeil, BlackIce, PrismMist, Maelstrom }

/// <summary>
/// v6 Aqua cross-reaction fields (WB-G11 PROPOSED, pending Oriid - placeholders). Every number is in Constants (v6 block).
///   SteamVeil (Aqua + Pyre): a sight-blocking cloud (a Mist FieldZone, so Detection treats it like the v5.1 mist) that
///     scalds living foes inside slightly.
///   BlackIce (Aqua + Hoarfrost): an ice sheet on the ground. Enemies on it are slowed and slip; Wet targets in it are Frozen
///     at once when it forms.
///   PrismMist (Aqua + Dawnlight): dazzles foes in the cloud and briefly reveals hide spots and items (Revealed).
///   Maelstrom (Aqua + Draw): a whirlpool that pulls foes and loose bodies to its centre and makes them Wet.
/// </summary>
public partial class AquaField : Node3D
{
    public AquaFieldKind Kind;
    public float Radius = 4f, Lifetime = 4f;
    public Node3D Owner3D;
    public float Age { get; private set; }
    /// <summary>v6.2.10: stay up while both hands hold a sustained sync.</summary>
    public bool HeldOpen;
    public int Scalds { get; private set; }
    public int Slips { get; private set; }
    public int FrozenOnForm { get; private set; }
    public int Dazzled { get; private set; }
    public int RevealedHides { get; private set; }
    public int RevealedItems { get; private set; }
    public readonly HashSet<Node3D> Pulled = new();
    public FieldZone Mist { get; private set; }
    public static readonly List<AquaField> Active = new();
    float _tick, _slipT;
    MeshInstance3D _vis;
    StandardMaterial3D _mat;

    public override void _EnterTree() => Active.Add(this);
    public override void _ExitTree() => Active.Remove(this);

    public bool Contains(Vector3 p)
    {
        var l = p - GlobalPosition;
        return Kind == AquaFieldKind.BlackIce ? new Vector2(l.X, l.Z).Length() <= Radius && Mathf.Abs(l.Y) < 1.5f : l.Length() <= Radius;
    }
    public static bool OnBlackIce(Vector3 feet) { foreach (var f in Active) if (IsInstanceValid(f) && f.IsInsideTree() && f.Kind == AquaFieldKind.BlackIce && f.Contains(feet)) return true; return false; }   // a loop: every foe asks every frame

    IEnumerable<StatusHost> FoesInside() => StatusHost.All.ToArray().Where(h => h.IsInsideTree() && h.Body != null && h.Body != Owner3D && !h.IsAlly && Contains(h.Body.GlobalPosition + Vector3.Up * 0.3f));

    public override void _Ready()
    {
        var col = Kind switch
        {
            AquaFieldKind.SteamVeil => new Color(0.92f, 0.94f, 0.96f, 0.55f),
            AquaFieldKind.BlackIce => new Color(0.12f, 0.18f, 0.26f, 0.85f),
            AquaFieldKind.PrismMist => new Color(1f, 0.95f, 0.85f, 0.35f),
            _ => new Color(PolarityVisuals.Color(Polarity.Aqua), 0.5f),
        };
        _mat = new StandardMaterial3D { AlbedoColor = col, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, CullMode = BaseMaterial3D.CullModeEnum.Disabled };
        if (Kind == AquaFieldKind.BlackIce) { _mat.ShadingMode = BaseMaterial3D.ShadingModeEnum.PerPixel; _mat.Roughness = 0.05f; _mat.Metallic = 0.3f; }
        Mesh mesh = Kind switch
        {
            AquaFieldKind.BlackIce => new CylinderMesh { TopRadius = Radius, BottomRadius = Radius, Height = 0.05f },
            AquaFieldKind.Maelstrom => new TorusMesh { InnerRadius = Radius * 0.55f, OuterRadius = Radius },
            _ => new SphereMesh { Radius = Radius, Height = Radius * 1.4f },
        };
        _vis = new MeshInstance3D { Mesh = mesh, MaterialOverride = _mat };
        if (Kind == AquaFieldKind.BlackIce) _vis.Position = new Vector3(0, 0.03f, 0);
        if (Kind == AquaFieldKind.Maelstrom) _vis.Position = new Vector3(0, 0.15f, 0);
        AddChild(_vis);
        switch (Kind)
        {
            case AquaFieldKind.SteamVeil:
                Mist = new FieldZone { Kind = FieldZoneKind.Mist, Radius = Radius, Lifetime = Lifetime, Owner3D = Owner3D, TopLevel = true };
                Mist.Position = GlobalPosition;
                GetParent().CallDeferred(Node.MethodName.AddChild, Mist);
                break;
            case AquaFieldKind.BlackIce:
                foreach (var h in StatusHost.All.ToArray().Where(h => h.IsInsideTree() && h.Body != null && h.Body != Owner3D && Contains(h.Body.GlobalPosition) && h.Has(StatusIds.Wet)))
                { h.Remove(StatusIds.Wet); h.SetTimed(StatusIds.Frozen, 1, LiveTuning.FrozenDuration); FrozenOnForm++; }
                break;
            case AquaFieldKind.PrismMist:
                foreach (var h in FoesInside()) { if (StatusRules.Apply(h, StatusIds.Dazzled).Outcome != ApplyOutcome.Cancelled) Dazzled++; }
                foreach (var hs in HideSpot.All.Where(x => IsInstanceValid(x) && x.GlobalPosition.DistanceTo(GlobalPosition) <= Radius * 2f)) { hs.RevealFor(Lifetime); RevealedHides++; }
                foreach (var it in GetTree().GetNodesInGroup("pickup").OfType<Node3D>().Where(n => n.GlobalPosition.DistanceTo(GlobalPosition) <= Radius * 2f))
                { RevealedItems++; Remiris.Feedback.DamageNumber.SpawnText(GetParent(), it.GlobalPosition + Vector3.Up, "!", PolarityVisuals.Color(Polarity.Luminous)); }
                foreach (var h in StatusHost.All.ToArray().Where(h => h.IsInsideTree() && h.Body != null && h.Body.GlobalPosition.DistanceTo(GlobalPosition) <= Radius * 2f && h.Body != Owner3D))
                    StatusRules.Apply(h, StatusIds.Revealed);
                break;
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        float d = (float)delta;
        Age += d; _tick += d; _slipT += d;
        if (HeldOpen && Lifetime < Age + 1f) Lifetime = Age + 5f;
        if (Mist != null && GodotObject.IsInstanceValid(Mist)) Mist.HeldOpen = HeldOpen;
        float fade = Mathf.Clamp(1f - Age / Mathf.Max(0.05f, Lifetime), 0f, 1f);
        _mat.AlbedoColor = new Color(_mat.AlbedoColor, (Kind == AquaFieldKind.BlackIce ? 0.85f : 0.5f) * Mathf.Clamp(fade * 3f, 0f, 1f));
        if (Kind == AquaFieldKind.Maelstrom) _vis.RotateY(d * 4f);
        if (!HeldOpen && Age >= Lifetime) { QueueFree(); return; }
        switch (Kind)
        {
            case AquaFieldKind.SteamVeil when _tick >= 0.5f:
                _tick = 0f;
                foreach (var h in FoesInside())
                {
                    var hp = HealthComponent.FindOn(h.Body);
                    if (hp == null || hp.IsDead) continue;
                    hp.Damage(LiveTuning.SteamVeilScaldPerSec * 0.5f, Owner3D); Scalds++;
                }
                break;
            case AquaFieldKind.BlackIce when _slipT >= LiveTuning.BlackIceSlipEvery:
                _slipT = 0f;
                foreach (var e in GetTree().GetNodesInGroup("enemy").OfType<RigidBody3D>().Where(e => Contains(e.GlobalPosition)))
                {
                    float a = (float)GD.RandRange(0, Mathf.Tau);
                    e.Sleeping = false;
                    e.ApplyCentralImpulse(new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * LiveTuning.BlackIceSlipImpulse * e.Mass);
                    Slips++;
                }
                break;
            case AquaFieldKind.Maelstrom:
                foreach (var n in GetTree().GetNodesInGroup("enemy").OfType<RigidBody3D>().Concat(GetParent().GetChildren().OfType<RigidBody3D>()).Distinct())
                {
                    if (n == Owner3D || n.IsInGroup("ally") || n.Freeze) continue;
                    var to = GlobalPosition - n.GlobalPosition; to.Y = 0f;
                    if (to.Length() > Radius || to.Length() < 0.3f) continue;
                    n.Sleeping = false;
                    n.LinearVelocity = n.LinearVelocity.Lerp(to.Normalized() * LiveTuning.MaelstromPull + Vector3.Up * n.LinearVelocity.Y, 0.25f);
                    if (Pulled.Add(n)) { var h = StatusHost.FindOn(n); if (h != null) AquaWet(h); }
                }
                break;
        }
    }

    /// <summary>Aqua's Wet: timed (Constants.WetDuration). Puts out fire first (burn/smolder/heated -> gone, steam puff).</summary>
    public static void AquaWet(StatusHost h)
    {
        bool hot = h.Has(StatusIds.Burn) || h.Has(StatusIds.Smolder) || h.Has(StatusIds.Heated);
        foreach (var s in new[] { StatusIds.Burn, StatusIds.Smolder, StatusIds.Heated }) h.Remove(s);
        if (hot) h.SetTimed(StatusIds.Steam, 1, LiveTuning.SteamDuration);
        h.SetTimed(StatusIds.Wet, 1, Constants.WetDuration);
    }
}
