using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Combat;
using Remiris.Story;
using Remiris.World;

namespace Remiris.Art;

/// <summary>v9 art swap: a proxy body on an <see cref="EnemyAI"/>, as its child "Look". Placement and looks only:
/// the combat thread owns which clip plays when (<see cref="ProxyArt.HookAnim"/>). The model is half-turned (proxies face
/// +Z, game bodies -Z); the greybox body stops rendering, and tells, cones, chains, wards and statuses keep showing.
/// A boss wears its Keeper / Cassius / Wade model in place of the foe model.</summary>
public partial class ProxyFoe : Node3D
{
    public EnemyAI Foe { get; private set; }
    public string File { get; private set; } = "";
    public Node3D Model { get; private set; }
    public Node Driver { get; private set; }
    float _hideT;

    /// <summary>Dress a foe from its enemy kind. The sparring knight in Holm's yard (tag "yard") wears the knight model
    /// on the cultist's clips (same bone tree). Null when the swap is off or the kind has no proxy.</summary>
    public static ProxyFoe Dress(EnemyAI e)
    {
        if (e == null || !ProxyArt.On || ProxyArt.FoeLook(e.Def.Id, e.Tag) is not { } look) return null;
        string file = CaptainFile(e) ?? look.file;   // a named captain wears its own body on the Warden clips
        var model = CombatAnim.LoadModel(file);
        if (model == null) return null;
        if ((e.Tag == "yard" || Remiris.Levels.StreetDangers.IsGuard(e)) && Reskin(model, "cast/yard_knight.glb", "knights_sword")) file = "cast/yard_knight.glb";
        return Put(e, model, file);
    }

    /// <summary>A boss body: the Keeper's (or Cassius's, Wade's) model replaces the foe model.</summary>
    public static ProxyFoe DressBoss(EnemyAI e, BossData data)
    {
        if (e != null && data != null && ProxyArt.On && CelestialBody.Is(data.Id)) { CelestialBody.Dress(e); return null; }   // 12/31: its true shape, built in code
        if (e == null || data == null || !ProxyArt.On || !ProxyArt.Bosses.TryGetValue(data.Id, out var b)) return null;
        var model = ProxyArt.Make($"anim/{b.file}_anims.glb");
        if (model == null) return null;
        foreach (var n in e.GetChildren())   // retire the foe model and its driver
            if (n is ProxyFoe || n is CombatAnimDriver) { e.RemoveChild(n); n.QueueFree(); }
        if (b.weapon != null && model.FindChild("RightHandGrip", true, false) is Node3D grip && ProxyArt.Make($"weapons/{b.weapon}.glb") is Node3D w)
            grip.AddChild(ProxyArt.Mark(w));   // the boss clips were posed with the blade along the grip's +Y
        return Put(e, model, $"anim/{b.file}_anims.glb", boss: true);
    }

    /// <summary>The three Warden captains (art 12/04): their anim files hold the six EN_warden_* clips under the Warden names, so the
    /// Warden driver plays them unchanged, plus duel moves EN_captain_&lt;id&gt;_&lt;move&gt; (<see cref="PlayCaptain"/>).</summary>
    public static readonly string[] Captains = { "ysgar", "hessa", "korrund" };

    /// <summary>The captain's anim file for a named Warden (WardenId ysgar / hessa / korrund), or null.</summary>
    public static string CaptainFile(EnemyAI e)
    {
        if (e == null || System.Array.IndexOf(Captains, e.WardenId ?? "") < 0) return null;
        var f = $"captain_{e.WardenId}_anims.glb";
        return ProxyArt.Has($"anim/{f}") ? f : null;
    }

    /// <summary>Re-dresses a Warden once its WardenId names a captain (the id is set after the spawn has dressed it as a plain
    /// Warden). Call it right after setting WardenId. Null when the foe is not a captain or the swap is off.</summary>
    public static ProxyFoe DressCaptain(EnemyAI e)
    {
        if (!ProxyArt.On || CaptainFile(e) is not { } file) return null;
        if (e.GetNodeOrNull<ProxyFoe>(ProxyArt.LookName) is { } had && had.File == file) return had;
        var model = CombatAnim.LoadModel(file);
        if (model == null) return null;
        foreach (var n in e.GetChildren())   // retire the plain Warden body and its driver
            if (n is ProxyFoe || n is CombatAnimDriver) { e.RemoveChild(n); n.QueueFree(); }
        return Put(e, model, file);
    }

    /// <summary>Plays a captain's duel move on its body: challenge, spare (the one mercy), last_stand, and Hessa's horn / drop_horn,
    /// Korrund's brace. Returns false when the foe is not a dressed captain or has no such clip.</summary>
    public static bool PlayCaptain(EnemyAI e, string move)
    {
        if (e?.GetNodeOrNull<ProxyFoe>(ProxyArt.LookName) is not { } p || !p.File.StartsWith("captain_")) return false;
        var ap = CombatAnim.FindPlayer(p.Model);
        var clip = $"EN_captain_{e.WardenId}_{move}";
        if (ap == null || !ap.HasAnimation(clip)) return false;
        ap.Play(clip);
        return true;
    }

    static ProxyFoe Put(EnemyAI e, Node3D model, string file, bool boss = false)
    {
        ProxyArt.Toon(model);
        var p = ProxyArt.Mark(new ProxyFoe { Name = ProxyArt.LookName, Foe = e, File = file, Model = ProxyArt.Mark(model) });
        p.AddChild(model);
        model.Rotation = new Vector3(0f, Mathf.Pi, 0f);
        e.AddChild(p);
        p.Driver = ProxyArt.HookAnim(e, p, foeFallback: !boss);   // a boss never takes its body kind's foe clips
        if (p.GetParent() == null) e.AddChild(p);   // an older AttachFoe that declined leaves it loose
        if (p.Driver == null) ProxyArt.LoopIdle(model);
        p.CallDeferred(MethodName.HideBody);
        Remiris.World.BodyMerge.Track(p);   // v9 draw-call pass 2: its pieces draw merged (each mesh node a bone)
        return p;
    }

    /// <summary>Swap the animated model's meshes for another model with the same bone tree: the skin's model node takes
    /// the anim model's name, so the clip tracks find it.</summary>
    static bool Reskin(Node3D animScene, string skinFile, string weapon)
    {
        var skin = ProxyArt.Make(skinFile);
        if (skin == null) return false;
        var animModel = animScene.GetChildren().OfType<Node3D>().FirstOrDefault();
        var skinModel = skin.GetChildren().OfType<Node3D>().FirstOrDefault();
        if (animModel == null || skinModel == null || CombatAnim.FindPlayer(animScene) == null) { skin.QueueFree(); return false; }
        string name = animModel.Name;
        animScene.RemoveChild(animModel); animModel.QueueFree();
        skin.RemoveChild(skinModel); skin.QueueFree();
        skinModel.Name = name;
        animScene.AddChild(skinModel);
        animScene.MoveChild(skinModel, 0);
        if (weapon != null && skinModel.FindChild("RightHandGrip", true, false) is Node3D grip && ProxyArt.Make($"weapons/{weapon}.glb") is Node3D w)
            grip.AddChild(ProxyArt.Mark(w));
        return true;
    }

    float _joltT, _joltAmt; Vector3 _joltAxis; bool _joltHooked;
    public int Jolts { get; private set; }
    /// <summary>12/31: a struck body rocks away from the blow for a moment. Elites and Hulks do not reel, and a hit on them showed
    /// only a flash; now it shows on the body, less the heavier it is. Looks only: nothing it is doing stops.</summary>
    void JoltTick(float d)
    {
        if (Foe == null || !IsInstanceValid(Foe)) return;
        if (!_joltHooked)
        {
            _joltHooked = true;
            Foe.Health.OnDamaged += (amt, src) =>
            {
                if (amt < 2f || src is not Node3D n || !IsInstanceValid(n) || !IsInstanceValid(this) || !IsInstanceValid(Foe) || Foe.Health.IsDead) return;
                var away = Foe.GlobalPosition - n.GlobalPosition; away.Y = 0f;
                if (away.LengthSquared() < 0.01f) return;
                float full = Foe.Kind == EnemyAI.ThrallKind.Hulk ? Remiris.Shared.Constants.HitJoltHulk : Foe.HasPosture ? Remiris.Shared.Constants.HitJoltElite : Remiris.Shared.Constants.HitJolt;
                _joltAxis = Foe.GlobalBasis.Inverse() * Vector3.Up.Cross(away.Normalized());
                _joltAmt = full * Mathf.Clamp(amt / 30f, 0.6f, 1.4f); _joltT = Remiris.Shared.Constants.HitJoltSeconds; Jolts++;
            };
        }
        if (_joltT <= 0f) return;
        _joltT -= d;
        float full = Remiris.Shared.Constants.HitJoltSeconds, gone = full - _joltT, rise = Remiris.Shared.Constants.HitJoltRise;
        float k = gone < rise ? gone / rise : Mathf.Max(0f, _joltT / (full - rise));   // over in a snap, back slower
        Quaternion = _joltT <= 0f || Foe.Health.IsDead ? Quaternion.Identity : new Quaternion(_joltAxis.Normalized(), _joltAmt * Mathf.SmoothStep(0f, 1f, k));
    }

    /// <summary>Hide the greybox, except tells, cones, chains, wards and status effects.</summary>
    void HideBody()
    {
        if (Foe == null || !IsInstanceValid(Foe)) return;
        ProxyArt.HideGreybox(Foe, n => n == this || n is StatusHost || n.Name.ToString().Contains("Chain")
            || n.Name.ToString().Contains("Ward") || n.Name.ToString().Contains("Tell") || n.Name.ToString() == "SightCone");
    }

    public override void _Process(double delta)
    {
        JoltTick((float)delta);
        LeapLookTick((float)delta);
        // parts added a moment after the spawn (roles, gear) get hidden too
        if (_hideT >= 0.3f) return;
        _hideT += (float)delta;
        if (_hideT >= 0.3f) HideBody();
    }
}
