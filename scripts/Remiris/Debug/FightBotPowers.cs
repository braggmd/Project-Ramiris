using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Field;
using Remiris.Levels;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Debugging;

/// <summary>
/// v10 (12/10): the fight bot casts. It holds the powers a player has at that point (--keeper-powers=held: every
/// labyrinth's power up to and including this one; none: steel only; all: every power) and plays the Keepers' power
/// gates as a player reads them:
/// - a standing ward that a held power answers: put that power in the right hand, get in its range, tap a cast at the
///   Keeper (a weaker player only knows the answer to some wards: --fight-bot-skill rolls once per ward);
/// - the Bellwright's bells: a Thrum cast at the ringing bell inside its answer window;
/// - the Linesman's live posts while his ward stands: a cast at the nearest live post (any power), and at the post he
///   mends;
/// The cast is the real one (PolarityCaster: the HandRight press and release), so energy, range and the arena's own
/// cast hook all apply.
/// </summary>
public sealed partial class FightBot
{
    /// <summary>--keeper-powers=held|none|all.</summary>
    public static string PowerMode = "held";
    public readonly HashSet<Polarity> PowersHeld = new();
    public int Casts, WardCasts, BellCasts, PostCasts, WardsKnown, WardsMissed;
    public KeeperArena Arena;
    float _castCd;
    bool _castDown;
    int _wardRoll = -1;
    bool _knowsWard;
    int _bellCast = -1;
    bool _castHooked;
    PlayerController _aimP;
    Vector3 _aimAt, _bossAt;
    static float Flat2(Vector3 a, Vector3 b) => new Vector2(a.X - b.X, a.Z - b.Z).Length();
    Vector3 _bellAt;

    /// <summary>The powers a player holds at labyrinth <paramref name="lab"/> (held), none, or all.</summary>
    public void SetPowersFor(string lab, PlayerController p)
    {
        PowersHeld.Clear();
        int at = System.Array.FindIndex(Labyrinths.All, d => d.Id == lab);
        if (PowerMode == "all") foreach (var d in Labyrinths.All) PowersHeld.Add(d.Power);
        else if (PowerMode != "none") for (int i = 0; i <= at && i < Labyrinths.All.Length; i++) PowersHeld.Add(Labyrinths.All[i].Power);
        EnemyWard.Holds = pol => PowersHeld.Contains(pol);
        if (p?.Caster != null)
        {
            p.Caster.Unlocked.Clear();
            foreach (var pol in PowersHeld) p.Caster.Unlocked.Add(pol);
        }
    }

    /// <summary>Release last frame's cast press (a tap: the cast goes on release).</summary>
    void CastRelease()
    {
        if (_useDown) { Hold(InputActions.Use, false); _useDown = false; }
        _castCd -= (float)(Engine.GetMainLoop() is SceneTree t ? t.Root.GetPhysicsProcessDeltaTime() : 1.0 / 60.0);
        if (_castDown)
        {   // the cast goes on release: keep the aim on the mark through that frame
            if (_aimP != null && GodotObject.IsInstanceValid(_aimP)) _aimP.AimAt(_aimAt);
            // 12/16: a high mark (a bell 6 m up): hold until the reticle is on it, as a player lines up a shot. Released at
            // once, a third of bell casts flew over (the camera's boom was still moving under the aim).
            if (_aimHold > 0 && !ReticleOn(_aimP, _aimAt)) { _aimHold--; return; }
            _aimHold = 0;
            Hold(InputActions.PolarityCast, false); _castDown = false;
            if (_bellCast >= 0 && Arena?.Which == "thrum") _aimTillCast = Constants.FightBotAimTillCastFrames;
        }
        else if (_aimTillCast > 0)
        {   // 12/16: the cast leaves a beat after release (the two-hand window): keep the aim on the mark till it goes
            _aimTillCast--;
            if (_aimP != null && GodotObject.IsInstanceValid(_aimP)) _aimP.AimAt(_aimAt);
        }
    }

    bool CastAt(PlayerController p, Polarity pol, Vector3 at, float dt)
    {
        if (p.Caster == null || !PowersHeld.Contains(pol)) return false;
        float range = Mathf.Min(PolarityCaster.RangeOf(pol), Constants.FightBotCastRange);
        var to = (at - p.GlobalPosition) with { Y = 0f };
        if (!CanCast(p, pol)) return false;   // out of Ramiri: steel until a parry's free cast or a refill
        if (to.Length() > range) { Steer(p, at, range * 0.8f, dt, swing: false); return true; }
        Hold(InputActions.MoveForward, false); Hold(InputActions.HandLeft, false);
        if (_castCd > 0f) return true;
        if (p.Caster.SelectedFor(Hand.Right) != pol) p.Caster.Assign(pol, Hand.Right, true);
        p.AimAt(at + Vector3.Up * 1f); _aimP = p; _aimAt = at + Vector3.Up * 1f;
        Hold(InputActions.PolarityCast, true); _castDown = true;
        _castCd = Constants.FightBotCastGap;
        Casts++;
        return true;
    }

    float _useCd;
    public int Installs, Dry;
    /// <summary>A cast would go: the parry's free cast is ready, or the pool and the power's magazine hold a tap. An empty
    /// magazine is swapped for a fresh one (Use), as a player does.</summary>
    bool CanCast(PlayerController p, Polarity pol)
    {
        if (EnemyWard.FreeCastReady) return true;
        if (p.Energy == null) return false;
        if (p.Energy.CanSpend(pol, Constants.PolarityBaseCost[pol] * 0.5f)) return true;
        _useCd -= 1f / 60f;
        if (p.Energy.LastFail.Contains("magazine") && _useCd <= 0f) { Hold(InputActions.Use, true); _useDown = true; _useCd = 1f; Installs++; }
        else Dry++;
        return false;
    }
    bool _useDown;
    int _aimHold, _aimTillCast, _seenRing = -1;
    float _ringT, _bellPressT;
    string _bellWhy = "";
    bool _slipsBell, _backsOut;
    Remiris.Levels.KeeperArena _missArena;
    static bool ReticleOn(PlayerController p, Vector3 mark)
    {
        var cam = p?.Cam?.Camera;
        if (cam == null || !GodotObject.IsInstanceValid(cam)) return true;
        var from = cam.GlobalPosition; var dir = -cam.GlobalBasis.Z;
        float along = (mark - from).Dot(dir);
        if (along <= 0f) return false;
        return (from + dir * along).DistanceTo(mark) <= Constants.FightBotReticleSlack;
    }

    /// <summary>Right under a bell the view can't tip up far enough to put the reticle on it: step back out from under it.</summary>
    void StepOutFrom(PlayerController p, Vector3 bellAt, float dt)
    {
        var flat = (p.GlobalPosition - bellAt) with { Y = 0f };
        bool capped = p.Cam != null && p.Cam.Pitch >= p.Cam.MaxPitch - 0.02f;
        if (!capped && flat.Length() >= Constants.FightBotBellStand * 0.6f) return;
        // 12/31: walk backwards with the eyes on the bell. Turning to walk out fought with the aim, and the bot stood under it.
        Hold(InputActions.MoveForward, false); Hold(InputActions.MoveBack, true); _backsOut = true;
    }

    /// <summary>12/16: in the story the bot meets the Keepers in their labyrinths, not a built hall: it uses the powers the player
    /// really holds and finds the boss's own arena (the Bellwright's bells), so it answers bells there as in the keeper run.</summary>
    void StoryKeeper(PlayerController p, EnemyAI boss)
    {
        // the bot is carried through a labyrinth to its Keeper, past the source a player walks through (the singing tree,
        // the pylon): take that source's gift, as the walk would have given it
        if (boss.HasMeta("boss") && Remiris.Story.Labyrinths.Gating && Arena != null && GodotObject.IsInstanceValid(Arena)
            && Remiris.Story.Labyrinths.All.FirstOrDefault(d => d.Id == Arena.Which) is { } lab && !Remiris.Core.StoryFlags.Has("power." + lab.Id))
        {
            Remiris.Core.StoryFlags.Set("power." + lab.Id);
            Note($"  took the {lab.Id} source's gift on the way to its Keeper (the bot skips the walk)");
        }
        if (p.Caster != null)
        {
            var held = p.Caster.Unlocked.Where(Remiris.Story.Labyrinths.Holds).ToList();   // the story's sealed powers refuse to cast
            if (!PowersHeld.SetEquals(held)) { PowersHeld.Clear(); foreach (var pol in held) PowersHeld.Add(pol); }
        }
        if (_arenaFor == boss && (_noArena || Arena != null && GodotObject.IsInstanceValid(Arena))) return;   // 12/31: a priest has no Keeper arena, and the whole tree was searched for one twice a frame
        _arenaFor = boss; Arena = null;
        for (Node n = boss.GetParent(); n != null; n = n.GetParent())
            if (n is Remiris.Levels.Blockout b && b.Arena != null) { Arena = b.Arena; break; }
        if (Arena == null)   // the story may spawn its boss outside the level: the nearest Keeper arena (once per boss)
            Arena = boss.GetTree().Root.FindChildren("*", "", true, false).OfType<KeeperArena>()
                .Where(a => a.Pieces.Any(x => x.At.DistanceTo(boss.GlobalPosition) < Constants.FightBotArenaFind))
                .OrderBy(a => a.Pieces.Min(x => x.At.DistanceTo(boss.GlobalPosition))).FirstOrDefault();
        _noArena = Arena == null;
        if (Trace) Note($"  story Keeper {boss.Def.Id}: arena {(Arena == null ? "none" : Arena.Which)}, powers {string.Join("/", PowersHeld)}");
    }
    EnemyAI _arenaFor; bool _noArena;

    /// <summary>One frame of power play. True when it used the frame (moving to cast, or casting).</summary>
    bool PowerTick(PlayerController p, EnemyAI boss, float dt)
    {
        if (KeeperQueue == null && boss != null) { StoryKeeper(p, boss); StoryKeeper(p, boss); }   // twice: the arena first found, then its source
        if (_backsOut) { _backsOut = false; Hold(InputActions.MoveBack, false); }
        if (PowersHeld.Count == 0 || boss == null) return false;
        var runner = boss.GetNodeOrNull<BossRunner>("BossRunner");
        _bossAt = boss.GlobalPosition;
        var ward = runner?.Ward;

        // the Bellwright's bells: Thrum on the ringing bell
        if (_aimTillCast > 0) { Hold(InputActions.MoveForward, false); Hold(InputActions.HandLeft, false); p.AimAt(_aimAt); return true; }
        if (Arena != null && GodotObject.IsInstanceValid(Arena) && Arena.Which == "thrum" && PowersHeld.Contains(Polarity.Resonant))
        {
            int bell = Arena.Ringing;
            if (Trace && _missArena != Arena) { _missArena = Arena; var a = Arena; a.Missed += () => { var q = _aimP != null && GodotObject.IsInstanceValid(_aimP) ? _aimP : null; Note($"  bell missed: {(_slipsBell ? "slipped" : "tried")}, why {_bellWhy}, dodge frames {_dodgeFrames}, cast cd {_castCd:0.00}, ramiri {q?.Energy?.Energy:0}, cast {_bellCast}, pitch {q?.Cam?.Pitch:0.00}, to bell {(q == null ? -1f : Flat2(q.GlobalPosition, _bellAt)):0.0}"); }; }
            _bellWhy = bell < 0 ? "not ringing at tick" : bell == _bellCast ? "cast already" : _castCd > 0f ? "cast cooling" : !CanCast(p, Polarity.Resonant) ? "no ramiri" : "lining up";
            if (bell != _seenRing) { _seenRing = bell; if (bell >= 0) { _ringT = RunSeconds; _slipsBell = _rng.Randf() > Skill; } }   // 12/31: one roll a ring. It rolled again every frame spent lining up, so a good player missed half the bells.
            if (bell >= 0 && bell != _bellCast)
            {
                var piece = Arena.Pieces.Where(x => x.Kind == "bell").ElementAtOrDefault(bell);
                if (piece != null && _castCd <= 0f && CanCast(p, Polarity.Resonant))
                {
                    if (_slipsBell) { _bellCast = bell; Missed++; return false; }
                    p.Caster.Assign(Polarity.Resonant, Hand.Right, true);
                    if (!_castHooked) { _castHooked = true; p.Caster.OnCast += (pol, _, end, _, _) => { _aimTillCast = 0; if (Trace && Arena?.Which == "thrum") Note($"  cast {pol} eye {p.Caster.LastEyeDir.Snapped(0.01f)} cam {(-p.Cam.Camera.GlobalBasis.Z).Snapped(0.01f)} camAt {p.Cam.Camera.GlobalPosition.Snapped(0.1f)} rings {Arena.Ringing} t+ring {RunSeconds - _ringT:0.00} t+press {RunSeconds - _bellPressT:0.00} want {_bellCast} end {end.Snapped(0.1f)} bell {(_bellAt).Snapped(0.1f)} xz {Flat2(end, _bellAt):0.0} dy {end.Y - _bellAt.Y:0.0} player {_aimP?.GlobalPosition.Snapped(0.1f)} boss {_bossAt.Snapped(0.1f)}"); }; }
                    _bellAt = piece.At;
                    // 12/16: let go of the lock first. Locked on the Bellwright, every cast after the first ended on him, not on the bell.
                    if (p.Lock != null) { p.Lock.Targets.Clear(); p.Lock.Release("fight bot: a bell to answer"); }
                    var mid = piece.At + Vector3.Up * Constants.BellAimUp;   // the bell's middle; its spot is the bottom of the box, so rays aimed there grazed under it
                    p.AimAt(mid); _aimP = p; _aimAt = mid;
                    // line up first, as a player does: no press until the reticle sits on the bell. Right under it the
                    // camera can't look that high, so step back out first.
                    if (!ReticleOn(p, mid)) { StepOutFrom(p, piece.At, dt); return true; }
                    _aimHold = Constants.FightBotHighAimFrames;
                    Hold(InputActions.PolarityCast, true); _castDown = true; _castCd = Constants.FightBotCastGap;
                    Casts++; BellCasts++; _bellCast = bell; _bellPressT = RunSeconds;
                    return true;
                }
            }
            if (bell < 0) _bellCast = -1;
            // the bell about to ring leans back half a beat first: line up on it then, as a player reading the lean does
            if (bell < 0 && Arena.Leaning >= 0 && CanCast(p, Polarity.Resonant))
            {
                var next = Arena.Pieces.Where(x => x.Kind == "bell").ElementAtOrDefault(Arena.Leaning);
                if (next != null)
                {
                    if (p.Lock != null && p.Lock.Targets.Count > 0) { p.Lock.Targets.Clear(); p.Lock.Release("fight bot: a bell leans"); }
                    Hold(InputActions.MoveForward, false); Hold(InputActions.HandLeft, false);
                    _bellAt = next.At;
                    p.AimAt(next.At + Vector3.Up * Constants.BellAimUp);
                    if (!ReticleOn(p, next.At + Vector3.Up * Constants.BellAimUp)) StepOutFrom(p, next.At, dt);
                    return true;
                }
            }
            // between rings: stand off outside his toll ring (he never moves); go in while he is stunned
            bool stunned = Remiris.World.StatusHost.FindOn(boss)?.Has(Remiris.World.StatusIds.Stunned) ?? false;
            if (!stunned)
            {
                // on the side of the bell his next single toll rings (they go round in order), so nothing stands between
                var bells = Arena.Pieces.Where(x => x.Kind == "bell").ToList();
                int next = bells.Count > 0 && runner?.Moves != null ? (runner.Moves.Tolls + 1) % bells.Count : -1;
                var off = next >= 0 ? (bells[next].At - boss.GlobalPosition) with { Y = 0f } : (p.GlobalPosition - boss.GlobalPosition) with { Y = 0f };
                if (off.LengthSquared() < 0.01f) off = Vector3.Back;
                // 12/16: inside his toll reach (or he never rings), but a quarter turn off the bell's own line. Casts from
                // 3-6 m rang the bell; from right under it or 7 m and more they missed (40% of the expert's casts).
                var stand = boss.GlobalPosition + off.Normalized().Rotated(Vector3.Up, Mathf.DegToRad(Constants.FightBotBellOffDeg)) * Constants.FightBotBellStand;
                Steer(p, stand, 0.8f, dt, swing: false);
                return true;
            }
        }

        // the Linesman's posts feed a worn ward: with no answer in hand, cut them (the post he mends first)
        bool answerHeld = ward is { Up: true } && !ward.BladeOnlyNow && PowersHeld.Any(ward.Answered);
        if (Arena != null && GodotObject.IsInstanceValid(Arena) && Arena.Which == "volt" && ward is { Up: true } && !answerHeld && ward.Integrity < 1f)
        {
            int post = Arena.Mending >= 0 ? Arena.Mending
                : Enumerable.Range(0, Arena.Switches.Count).Where(i => Arena.Switches[i] == KeeperArena.Hold.Boss)
                    .OrderBy(i => Arena.SwitchAt(i).DistanceSquaredTo(p.GlobalPosition)).DefaultIfEmpty(-1).First();
            if (post >= 0)
            {
                var pol = PowersHeld.Contains(Polarity.Electrostatic) ? Polarity.Electrostatic : PowersHeld.First();
                int before = Casts;
                bool used = CastAt(p, pol, Arena.SwitchAt(post) + Vector3.Up * 1.5f, dt);
                if (Casts > before) PostCasts++;
                return used;
            }
        }

        // a ward a held power answers
        if (ward is { Up: true } && !ward.BladeOnlyNow)
        {
            int key = ward.Reforms * 100 + (int)ward.Power;
            if (key != _wardRoll)
            {   // a new ward: does this player know what breaks it?
                _wardRoll = key;
                _knowsWard = _rng.Randf() <= Skill;
                if (_knowsWard) WardsKnown++; else WardsMissed++;
            }
            if (!_knowsWard) return false;
            var answer = PowersHeld.Where(ward.Answered).Cast<Polarity?>().FirstOrDefault();
            if (answer == null) return false;
            int before = Casts;
            bool used = CastAt(p, answer.Value, boss.GlobalPosition, dt);
            if (Casts > before) WardCasts++;
            return used;
        }
        return false;
    }
}
