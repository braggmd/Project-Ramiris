using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.AI;
using Remiris.UI;

namespace Remiris.Levels;

/// <summary>v9 living world round 4 (12/04, DRAFT - Claude): the people the quests thread's trade runs need
/// (UI/TraderPage, Systems/Wealth). A yard keeper stands by the market stall in the Lumen Ring and sells cargo at the
/// city's supply; a Verge trader stands at every outer settlement and village that is not burned and buys it at that
/// place's supply (data/world/traders.json: a base table, the settlement's state on top, and one more short good
/// picked from its id). A trader caught in trouble (fire, fight, blast or scream close by, or an awake foe near the
/// stall) will not trade until it passes.</summary>
public partial class RegionKit
{
    public sealed class Trader
    {
        public string Id = "", Place = "", Name = "";
        public bool Verge;
        public Vector3 At;
        public readonly Dictionary<string, string> Supply = new();
        public Node3D Body;
    }
    public readonly List<Trader> Traders = new();
    public static readonly string[] Goods = { "food", "cloth", "metal", "medicine", "crystal" };
    static readonly string[] SupplyWords = { "glut", "normal", "short", "scarce", "cut_off" };
    public TraderPage TradePage { get; private set; }
    public int TradesOpened { get; private set; }
    public int TradesRefused { get; private set; }
    readonly HashSet<string> _villageIds = new();

    /// <summary>The supply word for a good at this trader ("normal" when unknown).</summary>
    public static string SupplyAt(Trader t, string good) => t != null && t.Supply.TryGetValue(good ?? "", out var s) ? s : "normal";

    void BuildTraders()
    {
        if (!Remiris.Systems.Wealth.CargoTrade) return;   // 12/16: cargo runs shelved (Wealth.CargoTrade)
        var data = ReadJson("res://data/world/traders.json");
        if (data.Count == 0) return;
        if (data.TryGetValue("yards", out var yards))
            foreach (var y in yards.EnumerateArray())
            {
                string district = y.GetProperty("district").GetString(), near = y.TryGetProperty("near", out var n) ? n.GetString() : "";
                if (!DistrictAt.TryGetValue(district, out var d)) continue;
                var at = (Places.TryGetValue(district + "|" + near, out var p) ? p : d.at) + Level.GlobalBasis * new Vector3(5f, 0f, 2f);
                var t = new Trader { Id = y.GetProperty("id").GetString(), Place = district, Name = y.TryGetProperty("name", out var nm) ? nm.GetString() : "The yard keeper", Verge = false, At = at };
                foreach (var g in Goods) t.Supply[g] = "normal";
                if (y.TryGetProperty("supply", out var su)) foreach (var s in su.EnumerateObject()) t.Supply[s.Name] = s.Value.GetString();
                AddTrader(t, "#C9A24A");
            }
        if (!data.TryGetValue("verge", out var verge)) return;
        var places = Settlements.Where(s => s.State != "burned").Select(s => (s.Id, s.At, s.State)).ToList();
        foreach (var v in _villageIds) if (DistrictAt.TryGetValue(v, out var vd)) places.Add((v, vd.at, "thriving"));
        foreach (var (id, centre, state) in places)
        {
            var t = new Trader { Id = "trader_" + id, Place = id, Name = "A Verge trader", Verge = true, At = centre + Level.GlobalBasis * new Vector3(8f, 0f, -3f) };
            foreach (var g in Goods) t.Supply[g] = "normal";
            if (verge.TryGetProperty("base", out var b)) foreach (var s in b.EnumerateObject()) t.Supply[s.Name] = s.Value.GetString();
            if (verge.TryGetProperty("byState", out var bs) && bs.TryGetProperty(state ?? "", out var st)) foreach (var s in st.EnumerateObject()) t.Supply[s.Name] = s.Value.GetString();
            // one more short good, the same every visit; never better than the state already says
            string extra = Goods[Mathf.Abs(Hash("short|" + id)) % Goods.Length];
            if (Rank(t.Supply[extra]) < Rank("short")) t.Supply[extra] = "short";
            if (verge.TryGetProperty("places", out var ps) && ps.TryGetProperty(id, out var po)) foreach (var s in po.EnumerateObject()) t.Supply[s.Name] = s.Value.GetString();
            AddTrader(t, "#8E5A2E");
        }
    }

    static int Rank(string word) => System.Array.IndexOf(SupplyWords, word);

    void AddTrader(Trader t, string colour)
    {
        t.Body = Block("Trader_" + t.Id, t.At + Vector3.Up * 0.9f, new Vector3(0.6f, 1.8f, 0.6f), Mat(colour, 0.25f), false);
        Traders.Add(t);
    }

    /// <summary>Why this trader will not trade now, or "": trouble close by (stimulus bus, last 10 s) or a foe awake near.</summary>
    public string TraderBusy(Trader t)
    {
        if (WorldStimuli.Reaching(t.At, WorldStimuli.Now - 10.0, 1f, StimKind.Fire, StimKind.Fight, StimKind.Blast, StimKind.Scream, StimKind.Stampede) is { } s)
            return s.Kind == StimKind.Fire ? "fire" : "fight";
        if (IsInsideTree() && GetTree().GetNodesInGroup("enemy").OfType<EnemyAI>().Any(e => IsInstanceValid(e) && !e.Dormant && e.State is not (AiState.Dead or AiState.Idle or AiState.Patrol)
                && Factions.Of(e) is WorldSide.Cult or WorldSide.Corrupted && ((e.GlobalPosition - t.At) with { Y = 0 }).Length() <= FoeReach))
            return "corrupted";
        return "";
    }

    /// <summary>Use on a trader: opens the quests thread's trade page with this place's supply. True when one took the press.</summary>
    bool UseTrader()
    {
        if (TradePage != null && IsInstanceValid(TradePage) && TradePage.IsOpen) return true;   // the page has the press
        var t = Traders.FirstOrDefault(x => Near(x.At, 3f));
        if (t == null) return false;
        return OpenTrader(t);
    }

    public bool OpenTrader(Trader t)
    {
        string busy = TraderBusy(t);
        if (busy != "")
        {
            TradesRefused++;
            string line = Remiris.Story.LivingWorldText.Next("townsfolk." + busy + ".shaken");
            Say(line != "" ? line : "Not now! Can't you see what's happening?");
            return true;
        }
        if (TradePage == null || !IsInstanceValid(TradePage)) { TradePage = new TraderPage { Name = "TraderPage" }; AddChild(TradePage); }
        TradePage.Open(P, good => SupplyAt(t, good));
        TradesOpened++;
        return true;
    }
}
