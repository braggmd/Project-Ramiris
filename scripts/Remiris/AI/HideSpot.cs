using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Remiris.AI;

/// <summary>
/// v5.2 Prologue hide spot (Framer's plaza v2: "hide spot at child height (breaks sight)"). A crouched body whose feet
/// are inside the radius is hidden: Thralls' sight checks fail (Perception). Kind = the v2 legend element it sits on:
/// stall (crawl gap under the counter), footing (basalt footing gap), dais (crawl space under the lip), fountain
/// (duck behind the rim wall). Geometry comes from gen_plaza.py; this node is only the volume.
/// </summary>
public partial class HideSpot : Node3D
{
    [Export] public string Kind = "stall";
    [Export] public float Radius = StealthTuning.HideRadius;
    public static readonly List<HideSpot> All = new();
    public int Entered { get; private set; }

    public override void _EnterTree() => All.Add(this);
    public override void _ExitTree() => All.Remove(this);

    public bool Contains(Vector3 feet)
    {
        var d = feet - GlobalPosition;
        return new Vector2(d.X, d.Z).Length() <= Radius && Mathf.Abs(d.Y) < 1.0f;
    }

    public static HideSpot At(Vector3 feet) => All.FirstOrDefault(h => IsInstanceValid(h) && h.IsInsideTree() && h.Contains(feet));
    internal void NoteEntered() => Entered++;

    /// <summary>v6 Prism Mist: briefly reveal this hide spot (a glowing ring for a few seconds).</summary>
    public float RevealedT { get; private set; }
    public bool Revealed => RevealedT > 0f;
    MeshInstance3D _revealRing;
    public void RevealFor(float s)
    {
        RevealedT = Mathf.Max(RevealedT, s);
        if (_revealRing == null)
        {
            _revealRing = new MeshInstance3D
            {
                Mesh = new TorusMesh { InnerRadius = Radius - 0.08f, OuterRadius = Radius },
                Position = new Vector3(0, 0.05f, 0),
                MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(1f, 0.92f, 0.6f), EmissionEnabled = true, Emission = new Color(1f, 0.9f, 0.5f), EmissionEnergyMultiplier = 3f, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded }
            };
            AddChild(_revealRing);
        }
        _revealRing.Visible = true;
        SetProcess(true);
    }
    public override void _Process(double delta)
    {
        if (RevealedT <= 0f) return;
        RevealedT -= (float)delta;
        if (RevealedT <= 0f && _revealRing != null) _revealRing.Visible = false;
    }
}
