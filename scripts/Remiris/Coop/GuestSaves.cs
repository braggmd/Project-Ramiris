using System.Collections.Generic;
using System.Linq;
using Remiris.Core;

namespace Remiris.Coop;

/// <summary>
/// C3 (v9 co-op, OPTION): guest saves beside the real save slots. The guest's own character (XP, skills, loot, deeds)
/// lives in saves/guests/&lt;profile&gt;.json and travels with that person, never inside the host's story. While a guest is
/// in, every host save (manual or checkpoint) also lists both players in the slot's "players" rows and refreshes the
/// guest's file, so a crash mid-session loses nothing. A solo save still has no players key, as before.
/// </summary>
public static class GuestSaves
{
    public static string DefaultPath => SaveSystem.Dir + "/guests/local-guest.json";
    public static string PathFor(string profileId) => $"{SaveSystem.Dir}/guests/{(string.IsNullOrEmpty(profileId) ? "local-guest" : profileId)}.json";
    /// <summary>The session with a guest in it, if any.</summary>
    public static CoopSession Live;

    public static List<SlotRecord> RecordsForSave()
    {
        var s = Live;
        if (s == null || !Godot.GodotObject.IsInstanceValid(s) || !s.Joined || s.Guest == null) return null;
        var snap = s.Guest.Snapshot();
        return new List<SlotRecord>
        {
            new() { Id = "p1", Profile = "host", Xp = (int)Remiris.Skills.SoulProgress.Xp },
            new() { Id = "p2", Profile = snap.ProfileId, Xp = snap.Xp, RomanceLocked = true },
        };
    }

    /// <summary>Called after each host save: refreshes the guest's own file with what they have so far.</summary>
    public static void WriteLive()
    {
        var s = Live;
        if (s == null || !Godot.GodotObject.IsInstanceValid(s) || !s.Joined || s.Guest == null) return;
        GuestProfile.FromCharacter(s.Guest.Snapshot()).Write(s.GuestSavePath);
    }
}
