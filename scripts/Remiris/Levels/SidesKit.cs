using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Levels;

/// <summary>v9.0 M5: a labyrinth's two sides from its file's "sides" block: the King's Trial (a virtue) and the
/// Awakening step (the anti-virtue). Each opens from a stone: the Trial's at the labyrinth's gate, the Awakening's in the
/// Keeper arena. Opens on the Keeper flag, or from the first visit on a run that carried the power (carried.&lt;power&gt;,
/// set by the NG+ rebirth). The Trial beasts are the game thread's to spawn at BeastSpot; it calls BeastDown when one
/// falls. Words are [DRAFT]; Luna owns them.</summary>
public abstract partial class SidesKit : SiteKit
{
    public abstract string Power { get; }
    public bool TrialOpen => StoryFlags.Has($"labyrinth.{Power}.keeper") || StoryFlags.Has($"carried.{Power}");
    public bool StepOpen => TrialOpen;
    public bool TrialRunning { get; protected set; }
    public bool BeastIsDown { get; protected set; }
    public float TrialTime { get; protected set; }
    public Vector3 BeastSpot { get; protected set; }
    /// <summary>The Trial's beast spawner (Blockout attaches it with the sides).</summary>
    public TrialBeasts Beasts { get; set; }
    /// <summary>"lantern", "iron" or "plain": how the Trial was passed (WorldState trial.&lt;power&gt;.finish).</summary>
    public string Finish { get; protected set; } = "";
    public event Action TrialStarted, TrialPassed, StepPassed;
    public Vector3 TrialStone { get; protected set; }
    public Vector3 StepStone { get; protected set; }

    public static readonly Dictionary<string, Func<Blockout, SidesKit>> For = new()
    {
        ["draw"] = b => Attach<DrawSides>(b),
        ["dawnlight"] = b => Attach<DawnSides>(b),
        ["pyre"] = b => Attach<FiveSides>(b),
        ["hoarfrost"] = b => Attach<FiveSides>(b),
        ["volt"] = b => Attach<FiveSides>(b),
        ["aqua"] = b => Attach<FiveSides>(b),
        ["thrum"] = b => Attach<FiveSides>(b),
    };

    public virtual void BeastDown() { BeastIsDown = true; CheckTrial(); }
    protected abstract void CheckTrial();
    protected abstract void OnTrialStart();

    /// <summary>Use at the Trial stone (tests call it).</summary>
    public bool StartTrial()
    {
        if (!TrialOpen || TrialRunning || StoryFlags.Has($"labyrinth.{Power}.trial")) return false;
        TrialRunning = true; TrialTime = 0f; BeastIsDown = false;
        OnTrialStart();
        TrialStarted?.Invoke();
        return true;
    }

    protected void PassTrial(string finish, string grammar, string line)
    {
        TrialRunning = false;
        Finish = finish;
        StoryFlags.Set($"labyrinth.{Power}.trial");
        StoryFlags.Set(grammar);
        WorldState.Set($"trial.{Power}.finish", finish);
        Level.SetState($"{Power}_trial.passed");
        Say(line);
        TrialPassed?.Invoke();
    }

    protected void PassStep(string line)
    {
        StoryFlags.Set($"labyrinth.{Power}.own_step");
        Level.SetState($"{Power}_step.passed");
        Say(line);
        StepPassed?.Invoke();
    }

    protected void Put(Vector3 world)
    {
        if (Feet != null) Feet = world;
        else if (P != null && IsInstanceValid(P)) { P.Velocity = Vector3.Zero; P.TeleportTo(world, P.GlobalRotation.Y); }
    }

    protected void TickStones()
    {
        if (!UsePressed) return;
        if (Near(TrialStone, 2f)) StartTrial();
        else if (Near(StepStone, 2f) && StepOpen) EnterStep();
    }

    public abstract void EnterStep();
}

// ============================================================================ Draw
/// <summary>Draw's sides (draw_blockout.json).
///   Trial, Humility: the Walk again (r2 to r6) with no light. Follow the Listener by sound. Lantern finish: never leave her
///   footfalls (more than FootfallReach away for longer than FootfallGrace). Iron finish: alone with Thrum, under 8 minutes.
///   The strung Warden-king waits in r6 (BeastSpot). Pass: reach r6's exit with it down.
///   Awakening, Pride: the Throne Well (12 m across, 60 deep) below the listening chamber. One Draw pull (a cast that is not
///   held) takes the player up to the empty throne; sitting plays the First King's failure and drops them back to the
///   floor. The step: hold Draw on the throne for 6 s while it resists, until it falls and breaks into a stair out.</summary>
public partial class DrawSides : SidesKit
{
    public override string Power => "draw";
    public bool Dark { get; private set; }
    public bool Alone { get; set; }
    public bool LeftHer { get; private set; }
    float _away;
    // the well
    public Vector3 WellFloor { get; private set; }
    public Vector3 ThroneAt { get; private set; }
    public int Sat { get; private set; }
    public float Resisted { get; private set; }
    public bool ThroneDown { get; private set; }
    float _pullFor, _since = 99f;
    readonly List<CsgBox3D> _rubble = new();
    CsgBox3D _throne;
    public CsgBox3D ThroneBox => _throne;
    /// <summary>The broken throne's stair has just been laid (the place dresses it).</summary>
    public System.Action<IReadOnlyList<CsgBox3D>> RubbleLaid;

    DrawKit Walk => Level.Kit as DrawKit;

    protected override void Build()
    {
        TrialStone = Level.World(Level.Data.Rooms[0], new Vector3(-2f, 0, 3f));
        Block("TrialStone", TrialStone, new Vector3(0.8f, 1f, 0.8f), Mat("#C8B88A", 0.3f), false);
        if (Room("draw_r6") is { } r6) BeastSpot = At("draw_r6", new Vector3(0, 0, r6.L * 0.5f));
        if (Level.Data.Keeper is not { } k) return;
        var kc = Level.World(k, new Vector3(0, 0, k.Radius));
        StepStone = Level.World(k, new Vector3(k.Radius * 0.6f, 0, k.Radius * 0.4f));
        Block("WellStone", StepStone, new Vector3(0.8f, 1f, 0.8f), Mat("#8A7AB0", 0.3f), false);
        // the well: a pocket beside the chamber, its floor 64 m down, its throne at the top
        WellFloor = kc + Level.GlobalBasis * new Vector3(LevelTuning.WellOffset, -LevelTuning.WellDepth - 4f, 0);
        float rad = LevelTuning.WellRadius;
        Block("WellFloor", WellFloor - Vector3.Up * 0.5f, new Vector3(rad * 2f + 1f, 0.5f, rad * 2f + 1f), Dead);
        for (int i = 0; i < 4; i++)
        {
            var dir = Level.GlobalBasis * new Vector3(Mathf.Sin(i * Mathf.Pi / 2f), 0, Mathf.Cos(i * Mathf.Pi / 2f));
            Block($"WellWall_{i}", WellFloor + dir * (rad + 0.25f) - Vector3.Up * 0.5f, new Vector3(i % 2 == 0 ? rad * 2f + 1f : 0.5f, LevelTuning.WellDepth + 3f, i % 2 == 0 ? 0.5f : rad * 2f + 1f), Dead);
        }
        ThroneAt = WellFloor + Vector3.Up * LevelTuning.WellDepth;
        Block("ThroneLedge", ThroneAt - Vector3.Up * 0.5f + Level.GlobalBasis.Z * (rad - 1.5f), new Vector3(3f, 0.5f, 3f), Dead);
        _throne = Block("Throne", ThroneAt + Level.GlobalBasis.Z * (rad - 1.5f), new Vector3(1.6f, 2.2f, 1.2f), Mat("#B89A5A", 0.2f));
        Add("p_throne", "throne", ThroneAt + Level.GlobalBasis.Z * (rad - 1.5f), 4f, (pol, _) => { if (pol == Polarity.Gravitational) { _since = 0f; } }).Held = true;
    }

    public override void EnterStep() { if (StepOpen && !StoryFlags.Has("labyrinth.draw.own_step")) Put(WellFloor + Vector3.Up * 0.1f); }

    protected override void OnTrialStart()
    {
        Dark = true; LeftHer = false; _away = 0f;
        Alone = Walk == null || !Walk.HasGuide;
        Put(Level.Entry("draw_r2"));
        Say(Alone ? "No light at all. Thrum is the only way to see." : "No light at all. Listen for her footfalls, and don't leave them.");
    }

    protected override void CheckTrial()
    {
        if (!TrialRunning || !BeastIsDown) return;
        var r6 = Room("draw_r6");
        if (r6 == null || (Level.ToLocal(PlayerAt) - r6.At).Z < r6.L - 3f) return;
        string finish = Alone ? (TrialTime <= LevelTuning.DrawIronSeconds ? "iron" : "plain") : LeftHer ? "plain" : "lantern";
        Dark = false;
        PassTrial(finish, "campaign.grammar.6", "kt_draw_passed: the Listener stops, and you stop with her. You were humble enough to follow.");
    }

    /// <summary>The Throne Well: a Draw pull that is not held lifts the player to the throne and sits them; a held pull
    /// brings the throne down.</summary>
    void TickWell(float d)
    {
        if (ThroneDown || _throne == null) return;
        _since += d;
        if (_since <= LevelTuning.HoldWindow) { _pullFor += d; Resisted = _pullFor; }
        else if (_pullFor > 0f)
        {
            if (_pullFor < LevelTuning.ThroneTapSeconds) SitOnThrone();
            else if (_pullFor < LevelTuning.ThroneHoldSeconds) Say("It resists, and you let go. The throne stays up.");
            _pullFor = 0f; Resisted = 0f;
        }
        if (_pullFor >= LevelTuning.ThroneHoldSeconds) BringDown();
    }

    void SitOnThrone()
    {
        Sat++;
        Put(ThroneAt + Level.GlobalBasis.Z * (LevelTuning.WellRadius - 1.5f) + Vector3.Up * 1.2f);
        Say("You sit. The First King's Echo writes alone: \"I am the last King anyone will need.\" The well takes you back down.");
        Put(WellFloor + Vector3.Up * 0.1f);
    }

    void BringDown()
    {
        ThroneDown = true;
        _throne.QueueFree(); _throne = null;
        Pieces.RemoveAll(p => p.Id == "p_throne");
        // the rubble stair: from the well floor round the wall to the top
        int steps = Mathf.CeilToInt(LevelTuning.WellDepth / LevelTuning.WeightStep);
        for (int i = 0; i < steps; i++)
        {
            float a = i * 0.35f;
            var at = WellFloor + Level.GlobalBasis * new Vector3(Mathf.Sin(a) * (LevelTuning.WellRadius - 1.5f), (i + 1) * LevelTuning.WeightStep - 0.5f, Mathf.Cos(a) * (LevelTuning.WellRadius - 1.5f));
            _rubble.Add(Block($"Rubble_{i}", at, new Vector3(2f, 0.5f, 2f), Mat("#7A6A58")));
        }
        RubbleLaid?.Invoke(_rubble);
        PassStep("The throne falls into the well and breaks into a stair. The Last Listener: \"He tried for seven hundred years to do that. Thank you.\"");
    }
    public int RubbleSteps => _rubble.Count;

    protected override void Tick(float d)
    {
        TickStones();
        TickWell(d);
        if (!TrialRunning) return;
        TrialTime += d;
        if (!Alone && Walk?.Listener is { } her)
        {
            bool far = (her.GlobalPosition with { Y = 0 }).DistanceTo(PlayerAt with { Y = 0 }) > LevelTuning.FootfallReach;
            _away = far ? _away + d : 0f;
            if (_away > LevelTuning.FootfallGrace && !LeftHer) { LeftHer = true; Say("Her footfalls are gone. Find them again."); }
        }
        CheckTrial();
    }
}

// ============================================================================ Dawnlight
/// <summary>Dawnlight's sides (dawnlight_blockout.json).
///   Trial, Patience: the Waste at night. Seven sockets, one per power, at their sites; each answers its own power
///   (Dawnlight: hold a pool of light 3 s until the door reads it; a Shadow wielder fills it with held darkness through the
///   same slot). Outside light the player made (pools, lit sockets) the dark pushes them back to the last lit socket.
///   Lantern finish: never stand in the dark longer than DarkGrace. Iron finish: all seven under 20 minutes. The King's
///   Shadow returns (BeastSpot, the tomb hall) and can only be fought inside light the player made (DawnKit.InLight).
///   Awakening, Wrath: the Unanswered Hall behind the tomb. The King's Shadow strikes the sleeping Echo again and again.
///   Striking it first fails (it laughs and the hall resets). Stand between them and only parry for a full 60 s cycle until
///   the light comes round; then it can be struck, and it goes.</summary>
public partial class DawnSides : SidesKit
{
    public override string Power => "dawnlight";
    public static readonly (string power, Polarity pol, string site)[] Sockets =
    {
        ("pyre", Polarity.Thermal, "dawn_r1"), ("hoarfrost", Polarity.Kinetic, "dawn_r2"), ("volt", Polarity.Electrostatic, "dawn_r4"),
        ("aqua", Polarity.Aqua, "dawn_r4"), ("thrum", Polarity.Resonant, "dawn_r5"), ("draw", Polarity.Gravitational, "dawn_r5"),
        ("dawnlight", Polarity.Luminous, "dawn_r6"),
    };
    public readonly HashSet<string> Lit = new();
    public Vector3 LastLit { get; private set; }
    public float DarkTime { get; private set; }
    public bool Night => TrialRunning;
    readonly Dictionary<string, Vector3> _socketAt = new();
    float _held, _heldSince = 99f;
    // the hall
    public Vector3 EchoAt { get; private set; }
    public Vector3 ShadowAt { get; private set; }
    public float Guarded { get; private set; }
    public bool ShadowOpen { get; private set; }
    public int Resets { get; private set; }
    public int EchoStruck { get; private set; }
    float _strike;

    DawnKit Waste => Level.Kit as DawnKit;

    protected override void Build()
    {
        TrialStone = Level.World(Level.Data.Rooms[0], new Vector3(3f, 0, 0));
        Block("TrialStone", TrialStone, new Vector3(0.8f, 1f, 0.8f), Mat("#C8B88A", 0.3f), false);
        for (int i = 0; i < Sockets.Length; i++)
        {
            var (power, pol, site) = Sockets[i];
            if (Room(site) is not { } r) continue;
            float a = Mathf.Tau * (i + 0.5f) / Sockets.Length;
            var at = At(site, new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * r.Radius * 0.4f);
            _socketAt[power] = at;
            Block($"Socket_{power}", at, new Vector3(1f, 0.6f, 1f), Dead, false);
            string id = power;
            Add($"socket_{power}", "socket", at, 2.5f, (p, _) => { if (p == pol) Answer(id); }).Held = power == "dawnlight";
        }
        // at night a Dawnlight cast anywhere on the Waste makes a pool (the only light there is)
        foreach (var r in Level.Data.Rooms.Where(r => r.Open))
            Add("night_" + r.Id, "night_light", Level.World(r, Vector3.Zero), r.Radius + 2f, (p, at) => { if (Night && p == Polarity.Luminous) Waste?.MakePool(at); });
        if (Level.Data.Keeper is not { } k) return;
        BeastSpot = Level.World(k, Vector3.Zero);
        // the Unanswered Hall, behind the tomb
        var hall = Level.World(k, new Vector3(0, 0, k.Radius + LevelTuning.HallOffset));
        StepStone = Level.World(k, new Vector3(0, 0, k.Radius - 2f));
        Block("HallStone", StepStone, new Vector3(0.8f, 1f, 0.8f), Mat("#FFE08A", 0.4f), false);
        Block("HallFloor", hall - Vector3.Up * 0.5f, new Vector3(16f, 0.5f, 26f), Dead);
        EchoAt = hall + Level.GlobalBasis.Z * -3f;
        ShadowAt = hall + Level.GlobalBasis.Z * 3f;
        Block("SleepingEcho", EchoAt, new Vector3(1.8f, 0.5f, 0.8f), Glow, false);
        Block("KingsShadow", ShadowAt, new Vector3(0.7f, 1.9f, 0.6f), Sludge, false);
    }

    public override void EnterStep() { if (StepOpen && !StoryFlags.Has("labyrinth.dawnlight.own_step")) Put(EchoAt + Level.GlobalBasis.Z * -3f); }

    protected override void OnTrialStart()
    {
        Lit.Clear(); DarkTime = 0f;
        LastLit = Level.Entry(Level.Data.Rooms[0].Id);
        Say("The slow sun has set and will not rise. Make your own light.");
    }

    /// <summary>A socket answered its power (Dawnlight's needs a held pool: 3 s of casts).</summary>
    void Answer(string power)
    {
        if (!TrialRunning || Lit.Contains(power) || !StoryFlags.Has("power." + power) && !(power == "dawnlight" && StoryFlags.Has("power.shadow"))) return;
        if (power == "dawnlight") { _heldSince = 0f; return; }
        Light(power);
    }

    void Light(string power)
    {
        Lit.Add(power);
        LastLit = _socketAt[power];
        Level.SetState($"socket_{power}.lit");
        Say(power == "dawnlight" && StoryFlags.Has("power.shadow") ? "You fill the last socket with held darkness. It takes it." : $"The {power} socket lights.");
        CheckTrial();
    }

    /// <summary>Night: light is only what the player made (their pools, and lit sockets).</summary>
    public bool MadeLight(Vector3 world) =>
        Lit.Any(p => (_socketAt[p] with { Y = 0 }).DistanceTo(world with { Y = 0 }) <= LevelTuning.SocketGlow)
        || (Waste != null && Waste.PoolAt(world));

    protected override void CheckTrial()
    {
        if (!TrialRunning || Lit.Count < Sockets.Length || !BeastIsDown) return;
        string finish = DarkTime <= LevelTuning.DarkGrace ? "lantern" : TrialTime <= LevelTuning.DawnIronSeconds ? "iron" : "plain";
        PassTrial(finish, "campaign.grammar.5", "kt_dawnlight_passed: the Echo lies down to sleep. You waited for the light, and made it.");
    }

    // ---- the Unanswered Hall: the combat calls Parried and StruckShadow; the hall times the guard
    bool Between()
    {
        var a = EchoAt with { Y = 0 }; var b = ShadowAt with { Y = 0 }; var p = PlayerAt with { Y = 0 };
        var ab = b - a;
        float t = (p - a).Dot(ab) / ab.LengthSquared();
        return t > 0.1f && t < 0.9f && (a + ab * t).DistanceTo(p) < 1.5f && Mathf.Abs(PlayerAt.Y - EchoAt.Y) < 2f;
    }

    /// <summary>The player struck the King's Shadow: before the light comes round it fails the step and the hall resets.</summary>
    public void StruckShadow()
    {
        if (StoryFlags.Has("labyrinth.dawnlight.own_step")) return;
        if (!ShadowOpen) { Resets++; Guarded = 0f; Say("It laughs. The hall goes back to the start."); Put(EchoAt + Level.GlobalBasis.Z * -3f); return; }
        PassStep("The light comes round. You strike once, and the Shadow goes. The Echo, still asleep, says one word: \"Thank you.\"");
    }

    protected override void Tick(float d)
    {
        TickStones();
        // the hall
        if (EchoAt != Vector3.Zero && !StoryFlags.Has("labyrinth.dawnlight.own_step") && StepOpen)
        {
            bool inHall = (PlayerAt with { Y = 0 }).DistanceTo(((EchoAt + ShadowAt) * 0.5f) with { Y = 0 }) < 13f && Mathf.Abs(PlayerAt.Y - EchoAt.Y) < 3f;
            if (inHall && !ShadowOpen)
            {
                if (Between()) Guarded += d;
                else
                {
                    _strike += d;
                    if (_strike >= 2f) { _strike = 0f; EchoStruck++; Guarded = 0f; Say("The Shadow strikes the sleeping Echo again. \"He never woke for them either.\""); }
                }
                if (Guarded >= LevelTuning.HallCycle) { ShadowOpen = true; Say("The light comes round. Now it can be struck."); }
            }
        }
        if (!TrialRunning) return;
        TrialTime += d;
        // the held Dawnlight socket
        _heldSince += d;
        if (_heldSince <= LevelTuning.HoldWindow) { _held += d; if (_held >= LevelTuning.LightHeldSeconds && !Lit.Contains("dawnlight")) Light("dawnlight"); }
        else _held = 0f;
        // the dark pushes back to the last lit socket
        if (Waste == null || !Level.Data.AllRooms.Any(r => r.Open && ((Level.ToLocal(PlayerAt) - r.At) with { Y = 0 }).Length() <= r.Radius)) return;
        if (MadeLight(PlayerAt)) return;
        DarkTime += d;
        var back = (LastLit - PlayerAt) with { Y = 0 };
        if (back.Length() > 0.5f && Feet == null && P != null && IsInstanceValid(P)) P.GlobalPosition += back.Normalized() * LevelTuning.DarkPush * d;
    }
}
