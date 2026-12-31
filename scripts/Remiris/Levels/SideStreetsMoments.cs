using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Art;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Story;
using Remiris.Systems;
using Remiris.World;

namespace Remiris.Levels;

/// <summary>[DRAFT - Claude] 12/31. Small things that happen in the lanes while the player walks one. One at a time, minutes apart, never
/// in a fight, a talk or beside another street moment, and every one can be walked past:
///   load (by day): a porter's things roll across the lane. Pick them up.
///   hen (by day): a loose hen. It runs in bursts, and hardly notices somebody crouched.
///   lamp (dusk and night): a lamp the wind keeps putting out. Stand on the windy side, or light it with a Pyro cast.
///   walk (night): somebody who would rather not walk the lane alone. Go with them to its end.
///   prowler (night): somebody trying the gates. They run when they see you; sneak close or outrun them.
/// Help is worth a few marks and a good word in that district (deed "lane_help").</summary>
public partial class SideStreets
{
    public sealed record MomentKind(string Id, string Job, string Who, string Call, string Left, string Done, string Prompt, string Wait, int Marks, float From, float To);
    public static readonly Dictionary<string, MomentKind> MomentKinds = new();

    public sealed class Moment
    {
        public MomentKind Kind; public Lane Lane; public string District = ""; public Node3D Root, Body, Prop; public Vector3 Pos, PropPos;
        public float S, End, Way = 1f, T, Hold, Burst, Rest; public bool Taken, Over, Helped, Called, Running; public readonly List<Node3D> Things = new(); public OmniLight3D Light;
        public float Side;
    }
    public Moment Now { get; private set; }
    public int MomentsHeld { get; private set; }
    public string LastMoment { get; private set; } = "";
    /// <summary>Tests: nothing starts by itself.</summary>
    public bool MomentsManual;
    float _momentIn = Constants.LaneMomentFirst; bool _heardCasts; readonly RandomNumberGenerator _dice = new();

    // ------------------------------------------------------------------ a place along a lane
    public static float LengthOf(Lane l) { float s = 0f; for (int i = 0; i + 1 < l.Points.Count; i++) s += l.Points[i].DistanceTo(l.Points[i + 1]); return s; }
    /// <summary>A place so many metres along a lane and so many to its side.</summary>
    public static Vector3 Along(Lane l, float s, float side = 0f)
    {
        for (int i = 0; i + 1 < l.Points.Count; i++)
        {
            float n = l.Points[i].DistanceTo(l.Points[i + 1]);
            if (s <= n || i + 2 == l.Points.Count) { var go = (l.Points[i + 1] - l.Points[i]).Normalized(); var p = l.Points[i] + go * Mathf.Clamp(s, 0f, n) + new Vector2(-go.Y, go.X) * side; return new(p.X, Floor, p.Y); }
            s -= n;
        }
        return Vector3.Zero;
    }
    static float SOf(Lane l, int seg, Vector2 at) { float s = 0f; for (int i = 0; i < seg; i++) s += l.Points[i].DistanceTo(l.Points[i + 1]); return s + l.Points[seg].DistanceTo(at); }

    /// <summary>What may happen at this hour.</summary>
    public static List<MomentKind> MomentsAt(float hour) { LoadLife(); return MomentKinds.Values.Where(k => Open(hour, k.From, k.To)).ToList(); }

    // ------------------------------------------------------------------ starting one
    bool MomentHeld(Vector3 me)
    {
        if (_kit == null || _kit.BlocksHeld || Player is not { } p || p.InCombat || p.ChildMode || WorldState.GetInt("wanted") >= 1) return true;
        if (_kit.StreetMomentSpot != null || StreetDirector.Instance is { } sd && IsInstanceValid(sd) && sd.Active != null || City.CityLife.FoesUp() || Scared(me)) return true;
        var g = p.GlobalPosition; return StreetDangers.Instance is { } dg && IsInstanceValid(dg) && dg.Posts.Any(q => !q.Watch && q.Live.Any(e => IsInstanceValid(e) && e.GlobalPosition.DistanceTo(g) < 35f));
    }

    void MomentTick(float d, Vector3 me)
    {
        if (!_heardCasts && Player?.Caster is { } caster) { _heardCasts = true; caster.HearCasts(this, (pol, _, end, _, _) => { if (pol == Polarity.Thermal && Now is { Kind.Id: "lamp", Over: false } m && Flat(ToLocal(end), m.PropPos) < 3.5f) m.Hold = 99f; }); }
        if (Now != null) { MomentStep(Now, d, me); return; }
        if (MomentsManual) return;
        var (lane, _, at) = NearestLane(new(me.X, me.Z)); if (lane == null || at.DistanceTo(new(me.X, me.Z)) > Half + 1.5f || Mathf.Abs(me.Y) > 3f) return;   // the minutes count while in the lanes
        if ((_momentIn -= d) > 0f) return; _momentIn = 4f;
        if (MomentHeld(me)) return;
        var can = MomentsAt(CityClock.Hour).Where(k => k.Id != LastMoment).ToList(); if (can.Count == 0) return;
        Start(can[_dice.RandiRange(0, can.Count - 1)].Id);
    }

    /// <summary>Starts a moment ahead of the player on the lane they are in. False when it does not fit there.</summary>
    public bool Start(string id)
    {
        LoadLife(); if (Now != null || Player is not { } p || !MomentKinds.TryGetValue(id, out var k) || _folk == null) return false;
        var me = ToLocal(p.GlobalPosition); var (lane, seg, at) = NearestLane(new(me.X, me.Z)); float len = LengthOf(lane), s = SOf(lane, seg, at);
        var look = GlobalBasis.Inverse() * -p.GlobalBasis.Z; var go = (lane.Points[seg + 1] - lane.Points[seg]).Normalized(); float way = go.X * look.X + go.Y * look.Z >= 0f ? 1f : -1f;
        float ahead = Constants.LaneMomentAhead, room = way > 0f ? len - s : s; if (room < ahead + 6f) { way = -way; room = len - room; }
        if (room < ahead + 6f || id == "walk" && room < ahead + 26f) return false;
        string district = NearestDistrict(at); int seed = 2100 + MomentsHeld * 3; if (!LivingBodies.FolkReady(k.Job, district, seed)) { _momentIn = 0.5f; return false; }
        var m = Now = new Moment { Kind = k, Lane = lane, District = district, Way = way, S = s + way * ahead, Side = id is "walk" ? 0.6f : id is "prowler" ? 2.7f : -1.7f };
        m.End = way > 0f ? len - 2f : 2f; m.Pos = Along(lane, m.S, m.Side);
        m.Root = new Node3D { Name = "LaneMoment_" + id }; m.Root.AddToGroup("no_batch"); AddChild(m.Root);
        m.Body = Dressed(k.Job, district, seed, "Lane_" + id); m.Body.Position = m.Pos; Turn(m.Body, me - m.Pos, 99f);
        var mk = new Mason(seed);
        if (id == "load")
            for (int i = 0; i < 4; i++) { var n = Thing(m, Along(lane, m.S + (i - 1.5f) * 1.9f, i % 2 == 0 ? 1.7f : 0.2f), x => BlockLook.Bundle(x, i)); m.Things.Add(n); }
        else if (id == "hen") { m.PropPos = Along(lane, m.S - way * 3f); m.Prop = Thing(m, m.PropPos, x => BlockLook.Hen(x, true)); }
        else if (id == "lamp")
        {
            m.PropPos = Along(lane, m.S - way * 1.3f, -2.7f); m.Prop = Thing(m, m.PropPos, x => BlockLook.LaneLamp(x, BlockLook.Of(district)));
            m.Light = new OmniLight3D { Name = "LaneLamp", LightColor = new Color("#FFC982"), LightEnergy = 0f, OmniRange = 12f, ShadowEnabled = false }; m.Prop.AddChild(m.Light); m.Light.Position = Vector3.Up * 2.9f;
        }
        MomentsHeld++; LastMoment = id; return true;
    }

    static Node3D Thing(Moment m, Vector3 at, Action<Mason> look)
    {
        var n = new Node3D(); m.Root.AddChild(n); n.Position = at; var k = new Mason(m.Root.GetChildCount() * 17); look(k); k.Build(n, 90f); return n;
    }

    // ------------------------------------------------------------------ running one
    void Say(Moment m, string line) { if (Player is { } p && line.Length > 0) p.Post(line.StartsWith("(") || line == m.Kind.Left || m.Kind.Id == "prowler" ? line.Trim('(', ')') : $"{m.Kind.Who}: {line}"); }

    void MomentStep(Moment m, float d, Vector3 me)
    {
        m.T += d; float near = Flat(m.Pos, me);
        if (m.Over) { OverStep(m, d, me); return; }
        if (Player is not { } p || p.InCombat || near > Constants.LaneMomentLose || m.T > Constants.LaneMomentSeconds && !(m.Kind.Id == "walk" && m.Taken)) { Finish(m, false, near < 30f); return; }
        if (!m.Called && near < 16f) { m.Called = true; string call = m.Kind.Call; if (m.Kind.Id == "prowler") p.Post("Somebody is trying the gates along the lane."); else Say(m, call); }
        bool low = p.Movement is { } mv && mv.IsCrouching;
        switch (m.Kind.Id)
        {
            case "load": Turn(m.Body, me - m.Pos, d * 3f); Show(m.Body, near < 9f ? "idle" : "work"); if (m.Things.Count == 0) Finish(m, true); break;
            case "hen": Turn(m.Body, m.PropPos - m.Pos, d * 5f); Show(m.Body, "shout"); HenStep(m, d, me, low); break;
            case "lamp":
                Turn(m.Body, m.PropPos - m.Pos, d * 4f); Show(m.Body, "work");
                if (m.Hold < 90f) { bool stands = Flat(m.PropPos, me) < Constants.LaneLampReach; m.Hold = Mathf.Max(0f, m.Hold + (stands ? d : -d)); }
                m.Light.LightEnergy = m.Hold <= 0f ? 0f : 0.25f + 0.2f * Mathf.Sin(m.T * 23f) * Mathf.Sin(m.T * 7f);
                if (m.Hold >= Constants.LaneLampSeconds) { m.Light.LightEnergy = 1.4f; m.Light.AddToGroup(StealthWorld.LightGroup); BlockLook.LaneFlame(m.Prop); Finish(m, true); }
                break;
            case "walk":
                if (!m.Taken) { Turn(m.Body, me - m.Pos, d * 3f); Show(m.Body, "idle"); break; }
                if (near > Constants.LaneWalkApart) { Turn(m.Body, me - m.Pos, d * 3f); Show(m.Body, "idle"); if ((m.Rest -= d) <= 0f) { m.Rest = 9f; Say(m, m.Kind.Wait); } break; }
                m.S = Mathf.MoveToward(m.S, m.End, Constants.LaneWalkSpeed * d); Go(m, d, "walk"); if (Mathf.Abs(m.S - m.End) < 0.2f) Finish(m, true);
                break;
            case "prowler":
                if (!m.Running)
                {   // along the wall from gate to gate, looking over a shoulder
                    m.Hold += d; Show(m.Body, m.Hold % 7f < 4.5f ? "work" : "idle"); Turn(m.Body, Along(m.Lane, m.S, 6f) - m.Pos, d * 4f);
                    if (near < (low ? Constants.LaneProwlerLow : Constants.LaneProwlerSee) || m.Hold > 45f) { m.Running = true; var (_, seg, at) = NearestLane(new(me.X, me.Z)); float mine = SOf(m.Lane, Mathf.Min(seg, m.Lane.Points.Count - 2), at); m.Way = m.S >= mine ? 1f : -1f; m.End = m.Way > 0f ? LengthOf(m.Lane) : 0f; }
                    break;
                }
                m.Side = Mathf.MoveToward(m.Side, 0.4f, d * 2f); m.S = Mathf.MoveToward(m.S, m.End, Constants.LaneProwlerRun * d); Go(m, d, "run"); if (Mathf.Abs(m.S - m.End) < 0.3f) Finish(m, false, true);
                break;
        }
    }

    void Go(Moment m, float d, string word) { var to = Along(m.Lane, m.S, m.Side); Turn(m.Body, to - m.Pos, d * 8f); m.Pos = to; m.Body.Position = to; Show(m.Body, word); }

    void HenStep(Moment m, float d, Vector3 me, bool low)
    {
        float near = Flat(m.PropPos, me); var away = (m.PropPos - me) with { Y = 0f };
        if (m.Burst > 0f)
        {
            m.Burst -= d; var to = m.PropPos + new Vector3(Mathf.Sin(m.Prop.Rotation.Y), 0f, Mathf.Cos(m.Prop.Rotation.Y)) * Constants.LaneHenRun * d;
            var (l, _, at) = NearestLane(new(to.X, to.Z)); var off = new Vector2(to.X, to.Z) - at; if (l == null || off.Length() > Half - 0.6f) { var back = at + off.Normalized() * (Half - 0.6f); to = new(back.X, Floor, back.Y); m.Prop.Rotation += new Vector3(0f, d * 9f, 0f); }
            m.PropPos = to; m.Prop.Position = to + Vector3.Up * Mathf.Abs(Mathf.Sin(m.T * 18f)) * 0.12f; if (m.Burst <= 0f) m.Rest = 1.1f; return;
        }
        m.Rest -= d; m.Prop.Position = m.PropPos;
        if (near < (low ? 1.3f : 4.2f) && m.Rest <= 0f) { m.Burst = 0.9f; float a = Mathf.Atan2(away.X, away.Z) + _dice.RandfRange(-0.9f, 0.9f); m.Prop.Rotation = new Vector3(0f, a, 0f); }
    }

    string MomentPrompt(Vector3 me) => MomentReach(me) ? Now.Kind.Prompt : "";
    bool MomentReach(Vector3 me)
    {
        if (Now is not { Over: false } m || Mathf.Abs(me.Y) > 3f) return false;
        return m.Kind.Id switch
        {
            "load" => m.Things.Any(t => Flat(t.Position, me) < 1.9f), "hen" => Flat(m.PropPos, me) < Constants.LaneHenReach,
            "walk" => !m.Taken && Flat(m.Pos, me) < Constants.BlockUseReach, "prowler" => Flat(m.Pos, me) < Constants.LaneProwlerReach, _ => false,
        };
    }

    bool MomentUse(Vector3 me)
    {
        if (!MomentReach(me)) return false; var m = Now;
        switch (m.Kind.Id)
        {
            case "load": var t = m.Things.MinBy(x => Flat(x.Position, me)); m.Things.Remove(t); t.QueueFree(); Remiris.Audio.AudioHooks.Play("pickup"); break;
            case "walk": m.Taken = true; m.Rest = 9f; break;
            case "hen": m.Prop.Visible = false; Finish(m, true); break;
            default: Finish(m, true); break;
        }
        return true;
    }

    void Finish(Moment m, bool helped, bool tell = false)
    {
        m.Over = true; m.Helped = helped; m.T = 0f; _momentIn = _dice.RandfRange(Constants.LaneMomentGapMin, Constants.LaneMomentGapMax);
        if (!helped) { if (tell && m.Called) Say(m, m.Kind.Left); return; }
        if (m.Kind.Marks > 0) Purse.Earn(m.Kind.Marks, "a hand in the lanes");
        if (m.Kind.Id == "hen" && Player is { } p) p.Health.Heal(p.Health.MaxHealth * Constants.LaneEggHeal);
        Deeds.Note("lane_help", m.District, Deeds.Know.Known); WorldState.Set("lanes.helped", WorldState.GetInt("lanes.helped") + 1); StreetDirector.Note("lane " + m.Kind.Id); Say(m, m.Kind.Done);
    }

    /// <summary>Afterwards they go their way along the lane; the rest stays as it was left until nobody is near.</summary>
    void OverStep(Moment m, float d, Vector3 me)
    {
        if (m.T < 2.5f && m.Kind.Id != "prowler") { Turn(m.Body, me - m.Pos, d * 4f); Show(m.Body, "idle"); }
        else if (Mathf.Abs(m.S - m.End) > 0.3f && m.Kind.Id != "walk") { m.Side = Mathf.MoveToward(m.Side, 0.8f, d); m.S = Mathf.MoveToward(m.S, m.End, (m.Kind.Id == "prowler" ? Constants.LaneProwlerRun : Constants.LaneFolkWalk) * d); Go(m, d, m.Kind.Id == "prowler" ? "run" : "walk"); }
        else m.Body.Visible = false;   // in at a door, or round the corner
        float far = Mathf.Min(Flat(m.Pos, me), m.Prop != null ? Flat(m.PropPos, me) : 999f); if (m.Body.Visible ? far < 34f : m.Prop is { Visible: true } && far < 40f) return;
        m.Body.QueueFree(); m.Root.QueueFree(); Now = null;
    }
    /// <summary>Tests and pictures: the moment is gone at once.</summary>
    public void ClearMoment() { if (Now == null) return; Now.Body.QueueFree(); Now.Root.Free(); Now = null; }
}
