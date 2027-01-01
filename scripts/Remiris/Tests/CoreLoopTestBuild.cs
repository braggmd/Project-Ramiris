using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Characters;
using Remiris.Shared;
using Remiris.Skills;
using Remiris.Story;

namespace Remiris.Tests;

/// <summary>12/29 body variety: the player's build follows training (PlayerBuild), townsfolk come in distinct body types
/// (CrowdLooks). Tag: build.</summary>
public partial class CoreLoopTest
{
    async Task BuildTests()
    {
        ReleaseAll();
        string mass0 = WorldState.Get(PlayerBuild.MassKey), day0 = WorldState.Get(PlayerBuild.DayKey);
        var ids = new[] { Skills.Skills.TightGrip, Skills.Skills.DualWield, Skills.Skills.LooseGrip, Skills.Skills.Parry, "anchor", "shock" };
        var xp0 = ids.ToDictionary(i => i, i => Skills.Skills.Of(i).Xp);
        int phys0 = Skills.Skills.Attrs.Base[Attr.Physical], mag0 = Skills.Skills.Attrs.Base[Attr.Magical];
        void Train(string id, int level) => Skills.Skills.Of(id).Xp = Constants.SkillLevelXp[Mathf.Min(level, Constants.SkillLevelXp.Length - 1)];
        void Clear() { foreach (var i in ids) Skills.Skills.Of(i).Xp = 0f; }
        Clear(); Skills.Skills.Attrs.Base[Attr.Physical] = Skills.Skills.Attrs.Base[Attr.Magical] = Constants.AttributeStart;
        WorldState.Set(PlayerBuild.MassKey, "0");
        PlayerBuild.Sync(P);
        await Frames(2);

        // the default: sturdy, and every multiplier exactly 1
        bool even = PlayerBuild.SpeedOf(P) == 1f && PlayerBuild.DodgeOf(P) == 1f && PlayerBuild.IncomingOf(P) == 1f && PlayerBuild.MeleeOf(P) == 1f;
        string worn = P.Rig?.Skinned?.Shape.Id;
        Check(even && PlayerBuild.Target == 0f && PlayerBuild.Shape == BodyShape.Sturdy && (!SkinnedBody.On || worn == "sturdy"),
            "build an untrained player is Sturdy and the body changes no number", $"worn={worn} target={PlayerBuild.Target:0.00} even={even}", "build");

        // never thin: every step of the range keeps real limbs, and the range runs light to heavy
        var range = Enumerable.Range(-8, 17).Select(i => PlayerBuild.ShapeFor(i / 8f)).ToList();
        bool solid = range.All(b => b.Limb >= 1.25f && b.Thigh >= 1.2f && b.Shoulder >= 1.1f);
        bool rising = Enumerable.Range(1, 16).All(i => range[i].Limb >= range[i - 1].Limb && range[i].Waist >= range[i - 1].Waist);
        Check(solid && rising && range[0].Waist < 0.95f && range[16].Waist > 1.3f, "build the player's body runs from nimble to heavy and is never thin",
            $"limb {range[0].Limb:0.00}-{range[16].Limb:0.00} waist {range[0].Waist:0.00}-{range[16].Waist:0.00}", "build");

        // training pulls the body, a step a day and never past the training
        Train(Skills.Skills.TightGrip, 99);
        float want = PlayerBuild.Target; PlayerBuild.Settle(1); float one = PlayerBuild.Mass; PlayerBuild.Settle(30); float all = PlayerBuild.Mass;
        PlayerBuild.Sync(P); await Frames(2);
        var heavy = P.Rig?.Skinned;
        float heavySpeed = PlayerBuild.SpeedOf(P), heavyIn = PlayerBuild.IncomingOf(P), heavyHit = PlayerBuild.MeleeOf(P);
        bool put = !SkinnedBody.On || (heavy != null && heavy.Shape.Waist > 1.2f && heavy.Skeleton.GetBoneCount() == 25 && P.Rig.GetChildren().OfType<SkinnedBody>().Count(b => !b.IsQueuedForDeletion()) == 1
            && Mathf.IsEqualApprox(P.Rig.Head.Scale.X, heavy.Shape.Head));
        Check(want > 0.6f && Mathf.IsEqualApprox(one, Constants.BuildStepPerDay) && Mathf.IsEqualApprox(all, want, 0.002f) && put && heavySpeed < 1f && heavyIn < 1f && heavyHit > 1f,
            "build two-handed training makes the body heavier a step a day: slower, but it soaks blows and hits harder, and the player wears the new shape",
            $"target={want:0.00} day1={one:0.00} settled={all:0.00} worn={heavy?.Shape.Id} speed={heavySpeed:0.000} in={heavyIn:0.000} melee={heavyHit:0.000}", "build");

        // Ramiri enhancement buys the agility back, not past even
        float a0 = PlayerBuild.Athletics();
        Skills.Skills.Attrs.Base[Attr.Magical] = 100;
        float a1 = PlayerBuild.Athletics(), back = PlayerBuild.SpeedMult(1f, a1), emb = PlayerBuild.DodgeMult(1f, PlayerBuild.Athletics(true));
        Check(a0 < 0.31f && a1 == 1f && back == 1f && emb == 1f && PlayerBuild.IncomingMult(1f) < 1f,
            "build Ramiri enhancement buys a heavy body its agility back and keeps its toughness", $"athletics {a0:0.00} -> {a1:0.00} speed={back:0.000} embodied dodge={emb:0.000}", "build");
        Skills.Skills.Attrs.Base[Attr.Magical] = Constants.AttributeStart;

        // the light side, and the dodge really is longer
        Clear(); Train(Skills.Skills.DualWield, 99); Train(Skills.Skills.LooseGrip, 99); PlayerBuild.Settle(30); PlayerBuild.Sync(P);
        float light = PlayerBuild.Mass;
        async Task<float> Dodge()
        {
            P.Movement.Teleport(Remiris.Debugging.TestRoom.SetupPad, 0f); await Frames(20);
            float peak = 0f; P.Movement.StartDodge(P.GlobalBasis.X);
            for (int i = 0; i < 60 && (i < 3 || P.Movement.IsDodging); i++) { await Frame(); peak = Mathf.Max(peak, new Vector2(P.Velocity.X, P.Velocity.Z).Length()); }
            return peak * Constants.DodgeTime;   // the slide holds one speed; the pad's walls cut a long one short
        }
        float far = await Dodge();
        WorldState.Set(PlayerBuild.MassKey, "1"); float near = await Dodge();
        Check(light < -0.6f && PlayerBuild.SpeedMult(light, 0f) > 1f && PlayerBuild.IncomingMult(light) > 1f && far > near * 1.1f,
            "build dual-wield training makes the body light: quicker, a longer dodge, and it feels a blow more", $"mass={light:0.00} dodge light={far:0.00} m heavy={near:0.00} m", "build");

        foreach (var i in ids) Skills.Skills.Of(i).Xp = xp0[i];
        Skills.Skills.Attrs.Base[Attr.Physical] = phys0; Skills.Skills.Attrs.Base[Attr.Magical] = mag0;
        WorldState.Set(PlayerBuild.MassKey, string.IsNullOrEmpty(mass0) ? "0" : mass0); WorldState.Set(PlayerBuild.DayKey, day0);
        PlayerBuild.Sync(P); await Frames(2);

        // townsfolk: one job in one place already shows several bodies; heavy walks slower than long legs; nobody floats
        var few = new List<string>(); var types = new HashSet<string>();
        float stoutPace = 0f, lankyPace = 0f; int ns = 0, nl = 0; float low = 9f, high = 0f;
        foreach (var (job, dis) in new[] { ("stall_keeper", "lumen_ring"), ("clerk", "civic_heart"), ("dock_porter", "veinworks"), ("noble", "crown_terraces"), ("guard", "citadel_spine"), ("beggar", "warrenrow"), ("sweeper", "warrenrow"), ("farmer", "outskirts") })
        {
            var here = new HashSet<string>();
            for (int sd = 0; sd < 24; sd++)
            {
                var p = CrowdLooks.For(job, dis, sd);
                string t = p.Shape.Id.Split('~')[0]; here.Add(t); types.Add(t);
                if (p.Old) continue;
                if (t is "stout" or "matron" or "heavy") { stoutPace += p.Speed; ns++; }
                if (t is "lanky" or "willow") { lankyPace += p.Speed; nl++; }
                low = Mathf.Min(low, p.Height); high = Mathf.Max(high, p.Height);
            }
            if (here.Count < 3) few.Add($"{job}:{string.Join("/", here)}");
        }
        stoutPace /= Mathf.Max(1, ns); lankyPace /= Mathf.Max(1, nl);
        Check(few.Count == 0 && types.Count >= 10 && lankyPace > stoutPace * 1.2f && high - low > 0.35f,
            "build townsfolk: every job shows at least three body types, ten or more across the city, heavy ones walk slower than long-legged ones, short and tall",
            $"few=[{string.Join(" ", few)}] types={types.Count} pace heavy={stoutPace:0.00} long={lankyPace:0.00} height {low:0.00}-{high:0.00}", "build");

        // the belly is in the mesh, through the clothes, and the feet stay on the ground
        var hold = new Node3D(); P.GetParent().AddChild(hold);
        float Front(BodyShape sh)
        {
            var who = CrowdLooks.For("stall_keeper", "lumen_ring", 0, false); who.Look.CrowdKey = null;
            var rig = HumanRig.MakeCrowd(hold, 1.83f, who.Look, sh);
            var v = rig.Skinned.Mesh.Mesh.Arrays(0)[(int)Godot.Mesh.ArrayType.Vertex].AsVector3Array();
            float hip = rig.Hips.Position.Y;
            return -v.Where(q => q.Y > hip + 0.05f && q.Y < hip + 0.2f && Mathf.Abs(q.X) < 0.1f).Min(q => q.Z);
        }
        float stout = Front(BodyShape.Stout), gaunt = Front(BodyShape.Gaunt);
        hold.QueueFree();
        Check(stout > gaunt * 2f, "build a stout body's belly stands well out in front of a gaunt one's, clothes and all", $"front stout={stout:0.00} m gaunt={gaunt:0.00} m", "build");
        ReleaseAll();
    }
}
