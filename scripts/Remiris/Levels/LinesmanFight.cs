using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.AI;
using Remiris.Shared;
using Remiris.Story;
using Remiris.World;

namespace Remiris.Levels;

/// <summary>The Linesman, live in Stormheart's switch yard (Keeper Fight Looks twist, story vault edc908b). [DRAFT - Claude]
/// - Every live post feeds his ward (KeeperArena.HealingSwitches x HealPerPost a second while the ward is up).
/// - He mends lines the player cuts: every MendEvery seconds he walks the line to a dark post; the mend takes MendSeconds
///   (switch_flip's wind-up) and any hit on that post first stops it.
/// - Two shallow water channels cross the yard (ElementWorld water). His line whip runs through wet ground: standing in
///   an unfrozen channel, it reaches WetReach further. Frozen channels (Hoarfrost) stop it.
/// - All six posts dark at once: his ward drops and he stands stunned; closing the posts 1 to 6 in order in that stun
///   is the finisher (KeeperArena.PlayerClose). He does not mend while the finisher is open.
/// Room beats sv_keeper_* play once each. Numbers are PROTOTYPE [GUESS]. Combat logic itself (moves, ward, parry) is the
/// combat thread's; this only reads BossMoves and feeds or breaks the ward.</summary>
public partial class LinesmanFight : Node
{
    public static float HealPerPost = 0.012f, MendEvery = 6f, MendSeconds = 1f, WetReach = 4f, DarkStun = 6f;
    public KeeperArena Arena;
    public BossRunner Runner;
    public LevelBeats Beats;
    public readonly List<Rect2> Channels = new();
    public float ChannelTop;
    public int Mends { get; private set; }
    public int WetHits { get; private set; }
    public float Fed { get; private set; }
    public bool FinisherOpen { get; private set; }
    public int MendingPost => Arena?.Mending ?? -1;
    float _mendCool = 3f, _mendT;
    bool _whipWasActive;

    public static LinesmanFight Attach(KeeperArena arena, BossRunner runner)
    {
        var f = new LinesmanFight { Name = "LinesmanFight", Arena = arena, Runner = runner };
        arena.AddChild(f);
        f.Beats = new LevelBeats { Name = "LinesmanBeats", Player = () => arena.Level?.Player };
        f.AddChild(f.Beats);
        f.PaintChannels();
        if (runner?.Moves != null)
        {   // v9 combat round 3: arc jump and ring surge read the posts; switch flip starts a mend
            runner.Moves.Posts = () => Enumerable.Range(0, arena.Switches.Count).Select(i => (arena.SwitchAt(i), arena.Switches[i] == KeeperArena.Hold.Boss)).ToList();
            runner.Moves.MendHook = f.MendNow;
        }
        return f;
    }

    void PaintChannels()
    {
        var c = Arena.Centre;
        ChannelTop = c.Y + 0.02f;
        foreach (float x in new[] { -7f, 7f })
        {
            var at = c + Arena.Level.GlobalBasis * new Vector3(x, 0f, 0f);
            var r = new Rect2(at.X - 1.5f, at.Z - 13f, 3f, 26f);
            Channels.Add(r);
            ElementWorld.Grid.PaintRegion(r, ChannelTop, Surface.Water);
            var m = new MeshInstance3D { Name = "Channel", Mesh = new BoxMesh { Size = new Vector3(3f, 0.04f, 26f) }, MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.29f, 0.54f, 0.59f, 0.55f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha } };
            Arena.AddChild(m);
            m.GlobalPosition = at + Vector3.Up * 0.02f;
            m.GlobalRotation = Arena.Level.GlobalRotation;
        }
    }

    public bool InChannel(Vector3 p) => Channels.Any(r => r.HasPoint(new Vector2(p.X, p.Z)));
    /// <summary>True while the cell under a point is water (not ice): it carries his strikes.</summary>
    public bool Carries(Vector3 p) => InChannel(p) && ElementWorld.CellAt(p with { Y = ChannelTop }) is var c && (c == null || c.Now == Surface.Water);
    public bool AnyFrozen => Channels.Any(r => ElementWorld.Grid.In(new Vector3(r.GetCenter().X, ChannelTop, r.GetCenter().Y), 13f).Any(c => c.Now == Surface.Ice));

    EnemyAI Body => Runner?.Body;
    bool Alive => Body != null && IsInstanceValid(Body) && Body.Health != null && !Body.Health.IsDead;

    public override void _PhysicsProcess(double delta) => Step((float)delta);

    /// <summary>Playtest r4: the ring surge's crimson tell along every live rail while it winds up (unblockable).</summary>
    static Color PerilCrimson => Remiris.Core.CombatAssists.Perilous;   // 12/04: follows the tell colour set
    readonly List<MeshInstance3D> _railTell = new();
    StandardMaterial3D _railMat;
    public int RailTellsShown => _railTell.Count(m => IsInstanceValid(m) && m.Visible);
    void RailTell()
    {
        var mv = Runner?.Moves;
        bool on = mv != null && mv.Now is BossMoves.Step.Windup or BossMoves.Step.Active && mv.Current?.Kind == "surge";
        if (!on) { foreach (var m in _railTell) if (IsInstanceValid(m)) m.QueueFree(); _railTell.Clear(); return; }
        if (_railTell.Count == 0)
        {
            Remiris.Story.EndgameLines.Keeper("volt", "ring_surge", Runner?.Body);
            _railMat ??= new StandardMaterial3D { AlbedoColor = PerilCrimson, EmissionEnabled = true, Emission = PerilCrimson, EmissionEnergyMultiplier = 1.6f,
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
            var posts = mv.Posts?.Invoke() ?? new List<(Vector3 at, bool live)>();
            for (int i = 0; i < posts.Count; i++)
            {
                var a = posts[i]; var b = posts[(i + 1) % posts.Count];
                if (!a.live || !b.live) continue;
                var pa = a.at with { Y = Arena.Centre.Y + 0.06f }; var pb = b.at with { Y = Arena.Centre.Y + 0.06f };
                float len = pa.DistanceTo(pb);
                if (len < 0.1f) continue;
                var m = new MeshInstance3D { Name = "SurgeRail", Mesh = new BoxMesh { Size = new Vector3(Constants.LinesmanRailWidth * 2f, 0.03f, len) }, MaterialOverride = _railMat };
                Arena.AddChild(m);
                m.GlobalPosition = (pa + pb) * 0.5f;
                m.LookAt(pb, Vector3.Up);
                _railTell.Add(m);
            }
        }
        float k = mv.Now == BossMoves.Step.Windup ? 0.45f + 0.35f * Mathf.Abs(Mathf.Sin(Time.GetTicksMsec() / 120f)) : 0.9f;
        _railMat.AlbedoColor = new Color(PerilCrimson, k); _railMat.Emission = PerilCrimson;
    }

    public void Step(float d)
    {
        RailTell();
        if (Arena == null || !Alive) return;
        Body.BlowScale = Constants.LinesmanBlow - Constants.LinesmanBlowPerPost * Arena.Taken.Count;
        if (Runner.Moves != null) Runner.Moves.Blow = Body.BlowScale;   // every post the player has taken for good is a line his whip can't draw on
        var ward = Runner.Ward;
        // live posts feed his ward
        int live = Arena.HealingSwitches;
        if (ward != null && ward.Up && live > 0 && ward.Integrity < 1f)
        {
            float add = live * HealPerPost * d;
            ward.Feed(add); Fed += add;
            if (Fed > 0.02f) Beats.Play("sv_keeper_feed");
        }
        // all six dark at once: the ward is open for the finisher
        if (live == 0 && !FinisherOpen)
        {
            FinisherOpen = true;
            if (ward != null && ward.Up) ward.Break("all lines dark", Polarity.Electrostatic);
            StatusHost.FindOn(Body)?.SetTimed(StatusIds.Stunned, 1, DarkStun);
            Arena.OpenFinisher();
            Beats.Play("sv_keeper_dark");
            Remiris.Story.EndgameLines.Keeper("volt", "all_cut", Body);
            StoryFlags.Set("achievement.linesman");
        }
        else if (live > 0 && FinisherOpen) { FinisherOpen = false; Arena.Stunned = false; }
        // the stun ran out before the ring was closed in order: the player's posts drop and he takes one back at once
        if (FinisherOpen && !IsStunned() && Arena.InOrder < Arena.Switches.Count)
        {
            Arena.Stunned = false;
            Arena.DropPlayerPosts();
            int k = NearestDark();
            if (k >= 0) Arena.BossClose(k);
            FinisherOpen = false;
        }
        // mending
        if (Arena.Mending >= 0)
        {
            _mendT -= d;
            if (_mendT <= 0f)
            {
                int i = Arena.Mending;
                bool otherLive = Arena.HealingSwitches > 0;
                Arena.BossClose(i);
                Mends++;
                Beats.Play("sv_keeper_mend");
                Remiris.Story.EndgameLines.Keeper("volt", "mend", Body);
                if (otherLive && Mends > 1) Beats.Play("sv_keeper_half");
                if (Mends == 1 && (StoryFlags.Has("comp.saiya.state=party") || StoryFlags.Has("companion.saiya.recruited"))) Beats.Play("sv_keeper_saiya", "Saiya");
                _mendCool = MendEvery;
            }
        }
        else if (!FinisherOpen)
        {
            _mendCool -= d;
            if (_mendCool <= 0f && !IsStunned())
            {
                int dark = NearestDark();
                if (dark >= 0) { Arena.StartMend(dark); _mendT = MendSeconds; }
                else _mendCool = 1f;
            }
        }
        // the line whip through wet ground
        var mv = Runner.Moves;
        bool active = mv != null && mv.Current?.Id == "line_whip" && mv.Now == BossMoves.Step.Active;
        if (active && !_whipWasActive) WhipLanded(mv.Current);
        _whipWasActive = active;
        if (AnyFrozen) Beats.Play("sv_keeper_frozen");
    }

    /// <summary>His switch flip: start mending the nearest dark post now, unless a mend or the finisher is already on.</summary>
    public void MendNow()
    {
        if (Arena == null || Arena.Mending >= 0 || FinisherOpen || IsStunned()) return;
        int dark = NearestDark();
        if (dark >= 0) { Arena.StartMend(dark); _mendT = MendSeconds; }
    }

    bool IsStunned() => StatusHost.FindOn(Body)?.Has(StatusIds.Stunned) ?? false;

    int NearestDark()
    {
        int best = -1; float bd = float.MaxValue;
        for (int i = 0; i < Arena.Switches.Count; i++)
        {
            if (Arena.Switches[i] == KeeperArena.Hold.Boss || Arena.Taken.Contains(i)) continue;
            float dd = Arena.SwitchAt(i).DistanceTo(Body.GlobalPosition);
            if (dd < bd) { bd = dd; best = i; }
        }
        return best;
    }

    /// <summary>A line whip went active: the channels carry it. The player standing in unfrozen water past his normal reach
    /// (and inside reach + WetReach) is hit anyway.</summary>
    public bool WhipLanded(BossData.Move m)
    {
        foreach (var r in Channels)
        {
            var c = r.GetCenter();
            ElementWorld.ApplyElementAt(new Vector3(c.X, ChannelTop, c.Y), Polarity.Electrostatic, 1f, 2f, Body);
        }
        var p1 = Arena.Level?.Player ?? GetTree()?.GetFirstNodeInGroup("player") as Remiris.Player.PlayerController;
        if (m == null) return false;
        // v9 co-op: the channels carry the whip to everyone standing in the wet, both players
        bool any = false;
        foreach (var p in Remiris.Coop.CoopWorld.Seats(GetTree(), p1))
        {
            if (p == null || !IsInstanceValid(p)) continue;
            float dist = p.GlobalPosition.DistanceTo(Body.GlobalPosition);
            float reach = Mathf.Max(m.Range, Constants.BossMoveMinRange);
            if (dist <= reach || dist > reach + WetReach || !Carries(p.GlobalPosition)) continue;
            float dmg = m.Damage * Body.BlowScale * Remiris.Systems.DifficultyRows.FoeDamageMult(!p.ChildMode);
            var to = p.GlobalPosition - Body.GlobalPosition; to.Y = 0f;
            p.TakeHit(dmg, (to.LengthSquared() > 0.01f ? to.Normalized() : Vector3.Forward) * 2f, Body);
            WetHits++;
            any = true;
        }
        if (any) { Beats.Play("sv_keeper_wet"); Remiris.Story.EndgameLines.Keeper("volt", "wet_channel", Body); }
        return any;
    }
}
