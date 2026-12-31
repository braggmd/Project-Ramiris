using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Art;
using Remiris.Core;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Levels;

/// <summary>12/31 [DRAFT - Claude, PROTOTYPE numbers]: the back lanes behind the chandlers' row (Chapter 1, between "ch1_saw" and the lamp-yard,
/// enc_1_08). A porter carries a crate of the sweet smoke home. Holm: "Do it quietly. Start with whoever sells that kind of smoke."
///
/// The firm rules:
///   The lamps   he puts the crate on his knee under every lamp and looks back. Never anywhere else, unless he hears something.
///   The look    he sees whoever stands in the lane behind him with nothing in between. Low behind a crate is out of sight.
///   His ears    a run is heard from far off, a walk from near, somebody crouching hardly at all.
///   His lead    let him get too far ahead for too long and he is gone.
/// How it can end: he knocks at the yard gate and never knew (you learn the knock, and when two of them go out for the next load); he goes
/// down from behind before he has seen anybody (one fewer in the yard); he sees you, whistles, and four more come out of two doors (the yard
/// is on its feet); or you lose him. The story goes on after each. Glue: Story/CampaignLanes.cs. Numbers: Constants Porter*. Tag: porter.</summary>
public partial class PorterLane : BackStreet
{
    public enum End { None, Followed, Taken, Spotted, Lost }
    public static readonly Vector3 StartAt = new(0f, 0f, -1f);
    static readonly Vector3[] Points = { new(0f, 0f, 0f), new(0f, 0f, -20f), new(24f, 0f, -20f), new(24f, 0f, -40f), new(0f, 0f, -40f), new(0f, 0f, -52f) };
    /// <summary>How far along the lanes each lamp hangs: he stops under every one.</summary>
    public static readonly float[] Lamps = { 17f, 38f, 58f, 82f };
    /// <summary>What there is to get behind, on this side and that.</summary>
    public static readonly (float s, float side)[] Stacks = System.Linq.Enumerable.ToArray(new[] { 5f, 11f, 26f, 32f, 36f, 49f, 54f, 69f, 75f, 80f, 93f }.Select((s, i) => (s, i % 2 == 0 ? -2.05f : 2.05f)));
    public EnemyAI Porter { get; private set; }
    public List<EnemyAI> Mates { get; } = new();
    public End Outcome { get; private set; }
    public bool Spotted { get; private set; }
    /// <summary>He is stood under a lamp: with his back turned at first, then looking.</summary>
    public bool Stopped => _stop > 0f;
    public bool Looking => _stop > 0f && _stop < Constants.PorterLook;
    /// <summary>0..1: how sure he is that somebody is behind him.</summary>
    public float Sure { get; private set; }
    public float PorterAlong => Up(Porter) ? On(L(Porter)) : Length;
    public float MeAlong => On(Me);
    public int Lamp_ { get; private set; }
    Node3D _crate; float _yaw, _second, _stop, _far, _knock, _heardRest; bool _toldLook, _toldHeard, _toldFar, _hurt;

    public static PorterLane Raise(Node parent, Vector3 at, PlayerController p)
    {
        var r = new PorterLane { Name = "PorterLane", _p = p }; parent.AddChild(r); r.GlobalPosition = at; r.Build(); return r;
    }

    void Build()
    {
        Street("warrenrow", 118, Points, 3f);
        foreach (float s in Lamps) Lamp(Beside(s, 2.55f));
        // something to get behind every few steps, on this side and that
        int i = 0; foreach (var (s, side) in Stacks) { i++; Stack(Beside(s, side), YawOf(Heading(s)) + (i % 3 - 1) * 0.12f, i % 4 == 0, 40 + i); }
        // the yard gate at the end: two leaves, a wicket, and a lamp-maker's sign with nothing written on it
        var wood = Mason.Wall(new Color("#4A3826"), Pat.Boards); var iron = new Color("#26282D"); var end = Points[^1] + new Vector3(0f, 0f, -2.8f); var m = new Mason(9);
        Solid("Gate", new(3.6f, 3.2f, 0.2f), end + Vector3.Up * 1.6f, wood); m.Frame(end, 0f, () => { m.Box(new(0.5f, 3.9f, 0.5f), new(-2f, 1.95f, 0f), new Color("#6E6354"), Pat.Ashlar); m.Box(new(0.5f, 3.9f, 0.5f), new(2f, 1.95f, 0f), new Color("#6E6354"), Pat.Ashlar); m.Box(new(4.8f, 0.34f, 0.5f), new(0f, 3.4f, 0f), new Color("#4E3A28"), Pat.Planks); foreach (float y in new[] { 0.6f, 2.5f }) m.Box(new(3.5f, 0.12f, 0.06f), new(0f, y, 0.12f), iron, Pat.Metal); m.Box(new(0.05f, 2f, 0.06f), new(0.5f, 1f, 0.12f), iron); m.Lamp(new(0.26f, 0.4f, 0.26f), new(1.5f, 2.9f, 0.4f), new Color("#C79BE8")); }); m.Build(this);
        AddChild(new OmniLight3D { Position = end + new Vector3(1.5f, 2.8f, 0.8f), LightColor = new Color("#C79BE8"), LightEnergy = 1.6f, OmniRange = 8f });
        for (int k = 0; k < 4; k++) { float s = 12f + k * 24f; var h = Heading(s); var o = new Vector3(-h.Z, 0f, h.X) * 3f; var line = new Mason(60 + k); line.LampString(Along(s) - o + Vector3.Up * 4.6f, Along(s) + o + Vector3.Up * 5f, 0.35f, 3, new Color("#3A2E22"), new Color("#FFC777")); line.Build(this, 120f); }
    }

    public void Begin()
    {
        Porter = Foe("cultist", Along(10f), YawOf(Heading(10f)), "raider porter"); Mind(Porter); Porter.ErrandPace = Constants.PorterPace / Porter.Def.ChaseSpeed;
        Porter.Health.OnDamaged += (amt, _) => { if (amt > 0f) _hurt = true; };
        _crate = new Node3D { Position = new(0f, 1.05f, -0.52f) }; var m = new Mason(5); m.Box(new(0.62f, 0.44f, 0.42f), Vector3.Zero, new Color("#8C6E96"), Pat.Planks); m.Box(new(0.66f, 0.06f, 0.46f), new(0f, 0.2f, 0f), new Color("#4E3A28")); m.Build(_crate); Porter.AddChild(_crate);
        var lamp = new Mason(6); lamp.Box(new(0.12f, 0.04f, 0.12f), new(0f, 0.13f, 0f), new Color("#26282D")); lamp.Lamp(new(0.1f, 0.16f, 0.1f), new(0f, 0.03f, 0f), new Color("#FFC777")); var hang = new Node3D { Name = "HipLamp", Position = new(0.3f, 0.85f, 0.2f) }; lamp.Build(hang); hang.AddChild(new OmniLight3D { LightColor = new Color("#FFC27A"), LightEnergy = 1.6f, OmniRange = 5f }); Porter.AddChild(hang);   // so he can be followed in the dark
        Live = true; Tell?.Invoke(StoryDraft.PorterBegin);
    }

    protected override void Tick(float d)
    {
        if (_second > 0f && (_second -= d) <= 0f) { float s = Mathf.Clamp(MeAlong - 8f, 1f, Length); if (MeAlong < 6f) s = MeAlong + 9f; Out(s, (Along(MeAlong) - Along(s)).Normalized()); Tell?.Invoke(StoryDraft.PorterSecond); }
        if (Spotted) { if (_second <= 0f && !Up(Porter) && Mates.All(e => !Up(e))) Finish(End.Spotted, StoryDraft.PorterBeaten); return; }
        if (_hurt || !Up(Porter))
        {   // from behind, before he had turned round: he never gets to whistle
            Drop(); if (Up(Porter)) Porter.Health.Damage(1e5f, _p); Finish(End.Taken, StoryDraft.PorterTaken); return;
        }
        float at = PorterAlong, me = MeAlong, dist = Porter.GlobalPosition.DistanceTo(_p.GlobalPosition); _heardRest -= d;
        // what he knows
        bool low = _p.Movement.IsCrouching || _p.Movement.IsProne, seen = Looking && Sees(Porter, Constants.PorterSight) || !Stopped && Sees(Porter, 9f, 0.5f);
        Sure = seen ? Sure + d * (dist < 6f ? 3f : 1f) * (low ? 0.6f : 1f) / Constants.PorterSpot : Mathf.Max(0f, Sure - d * 0.35f);
        if (Sure >= 1f || dist < 1.1f && !low) { Whistle(); return; }
        if (!Stopped && _heardRest <= 0f && Hears(Porter, Constants.PorterEars)) { _stop = Constants.PorterLook + 0.35f; _heardRest = 4f; if (!_toldHeard) { _toldHeard = true; Tell?.Invoke(StoryDraft.PorterHeard); } }
        // where he goes
        if (_knock > 0f) { Hold(YawOf(Heading(at))); if ((_knock -= d) <= 0f) { Drop(); Porter.QueueFree(); Finish(End.Followed, StoryDraft.PorterKnock); } return; }
        if (_stop > 0f)
        {
            _stop -= d; Hold(YawOf(Looking ? -Heading(at - 0.6f) : Heading(at)));
            if (_stop <= 0f) { Porter.Freeze_(false); }
        }
        else if (Lamp_ < Lamps.Length && at >= Lamps[Lamp_] - 0.3f) { Lamp_++; _stop = Constants.PorterLook + Constants.PorterTell; Remiris.Audio.AudioHooks.Play("step_land", Porter.GlobalPosition); if (!_toldLook) { _toldLook = true; Tell?.Invoke(StoryDraft.PorterLamp); } }
        else if (at >= Length - 1.2f) { _knock = Constants.PorterKnock; Remiris.Audio.AudioHooks.Play("knock_wood", Porter.GlobalPosition); }
        else { _yaw = YawOf(Porter.Forward); Porter.RunTo(W(Along(Mathf.Min(at + 2.2f, Length - 0.4f)))); }
        // too far behind for too long
        bool far = at - me > Constants.PorterLead; _far = far ? _far + d : Mathf.Max(0f, _far - d * 2f);
        if (far && !_toldFar) { _toldFar = true; Tell?.Invoke(StoryDraft.PorterFar); }
        if (_far > Constants.PorterLose) { Drop(); Porter.QueueFree(); Finish(End.Lost, StoryDraft.PorterLost); }
    }
    void Hold(float yaw) { Porter.DropErrand(); Porter.Enter(AiState.Idle); Porter.Freeze_(true); Porter.LinearVelocity = Porter.LinearVelocity with { X = 0f, Z = 0f }; _yaw = Mathf.RotateToward(_yaw, yaw, 8f * (float)GetPhysicsProcessDeltaTime()); Porter.SetYawForTest(_yaw); }

    void Whistle()
    {
        Spotted = true; Sure = 1f; Drop(); Remiris.Audio.AudioHooks.Play("nomad_whistle", Porter.GlobalPosition); Tell?.Invoke(StoryDraft.PorterSpotted);
        float s = Mathf.Min(PorterAlong + 7f, Length - 2f);
        Out(s, -Heading(s)); _second = Constants.PorterSecond; Wake(Porter);
    }
    void Out(float s, Vector3 look) { foreach (float side in new[] { -1f, 1f }) { var e = Foe("cultist", Beside(s, side * 1.1f), YawOf(look), "raider porter"); Mates.Add(e); Wake(e); } }
    void Drop()
    {
        if (_crate == null || !IsInstanceValid(_crate)) return;
        var at = ToLocal(_crate.GlobalPosition); _crate.GetParent().RemoveChild(_crate); AddChild(_crate); _crate.Position = at; var t = CreateTween(); t.TweenProperty(_crate, "position", at with { Y = 0.22f }, 0.3f).SetEase(Tween.EaseType.In).SetTrans(Tween.TransitionType.Quad); _crate = null;
    }
    void Finish(End e, string line) { Outcome = e; Won = true; Prompt?.Invoke(""); Tell?.Invoke(line); }
    public override void DebugSettle() { foreach (var e in Mates.Append(Porter)) if (e != null && IsInstanceValid(e)) e.QueueFree(); if (!Won) Finish(End.Followed, StoryDraft.PorterKnock); }
}
