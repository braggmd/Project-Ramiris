using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.AI;

namespace Remiris.Coop;

public enum ActorSlot { P1, P2 }
public enum ControllerKind { Human, AI }

/// <summary>A body a person can play. P2 may be the companion or a character of their own. Not a camera and not a device.</summary>
public interface IPlayableActor : IStealthTarget
{
    ActorSlot Slot { get; }
    ControllerKind Control { get; }
    /// <summary>In the world and still a legal target. A dead body is not.</summary>
    bool ValidTarget { get; }
}

public static class PlayableRoster
{
    static readonly List<IPlayableActor> _all = new();
    public static IReadOnlyList<IPlayableActor> All => _all;

    public static void Register(IPlayableActor actor)
    {
        if (actor == null || _all.Contains(actor)) return;
        _all.Add(actor);
    }

    public static void Unregister(IPlayableActor actor) => _all.Remove(actor);

    /// <summary>Nearest registered body that is still a target. Null when nobody is registered.</summary>
    public static IPlayableActor Nearest(Vector3 from)
    {
        IPlayableActor best = null;
        float bestD = float.MaxValue;
        foreach (var a in _all)
        {
            if (a == null || a.Body == null || !GodotObject.IsInstanceValid(a.Body) || !a.ValidTarget) continue;
            float d = Flat(a.Body.GlobalPosition - from).LengthSquared();
            if (d < bestD) { bestD = d; best = a; }
        }
        return best;
    }

    static Vector3 Flat(Vector3 v) => new(v.X, 0f, v.Z);

    // ---- C1: the lookups that used to take "the first node in the player group" ask here instead.
    /// <summary>Every real player controller in the tree, seat 1 first.</summary>
    public static System.Collections.Generic.List<Remiris.Player.PlayerController> Players(SceneTree tree)
        => tree == null ? new List<Remiris.Player.PlayerController>() : new List<Remiris.Player.PlayerController>(Cached(tree));

    /// <summary>The players, read-only and not copied: for a quick look each frame (don't keep it).</summary>
    public static IReadOnlyList<Remiris.Player.PlayerController> View(SceneTree tree) => tree == null ? System.Array.Empty<Remiris.Player.PlayerController>() : Cached(tree);

    /// <summary>How many real players are in the tree (no list made).</summary>
    public static int Count(SceneTree tree) => tree == null ? 0 : Cached(tree).Count;

    // 12/16 soak: every pickup and every level spot asked for the roster each frame, and each ask walked the group
    // (a Godot array, StringNames, weak refs): 70% of an idle game's garbage and most of its GC stalls. The walk is now
    // made once per frame (and again whenever the group's size changes) and callers get a copy.
    static readonly List<Remiris.Player.PlayerController> _cache = new();
    static ulong _cacheFrame = ulong.MaxValue, _cachePhys = ulong.MaxValue;
    static int _cacheCount = -1;
    static SceneTree _cacheTree;
    static List<Remiris.Player.PlayerController> Cached(SceneTree tree)
    {
        ulong f = Engine.GetProcessFrames(), ph = Engine.GetPhysicsFrames();
        int count = tree.GetNodeCountInGroup(PlayerGroup);
        bool fresh = f == _cacheFrame && ph == _cachePhys && count == _cacheCount && tree == _cacheTree && _cache.TrueForAll(GodotObject.IsInstanceValid);
        if (fresh)
        {   // a seat may be handed out in the same frame
            for (int i = 1; i < _cache.Count; i++) if (_cache[i - 1].Seat > _cache[i].Seat) { _cache.Sort((x, y) => x.Seat.CompareTo(y.Seat)); break; }
            return _cache;
        }
        _cache.Clear();
        foreach (var n in tree.GetNodesInGroup(PlayerGroup))
            if (n is Remiris.Player.PlayerController p && GodotObject.IsInstanceValid(p)) _cache.Add(p);
        _cache.Sort((x, y) => x.Seat.CompareTo(y.Seat));
        _cacheFrame = f; _cachePhys = ph; _cacheCount = count; _cacheTree = tree;
        return _cache;
    }

    /// <summary>Seat 1, the story player: the Prologue child, the debug readouts, the session log. Null when none.</summary>
    public static Remiris.Player.PlayerController Seat1(SceneTree tree)
    {
        if (tree == null) return null;
        return Seat1Walk(tree);
    }
    static readonly StringName PlayerGroup = "player";   // v10 clean-up: no new StringName per call

    static Remiris.Player.PlayerController Seat1Walk(SceneTree tree)
    {
        Remiris.Player.PlayerController first = null;
        foreach (var n in tree.GetNodesInGroup(PlayerGroup))
            if (n is Remiris.Player.PlayerController p && GodotObject.IsInstanceValid(p))
            {
                if (p.Seat == 0) return p;
                first ??= p;
            }
        return first;
    }

    /// <summary>The player controller nearest a point on the ground (a foe's cast, a heat zone). Null when none.</summary>
    public static Remiris.Player.PlayerController NearestPlayer(SceneTree tree, Vector3 from)
    {
        Remiris.Player.PlayerController best = null;
        float bestD = float.MaxValue;
        foreach (var p in Players(tree))
        {
            if (p.Health != null && p.Health.IsDead) continue;
            float d = Flat(p.GlobalPosition - from).LengthSquared();
            if (d < bestD) { bestD = d; best = p; }
        }
        return best ?? Seat1(tree);
    }
}

/// <summary>The companion. A human in this slot locks the romance with P1. The flag is data only.</summary>
public partial class CompanionActor : Node3D, IPlayableActor
{
    public ActorSlot Slot => ActorSlot.P2;
    public ControllerKind Control { get; set; } = ControllerKind.AI;
    public bool Alive { get; set; } = true;
    public bool RomanceWithP1Locked => Control == ControllerKind.Human;
    public bool ValidTarget => IsInsideTree() && Alive;
    public Node3D Body => this;
    public Vector3 SensePoint => GlobalPosition + Vector3.Up * 1.1f;
    public float NoiseRadius => 0f;
    public bool Hidden => false;
    public bool Catchable => true;
    public override void _EnterTree() => PlayableRoster.Register(this);
    public override void _ExitTree() => PlayableRoster.Unregister(this);
    public void DragOut(Vector3 from) { }
    public void TakeHit(float damage, Vector3 knockback, Node source) { }
}

/// <summary>P2's own character. Not the companion, so the romance flag does not apply.</summary>
public partial class GuestActor : Node3D, IPlayableActor
{
    public ActorSlot Slot => ActorSlot.P2;
    public ControllerKind Control { get; set; } = ControllerKind.Human;
    public bool Alive { get; set; } = true;
    public bool IsCompanion => false;
    public bool ValidTarget => IsInsideTree() && Alive;
    public Node3D Body => this;
    public Vector3 SensePoint => GlobalPosition + Vector3.Up * 1.2f;
    public float NoiseRadius => 0f;
    public bool Hidden => false;
    public bool Catchable => true;
    public override void _EnterTree() => PlayableRoster.Register(this);
    public override void _ExitTree() => PlayableRoster.Unregister(this);
    public void DragOut(Vector3 from) { }
    public void TakeHit(float damage, Vector3 knockback, Node source) { }
}
