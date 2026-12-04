using System.Collections.Generic;
using Godot;
using Remiris.AI;
using Remiris.Characters;
using Remiris.Core;
using Remiris.Player;
using Remiris.Shared;

namespace Remiris.Coop;

/// <summary>
/// C2 (v9 co-op, OPTION): three of Moddz's assist verbs (`Moddz_coop_assist_verbs_v0_2_OPTION.md`), plus friendly fire off.
/// All start the same way: hold Use (E / pad Square) next to your partner. A tap is still pick-up.
///   Steady: partner is staggered, stunned or grabbed. Hold 0.6 s within 1.5 m: it clears. No revive (no downed state).
///   Cover:  a foe is coming at your partner. Within 2 m: for 2 s your partner takes half damage from anything over 3 m away.
///   Boost:  otherwise. Within 1.2 m: a 1.5 s window opens; your partner jumps in it and goes about 2.4 m up.
/// [GUESS] Moddz limits boosts to tagged walls; no geometry is tagged yet, so it works anywhere for now.
/// Friendly fire: a player's hit on the other player does nothing (Moddz item 16). Status tags still land.
/// Every completed assist writes a guest.* deed for seat 2 (never bond.*).
/// </summary>
public partial class CoopAssists : Node
{
    public enum Verb { None, Steady, Cover, Boost }
    public PlayerController[] Seats = new PlayerController[2];
    public GuestSession Guest;
    public int Steadies { get; private set; }
    public int Covers { get; private set; }
    public int Boosts { get; private set; }
    public int FriendlyBlocked { get; private set; }
    public string Last { get; private set; } = "";
    /// <summary>Tests press this instead of the Use action.</summary>
    public readonly bool[] ScriptedHold = new bool[2];
    readonly float[] _hold = new float[2];
    readonly bool[] _fired = new bool[2];
    readonly float[] _boostWindow = new float[2];   // indexed by receiver
    readonly bool[] _jumpWas = new bool[2];
    readonly float[] _coverLeft = new float[2];      // indexed by covered player
    System.Func<Node, Node, float, bool> _prevIntercept;
    readonly Dictionary<PlayerController, System.Action<float, Node>> _coverHooks = new();

    public static bool Near(Node3D a, Node3D b, float m) => a.GlobalPosition.DistanceTo(b.GlobalPosition) <= m;

    public override void _Ready()
    {
        _prevIntercept = HealthComponent.Intercept;
        HealthComponent.Intercept = (src, body, amt) => FriendlyFire(src, body) || (_prevIntercept?.Invoke(src, body, amt) ?? false);
        foreach (var p in Seats) if (p != null) HookCover(p);
    }

    public override void _ExitTree()
    {
        HealthComponent.Intercept = _prevIntercept;
        foreach (var (p, h) in _coverHooks) if (IsInstanceValid(p) && p.Health != null) p.Health.OnDamaged -= h;
        _coverHooks.Clear();
    }

    bool FriendlyFire(Node src, Node body)
    {
        if (body is not PlayerController hurt) return false;
        for (var n = src; n != null; n = n.GetParent())
            if (n is PlayerController giver && giver != hurt && (giver == Seats[0] || giver == Seats[1])) { FriendlyBlocked++; return true; }
        return false;
    }

    void HookCover(PlayerController p)
    {
        System.Action<float, Node> h = (applied, src) =>
        {
            int i = System.Array.IndexOf(Seats, p);
            if (i < 0 || _coverLeft[i] <= 0f || applied <= 0f || src is not Node3D s3 || !IsInstanceValid(s3)) return;
            if (s3.GlobalPosition.DistanceTo(p.GlobalPosition) > 3f) p.Health.Heal(applied * (1f - Constants.CoopCoverRangedMult));
        };
        p.Health.OnDamaged += h;
        _coverHooks[p] = h;
    }

    /// <summary>The verb a hold would start right now, or None with a reason.</summary>
    public Verb Pick(int giver, out string reason)
    {
        var g = Seats[giver]; var r = Seats[1 - giver];
        reason = "";
        if (g == null || r == null || !IsInstanceValid(g) || !IsInstanceValid(r)) { reason = "no partner"; return Verb.None; }
        if (g.Health.IsDead || r.Health.IsDead) { reason = "down"; return Verb.None; }
        if ((r.StaggerT > 0f || r.Stunned || r.Grabbed) && Near(g, r, Constants.CoopSteadyRange)) return Verb.Steady;
        if (Threatened(r) && Near(g, r, Constants.CoopCoverRange)) return Verb.Cover;
        if (Near(g, r, Constants.CoopBoostRange) && g.IsOnFloor() && r.IsOnFloor()) return Verb.Boost;
        reason = "too far";
        return Verb.None;
    }

    bool Threatened(PlayerController p)
    {
        foreach (var n in GetTree().GetNodesInGroup("enemy"))
            if (n is EnemyAI e && IsInstanceValid(e) && e.Target?.Body == p && e.Attacking) return true;
        return false;
    }

    public override void _PhysicsProcess(double delta) { long fc = Remiris.Playtest.FrameCost.Begin(); Timed_PhysicsProcess(delta); Remiris.Playtest.FrameCost.End(Remiris.Playtest.FrameCost.Coop, fc); }   // v9 perf pass: per-system meter
    void Timed_PhysicsProcess(double delta)
    {
        float d = (float)delta;
        for (int i = 0; i < 2; i++)
        {
            var g = Seats[i];
            if (g == null || !IsInstanceValid(g)) continue;
            if (_coverLeft[i] > 0f) _coverLeft[i] -= d;
            bool held = ScriptedHold[i] || CoopInput.Held(g.Seat, InputActions.Use);
            if (!held) { _hold[i] = 0f; _fired[i] = false; }
            else
            {
                _hold[i] += d;
                if (!_fired[i] && _hold[i] >= Constants.CoopAssistHold)
                {
                    var v = Pick(i, out _);
                    if (v == Verb.Cover) { _fired[i] = true; _coverLeft[1 - i] = Constants.CoopCoverTime; Covers++; Done(i, "cover"); }
                    else if (v == Verb.Boost) { _fired[i] = true; _boostWindow[1 - i] = Constants.CoopBoostWindow; Done(i, "boost_offered"); }
                    else if (v == Verb.Steady && _hold[i] >= Constants.CoopSteadyHold) { _fired[i] = true; Seats[1 - i].Steadied(); Steadies++; Done(i, "steady"); }
                }
            }
            // the receiver's side of a boost: a jump press inside the window
            var r = Seats[i];
            bool jump = CoopInput.Held(r.Seat, InputActions.Jump) || ScriptedJump[i];
            bool jumpDown = jump && !_jumpWas[i];
            _jumpWas[i] = jump;
            if (_boostWindow[i] > 0f)
            {
                _boostWindow[i] -= d;
                var giver = Seats[1 - i];
                if (jumpDown && giver != null && Near(giver, r, Constants.CoopBoostRange * 1.5f))
                {
                    r.Velocity = new Vector3(r.Velocity.X, Constants.CoopBoostVelocity, r.Velocity.Z);
                    _boostWindow[i] = 0f; Boosts++; Done(1 - i, "boost");
                }
            }
        }
    }
    /// <summary>Tests press this instead of the Jump action.</summary>
    public readonly bool[] ScriptedJump = new bool[2];
    public bool CoverOn(int seat) => _coverLeft[seat] > 0f;
    public bool BoostOpen(int seat) => _boostWindow[seat] > 0f;

    void Done(int giver, string verb)
    {
        Last = $"P{giver + 1} {verb}";
        Seats[giver]?.Post(verb switch { "steady" => "Steadied your partner", "cover" => "Covering your partner", "boost_offered" => "Boost ready: partner, jump", "boost" => "Boosted", _ => "" });
        if (giver == 1 && Guest != null && verb != "boost_offered") Guest.Profile.Deeds.Append($"{SaveSchema.GuestPrefix}assist.{verb}");
    }
}

/// <summary>C2: foes are tougher while two players are in. Health only; no level scaling (enemy strength is fixed per
/// region by the systems thread). Attack turns are already counted per target, so a second player already draws its own.</summary>
public static class CoopFoes
{
    const string Meta = "coop_base_hp";
    public static bool On { get; private set; }
    static SceneTree _tree;

    public static void Enable(SceneTree tree)
    {
        if (On || tree == null) return;
        On = true; _tree = tree;
        foreach (var n in tree.GetNodesInGroup("enemy")) Toughen(n as EnemyAI);
        tree.NodeAdded += OnAdded;
    }

    public static void Disable()
    {
        if (!On) return;
        On = false;
        if (_tree != null && GodotObject.IsInstanceValid(_tree))
        {
            _tree.NodeAdded -= OnAdded;
            foreach (var n in _tree.GetNodesInGroup("enemy"))
                if (n is EnemyAI e && e.Health != null && e.HasMeta(Meta)) { e.Health.Rescale((float)e.GetMeta(Meta)); e.RemoveMeta(Meta); }
        }
        _tree = null;
    }

    static void OnAdded(Node n)
    {
        // a foe spawned mid-session: its health node enters before it is ready, so the max can change before Current is set
        if (n is HealthComponent hc && hc.GetParent() is EnemyAI e && !e.HasMeta(Meta))
        { e.SetMeta(Meta, hc.MaxHealth); hc.MaxHealth *= Constants.CoopFoeHealthMult; }
    }

    /// <summary>A boss file sets its body's health after it spawned (BossRunner): with two players in, that health is the
    /// base and the body gets the co-op share on top, so leaving puts it back.</summary>
    public static float BossHealth(EnemyAI e, float hp)
    {
        if (!On || e == null) return hp;
        e.SetMeta(Meta, hp);
        return hp * Constants.CoopFoeHealthMult;
    }

    static void Toughen(EnemyAI e)
    {
        if (e == null || e.Health == null || e.HasMeta(Meta)) return;
        e.SetMeta(Meta, e.Health.MaxHealth);
        e.Health.Rescale(e.Health.MaxHealth * Constants.CoopFoeHealthMult);
    }
}
