using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Characters;

namespace Remiris.World;

/// <summary>Smoke and steam that matter (12/04, Claude's addition to Oriid's heat list).
/// Smoke: every fire puts smoke into a cloud over it. Outdoors the cloud drifts with the wind and thins in a few seconds
/// once the fire dies; indoors (cells and structures not Outdoors) it barely moves, grows to fill the room and lingers.
/// Dense smoke blocks sight (<see cref="Visibility"/>: foes, the AI director and the camera read it) and, indoors, chokes
/// whoever stands in it (players included; a fire-born boss in group "fire_walker" breathes it fine).
/// Steam: a strong heat blast on open water (a charged Pyre, lightning) bursts into scalding steam: everyone wading or
/// standing in it is scalded and left steaming, and the burst is a thin, short cloud that also hides a little.</summary>
public static class ElementSmoke
{
    public sealed class Cloud
    {
        public Vector3 At; public float Radius, Density; public bool Indoor, Steam, Alerted, Harmless; public float Age;
    }

    public static readonly List<Cloud> Clouds = new();
    public static int Chokes { get; private set; }
    public static int Scalds { get; private set; }
    static float _feedT, _chokeT;

    public static void Reset() { Clouds.Clear(); _feedT = _chokeT = 0f; }

    /// <summary>Smoke density (0 = clear, 1+ = thick) at a point.</summary>
    public static float DensityAt(Vector3 p)
    {
        float d = 0f;
        foreach (var c in Clouds)
        {
            float r = p.DistanceTo(c.At);
            if (r < c.Radius) d += c.Density * (c.Steam ? 0.5f : 1f) * (1f - 0.5f * r / c.Radius);
        }
        return d;
    }

    /// <summary>How well one point sees another through smoke and steam: 1 = clear, 0 = nothing gets through.
    /// Samples the line every metre (up to 24 samples). For foes' sight, the AI director and the camera.</summary>
    public static float Visibility(Vector3 from, Vector3 to)
    {
        if (Clouds.Count == 0) return 1f;
        float len = from.DistanceTo(to);
        int n = Mathf.Clamp(Mathf.CeilToInt(len), 2, 24);
        float thick = 0f;
        for (int i = 1; i < n; i++) thick += DensityAt(from.Lerp(to, i / (float)n)) * (len / n);
        return Mathf.Exp(-thick * ElementTuning.SmokeBlock);
    }

    /// <summary>True when the smoke between two points is too thick to see through (visibility under a third).</summary>
    public static bool Blocks(Vector3 from, Vector3 to) => Visibility(from, to) < 0.33f;

    public static void Tick(float dt, ElementGrid grid)
    {
        if ((_feedT += dt) >= 0.5f && !ElementWorld.ShareFrame(_feedT, 0.5f, dt)) { Feed(grid, _feedT); _feedT = 0f; }
        var wind = grid.Wind;
        for (int i = Clouds.Count - 1; i >= 0; i--)
        {
            var c = Clouds[i];
            c.Age += dt;
            if (!c.Indoor) c.At += new Vector3(wind.X, 0f, wind.Y) * dt * 1.2f + Vector3.Up * 0.5f * dt;   // playtest r4: rises off a fight faster
            float max = c.Steam ? 3f : c.Indoor ? ElementTuning.SmokeRoomRadius : 5f;
            c.Radius = Mathf.Min(max, c.Radius + (c.Indoor ? 0.5f : 0.35f) * dt);
            float decay = c.Steam ? 0.5f : c.Indoor ? ElementTuning.SmokeDecayIndoor : ElementTuning.SmokeDecayOutdoor * (1f + wind.Length() * 0.5f);
            if (grid.Raining && !c.Indoor) decay *= 2f;
            c.Density -= decay * dt;
            if (c.Density <= 0.02f) { Clouds.RemoveAt(i); continue; }
            // the AI director hears a room filling with choking smoke once (foes may hold back, or wait at the door)
            if (c.Indoor && !c.Steam && !c.Alerted && c.Density >= ElementTuning.ChokeDensity) { c.Alerted = true; ElementSense.Raise(ElementSense.AlertKind.SmokeRoom, c.At, c.Radius); }
        }
        if ((_chokeT += dt) >= 0.5f && !ElementWorld.ShareFrame(_chokeT, 0.5f, dt)) { Choke(_chokeT); _chokeT = 0f; }
    }

    // every burning cell and structure feeds the cloud nearest above it (or starts one)
    static void Feed(ElementGrid grid, float dt)
    {
        foreach (var c in grid.Active)
            if (c.Burning) Add(c.Center + Vector3.Up * 1.2f, ElementTuning.SmokePerCell * dt * (c.Base == Surface.Sludge ? 2.5f : 1f), !c.Outdoors);
        foreach (var b in Breakable.All)
            if (b.Burning && !b.Broken && GodotObject.IsInstanceValid(b) && b.IsInsideTree())
                Add(b.Center + Vector3.Up * 1f, ElementTuning.SmokePerCell * 4f * dt, !b.Outdoors);
    }

    /// <summary>Smoke from a source the grid doesn't burn (a kit's smoke bale). Harmless smoke hides but never chokes.</summary>
    public static void Puff(Vector3 at, float amount, bool indoor, bool harmless = false) => Add(at, amount, indoor, false, harmless);

    static void Add(Vector3 at, float amount, bool indoor, bool steam = false, bool harmless = false)
    {
        // every burning cell comes through here twice a second, so one plain pass finds both answers (CPU pass 12/31)
        Cloud best = null, any = null; float bd = float.MaxValue, ad = float.MaxValue;
        foreach (var c in Clouds)
        {
            float d = c.At.DistanceSquaredTo(at);
            if (d < ad) { ad = d; any = c; }
            if (d >= bd || c.Indoor != indoor || c.Steam != steam || c.Harmless != harmless) continue;
            float r = Mathf.Max(3f, c.Radius * 0.8f);
            if (d < r * r) { bd = d; best = c; }
        }
        if (best == null)
        {
            if (Clouds.Count >= ElementTuning.SmokeCap) best = any;
            else { best = new Cloud { At = at, Radius = 1.2f, Indoor = indoor, Steam = steam, Harmless = harmless }; Clouds.Add(best); }
        }
        best.Density = Mathf.Min(ElementTuning.SmokeMax, best.Density + amount);
        if (indoor) best.At = best.At.Lerp(at, 0.05f);   // a room's smoke sits over its fires
    }

    // dense indoor smoke chokes the bodies in it
    static void Choke(float dt)
    {
        if (Clouds.Count == 0) return;
        foreach (var h in StatusHost.All.ToArray())
        {
            if (!GodotObject.IsInstanceValid(h) || h.Body == null || !h.Body.IsInsideTree() || h.Body.IsInGroup("fire_walker")) continue;
            var head = h.Body.GlobalPosition + Vector3.Up * 1.4f;
            float d = 0f;
            foreach (var c in Clouds) if (c.Indoor && !c.Steam && !c.Harmless && head.DistanceTo(c.At) < c.Radius) d += c.Density;
            if (d < ElementTuning.ChokeDensity) continue;
            var hp = HealthComponent.FindOn(h.Body);
            if (hp == null) continue;   // a crate or a hanging in smoke doesn't choke
            Chokes++;
            hp.Damage(ElementTuning.ChokeDps * dt, null);
        }
    }

    /// <summary>What the other powers do to smoke and steam (12/04): Thrum blows clouds away along its push,
    /// Draw gathers them into a tight ball at the well (pull the smoke out of a room), frost condenses steam out of the
    /// air, and Aqua's spray knocks smoke down.</summary>
    public static int Stir(Vector3 at, Stimulus s, float strength, float radius, Vector3 dir)
    {
        int n = 0;
        float reach = radius + 3f;
        for (int i = Clouds.Count - 1; i >= 0; i--)
        {
            var c = Clouds[i];
            if (c.At.DistanceTo(at) > reach + c.Radius * 0.5f) continue;
            switch (s)
            {
                case Stimulus.Force when dir.LengthSquared() > 0.01f:
                    var flat = new Vector3(dir.X, 0f, dir.Z).Normalized();
                    c.At += flat * 6f * Mathf.Max(0.5f, strength); c.Indoor = false; c.Density *= 0.6f; n++; break;
                case Stimulus.Pull:
                    c.At = c.At.Lerp(at + Vector3.Up * 1f, 0.85f); c.Radius = Mathf.Max(0.8f, c.Radius * 0.35f); n++; break;
                case Stimulus.Cold when c.Steam:
                    Clouds.RemoveAt(i); n++; continue;
                case Stimulus.Wet when !c.Steam:
                    c.Density *= 0.4f; n++; break;
            }
        }
        if (n > 0) Stirs++;
        return n;
    }
    public static int Stirs { get; private set; }

    /// <summary>A puff of steam (quenched iron, a doused blaze).</summary>
    public static void SteamPuff(Vector3 at, float amount) => Add(at + Vector3.Up * 0.5f, amount, false, steam: true);

    /// <summary>Called by ElementWorld after heat lands: a strong blast on open water bursts into scalding steam.</summary>
    public static void HeatOnWater(Vector3 at, float strength, float radius, Node source)
    {
        if (strength < ElementTuning.SteamBurst) return;
        int water = ElementWorld.Grid.In(at, radius).Count(c => c.Now == Surface.Water);
        if (water < 3) return;
        float r = radius + 1f;
        Add(at + Vector3.Up * 0.8f, 1.2f, false, steam: true);
        foreach (var h in StatusHost.All.ToArray())
        {
            if (!GodotObject.IsInstanceValid(h) || h.Body == null || !h.Body.IsInsideTree() || h.IsAlly || h.Body.IsInGroup("fire_walker")) continue;
            var p = h.Body.GlobalPosition;
            if (new Vector2(p.X - at.X, p.Z - at.Z).Length() > r || Mathf.Abs(p.Y - at.Y) > 2f) continue;
            Scalds++;
            HealthComponent.FindOn(h.Body)?.Damage(ElementTuning.ScaldDamage * strength, source);
            h.Remove(StatusIds.Wet);
            h.SetTimed(StatusIds.Steam, 1, 3f);
            ElementWorld.Emit(new ElementEvent(ElementEventKind.Steam, p, 1, source, h));
        }
    }
}
