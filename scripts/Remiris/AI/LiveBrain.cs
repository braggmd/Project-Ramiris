using System.Collections.Generic;
using System.Diagnostics;
using Godot;
using Remiris.Characters;
using Remiris.Shared;
using Remiris.Tuning;

namespace Remiris.AI;

/// <summary>
/// P0-P3 and the leader orders, on the enemies that already exist. The one enemy brain: every EnemyAI and YardActor
/// frame asks here first, and falls through to its base tick (EnemyAI.BaseTick, YardActor.BaseTick) when no yield,
/// lapse or leader order owns the frame. (v10 recentering removed the ai.live_brain rollback switch.)
/// </summary>
public static class LiveBrain
{
    /// <summary>Leader orders (P4): the shortest tell a duel order shows, and how long a Harsh burst's extra slot lasts.</summary>
    public const float TellMin = 0.4f;
    public const float BurstSeconds = 2f; // PROTOTYPE s
    public static int Flankers { get; private set; }
    static ulong _flanker;   // the one body holding the flank slot; freed when that body is gone or forgotten
    static ulong _flankSince;   // when the slot was taken (physics frame, so game time); it lapses after FlankHoldSeconds so a flanker left over elsewhere can't hold it
    public const float FlankHoldSeconds = 3f; // PROTOTYPE s: one flanker at a time, for this long
    public static float LastFrameMs { get; private set; }
    public static float PeakFrameMs { get; private set; }

    sealed class Binding
    {
        public Node Body;
        public string Type = "thrall";
        public bool Human;
        public bool Kid;
        public bool HadController;
        public bool ForcedGone;
        public bool ControllerGone;
        public float LostFor;
        public string Lapse = "controlled";
        public string WasLapse = "controlled";
        public bool Yielded;
        public bool Disarmed;
        public bool Dead;
        public YieldChoice? Choice;
        public MoraleBand Band = MoraleBand.Steady;
        public float Seen, Own = 1f, Witness;
        public bool ScareSet;
        public string Order = "";
        public float Since;
        public float Tell;
        public bool Parryable;
        public bool Cancelled;
        public bool Aborted;
        public int ExtraSlots;
        public bool Healing;
        public bool Healed;
        public Vector3 Origin;
        public bool SquadNoted;
        public Label3D Tag;
    }

    static readonly Dictionary<ulong, Binding> _by = new();
    static ulong _frame;
    static double _accum;
    static readonly Stopwatch _watch = new();

    public static void ResetPerf() { LastFrameMs = PeakFrameMs = 0f; _accum = 0; _frame = 0; }

    public static void Forget(Node body)
    {
        if (body == null) return;
        ulong id = (ulong)body.GetInstanceId();
        if (_flanker == id) { _flanker = 0; Flankers = 0; }
        _by.Remove(id);
    }

    public static bool Yielded(Node body) => Of(body)?.Yielded == true;
    public static bool Disarmed(Node body) => Of(body)?.Disarmed == true;
    public static bool DeadFromYield(Node body) => Of(body)?.Dead == true;
    public static MoraleBand BandOf(Node body) => Of(body)?.Band ?? MoraleBand.Steady;
    public static string LapseOf(Node body) => Of(body)?.Lapse ?? "controlled";
    public static float TellOf(Node body) => Of(body)?.Tell ?? 0f;
    public static bool Parryable(Node body) => Of(body)?.Parryable == true;
    public static bool Cancelled(Node body) => Of(body)?.Cancelled == true;
    public static bool Aborted(Node body) => Of(body)?.Aborted == true;
    public static int ExtraSlots(Node body) => Of(body)?.ExtraSlots ?? 0;
    public static bool Healing(Node body) => Of(body)?.Healing == true;
    public static string TagOf(Node body) => Of(body)?.Tag?.Text ?? "";
    public static bool TagDrawn(Node body) => Of(body)?.Tag?.Visible == true;
    public static string OrderOf(Node body) => Of(body)?.Order ?? "";
    public static int Registered => _by.Count;

    public static void SetKid(Node body, bool kid)
    {
        if (body == null) return;
        var b = Bind(body);
        b.Kid = kid;
        if (kid) b.Human = false;
    }

    public static void SetScare(Node body, float seen, float own, float witness)
    {
        if (body == null) return;
        var b = Bind(body);
        b.Seen = seen;
        b.Own = own;
        b.Witness = witness;
        b.ScareSet = true;
        var next = HumanMorale.Band(seen, own, witness);
        if (next != b.Band) Remiris.Audio.AiSfx.Play(b.Type, "morale");
        b.Band = next;
        Paint(b);
        AiDecisionLog.Note(b.Type, "morale " + next);
    }

    public static bool ForceLapse(Node body)
    {
        if (body == null) return false;
        var b = Bind(body);
        string next = ControlLapse.Phase(b.Type, 99f);
        if (next is not ("stall" or "scatter" or "rampage" or "feral")) return false;
        if (next != b.Lapse) Remiris.Audio.AiSfx.Play(b.Type, "lapse");
        b.Lapse = next;
        b.WasLapse = next;
        b.LostFor = 99f;
        b.ControllerGone = true;
        Paint(b);
        AiDecisionLog.Note(b.Type, "lapse " + next);
        return true;
    }

    public static void DropController(Node body)
    {
        if (body == null) return;
        var b = Bind(body);
        b.HadController = true;
        b.ForcedGone = true;
    }

    public static bool Offer(Node body, YieldChoice choice)
    {
        if (body == null) return false;
        var b = Bind(body);
        var result = HumanYield.Offer(b.Human, b.Kid, b.Type, choice);
        if (!result.Allowed || result.FakeSurrender)
        {
            b.Yielded = false;
            return false;
        }
        b.Yielded = true;
        b.Choice = choice;
        b.Disarmed = choice == YieldChoice.Disarm;
        b.Dead = choice == YieldChoice.Kill;
        Remiris.Audio.AiSfx.Play(b.Type, "yield");
        if (choice == YieldChoice.Kill) Kill(body);
        Paint(b);
        AiDecisionLog.Note(b.Type, "yield " + choice);
        return true;
    }

    public static void Command(Node body, string order, bool harsh = true, bool adult = true, bool vsKid = false)
    {
        if (body == null) return;
        var b = Bind(body);
        b.Order = order ?? "";
        b.Since = 0f;
        b.Tell = 0.45f;
        b.Parryable = order == "duel";
        b.Cancelled = false;
        b.Aborted = false;
        b.Healed = false;
        b.Healing = false;
        b.ExtraSlots = 0;
        b.Origin = body is Node3D n ? n.GlobalPosition : Vector3.Zero;
        if (order == "duel") Remiris.Audio.AiSfx.Play(b.Type, "tell");
        if (order == "flank")
        {
            bool lapsed = _flanker == 0 || GodotObject.InstanceFromId(_flanker) == null
                          || Engine.GetPhysicsFrames() - _flankSince > (ulong)(FlankHoldSeconds * Engine.PhysicsTicksPerSecond);
            if (Flankers >= 1 && !lapsed) { b.Order = ""; return; }
            Flankers = 1;
            _flanker = (ulong)body.GetInstanceId();
            _flankSince = Engine.GetPhysicsFrames();
            Remiris.Audio.AiSfx.Play(b.Type, "flank");
        }
        if (order == "burst" && harsh && adult && !vsKid && !b.Kid) b.ExtraSlots = 1;
        AiDecisionLog.Note(b.Type, "order " + b.Order);
        if (order == "retreat")
        {
            b.Healing = b.Human && !b.Kid;
            Remiris.Audio.AiSfx.Play(b.Type, "retreat");
        }
        Paint(b);
    }

    public const string FreeMeta = "brain_free";
    public static bool TryOwn(Node body, float dt)
    {
        if (body == null || !GodotObject.IsInstanceValid(body)) return false;
        if (body.HasMeta(FreeMeta)) return false;   // 12/16: a staged duel runs on the foe's own brain (the Festival stair's Pack Hunter, no Warden to lose)
        OpenFrame();
        _watch.Restart();
        var b = Bind(body);
        NoteController(b);
        if (b.ControllerGone && b.Type is "pack" or "hulk") b.LostFor += dt;
        b.Lapse = ControlLapse.Phase(b.Type, b.LostFor);
        if (b.Lapse != b.WasLapse && b.Lapse is "stall" or "scatter" or "rampage" or "feral")
            Remiris.Audio.AiSfx.Play(b.Type, "lapse");
        b.WasLapse = b.Lapse;
        if (b.ScareSet)
        {
            var band = HumanMorale.Band(b.Seen, b.Own, b.Witness);
            if (band != b.Band) Remiris.Audio.AiSfx.Play(b.Type, "morale");
            b.Band = band;
        }
        Score(b);
        NoteSquad(b);
        if (b.Order != "") b.Since += dt;
        Paint(b);
        bool owned = Apply(b, dt);
        _watch.Stop();
        _accum += _watch.Elapsed.TotalMilliseconds;
        return owned;
    }

    static void OpenFrame()
    {
        ulong frame = Engine.GetPhysicsFrames();
        if (frame == _frame) return;
        if (_frame != 0)
        {
            LastFrameMs = (float)_accum;
            if (LastFrameMs > PeakFrameMs) PeakFrameMs = LastFrameMs;
        }
        _frame = frame;
        _accum = 0;
        AiRegistry.Clear();
        foreach (var b in _by.Values)
        {
            if (b.Body is not Node3D n || !GodotObject.IsInstanceValid(n)) continue;
            var entry = AiRegistry.Add(b.Type, n.GlobalPosition, AiFaction.GymA, b.Kid);
            entry.Human = b.Human;
            entry.Yielded = b.Yielded;
        }
        AiClaims.Tick(1f / 60f);
    }

    static Binding Bind(Node body)
    {
        ulong id = (ulong)body.GetInstanceId();
        if (_by.TryGetValue(id, out var have)) return have;
        var b = new Binding { Body = body, Origin = body is Node3D n ? n.GlobalPosition : Vector3.Zero };
        if (body is EnemyAI e)
        {
            b.Type = e.Kind switch
            {
                EnemyAI.ThrallKind.PackHunter => "pack",
                EnemyAI.ThrallKind.Hulk => "hulk",
                EnemyAI.ThrallKind.Warden => "warden",
                _ => e.IsHandler ? "guard" : "thrall",
            };
            b.Human = e.IsHandler;
        }
        else if (body is YardActor)
        {
            b.Type = "guard";
            b.Human = true;
        }
        _by[id] = b;
        return b;
    }

    static Binding Of(Node body) => body != null && _by.TryGetValue((ulong)body.GetInstanceId(), out var b) ? b : null;

    static void NoteController(Binding b)
    {
        if (b.ForcedGone) { b.ControllerGone = true; return; }
        if (b.Body is not EnemyAI e) return;
        bool lead = e.Lead != null && GodotObject.IsInstanceValid(e.Lead) && e.Lead.State != AiState.Dead;
        bool chain = e.ChainedTo != null && GodotObject.IsInstanceValid(e.ChainedTo) && e.ChainedTo.State != AiState.Dead;
        if (lead || chain) b.HadController = true;
        if (b.HadController && !lead && !chain) b.ControllerGone = true;
    }

    static void Score(Binding b)
    {
        if (b.Body is not Node3D n) return;
        var player = Remiris.Coop.PlayableRoster.Nearest(n.GlobalPosition)?.Body
            ?? Remiris.Coop.PlayableRoster.Seat1(n.GetTree()) as Node3D ?? n.GetTree()?.GetFirstNodeInGroup("player") as Node3D;
        if (player == null) return;
        AiScore.Score(n.GlobalPosition, player.GlobalPosition, b.Human ? 2f : 1f, b.Body is EnemyAI e && e.State == AiState.Strike, 1);
    }

    static void NoteSquad(Binding b)
    {
        if (b.SquadNoted || b.Body is not EnemyAI e || e.Lead == null) return;
        b.SquadNoted = true;
        AiSquads.Author("live-" + e.GetInstanceId(), (ulong)e.Lead.GetInstanceId(), (ulong)e.GetInstanceId());
    }

    static bool Apply(Binding b, float dt)
    {
        if (b.Body is EnemyAI enemy && enemy.State is AiState.Dead) return false;
        if (b.Body is EnemyAI swinging && swinging.State is AiState.Windup or AiState.Strike or AiState.Recover && b.Order != "duel")
            return false;
        if (b.Yielded) return Hold(b, Vector3.Zero);
        if (b.Order == "duel")
        {
            if (b.Body is EnemyAI e && e.State == AiState.Staggered) { b.Cancelled = true; b.Order = ""; b.Parryable = false; return false; }
            if (b.Since < b.Tell)
            {
                if (b.Body is EnemyAI wind && wind.State != AiState.Windup) wind.Enter(AiState.Windup);
                return Hold(b, Vector3.Zero);
            }
            b.Order = "";
            return false;
        }
        if (b.Order == "flank")
        {
            if (b.Since >= b.Tell)
            {
                float moved = b.Body is Node3D n ? n.GlobalPosition.DistanceTo(b.Origin) : 0f;
                if (moved < 0.75f) b.Aborted = true;
                b.Order = "";
                return false;
            }
            return Hold(b, Vector3.Zero);
        }
        if (b.Order == "burst")
        {
            if (b.Since > b.Tell + BurstSeconds) b.ExtraSlots = 0;
            return false;
        }
        if (b.Order == "retreat")
        {
            if (b.Healing && !b.Healed) { Heal(b.Body, 6f); b.Healed = true; }
            var away = Away(b.Body);
            Step(b, away, 2f);
            if (b.Since > b.Tell) b.Order = "";
            return true;
        }
        if (b.Lapse == "stall") return Hold(b, Vector3.Zero);
        if (b.Lapse == "scatter") return Step(b, Away(b.Body), 2f);
        if (b.Lapse == "rampage" && b.Body is EnemyAI hulk && !hulk.Unleashed) hulk.BrainUnleash();
        return false;
    }

    static bool Hold(Binding b, Vector3 dir)
    {
        if (b.Body is EnemyAI e)
        {
            e.BrainWish(dir, 0f);
            e.BrainLook();
            return true;
        }
        if (b.Body is YardActor y)
        {
            y.Velocity = Vector3.Zero;
            if (b.Yielded && y.GetNodeOrNull<Label3D>("Tag") == null && b.Tag != null) { }
            return true;
        }
        return false;
    }

    static bool Step(Binding b, Vector3 dir, float speed)
    {
        if (b.Body is EnemyAI e)
        {
            e.BrainWish(dir, speed);
            e.BrainLook();
            return true;
        }
        if (b.Body is YardActor y)
        {
            var flat = new Vector3(dir.X, 0f, dir.Z);
            if (flat.LengthSquared() > 0.01f)
            {
                y.Velocity = flat.Normalized() * speed;
                y.MoveAndSlide();
            }
            return true;
        }
        return false;
    }

    static Vector3 Away(Node body)
    {
        if (body is not Node3D n) return Vector3.Right;
        var player = Remiris.Coop.PlayableRoster.Nearest(n.GlobalPosition)?.Body
            ?? Remiris.Coop.PlayableRoster.Seat1(n.GetTree()) as Node3D ?? n.GetTree()?.GetFirstNodeInGroup("player") as Node3D;
        var away = player == null ? Vector3.Right : n.GlobalPosition - player.GlobalPosition;
        away.Y = 0f;
        return away.LengthSquared() < 0.01f ? Vector3.Right : away.Normalized();
    }

    static void Heal(Node body, float amount)
    {
        if (body is EnemyAI e) e.Health?.Heal(amount);
        else body.GetNodeOrNull<HealthComponent>("HealthComponent")?.Heal(amount);
    }

    static void Kill(Node body)
    {
        if (body is EnemyAI e) e.Health?.Damage(10000f, null);
        else body.GetNodeOrNull<HealthComponent>("HealthComponent")?.Damage(10000f, null);
    }

    static void Paint(Binding b)
    {
        if (b.Body is not Node3D n || !GodotObject.IsInstanceValid(n)) return;
        if (b.Tag == null)
        {
            b.Tag = new Label3D
            {
                Name = "LiveBrainTag",
                Position = new Vector3(0f, 2.4f, 0f),
                FontSize = 28,
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                Modulate = new Color(0.95f, 0.9f, 0.7f),
            };
            n.AddChild(b.Tag);
            b.Tag.Visible = false;
        }
        string text = b.Band.ToString().ToUpperInvariant();
        if (b.Yielded) text = "YIELD " + (b.Choice?.ToString().ToUpperInvariant() ?? "");
        else if (b.Order == "duel") text = "TELL";
        else if (b.Order == "flank") text = "FLANK";
        else if (b.Lapse == "scatter") text = "SCATTER";
        else if (b.Lapse == "rampage") text = "RAMPAGE";
        else if (b.Lapse == "feral") text = "FERAL";
        else if (b.Order is "rally" or "encircle" or "focus" or "regroup") text = b.Order.ToUpperInvariant();
        bool focus = b.Body != null && Remiris.Shared.DebugSettings.AiFocusId == (ulong)b.Body.GetInstanceId();
        bool shown = AiDebugOverlay.IsShown;
        bool compact = shown && Remiris.Shared.DebugSettings.AiAllCompact && !focus;
        if (compact) text = b.Type + " " + text;
        b.Tag.Text = text;
        b.Tag.Visible = Remiris.Shared.DebugSettings.AiBrainLabels || shown && (focus || Remiris.Shared.DebugSettings.AiAllCompact);
    }
}
