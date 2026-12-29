using System.Collections.Generic;
using System.Text.Json;
using Godot;
using Remiris.Combat;
using Remiris.Inventory;
using Remiris.Player;
using Remiris.Shared;

namespace Remiris.Characters;

/// <summary>v9 art thread [DRAFT]: key-pose clips for this rig (data/anim/rig_clips.json, made by the vault's
/// Claude/art/tools/anim/rig_clips.py), after Oriid's notes on 12/03: "the player is moving stiffly" and "we need
/// animations for the left and right handed".
/// - Locomotion: idle, walk, run, sprint, back, strafe both ways and turn in place, blended by speed and direction and
///   sampled on the gait phase, replacing the plain sine swing. In combat with a weapon out, the fighting stance and its
///   guarded shuffle.
/// - Combat: every weapon string step, the Tight grip light and heavy, block, parry and the power-hand press, in two
///   sides: HR_R_* for a weapon in the right hand and HR_L_* (the mirror) for a weapon in the left. The side comes from
///   the hand that holds the weapon. A string step plays over the step's own windup / active / recover (combat keeps
///   the frame counts).
/// The combat thread can drive any clip by name with <see cref="PlayClip"/>; <see cref="Clip"/> says what shaped the
/// pose this frame. <see cref="UseClips"/> = false gives the old procedural poses back.</summary>
public partial class HumanRig
{
    public sealed class RigClip
    {
        public string Name = "", Unit = "time", Note = "";
        public bool Loop;
        /// <summary>Emotes: upper body only (the legs keep the rig's own pose).</summary>
        public bool Upper;
        /// <summary>Emotes: once past the end, loop from here to the end (an intro, then a held loop). -1 = none.</summary>
        public float LoopFrom = -1f;
        /// <summary>Emotes: body height offset per key (m), or null.</summary>
        public float[] RootY;
        /// <summary>Story and idle clips (art 12/04): body tilt per key (radians, x = pitch, z = roll about the feet), or null.
        /// Lying down (sleeping, a fallen body) rolls the whole figure onto the ground.</summary>
        public Vector3[] RootRot;
        public float Length = 1f;
        public float[] U = System.Array.Empty<float>();
        public float[][] V = System.Array.Empty<float[]>();
        public readonly Dictionary<string, float> Events = new();
        public float End => U.Length > 0 ? U[^1] : 0f;
    }

    public const string ClipPath = "res://data/anim/rig_clips.json";
    /// <summary>Pose sheets and tests: hold this clip's pose at <see cref="PreviewU"/> (null = play as usual).</summary>
    public string PreviewClip;
    public float PreviewU;
    public static bool UseClips = true;
    static Dictionary<string, RigClip> _clips;
    static readonly string[] Channels = { "HipsX", "SpineX", "SpineY", "ChestX", "HeadX", "HeadY", "ShLX", "ShLZ", "ShRX", "ShRZ", "ElL", "ElR", "ThLX", "ThLZ", "ThRX", "ThRZ", "KnL", "KnR", "HipDrop", "SpineZ" };
    static readonly int[] ArmChannels = { Joint.ShLX, Joint.ShLZ, Joint.ShRX, Joint.ShRZ, Joint.ElL, Joint.ElR };
    static readonly int[] LegChannels = { Joint.HipsX, Joint.ThLX, Joint.ThLZ, Joint.ThRX, Joint.ThRZ, Joint.KnL, Joint.KnR, Joint.HipDrop };

    public static IReadOnlyDictionary<string, RigClip> Clips { get { LoadClips(); return _clips; } }
    public static bool HasClip(string name) => Clips.ContainsKey(name ?? "");

    /// <summary>The clip that shaped this frame's pose ("" = procedural).</summary>
    public string Clip { get; private set; } = "";
    /// <summary>"R" or "L": the hand that holds the weapon (the clips' side). Two hands and no weapon read as "R".</summary>
    public string WeaponSide => _p?.Inventory?.WeaponHand == EquipSlot.LeftHand && _p.Inventory.TwoHandedEquipped != true ? "L" : "R";

    static void LoadClips()
    {
        if (_clips != null) return;
        _clips = new Dictionary<string, RigClip>();
        if (!FileAccess.FileExists(ClipPath)) return;
        try
        {
            using var doc = JsonDocument.Parse(FileAccess.GetFileAsString(ClipPath));
            foreach (var c in doc.RootElement.GetProperty("clips").EnumerateArray())
            {
                var clip = new RigClip
                {
                    Name = c.GetProperty("name").GetString(),
                    Unit = c.TryGetProperty("unit", out var u) ? u.GetString() : "time",
                    Loop = c.TryGetProperty("loop", out var l) && l.GetBoolean(),
                    Note = c.TryGetProperty("note", out var n) ? n.GetString() : "",
                    Upper = c.TryGetProperty("upper", out var up) && up.GetBoolean(),
                    LoopFrom = c.TryGetProperty("loop_from", out var lf) ? lf.GetSingle() : -1f,
                };
                var us = new List<float>(); var vs = new List<float[]>(); var ry = new List<float>(); var rr = new List<Vector3>(); bool anyRot = false;
                foreach (var k in c.GetProperty("keys").EnumerateArray())
                {
                    var v = new float[Joint.Count];
                    for (int i = 0; i < v.Length; i++) v[i] = float.NaN;
                    foreach (var p in k.GetProperty("v").EnumerateObject())
                    {
                        int i = System.Array.IndexOf(Channels, p.Name);
                        if (i >= 0) v[i] = p.Value.GetSingle();
                    }
                    us.Add(k.GetProperty("u").GetSingle()); vs.Add(v);
                    if (k.TryGetProperty("root_y", out var r)) ry.Add(r.GetSingle());
                    float rx = k.TryGetProperty("root_rx", out var rxe) ? rxe.GetSingle() : 0f, rz = k.TryGetProperty("root_rz", out var rze) ? rze.GetSingle() : 0f;
                    anyRot |= rx != 0f || rz != 0f; rr.Add(new Vector3(rx, 0f, rz));
                }
                if (ry.Count == us.Count && ry.Count > 0) clip.RootY = ry.ToArray();
                if (anyRot) clip.RootRot = rr.ToArray();
                // a channel keyed somewhere is keyed everywhere (holds its last value, then its first)
                for (int ch = 0; ch < Joint.Count; ch++)
                {
                    float last = float.NaN;
                    foreach (var v in vs) if (float.IsNaN(v[ch])) v[ch] = last; else last = v[ch];
                    float first = float.NaN;
                    foreach (var v in vs) if (!float.IsNaN(v[ch])) { first = v[ch]; break; }
                    foreach (var v in vs) if (float.IsNaN(v[ch])) v[ch] = first;
                }
                clip.U = us.ToArray(); clip.V = vs.ToArray();
                clip.Length = c.TryGetProperty("length", out var len) ? len.GetSingle() : clip.End;
                if (c.TryGetProperty("events", out var ev)) foreach (var e in ev.EnumerateObject()) clip.Events[e.Name] = e.Value.GetSingle();
                _clips[clip.Name] = clip;
            }
        }
        catch (System.Exception e) { GD.PushWarning($"[HumanRig] rig clips: {e.Message}"); }
    }

    /// <summary>The pose at <paramref name="u"/> (clip units), smooth through the keys (Catmull-Rom). Channels the clip
    /// does not key are NaN.</summary>
    public static void Sample(RigClip c, float u, float[] into)
    {
        int n = c.U.Length;
        if (n == 0) { for (int i = 0; i < into.Length; i++) into[i] = float.NaN; return; }
        float end = c.End;
        if (c.Loop && end > 0f) u = Mathf.PosMod(u, end); else u = Mathf.Clamp(u, c.U[0], end);
        int k = 0;
        while (k < n - 2 && u > c.U[k + 1]) k++;
        if (n == 1) { System.Array.Copy(c.V[0], into, Joint.Count); return; }
        float u0 = c.U[k], u1 = c.U[k + 1];
        float t = u1 > u0 ? Mathf.Clamp((u - u0) / (u1 - u0), 0f, 1f) : 0f;
        var p0 = c.V[k > 0 ? k - 1 : c.Loop ? (n >= 3 ? n - 2 : 0) : 0];
        var p1 = c.V[k]; var p2 = c.V[k + 1];
        var p3 = c.V[k + 2 < n ? k + 2 : c.Loop ? (n >= 3 ? 1 : n - 1) : n - 1];
        float t2 = t * t, t3 = t2 * t;
        for (int i = 0; i < Joint.Count; i++)
        {
            if (float.IsNaN(p1[i])) { into[i] = float.NaN; continue; }
            into[i] = 0.5f * (2f * p1[i] + (-p0[i] + p2[i]) * t + (2f * p0[i] - 5f * p1[i] + 4f * p2[i] - p3[i]) * t2 + (-p0[i] + 3f * p1[i] - 3f * p2[i] + p3[i]) * t3);
        }
    }

    readonly float[] _s0 = new float[Joint.Count], _s1 = new float[Joint.Count];

    /// <summary>Blend a clip into the targets: weight per channel group (upper body, legs).</summary>
    bool Blend(string name, float u, float upper = 1f, float legs = 1f)
    {
        if (!Clips.TryGetValue(name, out var c)) return false;
        Sample(c, u, _s0);
        for (int i = 0; i < Joint.Count; i++)
        {
            if (float.IsNaN(_s0[i])) continue;
            float w = System.Array.IndexOf(LegChannels, i) >= 0 ? legs : upper;
            if (w <= 0f) continue;
            _target[i] = w >= 1f ? _s0[i] : Mathf.Lerp(_target[i], _s0[i], w);
        }
        Clip = name;
        return true;
    }

    // ---- driven by name (the combat thread, story beats) ----
    string _forced = ""; float _forcedT, _forcedSpeed = 1f;
    /// <summary>Play a clip by name from its start (time-unit clips run in seconds, phase clips over 0.6 s per phase).
    /// Returns false when there is no such clip.</summary>
    public bool PlayClip(string name, float speed = 1f)
    {
        if (!HasClip(name)) return false;
        _forced = name; _forcedT = 0f; _forcedSpeed = speed;
        return true;
    }
    public void StopClip() => _forced = "";

    bool ForcedClip(float d)
    {
        if (_forced.Length == 0 || !Clips.TryGetValue(_forced, out var c)) return false;
        _forcedT += d * _forcedSpeed;
        float u = c.Unit == "phase" ? _forcedT / 0.6f : c.Unit == "cycle" ? _forcedT : _forcedT;
        if (!c.Loop && u >= c.End) { _forced = ""; return false; }
        return Blend(c.Name, u);
    }

    // ---- co-op Signals emotes (art thread 12/04): HR_EM_<id>, played by CoopInteract.ClipPlayer ----
    /// <summary>The clip time for <paramref name="t"/> seconds into an emote: a loop clip wraps, a loop_from clip plays its
    /// intro once then loops its tail, any other clip holds its last key.</summary>
    public static float EmoteU(RigClip c, float t)
    {
        float end = c.End;
        if (c.LoopFrom >= 0f && t > end && end > c.LoopFrom) return c.LoopFrom + Mathf.PosMod(t - c.LoopFrom, end - c.LoopFrom);
        return t;
    }

    /// <summary>Body height (m) of an emote clip at clip time <paramref name="u"/> (0 when it keys none).</summary>
    /// <summary>The body tilt at u (story and idle clips that lie down); zero for clips without one.</summary>
    public static Vector3 RootRotAt(RigClip c, float u)
    {
        if (c.RootRot == null || c.U.Length == 0) return Vector3.Zero;
        if (u <= c.U[0]) return c.RootRot[0];
        for (int i = 0; i < c.U.Length - 1; i++)
            if (u <= c.U[i + 1])
            {
                float k = c.U[i + 1] > c.U[i] ? (u - c.U[i]) / (c.U[i + 1] - c.U[i]) : 1f;
                return c.RootRot[i].Lerp(c.RootRot[i + 1], k * k * (3f - 2f * k));
            }
        return c.RootRot[^1];
    }

    public static float RootYAt(RigClip c, float u)
    {
        if (c.RootY == null || c.U.Length == 0) return 0f;
        if (u <= c.U[0]) return c.RootY[0];
        for (int i = 0; i < c.U.Length - 1; i++)
            if (u <= c.U[i + 1])
            {
                float k = c.U[i + 1] > c.U[i] ? (u - c.U[i]) / (c.U[i + 1] - c.U[i]) : 1f;
                return Mathf.Lerp(c.RootY[i], c.RootY[i + 1], k * k * (3f - 2f * k));
            }
        return c.RootY[^1];
    }

    /// <summary>Tests and pose sheets: where the body's root is heading (the emote clips' root_y lands here).</summary>
    public Vector3 RootPosTarget => _rootPosT;

    /// <summary>Pose the body from emote clip <paramref name="name"/> at <paramref name="t"/> seconds (the co-op wheel's
    /// pose layer calls this after the rig's own pose; root rotation stays as the caller set it, the body's height comes
    /// from the clip's root_y). False when clips are off or there is no such clip, so the caller's code pose plays.</summary>
    public bool PlayEmote(string name, float t)
    {
        if (!UseClips || !Clips.TryGetValue(name ?? "", out var c)) return false;
        float u = EmoteU(c, t);
        Blend(c.Name, u, 1f, c.Upper ? 0f : 1f);
        if (c.RootY != null) _rootPosT = new Vector3(0f, RootYAt(c, u), 0f);
        if (c.RootRot != null) _rootRotT = RootRotAt(c, u);
        return true;
    }

    // ---- locomotion ----
    float _yawPrev = float.NaN, _yawRate;
    readonly float[] _s2 = new float[Joint.Count];
    static readonly Dictionary<string, float> _swing = new();

    /// <summary>A cycle clip's thigh swing (rad): the most its left thigh reaches forward.</summary>
    static float SwingOf(string name)
    {
        if (_swing.TryGetValue(name, out float a)) return a;
        a = 0f;
        if (Clips.TryGetValue(name, out var c)) foreach (var v in c.V) if (!float.IsNaN(v[Joint.ThLX])) a = Mathf.Max(a, v[Joint.ThLX]);
        return _swing[name] = a;
    }

    // Body feel (12/16): how the walk / run / sprint / back cycles are read.
    // The clips key the left thigh as A*sin(2*pi*u) with the knee folded over u 0.25..0.75, so played with u rising the
    // foot was LIFTED while it travelled back and DOWN while it swung forward: every step ran backwards (the meter read
    // the planted foot moving forward at 1.4 to 1.9 times the body's speed). The cycle is now read the other way, and each
    // leg on its own clock:
    //   stance  the first Duty of the leg's cycle: straight leg from +A to -A, timed so the foot moves back over the
    //           ground at an even speed (it stays where it was put down)
    //   swing   the rest: the folded leg comes forward
    // A Duty under one half leaves both feet off the ground between steps (a run's flight), which is what lets a long
    // stride keep a believable step rate at this game's speeds.
    float _legCL, _legCR, _duty = 0.5f;
    /// <summary>Share of a leg's cycle spent on the ground this frame (0.5 = a walk, less = a run with flight).</summary>
    public float GaitDuty => _duty;
    /// <summary>Metres per step the gait is timed for this frame.</summary>
    public float GaitStride { get; private set; } = Constants.HumanStrideWalk;
    /// <summary>Foot plants counted since the rig was built, and which foot the last one was (for step sounds and tests).</summary>
    public int Steps { get; private set; }
    public bool LastStepLeft { get; private set; }

    /// <summary>Clip time for one leg at <paramref name="c"/> of its cycle (0 = touch-down); swing = the clip's thigh
    /// reach. The stance covers the thigh arc the foot can really hold the ground over (GaitStanceArc); the rest of the
    /// clip's reach forward and trail behind happens in the air.</summary>
    static float LegU(float c, float duty, float swing)
    {
        if (swing < 0.03f) return c < duty ? 1.25f - 0.5f * c / duty : 0.75f - 0.5f * (c - duty) / (1f - duty);
        float arc = Mathf.Min(swing, Constants.GaitStanceArc);
        float delta = Mathf.Asin(arc / swing) / Mathf.Tau;
        if (c < duty)
        {
            float th = Mathf.Asin(Mathf.Sin(arc) * (1f - 2f * c / duty));
            return 1f + Mathf.Asin(Mathf.Clamp(th / swing, -1f, 1f)) / Mathf.Tau;
        }
        return 1f - delta - (1f - 2f * delta) * (c - duty) / (1f - duty);
    }

    static bool LeftLeg(int i) => i is Joint.ThLX or Joint.ThLZ or Joint.KnL;
    static bool RightLeg(int i) => i is Joint.ThRX or Joint.ThRZ or Joint.KnR;

    /// <summary>Blend a forward / back cycle clip with each leg on its own clock (see above); the body keeps even time.</summary>
    bool BlendGait(string name, float upper, float legs)
    {
        if (!Clips.TryGetValue(name, out var c)) return false;
        float a = SwingOf(name);
        Sample(c, 1f + _duty * 0.5f - _legCL, _s0);
        Sample(c, LegU(_legCL, _duty, a), _s1);
        Sample(c, LegU(_legCR, _duty, a) - 0.5f, _s2);
        for (int i = 0; i < Joint.Count; i++)
        {
            float v = LeftLeg(i) ? _s1[i] : RightLeg(i) ? _s2[i] : _s0[i];
            if (float.IsNaN(v)) continue;
            float w = System.Array.IndexOf(LegChannels, i) >= 0 ? legs : upper;
            if (w <= 0f) continue;
            _target[i] = w >= 1f ? v : Mathf.Lerp(_target[i], v, w);
        }
        Clip = name;
        return true;
    }

    /// <summary>The blend weights the cycle clips get at this speed (the same numbers LocoClips uses).</summary>
    static void GaitWeights(float hs, float walk, float sprintN, out float toWalk, out float toRun)
    {
        toWalk = Mathf.Clamp((hs - 0.15f) / 0.5f, 0f, 1f);
        toRun = Mathf.Clamp((hs / Mathf.Max(0.1f, walk) - 0.5f) / 0.45f, 0f, 1f);
    }

    /// <summary>Stride and duty for this speed: the step rate rises gently with speed (GaitCadence*), the stride is what
    /// that leaves, and the stance lasts just as long as the planted foot can stay put (its reach over the stride).</summary>
    float GaitShape(float hs, float fwd, float side, float walk, float sprintN, bool child)
    {
        bool back = fwd < -0.1f && Mathf.Abs(fwd) >= Mathf.Abs(side) * 0.7f;
        GaitWeights(hs, walk, sprintN, out float toWalk, out float toRun);
        float swing = back ? SwingOf("HR_loco_back") * toWalk
            : Mathf.Lerp(Mathf.Lerp(SwingOf("HR_loco_walk") * toWalk, SwingOf("HR_loco_run"), toRun), SwingOf("HR_loco_sprint"), sprintN > 0.05f ? sprintN : 0f);
        float leg = Mathf.Max(0.3f, LegLength);
        float reach = 2f * leg * Mathf.Sin(Mathf.Min(swing, Constants.GaitStanceArc)) * Constants.GaitReachScale;   // ground the planted foot covers in one stance
        float cadence = Constants.GaitCadenceBase + Constants.GaitCadencePerSpeed * hs;   // steps per second
        float stride = Mathf.Max(hs, 0.5f) / cadence * (child ? 0.7f : 1f);
        if (!UseClips || Clips.Count == 0 || swing < 0.02f) { _duty = 0.5f; return GaitStride = Mathf.Max(stride, 0.3f); }
        stride = Mathf.Max(stride, reach);
        _duty = Mathf.Clamp(reach / (2f * stride), Constants.GaitDutyMin, 0.5f);
        return GaitStride = stride;
    }

    /// <summary>Each leg's place in its own cycle from the gait phase (mid-stance stays where it always was), and the
    /// step count.</summary>
    void LegClocks()
    {
        float cl = Mathf.PosMod((GaitPhase - Mathf.Pi) / Mathf.Tau + _duty * 0.5f, 1f);
        float cr = Mathf.PosMod(cl + 0.5f, 1f);
        // a plant: the leg's clock wraps (forward) or crosses back under zero (backing up)
        if (Mathf.Abs(cl - _legCL) > 0.5f) { Steps++; LastStepLeft = true; }
        if (Mathf.Abs(cr - _legCR) > 0.5f) { Steps++; LastStepLeft = false; }
        _legCL = cl; _legCR = cr;
    }

    /// <summary>The legs of a forward or backward gait, solved from where the feet should be (body feel 12/16).
    /// Planted: the ankle runs straight back under the hip at the body's own speed (the stride over the stance), so the
    /// foot stays on the spot it came down on. In the air: it lifts, trails, folds and comes forward to the next
    /// touch-down, higher and longer the faster the pace. The hips sink a little through each step and rise through the
    /// flight between steps. Thigh and knee come from the two-bone solve, so a foot neither slides, floats nor dips
    /// under the floor. <paramref name="w"/> fades it in from standing (the clips keep the hip sway, the arms and spine).</summary>
    void GaitLegs(float w, float hs)
    {
        StanceSolved = false;
        if (w <= 0f || KneeL == null) return;
        float lt = ThighLength, ls = ShinLength, len = lt + ls;
        if (lt < 0.1f || ls < 0.1f) return;
        float top = len * Constants.GaitLegStraight;
        float half = Mathf.Min(_duty * GaitStride, top * 0.6f);          // half the ground the planted foot covers
        // the foot lands a little ahead of the hip and leaves well behind it, the heel peeling up before the toe goes
        float ahead = half * (1f - Constants.GaitStanceShift), heel = Constants.GaitHeelLift * Mathf.Clamp(half / 0.3f, 0f, 1f);
        float h0 = Mathf.Sqrt(top * top - ahead * ahead);                 // hip height at touch-down (leg nearly straight)
        float pace = Mathf.Clamp((hs - 1f) / Mathf.Max(1f, Constants.SprintSpeed - 1f), 0f, 1f);
        float size = Mathf.Clamp(len / (ThighLen + ShinLen), 0.7f, 1.2f);   // shorter legs lift and rise less (12/29 body variety)
        float lift = size * Mathf.Lerp(Constants.GaitLiftWalk, Constants.GaitLiftSprint, pace * pace), trail = Mathf.Lerp(0.02f, Constants.GaitTrailSprint, pace);
        // the hips: one height for both legs (at most one is planted)
        float h = h0 + FlightArc() * size * Constants.GaitFlightRise * (1f - 2f * _duty);
        float cs = _legCL < _duty ? _legCL : _legCR < _duty ? _legCR : -1f;
        if (cs >= 0f) h = h0 - Constants.GaitStanceDip * Mathf.Sin(Mathf.Pi * cs / _duty) * Mathf.Clamp(half / 0.3f, 0f, 1f);
        foreach (var (c, th, kn) in new[] { (_legCL, Joint.ThLX, Joint.KnL), (_legCR, Joint.ThRX, Joint.KnR) })
        {
            float z, y;
            if (c < _duty)
            {
                float tau = c / _duty, off = Mathf.Clamp((tau - 0.55f) / 0.45f, 0f, 1f);
                z = ahead - 2f * half * tau; y = heel * off * off; StanceSolved = true;
            }
            else
            {
                float t = (c - _duty) / (1f - _duty), e = t * t * (3f - 2f * t);
                z = (ahead - 2f * half) + 2f * half * e - trail * Mathf.Sin(Mathf.Pi * t) * (1f - t) * 2f;
                y = heel * (1f - t) * (1f - t) + lift * Mathf.Sin(Mathf.Pi * Mathf.Pow(t, 0.7f));
            }
            float up = h - y;
            float dist = Mathf.Clamp(Mathf.Sqrt(z * z + up * up), Mathf.Abs(lt - ls) + 0.08f, len * 0.999f);
            float knee = Mathf.Acos(Mathf.Clamp((lt * lt + ls * ls - dist * dist) / (2f * lt * ls), -1f, 1f));
            float lead = Mathf.Acos(Mathf.Clamp((lt * lt + dist * dist - ls * ls) / (2f * lt * dist), -1f, 1f));
            _target[th] = Mathf.Lerp(_target[th], Mathf.Atan2(z, up) + lead, w);
            _target[kn] = Mathf.Lerp(_target[kn], -(Mathf.Pi - knee), w);
        }
        _target[Joint.HipDrop] = Mathf.Lerp(_target[Joint.HipDrop], h - len, w);
    }
    float ThighLength => Skinned?.ThighLength ?? KneeL?.Position.Length() ?? 0.42f;
    float ShinLength => Skinned?.ShinLength ?? Mathf.Max(0.1f, _shinTip - 0.06f);
    /// <summary>Hip to ankle with the leg straight (m).</summary>
    public float LegLength => ThighLength + ShinLength;
    /// <summary>A planted leg came from the solve this frame (tests).</summary>
    public bool StanceSolved { get; private set; }

    /// <summary>How far through the flight between two steps the body is (0 when a foot is down).</summary>
    float FlightArc()
    {
        if (_duty >= 0.495f) return 0f;
        float h = Mathf.PosMod(_legCL, 0.5f);   // both legs share the half cycle
        if (h < _duty) return 0f;
        return Mathf.Sin(Mathf.Pi * (h - _duty) / (0.5f - _duty));
    }

    /// <summary>Full-body locomotion from the clips (grounded, standing up). True when it posed the rig.</summary>
    bool LocoClips(float d, float hs, float fwd, float side, float walk, float sprintN)
    {
        if (!UseClips || Clips.Count == 0) return false;
        float yaw = (_visual ?? (Node3D)_p).GlobalRotation.Y;   // the model's facing (it can turn apart from the body)
        if (!float.IsNaN(_yawPrev) && d > 0f)
            _yawRate = Mathf.Lerp(_yawRate, Mathf.AngleDifference(_yawPrev, yaw) / d, 1f - Mathf.Exp(-10f * d));
        _yawPrev = yaw;
        var cb = _p.Combat;
        bool stance = _p.InCombat && cb != null && !cb.Unarmed;
        string sideTag = WeaponSide;
        float u = GaitPhase / Mathf.Tau;
        if (hs < 0.15f)
        {
            if (Mathf.Abs(_yawRate) > 1.2f && Blend(_yawRate > 0f ? "HR_loco_turn_L" : "HR_loco_turn_R", _t)) return true;
            return stance ? Blend($"HR_{sideTag}_stance", _t) : Blend("HR_loco_idle", _t);
        }
        // speed: idle -> walk (to half the run speed) -> run -> sprint
        float sn = hs / Mathf.Max(0.1f, walk);
        GaitWeights(hs, walk, sprintN, out float toWalk, out float toRun);
        // the guarded shuffle only fits a creep: past that the legs take real steps under the guard (it slid at any pace)
        float shuffle = stance && sn < 0.85f ? 1f - Mathf.Clamp((hs - Constants.GaitShuffleMax) / 0.8f, 0f, 1f) : 0f;
        if (shuffle >= 1f) { Blend("HR_loco_idle", _t); Blend($"HR_{sideTag}_stance_walk", u, 1f, toWalk); return true; }
        Blend("HR_loco_idle", _t);
        bool back = fwd < -0.1f && Mathf.Abs(fwd) >= Mathf.Abs(side) * 0.7f;
        bool strafe = !back && Mathf.Abs(side) > Mathf.Abs(fwd) * 1.2f;
        if (back) BlendGait("HR_loco_back", toWalk, toWalk);
        else if (strafe) Blend(side > 0f ? "HR_loco_strafe_R" : "HR_loco_strafe_L", u, toWalk, toWalk);
        else
        {
            BlendGait("HR_loco_walk", toWalk, toWalk);
            if (toRun > 0f) BlendGait("HR_loco_run", toRun, toRun);
            if (sprintN > 0.05f) BlendGait("HR_loco_sprint", sprintN, sprintN);
            Clip = sprintN > 0.5f ? "HR_loco_sprint" : toRun > 0.5f ? "HR_loco_run" : "HR_loco_walk";
        }
        if (!strafe) GaitLegs(toWalk * (1f - shuffle), hs); else StanceSolved = false;
        if (shuffle > 0f) Blend($"HR_{sideTag}_stance_walk", u, shuffle, shuffle * toWalk);
        if (stance) Blend($"HR_{sideTag}_stance", _t, 0.6f, 0f);   // weapon held ready while moving
        return true;
    }

    // ---- combat ----
    static string ClassTag(Remiris.Items.ItemDefinition w) => (w?.Class ?? Remiris.Items.WeaponClass.None) switch
    {
        Remiris.Items.WeaponClass.Slash => "slash",
        Remiris.Items.WeaponClass.Pierce => "pierce",
        Remiris.Items.WeaponClass.Jab => "jab",
        Remiris.Items.WeaponClass.Blunt => "blunt",
        _ => "unarmed",
    };

    /// <summary>The clip for the swing under way: HR_&lt;side&gt;_&lt;class&gt;_&lt;n&gt;_&lt;move&gt; on the Loose grip,
    /// HR_&lt;side&gt;_two_light|two_heavy on the Tight grip.</summary>
    public string StepClipName(StanceCombat cb)
    {
        if (cb == null) return "";
        string side = WeaponSide;
        if (cb.StrikeSwing) return $"HR_{side}_unarmed_{StrikeClip(cb.LastStepName)}";   // combat overhaul: style strikes on the fist clips
        if (cb.Grip == Grip.Tight || cb.CurrentMaulSwing != StanceCombat.MaulSwing.None)
            return cb.CurrentMaulSwing == StanceCombat.MaulSwing.Heavy || cb.MaulCharging ? $"HR_{side}_two_heavy" : $"HR_{side}_two_light";
        string move = (cb.LastStepName ?? "").ToLowerInvariant().Replace(' ', '_');
        return $"HR_{side}_{ClassTag(cb.Weapon)}_{cb.ComboStep + 1}_{move}";
    }

    /// <summary>Which fist clip a style strike borrows until it has its own: kicks and knees kick, wide blows cross, the rest punch.</summary>
    public static string StrikeClip(string move)
    {
        string m = (move ?? "").ToLowerInvariant();
        if (m.Contains("knee") || m.Contains("sweep") || m.Contains("heel") || m.Contains("kick")) return "3_kick";
        if (m.Contains("cross") || m.Contains("hook") || m.Contains("hammer") || m.Contains("shoulder") || m.Contains("throw")) return "2_cross";
        return "1_punch";
    }

    /// <summary>A swing from the clips: the step's clip over windup (0-1), active (1-2) and recover (2-3); legs follow
    /// the footwork when standing and keep the stride when running. A weave flares the power hand.</summary>
    bool ClipStep(StanceCombat cb, CombatPhase phase, float f, float runN)
    {
        if (!UseClips) return false;
        string name = StepClipName(cb);
        if (!HasClip(name)) return false;
        float u = (phase == CombatPhase.Windup ? 0f : phase == CombatPhase.Active ? 1f : 2f) + Mathf.Clamp(f, 0f, 1f);
        if (cb.MaulCharging) u = 1f;   // the heavy holds the top of its windup while charging
        Blend(name, u, 1f, 1f - runN);
        // same pose names as the key-pose path, so readers of Pose (tests, feedback) see the step and phase
        MoveKey = cb.LastStepName ?? "";
        Pose = $"move-{MoveKey.ToLowerInvariant().Replace(' ', '-')}-{phase.ToString().ToLowerInvariant()}";
        OffHandFlare = cb.CurrentWeave != null || cb.WeavePending;
        if (OffHandFlare && cb.Grip != Grip.Tight && Clips.TryGetValue($"HR_{WeaponSide}_power_press", out var press))
        {   // the power hand only (the weapon arm keeps swinging)
            Sample(press, press.Events.TryGetValue("press", out var at) ? at + 0.05f : 0.25f, _s1);
            int[] off = WeaponSide == "R" ? new[] { Joint.ShLX, Joint.ShLZ, Joint.ElL } : new[] { Joint.ShRX, Joint.ShRZ, Joint.ElR };
            foreach (int i in off) if (!float.IsNaN(_s1[i])) _target[i] = _s1[i];
        }
        return true;
    }

    /// <summary>Block (held) and the parry beat right after a block press.</summary>
    bool ClipGuard()
    {
        if (!UseClips) return false;
        string side = WeaponSide;
        float since = _p.SinceBlockPress;
        if (since < 0.5f && Blend($"HR_{side}_parry", since, 1f, 0.6f)) { Pose = "parry"; return true; }
        if (Blend($"HR_{side}_block", _t, 1f, 0.5f)) { Pose = "block"; return true; }
        return false;
    }
}
