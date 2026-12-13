using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Characters;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Player;
using Remiris.Systems;
using Remiris.World;

namespace Remiris.Story;

/// <summary>v9 living world r7 (12/04): the companion out of combat. Each frame with no fight, the head picks one
/// of these, first match wins, and walks to it (Companion._Process):
/// - <b>sneak</b>: the player crouches, hides or stands in a Shroud: she crouches too, drops SneakBack behind, matches the
///   crouch pace, and picks the spot behind that no unaware foe's sight cone covers (or the hide spot next to the
///   player's). She never gives the player away: foes do not sense companions.
/// - <b>fire</b>: the player has stood still IdleAfter near a fire (a burning cluster or a node in group "campfire"):
///   she sits on the far side of it; at a camp at night she lies down to sleep after SleepAfter.
/// - <b>shelter</b>: rain, snow or a storm (the weather's Shelter) and the player stands still: she gets under the
///   nearest cover within ShelterLook; with none, she hunches (hood up) where she is. Walking in it, she hunches.
/// - <b>town</b>: in Lucendra or near a settlement she walks closer (TownFollow), at the player's pace, weapon away; idle,
///   she wanders to look at what is near (a stall, a door) and back.
/// - <b>idle</b>: the player stands still: she steps off to IdleOff, looks round; after RestAfter she sits on the
///   ground.
/// - else <b>follow</b>: her slot beside the player (FollowSlot).
/// Places: the first time she comes within PlaceReach of a map place she says its line (place.&lt;id&gt;, else
/// kind.&lt;kind&gt;) from companion_field.json, if the story thread has written one.
/// The pose word (meta "pose" on her body, <see cref="Pose"/>) is for the art thread's living bodies: walk, crouch,
/// sit, sleep, hunch, look, sit_ground, browse. All numbers PROTOTYPE.</summary>
public partial class CompanionCombat
{
    public static float IdleAfter = 4f, RestAfter = 25f, SleepAfter = 30f, SneakBack = 3.5f, FireRing = 1.2f,   /* the art thread: sit_fire wants ~1.2 m */ FireLook = 12f,
        ShelterLook = 14f, TownFollow = 1.2f, IdleOff = 2.5f, PlaceReach = 40f, SettlementReach = 90f, CampReach = 45f;

    public string Mode { get; private set; } = "follow";
    public string Pose { get; private set; } = "walk";
    /// <summary>Where she should face when she gets there (the fire, the stall), or null.</summary>
    public Vector3? FaceAt { get; private set; }
    public int SneakSpotsPicked { get; private set; }
    public int FireSits { get; private set; }
    public int Shelters { get; private set; }
    public int PlaceLines { get; private set; }
    float _stillT, _browseT, _lookT;
    Vector3 _lastP, _browseAt;
    bool _browsing;
    readonly HashSet<string> _placesSeen = new();

    /// <summary>Tests and towns: where the town and camp checks look (null = WorldMap).</summary>
    public static System.Func<Vector3, string> PlaceKindNear;

    /// <summary>The out-of-combat goal and pace (a share of her run speed).</summary>
    public Vector3 LifeGoal(float d, out float pace)
    {
        var p = Player;
        pace = 1f;
        if (p == null || !IsInstanceValid(p)) { Set("follow", "walk"); return Me.GlobalPosition; }
        var pAt = p.GlobalPosition;
        float moved = Flat(pAt - _lastP).Length();
        _lastP = pAt;
        _stillT = moved < 0.6f * d + 0.002f ? _stillT + d : 0f;
        FaceAt = null;
        PlaceTick(pAt);

        // ---- sneak
        if (Sneaking(p))
        {
            Set("sneak", "crouch");
            pace = 0.55f;
            return SneakSpot(p);
        }
        _browsing = _browsing && _stillT > IdleAfter;
        bool still = _stillT >= IdleAfter;
        var wx = Weather.Active ? Weather.StateAt(pAt) : (WeatherState?)null;
        bool foul = wx is { } w && (w.Shelter || w.Wet && w.Intensity > 0.3f);
        string near = PlaceKindNear?.Invoke(pAt) ?? KindNear(pAt);

        // ---- fire (and sleep at a camp at night)
        if (still && FireNear(pAt) is { } fire)
        {
            var away = Flat(Me.GlobalPosition - fire);
            if (away.LengthSquared() < 0.01f) away = Flat(fire - pAt);
            if (away.LengthSquared() < 0.01f) away = Vector3.Back;
            var seat = fire + away.Normalized() * FireRing;
            bool there = Flat(seat - Me.GlobalPosition).Length() < 0.4f;
            bool sleep = near == "camp" && CityClock.Part == DayPart.Night && _stillT >= SleepAfter;
            if (there && Mode != "fire") FireSits++;
            Set("fire", there ? (sleep ? "sleep" : "sit") : "walk");
            FaceAt = fire;
            pace = 0.6f;
            return seat;
        }
        // ---- shelter
        if (foul && still)
        {
            var cover = ShelterNear(pAt);
            if (cover != null && Mode != "shelter") Shelters++;
            Set("shelter", "hunch");
            pace = 0.8f;
            return cover ?? Me.GlobalPosition;
        }
        // ---- town
        if (near is "town" or "settlement")
        {
            float far = Flat(pAt - Me.GlobalPosition).Length();
            pace = far > 4f ? 1f : Mathf.Clamp(moved / Mathf.Max(1e-4f, d) / Mathf.Max(0.1f, Constants.CompanionSpeed) + 0.25f, 0.4f, 1f);   // the player's pace; catch up first
            if (still)
            {
                if (!_browsing && (_browseT -= d) <= 0f)
                {   // wander to look at something near, then back
                    _browseT = 9f;
                    float a = Mathf.Wrap(Me.GlobalPosition.X * 1.3f + Me.GlobalPosition.Z, 0f, Mathf.Tau);
                    _browseAt = Clean(pAt + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 5f);
                    _browsing = true;
                }
                if (_browsing)
                {
                    Set("town", Flat(_browseAt - Me.GlobalPosition).Length() < 0.5f ? "browse" : "walk");
                    return _browseAt;
                }
            }
            Set("town", Mode == "town" && Pose == "browse" && still ? "browse" : "walk");
            var fwd = p.FacingForward; var right = -fwd.Cross(Vector3.Up);
            return Clean(pAt + right * (Who == "wade" ? 1f : -1f) * TownFollow - fwd * 0.5f);
        }
        // ---- idle
        if (still)
        {
            var fwd = p.FacingForward; var right = -fwd.Cross(Vector3.Up);
            var spot = Clean(pAt + right * (Who == "wade" ? 1f : -1f) * IdleOff + fwd * 0.6f);
            bool there = Flat(spot - Me.GlobalPosition).Length() < 0.4f;
            if (there && (_lookT -= d) <= 0f) { _lookT = 3f; FaceAt = Me.GlobalPosition + new Vector3(Mathf.Sin(_stillT), 0f, Mathf.Cos(_stillT)) * 3f; }
            Set("idle", foul ? "hunch" : _stillT >= RestAfter && there ? "sit_ground" : there ? "look" : "walk");
            return spot;
        }
        Set("follow", foul ? "hunch" : "walk");
        return Clean(FollowSlot());
    }

    void Set(string mode, string pose)
    {
        Mode = mode; Pose = pose;
        if (Me != null && IsInstanceValid(Me)) { Me.SetMeta("pose", pose); IdleClip(); }
    }

    // ------------------------------------------------------------------ the art thread's camp and town idles (12/04)
    /// <summary>Pose word to the art thread's looping idle clip (data/anim/rig_clips.json HR_ID_*). A clip plays only
    /// while she stands still; walking, or a missing clip, leaves the rig's own pose.</summary>
    public static readonly Dictionary<string, string> IdleClips = new()
    {
        ["sit"] = "HR_ID_sit_fire", ["sleep"] = "HR_ID_sleep", ["hunch"] = "HR_ID_shelter", ["browse"] = "HR_ID_browse",
        ["sit_ground"] = "HR_ID_sit_fire", ["look"] = "HR_ID_lean_wait", ["warm"] = "HR_ID_warm_hands",
    };
    public static float WarmFirst = 5f;   // at a fire she warms her hands a while before she sits
    public string IdleClipNow { get; private set; } = "";
    HumanRig _rig; System.Func<HumanRig, float, bool> _overlay; float _clipT, _atFireT; Vector3 _lastAt;

    void IdleClip()
    {
        if (_rig == null || !IsInstanceValid(_rig) || _rig.IsQueuedForDeletion()) _rig = Me.GetNodeOrNull<HumanRig>("Human");   // the body is rebuilt when the companion changes (12/13)
        if (_rig == null) return;
        _atFireT = Pose == "sit" ? _atFireT : 0f;
        _overlay ??= (r, d) =>
        {
            if (Me == null || !IsInstanceValid(Me)) return false;
            var at = Me.GlobalPosition; float moved = Flat(at - _lastAt).Length(); _lastAt = at;
            string word = Pose == "sit" && _atFireT < WarmFirst ? "warm" : Pose;
            if (Pose == "sit") _atFireT += d;
            if (moved > 0.02f || !IdleClips.TryGetValue(word, out var clip) || !HumanRig.HasClip(clip)) { IdleClipNow = ""; return false; }
            if (clip != IdleClipNow) { IdleClipNow = clip; _clipT = 0f; }
            _clipT += d;
            return r.PlayEmote(clip, _clipT);
        };
        bool wants = IdleClips.ContainsKey(Pose);
        if (wants && _rig.PoseOverlay == null) _rig.PoseOverlay = _overlay;
        else if (!wants && _rig.PoseOverlay == _overlay) { _rig.PoseOverlay = null; IdleClipNow = ""; }
    }

    public static bool Sneaking(PlayerController p) => p != null && (p.Movement.IsCrouching || ((IStealthTarget)p).Hidden
        || StealthWorld.Shrouded(p.GlobalPosition) || p.Caster?.OperatorShrouded == true);

    // ------------------------------------------------------------------ sneak
    Vector3 SneakSpot(PlayerController p)
    {
        var pAt = p.GlobalPosition;
        var fwd = p.FacingForward; var right = -fwd.Cross(Vector3.Up);
        // the player in a hide spot: the next hide spot along, if one is close
        if (((IStealthTarget)p).Hidden)
        {
            var mine = HideSpot.At(pAt);
            var other = HideSpot.All.Where(h => IsInstanceValid(h) && h.IsInsideTree() && h != mine && Flat(h.GlobalPosition - pAt).Length() <= 8f)
                .OrderBy(h => Flat(h.GlobalPosition - pAt).Length()).FirstOrDefault();
            if (other != null) return other.GlobalPosition;
        }
        var watchers = Watchers(pAt);
        Vector3 best = Clean(pAt - fwd * SneakBack); float bestSeen = float.MaxValue;
        foreach (var (back, side) in new[] { (1f, 0f), (1f, 0.8f), (1f, -0.8f), (0.6f, 1.4f), (0.6f, -1.4f), (1.5f, 0f) })
        {
            var at = Clean(pAt - fwd * SneakBack * back + right * side * 1.5f);
            float seen = watchers.Sum(e => Seen(e, at));
            if (seen < bestSeen - 0.01f) { bestSeen = seen; best = at; }
        }
        if (watchers.Count > 0) SneakSpotsPicked++;
        return best;
    }

    List<EnemyAI> Watchers(Vector3 at) => Me.GetTree().GetNodesInGroup("enemy").OfType<EnemyAI>()
        .Where(e => IsInstanceValid(e) && !e.Dormant && e.Health != null && !e.Health.IsDead && e.State is AiState.Idle or AiState.Patrol or AiState.Suspicious or AiState.Search or AiState.GiveUp
                    && Flat(e.GlobalPosition - at).Length() <= 45f).ToList();

    /// <summary>How much this foe would see of a body standing here: 0 out of its cone or range, more the closer.</summary>
    public static float Seen(EnemyAI e, Vector3 at)
    {
        var to = Flat(at - e.GlobalPosition);
        float dist = to.Length();
        float range = e.Def.SightRange * Weather.SightMultAt(at);
        if (dist > range) return 0f;
        var f = Flat(e.Forward);
        bool cone = dist <= e.Def.NearSense || f.LengthSquared() > 1e-4f && to.LengthSquared() > 1e-4f && Mathf.RadToDeg(f.AngleTo(to)) <= e.Def.SightHalfAngleDeg;
        return cone ? 1f - dist / Mathf.Max(1f, range) + 0.1f : 0f;
    }

    // ------------------------------------------------------------------ fire, shelter, places
    Vector3? FireNear(Vector3 at)
    {
        foreach (var n in Me.GetTree().GetNodesInGroup("campfire"))
            if (n is Node3D f && IsInstanceValid(f) && Flat(f.GlobalPosition - at).Length() <= FireLook) return f.GlobalPosition with { Y = at.Y };
        var fire = ElementSense.Fires().Where(c => c.Cells <= 12 && Flat(c.Centre - at).Length() <= FireLook).OrderBy(c => Flat(c.Centre - at).Length()).FirstOrDefault();
        return fire == null ? null : fire.Centre with { Y = at.Y };   // a small fire only: nobody sits by a wildfire
    }

    Vector3? ShelterNear(Vector3 at)
    {
        if (Weather.StateAt(Me.GlobalPosition) is { Shelter: false, Wet: false }) return Me.GlobalPosition;   // already under cover
        for (float r = 3f; r <= ShelterLook; r += 3f)
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.Tau / 8f;
                var c = at + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r;
                var s = Weather.StateAt(c);
                if (!s.Shelter && !s.Wet) return c;
            }
        return null;
    }

    static string KindNear(Vector3 at)
    {
        if (WorldMap.PlayerAt?.Invoke() is not (float x, float z)) return "";
        if (WorldMap.RegionAt(x, z)?.Id == "lucendra") return "town";
        foreach (var pl in WorldMap.Places)
        {
            float dist = new Vector2(pl.X - x, pl.Z - z).Length();
            if (pl.Kind == "settlement" && dist <= SettlementReach) return "settlement";
            if (pl.Kind == "camp" && dist <= CampReach) return "camp";
        }
        return "";
    }

    void PlaceTick(Vector3 _)
    {
        if (WorldMap.PlayerAt?.Invoke() is not (float x, float z)) return;
        foreach (var pl in WorldMap.Places)
        {
            if (_placesSeen.Contains(pl.Id) || new Vector2(pl.X - x, pl.Z - z).Length() > PlaceReach) continue;
            _placesSeen.Add(pl.Id);
            string flag = $"companion.{Who}.field.place.{pl.Id}";
            if (StoryFlags.Has(flag)) continue;
            if (CompanionField.Say(Who, "place." + pl.Id, Me) || CompanionField.Say(Who, "kind." + pl.Kind, Me)) { StoryFlags.Set(flag); PlaceLines++; }
        }
    }
}
