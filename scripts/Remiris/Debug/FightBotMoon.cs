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

/// <summary>12/31: the bot in the moon prison (Story/CampaignMoon.cs), with the player's own buttons: the cold wall, the scaffold's ladders, the
/// ramp, the landing, and one place's act in the window room. --ending-way=auto|stair|saiya|seal|seal:NAME|iron|iron:GROUP|tether|seam|wait.
/// --story-set=flag,flag (and grammar=70, ws:overtime_lost=1, dead for the five priests) gives a run that starts late what a whole game would have earned.</summary>
public sealed partial class FightBot
{
    public string EndingWay = Way("--ending-way", "auto");
    bool _storySet; string _moonLeg = "", _moonActed = ""; StepWalker _moonWalk; int _moonTries, _moonRung = -1, _moonPuppet; float _legT, _pressRest; int _gameSeen = -1; bool _gameRead;
    static readonly Polarity[] StairOrder = { Polarity.Thermal, Polarity.Kinetic, Polarity.Electrostatic, Polarity.Aqua, Polarity.Resonant, Polarity.Gravitational, Polarity.Luminous };

    void SetStory()
    {
        if (_storySet) return;
        _storySet = true;
        if (LateStart.Apply() is { Length: > 0 } set) Note($"story set for this run: {set}");
        Note($"starts at Soul level {Remiris.Skills.SoulProgress.Level}");
    }

    /// <summary>On foot to a point of the prison, by a route a body can take. True once there.</summary>
    bool MoonTo(Campaign c, PlayerController p, string leg, Vector3 at, float dt, bool leaps = false)
    {
        if (_moonLeg != leg) { _moonLeg = leg; _moonTries = 0; _legT = 0f; _moonWalk?.Release(); _moonWalk = null; ReleaseAll(); }
        _legT += dt; WalkSeconds += dt; var place = c.Tower ?? c.Moon;
        if (_moonWalk == null)
        {
            if ((_pressRest -= dt) > 0f) return false;
            if (_moonTries++ > 8)
            {   // a walk no body can do is a finding: say so, and be put there
                WalkStucks.Add($"moon {leg}"); Note($"  STUCK in the prison on the way to {leg}: me {place.ToLocal(p.GlobalPosition).Snapped(0.1f)} to {place.ToLocal(at).Snapped(0.1f)}"); p.TeleportTo(at + Vector3.Up * 0.1f, p.Rotation.Y); Teleports++; _moonTries = 0; return false;
            }
            var path = BodyPath.Find(place, p.GlobalPosition, at, new[] { p.GetRid() }, most: 80000, leaps: leaps);
            if (!path.Found) { Note($"  no way to {leg}: {path.Why(at)}"); _pressRest = 1f; return false; }
            ReleaseAll(); _moonWalk = new StepWalker(path.Steps) { High = 0.5f };
        }
        if (_moonWalk.Done) { _moonWalk.Release(); return true; }
        if (!_moonWalk.Tick(p, dt)) { _moonWalk.Release(); _moonWalk = null; _pressRest = 0.3f; }
        return false;
    }
    void MoonStop() { _moonWalk?.Release(); _moonWalk = null; _moonLeg = ""; }

    int _towerFalls = -1; float _towerT; bool _towerTop, _towerOn;
    /// <summary>12/31: the ring tower: up to the Flame's head, up the stair, over the pieces, and through the ring.</summary>
    bool TowerWalk(Campaign c, PlayerController p, float dt)
    {
        if (c.Tower is not { } lv || !GodotObject.IsInstanceValid(lv) || lv.Kit is not RingTowerKit k || p.CutsceneLock) return false;
        if (string.IsNullOrEmpty(lv.CurrentRoom) && k.Dark <= 0f) return true;
        if (_inFight) { _inFight = false; ReleaseAll(); p.Lock?.Release("fight bot: fight over"); }
        _towerT += dt;
        if (!StoryFlags.Has("moon.gate_opened")) { MoonTo(c, p, "the tower door", k.FlameAt - lv.GlobalBasis.Z * 1.6f, dt); return true; }
        if (_towerFalls != k.Falls)
        {   // from the last landing, or from the door
            if (!_towerOn) { var foot = k.Way[0].At; if (!MoonTo(c, p, "the stair", foot, dt)) return true; _towerOn = true; }
            else Note($"  fell off the ring tower, {k.Falls} so far");
            _towerFalls = k.Falls; ReleaseAll(); _moonWalk?.Release(); _moonWalk = k.Walker(p, k.WayFrom(p.GlobalPosition)); _moonLeg = "climb";
        }
        if (_moonWalk is { Done: false })
        {
            if (!_moonWalk.Tick(p, dt)) { Note($"  stuck on the ring tower at {(p.GlobalPosition.Y - k.Base):0.0} m: {_moonWalk.Where(p)}"); WalkStucks.Add("ring tower"); _moonWalk.Release(); p.TeleportTo(k.Checkpoint + Vector3.Up * 0.3f, p.Rotation.Y); Teleports++; _towerFalls = -1; }
            return true;
        }
        if (!_towerTop) { _towerTop = true; Note($"  at the top of the ring tower after {_towerT:0} s, {k.Falls} falls"); }
        if (MoonTo(c, p, "the ring", k.GateAt - (k.GateAt - k.Landings[^1]).Normalized() * 1.2f, dt)) { _pressRest -= dt; Hold(InputActions.Use, Mathf.PosMod(_pressRest, 0.6f) > 0.3f); }
        return true;
    }

    bool MoonWalk(Campaign c, PlayerController p, ref List<EnemyAI> foes, float dt)
    {
        if (c.Moon is not { } lv || !GodotObject.IsInstanceValid(lv) || lv.Kit is not MoonKit k || c.Fighting || p.CutsceneLock || c.Works != null) return false;
        var me = p.GlobalPosition;
        if (foes.Count > 0 && (foes.Any(Boss) || foes.Any(e => e.GlobalPosition.DistanceTo(me) < 9f && Mathf.Abs(e.GlobalPosition.Y - me.Y) < 2f))) { MoonStop(); return false; }
        foes = new();
        if (string.IsNullOrEmpty(lv.CurrentRoom)) return true;   // still being put down inside
        if (_inFight) { _inFight = false; ReleaseAll(); p.Lock?.Release("fight bot: fight over"); Note($"  over in {_fightT:0.0} s (the prison)"); }
        Vector3 W(string room, float x, float y, float z) => lv.World(lv.Data.RoomById(room), new Vector3(x, y, z));
        if ((_placeNote -= dt) <= 0f) { _placeNote = 10f; Note($"  prison: {lv.CurrentRoom} at {lv.ToLocal(me).Snapped(0.1f)} on the way to '{_moonLeg}' {_legT:0}s '{c.Objective}' '{c.Ui?.Prompt}'"); }
        if (StoryFlags.Has(Campaign.FlagMoonWindow)) return Window(c, p, k, lv, dt);
        if (StoryFlags.Has(Campaign.FlagMoonWalked))
        {   // Cassius's talk and fight are the story's own; past him the door stands open
            if (lv.CurrentRoom == "moon_door_landing" && !StoryFlags.Has("campaign.priest.dead.cassius")) { MoonStop(); return false; }
            MoonTo(c, p, "the window room", W("moon_last_room", 0f, 0f, 4f), dt); return true;
        }
        if (string.IsNullOrEmpty(lv.CurrentRoom)) return true;   // still being put down inside
        switch (lv.CurrentRoom)
        {
            case "moon_gate": MoonTo(c, p, "the cold wall", W("moon_hall1", 0f, 0f, 36f), dt); return true;
            case "moon_hall1":
                if (!k.WallOpen) { if (MoonTo(c, p, "the cold wall", W("moon_hall1", 0f, 0f, 36f), dt)) Throw(p, Polarity.Luminous, W("moon_hall1", 0f, 1.2f, 39.8f), dt, 4.5f, 5.5f); return true; }
                goto case "moon_hall2";
            case "moon_hall2":
            {
                var rungs = lv.Ladders.Where(l => l.Kind == "ladder").OrderBy(l => l.Bottom.Y).ToList(); float y = lv.ToLocal(me).Y;
                if (_moonRung >= 0)
                {
                    var l = rungs[_moonRung]; var to = (lv.ToGlobal(l.Top) - me) with { Y = 0f }; _legT += dt;
                    if (to.LengthSquared() > 0.04f) p.Rotation = new Vector3(0f, Mathf.Atan2(-to.X, -to.Z), 0f);
                    Hold(InputActions.MoveForward, true);
                    if (y >= l.Top.Y - 0.05f && lv.OnLadder == null || _legT > 25f) { Hold(InputActions.MoveForward, false); if (_legT > 25f) Note($"  could not climb {l.Id}"); _moonRung = -1; MoonStop(); }
                    return true;
                }
                int next = rungs.FindIndex(l => y < l.Top.Y - 0.5f);
                if (next < 0) { MoonTo(c, p, "the ramp's foot", W("moon_hall3", 0f, 0f, 2f), dt); return true; }
                if (lv.OnLadder == rungs[next] || MoonTo(c, p, "ladder " + (next + 1), lv.ToGlobal(rungs[next].Bottom), dt)) { _moonWalk?.Release(); _moonRung = next; _legT = 0f; _moonWalk = null; }
                return true;
            }
            default: MoonTo(c, p, "the landing", W("moon_door_landing", 0f, 0f, 3f), dt); return true;
        }
    }

    /// <summary>One tap of Use, then a pause.</summary>
    bool TapUse(float dt) { bool was = _held.Contains(InputActions.Use); if (was) { Hold(InputActions.Use, false); _pressRest = 0.8f; return true; } if ((_pressRest -= dt) <= 0f) Hold(InputActions.Use, true); return false; }

    bool Window(Campaign c, PlayerController p, MoonKit k, Blockout lv, float dt)
    {
        var e = k.Endings; if (e.Committed != "" || EndingPlaces.Chosen.Length > 0) { if (_moonActed != "done") { _moonActed = "done"; Note($"  ENDING chosen: {EndingPlaces.Chosen} at {e.Committed}"); } MoonStop(); return false; }
        bool Open(string id) => EndingPlaces.Of(id) is { } pl && EndingPlaces.Answers(pl);
        string way = e.RefusalsSaid > 0 ? "auto" : EndingWay;   // it said no: take a place that answers, as a player would, or wait when none does (1/1: it stood there for good)
        if (way == "auto") way = Open("stair_of_seven") ? "stair" : Open("seal_stone") ? "seal" : Open("iron_ring") && e.HasTokens("companions") ? "iron" : Open("tether_line") ? "tether" : "wait";
        if (_moonActed.Length == 0) p.Caster.HearCasts(lv, (pol, _, end, _, hit) => { if (way.StartsWith("s") && !e.StairLit) Note($"   cast {pol} from {lv.ToLocal(p.GlobalPosition).Snapped(0.1f)} landed {lv.ToLocal(end).Snapped(0.1f)} hit={hit} socket {lv.ToLocal(e.Sockets[Mathf.Min(6, e.SocketsLit)]).Snapped(0.1f)}"); });
        if (_moonActed != way) { _moonActed = way; Note($"  the window room: going for '{way}'"); }
        var middle = lv.World(lv.Data.RoomById("moon_last_room"), new Vector3(0f, 0f, 30f));
        Vector3 By(string id, float r) => e.Spots[id].At + (middle - e.Spots[id].At).Normalized() * r;
        bool Near(Vector3 at, float r) => (at - p.GlobalPosition).Slide(Vector3.Up).Length() < r;
        if (_moonPuppet > 0) { if (--_moonPuppet == 0) { Hold(InputActions.Context, false); Hold(InputActions.Dodge, false); Hold(InputActions.MoveBack, false); } return true; }
        if (c.Celestial is { } cf && GodotObject.IsInstanceValid(cf) && cf.Body is { } body && GodotObject.IsInstanceValid(body) && BossTell(p, new() { body }, out var tell, out float left) && left <= (tell.dodge ? Constants.FightBotDodgeLead : Constants.FightBotParryLead))
        {   // the puppet's slap: read and answered as any boss's, hands off the work for a moment
            _bossAnswered = true;
            if (_rng.Randf() <= Skill)
            {
                _moonWalk?.Release(); ReleaseAll(); FaceTo(p, body.GlobalPosition); _moonPuppet = 6;
                if (tell.dodge) { Hold(InputActions.MoveBack, true); Hold(InputActions.Dodge, true); Dodges++; } else { Hold(InputActions.Context, true); Parries++; BossParries++; }
                return true;
            }
            Missed++;
        }
        string name = way.Contains(':') ? way[(way.IndexOf(':') + 1)..] : ""; way = way.Split(':')[0];
        switch (way)
        {
            case "stair" or "saiya":
                if (!e.StairLit)
                {
                    var at = e.Sockets[e.SocketsLit]; var down = (e.Sockets[0] - e.Sockets[^1]).Slide(Vector3.Up).Normalized();
                    // up as they light, a step behind: that is how the stair asks to be climbed
                    var foot = e.SocketsLit == 0 ? (e.Sockets[0] + down * 4f) with { Y = middle.Y } : e.Sockets[e.SocketsLit - 1]; string leg = e.SocketsLit == 0 ? "the stair's foot" : "step " + e.SocketsLit;
                    if (_moonLeg != leg || !Near(foot, 1.5f) || Mathf.Abs(foot.Y - p.GlobalPosition.Y) > 1f) { if (_moonLeg == leg && _moonWalk?.Done == true) _moonWalk = null; if (!MoonTo(c, p, leg, foot, dt, true)) return true; }
                    _moonWalk?.Release(); bool pour = StairOrder[e.SocketsLit] == Polarity.Aqua; Throw(p, StairOrder[e.SocketsLit], at + Vector3.Up * 0.1f, dt, pour ? 4f : 0.15f, pour ? 4.6f : 0.8f); return true;
                }
                if (way == "saiya" && p.GlobalPosition.Y > middle.Y + 1f) { MoonStop(); Go(p, e.Sockets[0] + (e.Sockets[0] - e.Sockets[^1]).Slide(Vector3.Up).Normalized() * 4f, 0.5f, dt, false); return true; }   // back down the steps
                if (way == "saiya") { Hold(InputActions.MoveForward, _moonWalk != null && _held.Contains(InputActions.MoveForward)); if (c.WindowBody("saiya") is { } s && MoonTo(c, p, "Saiya", s + (p.GlobalPosition - s).Slide(Vector3.Up).Normalized() * 1.6f, dt, true)) TapUse(dt); return true; }
                if (Near(e.Sockets[^1], 0.9f) && Mathf.Abs(e.Sockets[^1].Y - p.GlobalPosition.Y) < 1.2f) { _moonWalk?.Release(); Throw(p, StairOrder[e.GivenUp.Count], e.Sockets[^1] + Vector3.Up * 0.05f + (e.Sockets[^1] - e.Sockets[0]).Slide(Vector3.Up).Normalized() * 0.5f, dt, 0.15f, 0.9f); return true; }
                // a stair that was lit already (the last run of all) is climbed a step at a time, as one that lights on the way up is
                int on = -1; for (int i = 0; i < e.Sockets.Count; i++) if (Near(e.Sockets[i], 1.7f) && Mathf.Abs(e.Sockets[i].Y - p.GlobalPosition.Y) < 1.2f) on = i;
                if (on < 0 && p.GlobalPosition.Y > middle.Y + 1f && _moonLeg.StartsWith("climb")) { MoonTo(c, p, _moonLeg, e.Sockets[int.Parse(_moonLeg["climb ".Length..])], dt, true); return true; }   // between two of them
                if (on < 0 && !Near(e.Sockets[0] + (e.Sockets[0] - e.Sockets[^1]).Slide(Vector3.Up).Normalized() * 4f, 1.5f) && !_moonLeg.StartsWith("climb")) { MoonTo(c, p, "the stair's foot", (e.Sockets[0] + (e.Sockets[0] - e.Sockets[^1]).Slide(Vector3.Up).Normalized() * 4f) with { Y = middle.Y }, dt, true); return true; }
                int next = Mathf.Min(on + 1, e.Sockets.Count - 1);
                if (MoonTo(c, p, $"climb {next}", e.Sockets[next], dt, true)) MoonStop();
                return true;
            case "seal" when name.Length > 0:
                if (e.CompanionInRing == name) { MoonTo(c, p, "out of the ring", By("seal_stone", LevelTuning.SealRing + 3f), dt); return true; }
                if (c.WindowBody(name) is { } b && MoonTo(c, p, name, b + (e.Spots["seal_stone"].At - b).Slide(Vector3.Up).Normalized() * 1.6f, dt)) TapUse(dt);
                return true;
            case "seal" or "tether":
            {
                string id = way == "seal" ? "seal_stone" : "tether_line";
                if (_moonLeg == id && Near(e.Spots[id].At, LevelTuning.SealReach * 0.9f)) { _moonWalk?.Release(); Hold(InputActions.MoveForward, false); FaceTo(p, e.Spots[id].At); Hold(InputActions.Use, true); if ((_pressRest -= dt) <= 0f) { _pressRest = 2f; Note($"  hands on {id}: seal {e.SealHeld:0.0} s, tether {e.TetherHeld:0.0} s, games {c.Celestial?.Games?.Played ?? 0} caught {c.Celestial?.Games?.CaughtBy ?? 0}"); }
                    if (c.Celestial?.Games is { Current.Length: > 0 } gm)
                    {   // one of its games: a player who reads it answers with the power that beats it, one hand on the stone
                        if (_gameSeen != gm.Played) { _gameSeen = gm.Played; _gameRead = _rng.Randf() <= Skill; }
                        if (_gameRead && CelestialSins.ByGame(gm.Current) is { } sin && Labyrinths.Holds(sin.Pol)) { Throw(p, sin.Pol, e.Spots[id].At + Vector3.Up * 0.5f, dt); return true; }
                    }
                    RingDone(); return true; }
                Hold(InputActions.Use, false); if (_moonLeg == id && _moonWalk?.Done == true) _moonWalk = null;   // thrown off it: walk back
                MoonTo(c, p, id, By(id, LevelTuning.SealReach * 0.7f), dt); return true;
            }
            case "iron": if (MoonTo(c, p, "the iron ring", By("iron_ring", 1.2f), dt)) TapUse(dt); return true;
            case "seam":
            {   // empty hands, then straight in
                if (e.Armed()) { if ((_pressRest -= dt) <= 0f) { _pressRest = 1f; Note("  hands full at the seam: emptied from the bag"); p.Inventory.Unequip(Remiris.Inventory.EquipSlot.LeftHand); p.Inventory.Unequip(Remiris.Inventory.EquipSlot.RightHand); } return true; }
                var s = e.Spots["black_seam"]; var into = (s.To - s.At).Slide(Vector3.Up).Normalized();
                if (_moonLeg != "in the seam") { if (MoonTo(c, p, "the seam", s.At - into * 2f, dt)) { MoonStop(); _moonLeg = "in the seam"; } return true; }
                Go(p, s.To, 0.3f, dt, false); return true;
            }
        }
        MoonStop(); ReleaseAll(); return true;   // wait: the window closes the story by itself when nothing answers
    }
}
