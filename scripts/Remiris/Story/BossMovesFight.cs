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
        if (Current?.Kind != "rush" || _p == null) return;
        if (_t > Constants.BossRushLockSeconds) _rushAim = _p.GlobalPosition;
    }

    bool _quarterSaid, _downSaid;
    int _stageSaid;
    /// <summary>Keeper lines: phase_2 / phase_3 when the ward turns, last_quarter under a quarter of its health, player_down.</summary>
    void VoiceTick()
    {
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
        if (Data.ArenaGround.Length == 0 || Data.ArenaGroundRing <= 0f || !Body.IsInsideTree()) return;
        var s = Data.ArenaGround == "planks" ? Surface.Planks : Surface.Grass;
        float r = Data.ArenaGroundRing;
        PaintedCells = ElementWorld.Paint(Body.GlobalPosition, new Vector2(r * 2f, r * 2f), s, false);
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
