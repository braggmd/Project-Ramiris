using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Systems;
using Remiris.World;

namespace Remiris.Story;

/// <summary>The city's guards and witnesses on the Ring (v10: the one crime system). This node only finds who saw what and
/// which guard reaches the player; every number, the heat, the warrant level, fines, cell nights, repeats and the dead who
/// remember live in <see cref="LawDriver"/> (data/law/crimes.json and levels.json), so saves and the rest of the city read one
/// law. A crime only counts when someone sees it: a guard reports at once, anyone else needs time to reach a guard.
/// Staying out of the guards' sight long enough lets heat drain. A guard who reaches a wanted player settles it.
/// Off by default: --law turns it on (the city switch-on is plan job 12).</summary>
public partial class Law : Node
{
    public static bool Enabled;
    public static Law Current { get; private set; }
    public float Heat => LawDriver.Heat;
    public int Level => LawDriver.Wanted;
    public int Witnessed { get; private set; }
    public int Unseen { get; private set; }
    public int Reports { get; private set; }
    public int Settled { get; private set; }
    /// <summary>v9 co-op: settlements a guard made by reaching player 2.</summary>
    public int SettledSeat2 { get; private set; }
    public int CellNights { get; private set; }
    public int FinesOwed => LawDriver.FinesOwed;
    /// <summary>District the Ring's reports are filed under (repeats in one district the same day count a quarter).</summary>
    public string District = "lumen_ring";
    /// <summary>Marks the guard took from the purse at the last settling.</summary>
    public int LastPaid { get; private set; }
    public string Last { get; private set; } = "";
    public int Pending => _pending.Count;
    public event Action<string> Notice;

    readonly List<(string crime, float t, string who)> _pending = new();
    PlayerController _p;
    float _unseenT, _assaultCool;
    readonly Random _rng = new();

    public static Law Attach(Node root, PlayerController p)
    {
        var l = new Law { Name = "Law", _p = p };
        root.AddChild(l);
        return l;
    }

    public override void _EnterTree() { Current = this; PropertyLaw.Hook(); }
    public override void _ExitTree() { if (Current == this) Current = null; }

    static bool IsGuard(RingFolk.Person who) => who.Role.Contains("Guard");

    /// <summary>The player did something unlawful at this spot. Returns true when someone saw it.</summary>
    public bool Commit(string crime, Vector3 at)
    {
        if (LawDriver.Crimes.Count == 0) LawDriver.Load();
        if (!LawDriver.Crimes.ContainsKey(crime)) { Last = $"unknown crime {crime}"; return false; }
        var seen = RingFolk.Instance?.NearestOut(at, Constants.LawWitnessRange * Deeds.WitnessReach(District));
        if (seen == null) { Unseen++; Rumour(crime); Last = $"{crime}: nobody saw"; return false; }
        Witnessed++;
        Remiris.Systems.Coaching.Say("wanted");   // 12/09 coaching reader: the first crime someone sees
        var who = seen.Value.who;
        bool guard = IsGuard(who);
        float wait = LawDriver.Witness(crime, guard, null, _rng);
        if (wait < 0f) { Rumour(crime); Last = $"{crime}: {who.Name} saw, but not who"; LawDriver.Say("guard", "unknown"); return true; }
        if (!guard && wait > 0f)
        {   // 12/30: a street that trusts the player lets small things go; one that has turned its back runs for the Guard
            if (Deeds.LooksAway(crime, District, who.Name) is { Length: > 0 } away) { LookedAway++; Last = $"{crime}: {who.Name} looked away"; Notice?.Invoke(away); return true; }
            wait *= Deeds.ReportHaste(District);
        }
        if (crime == "arson") LawDriver.Say("fire_brigade", "stop");   // systems lane 12/10: the voices of the law (AmbientLines)
        if (wait <= 0f) { if (Level == 0) LawDriver.Say("guard", "watch"); Report(crime, who.Name, guard); }
        else { _pending.Add((crime, wait, who.Name)); Last = $"{crime}: {who.Name} saw and is going for a guard"; Notice?.Invoke($"{who.Name} saw that."); LawDriver.Say("witness", Level >= 3 ? "scared" : "report"); }
        return true;
    }

    /// <summary>12/30: small crimes a friendly street let go.</summary>
    public int LookedAway { get; private set; }
    /// <summary>It happened and nobody can say who: the street still talks about it.</summary>
    void Rumour(string crime) { if (Deeds.Crimes.TryGetValue(crime, out var kind)) Deeds.Note(kind, District, Deeds.Know.Secret); }

    void Report(string crime, string who, bool guardSaw = false)
    {
        Reports++;
        _unseenT = 0f;
        LawDriver.Report(crime, District, CityClock.Day, guardSaw);
        Last = $"{crime}: reported by {who}, heat {Heat:0}, level {Level}";
        var row = LawDriver.LevelFor(Heat);
        if (row != null) Notice?.Invoke($"{row.Name}: the Ring Guard has your description.");
    }

    public override void _Process(double delta) => Step((float)delta);

    public void Step(float d)
    {
        for (int i = _pending.Count - 1; i >= 0; i--)
        {
            var (crime, t, who) = _pending[i];
            t -= d;
            if (t <= 0f) { _pending.RemoveAt(i); Report(crime, who); }
            else _pending[i] = (crime, t, who);
        }
        if (_p == null || !IsInstanceValid(_p)) return;
        var folk = RingFolk.Instance;
        // v9 co-op: one warrant for the pair. Either player's blade is an assault, either one seen keeps the heat up,
        // and a guard who reaches either one settles it for both.
        var seats = IsInsideTree() ? Remiris.Coop.CoopWorld.Seats(GetTree(), _p) : new List<PlayerController> { _p };

        // a blade swung beside a citizen is an assault
        _assaultCool = Mathf.Max(0f, _assaultCool - d);
        foreach (var s in seats)
            if (_assaultCool <= 0f && s.SwingActive && folk?.NearestOut(s.GlobalPosition, Constants.LawAssaultReach) != null)
            { _assaultCool = Constants.LawAssaultCooldown; Commit("assault", s.GlobalPosition); }

        if (Heat <= 0f) return;
        foreach (var s in seats)
        {
            var at = s.GlobalPosition;
            var near = folk?.NearestOut(at, Constants.LawGuardSight, IsGuard);
            if (near == null) continue;
            _unseenT = 0f; LawDriver.Seen();
            var to = near.Value.body.GlobalPosition - at; to.Y = 0f;
            if (Level >= 1 && to.Length() <= Constants.LawArrestRange) { if (!s.IsSeat1) SettledSeat2++; Settle(near.Value.who.Name); }
            return;
        }
        _unseenT += d;
        if (Level > 0 && _unseenT >= 2f) Remiris.Systems.Coaching.Say("lose_wanted");   // 12/09 coaching reader: wanted, out of every Guard's sight
        LawDriver.Unseen(d);
    }

    /// <summary>A guard has reached the wanted player: <see cref="LawDriver.Caught"/> books the fine (level 1 only warns,
    /// RAM-44), a night in the cells where the level says so; the guard takes what the purse covers on the spot.</summary>
    public void Settle(string guard)
    {
        int lv = Level;
        var row = lv is > 0 and < 5 ? LawDriver.Levels.FirstOrDefault(l => l.N == lv) : null;
        if (row == null) return;
        Settled++;
        LawDriver.Say(lv == 3 ? "sergeant" : "guard", "caught");   // systems lane 12/10: the guard's line as they reach you
        string said = LawDriver.Caught(guard);
        _pending.Clear(); _unseenT = 0f;
        if (row.Fine <= 0 && !row.CellNight)
        {
            LastPaid = 0;
            Last = $"level {row.N}: {guard} warned you off";
            Notice?.Invoke($"{guard} warns you off. Walk it off.");
            return;
        }
        Deeds.Amends(District);   // 12/30: a fine or a night in the cells settles half of it with the street too
        // the guard takes what the purse can cover on the spot; the rest stays owed (systems economy)
        LastPaid = Remiris.Systems.Purse.PayFines(all: false);
        if (row.CellNight)
        {
            CellNights++;
            CityClock.SkipTo(6f);
            Last = $"level {row.N}: {guard} took you in; fine {row.Fine}, a night in the cells";
            Notice?.Invoke($"{guard} takes you in. A night in the Ring cells and a fine of {row.Fine}.");
        }
        else
        {
            Last = $"level {row.N}: {guard} fined you {row.Fine}";
            Notice?.Invoke(row.ServiceOrders > 0 ? said : $"{guard} writes you up. Fine: {row.Fine}.");
        }
    }

    public void DebugReportNow() { for (int i = 0; i < _pending.Count; i++) _pending[i] = (_pending[i].crime, 0f, _pending[i].who); }
    public string OverlayText() => $"law: heat {Heat:0} level {Level} pending {_pending.Count} owed {FinesOwed}  {Last}";
}
