using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.Characters;
using Remiris.Story;

namespace Remiris.Art;

/// <summary>[DRAFT - art thread 12/04] Staging for the story thread's cutscenes: the set, the light, who wears which body
/// and what each body does, shot by shot. The story files (data/cutscenes/&lt;id&gt;.json) keep the words and the shot list;
/// a staging file (data/cutscenes/staging/&lt;id&gt;.json) adds:
///   light   a light preset (see <see cref="Presets"/>): sky, ambient, fog and a key light, swapped in for the scene and
///           put back after;
///   set     pieces (pieces/&lt;id&gt;.glb, with "state") laid round the cutscene's frame;
///   lamps   point lights (warm lamps, a brazier, the window's cold spill);
///   cast    actor id -> "model" (an animated proxy body, anim/&lt;model&gt;_anims.glb: Cassius, the priests, the puppet) or
///           the game's own HumanRig body (Oriid 12/03: the player, companions and townsfolk keep their original bodies),
///           with the "clip" it starts on (BS_* for a model, HR_ST_* / HR_ID_* / HR_EM_* for a HumanRig);
///   beats   {"shot": n, "at": 0..1, "actor": id, "clip": name} and {"shot": n, "at": 0..1, "light": preset}: changes at a
///           point in a shot (1-based), so --cutscene-hold=N stills show the right pose;
///   shots   {"n": {"from", "to", "look", "look_actor", "fov", "seconds"}}: camera blocking that replaces the story file's.
/// A cutscene with no staging file plays exactly as before.</summary>
public partial class CutsceneStage : Node3D
{
    public const string Folder = "res://data/cutscenes/staging/";

    public sealed record Light(Color SkyTop, Color Horizon, Color Ground, Color Ambient, float AmbientE, Color Key, float KeyE, float Pitch, float Yaw,
                               Color Fog, float FogD, float Glow = 0.4f, bool Shadows = true);

    /// <summary>Light presets (PROTOTYPE, tuned by eye on the staging shots). Pitch/yaw: where the key light comes from.</summary>
    public static readonly Dictionary<string, Light> Presets = new()
    {
        // Stone Day: a clear mountain morning at the First King's temple, the sun low in the east over the city
        ["temple_morning"] = new(new("#3a64a8"), new("#d8b48a"), new("#4a4238"), new("#5a6078"), 0.22f, new("#ffc98a"), 0.95f, -14f, 70f, new("#7a8094"), 0.0015f, 0.15f),
        // the Council Hall, the morning after the gate: grey light from high windows
        ["hall_morning"] = new(new("#6e7a8c"), new("#b9b4a8"), new("#3a3630"), new("#7d7a74"), 0.6f, new("#e8e2d4"), 0.9f, -48f, 30f, new("#9a968c"), 0.01f),
        // the relief hall: dim, dust in the shafts from the high arched window
        ["relief_hall"] = new(new("#2a2420"), new("#5a4636"), new("#1c1814"), new("#4a3a30"), 0.35f, new("#ffcf8a"), 1.6f, -38f, -20f, new("#5a4838"), 0.02f, 0.5f),
        // the pens at dusk: red sky, long shadows
        ["pens_dusk"] = new(new("#2a2440"), new("#d0643a"), new("#2a2018"), new("#5a4050"), 0.35f, new("#ff8a4a"), 1.4f, -8f, -95f, new("#6a4a48"), 0.012f),
        // the Mender's dug lab: one sick lamp
        ["lab_lamp"] = new(new("#10140e"), new("#2a3020"), new("#0c0e0a"), new("#3a4030"), 0.3f, new("#d8e09a"), 0.9f, -60f, 10f, new("#2a3024"), 0.03f),
        // the Reader's stacks: candle-dark
        ["stacks_dim"] = new(new("#141018"), new("#3a2c22"), new("#0e0c0c"), new("#3a3040"), 0.3f, new("#ffbf70"), 1.0f, -30f, 40f, new("#2a2228"), 0.025f),
        // the Chandler's substation with the mains dead
        ["substation_dark"] = new(new("#0c0e14"), new("#1e2230"), new("#0a0a0c"), new("#2a3040"), 0.28f, new("#8aa8ff"), 0.7f, -55f, 120f, new("#1a1e28"), 0.02f),
        // the false moon's door landing: pale gold stone, a cold white key from above, black sky
        ["moon_landing"] = new(new("#05060a"), new("#1a1820"), new("#0a0a0c"), new("#6a6458"), 0.4f, new("#f4f0ff"), 1.1f, -62f, 160f, new("#14121a"), 0.006f, 0.55f),
        // the great window: the hall dark, a violet-grey spill off the dead world below
        ["moon_window"] = new(new("#06060c"), new("#2a2236"), new("#05050a"), new("#3a3450"), 0.4f, new("#b8b0e0"), 1.1f, -18f, 180f, new("#140f1c"), 0.004f, 0.6f),
        // endings
        ["dawn_gold"] = new(new("#6a8ac0"), new("#ffcf8a"), new("#4a4034"), new("#a89880"), 0.6f, new("#ffd9a0"), 1.5f, -10f, 80f, new("#e8c8a0"), 0.005f, 0.6f),
        ["dusk_red"] = new(new("#20182e"), new("#c0503a"), new("#1e1410"), new("#5a3a40"), 0.35f, new("#ff7a48"), 1.3f, -6f, -80f, new("#5a3438"), 0.01f),
        ["night_moon"] = new(new("#070a16"), new("#1c2440"), new("#06070c"), new("#3a4468"), 0.4f, new("#c8d4ff"), 0.9f, -40f, 150f, new("#101828"), 0.008f, 0.5f),
        ["ash_grey"] = new(new("#3a3a40"), new("#6a6460"), new("#2a2826"), new("#5a5856"), 0.5f, new("#c8c0b8"), 0.6f, -50f, 0f, new("#5a5654"), 0.03f, 0.2f, false),
        ["white_void"] = new(new("#e8e8f0"), new("#ffffff"), new("#d8d8e0"), new("#ffffff"), 0.9f, new("#ffffff"), 0.8f, -70f, 0f, new("#f0f0f8"), 0.02f, 0.9f, false),
        ["sunset_home"] = new(new("#3a4a80"), new("#ffb070"), new("#3a3428"), new("#8a7060"), 0.5f, new("#ffb27a"), 1.4f, -9f, -70f, new("#c89878"), 0.006f, 0.5f),
    };

    public sealed class Beat { public int Shot; public float At; public string Actor = "", Clip = "", Light = "", Piece = "", State = ""; }

    public sealed class Staging
    {
        public string Id = "", Light = "";
        public readonly List<(string id, Vector3 at, float yaw, float scale, string state, string name)> Set = new();
        /// <summary>Set piece index -> toon material names to make see-through (the great window's dark glass).</summary>
        public readonly Dictionary<int, string[]> Clear = new();
        public readonly List<(Vector3 at, Color c, float e, float range)> Lamps = new();
        public readonly Dictionary<string, (string model, string clip, string weapon)> Cast = new();
        /// <summary>Actor id -> a new place and facing (yaw degrees, as the story file's) for blocking.</summary>
        public readonly Dictionary<string, (Vector3 pos, float yaw)> Moves = new();
        public readonly List<Beat> Beats = new();
        public readonly Dictionary<int, JsonElement> Shots = new();
    }

    public static IEnumerable<string> Ids()
    {
        using var d = DirAccess.Open(Folder);
        if (d == null) yield break;
        foreach (var f in d.GetFiles()) if (f.EndsWith(".json")) yield return f[..^5];
    }

    public static Staging Load(string id, List<string> errors = null)
    {
        var path = Folder + id + ".json";
        if (!FileAccess.FileExists(path)) return null;
        try
        {
            using var doc = JsonDocument.Parse(FileAccess.GetFileAsString(path), new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
            var r = doc.RootElement; var s = new Staging { Id = id };
            static Vector3 V(JsonElement e) => new(e[0].GetSingle(), e[1].GetSingle(), e[2].GetSingle());
            static string S(JsonElement e, string k, string d = "") => e.TryGetProperty(k, out var v) ? v.GetString() : d;
            static float F(JsonElement e, string k, float d) => e.TryGetProperty(k, out var v) ? v.GetSingle() : d;
            s.Light = S(r, "light");
            if (s.Light.Length > 0 && !Presets.ContainsKey(s.Light)) errors?.Add($"{id}: light \"{s.Light}\" is not a preset");
            if (r.TryGetProperty("set", out var set))
                foreach (var p in set.EnumerateArray())
                {
                    if (p.TryGetProperty("clear", out var cl)) s.Clear[s.Set.Count] = cl.EnumerateArray().Select(x => x.GetString()).ToArray();
                    s.Set.Add((S(p, "piece"), p.TryGetProperty("at", out var a) ? V(a) : Vector3.Zero, F(p, "yaw", 0f), F(p, "scale", 1f), S(p, "state"), S(p, "name")));
                }
            if (r.TryGetProperty("lamps", out var lamps))
                foreach (var l in lamps.EnumerateArray())
                    s.Lamps.Add((V(l.GetProperty("at")), new Color(S(l, "color", "#ffc070")), F(l, "energy", 2f), F(l, "range", 8f)));
            if (r.TryGetProperty("cast", out var cast))
                foreach (var c in cast.EnumerateObject())
                {
                    s.Cast[c.Name] = (S(c.Value, "model"), S(c.Value, "clip"), S(c.Value, "weapon"));
                    if (c.Value.TryGetProperty("pos", out var mp)) s.Moves[c.Name] = (V(mp), F(c.Value, "yaw", 0f));
                }
            if (r.TryGetProperty("beats", out var beats))
                foreach (var b in beats.EnumerateArray())
                    s.Beats.Add(new Beat { Shot = b.GetProperty("shot").GetInt32(), At = F(b, "at", 0f), Actor = S(b, "actor"), Clip = S(b, "clip"), Light = S(b, "light"), Piece = S(b, "piece"), State = S(b, "state") });
            if (r.TryGetProperty("shots", out var shots))
                foreach (var sh in shots.EnumerateObject()) s.Shots[int.Parse(sh.Name)] = sh.Value.Clone();
            foreach (var b in s.Beats) if (b.Light.Length > 0 && !Presets.ContainsKey(b.Light)) errors?.Add($"{id}: beat light \"{b.Light}\" is not a preset");
            return s;
        }
        catch (System.Exception e) { errors?.Add($"{id}: staging does not parse ({e.Message})"); return null; }
    }

    /// <summary>Called by the cutscene after it builds its actors: stage it if a staging file exists. Null otherwise.</summary>
    public static CutsceneStage Begin(Cutscene cs)
    {
        if (cs?.Data == null) return null;
        var errors = new List<string>();
        var s = Load(cs.Data.Id, errors);
        foreach (var e in errors) GD.PushWarning("[stage] " + e);
        if (s == null) return null;
        var st = new CutsceneStage { Name = "Stage", Data = s, _cs = cs };
        cs.AddChild(st);
        st.Build();
        return st;
    }

    public Staging Data { get; private set; }
    public int Pieces { get; private set; }
    public int Bodies { get; private set; }
    public string LightNow { get; private set; } = "";
    /// <summary>Actor id -> the clip it is playing now (tests and shots).</summary>
    public readonly Dictionary<string, string> Playing = new();
    Cutscene _cs;
    WorldEnvironment _we; Environment _envWas;
    DirectionalLight3D _key;
    readonly List<(DirectionalLight3D l, float e)> _dimmed = new();
    readonly Dictionary<string, List<(Node3D body, AnimationPlayer ap, HumanRig rig)>> _bodies = new();
    readonly Dictionary<string, float> _clipT = new();
    readonly Dictionary<string, (Node3D piece, string state)> _named = new();

    void Build()
    {
        var f = _cs.Frame;
        // the shot list: blocking from the staging file replaces the story file's camera (words stay theirs)
        foreach (var (n, e) in Data.Shots)
        {
            if (n < 1 || n > _cs.Data.Shots.Count) continue;
            var sh = _cs.Data.Shots[n - 1];
            static Vector3 V(JsonElement x) => new(x[0].GetSingle(), x[1].GetSingle(), x[2].GetSingle());
            if (e.TryGetProperty("from", out var fr)) sh.From = V(fr);
            if (e.TryGetProperty("to", out var to)) { sh.To = V(to); sh.HasTo = true; }
            if (e.TryGetProperty("look", out var lk)) { sh.Look = V(lk); sh.LookActor = ""; }
            if (e.TryGetProperty("look_actor", out var la)) sh.LookActor = la.GetString();
            if (e.TryGetProperty("fov", out var fv)) sh.Fov = fv.GetSingle();
            if (e.TryGetProperty("seconds", out var se)) sh.Seconds = se.GetSingle();
        }
        int si = -1;
        foreach (var (id, at, yaw, scale, state, name) in Data.Set)
        {
            si++;
            var p = ProxyArt.Make($"pieces/{id}.glb");
            if (p == null) continue;
            ProxyArt.Mark(p);
            AddChild(p);
            p.GlobalTransform = f * new Transform3D(Basis.FromEuler(new Vector3(0f, Mathf.DegToRad(yaw), 0f)).Scaled(Vector3.One * scale), at);
            ProxyProps.Rest(p);
            if (state.Length > 0) ProxyProps.SetState(p, state);
            if (name.Length > 0) _named[name] = (p, state);
            if (Data.Clear.TryGetValue(si, out var clear))
                foreach (var mi in p.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>())
                    for (int k = 0; k < (mi.Mesh?.GetSurfaceCount() ?? 0); k++)
                        if (System.Array.IndexOf(clear, mi.GetActiveMaterial(k)?.ResourceName ?? "") >= 0)
                            mi.SetSurfaceOverrideMaterial(k, new StandardMaterial3D { AlbedoColor = new Color(0.55f, 0.5f, 0.75f, 0.08f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded });
            Pieces++;
        }
        foreach (var (at, c, e, range) in Data.Lamps)
        {
            var l = new OmniLight3D { LightColor = c, LightEnergy = e, OmniRange = range, ShadowEnabled = false };
            AddChild(l); l.GlobalPosition = f * at;
        }
        foreach (var (actor, nodes) in _cs.Actors)
        {
            if (Data.Moves.TryGetValue(actor, out var mv) && nodes.Count > 0)
            {   // re-blocked: the first body moves (a row keeps its spacing from it)
                var off = nodes[0].GlobalPosition;
                float yr = Mathf.DegToRad(mv.yaw);
                var fw = f.Basis * new Vector3(-Mathf.Sin(yr), 0f, -Mathf.Cos(yr));
                foreach (var n in nodes) { n.GlobalPosition = f * mv.pos + (n.GlobalPosition - off); n.Rotation = new Vector3(0f, Mathf.Atan2(-fw.X, -fw.Z), 0f); }
            }
            if (!Data.Cast.TryGetValue(actor, out var c)) continue;
            var list = new List<(Node3D, AnimationPlayer, HumanRig)>();
            foreach (var node in nodes)
            {
                var rig = node.GetChildren().OfType<HumanRig>().FirstOrDefault() ?? node.FindChildren("*", "HumanRig", true, false).OfType<HumanRig>().FirstOrDefault();
                if (c.model.Length > 0 && Remiris.Combat.CombatAnim.LoadModel($"{c.model}_anims.glb") is { } model)
                {   // an animated proxy body (Cassius, a priest, the puppet) in place of the stand-in figure
                    foreach (var ch in node.GetChildren()) if (ch is Node3D n3 && ch is not Label3D) n3.Visible = false;
                    ProxyArt.Toon(model); ProxyArt.Mark(model);
                    node.AddChild(model); model.Rotation = new Vector3(0f, Mathf.Pi, 0f);
                    if (c.weapon.Length > 0 && model.FindChild("RightHandGrip", true, false) is Node3D grip && ProxyArt.Make($"weapons/{c.weapon}.glb") is Node3D w) grip.AddChild(ProxyArt.Mark(w));
                    list.Add((model, Remiris.Combat.CombatAnim.FindPlayer(model), null));
                }
                else list.Add((node, null, rig));
                Bodies++;
            }
            _bodies[actor] = list;
        }
        if (Data.Light.Length > 0) SetLight(Data.Light);
        Tick(0f);
    }

    /// <summary>Swap the scene's light for a preset: a copy of the live environment with the preset's sky, ambient and fog,
    /// the scene's own directional lights dimmed, and a key light of ours. Put back when the cutscene ends.</summary>
    public void SetLight(string name)
    {
        if (!Presets.TryGetValue(name ?? "", out var L)) return;
        LightNow = name;
        if (_we == null)
        {
            var live = GetViewport().FindWorld3D()?.Environment;
            _we = GetTree().Root.FindChildren("*", "WorldEnvironment", true, false).OfType<WorldEnvironment>().FirstOrDefault(w => w.Environment == live);
            if (_we == null) { _we = new WorldEnvironment { Name = "StageEnv" }; AddChild(_we); }
            _envWas = _we.Environment;
            foreach (var d in GetTree().Root.FindChildren("*", "DirectionalLight3D", true, false).OfType<DirectionalLight3D>())
                if (!IsAncestorOf(d) && d.Visible) { _dimmed.Add((d, d.LightEnergy)); d.LightEnergy = 0f; }
            _key = new DirectionalLight3D { Name = "StageKey", ShadowEnabled = true };
            AddChild(_key);
        }
        var env = (Environment)(_envWas?.Duplicate(true) ?? new Environment());
        var sky = new ProceduralSkyMaterial { SkyTopColor = L.SkyTop, SkyHorizonColor = L.Horizon, GroundBottomColor = L.Ground, GroundHorizonColor = L.Horizon.Darkened(0.4f), SunAngleMax = 12f };
        env.BackgroundMode = Environment.BGMode.Sky; env.Sky = new Sky { SkyMaterial = sky };
        env.AmbientLightSource = Environment.AmbientSource.Color; env.AmbientLightColor = L.Ambient; env.AmbientLightEnergy = L.AmbientE;
        env.FogEnabled = L.FogD > 0f; env.FogLightColor = L.Fog; env.FogDensity = L.FogD; env.FogSkyAffect = 0.2f;
        env.GlowEnabled = L.Glow > 0f; env.GlowIntensity = L.Glow;
        env.TonemapMode = Environment.ToneMapper.Filmic;
        _we.Environment = env;
        _key.LightColor = L.Key; _key.LightEnergy = L.KeyE; _key.ShadowEnabled = L.Shadows;
        var fb = _cs.Frame.Basis;
        _key.GlobalBasis = fb * Basis.FromEuler(new Vector3(Mathf.DegToRad(L.Pitch), Mathf.DegToRad(L.Yaw), 0f));
    }

    public override void _ExitTree()
    {
        if (_we != null && IsInstanceValid(_we) && _envWas != null) _we.Environment = _envWas;
        foreach (var (l, e) in _dimmed) if (IsInstanceValid(l)) l.LightEnergy = e;
        _dimmed.Clear();
        foreach (var list in _bodies.Values) foreach (var (_, _, rig) in list) if (rig != null && IsInstanceValid(rig)) rig.PoseOverlay = null;
    }

    public override void _Process(double delta) => Tick((float)delta);

    /// <summary>Where the cutscene is (shot, fraction) decides each actor's clip: its cast clip, then every beat at or
    /// before now. So a held still (--cutscene-hold) shows the same body as the played scene at that moment.</summary>
    void Tick(float dt)
    {
        if (_cs == null || !IsInstanceValid(_cs)) return;
        int shot = _cs.ShotIndex + 1; float frac = _cs.ShotFraction;
        string light = Data.Light;
        foreach (var b in Data.Beats) if (b.Light.Length > 0 && (b.Shot < shot || b.Shot == shot && b.At <= frac)) light = b.Light;
        if (light.Length > 0 && light != LightNow) SetLight(light);
        foreach (var (name, (piece, now)) in _named.ToList())
        {   // set pieces that change in a shot (a candle gutters, a door opens)
            string want = Data.Set.First(x => x.name == name).state;
            foreach (var b in Data.Beats) if (b.Piece == name && (b.Shot < shot || b.Shot == shot && b.At <= frac)) want = b.State;
            if (want != now) { ProxyProps.SetState(piece, want.Length > 0 ? want : "idle"); _named[name] = (piece, want); }
        }
        foreach (var (actor, list) in _bodies)
        {
            string want = Data.Cast.TryGetValue(actor, out var c) ? c.clip : "";
            int fromShot = 1; float fromAt = 0f;
            foreach (var b in Data.Beats) if (b.Actor == actor && b.Clip.Length > 0 && (b.Shot < shot || b.Shot == shot && b.At <= frac)) { want = b.Clip; fromShot = b.Shot; fromAt = b.At; }
            if (!Playing.TryGetValue(actor, out var now) || now != want)
            {
                // start the clip as far in as the scene is past its beat, so a held still shows the pose, not the clip's first frame
                float since = Since(fromShot, fromAt, shot, frac);
                Playing[actor] = want; _clipT[actor] = since;
                foreach (var (body, ap, rig) in list)
                {
                    if (ap != null && want.Length > 0 && ap.HasAnimation(want)) { ap.Play(want, since > 0.05f ? 0 : 0.25); if (since > 0.05f) ap.Seek(Mathf.Min(since, (float)ap.GetAnimation(want).Length), true); }
                    if (rig != null)
                    {
                        string clip = want; var self = this; string a = actor;
                        rig.PoseOverlay = clip.Length == 0 ? null : (r, d) => r.PlayEmote(clip, self._clipT.TryGetValue(a, out var t) ? t : 0f);
                    }
                }
            }
            _clipT[actor] = _clipT.TryGetValue(actor, out var tt) ? tt + dt : dt;
        }
    }

    /// <summary>Seconds of the cutscene between a beat (shot, fraction) and now.</summary>
    float Since(int fromShot, float fromAt, int shot, float frac)
    {
        var shots = _cs.Data.Shots;
        float Sec(int n) => n >= 1 && n <= shots.Count ? shots[n - 1].Seconds : 0f;
        float t = frac * Sec(shot) - fromAt * Sec(fromShot);
        for (int n = fromShot; n < shot; n++) t += Sec(n);
        return Mathf.Max(0f, t);
    }
}
