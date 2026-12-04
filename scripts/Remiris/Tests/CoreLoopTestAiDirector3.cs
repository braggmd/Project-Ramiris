using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Levels;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>v9 AI round 3 (12/04): the AI reads the elements (the magic thread's ElementSense). Cultists step off fire and
/// out of set-ups, thralls do not; director alerts reach the stimulus bus; a fire by the player lifts tension; people
/// and animals get away from fire and never run into it. Tag: aidir.</summary>
public partial class CoreLoopTest
{
    static float Flat2(Vector3 v) => (v with { Y = 0f }).Length();

    async Task AiDirectorRound3Tests()
    {
        ReleaseAll();
        Squads.Reset(); EncounterDirector.Reset(); WorldStimuli.Reset();
        bool keepAuto = ElementWorld.AutoStep, keepClimate = ElementWorld.ClimateOn;
        ElementWorld.AutoStep = false; ElementWorld.ClimateOn = false;
        ElementWorld.Reset();
        var home = new Vector3(-60f, 0.05f, 60f);
        await Place(home, 0f, 8);
        P.Health.Heal(999f); P.DebugIFrames(120f);
        var made = new List<EnemyAI>();
        EnemyAI Foe(string def, Vector3 off) { var e = EnemyAI.Spawn(_main, def, home + off, 0f); made.Add(e); return e; }
        var g = ElementWorld.Grid;
        try
        {
            // ---- foes and the ground: a hunting cultist leaves the ice it stands on near its prey; one on fire steps off; thralls walk through
            g.Paint(home, new Vector2(80f, 40f), Surface.Grass, true);
            g.Paint(home + new Vector3(8f, 0f, 0f), new Vector2(8f, 8f), Surface.Ice, true);
            var onIce = Foe("cultist", new Vector3(10f, 0f, -1f));
            var thrallIce = Foe("thrall_pack", new Vector3(10f, 0f, 2f));
            var burner = Foe("cultist", new Vector3(22f, 0f, -8f));
            var thrallFire = Foe("thrall", new Vector3(22f, 0f, 8f));
            await Frames(3);
            onIce.HearCallout(P.GlobalPosition); thrallIce.HearCallout(P.GlobalPosition);
            ElementWorld.ApplyStimulusAt(burner.GlobalPosition, Stimulus.Heat, 1.5f, 1f);
            ElementWorld.ApplyStimulusAt(thrallFire.GlobalPosition, Stimulus.Heat, 1.5f, 1f);
            bool lit = (ElementSense.HazardsAt(burner.GlobalPosition) & ElementSense.Hazards.Fire) != 0;
            for (int i = 0; i < 120 && (onIce.SetupSteps == 0 || burner.HazardSteps == 0); i++) await Frame();
            bool cultSteps = onIce.SetupSteps > 0 && burner.HazardSteps > 0 && burner.LastHazardStep.StartsWith("off");
            bool thrallsDont = thrallIce.SetupSteps + thrallIce.HazardSteps + thrallFire.HazardSteps == 0;
            bool offIce = false, offFire = false;
            for (int i = 0; i < 150 && !(offIce && offFire); i++)
            {   // it steps out; a cultist whose prey is across the ice may cross again later, which is fine
                await Frame();
                offIce |= (ElementSense.HazardsAt(onIce.GlobalPosition) & ElementSense.Hazards.Ice) == 0;
                offFire |= (ElementSense.HazardsAt(burner.GlobalPosition) & ElementSense.Hazards.Fire) == 0;
            }
            Check(lit && cultSteps && thrallsDont && offIce && offFire,
                "aidir r3 a cultist steps off fire and, hunting, out of a set-up (ice) the player could use on it; mindless thralls walk through both",
                $"lit={lit} setup={onIce.SetupSteps} hazard={burner.HazardSteps} ('{burner.LastHazardStep}') thralls={thrallIce.SetupSteps}/{thrallIce.HazardSteps}/{thrallFire.HazardSteps} offIce={offIce} offFire={offFire} state={onIce.State} at={onIce.GlobalPosition - home}", "aidir");

            // ---- alerts on the bus, and fire as tension
            int a0 = WorldStimuli.Alerts;
            var far = home + new Vector3(0f, 0f, 400f);
            ElementSense.Raise(ElementSense.AlertKind.Blaze, far, 30f);
            ElementSense.Raise(ElementSense.AlertKind.Stampede, far + new Vector3(50f, 0f, 0f), 4f);
            ElementSense.Raise(ElementSense.AlertKind.PoolLive, far + new Vector3(100f, 0f, 0f), 12f);
            bool blazeStim = WorldStimuli.Recent.Any(s => s.Kind == StimKind.Fire && s.At.DistanceTo(far) < 1f && s.Radius >= 20f);
            bool stampede = WorldStimuli.Recent.Any(s => s.Kind == StimKind.Stampede);
            bool live = WorldStimuli.Recent.Any(s => s.Kind == StimKind.LiveGround);
            bool tens0 = EncounterDirector.FireNear;
            ElementWorld.ApplyStimulusAt(home + new Vector3(0f, 0.05f, -8f), Stimulus.Heat, 1.5f, 1.5f, P);
            await Frames(45);
            bool fireNear = EncounterDirector.FireNear && EncounterDirector.Readout.Contains("FIRE");
            Check(WorldStimuli.Alerts >= a0 + 3 && blazeStim && stampede && live && !tens0 && fireNear,
                "aidir r3 the magic thread's alerts reach the stimulus bus (a blaze carries further, stampedes and live pools too) and a fire by the player lifts the director's tension",
                $"alerts={WorldStimuli.Alerts - a0} blaze={blazeStim} stampede={stampede} live={live} before={tens0} fireNear={fireNear} '{EncounterDirector.Readout}'", "aidir");
            // ---- difficulty: the director pushes less on Easier, and Easier lets fewer foes swing at once (difficulty.json)
            var mode0 = StealthTuning.Mode;
            StealthTuning.Mode = Difficulty.Harsh;
            float pH = EncounterDirector.Pressure; int capH = TokenGrid.AdultCap(); float budH = AttackTickets.Budget(P);
            StealthTuning.Mode = Difficulty.Easier;
            float pE = EncounterDirector.Pressure; int capE = TokenGrid.AdultCap(); float budE = AttackTickets.Budget(P);
            EncounterDirector.Force(EncounterDirector.Phase.Peak, 5f);
            float peakE = EncounterDirector.TicketDelta;
            EncounterDirector.Reset();
            StealthTuning.Mode = mode0;
            Check(Mathf.IsEqualApprox(pH, 1f) && Mathf.IsEqualApprox(pE, 0.75f) && capE <= capH && budE < budH && Mathf.IsEqualApprox(peakE, Constants.AiDirectorPeakBonus * 0.75f),
                "aidir r3 difficulty: the director's push follows directorPressure (Easier 0.75: a smaller Peak), and Easier never lets more foes attack at once than Harsh (no longer inverted) and its weighted budget is smaller",
                $"pressure={pH}/{pE} tokens={capH}/{capE} budget={budH}/{budE} peakEasier={peakE}", "aidir");
        }
        finally
        {
            foreach (var e in made) if (IsInstanceValid(e)) e.QueueFree();
            await Frames(3);
            ElementWorld.Reset();
            Squads.Reset(); EncounterDirector.Reset();
        }

        // ---- the town and the wild: off a fire close by, and never run into one
        CityClock.Reset(); CityClock.Advance(5 * 60);
        var lv = Blockout.Build(this, "world", new Vector3(-62000f, 0f, -62000f), null, spawnFoes: false);
        await Frames(3);
        var k = (RegionKit)lv.Kit;
        k.FreezeFoes = true;
        Vector3 L(float x, float z) => lv.ToGlobal(new Vector3(x, 0, z));
        k.LifeStep(L(0, 0), 0.25f);
        var people = k.Npcs.Where(n => n.Body != null && !(n.Job ?? "").Contains("guard")).ToList();
        bool townOk = false; string why = "need two people";
        if (people.Count >= 2)
        {
            var a = people[0];
            var fire = a.Pos + new Vector3(2.5f, 0f, 0f);
            g.Paint(fire, new Vector2(4f, 4f), Surface.Grass, true);
            ElementWorld.ApplyStimulusAt(fire + Vector3.Up * 0.05f, Stimulus.Heat, 1.5f, 1f);
            float d0 = (a.Pos - fire).Length();
            WorldStimuli.Reset();   // the flame's own stimulus aside: this is the hazard look on its own
            int hf0 = k.HazardFrights;
            for (int i = 0; i < 6; i++) k.LifeStep(L(0, 0), 0.25f);
            bool offFire = k.HazardFrights > hf0 && (k.Panicking(a) || k.Shaken(a)) && Flat2(a.Pos - fire) > d0 + 2f;
            // someone frightened from the west, with a fire to the east: they bend away instead of running into it
            var b = people[1];
            var east = b.Pos + new Vector3(5f, 0f, 0f);
            g.Paint(east, new Vector2(3f, 3f), Surface.Grass, true);
            ElementWorld.ApplyStimulusAt(east + Vector3.Up * 0.05f, Stimulus.Heat, 1.5f, 1f);
            float e0 = ((b.Pos - east) with { Y = 0 }).Length();
            k.DebugFrighten(b, b.Pos + new Vector3(-3f, 0f, 0f));
            float eMin = e0;
            for (int i = 0; i < 8; i++) { k.LifeStep(L(0, 0), 0.25f); eMin = Mathf.Min(eMin, ((b.Pos - east) with { Y = 0 }).Length()); }
            bool bends = eMin >= e0 - 0.5f && ((b.Pos - east) with { Y = 0 }).Length() > e0;
            townOk = offFire && bends;
            why = $"offFire={offFire} (frights={k.HazardFrights - hf0} {d0:0.0}->{(a.Pos - fire).Length():0.0} word={a.Word}) bends={bends} ({e0:0.0} min {eMin:0.0} end {Flat2(b.Pos - east):0.0})";
        }
        var lc = lv.Chemistry;
        var spot = L(1400f, -1400f);
        var body = new MeshInstance3D { Name = "AiDir3Wild", Mesh = new BoxMesh() };
        k.AddChild(body);
        body.GlobalPosition = spot + Vector3.Up * 0.45f;
        LevelChemistry.GiveHost(body);
        var deer = new RegionKit.Wild { Creature = "bison", Body = body, Home = body.GlobalPosition };
        k.Wilds.Add(deer);
        g.Paint(spot + new Vector3(2f, 0f, 0f), new Vector2(3f, 3f), Surface.Grass, true);
        ElementWorld.ApplyStimulusAt(spot + new Vector3(2f, 0.05f, 0f), Stimulus.Heat, 1.5f, 1f);
        int hb0 = lc.HazardBolts;
        for (int i = 0; i < 40 && lc.HazardBolts == hb0; i++) await Frame();
        bool animal = lc.HazardBolts > hb0;
        lv.QueueFree(); await Frames(2);
        ElementWorld.Reset();
        ElementWorld.AutoStep = keepAuto; ElementWorld.ClimateOn = keepClimate;
        CityClock.Reset(); EncounterDirector.Reset(); Squads.Reset();
        P.DebugIFrames(0f);
        Check(townOk && animal,
            "aidir r3 people near a fire or live water get away from it, someone already running bends away from a fire instead of into it, and an animal bolts off a fire",
            $"{why} animal={animal}", "aidir");
    }
}
