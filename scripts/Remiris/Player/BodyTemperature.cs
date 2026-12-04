using Godot;
using Remiris.Characters;
using Remiris.Field;
using Remiris.Shared;
using Remiris.World;
using Remiris.Tuning;

namespace Remiris.Player;

/// <summary>
/// PROTOTYPE body temperature (groundwork for weather, Oriid). Rises in a HOT zone, falls in a COLD zone, drifts back
/// to neutral outside. Extremes: cold slows a little, heat drains stamina a little. Pyre (Thermal) Embodied's heat
/// aura warms you, which beats the cold zone.
/// </summary>
public partial class BodyTemperature : Node
{
    public float Value { get; private set; } = Constants.BodyTempNeutral;
    public TemperatureZone Zone { get; private set; }
    public bool Cold => Value <= Constants.BodyTempColdAt;
    /// <summary>v9 weather: the open air (snow, cold country, heat) is moving the temperature right now.</summary>
    public bool Outside { get; private set; }
    public bool Hot => Value >= Constants.BodyTempHotAt;
    public float SpeedMult => Cold ? Constants.ColdSlowMult : 1f;
    public bool Warming { get; private set; }

    Node3D _body;
    StaminaComponent _stamina;
    EmbodiedRemiris _embodied;

    public void Setup(Node3D body, StaminaComponent stamina, EmbodiedRemiris embodied) { _body = body; _stamina = stamina; _embodied = embodied; }
    public void Set(float v) => Value = Mathf.Clamp(v, Constants.BodyTempMin, Constants.BodyTempMax);
    public void Heat(float d, float rate) => Value = Mathf.MoveToward(Value, Constants.BodyTempMax, rate * d);
    public void Cool(float d, float rate) => Value = Mathf.MoveToward(Value, Constants.BodyTempMin, rate * d);

    public string Status => Cold ? "COLD - slowed" : Hot ? "HOT - stamina drain" : "neutral";

    public override void _PhysicsProcess(double delta)
    {
        if (_body == null || !_body.IsInsideTree()) return;
        float d = (float)delta;
        Zone = null;
        foreach (var z in TemperatureZone.All) if (z.IsInsideTree() && z.Contains(_body.GlobalPosition)) { Zone = z; break; }
        float target = Zone?.Target ?? Constants.BodyTempNeutral;
        float rate = Zone != null ? Constants.BodyTempZoneRate : Constants.BodyTempDriftRate;
        // v9 weather: out of any zone, snow, cold country and heat pull slowly (a blizzard faster)
        if (Zone == null && Remiris.World.Weather.BodyPull(_body.GlobalPosition) is (float wt, float wr)) { target = wt; rate = wr; }
        Outside = Zone == null && target != Constants.BodyTempNeutral;
        Value = Mathf.MoveToward(Value, target, rate * d);
        if (FrostMist.Containing(_body.GlobalPosition) != null)
            Value = Mathf.MoveToward(Value, Constants.BodyTempMin, Constants.BodyTempZoneRate * d);
        Warming = _embodied != null && _embodied.HeatAura;
        if (Warming && Value < Constants.BodyTempNeutral + 1f) Value = Mathf.Min(Constants.BodyTempNeutral + 1f, Value + LiveTuning.HeatAuraWarmRate * d);
        if (Hot) _stamina?.Drain(Constants.HeatStaminaDrain * d);
    }
}
