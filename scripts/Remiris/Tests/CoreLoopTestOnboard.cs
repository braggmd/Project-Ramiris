using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Field;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Tests;

/// <summary>The story thread's combat onboarding v2 (data/text/combat_onboarding.json, move_list.json): glyph chips on
/// the cards, the new card hooks, the MOVES page and its gates. Tag: onboard.</summary>
public partial class CoreLoopTest
{
    async Task OnboardTests()
    {
        ReleaseAll();
        var home = new Vector3(30f, 0.05f, -55f);
        await Place(home, 0f, 6);
        P.Health.SetCurrent(P.Health.MaxHealth);
        P.Health.GodMode = true;
        var forceWas = InputDevice.Force;

        // ---- the data: every input on every card and move row is a real action once hand tokens resolve
        using var f = FileAccess.Open("res://data/text/combat_onboarding.json", FileAccess.ModeFlags.Read);
        using var doc = JsonDocument.Parse(f.GetAsText());
        var cards = doc.RootElement.GetProperty("prompts").EnumerateArray().ToList();
        int hooks = cards.Count(c => c.TryGetProperty("hook", out _));
        MoveList.Ensure();
        var allInputs = CombatPrompts.Text.Keys.SelectMany(CombatPrompts.InputsOf).Concat(MoveList.Rows.SelectMany(r => r.Inputs))
            .SelectMany(i => i.Split('+')).Select(t => CombatPrompts.Resolve(P, t.Trim())).Distinct().ToList();
        var bad = allInputs.Where(a => !InputMap.HasAction(a)).ToList();
        var sectionsMissing = MoveList.Rows.Where(r => MoveList.Sections.All(s => s.Id != r.Section)).Select(r => r.Id).ToList();
        Check(cards.Count == 52 && hooks == 17 && CombatPrompts.Text.Count == 52 && bad.Count == 0 && MoveList.Rows.Count == 64 && sectionsMissing.Count == 0,
            "onboard v2 data: 52 cards (17 with hooks; 12/09 adds the talk ring's tp_focus_ring, 12/30 the own-cast card) and 64 move rows; every input is a real action once hand:weapon / hand:power resolve",
            $"cards={cards.Count} hooks={hooks} loaded={CombatPrompts.Text.Count} rows={MoveList.Rows.Count} bad={string.Join(",", bad)} noSection={string.Join(",", sectionsMissing)}", "onboard");

        // ---- hand tokens follow what each hand holds; glyphs follow the device
        bool lw = P.HandHasWeapon(Hand.Left), rw = P.HandHasWeapon(Hand.Right);
        string wpn = CombatPrompts.Resolve(P, "hand:weapon"), pow = CombatPrompts.Resolve(P, "hand:power");
        bool hands = wpn != pow && (rw && !lw ? wpn == InputActions.HandRight : wpn == InputActions.HandLeft);
        InputDevice.Force = InputDevice.Kind.Keyboard;
        var kb = CombatPrompts.Glyphs(P, new[] { "Dodge+hand:weapon" });
        InputDevice.Force = InputDevice.Kind.Xbox;
        var pad = CombatPrompts.Glyphs(P, new[] { "Dodge+hand:weapon" });
        bool glyphs = kb.Count == 3 && kb[1] == "+" && kb[0].Length > 0 && kb[2].Length > 0 && !kb[0].StartsWith("xbox")
            && pad.Count == 3 && pad[0].StartsWith("xbox_") && pad[2].StartsWith("xbox_");
        Check(hands && glyphs && CombatPrompts.ChipText("mouse_left") == "LMB" && CombatPrompts.ChipText("xbox_rb") == "RB",
            "onboard hand:weapon / hand:power resolve by what each hand holds; 'A+B' chords draw as glyph + glyph for the device in use",
            $"weapon={wpn} power={pow} kb={string.Join(" ", kb)} pad={string.Join(" ", pad)}", "onboard");

        // ---- a card shows its glyph chips left of the text; a foe's hit fires the dodge card
        var watch = P.GetNodeOrNull<CombatPromptWatch>("CombatPromptWatch");
        bool mutedWas = CombatPrompts.Muted; CombatPrompts.Muted = false;
        StoryFlags.ClearPrefix("prompt.");
        await Frames(Mathf.CeilToInt(Constants.PromptCardSeconds * 60f) + 5);   // let any card on screen go
        var foe = EnemyAI.Spawn(_main, "cultist", home + new Vector3(0f, 0f, -12f), Mathf.Pi);
        await Frames(3);
        foe.Freeze_(true); foe.Target = null;
        StoryFlags.ClearPrefix("prompt.");
        foreach (var k in CombatPrompts.Text.Keys.Except(new[] { "tp_dodge" })) StoryFlags.Set("prompt." + k);   // only the cards under test may show (onboarding v2 adds cards a live foe also fires)
        watch?.ClearCards();
        P.Health.GodMode = false;
        P.Health.Damage(1f, foe);
        P.Health.GodMode = true;
        await Frames(3);
        string chips = watch?.ChipLine ?? "", text = watch?.CardText ?? "";
        Check(watch != null && CombatPrompts.Seen("tp_dodge") && text == CombatPrompts.Text["tp_dodge"] && chips == "B",
            "onboard A foe's first hit shows the dodge card, its glyph drawn beside the text",
            $"seen={CombatPrompts.Seen("tp_dodge")} chips='{chips}' text='{text}'", "onboard");
        foe.QueueFree();
        InputDevice.Force = forceWas;
        CombatPrompts.Muted = mutedWas;

        // ---- the MOVES page: gated rows show once their gate is met
        StoryFlags.ClearPrefix("moves."); StoryFlags.ClearPrefix("tandem.seen.");
        var coopRows = MoveList.Rows.Where(r => r.Gate == "co-op, seen once").ToList();
        var unnamed = coopRows.Where(r => MoveList.TandemName(r).Length == 0).Select(r => r.Id).ToList();
        var slash = MoveList.Rows.First(r => r.Id == "ml_str_slash");
        var steam = MoveList.Rows.First(r => r.Id == "ml_tandem_steam_crack");
        bool equippedSlash = P.Inventory?.EquippedWeapon?.Def.Class == Remiris.Items.WeaponClass.Slash;
        bool closed = (equippedSlash || !MoveList.Open(slash, P)) && !MoveList.Open(steam, P) && !MoveList.Open(MoveList.Rows.First(r => r.Id == "ml_tandem"), P);
        var (c0, body0) = MoveList.Page(P);
        StoryFlags.Set("moves.held.slash"); StoryFlags.Set("moves.coop"); StoryFlags.Set("tandem.seen.steam_crack");
        bool open = MoveList.Open(slash, P) && MoveList.Open(steam, P);
        var (c1, body1) = MoveList.Page(P);
        bool page = body0.Contains("Moving and guarding") && !body0.Contains("Tandem arts") && body1.Contains("Tandem arts") && body1.Contains("Steam crack")
            && !body1.Contains("Ice anchor") && !body1.Contains("DodgeIFrames");
        Check(coopRows.Count == 28 && unnamed.Count == 0 && closed && open && page && Remiris.UI.FieldBookPage.TabNames[^1] == "MOVES",
            "onboard MOVES page: rows gate on weapon family, co-op and each Tandem art seen; the build notes never show",
            $"coopRows={coopRows.Count} unnamed={string.Join(",", unnamed)} closed={closed} open={open} page={page} before='{c0}' after='{c1}'", "onboard");
        StoryFlags.ClearPrefix("moves."); StoryFlags.ClearPrefix("tandem.seen.");
        P.Health.GodMode = false;
    }
}
