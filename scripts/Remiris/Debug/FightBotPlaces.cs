using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Debugging;

/// <summary>12/30: the slice bot really walks Stormheart's sites and plays the Preview Chamber, with the player's own buttons.
/// --volt-sites=r2,r3,r5 (which jobs it finishes, in that order), --chamber-way=vents|door|fight.</summary>
public sealed partial class FightBot
{
    public string[] VoltSites = { "r2", "r3", "r5" };
    public string ChamberWay = "vents";
    Vector3 _goLast; float _goStill, _goSide, _goSign = 1f;
    CrucibleChamber.Vent _ventNow; string _rampSite = ""; bool _onRamp;
    float _placeNote, _throwT, _siteT; string _siteNow = ""; int _boardThrown;

    bool Go(PlayerController p, Vector3 at, float near, float dt, bool run = true)
    {
        bool there = (at - p.GlobalPosition).Slide(Vector3.Up).Length() < near;
        if (p.Lock?.Locked == true) p.Lock.Release("fight bot: walking");
        WalkSeconds += dt; Hold(InputActions.HandLeft, false);
        if (there) { Hold(InputActions.MoveForward, false); Hold(InputActions.Sprint, false); }
        else
        {   // something waist high in the way: a step to the side, as anybody would
            if (_goLast.DistanceTo(p.GlobalPosition) > 0.6f) { _goLast = p.GlobalPosition; _goStill = 0f; } else _goStill += dt;
            if (_goStill > 0.8f) { _goSide = 0.6f; _goStill = 0f; _goSign = -_goSign; }
            if ((_goSide -= dt) > 0f) at = p.GlobalPosition + ((at - p.GlobalPosition).Slide(Vector3.Up).Normalized().Rotated(Vector3.Up, _goSign * 1.1f)) * 3f;
            Steer(p, at, 0.15f, dt, false); Hold(InputActions.Sprint, run);
        }
        return there;
    }
    /// <summary>Hold the right hand's cast at a point for a moment and let go, once every <paramref name="every"/> seconds. True on the frame it lets go.</summary>
    bool Throw(PlayerController p, Polarity pol, Vector3 at, float dt, float hold = 0.3f, float every = 0.9f)
    {
        Hold(InputActions.MoveForward, false); Hold(InputActions.Sprint, false);
        if (p.Caster.SelectedFor(Remiris.Field.Hand.Right) != pol) p.Caster.Assign(pol, Remiris.Field.Hand.Right, true);
        FaceTo(p, at); p.AimAt(at);
        float was = _throwT; _throwT += dt;
        bool down = _throwT > 0.15f && _throwT < 0.15f + hold;
        Hold(InputActions.HandRight, down);
        if (_throwT >= every) { _throwT = 0f; Casts++; return true; }
        return false;
    }

    bool VoltWalk(Campaign c, PlayerController p, List<EnemyAI> foes, float dt)
    {
        if (!Walks || c.Fighting || p.CutsceneLock || c.Level is not { } lv || !GodotObject.IsInstanceValid(lv) || lv.Kit is not VoltKit k) return false;
        if (foes.Any(e => e.GlobalPosition.DistanceTo(p.GlobalPosition) < 7f)) { Hold(InputActions.HandRight, false); Hold(InputActions.Sprint, false); return false; }
        var me = p.GlobalPosition;
        Vector3 At(string room, Vector3 l) => lv.World(lv.Data.RoomById(room), l);
        Vector3 Marker(string id) => lv.Markers[id].GlobalPosition;
        if ((_placeNote -= dt) <= 0f) { _placeNote = 15f; Note($"  stormheart: {k.Lines.Count} lines ({string.Join(",", k.Lines)}) fence={k.FenceUp} at {lv.ToLocal(me).Snapped(0.1f)} site={_siteNow} '{c.Objective}' ramiri={p.Energy?.LastFail}"); }
        if (!StoryFlags.Has("power.volt")) { Go(p, Marker("v1_pylon") + Vector3.Forward * 1.2f, 0.4f, dt); return true; }
        if (!lv.States.Contains("v1_pylon.charged")) { if (me.DistanceTo(Marker("v1_pylon")) > 6f) Go(p, Marker("v1_pylon"), 4f, dt); else Throw(p, Polarity.Electrostatic, Marker("v1_pylon") + Vector3.Up, dt); return true; }
        string site = VoltSites.FirstOrDefault(s => !k.Lines.Contains("volt_" + s)) ?? "keeper";
        if (site != _siteNow) { Note($"  stormheart: {(_siteNow.Length > 0 ? $"{_siteNow} took {_siteT:0}s, " : "")}now {site}"); _siteNow = site; _siteT = 0f; ReleaseAll(); }
        _siteT += dt;
        var room = site == "keeper" ? lv.Data.Keeper : lv.Data.RoomById("volt_" + site);
        var centre = lv.World(room, Vector3.Zero);
        if (site != _rampSite) { _rampSite = site; _onRamp = false; }
        if ((me - centre).Slide(Vector3.Up).Length() > room.Radius - 1f || me.Y < centre.Y - 1f)
        {
            Vector3 to;
            if (lv.RampFoot(room.Id) is { } lf)
            {   // to the ramp's foot, then up it; off it again (a fall, a blow) means back to the foot
                var foot = lv.ToGlobal(lf); var dir = (foot - centre).Slide(Vector3.Up).Normalized(); float out_ = (me - centre).Slide(Vector3.Up).Dot(dir);
                if ((foot - me).Slide(Vector3.Up).Length() < 1.5f) _onRamp = true;
                if (_onRamp && me.Y < centre.Y - Mathf.Max(0f, out_ - room.Radius) / LevelTuning.SiteRampRun - 1.5f) _onRamp = false;
                to = _onRamp ? centre + dir * (room.Radius - 2.5f) : foot;
            }
            else to = centre;
            // round any hill in between that it is not standing on
            if (!_onRamp) foreach (var h in lv.Data.AllRooms.Where(x => x.Open && lv.RampDir.ContainsKey(x.Id)))
            {
                var hc = lv.World(h, Vector3.Zero); if (me.Y > hc.Y - 1f) continue;
                var a = me with { Y = 0f }; var b = to with { Y = 0f }; var c0 = hc with { Y = 0f }; float t = Mathf.Clamp((c0 - a).Dot(b - a) / Mathf.Max(0.01f, (b - a).LengthSquared()), 0f, 1f);
                if (t <= 0f || (a + (b - a) * t).DistanceTo(c0) > h.Radius + 2f) continue;
                var out0 = (a - c0).Normalized(); to = c0 + out0.Rotated(Vector3.Up, 0.35f * (out0.Cross(b - c0).Y >= 0f ? 1f : -1f)) * (h.Radius + 5f) + Vector3.Up * me.Y; break;
            }
            Go(p, to, 0.8f, dt); return true;
        }
        switch (site)
        {
            case "r2":
            {
                var gap = Marker("v2_break");
                if ((gap - me).Slide(Vector3.Up).Length() > 1.1f) { Go(p, gap, 0.7f, dt); return true; }
                Throw(p, Polarity.Electrostatic, gap + (Marker("v2_switch") - gap).Normalized() * 1.2f, dt); return true;
            }
            case "r3":
            {
                int next = k.Order[Mathf.Min(k.Board.Count(b => b), k.Order.Length - 1)]; var sw = k.Pieces.First(x => x.Id == $"v3_switch_{next}").At;
                var stand = sw + Vector3.Forward * 3.2f;
                if (!Go(p, stand, 0.5f, dt)) { _throwT = 0f; return true; }
                Throw(p, Polarity.Electrostatic, sw + Vector3.Up * 0.7f, dt); return true;
            }
            case "r5":
            {
                int i = System.Array.FindIndex(k.RidgeSwitches, x => !x); if (i < 0) return true;
                var sw = k.RidgeAt(i); var by = sw + new Vector3(-Mathf.Sign(lv.ToLocal(sw).X) * 1.2f, 0f, 0f);
                if (k.Warned && (k.NextAt - me).Slide(Vector3.Up).Length() < 3f) { Hold(InputActions.HandLeft, false); Go(p, me + ((me - k.NextAt).Slide(Vector3.Up) + new Vector3(-Mathf.Sign(lv.ToLocal(sw).X) * 0.5f, 0f, 0f)).Normalized() * 4f, 0.1f, dt); return true; }
                if (Go(p, by, 0.6f, dt)) { FaceTo(p, by * 2f - sw); Hold(InputActions.HandLeft, (_pressT -= dt) > 0f); if (_pressT < -0.2f) _pressT = 0.1f; }
                return true;
            }
            case "r6":
            {
                var gaps = k.Pieces.Where(x => x.Kind == "circuit_break").Select(x => x.At).ToList(); if (k.CircuitAt >= gaps.Count) return true;
                if ((gaps[k.CircuitAt] - me).Slide(Vector3.Up).Length() > 0.9f) { Go(p, gaps[k.CircuitAt], 0.5f, dt); return true; }
                Throw(p, Polarity.Electrostatic, gaps[k.CircuitAt] + Vector3.Forward * 1.3f, dt, 0.1f, 0.6f); return true;
            }
            case "r4":
            {
                if (foes.Count > 0) { if (foes[0].GlobalPosition.DistanceTo(me) > 7f) { Go(p, foes[0].GlobalPosition, 5f, dt); return true; } return false; }
                Go(p, centre, 2f, dt); return true;
            }
        }
        Go(p, centre, 1f, dt);
        return true;
    }

    bool ChamberWalk(Campaign c, PlayerController p, ref List<EnemyAI> foes, float dt)
    {
        if (c.Chamber is not { Live: true } r || !GodotObject.IsInstanceValid(r)) return false;
        var me = r.ToLocal(p.GlobalPosition);
        if ((_placeNote -= dt) <= 0f) { _placeNote = 5f; Note($"  chamber {r.Seconds:0}s: {r.Shut}/4 shut, water {r.Water:0.00}, carrying {r.Carry?.ToString() ?? "nothing"}, warden {(r.Warden == null ? $"in {r.WardenIn:0}" : r.WardenDown ? "down" : "up")}, foes {foes.Count}, hp {p.Health.Current:0}, at {me.Snapped(0.1f)}, kills {Kills}"); }
        if (ChamberWay == "fight" && !r.WardenDown && r.Shut >= 3 || r.Carry == null && foes.Any(e => e.GlobalPosition.DistanceTo(p.GlobalPosition) < 2.6f) && !(ChamberWay == "door" && r.Seconds < 12f)) { Hold(InputActions.Use, false); if (foes.Count > 0) return false; }
        void Plate(CrucibleChamber.Sign s) { Hold(InputActions.Use, false); Go(p, r.W(r.Plates.First(x => x.Gives == s).At), 0.5f, dt); }
        void Hand(Vector3 at) { bool there = Go(p, r.W(at), 1.9f, dt); Hold(InputActions.Use, there && !_held.Contains(InputActions.Use)); }
        if (r.DoorOpen) { Hold(InputActions.Use, false); Go(p, r.W((me.Z > -10f ? new Vector3(0f, 0f, -11f) : CrucibleChamber.DoorAt + Vector3.Forward * 3f)), 0.4f, dt); return true; }
        if (_ventNow == null || _ventNow.Shut || !r.Vents.Contains(_ventNow)) _ventNow = r.Vents.Where(v => !v.Shut).OrderBy(v => (v.At - me).Length()).FirstOrDefault();   // one at a time, or it walks back and forth between two
        var open = r.Vents.Where(v => !v.Shut).OrderBy(v => v == _ventNow ? 0 : 1).ToList();
        bool door = ChamberWay == "door" || open.Count <= 1;
        if (!door || ChamberWay != "door" && open.Count == 1 && r.WardenIn > 5f)
        {
            if (r.Carry is { } s && open.FirstOrDefault(v => v.Holds == s) is { } vent) Hand(vent.At); else Plate(open[0].Holds);
            return true;
        }
        var set = r.Posts.FirstOrDefault(x => x.Holds != null); var bare = r.Posts.Where(x => x.Holds == null).OrderBy(x => (x.At - me).Length()).FirstOrDefault();
        var want = set?.Holds is { } h ? CrucibleChamber.Opposite(h) : r.Carry ?? CrucibleChamber.Sign.Cold;
        if (bare == null) { Hold(InputActions.Use, false); return true; }   // both set: the water is still going down
        if (ChamberWay == "door" && set != null && want == CrucibleChamber.Sign.Warm)
        {   // its own fire is a sign too
            Hold(InputActions.Use, false);
            if (Go(p, r.W(bare.At * 0.85f), 3f, dt)) Throw(p, Polarity.Thermal, r.W(bare.At + Vector3.Up * 0.6f), dt); else _throwT = 0f;
            return true;
        }
        if (r.Carry == want) Hand(bare.At); else Plate(want);
        return true;
    }
}
