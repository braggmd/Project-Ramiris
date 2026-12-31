using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Field;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Story;
using Remiris.Systems;
using Remiris.World;

namespace Remiris.Levels;

/// <summary>[DRAFT - Claude] 12/30. The watch after the curfew bell, in the districts that have one (Systems/NightRules holds
/// the rules and every line). Two guards walk each high street out and back with one lantern. What they do, always the same way:
///   See     by the lantern and by whatever light the player stands in. Lantern out: five steps and no more. They don't look up
///           (until they have learnt to). Hiding, smoke, walls and a crouch in the dark work as on any foe.
///   Stop    someone out late: "Stand where you are", a walk over, and a warning, a fine or a nod. Nobody is struck for being
///           out. Break their sight for <see cref="Constants.NightLoseSeconds"/> s and they have lost you.
///   Lamps   a watch that has learnt the lantern trick carries two and lights one from the other in a few seconds. Both out: they stand
///           back to back and listen until a new light is struck.
///   Noise   one goes to look, the other waits. A bell rung brings them all to that bell.
///   Fight   only someone who strikes one, or with a warrant of two or more (the same guards as StreetDangers' posts).
/// A patrol is a point walking its street until the player is near, then it has bodies. Lives under StreetDangers.</summary>
public partial class NightWatch : Node3D
{
    public static NightWatch Instance { get; private set; }
    public enum Doing { Round, Stopping, Looking, ToBell, Waiting }   // Waiting: every lantern out and they have learnt that trick, so they stand back to back and listen
    public sealed class Guard { public EnemyAI E; public OmniLight3D Lamp; public MeshInstance3D Case; public float Out; public bool Lit => Lamp != null && Out <= 0f; }
    public sealed class Patrol
    {
        public StreetDangers.Post Post;
        public string District = ""; public bool Lane;   // Lane: a round through a side street, with no bells
        public List<Vector3> Path, Round = new();
        public float Len, At; public bool Back;
        public readonly List<Guard> Guards = new();
        public Doing Now = Doing.Round;
        public Vector3 Goal, Facing;
        public float Notice, Called, Unseen, SeenAgo = 99f, Look, NoiseWait;
        public bool Sees, Hunted, Steps;   // Steps: it is the player's own feet they turned for
        public int Going;           // who walks to a noise
        public int Empty; public int EmptyNight = -99;
        public IEnumerable<Guard> Up => Guards.Where(g => NightWatch.Up(g.E));
        public bool Dark => !Guards.Any(g => g.Lit && NightWatch.Up(g.E));
    }
    public sealed class Bell { public string District = ""; public int Index; public Vector3 At; public Node3D Root, Rope; public float Swing; public Vector3 Heap; public readonly List<RockPickup> Stones = new(); public int StonesNight = -99; }

    public readonly List<Patrol> Patrols = new();
    public readonly List<Bell> Bells = new();
    public StreetDangers Streets;
    /// <summary>Tests: the hub of the story need not be open.</summary>
    public bool Always = DemoArg;
    public int Stops { get; private set; }
    public int Lost { get; private set; }
    public int Rings { get; private set; }
    public string LastSaid { get; private set; } = "";
    public NightRules.Stop? LastStop { get; private set; }
    public static IEnumerable<StreetDangers.Post> Posts => Instance != null && IsInstanceValid(Instance) ? Instance.Patrols.Select(p => p.Post) : Array.Empty<StreetDangers.Post>();

    PlayerController P => Streets.P;
    RegionKit Kit => Streets.Kit;
    float _look, _letBe, _slow, _age; bool _laid, _was, _first = true, _swung;

    internal static bool Up(EnemyAI e) => e != null && IsInstanceValid(e) && !e.IsQueuedForDeletion() && !e.Health.IsDead;
    static Vector3 Flat(Vector3 v) => new(v.X, 0f, v.Z);

    public static NightWatch Attach(StreetDangers s)
    {
        var w = new NightWatch { Name = "NightWatch", Streets = s };
        s.AddChild(w);
        return w;
    }

    public override void _EnterTree() { Instance = this; WorldNoise.Emitted += Heard; ElementWorld.Touched += Touched; }
    public override void _ExitTree() { if (Instance == this) Instance = null; WorldNoise.Emitted -= Heard; ElementWorld.Touched -= Touched; }

    // ------------------------------------------------------------------ laying it out
    void Lay()
    {
        NightRules.Walked("");
        int n = 0;
        foreach (var (d, lane) in NightRules.Districts.Select(x => (x, false)).Concat(NightRules.Districts.Select(x => (x, true))).ToList())   // the high streets first, then a lane in each
        {
            if ((lane ? Kit.Lanes?.WatchWay(d) : Kit.WatchPath(d)) is not { Count: > 1 } path) continue;
            float len = RegionKit.PathLength(path);
            var p = new Patrol { District = d, Lane = lane, Path = path, Len = len, At = len * (0.3f + 0.17f * n++ % 1f), Post = new StreetDangers.Post { Id = "night_" + d + (lane ? "_lane" : ""), District = d, Watch = true, Placed = true } };
            const float step = 9f, side = 1.2f;
            for (float t = 5f; t < len - 5f; t += step) p.Round.Add(RegionKit.PathPoint(path, t, side));
            if (d != "lumen_ring" || lane) for (float t = len - 5f; t > 5f; t -= step) p.Round.Add(RegionKit.PathPoint(path, t, -side));   // the Ring's walk is a circle
            for (int i = 0; i < p.Round.Count; i++)   // something stands there: the other side of the way, or its middle
                if (Campaign.StreetBlocked(p.Round[i] + Vector3.Up * 0.1f, 0.5f))
                    foreach (float o in new[] { -side, 0f, 2.6f, -2.6f, 5f, -5f, 8f, -8f, 11f, -11f })
                    {
                        float t = 5f + step * (i * step + 5f < len - 5f ? i : 0); if ((d != "lumen_ring" || lane) && i * step + 5f >= len - 5f) break;
                        var q = RegionKit.PathPoint(path, t, o);
                        if (Campaign.StreetBlocked(q + Vector3.Up * 0.1f, 0.5f)) continue;
                        p.Round[i] = q; break;
                    }
            Patrols.Add(p); if (lane) continue;
            for (int i = 0; 24f + i * Constants.NightBellStep < len - 8f; i++)
            {
                float t = 24f + i * Constants.NightBellStep;
                if (BellSpot(path, t, d == "lumen_ring" ? 4.6f : 7.6f) is { } at) Bells.Add(HangBell(d, i, at, RegionKit.PathPoint(path, t)));
            }
        }
    }

    /// <summary>A clear spot at the side of the way, a little on or on the other side if something stands there.</summary>
    static Vector3? BellSpot(List<Vector3> path, float t, float side)
    {
        for (int i = 0; i < 12; i++)
        {
            var at = RegionKit.PathPoint(path, t + i / 2 * 3f, i % 2 == 0 ? side : -side);
            if (!Campaign.StreetBlocked(at + Vector3.Up * 0.1f, 0.7f)) return at;
        }
        return null;
    }

    static StandardMaterial3D _wood, _bronze, _rope, _glass, _earth, _sett;
    static MultiMesh _setts;
    Bell HangBell(string d, int i, Vector3 at, Vector3 street)
    {
        _wood ??= new StandardMaterial3D { AlbedoColor = new Color("#4B3A2A"), Roughness = 0.9f };
        _bronze ??= new StandardMaterial3D { AlbedoColor = new Color("#9A7436"), Metallic = 0.6f, Roughness = 0.4f };
        _rope ??= new StandardMaterial3D { AlbedoColor = new Color("#B8A67E"), Roughness = 1f };
        var root = new Node3D { Name = $"Bell_{d}_{i}" };
        root.AddToGroup("no_batch");
        AddChild(root);
        root.GlobalPosition = at;
        var to = Flat(street - at);
        root.GlobalRotation = new Vector3(0f, Mathf.Atan2(to.X, to.Z), 0f);   // its arm reaches over the street
        void Part(Node3D on, Mesh m, Vector3 p, Material mat) => on.AddChild(new MeshInstance3D { Mesh = m, Position = p, MaterialOverride = mat, VisibilityRangeEnd = 120f, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        Part(root, new BoxMesh { Size = new Vector3(0.18f, 3.1f, 0.18f) }, new Vector3(0f, 1.55f, 0f), _wood);
        Part(root, new BoxMesh { Size = new Vector3(0.12f, 0.12f, 0.9f) }, new Vector3(0f, 2.95f, 0.4f), _wood);
        var swing = new Node3D { Name = "Swing", Position = new Vector3(0f, 2.88f, 0.7f) };
        root.AddChild(swing);
        Part(swing, new CylinderMesh { TopRadius = 0.09f, BottomRadius = 0.24f, Height = 0.36f, RadialSegments = 10 }, new Vector3(0f, -0.2f, 0f), _bronze);
        var rope = new Node3D { Name = "Rope" };
        swing.AddChild(rope);
        Part(rope, new CylinderMesh { TopRadius = 0.02f, BottomRadius = 0.02f, Height = 1.3f, RadialSegments = 4 }, new Vector3(0f, -1f, 0f), _rope);
        var bell = new Bell { District = d, Index = i, At = at, Root = root, Rope = rope };
        // loose cobbles a few steps along: something to throw, for whoever thinks of it
        var along = to.Normalized().Cross(Vector3.Up);
        foreach (float o in new[] { 4f, -4f, 6f, -6f, 8f, -8f })
        {
            var spot = at + along * o + to.Normalized() * 0.9f;   // on the street side, clear of the bell's post
            if (Campaign.StreetBlocked(spot + Vector3.Up * 0.1f, 0.5f)) continue;
            bell.Heap = Campaign.GroundUnder(spot + Vector3.Up * 2f, 6f);
            Paving(bell.Heap);
            break;
        }
        return bell;
    }

    // ------------------------------------------------------------------ the tick
    public override void _PhysicsProcess(double delta) => Tick((float)delta);

    /// <summary>The city is the player's and the bell has gone. The story's own nights (a talk that fixes the hour) are not curfew.</summary>
    public bool On => NightRules.Curfew && P is { ChildMode: false } && (Always || StoryFlags.Has(Campaign.FlagHubOpen))
                      && !(Campaign.Instance is { } c && IsInstanceValid(c) && c.StoryHourHeld);

    public void Tick(float d)
    {
        if (Streets.P == null || !IsInstanceValid(P) || Kit == null || !IsInstanceValid(Kit)) return;
        if (!_laid) { if ((_age += d) < 0.4f) return; _laid = true; Lay(); }   // the city's bodies are in the physics space first
        bool on = On, busy = Streets.Busy();
        if (on && !_was && !_first) CurfewBell();
        _was = on; _first = false;
        _letBe -= d; _look -= d; _slow -= d;
        if (_demo && on) Demo(P.GlobalPosition);
        bool look = _look <= 0f; if (look) _look = 0.12f;
        var me = P.GlobalPosition;
        foreach (var p in Patrols) PatrolTick(p, d, on, busy, look, me);
        BellTick(d, on, me);
    }

    /// <summary>Dev and pictures: --night-demo sends the nearest street's patrol past the player at once, whatever the story says.</summary>
    static readonly bool DemoArg = OS.GetCmdlineUserArgs().Contains("--night-demo");
    bool _demo = DemoArg; float _demoT;
    void Demo(Vector3 me)
    {
        if ((_demoT += 0.016f) < 2.8f) return;   // --world-at has put the player there by now
        _demo = false;
        var near = Patrols.Select(p => (p, t: Enumerable.Range(0, (int)p.Len).OrderBy(t => Flat(RegionKit.PathPoint(p.Path, t) - me).Length()).First())).OrderBy(x => Flat(RegionKit.PathPoint(x.p.Path, x.t) - me).Length()).First();
        near.p.At = Mathf.Clamp(near.t + 12f, 6f, near.p.Len - 6f); near.p.Back = true;
        StepOut(near.p);
    }

    /// <summary>Test tooling (Debug/NightBot): send a patrol out where its point stands, or take its bodies away.</summary>
    public void DebugStepOut(Patrol p) => StepOut(p);
    public void DebugFree(Patrol p) { Free(p); p.NoiseWait = 0f; p.Empty = 0; _letBe = 0f; }

    void CurfewBell()
    {
        Remiris.Audio.AudioHooks.Play("conduit_ring");
        if (StoryFlags.Has("night.bell_told")) return;
        StoryFlags.Set("night.bell_told"); StoryFlags.Set("night.met");
        P.Post(NightRules.Say("bell"));
    }

    void PatrolTick(Patrol p, float d, bool on, bool busy, bool look, Vector3 me)
    {
        var post = p.Post;
        if (p.Guards.Count == 0)
        {   // a point on its street, walking
            float pace = 2.2f * d;
            if ((p.District == "lumen_ring" && !p.Lane)) p.At = (p.At + pace) % p.Len;
            else { p.At += p.Back ? -pace : pace; if (p.At > p.Len - 5f) { p.At = p.Len - 5f; p.Back = true; } if (p.At < 5f) { p.At = 5f; p.Back = false; } }
            if (!on || busy || !look || post.Beaten == NightRules.Night || (post.Beaten = WorldState.GetInt(BeatenKey(p), -99)) == NightRules.Night) return;
            float far = Flat(RegionKit.PathPoint(p.Path, p.At) - me).Length();
            if (far < Constants.NightWake && far > Constants.NightPopIn && Mathf.Abs(me.Y - p.Path[0].Y) < 60f) StepOut(p);
            return;
        }
        if (!p.Up.Any())
        {   // both down: nobody walks here again tonight, and a dawn gives them back
            post.Beaten = NightRules.Night; WorldState.Set(BeatenKey(p), post.Beaten);
            Free(p); return;
        }
        var lead = p.Up.First();
        float gap = Flat(lead.E.GlobalPosition - me).Length();
        if (gap > Constants.NightForget || (!on && gap > 40f && post.Angry <= 0f)) { Free(p); return; }
        Lanterns(p, d);
        post.Angry = busy ? 0f : Mathf.Max(0f, post.Angry - d);
        p.SeenAgo += d; p.NoiseWait -= d;
        bool fight = !busy && (post.Angry > 0f || LawDriver.Wanted >= 2);
        if (look) p.Sees = !busy && p.Up.Any(g => Sees(p, g, me));
        if (p.Sees) { p.SeenAgo = 0f; if (LawDriver.Wanted > 0) LawDriver.Seen(); }
        foreach (var g in p.Up)
        {
            if (g.E.Blind && fight && (p.Sees || post.Angry > 0f))
            {   // they know who they are after
                g.E.DropErrand(); g.E.Blind = false; p.Hunted = true; p.Now = Doing.Round;
                g.E.Sense.Awareness = 1f; g.E.Sense.LastKnown = me; g.E.Sense.HasLastKnown = true;
            }
            else if (!g.E.Blind && (!fight || p.Hunted && p.SeenAgo > Constants.NightLoseSeconds * 3f && !g.E.Hunting))
            {
                g.E.Blind = true; g.E.Enter(AiState.GiveUp);
                if (p.Hunted && fight) GaveUp(p, me);
                p.Hunted = false;
            }
        }
        if (p.Hunted || busy) { if (busy) { p.Notice = 0f; if (p.Now != Doing.Round) Home(p); } return; }
        if (p.Now == Doing.Round && p.Dark && NightRules.Knows(p.District, "lamp")) StandTogether(p);
        if (look && on && !p.Sees && p.Now is Doing.Round or Doing.Waiting && p.NoiseWait <= 0f && _letBe <= 0f && Mathf.Abs(me.Y - lead.E.GlobalPosition.Y) < Constants.NightRoof && gap <= P.NoiseRadius * Weather.HearMultAt(me) * (p.Now == Doing.Waiting ? Constants.NightListen : 1f))
        {   // feet running up behind them: one turns round to look
            var ear = Nearest(p, me);
            p.NoiseWait = 3f; p.Now = Doing.Looking; p.Look = 1.5f; p.Goal = me; p.Going = p.Guards.IndexOf(ear); p.Steps = true;
            Speak(ear, NightRules.Say("noise"));
        }
        switch (p.Now)
        {
            case Doing.Stopping: StopTick(p, d, me); break;
            case Doing.Looking: LookTick(p, d); break;
            case Doing.Waiting: WaitTick(p, d); break;
            case Doing.ToBell:
                foreach (var g in p.Up) { g.E.ErrandPace = 1f; g.E.RunTo(p.Goal); }
                if (p.Up.Any(g => Flat(g.E.GlobalPosition - p.Goal).Length() < 3f)) { p.Now = Doing.Looking; p.Look = 7f; p.Going = -1; }
                break;
        }
        // out late, or somebody a guard should have a word with
        bool wanted = LawDriver.Wanted == 1;
        if (p.Now == Doing.Stopping || !on || (_letBe > 0f && !wanted)) { p.Notice = 0f; return; }
        if (p.Sees) p.Notice += d / (P.Movement.IsCrouching ? Constants.NightNoticeLow : Constants.NightNoticeSeconds) * (gap < 8f ? 2f : 1f); else p.Notice = Mathf.Max(0f, p.Notice - d * 0.5f);
        if (p.Notice < 1f) return;
        p.Notice = p.Called = 0f; p.Now = Doing.Stopping; p.Goal = me; p.Unseen = 0f;
        Speak(Nearest(p, me), NightRules.Say("seen"));
        StoryFlags.Set("night.met");
    }
    static string BeatenKey(Patrol p) => $"street.{p.Post.Id}.beaten";

    static Guard Nearest(Patrol p, Vector3 at) => p.Up.OrderBy(g => Flat(g.E.GlobalPosition - at).Length()).First();
    static float Walk(EnemyAI e) => e.Def.PatrolSpeed * Constants.NightWalkPace / e.Def.ChaseSpeed;

    void StopTick(Patrol p, float d, Vector3 me)
    {
        p.Called += d;
        if (p.Sees) { p.Goal = me; p.Unseen = 0f; } else p.Unseen += d;
        var g = Nearest(p, p.Goal);
        bool runs = Flat(P.Velocity).Length() > 4.5f;
        int i = 0;
        foreach (var o in p.Up)
        {
            var off = o == g ? Vector3.Zero : new Vector3(Mathf.Cos(i * 2.1f), 0f, Mathf.Sin(i * 2.1f)) * 2.2f; i++;
            o.E.ErrandPace = runs || p.Unseen > 0.5f ? 1f : Walk(o.E);
            o.E.RunTo(p.Goal + off);
        }
        var to = me - g.E.GlobalPosition;
        if (p.Sees && p.Called >= Constants.NightGrace && Flat(to).Length() <= Constants.NightStopReach && Mathf.Abs(to.Y) < 2f) { Halt(p, g); return; }
        if (p.Unseen > Constants.NightLoseSeconds) GaveUp(p, me);
    }

    void Halt(Patrol p, Guard g)
    {
        Stops++;
        Home(p);
        _letBe = Constants.NightLetBe;
        if (LawDriver.Wanted > 0)
        {   // a warrant comes before a curfew
            string said = LawDriver.Caught("The watch"); Purse.PayFines(all: false);
            if (said != "") P.Post(said + ".");
            LawDriver.Say("guard", "caught");
            return;
        }
        var (what, marks) = NightRules.Stopped(p.District);
        LastStop = what;
        Speak(g, NightRules.Say(what switch { NightRules.Stop.Waved => "waved", NightRules.Stop.Warned => "warned", _ => "fined" }, marks), true);
    }

    /// <summary>They have lost the player. What they saw of how is learnt.</summary>
    void GaveUp(Patrol p, Vector3 me)
    {
        Lost++;
        var g = Nearest(p, p.Goal);
        NightRules.Saw(p.District, me.Y - g.E.GlobalPosition.Y > Constants.NightRoof ? "roof" : "slip");
        if (p.Now == Doing.Stopping) NightRules.Ran();
        Speak(g, NightRules.Say("lost"));
        p.Now = Doing.Looking; p.Look = 6f; p.Going = -1;
    }

    /// <summary>Two lanterns gone at once is no wind to a watch that has learnt it: they stop where they are, backs together.</summary>
    void StandTogether(Patrol p)
    {
        p.Now = Doing.Waiting;
        var lead = p.Up.First().E; p.Goal = lead.GlobalPosition; p.Facing = Flat(lead.Forward).Normalized();
        Speak(p.Up.First(), NightRules.Say("lamp_wait"));
    }

    void WaitTick(Patrol p, float d)
    {
        if (!p.Dark) { Home(p); return; }
        int i = 0, n = p.Up.Count();
        foreach (var g in p.Up)
        {   // each looks his own way, round the whole circle
            var way = p.Facing.Rotated(Vector3.Up, Mathf.Tau * i++ / n);
            g.E.ErrandPace = Walk(g.E); g.E.RunTo(p.Goal + way * 0.8f, way);
        }
    }

    void LookTick(Patrol p, float d)
    {
        int i = 0; bool there = false;
        foreach (var g in p.Up)
        {
            bool goes = p.Going < 0 || g == p.Guards[p.Going];
            var at = goes ? p.Goal + new Vector3(Mathf.Cos(i * 2.4f), 0f, Mathf.Sin(i * 2.4f)) * (p.Going < 0 ? 1.8f : 0f) : g.E.GlobalPosition;
            g.E.ErrandPace = Walk(g.E);
            g.E.RunTo(at); i++;
            if (goes && Flat(g.E.GlobalPosition - at).Length() < 2f) there = true;
        }
        p.Look -= there ? d : d * 0.25f;   // they give up on a place they can't get to
        if (p.Look > 0f) return;
        if (p.Going >= 0 && !p.Steps)
        {
            Speak(Nearest(p, p.Goal), NightRules.Say("nothing"));
            if (p.EmptyNight != NightRules.Night) { p.EmptyNight = NightRules.Night; p.Empty = 0; }
            if (++p.Empty >= 2) NightRules.Saw(p.District, "noise");
        }
        Home(p);
    }

    void Home(Patrol p) { p.Now = Doing.Round; p.Unseen = 0f; foreach (var g in p.Up) { g.E.DropErrand(); g.E.ErrandPace = 1f; } }

    // ------------------------------------------------------------------ their eyes
    /// <summary>Does this guard see the player? Their body's own sight (cone, walls, weather, night, crouch), then the rules:
    /// nobody up on a roof unless they have learnt to look or light gives them away, and little without a lantern.</summary>
    bool Sees(Patrol p, Guard g, Vector3 me)
    {
        var e = g.E;
        if (e.Target?.Body == null || e.State is AiState.Stunned or AiState.Staggered) return false;
        if (Flat(me - e.GlobalPosition).Length() > e.Def.SightRange + 2f) return false;
        if (p.Now == Doing.Looking && p.Going >= 0 && !p.Steps && Flat(p.Goal - e.GlobalPosition) is var look && look.Length() > 1f
            && Flat(me - e.GlobalPosition).Length() > e.Def.NearSense && Mathf.RadToDeg(look.AngleTo(Flat(me - e.GlobalPosition))) > Constants.NightNoiseCone) return false;   // a noise has their eyes, both of them
        bool lit = StealthWorld.Lit(me, GetTree());
        if (me.Y - e.GlobalPosition.Y > Constants.NightRoof && !lit && !NightRules.Knows(p.District, "roof")) return false;
        if (!e.Sense.CanSee(e.Def, e, e.Eye, e.Forward, e.Target, out float dist) && !(e.Sense.Blocked is "prone" or "dark" && !p.Dark && ByLantern(e, dist))) return false;
        return !p.Dark || lit || dist <= Constants.NightDarkSight;
    }

    /// <summary>A lit lantern held up: somebody keeping low in the open is made out by it, in front of them and with nothing in between.</summary>
    static bool ByLantern(EnemyAI e, float dist)
    {
        var at = e.Target.SensePoint; var to = at - e.Eye;
        if (dist > Constants.NightLampSight || e.Target.Hidden || StealthWorld.Shrouded(e.Target.Body.GlobalPosition)) return false;
        if (Mathf.RadToDeg(Flat(e.Forward).AngleTo(Flat(to))) > e.Def.SightHalfAngleDeg) return false;
        if (FrostMist.BlocksSight(e.Eye, at) || Detection.MistBlocks(e.Eye, at) || Perception.SightVeil?.Invoke(e.Eye, at) == true) return false;
        using var ray = PhysicsRayQueryParameters3D.Create(e.Eye, at);
        ray.Exclude = new Godot.Collections.Array<Rid> { e.GetRid() };
        var hit = e.GetWorld3D().DirectSpaceState.IntersectRay(ray);
        return hit.Count == 0 || hit["collider"].AsGodotObject() is Node n && (n == e.Target.Body || n.IsInGroup("enemy"));
    }

    /// <summary>Somebody of the watch sees this spot now: a crime done there is told at once (Story/Law).</summary>
    public Guard WhoSees(Vector3 at)
    {
        if (Flat(P.GlobalPosition - at).Length() > 6f) return null;
        foreach (var p in Patrols) foreach (var g in p.Up) if (Sees(p, g, P.GlobalPosition)) return g;
        return null;
    }

    // ------------------------------------------------------------------ bodies
    void StepOut(Patrol p)
    {
        int n = NightRules.Knows(p.District, "slip") ? 3 : 2;
        bool two = NightRules.Knows(p.District, "lamp");
        var here = RegionKit.PathPoint(p.Path, p.At);
        int from = 0; float best = 1e9f;
        for (int i = 0; i < p.Round.Count; i++)
        {
            bool back = (p.District != "lumen_ring" || p.Lane) && i >= p.Round.Count / 2;
            if ((p.District != "lumen_ring" || p.Lane) && back != p.Back) continue;
            float r = Flat(p.Round[i] - here).Length();
            if (r < best) { best = r; from = i; }
        }
        p.Post.At = here;
        for (int i = 0; i < n; i++)
        {
            var dir = Flat(p.Round[(from + 1) % p.Round.Count] - p.Round[from]).Normalized();
            var side = dir.Cross(Vector3.Up);
            var off = i == 0 ? Vector3.Zero : side * (i == 1 ? 1.5f : -1.5f);
            var loop = p.Round.Select(q => q + off).ToList();
            loop = loop.Skip(from + 1).Concat(loop.Take(from + 1)).ToList();   // it starts with the point ahead of it
            var at = p.Round[from] + off - dir * (two && i == 1 ? Constants.NightLampApart : i * 1.6f);   // two lanterns walk far enough apart that one cast can't take both
            var e = Streets.SpawnFoe?.Invoke("cultist", StreetDangers.GuardTag, at, Mathf.Atan2(-dir.X, -dir.Z), loop);
            if (e == null) continue;
            e.SetMeta("kind", StreetDangers.GuardTag);
            e.Target ??= P;
            p.Post.Live.Add(e);
            Streets.MakeGuard(e, p.Post);
            var g = new Guard { E = e };
            if (i == 0 || two && i == 1) Hang(g);
            p.Guards.Add(g);
        }
        p.Now = Doing.Round; p.Notice = p.Unseen = 0f; p.SeenAgo = 99f; p.Hunted = false;
        if (NightRules.News(p.District) is { Length: > 0 } news) P.Post(news);
    }

    void Hang(Guard g)
    {
        _glass ??= new StandardMaterial3D { AlbedoColor = new Color("#FFC36B"), EmissionEnabled = true, Emission = new Color("#FFB347"), EmissionEnergyMultiplier = 2.2f };
        g.Lamp = new OmniLight3D { Name = "Lantern", LightColor = new Color("#FFC27A"), LightEnergy = 1.8f, OmniRange = Constants.NightLampReach, ShadowEnabled = false, Position = new Vector3(-0.45f, 1.25f, -0.35f) };
        g.Lamp.AddToGroup(StealthWorld.LightGroup);
        g.Case = new MeshInstance3D { Name = "LanternCase", Mesh = new BoxMesh { Size = new Vector3(0.16f, 0.24f, 0.16f) }, MaterialOverride = _glass, Position = g.Lamp.Position, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        g.E.AddChild(g.Lamp); g.E.AddChild(g.Case);
    }

    void Free(Patrol p)
    {
        if (p.Up.FirstOrDefault() is { } g)
        {   // the point walks on from where its bodies were
            int i = 0; float best = 1e9f;
            for (int k = 0; k < p.Round.Count; k++) if (Flat(p.Round[k] - g.E.GlobalPosition).Length() is var r && r < best) { best = r; i = k; }
            int half = (p.District == "lumen_ring" && !p.Lane) ? p.Round.Count : p.Round.Count / 2;
            p.Back = i >= half; p.At = Mathf.Clamp(5f + (p.Back ? p.Round.Count - 1 - i : i) * 9f, 5f, p.Len - 5f);
        }
        foreach (var o in p.Guards) if (IsInstanceValid(o.E)) o.E.QueueFree();
        p.Guards.Clear(); p.Post.Live.Clear(); p.Post.Angry = 0f; p.Sees = p.Hunted = false; p.Now = Doing.Round;
    }

    // ------------------------------------------------------------------ lanterns
    void Touched(Vector3 at, Stimulus s, float radius)
    {
        if (s is Stimulus.Shock or Stimulus.Sound or Stimulus.Blast) return;
        foreach (var p in Patrols)
            foreach (var g in p.Guards)
            {
                if (g.Lamp == null || !Up(g.E) || g.Lamp.GlobalPosition.DistanceTo(at) > Constants.NightLampHit + Mathf.Min(radius, 2f)) continue;
                if (s is Stimulus.Heat or Stimulus.Light) { if (g.Out > 0f) g.Out = 0.01f; }
                else if (g.Out <= 0f) Snuff(p, g);
            }
    }

    /// <summary>A lantern goes out. Only a patrol that has just had the player in sight knows it was no wind.</summary>
    public void Snuff(Patrol p, Guard g)
    {
        g.Out = Constants.NightLampOut;
        g.Lamp.Visible = g.Case.Visible = false;
        if (p.SeenAgo < 5f) NightRules.Saw(p.District, "lamp");
        if (NightRules.Knows(p.District, "lamp"))
        {   // the other one's flame lights it again; with both out somebody has to strike a new light
            if (!p.Dark) g.Out = Constants.NightLampShare;
            else foreach (var o in p.Guards) if (o.Lamp != null && Up(o.E)) o.Out = Constants.NightLampStrike;
            if (!p.Dark) { Speak(g, NightRules.Say("lamp_share")); return; }
        }
        Speak(g, NightRules.Say("lamp_out"));
    }

    void Lanterns(Patrol p, float d)
    {
        foreach (var g in p.Guards)
        {
            if (g.Lamp == null || g.Out <= 0f || !Up(g.E)) continue;
            if ((g.Out -= d) > 0f) continue;
            g.Out = 0f; g.Lamp.Visible = g.Case.Visible = true;
            Speak(g, NightRules.Say("lamp_lit"));
        }
    }

    // ------------------------------------------------------------------ noises and bells
    void Heard(WorldNoise.NoiseEvent n)
    {
        if (n.Kind == "bell") return;
        foreach (var p in Patrols)
        {
            if (p.Now is not (Doing.Round or Doing.Waiting) || p.NoiseWait > 0f || p.Hunted || !p.Up.Any() || NightRules.Knows(p.District, "noise")) continue;
            var g = Nearest(p, n.At);
            if (Flat(g.E.GlobalPosition - n.At).Length() > n.Radius * 1.5f || Mathf.Abs(g.E.GlobalPosition.Y - n.At.Y) > 8f) continue;
            p.Steps = false; p.NoiseWait = Constants.NightNoiseGap; p.Now = Doing.Looking; p.Look = Constants.NightNoiseLook; p.Goal = n.At with { Y = g.E.GlobalPosition.Y }; p.Going = p.Guards.IndexOf(g);
            Speak(g, NightRules.Say("noise"));
        }
    }

    public Bell NearestBell(Vector3 at, float reach) =>
        Bells.Where(b => !NightRules.BellCut(b.District, b.Index) && Flat(b.At - at).Length() <= reach).OrderBy(b => Flat(b.At - at).Length()).FirstOrDefault();

    /// <summary>A bell rings: every patrol of the district near enough runs to it.</summary>
    public bool Ring(Bell b)
    {
        if (b == null || NightRules.BellCut(b.District, b.Index)) return false;
        Rings++; b.Swing = 3f;
        Remiris.Audio.AudioHooks.Play("conduit_ring", b.At + Vector3.Up * 2.6f);
        foreach (var p in Patrols)
        {
            if (p.District != b.District || p.Hunted || !p.Up.Any() || Flat(p.Up.First().E.GlobalPosition - b.At).Length() > Constants.NightBellHeard) continue;
            p.Now = Doing.ToBell; p.Goal = b.At;
            Speak(p.Up.First(), NightRules.Say("bell_rung"));
        }
        return true;
    }

    /// <summary>What Use would do at a bell now, or "".</summary>
    public string BellPrompt { get; private set; } = "";
    void BellTick(float d, bool on, Vector3 me)
    {
        foreach (var b in Bells)
        {
            if (b.Swing > 0f) { b.Swing -= d; (b.Rope.GetParent() as Node3D).Rotation = new Vector3(0f, 0f, Mathf.Sin(b.Swing * 14f) * 0.35f * Mathf.Min(1f, b.Swing)); }
            if (_slow <= 0f) { b.Rope.Visible = !NightRules.BellCut(b.District, b.Index); Heap(b, me); }
        }
        if (_slow <= 0f) _slow = 0.5f;
        BellPrompt = "";
        bool swing = P.SwingActive, hit = swing && !_swung; _swung = swing;
        if (!on && Law.Current?.Running == null) return;
        var near = NearestBell(me, Constants.NightBellReach);
        if (near == null || Mathf.Abs(near.At.Y - me.Y) > 2f) return;
        if (hit) { Ring(near); return; }   // a blade on bronze: it rings for whoever strikes it
        if (NightRules.Knows(near.District, "bell")) { BellPrompt = NightRules.Say("chained"); P.Hud?.SetRingPrompt(BellPrompt); return; }
        BellPrompt = $"{Remiris.UI.Keys.Bracket(InputActions.Use)}  Cut the bell rope";
        P.Hud?.SetRingPrompt(BellPrompt);
        if (InputMap.HasAction(InputActions.Use) && Input.IsActionJustPressed(InputActions.Use)) CutNow(near);
    }

    /// <summary>A hole in the paving with the setts stacked in it, so the loose cobbles can be spotted from a street's width away. Two draws, near only.</summary>
    void Paving(Vector3 at)
    {
        _earth ??= new StandardMaterial3D { AlbedoColor = new Color("#3A2F26"), Roughness = 1f };
        _sett ??= new StandardMaterial3D { AlbedoColor = new Color("#6E665C"), Roughness = 0.95f };
        if (_setts == null)
        {
            _setts = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = new BoxMesh { Size = new Vector3(0.3f, 0.17f, 0.2f) }, InstanceCount = 11 };
            for (int i = 0; i < 11; i++)
            {
                int row = i < 6 ? 0 : i < 10 ? 1 : 2, n = row == 0 ? 6 : row == 1 ? 4 : 1, k = row == 0 ? i : row == 1 ? i - 6 : 0;
                float a = k * Mathf.Tau / n + row * 0.5f, far = row == 0 ? 0.36f : row == 1 ? 0.2f : 0f;
                _setts.SetInstanceTransform(i, new Transform3D(Basis.FromEuler(new Vector3(0.12f * Mathf.Sin(i * 5f), a + 0.4f * Mathf.Sin(i * 3f), 0.15f * Mathf.Cos(i * 7f))), new Vector3(Mathf.Cos(a) * far, 0.1f + row * 0.16f, Mathf.Sin(a) * far)));
            }
        }
        var root = new Node3D { Name = "Paving" };
        root.AddToGroup("no_batch");
        AddChild(root); root.GlobalPosition = at;
        root.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.85f, BottomRadius = 0.85f, Height = 0.06f, RadialSegments = 9 }, Position = Vector3.Up * 0.01f, MaterialOverride = _earth, VisibilityRangeEnd = 45f, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        root.AddChild(new MultiMeshInstance3D { Multimesh = _setts, MaterialOverride = _sett, VisibilityRangeEnd = 45f, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
    }

    /// <summary>The cobbles by a bell: there while the player is near, picked up like any loose stone, and back the next night.</summary>
    void Heap(Bell b, Vector3 me)
    {
        if (b.Heap == Vector3.Zero) return;
        bool near = Flat(b.Heap - me).Length() < 40f;
        b.Stones.RemoveAll(s => !IsInstanceValid(s) || s.Taken);
        if (!near) { if (b.Stones.Count > 0) { foreach (var s in b.Stones) s.QueueFree(); b.Stones.Clear(); b.StonesNight = -99; } return; }
        if (b.StonesNight == NightRules.Night) return;
        b.StonesNight = NightRules.Night;
        for (int i = b.Stones.Count; i < Constants.NightStones; i++)
        {
            var s = RockPickup.Make(Vector3.Zero, b.Index * 7 + i);
            AddChild(s); s.GlobalPosition = b.Heap + new Vector3(Mathf.Cos(i * 2.1f), 0f, Mathf.Sin(i * 2.1f)) * 0.7f;   // round the edge of the hole
            b.Stones.Add(s);
        }
    }

    public void CutNow(Bell b)
    {
        if (!NightRules.CutBell(b.District, b.Index)) return;
        b.Rope.Visible = false;
        P.Post(NightRules.Say("cut"));
        if (WhoSees(P.GlobalPosition) == null) return;
        NightRules.Saw(b.District, "bell");
        Law.Current?.Commit("break_prop", b.At);
    }

    void Speak(Guard g, string line, bool tell = false)
    {
        if (line == "" || g == null || !Up(g.E)) return;
        LastSaid = line;
        Remiris.Feedback.DamageNumber.SpawnText(this, g.E.GlobalPosition + Vector3.Up * 2.4f, line, new Color("#E8D9C0"));
        if (tell) P.Post(line);
    }
}
