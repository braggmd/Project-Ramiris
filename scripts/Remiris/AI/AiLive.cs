using System.Collections.Generic;
using Godot;

namespace Remiris.AI;

/// <summary>
/// M2 yield, M3 control lapse, and M4 body posture, switched on.
/// Gym factions only. The kid never enters the yield flow. Lapse is instinct, not a choice.
/// </summary>
public sealed class GymMind
{
    public static readonly List<GymMind> Live = new();
    public static bool Enabled = true;

    public AiFaction Faction = AiFaction.GymA;
    public string Type = "guard";
    public bool Human;
    public bool Kid;
    public bool Yielded;
    public bool Disarmed;
    public bool Dead;
    public bool Attacking = true;
    public bool FakeSurrender;
    public YieldChoice? Choice;
    public string Lapse = "controlled";
    public float LostFor;
    /// <summary>0 is upright. 1 is the weapon lowered on the body.</summary>
    public float Posture;
    public Vector3 Position;

    public static GymMind Spawn(AiFaction faction, string type, bool kid = false)
    {
        var arch = AiArchetypes.Of(type);
        var mind = new GymMind
        {
            Faction = faction,
            Type = string.IsNullOrEmpty(type) ? "guard" : type,
            Human = arch.Human && !kid,
            Kid = kid,
        };
        Live.Add(mind);
        return mind;
    }

    public static void Clear() { Live.Clear(); LeaderOrder.Clear(); }

    public static void TickAll(float dt)
    {
        if (!Enabled) return;
        foreach (var mind in Live) mind.Tick(dt);
        LeaderOrder.Tick(dt);
    }

    public void Tick(float dt)
    {
        if (Dead) { Attacking = false; Posture = 1f; return; }
        if (Human || Kid) return;
        LostFor += dt;
        string was = Lapse;
        Lapse = ControlLapse.Phase(Type, LostFor);
        if (Lapse != was && Lapse is "stall" or "scatter" or "rampage" or "feral")
            Remiris.Audio.AiSfx.Play(Type, "lapse");
        if (Lapse == "stall") { Attacking = false; Posture = 0.2f; }
        else if (Lapse == "scatter") { Attacking = false; Posture = 0.45f; Position += Vector3.Forward * dt * 2f; }
        else if (Lapse == "feral") { Attacking = true; Posture = 0.3f; }   // Oriid 12/04: off the leash, no plan, still fighting
        else if (Lapse == "rampage") { Attacking = true; Posture = 0.25f; Position += Vector3.Back * dt * 2f; }
        else { Attacking = true; if (Posture < 0.2f) Posture = 0f; }
    }

    /// <summary>A broken human offers spare, disarm, or kill. A kid or a Warden is refused.</summary>
    public void Offer(YieldChoice choice)
    {
        var result = HumanYield.Offer(Human, Kid, Type, choice);
        FakeSurrender = result.FakeSurrender;
        if (!result.Allowed)
        {
            Yielded = false;
            return;
        }
        Yielded = true;
        Choice = choice;
        Remiris.Audio.AiSfx.Play(Type, "yield");
        Attacking = false;
        Posture = 1f;
        Disarmed = choice == YieldChoice.Disarm;
        Dead = choice == YieldChoice.Kill;
    }
}

/// <summary>P4 leader commands. Burst is Harsh adults only. Retreat-to-heal is humans only.</summary>
public static class LeaderOrder
{
    public const float TellMin = 0.4f;
    public const float Cooldown = 8f; // PROTOTYPE s
    public const float BurstSeconds = 2f; // PROTOTYPE s

    public static string Name = "";
    public static float Tell;
    public static float Windup;
    public static bool Parryable;
    public static bool Cancelled;
    public static int Flankers;
    public static bool Aborted;
    public static int ExtraSlots;
    public static bool Healing;
    public static float Since;
    public static float Progress;

    public static void Clear()
    {
        Name = "";
        Tell = Windup = Since = Progress = 0f;
        Parryable = Cancelled = Aborted = Healing = false;
        Flankers = ExtraSlots = 0;
    }

    public static void Duel()
    {
        Clear();
        Name = "duel";
        Tell = 0.45f;
        Windup = Tell;
        Parryable = true;
    }

    public static void Flank()
    {
        Clear();
        Name = "flank";
        Tell = 0.45f;
        Windup = Tell;
        Flankers = 1;
    }

    public static void Burst(bool harsh, bool adult, bool vsKid)
    {
        Clear();
        Name = "burst";
        Tell = 0.45f;
        Windup = Tell;
        if (harsh && adult && !vsKid) ExtraSlots = 1;
    }

    public static void Retreat(bool human)
    {
        Clear();
        Name = "retreat";
        Tell = 0.45f;
        Windup = Tell;
        Healing = human;
    }

    public static void Stagger()
    {
        if (Windup > 0f) Cancelled = true;
    }

    public static void Tick(float dt)
    {
        if (Name == "" || Cancelled) return;
        Since += dt;
        if (Windup > 0f) Windup = Mathf.Max(0f, Windup - dt);
        if (Name == "flank" && Windup <= 0f && Progress <= 0f) Aborted = true;
        if (Name == "burst" && ExtraSlots > 0 && Since > Tell + BurstSeconds) ExtraSlots = 0;
    }
}
