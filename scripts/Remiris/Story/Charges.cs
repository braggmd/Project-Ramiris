using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.AI;
using Remiris.Art;
using Remiris.Characters;
using Remiris.Core;
using Remiris.Player;
using Remiris.Shared;

namespace Remiris.Story;

/// <summary>12/30 [DRAFT - Claude, PROTOTYPE numbers]: the people and things a fight is about keeping whole. About thirty
/// encounter files and road events named one under "protect" and nothing stood there: "Keep the raiders off Saiya's cart" was a
/// fight round an empty spot. data/encounters/_charges.json says what each word looks like and what is said about it.
///   Threat  once the foes know the player is there, one of them at a time leaves the fight and goes for it.
///   Answer  any blow on that foe ends its errand. After a few blows of its own it turns back to the player.
///   Lost    a "protect" fight is lost with the last of them. In any other fight the fight goes on and they are gone.
///   After   ws.encounter.&lt;id&gt;.kept = 0 to 100, encounter.&lt;id&gt;.kept_whole / .kept_lost for talks to read, thanks in marks or
///           in a companion's trust when it came through well.
/// Wardens and captains never do it: they came for the player. People turn to stone, as everybody does (Oriid 12/06).</summary>
public partial class Charges : Node3D
{
    public const string File = "res://data/encounters/_charges.json";
    public sealed record Row(string Id, string Look, int N, float Small, string Name, string Alarm, string Gone, string Whole, int Marks, string Trust, string Unless)
    {
        public bool Living => Look.StartsWith("folk:") || Look.StartsWith("child:") || Look.StartsWith("who:");
    }
    static Dictionary<string, Row> _rows;
    public static IReadOnlyDictionary<string, Row> Rows { get { if (_rows == null) Load(new List<string>()); return _rows; } }

    public static void Load(List<string> errors)
    {
        _rows = new();
        if (!FileAccess.FileExists(File)) { errors.Add("charges: missing " + File); return; }
        using var doc = JsonDocument.Parse(FileAccess.GetFileAsString(File), new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        foreach (var k in doc.RootElement.EnumerateObject())
        {
            var v = k.Value;
            string S(string n) => v.TryGetProperty(n, out var x) && x.ValueKind == JsonValueKind.String ? x.GetString() : "";
            float F(string n, float or) => v.TryGetProperty(n, out var x) && x.ValueKind == JsonValueKind.Number ? x.GetSingle() : or;
            var r = _rows[k.Name] = new Row(k.Name, S("look"), (int)F("n", 1f), F("small", 1f), S("name"), S("alarm"), S("gone"), S("whole"), (int)F("marks", 0f), S("trust"), S("unless"));
            if (r.Look.Length == 0 || r.Name.Length == 0 || r.Alarm.Length == 0 || r.Gone.Length == 0) errors.Add($"charges: {r.Id} needs look, name, alarm and gone");
            if (r.N is < 1 or > 4) errors.Add($"charges: {r.Id} n {r.N} is out of 1 to 4");
            if (r.Unless.Length > 0 && QuestCheck.Problem(r.Unless) is string why) errors.Add($"charges: {r.Id} unless: {why}");
            foreach (var line in new[] { r.Name, r.Alarm, r.Gone, r.Whole }) StoryLint.Line(errors, "charge " + r.Id, line);
        }
    }

    /// <summary>The word this fight keeps now: its live variant's, else its own.</summary>
    public static string WordOf(Encounters.Def d) => d == null ? "" : Encounters.VariantNow(d) is { Protect.Length: > 0 } v ? v.Protect : d.Protect;

    public sealed class One { public Node3D Body; public Node3D Look; public float Health = Constants.ChargeHealth, Shake, Reach = 0.6f; public bool Borrowed, Gone; public Vector3 Home; }
    public Row Of { get; private set; }
    public readonly List<One> All = new();
    public IEnumerable<One> Standing => All.Where(o => !o.Gone && IsInstanceValid(o.Body));
    public bool Lost => All.Count > 0 && !Standing.Any();
    /// <summary>0 to 100: what is left of them together.</summary>
    public int Kept => All.Count == 0 ? 0 : Mathf.RoundToInt(All.Sum(o => o.Gone ? 0f : o.Health) / All.Count);
    public EnemyAI Raider { get; private set; }
    public int Raids { get; private set; }
    public int DrivenOff { get; private set; }
    public int Blows { get; private set; }
    public bool Settled { get; private set; }
    /// <summary>What the player is told (the campaign hooks its own line; the open world posts it).</summary>
    public Action<string> Tell;
    public string HudLine => $"{Of.Name}: {Kept}%";

    PlayerController _p; Func<IEnumerable<EnemyAI>> _foes; Func<bool> _hot; string _enc = ""; bool _road, _alarmed, _toldGone;
    One _aim; float _next = Constants.ChargeFirst, _errand, _blow, _stay = -1f, _time; int _blows, _most; Label3D _bar;
    static float Flat(Vector3 v) => new Vector2(v.X, v.Z).Length();

    /// <summary>Null when the fight keeps nobody, or its shelves do that job already (ShelfWatch).</summary>
    public static Charges Attach(EncounterStage st, PlayerController p)
    {
        string word = WordOf(st?.Def);
        if (word.Length == 0 || st.Shelves != null || p == null) return null;
        bool road = Remiris.Systems.RoadEvents.EventOf(st.Id) != null;
        return Raise(st, st.Id, word, st.Centre, p, () => st.Spawned, () => st.Hot, st.Watching, road);
    }

    public static Charges Raise(Node parent, string enc, string word, Vector3 centre, PlayerController p, Func<IEnumerable<EnemyAI>> foes, Func<bool> hot, bool camp = false, bool road = false)
    {
        if (!Rows.TryGetValue(word, out var row)) { GD.PushWarning($"[charges] {enc}: nothing is written for \"{word}\""); return null; }
        if (row.Unless.Length > 0 && QuestCheck.Holds(row.Unless)) return null;
        var c = new Charges { Name = "Charges", Of = row, _p = p, _foes = foes, _hot = hot, _enc = enc, _road = road, TopLevel = true };
        parent.AddChild(c);
        c.GlobalTransform = Transform3D.Identity;
        var spot = road ? centre : c.Spot(centre, camp ? Constants.ChargeCampOut : Constants.ChargeOut);
        for (int i = 0; i < row.N; i++) c.Make(i, spot);
        c.Tell = line => { if (IsInstanceValid(p)) p.Post(line); };
        return c;
    }

    /// <summary>Open floor near the middle, in front of the player when there is room, never under a wall.</summary>
    Vector3 Spot(Vector3 centre, float r)
    {
        var fwd = (-_p.GlobalBasis.Z) with { Y = 0f }; fwd = fwd.LengthSquared() > 0.01f ? fwd.Normalized() : Vector3.Forward;
        var space = _p.GetWorld3D()?.DirectSpaceState;
        if (space == null) return centre + fwd * r;
        foreach (float a in new[] { 0f, 0.6f, -0.6f, 1.2f, -1.2f, 1.9f, -1.9f, Mathf.Pi })
        {
            var at = centre + fwd.Rotated(Vector3.Up, a) * r;
            var see = PhysicsRayQueryParameters3D.Create(centre + Vector3.Up * 1.1f, at + (at - centre).Normalized() * 1.4f + Vector3.Up * 1.1f);
            var down = PhysicsRayQueryParameters3D.Create(at + Vector3.Up * 1.6f, at + Vector3.Down * 2.5f);
            var not = new Godot.Collections.Array<Rid> { _p.GetRid() }; see.Exclude = not; down.Exclude = not;
            if (space.IntersectRay(see).Count > 0) continue;
            var hit = space.IntersectRay(down);
            if (hit.Count > 0) return ((Vector3)hit["position"]) with { X = at.X, Z = at.Z };
        }
        return centre;
    }

    void Make(int i, Vector3 spot)
    {
        var o = new One(); All.Add(o);
        string kind = Of.Look.Split(':')[0], what = Of.Look.Contains(':') ? Of.Look[(Of.Look.IndexOf(':') + 1)..] : "";
        if (kind == "who" && Companion.Instance is { } c && IsInstanceValid(c) && c.Who == what && c.IsInsideTree())
        {   // walking with the player already: it is them the foes go for, wherever they stand
            o.Body = c; o.Borrowed = true; o.Home = c.GlobalPosition; return;
        }
        bool thing = kind is "cart" or "cart2" or "desk" or "nest" or "scene";
        float side = Of.N == 1 ? 0f : (i - (Of.N - 1) * 0.5f);
        var right = (spot - _p.GlobalPosition) with { Y = 0f }; right = right.LengthSquared() > 0.01f ? right.Normalized().Cross(Vector3.Up) : Vector3.Right;
        float gap = kind == "animal" ? 2.6f : 1.0f;
        o.Home = spot + right * side * gap + (i % 2 == 1 ? right.Cross(Vector3.Up) * 0.5f : Vector3.Zero);
        var box = kind switch { "cart" => new Vector3(1.6f, 1.4f, 2.3f), "cart2" => new(1.7f, 1.6f, 4.8f), "desk" => new(2.6f, 1.9f, 0.9f), "nest" => new(1.3f, 0.35f, 1.3f), "scene" => new(2.4f, 1f, 2.4f), "animal" => new Vector3(1.1f, 1.4f, 1.9f) * Of.Small, _ => new(0.5f, 1.5f, 0.5f) };
        o.Reach = Mathf.Max(box.X, box.Z) * 0.5f + 0.35f;
        var body = new AnimatableBody3D { Name = $"Charge{i}", SyncToPhysics = false }; AddChild(body);
        if (kind != "scene") body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = box }, Position = Vector3.Up * box.Y * 0.5f });
        body.GlobalPosition = o.Home;
        var away = (o.Home - _p.GlobalPosition) with { Y = 0f };
        if (away.LengthSquared() > 0.01f) body.Rotation = new(0f, Mathf.Atan2(away.X, away.Z) + (thing ? Mathf.Pi * 0.5f : 0f), 0f);   // people face the player; a cart stands side on
        o.Body = body;
        int seed = Of.Id.Length * 31 + i * 977 + 5;
        o.Look = new Node3D { Name = "Look" }; body.AddChild(o.Look);
        switch (kind)
        {
            case "folk" or "child":
                if (LivingBodies.Folk(what, "outskirts", seed) is { } folk) { o.Look.AddChild(folk); LivingBodies.Play(folk, i % 3 == 2 ? "cry" : "cower"); if (kind == "child") o.Look.Scale = Vector3.One * 0.68f; }
                break;
            case "who": HumanRig.MakeNpc(o.Look, HumanRig.CastHeight(what, 1.7f), HumanRig.CastLook(what) ?? new HumanRig.Look()); o.Look.Rotation = new(0f, Mathf.Pi, 0f); break;
            case "animal":
                if (LivingBodies.Animal(what) is { } beast) { o.Look.AddChild(beast); o.Look.Scale = Vector3.One * Of.Small; LivingBodies.Play(beast, i % 2 == 0 ? "hunker" : "idle"); }
                break;
            case "scene": break;   // the road event has set its own piece down
            default: Build(o.Look, kind, seed); break;
        }
    }

    internal static void Build(Node3D at, string kind, int seed)
    {
        var m = new Mason(seed); Color wood = new("#A87C52"), dark = new("#7C5A3A"), cloth = new("#C4B08A");
        void Cart(float z, string load)
        {
            m.Box(new(1.4f, 0.14f, 2.1f), new(0f, 0.62f, z), wood);
            foreach (float s in new[] { -1f, 1f })
            {
                m.Box(new(0.08f, 0.42f, 2.1f), new(s * 0.68f, 0.86f, z), wood, low: 0.8f);
                m.Box(new(0.08f, 0.08f, 1.2f), new(s * 0.4f, 0.8f, z - 1.6f), dark);
                foreach (float w in new[] { -0.55f, 0.6f })
                    for (int k = 0; k < 8; k++)
                    {   // a wheel: eight felloes and its spokes
                        float a = k * Mathf.Tau / 8f; var r = new Vector3(0f, Mathf.Sin(a), Mathf.Cos(a));
                        m.Box(new(0.09f, 0.09f, 0.37f), new Vector3(s * 0.82f, 0.46f, z + w) + r * 0.42f, dark, rot: new(-a + Mathf.Pi * 0.5f, 0f, 0f));
                        if (k % 2 == 0) m.Box(new(0.05f, 0.05f, 0.42f), new Vector3(s * 0.82f, 0.46f, z + w) + r * 0.2f, wood, rot: new(-a, 0f, 0f));
                    }
            }
            var c = new Color(load);
            m.Box(new(0.75f, 0.5f, 0.7f), new(-0.22f, 0.95f, z - 0.45f), c, rot: new(0f, 0.12f, 0f));
            m.Box(new(0.6f, 0.38f, 0.6f), new(0.28f, 0.9f, z + 0.25f), wood.Lightened(0.15f), rot: new(0f, -0.2f, 0f));
            m.Ball(new(0.32f, 0.26f, 0.3f), new(-0.25f, 0.95f, z + 0.55f), cloth, rough: 0.08f);
            m.Ball(new(0.26f, 0.2f, 0.26f), new(0.2f, 1.22f, z + 0.3f), cloth.Darkened(0.15f), rough: 0.08f);
        }
        switch (kind)
        {
            case "cart": Cart(0f, "#8C6E96"); break;
            case "cart2": Cart(-1.3f, "#B07A50"); Cart(1.7f, "#74886A"); break;
            case "desk":
                m.Box(new(2.4f, 0.1f, 0.8f), new(0f, 0.8f, 0f), wood);
                foreach (float s in new[] { -1f, 1f }) m.Box(new(0.1f, 0.8f, 0.7f), new(s * 1.1f, 0.4f, 0f), dark);
                m.Box(new(2.4f, 0.9f, 0.12f), new(0f, 1.3f, 0.34f), dark);
                string[] spines = { "#7A2E2A", "#2E4A5E", "#5A4A2C", "#3E5A44", "#6A5470" };
                for (float x = -1.1f; x < 1.1f; x += 0.13f) { float h = m.R(0.26f, 0.38f); m.Box(new(0.11f, h, 0.2f), new(x, 0.86f + h * 0.5f, 0.2f), new Color(spines[(int)(m.Rng.Randi() % 5u)])); }
                m.Box(new(0.5f, 0.05f, 0.36f), new(-0.3f, 0.88f, -0.15f), new Color("#D8CDB4"), rot: new(0f, 0.2f, 0f));
                m.Lamp(new(0.1f, 0.18f, 0.1f), new(0.8f, 0.95f, -0.15f), new Color("#FFD08A"));
                break;
            case "nest":
                for (int k = 0; k < 26; k++) { float a = k * 0.83f, r = m.R(0.42f, 0.6f); m.Box(new(0.05f, 0.05f, m.R(0.5f, 0.8f)), new(Mathf.Sin(a) * r, m.R(0.06f, 0.3f), Mathf.Cos(a) * r), k % 3 == 0 ? dark : wood, rot: new(m.R(-0.25f, 0.25f), a + Mathf.Pi * 0.5f, 0f)); }
                foreach (var e in new Vector3[] { new(-0.14f, 0.2f, 0f), new(0.14f, 0.2f, 0.08f), new(0.02f, 0.2f, -0.17f) }) m.Ball(new(0.12f, 0.16f, 0.12f), e, new Color("#D6E0DA"));
                break;
        }
        m.Build(at, 90f);
    }

    public override void _PhysicsProcess(double delta)
    {
        float d = (float)delta; _time += d;
        if (_stay >= 0f) { if ((_stay -= d) <= 0f) QueueFree(); return; }
        if (Settled || _p == null || !IsInstanceValid(_p)) return;
        foreach (var o in All)
            if (o.Look != null && !o.Gone) { o.Shake = Mathf.Max(0f, o.Shake - d); o.Look.Position = o.Shake > 0f ? new(Mathf.Sin(_time * 48f) * 0.05f * o.Shake / 0.3f, 0f, 0f) : Vector3.Zero; }
        Bar();
        if (_hot() && !_p.Health.IsDead) RaidTick(d);
    }

    // ------------------------------------------------------------------ the one who goes for it
    bool Able(EnemyAI e) => e != null && IsInstanceValid(e) && !e.Health.IsDead && !e.Dormant && !e.BrokeOff && !e.IsHandler && !e.HasMeta("boss") && !e.HasMeta(EncounterStage.OwnMeta)
        && e.Kind != EnemyAI.ThrallKind.Warden && e.Tag != "captain" && !e.PostureBroken && e.State is not (AiState.Windup or AiState.Strike or AiState.Stunned or AiState.Staggered or AiState.Dead);

    void RaidTick(float d)
    {
        if (Raider != null)
        {
            bool hurt = IsInstanceValid(Raider) && !Raider.Health.IsDead && Raider.Errand == null;
            if (!IsInstanceValid(Raider) || Raider.Health.IsDead || hurt || Raider.State is AiState.Stunned or AiState.Staggered) { DrivenOff++; TurnBack(); return; }
            if (_aim.Gone || !IsInstanceValid(_aim.Body) || (_errand += d) > Constants.ChargeGiveUp) { TurnBack(); return; }
            var goal = _aim.Body.GlobalPosition; var to = (goal - Raider.GlobalPosition) with { Y = 0f };
            float stand = _aim.Reach + Raider.Def.Radius + 0.25f;
            Raider.RunTo(goal - (to.LengthSquared() > 0.001f ? to.Normalized() : Vector3.Forward) * stand, to);
            if (to.Length() > stand + 0.9f) { _blow = Constants.ChargeWindup; return; }
            if ((_blow -= d) > 0f) return;
            Land();
            if (++_blows >= Constants.ChargeBlows) TurnBack();
            return;
        }
        if ((_next -= d) > 0f || !Standing.Any()) return;
        // the last one standing of several has the player to think about (it ran to the cart and back for half a minute)
        int up = _foes().Count(e => e != null && IsInstanceValid(e) && !e.Health.IsDead); _most = Mathf.Max(_most, up);
        if (up < 2 && _most > 1) return;
        // the one furthest from the player goes: the one in their face has other things to do
        var who = _foes().Where(Able).OrderByDescending(e => Flat(e.GlobalPosition - _p.GlobalPosition)).FirstOrDefault();
        if (who == null) return;
        Raider = who; Raids++; _errand = 0f; _blows = 0; _blow = Constants.ChargeWindup;
        _aim = Standing.OrderBy(o => Flat(o.Body.GlobalPosition - who.GlobalPosition)).First();
        who.ErrandPace = Constants.ChargePace;
        who.RunTo(_aim.Body.GlobalPosition);
        if (!_alarmed) { _alarmed = true; Tell?.Invoke(Of.Alarm); }
    }

    static float Weight(EnemyAI e) => e.Kind == EnemyAI.ThrallKind.Hulk ? Constants.ChargeBlowHulk : e.Def.Id is "beast" or "wl_bear" ? Constants.ChargeBlowBeast : Constants.ChargeBlowSmall;

    void Land()
    {
        _blow = Constants.ChargeBlowEvery; Blows++;
        Raider.GuardSwingT = 0.3f;
        if (Raider.GetNodeOrNull<Node3D>("Look") is { } look)
        {   // a lunge the player can read from across the field
            var was = look.Position; var tw = look.CreateTween();
            tw.TweenProperty(look, "position", was + Vector3.Forward * 0.45f, 0.09f); tw.TweenProperty(look, "position", was, 0.22f);
        }
        Remiris.Audio.AudioHooks.Play(Of.Living ? "hit_unarmed" : "hit_blunt", _aim.Body.GlobalPosition);
        Hurt(_aim, Weight(Raider));
    }

    /// <summary>One blow's worth off one of them.</summary>
    public void Hurt(One o, float amount)
    {
        if (o == null || o.Gone || Settled) return;
        o.Health = Mathf.Max(0f, o.Health - amount); o.Shake = 0.3f;
        if (o.Health > 0f) return;
        o.Gone = true;
        if (o.Borrowed && o.Body is Companion walks) walks.DebugKill();   // she goes down as in any fight, and can be helped up
        if (Of.Living && !o.Borrowed) Petrify.Stone(o.Body, false);
        else if (!o.Borrowed && o.Look != null) { var tw = o.Look.CreateTween(); tw.TweenProperty(o.Look, "rotation:z", Of.Look == "nest" ? 0.4f : 1.2f, 0.6f); }
        if (Lost && !_toldGone) { _toldGone = true; Tell?.Invoke(Of.Gone); }
    }

    void TurnBack()
    {
        if (Raider != null && IsInstanceValid(Raider)) { Raider.DropErrand(); Raider.ErrandPace = 1f; }
        Raider = null; _aim = null; _next = Constants.ChargeEvery;
    }

    /// <summary>A plain bar over them, from the first time one of the foes goes for them.</summary>
    void Bar()
    {
        if (!_alarmed) return;
        var first = Standing.FirstOrDefault();
        if (first == null) { if (_bar != null) _bar.Visible = false; return; }
        if (_bar == null) AddChild(_bar = new Label3D { Name = "Bar", Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, FontSize = 40, PixelSize = 0.004f, OutlineSize = 10, NoDepthTest = true });
        int full = Mathf.CeilToInt(Kept / 10f);
        _bar.Text = new string('█', full) + new string('░', 10 - full);
        _bar.Modulate = Raider != null && _errand > 0.2f ? new Color("#FF8A5A") : new Color("#E8DCC0");
        _bar.GlobalPosition = first.Body.GlobalPosition + Vector3.Up * (Of.Look.StartsWith("animal") ? 2.6f : 2.2f);
    }

    // ------------------------------------------------------------------ after
    /// <summary>The fight is over: what is left is counted, and said.</summary>
    public void Settle(bool won)
    {
        if (Settled) return;
        TurnBack(); Settled = true;
        if (_bar != null) _bar.Visible = false;
        if (!won) return;
        int kept = Kept;
        Remember(_enc, kept, Lost);
        GD.Print($"[charges] {_enc} {Of.Id} kept={kept} raids={Raids} driven={DrivenOff} blows={Blows}");
        if (kept >= Constants.ChargeWhole && !_road)
        {
            if (Of.Marks > 0) Remiris.Systems.Purse.Earn(Of.Marks, "kept." + Of.Id);
            if (Of.Trust.Length > 0) Remiris.Systems.CompanionRules.AddTrack(Of.Trust, "lantern", Constants.ChargeTrust);
            if (Of.Whole.Length > 0) Tell?.Invoke(Of.Whole);
        }
        foreach (var o in Standing.Where(o => !o.Borrowed && o.Look != null))
            foreach (var c in o.Look.GetChildren().OfType<Node3D>()) LivingBodies.Play(c, "idle");
        // the stage goes at once; the people it was about stay in sight a little longer
        if (GetParent() is { } st && st.GetParent() is { } world && world.IsInsideTree()) CallDeferred(nameof(StayOn), world);
    }
    /// <summary>What later talks read (tools/gen_charge_talks.py): how much was left, and whether it came through whole, badly or not at all.</summary>
    public static void Remember(string enc, int kept, bool lost)
    {
        string f = $"encounter.{enc}.kept";
        WorldState.Set(f, kept);
        foreach (var (word, on) in new[] { ("whole", kept >= Constants.ChargeWhole), ("hurt", kept < Constants.ChargeHurt), ("lost", lost) })
            if (on) StoryFlags.Set($"{f}_{word}"); else StoryFlags.Clear($"{f}_{word}");
    }
    void StayOn(Node world) { if (!IsInsideTree()) return; Reparent(world); _stay = Constants.ChargeStay; }

    public override void _ExitTree() { if (!Settled) TurnBack(); }
}
