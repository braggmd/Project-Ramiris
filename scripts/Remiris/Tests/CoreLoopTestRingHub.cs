using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Systems;

namespace Remiris.Tests;

/// <summary>Design audit 12/16, job 8: the Chapter 1 hub on the Lumen Ring. Tag: ringhub.</summary>
public partial class CoreLoopTest
{
    async Task RingHubTests()
    {
        ReleaseAll();
        StoryFlags.Clear();
        var hub = RingHub.Open(_main, P);
        var at = new Vector3(300f, 0f, 300f);
        hub.GlobalPosition = at;
        hub.SpawnFoe = (d, p) => { var e = EnemyAI.Spawn(_main, d, p, 0f, tag: "hub"); e.Freeze_(true); return e; };
        await Frames(3);

        // the plaza's finds: glint trails, three Ring relics with their data, the roof run off the east terrace
        var relicData = Collectibles.RelicsIn("lumen_ring").ToList();
        var glints = hub.FindChildren("Glint_*", "", true, false).Count;
        var run = hub.Run;
        bool runFits = run != null && Mathf.Abs(run.StartAt.Y - at.Y - 6.05f) < 0.2f && run.StartAt.X - at.X > 54f && run.StartAt.X - at.X < 60f;
        bool finds = hub.GlintsPlaced >= 50 && glints >= hub.GlintsPlaced && relicData.Count == 3 && hub.Relics.Count == 3
            && RingHub.RelicIds.All(id => Collectibles.GetRelic(id)?.Region == "lumen_ring") && runFits
            && Collectibles.Validate().Count == 0;
        Check(finds, "ringhub the Ring holds glint trails (floor arcs, the new east stair, the terrace tops), three Ring relics, and the roof run leaving the east terrace at its 6 m top",
            $"placed={hub.GlintsPlaced} nodes={glints} relics={relicData.Count}/{hub.Relics.Count} run={run != null} start={(run != null ? run.StartAt - at : Vector3.Zero)} errs={string.Join(";", Collectibles.Validate().Take(2))}", "ringhub");

        var field = GlintField.One; int chips = hub.FindChildren("*", "MeshInstance3D", true, false).Count(m => m.GetParent() is Glint);
        Check(field != null && field.Count >= hub.GlintsPlaced && chips == 0, "ringhub every glint is drawn by one shared field, not a mesh each", $"field={field?.Count} own meshes={chips}", "ringhub");

        // the shrine: a rest heals, raises the rest, and only answers close by
        int rested = 0; string prompt = "";
        hub.Rested = () => rested++;
        hub.Prompt = s => prompt = s;
        P.GlobalPosition = at + hub.ShrineAt + new Vector3(8f, 0.3f, 0f);
        hub.DebugUse = true; hub.Tick(0.016f);
        bool farNo = hub.Rests == 0;
        P.GlobalPosition = at + hub.ShrineAt + new Vector3(1.2f, 0.3f, 0f);
        P.Health.SetCurrent(P.Health.MaxHealth * 0.3f);
        hub.DebugUse = true; hub.Tick(0.016f);
        bool shrine = farNo && hub.Rests == 1 && rested == 1 && Mathf.IsEqualApprox(P.Health.Current, P.Health.MaxHealth) && prompt.Contains("Rest at the shrine");
        Check(shrine, "ringhub the shrine by the dais rests the player (health back, the campaign's rest flag and save), only from close by",
            $"farNo={farNo} rests={hub.Rests} cb={rested} hp={P.Health.Current}/{P.Health.MaxHealth} prompt='{prompt}'", "ringhub");

        // the packs: out from the evening, beaten they stay gone that night, back the next evening, gone at dawn
        bool night = true; int evening = 1;
        hub.PackTime = () => night; hub.Evening = () => evening;
        P.GlobalPosition = at + new Vector3(0f, 0.3f, 45f);   // far from both pack spots
        hub.Tick(0.016f);
        bool out1 = hub.Packs.Count == 2 && hub.Packs.All(p => p.Live.Count == 3);
        foreach (var e in hub.Packs[0].Live) e.Health.Damage(1e6f);
        hub.Tick(0.016f); hub.Tick(0.016f);
        bool beaten = hub.Packs[0].Beaten == 1 && hub.Packs[0].Live.Count == 0 && hub.Packs[1].Live.Count == 3;
        evening = 2; hub.Tick(0.016f);
        bool back = hub.Packs[0].Live.Count == 3;
        night = false; hub.Tick(0.016f); await Frames(2); hub.Tick(0.016f);
        bool dawn = hub.Packs.All(p => p.Live.Count(IsInstanceValid) == 0);
        Check(out1 && beaten && back && dawn, "ringhub two Cult packs step out on the Ring in the evening; a beaten pack stays gone that night and comes back the next; at dawn the rest slink off",
            $"out={out1} beaten={beaten} back={back} dawn={dawn} live={string.Join(",", hub.Packs.Select(p => p.Live.Count))}", "ringhub");

        // a story fight or talk sends the packs off, and they wait a while after it (12/16 route run: hub thralls joined the raided road)
        night = true; evening = 3; hub.Tick(0.016f);
        bool outAgain = hub.Packs.All(p => p.Live.Count == 3);
        bool busy = true; hub.Busy = () => busy;
        hub.Tick(0.016f); await Frames(2);
        bool gone = hub.Packs.All(p => p.Live.Count(IsInstanceValid) == 0);
        busy = false; hub.Tick(1f);
        bool waits = hub.Packs.All(p => p.Live.Count == 0);
        hub.Tick(Remiris.Shared.Constants.RingHubPackCalmSeconds);
        hub.Tick(0.016f);
        bool after = hub.Packs.All(p => p.Live.Count == 3);
        foreach (var pk in hub.Packs) foreach (var e in pk.Live) if (IsInstanceValid(e)) e.QueueFree();
        Check(outAgain && gone && waits && after, "ringhub the packs leave while the story fights or talks, and wait before they step out again",
            $"out={outAgain} gone={gone} waits={waits} after={after}", "ringhub");

        // the law, mild: the wanted level stops at 2 while the hub's cap holds
        LawDriver.Load();
        LawDriver.CapLevel = Remiris.Shared.Constants.RingHubLawCap;
        for (int i = 0; i < 6; i++) LawDriver.Report("kill_guard", "test_ring_" + i, 1, guardSaw: true);
        int capped = LawDriver.Wanted;
        hub.QueueFree();
        await Frames(2);
        bool lifted = LawDriver.CapLevel == LawDriver.NoCap;
        LawDriver.Clean();
        Check(capped == 2 && lifted, "ringhub the hub's law is mild: reports raise the wanted level no higher than 2, and the cap goes with the hub",
            $"wanted={capped} lifted={lifted}", "ringhub");
        StoryFlags.Clear();
    }
}
