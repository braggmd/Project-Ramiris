using Godot;
using Remiris.Shared;

namespace Remiris.Field;

/// <summary>
/// v7.2 charge account. Each hand fills on its own 0.7 s clock. A completed fill joins the shared store
/// until that store holds 8, then that hand's one live slot. An unfinished fill is dropped on release.
/// The store sits for 6 s and then drains over 5 s. Light versus heavy is not chosen from this count.
/// Spending a cast from the store is not decided: <see cref="DualHeavyCost"/> only checks the 6–10 range.
/// </summary>
public static class ChargeLedger
{
    public static float FillLeft { get; private set; }
    public static float FillRight { get; private set; }
    public static int LiveLeft { get; private set; }
    public static int LiveRight { get; private set; }
    public static int SharedBank { get; private set; }
    public static float Stored { get; private set; }
    public static float HoldAge { get; private set; }
    public static bool Draining { get; private set; }
    public static int Completions { get; private set; }
    public static int Discards { get; private set; }

    /// <summary>PROTOTYPE. Not a per-power table. 0 means the heavy dual cost is not chosen.</summary>
    public static int DualHeavyCost { get; private set; }

    public static void Reset()
    {
        FillLeft = FillRight = 0f;
        LiveLeft = LiveRight = SharedBank = 0;
        Stored = 0f;
        HoldAge = 0f;
        Draining = false;
        Completions = Discards = 0;
        DualHeavyCost = 0;
    }

    public static float FillOf(Hand h) => h == Hand.Left ? FillLeft : FillRight;
    public static float FillFraction(Hand h) => Mathf.Clamp(FillOf(h) / Constants.ChargeFillSeconds, 0f, 1f);
    public static int LiveOf(Hand h) => h == Hand.Left ? LiveLeft : LiveRight;

    public static void Tick(float d, bool leftHeld, bool rightHeld)
    {
        if (d < 0f) d = 0f;
        float fillL = FillLeft, fillR = FillRight;
        int liveL = LiveLeft, liveR = LiveRight;
        Advance(ref fillL, ref liveL, leftHeld, d);
        Advance(ref fillR, ref liveR, rightHeld, d);
        FillLeft = fillL; FillRight = fillR; LiveLeft = liveL; LiveRight = liveR;
        if (!leftHeld && FillLeft > 0f) { FillLeft = 0f; Discards++; }
        if (!rightHeld && FillRight > 0f) { FillRight = 0f; Discards++; }
        if (leftHeld || rightHeld)
        {
            HoldAge = 0f;
            Draining = false;
            return;
        }
        if (SharedBank <= 0 && Stored <= 0.001f) { HoldAge = 0f; Draining = false; Stored = 0f; return; }
        if (!Draining)
        {
            HoldAge += d;
            if (HoldAge <= Constants.ChargeStoreHold) return;
            Draining = true;
            _drainFrom = Mathf.Max(1, SharedBank);
            Stored = SharedBank;
        }
        float rate = Constants.ChargeStoreDrain <= 0f ? Stored : _drainFrom / Constants.ChargeStoreDrain;
        Stored = Mathf.Max(0f, Stored - d * rate);
        SharedBank = Stored <= 0.001f ? 0 : Mathf.CeilToInt(Stored - 0.0001f);
        if (Stored <= 0.001f) { Stored = 0f; SharedBank = 0; Draining = false; HoldAge = 0f; }
    }

    static int _drainFrom = 1;

    static void Advance(ref float fill, ref int live, bool held, float d)
    {
        if (!held) return;
        fill += d;
        while (fill >= Constants.ChargeFillSeconds - 0.0001f)
        {
            fill -= Constants.ChargeFillSeconds;
            Completions++;
            if (SharedBank < Constants.ChargeBankMax) { SharedBank++; Stored = SharedBank; HoldAge = 0f; Draining = false; }
            else if (live < 1) live = 1;
            else Discards++;
        }
    }

    /// <summary>True when cost is inside the approved 6–10 band. Does not spend, and does not pick a power's cost.</summary>
    public static bool AcceptDualHeavyCost(int cost)
    {
        if (cost < Constants.ChargeCostDualHeavyMin || cost > Constants.ChargeCostDualHeavyMax) return false;
        DualHeavyCost = cost;
        return true;
    }
}
