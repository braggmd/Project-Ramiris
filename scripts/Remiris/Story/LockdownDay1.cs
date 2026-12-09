using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Player;
using Remiris.Shared;

namespace Remiris.Story;

/// <summary>
/// Act 1 door: Lockdown, Day 1. SCAFFOLD with placeholder cards (Oriid OK'd the scaffold 12/01 9:04 PM ET).
/// Structure only, from the LOCKED 09-24 design pass §12-14: wake in a Ring infirmary, lockdown horn, Citadel notice,
/// free roam through authored windows (Morning, Midday, Afternoon, Sundown), three visible adopted-parent doors and a
/// night-only hidden nomad. The lockdown ends only when the player commits to a household, sleeps in the shelter
/// (household.none) or leaves with the nomad (path_nomad).
/// No dialogue is written here: every card body is a [PLACEHOLDER — Luna] beat label taken from the design pass tables.
/// Parent names are SUGGESTION in the design. The household.* keys other than household.none are [GUESS] keys (open question).
/// The Lumen Ring plaza stands in for every cell: each door sits inside the plaza gate that faces its cell.
/// </summary>
public partial class LockdownDay1 : Node3D
{
    public enum DayPhase { Wake, Notice, Morning, Midday, Afternoon, Sundown, Night, Ended }

    public const string Title = "Lockdown, Day 1";
    public const string Tag = "[PLACEHOLDER — Luna]";
    public const string FlagNone = "household.none";          // design pass §13.2
    public const string FlagNomad = "path_nomad";              // design pass §14.5
    public const string FlagStarted = "lockdown.day1.started";
    public const string FlagEnded = "lockdown.day1.ended";
    public const string VisitPrefix = "lockdown.day1.visit.";

    /// <summary>One adopted-parent door. Windows are the design pass tables; Offer is the window with the adoption offer.</summary>
    public sealed record Parent(string Id, string Name, string Household, string Gate, string WarmFlag, string Flag,
        DayPhase Offer, Dictionary<DayPhase, string> Beats, bool NightOnly = false);

    public static readonly Parent[] Parents =
    {
        new("brin", "Watch-Sergeant Brin Calder", "the Calder household", "Sign_Citadel", "fest.brin", "household.brin", DayPhase.Afternoon,
            new()
            {
                [DayPhase.Morning] = "Brin Calder is still on the wreck of the Dais, counting the boards that held. She hands you a cup of water and says nothing about last night.",
                [DayPhase.Midday] = "The muster landing on the Citadel Spine. A cultist is still hiding in a stairwell, and Brin keeps you behind her while her people go in.",
                [DayPhase.Afternoon] = "Brin walks you back down to the Ring. At the shelter door she stops. \"There's room on the Guard roll for one more name. Yours, if you want it.\"",
                [DayPhase.Sundown] = "Brin is back on watch at the Spine gate. She nods to you once and keeps her eyes on the street.",
            }),
        new("pell", "Lady Esen Pell", "House Pell", "Sign_Crown", "fest.pell", "household.pell", DayPhase.Sundown,
            new()
            {
                [DayPhase.Morning] = "By the Terrace lift, a clerk with House Pell's seal on his sleeve is buying water for the bunks. He asks if you can carry two jugs.",
                [DayPhase.Midday] = "Lady Pell eats at a small table on the Crown Terraces, and there is a second plate. \"Eat. A good meal is a loan, and I always collect.\"",
                [DayPhase.Afternoon] = "In the Inkward annex, Lady Pell's cousin is copying the Festival lists of the dead and the missing. He looks up and asks which list your name belongs on.",
                [DayPhase.Sundown] = "Lady Pell meets you at the door of the Pell stack. \"You may stay with us as a guest of the House. You won't inherit a thing. You'll eat every day.\"",
            }),
        new("rook", "Rook Vane", "the Vein Court", "Sign_Dustveil", "fest.rook", "household.rook", DayPhase.Sundown,
            new()
            {
                [DayPhase.Morning] = "A runner on the Dustveil stair knows your face from last night. She jerks her head toward the steps going down.",
                [DayPhase.Midday] = "Rook Vane works out of a dry cistern under Dustveil. He slides a debt chip across the desk. \"No number on it yet. Want one?\"",
                [DayPhase.Afternoon] = "Under the Veinworks, Rook's crew is about to shake down a stall keeper. Rook is watching you instead of the stall. \"Well? What would you do?\"",
                [DayPhase.Sundown] = "In the Vein Court, Rook leans in the doorway. \"Ward of the Court. Nobody owns you, and everybody knows whose you are. Want it?\"",
            }),
        new("tovik", "Tovik Reed", "Tovik Reed's road", "Sign_Veinworks", "fest.tovik", FlagNomad, DayPhase.Night,
            new() { [DayPhase.Night] = "A low whistle from under the Veinworks crane, twice. Tovik Reed is crouched in the dark there. \"Would anyone notice an empty bunk?\"" },
            NightOnly: true),
    };

    public static bool Pending;
    public static LockdownDay1 Instance { get; private set; }
    public DayPhase Phase { get; private set; } = DayPhase.Wake;
    public string Outcome { get; private set; } = "";
    public bool CardOpen => _panel != null && _panel.Visible;
    public string CardTitle { get; private set; } = "";
    public string CardBody { get; private set; } = "";
    public IReadOnlyList<string> CardOptions => _options.Select(o => o.label).ToList();
    public readonly Dictionary<string, Node3D> Doors = new();
    public Node3D Shelter { get; private set; }
    public string NearId { get; private set; } = "";
    public string PromptText { get; private set; } = "";
    public int Whistles { get; private set; }

    PlayerController _kid;
    CanvasLayer _ui;
    PanelContainer _panel;
    Label _title, _body, _tag, _prompt, _clock;
    VBoxContainer _buttons;
    readonly List<(string label, System.Action act)> _options = new();
    DirectionalLight3D _sun;
    Environment _env, _envWas;
    WorldEnvironment _we;
    Color? _fogWas;
    ProceduralSkyMaterial _sky;
    float _whistleT;
    bool _useWas;

    /// <summary>F2 button / --lockdown / the Festival win: load the plaza and start Day 1 there.</summary>
    public static void Request(PlayerController p)
    {
        if (Instance != null && IsInstanceValid(Instance)) { Instance.Restart(); return; }
        Pending = true;
        p?.Post("Loading the Lumen Ring for Lockdown, Day 1...");
        SceneSwitcher.Instance?.Load(SceneSwitcher.PlazaPath);
    }

    /// <summary>Start Day 1 in the current scene around <paramref name="kid"/>. Stops a Festival run if one is going.</summary>
    public static LockdownDay1 Begin(Node sceneRoot, PlayerController kid)
    {
        if (Instance != null && IsInstanceValid(Instance)) Instance.QueueFree();
        var pd = PrologueDirector.Instance;
        if (pd != null && IsInstanceValid(pd) && pd.Active) pd.Stop(true);
        var ld = new LockdownDay1 { Name = "LockdownDay1", _kid = kid };
        sceneRoot.AddChild(ld);
        ld.Build();
        ld.Restart();
        return ld;
    }

    public override void _EnterTree() { Instance = this; Campaign.HidePlazaTestProps(GetParent()); }   // v10 art: no test dummies in the story
    public override void _ExitTree()
    {
        if (Instance == this) Instance = null;
        if (_kid != null && IsInstanceValid(_kid)) _kid.CutsceneLock = false;
        if (_we != null && IsInstanceValid(_we) && _we.Environment == _env && _envWas != null) _we.Environment = _envWas;
    }

    // ------------------------------------------------------------------ build
    void Build()
    {
        var scene = GetParent();   // the plaza root (CurrentScene can still be the old scene mid-load)
        var signs = scene?.GetNodeOrNull<Node3D>("Signs");
        _sun = scene?.GetNodeOrNull<DirectionalLight3D>("DuskSun");
        // the WorldEnvironment that actually renders (the boot scene's can win over the plaza's)
        var live = GetViewport().FindWorld3D()?.Environment;
        _we = GetTree().Root.FindChildren("*", "WorldEnvironment", true, false).OfType<WorldEnvironment>().FirstOrDefault(w => w.Environment == live)
              ?? scene?.GetNodeOrNull<WorldEnvironment>("WorldEnvironment");
        if (_we?.Environment != null)
        {   // a private copy so the day cycle never edits the shared night resource; put back on exit
            _envWas = _we.Environment;
            _env = (Environment)_envWas.Duplicate(true);
            if (_env.Sky?.SkyMaterial is not ProceduralSkyMaterial && _env.BackgroundMode != Environment.BGMode.Sky)
            {
                _env.BackgroundMode = Environment.BGMode.Sky;
                _env.Sky = new Sky { SkyMaterial = new ProceduralSkyMaterial() };
            }
            _we.Environment = _env;
            _sky = _env.Sky?.SkyMaterial as ProceduralSkyMaterial;
        }
        var home = _kid?.GlobalPosition ?? Vector3.Zero;
        int i = 0;
        foreach (var p in Parents)
        {
            Vector3 at;
            var sign = signs?.GetNodeOrNull<Node3D>(p.Gate);
            if (sign != null)
            {
                var flat = new Vector3(sign.GlobalPosition.X, 0f, sign.GlobalPosition.Z);
                at = flat - flat.Normalized() * Constants.LockdownDoorInset + new Vector3(0, 0.05f, 0);
            }
            else at = home + new Vector3(-6f + i * 4f, 0f, -8f);   // no plaza (tests): a row in front of the kid
            Doors[p.Id] = MakeDoor(p, at);
            i++;
        }
        var cp = scene?.GetNodeOrNull<Node3D>("Markers/Checkpoint_PlazaStart");
        var shelterAt = cp != null ? cp.GlobalPosition + new Vector3(2.5f, 0f, 0f) : home + new Vector3(3f, 0f, 0f);
        Shelter = MakeShelter(shelterAt);
        BuildUi();
    }

    Node3D MakeDoor(Parent p, Vector3 at)
    {
        var root = new Node3D { Name = "Door_" + p.Id };
        AddChild(root);
        root.GlobalPosition = at;
        var face = -new Vector3(at.X, 0, at.Z).Normalized();
        if (face.LengthSquared() > 0.01f) root.LookAt(at + face, Vector3.Up);
        var wood = new StandardMaterial3D { AlbedoColor = new Color("#5A4030"), Roughness = 0.9f };
        var glow = new StandardMaterial3D { AlbedoColor = new Color("#F2C26B"), EmissionEnabled = true, Emission = new Color("#F2B050"), EmissionEnergyMultiplier = 1.6f };
        // v10 art: each household's door is a timber house front with its door (the city kit), facing the plaza
        var front = !p.NightOnly ? Remiris.Art.ProxyArt.Make("pieces/LU_timber_wall_door.glb") : null;
        if (front != null)
        {
            Remiris.Art.ProxyArt.Mark(front);
            front.Name = "DoorFront";
            root.AddChild(front);
            front.Rotation = new Vector3(0f, Mathf.Pi, 0f);   // the kit's face is +Z; the door's face here is -Z (LookAt)
        }
        if (!p.NightOnly && front == null)
        {
            root.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.18f, 2.6f, 0.18f) }, MaterialOverride = wood, Position = new Vector3(-0.8f, 1.3f, 0) });
            root.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.18f, 2.6f, 0.18f) }, MaterialOverride = wood, Position = new Vector3(0.8f, 1.3f, 0) });
            root.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(1.8f, 0.2f, 0.22f) }, MaterialOverride = wood, Position = new Vector3(0, 2.6f, 0) });
            root.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(1.4f, 2.4f, 0.06f) }, MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color("#3A2A20") }, Position = new Vector3(0, 1.2f, 0.05f) });
        }
        if (!p.NightOnly)
        {
            root.AddChild(new Label3D
            {
                Name = "Name",
                Text = p.Name + "\n" + p.Household,
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                FontSize = 40,
                PixelSize = 0.004f,
                OutlineSize = 8,
                Position = new Vector3(0, 3.2f, 0),
                Modulate = new Color(1f, 0.93f, 0.78f),
            });
        }
        // a lamp on every door; the nomad's is the only thing marking his crane, and only at night (no label: absence is the hide)
        root.AddChild(new MeshInstance3D { Name = "Lamp", Mesh = new SphereMesh { Radius = 0.14f, Height = 0.28f }, MaterialOverride = glow, Position = new Vector3(p.NightOnly ? 0f : 1.1f, 2.1f, -0.1f) });
        if (p.NightOnly) root.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.05f, BottomRadius = 0.07f, Height = 4.5f }, MaterialOverride = wood, Position = new Vector3(0.4f, 2.25f, 0.3f) });
        root.Visible = !p.NightOnly;
        return root;
    }

    Node3D MakeShelter(Vector3 at)
    {
        var root = new Node3D { Name = "RingShelter" };
        AddChild(root);
        root.GlobalPosition = at;
        var cloth = new StandardMaterial3D { AlbedoColor = new Color("#C9BFA8"), Roughness = 1f };
        var frame = new StandardMaterial3D { AlbedoColor = new Color("#4A3A2C") };
        if (Remiris.Art.ProxyArt.Make("pieces/LU_cot.glb") is { } cot)   // v10 art: the kit's cot
        {
            Remiris.Art.ProxyArt.Mark(cot);
            cot.Name = "Cot";
            root.AddChild(cot);
            cot.Scale = new Vector3(0.9f, 1f, 2.0f / 2.2f);
        }
        else
        {
            root.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.9f, 0.4f, 2.0f) }, MaterialOverride = frame, Position = new Vector3(0, 0.2f, 0) });
            root.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.85f, 0.12f, 1.9f) }, MaterialOverride = cloth, Position = new Vector3(0, 0.46f, 0) });
            root.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.5f, 0.12f, 0.3f) }, MaterialOverride = cloth, Position = new Vector3(0, 0.56f, -0.75f) });
        }
        root.AddChild(new Label3D
        {
            Name = "Name",
            Text = "Ring infirmary cot",
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            FontSize = 32,
            PixelSize = 0.004f,
            OutlineSize = 8,
            Position = new Vector3(0, 1.4f, 0),
            Modulate = new Color(0.9f, 0.9f, 0.85f),
        });
        return root;
    }

    void BuildUi()
    {
        _ui = new CanvasLayer { Name = "LockdownUi", Layer = 42 };
        AddChild(_ui);
        _panel = new PanelContainer { Visible = false };
        var box = new StyleBoxFlat { BgColor = new Color(0.07f, 0.07f, 0.09f, 0.94f), BorderColor = new Color("#C9A44A"), BorderWidthTop = 2, BorderWidthBottom = 2, BorderWidthLeft = 2, BorderWidthRight = 2 };
        box.SetContentMarginAll(20);
        box.SetCornerRadiusAll(6);
        _panel.AddThemeStyleboxOverride("panel", box);
        _panel.SetAnchorsPreset(Control.LayoutPreset.Center);
        _panel.OffsetLeft = -330; _panel.OffsetRight = 330; _panel.OffsetTop = -170; _panel.OffsetBottom = 170;
        _ui.AddChild(_panel);
        var col = new VBoxContainer();
        col.AddThemeConstantOverride("separation", 10);
        _panel.AddChild(col);
        _title = Line(26, new Color(1f, 0.92f, 0.75f));
        _body = Line(18, new Color(0.88f, 0.88f, 0.85f));
        _body.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _body.CustomMinimumSize = new Vector2(600, 0);
        _tag = Line(13, new Color(0.75f, 0.58f, 0.3f));
        _tag.Text = Tag;
        _tag.Visible = Remiris.Core.DevFlag.On;   // v10 clean-up: placeholder tags are for the writers
        _buttons = new VBoxContainer();
        _buttons.AddThemeConstantOverride("separation", 6);
        col.AddChild(_title); col.AddChild(_body); col.AddChild(_tag); col.AddChild(_buttons);

        _prompt = Line(20, new Color(1f, 0.95f, 0.85f));
        _prompt.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterBottom);
        _prompt.OffsetTop = -170; _prompt.OffsetBottom = -140; _prompt.OffsetLeft = -400; _prompt.OffsetRight = 400;
        _prompt.HorizontalAlignment = HorizontalAlignment.Center;
        _ui.AddChild(_prompt);
        _clock = Line(18, new Color(0.95f, 0.85f, 0.6f));
        _clock.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopRight);
        _clock.OffsetLeft = -420; _clock.OffsetRight = -24; _clock.OffsetTop = 44; _clock.OffsetBottom = 70;
        _clock.HorizontalAlignment = HorizontalAlignment.Right;
        _ui.AddChild(_clock);
    }

    static Label Line(int size, Color c)
    {
        var l = new Label();
        l.AddThemeFontSizeOverride("font_size", size);
        l.AddThemeColorOverride("font_color", c);
        l.AddThemeColorOverride("font_outline_color", Colors.Black);
        l.AddThemeConstantOverride("outline_size", 4);
        return l;
    }

    // ------------------------------------------------------------------ flow
    public void Restart()
    {
        StoryFlags.ClearPrefix("household.");
        StoryFlags.ClearPrefix("lockdown.day1.");
        if (StoryFlags.Has(FlagNomad)) StoryFlags.Clear(FlagNomad);
        Outcome = "";
        StoryFlags.Set(FlagStarted);
        if (_kid != null && IsInstanceValid(_kid))
        {
            _kid.SetChildMode(true);   // the morning after: still the child (Act 1 ages the player later)
            if (Shelter != null) _kid.TeleportTo(Shelter.GlobalPosition + new Vector3(-1.2f, 0.05f, 0f), 0f);
        }
        SetPhase(DayPhase.Wake);
        OpenCard(Title, "You wake on an overflow bunk in a Ring infirmary. Morning light comes through the shutters, and somebody two beds down is crying.", ("Get up", () => Next()));
    }

    void Next()
    {
        switch (Phase)
        {
            case DayPhase.Wake:
                SetPhase(DayPhase.Notice);
                Remiris.Audio.AudioHooks.Play("lockdown_horn");
                OpenCard("The lockdown horn", "A Citadel notice is nailed to every door. Nobody leaves the seven cells, and the Equinox rites are suspended.", ("Go out", () => Next()));
                break;
            case DayPhase.Notice:
                CloseCard();
                SetPhase(DayPhase.Morning);
                _kid?.Post("Knock on a door, or rest at the cot to end the day.");
                Remiris.Systems.Coaching.Say("lockdown_doors");   // 12/09 coaching reader: the first door of Lockdown Day 1
                break;
            default:
                CloseCard();
                break;
        }
    }

    /// <summary>The sun moves on one window. From Sundown it becomes night (the nomad's crane wakes up).</summary>
    public void AdvanceWindow()
    {
        if (Phase is DayPhase.Morning or DayPhase.Midday or DayPhase.Afternoon or DayPhase.Sundown)
            SetPhase(Phase + 1);
    }

    void SetPhase(DayPhase p)
    {
        Phase = p;
        foreach (var par in Parents)
            if (Doors.TryGetValue(par.Id, out var d) && par.NightOnly) d.Visible = p == DayPhase.Night;
        if (p == DayPhase.Night) _whistleT = 0f;
        Light(p);
        if (_clock != null) _clock.Text = p is DayPhase.Ended ? "" : $"{Title}  ·  {PhaseName(p)}";
    }

    public static string PhaseName(DayPhase p) => p switch
    {
        DayPhase.Wake or DayPhase.Notice => "Dawn",
        _ => p.ToString(),
    };

    void Light(DayPhase p)
    {
        if (_sun == null || !IsInstanceValid(_sun)) return;
        (float e, Color c) = p switch
        {
            DayPhase.Wake or DayPhase.Notice => (0.6f, new Color("#E8B890")),
            DayPhase.Morning => (1.0f, new Color("#FFE6C4")),
            DayPhase.Midday => (1.25f, new Color("#FFF6E8")),
            DayPhase.Afternoon => (1.0f, new Color("#FFE0B0")),
            DayPhase.Sundown => (0.55f, new Color("#F09A60")),
            _ => (0.18f, new Color(0.61f, 0.70f, 0.82f)),   // the plaza's own night light
        };
        var tw = CreateTween();
        tw.TweenProperty(_sun, "light_energy", e, 1.5f);
        tw.Parallel().TweenProperty(_sun, "light_color", c, 1.5f);
        (Color top, Color hor, float amb) = p switch
        {
            DayPhase.Wake or DayPhase.Notice => (new Color(0.30f, 0.36f, 0.55f), new Color(0.85f, 0.62f, 0.50f), 0.5f),
            DayPhase.Morning => (new Color(0.36f, 0.55f, 0.85f), new Color(0.80f, 0.82f, 0.86f), 0.8f),
            DayPhase.Midday => (new Color(0.30f, 0.52f, 0.90f), new Color(0.78f, 0.84f, 0.92f), 1.0f),
            DayPhase.Afternoon => (new Color(0.34f, 0.50f, 0.80f), new Color(0.88f, 0.78f, 0.66f), 0.8f),
            DayPhase.Sundown => (new Color(0.22f, 0.24f, 0.45f), new Color(0.95f, 0.50f, 0.30f), 0.5f),
            _ => (new Color(0.04f, 0.07f, 0.16f), new Color(0.10f, 0.14f, 0.26f), 0.36f),   // the plaza's own night sky
        };
        if (_sky != null)
        {
            tw.Parallel().TweenProperty(_sky, "sky_top_color", top, 1.5f);
            tw.Parallel().TweenProperty(_sky, "sky_horizon_color", hor, 1.5f);
            tw.Parallel().TweenProperty(_sky, "ground_horizon_color", hor, 1.5f);
        }
        if (_env != null)
        {   // the plaza fog paints the whole sky (fog_sky_affect), so it carries the time of day too
            tw.Parallel().TweenProperty(_env, "ambient_light_energy", amb, 1.5f);
            if (_fogWas == null) _fogWas = _env.FogLightColor;
            tw.Parallel().TweenProperty(_env, "fog_light_color", p is DayPhase.Night or DayPhase.Ended ? _fogWas.Value : hor.Lerp(top, 0.45f), 1.5f);
        }
    }

    // ------------------------------------------------------------------ interaction
    public override void _Process(double delta)
    {
        float d = (float)delta;
        if (Phase == DayPhase.Ended) { _prompt.Text = ""; return; }
        if (Phase == DayPhase.Night)
        {
            _whistleT -= d;
            if (_whistleT <= 0f)
            {   // "a whistle in the same interval twice" - the only tell, no UI marker
                Whistles++;
                Remiris.Audio.AudioHooks.Play("nomad_whistle", Doors.TryGetValue("tovik", out var t) ? t.GlobalPosition : null);
                _whistleT = Constants.LockdownWhistleEvery;
            }
        }
        NearId = CardOpen ? "" : Nearest();
        PromptText = NearId switch
        {
            "" => "",
            "shelter" => Phase == DayPhase.Night ? "[E] Sleep in the shelter" : "[E] Rest (end the day)",
            "tovik" => _kid?.Movement?.IsCrouching == true ? "[E] Approach" : "Crouch to approach",
            var id => $"[E] Knock - {Parents.First(x => x.Id == id).Name}",
        };
        _prompt.Text = PromptText;
        bool use = Input.IsActionPressed(InputActions.Use);
        if (use && !_useWas && NearId != "") Interact(NearId);
        _useWas = use;
    }

    string Nearest()
    {
        if (_kid == null || !IsInstanceValid(_kid) || Phase is DayPhase.Wake or DayPhase.Notice) return "";
        var k = _kid.GlobalPosition;
        string best = ""; float bd = Constants.LockdownReach;
        foreach (var (id, door) in Doors)
        {
            if (!door.Visible) continue;
            float dist = Flat(door.GlobalPosition - k);
            if (dist < bd) { bd = dist; best = id; }
        }
        if (Shelter != null && Flat(Shelter.GlobalPosition - k) < bd) best = "shelter";
        return best;
    }

    static float Flat(Vector3 v) => new Vector2(v.X, v.Z).Length();

    /// <summary>Knock on a door / use the cot. Public for tests and the F2 menu.</summary>
    public void Interact(string id)
    {
        if (Phase is DayPhase.Ended or DayPhase.Wake or DayPhase.Notice) return;
        if (id == "shelter") { ShelterCard(); return; }
        var p = Parents.FirstOrDefault(x => x.Id == id);
        if (p == null) return;
        if (p.NightOnly)
        {
            if (Phase != DayPhase.Night || _kid?.Movement?.IsCrouching != true) return;
            bool warm = Parents.Any(x => !x.NightOnly && StoryFlags.Has(x.WarmFlag));
            OpenCard(p.Name, p.Beats[DayPhase.Night] + (warm ? "\n\"Somebody in the city would open a door for you. Go to that one.\"" : "\nNobody in the city is waiting for you. The gap in the wall is open tonight."),
                ("Leave the cells with him", () => Commit(p)),
                ("Not tonight", () => CloseCard()));
            return;
        }
        string warmth = StoryFlags.Has(p.WarmFlag) ? "They remember you from the Festival night." : "They don't know you yet. You can still knock.";
        string mercy = StoryFlags.Has(PublicSpareBeat.FlagPublic) ? " People saw you help the cult runner." : StoryFlags.Has(PublicSpareBeat.FlagDenied) ? " People saw what you did to the cult runner." : "";
        if (!p.Beats.TryGetValue(Phase, out var beat))
        {
            OpenCard(p.Name, "Nobody answers. Try again later in the day.", ("Back", () => CloseCard()));
            return;
        }
        var opts = new List<(string, System.Action)>();
        if (Phase == p.Offer) opts.Add(($"Accept the roof: {p.Household}", () => Commit(p)));
        opts.Add(("Spend the time here", () => { StoryFlags.Set(VisitPrefix + p.Id + "." + Phase.ToString().ToLowerInvariant()); CloseCard(); AdvanceWindow(); }));
        opts.Add(("Leave", () => CloseCard()));
        OpenCard($"{p.Name}  ·  {PhaseName(Phase)}", beat + "\n" + warmth + mercy, opts.ToArray());
    }

    void ShelterCard()
    {
        if (Phase == DayPhase.Night)
            OpenCard("Ring shelter", "You could turn down every door and sleep here in the Ring shelter. Every door will be colder tomorrow.",
                ("Sleep here alone", () => EndDay(FlagNone, "You slept in the Ring shelter, with no household to go back to.")),
                ("Not yet", () => CloseCard()));
        else
            OpenCard("Ring infirmary cot", "Lie down and let the day go. The sun sets and the city goes quiet.",
                ("Rest until night", () => { CloseCard(); SetPhase(DayPhase.Night); _kid?.Post("Night. The Ring goes quiet."); }
            ),
                ("Not yet", () => CloseCard()));
    }

    void Commit(Parent p) => EndDay(p.Flag, p.NightOnly ? "You slip out of the seven cells behind Tovik Reed." : $"You took the roof of {p.Household}.");

    void EndDay(string flag, string line)
    {
        foreach (var par in Parents) StoryFlags.Clear(par.Flag);
        StoryFlags.Clear(FlagNone);
        StoryFlags.Set(flag);
        StoryFlags.Set(FlagEnded);
        Outcome = flag;
        SetPhase(DayPhase.Ended);
        OpenCard("The lockdown period ends", line, ("Continue", () =>
        {
            CloseCard();
            if (!CampaignOwned && _kid != null && IsInstanceValid(_kid)) { Campaign.Begin(GetParent(), _kid, "1.1"); QueueFree(); }
        }
        ));
    }

    /// <summary>True when the campaign runs this day; the campaign moves on by itself when the end card closes.</summary>
    public bool CampaignOwned;

    /// <summary>Tests / F2 skip: end the day with an outcome flag.</summary>
    public void ForceEnd(string flag)
    {
        CloseCard();
        var p = Parents.FirstOrDefault(x => x.Flag == flag);
        if (p != null) Commit(p); else EndDay(FlagNone, "You slept in the Ring shelter, with no household to go back to.");
        CloseCard();
    }

    // ------------------------------------------------------------------ card
    public void OpenCard(string title, string body, params (string label, System.Action act)[] options)
    {
        CardTitle = title; CardBody = body;
        _title.Text = title; _body.Text = body;
        foreach (var c in _buttons.GetChildren()) c.QueueFree();
        _options.Clear();
        int n = 1;
        foreach (var o in options)
        {
            _options.Add(o);
            var b = new Button { Text = $"{n}. {o.label}", Alignment = HorizontalAlignment.Left };
            b.AddThemeFontSizeOverride("font_size", 18);
            var act = o.act;
            b.Pressed += () => act();
            _buttons.AddChild(b);
            if (n == 1) Callable.From(() => { if (IsInstanceValid(b)) b.GrabFocus(); }).CallDeferred();
            n++;
        }
        _panel.Visible = true;
        if (_kid != null && IsInstanceValid(_kid)) _kid.CutsceneLock = true;
        Input.MouseMode = Input.MouseModeEnum.Visible;
    }

    public void CloseCard()
    {
        if (_panel == null) return;
        _panel.Visible = false;
        _options.Clear();
        if (_kid != null && IsInstanceValid(_kid)) _kid.CutsceneLock = false;
        if (_kid?.CanCapture == true) Input.MouseMode = Input.MouseModeEnum.Captured;
    }

    /// <summary>Pick a card option by its index (0-based). Tests and number keys use this.</summary>
    public bool Choose(int i)
    {
        if (!CardOpen || i < 0 || i >= _options.Count) return false;
        _options[i].act();
        return true;
    }

    public bool ChooseLabel(string startsWith)
    {
        int i = _options.FindIndex(o => o.label.StartsWith(startsWith));
        return Choose(i);
    }

    public override void _Input(InputEvent e)
    {
        if (!CardOpen || e is not InputEventKey { Pressed: true, Echo: false } k) return;
        int idx = k.PhysicalKeycode switch { Key.Key1 => 0, Key.Key2 => 1, Key.Key3 => 2, Key.Key4 => 3, _ => -1 };
        if (idx >= 0 && Choose(idx)) GetViewport().SetInputAsHandled();
    }
}
