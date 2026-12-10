using System.Collections.Generic;
using Godot;
using Remiris.Shared;

namespace Remiris.Story;

/// <summary>Keeper move and ward lines (story lane 12/10) [DRAFT - Claude]: the story files
/// data/dialogue/bs_keeper_&lt;boss&gt;_&lt;move&gt;.json (the bark for the move a phase adds) and bs_keeper_&lt;boss&gt;_ward.json
/// (the adapting ward re-forms against the power that broke it). The first wind-up of each move in a fight speaks its
/// file's line; each ward re-form speaks the ward line. The Keeper line gap applies, so a line that can't fit is tried
/// again the next time the move comes.</summary>
public partial class BossMoves
{
    static readonly Dictionary<string, string[]> _kbFiles = new();
    readonly HashSet<string> _kbSaid = new();
    BossData.Move _kbSeen;
    int _kbReforms;
    float _kbWardWait;
    public float WardLineWait => _kbWardWait;
    public int KeeperMoveBarks { get; private set; }
    public int KeeperWardBarks { get; private set; }

    /// <summary>The lines of one dialogue file in node order from its start (cached; empty when there is no file).</summary>
    public static string[] FileLines(string id)
    {
        if (_kbFiles.TryGetValue(id, out var have)) return have;
        var errors = new List<string>();
        var lines = new List<string>();
        if (FileAccess.FileExists(Dialogue.Folder + id + ".json") && Dialogue.Load(id, errors) is { } s)
            for (var n = s.Nodes.GetValueOrDefault(s.Start); n != null && lines.Count < 8; n = n.Next.Length > 0 ? s.Nodes.GetValueOrDefault(n.Next) : null)
                if (n.Line.Length > 0) lines.Add(n.Line);
        return _kbFiles[id] = lines.Count > 0 ? new[] { string.Join(" ", lines) } : System.Array.Empty<string>();
    }

    /// <summary>Seconds left in which the Keeper starts no copying move (copy_cast, copy, mirror): the Rime Bride looks at
    /// the lantern the player set down (RimeFight).</summary>
    public float CopyRestLeft { get; private set; }
    public void RestCopy(float seconds) => CopyRestLeft = Mathf.Max(CopyRestLeft, seconds);

    void KeeperBarkTick(string key)
    {
        if (CopyRestLeft > 0f) CopyRestLeft -= (float)GetPhysicsProcessDeltaTime();
        var cur = Now == Step.Windup ? Current : null;
        if (cur != null && !ReferenceEquals(cur, _kbSeen) && !_kbSaid.Contains(cur.Id))
        {
            var lines = FileLines("bs_" + Data.Id + "_" + cur.Id);
            if (lines.Length == 0) _kbSaid.Add(cur.Id);
            else if (CombatBarks.Say("keeper:" + key, new Dictionary<string, string[]> { ["move"] = lines }, "move", Body, Constants.KeeperLineGap, true))
            { _kbSaid.Add(cur.Id); KeeperMoveBarks++; }
        }
        _kbSeen = cur;
        var ward = Ward;
        if (ward != null && ward.Reforms > _kbReforms) { _kbReforms = ward.Reforms; _kbWardWait = Constants.KeeperWardLineWait; }
        if (_kbWardWait > 0f)
        {   // the phase line usually speaks as the ward turns: the ward line follows once the bar is free
            _kbWardWait -= (float)GetPhysicsProcessDeltaTime();
            var lines = FileLines("bs_" + Data.Id + "_ward");
            if (lines.Length == 0) _kbWardWait = 0f;
            else if (CombatBarks.Say("keeper_ward:" + key, new Dictionary<string, string[]> { ["ward"] = lines }, "ward", Body, 0f, true)) { KeeperWardBarks++; _kbWardWait = 0f; }
        }
    }
}
