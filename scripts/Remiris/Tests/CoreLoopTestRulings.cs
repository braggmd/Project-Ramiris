using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Skills;
using Remiris.Story;
using Remiris.Systems;

namespace Remiris.Tests;

public partial class CoreLoopTest
{
    /// <summary>v10 inbox rulings (12/09): the three-stat fold with fruit (RAM-11), the talk ring (RAM-14, RAM-42, RAM-10)
    /// and the coaching reader (RAM-41).</summary>
    async Task RulingsTests()
    {
        var flags0 = StoryFlags.All.ToList(); float xp0 = SoulProgress.Xp;
        var base0 = System.Enum.GetValues<Attr>().ToDictionary(a => a, a => Remiris.Skills.Skills.Attrs.Base[a]);
        var perm0 = System.Enum.GetValues<Attr>().ToDictionary(a => a, a => Remiris.Skills.Skills.Attrs.Permanent[a]);

        // ---- RAM-11: seven attributes folded into three, one point and one fruit a level, old saves get their points back
        Growth.Install();
        var errs = Growth.Validate();
        bool three = System.Enum.GetValues<Attr>().Length == 3 && Growth.PointsPerLevel == 1 && Growth.FruitPerLevel == 1;
        SoulProgress.Restore(Growth.Levels[4]);   // level 5
        foreach (var a in System.Enum.GetValues<Attr>()) { Remiris.Skills.Skills.Attrs.Base[a] = Growth.AttrStart; Remiris.Skills.Skills.Attrs.Permanent[a] = 0; }
        WorldState.Set(Growth.FruitTakenKey, ""); WorldState.Set(Growth.FruitBonusKey, 0);
        bool points = Growth.Unspent == 4 && Growth.FruitFree == 4;
        var oldBase = new Dictionary<string, int> { ["Might"] = 18, ["Presence"] = 14 };
        var oldPerm = new Dictionary<string, int> { ["Attunement"] = 2, ["Willpower"] = 3, ["Agility"] = 1 };
        AttrFold.Restore(Remiris.Skills.Skills.Attrs, oldBase, oldPerm);
        bool folded = Remiris.Skills.Skills.Attrs.Base.Values.All(v => v == Growth.AttrStart) && Growth.Unspent == 4
                      && Remiris.Skills.Skills.Attrs.Permanent[Attr.Magical] == 3 && Remiris.Skills.Skills.Attrs.Permanent[Attr.Physical] == 1;
        AttrFold.Restore(Remiris.Skills.Skills.Attrs, new Dictionary<string, int> { ["Physical"] = 13 }, null);
        bool kept = Remiris.Skills.Skills.Attrs.Base[Attr.Physical] == 13 && Growth.Unspent == 1;
        bool gates = Remiris.Skills.Skills.Defs.All(d => d.Needs.Keys.All(k => System.Enum.IsDefined(k)))
                     && Remiris.Skills.Skills.Def(Remiris.Skills.Skills.TightGrip).MainStat == Attr.Physical && Remiris.Skills.Skills.Def("ignite").MainStat == Attr.Magical;
        Check(errs.Count == 0 && three && points && folded && kept && gates,
            "rulings RAM-11: the seven attributes fold into Physical, Magical and Intelligence; each Soul Level gives one point and one fruit; a save naming the old seven comes back with its points free (merges go to their side); skill gates read the three",
            $"errs=[{string.Join("; ", errs.Take(3))}] three={three} points={points} (unspent {Growth.Unspent}, fruit {Growth.FruitFree}) folded={folded} kept={kept} gates={gates}", "rulings");

        // ---- RAM-14 / RAM-42: tiers, offers, Ask from the talk file, the shove rule, mood
        var ringErrs = TalkRing.Validate();
        // Oriid's numbering (12/13): 1 crowd, 2 mid, 3 main cast
        bool tiers = TalkRing.TierOf("Saiya") == 3 && TalkRing.TierOf("Aldric Sterling") == 3 && TalkRing.TierOf("Dace") == 2 && TalkRing.TierOf("Tam") == 1
                     && TalkRing.TierOf("Scholar") == 2 && TalkRing.Offers(1).Length == 2 && TalkRing.Offers(2).Contains(TalkRing.Pick.Ask) && TalkRing.Offers(3).Contains(TalkRing.Pick.Talk);
        var ask = TalkRing.AskOf("ring_dace");
        string answer = ask.Count > 0 ? TalkRing.Answer("ring_dace", ask[0]) : "";
        bool asks = ask.Count == 2 && !ask.Any(q => q.Text.StartsWith("Keep well")) && answer.StartsWith("Dace:");
        StoryFlags.ClearPrefix(WorldState.ValuePrefix + "talk.");
        string greet = TalkRing.Greet("Tam", TalkRing.KindOf("street sweeper"));
        var r1 = TalkRing.Antagonise("Tam", "labourer", Vector3.Zero, _ => true);
        var r2 = TalkRing.Antagonise("Tam", "labourer", Vector3.Zero, _ => true);
        var r3 = TalkRing.Antagonise("Tam", "labourer", Vector3.Zero, _ => true);
        bool rude = greet.StartsWith("Tam: \"") && r1.Line.StartsWith("Tam:") && r1.Reaction == "walk_off" && r3.Reaction == "shove"
                    && WorldState.GetInt(TalkRing.RudeCountKey) == 3 && TalkRing.Mood("Tam", 0) == -2;
        bool law = !r1.Crime;   // the first of the day is free; later ones need a Law in the scene to write disorder up
        Check(ringErrs.Count == 0 && tiers && asks && rude && law,
            "rulings RAM-14/42: the talk ring gives ordinary people Greet and Antagonise, secondary people Ask (their talk file's questions, not the goodbye), the main cast Talk; antagonising runs the shove rule (first one free) and people remember it",
            $"errs=[{string.Join("; ", ringErrs.Take(3))}] tiers={tiers} asks={asks} ({ask.Count}: {answer}) rude={rude} ({r1.Reaction}/{r3.Reaction}, mood {TalkRing.Mood("Tam", 0)}) law={law}", "rulings");

        // the ring holds the triggers: focus held with someone in reach, a trigger press does not swing
        P.Inventory.LoadDebugKit(); await Frames(2);
        P.Stamina.Refill();
        int swings0 = P.Combat.SwingsStarted;
        TalkRing.FocusOverride = true;
        Input.ActionPress(InputActions.HandLeft); Input.ActionPress(InputActions.HandRight);
        bool open = false;
        for (int i = 0; i < 20; i++) { P.MarkTalkTarget(); open |= P.TalkRingOpen; await Frame(); }
        Input.ActionRelease(InputActions.HandLeft); Input.ActionRelease(InputActions.HandRight);
        for (int i = 0; i < 3; i++) { P.MarkTalkTarget(); await Frame(); }
        bool noSwing = P.Combat.SwingsStarted == swings0;
        TalkRing.ForcePick = TalkRing.Pick.Talk;
        bool talk = Remiris.UI.TalkInput.JustPressed(P);
        TalkRing.FocusOverride = false;
        bool r1Free = !Remiris.UI.TalkInput.JustPressed(P);   // R1 / block no longer starts a talk
        await Frames(30);
        bool closed = !P.TalkRingOpen;
        TalkRing.FocusOverride = null;
        Check(open && noSwing && talk && r1Free && closed,
            "rulings RAM-14: holding focus on someone in reach opens the ring: the triggers don't swing, A / 4 starts the talk; R1 is block only; letting go closes the ring",
            $"open={open} noSwing={noSwing} (swings {swings0}->{P.Combat.SwingsStarted}) talk={talk} r1Free={r1Free} closed={closed}", "rulings");

        // ---- RAM-41: the coaching reader
        var coachErrs = Coaching.Validate();
        var said = new List<string>(); var out0 = Coaching.Out; Coaching.Out = said.Add;
        bool on0 = GameOptions.Coaching; var mode0 = Remiris.AI.StealthTuning.Mode;
        StoryFlags.ClearPrefix(Coaching.ShownPrefix); StoryFlags.ClearPrefix(WorldState.ValuePrefix + Coaching.FailPrefix);
        GameOptions.Coaching = false;
        bool off = !Coaching.Say("save_bed");
        GameOptions.Coaching = true;
        bool once = Coaching.Say("save_bed") && !Coaching.Say("save_bed") && said.Count == 1 && !said[0].Contains("thought");
        bool speaker = Coaching.Say("work_board") && said[^1].StartsWith("Garran Holt: \"");
        Remiris.AI.StealthTuning.Mode = Remiris.AI.Difficulty.Harsh;
        bool harsh = !Coaching.Failed("throw") && !Coaching.Failed("throw") && !Coaching.Failed("throw");
        StoryFlags.ClearPrefix(WorldState.ValuePrefix + Coaching.FailPrefix);
        Remiris.AI.StealthTuning.Mode = Remiris.AI.Difficulty.Easier;
        bool nudge = !Coaching.Failed("throw") && !Coaching.Failed("throw") && Coaching.Failed("throw") && !Coaching.Failed("throw") && said[^1].StartsWith("Stall keeper:");
        Dialogue.RaiseEnded("pro_ring_lamp");
        var recall = Coaching.Recalled().Select(r => r.Id).ToList();
        bool recalled = recall.Contains("use") && recall.Contains("save_bed") && !recall.Contains("sprint")
                        && Remiris.UI.FieldBookPage.Guide().body.Contains("What you have learned");
        Remiris.AI.StealthTuning.Mode = mode0; GameOptions.Coaching = on0; Coaching.Out = out0;
        Check(coachErrs.Count == 0 && off && once && speaker && harsh && nudge && recalled,
            "rulings RAM-41: coaching lines show once per save from their speaker (or as a thought), not when Coaching is off; the second nudge comes after three fails, never on Harsh; lines a talk already spoke count as taught; the Help guide lists what was learned",
            $"errs=[{string.Join("; ", coachErrs.Take(3))}] off={off} once={once} speaker={speaker} harsh={harsh} nudge={nudge} recalled={recalled} ({string.Join(",", recall)}) said={said.Count}", "rulings");

        // plan job 8 (12/09): health and pool per side
        foreach (var a in System.Enum.GetValues<Attr>()) { Remiris.Skills.Skills.Attrs.Base[a] = Growth.AttrStart; Remiris.Skills.Skills.Attrs.Permanent[a] = 0; }
        await Frames(20);
        float hp0 = P.Health.MaxHealth, pool0 = P.Energy.MaxEnergy;
        P.Health.SetCurrent(hp0 * 0.5f);
        Remiris.Skills.Skills.Attrs.Base[Attr.Physical] = Growth.AttrStart + 10; Remiris.Skills.Skills.Attrs.Base[Attr.Magical] = Growth.AttrStart + 20;
        Remiris.Skills.Skills.Attrs.Base[Attr.Intelligence] = Growth.AttrStart + 100;
        await Frames(20);
        bool hpUp = Mathf.IsEqualApprox(P.Health.MaxHealth, hp0 + 10 * Growth.HealthPerPoint) && Mathf.IsEqualApprox(P.Health.Current / P.Health.MaxHealth, 0.5f);
        bool poolUp = Mathf.IsEqualApprox(P.Energy.MaxEnergy, pool0 * (1f + 20 * Growth.PoolPerPoint));
        bool regenCapped = Mathf.IsEqualApprox(Growth.XpMult, 1f + Growth.XpCap);
        foreach (var a in System.Enum.GetValues<Attr>()) Remiris.Skills.Skills.Attrs.Base[a] = Growth.AttrStart;
        await Frames(20);
        bool back = Mathf.IsEqualApprox(P.Health.MaxHealth, hp0) && Mathf.IsEqualApprox(P.Energy.MaxEnergy, pool0);
        P.Health.Heal(P.Health.MaxHealth);
        Check(hpUp && poolUp && regenCapped && back,
            "rulings job 8: Physical raises seat 1's health max (keeping the fraction left), Magical deepens the Ramiri pool, Intelligence speeds skill XP up to its cap; points taken back return both",
            $"hp {hp0}->{P.Health.MaxHealth} up={hpUp} pool {pool0} up={poolUp} xp={Growth.XpMult} capped={regenCapped} back={back}", "rulings");

        // plan job 8 (12/09): the fruit tree
        var treeErrs = FruitTree.Validate();
        string taken0 = WorldState.Get(Growth.FruitTakenKey);
        var learned0 = Remiris.Skills.Skills.Of(Remiris.Skills.Skills.LooseGrip).Learned; float lgXp0 = Remiris.Skills.Skills.Of(Remiris.Skills.Skills.LooseGrip).Xp;
        WorldState.Set(Growth.FruitTakenKey, "");
        SoulProgress.Restore(0f);
        bool noFruit = FruitTree.WhyNot("loose_grip.open_hand") != "";
        SoulProgress.Restore(Growth.Levels[3]);   // Soul Level 4: three fruit
        Remiris.Skills.Skills.Learn(Remiris.Skills.Skills.LooseGrip); Remiris.Skills.Skills.Of(Remiris.Skills.Skills.LooseGrip).Xp = Remiris.Shared.Constants.SkillLevelXp[2];
        bool gated = FruitTree.WhyNot("loose_grip.red_thread").StartsWith("Needs");
        float dmg0 = Growth.StatDamageMult(null);
        var skills = P.PauseUi.SkillsUi; P.PauseUi.Open(); await Frames(2); skills.Open(); await Frames(2);
        skills.OpenTree(); await Frames(3);
        var tree = skills.TreeUi;
        bool built = tree != null && tree.Visible && tree.PerkButtons.Count == FruitTree.Perks.Count && tree.PerkButtons.Count >= 40;
        bool took = tree != null && tree.TakePerk("loose_grip.open_hand") && !tree.TakePerk("loose_grip.open_hand") && Growth.FruitFree == 2;
        bool dmgUp = Mathf.IsEqualApprox(Growth.StatDamageMult(null), dmg0);   // 12/29: a perk is a rule now, never a plain damage bonus (tag builds tests the rules)
        Remiris.Skills.Skills.Attrs.Base[Attr.Intelligence] = 12;
        float disc0 = Growth.PresenceDiscount;
        bool price = FruitTree.Take("speech.hard_bargain") && Mathf.IsEqualApprox(Growth.PresenceDiscount, disc0 + 0.2f) && Purse.SellPrice(1000) < Mathf.RoundToInt(1000 * Purse.ShopBuyRate * (Purse.PlaceMult?.Invoke() ?? 1f));
        tree?.Close(); await Frames(2); skills.Close(); P.PauseUi.Close(); await Frames(2);
        WorldState.Set(Growth.RespecKey + Growth.ActNum, 0); Purse.Earn(Growth.RespecPrice, "test");
        bool refund = Growth.Respec(out _) && Growth.FruitTaken.Length == 0 && Growth.FruitFree == 3;
        WorldState.Set(Growth.RespecKey + Growth.ActNum, 0);
        WorldState.Set(Growth.FruitTakenKey, taken0);
        Remiris.Skills.Skills.Of(Remiris.Skills.Skills.LooseGrip).Xp = lgXp0; Remiris.Skills.Skills.Of(Remiris.Skills.Skills.LooseGrip).Learned = learned0;
        Check(treeErrs.Count == 0 && noFruit && gated && built && took && dmgUp && price && refund,
            "rulings job 8: the fruit tree (Physical, Magical, Intelligence) opens perks as a line grows, a fruit takes one once, a taken trade works both ways (Hard Bargain: cheaper to buy, worse to sell) with no plain damage bonus, and the shrine's respec gives the fruit back",
            $"errs=[{string.Join("; ", treeErrs.Take(3))}] noFruit={noFruit} gated={gated} built={built} took={took} dmg={dmgUp} price={price} refund={refund}", "rulings");

        StoryFlags.Load(flags0); SoulProgress.Restore(xp0);
        foreach (var a in System.Enum.GetValues<Attr>()) { Remiris.Skills.Skills.Attrs.Base[a] = base0[a]; Remiris.Skills.Skills.Attrs.Permanent[a] = perm0[a]; }
        await Frames(2);
    }
}
