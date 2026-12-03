using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Characters;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Coop;

/// <summary>
/// v9 co-op (OPTION, [DRAFT - Claude], PROTOTYPE numbers): tandem moves. When both players land a weave art on the same
/// foe within CoopTuning.TandemWindow seconds, the two arts meet and a tandem move goes off on that foe, once per foe per
/// CoopTuning.TandemCooldown. Every pair of the seven powers has its own (21), and the same power from both players echoes it.
/// Solo it never fires: it needs two different players. Names and effects are mine, for Oriid to replace.
/// The tandem acts through the same doors as everything else: posture (EnemyAI.TakePosture), statuses (StatusHost),
/// the world (ElementWorld) and health. It deals no damage of its own beyond what the row says.
/// </summary>
public static class TandemArts
{
    public sealed record Row(string Name, string Does, float Posture = 0f, float Damage = 0f, float Stun = 0f, float Radius = 0f,
        string Status = "", float StatusSeconds = 0f, Polarity? World = null, float WorldStrength = 1f, float Blast = 0f,
        float Pull = 0f, float HealShare = 0f, bool Crush = false);

    static string Key(Polarity a, Polarity b) => a <= b ? $"{a}+{b}" : $"{b}+{a}";

    /// <summary>The 21 pairs. Radius 0 = the one foe; otherwise every foe within it.</summary>
    public static readonly Dictionary<string, Row> Pairs = new()
    {
        [Key(Polarity.Thermal, Polarity.Kinetic)] = new("Steam crack", "fire on frost cracks the foe open: a burst of steam and a deep posture crack",
            Posture: 45f, Status: StatusIds.Steam, StatusSeconds: 3f, World: Polarity.Thermal, WorldStrength: 0.8f),
        [Key(Polarity.Thermal, Polarity.Electrostatic)] = new("Arc bloom", "the charge catches the flame and it blooms: everything close is thrown and set alight",
            Damage: 18f, Radius: 3f, Status: StatusIds.Burn, StatusSeconds: 3f, Blast: 1.2f),
        [Key(Polarity.Thermal, Polarity.Aqua)] = new("Scald veil", "water on fire: a cloud of steam that soaks and blinds everyone near",
            Radius: 4f, Status: StatusIds.Dazzled, StatusSeconds: 2.5f, World: Polarity.Aqua, WorldStrength: 1f),
        [Key(Polarity.Thermal, Polarity.Resonant)] = new("Bellows", "the ring fans the flame: fire runs out round the foe and it reels",
            Posture: 30f, Radius: 3f, Status: StatusIds.Burn, StatusSeconds: 3f, World: Polarity.Thermal, WorldStrength: 1.3f),
        [Key(Polarity.Thermal, Polarity.Gravitational)] = new("Ember tether", "the hook drags the burning foe and every foe near it into one blaze",
            Radius: 5f, Pull: 3f, Status: StatusIds.Burn, StatusSeconds: 3f),
        [Key(Polarity.Thermal, Polarity.Luminous)] = new("Sunfire", "dawn and flame together: foes near are dazzled and burn",
            Radius: 4f, Status: StatusIds.Dazzled, StatusSeconds: 2f, World: Polarity.Thermal, WorldStrength: 0.7f, Damage: 8f),
        [Key(Polarity.Kinetic, Polarity.Electrostatic)] = new("Glass shock", "frozen and charged: the foe goes rigid and its guard shatters",
            Posture: 35f, Stun: 1.2f),
        [Key(Polarity.Kinetic, Polarity.Aqua)] = new("Deep freeze", "soaked and chilled at once, the foe freezes solid and the ground round it ices over",
            Stun: 2f, Status: StatusIds.Frozen, StatusSeconds: 2f, World: Polarity.Kinetic, WorldStrength: 1.2f),
        [Key(Polarity.Kinetic, Polarity.Resonant)] = new("Shatterbell", "the note finds the frost: the foe's posture breaks outright", Crush: true),
        [Key(Polarity.Kinetic, Polarity.Gravitational)] = new("Ice anchor", "the hook pins the frozen foe to the ground", Stun: 1.6f, Posture: 20f),
        [Key(Polarity.Kinetic, Polarity.Luminous)] = new("Frost prism", "light splits through the ice: every foe near is dazzled",
            Radius: 5f, Status: StatusIds.Dazzled, StatusSeconds: 2.5f),
        [Key(Polarity.Electrostatic, Polarity.Aqua)] = new("Live tide", "the soak carries the charge: everyone standing near is shocked still",
            Radius: 4f, Stun: 0.9f, Status: StatusIds.Charged, StatusSeconds: 3f, World: Polarity.Electrostatic, WorldStrength: 1f),
        [Key(Polarity.Electrostatic, Polarity.Resonant)] = new("Thunderclap", "charge and note go off together: a clap that throws every foe close",
            Posture: 25f, Radius: 3.5f, Blast: 1.4f),
        [Key(Polarity.Electrostatic, Polarity.Gravitational)] = new("Lightning reel", "the hook runs down the charge and reels in every foe near",
            Radius: 6f, Pull: 4f, Stun: 0.5f),
        [Key(Polarity.Electrostatic, Polarity.Luminous)] = new("Sunbolt", "a white bolt: foes near are revealed and stunned",
            Radius: 5f, Stun: 0.7f, Status: StatusIds.Revealed, StatusSeconds: 6f),
        [Key(Polarity.Aqua, Polarity.Resonant)] = new("Riptide ring", "the note rolls the water out: foes near are soaked and knocked back",
            Radius: 4f, Posture: 15f, Status: StatusIds.Wet, StatusSeconds: 6f, Blast: 0.8f),
        [Key(Polarity.Aqua, Polarity.Gravitational)] = new("Drowning knot", "the current and the hook drag every foe near into a knot",
            Radius: 6f, Pull: 4f, Status: StatusIds.Wet, StatusSeconds: 6f),
        [Key(Polarity.Aqua, Polarity.Luminous)] = new("Dawn spring", "water and light mend: both of you are healed", HealShare: 0.15f, Status: StatusIds.Revealed, StatusSeconds: 5f),
        [Key(Polarity.Resonant, Polarity.Gravitational)] = new("Hammer and anvil", "pulled onto the note: a huge posture hit", Posture: 60f, Pull: 1.5f),
        [Key(Polarity.Resonant, Polarity.Luminous)] = new("Clarion", "a ringing light: every foe near is revealed and rattled",
            Radius: 6f, Posture: 15f, Status: StatusIds.Revealed, StatusSeconds: 6f),
        [Key(Polarity.Gravitational, Polarity.Luminous)] = new("Blinding hook", "the dazzled foe is dragged out of its stance", Posture: 30f, Pull: 2f, Status: StatusIds.Dazzled, StatusSeconds: 2f),
    };

    /// <summary>Both players weave the same power: its echo.</summary>
    public static Row Echo(Polarity p) => new($"Twin {Remiris.Combat.WeaveArts.Table[p].Name.ToLowerInvariant()}",
        "the same art from both of you at once: it lands twice as hard on the foe's guard", Posture: 30f);

    // VFX ids from the art thread (Claude/art/Coop_tandem_moves_looks_v1_OPTION.md): KT_fx_tandem_<a>_<b> in power order
    // py ho vo aq th dr da; a seat-coloured mark decal on the first foe for the window; a thread between the players.
    static readonly Polarity[] FxOrder = { Polarity.Thermal, Polarity.Kinetic, Polarity.Electrostatic, Polarity.Aqua, Polarity.Resonant, Polarity.Gravitational, Polarity.Luminous };
    static readonly string[] FxCode = { "py", "ho", "vo", "aq", "th", "dr", "da" };
    public static string Fx(Polarity a, Polarity b)
    {
        int i = System.Array.IndexOf(FxOrder, a), j = System.Array.IndexOf(FxOrder, b);
        if (i > j) (i, j) = (j, i);
        return $"KT_fx_tandem_{FxCode[i]}_{FxCode[j]}";
    }
    public static string MarkFx(int seat) => seat == 0 ? "KT_fx_tandem_mark_p1" : "KT_fx_tandem_mark_p2";
    public const string ThreadFx = "KT_fx_tandem_thread";
    /// <summary>The effect id of the last tandem (the VFX layer plays it on Went).</summary>
    public static string LastFx { get; private set; } = "";

    public static Row For(Polarity a, Polarity b) => a == b ? Echo(a) : Pairs.TryGetValue(Key(a, b), out var r) ? r : null;

    sealed class Mark { public Polarity Power; public ulong Weaver; public double At; }
    static readonly Dictionary<ulong, List<Mark>> _marks = new();
    static readonly Dictionary<ulong, double> _cooldown = new();
    /// <summary>The clock (seconds). Tests may replace it.</summary>
    public static Func<double> Now = () => Time.GetTicksMsec() / 1000.0;

    public static int Fired { get; private set; }
    public static string Last { get; private set; } = "";
    public static readonly Dictionary<string, int> Counts = new();
    /// <summary>Raised with the tandem's name, the foe and the two weavers.</summary>
    public static event Action<string, Node, Node3D, Node3D> Went;
    public static void Reset() { _marks.Clear(); _cooldown.Clear(); Fired = 0; Last = ""; Counts.Clear(); }

    /// <summary>A weave art landed on a foe (WeaveArts.Apply calls this). Returns the tandem that went off, or null.</summary>
    public static Row Note(Polarity p, Node target, Node3D weaver)
    {
        if (target == null || weaver == null || !GodotObject.IsInstanceValid(target)) return null;
        double now = Now();
        ulong id = target.GetInstanceId(), me = weaver.GetInstanceId();
        if (_marks.Count > 64) Prune(now);
        if (!_marks.TryGetValue(id, out var list)) _marks[id] = list = new();
        list.RemoveAll(m => now - m.At > CoopTuning.TandemWindow);
        var partner = list.LastOrDefault(m => m.Weaver != me);
        list.RemoveAll(m => m.Weaver == me);
        list.Add(new Mark { Power = p, Weaver = me, At = now });
        if (partner == null || _cooldown.TryGetValue(id, out var cd) && now < cd) return null;
        var row = For(partner.Power, p);
        if (row == null) return null;
        LastFx = Fx(partner.Power, p);
        _cooldown[id] = now + CoopTuning.TandemCooldown;
        list.Clear();
        var other = GodotObject.InstanceFromId(partner.Weaver) as Node3D;
        Fire(row, target, weaver, other);
        return row;
    }

    /// <summary>Drops marks and cooldowns that ran out (foes die and are freed; solo play only ever leaves one mark each).</summary>
    static void Prune(double now)
    {
        foreach (var k in _marks.Where(kv => kv.Value.All(m => now - m.At > CoopTuning.TandemWindow)).Select(kv => kv.Key).ToList()) _marks.Remove(k);
        foreach (var k in _cooldown.Where(kv => now >= kv.Value).Select(kv => kv.Key).ToList()) _cooldown.Remove(k);
    }
    public static int Tracked => _marks.Count;

    static void Fire(Row r, Node target, Node3D weaver, Node3D other)
    {
        Fired++; Last = r.Name; Counts[r.Name] = Counts.TryGetValue(r.Name, out var n) ? n + 1 : 1;
        var center = (target as Node3D)?.GlobalPosition ?? weaver.GlobalPosition;
        var foes = new List<Node>();
        if (r.Radius > 0f && target.IsInsideTree())
        {
            foreach (var e in target.GetTree().GetNodesInGroup("enemy"))
                if (e is Node3D b && GodotObject.IsInstanceValid(b) && b.GlobalPosition.DistanceTo(center) <= r.Radius) foes.Add(b);
            if (!foes.Contains(target)) foes.Add(target);
        }
        else foes.Add(target);
        foreach (var f in foes)
        {
            var host = StatusHost.FindOn(f);
            if (host == null || !host.Living || host.IsAlly) continue;
            if (r.Status.Length > 0) host.SetTimed(r.Status, 1, r.StatusSeconds);
            if (r.Stun > 0f) host.EnsureStun(r.Stun);
            if (r.Damage > 0f) HealthComponent.FindOn(f)?.Damage(r.Damage, weaver);
            if (r.Crush && f is Remiris.AI.EnemyAI ai) ai.AddPosture(ai.PostureMax * 2f, weaver);
            else if (r.Posture > 0f) Remiris.AI.EnemyAI.TakePosture(f, r.Posture, weaver, false, Vector3.Zero);
            if (r.Pull > 0f && f != target && f is Node3D fb)
            {
                var to = center - fb.GlobalPosition; to.Y = 0f;
                float step = Mathf.Min(r.Pull, Mathf.Max(0f, to.Length() - 1.2f));
                if (step > 0f) fb.GlobalPosition += to.Normalized() * step;
            }
        }
        if (r.World is Polarity w) ElementWorld.ApplyElementAt(center, w, r.WorldStrength, Mathf.Max(r.Radius, 2f), weaver);
        if (r.Blast > 0f) ElementWorld.Blast(center, Mathf.Max(r.Radius, 2.5f), r.Blast, weaver);
        if (r.HealShare > 0f)
            foreach (var p in new[] { weaver, other })
                if (p != null && GodotObject.IsInstanceValid(p) && HealthComponent.FindOn(p) is { } h) h.Heal(h.MaxHealth * r.HealShare);
        if (weaver is Remiris.Player.PlayerController pc) pc.Post(CoopText.Tandem(r.Name));
        if (other is Remiris.Player.PlayerController po) po.Post(CoopText.Tandem(r.Name));
        Remiris.Audio.AudioHooks.Play("sting_chase");
        Went?.Invoke(r.Name, target, weaver, other);
    }
}
