using Godot;
using Remiris.AI;
using Remiris.Player;
using Remiris.Shared;

namespace Remiris.Debugging;

/// <summary>
/// v7.1 F2 option, default off. Draws the reticle ray, the body's look, the movement heading,
/// the aimed-teleport landing, and each enemy's last sight result. It reads that result.
/// It does not call the sight check, and a line on screen is not proof of how the AI decided.
/// </summary>
public partial class SightLines : MeshInstance3D
{
    PlayerController _p;
    ImmediateMesh _lines;

    public void Setup(PlayerController p) => _p = p;

    public override void _Ready()
    {
        _lines = new ImmediateMesh();
        Mesh = _lines;
        MaterialOverride = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            VertexColorUseAsAlbedo = true,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            NoDepthTest = true,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        };
        CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
    }

    public override void _Process(double _)
    {
        _lines.ClearSurfaces();
        if (!DebugSettings.SightLines || _p == null || !GodotObject.IsInstanceValid(_p))
        {
            Visible = false;
            return;
        }
        Visible = true;
        _lines.SurfaceBegin(Mesh.PrimitiveType.Lines);
        DrawReticle();
        DrawEyeAim();
        DrawMove();
        DrawLanding();
        DrawAi();
        _lines.SurfaceEnd();
    }

    void DrawReticle()
    {
        var cam = _p.Cam?.Camera;
        if (cam == null) return;
        var a = cam.GlobalPosition;
        var dir = -cam.GlobalBasis.Z;
        var b = RayEnd(a, a + dir * 24f, a);
        Line(a, b, new Color(0.95f, 0.95f, 0.9f));
    }

    void DrawEyeAim()
    {
        var c = _p.Caster;
        if (c == null) return;
        var a = c.LastEye;
        var b = c.LastEyeHit;
        if (a.DistanceSquaredTo(b) < 0.01f) return;
        // Amber: the head ray hit a floor. Cyan: it hit something else, or open air. Not the capsule path.
        if (c.LastAimHitFloor) Dash(a, b, new Color(0.95f, 0.75f, 0.2f), 0.22f);
        else Line(a, b, new Color(0.35f, 0.9f, 1f));
    }

    void DrawMove()
    {
        var v = _p.Velocity;
        v.Y = 0f;
        if (v.LengthSquared() < 0.2f) return;
        var a = _p.GlobalPosition + Vector3.Up * 0.15f;
        Line(a, a + v.Normalized() * Mathf.Min(4f, v.Length()), new Color(0.95f, 0.8f, 0.25f));
    }

    void DrawLanding()
    {
        var c = _p.Caster;
        if (c == null || !c.AimPreviewVisible) return;
        var a = _p.GlobalPosition + Vector3.Up * 0.08f;
        var b = c.AimPreviewPoint + Vector3.Up * 0.08f;
        bool blocked = c.LastTravelBlocked || c.AimPreviewMark is "obstructed" or "invalid";
        if (blocked) Dash(a, b, new Color(0.95f, 0.35f, 0.25f), 0.25f);
        else Line(a, b, new Color(0.45f, 0.95f, 0.55f));
    }

    void DrawAi()
    {
        foreach (var n in GetTree().GetNodesInGroup("enemy"))
        {
            if (n is not EnemyAI e || !GodotObject.IsInstanceValid(e) || e.Dormant) continue;
            if (e.Sense.Sees && _p is IStealthTarget t)
                Line(e.Eye, t.SensePoint, new Color(0.35f, 0.95f, 0.85f));
            else if (e.Sense.HasLastKnown)
                Dash(e.Eye, e.Sense.LastKnown + Vector3.Up * 0.4f, new Color(0.45f, 0.45f, 0.5f), 0.4f);
        }
    }

    Vector3 RayEnd(Vector3 from, Vector3 to, Vector3 fallback)
    {
        var space = _p.GetWorld3D()?.DirectSpaceState;
        if (space == null) return to;
        var q = PhysicsRayQueryParameters3D.Create(from, to);
        q.Exclude = new Godot.Collections.Array<Rid> { _p.GetRid() };
        var hit = space.IntersectRay(q);
        return hit.Count > 0 ? (Vector3)hit["position"] : to.LengthSquared() > 0f ? to : fallback;
    }

    void Line(Vector3 a, Vector3 b, Color c)
    {
        _lines.SurfaceSetColor(c);
        _lines.SurfaceAddVertex(a);
        _lines.SurfaceSetColor(c);
        _lines.SurfaceAddVertex(b);
    }

    void Dash(Vector3 a, Vector3 b, Color c, float gap)
    {
        var d = b - a;
        float len = d.Length();
        if (len < 0.05f) return;
        var step = d / len;
        float t = 0f;
        while (t < len)
        {
            float n = Mathf.Min(len, t + 0.28f);
            Line(a + step * t, a + step * n, c);
            t = n + gap;
        }
    }
}
