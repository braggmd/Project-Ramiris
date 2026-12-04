using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Audio;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Story;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>The story thread's companion callouts v2 (18 new events) and field lines. Tag: callouts2.</summary>
public partial class CoreLoopTest
{
    async Task Callouts2Tests()
    {
        ReleaseAll();
        ElementWorld.Reset();
        var home = new Vector3(30f, 0.05f, -55f);
        await Place(home, 0f, 10);
        P.Health.SetCurrent(P.Health.MaxHealth);
        P.Health.GodMode = true;
        StoryFlags.Set(Companion.FlagRecruited);
        StoryFlags.ClearPrefix(Companion.FlagDead); StoryFlags.ClearPrefix(Companion.FlagSoul);
        if (Companion.Instance != null && IsInstanceValid(Companion.Instance)) { Companion.Instance.QueueFree(); await Frames(2); }
        var c = Companion.SpawnBeside(_main, P);
        await Frames(3);
        var cc = c.Combat;
        c.Who = "rhen";
        StoryFlags.ClearPrefix("companion.rhen.payoff");

        // ---- the data: all five have a line for each new event and a field line set
        string[] events = { "tell_amber", "peril_thrust", "peril_sweep", "peril_grab", "warden_challenge", "warden_duel_hold", "warden_falls", "hulk_berserk",
            "hulk_claw", "hulk_shield", "pack_panic", "setup_wet_volt", "setup_frozen_heavy", "setup_dry_fire", "setup_metal_shock", "setup_steam_cover", "oath_weave_ready" };
        using var f = FileAccess.Open("res://data/text/companion_combat.json", FileAccess.ModeFlags.Read);
        using var doc = JsonDocument.Parse(f.GetAsText());
        var missing = new List<string>();
        foreach (var who in doc.RootElement.GetProperty("companions").EnumerateObject())
            foreach (var ev in events)
                if (!who.Value.GetProperty("lines").TryGetProperty(ev, out var ls) || ls.GetArrayLength() == 0) missing.Add(who.Name + ":" + ev);
        bool field = new[] { "saiya", "rhen", "kaelin", "lirael", "wade" }.All(w => CompanionField.Has(w, "region.old_castle") && CompanionField.Has(w, "weather.rain"));
        Check(missing.Count == 0 && field && CompanionField.WeatherId("Blizzard") == "snow" && CompanionField.WeatherId("ChimeStorm") == "chime_storm",
            "callouts2 v2 data: every companion has a line for each new event, and region and weather field lines",
            $"missing={string.Join(",", missing.Take(6))} field={field}", "callouts2");

        double clock = 5000.0;
        CombatBarks.Clock = () => clock;
        void Next() { clock += 60.0; CombatBarks.ResetTimers(); }
        var foes = new List<EnemyAI>();
        EnemyAI Foe(string id, Vector3 off)
        {
            var e = EnemyAI.Spawn(_main, id, home + off, Mathf.Pi);
            e.Health.MaxHealth = 4000f; e.Health.Heal(4000f);
            e.Target = P; e.Freeze_(true);
            foes.Add(e);
            return e;
        }
        async Task Step(int n = 12) { for (int i = 0; i < n; i++) { Next(); await Frame(); } }

        // ---- perils by kind; the Hulks on first sight; a frozen foe; a Warden's fall; the director's panic cue; the oath
        var a = Foe("cultist", new Vector3(0f, 0f, -3f));
        await Step(3);
        a.BossPeril = Peril.Sweep; a.Enter(AiState.Windup);
        string peril = "";
        for (int i = 0; i < 20 && peril == ""; i++) { Next(); await Frame(); if (cc.LastCallout.StartsWith("peril_")) peril = cc.LastCallout; }
        a.BossPeril = Peril.None; a.Enter(AiState.Idle);
        Foe("thrall_hulk_shield", new Vector3(5f, 0f, -8f));
        var w = Foe("thrall_warden", new Vector3(-5f, 0f, -8f));
        await Step();
        StatusHost.FindOn(a)?.SetTimed(StatusIds.Frozen, 1, 10f);
        await Step(40);
        w.Health.Damage(99999f, P);
        await Step();
        AudioHooks.Placeholder("ai.sfx.pack.panic");
        await Step(3);
        StoryFlags.Set("companion.rhen.payoff60");
        await Step();
        var said = cc.SaidThisFight.ToHashSet();
        string[] want = { "hulk_shield", "setup_frozen_heavy", "warden_falls", "pack_panic", "oath_weave_ready" };
        Check(peril == "peril_sweep" && want.All(said.Contains),
            "callouts2 The companion calls the peril by kind, the shield Hulk on sight, a frozen foe, a Warden's fall, a leaderless pack breaking and its oath weave ready",
            $"peril={peril} said={string.Join(",", said)}", "callouts2");

        // ---- once a fight: the fight's end clears them
        foreach (var e in foes) if (IsInstanceValid(e)) e.QueueFree();
        foes.Clear();
        await Step(20);
        Check(cc.SaidThisFight.Count == 0, "callouts2 One-a-fight callouts reset when the fight ends", $"left={string.Join(",", cc.SaidThisFight)}", "callouts2");

        CombatBarks.Clock = null;
        StoryFlags.ClearPrefix("companion.rhen.payoff");
        c.QueueFree();
        await Frames(3);
        P.Health.GodMode = false;
    }
}
