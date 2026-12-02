using System;
using Godot;
using Remiris.Characters;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.City;

/// <summary>v9.0 M4 city life (OPTION): how scared the street is. Four levels from crowd.json: calm, uneasy, afraid,
/// panic. A trigger (weapon drawn, a fight, a body, a monster...) raises the street to that trigger's level at once;
/// with nothing new it cools one level every coolStepSeconds. A warrant keeps it from cooling all the way: wanted 1-2
/// holds it at uneasy, 3 or more at afraid (the game thread's world value "wanted").
/// It listens on its own for deaths, fights starting and weapons coming out; anything else calls Raise.</summary>
public partial class CrowdAlarm : Node
{
    public const int Calm = 0, Uneasy = 1, Afraid = 2, Panic = 3;
    public static CrowdAlarm Instance { get; private set; }
    public int Level { get; private set; }
    public string LevelName => CityData.CrowdRules.Levels[Mathf.Clamp(Level, 0, CityData.CrowdRules.Levels.Count - 1)];
    /// <summary>Where the last scare came from (people run away from it, guards toward it).</summary>
    public Vector3 Source { get; private set; }
    public string LastTrigger { get; private set; } = "";
    public int Raises { get; private set; }
    public int Cools { get; private set; }
    public event Action<int> LevelChanged;
    /// <summary>Only scares this close to the district centre count (a death far outside the street is not seen).</summary>
    public Vector3 Center;
    public float Reach = CityTuning.CityAlarmReach;
    public Func<bool> Fighting = CityLife.FoesUp;
    float _cool;
    bool _fightWas, _drawnWas;

    readonly System.Collections.Generic.HashSet<HealthComponent> _watched = new();

    public override void _EnterTree()
    {
        Instance = this; CityData.Ensure();
        WatchAll(GetTree().Root);
        GetTree().NodeAdded += Watch;
    }

    public override void _ExitTree()
    {
        if (Instance == this) Instance = null;
        GetTree().NodeAdded -= Watch;
        foreach (var h in _watched) if (IsInstanceValid(h)) h.OnDeath -= OnDeath;
        _watched.Clear();
    }

    void WatchAll(Node n) { Watch(n); foreach (var c in n.GetChildren()) WatchAll(c); }
    void Watch(Node n) { if (n is HealthComponent h && _watched.Add(h)) h.OnDeath += OnDeath; }

    void OnDeath(HealthComponent h)
    {
        if (!IsInstanceValid(h) || h.GetParent() is not Node3D body || !body.IsInsideTree()) return;
        Raise("body", body.GlobalPosition);
    }

    public int Floor
    {
        get { int w = WorldState.GetInt("wanted"); return w >= 3 ? Afraid : w >= 1 ? Uneasy : Calm; }
    }

    /// <summary>A trigger from crowd.json ("weapon_drawn", "fight", "monster"...). Unknown triggers do nothing.</summary>
    public bool Raise(string trigger, Vector3 at)
    {
        if (!CityData.CrowdRules.TriggerLevel.TryGetValue(trigger, out int to)) return false;
        var flat = at - Center; flat.Y = 0f;
        if (Reach > 0f && flat.Length() > Reach) return false;
        _cool = 0f; LastTrigger = trigger; Raises++;
        if (to >= Level) Source = at;
        if (to > Level) Set(to);
        return true;
    }

    void Set(int to)
    {
        if (to == Level) return;
        Level = to;
        LevelChanged?.Invoke(Level);
    }

    public void Tick(float d, Vector3 player)
    {
        bool fight = Fighting();
        if (fight && !_fightWas) Raise("fight", player);
        _fightWas = fight;
        bool drawn = !StanceMode.Sheathed;
        if (drawn && !_drawnWas) Raise("weapon_drawn", player);
        _drawnWas = drawn;
        if (fight) _cool = 0f;   // a running fight keeps the street scared
        if (Level <= Floor) { if (Level < Floor) Set(Floor); _cool = 0f; return; }
        _cool += d;
        if (_cool >= CityData.CrowdRules.CoolStepSeconds) { _cool = 0f; Cools++; Set(Level - 1); }
    }

    /// <summary>What this kind of person does now ("ordinary", "guard", "tough"); "carry_on" when calm.</summary>
    public string ReactionOf(string kind) => ReactionAt(kind, Level);
    public static string ReactionAt(string kind, int level)
    {
        if (level <= Calm) return "carry_on";
        var r = CityData.CrowdRules;
        string name = r.Levels[Mathf.Clamp(level, 0, r.Levels.Count - 1)];
        return r.React.TryGetValue(kind, out var m) && m.TryGetValue(name, out var re) ? re : "carry_on";
    }

    /// <summary>How full the street stays at this level: people leave when it gets frightening.</summary>
    public static float DensityAt(int level) => level switch { Uneasy => 0.85f, Afraid => 0.45f, Panic => 0.1f, _ => 1f };

    /// <summary>Tests: set the level directly.</summary>
    public void DebugSet(int level) { _cool = 0f; Set(Mathf.Clamp(level, 0, 3)); }
}
