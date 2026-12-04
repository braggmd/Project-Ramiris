using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Audio;
using Remiris.Core;
using Remiris.Items;
using Remiris.Shared;

namespace Remiris.Player;

/// <summary>v5.5 child kit (Prologue only): (v5.5.1: held breath removed - see the stealth hold in PlayerController), loose-rock pickup
/// (E / X pad) into the inventory, and the rock throw (X key / RT: hold = aim with an arc preview, release = throw).
/// Also the kid's noise ring (drawn on Easier, or forced in Settings). Every number is in StealthTuning.</summary>
public partial class PlayerController
{
    bool IStealthTarget.StealthHeld => StealthHeld;

    public int Rocks => Inventory?.CountOf(ItemDatabase.DebrisRock) ?? 0;
    public int RocksPicked { get; private set; }
    public int RocksThrown { get; private set; }
    public int PickupRefusals { get; private set; }
    public RockPickup PromptPickup { get; private set; }
    public bool Aiming { get; private set; }
    public List<Vector3> AimArc { get; private set; } = new();
    public Vector3 AimLanding { get; private set; }
    public bool AimHits { get; private set; }
    public ThrownRock LastThrown { get; private set; }
    public Vector3? LastRockImpact { get; private set; }
    public int LastImpactReacted { get; private set; }
    public float NoiseRingRadius { get; private set; }
    public bool NoiseRingVisible => _noiseRing != null && _noiseRing.Visible;
    public bool ArcVisible => _arc != null && _arc.Visible;

    MeshInstance3D _arc, _arcRing, _noiseRing;
    ImmediateMesh _arcMesh;
    RockPickup _hl;

    public string PickupPrompt => BladePrompt != "" ? BladePrompt : PromptPickup == null ? "" : Rocks >= StealthTuning.RockCarryMax
        ? $"Hands full ({Rocks}/{StealthTuning.RockCarryMax} rocks)" : $"E / X  pick up rock  ({Rocks}/{StealthTuning.RockCarryMax})";

    void BuildV55Visuals()
    {
        var lineMat = new StandardMaterial3D
        {
            AlbedoColor = new Color(1f, 0.93f, 0.6f, 0.9f),
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            NoDepthTest = true
        };
        _arcMesh = new ImmediateMesh();
        _arc = new MeshInstance3D { Name = "ThrowArc", Mesh = _arcMesh, MaterialOverride = lineMat, TopLevel = true, Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        AddChild(_arc);
        _arcRing = new MeshInstance3D
        {
            Name = "ThrowLanding",
            Mesh = new TorusMesh { InnerRadius = 0.42f, OuterRadius = 0.55f, Rings = 24, RingSegments = 4 },
            MaterialOverride = lineMat,
            TopLevel = true,
            Visible = false,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        };
        AddChild(_arcRing);
        var ringMat = new StandardMaterial3D
        {
            AlbedoColor = new Color(0.55f, 0.85f, 1f, 0.45f),
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled
        };
        _noiseRing = new MeshInstance3D
        {
            Name = "NoiseRing",
            Mesh = new TorusMesh { InnerRadius = 0.97f, OuterRadius = 1.0f, Rings = 64, RingSegments = 3 },
            MaterialOverride = ringMat,
            TopLevel = true,
            Visible = false,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        };
        AddChild(_noiseRing);
    }

    /// <summary>Called once per physics frame from _PhysicsProcess.</summary>
    void ChildTickV55(float d, bool menu, bool stag)
    {
        if (_arc == null) BuildV55Visuals();
        // ---- pickup prompt
        var near = !CutsceneLock && !Grabbed && !PickupsLocked ? RockPickup.Nearest(GlobalPosition, StealthTuning.RockPickupRadius) : null;
        if (_hl != near) { if (IsInstanceValid(_hl)) _hl.SetHighlight(false); _hl = near; near?.SetHighlight(true); }
        PromptPickup = near;

        BladeTick(d, menu, stag);
        if (GuardCorpse.Instance != null && IsInstanceValid(GuardCorpse.Instance)) GuardCorpse.Instance.SetHighlight(BladePrompt != "");
        // ---- v5.7: the throw is driven by the hand holding the rocks (PlayerControllerV57.RockHand)
        if (Aiming && (menu || stag || HeldIn(_aimHand)?.Def.Usable != true)) Aiming = false;
        _arc.Visible = _arcRing.Visible = Aiming;

        // ---- noise ring (Easier, or forced on in Settings)
        float want = ChildMode ? NoiseRadius : 0f;
        NoiseRingRadius = Mathf.Lerp(NoiseRingRadius, want, 1f - Mathf.Exp(-10f * d));
        _noiseRing.Visible = ChildMode && GameSettings.NoiseRingOn && NoiseRingRadius > 0.3f && !CutsceneLock;
        if (_noiseRing.Visible)
            _noiseRing.GlobalTransform = new Transform3D(Basis.Identity.Scaled(new Vector3(NoiseRingRadius, 1f, NoiseRingRadius)), GlobalPosition + Vector3.Up * 0.06f);
    }

    Vector3 ThrowOrigin => GlobalPosition + Vector3.Up * (Movement.CapHeight * 0.85f) + AimForward * 0.35f;
    Vector3 AimForward { get { var f = -GlobalBasis.Z; f.Y = 0f; return f.Normalized(); } }
    public float AimElevation => Mathf.Clamp((Cam?.Pitch ?? 0f) + StealthTuning.RockAimBias, StealthTuning.RockAimMin, StealthTuning.RockAimMax);
    public Vector3 ThrowVelocity => (AimForward * Mathf.Cos(AimElevation) + Vector3.Up * Mathf.Sin(AimElevation)) * StealthTuning.RockThrowSpeed;

    void UpdateAim()
    {
        var pts = ThrownRock.Arc(GetWorld3D().DirectSpaceState, ThrowOrigin, ThrowVelocity, GetRid(), out var land, out bool hit);
        AimArc = pts; AimLanding = land; AimHits = hit;
        _arcMesh.ClearSurfaces();
        if (pts.Count >= 2)
        {
            _arcMesh.SurfaceBegin(Mesh.PrimitiveType.LineStrip);
            foreach (var p in pts) _arcMesh.SurfaceAddVertex(p);
            _arcMesh.SurfaceEnd();
        }
        _arcRing.GlobalPosition = land + Vector3.Up * 0.05f;
    }

    /// <summary>Throw one carried rock along the current aim. Returns false with nothing carried.</summary>
    public bool ThrowRock()
    {
        if (Rocks <= 0 || !Inventory.TakeOne(ItemDatabase.DebrisRock)) return false;
        var rock = new ThrownRock { Name = "ThrownRock", Velocity = ThrowVelocity, Ignore = GetRid(), Damage = Constants.RockDamage, Thrower = this };
        var origin = ThrowOrigin;
        GetParent().AddChild(rock);
        rock.GlobalPosition = origin;
        rock.OnImpact = r =>
        {
            LastRockImpact = r.ImpactAt;
            LastImpactReacted = WorldNoise.Emit(GetTree(), r.ImpactAt, StealthTuning.RockNoiseRadius, "rock");
            AudioHooks.Play("rock_impact", r.ImpactAt);
        };
        LastThrown = rock; RocksThrown++;
        AudioHooks.Play("rock_throw");
        Post($"Rock thrown ({Rocks} left)");
        return true;
    }

    /// <summary>v5.6 Calm Festival: the kid has no weapon and no rocks yet - nothing can be picked up.</summary>
    public bool PickupsLocked { get; set; }

    /// <summary>E near a loose rock: into the hand stack / inventory (v5.7: one stack of 10, adults too).</summary>
    public bool TryPickUp()
    {
        if (PickupsLocked) return false;
        if (TryTakeBlade()) return true;
        var p = PromptPickup ?? RockPickup.Nearest(GlobalPosition, StealthTuning.RockPickupRadius);
        return TryTakeRock(p);
    }

    /// <summary>Same carry rules as <see cref="TryPickUp"/>, for a rock Draw already chose.</summary>
    public bool TryTakeRock(RockPickup p)
    {
        if (PickupsLocked || p == null || !GodotObject.IsInstanceValid(p) || p.Taken) return false;
        if (Rocks >= StealthTuning.RockCarryMax) { PickupRefusals++; Post($"You can carry {StealthTuning.RockCarryMax} rocks"); return false; }
        if (!AddRock()) { PickupRefusals++; Post(Inventory.LastFail); return false; }
        p.Take(); PromptPickup = null; _hl = null;
        RocksPicked++;
        AudioHooks.Play("pickup");
        var rh = Inventory.HandWith(ItemDatabase.DebrisRock);
        Post($"Picked up a rock ({Rocks}/{StealthTuning.RockCarryMax})" + (rh != null ? $"  -  hold {Prompt(rh == Remiris.Inventory.EquipSlot.LeftHand ? InputActions.HandLeft : InputActions.HandRight)} to aim, release to throw" : "  -  equip it from the inventory (Tab / Y) or a hotkey"));
        return true;
    }

    public int DraggedOut { get; private set; }
    /// <summary>v5.5: a pull-out lunge drags the kid out of the hide spot toward the Thrall (stands it up).</summary>
    public void DragOutFrom(Vector3 from) => ((IStealthTarget)this).DragOut(from);
    void IStealthTarget.DragOut(Vector3 from)
    {
        DraggedOut++;
        Movement.ForceStand();
        var to = new Vector3(from.X - GlobalPosition.X, 0f, from.Z - GlobalPosition.Z);
        float len = to.Length();
        if (len > 0.05f)
        {
            var hide = HideSpot.At(GlobalPosition);
            float need = hide != null ? hide.Radius + 0.4f - new Vector3(GlobalPosition.X - hide.GlobalPosition.X, 0, GlobalPosition.Z - hide.GlobalPosition.Z).Length() : 0.6f;
            using var q = PhysicsRayQueryParameters3D.Create(GlobalPosition + Vector3.Up * 0.5f, GlobalPosition + Vector3.Up * 0.5f + to / len * Mathf.Clamp(need, 0.4f, Mathf.Max(0.4f, len - 0.6f)));
            q.Exclude = new Godot.Collections.Array<Rid> { GetRid() };
            var hit = GetWorld3D().DirectSpaceState.IntersectRay(q);
            var dest = hit.Count > 0 ? (Vector3)hit["position"] - to / len * 0.35f : (Vector3)q.To;
            GlobalPosition = new Vector3(dest.X, GlobalPosition.Y, dest.Z);
        }
    }

    public void DropAllRocks() { while (Rocks > 0 && Inventory.TakeOne(ItemDatabase.DebrisRock)) { } }
}
