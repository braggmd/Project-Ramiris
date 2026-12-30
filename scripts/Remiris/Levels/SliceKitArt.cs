using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Art;

namespace Remiris.Levels;

/// <summary>v10 (art thread, 12/04): the Act 2 opening rooms (act2_spaces) lose their greybox. Each talk spot's grey pillar
/// gets the person who speaks there, and each obstacle box gets its model (pieces A2_*, vault act2_rooms.py). Pillars and boxes
/// stay as they were for logic and collision (obstacles keep colliding, speakers never did); only their render goes.
/// Who wears what (as the Festival): townsfolk wear the folk models; Rhen, the priests and the Cult handler their animated
/// bodies; Katrina the HumanRig in her colours. A spot without a person (the ransom note) gets a prop. With the art set off,
/// or for a spot or box not listed here (slice_spaces), nothing changes.</summary>
public partial class SliceKit
{
    public int ArtDressed { get; private set; }

    /// <summary>Talk spot id -> (kind, a, b) as FestivalCourse.Body: folk = place, job; anim = model; cast = shirt, legs; piece = id.</summary>
    public static readonly Dictionary<string, (string kind, string a, string b)> SpotLooks = new()
    {
        ["a2_winter_brin"] = ("folk", "lumen_ring", "bread_seller"),      // Brin Calder sets the table
        ["a2_winter_pell"] = ("folk", "lumen_ring", "yard_keeper"),       // Esen Pell
        ["a2_winter_rook"] = ("folk", "lumen_ring", "letter_runner"),     // Rook Vane
        ["a2_winter_tovik"] = ("folk", "lumen_ring", "lamp_trimmer"),     // Tovik Reed, at the door at night
        ["a2_who_you_house"] = ("piece", "A2_ransom_note", ""),           // the note, not a person
        ["a2_map_warden"] = ("folk", "outskirts", "guard"),               // the road warden
        ["a2_trophy_fence"] = ("folk", "dustveil", "fence"),              // the noble fence
        ["a2_rhen_meet"] = ("anim", "rhen", ""),
        ["a2_rhen_test"] = ("anim", "rhen", ""),
        ["a2_handler"] = ("anim", "cult_handler", ""),
        ["a2_well_talk"] = ("folk", "warrenrow", "rabbit_folk_listener"), // Elder Irena Havel (city Rabbit Folk)
        ["a2_sickbed"] = ("anim", "priest_mender", ""),                   // Baltasar Ondrak, the Mender
        ["a2_katrina"] = ("cast", "#6A4A5A", "#3A3034"),
        ["a2_scholar"] = ("folk", "inkward", "scholar"),
        ["a2_crane_runner"] = ("folk", "veinworks", "crane_worker"),      // the Vein runner
        ["a2_choke3"] = ("folk", "citadel_spine", "guard"),               // the gate's defender
    };

    /// <summary>Obstacle id -> piece (made at the box's size).</summary>
    public static readonly Dictionary<string, string> ObstaclePieces = new()
    {
        ["a2_cell_gates"] = "A2_cell_gate", ["a2_road_statue"] = "A2_road_statue", ["a2_trophy_stalls"] = "A2_trophy_stalls",
        ["a2_herd_fence"] = "A2_herd_fence", ["a2_cells"] = "A2_cell_block", ["a2_well"] = "A2_well", ["a2_lab_vats"] = "A2_lab_vats",
        ["a2_bar"] = "A2_bar_counter", ["a2_preview_plinth"] = "A2_plinth", ["a2_pylon_a"] = "A2_volt_pylon", ["a2_pylon_b"] = "A2_volt_pylon",
        ["a2_pylon_c"] = "A2_volt_pylon", ["a2_barricade"] = "A2_barricade", ["a2_gate"] = "A2_spine_gate",
    };

    /// <summary>Puts the person (or prop) on a talk spot's pillar. The pillar keeps its node, so showing and hiding it
    /// still shows and hides the look. The look faces the room's entry (-Z in the room's frame).</summary>
    void DressSpot(Spot s, CsgBox3D pillar)
    {
        if (!ProxyArt.On || !SpotLooks.TryGetValue(s.Id, out var p)) return;
        if (p.kind == "piece")
        {
            if (ProxyProps.OverBox(pillar, p.a) is not { } prop) return;
            prop.Rotation = new Vector3(0f, prop.Rotation.Y + Mathf.Pi, 0f);
            HideMarker(s.Id);
            ArtDressed++;
            return;
        }
        var look = p.kind == "anim" ? AnimBody(p.a) : FestivalCourse.Body(p.kind, p.a, p.b, 1.75f, s.Id);
        if (look == null) return;
        pillar.AddChild(look);
        look.Position = Vector3.Down * pillar.Size.Y * 0.5f;
        look.Rotation = new Vector3(0f, look.Rotation.Y + Mathf.Pi, 0f);
        pillar.AddToGroup("no_batch");   // a body animates: the scenery merge must not bake it
        if (p.kind != "folk") Near(look);   // the folk merge into one mesh each; the skinned and rig bodies draw piece by piece
        Remiris.World.LayerSwap.Set(pillar, 0); pillar.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        HideMarker(s.Id);
        ArtDressed++;
    }

    /// <summary>How far a talk spot's skinned or rig body draws (m). Rooms are 16 to 40 m, so a body stops drawing for views from
    /// the next rooms over (walls do not cull); fades out over the last 4 m. These bodies cast no shadow (draw budget).</summary>
    public static float BodyDrawReach = 45f;

    static void Near(Node3D look)
    {
        foreach (var g in look.FindChildren("*", "GeometryInstance3D", true, false).OfType<GeometryInstance3D>())
        {
            g.VisibilityRangeEnd = BodyDrawReach; g.VisibilityRangeEndMargin = 4f; g.VisibilityRangeFadeMode = GeometryInstance3D.VisibilityRangeFadeModeEnum.Self;
            g.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;   // each surface drew again per shadow cascade (a priest was ~90 draws)
        }
    }

    /// <summary>The same person on two spots (Rhen meets you, then tests you): only one of them stands at a time, the first
    /// spot until its talk is done, then the next once its need is met. Checked with the speakers, twice a second.</summary>
    float _twinT;
    void ShowTwins()
    {
        foreach (var g in Spots.Where(s => s.Body != null && SpotLooks.TryGetValue(s.Id, out var l) && l.kind == "anim").GroupBy(s => SpotLooks[s.Id].a).Where(g => g.Count() > 1))
        {
            var now = g.FirstOrDefault(s => !s.Done && Ready(s)) ?? g.FirstOrDefault(s => !s.Done) ?? g.Last();
            foreach (var s in g) s.Body.Visible = s == now;
        }
    }

    /// <summary>An animated body from the art set (anim/&lt;model&gt;_anims.glb), idling; null when missing.</summary>
    static Node3D AnimBody(string model)
    {
        if (ProxyArt.Make($"anim/{model}_anims.glb") is not { } m) return null;
        ProxyArt.Mark(m);
        m.Name = ProxyArt.LookName;
        ProxyArt.LoopIdle(m);
        return m;
    }

    /// <summary>The level's own marker box for the object (Blockout "Obj_&lt;id&gt;/Shape", a see-through stand-in with no
    /// collision) stops rendering once the object has its look.</summary>
    void HideMarker(string id)
    {
        if (Level.Markers.TryGetValue(id, out var m) && m.GetNodeOrNull<CsgBox3D>("Shape") is { UseCollision: false } shape)
        { Remiris.World.LayerSwap.Set(shape, 0); shape.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; }
    }

    void DressObstacle(string id, CsgBox3D box)
    {
        if (ObstaclePieces.TryGetValue(id, out var piece) && ProxyProps.OverBox(box, piece) != null) { HideMarker(id); ArtDressed++; }
    }
}
