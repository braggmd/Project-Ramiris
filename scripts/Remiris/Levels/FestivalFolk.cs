using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.Story;
using Remiris.Systems;

namespace Remiris.Levels;

/// <summary>Festival scenes lane (12/11, Oriid's playtest: "how do you interact with people?", "I ran up to this kid and I
/// can't do anything", "it started the dialogue and then the character ran off"). Four fixes on the Festival course:
/// <list type="bullet">
/// <item>Everyone on the calm plaza can be talked to. Within <see cref="TalkRing.Reach"/> the prompt line names them and the
/// button ("[E] Talk to Tam   [hold LT] Tam"). Use on someone with a story talk (the lamplighter, the bell-keeper) plays it;
/// Use on anyone else greets them. Holding the talk ring's focus offers Greet and Antagonise (Ask for tier 2), as on the
/// Ring's streets. A small warm mote floats over anyone whose story talk has not been heard. Off once the attack begins.</item>
/// <item><see cref="TalkOpen"/>: a talk card, a campaign scene or a stage beat on screen. Scripted movers (Tam) hold still
/// and the course's foes freeze while it is true, so nobody walks out of (or into) a conversation.</item>
/// <item>Tam's race: he waits for his talk to end, runs to the halo stair, and calls the result when the child gets there
/// (pro_ring_friend "run" if the child won, "won" if he did).</item>
/// <item>The ground: a slab under the whole course just below street level, so gaps between houses and street ends are
/// floor, not a 90 m drop; and a fall catch that puts the child back on the last floor they stood on.</item>
/// </list></summary>
public partial class FestivalCourse
{
    /// <summary>Person id -> (name on the prompt, talk ring kind, story talk or "", the course event that plays it).</summary>
    public static readonly Dictionary<string, (string name, string kind, string talk, string ev)> Folk = new()
    {
        ["lamp_tender"] = ("Lamplighter", "labourer", "pro_ring_lamp", "course.fest.lamp_tender.talk"),
        ["bell_keeper"] = ("Bell-keeper", "vendor", "pro_bell_game", "course.fest.bell_game.talk"),
        ["ring_friend"] = ("Tam", "child", "", ""),
        ["shelter_kid"] = ("Shelter child", "child", "", ""),
        ["tag_child_0"] = ("Tag player", "child", "", ""),
        ["tag_child_1"] = ("Tag player", "child", "", ""),
        ["tag_child_2"] = ("Tag player", "child", "", ""),
        ["plaza_guard"] = ("Ring Guard", "guard", "", ""),
        ["east_guard"] = ("Ring Guard", "guard", "", ""),
    };

    /// <summary>True while a talk card, a campaign scene or a stage beat is on screen.</summary>
    public bool TalkOpen => (Talk != null && Talk.Running) || _spotOpen.Count > 0 || StagePlaying != null
                            || (Campaign.Instance is { } c && IsInstanceValid(c) && c.Talking);
    readonly HashSet<string> _spotOpen = new();
    /// <summary>Talk spots waiting on the campaign (tests with no campaign end them by hand).</summary>
    public IReadOnlyCollection<string> OpenSpots => _spotOpen;

    // state the tests read
    public string FolkNear { get; private set; } = "";
    public string FolkPrompt { get; private set; } = "";
    public string LastFolkLine { get; private set; } = "";
    public string LastBarkLine { get; private set; } = "";
    public bool FriendWaits { get; private set; }
    public float FriendArrivedAt { get; private set; } = -1f;
    public string RaceCall { get; private set; } = "";
    public int FallsCaught { get; private set; }
    /// <summary>Tests: stand-in for the talk ring's focus button and pick (null/None: the real buttons).</summary>
    public bool? FolkFocus;

    static void FaceTo(Node3D who, Vector3 at)
    {
        if (who == null || !IsInstanceValid(who)) return;
        var d = (at - who.GlobalPosition) with { Y = 0f };
        if (d.LengthSquared() < 0.01f) return;
        who.GlobalRotation = new Vector3(0f, Mathf.Atan2(d.X, d.Z), 0f);   // bodies face +Z (FestivalPeople)
    }

    // ------------------------------------------------------------------ talking to people
    readonly Dictionary<string, Node3D> _motes = new();
    bool _foesFrozen;
    public bool FoesFrozen => _foesFrozen;

    void BuildFolkMotes()
    {
        var glow = new StandardMaterial3D { AlbedoColor = new Color("#FFE2A8"), EmissionEnabled = true, Emission = new Color("#FFD27A"), EmissionEnergyMultiplier = 2.2f, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
        foreach (var (id, f) in Folk)
        {
            if (f.talk == "" || !Pieces.TryGetValue(id, out var n) || !IsInstanceValid(n)) continue;
            var mote = new MeshInstance3D { Name = "TalkMote", Mesh = new SphereMesh { Radius = 0.07f, Height = 0.14f }, MaterialOverride = glow, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Position = Vector3.Up * 2.25f };
            n.AddChild(mote);
            _motes[id] = mote;
        }
    }

    /// <summary>One frame of the people: the nearest within reach, its prompt, and what Use or the ring does.</summary>
    void StepFolk(Vector3 feet, bool usePressed)
    {
        if (_motes.Count == 0 && Pieces.Count > 0) BuildFolkMotes();
        float bob = Mathf.Sin(Time.GetTicksMsec() * 0.003f) * 0.05f;
        foreach (var (id, m) in _motes)
            if (IsInstanceValid(m)) { m.Visible = !Attacked && !Has(Folk[id].ev); m.Position = Vector3.Up * (2.25f + bob); }

        // nobody swings or walks off while a talk is up (the campaign's cards freeze its own fighters, not the course's)
        bool open = TalkOpen;
        if (open != _foesFrozen)
        {
            _foesFrozen = open;
            foreach (var e in Foes) if (IsInstanceValid(e)) e.Freeze_(open);
        }
        string near = "", prompt = "";
        if (!Attacked && !open)
        {
            float best = TalkRing.Reach;
            foreach (var (id, _) in Folk)
                if (Pieces.TryGetValue(id, out var n) && IsInstanceValid(n) && n.Visible)
                {
                    float dist = (n.GlobalPosition - feet).Length();
                    if (dist <= best) { best = dist; near = id; }
                }
        }
        FolkNear = near;
        if (near != "")
        {
            var (name, kind, talk, ev) = Folk[near];
            var body = Pieces[near];
            bool story = talk != "" && !Has(ev);
            int tier = TalkRing.TierOf(name);
            if (P != null && IsInstanceValid(P)) P.MarkTalkTarget();   // the focus button talks here, it does not aim
            bool focus = FolkFocus ?? (P != null && IsInstanceValid(P) && TalkRing.FocusHeld(P));
            if (!focus)
            {
                prompt = TalkRing.HintFor(name, true);
                if (usePressed)
                {
                    FaceTo(body, feet);
                    if (story) Raise(ev, talk, "card");
                    else Say(TalkRing.Greet(name, kind));
                }
            }
            else
            {
                prompt = TalkRing.PromptFor(name, tier);
                switch (TalkRing.ReadPick(tier))
                {
                    case TalkRing.Pick.Greet: FaceTo(body, feet); Say(TalkRing.Greet(name, kind)); break;
                    case TalkRing.Pick.Antagonise:
                        FaceTo(body, feet);
                        var r = TalkRing.Antagonise(name, kind, body.GlobalPosition);
                        Say(r.ReactionLine.Length > 0 ? $"{r.Line}  {r.ReactionLine}" : r.Line);
                        break;
                    case TalkRing.Pick.Ask:
                    case TalkRing.Pick.Talk:
                        FaceTo(body, feet);
                        if (story) Raise(ev, talk, "card");
                        else Say(TalkRing.AskEmpty);
                        break;
                }
            }
        }
        SetFolkPrompt(prompt);
    }

    void SetFolkPrompt(string prompt)
    {
        if (prompt == FolkPrompt) return;
        bool had = FolkPrompt != "";
        FolkPrompt = prompt;
        var ui = TalkUi();
        if (ui == null) return;
        if (prompt != "") ui.Prompt = prompt;
        else if (had) ui.Prompt = "";   // only clear a prompt this put up
    }

    void Say(string line)
    {
        if (string.IsNullOrEmpty(line)) return;
        LastFolkLine = line;
        if (PlayTalks) P?.Post(line);
        else TalkUi()?.Subtitle(line);
    }

    // ------------------------------------------------------------------ Tam's race
    /// <summary>Once Tam has run, the child reaching the halo stair hears who won (only when they chose to race).</summary>
    void StepRaceEnd(Vector3 feet)
    {
        if (RaceCall != "" || _friend == null || !IsInstanceValid(_friend) || _friendT < 0f || !StoryFlags.Has("fest.raced") || TalkOpen) return;
        if (feet.DistanceTo(W(20f, 27f)) > FestivalTuningLevels.RaceCallReach) return;
        RaceCall = FriendArrivedAt >= 0f ? "won" : "run";
        FaceTo(_friend, feet);
        Bark("pro_ring_friend", RaceCall);
    }

    // ------------------------------------------------------------------ the ground
    /// <summary>A slab under the whole course just below the streets (their tops are at 0), so nothing between the
    /// houses or past a street's end is a hole. The gate room, stairs and roofs stand on top of it as before.</summary>
    void BuildUnderfloor(Node geo)
    {
        Span(geo, "Underfloor", -60f, 250f, -95f, 60f, -0.6f, -0.03f, M("#3E3832"));
    }

    Vector3 _safeFeet;
    float _safeT;
    bool _haveSafe;

    /// <summary>Remembers where the child last stood on a floor (every 0.5 s); 6 m under the course puts them back there.</summary>
    void CatchFall(float d)
    {
        if (P == null || !IsInstanceValid(P)) return;
        float y = ToLocal(P.GlobalPosition).Y;
        if (P.IsOnFloor() && y > -1f)
        {
            _safeT += d;
            if (!_haveSafe || _safeT >= 0.5f) { _safeFeet = P.GlobalPosition; _safeT = 0f; _haveSafe = true; }
            return;
        }
        if (y > -FestivalTuningLevels.FallCatchDepth) return;
        FallsCaught++;
        GD.Print($"[festival] fall caught at {Frame(P.GlobalPosition)} y={y:0.0}; back to {Frame(_safeFeet)}");
        P.RespawnAt(_haveSafe ? _safeFeet : Start, P.Rotation.Y);
    }
}
