using Godot;
using Remiris.Combat;
using Remiris.Inventory;
using Remiris.Items;
using Remiris.Shared;

namespace Remiris.Player;

/// <summary>Ramiris tech weapons in the hand (12/11 polish) [DRAFT - Claude]: a small primitive model per weapon that
/// rides the hand holding it (off hand by default), its crystal glowing with the cell's charge (dim when spent, bright
/// when full). Shard Sling: a brass wire cradle round a pale crystal. Hum Bow: a short horn recurve with a crystal rod
/// for a string. Scatter Bell: a cloudy crystal bell on an iron handle. Proxy art can replace these later (same node).</summary>
public partial class EquipmentVisuals
{
    Node3D _tech;
    StandardMaterial3D _techCrystal;
    Remiris.Field.Hand _techHand;
    string _techId = "";
    public string ShownTechId => _techId;

    static readonly Color Crystal = new(0.62f, 0.86f, 1f);
    static readonly Color Horn = new(0.2f, 0.15f, 0.12f);

    void RefreshTech()
    {
        ItemInstance held = null; Remiris.Field.Hand hand = Remiris.Field.Hand.Left;
        if (TechWeapons.Is(_inv?.LeftHand?.Def)) { held = _inv.LeftHand; hand = Remiris.Field.Hand.Left; }
        else if (TechWeapons.Is(_inv?.RightHand?.Def)) { held = _inv.RightHand; hand = Remiris.Field.Hand.Right; }
        string id = held?.Def.Id ?? "";
        if (id == _techId && (_tech == null) == (id == "")) { _techHand = hand; return; }
        _tech?.QueueFree(); _tech = null; _techId = id; _techHand = hand;
        if (id == "") return;
        _tech = new Node3D { Name = "TechWeapon", TopLevel = true };
        AddChild(_tech);
        _techCrystal = new StandardMaterial3D { AlbedoColor = new Color(Crystal, 0.8f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            EmissionEnabled = true, Emission = Crystal, EmissionEnergyMultiplier = 1.5f, Roughness = 0.1f };
        void Add(Mesh m, Color c, Vector3 p, Vector3? rot = null, float metal = 0.5f)
        {
            var mi = Mesh(m, c, p, metal);
            if (rot.HasValue) mi.Rotation = rot.Value;
            _tech.AddChild(mi);
        }
        void Glow(Mesh m, Vector3 p, Vector3? rot = null)
        {
            var mi = new MeshInstance3D { Mesh = m, Position = p, MaterialOverride = _techCrystal, Rotation = rot ?? Vector3.Zero };
            _tech.AddChild(mi);
        }
        var along = new Vector3(Mathf.Pi / 2f, 0, 0);
        switch (TechWeapons.Of(held.Def).Kind)
        {
            case TechWeapons.Kind.Sling:
                Add(new TorusMesh { InnerRadius = 0.05f, OuterRadius = 0.062f, Rings = 12, RingSegments = 4 }, PolarityVisuals.OldBrass, new Vector3(0, 0, -0.06f), along, 0.8f);
                Add(new TorusMesh { InnerRadius = 0.05f, OuterRadius = 0.062f, Rings = 12, RingSegments = 4 }, PolarityVisuals.OldBrass, new Vector3(0, 0, -0.06f), new Vector3(Mathf.Pi / 2f, Mathf.Pi / 2f, 0), 0.8f);
                Glow(new CylinderMesh { TopRadius = 0f, BottomRadius = 0.035f, Height = 0.12f, RadialSegments = 6, Rings = 1 }, new Vector3(0, 0, -0.1f), new Vector3(-Mathf.Pi / 2f, 0, 0));
                Add(new TorusMesh { InnerRadius = 0.035f, OuterRadius = 0.045f, Rings = 10, RingSegments = 4 }, Leather, new Vector3(0, 0, 0.02f), Vector3.Zero, 0f);
                break;
            case TechWeapons.Kind.Bow:
                // grip in the hand, limbs up and down (the bow is held upright), crystal rod as the string
                Add(new CylinderMesh { TopRadius = 0.022f, BottomRadius = 0.022f, Height = 0.14f }, Leather, Vector3.Zero, null, 0f);
                Add(new BoxMesh { Size = new Vector3(0.025f, 0.42f, 0.035f) }, Horn, new Vector3(0, 0.27f, -0.05f), new Vector3(0.28f, 0, 0), 0.2f);
                Add(new BoxMesh { Size = new Vector3(0.025f, 0.42f, 0.035f) }, Horn, new Vector3(0, -0.27f, -0.05f), new Vector3(-0.28f, 0, 0), 0.2f);
                Glow(new CylinderMesh { TopRadius = 0.008f, BottomRadius = 0.008f, Height = 0.86f, RadialSegments = 6, Rings = 1 }, new Vector3(0, 0, 0.06f));
                break;
            default:   // Scatter Bell
                Add(new CylinderMesh { TopRadius = 0.02f, BottomRadius = 0.022f, Height = 0.16f }, PolarityVisuals.Basalt, new Vector3(0, 0, 0.02f), along, 0.6f);
                Glow(new CylinderMesh { TopRadius = 0.045f, BottomRadius = 0.11f, Height = 0.16f, RadialSegments = 12, Rings = 1 }, new Vector3(0, 0, -0.14f), new Vector3(-Mathf.Pi / 2f, 0, 0));
                Add(new SphereMesh { Radius = 0.025f, Height = 0.05f, RadialSegments = 8, Rings = 4 }, PolarityVisuals.Basalt, new Vector3(0, 0, -0.24f));
                break;
        }
    }

    void FollowTech()
    {
        if (_tech == null) return;
        _tech.Visible = !Stowed;
        var a = HandAnchor?.Invoke(_techHand);
        if (a != null && GodotObject.IsInstanceValid(a)) _tech.GlobalTransform = a.GlobalTransform;
        else if (_hand != null) _tech.GlobalTransform = _hand.GlobalTransform.Translated(new Vector3(_techHand == Remiris.Field.Hand.Right ? 0.5f : -0.5f, 0, 0));
        var held = _techHand == Remiris.Field.Hand.Left ? _inv?.LeftHand : _inv?.RightHand;
        if (held != null && _techCrystal != null && held.Def.MagazineCapacity > 0f)
            _techCrystal.EmissionEnergyMultiplier = 0.3f + 2.2f * Mathf.Clamp(held.Charge / held.Def.MagazineCapacity, 0f, 1f);   // the cell's charge glows
    }
}
