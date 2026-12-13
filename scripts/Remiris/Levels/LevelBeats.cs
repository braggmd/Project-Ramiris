using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.Story;

namespace Remiris.Levels;

/// <summary>Story beats inside a level, played once each (flag scene.&lt;id&gt;, like Campaign.Scene). A talk with no choices
/// plays as a run of lines posted one after another while the player keeps moving (room narration must never stop a
/// fight); a talk with a choice opens the story card (TalkCard, style B / C). [DRAFT - Claude], used by the Stormheart
/// kit and the Linesman fight; any kit can own one.</summary>
public partial class LevelBeats : Node
{
    /// <summary>Tests switch talks off or on. Off: Play still marks the beat as played.</summary>
    public static bool Enabled = true;
    public Func<Remiris.Player.PlayerController> Player = () => null;
    public float LineSeconds = 2.6f;
    /// <summary>Beats played, in order (tests and the playtest log).</summary>
    public readonly List<string> Played = new();
    public TalkCard Card { get; private set; }
    public string LastLine { get; private set; } = "";
    readonly Queue<string> _lines = new();
    float _t;
    StoryUi _ui;
    HashSet<string> _ids;

    public override void _Ready() => Card = new TalkCard(Ui);

    StoryUi Ui()
    {
        if (Campaign.Instance != null && IsInstanceValid(Campaign.Instance) && Campaign.Instance.Ui != null) return Campaign.Instance.Ui;
        if (_ui == null) { _ui = new StoryUi { Name = "BeatsUi" }; AddChild(_ui); }
        return _ui;
    }

    public bool Has(string id) => (_ids ??= new HashSet<string>(Dialogue.Ids())).Contains(id);
    public static bool Seen(string id) => StoryFlags.Has("scene." + id);

    /// <summary>Play beat <paramref name="id"/> once. False when it already played, its file is missing, or a file-level
    /// need is unmet.</summary>
    public bool Play(string id, string speakerAs = "")
    {
        if (Seen(id) || !Has(id)) return false;
        var errs = new List<string>();
        var data = Dialogue.Load(id, errs);
        if (data == null || errs.Count > 0 || !data.Ready) return false;
        StoryFlags.Set("scene." + id);
        Played.Add(id);
        Remiris.Playtest.PlaytestLog.Ev("beat", ("id", id));
        if (!Enabled) return true;
        bool choice = data.Nodes.Values.Any(n => n.Options.Count > 1);
        if (choice && Card != null && !Card.Running) { Card.Start(id, speakerAs); return true; }
        // straight run: walk start -> next, posting each line
        var s = new Dialogue.Session(data);
        for (int n = 0; n < 40 && s.Current != null && !s.Done; n++)
        {
            string who = s.Who == "Narration" ? "" : (n == 0 && speakerAs != "" ? speakerAs : s.Who) + ": ";
            foreach (var piece in Dialogue.Sentences(s.Line)) _lines.Enqueue(who + piece);   // 12/13: paragraphs post in pieces
            s.Choose(0);
        }
        if (_t <= 0f) _t = 0.01f;
        return true;
    }

    public override void _Process(double delta)
    {
        Card?.Tick();
        if (_lines.Count == 0) return;
        _t -= (float)delta;
        if (_t > 0f) return;
        LastLine = _lines.Dequeue();
        Player()?.Post(LastLine);
        _t = LineSeconds;
    }

    /// <summary>Tests: post every queued line now.</summary>
    public void Flush() { while (_lines.Count > 0) { LastLine = _lines.Dequeue(); Player()?.Post(LastLine); } }
}
