using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Godot;
using Remiris.Audio;
using Remiris.Playtest;
using Remiris.Story;

namespace Remiris.Tests;

/// <summary>Readers for the first-two-hours text: boss cards, playtest pacing, and the music director left off. Tag: ftread.</summary>
public partial class CoreLoopTest
{
    async Task FirstTwoHoursReadTests()
    {
        const string tag = "ftread";
        var errs = BossCards.Load();
        var cinder = BossCards.Get("keeper_cinder_warden");
        bool card = errs.Count == 0 && cinder != null
            && cinder.Title == "THE CINDER WARDEN"
            && cinder.Subtitle == "Keeper of the Lamp Cellars"
            && cinder.Line == "Every fire you light, it drinks."
            && cinder.Defeat == "The braziers burn on. They never needed it.";   // the working line's defeat line (merge 12/09)
        Check(card, "ftread the bosses.json reader loads the Cinder Warden intro and defeat unchanged",
            cinder == null ? string.Join("; ", errs) : $"{cinder.Title} / {cinder.Line} / {cinder.Defeat}", tag);

        var perr = PacingTargets.Load();
        var ids = PacingTargets.Beats.Select(b => b.Id).ToList();
        var want = new[] { "sc_p_01", "sc_p_02", "sc_p_03", "sc_p_04", "sc_p_05", "sc_p_06", "sc_p_07", "sc_1_01", "sc_1_03", "sc_1_04", "sc_1_06", "sc_1_05", "sc_1_07" };
        var marked = PacingTargets.Mark(new (string, float)[] { ("sc_p_01", 1f), ("sc_p_02", 6f), ("sc_p_07", 20f), ("sc_1_07", 80f) });
        bool times = marked.Count == 4
            && marked[0].Pass && marked[1].Pass && !marked[2].Pass && marked[3].Pass
            && marked[2].Start == 24f && marked[2].End == 30f;
        Check(perr.Count == 0 && ids.SequenceEqual(want) && times,
            "ftread the pacing reader parses every target and times a fake beat sequence",
            $"n={ids.Count} err={string.Join(";", perr)} marks={string.Join(",", marked.Select(m => m.Id + (m.Pass ? "=pass" : "=fail")))}", tag);

        // MusicDirector was removed in the v10 clean-up (the layered score replaced it), so there is nothing left to keep off.

        bool same = Sha("res://data/text/bosses.json") == "1883cb3e6f0197411bf2dbae8ec2eb77f4ef0793982a02bdd9d8280648c47091"
            && Sha("res://data/platform/steam.json") == "c1395d67f420f68eec162b403d4fe07ae4f3ea2abe46a2b1ba9129e3c9b2ee72"   // 12/16: Chapter 2 is 'Sworn' (was 5e49541a; 12/13 #Act_ tokens became #Chapter_, was b96c6266)
            && Sha("res://data/economy/merchants.json") == "46b388ed8fa773078a12e1d076f7b430fe402ff265e4325836dae2171da4bc26";   // 12/11 combat lane: the Inkward curio stalls sell the three tech weapons (tools/gen_loot.py)
            // (was d5c8d72c)
        Check(same, "ftread bosses.json, steam.json and merchants.json are byte-unchanged",
            $"bosses={Sha("res://data/text/bosses.json")[..8]} steam={Sha("res://data/platform/steam.json")[..8]} merchants={Sha("res://data/economy/merchants.json")[..8]}", tag);

        await Frames(1);
    }

    static string Sha(string resPath)
    {
        string path = ProjectSettings.GlobalizePath(resPath);
        return Convert.ToHexString(SHA256.HashData(System.IO.File.ReadAllBytes(path))).ToLowerInvariant();
    }
}
