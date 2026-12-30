using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.AI;
using Remiris.Characters;
using Remiris.Core;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Story;
using Remiris.World;

namespace Remiris.Levels;

/// <summary>12/30, Chapter 3 [DRAFT - Claude]: the hill with the cold door, where the Shepherd keeps what he hasn't broken yet.
///   Ice       a barrier of kind "ice": it goes by hand (slow, quiet), by a blade (loud) or by any heat.
///   Sleepers  beasts the cold keeps asleep behind their ice. When the ice goes the beast wakes, and it goes for whoever is
///             nearest. A stolen beast goes for the Cult as well: only the corruption keeps beasts off cultists (Oriid 12/04), and
///             these haven't been turned yet. One that is ("turned", a chalk mark on its pen) wants only the player.
///             Frost puts an awake one back to sleep.
///   Braziers  the keepers' warmth. Put out by hand, it brings the nearest calm keeper over to light it again. Tipped over with a
///             blade, its coals melt the ice of the pen beside it a few seconds later, and nobody lights it again.
///   Captive   somebody tied up at the goal; cut loose, they follow the player out along the way the player walks.
/// Numbers: Constants Cold*. Tests: tag cold.</summary>
public partial class BreakIn
{
    public sealed class SleeperDef { public string Id = "", Door = "", Def = "", Tribe = ""; public Vector3 At, Out; public bool Turned; }
    public sealed class BrazierDef { public Vector3 At; public string Melts = ""; }
    public sealed class Sleeper { public SleeperDef Def; public EnemyAI Body; public bool Awake; public string How = ""; public int Slept; internal float OutT, Hp; }
    public sealed class Brazier
    {
        public BrazierDef Def; public bool Lit = true, Tipped; public EnemyAI Coming; public int Relit;
        internal float Held, Dark, By, Melt; internal Node3D Fire; internal OmniLight3D Light;
    }

    static void LoadCold(JsonElement p, Data d)
    {
        string S(JsonElement e, string k) => e.TryGetProperty(k, out var v) ? v.GetString() ?? "" : "";
        d.Hill = p.TryGetProperty("look", out var lk) && lk.TryGetProperty("hill", out var h) && h.ValueKind == JsonValueKind.True;
        d.Captive = p.TryGetProperty("captive", out var c) && c.ValueKind == JsonValueKind.True;
        if (p.TryGetProperty("sleepers", out var sl)) foreach (var s in sl.EnumerateArray())
            d.Sleepers.Add(new SleeperDef { Id = S(s, "id"), Door = S(s, "door"), Def = S(s, "def"), Tribe = S(s, "tribe"), At = V3(s.GetProperty("at")), Out = V3(s.GetProperty("out")), Turned = s.TryGetProperty("turned", out var t) && t.ValueKind == JsonValueKind.True });
        if (p.TryGetProperty("braziers", out var br)) foreach (var b in br.EnumerateArray()) d.Braziers.Add(new BrazierDef { At = V3(b.GetProperty("at")), Melts = S(b, "melts") });
    }

    public readonly List<Sleeper> Sleepers = new();
    public readonly List<Brazier> Braziers = new();
    /// <summary>The one the player came for, once they are on their feet.</summary>
    public Node3D Captive { get; private set; }
    HumanRig _captiveRig; readonly List<Vector3> _trail = new();
    bool _toldCold;

    static bool IsSleeper(EnemyAI e) => IsInstanceValid(e) && e.HasMeta("sleeper");

    // ------------------------------------------------------------------ how it looks
    void RaiseCold()
    {
        foreach (var bd in D.Braziers)
        {
            var b = new Brazier { Def = bd };
            var stand = new StaticBody3D { Name = "Brazier", Position = bd.At }; AddChild(stand);
            stand.AddChild(new CollisionShape3D { Shape = new CylinderShape3D { Radius = 0.35f, Height = 0.9f }, Position = Vector3.Up * 0.45f });
            stand.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.42f, BottomRadius = 0.2f, Height = 0.9f, RadialSegments = 8, Material = MatOf("grate") }, Position = Vector3.Up * 0.45f });
            b.Fire = new MeshInstance3D { Name = "Coals", Mesh = new SphereMesh { Radius = 0.34f, Height = 0.4f, RadialSegments = 8, Rings = 4, Material = new StandardMaterial3D { AlbedoColor = new Color("#7A2E14"), EmissionEnabled = true, Emission = new Color("#FF8A3C"), EmissionEnergyMultiplier = 2.2f } }, Position = Vector3.Up * 0.92f };
            stand.AddChild(b.Fire);
            b.Light = new OmniLight3D { Name = "Glow", LightColor = new Color("#FFB070"), LightEnergy = 1.6f, OmniRange = Constants.ColdBrazierLight, Position = Vector3.Up * 1.5f };
            b.Light.AddToGroup(StealthWorld.LightGroup); stand.AddChild(b.Light);
            Braziers.Add(b);
        }
        foreach (var s in D.Sleepers.Where(s => s.Turned))
        {   // the Shepherd marks the ones that are his
            var door = D.Barriers.First(b => b.Id == s.Door); bool alongX = door.Size.X > door.Size.Z;
            var off = alongX ? new Vector3(0f, 0f, Mathf.Sign(s.Out.Z - door.At.Z) * 0.2f) : new Vector3(Mathf.Sign(s.Out.X - door.At.X) * 0.2f, 0f, 0f);
            AddChild(new MeshInstance3D { Name = "Chalk", Mesh = new TorusMesh { InnerRadius = 0.5f, OuterRadius = 0.6f, Material = new StandardMaterial3D { AlbedoColor = new Color("#F2EEE2"), EmissionEnabled = true, Emission = new Color("#F2EEE2"), EmissionEnergyMultiplier = 0.35f } }, Position = door.At + off, Rotation = alongX ? new Vector3(Mathf.Pi * 0.5f, 0f, 0f) : new Vector3(0f, 0f, Mathf.Pi * 0.5f) });
        }
        if (!D.Hill) return;
        // snow on top and rock over the faces; the banks are shapes, because they are walked on
        var cuts = D.Shapes.Where(s => s.Cut && s.At.Y + s.Size.Y * 0.5f > D.Height + 0.05f).ToList();
        var snow = new List<Vector3>();
        for (float x = -D.Half.X + 1f; x < D.Half.X; x += 2f)
            for (float z = -D.Half.Y + 1f; z < D.Half.Y; z += 2f)
                if (!cuts.Any(c => Mathf.Abs(c.At.X - x) < c.Size.X * 0.5f + 1f && Mathf.Abs(c.At.Z - z) < c.Size.Z * 0.5f + 1f))
                    snow.Add(new Vector3(x, D.Height + 0.015f, z));
        var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = SnowTile, InstanceCount = snow.Count };
        for (int i = 0; i < snow.Count; i++) mm.SetInstanceTransform(i, new Transform3D(Basis.Identity, snow[i]));
        AddChild(new MultiMeshInstance3D { Name = "Snow", Multimesh = mm });
        // broken rock along the crest and against the bare faces, half sunk, so no straight wall shows. No bodies: they keep to the wall.
        var rng = new RandomNumberGenerator { Seed = 77 }; var rocks = new List<Transform3D>();
        void Rock(Vector3 at, float r) => rocks.Add(new Transform3D(Basis.FromEuler(new Vector3(rng.Randf() * 0.6f, rng.Randf() * Mathf.Tau, rng.Randf() * 0.6f)).Scaled(new Vector3(r * rng.RandfRange(0.9f, 1.3f), r * rng.RandfRange(0.6f, 1f), r)), at));
        void Face(Vector3 from, Vector3 to, Vector3 into, float openAt, float openHalf)
        {
            float len = from.DistanceTo(to);
            for (float t = 0f; t <= len; t += 0.65f)
            {
                var at = from.Lerp(to, t / len); bool open = Mathf.Abs(at.X - openAt) < openHalf;
                for (float y = open ? 3.6f : 0.1f; y < D.Height + 0.2f; y += 0.7f) Rock(at + into * rng.RandfRange(-0.05f, 0.1f) + Vector3.Up * (y + rng.RandfRange(-0.2f, 0.2f)), rng.RandfRange(0.45f, 0.62f));
            }
        }
        float hx = D.Half.X, hz = D.Half.Y;
        Face(new(-hx, 0f, -hz), new(hx, 0f, -hz), Vector3.Back, 0f, 2.5f);
        Face(new(-hx, 0f, hz), new(hx, 0f, hz), Vector3.Forward, -9.2f, 1.9f);
        foreach (int side in new[] { -1, 1 })
        {
            Face(new(side * hx, 0f, -hz), new(side * hx, 0f, -11.2f), Vector3.Left * side, 99f, 0f);
            Face(new(side * hx, 0f, 9.4f), new(side * hx, 0f, hz), Vector3.Left * side, 99f, 0f);
        }
        var rm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = RockMesh, InstanceCount = rocks.Count };
        for (int i = 0; i < rocks.Count; i++) rm.SetInstanceTransform(i, rocks[i]);
        AddChild(new MultiMeshInstance3D { Name = "Rocks", Multimesh = rm });
    }
    static SphereMesh _rockMesh; static SphereMesh RockMesh => _rockMesh ??= new SphereMesh { Radius = 1f, Height = 2f, RadialSegments = 7, Rings = 4, Material = Rough("#5C6066", "#3E4247") };

    /// <summary>The hill's own stuff: bare rock inside and out, snow on the banks, hides on the racks. The city's bricks have no place in it.</summary>
    static Material HillMat(Shape s) => s.From != null || s.Mat == "rock" && Mathf.Abs(s.At.X) > 13f ? Rough("#DCE2E6", "#B4BEC8") : s.Mat switch { "cloth" => Rough("#7A6650", "#5A4A3A"), "timber" => Rough("#6B4F35", "#4E3A28"), _ => Rough("#62666B", "#3E4247") };
    static readonly Dictionary<string, StandardMaterial3D> _rough = new();
    internal static StandardMaterial3D Rough(string light, string dark)
    {
        if (_rough.TryGetValue(light + dark, out var m)) return m;
        var ramp = new Gradient(); ramp.SetColor(0, new Color(dark)); ramp.SetColor(1, new Color(light));
        return _rough[light + dark] = new StandardMaterial3D
        {
            AlbedoTexture = new NoiseTexture2D { Width = 256, Height = 256, Seamless = true, ColorRamp = ramp, Noise = new FastNoiseLite { Seed = 5, Frequency = 0.02f, FractalOctaves = 4 } },
            Uv1Triplanar = true, Uv1WorldTriplanar = true, Uv1Scale = Vector3.One * 0.22f, Roughness = 0.95f,
        };
    }
    static BoxMesh _snow; static BoxMesh SnowTile => _snow ??= new BoxMesh { Size = new Vector3(2f, 0.03f, 2f), Material = Rough("#DCE2E6", "#B4BEC8") };

    // ------------------------------------------------------------------ a visit
    void BeginCold()
    {
        _toldCold = false; _trail.Clear();
        foreach (var b in Braziers) { b.Tipped = false; b.Coming = null; b.Relit = 0; b.Held = b.Dark = b.By = b.Melt = 0f; Light(b, true); }
        foreach (var d in D.Sleepers)
        {
            // the tribe is read off the tag, the way the wilds spawn them
            var e = EnemyAI.Spawn(GetParent(), d.Def, W(d.At), 0f, new[] { W(d.At) }, d.Tribe.Length > 0 ? "eco:" + d.Tribe : "breakin");
            e.SetMeta("sleeper", d.Id); e.Unturned = !d.Turned;
            e.Asleep = true; e.Blind = true; e.Freeze_(true);
            Sleepers.Add(new Sleeper { Def = d, Body = e });
        }
        if (D.Captive)
        {
            Captive = new Node3D { Name = "Captive" }; AddChild(Captive);
            Captive.Position = D.Goal + new Vector3(0f, 0f, 0.9f); Captive.Rotation = Vector3.Zero;
            _captiveRig = HumanRig.MakeNpc(Captive, 1.68f, new HumanRig.Look { Shirt = new Color("#6E6A5C"), Pants = new Color("#4A4038") });
            _captiveRig.PoseOverlay = (r, _) => { if (Reached) return false; r.SetTarget(HumanRig.Joint.SpineX, -0.35f); r.SetTarget(HumanRig.Joint.HeadX, -0.35f); r.SetTarget(HumanRig.Joint.ElL, 1.4f); r.SetTarget(HumanRig.Joint.ElR, 1.4f); return true; };
        }
    }
    void EndCold(bool all)
    {
        foreach (var s in Sleepers) if (IsInstanceValid(s.Body) && (all || !s.Awake || !Hunts(s.Body))) { Foes.Remove(s.Body); s.Body.QueueFree(); }
        Sleepers.Clear();
        if (IsInstanceValid(Captive)) Captive.QueueFree();
        Captive = null; _captiveRig = null;
    }

    void Light(Brazier b, bool on) { b.Lit = on; b.Fire.Visible = on; b.Light.Visible = on; }

    /// <summary>One slice of the cold's rules. Returns the prompt they want shown, or "".</summary>
    string ColdTick(float d, Vector3 l, bool use)
    {
        if (D.Sleepers.Count == 0 && D.Braziers.Count == 0 && !D.Captive) return "";
        string prompt = "";
        if (Inside && !_toldCold) { _toldCold = true; Tell?.Invoke(StoryDraft.ColdInside); }

        foreach (var b in Braziers)
        {
            if (b.Melt > 0f && (b.Melt -= d) <= 0f && Barriers.FirstOrDefault(x => x.Def.Id == b.Def.Melts) is { Open: false } ice) OpenBarrier(ice, "heat");
            if (b.Tipped) continue;
            bool near = (l - b.Def.At).Length() < Constants.ColdBrazierReach;
            if (b.Lit)
            {
                if (near && Blade)
                {
                    b.Tipped = true; Light(b, false); b.Melt = b.Def.Melts.Length > 0 ? Constants.ColdMeltSeconds : 0f;
                    WorldNoise.Emit(GetTree(), W(b.Def.At), Constants.BreakInBarrierNoise, "breakin");
                    Tell?.Invoke(b.Melt > 0f ? StoryDraft.BrazierTipped : StoryDraft.BrazierSpilt);
                    continue;
                }
                b.Held = near && use ? b.Held + d : 0f;
                if (b.Held >= Constants.ColdSmotherHold) { b.Held = 0f; b.Dark = 0f; b.By = 0f; Light(b, false); Tell?.Invoke(StoryDraft.BrazierOut); }
                else if (near) prompt = $"{Remiris.UI.Keys.Bracket(InputActions.Use)} {StoryDraft.BrazierSmother}";
                continue;
            }
            // dark: the nearest calm keeper feels it and comes to light it
            b.Dark += d;
            if (b.Coming != null && (!IsInstanceValid(b.Coming) || b.Coming.Health.IsDead || Hunts(b.Coming))) { b.Coming = null; b.Dark = 0f; }
            if (b.Coming == null && b.Dark > Constants.ColdNoticeSeconds)
            {
                b.Coming = Keepers.Where(e => !Hunts(e) && !Braziers.Any(o => o.Coming == e)).OrderBy(e => ToLocal(e.GlobalPosition).DistanceTo(b.Def.At)).FirstOrDefault();
                b.By = 0f; if (b.Coming != null) b.Coming.RunTo(W(b.Def.At));
            }
            if (b.Coming is { } k)
            {
                if (ToLocal(k.GlobalPosition).DistanceTo(b.Def.At) < Constants.ColdRelightReach) b.By += d;   // (it stands there on its errand)
                else if (k.Errand == null) k.RunTo(W(b.Def.At));
                if (b.By >= Constants.ColdRelightSeconds) { Light(b, true); b.Relit++; b.Coming = null; k.ReturnToPost(); }
            }
        }

        foreach (var s in Sleepers)
        {
            if (!IsInstanceValid(s.Body) || s.Body.Health.IsDead) continue;
            var host = StatusHost.FindOn(s.Body);
            if (!s.Awake)
            {
                if (s.Slept == 0) { if (Barriers.FirstOrDefault(b => b.Def.Id == s.Def.Door) is { Open: true } door) Wake(s, door.How); }
                else if (host != null && (host.Has(StatusIds.Heated) || host.Has(StatusIds.Smolder) || host.Has(StatusIds.Burn)) || s.Body.Health.Current < s.Hp) Wake(s, "warmed");
                continue;
            }
            if (s.OutT > 0f && ((s.OutT -= d) <= 0f || (ToLocal(s.Body.GlobalPosition) - s.Def.Out).Slide(Vector3.Up).Length() < 0.9f)) { s.OutT = 0f; s.Body.DropErrand(); }
            if (host != null && host.Has(StatusIds.Frozen)) Sleep(s);
        }

        if (Reached && IsInstanceValid(Captive)) Follow(d);
        return prompt;
    }

    /// <summary>The Cult's people on this visit who can still walk over to a brazier.</summary>
    IEnumerable<EnemyAI> Keepers => Foes.Where(e => IsInstanceValid(e) && !e.Health.IsDead && !IsSleeper(e) && !e.HasMeta("spotter"));

    void Wake(Sleeper s, string how)
    {
        s.Awake = true; s.How = how;
        s.Body.Asleep = false; s.Body.Freeze_(false); s.Body.Blind = false; s.Body.Target = P;
        s.Body.SnapLeash();
        if (!Foes.Contains(s.Body)) Foes.Add(s.Body);
        if (s.Slept == 0) { s.Body.RunTo(W(s.Def.Out)); s.OutT = 3f; }   // out by the open front first
        foreach (var e in Keepers) if (!Hunts(e)) e.LookFor(W(s.Def.Out));
        Tell?.Invoke(s.Def.Turned ? StoryDraft.SleeperTurned : StoryDraft.SleeperWoke);
    }
    void Sleep(Sleeper s)
    {
        s.Awake = false; s.Slept++; s.Hp = s.Body.Health.Current;
        s.Body.DropErrand(); s.Body.Asleep = true; s.Body.Freeze_(true); s.Body.Blind = true;
        Foes.Remove(s.Body);
        Tell?.Invoke(StoryDraft.SleeperDown);
    }

    void Follow(float d)
    {
        if (_trail.Count == 0 || _trail[^1].DistanceTo(P.GlobalPosition) > 0.6f) _trail.Add(P.GlobalPosition);
        float gap = Captive.GlobalPosition.DistanceTo(P.GlobalPosition);
        if (gap < Constants.ColdFollowGap) return;
        float left = Mathf.Min(Constants.ColdFollowSpeed * (gap > 8f ? 1.6f : 1f), 9f) * d;
        while (left > 0f && _trail.Count > 0)
        {
            var to = _trail[0] - Captive.GlobalPosition; float n = to.Length();
            if (n > 0.05f && to.Slide(Vector3.Up).Length() > 0.02f) Captive.GlobalRotation = new Vector3(0f, Mathf.LerpAngle(Captive.GlobalRotation.Y, Mathf.Atan2(-to.X, -to.Z), Mathf.Min(1f, 10f * d)), 0f);
            if (n <= left) { Captive.GlobalPosition = _trail[0]; left -= n; _trail.RemoveAt(0); }
            else { Captive.GlobalPosition += to / n * left; left = 0f; }
        }
    }
}
