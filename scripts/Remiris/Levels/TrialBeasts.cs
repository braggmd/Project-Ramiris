using System;
using System.Collections.Generic;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Levels;

/// <summary>v9.0 M5 (OPTION): the King's Trial beasts. When a Trial starts, the beast for that labyrinth spawns at the
/// sides' BeastSpot from its boss file (data/bosses/trial_&lt;power&gt;.json, the systems thread's) and runs through
/// BossRunner (ward, fight moves, rewardMarks). Its death calls BeastDown. Aqua's beast can instead be healed: Aqua casts
/// landing on it (HealCasts of them) calm it and call BeastHealed. A Trial whose beast has no boss file yet spawns
/// nothing and says so in Missing; stats are never made up here. A failed Trial that put the beast back up respawns it.</summary>
public partial class TrialBeasts : Node3D
{
    public SidesKit Sides;
    public EnemyAI Body { get; private set; }
    public BossRunner Runner { get; private set; }
    public BossData Data { get; private set; }
    public int Spawns { get; private set; }
    public int Heals { get; private set; }
    public bool Calmed { get; private set; }
    /// <summary>Boss ids with no file yet (for the systems thread).</summary>
    public static readonly SortedSet<string> Missing = new();
    /// <summary>Tests can freeze the spawned body.</summary>
    public bool FreezeBodies;
    /// <summary>Why the last Spawn failed (tests).</summary>
    public static string LastError = "";
    /// <summary>Aqua casts that calm the beast: the boss file's fight.healable.casts, else LevelTuning.BeastHealCasts.</summary>
    public int HealCasts { get; private set; } = LevelTuning.BeastHealCasts;

    public static string BossId(string power) => "trial_" + power;
    /// <summary>The boss file for a power's Trial beast (tests point it at another file).</summary>
    public static Func<string, string> FileFor = power => BossData.Folder + BossId(power) + ".json";

    public static TrialBeasts Attach(SidesKit sides)
    {
        var t = new TrialBeasts { Name = "TrialBeasts", Sides = sides };
        sides.AddChild(t);
        sides.TrialStarted += () => t.Spawn();
        return t;
    }

    /// <summary>Spawn the Trial's beast (the Trial start calls it). False when there is no boss file or no fight.</summary>
    public bool Spawn()
    {
        if (Body != null && IsInstanceValid(Body) && !Body.Health.IsDead) return true;
        if (Body != null && IsInstanceValid(Body)) Body.QueueFree();
        var errs = new List<string>();
        var id = BossId(Sides.Power);
        var file = FileFor(Sides.Power);
        if (!FileAccess.FileExists(file)) { Missing.Add(id); return false; }
        Data = BossData.Parse(id, FileAccess.GetFileAsString(file), errs);
        if (Data == null || errs.Count > 0 || Data.NoFight) { LastError = string.Join("; ", errs); return false; }
        var raw = Json.ParseString(FileAccess.GetFileAsString(file));
        if (raw.VariantType == Variant.Type.Dictionary && raw.AsGodotDictionary().TryGetValue("fight", out var fight)
            && fight.VariantType == Variant.Type.Dictionary && fight.AsGodotDictionary().TryGetValue("healable", out var heal)
            && heal.VariantType == Variant.Type.Dictionary && heal.AsGodotDictionary().TryGetValue("casts", out var casts))
            HealCasts = Math.Max(1, (int)casts.AsDouble());
        var level = Sides.Level;
        Body = EnemyAI.Spawn(level, Data.Body, Sides.BeastSpot, Mathf.Pi + level.GlobalRotation.Y, null, "trial:" + Sides.Power);
        if (FreezeBodies) Body.Freeze_(true);
        Runner = BossRunner.Attach(Body, Data, level.Player, Labyrinths.Holds);
        Body.Health.Died += () => { if (!Calmed && Sides.TrialRunning) Sides.BeastDown(); };
        Calmed = false; Heals = 0;
        Spawns++;
        if (_piece == null)
        {
            _piece = new SiteKit.Piece { Id = "trial_beast", Kind = "trial_beast", At = Sides.BeastSpot, Reach = 2.5f, OnHit = (pol, _) => { if (pol == Polarity.Aqua) AquaHit(); } };
            Sides.Pieces.Add(_piece);
        }
        return true;
    }

    /// <summary>An Aqua cast landed on the beast (the sides' caster hook or tests).</summary>
    public void AquaHit()
    {
        if (Sides.Power != "aqua" || Calmed || Body == null || !IsInstanceValid(Body) || Body.Health.IsDead) return;
        if (++Heals < HealCasts) return;
        Calmed = true;
        Body.Freeze_(true);
        if (Sides is FiveSides f) f.BeastHealed();
        Body.QueueFree();
    }

    SiteKit.Piece _piece;

    public override void _PhysicsProcess(double delta)
    {
        if (Sides == null || !Sides.TrialRunning) return;
        bool gone = Body == null || !IsInstanceValid(Body);
        if (!gone && !(Body.Health.IsDead && !Sides.BeastIsDown && !Calmed))
        {
            if (_piece != null) _piece.At = Body.GlobalPosition;
            return;
        }
        // the beast died but the Trial put it back up (a failed Trial): clear the body and bring it back
        if (!gone) Body.QueueFree();
        Body = null;
        if (!Sides.BeastIsDown && Spawns > 0 && !Calmed) Spawn();
    }

    /// <summary>Where the beast stands now (the sides' Aqua piece follows it).</summary>
    public Vector3? At => Body != null && IsInstanceValid(Body) ? Body.GlobalPosition : null;
}
