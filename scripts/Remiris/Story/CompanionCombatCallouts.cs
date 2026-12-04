using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Audio;
using Remiris.Core;
using Remiris.Player;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Story;

/// <summary>
/// Companion callouts v2 (story thread 12/04, data/text/companion_combat.json v2) [DRAFT - Claude]. The 18 new events,
/// all read from what the fight already shows; the same gap as v1 (CompanionCalloutGap), and most once a fight:
///   tell_amber        an ordinary windup at the player (amber ring), once a fight, while trust is under 30
///   peril_*           a perilous windup at the player, by kind (falls back to unblockable_tell)
///   warden_challenge  a Warden talks before its honour duel (once per Warden); warden_duel_hold once while it duels
///   warden_falls      a Warden in the fight dies (or the director's ai.sfx.*.warden.falls / ai.sfx.warden.falls cue)
///   hulk_berserk      a Hulk loose of its chain after its lead fell (or an ai.sfx cue ending in .berserk)
///   hulk_claw/_shield first sight of that Hulk in the fight
///   pack_panic        the director's ai.sfx.pack.panic cue
///   setup_*           a foe soaked or in water (Volt held), frozen, on dry fuel or oil (Pyre held), on metal (Volt
///                     held); steam over the fight
///   oath_weave_ready  trust 60 (companion.&lt;id&gt;.payoff60) and energy for a weave, once a fight
/// </summary>
public partial class CompanionCombat
{
    readonly HashSet<string> _saidThisFight = new();
    readonly HashSet<EnemyAI> _wardensSeen = new(), _challenged = new();
    float _setupT;
    /// <summary>Tests: the callouts v2 said this fight.</summary>
    public IReadOnlyCollection<string> SaidThisFight => _saidThisFight;

    void ResetFightCallouts() { _saidThisFight.Clear(); _wardensSeen.Clear(); _challenged.Clear(); }

    /// <summary>Says an event once this fight (a line blocked by the gap may come again later).</summary>
    bool SayOnce(string ev)
    {
        if (_saidThisFight.Contains(ev)) return false;
        if (!CombatBarks.Callout(Who, ev, Me)) return false;
        LastCallout = ev; _saidThisFight.Add(ev);
        return true;
    }

    void SayPeril(Peril peril)
    {
        string ev = peril switch { Peril.Thrust => "peril_thrust", Peril.Sweep => "peril_sweep", Peril.Grab => "peril_grab", _ => "unblockable_tell" };
        if (CombatBarks.Callout(Who, ev, Me)) LastCallout = ev;
        else if (ev != "unblockable_tell") Say("unblockable_tell");
    }

    void OnSfx(string id)
    {
        if (!_wasFighting || !id.StartsWith("ai.sfx.")) return;
        if (id.EndsWith(".warden.falls") || id == "ai.sfx.warden.falls") SayOnce("warden_falls");
        else if (id.EndsWith(".pack.panic") || id == "ai.sfx.pack.panic") SayOnce("pack_panic");
        else if (id.EndsWith(".berserk")) SayOnce("hulk_berserk");
    }

    static bool Holds(Polarity p) => Labyrinths.Holds(p);

    void WatchV2(PlayerController p, float d)
    {
        var foes = Foes().ToList();
        foreach (var e in foes)
        {
            if (e.Kind == EnemyAI.ThrallKind.Warden)
            {
                _wardensSeen.Add(e);
                if (e.Talking && e.Target?.Body == p && _challenged.Add(e)) { if (CombatBarks.Callout(Who, "warden_challenge", Me)) LastCallout = "warden_challenge"; }
                if (e.Dueling) SayOnce("warden_duel_hold");
            }
            if (e.Def.Id == "thrall_hulk_claw") SayOnce("hulk_claw");
            else if (e.Def.Id == "thrall_hulk_shield") SayOnce("hulk_shield");
            if (e.Kind == EnemyAI.ThrallKind.Hulk && e.Unleashed) SayOnce("hulk_berserk");
            if (e.State == AiState.Windup && e.Target?.Body == p && e.CurrentPeril == Peril.None && !StoryFlags.Has($"companion.{Who}.payoff30")
                && Flat(e.GlobalPosition - p.GlobalPosition).Length() <= 6f) SayOnce("tell_amber");
        }
        foreach (var w in _wardensSeen.ToList())
            if (!IsInstanceValid(w) || w.Health == null || w.Health.IsDead || w.State == AiState.Dead) { _wardensSeen.Remove(w); SayOnce("warden_falls"); }
        if (StoryFlags.Has($"companion.{Who}.payoff60") && p.Energy != null && p.Energy.Energy >= Constants.WeaveEnergyCost) SayOnce("oath_weave_ready");
        _setupT -= d;
        if (_setupT > 0f) return;
        _setupT = Constants.CompanionSetupScan;
        bool volt = Holds(Polarity.Electrostatic), pyre = Holds(Polarity.Thermal);
        foreach (var e in foes)
        {
            var st = StatusHost.FindOn(e);
            var cell = ElementWorld.CellAt(e.GlobalPosition);
            bool wet = st != null && st.Has(StatusIds.Wet) || cell != null && (cell.Now == Surface.Water || cell.Wet > 0f);
            if (volt && wet) SayOnce("setup_wet_volt");
            if (st != null && st.Has(StatusIds.Frozen)) SayOnce("setup_frozen_heavy");
            if (pyre && (st != null && st.Has(StatusIds.Oil) || cell != null && Stimuli.Flammable(cell.Now) && !cell.Burning && cell.Wet <= 0f && cell.Fuel > 0f)) SayOnce("setup_dry_fire");
            if (volt && cell != null && cell.Now == Surface.Metal) SayOnce("setup_metal_shock");
            if (ElementWorld.InSteam(e.GlobalPosition)) SayOnce("setup_steam_cover");
        }
        if (ElementWorld.InSteam(p.GlobalPosition)) SayOnce("setup_steam_cover");
    }
}
