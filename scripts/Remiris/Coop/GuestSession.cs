using System.Linq;
using Godot;
using Remiris.Characters;
using Remiris.Core;
using Remiris.Player;
using Remiris.Shared;

namespace Remiris.Coop;

/// <summary>
/// C3 (v9 co-op, OPTION): what a guest takes home from a friend's world (Oriid 12/02: reduced rate like Dark Souls /
/// Elden Ring; card: no story credit). While seat 2 plays as a guest:
///   XP: CoopGuestXpRate (0.5, 0.4 on Harsh) of what the guest earns. Earned = foes the guest finishes (CoopKillXp),
///       half of that for a foe that falls near the guest, and the host world's milestone and quest pay-outs.
///   Loot: everything in the guest's own inventory and hands when they leave.
///   Story: nothing. Host story flags are never written to the guest; each one the guest was present for becomes a
///       read-only guest.* deed (flavour and achievements only, DeedsRecord.VisibleToStory is false).
/// The host's own XP and flags are untouched. End() returns the guest's save, ready to write to their profile.
/// </summary>
public sealed class GuestSession
{
    public PlayerController Guest { get; }
    public GuestProfile Profile { get; }
    public float Rate { get; }
    /// <summary>Raw XP the guest earned this session, before the rate.</summary>
    public float Earned { get; private set; }
    public int Kills { get; private set; }
    public int Assists { get; private set; }
    public bool Open { get; private set; }
    public float Award => Mathf.Floor(Earned * Rate);

    public static float RateFor(string difficulty) => difficulty == "Harsh" ? Constants.CoopGuestXpRateHarsh : Constants.CoopGuestXpRate;

    public GuestSession(PlayerController guest, GuestProfile profile, string difficulty)
    {
        Guest = guest;
        Profile = profile ?? new GuestProfile { ProfileId = "local-guest" };
        Rate = RateFor(difficulty);
        Profile.XpMultiplier = Rate;
        HealthComponent.AnyDeath += OnDeath;
        Remiris.Skills.SoulProgress.WorldPaid += OnWorldPaid;
        StoryFlags.FlagSet += OnFlag;
        Open = true;
    }

    static bool IsGuestSource(Node source, Node guest)
    {
        for (var n = source; n != null; n = n.GetParent()) if (n == guest) return true;
        return false;
    }

    void OnDeath(HealthComponent hc, Node source)
    {
        if (!Open || !GodotObject.IsInstanceValid(Guest)) return;
        var body = hc.GetParent();
        if (body == null || body == Guest || body is PlayerController) return;
        if (source != null && IsGuestSource(source, Guest)) { Kills++; Earned += Constants.CoopKillXp; return; }
        if (body is Node3D b3 && b3.GlobalPosition.DistanceTo(Guest.GlobalPosition) <= Constants.CoopAssistRange)
        { Assists++; Earned += Constants.CoopKillXp * 0.5f; }
    }

    void OnWorldPaid(string id, float xp) { if (Open) Earned += xp; }

    void OnFlag(string flag)
    {
        if (!Open || string.IsNullOrEmpty(flag) || SaveSchema.IsGuestFlag(flag)) return;
        Profile.Deeds.Append(SaveSchema.GuestPrefix + "witnessed." + flag);
    }

    /// <summary>The guest's save as it would be if they left now. Does not close the session or change the profile.</summary>
    public CharacterSave Snapshot()
    {
        var c = Profile.ExportUnchanged();
        if (!Open) return c;
        c.Xp += (int)Award;
        if (GodotObject.IsInstanceValid(Guest) && Guest.Inventory != null) c.Loot = LootNow();
        return c;
    }

    System.Collections.Generic.List<string> LootNow()
    {
        var inv = Guest.Inventory;
        return inv.Items.Select(p => p.Item).Concat(new[] { inv.LeftHand, inv.RightHand, inv.EquippedMagazine })
            .Where(i => i != null).Distinct().Select(i => i.Def.Id).ToList();   // a two-handed weapon sits in both hands once
    }

    /// <summary>Closes the session: adds the XP and copies the loot. Safe to call twice.</summary>
    public CharacterSave End()
    {
        if (Open)
        {
            Open = false;
            HealthComponent.AnyDeath -= OnDeath;
            Remiris.Skills.SoulProgress.WorldPaid -= OnWorldPaid;
            StoryFlags.FlagSet -= OnFlag;
            Profile.Xp += (int)Award;
            if (GodotObject.IsInstanceValid(Guest) && Guest.Inventory != null) Profile.Loot.Items = LootNow();
        }
        return Profile.ExportUnchanged();
    }
}
