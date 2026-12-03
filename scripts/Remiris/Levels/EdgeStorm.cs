using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Player;
using Remiris.Story;
using Remiris.Core;

namespace Remiris.Levels;

/// <summary>v9.0 (OPTION): the edge storm, the map's real barrier (data/world/overworld.json "edge" and "gaps", the systems
/// thread's; [Oriid Direct - 17:36 - 12/02/2026]: never an invisible wall). World frame: the city at 0,0, north -z, east +x,
/// the marked map a square of half-size 4000 m. Depth is metres past the storm's inner edge on the nearest side:
///   rotting edge (-600..0): the warning, no damage. Hem (0..120): glass dust 3 health/s, sprint off, lightning on the
///   player every 4-7 s (18, with a tell first). White Wall (120..200): 8 health/s and calcification creeping up the legs
///   (speed -10% a second); at 200 m, or 0 health, the flash and white stone (Calcified).
///   At sea (the south, past the coast) the War-Currents turn the player back to the last shore instead: no death.
/// The drawn map cuts the south-east corner on a diagonal (x + z = 5650). The three gaps (ids from overworld.json): warren_gap on that diagonal (a thin storm: only 120 m of Hem,
/// then unmarked land out to the Peaks), colony_pass on the west behind the Observatory (the storm stands 900 m farther out,
/// past the rockfall), graveyard_gap on the south past the reef (the currents part only while ReefOpen, the calm
/// low-tide night). Walking into a gap's unmarked land sets its flag.</summary>
public partial class EdgeStorm : Node
{
    public const float Half = 4000f;
    public enum Band { None, Rotting, Hem, WhiteWall, Gone, Currents }

    public sealed record Gap(string Id, char Side, float From, float To, float Extra, bool Thin, string Flag);
    /// <summary>Where the gaps open (along-edge spans in world metres). The overworld.json gaps say where in words.</summary>
    public static readonly Gap[] Gaps =
    {
        new("warren_gap", 'D', 300f, 1100f, 1100f, true, "edge.gap.rabbit_folk"),    // along the SE diagonal, toward the Peaks and Draw (3660, 2370) as drawn on map v3
        new("colony_pass", 'W', -700f, 100f, 900f, false, "edge.gap.west_pass"),      // z span on the west side, behind the Observatory (Pyre, -2620, -300)
        new("graveyard_gap", 'S', -1200f, 400f, 1500f, false, "edge.gap.reef"),       // x span on the south side, past the reef
    };
    public const float SeaWarn = -200f, RottingFrom = -600f, HemTo = 120f, WallTo = 200f;
    public const float HemDps = 3f, WallDps = 8f, WallSlowPerSec = 0.10f, Lightning = 18f, LightningMin = 4f, LightningMax = 7f, TellSeconds = 0.6f;
    /// <summary>The coast's z (the drawn map v3: about 2100 at the river mouth; overworld.json ocean.drawnMap.coastZ). South of it the edge is the currents.</summary>
    public static float CoastZ = 2100f;
    /// <summary>The calm low-tide night when the drowned fleet's bell rings (the story's; tests can set it).</summary>
    public static Func<bool> ReefOpen = () => StoryFlags.Has("edge.reef_calm");

    /// <summary>The south-east corner is cut on the drawn map (v3): the edge runs on the diagonal x + z = DiagSum there.</summary>
    public const float DiagSum = 5650f;
    static readonly float R2 = Mathf.Sqrt(2f);

    /// <summary>Which band a world point stands in, how deep, and which gap (if any) it is using.</summary>
    public static (Band band, float depth, Gap gap) At(float x, float z)
    {
        // the side the point is deepest past: the four straight sides and the SE diagonal ('D'; along = (x - z) / sqrt 2)
        var sides = new[] { ('E', x - Half, z), ('W', -x - Half, z), ('S', z - Half, x), ('N', -z - Half, x), ('D', (x + z - DiagSum) / R2, (x - z) / R2) };
        var (side, depth, along) = sides.OrderByDescending(s => s.Item2).First();
        var gap = Gaps.FirstOrDefault(g => g.Side == side && along >= g.From && along <= g.To);
        if (gap != null)
        {
            if (gap.Thin)
            {
                if (depth >= 0f && depth <= HemTo) return (Band.Hem, depth, gap);
                if (depth > HemTo && depth < gap.Extra) return (Band.None, depth, gap);   // the unmarked land
                if (depth >= gap.Extra) depth -= gap.Extra;
                else return (depth >= RottingFrom ? Band.Rotting : Band.None, depth, null);
            }
            else if (gap.Id != "graveyard_gap" || ReefOpen())
            {
                if (depth > 0f && depth < gap.Extra) return (Band.None, depth, gap);
                if (depth >= gap.Extra) depth -= gap.Extra;
            }
        }
        if (side == 'S' && z > CoastZ) return (depth >= 0f ? Band.Currents : depth >= SeaWarn ? Band.Rotting : Band.None, depth, null);
        Band b = depth < RottingFrom ? Band.None : depth < 0f ? Band.Rotting : depth < HemTo ? Band.Hem : depth < WallTo ? Band.WhiteWall : Band.Gone;
        return (b, depth, null);
    }

    // ------------------------------------------------------------------ the node: applies the bands to the player
    public PlayerController Player;
    public Func<Vector3?> Feet;
    public Action<string> Say;
    public Action<Vector3> PutBack;
    public Band Now { get; private set; }
    public float Taken { get; private set; }
    public float Slow { get; private set; } = 1f;
    public int Strikes { get; private set; }
    public bool Calcified { get; private set; }
    public readonly HashSet<string> Found = new();
    public event Action Turned;
    public event Action Stone;
    float _strikeT = -1f, _tellT = -1f;
    Func<Vector3, float> _slow;
    readonly RandomNumberGenerator _rng = new() { Seed = 5 };

    public override void _Ready()
    {
        _slow = p => Slow;
        Remiris.World.Ground.Slows.Add(_slow);
    }
    public override void _ExitTree() { if (_slow != null) Remiris.World.Ground.Slows.Remove(_slow); }

    public override void _PhysicsProcess(double delta) { if (Feet?.Invoke() is { } at) Step(at, (float)delta); }

    /// <summary>One step of the storm at a world point (the level frame is the world frame for the overworld files).</summary>
    public void Step(Vector3 at, float d)
    {
        if (Calcified) return;
        var (band, depth, gap) = At(at.X, at.Z);
        if (gap != null && band == Band.None && Found.Add(gap.Id)) { StoryFlags.Set(gap.Flag); Say?.Invoke("The storm is behind you. The land here is on no map."); }
        if (band != Now)
        {
            Say?.Invoke(band switch
            {
                Band.Rotting => "White stone figures stand in the grass. The air past them glitters.",
                Band.Hem => "Glass dust. It stings everywhere it touches.",
                Band.WhiteWall => "Your feet are going white and heavy.",
                Band.Currents => "The current takes you, turns you, and drags you back toward the shore.",
                _ => null,
            } ?? "");
            Now = band;
            if (band != Band.Hem) { _strikeT = -1f; _tellT = -1f; }
            if (band != Band.WhiteWall && band != Band.Gone) Slow = 1f;
        }
        switch (band)
        {
            case Band.Hem:
                Hurt(HemDps * d);
                if (_strikeT < 0f) _strikeT = _rng.RandfRange(LightningMin, LightningMax);
                _strikeT -= d;
                if (_strikeT <= TellSeconds && _tellT < 0f) { _tellT = 0f; Say?.Invoke("Your hair lifts. A tick, close by."); }
                if (_strikeT <= 0f) { Strikes++; Hurt(Lightning); _strikeT = _rng.RandfRange(LightningMin, LightningMax); _tellT = -1f; }
                break;
            case Band.WhiteWall:
                Hurt(WallDps * d);
                Slow = Mathf.Max(0.05f, Slow - WallSlowPerSec * d);
                break;
            case Band.Gone:
                Turn();
                break;
            case Band.Currents:
                Turned?.Invoke();
                PutBack?.Invoke(new Vector3(at.X, at.Y, CoastZ - 20f));
                Now = Band.None;
                break;
        }
        if (Player?.Health is { IsDead: true } && !Calcified) Turn();
    }

    void Hurt(float amount)
    {
        Taken += amount;
        if (Player?.Health is { IsDead: false } h) { h.Damage(amount); if (h.IsDead) Turn(); }
    }

    /// <summary>The flash, then white stone (the death outside the city).</summary>
    void Turn()
    {
        if (Calcified) return;
        Calcified = true;
        Say?.Invoke("A flash. Then white stone, from the feet up.");
        if (Player?.Health is { IsDead: false } h) h.Damage(h.Current + 1f);
        Stone?.Invoke();
    }
}
