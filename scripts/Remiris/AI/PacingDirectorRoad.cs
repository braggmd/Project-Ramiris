using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Story;
using Remiris.Systems;

namespace Remiris.AI;

/// <summary>Road mode of the one pacing director (was DirectorRoad).</summary>
public static partial class PacingDirector
{
    /// <summary>v9 AI director (OPTION, 12/04): the road and the work board follow what the player lives through.
    ///
    /// The road's pace (the quests thread's RoadEvents.Hold):
    /// - no roadside event while a fight is on (director Build, Peak or Lull) or while the director holds hostiles (Relax,
    ///   Breather, a whiteout);
    /// - a quiet stretch after each road event ends, RoadQuietSeconds over the difficulty row's director pressure (Harsh
    ///   shortens it, Easier lengthens it). The roll itself already scales with the same row (RoadEvents.Roll).
    ///
    /// Trouble the player left behind becomes work at dawn (the quests thread's Bounties.Seeder):
    /// - foes that fought the player and got away (fled, or left behind when the player walked off) are noted in the region
    ///   where it happened;
    /// - a road event with a fight that was lost or walked past is noted with its foes;
    /// - at dawn up to MaxSeeds (scaled by pressure) are seeded as the board template in that region whose foes match: a
    ///   pack of hunters that fled seeds pack_hunters, a hulk with a claw seeds hulk_claw, a binder seeds binder_nest, a wolf
    ///   pack seeds wolf_pack, a beast tribe seeds beast_pack, the Azure creatures their sea bounties. Trouble from the road
    ///   picks the Verge's own bounty (paid in kind) where one matches: the people past the wall post it.
    /// Trouble rides in the save (world value director.trouble). All numbers PROTOTYPE.</summary>
    public static class Road
    {
        public const string TroubleKey = "director.trouble";
        public static float RoadQuietSeconds = 240f;
        public static int MaxSeedsBase = 2;
        public static int Seeded { get; private set; }
        public static int Escapes { get; private set; }
        public static int Held { get; private set; }
        public static string LastHoldWhy { get; private set; } = "";

        static bool _installed;
        static double _quietUntil;
        static readonly Dictionary<EnemyAI, (string kind, string region, bool mercy)> _engaged = new();
        static readonly List<EnemyAI> _gone = new();

        static double NowS => Time.GetTicksMsec() / 1000.0;

        /// <summary>Wire the hooks (idempotent). SystemsBoot calls it after Bounties.Install().</summary>
        public static void Install()
        {
            if (_installed) return;
            _installed = true;
            RoadEvents.Hold = Hold;
            Bounties.Seeder = Seeds;
            RoadEvents.Ended += OnRoadEnded;
        }

        public static List<(string region, string template, string why, bool road)> TroubleNow => Trouble();

        public static void Reset()
        {
            _quietUntil = 0; _engaged.Clear(); Seeded = Escapes = Held = 0; LastHoldWhy = "";
            WorldState.Set(TroubleKey, "");
        }

        // ------------------------------------------------------------------ the road's pace
        /// <summary>True while the road should stay quiet.</summary>
        public static bool Hold()
        {
            string why = !PacingDirector.Fight.Enabled ? ""
                : PacingDirector.Fight.Now is PacingDirector.Fight.Phase.Build or PacingDirector.Fight.Phase.Peak or PacingDirector.Fight.Phase.Lull ? "fight on"
                : PacingDirector.Fight.HoldHostiles ? "breather"
                : NowS < _quietUntil ? "quiet after the last"
                : LeadAt?.Invoke() is { } lead && StealthWorld.AlarmNear(lead) ? "alarm up" : "";   // r7: the road waits while a camp hunts the player
            LastHoldWhy = why;
            if (why.Length > 0) Held++;
            return why.Length > 0;
        }

        static void OnRoadEnded(string id, string outcome)
        {
            _quietUntil = NowS + RoadQuietSeconds / Mathf.Max(0.25f, PacingDirector.Fight.Pressure);
            if (outcome is not ("lost" or "lapsed")) return;
            var e = RoadEvents.Get(id);
            if (e == null || !e.Fight) return;
            string region = RegionNow();
            if (region.Length == 0 && e.Regions.Length > 0) region = e.Regions[0];
            int act = Bounties.Act;
            foreach (var f in e.Waves.SelectMany(w => w).Where(f => f.Count.Length >= act && f.Count[act - 1] > 0).OrderByDescending(f => f.Boss))
                if (Note(region, f.Kind, $"after the {e.Title.ToLowerInvariant()} on the road", road: true)) break;
        }

        // ------------------------------------------------------------------ escapes
        /// <summary>Each director frame (PacingDirector.Fight.Tick): remember foes that engaged the player; one that leaves the
        /// world alive got away. A spared Warden walking off, or a foe that yielded, is mercy, not trouble.</summary>
        public static void Frame(List<EnemyAI> foes)
        {
            foreach (var e in foes)
            {
                if (!GodotObject.IsInstanceValid(e) || e.Health == null || e.Health.IsDead) continue;
                if (_engaged.TryGetValue(e, out var had))
                {
                    if (!had.mercy && (e.Leaving || LiveBrain.Yielded(e))) _engaged[e] = had with { mercy = true };
                    continue;
                }
                if (e.Target?.Body is not Remiris.Player.PlayerController) continue;
                string kind = KindOf(e), region = RegionNow();
                if (kind.Length > 0 && region.Length > 0) _engaged[e] = (kind, region, false);
            }
            if (_engaged.Count == 0) return;
            _gone.Clear();
            foreach (var (e, _) in _engaged)
                if (!GodotObject.IsInstanceValid(e) || e.Health == null || e.Health.IsDead || e.IsQueuedForDeletion()) _gone.Add(e);
            foreach (var e in _gone)
            {
                var (kind, region, mercy) = _engaged[e];
                _engaged.Remove(e);
                bool died = GodotObject.IsInstanceValid(e) && (e.Health == null || e.Health.IsDead);
                if (died || mercy) continue;
                if (Note(region, kind, "they got away")) Escapes++;
            }
        }

        /// <summary>What a foe is called on the board: its encounter kind, its wildlife creature, else its body.</summary>
        public static string KindOf(EnemyAI e)
        {
            if (e.HasMeta("kind")) return e.GetMeta("kind").AsString();
            if (e.HasMeta("creature")) return e.GetMeta("creature").AsString() switch { "gray_wolf" => "wl_grey_wolf", "brown_bear" => "wl_bear", var c => "wl_" + c };
            return e.Def?.Id ?? "";
        }

        /// <summary>r7: where the lead player stands (null = unknown).</summary>
        public static Func<Vector3?> LeadAt = () => Remiris.Coop.PlayableRoster.All.FirstOrDefault(a => a?.Body != null && GodotObject.IsInstanceValid(a.Body))?.Body.GlobalPosition;

        /// <summary>The region the players are in (tests set it).</summary>
        public static Func<string> RegionHere = DefaultRegion;
        static string RegionNow() => RegionHere?.Invoke() ?? "";
        static string DefaultRegion()
        {
            try { return WorldMap.PlayerAt?.Invoke() is { } at ? WorldMap.RegionAt(at.x, at.z)?.Id ?? "" : ""; }
            catch { return ""; }
        }

        // ------------------------------------------------------------------ trouble → bounties
        static List<(string region, string template, string why, bool road)> Trouble()
        {
            var list = new List<(string, string, string, bool)>();
            foreach (var row in WorldState.Get(TroubleKey).Split(';', StringSplitOptions.RemoveEmptyEntries))
            {
                var p = row.Split('|');
                if (p.Length >= 3) list.Add((p[0], p[1], p[2], p.Length > 3 && p[3] == "r"));
            }
            return list;
        }

        static void SaveTrouble(List<(string region, string template, string why, bool road)> list)
            => WorldState.Set(TroubleKey, string.Join(";", list.Select(t => $"{t.region}|{t.template}|{t.why.Replace(';', ',').Replace('|', '/')}|{(t.road ? "r" : "")}")));

        /// <summary>Note trouble: the board template in the region whose foes match this kind. False when none matches.</summary>
        public static bool Note(string region, string kind, string why, bool road = false)
        {
            var t = TemplateFor(region, kind, road);
            if (t == null) return false;
            var list = Trouble();
            if (list.Any(x => x.region == region && x.template == t.Id)) return true;
            list.Add((region, t.Id, why, road));
            SaveTrouble(list);
            AiDecisionLog.Note("director", $"trouble: {t.Id} in {region} ({why})");
            return true;
        }

        /// <summary>The board template that fights this kind in this region now (the Verge's own first for road trouble).</summary>
        public static Bounties.Template TemplateFor(string region, string kind, bool road)
        {
            if (string.IsNullOrEmpty(region) || string.IsNullOrEmpty(kind)) return null;
            int act = Bounties.Act;
            var fits = Bounties.Offered(region, act).Where(t => Fights(t, region, kind)).ToList();
            if (fits.Count == 0) return null;
            return (road ? fits.FirstOrDefault(IsVerge) : null) ?? fits.FirstOrDefault(t => !IsVerge(t)) ?? fits[0];
        }

        /// <summary>A Verge bounty (quests 0023's Template.Verge; false until that lands).</summary>
        static bool IsVerge(Bounties.Template t) => t.GetType().GetProperty("Verge")?.GetValue(t) is true;

        static bool Fights(Bounties.Template t, string region, string kind)
        {
            foreach (var w in t.Waves)
                foreach (var f in w)
                {
                    string k = f.Kind == "{kind}" && t.KindByRegion != null && t.KindByRegion.TryGetValue(region, out var byR) ? byR : f.Kind;
                    if (k == kind) return true;
                    // the same body (a raider is a cultist body with a tag, a wolf kind maps to its wildlife body)
                    var (def, tag) = EncounterStage.BodyFor(k);
                    var (def2, tag2) = EncounterStage.BodyFor(kind);
                    if (def == def2 && tag == tag2 && def.Length > 0) return true;
                }
            return false;
        }

        /// <summary>Bounties.Seeder at dawn: the trouble, most recent first, up to MaxSeeds; the rest waits for tomorrow.</summary>
        public static IEnumerable<(string region, string template, string why)> Seeds(int day)
        {
            var list = Trouble();
            if (list.Count == 0) return Array.Empty<(string, string, string)>();
            int max = Mathf.Clamp(Mathf.RoundToInt(MaxSeedsBase * PacingDirector.Fight.Pressure), 1, 3);
            var now = new List<(string, string, string)>();
            for (int i = list.Count - 1; i >= 0 && now.Count < max; i--)
            {
                var (region, template, why, _) = list[i];
                now.Add((region, template, why));
                list.RemoveAt(i);
            }
            SaveTrouble(list);
            Seeded += now.Count;
            return now;
        }
    }
}
