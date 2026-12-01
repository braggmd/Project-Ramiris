using System.Threading.Tasks;
using Godot;
using Remiris.Debugging;

namespace Remiris.Tests;

/// <summary>The session-log badge has to join the tree. Boot runs while the root is still adding autoloads.</summary>
public partial class CoreLoopTest
{
    async Task SessionLogBadgeTest()
    {
        await Frames(2);
        var badge = GetTree().Root.GetNodeOrNull("SessionLogBadge");
        bool attached = badge is CanvasLayer && badge.IsInsideTree();
        Check(SessionLog.Enabled && attached,
            "session log badge attaches after boot on a debug build",
            $"enabled={SessionLog.Enabled} inTree={badge != null && badge.IsInsideTree()}",
            "sessionlog");
    }
}
