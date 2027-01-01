using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.Audio;

namespace Remiris.AI;

/// <summary>Lamp states (Framer's lamp set v1): intact, cracked / flickering, shattered / dark.</summary>
public enum LampState { Lit, Cracked, Shattered }
/// <summary>v5.6: the two lamp kinds from Framer's lamp sheet.</summary>
public enum LampKind { Gas, Luminous }

/// <summary>v5.5 / v5.6 breakable lamp. Gas street lamps (the plaza's 12, all lit from v5.6) and Luminous conduit lamps
/// (v5.6, LightSystem). Values from Framer's LIGHTING note (StealthTuning.Lamp*): luminous (now the Lumen #FFF1E0, 12/09) 1.6 / 7 m, gas (now the bible lamp #E8B060)
/// 1.2 / 5 m with an idle flicker; cracked = random 30-90 % at 8-14 Hz with short dropouts and range x0.7 (luminous adds gold
/// sparks); shattered = a 0.3 s flash + spark / glass burst, then dark (pool decal off). A thrown rock that hits the head
/// shatters it (10 m noise). Lit lamps are lit areas for Thrall sight (LightSystem). Repaired when a run starts.</summary>
public partial class BreakableLamp : StaticBody3D
{
    public LampState State { get; private set; } = LampState.Lit;
    public LampKind Kind { get; private set; } = LampKind.Gas;
    public float BaseEnergy { get; private set; } = StealthTuning.LampGasEnergy;
    public float BaseRange { get; private set; } = StealthTuning.LampGasRange;
    float _t, _flashT, _jitter = 1f, _jitterT, _dropT;
    CpuParticles3D _sparks, _crackSparks;
    public static readonly List<BreakableLamp> All = new();
    public bool Broken { get; private set; }
    public string LampName = "";
    public OmniLight3D Light;
    public GeometryInstance3D Head;
    public Decal Pool;
    Material _headMat;
    static StandardMaterial3D _darkMat;
    readonly List<Node3D> _shards = new();
    public int Breaks { get; private set; }
    public int Dropouts { get; private set; }
    public float FlickerOverride { get; set; } = -1f;   // v5.6 attack start: all lamps flicker (0..1 = forced energy fraction)
    /// <summary>Dark, not broken. A hide spot is unchanged.</summary>
    public bool Doused { get; private set; }
    public float FuseLeft { get; private set; }
    public int FusesFired { get; private set; }
    public void Douse()
    {
        if (State == LampState.Shattered) return;
        Doused = true;
        if (Light != null) Light.Visible = false;
        if (Pool != null) Pool.Visible = false;
    }
    public void Relight(float fuse)
    {
        if (State == LampState.Shattered) return;
        Doused = false;
        if (Light != null) { Light.Visible = true; Light.LightEnergy = BaseEnergy; }
        if (Pool != null) Pool.Visible = true;
        FuseLeft = fuse;
    }
    public override void _EnterTree() => All.Add(this);
    public override void _ExitTree() => All.Remove(this);

    /// <summary>Lit-area radius right now (0 = no light): range x LitAreaRangeFrac, cracked smaller, shattered none.</summary>
    public float LitRadius => Light == null || !Light.Visible || State == LampState.Shattered ? 0f
        : BaseRange * (State == LampState.Cracked ? StealthTuning.LampCrackedRangeMult : 1f) * StealthTuning.LitAreaRangeFrac;
    /// <summary>Ground point under the light (where its pool is).</summary>
    public Vector3 PoolCenter => Light != null && Light.IsInsideTree() ? Light.GlobalPosition with { Y = 0f } : GlobalPosition with { Y = 0f };

    /// <summary>Wires every Glow/GasLampNNHead under the scene root (idempotent). v5.6: every gas lamp gets a light.</summary>
    public static int Wire(Node root)
    {
        var glow = root?.GetNodeOrNull("Glow");
        if (glow == null) return 0;
        var lanterns = root.GetNodeOrNull<Node3D>("Lanterns");
        int n = 0;
        foreach (var head in glow.GetChildren().OfType<GeometryInstance3D>().Where(h => h.Name.ToString().StartsWith("GasLamp") && h.Name.ToString().EndsWith("Head")))
        {
            string id = head.Name.ToString().Replace("Head", "");
            if (head.GetNodeOrNull<BreakableLamp>("Breakable") != null) { n++; continue; }
            var light = root.GetNodeOrNull<OmniLight3D>($"Lanterns/{id}Light");
            if (light == null && lanterns != null)
            {   // v5.6: the 5 gas lamps that had no light get one
                light = new OmniLight3D { Name = $"{id}Light", ShadowEnabled = false };
                lanterns.AddChild(light);
                light.GlobalPosition = head.GlobalPosition + Vector3.Down * 0.2f;
            }
            var lamp = new BreakableLamp { Name = "Breakable", LampName = id, Head = head, Light = light };
            head.AddChild(lamp);
            lamp.Setup(LampKind.Gas);
            n++;
        }
        return n;
    }

    /// <summary>Applies the kind's light values, collider and ground pool decal.</summary>
    public void Setup(LampKind kind)
    {
        Kind = kind;
        bool lum = kind == LampKind.Luminous;
        BaseEnergy = lum ? StealthTuning.LampLuminousEnergy : StealthTuning.LampGasEnergy;
        BaseRange = lum ? StealthTuning.LampLuminousRange : StealthTuning.LampGasRange;
        if (Light != null)
        {
            Light.LightColor = new Color(lum ? StealthTuning.LampLuminousColor : StealthTuning.LampGasColor);
            Light.LightEnergy = BaseEnergy;
            Light.OmniRange = BaseRange;
            Light.OmniAttenuation = lum ? StealthTuning.LampLuminousAttenuation : StealthTuning.LampGasAttenuation;
        }
        _t = (LampName.GetHashCode() & 0xFFFF) * 0.01f;
        if (GetNodeOrNull("Col") == null) AddChild(new CollisionShape3D { Name = "Col", Shape = new SphereShape3D { Radius = lum ? 0.3f : 0.28f } });
        _headMat = Head?.MaterialOverride;
        if (Pool == null && Light != null)
        {
            var tex = EngineCalls.Load<Texture2D>(lum ? "res://textures/lamps/lightpool_luminous_FFE296_512.png" : "res://textures/lamps/lightpool_gas_FFB866_512.png");
            float size = lum ? StealthTuning.LampPoolDecalLuminous : StealthTuning.LampPoolDecalGas;
            Pool = new Decal { Name = $"{LampName}Pool", TextureEmission = tex, TextureAlbedo = tex, EmissionEnergy = 0.6f, AlbedoMix = 0f, NormalFade = 0.5f, Size = new Vector3(size, 6f, size), CullMask = 1 };
            Light.AddChild(Pool);
            Pool.Position = Vector3.Zero;
            if (Pool.IsInsideTree()) Pool.GlobalPosition = PoolCenter + Vector3.Up * 0.5f;
        }
    }

    public override void _Process(double delta)
    {
        if (Light == null) return;
        float d = (float)delta; _t += d;
        if (FuseLeft > 0f)
        {
            FuseLeft -= d;
            if (FuseLeft <= 0f) { FusesFired++; Remiris.World.FieldChemistry.RaiseFuse(this); }
        }
        if (FlickerOverride >= 0f && State != LampState.Shattered) { Light.LightEnergy = BaseEnergy * FlickerOverride; return; }
        switch (State)
        {
            case LampState.Lit:   // gas: gentle idle flicker; luminous: steady
                Light.LightEnergy = Kind == LampKind.Gas
                    ? BaseEnergy * (1f + StealthTuning.LampGasFlicker * (Mathf.Sin(_t * Mathf.Tau * StealthTuning.LampGasFlickerRate) * 0.6f + Mathf.Sin(_t * 4.7f) * 0.4f))
                    : BaseEnergy;
                Light.OmniRange = BaseRange;
                break;
            case LampState.Cracked:   // random 30-90 % at 8-14 Hz, short dropouts to 0, range x0.7
                Light.OmniRange = BaseRange * StealthTuning.LampCrackedRangeMult;
                if (_dropT > 0f) { _dropT -= d; Light.LightEnergy = 0f; break; }
                _jitterT -= d;
                if (_jitterT <= 0f)
                {
                    _jitterT = 1f / StealthTuning.LampCrackedJitterHz;
                    _jitter = (float)GD.RandRange(StealthTuning.LampCrackedMin, StealthTuning.LampCrackedMax);
                    if (GD.Randf() < StealthTuning.LampCrackedDropoutChance) { _dropT = (float)GD.RandRange(StealthTuning.LampCrackedDropoutMin, StealthTuning.LampCrackedDropoutMax); Dropouts++; }
                }
                Light.LightEnergy = BaseEnergy * _jitter;
                break;
            case LampState.Shattered:   // a short flash, then dark
                if (_flashT > 0f) { _flashT -= d; Light.LightEnergy = BaseEnergy * StealthTuning.LampShatterFlashMult; if (_flashT <= 0f) { Light.Visible = false; if (Pool != null) Pool.Visible = false; } }
                break;
        }
    }
    /// <summary>Current energy / intact energy (0 when dark). A dropout reads 0.</summary>
    public float EnergyFraction => Light == null || !Light.Visible ? 0f : Light.LightEnergy / BaseEnergy;

    /// <summary>Cracked glass (Framer's cracked state). Luminous lamps throw small gold sparks.</summary>
    public void Crack()
    {
        if (State != LampState.Lit) return;
        State = LampState.Cracked;
        if (Kind == LampKind.Luminous)
        {
            _crackSparks ??= new CpuParticles3D
            {
                Name = "CrackSparks",
                Amount = 8,
                Lifetime = 0.6f,
                Direction = Vector3.Down,
                Spread = 50f,
                InitialVelocityMin = 0.4f,
                InitialVelocityMax = 1.2f,
                Gravity = new Vector3(0, -6f, 0),
                Mesh = new SphereMesh { Radius = 0.012f, Height = 0.024f },
                MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(StealthTuning.LampLuminousColor), EmissionEnabled = true, Emission = new Color(StealthTuning.LampLuminousColor), EmissionEnergyMultiplier = 4f, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded }
            };
            if (_crackSparks.GetParent() == null) AddChild(_crackSparks);
            _crackSparks.Emitting = true;
        }
    }

    /// <summary>v5.7 (Oriid): a lamp breaks from ANY damaging hit - weapon, rock or power. The canon noise rule is in Shatter.</summary>
    public string LastHitBy { get; private set; } = "";
    public static int DamageBreaks { get; private set; }
    public bool BreakFromHit(SceneTree tree, string source)
    {
        if (Broken) return false;
        LastHitBy = source; DamageBreaks++;
        Shatter(tree);
        return true;
    }
    /// <summary>Break the lamp this collider belongs to (if any).</summary>
    public static bool HitCollider(GodotObject o, SceneTree tree, string source)
    {
        for (var n = o as Node; n != null; n = n.GetParent())
            if (n is BreakableLamp l) return l.BreakFromHit(tree, source);
        return false;
    }
    /// <summary>Break every unbroken lamp whose body is within r of p (area powers, swings).</summary>
    public static int HitInRadius(Vector3 p, float r, SceneTree tree, string source)
    {
        int n = 0;
        foreach (var l in All.ToArray())
            if (IsInstanceValid(l) && !l.Broken && l.IsInsideTree() && l.HitPoint.DistanceTo(p) <= r && l.BreakFromHit(tree, source)) n++;
        return n;
    }
    /// <summary>Where a hit counts: the lamp head if built, else the body.</summary>
    public Vector3 HitPoint => Head != null && Head.IsInsideTree() ? Head.GlobalPosition : GlobalPosition;

    public void Shatter(SceneTree tree)
    {
        if (Broken) return;
        Broken = true; Breaks++; State = LampState.Shattered; _flashT = StealthTuning.LampShatterFlashTime;
        if (_crackSparks != null) _crackSparks.Emitting = false;
        _darkMat ??= new StandardMaterial3D { AlbedoColor = new Color(0.12f, 0.11f, 0.1f), Roughness = 0.9f };
        if (Head != null) Head.MaterialOverride = _darkMat;
        var at = GlobalPosition;
        _sparks ??= new CpuParticles3D
        {
            Name = "Sparks",
            Emitting = false,
            OneShot = true,
            Amount = 24,
            Lifetime = 0.5f,
            Explosiveness = 1f,
            Direction = Vector3.Down,
            Spread = 70f,
            InitialVelocityMin = 1.5f,
            InitialVelocityMax = 3.5f,
            Gravity = new Vector3(0, -9.8f, 0),
            Mesh = new SphereMesh { Radius = 0.02f, Height = 0.04f },
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(1f, 0.8f, 0.4f), EmissionEnabled = true, Emission = new Color(1f, 0.7f, 0.3f), EmissionEnergyMultiplier = 4f, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded }
        };
        if (_sparks.GetParent() == null) AddChild(_sparks);
        _sparks.Restart(); _sparks.Emitting = true;
        AudioHooks.Play("lamp_shatter", at);
        var glassMat = new StandardMaterial3D { AlbedoColor = Kind == LampKind.Luminous ? new Color(1f, 0.9f, 0.6f, 0.85f) : new Color(1f, 0.85f, 0.5f, 0.8f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha };
        var space = GetWorld3D().DirectSpaceState;
        var down = ThrownRock.Ray(space, at + Vector3.Down * 0.4f, at + Vector3.Down * 8f, new Rid());
        var floor = down.Count > 0 ? (Vector3)down["position"] : at + Vector3.Down * 3.2f;
        var rng = new RandomNumberGenerator { Seed = (ulong)LampName.GetHashCode() };
        for (int i = 0; i < 5; i++)
        {   // a few glass shards on the ground (decor)
            var sh = new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.08f, 0.01f, 0.05f) }, MaterialOverride = glassMat };
            GetTree().CurrentScene?.AddChild(sh);
            if (sh.IsInsideTree()) sh.GlobalPosition = floor + new Vector3(rng.RandfRange(-0.5f, 0.5f), 0.01f, rng.RandfRange(-0.5f, 0.5f));
            _shards.Add(sh);
        }
        WorldNoise.Emit(tree, at, StealthTuning.LampBreakNoise, "lamp");
    }

    public void Repair()
    {
        FlickerOverride = -1f; Doused = false; FuseLeft = 0f;
        if (!Broken && State == LampState.Lit) return;
        Broken = false; State = LampState.Lit; _flashT = 0f; _dropT = 0f;
        if (_crackSparks != null) _crackSparks.Emitting = false;
        if (Head != null) Head.MaterialOverride = _headMat;
        if (Light != null) { Light.Visible = true; Light.LightEnergy = BaseEnergy; Light.OmniRange = BaseRange; }
        if (Pool != null) Pool.Visible = true;
        foreach (var s in _shards) if (IsInstanceValid(s)) s.QueueFree();
        _shards.Clear();
    }
}
