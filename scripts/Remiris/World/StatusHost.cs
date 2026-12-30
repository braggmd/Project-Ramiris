using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Characters;
using Remiris.Field;
using Remiris.Shared;
using Remiris.Tuning;

namespace Remiris.World;

/// <summary>
/// Status container on a prop or dummy (BUILD_CONTEXT.md §7 StatusHost). All applies go through <see cref="StatusRules"/>.
/// Also owns the placeholder status visuals: an aura light, a status label, burn/charge/steam particles and an overlay
/// shell for revealed (x-ray) / bound (green) / charred (dark).
/// </summary>
public partial class StatusHost : Node
{
    [Export] public MaterialKind Material = MaterialKind.Debris;
    /// <summary>Comma-separated statuses present at spawn, e.g. "wet".</summary>
    [Export] public string InitialStatuses = "";
    [Export] public float LabelHeight = 1.0f;
    /// <summary>v5: living, organic host (dummies, NPCs). Ice frost only bites organics; frost deals damage over time.</summary>
    [Export] public bool Organic = false;
    public bool Living => Organic && HealthComponent.FindOn(Body) != null;
    public bool IsAlly => Body != null && Body.IsInGroup("ally");
    public bool IsStunned => Has(StatusIds.Stunned);
    public int FrostTicks { get; private set; }
    /// <summary>0 is ambient, 1 is as hot as this material gets. PROTOTYPE.</summary>
    public float Heat { get; private set; }
    public bool Expanded { get; private set; }
    public bool Contracted { get; private set; }
    public string ThermalText => $"{20f + Heat * 880f:0} C";
    public static event Action<StatusHost> OnExpanded;
    public static event Action<StatusHost> OnContracted;
    bool _ignited;

    public class Entry { public int Stacks; public float Remaining; public bool Permanent; }
    readonly Dictionary<string, Entry> _active = new();
    public IReadOnlyDictionary<string, Entry> Active => _active;
    public event Action<StatusHost, string, bool> OnStatusChanged;   // (host, id, added)
    public int BurnTicks { get; private set; }
    public int ScorchTicks { get; private set; }
    /// <summary>Per-stack burn rate from the last direct hit. 0 uses the flat burn DPS.</summary>
    public float BurnPerStack { get; private set; }

    public Node3D Body => GetParent<Node3D>();
    /// <summary>Movement multiplier from statuses (frozen = ice skin slows). Read by anything that moves itself.</summary>
    public float SlowMultiplier => Has(StatusIds.Frozen) ? LiveTuning.FrozenSlowMult : 1f;
    /// <summary>The surface tint currently shown (null = none).</summary>
    public string TintStatus { get; private set; }
    public Color TintColor { get; private set; }
    public bool TintVisible => _overlays.Count > 0 && _overlays[0].Visible;
    float _baseDamp = -1f;
    public MaterialProfile Profile => MaterialProfiles.Get(Material);

    float _tick;
    readonly List<KeyValuePair<string, Entry>> _scratch = new();

    /// <summary>v9 perf pass: at most this many hosts run their damage tick (burn, scorch, frost) on one physics frame.
    /// A whole chilled pack used to tick on the same frame (about 3 ms once a second). The rest wait a frame or two,
    /// keeping their clocks, so a lone host ticks exactly on time and twenty spread over five frames (83 ms at worst).</summary>
    public const int TicksPerFrame = 4;
    static ulong _slotFrame; static int _slotsUsed;
    static bool TakeTickSlot()
    {
        ulong f = Engine.GetPhysicsFrames();
        if (f != _slotFrame) { _slotFrame = f; _slotsUsed = 0; }
        if (_slotsUsed >= TicksPerFrame) return false;
        _slotsUsed++;
        return true;
    }
    Label3D _label;
    OmniLight3D _aura;
    GpuParticles3D _fire, _sparks, _steam;
    readonly List<MeshInstance3D> _overlays = new();
    readonly List<MeshInstance3D> _rims = new();
    StandardMaterial3D _overlayMat, _rimMat;

    public static readonly List<StatusHost> All = new();

    public override void _EnterTree() => All.Add(this);
    public override void _ExitTree() => All.Remove(this);

    public override void _Ready()
    {
        foreach (var s in InitialStatuses.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            StatusRules.Apply(this, s);
        CallDeferred(MethodName.BuildVisuals);
    }

    void BuildVisuals()
    {
        var body = Body;
        if (body == null) return;
        _label = new Label3D { VisibilityRangeEnd = 45f, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, FontSize = 28, OutlineSize = 8, Position = new Vector3(0, LabelHeight, 0), NoDepthTest = false,
            VerticalAlignment = VerticalAlignment.Bottom };   // playtest r4: one status a line, growing upward (no words on top of each other)
        body.AddChild(_label);
        _aura = PolarityFx.Light(Colors.White, 0f, 3f);
        _aura.Position = new Vector3(0, LabelHeight * 0.5f, 0);
        _aura.Visible = false;
        body.AddChild(_aura);
        _fire = PolarityFx.Particles(PolarityVisuals.Status(StatusIds.Burn), 40, 0.9f, 1.5f, Vector3.Up * 2f, 0.35f, false, 0f, 0.22f, 25f);
        _sparks = PolarityFx.Particles(PolarityVisuals.Status(StatusIds.Charged), 24, 0.35f, 3f, Vector3.Zero, 0.4f, false, 0f, 0.08f);
        _steam = PolarityFx.Particles(PolarityVisuals.Status(StatusIds.Steam), 30, 1.2f, 1f, Vector3.Up * 1.5f, 0.4f, false, 0f, 0.3f, 30f);
        foreach (var p in new[] { _fire, _sparks, _steam }) { p.Emitting = false; p.Visible = false; p.Position = new Vector3(0, LabelHeight * 0.4f, 0); body.AddChild(p); }

        _overlayMat = PolarityFx.Glow(Colors.White, 1.5f, 0.35f);
        _rimMat = PolarityFx.Glow(PolarityVisuals.SealGold, 1.2f, PolarityVisuals.ShroudRim.A);
        _rimMat.CullMode = BaseMaterial3D.CullModeEnum.Front;   // back faces only -> reads as a rim outline
        foreach (var mi in body.GetChildren().OfType<MeshInstance3D>().ToList())
        {
            if (mi.Name == "SightCone") continue;   // 12/29: a burning or frozen foe painted its whole 25 m sight cone on the ground
            var o = new MeshInstance3D { Mesh = mi.Mesh, Transform = mi.Transform, MaterialOverride = _overlayMat, Visible = false };
            o.Scale = mi.Scale * 1.05f;
            body.AddChild(o);
            _overlays.Add(o);
            var rim = new MeshInstance3D { Mesh = mi.Mesh, Transform = mi.Transform, MaterialOverride = _rimMat, Visible = false };
            rim.Scale = mi.Scale * 1.12f;
            body.AddChild(rim);
            _rims.Add(rim);
        }
        RefreshVisuals();
    }

    public bool Has(string id) => _active.ContainsKey(id);

    /// <summary>Keep the stun status at least this many seconds. Does not shorten a longer stun.</summary>
    public void EnsureStun(float seconds)
    {
        if (seconds <= 0.02f) return;
        float scale = Mathf.Max(0.001f, StatusRules.DurationScale);
        if (!_active.ContainsKey(StatusIds.Stunned)) Set(StatusIds.Stunned, 1, seconds / scale);
        else if (_active[StatusIds.Stunned].Remaining < seconds) _active[StatusIds.Stunned].Remaining = seconds;
        RefreshVisuals();
    }
    public int Stacks(string id) => _active.TryGetValue(id, out var e) ? e.Stacks : 0;
    public string TopThermal() => Has(StatusIds.Burn) ? StatusIds.Burn : Has(StatusIds.Smolder) ? StatusIds.Smolder : Has(StatusIds.Heated) ? StatusIds.Heated : null;
    public ApplyResult Apply(string id, int stacks = 1) { var r = StatusRules.Apply(this, id, stacks); RefreshVisuals(); return r; }

    /// <summary>Raw set, used only by StatusRules.</summary>
    internal void Set(string id, int stacks, float duration)
    {
        bool added = !_active.ContainsKey(id);
        _active[id] = new Entry { Stacks = stacks, Remaining = duration * StatusRules.DurationScale, Permanent = duration <= 0f };
        if (id == StatusIds.Bound && Body is RigidBody3D rb) { rb.FreezeMode = RigidBody3D.FreezeModeEnum.Static; rb.Freeze = true; }
        if (id == StatusIds.Frozen && Body is RigidBody3D rf)
        {
            if (_baseDamp < 0f) _baseDamp = rf.LinearDamp;
            rf.LinearDamp = _baseDamp + LiveTuning.FrozenLinearDamp;
        }
        if (added) OnStatusChanged?.Invoke(this, id, true);
    }

    public void Remove(string id)
    {
        if (!_active.Remove(id)) return;
        if (id == StatusIds.Bound && Body is RigidBody3D rb) { rb.Freeze = false; rb.Sleeping = false; }
        if (id == StatusIds.Frozen && Body is RigidBody3D rf && _baseDamp >= 0f) rf.LinearDamp = _baseDamp;
        OnStatusChanged?.Invoke(this, id, false);
        RefreshVisuals();
    }

    /// <summary>v6: set a status with an explicit duration (Aqua's timed Wet, Black Ice freezes) and refresh the visuals.</summary>
    public void SetTimed(string id, int stacks, float duration) { Set(id, stacks, duration); RefreshVisuals(); }

    /// <summary>Drop every status this host owns. Does not apply expire-into residue, and zeroes the tick clock so a burn or frost interval cannot fire on the next frame.</summary>
    public void ClearAll()
    {
        _tick = 0f;
        foreach (var k in _active.Keys.ToList()) Remove(k);
    }

    public void AbsorbHeat(float d, float rate)
    {
        if (HealthComponent.FindOn(Body) is { IsDead: true }) return;
        var t = MaterialProfiles.Thermal(Material);
        Heat = Mathf.Min(1f, Heat + (t.Conductivity / Mathf.Max(0.05f, t.Capacity)) * rate * d);
        NoteThermal(t);
    }

    /// <summary>The same conductivity and capacity, toward cold. Heat and cold share one signed temperature, so they offset.</summary>
    public void NeutralizeThermal()
    {
        Heat = 0f;
        _ignited = false;
        Remove(StatusIds.Burn);
        Remove(StatusIds.Smolder);
        Remove(StatusIds.Heated);
        Remove(StatusIds.Chilled);
        Remove(StatusIds.Frozen);
        RefreshVisuals();
    }

    public void AbsorbCold(float d, float rate)
    {
        if (HealthComponent.FindOn(Body) is { IsDead: true }) return;
        var t = MaterialProfiles.Thermal(Material);
        Heat = Mathf.Max(-1f, Heat - (t.Conductivity / Mathf.Max(0.05f, t.Capacity)) * rate * d);
        NoteThermal(t);
    }

    void NoteThermal(MaterialProfiles.ThermalTraits t)
    {
        if (!_ignited && t.IgniteAt >= 0f && Heat >= t.IgniteAt && Profile.Flammable)
        {
            _ignited = true;
            for (int i = 0; i < 6 && !Has(StatusIds.Burn); i++) Apply(StatusIds.HeatWrite);
        }
        if (Heat < 0f && Has(StatusIds.Burn))
        {
            _ignited = false;
            Remove(StatusIds.Burn);
        }
        if (!Expanded && t.ExpandAt >= 0f && Heat >= t.ExpandAt)
        {
            Expanded = true;
            OnExpanded?.Invoke(this);
        }
        float freezeAt = LiveTuning.Get("hoarfrost.freeze_at", Constants.HoarfrostFreezeAt);
        bool wetFreeze = Has(StatusIds.Wet) && Heat <= -freezeAt * 0.5f;
        if (Heat <= -freezeAt || wetFreeze)
        {
            if (Has(StatusIds.Wet)) Remove(StatusIds.Wet);
            if (!Has(StatusIds.Frozen)) Apply(StatusIds.Frozen);
        }
        else if (Heat <= -0.2f && !Has(StatusIds.Frozen) && !Has(StatusIds.Chilled))
            Apply(StatusIds.Chilled);
        if (Heat > -0.05f)
        {
            Remove(StatusIds.Frozen);
            Remove(StatusIds.Chilled);
        }
        if (!Contracted && t.ExpandAt >= 0f && Heat <= -t.ExpandAt)
        {
            Contracted = true;
            OnContracted?.Invoke(this);
        }
        RefreshVisuals();
    }

    public override void _PhysicsProcess(double delta) { long fc = Remiris.Playtest.FrameCost.Begin(); Timed_PhysicsProcess(delta); Remiris.Playtest.FrameCost.End(Remiris.Playtest.FrameCost.Bodies, fc); }   // v9 perf pass: per-system meter
    void Timed_PhysicsProcess(double delta)
    {
        float d = (float)delta;
        bool hot = Remiris.Field.HeatWave.Heating(Body.GlobalPosition);
        bool cold = Remiris.Field.HeatWave.Chilling(Body.GlobalPosition);
        if (!hot && !cold && Mathf.Abs(Heat) > 0f)
        {
            var t = MaterialProfiles.Thermal(Material);
            float step = t.CoolPerSecond * d;
            Heat = Mathf.Abs(Heat) <= step ? 0f : Heat - Mathf.Sign(Heat) * step;
            if (Heat < 0.15f)
            {
                _ignited = false;
                if (Has(StatusIds.Burn))
                {
                    Remove(StatusIds.Burn);
                    if (!Has(StatusIds.Charred)) Apply(StatusIds.Charred);
                }
            }
            if (Heat > -0.05f) { Remove(StatusIds.Frozen); Remove(StatusIds.Chilled); }
        }
        bool changed = false;
        _scratch.Clear();
        foreach (var kv in _active) _scratch.Add(kv);   // v9 perf pass: a reused list, not a ToList() a frame per host
        foreach (var (id, e) in _scratch)
        {
            if (e.Permanent) continue;
            e.Remaining -= d;
            if (e.Remaining > 0f) continue;
            Remove(id);
            if (StatusRules.ExpiresInto.TryGetValue(id, out var into))
                StatusRules.Apply(this, into);
            changed = true;
        }
        _tick += d;
        if (_tick >= LiveTuning.StatusTickInterval && TakeTickSlot())
        {
            _tick = 0f;
            if (Has(StatusIds.Burn)) BurnTick();
            if (Has(StatusIds.Scorch)) ScorchTick();
            if (Organic && (Has(StatusIds.Chilled) || Has(StatusIds.Frozen))) FrostTick();
        }
        if (changed) RefreshVisuals();
    }

    /// <summary>Burn: damage over time + spread heat to flammable neighbours (BUILD_CONTEXT §7 "Spread on burn ticks").</summary>
    public void NoteBurnHit(float direct)
    {
        float share = LiveTuning.PyreBurnShare / Mathf.Max(0.05f, LiveTuning.PyreDirectShare);
        BurnPerStack = Mathf.Max(0f, direct) * share / Mathf.Max(0.25f, LiveTuning.BurnDuration);
    }

    /// <summary>Heat and wet (12/04, Oriid): fire hurts a wet or steaming body less (ElementTuning.WetFireScale),
    /// since the heat goes into drying it first. Combat multiplies a direct Pyre hit by this too.</summary>
    public float FireDamageScale => Has(StatusIds.Wet) || Has(StatusIds.Steam) ? Remiris.World.ElementTuning.WetFireScale : 1f;

    void BurnTick()
    {
        BurnTicks++;
        if (IsAlly && !Remiris.Field.FriendlyFire.On) return;   // playtest 12/10: a burning ally takes burn damage
        float dps = BurnPerStack > 0.01f ? BurnPerStack : LiveTuning.BurnDamagePerSecond;
        HealthComponent.FindOn(Body)?.Damage(dps * Mathf.Max(1, Stacks(StatusIds.Burn)) * LiveTuning.StatusTickInterval * FireDamageScale * Remiris.Field.FriendlyFire.Scale(this), Body);
        var pos = Body.GlobalPosition;
        foreach (var other in All.ToList())
        {
            if (other == this || !other.Profile.Flammable || !other.IsInsideTree()) continue;
            if (other.Body.GlobalPosition.DistanceTo(pos) <= LiveTuning.BurnSpreadRadius && other.TopThermal() == null)
                other.Apply(StatusIds.HeatWrite);
        }
    }

    void ScorchTick()
    {
        ScorchTicks++;
        if ((IsAlly && !Remiris.Field.FriendlyFire.On) || Profile.Flammable) return;
        float dps = LiveTuning.BurnDamagePerSecond * LiveTuning.ScorchRatio;
        HealthComponent.FindOn(Body)?.Damage(dps * Mathf.Max(1, Stacks(StatusIds.Scorch)) * LiveTuning.StatusTickInterval * FireDamageScale * Remiris.Field.FriendlyFire.Scale(this), Body);
    }

    /// <summary>v5 Ice: frost damage over time on organics while chilled / frozen (PROTOTYPE numbers).</summary>
    void FrostTick()
    {
        FrostTicks++;
        HealthComponent.FindOn(Body)?.Damage(Has(StatusIds.Frozen) ? LiveTuning.FrostDpsFrozen : LiveTuning.FrostDpsChilled, Body);
    }

    static Dictionary<string, string> _names;
    /// <summary>v9 playtest 12/03: the player-facing name of a status from data/text/status.json ("smolder" → "Smouldering").</summary>
    public static string DisplayName(string id)
    {
        if (_names == null)
        {
            _names = new();
            const string path = "res://data/text/status.json";
            if (FileAccess.FileExists(path))
                try
                {
                    using var doc = System.Text.Json.JsonDocument.Parse(FileAccess.GetFileAsString(path), new System.Text.Json.JsonDocumentOptions { CommentHandling = System.Text.Json.JsonCommentHandling.Skip, AllowTrailingCommas = true });
                    if (doc.RootElement.TryGetProperty("status", out var st))
                        foreach (var p in st.EnumerateObject())
                            if (p.Value.ValueKind == System.Text.Json.JsonValueKind.Object && p.Value.TryGetProperty("name", out var nm)) _names[p.Name] = nm.GetString();
                }
                catch (System.Text.Json.JsonException) { }
        }
        return id != null && _names.TryGetValue(id, out var n) ? n : id;
    }

    /// <summary>Lines in the status label now, and the label's top above the body's feet (barks sit above it).</summary>
    public int LabelLines { get; private set; }
    public float LabelTop => (_label != null ? _label.Position.Y : LabelHeight) + LabelLines * 28 * (_label?.PixelSize ?? 0.005f) * 1.25f;

    public void RefreshVisuals()
    {
        if (_label == null) return;
        var ids = _active.Keys.ToList();
        var lines = ids.Select(i => _active[i].Stacks > 1 ? $"{DisplayName(i)} \u00d7{_active[i].Stacks}" : DisplayName(i)).ToList();
        if (Mathf.Abs(Heat) > 0.02f) lines.Add(ThermalText);
        _label.Text = string.Join("\n", lines.Where(l => l.Length > 0));
        LabelLines = lines.Count(l => l.Length > 0);
        _label.Modulate = ids.Count > 0 ? PolarityVisuals.Status(Dominant(ids)) : Colors.White;
        if (ids.Count > 0)
        {
            var dom = Dominant(ids);
            _aura.LightColor = PolarityVisuals.Status(dom);
            _aura.LightEnergy = !PolarityVisuals.GlowingStates.Contains(dom) ? 0f : dom == StatusIds.Burn ? 3f : 1.5f;
        }
        else _aura.LightEnergy = 0f;
        Emit(_fire, Has(StatusIds.Burn) || Has(StatusIds.Smolder));
        _fire.AmountRatio = Has(StatusIds.Burn) ? 1f : 0.3f;
        Emit(_sparks, Has(StatusIds.Charged) || Has(StatusIds.Stunned));
        _sparks.AmountRatio = Has(StatusIds.Stunned) ? 1f : 0.6f;
        Emit(_steam, Has(StatusIds.Steam));
        _aura.Visible = _aura.LightEnergy > 0f;   // v9 draw-call pass: a dark light still costs every lit piece a pass on the compatibility renderer

        // Surface tint (art sheet v2: "tint the surface, not the object"): the highest-priority state colors a shell.
        string overlay = ids.Count > 0 ? Dominant(ids) : null;
        TintStatus = overlay;
        if (overlay != null)
        {
            var c = PolarityVisuals.Status(overlay);
            TintColor = c;
            bool glow = PolarityVisuals.GlowingStates.Contains(overlay);
            bool opaque = overlay is StatusIds.Charred or StatusIds.Frozen or StatusIds.Oil or StatusIds.Shrouded;
            _overlayMat.AlbedoColor = new Color(c, opaque ? 0.7f : 0.45f);
            _overlayMat.Emission = overlay == StatusIds.Oil ? PolarityVisuals.OilSheen : c;
            _overlayMat.EmissionEnergyMultiplier = glow ? 1.5f : overlay == StatusIds.Oil ? 0.6f : overlay is StatusIds.Frozen or StatusIds.Chilled ? 0.5f : 0f;
            _overlayMat.NoDepthTest = overlay == StatusIds.Revealed; // revealed = seen through walls
        }
        foreach (var r in _rims) r.Visible = overlay == StatusIds.Shrouded;
        foreach (var o in _overlays) o.Visible = overlay != null;
    }

    /// <summary>v9 draw-call pass: an idle emitter is hidden (each one is a draw call even with nothing alive), and shown
    /// again before it emits; a stopped one stays up for its particles' lifetime so they fade out as before.</summary>
    void Emit(GpuParticles3D p, bool on)
    {
        if (p == null) return;
        if (on) { p.Visible = true; p.Emitting = true; return; }
        if (!p.Emitting) { if (p.Visible && !_hiding.Contains(p)) p.Visible = false; return; }
        p.Emitting = false;
        if (!IsInsideTree()) { p.Visible = false; return; }
        _hiding.Add(p);
        GetTree().CreateTimer(p.Lifetime + 0.1).Timeout += () => { _hiding.Remove(p); if (IsInstanceValid(p) && !p.Emitting) p.Visible = false; };
    }
    readonly HashSet<GpuParticles3D> _hiding = new();

    static readonly string[] Priority =
    {
        StatusIds.Burn, StatusIds.Stunned, StatusIds.Smolder, StatusIds.Frozen, StatusIds.Charged, StatusIds.Bound, StatusIds.Shrouded, StatusIds.Revealed, StatusIds.Dazzled,
        StatusIds.Scorch, StatusIds.Heated, StatusIds.Steam, StatusIds.Chilled, StatusIds.Detuned, StatusIds.Wet, StatusIds.Oil, StatusIds.Charred,
    };
    static string Dominant(List<string> ids) => Priority.FirstOrDefault(ids.Contains) ?? ids[0];

    static readonly NodePath FindPath = "StatusHost";   // v9 perf pass: cached, a string path makes a new NodePath each call
    public static StatusHost FindOn(Node n)
    {
        if (n == null) return null;
        var h = n.GetNodeOrNull<StatusHost>(FindPath);
        if (h != null) return h;
        foreach (var c in n.GetChildren()) if (c is StatusHost sh) return sh;
        return null;
    }
}
