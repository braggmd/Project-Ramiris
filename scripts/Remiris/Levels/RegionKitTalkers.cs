using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Art;

namespace Remiris.Levels;

/// <summary>[DRAFT - Claude] 12/30: the people who have something to say in the open world (quest talks, the city works,
/// street moments, camp leaders) stand there as people. They were tan posts, 0.6 x 1.8 m, some of them hanging in the air.
/// The post keeps its node (talks and tests show and hide it) and only stops drawing; a townsperson in the clothes of
/// their trade and district stands inside it, on the ground, and turns to whoever walks up. A body is made the first time
/// its owner has something to say near the player, one each quarter second. A talk with nobody in it (narration, a log, a
/// voice in a shard) gets a small light at the spot instead of a person.</summary>
public partial class RegionKit
{
    /// <summary>What a speaker wears, by a word in what they are called (first match wins).</summary>
    static readonly (string word, string job)[] TalkerJobs =
    {
        ("steward", "clerk"), ("clerk", "clerk"), ("scholar", "clerk"), ("teacher", "clerk"), ("copyist", "clerk"), ("astronomer", "clerk"), ("student", "clerk"), ("lender", "clerk"), ("buyer", "clerk"),
        ("house son", "noble"), ("sterling", "noble"),
        ("guard widow", "bread_seller"), ("sergeant", "guard"), ("captain", "guard"), ("guard", "guard"), ("gate", "guard"), ("porter", "dock_porter"),
        ("lamplighter", "lamp_trimmer"), ("trimmer", "lamp_trimmer"), ("bell-keeper", "lamp_trimmer"), ("pillar keeper", "lamp_trimmer"), ("wick-boss", "lamp_trimmer"),
        ("pawnbroker", "fence"), ("syndicate", "fence"), ("pickpocket", "letter_runner"),
        ("foreman", "dock_porter"), ("tapper", "dock_porter"), ("cutter", "dock_porter"), ("diver", "dock_porter"), ("dam keeper", "dock_porter"),
        ("cook", "bread_seller"), ("stall-keeper", "stall_keeper"), ("net-mender", "stall_keeper"), ("mender", "settler"), ("harbourmaster", "clerk"), ("odile pask", "clerk"), ("digger", "dock_porter"), ("carter", "stable_hand"),
        ("gardener", "yard_keeper"), ("grove", "settler"), ("seed-keeper", "settler"), ("healer", "settler"), ("villager", "settler"), ("headwoman", "settler"),
        ("stable hand", "stable_hand"), ("drover", "stable_hand"), ("rider", "stable_hand"), ("singer", "busker"),
        ("shelter", "beggar"), ("warrenrow", "beggar"), ("pilgrim", "beggar"), ("deserter", "beggar"), ("listener", "beggar"),
    };
    /// <summary>The Warrenkin by name, away from the city. There everyone takes them for people, and one of them hides.</summary>
    static readonly string[] Kin = { "warren", "listener", "irena", "tobin", "tamsin", "wren", "hobb", "hesper" };
    static readonly string[] KinPlaces = { "w_warren_falls", "fp_anchor_stone", "rc_road", "rabbit_valley" };
    static readonly string[] TalkerWomen = { "matron", "widow", "mother", "sister", "headwoman", "irena", "hesper", "nim" }, TalkerMen = { "son", "brother", "tobin", "hobb", "tamsin" }, TalkerOld = { "elder", "tamsin", "singer" }, TalkerKids = { "child", "wren" }, Nobody = { "narration", "shard voice", "relay log" };
    public static float TalkerRange = 90f, TalkerKidScale = 0.68f, TalkerTurn = 7f;   // PROTOTYPE

    /// <summary>The trade a speaker dresses for. "" = nobody stands there.</summary>
    public static string TalkerJob(string who, bool city, string place = "")
    {
        string w = (who ?? "").ToLowerInvariant();
        if (w.Length == 0 || Nobody.Contains(w)) return "";
        if (KinPlaces.Contains(place) && Kin.Any(w.Contains)) return "warrenkin";
        if (city && w is "listener" || place == "rabbit_valley" && w == "nim" || w.StartsWith("warrenkin")) return "warrenkin_hidden";
        foreach (var (word, job) in TalkerJobs) if (w.Contains(word)) return job;
        return city ? "yard_keeper" : "settler";
    }

    readonly List<Node3D> _talkers = new();
    readonly Dictionary<Node3D, (string who, string place, string id)> _posts = new();   // speakers not yet dressed
    float _dressT;
    /// <summary>A speaker's post, to be dressed once it shows. A group with a person in it is that person, whoever speaks first.</summary>
    protected void Talker(Node3D post, string who, string place, string id)
    {
        post.AddToGroup("no_batch");   // a post baked into the street would stay when its person comes
        if (!_posts.TryGetValue(post, out var was) || TalkerJob(was.who, true) == "") _posts[post] = (who, place, id);
    }
    /// <summary>How many speakers stand as people now, and how many are lights (tests).</summary>
    public int TalkersDressed { get; private set; }
    public int TalkerLights { get; private set; }

    /// <summary>A person (or, with nobody to show, a small light) in place of a speaker's post.</summary>
    void DressTalker(CsgBox3D post, string who, string place, string id)
    {
        bool city = CityDistricts.ContainsKey(place);
        string job = TalkerJob(who, city, place);
        float feet = GroundUnder(post);
        Node3D look;
        if (job == "")
        {
            look = new MeshInstance3D
            {
                Name = "TalkLight", Mesh = TalkLightMesh, MaterialOverride = TalkLightMat, Position = Vector3.Up * (feet + 1.1f),
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeEnd = 45f,
            };
            TalkerLights++;
        }
        else
        {
            string w = who.ToLowerInvariant();
            bool? woman = TalkerWomen.Any(w.Contains) ? true : TalkerMen.Any(x => w.Split(' ', '\'').Contains(x)) ? false : null;
            string from = city ? place : "outskirts"; int seed = (int)(id.Hash() & 0x3fffffff);
            bool? old = job == "warrenkin" ? TalkerOld.Any(w.Contains) : null;   // their elders are old, the others not
            for (int i = 0; (woman != null || old != null) && i < 24; i++)
            {
                var who2 = Remiris.Characters.CrowdLooks.For(job, from, seed);
                if ((woman is not { } wm || who2.Woman == wm) && (old is not { } od || who2.Old == od)) break;
                seed++;
            }
            look = LivingBodies.Folk(job, from, seed);
            if (look == null) return;   // no art unpacked: the post stays
            LivingBodies.Play(look, "idle");
            ProxyArt.Mark(look);
            look.Position = Vector3.Up * feet;
            if (TalkerKids.Any(w.Contains)) look.Scale = Vector3.One * TalkerKidScale;
            _talkers.Add(look); TalkersDressed++;
        }
        post.AddChild(look);
        Remiris.World.LayerSwap.Set(post, 0); post.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
    }
    static readonly SphereMesh TalkLightMesh = new() { Radius = 0.09f, Height = 0.26f, RadialSegments = 6, Rings = 2 };
    static readonly StandardMaterial3D TalkLightMat = new() { AlbedoColor = new Color("#CFF6EE"), EmissionEnabled = true, Emission = new Color("#9FEFE0"), EmissionEnergyMultiplier = 1.6f };

    /// <summary>Where the ground is under a post, in the post's own height (its middle is 0). The districts' middles are not all level.</summary>
    static float GroundUnder(CsgBox3D post)
    {
        var from = post.GlobalPosition + Vector3.Up * 0.6f; float flat = -post.Size.Y * 0.5f;
        if (!post.IsInsideTree()) return flat;
        var hit = post.GetWorld3D().DirectSpaceState.IntersectRay(PhysicsRayQueryParameters3D.Create(from, from + Vector3.Down * 5f, 1u));
        return hit.Count == 0 ? flat : hit["position"].AsVector3().Y - post.GlobalPosition.Y;
    }

    /// <summary>Speakers near enough to be seen as people are drawn; one close by looks at the player.</summary>
    void TalkerStep(float d)
    {
        var me = PlayerAt;
        if (_posts.Count > 0 && (_dressT -= d) <= 0f && ProxyArt.On)
        {
            _dressT = 0.25f; Node3D next = null; float best = 150f;
            foreach (var p in _posts.Keys.ToList())
            {
                if (!IsInstanceValid(p)) { _posts.Remove(p); continue; }
                if (p.Visible && p.GlobalPosition.DistanceTo(me) is var off && off < best) { next = p; best = off; }
            }
            if (next is CsgBox3D post) { var (who, place, id) = _posts[next]; _posts.Remove(next); DressTalker(post, who, place, id); }
        }
        for (int i = _talkers.Count - 1; i >= 0; i--)
        {
            var look = _talkers[i];
            if (!IsInstanceValid(look)) { _talkers.RemoveAt(i); continue; }
            if (look.GetParent() is not Node3D body || !body.Visible) continue;
            var to = (me - body.GlobalPosition) with { Y = 0f }; float far = to.Length();
            if (look.Visible != far < TalkerRange) look.Visible = far < TalkerRange;
            if (far > TalkerTurn || far < 0.3f) continue;
            to = body.GlobalBasis.Inverse() * to;
            look.Rotation = new Vector3(0f, Mathf.LerpAngle(look.Rotation.Y, Mathf.Atan2(to.X, to.Z), Mathf.Min(1f, d * 4f)), 0f);
        }
    }
}
