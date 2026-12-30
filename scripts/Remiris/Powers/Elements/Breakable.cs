using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Characters;

namespace Remiris.World;

/// <summary>v9 world chemistry (12/03): a structure that elements and hits can change and break. Add it as a child
/// of the structure's root (a StaticBody3D or Node3D holding the meshes and collision). The same rules hold for every
/// structure of a material (no hidden exceptions):
/// timber, cloth and rope burn (rope snaps and drops what it held), wet wood will not catch until it dries;
/// Rebuilt stone breaks to blasts, a heavy push or a heavy hit, and a cracked wall rings apart under Thrum;
/// Ancient (Inheritance) stone never breaks, and its glyphs glow under Dawnlight;
/// metal conducts shock to whatever touches it, and cold makes it brittle so the next hit shatters it;
/// ice melts under heat and shatters to blasts and sound; glass breaks to any push;
/// a crystal stores charge from shock and heat and blows past its limit, setting off crystals near it.
/// Anything resting on a structure (SupportedBy) falls when all its supports are gone.</summary>
public partial class Breakable : Node
{
    [Export] public StructMat Mat = StructMat.Timber;
    [Export] public float MaxHp;                 // 0 = the material's default
    [Export] public bool Cracked;                // a visibly cracked Rebuilt wall (Thrum's ring breaks it)
    [Export] public bool Outdoors = true;
    /// <summary>Breaking this counts as property damage (the city guard and warrant system listen to PropertyDamaged).</summary>
    [Export] public bool Owned = true;
    public readonly List<Breakable> SupportedBy = new();
    /// <summary>A frozen rigid body this holds up (rope): unfrozen when this breaks.</summary>
    public RigidBody3D Holds;

    public float Hp { get; private set; }
    public bool Broken { get; private set; }
    public bool Burning { get; private set; }
    public float Heat { get; private set; }
    public float Wet { get; private set; }
    public float Brittle { get; private set; }
    public float Charged { get; private set; }
    public float Overcharge { get; private set; }
    public float Glow { get; private set; }
    public bool Hot => Mat == StructMat.Metal && Heat > ElementTuning.MetalRedHot;
    /// <summary>White-hot iron (heat 1+): it glows near white and lights fuel faster.</summary>
    public bool WhiteHot => Mat == StructMat.Metal && Heat >= 1f;
    public static int Quenches { get; private set; }
    /// <summary>Seconds left of the hum before a strike (storm warning): it sparks violet, nothing is shocked yet.</summary>
    public float Humming { get; private set; }
    public void Hum(float seconds) { Humming = Mathf.Max(Humming, seconds); Refresh(); }
    float _touchT;

    /// <summary>Red-hot iron meeting water or frost: it cracks (a big share of its HP), goes brittle and bursts into steam.</summary>
    void Quench(Node source)
    {
        Quenches++;
        float crack = MaxHp * ElementTuning.QuenchCrack * Mathf.Clamp(Heat, 0.5f, 1.5f);
        Heat = 0f; Brittle = ElementTuning.BrittleSeconds;
        ElementSmoke.SteamPuff(Center, 1f);
        ElementWorld.Emit(new ElementEvent(ElementEventKind.Steam, Center, 1, source, this));
        ElementWorld.Emit(new ElementEvent(ElementEventKind.Brittle, Center, 1, source, this));
        Damage(crack, source);
    }

    /// <summary>Hot iron (12/04) lights dry fuel under and against it and burns whoever touches it.</summary>
    void HotTick(float dt, ElementGrid grid, Aabb b)
    {
        float rate = WhiteHot ? 1.2f : 0.6f;
        var foot = new Vector3(b.GetCenter().X, b.Position.Y, b.GetCenter().Z);
        if (grid != null)
            foreach (var c in grid.In(foot, Mathf.Max(b.Size.X, b.Size.Z) * 0.5f + 0.3f))
                if (Stimuli.Flammable(c.Now) && !c.Burning && !c.IsWet) { c.Heat += rate * dt; if (c.Heat >= 1f) grid.Ignite(c, _lastSource); }
        var touch = b.Grow(0.25f);
        foreach (var o in All)
            if (o != this && !o.Broken && !o.Burning && Flammable(o.Mat) && o.Wet <= 0f && touch.Intersects(o.Bounds()))
            { o.Heat += rate * CatchOf(o.Mat) * dt; if (o.Heat >= 1f) o.Ignite(_lastSource); }
        if ((_touchT += dt) < 0.5f) return;
        _touchT = 0f;
        var reach = b.Grow(0.45f);
        foreach (var h in StatusHost.All.ToArray())
        {
            if (!IsInstanceValid(h) || h.Body == null || !h.Body.IsInsideTree() || h.Body.IsInGroup("fire_walker")) continue;
            var p = h.Body.GlobalPosition + Vector3.Up * 0.5f;
            if (reach.HasPoint(p)) h.Apply(StatusIds.HeatWrite, 1);
        }
    }
    /// <summary>How hot its fire burns (12/04): set by the heat that lit it, then settles to the material's (0.75 = orange).</summary>
    public float Temp { get; private set; }
    float _heatIn;
    /// <summary>Damage stage for the art kit's pre-broken meshes (Combat_art_kit_v1: Rebuilt s0-s3): 0 whole, 3 about to go.</summary>
    public int Stage => Broken ? 3 : MaxHp <= 0f || float.IsInfinity(MaxHp) ? 0 : Hp > MaxHp * 0.75f ? 0 : Hp > MaxHp * 0.5f ? 1 : Hp > MaxHp * 0.25f ? 2 : 3;
    public event Action<Breakable> Broke;
    public static event Action<Breakable, Node> PropertyDamaged;
    /// <summary>It was on fire when it broke (the law reads this as arson, not plain damage).</summary>
    public bool BurnedDown { get; private set; }
    public static readonly List<Breakable> All = new();

    Node3D Root => GetParent() as Node3D;
    readonly List<GeometryInstance3D> _meshes = new();
    readonly List<CollisionShape3D> _shapes = new();
    readonly List<CsgShape3D> _csgCollide = new();
    StandardMaterial3D _overlay;
    CpuParticles3D _fire;
    float _burnT, _detonateT = -1f;
    Node _lastSource;
    Aabb _box;

    public override void _EnterTree() => All.Add(this);
    public override void _ExitTree() => All.Remove(this);

    public override void _Ready()
    {
        if (MaxHp <= 0f) MaxHp = DefaultHp(Mat);
        Hp = MaxHp;
        CallDeferred(MethodName.Gather);
    }

    public static float DefaultHp(StructMat m) => m switch
    {
        StructMat.Timber => 60f, StructMat.Rope => 1f, StructMat.Cloth => 15f, StructMat.Stone => 120f, StructMat.Ancient => float.PositiveInfinity,
        StructMat.Metal => 80f, StructMat.Ice => 50f, StructMat.Crystal => 30f, StructMat.Glass => 10f, _ => 50f,
    };

    public static bool Flammable(StructMat m) => m is StructMat.Timber or StructMat.Cloth or StructMat.Rope;
    static float CatchOf(StructMat m) => m switch { StructMat.Rope => 1.6f, StructMat.Cloth => 2f, StructMat.Timber => 0.6f, _ => 0f };

    void Gather()
    {
        var root = Root;
        if (root == null) return;
        _meshes.Clear(); _shapes.Clear();
        _meshes.AddRange(Visuals(root));
        foreach (var s in root.FindChildren("*", "CollisionShape3D", true, false).OfType<CollisionShape3D>()) _shapes.Add(s);
        _overlay = new StandardMaterial3D { Transparency = BaseMaterial3D.TransparencyEnum.Alpha, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color(1, 1, 1, 0) };
        foreach (var m in _meshes) m.MaterialOverlay = _overlay;
        _box = Bounds();
        Refresh();
    }

    /// <summary>The structure's own look: meshes and CSG shapes (CSG blocks are what the level kits build), not effects.</summary>
    static List<GeometryInstance3D> Visuals(Node3D root)
    {
        var list = root.FindChildren("*", "GeometryInstance3D", true, false).OfType<GeometryInstance3D>()
            .Where(g => g is MeshInstance3D or CsgShape3D && g.Name != "StructureFire" && g is not MultiMeshInstance3D).ToList();
        if (root is MeshInstance3D or CsgShape3D) list.Insert(0, (GeometryInstance3D)root);
        // a CSG child inside a CSG parent is part of the parent's mesh: keep only the outermost CSG shapes
        return list.Where(g => g is not CsgShape3D c || c.GetParent() is not CsgShape3D).ToList();
    }

    /// <summary>World-space bounds of the structure's meshes.</summary>
    public Aabb Bounds()
    {
        var root = Root;
        if (root == null || !root.IsInsideTree()) return new Aabb(Vector3.Zero, Vector3.Zero);
        Aabb? box = null;
        foreach (var m in _meshes.Count > 0 ? _meshes : Visuals(root))
        {
            if (!IsInstanceValid(m) || !m.IsInsideTree()) continue;
            var b = m.GlobalTransform * m.GetAabb();
            box = box == null ? b : box.Value.Merge(b);
        }
        return box ?? new Aabb(root.GlobalPosition - Vector3.One * 0.5f, Vector3.One);
    }

    public Vector3 Center => Bounds().GetCenter();

    /// <summary>Flat-plus-height distance from a point to this structure's box (0 inside).</summary>
    public float DistanceTo(Vector3 p)
    {
        var b = Bounds();
        var q = new Vector3(Mathf.Clamp(p.X, b.Position.X, b.End.X), Mathf.Clamp(p.Y, b.Position.Y, b.End.Y), Mathf.Clamp(p.Z, b.Position.Z, b.End.Z));
        return q.DistanceTo(p);
    }

    // ------------------------------------------------------------------ stimuli
    public void Receive(Stimulus s, float strength, Node source = null, Vector3 dir = default)
    {
        if (Broken) return;
        if (source != null) _lastSource = source;
        if (ReceiveMore(s, strength, source)) { Refresh(); return; }
        switch (Mat)
        {
            case StructMat.Ancient:
                if (s == Stimulus.Light) { Glow = 6f; ElementWorld.Emit(new ElementEvent(ElementEventKind.GlyphGlow, Center, 1, source, this)); }
                break;

            case StructMat.Timber or StructMat.Cloth or StructMat.Rope:
                switch (s)
                {
                    case Stimulus.Heat:
                        // wet wood has to dry first; heat this strong (a charged Pyre, lightning) boils it dry and lights it
                        if (Wet > 0f) { Wet = strength >= ElementTuning.FlashDry ? 0f : Mathf.Max(0f, Wet - 12f * strength); if (strength < ElementTuning.FlashDry) break; }
                        Heat += strength * 2f * CatchOf(Mat);
                        _heatIn = strength;
                        if (Heat >= 1f) Ignite(source);
                        _heatIn = 0f;
                        break;
                    case Stimulus.Shock when strength >= ElementTuning.ShockIgnite && Wet <= 0f: Ignite(source); break;
                    case Stimulus.Cold when Burning && strength >= 0.5f: Extinguish(); break;
                    case Stimulus.Wet: Extinguish(); Wet = ElementTuning.WetSeconds; break;
                    case Stimulus.Force: Damage((Mat == StructMat.Timber ? 14f : 30f) * strength, source); break;
                    case Stimulus.Blast: Extinguish(); Damage(90f * strength, source); break;
                }
                break;

            case StructMat.Stone:
                if (s == Stimulus.Blast) Damage(70f * strength * (Cracked ? 2f : 1f), source);
                else if (s == Stimulus.Force && strength >= 1f) Damage(30f * strength * (Cracked ? 2f : 1f), source);
                else if (s == Stimulus.Sound && Cracked && strength >= 0.8f) Damage(Hp + 1f, source);
                else if (s == Stimulus.Heat) Heat = Mathf.Min(1f, Heat + 0.3f * strength);   // scorch only
                break;

            case StructMat.Metal:
                switch (s)
                {
                    case Stimulus.Heat:
                        Heat = Mathf.Min(1.5f, Heat + strength * 0.6f); Brittle = 0f;
                        ElementWorld.Emit(new ElementEvent(ElementEventKind.Fizzle, Center, 1, source, this, Stimulus.Heat));
                        break;
                    // red-hot iron quenched by frost or water cracks (and bursts into steam); cold iron just goes brittle
                    case Stimulus.Cold or Stimulus.Wet when Heat >= ElementTuning.MetalRedHot:
                        Quench(source);
                        break;
                    case Stimulus.Cold:
                        Heat = 0f; Brittle = ElementTuning.BrittleSeconds;
                        ElementWorld.Emit(new ElementEvent(ElementEventKind.Brittle, Center, 1, source, this));
                        break;
                    case Stimulus.Shock:
                        Conduct(strength, source, new HashSet<Breakable>());
                        if (strength >= 1.5f) Heat = Mathf.Min(1.5f, Heat + 0.35f * strength);   // a heavy bolt heats the iron it runs through
                        break;
                    case Stimulus.Force or Stimulus.Sound when Brittle > 0f && strength >= 0.5f: Damage(Hp + 1f, source); break;
                    case Stimulus.Blast: Damage(Brittle > 0f ? Hp + 1f : 25f * strength, source); break;
                }
                break;

            case StructMat.Ice:
                if (s == Stimulus.Heat) Damage(40f * strength, source);
                else if (s is Stimulus.Blast) Damage(Hp + 1f, source);
                else if (s == Stimulus.Sound && strength >= 0.8f) Damage(Hp + 1f, source);
                else if (s == Stimulus.Force) Damage(25f * strength, source);
                else if (s == Stimulus.Cold) Hp = Mathf.Min(MaxHp, Hp + 20f * strength);
                break;

            case StructMat.Glass:
                if (s is Stimulus.Force or Stimulus.Blast or Stimulus.Sound) Damage(Hp + 1f, source);
                break;

            case StructMat.Crystal:
                switch (s)
                {
                    case Stimulus.Shock: AddCharge(0.5f * strength, source); break;
                    case Stimulus.Heat: AddCharge(0.35f * strength, source); break;
                    case Stimulus.Cold: Overcharge = Mathf.Max(0f, Overcharge - 0.5f * strength); break;
                    case Stimulus.Blast: AddCharge(1f, source); break;
                    case Stimulus.Force: Damage(10f * strength, source); break;
                }
                break;
        }
        Refresh();
    }

    /// <summary>All seven powers (12/04): Dawnlight, Shadow, Draw's pull and Thrum's ring on structures.
    /// Returns true when the stimulus is fully handled here.</summary>
    bool ReceiveMore(Stimulus s, float strength, Node source)
    {
        switch (s)
        {
            case Stimulus.Light:
                if (Mat == StructMat.Crystal) { AddCharge(0.25f * strength, source); Glow = Mathf.Max(Glow, 3f); }   // light wakes a crystal: it glows and gathers a little charge
                return Mat != StructMat.Ancient;   // Ancient glyphs glow in the material switch
            case Stimulus.Dark:
                if (Burning && (Temp < ElementTuning.SnuffTemp || Mat is StructMat.Cloth or StructMat.Rope)) Extinguish();   // a candle-sized fire goes out; a roaring beam doesn't
                if (Mat == StructMat.Crystal) { Overcharge = Mathf.Max(0f, Overcharge - 0.5f * strength); Glow = 0f; }       // the dark drinks a crystal's light
                if (Mat == StructMat.Ancient) ElementWorld.Emit(new ElementEvent(ElementEventKind.Fizzle, Center, 0, source, this, Stimulus.Dark));   // the old glyphs never answer the dark
                return true;
            case Stimulus.Pull:
                // Draw tears down what is already giving: a cracked piece, a rope; anything else feels a tug (Force handles damage)
                if (strength >= 1f && (Cracked || Mat == StructMat.Rope)) { Damage(Hp + 1f, source); Pulls++; }
                else if (Mat == StructMat.Metal && Brittle > 0f && strength >= 0.5f) { Damage(Hp + 1f, source); Pulls++; }
                return true;
            case Stimulus.Sound:
                if (Mat == StructMat.Metal && strength >= 0.5f)   // iron rings: guards in earshot come to look (a lure)
                {
                    Rings++;
                    ElementSense.Raise(ElementSense.AlertKind.Ring, Center, ElementTuning.RingReach, source);
                }
                if (Mat == StructMat.Crystal && strength >= 0.8f) Overcharge = 0f;   // Thrum detunes a crystal: an overcharge bleeds away safely
                return false;   // the material switch still shatters brittle and cracked things
        }
        return false;
    }
    public static int Pulls { get; private set; }
    public static int Rings { get; private set; }

    /// <summary>A weapon or body hit. Heavy = a heavy or charged swing. Returns the damage that landed.</summary>
    public float Strike(float damage, bool heavy, Node source = null)
    {
        if (Broken) return 0f;
        float mult = Mat switch
        {
            StructMat.Timber => heavy ? 1f : 0.5f,
            StructMat.Cloth => 1f,
            StructMat.Rope => 1000f,                                   // any blade cuts a rope
            StructMat.Stone => heavy ? (Cracked ? 1f : 0.4f) : 0.05f,
            StructMat.Metal => Brittle > 0f ? 1000f : 0.05f,
            StructMat.Ice => heavy ? 1.2f : 0.6f,
            StructMat.Glass => 1000f,
            StructMat.Crystal => 0.5f,
            _ => 0f,
        };
        float d = damage * mult;
        Damage(d, source);
        return d;
    }

    void AddCharge(float amount, Node source)
    {
        Overcharge += amount;
        ElementWorld.Emit(new ElementEvent(ElementEventKind.Overcharge, Center, 1, source, this));
        if (Overcharge >= 1f && _detonateT < 0f) _detonateT = ElementTuning.CrystalChainDelay;
    }

    /// <summary>Shock walks through this metal into every metal or crystal structure touching it, into the ground cells
    /// under it, and into bodies leaning on it.</summary>
    internal void Conduct(float strength, Node source, HashSet<Breakable> seen)
    {
        if (!seen.Add(this) || Broken) return;
        Charged = ElementTuning.ChargeSeconds;
        var box = Bounds().Grow(0.35f);
        foreach (var o in All.ToArray())
        {
            if (seen.Contains(o) || o.Broken || !o.IsInsideTree()) continue;
            if (o.Mat is not (StructMat.Metal or StructMat.Crystal)) continue;
            if (!box.Intersects(o.Bounds())) continue;
            if (o.Mat == StructMat.Metal) o.Conduct(strength, source, seen);
            else { seen.Add(o); o.AddCharge(0.5f * strength, source); o.Refresh(); }
        }
        ElementWorld.ShockTouching(box, strength, source);
        Refresh();
    }

    public void Ignite(Node source = null)
    {
        if (Broken || Burning || !Flammable(Mat) || Wet > 0f) return;
        if (ElementWorld.Raining && Outdoors && Mat != StructMat.Timber) return;
        Burning = true; Heat = 1f; _burnT = 0f;
        Temp = Mathf.Max(Mat == StructMat.Cloth ? 0.7f : 0.75f, _heatIn > 0f ? Stimuli.TempFromHeat(_heatIn) : 0f);
        if (source != null) _lastSource = source;
        ElementWorld.Emit(new ElementEvent(ElementEventKind.StructureIgnite, Center, 1, source, this));
        Refresh();
    }

    public void Extinguish()
    {
        if (!Burning) return;
        Burning = false; Heat = 0f;
        Refresh();
    }

    public void Damage(float amount, Node source = null)
    {
        if (Broken || Mat == StructMat.Ancient || amount <= 0f) return;
        Hp -= amount;
        if (source != null) _lastSource = source;
        // stone cracks before it gives: past half its strength it shows cracks (and Thrum's ring can finish it)
        if (Mat == StructMat.Stone && !Cracked && Hp > 0f && Hp < MaxHp * 0.5f) { Cracked = true; Refresh(); }
        if (Hp <= 0f) Break();
    }

    // ------------------------------------------------------------------ time
    public void Tick(float dt, ElementGrid grid)
    {
        if (Broken) return;
        if (Wet > 0f && !(ElementWorld.Raining && Outdoors)) Wet = Mathf.Max(0f, Wet - dt);
        if (ElementWorld.Raining && Outdoors && Flammable(Mat)) Wet = Mathf.Max(Wet, 1f);
        if (Brittle > 0f) Brittle = Mathf.Max(0f, Brittle - dt);
        if (Humming > 0f) { Humming = Mathf.Max(0f, Humming - dt); if (Humming <= 0f) Refresh(); }
        if (Charged > 0f) Charged = Mathf.Max(0f, Charged - dt);
        if (Glow > 0f) Glow = Mathf.Max(0f, Glow - dt);
        if (!Burning && Heat > 0f && Mat != StructMat.Metal) Heat = Mathf.Max(0f, Heat - ElementTuning.CoolPerSec * dt);
        if (Mat == StructMat.Metal && Heat > 0f) Heat = Mathf.Max(0f, Heat - 0.08f * dt);
        if (Mat == StructMat.Crystal && Overcharge > 0f && _detonateT < 0f) Overcharge = Mathf.Max(0f, Overcharge - 0.04f * dt);

        if (_detonateT >= 0f)
        {
            _detonateT -= dt;
            if (_detonateT < 0f) { Detonate(); return; }
        }

        var b = Bounds();
        var foot = new Vector3(b.GetCenter().X, b.Position.Y, b.GetCenter().Z);
        // a crystal (a blasting charge) sitting in fire fills until it blows: a fuse of dry brush can reach it
        if (grid != null && Mat == StructMat.Crystal && grid.At(foot) is { Burning: true }) AddCharge(0.6f * dt, grid.At(foot).By);
        if (grid != null && Flammable(Mat) && !Burning)
        {
            var under = grid.At(foot);
            if (under != null && under.Burning) { Heat += 0.8f * CatchOf(Mat) * dt; if (Heat >= 1f) Ignite(under.By); }
        }
        if (Hot) HotTick(dt, grid, b);
        if (Burning)
        {
            _burnT += dt;
            if (Wet > 0f) { Extinguish(); return; }
            if (grid != null && grid.DouseScale > 1f && Outdoors && grid.DouseAt(foot) is > 1f and var help && _burnT >= ElementTuning.BrigadeSeconds / help) { Extinguish(); return; }   // 12/30: the city's fire carts get there
            if (Mat == StructMat.Rope) { if (_burnT >= ElementTuning.RopeBurnSeconds) Damage(Hp + 1f, _lastSource); }
            else Damage(ElementTuning.TimberBurnDps * (Mat == StructMat.Cloth ? 2.5f : 1f) * Mathf.Max(1f, Temp / 0.75f) * dt, _lastSource);   // a hotter fire eats it faster
            Temp = Mathf.MoveToward(Temp, (Mat == StructMat.Cloth ? 0.7f : 0.75f) + (Outdoors ? ElementWorld.Grid.Wind.Length() * ElementTuning.WindTemp : 0f), ElementTuning.TempRelax * dt);
            // a burning structure lights the ground under and beside it, and anything flammable leaning on it
            if (grid != null)
                foreach (var c in grid.In(foot, Mathf.Max(b.Size.X, b.Size.Z) * 0.5f + 0.6f))
                    if (Stimuli.Flammable(c.Now) && !c.Burning && !c.IsWet) { c.Heat += 0.7f * dt; if (c.Heat >= 1f) grid.Ignite(c, _lastSource); }
            var reach = b.Grow(ElementTuning.StructureSpreadReach * 0.5f);
            foreach (var o in All.ToArray())
                if (o != this && !o.Broken && !o.Burning && Flammable(o.Mat) && reach.Intersects(o.Bounds()))
                { o.Heat += 0.5f * CatchOf(o.Mat) * dt; if (o.Heat >= 1f) o.Ignite(_lastSource); }
        }
        Refresh();
    }

    void Detonate()
    {
        if (Broken) return;
        var at = Center;
        Overcharge = 0f; _detonateT = -1f;
        ElementWorld.Emit(new ElementEvent(ElementEventKind.Detonate, at, 1, _lastSource, this));
        Break();
        ElementWorld.Blast(at, ElementTuning.CrystalBlastRadius, 1f, _lastSource);
    }

    // ------------------------------------------------------------------ breaking
    public void Break()
    {
        if (Broken || Mat == StructMat.Ancient) return;
        Broken = true;
        bool wasBurning = Burning;
        BurnedDown = wasBurning;
        Burning = false;
        ElementLedger.Broke(this);
        var box = Bounds();
        foreach (var m in _meshes) if (IsInstanceValid(m)) m.Visible = false;
        foreach (var s in _shapes) if (IsInstanceValid(s)) s.SetDeferred(CollisionShape3D.PropertyName.Disabled, true);
        foreach (var m in _meshes) if (m is CsgShape3D csg && IsInstanceValid(csg) && csg.UseCollision) { _csgCollide.Add(csg); csg.SetDeferred(CsgShape3D.PropertyName.UseCollision, false); }
        if (_fire != null) _fire.Emitting = false;
        if (Holds != null && IsInstanceValid(Holds)) { Holds.Freeze = false; Holds.Sleeping = false; }
        ElementWorld.SpawnDebris(this, box, wasBurning);
        if (wasBurning) ElementWorld.DropFire(box, _lastSource);   // a burning loft or awning drops its fire on what is under it
        if (Owned) PropertyDamaged?.Invoke(this, _lastSource);
        ElementWorld.Emit(new ElementEvent(ElementEventKind.StructureBreak, box.GetCenter(), 1, _lastSource, this));
        Broke?.Invoke(this);
        // whatever rested only on broken supports comes down
        foreach (var o in All.ToArray())
            if (!o.Broken && o.SupportedBy.Count > 0 && o.SupportedBy.All(sp => sp.Broken))
                o.CallDeferred(MethodName.Collapse);
    }

    void Collapse()
    {
        if (Broken) return;
        var box = Bounds();
        Hp = 0f; Break();
        ElementWorld.Crush(box, Mat, _lastSource);   // it falls: onto what is under it, and anyone there
    }

    /// <summary>Structure refinement (12/04): pieces that rest on others (bottom within 0.2 m of another's top,
    /// footprints overlapping) are supported by them, so a level only has to place its pieces. Existing supports stay.</summary>
    public static int AutoSupport(IEnumerable<Breakable> pieces)
    {
        var list = pieces.Where(b => b != null && IsInstanceValid(b)).ToList();
        int n = 0;
        foreach (var a in list)
        {
            var ab = a.Bounds();
            if (ab.Position.Y < 0.3f + list.Min(x => x.Bounds().Position.Y)) continue;   // on the ground
            foreach (var b in list)
            {
                if (a == b || a.SupportedBy.Contains(b)) continue;
                var bb = b.Bounds();
                if (Mathf.Abs(ab.Position.Y - bb.End.Y) > 0.2f) continue;
                if (!new Rect2(ab.Position.X, ab.Position.Z, ab.Size.X, ab.Size.Z).Intersects(new Rect2(bb.Position.X, bb.Position.Z, bb.Size.X, bb.Size.Z))) continue;
                a.SupportedBy.Add(b); n++;
            }
        }
        return n;
    }

    /// <summary>A save put back: broken (burnt down or not), quietly. No debris, no events, no law, nothing falls.</summary>
    public void LoadBroken(bool burnt)
    {
        if (Broken || Mat == StructMat.Ancient) return;
        Broken = true; BurnedDown = burnt; Burning = false; Hp = 0f;
        foreach (var m in _meshes.Count > 0 ? _meshes : Visuals(Root)) if (IsInstanceValid(m)) m.Visible = false;
        foreach (var s in _shapes) if (IsInstanceValid(s)) s.SetDeferred(CollisionShape3D.PropertyName.Disabled, true);
        foreach (var m in _meshes.Count > 0 ? _meshes : Visuals(Root))
            if (m is CsgShape3D csg && IsInstanceValid(csg) && csg.UseCollision) { _csgCollide.Add(csg); csg.SetDeferred(CsgShape3D.PropertyName.UseCollision, false); }
        if (_fire != null) _fire.Emitting = false;
    }

    /// <summary>The King's Restoration (and the sandbox reset): whole again, every state cleared.</summary>
    public void Restore()
    {
        Broken = false; Burning = false; BurnedDown = false; Hp = MaxHp; Heat = Wet = Brittle = Charged = Overcharge = Glow = 0f; _detonateT = -1f;
        foreach (var m in _meshes) if (IsInstanceValid(m)) m.Visible = true;
        foreach (var s in _shapes) if (IsInstanceValid(s)) s.SetDeferred(CollisionShape3D.PropertyName.Disabled, false);
        foreach (var c in _csgCollide) if (IsInstanceValid(c)) c.SetDeferred(CsgShape3D.PropertyName.UseCollision, true);
        _csgCollide.Clear();
        Refresh();
    }

    // ------------------------------------------------------------------ look
    /// <summary>States read in the world, never as icons: orange glow while burning, dark sheen when wet, white frost when
    /// brittle, red when hot, cyan as a crystal fills toward its limit, gold glyph light on Inheritance stone.</summary>
    /// <summary>How far through its HP a piece has burnt (0 just caught, 1 about to fall).</summary>
    public float BurnProgress => MaxHp <= 0f || float.IsInfinity(MaxHp) ? 0f : Mathf.Clamp(1f - Hp / MaxHp, 0f, 1f);

    /// <summary>Fire refinement (12/04): burning wood glows orange when it catches and chars black as it burns, the
    /// glow sinking into the cracks.</summary>
    public static Color BurnTint(float progress)
    {
        progress = Mathf.Clamp(progress, 0f, 1f);
        return new Color(1f, 0.45f, 0.1f, 0.45f).Lerp(new Color(0.28f, 0.08f, 0.02f, 0.8f), progress);
    }

    void Refresh()
    {
        if (_overlay == null || Broken) return;
        Color c = new(1, 1, 1, 0);
        if (Burning) c = BurnTint(BurnProgress);
        else if (Mat == StructMat.Crystal && Overcharge > 0.05f) c = new Color(0.4f, 0.95f, 1f, Mathf.Clamp(Overcharge, 0.15f, 0.85f));
        else if (Glow > 0f) c = new Color(0.45f, 0.95f, 1f, 0.55f * Mathf.Clamp(Glow, 0f, 1f));   // Inheritance seams glow cyan (art kit)
        else if (Charged > 0f) c = new Color(0.55f, 0.85f, 1f, 0.5f);
        else if (Humming > 0f) c = new Color(0.7f, 0.5f, 1f, 0.45f);   // the hum before a strike
        else if (Brittle > 0f) c = new Color(0.85f, 0.95f, 1f, 0.5f);
        else if (Hot) c = new Color(1f, 0.25f, 0.1f).Lerp(new Color(1f, 0.95f, 0.82f), Mathf.Clamp((Heat - 0.5f) / 1f, 0f, 1f)) with { A = Mathf.Clamp(0.25f + 0.45f * Heat, 0f, 0.85f) };   // red-hot to white-hot
        else if (Wet > 0f) c = new Color(0.1f, 0.18f, 0.3f, 0.35f);
        else if (Heat > 0.2f && Mat == StructMat.Stone) c = new Color(0.1f, 0.08f, 0.06f, 0.3f * Heat);
        else if (Stage > 0 && Mat is StructMat.Stone or StructMat.Timber) c = new Color(0.12f, 0.1f, 0.08f, 0.15f * Stage);   // placeholder until the s1-s3 meshes
        if (Mat == StructMat.Ice && MaxHp > 0f) c = c.A > 0f ? c : new Color(0.8f, 0.95f, 1f, 0.25f * (1f - Hp / MaxHp));
        _overlay.AlbedoColor = c;
        _overlay.EmissionEnabled = c.A > 0f && (Burning || Glow > 0f || Overcharge > 0.05f || Charged > 0f || Hot || Humming > 0f);
        _overlay.Emission = new Color(c.R, c.G, c.B);
        _overlay.EmissionEnergyMultiplier = Burning ? 2.5f : 1.5f;
        // the building fire is the VFX director's fx_fire_l (ElementView.Effects); the old emitter stays only without one
        if (Burning && _fire == null && Root != null && Remiris.Vfx.VfxDirector.Instance == null) _fire = ElementView.FireBurst(Root, _box.Size);
        if (_fire != null)
        {
            _fire.Emitting = Burning;
            if (Burning && Root != null) _fire.GlobalPosition = Bounds().GetCenter() + Vector3.Up * Bounds().Size.Y * 0.3f;
        }
    }
}
