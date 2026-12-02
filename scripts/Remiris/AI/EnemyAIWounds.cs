using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Shared;

namespace Remiris.AI;

/// <summary>Oriid, 12/02/2026: the game shows full violence with no blood and no gore. A wound lets out a faint glow.
/// The Cult and its Thralls are corrupted, so theirs is black and it runs. When a body dies there is a flash of light
/// where it lies (the soul leaving) and what is left turns to white stone in the pose it died in.
/// Colours, sizes and times are PROTOTYPE [GUESS]. Dismemberment is not built here.</summary>
public partial class EnemyAI
{
    /// <summary>The Cult and what it made. Their wounds run black.</summary>
    public bool Corrupted => CorruptedOverride ?? (Def != null && (Def.IsThrall || Def.Id is "cultist" or "handler" or "beast"));
    /// <summary>Every foe in the build today belongs to the Cult. Set false for a guard, a citizen or anyone clean, true for someone who turned.</summary>
    public bool? CorruptedOverride;
    public int WoundsShown { get; private set; }
    public bool Calcified { get; private set; }
    public static int CalcifiedTotal { get; private set; }
    public static string LastWoundKind { get; private set; } = "";
    static readonly List<Node3D> Statues = new();

    static readonly Color SoulGlow = new("#FFF1C9");
    static readonly Color Corruption = new("#07060A");
    static readonly Color Stone = new("#E9E6DF");

    void SetupWounds()
    {
        Health.OnDamaged += (amt, src) =>
        {
            if (amt <= 0f || !IsInsideTree()) return;
            Vector3 from = src is Node3D n && IsInstanceValid(n) ? n.GlobalPosition : GlobalPosition + Vector3.Forward;
            ShowWound(from, amt);
        };
    }

    /// <summary>A few motes leave the body on the side the hit came from: pale light, or black drops for the corrupted.</summary>
    void ShowWound(Vector3 from, float amount)
    {
        var world = GetParent();
        if (world == null) return;
        WoundsShown++; LastWoundKind = Corrupted ? "black" : "glow";
        var side = from - GlobalPosition; side.Y = 0f;
        side = side.LengthSquared() > 0.01f ? side.Normalized() : Vector3.Forward;
        var at = GlobalPosition + Vector3.Up * Def.Height * 0.6f + side * Def.Radius;
        int count = Mathf.Clamp(Mathf.RoundToInt(amount / Constants.WoundMotePerDamage), 2, Constants.WoundMoteMax);
        var mat = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha };
        if (Corrupted) mat.AlbedoColor = Corruption;
        else { mat.AlbedoColor = new Color(SoulGlow, Constants.WoundGlowAlpha); mat.EmissionEnabled = true; mat.Emission = SoulGlow; mat.EmissionEnergyMultiplier = Constants.WoundGlowEnergy; }
        var root = new Node3D { Name = Corrupted ? "WoundBlack" : "WoundGlow" };
        world.AddChild(root);
        root.GlobalPosition = at;
        var tw = root.CreateTween().SetParallel();
        for (int i = 0; i < count; i++)
        {
            var m = new MeshInstance3D { Mesh = new SphereMesh { Radius = Corrupted ? 0.07f : 0.045f, Height = Corrupted ? 0.14f : 0.09f, RadialSegments = 6, Rings = 3 }, MaterialOverride = mat };
            root.AddChild(m);
            var dir = (side + new Vector3(_rng.RandfRange(-0.6f, 0.6f), _rng.RandfRange(0f, 0.7f), _rng.RandfRange(-0.6f, 0.6f))).Normalized();
            // light drifts up and fades; the black stuff is heavy and falls
            var end = dir * _rng.RandfRange(0.5f, 1.1f) + (Corrupted ? Vector3.Down * (Def.Height * 0.6f) : Vector3.Up * 0.5f);
            tw.TweenProperty(m, "position", end, Constants.WoundMoteTime).SetEase(Corrupted ? Tween.EaseType.In : Tween.EaseType.Out);
            tw.TweenProperty(m, "scale", Vector3.One * 0.2f, Constants.WoundMoteTime);
        }
        tw.Chain().TweenCallback(Callable.From(root.QueueFree));
    }

    bool _soulFlashed;
    /// <summary>Called every frame while dead. A flash as the soul leaves, then the body is stone.</summary>
    void DeathLook()
    {
        if (!_soulFlashed)
        {
            _soulFlashed = true;
            var flash = new OmniLight3D { Name = "SoulFlash", LightColor = SoulGlow, LightEnergy = Constants.SoulFlashEnergy, OmniRange = 6f, Position = new Vector3(0, Def.Height * 0.5f, 0) };
            AddChild(flash);
            flash.CreateTween().TweenProperty(flash, "light_energy", 0f, Constants.SoulFlashTime);
        }
        if (!Calcified && _deathT >= Constants.CalcifyAfter) Calcify();
    }

    /// <summary>Leave a white stone copy of the body where it fell. The enemy node itself is still freed on its old timer.</summary>
    void Calcify()
    {
        Calcified = true;
        var world = GetParent();
        if (world == null) return;
        var stone = new StandardMaterial3D { AlbedoColor = Stone, Roughness = 0.95f };
        var statue = new Node3D { Name = "Calcified" };
        world.AddChild(statue);
        statue.AddToGroup("calcified");
        foreach (var n in FindChildren("*", "MeshInstance3D", true, false))
        {
            if (n is not MeshInstance3D m || !m.IsVisibleInTree() || m.Mesh == null || m.Mesh is TorusMesh or QuadMesh or PlaneMesh) continue;
            var copy = new MeshInstance3D { Mesh = m.Mesh, MaterialOverride = stone };
            statue.AddChild(copy);
            copy.GlobalTransform = m.GlobalTransform;
            m.Visible = false;
        }
        CalcifiedTotal++;
        Statues.RemoveAll(s => !IsInstanceValid(s));
        Statues.Add(statue);
        while (Statues.Count > Constants.CalcifyMaxStatues) { Statues[0].QueueFree(); Statues.RemoveAt(0); }
        var t = statue.CreateTween();
        t.TweenInterval(Constants.CalcifyStay);
        t.TweenCallback(Callable.From(statue.QueueFree));
    }
}
