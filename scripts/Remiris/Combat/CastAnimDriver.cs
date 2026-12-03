using System.Collections.Generic;
using System.Text.Json;
using Godot;
using Remiris.AI;
using Remiris.Story;

namespace Remiris.Combat;

/// <summary>
/// v9 combat round 6: plays the cast clips (data/anim/clips_cast.json) by the hookup file (data/anim/cast_map.json).
///   Boss or Keeper: idle; each move's clip when its windup starts, sped so its hit lands on the windup end (a list of clips
///   takes turns: Cassius's two cuts, the Bellwright's two bells, the King's Shadow's three mirror cuts); broken stretched to
///   the reel; the puppet's catch and thread cut on its events; rest when a Keeper rests.
///   Companion: stance; strike, power, mend and the mark cue on its counters.
///   Wildlife: idle, walk or run by speed, attack timed to the windup, hurt, fall.
/// Story beats call Gesture (Cassius kneels, the Listener's pull, Wade's hand signs, the inhabited puppet).
/// </summary>
public partial class CastAnimDriver : Node
{
    public AnimationPlayer Anim { get; private set; }
    public string Playing { get; private set; } = "";
    public float Speed { get; private set; } = 1f;
    public int Played { get; private set; }
    JsonElement _map;
    EnemyAI _body; BossMoves _moves; Companion _comp; CompanionCombat _cc;
    int _started = -1, _strikes, _powers, _mends, _marks, _crushes;
    bool _wasBroken, _wild, _rested, _hurtHooked;
    float _holdLeft;
    readonly Dictionary<string, int> _turn = new();
    AiState _lastState = AiState.Idle;

    string S(string key) => _map.ValueKind == JsonValueKind.Object && _map.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    static T Make<T>(Node body, Node3D look, JsonElement map) where T : CastAnimDriver, new()
    {
        if (look.GetParent() == null) body.AddChild(look);
        var d = new T { Name = "CastAnim", _map = map, Anim = CombatAnim.FindPlayer(look) };
        body.AddChild(d);
        return d;
    }

    public static CastAnimDriver AttachBoss(EnemyAI e, BossMoves moves, JsonElement map, Node3D look)
    {
        var d = Make<CastAnimDriver>(e, look, map);
        d._body = e; d._moves = moves; d._started = moves?.Started ?? 0; d._crushes = e.Crushes;
        if (moves != null)
        {
            moves.OnCaught += () => d.Event("caught");
            moves.OnThreadCut += () => d.Event("thread_cut");
        }
        d.Play(d.S("idle"), 1f);
        return d;
    }

    public static CastAnimDriver AttachCompanion(Companion c, JsonElement map, Node3D look)
    {
        var d = Make<CastAnimDriver>(c, look, map);
        d._comp = c; d._cc = c.Combat;
        if (d._cc != null) { d._strikes = d._cc.Strikes; d._powers = d._cc.Powers; d._mends = d._cc.Mends; d._marks = d._cc.MarksSet; }
        d.Play(d.S("stance"), 1f);
        return d;
    }

    public static CastAnimDriver AttachWild(EnemyAI e, JsonElement map, Node3D look)
    {
        var d = Make<CastAnimDriver>(e, look, map);
        d._body = e; d._wild = true;
        d.Play(d.S("idle"), 1f);
        return d;
    }

    /// <summary>A story beat: Cassius kneels ("kneel"), the Listener reaches ("pull"), Wade signs ("point" ...).</summary>
    public bool Gesture(string name)
    {
        if (_map.ValueKind != JsonValueKind.Object || !_map.TryGetProperty("gestures", out var g) || !g.TryGetProperty(name, out var c)) return false;
        Play(c.GetString(), 1f); _holdLeft = CombatAnim.Get(c.GetString())?.Seconds ?? 1f;
        return true;
    }

    void Event(string name)
    {
        if (!IsInstanceValid(this) || _map.ValueKind != JsonValueKind.Object || !_map.TryGetProperty("events", out var ev) || !ev.TryGetProperty(name, out var c)) return;
        Play(c.GetString(), 1f); _holdLeft = CombatAnim.Get(c.GetString())?.Seconds ?? 0.5f;
    }

    void Play(string clip, float speed)
    {
        if (clip == null) return;
        Playing = clip; Speed = speed; Played++;
        if (Anim != null && Anim.HasAnimation(clip)) Anim.Play(clip, 0.08, speed);
    }

    /// <summary>The clip for a move: one name, or a list that takes turns.</summary>
    string MoveClip(string id)
    {
        if (_map.ValueKind != JsonValueKind.Object || !_map.TryGetProperty("moves", out var mv) || !mv.TryGetProperty(id, out var c)) return null;
        if (c.ValueKind == JsonValueKind.String) return c.GetString();
        int n = c.GetArrayLength(); if (n == 0) return null;
        int i = _turn.TryGetValue(id, out var t) ? t : 0; _turn[id] = i + 1;
        return c[i % n].GetString();
    }

    public override void _Process(double delta)
    {
        float d = (float)delta;
        if (_holdLeft > 0f) { _holdLeft -= d; return; }
        if (_moves != null) BossTick();
        else if (_cc != null) CompanionTick();
        else if (_wild) WildTick();
    }

    void BossTick()
    {
        if (_body == null || !IsInstanceValid(_body) || !IsInstanceValid(_moves)) return;
        if (!_rested && S("rest") is { } rest && (_body.Health.IsDead || _moves.Withdrawn)) { _rested = true; Play(rest, 1f); return; }
        if (_rested) return;
        bool broken = _body.PostureBroken;
        if (broken && !_wasBroken && S("broken") is { } bc)
        {
            var c = CombatAnim.Get(bc);
            Play(bc, c == null ? 1f : c.Seconds / Mathf.Max(0.1f, _body.BrokenT));
        }
        _wasBroken = broken;
        if (broken) return;
        if (_moves.Started != _started && _moves.Current != null)
        {
            _started = _moves.Started;
            var clip = MoveClip(_moves.Current.Id);
            if (clip != null)
            {
                var c = CombatAnim.Get(clip);
                float windup = _moves.Current.Windup * Remiris.Core.CombatAssists.LeadMult;
                Play(clip, c != null && c.Hit > 0f && windup > 0.05f ? c.Hit / windup : 1f);
            }
            return;
        }
        if (_moves.Now == BossMoves.Step.Idle && Playing != S("idle") && (Anim == null || !Anim.IsPlaying() || _moves.StepLeft <= 0f && Playing != S("idle")))
            if (Anim == null || !Anim.IsPlaying()) Play(S("idle"), 1f);
    }

    void CompanionTick()
    {
        if (!IsInstanceValid(_comp)) return;
        string clip = null; float speed = 1f;
        if (_cc.Strikes > _strikes) { _strikes = _cc.Strikes; clip = S("strike"); }
        else if (_cc.Mends > _mends) { _mends = _cc.Mends; clip = S("mend") ?? S("power"); }
        else if (_cc.Powers > _powers) { _powers = _cc.Powers; clip = S("power"); }
        else if (_cc.MarksSet > _marks) { _marks = _cc.MarksSet; clip = S("mark"); }
        if (clip != null) { Play(clip, speed); return; }
        if (Anim == null || !Anim.IsPlaying() || Playing == S("stance")) { if (Playing != S("stance")) Play(S("stance"), 1f); }
    }

    void WildTick()
    {
        if (_body == null || !IsInstanceValid(_body)) return;
        if (!_hurtHooked) { _hurtHooked = true; _body.Health.OnDamaged += (amt, _) => { if (amt > 0f && IsInstanceValid(this) && !_body.Health.IsDead) { Play(S("hurt"), 1f); _holdLeft = 0.3f; } }; }
        if (_body.Health.IsDead) { if (Playing != S("fall")) Play(S("fall"), 1f); return; }
        var s = _body.State;
        if (s == AiState.Windup && _lastState != AiState.Windup)
        {
            var c = CombatAnim.Get(S("attack"));
            Play(S("attack"), CombatAnim.SpeedFor(c, _body.WindupLen));
        }
        else if (s is not (AiState.Windup or AiState.Strike))
        {
            float v = new Vector2(_body.LinearVelocity.X, _body.LinearVelocity.Z).Length();
            string want = v > 3.5f ? S("run") : v > 0.4f ? S("walk") : S("idle");
            if (want != null && want != Playing && (Anim == null || !Anim.IsPlaying() || Playing == S("idle") || Playing == S("walk") || Playing == S("run"))) Play(want, 1f);
        }
        _lastState = s;
    }
}
