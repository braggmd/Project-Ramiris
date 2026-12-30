using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Field;
using Remiris.World;

namespace Remiris.AI;

/// <summary>v9 living world r7 (12/04): the open world's stealth layer, on top of the shared Perception (sight
/// cone, hide spots, noise, mist, the weather's sight and hearing, night).
///
/// Light and dark (WorldSight, a multiplier on a foe's sight range on one target):
/// - Shadow: a target inside a Shroud (the Shadow power's darkness volume, FieldZone LuminousShroud) or carrying the
///   Shrouded status is seen only from ShroudSight of the range: close up, or not at all.
/// - Light: at dawn, dusk and night a target standing in light is seen as by day (the night share of the weather's sight
///   is lifted): near a burning fire (LitFireReach), inside a Dawnlight flare, or inside a lit lamp's pool (any
///   OmniLight3D in group "stealth_light", within LampPool of its range). Fog, rain and snow still count.
/// - Spotters see further (SpotterSight): a camp's lookout (meta "spotter"), a Cult adept, a Warden.
///
/// Alert (per place, AlertRadius round where it started):
/// - Wary: a foe searching (a noise, a shout, a body) makes its neighbours wary for WarySeconds: sight builds
///   WaryRate faster.
/// - Searching: a foe that lost the player keeps the place searching for SearchSeconds (SearchRate).
/// - Alarm: a spotter that sees the player winds up an alarm (AlarmDelay: a horn, a howl). Cut down or stunned in that
///   time, no alarm. Sounded: every kin within AlarmRadius comes to where the player was, the place stays alarmed
///   while anyone hunts the player, then searches, then is wary. Mindless thralls only answer a Warden's howl.
/// - The director: an alarm lifts its tension floor (AlarmTension) and the road holds its events (PacingDirector.Road).
/// All numbers PROTOTYPE.</summary>
public static class StealthWorld
{
    public enum Level { Calm, Wary, Searching, Alarm }
    public static float ShroudSight = 0.2f, SpotterSight = 1.25f, LitFireReach = 6f, LampPool = 0.7f;
    public static float AlertRadius = 45f, AlarmRadius = 60f, AlarmDelay = 2.5f, WarySeconds = 120f, SearchSeconds = 40f;
    public static float WaryRate = 1.15f, SearchRate = 1.35f, AlarmTension = 0.3f;
    public const string LightGroup = "stealth_light";

    sealed class Alert { public Vector3 At; public Level L; public float T; public WorldSide Side; }
    static readonly List<Alert> _alerts = new();
    static readonly Dictionary<EnemyAI, float> _horn = new();
    static readonly HashSet<EnemyAI> _hunting = new();
    static readonly List<EnemyAI> _hornKeys = new();
    static bool _installed;

    public static int Alarms { get; private set; }
    public static int AlarmsCut { get; private set; }
    public static int Answered { get; private set; }
    public static int ShroudHides { get; private set; }

    public static void Install()
    {
        if (_installed) return;
        _installed = true;
        Perception.WorldSight = WorldSight;
        Perception.AwareMult = AwareMult;
    }

    /// <summary>The prologue and the festival course run their own tuned stealth (their own light, child mode): this layer
    /// stands aside while one of them owns the light or a player is a child.</summary>
    public static bool Paused
    {
        get
        {
            // 12/29: the campaign lives in the plaza scene with the world built round it, so the plaza alone no longer pauses the
            // layer (it had been off for the whole campaign). The plaza's own lamps then feed Lit() and LightSystem stands aside.
            bool story = StoryLight;
            if (!story && Remiris.Levels.PlazaBoot.Instance is { } pb && GodotObject.IsInstanceValid(pb) && pb.IsInsideTree()) return true;
            if (!(story && LightIsPlazas) && LightOwned()) return true;   // a level's own light (the prologue's LightSystem, the festival course)
            foreach (var a in Remiris.Coop.PlayableRoster.All)
                if (a?.Body is Remiris.Player.PlayerController p && GodotObject.IsInstanceValid(p) && p.ChildMode) return true;
            return false;
        }
    }

    /// <summary>12/29: the grown player's campaign is running: day, night and lamps come from the city's clock. Weather only
    /// starts with Chapter 3, so it is no part of this (asking for it left Chapters 1 and 2 dark at noon).</summary>
    public static bool StoryLight => Remiris.Story.Campaign.Instance is { } c && GodotObject.IsInstanceValid(c) && c.IsInsideTree() && !c.IsQueuedForDeletion() && !ChildNear();
    static bool LightIsPlazas => Perception.LightLevelAt?.Method.DeclaringType == typeof(LightSystem);
    static bool ChildNear()
    {
        foreach (var a in Remiris.Coop.PlayableRoster.All)
            if (a?.Body is Remiris.Player.PlayerController p && GodotObject.IsInstanceValid(p) && p.ChildMode) return true;
        return false;
    }
    /// <summary>StoryLight as of this frame (LightSystem asks for every look).</summary>
    public static bool StoryLightNow
    {
        get
        {
            ulong f = Engine.GetPhysicsFrames();
            if (f != _storyFrame) { _storyFrame = f; _storyLight = StoryLight; }
            return _storyLight;
        }
    }
    static ulong _storyFrame = ulong.MaxValue; static bool _storyLight;

    /// <summary>The prologue's lamps or the festival course own the light hook. v10 polish (AI r11): an owner that is gone (its
    /// scene was freed without its clean-up) hands the hook back, so open-world stealth never stays paused after the opening.</summary>
    static bool LightOwned()
    {
        var f = Perception.LightLevelAt;
        if (f == null || f == Perception.NoLight) return false;
        if (f.Method.DeclaringType is { } t && (t == typeof(Perception) || t.DeclaringType == typeof(Perception))) return false;
        bool alive = f.Target is Node n ? GodotObject.IsInstanceValid(n) && n.IsInsideTree()
                   : f.Method.DeclaringType != typeof(LightSystem) || LightSystem.Active;
        if (alive) return true;
        Perception.LightLevelAt = Perception.NoLight;
        return false;
    }

    public static void Reset() { _alerts.Clear(); _horn.Clear(); _hunting.Clear(); Alarms = AlarmsCut = Answered = ShroudHides = 0; }

    static Vector3 Flat(Vector3 v) => new(v.X, 0f, v.Z);

    // ------------------------------------------------------------------ light and dark
    public static bool Shrouded(Vector3 feet)
    {
        foreach (var z in FieldZone.Active)
            if (GodotObject.IsInstanceValid(z) && z.Kind == FieldZoneKind.LuminousShroud && z.Contains(feet + Vector3.Up)) return true;
        return ElementWorld.InDark(feet);   // world chemistry: a Shadow's pool of dark on the ground hides like a Shroud
    }

    /// <summary>A lamp, a fire or a Dawnlight flare lights this spot.</summary>
    public static bool Lit(Vector3 at, SceneTree tree = null)
    {
        ulong f = Engine.GetProcessFrames();
        if (f == _litFrame && _litAt.DistanceSquaredTo(at) < 0.25f) return _lit;
        _litFrame = f; _litAt = at;
        return _lit = LitNow(at, tree);
    }
    static ulong _litFrame = ulong.MaxValue; static Vector3 _litAt; static bool _lit;

    static bool LitNow(Vector3 at, SceneTree tree)
    {
        foreach (var z in FieldZone.Active)
            if (GodotObject.IsInstanceValid(z) && z.Kind == FieldZoneKind.LuminousFlare && z.Contains(at + Vector3.Up)) return true;
        if (ElementWorld.Grid.BurningCount > 0 && ElementWorld.Grid.In(at, LitFireReach).Any(c => c.Burning)) return true;
        foreach (var b in Breakable.All)   // world chemistry: a burning house, tree or stack lights its yard
            if (b.Burning && GodotObject.IsInstanceValid(b) && b.IsInsideTree() && b.Center.DistanceTo(at) <= LitFireReach + 3f) return true;
        foreach (var l in BreakableLamp.All)   // a field lamp lights its pool until it is doused or shattered
            if (GodotObject.IsInstanceValid(l) && l.IsInsideTree() && l.LitRadius > 0f && !l.Doused && Flat(l.PoolCenter - at).Length() <= l.LitRadius) return true;
        if (LightSystem.StaticLit(at)) return true;   // 12/29: the plaza's fixed lights
        tree ??= Engine.GetMainLoop() as SceneTree;
        if (tree != null)
            foreach (var n in tree.GetNodesInGroup(LightGroup))
                if (n is OmniLight3D l && GodotObject.IsInstanceValid(l) && l.IsVisibleInTree() && l.LightEnergy > 0.05f
                    && l.GlobalPosition.DistanceTo(at) <= l.OmniRange * LampPool) return true;
        return false;
    }

    static float NightShare(DayPart part, int day, float hour) => Mathf.Max(0.05f, Climate.NightSight(part, SkyPath.MoonLight(day, hour)));
    /// <summary>What night leaves of a foe's sight on its target: all of it by a lamp, most of it on a player standing
    /// upright, the moon's share on one who keeps low.</summary>
    static float NightFor(Node3D self, Vector3 feet, float night) => Lit(feet, self?.GetTree()) ? 1f
        : self is EnemyAI { Target.StandsTall: true } ? Mathf.Max(night, Remiris.Shared.Constants.StandingNightSight) : night;

    public static bool IsSpotter(EnemyAI e) => e != null && (e.HasMeta("spotter") || e.Def?.Id == "cult_adept" || Factions.IsWarden(e));

    /// <summary>Perception.WorldSight: the multiplier on this foe's sight range on a target standing at feet.</summary>
    public static float WorldSight(Node3D self, Vector3 feet, StatusHost host)
    {
        if (PausedNow) return 1f;
        float m = 1f;
        if (Shrouded(feet) || host?.Has(StatusIds.Shrouded) == true) { m *= ShroudSight; ShroudHides++; }
        else if (Weather.Active)
        {
            var s = Weather.StateAt(feet);
            if (s.Part is DayPart.Night or DayPart.Dawn or DayPart.Dusk && !s.Shelter)
            {
                float night = NightShare(s.Part, s.Day, s.Hour);   // Perception has it already (Weather.SightMultAt)
                m *= NightFor(self, feet, night) / night;
            }
        }
        else if (Remiris.Levels.WorldHome.Open && !Remiris.Levels.WorldHome.Away && CityClock.Part != DayPart.Day)
            m *= NightFor(self, feet, NightShare(CityClock.Part, CityClock.Day, CityClock.Hour));   // Chapters 1 and 2: no weather yet, but the clock's night holds in the streets
        if (self is EnemyAI e && IsSpotter(e)) m *= SpotterSight;
        return m;
    }

    /// <summary>Perception.AwareMult: how much faster sight builds in a wary or searching place.</summary>
    public static float AwareMult(Node3D self) => PausedNow ? 1f : LevelAt(self.GlobalPosition, self is EnemyAI e ? Factions.Of(e) : null) switch
    {
        Level.Wary => WaryRate,
        Level.Searching or Level.Alarm => SearchRate,
        _ => 1f,
    };

    // ------------------------------------------------------------------ alert
    public static Level LevelAt(Vector3 at, WorldSide? side = null)
    {
        var best = Level.Calm;
        foreach (var a in _alerts)
            if ((side == null || a.Side == side) && Flat(a.At - at).Length() <= AlertRadius && a.L > best) best = a.L;
        return best;
    }

    public static bool AlarmNear(Vector3 at, float reach = 120f) => _alerts.Any(a => a.L >= Level.Searching && Flat(a.At - at).Length() <= reach);

    /// <summary>The director's floor while an alarm is up near the players.</summary>
    public static float Tension(Vector3? lead) => lead is { } at && _alerts.Any(a => a.L == Level.Alarm && Flat(a.At - at).Length() <= 120f) ? AlarmTension : 0f;

    static void Raise(Vector3 at, Level l, float seconds, WorldSide side)
    {
        var a = _alerts.FirstOrDefault(x => x.Side == side && Flat(x.At - at).Length() <= AlertRadius * 0.5f);
        if (a == null) _alerts.Add(a = new Alert { At = at, Side = side });
        if (l >= a.L) { a.L = l; a.T = Mathf.Max(a.T, seconds); }
    }

    /// <summary>Each director frame (PacingDirector.Fight.Tick).</summary>
    public static void Frame(List<EnemyAI> foes, float d)
    {
        _pausedNow = Paused;
        if (_pausedNow) { _horn.Clear(); _hunting.Clear(); return; }
        // the places cool: alarm -> searching -> wary -> calm
        for (int ai = _alerts.Count - 1; ai >= 0; ai--)   // r9 perf: no copy of the list each frame
        {
            var a = _alerts[ai];
            bool held = false;
            if (a.L == Level.Alarm)
                foreach (var e in foes)
                    if (Live(e) && Factions.Of(e) == a.Side && Hunting(e) && Flat(e.GlobalPosition - a.At).Length() <= AlarmRadius) { held = true; break; }
            if (held) { a.T = SearchSeconds; continue; }
            a.T -= d;
            if (a.T > 0f) continue;
            if (a.L == Level.Alarm) { a.L = Level.Searching; a.T = SearchSeconds; }
            else if (a.L == Level.Searching) { a.L = Level.Wary; a.T = WarySeconds; }
            else _alerts.RemoveAt(ai);
        }
        foreach (var e in foes)
        {
            if (!Live(e)) { if (_horn.Remove(e)) AlarmsCut++; continue; }
            bool hunting = Hunting(e) && e.Target?.Body is Remiris.Player.PlayerController;
            bool was = _hunting.Contains(e);
            if (hunting && !was)
            {
                _hunting.Add(e);
                if (IsSpotter(e) && !Staged(e) && !_horn.ContainsKey(e) && LevelAt(e.GlobalPosition, Factions.Of(e)) < Level.Alarm) { _horn[e] = AlarmDelay; AiDecisionLog.Note(e.Def.Id, "alarm wind-up"); }
            }
            else if (!hunting && was)
            {
                _hunting.Remove(e);
                if (Factions.Minded(e) && e.State is AiState.Search or AiState.Suspicious or AiState.GiveUp) Raise(e.GlobalPosition, Level.Searching, SearchSeconds, Factions.Of(e));
            }
            if (!hunting && e.State is AiState.Search && Factions.Minded(e)) Raise(e.GlobalPosition, Level.Wary, WarySeconds, Factions.Of(e));
        }
        if (_horn.Count == 0) { _hunting.RemoveWhere(e => !GodotObject.IsInstanceValid(e)); return; }
        _hornKeys.Clear(); _hornKeys.AddRange(_horn.Keys);
        foreach (var e in _hornKeys)
        {
            float t = _horn[e];
            if (!Live(e) || e.State is AiState.Stunned or AiState.Staggered || e.SlackT > 0f) { _horn.Remove(e); AlarmsCut++; continue; }   // cut down mid-horn
            _horn[e] = t - d;
            if (t - d > 0f) continue;
            _horn.Remove(e);
            Sound(e, foes);
        }
        _hunting.RemoveWhere(e => !GodotObject.IsInstanceValid(e));
    }

    /// <summary>r9: a foe set into a fight already declared (an encounter wave, a captain, a boss, a priest's summons) has no
    /// alarm to raise: everyone there already knows.</summary>
    public static bool Staged(EnemyAI e) => e.HasMeta("kind") || e.HasMeta("boss") || e.Tag is "summoned" or "captain" || e.GetNodeOrNull("BossRunner") != null;

    static bool _pausedNow;
    static bool PausedNow => _pausedNow;

    static bool Live(EnemyAI e) => GodotObject.IsInstanceValid(e) && e.IsInsideTree() && e.Health != null && !e.Health.IsDead && !e.Dormant;
    static bool Hunting(EnemyAI e) => e.State is AiState.Chase or AiState.Circle or AiState.Approach or AiState.Windup or AiState.Strike or AiState.Recover;

    /// <summary>The alarm sounds: kin round the spotter come to where the player was.</summary>
    public static void Sound(EnemyAI from, List<EnemyAI> foes)
    {
        var at = from.Sense.HasLastKnown ? from.Sense.LastKnown : from.GlobalPosition;
        Alarms++;
        Raise(from.GlobalPosition, Level.Alarm, SearchSeconds, Factions.Of(from));
        AiDecisionLog.Note(from.Def.Id, "alarm");
        Remiris.Feedback.DamageNumber.SpawnText(from.GetParent() ?? from, from.GlobalPosition + Vector3.Up * (from.Def.Height + 1.9f),
            Factions.IsWarden(from) ? "(a long howl)" : "(a horn sounds)", new Color("#E8B070"));
        foreach (var e in foes)
        {
            if (e == from || !Live(e) || !Factions.Cooperate(from, e) || Flat(e.GlobalPosition - from.GlobalPosition).Length() > AlarmRadius) continue;
            if (!Factions.Minded(e) && !Factions.IsWarden(from)) continue;   // mindless thralls answer only a Warden
            int before = e.CalloutsHeard;
            e.HearCallout(at);
            if (e.CalloutsHeard > before) Answered++;
        }
    }

    public static string Readout(Vector3 at) => $"stealth: {LevelAt(at)} alarms {Alarms} cut {AlarmsCut}";
}
