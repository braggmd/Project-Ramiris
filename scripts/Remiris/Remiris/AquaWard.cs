using System.Collections.Generic;
using Godot;
using Remiris.Characters;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Tuning;
using Remiris.World;

namespace Remiris.Field;

/// <summary>Personal Aqua bubble. Heals over time. Ends at 7 s or when the temporary shield breaks, then splashes away.</summary>
public partial class AquaWard : Node3D
{
    public static readonly List<AquaWard> All = new();
    public float Shield { get; private set; }
    public float Age { get; private set; }
    public bool Splashed { get; private set; }
    public bool Broken { get; private set; }
    public Node3D HostBody { get; private set; }
    public float HealScale { get; private set; } = 1f;

    public static AquaWard On(Node body)
    {
        if (body == null) return null;
        foreach (var w in All)
            if (GodotObject.IsInstanceValid(w) && w.HostBody == body) return w;
        return null;
    }

    public static AquaWard Grant(Node parent, Node3D body, float scale)
    {
        var old = On(body);
        if (old != null && GodotObject.IsInstanceValid(old)) old.QueueFree();
        var ward = new AquaWard { Name = "AquaWard", HostBody = body };
        ward.Shield = LiveTuning.Get("aqua.ward_shield", Constants.AquaWardShield) * scale;
        ward.HealScale = scale;
        body.AddChild(ward);
        ward.Position = Vector3.Up * 1.0f;
        return ward;
    }

    public static bool TryAbsorb(Node victim, float amount)
    {
        var w = On(victim);
        if (w == null) return false;
        w.Shield -= Mathf.Max(1f, amount);
        if (w.Shield <= 0f) w.Finish(broken: true);
        return true;
    }

    public override void _EnterTree() => All.Add(this);
    public override void _ExitTree() => All.Remove(this);

    public override void _Ready()
    {
        var water = new StandardMaterial3D
        {
            AlbedoColor = new Color(PolarityVisuals.Color(Polarity.Aqua), 0.28f),
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            EmissionEnabled = true,
            Emission = new Color(0.45f, 0.75f, 1f),
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        };
        AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.85f, Height = 1.7f }, MaterialOverride = water });
    }

    public override void _PhysicsProcess(double delta)
    {
        float d = (float)delta;
        Age += d;
        float life = LiveTuning.Get("aqua.ward_life", Constants.AquaWardLife);
        float rate = LiveTuning.Get("aqua.ward_heal", Constants.AquaWardHeal);
        HealthComponent.FindOn(HostBody)?.Heal(rate * d * HealScale);
        if (Age >= life || Shield <= 0f) Finish(Shield <= 0f);
    }

    void Finish(bool broken)
    {
        if (Splashed) return;
        Broken = broken;
        Splashed = true;
        var at = HostBody != null && HostBody.IsInsideTree() ? HostBody.GlobalPosition : GlobalPosition;
        var parent = GetParent()?.GetParent() ?? GetTree()?.CurrentScene;
        if (parent != null) PolarityFx.Burst(parent, at, Polarity.Aqua, false, 1.3f);
        QueueFree();
    }
}

/// <summary>
/// Heavy Aqua dome. Allies and the player pass. Enemies are pushed back out.
/// UNCONFIRMED: after the life it splashes and disperses. It does not leave a personal bubble.
/// Flip that by spawning an <see cref="AquaWard"/> here instead of Finish.
/// </summary>
public partial class AquaDome : Node3D
{
    public static readonly List<AquaDome> All = new();
    public float Radius = Constants.AquaDomeRadius;
    public float HealScale = 1f;
    public bool Splashed { get; private set; }
    public int Ejected { get; private set; }
    float _age;

    public static AquaDome Spawn(Node parent, Vector3 at, float radius, float healScale = 1f)
    {
        var dome = new AquaDome
        {
            Name = "AquaDome",
            Radius = radius,
            HealScale = healScale,
        };
        parent.AddChild(dome);
        dome.GlobalPosition = at;
        return dome;
    }

    public override void _EnterTree() => All.Add(this);
    public override void _ExitTree() => All.Remove(this);

    public override void _Ready()
    {
        var water = new StandardMaterial3D
        {
            AlbedoColor = new Color(PolarityVisuals.Color(Polarity.Aqua), 0.18f),
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            EmissionEnabled = true,
            Emission = PolarityVisuals.Color(Polarity.Aqua),
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        };
        AddChild(new MeshInstance3D
        {
            Mesh = new SphereMesh { Radius = Radius, Height = Radius * 2f },
            MaterialOverride = water,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
    }

    public override void _PhysicsProcess(double delta)
    {
        float d = (float)delta;
        _age += d;
        float life = LiveTuning.Get("aqua.dome_life", Constants.AquaDomeLife);
        float heal = LiveTuning.Get("aqua.dome_heal", Constants.AquaDomeHeal) * d * HealScale;
        foreach (var host in StatusHost.All.ToArray())
        {
            if (!GodotObject.IsInstanceValid(host) || host.Body == null) continue;
            if (host.Body.GlobalPosition.DistanceTo(GlobalPosition) > Radius) continue;
            host.NeutralizeThermal();
            HealthComponent.FindOn(host.Body)?.Heal(heal);
            if (!host.IsAlly && host.Body is not PlayerController) Eject(host.Body);
        }
        var player = GetTree()?.GetFirstNodeInGroup("player") as PlayerController;
        if (player != null && player.GlobalPosition.DistanceTo(GlobalPosition) <= Radius)
            player.Health?.Heal(heal);
        if (_age >= life) Finish();
    }

    void Eject(Node3D body)
    {
        var away = body.GlobalPosition - GlobalPosition;
        if (away.LengthSquared() < 0.04f) away = Vector3.Forward;
        body.GlobalPosition = GlobalPosition + away.Normalized() * (Radius + 0.15f);
        Ejected++;
    }

    void Finish()
    {
        if (Splashed) return;
        Splashed = true;
        var parent = GetParent();
        var at = GlobalPosition;
        // UNCONFIRMED: "after 7 s the zone acts like the personal bubble."
        // Default is the splash. Set aqua.dome_becomes_ward to 1 to leave a personal bubble on the player instead.
        if (LiveTuning.Get("aqua.dome_becomes_ward", Constants.AquaDomeBecomesWard) >= 0.5f)
        {
            var player = GetTree()?.GetFirstNodeInGroup("player") as Node3D;
            if (player != null && parent != null) AquaWard.Grant(parent, player, HealScale);
        }
        if (parent != null) PolarityFx.Burst(parent, at, Polarity.Aqua, false, 2f);
        QueueFree();
    }
}
