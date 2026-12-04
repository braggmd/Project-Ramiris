using System.Linq;
using Godot;

namespace Remiris.Core;

/// <summary>v10 clean-up: the one switch for things only a developer should see in normal play (the session-log badge,
/// TEST GROUNDS on the title, draft and placeholder tags on story cards, weapon efficiency numbers, the dev key hint).
/// On with "-- --dev" or REMIRIS_DEV=1, and in the test and screenshot scenes (res://tests/...). Off for a player.</summary>
public static class DevFlag
{
    static bool? _on;
    public static bool On => _on ??= Probe();
    /// <summary>Tests: force it on or off (null goes back to the launch switches).</summary>
    public static void Force(bool? on) => _on = on;

    static bool Probe() =>
        OS.GetCmdlineUserArgs().Contains("--dev")
        || OS.GetEnvironment("REMIRIS_DEV") == "1"
        || OS.GetCmdlineArgs().Any(a => a.StartsWith("res://tests/"));
}
