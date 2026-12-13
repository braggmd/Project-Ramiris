using Godot;
using Remiris.Characters;
using Remiris.Movement;

namespace Remiris.Player;

/// <summary>Traversal lane (12/10): ledge hang and shimmy, rope and rail walk, swinging (Movement/Traversal). This file
/// only wires it into the player: it runs before the ordinary move tick and poses the rig while it holds the body.</summary>
public partial class PlayerController
{
    Traversal _traverse;
    public Traversal Traverse => _traverse ??= new Traversal(this, Movement);
    System.Func<HumanRig, float, bool> _traversePose;

    /// <summary>True while traversal owns the body this physics frame (then the ordinary move tick is skipped).</summary>
    bool TraverseStep(float d, MoveInput mi)
    {
        bool allowed = !CutsceneLock && !Health.IsDead && !Grabbed && StaggerT <= 0f;
        bool was = Traverse.Active;
        bool on = Traverse.Tick(d, mi, allowed);
        if (was && !on && mi.Duck) ClearCrouch();   // crouch let go: land standing, not latched in a crouch
        PoseTraverse(on);
        return on;
    }

    void PoseTraverse(bool on)
    {
        if (Rig is not HumanRig r || !IsInstanceValid(r)) return;
        _traversePose ??= (rig, _) => TraversePoseOverlay(rig);
        if (on && r.PoseOverlay == null) r.PoseOverlay = _traversePose;
        else if (!on && r.PoseOverlay == _traversePose) r.PoseOverlay = null;
    }

    bool TraversePoseOverlay(HumanRig rig)
    {
        var t = _traverse;
        if (t == null || !t.Active) return false;
        void S(int j, float v) => rig.SetTarget(j, v);
        float time = (float)(Time.GetTicksMsec() / 1000.0);
        switch (t.Pose)
        {
            case "hang" or "shimmy":
            {   // both arms straight up to the lip, legs hanging; a shimmy swaps the hands' reach
                if (rig.PoseClip(t.Pose == "shimmy" ? "HR_tr_shimmy" : "HR_tr_hang", time)) { rig.SetPoseName(t.Pose); return true; }   // clip set 2
                float sh = t.Pose == "shimmy" ? Mathf.Sin(time * 9f) * 0.25f : 0f;
                S(HumanRig.Joint.ShLX, 3.0f + sh); S(HumanRig.Joint.ShRX, 3.0f - sh);
                S(HumanRig.Joint.ShLZ, -0.15f); S(HumanRig.Joint.ShRZ, 0.15f);
                S(HumanRig.Joint.ElL, 0.15f); S(HumanRig.Joint.ElR, 0.15f);
                S(HumanRig.Joint.ThLX, 0.1f + sh * 0.6f); S(HumanRig.Joint.ThRX, 0.1f - sh * 0.6f);
                S(HumanRig.Joint.KnL, -0.25f); S(HumanRig.Joint.KnR, -0.25f);
                S(HumanRig.Joint.HeadX, 0.25f);
                rig.SetPoseName(t.Pose);
                return true;
            }
            case "climb_up":
                if (rig.PoseClip("HR_tr_climb_up", Mathf.Clamp(t.ClimbT, 0f, 1f))) { rig.SetPoseName("climb_up"); return true; }   // clip set 2
                S(HumanRig.Joint.ShLX, 1.6f); S(HumanRig.Joint.ShRX, 1.6f);
                S(HumanRig.Joint.ElL, 1.2f); S(HumanRig.Joint.ElR, 1.2f);
                S(HumanRig.Joint.ThLX, 1.3f); S(HumanRig.Joint.ThRX, 0.4f);
                S(HumanRig.Joint.KnL, -1.6f); S(HumanRig.Joint.KnR, -0.8f);
                S(HumanRig.Joint.SpineX, 0.35f);
                rig.SetPoseName("climb_up");
                return true;
            case "rope":
            {   // arms out for balance, small steps
                float sw = t.Shimmy;
                S(HumanRig.Joint.ShLZ, -1.35f - sw * 0.2f); S(HumanRig.Joint.ShRZ, 1.35f - sw * 0.2f);
                S(HumanRig.Joint.ElL, 0.2f); S(HumanRig.Joint.ElR, 0.2f);
                S(HumanRig.Joint.SpineZ, sw * 0.08f);
                S(HumanRig.Joint.ThLX, 0.15f); S(HumanRig.Joint.ThRX, -0.1f);
                S(HumanRig.Joint.KnL, -0.2f); S(HumanRig.Joint.KnR, -0.2f);
                rig.SetPoseName("rope");
                return true;
            }
            case "swing":
            {   // hands together on the rope, legs swinging with the lean
                float lean = t.SwingLean;
                S(HumanRig.Joint.ShLX, 3.05f); S(HumanRig.Joint.ShRX, 3.05f);
                S(HumanRig.Joint.ShLZ, 0.12f); S(HumanRig.Joint.ShRZ, -0.12f);
                S(HumanRig.Joint.ElL, 0.3f); S(HumanRig.Joint.ElR, 0.3f);
                S(HumanRig.Joint.ThLX, 0.5f * lean + 0.2f); S(HumanRig.Joint.ThRX, 0.5f * lean + 0.25f);
                S(HumanRig.Joint.KnL, -0.4f); S(HumanRig.Joint.KnR, -0.5f);
                rig.SetRoot(Vector3.Zero, new Vector3(-lean * 0.35f, 0f, 0f));
                rig.SetPoseName("swing");
                return true;
            }
        }
        return false;
    }
}
