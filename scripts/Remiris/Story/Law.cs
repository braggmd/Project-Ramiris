using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.Player;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Story;

/// <summary>v9: numbers for the law, read from data/law/crimes.json and levels.json (systems thread drafts,
/// vault Claude/systems). The loader takes what the small law test acts on and leaves the rest for later.</summary>
public static class LawData
{
    public const string Folder = "res://data/law/";
    public sealed record LevelRow(int Level, string Name, int Heat, int Fine, float LoseSeconds, bool CellNight);
    public static readonly Dictionary<string, int> CrimeHeat = new();
    public static readonly List<LevelRow> Levels = new();
    public static float ReportSeconds = 15f, DecayPerSecond = 1f;
    public static bool Loaded { get; private set; }

    public static void Load(List<string> errors)
    {
        CrimeHeat.Clear(); Levels.Clear(); Loaded = false;
        try
        {
            string crimes = FileAccess.FileExists(Folder + "crimes.json") ? FileAccess.GetFileAsString(Folder + "crimes.json") : "";
            string levels = FileAccess.FileExists(Folder + "levels.json") ? FileAccess.GetFileAsString(Folder + "levels.json") : "";
            if (crimes.Length == 0 || levels.Length == 0) { errors.Add("law: data/law/crimes.json and levels.json are both needed"); return; }
            using (var doc = JsonDocument.Parse(crimes))
            {
                foreach (var c in doc.RootElement.GetProperty("crimes").EnumerateArray())
                {
                    string id = c.GetProperty("id").GetString();
                    int heat = c.GetProperty("heat").GetInt32();
                    if (heat <= 0) errors.Add($"law: crime {id} needs heat above 0");
                    if (!CrimeHeat.TryAdd(id, heat)) errors.Add($"law: crime {id} is listed twice");
                }
                if (doc.RootElement.TryGetProperty("witness", out var w) && w.TryGetProperty("reportSeconds", out var rs) && rs.GetArrayLength() > 0)
                    ReportSeconds = rs[0].GetSingle();
            }
            using (var doc = JsonDocument.Parse(levels))
            {
                foreach (var l in doc.RootElement.GetProperty("levels").EnumerateArray())
                {
                    if (!l.TryGetProperty("heat", out var h)) continue;   // the bounty level grows from time, not heat
                    Levels.Add(new LevelRow(l.GetProperty("level").GetInt32(), l.GetProperty("name").GetString(), h.GetInt32(),
                        l.TryGetProperty("fine", out var f) ? f.GetInt32() : 0,
                        l.TryGetProperty("loseSeconds", out var ls) ? ls.GetSingle() : 0f,
                        l.TryGetProperty("cellNight", out var cn) && cn.ValueKind == JsonValueKind.True));
                }
                if (doc.RootElement.TryGetProperty("heatDecayPerSecondUnseen", out var d)) DecayPerSecond = d.GetSingle();
            }
            for (int i = 1; i < Levels.Count; i++)
                if (Levels[i].Heat <= Levels[i - 1].Heat || Levels[i].Level != Levels[i - 1].Level + 1) errors.Add($"law: level {Levels[i].Level} must follow level {Levels[i - 1].Level} with more heat");
            if (Levels.Count == 0) errors.Add("law: no levels");
            Loaded = errors.Count == 0;
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException) { errors.Add($"law: {ex.Message}"); }
    }

    public static LevelRow For(float heat) => Levels.LastOrDefault(l => heat >= l.Heat);
}

/// <summary>v9 small law test on the Ring (systems thread idea, DRAFT). A crime only counts when someone sees it.
/// A guard who sees it reports at once; anyone else needs time to reach a guard. Reported heat sets the warrant
/// level (world value "wanted"). A guard who reaches a wanted player settles it: a fine at the low levels, a night
/// in a cell from the level the data marks. Staying out of the guards' sight long enough lets heat drain.
/// Off by default: --law turns it on. There is no money yet, so fines add up in world value "law.fines_owed".</summary>
public partial class Law : Node
{
    public static bool Enabled;
    public static Law Current { get; private set; }
    public float Heat { get; private set; }
    public int Level => WorldState.GetInt("wanted");
    public int Witnessed { get; private set; }
    public int Unseen { get; private set; }
    public int Reports { get; private set; }
    public int Settled { get; private set; }
    /// <summary>v9 co-op: settlements a guard made by reaching player 2.</summary>
    public int SettledSeat2 { get; private set; }
    public int CellNights { get; private set; }
    public int FinesOwed => WorldState.GetInt("law.fines_owed");
    /// <summary>Marks the guard took from the purse at the last settling.</summary>
    public int LastPaid { get; private set; }
    public string Last { get; private set; } = "";
    public int Pending => _pending.Count;
    public event Action<string> Notice;

    readonly List<(string crime, float t, string who)> _pending = new();
    PlayerController _p;
    float _unseenT, _assaultCool;

    public static Law Attach(Node root, PlayerController p)
    {
        var errs = new List<string>();
        if (!LawData.Loaded) LawData.Load(errs);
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
        if (!LawData.CrimeHeat.ContainsKey(crime)) { Last = $"unknown crime {crime}"; return false; }
        var seen = RingFolk.Instance?.NearestOut(at, Constants.LawWitnessRange);
        if (seen == null) { Unseen++; Last = $"{crime}: nobody saw"; return false; }
        Witnessed++;
        Remiris.Systems.Coaching.Say("wanted");   // 12/09 coaching reader: the first crime someone sees
        var who = seen.Value.who;
        if (IsGuard(who)) Report(crime, who.Name);
        else { _pending.Add((crime, LawData.ReportSeconds, who.Name)); Last = $"{crime}: {who.Name} saw and is going for a guard"; Notice?.Invoke($"{who.Name} saw that."); }
        return true;
    }

    void Report(string crime, string who)
    {
        Reports++;
        Heat += LawData.CrimeHeat[crime];
        _unseenT = 0f;
        SetLevel();
        Last = $"{crime}: reported by {who}, heat {Heat:0}, level {Level}";
        var row = LawData.For(Heat);
        if (row != null) Notice?.Invoke($"{row.Name}: the Ring Guard has your description.");
    }

    void SetLevel() => WorldState.Set("wanted", LawData.For(Heat)?.Level ?? 0);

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
            _unseenT = 0f;
            var to = near.Value.body.GlobalPosition - at; to.Y = 0f;
            if (Level >= 1 && to.Length() <= Constants.LawArrestRange) { if (!s.IsSeat1) SettledSeat2++; Settle(near.Value.who.Name); }
            return;
        }
        _unseenT += d;
        if (Level > 0 && _unseenT >= 2f) Remiris.Systems.Coaching.Say("lose_wanted");   // 12/09 coaching reader: wanted, out of every Guard's sight
        var row = LawData.For(Heat);
        if (_unseenT >= (row?.LoseSeconds ?? 0f))
        {
            Heat = Mathf.Max(0f, Heat - LawData.DecayPerSecond * d);
            SetLevel();
        }
    }

    /// <summary>A guard has reached the wanted player.</summary>
    public void Settle(string guard)
    {
        var row = LawData.For(Heat);
        if (row == null) return;
        Settled++;
        if (row.Fine <= 0 && !row.CellNight)
        {
            // law level 1 warns only (inbox ruling RAM-44, 12/09): no fine, the heat clears
            LastPaid = 0;
            Last = $"level {row.Level}: {guard} warned you off";
            Notice?.Invoke($"{guard} warns you off. Walk it off.");
            Heat = 0f; _pending.Clear(); _unseenT = 0f;
            SetLevel();
            return;
        }
        WorldState.Set("law.fines_owed", FinesOwed + row.Fine);
        // the guard takes what the purse can cover on the spot; the rest stays owed (systems economy)
        LastPaid = Remiris.Systems.Purse.PayFines(all: false);
        if (row.CellNight)
        {
            CellNights++;
            CityClock.SkipTo(6f);
            Last = $"level {row.Level}: {guard} took you in; fine {row.Fine}, a night in the cells";
            Notice?.Invoke($"{guard} takes you in. A night in the Ring cells and a fine of {row.Fine}.");
        }
        else
        {
            Last = $"level {row.Level}: {guard} fined you {row.Fine}";
            Notice?.Invoke($"{guard} writes you up. Fine: {row.Fine}.");
        }
        Heat = 0f; _pending.Clear(); _unseenT = 0f;
        SetLevel();
    }

    public void DebugReportNow() { for (int i = 0; i < _pending.Count; i++) _pending[i] = (_pending[i].crime, 0f, _pending[i].who); }
    public string OverlayText() => $"law: heat {Heat:0} level {Level} pending {_pending.Count} owed {FinesOwed}  {Last}";
}
