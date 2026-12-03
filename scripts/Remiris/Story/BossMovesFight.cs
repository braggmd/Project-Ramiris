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
        if (Current.Kind is not ("rush" or "lance" or "copy_cast")) return;
        if (_t > Constants.BossRushLockSeconds) _rushAim = _p.GlobalPosition;
    }

    bool _quarterSaid, _downSaid;
    int _stageSaid;
    /// <summary>Keeper lines: phase_2 / phase_3 when the ward turns, last_quarter under a quarter of its health, player_down.</summary>
    void VoiceTick()
    {
        if (Now is Step.Idle or Step.Recover && Body.BossPeril != Remiris.AI.Peril.None) Body.BossPeril = Remiris.AI.Peril.None;
        ArenaTick();
        var key = CombatBarks.KeeperOf(Body);
        if (key == null) return;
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

    void ActiveTick(float d)
    {
        if (Current?.Kind != "rush" || Current.Active <= 0f) return;
        float k = Mathf.Clamp(1f - (_t - d) / Current.Active, 0f, 1f);
        var at = _rushFrom.Lerp(_rushTo, k);
        Body.GlobalPosition = new Vector3(at.X, Body.GlobalPosition.Y, at.Z);
        if (Mathf.PosMod(_t * 10f, 1f) < 0.5f) ElementWorld.ApplyElementAt(Body.GlobalPosition, Polarity.Thermal, 1f, 0.8f, Body);
    }

    /// <summary>The move's effect on the world, at the moment it lands. True = a rush that missed the player.</summary>
    bool LandEffect()
    {
        var me = Body.GlobalPosition;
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
            case "rush":
            {
                var to = _rushAim - me; to.Y = 0f;
                var dir = to.LengthSquared() > 0.01f ? to.Normalized() : Vector3.Forward;
                float len = Mathf.Min(Current.Range, to.Length() + 1.5f);
                _rushFrom = me; _rushTo = me + dir * len;
                // hit only if the player stands on the charge line now (a dodge in the windup's last beat, or a step aside)
                var rel = _p.GlobalPosition - me; rel.Y = 0f;
                float along = rel.Dot(dir), off = (rel - dir * along).Length();
                bool onLine = along >= -0.5f && along <= len + 0.5f && off <= Constants.BossRushWidth;
                if (onLine && !_p.Invulnerable) RushHits++;
                return !onLine;
            }
        }
        return false;
    }

    // ------------------------------------------------------------------ the Rime Bride and the Linesman (v9 combat round 3)
    bool _landHandled;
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

    void HookCasts()
    {
        if (_castHooked || _p?.Caster == null) return;
        _castHooked = true;
        _p.Caster.OnCast += (pol, _, _, _, _) => { if (IsInstanceValid(this)) SeeCast(pol); };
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
        _p.TakeHit(Current.Damage * Remiris.Systems.DifficultyRows.FoeDamageMult(!_p.ChildMode), (to.LengthSquared() > 0.01f ? to.Normalized() : Vector3.Forward) * Constants.BossMoveKnockback, Body);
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

    /// <summary>Tests: start a named move now, whatever the range and cooldown.</summary>
    public void DebugStart(string id)
    {
        var m = Data.Moves.FirstOrDefault(x => x.Id == id);
        if (m == null) return;
        Current = m; Now = Step.Windup; _t = m.Windup; Started++;
        Used[m.Id] = Used.TryGetValue(m.Id, out var n) ? n + 1 : 1;
        Body.Freeze_(true); LastTell = m.Sight; ShowTell(m);
    }
}
