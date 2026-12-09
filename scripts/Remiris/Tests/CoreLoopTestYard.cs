using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Tests;

/// <summary>v9 combat onboarding: Sergeant Holm's yard and the prompt cards. Tag: yard.</summary>
public partial class CoreLoopTest
{
    async Task YardTests()
    {
        ReleaseAll();
        StoryFlags.ClearPrefix("ob."); StoryFlags.ClearPrefix("prompt."); StoryFlags.ClearPrefix("scene.ob_"); StoryFlags.ClearPrefix("campaign.awakened");
        var spot = new Vector3(-60f, 0.05f, -60f);
        await Place(spot, 0f, 10);
        P.Health.SetCurrent(P.Health.MaxHealth);

        // ---- data: the seven yard talks load and every combat prompt card has text
        var errs = new System.Collections.Generic.List<string>();
        bool talks = new[] { "ob_yard_intro", "ob_yard_string", "ob_yard_parry", "ob_yard_break", "ob_yard_finish", "ob_yard_wall", "ob_yard_after" }
            .All(id => Dialogue.Load(id, errs) != null) && errs.Count == 0;
        bool cards = new[] { "tp_string", "tp_parry", "tp_break", "tp_finish", "tp_wall", "tp_grip", "pp_weave", "hp_weave", "vp_weave" }.All(CombatPrompts.Text.ContainsKey)
            && !CombatPrompts.Text.Values.Any(t => t.Contains("combo", System.StringComparison.OrdinalIgnoreCase));
        Check(talks && cards, "yard Holm's seven yard talks load and the combat prompt cards all have text (and say string, never combo)",
            $"talks={talks} errs={string.Join(";", errs)} cards={cards} ({CombatPrompts.Text.Count})", "yard");

        // ---- the yard: Holm calls out when the player comes near, and the lessons run in order
        var c = Campaign.DebugIdle(GetTree().CurrentScene, P);
        StoryFlags.Set("act1.temple.called");   // Stone Day morning: ob_yard_intro's file-level need
        await Frames(3);
        c.DebugYardAt(spot + new Vector3(10f, 0f, 0f));
        await Frames(10);
        bool waits = !c.YardRunning;
        await Place(spot + new Vector3(7f, 0.05f, 0f), Mathf.Pi * 0.5f, 3);
        for (int i = 0; i < 120 && !(c.Ui.CardOpen); i++) await Frame();
        bool called = c.YardRunning && c.Ui.CardOpen && c.Ui.CardBody.Contains("Stone Day");
        async Task Talk(int max = 30) { for (int i = 0; i < max; i++) { if (c.Ui.CardOpen) c.Ui.Choice = 0; await Frames(2); } }
        await Talk();   // "Teach me." and Holm's lines
        bool on = StoryFlags.Has(Campaign.YardOn) && c.YardLesson == "string" && c.YardKnight != null;
        Check(waits && called && on, "yard Holm waits by the gate, calls out when the player comes near, and \"Teach me\" starts the string lesson with a sparring knight",
            $"waits={waits} called={called} on={on} lesson={c.YardLesson}", "yard");

        var k = c.YardKnight;
        if (k == null) return;
        async Task FaceKnight() { var to = k.GlobalPosition - P.GlobalPosition; to.Y = 0f; await Place(k.GlobalPosition - to.Normalized() * 1.3f, Mathf.Atan2(-to.X, -to.Z), 3); P.AimAt(k.GlobalPosition + Vector3.Up); }
        await FaceKnight();
        await RunString(3);
        await Frames(5);
        await Talk();
        bool parryLesson = c.YardLesson == "parry" && c.YardLessons == 1 && CombatPrompts.Seen("tp_string");
        // parry his cut: guard right as it lands
        int par0 = P.Parries;
        for (int i = 0; i < 600 && P.Parries == par0; i++)
        {
            if (k.State == AiState.Windup && k.CurMove != null && k.StateTime >= (k.CurMove.Windup > 0f ? k.CurMove.Windup : k.Def.WindupTime) - 0.12f) P.DebugGuard(true, true);
            await Frame();
        }
        await Frames(5);
        await Talk();
        bool breakLesson = c.YardLesson == "break" && c.YardLessons == 2;
        Check(parryLesson && breakLesson, "yard a full string moves to the parry lesson; the knight swings for real and a parry moves on to the break",
            $"after string: {parryLesson} after parry: {breakLesson} lesson={c.YardLesson} lessons={c.YardLessons} parries={P.Parries - par0}", "yard");

        // break him with the blade. A string in flight can land the crushing blow the moment he breaks, so the finisher
        // lesson can pass in a beat and the yard frees him: read his crushes while he is there (the 12/03 flake)
        int crushes = 0;
        void Note() { if (IsInstanceValid(k)) crushes = Mathf.Max(crushes, k.Crushes); }
        await FaceKnight();
        for (int i = 0; i < 12 && c.YardLesson == "break"; i++) { await RunString(3); Note(); if (IsInstanceValid(k)) k.AddPosture(k.PostureMax * 0.2f, P); }
        bool holmCalled = false;
        for (int i = 0; i < 40 && !holmCalled; i++) { Note(); holmCalled = c.Ui.SubtitleText.Contains("Finish him"); if (!holmCalled) await Frame(); }
        bool finishLesson = c.YardLesson is "finish" or "wall" && StoryFlags.Has("scene.ob_yard_finish") && (holmCalled || crushes >= 1);
        if (c.YardLesson == "finish" && IsInstanceValid(k)) await FaceKnight();
        for (int i = 0; i < 6 && c.YardLesson == "finish" && IsInstanceValid(k); i++) { await RunString(3); Note(); }
        await Frames(5);
        Note();
        bool crushed = crushes >= 1;
        for (int i = 0; i < 120 && c.YardLesson != "wall"; i++) await Frame();
        await Talk();
        Check(finishLesson && crushed && c.YardLesson == "wall" && c.YardPanel != null,
            "yard breaking his guard opens the finisher lesson (Holm calls it over the fight), a finisher crushes him, then the cracked panel",
            $"finish={finishLesson} crushed={crushed} lesson={c.YardLesson} panel={c.YardPanel != null} sub=\"{c.Ui.SubtitleText}\"", "yard");

        // the panel: rebuilt, cracked stone gives way to a heavy blow
        if (c.YardPanel != null) Remiris.World.ElementWorld.Strike(c.YardPanel.GetParent(), 200f, true, P);
        for (int i = 0; i < 60 && c.YardRunning; i++) await Frame();
        bool done = !c.YardRunning && StoryFlags.Has(Campaign.YardDone) && c.YardLessons == 5 && P.HitOverride == null;
        Check(done, "yard the cracked panel comes down to a heavy blow and the yard ends (ob.yard.done), practice-blade rule lifted",
            $"running={c.YardRunning} done={StoryFlags.Has(Campaign.YardDone)} lessons={c.YardLessons} override={P.HitOverride != null}", "yard");
        c.Shutdown();
        await Frames(3);

        // ---- skipped yard: the prompt cards teach in the first fight instead
        var watch = P.GetNodeOrNull<CombatPromptWatch>("CombatPromptWatch");
        watch?.ClearCards();   // a full run leaves earlier cards on the watch; alone, the queue is empty
        StoryFlags.ClearPrefix("prompt.");
        foreach (var cardId in CombatPrompts.Text.Keys.Except(new[] { "tp_string", "tp_parry", "tp_break", "tp_finish" })) StoryFlags.Set("prompt." + cardId);   // only the cards under test may show (onboarding v2 adds cards a live foe also fires)
        await Place(spot + new Vector3(0f, 0.05f, 20f), 0f, 5);
        var foe = EnemyAI.Spawn(_main, "cultist", P.GlobalPosition + new Vector3(0f, 0.05f, -1.6f), 0f);
        foe.PostureOverride = true;   // v10 RAM-12: the break card waits for an elite with a bar; a cultist is fodder
        await Frames(3);
        foe.Target = P; foe.Health.MaxHealth = 3000f; foe.Health.Heal(3000f);
        P.Combat.TryAttack();
        // tp_string is "first swing" and its line is the string sentence (data/text/combat_onboarding.json). Any card text
        // used to pass, including a card left on the watch from an earlier test.
        const string stringLine = "Swing again before the swing ends";
        for (int i = 0; i < 30 && !(CombatPrompts.Seen("tp_string") && (watch?.CardText.StartsWith(stringLine) ?? false)); i++) await Frame();
        bool stringCard = CombatPrompts.Seen("tp_string") && watch != null && watch.CardText.StartsWith(stringLine);
        foe.ForceMoveId = "slash"; foe.Enter(AiState.Windup);
        await Frames(10);
        bool parryCard = CombatPrompts.Seen("tp_parry");
        foe.AddPosture(foe.PostureMax * 2f, P);
        await Frames(10);
        bool breakCards = CombatPrompts.Seen("tp_break") && CombatPrompts.Seen("tp_finish");
        int shown = CombatPrompts.Shown;
        P.Combat.TryAttack();
        await Frames(10);
        bool once = CombatPrompts.Shown == shown;
        float ts = (float)Engine.TimeScale; Engine.TimeScale = 1.0;   // an earlier test's slow-mo must not stretch the card timer (full-suite flake)
        for (int i = 0; i < 2400 && watch != null && watch.CardText != ""; i++) await Frame();   // queued cards play out, then fade
        bool faded = watch != null && watch.CardText == "";
        Check(stringCard && parryCard && breakCards && once && faded,
            "yard without the yard, the first fight teaches by prompt cards: string on the first swing, parry on a windup, break and finish when a guard goes; each once, and they fade",
            $"string={stringCard} parry={parryCard} break={breakCards} once={once} faded={faded} card=\"{watch?.CardText}\" timescale={ts:0.00} last={CombatPrompts.LastId}", "yard");
        foe.QueueFree();
        ReleaseAll();
        await Frames(5);
    }
}
