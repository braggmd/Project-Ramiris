using System;
using Godot;
using Remiris.Shared;
using Remiris.Skills;
using Remiris.Story;
using Remiris.Systems;

namespace Remiris.Characters;

/// <summary>12/29 body variety (Oriid 12/21: Sturdy by default, never thin; the build follows growth; heavy = less agile,
/// light = more agile; Ramiri enhancement buys the athletics back). One number, <see cref="Mass"/>: -1 nimble, 0 sturdy,
/// +1 heavy. Training pulls it (tight grip, guard and Draw's anchor put weight on; dual wield, loose grip and Volt take it
/// off; Physical points add muscle), and the body follows a little each new day, so it never changes in the middle of a
/// fight. At 0 every multiplier is exactly 1. Seat 1 only (the skills are seat 1's). Numbers PROTOTYPE in Constants.</summary>
public static class PlayerBuild
{
    public const string MassKey = "body.mass", DayKey = "body.day";

    /// <summary>The body now, -1 (nimble) to +1 (heavy). Saved with the world.</summary>
    public static float Mass
    {
        get => WorldState.Get(MassKey) is { Length: > 0 } s && float.TryParse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v) && float.IsFinite(v) ? Mathf.Clamp(v, -1f, 1f) : 0f;
        private set => WorldState.Set(MassKey, Mathf.Clamp(value, -1f, 1f).ToString("0.###", System.Globalization.CultureInfo.InvariantCulture));
    }

    /// <summary>Where the training is taking the body.</summary>
    public static float Target
    {
        get
        {
            float L(string id) => Skills.Skills.Level(id);
            float heavy = L(Skills.Skills.TightGrip) + 0.5f * L(Skills.Skills.Parry) + 0.3f * L("anchor");
            float light = L(Skills.Skills.DualWield) + 0.5f * L(Skills.Skills.LooseGrip) + 0.3f * L("shock");
            float muscle = Constants.BuildMusclePerPhysical * Math.Max(0, Skills.Skills.Attrs.Combined(Attr.Physical) - Constants.AttributeStart);
            return Mathf.Clamp((heavy - light) / Constants.BuildLevelsToFull + muscle + FruitTree.Bonus("body_heavier") - FruitTree.Bonus("body_lighter"), -1f, 1f);
        }
    }

    /// <summary>Ramiri enhancement in the body, 0-1: the share of a heavy body's agility cost it takes away. Magical points,
    /// a worn Flame suit and fruit add up; being embodied is the whole of it.</summary>
    public static float Athletics(bool embodied = false) => embodied ? 1f : Mathf.Clamp(
        Constants.BuildAthleticsPerMagical * Math.Max(0, Skills.Skills.Attrs.Combined(Attr.Magical) - Constants.AttributeStart)
        + (HumanRig.PlayerFlameNow != null ? Constants.BuildAthleticsSuit : 0f) + FruitTree.Bonus("athletics"), 0f, 1f);

    /// <summary>+1 a full light body's agility, down to -1 a full heavy body with no enhancement.</summary>
    public static float Agility(float mass, float athletics) => mass <= 0f ? -mass : -mass * (1f - athletics);

    public static float SpeedMult(float mass, float athletics) => 1f + Constants.BuildSpeedSpan * Agility(mass, athletics);
    public static float DodgeMult(float mass, float athletics) => 1f + Constants.BuildDodgeSpan * Agility(mass, athletics);
    /// <summary>A heavy body soaks a blow, a light one feels it more (enhancement does not change what you weigh).</summary>
    public static float IncomingMult(float mass) => 1f - (mass > 0f ? Constants.BuildHeavySoak : Constants.BuildLightFrail) * mass;
    /// <summary>Weight behind a melee blow.</summary>
    public static float MeleeMult(float mass) => 1f + (mass > 0f ? Constants.BuildHeavyBlow : 0f) * mass;

    static bool Counts(Remiris.Player.PlayerController p) => p != null && p.Seat == 0 && !p.ChildMode;
    public static float SpeedOf(Remiris.Player.PlayerController p) => Counts(p) && Mass is var m && m != 0f ? SpeedMult(m, Athletics(p.Embodied?.Active == true)) : 1f;
    public static float DodgeOf(Remiris.Player.PlayerController p) => Counts(p) && Mass is var m && m != 0f ? DodgeMult(m, Athletics(p.Embodied?.Active == true)) : 1f;
    public static float IncomingOf(Remiris.Player.PlayerController p) => Counts(p) ? IncomingMult(Mass) : 1f;
    public static float MeleeOf(Remiris.Player.PlayerController p) => Counts(p) ? MeleeMult(Mass) : 1f;

    /// <summary>The proportions for a mass: Nimble to Sturdy to Heavy, in eighths so the mesh is rarely rebuilt.</summary>
    public static BodyShape ShapeFor(float mass)
    {
        float q = Mathf.Round(Mathf.Clamp(mass, -1f, 1f) * 8f) / 8f;
        if (q == 0f) return BodyShape.Sturdy;
        if (_shapes.TryGetValue(q, out var made)) return made;
        return _shapes[q] = BodyShape.Sturdy.Toward(q < 0f ? BodyShape.Nimble : BodyShape.Heavy, Mathf.Abs(q), $"build{q:+0.000;-0.000}");
    }
    static readonly System.Collections.Generic.Dictionary<float, BodyShape> _shapes = new();
    public static BodyShape Shape => ShapeFor(Mass);

    public static string Name(float mass) => mass < -0.6f ? "Nimble" : mass < -0.2f ? "Light" : mass <= 0.2f ? "Sturdy" : mass <= 0.6f ? "Solid" : "Heavy";

    /// <summary>One line for the Skills page: the body, what it does, where training is taking it.</summary>
    public static string Line()
    {
        float m = Mass, t = Target, a = Athletics();
        int Pct(float mult) => Mathf.RoundToInt((mult - 1f) * 100f);
        string s = $"Body: {Name(m)}";
        int sp = Pct(SpeedMult(m, a)), dg = Pct(DodgeMult(m, a)), inc = Pct(IncomingMult(m));
        if (sp != 0 || dg != 0 || inc != 0) s += $"   ·   speed {sp:+0;-0;0}%, dodge {dg:+0;-0;0}%, damage taken {inc:+0;-0;0}%";
        if (Mathf.Abs(t - m) > 0.1f) s += t > m ? "   ·   training is putting weight on" : "   ·   training is making you lighter";
        return s;
    }

    /// <summary>A day's training shows: the body moves a step toward <see cref="Target"/>.</summary>
    public static void Settle(int days = 1) => Mass = Mathf.MoveToward(Mass, Target, Constants.BuildStepPerDay * Math.Max(0, days));

    /// <summary>Called a few times a second (SystemsBoot): settles once per new day, then puts the body on the player when
    /// they are not fighting.</summary>
    public static void Sync(Remiris.Player.PlayerController p)
    {
        if (p == null || !GodotObject.IsInstanceValid(p) || p.Seat != 0) return;
        int day = World.CityClock.Day, was = WorldState.GetInt(DayKey);
        if (was != day)
        {
            if (was > 0 && day > was && Mathf.Abs(Target - Mass) > 0.001f) Settle(day - was);
            WorldState.Set(DayKey, day);
        }
        if (p.InCombat || p.Rig?.Frozen == true) return;
        p.Rig?.Reshape(p.ChildMode ? BodyShape.Sturdy : BodyShape.Current);
    }
}
