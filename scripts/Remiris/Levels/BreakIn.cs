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
using Remiris.World;

namespace Remiris.Levels;

/// <summary>12/29, the two-hour slice [DRAFT - Claude]: a building in the open city with something in it the story wants
/// and more than one way to it (data/world/break_ins.json). The rules are few, and the same for everybody:
///   - The foes inside walk their rounds and start unaware. Being seen never fails anything; it brings the fight.
///   - A barrier (boards, a grate) opens quietly and slowly by hand (hold Use), at once and loudly by blade, and boards
///     burn to anything hot.
///   - A crystal lock (12/30) is worked from off: it opens when all its eyes are lit in the same moment, and any cast lights an
///     eye for a breath. One plain cast lights one eye, so it wants a cast the player built: a Fan, a leap, a line through two.
///   - Walking past upright in the street is nobody's business. Close to the walls, sneaking, blade out or casting, it is.
///   - "Cover" (a bowl from the soup table) makes the player one of the crowd in the public room until they crouch,
///     swing, or walk out of it into the back.
///   - What was wanted cannot be lifted while somebody is hunting the player close by.
/// The building always stands; its people step in only while the story wants it (<see cref="Begin"/>).
/// Story/CampaignBreakIns.cs plays it. It reads the foes' own senses and changes none of them.</summary>
public partial class BreakIn : Node3D
{
    public const string DataPath = "res://data/world/break_ins.json";

    public sealed class Foe { public string Def = "", Name = ""; public bool Public, Spotter, Knows, Lead; public string Unless = ""; public List<Vector3> Loop = new(); public Vector3? Look; }   // Look: where one who stands still faces (local)
    public sealed class Step { public Vector3 At; public string Act = ""; }
    public sealed class Way { public string Id = ""; public Vector3 Via; public readonly List<Step> Walk = new(); }
    public sealed class Shape { public string Mat = ""; public bool Cut; public Vector3 At, Size; public Vector3? From, To; public float Width; }
    public sealed class BarrierDef { public string Id = "", Kind = ""; public Vector3 At, Size; public float Hold; public readonly List<Vector3> Eyes = new(); }   // Eyes: a crystal lock's, by their middle; the first is the one to aim at
    public sealed class Data
    {
        public string Id = "", Name = "", District = "";
        /// <summary>What the player is told: on the way, inside, on arriving, at the thing itself, at the cover.</summary>
        public string Go = "", GoalText = "", Hint = "", Take = "", CoverText = "";
        public Vector3 At, Face, Front, Goal; public float Radius, GoalReach, Height, Roof; public float[] WindowRows = Array.Empty<float>(); public string Board = ""; public Vector2 Half; public bool GoalUse;
        public Vector3? Cover; public float CoverReach; public Aabb CoverRoom;
        public readonly List<Shape> Shapes = new(); public readonly List<BarrierDef> Barriers = new(); public readonly List<Vector3> Lamps = new();
        public bool Job, Raiders, Leave, Wakes; public int Pay; public BellDef Bell; public PenDef Pen; public readonly List<Vector3> Coats = new();   // 12/30, BreakInRules.cs
        /// <summary>After: a quest check that has to hold before a job wakes. Squad, Friend, Unwelcome: BreakInSquad.cs.</summary>
        public string After = "", Squad = "", Friend = ""; public readonly List<List<Vector3>> SquadPosts = new(); public readonly List<Foe> Unwelcome = new();
        public bool Hill, Captive; public readonly List<SleeperDef> Sleepers = new(); public readonly List<BrazierDef> Braziers = new();   // BreakInCold.cs
        public readonly List<Foe> Foes = new(); public readonly List<Way> Ways = new(); public readonly List<Vector3> Folk = new();
    }
    public sealed class Barrier { public BarrierDef Def; public CsgBox3D Body; public StatusHost Host; public bool Open; public float Held; public string How = ""; public readonly List<Eye> Eyes = new(); public int Lit => Eyes.Count(e => e.Left > 0f); }
    /// <summary>One crystal of a lock: a body casts can hit, lit for a moment by any of them.</summary>
    public sealed class Eye { public StaticBody3D Body; public StandardMaterial3D Glass; public float Left; }

    static List<Data> _all;
    public static IReadOnlyList<Data> All => _all ??= Load();
    public static Data Get(string id) => All.FirstOrDefault(d => d.Id == id);

    static Vector3 V3(JsonElement e) => new(e[0].GetSingle(), e[1].GetSingle(), e[2].GetSingle());
    static List<Data> Load()
    {
        var list = new List<Data>();
        if (!FileAccess.FileExists(DataPath)) return list;
        using var doc = JsonDocument.Parse(FileAccess.GetFileAsString(DataPath), new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        LoadSquads(doc.RootElement);
        foreach (var p in doc.RootElement.GetProperty("places").EnumerateArray())
        {
            string S(JsonElement e, string k) => e.TryGetProperty(k, out var v) ? v.GetString() ?? "" : "";
            bool B(JsonElement e, string k) => e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.True;
            var d = new Data { Id = S(p, "id"), Name = S(p, "name"), District = S(p, "district") };
            var at = p.GetProperty("at"); d.At = new Vector3(at[0].GetSingle(), 0f, at[1].GetSingle());
            var face = p.GetProperty("face"); d.Face = new Vector3(face[0].GetSingle(), 0f, face[1].GetSingle());
            d.Radius = p.GetProperty("radius").GetSingle(); d.Height = p.GetProperty("height").GetSingle();
            var half = p.GetProperty("half"); d.Half = new Vector2(half[0].GetSingle(), half[1].GetSingle());
            var goal = p.GetProperty("goal"); d.Goal = V3(goal.GetProperty("at")); d.GoalReach = goal.GetProperty("reach").GetSingle(); d.GoalUse = B(goal, "use");
            d.Front = V3(p.GetProperty("front"));
            if (p.TryGetProperty("words", out var wd)) { d.Go = S(wd, "go"); d.GoalText = S(wd, "goal"); d.Hint = S(wd, "hint"); d.Take = S(wd, "take"); d.CoverText = S(wd, "cover"); }
            if (p.TryGetProperty("look", out var lk))
            {   // how it looks from the street only: a gable this high (0 = flat), rows of lit windows, a painted board over the door
                d.Roof = lk.GetProperty("roof").GetSingle(); d.WindowRows = lk.GetProperty("windows").EnumerateArray().Select(w => w.GetSingle()).ToArray(); d.Board = S(lk, "board");
            }
            foreach (var s in p.GetProperty("shapes").EnumerateArray())
            {
                var sh = new Shape { Mat = S(s, "mat"), Cut = B(s, "cut") };
                if (s.TryGetProperty("ramp", out var r)) { sh.From = V3(r.GetProperty("from")); sh.To = V3(r.GetProperty("to")); sh.Width = r.GetProperty("width").GetSingle(); }
                else { sh.At = V3(s.GetProperty("at")); sh.Size = V3(s.GetProperty("size")); }
                d.Shapes.Add(sh);
            }
            foreach (var b in p.GetProperty("barriers").EnumerateArray())
            {
                var bd = new BarrierDef { Id = S(b, "id"), Kind = S(b, "kind"), At = V3(b.GetProperty("at")), Size = V3(b.GetProperty("size")), Hold = b.TryGetProperty("hold", out var hold) ? hold.GetSingle() : 0f };
                if (b.TryGetProperty("eyes", out var eyes)) bd.Eyes.AddRange(eyes.EnumerateArray().Select(V3));
                d.Barriers.Add(bd);
            }
            foreach (var l in p.GetProperty("lamps").EnumerateArray()) d.Lamps.Add(V3(l));
            foreach (var f in p.GetProperty("foes").EnumerateArray())
                d.Foes.Add(new Foe { Def = S(f, "def"), Name = S(f, "name"), Public = B(f, "public"), Spotter = B(f, "spotter"), Knows = B(f, "knows"), Lead = B(f, "lead"), Unless = S(f, "unless"), Loop = f.GetProperty("loop").EnumerateArray().Select(V3).ToList(), Look = f.TryGetProperty("look", out var gaze) ? V3(gaze) : null });
            if (p.TryGetProperty("folk", out var folk)) foreach (var f in folk.EnumerateArray()) d.Folk.Add(new Vector3(f[0].GetSingle(), 0f, f[1].GetSingle()));
            if (p.TryGetProperty("cover", out var c))
            {
                d.Cover = V3(c.GetProperty("at")); d.CoverReach = c.GetProperty("reach").GetSingle();
                var a = V3(c.GetProperty("room")[0]); d.CoverRoom = new Aabb(a, V3(c.GetProperty("room")[1]) - a);
            }
            foreach (var w in p.GetProperty("ways").EnumerateArray())
            {
                var way = new Way { Id = S(w, "id"), Via = V3(w.GetProperty("via")) };
                foreach (var st in w.GetProperty("walk").EnumerateArray()) way.Walk.Add(new Step { At = V3(st), Act = st.GetArrayLength() > 3 ? st[3].GetString() ?? "" : "" });
                d.Ways.Add(way);
            }
            LoadRules(p, d);
            LoadShared(p, d);
            LoadCold(p, d);
            list.Add(d);
        }
        return list;
    }

    // ------------------------------------------------------------------ the building
    public Data D { get; private set; }
    /// <summary>The buildings standing now, by id.</summary>
    public static readonly Dictionary<string, BreakIn> Standing = new();
    public static BreakIn Of(string id) => Standing.TryGetValue(id, out var b) && IsInstanceValid(b) && b.IsInsideTree() ? b : null;

    public readonly List<Barrier> Barriers = new();
    public Vector3 W(Vector3 local) => ToGlobal(local);

    /// <summary>Raise a building under <paramref name="parent"/>; <paramref name="centre"/> is the plaza's middle at street height.</summary>
    public static BreakIn Build(Node parent, Data d, Vector3 centre)
    {
        var b = new BreakIn { Name = "BreakIn_" + d.Id, D = d };
        parent.AddChild(b);
        b.GlobalPosition = centre + d.At;
        var f = d.Face - d.At;
        b.GlobalRotation = new Vector3(0f, Mathf.Atan2(-f.X, -f.Z), 0f);   // local -z looks along f
        b.Raise();
        Standing[d.Id] = b;
        return b;
    }

    static readonly Dictionary<string, StandardMaterial3D> _mats = new();
    static StandardMaterial3D MatOf(string id)
    {
        if (_mats.TryGetValue(id, out var m)) return m;
        string hex = id switch { "timber" => "#6B4F35", "brick" => "#7A4A38", "cloth" => "#B8A888", "grate" => "#3C4048", "frame" => "#2E2620", "roof" => "#6E3A34", "plaster" => "#B8AC94", "rock" => "#62666B", "snow" => "#DCE2E6", "ice" => "#9CCBDD", _ => "#7D7468" };
        return _mats[id] = new StandardMaterial3D { AlbedoColor = new Color(hex), Roughness = 0.95f, Metallic = id == "grate" ? 0.5f : 0f };
    }

    void Raise()
    {
        var shell = new CsgCombiner3D { Name = "Shell", UseCollision = true };   // one mesh and one collider for the whole building
        AddChild(shell);
        foreach (var s in D.Shapes)
        {
            var box = new CsgBox3D { Material = D.Hill ? HillMat(s) : BlockLook.WallMat(Style, s.Mat, s == D.Shapes[0], s.Cut), Operation = s.Cut ? CsgShape3D.OperationEnum.Subtraction : CsgShape3D.OperationEnum.Union };
            if (s.From is { } a && s.To is { } b)
            {   // a ramp's walking face runs exactly from one point to the other; its body hangs under it
                var along = (b - a).Normalized();
                var basis = Basis.LookingAt(-along, Vector3.Up);
                box.Size = new Vector3(s.Width, 0.25f, (b - a).Length());
                box.Transform = new Transform3D(basis, (a + b) * 0.5f - basis.Y * 0.125f);
            }
            else { box.Size = s.Size; box.Position = s.At; }
            shell.AddChild(box);
        }
        foreach (var l in D.Lamps)
        {
            var lamp = new OmniLight3D { Name = "Lamp", Position = l, LightColor = new Color("#BFE0D6"), LightEnergy = 1.1f, OmniRange = 7f };
            lamp.AddToGroup(StealthWorld.LightGroup);
            AddChild(lamp);
        }
        foreach (var b in D.Barriers) Barriers.Add(new Barrier { Def = b });
        ShutBarriers();
        if (!D.Hill) DressOutside();
        RaiseRules();
        RaiseCold();
    }

    /// <summary>The outside, in its district's stone and trim (Art/BlockLook), two draws. No bodies. Whatever a cut (a door, a
    /// window to climb through, a drain) opens stays bare.</summary>
    void DressOutside()
    {
        var cuts = D.Shapes.Where(s => s.Cut).Select(s => new Aabb(s.At - s.Size * 0.5f, s.Size)).ToList();
        // a cut that reaches an outside face is a way in, or somewhere to look out; the hollow of a room is not
        bool Reaches(Aabb c) => c.Position.X < -D.Half.X || c.End.X > D.Half.X || c.Position.Z < -D.Half.Y || c.End.Z > D.Half.Y;
        var holes = cuts.Where(Reaches).Concat(D.Barriers.Select(b => new Aabb(b.At - b.Size * 0.5f, b.Size))).ToList();
        // and nothing hangs in front of a ledge, a crate or a ramp that leads up to one
        holes.AddRange(D.Shapes.Where(s => !s.Cut && s.From is { } && s.To is { }).Select(s => { var a = s.From.Value; var b = s.To.Value; var lo = a.Min(b) - new Vector3(s.Width * 0.5f, 0.1f, 0.2f); return new Aabb(lo, a.Max(b) + new Vector3(s.Width * 0.5f, 1.9f, 0.2f) - lo); }).Where(Reaches));
        // crates and steps stacked outside are for climbing: keep the wall over them clear
        holes.AddRange(D.Shapes.Where(s => !s.Cut && s.From == null && s != D.Shapes[0]).Select(s => new Aabb(s.At - s.Size * 0.5f, s.Size)).Where(a => a.GetCenter().Abs().X > D.Half.X || a.GetCenter().Abs().Z > D.Half.Y).Select(a => new Aabb(a.Position, a.Size with { Y = D.Height + 2.5f })));
        var door = D.Shapes.Where(s => s.Cut && s.At.Z - s.Size.Z * 0.5f < -D.Half.Y).OrderBy(s => s.At.Z).Select(s => (Aabb?)new Aabb(s.At - s.Size * 0.5f, s.Size)).FirstOrDefault();
        var m = new Mason(D.Id.Length * 31 + (int)D.Half.X);
        BlockLook.Outside(m, Style, D.Id, D.Half.X * 2f, D.Half.Y * 2f, D.Height, D.Roof, D.WindowRows.ToList(), holes, door);
        if (D.Board.Length > 0 && door is { } way)
        {
            var at = new Vector3(way.GetCenter().X, way.End.Y + 0.85f, -D.Half.Y - 0.42f); float wide = Mathf.Max(2.6f, D.Board.Length * 0.27f);
            m.Box(new Vector3(wide + 0.16f, 0.76f, 0.08f), at, new Color("#E9E1CC")); m.Box(new Vector3(wide, 0.6f, 0.12f), at, new Color("#26313A"));
            AddChild(new Label3D { Name = "BoardText", VisibilityRangeEnd = 90f, Text = D.Board, FontSize = 64, PixelSize = 0.006f, Modulate = new Color("#EFE6CC"), Position = at + Vector3.Forward * 0.08f, Rotation = new Vector3(0f, Mathf.Pi, 0f) });
        }
        m.Build(this);
        if (door is not { } front) return;
        var glow = new OmniLight3D { Name = "DoorLight", Position = new Vector3(front.GetCenter().X, front.End.Y + 0.2f, -D.Half.Y - 1.1f), LightColor = new Color(Style.Light), LightEnergy = 1.5f, OmniRange = 8f, DistanceFadeEnabled = true, DistanceFadeBegin = 70f, DistanceFadeLength = 25f };
        glow.AddToGroup(StealthWorld.LightGroup);   // what looks lit is lit: the front door was never the quiet way
        AddChild(glow);
    }
    BlockLook.Style Style => _style ??= BlockLook.Of(D.District);
    BlockLook.Style _style;

    void ShutBarriers()
    {
        foreach (var b in Barriers)
        {
            if (b.Body != null && IsInstanceValid(b.Body)) b.Body.QueueFree();
            b.Open = false; b.Held = 0f; b.How = "";
            foreach (var e in b.Eyes) if (IsInstanceValid(e.Body)) e.Body.QueueFree();
            b.Eyes.Clear();
            b.Body = new CsgBox3D { Name = "Barrier_" + b.Def.Id, Size = b.Def.Size, Position = b.Def.At, Material = MatOf(b.Def.Kind switch { "boards" => "timber", "ice" => "ice", _ => "grate" }), UseCollision = true };
            AddChild(b.Body);
            b.Host = new StatusHost { Name = "StatusHost", Material = b.Def.Kind == "boards" ? MaterialKind.Timber : MaterialKind.Stone };
            b.Body.AddChild(b.Host);
            foreach (var at in b.Def.Eyes) b.Eyes.Add(MakeEye(b, at));
        }
    }

    const float EyeDark = 0.5f, EyeLit = 4f;   // PROTOTYPE glow: found in the dark, plainly lit when struck
    /// <summary>A lock's crystal. It carries health and statuses like a foe, so every power, shape and twist reaches it by the
    /// code they already use (a fan's rays, a leap's next body, a Bell's burst). It never breaks, and only casts light it.</summary>
    Eye MakeEye(Barrier b, Vector3 at)
    {
        // casts and leaps aim about 0.9 m over a body's feet: the body stands that far under its crystal
        var up = Vector3.Up * Constants.BreakInEyeRise;
        var eye = new Eye { Glass = new StandardMaterial3D { AlbedoColor = new Color("#4E6A78"), Roughness = 0.2f, EmissionEnabled = true, Emission = new Color("#8FD8FF"), EmissionEnergyMultiplier = EyeDark } };
        eye.Body = new StaticBody3D { Name = "Eye_" + b.Def.Id, Position = at - up };
        eye.Body.AddChild(new CollisionShape3D { Position = up, Shape = new SphereShape3D { Radius = Constants.BreakInEyeRadius } });
        eye.Body.AddChild(new MeshInstance3D { Name = "Glass", Position = up, Mesh = new SphereMesh { Radius = Constants.BreakInEyeRadius * 0.8f, Height = Constants.BreakInEyeRadius * 1.6f, RadialSegments = 8, Rings = 4 }, MaterialOverride = eye.Glass });
        eye.Body.AddChild(new MeshInstance3D { Name = "Setting", Position = up, Mesh = new TorusMesh { InnerRadius = Constants.BreakInEyeRadius * 0.8f, OuterRadius = Constants.BreakInEyeRadius * 1.1f }, MaterialOverride = MatOf("grate"), Rotation = b.Def.Size.Z < b.Def.Size.X ? new Vector3(Mathf.Pi * 0.5f, 0f, 0f) : new Vector3(0f, 0f, Mathf.Pi * 0.5f) });
        eye.Body.AddChild(new StatusHost { Name = "StatusHost", Material = MaterialKind.Stone, LabelHeight = Constants.BreakInEyeRise * 2f });
        var hp = new HealthComponent { Name = "Health", MaxHealth = 1e6f };
        eye.Body.AddChild(hp);
        hp.OnDamaged += (_, src) => { if (P != null && src == P && !P.BladeInMotion && !b.Open) { eye.Left = Constants.BreakInEyeSeconds; eye.Glass.EmissionEnergyMultiplier = EyeLit; } };
        AddChild(eye.Body);
        return eye;
    }

    // ------------------------------------------------------------------ a visit
    public PlayerController P;
    public bool Live { get; private set; }
    /// <summary>The campaign's foe maker (thrall blows land on the player); null spawns a plain foe.</summary>
    public Func<string, Vector3, IEnumerable<Vector3>, EnemyAI> SpawnFoe;
    public Action<string> Prompt;
    public readonly List<EnemyAI> Foes = new();
    readonly List<EnemyAI> _public = new();
    readonly List<Node3D> _folk = new();
    /// <summary>The way in the player took (the last time they stepped inside), or "".</summary>
    public string WayIn { get; private set; } = "";
    public bool Inside { get; private set; }
    /// <summary>Somebody inside or on watch has seen the player for sure.</summary>
    public bool Seen { get; private set; }
    public int Down { get; private set; }
    public bool Covered { get; private set; }
    public bool Reached { get; private set; }
    /// <summary>12/31: the goal line for where the player is: the ways in while outside, the thing itself inside, then the way out.</summary>
    public string GoalNow => Reached ? D.Leave ? D.Captive ? Remiris.Story.StoryDraft.JobOutWith : Remiris.Story.StoryDraft.JobOut : D.GoalText
        : Inside || !Live ? D.GoalText : Remiris.Story.StoryDraft.WaysIn(D.Ways.Select(w => Remiris.Story.StoryDraft.WayIn(w.Id, SideOf(D, w))).ToList());
    /// <summary>Where a way in is, as somebody in the street sees it (the street is on local -z, so local +x is on their left). One that is climbed counts from the foot of the climb.</summary>
    public static string SideOf(Data d, Way w)
    {
        if (w.Via.Z > d.Half.Y - 0.6f) return Remiris.Story.StoryDraft.WayBack;
        float x = w.Walk.FirstOrDefault(s => s.Act == "climb")?.At.X ?? w.Via.X;
        return x > 0f ? Remiris.Story.StoryDraft.WayLeft : Remiris.Story.StoryDraft.WayRight;
    }
    int _casts; float _castT;
    /// <summary>The player is casting, or has just cast: no passer-by does that.</summary>
    public bool Casting => P?.Caster is { } c && (_castT > 0f || c.ChargeFor(Remiris.Field.Hand.Left) > 0.05f || c.ChargeFor(Remiris.Field.Hand.Right) > 0.05f);
    /// <summary>Tests and the bot: Use is held this tick.</summary>
    public bool DebugUse, DebugBlade;
    bool Blade => DebugBlade || P.BladeInMotion;
    string _prompt = "";

    public static bool Hunts(EnemyAI e) => IsInstanceValid(e) && !e.Health.IsDead
        && e.State is AiState.Chase or AiState.Circle or AiState.Approach or AiState.Windup or AiState.Strike or AiState.Recover;
    /// <summary>Someone who has seen the player is close enough to stop them.</summary>
    public bool Hunted => P != null && Foes.Any(e => Hunts(e) && e.GlobalPosition.DistanceTo(P.GlobalPosition) < Constants.BreakInHuntedReach);

    public void Begin(PlayerController p)
    {
        P = p;
        End();
        ShutBarriers();
        Live = true; WayIn = ""; Inside = Seen = Covered = Reached = false; Down = 0;
        BeginRules();
        foreach (var f in D.Foes) if (!Gone(f.Unless)) Man(f);
        BeginShared();
        BeginCold();
        for (int i = 0; i < D.Folk.Count; i++)
        {
            var n = new Node3D { Name = "Diner" + i };
            AddChild(n);
            n.Position = D.Folk[i];
            n.Rotation = new Vector3(0f, i % 2 == 0 ? -Mathf.Pi * 0.5f : Mathf.Pi * 0.5f, 0f);
            HumanRig.MakeNpc(n, 1.62f + 0.05f * (i % 4), new HumanRig.Look { Shirt = new Color(i % 2 == 0 ? "#6B6252" : "#5A5F63"), Pants = new Color("#3A3632") });
            _folk.Add(n);
        }
        AiNav.EnsureAround(this, GlobalPosition, Constants.BreakInNavHalf);
    }

    EnemyAI Man(Foe f)
    {
        var loop = f.Loop.Select(W).ToList();
        var e = SpawnFoe != null ? SpawnFoe(f.Def, loop[0], loop) : EnemyAI.Spawn(GetParent(), f.Def, loop[0], 0f, loop, D.Raiders ? "raider" : "breakin");
        // 12/30: each stands and looks the way the plan says, whichever way the building is turned in the street
        var face = W(f.Look ?? (f.Loop.Count > 1 ? f.Loop[1] : f.Loop[0] + Vector3.Forward)) - loop[0];
        e.StandWatch(P, loop, Mathf.Atan2(-face.X, -face.Z));
        e.BeatPace = Constants.BreakInBeatPace; e.BeatStand = Constants.BreakInBeatStand;
        if (f.Spotter) e.SetMeta("spotter", true);
        if (f.Knows) e.SetMeta("knows", true);
        if (f.Lead) { e.SetMeta("lead", true); StreetDangers.Tough(e, Constants.StreetLeadHealth); }
        if (f.Name.Length > 0) e.SetMeta("role_name", f.Name);
        e.Health.OnDeath += _ => Fell(e);
        Foes.Add(e);
        if (f.Public) _public.Add(e);
        return e;
    }

    /// <summary>The visit is over. Those still hunting the player stay in the fight unless <paramref name="all"/>.</summary>
    public void End(bool all = true)
    {
        foreach (var e in Foes.ToList())
            if (all || !Hunts(e)) { if (IsInstanceValid(e)) e.QueueFree(); Foes.Remove(e); }
        EndRules(all);
        EndCold(all);
        _public.Clear();
        if (all) { foreach (var n in _folk) if (IsInstanceValid(n)) n.QueueFree(); _folk.Clear(); }
        SetPrompt("");
        Live = false; Covered = false;
    }

    public override void _ExitTree()
    {
        End();
        if (Standing.TryGetValue(D.Id, out var b) && b == this) Standing.Remove(D.Id);
    }

    void SetPrompt(string s) { if (s == _prompt) return; _prompt = s; Prompt?.Invoke(s); }

    /// <summary>Out in the street, clear of the walls: an upright stranger here is a passer-by.</summary>
    public bool OffWalls(Vector3 world)
    {
        var l = ToLocal(world);
        return Mathf.Abs(l.X) > D.Half.X + Constants.BreakInPasserBy || Mathf.Abs(l.Z) > D.Half.Y + Constants.BreakInPasserBy;
    }

    bool InsideAt(Vector3 l) => Mathf.Abs(l.X) < D.Half.X && Mathf.Abs(l.Z) < D.Half.Y && l.Y < D.Height - 0.3f;

    public override void _PhysicsProcess(double delta) => Tick((float)delta);

    /// <summary>One slice of the visit (tests call it).</summary>
    public void Tick(float d)
    {
        if (!Live || P == null || !IsInstanceValid(P)) return;
        var l = ToLocal(P.GlobalPosition);
        bool use = DebugUse || Input.IsActionPressed(InputActions.Use);
        DebugUse = false;

        if (P.Caster is { } caster) { _castT = caster.CastsFired != _casts ? Constants.BreakInCastShows : _castT - d; _casts = caster.CastsFired; }
        bool inside = InsideAt(l);
        if (inside && !Inside) WayIn = D.Ways.OrderBy(w => w.Via.DistanceSquaredTo(l)).First().Id;
        Inside = inside;
        Down = Foes.Count(e => !IsInstanceValid(e) || e.Health.IsDead);
        if (!Seen && Foes.Any(e => Hunts(e) && !IsSleeper(e))) Seen = true;

        // the street is anybody's: a passer-by who walks upright and keeps off the walls is nobody's business
        if (OffWalls(P.GlobalPosition) && !Seen && !P.Movement.IsCrouching && !P.BladeInMotion && !Casting) foreach (var e in Foes) if (IsInstanceValid(e) && !Hunts(e)) e.Sense.Awareness = 0f;

        string prompt = "";
        foreach (var b in Barriers)
        {
            if (b.Open) continue;
            if (b.Eyes.Count > 0)
            {
                bool all = b.Eyes.All(e => e.Left > 0f);
                foreach (var e in b.Eyes) if (e.Left > 0f && !all && (e.Left -= d) <= 0f) e.Glass.EmissionEnergyMultiplier = EyeDark;
                if (all) { OpenBarrier(b, "cast"); continue; }
                if (!inside && l.DistanceTo(b.Def.At) < Constants.BreakInEyePrompt) prompt = string.Format(Remiris.Story.StoryDraft.BreakInEyes, b.Lit, b.Eyes.Count) + (Remiris.Systems.Casts.Untried ? " " + Remiris.Story.StoryDraft.BreakInEyesBuild : "");
                continue;
            }
            float gap = (l - b.Def.At with { Y = l.Y }).Length() + Mathf.Max(0f, Mathf.Abs(l.Y + 0.9f - b.Def.At.Y) - 1.4f);   // (a loft's boards are not worked from the street under them)
            if (b.Def.Kind is "boards" or "ice" && (b.Host.Has(StatusIds.Heated) || b.Host.Has(StatusIds.Smolder) || b.Host.Has(StatusIds.Burn))) { OpenBarrier(b, "fire"); continue; }
            if (gap > Constants.BreakInBarrierReach) { b.Held = 0f; continue; }
            if (Blade) { OpenBarrier(b, "blade"); continue; }
            b.Held = use ? b.Held + d : 0f;
            if (b.Held >= b.Def.Hold) { OpenBarrier(b, "hand"); continue; }
            prompt = $"{Remiris.UI.Keys.Bracket(InputActions.Use)} {b.Def.Kind switch { "boards" => Remiris.Story.StoryDraft.BreakInBoards, "cage" => Remiris.Story.StoryDraft.BreakInCage, "ice" => Remiris.Story.StoryDraft.BreakInIce, _ => Remiris.Story.StoryDraft.BreakInGrate }}";
        }

        if (RulesTick(d, l, use) is { Length: > 0 } asked) prompt = asked;
        if (ColdTick(d, l, use) is { Length: > 0 } cold) prompt = cold;

        if (D.Cover is { } cover)
        {
            bool room = D.CoverRoom.HasPoint(l with { Y = Mathf.Clamp(l.Y, 0.1f, 3f) });
            if (Covered && (!room && l.Z > D.CoverRoom.Position.Z || P.Movement.IsCrouching || P.BladeInMotion)) Covered = false;
            else if (!Covered && !Seen && room && !P.Movement.IsCrouching && (l - cover with { Y = l.Y }).Length() <= D.CoverReach)
            {
                prompt = $"{Remiris.UI.Keys.Bracket(InputActions.Use)} {D.CoverText}";
                if (use) Covered = true;
            }
            // the door is open to anyone hungry: the hands serving in the hall think nothing of a face that walks in upright
            if (!Covered && !Seen && (room || l.Z < -D.Half.Y) && !P.Movement.IsCrouching && !P.BladeInMotion) foreach (var e in _public) if (IsInstanceValid(e) && !Hunts(e)) e.Sense.Awareness = 0f;
            if (Covered) foreach (var e in Foes) if (IsInstanceValid(e) && !Hunts(e)) e.Sense.Awareness = 0f;   // one more grey cloak with a bowl
        }

        if (!Reached && (l - D.Goal).Length() <= D.GoalReach)
        {
            if (!D.GoalUse) Reached = true;
            else if (Hunted) prompt = Remiris.Story.StoryDraft.BreakInHunted;
            else
            {
                prompt = $"{Remiris.UI.Keys.Bracket(InputActions.Use)} {D.Take}";
                if (use) Reached = true;
            }
        }
        DebugBlade = false;
        SetPrompt(prompt);
    }

    void OpenBarrier(Barrier b, string how)
    {
        b.Open = true; b.How = how;
        if (IsInstanceValid(b.Body)) b.Body.QueueFree();
        b.Body = null; b.Host = null;
        foreach (var e in b.Eyes)
        {   // the ones on the door go with it; the others stay lit in the wall, and nothing aims at them any more
            if (Mathf.Abs(e.Body.Position.X - b.Def.At.X) < b.Def.Size.X * 0.5f + 0.1f && Mathf.Abs(e.Body.Position.Z - b.Def.At.Z) < b.Def.Size.Z * 0.5f + 0.6f) { e.Body.QueueFree(); continue; }
            foreach (var c in e.Body.GetChildren()) if (c is not MeshInstance3D) c.QueueFree();
        }
        if (how == "cast") Remiris.Audio.AudioHooks.Play("equinox_chime", W(b.Def.At));
        if (how == "blade") WorldNoise.Emit(GetTree(), W(b.Def.At), Constants.BreakInBarrierNoise, "breakin");
    }
}
