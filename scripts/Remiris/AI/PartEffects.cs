using Godot;
using Remiris.Combat;
using Remiris.Shared;

namespace Remiris.AI;

/// <summary>Combat overhaul (Oriid playtest 12/10: "body-part hitboxes, torso, legs, hands, so effects land per part")
/// [DRAFT - Claude, PROTOTYPE numbers in Constants]. What a landed blow does beyond its damage, by where it landed:
///   Head  - a blunt blow dazes fodder (a short stun); other foes not huge, and fodder hit by a heavy cut, are rocked back.
///   Legs  - a cut or a blow hobbles (slower for a while); a heavy blow trips fodder.
///   Arms  - the weapon arm is weakened (its blows hit softer for a while); a hand strike stops a swing.
///   Arts  - Root throw throws fodder down; Wrist breaker always stops a swing and weakens.
/// A short callout ("HEAD", "LEGS", "ARM") floats up so the player can read it.</summary>
public static class PartEffects
{
    public static int Dazes { get; private set; }
    public static int Hobbles { get; private set; }
    public static int Trips { get; private set; }
    public static int ArmWeakens { get; private set; }
    public static int Disarms { get; private set; }
    public static int Throws { get; private set; }
    public static string LastCallout { get; private set; } = "";

    public static void Land(Node n, BodyPart part, DamageType type, bool heavy, Node3D source, string art)
    {
        Callout(n, part);
        if (n is Remiris.World.TrainingDummy td) td.FlashPart(part);   // pass 2: the struck part lights up on a practice dummy
        var e = Find(n);
        if (e == null || e.State == AiState.Dead) return;
        bool big = e.HeavyBody;
        bool fodder = !e.HasPosture;
        if (art == MartialStyles.Stone.Id)
        {   // Root throw: fodder goes down, an elite's guard already took the art's posture
            if (fodder && !big) { e.StunFor(Constants.PartThrowStun); e.ApplyCentralImpulse(Vector3.Up * e.Mass * 3f); Throws++; }
            return;
        }
        switch (part)
        {
            case BodyPart.Head:
                if (!big && type == DamageType.Blunt && fodder) { e.StunFor(Constants.PartDazeTime); Dazes++; }
                else if (!big && (type == DamageType.Blunt || heavy)) e.RockHead();
                break;
            case BodyPart.Legs:
                if (type is DamageType.Slash or DamageType.Blunt) { e.Hobble(Constants.PartHobbleTime); Hobbles++; }
                if (heavy && fodder && !big) { e.StunFor(Constants.PartTripStun); Trips++; }
                break;
            case BodyPart.ArmL or BodyPart.ArmR:
                bool weaponArm = part == BodyPart.ArmR || e.Kind == EnemyAI.ThrallKind.Hulk;   // the Hulk fights with both
                if (weaponArm || art == MartialStyles.River.Id) { e.WeakenArm(Constants.PartArmWeakTime); ArmWeakens++; }
                if (art == MartialStyles.River.Id || (fodder && type != DamageType.Blunt)) { if (e.InterruptSwing()) Disarms++; }
                break;
        }
    }

    static EnemyAI Find(Node n)
    {
        for (var c = n; c != null; c = c.GetParent()) if (c is EnemyAI e) return e;
        return null;
    }

    static void Callout(Node n, BodyPart part)
    {
        string text = DamageTypes.Callout(part);
        if (text.Length == 0 || n is not Node3D b || !b.IsInsideTree()) return;
        LastCallout = text;
        var world = b.GetTree().CurrentScene ?? b.GetParent();
        if (world == null) return;
        var (h, _, baseY) = HitZones.Size(b);
        var col = part == BodyPart.Head ? new Color(1f, 0.85f, 0.4f) : part == BodyPart.Legs ? new Color(0.6f, 0.85f, 1f) : new Color(0.85f, 0.9f, 0.75f);
        Remiris.Feedback.DamageNumber.SpawnText(world, b.GlobalPosition + Vector3.Up * (baseY + h + 0.35f), text, col);
    }
}
