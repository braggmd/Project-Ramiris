using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.World;

namespace Remiris.Levels;

/// <summary>v9 world chemistry (OPTION, 12/04): the open world's hunters (ecology.json temper predator, territorial or
/// defensive: wolves, bears, boar, moose, wolverines) have a small brain of their own and play with the elements:
/// - they go for a player: a predator inside HuntReach, a territorial beast inside its territory (ecology radius round its
///   home), a defensive one only inside DefendReach; they give up past twice that and walk home;
/// - fire: a hunter never runs from a fire it is not on, and never steps on a burning cell or live water; a fire between it
///   and its prey makes it circle the fire's edge, looking for a way round (so a ring of fire holds a wolf pack off);
/// - a burning hunter panics and runs (lighting dry ground as it goes, LevelChemistryWild);
/// - deep water (open water 2 m out every way): wolves, boar and the rest flounder at a third of their speed and make for
///   the nearest shore; one still in deep water after DrownSeconds drowns. Bears and moose swim;
/// - ice: a hunter running onto ice slips, slides on and lies there SlipSeconds;
/// - shock: it does not step into live water, but water that goes live round it (a Volt cast into the pond it followed
///   the player into) shocks it: it stands stunned ShockSeconds. That is the lure: lead it into water, then shock it;
/// - frozen or stunned (statuses) it stands still.
/// Reaching its prey raises <see cref="BeastContact"/> and it backs off a moment; any hurt is combat's to add.
/// Wildlife with an EnemyAI brain is not touched here (none of the hunters has one yet).</summary>
public partial class LevelChemistry
{
    public static float HuntReach = 18f, DefendReach = 6f, PaceRadius = 4.5f, DrownSeconds = 8f, SlipSeconds = 1.2f, ShockSeconds = 2f;
    /// <summary>Tests: stand-in seats (any Node3D). Null = the real seats.</summary>
    public static List<Node3D> SeatsOverride;
    public static event Action<Node3D, Node3D> BeastContact;
    public int Paced { get; private set; }
    public int Slipped { get; private set; }
    public int Shocked { get; private set; }
    public int Drowned { get; private set; }
    public int Contacts { get; private set; }

    public enum BeastMode { Calm, Hunt, Pace, Home, Flounder, Slip, Shock, Recoil }
    sealed class Brain { public BeastMode Mode; public float T, Under, SlipCd; public Vector3 Slide; public Node3D Prey; public float Side = 1f; }
    readonly Dictionary<Node3D, Brain> _brains = new();

    public static bool IsHunter(string creature) => BeastOf(creature).Temper is "predator" or "territorial" or "defensive" && !IsFlyer(creature);
    static bool Swims(string creature) => creature is "brown_bear" or "moose" or "beaver" or "otter" || IsSeaCreature(creature);
    public BeastMode ModeOf(Node3D body) => _brains.TryGetValue(body, out var b) ? b.Mode : BeastMode.Calm;
    public float DrowningFor(Node3D body) => _brains.TryGetValue(body, out var b) ? b.Under : 0f;

    List<Node3D> SeatNodes() => SeatsOverride?.Where(IsInstanceValid).ToList()
        ?? Remiris.Coop.CoopWorld.Seats(GetTree(), Level.Player).Where(IsInstanceValid).Cast<Node3D>().ToList();

    static bool Deep(Vector3 p)
    {
        if (ElementWorld.CellAt(p) is not { Now: Surface.Water }) return false;
        foreach (var o in new[] { new Vector3(2f, 0, 0), new Vector3(-2f, 0, 0), new Vector3(0, 0, 2f), new Vector3(0, 0, -2f) })
            if (ElementWorld.CellAt(p + o) is not { Now: Surface.Water }) return false;
        return true;
    }

    [System.ThreadStatic] static bool _waterBound;
    static bool Blocked(Vector3 p) => ElementWorld.Burning(p) || ElementWorld.Electrified(p) || _waterBound && !InWater(p);

    void BeastTick(RegionKit k, float d)
    {
        List<Node3D> seats = null;
        foreach (var w in k.Wilds.ToList())
        {
            if (!Live(w) || w.Foe != null || !IsHunter(w.Creature)) continue;
            var body = w.Body;
            if (!_brains.TryGetValue(body, out var b)) _brains[body] = b = new Brain();
            if (SeaHold(w, d)) { b.Mode = BeastMode.Calm; continue; }   // a calmed warden, a sleeping hulk
            _waterBound = WaterBound(w.Creature);
            if (_bolting.ContainsKey(body)) { b.Mode = BeastMode.Calm; continue; }   // running from a fire it is on, a strike
            if (_chases.ContainsKey(body)) { b.Mode = BeastMode.Calm; continue; }   // v9 living world r6: running down its prey (LevelChemistryEcology)
            var host = body.GetNodeOrNull<StatusHost>("StatusHost");
            var feet = body.GlobalPosition;
            b.SlipCd -= d;

            // shock: water gone live round it
            if (b.Mode != BeastMode.Shock && (ElementWorld.Electrified(feet) || ElementWorld.Electrified(feet + Vector3.Down)))
            { b.Mode = BeastMode.Shock; b.T = ShockSeconds; Shocked++; }
            if (host != null && (host.Has(StatusIds.Stunned) || host.Has(StatusIds.Frozen)) && b.Mode != BeastMode.Shock) continue;
            if (b.Mode is BeastMode.Shock or BeastMode.Recoil && (b.T -= d) > 0f)
            {
                if (b.Mode == BeastMode.Recoil && b.Prey != null && IsInstanceValid(b.Prey))
                    Move(body, Flat(feet - b.Prey.GlobalPosition), 3f, d);
                continue;
            }
            if (b.Mode is BeastMode.Shock or BeastMode.Recoil) b.Mode = BeastMode.Hunt;
            if (b.Mode == BeastMode.Slip)
            {
                body.GlobalPosition += b.Slide * d;
                b.Slide = b.Slide.MoveToward(Vector3.Zero, 6f * d);
                if ((b.T -= d) <= 0f) { b.Mode = BeastMode.Hunt; b.SlipCd = 3f; }
                continue;
            }

            // deep water: make for the shore, or drown
            bool deep = Deep(feet) || Deep(feet + Vector3.Down);
            if (deep && !Swims(w.Creature))
            {
                b.Mode = BeastMode.Flounder;
                b.Under += d;
                if (b.Under >= DrownSeconds) { Drowned++; _brains.Remove(body); k.Wilds.Remove(w); body.QueueFree(); continue; }
                var shore = Shore(feet);
                Move(body, shore - feet, Speed(w) / 3f, d, careful: false);
                continue;
            }
            b.Under = 0f;
            if (b.Mode == BeastMode.Flounder)
            {
                // wading out: keep on for dry ground, and take the bank as home (it will not walk back into the lake)
                bool wet = ElementWorld.CellAt(feet) is { Now: Surface.Water } || ElementWorld.CellAt(feet + Vector3.Down) is { Now: Surface.Water };
                if (wet) { Move(body, Shore(feet) - feet, Speed(w) * 0.6f, d, careful: false); continue; }
                if (!Swims(w.Creature) && (Deep(w.Home) || Deep(w.Home + Vector3.Down))) w.Home = feet;
                b.Mode = BeastMode.Calm;
            }

            // whom it is after
            seats ??= SeatNodes();
            var beast = BeastOf(w.Creature);
            float reach = beast.Temper == "predator" ? HuntReach : beast.Temper == "defensive" ? DefendReach : Mathf.Max(beast.Radius, DefendReach);
            Node3D prey = null; float best = float.MaxValue;
            foreach (var s in seats)
            {
                float dist = Flat(s.GlobalPosition - feet).Length();
                float from = beast.Temper == "territorial" ? Flat(s.GlobalPosition - w.Home).Length() : dist;
                float limit = b.Prey == s ? reach * 2f : reach;
                if (from <= limit && dist < best) { best = dist; prey = s; }
            }
            b.Prey = prey;
            if (prey == null)
            {
                var home = Flat(w.Home - feet);
                b.Mode = home.Length() > 1f ? BeastMode.Home : BeastMode.Calm;
                if (b.Mode == BeastMode.Home) Move(body, home, Speed(w) * 0.5f, d);
                continue;
            }
            var to = Flat(prey.GlobalPosition - feet);
            if (to.Length() <= 1.5f)
            {
                Contacts++;
                BeastContact?.Invoke(body, prey);
                b.Mode = BeastMode.Recoil; b.T = 1f;
                continue;
            }
            var dir = to.Normalized();
            // fire in the way: circle its edge instead of crossing
            var fire = FireAhead(feet, dir, Mathf.Min(to.Length(), 8f));
            if (fire is { } centre)
            {
                if (b.Mode != BeastMode.Pace) { Paced++; b.Side = (body.GetInstanceId() & 1) == 0 ? 1f : -1f; }
                b.Mode = BeastMode.Pace;
                var off = Flat(feet - centre);
                if (off.LengthSquared() < 0.01f) off = -dir;
                var radial = off.Normalized();
                var tangent = radial.Cross(Vector3.Up) * b.Side;
                float gap = off.Length() - PaceRadius;   // hold the ring: in or out toward PaceRadius
                Move(body, tangent - radial * Mathf.Clamp(gap, -1f, 1f) * 0.6f, Speed(w) * 0.6f, d);
                continue;
            }
            b.Mode = BeastMode.Hunt;
            Move(body, dir, Speed(w), d);
            // ice underfoot at a run: it slips
            if (b.SlipCd <= 0f && (ElementWorld.Slippery(body.GlobalPosition) || ElementWorld.Slippery(body.GlobalPosition + Vector3.Down)))
            { b.Mode = BeastMode.Slip; b.T = SlipSeconds; b.Slide = dir * Speed(w) * 0.8f; Slipped++; }
        }
        _waterBound = false;
        foreach (var gone in _brains.Keys.Where(n => !IsInstanceValid(n)).ToList()) _brains.Remove(gone);
    }

    static Vector3 Flat(Vector3 v) => v with { Y = 0f };
    static float Speed(RegionKit.Wild w) => SpeedOf(w.Creature);

    /// <summary>One step, stepping round fire and live water (careful) by trying the way turned 35/70/110 degrees.</summary>
    static void Move(Node3D body, Vector3 dir, float speed, float d, bool careful = true)
    {
        dir = Flat(dir);
        if (dir.LengthSquared() < 0.0001f) return;
        dir = dir.Normalized();
        var at = body.GlobalPosition;
        float look = Mathf.Max(speed * d, 0.6f);
        careful |= _waterBound;
        if (careful && (Blocked(at + dir * look) || Blocked(at + dir * look + Vector3.Down)))
        {
            Vector3? pick = null;
            foreach (float a in new[] { 35f, -35f, 70f, -70f, 110f, -110f })
            {
                var t = dir.Rotated(Vector3.Up, Mathf.DegToRad(a));
                if (!Blocked(at + t * look) && !Blocked(at + t * look + Vector3.Down)) { pick = t; break; }
            }
            if (pick == null) return;
            dir = pick.Value;
        }
        body.GlobalPosition = at + dir * speed * d;
    }

    /// <summary>The middle of the burning cells near the line ahead, or null when the way is clear.</summary>
    static Vector3? FireAhead(Vector3 from, Vector3 dir, float length)
    {
        Vector3 sum = Vector3.Zero; int n = 0;
        for (float s = 1f; s <= length; s += 1f)
        {
            var p = from + dir * s;
            if (!ElementWorld.Burning(p) && !ElementWorld.Burning(p + Vector3.Down)) continue;
            foreach (var c in ElementWorld.Grid.In(p, 3f)) if (c.Burning) { sum += c.Center; n++; }
            break;
        }
        return n > 0 ? sum / n : null;
    }

    /// <summary>The nearest ground that is not water, looking out 12 m in eight ways (straight on when there is none).</summary>
    static Vector3 Shore(Vector3 from)
    {
        Vector3 best = from + Vector3.Forward * 12f; float bestD = float.MaxValue;
        for (int i = 0; i < 8; i++)
        {
            var dir = Vector3.Forward.Rotated(Vector3.Up, Mathf.Tau * i / 8f);
            for (float s = 1f; s <= 12f; s += 1f)
            {
                var p = from + dir * s;
                if (ElementWorld.CellAt(p) is { Now: Surface.Water } || ElementWorld.CellAt(p + Vector3.Down) is { Now: Surface.Water }) continue;
                if (s < bestD) { bestD = s; best = p; }
                break;
            }
        }
        return best;
    }
}
