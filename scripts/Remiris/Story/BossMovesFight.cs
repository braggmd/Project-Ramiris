using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Story;

/// <summary>
/// v9 combat round 2 [DRAFT - Claude, PROTOTYPE numbers]: boss fights built around posture, weave arts and the arena.
/// - A posture break stops the boss's current move (it reels, frozen out of its kit, for the break) and, where the file
///   says postureBreaksWard, cracks the ward: steel and parries are a real way through.
/// - Arena ground: a ring of grass and planks painted at the start, so fire spreads where it fights.
/// - Move kinds: slam_fire sets the ground where it lands burning; drink_fire puts out burning ground near it, each cell
///   mending its ward and posture (douse or freeze the fire first); relight relights dark braziers; rush is a charge
///   along a line that hits only if the player is on that line, and leaves fire behind.
/// </summary>
public partial class BossMoves
{
    public float WindupLeft => Now == Step.Windup ? _t : 0f;
    public int Interrupts { get; private set; }
    public int CellsDrunk { get; private set; }
    public int RushHits { get; private set; }
    public int PaintedCells { get; private set; }
    bool _wasBroken;
    Vector3 _rushFrom, _rushTo, _rushAim;

    /// <summary>A rush tracks the player until its last RushLockSeconds of windup, then its line is fixed: step off it.</summary>
    void WindupTick()
    {
        if (Current == null || _p == null) return;
        Body.BossPeril = Data.PerilOf(Current.Id);
        Body.BossUnblockable = Current.Unblockable;   // playtest r2 R1: an unblockable move with no peril kind still shows the perilous tell
        Body.BossTellLeft = _t; Body.BossTellTotal = Current.Windup * Remiris.Core.CombatAssists.LeadMult;
        if (Current.Kind is not ("rush" or "gap_close" or "lance" or "copy_cast" or "copy" or "crown" or "pattern" or "spray" or "stampede" or "bolt" or "sky_tear")) return;   // sky_tear: the crack draws where you were late in the windup
        if (_t > Constants.BossRushLockSeconds) _rushAim = _p.GlobalPosition;
    }

    bool _quarterSaid, _downSaid;
    int _stageSaid;
    /// <summary>Keeper lines: phase_2 / phase_3 when the ward turns, last_quarter under a quarter of its health, player_down.</summary>
    void VoiceTick()
    {
        if (Now is Step.Idle or Step.Recover && Body.BossPeril != Remiris.AI.Peril.None) Body.BossPeril = Remiris.AI.Peril.None;
        if (Now is not Step.Windup) { Body.BossUnblockable = false; Body.BossTellLeft = 0f; }
        ArenaTick();
        KeeperTick((float)GetPhysicsProcessDeltaTime());
        CelTick((float)GetPhysicsProcessDeltaTime());   // the Celestial's tiers 2 and 3 (BossMovesCelestial.cs)
        DuelTick((float)GetPhysicsProcessDeltaTime());
        PriestTick();
        ArenaTick((float)GetPhysicsProcessDeltaTime());   // v9 round 6 (BossMovesArena.cs)
        if (CombatBarks.BossOf(Body) is string bossKey) { BossVoiceTick(bossKey, (float)GetPhysicsProcessDeltaTime()); return; }   // priests and Cassius (BossMovesVoice.cs)
        var key = CombatBarks.KeeperOf(Body);
        if (key == null) return;
        KeeperBarkTick(key);   // the move and ward lines (BossMovesKeeperBarks.cs)
        if (Stage > _stageSaid && Stage <= 2) { _stageSaid = Stage; CombatBarks.Keeper(key, Stage == 1 ? "phase_2" : "phase_3", Body); }
        if (!_quarterSaid && Body.Health.Current < Body.Health.MaxHealth * 0.25f) _quarterSaid = CombatBarks.Keeper(key, "last_quarter", Body) || _quarterSaid;
        bool down = _p != null && IsInstanceValid(_p) && (_p.Health.IsDead || _p.Health.Current <= 0f);
        if (down && !_downSaid) _downSaid = CombatBarks.Keeper(key, "player_down", Body);
        else if (!down) _downSaid = false;
    }

    void ArenaSetup()
    {
        if (Data.WalksFire) Body.AddToGroup("fire_walker");   // burning ground does not set it alight (a Pyre cast still does)
        if (!Body.IsInsideTree()) return;
        if (Data.ArenaGround.Length == 0) return;
        var s = Data.ArenaGround == "planks" ? Surface.Planks : Surface.Grass;
        float r = Data.ArenaGroundRing;
        if (r <= 0f) return;
        PaintedCells += ElementWorld.Paint(Body.GlobalPosition, new Vector2(r * 2f, r * 2f), s, false);
    }

    /// <summary>True while the boss is posture-broken: the move in hand is dropped and nothing new starts.</summary>
    bool PostureHold()
    {
        bool broken = Body.PostureBroken;
        if (broken && !_wasBroken)
        {
            if (Now is Step.Windup or Step.Active) { Interrupts++; LastTell = "staggered out of " + Current?.Name; }
            Now = Step.Idle; Current = null; Body.Freeze_(false);
            if (Data.PostureBreaksWard && Ward is { Up: true }) Ward.Break("posture");
        }
        _wasBroken = broken;
        return broken;
    }

    /// <summary>12/31: seconds a boss still reels from a broken ward. The boss files always asked for it (staggerSeconds), but the moves ran on
    /// through it, so a broken ward bought nothing. Everyone with a boss file but Wade, whose fight was tuned as it is.</summary>
    public float ReelLeft { get; private set; }
    /// <summary>False only in a bot's comparison run (--ward-reel=off).</summary>
    public static readonly bool WardsReel = !OS.GetCmdlineUserArgs().Contains("--ward-reel=off");
    void WardReel()
    {
        if (Data.StaggerSeconds <= 0f || Data.Kind == "army" || !WardsReel) return;
        if (Now is Step.Windup or Step.Active) { Interrupts++; LastTell = "staggered out of " + Current?.Name; }
        Now = Step.Idle; Current = null; Body.Freeze_(false); ReelLeft = Data.StaggerSeconds; _secondToll = -1f;   // 01/01: the second ring of a double toll still hit while he reeled
    }

    void ActiveTick(float d)
    {
        if (Current != null && Current.Kind is "seal" or "well") PullTick(d);
        CelActive(d);   // the Celestial's tiers 2 and 3 (BossMovesCelestial.cs)
        if (Current?.Kind is not ("rush" or "gap_close" or "stampede") || Current.Active <= 0f) return;
        float k = Mathf.Clamp(1f - (_t - d) / Current.Active, 0f, 1f);
        var at = _rushFrom.Lerp(_rushTo, k);
        Body.GlobalPosition = new Vector3(at.X, Body.GlobalPosition.Y, at.Z); Body.RushCalm = Constants.RushCalmSeconds;
        if (Current.Kind == "rush" && Mathf.PosMod(_t * 10f, 1f) < 0.5f) ElementWorld.ApplyElementAt(Body.GlobalPosition, Polarity.Thermal, 1f, 0.8f, Body);
        if (Current.Kind == "stampede" && Mathf.PosMod(_t * 10f, 1f) < 0.5f) ElementWorld.ApplyElementAt(Body.GlobalPosition, Polarity.Electrostatic, 1f, 1.2f, Body);   // the Thunderhoof leaves charged ground
    }

    /// <summary>The move's effect on the world, at the moment it lands. True = a rush that missed the player.</summary>
    bool LandEffect()
    {
        var me = Body.GlobalPosition;
        ArenaMove(Current.Id);   // v9 round 6: the arena's side of the move (BossMovesArena.cs)
        if (CelLand(me, out var celMiss)) return celMiss;   // the Celestial's tiers 2 and 3 (BossMovesCelestial.cs)
        switch (Current.Kind)
        {
            case "slam_fire":
            {
                var f = Body.Forward; f.Y = 0f;
                var at = me + (f.LengthSquared() > 0.01f ? f.Normalized() : Vector3.Forward) * Mathf.Min(2f, Current.Range * 0.6f);
                ElementWorld.ApplyElementAt(at, Polarity.Thermal, 1.2f, Constants.BossSlamFireRadius, Body);
                return false;
            }
            case "drink_fire":
            {
                var cells = ElementWorld.Grid.All.Where(c => c.Burning && c.Center.DistanceTo(me) <= Constants.BossDrinkRadius).ToList();
                foreach (var c in cells) ElementWorld.ApplyStimulusAt(c.Center, Stimulus.Cold, 1f, ElementTuning.Cell * 0.45f, Body);
                int n = cells.Count(c => !c.Burning);
                CellsDrunk += n;
                if (n > 0)
                {
                    Ward?.Feed(n * Constants.BossDrinkWardPerCell);
                    Body.HealPosture(n * Constants.BossDrinkPosturePerCell);
                    Remiris.Audio.AudioHooks.Play("sting_chase", me);
                }
                return false;
            }
            case "relight":
            {
                var runner = Body.GetNodeOrNull<BossRunner>("BossRunner");
                if (runner != null) foreach (var b in runner.Braziers.Where(b => IsInstanceValid(b) && !b.Lit)) b.Set(true);
                return false;
            }
            case "pull": return Pull(me);
            case "sore": SoreBurst(me); return false;
            case "wave": StartWave(me); _landHandled = true; return false;
            case "toll": return Toll(me, false);
            case "double_toll": return Toll(me, true);
            case "silence": SilentLeft = Constants.BellSilenceSeconds; LastTell = ""; return false;
            case "shadow_step": return ShadowStep();
            case "crown":   // a ring of the old crown's gold over where the player stood late in the windup: leave it
                if (_p.GlobalPosition.DistanceTo(_rushAim) > Constants.ShadowCrownRadius) return true;
                _p.Health.Damage(Current.Damage * Remiris.Systems.DifficultyRows.FoeDamageMult(!_p.ChildMode) * HitMult(), Body);
                _p.Stagger(Constants.BossUnblockableStagger, Vector3.Zero);
                _landHandled = true;
                return false;
            case "copy": CopiedPower = MostUsed(); return CopyCast();
            case "eclipse": EclipseLeft = Constants.ShadowEclipseSeconds; _safeAt = null; LastTell = "the light goes out"; return false;
            case "mirror": return Mirror();
            case "lance": return Lance(me);
            case "copy_cast": return CopyCast();
            case "veil":
                ElementWorld.ApplyElementAt(me, Polarity.Kinetic, 1.2f, Current.Range + 1f, Body);
                return false;
            case "whip": return Whip(me);
            case "teleport": return ArcJump();
            case "mend": return Mend();
            case "surge": return Surge();
            case "heal": Stitch(); return false;
            case "spray":
                ElementWorld.Paint(_rushAim, new Vector2(Constants.PriestSprayRadius * 2f, Constants.PriestSprayRadius * 2f), Surface.Sludge, false);
                return _p.GlobalPosition.DistanceTo(_rushAim) > Constants.PriestSprayRadius;
            case "guard": GuardLeft = Constants.WadeGuardSeconds; _followCleave = true; LastTell = "iron guard"; return false;
            case "summon": if (Data.Summons.ContainsKey(Current.Id)) Summon(); else RaiseRows(); return false;
            case "well": case "seal": return false;   // the pull runs through the active time (PullTick)
            case "pattern": return PriestCraft(me);
            case "buff": MantleOn = true; Body.ReelOverride = Data.MantleReel > 0f ? Data.MantleReel : Body.ReelOverride; LastTell = "the mantle opens"; return false;
            case "bolt":   // v9 round 6: the Thunderhoof calls lightning onto where the player stood late in the windup
                ElementWorld.ApplyElementAt(_rushAim, Polarity.Electrostatic, 1.2f, Constants.ThunderhoofBoltRadius, Body);
                BoltAt = _rushAim; Bolts++;
                if (_p.Invulnerable || _p.GlobalPosition.DistanceTo(_rushAim) > Constants.ThunderhoofBoltRadius) return true;
                _p.Health.Damage(Current.Damage * Remiris.Systems.DifficultyRows.FoeDamageMult(!_p.ChildMode) * HitMult(), Body);
                _p.Stagger(Constants.BossUnblockableStagger, Vector3.Zero);
                _landHandled = true;
                return false;
            case "stampede":   // the rush line, aimed at the last lightning strike when there is one (it runs toward lightning)
                if (BoltAt is { } bolt) { _rushAim = bolt; BoltAt = null; }
                goto case "rush";
            case "rush":
            case "gap_close":
            {
                if (SlidePast()) return true;   // v9 round 6: ice under the charge (Wade)
                var to = _rushAim - me; to.Y = 0f;
                var dir = to.LengthSquared() > 0.01f ? to.Normalized() : Vector3.Forward;
                float len = Mathf.Min(Current.Range, to.Length() + 1.5f);
                _rushFrom = me; _rushTo = me + dir * len;
                // hit only if the player stands on the charge line now (a dodge in the windup's last beat, or a step aside)
                var rel = _p.GlobalPosition - me; rel.Y = 0f;
                float along = rel.Dot(dir), off = (rel - dir * along).Length();
                bool onLine = along >= -0.5f && along <= len + 0.5f && off <= Constants.BossRushWidth;
                if (onLine && !_p.Invulnerable) RushHits++;
                if (onLine && Current.Kind == "gap_close") _rushTo = me + dir * Mathf.Clamp(along - Constants.GapCloseShort - Body.Def.Radius, 0f, len);   // a step and a thrust stops at a blade's length
                return !onLine;
            }
        }
        return false;
    }

    // ------------------------------------------------------------------ the Rime Bride and the Linesman (v9 combat round 3)
    bool _landHandled;
    /// <summary>The Thunderhoof's last lightning strike: its next stampede runs at it.</summary>
    public Vector3? BoltAt;
    public int Bolts { get; private set; }
    public int Echoes { get; private set; }
    public int EchoRepeats { get; private set; }
    public bool LastEchoUnblockable { get; private set; }
    public int WhipIced { get; private set; }
    public int Mends { get; private set; }
    public int Jumps { get; private set; }
    public int SurgeHits { get; private set; }
    public int SurgeSafe { get; private set; }
    public Polarity CopiedPower { get; private set; } = Polarity.Kinetic;
    readonly List<string> _strings = new();   // the player's finished strings, as step sequences
    readonly List<string> _open = new();
    int _swingsSeen = -1;
    /// <summary>The Linesman's posts, set by the level (Levels/LinesmanFight.cs): each post's place and whether it is live
    /// (his), in ring order, and a call that starts a mend.</summary>
    public System.Func<IReadOnlyList<(Vector3 at, bool live)>> Posts;
    public System.Action MendHook;
    bool _castHooked;

    readonly HashSet<Remiris.Field.PolarityCaster> _castersSeen = new();
    void HookCasts()
    {
        if (_castHooked && !Remiris.Coop.CoopWorld.TwoIn(GetTree())) return;
        foreach (var s in Remiris.Coop.CoopWorld.Seats(GetTree(), _p))   // v9 co-op: she keeps either player's cast
        {
            if (s?.Caster == null || !_castersSeen.Add(s.Caster)) continue;
            s.Caster.HearCasts(this, (pol, _, _, _, _) => { if (IsInstanceValid(this)) { SeeCast(pol); EclipseCast(pol); CelCast(pol); } });
            s.Combat?.HearWeaves(this, pol => { if (IsInstanceValid(this)) CelCast(pol); });   // a mote is put out by its power in the blade as well
        }
        _castHooked = _castersSeen.Count > 0;
    }

    /// <summary>Watches the player's strings, for the Rime Bride's echo.</summary>
    void ArenaTick()
    {
        HookCasts();
        var c = _p?.Combat;
        if (c != null)
        {
            if (_swingsSeen < 0) _swingsSeen = c.SwingsStarted;
            if (c.SwingsStarted > _swingsSeen)
            {
                _swingsSeen = c.SwingsStarted;
                string step = c.CurrentWeave is Polarity w ? "weave:" + w : c.LastStepName;
                _open.Add(step);
                if (c.CurrentStep.Finisher || _open.Count >= 6) { _strings.Add(string.Join(">", _open)); _open.Clear(); if (_strings.Count > 8) _strings.RemoveAt(0); }
            }
            else if (c.Phase == CombatPhase.Idle && _open.Count > 0 && c.SinceSwingEnd > 1.2f) { _strings.Add(string.Join(">", _open)); _open.Clear(); }
        }
    }

    /// <summary>The player cast a power: her lantern keeps it for the copy cast.</summary>
    public void SeeCast(Polarity pol) => CopiedPower = pol;

    /// <summary>How many times in a row the player has thrown the same string (1 = no repeat).</summary>
    public int Repeats()
    {
        if (_strings.Count == 0) return 0;
        string last = _strings[^1];
        int n = 0;
        for (int i = _strings.Count - 1; i >= 0 && _strings[i] == last; i--) n++;
        return n;
    }

    /// <summary>The Rime Bride's double throws the player's last string back one beat late. A varied fighter meets a weak,
    /// blockable echo; the same string twice in a row comes back unblockable and harder.</summary>
    bool Mirror()
    {
        Echoes++;
        int reps = Repeats();
        EchoRepeats = reps;
        LastEchoUnblockable = reps >= Constants.BrideEchoUnblockableRepeats;
        LastTell = $"Echo: {(_strings.Count > 0 ? _strings[^1].Split('>')[0] : "a step")}";
        float dist = Body.GlobalPosition.DistanceTo(_p.GlobalPosition);
        if (dist > Mathf.Max(Current.Range, Constants.BossMoveMinRange)) return true;
        float dmg = (Current.Damage + Constants.BrideEchoDamagePerRepeat * Mathf.Max(0, reps - 1)) * Remiris.Systems.DifficultyRows.FoeDamageMult(!_p.ChildMode);
        var to = _p.GlobalPosition - Body.GlobalPosition; to.Y = 0f;
        var knock = (to.LengthSquared() > 0.01f ? to.Normalized() : Vector3.Forward) * Constants.BossMoveKnockback;
        if (LastEchoUnblockable)
        {
            if (_p.Invulnerable) return true;
            _p.Health.Damage(dmg, Body); _p.Stagger(Constants.BossUnblockableStagger, knock);
        }
        else _p.TakeHit(dmg, knock, Body);
        _landHandled = true;
        return false;
    }

    /// <summary>A lance along a line fixed late in the windup; the ground along it freezes.</summary>
    bool Lance(Vector3 me)
    {
        var to = _rushAim - me; to.Y = 0f;
        var dir = to.LengthSquared() > 0.01f ? to.Normalized() : Vector3.Forward;
        for (float s = 1f; s <= Current.Range; s += 1f) ElementWorld.ApplyElementAt(me + dir * s, Polarity.Kinetic, 1f, 0.8f, Body);
        var rel = _p.GlobalPosition - me; rel.Y = 0f;
        float along = rel.Dot(dir), off = (rel - dir * along).Length();
        return !(along >= -0.5f && along <= Current.Range + 0.5f && off <= Constants.BossRushWidth);
    }

    /// <summary>She casts the player's own last power back at where they stood when her lantern showed it.</summary>
    bool CopyCast()
    {
        ElementWorld.ApplyElementAt(_rushAim, CopiedPower, 1.2f, Constants.BrideCopyRadius, Body);
        LastTell = "your own " + Remiris.Story.Affinity.Name(CopiedPower);
        return _p.GlobalPosition.DistanceTo(_rushAim) > Constants.BrideCopyRadius;
    }

    /// <summary>The Linesman's whip. Ice under the player stops it dead (the wet-ground reach is the level's, LinesmanFight).</summary>
    bool Whip(Vector3 me)
    {
        if (ElementWorld.CellAt(_p.GlobalPosition) is { Now: Surface.Ice }) { WhipIced++; LastTell = "the ice drinks the line"; return true; }
        return false;
    }

    /// <summary>He jumps to the live post nearest the player and strikes as he lands. With every post dark he cannot jump.</summary>
    bool ArcJump()
    {
        var live = Posts?.Invoke().Where(x => x.live).ToList();
        if (live is { Count: > 0 })
        {
            var post = live.OrderBy(x => x.at.DistanceTo(_p.GlobalPosition)).First().at;
            var off = _p.GlobalPosition - post; off.Y = 0f;
            var land = post + (off.LengthSquared() > 0.01f ? off.Normalized() : Vector3.Forward) * 1.2f;
            Jumps++;
            Body.GlobalPosition = new Vector3(land.X, Body.GlobalPosition.Y, land.Z);
        }
        float dist = Body.GlobalPosition.DistanceTo(_p.GlobalPosition);
        if (dist > Constants.LinesmanJumpStrike) return true;
        var to = _p.GlobalPosition - Body.GlobalPosition; to.Y = 0f;
        _p.TakeHit(Current.Damage * Blow * Remiris.Systems.DifficultyRows.FoeDamageMult(!_p.ChildMode), (to.LengthSquared() > 0.01f ? to.Normalized() : Vector3.Forward) * Constants.BossMoveKnockback, Body);
        _landHandled = true;
        return false;
    }

    /// <summary>He reaches for a cut post: the level starts the mend (any hit on that post stops it).</summary>
    bool Mend()
    {
        if (MendHook != null) { MendHook(); Mends++; LastTell = "he reaches for a post"; }
        return false;
    }

    /// <summary>Every live post arcs to its neighbours round the ring: only the rails between two live posts hurt. Cut posts
    /// to make a gap and stand in it.</summary>
    bool Surge()
    {
        var posts = Posts?.Invoke() ?? new List<(Vector3 at, bool live)>();
        var me = _p.GlobalPosition; me.Y = 0f;
        bool onRail = false;
        for (int i = 0; i < posts.Count && !onRail; i++)
        {
            var a = posts[i]; var b = posts[(i + 1) % posts.Count];
            if (!a.live || !b.live) continue;
            var pa = a.at; pa.Y = 0f; var pb = b.at; pb.Y = 0f;
            var ab = pb - pa; float t = Mathf.Clamp((me - pa).Dot(ab) / Mathf.Max(0.01f, ab.LengthSquared()), 0f, 1f);
            if ((pa + ab * t).DistanceTo(me) <= Constants.LinesmanRailWidth) onRail = true;
        }
        if (onRail && !_p.Invulnerable) SurgeHits++; else SurgeSafe++;
        return !onRail;
    }

    // ------------------------------------------------------------------ Drowned Mercy, Bellwright, King's Shadow (v9 combat round 4)
    /// <summary>Seconds she stays calm and starts nothing (a cleansed basin, Drowned Mercy).</summary>
    public float CalmLeft { get; private set; }
    /// <summary>Set by the level: true while the arena holds the boss (e.g. a bell stagger). Checked before each new move.</summary>
    public System.Func<bool> HeldByArena;
    public float SilentLeft { get; private set; }
    public bool Silenced => SilentLeft > 0f;
    public float EclipseLeft { get; private set; }
    public bool NeverKills => Data.Id == "keeper_drowned_mercy";
    public int Pulls { get; private set; }
    public int SoreBursts { get; private set; }
    public int WaveHits { get; private set; }
    public int WaveJumped { get; private set; }
    public int Tolls { get; private set; }
    public int ShadowSteps { get; private set; }
    public System.Action<int[]> TollHook;   // the Bellwright's level: ring this bell pattern
    Vector3? _safeAt;
    Vector3 _pullDir;
    float _pullLeft;
    public float WaveRadius => _waveR;
    float _waveR = -1f, _secondToll = -1f;
    Vector3 _waveFrom;
    bool _waveHit;

    public void Calm(float seconds) => CalmLeft = seconds;
    bool Calmed() => CalmLeft > 0f || (HeldByArena?.Invoke() ?? false);
    /// <summary>x every blow of the boss's own moves; a fight sets it to soften its Keeper (LinesmanFight).</summary>
    public float Blow = 1f;
    float HitMult() => EclipseLeft > 0f && !(_safeAt is Vector3 s && s.DistanceTo(_p.GlobalPosition) <= Constants.ShadowSafeRadius) ? Constants.ShadowEclipseHitMult * Blow : Blow;

    void KeeperTick(float d)
    {
        if (CalmLeft > 0f) CalmLeft -= d;
        if (_pullLeft > 0f && _p != null) { _pullLeft -= d; _p.GlobalPosition += _pullDir * d; }
        if (SilentLeft > 0f) { SilentLeft -= d; LastTell = ""; }
        if (EclipseLeft > 0f) EclipseLeft -= d;
        if (_waveR >= 0f) WaveTick(d);
        if (_secondToll >= 0f && (_secondToll -= d) < 0f) TollHit(Body.GlobalPosition, Constants.BellDoubleTollRange, true);
    }

    /// <summary>The player cast: in an eclipse, Dawnlight or Pyre lights a safe circle where they stand.</summary>
    public void EclipseCast(Polarity pol)
    {
        if (EclipseLeft > 0f && pol is Polarity.Luminous or Polarity.Thermal && _p != null) { _safeAt = _p.GlobalPosition; LastTell = "a well of light"; }
    }

    /// <summary>Undertow: the water drags the player toward her, and the sweep follows.</summary>
    bool Pull(Vector3 me)
    {
        float dist = me.DistanceTo(_p.GlobalPosition);
        if (dist > Current.Range || _p.Invulnerable) return true;
        var to = me - _p.GlobalPosition; to.Y = 0f;
        var dir = to.LengthSquared() > 0.01f ? to.Normalized() : Vector3.Zero;
        Pulls++;
        _p.Stagger(Constants.MercyPullSeconds, Vector3.Zero);
        _pullDir = dir * Mathf.Min(Constants.MercyPullDistance, Mathf.Max(0f, dist - 1.5f)) / Constants.MercyPullSeconds;
        _pullLeft = Constants.MercyPullSeconds;
        if (dist <= Constants.MercySweepReach + Constants.MercyPullDistance)
            _p.TakeHit(Current.Damage * Blow * Remiris.Systems.DifficultyRows.FoeDamageMult(!_p.ChildMode), dir * 0.5f, Body);
        _landHandled = true;
        return false;
    }

    /// <summary>Sore burst: a blister bursts round her and leaves a slowing sludge pool. Aqua washes it.</summary>
    void SoreBurst(Vector3 me)
    {
        SoreBursts++;
        ElementWorld.Paint(me, new Vector2(Constants.MercySludgeSize, Constants.MercySludgeSize), Surface.Sludge, false);
    }

    /// <summary>A wave rolls out from the boss across the arena: it hits the player when it passes them on the ground. Jump it.</summary>
    void StartWave(Vector3 me) { _waveFrom = me; _waveR = 0f; _waveHit = false; }

    void WaveTick(float d)
    {
        float r0 = _waveR;
        _waveR += Constants.BossWaveSpeed * d;
        float pd = (_p.GlobalPosition with { Y = 0f }).DistanceTo(_waveFrom with { Y = 0f });
        if (!_waveHit && pd >= r0 - 0.5f && pd <= _waveR + 0.5f)
        {
            _waveHit = true;
            if (!_p.IsOnFloor() || _p.Invulnerable) WaveJumped++;
            else
            {
                WaveHits++;
                var to = _p.GlobalPosition - _waveFrom; to.Y = 0f;
                float dmg = (Current?.Damage ?? Data.Moves.FirstOrDefault(m => m.Kind == "wave")?.Damage ?? 0f) * Remiris.Systems.DifficultyRows.FoeDamageMult(!_p.ChildMode) * HitMult();
                _p.Health.Damage(dmg, Body); _p.Stagger(Constants.BossUnblockableStagger, (to.LengthSquared() > 0.01f ? to.Normalized() : Vector3.Forward) * Constants.BossMoveKnockback);
            }
        }
        if (_waveR > Constants.BossWaveMaxRadius) _waveR = -1f;
    }

    /// <summary>The Bellwright's toll: a ring of sound round him (dodge through it), and the bells take up a pattern.</summary>
    bool Toll(Vector3 me, bool twice)
    {
        Tolls++;
        TollHook?.Invoke(twice ? new[] { 0, 1, 2 } : new[] { Tolls % 3 });
        if (twice) _secondToll = Constants.BellTollGap;
        bool miss = TollHit(me, Current.Range, twice);
        _landHandled = !miss;
        return miss;
    }

    bool TollHit(Vector3 me, float range, bool twice)
    {
        if (me.DistanceTo(_p.GlobalPosition) > range || _p.Invulnerable) return true;
        var to = _p.GlobalPosition - me; to.Y = 0f;
        float dmg = (Data.Moves.FirstOrDefault(m => m.Kind == (twice ? "double_toll" : "toll"))?.Damage ?? 12f) * Remiris.Systems.DifficultyRows.FoeDamageMult(!_p.ChildMode);
        _p.TakeHit(dmg, (to.LengthSquared() > 0.01f ? to.Normalized() : Vector3.Forward) * Constants.BossMoveKnockback, Body);
        return false;
    }

    /// <summary>Shadow step: he appears behind the player and strikes. Turn to the dim spot.</summary>
    bool ShadowStep()
    {
        ShadowSteps++;
        var back = _p.GlobalBasis.Z; back.Y = 0f;
        var at = _p.GlobalPosition + (back.LengthSquared() > 0.01f ? back.Normalized() : Vector3.Back) * Constants.ShadowStepBehind;
        Body.GlobalPosition = new Vector3(at.X, Body.GlobalPosition.Y, at.Z);
        Body.LookAt(new Vector3(_p.GlobalPosition.X, Body.GlobalPosition.Y, _p.GlobalPosition.Z), Vector3.Up);
        return false;
    }

    /// <summary>The player's most used power so far (his "your kit" casts it back).</summary>
    Polarity MostUsed()
    {
        var by = _p?.Caster?.CastsByPolarity;
        if (by == null || by.Count == 0 || by.Values.All(v => v == 0)) return CopiedPower;
        return by.OrderByDescending(kv => kv.Value).First().Key;
    }

    // ------------------------------------------------------------------ the duels: Cassius and Wade (v9 combat round 4)
    public int ParriesInRow { get; private set; }
    /// <summary>Seconds left in the current step (tests time a parry by it).</summary>
    public float StepLeft => _t;
    public int ParryReels { get; private set; }
    public float GuardLeft { get; private set; }
    public bool MantleOn { get; private set; }
    public bool Dazzled { get; private set; }
    public int GuardBlocks { get; private set; }
    public int RowsRaised { get; private set; }
    public int Anchored { get; private set; }
    public string LastCraft { get; private set; } = "";
    /// <summary>Set by the story: how many of the five priests still live (each adds a craft to Cassius's palm).</summary>
    public System.Func<int> PriestsAlive;
    /// <summary>Set by the level: where the seal's door stands (Cassius's seal pull drags the player to it).</summary>
    public System.Func<Vector3> SealAt;
    bool _followCleave, _duelHooked, _guardCleave;
    float _lastAnchorCast = -99f, _clock;
    readonly List<Node3D> _rows = new();

    void DuelTick(float d)
    {
        _clock += d;
        if (!_duelHooked && _p?.Caster != null)
        {
            _duelHooked = true;
            Body.PostureRegenMult = Data.GuardRegen;
            if (Data.ParryReelSeconds > 0f) Body.ReelOverride = Data.ParryReelSeconds;
        }
        if (_duelHooked) DuelHookSeats();   // v9 co-op: every player's casts and blows count in the duel (BossMovesCoop.cs)
        if (GuardLeft > 0f)
        {
            GuardLeft -= d;
            var fwd = -Body.GlobalBasis.Z; fwd.Y = 0f;
            var to = _p.GlobalPosition - Body.GlobalPosition; to.Y = 0f;
            bool front = fwd.LengthSquared() > 0.01f && to.LengthSquared() > 0.01f && fwd.Normalized().Dot(to.Normalized()) > 0.2f;
            GuardFront(front);   // v9 co-op: with two players the guard blocks only blows from in front of him (BossMovesCoop.cs)
            if (GuardLeft <= 0f) { Body.Health.GodMode = false; GuardOff(); }
        }
        // his cleave follows the iron guard
        if (_followCleave && GuardLeft <= 0f && Now == Step.Idle && Data.Moves.FirstOrDefault(m => m.Id == "cleave") is { } cl)
        { _followCleave = false; DebugStart(cl.Id); _guardCleave = true; }
    }

    void DuelExit()
    {
        foreach (var (c, h) in _edgeHooks) if (c != null && IsInstanceValid(c)) c.OnHitDetail -= h;   // combat r5: the priests' edge power
        _edgeHooks.Clear();
        DuelUnhookSeats();   // v9 co-op: every seat it hooked (BossMovesCoop.cs)
    }

    /// <summary>A blow landed on him with this weave (null = a plain blow). Tests call it directly.</summary>
    public void DuelHit(Polarity? w)
    {
        if (GuardLeft > 0f)
        {
            if (w == Polarity.Resonant) { GuardLeft = 0f; Body.Health.GodMode = false; GuardOff(); Body.AddPosture(Body.PostureMax * Constants.WadeGuardThrumPosture, _p); LastTell = "the guard rings and gives"; }
            else if (Body.Health.GodMode || GuardBlockedLast) GuardBlocks++;
        }
        if (w == Polarity.Luminous && MantleOn) Dazzle();
    }

    /// <summary>Tests: a Hoarfrost or Draw cast just now.</summary>
    public void DebugAnchor() => _lastAnchorCast = _clock;
    public void Dazzle()
    {
        Dazzled = true; CountDazzle();
        Body.ReelOverride = Data.ParryReelSeconds > 0f ? Data.ParryReelSeconds : 0f;
        StatusHost.FindOn(Body)?.SetTimed(StatusIds.Dazzled, 1, 2f);
        LastTell = "the mantle burns away";
    }

    /// <summary>After each landed move: clean parries in a row reel him (Cassius: three); some moves reel him on one parry
    /// (Wade's charge and the cleave after his guard). A hit taken resets the row.</summary>
    void AfterLand(bool parried, bool hurt)
    {
        if (Current == null) return;
        if (Data.Puppet) { PuppetLand(parried, hurt); return; }
        bool afterGuard = _guardCleave; _guardCleave = false;
        if (hurt) ParriesInRow = 0;
        if (!parried) return;
        ParriesInRow++;
        bool row = Data.ParryReelCount > 0 && ParriesInRow >= Data.ParryReelCount;
        if (row || afterGuard || Data.ParryReelMoves.Contains(Current.Id))
        {
            ParriesInRow = 0; ParryReels++;
            float reel = MantleOn && !Dazzled && Data.MantleReel > 0f ? Data.MantleReel : Data.ParryReelSeconds > 0f ? Data.ParryReelSeconds : Constants.PostureBreakTime;
            Body.ForceBreak(reel);
            if (Dazzled) Dazzled = false;
            if (MantleOn && Data.MantleReel > 0f) Body.ReelOverride = Data.MantleReel;
            LastTell = "he reels";
        }
    }

    /// <summary>Wade's ground well (pulls toward him inside the ring) and Cassius's seal pull (drags toward the door). A
    /// Hoarfrost or Draw cast in the last 2 s anchors the player; for the seal, standing behind a pillar too (level's).</summary>
    void PullTick(float d)
    {
        foreach (var who in DuelSeats())   // v9 co-op: the well and the seal pull every player; each anchors themselves
            if (PullOne(who, d)) return;
    }

    /// <summary>One player's pull. True when it ended the move (the seal's door threw them back).</summary>
    bool PullOne(Remiris.Player.PlayerController who, float d)
    {
        if (who == null || !IsInstanceValid(who) || who.Invulnerable) return false;
        if (ArenaHolds(who.GlobalPosition, Current.Kind)) { Anchored++; return false; }   // v9 round 6: own ice or a pillar holds the seat (BossMovesArena.cs)
        if (_clock - AnchorAt(who) <= Constants.AnchorCastWindow) { if (Current.Kind == "seal" || Current.Kind == "well") Anchored++; return false; }
        var me = Body.GlobalPosition;
        if (Current.Kind == "well")
        {
            var to = me - who.GlobalPosition; to.Y = 0f;
            if (to.Length() > Current.Range * Constants.WellReachMult || to.Length() < 1.2f) return false;
            who.GlobalPosition += to.Normalized() * Constants.WellPullSpeed * d;
        }
        else
        {
            var back = Body.GlobalBasis.Z; back.Y = 0f;
            var door = SealAt?.Invoke() ?? me + (back.LengthSquared() > 0.01f ? back.Normalized() : Vector3.Back) * 14f;
            var to = door - who.GlobalPosition; to.Y = 0f;
            if (to.Length() < 1.2f)
            {   // reaching the door ends nothing: it throws the player back
                who.Health.Damage(Current.Damage * Remiris.Systems.DifficultyRows.FoeDamageMult(!who.ChildMode), Body);
                who.Stagger(Constants.BossUnblockableStagger, -to.Normalized() * Constants.BossMoveKnockback);
                _t = 0f;
                return true;
            }
            who.GlobalPosition += to.Normalized() * Constants.SealPullSpeed * d;
        }
        return false;
    }

    /// <summary>Each living priest adds one twisted craft to Cassius's palm; he throws one of them.</summary>
    bool PriestCraft(Vector3 me)
    {
        var craft = PickCraft();   // by which priests live and are unspent (BossMovesHand.cs)
        if (craft == null) { LastTell = "an empty palm"; return true; }
        LastCraft = craft;
        LastTell = LastCraft.Replace('_', ' ');
        ArenaMove(LastCraft);   // v9 round 6: sludge tide and the dimmed landing run on the arena
        var to = _rushAim - me; to.Y = 0f;
        var dir = to.LengthSquared() > 0.01f ? to.Normalized() : Vector3.Forward;
        switch (LastCraft)
        {
            case "binding_crook":   // a thrown crook: a grab from range (parry or cut it in the air)
                if (me.DistanceTo(_p.GlobalPosition) > Current.Range) return true;
                Body.BossPeril = Remiris.AI.Peril.Grab;
                _p.TakeHit(Constants.CassiusCraftDamage * Remiris.Systems.DifficultyRows.FoeDamageMult(!_p.ChildMode), Vector3.Zero, Body);
                _landHandled = true;
                return false;
            case "sludge_tide":     // a band of sludge toward the player (Aqua cleans a path)
                for (float s2 = 2f; s2 <= Current.Range; s2 += 2f) ElementWorld.Paint(me + dir * s2, new Vector2(2.5f, 2.5f), Surface.Sludge, false);
                return true;
            case "stolen_clause":   // the player's own last power, read back at them
                ElementWorld.ApplyElementAt(_rushAim, CopiedPower, 1.2f, Constants.BrideCopyRadius, Body);
                return _p.GlobalPosition.DistanceTo(_rushAim) > Constants.BrideCopyRadius;
            default:                // the dimmed arena and the hostage ring are the level's (Act 5 door): a beat to fire
                return true;
        }
    }

    /// <summary>Wade's formation call: shield rows rise round the arena and shrink it. They never attack.</summary>
    void RaiseRows()
    {
        if (_rows.Count > 0 || !Body.IsInsideTree()) return;
        RowsRaised++;
        var root = Body.GetParent();
        for (int i = 0; i < Constants.WadeRows; i++)
        {
            float a = Mathf.Tau * i / Constants.WadeRows;
            var row = new StaticBody3D { Name = "ShieldRow" };
            var col = new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(4f, 1.8f, 0.6f) } };
            row.AddChild(col);
            row.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(4f, 1.8f, 0.6f) }, MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color("#4a4f5a"), Metallic = 0.6f } });
            root.AddChild(row);
            row.AddToGroup("shield_row");
            row.GlobalPosition = Body.GlobalPosition + new Vector3(Mathf.Sin(a) * Constants.WadeRowRadius, 0.9f, Mathf.Cos(a) * Constants.WadeRowRadius);
            row.LookAt(Body.GlobalPosition with { Y = row.GlobalPosition.Y }, Vector3.Up);
            _rows.Add(row);
        }
    }
    public int RowCount => _rows.Count(IsInstanceValid);

    // ------------------------------------------------------------------ the priests' Stands (v9 combat round 4)
    public readonly List<EnemyAI> Summoned = new();
    public bool Withdrawn { get; private set; }
    public int EdgeHits { get; private set; }
    public int Stitches { get; private set; }
    /// <summary>The story's chase takes over when a priest withdraws (big fight scripts: beat 5).</summary>
    public event System.Action OnWithdraw;

    /// <summary>How many answer this call: with two players a file can name more (the Almoner calls one Binder for each).</summary>
    int CallCount(string id, int count) => Data.SummonsTwo.TryGetValue(id, out var two) && Body.IsInsideTree() && Remiris.Coop.CoopWorld.TwoIn(GetTree()) ? two : count;
    /// <summary>12/31: nobody calls more while the ones already called still stand (the Almoner filled her hall with binders, two every 14 s, and bots lost half their tries to it).</summary>
    bool CallFull(BossData.Move m) => m.Kind == "summon" && Data.Summons.TryGetValue(m.Id, out var s) && Summoned.Count(e => IsInstanceValid(e) && !e.Health.IsDead && e.Def.Id == s.Foe) >= CallCount(m.Id, s.Count);

    void Summon()
    {
        if (!Data.Summons.TryGetValue(Current.Id, out var s) || !Body.IsInsideTree()) return;
        if (RegrowGone(Current.Id)) { LastTell = "nothing left to regrow"; return; }   // v9 round 6: the sludge was washed clean
        var root = Body.GetParent();
        int calls = CallCount(Current.Id, s.Count);
        for (int i = 0; i < calls; i++)
        {
            float a = Mathf.Tau * i / calls + Started;
            var at = Body.GlobalPosition + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * Constants.PriestSummonRing;
            var e = EnemyAI.Spawn(root, s.Foe, at, a, tag: "summoned");
            e.Target = SummonTarget(i);   // v9 co-op: the called foes split over the players (BossMovesCoop.cs)
            Summoned.Add(e);
        }
        // AI r9: the pens' thralls follow the Warden released with them (its death breaks the pack and unchains the Hulk);
        // the priest is never their leader (no beast works with humans)
        var lead = Summoned.FirstOrDefault(x => IsInstanceValid(x) && !x.Health.IsDead && Remiris.AI.Factions.IsWarden(x));
        if (lead != null)
            foreach (var x in Summoned)
                if (x != lead && IsInstanceValid(x) && !x.Health.IsDead && !Remiris.AI.Factions.IsWarden(x) && x.Lead == null && Remiris.AI.Factions.Of(x) == Remiris.AI.WorldSide.Corrupted)
                Remiris.AI.Morale.Link(x, lead);
        LastTell = $"{calls} {s.Foe.Replace('_', ' ')}";
    }

    /// <summary>The Mender's stitch: mends his ward and some health, unless his regrowth was washed away (Aqua edge).</summary>
    void Stitch()
    {
        if (_edgeSpent) { LastTell = "the stitch will not hold"; return; }
        Stitches++;
        Ward?.Feed(Constants.PriestStitchWard);
        Body.Health.Heal(Body.Health.MaxHealth * Constants.PriestStitchHealth);
    }
    bool _edgeSpent, _edgeHooked;

    void PriestTick()
    {
        if (Data.WithdrawAt > 0f && !Withdrawn && Body.Health.Current <= Body.Health.MaxHealth * Data.WithdrawAt)
        {
            Withdrawn = true;
            CalmLeft = 9999f;
            Body.Health.GodMode = true;
            LastTell = "withdraws";
            Remiris.Core.StoryFlags.Set(Data.WithdrawFlag.Length > 0 ? Data.WithdrawFlag : $"hunt.{Data.Id.Replace("hunt_", "")}.withdrew");
            OnWithdraw?.Invoke();
            BossVoiceWithdraw();
        }
        PuppetTick();
        WardenAchTick();
        HookEdge();
    }

    /// <summary>Every seat's weave arts count (co-op: either player's edge power bites, either can crush the land body).</summary>
    readonly List<(Remiris.Combat.StanceCombat c, System.Action<Node, float, Vector3, Vector3> h)> _edgeHooks = new();
    void HookEdge()
    {
        if (Data.EdgePower == null && !Data.WeaveCrush) return;
        if (_edgeHooked && !Remiris.Coop.CoopWorld.TwoIn(GetTree())) return;
        foreach (var s in Remiris.Coop.CoopWorld.Seats(GetTree(), _p))
        {
            var sc = s?.Combat;
            if (sc == null || _edgeHooks.Any(x => x.c == sc)) continue;
            System.Action<Node, float, Vector3, Vector3> h = (t, dmg, pt, dir) => OnEdgeHit(sc, t, dmg);
            sc.OnHitDetail += h;
            _edgeHooks.Add((sc, h));
        }
        _edgeHooked = _edgeHooks.Count > 0;
    }

    /// <summary>Their Stand bends to one power (the labyrinth edge): a weave art of it lands as a big posture blow; for the
    /// Mender, the first one washes his regrowth away for the rest of the fight.</summary>
    void OnEdgeHit(Remiris.Combat.StanceCombat by, Node target, float dmg)
    {
        if (!IsInstanceValid(this) || Body == null || !IsInstanceValid(Body) || by.CurrentWeave == null) return;
        bool mine = false; for (var n = target; n != null; n = n.GetParent()) if (n == Body) { mine = true; break; }
        if (!mine) return;
        if (Data.WeaveCrush && Body.PostureBroken) WeaveCrushHit(dmg);
        else if (by.CurrentWeave == Data.EdgePower) EdgeHit();
    }

    // ------------------------------------------------------------------ achievement.warden_clean (v9 combat round 5)
    public int FireHitsTaken { get; private set; }
    bool _wardenHooked;
    void WardenAchTick()
    {
        if (_wardenHooked || Data.Id != "keeper_cinder_warden" || _p?.Health == null) return;
        _wardenHooked = true;
        var ph = _p.Health; var body = Body;
        System.Action<float, Node> hurt = (amt, src) =>
        {
            if (amt > 0f && (ph.LastKind == Remiris.Characters.DamageKind.Fire || src == body)) FireHitsTaken++;
        };
        ph.OnDamaged += hurt;
        body.Health.OnDeath += _ =>
        {
            if (IsInstanceValid(ph)) ph.OnDamaged -= hurt;
            if (FireHitsTaken <= 1) Remiris.Systems.Achievements.Note("warden_clean");
        };
    }

    // ------------------------------------------------------------------ the Celestial (v9 combat round 5)
    float _hp0;
    bool _wasSlack, _puppetSet; int _crushSeen;
    public int Caught { get; private set; }
    public int Slacks { get; private set; }
    public int Threads { get; private set; } = Constants.CelPuppetThreads;
    public int WeaveCrushes { get; private set; }
    /// <summary>The level's next game runs at this speed (a cut thread slows it by a quarter); read it with TakeGameSpeed.</summary>
    float _gameSpeed = 1f;
    public float TakeGameSpeed() { float s = _gameSpeed; _gameSpeed = 1f; return s; }
    /// <summary>The level undoes the current step (a socket goes dark, a token pops out...).</summary>
    public event System.Action OnCaught;
    /// <summary>The 2.2 s slack window: the level lets the player finish the current step.</summary>
    public event System.Action OnSlack;
    public event System.Action OnThreadCut;

    void PuppetTick()
    {
        if (!Data.Puppet) return;
        if (!_puppetSet) { _puppetSet = true; Body.Health.GodMode = true; Body.ReelOverride = Constants.CelPuppetReel; _crushSeen = Body.Crushes; }
        bool slack = Body.PostureBroken;
        if (slack && !_wasSlack) { Slacks++; LastTell = "it hangs slack"; OnSlack?.Invoke(); }
        _wasSlack = slack;
        if (Body.Crushes > _crushSeen)
        {
            _crushSeen = Body.Crushes;
            if (Threads > 0) { Threads--; _gameSpeed = Constants.CelThreadSlow; LastTell = "a thread parts"; OnThreadCut?.Invoke(); }
        }
    }

    /// <summary>The puppet never tries to kill: a blow taken is undone, and the player is thrown 6 m back; a parried slap
    /// fills its bar.</summary>
    void PuppetLand(bool parried, bool hurt)
    {
        if (parried) Body.AddPosture(Body.PostureMax * Constants.CelPuppetParryPosture, _p);
        if (!hurt) return;
        _p.Health.Heal(Mathf.Max(0f, _hp0 - _p.Health.Current));
        var away = _p.GlobalPosition - Body.GlobalPosition; away.Y = 0f;
        away = away.LengthSquared() > 0.01f ? away.Normalized() : -Body.GlobalBasis.Z;
        ThrowBack(away);
        Caught++;
        LastTell = "caught";
        OnCaught?.Invoke();
    }

    /// <summary>Tier 3: each break lets one weave art land as a crushing blow (the break is spent).</summary>
    public void WeaveCrushHit(float dmg)
    {
        if (!Data.WeaveCrush || !Body.PostureBroken) return;
        float mult = Remiris.AI.EnemyAI.BrokenDamageMult(Body, true);
        if (mult <= 1f) return;
        WeaveCrushes++;
        Body.Health.Damage(dmg * (mult - 1f), _p);
        LastTell = "crushing blow";
    }

    public void EdgeHit()
    {
        EdgeHits++;
        Body.AddPosture(Body.PostureMax * Constants.PriestEdgePosture, _p);
        if (Data.Id == "hunt_mender") _edgeSpent = true;
        LastTell = "the edge bites";
    }

    /// <summary>Tests: start a named move now, whatever the range and cooldown.</summary>
    public void DebugStart(string id)
    {
        var m = Data.Moves.FirstOrDefault(x => x.Id == id);
        if (m == null) return;
        ReelLeft = 0f; Current = m; Now = Step.Windup; _t = m.Windup * Remiris.Core.CombatAssists.LeadMult; Started++;
        Used[m.Id] = Used.TryGetValue(m.Id, out var n) ? n + 1 : 1;
        Body.Freeze_(true); LastTell = m.Sight; ShowTell(m);
    }
}
