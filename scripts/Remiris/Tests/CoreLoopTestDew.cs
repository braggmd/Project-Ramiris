using System.Threading.Tasks;
using Godot;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>Drought and dew (OPTION, 12/04): a dry spell gets drier day by day, a wet spell leaves fuel damp, and a still
/// dawn leaves dew on outdoor grass that a quick Pyre must dry first. Tag chem.</summary>
public partial class CoreLoopTest
{
    async Task DroughtDewTests()
    {
        bool keepAuto = ElementWorld.AutoStep;
        ElementWorld.AutoStep = false;
        ElementWorld.ClimateOn = false;
        bool rainWas = Remiris.Field.WeatherHooks.Raining;
        Remiris.Field.WeatherHooks.Raining = false;
        ElementWorld.Raining = false;
        bool spellsWas = Climate.SpellsOn;
        Climate.SpellsOn = true;
        try
        {
            // ---- drought builds over a dry spell; a wet spell damps
            int dry = -1, wet = -1;
            for (int d = 2; d < 400 && (dry < 0 || wet < 0); d++)
            {
                if (dry < 0 && Climate.SpellAt(d) == Spell.Dry && Climate.SpellAt(d - 1) != Spell.Dry && Climate.SpellAt(d + 2) == Spell.Dry) dry = d;
                if (wet < 0 && Climate.SpellAt(d) == Spell.Wet) wet = d;
            }
            var d0 = ElementClimate.DroughtFor(dry); var d1 = ElementClimate.DroughtFor(dry + 1); var d2 = ElementClimate.DroughtFor(dry + 2);
            var w0 = ElementClimate.DroughtFor(wet);
            Check(dry > 0 && wet > 0 && Mathf.IsEqualApprox(d0.catchScale, 1f) && d1.catchScale > 1f && d2.catchScale > d1.catchScale && d2.dry > d1.dry && w0.catchScale < 1f,
                "elements drought each further day of a dry spell makes fuel catch faster and dry quicker; a wet spell leaves it damp",
                $"dry day {dry}: {d0.catchScale:0.00}/{d1.catchScale:0.00}/{d2.catchScale:0.00} wet day {wet}: {w0.catchScale:0.00}", "chem");

            // ---- dew: a quick Pyre on dewy grass only dries it off (a charged one lights it), dry grass lights; fire creeps
            //      slower into dewy grass; dried-off dew doesn't come straight back
            var o = new Vector3(-40000f, 0f, 40000f);
            ElementWorld.Reset();
            var g = ElementWorld.Grid;
            Vector3 P(float x, float z) => o + new Vector3(x, 0.05f, z);
            g.Paint(o, new Vector2(2f, 2f), Surface.Brush, true);
            g.Paint(o + new Vector3(10f, 0f, 0f), new Vector2(2f, 2f), Surface.Brush, true);
            g.Paint(o + new Vector3(20f, 0f, 0f), new Vector2(2f, 2f), Surface.Brush, false);
            g.Dew = 1f;
            ElementWorld.ApplyStimulusAt(P(0f, 0f), Stimulus.Heat, 0.6f, 0.3f);
            ElementWorld.ApplyStimulusAt(P(10f, 0f), Stimulus.Heat, 1.5f, 0.3f);
            ElementWorld.ApplyStimulusAt(P(20f, 0f), Stimulus.Heat, 0.6f, 0.3f);
            var quick = ElementWorld.CellAt(P(0f, 0f));
            bool dried = !quick.Burning && ElementWorld.CellAt(P(10f, 0f)).Burning && ElementWorld.CellAt(P(20f, 0f)).Burning;
            ElementWorld.ApplyStimulusAt(P(0f, 0f), Stimulus.Heat, 0.6f, 0.3f);
            bool second = quick.Burning;
            for (int i = 0; i < 3000 && g.BurningCount > 0; i++) ElementWorld.Step(0.1f);

            float Spread(float dew)
            {
                ElementWorld.Reset();
                g.Dew = dew;
                g.Paint(o, new Vector2(24f, 2f), Surface.Brush, true);
                ElementWorld.ApplyStimulusAt(P(-11.5f, 0f), Stimulus.Heat, 1.5f, 0.3f);
                for (int i = 0; i < 60; i++) ElementWorld.Step(0.1f);
                float reach = -12f;
                foreach (var c in g.Cells) if ((c.Burning || c.Now == Surface.Ash) && c.Center.X - o.X > reach) reach = c.Center.X - o.X;
                for (int i = 0; i < 3000 && g.BurningCount > 0; i++) ElementWorld.Step(0.1f);
                return reach + 12f;
            }
            float dryRun = Spread(0f), dewRun = Spread(1f);
            Check(dried && second && dewRun < dryRun * 0.85f,
                "elements dew a quick Pyre on dewy grass only dries the dew off and the next one lights it; a charged cast or dry grass lights at once; fire creeps slower through dewy grass",
                $"dried={dried} second={second} spread6s dry={dryRun:0.0}m dewy={dewRun:0.0}m", "chem");
            await Frames(1);
        }
        finally
        {
            ElementWorld.Reset();
            Climate.SpellsOn = spellsWas;
            Remiris.Field.WeatherHooks.Raining = rainWas;
            ElementWorld.ClimateOn = true;
            ElementWorld.AutoStep = keepAuto;
        }
    }
}
