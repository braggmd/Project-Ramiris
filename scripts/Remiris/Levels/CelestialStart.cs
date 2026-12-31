using System.Linq;
using Godot;
using Remiris.Story;

namespace Remiris.Levels;

/// <summary>v9 integration glue (12/04): the moon prison's window room starts the Celestial's final fight
/// (Story/CelestialFight.cs, combat 0039-0040). The fight begins the first time the player comes within
/// <see cref="Reach"/> of the room's ending places. Each act step taken at a place (a stair socket lit, a power
/// given up, the seal or tether held a stage longer, a seam step, a push out) adds one tier 1 game; the stair's
/// seventh socket satisfies it. The fight reads the committed ending itself (ws.ending) and routes from there.</summary>
public partial class CelestialStart : Node3D
{
    public const float Reach = 30f;   // PROTOTYPE m: how close to the window room's centre the fight wakes
    public EndingSpots Spots;
    public CelestialFight Fight { get; private set; }
    /// <summary>12/31: the story lets the player see the window first.</summary>
    public bool Asleep;
    public int Steps { get; private set; }
    int _last;
    bool _satisfied;

    public static CelestialStart Attach(EndingSpots spots)
    {
        if (spots == null || spots.Spots.Count == 0) return null;
        var c = new CelestialStart { Name = "CelestialStart", Spots = spots };
        spots.AddChild(c);
        return c;
    }

    /// <summary>12/31: the open floor before the stair. The middle of the five places is inside the stair's stone, and the body stood in it.</summary>
    public Vector3 Floor => Spots.Spots.TryGetValue("stair_of_seven", out var s) && Spots.Level != null ? s.At + Spots.Level.GlobalBasis * new Vector3(0f, 0f, -14f) : Centre;
    public Vector3 Centre => Spots.Spots.Values.Aggregate(Vector3.Zero, (a, s) => a + s.At) / Mathf.Max(1, Spots.Spots.Count);

    /// <summary>The Celestial begins to play. A catch undoes the step in hand (celestial.json onCaught).</summary>
    public CelestialFight Wake()
    {
        if (Fight != null || Spots.Level?.Player is not { } p || !IsInstanceValid(p)) return Fight;
        Fight = CelestialFight.Begin(Spots.Level, Floor, p, Spots.Committed);
        Fight.Moves.OnCaught += () => { if (IsInstanceValid(Spots)) Spots.Caught(); };
        _last = Count();
        return Fight;
    }

    int Count() => Spots.SocketsLit + Spots.GivenUp.Count + Spots.PowersOut + Spots.DistrictsDark + Spots.SeamSteps + Spots.PushedOut;

    public override void _Process(double delta) => Step();

    /// <summary>Read once (tests call it).</summary>
    public void Step()
    {
        if (Spots == null || !IsInstanceValid(Spots)) return;
        var p = Spots.Level?.Player;
        if (Fight == null)
        {
            if (Asleep) return;
            if (p == null || !IsInstanceValid(p) || p.GlobalPosition.DistanceTo(Centre) > Reach) return;
            Wake();
            return;
        }
        if (!IsInstanceValid(Fight)) return;
        int n = Count();
        for (; _last < n; _last++) { Steps++; Fight.StepTaken(); }
        if (!_satisfied && Spots.Sockets.Count > 0 && Spots.SocketsLit >= Spots.Sockets.Count) { _satisfied = true; Fight.Satisfied(); }
    }
}
