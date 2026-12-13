using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.Player;
using Remiris.Story;

namespace Remiris.Levels;

/// <summary>v9.0 M5: Edda Lorn at the Hoarfrost doorway (hoar_guide, object hg_edda, talk hoar_guide).
/// Walk up to her (or press Use near her): a card grants Hoarfrost (sets power.hoarfrost), then her talk runs from
/// data/dialogue (a1_frost_guide, the frozen guide's promise). "Give it here" puts her lantern in the player's hand and
/// sets the promise; "I need both hands" leaves it on its hook. When the lantern is set in the niche at the bottom and the
/// Keeper is down, she thaws and walks out (sets hoar_guide_thawed), as the file's Keeper flow says.
/// The grant card's words are a placeholder ([DRAFT]); Luna owns the final wording. With a Campaign running, its own
/// story card is used, so the talk looks like every other talk.</summary>
public partial class EddaScene : Node3D
{
    public HoarfrostKit Kit;
    Blockout Level => Kit.Level;
    PlayerController P => Kit.Level.Player;
    public const string TalkId = "a1_frost_guide", GuideName = "Frozen guide";
    public const string GrantFlag = "power.hoarfrost", ThawFlag = "hoar_guide_thawed";
    public static readonly string GrantTitle = "HOARFROST";
    public static readonly string GrantBody = "The cold in the arch reaches for your hands, and stays there. You can call the ice now.";

    public enum State { Frozen, Granting, Talking, Waiting, Thawed }
    public State Now { get; private set; } = State.Frozen;
    public StoryUi Ui { get; private set; }
    public Dialogue.Session Talk { get; private set; }
    public string Path => Talk == null ? "" : string.Join(">", Talk.Path);
    public bool TookLantern { get; private set; }
    public Node3D Body { get; private set; }
    float _near, _walk;
    bool _useWas;
    Vector3 _walkTo;

    public override void _Ready()
    {
        Level.Markers.TryGetValue("hg_edda", out var b);
        Body = b;
        if (StoryFlags.Has(GrantFlag)) Now = State.Waiting;
        if (StoryFlags.Has(ThawFlag)) Now = State.Thawed;
    }

    StoryUi Card()
    {
        if (Campaign.Instance != null && IsInstanceValid(Campaign.Instance) && Campaign.Instance.Ui != null) return Campaign.Instance.Ui;
        if (Ui == null) { Ui = new StoryUi { Name = "EddaUi" }; AddChild(Ui); }
        return Ui;
    }

    void Lock(bool on)
    {
        if (P == null || !IsInstanceValid(P)) return;
        P.CutsceneLock = on;
        if (!OS.GetCmdlineUserArgs().Any(a => a.StartsWith("--tag")) && DisplayServer.GetName() != "headless")
            Input.MouseMode = on ? Input.MouseModeEnum.Visible : Input.MouseModeEnum.Captured;
    }

    /// <summary>Start the scene now (walking up does this; tests call it).</summary>
    public void Begin()
    {
        if (Now != State.Frozen) return;
        Now = State.Granting;
        Lock(true);
        Card().Open(GrantTitle, GrantBody + "\n\n[color=#b08a3a]" + StoryDraft.Tag + "[/color]", new[] { "Continue" });
    }

    public override void _PhysicsProcess(double delta) => Step((float)delta);

    public void Step(float d)
    {
        bool use = InputMap.HasAction(InputActions.Use) && Input.IsActionPressed(InputActions.Use);
        bool pressed = use && !_useWas;
        _useWas = use;
        switch (Now)
        {
            case State.Frozen:
                if (Body == null || P == null || !IsInstanceValid(P)) return;
                float dist = P.GlobalPosition.DistanceTo(Body.GlobalPosition);
                if (dist <= LevelTuning.EddaTalkReach) { _near += d; if (pressed || _near >= LevelTuning.EddaAutoTalk) Begin(); }
                else _near = 0f;
                break;
            case State.Granting:
                if (Card().Choice < 0) return;
                Card().Close();
                StoryFlags.Set(GrantFlag);
                P?.Post("Hoarfrost is yours.");
                OpenTalk();
                break;
            case State.Talking:
                if (Card().Choice < 0) return;
                int pick = Card().Choice;
                Card().Close();
                bool hadOptions = Talk.Options.Count > 0;
                if (hadOptions && Talk.Options[pick].Set.Contains("hoar_lantern_carried")) { TookLantern = true; Kit.GiveLantern(); }
                Talk.Choose(hadOptions ? pick : 0);
                ShowLine();
                break;
            case State.Waiting:
                if (StoryFlags.Has("hoar_lantern_delivered") && StoryFlags.Has("labyrinth.hoarfrost.keeper")) Thaw();
                break;
            case State.Thawed:
                if (Body != null && _walk < LevelTuning.EddaWalkSeconds)
                {
                    _walk += d;
                    var dir = (_walkTo - Body.GlobalPosition) with { Y = 0 };
                    if (dir.Length() > 0.2f) Body.GlobalPosition += dir.Normalized() * Mathf.Min(dir.Length(), 1.3f * d);
                }
                break;
        }
    }

    void OpenTalk()
    {
        var errors = new List<string>();
        var data = Dialogue.Load(TalkId, errors);
        if (data == null || errors.Count > 0)
        {
            foreach (var e in errors) GD.PushWarning("[edda] " + e);
            Now = State.Waiting; Lock(false);
            return;
        }
        Talk = new Dialogue.Session(data, new Dictionary<string, string> { ["speaker"] = GuideName });
        Now = State.Talking;
        ShowLine();
    }

    void ShowLine()
    {
        if (Talk.Done) { Now = State.Waiting; Lock(false); return; }
        var beat = Talk.TakeBeat();   // dialogue overhaul (12/13): the beat on one card
        var opts = Talk.Options;
        var who = Talk.Who;   // story lane 12/10: she stays the frozen guide until she gives her name outside (hf_edda)
        Card().Open(who == "Narration" ? "" : who, StoryUi.BeatText(beat, who) + (Talk.Data.Draft ? "\n\n[color=#b08a3a]" + StoryDraft.Tag + "[/color]" : ""),
            opts.Count == 0 ? new[] { "Continue" } : opts.Select(StoryUi.ReplyText).ToArray());
    }

    /// <summary>The lantern is home and the Keeper is down: Edda thaws and walks out the way the player came.</summary>
    public void Thaw()
    {
        if (Now == State.Thawed) return;
        Now = State.Thawed;
        StoryFlags.Set(ThawFlag);
        if (Body?.GetNodeOrNull<CsgBox3D>("Shape") is { } s) s.Material = new StandardMaterial3D { AlbedoColor = new Color("#D9B48A") };
        if (Body?.GetNodeOrNull<CsgBox3D>("Shape") is { } col) col.UseCollision = false;
        var room = Level.Data.RoomById("hoar_guide");
        _walkTo = room != null ? Level.World(room, new Vector3(0, 0, -2f)) : Body?.GlobalPosition ?? Vector3.Zero;
        P?.Post("Somewhere above, the ice in the arch gives way.");
    }
}
