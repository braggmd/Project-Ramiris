using System;
using Godot;
using Remiris.Shared;

namespace Remiris.Field;

/// <summary>
/// Playtest 12/10 (Oriid: "every new power I select, the game sticks for a second"). The first time a power's look is
/// built, its materials, particles and shaders compile and its code runs for the first time, and that stalls a frame.
/// This builds every power's hand look, charge circle, impact, arc, ring and shot once in a small hidden viewport
/// right after the level loads, renders a few frames there, then frees it all. Later casts reuse the warm pipelines.
/// </summary>
public partial class PowerWarmup : Node
{
    public static int Runs { get; private set; }
    public static int Built { get; private set; }
    public static bool Done { get; private set; }
    /// <summary>Off for headless tests that count spawned effects.</summary>
    public static bool Enabled = true;

    SubViewport _vp;
    Node3D _root;
    int _frames;

    public static PowerWarmup Start(Node parent)
    {
        if (!Enabled || parent == null || !parent.IsInsideTree()) return null;
        var w = new PowerWarmup { Name = "PowerWarmup" };
        parent.AddChild(w);
        return w;
    }

    public override void _Ready()
    {
        Runs++;
        Done = false;
        _vp = new SubViewport
        {
            Name = "WarmupView",
            Size = new Vector2I(96, 96),
            OwnWorld3D = true,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Always,
            TransparentBg = true,
        };
        AddChild(_vp);
        _root = new Node3D { Name = "WarmupRoot" };
        _vp.AddChild(_root);
        var cam = new Camera3D { Current = true, Position = new Vector3(0f, 1f, 6f) };
        _vp.AddChild(cam);
        _vp.AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-50f, 30f, 0f), ShadowEnabled = true });
        _vp.AddChild(new OmniLight3D { Position = new Vector3(0f, 2f, 1f), OmniRange = 6f });
        int i = 0;
        foreach (Polarity p in Enum.GetValues(typeof(Polarity)))
        {
            var at = new Vector3(-3f + i * 1f, 1f, 0f);
            Try(() =>
            {
                var hand = PowerLook.Hand(p);
                if (hand != null) { _root.AddChild(hand); hand.Position = at; Built++; }
            });
            Try(() =>
            {
                var seal = RuneSeal.Create(0.6f, p);
                _root.AddChild(seal);
                seal.Position = at + Vector3.Up;
                seal.SetState(0.6f, 0.6f, OverloadState.Safe);
                Built++;
            });
            Try(() => { PolarityFx.Burst(_root, at, p, false, 0.8f); Built++; });
            Try(() => { PolarityFx.Ring(_root, at, PolarityVisuals.Color(p), 0.8f, 0.4f); Built++; });
            i++;
        }
        Try(() => { PolarityFx.Arc(_root, new Vector3(-2f, 1.5f, 0f), new Vector3(2f, 1.5f, 0f), PolarityVisuals.Color(Polarity.Electrostatic), 0.4f, 8); Built++; });
        Try(() => { PolarityFx.Chevrons(_root, Vector3.Up, Vector3.Forward, PolarityVisuals.Color(Polarity.Resonant)); Built++; });
        Try(() => { PolarityFx.Ripples(_root, Vector3.Up, PolarityVisuals.Color(Polarity.Resonant), 1f); Built++; });
        foreach (var (cold, volt) in new[] { (false, false), (true, false), (false, true) })
            Try(() =>
            {
                var shot = new PyreShot { Charge = 0.6f, Bar = 0.6f, Cold = cold, Volt = volt, VisualOnly = true, Velocity = Vector3.Zero, Range = 0.01f };
                _root.AddChild(shot);
                Built++;
            });
        Try(() => { PowerLook.Fire(0.5f, 8, 0.4f, true); Built++; });
        // 12/13 flair: hand circles (their pictures are drawn once here), wind-ups, peaks and trails for every power
        int j = 0;
        foreach (Polarity p in Enum.GetValues(typeof(Polarity)))
        {
            var at = new Vector3(-3f + j * 1f, 2.2f, 0f);
            Try(() => { var s = HandSigil.Create(p); _root.AddChild(s); s.Drive(at, Vector3.Back, 0.6f); Built++; });
            Try(() => { PowerFlair.Release(_root, at, Vector3.Back, p, 0.6f); Built++; });
            Try(() => { var t = PowerFlair.Trail(p, 0.3f); _root.AddChild(t); t.Position = at + Vector3.Down; Built++; });
            j++;
        }
        Try(() => { PowerFlair.Beam(_root, new Vector3(-3f, 1f, 0f), new Vector3(3f, 1f, 0f), Polarity.Luminous, true); Built++; });
        Try(() => { var n = new Node3D(); _root.AddChild(n); PowerFlair.PullField(n, 3f, 0.3f, blast: true); Built++; });
        Try(() => { PowerFlair.ThrumWave(_root, Vector3.Up, Vector3.Forward, 6f); Built++; });
        Try(() => { PowerFlair.Catch(_root, Vector3.Zero); PowerFlair.FrostCrack(_root, Vector3.Zero, 8); PowerFlair.GroundArcs(_root, Vector3.Zero, 6); PowerFlair.Hiss(_root, Vector3.Zero, true); Built++; });
        Try(() => { var s = HandSigil.Create(Polarity.Luminous, dark: true); _root.AddChild(s); s.Drive(new Vector3(4f, 2.2f, 0f), Vector3.Back, 0.6f); Built++; });
    }

    static void Try(Action a)
    {
        try { a(); }
        catch (Exception e) { GD.PushWarning($"[PowerWarmup] {e.Message}"); }
    }

    public override void _Process(double delta)
    {
        _frames++;
        if (_frames < 6) return;
        Done = true;
        QueueFree();
    }
}
