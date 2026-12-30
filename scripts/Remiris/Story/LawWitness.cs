using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Systems;
using Remiris.World;

namespace Remiris.Story;

/// <summary>[DRAFT - Claude] 12/30. Someone who saw a crime runs for help, in the street, where the player can do something about
/// it. They go to the nearest guard or bell (Levels/NightWatch) and the report lands when they get there. On the way:
///   pay     Use beside them, <see cref="LawDriver.Hush"/> marks: they saw nothing, for good
///   corner  stand in their way <see cref="Constants.WitnessCorner"/> s: they let it go tonight and tell at dawn
///   bell    a cut rope sends them on to the next one, further off
/// With nowhere to run (no city round them, a body the street let go) the old timer decides, as it always did.</summary>
public partial class Law
{
    public sealed class Witness
    {
        public string Crime = "", Who = "", District = "";
        public float T, Cornered;
        public Node3D Body; public RegionKit.Npc Npc;
        public Vector3 Goal; public NightWatch.Bell Bell;
        public bool Runs;
        public Label3D Mark;
    }
    /// <summary>The one the player is dealing with: the nearest still on their way.</summary>
    public Witness Running => _pending.FirstOrDefault(w => w.Runs);
    public int Hushed { get; private set; }
    public int Cornered { get; private set; }
    public int Arrived { get; private set; }
    public string WitnessPrompt { get; private set; } = "";

    static RegionKit City => WorldHome.Open && !WorldHome.Away && WorldHome.Kit is { } k && IsInstanceValid(k) ? k : null;
    /// <summary>The district a crime is filed under: where it happened, in the open city.</summary>
    string DistrictAt(Vector3 at) => City?.StreetDistrictOf(at) is { Length: > 0 } d ? d : District;

    /// <summary>Who saw it: a patrol that has the player in sight, the Ring's named people, then anyone of the crowd with a clear view.</summary>
    (string Name, bool Guard, Node3D Body, RegionKit.Npc Npc, float Dist)? WhoSaw(Vector3 at, string district)
    {
        float reach = Constants.LawWitnessRange * Deeds.WitnessReach(district);
        if (NightWatch.Instance is { } nw && IsInstanceValid(nw) && nw.WhoSees(at) is { } g) return ("The watch", true, g.E, null, Off(g.E, at));
        if (RingFolk.Instance?.NearestOut(at, reach) is { } seen) return (seen.who.Name, IsGuard(seen.who), seen.body, null, Off(seen.body, at));
        if (City is not { } k) return null;
        RegionKit.Npc best = null; float bestD = reach;
        foreach (var n in k.Npcs)
        {
            if (n.Body == null || !IsInstanceValid(n.Body) || n.Errand != null || _pending.Any(w => w.Npc == n)) continue;
            float r = Off(n.Body, at);
            if (r <= bestD && Mathf.Abs(n.Body.GlobalPosition.Y - at.Y) < 6f && ClearView(k, n.Body.GlobalPosition + Vector3.Up * 0.6f, at + Vector3.Up * 1.2f)) { bestD = r; best = n; }
        }
        return best == null ? null : (RegionKit.ShownName(best), (best.Job ?? "").Contains("guard"), best.Body, best, bestD);
    }
    static float Off(Node3D body, Vector3 at) => ((body.GlobalPosition - at) with { Y = 0f }).Length();
    bool ClearView(RegionKit k, Vector3 from, Vector3 to)
    {
        using var q = PhysicsRayQueryParameters3D.Create(from, to);
        if (_p != null && IsInstanceValid(_p)) q.Exclude = new Godot.Collections.Array<Rid> { _p.GetRid() };
        var hit = k.GetWorld3D().DirectSpaceState.IntersectRay(q);
        return hit.Count == 0 || ((Vector3)hit["position"]).DistanceTo(to) < 2f;   // the broken thing itself is no wall
    }

    IEnumerable<string> CoverAt(Vector3 at, float dist) => City == null ? null : NightRules.Cover(at, dist, Remiris.AI.StealthWorld.Lit(at, GetTree()));

    // ------------------------------------------------------------------ the run
    void SetOff(Witness w)
    {
        if (w.Body == null || City == null || !Send(w)) return;
        w.Runs = true;
        if (w.Npc == null) RingFolk.Instance?.Directed.Add(w.Who);
        w.T = Mathf.Max(w.T, w.Body.GlobalPosition.DistanceTo(w.Goal) / Constants.WitnessRun + 6f);   // the timer only catches one who gets stuck
        w.Mark = new Label3D { Text = "!", Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, FontSize = 96, PixelSize = 0.006f, OutlineSize = 16, Modulate = new Color("#F2B84C"), NoDepthTest = true, Position = Vector3.Up * 2.6f };
        w.Body.AddChild(w.Mark);
        Remiris.Feedback.DamageNumber.SpawnText(w.Body.GetParent(), w.Body.GlobalPosition + Vector3.Up * 2.5f, NightRules.Say("runner"), new Color("#E8D9C0"));
    }

    /// <summary>The nearest help: a guard of the Ring or the patrol, a guard in the crowd, or a bell that still has its rope.</summary>
    bool Send(Witness w)
    {
        var at = w.Body.GlobalPosition; float best = Constants.WitnessHelpReach; bool any = false;
        void Try(Vector3 to, NightWatch.Bell bell)
        {
            float r = ((to - at) with { Y = 0f }).Length();
            if (r >= best) return;
            best = r; w.Goal = to; w.Bell = bell; any = true;
        }
        if (RingFolk.Instance?.NearestOut(at, best, IsGuard) is { } g && g.body != w.Body) Try(g.body.GlobalPosition, null);
        if (NightWatch.Instance is { } nw && IsInstanceValid(nw))
        {
            foreach (var p in nw.Patrols) foreach (var o in p.Up) Try(o.E.GlobalPosition, null);
            if (nw.NearestBell(at, best) is { } b) Try(b.At, b);
        }
        if (City is { } k) foreach (var n in k.Npcs) if (n.Body != null && n != w.Npc && (n.Job ?? "").Contains("guard")) Try(n.Pos, null);
        return any;
    }

    void RunTick(Witness w, float d)
    {
        if (!w.Runs) return;
        if (w.Body == null || !IsInstanceValid(w.Body)) { w.Runs = false; if (w.Npc != null) w.Npc.Errand = null; return; }   // out of the player's world: they get there in their own time
        if (!Send(w)) { Stop(w); return; }   // every rope cut and nobody about: they stand there, and the timer runs
        var to = (w.Goal - w.Body.GlobalPosition) with { Y = 0f };
        if (w.Npc != null) w.Npc.Errand = w.Goal with { Y = w.Npc.Pos.Y };
        else if (to.Length() > 0.1f)
        {
            w.Body.GlobalPosition += to.Normalized() * Mathf.Min(to.Length(), Constants.WitnessRun * d);
            w.Body.LookAt(w.Body.GlobalPosition + to.Normalized(), Vector3.Up);
        }
        if (to.Length() > 1.6f) return;
        Arrived++; w.T = 0f;
        if (w.Bell != null) NightWatch.Instance?.Ring(w.Bell);
    }

    void Stop(Witness w)
    {
        w.Runs = false;
        if (w.Npc != null) w.Npc.Errand = null; else RingFolk.Instance?.Directed.Remove(w.Who);
        if (w.Mark != null && IsInstanceValid(w.Mark)) w.Mark.QueueFree();
        w.Mark = null;
    }
    /// <summary>Tests: nobody saw anything, and the counts start again.</summary>
    public void DebugForget() { foreach (var w in _pending.ToList()) Forget(w); Reports = Hushed = Cornered = Arrived = 0; }
    void Forget(Witness w) { Stop(w); _pending.Remove(w); }

    /// <summary>Each frame: the runners run, and the player beside one can pay or get in the way.</summary>
    void WitnessTick(float d)
    {
        WitnessPrompt = "";
        foreach (var w in _pending) RunTick(w, d);
        if (_p == null || !IsInstanceValid(_p)) return;
        Witness near = null; float best = Constants.WitnessCatch;
        foreach (var w in _pending) if (w.Runs && w.T > 0f && Off(w.Body, _p.GlobalPosition) is var r && r <= best) { best = r; near = w; }
        foreach (var w in _pending) if (w != near) w.Cornered = 0f;
        if (near == null) return;
        int price = LawDriver.Hush(near.Crime);
        WitnessPrompt = $"{Remiris.UI.Keys.Bracket(InputActions.Use)}  Pay {price} marks to keep them quiet, or stand in their way";
        _p.Hud?.SetRingPrompt(WitnessPrompt);
        if (InputMap.HasAction(InputActions.Use) && Input.IsActionJustPressed(InputActions.Use) && PayOff(near)) return;
        // in the way: ahead of them, between them and the help
        var ahead = (near.Goal - near.Body.GlobalPosition) with { Y = 0f }; var me = (_p.GlobalPosition - near.Body.GlobalPosition) with { Y = 0f };
        if (ahead.Dot(me) <= 0f && near.Cornered <= 0f) return;
        near.Cornered += d;
        if (near.Cornered < Constants.WitnessCorner) return;
        Cornered++;
        if (Deeds.Crimes.TryGetValue(near.Crime, out var kind)) Deeds.Note(kind, near.District, Deeds.Know.Wakes);
        Answer(near, "cornered");
        Forget(near);
    }

    public bool PayOff(Witness w)
    {
        int price = LawDriver.Hush(w.Crime);
        if (price < 0 || !Purse.Pay(price, "hush")) { _p?.Post($"You don't have {price} marks."); return false; }
        Hushed++;
        Rumour(w.Crime, w.District);
        Answer(w, "hushed");
        Forget(w);
        return true;
    }

    void Answer(Witness w, string key)
    {
        string line = NightRules.Say(key);
        Last = $"{w.Crime}: {w.Who} {key}";
        Remiris.Feedback.DamageNumber.SpawnText(w.Body.GetParent(), w.Body.GlobalPosition + Vector3.Up * 2.5f, line, new Color("#E8D9C0"));
        Notice?.Invoke($"{w.Who}: {line}");
    }
}
