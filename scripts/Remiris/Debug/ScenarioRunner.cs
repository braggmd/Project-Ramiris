using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Audio;
using Remiris.Core;
using Remiris.Items;
using Remiris.Player;
using Remiris.Shared;

namespace Remiris.Debugging;

/// <summary>
/// v6 Debug Room phase 1: runs JSON scenarios from res://debug/scenarios/*.json.
///   headless:  godot --headless --path . --fixed-fps 60 res://debug/ScenarioRunner.tscn -- --scenario parry_window_harsh
///              godot ... res://debug/ScenarioRunner.tscn -- --tag combat      (every scenario with that tag; none = all)
///   in game:   F2 > Scenarios > (name) - same runner, results posted on screen, no quit.
/// Output: the harness format, one line per expect: "[PASS] / [FAIL] &lt;id&gt;.&lt;n&gt; &lt;rule&gt; :: &lt;values&gt;", then
/// "SCENARIOS: N passed, M failed"; also written to res://tests/last_scenario_results.txt. Exit code 0 / 1.
/// Step kinds: set, spawn, pick, give, teleport, wait, wait_until, press, release, input (+hold), do, mark, expect.
/// </summary>
public partial class ScenarioRunner : Node
{
    public const string ScenePath = "res://debug/ScenarioRunner.tscn", Dir = "res://debug/scenarios";
    public static string PendingInGame;
    public readonly List<string> Lines = new();
    public int Passed { get; private set; }
    public int Failed { get; private set; }
    Node3D _scene; PlayerController P;
    readonly Dictionary<string, Node3D> _named = new();
    readonly Dictionary<string, Dictionary<string, float>> _marks = new();
    bool _interactive;

    public static IEnumerable<string> AllIds()
    {
        using var d = DirAccess.Open(Dir);
        if (d == null) yield break;
        foreach (var f in d.GetFiles().Where(f => f.EndsWith(".json")).OrderBy(f => f)) yield return f[..^5];
    }
    public static Godot.Collections.Dictionary Load(string id)
    {
        using var f = FileAccess.Open($"{Dir}/{id}.json", FileAccess.ModeFlags.Read);
        return f == null ? null : Json.ParseString(f.GetAsText()).AsGodotDictionary();
    }

    public override async void _Ready()
    {
        Remiris.Audio.SoundManager.AutoOn = false;
        Remiris.World.ElementHints.Enabled = false;
        Remiris.World.Weather.WorldOn = false;   // v9 weather: scenarios keep clear skies in the open world
        var args = OS.GetCmdlineUserArgs();
        string one = PendingInGame; _interactive = one != null; PendingInGame = null;
        int si = System.Array.IndexOf(args, "--scenario"); if (one == null && si >= 0 && si + 1 < args.Length) one = args[si + 1];
        int ti = System.Array.IndexOf(args, "--tag"); string tag = ti >= 0 && ti + 1 < args.Length ? args[ti + 1] : null;
        var ids = one != null ? new List<string> { one } : AllIds().Where(id => tag == null || (Load(id)?["tags"].AsStringArray().Contains(tag) ?? false)).ToList();
        foreach (var id in ids)
        {
            try { await RunOne(id); }
            catch (System.Exception e) { Report(false, $"{id}.x", "unhandled exception", e.Message); }
        }
        string sum = $"SCENARIOS: {Passed} passed, {Failed} failed";
        Out(sum);
        using (var f = FileAccess.Open("res://tests/last_scenario_results.txt", FileAccess.ModeFlags.Write)) f?.StoreString(string.Join("\n", Lines) + "\n");
        if (_interactive) { P?.Post(sum); return; }
        GetTree().Quit(Failed == 0 ? 0 : 1);
    }

    void Out(string s) { GD.Print(s); Lines.Add(s); }
    void Report(bool ok, string id, string rule, string values) { if (ok) Passed++; else Failed++; Out($"[{(ok ? "PASS" : "FAIL")}] {id}. {rule} :: {values}"); if (_interactive) P?.Post($"{(ok ? "PASS" : "FAIL")} {id}"); }
    SignalAwaiter Frame() => ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
    async Task Frames(int n) { for (int i = 0; i < n; i++) await Frame(); }
    async Task Seconds(float s) => await Frames(Mathf.Max(1, Mathf.RoundToInt(s * Engine.PhysicsTicksPerSecond)));
    PrologueDirector Pd => PrologueDirector.Instance;

    async Task RunOne(string id)
    {
        var sc = Load(id);
        if (sc == null) { Report(false, id, "scenario file", $"missing {Dir}/{id}.json"); return; }
        DebugSettings.Reset(); GrabRules.Reset(); StealthTuning.Mode = Difficulty.Harsh; _named.Clear(); _marks.Clear();
        string scene = sc.ContainsKey("scene") ? sc["scene"].AsString() : "debug_room";
        _scene?.QueueFree(); await Frames(2);
        _scene = GD.Load<PackedScene>(scene == "plaza" ? SceneSwitcher.PlazaPath : scene == "yard" ? SceneSwitcher.YardPath : DebugRoom.ScenePath).Instantiate<Node3D>();
        AddChild(_scene);
        P = _scene.GetNode<PlayerController>("Player");
        await Frames(30);
        if (Pd != null && Pd.Active && scene != "plaza") Pd.Stop();
        float max = sc.ContainsKey("max_seconds") ? (float)sc["max_seconds"].AsDouble() : 30f;
        ulong t0 = Time.GetTicksMsec();
        int n = 0;
        foreach (var stepV in sc["steps"].AsGodotArray())
        {
            var st = stepV.AsGodotDictionary();
            if (st.ContainsKey("expect")) { n++; Expect(id, n, st); continue; }
            await Step(st);
            if ((Time.GetTicksMsec() - t0) / 1000f > max * 4f) { Report(false, $"{id}.timeout", "max_seconds safety stop", $"{max} s"); break; }
        }
        foreach (var a in new[] { InputActions.Stealth, InputActions.HandLeft, InputActions.HandRight }) Input.ActionRelease(a);
        if (Pd != null && Pd.Active) Pd.Stop(true);
        P.CombatOverride = null;
        await Frames(3);
    }

    static string S(Godot.Collections.Dictionary d, string k, string def = "") => d.ContainsKey(k) ? d[k].AsString() : def;
    static float F(Godot.Collections.Dictionary d, string k, float def = 0f) => d.ContainsKey(k) ? (float)d[k].AsDouble() : def;
    Vector3 Ahead(float dist) { var f = -P.GlobalBasis.Z; f.Y = 0f; return P.GlobalPosition + f.Normalized() * dist; }

    async Task Step(Godot.Collections.Dictionary st)
    {
        if (st.ContainsKey("set"))
        {
            string k = S(st, "set");
            if (k == "combat") { bool on = st["value"].AsBool(); P.CombatOverride = on ? () => true : null; }
            else Dbg.SetState(k, st["value"]);
            await Frames(1);
        }
        else if (st.ContainsKey("spawn"))
        {
            var n = Dbg.Spawn(S(st, "spawn"), Ahead(F(st, "dist", 3f)), S(st, "state", "Idle"), S(st, "ai", "Live"));
            if (n is EnemyAI e) { e.LinearVelocity = Vector3.Zero; }
            _named[S(st, "as", S(st, "spawn"))] = n;
            await Frames(3);
        }
        else if (st.ContainsKey("pick"))   // an existing plaza Thrall by kind, pinned in front of the kid and frozen others
        {
            var kind = System.Enum.Parse<EnemyAI.ThrallKind>(S(st, "pick"));
            var t = Pd.Thralls.First(x => x.Kind == kind && x.State != AiState.Dead);
            foreach (var x in Pd.AllEnemies) x.Freeze_(x != t);
            t.GlobalPosition = Ahead(F(st, "dist", 1.2f)) + Vector3.Up * 0.05f; t.LinearVelocity = Vector3.Zero; t.Holding = false;
            _named[S(st, "as", "t")] = t;
            await Frames(2);
        }
        else if (st.ContainsKey("give")) { Dbg.Give(S(st, "give")); if (S(st, "give") == "blade") EquipBlade(); await Frames(2); }
        else if (st.ContainsKey("teleport")) { Dbg.Teleport(S(st, "teleport")); await Frames(4); }
        else if (st.ContainsKey("wait")) await Seconds(F(st, "wait"));
        else if (st.ContainsKey("wait_until"))
        {
            string c = S(st, "wait_until"); int lim = Mathf.RoundToInt(F(st, "max", 5f) * Engine.PhysicsTicksPerSecond);
            for (int i = 0; i < lim && !Cond(c); i++) await Frame();
        }
        else if (st.ContainsKey("press")) { Input.ActionPress(Action(S(st, "press"))); await Frames(1); }
        else if (st.ContainsKey("release")) { Input.ActionRelease(Action(S(st, "release"))); await Frames(1); }
        else if (st.ContainsKey("input")) { var a = Action(S(st, "input")); Input.ActionPress(a); await Seconds(F(st, "hold", 1f / 60f)); Input.ActionRelease(a); await Frames(1); }
        else if (st.ContainsKey("mark")) { _marks[S(st, "mark")] = Counters(); }
        else if (st.ContainsKey("do"))
        {
            var target = _named.TryGetValue(S(st, "target", "t"), out var tn) ? tn as EnemyAI : null;
            switch (S(st, "do"))
            {
                case "run_start": Pd.Start(intro: false); await Frames(3); for (int i = 0; i < 400 && (Pd.InGrace || Pd.Failing); i++) await Frame(); break;
                case "lunge": Pd.DebugLunge(target); break;
                case "grab": Pd.DebugAttack(target, ThrallAttack.BiteHold); break;
                case "skill_press": Pd.SkillPress(); break;
                case "calm": for (int i = 0; i < 400 && (Pd.Failing || Pd.Invulnerable || P.Stunned || P.StaggerT > 0f || Pd.Grabbed); i++) await Frame(); break;
            }
            await Frames(2);
        }
    }

    void EquipBlade()
    {
        var b = P.Inventory.Items.FirstOrDefault(i => i.Item.Def.Id == ItemDatabase.GuardBlade)?.Item;
        if (b != null) P.Inventory.EquipTo(b, Remiris.Inventory.EquipSlot.RightHand);
    }
    static string Action(string a) => a switch { "block" or "stealth" or "parry" => InputActions.Stealth, "throw" => InputActions.Throw, "attack" => InputActions.ChildAttack, "lockon" => InputActions.LockOn, _ => a };

    bool Cond(string c) => c switch
    {
        "rock_landed" => P.LastRockImpact != null,
        "grab_ready" => Pd != null && Pd.Grabbed && Pd.SkillT >= GrabRules.SkillReady + 0.02f,
        "needle_in_zone" => Pd != null && Pd.Grabbed && Pd.NeedleInZone && Pd.NeedleDeg > Pd.SkillZoneStart + 4f,
        "not_grabbed" => Pd == null || !Pd.Grabbed,
        "calm" => Pd == null || !(Pd.Failing || Pd.Invulnerable || P.Stunned || P.StaggerT > 0f || Pd.Grabbed),
        _ => true,
    };

    Dictionary<string, float> Counters() => new()
    {
        ["parries"] = Pd?.Parries ?? 0,
        ["hits_taken"] = Pd?.HitsTaken ?? 0,
        ["skill_hit"] = AudioHooks.Count("skill_hit"),
        ["skill_miss"] = AudioHooks.Count("skill_miss"),
        ["rocks_thrown"] = P.RocksThrown,
    };

    float Metric(string m, string since, out string shown)
    {
        var now = Counters();
        float v;
        if (now.ContainsKey(m)) v = now[m] - (since != null && _marks.TryGetValue(since, out var mk) ? mk[m] : 0f);
        else v = m switch
        {
            "grabbed" => Pd != null && Pd.Grabbed ? 1f : 0f,
            "noise_radius" => WorldNoise.Last?.Radius ?? -1f,
            "rock_distance" => P.LastRockImpact is Vector3 r ? new Vector2(r.X - P.GlobalPosition.X, r.Z - P.GlobalPosition.Z).Length() : -1f,
            "parry_window" => StealthTuning.ParryWindow,
            "staggered" => _named.Values.OfType<EnemyAI>().Any(e => IsInstanceValid(e) && e.State == AiState.Staggered) ? 1f : 0f,
            "hits_left" => Pd?.HitsLeft ?? -1f,
            _ => float.NaN,
        };
        shown = $"{m}{(since != null ? $" since {since}" : "")}={v:0.###}";
        return v;
    }

    void Expect(string id, int n, Godot.Collections.Dictionary st)
    {
        string m = S(st, "expect"), since = st.ContainsKey("since") ? S(st, "since") : null;
        float v = Metric(m, since, out var shown);
        float tol = F(st, "tol", 0.001f);
        bool ok = !float.IsNaN(v);
        if (st.ContainsKey("eq")) ok &= Mathf.Abs(v - (float)st["eq"].AsDouble()) <= tol;
        if (st.ContainsKey("min")) ok &= v >= (float)st["min"].AsDouble() - tol;
        if (st.ContainsKey("max")) ok &= v <= (float)st["max"].AsDouble() + tol;
        Report(ok, $"{id}.{n}", S(st, "rule", m), shown);
    }
}
