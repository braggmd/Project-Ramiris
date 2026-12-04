using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.AI;
using Remiris.Characters;
using Remiris.Core;
using Remiris.Player;
using Remiris.Shared;

namespace Remiris.Coop;

/// <summary>v9 co-op interaction wheel, "Signals" (OPTION, Oriid 12/03: "develop co-op emotes where the players can emote
/// with each other ... an interaction wheel with co-op options including the emote menu", Helldivers as the example).
/// Each player holds their own co-op HUD button (pad: touchpad or Share; keys V, seat 2 N). A tap still only shows the
/// HUD; held past WheelOpenHold the wheel opens around that player, the look stick (or the mouse, or for keyboard seat 2
/// the move keys) points at a wedge, and letting go picks it. Pages: Calls (the first ring), Replies, Emotes, and the
/// paired emotes one step down from Emotes ("Together"). Pointing at a page wedge swaps that ring in.
/// Text (names, captions, asks) is the story thread's data/text/coop_wheel.json. Captions and marks are world objects (a
/// line over the speaker, a marker in the seat colour), so both views show them, shared or split. Calls and replies work
/// in a fight; emotes wait until it is over. A paired emote waits for the partner, who joins from their own wheel or by
/// pressing Use within reach. [DRAFT - Claude] Numbers are PROTOTYPE guesses.</summary>
public partial class CoopInteract : Node
{
    /// <summary>One wedge. Kind: call, reply, emote, pair, page.</summary>
    public sealed record Item(string Id, string Label, string Kind, string[] Lines, string Ask = "", string[] Hanging = null, string Prompt = "")
    {
        public Dictionary<string, string[]> ByWhat;   // the Mark's captions: foe, item, place
    }

    public const string TextPath = "res://data/text/coop_wheel.json";
    public static string WheelName { get; private set; } = "Signals";
    public static readonly Dictionary<string, string> Ui = new();
    public static readonly Dictionary<string, Item[]> Pages = new();
    static readonly Dictionary<string, string> PageNames = new();
    static bool _loaded;

    /// <summary>Calls on the first ring, in this order; the page wedges close it.</summary>
    static readonly string[] CallOrder = { "ping", "follow_me", "come_here", "wait", "cover_me", "tandem_now", "combo", "trade", "revive" };

    public static string PageName(string page) => page == "calls" ? WheelName : PageNames.TryGetValue(page, out var v) && !string.IsNullOrEmpty(v) ? v : page switch
    {
        "replies" => "Replies", "emotes" => "Emotes", "together" => "Together", _ => page,
    };

    public static void Load()
    {
        if (_loaded) return;
        _loaded = true;
        var calls = new List<Item>(); var replies = new List<Item>(); var emotes = new List<Item>(); var pairs = new List<Item>();
        try
        {
            using var doc = JsonDocument.Parse(FileAccess.GetFileAsString(TextPath), new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
            var r = doc.RootElement;
            string Str(JsonElement e, string k) => e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";
            string[] Arr(JsonElement e) => e.ValueKind == JsonValueKind.Array ? e.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString()).ToArray() : System.Array.Empty<string>();
            if (r.TryGetProperty("wheel", out var w))
            {
                WheelName = Str(w, "name") is { Length: > 0 } n ? n : WheelName;
                foreach (var pr in w.EnumerateObject()) if (pr.Value.ValueKind == JsonValueKind.String) Ui[pr.Name] = pr.Value.GetString();
                if (w.TryGetProperty("pages", out var pg) && pg.ValueKind == JsonValueKind.Object) foreach (var pr in pg.EnumerateObject()) PageNames[pr.Name] = pr.Value.GetString();
            }
            if (r.TryGetProperty("pairUi", out var pu)) foreach (var pr in pu.EnumerateObject()) if (pr.Value.ValueKind == JsonValueKind.String) Ui["pair_" + pr.Name] = pr.Value.GetString();
            if (r.TryGetProperty("calls", out var cs))
                foreach (var c in cs.EnumerateArray())
                {
                    var caps = new Dictionary<string, string[]>();
                    if (c.TryGetProperty("captions", out var cp) && cp.ValueKind == JsonValueKind.Object) foreach (var pr in cp.EnumerateObject()) caps[pr.Name] = Arr(pr.Value);
                    calls.Add(new Item(Str(c, "id"), Str(c, "label"), "call", caps.TryGetValue("any", out var any) ? any : caps.Values.FirstOrDefault() ?? System.Array.Empty<string>()) { ByWhat = caps });
                }
            if (r.TryGetProperty("replies", out var rs))
                foreach (var c in rs.EnumerateArray()) replies.Add(new Item(Str(c, "id"), Str(c, "label"), "reply", c.TryGetProperty("captions", out var cp) ? Arr(cp) : System.Array.Empty<string>()));
            if (r.TryGetProperty("emotes", out var es))
                foreach (var c in es.EnumerateArray()) emotes.Add(new Item(Str(c, "id"), Str(c, "label"), "emote", Str(c, "caption") is { Length: > 0 } cap ? new[] { cap } : System.Array.Empty<string>()));
            if (r.TryGetProperty("paired", out var ps))
                foreach (var c in ps.EnumerateArray())
                    pairs.Add(new Item(Str(c, "id"), Str(c, "label"), "pair", System.Array.Empty<string>(), Str(c, "ask"), c.TryGetProperty("leftHanging", out var lh) ? Arr(lh) : null, Str(c, "prompt")));
        }
        catch (System.Exception e) { GD.PrintErr($"coop wheel text: {e.Message}"); }
        if (calls.Count == 0) calls.Add(new Item("ping", "Mark", "call", new[] { "There." }));
        if (emotes.Count == 0) emotes.Add(new Item("wave", "Wave", "emote", new[] { "Hey!" }));
        // Trade is asked like a paired emote: the caption hangs over the asker until the partner joins (Use or Trade)
        int ti = calls.FindIndex(c => c.Id == "trade");
        if (ti >= 0) calls[ti] = calls[ti] with { Ask = calls[ti].Lines.FirstOrDefault() ?? "Want to trade?", Prompt = U("trade_join", "Trade"), Hanging = System.Array.Empty<string>() };
        var callRing = CallOrder.Select(id => calls.FirstOrDefault(c => c.Id == id)).Where(c => c != null).ToList();
        if (replies.Count > 0) callRing.Add(new Item("replies", PageName("replies"), "page", null));
        callRing.Add(new Item("emotes", PageName("emotes"), "page", null));
        var emoteRing = emotes.ToList();
        if (pairs.Count > 0) emoteRing.Add(new Item("together", PageName("together"), "page", null));
        Pages["calls"] = callRing.ToArray();
        Pages["replies"] = replies.ToArray();
        Pages["emotes"] = emoteRing.ToArray();
        Pages["together"] = pairs.ToArray();
    }

    public static IEnumerable<Item> All { get { Load(); return Pages.Values.SelectMany(x => x).Where(i => i.Kind != "page"); } }
    public static Item Find(string id) => All.FirstOrDefault(i => i.Id == id);
    public static string U(string key, string fb) { Load(); return Ui.TryGetValue(key, out var v) && !string.IsNullOrEmpty(v) ? v : fb; }

    sealed class Seat
    {
        public PlayerController P;
        public int Index;
        public float Hold;
        public bool Open;
        public string Page = "calls";
        public int Hover = -1;
        public float Dwell;
        public string Emote = "";
        public float EmoteT, EmoteLen;
        public float Hp;
        public Vector3 At;
        public float FaceYaw = float.NaN;
        public string Offer = "";
        public float OfferT;
        public bool UseWas;
        public Label3D Line;
        public float LineT;
        public float ComeT;
        public Node3D ComeMark;
    }

    readonly Seat[] _s = new Seat[2];
    public DynamicSplitCamera Rig;
    /// <summary>The trade window (CoopTrade.cs).</summary>
    public CoopTrade Trade { get; private set; }
    /// <summary>Who is down (the session's revive state). Null outside a session.</summary>
    public System.Func<int, bool> Downed;
    CanvasLayer _layer;
    readonly WheelView[] _views = new WheelView[2];
    readonly List<(Node3D node, float left)> _markers = new();
    readonly RandomNumberGenerator _rng = new();

    /// <summary>The art thread's real emote clips on the body (HumanRig.PlayEmote, data/anim/rig_clips.json HR_EM_*, 12/04).
    /// Declared before ClipPlayer, since static fields start in text order.</summary>
    public static readonly System.Func<HumanRig, string, float, bool> RealClips = (r, name, t) => r.PlayEmote(name, t);
    /// <summary>Plays a named HumanRig clip at a time on a rig and returns true, or false when the body has no such clip.
    /// Starts as <see cref="RealClips"/>; null gives every emote the code pose.</summary>
    public static System.Func<HumanRig, string, float, bool> ClipPlayer = RealClips;

    /// <summary>Tests hold a seat's wheel button through this.</summary>
    public readonly bool[] ScriptedHold = new bool[2];
    /// <summary>Stills only: the world yaw a seat's emote faces (toward the camera).</summary>
    public readonly float?[] ShotFace = new float?[2];
    public int Picks { get; private set; }
    public int PairsPlayed { get; private set; }
    public string LastPick(int seat) => _last[seat];
    readonly string[] _last = { "", "" };

    public static CoopInteract Attach(Node parent, PlayerController p1, PlayerController p2, DynamicSplitCamera rig)
    {
        Load();
        CoopSounds.Ensure();
        var ci = new CoopInteract { Name = "CoopInteract", Rig = rig };
        ci._s[0] = new Seat { P = p1, Index = 0 };
        ci._s[1] = new Seat { P = p2, Index = 1 };
        ci.Trade = CoopTrade.Attach(ci, p1, p2);
        parent.AddChild(ci);
        return ci;
    }

    public override void _Ready()
    {
        _layer = new CanvasLayer { Name = "CoopWheelLayer", Layer = 6 };
        AddChild(_layer);
        for (int i = 0; i < 2; i++)
        {
            _views[i] = new WheelView { Name = "Wheel" + (i + 1), Host = this, SeatIndex = i, Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
            _layer.AddChild(_views[i]);
            if (_s[i].P?.Rig is HumanRig r) { int k = i; r.PoseOverlay = (rig, d) => PoseSeat(_s[k], rig, d); }
        }
    }

    public override void _ExitTree()
    {
        foreach (var s in _s)
        {
            if (s?.P == null || !IsInstanceValid(s.P)) continue;
            s.P.CoopWheelOpen = false;
            if (s.P.Gear != null && IsInstanceValid(s.P.Gear)) s.P.Gear.Stowed = false;
            if (s.P.Rig is HumanRig r && IsInstanceValid(r)) r.PoseOverlay = null;
            if (s.Line != null && IsInstanceValid(s.Line)) s.Line.QueueFree();
        }
        foreach (var (n, _) in _markers) if (IsInstanceValid(n)) n.QueueFree();
        _markers.Clear();
    }

    // ------------------------------------------------------------------ reads (tests, HUD)
    public bool IsOpen(int seat) => _s[seat]?.Open == true;
    public string PageOf(int seat) => _s[seat]?.Page ?? "";
    public Item[] Ring(int seat) => Pages.TryGetValue(_s[seat]?.Page ?? "calls", out var r) ? r : System.Array.Empty<Item>();
    public Item Hovered(int seat) { var s = _s[seat]; if (s == null || s.Hover < 0) return null; var ring = Ring(seat); return s.Hover < ring.Length ? ring[s.Hover] : null; }
    public string EmoteOf(int seat) => _s[seat]?.Emote ?? "";
    public string OfferOf(int seat) => _s[seat]?.Offer ?? "";
    public string LineOf(int seat) => _s[seat]?.Line != null && IsInstanceValid(_s[seat].Line) && _s[seat].Line.Visible ? _s[seat].Line.Text : "";
    public IEnumerable<Node3D> Markers => _markers.Select(m => m.node).Where(n => IsInstanceValid(n));
    public Vector2 WheelCentre(int seat) => _views[seat]?.Centre ?? Vector2.Zero;
    public float WheelRadius(int seat) => _views[seat]?.Radius ?? 0f;
    public bool WheelShown(int seat) => _views[seat]?.Visible == true;
    /// <summary>False for a wedge that cannot be picked right now (Revive me while standing).</summary>
    public bool Usable(int seat, Item it) => it != null && (it.Id != "revive" || (Downed?.Invoke(seat) ?? false))
        && (it.Id != "trade" || _s[seat]?.P == null || !_s[seat].P.InCombat);

    /// <summary>A line over a seat's head (the trade window uses it for its results).</summary>
    public void SayFor(int seat, string text, float time = CoopTuning.CalloutTime, bool muted = false) { if (_s[seat]?.P != null && IsInstanceValid(_s[seat].P)) Say(_s[seat], text, time, muted); }

    /// <summary>The trade went through: both nod.</summary>
    public void TradeDone() { foreach (var s in _s) if (s?.P != null && IsInstanceValid(s.P)) StartEmote(s, "nod", 1.2f); }

    /// <summary>Picks an item for a seat as if pointed at and let go (tests).</summary>
    public void Choose(int seat, string id)
    {
        var it = Find(id);
        if (it != null && _s[seat]?.P != null) Do(_s[seat], it);
    }

    // ------------------------------------------------------------------ per frame
    public override void _Process(double delta)
    {
        float d = (float)delta;
        for (int i = 0; i < 2; i++)
        {
            var s = _s[i];
            if (s?.P == null || !IsInstanceValid(s.P)) continue;
            WheelTick(s, d);
            BodyTick(s, d);
            LineTick(s, d);
        }
        for (int i = _markers.Count - 1; i >= 0; i--)
        {
            var (n, left) = _markers[i];
            left -= d;
            if (left <= 0f || !IsInstanceValid(n)) { if (IsInstanceValid(n)) n.QueueFree(); _markers.RemoveAt(i); continue; }
            _markers[i] = (n, left);
            if (left < 1f) foreach (var g in n.FindChildren("*", "GeometryInstance3D", true, false).OfType<GeometryInstance3D>()) g.Transparency = 1f - left;
        }
        for (int i = 0; i < 2; i++) _views[i]?.QueueRedraw();
    }

    void WheelTick(Seat s, float d)
    {
        var p = s.P;
        bool held = ScriptedHold[s.Index] || p.CoopHudHeld;
        if (Trade?.Active == true)
        {   // the HUD button cancels the trade window instead; it must be let go before the wheel can open again
            s.Hold = -1e6f; if (s.Open) { s.Open = false; p.CoopWheelOpen = false; s.Hover = -1; } _views[s.Index].Visible = false; return;
        }
        if (held && !p.Health.IsDead) s.Hold += d; else s.Hold = 0f;
        if (!s.Open && s.Hold >= CoopTuning.WheelOpenHold)
        {
            s.Open = true; s.Page = "calls"; s.Hover = -1; s.Dwell = 0f;
            p.CoopWheelOpen = true; p.CoopWheelAim = Vector2.Zero;
            CoopSounds.Play("coop_wheel_open");
        }
        if (!s.Open) { _views[s.Index].Visible = false; return; }
        if (!held || p.Health.IsDead)
        {
            s.Open = false; p.CoopWheelOpen = false; _views[s.Index].Visible = false;
            var pick = Hovered(s.Index);
            s.Page = "calls"; s.Hover = -1;
            if (pick != null && pick.Kind != "page" && Usable(s.Index, pick)) { CoopSounds.Play("coop_wheel_pick"); Do(s, pick); }
            return;
        }
        var aim = p.CoopWheelAim;
        var ring = Ring(s.Index);
        int was = s.Hover;
        s.Hover = aim.Length() >= CoopTuning.WheelPick ? Wedge(aim, ring.Length) : (s.Hover >= 0 && aim.Length() > 0.2f ? s.Hover : -1);
        if (s.Hover != was) { s.Dwell = 0f; if (s.Hover >= 0) CoopSounds.Play("coop_wheel_tick"); } else s.Dwell += d;
        if (s.Hover >= 0 && ring[s.Hover].Kind == "page" && s.Dwell >= CoopTuning.WheelSubmenuDwell)
        {   // that page's ring swaps in; the same direction now points into it
            s.Page = ring[s.Hover].Id; s.Dwell = 0f;
            CoopSounds.Play("coop_wheel_page");
            s.Hover = Wedge(aim, Ring(s.Index).Length);
        }
        _views[s.Index].Visible = true;
    }

    /// <summary>Wedge index for a direction (screen sense, +Y down), 0 at the top, clockwise.</summary>
    public static int Wedge(Vector2 aim, int count)
    {
        if (count <= 0) return -1;
        float ang = Mathf.Atan2(aim.X, -aim.Y);
        float step = Mathf.Tau / count;
        return (int)Mathf.PosMod(Mathf.Round(ang / step), count);
    }

    string Pick(string[] lines) => lines == null || lines.Length == 0 ? "" : lines[_rng.RandiRange(0, lines.Length - 1)];
    static string SeatName(int i) => i == 0 ? "P1" : "P2";

    // ------------------------------------------------------------------ actions
    void Do(Seat s, Item it)
    {
        if (it == null) return;
        Picks++; _last[s.Index] = it.Id;
        var mate = _s[1 - s.Index];
        if (it.Kind is "emote" or "pair" || it.Id == "trade")
        {
            if (Remiris.Story.StoryUi.AnyOpen) { Say(s, U("blocked_talk", "Not while someone is talking."), 2f, true); return; }
            if (s.P.InCombat) { Say(s, it.Id == "trade" ? U("trade_fight", "No trading in a fight.") : U("blocked_fight", "Emotes wait until the fight is over."), 2f, true); return; }
        }
        switch (it.Kind)
        {
            case "emote":
                StartEmote(s, it.Id, it.Id == "sit" ? 999f : CoopTuning.EmoteTime);
                CoopSounds.Play("coop_emote", s.P.GlobalPosition + Vector3.Up);
                if (it.Lines.Length > 0) Say(s, Pick(it.Lines), 2f);
                break;
            case "reply":
                Say(s, Pick(it.Lines));
                CoopSounds.Play("coop_reply");
                StartEmote(s, it.Id switch { "yes" => "nod", "no" => "shake", "thanks" => "nod", "sorry" => "hang", "well_done" => "thumb", "go_on" => "after_you", _ => "" }, 1.4f);
                break;
            case "call" when it.Id != "trade":
                Call(s, mate, it);
                break;
            case "call":
            case "pair":
                if (mate?.P != null && IsInstanceValid(mate.P) && mate.Offer == it.Id && Near(s, mate)) PlayPair(mate, s, it);
                else
                {
                    s.Offer = it.Id; s.OfferT = CoopTuning.PairOfferTime;
                    bool far = mate?.P == null || !IsInstanceValid(mate.P) || !Near(s, mate);
                    Say(s, it.Ask + (far ? "\n" + U("partner_far", "Too far away. Get closer.") : ""), CoopTuning.PairOfferTime);
                    StartEmote(s, it.Id == "trade" ? "palm" : it.Id + "_offer", CoopTuning.PairOfferTime);
                    CoopSounds.Play("coop_offer", s.P.GlobalPosition + Vector3.Up);
                }
                break;
        }
    }

    void Call(Seat s, Seat mate, Item it)
    {
        if (it.Id != "ping") CoopSounds.Play("coop_call");
        switch (it.Id)
        {
            case "ping": Ping(s, it); StartEmote(s, "point", 1.2f); return;
            case "follow_me":
                Say(s, Pick(it.Lines)); StartEmote(s, "point", 1.2f);
                Beacon(s, s.P, it.Label, CoopTuning.FollowTime);
                return;
            case "come_here":
                Say(s, Pick(it.Lines)); StartEmote(s, "beckon", 1.4f);
                s.ComeMark = Beacon(s, s.P, it.Label, CoopTuning.ComeHereMax); s.ComeT = CoopTuning.ComeHereMax;
                return;
            case "wait": Say(s, Pick(it.Lines)); StartEmote(s, "palm", 1.6f); return;
            case "revive":
                Say(s, Pick(it.Lines)); Beacon(s, s.P, it.Label, CoopTuning.FollowTime);
                return;
            case "cover_me":
                Say(s, Pick(it.Lines)); StartEmote(s, "palm", 1.0f);
                foreach (var e in GetTree().GetNodesInGroup("enemy").OfType<EnemyAI>())
                    if (IsInstanceValid(e) && e.Health != null && !e.Health.IsDead && ReferenceEquals(e.Target, s.P) && e.GlobalPosition.DistanceTo(s.P.GlobalPosition) <= CoopTuning.CoverRange)
                        Mark(s, e.GlobalPosition, "", e);
                return;
            case "combo":
            {   // the elements thread (12/04): ask for the finisher on my last setup; a companion with it answers
                var line = Remiris.World.ElementCombos.Call(s.P, out var spot);
                Say(s, line ?? Pick(it.Lines)); StartEmote(s, "point", 1.0f);
                if (line != null) Mark(s, spot, it.Label, null);
                return;
            }
            case "tandem_now":
                Say(s, Pick(it.Lines)); StartEmote(s, "point", 1.0f);
                if (mate?.P != null && IsInstanceValid(mate.P)) Beacon(s, mate.P, it.Label, CoopTuning.TandemCallTime, ring: true);
                return;
            default:
                Say(s, Pick(it.Lines));
                return;
        }
    }

    bool Near(Seat a, Seat b) => a.P.GlobalPosition.DistanceTo(b.P.GlobalPosition) <= CoopTuning.PairReach;

    static float GapFor(string id) => id switch { "embrace" => 0.5f, "back_to_back" => 0.55f, "high_five" => 1.05f, _ => 0.95f };

    void PlayPair(Seat asker, Seat joiner, Item it)
    {
        if (it == null) return;
        string id = it.Id;
        asker.Offer = ""; joiner.Offer = "";
        if (id == "trade")
        {
            StopEmote(asker); StopEmote(joiner);
            if (asker.Line != null && IsInstanceValid(asker.Line)) asker.Line.Visible = false;
            Trade?.Open();
            return;
        }
        PairsPlayed++;
        var a = asker.P.GlobalPosition; var b = joiner.P.GlobalPosition;
        var mid = (a + b) * 0.5f; var dir = b - a; dir.Y = 0f;
        dir = dir.LengthSquared() > 0.0001f ? dir.Normalized() : Vector3.Forward;
        float gap = GapFor(id);
        asker.P.GlobalPosition = new Vector3(mid.X, a.Y, mid.Z) - dir * gap * 0.5f;
        joiner.P.GlobalPosition = new Vector3(mid.X, b.Y, mid.Z) + dir * gap * 0.5f;
        float towardB = Mathf.Atan2(-dir.X, -dir.Z), towardA = Mathf.Atan2(dir.X, dir.Z);
        bool backs = id == "back_to_back";
        float len = id switch { "high_five" => 1.3f, "toast" => 2.6f, "back_to_back" => 3f, _ => 2f };
        StartEmote(asker, id, len); StartEmote(joiner, id, len);
        asker.FaceYaw = backs ? towardA : towardB;
        joiner.FaceYaw = backs ? towardB : towardA;
        asker.LineT = 0f;
        if (asker.Line != null && IsInstanceValid(asker.Line)) asker.Line.Visible = false;
        if (id == "high_five") GetTree().CreateTimer(0.38f).Timeout += () => { Pop(mid + Vector3.Up * 1.95f, asker.Index); CoopSounds.Play("coop_clap", mid + Vector3.Up * 1.95f); };
        if (id == "toast") GetTree().CreateTimer(0.55f).Timeout += () => { Pop(mid + Vector3.Up * 1.45f, asker.Index, 0.6f); CoopSounds.Play("coop_clink", mid + Vector3.Up * 1.45f); };
        string touch = id switch { "arm_clasp" => "coop_clasp", "embrace" => "coop_embrace", "back_to_back" => "coop_back_to_back", _ => "" };
        if (touch.Length > 0) GetTree().CreateTimer(id == "arm_clasp" ? 0.35f : 0.25f).Timeout += () => CoopSounds.Play(touch, mid + Vector3.Up * 1.2f);
    }

    void StartEmote(Seat s, string id, float len)
    {
        if (string.IsNullOrEmpty(id)) return;
        s.Emote = id; s.EmoteT = 0f; s.EmoteLen = len;
        s.Hp = s.P.Health.Current; s.At = s.P.GlobalPosition;
        s.FaceYaw = float.NaN;
    }

    void StopEmote(Seat s, bool hanging = false)
    {
        s.Emote = ""; s.FaceYaw = float.NaN;
        if (s.Offer.Length > 0)
        {
            var it = Find(s.Offer);
            s.Offer = "";
            if (hanging && it?.Hanging is { Length: > 0 } h) { Say(s, Pick(h), 2.2f); CoopSounds.Play("coop_left_hanging", s.P.GlobalPosition + Vector3.Up); }
            else if (s.Line != null && IsInstanceValid(s.Line)) s.LineT = 0f;
        }
    }

    void BodyTick(Seat s, float d)
    {
        var p = s.P;
        var mate = _s[1 - s.Index];
        if (s.ComeMark != null)
        {
            s.ComeT -= d;
            bool arrived = mate?.P != null && IsInstanceValid(mate.P) && mate.P.GlobalPosition.DistanceTo(p.GlobalPosition) <= CoopTuning.PairReach;
            if (arrived || s.ComeT <= 0f || !IsInstanceValid(s.ComeMark)) { if (IsInstanceValid(s.ComeMark)) Expire(s.ComeMark); s.ComeMark = null; }
        }
        if (s.Offer.Length > 0)
        {
            s.OfferT -= d;
            bool use = mate?.P != null && IsInstanceValid(mate.P) && CoopInput.Held(mate.Index, InputActions.Use) && !mate.P.CoopWheelOpen;
            if (use && !mate.UseWas && Near(s, mate)) { mate.UseWas = true; PlayPair(s, mate, Find(s.Offer)); return; }
            if (mate != null) mate.UseWas = use;
            if (s.OfferT <= 0f) StopEmote(s, hanging: true);
            else if (s.Line != null && IsInstanceValid(s.Line) && mate?.P != null && Find(s.Offer) is { } it)
                s.Line.Text = Near(s, mate) ? $"{it.Ask}\n{SeatName(mate.Index)}: {(it.Prompt.Length > 0 ? it.Prompt : U("pair_join", "Join in"))} (Use)" : $"{it.Ask}\n{U("partner_far", "Too far away. Get closer.")}";
        }
        if (s.Emote.Length == 0) return;
        s.EmoteT += d;
        bool moved = new Vector2(p.Velocity.X, p.Velocity.Z).Length() > 0.6f && s.At.DistanceTo(p.GlobalPosition) > 0.3f;
        bool busy = p.Combat != null && p.Combat.Phase != CombatPhase.Idle || p.IsBlocking || p.Aiming || (p.Caster?.IsCharging ?? false);
        bool hurt = p.Health.Current < s.Hp - 0.01f || p.Health.IsDead;
        if (s.EmoteT >= s.EmoteLen || moved || busy || hurt) StopEmote(s, hanging: s.EmoteT >= s.EmoteLen && !moved && !busy && !hurt);
    }

    // ------------------------------------------------------------------ captions, marks, beacons
    void Say(Seat s, string text, float time = CoopTuning.CalloutTime, bool muted = false)
    {
        if (string.IsNullOrEmpty(text)) return;
        var col = s.Index == 0 ? DynamicSplitCamera.ColA : DynamicSplitCamera.ColB;
        if (s.Line == null || !IsInstanceValid(s.Line))
        {
            s.Line = new Label3D
            {
                Name = "CoopLine", Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, NoDepthTest = true, FixedSize = true,
                PixelSize = 0.0009f, FontSize = 34, OutlineSize = 10, OutlineModulate = new Color(0, 0, 0, 0.85f), RenderPriority = 10,
                OutlineRenderPriority = 9, Position = Vector3.Up * 2.35f, VerticalAlignment = VerticalAlignment.Bottom,
            };
            s.P.AddChild(s.Line);
        }
        s.Line.Modulate = muted ? col.Lerp(new Color(0.75f, 0.75f, 0.75f), 0.6f) : col;
        s.Line.Text = text; s.Line.Visible = true; s.LineT = time;
    }

    void LineTick(Seat s, float d)
    {
        if (s.Line == null || !IsInstanceValid(s.Line) || !s.Line.Visible) return;
        s.LineT -= d;
        if (s.LineT <= 0f) s.Line.Visible = false;
    }

    /// <summary>Mark: the foe nearest the facing (within PingFoeCone) gets a seat-coloured diamond over its head; else the
    /// ground (or wall) the player faces, up to PingRange, gets a marker. The caption fits what was marked.</summary>
    void Ping(Seat s, Item it)
    {
        var p = s.P;
        string Cap(string what) => it.ByWhat != null && it.ByWhat.TryGetValue(what, out var l) && l.Length > 0 ? Pick(l) : Pick(it.Lines);
        var eye = p.GlobalPosition + Vector3.Up * 1.6f;
        var fwd = -p.GlobalBasis.Z; fwd.Y = 0f; fwd = fwd.LengthSquared() > 0.0001f ? fwd.Normalized() : Vector3.Forward;
        EnemyAI best = null; float bestAng = CoopTuning.PingFoeCone;
        foreach (var e in GetTree().GetNodesInGroup("enemy").OfType<EnemyAI>())
        {
            if (!IsInstanceValid(e) || e.Health == null || e.Health.IsDead) continue;
            var to = e.GlobalPosition - p.GlobalPosition; to.Y = 0f;
            if (to.Length() > CoopTuning.PingRange || to.Length() < 0.5f) continue;
            float ang = Mathf.RadToDeg(fwd.AngleTo(to.Normalized()));
            if (ang < bestAng) { bestAng = ang; best = e; }
        }
        if (best != null) { Mark(s, best.GlobalPosition, it.Label, best); Say(s, Cap("foe")); CoopSounds.Play("coop_mark", best.GlobalPosition); return; }
        var space = p.GetWorld3D().DirectSpaceState;
        var down = (fwd * 0.97f + Vector3.Down * 0.24f).Normalized();
        using var q = PhysicsRayQueryParameters3D.Create(eye, eye + down * CoopTuning.PingRange);
        var ex = new Godot.Collections.Array<Rid> { p.GetRid() };
        var mate = _s[1 - s.Index]?.P;
        if (mate != null && IsInstanceValid(mate)) ex.Add(mate.GetRid());
        q.Exclude = ex;
        var hit = space.IntersectRay(q);
        var at = hit.Count > 0 ? (Vector3)hit["position"] : eye + down * CoopTuning.PingRange;
        Mark(s, at, it.Label, null);
        Say(s, Cap("place"));
        CoopSounds.Play("coop_mark", at);
    }

    static StandardMaterial3D Glow(Color c, float a) => new()
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = c with { A = a },
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha, CullMode = BaseMaterial3D.CullModeEnum.Disabled,
    };

    Label3D Tag(Seat s, string word) => new()
    {
        Text = word.Length > 0 ? $"{SeatName(s.Index)}  {word}" : SeatName(s.Index), Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, NoDepthTest = true, FixedSize = true,
        PixelSize = 0.0008f, FontSize = 28, OutlineSize = 8, Modulate = s.Index == 0 ? DynamicSplitCamera.ColA : DynamicSplitCamera.ColB,
        OutlineModulate = new Color(0, 0, 0, 0.85f), RenderPriority = 10, OutlineRenderPriority = 9,
    };

    /// <summary>A mark in the seat colour: a ring and a light beam on the ground, or (for a foe) a diamond that follows it.</summary>
    void Mark(Seat s, Vector3 at, string word, Node3D follow)
    {
        var col = s.Index == 0 ? DynamicSplitCamera.ColA : DynamicSplitCamera.ColB;
        var root = new Node3D { Name = "CoopMarker" };
        var tag = Tag(s, word);
        if (follow != null)
        {
            float h = follow is EnemyAI e && e.Def != null ? Mathf.Max(2.3f, e.Def.Radius * 2f + 1.7f) : 2.4f;
            root.AddChild(new MeshInstance3D { Name = "Diamond", Mesh = new PrismMesh { Size = new Vector3(0.36f, 0.42f, 0.12f) }, MaterialOverride = Glow(col, 0.85f),
                                               CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Position = Vector3.Up * h, RotationDegrees = new Vector3(180f, 0f, 0f) });
            tag.Position = Vector3.Up * (h + 0.45f);
            root.AddChild(tag);
            follow.AddChild(root);
        }
        else
        {
            root.AddChild(new MeshInstance3D { Name = "Ring", Mesh = new TorusMesh { InnerRadius = 0.5f, OuterRadius = 0.62f, Rings = 24, RingSegments = 6 }, MaterialOverride = Glow(col, 0.8f),
                                               CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Position = Vector3.Up * 0.05f, Scale = new Vector3(1f, 0.15f, 1f) });
            root.AddChild(new MeshInstance3D { Name = "Beam", Mesh = new CylinderMesh { TopRadius = 0.05f, BottomRadius = 0.09f, Height = 3f, RadialSegments = 8 }, MaterialOverride = Glow(col, 0.35f),
                                               CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Position = Vector3.Up * 1.5f });
            tag.Position = Vector3.Up * 3.3f;
            root.AddChild(tag);
            (s.P.GetParent() ?? this).AddChild(root);
            root.GlobalPosition = at;
        }
        Keep(root, $"{s.Index}:mark:{(follow != null ? follow.GetInstanceId().ToString() : word)}", CoopTuning.MarkerTime);
    }

    /// <summary>A beacon carried by a player (Follow me, Come here, Revive me; a ring on the partner for Tandem now).</summary>
    Node3D Beacon(Seat s, Node3D on, string word, float time, bool ring = false)
    {
        var col = s.Index == 0 ? DynamicSplitCamera.ColA : DynamicSplitCamera.ColB;
        var root = new Node3D { Name = "CoopBeacon" };
        if (ring)
        {
            var r = new MeshInstance3D { Name = "Ring", Mesh = new TorusMesh { InnerRadius = 0.7f, OuterRadius = 0.82f, Rings = 24, RingSegments = 6 }, MaterialOverride = Glow(col, 0.85f),
                                         CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Position = Vector3.Up * 1.1f, Scale = new Vector3(1f, 0.15f, 1f) };
            root.AddChild(r);
            var tw = r.CreateTween().SetLoops(Mathf.Max(1, (int)Mathf.Ceil(time / 0.5f)));
            tw.TweenProperty(r, "scale", new Vector3(1.25f, 0.15f, 1.25f), 0.25f);
            tw.TweenProperty(r, "scale", new Vector3(1f, 0.15f, 1f), 0.25f);
        }
        else
            root.AddChild(new MeshInstance3D { Name = "Beam", Mesh = new CylinderMesh { TopRadius = 0.04f, BottomRadius = 0.1f, Height = 6f, RadialSegments = 8 }, MaterialOverride = Glow(col, 0.4f),
                                               CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Position = Vector3.Up * 5f });
        var tag = Tag(s, word); tag.Position = Vector3.Up * (ring ? 2.9f : 8.3f);
        root.AddChild(tag);
        on.AddChild(root);
        Keep(root, $"{s.Index}:beacon:{word}", time);
        return root;
    }

    void Keep(Node3D root, string key, float time)
    {
        for (int i = _markers.Count - 1; i >= 0; i--)
            if (IsInstanceValid(_markers[i].node) && _markers[i].node.GetMeta("coop_mark", "").AsString() == key) { _markers[i].node.QueueFree(); _markers.RemoveAt(i); }
        root.SetMeta("coop_mark", key);
        _markers.Add((root, time));
    }

    void Expire(Node3D n) { for (int i = 0; i < _markers.Count; i++) if (_markers[i].node == n) _markers[i] = (n, Mathf.Min(_markers[i].left, 0.5f)); }

    /// <summary>The slap (or the knock of flasks): a short burst in both seat colours.</summary>
    void Pop(Vector3 at, int seat, float size = 1f)
    {
        if (!IsInsideTree()) return;
        var root = new Node3D { Name = "CoopPop" };
        for (int i = 0; i < 2; i++)
        {
            var m = new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.12f * size, Height = 0.24f * size, RadialSegments = 10, Rings = 5 }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                                         MaterialOverride = Glow(i == 0 ? DynamicSplitCamera.ColA : DynamicSplitCamera.ColB, 0.9f) };
            root.AddChild(m);
            var tw = m.CreateTween();
            tw.TweenProperty(m, "scale", Vector3.One * (i == 0 ? 3.2f : 2.2f), 0.28f).SetEase(Tween.EaseType.Out);
            tw.Parallel().TweenProperty(m, "transparency", 1f, 0.28f);
        }
        (_s[seat]?.P?.GetParent() ?? (Node)this).AddChild(root);
        root.GlobalPosition = at;
        _markers.Add((root, 0.4f));
    }

    // ------------------------------------------------------------------ the body's pose
    /// <summary>Writes the emote pose over the rig's own pose. Joint sense (HumanRig): shoulder X + raises the arm forward
    /// and up, left shoulder Z - / right Z + lift it out to the side, elbow + bends, knee - bends, thigh X + forward,
    /// spine X - leans forward, head X + looks down.</summary>
    bool PoseSeat(Seat s, HumanRig r, float d)
    {
        if (s.P.Gear != null) s.P.Gear.Stowed = s.Emote.Length > 0;
        if (s.Emote.Length == 0) return false;
        float t = s.EmoteT, w = Mathf.Sin(t * 9f);
        float inn = Mathf.Clamp(t / 0.25f, 0f, 1f);
        void J(int j, float v) => r.SetTarget(j, Mathf.Lerp(r.Target(j), v, inn));
        float face = 0f;
        if (!float.IsNaN(s.FaceYaw)) face = Mathf.AngleDifference(s.P.GlobalRotation.Y, s.FaceYaw);
        else if (ShotFace[s.Index] is float sf) face = Mathf.AngleDifference(s.P.GlobalRotation.Y, sf);
        var rootRot = new Vector3(0f, face, 0f);
        r.SetRoot(Vector3.Zero, rootRot);
        r.SetPoseName("emote-" + s.Emote);
        // the art thread's real clips (HR_EM_<id> in the HumanRig clip set) win when the body has them; the code pose is the fallback
        if (ClipPlayer != null && ClipPlayer(r, "HR_EM_" + s.Emote, t)) return true;
        int H = HumanRig.Joint.HeadX, HY = HumanRig.Joint.HeadY, SX = HumanRig.Joint.SpineX, SY = HumanRig.Joint.SpineY, SZ = HumanRig.Joint.SpineZ, CX = HumanRig.Joint.ChestX;
        int LX = HumanRig.Joint.ShLX, LZ = HumanRig.Joint.ShLZ, RX = HumanRig.Joint.ShRX, RZ = HumanRig.Joint.ShRZ, EL = HumanRig.Joint.ElL, ER = HumanRig.Joint.ElR;
        int TLX = HumanRig.Joint.ThLX, TRX = HumanRig.Joint.ThRX, TLZ = HumanRig.Joint.ThLZ, TRZ = HumanRig.Joint.ThRZ, KL = HumanRig.Joint.KnL, KR = HumanRig.Joint.KnR, HD = HumanRig.Joint.HipDrop;
        float Bell(float a, float b) => t <= a || t >= b ? 0f : Mathf.Sin((t - a) / (b - a) * Mathf.Pi);
        switch (s.Emote)
        {
            // ---- solo emotes (story thread's list)
            case "wave": J(RX, 2.75f); J(RZ, 0.35f + w * 0.3f); J(ER, 0.5f + w * 0.25f); J(H, -0.1f); break;
            case "bow": { float k = Mathf.Clamp(Bell(0f, 1.8f) * 1.4f, 0f, 1f); J(SX, -0.75f * k); J(H, 0.35f * k); J(LX, -0.15f * k); J(RX, -0.15f * k); } break;
            case "cheer":
                { float b = Mathf.Abs(Mathf.Sin(t * 6f)); J(LX, 2.9f); J(RX, 2.9f); J(LZ, -0.35f - b * 0.2f); J(RZ, 0.35f + b * 0.2f); J(EL, 0.5f); J(ER, 0.5f); J(H, -0.35f);
                  r.SetRoot(Vector3.Up * b * 0.12f, rootRot); }
                break;
            case "laugh": { float sh = Mathf.Sin(t * 16f) * 0.05f; J(SX, 0.18f + sh); J(H, -0.45f + sh); J(LX, 0.45f); J(RX, 0.45f); J(EL, 1.9f); J(ER, 1.9f); J(LZ, -0.15f); J(RZ, 0.15f); } break;
            case "shrug": { float k = Mathf.Clamp(Bell(0f, 1.4f) * 1.5f, 0f, 1f); J(LX, 0.35f); J(RX, 0.35f); J(LZ, -0.55f * k); J(RZ, 0.55f * k); J(EL, 1.6f); J(ER, 1.6f); J(SZ, 0.08f * k); J(CX, -0.08f * k); J(HY, 0.15f * k); } break;
            case "point": J(RX, 1.55f); J(RZ, 0.05f); J(ER, 0.02f); J(SY, -0.15f); J(H, -0.05f); break;
            case "sit":   // on the ground, legs out in front, hands back on the stones
                J(TLX, 1.5f); J(TRX, 1.45f); J(KL, -0.25f); J(KR, -0.55f); J(TLZ, -0.08f); J(TRZ, 0.1f);
                J(LX, -0.45f); J(RX, -0.45f); J(LZ, -0.25f); J(RZ, 0.25f); J(EL, 0.1f); J(ER, 0.1f); J(SX, 0.25f); J(H, 0.1f);
                r.SetRoot(Vector3.Down * 0.78f * inn, rootRot);
                break;
            case "salute": J(RX, 0.95f); J(RZ, -0.55f); J(ER, 2.45f); J(SX, 0.06f); J(H, -0.06f); break;   // the Guard's salute: a fist to the chest
            // ---- reply and call gestures
            case "nod": J(H, 0.32f * Mathf.Max(0f, Mathf.Sin(t * 6f))); break;
            case "shake": J(HY, 0.4f * Mathf.Sin(t * 10f) * Mathf.Clamp(1.2f - t, 0f, 1f)); break;
            case "hang": J(H, 0.45f); J(SX, -0.12f); J(LZ, 0.05f); J(RZ, -0.05f); break;
            case "thumb": J(RX, 1.3f); J(RZ, 0.15f); J(ER, 1.5f); J(H, -0.05f); break;
            case "after_you": J(RX, 0.6f + Bell(0f, 1.2f) * 0.5f); J(RZ, 0.5f + Bell(0f, 1.2f) * 0.3f); J(ER, 0.3f); J(SX, -0.15f * Bell(0f, 1.2f)); J(H, 0.15f); break;
            case "beckon": J(RX, 1.5f); J(RZ, 0.25f); J(ER, 0.9f + Mathf.Max(0f, Mathf.Sin(t * 7f)) * 1.0f); J(H, -0.05f); break;
            case "palm": J(RX, 1.6f); J(RZ, 0.1f); J(ER, 0.35f); break;
            // ---- paired emotes: the ask, then the two together
            case "high_five_offer": J(RX, 2.65f); J(RZ, 0.2f); J(ER, 0.45f); J(H, -0.15f); break;
            case "high_five":
                {
                    float raise = t < 0.28f ? Mathf.Lerp(2.4f, 3.0f, t / 0.28f) : t < 0.42f ? Mathf.Lerp(3.0f, 2.45f, (t - 0.28f) / 0.14f) : Mathf.Lerp(2.45f, 0.4f, Mathf.Clamp((t - 0.6f) / 0.6f, 0f, 1f));
                    J(RX, raise); J(RZ, 0.15f); J(ER, t < 0.28f ? 0.9f : 0.2f); J(SX, t is > 0.28f and < 0.5f ? -0.12f : 0f); J(H, -0.15f);
                }
                break;
            case "arm_clasp_offer": J(RX, 1.35f); J(RZ, 0.05f); J(ER, 0.35f); break;
            case "arm_clasp": { float nod = Bell(0.4f, 1.1f) * 0.3f; J(RX, 1.4f); J(RZ, -0.12f); J(ER, 0.55f); J(SX, -0.08f); J(H, nod); J(LX, 0.15f); } break;
            case "embrace_offer": J(LX, 1.1f); J(RX, 1.1f); J(LZ, -0.6f); J(RZ, 0.6f); J(EL, 0.3f); J(ER, 0.3f); J(H, -0.1f); break;
            case "embrace":
                { float thump = t > 0.8f && t < 1.6f ? Mathf.Max(0f, Mathf.Sin((t - 0.8f) * 8f)) * 0.5f : 0f;
                  J(LX, 1.35f); J(RX, 1.35f); J(LZ, 0.35f); J(RZ, -0.35f); J(EL, 1.25f); J(ER, 1.25f + thump); J(SX, -0.12f); J(HY, 0.35f); }
                break;
            case "back_to_back_offer": J(RX, 1.2f); J(ER, 1.3f); J(LX, 0.9f); J(EL, 1.5f); J(H, -0.1f); break;
            case "back_to_back":
                { float look = Mathf.Sin(t * 1.6f) * 0.5f; J(RX, 1.25f); J(ER, 1.35f); J(RZ, 0.1f); J(LX, 0.95f); J(EL, 1.55f); J(HD, -0.1f); J(TLX, 0.25f); J(KL, -0.35f); J(KR, -0.25f); J(HY, look); }
                break;
            case "toast_offer": J(RX, 1.7f); J(RZ, 0.1f); J(ER, 1.1f); break;
            case "toast":
                {   // knock together, then drink
                    bool drink = t > 0.9f;
                    J(RX, drink ? 2.3f : 1.75f); J(RZ, drink ? -0.25f : 0.12f); J(ER, drink ? 2.5f : 1.0f); J(H, drink ? -0.45f * Bell(0.9f, 2.4f) : 0f);
                }
                break;
        }
        return true;
    }

    // ------------------------------------------------------------------ the wheel's picture
    public partial class WheelView : Control
    {
        public CoopInteract Host;
        public int SeatIndex;
        public Vector2 Centre { get; private set; }
        public float Radius { get; private set; }

        public override void _Ready() => SetAnchorsPreset(LayoutPreset.FullRect);

        /// <summary>Where the wheel sits this frame (also run headless, so tests can read it).</summary>
        public void Layout()
        {
            var o = Host; if (o == null) return;
            var s = o._s[SeatIndex]; if (s?.P == null || !IsInstanceValid(s.P)) return;
            var vp = GetViewportRect().Size;
            float scale = Mathf.Clamp(vp.Y / 1080f, 0.72f, 2f);
            Radius = CoopTuning.WheelRadiusPx * scale;
            float inner = Radius * 0.42f;
            // centred on this player's body on screen (their own view when split), kept on screen
            Vector2 c = vp * new Vector2(SeatIndex == 0 ? 0.3f : 0.7f, 0.5f);
            var cam = o.Rig == null ? null : SeatIndex == 0 || !o.Rig.Last.Split ? o.Rig.CamA : o.Rig.CamB;
            var head = s.P.GlobalPosition + Vector3.Up * 1.1f;
            if (cam != null && IsInstanceValid(cam) && !cam.IsPositionBehind(head)) c = cam.UnprojectPosition(head);
            var other = o._views[1 - SeatIndex];
            bool shared = o.Rig == null || !o.Rig.Last.Split;
            if (shared && other != null && other.Visible)   // both open on one screen: each to its own side
            {
                var mine = cam != null && !cam.IsPositionBehind(head) ? cam.UnprojectPosition(head) : c;
                var theirs = o._s[1 - SeatIndex]?.P is { } op && IsInstanceValid(op) && cam != null && !cam.IsPositionBehind(op.GlobalPosition + Vector3.Up * 1.1f) ? cam.UnprojectPosition(op.GlobalPosition + Vector3.Up * 1.1f) : c;
                bool left = mine.X < theirs.X || (Mathf.IsEqualApprox(mine.X, theirs.X) && SeatIndex == 0);
                c = new Vector2(vp.X * (left ? 0.27f : 0.73f), mine.Y);
            }
            else if (SeatIndex == 1 && other != null && other.Visible && other.Radius > 0f && c.DistanceTo(other.Centre) < Radius * 3f)
                c += new Vector2(c.X >= other.Centre.X ? 1f : -1f, 0f) * (Radius * 3f - c.DistanceTo(other.Centre));
            float m = Radius + 30f * scale, mx = Radius + 110f * scale;
            c = new Vector2(vp.X > 2f * mx ? Mathf.Clamp(c.X, mx, vp.X - mx) : c.X, vp.Y > 2f * m ? Mathf.Clamp(c.Y, m, vp.Y - m) : c.Y);
            Centre = c;
        }

        public override void _Process(double delta) { if (Visible) Layout(); }

        public override void _Draw()
        {
            var o = Host; if (o == null) return;
            var s = o._s[SeatIndex]; if (s?.P == null || !IsInstanceValid(s.P)) return;
            var vp = GetViewportRect().Size;
            float scale = Mathf.Clamp(vp.Y / 1080f, 0.72f, 2f);
            float inner = Radius * 0.42f;
            var c = Centre;
            var col = SeatIndex == 0 ? DynamicSplitCamera.ColA : DynamicSplitCamera.ColB;
            var ring = o.Ring(SeatIndex);
            int n = ring.Length; if (n == 0) return;
            float step = Mathf.Tau / n;
            var font = ThemeDB.FallbackFont;
            int fs = (int)(19 * scale);
            DrawCircle(c, Radius + 6f * scale, new Color(0.03f, 0.04f, 0.06f, 0.55f));
            for (int i = 0; i < n; i++)
            {
                float gapA = 0.025f;
                float a0 = -Mathf.Pi / 2f + (i - 0.5f) * step + gapA, a1 = a0 + step - gapA * 2f;
                bool hot = i == s.Hover, ok = o.Usable(SeatIndex, ring[i]) || ring[i].Kind == "page";
                var pts = new List<Vector2>();
                for (int k = 0; k <= 10; k++) { float a = Mathf.Lerp(a0, a1, k / 10f); pts.Add(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Radius); }
                for (int k = 10; k >= 0; k--) { float a = Mathf.Lerp(a0, a1, k / 10f); pts.Add(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * inner); }
                var fill = hot && ok ? col with { A = 0.88f } : ring[i].Kind == "page" ? new Color(0.2f, 0.22f, 0.28f, 0.85f) : new Color(0.12f, 0.13f, 0.17f, 0.82f);
                DrawColoredPolygon(pts.ToArray(), fill);
                float mid = -Mathf.Pi / 2f + i * step;
                // the label sits just outside its wedge, so long names never clip; the wedge itself carries a short dot
                var dirv = new Vector2(Mathf.Cos(mid), Mathf.Sin(mid));
                var lp = c + dirv * (Radius + 10f * scale);
                string label = ring[i].Label + (ring[i].Kind == "page" ? " >" : "");
                var tc = !ok ? new Color(0.55f, 0.55f, 0.55f) : hot ? col : new Color(0.93f, 0.92f, 0.88f);
                float lw = 150f * scale;
                var align = dirv.X > 0.3f ? HorizontalAlignment.Left : dirv.X < -0.3f ? HorizontalAlignment.Right : HorizontalAlignment.Center;
                float x0 = align == HorizontalAlignment.Left ? lp.X : align == HorizontalAlignment.Right ? lp.X - lw : lp.X - lw / 2f;
                float y0 = lp.Y + fs * 0.35f + dirv.Y * fs * 0.45f;
                DrawString(font, new Vector2(x0, y0) + Vector2.One * 1.5f, label, align, lw, fs, new Color(0, 0, 0, 0.8f));
                DrawString(font, new Vector2(x0, y0), label, align, lw, fs, tc);
                DrawCircle(c + dirv * (inner + Radius) * 0.5f, 3.5f * scale, hot && ok ? new Color(0.05f, 0.05f, 0.07f) : ok ? new Color(0.93f, 0.92f, 0.88f, 0.8f) : new Color(0.5f, 0.5f, 0.5f, 0.6f));
            }
            DrawCircle(c, inner - 4f * scale, new Color(0.03f, 0.04f, 0.06f, 0.88f));
            var hov = o.Hovered(SeatIndex);
            string centre = hov != null ? hov.Label : U("hint", "Let go to pick");
            DrawString(font, c + new Vector2(-inner, -fs * 0.25f), $"{(SeatIndex == 0 ? "P1" : "P2")} {PageName(s.Page)}", HorizontalAlignment.Center, inner * 2f, (int)(fs * 0.8f), col);
            DrawString(font, c + new Vector2(-inner, fs * 0.85f), centre, HorizontalAlignment.Center, inner * 2f, (int)(fs * 0.72f), new Color(0.93f, 0.92f, 0.88f));
        }
    }
}
