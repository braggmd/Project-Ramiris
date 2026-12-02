using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.Story;
using Remiris.World;

namespace Remiris.City;

/// <summary>v9.0 M4 city life (OPTION): deals the systems thread's 45 written street events (street_events.json) on its
/// deal rules. It sits beside the game thread's StreetDirector, which makes small unwritten moments (a thief, a dropped
/// parcel) when the street goes quiet; this deals the written ones with their talks and follow-up quests.
/// The rules: one deck per place (only the place the player is in deals); 8 to 12 real minutes between events; never
/// during a quest step or a fight, or while the director's own moment is running; an event that fits must fit the act,
/// day part, weather, age and its "needs"; a dealt event rests cooldownDays city days; one-off events are dealt once.
/// Urgent events (Act 4's dark districts) come first, then the running festival's own events; an event whose weekday
/// is today, or that the festival leans to, is leanMult times as likely.</summary>
public partial class EventDealer : Node
{
    public static EventDealer Instance { get; private set; }
    public const string DoneFlag = "city.ev.done.", LastKey = "city.ev.last.";

    public string Place = "";
    public Func<int> Act = () => CityLife.ActNow();
    public Func<bool> Busy = () => false;
    /// <summary>Plays a dealt event (the campaign wires its talk runner here). Null: CityLife posts a line.</summary>
    public Action<CityData.StreetEvent> Play;
    public event Action<CityData.StreetEvent> Dealt;
    /// <summary>Tests: no clock of its own; call TryDeal.</summary>
    public bool Manual;
    public float SinceDeal { get; private set; }
    public float NextGap { get; private set; }
    public CityData.StreetEvent Last { get; private set; }
    public string Why { get; private set; } = "";
    public int DealtCount { get; private set; }
    readonly Random _rng = new();

    public override void _EnterTree() { Instance = this; CityData.Ensure(); NextGap = RollGap(); }
    public override void _ExitTree() { if (Instance == this) Instance = null; }

    float RollGap()
    {
        var r = CityData.Rules;
        return 60f * (r.GapMinMinutes + (float)_rng.NextDouble() * Mathf.Max(0f, r.GapMaxMinutes - r.GapMinMinutes));
    }

    public override void _Process(double delta)
    {
        if (Manual) return;
        SinceDeal += (float)delta;
        if (SinceDeal < NextGap) return;
        if (TryDeal() == null) SinceDeal = NextGap - 5f;   // look again in a few seconds
    }

    public static string WeatherName => (Weather.Active ? Weather.Now : WeatherKind.Clear) switch
    {
        WeatherKind.Rain => "rain",
        WeatherKind.Storm => "storm",
        WeatherKind.Fog => "fog",
        _ => "clear",
    };

    /// <summary>Why an event cannot be dealt here and now, or null when it can.</summary>
    public string Refuse(CityData.StreetEvent e, string place, int act)
    {
        bool darkHere = act == 4 && CityCalendar.DistrictState(place) >= 2;
        if (e.Place != place && !(e.Place == "act4_dark" && darkHere)) return "elsewhere";
        if (act < e.ActMin || act > e.ActMax) return "act";
        if (e.DayPart != "any" && e.DayPart != CityLife.PartName(CityClock.Part)) return "day part";
        if (e.Weather.Count > 0 && !e.Weather.Contains(WeatherName)) return "weather";
        if (e.Ages.Count > 0 && !e.Ages.Contains("any") && !e.Ages.Contains(AgeStage.Label)) return "age";
        if (!NeedsMet(e.Needs, place)) return "needs";
        if (!e.Repeatable && StoryFlags.Has(DoneFlag + e.Id)) return "done";
        int last = WorldState.GetInt(LastKey + e.Id, -999);
        if (CityClock.Day - last < CityData.Rules.CooldownDays) return "resting";
        return null;
    }

    /// <summary>"district_state&gt;=locked_down"; anything else is a story flag (with "!" for not).</summary>
    public static bool NeedsMet(string needs, string place)
    {
        if (string.IsNullOrEmpty(needs)) return true;
        if (needs.StartsWith("district_state>="))
        {
            int want = needs["district_state>=".Length..] switch { "tense" => 1, "locked_down" => 2, "lost" => 3, _ => 9 };
            return CityCalendar.DistrictState(place) >= want;
        }
        return Dialogue.Session.Met(needs);
    }

    public IEnumerable<CityData.StreetEvent> Deck(string place, int act) => CityData.Events.Where(e => Refuse(e, place, act) == null);

    public float WeightOf(CityData.StreetEvent e, CityData.Festival fest)
    {
        bool lean = (e.WeekdayLean != "" && e.WeekdayLean == CityCalendar.Today.Id) || (fest != null && fest.EventsLean.Contains(e.Id));
        return lean ? CityData.Rules.LeanMult : 1f;
    }

    /// <summary>Deals one event for the current place if the rules allow it now. Returns it, or null (see Why).</summary>
    public CityData.StreetEvent TryDeal()
    {
        int act = Act();
        if (Busy()) { Why = "busy (quest step or fight)"; return null; }
        var dir = StreetDirector.Instance;
        if (dir != null && IsInstanceValid(dir) && dir.Active != null) { Why = "the director's moment is running"; return null; }
        var deck = Deck(Place, act).ToList();
        if (deck.Count == 0) { Why = $"nothing fits {Place} now"; return null; }
        var fest = CityCalendar.Festival(Place, act);
        var urgent = deck.Where(e => e.Urgent).ToList();
        if (urgent.Count > 0) deck = urgent;
        else if (fest != null && CityData.Cal.FestivalEventsFirst)
        {
            var festOnes = deck.Where(e => fest.EventsLean.Contains(e.Id)).ToList();
            if (festOnes.Count > 0) deck = festOnes;
        }
        float total = deck.Sum(e => WeightOf(e, fest)), roll = (float)_rng.NextDouble() * total;
        var pick = deck[^1];
        foreach (var e in deck) { roll -= WeightOf(e, fest); if (roll <= 0f) { pick = e; break; } }
        Deal(pick);
        return pick;
    }

    void Deal(CityData.StreetEvent e)
    {
        Last = e; DealtCount++; SinceDeal = 0f; NextGap = RollGap();
        WorldState.Set(LastKey + e.Id, CityClock.Day);
        if (!e.Repeatable) StoryFlags.Set(DoneFlag + e.Id);
        Why = "dealt " + e.Id;
        StreetDirector.Note("street event");
        Dealt?.Invoke(e);
        Play?.Invoke(e);
    }

    /// <summary>Tests: how often each event comes up over many draws, without dealing.</summary>
    public Dictionary<string, int> Sample(string place, int act, int draws)
    {
        var counts = new Dictionary<string, int>();
        var deck = Deck(place, act).ToList();
        if (deck.Count == 0) return counts;
        var fest = CityCalendar.Festival(place, act);
        float total = deck.Sum(e => WeightOf(e, fest));
        for (int i = 0; i < draws; i++)
        {
            float roll = (float)_rng.NextDouble() * total;
            foreach (var e in deck) { roll -= WeightOf(e, fest); if (roll <= 0f) { counts[e.Id] = counts.GetValueOrDefault(e.Id) + 1; break; } }
        }
        return counts;
    }
}
