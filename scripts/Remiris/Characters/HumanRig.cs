using System;
using Godot;
using System.Collections.Generic;
using Remiris.Player;
using Remiris.Shared;

namespace Remiris.Characters;

/// <summary>
/// PLACEHOLDER low-poly human for the player (Oriid's pick, 12/01: "Built-in low-poly human"). Replaces the capsule
/// read until Framer's rigged model exists. Jointed primitives under <c>Visual/Human</c>, posed every frame from the
/// movement and combat state (procedural animation, no clips, no third-party assets).
/// The old <c>Visual/Body</c> and <c>Visual/Visor</c> stay in the tree (tests, BodyCondition and EmbodiedRemiris read
/// them) but render on no layer. The shirt copies Body's live material, so condition tints and the embodied look carry
/// over, and Body's posture / limp offsets are copied onto the rig.
/// Proportions are a [GUESS] for a 1.83 m adult (feet at y = 0, facing -Z). Animation tunables live in Constants.cs.
/// </summary>
public partial class HumanRig : Node3D
{
    // ---- proportions (metres, [GUESS] placeholder body) ----
    const float HipY = 0.94f, HipHalfW = 0.095f, ThighLen = 0.44f, ShinLen = 0.42f, AnkleY = 0.08f;
    const float SpineLen = 0.26f, ChestLen = 0.24f, NeckLen = 0.08f, HeadR = 0.115f;
    const float ShoulderHalfW = 0.19f, UpperArmLen = 0.28f, ForearmLen = 0.25f;

    public Node3D Hips { get; private set; }
    public Node3D Spine { get; private set; }
    public Node3D Chest { get; private set; }
    public Node3D Head { get; private set; }
    public Node3D ShoulderL { get; private set; }
    public Node3D ShoulderR { get; private set; }
    public Node3D ElbowL { get; private set; }
    public Node3D ElbowR { get; private set; }
    public Node3D ThighL { get; private set; }
    public Node3D ThighR { get; private set; }
    public Node3D KneeL { get; private set; }
    public Node3D KneeR { get; private set; }
    public Node3D HandR { get; private set; }
    public Node3D HandL { get; private set; }
    /// <summary>Current animation pose name, for tests and the F9 debug read.</summary>
    public string Pose { get; private set; } = "idle";
    public float GaitPhase { get; private set; }

    PlayerController _p;
    Node3D _visual;
    MeshInstance3D _body, _visor;
    Vector3 _bodyHomePos, _bodyHomeRot;
    Material _shirtFrom, _bodyMat0;
    /// <summary>The player's shirt (Oriid 12/09: linen, not the teal pill colour; the emerald stays on the neck cloth).</summary>
    readonly Material _linen = Mat(new Color("#D8CDB4"), 0.9f);
    readonly System.Collections.Generic.List<MeshInstance3D> _shirt = new();
    float _t, _dodgeT, _attackSide = 1f, _runN;
    CombatPhase _lastPhase = CombatPhase.Idle;

    // current joint angles (smoothed toward targets)
    readonly float[] _a = new float[Joint.Count];
    readonly float[] _target = new float[Joint.Count];
    Vector3 _rootRot, _rootRotT, _rootPos, _rootPosT;

    public static class Joint
    {
        public const int HipsX = 0, SpineX = 1, SpineY = 2, ChestX = 3, HeadX = 4, HeadY = 5;
        public const int ShLX = 6, ShLZ = 7, ShRX = 8, ShRZ = 9, ElL = 10, ElR = 11;
        public const int ThLX = 12, ThLZ = 13, ThRX = 14, ThRZ = 15, KnL = 16, KnR = 17, HipDrop = 18, SpineZ = 19;
        public const int Count = 20;
    }

    /// <summary>Build the rig under the player's Visual node and hide the capsule. Safe to call twice.</summary>
    public static HumanRig Attach(PlayerController p)
    {
        var vis = p?.GetNodeOrNull<Node3D>("Visual");
        if (vis == null) return null;
        var have = vis.GetNodeOrNull<HumanRig>("Human");
        if (have != null) return have;
        var rig = new HumanRig { Name = "Human" };
        rig._p = p;
        rig._visual = vis;
        vis.AddChild(rig);
        if (p.Seat != 0) rig._shape = BodyShape.Sturdy;   // 12/29: training shapes seat 1's body only
        rig.Build();
        return rig;
    }

    // Grounded look (12/09): a faint rim keeps people readable at night without toon bands.
    public static StandardMaterial3D Mat(Color c, float rough = 0.85f) => new() { AlbedoColor = c, Roughness = rough, RimEnabled = true, Rim = 0.25f, RimTint = 0.5f };

    /// <summary>Colours for a rig. Null fields take the player's placeholder palette.</summary>
    public sealed class Look
    {
        public Color? Shirt, Pants, Skin, Hair, Boots, Skirt;
        public bool HairCap = true;
        /// <summary>Grounded look (Oriid card 12/09): 1800s clothes over the rig. Waistcoat in this colour, long sleeves,
        /// stand collar, coat tails. Null = the plain shirt.</summary>
        public Color? Coat;
        /// <summary>Grounded look (Oriid card 12/09): a sergeant's kettle helm (steel) and a tabard in this colour.</summary>
        public Color? Tabard;
        /// <summary>Faces and hair (12/09, lamp ceiling): short, swept, pinned, tied, long, spiky, cropped. Null = short.</summary>
        public string HairStyle;
        /// <summary>null, "moustache" or "beard".</summary>
        public string Beard;
        public Color? Eyes;
        /// <summary>Eye size: 1 = grounded, about 1.35 = gamey (the faces card).</summary>
        public float EyeScale = 1.2f;   // Oriid 12/09 17:37 ET: "1.2 slightly bigger" (the in-between size, a little bigger than grounded 1.0)
        /// <summary>Whisper Shards on a cord at the left wrist (Kaelin, bible DRAFT): small glowing crystals.</summary>
        public bool Shards;
        /// <summary>Bare feet (Kaelin, bible DRAFT): the boots take the skin colour.</summary>
        public bool Barefoot;
        /// <summary>A cape from the shoulders to the calves (Aldric: red, canon style D).</summary>
        public Color? Cape;
        /// <summary>A metal cuirass over the chest (Aldric: the sun cuirass, canon style D).</summary>
        public Color? Cuirass;
        /// <summary>A soft hood; with <see cref="HoodEars"/> two long ears lie flat in folds (Irena, Rabbit Folk).</summary>
        public Color? Hood;
        public bool HoodEars;
        /// <summary>A flat cap (Mirela, the night lamplighter).</summary>
        public Color? Cap;
        /// <summary>Neck cloth with period clothes; null = a darker shirt colour. The player's is Oriid emerald.</summary>
        public Color? NeckCloth;
        /// <summary>Dark stand-in. No eyes, no nose, one colour.</summary>
        public bool Silhouette;
        /// <summary>12/13 lane C (Oriid's direction 12/13): Veiled Flame armor on the rigged body, slim pewter plates with
        /// seams lit in Ramiri. "vale", "scout" or "bulwark" (each member's suit has its own signature part). Null = none.</summary>
        public string Flame;
        /// <summary>The Flame helm, folded up out of the collar: one shell with a lit visor slit (hides the face).</summary>
        public bool FlameHelm;
        /// <summary>The Flame cloak: 0 none, 1 worn with the hood up (in the city), 2 thrown back over the left shoulder.</summary>
        public int FlameCloak;
        /// <summary>12/13: a named cast member (wade, katrina, saiya, kaelin, rhen, lirael, irena, holm, vale, aldric, mirela).
        /// Set by <see cref="CastLook"/>; such a look goes on the rigged body with that person's build, outfit and face.</summary>
        public string Cast;
        /// <summary>12/13 crowd (tier 1): the outfit kit of a townsperson ("f_noble", "f_porter", ...), drawn by
        /// SkinnedBody.CastKit; set by CrowdLooks. Null for anyone else.</summary>
        public string Folk;
        /// <summary>12/13 crowd: this person's own face (null: the cast's or the player's).</summary>
        public SculptHead.Face FaceShape;
        /// <summary>12/13 crowd: the shared mesh's cache key (same key, same mesh).</summary>
        public string CrowdKey;
    }

    // ---- NPC mode: no PlayerController. Speed comes from how far the rig moved; poses are set by the owner. ----
    public bool IsNpc => _p == null;
    /// <summary>NPC: lying limp (fallen). The owner tilts the figure; the rig only goes slack.</summary>
    public bool NpcFallen;
    /// <summary>NPC: on the stones but alive (the downed cult runner). Crawls when the owner moves it.</summary>
    public bool NpcDowned;
    /// <summary>NPC: 0..1 through a weapon swing (guards, scripted cultists). 0 = no swing.</summary>
    public float NpcSwing;
    /// <summary>NPC: arms up and braced (a scared civilian running).</summary>
    public bool NpcPanic;
    /// <summary>NPC: guard stance between swings (arms up, front foot forward).</summary>
    public bool Guarding;
    public float NpcWalkRef = 1.4f;
    // ---- 12/13 crowd: each townsperson's own walk and stance (set by CrowdLooks / LivingBodies.Play)
    /// <summary>Gait speed in rig m/s when the owner moves the body in steps (the city's life step); -1 = from motion.</summary>
    public float NpcGaitSpeed = -1f;
    /// <summary>12/31: seated on something SeatHigh above the ground the body stands on. 1 = hands on the knees, 2 = talking, 3 = eating, 0 = up.</summary>
    public int NpcSit;
    /// <summary>Stride length and arm swing (1 = the default walk), and a forward stoop in radians (the old, the tired).</summary>
    public float NpcStride = 1f, NpcArmAmp = 1f, NpcHunch;
    /// <summary>12/29: a heavy body rolls from foot to foot as it walks (radians of side-to-side sway).</summary>
    public float NpcSway;
    /// <summary>Standing still: a looping clip (browse, lean and wait, warm hands, nods), at this rate and phase.</summary>
    public string NpcIdleClip; public float NpcIdleRate = 1f, NpcIdlePhase;
    /// <summary>Arms while walking or standing: 0 free, 1 hands behind the back, 2 a load on the right shoulder,
    /// 3 arms folded, 4 a staff or spear held upright in the right hand, 5 a basket or book on the left arm.</summary>
    public int NpcCarry;
    Vector3 _lastPos;
    bool _hasLast;
    float _npcSpeed;

    /// <summary>A human figure for an NPC under <paramref name="parent"/>, scaled to <paramref name="height"/> metres.</summary>
    public static HumanRig MakeNpc(Node3D parent, float height, Look look)
    {
        var rig = new HumanRig { Name = "Human" };
        parent.AddChild(rig);
        rig.Scale = Vector3.One * (height / 1.83f);
        // 12/13 lane C: the Veiled Flame armor lives on the rigged body, so Flame members wear it (other folk keep the pieces)
        rig._noBody = SkinnedBody.On && look != null && (look.Flame != null || look.FlameCloak > 0 || look.Cast != null);
        // 12/13: the named cast wear the rigged body too, each in their own build (BodyShape.ForCast)
        if (rig._noBody) rig._shape = BodyShape.ForCast(look.Cast) ?? BodyShape.Sturdy;   // 12/29: never the player's own (changing) build
        rig.Build(look);
        return rig;
    }

    /// <summary>12/13 crowd (tier 1): a townsperson on the rigged body. One shared mesh per person-kind (head, clothes and
    /// props merged: one draw and one shadow draw), its own skeleton, the NPC gait with this person's walk.</summary>
    public static HumanRig MakeCrowd(Node3D parent, float height, Look look, BodyShape shape)
    {
        var rig = new HumanRig { Name = "Human", _noBody = true, _crowd = true, _shape = shape };
        parent.AddChild(rig);
        rig.Scale = Vector3.One * (height / 1.83f);
        rig.Build(look);
        return rig;
    }
    bool _crowd;
    /// <summary>12/13 crowd: CPU spent posing crowd rigs and their bodies (Stopwatch ticks; the street sheet reads it).</summary>
    public static long CrowdTicks;
    /// <summary>A crowd body (MakeCrowd).</summary>
    public bool IsCrowd => _crowd;

    /// <summary>12/13: a stand-alone rig in the player's rigged body (pose sheets, the silhouette pick, cutscenes).
    /// <paramref name="shape"/> null = the current body shape.</summary>
    public static HumanRig MakePlayerBody(Node3D parent, BodyShape shape = null, bool rigged = true, string flame = null)
    {
        var rig = new HumanRig { Name = "Human", _noBody = rigged, _shape = shape };
        parent.AddChild(rig);
        rig.BuildParts(PlayerLook(rigged ? shape ?? BodyShape.Current : null, rigged ? flame : null), rigged && flame != null ? null : rig._linen);   // the suit's dark underlayer, not linen
        return rig;
    }
    BodyShape _shape;
    float _hipY = HipY, _shinTip = ShinLen + 0.06f;
    /// <summary>A body with other leg lengths (the rigged body's proportions): standing hip height and knee-to-sole.</summary>
    /// <summary>Radians the arms hang out from the body (the rigged body's girth needs the room).</summary>
    public float ArmOut;
    public void FitLegs(float hipY, float shinTip) { _hipY = hipY; _shinTip = shinTip; if (Hips != null) Hips.Position = new Vector3(0f, hipY, 0f); }

    /// <summary>Move a hat or prop onto a rig joint, keeping where it sits at rest.</summary>
    public void Adopt(Node3D piece, Node3D joint)
    {
        var g = piece.GlobalTransform;
        piece.GetParent()?.RemoveChild(piece);
        joint.AddChild(piece);
        piece.GlobalTransform = g;
    }

    void Build(Look look = null)
    {
        if (_visual == null) { BuildParts(look ?? new Look(), null); return; }
        _body = _visual.GetNodeOrNull<MeshInstance3D>("Body");
        _visor = _visual.GetNodeOrNull<MeshInstance3D>("Visor");
        if (_body != null)
        {
            _bodyHomePos = _body.Position; _bodyHomeRot = _body.Rotation;
            Remiris.World.LayerSwap.Set(_body, 0); _body.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        }
        if (_visor != null) { Remiris.World.LayerSwap.Set(_visor, 0); _visor.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; }

        var shirtMat = (_body?.GetActiveMaterial(0) as Material) ?? Mat(new Color(0.145f, 0.69f, 0.57f));
        _shirtFrom = _bodyMat0 = shirtMat;
        _noBody = SkinnedBody.On;   // 12/13: the rigged body replaces the primitive pieces (--old-body: the pieces)
        BuildParts(PlayerLook(_noBody ? BodyShape.Current : null, _noBody ? PlayerFlameNow : null), _noBody && PlayerFlameNow != null ? null : _linen);   // linen shirt; condition tints and the embodied look still swap in (SyncShirt)
    }

    void BuildParts(Look look, Material shirtOverride)
    {
        if (look.Silhouette)
        {
            var ink = Mat(new Color(0.07f, 0.07f, 0.08f), 1f);
            Hips = Joint3(this, "Hips", new Vector3(0, HipY, 0));
            Part(Hips, new BoxMesh { Size = new Vector3(0.32f, 0.16f, 0.2f) }, ink, new Vector3(0, -0.02f, 0));
            Spine = Joint3(Hips, "Spine", new Vector3(0, 0.06f, 0));
            Shirt(Part(Spine, new CylinderMesh { TopRadius = 0.15f, BottomRadius = 0.14f, Height = SpineLen }, ink, new Vector3(0, SpineLen * 0.5f, 0), new Vector3(1f, 1f, 0.68f)));
            Chest = Joint3(Spine, "Chest", new Vector3(0, SpineLen, 0));
            Shirt(Part(Chest, new CylinderMesh { TopRadius = 0.19f, BottomRadius = 0.15f, Height = ChestLen }, ink, new Vector3(0, ChestLen * 0.5f, 0), new Vector3(1f, 1f, 0.62f)));
            Part(Hips, new CylinderMesh { TopRadius = 0.15f, BottomRadius = 0.15f, Height = 0.05f }, ink, new Vector3(0, 0.07f, 0), new Vector3(1f, 1f, 0.7f));
            var neckS = Joint3(Chest, "Neck", new Vector3(0, ChestLen, 0));
            Part(neckS, new CylinderMesh { TopRadius = 0.05f, BottomRadius = 0.06f, Height = NeckLen + 0.04f }, ink, new Vector3(0, NeckLen * 0.5f, 0));
            Head = Joint3(neckS, "Head", new Vector3(0, NeckLen, 0));
            Part(Head, new SphereMesh { Radius = HeadR, Height = HeadR * 2.15f }, ink, new Vector3(0, HeadR, 0), new Vector3(0.92f, 1f, 1f));
            (ShoulderL, ElbowL, HandL) = Arm(-1, ink, ink);
            (ShoulderR, ElbowR, HandR) = Arm(1, ink, ink);
            (ThighL, KneeL) = Leg(-1, ink, ink);
            (ThighR, KneeR) = Leg(1, ink, ink);
            Apply(1f);
            return;
        }
        if (look.HairStyle == null) look = Varied(look);   // townsfolk: no two alike (12/09)
        var skin = Mat(look.Skin ?? new Color(0.86f, 0.68f, 0.54f));      // [GUESS] placeholder palette
        var pants = Mat(look.Pants ?? new Color(0.25f, 0.24f, 0.30f));
        var boots = look.Barefoot ? Mat(look.Skin ?? new Color(0.86f, 0.68f, 0.54f)) : Mat(look.Boots ?? new Color(0.22f, 0.15f, 0.10f));
        var hair = Mat(look.Hair ?? new Color(0.26f, 0.17f, 0.10f), 0.95f);
        var dark = Mat(new Color(0.08f, 0.07f, 0.07f), 0.4f);
        var shirt = shirtOverride ?? Mat(look.Shirt ?? new Color(0.145f, 0.69f, 0.57f));

        Hips = Joint3(this, "Hips", new Vector3(0, HipY, 0));
        BodyPart(Hips, new BoxMesh { Size = new Vector3(0.32f, 0.16f, 0.2f) }, pants, new Vector3(0, -0.02f, 0));
        Spine = Joint3(Hips, "Spine", new Vector3(0, 0.06f, 0));
        Shirt(BodyPart(Spine, new CylinderMesh { TopRadius = 0.15f, BottomRadius = 0.14f, Height = SpineLen }, shirt, new Vector3(0, SpineLen * 0.5f, 0), new Vector3(1f, 1f, 0.68f)));
        Chest = Joint3(Spine, "Chest", new Vector3(0, SpineLen, 0));
        Shirt(BodyPart(Chest, new CylinderMesh { TopRadius = 0.19f, BottomRadius = 0.15f, Height = ChestLen }, shirt, new Vector3(0, ChestLen * 0.5f, 0), new Vector3(1f, 1f, 0.62f)));
        // belt line
        BodyPart(Hips, new CylinderMesh { TopRadius = 0.15f, BottomRadius = 0.15f, Height = 0.05f }, boots, new Vector3(0, 0.07f, 0), new Vector3(1f, 1f, 0.7f));

        var neck = Joint3(Chest, "Neck", new Vector3(0, ChestLen, 0));
        BodyPart(neck, new CylinderMesh { TopRadius = 0.05f, BottomRadius = 0.06f, Height = NeckLen + 0.04f }, skin, new Vector3(0, NeckLen * 0.5f, 0));
        Head = Joint3(neck, "Head", new Vector3(0, NeckLen, 0));
        bool underHelm = look.Tabard != null || look.Hood != null;
        if (_crowd) { }   // the head is merged into the crowd body's mesh (SkinnedBody.CrowdHead)
        else if (_noBody && SculptHead.On)
        {   // 12/13 detail pass: the rigged body's sculpted head (skull, nose, ears, eyes and lids, brows, hair shell)
            SculptHead.Build(Head, look, look.HairCap, underHelm);
            if (look.HairCap) Hair(look, hair, underHelm, shell: true);
        }
        else
        {
            Part(Head, new SphereMesh { Radius = HeadR, Height = HeadR * 2.15f }, skin, new Vector3(0, HeadR, 0), new Vector3(0.92f, 1f, 1f));
            Face(look, skin, hair);
            if (look.HairCap) Hair(look, hair, underHelm);
        }

        (ShoulderL, ElbowL, HandL) = Arm(-1, shirt, skin);
        (ShoulderR, ElbowR, HandR) = Arm(1, shirt, skin);
        (ThighL, KneeL) = Leg(-1, pants, boots);
        (ThighR, KneeR) = Leg(1, pants, boots);
        if (look.Skirt is Color sk && !_noBody)   // the rigged body draws its own skirt
            Part(Hips, new CylinderMesh { TopRadius = 0.17f, BottomRadius = 0.33f, Height = 0.62f }, Mat(sk), new Vector3(0, -0.28f, 0));
        if (look.Shards && !_crowd)
        {
            var glow = new StandardMaterial3D { AlbedoColor = new Color("#CFE8F0"), EmissionEnabled = true, Emission = new Color("#9FD8F0"), EmissionEnergyMultiplier = 0.8f, Roughness = 0.2f };
            Part(HandL, new TorusMesh { InnerRadius = 0.04f, OuterRadius = 0.048f, Rings = 12, RingSegments = 6 }, Mat(new Color("#4A3A2A")), new Vector3(0, 0.03f, 0));
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.Tau / 4f + 0.4f;
                Part(HandL, new PrismMesh { Size = new Vector3(0.016f, 0.03f, 0.016f) }, glow, new Vector3(Mathf.Cos(a) * 0.05f, 0.015f, Mathf.Sin(a) * 0.05f)).Rotation = new Vector3(Mathf.Pi, 0, 0);
            }
        }
        if (_noBody) Skinned = SkinnedBody.Make(this, look, look.Flame != null ? Mat(look.Shirt ?? FlameUnder) : shirtOverride ?? shirt, _shape, _crowd);   // NPCs wear their own shirt; under Flame plate, the dark underlayer   // NPCs in the rigged body wear their own shirt
        else if (look.Coat is Color cc) PeriodClothes(Mat(cc, 0.7f), shirt, boots, Mat(look.NeckCloth ?? (look.Shirt ?? cc).Darkened(0.35f), 0.8f));
        if (_crowd) { Apply(1f); return; }   // crowd: no primitive pieces at all
        if (look.Tabard is Color tc) SergeantKit(Mat(tc, 0.9f), boots, hair);
        CastKit(look);
        Apply(1f);
    }

    static int _folkMade;
    static readonly Color[] SkinTones = { new("#E8C4A6"), new("#DBB08E"), new("#C99A74"), new("#A8785A"), new("#8A5E44"), new("#6E4632"), new("#F0D2BA") };
    static readonly Color[] HairTones = { new("#2A1C14"), new("#4A3020"), new("#6A4A2A"), new("#8A6A3E"), new("#B89A6A"), new("#1A1A1C"), new("#7A3A22"), new("#9A9A96") };
    static readonly Color[] EyeTones = { new("#4A3426"), new("#3A2A20"), new("#4A6A8A"), new("#5A6A4A"), new("#6A5A3A") };
    static readonly string[] Styles = { "short", "swept", "tied", "cropped", "long", "pinned", "short" };
    /// <summary>A copy of <paramref name="l"/> with a face of its own: skin, hair colour and style, eyes and sometimes a
    /// beard, picked in turn so a crowd never repeats a face. Colours the caller set are kept.</summary>
    static Look Varied(Look l)
    {
        int k = _folkMade++;
        uint h = (uint)(k * 2654435761u) ^ (uint)((l.Shirt ?? Colors.Black).ToRgba32() * 40503u);
        string style = Styles[h % (uint)Styles.Length];
        bool grey = (h >> 9) % 5 == 0;
        return new Look
        {
            Shirt = l.Shirt, Pants = l.Pants, Boots = l.Boots, Skirt = l.Skirt, HairCap = l.HairCap, Silhouette = l.Silhouette,
            Coat = l.Coat, Tabard = l.Tabard, EyeScale = l.EyeScale, Shards = l.Shards, Barefoot = l.Barefoot, Cape = l.Cape, Cuirass = l.Cuirass, Hood = l.Hood, HoodEars = l.HoodEars, Cap = l.Cap, NeckCloth = l.NeckCloth, Cast = l.Cast,
            Flame = l.Flame, FlameHelm = l.FlameHelm, FlameCloak = l.FlameCloak,
            Skin = l.Skin ?? SkinTones[(h >> 3) % (uint)SkinTones.Length],
            Hair = l.Hair ?? (grey ? HairTones[7] : HairTones[(h >> 6) % 7]),
            Eyes = l.Eyes ?? EyeTones[(h >> 12) % (uint)EyeTones.Length],
            HairStyle = style,
            Beard = l.Beard ?? (l.Skirt == null && style is "short" or "cropped" or "swept" ? ((h >> 15) % 4) switch { 0 => "beard", 1 => "moustache", _ => null } : null),
        };
    }

    /// <summary>A face at the lamp ceiling (12/09): jaw and chin, ears, eyes with whites and irises, lids, brows, a nose
    /// with a tip, a mouth. The head sphere sits at (0, HeadR, 0); the face looks down -Z.</summary>
    void Face(Look look, Material skin, Material hair)
    {
        float R = HeadR, es = look.EyeScale;
        var white = Mat(new Color("#ECE5D8"), 0.5f);
        var iris = Mat(look.Eyes ?? new Color("#4A3426"), 0.3f);
        var lip = Mat((look.Skin ?? new Color(0.86f, 0.68f, 0.54f)).Darkened(0.22f).Lerp(new Color("#A0524A"), 0.25f), 0.7f);
        var lid = Mat((look.Skin ?? new Color(0.86f, 0.68f, 0.54f)).Darkened(0.12f));
        Part(Head, new SphereMesh { Radius = 0.082f, Height = 0.15f, RadialSegments = 16, Rings = 8 }, skin, new Vector3(0, R * 0.56f, -0.025f), new Vector3(0.98f, 0.82f, 1f));   // jaw and chin
        foreach (var sx in new[] { -1f, 1f })
        {
            Part(Head, new SphereMesh { Radius = 0.026f, Height = 0.052f, RadialSegments = 10, Rings = 6 }, skin, new Vector3(sx * R * 0.9f, R * 1.0f, 0.008f), new Vector3(0.45f, 1f, 0.75f));   // ear
            var e = new Vector3(sx * 0.038f, R * 1.06f, -R * 0.84f);
            Part(Head, new SphereMesh { Radius = 0.017f * es, Height = 0.034f * es, RadialSegments = 12, Rings = 6 }, white, e, new Vector3(1.25f, 0.8f, 0.55f));
            Part(Head, new SphereMesh { Radius = 0.0105f * es, Height = 0.021f * es, RadialSegments = 10, Rings = 5 }, iris, e + new Vector3(0, -0.001f, -0.0075f), new Vector3(1f, 1f, 0.5f));
            Part(Head, new CapsuleMesh { Radius = 0.006f, Height = 0.05f * es, RadialSegments = 8, Rings = 2 }, lid, e + new Vector3(0, 0.012f * es, -0.002f)).Rotation = new Vector3(0, 0, Mathf.Pi / 2);   // upper lid
            Part(Head, new BoxMesh { Size = new Vector3(0.046f, 0.011f, 0.016f) }, hair, new Vector3(sx * 0.04f, R * 1.36f, -R * 0.83f)).Rotation = new Vector3(0, 0, Mathf.DegToRad(-7f * sx));   // brow
        }
        Part(Head, new PrismMesh { Size = new Vector3(0.026f, 0.05f, 0.03f) }, skin, new Vector3(0, R * 0.95f, -R * 0.95f));   // nose bridge
        Part(Head, new SphereMesh { Radius = 0.014f, Height = 0.026f, RadialSegments = 10, Rings = 5 }, skin, new Vector3(0, R * 0.78f, -R * 1.0f), new Vector3(1.2f, 1f, 1f));   // nose tip
        Part(Head, new CapsuleMesh { Radius = 0.0055f, Height = 0.045f, RadialSegments = 8, Rings = 2 }, lip, new Vector3(0, R * 0.56f, -R * 0.94f)).Rotation = new Vector3(0, 0, Mathf.Pi / 2);   // mouth
        if (look.Beard == "moustache" || look.Beard == "beard")
            Part(Head, new CapsuleMesh { Radius = 0.011f, Height = 0.075f, RadialSegments = 8, Rings = 2 }, hair, new Vector3(0, R * 0.66f, -R * 0.97f)).Rotation = new Vector3(0, 0, Mathf.Pi / 2);
        if (look.Beard == "beard")
            Part(Head, new SphereMesh { Radius = 0.08f, Height = 0.13f, RadialSegments = 16, Rings = 8 }, hair, new Vector3(0, R * 0.4f, -0.022f), new Vector3(1.0f, 0.7f, 1.0f));
    }

    /// <summary>Hair at the lamp ceiling (12/09): a close cap over the crown and back, then one shape per style.
    /// <paramref name="underHelm"/> keeps only what shows under a helm.</summary>
    void Hair(Look look, Material hair, bool underHelm, bool shell = false)
    {
        float R = HeadR;
        var style = underHelm ? "cropped" : (look.HairStyle ?? "short");
        if (!shell)
        {   // the sculpted head (SculptHead) grows its own hair shell; these are the old pieces' cap, nape and sideburns
            Part(Head, new SphereMesh { Radius = R * 1.07f, Height = R * 2.14f, RadialSegments = 20, Rings = 10 }, hair, new Vector3(0, R * 1.2f, R * 0.12f), new Vector3(0.97f, style == "cropped" ? 0.85f : 0.86f, 1f));
            Part(Head, new BoxMesh { Size = new Vector3(0.19f, 0.1f, 0.05f) }, hair, new Vector3(0, R * 0.9f, R * 0.8f));   // back of the head, down to the nape
            foreach (var sx in new[] { -1f, 1f })
                Part(Head, new BoxMesh { Size = new Vector3(0.016f, 0.05f, 0.028f) }, hair, new Vector3(sx * R * 0.9f, R * 1.25f, -R * 0.2f));   // sideburn above the ear
        }
        switch (style)
        {
            case "short" when shell:   // the shell carries the fringe
                break;
            case "short":   // a fringe swept to one side
                Part(Head, new CapsuleMesh { Radius = 0.03f, Height = 0.2f, RadialSegments = 10, Rings = 3 }, hair, new Vector3(-0.01f, R * 1.72f, -R * 0.62f), new Vector3(1f, 1f, 0.8f)).Rotation = new Vector3(0, 0, Mathf.DegToRad(80f));
                break;
            case "swept":   // brushed back with lift at the front
                if (shell) Part(Head, new SphereMesh { Radius = 0.07f, Height = 0.1f, RadialSegments = 12, Rings = 6 }, hair, new Vector3(0, R * 1.74f, -R * 0.4f), new Vector3(1.1f, 0.5f, 1.0f));   // 12/13: sits into the sculpted skull's shell
                else Part(Head, new SphereMesh { Radius = 0.07f, Height = 0.1f, RadialSegments = 12, Rings = 6 }, hair, new Vector3(0, R * 1.95f, -R * 0.35f), new Vector3(1.2f, 0.7f, 1.1f));
                break;
            case "pinned":  // pinned up at the back, a pen through the knot (Katrina, DRAFT look)
                Part(Head, new SphereMesh { Radius = 0.055f, Height = 0.1f, RadialSegments = 12, Rings = 6 }, hair, new Vector3(0, R * 1.6f, R * 1.05f));
                Part(Head, new CylinderMesh { TopRadius = 0.004f, BottomRadius = 0.004f, Height = 0.15f, RadialSegments = 6 }, Mat(new Color("#2A2420"), 0.4f), new Vector3(0.0f, R * 1.65f, R * 1.08f)).Rotation = new Vector3(0, 0, Mathf.DegToRad(70f));
                foreach (var sx in new[] { -1f, 1f })
                    Part(Head, new CapsuleMesh { Radius = shell ? 0.007f : 0.012f, Height = 0.09f, RadialSegments = 8, Rings = 2 }, hair, new Vector3(sx * R * (shell ? 0.8f : 0.82f), R * 0.95f, -R * (shell ? 0.2f : 0.3f)));   // loose strands by the face
                break;
            case "tied":    // a low tail at the nape
                Part(Head, new CapsuleMesh { Radius = 0.026f, Height = 0.2f, RadialSegments = 10, Rings = 3 }, hair, new Vector3(0, R * 0.5f, R * 1.08f)).Rotation = new Vector3(Mathf.DegToRad(-12f), 0, 0);
                Part(Head, new CylinderMesh { TopRadius = 0.022f, BottomRadius = 0.022f, Height = 0.015f, RadialSegments = 10 }, Mat(new Color("#6A4A3A")), new Vector3(0, R * 0.98f, R * 1.0f));
                break;
            case "braid":   // one long braid down the back, storm-glass beads (Rhen, bible DRAFT)
            {
                var bead = new StandardMaterial3D { AlbedoColor = new Color("#9FC8D8"), EmissionEnabled = true, Emission = new Color("#5FA8C8"), EmissionEnergyMultiplier = 0.4f, Roughness = 0.15f };
                for (int i = 0; i < 6; i++)
                    Part(Head, new SphereMesh { Radius = 0.026f - i * 0.002f, Height = 0.05f - i * 0.004f, RadialSegments = 10, Rings = 5 }, hair, new Vector3(0, R * (0.75f - i * 0.38f), R * (1.05f + i * 0.04f)), new Vector3(1f, 1.2f, 1f));
                for (int i = 0; i < 3; i++)
                    Part(Head, new SphereMesh { Radius = 0.012f, Height = 0.024f, RadialSegments = 8, Rings = 4 }, bead, new Vector3(0.018f * (i % 2 == 0 ? 1 : -1), R * (-0.55f - i * 0.12f), R * 1.3f));
                break;
            }
            case "long":    // falls to the shoulders
                Part(Head, new CapsuleMesh { Radius = 0.1f, Height = 0.3f, RadialSegments = 14, Rings = 4 }, hair, new Vector3(0, R * 0.62f, R * (shell ? 0.7f : 0.62f)), new Vector3(shell ? 0.98f : 1.08f, 1f, 0.55f));
                foreach (var sx in new[] { -1f, 1f })   // 12/13: thinner locks behind the ears on the sculpted head
                    Part(Head, new CapsuleMesh { Radius = shell ? 0.016f : 0.025f, Height = 0.2f, RadialSegments = 8, Rings = 2 }, hair, new Vector3(sx * R * (shell ? 0.84f : 0.92f), R * 0.7f, R * (shell ? 0.22f : -0.05f)));
                break;
            case "spiky":   // rough and unkempt (Wade, Guts-like)
                for (int i = 0; i < 9; i++)
                {
                    float a = -1.1f + i * 0.275f;
                    var c = Part(Head, new CylinderMesh { TopRadius = 0f, BottomRadius = 0.028f, Height = 0.09f, RadialSegments = 6 }, hair, new Vector3(Mathf.Sin(a) * R * 0.85f, R * 1.62f + Mathf.Cos(a) * R * 0.32f, (i % 2 == 0 ? -0.3f : 0.15f) * R));
                    c.Rotation = new Vector3(Mathf.DegToRad(i % 2 == 0 ? -25f : 10f), 0, -a * 0.9f);
                }
                break;
        }
    }

    /// <summary>The player's clothes (Oriid card 12/09: period clothes, not a modern T-shirt).</summary>
    /// <summary>The player's look in a body shape's hair (12/13 silhouette sheet).</summary>
    public static Look PlayerLook(BodyShape shape, string flame = null)
    {
        var l = flame != null ? FlameLook(flame, System.Array.IndexOf(PlayerSuits, flame) >= 0 ? 0 : 2) : PlayerLook();   // Vale's suits: cloak thrown back; the player's own suits (12/13): no cloak in play
        if (flame != null) { l.Skin = null; l.Hair = null; l.Eyes = new Color("#3E5A3A"); }   // the player keeps their own face and hair
        if (shape?.Hair != null) l.HairStyle = shape.Hair;
        return l;
    }

    /// <summary>12/13 (DRAFT): the player in a Veiled Flame suit (vale, scout or bulwark) for trying the armor on the
    /// player's own body: --player-flame=scout. Null = the period clothes. When the player joins the Flame in the story,
    /// the story sets this.</summary>
    public static string PlayerFlame = ReadPlayerFlame();
    /// <summary>The suit the player wears now: the --player-flame try-on, else the story's suit once flame.armor.worn is set (12/13).</summary>
    public static string PlayerFlameNow => PlayerFlame ?? PlayerSuit();
    static string ReadPlayerFlame()
    {
        foreach (var a in OS.GetCmdlineUserArgs()) if (a.StartsWith("--player-flame=")) return a["--player-flame=".Length..];
        return null;
    }

    public static Look PlayerLook() => new() { Coat = new Color("#4A3A2C"), NeckCloth = new Color("#25B091"), HairStyle = "short", Eyes = new Color("#3E5A3A") };

    /// <summary>12/13: the player's own Veiled Flame suits: lantern (lit wrist rings where the hand circles form, lit spine seam),
    /// mantle (half-cape, wide sword-side pauldron, lit double cuffs at the wrists), runner (light plates, calf fins).
    /// Oriid picked B, the mantle, on 12/13; it is the default.</summary>
    public static readonly Color FlameUnder = new("#2B2E33");
    public static readonly string[] PlayerSuits = { "lantern", "mantle", "runner" };
    public const string DefaultSuit = "mantle";   // Oriid's pick 12/13 (suit B)
    /// <summary>The suit the player wears once sworn and mustered (flame.armor.worn): world value flame.suit, else the mantle.
    /// Null before then, so the period clothes stay.</summary>
    public static string PlayerSuit()
    {
        if (!Remiris.Core.StoryFlags.Has("flame.armor.worn")) return null;
        string pick = Remiris.Story.WorldState.Get("flame.suit");
        return System.Array.IndexOf(PlayerSuits, pick) >= 0 ? pick : DefaultSuit;
    }

    /// <summary>12/13: rebuild the player's rigged body in their Flame suit (after the muster) or back to the period clothes.</summary>
    public void WearFlame()
    {
        if (Skinned == null) return;
        Skinned.Rebuild(PlayerLook(_shape ?? BodyShape.Current, PlayerFlameNow));
    }

    /// <summary>12/29 body variety: the player's rigged body in other proportions (training, PlayerBuild). Weapons, orbs and
    /// props stay on the joints; the shirt keeps its material; worn armour is put on the new skeleton. No-op when it is
    /// already this shape.</summary>
    public bool Reshape(BodyShape shape)
    {
        if (_p == null || Skinned == null || shape == null || Skinned.Shape.Id == shape.Id) return false;
        var old = Skinned;
        RemoveChild(old);
        Skinned = SkinnedBody.Make(this, PlayerLook(shape, PlayerFlameNow), old.ShirtMaterial, shape);
        old.QueueFree();
        Remiris.Systems.Growth.Dress?.Invoke(_p, Remiris.Systems.Growth.WornOf(_p.Seat));
        return true;
    }

    static readonly Color Brass = new("#B08A4A"), Steel = new("#8C9096");

    /// <summary>1800s working clothes: waistcoat over a long-sleeved shirt, stand collar and neck cloth, belt, coat tails.</summary>
    void PeriodClothes(Material coat, Material shirt, Material belt, Material neckCloth)
    {
        var brass = new StandardMaterial3D { AlbedoColor = Brass, Metallic = 0.7f, Roughness = 0.4f, RimEnabled = true, Rim = 0.25f, RimTint = 0.5f };
        Part(Spine, new CylinderMesh { TopRadius = 0.158f, BottomRadius = 0.15f, Height = SpineLen, RadialSegments = 20 }, coat, new Vector3(0, SpineLen * 0.5f, 0.004f), new Vector3(1f, 1f, 0.7f));
        Part(Chest, new CylinderMesh { TopRadius = 0.198f, BottomRadius = 0.158f, Height = ChestLen * 0.9f, RadialSegments = 20 }, coat, new Vector3(0, ChestLen * 0.45f, 0.004f), new Vector3(1f, 1f, 0.66f));
        // the shirt shows down the open front, three brass buttons on the waistcoat edge
        Shirt(Part(Chest, new BoxMesh { Size = new Vector3(0.06f, ChestLen * 0.7f, 0.02f) }, shirt, new Vector3(0, ChestLen * 0.6f, -0.122f)));
        for (int i = 0; i < 3; i++)
            Part(Spine, new SphereMesh { Radius = 0.011f, Height = 0.022f, RadialSegments = 8, Rings = 4 }, brass, new Vector3(0.035f, 0.05f + 0.07f * i, -0.108f));
        // stand collar and neck cloth
        var neck = Chest.GetNode<Node3D>("Neck");
        Shirt(Part(neck, new CylinderMesh { TopRadius = 0.068f, BottomRadius = 0.075f, Height = 0.07f, RadialSegments = 16 }, shirt, new Vector3(0, 0.02f, 0)));
        Part(neck, new BoxMesh { Size = new Vector3(0.07f, 0.05f, 0.03f) }, neckCloth, new Vector3(0, -0.005f, -0.07f));   // neck cloth (the player's: Oriid emerald)
        // belt and buckle
        Part(Hips, new CylinderMesh { TopRadius = 0.158f, BottomRadius = 0.158f, Height = 0.045f, RadialSegments = 20 }, belt, new Vector3(0, 0.07f, 0), new Vector3(1f, 1f, 0.72f));
        Part(Hips, new BoxMesh { Size = new Vector3(0.05f, 0.04f, 0.012f) }, brass, new Vector3(0, 0.07f, -0.115f));
        // coat tails behind and at the sides (open at the front, so the stride never cuts through them)
        foreach (var sx in new[] { -1f, 1f })
        {
            var t = Part(Hips, new BoxMesh { Size = new Vector3(0.17f, 0.46f, 0.022f) }, coat, new Vector3(0.085f * sx, -0.17f, 0.118f));
            t.Rotation = new Vector3(Mathf.DegToRad(-8f), Mathf.DegToRad(10f * sx), 0);
            var w = Part(Hips, new BoxMesh { Size = new Vector3(0.022f, 0.42f, 0.13f) }, coat, new Vector3(0.168f * sx, -0.15f, 0.04f));
            w.Rotation = new Vector3(0, 0, Mathf.DegToRad(-5f * sx));
        }
        // long sleeves with turned-back cuffs: no bare forearms
        foreach (var el in new[] { ElbowL, ElbowR })
        {
            Shirt(Part(el, new CapsuleMesh { Radius = 0.05f, Height = ForearmLen * 0.9f, RadialSegments = 12 }, shirt, new Vector3(0, -ForearmLen * 0.42f, 0)));
            Part(el, new CylinderMesh { TopRadius = 0.054f, BottomRadius = 0.058f, Height = 0.05f, RadialSegments = 12 }, coat, new Vector3(0, -ForearmLen * 0.82f, 0));
        }
    }

    /// <summary>Named cast pieces (12/09): cape, cuirass, hood with lying ears, flat cap.</summary>
    void CastKit(Look look)
    {
        float R = HeadR;
        if (look.Cuirass is Color cu && !_noBody)   // 12/13: the rigged body models the cuirass and cape itself
        {
            var metal = new StandardMaterial3D { AlbedoColor = cu, Metallic = 0.8f, Roughness = 0.35f, RimEnabled = true, Rim = 0.25f, RimTint = 0.5f };
            Part(Chest, new CylinderMesh { TopRadius = 0.205f, BottomRadius = 0.165f, Height = ChestLen * 0.95f, RadialSegments = 20 }, metal, new Vector3(0, ChestLen * 0.48f, -0.004f), new Vector3(1f, 1f, 0.72f));
            Part(Spine, new CylinderMesh { TopRadius = 0.165f, BottomRadius = 0.158f, Height = SpineLen * 0.8f, RadialSegments = 20 }, metal, new Vector3(0, SpineLen * 0.55f, 0), new Vector3(1f, 1f, 0.72f));
            var sun = new StandardMaterial3D { AlbedoColor = new Color("#E8C060"), Metallic = 0.9f, Roughness = 0.3f, EmissionEnabled = true, Emission = new Color("#8A6A20"), EmissionEnergyMultiplier = 0.3f };
            Part(Chest, new CylinderMesh { TopRadius = 0.045f, BottomRadius = 0.045f, Height = 0.012f, RadialSegments = 16 }, sun, new Vector3(0, ChestLen * 0.55f, -0.148f)).Rotation = new Vector3(Mathf.Pi / 2, 0, 0);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.Tau / 8f;
                Part(Chest, new PrismMesh { Size = new Vector3(0.02f, 0.04f, 0.008f) }, sun, new Vector3(Mathf.Sin(a) * 0.065f, ChestLen * 0.55f + Mathf.Cos(a) * 0.065f, -0.146f)).Rotation = new Vector3(0, 0, -a);
            }
            foreach (var sh in new[] { ShoulderL, ShoulderR })
                Part(sh, new SphereMesh { Radius = 0.08f, Height = 0.085f, IsHemisphere = true, RadialSegments = 16, Rings = 5 }, metal, Vector3.Zero, new Vector3(1.15f, 1f, 1.15f));
        }
        if (look.Cape is Color ca && !_noBody)
        {
            var cape = Mat(ca, 0.9f);
            var c = Part(Chest, new BoxMesh { Size = new Vector3(0.42f, 1.05f, 0.02f) }, cape, new Vector3(0, ChestLen - 0.5f, 0.15f));
            c.Rotation = new Vector3(Mathf.DegToRad(6f), 0, 0);
            foreach (var sx in new[] { -1f, 1f })
                Part(Chest, new BoxMesh { Size = new Vector3(0.02f, 0.9f, 0.12f) }, cape, new Vector3(sx * 0.21f, ChestLen - 0.44f, 0.1f)).Rotation = new Vector3(Mathf.DegToRad(6f), 0, 0);
            Part(Chest, new CylinderMesh { TopRadius = 0.12f, BottomRadius = 0.2f, Height = 0.06f, RadialSegments = 18 }, cape, new Vector3(0, ChestLen - 0.01f, 0.02f), new Vector3(1.05f, 1f, 0.75f));   // the folded collar over the shoulders
        }
        if (look.Hood is Color ho)
        {
            var hood = Mat(ho, 0.95f);
            Part(Head, new SphereMesh { Radius = R * 1.18f, Height = R * 2.36f, RadialSegments = 20, Rings = 10 }, hood, new Vector3(0, R * 1.15f, R * 0.5f), new Vector3(1.02f, 1f, 1f));   // set back so the face shows
            Part(Head, new CylinderMesh { TopRadius = R * 0.9f, BottomRadius = R * 1.5f, Height = R * 1.1f, RadialSegments = 18 }, hood, new Vector3(0, R * -0.15f, R * 0.3f));   // falls onto the shoulders
            if (look.HoodEars)
                foreach (var sx in new[] { -1f, 1f })
                    Part(Head, new CapsuleMesh { Radius = 0.035f, Height = 0.26f, RadialSegments = 10, Rings = 3 }, hood, new Vector3(sx * R * 0.55f, R * 1.85f, R * 0.9f), new Vector3(1f, 1f, 0.55f)).Rotation = new Vector3(Mathf.DegToRad(70f), 0, sx * 0.15f);   // two soft folds where the long ears lie flat
        }
        if (look.Cap is Color cp)
        {
            var cap = Mat(cp, 0.9f);
            Part(Head, new CylinderMesh { TopRadius = R * 1.12f, BottomRadius = R * 1.02f, Height = R * 0.4f, RadialSegments = 20 }, cap, new Vector3(0, R * 1.82f, R * 0.05f), new Vector3(1f, 1f, 1.05f));
            Part(Head, new CylinderMesh { TopRadius = R * 0.75f, BottomRadius = R * 0.75f, Height = 0.01f, RadialSegments = 16 }, cap, new Vector3(0, R * 1.64f, -R * 0.75f), new Vector3(1f, 1f, 0.6f));   // the peak
        }
    }

    /// <summary>The named cast's looks (12/09, bible DRAFT unless marked canon). Null for anyone else.</summary>
    public static Look CastLook(string id)
    {
        var l = CastLookOf(id);
        if (l != null) l.Cast ??= CastKey(id);
        return l;
    }
    /// <summary>12/13: the short cast id for a speaker name ("Sergeant Holm" -> holm, "Dame Ysra Vale" -> vale). Null for
    /// anyone else and for the Flame's unnamed members.</summary>
    public static string CastKey(string id)
    {
        string x = (id ?? "").ToLowerInvariant();
        if (x.StartsWith("dame ysra") || x.StartsWith("ysra")) return "vale";
        if (x.StartsWith("sergeant holm") || x == "holm") return "holm";
        foreach (var k in new[] { "wade", "katrina", "saiya", "kaelin", "rhen", "lirael", "irena", "aldric", "mirela" })
            if (x.StartsWith(k)) return k;
        return null;
    }
    static Look CastLookOf(string id) => (id ?? "").ToLowerInvariant() switch
    {
        var x when x.StartsWith("katrina") => new Look { Shirt = new Color("#D8CDB4"), Coat = new Color("#3A4658"), Pants = new Color("#3A3034"), Skirt = new Color("#3A3034"), Hair = new Color("#3A2418"), HairStyle = "pinned", Eyes = new Color("#5A4A3A") },   // Guard clerk's coat, hair pinned with a pen
        var x when x.StartsWith("aldric") => new Look { Shirt = new Color("#6A2A2A"), Pants = new Color("#3A3030"), Cuirass = new Color("#B8B4AA"), Cape = new Color("#8A2424"), Hair = new Color("#5A4A3C"), HairStyle = "swept", Beard = "beard", Eyes = new Color("#4A5A6A") },   // canon style D: sun cuirass, red cape
        var x when x.StartsWith("rhen") => new Look { Shirt = new Color("#8A6A4A"), Coat = new Color("#5A4230"), Pants = new Color("#4A3A2A"), Skin = new Color("#B8805E"), Hair = new Color("#2A1C14"), HairStyle = "braid", Eyes = new Color("#5A6A4A") },   // rider in layered hides, braid with storm-glass beads, wind-burned
        var x when x.StartsWith("lirael") => new Look { Shirt = new Color("#4E5E3A"), Coat = new Color("#3E4A2E"), Pants = new Color("#3A3A2A"), Hair = new Color("#7A3A22"), HairStyle = "tied", Eyes = new Color("#5A7A4A") },   // moss-dyed leathers
        var x when x.StartsWith("irena") => new Look { Shirt = new Color("#7A6A58"), Pants = new Color("#5A4E40"), Skirt = new Color("#6A5A48"), Hood = new Color("#8A7A64"), HoodEars = true, Skin = new Color("#D8B898"), Hair = new Color("#C8C4BC"), HairStyle = "short", Eyes = new Color("#C8CCD0") },   // old Rabbit Folk elder, clouded eyes
        var x when x.StartsWith("mirela") => new Look { Shirt = new Color("#B8A888"), Coat = new Color("#2A3448"), Pants = new Color("#2A2A30"), Cap = new Color("#2A2A34"), Hair = new Color("#1A1A1C"), HairStyle = "tied", Eyes = new Color("#4A3426") },   // night lamplighter
        var x when x.StartsWith("cassius") => new Look { Shirt = new Color("#3A3A40"), Coat = new Color("#5E5E66"), Pants = new Color("#2E2E34"), Hair = new Color("#D8D8DE"), HairStyle = "tied", Eyes = new Color("#8A8A94") },   // 12/16: canon silver hair, the Cult's grey in a good coat
        var x when x.StartsWith("wade") => new Look { Shirt = new Color("#2A2A30"), Pants = new Color("#1E1E24"), Hair = new Color("#4A3020"), HairStyle = "spiky", Eyes = new Color("#4A6A8A") },   // canon: brown hair, blue eyes
        var x when x.StartsWith("dame ysra") || x.StartsWith("ysra") => FlameLook("vale", 2),   // 12/13 concept v1: cloak thrown back, face bare
        var x when x.StartsWith("veiled knight") => FlameLook("vale", 1),                         // a Flame member in the city: hood up
        var x when x.StartsWith("flame scout") => FlameLook("scout", 0, true),
        var x when x.StartsWith("flame bulwark") => FlameLook("bulwark", 0, true),
        var x when x.StartsWith("saiya") => new Look { Shirt = new Color("#3A3D4A"), Coat = new Color("#2A2C36"), Pants = new Color("#2E2F38"), Skirt = new Color("#3A3D4A"), Skin = new Color("#E0C0A4"), Hair = new Color("#ECE8E0"), HairStyle = "cropped", Eyes = new Color("#4A5D8A") },   // canon v1.1: charcoal hooded travel cloak, indigo lining, white hair
        var x when x.StartsWith("sergeant holm") || x == "holm" => new Look { Shirt = new Color("#5E6066"), Pants = new Color("#2A2A30"), Tabard = new Color("#2E4A6B"), Beard = "moustache", Hair = new Color("#8A8680"), Skin = new Color("#C08A66") },   // Oriid card 12/09: sergeant helm and tabard over mail; grey crop
        var x when x.StartsWith("kaelin") => new Look { Shirt = new Color("#6E7C6C"), Pants = new Color("#4A5248"), Skirt = new Color("#5E6C5C"), Hair = new Color("#C8B89A"), HairStyle = "long", Eyes = new Color("#8A9A8A"), Shards = true, Barefoot = true },
        _ => null,
    };
    /// <summary>A Veiled Flame member (12/13 lane C, concept v1): a near-black underlayer under the plates, auburn hair
    /// kept short for Dame Ysra Vale (DRAFT), the cloak as given.</summary>
    public static Look FlameLook(string suit, int cloak, bool helm = false) => new()
    {
        Shirt = new Color("#2B2E33"), Coat = new Color("#2B2E33"), Pants = new Color("#2B2E33"), Boots = new Color("#3A3530"),
        NeckCloth = new Color("#2B2E33"), Hair = new Color("#5A3326"), HairStyle = "short", Eyes = new Color("#4A5A5A"),
        Flame = suit, FlameCloak = cloak, FlameHelm = helm, HairCap = !helm,
    };
    public static float CastHeight(string id, float fallback) => (id ?? "").ToLowerInvariant() switch
    {
        var x when x.StartsWith("aldric") => 1.9f, var x when x.StartsWith("lirael") => 1.9f, var x when x.StartsWith("rhen") => 1.8f,
        var x when x.StartsWith("irena") => 1.3f, var x when x.StartsWith("kaelin") => 1.62f, var x when x.StartsWith("katrina") => 1.7f,
        var x when x.StartsWith("wade") => 1.86f, var x when x.StartsWith("saiya") => 1.7f, var x when x.StartsWith("sergeant holm") || x == "holm" => 1.82f,
        _ => fallback,
    };

    /// <summary>Sergeant Holm (Oriid card 12/09): kettle helm, city tabard with a crest, belt over mail sleeves.</summary>
    void SergeantKit(Material tabard, Material belt, Material hair)
    {
        var steel = new StandardMaterial3D { AlbedoColor = Steel, Metallic = 0.75f, Roughness = 0.38f, RimEnabled = true, Rim = 0.25f, RimTint = 0.5f };
        var crest = Mat(new Color("#D8C08A"), 0.6f);
        // kettle helm: dome, wide brim, a low comb
        Part(Head, new SphereMesh { Radius = HeadR * 1.12f, Height = HeadR * 1.12f, IsHemisphere = true, RadialSegments = 24, Rings = 8 }, steel, new Vector3(0, HeadR * 1.22f, 0.005f), new Vector3(0.96f, 1.05f, 1.02f));
        Part(Head, new CylinderMesh { TopRadius = HeadR * 1.62f, BottomRadius = HeadR * 1.7f, Height = 0.014f, RadialSegments = 28 }, steel, new Vector3(0, HeadR * 1.2f, 0.005f));
        Part(Head, new BoxMesh { Size = new Vector3(0.012f, 0.03f, HeadR * 2.0f) }, steel, new Vector3(0, HeadR * 2.32f, 0.005f));
        if (_noBody) return;   // 12/13: the rigged body models the tabard, crest, shoulder cops and belt (the sculpted head has its own hair)
        Part(Head, new BoxMesh { Size = new Vector3(0.2f, 0.05f, 0.05f) }, hair, new Vector3(0, HeadR * 0.95f, HeadR * 0.8f));   // hair under the rim at the back
        // tabard: front and back panels from the shoulders to mid-thigh, a crest on the chest
        foreach (var z in new[] { -1f, 1f })
        {
            Part(Chest, new BoxMesh { Size = new Vector3(0.3f, ChestLen + 0.02f, 0.016f) }, tabard, new Vector3(0, ChestLen * 0.5f, 0.115f * z));
            Part(Spine, new BoxMesh { Size = new Vector3(0.27f, SpineLen, 0.016f) }, tabard, new Vector3(0, SpineLen * 0.5f, 0.1f * z));
            var flap = Part(Hips, new BoxMesh { Size = new Vector3(0.22f, 0.36f, 0.016f) }, tabard, new Vector3(0, -0.12f, 0.15f * z));
            flap.Rotation = new Vector3(Mathf.DegToRad(6f * -z), 0, 0);
        }
        Part(Chest, new PrismMesh { Size = new Vector3(0.09f, 0.11f, 0.01f) }, crest, new Vector3(0, ChestLen * 0.56f, -0.125f));
        Part(Chest, new PrismMesh { Size = new Vector3(0.09f, 0.06f, 0.01f) }, crest, new Vector3(0, ChestLen * 0.56f - 0.075f, -0.125f)).Rotation = new Vector3(0, 0, Mathf.Pi);
        // shoulder cops and a sword belt
        foreach (var sh in new[] { ShoulderL, ShoulderR })
            Part(sh, new SphereMesh { Radius = 0.075f, Height = 0.08f, IsHemisphere = true, RadialSegments = 16, Rings = 5 }, steel, new Vector3(0, 0.0f, 0), new Vector3(1.1f, 1f, 1.1f));
        Part(Hips, new CylinderMesh { TopRadius = 0.165f, BottomRadius = 0.165f, Height = 0.045f, RadialSegments = 20 }, belt, new Vector3(0, 0.08f, 0), new Vector3(1f, 1f, 0.95f));
    }

    (Node3D sh, Node3D el, Node3D hand) Arm(int side, Material shirt, Material skin)
    {
        var sh = Joint3(Chest, side < 0 ? "ShoulderL" : "ShoulderR", new Vector3(ShoulderHalfW * side, ChestLen - 0.04f, 0));
        Shirt(BodyPart(sh, new CapsuleMesh { Radius = 0.055f, Height = UpperArmLen + 0.06f }, shirt, new Vector3(0, -UpperArmLen * 0.5f, 0)));
        var el = Joint3(sh, side < 0 ? "ElbowL" : "ElbowR", new Vector3(0, -UpperArmLen, 0));
        BodyPart(el, new CapsuleMesh { Radius = 0.045f, Height = ForearmLen + 0.05f }, skin, new Vector3(0, -ForearmLen * 0.5f, 0));
        var hand = Joint3(el, side < 0 ? "HandL" : "HandR", new Vector3(0, -ForearmLen, 0));
        BodyPart(hand, new SphereMesh { Radius = 0.05f, Height = 0.11f }, skin, new Vector3(0, -0.04f, 0), new Vector3(0.8f, 1f, 1f));
        return (sh, el, hand);
    }

    (Node3D thigh, Node3D knee) Leg(int side, Material pants, Material boots)
    {
        var th = Joint3(Hips, side < 0 ? "ThighL" : "ThighR", new Vector3(HipHalfW * side, -0.04f, 0));
        BodyPart(th, new CapsuleMesh { Radius = 0.075f, Height = ThighLen + 0.08f }, pants, new Vector3(0, -ThighLen * 0.5f, 0));
        var kn = Joint3(th, side < 0 ? "KneeL" : "KneeR", new Vector3(0, -ThighLen, 0));
        BodyPart(kn, new CapsuleMesh { Radius = 0.062f, Height = ShinLen + 0.06f }, pants, new Vector3(0, -ShinLen * 0.5f, 0));
        BodyPart(kn, new CylinderMesh { TopRadius = 0.07f, BottomRadius = 0.072f, Height = 0.16f }, boots, new Vector3(0, -ShinLen + 0.06f, 0));
        BodyPart(kn, new BoxMesh { Size = new Vector3(0.1f, 0.08f, 0.24f) }, boots, new Vector3(0, -ShinLen - 0.02f, -0.05f));   // foot, toes forward (-Z)
        return (th, kn);
    }

    Node3D Joint3(Node3D parent, string name, Vector3 at)
    {
        var n = new Node3D { Name = name, Position = at };
        parent.AddChild(n);
        // v10 perf: mirror the joint in managed memory (see RigSpace); a joint under an unmirrored node is left out
        int pi = parent == this ? -1 : _jIndex.TryGetValue(parent, out var k) ? k : -2;
        if (pi != -2)
        {
            _jIndex[n] = _jn.Count; _jn.Add(n); _jp.Add(pi);
            _jPos.Add(at); _jScale.Add(Vector3.One); _jLocal.Add(new Transform3D(Basis.Identity, at)); _jRig.Add(Transform3D.Identity);
        }
        return n;
    }

    // ---------------------------------------------------------------- managed joint mirror (v10 perf)
    // BodyMerge places a merged townsperson's pieces from these instead of asking the engine for each piece's
    // GlobalTransform (about 1 µs each, ~18 a body a frame). It checks them against the real nodes and falls back.
    readonly Dictionary<Node3D, int> _jIndex = new();
    readonly List<Node3D> _jn = new();
    readonly List<int> _jp = new();
    readonly List<Vector3> _jPos = new(), _jScale = new();
    readonly List<Transform3D> _jLocal = new(), _jRig = new();

    /// <summary>Which mirrored joint a node is (-1: not one).</summary>
    public int JointIndex(Node3D n) => n != null && _jIndex.TryGetValue(n, out var i) ? i : -1;
    /// <summary>A mirrored joint's transform in the rig's own space, as of the last Apply.</summary>
    public Transform3D RigSpace(int joint) => joint < 0 || joint >= _jRig.Count ? Transform3D.Identity : _jRig[joint];
    /// <summary>Counts every pose change of the mirror.</summary>
    public int MirrorVersion { get; private set; }

    /// <summary>Read the joints back from the engine (something else moved or scaled one, e.g. a child's head).</summary>
    public void ResyncMirror()
    {
        for (int i = 0; i < _jn.Count; i++)
        {
            var j = _jn[i];
            if (!IsInstanceValid(j)) continue;
            _jPos[i] = j.Position; _jScale[i] = j.Scale; _jLocal[i] = j.Transform;
        }
        ChainMirror();
    }

    void MirrorJoint(Node3D j, Vector3 rot)
    {
        if (j == null || !_jIndex.TryGetValue(j, out var i)) return;
        _jLocal[i] = new Transform3D(Basis.FromEuler(rot) * Basis.FromScale(_jScale[i]), _jPos[i]);
    }

    void ChainMirror()
    {
        for (int i = 0; i < _jn.Count; i++) _jRig[i] = _jp[i] < 0 ? _jLocal[i] : _jRig[_jp[i]] * _jLocal[i];
        MirrorVersion++;
    }

    static MeshInstance3D Part(Node3D parent, Mesh mesh, Material mat, Vector3 at, Vector3? scale = null)
    {
        var m = new MeshInstance3D { Mesh = mesh, MaterialOverride = mat, Position = at, Scale = scale ?? Vector3.One };
        parent.AddChild(m);
        return m;
    }

    void Shirt(MeshInstance3D m) { if (m != null) _shirt.Add(m); }

    /// <summary>12/13: the rigged body that replaced the primitive pieces (null with --old-body and for NPCs).</summary>
    public SkinnedBody Skinned { get; private set; }
    bool _noBody;

    /// <summary>A primitive body piece: none when the rigged body draws the body instead.</summary>
    MeshInstance3D BodyPart(Node3D parent, Mesh mesh, Material mat, Vector3 at, Vector3? scale = null) => _noBody ? null : Part(parent, mesh, mat, at, scale);

    /// <summary>Whether the left (or right) hand holds something (the rigged body's fingers close on it).</summary>
    public bool GripsWith(bool left) => _p?.Inventory is { } inv && inv.Equipped(left ? Remiris.Inventory.EquipSlot.LeftHand : Remiris.Inventory.EquipSlot.RightHand) != null;

    /// <summary>v9 draw-call pass 2: the rig's 35 pieces draw as one skinned mesh per material (BodyMerge).</summary>
    public override void _Ready() => Remiris.World.BodyMerge.Track(this);

    public override void _Process(double delta)
    {
        float d = Mathf.Min((float)delta, 0.05f);
        if (PreviewClip != null && Clips.TryGetValue(PreviewClip, out var pc))
        {   // pose sheets: hold one sampled pose
            Array.Clear(_target, 0, _target.Length);
            Sample(pc, PreviewU, _s0);
            for (int i = 0; i < Joint.Count; i++) if (!float.IsNaN(_s0[i])) _target[i] = _s0[i];
            if (pc.RootY != null) _rootPosT = new Vector3(0f, RootYAt(pc, PreviewU), 0f);   // emote clips: sitting, the cheer hop
            if (pc.RootRot != null) _rootRotT = RootRotAt(pc, PreviewU);   // story / idle clips that lie down (art 12/04)
            Apply(1f);
            return;
        }
        if (_p == null)
        {
            if (d <= 0f) return;
            long t0 = _crowd ? System.Diagnostics.Stopwatch.GetTimestamp() : 0;
            _t += d;
            NpcAnimate(d);
            _overlaid = PoseOverlay != null && PoseOverlay(this, d);   // v9 AI (12/04): companions' camp and town idles (CompanionLife.IdleClip)
            Apply(1f - Mathf.Exp(-Constants.HumanPoseBlend * d));
            if (_crowd) CrowdTicks += System.Diagnostics.Stopwatch.GetTimestamp() - t0;
            return;
        }
        if (!IsInstanceValid(_p)) return;
        _t += d; _dt = d;
        SyncShirt();
        if (StoneFrame(d)) return;   // clip set 2: the flash pose, then the stone holds still
        Animate(d);
        if (PoseOverlay != null && PoseOverlay(this, d)) _overlaid = true; else _overlaid = false;   // v9 co-op emotes
        float k = 1f - Mathf.Exp(-Constants.HumanPoseBlend * d);
        Apply(k);
    }

    void SyncShirt()
    {
        if (_body == null || !IsInstanceValid(_body)) return;
        var m = _body.GetActiveMaterial(0);
        if (m == null || m == _shirtFrom) return;
        _shirtFrom = m;
        var wear = m == _bodyMat0 ? (_noBody && PlayerFlameNow != null ? null : _linen) : m;   // a Flame suit keeps its underlayer; the plain pill colour means "no tint": the shirt is linen
        foreach (var s in _shirt) s.MaterialOverride = wear;
        Skinned?.SetShirt(wear);
    }

    void Set(int j, float v) => _target[j] = v;

    // ---- v9 co-op emotes: an outside pose layer. Runs after the rig's own pose each frame; returns true
    // while it owns the pose. It writes joint targets (HumanRig.Joint), the root offset and the pose name.
    public System.Func<HumanRig, float, bool> PoseOverlay;
    bool _overlaid;
    public bool Overlaid => _overlaid;
    public float Target(int joint) => _target[joint];
    /// <summary>The joint's drawn angle this frame (after easing), for the body feel meter.</summary>
    public float Actual(int joint) => _a[joint];
    public void SetTarget(int joint, float v) => _target[joint] = v;
    public void SetRoot(Vector3 pos, Vector3 rot) { _rootPosT = pos; _rootRotT = rot; }
    public void SetPoseName(string name) => Pose = name;

    // ---- clip set 1 (12/13): jump rise / fall / land over the procedural air poses
    float _airT, _landT = -1f;
    public const float LandClipLen = 0.4f;
    /// <summary>For tests: seconds into the landing clip (-1: not landing).</summary>
    public float LandT => _landT;

    void JumpClips(float d, MoveState state)
    {
        bool air = state == MoveState.Airborne;
        if (air) { _airT += d; _landT = -1f; _fallV = Mathf.Max(_fallV, -(_p?.Velocity.Y ?? 0f)); }
        else { if (_airT > 0.25f && state == MoveState.Grounded) StartLanding(_fallV); _airT = 0f; _fallV = 0f; }
        if (!UseClips) return;
        if (air)
        {
            if (Pose == "jump") Blend("HR_loco_jump_rise", _airT);
            else if (Pose == "fall") Blend("HR_loco_jump_fall", _airT);
            return;
        }
        if (_landT < 0f) return;
        if (state != MoveState.Grounded || _landT >= _landLen) { _landT = -1f; return; }
        float k = _landT / _landLen, w = 1f - k * k;   // full weight on impact, eased back into the gait
        bool hard = _landClip != "HR_loco_land";
        // body feel 12/16: landing at a run the legs keep running (the squat slid along the ground); the upper body takes the landing
        Blend(_landClip, _landT, hard ? w : w * 0.6f, w * (1f - Constants.GaitLandRunLegs * _runN));
        _landT += d;
    }

    void Animate(float d)
    {
        Array.Clear(_target, 0, _target.Length);
        _rootRotT = Vector3.Zero; _rootPosT = Vector3.Zero;
        Clip = "";
        var mv = _p.Movement;
        var vel = _p.Velocity;
        var local = _visual.GlobalBasis.Orthonormalized().Inverse() * new Vector3(vel.X, 0f, vel.Z);   // v9 feel: gait reads against the model's own facing
        float hs = local.Length();
        float fwd = -local.Z, side = local.X;
        // combat feel pass 2: under lock the legs turn toward the travel direction and run their own forward cycle
        float legYaw = LockStrafeYaw(fwd, side, hs, mv?.State ?? MoveState.Grounded, mv?.IsCrouching == true || mv?.IsProne == true);
        if (legYaw != 0f)
        {   // read the gait along the legs' heading (rotate the travel by -legYaw)
            float cs = Mathf.Cos(legYaw), sn = Mathf.Sin(legYaw);
            float f2 = fwd * cs - side * sn, s2 = side * cs + fwd * sn;
            fwd = f2; side = s2;
        }
        float walk = Constants.WalkSpeed * (_p.ChildMode ? 0.7f : 1f);
        float runN = Mathf.Clamp(hs / walk, 0f, 1f);
        float sprintN = Mathf.Clamp((hs - walk) / Mathf.Max(0.1f, Constants.SprintSpeed - walk), 0f, 1f);
        var state = mv?.State ?? MoveState.Grounded;
        bool crouch = mv?.IsCrouching == true, prone = mv?.IsProne == true;

        // squash compensation: crouch / prone shrink Visual's Y. The rig poses instead of squashing.
        float sq = _visual.Scale.X > 0.0001f ? _visual.Scale.Y / _visual.Scale.X : 1f;
        Scale = new Vector3(1f, prone ? 1f : 1f / Mathf.Max(0.2f, sq), 1f);
        Head.Scale = Vector3.One * (_p.ChildMode ? Constants.HumanChildHeadScale : Skinned?.Shape.Head ?? 1f);   // 12/29: the build's own head size (it was reset to 1)

        // gait phase: advances with ground distance; backwards walking plays the cycle in reverse
        // body feel 12/16: standing-up gaits take their stride from a step rate (GaitShape); crouch, crawl and walls keep the old one
        bool upright = state == MoveState.Grounded && !crouch && !prone;
        float stride = upright ? GaitShape(hs, fwd, side, walk, sprintN, _p.ChildMode)
            : Mathf.Lerp(Constants.HumanStrideWalk, Constants.HumanStrideSprint, sprintN) * (_p.ChildMode ? 0.7f : 1f);
        if (!upright) _duty = 0.5f;
        float dir = Mathf.Abs(fwd) >= Mathf.Abs(side) * 0.7f && fwd < -0.1f ? -1f : 1f;
        if (state is MoveState.Grounded or MoveState.WallRun or MoveState.WallStick)
            GaitPhase = Mathf.PosMod(GaitPhase + dir * hs * d / stride * Mathf.Pi, Mathf.Tau);
        LegClocks();
        float s = Mathf.Sin(GaitPhase), c = Mathf.Cos(GaitPhase);

        if (mv?.IsDodging == true) _dodgeT += d; else _dodgeT = 0f;

        if (prone)
        {
            Pose = "prone";
            float crawl = Mathf.Clamp(hs / 1f, 0f, 1f);
            _rootRotT = new Vector3(-Mathf.Pi * 0.5f, 0f, 0f);
            _rootPosT = new Vector3(0f, 0.12f, 0.85f);
            Set(Joint.HeadX, -1.1f);
            Set(Joint.ShLX, 2.6f + s * 0.4f * crawl); Set(Joint.ShRX, 2.6f - s * 0.4f * crawl);
            Set(Joint.ElL, 0.9f); Set(Joint.ElR, 0.9f);
            Set(Joint.ThLX, 0.15f - s * 0.3f * crawl); Set(Joint.ThRX, 0.15f + s * 0.3f * crawl);
            Set(Joint.KnL, -0.3f); Set(Joint.KnR, -0.3f);
            Set(Joint.ThLZ, -0.15f); Set(Joint.ThRZ, 0.15f);
            CrawlClip(hs);   // clip set 2: elbow-and-knee crawl over the held pose
        }
        else if (state is MoveState.Mantle or MoveState.WallCatch || mv?.IsClimbing == true)
        {
            Pose = state == MoveState.Mantle ? "mantle" : "climb";
            float cl = Mathf.Sin(_t * 7f);
            Set(Joint.ShLX, 2.7f + cl * 0.2f); Set(Joint.ShRX, 2.7f - cl * 0.2f);
            Set(Joint.ElL, 0.5f); Set(Joint.ElR, 0.5f);
            Set(Joint.ThLX, 0.6f + cl * 0.5f); Set(Joint.ThRX, 0.6f - cl * 0.5f);
            Set(Joint.KnL, -1.2f); Set(Joint.KnR, -1.2f);
            Set(Joint.SpineX, -0.15f); Set(Joint.HeadX, 0.3f);
            ClimbClips(d, state);   // clip set 2: opposite hand and foot; the mantle vault
        }
        else if (state == MoveState.Airborne)
        {
            float vy = vel.Y;
            Pose = vy > 0.5f ? "jump" : "fall";
            if (vy > 0.5f)
            {
                Set(Joint.ThLX, 0.9f); Set(Joint.KnL, -1.4f);
                Set(Joint.ThRX, -0.2f); Set(Joint.KnR, -0.5f);
                Set(Joint.ShLX, -0.5f); Set(Joint.ShRX, 1.1f); Set(Joint.ElL, 0.4f); Set(Joint.ElR, 0.6f);
                Set(Joint.ShLZ, -0.25f); Set(Joint.ShRZ, 0.25f);
            }
            else
            {
                float flail = Mathf.Sin(_t * 9f) * 0.12f;
                Set(Joint.ThLX, 0.35f + flail); Set(Joint.ThRX, 0.05f - flail);
                Set(Joint.KnL, -0.7f); Set(Joint.KnR, -0.35f);
                Set(Joint.ShLZ, -0.9f); Set(Joint.ShRZ, 0.9f);
                Set(Joint.ShLX, 0.3f); Set(Joint.ShRX, 0.3f); Set(Joint.ElL, 0.3f); Set(Joint.ElR, 0.3f);
            }
            Set(Joint.SpineX, -0.1f * runN);
        }
        else
        {
            // grounded (and wall-run / wall-stick: run cycle, leaning into the move)
            float amp = Mathf.Lerp(Constants.HumanSwingWalk, Constants.HumanSwingSprint, sprintN) * runN;
            if (crouch) amp *= 0.55f;
            Pose = hs < 0.15f ? (crouch ? "crouch" : "idle") : crouch ? "crouch-walk" : sprintN > 0.5f ? "sprint" : runN > 0.95f ? "run" : "walk";
            if (state == MoveState.WallRun) Pose = "wallrun";
            Set(Joint.ThLX, s * amp); Set(Joint.ThRX, -s * amp);
            Set(Joint.KnL, -(0.08f + Mathf.Max(0f, c) * amp * 1.5f)); Set(Joint.KnR, -(0.08f + Mathf.Max(0f, -c) * amp * 1.5f));
            Set(Joint.ShLX, -s * amp * 0.85f); Set(Joint.ShRX, s * amp * 0.85f);
            float elbow = 0.25f + 0.25f * runN + 1.0f * sprintN;
            Set(Joint.ElL, elbow); Set(Joint.ElR, elbow);
            Set(Joint.ShLZ, -0.08f); Set(Joint.ShRZ, 0.08f);
            Set(Joint.HipDrop, -Mathf.Abs(c) * 0.035f * runN);
            Set(Joint.SpineX, -(Constants.HumanLeanRun * runN + Constants.HumanLeanSprint * sprintN));
            Set(Joint.SpineY, -s * 0.12f * runN);
            Set(Joint.HeadX, (Constants.HumanLeanRun * runN + Constants.HumanLeanSprint * sprintN) * 0.7f);
            // strafe: lean into the side step a touch
            if (hs > 0.2f) Set(Joint.SpineZ, -Mathf.Clamp(side / walk, -1f, 1f) * 0.08f);
            if (hs < 0.15f && !crouch)
            {   // idle: breathe, weight on one leg
                float br = Mathf.Sin(_t * 2.1f);
                Set(Joint.ChestX, br * 0.025f);
                Set(Joint.ShLX, 0.04f + br * 0.02f); Set(Joint.ShRX, 0.04f - br * 0.02f);
                Set(Joint.ShLZ, -0.1f); Set(Joint.ShRZ, 0.1f);
                Set(Joint.ElL, 0.18f); Set(Joint.ElR, 0.18f);
                Set(Joint.HeadY, Mathf.Sin(_t * 0.37f) * 0.12f);
            }
            if (crouch)
            {   // knees bent, hips down, chest over the knees
                Set(Joint.ThLX, _target[Joint.ThLX] + 1.05f); Set(Joint.ThRX, _target[Joint.ThRX] + 1.05f);
                Set(Joint.KnL, _target[Joint.KnL] - 1.75f); Set(Joint.KnR, _target[Joint.KnR] - 1.75f);
                Set(Joint.HipDrop, _target[Joint.HipDrop] - Constants.HumanCrouchDrop);
                Set(Joint.SpineX, -0.45f); Set(Joint.HeadX, 0.35f);
                Set(Joint.ShLX, _target[Joint.ShLX] + 0.35f); Set(Joint.ShRX, _target[Joint.ShRX] + 0.35f);
                Set(Joint.ElL, 0.7f); Set(Joint.ElR, 0.7f);
                if (state == MoveState.Grounded) CrouchClips(hs);   // clip set 2: low balanced sneak
            }
            if (state == MoveState.WallRun) WallRunPose(mv, s, c, hs, walk);
            if (mv?.IsRunningUp == true || mv?.IsStickRunningUp == true) { Pose = "runup"; Set(Joint.SpineX, 0.25f); Set(Joint.ShLX, 1.6f + s * 0.4f); Set(Joint.ShRX, 1.6f - s * 0.4f); }
            // art thread clips (HumanRigClips.cs): smoother idle, walk, run, strafe, turn and the combat stance
            else if (state == MoveState.Grounded && !crouch) LocoClips(d, hs, fwd, side, walk, sprintN);
            if (state == MoveState.Grounded && !crouch) LocoFeel(d, hs, runN, sprintN, s);   // combat feel pass 2: momentum, bank, sprint twist
        }
        _runN = runN;
        JumpClips(d, state);

        if (_dodgeT > 0f)
        {   // dodge: tuck low and lean into the roll
            Pose = "dodge";
            if (!DodgeClip(fwd, side))
            {
                Set(Joint.SpineX, -0.9f); Set(Joint.HeadX, 0.5f);
                Set(Joint.ThLX, 1.3f); Set(Joint.ThRX, 1.1f); Set(Joint.KnL, -2.0f); Set(Joint.KnR, -1.9f);
                Set(Joint.HipDrop, -0.35f);
                Set(Joint.ShLX, 1.2f); Set(Joint.ShRX, 1.2f); Set(Joint.ElL, 1.6f); Set(Joint.ElR, 1.6f);
            }
        }

        UpperBody();
        ForcedClip(d);
        LockLook();
        ApplyStrafeYaw(legYaw);

        // stagger / stun / grabbed: slump and sway
        if (_p.StaggerT > 0f || _p.StunT > 0f || _p.Grabbed)
        {
            Pose = _p.Grabbed ? "grabbed" : "stagger";
            if (_p.Grabbed || !UseClips || !Blend("HR_hit_stagger", _t))
            {
                Set(Joint.SpineX, _target[Joint.SpineX] + 0.25f);
                Set(Joint.HeadX, -0.3f);
                Set(Joint.SpineZ, Mathf.Sin(_t * 5f) * 0.12f);
                Set(Joint.ShLZ, -0.5f); Set(Joint.ShRZ, 0.5f);
            }
        }
        else HitReact(d);   // clip set 2: a light hit's flinch

        // copy BodyCondition's posture / limp offsets off the hidden capsule
        if (_body != null && IsInstanceValid(_body) && !prone)
        {
            var dr = _body.Rotation - _bodyHomeRot;
            _rootRotT += new Vector3(dr.X * 0.5f, 0f, dr.Z);
            var dp = _body.Position - _bodyHomePos;
            _rootPosT += new Vector3(dp.X, 0f, 0f);
            Set(Joint.SpineX, _target[Joint.SpineX] + dr.X * 0.8f);
        }
    }

    /// <summary>Combat overhaul (Oriid 12/10: "a convincing wall-run animation, study 3D platformer wall runs"): the body
    /// leans away from the wall with the feet planted on it (the old pose read sideways speed, which is ~0 along a wall, so
    /// it ran upright), high quick knees, the wall-side hand brushing the wall and the outer arm thrown out for balance, the
    /// head looking down the run. The tilt eases in from the wall's real normal.</summary>
    void WallRunPose(Remiris.Movement.ParkourMovement mv, float s, float c, float hs, float walk)
    {
        var n = mv?.WallNormal ?? Vector3.Zero;
        var nl = _visual.GlobalBasis.Orthonormalized().Inverse() * n;
        float sideSign = Mathf.Abs(nl.X) > 0.2f ? Mathf.Sign(nl.X) : 1f;   // +1: the wall is on the left (its normal points right)
        float lean = Constants.WallRunLean;
        _rootRotT = new Vector3(-0.12f, 0f, -sideSign * lean);
        _rootPosT = new Vector3(-sideSign * 0.1f, 0.04f, 0f);
        float amp = Constants.HumanSwingSprint * 1.1f;
        Set(Joint.ThLX, s * amp + 0.25f); Set(Joint.ThRX, -s * amp + 0.25f);   // high knees
        Set(Joint.KnL, -(0.35f + Mathf.Max(0f, c) * amp * 1.9f)); Set(Joint.KnR, -(0.35f + Mathf.Max(0f, -c) * amp * 1.9f));
        bool wallLeft = sideSign > 0f;
        // wall-side arm: low and forward, fingers near the wall; outer arm: thrown wide for balance, pumping with the stride
        Set(wallLeft ? Joint.ShLX : Joint.ShRX, 0.55f + s * 0.15f);
        Set(wallLeft ? Joint.ShLZ : Joint.ShRZ, wallLeft ? -0.35f : 0.35f);
        Set(wallLeft ? Joint.ElL : Joint.ElR, 0.5f);
        Set(wallLeft ? Joint.ShRX : Joint.ShLX, (wallLeft ? s : -s) * 0.5f + 0.2f);
        Set(wallLeft ? Joint.ShRZ : Joint.ShLZ, wallLeft ? 1.15f : -1.15f);
        Set(wallLeft ? Joint.ElR : Joint.ElL, 0.35f);
        Set(Joint.SpineX, -0.28f);
        Set(Joint.SpineY, sideSign * 0.18f);    // chest turned a touch off the wall, into the run
        Set(Joint.HeadY, -sideSign * 0.15f);    // eyes down the run
        Set(Joint.HeadX, 0.15f);
        Set(Joint.HipDrop, -0.05f);
        WallRunFeel(s, c, sideSign);
        Pose = "wallrun";
    }

    /// <summary>Combat overhaul: while locked on, the chest and head turn toward the target (most when running past it), so
    /// the attention stays on the foe whichever way the legs go.</summary>
    void LockLook()
    {
        if (_p.Lock == null || !_p.Lock.Locked || _p.Lock.Target == null || !IsInstanceValid(_p.Lock.Target)) return;
        var to = _p.Lock.Target.GlobalPosition - _p.GlobalPosition;
        if (to.X * to.X + to.Z * to.Z < 0.04f) return;
        float want = Mathf.Atan2(-to.X, -to.Z);
        float diff = Mathf.Clamp(Mathf.Wrap(want - _p.FacingYaw, -Mathf.Pi, Mathf.Pi), -Constants.LockHeadTurn, Constants.LockHeadTurn);
        if (Mathf.Abs(diff) < 0.05f) return;
        Set(Joint.SpineY, _target[Joint.SpineY] + diff * 0.35f);
        Set(Joint.HeadY, _target[Joint.HeadY] + diff * 0.65f + diff * 0.35f * 1.1f);   // the head joint subtracts SpineY x1.1
    }

    /// <summary>A body on a seat: hips down to it, thighs forward, feet flat. Whoever talks moves a hand; whoever eats bends to the bowl.</summary>
    void Seated()
    {
        Pose = "sit"; float t = _t + GetInstanceId() % 11; var up = GlobalBasis.Scale.Y; if (up < 0.01f) up = 1f;
        Set(Joint.HipDrop, (Constants.SeatHigh + 0.1f) / up - _hipY); Set(Joint.ThLX, 1.42f); Set(Joint.ThRX, 1.34f); Set(Joint.KnL, -1.42f); Set(Joint.KnR, -1.3f); Set(Joint.ThLZ, -0.1f); Set(Joint.ThRZ, 0.1f);
        float br = Mathf.Sin(t * 1.9f) * 0.02f; Set(Joint.SpineX, -0.1f); Set(Joint.ChestX, -0.04f + br); Set(Joint.HeadX, 0.08f); Set(Joint.HeadY, Mathf.Sin(t * 0.37f) * 0.22f);
        Set(Joint.ShLX, 0.52f); Set(Joint.ShRX, 0.55f); Set(Joint.ElL, 0.72f); Set(Joint.ElR, 0.68f); Set(Joint.ShLZ, 0.02f); Set(Joint.ShRZ, -0.02f);
        if (NpcSit == 2)
        {
            float g = Mathf.Sin(t * 2.3f), h = Mathf.Sin(t * 1.1f); Set(Joint.ShRX, 0.72f + g * 0.14f); Set(Joint.ElR, 1.35f + h * 0.3f); Set(Joint.ShRZ, 0.12f + h * 0.12f); Set(Joint.HeadX, 0.06f + g * 0.07f); Set(Joint.SpineX, -0.16f + h * 0.03f);
        }
        else if (NpcSit == 3)
        {   // the spoon up and down, with a rest between
            float c = Mathf.PosMod(t, 5.2f), lift = c < 1.8f ? Mathf.Sin(c / 1.8f * Mathf.Pi) : 0f; Set(Joint.SpineX, -0.24f); Set(Joint.ShLX, 0.62f); Set(Joint.ElL, 1.15f); Set(Joint.ShLZ, -0.15f);
            Set(Joint.ShRX, 0.66f + lift * 0.45f); Set(Joint.ElR, 1.1f + lift * 1.05f); Set(Joint.ShRZ, -0.12f - lift * 0.18f); Set(Joint.HeadX, 0.02f - lift * 0.12f);
        }
    }

    void NpcAnimate(float d)
    {
        Array.Clear(_target, 0, _target.Length);
        _rootRotT = Vector3.Zero; _rootPosT = Vector3.Zero;
        var at = GlobalPosition;
        var moved = _hasLast ? new Vector3(at.X - _lastPos.X, 0f, at.Z - _lastPos.Z) : Vector3.Zero;
        _lastPos = at; _hasLast = true;
        float k = Scale.X > 0.01f ? Scale.X : 1f;
        float raw = moved.Length() / d / k;   // rig metres per second
        if (raw > 20f) raw = 0f;              // a teleport, not a step
        if (NpcGaitSpeed >= 0f) raw = NpcGaitSpeed;   // 12/13 crowd: the body moves in life steps; the gait keeps a steady pace
        _npcSpeed = Mathf.Lerp(_npcSpeed, raw, 1f - Mathf.Exp(-10f * d));
        float hs = _npcSpeed;
        if (NpcFallen)
        {
            Pose = "fallen";
            Set(Joint.ShLZ, -1.1f); Set(Joint.ShRZ, 0.9f); Set(Joint.ElL, 0.3f); Set(Joint.ElR, 0.5f);
            Set(Joint.ThLZ, -0.12f); Set(Joint.ThRZ, 0.2f); Set(Joint.KnR, -0.4f); Set(Joint.HeadY, 0.5f);
            return;
        }
        if (NpcDowned)
        {
            Pose = hs > 0.05f ? "crawl" : "downed";
            float cr = hs > 0.05f ? Mathf.Sin(_t * 5f) : 0f;
            Set(Joint.ShLX, 2.4f + cr * 0.4f); Set(Joint.ShRX, 2.0f - cr * 0.4f); Set(Joint.ElL, 1.0f); Set(Joint.ElR, 1.2f);
            Set(Joint.ThLX, 0.25f - cr * 0.3f); Set(Joint.ThRX, 0.5f + cr * 0.3f); Set(Joint.KnL, -0.6f); Set(Joint.KnR, -1.0f);
            Set(Joint.HeadX, -0.6f);
            return;
        }
        float runN = Mathf.Clamp(hs / NpcWalkRef, 0f, 2.2f);
        float walkN = Mathf.Min(runN, 1f), sprintN = Mathf.Clamp(runN - 1f, 0f, 1f);
        float stride = Mathf.Lerp(Constants.HumanStrideWalk * 0.8f, Constants.HumanStrideSprint, sprintN) * NpcStride;
        GaitPhase = Mathf.PosMod(GaitPhase + hs * d / stride * Mathf.Pi, Mathf.Tau);
        float s = Mathf.Sin(GaitPhase), c = Mathf.Cos(GaitPhase);
        float amp = Mathf.Lerp(Constants.HumanSwingWalk * 0.8f, Constants.HumanSwingSprint, sprintN) * walkN;
        Pose = hs < 0.1f ? "idle" : sprintN > 0.3f ? "run" : "walk";
        Set(Joint.ThLX, s * amp); Set(Joint.ThRX, -s * amp);
        Set(Joint.KnL, -(0.06f + Mathf.Max(0f, c) * amp * 1.5f)); Set(Joint.KnR, -(0.06f + Mathf.Max(0f, -c) * amp * 1.5f));
        Set(Joint.ShLX, -s * amp * 0.8f * NpcArmAmp); Set(Joint.ShRX, s * amp * 0.8f * NpcArmAmp);
        Set(Joint.ElL, 0.2f + 0.9f * sprintN); Set(Joint.ElR, 0.2f + 0.9f * sprintN);
        Set(Joint.ShLZ, -0.08f); Set(Joint.ShRZ, 0.08f);
        Set(Joint.HipDrop, -Mathf.Abs(c) * 0.03f * walkN);
        Set(Joint.SpineX, -(Constants.HumanLeanRun * walkN + Constants.HumanLeanSprint * sprintN));
        Set(Joint.SpineY, -s * 0.1f * walkN);
        if (hs < 0.1f)
        {
            float br = Mathf.Sin(_t * 2.1f + GetInstanceId() % 7);
            Set(Joint.ChestX, br * 0.02f);
            Set(Joint.ShLZ, -0.1f); Set(Joint.ShRZ, 0.1f); Set(Joint.ElL, 0.15f); Set(Joint.ElR, 0.15f);
            Set(Joint.HeadY, Mathf.Sin(_t * 0.3f + GetInstanceId() % 5) * 0.25f);
            if (NpcIdleClip != null && Clips.TryGetValue(NpcIdleClip, out var ic) && ic.Length > 0.01f)
            {   // 12/13 crowd: an idle of their own, looping
                Sample(ic, Mathf.PosMod(_t * NpcIdleRate + NpcIdlePhase, ic.Length), _s0);
                for (int i = 0; i < Joint.Count; i++) if (!float.IsNaN(_s0[i])) _target[i] = _s0[i];
                if (ic.RootY != null) _rootPosT = new Vector3(0f, RootYAt(ic, Mathf.PosMod(_t * NpcIdleRate + NpcIdlePhase, ic.Length)), 0f);
            }
        }
        if (NpcSit > 0 && hs < 0.3f) { Seated(); return; }
        if (NpcSway != 0f && walkN > 0f)
        {
            _rootRotT.Z += s * NpcSway * walkN;
            Set(Joint.SpineZ, _target[Joint.SpineZ] - s * NpcSway * 0.8f * walkN);
            Set(Joint.ShLZ, _target[Joint.ShLZ] - NpcSway * walkN); Set(Joint.ShRZ, _target[Joint.ShRZ] + NpcSway * walkN);
        }
        if (NpcHunch != 0f) { Set(Joint.SpineX, _target[Joint.SpineX] - NpcHunch); Set(Joint.HeadX, _target[Joint.HeadX] + NpcHunch * 0.6f); }
        switch (NpcCarry)
        {
            case 1: Set(Joint.ShLX, -0.45f); Set(Joint.ShRX, -0.45f); Set(Joint.ElL, 1.1f); Set(Joint.ElR, 1.1f); Set(Joint.ShLZ, -0.15f); Set(Joint.ShRZ, 0.15f); break;   // hands behind the back
            case 2: Set(Joint.ShRX, 0.9f); Set(Joint.ElR, 2.1f); Set(Joint.ShRZ, 0.55f); break;   // hand up steadying it                                                                        // a load on the right shoulder
            case 3: Set(Joint.ShLX, 0.55f); Set(Joint.ShRX, 0.55f); Set(Joint.ElL, 1.9f); Set(Joint.ElR, 1.9f); Set(Joint.ShLZ, 0.2f); Set(Joint.ShRZ, -0.2f); break;   // arms folded
            case 4: Set(Joint.ShRX, 0.35f); Set(Joint.ElR, 0.75f); break;                                                                                             // staff or spear upright
            case 5: Set(Joint.ShLX, 0.25f); Set(Joint.ElL, 1.45f); break;                                                                                             // basket or book on the left arm
        }
        if (NpcPanic && hs > 0.1f)
        {
            Pose = "flee";
            Set(Joint.ShLX, 2.3f + s * 0.3f); Set(Joint.ShRX, 2.3f - s * 0.3f);
            Set(Joint.ElL, 1.6f); Set(Joint.ElR, 1.6f);
            Set(Joint.ShLZ, 0.3f); Set(Joint.ShRZ, -0.3f);
            Set(Joint.HeadX, 0.3f);
        }
        if (NpcSwing > 0f)
        {
            Pose = "swing";
            float f = Mathf.Clamp(NpcSwing, 0f, 1f);
            float raise = f < 0.45f ? Mathf.Lerp(0.4f, 2.6f, Ease(f / 0.45f)) : Mathf.Lerp(2.6f, -0.1f, Ease((f - 0.45f) / 0.55f));
            Set(Joint.ShRX, raise); Set(Joint.ShRZ, 0.3f); Set(Joint.ElR, f < 0.45f ? 0.9f : 0.15f);
            Set(Joint.SpineY, f < 0.45f ? 0.4f : -0.4f);
            Set(Joint.ShLX, 0.6f); Set(Joint.ElL, 1.1f);
        }
        else if (Guarding)
        {
            Pose = "guard";
            Set(Joint.ShRX, 1.1f); Set(Joint.ElR, 0.9f); Set(Joint.ShLX, 0.9f); Set(Joint.ElL, 1.3f);
            Set(Joint.ThLX, _target[Joint.ThLX] + 0.25f); Set(Joint.KnL, _target[Joint.KnL] - 0.3f); Set(Joint.ThRX, _target[Joint.ThRX] - 0.15f);
        }
    }

    /// <summary>Arms and torso for melee, block, power casting and rock aim. Layered on top of the legs.</summary>
    void UpperBody()
    {
        var cb = _p.Combat;
        var phase = cb?.Phase ?? CombatPhase.Idle;
        if (phase == CombatPhase.Windup && _lastPhase != CombatPhase.Windup) _attackSide = -_attackSide;
        _lastPhase = phase;
        float f = cb?.PhaseFraction ?? 0f;
        bool armed = cb != null && !cb.Unarmed;
        if (phase != CombatPhase.Idle || _p.IsBlocking) { HandShape(true, null, 0f); HandShape(false, null, 0f); }
        if (phase != CombatPhase.Idle && ClipStep(cb, phase, f, _runN)) return;   // left- and right-handed clips (HumanRigClips.cs)
        if (phase != CombatPhase.Idle && StepPose(cb, phase, f)) return;   // v9 feel pass: per-step key poses (HumanRigMoves.cs)
        if (phase != CombatPhase.Idle)
        {
            Pose = "attack-" + phase.ToString().ToLowerInvariant();
            // the right arm leads; alternate swings come across from the other side
            float raise = phase switch
            {
                CombatPhase.Windup => Mathf.Lerp(0.6f, 2.5f, Ease(f)),
                CombatPhase.Active => Mathf.Lerp(2.5f, -0.2f, Ease(f)),
                _ => Mathf.Lerp(-0.2f, 0.3f, f),
            };
            float twist = phase switch
            {
                CombatPhase.Windup => Mathf.Lerp(0f, 0.55f, f),
                CombatPhase.Active => Mathf.Lerp(0.55f, -0.6f, Ease(f)),
                _ => Mathf.Lerp(-0.6f, 0f, f),
            } * _attackSide;
            Set(Joint.ShRX, raise);
            Set(Joint.ShRZ, 0.35f * _attackSide + (armed ? 0.1f : 0f));
            Set(Joint.ElR, phase == CombatPhase.Active ? 0.15f : 0.9f);
            Set(Joint.SpineY, twist);
            Set(Joint.ShLX, 0.7f); Set(Joint.ElL, 1.2f); Set(Joint.ShLZ, -0.2f);
            if (phase == CombatPhase.Active) Set(Joint.SpineX, _target[Joint.SpineX] - 0.15f);
            return;
        }
        if (_p.IsBlocking && ClipGuard()) return;
        if (_p.IsBlocking)
        {
            Pose = "block";
            Set(Joint.ShLX, 1.5f); Set(Joint.ShRX, 1.5f); Set(Joint.ElL, 1.5f); Set(Joint.ElR, 1.5f);
            Set(Joint.ShLZ, 0.35f); Set(Joint.ShRZ, -0.35f);
            Set(Joint.SpineX, _target[Joint.SpineX] - 0.1f);
            return;
        }
        if (CastUpper()) return;
        if (_p.Aiming)
        {
            Pose = "aim";
            Set(Joint.ShRX, 2.6f); Set(Joint.ElR, 1.3f); Set(Joint.ShRZ, 0.2f);
            Set(Joint.ShLX, 1.2f); Set(Joint.ElL, 0.3f);
            Set(Joint.SpineY, 0.35f);
        }
    }

    static float Ease(float x) => x * x * (3f - 2f * x);

    // ---- v9 powers pass: per-power charge poses and a release beat (see CastPoses) ----
    /// <summary>The power each arm is showing right now ("pyre", "volt"...), or "" when that arm is not casting.</summary>
    public string CastLeft { get; private set; } = "";
    public string CastRight { get; private set; } = "";
    /// <summary>0 when no release beat is playing, else seconds left in it.</summary>
    public float ReleaseLeft { get; private set; }
    public int ReleasesPlayed { get; private set; }
    Polarity _relPol; bool _relL, _relR, _wasL, _wasR, _castHooked; float _dt, _relTime = 0.3f, _sinceL = 9f, _sinceR = 9f;

    /// <summary>Every cast path counts itself in CastsByPolarity, so watching those counters catches all of them.</summary>
    void WatchCasts()
    {
        var c = _p?.Caster;
        if (c == null) return;
        if (!_castHooked) { _castHooked = true; foreach (var kv in c.CastsByPolarity) _castSeen[kv.Key] = kv.Value; return; }
        foreach (var kv in c.CastsByPolarity)
        {
            _castSeen.TryGetValue(kv.Key, out int had);
            if (kv.Value > had) { BeginRelease(kv.Key); Remiris.Story.Affinity.NoteCast(kv.Key, _p); }
            _castSeen[kv.Key] = kv.Value;
        }
    }
    readonly System.Collections.Generic.Dictionary<Polarity, int> _castSeen = new();

    /// <summary>Start the release beat for a power. Uses the hand(s) that were charging a moment ago.</summary>
    public void BeginRelease(Polarity pol)
    {
        var c = _p?.Caster;
        bool l = _sinceL < 0.2f, r = _sinceR < 0.2f;
        if (!l && !r) { var h = c?.HandOf(pol) ?? c?.PrimaryHand ?? Remiris.Field.Hand.Right; l = h == Remiris.Field.Hand.Left; r = !l; }
        if (ReleaseLeft > 0f && _relL == l && _relR == r && l && r) return;   // a two-hand cast fires OnCast twice; one beat
        _relPol = pol; _relL = l; _relR = r;
        // 12/13 flair: the peak beat. Each releasing hand's circle blows out where it stands (or a fresh flash at the palm).
        for (int i = 0; i < 2; i++)
        {
            if (!(i == 0 ? l : r)) continue;
            var sg = _sigil[i];
            if (sg != null && IsInstanceValid(sg) && !sg.Fading && sg.Power == pol) sg.Release(GetTree()?.CurrentScene ?? GetParent());
            else if (IsInsideTree()) Remiris.Field.PowerFlair.Release(GetTree()?.CurrentScene ?? GetParent(), Palm(i == 0), AimFacing(), pol, 0.6f,
                pol == Polarity.Luminous && Remiris.World.ElementWorld.ShadowSide(this));
            _sigil[i] = null;
        }
        _relTime = CastPoses.For(pol).ReleaseTime;
        ReleaseLeft = _relTime; ReleasesPlayed++;
    }

    // the power's own shape at the casting hand (see Field.PowerLook)
    readonly Node3D[] _handFx = new Node3D[2];
    readonly Polarity?[] _handFxPol = new Polarity?[2];
    public string HandShapeLeft => _handFxPol[0] is { } p ? CastPoses.For(p).Id : "";
    public string HandShapeRight => _handFxPol[1] is { } p ? CastPoses.For(p).Id : "";

    // 12/13 flair: the hand circle in the world (see Field.HandSigil). Fades when a charge is let go; blows out on release.
    readonly Remiris.Field.HandSigil[] _sigil = new Remiris.Field.HandSigil[2];
    public Remiris.Field.HandSigil SigilLeft => _sigil[0] != null && IsInstanceValid(_sigil[0]) ? _sigil[0] : null;
    public Remiris.Field.HandSigil SigilRight => _sigil[1] != null && IsInstanceValid(_sigil[1]) ? _sigil[1] : null;

    /// <summary>The palm point of a hand in the world (where the hand shape and the circle sit).</summary>
    Vector3 Palm(bool left)
    {
        var hand = left ? HandL : HandR;
        return hand != null && hand.IsInsideTree() ? hand.GlobalTransform * new Vector3(0f, -0.26f, 0f) : GlobalPosition + Vector3.Up * 1.2f;
    }

    /// <summary>Where the circles face: the camera's aim when there is one, else the body's front.</summary>
    Vector3 AimFacing()
    {
        var cam = IsInsideTree() ? GetViewport()?.GetCamera3D() : null;
        if (cam != null) return -cam.GlobalBasis.Z;
        var f = -GlobalBasis.Z; f.Y = 0f;
        return f.LengthSquared() > 0.001f ? f.Normalized() : Vector3.Forward;
    }

    void Sigil(int i, Polarity? pol, float charge)
    {
        var sg = _sigil[i] != null && IsInstanceValid(_sigil[i]) ? _sigil[i] : null;
        if (pol is not { } p)
        {
            sg?.FadeOut();
            _sigil[i] = null;
            return;
        }
        bool dark = p == Polarity.Luminous && Remiris.World.ElementWorld.ShadowSide(this);   // Shadow: Dawnlight's dark twin
        if (sg != null && (sg.Power != p || sg.Dark != dark)) { sg.FadeOut(); sg = null; }
        if (sg == null)
        {
            if (!IsInsideTree()) return;
            sg = Remiris.Field.HandSigil.Create(p, dark);
            AddChild(sg);
            _sigil[i] = sg;
        }
        sg.Drive(Palm(i == 0), AimFacing(), charge);
    }

    void HandShape(bool left, Polarity? pol, float charge)
    {
        int i = left ? 0 : 1;
        Sigil(i, pol, charge);
        if (_handFxPol[i] != pol)
        {
            if (_handFx[i] != null && IsInstanceValid(_handFx[i])) _handFx[i].QueueFree();
            _handFx[i] = null; _handFxPol[i] = pol;
            var hand = left ? HandL : HandR;
            if (pol is { } np && hand != null)
            {
                _handFx[i] = Remiris.Field.PowerLook.Hand(np);
                hand.AddChild(_handFx[i]);
                _handFx[i].Position = new Vector3(0f, -0.26f, 0f);
            }
        }
        if (_handFx[i] == null || pol is not { } p2) return;
        var (spin, wobble) = Remiris.Field.PowerLook.HandMotion(p2);
        float size = Mathf.Lerp(0.7f, 1.9f, Mathf.Clamp(charge, 0f, 1f));   // PROTOTYPE [GUESS]
        float w = 1f + Mathf.Sin(_t * 11f) * wobble * 0.3f;
        _handFx[i].Scale = new Vector3(size / w, size * w, size / w);
        _handFx[i].GlobalRotation = new Vector3(0f, _t * spin, 0f);   // shapes stay upright in the world whatever the arm does
    }

    void CastArm(bool left, CastPoses.Arm a, float shake)
    {
        Set(left ? Joint.ShLX : Joint.ShRX, a.ShX + shake);
        Set(left ? Joint.ShLZ : Joint.ShRZ, left ? a.In : -a.In);
        Set(left ? Joint.ElL : Joint.ElR, a.Elbow);
    }

    void CastBody(float lean, float twist, float drop)
    {
        Set(Joint.SpineX, _target[Joint.SpineX] + lean);
        Set(Joint.SpineY, twist);
        Set(Joint.HipDrop, _target[Joint.HipDrop] - drop);
    }

    /// <summary>Dev and tests: freeze the right arm in one power's pose (charge 0..1, or the end of its release).</summary>
    public Polarity? DebugCastPose;
    public bool DebugCastRelease;
    public float DebugCastCharge = 1f;

    bool CastUpper()
    {
        var c = _p.Caster;
        if (c == null) return false;
        if (DebugCastPose is { } dp)
        {
            var ds = CastPoses.For(dp);
            var da = DebugCastRelease ? ds.Release : CastPoses.Charge(dp, DebugCastCharge);
            Pose = (DebugCastRelease ? "release-" : "cast-") + ds.Id;
            CastRight = ds.Id; CastLeft = "";
            CastArm(false, da, 0f); CastArm(true, ds.Spare, 0f);
            CastBody(da.Lean, da.Twist, da.Drop);
            HandShape(false, DebugCastRelease ? null : dp, DebugCastCharge); HandShape(true, null, 0f);
            return true;
        }
        WatchCasts();
        float d = _dt;
        bool dual = c.DualFocusActive, stream = c.FlameActive;   // both hands held = one shared focus; a held stream keeps its arm out
        bool cl = dual || c.IsChargingHand(Remiris.Field.Hand.Left) || stream && c.LastHand == Remiris.Field.Hand.Left;
        bool cr = dual || c.IsChargingHand(Remiris.Field.Hand.Right) || stream && c.LastHand == Remiris.Field.Hand.Right;
        _sinceL = cl ? 0f : _sinceL + d; _sinceR = cr ? 0f : _sinceR + d;
        _wasL = cl; _wasR = cr;
        if (ReleaseLeft > 0f && !stream)
        {
            ReleaseLeft = Mathf.Max(0f, ReleaseLeft - d);
            var s = CastPoses.For(_relPol);
            var a = CastPoses.Release(_relPol, 1f - ReleaseLeft / _relTime);
            Pose = "release-" + s.Id;
            CastLeft = _relL ? s.Id : ""; CastRight = _relR ? s.Id : "";
            if (_relL) CastArm(true, a, 0f);
            if (_relR) CastArm(false, a, 0f);
            if (_relL != _relR) CastArm(!_relL, s.Spare, 0f);
            CastBody(a.Lean, a.Twist * (_relL && _relR ? 0f : _relR ? 1f : -1f), a.Drop);
            HandShape(true, null, 0f); HandShape(false, null, 0f);
            return true;
        }
        if (!cl && !cr) { CastLeft = CastRight = ""; HandShape(true, null, 0f); HandShape(false, null, 0f); return false; }
        float lean = 0f, twist = 0f, drop = 0f; int n = 0;
        foreach (bool left in new[] { true, false })
        {
            if (!(left ? cl : cr)) continue;
            var hand = left ? Remiris.Field.Hand.Left : Remiris.Field.Hand.Right;
            var pol = c.SelectedFor(hand);
            var s = CastPoses.For(pol);
            float ch = stream ? 1f : dual ? Mathf.Max(c.ChargeFor(Remiris.Field.Hand.Left), c.ChargeFor(Remiris.Field.Hand.Right)) : c.ChargeFor(hand);
            var a = CastPoses.Charge(pol, ch);
            CastArm(left, a, Mathf.Sin(_t * s.ShakeHz) * s.Shake * (0.4f + 0.6f * ch));
            if (left) CastLeft = s.Id; else CastRight = s.Id;
            HandShape(left, pol, ch);
            if (cl != cr) CastArm(!left, s.Spare, 0f);
            lean += a.Lean; twist += a.Twist * (left ? -1f : 1f); drop += a.Drop; n++;
        }
        if (!cl) { CastLeft = ""; HandShape(true, null, 0f); }
        if (!cr) { CastRight = ""; HandShape(false, null, 0f); }
        Pose = cl && cr ? $"cast-{CastLeft}+{CastRight}" : "cast-" + (cl ? CastLeft : CastRight);
        CastBody(lean / n, twist, drop / n);
        return true;
    }

    void Apply(float k)
    {
        _rootRot = _rootRot.Lerp(_rootRotT, k);
        _rootPos = _rootPos.Lerp(_rootPosT, k);
        Rotation = _rootRot;
        Position = _rootPos;
        ApplyJoints(k);
    }

    /// <summary>Joints only (the root left as it is: the stone's topple owns it).</summary>
    void ApplyJoints(float k)
    {
        // body feel 12/16: in a steady gait the legs follow their clip closely (one slow ease for every joint shrank and
        // delayed fast strides); the upper body and every change of state keep the soft ease
        float kLeg = _p != null && _dt > 0f && k < 1f ? 1f - Mathf.Exp(-Mathf.Lerp(Constants.HumanPoseBlend, Constants.GaitLegBlend, _gaitSteady) * _dt) : k;
        for (int i = 0; i < Joint.Count; i++) _a[i] = Mathf.Lerp(_a[i], _target[i], i >= Joint.ThLX && i <= Joint.HipDrop ? kLeg : k);
        var hp = new Vector3(0f, _hipY + _a[Joint.HipDrop], 0f);
        Hips.Position = hp;
        if (_jIndex.TryGetValue(Hips, out var hi)) _jPos[hi] = hp;
        J(Hips, new Vector3(_a[Joint.HipsX], -_a[Joint.SpineY] * 0.35f, 0f));
        J(Spine, new Vector3(_a[Joint.SpineX], _a[Joint.SpineY], _a[Joint.SpineZ]));
        J(Chest, new Vector3(_a[Joint.ChestX], _a[Joint.SpineY] * 0.4f, 0f));
        J(Head, new Vector3(_a[Joint.HeadX], _a[Joint.HeadY] - _a[Joint.SpineY] * 1.1f, 0f));
        J(ShoulderL, new Vector3(_a[Joint.ShLX], 0f, _a[Joint.ShLZ] - ArmOut));   // a heavier body hangs its arms a little out
        J(ShoulderR, new Vector3(_a[Joint.ShRX], 0f, _a[Joint.ShRZ] + ArmOut));
        J(ElbowL, new Vector3(_a[Joint.ElL], 0f, 0f));
        J(ElbowR, new Vector3(_a[Joint.ElR], 0f, 0f));
        // undo the spine lean on the legs so the feet stay under the body
        J(ThighL, new Vector3(_a[Joint.ThLX], 0f, _a[Joint.ThLZ]));
        J(ThighR, new Vector3(_a[Joint.ThRX], 0f, _a[Joint.ThRZ]));
        J(KneeL, new Vector3(_a[Joint.KnL], 0f, 0f));
        J(KneeR, new Vector3(_a[Joint.KnR], 0f, 0f));
        ChainMirror();
    }

    /// <summary>Turn a joint, and its managed mirror the same way.</summary>
    void J(Node3D j, Vector3 rot) { j.Rotation = rot; MirrorJoint(j, rot); }

    /// <summary>World height of the lowest foot point above the rig root, for tests (feet should sit near the floor).</summary>
    public float LowestFootY()
    {
        float y = float.MaxValue;
        foreach (var kn in new[] { KneeL, KneeR })
        {
            var tip = kn.GlobalTransform * new Vector3(0, -_shinTip, 0);
            y = Mathf.Min(y, tip.Y);
        }
        return y - _visual.GlobalPosition.Y;
    }
}
