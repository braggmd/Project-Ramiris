using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Characters;
using Remiris.Shared;

namespace Remiris.World;

/// <summary>v9 world chemistry (12/03): the one door into the element sandbox. Powers, weapons, weather, enemies
/// and level scripts all call in here; nothing outside switches on a power's name.
///
/// For the combat thread: <see cref="ApplyElementAt(Vector3, Polarity, float, float, Node, Vector3)"/> puts a power's
/// stimuli into the world at a point (an imbued weapon strike, a sync strike, an enemy caster), and
/// <see cref="Strike"/> sends a weapon hit into a breakable structure. Both are safe to call anywhere: unpainted ground
/// and plain props ignore them.
///
/// Three layers, each with one table: the ground (<see cref="ElementGrid"/>), structures (<see cref="Breakable"/>), and
/// bodies (StatusHost, through the existing <see cref="StatusRules"/>). The ground acts on bodies standing in it every
/// half second: fire burns them, live water shocks them, water soaks them; a burning body lights the grass it runs through.</summary>
public static class ElementWorld
{
    public static readonly ElementGrid Grid = new();
    /// <summary>The autoload steps the world every physics frame. Tests turn this off and call <see cref="Step"/>.</summary>
    public static bool AutoStep = true;
    /// <summary>Rain on the ground and on outdoor structures: set by hand (the sandbox, tests) or by the weather (WeatherHooks).</summary>
    public static bool Raining { get => Grid.Raining; set { _manualRain = value; Grid.Raining = value || Remiris.Field.WeatherHooks.Raining; } }
    static bool _manualRain;
    public static event Action<ElementEvent> Reacted;
    /// <summary>A power landed somewhere (any element, any seat): wildlife hears it (cave bats flush, Volt calms the thunderhoof).</summary>
    public static event Action<Vector3, Polarity, Node> Cast;
    public static int Events { get; private set; }
    public static readonly List<ElementEvent> Recent = new();
    static float _hostT;
    static bool _wired;

    static void Wire()
    {
        if (_wired) return;
        _wired = true;
        Grid.Reacted += Emit;
        HookSky();
        // the combat side's Hulk charge rams structures through this hook (combat patch 0023)
        Remiris.AI.EnemyAI.RamWorld = (at, dir, force, src) => Ram(at, dir, force, src);
        Remiris.Levels.EncounterChemistry.Hook();   // element setups round the Act 3 to 5 fights
        ElementCombos.Hook();   // co-op element combos
    }

    /// <summary>Lightning (weather, or a Volt call from the sky) is shock plus heat at one spot: it lights dry fuel and
    /// electrifies the water and metal it hits. Re-hooked on every reset because WeatherHooks.Reset drops handlers.</summary>
    static void HookSky()
    {
        Remiris.Field.WeatherHooks.SkyStrike -= OnSky;
        Remiris.Field.WeatherHooks.SkyStrike += OnSky;
    }

    static void OnSky(Vector3 at, float power)
    {
        ElementSense.Raise(ElementSense.AlertKind.Strike, at, power);
        ApplyStimulusAt(at, Stimulus.Shock, 1.5f, 2f);
        ApplyStimulusAt(at, Stimulus.Heat, 1.2f, 1f);
        foreach (var c in Grid.In(at, 3f)) if (c.Charge > 0f) c.Volt = Mathf.Max(c.Volt, 2.2f);   // a sky bolt's arcs are white-pink
        // anyone it lands on, or right beside, takes it too (the player included)
        foreach (var h in StatusHost.All.ToArray())
            if (GodotObject.IsInstanceValid(h) && h.Body != null && h.Body.IsInsideTree() && (h.Body.GlobalPosition + Vector3.Up * 0.9f).DistanceTo(at) <= 2.5f)
                ShockBody(h, 1.5f, null);   // a wet one passes it on through the wet crowd (ShockChain)
    }

    // ------------------------------------------------------------------ storm warning (12/04)
    /// <summary>Where a bolt aimed near <paramref name="near"/> really lands: the top of the tallest standing iron within
    /// <paramref name="radius"/> (a lightning rod: lure a pack round the forge's chimney), else the point itself.
    /// The weather thread calls it before a strike.</summary>
    public static Vector3 StrikeTarget(Vector3 near, float radius = 12f)
    {
        Breakable best = null; float top = near.Y + 1.5f;
        foreach (var b in Breakable.All)
        {
            if (b.Broken || b.Mat != StructMat.Metal || !GodotObject.IsInstanceValid(b) || !b.IsInsideTree()) continue;
            var bb = b.Bounds();
            if (new Vector2(bb.GetCenter().X - near.X, bb.GetCenter().Z - near.Z).Length() > radius || bb.End.Y <= top) continue;
            top = bb.End.Y; best = b;
        }
        return best == null ? near : new Vector3(best.Center.X, top, best.Center.Z);
    }

    /// <summary>The hum before a strike: for <paramref name="lead"/> seconds the iron, water and metal ground round the
    /// spot spark and buzz (nothing is shocked yet), and the AI director hears a StrikeWarning, so the player can get
    /// clear, or lure a pack onto it. Returns the spot (call StrikeTarget first).</summary>
    public static Vector3 StormWarn(Vector3 at, float lead = 1.5f)
    {
        Wire();
        Warnings++;
        foreach (var c in Grid.In(at, ElementTuning.HumReach))
            if (c.Now is Surface.Water or Surface.Metal || c.IsWet) { c.Hum = lead; Grid.Wake(c); }
        foreach (var b in Breakable.All)
            if (!b.Broken && b.Mat is StructMat.Metal or StructMat.Crystal && GodotObject.IsInstanceValid(b) && b.IsInsideTree() && b.DistanceTo(at) <= ElementTuning.HumReach)
                b.Hum(lead);
        ElementSense.Raise(ElementSense.AlertKind.StrikeWarning, at, lead);
        Emit(new ElementEvent(ElementEventKind.Hum, at, 1));
        return at;
    }
    public static int Warnings { get; private set; }

    /// <summary>12/30: something of an element landed here (place, what, how wide): the watch's lanterns listen (Levels/NightWatch).</summary>
    public static event Action<Vector3, Stimulus, float> Touched;

    /// <summary>Dawnlight relights doused lamps in reach (as Pyre does); Shadow snuffs lit ones (Snuff: new shadows to
    /// step into). Shattered lamps stay dark.</summary>
    static int Lamps(Vector3 at, Stimulus s, float reach)
    {
        int n = 0;
        foreach (var l in Remiris.AI.BreakableLamp.All.ToArray())
        {
            if (!GodotObject.IsInstanceValid(l) || !l.IsInsideTree() || l.State == Remiris.AI.LampState.Shattered || l.GlobalPosition.DistanceTo(at) > reach) continue;
            if (s == Stimulus.Light && l.Doused) { l.Relight(0f); n++; }   // light, not flame: no fuse burns down
            else if (s == Stimulus.Dark && !l.Doused) { l.Douse(); n++; }
        }
        return n;
    }

    /// <summary>Raised when a warned strike is coming: (spot, seconds until it lands). The weather thread hooks its fire
    /// pulses and sounds to the spot.</summary>
    public static event Action<Vector3, float> StrikeWarned;

    /// <summary>The one call for a weather strike (12/04): retargets to the tallest iron near
    /// <paramref name="aimed"/>, hums the iron and water round it for <paramref name="lead"/> seconds, then lands the bolt
    /// there through WeatherHooks.RequestSkyStrike. Returns the spot it will land on.</summary>
    public static Vector3 WarnedStrike(Vector3 aimed, float charge = 1f, float lead = 1.5f, float radius = 12f)
    {
        var spot = StrikeTarget(aimed, radius);
        StormWarn(spot, lead);
        StrikeWarned?.Invoke(spot, lead);
        if (Engine.GetMainLoop() is SceneTree tree && lead > 0f)
            tree.CreateTimer(lead, false).Timeout += () => Remiris.Field.WeatherHooks.RequestSkyStrike(spot, charge);
        else Remiris.Field.WeatherHooks.RequestSkyStrike(spot, charge);
        return spot;
    }

    public static void Emit(ElementEvent e)
    {
        Events++;
        ElementSense.OnReaction(e);
        Recent.Add(e);
        if (Recent.Count > 64) Recent.RemoveAt(0);
        long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
        if (ProfileListeners != null && Reacted != null)
            foreach (var d in Reacted.GetInvocationList())
            {
                long a = System.Diagnostics.Stopwatch.GetTimestamp();
                ((Action<ElementEvent>)d).Invoke(e);
                string k = d.Method.DeclaringType?.Name + "." + d.Method.Name;
                ProfileListeners[k] = ProfileListeners.GetValueOrDefault(k) + (System.Diagnostics.Stopwatch.GetTimestamp() - a) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
            }
        else Reacted?.Invoke(e);
        ListenMs += (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
        ListenEvents++;
    }

    /// <summary>Stopped time: structures standing when time stopped hold (no burn, no fall) until a power touches them.</summary>
    public static readonly HashSet<Breakable> HeldPieces = new();
    public static void StopTime()
    {
        Grid.StopTime();
        HeldPieces.Clear();
        foreach (var b in Breakable.All) if (GodotObject.IsInstanceValid(b)) HeldPieces.Add(b);
    }
    public static void StartTime() { Grid.StartTime(); HeldPieces.Clear(); }

    /// <summary>Clear the ground (a new scene). Structures register themselves and leave with their scene. What the old
    /// place went through is written to its save flag first (ElementLedger).</summary>
    public static void Reset()
    {
        ElementLedger.Leave();
        ElementSense.Reset();
        ElementSmoke.Reset();
        ElementCombos.Reset();
        ElementSea.Reset();
        HeldPieces.Clear();
        Wire();
        HookSky();
        Grid.Clear();
        _manualRain = false;
        Grid.Raining = false;
        Recent.Clear();
        _hostT = 0f;
        ElementView.Instance?.Clear();
        Remiris.Vfx.VfxDirector.Instance?.Clear();
    }

    /// <summary>Paint ground. Level code and <see cref="ElementSurface"/> call this.</summary>
    public static int Paint(Vector3 center, Vector2 size, Surface s, bool outdoors = true) { Wire(); return Grid.Paint(center, size, s, outdoors); }

    // ------------------------------------------------------------------ input
    /// <summary>Put a power's stimuli into the world at a point. Strength: about 0.6 for a quick cast, 1.5 fully charged.
    /// Radius below 0 picks one from the strength. Dir is the direction of travel (Thrum pushes and fans fire that way).</summary>
    public static int ApplyElementAt(Vector3 pos, Polarity element, float strength, float radius = -1f, Node source = null, Vector3 dir = default)
    {
        int n = 0;
        Cast?.Invoke(pos, element, source);
        // a Shadow wielder's Dawnlight is dark; Draw pulls (its Force carries no push direction, its Pull draws to the well)
        if (element == Polarity.Luminous && ShadowSide(source)) return ApplyStimulusAt(pos, Stimulus.Dark, strength, radius, source, dir);
        foreach (var s in Stimuli.Of(element)) n += ApplyStimulusAt(pos, s, strength, radius, source, element == Polarity.Gravitational && s == Stimulus.Force ? Vector3.Zero : dir);
        return n;
    }

    /// <summary>True when this source's Dawnlight is Shadow: the player (or no source) after the sacrifice (story flag
    /// power.shadow). Foes and companions keep their own light.</summary>
    public static bool ShadowSide(Node source)
    {
        if (!Remiris.Core.StoryFlags.Has("power.shadow")) return false;
        for (var n = source; n != null && GodotObject.IsInstanceValid(n); n = n.GetParent()) if (n.IsInGroup("player")) return true;
        return source == null;
    }

    /// <summary>True when a Shadow's pool of dark covers this point (stealth: Blend works here even in lamplight).</summary>
    public static bool InDark(Vector3 p) => (Grid.At(p) ?? Grid.At(p + Vector3.Down * 0.3f)) is { Dark: > 0f };

    /// <summary>One stimulus into the ground and every structure in reach. Bodies are not touched here (the power that
    /// hit them already wrote their status), except by Blast. Returns how many cells and structures reacted.</summary>
    public static int ApplyStimulusAt(Vector3 pos, Stimulus s, float strength, float radius = -1f, Node source = null, Vector3 dir = default)
    {
        Wire();
        if (radius < 0f) radius = 0.8f + 1.0f * Mathf.Clamp(strength, 0f, 2f);
        if (s == Stimulus.Blast) return Blast(pos, radius, strength, source);
        int n = Grid.Apply(pos, s, strength, radius, dir, source);
        if (s == Stimulus.Heat) ElementSmoke.HeatOnWater(pos, strength, radius, source);   // a strong blast on water bursts into scalding steam
        if (s is Stimulus.Force or Stimulus.Pull or Stimulus.Cold or Stimulus.Wet) n += ElementSmoke.Stir(pos, s, strength, radius, dir);
        Touched?.Invoke(pos, s, radius);
        if (s is Stimulus.Light or Stimulus.Dark) n += Lamps(pos, s, radius + ElementTuning.LampReach);
        foreach (var b in Breakable.All.ToArray())
        {
            if (b.Broken || !b.IsInsideTree()) continue;
            float d = b.DistanceTo(pos);
            if (d > radius) continue;
            HeldPieces.Remove(b);
            b.Receive(s, strength * (d <= 0.6f ? 1f : Mathf.Lerp(1f, 0.6f, d / Mathf.Max(0.1f, radius))), source, dir);
            n++;
        }
        // a power landed and nothing changed (fire on mud or bare stone, water on bare earth, frost on dry ground): Fizzle,
        // so the notebook can write the lesson down and arenas can light a dark stretch from a "wasted" Pyre cast
        if (n == 0 && s is Stimulus.Heat or Stimulus.Cold or Stimulus.Wet or Stimulus.Shock or Stimulus.Light)
            Emit(new ElementEvent(ElementEventKind.Fizzle, pos, 0, source, Grid.At(pos) ?? Grid.At(pos + Vector3.Down * 0.3f), s));
        return n;
    }

    /// <summary>A weapon (or thrown body) hits <paramref name="collider"/>. If it belongs to a breakable structure, the
    /// structure takes the hit by its material. Returns false when the collider is not a breakable.</summary>
    public static bool Strike(Node collider, float damage, bool heavy, Node source = null)
    {
        var b = FindBreakable(collider);
        if (b == null || b.Broken) return false;
        b.Strike(damage, heavy, source);
        return true;
    }

    public static Breakable FindBreakable(Node n)
    {
        for (var at = n; at != null; at = at.GetParent())
        {
            foreach (var c in at.GetChildren()) if (c is Breakable b) return b;
            if (at is Breakable self) return self;
        }
        return null;
    }

    /// <summary>An explosion: throws bodies out, hurts the living, breaks brittle things, puts out small fires, shatters
    /// ice and sets off crystals in reach (which chain).</summary>
    public static int Blast(Vector3 at, float radius, float strength, Node source = null)
    {
        Wire();
        int n = Grid.Apply(at, Stimulus.Blast, strength, radius, default, source);
        foreach (var b in Breakable.All.ToArray())
        {
            if (b.Broken || !b.IsInsideTree()) continue;
            float d = b.DistanceTo(at);
            if (d > radius) continue;
            b.Receive(Stimulus.Blast, strength * (1f - 0.6f * d / radius), source);
            n++;
        }
        foreach (var h in StatusHost.All.ToArray())
        {
            if (!GodotObject.IsInstanceValid(h) || h.Body == null || !h.Body.IsInsideTree()) continue;
            var off = h.Body.GlobalPosition + Vector3.Up * 0.8f - at;
            float d = off.Length();
            if (d > radius) continue;
            float fall = 1f - d / radius;
            if (h.Has(StatusIds.Burn)) FieldChemistry.Douse(h);
            HealthComponent.FindOn(h.Body)?.Damage(ElementTuning.CrystalBlastDamage * strength * fall, source, DamageKind.Force);
            var push = (off with { Y = Mathf.Max(off.Y, 0.4f) }).Normalized() * 9f * strength * fall;
            if (h.Body is IKnockbackable kb) kb.ApplyKnockback(push);
            else if (h.Body is RigidBody3D rb) rb.ApplyCentralImpulse(push * rb.Mass);
            n++;
        }
        ElementView.Instance?.Flash(at, radius);
        return n;
    }

    /// <summary>Live metal touches bodies and ground: everything inside the box is charged.</summary>
    internal static void ShockTouching(Aabb box, float strength, Node source)
    {
        var c = box.GetCenter();
        Grid.Apply(new Vector3(c.X, box.Position.Y, c.Z), Stimulus.Shock, strength, Mathf.Max(box.Size.X, box.Size.Z) * 0.5f, default, source);
        foreach (var h in StatusHost.All.ToArray())
        {
            if (!GodotObject.IsInstanceValid(h) || h.Body == null || !h.Body.IsInsideTree() || !Remiris.Field.FriendlyFire.Hurts(h)) continue;
            if (!box.Grow(0.4f).HasPoint(h.Body.GlobalPosition + Vector3.Up * 0.5f)) continue;
            ShockBody(h, strength, source);
        }
    }

    static void ShockBody(StatusHost h, float strength, Node source)
    {
        StatusRules.Apply(h, StatusIds.Charged, 1);
        if (h.Living) h.EnsureStun(0.6f);
        HealthComponent.FindOn(h.Body)?.Damage(6f * Mathf.Max(0.5f, strength), source, DamageKind.Shock);
        ChainFrom(h, strength, source);
    }

    // ------------------------------------------------------------------ lightning refinement (12/04)
    /// <summary>Arcs made by <see cref="ShockChain"/> (all time).</summary>
    public static int Arcs { get; private set; }
    static bool _chaining;

    static bool Conducts(StatusHost h) => h.Has(StatusIds.Wet) || h.Material == MaterialKind.Metal
        || Grid.At(h.Body.GlobalPosition) is { IsWet: true } || Grid.At(h.Body.GlobalPosition + Vector3.Down) is { IsWet: true };

    static void ChainFrom(StatusHost h, float strength, Node source)
    {
        if (_chaining || !Conducts(h)) return;
        ShockChain(h, strength, source);
    }

    /// <summary>A shock on a wet (or metal-clad) body arcs on to every other wet or metal-clad body within
    /// ElementTuning.ArcReach of it, link by link, up to ArcLinks links, losing a fifth of its strength each link. Dry
    /// bodies stop it. Allies of the source are skipped. Returns the bodies it reached (the combat thread can call this
    /// for a Volt hit on a wet foe).</summary>
    public static List<StatusHost> ShockChain(StatusHost first, float strength, Node source)
    {
        var hit = new List<StatusHost>();
        if (first == null || _chaining) return hit;
        _chaining = true;
        try
        {
            var seen = new HashSet<StatusHost> { first };
            var front = new List<(StatusHost h, float s)> { (first, strength) };
            for (int link = 0; link < ElementTuning.ArcLinks && front.Count > 0; link++)
            {
                var next = new List<(StatusHost, float)>();
                foreach (var (from, s) in front)
                {
                    float ns = s * 0.8f;
                    if (ns < 0.3f) continue;
                    foreach (var o in StatusHost.All.ToArray())
                    {
                        if (seen.Contains(o) || !GodotObject.IsInstanceValid(o) || o.Body == null || !o.Body.IsInsideTree() || !Remiris.Field.FriendlyFire.Hurts(o)) continue;
                        if (o.Body.GlobalPosition.DistanceTo(from.Body.GlobalPosition) > ElementTuning.ArcReach || !Conducts(o)) continue;
                        seen.Add(o);
                        ShockBody(o, ns, source);
                        Arcs++;
                        ArcLevel = ns;
                        Emit(new ElementEvent(ElementEventKind.Electrify, (o.Body.GlobalPosition + from.Body.GlobalPosition) * 0.5f + Vector3.Up, 1, source, o));
                        hit.Add(o);
                        next.Add((o, ns));
                    }
                }
                front = next;
            }
        }
        finally { _chaining = false; }
        return hit;
    }

    // ------------------------------------------------------------------ structure refinement (12/04)
    /// <summary>A heavy body charging into structures (the Hulk's rampage, a stampede, a boulder): every piece within
    /// <paramref name="reach"/> of the point a metre ahead takes a heavy hit of <paramref name="force"/> (by material:
    /// timber splinters, stone cracks first and then gives, metal shrugs it off unless brittle). Returns the pieces hit.</summary>
    public static int Ram(Vector3 at, Vector3 dir, float force, Node source = null, float reach = 1.6f)
    {
        dir.Y = 0f;
        if (dir.LengthSquared() < 0.0001f) return 0;
        var p = at + dir.Normalized() * 0.9f + Vector3.Up * 0.9f;
        int n = 0;
        foreach (var b in Breakable.All.ToArray())
        {
            if (b.Broken || !GodotObject.IsInstanceValid(b) || !b.IsInsideTree() || b.DistanceTo(p) > reach) continue;
            b.Strike(force, true, source);
            n++;
        }
        if (n > 0) Rams++;
        return n;
    }
    public static int Rams { get; private set; }
    public static int FireDrops { get; private set; }
    /// <summary>The level (strength) of the shock behind the last body-to-body arc event (the arc effect's colour).</summary>
    public static float ArcLevel { get; private set; } = 1f;

    /// <summary>Real-level refinement (12/04): a burning piece up off the ground (an awning, a loft, a nest) that
    /// burns through or falls drops its fire: dry ground under its footprint catches. Returns the cells lit.</summary>
    public static int DropFire(Aabb box, Node source = null)
    {
        if (Grid.Count == 0) return 0;
        var c0 = box.GetCenter();
        float r = Mathf.Max(box.Size.X, box.Size.Z) * 0.5f;
        var foot = new Rect2(box.Position.X, box.Position.Z, box.Size.X, box.Size.Z).Grow(0.3f);
        int n = 0;
        foreach (var c in Grid.In(new Vector3(c0.X, box.Position.Y - 2f, c0.Z), r))
        {
            if (c.Top > box.Position.Y - 0.5f || !foot.HasPoint(new Vector2(c.Center.X, c.Center.Z))) continue;   // only what lies below a raised piece
            if (c.Burning || c.IsWet || !Stimuli.Flammable(c.Now)) continue;
            if (Grid.Ignite(c, source)) n++;
        }
        if (n > 0) FireDrops++;
        return n;
    }
    public static int Crushes { get; private set; }

    public static float Density(StructMat m) => m switch
    {
        StructMat.Stone or StructMat.Ancient => 2.4f, StructMat.Metal => 3f, StructMat.Ice => 0.9f, StructMat.Timber => 0.6f,
        StructMat.Crystal or StructMat.Glass => 1.5f, _ => 0.15f,
    };

    /// <summary>A piece that lost its support falls: it lands on the highest piece under it (which takes its weight as
    /// damage, so a falling tower top can bring down what it lands on) and on anyone standing under it (hurt and knocked
    /// flat for a second).</summary>
    public static void Crush(Aabb box, StructMat mat, Node source)
    {
        float mass = box.Size.X * box.Size.Y * box.Size.Z * Density(mat);
        if (mass < 0.05f) return;
        float bottom = box.Position.Y;
        var foot = new Rect2(box.Position.X, box.Position.Z, box.Size.X, box.Size.Z);
        Breakable under = null; float top = float.MinValue;
        foreach (var b in Breakable.All)
        {
            if (b.Broken || !GodotObject.IsInstanceValid(b) || !b.IsInsideTree()) continue;
            var bb = b.Bounds();
            if (!foot.Intersects(new Rect2(bb.Position.X, bb.Position.Z, bb.Size.X, bb.Size.Z))) continue;
            float t = bb.End.Y;
            if (t > bottom + 0.25f || t < bottom - 8f) continue;
            if (t > top) { top = t; under = b; }
        }
        Crushes++;
        if (under != null) under.Damage(ElementTuning.CrushDamage * mass, source);
        float floor = under != null ? top : bottom - 8f;
        foreach (var h in StatusHost.All.ToArray())
        {
            if (!GodotObject.IsInstanceValid(h) || h.Body == null || !h.Body.IsInsideTree()) continue;
            var q = h.Body.GlobalPosition;
            if (!foot.Grow(0.3f).HasPoint(new Vector2(q.X, q.Z)) || q.Y > bottom + 0.3f || q.Y < floor - 0.5f) continue;
            HealthComponent.FindOn(h.Body)?.Damage(Mathf.Min(30f, 8f * mass), source);
            if (h.Living) h.EnsureStun(1f);
        }
        Emit(new ElementEvent(ElementEventKind.Crush, new Vector3(box.GetCenter().X, floor, box.GetCenter().Z), 1, source, under));
    }

    // ------------------------------------------------------------------ time
    public static void Step(float dt)
    {
        Wire();
        Grid.Raining = _manualRain || Remiris.Field.WeatherHooks.Raining;
        ElementLedger.Advance(dt);
        Climate();
        long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
        Grid.Step(dt);
        ElementSea.Step(dt);   // tides and spray
        ElementCombos.Advance(dt);
        long t1 = System.Diagnostics.Stopwatch.GetTimestamp();
        foreach (var b in Breakable.All.ToArray())
            if (GodotObject.IsInstanceValid(b) && b.IsInsideTree() && !(Grid.TimeStopped && HeldPieces.Contains(b))) b.Tick(dt, Grid);
        long t2 = System.Diagnostics.Stopwatch.GetTimestamp();
        _turnTaken = Grid.Ticked;
        _hostT += dt;
        if (_hostT >= ElementTuning.HostTick && !ShareFrame(_hostT, ElementTuning.HostTick, dt)) { _hostT = 0f; Bodies(); }
        ElementSense.Tick(dt);
        ElementSmoke.Tick(dt, Grid);
        long t3 = System.Diagnostics.Stopwatch.GetTimestamp();
        double ms = 1000.0 / System.Diagnostics.Stopwatch.Frequency;
        LastGridMs = (t1 - t0) * ms; LastPiecesMs = (t2 - t1) * ms; LastBodiesMs = (t3 - t2) * ms;
    }

    /// <summary>12/30 CPU pass, 12/31 one at a time: the slow passes (bodies, the fire scan, smoke) come due together and on
    /// the ground's own frames. True when one that is due should wait for a quiet frame; one that goes ahead takes the frame,
    /// so the next waits its turn. Nobody waits longer than one ground tick, and long steps (tests, catch-up) never wait.</summary>
    internal static bool ShareFrame(float waited, float period, float dt)
    {
        if (dt >= ElementTuning.StepSeconds * 0.4f) return false;
        if (_turnTaken && waited < period + ElementTuning.StepSeconds + dt) return true;
        _turnTaken = true;
        return false;
    }
    static bool _turnTaken;

    /// <summary>Where the last Step's time went (the CPU bench and the debug overlay read these).</summary>
    public static double LastGridMs, LastPiecesMs, LastBodiesMs;
    /// <summary>Time spent in the listeners of element events (audio, effects, notebook, arenas) since last cleared.</summary>
    public static double ListenMs;
    /// <summary>Bench only: time per listener (type.method), when not null.</summary>
    public static Dictionary<string, double> ProfileListeners;
    public static int ListenEvents;

    /// <summary>Weather and time of day on the ground, while the campaign's weather runs (Weather.Active); neutral
    /// otherwise, so labyrinths, the sandbox and tests are unaffected. PROTOTYPE numbers:
    /// night: dew (fuel catches at 0.7), slow drying, ice lasts 1.4x; dawn in between; day: dry (1.15), fast drying, ice 0.8x;
    /// fog damps fire; wind blows from a direction fixed per day and weather block (light when clear, strong in a storm).</summary>
    public static bool ClimateOn = true;
    static void Climate()
    {
        if (!ClimateOn) return;   // tests and tools set the grid's climate by hand
        if (!Weather.Active) { Grid.CatchScale = Grid.DryScale = Grid.IceScale = 1f; Grid.Wind = Vector2.Zero; Grid.ColdEverywhere = false; return; }
        var now = Weather.Now; float k = Weather.Intensity;
        (Grid.CatchScale, Grid.DryScale, Grid.IceScale) = ClimateFor(CityClock.Part, now, k);
        if (Remiris.World.Climate.SpellAt(CityClock.Day) == Spell.Dry) Grid.CatchScale *= Constants.SpellDryCatch;   // v9 weather: a dry spell's tinder
        var (dc, dd) = ElementClimate.DroughtFor(CityClock.Day);   // drought builds day by day; a wet spell leaves it damp (OPTION 12/04)
        Grid.CatchScale *= dc; Grid.DryScale *= dd;
        Grid.Wind = WindAt(CityClock.Day, CityClock.Hour, now) * (now == WeatherKind.Clear ? 1f : Mathf.Lerp(0.5f, 1f, k));
        Grid.ColdEverywhere = Remiris.World.Climate.IsIcy(now) && k > 0.2f;   // v9 weather: snow makes every outdoor cell cold country
    }

    /// <summary>(catch, dry, ice) for a part of the day and a weather.</summary>
    public static (float catchScale, float dry, float ice) ClimateFor(DayPart part, WeatherKind w, float intensity = 1f)
    {
        var r = part switch
        {
            DayPart.Night => (0.7f, 0.5f, 1.4f),
            DayPart.Dawn => (0.8f, 0.8f, 1.2f),
            DayPart.Day => (1.15f, 1.5f, 0.8f),
            _ => (1f, 1f, 1f),
        };
        // v9 weather (12/04): the variants act as their family, weaker (mist a light fog, flurry a light snow, heavy snow a
        // calm blizzard, sleet an icy rain, a gale a clear sky)
        float k = Mathf.Clamp(intensity * Remiris.World.Climate.Weight(w), 0f, 1f);
        w = Remiris.World.Climate.Base(w);
        if (w == WeatherKind.Fog) { r.Item1 *= Mathf.Lerp(1f, 0.8f, Mathf.Max(k, 0.5f)); r.Item2 *= Mathf.Lerp(1f, 0.5f, Mathf.Max(k, 0.5f)); }
        // v9 weather (12/04, PROTOTYPE): snow damps fuel and keeps ice; a blizzard more so; heat dries and kindles
        if (w == WeatherKind.Snow) { r.Item1 *= Mathf.Lerp(1f, 0.6f, k); r.Item2 *= Mathf.Lerp(1f, 0.4f, k); r.Item3 *= Mathf.Lerp(1f, 1.5f, k); }
        if (w == WeatherKind.Blizzard) { r.Item1 *= Mathf.Lerp(1f, 0.45f, k); r.Item2 *= Mathf.Lerp(1f, 0.25f, k); r.Item3 *= Mathf.Lerp(1f, 2f, k); }
        if (w == WeatherKind.Heat) { r.Item1 *= Mathf.Lerp(1f, 1.4f, k); r.Item2 *= Mathf.Lerp(1f, 1.6f, k); r.Item3 *= Mathf.Lerp(1f, 0.6f, k); }
        return r;
    }

    /// <summary>The wind for a day and weather block: same every time, like the weather itself.</summary>
    public static Vector2 WindAt(int day, float hour, WeatherKind w)
    {
        int block = (int)(hour / Constants.WeatherBlockHours);
        uint h = (uint)(day * 4099 + block * 92821 + 777);
        h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
        float ang = h % 360 * Mathf.Pi / 180f;
        float strength = w switch { WeatherKind.Gale => Constants.WeatherGaleWind, WeatherKind.HeavySnow => 0.5f, WeatherKind.Sleet => 0.6f, WeatherKind.Mist => 0.05f, WeatherKind.Flurry => 0.3f, WeatherKind.Storm or WeatherKind.Blizzard => 1f, WeatherKind.Rain => 0.5f, WeatherKind.Snow => 0.35f, WeatherKind.Heat => 0.45f, WeatherKind.Fog => 0.1f, _ => 0.3f };
        return new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * strength;
    }

    /// <summary>The ground acts on every body standing in it, and burning bodies act on the ground.</summary>
    public static void Bodies()
    {
        if (Grid.Count == 0 && Grid.Regions == 0) return;
        foreach (var h in StatusHost.All.ToArray())
        {
            if (!GodotObject.IsInstanceValid(h) || h.Body == null || !h.Body.IsInsideTree()) continue;
            // outside time only the players and whoever is in group "outside_time" (the Celestial) feel the ground
            if (Grid.TimeStopped && !h.Body.IsInGroup("player") && !h.Body.IsInGroup("outside_time")) continue;
            // bodies whose origin is their middle (props, statues, CSG hosts) are looked up a metre lower too
            var c = Grid.At(h.Body.GlobalPosition) ?? Grid.At(h.Body.GlobalPosition + Vector3.Down);
            if (c == null) continue;
            if (c.Burning && Remiris.Field.FriendlyFire.Hurts(h) && !h.Body.IsInGroup("fire_walker")) h.Apply(StatusIds.HeatWrite, 1);
            else if (c.Now == Surface.Metal && c.Heat >= ElementTuning.HotPlate && !h.Body.IsInGroup("fire_walker")) h.Apply(StatusIds.HeatWrite, 1);   // a red-hot iron floor burns feet   // v9 combat: a fire-born boss walks its own fire
            if (c.Charge > 0f && (c.Now is Surface.Water or Surface.Metal || c.Wet > 0f) && Remiris.Field.FriendlyFire.Hurts(h)) ShockBody(h, 1f, null);
            // water that freezes round someone wading in it locks them in place (Thralls, statues, a Keeper)
            if (c.Now == Surface.Ice && c.FreshIce > 0f && c.Base == Surface.Water && Remiris.Field.FriendlyFire.Hurts(h) && !h.Has(StatusIds.Frozen))
            { h.SetTimed(StatusIds.Frozen, 1, ElementTuning.IceLockSeconds); Emit(new ElementEvent(ElementEventKind.Freeze, h.Body.GlobalPosition, 1, null, h)); }
            if (c.Now == Surface.Sludge && !h.Has(StatusIds.Oil)) h.SetTimed(StatusIds.Oil, 1, ElementTuning.WetSeconds * 0.5f);
            if (c.Now == Surface.Water)
            {
                if (h.Has(StatusIds.Burn)) FieldChemistry.Douse(h);
                else if (!h.Has(StatusIds.Wet)) h.SetTimed(StatusIds.Wet, 1, ElementTuning.WetSeconds);
            }
            // ice refinement (12/04): pond ice that shatters or thaws under someone drops them into the water
            if (c.Now == Surface.Ice && c.Base == Surface.Water) _onIce.Add(h);
            else if (_onIce.Remove(h) && c.Now == Surface.Water)
            {
                Plunges++;
                if (!h.Has(StatusIds.Wet)) h.SetTimed(StatusIds.Wet, 1, ElementTuning.WetSeconds);
                if (h.Living) h.EnsureStun(0.8f);
                Emit(new ElementEvent(ElementEventKind.Douse, h.Body.GlobalPosition, 1, null, h));
            }
            // fire refinement (12/04): standing beside a fire dries a wet body, warms off a chill and thaws a frozen one
            if (Grid.BurningCount > 0 && !c.Burning && (h.Has(StatusIds.Wet) || h.Has(StatusIds.Chilled) || h.Has(StatusIds.Frozen)) && NearFire(h.Body.GlobalPosition))
            {
                if (h.Has(StatusIds.Frozen)) { h.Remove(StatusIds.Frozen); Emit(new ElementEvent(ElementEventKind.Thaw, h.Body.GlobalPosition, 1, null, h)); }
                if (h.Has(StatusIds.Chilled)) h.Remove(StatusIds.Chilled);
                if (h.Has(StatusIds.Wet)) { h.Remove(StatusIds.Wet); Emit(new ElementEvent(ElementEventKind.Steam, h.Body.GlobalPosition, 1, null, h)); }
            }
            // a burning body (a Thrall on fire, a doused guard who isn't) lights dry fuel it walks through
            if (h.Has(StatusIds.Burn) && Stimuli.Flammable(c.Now) && !c.Burning && !c.IsWet) Grid.Ignite(c, h.Body);
        }
    }

    static readonly HashSet<StatusHost> _onIce = new();
    /// <summary>Bodies dropped into water when the ice under them broke or melted (all time).</summary>
    public static int Plunges { get; private set; }

    static bool NearFire(Vector3 p)
    {
        foreach (var n in Grid.In(p, ElementTuning.WarmReach)) if (n.Burning) return true;
        foreach (var n in Grid.In(p + Vector3.Down, ElementTuning.WarmReach)) if (n.Burning) return true;
        return false;
    }

    // ------------------------------------------------------------------ queries (AI, movement, stealth, audio)
    public static ElementCell CellAt(Vector3 feet) => Grid.At(feet);
    public static bool Burning(Vector3 p) => Grid.At(p) is { Burning: true };
    public static bool Electrified(Vector3 p) => Grid.At(p) is { Charge: > 0f } c && (c.Now is Surface.Water or Surface.Metal || c.Wet > 0f);
    public static bool Slippery(Vector3 p) => Grid.At(p) is { Now: Surface.Ice };
    public static bool InSteam(Vector3 p) => Grid.At(p) is { Steam: > 0f };
    /// <summary>Somewhere a thinking enemy would not step: fire or live water. Thralls are mindless and walk in anyway.</summary>
    public static bool Hazard(Vector3 p) => Burning(p) || Electrified(p);
    /// <summary>Ground grip multiplier: ice is slick.</summary>
    public static float GripAt(Vector3 feet) => Slippery(feet) ? ElementTuning.IceAccelMult : 1f;

    /// <summary>Upward acceleration from fire below (a glide can ride it). 0 when no fire is under the point.</summary>
    public static float UpdraftAt(Vector3 p)
    {
        if (Grid.BurningCount <= 0) return 0f;
        float best = 0f;
        for (float down = 0f; down <= ElementTuning.UpdraftHeight; down += 1.5f)
        {
            var c = Grid.At(p - Vector3.Up * down);
            if (c is { Burning: true }) { best = ElementTuning.UpdraftAccel * (1f - down / (ElementTuning.UpdraftHeight + 1f)); break; }
        }
        return best;
    }

    /// <summary>The King's Restoration: the ground and every structure whole again.</summary>
    public static void RestoreAll()
    {
        Grid.RestoreAll();
        foreach (var b in Breakable.All.ToArray()) if (GodotObject.IsInstanceValid(b)) b.Restore();
        ElementLedger.RestoredAll();
        ElementView.Instance?.ClearDebris();
    }

    // ------------------------------------------------------------------ debris
    public static void SpawnDebris(Breakable b, Aabb box, bool burning)
    {
        var parent = (b.GetParent() as Node3D)?.GetParent();
        if (parent == null || !parent.IsInsideTree()) return;
        ElementView.Instance?.Debris(parent, box, b.Mat, burning);
    }
}
