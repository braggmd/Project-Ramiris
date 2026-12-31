using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Player;
using Remiris.Shared;

namespace Remiris.Story;

/// <summary>[DRAFT - Claude, combat 12/04] The whole final fight on the false moon, run as one node (celestial.json
/// tiers, the story thread's cel_* and gf_cel_* scripts, EndingRun's routes). The level calls <see cref="Begin"/> when an
/// act starts at a window-room place, <see cref="StepTaken"/> for each step of that act, and <see cref="Satisfied"/> when
/// the stair's seventh socket is lit; the fight reads the committed ending itself.
///   Tier 1 (all routes): the silent puppet plays the seven sins' games, one more per step. Each game has its way out,
///     and a cast of the sin's own virtue power answers it at once.
///   The act commits. Seal routes (good, temp, iron seal, redemption): it is sealed again still playing (gf_cel_puppet_still).
///     The Unmaking: it stops playing. Best (ascension, Saiya's, the Final King) and damnation: tier 2.
///   Tier 2 (celestial_sky): outside time in the stopped sky, until it pulls you both down.
///   Tier 3 (celestial_land): on the Endless Reach until both bars lock at 15%, the stalemate. Best: Ramiris steps in.
///     Damnation: the sacrifices tip it, no Ramiris. The Final King: the sin storm finds no sin to read.
/// Numbers PROTOTYPE.</summary>
public partial class CelestialFight : Node
{
    public enum Phase { None, Tier1, Tier2, Tier3, Done }
    public Phase Now { get; private set; } = Phase.None;
    /// <summary>How it ended: "sealed", "unmaking", "satisfied", "ramiris" or "sacrifices".</summary>
    public string Outcome { get; private set; } = "";
    public string Place { get; private set; } = "";
    public EnemyAI Body { get; private set; }
    public BossMoves Moves { get; private set; }
    public CelestialGames Games { get; private set; }
    public readonly List<string> Lines = new();
    PlayerController _p;
    Vector3 _centre;
    public Vector3 Centre => _centre;
    Remiris.Levels.BossArenaChemistry _arena;
    Remiris.Levels.FightBeats _beats;
    /// <summary>Tests: the committed ending (defaults to ws.ending).</summary>
    public System.Func<string> Ending = () => EndingPlaces.Chosen;
    /// <summary>Tests: what powers the player holds (defaults to the labyrinths).</summary>
    public System.Func<Polarity, bool> Holds = Labyrinths.Holds;

    /// <summary>The route the fight takes for an ending: "open" (not chosen yet), "seal", "best", "damnation" or "unmaking".</summary>
    public static string Route(string ending) => ending switch
    {
        "" or null => "open",
        "best" or "final_king" => "best",
        "damnation" => "damnation",
        "unmaking" => "unmaking",
        _ => "seal",
    };

    public static CelestialFight Begin(Node parent, Vector3 centre, PlayerController p, string place)
    {
        var f = new CelestialFight { Name = "CelestialFight", _p = p, _centre = centre, Place = place };
        parent.AddChild(f);
        f.Tier1();
        return f;
    }

    void Spawn(string id, string part)
    {
        if (Body != null && IsInstanceValid(Body)) Body.QueueFree();
        if (_arena != null && IsInstanceValid(_arena)) _arena.QueueFree();
        if (_beats != null && IsInstanceValid(_beats)) _beats.QueueFree();
        var errs = new List<string>();
        var d = BossData.Load(id, errs);
        Body = EnemyAI.Spawn(GetParent(), d.Body, _centre, 0f);
        Body.Health.MaxHealth = d.Health; Body.Health.Heal(d.Health);
        Moves = BossRunner.Attach(Body, d, _p, Holds).Moves;
        Moves.OnCelLine += Line;
        if (part.Length > 0) _arena = Moves.BuildArena(_centre, part);
        _beats = Remiris.Levels.FightBeats.Attach(this, Moves, () => _p);
    }

    void Tier1()
    {
        Now = Phase.Tier1;
        Spawn("celestial_puppet", "tier1");   // elements 12/04: the window room's tether lamps
        Games = new CelestialGames { Name = "Games", Puppet = Moves, Player = _p, Place = Place };
        AddChild(Games);
    }

    /// <summary>The level: one step of the act was taken (a socket lit, a token set, a district put out ...). One more game.</summary>
    public void StepTaken() { if (Now == Phase.Tier1) Games.AddGame(); }

    /// <summary>The stair: socket 7 lit and the player on the top step. It is satisfied, goes still and looks at you.</summary>
    public void Satisfied() { if (Now == Phase.Tier1) End("satisfied"); }   // the climb is still to come: once it commits, Step goes on to tier 2 (it stopped here for good, 12/31)

    public override void _Process(double delta) => Step();

    /// <summary>Reads the fight once (tests call it).</summary>
    public void Step()
    {
        if (Now == Phase.Tier1)
        {
            switch (Route(Ending()))
            {
                case "seal": Beat("gf_cel_puppet_still"); End("sealed"); break;
                case "unmaking": End("unmaking"); break;
                case "best" or "damnation": Tier2(); break;
            }
        }
        else if (Now == Phase.Done && Outcome == "satisfied" && Route(Ending()) == "best") Tier2();
        else if (Now == Phase.Tier3 && Moves != null && IsInstanceValid(Moves) && Moves.Withdrawn) Stalemate();
    }

    void Tier2()
    {
        Games?.QueueFree(); Games = null;
        Line("cel_notice"); Line("cel_tear");
        Now = Phase.Tier2;
        Spawn("celestial_sky", "tier2");
        Moves.SevenSeen = Remiris.Systems.Virtues.SevenSeen();
        Moves.OnPullDown += () => CallDeferred(MethodName.Tier3);
    }

    void Tier3()
    {
        if (Now != Phase.Tier2) return;
        Now = Phase.Tier3;
        Line("cel_crash");
        Spawn("celestial_land", "tier3");
        Moves.SevenSeen = Remiris.Systems.Virtues.SevenSeen();
    }

    void Stalemate()
    {
        Line("cel_stalemate");
        bool best = Route(Ending()) == "best";
        StoryFlags.Set(best ? "celestial.stalemate.ramiris" : "celestial.stalemate.sacrifices");
        End(best ? "ramiris" : "sacrifices");
    }

    void End(string how)
    {
        Outcome = how;
        Now = Phase.Done;
        Games?.Stop();
        if (Moves != null && IsInstanceValid(Moves)) Moves.Calm(9999f);
        StoryFlags.Set("celestial.fight." + how);
    }

    void Line(string id) { if (!Lines.Contains(id)) Lines.Add(id); _beats?.Beats?.Play(id); }
    void Beat(string id) { Lines.Add(id); _beats?.Beats?.Play(id); }

    /// <summary>Tests: start tier 2 or 3 directly.</summary>
    public void DebugTier(int t) { if (t == 2) Tier2(); else if (t == 3) { Now = Phase.Tier2; Tier3(); } }

    /// <summary>Tests and F2 (design audit 12/16, the campaign's finale): end the fight the way its route ends.</summary>
    public void DebugFinish()
    {
        if (Now == Phase.Done) return;
        switch (Route(Ending()))
        {
            case "best" or "damnation": Now = Phase.Tier3; Stalemate(); break;
            case "unmaking": End("unmaking"); break;
            default: Beat("gf_cel_puppet_still"); End("sealed"); break;
        }
    }
}

/// <summary>[DRAFT - Claude, combat 12/04] Tier 1's games (celestial.json tiers[0].games): the puppet plays one sin at a
/// time while the player works the act. A game runs, then the player is caught (thrown back, the step undone through
/// BossMoves.OnCaught) unless they took its way out, or cast the sin's virtue power during it, which answers it at once.
/// One game is added per step of the act; the fold (pride) only on the stair, and last. After 4 catches every gap widens
/// by 1 m and the sweep slows by a fifth (assist).</summary>
public partial class CelestialGames : Node
{
    public BossMoves Puppet;
    public PlayerController Player;
    public string Place = "";
    public readonly List<string> Open = new();
    public string Current { get; private set; } = "";
    public int Played { get; private set; }
    public int Answered { get; private set; }
    public int Escaped { get; private set; }
    public int CaughtBy { get; private set; }
    /// <summary>The level's lights: a lit socket's glow (the swallow can't drink you there). Defaults to burning ground or Dawnlight.</summary>
    public System.Func<Vector3, bool> LitAt;
    /// <summary>Where the lure's real voice and its false one come from (set as the game starts).</summary>
    public Vector3 LureReal { get; private set; }
    public Vector3 LureFalse { get; private set; }
    public Vector3 GapAt { get; private set; }
    public Vector3 LullAt { get; private set; }
    float _t, _len, _rest = Constants.CelGameRest, _speed = 1f;
    int _next;
    Polarity? _lastCast, _castThisGame, _mirrored;
    bool _stopped, _hooked;
    static readonly string[] Order = { "sweep", "mirror", "gather", "lull", "swallow", "lure", "fold" };

    /// <summary>One more game in the rotation (a step of the act).</summary>
    public void AddGame()
    {
        foreach (var g in Order)
        {
            if (Open.Contains(g)) continue;
            if (g == "fold" && (Place != "stair_of_seven" || Open.Count < Order.Length - 1)) return;
            Open.Add(g);
            return;
        }
    }

    public void Stop() { _stopped = true; Clean(); }

    public override void _PhysicsProcess(double delta) => Tick((float)delta);

    public void Tick(float d)
    {
        if (_stopped || Puppet == null || !IsInstanceValid(Puppet) || Player == null) return;
        Hook();
        if (Current.Length == 0)
        {
            if (Open.Count == 0) return;
            _rest -= d;
            if (_rest > 0f) return;
            Start(Open[_next++ % Open.Count]);
            return;
        }
        _t += d * _speed;
        Run(d);
        if (_t >= _len) Finish();
    }

    void Hook()
    {
        if (_hooked || Player.Caster == null) return;
        _hooked = true;
        Player.Caster.HearCasts(this, (pol, _, _, _, _) => { if (IsInstanceValid(this)) Cast(pol); });
    }

    /// <summary>A cast during a game: its sin's power answers it; the mirror is also beaten by any power but the one it copied.</summary>
    public void Cast(Polarity pol)
    {
        if (Current.Length > 0)
        {
            _castThisGame = pol;
            if (CelestialSins.ByGame(Current)?.Pol == pol) { Answered++; Puppet.SinsAnswered.Add(CelestialSins.ByGame(Current).Id); End(false); return; }
        }
        _lastCast = pol;
    }

    void Start(string g)
    {
        Current = g; _t = 0f; _castThisGame = null; _mirrored = _lastCast; Played++;
        _speed = Puppet.TakeGameSpeed() * (Puppet.Caught >= 4 && g == "sweep" ? 0.8f : 1f);
        _len = g switch { "sweep" => 2.5f, "lull" => 4f, "gather" => 4f, "fold" => 3f, _ => 3f };
        Puppet.Used[g] = Puppet.Used.TryGetValue(g, out var n) ? n + 1 : 1;   // FightBeats plays gf_cel_game_<id> on its first
        var me = Puppet.Body.GlobalPosition; var at = Player.GlobalPosition;
        var side = (at - me) with { Y = 0f }; side = side.LengthSquared() > 0.01f ? side.Normalized() : Vector3.Forward;
        var across = new Vector3(-side.Z, 0f, side.X);
        switch (g)
        {
            case "sweep": GapAt = at + across * (Played % 2 == 0 ? 4f : -4f); break;   // the dark line on the floor 2 s ahead
            case "lull": LullAt = at; break;
            case "lure":
                LureReal = at + across * 8f; LureFalse = at - across * 8f;
                Player.Post("A voice you know calls from two places at once.");
                Remiris.Audio.AudioHooks.Play("cel_voice_real", LureReal);
                Remiris.Audio.AudioHooks.Play("cel_voice_false", LureFalse);
                break;
        }
        ShowGame(g, me, at, side);
    }

    // ---- playtest r5: each game shows on the floor (it showed nothing before)
    readonly List<Node3D> _marks = new();
    public int MarksShown => _marks.Count(m => IsInstanceValid(m) && m.Visible);
    Node3D _sweepBand; Vector3 _sweepFrom, _sweepTo;
    Node3D Mark(string name, Mesh mesh, Color c, Vector3 at, float emit = 1.2f)
    {
        var m = new MeshInstance3D { Name = name, Mesh = mesh, MaterialOverride = new StandardMaterial3D { AlbedoColor = c, EmissionEnabled = true, Emission = c,
            EmissionEnergyMultiplier = emit, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded } };
        (GetTree().CurrentScene ?? GetParent()).AddChild(m);
        m.GlobalPosition = at;
        _marks.Add(m);
        return m;
    }
    Mesh Disc(float r) => new CylinderMesh { TopRadius = r, BottomRadius = r, Height = 0.04f };
    void ShowGame(string g, Vector3 me, Vector3 at, Vector3 side)
    {
        ClearMarks();
        float y = at.Y + 0.03f;
        var gold = new Color(1f, 0.85f, 0.45f, 0.55f);
        switch (g)
        {
            case "sweep":
                Mark("SweepGap", Disc(Gap), gold, GapAt with { Y = y });
                _sweepFrom = me with { Y = y }; _sweepTo = (at + side * 6f) with { Y = y };
                _sweepBand = Mark("SweepLine", new BoxMesh { Size = new Vector3(30f, 0.05f, 0.8f) }, new Color(0.08f, 0.03f, 0.1f, 0.85f), _sweepFrom, 0.2f);
                _sweepBand.LookAt(_sweepBand.GlobalPosition + side, Vector3.Up);
                break;
            case "lull": Mark("LullField", Disc(Constants.CelLullRadius), new Color(0.6f, 0.75f, 1f, 0.28f), LullAt with { Y = y }, 0.6f); break;
            case "gather": Mark("GatherRing", new TorusMesh { InnerRadius = 2.8f, OuterRadius = 3.2f }, new Color(0.9f, 0.75f, 0.2f, 0.6f), me with { Y = y }); break;
            case "lure":
                Mark("LureVoice", new SphereMesh { Radius = 0.3f, Height = 0.6f }, new Color(1f, 0.95f, 0.8f, 0.9f), LureReal + Vector3.Up * 1.6f, 2f);
                Mark("LureVoice", new SphereMesh { Radius = 0.3f, Height = 0.6f }, new Color(1f, 0.95f, 0.8f, 0.9f), LureFalse + Vector3.Up * 1.6f, 2f);   // two alike: listen
                break;
            case "mirror":
                if (_mirrored is Polarity mp) Mark("MirrorNot", new TorusMesh { InnerRadius = 0.9f, OuterRadius = 1.1f }, PolarityVisuals.Color(mp) with { A = 0.7f }, at with { Y = y });
                break;
        }
    }
    void ClearMarks() { foreach (var m in _marks) if (IsInstanceValid(m)) m.QueueFree(); _marks.Clear(); _sweepBand = null; }

    float Gap => Constants.CelSweepGap + (Puppet.Caught >= 4 ? 1f : 0f);

    void Run(float d)
    {
        var me = Puppet.Body.GlobalPosition; var at = Player.GlobalPosition;
        if (_sweepBand != null && IsInstanceValid(_sweepBand) && _len > 0f) _sweepBand.GlobalPosition = _sweepFrom.Lerp(_sweepTo, Mathf.Clamp(_t / _len, 0f, 1f));
        switch (Current)
        {
            case "lull":   // half speed inside the 6 m circle: dash out
                Player.HoldSpeedMult = Flat(at - LullAt) <= Constants.CelLullRadius ? 0.5f : 1f;
                break;
            case "gather":   // it pulls you (and what you hold) toward itself
                var to = (me - at) with { Y = 0f };
                if (to.Length() > 2f) Player.GlobalPosition += to.Normalized() * Constants.CelGatherPull * d;
                break;
        }
    }

    static float Flat(Vector3 v) => new Vector2(v.X, v.Z).Length();

    void Finish()
    {
        var me = Puppet.Body.GlobalPosition; var at = Player.GlobalPosition;
        bool safe = Player.Invulnerable || Current switch
        {
            "sweep" => Flat(at - GapAt) <= Gap,
            "mirror" => _castThisGame != null && _castThisGame != _mirrored,   // answer with a different power
            "gather" => Flat(at - me) > 3f,
            "lull" => Flat(at - LullAt) > Constants.CelLullRadius,
            "swallow" => Lit(at),
            "lure" => Flat(at - LureReal) < Flat(at - LureFalse),
            "fold" => false,
            _ => true,
        };
        if (Current == "fold" && !safe)
        {   // two places swap sides of the room: the player is thrown to the far side, nothing undone
            var rel = (at - me) with { Y = 0f };
            Player.GlobalPosition = me - rel + Vector3.Up * 0.05f;
            End(false);
            return;
        }
        End(!safe);
    }

    bool Lit(Vector3 at)
    {
        if (LitAt != null) return LitAt(at);
        return Remiris.World.ElementWorld.Grid.All.Any(c => c.Burning && c.Center.DistanceTo(at) <= 3f);
    }

    void End(bool caught)
    {
        if (caught) { CaughtBy++; Puppet.CelCatch(); }
        else Escaped++;
        Clean();
        ClearMarks();
        Current = "";
        _rest = Constants.CelGameRest;
    }

    void Clean() { if (Player != null && IsInstanceValid(Player) && Player.HoldSpeedMult == 0.5f) Player.HoldSpeedMult = 1f; }

    /// <summary>Tests: start a game now and run it to its end in one go.</summary>
    public void DebugStart(string g) => Start(g);
    public void DebugFinish() { Run(0f); Finish(); }
}
