using Godot;
using Remiris.Field;
using Remiris.Shared;

namespace Remiris.AI;

/// <summary>What an enemy can sense about the player (implemented by PlayerController).</summary>
public interface IStealthTarget
{
    Node3D Body { get; }
    Vector3 SensePoint { get; }      // chest
    float NoiseRadius { get; }       // m this frame (sprint loud, crouch quiet, still = 0)
    bool Hidden { get; }             // crouched inside a HideSpot
    bool Catchable { get; }          // prologue: a child that can be caught
    bool Stunned => false;           // v5.3: only a stunned child can be grabbed
    bool Sprinting => false;
    bool IsHeld => false;            // v5.4: the kid is held (stun-grab or a Pack Hunter bite) - the next Hunter to reach it lunges         // v5.4: Thrall Wardens notice a sprinting child from further away
    bool StealthHeld => false;       // v5.5.1: stealth hold (silent; a hidden kid holding it isn't found by an inspection)
    void DragOut(Vector3 from) { }   // v5.5: a Thrall's pull-out drags the kid out of its hide spot
    void TakeHit(float damage, Vector3 knockback, Node source);
    /// <summary>v5.7 (Oriid): how easy the body is to spot (1 standing / crouching, StealthTuning.ProneVisibility prone).
    /// Scales sight range and how fast sight raises awareness.</summary>
    float Visibility => 1f;
    /// <summary>12/29 awareness: a grown player moving in a crouch. A foe senses them at its back only from very close
    /// (Constants.CrouchNearSense), so a careful player can get behind it.</summary>
    bool SneaksUp => false;
    /// <summary>12/29: a grown player upright in the open: thralls see them from further off than the child their eyes were
    /// tuned for (Constants.StandingThrallSight), and the night hides them only a little (Constants.StandingNightSight).</summary>
    bool StandsTall => false;
}

/// <summary>
/// v5.2 shared perception (Prologue Thralls and combat enemies). Sight: inside SightRange and the cone (or inside
/// NearSense all round), not hidden in a HideSpot, no mist cloud in between (Detection.MistBlocks), clear line of sight.
/// Seeing raises Awareness fast up close, slowly far away; hearing (target noise radius x HearingMult) raises it up to
/// 0.95 only (a sound makes a Thrall investigate, only sight confirms a chase); nothing sensed = it decays.
/// </summary>
public sealed class Perception
{
    public float Awareness;
    public bool Sees, Hears;
    /// <summary>12/16: a scripted duel: an unhidden target inside sight range is always seen (no dark, cone or wall).</summary>
    public bool ForceSight;
    PhysicsRayQueryParameters3D _ray;
    Node3D _rayFor;
    public Vector3 LastKnown;
    public bool HasLastKnown;
    public float SinceSeen = 99f;
    public string Blocked = "";       // why the last sight check failed: range / cone / hidden / mist / wall
    public string BlockedBy = "";
    /// <summary>v10 fix: sight passes other foes' bodies (off only to reproduce the old behaviour).</summary>
    /// <summary>Sight checks whose first hit was another foe's body (diagnostics).</summary>
    public static int FoeBlocks;
    public static bool SeeThroughFoes = OS.GetEnvironment("REMIRIS_SIGHT_OLD") != "1";     // v10: the collider that blocked a "wall" sight check (diagnostics)
    public int SightBreaks;           // seen -> not seen transitions caused by hiding or mist
    /// <summary>v5.3: the hide spot this enemy watched the target crawl into (while alert), and how long ago.</summary>
    public HideSpot SawHide;
    /// <summary>v5.5: where the target was last SEEN (hearing doesn't move it). A Pack Hunter that loses sight searches here.</summary>
    public Vector3 LastSeen;
    /// <summary>v5.5: false = hearing raises awareness but doesn't move LastKnown (a Pack Hunter chasing / searching after
    /// losing sight keeps going to where it last SAW the kid). Set by EnemyAI each tick.</summary>
    public bool HearingMovesTrack = true;
    /// <summary>v5.6 light level 0 (dark) .. 1 (lit) at a point (LightSystem.LevelAt in the plaza; 1.0 elsewhere). Dark = sight
    /// range x StealthTuning.DarknessSightRangeMult on that target.</summary>
    /// <summary>The default: everywhere lit. Restore to this one (StealthWorld.Paused tells it from a level's own light).</summary>
    public static readonly System.Func<Vector3, float> NoLight = _ => 1f;
    /// <summary>v10 polish (AI r11): the same default under the AI thread's name.</summary>
    public static readonly System.Func<Vector3, float> DefaultLight = NoLight;
    public static System.Func<Vector3, float> LightLevelAt = NoLight;
    /// <summary>Back to plain daylight everywhere (a level that set its own light and was not torn down cleanly).</summary>
    public static void ResetLight() => LightLevelAt = NoLight;
    /// <summary>v9 living world r7: the open world's light and dark on one target (StealthWorld.WorldSight: Shroud, lamps and
    /// fires at night, spotters). Null = 1.</summary>
    public static System.Func<Node3D, Vector3, Remiris.World.StatusHost, float> WorldSight;
    /// <summary>v9 living world r7: how much faster sight builds for this foe (StealthWorld: a wary or searching place).</summary>
    public static System.Func<Node3D, float> AwareMult;
    /// <summary>12/09 plan job 8: Stealth fruit on the tree slows how fast sight builds (Growth binds it).</summary>
    public static System.Func<float> HiddenMult;
    /// <summary>v9 world chemistry (12/04): smoke or steam thick enough to hide the target on this line (ElementStealth).
    /// Null = nothing in the way.</summary>
    public static System.Func<Vector3, Vector3, bool> SightVeil;
    public float LastSightMult { get; private set; } = 1f;
    /// <summary>v5.6: the sight-range multiplier used in the last sight check (0.5 = target in the dark).</summary>
    public float LastRangeMult { get; private set; } = 1f;
    public float SawHideAge = 99f;
    public int SawHides;
    static readonly NodePath HostPath = "StatusHost";   // r9 perf: no new path each look

    /// <summary>v10 fix (12/10): set by EnemyAI each tick. A foe already in the fight (chasing, circling, swinging, recovering or
    /// reeling) senses its quarry all round inside Constants.EngagedSenseRadius: a Pack Hunter that overshot its lunge, or was
    /// knocked round by a blow, no longer loses a player standing in the open behind it by "cone" (openai enc_2_01, lost=1).
    /// Walls, hiding, mist and smoke still block it.</summary>
    public bool Engaged;

    public void Reset() { Awareness = 0f; Sees = Hears = false; HasLastKnown = false; SinceSeen = 99f; Blocked = ""; SawHide = null; SawHideAge = 99f; }

    public bool CanSee(EnemyDef def, Node3D self, Vector3 eye, Vector3 fwd, IStealthTarget t, out float dist)
    {
        var at = t.SensePoint;
        var to = at - eye;
        dist = to.Length();
        if (ForceSight && !t.Hidden && dist <= def.SightRange) { Blocked = ""; LastRangeMult = 1f; return true; }   // 12/16: a staged duel (the Festival stair) never loses its foe to the dark
        // v5.6 light & shadow: a kid outside every lit area (or in a shadow pool) is seen from half as far
        LastRangeMult = (StealthTuning.DarknessAffectsSight && LightLevelAt(t.Body.GlobalPosition) < 0.5f ? StealthTuning.DarknessSightRangeMult : 1f) * t.Visibility * Remiris.World.Weather.SightMultAt(t.Body.GlobalPosition);   // v9 weather: weather and night outdoors
        if (WorldSight != null) LastRangeMult *= WorldSight(self, t.Body.GlobalPosition, t.Body.GetNodeOrNull<Remiris.World.StatusHost>(HostPath));   // v9 living world r7 (StealthWorld)
        // (a hide spot is a shadow pool: a kid who just crawled in reads as "hidden", not "dark", so a Thrall that saw it remembers the spot)
        float range = def.IsThrall && t.StandsTall ? Mathf.Max(def.SightRange, Constants.StandingThrallSight) : def.SightRange;
        if (dist > range * LastRangeMult) { Blocked = t.Hidden && dist <= def.SightRange ? "hidden" : t.Visibility < 1f ? "prone" : LastRangeMult < 1f ? "dark" : "range"; return false; }
        var flatTo = new Vector3(to.X, 0, to.Z); var flatF = new Vector3(fwd.X, 0, fwd.Z);
        float near = Engaged ? Mathf.Max(def.NearSense, Constants.EngagedSenseRadius) : t.SneaksUp ? Mathf.Min(def.NearSense, Constants.CrouchNearSense) : def.NearSense;
        bool inCone = dist <= near || (flatTo.LengthSquared() > 1e-4f && Mathf.RadToDeg(flatF.AngleTo(flatTo)) <= def.SightHalfAngleDeg);
        if (!inCone) { Blocked = "cone"; return false; }
        if (t.Hidden) { Blocked = "hidden"; return false; }
        if (FrostMist.BlocksSight(eye, at)) { Blocked = "frost"; return false; }
        if (Detection.MistBlocks(eye, at)) { Blocked = "mist"; return false; }
        if (SightVeil != null && SightVeil(eye, at)) { Blocked = "smoke"; return false; }   // v9 world chemistry: smoke and steam veils
        // v9 perf pass (12/04): one ray query per foe, reused every frame (was a new query and exclude list each look)
        if (_ray == null || _rayFor != self)
        {
            _ray = PhysicsRayQueryParameters3D.Create(eye, at);
            _ray.Exclude = new Godot.Collections.Array<Rid> { ((CollisionObject3D)self).GetRid() };
            _rayFor = self;
        }
        else { _ray.From = eye; _ray.To = at; }
        var q = _ray;
        var space = self.GetWorld3D().DirectSpaceState;
        var hit = space.IntersectRay(q);
        if (hit.Count > 0 && hit["collider"].AsGodotObject() is Node fb && fb != t.Body && fb.IsInGroup("enemy")) FoeBlocks++;
        // v10 fix (12/10): another foe's (or a companion's) body in the line is not a wall. A Warden used to lose a player in the open for a
        // tick whenever a Thrall of its own pack stepped between them (openai enc_2_01, lost=1, 3 runs in 5).
        for (int k = 0; k < 3 && SeeThroughFoes && hit.Count > 0 && hit["collider"].AsGodotObject() is Node n && n != t.Body && (n.IsInGroup("enemy") || n.IsInGroup("ally")); k++)
        {
            var past = PhysicsRayQueryParameters3D.Create(q.From, q.To, q.CollisionMask);   // same ray, same layers as the first check
            past.CollideWithAreas = q.CollideWithAreas; past.CollideWithBodies = q.CollideWithBodies; past.HitBackFaces = q.HitBackFaces; past.HitFromInside = q.HitFromInside;
            past.Exclude = new Godot.Collections.Array<Rid>(q.Exclude) { ((CollisionObject3D)n).GetRid() };
            q = past;
            hit = space.IntersectRay(q);
        }
        if (hit.Count > 0 && hit["collider"].AsGodotObject() != t.Body && Engaged && OtherLineClear(space, q, self, t)) hit.Clear();   // v10 fix (12/10)
        if (hit.Count > 0 && hit["collider"].AsGodotObject() != t.Body) { Blocked = "wall"; BlockedBy = (hit["collider"].AsGodotObject() as Node)?.Name ?? ""; return false; }
        Blocked = "";
        return true;
    }

    static readonly float[] TargetHeights = { 0.45f, 1.0f, 1.5f };
    /// <summary>v10 fix (12/10): one eye-to-chest ray is a thin thread. A Warden fighting at 1.5 m lost the player for a tick when that
    /// one line grazed a step or a block's edge while the rest of the body stood in plain view (openai enc_2_01, "wall by Block at
    /// 1.5 m"). A foe already in the fight also looks from chest height and at the target's feet, hips and head: any clear line
    /// sees it. A real wall blocks every line, so a player round a corner is still lost.</summary>
    static bool OtherLineClear(PhysicsDirectSpaceState3D space, PhysicsRayQueryParameters3D q, Node3D self, IStealthTarget t)
    {
        var body = t.Body.GlobalPosition;
        var froms = new[] { q.From, self.GlobalPosition + Vector3.Up * 1.0f };
        foreach (var from in froms)
            foreach (var h in TargetHeights)
            {
                var alt = PhysicsRayQueryParameters3D.Create(from, body + Vector3.Up * h, q.CollisionMask);
                alt.CollideWithAreas = q.CollideWithAreas; alt.CollideWithBodies = q.CollideWithBodies; alt.Exclude = q.Exclude;
                var r = space.IntersectRay(alt);
                if (r.Count == 0 || r["collider"].AsGodotObject() == t.Body) return true;
            }
        return false;
    }

    public void Tick(float d, EnemyDef def, Node3D self, Vector3 eye, Vector3 fwd, IStealthTarget t)
    {
        bool was = Sees;
        float dist = 99f;
        Sees = t != null && CanSee(def, self, eye, fwd, t, out dist);
        if (!was && Sees && t?.Body != null)
            Remiris.Debugging.SessionLog.Detection(self.Name, t.Body.GlobalPosition, t.Visibility);
        if (!Sees) dist = t == null ? 99f : eye.DistanceTo(t.SensePoint);
        if (was && !Sees && (Blocked == "hidden" || Blocked == "mist" || Blocked == "frost" || Blocked == "smoke")) SightBreaks++;
        // v5.3: seen crawling into a hide spot while alert -> remembered (the Thrall can pull the child out)
        if (was && !Sees && Blocked == "hidden" && Awareness >= 0.5f)
        {
            SawHide = HideSpot.At(t.Body.GlobalPosition); SawHideAge = 0f;
            if (SawHide != null) { SawHides++; LastKnown = t.Body.GlobalPosition; HasLastKnown = true; }
        }
        else SawHideAge += d;
        if (SawHide != null && (SawHideAge > StealthTuning.SawHideMemory || !t.Hidden || HideSpot.At(t.Body.GlobalPosition) != SawHide)) SawHide = null;
        Hears = t != null && !Sees && t.NoiseRadius > 0f && dist <= t.NoiseRadius * def.HearingMult * Remiris.World.Weather.HearMultAt(t.Body.GlobalPosition);   // v9 weather: rain and wind hide footsteps
        if (Sees)
        {
            LastSightMult = Mathf.Lerp(StealthTuning.DarknessSightMult, 1f, Mathf.Clamp(LightLevelAt(t.SensePoint), 0f, 1f));   // = 1.0 (hook)
            Awareness += d * Mathf.Lerp(def.SightRateNear, def.SightRateFar, Mathf.Clamp(dist / def.SightRange, 0f, 1f)) * LastSightMult * (AwareMult?.Invoke(self) ?? 1f) * (HiddenMult?.Invoke() ?? 1f);   // r7: wary or searching places see faster
            LastKnown = t.Body.GlobalPosition; HasLastKnown = true; SinceSeen = 0f; LastSeen = LastKnown;
        }
        else
        {
            SinceSeen += d;
            if (Hears)
            {
                Awareness = Mathf.Min(Mathf.Max(Awareness, 0f) + d * def.HearRate, Mathf.Max(Awareness, 0.95f));
                if (HearingMovesTrack) { LastKnown = t.Body.GlobalPosition; HasLastKnown = true; }
            }
            else Awareness -= d * def.AwarenessDecay;
        }
        Awareness = Mathf.Clamp(Awareness, 0f, 1f);
    }
}
