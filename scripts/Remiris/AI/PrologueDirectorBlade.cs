using System.Linq;
using Godot;
using Remiris.Audio;

namespace Remiris.AI;

public enum BladeTutorialStep { Off, Attack, Block, BlockLunge, Parry, DriveBack, Done }

/// <summary>v5.5 corpse weapon (Oriid; Dark Cloud 2's opening): the fallen King's Guard lies beside the main path before
/// checkpoint 1 with its short blade. Taking it starts a small combat + block tutorial against ONE lone Warden: light
/// attack, hold block, block its lunge, a timed block (parry) that staggers it, then drive it off. The kid keeps the blade
/// and can fight off a single Pack Hunter or Warden. Blocks never work against a Hulk (instant death) or a Pack Hunter's
/// bite-hold (a grab). Placeholder numbers in StealthTuning.</summary>
public partial class PrologueDirector
{
    public GuardCorpse Corpse { get; private set; }
    public BladeTutorialStep Tutorial { get; private set; } = BladeTutorialStep.Off;
    public EnemyAI TutorialThrall { get; private set; }
    public int Blocks { get; private set; }
    public int Parries { get; private set; }
    public int BlocksIgnored { get; private set; }
    public bool TutorialComplete => Tutorial == BladeTutorialStep.Done;
    float _tutT, _tutDoneT;
    int _tutSwings0, _tutHits0, _tutBlocks0, _tutParries0;

    public string TutorialPrompt => Tutorial switch
    {
        BladeTutorialStep.Attack => "KNIGHT'S SWORD (right hand)  -  RMB / RT: light attack. Swing once.",
        BladeTutorialStep.Block => "Hold Left Ctrl / LB: after 0.5 s you switch to DEFENSE - keep holding to BLOCK (you move slowly). Hold it now.",
        BladeTutorialStep.BlockLunge => "A Warden! Face it and HOLD Left Ctrl / RB (block) as it lunges.",
        BladeTutorialStep.Parry => "PARRY: TAP Left Ctrl / RB just as it lunges - it staggers.",
        BladeTutorialStep.DriveBack => "It's stunned - COUNTER (RMB / RT): double damage! Then drive it off.",
        BladeTutorialStep.Done when _tutDoneT > 0f => "You keep the knight's sword: you can fight off ONE Pack Hunter or Warden. Never a Hulk; a pack bite can't be blocked.",
        _ => "",
    };

    static readonly System.Func<bool> _tutCombat = () => true;
    bool _tutOverrideSet;   // v5.7: the blade tutorial counts as combat (context button = parry / guard)

    void LayCorpse()
    {
        if (Corpse != null && IsInstanceValid(Corpse)) Corpse.QueueFree();
        Corpse = null;
        if (!Checkpoints.TryGetValue("Checkpoint_PlazaStart", out var a) || !Checkpoints.TryGetValue("Checkpoint_PrologueCP1", out var b)) return;
        // the point on the main path line nearest the 55 % mark between the start and CP1
        var pts = new System.Collections.Generic.List<Vector3> { a };
        if (Paths.TryGetValue(Path.ToString(), out var path)) pts.AddRange(path);
        var want = a.Lerp(b, StealthTuning.CorpseAlongToCP1);
        Vector3 best = want, dir = Flat(b - a).Normalized(); float bd = 1e9f;
        for (int i = 1; i < pts.Count; i++)
        {
            var p0 = pts[i - 1]; var p1 = pts[i]; var v = Flat(p1 - p0); if (v.LengthSquared() < 0.01f) continue;
            float t = Mathf.Clamp(Flat(want - p0).Dot(v) / v.LengthSquared(), 0f, 1f);
            var q = p0 + (p1 - p0) * t; float dd = Flat(q - want).Length();
            if (dd < bd) { bd = dd; best = q; dir = v.Normalized(); }
        }
        var space = GetWorld3D().DirectSpaceState;
        foreach (float side in new[] { 1f, -1f, 0.6f, -0.6f })
        {
            var p = best + new Vector3(-dir.Z, 0, dir.X) * StealthTuning.CorpseSideOffset * side;
            var down = ThrownRock.Ray(space, p + Vector3.Up * 2.5f, p + Vector3.Down * 4f, Child.GetRid());
            if (down.Count == 0) continue;
            var floor = (Vector3)down["position"];
            using var q = new PhysicsShapeQueryParameters3D { Shape = new SphereShape3D { Radius = 0.45f }, Transform = new Transform3D(Basis.Identity, floor + Vector3.Up * 0.55f) };
            if (space.IntersectShape(q, 1).Count > 0) continue;
            Corpse = GuardCorpse.Make(floor, Mathf.Atan2(-dir.X, -dir.Z));
            AddChild(Corpse);
            return;
        }
    }

    void OnBladeTaken(Remiris.Player.PlayerController kid)
    {
        if (!Active || kid != Child || Tutorial != BladeTutorialStep.Off) return;
        Tutorial = BladeTutorialStep.Attack; _tutT = 0f;
        _tutSwings0 = Child.BladeSwings;
    }

    /// <summary>A Thrall lunge is about to land: blocked / parried? (Hulks and grabs never get here.)</summary>
    bool TryBlock(EnemyAI by)
    {
        if (by == null || !Child.HasBlade || !(Child.IsBlocking || Child.ParryReady) || Child.Stunned || Child.Grabbed) return false;   // v5.7: tap LB = parry, Defense + hold = block
        if (by.Kind == EnemyAI.ThrallKind.Hulk) { BlocksIgnored++; return false; }
        var fwd = -Child.GlobalBasis.Z; fwd.Y = 0f;
        var to = Flat(by.GlobalPosition - Child.GlobalPosition);
        if (to.LengthSquared() > 1e-4f && Mathf.RadToDeg(fwd.AngleTo(to)) > StealthTuning.BlockArcDeg) return false;   // blocking the wrong way
        if (Child.ParryReady)
        {
            Parries++;
            by.Parried(StealthTuning.ParryStagger);
            AudioHooks.Play("parry", by.GlobalPosition);
            Child.Post(by.Kind == EnemyAI.ThrallKind.PackHunter ? "PARRY! It's stunned - COUNTER now to kill it!" : "PARRY! It's stunned - COUNTER now for double damage!");
        }
        else
        {
            Blocks++;
            AudioHooks.Play("block", Child.GlobalPosition);
            var away = to.LengthSquared() > 1e-4f ? -to.Normalized() : Child.GlobalBasis.Z;
            Child.Stagger(0.12f, away * StealthTuning.BlockPushback);
            Child.Post("Blocked!");
        }
        return true;
    }

    /// <summary>Tests: the given lunge connects now (through the block check).</summary>
    public bool DebugLunge(EnemyAI by) { int h = HitsTaken; OnThrallAttack(by, ThrallAttack.Lunge); return HitsTaken > h; }

    void TutorialTick(float d)
    {
        bool tutFight = Tutorial is BladeTutorialStep.Block or BladeTutorialStep.BlockLunge or BladeTutorialStep.Parry or BladeTutorialStep.DriveBack;
        if (Child != null && tutFight) { Child.CombatOverride = _tutCombat; _tutOverrideSet = true; }
        else if (Child != null && _tutOverrideSet) { if (Child.CombatOverride == _tutCombat) Child.CombatOverride = null; _tutOverrideSet = false; }
        if (Tutorial == BladeTutorialStep.Off) return;
        _tutT += d;
        switch (Tutorial)
        {
            case BladeTutorialStep.Attack:
                if (Child.BladeSwings > _tutSwings0) { Tutorial = BladeTutorialStep.Block; _tutT = 0f; }
                break;
            case BladeTutorialStep.Block:
                if (Child.BlockHeldFor >= StealthTuning.TutorialBlockHold) { SpawnTutorialThrall(); Tutorial = BladeTutorialStep.BlockLunge; _tutT = 0f; _tutBlocks0 = Blocks; _tutParries0 = Parries; }
                break;
            case BladeTutorialStep.BlockLunge:
                if (Parries > _tutParries0) { Tutorial = BladeTutorialStep.DriveBack; _tutHits0 = TutorialHits; }
                else if (Blocks > _tutBlocks0) { Tutorial = BladeTutorialStep.Parry; _tutParries0 = Parries; }
                break;
            case BladeTutorialStep.Parry:
                if (Parries > _tutParries0) { Tutorial = BladeTutorialStep.DriveBack; _tutHits0 = TutorialHits; }
                break;
            case BladeTutorialStep.DriveBack:
                if (TutorialHits - _tutHits0 >= StealthTuning.TutorialDriveHits || TutorialThrall == null || !IsInstanceValid(TutorialThrall) || TutorialThrall.State == AiState.Dead)
                {
                    Tutorial = BladeTutorialStep.Done; _tutDoneT = StealthTuning.TutorialDoneCard;
                    if (TutorialThrall != null && IsInstanceValid(TutorialThrall)) TutorialThrall.DrivenOff();
                    _tutFleeT = 2.5f;
                    Child.Post(TutorialThrall == null || !IsInstanceValid(TutorialThrall) || TutorialThrall.State == AiState.Dead || TutorialThrall.Health.IsDead ? "Countered - it falls! You keep the knight's sword." : "It flees! You keep the knight's sword.");
                }
                break;
            case BladeTutorialStep.Done:
                if (_tutDoneT > 0f) _tutDoneT -= d;
                if (_tutFleeT > 0f && (_tutFleeT -= d) <= 0f && TutorialThrall != null && IsInstanceValid(TutorialThrall))
                { Thralls.Remove(TutorialThrall); TutorialThrall.QueueFree(); }
                break;
        }
    }
    float _tutFleeT;
    int TutorialHits => TutorialThrall != null && IsInstanceValid(TutorialThrall) ? TutorialThrall.BladeStruckCount : 999;

    void SpawnTutorialThrall()
    {
        var fwd = -Child.GlobalBasis.Z; fwd.Y = 0f; fwd = fwd.LengthSquared() > 0.01f ? fwd.Normalized() : Vector3.Forward;
        var at = Child.GlobalPosition + fwd * StealthTuning.TutorialSpawnAhead;
        var space = GetWorld3D().DirectSpaceState;
        var down = ThrownRock.Ray(space, at + Vector3.Up * 2.5f, at + Vector3.Down * 4f, Child.GetRid());
        if (down.Count > 0) at = (Vector3)down["position"];
        var w = EnemyAI.Spawn(_thrallRoot, "thrall_warden", at + Vector3.Up * 0.05f, Mathf.Atan2(fwd.X, fwd.Z), null, "tutorial");
        w.Target = Child;
        w.OnAttackLanded += OnThrallAttack;
        Thralls.Add(w);
        TutorialThrall = w;
        w.Sense.Awareness = 1f; w.Sense.LastKnown = Child.GlobalPosition; w.Sense.HasLastKnown = true; w.Sense.SinceSeen = 0f;
        w.Enter(AiState.Chase);
    }

    void BladeStart()
    {
        Tutorial = BladeTutorialStep.Off; TutorialThrall = null; Blocks = 0; Parries = 0; BlocksIgnored = 0; _tutDoneT = 0f; _tutFleeT = 0f;
        Child.DropBlade();
        Child.BladeTaken -= OnBladeTaken; Child.BladeTaken += OnBladeTaken;
        LayCorpse();
    }

    void BladeStop()
    {
        if (Corpse != null && IsInstanceValid(Corpse)) Corpse.QueueFree();
        Corpse = null; Tutorial = BladeTutorialStep.Off; TutorialThrall = null;
        if (Child != null && IsInstanceValid(Child)) { Child.DropBlade(); Child.BladeTaken -= OnBladeTaken; }
    }
}
