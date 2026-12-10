using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Audio;
using Remiris.Player;

namespace Remiris.AI;

/// <summary>v5.6 King's Guard in the attack crowd: holds its spot and trades blows; falls when its HP runs out.</summary>
public partial class AttackGuard : Node3D
{
    public float Hp = StealthTuning.GuardHp;
    public bool Fallen { get; private set; }
    public int BlowsTaken { get; private set; }
    public int BlowsDealt { get; private set; }
    public Node3D Foe;   // EnemyAI or ScriptedCultist
    public float SwingT;
    Node3D _fig, _arm;

    public static AttackGuard Make(Node parent, Vector3 at, string name)
    {
        var g = new AttackGuard { Name = name };
        parent.AddChild(g); g.GlobalPosition = at;
        g._fig = Figure(g, "#1F3A93", "#C9A44A", 1.8f, out g._arm, out g._rig);
        return g;
    }

    internal static Node3D Figure(Node3D parent, string body, string trim, float h, out Node3D arm) => Figure(parent, body, trim, h, out arm, out _);

    /// <summary>With <see cref="Remiris.Shared.Constants.HumanNpcModels"/>: a human rig in the coat colour, a trim sash and a blade in the right hand.
    /// <paramref name="arm"/> is then the blade holder (the rig animates the swing); otherwise the old capsule and box arm.</summary>
    internal static Node3D Figure(Node3D parent, string body, string trim, float h, out Node3D arm, out Remiris.Characters.HumanRig rig)
    {
        var f = new Node3D { Name = "Fig" }; parent.AddChild(f);
        var m = new StandardMaterial3D { AlbedoColor = new Color(body), Roughness = 0.7f };
        var t = new StandardMaterial3D { AlbedoColor = new Color(trim), Roughness = 0.35f, Metallic = 0.6f };
        rig = null;
        if (Remiris.Shared.Constants.HumanNpcModels)
        {
            rig = Remiris.Characters.HumanRig.MakeNpc(f, h, new Remiris.Characters.HumanRig.Look { Shirt = new Color(body), Pants = new Color(body).Darkened(0.35f), HairCap = true });
            rig.NpcWalkRef = 2.2f;
            var sash = new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.36f, 0.06f, 0.24f) }, MaterialOverride = t, Position = new Vector3(0, 0.1f, 0), RotationDegrees = new Vector3(0, 0, 18) };
            rig.Chest.AddChild(sash);
            arm = new Node3D { Name = "Arm" };
            rig.HandR.AddChild(arm);
            arm.Position = new Vector3(0, -0.06f, 0);
            arm.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.05f, 0.05f, 0.9f) }, MaterialOverride = t, Position = new Vector3(0, 0, -0.45f) });
            return f;
        }
        f.AddChild(new MeshInstance3D { Mesh = new CapsuleMesh { Radius = 0.26f, Height = h * 0.62f }, MaterialOverride = m, Position = new Vector3(0, h * 0.5f, 0) });
        f.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.14f, Height = 0.28f }, MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color("#C99B78") }, Position = new Vector3(0, h * 0.9f, 0) });
        f.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.5f, 0.06f, 0.3f) }, MaterialOverride = t, Position = new Vector3(0, h * 0.72f, 0) });
        arm = new Node3D { Name = "Arm", Position = new Vector3(0.3f, h * 0.72f, 0) }; f.AddChild(arm);
        arm.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.06f, 0.06f, 0.95f) }, MaterialOverride = t, Position = new Vector3(0, 0, -0.5f) });
        return f;
    }

    public void TakeBlow(float dmg)
    {
        if (Fallen) return;
        Hp -= dmg; BlowsTaken++;
        if (Hp <= 0f) { Fallen = true; if (_fig != null) _fig.Rotation = new Vector3(Mathf.Pi * 0.48f, 0, 0); if (_rig != null) _rig.NpcFallen = true; }
    }
    public void Swing() { SwingT = 0.4f; BlowsDealt++; }
    Remiris.Characters.HumanRig _rig;
    public Remiris.Characters.HumanRig Rig => _rig;

    public void Tick(float d)
    {
        if (Fallen) return;
        if (Foe != null && IsInstanceValid(Foe))
        {
            var to = Foe.GlobalPosition - GlobalPosition; to.Y = 0;
            if (to.LengthSquared() > 0.01f) Rotation = new Vector3(0, Mathf.Atan2(-to.X, -to.Z), 0);
        }
        if (SwingT > 0f) SwingT -= d;
        if (_rig != null) { _rig.Guarding = true; _rig.NpcSwing = SwingT > 0f ? 1f - SwingT / 0.4f : 0f; }
        else if (_arm != null) _arm.Rotation = new Vector3(SwingT > 0f ? -1.1f * Mathf.Sin(SwingT / 0.4f * Mathf.Pi) : -0.2f, 0, 0);
    }
}

/// <summary>v5.6 scripted cultist for the extra guard duels (no AI - it only trades blows with one guard).</summary>
public partial class ScriptedCultist : Node3D
{
    public float Hp = StealthTuning.ScriptedCultistHp;
    public bool Fallen { get; private set; }
    public float SwingT;
    Node3D _fig, _arm;
    public static ScriptedCultist Make(Node parent, Vector3 at, string name, float hp)
    {
        var c = new ScriptedCultist { Name = name, Hp = hp };
        parent.AddChild(c); c.GlobalPosition = at;
        c._fig = AttackGuard.Figure(c, "#2A1A2E", "#7A1020", 1.78f, out c._arm, out c._rig);
        return c;
    }
    Remiris.Characters.HumanRig _rig;
    public Remiris.Characters.HumanRig Rig => _rig;
    public void TakeBlow(float dmg) { if (Fallen) return; Hp -= dmg; if (Hp <= 0f) { Fallen = true; _fig.Rotation = new Vector3(-Mathf.Pi * 0.48f, 0, 0); if (_rig != null) _rig.NpcDowned = true; } }
    public void Tick(float d, Vector3 face)
    {
        if (Fallen) return;
        var to = face - GlobalPosition; to.Y = 0;
        if (to.LengthSquared() > 0.01f) Rotation = new Vector3(0, Mathf.Atan2(-to.X, -to.Z), 0);
        if (SwingT > 0f) SwingT -= d;
        if (_rig != null) { _rig.Guarding = true; _rig.NpcSwing = SwingT > 0f ? 1f - SwingT / 0.4f : 0f; }
        else if (_arm != null) _arm.Rotation = new Vector3(SwingT > 0f ? -1.1f * Mathf.Sin(SwingT / 0.4f * Mathf.Pi) : -0.2f, 0, 0);
    }
}
