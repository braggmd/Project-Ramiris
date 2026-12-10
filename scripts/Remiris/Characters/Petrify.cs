using System.Collections.Generic;
using Godot;
using Remiris.Shared;

namespace Remiris.Characters;

/// <summary>v10 job 5 (12/10, Claude DRAFT; Oriid's defeat canon 12/06): every defeat turns the body to stone the moment
/// death is confirmed. A white flash, then slightly rough white marble, frozen in its pose. A standing body jerks and
/// stones, then the statue tips; a neck blow (a grab, a bite) stones it at once with no jerk. Restore undoes all of it.
/// One helper for the player, companions and story bodies, so every stone looks the same.</summary>
public static class Petrify
{
    const string MetaOn = "petrified", MetaMat = "petrify_mat";
    static StandardMaterial3D _marble;

    /// <summary>Rough white marble: an off-white base with a fine noise in the roughness and a faint grain in the colour.</summary>
    public static StandardMaterial3D Marble => _marble ??= new StandardMaterial3D
    {
        AlbedoColor = new Color(Constants.StoneColor),
        Roughness = 0.92f,
        RoughnessTexture = new NoiseTexture2D { Noise = new FastNoiseLite { Frequency = 0.08f }, Seamless = true, Width = 128, Height = 128 },
        AlbedoTexture = new NoiseTexture2D { Noise = new FastNoiseLite { Frequency = 0.02f, Seed = 7 }, Seamless = true, Width = 128, Height = 128,
            ColorRamp = new Gradient { Colors = new[] { new Color(Constants.StoneColor).Darkened(0.08f), new Color(Constants.StoneColor) } } },
        Uv1Triplanar = true,
        ResourceName = "PetrifyMarble",
    };

    public static bool IsStone(Node n) => n != null && GodotObject.IsInstanceValid(n) && n.HasMeta(MetaOn);

    /// <summary>Turn a body to stone. <paramref name="skip"/> leaves a subtree alone (the player's camera rig).
    /// <paramref name="topple"/> is the node that tips over after the stone sets (a standing body's rig), or null.</summary>
    /// <summary>A body has begun to turn to stone (systems lane 12/10: Lirael's line about the trees at the edge).</summary>
    public static event System.Action<Node3D> Stoned;

    public static void Stone(Node3D body, bool instant, Node3D topple = null, Node skip = null)
    {
        if (body == null || !GodotObject.IsInstanceValid(body) || IsStone(body)) return;
        body.SetMeta(MetaOn, true);
        Stoned?.Invoke(body);
        Flash(body);
        StoneSound(body, "stone_defeat");   // sound pass 12/10: the stone creeps, grinds and sets
        if (instant || !body.IsInsideTree()) { Set(body, skip, topple); return; }
        // a standing body jerks once (a hard twitch of the rig), then the stone sets and it tips
        var rig = topple ?? body;
        var tw = rig.CreateTween();
        var r0 = rig.Rotation;
        tw.TweenProperty(rig, "rotation", r0 + new Vector3(Mathf.DegToRad(-9f), Mathf.DegToRad(6f), 0f), Constants.StoneJerkSeconds * 0.4f);
        tw.TweenProperty(rig, "rotation", r0, Constants.StoneJerkSeconds * 0.6f);
        tw.TweenCallback(Callable.From(() => { if (IsStone(body)) Set(body, skip, topple); }));
    }

    static void Set(Node3D body, Node skip, Node3D topple)
    {
        foreach (var n in body.FindChildren("*", "", true, false))
        {
            if (skip != null && (n == skip || skip.IsAncestorOf(n))) continue;
            switch (n)
            {
                case MeshInstance3D m:
                    if (!m.HasMeta(MetaOn)) { m.SetMeta(MetaOn, true); if (m.MaterialOverride != null) m.SetMeta(MetaMat, m.MaterialOverride); }   // a Nil meta is no meta: keep the flag apart
                    m.MaterialOverride = Marble;
                    break;
                case AnimationMixer a:   // AnimationPlayer and AnimationTree: stop processing, the pose stays
                    a.SetMeta(MetaOn, (int)a.ProcessMode);
                    a.ProcessMode = Node.ProcessModeEnum.Disabled;
                    break;
                case GpuParticles3D or CpuParticles3D or OmniLight3D or SpotLight3D when n.GetParent() != body && !n.HasMeta("petrify_flash"):
                    if (n is Node3D v && v.Visible) { v.SetMeta(MetaOn, true); v.Visible = false; }   // a stone body carries no glow
                    break;
            }
        }
        if (topple != null && GodotObject.IsInstanceValid(topple) && topple.IsInsideTree())
        {
            topple.SetMeta("petrify_rot", topple.Rotation);
            var tip = topple.CreateTween();
            _tips[topple.GetInstanceId()] = tip;
            tip.TweenProperty(topple, "rotation", topple.Rotation + new Vector3(Mathf.DegToRad(-Constants.StoneTippedDegrees), 0f, 0f), Constants.StoneTipSeconds)
                .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        }
    }

    /// <summary>Sound pass 12/10: the player hears their own stone up close (2D); anyone else's where it stands. A body
    /// already gone from the tree (a test rig, a cleared foe) is silent.</summary>
    public static void StoneSound(Node3D body, string id)
    {
        if (!body.IsInsideTree()) return;
        Remiris.Audio.AudioHooks.Play(id, body is Remiris.Player.PlayerController ? null : body.GlobalPosition);
        if (id == "stone_defeat" && body is Remiris.Player.PlayerController) Remiris.Audio.Stingers.Play("death_outside");
    }

    /// <summary>The white flash at the moment of stone (a light on the body; the player's screen wash is the HUD's).</summary>
    static void Flash(Node3D body)
    {
        if (!body.IsInsideTree()) return;
        var flash = new OmniLight3D { Name = "PetrifyFlash", LightColor = new Color("#FFF6E8"), LightEnergy = Constants.SoulFlashEnergy, OmniRange = 6f, Position = new Vector3(0, 0.9f, 0) };
        flash.SetMeta("petrify_flash", true);
        body.AddChild(flash);
        var tw = flash.CreateTween();
        tw.TweenProperty(flash, "light_energy", 0f, Constants.SoulFlashTime);
        tw.TweenCallback(Callable.From(flash.QueueFree));
    }

    /// <summary>Flesh again: materials, animation, glows and the tipped rig back as they were.</summary>
    public static void Restore(Node3D body, Node3D topple = null)
    {
        if (!IsStone(body)) return;
        body.RemoveMeta(MetaOn);
        StoneSound(body, "stone_recover");
        foreach (var n in body.FindChildren("*", "", true, false))
        {
            if (n is MeshInstance3D m && m.HasMeta(MetaOn))
            {
                m.MaterialOverride = m.HasMeta(MetaMat) ? m.GetMeta(MetaMat).As<Material>() : null;
                m.RemoveMeta(MetaOn); if (m.HasMeta(MetaMat)) m.RemoveMeta(MetaMat);
            }
            else if (n is AnimationMixer a && a.HasMeta(MetaOn)) { a.ProcessMode = (Node.ProcessModeEnum)a.GetMeta(MetaOn).AsInt32(); a.RemoveMeta(MetaOn); }
            else if (n is Node3D v && v.HasMeta(MetaOn) && n is not MeshInstance3D) { v.Visible = true; v.RemoveMeta(MetaOn); }
        }
        if (topple != null && GodotObject.IsInstanceValid(topple))
        {
            if (_tips.Remove(topple.GetInstanceId(), out var tip) && GodotObject.IsInstanceValid(tip)) tip.Kill();
            if (topple.HasMeta("petrify_rot")) { topple.Rotation = topple.GetMeta("petrify_rot").AsVector3(); topple.RemoveMeta("petrify_rot"); }
        }
    }

    /// <summary>How many of a body's meshes wear the marble now (tests).</summary>
    public static int StoneMeshes(Node3D body)
    {
        int k = 0;
        foreach (var n in body.FindChildren("*", "MeshInstance3D", true, false)) if (n is MeshInstance3D m && m.MaterialOverride == Marble) k++;
        return k;
    }

    static readonly Dictionary<ulong, Tween> _tips = new();
}
