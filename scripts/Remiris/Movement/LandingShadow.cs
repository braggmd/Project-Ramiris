using Godot;

namespace Remiris.Movement;

/// <summary>
/// v7.4: a soft blob on the ground under the body. A downward ray finds the floor.
/// The blob shrinks and fades as the body rises, and it stays visible through a jump and a fall.
/// </summary>
public partial class LandingShadow : Node3D
{
    CharacterBody3D _body;
    MeshInstance3D _blob;
    ShaderMaterial _mat;
    public float Strength { get; private set; }
    public float BlobSize { get; private set; }
    public bool OnGround { get; private set; }
    public float GroundDistance { get; private set; }

    public void Track(CharacterBody3D body)
    {
        _body = body;
        var shader = new Shader
        {
            Code = """
                shader_type spatial;
                render_mode unshaded, blend_mix, cull_disabled, shadows_disabled, depth_draw_opaque;
                uniform vec4 blob_color : source_color = vec4(0.02, 0.03, 0.05, 0.55);
                uniform float strength = 0.55;
                void fragment() {
                    vec2 p = UV * 2.0 - 1.0;
                    float r = length(p);
                    float soft = smoothstep(1.0, 0.2, r);
                    ALBEDO = blob_color.rgb;
                    ALPHA = soft * blob_color.a * strength;
                }
                """,
        };
        _mat = new ShaderMaterial { Shader = shader };
        _blob = new MeshInstance3D
        {
            Name = "Blob",
            Mesh = new PlaneMesh { Size = Vector2.One },
            MaterialOverride = _mat,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        AddChild(_blob);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_blob == null || _body == null || !GodotObject.IsInstanceValid(_body)) return;
        var from = _body.GlobalPosition + Vector3.Up * 0.15f;
        var to = from + Vector3.Down * 80f;
        var space = _body.GetWorld3D()?.DirectSpaceState;
        if (space == null) { HideBlob(); return; }
        using var q = PhysicsRayQueryParameters3D.Create(from, to);
        q.Exclude = new Godot.Collections.Array<Rid> { _body.GetRid() };
        q.CollideWithAreas = false;
        var hit = space.IntersectRay(q);
        if (hit.Count == 0) { HideBlob(); return; }
        var n = (Vector3)hit["normal"];
        if (n.Y < 0.45f) { HideBlob(); return; }
        var at = (Vector3)hit["position"] + n * 0.04f;
        var x = n.Cross(Vector3.Forward);
        if (x.LengthSquared() < 0.0001f) x = n.Cross(Vector3.Right);
        x = x.Normalized();
        var z = x.Cross(n).Normalized();
        // Local only. Setting the global transform of a child can drag the body.
        Basis = _body.GlobalBasis.Inverse() * new Basis(x, n, z);
        Position = _body.ToLocal(at);
        float drop = Mathf.Max(0f, _body.GlobalPosition.Y - ((Vector3)hit["position"]).Y);
        GroundDistance = drop;
        float t = Mathf.Clamp(drop / 4f, 0f, 1f);
        BlobSize = Mathf.Lerp(0.95f, 0.22f, t);
        Strength = Mathf.Lerp(0.62f, 0.08f, t);
        _blob.Scale = new Vector3(BlobSize, 1f, BlobSize);
        _mat.SetShaderParameter("strength", Strength);
        _blob.Visible = Strength > 0.02f;
        OnGround = true;
        Visible = true;
    }

    void HideBlob()
    {
        OnGround = false;
        Strength = 0f;
        Visible = false;
    }
}
