using System;
using System.Linq;
using Godot;
using Remiris.Player;
using Remiris.Shared;

namespace Remiris.Story;

/// <summary>The street moments of the one pacing director's Streets mode (<see cref="Remiris.AI.PacingDirector"/>): the
/// director decides when a moment may come (MayNudge), this node acts it out. On with the city (12/10, CitySwitch);
/// --director also shows its overlay. Every few seconds it looks at how far the player walked. Walking with nothing
/// happening drains an interest meter; standing still is left alone; a fight, a talk or a quest step refills it. When
/// interest runs low it hands one small street moment to a person already nearby: a thief running past, an argument,
/// a dropped parcel, a call for help, a pickpocket. One at a time, spaced out, never in a fight or while wanted.
/// All text is [DRAFT - Claude]. PROTOTYPE [GUESS] numbers in Constants.</summary>
public partial class StreetDirector : Node
{
    public enum Nudge { Thief, Argument, Parcel, Help, Pickpocket }
    public static bool Enabled;
    public static StreetDirector Instance { get; private set; }

    public float Interest { get; private set; } = 100f;
    public float SinceNudge { get; private set; } = 9999f;
    public Nudge? Active { get; private set; }
    public string ActiveName { get; private set; } = "";
    public string Last { get; private set; } = "";
    public string Why { get; private set; } = "off";
    public int Offered { get; private set; }
    public int Engaged { get; private set; }
    public int Ignored { get; private set; }
    public int Ticks { get; private set; }
    public int Refills { get; private set; }
    /// <summary>Ignored nudges in a row. Two or more doubles the gap: a player who wants to wander is left alone.</summary>
    public int IgnoredRun { get; private set; }
    public float Gap => Constants.DirectorGapSeconds * (IgnoredRun >= 2 ? 2f : 1f);
    /// <summary>Tests: nothing runs on its own; call Step.</summary>
    public bool Manual;
    public Func<bool> Busy = () => false;
    public static bool Wanted => Remiris.Systems.LawDriver.Wanted > 0;

    PlayerController _p;
    Vector3 _lastPos; bool _hasLast;
    float _tickT, _moved, _nudgeT;
    int _next;
    Node3D _npc, _prop; Remiris.Levels.RegionKit.Npc _walker;   // 1/1: somebody of the city's own crowd, where the Ring's named people are not
    Vector3 _npcGoal, _playerAtStart;
    Label _overlay;

    public static StreetDirector Attach(Node root, PlayerController p, Func<bool> busy = null)
    {
        if (Instance != null && IsInstanceValid(Instance)) { Instance._p = p; if (busy != null) Instance.Busy = busy; return Instance; }
        var d = new StreetDirector { Name = "StreetDirector", _p = p };
        if (busy != null) d.Busy = busy;
        root.AddChild(d);
        return d;
    }

    public override void _EnterTree() => Instance = this;
    public override void _ExitTree() { if (Instance == this) Instance = null; End(false, ""); }

    /// <summary>Something happened that the player chose or cared about: a fight, a talk, a quest step.</summary>
    public static void Note(string what)
    {
        var d = Instance;
        if (d == null || !IsInstanceValid(d)) return;
        d.Interest = 100f; d.Refills++; d.Why = "refilled: " + what;
    }

    static Vector3 Flat(Vector3 v) => new(v.X, 0f, v.Z);

    public override void _Ready()
    {
        var layer = new CanvasLayer { Layer = 60, Name = "DirectorOverlay" };
        AddChild(layer);
        _overlay = new Label { Position = new Vector2(16, 200), Visible = false };
        _overlay.AddThemeFontSizeOverride("font_size", 14);
        _overlay.AddThemeColorOverride("font_outline_color", Colors.Black);
        _overlay.AddThemeConstantOverride("outline_size", 6);
        layer.AddChild(_overlay);
    }

    public override void _Process(double delta)
    {
        _overlay.Visible = Enabled;   // the overlay stays with --director
        if (Enabled) _overlay.Text = OverlayText();
        if (Manual || _p == null || !IsInstanceValid(_p)) return;
        Step((float)delta, _p.GlobalPosition);
    }

    public string OverlayText() =>
        $"DIRECTOR  interest {Interest:0}/100  ({Why})\n" +
        $"next nudge allowed in {Mathf.Max(0f, Gap - SinceNudge):0}s   active: {(Active == null ? "none" : $"{Active} with {ActiveName} {_nudgeT:0}s")}\n" +
        $"offered {Offered}  engaged {Engaged}  ignored {Ignored}   last: {Last}";

    /// <summary>One slice of time with the player at this spot. Does nothing while the director is off.</summary>
    public void Step(float d, Vector3 at)
    {
        if (!Enabled && !Remiris.City.CitySwitch.On) { Why = "off"; return; }
        if (!_hasLast) { _lastPos = at; _hasLast = true; }
        float stepLen = Flat(at - _lastPos).Length();
        if (stepLen < Constants.DirectorTeleport) _moved += stepLen;   // a jump to an arena is no walk
        _lastPos = at;
        SinceNudge += d;
        if (Active != null) { NudgeTick(d, at); return; }
        _tickT += d;
        if (_tickT < Constants.DirectorTickSeconds) return;
        _tickT = 0f; Ticks++;
        float moved = _moved; _moved = 0f;
        if (Busy()) { Interest = 100f; Why = "busy (fight or talk)"; return; }
        if (moved < Constants.DirectorMoveMin) { Why = "standing still, left alone"; return; }
        Interest = Mathf.Max(0f, Interest - Constants.DirectorDrop);
        Why = "walking, nothing happening";
        if (Interest > Constants.DirectorLow) return;
        if (!Remiris.AI.PacingDirector.Streets.MayNudge(out var held)) { Why = "low, but " + (held == "wanted" ? "the player is wanted" : held); return; }
        if (SinceNudge < Gap) { Why = "low, waiting out the gap"; return; }
        var folk = RingFolk.Instance;
        var near = folk?.NearestOut(at, Constants.DirectorNpcRange);
        if (near == null)
        {   // 1/1: anywhere else in the city it is one of the crowd. Until now nothing ever happened outside the Ring
            if (Remiris.Levels.WorldHome.Kit is not { } kit || !IsInstanceValid(kit) || kit.WalkerNear(at, Constants.DirectorNpcRange) is not { } w) { Why = "low, but nobody is near"; return; }
            var what = (Nudge)(_next++ % 5);
            if (what == Nudge.Thief && !kit.OpenLine(w.Pos, at + Flat(at - w.Pos).Normalized() * 14f)) what = Nudge.Help;   // no running through a wall
            if (what == Nudge.Parcel && !kit.OpenLine(w.Pos, w.Pos + Flat(w.Pos - at).Normalized() * 8f)) what = Nudge.Argument;
            _walker = w; w.Directed = true; Begin(what, "the " + w.Job.Replace('_', ' '), w.Body, at); return;
        }
        Begin((Nudge)(_next++ % 5), near.Value.who.Name, near.Value.body, at);
    }

    void Begin(Nudge n, string name, Node3D npc, Vector3 at)
    {
        Active = n; ActiveName = name; _npc = npc; _nudgeT = Constants.DirectorNudgeSeconds; SinceNudge = 0f; Offered++;
        _playerAtStart = at;
        RingFolk.Instance?.Directed.Add(name);
        var from = npc.GlobalPosition;
        var past = at + Flat(at - from).Normalized() * 14f;
        string call;
        switch (n)
        {
            case Nudge.Thief: _npcGoal = past; call = "Thief! Stop them!"; break;
            case Nudge.Argument: _npcGoal = from; call = "You shorted me, and you know it!"; break;
            case Nudge.Parcel:
                _npcGoal = from + Flat(from - at).Normalized() * 8f; call = "(a parcel slips from their arm)";
                _prop = new MeshInstance3D { Name = "DroppedParcel", Mesh = new BoxMesh { Size = new Vector3(0.4f, 0.3f, 0.3f) }, MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color("#8A6A45") } };
                GetParent().AddChild(_prop);
                _prop.GlobalPosition = from + Vector3.Up * (_walker != null ? 0.15f - 0.9f : 0.15f);   // the crowd's bodies are held at the waist
                break;
            case Nudge.Help: _npcGoal = from; call = "You there! Lend a hand?"; break;
            default: _npcGoal = at; call = ""; break;   // a pickpocket says nothing
        }
        Why = $"nudge: {n}";
        if (call != "") Say(npc.GlobalPosition - (_walker != null ? Vector3.Up * 0.9f : Vector3.Zero), call);
    }

    void Say(Vector3 at, string text) =>
        Remiris.Feedback.DamageNumber.SpawnText(GetParent(), at + Vector3.Up * 2.5f, text, new Color("#E8D9C0"));

    void NudgeTick(float d, Vector3 at)
    {
        _nudgeT -= d;
        if (_npc == null || !IsInstanceValid(_npc) || Busy()) { End(false, "cut short"); return; }
        if (Active == Nudge.Pickpocket) _npcGoal = at;
        float speed = Active == Nudge.Thief ? Constants.DirectorRunSpeed : Constants.RingFolkWalkSpeed * 1.6f;
        var to = Flat(_npcGoal - _npc.GlobalPosition);
        if (to.Length() > 0.3f)
        {
            _npc.GlobalPosition += to.Normalized() * Mathf.Min(to.Length(), speed * d);
            if (_walker == null) _npc.LookAt(_npc.GlobalPosition + to.Normalized(), Vector3.Up);
        }
        if (_walker != null) Remiris.Levels.RegionKit.Act(_walker, to.Length() > 0.3f ? to : Flat(at - _npc.GlobalPosition), to.Length() <= 0.3f ? Active is Nudge.Argument or Nudge.Help ? "shout" : "idle" : Active == Nudge.Thief ? "run" : "walk");
        float gap = Flat(at - _npc.GlobalPosition).Length();
        switch (Active)
        {
            case Nudge.Thief:
                if (gap <= Constants.DirectorTouch) { Standing.Add("guard", 1); End(true, "You caught the thief. The Guard will hear of it."); }
                break;
            case Nudge.Argument:
                if (gap <= Constants.DirectorNear) End(true, "They see you watching and lower their voices.");
                break;
            case Nudge.Parcel:
                if (_prop != null && IsInstanceValid(_prop) && Flat(at - _prop.GlobalPosition).Length() <= Constants.DirectorTouch)
                { WorldState.Add("director.parcels", 1); End(true, $"You hand the parcel back to {ActiveName}."); }
                break;
            case Nudge.Help:
                if (gap <= Constants.DirectorNear) { Standing.Add("shelter", 1); End(true, $"You steady the load with {ActiveName}. It takes a moment."); }
                break;
            case Nudge.Pickpocket:
                if (Flat(at - _playerAtStart).Length() >= Constants.DirectorShake) End(true, "Someone was following too close. You lose them.");
                else if (gap <= Constants.DirectorTouch * 0.6f) { WorldState.Add("director.pockets_picked", 1); End(false, "A shoulder bumps yours. Your pocket feels lighter."); }
                break;
        }
        if (Active != null && _nudgeT <= 0f) End(false, "");
    }

    void End(bool engaged, string text)
    {
        if (Active == null) return;
        Last = $"{Active} ({(engaged ? "engaged" : "ignored")})";
        IgnoredRun = engaged ? 0 : IgnoredRun + 1;
        if (engaged && _walker == null && Active is Nudge.Help or Nudge.Argument) _talkOwed = true;   // the campaign answers with a written street scene
        if (engaged) { Engaged++; Interest = 100f; } else { Ignored++; Interest = Mathf.Min(100f, Interest + Constants.DirectorIgnoredBack); }
        if (text != "" && _p != null && IsInstanceValid(_p)) _p.Post(text);
        if (_prop != null && IsInstanceValid(_prop)) _prop.QueueFree();
        _prop = null;
        RingFolk.Instance?.Directed.Remove(ActiveName);
        if (_walker != null) { _walker.Directed = false; _walker = null; }
        Active = null; ActiveName = ""; _npc = null;
        Why = "nudge over";
    }

    bool _talkOwed;
    /// <summary>True once after the player walked up to a help call or an argument: time for a written street scene.</summary>
    public bool TakeTalk() { bool t = _talkOwed; _talkOwed = false; return t; }

    /// <summary>Tests: finish the running nudge as ignored.</summary>
    public void DebugTimeOut() => End(false, "");
    public void DebugDrain(float to) => Interest = to;
}
