using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Shared;

namespace Remiris.Story;

/// <summary>[DRAFT - Claude] 12/16 hunt trail: a priest hunt on the Open Board was one card and one fight, so its quest
/// steps (seed, trail, first face, stand; ws.hunt.&lt;hunt&gt;.step) were never reached in play and the route closed them
/// by force. Now "Confront the priest" walks the hunt's own steps first: the seed is read, the trail is a walk to a
/// second marker past the district gate, the first face is the priest's lines (the encounter's waves that are not the
/// boss), and the stand is the priest's own words (bs_hunt_*_pre, unplayed before) and the fight as before. Each step's goal is the quest file's, so the journal follows
/// it. A step already reached (a save, a story scene that set it) is not played again.</summary>
public partial class Campaign
{
    /// <summary>Hunts walked to their stand this run (tests).</summary>
    public int HuntTrailsWalked { get; private set; }
    /// <summary>First-face fights won on hunt trails this run (tests).</summary>
    public int HuntFirstFaces { get; private set; }

    /// <summary>The hunt's value key (WorldState) and the quest id for a priest.</summary>
    public static string HuntStepKey(string priest) => $"hunt.{HuntOf(priest)}.step";
    public static string HuntQuest(string priest) => "q_hunt_" + HuntOf(priest);

    static readonly string[] HuntSteps = { "seed", "trail", "first_face", "stand" };

    /// <summary>True once the hunt's value has reached <paramref name="step"/> (or its quest step is marked done).</summary>
    public static bool HuntReached(string priest, string step)
    {
        string now = WorldState.Get(HuntStepKey(priest));
        int have = System.Array.IndexOf(HuntSteps, now), want = System.Array.IndexOf(HuntSteps, step);
        if (have >= want && want >= 0) return true;
        return QuestLog.All.TryGetValue(HuntQuest(priest), out var q) && q.Steps.FirstOrDefault(s => s.Id == step) is { } st && QuestLog.StepDone(q, st);
    }

    void HuntMark(string priest, string step)
    {
        WorldState.Set(HuntStepKey(priest), step);
        QuestLog.Refresh();   // the step is marked before the value moves on (step checks are "=")
        Objective = HuntGoal(priest, step);
    }

    static string HuntGoal(string priest, string step) =>
        QuestLog.All.TryGetValue(HuntQuest(priest), out var q) && q.Steps.FirstOrDefault(s => s.Id == step) is { Goal.Length: > 0 } st ? st.Goal : "";

    /// <summary>The hunt's steps up to the stand. Returns false when the run ended on the way.</summary>
    async Task<bool> HuntTrail(int g, string priest, string sign)
    {
        if (!QuestLog.All.ContainsKey(HuntQuest(priest))) return true;
        if (!HuntReached(priest, "seed"))
        {
            HuntMark(priest, "seed");
            Say(HuntGoal(priest, "seed"));
        }
        if (!HuntReached(priest, "trail"))
        {   // the trail: past the district's gate, to where the priest's work shows
            var at = Clear(GatePoint(sign, Constants.HuntTrailInset));
            ClearMarkers();
            Marker(at, new Color("#E05050"), HuntGoal(priest, "trail"));
            string goal = HuntGoal(priest, "trail");
            while (Alive(g) && Flat(at - _kid.GlobalPosition) > Constants.QuestPlaceReach)
            {
                Objective = goal;
                if (_skip) { _skip = false; _kid.GlobalPosition = at + Vector3.Up * 0.3f; _kid.Velocity = Vector3.Zero; break; }
                await Frame();
            }
            ClearMarkers();
            if (!Alive(g)) return false;
            HuntMark(priest, "trail");
        }
        if (!HuntReached(priest, "first_face"))
        {   // the first face: the priest's own lines, before the priest
            var waves = HuntLines(priest);
            string title = HuntGoal(priest, "first_face");
            string held = Charges.WordOf(Encounters.Get("enc_3_08_" + HuntOf(priest))); Charges keep = null; var middle = _kid.GlobalPosition;   // 12/30: the Almoner's hostages stand through the first face
            foreach (var foes in waves)
            {
                await Fight(g, title, () =>
                {
                    if (held.Length > 0 && (keep == null || !IsInstanceValid(keep) || keep.Lost))
                    {
                        if (keep != null && IsInstanceValid(keep)) keep.QueueFree();
                        keep = Charges.Raise(_root, "enc_3_08_" + HuntOf(priest), held, middle, _kid, () => Enemies.Where(IsInstanceValid), () => Fighting);
                        if (keep != null) keep.Tell = line => Say(line);
                    }
                    var at = _kid.GlobalPosition; var list = new List<EnemyAI>(); int k = 0, n = foes.Sum(f => f.Count);
                    foreach (var f in foes)
                        for (int i = 0; i < f.Count; i++, k++)
                        {
                            float a = k * Mathf.Tau / Mathf.Max(1, n);
                            var e = Spawn(Remiris.Systems.BountyStage.DefFor(f.Kind), at + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * Constants.QuestEncounterRing);
                            if (f.Kind.StartsWith("thrall_hulk_")) e.SetMeta("hulk_hand", f.Kind["thrall_hulk_".Length..]);
                            e.SetMeta("kind", f.Kind);
                            EnemyCaster.AttachRank(e, f.CastPower, i);   // 12/30: the Reader's adepts cast
                            list.Add(e);
                        }
                    return list.ToArray();
                });
                if (!Alive(g)) { if (keep != null && IsInstanceValid(keep)) keep.QueueFree(); return false; }
            }
            if (keep != null && IsInstanceValid(keep)) keep.Settle(true);
            if (waves.Count > 0) HuntFirstFaces++;
            HuntMark(priest, "first_face");
        }
        if (!HuntReached(priest, "stand")) HuntMark(priest, "stand");
        // the priest's own words at the stand (bs_hunt_<hunt>_pre, then the line that reads the player's heart), first time only
        string who = StoryDraft.Priests.First(x => x.Id == priest).Name, pre = "bs_hunt_" + HuntOf(priest) + "_pre";
        if (!StoryFlags.Has("scene." + pre))
        {
            await Scene(g, pre, who);
            var band = Remiris.Systems.HeartBands.Band;
            if (band is "good" or "absolute_good") await Scene(g, pre + "_good", who);
            else if (band is "evil" or "absolute_evil") await Scene(g, pre + "_evil", who);
            if (!Alive(g)) return false;
        }
        HuntTrailsWalked++;
        return true;
    }

    /// <summary>The waves of the hunt's encounter (enc_3_08_&lt;hunt&gt;) with the boss taken out, capped so the lines stay a
    /// skirmish before the stand. Empty when the encounter is missing.</summary>
    public static List<List<Encounters.Foe>> HuntLines(string priest)
    {
        var res = new List<List<Encounters.Foe>>();
        string id = "enc_3_08_" + HuntOf(priest);
        if (Encounters.Get(id) == null) return res;
        foreach (var w in Encounters.Plan(id))
        {
            var foes = new List<Encounters.Foe>();
            int left = Constants.HuntLinesCap;
            foreach (var f in w.Foes.Where(f => !f.Boss))
            {
                int c = Mathf.Min(f.Count, left);
                if (c <= 0) break;
                foes.Add(f with { Count = c });
                left -= c;
            }
            if (foes.Count > 0) res.Add(foes);
        }
        return res;
    }
}
