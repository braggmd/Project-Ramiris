using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Levels;

/// <summary>12/30 [DRAFT - Claude]: the extra rules a building may have, each written in its data (break_ins.json) and each
/// one the player can turn round on the people inside:
///   Bell    a guard who has seen the player leaves the fight and runs for it. Reached, it brings a squad to the front. A
///           blow stops the runner. Its rope can be cut quietly by hand. Struck by the player's own blade while nobody has
///           seen them, it sends everyone inside to look at the bell and the squad to an empty street. It works once.
///   Coats   a grey coat, off a peg or off somebody who went down, makes an upright, unhurried stranger one of them. A foe who
///           "knows" the crew's faces still sees through it from close by. It is spoilt once anybody hunts the player.
///   Pen     a chained Hulk. Its door opens like any barrier. A loose Hulk charges whoever is nearest, raider or player
///           (never the Cult: its corruption keeps its beasts off its own). In a Cult house the bell opens the door instead.
///   Leave   taking the thing is half of it: the player has to get clear. "wakes": lifting it rings the bell, if it still can.
/// Strength a building borrows from another ("unless" a flag) is gone once that other one has been robbed.</summary>
public partial class BreakIn
{
    public sealed class BellDef { public Vector3 At; public readonly List<Vector3> Ropes = new(), From = new(); public string[] Answer = Array.Empty<string>(); public string Unless = ""; }
    public sealed class PenDef { public string Door = "", Def = "", Unless = ""; public Vector3 At; public Vector2 Half; }

    static void LoadRules(JsonElement p, Data d)
    {
        string S(JsonElement e, string k) => e.TryGetProperty(k, out var v) ? v.GetString() ?? "" : "";
        bool B(string k) => p.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.True;
        d.Job = B("job"); d.Raiders = B("raiders"); d.Leave = B("leave"); d.Wakes = B("wakes");
        d.Pay = p.TryGetProperty("pay", out var pay) ? pay.GetInt32() : 0;
        if (p.TryGetProperty("coats", out var coats)) foreach (var c in coats.EnumerateArray()) d.Coats.Add(V3(c));
        if (p.TryGetProperty("bell", out var b))
        {
            d.Bell = new BellDef { At = V3(b.GetProperty("at")), Unless = S(b, "unless"), Answer = !b.TryGetProperty("answer", out var ans) ? Array.Empty<string>() : ans.EnumerateArray().Select(a => a.GetString()).ToArray() };
            foreach (var r in b.GetProperty("ropes").EnumerateArray()) d.Bell.Ropes.Add(V3(r));
            foreach (var r in b.GetProperty("from").EnumerateArray()) d.Bell.From.Add(V3(r));
        }
        if (p.TryGetProperty("pen", out var n))
        {
            var half = n.GetProperty("half");
            d.Pen = new PenDef { Door = S(n, "door"), Def = S(n, "def"), Unless = S(n, "unless"), At = V3(n.GetProperty("at")), Half = new Vector2(half[0].GetSingle(), half[1].GetSingle()) };
        }
    }
    static bool Gone(string unless) => unless.Length > 0 && StoryFlags.Has(unless);

    // ------------------------------------------------------------------ how it looks
    readonly List<Node3D> _ropes = new(), _coats = new();
    void RaiseRules()
    {
        MeshInstance3D Box(Node parent, string mat, Vector3 at, Vector3 size) { var m = new MeshInstance3D { Mesh = new BoxMesh { Size = size, Material = MatOf(mat) }, Position = at }; parent.AddChild(m); return m; }
        if (D.Bell is { } bell)
        {
            var top = bell.Ropes[^1]; float ceil = Mathf.Max(D.Height, 3f);
            var turret = new Node3D { Name = "BellTurret" }; AddChild(turret);
            foreach (float s in new[] { -0.7f, 0.7f }) Box(turret, "frame", new Vector3(top.X + s, ceil + 1.3f, top.Z), new Vector3(0.18f, 2.2f, 0.18f));
            Box(turret, "frame", new Vector3(top.X, ceil + 2.4f, top.Z), new Vector3(1.8f, 0.2f, 0.4f));
            turret.AddChild(new MeshInstance3D { Name = "Bell", Mesh = new CylinderMesh { TopRadius = 0.16f, BottomRadius = 0.42f, Height = 0.7f, Material = MatOf("grate") }, Position = new Vector3(top.X, ceil + 1.9f, top.Z) });
            var rope = new Node3D { Name = "Rope" }; AddChild(rope); _ropes.Add(rope);
            Box(rope, "cloth", new Vector3(top.X, (ceil + 1.6f) * 0.5f + 0.4f, top.Z), new Vector3(0.07f, ceil + 0.8f, 0.07f));
        }
        for (int i = 0; i < D.Coats.Count; i++)
        {
            var peg = new Node3D { Name = "Coat" + i, Position = D.Coats[i] }; AddChild(peg); _coats.Add(peg);
            Box(peg, "frame", new Vector3(0f, 1f, 0f), new Vector3(0.1f, 2f, 0.1f));
            Box(peg, "cloth", new Vector3(0f, 1.3f, 0f), new Vector3(0.7f, 1.2f, 0.22f));
        }
        if (D.Pen is { } pen && pen.Half.X > 0f)
        {   // bars on three sides and beside the door; the door is a barrier of its own
            float hx = pen.Half.X, hz = pen.Half.Y, door = D.Barriers.First(b => b.Id == pen.Door).Size.X * 0.5f;
            const float High = 2.9f;
            var body = new StaticBody3D { Name = "BreakIn_cage", Position = pen.At }; AddChild(body);
            var bars = new List<Transform3D>();
            void Side(Vector3 a, Vector3 b)
            {
                var mid = (a + b) * 0.5f; var span = b - a; bool alongX = Mathf.Abs(span.X) > Mathf.Abs(span.Z); float len = span.Length();
                body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = alongX ? new Vector3(len, High, 0.16f) : new Vector3(0.16f, High, len) }, Position = mid + Vector3.Up * High * 0.5f });
                int n = Mathf.Max(1, Mathf.RoundToInt(len / 0.45f));
                for (int i = 0; i <= n; i++) bars.Add(new Transform3D(Basis.FromScale(new Vector3(0.12f, High, 0.12f)), a.Lerp(b, i / (float)n) + Vector3.Up * High * 0.5f));
                bars.Add(new Transform3D(Basis.FromScale(alongX ? new Vector3(len, 0.16f, 0.16f) : new Vector3(0.16f, 0.16f, len)), mid + Vector3.Up * High));
            }
            Side(new Vector3(-hx, 0f, hz), new Vector3(hx, 0f, hz)); Side(new Vector3(-hx, 0f, -hz), new Vector3(-hx, 0f, hz)); Side(new Vector3(hx, 0f, -hz), new Vector3(hx, 0f, hz));
            Side(new Vector3(-hx, 0f, -hz), new Vector3(-door, 0f, -hz)); Side(new Vector3(door, 0f, -hz), new Vector3(hx, 0f, -hz));
            var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = new BoxMesh { Material = MatOf("grate") }, InstanceCount = bars.Count };
            for (int i = 0; i < bars.Count; i++) mm.SetInstanceTransform(i, bars[i]);
            body.AddChild(new MultiMeshInstance3D { Name = "Bars", Multimesh = mm });
        }
    }

    // ------------------------------------------------------------------ the state of a visit
    /// <summary>Lines for the player (the campaign shows them).</summary>
    public Action<string> Tell;
    public bool RopeCut { get; private set; }
    /// <summary>Who rang the bell: "guard", "player", "wakes", or "" while it is silent.</summary>
    public string RungBy { get; private set; } = "";
    public EnemyAI Runner { get; private set; }
    public int RunnersStopped { get; private set; }
    public bool Coated { get; private set; }
    public EnemyAI Beast { get; private set; }
    public bool BeastLoose { get; private set; }
    public readonly List<EnemyAI> Squad = new();
    /// <summary>What the player came for is theirs, and they are clear of the place if it asks for that.</summary>
    public bool Finished => Reached && (!D.Leave || P != null && Clear);
    bool Clear { get { var l = ToLocal(P.GlobalPosition); return Mathf.Abs(l.X) > D.Half.X + Constants.JobClearOut || Mathf.Abs(l.Z) > D.Half.Y + Constants.JobClearOut; } }
    bool BellWorks => D.Bell != null && !RopeCut && RungBy.Length == 0;
    float _ropeHeld, _huntedFor, _runT, _runWait, _answerT = -1f; bool _answerKnows, _woke;
    readonly List<Vector3> _fallen = new();

    void BeginRules()
    {
        RopeCut = Coated = BeastLoose = _woke = false; RungBy = ""; Runner = null; RunnersStopped = 0; _ropeHeld = _huntedFor = _runT = _runWait = 0f; _answerT = -1f;
        Squad.Clear(); _fallen.Clear();
        foreach (var r in _ropes) r.Visible = true;
        foreach (var c in _coats) c.Visible = true;
        if (D.Pen is { } pen && !Gone(pen.Unless))
        {
            Beast = SpawnFoe != null ? SpawnFoe(pen.Def, W(pen.At), new[] { W(pen.At) }) : EnemyAI.Spawn(GetParent(), pen.Def, W(pen.At), 0f, new[] { W(pen.At) }, "breakin");
            Beast.Blind = true; Beast.Freeze_(true);
        }
    }
    void EndRules(bool all)
    {
        if (Beast != null && (all || !BeastLoose || !Hunts(Beast)) && IsInstanceValid(Beast)) Beast.QueueFree();
        Beast = null; Runner = null; Squad.Clear(); Coated = false; _answerT = -1f;
    }
    /// <summary>A foe of this visit has gone down: its coat lies there.</summary>
    void Fell(EnemyAI e) { if (D.Coats.Count > 0 && Live && IsInstanceValid(e) && e.Def.Id == "cultist") _fallen.Add(ToLocal(e.GlobalPosition)); }

    /// <summary>One slice of the extra rules. Returns the prompt they want shown, or "".</summary>
    string RulesTick(float d, Vector3 l, bool use)
    {
        if (_beastOutT > 0f && ((_beastOutT -= d) <= 0f || !IsInstanceValid(Beast) || (ToLocal(Beast.GlobalPosition) - _beastOut with { Y = 0f }).Slide(Vector3.Up).Length() < 0.9f)) { _beastOutT = 0f; if (IsInstanceValid(Beast)) Beast.DropErrand(); }
        string prompt = "";
        bool hunted = Foes.Any(Hunts);
        _huntedFor = hunted ? _huntedFor + d : 0f;

        if (D.Bell is { } bell)
        {
            if (BellWorks) prompt = BellTick(bell, d, l, use);
            if (_answerT > 0f && (_answerT -= d) <= 0f) Answer(bell);
        }

        // ---- the coat
        if (D.Coats.Count > 0)
        {
            if (Coated && hunted) { Coated = false; Tell?.Invoke(StoryDraft.CoatSpoilt); }
            if (Coated && !P.Movement.IsCrouching && !Blade && !P.Sprinting)
                foreach (var e in Foes) if (IsInstanceValid(e) && !Hunts(e) && !(e.HasMeta("knows") && e.GlobalPosition.DistanceTo(P.GlobalPosition) < Constants.CoatKnownReach)) e.Sense.Awareness = 0f;
            if (!Coated && !hunted && !Reached)
            {
                int peg = Enumerable.Range(0, D.Coats.Count).FirstOrDefault(i => _coats[i].Visible && (l - D.Coats[i]).Length() < Constants.CoatReach, -1);
                int body = peg >= 0 ? -1 : _fallen.FindIndex(f => (l - f).Length() < Constants.CoatReach);
                if (peg >= 0 || body >= 0)
                {
                    prompt = $"{Remiris.UI.Keys.Bracket(InputActions.Use)} {StoryDraft.CoatTake}";
                    if (use) { Coated = true; if (peg >= 0) _coats[peg].Visible = false; else _fallen.RemoveAt(body); Tell?.Invoke(StoryDraft.CoatOn); }
                }
            }
        }

        if (D.Pen is { } pen && !BeastLoose && Barriers.FirstOrDefault(b => b.Def.Id == pen.Door) is { Open: true } door) LooseBeast(door.How);

        if (Reached && D.Wakes && !_woke)
        {
            _woke = true;
            if (BellWorks) { Ring("wakes"); Tell?.Invoke(StoryDraft.HouseWakes); }
            else Tell?.Invoke(StoryDraft.HouseSleeps);
        }
        return prompt;
    }

    string BellTick(BellDef bell, float d, Vector3 l, bool use)
    {
        // ---- the player at the rope: quiet by hand, loud by blade
        if (bell.Ropes.Any(r => (l - r).Length() < Constants.BellReach))
        {
            if (Blade) { Ring("player"); return ""; }
            _ropeHeld = use ? _ropeHeld + d : 0f;
            if (_ropeHeld >= Constants.BellCutHold)
            {
                RopeCut = true; foreach (var r in _ropes) r.Visible = false;
                Runner?.DropErrand(); Runner = null;
                Tell?.Invoke(StoryDraft.BellCut);
                return "";
            }
            if (Runner == null) return $"{Remiris.UI.Keys.Bracket(InputActions.Use)} {StoryDraft.BellRope}";
        }
        else _ropeHeld = 0f;
        // ---- a guard makes for it
        _runWait -= d;
        if (Runner != null)
        {
            _runT += d;
            if (!IsInstanceValid(Runner) || Runner.Health.IsDead || Runner.Errand == null) { Runner = null; RunnersStopped++; _runWait = Constants.BellRunAgain; Tell?.Invoke(StoryDraft.BellStopped); }
            else if (ToLocal(Runner.GlobalPosition).DistanceTo(bell.At) < Constants.BellRingReach) { Runner.DropErrand(); Runner = null; Ring("guard"); }
            else if (_runT > Constants.BellRunGiveUp) { Runner.DropErrand(); Runner = null; _runWait = Constants.BellRunAgain; }
        }
        else if (_huntedFor > Constants.BellRunDelay && _runWait <= 0f
            && Foes.Where(e => Hunts(e) && !e.HasMeta("lead") && !e.Attacking && !Squad.Contains(e)).OrderBy(e => ToLocal(e.GlobalPosition).DistanceTo(bell.At)).FirstOrDefault() is { } near)
        {
            Runner = near; _runT = 0f; near.RunTo(W(bell.At));
            Tell?.Invoke(StoryDraft.BellRunner);
        }
        return "";
    }

    void Ring(string by)
    {
        RungBy = by; Runner?.DropErrand(); Runner = null;
        var at = W(D.Bell.Ropes[^1]);
        Remiris.Audio.AudioHooks.Play("conduit_ring", at);
        if (D.Squad.Length > 0 && !SquadHere && (WatchHolds || SquadStrength(D.Squad, D.District) == 0)) { }   // nobody can come: CallSquad says why
        else if (Seen || by == "wakes") Tell?.Invoke(by == "wakes" ? "" : StoryDraft.BellRung);
        else Tell?.Invoke(StoryDraft.BellFooled);
        _answerKnows = Seen;
        if (!Seen) foreach (var e in Foes) if (IsInstanceValid(e) && !Hunts(e)) e.LookFor(W(by == "wakes" ? D.Goal : D.Bell.At));
        if (D.Squad.Length > 0 ? CallSquad() : D.Bell.Answer.Length > 0 && !Gone(D.Bell.Unless)) _answerT = Constants.BellAnswerSeconds;
        if (!D.Raiders && D.Pen is { } pen && !Gone(pen.Unless) && Barriers.FirstOrDefault(b => b.Def.Id == pen.Door) is { Open: false } door) OpenBarrier(door, "bell");
    }

    void Answer(BellDef bell)
    {
        _answerT = -1f;
        if (D.Squad.Length > 0) { SquadArrives(bell); return; }
        for (int i = 0; i < bell.Answer.Length; i++)
        {
            var e = Man(new Foe { Def = bell.Answer[i], Name = "Bell squad", Loop = new List<Vector3> { AnswerFrom(bell, i) } });
            Squad.Add(e);
            Send(e, i, bell.Answer.Length);
        }
    }
    static Vector3 AnswerFrom(BellDef bell, int i) => bell.From[i % bell.From.Count] + new Vector3(0f, 0f, -1.6f * (i / bell.From.Count));
    /// <summary>One who answers a bell: after the player if they were seen, else to look about in front of the door.</summary>
    void Send(EnemyAI e, int i, int of)
    {
        if (_answerKnows && P != null) e.AlertTo(P.GlobalPosition); else e.LookFor(W(D.Front + new Vector3((i - (of - 1) * 0.5f) * 2f, 0f, 2f)));
    }

    Vector3 _beastOut; float _beastOutT;
    void LooseBeast(string how)
    {
        BeastLoose = true;
        if (!IsInstanceValid(Beast) || Beast.Health.IsDead) return;
        Beast.Freeze_(false); Beast.Blind = false; Beast.Target = P;
        Beast.SnapLeash();   // it charges the nearest body, friend or foe (its own rule since 12/04)
        Foes.Add(Beast);
        if (D.Pen is { } pen && pen.Half.Y > 0f) { _beastOut = pen.At + new Vector3(0f, 0f, -pen.Half.Y - 1.8f); Beast.RunTo(W(_beastOut)); _beastOutT = 4f; }   // out by the open door first, then at whoever is nearest
        foreach (var e in Foes) if (IsInstanceValid(e) && e != Beast && !Hunts(e)) e.LookFor(Beast.GlobalPosition);
        Tell?.Invoke(how == "bell" ? StoryDraft.BeastSent : StoryDraft.BeastLoose);
    }
}
