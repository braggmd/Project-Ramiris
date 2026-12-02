using Godot;
using Remiris.Core;
using Remiris.Player;

namespace Remiris.AI;

/// <summary>
/// PROPOSED Festival public spare (Moddz v3). Own tick and prompt. Not FestivalPrompt, and not a new AI class.
/// The runner is a downed <see cref="FestivalNpc"/> in the <see cref="ScriptedCultist"/> pose. The witness is never fallen.
/// </summary>
public partial class PublicSpareBeat : Node3D
{
    public const string FlagPublic = "fest.mercy.public";
    public const string FlagDenied = "fest.mercy.denied";
    public const string Ledger = "record.spared.cult_runner";
    /// <summary>[GUESS] Midpoint of Checkpoint_PrologueCP1 (-26.5, 0.05, 15) and CP2 (-39.6, 0.05, -14.3).</summary>
    public static readonly Vector3 DownedSpotGuess = new(-33.05f, 0.05f, 0.35f);
    /// <summary>[GUESS] metres. Crawl, not a run. C variants leave with no line.</summary>
    public const float LimpSpeed = 0.45f;
    public const float LineSeconds = 1.6f;

    /// <summary>[GUESS] metres. The plaza volume. Inside this the beat can arm. Leaving it, past the hysteresis, is walk-away.</summary>
    [Export] public float VolumeRadiusM = 7f;
    /// <summary>[GUESS] metres. Spare and Finish only this close to the runner.</summary>
    [Export] public float ChoiceRadiusM = 3f;
    /// <summary>[GUESS] seconds. A held button cannot fire the choice until this has elapsed inside choice range.</summary>
    [Export] public float ArmDelayS = 1f;
    /// <summary>[GUESS] metres. A witness must be this close to the runner or neither flag is written.</summary>
    [Export] public float WitnessRadiusM = 10f;
    /// <summary>[GUESS] metres. Added to the volume before a leave counts, so a sidestep is not walk-away.</summary>
    [Export] public float LeaveHysteresisM = 1.5f;
    /// <summary>[GUESS] world position. Midpoint of CP1 and CP2. x = -33.05, z = 0.35.</summary>
    [Export] public Vector3 DownedAt = new(-33.05f, 0.05f, 0.35f);
    /// <summary>Dev default, not Oriid's pick.</summary>
    [Export] public string fsp_variant = "A";

    public static bool JumpIn;
    public FestivalNpc Runner { get; private set; }
    public FestivalNpc Witness { get; private set; }
    public bool Resolved { get; private set; }
    public bool Entered { get; private set; }
    public string Choice { get; private set; } = "";
    public string Subtitle { get; private set; } = "";
    public string PromptText { get; private set; } = "";
    public int Alarms { get; private set; }
    public bool Manual;
    public bool SkipAuto;
    public readonly System.Collections.Generic.List<string> Heard = new();

    PlayerController _kid;
    Label3D _choices;
    Label3D _hint;
    Label _ui;
    Label _hintUi;
    bool _built, _spareWas, _finishWas, _limping;
    float _arm, _lineLeft;
    int _step = -1;
    string[] _queue = System.Array.Empty<string>();

    public static void RequestJump(PlayerController player)
    {
        JumpIn = true;
        PrologueDirector.PendingStart = true;
        player?.Post("Loading the plaza for the public spare...");
        SceneSwitcher.Instance?.Load(SceneSwitcher.PlazaPath);
    }

    /// <summary>The debug jump spawns the attack crowd unless the tunable is off or <c>--spare-quiet</c> is passed.</summary>
    public static bool JumpCrowdWanted()
    {
        if (!Remiris.Shared.Constants.SpareJumpAttackCrowd) return false;
        foreach (var a in OS.GetCmdlineUserArgs()) if (a == "--spare-quiet") return false;
        return true;
    }

    /// <summary>The first keyboard key bound to <paramref name="action"/>, as Godot names it ("Y"), or "" if none.</summary>
    public static string KeyName(string action)
    {
        if (!InputMap.HasAction(action)) return "";
        foreach (var e in InputMap.ActionGetEvents(action))
            if (e is InputEventKey k)
            {
                var code = k.PhysicalKeycode != Key.None ? k.PhysicalKeycode : k.Keycode;
                if (code != Key.None) return OS.GetKeycodeString(code);
            }
        return "";
    }

    /// <summary>"[Y] Spare". Falls back to the bare word when the action has no key.</summary>
    public static string WithKey(string action, string word)
    {
        var k = KeyName(action);
        return k.Length > 0 ? $"[{k}] {word}" : word;
    }

    /// <summary>Read once per <see cref="Build"/>, not per frame: the input map hands back new event wrappers on every call.</summary>
    string _spareLabel = "Spare", _finishLabel = "Finish";

    /// <summary>2 m south of the runner, facing him (yaw 0 looks down -Z), camera level, so the jump opens on the beat.</summary>
    public static void PlaceKid(PlayerController kid) =>
        kid?.TeleportTo(DownedSpotGuess + new Vector3(0f, 0.05f, 2f), 0f);

    public static void Ensure(PrologueDirector pd)
    {
        if (pd == null || pd.GetNodeOrNull<PublicSpareBeat>("PublicSpare") != null) return;
        var beat = new PublicSpareBeat { Name = "PublicSpare" };
        beat.Bind(pd.Child);
        pd.AddChild(beat);
    }

    public static void SyncLoaded(Node root) => root?.GetNodeOrNull<PublicSpareBeat>("PublicSpare")?.SyncFromFlags();

    public void Bind(PlayerController kid) => _kid = kid;

    public override void _Ready()
    {
        EnsureInputs();
        if (SkipAuto) return;
        if (!_built) Build(true, null);
    }

    public override void _PhysicsProcess(double delta) { if (!Manual) Tick((float)delta); }

    public void Build(bool witness, Vector3? witnessAt)
    {
        _built = true;
        _kid ??= GetTree()?.GetFirstNodeInGroup("player") as PlayerController;
        PublicSpareLines.TrySet(fsp_variant);
        PublicSpareLines.ReadArgs();
        fsp_variant = PublicSpareLines.Current;
        _spareLabel = WithKey(InputActions.Spare, "Spare");
        _finishLabel = WithKey(InputActions.MercyKill, "Finish");
        foreach (var c in GetChildren()) c.QueueFree();
        Runner = FestivalNpc.Make(this, "runner", DownedAt, Mathf.Pi * 0.5f);
        Runner.Name = "DownedRunner";
        Runner.Down();
        if (witness)
        {
            var at = witnessAt ?? DownedAt + new Vector3(4f, 0f, 0.2f);
            Witness = FestivalNpc.Make(this, "stallholder", at, Mathf.Pi);
            Witness.Name = "CloseWitness";
        }
        _choices = new Label3D
        {
            Name = "SpareChoices",
            Text = _spareLabel + "\n" + _finishLabel,
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            FontSize = 48,
            PixelSize = Remiris.Shared.Constants.SparePromptPixelSize,
            FixedSize = true,
            OutlineSize = 10,
            Modulate = new Color(1f, 0.95f, 0.8f),
            Position = new Vector3(0f, 1.85f, 0f),
            Visible = false,
        };
        _hint = new Label3D
        {
            Name = "WalkHint",
            Text = "Walk away",
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            FontSize = 28,
            PixelSize = Remiris.Shared.Constants.SpareWalkPixelSize,
            FixedSize = true,
            OutlineSize = 8,
            Modulate = new Color(0.75f, 0.75f, 0.72f),
            Position = new Vector3(0f, 1.35f, 0f),
            Visible = false,
        };
        Runner.AddChild(_choices);
        Runner.AddChild(_hint);
        var layer = new CanvasLayer { Name = "SpareUi", Layer = 45 };
        AddChild(layer);
        _ui = new Label { Name = "SpareFallback", Position = new Vector2(36f, 28f), Size = new Vector2(720f, 80f) };
        _ui.AddThemeFontSizeOverride("font_size", 22);
        _ui.AddThemeColorOverride("font_color", new Color(1f, 0.96f, 0.88f));
        layer.AddChild(_ui);
        _hintUi = new Label { Name = "WalkFallback", Position = new Vector2(36f, 96f), Size = new Vector2(720f, 36f) };
        _hintUi.AddThemeFontSizeOverride("font_size", 18);
        _hintUi.AddThemeColorOverride("font_color", new Color(0.75f, 0.75f, 0.72f));
        layer.AddChild(_hintUi);
        var pad = new MeshInstance3D
        {
            Name = "SparePad",
            Mesh = new CylinderMesh { TopRadius = 1.1f, BottomRadius = 1.1f, Height = 0.04f },
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.35f, 0.28f, 0.22f), Roughness = 1f },
        };
        AddChild(pad);
        pad.GlobalPosition = DownedAt + new Vector3(0f, 0.02f, 0f);
        if (Sticky()) SyncFromFlags();
    }

    /// <summary>Flee load builds this beat before <see cref="StoryFlags.Load"/>. Call again after the flags are in.</summary>
    public void SyncFromFlags()
    {
        if (!Sticky()) return;
        Resolved = true;
        _step = _queue.Length;
        _limping = false;
        ShowPrompt(false);
    }

    public void Tick(float d)
    {
        if (Runner != null && IsInstanceValid(Runner)) Runner.Tick(d);
        if (Witness != null && IsInstanceValid(Witness)) Witness.Tick(d);
        if (_limping && Runner != null && IsInstanceValid(Runner))
        {
            var dir = new Vector3(-0.9f, 0f, -0.4f);
            if (Runner.CrawlTo(Runner.GlobalPosition + dir, LimpSpeed, d)) _limping = false;
        }
        if (_step >= 0 && _step < _queue.Length)
        {
            _lineLeft -= d;
            if (_lineLeft <= 0f) Advance();
            return;
        }
        if (Resolved) { ShowPrompt(false); return; }
        float dist = KidDistance();
        if (dist <= VolumeRadiusM) Entered = true;
        if (Entered && dist > VolumeRadiusM + LeaveHysteresisM) { WalkAway(); return; }
        bool inVolume = Entered && dist <= VolumeRadiusM;
        bool near = dist <= ChoiceRadiusM;
        float armBefore = _arm;
        if (near) _arm += d; else _arm = 0f;
        bool justArmed = armBefore < ArmDelayS && _arm >= ArmDelayS;
        ShowPrompt(inVolume && !Sticky());
        bool spare = Input.IsActionPressed(InputActions.Spare);
        bool finish = Input.IsActionPressed(InputActions.MercyKill);
        if (inVolume && near && !justArmed)
        {
            if (_arm >= ArmDelayS && spare && !_spareWas) TrySpare();
            if (_arm >= ArmDelayS && finish && !_finishWas) TryFinish();
        }
        _spareWas = spare;
        _finishWas = finish;
    }

    public float KidDistance()
    {
        if (_kid == null || !GodotObject.IsInstanceValid(_kid)) return 999f;
        var p = _kid.GlobalPosition;
        return new Vector2(p.X - DownedAt.X, p.Z - DownedAt.Z).Length();
    }

    public bool WitnessClose()
    {
        if (Witness == null || !GodotObject.IsInstanceValid(Witness) || Runner == null) return false;
        var a = Witness.GlobalPosition; var b = Runner.GlobalPosition;
        return new Vector2(a.X - b.X, a.Z - b.Z).Length() <= WitnessRadiusM + 0.001f;
    }

    public static bool Sticky() => StoryFlags.Has(FlagPublic) || StoryFlags.Has(FlagDenied);

    void TrySpare()
    {
        if (Resolved || Sticky() || !WitnessClose()) return;
        var v = PublicSpareLines.Current;
        StoryFlags.Set(FlagPublic);
        StoryFlags.Set(Ledger);
        Choice = "spare";
        Resolved = true;
        var q = new System.Collections.Generic.List<string> { "RUNNER_DOWN", "CLOSE_SPARE", "CARRIED" };
        if (PublicSpareLines.Text(PublicSpareLines.Id(v, "RUNNER_LEAVE")).Length > 0) q.Add("RUNNER_LEAVE");
        Begin(q);
    }

    void TryFinish()
    {
        if (Resolved || Sticky() || !WitnessClose()) return;
        StoryFlags.Set(FlagDenied);
        Choice = "finish";
        Resolved = true;
        Begin(new[] { "RUNNER_DOWN", "DENIED_CLOSE" });
    }

    void WalkAway()
    {
        if (Resolved || Sticky()) return;
        Choice = "walk";
        Resolved = true;
        ShowPrompt(false);
        Subtitle = "";
        if (WitnessClose()) Say(Witness, PublicSpareLines.IgnoreId);
    }

    void Begin(System.Collections.Generic.IReadOnlyList<string> roles)
    {
        _queue = new string[roles.Count];
        for (int i = 0; i < roles.Count; i++) _queue[i] = roles[i];
        _step = -1;
        _lineLeft = 0f;
        ShowPrompt(false);
        Advance();
    }

    void Advance()
    {
        _step++;
        if (_step >= _queue.Length)
        {
            _step = _queue.Length;
            Subtitle = "";
            if (Choice == "spare") _limping = true;
            Paint();
            return;
        }
        var role = _queue[_step];
        var id = role == "IGNORE" ? PublicSpareLines.IgnoreId : PublicSpareLines.Id(PublicSpareLines.Current, role);
        var text = PublicSpareLines.Text(id);
        _lineLeft = LineSeconds;
        Heard.Add(id);
        if (role == "CARRIED")
        {
            Subtitle = text;
            Runner?.Hush();
            Witness?.Hush();
        }
        else if (role is "CLOSE_SPARE" or "DENIED_CLOSE")
        {
            Subtitle = "";
            Witness?.Say(text, LineSeconds);
        }
        else
        {
            Subtitle = "";
            Runner?.Say(text, LineSeconds);
        }
        Paint();
    }

    void Say(FestivalNpc who, string id)
    {
        var text = PublicSpareLines.Text(id);
        who?.Say(text, LineSeconds);
        Heard.Add(id);
    }

    void ShowPrompt(bool on)
    {
        PromptText = on ? $"{_spareLabel}\n{_finishLabel}\nWalk away" : "";
        if (_choices != null && GodotObject.IsInstanceValid(_choices)) _choices.Visible = on;
        HideDebugSigns(on);
        if (_hint != null && GodotObject.IsInstanceValid(_hint)) _hint.Visible = on;
        Paint();
    }

    void Paint()
    {
        if (_ui == null || !GodotObject.IsInstanceValid(_ui)) return;
        bool hint = _hintUi != null && GodotObject.IsInstanceValid(_hintUi);
        if (!string.IsNullOrEmpty(Subtitle))
        {
            _ui.Text = Subtitle; _ui.Visible = true;
            if (hint) _hintUi.Visible = false;
            return;
        }
        bool on = PromptText.Length > 0;
        _ui.Text = on ? _spareLabel + "\n" + _finishLabel : "";
        _ui.Visible = on;
        if (hint) { _hintUi.Text = "Walk away"; _hintUi.Visible = on; }
    }

    readonly System.Collections.Generic.List<Label3D> _hiddenSigns = new();
    public int HiddenSigns => _hiddenSigns.Count;

    /// <summary>While the prompt is up, hide the debug Checkpoint_* signs so they never sit under it. Restored when it closes.</summary>
    void HideDebugSigns(bool hide)
    {
        if (!hide)
        {
            foreach (var l in _hiddenSigns) if (GodotObject.IsInstanceValid(l)) l.Visible = true;
            _hiddenSigns.Clear();
            return;
        }
        if (!Remiris.Shared.Constants.SpareHidesCheckpointSigns || _hiddenSigns.Count > 0 || !IsInsideTree()) return;
        var scene = GetTree().CurrentScene;
        var signs = scene?.GetNodeOrNull("Signs") ?? scene?.FindChild("Signs", true, false);
        if (signs == null) return;
        foreach (var c in signs.GetChildren())
            if (c is Label3D l && l.Visible && c.Name.ToString().StartsWith("Checkpoint_"))
            {
                l.Visible = false;
                _hiddenSigns.Add(l);
            }
    }

    public override void _ExitTree() => HideDebugSigns(false);

    public static void EnsureInputs()
    {
        Bind(InputActions.Spare, Key.Y);
        Bind(InputActions.MercyKill, Key.K);
    }

    static void Bind(string action, Key key)
    {
        if (!InputMap.HasAction(action)) InputMap.AddAction(action);
        foreach (var e in InputMap.ActionGetEvents(action))
            if (e is InputEventKey k && k.PhysicalKeycode == key) return;
        InputMap.ActionAddEvent(action, new InputEventKey { PhysicalKeycode = key, Keycode = key });
    }
}
