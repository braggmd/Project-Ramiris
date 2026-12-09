using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Story;
using Remiris.Systems;

namespace Remiris.Tests;

/// <summary>Plan job 8 (12/09): the main cast's talk wheel. Tag: rulings.</summary>
public partial class CoreLoopTest
{
    async Task TalkWheelTests()
    {
        Dialogue.Option O(string text, string heart = "", string tone = "", bool intr = false, string shortText = "")
        {
            var o = new Dialogue.Option { Text = text, Heart = heart, Tone = tone, Interrupt = intr, Short = shortText };
            return o;
        }
        var opts = new List<Dialogue.Option>
        {
            O("Fine. Keep your secrets, then, and I will keep mine."),   // plain
            O("I'm glad you made it out.", heart: "good"),                // kind
            O("Get out of my way.", heart: "evil"),                       // hard
            O("Who told you about the stair?"),                           // investigate
            O("If the gate is shut, the river is the only road.", tone: "reason", shortText: "The river road"),
            O("Grab his arm.", intr: true),                               // interrupt: never on the wheel
        };
        var w = TalkWheel.Arrange(opts);
        TalkWheel.Slot SlotOf(int i) => w.First(s => s.Index == i).Slot;
        bool places = w.Count == 5 && SlotOf(1) == TalkWheel.Slot.RightUp && SlotOf(2) == TalkWheel.Slot.RightDown && SlotOf(0) == TalkWheel.Slot.Right
                      && SlotOf(3) == TalkWheel.Slot.LeftUp && SlotOf(4) == TalkWheel.Slot.Left && w.All(s => s.Index != 5);
        bool shorts = w.First(s => s.Index == 0).Short.EndsWith("...") && w.First(s => s.Index == 4).Short == "The river road" && w.First(s => s.Index == 1).Short == "I'm glad you made it out.";
        var intr = TalkWheel.InterruptOf(opts);
        bool interrupt = intr is { index: 5 } && Mathf.IsEqualApprox(intr.Value.window, TalkWheel.DefaultWindow);
        // two kind options: the second moves to the next free slot on the right
        var two = TalkWheel.Arrange(new List<Dialogue.Option> { O("Thank you.", heart: "good"), O("Bless you.", heart: "good") });
        bool collide = two.Select(s => s.Slot).Distinct().Count() == 2 && two.All(s => s.Slot is TalkWheel.Slot.RightUp or TalkWheel.Slot.Right);
        bool stick = TalkWheel.SlotFor(0.7f, -0.7f) == TalkWheel.Slot.RightUp && TalkWheel.SlotFor(-1f, 0f) == TalkWheel.Slot.Left && TalkWheel.SlotFor(0.1f, 0.1f) == null && TalkWheel.SlotFor(0.6f, 0.8f) == TalkWheel.Slot.RightDown;

        // the wheel on screen: the focused spoke previews the full line; saying a spoke returns its option
        var ui = new Remiris.UI.TalkWheelUi(); AddChild(ui); await Frames(2);
        ui.Open("Kaelin", "\"We can't stay here.\"", w); await Frames(3);
        ui.Spokes[TalkWheel.Slot.RightDown].GrabFocus(); await Frames(2);
        bool preview = ui.Preview.Contains("Get out of my way.") && ui.Spokes[TalkWheel.Slot.LeftDown].Visible == false;
        bool said = ui.Say(TalkWheel.Slot.LeftUp) && ui.Choice == 3;
        ui.Close();
        ui.ShowInterrupt("Grab his arm.", 0.3f);
        bool shown = ui.InterruptOpen; ui.TakeInterrupt();
        bool taken = ui.InterruptTaken && !ui.InterruptOpen;
        ui.ShowInterrupt("Grab his arm.", 0.2f); await Frames(30);
        bool lapsed = !ui.InterruptOpen && !ui.InterruptTaken;
        ui.QueueFree();
        bool parse = DialogueParsesWheelFields();
        Check(places && shorts && interrupt && collide && stick && preview && said && shown && taken && lapsed && parse,
            "rulings job 8: the main cast's wheel puts kind up-right, hard down-right, plain right, questions up-left and reasons left; spokes show a short paraphrase and the focused one previews the full line; an interrupt never sits on the wheel and lapses if not taken in its window",
            $"places={places} shorts={shorts} interrupt={interrupt} collide={collide} stick={stick} preview={preview} said={said} shown={shown} taken={taken} lapsed={lapsed} parse={parse}", "rulings");
    }

    static bool DialogueParsesWheelFields()
    {
        var errs = new List<string>();
        var d = Dialogue.Parse("wheel_test_talk", "{\"id\":\"wheel_test_talk\",\"start\":\"a\",\"nodes\":[{\"id\":\"a\",\"who\":\"Kaelin\",\"line\":\"Go.\",\"options\":[{\"text\":\"Wait!\",\"goto\":\"b\",\"interrupt\":true,\"window\":2},{\"text\":\"Why?\",\"goto\":\"b\",\"tone\":\"investigate\",\"short\":\"Why\"},{\"text\":\"Fine.\",\"goto\":\"b\"}]},{\"id\":\"b\",\"who\":\"Kaelin\",\"line\":\"Now.\"}]}", errs);
        var o = d?.Nodes["a"].Options;
        return errs.Count == 0 && o != null && o[0].Interrupt && Mathf.IsEqualApprox(o[0].Window, 2f) && o[1].Tone == "investigate" && o[1].Short == "Why";
    }
}
