using System.Collections.Generic;
using Godot;
using Remiris.Inventory;
using Remiris.Items;
using Remiris.Shared;

namespace Remiris.Player;

/// <summary>
/// Visible equipment on the player capsule (BUILD_CONTEXT "Inventory Tab drag-and-drop panel + visible equipment").
/// PROTOTYPE placeholder meshes — no art yet: the equipped weapon is built in the hand (WeaponPivot, swung by
/// StanceCombat), one silhouette per weapon class; the equipped magazine crystal sits in a holster on the left hip and
/// glows in its polarity color; carried consumables show as up to 3 pouches / vials on the belt.
/// </summary>
public partial class EquipmentVisuals : Node3D
{
    public static readonly Color Steel = new(0.75f, 0.78f, 0.82f);
    public static readonly Color Leather = new(0.23f, 0.17f, 0.13f);

    Node3D _hand;
    InventoryComponent _inv;
    Node3D _weapon, _holster, _belt;
    MeshInstance3D _crystal;

    public WeaponClass ShownWeaponClass { get; private set; }
    public string ShownWeaponId { get; private set; } = "";
    public bool CrystalVisible => _crystal != null && _crystal.Visible;
    public Color CrystalColor { get; private set; }
    public int PouchCount { get; private set; }
    public int WeaponMeshCount => _weapon?.GetChildCount() ?? 0;
    /// <summary>v5: a glowing orb in a hand, tinted with the hand's element. v5.7: no focus item - the orb shows in each
    /// hand whose power is live (HandPower; the right always, the left while no weapon is drawn).</summary>
    public System.Func<Remiris.Field.Hand, Color> FocusColor;
    public System.Func<Remiris.Field.Hand, bool> HandPower;
    readonly MeshInstance3D[] _orbs = new MeshInstance3D[2];
    public bool FocusVisible(Remiris.Field.Hand h) => _orbs[(int)h] != null && _orbs[(int)h].Visible;
    public Color FocusShown(Remiris.Field.Hand h) => _orbs[(int)h] != null ? ((StandardMaterial3D)_orbs[(int)h].MaterialOverride).Emission : Colors.Black;

    MeshInstance3D _beltRing;
    float _pouchR = 0.45f, _pouchY = 0.86f;
    /// <summary>Set by <see cref="Remiris.Characters.HumanRig"/>: the hand joints the weapon and power orbs follow. Null = the old fixed spots.</summary>
    public System.Func<Remiris.Field.Hand, Node3D> HandAnchor;
    public bool FollowsHands => HandAnchor != null;

    public void Setup(Node3D hand, InventoryComponent inv)
    {
        _hand = hand; _inv = inv;
        // belt + holster are permanent; the crystal and pouches change
        _beltRing = Mesh(new CylinderMesh { TopRadius = 0.415f, BottomRadius = 0.415f, Height = 0.07f }, Leather, new Vector3(0, 0.93f, 0));
        AddChild(_beltRing);
        _holster = new Node3D { Position = new Vector3(-0.47f, 0.86f, -0.05f) };
        AddChild(_holster);
        _holster.AddChild(Mesh(new BoxMesh { Size = new Vector3(0.1f, 0.14f, 0.1f) }, PolarityVisuals.Basalt, new Vector3(0, -0.04f, 0)));
        _crystal = Mesh(new CylinderMesh { TopRadius = 0.0f, BottomRadius = 0.065f, Height = 0.26f, RadialSegments = 6, Rings = 1 }, Colors.White, new Vector3(0, 0.12f, 0));
        _holster.AddChild(_crystal);
        _belt = new Node3D();
        AddChild(_belt);
        for (int i = 0; i < 2; i++)
        {
            // v10 grounded look: a soft glow wisp at the hand (billboard, additive), not a solid bright ball
            var orb = Mesh(new QuadMesh { Size = Vector2.One * 0.26f }, Colors.White, new Vector3(i == 0 ? -0.42f : 0.42f, 1.12f, -0.28f), 0f);
            var m = (StandardMaterial3D)orb.MaterialOverride; m.EmissionEnabled = true; m.EmissionEnergyMultiplier = 1.2f;
            m.Transparency = BaseMaterial3D.TransparencyEnum.Alpha; m.BlendMode = BaseMaterial3D.BlendModeEnum.Add;
            m.ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded; m.BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled;
            m.AlbedoTexture = Remiris.Field.PowerLook.SoftDot();
            orb.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            orb.Name = i == 0 ? "FocusLeft" : "FocusRight";
            AddChild(orb);
            _orbs[i] = orb;
        }
        inv.WeaponChanged += _ => Refresh();
        inv.HandsChanged += Refresh;
        inv.MagazineChanged += _ => Refresh();
        inv.Changed += RefreshPouches;
        Refresh();
    }

    public void Refresh()
    {
        BuildWeapon(_inv.EquippedWeapon?.Def);
        RefreshTech();   // 12/11: a tech weapon rides the hand that holds it
        // the weapon mesh follows the hand that holds it (left by default; a two-handed maul sits centre-left)
        if (_hand != null) _hand.Position = new Vector3(_inv.WeaponHand == EquipSlot.RightHand && !_inv.TwoHandedEquipped ? 0.25f : -0.25f, _hand.Position.Y, _hand.Position.Z);
        UpdateOrbs();
        var mag = _inv.EquippedMagazine?.Def;
        _crystal.Visible = mag != null;
        if (mag != null)
        {
            CrystalColor = PolarityVisuals.Color(mag.MagazinePolarity);
            var m = (StandardMaterial3D)_crystal.MaterialOverride;
            m.AlbedoColor = CrystalColor; m.EmissionEnabled = true; m.Emission = CrystalColor; m.EmissionEnergyMultiplier = 1.6f;
        }
        RefreshPouches();
    }

    /// <summary>Refit the belt, holster and pouches to a slimmer body (the human rig's waist) instead of the 0.41 m capsule.</summary>
    public void FitBody(float waistRadius, float beltY)
    {
        if (_beltRing?.Mesh is CylinderMesh cm) { cm.TopRadius = waistRadius; cm.BottomRadius = waistRadius; }
        if (_beltRing != null) { _beltRing.Position = new Vector3(0, beltY, 0); _beltRing.Scale = new Vector3(1f, 1f, 0.72f); }
        if (_holster != null) _holster.Position = new Vector3(-(waistRadius + 0.05f), beltY - 0.07f, -0.02f);
        _pouchR = waistRadius * 0.85f + 0.04f; _pouchY = beltY - 0.07f;
        if (_inv != null) RefreshPouches();
    }

    /// <summary>v9 co-op emotes: the drawn weapon and the power orbs are put away while set (a wave, a high five).</summary>
    public bool Stowed;

    public override void _Process(double delta)
    {
        UpdateOrbs();
        FollowHands();
        FollowTech();
        if (_weapon != null && _weapon.Visible == Stowed) _weapon.Visible = !Stowed;
        if (Stowed) foreach (var o in _orbs) if (o != null) o.Visible = false;
    }

    /// <summary>Combat 12/04 (art thread): while a PL_ clip drives the hand, the weapon hangs as the clips were authored, blade
    /// along the grip socket's +Y like ProxyFoe's bosses. GameGrip's half turn and the pivot's Rx(-90) cancel out under it.</summary>
    public System.Func<bool> GripOnClip;
    public static readonly Transform3D ClipMount = new(new Basis(Vector3.Up, Mathf.Pi) * new Basis(Vector3.Right, Mathf.Pi / 2f), Vector3.Zero);

    /// <summary>The weapon rides in its hand and each power orb sits just in front of its palm.</summary>
    void FollowHands()
    {
        if (HandAnchor == null || _inv == null) return;
        var wh = _inv.WeaponHand == EquipSlot.RightHand && !_inv.TwoHandedEquipped ? Remiris.Field.Hand.Right : Remiris.Field.Hand.Left;
        var a = HandAnchor(wh);
        if (_hand != null && a != null && GodotObject.IsInstanceValid(a)) _hand.GlobalTransform = GripOnClip?.Invoke() == true ? a.GlobalTransform * ClipMount : a.GlobalTransform;
        for (int i = 0; i < 2; i++)
        {
            var h = HandAnchor((Remiris.Field.Hand)i);
            if (h == null || !GodotObject.IsInstanceValid(h) || _orbs[i] == null) continue;
            _orbs[i].GlobalPosition = h.GlobalTransform * new Vector3(0, -0.1f, -0.09f);
        }
    }

    // v10 clean-up (12/04): the casters up the parent chain, found once (the walk built a NodePath per ancestor per frame)
    readonly List<Remiris.Field.PolarityCaster> _casters = new();
    static readonly NodePath CasterPath = "PolarityCaster";
    bool _castersFound;
    int _casterAge;
    List<Remiris.Field.PolarityCaster> Casters()
    {
        if (_castersFound && ++_casterAge < 30 && _casters.TrueForAll(c => IsInstanceValid(c) && c.IsInsideTree())) return _casters;   // looked for again twice a second, so a caster added later is found
        _casterAge = 0;
        _casters.Clear();
        for (Node n = this; n != null; n = n.GetParent())
            if (n.GetNodeOrNull<Remiris.Field.PolarityCaster>(CasterPath) is { } c) _casters.Add(c);
        _castersFound = true;
        return _casters;
    }

    void UpdateOrbs()
    {
        if (_inv == null) return;
        for (int i = 0; i < 2; i++)
        {
            var h = (Remiris.Field.Hand)i;
            bool on = HandPower?.Invoke(h) ?? false;
            bool dial = false;
            foreach (var caster in Casters())
            {
                var seal = caster.SealOf(h);
                if (seal != null && seal.Visible) { dial = true; break; }
            }
            _orbs[i].Visible = on && !dial;
            if (!on) continue;
            var c = FocusColor?.Invoke(h) ?? Colors.White;
            var m = (StandardMaterial3D)_orbs[i].MaterialOverride;
            m.AlbedoColor = new Color(c, 0.6f); m.Emission = c;
        }
    }

    void RefreshPouches()
    {
        foreach (var c in _belt.GetChildren()) c.QueueFree();
        var stacks = new List<ItemInstance>();
        foreach (var p in _inv.Items) if (p.Item.Def.Category == ItemCategory.Consumable) stacks.Add(p.Item);
        PouchCount = Mathf.Min(3, stacks.Count);
        for (int i = 0; i < PouchCount; i++)
        {
            float a = Mathf.DegToRad(55f + i * 30f);   // along the right hip of the belt
            var pos = new Vector3(Mathf.Sin(a) * _pouchR, _pouchY, -Mathf.Cos(a) * _pouchR);
            bool vial = stacks[i].Def.Id == ItemDatabase.EchoVial;
            var mesh = vial ? (Mesh)new CylinderMesh { TopRadius = 0.035f, BottomRadius = 0.035f, Height = 0.14f }
                            : new BoxMesh { Size = new Vector3(0.12f, 0.12f, 0.07f) };
            var col = vial ? new Color(0.75f, 0.85f, 0.9f) : PolarityVisuals.LampAmber.Darkened(0.35f);
            var mi = Mesh(mesh, col, pos);
            mi.Rotation = new Vector3(0, -a, 0);
            _belt.AddChild(mi);
        }
    }

    void BuildWeapon(ItemDefinition w)
    {
        _weapon?.QueueFree();
        _weapon = new Node3D { Name = "EquippedWeapon" };
        _hand.AddChild(_weapon);
        ShownWeaponClass = w?.Class ?? WeaponClass.None;
        ShownWeaponId = w?.Id ?? "";
        if (w == null) return;
        var along = new Vector3(Mathf.Pi / 2f, 0, 0);   // CylinderMesh is Y-up; weapons point down -Z from the hand
        void Add(Mesh m, Color c, Vector3 p, Vector3? rot = null, float metal = 0.6f)
        {
            var mi = Mesh(m, c, p, metal);
            if (rot.HasValue) mi.Rotation = rot.Value;
            _weapon.AddChild(mi);
        }
        var grip = new CylinderMesh { TopRadius = 0.025f, BottomRadius = 0.025f, Height = 0.2f };
        switch (w.Class)
        {
            case WeaponClass.Slash:   // Street Cleaver: broad flat chopping blade
                Add(grip, Leather, new Vector3(0, 0, 0.02f), along, 0f);
                Add(new BoxMesh { Size = new Vector3(0.14f, 0.04f, 0.05f) }, PolarityVisuals.OldBrass, new Vector3(0, 0, -0.1f));
                Add(new BoxMesh { Size = new Vector3(0.03f, 0.17f, 0.72f) }, Steel, new Vector3(0, 0.02f, -0.48f));
                break;
            case WeaponClass.Pierce:  // Guard Flechette: long thin spike, brass cup guard
                Add(grip, Leather, new Vector3(0, 0, 0.02f), along, 0f);
                Add(new CylinderMesh { TopRadius = 0.07f, BottomRadius = 0.03f, Height = 0.06f }, PolarityVisuals.OldBrass, new Vector3(0, 0, -0.1f), along);
                Add(new CylinderMesh { TopRadius = 0.0f, BottomRadius = 0.018f, Height = 1.15f }, Steel, new Vector3(0, 0, -0.7f), new Vector3(-Mathf.Pi / 2f, 0, 0));
                break;
            case WeaponClass.Jab:     // Dusk Needle: short dark stiletto
                Add(new CylinderMesh { TopRadius = 0.02f, BottomRadius = 0.02f, Height = 0.14f }, PolarityVisuals.Basalt, new Vector3(0, 0, 0.02f), along, 0f);
                Add(new BoxMesh { Size = new Vector3(0.08f, 0.02f, 0.02f) }, PolarityVisuals.Slate, new Vector3(0, 0, -0.06f));
                Add(new CylinderMesh { TopRadius = 0.0f, BottomRadius = 0.016f, Height = 0.42f }, PolarityVisuals.Slate.Lightened(0.2f), new Vector3(0, 0, -0.28f), new Vector3(-Mathf.Pi / 2f, 0, 0));
                break;
            case WeaponClass.Blunt:   // Iron Maul: long haft, heavy block head
                Add(new CylinderMesh { TopRadius = 0.028f, BottomRadius = 0.028f, Height = 1.0f }, PolarityVisuals.Timber, new Vector3(0, 0, -0.38f), along, 0f);
                Add(new BoxMesh { Size = new Vector3(0.2f, 0.32f, 0.2f) }, PolarityVisuals.Basalt.Lightened(0.15f), new Vector3(0, 0, -0.9f), null, 0.8f);
                break;
        }
        // v9 art swap: the proxy weapon in the hand; the placeholder meshes stay (tests count them) but stop rendering
        if (Remiris.Art.ProxyArt.Make(Remiris.Art.ProxyArt.WeaponFile(w.Id)) is Node3D proxy)
        {
            Remiris.Art.ProxyArt.HideGreybox(_weapon);
            Remiris.Art.ProxyArt.Mark(proxy);
            proxy.Name = "Proxy";
            proxy.Rotation = new Vector3(-Mathf.Pi / 2f, 0, 0);   // grip at the origin, blade +Y -> down -Z from the hand
            _weapon.AddChild(proxy);
        }
    }

    static MeshInstance3D Mesh(Mesh m, Color c, Vector3 pos, float metal = 0.4f) => new()
    {
        Mesh = m,
        Position = pos,
        MaterialOverride = new StandardMaterial3D { AlbedoColor = c, Metallic = metal, Roughness = 0.45f },
    };
}
