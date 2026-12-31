using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Levels;

/// <summary>v9.0 M5: the Keeper arenas' pieces and hooks, one per labyrinth, from each block-out's keeper block.
/// Not the bosses: the game thread spawns each Keeper at Blockout.KeeperSpot and drives its fight; this class holds the
/// arena state the fight reads and the calls it makes.
///   pyre       six braziers (k_B1..6). LitCount heals the Warden's ward. BladeHit twice puts one out; the Warden's
///              brazier_relight calls Relight. A Pyre cast on a dark brazier relights it (it drinks every fire you light).
///   hoarfrost  the lantern rule (LanternShowsNextMove while the player carries it) and the input replay: Record each player
///              move, ReplayDue gives back the ones a beat old for the Bride to copy.
///   volt       six pylon switches on a ring of 18 m. Held by the Linesman they heal its ward (HealingSwitches). Any cast or
///              BladeHit breaks one; the Linesman calls BossClose. While Stunned, Use on them in order 1 to 6 closes them for
///              the player; all six raises Finisher.
///   aqua       the five sores are AquaKit's (AquaKit.SoresHealed); nothing more here.
///   thrum      three bells. StartPattern(bells) rings them a beat apart (Ring, and RingSoon a beat early for Kaelin's hum).
///              A Thrum cast on the ringing bell within AnswerWindow answers it (Stagger); a miss raises Missed (the ring
///              hits). Three patterns answered in a row raises Finisher.
///   dawnlight  light_cycle: a shaft of sun crosses the hall every 60 s. InLight(point) is where breaks count. A Shadow
///              wielder is greeted as kin (Kin).
///   draw       not a fight: the Last Listener's seat. Use to sit; her story (lab_draw_listener) plays to the end at the
///              player's pace, or in short. Leaving keeps the place. The end sets labyrinth.draw.keeper.</summary>
public partial class KeeperArena : SiteKit
{
    public string Which => Level.Data.Labyrinth != "" ? Level.Data.Labyrinth : Level.Data.Name;
    public BlockoutData.Room Keeper => Level.Data.Keeper;
    public Vector3 Centre => Keeper == null ? GlobalPosition : Keeper.Open ? Level.World(Keeper, Vector3.Zero) : Level.World(Keeper, new Vector3(0, 0, Keeper.Radius));
    public event Action<int, bool> PieceChanged;   // piece index, on (lit / held / answered)
    public event Action Finisher, Stagger, Missed;
    public event Action<int> Ring, RingSoon;

    public static KeeperArena Attach(Blockout b) => b.Data.Keeper == null ? null : SiteKit.Attach<KeeperArena>(b);

    Vector3 K(Vector3 local) => Level.World(Keeper, local);
    Vector3 Ring3(int i, int n, float r, float y = 0f) { float a = Mathf.Tau * i / n; return Centre + Level.GlobalBasis * new Vector3(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r); }

    protected override void Build()
    {
        if (Keeper == null) return;
        switch (Which)
        {
            case "pyre": BuildBraziers(); break;
            case "volt": BuildSwitches(); break;
            case "thrum": BuildBells(); HookBellBeats(); break;
            case "dawnlight": BuildLightCycle(); break;
            case "draw": BuildSeat(); break;
        }
    }

    protected override void Tick(float d)
    {
        switch (Which)
        {
            case "thrum": TickBells(d); break;
            case "volt":
                if (UsePressed) { int i = Nearest(PlayerAt, Pieces.Where(p => p.Kind == "switch").ToList(), 2.5f); if (i >= 0) PlayerClose(i); }
                break;
            case "dawnlight": Clock += d; if (_shaft != null) _shaft.GlobalPosition = ShaftAt + Vector3.Up * 0.03f; break;
            case "draw": PullTick(d); TickSeat(); break;
            case "hoarfrost": Clock += d; break;
        }
    }
    public float Clock { get; private set; }

    // ------------------------------------------------------------------ pyre
    public readonly List<bool> Burning = new();
    readonly List<int> _bladeHits = new();
    readonly List<CsgBox3D> _flames = new();
    public int LitCount => Burning.Count(x => x);

    void BuildBraziers()
    {
        foreach (var o in Keeper.Objects.Where(o => o.Kind == "brazier"))
        {
            int i = Burning.Count;
            Burning.Add(o.Str("state", "lit") == "lit");
            _bladeHits.Add(0);
            _flames.Add(Block("Flame_" + o.Id, K(o.Pos + Vector3.Up * 1.1f), new Vector3(0.6f, 0.6f, 0.6f), Mat("#FF8A3A", 2f), false));
            _flames[i].Visible = Burning[i];
            Add(o.Id, "brazier", K(o.Pos), 1.8f, (pol, _) => { if (pol == Polarity.Thermal && !Burning[i]) Relight(i); });
        }
    }

    /// <summary>A blade landed near a brazier (the combat hook). Two put it out.</summary>
    public bool BladeHit(Vector3 world)
    {
        int i = Nearest(world, Pieces.Where(p => p.Kind == "brazier").ToList(), 2f);
        if (i < 0 || !Burning[i]) return false;
        if (++_bladeHits[i] < (int)Keeper.Objects.Where(o => o.Kind == "brazier").ElementAt(i).Num("bladeHitsToPutOut", 2f)) return false;
        Burning[i] = false; _bladeHits[i] = 0; _flames[i].Visible = false;
        PieceChanged?.Invoke(i, false);
        return true;
    }

    /// <summary>Put a brazier out (the Keeper fight's own brazier went dark).</summary>
    public void PutOut(int i)
    {
        if (i < 0 || i >= Burning.Count || !Burning[i]) return;
        Burning[i] = false; _bladeHits[i] = 0; _flames[i].Visible = false;
        PieceChanged?.Invoke(i, false);
    }
    bool _flamesShown = true;
    /// <summary>The fight's own braziers stand on these spots (PyreFight): the hall's flame blocks hide.</summary>
    public void ShowFlames(bool on) { _flamesShown = on; for (int i = 0; i < _flames.Count; i++) _flames[i].Visible = on && Burning[i]; }

    /// <summary>The Warden's brazier_relight (or the player's own fire).</summary>
    public void Relight(int i)
    {
        if (i < 0 || i >= Burning.Count || Burning[i]) return;
        Burning[i] = true; _flames[i].Visible = _flamesShown;
        PieceChanged?.Invoke(i, true);
    }

    int Nearest(Vector3 world, List<Piece> list, float reach)
    {
        int best = -1; float bd = reach;
        for (int i = 0; i < list.Count; i++) { float dd = (list[i].At with { Y = 0 }).DistanceTo(world with { Y = 0 }); if (dd <= bd) { bd = dd; best = i; } }
        return best;
    }

    // ------------------------------------------------------------------ hoarfrost
    public bool LanternShowsNextMove => Level.Kit is HoarfrostKit h && h.Carrying;
    readonly Queue<(float t, string move)> _moves = new();
    /// <summary>The player did a move (attack, cast, parry, hand change): the Bride copies it a beat later.</summary>
    public void Record(string move) => _moves.Enqueue((Clock, move));
    /// <summary>Moves a beat old, oldest first, for the Bride to copy now.</summary>
    public List<string> ReplayDue()
    {
        var due = new List<string>();
        while (_moves.Count > 0 && Clock - _moves.Peek().t >= LevelTuning.ReplayBeat) due.Add(_moves.Dequeue().move);
        return due;
    }

    // ------------------------------------------------------------------ volt
    public enum Hold { Boss, Open, Player }
    public readonly List<Hold> Switches = new();
    public int HealingSwitches => Switches.Count(s => s == Hold.Boss);
    public bool Stunned;
    public int InOrder { get; private set; }
    /// <summary>The post the Linesman is mending, or -1 (LinesmanFight). A hit on it first stops the mend.</summary>
    public int Mending { get; private set; } = -1;
    public Vector3 SwitchAt(int i) => Pieces.Where(p => p.Kind == "switch").ElementAt(i).At;
    public void DropPlayerPosts() { for (int k = 0; k < Switches.Count; k++) if (Switches[k] == Hold.Player) { Switches[k] = Hold.Open; Show(k); } InOrder = 0; }
    public void StartMend(int i) { if (i >= 0 && i < Switches.Count && Switches[i] != Hold.Boss) Mending = i; }
    /// <summary>All six posts dark at once (story twist, Keeper Fight Looks): his ward drops and he stands stunned; closing
    /// the posts 1 to 6 in order during that stun is the finisher (art kit 93aff67, PlayerClose).</summary>
    public void OpenFinisher() { Level.SetState("vk_switches.dark"); Stunned = true; InOrder = 0; Say("Every post is dark. Close them, one to six."); }
    readonly List<CsgBox3D> _switchTops = new();

    void BuildSwitches()
    {
        var o = Keeper.Objects.FirstOrDefault(x => x.Kind == "switch");
        int n = (int)(o?.Num("count", 6f) ?? 6f);
        float r = o?.Num("radius", 18f) ?? 18f;
        for (int i = 0; i < n; i++)
        {
            int k = i;
            var at = Ring3(i, n, r);
            Switches.Add(Hold.Boss);
            Block($"Switch_{i + 1}", at, new Vector3(0.8f, 2.2f, 0.8f), Copper);
            _switchTops.Add(Block($"SwitchLamp_{i + 1}", at + Vector3.Up * 2.2f, new Vector3(0.5f, 0.3f, 0.5f), Lit, false));
            Add($"vk_switch_{i + 1}", "switch", at, 2f, (_, _) => Break(k));
        }
    }

    void Show(int i) { _switchTops[i].Material = Switches[i] switch { Hold.Boss => Lit, Hold.Player => Glow, _ => Dead }; }

    /// <summary>The player broke a switch (any cast; the combat hook calls it for blades too).</summary>
    public bool Break(int i)
    {
        if (i >= 0 && i == Mending) { Mending = -1; Say("You knock his hand off the line."); return true; }
        if (i < 0 || i >= Switches.Count || Switches[i] != Hold.Boss) return false;
        Switches[i] = Hold.Open; Show(i);
        PieceChanged?.Invoke(i, false);
        return true;
    }

    /// <summary>12/30: posts a finished job took for the player before the fight. Dark, and he can't mend them.</summary>
    public readonly HashSet<int> Taken = new();
    public void TakePost(int i) { if (i < 0 || i >= Switches.Count) return; Taken.Add(i); Switches[i] = Hold.Open; Show(i); PieceChanged?.Invoke(i, false); }

    /// <summary>The Linesman re-closes a switch (it heals the ward again).</summary>
    public void BossClose(int i)
    {
        if (i == Mending) Mending = -1;
        if (i < 0 || i >= Switches.Count || Switches[i] == Hold.Boss || Taken.Contains(i)) return;
        Switches[i] = Hold.Boss; Show(i);
        PieceChanged?.Invoke(i, true);
    }

    /// <summary>The player closes a switch (Use near it). Counts only while the Linesman is stunned, in order 1 to 6.</summary>
    public bool PlayerClose(int i)
    {
        if (!Stunned || i < 0 || i >= Switches.Count) return false;
        if (i != InOrder)
        {
            for (int k = 0; k < Switches.Count; k++) if (Switches[k] == Hold.Player) { Switches[k] = Hold.Open; Show(k); }
            InOrder = 0;
            Say("Out of order. The line spits.");
            return false;
        }
        Switches[i] = Hold.Player; Show(i);
        InOrder++;
        if (InOrder == Switches.Count) { Level.SetState("vk_switches.finish"); Finisher?.Invoke(); Say("The ring closes in order. Finish it."); }
        return true;
    }

    // ------------------------------------------------------------------ thrum
    readonly Queue<int> _pattern = new();
    float _beatLeft, _answerLeft = -1f;
    int _ringing = -1;
    bool _answered;
    /// <summary>12/31: the run of bells answered. Three open him, and a miss takes one back (the boss data's own rule), so a double
    /// toll answered whole opens him by itself. Before, it took three whole patterns with no miss.</summary>
    public int BellsInRow { get; private set; }
    /// <summary>12/31: after a defeat the fight helps (boss data "assist"): bells stay open longer, the beat ring shows, and a missed bell no
    /// longer takes one back from the run.</summary>
    public bool BellHelp;
    public bool KaelinHums;   // the game thread sets it when Kaelin is in the party
    readonly List<CsgBox3D> _bells = new(); public IReadOnlyList<CsgBox3D> Bells => _bells;
    int _leaning = -1;
    /// <summary>The bell about to ring leans back over the half beat before it swings (story: ic_bell_next).</summary>
    public event Action<int> Lean;
    public int Leans { get; private set; }
    public int Leaning => _leaning;
    /// <summary>A bell still has to ring, or rings unanswered now.</summary>
    public bool BellsPending => _pattern.Count > 0 || Ringing >= 0;
    /// <summary>The bell ringing now whose answer window is still open and unanswered, or -1 (the fight bot reads it).</summary>
    public int Ringing => _answerLeft >= 0f && !_answered ? _ringing : -1;
    void LeanBell(int i, bool on)
    {
        if (i < 0 || i >= _bells.Count || !IsInstanceValid(_bells[i])) return;
        var r = _bells[i].Rotation;
        _bells[i].Rotation = new Vector3(on ? -Mathf.DegToRad(Constants.BellLeanDegrees) : 0f, r.Y, r.Z);
    }

    void BuildBells()
    {
        var o = Keeper.Objects.FirstOrDefault(x => x.Kind == "bell");
        int n = (int)(o?.Num("count", 3f) ?? 3f);
        for (int i = 0; i < n; i++)
        {
            int k = i;
            var at = Ring3(i, n, LevelTuning.BellRing, o?.Pos.Y ?? 6f);
            var bell = Block($"Bell_{i + 1}", at, new Vector3(1.2f, 1.4f, 1.2f), Copper, false);
            _bells.Add(bell);
            // 12/16: the bell's catch is its own still body; the CSG box only leans for show. A CSG box that
            // leaned and swung back rebuilt its collision, so Thrum casts went through a ringing bell.
            var catcher = new StaticBody3D { Name = $"Bell_{i + 1}_Catch" };
            catcher.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = bell.Size } });
            AddChild(catcher);
            catcher.GlobalPosition = bell.GlobalPosition;   // v10 (12/10): solid, so a Thrum cast aimed at a bell ends on it (it flew past to its full range and never answered)
            Add($"tk_bell_{i + 1}", "bell", at, 3f, (pol, _) => { if (pol == Polarity.Resonant) Answer(k); });
        }
    }

    /// <summary>The Bellwright rings a pattern, a beat apart.</summary>
    public void StartPattern(IEnumerable<int> bells)
    {
        _pattern.Clear();
        foreach (var b in bells) _pattern.Enqueue(b);
        _beatLeft = LevelTuning.BellBeat;
        if (KaelinHums && _pattern.Count > 0) RingSoon?.Invoke(_pattern.Peek());
    }

    public bool Answer(int bell)
    {
        if (_ringing != bell || _answerLeft < 0f || _answered) return false;
        _answered = true;
        Stagger?.Invoke();
        if (++BellsInRow < LevelTuning.BellRun) return true;
        BellsInRow = 0;
        _pattern.Clear();
        if (_leaning >= 0) { LeanBell(_leaning, false); _leaning = -1; }
        Level.SetState("tk_bells.finish"); Finisher?.Invoke();
        return true;
    }

    void TickBells(float d)
    {
        if (_answerLeft >= 0f && (_answerLeft -= d) < 0f)
        {
            if (!_answered) { if (!BellHelp) BellsInRow = Mathf.Max(0, BellsInRow - 1); Missed?.Invoke(); }
            _ringing = -1;
        }
        if (_pattern.Count > 0 && _leaning < 0 && _beatLeft - d <= LevelTuning.BellBeat * 0.5f)
        {
            _leaning = _pattern.Peek(); Leans++;
            LeanBell(_leaning, true);
            Lean?.Invoke(_leaning);
        }
        if (_pattern.Count == 0 || (_beatLeft -= d) > 0f) return;
        _ringing = _pattern.Dequeue();
        if (_leaning >= 0) { LeanBell(_leaning, false); _leaning = -1; }
        _answered = false;
        _answerLeft = BellHelp ? LevelTuning.AnswerWindowHelp : LevelTuning.AnswerWindow;
        _beatLeft = LevelTuning.BellBeat;
        Ring?.Invoke(_ringing);
        Remiris.UI.AccessOverlay.Beat(BellHelp);   // 12/04: the beat ring (ACCESS) for players who can't hear the bells
        if (KaelinHums && _pattern.Count > 0) RingSoon?.Invoke(_pattern.Peek());
    }

    // ------------------------------------------------------------------ dawnlight
    CsgCylinder3D _shaft;
    public bool Kin => StoryFlags.Has("power.shadow");
    float CycleSeconds => Keeper.Objects.FirstOrDefault(o => o.Kind == "light_cycle")?.Num("cycleSeconds", 60f) ?? 60f;
    /// <summary>The shaft's foot now: across the hall, west to east, once a cycle.</summary>
    public Vector3 ShaftAt => Centre + Level.GlobalBasis.X * Mathf.Lerp(-Keeper.Radius, Keeper.Radius, Clock % CycleSeconds / CycleSeconds);

    void BuildLightCycle()
    {
        _shaft = new CsgCylinder3D { Name = "SunShaft", Radius = LevelTuning.ShaftRadius, Height = 0.06f, Material = Lit, UseCollision = false };
        AddChild(_shaft);
        _shaft.GlobalPosition = ShaftAt + Vector3.Up * 0.03f;
    }

    /// <summary>True where the shaft of sun falls now (breaks count only here).</summary>
    public bool InLight(Vector3 world) => Which == "dawnlight" && (ShaftAt with { Y = 0 }).DistanceTo(world with { Y = 0 }) <= LevelTuning.ShaftRadius;

    // ------------------------------------------------------------------ draw
    public Dialogue.Session Story { get; private set; }
    public StoryUi Ui { get; private set; }
    public bool Sitting { get; private set; }
    bool _choosing;

    void BuildSeat()
    {
        var seat = Keeper.Objects.FirstOrDefault(o => o.Kind == "npc_seat");
        if (seat == null) return;
        Block("ListenerSeat", K(seat.Pos), new Vector3(1.4f, 0.5f, 1.4f), Bark);
        Block("Listener", K(seat.Pos + new Vector3(0, 0.5f, 0.9f)), new Vector3(0.5f, 1.1f, 0.5f), Mat("#A08A70"));
        Add("k_seat", "npc_seat", K(seat.Pos), 2.5f, null);
        // combat 12/04: the Draw dais behind her; its sigil lights while she talks and goes out when the story is carried
        Dais = KeeperDais.Place(this, "draw", KeeperDais.Behind(K(seat.Pos + new Vector3(0, 0, 0.9f)), K(seat.Pos)), K(seat.Pos));
    }

    /// <summary>The Keeper's dais (KeeperDais). Draw's is placed with the seat; the fighting Keepers' when the fight starts.</summary>
    public Node3D Dais { get; private set; }
    public void PlaceDais(Vector3 keeper, Vector3 player)
    {
        if (Dais != null && IsInstanceValid(Dais)) Dais.QueueFree();
        Dais = KeeperDais.Place(this, Which, KeeperDais.Behind(keeper, player), keeper);
    }
    public void Wake() { bool was = KeeperDais.Lit(Dais); KeeperDais.Set(Dais, true); if (!was && Which != "draw") Remiris.Story.EndgameLines.Keeper(Which, "wake"); }
    public void Fell() { bool was = KeeperDais.Lit(Dais); KeeperDais.Set(Dais, false); if (was && Which != "draw") Remiris.Story.EndgameLines.Keeper(Which, "fall"); }

    // ------------------------------------------------------------------ draw: the room's pull (boss file "pull")
    /// <summary>How far the room has drawn the seated player off the stool (m). Holding Use holds the stool and climbs back.</summary>
    public float Slide { get; private set; }
    public int LetGoes { get; private set; }
    /// <summary>Accessibility (boss file: a toggle keeps the hold). Tests also set HeldOverride.</summary>
    public static bool HoldToggle;
    public System.Func<bool> HeldOverride;
    public int LinesShown => _linesShown;
    /// <summary>The story's chapter (story file: lab_draw_listener node to chapter 1-3), from 0; by line count if unmapped.</summary>
    public int Chapter => Story?.Current != null && Remiris.Story.EndgameLines.ChapterOf(Story.Current.Id) is int c && c > 0 ? c - 1 : Mathf.Min(4, _linesShown / Constants.ListenerChapterLines);
    int _chapterSaid;
    bool _sliding;
    void PullTick(float d)
    {
        var seat = Pieces.FirstOrDefault(p => p.Id == "k_seat");
        if (!Sitting || Story == null || Story.Done || seat == null) { Slide = 0f; _sliding = false; DrawMotes(false, 0f, Vector3.Zero); return; }
        bool held = HeldOverride?.Invoke() ?? (UseHeld || HoldToggle);
        float speed = Constants.ListenerPull + Constants.ListenerPullPerChapter * Chapter;
        DrawMotes(true, speed * (held ? 1f : 2.5f), seat.At);
        if (Chapter > _chapterSaid) { _chapterSaid = Chapter; Remiris.Story.EndgameLines.Listener("chapter_" + (Chapter + 1)); }
        if (held) Slide = Mathf.Max(0f, Slide - speed * 2f * d);
        else { if (!_sliding) { LetGoes++; if (LetGoes == 1) Remiris.Story.EndgameLines.Listener("pull_narr"); } Slide += speed * d; }
        _sliding = !held;
        if (P != null && IsInstanceValid(P))
        {
            var away = seat.At - K(Keeper.Objects.First(o => o.Kind == "npc_seat").Pos + new Vector3(0, 0, 0.9f)); away.Y = 0f;
            if (away.LengthSquared() > 0.001f) P.GlobalPosition = seat.At with { Y = P.GlobalPosition.Y } + away.Normalized() * Slide;
        }
        if (Slide >= Constants.ListenerSlideMax) { Say("The room draws you to the wall, and her voice goes on without you."); Leave(); Slide = 0f; }
    }

    // ---- 12/13 power flair round 6: the Listener's room visibly draws: motes in Draw's colour drift from the seat out
    // to the walls, faster each chapter and faster still while the player lets go. One emitter, no light.
    GpuParticles3D _motes;
    public bool MotesDrifting => _motes != null && IsInstanceValid(_motes) && _motes.Emitting;
    public float MotesSpeed { get; private set; }
    void DrawMotes(bool on, float speed, Vector3 at)
    {
        if (!on) { if (_motes != null && IsInstanceValid(_motes)) _motes.Emitting = false; MotesSpeed = 0f; return; }
        if (_motes == null || !IsInstanceValid(_motes))
        {
            _motes = Remiris.Field.PowerFlair.Emitter(Remiris.Field.PowerFlair.Tint(Polarity.Gravitational), 60, 3f, 0.05f, add: true, oneShot: false, local: false);
            _motes.Name = "ListenerMotes";
            var pm0 = (ParticleProcessMaterial)_motes.ProcessMaterial;
            pm0.EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Ring; pm0.EmissionRingAxis = Vector3.Up;
            pm0.EmissionRingRadius = 1.2f; pm0.EmissionRingInnerRadius = 0.3f; pm0.EmissionRingHeight = 1.6f;
            pm0.Gravity = Vector3.Zero; pm0.InitialVelocityMax = 0.1f;
            _motes.VisibilityAabb = new Aabb(new Vector3(-8, -1, -8), new Vector3(16, 5, 16));
            AddChild(_motes);
            _motes.GlobalPosition = at + Vector3.Up * 0.9f;
        }
        if (!_motes.Emitting) _motes.Emitting = true;
        if (Mathf.Abs(MotesSpeed - speed) > 0.02f)
        {
            MotesSpeed = speed;
            var pm = (ParticleProcessMaterial)_motes.ProcessMaterial;
            pm.RadialAccelMin = 0.6f + speed * 6f; pm.RadialAccelMax = 1f + speed * 8f;   // out toward the walls
        }
    }

    StoryUi Card()
    {
        if (Campaign.Instance != null && IsInstanceValid(Campaign.Instance) && Campaign.Instance.Ui != null) return Campaign.Instance.Ui;
        if (Ui == null) { Ui = new StoryUi { Name = "ListenerUi" }; AddChild(Ui); }
        return Ui;
    }

    /// <summary>Sit down (Use near the seat; tests call it). The first time asks: at her pace, or in short.</summary>
    public void Sit()
    {
        if (Sitting || StoryFlags.Has("labyrinth.draw.keeper")) return;
        Sitting = true;
        Wake();
        if (P != null && IsInstanceValid(P)) P.CutsceneLock = true;
        if (Story != null) { ShowLine(); return; }
        _choosing = true;
        Card().Open("THE LAST LISTENER", "\"Sit. It's a long one.\"\n\n[color=#b08a3a]" + StoryDraft.Tag + "[/color]", new[] { "Listen to all of it", "Tell it short" });
    }

    /// <summary>Stand up mid-story: her place is kept.</summary>
    public void Leave()
    {
        if (!Sitting) return;
        Sitting = false;
        Card().Close();
        Fell();   // she stops; the sigil goes out (lights again if you sit back down)
        if (P != null && IsInstanceValid(P)) P.CutsceneLock = false;
        if (Story != null && !Story.Done && !StoryFlags.Has("labyrinth.draw.keeper"))
        {   // standing up mid-story still carries it (Keeper Fight Looks)
            StoryFlags.Set("draw_listener_left_early");
            StoryFlags.Set("labyrinth.draw.keeper");
            Level.SetState("k_seat.left");
            Beats_().Play("dw_ll_left");
            Finisher?.Invoke();
        }
    }

    void TickSeat()
    {
        var seat = Pieces.FirstOrDefault(p => p.Id == "k_seat");
        if (seat == null) return;
        if (!Sitting) { if (UsePressed && Near(seat.At, seat.Reach)) Sit(); return; }
        if (Card().Choice < 0) return;
        int pick = Card().Choice;
        Card().Close();
        if (_choosing) { _choosing = false; if (pick == 1) { Heard(true); return; } StartStory(); return; }
        if (_standOffered && pick == 1) { Leave(); return; }
        Story.Choose(Story.Options.Count > 0 ? pick : 0);
        ShowLine();
    }

    /// <summary>The seat's story beats (dw_ll_*, story 1a4fcd8): the look before she starts, the coat and the candles a
    /// few lines in, staying to the end or standing up early. Leaving early is allowed (Keeper Fight Looks): her story
    /// counts as carried and draw_listener_left_early is set.</summary>
    public LevelBeats SeatBeats { get; private set; }
    int _linesShown;
    /// <summary>Play one of the arena's story beats (once each; the fight scripts' own events).</summary>
    public bool PlayBeat(string id, string speakerAs = "") => Beats_().Play(id, speakerAs);
    LevelBeats Beats_() { if (SeatBeats == null) { SeatBeats = new LevelBeats { Name = "SeatBeats", Player = () => P }; AddChild(SeatBeats); } return SeatBeats; }

    /// <summary>The Bellwright's beats (ic_bell_*, story 4098ffb) on the bells' own events.</summary>
    void HookBellBeats()
    {
        Ring += _ =>
        {
            Beats_().Play("ic_bell_look");
            if (StoryFlags.Has("comp.kaelin.state=party") || StoryFlags.Has("companion.kaelin.recruited")) Beats_().Play("ic_bell_kaelin", "Kaelin");
        };
        Stagger += () => Beats_().Play("ic_bell_beat");
        Lean += _ => Beats_().Play("ic_bell_next");
        Missed += () => Beats_().Play("ic_bell_miss");
        Finisher += () => { if (Which == "thrum") Beats_().Play("ic_bell_three"); };
    }

    void StartStory()
    {
        Beats_().Play("dw_ll_look");
        _linesShown = 0;
        var errors = new List<string>();
        var data = Dialogue.Load("lab_draw_listener", errors);
        if (data == null || errors.Count > 0) { Heard(true); return; }
        Story = new Dialogue.Session(data, new Dictionary<string, string> { ["speaker"] = "Last Listener" });
        Say("The room leans toward its walls. Hold Use to keep your seat.");
        ShowLine();
    }

    void ShowLine()
    {
        if (Story.Done) { Heard(false); return; }
        _linesShown++;
        if (_linesShown == 4) Beats_().Play("dw_ll_coat");
        if (_linesShown == 7) Beats_().Play("dw_ll_candles");
        var opts = Story.Options;
        Card().Open(Story.Who, "\"" + Story.Line + "\"" + (Story.Data.Draft ? "\n\n[color=#b08a3a]" + StoryDraft.Tag + "[/color]" : ""),
            opts.Count == 0 ? new[] { "Go on", "Stand up" } : opts.Select(o => o.Text).ToArray());
        _standOffered = opts.Count == 0;
    }
    bool _standOffered;

    /// <summary>Tests: the next card choice (0 = go on). "Stand up" leaves.</summary>
    public void Pick(int i)
    {
        Card().Choice = i;
        TickSeat();
    }

    void Heard(bool summary)
    {
        Sitting = false;
        if (P != null && IsInstanceValid(P)) P.CutsceneLock = false;
        StoryFlags.Set("labyrinth.draw.keeper");
        Fell();
        Level.SetState("k_seat.heard");
        if (!summary) Beats_().Play("dw_ll_stay");
        Say(summary ? "She tells it short, and it is still enough. The Listener's story is yours to carry." : "She finishes. You heard it all. The Listener's story is yours to carry.");
        Finisher?.Invoke();
    }
}
