using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Characters;
using Remiris.Core;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Story;
using Remiris.World;

namespace Remiris.Levels;

/// <summary>12/30 [DRAFT - Claude, PROTOTYPE numbers]: the Preview Chamber under the Crucible (talk a2_preview_scholar), a real room.
/// Four vents in a round wall let pack hunters and water in. Each vent holds a sign: warm, cold, push or pull. Four plates in
/// the floor load the same signs into the player's hands for a few seconds.
///
/// The firm rule is the plaque's: OPPOSITES OPEN. THE SAME THING TWICE CLOSES. So a vent given its own sign shuts, and one
/// given its opposite bursts wide. The far door is worked by two posts, and opens to a pair of opposites, but not while
/// deep water stands against it.
/// How a clever player breaks it:
///   the hands   a cast counts as a sign too (Pyre warm, Hoarfrost cold, Thrum push, Draw pull), from across the room.
///   the start   the water needs time to rise. A pair on the posts before it does, and the room is over.
///   the burst   an opposite is a bomb: whatever stands by that vent is hurt, and the player can choose when.
///   the last    a Warden is coming through the last open vent. Shut it before he is there and he never comes.
///   the water   it carries a charge like any water. The island in the middle is dry.
/// A pocket place like the Spine road (Story/CampaignChamber.cs). Local axes: the player comes in at +z, the far door is at -z.
/// Numbers: Constants Chamber*. Tests: tag chamber.</summary>
public partial class CrucibleChamber : Node3D
{
    public enum Sign { Warm, Cold, Push, Pull }
    public const float Radius = 13f, High = 8f, DoorHalf = 1.6f;
    public const string ScholarWho = "Scholar";
    public static readonly Vector3 StartAt = new(0f, 0f, 10f), TalkAt = new(0.8f, 0f, 9.2f), DoorAt = new(0f, 0f, -Radius);

    public sealed class Vent { public Sign Holds; public Vector3 At, In; public bool Shut, Burst; public float Next; public Node3D Lid; public StandardMaterial3D Mat; }
    public sealed class Plate { public Sign Gives; public Vector3 At; public float Load; public StandardMaterial3D Mat; }
    public sealed class Post { public Vector3 At; public Sign? Holds; public float Left; public StandardMaterial3D Mat; }

    public readonly List<Vent> Vents = new();
    public readonly List<Plate> Plates = new();
    public readonly List<Post> Posts = new();
    public readonly List<EnemyAI> Hunters = new();
    public EnemyAI Warden { get; private set; }
    public Node3D Scholar;
    public Sign? Carry { get; private set; }
    public float CarryLeft { get; private set; }
    public float Water { get; private set; }
    public bool Live { get; private set; }
    public bool DoorOpen { get; private set; }
    public bool Gone { get; private set; }
    public int Shut => Vents.Count(v => v.Shut);
    public int Bursts { get; private set; }
    public int CastSigns { get; private set; }
    public float Seconds { get; private set; }
    /// <summary>Seconds until the Warden steps out of the last vent; below 0 = not coming (yet).</summary>
    public float WardenIn { get; private set; } = -1f;
    public bool WardenDown => Warden != null && (!IsInstanceValid(Warden) || Warden.Health.IsDead);
    /// <summary>Out before the room had really started.</summary>
    public bool Quick => DoorOpen && _openShut <= 1;
    public Func<string, Vector3, string, EnemyAI> SpawnFoe;
    public Action<string> Tell, Prompt;
    public bool DebugUse, Still;

    PlayerController _p; int _openShut; bool _toldFlood, _toldDeep, _slowed, _hooked, _useWas; float _lastHp = -1f;
    MeshInstance3D _sheet, _orb; OmniLight3D _glow; StandardMaterial3D _orbMat; Node3D _leafL, _leafR; CollisionShape3D _doorShape;

    public static Sign Opposite(Sign s) => s switch { Sign.Warm => Sign.Cold, Sign.Cold => Sign.Warm, Sign.Push => Sign.Pull, _ => Sign.Push };
    public static Sign? SignOf(Polarity p) => p switch { Polarity.Thermal => Sign.Warm, Polarity.Kinetic => Sign.Cold, Polarity.Resonant => Sign.Push, Polarity.Gravitational => Sign.Pull, _ => null };
    static readonly Color[] Tints = { new("#FF9A4A"), new("#9ADCFF"), new("#F2D060"), new("#B58AF0") };
    public static Color Tint(Sign s) => Tints[(int)s];

    public static CrucibleChamber Raise(Node parent, Vector3 at, PlayerController p)
    {
        var r = new CrucibleChamber { Name = "CrucibleChamber", _p = p };
        parent.AddChild(r);
        r.GlobalPosition = at;
        r.Build();
        return r;
    }
    public Vector3 W(Vector3 l) => ToGlobal(l);
    static float Flat(Vector3 v) => new Vector2(v.X, v.Z).Length();
    static Vector3 Ring(float deg, float r) => new(Mathf.Sin(Mathf.DegToRad(deg)) * r, 0f, Mathf.Cos(Mathf.DegToRad(deg)) * r);

    // ------------------------------------------------------------------ the room
    void Build()
    {
        var stone = BreakIn.Rough("#6A6660", "#4A4744"); var dark = BreakIn.Rough("#3E3C3C", "#2C2B2C"); var brass = new StandardMaterial3D { AlbedoColor = new Color("#8A6A3A"), Roughness = 0.45f, Metallic = 0.6f };
        void Solid(string name, Vector3 size, Vector3 at, float yaw, Material m)
        {
            var b = new StaticBody3D { Name = name, Position = at, Rotation = new(0f, yaw, 0f) }; AddChild(b);
            b.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
            b.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size, Material = m } });
        }
        MeshInstance3D Dress(Node3D on, Mesh mesh, Vector3 at, Material m, Vector3 rot = default) { var n = new MeshInstance3D { Mesh = mesh, MaterialOverride = m, Position = at, RotationDegrees = rot }; on.AddChild(n); return n; }
        Solid("Floor", new(Radius * 2f + 4f, 1f, Radius * 2f + 14f), new(0f, -0.5f, -3f), 0f, stone);
        Solid("Roof", new(Radius * 2f + 4f, 0.6f, Radius * 2f + 14f), new(0f, High + 0.3f, -3f), 0f, dark);
        const int N = 24; float w = Mathf.Tau * Radius / N + 0.5f;
        for (int i = 0; i < N; i++)
        {
            float a = 360f * i / N; if (i == N / 2) continue;   // the far door's place
            var at = Ring(a, Radius + 0.5f);
            Solid("Wall", new(w, High, 1f), at + Vector3.Up * High * 0.5f, Mathf.DegToRad(a), i % 2 == 0 ? stone : dark);
            if (i % 2 == 0 && !new[] { 52f, 128f, 232f, 308f }.Any(v => Mathf.Abs(v - a - 7.5f) < 10f)) Dress(this, new BoxMesh { Size = new(0.7f, High, 0.5f) }, Ring(a + 7.5f, Radius - 0.1f) + Vector3.Up * High * 0.5f, dark, new(0f, a + 7.5f, 0f));   // ribs
        }
        // the far door in its short passage
        foreach (float s in new[] { -1f, 1f }) Solid("Jamb", new(1.2f, High, 7f), new(s * (DoorHalf + 0.6f), High * 0.5f, -Radius - 3.4f), 0f, dark);
        Solid("Lintel", new(DoorHalf * 2f + 2.4f, High - 3.4f, 1.4f), new(0f, 3.4f + (High - 3.4f) * 0.5f, -Radius - 0.4f), 0f, dark);
        Solid("End", new(DoorHalf * 2f + 2.4f, High, 0.6f), new(0f, High * 0.5f, -Radius - 6.6f), 0f, stone);
        var door = new StaticBody3D { Name = "Door", Position = new(0f, 1.7f, -Radius - 0.3f) }; AddChild(door);
        door.AddChild(_doorShape = new CollisionShape3D { Shape = new BoxShape3D { Size = new(DoorHalf * 2f, 3.4f, 0.4f) } });
        _leafL = new Node3D { Position = new(-DoorHalf, 0f, 0f) }; _leafR = new Node3D { Position = new(DoorHalf, 0f, 0f) }; door.AddChild(_leafL); door.AddChild(_leafR);
        Dress(_leafL, new BoxMesh { Size = new(DoorHalf, 3.4f, 0.3f) }, new(DoorHalf * 0.5f, 0f, 0f), brass); Dress(_leafR, new BoxMesh { Size = new(DoorHalf, 3.4f, 0.3f) }, new(-DoorHalf * 0.5f, 0f, 0f), brass);
        Text("OPPOSITES OPEN DOORS.\nTHE SAME THING TWICE CLOSES THEM.", new(0f, 4.3f, -Radius + 0.5f), 0f, new Color("#F0E2C0"), 0.007f);

        // the island: low, sloped so anybody can walk up it, and dry
        var isle = new StaticBody3D { Name = "Island" }; AddChild(isle);
        var cone = new CylinderMesh { TopRadius = 1.9f, BottomRadius = 4.1f, Height = Constants.ChamberIsleHigh, RadialSegments = 20 };
        isle.AddChild(new CollisionShape3D { Shape = cone.CreateConvexShape(), Position = Vector3.Up * Constants.ChamberIsleHigh * 0.5f }); Dress(isle, cone, Vector3.Up * Constants.ChamberIsleHigh * 0.5f, stone);

        // each sign's plate lies across the room from its vent, and never beside its opposite
        foreach (var (sign, deg) in new[] { (Sign.Warm, 52f), (Sign.Push, 128f), (Sign.Cold, 232f), (Sign.Pull, 308f) })
        {
            var at = Ring(deg, Radius - 0.15f); var glow = Lamp(sign, 0.8f);
            var v = new Vent { Holds = sign, At = Ring(deg, Radius - 0.9f), In = Ring(deg, Radius - 2.2f), Mat = glow, Next = 2.5f + Vents.Count * 0.1f };
            var face = new Node3D { Name = "Vent_" + sign, Position = at, RotationDegrees = new(0f, deg, 0f) }; AddChild(face);   // -z looks into the room
            Dress(face, new BoxMesh { Size = new(2.4f, 2.6f, 0.1f) }, new(0f, 1.3f, -0.02f), new StandardMaterial3D { AlbedoColor = new Color("#060608"), Roughness = 1f });
            foreach (float s in new[] { -1f, 1f }) Dress(face, new BoxMesh { Size = new(0.28f, 2.9f, 0.4f) }, new(s * 1.34f, 1.45f, -0.1f), brass);
            Dress(face, new BoxMesh { Size = new(3f, 0.3f, 0.4f) }, new(0f, 2.8f, -0.1f), brass);
            Dress(face, new TorusMesh { InnerRadius = 0.34f, OuterRadius = 0.5f, Rings = 24, RingSegments = 8 }, new(0f, 3.6f, -0.12f), glow, new(90f, 0f, 0f));
            v.Lid = new Node3D { Name = "Lid", Position = Vector3.Up * 2.6f, Visible = false }; face.AddChild(v.Lid);
            for (int i = 0; i < 5; i++) Dress(v.Lid, new BoxMesh { Size = new(2.4f, 0.5f, 0.12f) }, new(0f, 0.27f + i * 0.52f, -0.12f), brass);
            Text(StoryDraft.ChamberSign(sign), at - at.Normalized() * 0.35f + Vector3.Up * 4.5f, deg + 180f, Tint(sign), 0.012f);
            AddChild(new OmniLight3D { Position = at - at.Normalized() * 0.9f + Vector3.Up * 3.6f, LightColor = Tint(sign), LightEnergy = 0.9f, OmniRange = 7f });
            Vents.Add(v);
        }
        foreach (var (sign, deg) in new[] { (Sign.Cold, 45f), (Sign.Pull, 135f), (Sign.Warm, 225f), (Sign.Push, 315f) })
        {
            var at = Ring(deg, 6.6f); var glow = Lamp(sign, 1.1f);
            Dress(this, new CylinderMesh { TopRadius = 1.05f, BottomRadius = 1.15f, Height = 0.06f, RadialSegments = 24 }, at + Vector3.Up * 0.03f, brass);
            Dress(this, new TorusMesh { InnerRadius = 0.72f, OuterRadius = 0.86f, Rings = 28, RingSegments = 6 }, at + Vector3.Up * 0.07f, glow);
            var label = new Label3D { Text = StoryDraft.ChamberSign(sign), FontSize = 48, PixelSize = 0.007f, Modulate = Tint(sign), Position = at + Vector3.Up * 0.9f, Billboard = BaseMaterial3D.BillboardModeEnum.FixedY }; AddChild(label);
            Plates.Add(new Plate { Gives = sign, At = at, Mat = glow });
        }
        foreach (float s in new[] { -1f, 1f })
        {
            var at = new Vector3(s * 3.1f, 0f, -Radius + 2.2f); var mat = new StandardMaterial3D { AlbedoColor = new Color("#5A5650"), EmissionEnabled = true, Emission = Colors.Black };
            Solid("Post", new(0.5f, 1.1f, 0.5f), at + Vector3.Up * 0.55f, 0f, brass);
            Dress(this, new SphereMesh { Radius = 0.3f, Height = 0.6f, RadialSegments = 14, Rings = 8 }, at + Vector3.Up * 1.35f, mat);
            Posts.Add(new Post { At = at, Mat = mat });
        }
        AddChild(_sheet = new MeshInstance3D { Name = "Water", Mesh = new CylinderMesh { TopRadius = Radius, BottomRadius = Radius, Height = 0.02f, RadialSegments = 40 }, Visible = false,
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.16f, 0.3f, 0.34f, 0.72f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, Roughness = 0.08f, Metallic = 0.2f } });
        _orbMat = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = Colors.White };
        AddChild(_orb = new MeshInstance3D { Name = "Carried", Mesh = new SphereMesh { Radius = 0.14f, Height = 0.28f, RadialSegments = 12, Rings = 6 }, MaterialOverride = _orbMat, Visible = false });
        _orb.AddChild(_glow = new OmniLight3D { OmniRange = 5f, LightEnergy = 1.6f });
        AddChild(new OmniLight3D { Position = new(0f, 6.6f, 0f), LightColor = new Color("#FFE2B8"), LightEnergy = 2.2f, OmniRange = 20f });
        Scholar = new Node3D { Name = "ScholarBody", Position = new(-1.4f, 0f, 8.2f), Rotation = new(0f, Mathf.Atan2(-2.2f, -1f), 0f) }; Scholar.SetMeta("who", ScholarWho); AddChild(Scholar);
        HumanRig.MakeNpc(Scholar, 1.72f, new HumanRig.Look { Shirt = new Color("#D8CDB4"), Coat = new Color("#46525E"), Pants = new Color("#3A3632"), Hair = new Color("#5A4632") });
    }
    static StandardMaterial3D Lamp(Sign s, float e) => new() { AlbedoColor = Tint(s), EmissionEnabled = true, Emission = Tint(s), EmissionEnergyMultiplier = e };
    void Text(string t, Vector3 at, float yaw, Color c, float px) => AddChild(new Label3D { Text = t, FontSize = 48, PixelSize = px, Modulate = c, Position = at, RotationDegrees = new(0f, yaw, 0f) });

    // ------------------------------------------------------------------ the trial
    public void Begin()
    {
        Live = true; Seconds = 0f; _lastHp = -1f;
        if (Scholar != null && IsInstanceValid(Scholar)) Scholar.Visible = false;   // out by the way they came in
        if (!_hooked && _p?.Caster is { } caster) { _hooked = true; caster.HearCasts(this, OnCast); }
    }
    void OnCast(Polarity pol, float charge, Vector3 end, Vector3 normal, bool hit) { if (IsInstanceValid(this) && Live) Cast(pol, end); }
    /// <summary>A real cast that ends by a vent or a post is that sign given to it.</summary>
    public void Cast(Polarity pol, Vector3 end)
    {
        if (SignOf(pol) is not { } s) return;
        var l = ToLocal(end);
        if (Vents.Where(v => !v.Shut && Flat(v.At - l) < Constants.ChamberCastReach && l.Y < 5f).OrderBy(v => Flat(v.At - l)).FirstOrDefault() is { } vent) { CastSigns++; Give(vent, s); }
        else if (Posts.Where(p => Flat(p.At - l) < Constants.ChamberCastReach * 0.7f).OrderBy(p => Flat(p.At - l)).FirstOrDefault() is { } post) { CastSigns++; Give(post, s); }
    }

    public void Take(Sign s) { Carry = s; CarryLeft = Constants.ChamberCarry; }

    public void Give(Vent v, Sign s)
    {
        if (v.Shut) return;
        if (s == v.Holds)
        {
            v.Shut = true; v.Lid.Visible = true; v.Mat.EmissionEnergyMultiplier = 0.1f;
            v.Lid.Position = Vector3.Up * 2.6f; v.Lid.CreateTween().TweenProperty(v.Lid, "position", Vector3.Zero, 0.35f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
            int left = Vents.Count - Shut;
            if (left == 1 && Warden == null) WardenIn = Constants.ChamberWardenAfter;
            if (left == 0 && Warden == null) { WardenIn = -1f; Tell?.Invoke(StoryDraft.ChamberSealed); }
            else Tell?.Invoke(left == 1 ? StoryDraft.ChamberLast : StoryDraft.ChamberShut(left));
        }
        else if (s == Opposite(v.Holds))
        {
            Bursts++; v.Burst = true; v.Next = Mathf.Min(v.Next, 1.2f);
            foreach (var e in Foes().Where(e => Flat(ToLocal(e.GlobalPosition) - v.At) < Constants.ChamberBurstReach).ToList()) { e.Health.Damage(Constants.ChamberBurstHurt, _p); StatusHost.FindOn(e)?.Apply(StatusIds.Stunned); }
            var l = ToLocal(_p.GlobalPosition);
            if (Flat(l - v.At) < Constants.ChamberBurstReach) _p.TakeHit(Constants.ChamberBurstSelf, -v.At.Normalized() * 7f, this);
            Tell?.Invoke(StoryDraft.ChamberBurst);
        }
        else Tell?.Invoke(StoryDraft.ChamberNothing);
    }

    public void Give(Post p, Sign s)
    {
        if (DoorOpen) return;
        p.Holds = s; p.Left = Constants.ChamberPostHold;
        var other = Posts.First(o => o != p);
        if (other.Holds == s) { p.Holds = other.Holds = null; Tell?.Invoke(StoryDraft.ChamberSame); }
        else if (other.Holds == Opposite(s)) { if (Water > Constants.ChamberDoorWater) Tell?.Invoke(StoryDraft.ChamberDeep); }
        else Tell?.Invoke(StoryDraft.ChamberPost(s));
    }

    IEnumerable<EnemyAI> Foes() { foreach (var e in Hunters) if (Up(e)) yield return e; if (Up(Warden)) yield return Warden; }
    static bool Up(EnemyAI e) => e != null && IsInstanceValid(e) && !e.Health.IsDead;
    EnemyAI Foe(string def, Vector3 local, string tag)
    {
        var e = SpawnFoe != null ? SpawnFoe(def, W(local), tag) : EnemyAI.Spawn(this, def, W(local), 0f, null, tag);
        if (e == null) return null;
        e.Target = _p; e.Sense.Awareness = 1f; e.Sense.LastKnown = _p.GlobalPosition; e.Sense.HasLastKnown = true; e.Sense.SinceSeen = 0f;
        e.Enter(AiState.Chase);
        return e;
    }

    public override void _PhysicsProcess(double delta)
    {
        float d = (float)delta;
        if (DoorOpen) { _leafL.Rotation = new(0f, Mathf.MoveToward(_leafL.Rotation.Y, 1.45f, d * 2f), 0f); _leafR.Rotation = new(0f, Mathf.MoveToward(_leafR.Rotation.Y, -1.45f, d * 2f), 0f); }
        if (!Live || _p == null || !IsInstanceValid(_p) || _p.CutsceneLock) return;
        Seconds += d;
        var l = ToLocal(_p.GlobalPosition);
        WaterTick(d, l);
        if (!Still) FoesTick(d);
        HandsTick(d, l);
        if (DoorOpen && l.Z < -Radius - 1.4f) { Gone = true; Live = false; Dry(); }
        DebugUse = false;
    }

    void WaterTick(float d, Vector3 l)
    {
        float to = DoorOpen ? 0f : Vents.Count(v => !v.Shut) * Constants.ChamberWaterPer;
        Water = Mathf.MoveToward(Water, to, d * (Water < to ? Constants.ChamberRise : Constants.ChamberDrain));
        _sheet.Visible = Water > 0.02f; _sheet.Position = Vector3.Up * Water;
        if (Water > 0.05f && !_toldFlood) { _toldFlood = true; Tell?.Invoke(StoryDraft.ChamberFlood); }
        if (Water > Constants.ChamberDoorWater && !_toldDeep)
        {   // real water from here on: it carries a charge, and frost takes it
            _toldDeep = true;
            for (float a = 0f; a < 360f; a += 20f) ElementWorld.Paint(W(Ring(a, 8.6f)) + Vector3.Up * 0.02f, new Vector2(4.6f, 4.6f), Surface.Water, false);
        }
        bool wade = Water > Constants.ChamberWade && l.Y < Water - 0.25f;
        if (wade != _slowed) { _slowed = wade; _p.HoldSpeedMult = wade ? Constants.ChamberWadeSpeed : 1f; }
    }
    void Dry() { if (_slowed && _p != null && IsInstanceValid(_p)) _p.HoldSpeedMult = 1f; _slowed = false; Prompt?.Invoke(""); }

    void FoesTick(float d)
    {
        int up = Hunters.Count(Up);
        foreach (var v in Vents)
        {
            if (v.Shut || (v.Next -= d) > 0f) continue;
            if (up >= Constants.ChamberHunterCap + (v.Burst ? 1 : 0) || Up(Warden)) { v.Next = 1f; continue; }
            var e = Foe("thrall_pack", v.In + Vector3.Up * 0.05f, "chamber");
            if (e == null) continue;
            e.BlowScale = Constants.ChamberHunterBlow; e.Health.Rescale(e.Health.MaxHealth * Constants.ChamberHunterHealth);
            Hunters.Add(e); up++;
            foreach (var o in Vents) o.Next = Mathf.Max(o.Next, Constants.ChamberHunterEvery);   // they take turns, and a burst vent goes first
            v.Next = Constants.ChamberHunterEvery * (v.Burst ? 1f : Vents.Count(o => !o.Shut) + 0.5f);
        }
        if (WardenIn <= 0f || (WardenIn -= d) > 0f) return;
        if (Vents.FirstOrDefault(v => !v.Shut) is not { } last) return;
        Warden = Foe("thrall_warden", last.In + Vector3.Up * 0.05f, "chamberwarden");
        if (Warden != null) { Warden.BlowScale = Constants.ChamberWardenBlow; Warden.Health.Rescale(Warden.Health.MaxHealth * Constants.ChamberWardenHealth); }
        Tell?.Invoke(StoryDraft.ChamberWarden);
    }

    void HandsTick(float d, Vector3 l)
    {
        // a blow knocks some of it out of your hands
        float hp = _p.Health.Current;
        if (_lastHp >= 0f && hp < _lastHp - 1f) CarryLeft -= Constants.ChamberHitLoses;
        _lastHp = hp;
        if (Carry != null && (CarryLeft -= d) <= 0f) { Carry = null; Tell?.Invoke(StoryDraft.ChamberFaded); }
        foreach (var p in Plates)
        {
            bool on = Flat(l - p.At) < 1.15f && l.Y < 0.5f && Carry != p.Gives;
            p.Load = on ? p.Load + d : 0f;
            p.Mat.EmissionEnergyMultiplier = 1.1f + p.Load * 3f;
            if (p.Load >= (Water > Constants.ChamberWade ? Constants.ChamberLoadWet : Constants.ChamberLoad)) { p.Load = 0f; Take(p.Gives); }
        }
        foreach (var p in Posts)
        {
            if (p.Holds != null && !DoorOpen && (p.Left -= d) <= 0f) p.Holds = null;
            p.Mat.Emission = p.Holds is { } h ? Tint(h) : Colors.Black; p.Mat.EmissionEnergyMultiplier = 2f;
        }
        if (!DoorOpen && Water <= Constants.ChamberDoorWater && Posts[0].Holds is { } a && Posts[1].Holds == Opposite(a))
        {
            DoorOpen = true; _openShut = Shut; WardenIn = -1f; _doorShape.SetDeferred("disabled", true); Tell?.Invoke(StoryDraft.ChamberOpen);
        }
        bool use = DebugUse || Input.IsActionPressed(InputActions.Use), pressed = use && !_useWas; _useWas = use;
        string prompt = "", key = Remiris.UI.Keys.Bracket(InputActions.Use);
        if (Carry is { } c)
        {
            prompt = string.Format(StoryDraft.ChamberCarry, StoryDraft.ChamberSign(c).ToLowerInvariant(), Mathf.CeilToInt(CarryLeft));
            var vent = Vents.FirstOrDefault(v => !v.Shut && Flat(v.At - l) < Constants.ChamberReach); var post = DoorOpen ? null : Posts.FirstOrDefault(p => Flat(p.At - l) < Constants.ChamberReach * 0.8f);
            if (vent != null || post != null) prompt = $"{key} {string.Format(StoryDraft.ChamberGive, StoryDraft.ChamberSign(c).ToLowerInvariant())}";
            if (pressed && vent != null) { Carry = null; Give(vent, c); }
            else if (pressed && post != null) { Carry = null; Give(post, c); }
        }
        _orb.Visible = Carry != null;
        if (Carry is { } held) { _orb.Position = l + _p.GlobalBasis * new Vector3(0.45f, 1.15f, -0.35f); _orbMat.AlbedoColor = _glow.LightColor = Tint(held); _glow.LightEnergy = CarryLeft < 3f ? 0.6f + 0.8f * Mathf.Abs(Mathf.Sin(CarryLeft * 6f)) : 1.6f; }
        Prompt?.Invoke(prompt);
    }

    /// <summary>Story skip: the vents shut and the door open.</summary>
    public void DebugSettle()
    {
        foreach (var v in Vents) { v.Shut = true; v.Lid.Visible = true; }
        DoorOpen = true; _openShut = Shut; Gone = true; Live = false; Dry();
    }

    public override void _ExitTree()
    {
        Dry();
        if (_hooked && _p != null && IsInstanceValid(_p) && _p.Caster is { } caster) caster.OnCast -= OnCast;
    }
}
