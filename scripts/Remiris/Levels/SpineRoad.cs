using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Characters;
using Remiris.Core;
using Remiris.Player;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Levels;

/// <summary>12/30 [DRAFT - Claude, PROTOTYPE numbers]: the road below the Spine gate, where Chapter 3 ends (talk a2_choke3_moment).
/// Families push their carts up the road with Radomir Kessel's flock behind them, and the gate's winch is frozen half open.
///
/// The firm rule: a beast within earshot of a ringing Warden goes for the carts and cares about nothing else. Out of earshot
/// it is what Kessel says it is, cold and hungry.
/// How a clever player breaks it:
///   the bell    a Warden that is dead, broken, stunned or frozen does not ring. The big one's Hulk is on its chain.
///   the fodder  two sledges left on the verge. Cut one open and every beast that hears no bell goes to eat and is done fighting.
///   the snow    a shelf hangs over the narrows on one prop. Whatever is under it when the prop goes is under it (carts too).
///   the blow    a beast you hit forgets the bell for a while and comes for you.
///   the winch   once it is thawed you can drop the gate yourself. The road outside is then on its own.
/// The gate holds whatever happens. What changes is how many carts are inside it, and people say so afterwards.
/// A pocket place like the oath's hall (Story/CampaignSpine.cs). Local axes: the gate stands at z = 0, the city is at -z,
/// the road runs out along +z. Numbers: Constants Spine*. Tests: tag spine.</summary>
public partial class SpineRoad : Node3D
{
    public enum Stance { Hold, Charge, Close }
    public const float HalfX = 12f, Inside = -13f, Far = 86f, CliffHigh = 10f, GapHalf = 3.2f, NarrowsZ = 41f;
    public const string KesselWho = "Radomir Kessel", CaptainWho = "Guard captain";
    public static readonly Vector3 HoldAt = new(1.5f, 0f, 6f), ChargeAt = new(1.5f, 0f, 24f), CloseAt = new(-3.2f, 0f, -3.4f), TalkAt = new(1.2f, 0f, 3.4f),
        WinchAt = new(-5.2f, 0f, -3.4f), PropAt = new(-6.4f, 0f, NarrowsZ), HomeAt = new(1.4f, 0f, -4.5f), LedgeAt = new(7.6f, CliffHigh, NarrowsZ - 2.6f);

    public sealed class Cart { public Node3D Node; public readonly List<Node3D> People = new(); public float Z, Lane, Hits, StartT, Shake; public bool Through, Lost; public bool Done => Through || Lost; public int Biters; }
    public sealed class Ringer { public EnemyAI Body; public float Post, StartT, Pulse; public bool Fights; public MeshInstance3D Ring; public EnemyAI Hulk; }
    public sealed class Brute { public EnemyAI E; public float Roused, Think; public bool Fed; public Cart At; }
    public sealed class Fodder { public Vector3 At; public bool Open; public float Held; public Node3D Tarp; public int Ate; }

    public readonly List<Cart> Carts = new();
    public readonly List<Ringer> Ringers = new();
    public readonly List<Brute> Flock = new();
    public readonly List<Fodder> Sledges = new();
    public Node3D Kessel, Captain;
    public Stance Now { get; private set; }
    public bool Live { get; private set; }
    public bool Thawed { get; private set; }
    public bool Dropped { get; private set; }
    public bool ByHand { get; private set; }
    public bool SnowDown { get; private set; }
    public bool SnowComing => _snowT > 0f && !SnowDown;
    public bool HulkLoose { get; private set; }
    public int Through => Carts.Count(c => c.Through);
    public int Lost => Carts.Count(c => c.Lost);
    /// <summary>Carts still on the road when the gate came down.</summary>
    public int ShutOut { get; private set; }
    public int Left => Carts.Count(c => !c.Done);
    public int FedCount => Flock.Count(b => b.Fed);
    public int Silenced => Ringers.Count(r => r.Body != null && (!IsInstanceValid(r.Body) || r.Body.Health.IsDead));
    public float Seconds => _t;
    /// <summary>Who puts a foe on the road (the campaign hooks its blows and counts it); null = a plain spawn.</summary>
    public Func<string, Vector3, string, EnemyAI> SpawnFoe;
    public Action<string> Tell, Prompt;
    public bool DebugUse, DebugBlade;
    /// <summary>Tests: nothing comes up the road by itself.</summary>
    public bool Still;

    PlayerController _p; float _t, _thaw, _winchHeld, _propHeld, _snowT, _gateY = 1f; int _wave;
    Node3D _gate, _shelf, _prop; readonly List<Node3D> _guards = new(); StatusHost _winchHost, _propHost;
    StandardMaterial3D _snow, _rock, _timber, _iron, _cloth;
    bool _toldBell, _toldFodder, _toldSafe;

    public static SpineRoad Raise(Node parent, Vector3 at, PlayerController p)
    {
        var r = new SpineRoad { Name = "SpineRoad", _p = p };
        parent.AddChild(r);
        r.GlobalPosition = at;
        r.Build();
        return r;
    }

    public Vector3 W(Vector3 l) => ToGlobal(l);
    static float Flat(Vector3 v) => new Vector2(v.X, v.Z).Length();

    // ------------------------------------------------------------------ the place
    void Build()
    {
        _snow = BreakIn.Rough("#A8B2BE", "#8A96A6"); _rock = BreakIn.Rough("#5C6066", "#3E4247"); _timber = BreakIn.Rough("#6B4F35", "#4E3A28"); _cloth = BreakIn.Rough("#8A7658", "#5F4F3A");
        _iron = new StandardMaterial3D { AlbedoColor = new Color("#2C2E32"), Roughness = 0.6f, Metallic = 0.4f };
        var shell = new CsgCombiner3D { Name = "Shell", UseCollision = true }; AddChild(shell);
        void Box(Vector3 size, Vector3 at, Material m, bool cut = false) => shell.AddChild(new CsgBox3D { Size = size, Position = at, Material = m, Operation = cut ? CsgShape3D.OperationEnum.Subtraction : CsgShape3D.OperationEnum.Union });
        float len = Far - Inside + 14f, mid = (Far + Inside) * 0.5f;
        Box(new(HalfX * 2f + 12f, 1f, len), new(0f, -0.5f, mid), _snow);
        foreach (float s in new[] { -1f, 1f })
        {
            Box(new(6f, CliffHigh, len), new(s * (HalfX + 3f), CliffHigh * 0.5f, mid), _rock);
            Box(new(6.6f, CliffHigh, 7f), new(s * 9.4f, CliffHigh * 0.5f, NarrowsZ), _rock);   // the narrows: a little over twelve metres between
        }
        Box(new(HalfX * 2f + 12f, 9f, 2.4f), new(0f, 4.5f, 0f), _rock);
        Box(new(GapHalf * 2f, 5.4f, 3f), new(0f, 2.7f, 0f), _rock, true);
        Box(new(HalfX * 2f + 12f, 9f, 1f), new(0f, 4.5f, Inside - 0.5f), _rock);
        // nobody walks out past the bend: the road goes on in the snow, the player and the flock's ground end here
        var end = new StaticBody3D { Name = "Bend", Position = new(0f, 4f, Far + 2f) }; AddChild(end);
        end.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new(HalfX * 2f + 2f, 10f, 1f) } });

        void Dress(Node3D on, string name, Vector3 size, Vector3 at, Material m, Vector3 rot = default)
            => on.AddChild(new MeshInstance3D { Name = name, Mesh = new BoxMesh { Size = size, Material = m }, Position = at, RotationDegrees = rot });
        // the ruts the carts keep to, dark in the snow
        var rut = BreakIn.Rough("#6E7680", "#59616B");
        foreach (float x in new[] { -2.1f, -0.9f, 0.9f, 2.1f }) Dress(this, "Rut", new(0.35f, 0.02f, Far + 6f), new(x, 0.012f, Far * 0.5f), rut);
        // broken rock along the foot of the cliffs, so the cut faces do not read as boxes
        var rng = new RandomNumberGenerator { Seed = 214 }; var rocks = new List<Transform3D>();
        void Rock(Vector3 at, float r) => rocks.Add(new Transform3D(Basis.FromEuler(new(rng.Randf(), rng.Randf() * Mathf.Tau, rng.Randf())).Scaled(new(r * rng.RandfRange(0.9f, 1.4f), r * rng.RandfRange(0.6f, 1.1f), r)), at));
        for (float z = 2f; z < Far + 4f; z += 1.5f)
            foreach (float s in new[] { -1f, 1f })
            {
                float face = Mathf.Abs(z - NarrowsZ) < 3.7f ? 6.1f : HalfX;
                for (float y = 0.1f; y < CliffHigh; y += 1.5f) Rock(new(s * (face + rng.RandfRange(0.25f, 0.6f)), y + rng.RandfRange(-0.4f, 0.4f), z + rng.RandfRange(-0.5f, 0.5f)), rng.RandfRange(0.7f, 1.05f));
            }
        foreach (float s in new[] { -1f, 1f }) foreach (float f in new[] { -1f, 1f })   // and up the two ends of each side of the narrows
            for (float x = 6.8f; x < HalfX; x += 1.4f) for (float y = 0.1f; y < CliffHigh; y += 1.5f) Rock(new(s * (x + rng.RandfRange(-0.3f, 0.3f)), y + rng.RandfRange(-0.4f, 0.4f), NarrowsZ + f * 3.75f), rng.RandfRange(0.6f, 0.95f));
        var rm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = new SphereMesh { Radius = 1f, Height = 2f, RadialSegments = 7, Rings = 4, Material = _rock }, InstanceCount = rocks.Count };
        for (int i = 0; i < rocks.Count; i++) rm.SetInstanceTransform(i, rocks[i]);
        AddChild(new MultiMeshInstance3D { Name = "Rocks", Multimesh = rm });
        foreach (float s in new[] { -1f, 1f }) Dress(this, "Cap", new(6.4f, 0.5f, len), new(s * (HalfX + 3f), CliffHigh + 0.2f, mid), _snow);

        // the gate: a grate of iron and timber in its slot, its winch inside on the left
        _gate = new Node3D { Name = "Gate" }; AddChild(_gate);
        var gb = new AnimatableBody3D { Name = "Grate", SyncToPhysics = false }; _gate.AddChild(gb);
        gb.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new(GapHalf * 2f, 5.4f, 0.4f) }, Position = Vector3.Up * 2.7f });
        for (int i = 0; i < 7; i++) Dress(gb, "Bar", new(0.2f, 5.4f, 0.24f), new(-GapHalf + 0.45f + i * 0.92f, 2.7f, 0f), _iron);
        for (int i = 0; i < 4; i++) Dress(gb, "Beam", new(GapHalf * 2f, 0.3f, 0.34f), new(0f, 0.5f + i * 1.45f, 0f), _timber);
        var winch = new StaticBody3D { Name = "Winch", Position = WinchAt }; AddChild(winch);
        winch.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new(1.2f, 1.4f, 1f) }, Position = Vector3.Up * 0.7f });
        Dress(winch, "Frame", new(1.2f, 1.1f, 0.9f), Vector3.Up * 0.55f, _timber);
        winch.AddChild(new MeshInstance3D { Name = "Drum", Mesh = new CylinderMesh { TopRadius = 0.36f, BottomRadius = 0.36f, Height = 1.4f, Material = _iron }, Position = Vector3.Up * 1.2f, RotationDegrees = new(0f, 0f, 90f) });
        winch.AddChild(new MeshInstance3D { Name = "Ice", Mesh = new SphereMesh { Radius = 0.72f, Height = 1.3f, RadialSegments = 7, Rings = 4, Material = new StandardMaterial3D { AlbedoColor = new Color(0.72f, 0.88f, 0.96f, 0.6f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, Roughness = 0.15f } }, Position = Vector3.Up * 1.15f });
        winch.AddChild(_winchHost = new StatusHost { Name = "StatusHost", Material = MaterialKind.Stone });

        // the shelf over the narrows and the prop that holds it
        _shelf = new Node3D { Name = "Shelf", Position = new(-3.5f, 8.4f, NarrowsZ) }; AddChild(_shelf);
        Dress(_shelf, "Lip", new(6.4f, 1.6f, 7.5f), Vector3.Zero, _snow, new(0f, 0f, -6f));
        Dress(_shelf, "Planks", new(6f, 0.2f, 6.6f), new(0f, -0.9f, 0f), _timber, new(0f, 0f, -6f));
        var prop = new StaticBody3D { Name = "Prop", Position = PropAt + new Vector3(0.9f, 0f, 0f) }; AddChild(prop); _prop = prop;
        prop.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new(0.5f, 7.4f, 0.5f) }, Position = Vector3.Up * 3.7f });
        Dress(prop, "Post", new(0.42f, 7.4f, 0.42f), Vector3.Up * 3.7f, _timber); Dress(prop, "Rag", new(0.5f, 0.35f, 0.5f), Vector3.Up * 1.5f, new StandardMaterial3D { AlbedoColor = new Color("#B8462E") });
        prop.AddChild(_propHost = new StatusHost { Name = "StatusHost", Material = MaterialKind.Timber });

        foreach (var at in new[] { new Vector3(9f, 0f, 20f), new Vector3(-9f, 0f, 58f) })
        {
            var f = new Fodder { At = at };
            var sl = new StaticBody3D { Name = "Sledge", Position = at, RotationDegrees = new(0f, at.X > 0f ? 20f : -15f, 0f) }; AddChild(sl);
            sl.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new(1.6f, 1.2f, 2.8f) }, Position = Vector3.Up * 0.6f });
            foreach (float s in new[] { -1f, 1f }) Dress(sl, "Runner", new(0.12f, 0.16f, 3.2f), new(s * 0.65f, 0.08f, 0f), _timber);
            Dress(sl, "Hay", new(1.4f, 0.8f, 2.4f), Vector3.Up * 0.6f, BreakIn.Rough("#C2A35A", "#8E7436"));
            f.Tarp = new Node3D { Name = "Tarp" }; sl.AddChild(f.Tarp); Dress(f.Tarp, "Cloth", new(1.56f, 0.5f, 2.56f), Vector3.Up * 0.86f, _cloth);
            Sledges.Add(f);
        }

        // fires along the road and in the gate: what the night is lit by
        foreach (var at in new[] { new Vector3(4.4f, 0f, 2.6f), new Vector3(-4.4f, 0f, 2.6f), new Vector3(-8.5f, 0f, 16f), new Vector3(8.5f, 0f, 31f), new Vector3(8.5f, 0f, 50f), new Vector3(-8.5f, 0f, 69f), new Vector3(4.6f, 0f, -6f) })
        {
            AddChild(new MeshInstance3D { Name = "Basket", Mesh = new CylinderMesh { TopRadius = 0.4f, BottomRadius = 0.22f, Height = 0.9f, RadialSegments = 8, Material = _iron }, Position = at + Vector3.Up * 0.45f });
            AddChild(new MeshInstance3D { Name = "Coals", Mesh = new SphereMesh { Radius = 0.34f, Height = 0.5f, RadialSegments = 8, Rings = 4, Material = new StandardMaterial3D { AlbedoColor = new Color("#7A2E14"), EmissionEnabled = true, Emission = new Color("#FF8A3A"), EmissionEnergyMultiplier = 2.4f } }, Position = at + Vector3.Up * 0.95f });
            AddChild(new OmniLight3D { Name = "Glow", LightColor = new Color("#FFB070"), LightEnergy = Constants.SpineFireLight, OmniRange = 13f, Position = at + Vector3.Up * 2f });
        }

        AddChild(new OmniLight3D { Name = "KesselFire", LightColor = new Color("#FFB070"), LightEnergy = Constants.SpineFireLight, OmniRange = 7f, Position = LedgeAt + new Vector3(1.2f, 1.4f, -0.6f) });
        for (int i = 0; i < 4; i++) _guards.Add(Person("Gate guard", new(-5.4f + i * 1.1f + (i > 1 ? 6.6f : 0f), 0f, 2.1f), Vector3.Back, new HumanRig.Look { Shirt = new Color("#C9A23A"), Pants = new Color("#7A1E1E"), Hair = new Color("#2A2A2A") }, 1.8f));
        foreach (var g in _guards) Dress(g, "Pike", new(0.06f, 3f, 0.06f), new(0.35f, 1.5f, -0.3f), _timber, new(-12f, 0f, 0f));
        Captain = Person(CaptainWho, new(-1.6f, 0f, 1.9f), Vector3.Back, new HumanRig.Look { Shirt = new Color("#8E2A24"), Coat = new Color("#5A2320"), Pants = new Color("#34302E"), Hair = new Color("#8A8A8A") }, 1.84f);
        Kessel = Person(KesselWho, LedgeAt, Vector3.Forward, HumanRig.CastLook(KesselWho) ?? new HumanRig.Look { Shirt = new Color("#6A6A64"), Pants = new Color("#4A4A44"), Hair = new Color("#6A5A4A") }, HumanRig.CastHeight(KesselWho, 1.98f));
        Dress(Kessel, "Crook", new(0.06f, 2.2f, 0.06f), new(0.4f, 1.1f, 0f), _timber);

        for (int i = 0; i < Constants.SpineCarts; i++) MakeCart(i);
    }

    Node3D Person(string who, Vector3 at, Vector3 face, HumanRig.Look look, float tall)
    {
        var n = new Node3D { Name = who.Replace(" ", "") }; n.SetMeta("who", who); AddChild(n);
        n.Position = at; n.Rotation = new(0f, Mathf.Atan2(-face.X, -face.Z), 0f);
        HumanRig.MakeNpc(n, tall, look);
        return n;
    }

    static readonly string[] Coats = { "#6E5A44", "#4F5A4A", "#5A4A5E", "#7A5A3E", "#46525E", "#6A4640" };
    void MakeCart(int i)
    {
        var c = new Cart { Lane = i % 2 == 0 ? 1.5f : -1.5f, Hits = Constants.SpineCartHits, StartT = i * Constants.SpineCartEvery };
        c.Z = i == 0 ? 52f : i == 1 ? 66f : Far + 5f;   // two are already on the road when the talk ends
        if (i < 2) c.StartT = 0f; else c.StartT = (i - 1) * Constants.SpineCartEvery;
        var body = new AnimatableBody3D { Name = "Cart" + i, SyncToPhysics = false }; AddChild(body); c.Node = body;
        body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new(1.5f, 1.3f, 2.2f) }, Position = Vector3.Up * 0.8f });
        void Part(string n, Mesh m, Vector3 at, Vector3 rot = default) => body.AddChild(new MeshInstance3D { Name = n, Mesh = m, Position = at, RotationDegrees = rot });
        Part("Bed", new BoxMesh { Size = new(1.4f, 0.14f, 2.1f), Material = _timber }, Vector3.Up * 0.62f);
        foreach (float s in new[] { -1f, 1f })
        {
            Part("Side", new BoxMesh { Size = new(0.08f, 0.4f, 2.1f), Material = _timber }, new(s * 0.68f, 0.85f, 0f));
            Part("Wheel", new CylinderMesh { TopRadius = 0.48f, BottomRadius = 0.48f, Height = 0.12f, RadialSegments = 12, Material = _timber }, new(s * 0.82f, 0.48f, 0.1f), new(0f, 0f, 90f));
            Part("Shaft", new BoxMesh { Size = new(0.08f, 0.08f, 1.3f), Material = _timber }, new(s * 0.4f, 0.8f, -1.6f));
        }
        Part("Load", new BoxMesh { Size = new(1.1f, 0.6f, 1.5f), Material = BreakIn.Rough(Coats[i % Coats.Length], "#3A342E") }, new(0f, 1.05f, 0.2f), new(0f, 6f * (i % 3 - 1), 0f));
        Part("Sack", new SphereMesh { Radius = 0.36f, Height = 0.6f, RadialSegments = 8, Rings = 4, Material = _cloth }, new(0.25f, 1.45f, 0.5f));
        for (int k = 0; k < 2; k++)
        {
            var n = new Node3D { Name = $"Carter{i}{k}" }; AddChild(n);
            HumanRig.MakeNpc(n, 1.62f + 0.05f * ((i + k * 2) % 4), new HumanRig.Look { Shirt = new Color(Coats[(i + k * 3) % Coats.Length]), Coat = new Color(Coats[(i + k + 1) % Coats.Length]), Pants = new Color("#3A3430"), Hair = new Color(k == 0 ? "#4A3A2C" : "#8A8078") });
            c.People.Add(n);
        }
        Carts.Add(c); Place(c, 0f);
    }

    void Place(Cart c, float d)
    {
        c.Shake = Mathf.Max(0f, c.Shake - d);
        float lane = c.Z < 8f ? Mathf.Lerp(c.Lane, Mathf.Sign(c.Lane) * 1.4f, 0.5f) : c.Lane;
        c.Node.Position = new(lane + (c.Shake > 0f ? Mathf.Sin(_t * 45f) * 0.05f : 0f), 0f, c.Z);
        if (c.Lost) return;
        c.People[0].Position = new(lane, 0f, c.Z - 2.1f); c.People[1].Position = new(lane + 1.5f, 0f, c.Z + 0.9f);
        foreach (var p in c.People) p.Rotation = Vector3.Zero;   // facing the gate (-z)
    }

    // ------------------------------------------------------------------ the night
    public void Begin(Stance how)
    {
        Now = how; Live = true; _t = 0f; _wave = 0;
        _thaw = how == Stance.Close ? 0f : Constants.SpineThawSeconds;
        if (how == Stance.Close) Thaw();
        if (Still) return;
        Ringers.Add(new Ringer { Post = 33f, StartT = Constants.SpineRingerAt });
        Ringers.Add(new Ringer { Post = 57f, StartT = Constants.SpineSecondAt });
    }

    EnemyAI Foe(string def, Vector3 local, string tag)
    {
        var e = SpawnFoe != null ? SpawnFoe(def, W(local), tag) : EnemyAI.Spawn(this, def, W(local), 0f, null, tag);
        if (e != null) { e.Target = _p; e.SetMeta("spine", true); }
        return e;
    }

    public Brute AddBeast(Vector3 local)
    {
        var kinds = new[] { "beast_hollowhorn", "beast_stiltwing" };
        var b = new Brute { E = Foe("beast", local, "eco:" + kinds[Flock.Count % 3 == 2 ? 1 : 0]) };
        if (b.E == null) return null;
        b.E.BlowScale = Constants.SpineBeastBlow;
        b.E.Health.Rescale(b.E.Health.MaxHealth * Constants.SpineBeastHealth);
        b.E.Health.OnDamaged += (amt, src) =>
        {
            if (amt <= 0f || src != _p && src is not PlayerController) return;
            if (b.Fed) { b.Fed = false; b.E.Freeze_(false); b.E.Blind = false; b.E.RemoveMeta("fed"); b.E.RemoveCollisionExceptionWith(_p); }
            b.Roused = Constants.SpineRouseSeconds; b.At = null;
        };
        Flock.Add(b);
        return b;
    }

    public void Raise(Ringer r)
    {
        bool big = Ringers.IndexOf(r) == 1;
        r.Body = Foe("thrall_herald", new(big ? -2.6f : 2.6f, 0.05f, Far - 2f), "ringer");
        r.Body.BlowScale = Constants.SpineRingerBlow; r.Body.Health.Rescale(r.Body.Health.MaxHealth * Constants.SpineRingerHealth);
        r.Body.WavesLeft = 0; r.Body.Freeze_(true);
        r.Body.Health.OnDamaged += (amt, _) => { if (amt > 0f) Turn(r); };
        r.Ring = new MeshInstance3D { Name = "Earshot", Mesh = new TorusMesh { InnerRadius = Constants.SpineEarshot - 0.12f, OuterRadius = Constants.SpineEarshot + 0.12f, Rings = 64, RingSegments = 4 }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            MaterialOverride = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, AlbedoColor = new Color(0.85f, 0.62f, 1f, 0.5f) } };
        AddChild(r.Ring);
        if (big)
        {
            r.Hulk = Foe("thrall_hulk", new(-5f, 0.05f, Far - 1.5f), "spinehulk");
            r.Hulk.ChainedTo = r.Body; r.Hulk.Lead = r.Body; r.Hulk.BlowScale = Constants.SpineHulkBlow;
            r.Hulk.Freeze_(true);   // on its chain it only walks with the bell, until the bell stops or somebody hurts it
            r.Hulk.Health.OnDamaged += (amt, _) => { if (amt > 0f) r.Hulk.Freeze_(false); };
            r.Hulk.Health.Rescale(r.Hulk.Health.MaxHealth * Constants.SpineHulkHealth);
        }
        if (!_toldBell) { _toldBell = true; Tell?.Invoke(Remiris.Story.StoryDraft.SpineBell); }
    }

    void Turn(Ringer r)
    {
        if (r.Fights || !IsInstanceValid(r.Body)) return;
        r.Fights = true; r.Body.Freeze_(false); r.Body.Target = _p;
        r.Body.Sense.Awareness = 1f; r.Body.Sense.LastKnown = _p.GlobalPosition; r.Body.Sense.HasLastKnown = true; r.Body.Sense.SinceSeen = 0f;
        r.Body.Enter(AiState.Chase);
    }

    /// <summary>The way along the road: through the middle of the narrows when they lie between.</summary>
    public static Vector3 Via(Vector3 from, Vector3 to)
    {
        if (Mathf.Abs(from.X) < 5f && Mathf.Abs(to.X) < 5f || (from.Z > NarrowsZ) == (to.Z > NarrowsZ) && Mathf.Abs(from.Z - NarrowsZ) > 4.5f) return to;
        float side = from.Z > to.Z ? 1f : -1f;
        if (Mathf.Abs(from.Z - NarrowsZ) > 5.5f || Mathf.Abs(from.X) > 5.5f) return (from.Z - NarrowsZ) * side < 3f ? to : new(Mathf.Clamp(from.X, -3.5f, 3.5f), 0f, NarrowsZ + side * 4.8f);
        return (from.Z - NarrowsZ) * side < -4f ? to : new(Mathf.Clamp(from.X, -3.5f, 3.5f), 0f, NarrowsZ - side * 5.5f);
    }

    static bool Up(EnemyAI e) => e != null && IsInstanceValid(e) && !e.Health.IsDead;
    /// <summary>A Warden rings while it is on its feet with its wits about it. One hurt into its rage forgets the bell for good.</summary>
    public static bool Rings(Ringer r) => Up(r.Body) && !r.Body.Raging && !r.Body.PostureBroken && r.Body.State is not (AiState.Stunned or AiState.Staggered) && StatusHost.FindOn(r.Body)?.Has(StatusIds.Frozen) != true;
    public bool Hears(EnemyAI e) => Ringers.Any(r => Rings(r) && Flat(r.Body.GlobalPosition - e.GlobalPosition) <= Constants.SpineEarshot);

    public override void _PhysicsProcess(double delta)
    {
        float d = (float)delta;
        _gateY = Mathf.MoveToward(_gateY, Dropped ? 0f : 1f, d * 1.6f);
        _gate.Position = new(0f, _gateY * 3.6f, 0f);
        if (!Live || _p == null || !IsInstanceValid(_p) || _p.CutsceneLock) return;
        _t += d;
        if (!Still) Schedule();
        foreach (var r in Ringers) RingerTick(r, d);
        foreach (var c in Carts) c.Biters = 0;
        foreach (var b in Flock) BeastTick(b, d);
        foreach (var c in Carts) CartTick(c, d);
        if (!HulkLoose && Ringers.Any(r => r.Hulk != null && Up(r.Hulk) && r.Hulk.Unleashed)) { HulkLoose = true; Tell?.Invoke(Remiris.Story.StoryDraft.SpineHulk); }
        PikesTick(d);
        HandsTick(d);
        DebugUse = DebugBlade = false;
    }

    void Schedule()
    {
        foreach (var r in Ringers) if (r.Body == null && _t >= r.StartT) Raise(r);
        while (_wave < Constants.SpineWaves.Length && _t >= Constants.SpineWaves[_wave].At)
        {
            if (Flock.Count(b => Up(b.E) && !b.Fed) >= Constants.SpineFlockCap) break;   // the rest wait past the bend
            for (int i = 0; i < Constants.SpineWaves[_wave].Count; i++) AddBeast(new(-6f + (i * 4.6f + _wave * 3f) % 12f, 0.05f, Far - 5f + i % 2 * 2f));
            _wave++;
        }
    }

    void RingerTick(Ringer r, float d)
    {
        if (r.Body == null) return;
        bool rings = Rings(r);
        if (IsInstanceValid(r.Ring))
        {
            r.Ring.Visible = rings;
            if (rings)
            {
                r.Ring.GlobalPosition = r.Body.GlobalPosition with { Y = GlobalPosition.Y + 0.08f };
                if ((r.Pulse += d) >= Constants.SpineBellEvery) { r.Pulse = 0f; Remiris.Audio.AiSfx.Play(Remiris.Audio.AiSfx.Archetype(r.Body), "alert", r.Body.GlobalPosition); }
                ((StandardMaterial3D)r.Ring.MaterialOverride).AlbedoColor = new Color(0.85f, 0.62f, 1f, 0.15f + 0.5f * Mathf.Exp(-r.Pulse * 2.2f));
            }
        }
        if (Up(r.Hulk) && r.Hulk.FrozenByDirector)
        {
            if (!Up(r.Body) || r.Body.Raging) r.Hulk.Freeze_(false);
            else
            {
                var gap = (r.Body.GlobalPosition - r.Hulk.GlobalPosition).Slide(Vector3.Up);
                r.Hulk.LinearVelocity = gap.Length() > 4f && !r.Fights ? gap.Normalized() * Constants.SpineRingerPace * 1.15f + Vector3.Up * r.Hulk.LinearVelocity.Y : new(0f, r.Hulk.LinearVelocity.Y, 0f);
                if (gap.Length() > 0.5f) r.Hulk.Rotation = new(0f, Mathf.Atan2(-gap.X, -gap.Z), 0f);
            }
        }
        if (Up(r.Hulk) && r.Hulk.ChainedTo == null && !r.Hulk.Unleashed) r.Hulk.SnapLeash();   // it let go of the chain in its rage: here that is the same as falling
        if (!Up(r.Body) || r.Fights) return;
        if (Flat(_p.GlobalPosition - r.Body.GlobalPosition) < Constants.SpineRingerNotice) { Turn(r); return; }
        float z = ToLocal(r.Body.GlobalPosition).Z, pace = Constants.SpineRingerPace * (Now == Stance.Charge ? 0.55f : 1f);
        r.Body.Rotation = Vector3.Zero;
        r.Body.LinearVelocity = new(0f, r.Body.LinearVelocity.Y, z > r.Post ? -pace : 0f);
    }

    void BeastTick(Brute b, float d)
    {
        if (!Up(b.E) || b.Fed) return;
        if (b.Roused > 0f) { b.Roused -= d; Know(b.E); return; }
        var l = ToLocal(b.E.GlobalPosition);
        if (Hears(b.E))
        {
            var c = Carts.Where(c => !c.Done && c.Z < Far && c.Z > Constants.SpineSafeZ).OrderBy(c => Flat(c.Node.Position - l)).FirstOrDefault();
            if (c != null)
            {
                b.At = c;
                float gap = Flat(c.Node.Position - l);
                if (gap <= Constants.SpineBiteReach) { c.Biters++; c.Shake = 0.3f; }
                if ((b.Think -= d) <= 0f) { b.Think = 0.25f; b.E.ErrandPace = Constants.SpineBeastPace; b.E.RunTo(W(Via(l, c.Node.Position with { Y = 0f } + new Vector3(Mathf.Sign(l.X - c.Node.Position.X) * 1.4f, 0f, 0f)))); }
                return;
            }
        }
        b.At = null;
        if (Sledges.Where(f => f.Open && Flat(f.At - l) < Constants.SpineFodderScent).OrderBy(f => Flat(f.At - l)).FirstOrDefault() is { } hay)
        {
            if (Flat(hay.At - l) < Constants.SpineEatReach)
            {
                b.Fed = true; hay.Ate++; b.E.DropErrand(); b.E.Freeze_(true); b.E.Blind = true; b.E.SetMeta("fed", true); b.E.AddCollisionExceptionWith(_p); b.E.LinearVelocity = Vector3.Zero;
                b.E.LookAt(W(hay.At) with { Y = b.E.GlobalPosition.Y }, Vector3.Up);
                return;
            }
            if ((b.Think -= d) <= 0f) { b.Think = 0.4f; b.E.ErrandPace = 1f; b.E.RunTo(W(Via(l, hay.At))); }
            return;
        }
        if (b.E.Errand != null) b.E.DropErrand();
        Know(b.E);   // cold, hungry, and the player is the nearest warm thing
    }

    void Know(EnemyAI e)
    {
        e.Sense.Awareness = 1f; e.Sense.LastKnown = _p.GlobalPosition; e.Sense.HasLastKnown = true; e.Sense.SinceSeen = 0f;
        if (e.State is AiState.Idle or AiState.Patrol or AiState.Suspicious or AiState.GiveUp or AiState.Search) e.Enter(AiState.Chase);
    }

    void CartTick(Cart c, float d)
    {
        if (c.Lost) return;
        if (c.Through) { if (c.Z > Inside + 5f) { c.Z -= Constants.SpineCartPace * d; Place(c, d); } return; }
        if (c.Biters > 0)
        {
            c.Hits -= c.Biters * Constants.SpineBite * d;
            if (c.Hits <= 0f) { Lose(c, true); return; }
        }
        else if (_t >= c.StartT && !Carts.Any(o => o != c && !o.Lost && Mathf.IsEqualApprox(o.Lane, c.Lane) && o.Z < c.Z && c.Z - o.Z < 5f)) c.Z -= Constants.SpineCartPace * d;
        Place(c, d);
        if (c.Z < -2.2f) { c.Through = true; Tell?.Invoke(Remiris.Story.StoryDraft.SpineCartIn(Through, Carts.Count)); }
    }

    /// <summary>A cart goes over and its people turn to stone where they stand, as everybody does (Oriid 12/06). Behind a dropped gate it is only out of sight.</summary>
    void Lose(Cart c, bool here)
    {
        if (c.Done) return;
        c.Lost = true; c.Biters = 0;
        if (!here) return;
        var tw = c.Node.CreateTween(); tw.TweenProperty(c.Node, "rotation:z", Mathf.Sign(c.Lane) * -1.25f, 0.6f);
        foreach (var p in c.People) Petrify.Stone(p, false);
        Tell?.Invoke(Remiris.Story.StoryDraft.SpineCartLost);
    }

    /// <summary>The Guard's pikes in the gate, when the player chose to hold the line with them.</summary>
    void PikesTick(float d)
    {
        if (Now != Stance.Hold || Dropped) return;
        foreach (var e in Flock.Select(b => b.E).Concat(Ringers.Select(r => r.Body)).Where(Up))
            if (ToLocal(e.GlobalPosition) is { Z: < Constants.SpinePikeReach } l && Mathf.Abs(l.X) < 7f) e.Health.Damage(Constants.SpinePikeHurt * d, this);
    }

    // ------------------------------------------------------------------ what the player's hands can do
    void HandsTick(float d)
    {
        var l = ToLocal(_p.GlobalPosition); string prompt = "";
        bool use = DebugUse || Input.IsActionPressed(InputActions.Use), blade = DebugBlade || _p.BladeInMotion;
        string key = Remiris.UI.Keys.Bracket(InputActions.Use);
        static bool Hot(StatusHost h) => h != null && (h.Has(StatusIds.Heated) || h.Has(StatusIds.Smolder) || h.Has(StatusIds.Burn));

        if (!Thawed)
        {
            _thaw -= d;   // somebody is always beating at the ice
            if (Hot(_winchHost)) _thaw = 0f;
            if (Flat(l - WinchAt) < 2.2f) { prompt = $"{key} {Remiris.Story.StoryDraft.SpineThaw}"; if (use) _thaw -= d * Constants.SpineThawByHand; }
            if (_thaw <= 0f) Thaw();
        }
        else if (!Dropped && Flat(l - WinchAt) < 2.2f)
        {
            prompt = $"{key} {(Left > 0 ? Remiris.Story.StoryDraft.SpineDropEarly : Remiris.Story.StoryDraft.SpineDrop)}";
            _winchHeld = use ? _winchHeld + d : 0f;
            if (_winchHeld >= Constants.SpineDropHold) { ByHand = true; Drop(); }
        }
        if (!SnowDown && _snowT <= 0f)
        {
            bool near = Flat(l - _prop.Position) < 2.1f;
            _propHeld = near && use ? _propHeld + d : 0f;
            if (near) prompt = $"{key} {Remiris.Story.StoryDraft.SpineProp}";
            var to = (_prop.Position - l).Slide(Vector3.Up); bool aimed = to.Length() < 1.7f && (GlobalBasis.Inverse() * -_p.GlobalBasis.Z).Slide(Vector3.Up).Normalized().Dot(to.Normalized()) > 0.7f;   // a cut meant for it, not a fight beside it
            if (aimed && blade || _propHeld >= Constants.SpinePropHold || _propHost.Has(StatusIds.Burn) || Hot(_propHost)) { _snowT = Constants.SpineSnowDelay; Tell?.Invoke(Remiris.Story.StoryDraft.SpineSnow); }
        }
        else if (!SnowDown && (_snowT -= d) <= 0f) { _snowT = 0f; Bury(); }
        foreach (var f in Sledges.Where(f => !f.Open))
        {
            bool near = Flat(l - f.At) < 2.6f;
            f.Held = near && use ? f.Held + d : 0f;
            if (near) prompt = $"{key} {Remiris.Story.StoryDraft.SpineFodder}";
            if (!(near && blade) && f.Held < Constants.SpineFodderHold) continue;
            f.Open = true; if (IsInstanceValid(f.Tarp)) f.Tarp.Visible = false;
            if (!_toldFodder) { _toldFodder = true; Tell?.Invoke(Remiris.Story.StoryDraft.SpineFodderOpen); }
        }
        Prompt?.Invoke(prompt);
        if (Left == 0 && !Dropped)
        {
            if (!_toldSafe) { _toldSafe = true; Tell?.Invoke(Remiris.Story.StoryDraft.SpineLastIn); }
            if (l.Z < -1.6f) { Thaw(); Drop(); }   // the people at the winch have only been waiting for the player
        }
    }

    public void Thaw() { if (Thawed) return; Thawed = true; _thaw = 0f; if (FindChild("Ice", true, false) is Node3D ice) ice.Visible = false; }

    void Bury()
    {
        SnowDown = true; _prop.Visible = false; _prop.ProcessMode = ProcessModeEnum.Disabled;
        foreach (var s in _prop.GetChildren().OfType<CollisionShape3D>()) s.SetDeferred("disabled", true);
        var tw = _shelf.CreateTween(); tw.TweenProperty(_shelf, "position", new Vector3(-0.5f, -0.35f, NarrowsZ), 0.35f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        bool Under(Vector3 at) => Mathf.Abs(at.Z - NarrowsZ) < Constants.SpineSnowHalf && at.X > -7f && at.X < 5f;
        foreach (var e in Flock.Select(b => b.E).Concat(Ringers.SelectMany(r => new[] { r.Body, r.Hulk })).Where(Up).ToList())
            if (Under(ToLocal(e.GlobalPosition))) e.Health.Damage(Constants.SpineSnowHurt, _p);
        foreach (var c in Carts.Where(c => !c.Done && Under(c.Node.Position))) Lose(c, true);
        if (Under(ToLocal(_p.GlobalPosition))) _p.TakeHit(Constants.SpineSnowSelf, Vector3.Up * 2f, null);
    }

    void Drop()
    {
        if (Dropped) return;
        Dropped = true; Live = false;
        ShutOut = Left;
        foreach (var c in Carts.Where(c => !c.Done)) Lose(c, false);
        Prompt?.Invoke("");
    }

    /// <summary>Story skip: what the night comes to when nobody plays it out.</summary>
    public void DebugSettle()
    {
        int keep = Now switch { Stance.Hold => Carts.Count, Stance.Charge => Carts.Count - 2, _ => 1 };
        foreach (var c in Carts) if (!c.Done && Through < keep) c.Through = true;
        ByHand = Left > 0; Drop();
    }

    public override void _ExitTree() => Prompt?.Invoke("");
}
