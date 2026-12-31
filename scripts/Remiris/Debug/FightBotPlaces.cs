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
    public string ChamberWay = "vents", VaultWay = "read", MonWay = "lamps", DrillWay = "back", CauseWay = "span", DoorWay = "bar", SickWay = "drains", YardWay = "hold", GateWay = "ground", RingWay = "crystal", ScaffoldWay = "decks", RideWay = "river";   // vaults: read (shuts each door behind itself), open (leaves them open), fire (Pyre on the glass)
    int _vaultKind = -1; float _vaultT; int _curtain = -1; string _vaultNote = "";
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

    /// <summary>Tests: a Thrum ring thrown at a place with the player's own hand. True on the frame it lets go.</summary>
    public bool RingAt(PlayerController p, Vector3 at, float dt) => Throw(p, Polarity.Resonant, at, dt, 0.3f, 1.2f);
    public bool ThrowAt(PlayerController p, Polarity pol, Vector3 at, float dt, float hold, float every) => Throw(p, pol, at, dt, hold, every);
    public void RingDone() { if (_throwT > 0f) { _throwT = 0f; Hold(InputActions.HandRight, false); } }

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

    /// <summary>12/30: the three vaults (Levels/VaultStair.cs), in order, with the player's own buttons.</summary>
    bool VaultWalk(Campaign c, PlayerController p, ref List<EnemyAI> foes, float dt)
    {
        if (c.Vaults is not { Live: true } r || !GodotObject.IsInstanceValid(r)) return false;
        var me = r.ToLocal(p.GlobalPosition); var at = r.Area(me);
        if ((_placeNote -= dt) <= 0f) { _placeNote = 5f; Note($"  vaults {r.Seconds:0}s: {r.ReadCount}/3 read, open {r.OpenNow?.Kind.ToString() ?? "none"}, in {at?.Kind.ToString() ?? "hall"}, curtains {r.Curtains.Count(x => x.Down)}, letters {r.Stones.Count(x => x.Read)}, carved {r.Carved.Count(x => x.Read)}, loose {r.Loose().Count()}, hp {p.Health.Current:0}, at {me.Snapped(0.1f)}, kills {Kills}"); }
        if (_placeNote == 5f && r.Foes().Where(e => !e.FrozenByDirector).OrderBy(e => e.GlobalPosition.DistanceTo(p.GlobalPosition)).FirstOrDefault() is { } by) Note($"    nearest {by.Def.Id} {by.State} {by.GlobalPosition.DistanceTo(p.GlobalPosition):0.0} m at {r.ToLocal(by.GlobalPosition).Snapped(0.1f)}, held {string.Join("+", _held)}");
        bool near = r.Loose().Any(e => e.GlobalPosition.DistanceTo(p.GlobalPosition) < 2.6f) || r.Foes().Any(e => !e.FrozenByDirector && e.State is AiState.Windup or AiState.Strike && e.GlobalPosition.DistanceTo(p.GlobalPosition) < 3.2f);
        foes = r.Loose().OrderBy(e => e.GlobalPosition.DistanceTo(p.GlobalPosition)).ToList();
        void Tap(string a) => Hold(a, !_held.Contains(a));
        bool Key(VaultStair.Vault v, float side)
        {   // stand in the doorway's reach on the given side and turn it
            var spot = v.Dir * (VaultStair.DoorAtR + side);
            if ((spot - me).Length() > 0.7f && !Go(p, r.W(spot), 0.5f, dt)) { Hold(InputActions.Use, false); return false; }
            Tap(InputActions.Use); return true;
        }
        if (r.ReadCount == 3 && at == null) { Hold(InputActions.Use, false); Go(p, r.W(VaultStair.StairAt), 0.6f, dt); return true; }
        if (at == null)
        {
            if (near) { Hold(InputActions.Use, false); return false; }
            if (r.OpenNow is { } open && open.Read) { Key(open, -2f); return true; }
            if (r.OpenNow is { } go) { Hold(InputActions.Use, false); Go(p, r.W(me.Dot(go.Dir) > 6.2f ? go.Dir * 14f : go.Dir * 6.6f), 0.4f, dt); return true; }
            Key(r.Vaults.First(v => !v.Read), -2f); return true;
        }
        float t = me.Dot(at.Dir); bool floor = (me - at.Centre).Slide(Vector3.Up).Length() < VaultStair.RoomR - 0.4f;
        if (at.Read)
        {   // back out to the hall
            if (!at.Open) { Key(at, 2f); return true; }
            Hold(InputActions.Use, false); if (near) return false;
            Go(p, r.W(t > 14.4f && (me - at.Dir * t).Length() > 0.7f ? at.Dir * 14.2f : at.Dir * 6.2f), 0.4f, dt); return true;
        }
        if (VaultWay == "read" && at.Open && t > 10.4f && t < 13.6f && r.Seconds > 0f) { Key(at, 2f); return true; }
        Hold(InputActions.Use, false);
        if (!floor) { Go(p, r.W(at.Dir * 14.6f), 0.4f, dt); return true; }
        switch (at.Kind)
        {
            case VaultStair.Kind.Veil:
            {
                if (near) return false;
                var want = r.Waiting is { } w ? r.Curtains.First(x => x.Line == w.Line && x.Half != w.Half) : r.Curtains.Where(x => !x.Down).OrderBy(x => (x.At - me).Length()).First();
                if (want.Touching) { Go(p, r.W(at.Centre + (want.At - at.Centre) * 0.5f), 0.4f, dt); return true; }
                // round the ring, inside the curtains, and out to the one it wants: brushing another on the way would make that one the last to speak
                var a = me - at.Centre; var b = want.At - at.Centre; float turn = Mathf.Wrap(Mathf.Atan2(b.X, b.Z) - Mathf.Atan2(a.X, a.Z), -Mathf.Pi, Mathf.Pi);
                var to = Mathf.Abs(turn) < 0.35f ? want.At : at.Centre + a.Slide(Vector3.Up).Normalized().Rotated(Vector3.Up, Mathf.Sign(turn) * Mathf.Min(0.6f, Mathf.Abs(turn))) * (a.Length() > 5f ? 4.2f : 4f);
                Go(p, r.W(to), 0.3f, dt); return true;
            }
            case VaultStair.Kind.Sunscar:
            {
                if (VaultWay == "fire" && r.Stones.Where(x => !x.Read).OrderBy(x => (x.At - me).Length()).FirstOrDefault() is { } s) { if (Go(p, r.W(s.At + (at.Centre - s.At).Normalized() * 3f), 0.6f, dt)) Throw(p, Polarity.Thermal, r.W(s.At), dt); else _throwT = 0f; return true; }
                // beside the light, on its inner side and a little ahead of it: whatever follows walks through it
                var sun = (r.SunAt - at.Centre).Normalized().Rotated(Vector3.Up, 0.5f);
                if (near && foes.Any(e => r.ToLocal(e.GlobalPosition).DistanceTo(r.SunAt) > Constants.SunSpot)) return false;
                Go(p, r.W(at.Centre + sun * 3.4f), 0.5f, dt); return true;
            }
            default:
            {
                var s = r.Carved.Where(x => !x.Read).OrderByDescending(x => x.Load).ThenBy(x => (x.At - me).Length()).First();
                if (near) return false;
                Go(p, r.W(s.At), 0.5f, dt); return true;
            }
        }
    }

    /// <summary>12/31: the drill yard (Levels/DrillYard.cs). back: walks round a line that holds. ditch: stands with the ditch behind it when
    /// the line falls in, and steps aside. whistle: takes the whistle first, then plays ditch with it. fight: only the sword, from wherever it stands.</summary>
    bool DrillWalk(Campaign c, PlayerController p, ref List<EnemyAI> foes, float dt)
    {
        if (c.Yard is not { Live: true } r || !GodotObject.IsInstanceValid(r)) return false;
        var me = r.ToLocal(p.GlobalPosition); var up = r.Standing().OrderBy(e => e.GlobalPosition.DistanceTo(p.GlobalPosition)).ToList(); foes = up;
        if ((_placeNote -= dt) <= 0f) { _placeNote = 4f; Note($"  yard {r.Seconds:0}s: {r.Now} {(r.Formed ? "formed " : "")}{r.CallLeft:0.0}s, up {up.Count}, ditched {r.Ditched}, whistle {(r.Whistle ? "mine" : "his")}, blocked {r.Blocked}, shoved {r.Shoved}, coat {(r.CoatTaken ? "gone" : "kept")}, hp {p.Health.Current:0}, at {me.Snapped(0.1f)}"); }
        void Tap(string a) => Hold(a, !_held.Contains(a));
        bool Walk(Vector3 to, float near) => Go(p, r.W(to), near, dt) && (to - me).Slide(Vector3.Up).Length() < near + 0.1f;
        if (up.Count == 0) return false;
        if (me.Y < -0.6f) { Hold(InputActions.Use, false); if (me.Z < 7.6f || me.X > 11.5f) Walk(new(me.Z < 7.6f ? 12.4f : 12.4f, 0f, 9.2f), 0.5f); else Walk(new(8f, 0f, 9.2f), 0.4f); if (me.Z > 7.6f) Walk(new(7.5f, 0f, 9.2f), 0.4f); return true; }   // out by the steps
        if (DrillWay == "fight") { Hold(InputActions.Use, false); return false; }
        var mid = up.Aggregate(Vector3.Zero, (a, e) => a + r.ToLocal(e.GlobalPosition)) / up.Count; mid.Y = 0f; var face = r.Facing; var side = face.Cross(Vector3.Up).Normalized();
        if (DrillWay == "whistle" && !r.Whistle && r.Now != DrillYard.Call.March)
        {
            if (r.BehindCaptain) { Tap(InputActions.Use); return true; }
            var cap = DrillYard.CaptainAt; var from = me.X < cap.X ? -1f : 1f; Hold(InputActions.Use, false);
            Walk(me.Z > cap.Z - 0.4f && Mathf.Abs(me.X - cap.X) < 1.9f ? new(cap.X + from * 2.6f, 0f, cap.Z) : me.Z > cap.Z - 0.6f && Mathf.Abs(me.X - cap.X) > 3f ? new(cap.X + from * 2.4f, 0f, cap.Z - 1.4f) : cap + Vector3.Forward * 1.2f, 0.3f); return true;
        }
        bool lure = DrillWay is "ditch" or "whistle"; var brink = new Vector3(DrillYard.Edge - 0.8f, 0f, 0f);
        if (r.Now == DrillYard.Call.March)
        {   // out of its way, whichever side is nearer
            Hold(InputActions.Use, false); float off = (me - mid).Dot(side); if (Mathf.Abs(off) < up.Count * 0.75f + 1.2f && (me - mid).Dot(face) > -1f) { var to = mid + side * (off >= 0f ? 1f : -1f) * (up.Count * 0.75f + 2.2f) + face * (me - mid).Dot(face); to.X = Mathf.Min(to.X, DrillYard.Edge - 0.9f); to.Z = Mathf.Clamp(to.Z, -8.6f, 8.2f); Walk(to, 0.3f); return true; }
            return true;
        }
        if (r.Now == DrillYard.Call.Hold && !(lure && !(r.Mutiny && !r.Whistle && !r.CoatTaken) && face.X > 0.5f))
        {   // round behind the line, and at the nearest back
            Hold(InputActions.Use, false); var near = up[0]; var at = r.ToLocal(near.GlobalPosition); float ahead = (me - at).Dot(face);
            if (ahead < -0.5f) return false;
            float off = (me - mid).Dot(side), wide = up.Count * 0.75f + 1.3f; float s = off >= 0f ? 1f : -1f; var turn = mid + side * s * wide; if (turn.X > DrillYard.Edge - 0.8f || turn.X < DrillYard.West + 0.8f || Mathf.Abs(turn.Z) > 8.4f) { s = -s; turn = mid + side * s * wide; }
            if (Mathf.Abs(off) < wide - 0.5f && ahead > -0.5f) { Walk(turn + face * Mathf.Max(0.4f, Mathf.Min(ahead, 1.6f)), 0.4f); return true; }
            Walk(turn - face * 1.6f, 0.4f); return true;
        }
        if (lure)
        {   // the ditch at its back when they fall in; then to the side
            if (r.Now == DrillYard.Call.Loose && r.CallLeft > 3.4f && !(r.Whistle && (brink - me).Length() < 1.5f)) { if (r.Whistle) { Hold(InputActions.Use, false); Walk(brink, 0.5f); return true; } Hold(InputActions.Use, false); return false; }
            if (r.Now == DrillYard.Call.Loose || !r.Formed) { if ((me - brink).Slide(Vector3.Up).Length() > 0.9f) { Hold(InputActions.Use, false); Walk(brink, 0.4f); } else if (r.Whistle && r.Now == DrillYard.Call.Loose) Tap(InputActions.Use); else { Hold(InputActions.Use, false); Hold(InputActions.MoveForward, false); } return true; }
            Hold(InputActions.Use, false); var away = new Vector3(Mathf.Min(me.X, DrillYard.Edge - 1f), 0f, mid.Z > 0.5f ? -up.Count * 0.75f - 2.6f : up.Count * 0.75f + 2.6f); if (Walk(away, 0.5f) && r.Whistle) Tap(InputActions.Use); return true;
        }
        Hold(InputActions.Use, false); return false;
    }
    /// <summary>12/31: the causeway (Levels/Causeway.cs). span: gets past the Hulk so it is sent back over the span. pond: empties the pond and
    /// comes up behind the pavise. fight: only the sword, up the road.</summary>
    bool CauseWalk(Campaign c, PlayerController p, ref List<EnemyAI> foes, float dt)
    {
        if (c.Pond is not { Live: true } r || !GodotObject.IsInstanceValid(r)) return false;
        var me = r.L(p); var hk = r.HulkUp ? r.L(r.Hulk) : new Vector3(0f, 0f, -99f); foes = new[] { r.Hulk, r.Paviser }.Where(e => e != null && GodotObject.IsInstanceValid(e) && !e.Health.IsDead && !(e == r.Hulk && r.InPond)).OrderBy(e => e.GlobalPosition.DistanceTo(p.GlobalPosition)).ToList();
        if ((_placeNote -= dt) <= 0f) { _placeNote = 4f; Note($"  causeway {r.Seconds:0}s: span {(r.SpanDown ? "down" : "up")}, water {r.Water:0.0}, hulk {(r.HulkUp ? $"{r.Hulk.Health.Current:0} {r.Hulk.Brute}" : "dead")} at {hk.Snapped(0.1f)}{(r.InPond ? " in the pond" : "")}, paviser {(r.PaviserUp ? $"{r.Paviser.Health.Current:0} {r.Paviser.State}" : "dead")} {(r.Aware ? "aware" : "watching the road")}, orders {r.Orders}, behind {r.Behind}, hp {p.Health.Current:0}, at {me.Snapped(0.1f)}"); }
        void Tap(string a) => Hold(a, !_held.Contains(a));
        bool Walk(Vector3 to, float near) => Go(p, r.W(to), near, dt) && (to - me).Slide(Vector3.Up).Length() < near + 0.1f;
        bool Road(float z, float near)
        {   // along the road; over what is left of the span on the one beam that stays, squarely
            float side = me.Z > Causeway.SpanZ ? 1f : -1f, lip = Causeway.SpanZ + side * 3.6f; bool cross = r.SpanDown && (z > Causeway.SpanZ ? 1f : -1f) != side || r.SpanDown && Mathf.Abs(me.Z - Causeway.SpanZ) < 2.6f;
            if (!cross) return Walk(new(0f, 0f, z), near);
            if (Mathf.Abs(me.Z - Causeway.SpanZ) > 2.6f && Mathf.Abs(me.X - 1.4f) > 0.2f) { Go(p, r.W(new(1.4f, 0f, lip)), 0.15f, dt, false); return false; }
            Go(p, r.W(new(1.4f, 0f, Causeway.SpanZ + Mathf.Sign(z - Causeway.SpanZ) * 3.8f)), 0.15f, dt, false); return false;
        }
        if (r.Won)
        {
            bool in_ = me.Z < Causeway.Isle - 1f; if (Causeway.Down(me)) { Hold(InputActions.Use, false); Out(); return true; }
            if (in_ ? Walk(Causeway.SeatAt + new Vector3(0f, 0f, -1.4f), 0.4f) : Mathf.Abs(me.X) > 1.8f && me.Z > Causeway.Bank - 1f ? Walk(new(0f, 0f, Causeway.Bank + 1f), 0.4f) && false : Road(Causeway.Isle - 2f, 0.4f) && false) Tap(InputActions.Use); else Hold(InputActions.Use, false); return true;
        }
        bool wheel = CauseWay == "pond" && r.PaviserUp && r.Turns > 0 && me.Z > 0f && !Causeway.Down(me); if (!wheel) Hold(InputActions.Use, false);
        // out of the pond: to the island when it plays the pond, else back to the bank
        void Out()
        {
            float s = me.X >= 0f ? 1f : -1f; bool isle = CauseWay == "pond" && r.Water < 0.1f || me.Z < -8f;
            if (isle) Walk(Mathf.Abs(me.Z + 16.5f) > 0.8f ? new(s * 12.6f, 0f, -16.5f) : new(s * 4.6f, 0f, -16.5f), 0.4f);
            else Walk(Mathf.Abs(me.X - s * 6f) > 0.8f ? new(s * 6f, 0f, 5f) : new(s * 6f, 0f, Causeway.Bank + 1.4f), 0.4f);
        }
        if (Causeway.Down(me) || me.Y < -0.4f) { Out(); return true; }
        if (CauseWay == "fight") { if (foes.Count > 0 && (r.L(foes[0]) - me).Length() > 4f) { var to = r.L(foes[0]); if (to.Z > Causeway.Bank || me.Z < Causeway.Isle) Walk(to, 1f); else if (Mathf.Abs(me.X) > 1.6f && me.Z > Causeway.Bank - 1f) Walk(new(0f, 0f, Causeway.Bank + 1f), 1f); else Road(to.Z, 1f); return true; } return false; }
        if (CauseWay == "pond" && r.PaviserUp && me.Z > 0f)
        {   // the wheel before the Hulk is there, then down and round
            if (wheel) { if (Walk(Causeway.WheelAt + new Vector3(0f, 0f, 1.2f), 0.5f)) Tap(InputActions.Use); else Hold(InputActions.Use, false); return true; }
            Walk(Mathf.Abs(me.X - 6f) > 0.8f ? new(6f, 0f, 16f) : new(6f, 0f, 5f), 0.4f); return true;
        }
        if (CauseWay != "pond" && r.HulkUp && !r.InPond)
        {
            if (r.Hulk.Brute is EnemyAI.BrutePhase.ChargeWind or EnemyAI.BrutePhase.Charge)
            {   // over the span it will never arrive; anywhere else, out of its way
                if (hk.Z > Causeway.SpanZ && me.Z < Causeway.SpanZ - Causeway.SpanHalf) { Hold(InputActions.MoveForward, false); return true; }
                if (hk.DistanceTo(me) < 4f && r.Hulk.Brute == EnemyAI.BrutePhase.Charge) Tap(InputActions.Dodge); else Hold(InputActions.Dodge, false); return true;
            }
            Hold(InputActions.Dodge, false);
            if (me.Z > hk.Z)
            {   // it has to come off the road first; then round it and up the road
                if (hk.Z < Causeway.Bank + 0.6f) { Walk(new(-7.5f, 0f, 20.5f), 0.8f); return true; }
                float s = hk.X > 0f ? -1f : 1f; Walk(Mathf.Abs(hk.X) < 3f && Mathf.Abs(me.X - hk.X) < 3.4f && me.Z > hk.Z - 0.5f ? new(hk.X + s * 4.4f, 0f, me.Z) : me.Z > Causeway.Bank + 1f && Mathf.Abs(me.X) > 1.5f ? new(0f, 0f, Causeway.Bank + 0.8f) : new(0f, 0f, -2.2f), 0.5f); return true;
            }
            if (me.Z > Causeway.Bank - 0.5f && Mathf.Abs(me.X) > 1.5f) { Walk(new(0f, 0f, Causeway.Bank + 0.8f), 0.5f); return true; }
            Walk(new(0f, 0f, -2.2f), 0.4f); return true;
        }
        if (!r.PaviserUp) { return false; }
        var pv = r.L(r.Paviser);
        if (me.Z < Causeway.Isle && Mathf.Abs(me.X) > 1.2f && me.Z < pv.Z) { Walk(new(0f, 0f, -14.8f), 0.4f); return true; }
        if ((pv - me).Length() > 3.5f) { if (me.Z < pv.Z) Walk(pv, 2f); else if (Mathf.Abs(me.X) > 1.6f && me.Z > Causeway.Bank - 1f) Walk(new(0f, 0f, Causeway.Bank + 1f), 0.6f); else Road(pv.Z, 2f); return true; }
        return false;
    }

    /// <summary>12/31: the plaza door (Levels/PlazaDoor.cs). bar: pulls it on the beat. drum: over the wall, takes the drum and beats it. duel: over
    /// the wall and straight to Wade, his whole line round them. fight: pulls the bar at once and fights what walks in.</summary>
    bool _doorFought;
    bool DoorWalk(Campaign c, PlayerController p, ref List<EnemyAI> foes, float dt)
    {
        if (c.Gate4 is not { Live: true } r || !GodotObject.IsInstanceValid(r)) return false;
        var me = r.L(p); bool inside = me.Z > 0f; var up = r.Left.Where(m => m.S is PlazaDoor.St.Loose or PlazaDoor.St.Down).ToList(); void Tap(string a) => Hold(a, !_held.Contains(a));
        if ((_placeNote -= dt) <= 0f) { _placeNote = 5f; Note($"  door {r.Seconds:0}s: {(r.Open ? "open" : "shut")} bar {r.Bar:0.00}, left {r.Left.Count()} ({up.Count} loose or down), tied {r.Tied}, drummer {r.DrumBeats}, hulk {(r.HulkUp ? $"{r.Hulk.Health.Current:0}{(r.Loosed ? " loose" : "")}" : "dead")}, duel {r.Duel}, wade {(r.Wade != null && GodotObject.IsInstanceValid(r.Wade) ? $"{r.Wade.Health.Current:0}/{r.Wade.Health.MaxHealth:0}" : "-")}, hp {p.Health.Current:0}, me {me.Snapped(0.1f)}"); }
        if (r.Duel) { foes = foes.Where(e => e == r.Wade || !r.Line.Any(m => m.E == e)).ToList(); Hold(InputActions.Use, false); return false; }
        bool Walk(Vector3 to, float near) => Go(p, r.W(to), near, dt, (to - me).Length() > 3f) && (to - me).Slide(Vector3.Up).Length() < near + 0.1f;
        bool Cross(Vector3 to, float near)
        {   // to the other side of the wall: the door if it is open, else the stair or the crates
            if (inside == to.Z > 0f && me.Y < 1.5f) return Walk(to, near);
            if (me.Y > 1.5f) { Walk(new(me.X, 0f, inside && to.Z > 0f ? 6f : to.Z > 0f ? 5f : -4f), 0.4f); return false; }
            if (r.Open) { Walk(Mathf.Abs(me.X) > 1.8f ? new(0f, 0f, inside ? 3.6f : -3.6f) : new(0f, 0f, inside ? -3.6f : 3.6f), 0.4f); return false; }
            if (inside) Walk(Mathf.Abs(me.X - PlazaDoor.Stair.X) > 0.6f ? PlazaDoor.Stair : new(PlazaDoor.Stair.X, 0f, -3f), 0.4f); else Walk(new(0f, 0f, -4.5f), 1f);
            return false;
        }
        var near = up.Where(m => (r.L(m.E) - me).Length() < 6f && r.L(m.E).Z > 0f == inside).Select(m => m.E).ToList(); if (r.HulkUp && r.Loosed && r.L(r.Hulk).Z > 0f == inside) near.Add(r.Hulk);
        if (near.Count > 0) { foes = near.OrderBy(e => e.GlobalPosition.DistanceTo(p.GlobalPosition)).ToList(); Hold(InputActions.Use, false); _doorFought = true; return false; }
        if (_doorFought) { _doorFought = false; ReleaseAll(); p.Lock?.Release("fight bot: back to the door"); return true; }
        if (DoorWay == "duel") { Cross(PlazaDoor.WadeAt, 4f); return true; }
        if (r.HulkRuns && !r.Open && inside) { if (Walk(PlazaDoor.BarAt + new Vector3(0.9f, 0f, 0.5f), 0.4f) || me.DistanceTo(PlazaDoor.BarAt) < 1.8f) Tap(InputActions.Use); return true; }   // open it, and let the thing through
        if (r.HulkRan && r.HulkUp && !r.Loosed) { Walk(inside ? new(9f, 0f, 7f) : new(9f, 0f, -15f), 0.6f); return true; }
        if (r.Broken) { Cross(PlazaDoor.WadeAt, 4f); return true; }
        if (DoorWay == "drum" || r.Front < 0)
        {   // the drummer, then his drum
            if (r.DrumMan is { } d && GodotObject.IsInstanceValid(d.E) && !d.E.Health.IsDead && d.S != PlazaDoor.St.Held)
            {
                if (r.Front < 0 && r.HulkUp && r.DrumBeats) { Walk(PlazaDoor.BarAt + new Vector3(0.9f, 0f, 0.5f), 0.4f); return true; }   // the next beat brings the Hulk
                var at = r.L(d.E); if (inside != at.Z > 0f || (at - me).Length() > 3f) { Cross(at + new Vector3(me.X < 0f ? -1.5f : 1.5f, 0f, -0.2f), 0.6f); return true; }
                foes = new() { d.E }; _doorFought = true; return false;
            }
            if (r.Front < 0 && r.Loosed || r.Open && r.Front >= 0 && up.Count == 0 && inside) { if (up.Count > 0) { Cross(r.L(up[0].E), 2f); return true; } if (r.Loosed && r.HulkUp) { Cross(r.L(r.Hulk), 3f); return true; } }
            if (r.Front < 0 && !r.HulkUp) { if (up.Count > 0) Cross(r.L(up[0].E), 2f); return true; }
            if (Cross(PlazaDoor.DrumAt + new Vector3(0f, 0f, -1.4f), 0.4f) && (!r.Open || r.Front < 0)) Tap(InputActions.Use); else Hold(InputActions.Use, false);
            return true;
        }
        if (!r.Open && inside) { bool by = Walk(PlazaDoor.BarAt + new Vector3(0.9f, 0f, 0.5f), 0.4f) || me.DistanceTo(PlazaDoor.BarAt) < 1.8f;   // (a stone soldier can stand on the spot)
            if (by && (DoorWay == "fight" || r.Heaving)) Tap(InputActions.Use); else Hold(InputActions.Use, false); return true; }
        Hold(InputActions.Use, false); Cross(new(4.5f, 0f, 6f), 0.8f); return true;
    }

    int _otLeg = -1, _otStep; bool _otFought, _otDared; OutskirtsRace.Runner _otSeen;
    int _otOut; float _otStuck, _otBack, _otDodge; bool _otStepped;
    /// <summary>12/31: Overtime on the outskirts road (Levels/OutskirtsRace.cs). river: straight over the water, and Cassius is run down. road: by the bridge.
    /// foot: rides there, gets off and fights him.</summary>
    bool RideWalk(Campaign c, PlayerController p, ref List<EnemyAI> foes, float dt)
    {
        if (c.Outskirts is not { Live: true } r || !GodotObject.IsInstanceValid(r)) return false;
        var bike = r.Bike; var me = r.L(p); var y = OutskirtsRace.Yard(Mathf.Min(r.Leg, 2)); float s = -me.Z; float Far(Vector3 a) => new Vector2(a.X - me.X, a.Z - me.Z).Length(); void Tap(string a) => Hold(a, !_held.Contains(a));
        if ((_placeNote -= dt) <= 0f) { _placeNote = 3f; Note($"  outskirts {r.Seconds:0}s: leg {r.Leg} s {s:0} {(bike.Ridden ? $"{bike.Speed:0} m/s" : "on foot")}, windows {r.WindowsLit}, ward {r.Ward:0.00}, pack {string.Join(",", r.Pack.Where(x => x.Awake && !x.Lost && GodotObject.IsInstanceValid(x.E)).Select(x => $"{(x.Loose ? "l" : "")}{r.L(x.E).DistanceTo(me):0}"))}, caught {r.Caught} dodged {r.Dodged} shed {r.Shed} snags {r.Snags} bumps {bike.Bumps}, hp {p.Health.Current:0}"); }
        if (_otLeg != r.Leg) { _otLeg = r.Leg; _otStep = 0; }
        if (r.Done) { ReleaseAll(); return true; }
        if (!bike.Ridden)
        {
            var near = r.Pack.Where(x => !x.Lost).Select(x => x.E).Concat(r.Flyers.Select(x => x.E)).Concat(r.Ring).Where(e => Alive(e) && !e.FrozenByDirector && r.L(e).DistanceTo(me) < 12f).OrderBy(e => r.L(e).DistanceTo(me)).ToList(); if (RideWay == "foot" && Far(y) < 16f && Alive(r.Cassius)) near.Add(r.Cassius);
            if (r.Thrust is > 0.12f and < 0.5f && Far(y) < 9f && !_otStepped) { _otStepped = true; if (_rng.Randf() <= Skill) { ReleaseAll(); Hold(InputActions.MoveLeft, true); Hold(InputActions.Dodge, true); _otDodge = 0.3f; } }
            if (r.Thrust <= 0f) _otStepped = false; if ((_otDodge -= dt) > 0f) return true; if (_otDodge > -dt * 2f) { Hold(InputActions.MoveLeft, false); Hold(InputActions.Dodge, false); }
            if (near.Count > 0) { foes = near; _otFought = true; Hold(InputActions.Use, false); return false; }
            if (_otFought) { _otFought = false; ReleaseAll(); p.Lock?.Release("fight bot: back to the bike"); return true; }
            if (Go(p, bike.GlobalPosition, 1.3f, dt, false) || bike.Near(p)) Tap(InputActions.Use); return true;
        }
        if (p.Lock is { Locked: true }) p.Lock.Release("fight bot: riding"); Hold(InputActions.Use, false);
        // the way: along the road (or the old ford), then the lane, then at him
        bool ford = RideWay != "road" && s is > 535f and < 735f; Vector3 On(float at) => ford ? new(OutskirtsRace.FordX(at), 0f, -at) : OutskirtsRace.Road(at);
        var stops = r.Leg switch { 0 => new[] { OutskirtsRace.LaneOf(0).from, y }, 1 => new[] { OutskirtsRace.LaneOf(1).from + new Vector3(-2f, 0f, -8f), OutskirtsRace.LaneOf(1).to + new Vector3(0f, 0f, -9f), y }, _ => new[] { y + new Vector3(0f, 0f, 34f), y, y + new Vector3(-8.5f, 0f, -10f), y + new Vector3(-11f, 0f, 8f), y + new Vector3(-3f, 0f, 36f), y } };
        _otStep = Mathf.Min(_otStep, stops.Length - 1); var stop = stops[_otStep]; bool last = _otStep == stops.Length - 1; Vector3 to;
        if (!last && (stop == y ? r.RamRest > 0f || me.Z < y.Z - 2f : Far(stop) < 6f || _otStep == 0 && s > -stop.Z)) { _otStep++; return true; }
        if (_otStep == 0 && s + 18f < -stop.Z) to = On(s + 12f + bike.Speed * 0.35f); else to = stop;
        if (last && Far(y) < 5f && bike.Speed < 9f && RideWay != "foot") { _otStep = Mathf.Max(0, stops.Length - 2); if (Far(stops[_otStep]) < 12f) _otStep = Mathf.Max(0, _otStep - 1); }   // no run left: out and round again
        if (RideWay == "foot" && last && Far(y) < 13f) { Hold(InputActions.MoveForward, false); Hold(InputActions.MoveLeft, false); Hold(InputActions.MoveRight, false); Hold(InputActions.MoveBack, bike.Speed > 5f); if (bike.Speed <= 6f) Tap(InputActions.Use); return true; }
        if (r.Leg is 1 or 2 && _otStep == 0)
        {   // out of the yard by the way on, then the road
            var (gate, road) = OutskirtsRace.LaneOn(r.Leg - 1); if (me.Z < gate.Z || Far(gate) < 5f) _otOut = r.Leg; if (_otOut != r.Leg && Far(OutskirtsRace.Yard(r.Leg - 1)) < 24f) to = gate; else if (_otOut == r.Leg && me.Z > road.Z && Mathf.Abs(me.X - OutskirtsRace.RoadX(s)) > 5f) to = road;
        }
        if (_otStep == 0) foreach (var (at, rad) in r.InTheWay) if (-at.Z - s is > -2f and < 30f && Mathf.Abs(to.X - at.X) < rad + 2.2f && Mathf.Abs(On(-at.Z).X - at.X) < 6f) to.X = at.X + Mathf.Sign(On(-at.Z).X - at.X) * (rad + 2.4f);
        // stood against something: back off with the nose coming round, as anybody would
        if (bike.Speed > 5f || _otBack > 0f) _otStuck = 0f; else if ((_otStuck += dt) > 1.6f) { _otStuck = 0f; _otBack = 1.3f; }
        var line = to - me; float err = Mathf.Wrap(Mathf.Atan2(-line.X, -line.Z) - bike.Yaw, -Mathf.Pi, Mathf.Pi); Hold(InputActions.MoveLeft, err > 0.05f); Hold(InputActions.MoveRight, err < -0.05f);
        if ((_otBack -= dt) > 0f) { Hold(InputActions.MoveForward, false); Hold(InputActions.MoveBack, true); Hold(InputActions.Jump, false); return true; }
        bool sharp = Mathf.Abs(err) > 0.75f && bike.Speed > 11f, brake = sharp, kick = false;
        if (r.Pack.FirstOrDefault(x => x.Tell > 0f) is { } sp)
        {   // one is about to spring: seen or not, then brake or kick
            if (_otSeen != sp) { _otSeen = sp; _otDared = _rng.Randf() <= Skill; }
            if (_otDared) { if (sp.Tell < 0.14f) kick = true; }
        }
        else _otSeen = null;
        foreach (var st in r.Strands) { float gap = me.Z - st.At.Z; if (gap > 0f && gap < bike.Speed * 0.3f && me.X > st.X0 - 0.6f && me.X < st.X1 + 0.6f && _rng.Randf() <= Skill) kick = true; }
        Hold(InputActions.MoveForward, !brake); Hold(InputActions.MoveBack, brake); Hold(InputActions.Jump, kick && !_held.Contains(InputActions.Jump)); return true;
    }

    bool _scafFought;
    /// <summary>12/31: the Cult's scaffold (Levels/CultScaffold.cs). decks: cuts both lashings. fight: takes the stairs.</summary>
    bool ScaffoldWalk(Campaign c, PlayerController p, ref List<EnemyAI> foes, float dt)
    {
        if (c.Works is not { Live: true } r || !GodotObject.IsInstanceValid(r)) return false;
        var me = r.L(p); int lv = r.LevelOf(me); float st = CultScaffold.Step; void Tap(string a) => Hold(a, !_held.Contains(a));
        if ((_placeNote -= dt) <= 0f) { _placeNote = 5f; Note($"  scaffold {r.Seconds:0}s: level {lv}, up {string.Join(",", r.Standing.Select(f => $"{f.E.Def.Id.Replace("thrall_", "")}{(f.Awake ? "!" : "")}@{f.Level}:{f.E.Health.Current:0}"))}, slid {r.Slid} crushed {r.Crushed}, hp {p.Health.Current:0}, me {me.Snapped(0.1f)}"); }
        bool Walk(Vector3 to, float near) => Go(p, r.W(to), near, dt, false) && (to - me).Slide(Vector3.Up).Length() < near + 0.15f;
        var up = r.Standing.Where(f => f.Awake && (f.Level == lv || r.L(f.E).DistanceTo(me) < 4f && Mathf.Abs(r.L(f.E).Y - me.Y) < 1.4f) && f.E.State != AiState.Dead).OrderBy(f => f.E.GlobalPosition.DistanceTo(p.GlobalPosition)).Select(f => f.E).ToList();
        if (up.Count > 0) { foes = up; Hold(InputActions.Use, false); _scafFought = true; return false; }
        if (_scafFought) { _scafFought = false; ReleaseAll(); p.Lock?.Release("fight bot: back to the scaffold"); return true; }
        bool decks = ScaffoldWay == "decks"; var d0 = r.Decks[0]; var d1 = r.Decks[1];
        if (lv == 0 && me.Y < 0.4f && r.Standing.FirstOrDefault(f => f.Level == 0) is { } low && !d0.Down) { Walk(r.L(low.E), 3f); Hold(InputActions.Use, false); return true; }
        if (decks && !d0.Down && me.Y < 0.4f) { if (Walk(d0.Lash + new Vector3(-0.9f, 0f, 0.6f), 0.5f)) Tap(InputActions.Use); else Hold(InputActions.Use, false); return true; }
        Hold(InputActions.Use, false);
        if (me.Z > -8.8f && me.Y < st - 0.25f)
        {   // up to the ledge: the slope if the deck is down, else the stair
            float x = d0.Down ? Mathf.Clamp(me.X, -5f, 7f) : -9f; if (me.Y < 0.4f && Mathf.Abs(me.X - x) > 0.5f && me.Z < 2.5f && !d0.Down && me.X > -7.6f) { Walk(new(me.X, 0f, 3.2f), 0.4f); return true; }
            if (me.Y < 0.4f && !d0.Down && Mathf.Abs(me.X - x) > 0.5f) { Walk(new(x, 0f, 2.6f), 0.4f); return true; }
            Walk(new(x, 0f, -10f), 0.4f); return true;
        }
        if (me.Y < st + 0.4f && me.Z > -9.2f) { Walk(new(Mathf.Clamp(me.X, -7f, 7f), 0f, -10f), 0.4f); return true; }
        if (decks && !d1.Down && me.Y < st + 0.4f) { if (Walk(d1.Lash + new Vector3(0.9f, 0f, 0.3f), 0.5f)) Tap(InputActions.Use); return true; }
        if (d1.Down && me.Z > -12.2f && me.Y < st + 0.5f) { Walk(me.X > -5.6f && me.Z < -10.4f ? new(me.X, 0f, -9.7f) : me.X > -5.6f ? new(-6.4f, 0f, -9.7f) : new(-6.4f, 0f, -12.8f), 0.4f); return true; }   // round the foot of the stair
        if (!d1.Down && me.Z < -12.2f && me.Y < 2f * st - 0.3f) { Walk(me.X > -6f ? new(-6.4f, 0f, -13f) : new(-6.4f, 0f, -10f), 0.4f); return true; }   // it came down under the second deck
        if (me.Z > -12.2f && me.Y < 2f * st - 0.3f && !d1.Down)
        {   // the second stair runs along the ledge
            if (me.Y < st + 0.3f && me.X > -4.8f && Mathf.Abs(me.Z + 11.2f) > 0.4f || me.Y < st + 0.3f && me.X < -5.4f && Mathf.Abs(me.Z + 11.2f) > 0.3f) { Walk(me.X > -4.8f ? new(-6f, 0f, -9.7f) : new(-6f, 0f, -11.2f), 0.3f); return true; }
            Walk(new(9f, 0f, -11.2f), 0.4f); return true;
        }
        if (Walk(CultScaffold.DoorAt + new Vector3(0f, 0f, 0.6f), 0.7f)) Tap(InputActions.Use); return true;
    }

    bool _ringFought;
    /// <summary>12/31: the gallery over the core (Levels/CoreRing.cs). crystal: strikes a cluster as a Hulk comes past, then finishes it, and leaves.
    /// fight: walks up to them. all: the same as crystal, and then every line is cut. sneak: once round the ring and out.</summary>
    bool RingWalk(Campaign c, PlayerController p, ref List<EnemyAI> foes, float dt)
    {
        if (c.Gallery is not { Live: true } r || !GodotObject.IsInstanceValid(r)) return false;
        var me = r.L(p); void Tap(string a) => Hold(a, !_held.Contains(a)); var up = r.Standing.OrderBy(h => h.E.GlobalPosition.DistanceTo(p.GlobalPosition)).ToList();
        if ((_placeNote -= dt) <= 0f) { _placeNote = 5f; Note($"  gallery {r.Seconds:0}s: hulks {string.Join(",", up.Select(h => $"{h.E.Health.Current:0}/{h.E.Health.MaxHealth:0}{(h.Awake ? "!" : "")}"))}, feeding {r.Feeding.Count()}, bursts {r.Bursts} hit {r.Hit}, hp {p.Health.Current:0}, me {me.Snapped(0.1f)}"); }
        float A(Vector3 v) => Mathf.Atan2(v.X, v.Z);
        bool Walk(Vector3 to, float near)
        {   // round the shaft, not across it
            float a = A(me), turn = Mathf.Wrap(A(to) - a, -Mathf.Pi, Mathf.Pi); var next = Mathf.Abs(turn) > 0.5f ? CoreRing.Round(a + Mathf.Sign(turn) * 0.4f, 11f) : to;
            return Go(p, r.W(next), Mathf.Abs(turn) > 0.5f ? 0.3f : near, dt, Mathf.Abs(turn) > 0.5f) && Mathf.Abs(turn) <= 0.5f && (to - me).Slide(Vector3.Up).Length() < near + 0.2f;
        }
        if (up.FirstOrDefault(h => h.Awake) is { } hot || RingWay == "fight" && up.Count > 0 && (hot = up[0]) != null) { if (r.L(hot.E).DistanceTo(me) > 5f && !hot.Awake) { Hold(InputActions.Use, false); Walk(r.L(hot.E), 2f); return true; } foes = up.Where(h => h.Awake || h == hot).Select(h => h.E).ToList(); Hold(InputActions.Use, false); _ringFought = true; return false; }
        if (up.Count == 0) p.ClearCrouch(); if (_ringFought) { _ringFought = false; ReleaseAll(); p.Lock?.Release("fight bot: back to the gallery"); return true; }
        if (up.Count > 0 && RingWay != "sneak")
        {
            if (up.FirstOrDefault(h => h.E.State == AiState.Stunned) is { } sat) { foes = new() { sat.E }; Hold(InputActions.Use, false); _ringFought = true; return false; }
            if (r.Crystals.FirstOrDefault(x => x.Hum > 0f && x.At.DistanceTo(me) < 4.4f) is { } loud) { p.ClearCrouch(); Hold(InputActions.Use, false); Walk(CoreRing.Round(A(loud.At) + 0.7f, 9.2f), 0.4f); return true; }
            // behind the nearest one, and the cluster it is about to pass
            var h0 = up[0]; var hp0 = r.L(h0.E); float ha = A(hp0); var ahead = r.Crystals.Where(x => !x.Spent && x.Hum <= 0f).OrderBy(x => Mathf.Wrap(A(x.At) - ha, 0f, Mathf.Tau)).FirstOrDefault(); if (ahead == null) { foes = new() { h0.E }; _ringFought = true; return false; }
            float gap = Mathf.Wrap(A(ahead.At) - ha, 0f, Mathf.Tau) * CoreRing.Path; if (gap < 12f && !p.Movement.IsCrouching) Tap(InputActions.Duck); else Hold(InputActions.Duck, false); if (Walk(CoreRing.Round(A(ahead.At), 8.6f), 1f) && gap < 6.4f) Tap(InputActions.Use); else Hold(InputActions.Use, false); return true;
        }
        if (RingWay == "all" && r.Feeding.OrderBy(d => d.At.DistanceTo(me)).FirstOrDefault() is { } door) { if (Walk(door.In, 0.8f) || (door.At - me).Slide(Vector3.Up).Length() < 3f) Tap(InputActions.Use); else Hold(InputActions.Use, false); return true; }
        if (r.Seconds < 3f) { Walk(CoreRing.Round(0.7f, 11f), 0.6f); return true; }
        if (Walk(CoreRing.StairAt + new Vector3(0f, 0f, -0.6f), 0.8f)) Tap(InputActions.Use); else Hold(InputActions.Use, false); return true;
    }

    bool _gateFought;
    /// <summary>12/31: a district gate (Levels/DistrictGate.cs). ground: waits at the post and uses the ground when they are on it. fight: only the sword.</summary>
    bool GateWalk(Campaign c, PlayerController p, ref List<EnemyAI> foes, float dt)
    {
        if (c.Outer is not { Live: true } r || !GodotObject.IsInstanceValid(r)) return false;
        var me = r.L(p); void Tap(string a) => Hold(a, !_held.Contains(a)); var up = r.Standing.OrderBy(f => f.E.GlobalPosition.DistanceTo(p.GlobalPosition)).ToList();
        if ((_placeNote -= dt) <= 0f) { _placeNote = 5f; Note($"  gate {r.Here} {r.Seconds:0}s: wave {r.Wave}/{r.WaveCount}, gate {r.Gate:0.00}, up {string.Join(",", up.Select(f => $"{f.Kind.Replace("beast_", "")}{(f.Loose ? "!" : "")}@{r.L(f.E).Z:0}:{f.E.Health.Current:0}/{f.E.Health.MaxHealth:0}"))}, used {r.Used}, caught {r.Caught}, hp {p.Health.Current:0}, me {me.Snapped(0.1f)}"); }
        bool Walk(Vector3 to, float near) => Go(p, r.W(to), near, dt, (to - me).Length() > 3f) && (to - me).Slide(Vector3.Up).Length() < near + 0.1f;
        var on = up.Where(f => DistrictGate.On(r.L(f.E))).ToList(); bool wait = GateWay == "ground" && r.Ready && (r.Here == DistrictGate.Ground.Lake || r.Wave >= 2 || r.Wave < 1) && !up.Any(f => f.Loose && r.L(f.E).DistanceTo(me) < 6f) && !up.Any(f => r.L(f.E).Z > DistrictGate.B + 1f);
        if (wait)
        {
            bool by = Walk(DistrictGate.PostAt, 0.7f); bool now = r.Here == DistrictGate.Ground.Mountains ? up.Any(f => r.L(f.E).Z is > DistrictGate.A - 4f and < DistrictGate.A + 3f) : on.Count > 0 && on.Count >= Mathf.Min(2, up.Count);
            if (by && now && (r.Here != DistrictGate.Ground.Plains || r.WindOut)) Tap(InputActions.Use); else Hold(InputActions.Use, false); return true;
        }
        Hold(InputActions.Use, false);
        var near = up.Where(f => r.L(f.E).Z > DistrictGate.B - 2f || f.Loose || f.E.State == AiState.Stunned).ToList();
        if (near.Count > 0) { if (r.L(near[0].E).DistanceTo(me) > 6f) { Walk(r.L(near[0].E), 3f); return true; } foes = near.Select(f => f.E).ToList(); _gateFought = true; return false; }
        if (_gateFought) { _gateFought = false; ReleaseAll(); p.Lock?.Release("fight bot: back to the gate"); return true; }
        Walk(new(0f, 0f, 2f), 1.5f); return true;
    }

    bool _yardFought;
    /// <summary>12/31: the castle yard (Levels/CastleYard.cs). hold: plants both standards in the ways whose fires sink. trap: lets them in and
    /// shuts the way behind them. fight: leaves the standards where they stand.</summary>
    bool YardWalk(Campaign c, PlayerController p, ref List<EnemyAI> foes, float dt)
    {
        if (c.Yard4 is not { Live: true } r || !GodotObject.IsInstanceValid(r)) return false;
        var me = r.L(p); void Tap(string a) => Hold(a, !_held.Contains(a));
        if ((_placeNote -= dt) <= 0f) { _placeNote = 5f; Note($"  yard {r.Seconds:0}s: rush {r.Rush}, up {r.Standing.Count()} ({r.Standing.Count(f => f.In)} in), wall {r.AtTheWall}, cut {r.CutOff}, thrown {r.Thrown}, held {string.Join("", r.Ways.Select(w => r.Held(w) ? "1" : "0"))}, boss {(r.Boss is { } b && GodotObject.IsInstanceValid(b.E) ? $"{b.E.Health.Current:0}/{b.E.Health.MaxHealth:0}" : "-")}, hp {p.Health.Current:0}, me {me.Snapped(0.1f)}"); }
        bool Walk(Vector3 to, float near) => Go(p, r.W(to), near, dt, (to - me).Length() > 3f) && (to - me).Slide(Vector3.Up).Length() < near + 0.1f;
        var up = r.Standing.Where(f => f.In).Select(f => f.E).OrderBy(e => e.GlobalPosition.DistanceTo(p.GlobalPosition)).ToList();
        bool trap = YardWay == "trap" && up.Count > 0 && r.CutOff == 0;
        if (up.Count > 0 && !trap && r.Carried == null) { foes = up; Hold(InputActions.Use, false); _yardFought = true; return false; }
        if (_yardFought) { _yardFought = false; ReleaseAll(); p.Lock?.Release("fight bot: back to the yard"); return true; }
        if (YardWay != "fight")
        {
            var want = trap ? r.Ways.Where(w => r.Standing.Any(f => f.In && f.By == w)).ToList() : r.Ways.Where(w => w.Warn > 0f && (YardWay == "hold" || r.Rush > 0)).ToList();
            if (r.Boss != null || r.Rush >= 3) want.Clear();
            want = want.Where(w => !r.Standards.Any(s => s.Holds == w)).OrderBy(w => w.At.DistanceTo(me)).ToList();
            if (r.Carried != null) { if (want.Count == 0) { Tap(InputActions.Use); return true; } if (Walk(want[0].In, 0.8f)) Tap(InputActions.Use); else Hold(InputActions.Use, false); return true; }
            if (want.Count > 0 && r.Standards.Where(s => s.Holds == null || s.Holds.Warn <= 0f && !r.Standing.Any(f => f.By == s.Holds && !f.In)).OrderBy(s => s.At.DistanceTo(me)).FirstOrDefault() is { } take) { if (Walk(take.At, 1.2f)) Tap(InputActions.Use); else Hold(InputActions.Use, false); return true; }
        }
        Hold(InputActions.Use, false); if (r.Rush >= 3) { Walk(r.Open.In - r.Open.Out * 2f, 1f); return true; }
        Walk(new(0f, 0f, 1f), 1.5f); return true;
    }

    bool _sickFought;
    /// <summary>12/31: the infected street (Levels/InfectedStreet.cs). drains: shuts the three covers, then fights what stays. lines: walks up to
    /// each Warden with people behind him. duel: straight to Hessa. In the Clear answer every way but duel knocks at the doors and lights the street.</summary>
    bool SickWalk(Campaign c, PlayerController p, ref List<EnemyAI> foes, float dt)
    {
        if (c.Sick is not { Live: true } r || !GodotObject.IsInstanceValid(r)) return false;
        var me = r.L(p); void Tap(string a) => Hold(a, !_held.Contains(a)); bool Alive(EnemyAI e) => e != null && GodotObject.IsInstanceValid(e) && !e.Health.IsDead;
        if ((_placeNote -= dt) <= 0f) { _placeNote = 5f; Note($"  street {r.Seconds:0}s: shut {r.ShutCount}, inside {r.Inside}, lost {r.Lost}, freed {r.Freed}, lines {string.Join(",", r.Lines.Select(l => l.S + (l.LeadLoose ? "!" : "")))}, foes {r.Foes.Count()}, duel {r.Duel}, hessa {(Alive(r.Hessa) ? $"{r.Hessa.Health.Current:0}/{r.Hessa.Health.MaxHealth:0}" : "-")}, calls {(Alive(r.Hessa) ? r.Hessa.Calls : 0)}, hp {p.Health.Current:0}, me {me.Snapped(0.1f)}"); }
        bool Walk(Vector3 to, float near) => Go(p, r.W(to), near, dt, (to - me).Length() > 3f) && (to - me).Slide(Vector3.Up).Length() < near + 0.1f;
        var up = r.Foes.Where(e => !e.FrozenByDirector).OrderBy(e => e.GlobalPosition.DistanceTo(p.GlobalPosition)).ToList();
        if (r.Duel && up.Count(e => e != r.Hessa) == 0 && r.Drains.FirstOrDefault(d => d.Open) is { } odd && Alive(r.Hessa) && r.Hessa.WavesLeft != 0 && !r.Hessa.Talking && SickWay != "duel") { if (Walk(odd.At, 1.3f)) Tap(InputActions.Use); return true; }
        if (up.Count > 0 && (r.Duel || r.L(up[0]).DistanceTo(me) < 7f)) { foes = up; Hold(InputActions.Use, false); _sickFought = true; return false; }
        if (_sickFought) { _sickFought = false; ReleaseAll(); p.Lock?.Release("fight bot: back to the street"); return true; }
        if (SickWay != "duel" && r.How == InfectedStreet.Stance.Clear && !r.Burning)
        {
            if (r.Houses.Where(h => h.People > 0).OrderBy(h => h.Door.DistanceTo(me)).FirstOrDefault() is { } ho) { if (Walk(ho.Step, 0.8f)) Tap(InputActions.Use); else Hold(InputActions.Use, false); return true; }
            if (r.CanLight) { if (Walk(InfectedStreet.BasketAt + new Vector3(1.4f, 0f, 0f), 0.4f)) Tap(InputActions.Use); else Hold(InputActions.Use, false); return true; }
        }
        if (SickWay == "drains" && r.Drains.Where(d => d.Open).OrderBy(d => d.At.DistanceTo(me)).FirstOrDefault() is { } dr) { if (Walk(dr.At + new Vector3(-Mathf.Sign(dr.At.X) * 1.2f, 0f, 0f), 0.5f)) Tap(InputActions.Use); else Hold(InputActions.Use, false); return true; }
        Hold(InputActions.Use, false);
        if (SickWay != "duel" && r.Leading.Where(l => !l.LeadLoose).OrderByDescending(l => l.S == InfectedStreet.Do.March).ThenBy(l => r.L(l.Lead).DistanceTo(me)).FirstOrDefault() is { } line) { Walk(r.L(line.Lead) + new Vector3(0f, 0f, -2f), 0.6f); return true; }
        if (Alive(r.Hessa) && !r.Duel) { Walk(InfectedStreet.HessaAt, 4f); return true; }
        if (up.Count > 0) { Walk(r.L(up[0]), 3f); return true; }
        return true;
    }

    /// <summary>12/31: the night at the monastery (Levels/Monastery.cs). lamps: dark but for one, bar the door, then the ice. fire: the
    /// same, and burns the hall. bell: rings and fights what comes. fight: only the sword.</summary>
    bool MonWalk(Campaign c, PlayerController p, ref List<EnemyAI> foes, float dt)
    {
        if (c.Cloister is not { Live: true } r || !GodotObject.IsInstanceValid(r)) return false;
        var me = r.ToLocal(p.GlobalPosition); Monastery.Room At(Monastery.Hall h) => r[h];
        Vector3 L(EnemyAI e) => r.ToLocal(e.GlobalPosition);
        var up = r.Foes().Where(e => !r.Held(e)).OrderBy(e => e.GlobalPosition.DistanceTo(p.GlobalPosition)).ToList();
        if ((_placeNote -= dt) <= 0f) { _placeNote = 5f; Note($"  cloister {r.Seconds:0}s: wave {r.Wave}, pages {r.Pages}, up {up.Count}, held {r.Foes().Count(r.Held)}, lamps {string.Join("", r.Rooms.Select(x => x.Lit ? "1" : "0"))}, drowned {r.Drowned}, burnt {r.BurntIn}, bar {(r.BarBroken ? "broken" : r.Barred ? r.Bar.ToString("0.00") : "up")}, ice {(r.IceOpen ? "open" : "shut")}, in {string.Join(",", up.Select(e => $"{e.Def.Id.Replace("thrall_", "")}:{(r.RoomOf(L(e))?.Kind.ToString() ?? "yard")}{(e.HasMeta("calm") ? "" : "!")}"))}, hp {p.Health.Current:0}, at {me.Snapped(0.1f)}, kills {Kills}"); }
        foes = up;
        void Tap(string a) => Hold(a, !_held.Contains(a));
        bool Walk(Vector3 to, float near) => Go(p, r.W(r.Via(me, to)), r.Via(me, to).DistanceTo(to) < 0.1f ? near : 0.4f, dt) && (to - me).Slide(Vector3.Up).Length() < near + 0.1f;
        bool Lamp(Monastery.Room x) { if (Walk(x.LampAt - x.Dir * 1.2f, 0.45f)) Tap(InputActions.Use); else Hold(InputActions.Use, false); return true; }
        bool angry = up.Any(e => !e.HasMeta("calm") && e.GlobalPosition.DistanceTo(p.GlobalPosition) < 5f);
        bool Fight() { Hold(InputActions.Use, false); return false; }
        if (MonWay == "fight") { if (up.Count == 0) { Walk(new(0f, 0f, 5f), 1f); return true; } if (r.RoomOf(L(up[0])) != r.RoomOf(me) || L(up[0]).DistanceTo(me) > 5f) { Walk(L(up[0]), 2f); return true; } return Fight(); }
        if (angry) return Fight();
        bool thieves = up.Any(e => r.RoomOf(L(e))?.Kind == Monastery.Hall.Rite), wardenUp = up.Contains(r.Warden);
        bool Bell() { if (Walk(new(0f, 0f, me.Z < 0f ? -2.1f : 2.1f), 0.5f)) Tap(InputActions.Use); else Hold(InputActions.Use, false); return true; }
        if (thieves) return Bell();
        if (MonWay == "bell") { if (up.Count > 0 && L(up[0]).Length() < 6f && L(up[0]).DistanceTo(me) < 5f) return Fight(); return Bell(); }
        if (At(Monastery.Hall.Rite).Lit) return Lamp(At(Monastery.Hall.Rite));
        var hall = At(Monastery.Hall.Planks); var pool = At(Monastery.Hall.Cistern);
        bool hallOpen = !r.HallBurnt && !r.BarBroken && r.Fire <= 0f;
        if (hallOpen && !r.Barred)
        {
            if (pool.Lit && r.Wave < 2) return Lamp(pool);
            if (!hall.Lit && !up.Any(e => r.RoomOf(L(e)) == hall)) return Lamp(hall);
            int inside = up.Count(e => r.RoomOf(L(e)) == hall && L(e).X < -Monastery.Half - 1.2f);
            if (inside >= Mathf.Min(3, up.Count) && inside > 0) { if (Walk(new(-Monastery.Half + 1.5f, 0f, 0f), 0.5f)) Tap(InputActions.Use); else Hold(InputActions.Use, false); return true; }
            Hold(InputActions.Use, false); Walk(new(-Monastery.Half + 3f, 0f, 5.5f), 0.8f); return true;
        }
        if (MonWay == "fire" && r.Barred && r.Fire <= 0f) { if (Walk(new(-Monastery.Half + 6f, 0f, 0f), 0.8f)) Throw(p, Polarity.Thermal, r.W(hall.Door + Vector3.Up), dt); else _throwT = 0f; Hold(InputActions.Use, false); return true; }
        if (!r.IceOpen && !pool.Lit && !up.Any(e => r.RoomOf(L(e)) == pool)) return Lamp(pool);
        if (r.RoomOf(me) == pool) { Walk(new(8f, 0f, -7f), 0.8f); Hold(InputActions.Use, false); return true; }
        if (up.Count > 0 && up.Count <= 2 && r.Wave >= Constants.MonWaves && !up.Any(e => r.RoomOf(L(e)) == pool)) { if (L(up[0]).DistanceTo(me) > 4f) { Hold(InputActions.Use, false); Walk(L(up[0]), 2f); return true; } return Fight(); }
        Hold(InputActions.Use, false); Walk(new(8f, 0f, -7f), 0.8f); return true;
    }
}
