using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Player;
using Remiris.Shared;

namespace Remiris.Story;

/// <summary>12/29 stealth and awareness: what a story fight's foes know (Oriid: stealth is an approach usable anywhere, card
/// 12/04; vault plan/Direction_from_player_profile_2026-12-29). They used to be told the player's place twice a second.
///   Openings  data/stealth/story_fights.json says how an encounter opens: "watch" (they stand or walk a post some way
///             ahead and have not seen the player), or "open" (they come for the player at once, as before). A fight about
///             holding, protecting, sparring or a captain's duel is always open.
///   Slip      an encounter in the file's "slip" list can also be won by getting past: reach the far side with nobody
///             hunting you.
///   Lost      once a fight is on, foes use their own eyes and ears. With nobody on the player for a while, a few of them try
///             somewhere new: near a player who walks about openly, round the last place they were seen if the player sneaks.
///             So a fight never stalls, and hiding still works.
///   Knows     story bosses, captains and their summoned help still know where the player is. [DRAFT - Claude]</summary>
public static class StoryAwareness
{
    public const string File = "res://data/stealth/story_fights.json";
    /// <summary>Off = every story fight opens the old way (the --open-fights flag, tests that count a fight's waves).</summary>
    public static bool WatchOn = !OS.GetCmdlineUserArgs().Contains("--open-fights");
    static readonly HashSet<string> _open = new(), _slip = new();
    static bool _loaded;

    static void Load()
    {
        if (_loaded) return;
        _loaded = true;
        if (!FileAccess.FileExists(File)) { GD.PushWarning("[awareness] missing " + File); return; }
        using var doc = JsonDocument.Parse(FileAccess.GetFileAsString(File), new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        void Read(string key, HashSet<string> into)
        {
            if (doc.RootElement.TryGetProperty(key, out var a) && a.ValueKind == JsonValueKind.Array)
                foreach (var x in a.EnumerateArray()) into.Add(x.GetString() ?? "");
        }
        Read("open", _open); Read("slip", _slip);
    }
    public static IEnumerable<string> Listed { get { Load(); return _open.Concat(_slip); } }

    /// <summary>Can this encounter open with its foes unwarned?</summary>
    public static bool Watches(Encounters.Def d)
    {
        Load();
        if (!WatchOn || d == null || _open.Contains(d.Id) || _open.Any(o => o.EndsWith('*') && d.Id.StartsWith(o[..^1]))) return false;
        if (d.Id == "enc_1_08" && StoryFlags.Has(Campaign.PorterFlag + "spotted")) return false;   // 12/31: somebody heard the porter's whistle
        if (d.Win is not ("all_down" or "boss_down" or "reach")) return false;
        if (d.CaptainRole == "duel" && Encounters.CaptainPresent(d)) return false;
        // wild animals keep their own tempers, and the beasts' cue waves belong to an open fight
        return !Encounters.Plan(d.Id).SelectMany(w => w.Foes).Any(f => f.Kind.StartsWith("wl_") && !f.Own);
    }

    public static bool CanSlip(Encounters.Def d) { Load(); return d != null && _slip.Contains(d.Id); }

    /// <summary>This foe is always told where the player is: a story boss, a captain, a boss's summoned help.</summary>
    public static bool AlwaysKnows(EnemyAI e)
        => e.HasMeta(Campaign.StoryBossMeta) || e.Tag is "captain" or "summoned" || e.GetNodeOrNull("BossRunner") != null;

    static bool Up(EnemyAI e) => e != null && GodotObject.IsInstanceValid(e) && e.Health is { IsDead: false };

    // ------------------------------------------------------------------ the running fight
    /// <summary>Seconds since anyone in the fight was on the player.</summary>
    public static float Quiet { get; private set; }
    static float _lead;
    static Vector3 _lastSeen;
    static readonly RandomNumberGenerator _rng = new() { Seed = 1229 };
    public static int Leads { get; private set; }

    public static void NewFight(PlayerController p) { Quiet = 0f; _lead = Constants.LostLeadEvery; if (p != null) _lastSeen = p.GlobalPosition; }

    /// <summary>Each frame of a hot fight (Campaign._Process). A player far off or hidden is not given away.</summary>
    public static void Tick(IEnumerable<EnemyAI> foes, PlayerController p, float d)
    {
        var up = foes.Where(e => Up(e) && !e.Dormant && !e.HasMeta("spine") && !e.HasMeta(EncounterStage.OwnMeta)).ToList();
        if (up.Count == 0) return;
        if (up.FirstOrDefault(e => e.Hunting && e.Sense.SinceSeen < 0.5f) is { } eyes) _lastSeen = eyes.Sense.LastKnown;
        if (up.Any(e => e.Hunting)) { Quiet = 0f; _lead = Constants.LostLeadEvery; return; }
        Quiet += d;
        if ((_lead -= d) > 0f) return;
        _lead = Constants.LostLeadEvery;
        bool sneaking = CompanionCombat.Sneaking(p);
        var about = sneaking ? _lastSeen : p.GlobalPosition;
        float wrong = Constants.LostLeadError * (sneaking ? 1.5f : 1f);
        foreach (var e in up.OrderBy(e => e.GlobalPosition.DistanceSquaredTo(about)).Take(3))
        {
            float a = _rng.RandfRange(0f, Mathf.Tau), r = wrong * Mathf.Sqrt(_rng.Randf());
            if (e.LookFor(about + new Vector3(Mathf.Sin(a) * r, 0f, Mathf.Cos(a) * r))) Leads++;
        }
    }
}

public partial class Campaign
{
    /// <summary>A story fight is up but nobody in it knows the player is there yet.</summary>
    public bool Unseen => Fighting && Stage is { Watching: true } s && IsInstanceValid(s) && !s.Hot;
    public int WatchOpenings { get; private set; }
    public int SlippedPast { get; private set; }
    public const string FlagWatchHint = "hint.watch_opening";

    /// <summary>Open ground some way ahead of the player for a group that has not seen them, and (when asked) a point past it.
    /// False = nowhere fits: the fight opens the old way.</summary>
    bool FindWatch(Vector3 start, bool slip, out Vector3 camp, out Vector3? past)
    {
        camp = start; past = null;
        var space = _kid?.GetWorld3D()?.DirectSpaceState;
        if (space == null) return false;
        var skip = new Godot.Collections.Array<Rid> { _kid.GetRid() };
        bool plaza = Signs() != null && Flat(start - Center) <= Constants.PlazaFightZone;
        bool Spot(Vector3 want, float r, out Vector3 at)
        {
            at = want;
            var q = PhysicsRayQueryParameters3D.Create(want + Vector3.Up * 3f, want + Vector3.Down * 3f);
            q.Exclude = skip;
            var hit = space.IntersectRay(q);
            if (hit.Count == 0) return false;
            at = (Vector3)hit["position"];
            if (Mathf.Abs(at.Y - start.Y) > 1.5f || Blocked(space, skip, at, 0.8f)) return false;
            if (plaza && Flat(at - Center) > Constants.PlazaFightRadius + 12f) return false;
            if (WorldHome.Open && !WorldHome.Away && !PlaceOpen(Land) && WorldHome.Kit is { CityRadius: > 0f } city && Flat(at - city.CityCentre) > city.CityRadius - 4f) return false;   // not past the city wall while its gates are shut
            for (int i = 0; r > 0f && i < 6; i++)
            {
                float a = i * Mathf.Tau / 6f;
                var o = at + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * r;
                q.From = o + Vector3.Up * 3f; q.To = o + Vector3.Down * 3f;
                if (space.IntersectRay(q).Count == 0 || Blocked(space, skip, o, 0.7f)) return false;
            }
            return true;
        }
        // straight ahead first (where the story was walking them), then further round
        float face = Mathf.Atan2(_kid.FacingForward.X, _kid.FacingForward.Z);
        if (plaza && Flat(start - Center) > 12f) { var to = Center - start; face = Mathf.Atan2(to.X, to.Z); }
        foreach (float dist in new[] { Constants.WatchDistance, Constants.WatchDistance + 6f, Constants.WatchDistanceMin })
            foreach (float turn in new[] { 0f, 0.4f, -0.4f, 0.8f, -0.8f, 1.3f, -1.3f, 2f, -2f, 2.7f, -2.7f })
            {
                var dir = new Vector3(Mathf.Sin(face + turn), 0f, Mathf.Cos(face + turn));
                if (!Spot(start + dir * dist, Constants.WatchRing, out camp)) continue;
                if (slip)
                    foreach (float t2 in new[] { 0f, 0.35f, -0.35f, 0.7f, -0.7f, 1.1f, -1.1f })
                        if (Spot(camp + new Vector3(Mathf.Sin(face + turn + t2), 0f, Mathf.Cos(face + turn + t2)) * Constants.SlipBeyond, 0f, out var p)) { past = p; break; }
                return true;
            }
        return false;
    }

    /// <summary>The goal line and lights of a fight whose foes are still unwarned.</summary>
    void ShowWatch(EncounterStage s)
    {
        ClearMarkers();
        Marker(s.Centre, new Color("#C24A3A"), "");
        if (s.Slip is { } past) Marker(past, new Color("#F2C94C"), StoryDraft.SlipMarker);
        if (StoryFlags.Has(FlagWatchHint)) return;
        StoryFlags.Set(FlagWatchHint);
        _kid?.Post(StoryDraft.WatchHint.Replace("{crouch}", Remiris.UI.Keys.Chip(InputActions.Duck)));
    }
}
