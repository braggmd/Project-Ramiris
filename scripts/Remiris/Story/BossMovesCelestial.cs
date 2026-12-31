using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.Shared;

namespace Remiris.Story;

/// <summary>[DRAFT - Claude, combat 12/04] The seven sins as the Celestial plays them: each game and mote is one sin,
/// and each sin is answered by its virtue's power (Virtues.cs pairs; the tier 1 games' sins from celestial.json).
/// So every one of the seven powers has a job in the final fight.</summary>
public static class CelestialSins
{
    public sealed record Sin(string Game, string Id, string Virtue, string Power, Polarity Pol);

    public static readonly Sin[] Seven =
    {
        new("swallow", "gluttony", "Temperance", "pyre", Polarity.Thermal),
        new("lure", "desire", "Chastity", "hoarfrost", Polarity.Kinetic),
        new("lull", "sloth", "Diligence", "volt", Polarity.Electrostatic),
        new("mirror", "envy", "Kindness", "aqua", Polarity.Aqua),
        new("gather", "greed", "Charity", "thrum", Polarity.Resonant),
        new("fold", "pride", "Humility", "draw", Polarity.Gravitational),
        new("sweep", "wrath", "Patience", "dawnlight", Polarity.Luminous),
    };

    public static Sin ByPower(Polarity p) => Seven.First(s => s.Pol == p);
    public static Sin ByGame(string game) => Seven.FirstOrDefault(s => s.Game == game);

    /// <summary>The virtue the player leans on most (highest meter), as an index into Seven; -1 when none is above 0.</summary>
    public static int Leaned(System.Func<string, float> meter = null)
    {
        meter ??= Remiris.Systems.Virtues.Meter;
        int best = -1; float top = 0f;
        for (int i = 0; i < Seven.Length; i++) { float m = meter(Seven[i].Power); if (m > top) { top = m; best = i; } }
        return best;
    }
}

/// <summary>[DRAFT - Claude, combat 12/04] The Celestial's tiers 2 and 3 as runnable fights (celestial.json fight block,
/// the story thread's cel_* lines). Tier 2 (celestial_sky): outside time in the stopped sky, health phases at 0.66 and
/// 0.33, sky tears, the seven sins motes (each cancelled by its virtue's power), the horizon fold (be on a perch), the
/// mirror flight (change direction), and at 0 health the pull down to the land. Tier 3 (celestial_land): the sin storm
/// reads the player's virtues, and both bars lock at 15% (the stalemate). Both tiers: a perfect dodge steps through
/// time (the attack stops 1.5 s, 3 s cooldown) and once per phase the hit that would take the player below 20% is
/// undone. Numbers PROTOTYPE.</summary>
public partial class BossMoves
{
    public bool OutsideTime => Data.Id is "celestial_sky" or "celestial_land";
    public int StepThroughs { get; private set; }
    public int Undone { get; private set; }
    public int TearsOpened { get; private set; }
    public int TearHits { get; private set; }
    public int MotesHit { get; private set; }
    public int MotesCancelled { get; private set; }
    public int MotesDodged { get; private set; }
    public int FoldCrushes { get; private set; }
    public int FoldPerched { get; private set; }
    public int EchoStrikes { get; private set; }
    public int EchoHits { get; private set; }
    public int StormHits { get; private set; }
    public float LastStormMult { get; private set; } = 1f;
    public bool PulledDown { get; private set; }
    /// <summary>The sins answered by their virtue's power this fight (a mote cancelled, a game answered).</summary>
    public readonly HashSet<string> SinsAnswered = new();
    /// <summary>Tier 2 ended: both fall to the land (the orchestrator starts tier 3).</summary>
    public event System.Action OnPullDown;
    /// <summary>A cel_* line the fight wants played (the orchestrator or level plays it once).</summary>
    public event System.Action<string> OnCelLine;
    /// <summary>Tests: the virtue meter read (defaults to Virtues.Meter).</summary>
    public System.Func<string, float> VirtueMeter;
    /// <summary>Tests and the orchestrator: the final king's run (every virtue seen): the sin storm has no sin to read.</summary>
    public bool SevenSeen;

    float _stepCool, _celClock;
    bool _celHooked;
    readonly HashSet<int> _undoStages = new();
    readonly List<(float t, Vector3 at)> _trail = new();
    sealed class Mote { public CelestialSins.Sin Sin; public float At; public bool Done, Cancelled; public MeshInstance3D Look; }
    readonly List<Mote> _motes = new();
    int _tearsDone, _echoDone; bool _foldDone;
    Vector3 _tearDir, _tearAt;

    /// <summary>12/31: the power that puts out the next mote on its way, or none (the fight bot reads the colours a player sees).</summary>
    public Polarity? NextMote => Current?.Kind == "sin_orbs" && Now == Step.Active ? _motes.FirstOrDefault(m => !m.Done && !m.Cancelled)?.Sin.Pol : null;

    void CelTick(float d)
    {
        if (!OutsideTime) return;
        _celClock += d;
        if (_stepCool > 0f) _stepCool -= d;
        HealthStages();
        CelHook();
        _trail.Add((_celClock, _p.GlobalPosition));
        while (_trail.Count > 0 && _trail[0].t < _celClock - 2f) _trail.RemoveAt(0);
        if (Now != Step.Active && _motes.Count > 0) ClearMotes();
    }

    /// <summary>Phases whose trigger is "health_X" open when its health falls to X of its max (only the Celestial's tiers use them).</summary>
    void HealthStages()
    {
        if (Body?.Health == null) return;
        float frac = Body.Health.Current / Mathf.Max(1f, Body.Health.MaxHealth);
        foreach (var ph in Data.Phases)
            if (ph.Stage > Stage && ph.Trigger.StartsWith("health_")
                && float.TryParse(ph.Trigger[7..], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var at) && frac <= at)
            {
                EnterStage(ph.Stage);
                if (ph.Bark.Length > 0) OnCelLine?.Invoke(ph.Bark);
            }
    }

    void CelHook()
    {
        if (_celHooked || _p?.Health == null) return;
        _celHooked = true;
        var ph = _p.Health; var hb = Body.Health; var me = this;
        System.Action<float, Node> playerHurt = (amt, src) =>
        {
            if (!IsInstanceValid(me) || amt <= 0f) return;
            float floor = ph.MaxHealth * Constants.CelUndoBelow;
            if (Data.Id == "celestial_land" && Withdrawn) { if (ph.Current < ph.MaxHealth * Data.WithdrawAt) ph.SetCurrent(ph.MaxHealth * Data.WithdrawAt); return; }   // the stalemate locks both bars
            if (ph.Current < floor && ph.Current + amt >= floor * 0.999f && _undoStages.Add(Stage))
            {   // once a phase: the world rewinds the hit
                ph.SetCurrent(ph.Current + amt);
                Undone++; LastTell = "the hit rewinds";
            }
            else if (Data.Id == "celestial_land" && ph.Current < ph.MaxHealth * Data.WithdrawAt) ph.SetCurrent(ph.MaxHealth * Data.WithdrawAt);   // the player's bar locks at the stalemate line too
        };
        ph.OnDamaged += playerHurt;
        System.Action<float, Node> bodyHurt = (amt, src) =>
        {
            if (!IsInstanceValid(me) || Data.Id != "celestial_sky" || PulledDown) return;
            float floor = hb.MaxHealth * Constants.CelPullDownAt;
            if (hb.Current <= floor) { hb.SetCurrent(Mathf.Max(1f, floor)); PullDown(); }
        };
        hb.OnDamaged += bodyHurt;
        TreeExiting += () => { if (IsInstanceValid(ph)) ph.OnDamaged -= playerHurt; if (IsInstanceValid(hb)) hb.OnDamaged -= bodyHurt; };
    }

    /// <summary>Tier 2 ends: it drags you both down onto the Endless Reach.</summary>
    public void PullDown()
    {
        if (PulledDown) return;
        PulledDown = true;
        Body.Health.GodMode = true;
        CalmLeft = 9999f;
        LastTell = "the land rushes up";
        StoryFlags.Set("celestial.pulled_down");
        OnCelLine?.Invoke("cel_t2_pull_down");
        OnPullDown?.Invoke();
    }

    /// <summary>Called first when a move lands. True: it handled the landing (result in miss).</summary>
    bool CelLand(Vector3 me, out bool miss)
    {
        miss = false;
        if (!OutsideTime || Current == null) return false;
        // a perfect dodge as it lands: time stops round the attack
        if (_p.Invulnerable && _stepCool <= 0f && Current.Kind != "pull_down")
        {
            _stepCool = Constants.CelStepCooldown;
            StepThroughs++;
            if (StepThroughs == 1) OnCelLine?.Invoke("cel_t2_step_through");
            CalmLeft = Mathf.Max(CalmLeft, Constants.CelStepSeconds);
            Body.ForceBreak(Constants.CelStepSeconds);   // it hangs in the air: strike it unopposed
            LastTell = "time stops";
            miss = true;
            return true;
        }
        switch (Current.Kind)
        {
            case "sky_tear":
            {
                var to = _p.GlobalPosition - me; to.Y = 0f;
                var fwd = to.LengthSquared() > 0.01f ? to.Normalized() : Vector3.Forward;
                _tearDir = new Vector3(-fwd.Z, 0f, fwd.X);   // the cracks run across the line between you
                _tearAt = _rushAim;
                _tearsDone = 0;
                _landHandled = true;
                return true;
            }
            case "sin_orbs":
                ClearMotes();
                for (int i = 0; i < CelestialSins.Seven.Length; i++)
                    _motes.Add(new Mote { Sin = CelestialSins.Seven[i], At = Current.Active * (i + 1) / (CelestialSins.Seven.Length + 1f), Look = MoteLook(CelestialSins.Seven[i]) });
                _landHandled = true;
                return true;
            case "horizon_fold":
                _foldDone = false; _landHandled = true; return true;
            case "mirror_flight":
                _echoDone = 0; _landHandled = true; return true;
            case "pull_down":
                PullDown(); _landHandled = true; return true;
        }
        if (Current.Id == "sin_storm")
        {
            var to = _p.GlobalPosition - me; to.Y = 0f;
            bool inRange = to.Length() <= Current.Range;
            if (!inRange || _p.Invulnerable) { miss = true; return true; }
            int sector = Mathf.PosMod(Mathf.FloorToInt(Mathf.PosMod(Mathf.Atan2(to.Z, to.X), Mathf.Tau) / (Mathf.Tau / 7f)), 7);
            int leaned = CelestialSins.Leaned(VirtueMeter);
            LastStormMult = SevenSeen || sector == leaned ? Constants.CelStormVirtueMult : 1f;
            OnCelLine?.Invoke("cel_sin_" + CelestialSins.Seven[sector].Id);
            _hpCel = _p.Health.Current;
            Hurt(Current.Damage * LastStormMult);
            StormHits++;
            _landHandled = true;
            return true;
        }
        return false;
    }

    /// <summary>Which sector of the sin storm a point is in (0..6, CelestialSins.Seven order), round the body.</summary>
    public int StormSector(Vector3 at)
    {
        var to = at - Body.GlobalPosition; to.Y = 0f;
        return Mathf.PosMod(Mathf.FloorToInt(Mathf.PosMod(Mathf.Atan2(to.Z, to.X), Mathf.Tau) / (Mathf.Tau / 7f)), 7);
    }

    void Hurt(float dmg)
    {
        _p.Health.Damage(dmg * Remiris.Systems.DifficultyRows.FoeDamageMult(!_p.ChildMode), Body);
        if (_p.Health.Current < _hpCel - 0.01f && _celClock - _caughtLineAt > 60f) { _caughtLineAt = _celClock; OnCelLine?.Invoke("cel_t2_caught"); }
    }
    float _hpCel = float.MaxValue, _caughtLineAt = -999f;

    /// <summary>The active part of the tier 2 moves, over time.</summary>
    void CelActive(float d)
    {
        if (!OutsideTime || Current == null || Now != Step.Active) return;
        _hpCel = _p.Health.Current;
        float el = Current.Active - _t;
        switch (Current.Kind)
        {
            case "sky_tear":
                while (_tearsDone < 3 && el >= Current.Active * _tearsDone / 3f)
                {
                    float off = _tearsDone switch { 0 => 0f, 1 => Constants.CelTearGap, _ => -Constants.CelTearGap };
                    var line = _tearAt + _tearDir.Cross(Vector3.Up) * off;
                    var rel = _p.GlobalPosition - line; rel.Y = 0f;
                    float across = Mathf.Abs(rel.Dot(_tearDir.Cross(Vector3.Up)));
                    TearsOpened++; _tearsDone++;
                    if (across <= Constants.CelTearWidth && !_p.Invulnerable) { TearHits++; Hurt(Current.Damage); }
                }
                break;
            case "sin_orbs":
                foreach (var m in _motes)
                {
                    if (m.Look != null && IsInstanceValid(m.Look))
                    {
                        float k = Mathf.Clamp(el / Mathf.Max(0.01f, m.At), 0f, 1f);
                        m.Look.GlobalPosition = Body.GlobalPosition.Lerp(_p.GlobalPosition, k) + Vector3.Up * (1.5f + Mathf.Sin(k * Mathf.Pi) * 2f);
                        m.Look.Visible = !m.Done;
                    }
                    if (m.Done || el < m.At) continue;
                    m.Done = true;
                    if (m.Cancelled) continue;
                    if (_p.Invulnerable) { MotesDodged++; continue; }
                    MotesHit++;
                    OnCelLine?.Invoke("cel_sin_" + m.Sin.Id);
                    Hurt(Current.Damage);
                }
                break;
            case "horizon_fold":
                if (!_foldDone && el >= Current.Active - 0.05f)
                {
                    _foldDone = true;
                    if (Perched(_p.GlobalPosition)) FoldPerched++;
                    else { FoldCrushes++; Hurt(Current.Damage); _p.Stagger(Constants.BossUnblockableStagger, Vector3.Zero); }
                }
                break;
            case "mirror_flight":
                while (_echoDone < 3 && el >= Current.Active * (_echoDone + 1) / 4f)
                {
                    _echoDone++; EchoStrikes++;
                    var past = _trail.LastOrDefault(x => x.t <= _celClock - Constants.CelEchoLag);
                    if (past.t <= 0f && _trail.Count > 0) past = _trail[0];
                    var rel = _p.GlobalPosition - past.at; rel.Y = 0f;
                    if (rel.Length() <= Constants.CelEchoRadius && !_p.Invulnerable) { EchoHits++; Hurt(Current.Damage); }
                }
                break;
        }
    }

    /// <summary>A cast by any seat: during the motes, it cancels the first mote of its sin still coming.</summary>
    void CelCast(Polarity pol)
    {
        if (!OutsideTime || Current?.Kind != "sin_orbs" || Now != Step.Active) return;
        var m = _motes.FirstOrDefault(x => !x.Done && !x.Cancelled && x.Sin.Pol == pol);
        if (m == null) return;
        m.Cancelled = true; m.Done = true; MotesCancelled++;
        SinsAnswered.Add(m.Sin.Id);
        if (m.Look != null && IsInstanceValid(m.Look))
        {
            if (Remiris.Levels.BossArenaChemistry.SetState is { } st) st(m.Look, "cancel"); else m.Look.Visible = false;
        }
    }

    /// <summary>Tier 1: a game caught the player. Thrown 6 m back, nothing lost; the level undoes the step.</summary>
    public void CelCatch()
    {
        var away = _p.GlobalPosition - Body.GlobalPosition; away.Y = 0f;
        away = away.LengthSquared() > 0.01f ? away.Normalized() : -Body.GlobalBasis.Z;
        ThrowBack(away);
        Caught++;
        LastTell = "caught";
        OnCaught?.Invoke();
    }

    /// <summary>12/31: thrown along the floor and stopped by what stands there (it put the player inside the stair's stone, with no way out).</summary>
    void ThrowBack(Vector3 away)
    {
        if (!_p.IsInsideTree()) { _p.GlobalPosition += away * Constants.CelCaughtKnockback; return; }
        _p.MoveAndCollide(Vector3.Up * 0.3f); _p.MoveAndCollide(away * Constants.CelCaughtKnockback); _p.MoveAndCollide(Vector3.Down * 0.3f);
    }

    /// <summary>Tests: a cast of this power just now.</summary>
    public void DebugCelCast(Polarity pol) => CelCast(pol);

    /// <summary>A perch in the stopped sky (birds and clouds hung in the air): the arena's "perch" props.</summary>
    public bool Perched(Vector3 at)
    {
        var arena = Remiris.Levels.BossArenaChemistry.Active;
        if (arena == null) return false;
        foreach (var pr in arena.Props)
            if (pr.Kind == "perch") { var r = at - pr.At; r.Y = 0f; if (r.Length() <= Constants.CelPerchRadius && Mathf.Abs(at.Y - pr.At.Y) <= 2.5f) return true; }
        return false;
    }

    MeshInstance3D MoteLook(CelestialSins.Sin s)
    {
        if (!IsInsideTree()) return null;
        var mat = new StandardMaterial3D { AlbedoColor = PolarityVisuals.Color(s.Pol), EmissionEnabled = true, Emission = PolarityVisuals.Color(s.Pol), EmissionEnergyMultiplier = 2f, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
        var m = new MeshInstance3D { Name = "SinMote_" + s.Id, Mesh = new SphereMesh { Radius = 0.35f, Height = 0.7f, Material = mat } };
        (GetTree().CurrentScene ?? GetParent()).AddChild(m);
        Remiris.Levels.BossArenaChemistry.DressMote?.Invoke(m);   // art: the crowned orb
        m.GlobalPosition = Body.GlobalPosition + Vector3.Up * 2f;
        return m;
    }

    void ClearMotes()
    {
        foreach (var m in _motes) if (m.Look != null && IsInstanceValid(m.Look)) m.Look.QueueFree();
        _motes.Clear();
    }
}
