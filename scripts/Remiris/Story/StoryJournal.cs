using System.Linq;
using System.Text;
using Godot;
using Remiris.Core;

namespace Remiris.Story;

/// <summary>
/// J opens the journal while the campaign runs: the chapter list (done, current, ahead), the six-face priest-hunt board
/// (offload §6: "the leader hunt is a visible six-face journal track"), the King's Trials and Field Grammar.
/// Keyboard J only for now (no pad binding: a new action needs Oriid's say on PadMap). Chapter titles are [DRAFT - Claude].
/// </summary>
public partial class StoryJournal : CanvasLayer
{
    public Campaign Owner;
    public bool IsOpen => _panel != null && _panel.Visible;
    public string Text => _text?.Text ?? "";
    PanelContainer _panel;
    RichTextLabel _text;

    public static readonly (string Id, string Title)[] Chapters =
    {
        ("lockdown", "Lockdown, Day 1"), ("1.1", "Q01 The Morning After"), ("1.2", "Threads of Power"), ("1.3", "The Second Cascade"),
        ("2.1", "Pens on the Crane Line"), ("2.2", "The Assault"), ("3", "The Open Board"), ("4", "The Seal Clock"),
        ("5", "The Celestial Door"), ("end", "Ending"),
    };

    public override void _Ready()
    {
        Layer = 43;
        _panel = new PanelContainer { Visible = false };
        var box = new StyleBoxFlat { BgColor = new Color(0.09f, 0.08f, 0.07f, 0.96f), BorderColor = new Color("#C9A44A") };
        box.SetBorderWidthAll(2); box.SetContentMarginAll(22); box.SetCornerRadiusAll(6);
        _panel.AddThemeStyleboxOverride("panel", box);
        _panel.SetAnchorsPreset(Control.LayoutPreset.Center);
        _panel.OffsetLeft = -420; _panel.OffsetRight = 420; _panel.OffsetTop = -300; _panel.OffsetBottom = 300;
        AddChild(_panel);
        _text = new RichTextLabel { BbcodeEnabled = true, FitContent = false, ScrollActive = true, CustomMinimumSize = new Vector2(780, 540) };
        _text.AddThemeFontSizeOverride("normal_font_size", 17);
        _text.AddThemeFontSizeOverride("bold_font_size", 19);
        _panel.AddChild(_text);
    }

    public void Toggle() { if (IsOpen) Close(); else Open(); }

    public void Open()
    {
        _text.Text = Build(Owner?.Chapter ?? "");
        _panel.Visible = true;
        Input.MouseMode = Input.MouseModeEnum.Visible;
    }

    public void Close()
    {
        _panel.Visible = false;
        if (Owner != null && !(Owner.Ui?.CardOpen ?? false)) Input.MouseMode = DisplayServer.GetName() == "headless" ? Input.MouseModeEnum.Visible : Input.MouseModeEnum.Captured;
    }

    /// <summary>Ch1-2 slice pass (12/13): in the quest campaign the Cult's leaders (Cassius by name) stay off the page until
    /// Chapter 3 or until one of them has fallen or fled; the old chapter code always showed them.</summary>
    public static bool FacesKnown(bool questCampaign) => !questCampaign
        || StoryChapters.Current is not (StoryChapters.Before or "1" or "2")
        || StoryDraft.Priests.Any(p => StoryFlags.Has(Campaign.FlagPriestDead + p.Id) || StoryFlags.Has(Campaign.FlagPriestSpared + p.Id));

    public static string Build(string current) => Build(current, Remiris.Systems.QuestCampaign.Enabled);

    /// <summary>The page; questCampaign picks the quest campaign's chapter list (tests pass it without starting a route).</summary>
    public static string Build(string current, bool questCampaign)
    {
        var sb = new StringBuilder();
        sb.Append("[b]JOURNAL[/b]   [color=#b08a3a]" + StoryDraft.Tag + "[/color]   (J to close)\n" + (Remiris.World.Weather.Active ? Remiris.World.CityClock.Label + ", " + Remiris.World.Weather.Label + "\n" : "") + "\n[b]Story[/b]\n");
        if (Remiris.Systems.QuestCampaign.Enabled)
        {   // the quest campaign: the player's own entries for the quests walked so far (data/text/journal*.json)
            foreach (var q in Remiris.Systems.QuestCampaign.Route?.Quests ?? System.Array.Empty<string>())
            {
                string state = QuestLog.State(q);
                bool now = q == Remiris.Systems.QuestCampaign.Current;
                if (!now && state != "done") continue;
                var entry = QuestText.For(q);
                sb.Append($" {(now ? "[color=#ffd27a]>[/color]" : "[color=#7fbf7f]x[/color]")}  {(now ? "[b]" : "")}{entry?.Title ?? q}{(now ? "[/b]" : "")}\n");
                if (now) sb.Append("      " + QuestText.Goal(q) + "\n");
                foreach (var line in QuestText.Lines(q)) sb.Append("      [i]" + line + "[/i]\n");
            }
        }
        var side = Remiris.Systems.QuestTracker.Trackable().Where(id => id != Remiris.Systems.QuestCampaign.Current).ToList();
        if (side.Count > 0)
        {   // quest structure (12/04): side, companion and hunt quests under way; T picks the one the HUD follows
            string tracked = Remiris.Systems.QuestTracker.Tracked;
            sb.Append("\n[b]Under way[/b]  (T to track)\n");
            foreach (var id in side)
            {
                var q = QuestLog.All[id];
                string fight = Remiris.Systems.QuestRewards.HasFight(q) ? "  [color=#c06050]fight[/color]" : "";
                sb.Append($" {(id == tracked ? "[color=#ffd27a]*[/color]" : " ")}  {QuestText.For(id)?.Title ?? q.Title}  [color=#888888]{q.Kind.Replace('_', ' ')}[/color]{fight}\n");
                if (id == tracked) sb.Append("      " + Remiris.Systems.QuestTracker.Objective() + "\n");
            }
        }
        if (questCampaign)
        {   // Ch1-2 slice pass (12/13): the quest campaign names its chapters as the player knows them (Before, Chapter 1 to 5, After);
            // the old chapter code's list (Q-numbers, "Lockdown, Day 1") and its 51-quest board stay out of this page
            var ids = StoryChapters.Ids.ToList();
            int now = ids.IndexOf(StoryChapters.Current);
            sb.Append("\n[b]Chapters[/b]\n");
            for (int i = 0; i < ids.Count; i++)
            {
                string label = ids[i] is StoryChapters.Before or StoryChapters.After ? StoryChapters.Title(ids[i]) : StoryChapters.Label(ids[i]);
                if (i > now) break;   // what is ahead stays unnamed
                sb.Append($" {(i == now ? "[color=#ffd27a]>[/color]" : "[color=#7fbf7f]x[/color]")}  {(i == now ? "[b]" + label + "[/b]" : label)}\n");
            }
        }
        int cur = questCampaign ? -2 : System.Array.FindIndex(Chapters, c => c.Id == current);
        for (int i = 0; i < Chapters.Length && cur != -2; i++)
        {
            var (id, title) = Chapters[i];
            bool done = StoryFlags.Has(Campaign.FlagChapter + id) && i < cur || cur < 0 && StoryFlags.Has(Campaign.FlagChapter + id);
            string mark = i == cur ? "[color=#ffd27a]>[/color]" : done ? "[color=#7fbf7f]x[/color]" : " ";
            sb.Append($" {mark}  {(i == cur ? "[b]" + title + "[/b]" : title)}\n");
        }
        if (Remiris.AI.StuckHints.Sketch != "") sb.Append("\n[i]" + Remiris.AI.StuckHints.Sketch + "[/i]\n");
        var quests = Quests.Visible(current).Where(_ => !questCampaign).ToList();
        if (quests.Count > 0)
        {
            sb.Append("\n[b]Quests[/b]\n");
            foreach (var (q, st) in quests)
                sb.Append($"  {(st == Quests.State.Done ? "[color=#7fbf7f]x[/color]" : "[color=#ffd27a]>[/color]")}  {Quests.Label(q)}  [color=#888888]{q.Track}[/color]\n");
        }
        if (FacesKnown(questCampaign))
        {
            sb.Append("\n[b]Six Faces[/b]  (priests down " + Campaign.PriestsDown() + "/" + Campaign.PriestCount + ")\n");
            foreach (var p in StoryDraft.Priests.Where(x => x.Id != "cassius"))
            {
                string st = StoryFlags.Has(Campaign.FlagPriestDead + p.Id) ? "[color=#e07070]DOWN[/color]"
                    : StoryFlags.Has(Campaign.FlagPriestSpared + p.Id) ? "[color=#d0b070]GOT AWAY[/color]" : "at large";
                sb.Append($"  {p.Name}, {p.Post}  -  {st}\n");
            }
            sb.Append("  Cassius Thorne, the Archon  -  " + (StoryFlags.Has(Campaign.FlagPriestDead + "cassius") ? "[color=#e07070]DOWN[/color]" : "waiting at the last door") + "\n");
        }
        WorldState.Hook();
        if (Companion.JournalLine.Length > 0) sb.Append("\n[b]Companion[/b]  [color=#b08a3a]" + StoryDraft.Tag + "[/color]\n  " + Companion.JournalLine + "\n");
        // 12/13 (Oriid's card): the six hidden meters fold into three the player can feel
        sb.Append("\n[b]Where you stand[/b]\n" + string.Join("\n", Remiris.Systems.Meters.Lines().Select(x => "  " + x)) + "\n");
        var streets = Remiris.Systems.Deeds.Lines().ToList();   // 12/30: what the districts remember
        if (streets.Count > 0) sb.Append("\n[b]What the streets say[/b]\n" + string.Join("\n", streets.Select(x => "  " + x)) + "\n");
        var work = Remiris.Systems.DistrictPosts.Lines().ToList();   // 12/30: rebuilt districts at work
        if (work.Count > 0) sb.Append("\n[b]Your streets at work[/b]\n" + string.Join("\n", work.Select(x => "  " + x)) + "\n");
        var night = Remiris.Systems.NightRules.Lines().ToList();   // 12/30: the rules of the night, once met
        if (night.Count > 0) sb.Append("\n[b]The streets at night[/b]\n" + string.Join("\n", night.Select(x => "  " + x)) + "\n");
        var recs = Records.All.ToList();
        if (recs.Count > 0)
        {
            sb.Append("\n[b]What you did[/b]\n");
            foreach (var r in recs) sb.Append("  " + Records.Line(r) + "\n");
        }
        sb.Append("\n[b]King's Trials[/b]  (" + Campaign.TrialsDone() + "/7)\n");
        for (int i = 0; i < StoryDraft.Trials.Length; i++)
            sb.Append($"  {(StoryFlags.Has(Campaign.FlagTrial + i) ? "[color=#f2c94c]crown[/color]" : "sealed")}  {StoryDraft.Trials[i]}\n");
        sb.Append("\n[b]Labyrinths[/b]  (" + Labyrinths.ClearedCount + "/7)  [color=#b08a3a]" + StoryDraft.Tag + "[/color]\n" + string.Join("\n", Labyrinths.Lines().Select(x => "  " + x)) + "\n");
        sb.Append($"\n[b]Field Grammar[/b]  {Campaign.GrammarPct()}%  (the seal at the moon needs {Remiris.Shared.Constants.EndingGrammarNeed}%)\n");
        if (Campaign.GrammarPct() < Remiris.Shared.Constants.EndingGrammarNeed) sb.Append("  Blue sparks on the Ring plaza during the Open Board. Walk into them.\n");   // 12/16 [DRAFT - Claude]
        var aff = Affinity.Lines().ToList();
        if (aff.Count > 0) sb.Append("\n[b]Affinity[/b]  (grows as you cast and land sync strikes)\n" + string.Join("\n", aff.Select(a => "  " + a)) + "\n");
        return sb.ToString();
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (e.IsActionPressed(Remiris.Core.InputActions.Journal) && !e.IsEcho() && Owner != null && !(Owner.Ui?.CardOpen ?? false))
        { Toggle(); GetViewport().SetInputAsHandled(); }
        else if (IsOpen && e is InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: Key.Escape }) { Close(); GetViewport().SetInputAsHandled(); }
        else if (IsOpen && e is InputEventJoypadButton { Pressed: true } jb && jb.ButtonIndex == Remiris.Core.PadMap.MenuBack) { Close(); GetViewport().SetInputAsHandled(); }   // audit 12/16: opened from the pause list, the pad's back closes it
        else if (IsOpen && e is InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: Key.T })
        {   // quest structure (12/04): cycle the tracked quest and redraw
            Remiris.Systems.QuestTracker.Cycle();
            if (_text != null) _text.Text = Build(Owner?.Chapter ?? "");
            GetViewport().SetInputAsHandled();
        }
    }
}
