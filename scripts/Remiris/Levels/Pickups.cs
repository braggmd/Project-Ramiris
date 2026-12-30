using Godot;
using Remiris.Player;
using Remiris.Systems;

namespace Remiris.Levels;

/// <summary>Plan phase 2 (12/10): the world pickups for collectibles and foci. All three check the players each physics
/// frame (a few metres, cheap) and take themselves away once taken; a placed one already taken (saved) never shows.
/// <list type="bullet">
/// <item><see cref="Glint"/>: a small spinning crystal chip; it flies to a player within reach (Jak's orbs).</item>
/// <item><see cref="RelicPickup"/>: a rare find with a slow pulse of light; walk into it.</item>
/// <item><see cref="FocusPickup"/>: a focus on a small plinth; walk into it.</item>
/// </list></summary>
public abstract partial class Pickup : Node3D
{
    public string Id = "";
    public float Reach = 1.1f;
    protected float T;
    public bool Taken { get; private set; }

    protected abstract bool AlreadyTaken();
    protected abstract void Take(PlayerController by);

    public override void _Ready()
    {
        if (AlreadyTaken()) { QueueFree(); return; }
        AddToGroup("pickup");
        Build();
    }

    protected abstract void Build();

    public override void _PhysicsProcess(double delta)
    {
        if (Taken) return;
        T += (float)delta;
        Spin((float)delta);
        var seats = Remiris.Coop.PlayableRoster.View(GetTree());
        for (int i = 0; i < seats.Count; i++)
        {
            var p = seats[i];
            if (p.Health.IsDead) continue;
            float dist = (p.GlobalPosition + Vector3.Up * 0.8f).DistanceTo(GlobalPosition);
            if (dist <= Reach) { Taken = true; Take(p); QueueFree(); return; }
            Near(p, dist, (float)delta);
        }
    }

    protected virtual void Spin(float d) { }
    protected virtual void Near(PlayerController p, float dist, float d) { }

    protected static StandardMaterial3D Glow(string hex, float energy) => Remiris.Field.PolarityFx.Glow(new Color(hex), energy, 1f);
}

public partial class Glint : Pickup
{
    public const float Magnet = 2.6f;      // PROTOTYPE m: a glint this close flies to the player
    public int Value = 1;
    public bool Loose;                     // shaken from fodder: not saved, fades after a while
    MeshInstance3D _chip;
    static StandardMaterial3D _mat;

    protected override bool AlreadyTaken() => !Loose && Collectibles.GlintTaken(Id);
    protected override void Build()
    {
        _mat ??= Glow("#9FE6FF", 2.2f);
        _chip = new MeshInstance3D { Name = "Chip", VisibilityRangeEnd = 90f, Mesh = new PrismMesh { Size = new Vector3(0.16f, 0.26f, 0.16f) }, MaterialOverride = _mat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        AddChild(_chip);
        Reach = 0.9f;
    }
    protected override void Spin(float d)
    {
        if (_chip != null) { _chip.RotateY(d * 2.5f); _chip.Position = Vector3.Up * (0.06f * Mathf.Sin(T * 3f)); }
        if (Loose && T > 30f) QueueFree();
    }
    protected override void Near(PlayerController p, float dist, float d)
    {
        if (dist > Magnet) return;
        var to = p.GlobalPosition + Vector3.Up * 0.8f;
        GlobalPosition = GlobalPosition.MoveToward(to, d * Mathf.Lerp(14f, 5f, dist / Magnet));
    }
    protected override void Take(PlayerController by)
    {
        Collectibles.TakeGlint(Loose ? "" : Id, Value);
        Remiris.Audio.AudioHooks.Play("pickup");
    }

    /// <summary>A trail of glints from <paramref name="a"/> to <paramref name="b"/> (local to <paramref name="parent"/>),
    /// ids "&lt;id&gt;_0".. so each is taken once.</summary>
    public static void Trail(Node3D parent, string id, Vector3 a, Vector3 b, int count, float lift = 0.6f)
    {
        for (int i = 0; i < count; i++)
        {
            var g = new Glint { Name = $"Glint_{id}_{i}", Id = $"{id}_{i}" };
            parent.AddChild(g);
            g.Position = a.Lerp(b, count == 1 ? 0.5f : i / (float)(count - 1)) + Vector3.Up * lift;
        }
    }

    /// <summary>A few loose glints shaken from a beaten foe.</summary>
    public static void Shake(Node parent, Vector3 at, int count)
    {
        var rng = new RandomNumberGenerator();
        for (int i = 0; i < count; i++)
        {
            var g = new Glint { Name = "LooseGlint", Loose = true, TopLevel = true };
            parent.AddChild(g);
            g.GlobalPosition = at + new Vector3(rng.RandfRange(-0.6f, 0.6f), 0.7f + 0.15f * i, rng.RandfRange(-0.6f, 0.6f));
        }
    }
}

public partial class RelicPickup : Pickup
{
    public string LastLine { get; private set; } = "";
    MeshInstance3D _look; OmniLight3D _light;
    protected override bool AlreadyTaken() => Collectibles.HasRelic(Id);
    protected override void Build()
    {
        var r = Collectibles.GetRelic(Id);
        Mesh mesh = r?.Kind switch
        {
            "whisper_shard" => new PrismMesh { Size = new Vector3(0.22f, 0.5f, 0.22f) },
            "king_scrap" => new BoxMesh { Size = new Vector3(0.36f, 0.03f, 0.26f) },
            _ => new BoxMesh { Size = new Vector3(0.3f, 0.02f, 0.4f) },
        };
        _look = new MeshInstance3D { Name = "Relic", Mesh = mesh, MaterialOverride = Glow(r?.Kind == "whisper_shard" ? "#C9B6FF" : "#F2DDA4", 1.6f) };
        AddChild(_look);
        _light = new OmniLight3D { LightColor = new Color("#F2DDA4"), LightEnergy = 0.6f, OmniRange = 2.5f, ShadowEnabled = false };
        AddChild(_light);
    }
    protected override void Spin(float d)
    {
        if (_look != null) { _look.RotateY(d * 0.8f); _look.Position = Vector3.Up * (0.1f * Mathf.Sin(T * 1.6f)); }
        if (_light != null) _light.LightEnergy = 0.45f + 0.25f * Mathf.Sin(T * 2.2f);
    }
    protected override void Take(PlayerController by)
    {
        LastLine = Collectibles.TakeRelic(Id);
        if (LastLine != "") by.Post(LastLine);
    }
}

public partial class FocusPickup : Pickup
{
    protected override bool AlreadyTaken() => Foci.Owns(Id);
    MeshInstance3D _look;
    protected override void Build()
    {
        AddChild(new MeshInstance3D { Name = "Plinth", Mesh = new CylinderMesh { TopRadius = 0.35f, BottomRadius = 0.45f, Height = 0.7f }, MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color("#4A3F38") }, Position = Vector3.Down * 0.45f });
        _look = new MeshInstance3D { Name = "Focus", Mesh = new TorusMesh { InnerRadius = 0.12f, OuterRadius = 0.22f }, MaterialOverride = Glow("#E8A040", 1.8f) };
        AddChild(_look);
        _look.Position = Vector3.Up * 0.25f;
    }
    protected override void Spin(float d) { if (_look != null) { _look.RotateY(d * 1.2f); _look.RotateX(d * 0.5f); } }
    protected override void Take(PlayerController by) => Foci.Give(Id, by.Post);
}
