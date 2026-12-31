using System.Collections.Generic;
using Godot;

namespace Remiris.Characters;

/// <summary>
/// 12/13 crowd (tier 1, Claude DRAFT): townsfolk on the rigged body. A person is picked from their job and district and
/// a seed: class (noble, scholar, porter, servant, guard, beggar, Flame...), sex, age, build, face, hair, colours by
/// district, the class's outfit kit (SkinnedBody.CastKit "f_" cases) and their walk (stride, swing, stoop, idle clip,
/// what they carry). The seed's choices fold into a few variants per job and district, so the street shares meshes
/// (SkinnedBody's crowd cache); height and walk still vary per person.
/// </summary>
public static class CrowdLooks
{
    /// <summary>Distinct mesh variants per job and district (the rest of the variety is height, walk and facing).</summary>
    public const int Variants = 6;

    public sealed class Person
    {
        public HumanRig.Look Look;
        public BodyShape Shape;
        public float Height;
        public string Class = "";
        public bool Woman, Old, Young;
        // the walk
        public float Speed = 1.4f, Stride = 1f, ArmAmp = 1f, Hunch;
        /// <summary>12/29: the roll of a heavy walk (rad), and how fast they can run (1 = the usual panic run).</summary>
        public float Sway, Quick = 1f;
        public int Carry;
        public string Idle, Work;
    }

    /// <summary>12/31: the same person with the day's load set down (at home, on a bench).</summary>
    public static string OffWork(string job) => job is "crane_worker" or "dock_porter" ? job + Off : job;
    const string Off = "_off";

    /// <summary>The class a job belongs to (its outfit kit is "f_" + class).</summary>
    public static string ClassOf(string job) => job switch
    {
        "noble" => "noble",
        "scholar" => "scholar",
        "clerk" => "clerk",
        "letter_runner" => "runner",
        "lamp_trimmer" => "lamplighter",
        "sweeper" => "sweeper",
        "crane_worker" or "dock_porter" => "porter",
        "smith" => "smith",
        "house_servant" or "royal_servant" => "servant",
        "gardener" or "yard_keeper" => "gardener",
        "stall_keeper" or "bread_seller" or "verge_trader" => "trader",
        "beggar" or "rabbit_folk_listener" => "beggar",
        "busker" => "busker",
        "fence" => "fence",
        "guard" => "guard",
        "warrenkin" => "kin", "warrenkin_hidden" => "kinhood",   // the hidden people of the far south-east, at home and in the city
        "flame" => "flame",
        "farmer" or "settler" or "carter" or "stable_hand" => "farm",
        _ => "trader",
    };

    // district palettes: (coat/outer, shirt, trousers, accent). Inkward ink and oxblood; Veinworks rust, soot and canvas;
    // Crown terraces wine, teal and cream; Dustveil faded ochre and dun; the civic heart navy and grey.
    static readonly Dictionary<string, string[][]> Palettes = new()
    {
        ["inkward"] = new[] { new[] { "#2C3448", "#D8CDB4", "#2A2A30", "#6A2A2A" }, new[] { "#3A2E3A", "#C8C0A8", "#30302E", "#2E4A6B" }, new[] { "#4A3A2C", "#D0C4A8", "#2A2620", "#3A4A6A" } },
        ["veinworks"] = new[] { new[] { "#6A3A24", "#B8A888", "#3A3228", "#8A5A2A" }, new[] { "#4A4038", "#A89878", "#2E2A26", "#9A6A3A" }, new[] { "#5A4A3A", "#C0B090", "#3A3A32", "#7A3A20" } },
        ["crown_terraces"] = new[] { new[] { "#5A1E2E", "#EDE4D0", "#2A2228", "#C8A050" }, new[] { "#1E4A4A", "#E8E0CC", "#22282A", "#C8A050" }, new[] { "#3A2A50", "#F0E8D8", "#28222E", "#D0B060" } },
        ["dustveil"] = new[] { new[] { "#8A7450", "#A89A7A", "#5A4A38", "#7A4A3A" }, new[] { "#6A5E48", "#9A8C6E", "#4A4034", "#5A6A4A" }, new[] { "#7A6A58", "#B0A080", "#4E443A", "#8A5A40" } },
        ["warrenrow"] = new[] { new[] { "#6A6458", "#9A9282", "#4A463E", "#5A4A3A" }, new[] { "#5A5448", "#8A8272", "#403C36", "#6A5A40" } },
        ["civic_heart"] = new[] { new[] { "#2E3A50", "#D8D0BC", "#2A2A30", "#8A7A5A" }, new[] { "#3A3E46", "#D0C8B4", "#2A2A2E", "#6A2A2A" } },
        ["lumen_ring"] = new[] { new[] { "#5A4A3A", "#D0C4A8", "#3A3430", "#2E6A5A" }, new[] { "#4A5A4A", "#C8BCA0", "#30302A", "#8A5A2A" } },
        ["parkside"] = new[] { new[] { "#4A5A3A", "#D0C8B0", "#3A3A2E", "#8A6A3A" }, new[] { "#5A4A3A", "#C8C0A8", "#2E2E28", "#4A6A3A" } },
        ["citadel_spine"] = new[] { new[] { "#3A3E46", "#C8C0B0", "#2A2A30", "#2E4A6B" } },
        ["old_castle_town"] = new[] { new[] { "#4A3A2E", "#D0C4A8", "#2E2A26", "#6A2A2A" } },
        ["outskirts"] = new[] { new[] { "#5A5A3A", "#C0B090", "#4A4232", "#7A5A3A" }, new[] { "#6A5A44", "#B8A888", "#4A4034", "#5A6A3A" } },
    };
    // undyed felt, moss, and the grey of old snow
    static readonly string[][] Warren = { new[] { "#7A6E5C", "#A89C84", "#4E463A", "#6A7A5A" }, new[] { "#5E6456", "#A09880", "#46423A", "#8A6A4A" }, new[] { "#8C877E", "#B0A690", "#4A4640", "#5A6A74" } };
    static readonly string[][] Rural = { new[] { "#6A6040", "#C8B890", "#4A4232", "#7A5A3A" }, new[] { "#5A6A44", "#C0B090", "#4A4034", "#8A6A3A" } };
    static readonly Color[] Skins = { new("#F0D2BA"), new("#E8C4A6"), new("#DBB08E"), new("#C99A74"), new("#A8785A"), new("#8A5E44"), new("#6E4632") };
    static readonly Color[] HairCols = { new("#1A1410"), new("#2E2018"), new("#4A3020"), new("#6A4A2A"), new("#8A6A44"), new("#B89A6A"), new("#7A3A22") };
    static readonly Color[] Greys = { new("#8A8680"), new("#B0ACA4"), new("#D6D2CA") };
    static readonly Color[] Eyes = { new("#4A3426"), new("#3A2A20"), new("#4A6A8A"), new("#5A6A4A"), new("#6A5A3A") };
    static readonly string[] MenHair = { "short", "swept", "cropped", "short", "tied" };
    static readonly string[] WomenHair = { "pinned", "tied", "long", "pinned" };

    /// <summary>A townsperson for a job in a district. Deterministic in (job, district, seed).</summary>
    public static Person For(string job, string district, int seed, bool? woman = null)
    {
        bool off = job.EndsWith(Off); if (off) job = job[..^Off.Length];   // the same person, without the load
        string cls = ClassOf(job);
        int variant = ((seed % Variants) + Variants) % Variants;
        // the mesh-shaping choices come from the variant; height and walk from the whole seed
        var r = new RandomNumberGenerator { Seed = (ulong)(Hash(job + "|" + district) * 31 + variant + 1) };
        var w = new RandomNumberGenerator { Seed = (ulong)((uint)seed * 2654435761u + 7) };
        var p = new Person { Class = cls };
        p.Woman = cls switch { "guard" => r.Randf() < 0.25f, "porter" or "smith" => r.Randf() < 0.15f, "servant" => r.Randf() < 0.6f, _ => r.Randf() < 0.45f };
        if (cls == "kin") p.Woman = variant % 2 == 1;
        if (woman is { } wm) p.Woman = wm;   // a named person: who they are is known
        float age = r.Randf();
        p.Old = cls is not "guard" and not "runner" and not "flame" && age < 0.2f;
        if (cls == "kin") p.Old = variant >= 4;   // two of the six are elders
        p.Young = !p.Old && age > 0.75f;
        if (cls == "kin") district = "warren";
        var pal = cls == "kin" ? Warren[r.RandiRange(0, Warren.Length - 1)] : (Palettes.TryGetValue(district, out var ps) ? ps : Rural)[r.RandiRange(0, (Palettes.TryGetValue(district, out var ps2) ? ps2 : Rural).Length - 1)];
        Color coat = new(pal[0]), shirt = new(pal[1]), pants = new(pal[2]), accent = new(pal[3]);
        // nudge each colour a little so two of a kind are not twins
        Color Nudge(Color c) => c.Lightened(r.RandfRange(-0.06f, 0.08f));
        coat = Nudge(coat); pants = Nudge(pants);
        var skin = Skins[r.RandiRange(0, Skins.Length - 1)];
        var hair = p.Old ? Greys[r.RandiRange(0, Greys.Length - 1)] : HairCols[r.RandiRange(0, HairCols.Length - 1)];
        var look = new HumanRig.Look
        {
            Shirt = shirt, Pants = pants, Skin = skin, Hair = hair, Eyes = Eyes[r.RandiRange(0, Eyes.Length - 1)],
            HairStyle = p.Woman ? WomenHair[r.RandiRange(0, WomenHair.Length - 1)] : MenHair[r.RandiRange(0, MenHair.Length - 1)],
            Folk = "f_" + cls + (off ? Off : ""),
        };
        if (!p.Woman && r.Randf() < (p.Old ? 0.55f : 0.3f)) look.Beard = r.Randf() < 0.5f ? "beard" : "moustache";
        if (p.Woman && cls is not "guard" and not "porter" and not "smith" and not "runner" and not "flame") look.Skirt = Nudge(cls == "noble" ? coat.Lightened(0.15f) : pants.Lerp(coat, 0.5f));
        // the class's own colours
        switch (cls)
        {
            case "noble": look.Coat = coat; look.NeckCloth = accent.Lightened(0.2f); look.Boots = new Color("#1E1A18"); break;
            case "scholar" or "clerk" or "lamplighter" or "fence": look.Coat = coat; break;
            case "servant": look.Coat = new Color("#2A2A2E"); look.Shirt = new Color("#E8E2D4"); break;
            case "guard": look.Shirt = new Color("#5E6066"); look.Pants = new Color("#2A2A30"); look.Coat = null; look.HairStyle = "cropped"; break;
            case "beggar": look.Shirt = shirt.Darkened(0.2f); look.Barefoot = r.Randf() < 0.5f; break;
            case "kin": look.Coat = coat; look.Eyes = new Color("#20140E"); look.EyeScale = 1.22f; break;
            case "kinhood": look.Shirt = shirt.Darkened(0.3f); look.Eyes = new Color("#20140E"); look.EyeScale = 1.15f; look.Skirt = null; look.Beard = null; break;
            case "busker": look.Coat = accent.Lightened(0.1f); break;
        }
        if (cls == "flame")
        {   // a Veiled Flame member about the city: hood up, the armor under the cloak (each suit its own signature part)
            look = HumanRig.FlameLook(new[] { "vale", "scout", "bulwark" }[variant % 3], 1);
            look.Folk = "f_flame"; look.Skin = skin; look.Hair = hair;
        }
        // the face
        look.FaceShape = new SculptHead.Face
        {
            Wd = r.RandfRange(0.94f, 1.07f), JawW = p.Woman ? r.RandfRange(0.75f, 0.8f) : r.RandfRange(0.8f, 0.9f),
            Jaw = p.Woman ? r.RandfRange(0.4f, 0.9f) : r.RandfRange(0.9f, 1.8f), Chin = r.RandfRange(0.7f, 1.4f),
            Brow = p.Woman ? r.RandfRange(0.4f, 0.8f) : r.RandfRange(0.9f, 1.6f), Cheek = r.RandfRange(0.8f, 1.5f),
            Nose = r.RandfRange(0.88f, 1.3f), Long = r.RandfRange(1.06f, 1.17f), Soft = p.Woman ? r.RandfRange(0.6f, 1f) : 0f,
            Age = p.Old ? r.RandfRange(0.7f, 1f) : p.Young ? 0f : r.RandfRange(0f, 0.35f),
            Stubble = !p.Woman && look.Beard == null && cls is "porter" or "smith" or "beggar" or "farm" ? r.RandfRange(0.2f, 0.45f) : 0f,
        };
        // the build (12/29: dealt, not rolled, so the few variants of a job always differ in body)
        var type = TypeFor(cls, p.Woman, variant + Hash(job + "|" + district) % Variants);
        float girth = r.RandfRange(-0.05f, 0.06f);
        p.Shape = type.Shape.Tuned($"{type.Shape.Id}~{job}~{district}~{variant}", x =>
        {
            x.Waist *= 1f + girth; x.Chest *= 1f + girth * 0.5f;
            if (p.Old) { x.Limb *= 0.93f; x.NeckLen *= 0.9f; }
            if (cls is "kin" or "kinhood") { x.Boot *= 1.22f; x.Thigh *= 1.14f; x.LegLen *= 1.03f; }   // strong legs, long feet
            if (p.Young) { x.Head *= 1.03f; x.Waist *= 0.96f; }
        });
        look.CrowdKey = (off ? "off|" : "") + $"{job}|{district}|{variant}" + (woman is { } kw ? kw ? "|w" : "|m" : "");
        p.Look = look;
        // height and walk: the whole seed
        p.Height = (p.Woman ? w.RandfRange(1.58f, 1.7f) : w.RandfRange(1.7f, 1.83f)) + type.Taller - (p.Old ? 0.04f : 0f) - (cls is "kin" or "kinhood" ? 0.09f : 0f);
        p.Speed = (p.Old ? w.RandfRange(0.85f, 1.1f) : cls == "runner" ? w.RandfRange(1.7f, 2.1f) : w.RandfRange(1.2f, 1.55f)) * type.Pace;
        p.Speed = Mathf.Max(p.Speed, 0.78f);
        p.Stride = w.RandfRange(0.92f, 1.08f) * (p.Woman ? 0.94f : 1f) * (p.Old ? 0.85f : 1f) * type.Stride;
        p.Sway = type.Sway;
        p.Quick = Mathf.Clamp(type.Pace * (p.Old ? 0.85f : 1f), 0.75f, 1.15f);
        p.ArmAmp = cls is "noble" or "guard" ? w.RandfRange(0.5f, 0.8f) : w.RandfRange(0.8f, 1.25f);
        p.Hunch = p.Old ? w.RandfRange(0.12f, 0.28f) : cls is "beggar" or "porter" ? w.RandfRange(0.05f, 0.14f) : cls == "noble" ? -0.04f : w.RandfRange(-0.02f, 0.05f);
        p.Carry = cls switch
        {
            "noble" => 4,   // the cane
            "guard" or "lamplighter" or "sweeper" => 4,
            "porter" => off ? 0 : 2,
            "scholar" or "trader" => 5,
            "servant" => w.Randf() < 0.5f ? 5 : 0,
            "fence" => 3,
            _ => 0,
        };
        p.Idle = cls switch
        {
            "noble" => w.Randf() < 0.5f ? "HR_EM_nod" : "HR_loco_idle",
            "scholar" or "clerk" => "HR_ID_browse",
            "beggar" or "kinhood" => w.Randf() < 0.5f ? "HR_ID_warm_hands" : "HR_ID_shelter",
            "fence" or "busker" or "guard" => w.Randf() < 0.5f ? "HR_ID_lean_wait" : "HR_loco_idle",
            "trader" => "HR_ID_browse",
            _ => w.Randf() < 0.3f ? "HR_ID_lean_wait" : w.Randf() < 0.5f ? "HR_EM_shrug" : "HR_loco_idle",
        };
        p.Work = cls switch
        {
            "busker" => "HR_EM_cheer", "trader" or "servant" => "HR_EM_beckon", "beggar" => "HR_EM_palm", "guard" => "HR_EM_point",
            "scholar" or "clerk" => "HR_ID_browse", "noble" => "HR_EM_laugh", _ => "HR_ID_browse",
        };
        return p;
    }

    /// <summary>12/29 body variety: a body type and what it does to the walk. Pace and stride multiply, Taller is metres.</summary>
    public sealed record BodyType(BodyShape Shape, float Pace, float Stride, float Taller, float Sway);
    static readonly BodyType
        Stout = new(BodyShape.Stout, 0.76f, 0.82f, -0.05f, 0.075f), Burly = new(BodyShape.Burly, 0.92f, 1.0f, 0.1f, 0.045f),
        Lanky = new(BodyShape.Lanky, 1.14f, 1.16f, 0.13f, 0f), Gaunt = new(BodyShape.Gaunt, 0.98f, 0.94f, -0.02f, 0f),
        Stocky = new(BodyShape.Stocky, 1.0f, 0.84f, -0.12f, 0.035f), Fit = new(BodyShape.Athletic, 1.12f, 1.04f, 0f, 0f),
        Plain = new(BodyShape.Sturdy, 1.0f, 1.0f, 0f, 0f), Heavyset = new(BodyShape.Heavy, 0.86f, 0.92f, 0.03f, 0.05f),
        Matron = new(BodyShape.Matron, 0.8f, 0.84f, -0.03f, 0.065f), Curvy = new(BodyShape.Curvy, 1.0f, 0.96f, 0f, 0.03f),
        Willow = new(BodyShape.Willow, 1.12f, 1.12f, 0.1f, 0f), Strong = new(BodyShape.Strong, 1.04f, 1.0f, 0.05f, 0.015f),
        Slight = new(BodyShape.Slight, 1.06f, 0.96f, -0.04f, 0f), Thin = new(BodyShape.Gaunt, 1.04f, 0.94f, -0.05f, 0f);
    // one hand of six a class: neighbours in the hand are opposites, so any two or three people of a job already differ
    static readonly BodyType[]
        TownMen = { Stout, Lanky, Plain, Stocky, Gaunt, Heavyset }, TownWomen = { Matron, Willow, Curvy, Strong, Slight, Thin },
        LabourMen = { Burly, Stocky, Lanky, Heavyset, Plain, Fit }, LabourWomen = { Strong, Matron, Willow, Strong, Curvy, Slight },
        GuardMen = { Plain, Burly, Fit, Stocky, Lanky, Heavyset }, GuardWomen = { Strong, Willow, Strong, Slight, Curvy, Strong },
        QuickMen = { Fit, Lanky, Gaunt, Fit, Stocky, Lanky }, QuickWomen = { Slight, Willow, Strong, Slight, Curvy, Willow },
        KinMen = { Fit, Slight, Gaunt, Fit, Slight, Plain }, KinWomen = { Slight, Willow, Thin, Slight, Strong, Curvy },
        PoorMen = { Gaunt, Lanky, Plain, Gaunt, Stocky, Gaunt }, PoorWomen = { Thin, Slight, Matron, Thin, Willow, Slight },
        RichMen = { Stout, Lanky, Heavyset, Plain, Stout, Fit }, RichWomen = { Matron, Willow, Curvy, Slight, Matron, Willow };

    /// <summary>The body a class deals to its <paramref name="k"/>th person.</summary>
    public static BodyType TypeFor(string cls, bool woman, int k)
    {
        var hand = cls switch
        {
            "porter" or "smith" or "farm" => woman ? LabourWomen : LabourMen,
            "guard" => woman ? GuardWomen : GuardMen,
            "runner" or "flame" => woman ? QuickWomen : QuickMen,
            "kin" or "kinhood" => woman ? KinWomen : KinMen,
            "beggar" or "sweeper" => woman ? PoorWomen : PoorMen,
            "noble" => woman ? RichWomen : RichMen,
            _ => woman ? TownWomen : TownMen,
        };
        return hand[(k % hand.Length + hand.Length) % hand.Length];
    }

    static int Hash(string s)
    {
        unchecked { int h = 17; foreach (var c in s) h = h * 31 + c; return h & 0x7fffffff; }
    }
}
