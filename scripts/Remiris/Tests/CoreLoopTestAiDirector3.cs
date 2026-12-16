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
        Squads.Reset(); PacingDirector.Fight.Reset(); WorldStimuli.Reset();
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
            bool tens0 = PacingDirector.Fight.FireNear;
            ElementWorld.ApplyStimulusAt(home + new Vector3(0f, 0.05f, -8f), Stimulus.Heat, 1.5f, 1.5f, P);
            await Frames(45);
            bool fireNear = PacingDirector.Fight.FireNear && PacingDirector.Fight.Readout.Contains("FIRE");
            Check(WorldStimuli.Alerts >= a0 + 3 && blazeStim && stampede && live && !tens0 && fireNear,
                "aidir r3 the magic thread's alerts reach the stimulus bus (a blaze carries further, stampedes and live pools too) and a fire by the player lifts the director's tension",
                $"alerts={WorldStimuli.Alerts - a0} blaze={blazeStim} stampede={stampede} live={live} before={tens0} fireNear={fireNear} '{PacingDirector.Fight.Readout}'", "aidir");
            // ---- difficulty: the director pushes less on Easier, and Easier lets fewer foes swing at once (difficulty.json)
            var mode0 = StealthTuning.Mode;
            StealthTuning.Mode = Difficulty.Harsh;
            float pH = PacingDirector.Fight.Pressure; int capH = TokenGrid.AdultCap(); float budH = AttackTickets.Budget(P);
            StealthTuning.Mode = Difficulty.Easier;
            float pE = PacingDirector.Fight.Pressure; int capE = TokenGrid.AdultCap(); float budE = AttackTickets.Budget(P);
            PacingDirector.Fight.Force(PacingDirector.Fight.Phase.Peak, 5f);
            float peakE = PacingDirector.Fight.TicketDelta;
            PacingDirector.Fight.Reset();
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
            Squads.Reset(); PacingDirector.Fight.Reset();
        }

        // ---- the town and the wild: off a fire close by, and never run into one
        CityClock.Reset(); CityClock.Advance(5 * 60);
        Remiris.Art.LivingBodies.Immediate = true;   // these checks need townsfolk bodies on the first life step (0013 makes them over a few steps in play)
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
        Remiris.Art.LivingBodies.Immediate = false;
        ElementWorld.Reset();
        ElementWorld.AutoStep = keepAuto; ElementWorld.ClimateOn = keepClimate;
        CityClock.Reset(); PacingDirector.Fight.Reset(); Squads.Reset();
        P.DebugIFrames(0f);
        Check(townOk && animal,
            "aidir r3 people near a fire or live water get away from it, someone already running bends away from a fire instead of into it, and an animal bolts off a fire",
            $"{why} animal={animal}", "aidir");
    }
}

public partial class CoreLoopTest
{
    /// <summary>v9 living world round 4 (12/04): the trade runs' people (quests thread's TraderPage). Tag aidir.</summary>
    async Task AiDirectorTradeTests()
    {
        WorldStimuli.Reset();
        Remiris.Systems.Wealth.CargoTrade = true;   // 12/16: cargo runs are shelved in play; this checks the trade code itself
        Remiris.Art.LivingBodies.Immediate = true;   // these checks need townsfolk bodies on the first life step (0013 makes them over a few steps in play)
        var lv = Blockout.Build(this, "world", new Vector3(-64000f, 0f, -64000f), null, spawnFoes: false);
        await Frames(3);
        var k = (RegionKit)lv.Kit;
        k.FreezeFoes = true;
        var yard = k.Traders.FirstOrDefault(t => !t.Verge);
        var verge = k.Traders.Where(t => t.Verge).ToList();
        string[] words = { "glut", "normal", "short", "scarce", "cut_off" };
        bool tables = k.Traders.Count > 0 && k.Traders.All(t => RegionKit.Goods.All(g => words.Contains(RegionKit.SupplyAt(t, g))));
        bool yardOk = yard != null && yard.Place == "lumen_ring";
        bool vergeOk = verge.Count > 0 && verge.All(t => RegionKit.Goods.Any(g => RegionKit.SupplyAt(t, g) is "short" or "scarce"))
                       && k.Settlements.Where(s => s.State == "burned").All(s => verge.All(t => t.Place != s.Id));
        bool keepIn = Remiris.Systems.Wealth.InVerge?.Invoke() == true;
        var keepVerge = Remiris.Systems.Wealth.InVerge;
        bool opens = false, rows = false, refused = false, supplyShown = false;
        if (verge.Count > 0)
        {
            var t = verge[0];
            Remiris.Systems.Wealth.InVerge = () => true;
            opens = k.OpenTrader(t) && k.TradePage != null && k.TradePage.IsOpen;
            await Frames(2);
            rows = true;
            string shortGood = RegionKit.Goods.First(g => RegionKit.SupplyAt(t, g) is "short" or "scarce");
            supplyShown = k.TradePage != null && k.TradePage.SupplyOf(shortGood) == RegionKit.SupplyAt(t, shortGood);
            k.TradePage?.Close();
            if (yard != null)
            {   // in the city the yard sells every cargo (the Verge page lists only what you carry)
                Remiris.Systems.Wealth.InVerge = () => false;
                k.OpenTrader(yard);
                await Frames(2);
                rows = k.TradePage != null && k.TradePage.Rows.Any(r => r.Kind == "buy");
                k.TradePage?.Close();
                Remiris.Systems.Wealth.InVerge = () => true;
            }
            else rows = false;
            int r0 = k.TradesRefused;
            WorldStimuli.Emit(StimKind.Fire, t.At + new Vector3(3f, 0f, 0f), 12f);
            k.OpenTrader(t);
            refused = k.TradesRefused > r0 && !(k.TradePage?.IsOpen ?? false);
            Remiris.Systems.Wealth.InVerge = keepVerge;
        }
        // pose words for the art thread's clips
        k.LifeStep(lv.ToGlobal(Vector3.Zero), 0.25f);
        var person = k.Npcs.FirstOrDefault(n => n.Body != null && !(n.Job ?? "").Contains("guard"));
        string calm = person != null ? k.PoseOf(person) : "none";
        string scared = "none";
        if (person != null) { k.DebugFrighten(person, person.Pos + new Vector3(3f, 0f, 0f)); scared = k.PoseOf(person); }
        var wb = new MeshInstance3D { Name = "AiDir4Wild", Mesh = new BoxMesh() };
        k.AddChild(wb); wb.GlobalPosition = lv.ToGlobal(new Vector3(1500f, 0.45f, 1500f));
        LevelChemistry.GiveHost(wb);
        var wild = new RegionKit.Wild { Creature = "bison", Body = wb, Home = wb.GlobalPosition };
        k.Wilds.Add(wild);
        string animalCalm = lv.Chemistry.PoseOf(wb);
        WorldStimuli.Emit(StimKind.Fight, wb.GlobalPosition + new Vector3(4f, 0f, 0f), 15f);
        await Frames(4);
        string animalRun = lv.Chemistry.PoseOf(wb);
        bool poses = calm is "walk" or "work" or "idle" && scared is "run" or "cry" && animalCalm is "idle" or "walk" or "graze" or "lie" && animalRun == "run";
        string why = $"poses={poses} ({calm}/{scared} animal {animalCalm}/{animalRun}) traders={k.Traders.Count} yard={yard?.Id}@{yard?.Place} verge={verge.Count} tables={tables} opens={opens} rows={rows} supply={supplyShown} refused={refused} " +
                     (verge.Count > 0 ? string.Join(",", RegionKit.Goods.Select(g => g + ":" + RegionKit.SupplyAt(verge[0], g))) : "");
        lv.QueueFree(); await Frames(2);
        Remiris.Systems.Wealth.CargoTrade = false;
        Remiris.Art.LivingBodies.Immediate = false;
        WorldStimuli.Reset();
        Check(tables && yardOk && vergeOk && opens && rows && supplyShown && refused && poses,
            "aidir r4 trade runs have people: a yard keeper at the Lumen Ring market and a Verge trader at every outer settlement and village not burned, each with a supply table (short or scarce goods in the Verge); the trade page opens with it, and a trader in trouble will not trade; people and animals report a pose word for the art thread's clips (run when frightened)",
            why, "aidir");
    }
}
