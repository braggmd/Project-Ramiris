using System.Collections.Generic;
using Godot;
using Remiris.Audio;
using Remiris.Combat;
using Remiris.Field;
using Remiris.Items;
using Remiris.Shared;

namespace Remiris.Player;

/// <summary>Ramiris tech weapons in a hand (Oriid's card 12/11) [DRAFT - Claude]. The hand's trigger drives them like a
/// weapon: Shard Sling = press throws a shard (hold repeats), Hum Bow = hold draws, release looses, Scatter Bell = press
/// strikes a cone. They aim at the lock target, else at what the crosshair (camera centre) is on. The crystal cell
/// (ItemInstance.Charge) hums back to full a moment after the last shot. See <see cref="TechWeapons"/>.</summary>
public partial class PlayerController
{
    public int TechShots { get; private set; }
    public float TechDraw { get; private set; }
    public bool TechDrawing { get; private set; }
    public List<TechWeapons.Shot> LastTechShots { get; private set; } = new();
    readonly float[] _techCool = new float[2];
    readonly float[] _techIdle = new float[2];

    /// <summary>The tech weapon in a hand (null when that hand holds something else).</summary>
    public TechWeapons.Spec TechIn(Hand h) => TechWeapons.Of(HeldIn(h)?.Def);

    void TechHand(Hand h, bool pressed, bool held)
    {
        int i = (int)h;
        var item = HeldIn(h);
        var s = TechWeapons.Of(item?.Def);
        if (s == null) return;
        if (ChildMode) { if (pressed) ChildRefuse(); return; }
        if (StanceMode.SheathedFor(Seat)) { if (pressed) Post("Weapons sheathed. Combat stance in Controls."); return; }
        switch (s.Kind)
        {
            case TechWeapons.Kind.Bow:
                if (held && _techCool[i] <= 0f && item.Charge >= 1f)
                {
                    TechDrawing = true;
                    TechDraw = Mathf.Min(1f, TechDraw + (float)GetPhysicsProcessDeltaTime() / Constants.TechBowDrawTime);
                }
                else if (!held && TechDrawing)
                {
                    TechDrawing = false;
                    TechFire(h, item, s, TechDraw);
                    TechDraw = 0f;
                }
                break;
            default:
                if ((pressed || held && s.Kind == TechWeapons.Kind.Sling) && _techCool[i] <= 0f)
                {
                    if (item.Charge < 1f) { if (pressed) Post($"{s.Name}: the cell is humming back"); break; }
                    TechFire(h, item, s, 1f);
                }
                break;
        }
    }

    void TechFire(Hand h, ItemInstance item, TechWeapons.Spec s, float draw)
    {
        int i = (int)h;
        item.Charge = Mathf.Max(0f, item.Charge - 1f);
        _techCool[i] = s.Interval; _techIdle[i] = 0f;
        if (Lock.Locked) { FaceNow(Lock.Target); LockFacings++; }
        var from = TechMuzzle(h);
        LastTechShots = TechWeapons.Fire(this, s, from, TechAimPoint(s.Range), draw);
        TechShots++;
        foreach (var shot in LastTechShots) TechTracer(shot.From, shot.To, s.Kind);
        TechImpacts(s, draw);
        Remiris.AI.WorldNoise.Emit(GetTree(), GlobalPosition, Constants.TechShotNoise, "tech");
        AudioHooks.Play(TechWeapons.FireSound(s.Kind));
        Inventory.Touch();
    }

    /// <summary>Where a shot leaves: in front of the chest, a little to the hand's side.</summary>
    Vector3 TechMuzzle(Hand h)
    {
        var fwd = -GlobalBasis.Z; fwd.Y = 0f; fwd = fwd.LengthSquared() > 1e-4f ? fwd.Normalized() : Vector3.Forward;
        var right = fwd.Cross(Vector3.Up).Normalized();
        return GlobalPosition + Vector3.Up * (Movement.CapHeight * 0.72f) + fwd * 0.45f + right * (h == Hand.Right ? 0.22f : -0.22f);
    }

    /// <summary>The lock target's middle, else the first thing under the crosshair (camera centre), else far along it.</summary>
    public Vector3 TechAimPoint(float range)
    {
        if (Lock.Locked) return LockOn.AimPoint(Lock.Target);
        var cam = Cam?.Camera;
        if (cam == null || !cam.IsInsideTree()) { var f = -GlobalBasis.Z; return GlobalPosition + Vector3.Up * 1.2f + f * range; }
        var dir = -cam.GlobalBasis.Z;
        using var q = PhysicsRayQueryParameters3D.Create(cam.GlobalPosition, cam.GlobalPosition + dir * (range + 6f));
        q.Exclude = new Godot.Collections.Array<Rid> { GetRid() };
        var hit = GetWorld3D().DirectSpaceState.IntersectRay(q);
        return hit.Count > 0 ? (Vector3)hit["position"] : cam.GlobalPosition + dir * range;
    }

    void TechTick(float d)
    {
        for (int i = 0; i < 2; i++)
        {
            if (_techCool[i] > 0f) _techCool[i] = Mathf.Max(0f, _techCool[i] - d);
            var item = HeldIn((Hand)i);
            if (!TechWeapons.Is(item?.Def)) continue;
            _techIdle[i] += d;
            float cap = item.Def.MagazineCapacity;
            if (_techIdle[i] >= Constants.TechRechargeDelay && item.Charge < cap)
                item.Charge = Mathf.Min(cap, item.Charge + cap * d / Constants.TechRechargeTime);
        }
        if (TechDrawing && TechIn(Hand.Left)?.Kind != TechWeapons.Kind.Bow && TechIn(Hand.Right)?.Kind != TechWeapons.Kind.Bow) { TechDrawing = false; TechDraw = 0f; }
    }

    void TechTracer(Vector3 a, Vector3 b, TechWeapons.Kind kind)
    {
        if (DisplayServer.GetName() == "headless" || GetParent() == null) return;
        var mesh = new ImmediateMesh();
        mesh.SurfaceBegin(Mesh.PrimitiveType.Lines);
        mesh.SurfaceAddVertex(a); mesh.SurfaceAddVertex(b);
        mesh.SurfaceEnd();
        var col = kind == TechWeapons.Kind.Bow ? new Color(0.75f, 0.95f, 1f) : new Color(0.6f, 0.85f, 1f, 0.8f);
        var mi = new MeshInstance3D
        {
            Mesh = mesh, TopLevel = true, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            MaterialOverride = new StandardMaterial3D { AlbedoColor = col, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha },
        };
        GetParent().AddChild(mi);
        GetTree().CreateTimer(0.08f).Timeout += () => { if (IsInstanceValid(mi)) mi.QueueFree(); };
    }

    public int TechImpactsShown { get; private set; }

    /// <summary>Each shard that met a body: the type's spark and sound, and a short stop (a full bow bolt lands heavy).</summary>
    void TechImpacts(TechWeapons.Spec s, float draw)
    {
        var world = GetTree()?.CurrentScene ?? GetParent();
        bool heavy = s.Kind == TechWeapons.Kind.Bow && draw >= 0.999f;
        var cls = DamageTypes.FeelClass(s.Type);
        bool any = false;
        foreach (var shot in LastTechShots)
        {
            if (shot.Hit == null) continue;
            var dir = (shot.To - shot.From).Normalized();
            Remiris.Feedback.HitFx.Melee(world, shot.To, dir, cls, heavy);
            if (!any) AudioHooks.Play(AudioCatalog.HitId(cls), shot.To);
            any = true; TechImpactsShown++;
        }
        if (!any) return;
        Remiris.Feedback.CombatJuice.Contact(GetTree(), cls, heavy, false, null);
        Remiris.Feedback.CombatJuice.Rumble(this, heavy ? "heavy" : "hit_" + cls.ToString().ToLowerInvariant());
    }
}
