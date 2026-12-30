using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Art;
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
/// 12/30: both are drawn as real townsfolk by Art/StreetCrowd (one draw per person-kind); --peg-crowd or --old-folk
/// brings the plain capsules back.</summary>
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
        public StreetCrowd.Walker Walker;
        internal Vector3 Was, WayTo; internal int WayRead = -1, Leg; internal List<Vector3> Path;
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
    /// <summary>Where the passers-by are (tests).</summary>
    public IEnumerable<Vector3> PasserSpots => _pos.Take(_n);
    public string PartName => CityLife.PartName(CityClock.Part);
    public int RegularsOut => Regulars.Count(r => r.Out);
    public float CalmFor { get; private set; } = 999f;

    readonly Random _rng = new(1234), _looks = new(77);   // looks have their own dice, so who walks where never depends on them
    MultiMeshInstance3D _bodies, _heads;
    Vector3[] _pos, _dest; float[] _speed;
    StreetCrowd.Walker[] _who;
    /// <summary>The street's people as drawn (null: the capsules).</summary>
    public StreetCrowd Crowd { get; private set; }
    readonly List<StreetCrowd.Kind> _passerKinds = new();
    /// <summary>12/30: the player the street fills round (set by CityLife). Null in a bare test: people walk the layout's spots.</summary>
    public Func<Node3D> Near;
    public StreetGrid Grid { get; } = new();
    List<Vector3>[] _route; int[] _leg; bool[] _ran;
    bool Roaming => Crowd != null && Grid.Ready;
    Vector3 _eye;
    /// <summary>People come and go no nearer than this to the player.</summary>
    const float ComeAndGo = 30f;   // PROTOTYPE m
    /// <summary>How far round the player the walkers keep to: a square is a hundred metres across, and they would be lost in it.</summary>
    const float Reach = 44f;       // PROTOTYPE m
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

    /// <summary>Trades seen passing through any street, beside the district's own.</summary>
    static readonly string[] Through = { "clerk", "stall_keeper", "house_servant", "carter", "gardener", "scholar", "dock_porter", "smith" };

    void PickPeople(int regulars)
    {
        if (!StreetCrowd.On) return;
        var kinds = new List<StreetCrowd.Kind>();
        // the regulars, then people of the district's trades and others passing through, for the walkers
        for (int i = 0; i < Math.Min(regulars, 8); i++) kinds.Add(RegularKind(i));   // the second of a trade is somebody else
        kinds = kinds.Distinct().ToList();
        var walk = Data.Jobs.Distinct().Where(j => ClassWalks(j)).ToList();
        int more = Math.Max(4, StreetCrowd.KindsMax - kinds.Count), own = Math.Min(walk.Count, (more + 1) / 2);
        for (int i = 0; i < own; i++) _passerKinds.Add(StreetCrowd.KindFor(walk[i], DistrictId, 2 + i % 4));
        foreach (var job in Through.Where(j => !Data.Jobs.Contains(j)).Take(more - own)) _passerKinds.Add(StreetCrowd.KindFor(job, DistrictId, _passerKinds.Count));
        kinds.AddRange(_passerKinds);
        Crowd = StreetCrowd.Make(kinds, CityTuning.CityPassersMax + CityTuning.CityRegularsCap);
        // the regulars who also look like walkers fill the street out
        _passerKinds.AddRange(Crowd.Kinds.Where(k => ClassWalks(k.Job) && !_passerKinds.Contains(k)).ToList());
        _passerKinds.RemoveAll(k => !Crowd.Kinds.Contains(k));
        AddChild(Crowd);
    }
    StreetCrowd.Kind RegularKind(int i) => StreetCrowd.KindFor(Data.Jobs[i % Data.Jobs.Count], DistrictId, i / Data.Jobs.Count);
    /// <summary>Trades that stroll by. A guard, a beggar or a musician in the street is there for a reason.</summary>
    static bool ClassWalks(string job) => job is not ("guard" or "beggar" or "busker" or "flame" or "rabbit_folk_listener" or "fence");

    public override void _Ready()
    {
        BuildSpots();
        int count = Mathf.Clamp(Mathf.RoundToInt(Data.RegularsMin * CityTuning.CityRegularsShare), Data.Jobs.Count > 0 ? 1 : 0, CityTuning.CityRegularsCap);
        PickPeople(count);
        for (int i = 0; i < count && Data.Jobs.Count > 0; i++)
        {
            var job = Data.Jobs[i % Data.Jobs.Count];
            var r = new Regular { Job = job, Kind = KindOf(job), Jitter = new Vector3((float)_rng.NextDouble() * 3f - 1.5f, 0f, (float)_rng.NextDouble() * 3f - 1.5f) };
            r.Body = Crowd != null ? new Node3D { Name = $"Regular{i}_{job}" } : MakeBody(job, i);
            if (Crowd != null) r.Walker = StreetCrowd.Person(RegularKind(i % 8), _looks);
            AddChild(r.Body);
            Regulars.Add(r);
            // start where the schedule says, already in place
            string tag = Data.PlaceOf(job, PartName);
            r.Out = tag != "home";
            r.Doing = tag;
            r.Body.Visible = r.Out;
            r.Body.GlobalPosition = r.Out ? SpotFor(tag, i) + r.Jitter : Door(i);
            r.Was = r.Body.GlobalPosition;
            var face = Center - r.Was; face.Y = 0f;   // standing people look into the square
            if (r.Out && face.LengthSquared() > 1f) r.Body.LookAt(r.Was + face.Normalized(), Vector3.Up);
        }
        BuildCrowd();
        _partWas = CityClock.Part;
    }

    // ---------------------------------------------------------------- places
    /// <summary>Hand layout for the plaza (offsets from its centre; 12/30: behind the real stalls, at the terrace doors, in the
    /// six gates). A place that something stands on is moved to the open ground beside it (StreetGrid).</summary>
    public static readonly Dictionary<string, Vector3[]> RingLayout = new()
    {
        ["lamps"] = new Vector3[] { new(-11, 0, 13), new(12, 0, 13), new(-2, 0, 28) },
        ["stall"] = new Vector3[] { new(-37, 0, 5.2f), new(-21, 0, 31.2f), new(9.1f, 0, 36.5f), new(27f, 0, 26) },
        ["square"] = new Vector3[] { new(-6, 0, 15), new(8, 0, 12), new(-10, 0, 21) },
        ["tavern"] = new Vector3[] { new(34, 0, 30), new(32, 0, 31.5f) },
        ["bakery"] = new Vector3[] { new(18.9f, 0, 32.8f) },
        ["street"] = new Vector3[] { new(-12, 0, 10), new(12, 0, 17), new(27, 0, 12) },
        ["route"] = new Vector3[] { new(27, 0, 8), new(-27, 0, 9), new(-5, 0, 30), new(6, 0, 39), new(-25, 0, -10), new(24, 0, -12) },
        ["home"] = new Vector3[] { new(-45.5f, 0, 10), new(45.5f, 0, 10), new(-30, 0, 34.5f), new(16, 0, 43), new(30, 0, -34.5f), new(-16, 0, -43) },
        ["edge"] = new Vector3[] { new(0, 0, -47), new(40.5f, 0, -23.5f), new(42.5f, 0, 20), new(0, 0, 47), new(-40.5f, 0, 23.5f), new(-44, 0, -16) },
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
        _who = new StreetCrowd.Walker[max]; _route = new List<Vector3>[max]; _leg = new int[max]; _ran = new bool[max];
        if (Crowd != null) return;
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
        _route[_n] = null; _leg[_n] = 0; _ran[_n] = false;
        Vector3? here = null;
        if (Roaming)
        {   // a street that has just come alive already has people in it; later ones step in from further off
            float min = _filled ? ComeAndGo : 5f;
            here = Closer(Grid.Somewhere(_rng, _eye, min, Reach), Grid.Somewhere(_rng, _eye, min, Reach));
            if (here == null) return;
        }
        _pos[_n] = Edge(a) + new Vector3((float)_rng.NextDouble() * 2f - 1f, 0, (float)_rng.NextDouble() * 2f - 1f);
        _dest[_n] = Edge(b);
        if (here is { } h) { _pos[_n] = h; Send(_n); }
        _speed[_n] = CityTuning.CityWalkSpeed * (0.85f + (float)_rng.NextDouble() * 0.35f);
        if (_passerKinds.Count > 0)
        {
            _who[_n] = StreetCrowd.Person(_passerKinds[_looks.Next(_passerKinds.Count)], _looks);
            if (Roaming) _speed[_n] *= 0.86f;   // PROTOTYPE: people out for a walk
            _speed[_n] *= Mathf.Clamp(_who[_n].Kind.Person.Speed / 1.4f, 0.7f, 1.25f);   // the old and the heavy take their time
        }
        _n++;
    }

    void Remove(int i) { _n--; _pos[i] = _pos[_n]; _dest[i] = _dest[_n]; _speed[i] = _speed[_n]; _who[i] = _who[_n]; _route[i] = _route[_n]; _leg[i] = _leg[_n]; _ran[i] = _ran[_n]; }

    bool _filled; int _fill; Vector3 _eyeWas;
    /// <summary>Of two places, more often the one nearer the player: the street is fullest where it is seen.</summary>
    Vector3? Closer(Vector3? a, Vector3? b) =>
        a is { } x && b is { } y ? (x.DistanceSquaredTo(_eye) < y.DistanceSquaredTo(_eye)) == (_rng.NextDouble() < 0.8) ? a : b : a ?? b;
    /// <summary>A new walk: somewhere a fair way off, by a way that goes round things.</summary>
    void Send(int i, Vector3? awayFrom = null)
    {
        _route[i] = null; _leg[i] = 0;
        Vector3? to = null;
        if (awayFrom is { } scare)
        {
            for (int t = 0; t < 6; t++) if (Grid.Somewhere(_rng, _pos[i], 14f, 80f) is { } p && (to == null || p.DistanceSquaredTo(scare) > to.Value.DistanceSquaredTo(scare))) to = p;
        }
        else for (int t = 0; t < 5 && (to == null || Flat(to.Value - _pos[i]).Length() < 14f); t++) to = Closer(Grid.Somewhere(_rng, _eye, 4f, Reach), Grid.Somewhere(_rng, _eye, 4f, Reach));
        if (to is { } goal && Grid.Path(_pos[i], goal) is { Count: > 0 } way) { _route[i] = way; _dest[i] = way[0]; }
        else _dest[i] = _pos[i];
    }

    void StepCrowd(float d, int act)
    {
        PassersWanted = Wanted(act);
        int level = Alarm?.Level ?? 0;
        var src = Alarm?.Source ?? Center;
        _spawnT -= d;
        if (Roaming)
        {
            if (Flat(_eye - _eyeWas).Length() > 15f && _fill > 0) { _fill = 0; _filled = false; }   // the player is suddenly somewhere else: a street is never found empty
            _eyeWas = _eye;
            if (_fill == 0) _n = 0;   // the first square is read: everyone starts from a real place in the street
            for (int t = 0; !_filled && t < 5 && _n < PassersWanted; t++) Spawn();   // a few a frame: each works out a way
            if (_fill++ > PassersWanted / 3 || _n >= PassersWanted) _filled = true;
        }
        if (_n < PassersWanted && _spawnT <= 0f && level < CrowdAlarm.Afraid) { Spawn(); _spawnT = CityTuning.CitySpawnGap / (1f + (PassersWanted - _n) * 0.15f); }   // a thin street fills faster
        for (int i = _n - 1; i >= 0; i--)
        {
            float speed = _speed[i];
            if (Roaming)
            {
                if (!Roam(i, d, speed, level, src)) Remove(i);
                continue;
            }
            if (level >= CrowdAlarm.Afraid)
            {   // away from the scare, out by a near edge on the far side of it
                _dest[i] = Spots.TryGetValue("edge", out var edges) && edges.Count > 0 ? edges.OrderBy(p => p.DistanceTo(_pos[i]) - 0.6f * p.DistanceTo(src)).First() : _dest[i];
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
            float go = Mathf.Min(len, speed * d);
            _pos[i] += to / len * go;
            StreetCrowd.Advance(ref _who[i], d, d > 0f ? go / d : 0f, to);
        }
        if (Crowd != null) { for (int i = 0; i < _n; i++) Crowd.Put(_who[i], _pos[i]); return; }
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

    /// <summary>One passer-by's step on the real street. False = they have gone.</summary>
    bool Roam(int i, float d, float speed, int level, Vector3 src)
    {
        bool scared = level >= CrowdAlarm.Afraid;
        float off = Flat(_pos[i] - _eye).Length();
        if (off > 66f) return false;   // left behind: somebody else fills the street here
        if (scared && !_ran[i]) { _ran[i] = true; Send(i, src); } else if (!scared) _ran[i] = false;
        if (scared) speed *= CityTuning.CityRunMult * _who[i].Kind.Person.Quick;
        var to = Flat(_dest[i] - _pos[i]); float len = to.Length();
        if (len < 0.45f)
        {
            if (_route[i] != null && ++_leg[i] < _route[i].Count) _dest[i] = _route[i][_leg[i]];
            else
            {
                if ((scared || _n > PassersWanted) && off > ComeAndGo * (scared ? 0.6f : 1f)) return false;
                Send(i, scared ? src : null);
            }
            StreetCrowd.Advance(ref _who[i], d, _who[i].Move * speed * 0.5f, to);
            return true;
        }
        var go = to / len * Mathf.Min(len, speed * d);
        // give way: round the player, and past one another on the right
        var me = Flat(_pos[i] - _eye); float near = me.Length();
        if (near < 1.1f && near > 0.01f) go += me / near * (1.1f - near) * Mathf.Min(1f, 5f * d);
        for (int j = 0; j < _n; j++)
        {
            if (j == i) continue;
            var a = _pos[i] - _pos[j]; float q = a.X * a.X + a.Z * a.Z;
            if (q > 0.8f || q < 1e-5f || a.X * to.X + a.Z * to.Z > 0f) continue;   // only the one behind steps aside
            go += new Vector3(-to.Z, 0f, to.X) / len * (0.9f * d);
        }
        var next = _pos[i] + go;
        if (!Grid.Walkable(next) && Grid.Walkable(_pos[i])) next = _pos[i] + to / len * Mathf.Min(len, speed * d);
        next.Y = Mathf.MoveToward(_pos[i].Y, Grid.Ground(next), 2.5f * d);
        _pos[i] = next;
        StreetCrowd.Advance(ref _who[i], d, d > 0f ? go.Length() / d : 0f, to);
        return true;
    }
    static Vector3 Flat(Vector3 v) => v with { Y = 0f };

    /// <summary>The next point on a regular's way to their goal: round things where the street has been read.</summary>
    Vector3 Way(Regular r)
    {
        if (!Roaming || !Grid.Inside(r.Goal) || !Grid.Inside(r.Body.GlobalPosition)) return r.Goal;
        if (r.WayTo != r.Goal || r.WayRead != Grid.Reading)
        {
            r.WayTo = r.Goal; r.WayRead = Grid.Reading; r.Leg = 0;
            r.Path = Grid.Path(r.Body.GlobalPosition, r.Goal);
        }
        if (r.Path == null) return r.Goal;
        while (r.Leg < r.Path.Count - 1 && Flat(r.Path[r.Leg] - r.Body.GlobalPosition).Length() < 0.4f) r.Leg++;
        return r.Path[r.Leg];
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
            // a goal inside a wall or a fountain is the open ground beside it
            if (Roaming && Grid.Inside(r.Goal) && !Grid.Walkable(r.Goal) && Grid.Near(r.Goal, 8, r.Doing is "going home" or "fleeing") is { } open) r.Goal = open;
            var to = Way(r) - r.Body.GlobalPosition; to.Y = 0f;
            float len = to.Length();
            if (Flat(r.Goal - r.Body.GlobalPosition).Length() < (Roaming ? 0.8f : 0.2f)) len = 0f;
            if (len < 0.2f)
            {
                if (r.Doing is "going home" or "fleeing") { r.Out = false; r.Body.Visible = false; r.Doing = r.Doing == "fleeing" ? "hiding" : "home"; }
                continue;
            }
            r.Body.GlobalPosition += to / len * Mathf.Min(len, speed * d);
            if (Roaming) r.Body.GlobalPosition = r.Body.GlobalPosition with { Y = Mathf.MoveToward(r.Body.GlobalPosition.Y, Grid.Ground(r.Body.GlobalPosition), 2.5f * d) };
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
        Crowd?.Begin();
        if (Crowd != null && Near?.Invoke() is { } who && IsInstanceValid(who) && who.IsInsideTree())
        {
            _eye = who.GlobalPosition;
            Grid.Tick(GetWorld3D(), _eye);
        }
        StepRegulars(d);
        if (Crowd != null)
            foreach (var r in Regulars)
            {
                if (!r.Out) { r.Was = r.Body.GlobalPosition; continue; }
                var went = r.Body.GlobalPosition - r.Was; went.Y = 0f;
                r.Was = r.Body.GlobalPosition;
                float speed = d > 0f ? went.Length() / d : 0f;
                StreetCrowd.Advance(ref r.Walker, d, speed > 8f ? 0f : speed, -r.Body.GlobalBasis.Z);
                Crowd.Put(r.Walker, r.Body.GlobalPosition);
            }
        StepCrowd(d, act);
        Crowd?.End();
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
