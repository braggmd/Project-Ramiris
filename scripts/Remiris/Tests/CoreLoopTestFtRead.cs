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
            && cinder.Defeat == "The braziers go dark. So does it.";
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

        Check(!MusicDirector.Enabled, "ftread MusicDirector stays off outside a slice turn-on",
            "Enabled=" + MusicDirector.Enabled, tag);

        bool same = Sha("res://data/text/bosses.json") == "5e68bca30427cc1e01e6f5fc99cc77919335368adf50b273e2902c8a46b4073f"
            && Sha("res://data/platform/steam.json") == "b96c62660f10466ad091d4b4076c78bf96ad4e443022580d1813df9a273de7b9"
            && Sha("res://data/economy/merchants.json") == "d5c8d72cd25c3a58d0930f89384b814328ad9d141452f412ed67cc91a60cd48e";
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
