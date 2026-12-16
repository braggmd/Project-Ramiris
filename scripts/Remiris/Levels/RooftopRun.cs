using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.Movement;
using Remiris.Player;
using Remiris.Story;

namespace Remiris.Levels;

/// <summary>Traversal lane (12/10): a rooftop run (genre lock 12/05: "Pits, rooftop runs, crime stay"). A short timed
/// route over roofs that uses the marked moves (jumps, hang ledges, ropes, swings). Data: data/world/rooftop_runs.json
/// [DRAFT - Claude]. The course builds its own proxy roofs and a street under them until the city's real roofs carry runs.
/// Play: touch the start ring, then each gate in order; the last gate is the finish. A fall to the street puts the
/// runner back on the last gate's roof (Jak-style quick reset; the clock keeps running). The best time is kept in
/// WorldState ("rooftop.&lt;id&gt;.best_ms"). Try it: `-- --level=world --rooftop-run=warrenrow_roofs`.</summary>
public partial class RooftopRun : Node3D
{
    public const string DataPath = "res://data/world/rooftop_runs.json";
    public const float GateReach = 1.8f;     // PROTOTYPE m: a runner this close to a gate's centre touches it
    public const float FallBelow = 1.2f;     // PROTOTYPE m: feet below this (course frame) = fell to the street

    public sealed class Def
    {
        public string Id = "", Name = "";
        public Vector3 At, Start;
        public float Par = 60f;
        public readonly List<float[]> Roofs = new(), Ledges = new(), Ropes = new(), Rails = new(), Swings = new(), Glints = new();
        public string Reward = "";
        public readonly List<Vector3> Gates = new();
    }

    public enum RunState { Waiting, Running, Done }

    public Def Data { get; private set; }
    public PlayerController Runner;
    public RunState State { get; private set; } = RunState.Waiting;
    public int NextGate { get; private set; }
    public float Clock { get; private set; }
    public int Falls { get; private set; }
    public float LastTime { get; private set; }
    public bool RewardGiven { get; private set; }
    public event System.Action<float> Finished;

    readonly List<MeshInstance3D> _rings = new();
    MeshInstance3D _startRing;
    bool _armed;
    static StandardMaterial3D _roof, _street, _gateOn, _gateOff;

    public static List<Def> Load()
    {
        var list = new List<Def>();
        if (!FileAccess.FileExists(DataPath)) return list;
        using var doc = JsonDocument.Parse(FileAccess.GetFileAsString(DataPath), new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        foreach (var r in doc.RootElement.GetProperty("runs").EnumerateArray())
        {
            var d = new Def { Id = r.GetProperty("id").GetString() ?? "", Name = r.TryGetProperty("name", out var n) ? n.GetString() ?? "" : "" };
            d.At = V(r, "at"); d.Start = V(r, "start");
            if (r.TryGetProperty("par", out var par)) d.Par = par.GetSingle();
            Rows(r, "roofs", d.Roofs); Rows(r, "ledges", d.Ledges); Rows(r, "ropes", d.Ropes); Rows(r, "rails", d.Rails); Rows(r, "swings", d.Swings); Rows(r, "glints", d.Glints);
            if (r.TryGetProperty("reward", out var rw)) d.Reward = rw.GetString() ?? "";
            if (r.TryGetProperty("gates", out var g)) foreach (var e in g.EnumerateArray()) d.Gates.Add(Vec(e));
            list.Add(d);
        }
        return list;
    }

    static Vector3 Vec(JsonElement e) { var a = e.EnumerateArray().Select(x => x.GetSingle()).ToArray(); return new Vector3(a[0], a[1], a[2]); }
    static Vector3 V(JsonElement r, string key) => r.TryGetProperty(key, out var e) ? Vec(e) : Vector3.Zero;
    static void Rows(JsonElement r, string key, List<float[]> into)
    {
        if (r.TryGetProperty(key, out var e)) foreach (var row in e.EnumerateArray()) into.Add(row.EnumerateArray().Select(x => x.GetSingle()).ToArray());
    }

    /// <summary>Builds run <paramref name="id"/> under <paramref name="parent"/>, its course frame at the run's "at" from <paramref name="levelStart"/>.</summary>
    public static RooftopRun Spawn(Node parent, string id, Vector3 levelStart, PlayerController runner)
    {
        var def = Load().FirstOrDefault(d => d.Id == id);
        if (def == null) { GD.PushWarning($"[rooftop] no run '{id}' in {DataPath}"); return null; }
        var run = new RooftopRun { Name = "RooftopRun_" + id, Data = def, Runner = runner };
        parent.AddChild(run);
        run.GlobalPosition = levelStart + def.At;
        run.Build();
        return run;
    }

    /// <summary>The start ring's spot (world): stand the runner here to begin.</summary>
    public Vector3 StartAt => ToGlobal(Data.Start + Vector3.Up * 0.05f);
    public Vector3 GateAt(int i) => ToGlobal(Data.Gates[i]);

    void Build()
    {
        _roof ??= new StandardMaterial3D { AlbedoColor = new Color("#7A5C48"), Roughness = 0.9f };
        _street ??= new StandardMaterial3D { AlbedoColor = new Color("#4A4540"), Roughness = 1f };
        _gateOn ??= new StandardMaterial3D { AlbedoColor = new Color("#F2C26B"), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, EmissionEnabled = true, Emission = new Color("#F2C26B") };
        _gateOff ??= new StandardMaterial3D { AlbedoColor = new Color(0.95f, 0.85f, 0.6f, 0.25f), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha };
        float zMax = Data.Roofs.Count > 0 ? Data.Roofs.Max(r => r[3]) : 40f;
        Box("Street", new Vector3(0f, -0.25f, zMax * 0.5f), new Vector3(20f, 0.5f, zMax + 10f), _street);
        for (int i = 0; i < Data.Roofs.Count; i++)
        {
            var r = Data.Roofs[i];
            Box($"Roof{i}", new Vector3((r[0] + r[1]) * 0.5f, r[4] * 0.5f, (r[2] + r[3]) * 0.5f), new Vector3(r[1] - r[0], r[4], r[3] - r[2]), _roof);
        }
        int k = 0;
        foreach (var l in Data.Ledges) AddChild(TraverseSpot.Ledge($"{Data.Id}_ledge{k++}", new Vector3(l[0], l[1], l[2]), new Vector3(l[3], l[4], l[5]), new Vector3(l[6], 0f, l[7])));
        k = 0;
        foreach (var l in Data.Ropes) AddChild(TraverseSpot.RopeLine($"{Data.Id}_rope{k++}", new Vector3(l[0], l[1], l[2]), new Vector3(l[3], l[4], l[5])));
        k = 0;
        foreach (var l in Data.Rails) AddChild(TraverseSpot.RopeLine($"{Data.Id}_rail{k++}", new Vector3(l[0], l[1], l[2]), new Vector3(l[3], l[4], l[5]), rail: true));
        k = 0;
        foreach (var s in Data.Swings)
        {
            AddChild(TraverseSpot.SwingRope($"{Data.Id}_swing{k++}", new Vector3(s[0], s[1], s[2]), s[3]));
            Box($"SwingBeam{k}", new Vector3(s[0], s[1] + 0.15f, s[2]), new Vector3(6f, 0.3f, 0.3f), _roof, false);   // a beam between two roofs' chimneyless gables
        }
        k = 0;
        foreach (var g in Data.Glints) Glint.Trail(this, $"{Data.Id}_g{k++}", new Vector3(g[0], g[1], g[2]), new Vector3(g[3], g[4], g[5]), (int)g[6], 0.6f);
        _startRing = Ring("Start", Data.Start + Vector3.Up * 0.05f, flat: true);
        for (int i = 0; i < Data.Gates.Count; i++) _rings.Add(Ring($"Gate{i}", Data.Gates[i] + Vector3.Up * 1.1f, flat: false));
        Paint();
    }

    void Box(string name, Vector3 at, Vector3 size, Material mat, bool collide = true)
    {
        var b = new CsgBox3D { Name = name, Size = size, Material = mat, UseCollision = collide };
        AddChild(b);
        b.Position = at;
    }

    MeshInstance3D Ring(string name, Vector3 at, bool flat)
    {
        var mi = new MeshInstance3D { Name = name, Mesh = new TorusMesh { InnerRadius = flat ? 0.9f : 1.05f, OuterRadius = flat ? 1.1f : 1.2f }, MaterialOverride = _gateOff, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        AddChild(mi);
        mi.Position = at;
        if (!flat) mi.RotationDegrees = new Vector3(90f, 0f, 0f);   // stands across the run, facing along +z
        return mi;
    }

    void Paint()
    {
        _startRing.MaterialOverride = State == RunState.Running ? _gateOff : _gateOn;
        for (int i = 0; i < _rings.Count; i++) _rings[i].MaterialOverride = State == RunState.Running && i == NextGate ? _gateOn : _gateOff;
    }

    public override void _PhysicsProcess(double delta) => Step((float)delta);

    /// <summary>One step of the run's rules (tests call it too).</summary>
    public void Step(float d)
    {
        if (Runner == null || !IsInstanceValid(Runner)) return;
        var feet = Runner.GlobalPosition;
        switch (State)
        {
            case RunState.Waiting or RunState.Done:
                if (feet.DistanceTo(StartAt) > 5f) _armed = true;   // walk away from the start ring, come back to run again
                if (feet.DistanceTo(StartAt) <= GateReach * 0.75f && (State == RunState.Waiting || _armed))
                {
                    _armed = false;
                    State = RunState.Running; NextGate = 0; Clock = 0f; Falls = 0;
                    Runner.Post($"{Data.Name}: GO! {Data.Gates.Count} gates. Par {Data.Par:0} s.");
                    Paint();
                }
                break;
            case RunState.Running:
                Clock += d;
                var gate = GateAt(NextGate) + Vector3.Up * 1.1f;
                if ((feet + Vector3.Up * 0.9f).DistanceTo(gate) <= GateReach)
                {
                    NextGate++;
                    if (NextGate >= Data.Gates.Count) { Finish(); return; }
                    Runner.Post($"Gate {NextGate}/{Data.Gates.Count}  {Clock:0.0} s");
                    Paint();
                }
                if (ToLocal(feet).Y < FallBelow && !Runner.Traverse.Active)
                {   // fell to the street: back on the last gate's roof (or the start), facing along the run
                    Falls++;
                    var back = NextGate == 0 ? StartAt : GateAt(NextGate - 1) + Vector3.Up * 0.05f;
                    Runner.TeleportTo(back, GlobalRotation.Y + Mathf.Pi);
                    Runner.Post("Fell. Back on the roof.");
                }
                break;
        }
    }

    void Finish()
    {
        State = RunState.Done; LastTime = Clock;
        string key = $"rooftop.{Data.Id}.best_ms";
        int best = WorldState.GetInt(key, 0);
        int ms = Mathf.RoundToInt(Clock * 1000f);
        bool record = best == 0 || ms < best;
        if (record) WorldState.Set(key, ms);
        Runner.Post($"{Data.Name}: {Clock:0.0} s{(record ? "  NEW BEST" : $"  (best {best / 1000f:0.0} s)")}{(Clock <= Data.Par ? "  under par!" : "")}");
        if (Clock <= Data.Par) Remiris.Systems.Achievements.RooftopPar(Data.Id);   // 12/16: ci_cards "Under Par"
        if (Data.Reward != "" && Remiris.Systems.Foci.Give(Data.Reward, Runner.Post)) RewardGiven = true;   // the first finish wins the run's focus
        Paint();
        Finished?.Invoke(Clock);
    }
}
