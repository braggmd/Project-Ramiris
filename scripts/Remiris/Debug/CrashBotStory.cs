using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Story;
using Remiris.Systems;
using Remiris.World;

namespace Remiris.Debugging;

/// <summary>
/// 12/13 (saves lane): the crash bot plays New Game through Chapters 1 and 2 with the player's own save habits mixed in.
/// Each new quest on the route gets one of: a manual save, a three-hour wait, a quick save, or a reload of the last
/// manual save (once per save, so the run still moves on). Once the dream at the end of Chapter 1 opens Remember, it saves,
/// checks the Load screen would ask, loads with Remember, then loads the same save clean. Every reload must resume on the
/// quest the save was made in. A quest the bot can't move on from is reported as a soft-lock.
///   --crash-bot-mix                 mix saves, waits and reloads in
///   --crash-bot-until=FLAG          stop once this story flag is set (e.g. quest.main_ch2_first_job.done)
/// </summary>
public sealed partial class CrashBot
{
    public bool Mix;
    public string UntilFlag = "";
    public readonly List<string> Quests = new();
    public readonly List<string> SoftLocks = new();
    public int Saves, QuickSaves, Waits, Reloads, ReloadsResumed, RememberLoads, CleanLoads;
    public bool RememberOffered, ReachedAfter;
    public string Ending = "", Cycle = "";

    string _quest = "", _savedQuest = "", _reloadWant = "", _reloadKind = "";
    int _questNo;
    float _questT, _advQuestT, _mixT, _reloadT;
    bool _actionDone, _skipVisits, _rememberSaved;
    readonly HashSet<string> _reloadedFrom = new();
    readonly HashSet<string> _softLocked = new();

    static void ReadMixArgs(CrashBot bot)
    {
        Campaign.ReadBotWants();
        foreach (var a in OS.GetCmdlineUserArgs())
        {
            if (a == "--crash-bot-mix") bot.Mix = true;
            if (a.StartsWith("--crash-bot-until=")) bot.UntilFlag = a["--crash-bot-until=".Length..];
        }
        if (bot.Mix) bot.ChapterLimit = System.Math.Max(bot.ChapterLimit, 200);   // reloads come back to places already seen
    }

    /// <summary>One frame of the story side. True when it used the frame (a reload under way, a save or wait just made).</summary>
    bool StoryTick(SceneTree tree, Campaign c, PlayerController p, float dt)
    {
        bool rememberOwed = Mix && StoryFlags.Has(StoryChapters.FlagRemember) && (!_rememberSaved || _pendingClean);
        if (c.Ending.Length > 0) { Ending = c.Ending; Cycle = EndingRun.Cycle; }
        if (c.Chapter == "after" || QuestCampaign.Current.StartsWith("q_after_")) ReachedAfter = true;
        if (UntilFlag.Length > 0 && StoryFlags.Has(UntilFlag) && !rememberOwed && _reloadWant.Length == 0 && !c.Fighting && !StoryFlags.All.Any(f => f.StartsWith(Campaign.DueKey))) { Finish(tree, "reached " + UntilFlag); return true; }

        // a reload in flight: wait for the new campaign to pick its quest, then check it is the saved one
        if (_reloadWant.Length > 0)
        {
            Doing = $"{_reloadKind} reload, waiting for {_reloadWant}";
            string cur = QuestCampaign.Current;
            if ((_reloadT += dt) > 3f && cur.Length > 0)
            {
                if (cur == _reloadWant) { ReloadsResumed++; Note($"  {_reloadKind} reload resumed on {cur}"); }
                else Error($"{_reloadKind} reload resumed on {cur}, the save was made in {_reloadWant}");
                _quest = cur; _questT = 0f; _advQuestT = 0f; _actionDone = true; _reloadWant = "";
                _skipVisits = true;
                AfterResume(tree);
            }
            else if (_reloadT > Constants.CrashBotReloadSeconds) { Error($"{_reloadKind} reload never resumed (wanted {_reloadWant}, quest '{cur}')"); _reloadWant = ""; }
            return true;
        }
        if (!Mix && UntilFlag.Length == 0) return false;

        // a new quest
        string q = QuestCampaign.Current;
        if (q != _quest)
        {
            _quest = q; _questT = 0f; _advQuestT = 0f; _actionDone = false;
            if (q.Length > 0) { Quests.Add(q); _questNo++; Note($"quest {q}"); }
        }
        _questT += dt;
        if (_advancing && !c.Fighting) _advQuestT += dt;
        if (q.Length > 0 && _advQuestT > Constants.CrashBotSoftLockSeconds && _softLocked.Add(q))
        {
            string msg = $"soft-lock: {q} did not move on in {_advQuestT:0} s of story steps (objective '{c.Objective}', fighting={c.Fighting}, talking={c.Talking})";
            SoftLocks.Add(msg); Error(msg);
        }
        bool hold = UntilFlag.Length > 0 && StoryFlags.Has(UntilFlag) && rememberOwed;   // the story stops here until Remember is tried
        _holdStory = hold && !c.Fighting;   // a fight still gets skipped (the crash bot doesn't fight), or the hold never ends
        if (_holdStory && (_heldT += dt) > Constants.CrashBotSoftLockSeconds * 2f && _softLocked.Add("hold"))
        {
            string msg = $"soft-lock: no quiet moment for the Remember save in {_heldT:0} s (quest {q}, objective '{c.Objective}', talking={c.Talking}, card={c.Ui?.CardOpen}, lock={p.CutsceneLock})";
            SoftLocks.Add(msg); Error(msg); _rememberSaved = true; _pendingClean = false;
        }
        if (!Mix || q.Length == 0 || _questT < 0.5f) return false;
        if (c.Fighting || c.Talking || c.Ui != null && c.Ui.CardOpen || p.Health.IsDead || p.IsStone || p.Downed || p.CutsceneLock) return false;
        if (StoryFlags.Has(StoryChapters.FlagRemember) && !_rememberSaved) return RememberStart(tree);
        // one habit per new quest, taken in turn at the first quiet moment (talk-only quests pass in a talk)
        if (_actionDone && _owed == 0) return false;
        if (!_actionDone) { _actionDone = true; _owed++; }
        if ((_mixT += dt) < 0.5f) return false;
        _mixT = 0f; _owed--;
        switch (_habit++ % 4)
        {
            case 0:
            {
                Doing = "saving in slot1 at " + q;
                string why = SaveSystem.SaveHere("slot1");
                var s = SaveSystem.Read("slot1");
                if (why != "" || s == null) Error($"manual save at {q} failed: '{why}' ({s?.Checkpoint})");
                else { Saves++; _savedQuest = s.Checkpoint.StartsWith("quest:") ? s.Checkpoint[6..] : q; Note($"  saved slot1 at {q} ({s.Checkpoint})"); }
                return true;
            }
            case 1:
            {
                Doing = "waiting three hours at " + q;
                PassTime.Who = p;
                int m0 = CityClock.Minutes;
                string why = PassTime.Hours(3);
                if (why == "" && CityClock.Minutes == m0 + 180) { Waits++; Note($"  waited 3 h at {q} ({CityClock.Label})"); }
                else if (why == "") Error($"waiting at {q} moved the clock {CityClock.Minutes - m0} min, not 180");
                else Note($"  no wait at {q}: {why}");
                return true;
            }
            case 2:
            {
                Doing = "quick save at " + q;
                string why = SaveSystem.QuickSave();
                if (why == "") { QuickSaves++; Note($"  quick save at {q}"); } else Error($"quick save at {q} failed: '{why}'");
                return true;
            }
            default:
                if (_savedQuest.Length == 0 || !_reloadedFrom.Add(_savedQuest)) return false;
                return Reload(tree, "slot1", false, "plain", _savedQuest);
        }
    }

    int _owed, _habit;
    bool _holdStory;
    float _heldT;

    /// <summary>Remember is open (the dream ended Chapter 1): save, check the Load screen would ask, load with Remember.
    /// The clean load of the same save follows once the Remember load has resumed.</summary>
    bool RememberStart(SceneTree tree)
    {
        Doing = "saving after the dream";
        string why = SaveSystem.SaveHere("slot2");
        var s = SaveSystem.Read("slot2");
        if (why != "" || s == null) { Error($"save after the dream failed: '{why}'"); _rememberSaved = true; return true; }
        _rememberSaved = true;
        RememberOffered = Knowledge.RememberOpenFor(s);
        if (!RememberOffered) { Error($"a save after the dream ({s.Checkpoint}) does not offer Remember"); return true; }
        Note($"  Remember offered for the save at {_quest}");
        _pendingClean = true;
        return Reload(tree, "slot2", true, "Remember", _quest);
    }

    bool _pendingClean;

    /// <summary>Called when a reload has resumed: the clean load of the Remember save comes next.</summary>
    bool AfterResume(SceneTree tree)
    {
        if (!_pendingClean || _reloadWant.Length > 0) return false;
        _pendingClean = false;
        return Reload(tree, "slot2", false, "Clean", SaveSystem.Read("slot2")?.Checkpoint is { } cp && cp.StartsWith("quest:") ? cp[6..] : _quest);
    }

    bool Reload(SceneTree tree, string slot, bool remember, string kind, string want)
    {
        ReleaseAll();
        int r0 = Rewind.Remembers, c0 = Rewind.CleanLoads;
        Doing = $"{kind} load of {slot}";
        if (!SaveSystem.Load(slot, tree, remember)) { Error($"{kind} load of {slot} refused"); return true; }
        Reloads++;
        if (remember) RememberLoads++; else if (kind == "Clean") CleanLoads++;
        _reloadWant = want; _reloadKind = kind; _reloadT = 0f;
        Note($"  {kind} load of {slot} (saved in {want}; rewinds {r0}/{c0})");
        return true;
    }

    /// <summary>After a reload the bot doesn't walk every person again: the place was handled before.</summary>
    bool TakeSkipVisits() { bool s = _skipVisits; _skipVisits = false; return s; }

    static readonly string[] KeyFlags = { "quest.main_ch1_papers.done", "quest.main_ch1_saw.done", "quest.main_sc_1_08.done", "quest.main_ch1_writ.done",
        StoryChapters.FlagRemember, "quest.main_ch2_safehouse.done", "quest.main_ch2_first_job.done" };

    object MixReport() => new
    {
        mix = Mix, until = UntilFlag, ending = Ending, cycle = Cycle, reached_after = ReachedAfter, ngplus = WorldState.GetInt("ngplus.run"), reached = UntilFlag.Length > 0 && StoryFlags.Has(UntilFlag), quests = Quests, saves = Saves, quick_saves = QuickSaves,
        waits = Waits, reloads = Reloads, reloads_resumed = ReloadsResumed, remember_offered = RememberOffered, remember_loads = RememberLoads,
        clean_loads = CleanLoads, soft_locks = SoftLocks, talks = QuestCampaign.Played.ToList(),
        flags = KeyFlags.ToDictionary(f => f, StoryFlags.Has),
    };
}
