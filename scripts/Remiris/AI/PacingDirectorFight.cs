using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Shared;
using Remiris.Tuning;

namespace Remiris.AI;

/// <summary>Fight mode of the one pacing director (was EncounterDirector).</summary>
public static partial class PacingDirector
{
    /// <summary>v9 AI director (12/04, DRAFT): paces fights the way a drummer paces a song. It never touches health, damage
    /// or how many foes exist; it only moves how many may come at a target at once (the ticket budget) and when the world may
    /// send new trouble. The Ring's street moments are the Streets mode (StreetDirector acts them out).
    ///   Calm     nobody is fighting. After a fight it stays Relax for <see cref="Constants.AiDirectorRelaxSeconds"/>: the
    ///            open world sends no new hostile spawns (<see cref="HoldHostiles"/>).
    ///   Build    a fight is on. Budget as tuned.
    ///   Peak     the player has been on top of a fight a while (8 s, healthy, little damage taken): one more half-ticket of
    ///            pressure for up to 10 s, then a 5 s Lull at half a ticket less.
    ///   Breather the player is under <see cref="Constants.AiDirectorMercyHp"/> health: one ticket less (never under one
    ///            attacker) for <see cref="Constants.AiDirectorMercySeconds"/>, at most once every 20 s.
    /// Tension (0..1) mixes foes engaged, recent damage and missing health; the debug overlay and the music can read it.
    /// Off with ai.director = 0.</summary>
    public static class Fight
    {
        public enum Phase { Calm, Build, Peak, Lull, Breather, Relax }
        public static bool Enabled => LiveTuning.Get("ai.director", 1f) >= 0.5f;
        public static Phase Now { get; private set; } = Phase.Calm;
        public static float Tension { get; private set; }
        /// <summary>r3: the mode's push (difficulty.json directorPressure: Harsh 1, Easier 0.75). Scales the Peak's extra
        /// ticket and the fog ambush's size, and lengthens the quiet after a fight and how often a breather may come.</summary>
        public static float Pressure { get { try { return Mathf.Clamp(Remiris.Systems.DifficultyRows.DirectorPressure, 0.25f, 2f); } catch { return 1f; } } }
        /// <summary>r3: a growing fire within AiFireTensionReach of the lead seat.</summary>
        public static bool FireNear { get; private set; }
        static float _fireLook; static bool _fireNearCache;
        // PROTOTYPE pacing numbers (data/ai/ai_tuning.json "director"); the rest are Constants.AiDirector*
        public static float LullTickets = -0.5f, BreatherTickets = -1f, PeakAfter = 8f, PeakHp = 0.6f, PeakCalmDamage = 0.1f,
            PeakSeconds = 10f, PeakEndDamage = 0.2f, LullSeconds = 5f, MercyCooldown = 20f;
        public static float TicketDelta => !Enabled ? 0f : Now switch
        {
            Phase.Peak => Constants.AiDirectorPeakBonus * Pressure,
            Phase.Lull => LullTickets,
            Phase.Breather => BreatherTickets,
            _ => 0f,
        };
        /// <summary>The open world should send no new hostile spawns now (after a fight, or while the player catches breath).</summary>
        public static bool HoldHostiles => Enabled && (Now is Phase.Relax or Phase.Breather || Whiteout);
        /// <summary>A whiteout (weather thread's event) is on round the player: no new hostiles, shouts carry only a few metres.</summary>
        public static bool Whiteout { get; private set; }
        public static int Ambushes { get; private set; }
        static readonly HashSet<string> _usedEvents = new();
        public static int Peaks { get; private set; }
        public static int Breathers { get; private set; }
        public static int Fights { get; private set; }
        public static string Why { get; private set; } = "calm";

        static float _phaseT, _fightT, _calmT, _mercyCd, _recentDmg, _engagedW;
        static readonly HashSet<HealthComponentRef> _watched = new();
        sealed record HealthComponentRef(Remiris.Characters.HealthComponent H);

        public static void Reset()
        {
            Now = Phase.Calm; Tension = 0f; _phaseT = _fightT = _calmT = _mercyCd = _recentDmg = 0f; _fireLook = 0f; _fireNearCache = false; FireNear = false;
            Peaks = Breathers = Fights = Ambushes = 0; Why = "calm"; _watched.Clear(); _usedEvents.Clear(); Whiteout = false;
        }

        /// <summary>Tests: force a phase.</summary>
        public static void Force(Phase p, float seconds = 5f) { Now = p; _phaseT = seconds; Why = "forced"; }

        public static void Tick(SceneTree tree, List<EnemyAI> foes, float d)
        {
            StealthWorld.Frame(foes, d);   // r7: spotters, alarms, searching and wary places (StealthWorld.cs)
            if (!Enabled) { Now = Phase.Calm; return; }
            PacingDirector.Road.Frame(foes);   // r5: foes that got away become work at dawn (PacingDirector.Road.cs)
            float hp = 1f, maxHp = 100f;
            foreach (var a in Remiris.Coop.PlayableRoster.All)
            {
                if (a?.Body is not Remiris.Player.PlayerController p || !GodotObject.IsInstanceValid(p) || p.Health == null) continue;
                Watch(p.Health);
                if (p.Health.MaxHealth > 0f) { float f = p.Health.Current / p.Health.MaxHealth; if (f < hp) { hp = f; maxHp = p.Health.MaxHealth; } }
            }
            _engagedW = 0f;
            foreach (var e in foes)
                if (e.State is AiState.Circle or AiState.Approach or AiState.Windup or AiState.Strike or AiState.Recover or AiState.Chase
                    && e.Health != null && !e.Health.IsDead && e.Target?.Body is Remiris.Player.PlayerController)
                    _engagedW += AttackTickets.Weight(e);
            _recentDmg = Mathf.Max(0f, _recentDmg - d * maxHp * 0.04f);   // forget about 4% of max health a second
            Node3D lead = null;
            foreach (var a in Remiris.Coop.PlayableRoster.All) if (a?.Body != null && GodotObject.IsInstanceValid(a.Body)) { lead = a.Body; break; }
            float sky = 0f;
            Whiteout = false;
            if (Remiris.World.Weather.Active && lead != null)
            {   // the weather thread's sky: storms and night lift the floor of tension; a whiteout is a breather; fog is an ambush
                var w = Remiris.World.Weather.StateAt(lead.GlobalPosition);
                if (Remiris.World.Climate.Base(w.Kind) is Remiris.World.WeatherKind.Storm or Remiris.World.WeatherKind.Blizzard || w.Kind is Remiris.World.WeatherKind.Gale or Remiris.World.WeatherKind.HeavySnow || w.IsNight) sky = Constants.AiStormTension;   // r3: the new kinds through Climate.Base
                foreach (var ev in Remiris.World.WeatherEvents.Active)
                {
                    bool here = Flat(ev.At - lead.GlobalPosition).Length() <= ev.Radius;
                    if (ev.Kind == Remiris.World.WeatherEventKind.Whiteout && here) Whiteout = true;
                    if (ev.Kind == Remiris.World.WeatherEventKind.FogAmbush && here && Now is not (Phase.Breather or Phase.Relax) && _usedEvents.Add(ev.Id))
                        Ambush(foes, lead.GlobalPosition);
                }
            }
            // r3: a growing fire near the lead seat (the magic thread's fire clusters) lifts the floor of tension too
            FireNear = false;
            if (lead != null && (_fireLook -= d) <= 0f)
            {
                _fireLook = 0.5f;
                _fireNearCache = Remiris.World.ElementSense.Fires().Any(f => (f.Growing || f.Cells >= 6) && Flat(f.Centre - lead.GlobalPosition).Length() <= Constants.AiFireTensionReach);
            }
            FireNear = lead != null && _fireNearCache;
            // r8 co-op: the foes on the team over the players standing; the standing players' average health (CoopAi)
            bool coop = CoopAi.Players >= 2;
            var team = coop ? CoopAi.Team(tree) : (avg: hp, min: hp, downed: false, standing: 1);
            Tension = Mathf.Clamp(_engagedW * 0.12f / Mathf.Max(1, team.standing) + _recentDmg / Mathf.Max(1f, maxHp) * 1.5f + (1f - team.avg) * 0.5f + sky + (FireNear ? Constants.AiFireTension : 0f) + StealthWorld.Tension(lead?.GlobalPosition), 0f, 1f);   // r7: an alarm up near the players
            if (_mercyCd > 0f) _mercyCd -= d;
            _phaseT -= d;

            bool fighting = _engagedW > 0f;
            if (fighting) { _fightT += d; _calmT = 0f; } else { _calmT += d; }

            var was = Now;
            if (fighting && (coop ? CoopAi.Mercy(tree, Constants.AiDirectorMercyHp) : hp < Constants.AiDirectorMercyHp) && _mercyCd <= 0f && Now != Phase.Breather)
            { Set(Phase.Breather, Constants.AiDirectorMercySeconds, coop && team.downed ? "partner down" : "low health"); _mercyCd = MercyCooldown * Pressure; Breathers++; }
            else if (Now == Phase.Breather && _phaseT > 0f) { }
            else if (!fighting)
            {
                if (Now is Phase.Build or Phase.Peak or Phase.Lull or Phase.Breather)
                { Set(Phase.Relax, Constants.AiDirectorRelaxSeconds / Mathf.Max(0.25f, Pressure), "fight over"); _fightT = 0f; }
                else if (Now == Phase.Relax && _phaseT <= 0f) Set(Phase.Calm, 0f, "calm");
            }
            else if (Now is Phase.Calm or Phase.Relax) { Set(Phase.Build, 0f, "fight on"); Fights++; }
            else if (Now == Phase.Build && _fightT > PeakAfter && hp > PeakHp && _recentDmg < maxHp * PeakCalmDamage)
            { Set(Phase.Peak, PeakSeconds, "player on top"); Peaks++; }
            else if (Now == Phase.Peak && (_phaseT <= 0f || _recentDmg > maxHp * PeakEndDamage)) Set(Phase.Lull, LullSeconds, "after the peak");
            else if (Now is Phase.Lull or Phase.Breather && _phaseT <= 0f) { Set(Phase.Build, 0f, "back to it"); _fightT = 0f; }
            if (Now != was) AiDecisionLog.Note("director", Now + " (" + Why + ")");
        }

        static void Set(Phase p, float seconds, string why) { Now = p; _phaseT = seconds; Why = why; }

        static Vector3 Flat(Vector3 v) => new(v.X, 0f, v.Z);

        /// <summary>The fog has come down: the nearest unaware squad of one side closes in on the player, unseen and unshouted.</summary>
        public static int Ambush(List<EnemyAI> foes, Vector3 at)
        {
            var near = foes.Where(e => GodotObject.IsInstanceValid(e) && !e.Dormant && e.Health != null && !e.Health.IsDead
                                       && e.State is AiState.Idle or AiState.Patrol or AiState.GiveUp or AiState.Suspicious
                                       && Flat(e.GlobalPosition - at).Length() <= Constants.AiFogAmbushReach)
                .OrderBy(e => Flat(e.GlobalPosition - at).Length()).ToList();
            if (near.Count == 0) return 0;
            var side = Factions.Of(near[0]);
            int sent = 0;
            foreach (var e in near.Where(e => Factions.Of(e) == side).Take(Mathf.Max(1, Mathf.RoundToInt(Constants.AiFogAmbushMax * Pressure)))) { e.HearCallout(at); sent++; }
            if (sent > 0) { Ambushes++; AiDecisionLog.Note("director", "fog ambush: " + sent + " " + side); }
            return sent;
        }

        static void Watch(Remiris.Characters.HealthComponent h)
        {
            var key = new HealthComponentRef(h);
            if (!_watched.Add(key)) return;
            h.OnDamaged += (amt, _) => { if (amt > 0f) _recentDmg += amt; };
        }

        public static string Readout => $"director {Now} tension {Tension:0.00} tickets {TicketDelta:+0.0;-0.0;0} ({Why}){(Whiteout ? " WHITEOUT" : "")}{(FireNear ? " FIRE" : "")}";
    }
}
