using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Story;
using Remiris.Systems;
using Remiris.World;

namespace Remiris.Debugging;

/// <summary>12/31: the whole loop of rebuilding a district, in one game. After every block the bot looks at what its district got for it:
/// prices, families at the empty doors, light in their windows, a room to sit down in, and the jobs that open with the stage, which it takes
/// and does. Halfway it saves and loads for real. Whatever does not add up is a line that starts with WRONG.</summary>
public sealed partial class BlockBot
{
    bool _city, _back, _away; float _awayT; int _brought, _wrong, _jobsDone; SideStreets _ss => _kit.Lanes;
    void Wrong(string s) { _wrong++; Note("    WRONG " + s); }
    static int Empties(string d) => Enumerable.Range(0, SideStreets.Houses.Count).Count(i => SideStreets.Houses[i].District == d && SideStreets.Empty(i));
    /// <summary>What the goods that are always on a counter cost together (the rare one changes with the days).</summary>
    static int Price(string d) => (Merchants.Of(d)?.Items ?? new()).Select(i => Merchants.PriceOf(d, i.Item)).DefaultIfEmpty(0).Sum();
    static string Look() => string.Join(" ", SideStreets.Houses.Select(h => h.District).Distinct().OrderBy(d => d).Select(d => $"{d}:{CityWorks.DistrictStage(d)}/{Empties(d)}/{SideStreets.StreetPrice(d):0.00}")) + " " + string.Join(" ", SideStreets.Jobs.Select(j => SideStreets.StateOf(j))) + $" lit {WorldHome.Kit?.Lanes?.LitHouses}";

    IEnumerator<object> City()
    {
        var ids = _kit.CityBlocks.Where(b => _ids == null || _ids.Contains(b.Data.Id)).Select(b => b.Data.Id).ToList(); if (_back) ids.Reverse();
        var districts = SideStreets.Houses.Select(h => h.District).Distinct().ToList(); var price0 = districts.ToDictionary(d => d, Price); Note($"at first: {Purse.Marks} marks, {districts.Sum(Empties)} empty houses. {Look()}");
        var again = new HashSet<string>();
        for (int i = 0; i < ids.Count; i++)
        {
            var b = _kit.CityBlocks.First(x => x.Data.Id == ids[i]); string d = b.Data.District; int stage = CityWorks.DistrictStage(d), empty = Empties(d), purse = Purse.Marks; float ease = SideStreets.StreetPrice(d);
            yield return Play(b);
            if (!CityWorks.BlockFull(b.Data.Id) && b.Data.People.Select(p => CityWorks.WaitsOn(b.Data.Id, p)).FirstOrDefault(t => t.Length > 0) is { } why && again.Add(b.Data.Id)) { Note($"    {b.Data.Name} waits for somebody, and the page says why: {why} The bot comes back to it."); ids.Add(b.Data.Id); yield return After(b, stage, empty, ease, purse, price0[d], true); if (i == ids.Count / 2) yield return SaveAndLoad(); continue; }
            yield return After(b, stage, empty, ease, purse, price0[d]);
            if (i == ids.Count / 2) yield return SaveAndLoad();
        }
        // a week with nobody about: nothing that was won is lost
        string was = Look(); for (int n = 0; n < 7; n++) { CityClock.SkipTo(8f); yield return Pause(1f); } if (Look() != was) Wrong($"a week later it is {Look()}, and it was {was}");
        if (_ids == null)
        {
            foreach (var d in districts) if (CityWorks.DistrictStage(d) < 3 || Empties(d) > 0) Wrong($"{d} ends at stage {CityWorks.DistrictStage(d)} with {Empties(d)} empty houses");
            foreach (var j in SideStreets.Jobs) if (j.Stage > 0 && SideStreets.StateOf(j) < SideStreets.Done) Wrong($"the job {j.Id} was never done ({SideStreets.StateOf(j)})");
        }
        Note($"THE CITY: {ids.Distinct().Count()} blocks, {_jobsDone} jobs, {_brought} marks brought from outside, {Purse.Marks} left, {_wrong} things wrong. {Look()}");
    }

    IEnumerator<object> After(DistrictBlock b, int stage0, int empty0, float ease0, int purse0, int price0, bool part = false)
    {
        string d = b.Data.District; if (!part && !CityWorks.BlockFull(b.Data.Id)) { Wrong($"{b.Data.Name} was not filled"); yield break; }
        _p.Health.Heal(9999f); yield return Pause(1f); int stage = CityWorks.DistrictStage(d), empty = Empties(d), back = 0; float ease = SideStreets.StreetPrice(d); for (int n = stage0 + 1; n <= stage; n++) back += SideStreets.Families(d, n);
        Note($"    {d}: stage {stage0} to {stage}, empty houses {empty0} to {empty}, prices x{ease0:0.00} to x{ease:0.00} (a counter's goods {price0} to {Price(d)}), marks {purse0} to {Purse.Marks}");
        if (stage <= stage0 && part) yield break; if (stage <= stage0) Wrong($"{d} is no further on"); if (empty0 - empty != back) Wrong($"{back} families should be back and {empty0 - empty} are"); if (ease >= ease0) Wrong("prices did not ease"); if (Price(d) > price0) Wrong("goods cost more than at first");
        if (_ss.Kin.Count == 0) Wrong("no family homes");
        foreach (var r in _ss.Kin.Where(r => r.House.District == d && r.Fam.Stage > stage0 && r.Fam.Stage <= stage).ToList()) yield return Visit(r);
        foreach (var j in SideStreets.Jobs.Where(j => j.Stage > 0 && j.Stage <= stage && SideStreets.StateOf(j) == 0 && SideStreets.Houses[SideStreets.HomeDefs.First(h => h.Id == j.Giver).House].District == d).ToList())
            for (int tries = 0; tries < 3 && SideStreets.StateOf(j) < SideStreets.Done; tries++) { yield return Job(j); if (tries == 2 && SideStreets.StateOf(j) < SideStreets.Done) Wrong($"the job {j.Id} could not be done: state {SideStreets.StateOf(j)}, prompt '{_ss.LifePrompt}'"); }
    }

    Vector3 At(SideStreets.Resident r, float x, float z) => _ss.ToGlobal(r.Frame * new Vector3(x, 0.3f, z));
    IEnumerator<object> Wait(float most, System.Func<bool> until) { for (; most > 0f && !until(); most -= _dt) { if (!First(null)) _pilot.ReleaseAll(); yield return null; } }

    /// <summary>In at the door of a family that has come back, on foot, and down at their table.</summary>
    IEnumerator<object> Visit(SideStreets.Resident r)
    {
        CityClock.SkipTo(20f); Hop(At(r, 0f, 9f), 0f); _p.Health.Heal(9999f); yield return Wait(12f, () => r.Body != null && r.At == "table" && r.Way.Count == 0);
        yield return Go(() => At(r, 0f, 5.6f), 0.9f); yield return Wait(3f, () => r.Home.Open); if (!r.Home.Open) { Wrong($"the {r.Fam.Name} family's door stays shut"); yield break; }
        int stuck = _stucks; yield return Go(() => At(r, 0f, 2.6f), 0.7f); yield return Go(() => At(r, -0.7f, 0.9f), 0.6f); yield return Wait(4f, () => _ss.LifePrompt.Contains("Eat with"));
        bool asked = _ss.LifePrompt.Contains("Eat with"); int m = CityClock.Minutes; yield return Press(); yield return Pause(0.4f); bool ate = CityClock.Minutes - m >= 20;
        yield return Go(() => At(r, 0f, 2.6f), 0.7f); yield return Go(() => At(r, 0f, 7f), 0.9f);
        if (!asked || !ate || r.Other == null || _stucks > stuck) Wrong($"the {r.Fam.Name} family: asked {asked}, ate {ate}, both in {r.Other != null}, stuck {_stucks - stuck}"); else Note($"    sat down with {r.Def.Name} and {r.Fam.With.First}");
    }

    /// <summary>Up to somebody at their table in the evening, and through the talk they have.</summary>
    IEnumerator<object> TalkTo(SideStreets.Resident r)
    {
        CityClock.SkipTo(20f); Hop(At(r, 0f, 9f), 0f); yield return Wait(15f, () => r.Body != null && r.At == "table" && r.Way.Count == 0); yield return Go(() => At(r, 0f, 5.6f), 0.9f); yield return Wait(3f, () => r.Home.Open);
        yield return Go(() => At(r, 0f, 2.4f), 0.7f); yield return Go(() => _ss.ToGlobal(r.Pos), 1.5f); yield return Press(); yield return Wait(1f, () => _kit.Talk.Running); yield return Wait(25f, () => !_kit.Talk.Running); yield return Pause(0.3f);
        yield return Go(() => At(r, 0f, 2.6f), 0.7f); yield return Go(() => At(r, 0f, 7f), 0.9f);
    }

    IEnumerator<object> Job(SideStreets.LaneJob j)
    {
        var giver = _ss.ResidentOf(j.Giver); int purse = Purse.Marks, dead = _deaths; float hurt = _hurt; _p.Health.Heal(9999f);
        if (SideStreets.StateOf(j) == 0) yield return TalkTo(giver); if (SideStreets.StateOf(j) == 0) { Note($"    {j.Id}: not taken, '{_p.LastMessage}'"); yield break; }
        if (j.Kind == "round")
            for (int n = 0; n < 6 && SideStreets.ThingNow is { } s; n++) { var to = _ss.ToGlobal(SideStreets.PlaceAt(j.Places[s.At])); Hop(to, to.DistanceTo(_p.GlobalPosition)); yield return Go(() => to, 0.8f); yield return Press(); yield return Pause(0.3f); }
        if (j.Kind == "guard")
        {
            CityClock.SkipTo(j.Night ? 22f : 12f); Hop(At(giver, 2.4f, 6.8f), 0f); float t = 0f;
            while (t < 240f && SideStreets.StateOf(j) == SideStreets.Asked && _deaths == dead) { t += _dt; if (!First(null)) { if (_ss.JobFoes.Count == 0 && ((At(giver, 2.4f, 6.8f) - _p.GlobalPosition) with { Y = 0f }).Length() > 5f) yield return Go(() => At(giver, 2.4f, 6.8f), 2f); else _pilot.ReleaseAll(); } yield return null; }
        }
        if (_deaths != dead) { Note($"    {j.Id}: lost the fight, and tries again"); yield break; }
        yield return TalkTo(j.To.Length > 0 ? _ss.ResidentOf(j.To) : giver);
        if (SideStreets.StateOf(j) >= SideStreets.Done) { _jobsDone++; Note($"    did {j.Id} for {giver.Def.Name}: {Purse.Marks - purse} marks, hurt {_hurt - hurt:0}"); } else Note($"    {j.Id}: not finished, state {SideStreets.StateOf(j)}, '{_p.LastMessage}'");
    }

    // ---------------------------------------------------------------- a real save and a real load
    IEnumerator<object> SaveAndLoad()
    {
        _pilot.ReleaseAll(); Hop(_b.ToGlobal(new Vector3(-_b.Data.Length * 0.5f - 6f, 0f, 0f)), 0f); yield return Pause(2f); string was = Look(), why = SaveSystem.SaveHere("slot1"); if (why.Length > 0) { Wrong("no save: " + why); yield break; }
        string at = _b.Data.Id; _b = null; _away = true; _awayT = 0f; if (!SaveSystem.Load("slot1", _tree)) { _away = false; Wrong("no load"); yield break; }
        while (_away) yield return null; for (float s = 6f; s > 0f; s -= _dt) yield return null; _b = _kit.CityBlocks.First(x => x.Data.Id == at); yield return Pause(2f);
        if (Look() != was) Wrong($"after the load it is {Look()}, and it was {was}"); else Note("    saved and loaded: everything as it was");
    }

    void Reattach(PlayerController p, RegionKit kit)
    {
        if (p == _p || kit == _kit || (_awayT += _dt) < 2f) return;
        _p = p; _kit = kit; _away = false; p.Health.OnDamaged += (amt, _) => _hurt += amt;
    }
}
