using System.Collections.Generic;
using Godot;
using Remiris.Characters;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Tuning;
using Remiris.World;

namespace Remiris.Field;

/// <summary>Cast ranks for Aqua shields. A greater rank replaces a lesser one. F3 can retune the order.</summary>
public static class AquaShieldRanks
{
    public static int Spl => Of("aqua.rank.spl", Constants.AquaRankSpl);
    public static int Sph => Of("aqua.rank.sph", Constants.AquaRankSph);
    public static int Dpl => Of("aqua.rank.dpl", Constants.AquaRankDpl);
    public static int Dph => Of("aqua.rank.dph", Constants.AquaRankDph);
    public static int Of(string key, float fallback) => Mathf.RoundToInt(LiveTuning.Get(key, fallback));
}

/// <summary>Personal Aqua bubble. Heals over time. Ends at 7 s or when the temporary shield breaks, then splashes away.</summary>
public partial class AquaWard : Node3D
{
    public static readonly List<AquaWard> All = new();
    public float Shield { get; private set; }
    public float Age { get; private set; }
    public bool Splashed { get; private set; }
    public bool Broken { get; private set; }
    public bool Held { get; private set; }
    public bool Sent { get; private set; }
    public int Rank { get; private set; }
    public Node3D HostBody { get; private set; }
    public Node3D Caster { get; private set; }
    public float HealScale { get; private set; } = 1f;
    /// <summary>A sent ally bubble does nothing while that caster's dome is up.</summary>
    public bool Dormant => Sent && AquaDome.BlocksAllySend(Caster);

    public static AquaWard On(Node body)
    {
        if (body == null) return null;
        foreach (var w in All)
            if (GodotObject.IsInstanceValid(w) && !w.Splashed && w.HostBody == body) return w;
        return null;
    }

    public static int SentBy(Node3D caster)
    {
        int n = 0;
        foreach (var w in All)
            if (GodotObject.IsInstanceValid(w) && !w.Splashed && w.Sent && w.Caster == caster) n++;
        return n;
    }

    public static bool BlocksSend(Node3D caster, int rank)
    {
        foreach (var w in All)
            if (GodotObject.IsInstanceValid(w) && !w.Splashed && w.Sent && w.Caster == caster && w.Rank >= rank)
                return true;
        return false;
    }

    /// <summary>Returns null when a stronger shield is already on that body.</summary>
    public static AquaWard Grant(Node parent, Node3D body, float scale, int rank, Node3D caster, bool sent, bool held = false)
    {
        var old = On(body);
        if (old != null && old.Rank > rank) return null;
        if (old != null) old.Finish(false);
        var ward = new AquaWard
        {
            Name = held ? "AquaHeldShield" : "AquaWard",
            HostBody = body,
            Caster = caster,
            Rank = rank,
            Sent = sent,
            Held = held,
            HealScale = scale,
        };
        float hp = held
            ? LiveTuning.Get("aqua.held_shield", Constants.AquaHeldShield)
            : LiveTuning.Get("aqua.ward_shield", Constants.AquaWardShield);
        ward.Shield = hp * scale;
        body.AddChild(ward);
        ward.Position = Vector3.Up * 1.0f;
        return ward;
    }

    public static bool TryAbsorb(Node victim, float amount)
    {
        var w = On(victim);
        if (w == null || w.Dormant) return false;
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
        if (!Held && !Dormant)
        {
            float life = LiveTuning.Get("aqua.ward_life", Constants.AquaWardLife);
            float rate = LiveTuning.Get("aqua.ward_heal", Constants.AquaWardHeal);
            HealthComponent.FindOn(HostBody)?.Heal(rate * d * HealScale);
            if (Age >= life) { Finish(false); return; }
        }
        else if (!Held && Age >= LiveTuning.Get("aqua.ward_life", Constants.AquaWardLife))
        {
            Finish(false);
            return;
        }
        if (Shield <= 0f) Finish(true);
    }

    public void Finish(bool broken)
    {
        if (Splashed) return;
        Broken = broken;
        Splashed = true;
        if (Held && broken && HostBody is PlayerController pc) pc.Caster?.NoteHeldShieldBroke();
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
    public Node3D CasterBody { get; private set; }
    public bool Splashed { get; private set; }
    public int Ejected { get; private set; }
    float _age;

    public static bool BlocksAllySend(Node3D caster)
    {
        if (caster == null) return false;
        foreach (var dome in All)
            if (GodotObject.IsInstanceValid(dome) && !dome.Splashed && dome.CasterBody == caster) return true;
        return false;
    }

    public static AquaDome Spawn(Node parent, Vector3 at, float radius, float healScale = 1f, Node3D owner = null)
    {
        var dome = new AquaDome
        {
            Name = "AquaDome",
            Radius = radius,
            HealScale = healScale,
            CasterBody = owner,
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
            OverwriteLesser(host.Body);
            if (!host.IsAlly && host.Body is not PlayerController) Eject(host.Body);
        }
        var player = GetTree()?.GetFirstNodeInGroup("player") as PlayerController;
        if (player != null && player.GlobalPosition.DistanceTo(GlobalPosition) <= Radius)
        {
            player.Health?.Heal(heal);
            OverwriteLesser(player);
        }
        if (_age >= life) Finish();
    }

    void OverwriteLesser(Node3D body)
    {
        var ward = AquaWard.On(body);
        if (ward != null && !ward.Held && ward.Rank < AquaShieldRanks.Dph) ward.Finish(false);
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
            if (player != null && parent != null)
                AquaWard.Grant(parent, player, HealScale, AquaShieldRanks.Dph, player, sent: false);
        }
        if (parent != null) PolarityFx.Burst(parent, at, Polarity.Aqua, false, 2f);
        QueueFree();
    }
}
