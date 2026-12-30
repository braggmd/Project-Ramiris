using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.City;

/// <summary>v9.0 M4 city life: one district's people, run from its data file.
/// Regulars: a share of the district's regulars, one per job in turn, each walking to the place its schedule names
/// for the day part ("home" = through their door and out of sight). Passers-by: a light crowd drawn as two
/// MultiMeshes (two draw calls for the lot), walking between the street's edges; how many are out follows the
/// passer-by density for the day part, the weather, a festival and the alarm level. The crowd alarm decides how
/// both react (stare, step aside, run home, guards come). City moments (lamp lighting at dusk) fire as events.
/// Places come from Marker3D nodes in the "city_spot" group with a "tag" meta under the scene, else from a layout
/// table (the Lumen Ring's hand layout, or a ring around the centre for districts without a scene yet).
/// Bodies are plain capsules until the art thread's NPC kit lands.</summary>
public partial class DistrictLife : Node3D
{
    public const string SpotGroup = "city_spot";

    public sealed class Regular
    {
        public string Job = "", Kind = "ordinary";
        public Node3D Body;
        public Vector3 Jitter;
        public bool Out;
        public string Doing = "home";
        public Vector3 Goal;
    }

    public string DistrictId { get; private set; } = "";
    public CityData.District Data { get; private set; }
    public Vector3 Center { get; private set; }
    public CrowdAlarm Alarm;
    public readonly List<Regular> Regulars = new();
    public readonly Dictionary<string, List<Vector3>> Spots = new();
    public readonly Dictionary<string, int> Moments = new();
    public event Action<string> Moment;
    /// <summary>Walkers out now, and how many the street wants.</summary>
    public int PassersOut => _n;
    public int PassersWanted { get; private set; }
    public string PartName => CityLife.PartName(CityClock.Part);
    public int RegularsOut => Regulars.Count(r => r.Out);
    public float CalmFor { get; private set; } = 999f;

    readonly Random _rng = new(1234);
    MultiMeshInstance3D _bodies, _heads;
    Vector3[] _pos, _dest; float[] _speed;
    int _n;
    float _spawnT;
    DayPart _partWas;
    static readonly CapsuleMesh BodyMesh = new() { Radius = 0.26f, Height = 1.45f };
    static readonly SphereMesh HeadMesh = new() { Radius = 0.15f, Height = 0.3f };
    static readonly Dictionary<string, StandardMaterial3D> JobMats = new();

    public static DistrictLife Make(string districtId, Vector3 center)
    {
        CityData.Ensure();
        CityData.Districts.TryGetValue(districtId, out var data);
        return new DistrictLife { Name = "DistrictLife_" + districtId, DistrictId = districtId, Data = data ?? new CityData.District { Id = districtId }, Center = center };
    }

    public static string KindOf(string job) => job switch
    {
        "guard" => "guard",
        "dock_porter" or "crane_worker" or "smith" or "fence" or "carter" or "stable_hand" => "tough",
        _ => "ordinary",
    };

    public override void _Ready()
    {
        BuildSpots();
        int count = Mathf.Clamp(Mathf.RoundToInt(Data.RegularsMin * CityTuning.CityRegularsShare), Data.Jobs.Count > 0 ? 1 : 0, CityTuning.CityRegularsCap);
        for (int i = 0; i < count && Data.Jobs.Count > 0; i++)
        {
            var job = Data.Jobs[i % Data.Jobs.Count];
            var r = new Regular { Job = job, Kind = KindOf(job), Jitter = new Vector3((float)_rng.NextDouble() * 3f - 1.5f, 0f, (float)_rng.NextDouble() * 3f - 1.5f) };
            r.Body = MakeBody(job, i);
            AddChild(r.Body);
            Regulars.Add(r);
            // start where the schedule says, already in place
            string tag = Data.PlaceOf(job, PartName);
            r.Out = tag != "home";
            r.Doing = tag;
            r.Body.Visible = r.Out;
            r.Body.GlobalPosition = r.Out ? SpotFor(tag, i) + r.Jitter : Door(i);
        }
        BuildCrowd();
        _partWas = CityClock.Part;
    }

    // ---------------------------------------------------------------- places
    /// <summary>Hand layout for the plaza (offsets from its centre), kept clear of the dais and the RingFolk spots.</summary>
    public static readonly Dictionary<string, Vector3[]> RingLayout = new()
    {
        ["lamps"] = new Vector3[] { new(-11, 0, 13), new(9, 0, 13), new(-2, 0, 28) },
        ["stall"] = new Vector3[] { new(-15, 0, 19), new(13, 0, 21), new(-16, 0, 15) },
        ["square"] = new Vector3[] { new(-2, 0, 17), new(5, 0, 11), new(-6, 0, 22) },
        ["tavern"] = new Vector3[] { new(17, 0, 26), new(15, 0, 28) },
        ["bakery"] = new Vector3[] { new(11, 0, 23) },
        ["street"] = new Vector3[] { new(-7, 0, 11), new(3, 0, 15), new(9, 0, 18) },
        ["route"] = new Vector3[] { new(15, 0, 8), new(-15, 0, 9), new(-5, 0, 27), new(6, 0, 30) },
        ["home"] = new Vector3[] { new(-19, 0, 24), new(19, 0, 14), new(-17, 0, 6), new(18, 0, 31) },
        ["edge"] = new Vector3[] { new(-21, 0, 4), new(21, 0, 4), new(-21, 0, 29), new(21, 0, 29), new(0, 0, 35), new(-10, 0, 33), new(10, 0, 33) },
    };

    void BuildSpots()
    {
        Spots.Clear();
        if (IsInsideTree())
            foreach (var n in GetTree().GetNodesInGroup(SpotGroup).OfType<Node3D>())
            {
                string tag = n.HasMeta("tag") ? n.GetMeta("tag").AsString() : n.Name.ToString().Split('_')[0];
                if (!Spots.TryGetValue(tag, out var l)) Spots[tag] = l = new();
                l.Add(n.GlobalPosition);
            }
        if (Spots.Count > 0) return;
        if (DistrictId == "lumen_ring")
        {
            foreach (var (tag, pts) in RingLayout) Spots[tag] = pts.Select(p => Center + p).ToList();
            return;
        }
        // No scene yet: a ring of places around the centre, one direction per tag, doors and edges on the outside.
        var tags = Data.Schedules.Values.SelectMany(s => s.Values).Where(t => t != "home").Distinct().OrderBy(t => t).ToList();
        for (int i = 0; i < tags.Count; i++)
        {
            float a = Mathf.Tau * i / Mathf.Max(1, tags.Count);
            var at = Center + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * CityTuning.CityRingSpotRadius;
            Spots[tags[i]] = new() { at, at + new Vector3(2.5f, 0, 1.5f) };
        }
        Spots["home"] = Enumerable.Range(0, 4).Select(i => Center + new Vector3(Mathf.Cos(i * 1.6f + 0.8f), 0, Mathf.Sin(i * 1.6f + 0.8f)) * (CityTuning.CityRingSpotRadius + 6f)).ToList();
        Spots["edge"] = Enumerable.Range(0, 6).Select(i => Center + new Vector3(Mathf.Cos(i * Mathf.Tau / 6f), 0, Mathf.Sin(i * Mathf.Tau / 6f)) * (CityTuning.CityRingSpotRadius + 10f)).ToList();
    }

    /// <summary>A place for this tag. A tag with no spot falls back to the street, then the centre.</summary>
    public Vector3 SpotFor(string tag, int who)
    {
        if (!Spots.TryGetValue(tag, out var l) || l.Count == 0) Spots.TryGetValue("street", out l);
        if (l == null || l.Count == 0) Spots.TryGetValue("square", out l);
        return l == null || l.Count == 0 ? Center : l[who % l.Count];
    }

    Vector3 Door(int who) => SpotFor("home", who);
    Vector3 NearestDoor(Vector3 from) =>
        Spots.TryGetValue("home", out var l) && l.Count > 0 ? l.OrderBy(p => p.DistanceSquaredTo(from)).First() : Center;

    Node3D MakeBody(string job, int i)
    {
        if (!JobMats.TryGetValue(job, out var mat))
        {
            uint h = (uint)job.GetHashCode();
            JobMats[job] = mat = new StandardMaterial3D { AlbedoColor = Color.FromHsv((h % 360) / 360f, 0.35f, 0.55f) };
        }
        var b = new Node3D { Name = $"Regular{i}_{job}" };
        b.AddChild(new MeshInstance3D { Mesh = BodyMesh, MaterialOverride = mat, Position = new Vector3(0, 0.73f, 0) });
        b.AddChild(new MeshInstance3D { Mesh = HeadMesh, MaterialOverride = Skin, Position = new Vector3(0, 1.6f, 0) });
        return b;
    }
    static readonly StandardMaterial3D Skin = new() { AlbedoColor = new Color("#C9A184") };

    // ---------------------------------------------------------------- passers-by
    void BuildCrowd()
    {
        int max = CityTuning.CityPassersMax;
        _pos = new Vector3[max]; _dest = new Vector3[max]; _speed = new float[max];
        var vc = new StandardMaterial3D { VertexColorUseAsAlbedo = true };
        _bodies = MakeMulti("Passers", BodyMesh, vc, max, true);
        _heads = MakeMulti("PasserHeads", HeadMesh, Skin, max, false);
    }

    MultiMeshInstance3D MakeMulti(string name, Mesh mesh, Material mat, int max, bool colors)
    {
        var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = colors, Mesh = mesh, InstanceCount = max, VisibleInstanceCount = 0 };
        if (colors)
            for (int i = 0; i < max; i++) mm.SetInstanceColor(i, Color.FromHsv((float)_rng.NextDouble(), 0.3f, 0.35f + (float)_rng.NextDouble() * 0.3f));
        var mi = new MultiMeshInstance3D { Name = name, Multimesh = mm, MaterialOverride = mat, TopLevel = true };
        AddChild(mi);
        return mi;
    }

    Vector3 Edge(int i) => SpotFor("edge", i);

    /// <summary>How many passers-by the street wants right now.</summary>
    public int Wanted(int act)
    {
        float k = Data.Passers(PartName);
        var w = Weather.Active ? Weather.Now : WeatherKind.Clear;
        string wk = w == WeatherKind.Clear ? "" : Weather.Word(w);
        if (wk != "" && CityData.CrowdRules.WeatherDensity.TryGetValue(wk, out var wd)) k *= wd;
        k *= CityCalendar.CrowdMult(DistrictId, act);
        k *= CrowdAlarm.DensityAt(Alarm?.Level ?? 0);
        k *= CityLife.CrowdCut();
        k *= 1f + Remiris.Systems.CityWorks.DistrictStage(DistrictId) * Remiris.Shared.Constants.DistrictCrowdPerStage;   // 12/30: people come back with the houses
        return Mathf.Clamp(Mathf.RoundToInt(CityTuning.CityPassersBase * k), 0, CityTuning.CityPassersMax);
    }

    void Spawn()
    {
        int a = _rng.Next(1000), b = a + 1 + _rng.Next(5);
        _pos[_n] = Edge(a) + new Vector3((float)_rng.NextDouble() * 2f - 1f, 0, (float)_rng.NextDouble() * 2f - 1f);
        _dest[_n] = Edge(b);
        _speed[_n] = CityTuning.CityWalkSpeed * (0.85f + (float)_rng.NextDouble() * 0.35f);
        _n++;
    }

    void Remove(int i) { _n--; _pos[i] = _pos[_n]; _dest[i] = _dest[_n]; _speed[i] = _speed[_n]; }

    void StepCrowd(float d, int act)
    {
        PassersWanted = Wanted(act);
        int level = Alarm?.Level ?? 0;
        var src = Alarm?.Source ?? Center;
        _spawnT -= d;
        if (_n < PassersWanted && _spawnT <= 0f && level < CrowdAlarm.Afraid) { Spawn(); _spawnT = CityTuning.CitySpawnGap; }
        for (int i = _n - 1; i >= 0; i--)
        {
            float speed = _speed[i];
            if (level >= CrowdAlarm.Afraid)
            {   // away from the scare, out by the edge furthest from it
                _dest[i] = Spots.TryGetValue("edge", out var edges) && edges.Count > 0 ? edges.OrderByDescending(p => p.DistanceSquaredTo(src)).First() : _dest[i];
                speed *= CityTuning.CityRunMult;
            }
            var to = _dest[i] - _pos[i]; to.Y = 0f;
            float len = to.Length();
            if (len < 0.5f)
            {   // arrived: leave if the street has too many, else turn around for another walk
                if (_n > PassersWanted || level >= CrowdAlarm.Afraid) { Remove(i); continue; }
                _dest[i] = Edge(_rng.Next(1000));
                continue;
            }
            _pos[i] += to / len * Mathf.Min(len, speed * d);
        }
        var bm = _bodies.Multimesh; var hm = _heads.Multimesh;
        bm.VisibleInstanceCount = hm.VisibleInstanceCount = _n;
        for (int i = 0; i < _n; i++)
        {
            var to = _dest[i] - _pos[i]; to.Y = 0f;
            var basis = to.LengthSquared() > 0.01f ? Basis.LookingAt(to.Normalized(), Vector3.Up) : Basis.Identity;
            bm.SetInstanceTransform(i, new Transform3D(basis, _pos[i] + new Vector3(0, 0.73f, 0)));
            hm.SetInstanceTransform(i, new Transform3D(basis, _pos[i] + new Vector3(0, 1.6f, 0)));
        }
    }

    // ---------------------------------------------------------------- regulars
    void StepRegulars(float d)
    {
        int level = Alarm?.Level ?? 0;
        CalmFor = level == CrowdAlarm.Calm ? CalmFor + d : 0f;
        var src = Alarm?.Source ?? Center;
        for (int i = 0; i < Regulars.Count; i++)
        {
            var r = Regulars[i];
            string react = CrowdAlarm.ReactionAt(r.Kind, level);
            float speed = CityTuning.CityWalkSpeed;
            bool faceSource = false;
            switch (react)
            {
                case "hide_or_run" or "flee_home_or_guard" or "grab_and_go" or "join_or_leave_by_standing":
                    if (!r.Out) continue;
                    r.Doing = "fleeing"; r.Goal = NearestDoor(r.Body.GlobalPosition); speed *= CityTuning.CityRunMult;
                    break;
                case "halt_and_come" or "form_line_call_help":
                    if (!r.Out) { r.Out = true; r.Body.Visible = true; r.Body.GlobalPosition = NearestDoor(src); }
                    float ang = i * 1.3f;
                    r.Doing = "answering"; r.Goal = src + new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)) * 3f; speed *= CityTuning.CityRunMult;
                    break;
                case "stare_step_aside" or "watch_hand_on_hilt" or "square_up":
                    if (!r.Out) continue;
                    r.Doing = react; faceSource = true;
                    break;
                default:
                    string tag = Data.PlaceOf(r.Job, PartName);
                    if (tag == "home")
                    {
                        if (!r.Out) continue;
                        r.Doing = "going home"; r.Goal = Door(i);
                    }
                    else
                    {
                        if (!r.Out)
                        {   // after a scare people wait a while before coming back out
                            if (CalmFor < CityData.CrowdRules.StreetFightReturn && r.Doing == "hiding") continue;
                            r.Out = true; r.Body.Visible = true; r.Body.GlobalPosition = Door(i);
                        }
                        r.Doing = tag; r.Goal = SpotFor(tag, i) + r.Jitter;
                    }
                    break;
            }
            if (faceSource)
            {
                var look = src - r.Body.GlobalPosition; look.Y = 0f;
                if (look.LengthSquared() > 0.04f) r.Body.LookAt(r.Body.GlobalPosition + look.Normalized(), Vector3.Up);
                continue;
            }
            var to = r.Goal - r.Body.GlobalPosition; to.Y = 0f;
            float len = to.Length();
            if (len < 0.2f)
            {
                if (r.Doing is "going home" or "fleeing") { r.Out = false; r.Body.Visible = false; r.Doing = r.Doing == "fleeing" ? "hiding" : "home"; }
                continue;
            }
            r.Body.GlobalPosition += to / len * Mathf.Min(len, speed * d);
            r.Body.LookAt(r.Body.GlobalPosition + to / len, Vector3.Up);
        }
    }

    /// <summary>One slice of city time. CityLife calls this every frame; tests call it directly.</summary>
    public void Step(float d, int act)
    {
        var part = CityClock.Part;
        if (part != _partWas)
        {
            _partWas = part;
            foreach (var m in CityData.CrowdRules.Moments.Where(m => m.part == PartName))
            {
                Moments[m.id] = Moments.GetValueOrDefault(m.id) + 1;
                Moment?.Invoke(m.id);
            }
        }
        StepRegulars(d);
        StepCrowd(d, act);
    }

    /// <summary>Tests and screenshots: walk everyone straight to where they are going.</summary>
    public void Settle(int act, float seconds = 60f)
    {
        for (float t = 0f; t < seconds; t += 0.25f) Step(0.25f, act);
    }

    /// <summary>The night Cult encounter for this district now, picked by weight, or null (spawning is the game thread's).</summary>
    public CityData.Encounter PickEncounter(int act, string part, Random rng = null)
    {
        var ok = Data.Encounters.Where(e => act >= e.ActMin && act <= e.ActMax && (e.DayParts.Count == 0 || e.DayParts.Contains(part))).ToList();
        if (ok.Count == 0) return null;
        float roll = (float)(rng ?? _rng).NextDouble() * ok.Sum(e => e.Weight);
        foreach (var e in ok) { roll -= e.Weight; if (roll <= 0f) return e; }
        return ok[^1];
    }
}
