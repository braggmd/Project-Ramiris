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
            new() { Id = "p1", Profile = "host", Xp = (int)Remiris.Skills.SoulProgress.Xp, Marks = Remiris.Systems.Purse.Marks },
            new() { Id = "p2", Profile = snap.ProfileId, Xp = snap.Xp, RomanceLocked = true, Marks = Seat2Marks?.Invoke() ?? 0 },
        };
    }

    /// <summary>v9 front end: seat 2's purse. The co-op trade set (CoopPurse, CharacterSave.Marks) owns the real value; its
    /// glue sets these two: <c>Seat2Marks = () =&gt; CoopPurse.Marks(1)</c> and <c>SetSeat2Marks = m =&gt; { if (CoopPurse.Guest != null)
    /// CoopPurse.Guest.Marks = m; else CoopPurse.SetLoose(m); }</c>. Unset, a save records 0 and a load leaves seat 2's purse alone.</summary>
    public static System.Func<int> Seat2Marks;
    public static System.Action<int> SetSeat2Marks;
    /// <summary>Seat 2's marks from the last save loaded with a guest row (null = a solo save). Kept for a guest who joins later.</summary>
    public static int? LoadedSeat2Marks { get; private set; }

    /// <summary>On a load: hand seat 2's saved purse back (to the live guest, or held until one joins).</summary>
    public static void Restore(List<SlotRecord> rows)
    {
        var p2 = rows?.FirstOrDefault(r => r.Id == "p2");
        LoadedSeat2Marks = p2?.Marks;
        if (p2 != null) SetSeat2Marks?.Invoke(p2.Marks);
    }

    /// <summary>Called after each host save: refreshes the guest's own file with what they have so far.</summary>
    public static void WriteLive()
    {
        var s = Live;
        if (s == null || !Godot.GodotObject.IsInstanceValid(s) || !s.Joined || s.Guest == null) return;
        GuestProfile.FromCharacter(s.Guest.Snapshot()).Write(s.GuestSavePath);
    }
}
