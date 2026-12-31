using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.AI;
using Remiris.Player;
using Remiris.Shared;

namespace Remiris.Story;

/// <summary>v9: one JSON file per boss in data/bosses/ (systems thread, vault Claude/systems/Boss_data_spec_v1_OPTION.md).
/// The loader reads the fields the game acts on today and keeps the rest for later (phases, music, rewards, retry).
/// All boss content is [DRAFT - Claude]. PROTOTYPE numbers live in the files.</summary>
public sealed class BossData
{
    public const string Folder = "res://data/bosses/";
    public string Id = "", Name = "", Kind = "", Body = "";
    public float Health;
    public int Tier, ReformMax = Constants.WardAdaptMax, Braziers;
    public float ReformSeconds = Constants.WardReformSeconds, StaggerSeconds = Constants.WardBreakStun;
    public Polarity? StartWard, FinalWard;
    public bool BladeOnlyWard, FinalCelestial;
    /// <summary>startWard "per_build": the ward is chosen against the power the player leans on.</summary>
    public bool StartPerBuild;
    /// <summary>body "none": a Keeper met as a puzzle or a talk; nothing to fight.</summary>
    public bool NoFight => Body == "none";
    public readonly List<string> OnWin = new();
    /// <summary>12/04 completion: the items a win gives ("rewards"); nothing gave them before, so the trophy feats could not be earned.</summary>
    public readonly List<string> Rewards = new();
    /// <summary>Marks paid on the win (systems economy), and extra health for each priest already down (the Almoner hunt).</summary>
    public int RewardMarks;
    public float HealthPerPriestDown;

    /// <summary>v9 boss fights v1 (systems thread "fight" block, vault Claude/systems/Boss_fights_v1_OPTION.md). DRAFT.</summary>
    public sealed record Move(string Id, string Name, string Kind, float Windup, float Active, float Recover, float Damage, float Range,
        float Cooldown, int FromStage, bool Unblockable, string Sight, string Sound, string Defend);
    public sealed record Phase(int Stage, string Trigger, string Ward, string AddMove, string Bark);
    public readonly List<Move> Moves = new();
    public readonly List<Phase> Phases = new();
    public readonly List<(string Id, int Count)> Hooks = new();
    public string ArenaScene = "";
    /// <summary>v9 combat round 2: arena ground painted at fight start ("grass"/"planks"), its ring radius, and whether a
    /// posture break cracks the ward (fight block keys "ground", "groundRing", "postureBreaksWard").</summary>
    public string ArenaGround = ""; public float ArenaGroundRing; public bool PostureBreaksWard, WalksFire;
    /// <summary>v9 combat round 4: the body never walks (ai "stationary", the Bellwright at the tree's foot).</summary>
    public bool Stationary;
    /// <summary>v9 combat round 4, the duels (Cassius, Wade): N clean parries in a row reel him for S seconds ("parryReel":
    /// {"count", "seconds"}); moves whose parry reels him at once ("parryReelMoves"); his reel under the mantle
    /// ("mantleReel"); how fast his guard refills ("guardRegen").</summary>
    public int ParryReelCount; public float ParryReelSeconds, MantleReel, GuardRegen = 1f;
    public readonly HashSet<string> ParryReelMoves = new();
    /// <summary>v9 combat round 4, the priests: the power their Stand bends to ("edgePower"), the health share where they
    /// withdraw ("withdrawAt"), and what each summoning move calls (move keys "summon" and "count").</summary>
    public Polarity? EdgePower; public float WithdrawAt;
    /// <summary>The Celestial (round 5): the silent puppet of tier 1 ("puppet": true in the fight block: it never harms,
    /// being caught throws the player back 6 m); a weave art on its broken bar lands as a crushing blow ("weaveCrush": true,
    /// tier 3); the story flag set when the fight locks ("withdrawFlag", else hunt.&lt;id&gt;.withdrew).</summary>
    public bool Puppet, WeaveCrush; public string WithdrawFlag = "";
    public readonly Dictionary<string, (string Foe, int Count)> Summons = new();
    /// <summary>12/31: how many answer a call when two play ("countTwo"), where that is more than the usual number.</summary>
    public readonly Dictionary<string, int> SummonsTwo = new();
    /// <summary>v9 combat round 3: a fight move's peril ("peril": thrust / sweep / grab), answered like a foe's (EnemyMoves.cs);
    /// the Linesman's posts and water channels belong to the level's arena (Levels/LinesmanFight.cs).</summary>
    public readonly Dictionary<string, Remiris.AI.Peril> Perils = new();
    public Remiris.AI.Peril PerilOf(string moveId) => moveId != null && Perils.TryGetValue(moveId, out var p) ? p : Remiris.AI.Peril.None;
    public int MaxStage => Phases.Count == 0 ? 0 : Phases.Max(x => x.Stage);
    /// <summary>The moves open at a stage: every move whose fromStage has been reached.</summary>
    public IEnumerable<Move> MovesAt(int stage) => Moves.Where(m => m.FromStage <= stage);

    public static IEnumerable<string> Ids()
    {
        using var d = DirAccess.Open(Folder);
        if (d == null) yield break;
        foreach (var f in d.GetFiles().OrderBy(x => x)) if (f.EndsWith(".json")) yield return f[..^5];
    }

    static bool Power(string s, out Polarity p) => System.Enum.TryParse(s, out p) && System.Enum.IsDefined(p);

    /// <summary>Every boss file under data/bosses (completion checks).</summary>
    public static List<BossData> LoadAll()
    {
        var list = new List<BossData>();
        var dir = Godot.DirAccess.Open("res://data/bosses");
        if (dir == null) return list;
        foreach (var f in dir.GetFiles().Where(x => x.EndsWith(".json")).OrderBy(x => x))
            if (Load(f[..^5], new List<string>()) is { } b) list.Add(b);
        return list;
    }

    public static BossData Load(string id, List<string> errors)
    {
        var text = FileAccess.FileExists(Folder + id + ".json") ? FileAccess.GetFileAsString(Folder + id + ".json") : "";
        if (text.Length == 0) { errors.Add($"boss {id}: file not found"); return null; }
        return Parse(id, text, errors);
    }

    public static BossData Parse(string id, string json, List<string> errors)
    {
        var b = new BossData();
        try
        {
            using var doc = JsonDocument.Parse(json, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
            var r = doc.RootElement;
            string S(string k) => r.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : "";
            float F(string k, float dflt) => r.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetSingle() : dflt;
            bool B(string k) => r.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.True;
            b.Id = S("id"); b.Name = S("name"); b.Kind = S("kind"); b.Body = S("body");
            b.Health = F("health", 0f); b.Tier = (int)F("tier", 0f);
            b.ReformMax = (int)F("reformMax", Constants.WardAdaptMax); b.ReformSeconds = F("reformSeconds", Constants.WardReformSeconds);
            b.StaggerSeconds = F("staggerSeconds", Constants.WardBreakStun); b.BladeOnlyWard = B("bladeOnlyWard");
            if (b.Id != id) errors.Add($"boss {id}: \"id\" says \"{b.Id}\" but the file is named {id}.json");
            if (b.Name.Length == 0) errors.Add($"boss {id}: needs a \"name\"");
            if (!b.NoFight && !EnemyDefs.Table.ContainsKey(b.Body)) errors.Add($"boss {id}: body \"{b.Body}\" is not an enemy kind (or \"none\")");
            if (!b.NoFight && b.Health <= 0f) errors.Add($"boss {id}: needs \"health\" above 0");
            if (b.Tier is not (0 or 2 or 3)) errors.Add($"boss {id}: tier must be 0, 2 or 3");
            string sw = S("startWard");
            if (sw == "per_build") b.StartPerBuild = true;
            else if (sw.Length > 0 && sw != "none") { if (Power(sw, out var p)) b.StartWard = p; else errors.Add($"boss {id}: startWard \"{sw}\" is not a power"); }
            if (b.Tier > 0 && b.StartWard == null && !b.StartPerBuild && !b.NoFight) errors.Add($"boss {id}: a tier {b.Tier} boss needs a startWard");
            string fw = S("finalWard");
            if (fw == "celestial") b.FinalCelestial = true;
            else if (fw.Length > 0) { if (Power(fw, out var p)) b.FinalWard = p; else errors.Add($"boss {id}: finalWard \"{fw}\" is not a power or \"celestial\""); }
            if (r.TryGetProperty("arena", out var arena) && arena.ValueKind == JsonValueKind.Array)
                foreach (var a in arena.EnumerateArray())
                    if (a.TryGetProperty("piece", out var pc) && pc.GetString() == "brazier" && a.TryGetProperty("count", out var n)) b.Braziers = n.GetInt32();
            if (r.TryGetProperty("onWin", out var win) && win.ValueKind == JsonValueKind.Array)
                foreach (var w in win.EnumerateArray()) if (w.ValueKind == JsonValueKind.String) b.OnWin.Add(w.GetString());
            if (r.TryGetProperty("rewards", out var rw) && rw.ValueKind == JsonValueKind.Array)
                foreach (var w in rw.EnumerateArray()) if (w.ValueKind == JsonValueKind.String) b.Rewards.Add(w.GetString());
            if (S("edgePower") is { Length: > 0 } ep && Power(ep, out var epp)) b.EdgePower = epp;
            b.WithdrawAt = F("withdrawAt", 0f);
            b.WithdrawFlag = S("withdrawFlag") ?? "";
            b.RewardMarks = (int)F("rewardMarks", 0f); b.HealthPerPriestDown = F("healthPerPriestDown", 0f);
            if (r.TryGetProperty("fight", out var fight) && fight.ValueKind == JsonValueKind.Object) ParseFight(b, fight, errors);
        }
        catch (JsonException ex) { errors.Add($"boss {id}: {ex.Message}"); return null; }
        return b;
    }

    static void ParseFight(BossData b, JsonElement f, List<string> errors)
    {
        static string S(JsonElement e, string k) => e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : "";
        static float F(JsonElement e, string k, float d = 0f) => e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetSingle() : d;
        if (f.TryGetProperty("arena", out var arena) && arena.ValueKind == JsonValueKind.Object)
        { b.ArenaScene = S(arena, "scene"); b.ArenaGround = S(arena, "ground"); b.ArenaGroundRing = F(arena, "groundRing"); }
        b.PostureBreaksWard = f.TryGetProperty("postureBreaksWard", out var pbw) && pbw.ValueKind == JsonValueKind.True;
        b.WalksFire = f.TryGetProperty("walksFire", out var wf) && wf.ValueKind == JsonValueKind.True;
        if (f.TryGetProperty("parryReel", out var prl) && prl.ValueKind == JsonValueKind.Object) { b.ParryReelCount = (int)F(prl, "count"); b.ParryReelSeconds = F(prl, "seconds"); }
        if (f.TryGetProperty("parryReelMoves", out var prm) && prm.ValueKind == JsonValueKind.Array) foreach (var x in prm.EnumerateArray()) b.ParryReelMoves.Add(x.GetString());
        foreach (var m in f.TryGetProperty("moves", out var sm) && sm.ValueKind == JsonValueKind.Array ? sm.EnumerateArray() : default)
            if (S(m, "summon") is { Length: > 0 } foe) { b.Summons[S(m, "id")] = (foe, System.Math.Max(1, (int)F(m, "count", 1f))); if ((int)F(m, "countTwo", 0f) is > 0 and var two) b.SummonsTwo[S(m, "id")] = two; }
        b.Puppet = f.TryGetProperty("puppet", out var pu) && pu.ValueKind == JsonValueKind.True;
        b.WeaveCrush = f.TryGetProperty("weaveCrush", out var wc) && wc.ValueKind == JsonValueKind.True;
        b.MantleReel = F(f, "mantleReel"); b.GuardRegen = F(f, "guardRegen", 1f);
        b.Stationary = f.TryGetProperty("ai", out var ai) && ai.ValueKind == JsonValueKind.Object && ai.TryGetProperty("stationary", out var st) && st.ValueKind == JsonValueKind.True;
        if (f.TryGetProperty("hooks", out var hooks) && hooks.ValueKind == JsonValueKind.Array)
            foreach (var h in hooks.EnumerateArray()) b.Hooks.Add((S(h, "id"), (int)F(h, "count", 1f)));
        if (f.TryGetProperty("moves", out var moves) && moves.ValueKind == JsonValueKind.Array)
            foreach (var m in moves.EnumerateArray())
            {
                var tell = m.TryGetProperty("tell", out var t) && t.ValueKind == JsonValueKind.Object ? t : default;
                var mv = new Move(S(m, "id"), S(m, "name"), S(m, "kind"), F(m, "windup"), F(m, "active"), F(m, "recover"), F(m, "damage"),
                    F(m, "range"), F(m, "cooldown"), (int)F(m, "fromStage"), m.TryGetProperty("unblockable", out var ub) && ub.ValueKind == JsonValueKind.True,
                    tell.ValueKind == JsonValueKind.Object ? S(tell, "sight") : "", tell.ValueKind == JsonValueKind.Object ? S(tell, "sound") : "", S(m, "defend"));
                if (mv.Id.Length == 0) { errors.Add($"boss {b.Id}: a fight move has no id"); continue; }
                string peril = S(m, "peril");
                if (peril.Length > 0)
                {
                    if (System.Enum.TryParse<Remiris.AI.Peril>(peril, true, out var pr)) b.Perils[mv.Id] = pr;
                    else errors.Add($"boss {b.Id}: fight move {mv.Id} peril \"{peril}\" is not thrust, sweep or grab");
                }
                if (b.Moves.Any(x => x.Id == mv.Id)) errors.Add($"boss {b.Id}: fight move {mv.Id} is listed twice");
                if (mv.Damage > 0f && mv.Windup <= 0f) errors.Add($"boss {b.Id}: fight move {mv.Id} needs a windup above 0, so the player sees it coming");
                if (mv.Damage > 0f && mv.Sight.Length == 0 && mv.Sound.Length == 0) errors.Add($"boss {b.Id}: fight move {mv.Id} does damage with no tell");
                b.Moves.Add(mv);
            }
        if (f.TryGetProperty("phases", out var phases) && phases.ValueKind == JsonValueKind.Array)
            foreach (var ph in phases.EnumerateArray())
            {
                // tier 2 and 3 phases of the Celestial use a "tier" field and their own numbering; only the first tier drives stages here
                if (ph.TryGetProperty("tier", out var tier) && tier.ValueKind == JsonValueKind.Number && tier.GetInt32() > 1) continue;
                var p = new Phase((int)F(ph, "stage"), S(ph, "trigger"), S(ph, "ward"), S(ph, "addMove"), S(ph, "bark"));
                if (p.AddMove.Length > 0 && b.Moves.All(x => x.Id != p.AddMove)) errors.Add($"boss {b.Id}: phase {p.Stage} adds move {p.AddMove}, which is not a fight move");
                b.Phases.Add(p);
            }
    }
}

/// <summary>Arena piece: a brazier that feeds the Keeper's ward while it burns. A blade swing beside it puts it out.</summary>
public partial class Brazier : Node3D
{
    public bool Lit { get; private set; } = true;
    public static readonly List<Brazier> All = new();
    MeshInstance3D _flame; OmniLight3D _light;
    PlayerController _p;

    public static Brazier Make(Node root, Vector3 at, PlayerController p)
    {
        var b = new Brazier { Name = "Brazier", _p = p };
        root.AddChild(b);
        b.GlobalPosition = at;
        return b;
    }
    public override void _EnterTree() => All.Add(this);
    public override void _ExitTree() => All.Remove(this);
    public override void _Ready()
    {
        AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.45f, BottomRadius = 0.25f, Height = 0.9f }, MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color("#3A3028"), Metallic = 0.6f }, Position = new Vector3(0, 0.45f, 0) });
        var fire = new StandardMaterial3D { AlbedoColor = new Color("#FF9A3C"), EmissionEnabled = true, Emission = new Color("#FF7A1A"), EmissionEnergyMultiplier = 3f, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
        _flame = new MeshInstance3D { Name = "Flame", Mesh = new SphereMesh { Radius = 0.3f, Height = 0.8f }, MaterialOverride = fire, Position = new Vector3(0, 1.25f, 0) };
        AddChild(_flame);
        _light = new OmniLight3D { LightColor = new Color("#FF9A3C"), LightEnergy = 2f, OmniRange = 6f, Position = new Vector3(0, 1.4f, 0) };
        AddChild(_light);
    }
    public void Set(bool lit) { Lit = lit; if (_flame != null) { _flame.Visible = lit; _light.Visible = lit; } }
    public override void _Process(double delta)
    {
        if (!Lit || _p == null || !IsInstanceValid(_p)) return;
        foreach (var p in Remiris.Coop.CoopWorld.Seats(GetTree(), _p))   // co-op: either player's swing puts it out
        {
            if (p == null || !IsInstanceValid(p) || !p.BladeInMotion) continue;
            var to = p.GlobalPosition - GlobalPosition; to.Y = 0f;
            if (to.Length() <= Constants.BrazierReach) { Set(false); Remiris.Audio.AudioHooks.Play("block"); return; }
        }
    }
}

/// <summary>Runs one boss from its data file: spawns nothing itself (the campaign hands it the body), raises the ward
/// with the file's rules, builds the arena pieces and feeds the ward from lit braziers.</summary>
public partial class BossRunner : Node
{
    public BossData Data { get; private set; }
    public EnemyAI Body { get; private set; }
    public EnemyWard Ward { get; private set; }
    public readonly List<Brazier> Braziers = new();
    public BossMoves Moves { get; private set; }
    /// <summary>Health set on the body: file health times the difficulty row, plus any per-priest growth.</summary>
    public float HealthSet { get; private set; }
    public int Lit => Braziers.Count(b => IsInstanceValid(b) && b.Lit);
    public int Relights { get; private set; }
    int _reformsSeen;
    public const string LastFinishKey = "ngplus.last_finish_power";
    // boss fight lines v2: the fight counters a choice line's need reads (count:<name>>=N)
    public int Tries => WorldState.GetInt($"boss.{Data.Id}.tries");
    public int Parries { get; set; }
    public int PlayerDowns { get; set; }
    public static int PriestsDead => Remiris.Core.StoryFlags.All.Count(f => f.StartsWith(Campaign.FlagPriestDead));
    public static int PriestsSpared => Remiris.Core.StoryFlags.All.Count(f => f.StartsWith(Campaign.FlagPriestSpared));
    public static int CountStatic(string name) => name switch { "priests_dead" => PriestsDead, "priests_spared" => PriestsSpared, _ => 0 };
    public int Count(string name) => name switch { "tries" => Tries, "parries" => Parries, "player_downs" => PlayerDowns, _ => CountStatic(name) };
    /// <summary>The power whose blow last broke a fallen boss's ward (NG+ keeper_ward_last_power reads it).</summary>
    public static Polarity? LastFinishPower => WorldState.GetInt(LastFinishKey) is int v && v > 0 ? (Polarity)(v - 1) : null;

    /// <summary>v10 job 7 (12/10, tuned with the Keeper bot): a Keeper's health and the damage its moves deal, over the
    /// boss file's numbers.</summary>
    public static float KindHealthMult(BossData d) => d?.Kind == "keeper" ? KeeperHealthTry ?? Constants.KeeperHealthMult : CassiusStep(d) ? Constants.OtStepHealth : 1f;
    public static float KindDamageMult(BossData d) => d?.Kind == "keeper" ? KeeperDamageTry ?? Constants.KeeperDamageMult : d?.Id == "archon_cassius" ? (CassiusStep(d) ? Constants.OtStepBlow : 1f) * (1f - Constants.CassiusHurtSoft * WorldState.GetInt(Campaign.CassiusHurtKey) / 100f) : 1f;
    /// <summary>What he took from the outskirts is in him at the door (Oriid's card 12/31: a power step, a harder finale).</summary>
    public static bool CassiusStep(BossData d) => d?.Id == "archon_cassius" && WorldState.GetInt(Remiris.Systems.DistrictPrice.OvertimeLostKey) >= 1;
    /// <summary>The Keeper bot's trial numbers (--keeper-tune); null in play.</summary>
    public static float? KeeperHealthTry, KeeperDamageTry;
    /// <summary>The player's health asks this for every hit (HealthComponent.SourceMultiplier): a boss's blows by its kind.</summary>
    public static float OutgoingMult(Node source) => source is EnemyAI e && IsInstanceValid(e) && e.GetNodeOrNull<BossRunner>("BossRunner") is { } r ? KindDamageMult(r.Data) : 1f;

    public static BossRunner Attach(EnemyAI body, BossData data, PlayerController p, System.Func<Polarity, bool> holds)
    {
        var r = new BossRunner { Name = "BossRunner", Data = data, Body = body };
        WorldState.Set($"boss.{data.Id}.tries", WorldState.GetInt($"boss.{data.Id}.tries") + 1);   // kept across deaths and reloads
        CombatBarks.BossFightBegins(data.Id);
        body.AddChild(r);
        r.HealthSet = data.Health * Remiris.Systems.DifficultyRows.FoeHealthMult() * KindHealthMult(data) + data.HealthPerPriestDown * Campaign.PriestsDown();
        Callable.From(() =>
        {
            if (!IsInstanceValid(body)) return;
            float hp = Remiris.Coop.CoopFoes.BossHealth(body, r.HealthSet);   // v9 co-op: health for two
            body.Health.MaxHealth = hp;
            body.Health.Heal(hp);
        }).CallDeferred();
        Polarity? startWard = data.StartWard;
        if (data.StartPerBuild) startWard = EnemyWard.Adapt(Polarity.Thermal, null, EnemyWard.Favoured(), holds);
        // NG+ run 1 on (quests thread's NgPlus rules): a Keeper starts warded against the power that finished the last boss
        if (data.Kind == "keeper" && Remiris.Systems.NgPlus.Rule("keeper_ward_last_power") && LastFinishPower is Polarity lastFin)
            startWard = EnemyWard.Adapt(startWard ?? lastFin, lastFin, EnemyWard.Favoured(), holds);
        if (data.Tier >= 2 && startWard is Polarity start)
        {
            var ward = EnemyWard.Answerable(start, holds) ?? (data.BladeOnlyWard ? start : (Polarity?)null);
            if (ward != null)
            {
                r.Ward = EnemyWard.Attach(body, ward.Value, data.Tier);
                r.Ward.ReformMax = data.ReformMax; r.Ward.ReformSeconds = data.ReformSeconds; r.Ward.BreakStun = data.StaggerSeconds;
                r.Ward.BladeOnlyAllowed = data.BladeOnlyWard; r.Ward.FinalWard = data.FinalWard; r.Ward.FinalCelestial = data.FinalCelestial;
                if (data.Tier >= 3 && Remiris.Systems.NgPlus.Rule("reform_tier3")) r.Ward.ReformMax += 1;   // NG+ run 1 on: tier 3 re-forms once more
            }
        }
        var root = body.GetParent();
        for (int i = 0; i < data.Braziers; i++)
        {
            float a = Mathf.Tau * i / data.Braziers;
            r.Braziers.Add(Brazier.Make(root, body.GlobalPosition + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * Constants.BrazierRing, p));
        }
        if (data.Moves.Count > 0) r.Moves = BossMoves.Attach(body, data, r.Ward, p);
        if (Remiris.Field.KeeperFlair.Wants(data)) body.AddChild(Remiris.Field.KeeperFlair.Create(r));   // 12/13 flair round 5
        Remiris.Art.ProxyFoe.DressBoss(body, data);   // v9 art swap (DRAFT): the Keeper's own body and clips
        return r;
    }

    public override void _Process(double delta)
    {
        if (Ward == null || Body == null || !IsInstanceValid(Body)) return;
        if (Ward.Up) Ward.Feed(Lit * Constants.BrazierHealPerSecond * (float)delta);
        if (Ward.Reforms > _reformsSeen)
        {   // each time the ward turns, the Keeper relights one brazier
            _reformsSeen = Ward.Reforms;
            var dark = Braziers.FirstOrDefault(b => IsInstanceValid(b) && !b.Lit);
            if (dark != null) { dark.Set(true); Relights++; }
        }
    }

    public override void _ExitTree()
    {
        foreach (var b in Braziers) if (IsInstanceValid(b)) b.QueueFree();
        if (Body != null && Body.Health != null && Body.Health.IsDead)
        {
            foreach (var f in Data.OnWin) Remiris.Core.StoryFlags.Set(f);
            if (Ward?.LastBreaker is Polarity lb) WorldState.Set(LastFinishKey, (int)lb + 1);
            if (Data.RewardMarks > 0) Remiris.Systems.Purse.Earn(Data.RewardMarks, "boss " + Data.Id);
            foreach (var it in Data.Rewards) if (Remiris.Systems.Items.Known(Remiris.Systems.Pickups.Resolve(it))) Remiris.Systems.Pickups.Give(it);   // items only; tier and standing rewards are paid elsewhere   // 12/04: trophies and keepsakes (found.trophy_* for the feats)
        }
    }
}

/// <summary>v9 boss fights v1: plays the fight block's moves on top of the body's own melee. The stage is the number of
/// ward breaks so far (phases follow the ward, never a health bar). While idle it picks the newest open move that is off
/// cooldown and in range: the body stops, the tell shows (white for unblockable), the hit lands in range, then it
/// recovers. A blockable hit goes through the player's dodge, parry and guard; an unblockable one only misses on a dodge
/// or out of range. Damage follows DifficultyRows. DRAFT numbers from the boss files.</summary>
public partial class BossMoves : Node
{
    public enum Step { Idle, Windup, Active, Recover }
    public BossData Data { get; private set; }
    public EnemyAI Body { get; private set; }
    public EnemyWard Ward { get; private set; }
    public int Stage { get; private set; }
    public int Breaks { get; private set; }
    public Step Now { get; private set; } = Step.Idle;
    public BossData.Move Current { get; private set; }
    public string LastTell { get; private set; } = "";
    public string LastBark { get; private set; } = "";
    public int Started { get; private set; }
    public int Landed { get; private set; }
    public int Missed { get; private set; }
    public readonly Dictionary<string, int> Used = new();
    public event System.Action<int> StageChanged;
    PlayerController _p;
    float _t;
    readonly Dictionary<string, float> _cool = new();
    bool _wardWasUp;

    public static BossMoves Attach(EnemyAI body, BossData data, EnemyWard ward, PlayerController p)
    {
        var m = new BossMoves { Name = "BossMoves", Data = data, Body = body, Ward = ward, _p = p };
        m._wardWasUp = ward != null && ward.Up;
        body.AddChild(m);
        m.StageBonus = NgPlusStageBonus(data);
        m.ArenaSetup();   // v9 combat round 2 (BossMovesFight.cs)
        m.EnterStage(0);
        return m;
    }

    /// <summary>NG+ (quests thread's NgPlus rules): moves open this many stages early. A Keeper gains one extra phase
    /// move (keeper_extra_phase, run 5 on), a priest starts its Stand with one extra pattern (stand_extra_pattern, run 4
    /// on), Cassius starts with every pattern (cassius_all_patterns, run 6 on). The Celestial's tier 1 games
    /// (celestial_all_games) have no fight code yet.</summary>
    public int StageBonus { get; set; }
    public static int NgPlusStageBonus(BossData d) => d.Kind switch
    {
        "keeper" when Remiris.Systems.NgPlus.Rule("keeper_extra_phase") => 1,
        "priest" when Remiris.Systems.NgPlus.Rule("stand_extra_pattern") => 1,
        "archon" when Remiris.Systems.NgPlus.Rule("cassius_all_patterns") => d.MaxStage,
        _ => 0,
    };

    void EnterStage(int s)
    {
        Stage = s;
        var ph = Data.Phases.FirstOrDefault(x => x.Stage == s);
        if (ph != null && ph.Bark.Length > 0) LastBark = ph.Bark;
        StageChanged?.Invoke(s);
    }

    public override void _PhysicsProcess(double delta) => Tick((float)delta);

    public void Tick(float d)
    {
        if (Body != null && IsInstanceValid(Body) && Body.Health != null && Body.Health.IsDead && CombatBarks.BossOf(Body) is string deadKey) BossVoiceDeath(deadKey);
        if (Body == null || !IsInstanceValid(Body) || Body.Health == null || Body.Health.IsDead) return;
        if (Ward != null)
        {
            bool up = Ward.Up;
            if (_wardWasUp && !up) { Breaks++; int next = System.Math.Min(Breaks, Data.MaxStage); if (next != Stage) EnterStage(next); HandOnBreak(); WardReel(); }
            _wardWasUp = up;
        }
        foreach (var k in _cool.Keys.ToList()) _cool[k] = Mathf.Max(0f, _cool[k] - d);
        if (_p == null || !IsInstanceValid(_p)) { CoopPick(d); if (_p == null || !IsInstanceValid(_p)) return; }   // v9 co-op: its player left
        VoiceTick();   // v9 combat voice: Keeper lines (BossMovesFight.cs)
        if (ReelLeft > 0f) { ReelLeft -= d; return; }   // 12/31: an archon or Keeper whose ward breaks reels (BossMovesFight.cs)
        if (PostureHold()) return;   // v9 combat round 2: a posture break stops the move (BossMovesFight.cs)
        if (Now == Step.Idle) CoopPick(d);   // v9 co-op: between moves the Keeper may turn to the nearer player (BossMovesCoop.cs)
        float dist = Body.GlobalPosition.DistanceTo(_p.GlobalPosition);
        switch (Now)
        {
            case Step.Idle:
                if (Calmed()) return;   // v9 combat round 4: calmed or held by the arena (BossMovesFight.cs)
                var pick = Data.MovesAt(System.Math.Min(Data.MaxStage, Stage + StageBonus)).Where(m => m.Kind != "reposition" && !CallFull(m) && !(CopyRestLeft > 0f && m.Kind is "copy_cast" or "copy" or "mirror") && (!_cool.TryGetValue(m.Id, out var c) || c <= 0f) && dist <= Mathf.Max(m.Range, Constants.BossMoveMinRange))
                    .OrderByDescending(m => m.FromStage).FirstOrDefault();
                if (pick == null) return;
                Current = pick; Now = Step.Windup; _t = pick.Windup * Remiris.Core.CombatAssists.LeadMult; Started++;
                Used[pick.Id] = Used.TryGetValue(pick.Id, out var n) ? n + 1 : 1;
                Body.Freeze_(true);
                LastTell = pick.Sight.Length > 0 ? pick.Sight : pick.Sound;
                ShowTell(pick);
                if (pick.Unblockable || Data.PerilOf(pick.Id) != Remiris.AI.Peril.None) Remiris.Core.CombatAssists.PerilousStarted(Body);
                break;
            case Step.Windup:
                WindupTick();   // v9 combat round 2: a rush locks its aim late in the windup (BossMovesFight.cs)
                _t -= d;
                if (_t <= 0f) { Now = Step.Active; _t = Current.Active; Land(dist); }
                break;
            case Step.Active:
                ActiveTick(d);
                _t -= d;
                if (_t <= 0f) { Now = Step.Recover; _t = Current.Recover; }
                break;
            case Step.Recover:
                _t -= d;
                if (_t <= 0f) { _cool[Current.Id] = Current.Cooldown; Now = Step.Idle; Current = null; Body.Freeze_(Data.Stationary); }
                break;
        }
    }

    void Land(float dist)
    {
        int par0 = _p.Parries; float hp0 = _p.Health.Current; _hp0 = hp0;
        LandCore(dist);
        AfterLand(_p.Parries > par0, _p.Health.Current < hp0 - 0.01f);   // v9 combat round 4: the duels' parry reels (BossMovesFight.cs)
    }

    void LandCore(float dist)
    {
        if (LandEffect()) { Missed++; return; }
        if (_landHandled) { _landHandled = false; Landed++; return; }   // the move dealt its own hit (BossMovesFight.cs)
        dist = Body.GlobalPosition.DistanceTo(_p.GlobalPosition);
        if (Current.Damage <= 0f) return;
        if (dist > Mathf.Max(Current.Range, Constants.BossMoveMinRange)) { Missed++; return; }
        float dmg = Current.Damage * Remiris.Systems.DifficultyRows.FoeDamageMult(!_p.ChildMode) * HitMult();
        var to = _p.GlobalPosition - Body.GlobalPosition; to.Y = 0f;
        var knock = (to.LengthSquared() > 0.01f ? to.Normalized() : Vector3.Forward) * Constants.BossMoveKnockback + Vector3.Up * Constants.BossMoveLift;
        if (Data.PerilOf(Current.Id) == Remiris.AI.Peril.Grab && NeverKills) dmg = Mathf.Min(dmg, Mathf.Max(0f, _p.Health.Current - 1f));
        if (Current.Unblockable && Data.PerilOf(Current.Id) == Remiris.AI.Peril.None)
        {
            if (_p.Invulnerable) { Missed++; return; }
            _p.Health.Damage(dmg, Body);
            _p.Stagger(Constants.BossUnblockableStagger, knock);
        }
        else _p.TakeHit(dmg, knock, Body);
        Landed++;
    }

    void ShowTell(BossData.Move m)
    {
        if (!Body.IsInsideTree() || Silenced) return;
        var world = Body.GetTree().CurrentScene ?? Body.GetParent();
        var col = m.Unblockable ? Colors.White : new Color(1f, 0.75f, 0.35f);
        if (m.Sight.Length > 0 && !DarkTells()) Remiris.Feedback.DamageNumber.SpawnText(world, Body.GlobalPosition + Vector3.Up * 3f, m.Name, col);
        Remiris.Audio.AudioHooks.Play(m.Unblockable || Data.PerilOf(m.Id) != Remiris.AI.Peril.None ? "perilous_horn" : "enemy_tell");
    }

    public void ForceStage(int s) => EnterStage(System.Math.Clamp(s, 0, Data.MaxStage));
    public override void _ExitTree() { if (Body != null && IsInstanceValid(Body)) Body.Freeze_(false); DuelExit(); }
    public string OverlayText() => $"boss moves: stage {Stage} breaks {Breaks} {Now} {Current?.Id} started {Started} landed {Landed} missed {Missed}";
}
