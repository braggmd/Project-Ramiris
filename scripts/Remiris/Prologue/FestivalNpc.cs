using System.Collections.Generic;
using Godot;

namespace Remiris.AI;

/// <summary>v5.6 Calm Festival NPC: a simple-mesh figure in Framer's crowd colours (body, legs or skirt, head, hat, one prop)
/// that walks a fixed loop (or stands), says a bark when the kid passes, and shows a speech line above its head.
/// No physics (decor) - the crowd never blocks the kid.</summary>
public partial class FestivalNpc : Node3D
{
    public NpcLook Look { get; private set; }
    public List<Vector3> Loop = new();
    public int Wp { get; private set; }
    public float Speed = FestivalTuning.WalkSpeed;
    public int BarksSaid { get; private set; }
    public string LastBark { get; private set; } = "";
    public bool Fallen { get; private set; }
    /// <summary>Held on the stones. Not <see cref="Fallen"/>, so <see cref="Say"/> still plays. Pose matches <see cref="ScriptedCultist"/>.</summary>
    public bool Downed { get; private set; }
    Label3D _say;
    float _sayT, _barkCd, _bob;
    Node3D _body;

    public static FestivalNpc Make(Node parent, string lookId, Vector3 at, float yaw = 0f)
    {
        var look = FestivalTuning.Looks[lookId];
        var n = new FestivalNpc { Name = "Npc_" + lookId, Look = look };
        parent.AddChild(n);
        n.GlobalPosition = at; n.Rotation = new Vector3(0, yaw, 0);
        n.Build();
        return n;
    }

    static StandardMaterial3D Mat(string hex, float rough = 0.85f) => new() { AlbedoColor = new Color(hex), Roughness = rough };

    void Build()
    {
        float h = Look.Height, s = h / 1.75f;
        _body = new Node3D { Name = "Fig" };
        AddChild(_body);
        int firstPiece = 0;
        if (Remiris.Shared.Constants.HumanNpcModels)
        {
            Rig = Remiris.Characters.HumanRig.MakeNpc(_body, h, new Remiris.Characters.HumanRig.Look
            {
                Shirt = new Color(Look.Body),
                Pants = new Color(Look.Legs),
                Skin = new Color(Look.Skin),
                Skirt = Look.Skirt ? new Color(Look.Legs) : null,
                HairCap = string.IsNullOrEmpty(Look.HatKind) || Look.HatKind == "none",
                Hair = HairFor(Look.Id),
            });
            Rig.NpcWalkRef = FestivalTuning.WalkSpeed / (h / 1.83f);
            firstPiece = _body.GetChildCount();
            // apron / tunic stripe on the chest
            _body.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.22f * s, 0.3f * s, 0.04f) }, MaterialOverride = Mat(Look.Accent), Position = new Vector3(0, 1.12f * s, -0.15f * s) });
        }
        // legs / skirt
        if (Rig != null) { }
        else if (Look.Skirt)
            _body.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.17f * s, BottomRadius = 0.36f * s, Height = 0.95f * s }, MaterialOverride = Mat(Look.Legs), Position = new Vector3(0, 0.48f * s, 0) });
        else
            for (int k = -1; k <= 1; k += 2)
                _body.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.08f * s, BottomRadius = 0.07f * s, Height = 0.86f * s }, MaterialOverride = Mat(Look.Legs), Position = new Vector3(0.1f * k * s, 0.43f * s, 0) });
        if (Rig == null)
        {
            // torso + accent (apron / tunic stripe / scarf)
            _body.AddChild(new MeshInstance3D { Mesh = new CapsuleMesh { Radius = 0.2f * s, Height = 0.72f * s }, MaterialOverride = Mat(Look.Body), Position = new Vector3(0, 1.18f * s, 0) });
            _body.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.24f * s, 0.34f * s, 0.05f) }, MaterialOverride = Mat(Look.Accent), Position = new Vector3(0, 1.12f * s, -0.19f * s) });
            // arms
            for (int k = -1; k <= 1; k += 2)
                _body.AddChild(new MeshInstance3D { Mesh = new CapsuleMesh { Radius = 0.06f * s, Height = 0.6f * s }, MaterialOverride = Mat(Look.Body), Position = new Vector3(0.26f * k * s, 1.17f * s, 0) });
            // head
            _body.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.12f * s, Height = 0.25f * s }, MaterialOverride = Mat(Look.Skin, 0.7f), Position = new Vector3(0, 1.62f * s, 0) });
        }
        int hatsFrom = _body.GetChildCount();
        float top = (Rig != null ? 1.76f : 1.72f) * s;
        switch (Look.HatKind)
        {
            case "bowler":
                _body.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.2f * s, BottomRadius = 0.2f * s, Height = 0.02f }, MaterialOverride = Mat(Look.Hat), Position = new Vector3(0, top - 0.02f, 0) });
                _body.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.12f * s, Height = 0.16f * s, IsHemisphere = true }, MaterialOverride = Mat(Look.Hat), Position = new Vector3(0, top - 0.02f, 0) });
                break;
            case "flatcap":
                _body.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.12f * s, BottomRadius = 0.14f * s, Height = 0.06f * s }, MaterialOverride = Mat(Look.Hat), Position = new Vector3(0, top - 0.03f, -0.02f) });
                break;
            case "peaked":
                _body.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.15f * s, BottomRadius = 0.13f * s, Height = 0.1f * s }, MaterialOverride = Mat(Look.Hat), Position = new Vector3(0, top, 0) });
                _body.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.18f * s, 0.015f, 0.1f * s) }, MaterialOverride = Mat("#0E1118"), Position = new Vector3(0, top - 0.04f, -0.13f * s) });
                _body.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.06f, 0.04f, 0.01f) }, MaterialOverride = Mat(Look.Accent, 0.3f), Position = new Vector3(0, top + 0.01f, -0.15f * s) });
                break;
            case "bonnet":
                _body.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.15f * s, Height = 0.24f * s, IsHemisphere = true }, MaterialOverride = Mat(Look.Hat), Position = new Vector3(0, top - 0.08f, 0.03f) });
                break;
            case "scarf":
            case "knit":
                _body.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.13f * s, Height = 0.18f * s, IsHemisphere = true }, MaterialOverride = Mat(Look.Hat), Position = new Vector3(0, top - 0.06f, 0) });
                break;
        }
        int hatsTo = _body.GetChildCount();
        // one prop for the silhouette
        Node3D prop = Look.Prop switch
        {
            "basket" => new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.18f, BottomRadius = 0.13f, Height = 0.12f }, MaterialOverride = Mat("#8A6A40"), Position = new Vector3(-0.32f * s, 1.0f * s, -0.12f) },
            "lantern" => new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.1f, Height = 0.2f }, MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(Remiris.Art.LightPalette.Lamp), EmissionEnabled = true, Emission = new Color("#F2B050"), EmissionEnergyMultiplier = 2.5f }, Position = new Vector3(0.32f * s, 0.95f * s, -0.12f) },
            "pinwheel" => new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.16f, 0.16f, 0.01f) }, MaterialOverride = Mat("#E0C070", 0.5f), Position = new Vector3(0.3f * s, 1.45f * s, -0.1f), RotationDegrees = new Vector3(0, 0, 45) },
            "ledger" => new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.22f, 0.04f, 0.3f) }, MaterialOverride = Mat("#5A2A22"), Position = new Vector3(-0.28f * s, 1.0f * s, -0.12f) },
            "satchel" => new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.08f, 0.22f, 0.26f) }, MaterialOverride = Mat("#6A5236"), Position = new Vector3(0.24f * s, 0.95f * s, 0.05f) },
            "chimes" => new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.025f, BottomRadius = 0.025f, Height = 2.3f }, MaterialOverride = Mat("#7A5A3A"), Position = new Vector3(0.34f * s, 1.15f, -0.05f) },
            "baton" => new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.025f, BottomRadius = 0.025f, Height = 0.45f }, MaterialOverride = Mat("#2A2016"), Position = new Vector3(0.26f * s, 0.9f * s, 0f) },
            "pole" => new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.02f, BottomRadius = 0.025f, Height = 2.6f }, MaterialOverride = Mat("#8A7050", 0.4f), Position = new Vector3(0.3f * s, 1.3f, -0.05f) },
            _ => null,
        };
        if (prop != null) _body.AddChild(prop);
        if (Rig != null)
        {
            // hats ride the head, the chest stripe rides the chest, hand-held props ride a hand; poles and chimes stay put
            var pieces = new List<(Node3D n, int idx)>();
            foreach (var c in _body.GetChildren()) if (c is Node3D n && n != Rig) pieces.Add((n, n.GetIndex()));
            foreach (var (n, idx) in pieces)
            {
                if (idx >= hatsFrom && idx < hatsTo) Rig.Adopt(n, Rig.Head);
                else if (idx >= firstPiece && idx < hatsFrom) Rig.Adopt(n, Rig.Chest);
            }
            if (prop != null && Look.Prop is "basket" or "lantern" or "ledger" or "satchel" or "baton")
            {
                Rig.Adopt(prop, prop.Position.X < 0f ? Rig.HandL : Rig.HandR);
                prop.Position = new Vector3(0f, -0.1f, -0.06f);
            }
        }
        if (Look.Prop == "chimes")
            for (int i = 0; i < 4; i++)
                _body.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.015f, BottomRadius = 0.015f, Height = 0.22f + 0.06f * i }, MaterialOverride = Mat("#B8A36A", 0.25f), Position = new Vector3(0.34f * s + 0.07f * (i - 1.5f), 2.1f - 0.05f * i, -0.12f) });
        _say = new Label3D
        {
            Name = "Say",
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            FontSize = 34,
            PixelSize = 0.0045f,
            OutlineSize = 10,
            Modulate = new Color(1f, 0.96f, 0.86f),
            Position = new Vector3(0, h + 0.45f, 0),
            Visible = false,
            Width = 420f,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            NoDepthTest = false
        };
        AddChild(_say);
    }

    public bool Saying => _say != null && _say.Visible;
    public string SayText => Saying ? _say.Text : "";
    public void Say(string line, float t)
    {
        if (_say == null || Fallen) return;
        _say.Text = line; _say.Visible = true; _sayT = t;
    }
    public void Hush() { if (_say != null) _say.Visible = false; _sayT = 0f; }

    /// <summary>Bark if the kid is close and the cooldown is over. Returns true if it barked.</summary>
    public bool TryBark(Vector3 kid, bool allowed)
    {
        if (!allowed || _barkCd > 0f || Fallen || Downed || !FestivalTuning.Barks.TryGetValue(Look.Id, out var pool)) return false;
        if (Flat(kid - GlobalPosition).Length() > FestivalTuning.BarkRadius) return false;
        LastBark = pool[BarksSaid % pool.Length]; BarksSaid++;
        Say(LastBark, FestivalTuning.BarkTime);
        _barkCd = FestivalTuning.BarkCooldown;
        return true;
    }

    /// <summary>The low-poly human figure (Constants.HumanNpcModels). Null on the old primitive figure.</summary>
    public Remiris.Characters.HumanRig Rig { get; private set; }

    static Color HairFor(string id)
    {
        Color[] pal = { new("#2A1C12"), new("#4A3020"), new("#1A1614"), new("#7A5230"), new("#8C8580"), new("#B08850") };   // [GUESS] placeholder hair palette
        int h = 0; foreach (var ch in id) h = h * 31 + ch;
        return pal[Mathf.Abs(h) % pal.Length];
    }

    public void Fall()
    {
        Fallen = true; Hush();
        if (Rig != null) Rig.NpcFallen = true;
        if (_body != null) _body.Rotation = new Vector3(Mathf.Pi * 0.48f, 0, 0);
    }

    /// <summary>Same tilt as <see cref="ScriptedCultist"/> when it drops. Does not set <see cref="Fallen"/>.</summary>
    public void Down()
    {
        Downed = true;
        if (Rig != null) Rig.NpcDowned = true;
        if (_body != null) _body.Rotation = new Vector3(-Mathf.Pi * 0.48f, 0, 0);
    }

    public void Tick(float d)
    {
        if (_sayT > 0f) { _sayT -= d; if (_sayT <= 0f) Hush(); }
        if (_barkCd > 0f) _barkCd -= d;
        if (Fallen || Downed || Loop.Count < 2) return;
        var target = Loop[Wp];
        var to = Flat(target - GlobalPosition);
        if (to.Length() < 0.25f) { Wp = (Wp + 1) % Loop.Count; return; }
        var step = to.Normalized() * Mathf.Min(Speed * d, to.Length());
        GlobalPosition += step;
        Rotation = new Vector3(0, Mathf.Atan2(-to.X, -to.Z), 0);
        _bob += d * Speed * 5f;
        if (_body != null && Rig == null) _body.Position = new Vector3(0, Mathf.Abs(Mathf.Sin(_bob)) * 0.03f, 0);
    }

    /// <summary>Run straight at a point (attack crowd); true when there.</summary>
    public bool RunTo(Vector3 p, float speed, float d)
    {
        if (Fallen || Downed) return false;
        var to = Flat(p - GlobalPosition);
        if (to.Length() < 0.6f) return true;
        GlobalPosition += to.Normalized() * Mathf.Min(speed * d, to.Length());
        Rotation = new Vector3(0, Mathf.Atan2(-to.X, -to.Z), 0);
        _bob += d * speed * 4f;
        if (Rig != null) Rig.NpcPanic = true;
        if (_body != null && Rig == null) _body.Position = new Vector3(0, Mathf.Abs(Mathf.Sin(_bob)) * 0.06f, 0);
        return false;
    }

    /// <summary>Slow leave while downed. Not a run.</summary>
    public bool CrawlTo(Vector3 p, float speed, float d)
    {
        var to = new Vector3(p.X - GlobalPosition.X, 0f, p.Z - GlobalPosition.Z);
        if (to.Length() < 0.35f) return true;
        GlobalPosition += to.Normalized() * Mathf.Min(speed * d, to.Length());
        Rotation = new Vector3(0f, Mathf.Atan2(-to.X, -to.Z), 0f);
        if (_body != null) _body.Rotation = new Vector3(-Mathf.Pi * 0.48f, 0f, 0f);
        return false;
    }

    static Vector3 Flat(Vector3 v) => new(v.X, 0, v.Z);
}
