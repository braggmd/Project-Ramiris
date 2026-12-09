using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Player;

namespace Remiris.AI;

/// <summary>v9 living world r8 (OPTION, 12/04): AI for two players.
///
/// How foes split attention (on top of the co-op thread's nearest-player retarget and pack spread, EnemyAICoop):
/// - <b>Threat</b>: each foe remembers the damage each player dealt it (fading ThreatFade a second). When the player it is
///   not on has dealt ThreatSwitch times more than its own target and at least ThreatFloor, and is no more than
///   ThreatReach farther, it turns on them: hit it hard and it comes for you.
/// - <b>The reviver</b>: a minded foe (the Cult, a Warden) within ReviverReach of a player kneeling to get their partner
///   up goes for the one kneeling. Mindless thralls do not read it.
/// - A downed player is no target (the co-op thread's ValidTarget); foes turn to whoever stands.
///
/// The director for two (PacingDirector.Fight):
/// - tension counts the foes on the team over the number of players standing (two players can take more);
/// - the mercy breather comes when the standing players' average health is low, or one is down and the other under
///   DownedMercyHp; a peak needs every standing player healthy.
///
/// The companion when seat 2 joins (CompanionCombat.PlayerNear):
/// - she anchors on seat 1, unless a player is down (she stays and fights round them) or seat 2
///   is in a fight and seat 1 is not; her follow slot moves to seat 1's other side when seat 2 stands in it.
/// All numbers PROTOTYPE.</summary>
public static class CoopAi
{
    public static float ThreatSwitch = 1.5f, ThreatFloor = 15f, ThreatReach = 8f, ThreatFade = 0.08f, ReviverReach = 25f, DownedMercyHp = 0.5f;
    public static int ThreatTurns { get; private set; }
    public static int ReviverTurns { get; private set; }
    static bool _installed;

    public static void Install()
    {
        if (_installed) return;
        _installed = true;
        Remiris.Story.CompanionCombat.PlayerNear = Anchor;
    }

    public static void ResetCounts() => ThreatTurns = ReviverTurns = 0;

    /// <summary>The player who dealt this damage, if any (the body, or what it threw).</summary>
    public static PlayerController DealtBy(Node src)
    {
        for (var n = src; n != null; n = n.GetParent())
            if (n is PlayerController p) return p;
        if (src != null && src.HasMeta("owner") && src.GetMeta("owner").AsGodotObject() is PlayerController o) return o;
        return null;
    }

    /// <summary>Standing players (not downed, in the tree).</summary>
    public static List<PlayerController> Standing(SceneTree tree)
    {
        var list = new List<PlayerController>();
        foreach (var a in Remiris.Coop.PlayableRoster.All)
            if (a?.Body is PlayerController p && GodotObject.IsInstanceValid(p) && p.IsInsideTree() && p.Health != null && !p.Health.IsDead) list.Add(p);
        return list;
    }

    public static int Players => Mathf.Max(1, Remiris.Coop.PlayableRoster.All.Count(a => a?.Body is PlayerController));

    /// <summary>A player kneeling to revive the other (the co-op session's hold), or null.</summary>
    public static System.Func<SceneTree, PlayerController> Reviver = DefaultReviver;
    /// <summary>r9 perf: the co-op session, looked up at most once a second (a whole-tree search is not for every foe's tick).</summary>
    static Remiris.Coop.CoopSession Session(SceneTree tree)
    {
        if (_session != null && GodotObject.IsInstanceValid(_session) && _session.IsInsideTree() && !_session.IsQueuedForDeletion()) return _session;
        _session = null;
        ulong now = Time.GetTicksMsec();
        if (now < _sessionLook) return null;
        _sessionLook = now + 1000;
        if (Remiris.Coop.PlayableRoster.All.Count < 2) return null;   // solo: no session to find
        _session = tree?.Root?.FindChild("CoopSession", true, false) as Remiris.Coop.CoopSession;
        return _session;
    }
    static Remiris.Coop.CoopSession _session;
    static ulong _sessionLook;

    static PlayerController DefaultReviver(SceneTree tree)
    {
        if (Session(tree) is not Remiris.Coop.CoopSession s || !s.Joined) return null;
        if (s.Downed(1) && s.ReviveProgress(1) > 0f) return s.P1;
        if (s.Downed(0) && s.ReviveProgress(0) > 0f) return s.P2;
        return null;
    }

    /// <summary>A downed player, or null.</summary>
    public static System.Func<SceneTree, PlayerController> DownedNow = DefaultDowned;
    static PlayerController DefaultDowned(SceneTree tree)
    {
        if (Session(tree) is not Remiris.Coop.CoopSession s || !s.Joined) return null;
        return s.Downed(1) ? s.P2 : s.Downed(0) ? s.P1 : null;
    }

    /// <summary>The team's health for the director: the standing players' average share, the lowest share, and whether
    /// anyone is down.</summary>
    public static (float avg, float min, bool downed, int standing) Team(SceneTree tree)
    {
        float sum = 0f, min = 1f; int n = 0; bool down = false;
        foreach (var a in Remiris.Coop.PlayableRoster.All)
        {
            if (a?.Body is not PlayerController p || !GodotObject.IsInstanceValid(p) || p.Health == null) continue;
            if (p.Health.IsDead || DownedNow(tree) == p) { down = true; continue; }
            float f = p.Health.MaxHealth > 0f ? p.Health.Current / p.Health.MaxHealth : 1f;
            sum += f; n++; min = Mathf.Min(min, f);
        }
        return (n > 0 ? sum / n : 0f, n > 0 ? min : 0f, down, n);
    }

    /// <summary>Should the director give a breather (co-op rule)?</summary>
    public static bool Mercy(SceneTree tree, float mercyHp)
    {
        var t = Team(tree);
        if (t.standing == 0) return false;
        return t.avg < mercyHp || t.downed && t.min < DownedMercyHp;
    }

    // ------------------------------------------------------------------ the companion's anchor
    /// <summary>r9 perf: the companion head reads its player many times a frame; the anchor is worked out once a frame.</summary>
    static PlayerController Anchor(Node3D companion)
    {
        ulong f = Engine.GetProcessFrames();
        if (f == _anchorFrame && _anchorFor == companion && (_anchor == null || Usable(_anchor))) return _anchor;
        _anchorFrame = f; _anchorFor = companion;
        _anchor = AnchorNow(companion);
        return _anchor != null && Usable(_anchor) ? _anchor : _anchor = null;   // r10: never a freed or out-of-tree player (null = her own)
    }
    static ulong _anchorFrame = ulong.MaxValue; static Node3D _anchorFor; static PlayerController _anchor;

    static bool Usable(PlayerController p) => GodotObject.IsInstanceValid(p) && p.IsInsideTree() && !p.IsQueuedForDeletion();

    static PlayerController AnchorNow(Node3D companion)
    {
        var tree = companion?.GetTree();
        if (tree == null) return null;
        var players = Remiris.Coop.PlayableRoster.All.Select(a => a?.Body as PlayerController).Where(p => p != null && Usable(p)).ToList();
        if (players.Count < 2) return null;   // solo: her own player
        var down = DownedNow(tree);
        if (down != null) return down;
        var s1 = players.FirstOrDefault(p => p.Seat == 0) ?? players[0];
        var s2 = players.FirstOrDefault(p => p != s1);
        if (s2 != null && Hunted(tree, s2) > 0 && Hunted(tree, s1) == 0) return s2;
        return s1;
    }

    /// <summary>Foes hunting this player now.</summary>
    public static int Hunted(SceneTree tree, Node3D body)
    {
        int n = 0;
        foreach (var x in tree.GetNodesInGroup("enemy"))
            if (x is EnemyAI e && GodotObject.IsInstanceValid(e) && e.Health != null && !e.Health.IsDead && e.Target?.Body == body
                && e.State is AiState.Chase or AiState.Circle or AiState.Approach or AiState.Windup or AiState.Strike or AiState.Recover) n++;
        return n;
    }

    internal static void NoteThreatTurn() => ThreatTurns++;
    internal static void NoteReviverTurn() => ReviverTurns++;
}
