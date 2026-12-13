using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Levels;

namespace Remiris.Story;

/// <summary>[DRAFT - Claude] 12/13 After chapter (Oriid's chapter map: Before, Chapters 1 to 5, After). After the credits
/// of an ending that leaves a world to live in, the campaign plays a short chapter on quest files (route "after"):
/// the morning after at the Flame's house, three writ jobs, the player naming their own candidate for the writ, and
/// the echo on the temple steps. The Flame stays in the open after a good ending (Oriid 12/13); after a scarred one
/// (Redemption, Iron Seal) it is back under its cloaks working the dark districts (flag after.open off).
/// The echo is the New Game+ hook tied to Remember: choosing to go back writes the soul file with everything the
/// knowledge ledger holds (<see cref="Rebirth.Carry.Knows"/>), and the next life starts on the Festival night with that
/// knowledge and the Remember reload already open.</summary>
public partial class Campaign
{
    public const string AfterRoute = "after", AfterFirstQuest = "q_after_morning";
    public const string FlagAfterOpen = "after.open", FlagGoBack = "after.go_back";

    /// <summary>Tests turn this off: the soul is still gathered (<see cref="NextLife"/>), but nothing is written or loaded.</summary>
    public static bool AfterRestarts = true;
    /// <summary>The soul file is written when a run ends (the credits, the echo), so the title's NEW LIFE can start the next
    /// life later. The test suite turns it off so its runs never leave a soul on disk.</summary>
    public static bool WritesSoul = true;

    /// <summary>The soul on disk if an earlier life wrote it; null if this life already did (the credits write it, the echo
    /// may write it again), so the run count goes up once a life.</summary>
    static Rebirth.Carry PriorSoul()
        => Rebirth.Read() is { } s && s.Run <= WorldState.GetInt("ngplus.run") ? s : null;

    /// <summary>12/13 continuity pass: a run that ended keeps its soul on disk, so a player who stayed at the echo (or saw
    /// an ending with no After) can begin again from the title's NEW LIFE.</summary>
    public static void KeepSoul(string cycle)
    {
        if (!WritesSoul || !EndingRun.Rebirths(cycle)) return;
        Rebirth.Write(Rebirth.Gather(cycle, last: PriorSoul()));
    }
    /// <summary>The soul the echo gathered when the player chose to go back (null until then).</summary>
    public Rebirth.Carry NextLife { get; private set; }
    /// <summary>Set by the echo before the plaza reloads; PlazaBoot applies it before the Festival starts.</summary>
    public static Rebirth.Carry PendingRebirth;

    /// <summary>Endings that keep a world to live in. Damnation and the Unmaking have no after.</summary>
    public static bool OpensAfter(string cycle) => cycle is not ("" or "damnation" or "the_unmaking");
    /// <summary>Endings that keep the city whole: the Flame stays in the open (Oriid 12/13).</summary>
    public static bool AfterInOpen(string cycle) => cycle is "ascension" or "saiyas_ascension" or "the_watch" or "the_parting" or "the_final_king";

    async Task After(int g)
    {
        string cycle = EndingRun.Cycle;
        if (cycle.Length > 0 && !OpensAfter(cycle)) return;
        if (cycle.Length == 0 || AfterInOpen(cycle)) StoryFlags.Set(FlagAfterOpen);   // a dev jump with no ending plays the open after
        Chapter = "after";
        QuestLog.Act = "epilogue";
        await QuestRun(g, AfterRoute, AfterFirstQuest);
    }

    /// <summary>The Cult cell under the Warrenrow: the reader and the ones who stayed for the reading.</summary>
    async Task AfterCell(int g)
    {
        var at = _kid.GlobalPosition;
        await Fight(g, "The cistern cell: break it up", () => new[]
        {
            Spawn("cultist", at + new Vector3(5f, 0f, 6f)), Spawn("cultist", at + new Vector3(-5f, 0f, 6f)),
            Spawn("cultist", at + new Vector3(0f, 0f, 9f)), Spawn("cultist", at + new Vector3(3f, 0f, 11f)),
        });
    }

    /// <summary>The Dustveil's dark street: hold the thralls off while the lamps are lit, then the district is won back
    /// (the 12/13 no-fail rule: a dark district can always be retaken).</summary>
    async Task AfterDark(int g)
    {
        var at = _kid.GlobalPosition;
        await Fight(g, "The Dustveil: keep them off the lamp-tender", () => new[]
        {
            Spawn("thrall", at + new Vector3(5f, 0f, 7f)), Spawn("thrall", at + new Vector3(-5f, 0f, 7f)), Spawn("thrall", at + new Vector3(0f, 0f, 11f)),
        });
        if (!Alive(g)) return;
        Remiris.Systems.DistrictPrice.Retake();
    }

    /// <summary>The echo on the steps: going back gathers the soul with the knowledge ledger and starts the next life.</summary>
    internal async Task AfterEcho(int g)
    {
        if (!StoryFlags.Has(FlagGoBack)) { KeepSoul(EndingRun.Cycle); return; }   // stayed: the title's NEW LIFE can still begin again
        var carry = Rebirth.Gather(EndingRun.Cycle, last: PriorSoul());
        NextLife = carry;
        if (!AfterRestarts) return;
        if (WritesSoul) Rebirth.Write(carry);
        await Card(g, "after.go_back");
        if (!Alive(g)) return;
        PendingRebirth = carry;
        PendingChapter = UI.TitleScreen.NewGameChapter;
        SceneSwitcher.Instance?.Load(SceneSwitcher.PlazaPath);
    }

    /// <summary>A New Game+ start: the wake line plays once on the Festival night.</summary>
    async Task NgWake(int g)
    {
        if (WorldState.GetInt("ngplus.run") < 1 || StoryFlags.Has("scene.ng_wake")) return;
        await Scene(g, "ng_wake", "");
        // dialogue round 9 (12/13): the rebirth lines that answer this wake (what this run feels like, what the last
        // ending carried, how the world remembers it); each plays once, and only if its file exists
        foreach (var id in RebirthWake()) { if (!Alive(g)) return; await Scene(g, id, ""); }
    }

    /// <summary>The rebirth talks after ng_wake, in order: the run's own wake line (rb_seventh_wake on run 7 once every
    /// ending is seen), what the last ending carries (rb_unlock_*, or rb_unlock_all_seven), and its echo in the Ring.</summary>
    public static List<string> RebirthWake()
    {
        int run = WorldState.GetInt("ngplus.run");
        var list = new List<string>();
        if (run < 1) return list;
        bool allSeven = Remiris.Systems.EndingTracker.SeenCount >= 7;
        list.Add(run >= 7 && allSeven ? "rb_seventh_wake" : $"rb_run_{System.Math.Min(run, 7)}");
        string last = WorldState.Get("ngplus.last");
        if (allSeven && !StoryFlags.Has("scene.rb_unlock_all_seven")) list.Add("rb_unlock_all_seven");
        else if (last.Length > 0) list.Add(last == "the_unmaking" ? "rb_unlock_unmaking" : "rb_unlock_" + last);
        if (last.Length > 0) list.Add("rb_echo_" + last);
        return list;
    }
}
