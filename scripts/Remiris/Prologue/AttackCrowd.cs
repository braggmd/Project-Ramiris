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

/// <summary>
/// v5.6 attack crowd (scripted; Oriid: "scripted is fine"). Starts with the flee after the cutscene:
/// - every enemy whose def id is in StealthTuning.GuardEngagers (default Hulks + Wardens, Oriid) is given a King's Guard to
///   fight: the guard appears beside it and holds that spot; they trade blows until the guard falls, then the enemy goes back
///   to its loop. Everything else (Thrall pawns) hunts the kid as before.
/// - ExtraGuardDuels guard-vs-cultist duels at the plaza GuardPost markers (scripted both ways: even duels the guard wins).
/// - CivilianCount civilians run for the ring exits; CivilianFallers of them fall on the way. Screams (placeholder tones):
///   "scream_near" within ScreamNearRadius of the kid, "scream_far" otherwise, plus distant screams for ScreamFarFor s.
/// </summary>
public partial class AttackCrowd : Node3D
{
    public static AttackCrowd Instance { get; private set; }
    public readonly List<AttackGuard> Guards = new();
    public readonly List<(AttackGuard g, ScriptedCultist c, bool guardWins)> Duels = new();
    public readonly List<(FestivalNpc n, Vector3 exit, float fallAt)> Civilians = new();
    public readonly List<EnemyAI> Engaged = new();
    public int Escaped { get; private set; }
    public int CiviliansFallen { get; private set; }
    public int ScreamsNear { get; private set; }
    public int ScreamsFar { get; private set; }
    public float T { get; private set; }
    float _farT;
    PlayerController _kid;
    readonly RandomNumberGenerator _rng = new() { Seed = 5606 };

    /// <summary>Ring exits (main paths) the civilians run for: Crown 90, Warren 30, Veinworks -25, Processional -90,
    /// Dustveil -150, Citadel Spine 160.</summary>
    public static readonly float[] ExitAngles = { 90f, 30f, -25f, -90f, -150f, 160f };
    static Vector3 P(float r, float deg) { float a = Mathf.DegToRad(deg); return new Vector3(r * Mathf.Cos(a), 0, -r * Mathf.Sin(a)); }

    public override void _EnterTree() => Instance = this;
    public override void _ExitTree()
    {
        if (Instance == this) Instance = null;
        foreach (var e in Engaged) if (IsInstanceValid(e)) e.EngagedGuard = null;
    }

    public static bool Engages(EnemyAI e) => e?.Def != null && StealthTuning.GuardEngagers.Contains(e.Def.Id);

    public void Begin(PrologueDirector pd, IEnumerable<Vector3> guardPosts, IEnumerable<Vector3> crowdSpots)
    {
        _kid = pd.Child;
        var kid = _kid != null && IsInstanceValid(_kid) ? _kid.GlobalPosition : Vector3.Zero;
        int gi = 0;
        foreach (var e in pd.AllEnemies.Where(x => IsInstanceValid(x) && Engages(x)).ToList())
        {   // the guard appears beside its enemy (inside a Hulk's leash), on the side away from the kid
            var away = e.GlobalPosition - kid; away.Y = 0;
            away = away.LengthSquared() < 0.01f ? Vector3.Forward : away.Normalized();
            var g = AttackGuard.Make(this, e.GlobalPosition + away * (StealthTuning.GuardDuelGap + 0.3f), $"Guard{gi++}");
            g.Foe = e; Guards.Add(g);
            e.EngagedGuard = g; e.GuardBlows = 0; Engaged.Add(e);
        }
        var posts = guardPosts.ToList();
        for (int i = 0; i < StealthTuning.ExtraGuardDuels && i < posts.Count; i++)
        {
            var at = posts[i];
            bool guardWins = i % 2 == 0;
            var g = AttackGuard.Make(this, at, $"PostGuard{i}");
            var c = ScriptedCultist.Make(this, at + new Vector3(StealthTuning.GuardDuelGap, 0, 0), $"PostCultist{i}", guardWins ? StealthTuning.ScriptedCultistHp : 999f);
            g.Foe = c; Guards.Add(g); Duels.Add((g, c, guardWins));
            g.SwingT = 0f; c.SwingT = 0f;
        }
        var spots = crowdSpots.ToList();
        string[] looks = FestivalTuning.Looks.Keys.Where(k => k != "brin").ToArray();
        for (int i = 0; i < StealthTuning.CivilianCount; i++)
        {
            var at = spots.Count > 0 ? spots[i % spots.Count] + new Vector3(_rng.RandfRange(-1.5f, 1.5f), 0, _rng.RandfRange(-1.5f, 1.5f))
                                     : P(_rng.RandfRange(10f, 30f), _rng.RandfRange(-180f, 180f));
            var n = FestivalNpc.Make(this, looks[i % looks.Length], at);
            var exit = ExitAngles.Select(a => P(52f, a)).OrderBy(x => (x - at).LengthSquared()).First();
            float fallAt = i < StealthTuning.CivilianFallers ? _rng.RandfRange(1.2f, 5.5f) : -1f;
            Civilians.Add((n, exit, fallAt));
        }
        _farT = 0.4f;
        AudioHooks.Play("scream_far"); ScreamsFar++;
    }

    public void ScreamAt(Vector3 at) => Scream(at);
    void Scream(Vector3 at)
    {
        bool near = _kid != null && IsInstanceValid(_kid) && (at - _kid.GlobalPosition).Length() <= StealthTuning.ScreamNearRadius;
        if (near) { ScreamsNear++; AudioHooks.Play("scream_near", at); }
        else { ScreamsFar++; AudioHooks.Play("scream_far"); }
    }

    public override void _PhysicsProcess(double delta) => Tick((float)delta);

    public void Tick(float d)
    {
        T += d;
        // engaged enemies vs their guards: the enemy strikes every GuardBlowEvery, the guard answers half a beat later
        foreach (var g in Guards)
        {
            g.Tick(d);
            if (g.Fallen) continue;
            if (g.Foe is EnemyAI e)
            {
                if (!IsInstanceValid(e) || e.EngagedGuard != g) continue;
                if (!e.OnGuardDuty || e.GlobalPosition.DistanceTo(g.GlobalPosition) > StealthTuning.GuardDuelGap + 0.9f) continue;
                if (e.GuardSwingT <= 0f && (T % StealthTuning.GuardBlowEvery) < d)
                {
                    e.GuardSwingT = 0.45f; e.GuardBlows++;
                    g.TakeBlow(StealthTuning.GuardBlowDamage.TryGetValue(e.Def.Id, out var dmg) ? dmg : 1f);
                    AudioHooks.Play("guard_clash", g.GlobalPosition);
                    if (g.Fallen) Scream(g.GlobalPosition);
                }
                if (g.SwingT <= 0f && ((T + StealthTuning.GuardBlowEvery * 0.5f) % StealthTuning.GuardBlowEvery) < d) g.Swing();
            }
        }
        foreach (var (g, c, _) in Duels)
        {
            c.Tick(d, g.GlobalPosition);
            if (g.Fallen || c.Fallen) continue;
            if ((T % StealthTuning.GuardBlowEvery) < d) { c.SwingT = 0.4f; g.TakeBlow(1f); AudioHooks.Play("guard_clash", g.GlobalPosition); if (g.Fallen) Scream(g.GlobalPosition); }
            if (((T + StealthTuning.GuardBlowEvery * 0.5f) % StealthTuning.GuardBlowEvery) < d) { g.Swing(); c.TakeBlow(1f); }
        }
        for (int i = Civilians.Count - 1; i >= 0; i--)
        {
            var (n, exit, fallAt) = Civilians[i];
            if (!IsInstanceValid(n)) { Civilians.RemoveAt(i); continue; }
            n.Tick(d);
            if (n.Fallen) continue;
            if (fallAt >= 0f && T >= fallAt) { n.Fall(); CiviliansFallen++; Scream(n.GlobalPosition); continue; }
            if (n.RunTo(exit, StealthTuning.CivilianRunSpeed, d)) { Escaped++; Civilians.RemoveAt(i); n.QueueFree(); }
        }
        if (T < StealthTuning.ScreamFarFor)
        {
            _farT -= d;
            if (_farT <= 0f) { _farT = StealthTuning.ScreamFarEvery * _rng.RandfRange(0.7f, 1.3f); ScreamsFar++; AudioHooks.Play("scream_far"); }
        }
    }

    public int GuardsStanding => Guards.Count(g => !g.Fallen);
    public int GuardsDown => Guards.Count(g => g.Fallen);
    public int CiviliansRunning => Civilians.Count(c => IsInstanceValid(c.n) && !c.n.Fallen);
}
