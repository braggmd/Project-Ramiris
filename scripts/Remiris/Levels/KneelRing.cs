using System.Collections.Generic;
using Godot;
using Remiris.Core;
using Remiris.Story;

namespace Remiris.Levels;

/// <summary>v9 integration glue (12/04): the spared priests kneel in the ring by the door during Cassius's door fight,
/// and each one he spends (BossMoves.PriestSpent) plays its ash fade and is gone. Bodies are the boss-art priest models
/// (art/anim/priest_&lt;id&gt;_anims.glb, clips BS_&lt;id&gt;_kneel and BS_&lt;id&gt;_ash_fade); with no model a plain marker
/// stands in. Fight-only: a retry builds the ring again from the flags, as the boss file's CANON lock asks.</summary>
public partial class KneelRing : Node3D
{
    public const float Radius = 6f;        // PROTOTYPE m: ring distance from Cassius's start, behind him
    public const float FadeFallback = 1.6f; // PROTOTYPE s: fade time when the clip is missing
    public readonly Dictionary<string, Node3D> Bodies = new();
    public readonly List<string> Faded = new();
    BossMoves _moves;

    public static KneelRing Attach(Node parent, BossMoves moves)
    {
        if (moves?.Body == null || !GodotObject.IsInstanceValid(moves.Body)) return null;
        var r = new KneelRing { Name = "KneelRing", _moves = moves };
        parent.AddChild(r);
        r.GlobalPosition = moves.Body.GlobalPosition;
        r.Build();
        moves.PriestSpent += r.Spend;
        return r;
    }

    public override void _ExitTree() { if (_moves != null && GodotObject.IsInstanceValid(_moves)) _moves.PriestSpent -= Spend; }

    bool Kneels(string id)
    {
        bool lives = _moves.PriestLives?.Invoke(id) ?? !StoryFlags.Has(Campaign.FlagPriestDead + id);
        return lives && (_moves.PriestKneels?.Invoke(id) ?? StoryFlags.Has(Campaign.FlagPriestSpared + id));
    }

    void Build()
    {
        var hand = BossMoves.Hand;
        for (int i = 0; i < hand.Length; i++)
        {
            var id = hand[i].Id;
            if (!Kneels(id)) continue;
            float a = Mathf.Pi * (0.65f + 0.7f * i / Mathf.Max(1, hand.Length - 1));   // an arc behind him
            var at = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * Radius;
            var body = MakeBody(id);
            AddChild(body);
            body.Position = at;
            body.LookAt(GlobalPosition, Vector3.Up);
            Play(body, $"BS_{id}_kneel");
            Bodies[id] = body;
        }
    }

    static Node3D MakeBody(string id)
    {
        var path = $"res://art/anim/priest_{id}_anims.glb";
        if (ResourceLoader.Exists(path) && EngineCalls.Load<PackedScene>(path)?.Instantiate() is Node3D n) { n.Name = "Kneel_" + id; return n; }
        var m = new MeshInstance3D { Name = "Kneel_" + id, Mesh = new CapsuleMesh { Radius = 0.3f, Height = 1.1f } };
        m.Position = Vector3.Up * 0.55f;
        var root = new Node3D { Name = "Kneel_" + id }; root.AddChild(m);
        return root;
    }

    static float Play(Node3D body, string clip)
    {
        if (body.FindChild("*", true, false) == null) return 0f;
        foreach (var c in body.FindChildren("*", "AnimationPlayer", true, false))
            if (c is AnimationPlayer ap)
                foreach (var name in ap.GetAnimationList())
                    if (name == clip || name.EndsWith("/" + clip)) { ap.Play(name); return (float)ap.GetAnimation(name).Length; }
        return 0f;
    }

    /// <summary>He laid a hand on this priest: the ash fade plays and the body goes.</summary>
    public void Spend(string id)
    {
        if (!Bodies.TryGetValue(id, out var body) || !GodotObject.IsInstanceValid(body)) return;
        Bodies.Remove(id);
        Faded.Add(id);
        float len = Play(body, $"BS_{id}_ash_fade");
        var t = CreateTween();
        if (len <= 0f) { t.TweenProperty(body, "scale", new Vector3(1f, 0.05f, 1f), FadeFallback); }
        else t.TweenInterval(len);
        t.TweenCallback(Callable.From(body.QueueFree));
    }
}
