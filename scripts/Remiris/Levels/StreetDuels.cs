using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Story;
using Remiris.Systems;

namespace Remiris.Levels;

/// <summary>12/30 [DRAFT - Claude]: the raider crews' three named fighters (data/world/street_duels.json). They stand in the
/// open with their crew about them and start nothing.
///   Called out   upright, blade still, Use beside them: a duel. The crew holds, whatever happens to its fighter.
///   Struck first, or the crew struck again and again: everyone fights. (A blade that slips once or twice is only shouted at.) It clears the corner and pays nothing, and no name comes of it.
///   Walked off   past the ring and some: the duel is void and the fighter is whole again.
/// All three beaten in a duel (flag <see cref="Mastered"/>): the crews of the Ring and Warrenrow leave the player alone for
/// good (street_dangers.json "goneWith").</summary>
public partial class StreetDuels : Node3D
{
    public const string DataPath = "res://data/world/street_duels.json", Mastered = "duel.mastered";
    public static StreetDuels Instance { get; private set; }
    public enum Phase { Empty, Waiting, Duel, Brawl, Over }

    public sealed class Lead { public string Style = ""; public float Health = 1f, Speed = 1f, Blow = 1f; }
    public sealed class Site
    {
        public string Id = "", Name = ""; public Vector3 At; public float Ring; public int Crew, Purse;
        public readonly List<Lead> Leads = new();
        public Phase Now = Phase.Empty;
        public readonly List<EnemyAI> Fighters = new(), Watchers = new();
        public int CrewStruck; public ulong StruckAt;
        public bool Won => StoryFlags.Has($"duel.{Id}.won");
        public IEnumerable<EnemyAI> All => Fighters.Concat(Watchers);
    }
    public readonly List<Site> Sites = new();
    public PlayerController P;
    public Vector3 Centre;
    public Func<bool> Busy = () => false;
    /// <summary>Whose streets a ground lies in, for who hears of the duel (Systems/Deeds.cs).</summary>
    public Func<Vector3, string> DistrictAt = _ => "";
    /// <summary>Makes a foe whose blows land on the player (def, tag, feet, yaw, round).</summary>
    public Func<string, string, Vector3, float, List<Vector3>, EnemyAI> SpawnFoe;
    public Action<string> Tell, Prompt;
    /// <summary>Tests and the bot: Use is held this tick.</summary>
    public bool DebugUse;
    string _prompt = "";

    static bool Up(EnemyAI e) => IsInstanceValid(e) && !e.IsQueuedForDeletion() && !e.Health.IsDead;
    static float Flat(Vector3 v) => new Vector2(v.X, v.Z).Length();

    public static StreetDuels Attach(Node parent, Vector3 centre, PlayerController p, Func<string, string, Vector3, float, List<Vector3>, EnemyAI> spawn, Func<bool> busy)
    {
        if (Instance != null && IsInstanceValid(Instance)) Instance.QueueFree();
        var s = new StreetDuels { Name = "StreetDuels", Centre = centre, P = p, SpawnFoe = spawn, Busy = busy ?? (() => false) };
        parent.AddChild(s);
        s.Sites.AddRange(Read().Values);
        return s;
    }
    public override void _EnterTree() => Instance = this;
    public override void _ExitTree() { if (Instance == this) Instance = null; foreach (var s in Sites) Free(s); }

    /// <summary>The fights as the data tells them, by id.</summary>
    public static Dictionary<string, Site> Read()
    {
        var sites = new Dictionary<string, Site>();
        using var doc = JsonDocument.Parse(FileAccess.GetFileAsString(DataPath), new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        foreach (var e in doc.RootElement.GetProperty("duels").EnumerateArray())
        {
            var at = e.GetProperty("at");
            var s = new Site { Id = e.GetProperty("id").GetString(), Name = e.GetProperty("name").GetString(), At = new Vector3(at[0].GetSingle(), 0f, at[1].GetSingle()), Ring = e.GetProperty("ring").GetSingle(), Crew = e.GetProperty("crew").GetInt32(), Purse = e.GetProperty("purse").GetInt32() };
            foreach (var l in e.GetProperty("leads").EnumerateArray())
                s.Leads.Add(new Lead { Style = l.GetProperty("style").GetString(), Health = l.GetProperty("health").GetSingle(), Speed = l.GetProperty("speed").GetSingle(), Blow = l.GetProperty("blow").GetSingle() });
            sites[s.Id] = s;
        }
        return sites;
    }

    public Vector3 W(Site s) => Centre + s.At;
    void SetPrompt(string t) { if (t == _prompt) return; _prompt = t; Prompt?.Invoke(t); }

    public override void _PhysicsProcess(double delta) => Tick((float)delta);

    public void Tick(float d)
    {
        bool use = DebugUse || Input.IsActionJustPressed(InputActions.Use);
        DebugUse = false;
        if (P == null || !IsInstanceValid(P)) return;
        string prompt = "";
        bool away = P.ChildMode || Mathf.Abs(P.GlobalPosition.Y - Centre.Y) > Constants.WorldAwayHeight * 0.5f;
        foreach (var s in Sites)
        {
            float far = Flat(P.GlobalPosition - W(s));
            if (s.Now == Phase.Empty)
            {
                if (!away && !s.Won && !Busy() && far < Constants.DuelWake && far > s.Ring + 4f && !P.Health.IsDead) Stand(s);
                continue;
            }
            if (away || far > Constants.DuelSleep || P.Health.IsDead || Busy() && s.Now is Phase.Waiting or Phase.Over) { Free(s); continue; }
            switch (s.Now)
            {
                case Phase.Waiting:
                    if (s.Fighters.FirstOrDefault(e => Up(e) && e.GlobalPosition.DistanceTo(P.GlobalPosition) < Constants.DuelCallReach) != null && !P.Movement.IsCrouching && !P.BladeInMotion)
                    {
                        prompt = $"{Remiris.UI.Keys.Bracket(InputActions.Use)} {StoryDraft.DuelCall(s.Id)}";
                        if (use) Begin(s);
                    }
                    break;
                case Phase.Duel:
                    if (far > s.Ring + Constants.DuelVoidPast) { Tell?.Invoke(StoryDraft.DuelVoid); Calm(s); break; }
                    if (!s.Fighters.Any(Up)) Win(s);
                    break;
                case Phase.Brawl:
                    if (!s.All.Any(Up)) { StoryFlags.Set($"duel.{s.Id}.brawled"); s.Now = Phase.Over; }
                    break;
            }
        }
        SetPrompt(prompt);
    }

    void Stand(Site s)
    {
        var c = Campaign.GroundUnder(W(s) + Vector3.Up * 2.5f, 6f);
        var to = (P.GlobalPosition - c) with { Y = 0f }; float yaw = Mathf.Atan2(-to.X, -to.Z);
        for (int i = 0; i < s.Leads.Count; i++)
        {
            var at = c + new Vector3(Mathf.Cos(yaw), 0f, -Mathf.Sin(yaw)) * (i - (s.Leads.Count - 1) * 0.5f) * 2.4f;
            var e = Man(s, at, yaw); if (e == null) continue;
            Dress(e, s.Leads[i]);
            e.SetMeta("role_name", s.Name); e.SetMeta("duellist", s.Id);
            s.Fighters.Add(e);
        }
        for (int i = 0; i < s.Crew; i++)
        {
            float a = Mathf.Tau * (i + 0.5f) / s.Crew; var out_ = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            var e = Man(s, c + out_ * s.Ring, Mathf.Atan2(out_.X, out_.Z)); if (e == null) continue;
            s.Watchers.Add(e);
        }
        s.Now = Phase.Waiting;
        if (!StoryFlags.Has($"duel.{s.Id}.met")) { StoryFlags.Set($"duel.{s.Id}.met"); Tell?.Invoke(StoryDraft.DuelMeet(s.Id)); }
    }

    public static void Dress(EnemyAI e, Lead l)
    {
        StreetDangers.Tough(e, l.Health);
        e.BossSpeed = l.Speed; e.BlowScale = l.Blow; e.StyleId = l.Style;
    }

    EnemyAI Man(Site s, Vector3 at, float yaw)
    {
        var e = SpawnFoe?.Invoke("cultist", "raider duel", at, yaw, new List<Vector3> { at });
        if (e == null) return null;
        e.Blind = true;
        e.Health.OnDamaged += (amt, src) =>
        {   // anybody's blood before the call, or the crew's at any time: no duel
            if (amt <= 0f || src is EnemyAI || !IsInstanceValid(this)) return;
            if (s.Now == Phase.Waiting) { Brawl(s); return; }
            if (s.Now != Phase.Duel || !s.Watchers.Contains(e)) return;
            ulong now = Engine.GetPhysicsFrames();
            if (s.CrewStruck > 0 && now - s.StruckAt < Constants.DuelStrikeGap * 60f) return;
            s.StruckAt = now;
            if (++s.CrewStruck >= Constants.DuelCrewStrikes) Brawl(s); else Tell?.Invoke(StoryDraft.DuelSlip);
        };
        return e;
    }

    public void Begin(Site s)
    {
        s.Now = Phase.Duel; s.CrewStruck = 0;
        Tell?.Invoke(StoryDraft.DuelOpen(s.Id));
        foreach (var e in s.Fighters) if (Up(e)) { e.Blind = false; e.Target = P; e.AlertTo(P.GlobalPosition); }
    }

    void Brawl(Site s)
    {
        s.Now = Phase.Brawl;
        Tell?.Invoke(StoryDraft.DuelBroken);
        foreach (var e in s.All) if (Up(e)) { e.Blind = false; e.Target = P; e.AlertTo(P.GlobalPosition); }
    }

    /// <summary>Back to standing about, whole again.</summary>
    void Calm(Site s)
    {
        s.Now = Phase.Waiting;
        foreach (var e in s.All) if (Up(e)) { e.Health.Heal(e.Health.MaxHealth); e.Blind = true; e.ResetToLoop(); }
    }

    void Win(Site s)
    {
        s.Now = Phase.Over;
        StoryFlags.Set($"duel.{s.Id}.won");
        Purse.Earn(s.Purse, "duel " + s.Id);
        Deeds.Note("duel_won", DistrictAt(W(s)), Deeds.Know.Known);
        bool all = Sites.All(x => x.Won);
        if (all) StoryFlags.Set(Mastered);
        Tell?.Invoke(StoryDraft.DuelWon.Replace("{n}", s.Purse.ToString()) + (all ? " " + StoryDraft.DuelMastered : ""));
        GD.Print($"[duel] {s.Id} won, all={all}");
    }

    void Free(Site s)
    {
        foreach (var e in s.All) if (IsInstanceValid(e)) e.QueueFree();
        s.Fighters.Clear(); s.Watchers.Clear();
        s.Now = Phase.Empty;
        SetPrompt("");
    }
}
