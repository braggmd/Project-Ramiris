using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Art;
using Remiris.Characters;

namespace Remiris.Levels;

/// <summary>v10 first two hours (art thread, 12/04): the Festival course's people get bodies in place of grey cylinders.
/// Each person keeps its piece node, id, beat meta and the cylinder's collision; only the cylinder stops rendering.
/// Who wears what (Oriid: the player, companions and Holm keep their original bodies):
/// - townsfolk (the parent, the lamp tender, the bell game's stall keeper, the speech's vendor, the City Guard) wear the
///   townsfolk models (LivingBodies.Folk: tf_&lt;place&gt;_&lt;job&gt;, idle clip, varied by id);
/// - the children (the friend, the shelter kid, the tag players) wear the game's own HumanRig at child height (the folk
///   set has no children); cast members (Katrina, Wade) wear the HumanRig too, in their colours;
/// - the Cult (Cassius, the herald, the balcony ranks) wear their animated proxy bodies (cassius, cult_adept,
///   cult_cultist), as the cutscene staging does; the pinned runner is the game's own downed runner.
/// With the art set off nothing changes. Bodies face the node's +Z (the bell game turns the guard's node that way).</summary>
public partial class FestivalCourse
{
    public int PeopleDressed { get; private set; }

    /// <summary>Person id -> (kind, a, b, facing in the file frame). kind folk: a place, b job; child or cast: a shirt, b legs;
    /// cult: a model (anim/&lt;a&gt;_anims.glb); runner: the downed runner.</summary>
    static readonly Dictionary<string, (string kind, string a, string b, float fx, float fz)> PeopleLooks = new()
    {
        ["parent"] = ("folk", "lumen_ring", "bread_seller", 0f, -1f),
        ["lamp_tender"] = ("folk", "lumen_ring", "lamp_trimmer", -0.4f, -1f),
        ["bell_keeper"] = ("folk", "lumen_ring", "stall_keeper", 0.3f, 1f),
        ["plaza_guard"] = ("folk", "civic_heart", "guard", -1f, 0f),
        ["east_guard"] = ("folk", "civic_heart", "guard", -1f, 0f),
        ["ring_friend"] = ("child", "#5E9A6A", "#4A3E34", -1f, 0f),
        ["shelter_kid"] = ("child", "#8A6A44", "#3C3A36", 0f, -1f),
        ["tag_child_0"] = ("child", "#5E9A6A", "#4A3E34", 1f, -1f),
        ["tag_child_1"] = ("child", "#B8643A", "#3C3A36", -0.5f, 1f),
        ["tag_child_2"] = ("child", "#3E6A8A", "#4A3E34", -1f, 0.3f),
        ["katrina"] = ("cast", "#6A4A5A", "#3A3034", 0f, 1f),
        ["cult_runner"] = ("runner", "", "", 0f, 0f),
    };

    /// <summary>Speech and cascade stage actors -> the same kinds. Ranks (rank_w*, rank_e*) and guards (guard_*) by prefix.</summary>
    static (string kind, string a, string b) ActorLook(string id) => id switch
    {
        _ when id.StartsWith("cassius") => ("cult", "cassius", ""),
        _ when id.StartsWith("herald") => ("cult", "cult_adept", ""),
        _ when id.StartsWith("rank_") => ("cult", "cult_cultist", ""),
        _ when id.StartsWith("guard") => ("folk", "civic_heart", "guard"),
        "vendor" => ("folk", "lumen_ring", "stall_keeper"),
        "wade" => ("cast", "#2A2A30", "#1E1E24"),
        _ => ("", "", ""),
    };

    /// <summary>Dresses a person made by Person(): the look under the node, the cylinder hidden (its collision stays).</summary>
    void DressPerson(Node3D n, string id, float h)
    {
        if (!ProxyArt.On || !PeopleLooks.TryGetValue(id, out var p)) return;
        var look = Body(p.kind, p.a, p.b, h, id);
        if (look == null) return;
        n.AddChild(look);
        n.AddToGroup("no_batch");   // a body moves and animates: the scenery merge must not bake it
        if (p.fx != 0f || p.fz != 0f) { var d = F(p.fx, p.fz); n.Rotation = new Vector3(0f, Mathf.Atan2(d.X, d.Z), 0f); }
        if (n.GetNodeOrNull<GeometryInstance3D>("Body") is { } c) { c.Layers = 0; c.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; }
        PeopleDressed++;
    }

    /// <summary>Dresses a stage actor made by Actor() (its stand cylinder is hidden). Facing stays the mark's.</summary>
    void DressActor(Node3D body, string id, float h)
    {
        if (!ProxyArt.On) return;
        var (kind, a, b) = ActorLook(id);
        if (kind == "" || Body(kind, a, b, h, id) is not { } look) return;
        body.AddChild(look);
        body.AddToGroup("no_batch");
        // the stage's marks face -Z (the cylinder had no front); turn the look to the mark's forward
        look.Rotation = new Vector3(0f, look.Rotation.Y + Mathf.Pi, 0f);
        if (body.GetNodeOrNull<GeometryInstance3D>("Stand") is { } c) { c.Layers = 0; c.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; }
        PeopleDressed++;
    }

    /// <summary>A body facing +Z, feet at 0, or null (no art for that kind).</summary>
    internal static Node3D Body(string kind, string a, string b, float h, string id)
    {
        int seed = (int)(id.Hash() & 0x7fffffff);
        switch (kind)
        {
            case "folk":
                if (LivingBodies.Folk(b, a, seed) is not { } folk) return null;
                LivingBodies.Play(folk, "idle");
                return ProxyArt.Mark(folk);
            case "child" or "cast":
            {
                var holder = ProxyArt.Mark(new Node3D { Name = ProxyArt.LookName, Rotation = new Vector3(0f, Mathf.Pi, 0f) });   // the rig faces -Z
                var rig = HumanRig.MakeNpc(holder, h, new HumanRig.Look { Shirt = new Color(a), Pants = new Color(b), Hair = new Color(id == "katrina" ? "#3A2418" : id == "wade" ? "#4A3020" : "#5A3A22"),
                    HairStyle = id == "katrina" ? "pinned" : id == "wade" ? "spiky" : kind == "child" ? (seed % 2 == 0 ? "short" : "tied") : "swept",
                    Eyes = id == "wade" ? new Color("#4A6A8A") : null });   // faces and hair 12/09 (Wade: brown hair, blue eyes, canon)
                if (kind == "child") rig.Head.Scale = Vector3.One * Remiris.Shared.Constants.HumanChildHeadScale;
                return holder;
            }
            case "cult":
            {
                if (Remiris.Combat.CombatAnim.LoadModel($"{a}_anims.glb") is not Node3D m) return null;
                ProxyArt.Toon(m); ProxyArt.Mark(m);
                m.Name = ProxyArt.LookName;
                ProxyArt.LoopIdle(m);
                return m;
            }
            case "runner":
            {   // the Dustveil runner pinned under the frame: the game's own downed pose (as FestivalNpc.Down), runner colours
                var holder = ProxyArt.Mark(new Node3D { Name = ProxyArt.LookName });
                var tilt = new Node3D { Name = "Tilt", Rotation = new Vector3(-Mathf.Pi * 0.48f, Mathf.Pi, 0f), Position = Vector3.Up * 0.12f };
                holder.AddChild(tilt);
                var rig = HumanRig.MakeNpc(tilt, 1.6f, new HumanRig.Look { Shirt = new Color("#6B5640"), Pants = new Color("#4A3E34"), Skin = new Color("#C9A27E"), HairCap = false, Hair = new Color("#2E2018") });
                rig.NpcDowned = true;
                return holder;
            }
        }
        return null;
    }
}
