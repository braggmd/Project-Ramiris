using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Shared;

namespace Remiris.World;

/// <summary>Co-op element combos (OPTION, 12/04, [DRAFT - Claude], PROTOTYPE numbers). Two different friendly casters
/// (the two players, or a player and a companion) layering powers on the same spot within <see cref="Window"/> seconds
/// set off a combo: the world reaction every power already has, plus a bonus row on top. Soak then shock goes live wider;
/// Draw gathers smoke and Pyre flashes it; frost then a Thrum push shatters the ice; and so on. One caster alone layering
/// the same powers gets the plain reactions only, so the bonus is for playing together.
/// Foe combos (two weave arts meeting on one foe) are TandemArts; these are the world's.
/// The Signals wheel's "Combo" call (<see cref="Call"/>) names the finisher for the caller's last setup, marks the spot,
/// and a companion who has that power (Lirael: Aqua, Rhen: Volt) answers it.</summary>
public static class ElementCombos
{
    /// <summary>A combo: Setup by one caster, then Finish by another, near the same spot.</summary>
    public sealed record Row(string Id, string Name, Polarity Setup, Polarity Finish, string Does, string Ask, bool EitherOrder = false, bool NeedsSmoke = false, bool NeedsIce = false);

    public const float Window = 5f;        // seconds between the two casts
    public const float Reach = 3.5f;       // metres between the two casts
    public const float SpotCooldown = 2f;  // a spot can't combo twice in this long
    public const float CallMemory = 8f;    // the Combo call reads a setup this recent

    public static readonly Row[] Rows =
    {
        new("live_water", "Live water", Polarity.Aqua, Polarity.Electrostatic, "the soaked ground goes live a metre and a half wider and harder", "Shock the water!"),
        new("ice_sheet", "Ice sheet", Polarity.Aqua, Polarity.Kinetic, "the soak freezes into one wide sheet: foes slip, water becomes a floor", "Freeze it!"),
        new("whirlpool", "Whirlpool", Polarity.Aqua, Polarity.Gravitational, "Draw on fresh water spins it: everything wet is pulled to the centre", "Pull them in!"),
        new("shatter", "Shatter", Polarity.Kinetic, Polarity.Resonant, "a Thrum push on fresh ice shatters it in a ring of shards", "Break the ice!", NeedsIce: true),
        new("steam_veil", "Steam veil", Polarity.Thermal, Polarity.Kinetic, "fire and frost meet in a cloud of steam that hides you both (it never scalds)", "Frost on my fire!", EitherOrder: true),
        new("fire_wind", "Fire wind", Polarity.Thermal, Polarity.Resonant, "a Thrum push carries the fire on in a line, away from the pusher", "Push the fire!"),
        new("smoke_flash", "Smoke flash", Polarity.Gravitational, Polarity.Thermal, "Draw balls the smoke; Pyre into the ball flashes it in a blast", "Light the smoke!", NeedsSmoke: true),
        new("sunfire", "Sunfire", Polarity.Luminous, Polarity.Thermal, "Dawnlight on a Pyre fire burns it white-hot: more burns, faster", "Fire in the light!"),
    };

    public sealed record CastMark(double T, Vector3 At, Polarity Pol, Node Who);
    static readonly List<CastMark> _recent = new();
    static readonly List<(double t, Vector3 at)> _spots = new();
    public static int Landed { get; private set; }
    public static string Last { get; private set; } = "";
    public static event System.Action<Row, Vector3, Node, Node> Combo;
    public static System.Func<double> ClockOverride;
    static double _clock;
    /// <summary>Game time (ElementWorld.Step advances it), so a slow frame or a pause never closes the window.</summary>
    static double Now => ClockOverride?.Invoke() ?? _clock;
    public static void Advance(float dt) => _clock += dt;
    static bool _hooked;

    public static void Hook()
    {
        if (_hooked) return;
        _hooked = true;
        ElementWorld.Cast += OnCast;
    }

    public static void Reset() { _recent.Clear(); _spots.Clear(); }

    /// <summary>The friendly body behind a cast: a player or an ally (companion). Foes and level props give null.</summary>
    public static Node Owner(Node source)
    {
        for (var n = source; n != null && GodotObject.IsInstanceValid(n); n = n.GetParent())
        {
            if (n.IsInGroup("enemy")) return null;
            if (n.IsInGroup("player") || n.IsInGroup("ally")) return n;
        }
        return null;
    }

    static void OnCast(Vector3 at, Polarity pol, Node source)
    {
        var who = Owner(source);
        if (who == null) return;
        double now = Now;
        _recent.RemoveAll(c => now - c.T > CallMemory || !GodotObject.IsInstanceValid(c.Who));
        _spots.RemoveAll(s => now - s.t > SpotCooldown);
        if (!ElementWorld.ShadowSide(source) || pol != Polarity.Luminous)
        {
            var hit = _recent.LastOrDefault(c => c.Who != who && now - c.T <= Window && c.At.DistanceTo(at) <= Reach && Match(c.Pol, pol) != null);
            if (hit != null && !_spots.Any(s => s.at.DistanceTo(at) <= Reach))
            {
                var row = Match(hit.Pol, pol);
                if (Fire(row, hit, at, who))
                {
                    _recent.Remove(hit);
                    _spots.Add((now, at));
                    Landed++; Last = row.Id;
                    Combo?.Invoke(row, at, hit.Who, who);
                    Caption(row.Name, at, who);
                    return;
                }
            }
        }
        _recent.Add(new CastMark(now, at, pol, who));
    }

    static Row Match(Polarity first, Polarity second) =>
        Rows.FirstOrDefault(r => r.Setup == first && r.Finish == second) ?? Rows.FirstOrDefault(r => r.EitherOrder && r.Setup == second && r.Finish == first);

    /// <summary>The bonus on top of the plain reaction. False when the row's need isn't there (no smoke, no ice).</summary>
    static bool Fire(Row r, CastMark setup, Vector3 at, Node finisher)
    {
        var mid = (setup.At + at) * 0.5f;
        switch (r.Id)
        {
            case "live_water":   // the splash spreads and the whole of it goes live
                ElementWorld.ApplyStimulusAt(setup.At, Stimulus.Wet, 0.8f, 3f, finisher);
                ElementWorld.ApplyStimulusAt(setup.At, Stimulus.Shock, 1.4f, 3f, finisher);
                return true;
            case "ice_sheet":
                ElementWorld.ApplyStimulusAt(setup.At, Stimulus.Cold, 1.4f, 3f, finisher);
                return true;
            case "whirlpool":
                ElementWorld.ApplyStimulusAt(setup.At, Stimulus.Pull, 1.5f, 4f, finisher);
                ElementWorld.ApplyStimulusAt(setup.At, Stimulus.Wet, 0.8f, 2f, finisher);
                return true;
            case "shatter":
            {
                bool ice = ElementWorld.Grid.In(at, 2.5f).Any(c => c.Now == Surface.Ice);
                if (!ice) return false;
                ElementWorld.ApplyStimulusAt(at, Stimulus.Blast, 1f, 2.5f, finisher);
                return true;
            }
            case "steam_veil":
                ElementSmoke.SteamPuff(mid, 2f);
                ElementSmoke.SteamPuff(mid + Vector3.Up * 0.8f, 2f);
                return true;
            case "fire_wind":
            {
                var from = finisher is Node3D f ? f.GlobalPosition : at;
                var dir = at - from; dir.Y = 0f;
                dir = dir.LengthSquared() > 0.01f ? dir.Normalized() : Vector3.Forward;
                for (int i = 1; i <= 3; i++) ElementWorld.ApplyStimulusAt(at + dir * (1.5f * i), Stimulus.Heat, 1.1f, 0.9f, finisher, dir);
                return true;
            }
            case "smoke_flash":
            {
                var cloud = ElementSmoke.Clouds.Where(c => !c.Steam && c.At.DistanceTo(at) <= c.Radius + 2f).OrderBy(c => c.At.DistanceTo(at)).FirstOrDefault();
                if (cloud == null) return false;
                ElementSmoke.Clouds.Remove(cloud);
                ElementWorld.ApplyStimulusAt(cloud.At, Stimulus.Blast, 1.2f, Mathf.Max(2f, cloud.Radius), finisher);
                ElementWorld.ApplyStimulusAt(cloud.At, Stimulus.Heat, 1.2f, Mathf.Max(1.5f, cloud.Radius * 0.7f), finisher);
                return true;
            }
            case "sunfire":
                ElementWorld.ApplyStimulusAt(at, Stimulus.Heat, 2.2f, 1.6f, finisher);
                return true;
        }
        return false;
    }

    static void Caption(string text, Vector3 at, Node near)
    {
        if (Engine.GetMainLoop() is not SceneTree tree) return;
        var l = new Label3D { Text = text, FontSize = 80, PixelSize = 0.006f, OutlineSize = 12, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, Modulate = new Color(1f, 0.92f, 0.6f) };
        // beside the caster in the 3D world (the current scene may be a UI root, where a Label3D never draws)
        var parent = near?.GetParent() is Node3D p3 && p3.IsInsideTree() ? p3 : (Node)(tree.CurrentScene as Node3D) ?? tree.Root;
        parent.AddChild(l);
        l.GlobalPosition = at + Vector3.Up * 2.2f;
        tree.CreateTimer(1.6f).Timeout += () => { if (GodotObject.IsInstanceValid(l)) l.QueueFree(); };
    }

    // ------------------------------------------------------------------ the Signals wheel's Combo call
    /// <summary>Companions who answer a combo call, and the power each brings (from CompanionCombat's roles).</summary>
    public static readonly Dictionary<string, Polarity> AllyPowers = new() { ["lirael"] = Polarity.Aqua, ["rhen"] = Polarity.Electrostatic };
    public const float AllyAnswerReach = 25f;
    public const float AllyAnswerDelay = 0.6f;
    public static int Answers { get; private set; }

    /// <summary>The caller asks for a combo on their last setup: returns the line to say (or null when there is none to
    /// finish), marks the spot, and has a near companion with the finishing power answer it.</summary>
    public static string Call(Node caller, out Vector3 spot)
    {
        spot = default;
        var who = Owner(caller);
        double now = Now;
        var setup = _recent.LastOrDefault(c => c.Who == who && now - c.T <= CallMemory);
        if (setup == null) return null;
        spot = setup.At;
        var rows = Rows.Where(r => r.Setup == setup.Pol || r.EitherOrder && r.Finish == setup.Pol).ToList();
        if (rows.Count == 0) return null;
        // a companion who can finish it, nearest first
        if (Engine.GetMainLoop() is SceneTree tree)
        {
            foreach (var ally in tree.GetNodesInGroup("ally").OfType<Node3D>().OrderBy(a => a.GlobalPosition.DistanceTo(setup.At)))
            {
                if (!GodotObject.IsInstanceValid(ally) || ally.GlobalPosition.DistanceTo(setup.At) > AllyAnswerReach) continue;
                string id = ally is Remiris.Story.Companion c ? c.Who : ally.HasMeta("who") ? (string)ally.GetMeta("who") : "";
                if (!AllyPowers.TryGetValue(id, out var pow)) continue;
                var row = rows.FirstOrDefault(r => (r.Setup == setup.Pol ? r.Finish : r.Setup) == pow);
                if (row == null) continue;
                var at = setup.At; var a = ally;
                tree.CreateTimer(AllyAnswerDelay).Timeout += () =>
                {
                    if (!GodotObject.IsInstanceValid(a)) return;
                    Answers++;
                    ElementWorld.ApplyElementAt(at, pow, 1.2f, 2f, a);
                };
                return row.Ask;
            }
        }
        return rows[0].Ask;
    }

    /// <summary>The power that finishes a setup (for the call's mark and the HUD).</summary>
    public static Polarity? FinisherFor(Polarity setup) => Rows.FirstOrDefault(r => r.Setup == setup)?.Finish;
}
