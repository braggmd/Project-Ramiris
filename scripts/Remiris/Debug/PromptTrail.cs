using System.Collections.Generic;
using System.Text.RegularExpressions;
using Godot;

namespace Remiris.Debug;

/// <summary>12/31: writes down what the game tells the player to do, and when: every new goal line and every new key prompt, with the
/// clock of the run. It goes into the run log of every play, so a person's log shows where they stood under one goal for long.
/// Look for "[goal]" and "[prompt]".</summary>
public static class PromptTrail
{
    static string _goal = ""; static double _goalAt;
    static readonly HashSet<string> _prompts = new();
    /// <summary>Goals and prompts written since the start (tests).</summary>
    public static int Goals, Prompts;
    /// <summary>The last goal that was written down.</summary>
    public static string LastGoal => _goal;

    static double Now => Engine.GetPhysicsFrames() / (double)Engine.PhysicsTicksPerSecond;
    static string Clock(double t) => $"{(int)(t / 60)}:{(int)(t % 60):00}";
    /// <summary>Counts and clocks in a line change all the time: the same words with another number are the same goal.</summary>
    static string Bare(string s) => Regex.Replace(s ?? "", @"\d+", "#").Trim();

    public static void Goal(string text)
    {
        string bare = Bare(text); if (bare == _goal) return;
        double now = Now;
        if (_goal.Length > 0 && now - _goalAt >= 60) GD.Print($"[goal] {Clock(now)} the goal before this stood for {Clock(now - _goalAt)}");
        _goal = bare; _goalAt = now;
        if (bare.Length == 0) return;
        Goals++; GD.Print($"[goal] {Clock(now)} {text.Replace('\n', ' ')}");
    }

    public static void Prompt(string text)
    {
        string bare = Bare(text); if (bare.Length == 0 || !_prompts.Add(bare)) return;
        Prompts++; GD.Print($"[prompt] {Clock(Now)} {text.Replace('\n', ' ')}   (goal: {_goal})");
    }
}
