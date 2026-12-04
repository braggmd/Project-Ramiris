using System.Collections.Generic;
using Godot;
using Remiris.Characters;

namespace Remiris.Art;

/// <summary>v9 art swap (DRAFT): a proxy cast model worn over a <see cref="HumanRig"/>. The rig keeps posing itself from
/// movement and combat (procedural, as before); every frame this node (the actor's child "Look") follows the rig and copies
/// the rig's joint rotations onto the proxy's bones (same rest pose: limbs hanging, identity rotations; the proxy faces +Z
/// so it is turned half a turn). The rig's primitive parts stop rendering. While a combat clip plays on the model (the
/// combat thread's driver, through <see cref="ProxyArt.HookAnim"/>), the clip owns the bones and the copy waits.
/// <see cref="GameGrip"/> gives the game's hand frame (weapon along -Z) on the proxy's grip socket.</summary>
public partial class ProxyRig : Node3D
{
    public string Model { get; private set; } = "";
    public Node3D Body { get; private set; }
    public Node Driver { get; private set; }
    HumanRig _rig;
    AnimationPlayer _ap;
    readonly List<(Node3D src, Node3D dst)> _map = new();
    Node3D _srcHips, _dstHips;
    Vector3 _srcHipsRest, _dstHipsRest;
    float _k = 1f;
    readonly Node3D[] _grip = new Node3D[2];
    Node3D _held;

    /// <summary>The game's hand frame on the proxy (0 = left, 1 = right): weapons point down -Z from it.</summary>
    public Node3D GameGrip(int hand) => _grip[hand];

    static readonly (string rig, string bone)[] Pairs =
    {
        ("Hips", "Hips"), ("Spine", "Spine"), ("Chest", "Chest"), ("Neck", "Neck"), ("Head", "Head"),
        ("ShoulderL", "LeftUpperArm"), ("ElbowL", "LeftLowerArm"), ("HandL", "LeftHand"),
        ("ShoulderR", "RightUpperArm"), ("ElbowR", "RightLowerArm"), ("HandR", "RightHand"),
        ("ThighL", "LeftUpperLeg"), ("KneeL", "LeftLowerLeg"), ("ThighR", "RightUpperLeg"), ("KneeR", "RightLowerLeg"),
    };

    /// <summary>Dress <paramref name="rig"/> as cast member <paramref name="who"/> (see <see cref="ProxyArt.Cast"/>); the
    /// model goes under <paramref name="actor"/> (default: the rig's owner) as "Look". Null when the swap is off or there is
    /// no model. Dressing again as someone else swaps the model.</summary>
    public static ProxyRig Dress(HumanRig rig, string who, Node3D actor = null, string weapon = null)
    {
        if (rig == null || !ProxyArt.On || !ProxyArt.CastBodies || !ProxyArt.Cast.TryGetValue(who ?? "", out var c)) return null;
        actor ??= Owner(rig);
        if (actor == null) return null;
        var have = actor.GetNodeOrNull<ProxyRig>(ProxyArt.LookName);
        if (have != null && have.Model == c.model) return have;
        var body = ProxyArt.Make($"cast/{c.model}.glb");
        if (body == null) return null;
        if (have != null) { actor.RemoveChild(have); have.QueueFree(); }
        ProxyArt.HideGreybox(rig);
        var p = ProxyArt.Mark(new ProxyRig { Name = ProxyArt.LookName, Model = c.model, _rig = rig, ProcessPriority = rig.ProcessPriority + 1 });
        p.Body = ProxyArt.Mark(body);
        p.AddChild(body);
        body.Rotation = new Vector3(0f, Mathf.Pi, 0f);
        p.Bind();
        actor.AddChild(p);
        var w = weapon ?? c.weapon;
        if (w != null) p.Hold($"weapons/{w}.glb");
        p.Sync();
        p.Driver = ProxyArt.HookAnim(actor, p);
        p._ap = Remiris.Combat.CombatAnim.FindPlayer(p);
        return p;
    }

    /// <summary>The actor a rig belongs to: the player (rig under Visual) or the NPC node the rig was made under.</summary>
    static Node3D Owner(HumanRig rig)
    {
        var parent = rig.GetParent() as Node3D;
        if (parent?.Name == "Visual" && parent.GetParent() is Node3D pl) return pl;
        return parent;
    }

    void Bind()
    {
        // scale the model to the rig's 1.83 m frame (the rig's own scale then gives an NPC its height)
        var head = Body.FindChild("Head", true, false) as Node3D;
        float top = head != null ? InModel(head).Y + 0.2f : 1.75f;
        _k = top > 0.5f ? 1.83f / top : 1f;
        Body.Scale = Vector3.One * _k;
        foreach (var (r, b) in Pairs)
        {
            var src = _rig.FindChild(r, true, false) as Node3D;
            var dst = Body.FindChild(b, true, false) as Node3D;
            if (src == null || dst == null) continue;
            _map.Add((src, dst));
            if (r == "Hips") { _srcHips = src; _dstHips = dst; _srcHipsRest = new Vector3(0f, src.Position.Y, 0f); _dstHipsRest = dst.Position; }
        }
        for (int i = 0; i < 2; i++)
        {
            var socket = Body.FindChild(i == 0 ? "LeftHandGrip" : "RightHandGrip", true, false) as Node3D
                ?? Body.FindChild(i == 0 ? "LeftHand" : "RightHand", true, false) as Node3D;
            if (socket == null) continue;
            // undo the half turn and the model scale, so the frame matches the rig's hand frame
            _grip[i] = ProxyArt.Mark(new Node3D { Name = "GameGrip", Rotation = new Vector3(0f, Mathf.Pi, 0f), Scale = Vector3.One / _k });
            socket.AddChild(_grip[i]);
        }
    }

    /// <summary>A bone's rest position in the model's own frame (works before the model is in the tree).</summary>
    Vector3 InModel(Node3D n)
    {
        var t = Transform3D.Identity;
        for (Node3D c = n; c != null && c != Body; c = c.GetParent() as Node3D) t = c.Transform * t;
        return t.Origin;
    }

    /// <summary>Put a proxy weapon in the right hand (NPCs: the game gives them no weapon mesh of their own).</summary>
    public void Hold(string rel)
    {
        _held?.QueueFree(); _held = null;
        if (_grip[1] == null) return;
        var w = ProxyArt.Make(rel);
        if (w == null) return;
        _held = ProxyArt.Mark(w);
        _grip[1].AddChild(w);
        w.Rotation = new Vector3(-Mathf.Pi / 2f, 0f, 0f);   // proxy weapons: grip at the origin, blade +Y -> the game's -Z
    }

    public override void _Process(double delta) => Sync();

    /// <summary>True while a one-shot combat clip owns the bones (loops such as ready and idle leave them to the rig).</summary>
    bool ClipOwns
    {
        get
        {
            if (_ap == null || !_ap.IsPlaying()) return false;
            string a = _ap.CurrentAnimation;
            return a.Length > 0 && _ap.GetAnimation(a)?.LoopMode == Animation.LoopModeEnum.None;
        }
    }

    void Sync()
    {
        if (_rig == null || !IsInstanceValid(_rig)) return;
        if (IsInsideTree() && _rig.IsInsideTree()) GlobalTransform = _rig.GlobalTransform;
        if (ClipOwns) return;
        foreach (var (src, dst) in _map)
        {
            var q = src.Quaternion;
            dst.Quaternion = new Quaternion(-q.X, q.Y, -q.Z, q.W);   // the same turn seen from the half-turned model
        }
        if (_srcHips != null)
        {
            var d = (_srcHips.Position - _srcHipsRest) / _k;
            _dstHips.Position = _dstHipsRest + new Vector3(-d.X, d.Y, -d.Z);
        }
    }
}
