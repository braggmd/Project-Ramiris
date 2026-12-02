using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using Godot;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Story;
using Remiris.Systems;

namespace Remiris.Levels;

/// <summary>v9.0 M5 (OPTION): the King's Trial (virtue) and the Awakening step (anti-virtue) for Pyre, Hoarfrost, Volt,
/// Aqua and Thrum, from Claude/story/Labyrinth_stories_v2 (each King's final step) and data/labyrinths/personal_steps.json
/// (the rooms that stage the player's own sin). Each side is its own pocket beside the Keeper, reached from the stones
/// (SidesKit). The Trial beasts are the game thread's to spawn at BeastSpot; it calls BeastDown (or, for Aqua's, BeastHealed).
///   Trials
///     pyre       The Store Below (Temperance): a cellar of unlit lamps. Light only the last one; lighting any other brings
///                the roof down (reset). Beast: the Cinder King.
///     hoarfrost  The Bridal Hall (Chastity): the bridge holds only while two cross it in step (a companion, or the freed
///                guide). Outrun your partner and it cracks (reset). Beast: the Rime Bride returned.
///     volt       The Unfinished Line (Diligence): close every switch of the line in order with Volt, with no rest longer
///                than LineRest between them, or the line drops. Beast: the Linesman with the full ring.
///     aqua       The Warren Pool (Kindness): heal everything, the child at the last door and the thing attacking you
///                (BeastHealed). Killing it fails the room. Beast: the Mender's sludge copy of the Mercy.
///     thrum      The Twelfth Door (Charity): it asks for the crown: give up one power's tier until the end of the hidden
///                area (thrum.weak.&lt;power&gt;); it comes back at the end. Beast: the Bellwright, ringing twice as long.
///   Awakenings (the stage is picked from the save by personal_steps.json's first matching selector, else its fallback)
///     pyre       The Kept Room (Gluttony): leave the thing whole; fire on it fails (reset). Walk out the far door.
///     hoarfrost  The Promise Bridge (Lust): cross, take their hand (hold Use), carry them back; let go on the bridge and it melts.
///     volt       The Long Line (Sloth): walk the whole line holding Volt; stopping resets it.
///     aqua       The Wounded Tide (Envy): heal everything in the room; a blow on any of them sets its healing back.
///     thrum      The Thirteenth Door (Greed): leave the thing you use most at the door; it comes back at the end.</summary>
public partial class FiveSides : SidesKit
{
    public override string Power => Level.Data.Labyrinth;
    public Vector3 TrialAt { get; private set; }
    public Vector3 StepAt { get; private set; }
    public string Stage { get; private set; } = "";
    public string StageLine { get; private set; } = "";
    public string PassLine { get; private set; } = "";
    public int Resets { get; private set; }
    public int StepResets { get; private set; }
    public StoryUi Ui { get; private set; }
    public const float L = 40f;   // each pocket is 40 m long (z), entry at 0

    /// <summary>A point in a pocket (x across, z along from its entry).</summary>
    public Vector3 T(float x, float z, float y = 0f) => TrialAt + Level.GlobalBasis * new Vector3(x, y, z);
    public Vector3 S(float x, float z, float y = 0f) => StepAt + Level.GlobalBasis * new Vector3(x, y, z);
    Vector3 Rel(Vector3 origin) => Level.GlobalBasis.Inverse() * (PlayerAt - origin);

    protected override void Build()
    {
        var k = Level.Data.Keeper;
        TrialStone = Level.World(Level.Data.Rooms[0], k != null && Level.Data.Rooms[0].Open ? new Vector3(3f, 0, 0) : new Vector3(-1.5f, 0, 2f));
        Block("TrialStone", TrialStone, new Vector3(0.8f, 1f, 0.8f), Mat("#C8B88A", 0.3f), false);
        var kc = k == null ? GlobalPosition : k.Open ? Level.World(k, Vector3.Zero) : Level.World(k, new Vector3(0, 0, k.Radius));
        float kr = k?.Radius ?? 10f;
        StepStone = kc + Level.GlobalBasis * new Vector3(kr * 0.5f, 0, -kr * 0.3f);
        Block("StepStone", StepStone, new Vector3(0.8f, 1f, 0.8f), Mat("#8A7AB0", 0.3f), false);
        TrialAt = kc + Level.GlobalBasis * new Vector3(kr + LevelTuning.PocketGap, 0, -L * 0.5f);
        StepAt = kc + Level.GlobalBasis * new Vector3(kr + LevelTuning.PocketGap * 2f + 30f, 0, -L * 0.5f);
        BeastSpot = T(0, L * 0.7f);
        LoadStage();
        switch (Power)
        {
            case "pyre": BuildCellar(); BuildKeptRoom(); break;
            case "hoarfrost": BuildBridalHall(); BuildPromiseBridge(); break;
            case "volt": BuildLine(); BuildLongLine(); break;
            case "aqua": BuildPool(); BuildTide(); break;
            case "thrum": BuildDoor(); BuildThirteenth(); break;
        }
    }

    void Floor(Vector3 origin, string name, float z0 = 0f, float z1 = L, float w = 24f)
    {
        var at = origin + Level.GlobalBasis * new Vector3(0, -0.5f, (z0 + z1) * 0.5f);
        Block(name, at, new Vector3(w, 0.5f, z1 - z0), Dead);
    }

    protected void PutT(float x, float z) => Put(T(x, z, 0.1f));
    protected void PutS(float x, float z) => Put(S(x, z, 0.1f));

    protected override void OnTrialStart()
    {
        PutT(0, 1f);
        Say(Power switch
        {
            "pyre" => "The Store Below. Every lamp the Fourth King ever lit, waiting. Light only what you need.",
            "hoarfrost" => "The Bridal Hall. One bridge, and it holds only for two in step.",
            "volt" => "The Unfinished Line. All of it, in one go. No rest.",
            "aqua" => "The Warren Pool. Everything here is hurt. Everything.",
            "thrum" => "The Twelfth Door is ahead. It will ask for the crown.",
            _ => "",
        });
        TrialReset();
    }

    public override void EnterStep()
    {
        if (!StepOpen || StoryFlags.Has($"labyrinth.{Power}.own_step")) return;
        PutS(0, 1f);
        StepReset();
        Say(Stage + (StageLine != "" ? " \"" + StageLine + "\"" : ""));
    }

    protected override void CheckTrial()
    {
        if (!TrialRunning || !BeastIsDown) return;
        bool done = Power switch
        {
            "pyre" => _lastLampLit,
            "hoarfrost" => Rel(TrialAt).Z >= L - 5f && PartnerOver,
            "volt" => LineClosed == LineSwitches,
            "aqua" => _healed.Count(h => h) == _wounded.Count && BeastWasHealed,
            "thrum" => _doorGiven != "" && Rel(TrialAt).Z >= L - 4f,
            _ => false,
        };
        if (!done) return;
        if (Power == "thrum") ReturnTier();
        PassTrial("plain", "campaign.grammar.trial." + Power, Power switch
        {
            "pyre" => "One lamp, and the cellar holds. The Fourth King's Echo bows his head.",
            "hoarfrost" => "You crossed together. The Third King's Echo steps back from the edge at last.",
            "volt" => "The line is finished. The Fifth King's Echo lets go of the last switch.",
            "aqua" => "Nothing in the pool is hurt. The Second King's Echo kneels by the child.",
            "thrum" => "The door gives back what you gave. The Sixth King's Echo is still standing, still alive.",
            _ => "",
        });
    }

    void TrialReset()
    {
        _lastLampLit = false; _otherLit.Clear();
        foreach (var l in _lamps) l.Visible = false;
        _partner = T(0, 0.5f); PartnerOver = false; _outOfStep = 0f;
        LineClosed = 0; _sinceSwitch = 0f;
        for (int i = 0; i < _healed.Count; i++) { _healed[i] = false; _heal[i] = 0f; }
        BeastWasHealed = false;
    }

    void FailTrial(string line)
    {
        Resets++;
        Say(line);
        TrialReset();
        BeastIsDown = false;
        PutT(0, 1f);
    }

    // ================================================================== Pyre
    readonly List<CsgBox3D> _lamps = new();
    readonly HashSet<int> _otherLit = new();
    bool _lastLampLit;
    public int LampCount => _lamps.Count;

    void BuildCellar()
    {
        Floor(TrialAt, "CellarFloor");
        for (int i = 0; i < LevelTuning.CellarLamps; i++)
        {
            int n = i;
            bool last = i == LevelTuning.CellarLamps - 1;
            var at = last ? T(0, L - 4f, 1f) : T((i % 2 == 0 ? -1 : 1) * (3f + i % 3 * 2.5f), 4f + i * 2.6f, 1f);
            Block($"CellarLampBase_{i}", at - Vector3.Up, new Vector3(0.4f, 1f, 0.4f), Bark, false);
            var flame = Block($"CellarLamp_{i}", at, new Vector3(0.35f, 0.35f, 0.35f), Mat("#FF8A3A", 2f), false);
            flame.Visible = false;
            _lamps.Add(flame);
            Add($"cellar_lamp_{i}", "cellar_lamp", at, 1.2f, (pol, _) => { if (pol == Polarity.Thermal && TrialRunning) LightLamp(n); });
        }
    }

    void LightLamp(int i)
    {
        _lamps[i].Visible = true;
        if (i == _lamps.Count - 1) { _lastLampLit = true; Say("The last lamp. Only that one. The cellar stays dark around it, and holds."); CheckTrial(); return; }
        _otherLit.Add(i);
        FailTrial("Another lamp, and another. The cellar roof groans and comes down. You wake at the cellar door.");
    }

    CsgBox3D _thing;
    void BuildKeptRoom()
    {
        Floor(StepAt, "KeptRoomFloor");
        _thing = Block("KeptThing", S(0, 15f), new Vector3(2f, 1.6f, 1.2f), Mat("#C8A070"), false);
        for (int i = 0; i < 6; i++) Block($"Oil_{i}", S(i % 2 == 0 ? -6f : 6f, 5f + i * 4f), new Vector3(0.6f, 0.8f, 0.6f), Mat("#5A4A2A"), false);
        Add("kept_thing", "kept_thing", S(0, 15f), 2f, (pol, _) => { if (pol == Polarity.Thermal) BurnThing(); });
    }

    void BurnThing()
    {
        if (StoryFlags.Has("labyrinth.pyre.own_step")) return;
        StepResets++;
        Say("It burns, as it did before. The room sets it back in front of you.");
        PutS(0, 1f);
    }

    void TickKept()
    {
        if (StoryFlags.Has("labyrinth.pyre.own_step")) return;
        var me = Rel(StepAt);
        if (Mathf.Abs(me.X) > 13f || Mathf.Abs(me.Y) > 4f || me.Z < L - 2f || me.Z > L + 1f) return;
        PassStep(PassLine != "" ? PassLine : "You left it whole.");
    }

    // ================================================================== Hoarfrost
    Vector3 _partner;
    float _outOfStep;
    public bool PartnerOver { get; private set; }
    public Vector3 PartnerAt => _partner;
    /// <summary>Who crosses with the player: the freed guide, or a companion (the game thread can replace this).</summary>
    public Func<bool> HasPartner = () => StoryFlags.Has("hoar_guide_thawed") || StoryFlags.All.Any(f => f.StartsWith("comp.") && f.EndsWith(".joined"));
    Node3D _partnerNode;
    // promise bridge
    public bool HoldingHand { get; private set; }
    public bool ReachedThem { get; private set; }

    void BuildBridalHall()
    {
        Floor(TrialAt, "BridalNear", 0, 5f);
        Floor(TrialAt, "BridalFar", L - 5f, L);
        Block("BridalBridge", T(0, L * 0.5f, -0.3f), new Vector3(1.6f, 0.3f, L - 10f), Mat("#BFE8FF", 0.3f, 0.8f));
        _partnerNode = Block("Partner", T(0, 0.5f), new Vector3(0.5f, 1.7f, 0.5f), Glow, false);
    }

    void TickBridal(float d)
    {
        if (!TrialRunning) return;
        var me = Rel(TrialAt);
        if (me.Z < 0.2f) return;
        if (!HasPartner()) { if (me.Z > 4f) { Say("The bridge won't hold one. You need someone to cross with."); PutT(0, 1f); } return; }
        // the partner walks behind at a steady pace
        var want = T(me.X, Mathf.Max(0.5f, me.Z - 1.5f));
        _partner = _partner.MoveToward(want, LevelTuning.PartnerSpeed * d);
        if (_partnerNode != null) _partnerNode.GlobalPosition = _partner;
        float gap = (Level.GlobalBasis.Inverse() * (_partner - TrialAt)).Z;
        bool onBridge = me.Z > 5f && me.Z < L - 5f;
        _outOfStep = onBridge && me.Z - gap > LevelTuning.InStep ? _outOfStep + d : 0f;
        if (_outOfStep > 0.5f) { FailTrial("You ran ahead. The bridge cracks under one, and you are back at the start."); return; }
        PartnerOver = gap >= L - 6f;
        CheckTrial();
    }

    CsgBox3D _them;
    void BuildPromiseBridge()
    {
        Floor(StepAt, "PromiseNear", 0, 5f);
        Floor(StepAt, "PromiseFar", L - 5f, L);
        Block("PromiseBridge", S(0, L * 0.5f, -0.3f), new Vector3(1.2f, 0.3f, L - 10f), Mat("#BFE8FF", 0.3f, 0.8f));
        _them = Block("Them", S(0, L - 2f), new Vector3(0.5f, 1.7f, 0.5f), Coral, false);
    }

    void TickPromise()
    {
        if (StoryFlags.Has("labyrinth.hoarfrost.own_step") || _them == null) return;
        var me = Rel(StepAt);
        if (me.Z < -1f || me.Z > L + 1f || Mathf.Abs(me.X) > 13f || Mathf.Abs(me.Y) > 4f) return;
        if (!ReachedThem && me.Z >= L - 4f && UseHeld) { ReachedThem = HoldingHand = true; Say("You take their hand. Now back, and don't let go."); }
        if (!ReachedThem) return;
        HoldingHand = UseHeld;
        _them.GlobalPosition = S(me.X, Mathf.Min(L - 2f, me.Z + 0.8f));
        if (!HoldingHand && me.Z > 5f && me.Z < L - 5f) { StepResets++; Say("You let go. The bridge melts under them, and the room starts again."); StepReset(); PutS(0, 1f); return; }
        if (HoldingHand && me.Z <= 4f) PassStep(PassLine != "" ? PassLine : "You came back for them.");
    }

    // ================================================================== Volt
    public int LineSwitches => LevelTuning.LineSwitches;
    public int LineClosed { get; private set; }
    float _sinceSwitch;
    readonly List<CsgBox3D> _switchLamps = new();
    // long line
    public bool LineLive { get; private set; }

    void BuildLine()
    {
        Floor(TrialAt, "LineFloor");
        for (int i = 0; i < LevelTuning.LineSwitches; i++)
        {
            int n = i;
            var at = T(i % 2 == 0 ? -4f : 4f, 3f + i * (L - 6f) / (LevelTuning.LineSwitches - 1));
            Block($"LineSwitch_{i}", at, new Vector3(0.6f, 1.4f, 0.6f), Copper, false);
            _switchLamps.Add(Block($"LineLamp_{i}", at + Vector3.Up * 1.4f, new Vector3(0.4f, 0.25f, 0.4f), Dead, false));
            Add($"line_switch_{i}", "line_switch", at, 1.6f, (pol, _) => { if (pol == Polarity.Electrostatic && TrialRunning) CloseSwitch(n); });
        }
    }

    void CloseSwitch(int i)
    {
        if (i != LineClosed) return;
        LineClosed++; _sinceSwitch = 0f;
        _switchLamps[i].Material = Lit;
        if (LineClosed == LevelTuning.LineSwitches) { Say("The line is whole."); CheckTrial(); }
    }

    void TickLine(float d)
    {
        if (!TrialRunning || LineClosed == 0 || LineClosed == LevelTuning.LineSwitches) return;
        _sinceSwitch += d;
        if (_sinceSwitch > LevelTuning.LineRest)
        {
            foreach (var l in _switchLamps) l.Material = Dead;
            LineClosed = 0; Resets++;
            Say("You rested. The line drops back to the first switch.");
        }
    }

    void BuildLongLine()
    {
        Floor(StepAt, "LongLineFloor");
        Block("LongLine", S(0, L * 0.5f, 0.02f), new Vector3(0.3f, 0.05f, L - 4f), Copper, false);
    }

    void TickLongLine()
    {
        if (StoryFlags.Has("labyrinth.volt.own_step")) return;
        var me = Rel(StepAt);
        if (Mathf.Abs(me.X) > 3f || Mathf.Abs(me.Y) > 4f || me.Z < -1f || me.Z > L + 1f) return;
        bool holding = Holding(Polarity.Electrostatic);
        if (!LineLive) { if (holding && me.Z < 4f) { LineLive = true; Say("The line takes the charge. Keep going."); } return; }
        if (!holding) { LineLive = false; StepResets++; Say("You stopped. The line goes cold, all the way back."); PutS(0, 1f); return; }
        if (me.Z >= L - 2f) PassStep(PassLine != "" ? PassLine : "Finished.");
    }

    // ================================================================== Aqua
    readonly List<Vector3> _wounded = new();
    readonly List<bool> _healed = new();
    readonly List<float> _heal = new();
    public bool BeastWasHealed { get; private set; }
    public int Healed => _healed.Count(h => h);
    readonly List<Vector3> _tide = new();
    readonly List<float> _tideHeal = new();
    public int TideHealed => _tideHeal.Count(h => h >= LevelTuning.HealSeconds);

    void BuildPool()
    {
        Floor(TrialAt, "PoolFloor");
        for (int i = 0; i < LevelTuning.PoolWounded; i++)
        {
            int n = i;
            bool child = i == LevelTuning.PoolWounded - 1;
            var at = child ? T(0, L - 3f) : T((i % 2 == 0 ? -5f : 5f), 8f + i * 6f);
            _wounded.Add(at); _healed.Add(false); _heal.Add(0f);
            Block(child ? "WarrenChild" : $"Wounded_{i}", at, child ? new Vector3(0.4f, 0.9f, 0.4f) : new Vector3(0.6f, 0.5f, 1.4f), Coral, false);
            Add($"pool_wounded_{i}", "wounded", at, 1.6f, (pol, _) => { if (pol == Polarity.Aqua && TrialRunning) HealOne(n); });
        }
    }

    void HealOne(int i)
    {
        if (_healed[i]) return;
        _heal[i] += LevelTuning.HealPerCast;
        if (_heal[i] < LevelTuning.HealSeconds) return;
        _healed[i] = true;
        Say(i == _wounded.Count - 1 ? "The child stands up. The Second King walked past her. You didn't." : "It gets up, whole.");
        CheckTrial();
    }

    /// <summary>The Trial beast was healed, not killed (the game thread's fight calls this; killing calls BeastDown).</summary>
    public void BeastHealed() { BeastWasHealed = true; BeastIsDown = true; CheckTrial(); }
    public override void BeastDown()
    {
        if (Power == "aqua" && TrialRunning && !BeastWasHealed) { FailTrial("You killed it. You were asked to heal everything. The pool fills again."); return; }
        base.BeastDown();
    }

    void BuildTide()
    {
        Floor(StepAt, "TideFloor");
        for (int i = 0; i < LevelTuning.TideWounded; i++)
        {
            int n = i;
            var at = S((i % 3 - 1) * 6f, 8f + i / 3 * 14f);
            _tide.Add(at); _tideHeal.Add(0f);
            Block($"TideWounded_{i}", at, new Vector3(0.6f, 1.2f, 0.6f), i >= 4 ? Sludge : Coral, false);
            Add($"tide_{i}", "tide_wounded", at, 1.6f, (pol, _) => TideHit(n, pol));
        }
    }

    void TideHit(int i, Polarity pol)
    {
        if (StoryFlags.Has("labyrinth.aqua.own_step")) return;
        if (pol != Polarity.Aqua) { if (_tideHeal[i] < LevelTuning.HealSeconds) { _tideHeal[i] = 0f; StepResets++; Say("It flinches. Whatever you'd mended in it opens again."); } return; }
        if (_tideHeal[i] >= LevelTuning.HealSeconds) return;
        _tideHeal[i] += LevelTuning.HealPerCast;
        if (TideHealed == _tide.Count) PassStep(PassLine != "" ? PassLine : "Nothing in here is hurt anymore.");
    }

    // ================================================================== Thrum
    string _doorGiven = "";
    public string Given => _doorGiven;
    bool _doorCard, _stepCard;
    public bool StepGiven { get; private set; }
    /// <summary>The thing the player uses most (personal_steps "profile: most-used item"); the game thread can replace this.</summary>
    public Func<string> MostUsed = () => WorldState.Get("profile.most_used", "");

    void BuildDoor()
    {
        Floor(TrialAt, "TwelfthFloor");
        Block("TwelfthDoor", T(0, 10f), new Vector3(4f, 4f, 0.4f), Mat("#C8A0FF", 0.3f));
    }

    StoryUi Card()
    {
        if (Campaign.Instance != null && IsInstanceValid(Campaign.Instance) && Campaign.Instance.Ui != null) return Campaign.Instance.Ui;
        if (Ui == null) { Ui = new StoryUi { Name = "SidesUi" }; AddChild(Ui); }
        return Ui;
    }

    List<string> HeldPowers() => Virtues.Powers.Where(p => StoryFlags.Has("power." + p)).ToList();

    /// <summary>Give the Twelfth Door one power's tier (the card calls it; tests call it).</summary>
    public bool GiveTier(string power)
    {
        if (!TrialRunning || _doorGiven != "" || !StoryFlags.Has("power." + power)) return false;
        _doorGiven = power;
        WorldState.Set("trial.thrum.given", power);
        WorldState.Set($"thrum.weak.{PolarityName(power)}", 1);
        GetNodeOrNull<CsgBox3D>("TwelfthDoor")?.Set("use_collision", false);
        if (GetNodeOrNull<CsgBox3D>("TwelfthDoor") is { } door) door.Visible = false;
        Say($"The door takes a tier of {power}. It will give it back at the end.");
        return true;
    }

    void ReturnTier()
    {
        if (_doorGiven == "") return;
        WorldState.Set($"thrum.weak.{PolarityName(_doorGiven)}", 0);
        WorldState.Set("trial.thrum.given", "");
        Say($"Your {_doorGiven} comes back to you.");
    }

    void TickDoor()
    {
        if (!TrialRunning || _doorGiven != "") return;
        if (_doorCard)
        {
            if (Card().Choice < 0) return;
            int pick = Card().Choice; Card().Close(); _doorCard = false;
            var held = HeldPowers();
            if (pick < held.Count) GiveTier(held[pick]);
            return;
        }
        if (UsePressed && Near(T(0, 9f), 2.5f))
        {
            var held = HeldPowers();
            if (held.Count == 0) { Say("The door asks for the crown. You have nothing it wants yet."); return; }
            _doorCard = true;
            Card().Open("THE TWELFTH DOOR", "It asks for the crown. Give it one power's strength until you are through.\n\n[color=#b08a3a]" + StoryDraft.Tag + "[/color]", held.Append("Not yet").ToArray());
        }
    }

    void BuildThirteenth()
    {
        Floor(StepAt, "ThirteenthFloor");
        Block("ThirteenthDoor", S(0, 10f), new Vector3(4f, 4f, 0.4f), Mat("#C8A0FF", 0.3f));
    }

    /// <summary>Leave the thing at the Thirteenth Door (the card calls it; tests call it).</summary>
    public void LeaveIt()
    {
        if (StepGiven || StoryFlags.Has("labyrinth.thrum.own_step")) return;
        StepGiven = true;
        WorldState.Set("step.thrum.left", MostUsed() is { Length: > 0 } m ? m : "name");
        if (GetNodeOrNull<CsgBox3D>("ThirteenthDoor") is { } door) { door.UseCollision = false; door.Visible = false; }
        Say("You leave it at the door. It feels like leaving a hand behind.");
    }

    void TickThirteenth()
    {
        if (StoryFlags.Has("labyrinth.thrum.own_step")) return;
        var me = Rel(StepAt);
        if (Mathf.Abs(me.X) > 13f || Mathf.Abs(me.Y) > 4f || me.Z < -1f || me.Z > L + 1f) return;
        if (_stepCard)
        {
            if (Card().Choice < 0) return;
            int pick = Card().Choice; Card().Close(); _stepCard = false;
            if (pick == 0) LeaveIt();
            return;
        }
        if (!StepGiven && UsePressed && me.Z > 7f && me.Z < 11f)
        {
            _stepCard = true;
            Card().Open("THE THIRTEENTH DOOR", Stage + "\n\n\"" + StageLine + "\"\n\n[color=#b08a3a]" + StoryDraft.Tag + "[/color]", new[] { "Leave it", "Not yet" });
        }
        if (StepGiven && me.Z >= L - 3f)
        {
            WorldState.Set("step.thrum.left", "");
            PassStep(PassLine != "" ? PassLine : "It comes back to you, with something added.");
        }
    }

    /// <summary>The power's polarity name as thrum.weak.<name> uses it (ThrumKit's Twelfth-Door key).</summary>
    public static string PolarityName(string power) => power switch
    {
        "pyre" => "thermal",
        "hoarfrost" => "kinetic",
        "volt" => "electrostatic",
        "draw" => "gravitational",
        "dawnlight" => "luminous",
        "thrum" => "resonant",
        _ => power,
    };

    // ================================================================== the stage (personal_steps.json)
    void LoadStage()
    {
        const string path = "res://data/labyrinths/personal_steps.json";
        if (!FileAccess.FileExists(path)) return;
        using var doc = JsonDocument.Parse(FileAccess.GetFileAsString(path), new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        foreach (var s in doc.RootElement.GetProperty("steps").EnumerateArray())
        {
            if (!s.TryGetProperty("element", out var el) || el.GetString() != Power) continue;
            PassLine = s.TryGetProperty("pass_line", out var pl) ? pl.GetString() : "";
            foreach (var src in s.GetProperty("sources").EnumerateArray())
                if (Matches(src.GetProperty("selector").GetString())) { Stage = Fill(src.GetProperty("stage").GetString()); StageLine = Fill(src.GetProperty("line").GetString()); return; }
            var fb = s.GetProperty("fallback");
            Stage = Fill(fb.GetProperty("stage").GetString()); StageLine = Fill(fb.GetProperty("line").GetString());
            return;
        }
    }

    /// <summary>The flag selectors the loader can read ("flag A OR B", "flag !x", "flag ws.k=v", "any flag *.x OR *.y").
    /// Others (Records, quests, profile) are the game thread's and never match here, so the fallback stands.</summary>
    public static bool Matches(string selector)
    {
        var m = Regex.Match(selector ?? "", @"^(any )?flag (.+)$");
        if (!m.Success) return false;
        foreach (var term in m.Groups[2].Value.Split(" OR ").Select(t => t.Trim()))
        {
            bool not = term.StartsWith('!');
            var t = not ? term[1..] : term;
            bool has;
            if (t.Contains('*')) { var rx = "^" + Regex.Escape(t).Replace("\\*", ".*") + "$"; has = StoryFlags.All.Any(f => Regex.IsMatch(f, rx)); }
            else if (t.StartsWith("ws.") && t.Contains('=')) has = WorldState.Get(t[3..t.IndexOf('=')]) == t[(t.IndexOf('=') + 1)..];
            else has = StoryFlags.Has(t);
            if (has != not) return true;
        }
        return false;
    }

    static string Fill(string s) => Regex.Replace(s ?? "", @"\{(\w+)\}", m => m.Groups[1].Value switch
    {
        "place" => "the street",
        "companion" => "your companion",
        "item" => "it",
        "promise_npc" => "Someone",
        "promise_text" => "come back",
        _ => "it",
    });

    void StepReset()
    {
        ReachedThem = HoldingHand = false;
        if (_them != null) _them.GlobalPosition = S(0, L - 2f);
        LineLive = false;
        for (int i = 0; i < _tideHeal.Count; i++) if (_tideHeal[i] < LevelTuning.HealSeconds) _tideHeal[i] = 0f;
    }

    protected override void Tick(float d)
    {
        TickStones();
        if (TrialRunning) TrialTime += d;
        switch (Power)
        {
            case "pyre": TickKept(); break;
            case "hoarfrost": TickBridal(d); TickPromise(); break;
            case "volt": TickLine(d); TickLongLine(); break;
            case "thrum": TickDoor(); TickThirteenth(); CheckTrial(); break;
        }
    }
}
