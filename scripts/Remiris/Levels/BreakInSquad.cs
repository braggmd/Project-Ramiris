using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Story;
using Remiris.Systems;

namespace Remiris.Levels;

/// <summary>12/30, Chapter 3 [DRAFT - Claude]: one squad shared by several houses (break_ins.json "squads", and "squad" in a
/// house). It sits in one of them. Any bell of theirs calls it, whoever rings it, and it stays in the house that called: so
/// trouble at one house empties another. Its dead stay dead between visits. The watch can hold one house's street for a sworn
/// agent (flag squad.ID.held.HOUSE), and then no bell of that house brings it. It keeps no state here: ws squad.ID.at / .left.
/// A house may also have a "friend" (a barrier somebody in the district leaves open for a player it likes) and "unwelcome"
/// foes, who stand there only when the district has turned against the player.</summary>
public partial class BreakIn
{
    public sealed class SquadDef { public string Id = "", Home = ""; public string[] Foes = Array.Empty<string>(); public readonly List<string> Names = new(); }
    static readonly Dictionary<string, SquadDef> _squads = new();
    public static SquadDef SquadOf(string id) { _ = All; return _squads.GetValueOrDefault(id ?? ""); }

    static void LoadSquads(JsonElement root)
    {
        _squads.Clear();
        if (!root.TryGetProperty("squads", out var all)) return;
        foreach (var s in all.EnumerateArray())
        {
            var d = new SquadDef { Id = s.GetProperty("id").GetString(), Home = s.GetProperty("home").GetString() };
            d.Foes = s.GetProperty("foes").EnumerateArray().Select(f => f.GetString()).ToArray();
            _squads[d.Id] = d;
        }
    }
    static void LoadShared(JsonElement p, Data d)
    {
        if (p.TryGetProperty("after", out var a)) d.After = a.GetString();
        if (p.TryGetProperty("friend", out var f)) d.Friend = f.GetString();
        if (p.TryGetProperty("squad", out var s))
        {
            d.Squad = s.GetProperty("id").GetString();
            foreach (var loop in s.GetProperty("posts").EnumerateArray()) d.SquadPosts.Add(loop.EnumerateArray().Select(V3).ToList());
        }
        if (p.TryGetProperty("unwelcome", out var u)) foreach (var x in u.EnumerateArray()) d.Unwelcome.Add(new Foe { Def = x.GetProperty("def").GetString(), Name = x.GetProperty("name").GetString(), Loop = x.GetProperty("loop").EnumerateArray().Select(V3).ToList() });
    }

    // ---- the squad's own state, the same for every house that shares it
    public static string SquadAt(string id) => WorldState.Get($"squad.{id}.at") is { Length: > 0 } at ? at : SquadOf(id)?.Home ?? "";
    public static int SquadLeft(string id) => SquadOf(id) is not { } s ? 0 : WorldState.Get($"squad.{id}.left") is { Length: > 0 } n && int.TryParse(n, out int left) ? Mathf.Clamp(left, 0, s.Foes.Length) : s.Foes.Length;
    /// <summary>Who turns up: a neighbour's beat in the district (a rebuilt block at work) keeps one of them busy.</summary>
    public static int SquadStrength(string id, string district) => Mathf.Max(0, SquadLeft(id) - (DistrictPosts.BeatDays(district) > 0 ? 1 : 0));
    /// <summary>Somebody has paid for a full squad again, and it sits at home.</summary>
    public static void HireSquad(string id) { if (SquadOf(id) is not { } s) return; WorldState.Set($"squad.{id}.left", s.Foes.Length); StoryFlags.Clear($"squad.{id}.left.none"); MoveSquad(id, s.Home); }
    public static void MoveSquad(string id, string house) => WorldState.Set($"squad.{id}.at", house);
    public bool WatchHolds => D.Squad.Length > 0 && StoryFlags.Has($"squad.{D.Squad}.held.{D.Id}");
    public bool SquadHere => D.Squad.Length > 0 && SquadAt(D.Squad) == D.Id && !WatchHolds && SquadStrength(D.Squad, D.District) > 0;
    /// <summary>The district likes the player, or has homes again because of them.</summary>
    public static bool Liked(string district) => Deeds.Band(district) is "warm" or "trusted" || CityWorks.DistrictStage(district) > 0;
    public static bool Disliked(string district) => Deeds.Band(district) is "wary" or "shut";

    /// <summary>What a player who looks the place over is told, besides its hint.</summary>
    public string ArriveLine()
    {
        if (D.Squad.Length == 0) return "";
        string at = SquadAt(D.Squad);
        string who = SquadStrength(D.Squad, D.District) == 0 ? StoryDraft.SquadGone : WatchHolds ? StoryDraft.SquadHeld : SquadHere ? StoryDraft.SquadIn : string.Format(StoryDraft.SquadAway, Get(at)?.Name.ToLowerInvariant() ?? at);
        return who + (FriendOpens ? " " + StoryDraft.FriendLeft : D.Unwelcome.Count > 0 && Disliked(D.District) ? " " + StoryDraft.UnwelcomeHere : "");
    }
    bool FriendOpens => D.Friend.Length > 0 && Liked(D.District) && !Disliked(D.District);

    void BeginShared()
    {
        if (FriendOpens && Barriers.FirstOrDefault(b => b.Def.Id == D.Friend) is { } way) OpenBarrier(way, "friend");
        if (Disliked(D.District)) foreach (var f in D.Unwelcome) Man(f);
        if (!SquadHere) return;
        var s = SquadOf(D.Squad); int n = Mathf.Min(SquadStrength(D.Squad, D.District), D.SquadPosts.Count);
        for (int i = 0; i < n; i++) ManSquad(s, i, D.SquadPosts[i]);
    }

    EnemyAI ManSquad(SquadDef s, int i, List<Vector3> loop)
    {
        var e = Man(new Foe { Def = s.Foes[i], Name = i == 0 ? "Squad leader" : "Squad", Lead = i == 0, Loop = loop });
        e.SetMeta("squad", s.Id);
        e.Health.OnDeath += _ => { WorldState.Set($"squad.{s.Id}.left", Mathf.Max(0, SquadLeft(s.Id) - 1)); if (SquadLeft(s.Id) == 0) { StoryFlags.Set($"squad.{s.Id}.left.none"); Tell?.Invoke(StoryDraft.SquadBeaten); } };
        Squad.Add(e);
        return e;
    }

    /// <summary>A bell of a house that shares a squad. True when they are on their way.</summary>
    bool CallSquad()
    {
        if (SquadHere) { Tell?.Invoke(StoryDraft.SquadAlready); return false; }
        if (WatchHolds) { Tell?.Invoke(StoryDraft.SquadStopped); return false; }
        if (SquadStrength(D.Squad, D.District) == 0) { Tell?.Invoke(StoryDraft.SquadNone); return false; }
        MoveSquad(D.Squad, D.Id);
        return true;
    }
    void SquadArrives(BellDef bell)
    {
        var s = SquadOf(D.Squad); int n = SquadStrength(D.Squad, D.District);
        for (int i = 0; i < n; i++) Send(ManSquad(s, i, new List<Vector3> { AnswerFrom(bell, i) }), i, n);
    }
}
