using System.Threading.Tasks;
using Godot;
using Remiris.Core;

namespace Remiris.Tests;

/// <summary>The build identity still resolves when the compile-time stamp is missing.</summary>
public partial class CoreLoopTest
{
    Task StampTests()
    {
        bool missing = GameTitle.ResolveSha(null, null) == "unknown"
                       && GameTitle.ResolveSha("", "   ") == "unknown"
                       && GameTitle.ResolveSha(null, "") == "unknown";
        bool fromStamp = GameTitle.ResolveSha(null, "1619cd7") == "1619cd7"
                         && GameTitle.ResolveSha(null, "unknown") == "unknown";
        bool liveWins = GameTitle.ResolveSha("abcdef9deadbeef", "") == "abcdef9";
        GameTitle.Refresh();
        bool shown = GameTitle.Build.StartsWith("WS0+") && GameTitle.Build.Length == 11;
        Check(missing && fromStamp && liveWins && shown,
            "build stamp reader uses a live SHA, else the compiled stamp, else unknown",
            $"missing={missing} fromStamp={fromStamp} liveWins={liveWins} build={GameTitle.Build}", "stamp");
        string engine = Engine.GetVersionInfo()["string"].ToString();
        Check(engine.StartsWith("4.7.2"), "the engine pin is Godot 4.7.2", engine, "stamp");
        return Task.CompletedTask;
    }
}
