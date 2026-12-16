using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Characters;
using Remiris.Shared;

namespace Remiris.AI;

/// <summary>v9 AI (12/04): the group layer over the foe brains. Once a frame (whichever foe ticks first) it:
/// - forms squads: awake foes of one side within <see cref="Constants.AiSquadRadius"/> of each other. Never Cult with
///   Corrupted (no beast works with humans, Oriid 12/04). A squad with a Warden is led by it; a Cult squad by its handler
///   or toughest cultist; a squad of mindless thralls with no Warden is a horde with no plan.
/// - gives each squad member a slot round the target, measured from where the target is facing. A Cult squad sends its
///   flankers behind you. A Warden's pack spreads across your front and sides, never your back (face what you kill), with
///   the Warden at the front. A horde, a feral pack and a lone foe keep the combat thread's even spread (FlankTangent).
/// - carries shouts: a minded foe (cultist, handler, Warden) that spots its prey shouts after
///   <see cref="Constants.AiCalloutDelay"/>; kin of its side within <see cref="Constants.AiCalloutRadius"/> come at once.
///   Cut it down or stun it first and nobody hears. A Warden's howl brings its mindless pack.
/// - keeps fallen bodies as news: a patrolling minded foe that sees a fallen kin goes to it and shouts.
/// - the leaderless pack (Oriid's card 12/04, refined the same hour after Halo's Grunts): when a Warden dies, its Pack
///   Hunters panic a moment (slack), then break away; if only a few are left they run, and one that gets clear despawns.
///   Its Hulks go berserk (unleashed, faster, no waiting their turn). Any other thrall stands slack, then fights feral.
///   Wardens never flee.</summary>
public static class Squads
{
    public sealed class Squad
    {
        public int Id;
        public WorldSide Side;
        public EnemyAI Leader;
        public readonly List<EnemyAI> Members = new();
        public Node3D Target;
        public bool Planned;   // has a mind leading it (Warden or a Cult squad)
        public readonly Dictionary<EnemyAI, float> Slot = new();   // slot angle offset from the target's facing (radians)
    }

    public static readonly List<Squad> All = new();
    static readonly Dictionary<EnemyAI, Squad> _of = new();
    static readonly HashSet<EnemyAI> _feral = new();
    static readonly HashSet<EnemyAI> _routed = new();
    static readonly HashSet<EnemyAI> _watchedDeath = new();
    static readonly Dictionary<EnemyAI, Squad> _ledBy = new();
    static ulong _frame;
    static float _rebuildT, _fightT;
    static int _nextId;

    public static int Formed { get; private set; }
    public static int WardenFalls { get; private set; }
    public static int Routs { get; private set; }
    public static int Escaped { get; private set; }
    public static int Berserks { get; private set; }
    /// <summary>r9: hunters that fell in behind another Warden when theirs fell.</summary>
    public static int Rallied { get; private set; }
    public static int CalloutsHeard { get; private set; }
    public static int CorpseFinds { get; private set; }

    /// <summary>For the music: a berserk Hulk is alive right now (doubled percussion).</summary>
    public static bool AnyBerserk => _feral.Any(e => GodotObject.IsInstanceValid(e) && e.Unleashed && e.Health != null && !e.Health.IsDead);
    public static bool IsFeral(EnemyAI e) => e != null && _feral.Contains(e);
    public static bool IsRouted(EnemyAI e) => e != null && _routed.Contains(e);
    public static Squad Of(EnemyAI e) => e != null && _of.TryGetValue(e, out var s) ? s : null;

    public static void Reset()
    {
        All.Clear(); _of.Clear(); _feral.Clear(); _routed.Clear(); _watchedDeath.Clear(); _ledBy.Clear(); Corpses.Clear();
        Formed = WardenFalls = Routs = Escaped = Berserks = CalloutsHeard = CorpseFinds = Rallied = 0;
        _rebuildT = 0f;
    }

    // ------------------------------------------------------------------ the frame
    /// <summary>Called by every foe at the top of its physics tick; the first call each physics frame runs the layer.</summary>
    static readonly List<EnemyAI> _foes = new();

    public static void Frame(EnemyAI caller, float d)
    {
        caller?.SquadTick(d);
        ulong f = Engine.GetPhysicsFrames();
        if (f == _frame || caller == null || !caller.IsInsideTree()) return;
        _frame = f;
        var tree = caller.GetTree();
        // r3 (weather thread's perf pass): one reused list, no per-frame LINQ
        var foes = _foes;
        foes.Clear();
        foreach (var n in tree.GetNodesInGroup("enemy"))
            if (n is EnemyAI e && GodotObject.IsInstanceValid(e) && e.IsInsideTree()) { foes.Add(e); Watch(e); }
        _feral.RemoveWhere(e => !GodotObject.IsInstanceValid(e));
        _routed.RemoveWhere(e => !GodotObject.IsInstanceValid(e));
        WorldStimuli.Tick(d);
        PacingDirector.Fight.Tick(tree, foes, d);
        CorpseTick(foes, d);
        RoutTick(foes);
        _fightT -= d;
        if (_fightT <= 0f)
        {   // the noise of a fight, for townsfolk and wildlife (WorldStimuli)
            _fightT = 0.5f;
            int loud = 0;
            foreach (var e in foes)
                if (e.State == AiState.Strike && loud++ < 4) WorldStimuli.Emit(StimKind.Fight, e.GlobalPosition, 15f, e);
        }
        _rebuildT -= d;
        if (_rebuildT > 0f) return;
        _rebuildT = 0.25f;
        Rebuild(foes);
    }

    static bool Awake(EnemyAI e) => e.State is not (AiState.Dead or AiState.Idle or AiState.Patrol or AiState.GiveUp) && !e.Dormant
                                     && e.Health != null && !e.Health.IsDead;

    static void Rebuild(List<EnemyAI> foes)
    {
        var keepLeaders = new Dictionary<EnemyAI, Squad>(_ledBy);
        All.Clear(); _of.Clear(); _ledBy.Clear();
        var awake = foes.Where(Awake).ToList();
        var seen = new HashSet<EnemyAI>();
        float r = Constants.AiSquadRadius;
        foreach (var start in awake)
        {
            if (!seen.Add(start)) continue;
            var group = new List<EnemyAI> { start };
            for (int i = 0; i < group.Count; i++)
                foreach (var o in awake)
                    if (!seen.Contains(o) && Factions.Cooperate(group[i], o) && Flat(o.GlobalPosition - group[i].GlobalPosition).Length() <= r)
                    { seen.Add(o); group.Add(o); }
            if (group.Count < 2) continue;
            var s = new Squad { Id = ++_nextId, Side = Factions.Of(start) };
            s.Members.AddRange(group.Where(m => !_routed.Contains(m)));
            if (s.Members.Count == 0) continue;
            s.Leader = s.Side == WorldSide.Corrupted
                ? s.Members.FirstOrDefault(Factions.IsWarden)
                : s.Members.FirstOrDefault(m => m.IsHandler) ?? s.Members.OrderByDescending(m => m.Health.MaxHealth).First();
            s.Planned = s.Leader != null;
            s.Target = s.Members.Select(m => m.Target?.Body).Where(b => b != null && GodotObject.IsInstanceValid(b))
                .GroupBy(b => b).OrderByDescending(g => g.Count()).FirstOrDefault()?.Key;
            if (s.Planned) AssignSlots(s);
            if (s.Leader != null && Factions.IsWarden(s.Leader)) _ledBy[s.Leader] = s;
            All.Add(s);
            foreach (var m in s.Members) _of[m] = s;
            if (!keepLeaders.ContainsKey(s.Leader ?? start)) Formed++;
        }
    }

    // ------------------------------------------------------------------ slots
    static readonly float[] CultSlots = { 0f, 1.75f, -1.75f, Mathf.Pi, 2.6f, -2.6f, 0.9f, -0.9f };   // front, then sides and back
    static readonly float[] PackSlots = { 1.05f, -1.05f, 1.9f, -1.9f, 0.55f, -0.55f, 1.45f, -1.45f }; // across the front and sides only

    static void AssignSlots(Squad s)
    {
        s.Slot.Clear();
        if (s.Target == null) return;
        var face = Facing(s.Target);
        float faceA = Mathf.Atan2(face.X, face.Z);
        var tp = s.Target.GlobalPosition;
        var free = s.Members.Where(m => !_feral.Contains(m) && m.Target?.Body == s.Target).ToList();
        bool pack = s.Side == WorldSide.Corrupted;
        if (pack && s.Leader != null && free.Remove(s.Leader)) s.Slot[s.Leader] = 0f;   // the Warden faces what it kills
        var slots = pack ? PackSlots : CultSlots;
        int si = 0;
        if (!pack && s.Leader != null && free.Remove(s.Leader)) s.Slot[s.Leader] = slots[si++];   // the Cult's leader holds the front
        while (free.Count > 0)
        {
            float off = slots[si % slots.Length] + (si >= slots.Length ? 0.3f : 0f);
            si++;
            var spot = tp + new Vector3(Mathf.Sin(faceA + off), 0f, Mathf.Cos(faceA + off)) * 4f;
            var best = free.OrderBy(m => Flat(m.GlobalPosition - spot).LengthSquared()).First();
            free.Remove(best);
            s.Slot[best] = off;
        }
    }

    static Vector3 Facing(Node3D t)
    {
        var f = -t.GlobalBasis.Z; f.Y = 0f;
        return f.LengthSquared() < 1e-4f ? Vector3.Forward : f.Normalized();
    }

    /// <summary>The combat thread's FlankTangent asks here first. True = walk this way round the target (+1 / -1, 0 = in
    /// its slot). False = no squad plan for this foe; use the even spread.</summary>
    public static bool TangentFor(EnemyAI e, Vector3 targetPos, out float sign)
    {
        sign = 0f;
        var s = Of(e);
        if (s == null || !s.Planned || _feral.Contains(e) || !s.Slot.TryGetValue(e, out float off) || s.Target == null || e.Target?.Body != s.Target) return false;
        var face = Facing(s.Target);
        float want = Mathf.Atan2(face.X, face.Z) + off;
        var me = Flat(e.GlobalPosition - targetPos);
        float have = Mathf.Atan2(me.X, me.Z);
        float diff = Mathf.Wrap(want - have, -Mathf.Pi, Mathf.Pi);
        sign = Mathf.Abs(diff) < 0.25f ? 0f : diff > 0f ? 1f : -1f;
        return true;
    }

    /// <summary>The slot angle (from the target's facing) this foe was given, for tests and the debug overlay.</summary>
    public static float? SlotOf(EnemyAI e) => Of(e) is { } s && s.Slot.TryGetValue(e, out var a) ? a : null;

    // ------------------------------------------------------------------ shouts
    public static void Callout(EnemyAI from, Vector3 at)
    {
        if (from == null || !from.IsInsideTree()) return;
        string line = Factions.IsWarden(from) ? Pick(Remiris.Story.StoryDraft.WardenCallouts) : Pick(Remiris.Story.StoryDraft.CultCallouts);
        if (line != "")
            Remiris.Feedback.DamageNumber.SpawnText(from.GetParent() ?? from, from.GlobalPosition + Vector3.Up * (from.Def.Height + 1.6f), line, new Color("#E8D9C0"));
        AiDecisionLog.Note(from.Def.Id, "callout");
        foreach (var n in from.GetTree().GetNodesInGroup("enemy"))
        {
            if (n is not EnemyAI e || e == from || !GodotObject.IsInstanceValid(e) || !Factions.Cooperate(from, e)) continue;
            if (Flat(e.GlobalPosition - from.GlobalPosition).Length() > (PacingDirector.Fight.Whiteout ? Constants.AiWhiteoutCallout : Constants.AiCalloutRadius)) continue;   // a whiteout swallows shouts
            // a Warden's howl moves its mindless pack; a cultist's shout moves only minded kin and the Cult's own
            if (!Factions.Minded(e) && !Factions.IsWarden(from)) continue;
            int before = e.CalloutsHeard;
            e.HearCallout(at);
            if (e.CalloutsHeard > before) CalloutsHeard++;
        }
    }

    static int _pick;
    static string Pick(string[] lines) => lines == null || lines.Length == 0 ? "" : lines[_pick++ % lines.Length];

    // ------------------------------------------------------------------ fallen kin
    public sealed class Corpse { public Vector3 At; public WorldSide Side; public float Age; public readonly HashSet<EnemyAI> SeenBy = new(); }
    public static readonly List<Corpse> Corpses = new();

    static void Watch(EnemyAI e)
    {
        if (!_watchedDeath.Add(e) || e.Health == null) return;
        e.Health.OnDeath += _ => OnDied(e);
        e.TreeExiting += () => _watchedDeath.Remove(e);
    }

    static void OnDied(EnemyAI e)
    {
        if (!GodotObject.IsInstanceValid(e)) return;
        var at = e.GlobalPosition;
        Corpses.Add(new Corpse { At = at, Side = Factions.Of(e) });
        if (Corpses.Count > 48) Corpses.RemoveAt(0);
        WorldStimuli.Emit(StimKind.Corpse, at, 8f, e);
        if (Factions.IsWarden(e)) WardenFell(e);
    }

    static void CorpseTick(List<EnemyAI> foes, float d)
    {
        for (int i = Corpses.Count - 1; i >= 0; i--)
        {
            Corpses[i].Age += d;
            if (Corpses[i].Age > Constants.AiCorpseSeconds) Corpses.RemoveAt(i);
        }
        if (Corpses.Count == 0 || Engine.GetPhysicsFrames() % 6 != 0) return;
        foreach (var e in foes)
        {
            if (e.State is not (AiState.Idle or AiState.Patrol or AiState.Suspicious or AiState.GiveUp) || e.Dormant || !Factions.Minded(e)) continue;
            foreach (var c in Corpses)
            {
                if (c.Side != Factions.Of(e) || c.SeenBy.Contains(e)) continue;
                var to = Flat(c.At - e.GlobalPosition);
                if (to.Length() > Constants.AiCorpseSight || to.Length() > 0.5f && Mathf.RadToDeg(e.Forward.AngleTo(to)) > e.Def.SightHalfAngleDeg) continue;
                c.SeenBy.Add(e);
                CorpseFinds++;
                e.FindCorpse(c.At);
                break;
            }
        }
    }

    // ------------------------------------------------------------------ the leaderless pack
    static void WardenFell(EnemyAI warden)
    {
        WardenFalls++;
        var s = _ledBy.TryGetValue(warden, out var led) ? led : Of(warden);
        var pack = new List<EnemyAI>();
        if (s != null) pack.AddRange(s.Members);
        // its chained and trailing beasts belong to it even when the squad has not formed yet
        foreach (var n in warden.GetTree().GetNodesInGroup("enemy"))
            if (n is EnemyAI e && GodotObject.IsInstanceValid(e) && (e.Lead == warden || e.ChainedTo == warden) && !pack.Contains(e)) pack.Add(e);
        pack.RemoveAll(e => e == warden || !GodotObject.IsInstanceValid(e) || e.Health == null || e.Health.IsDead || Factions.Of(e) != WorldSide.Corrupted || Factions.IsWarden(e));
        // AI r9: another Warden still standing with them keeps the pack: the hunters fall in behind it (no break, no rout);
        // only a Hulk chained to the fallen one loses its chain and goes berserk
        var other = s?.Members.FirstOrDefault(m => m != warden && GodotObject.IsInstanceValid(m) && m.Health != null && !m.Health.IsDead && Factions.IsWarden(m)
                                                   && Flat(m.GlobalPosition - warden.GlobalPosition).Length() <= Constants.AiSquadRadius * 2f);
        if (other != null)
        {
            foreach (var e in pack.ToList())
            {
                bool chained = e.ChainedTo == warden || e.Lead == warden || Morale.Of(e).Warden == warden;
                if ((e.Kind == EnemyAI.ThrallKind.Hulk || e.Def.Id == "thrall_hulk") && chained) continue;   // its own chain broke
                pack.Remove(e);
                if (Morale.Of(e).Warden == warden) Morale.Link(e, other);
                if (e.Lead == warden) e.Lead = other;
                Rallied++;
            }
            AiDecisionLog.Note("warden", $"fell; {other.Def.Id} keeps the pack");
        }
        if (pack.Count == 0) return;
        AiDecisionLog.Note("warden", "fell; pack of " + pack.Count + " leaderless");
        Remiris.Audio.AiSfx.Play("warden", "falls");   // the music's sting_pack_breaks
        foreach (var e in pack)
        {
            if (e.Kind == EnemyAI.ThrallKind.Hulk || e.Def.Id == "thrall_hulk")
            {   // berserk: off the chain, faster, never waits its turn
                e.SnapLeash();
                if (_feral.Add(e)) { Berserks++; Remiris.Audio.AiSfx.Play("hulk", "berserk"); }
                continue;
            }
            e.GoSlack(Hunter(e) ? Constants.AiPackPanicSeconds : Constants.AiSlackSeconds);
            if (Hunter(e)) Remiris.Audio.AiSfx.Play("pack", "panic");
            _feral.Add(e);
        }
        var hunters = pack.Where(Hunter).ToList();
        if (hunters.Count > 0 && hunters.Count <= Constants.AiPackRoutAtOrBelow)
            foreach (var h in hunters) Rout(h);
    }

    static bool Hunter(EnemyAI e) => e.Kind == EnemyAI.ThrallKind.PackHunter || e.Def.Id == "thrall_pack";

    static void Rout(EnemyAI e)
    {
        if (!_routed.Add(e)) return;
        Routs++;
        Remiris.Audio.AiSfx.Play("pack", "retreat");
        AiDecisionLog.Note(e.Def.Id, "routs");
    }

    /// <summary>Leaderless Pack Hunters that thin to a few run too; a runner that gets clear of every seat despawns. v10 polish:
    /// so does a cultist whose nerve broke (Morale): it used to run 70 m, calm down and walk back, a dead half minute mid-fight.
    /// The road director books it as one that got away.</summary>
    static void RoutTick(List<EnemyAI> foes)
    {
        if (Engine.GetPhysicsFrames() % 10 != 0) return;
        var feralHunters = foes.Where(e => _feral.Contains(e) && Hunter(e) && !_routed.Contains(e) && !e.Health.IsDead).ToList();
        foreach (var e in feralHunters)
        {
            int near = feralHunters.Count(o => Flat(o.GlobalPosition - e.GlobalPosition).Length() <= Constants.AiSquadRadius);
            if (near <= Constants.AiPackRoutAtOrBelow) Rout(e);
        }
        foreach (var e in foes.Where(e => _routed.Contains(e) || e.FleeingNow).ToList())
        {
            if (e.Health.IsDead) continue;
            float nearest = 999f;
            foreach (var a in Remiris.Coop.PlayableRoster.All)
                if (a?.Body != null && GodotObject.IsInstanceValid(a.Body)) nearest = Mathf.Min(nearest, Flat(a.Body.GlobalPosition - e.GlobalPosition).Length());
            if (e.Target?.Body != null && GodotObject.IsInstanceValid(e.Target.Body)) nearest = Mathf.Min(nearest, Flat(e.Target.Body.GlobalPosition - e.GlobalPosition).Length());
            // 12/16: no player measured (an empty roster and no target body) is not "got clear"; it used to despawn at once
            if (nearest < 999f && nearest >= Constants.AiFleeDespawn)
            {
                Escaped++;
                _routed.Remove(e); _feral.Remove(e);
                AiDecisionLog.Note(e.Def.Id, "escaped");
                e.QueueFree();
            }
        }
    }

    static Vector3 Flat(Vector3 v) => new(v.X, 0f, v.Z);
}
