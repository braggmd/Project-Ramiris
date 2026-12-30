using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.City;
using Remiris.Core;
using Remiris.Story;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>v9.0 M4 city life (OPTION): the world data loads, people keep their district's hours, the crowd thins with
/// the hour, the weather and a scare, and thickens for a festival; the alarm climbs and cools; the street-event dealer
/// keeps the deal rules. Tag: city.</summary>
public partial class CoreLoopTest
{
    static void CityClean()
    {
        CityClock.Reset(); CityClock.StartOverride = null;
        Weather.Reset();
        StoryFlags.ClearPrefix("city.");
        StoryFlags.ClearPrefix(WorldState.ValuePrefix + "city.");
        StoryFlags.ClearPrefix(WorldState.ValuePrefix + "wanted=");
        StoryFlags.ClearPrefix(WorldState.ValuePrefix + "district.");
        StoryFlags.ClearPrefix(WorldState.ValuePrefix + "act=");
        StoryFlags.ClearPrefix(AgeStage.Prefix);
        CityLife.ActNow = CityLife.DefaultAct;
        CityLife.SplitView = () => false; CityLife.DeckOverride = false;
    }

    async Task CityLifeTests()
    {
        CityClean();
        CityData.Reload();
        var stamp = StoryFlags.All.ToList();

        // ---- 1. data
        var missingTalks = CityData.Events.Where(e => !FileAccess.FileExists(Dialogue.Folder + e.Talk + ".json")).Select(e => e.Id).ToList();
        bool data = CityData.Errors.Count == 0 && CityData.Districts.Count == 12 && CityData.Events.Count == 45 && CityData.Cal.Week.Count == 7
                    && CityData.CrowdRules.Levels.Count == 4 && CityData.CrowdRules.TriggerLevel["monster"] == CrowdAlarm.Panic
                    && CityData.Rules.GapMinMinutes == 8 && CityData.Rules.GapMaxMinutes == 12 && CityData.Rules.CooldownDays == 3
                    && missingTalks.Count == 0 && CityData.Districts["dustveil"].PlaceOf("fence", "night") == "undercity";
        Check(data, "city data: 12 districts, the crowd rules, the week and festivals, and all 45 street events load; every event's talk exists in data/dialogue",
            $"errors=[{string.Join("; ", CityData.Errors)}] districts={CityData.Districts.Count} events={CityData.Events.Count} missingTalks=[{string.Join(",", missingTalks)}]", "city");

        // ---- 2. schedules by the clock
        var center = new Vector3(400f, 0f, 400f);
        var alarm = new CrowdAlarm { Name = "TestAlarm", Center = center, Fighting = () => false };
        AddChild(alarm);
        CityClock.StartOverride = 6 * 60;   // dawn, day 1
        var life = DistrictLife.Make("lumen_ring", center);
        life.Alarm = alarm;
        AddChild(life);
        await Frames(1);
        life.Settle(1, 30f);
        Regular(life, "lamp_trimmer", out var lampDawn);
        bool dawnOk = lampDawn.Out && lampDawn.Doing == "lamps" && lampDawn.Body.GlobalPosition.DistanceTo(life.SpotFor("lamps", life.Regulars.IndexOf(lampDawn)) + lampDawn.Jitter) < 0.5f;
        CityClock.SkipTo(10f); life.Settle(1, 80f);
        Regular(life, "bread_seller", out var bread);
        bool dayOk = !lampDawn.Out && !lampDawn.Body.Visible && bread.Out && bread.Doing == "stall";
        int lampsBefore = life.Moments.GetValueOrDefault("lamp_lighting");
        CityClock.SkipTo(19f); life.Settle(1, 2f);
        bool lit = life.Moments.GetValueOrDefault("lamp_lighting") == lampsBefore + 1 && lampDawn.Out;
        CityClock.SkipTo(23f); life.Settle(1, 80f);
        var outAtNight = life.Regulars.Where(r => r.Out).Select(r => r.Job).Distinct().OrderBy(x => x).ToList();
        bool nightOk = outAtNight.SequenceEqual(new[] { "busker", "lamp_trimmer" }) && life.Regulars.Where(r => r.Out).All(r => r.Doing == "tavern");
        Check(dawnOk && dayOk && lit && nightOk,
            "city schedules: Lumen Ring people go where their job's schedule says for the day part (lamps at dawn, stalls by day, the tavern at night) and the lamps are lit at dusk",
            $"dawn={dawnOk} day={dayOk} lit={lit} night=[{string.Join(",", outAtNight)}] regulars={life.Regulars.Count}", "city");

        // ---- 3. how full the street is
        CityClock.SkipTo(12f);
        int day = life.Wanted(1);
        Weather.Active = true; Weather.Forced = WeatherKind.Rain; int rain = life.Wanted(1);
        Weather.Forced = WeatherKind.Storm; int storm = life.Wanted(1);
        Weather.Reset();
        bool festOn = CityCalendar.Start("lamp_festival", 0);
        int fest = life.Wanted(0);
        bool wrongAct = !CityCalendar.Start("ledger_fair", 1);
        CityCalendar.Stop();
        CityLife.DeckOverride = false; CityLife.SplitView = () => true; int split = life.Wanted(1);
        CityLife.DeckOverride = true; int deckSplit = life.Wanted(1);
        CityLife.SplitView = () => false; int deck = life.Wanted(1);
        CityLife.DeckOverride = false;
        bool cuts = split == Mathf.RoundToInt(day * CityTuning.CitySplitCrowd) && deck == Mathf.RoundToInt(day * CityTuning.CityDeckCrowd) && deckSplit == Mathf.RoundToInt(day * CityTuning.CityDeckSplitCrowd);
        Check(cuts, "city crowd cut (performance budget v1): split screen keeps 60% of the crowd, the Steam Deck 60% solo and 50% split",
            $"solo={day} split={split} deck={deck} deckSplit={deckSplit}", "city");
        CityLife.DeckOverride = false;
        CityClock.SkipTo(23f); int night = life.Wanted(1);
        CityClock.SkipTo(12f); life.Settle(1, 45f);
        int walking = life.PassersOut;
        bool crowd = day > rain && rain > storm && fest == Mathf.Min(day * 2, CityTuning.CityPassersMax) && night < day && festOn && wrongAct
                     && walking >= day - 2 && walking <= day;
        Check(crowd, "city crowd: passers-by follow the hour (night thinner than day), rain and storms thin them, a festival doubles them (only in its acts)",
            $"day={day} rain={rain} storm={storm} fest={fest} night={night} walking={walking} festOn={festOn} wrongAct={wrongAct}", "city");

        // ---- 3b. who they are (12/30: real townsfolk, not capsules)
        var sc = life.Crowd;
        for (int i = 0; i < 4000 && sc != null && sc.ReadyKinds < sc.Kinds.Count; i++) { life.Step(1f / 60f, 1); await Frames(1); }
        life.Step(0.05f, 1);
        int outNow = life.PassersOut + life.RegularsOut;
        bool bodies = sc != null && sc.ReadyKinds == sc.Kinds.Count && sc.Kinds.Count >= 8 && sc.Shown == outNow && sc.Draws <= Remiris.Art.StreetCrowd.KindsMax + Remiris.Art.StreetCrowd.NearKinds
                      && sc.Kinds.All(k => k.Far.SurfaceGetArrayIndexLen(0) < k.Mesh.SurfaceGetArrayIndexLen(0) * 0.5f)
                      && sc.Draws < outNow && life.Regulars.All(r => r.Body.GetChildCount() == 0) && sc.Kinds.All(k => k.Mesh?.GetSurfaceCount() == 1);
        Check(bodies, "city crowd: everyone in the street is a real townsperson, one draw a kind (two when one of that kind is close), with no capsule left",
            $"kinds={sc?.ReadyKinds}/{sc?.Kinds.Count} shown={sc?.Shown} out={outNow} draws={sc?.Draws} verts={(sc == null ? 0 : sc.Kinds.Average(k => k.Mesh?.SurfaceGetArrayLen(0) ?? 0)):0} tris={(sc == null ? 0 : sc.Kinds.Average(k => (k.Mesh?.SurfaceGetArrayIndexLen(0) ?? 0) / 3)):0} far={(sc == null ? 0 : sc.Kinds.Average(k => (k.Far?.SurfaceGetArrayIndexLen(0) ?? 0) / 3)):0}/{(sc == null ? 0 : sc.Kinds.Average(k => k.Far?.SurfaceGetArrayLen(0) ?? 0)):0} lines={string.Join(",", sc?.Kinds.Select(k => k.Job) ?? System.Array.Empty<string>())}", "city");
        // a foot on the ground goes back as fast as the body goes forward: two steps of it make one cycle
        var slip = sc.Kinds.Select(k => Mathf.Abs(k.WalkReach * 2f / k.WalkCycle - 1f)).ToList();
        Check(slip.Max() < 0.15f, "city crowd: feet keep their place on the ground while people walk", $"worst={slip.Max():0.00} mean={slip.Average():0.00} reach={sc.Kinds[0].WalkReach:0.00} cycle={sc.Kinds[0].WalkCycle:0.00}", "city");
        var wk = Remiris.Art.StreetCrowd.Person(sc.Kinds[0], new System.Random(1));
        float ph0 = wk.Phase, went = sc.Kinds[0].WalkCycle * wk.Height / 1.83f;
        for (int i = 0; i < 20; i++) Remiris.Art.StreetCrowd.Advance(ref wk, 1f / 1.4f * went / 20f, 1.4f, Vector3.Forward);
        bool walks = Mathf.Abs(wk.Phase - ph0) < 0.02f && wk.Move > 0.9f && wk.Run < 0.05f;
        for (int i = 0; i < 30; i++) Remiris.Art.StreetCrowd.Advance(ref wk, 1f / 60f, 3.6f, Vector3.Forward);
        for (int i = 0; i < 30; i++) Remiris.Art.StreetCrowd.Advance(ref wk, 1f / 60f, 3.6f, Vector3.Forward);
        bool runs = wk.Run > 0.9f;
        for (int i = 0; i < 60; i++) Remiris.Art.StreetCrowd.Advance(ref wk, 1f / 60f, 0f, Vector3.Right);
        bool stands = wk.Move < 0.05f && wk.Facing.Dot(Vector3.Right) > 0.99f;
        Check(walks && runs && stands, "city crowd: a person's step follows the ground they cover, breaks into a run, and settles when they stop and turn", $"walks={walks} runs={runs} stands={stands} phase={ph0:0.00}->{wk.Phase:0.00}", "city");

        // ---- 4. the alarm
        Regular(life, "bread_seller", out var seller);
        var guardLife = DistrictLife.Make("citadel_spine", center + new Vector3(0, 0, 200f));
        guardLife.Alarm = alarm;
        AddChild(guardLife);
        await Frames(1);
        guardLife.Settle(1, 30f);
        var guard = guardLife.Regulars.First(r => r.Kind == "guard" && r.Out);
        var scare = seller.Body.GlobalPosition + new Vector3(3f, 0, 0);
        bool uneasy = alarm.Raise("weapon_drawn", scare) && alarm.Level == CrowdAlarm.Uneasy;
        life.Step(0.1f, 1);
        bool stares = seller.Doing == "stare_step_aside" && seller.Out;
        alarm.Raise("body", scare);
        bool afraid = alarm.Level == CrowdAlarm.Afraid;
        alarm.Reach = 0f;   // the guard's district is elsewhere in the test: let it see this scare too
        guardLife.Step(0.1f, 1);
        bool guardComes = guard.Doing == "answering";
        life.Settle(1, 25f);
        bool hid = !seller.Out && seller.Doing == "hiding" && life.PassersOut == 0;
        bool far = !alarm.Raise("fight", center + new Vector3(10000f, 0, 0)) || alarm.Reach == 0f;
        for (int i = 0; i < 4; i++) alarm.Tick(CityData.CrowdRules.CoolStepSeconds * 0.55f, center);
        bool cooled = alarm.Level == CrowdAlarm.Calm && alarm.Cools == 2;
        life.Settle(1, CityData.CrowdRules.StreetFightReturn * 0.5f);
        bool stillHiding = !seller.Out;
        life.Settle(1, CityData.CrowdRules.StreetFightReturn + 20f);
        bool back = seller.Out && seller.Doing == "stall";
        WorldState.Set("wanted", 3);
        alarm.Tick(0.1f, center);
        bool wantedFloor = alarm.Level == CrowdAlarm.Afraid;
        for (int i = 0; i < 4; i++) alarm.Tick(CityData.CrowdRules.CoolStepSeconds + 1f, center);
        bool holds = alarm.Level == CrowdAlarm.Afraid;
        WorldState.Set("wanted", 0);
        alarm.Tick(CityData.CrowdRules.CoolStepSeconds + 1f, center); alarm.Tick(CityData.CrowdRules.CoolStepSeconds + 1f, center);
        bool unknown = !alarm.Raise("sneeze", center);
        // a real death in the street (any HealthComponent added to the scene is watched)
        alarm.Reach = CityTuning.CityAlarmReach;
        var victim = new Node3D { Name = "CityVictim" };
        AddChild(victim);
        victim.GlobalPosition = center + new Vector3(2f, 0, 2f);
        var hc = new Remiris.Characters.HealthComponent { Name = "Health" };
        victim.AddChild(hc);
        await Frames(1);
        hc.Damage(99999f);
        bool deathSeen = alarm.Level == CrowdAlarm.Afraid && alarm.LastTrigger == "body";
        victim.QueueFree();
        Check(uneasy && stares && afraid && guardComes && hid && cooled && stillHiding && back && wantedFloor && holds && unknown && far && deathSeen,
            "city alarm: a drawn weapon makes the street uneasy (people stare), a body makes it afraid (people run home, the crowd leaves, guards come); it cools a level every 30 s, people come back out a while after, and a warrant keeps it from calming",
            $"uneasy={uneasy} stares={stares} afraid={afraid} guard={guardComes} hid={hid} cooled={cooled} stillHiding={stillHiding} back={back} wanted={wantedFloor}/{holds} death={deathSeen}", "city");
        guardLife.QueueFree();
        life.QueueFree();
        alarm.QueueFree();

        // ---- 5. the dealer
        CityClean();
        var dealer = new EventDealer { Name = "TestDealer", Manual = true, Place = "lumen_ring", Act = () => 2 };
        AddChild(dealer);
        await Frames(1);
        AgeStage.Set(Age.Teen);
        CityClock.StartOverride = 12 * 60;   // day
        var dawnDeck = dealer.Deck("lumen_ring", 2).ToList();
        bool partsOk = dawnDeck.Count >= 2 && dawnDeck.All(e => (e.DayPart == "day" || e.DayPart == "any") && (e.Ages.Contains("any") || e.Ages.Contains("teen")) && e.Place == "lumen_ring" && 2 >= e.ActMin && 2 <= e.ActMax);
        var dealt = dealer.TryDeal();
        bool dealtOk = dealt != null && dealer.DealtCount == 1 && (dealt.Repeatable || StoryFlags.Has(EventDealer.DoneFlag + dealt.Id))
                       && dealer.Refuse(dealt, "lumen_ring", 2) is "done" or "resting";
        CityClock.Advance(1440 * CityData.Rules.CooldownDays);
        bool oneOff = dealt != null && (dealt.Repeatable ? dealer.Refuse(dealt, "lumen_ring", 2) == null : dealer.Refuse(dealt, "lumen_ring", 2) == "done");
        dealer.Busy = () => true;
        bool busyBlocks = dealer.TryDeal() == null && dealer.Why.StartsWith("busy");
        dealer.Busy = () => false;
        // urgent: Act 4, a dark district deals its urgent events first
        dealer.Place = "dustveil"; dealer.Act = () => 4;
        CityClock.SkipTo(20f);   // dusk
        bool noDark = !dealer.Deck("dustveil", 4).Any(e => e.Place == "act4_dark");
        WorldState.Set("district.dustveil.state", "locked_down");
        var urgent = dealer.TryDeal();
        bool urgentFirst = noDark && urgent != null && urgent.Urgent && urgent.Place == "act4_dark";
        // weekday lean: an event on its own weekday comes up about twice as often
        CityClean(); AgeStage.Set(Age.Adult);
        static float HourOf(string part) => part switch { "dawn" => 6f, "day" => 12f, "dusk" => 19f, _ => 23f };
        CityData.StreetEvent leanEv = null; int leanAct = 1, wd = 0; float hour = 12f;
        foreach (var e in CityData.Events.Where(e => e.WeekdayLean != "" && e.Place != "act4_dark" && e.DayPart != "any"))
        {   // an event that shares its place and hour with others, so the lean shows
            leanEv = e; leanAct = Mathf.Max(e.ActMin, 1); wd = CityData.Cal.Week.FindIndex(w => w.Id == e.WeekdayLean); hour = HourOf(e.DayPart);
            CityClock.Reset(); CityClock.StartOverride = (wd + 7) * 1440 + (int)(hour * 60f);   // week 2, on its weekday
            if (dealer.Deck(e.Place, leanAct).Count() >= 2) break;
        }
        float wOn = dealer.WeightOf(leanEv, null);
        // the sample draw honours the weight: put a plain twin in the same deck and the leaning one comes up about 2:1
        var twin = new CityData.StreetEvent { Id = "ev_test_twin", Place = leanEv.Place, DayPart = leanEv.DayPart, ActMin = leanEv.ActMin, ActMax = leanEv.ActMax, Ages = new() { "any" }, Repeatable = true };
        CityData.Events.Add(twin);
        var onDay = dealer.Sample(leanEv.Place, leanAct, 6000);
        CityData.Events.Remove(twin);
        float ratio = onDay.GetValueOrDefault(leanEv.Id) / (float)Mathf.Max(1, onDay.GetValueOrDefault(twin.Id));
        CityClock.Reset(); CityClock.StartOverride = (wd + 8) * 1440 + (int)(hour * 60f);   // the next day
        float wOff = dealer.WeightOf(leanEv, null);
        bool lean = wOn == CityData.Rules.LeanMult && wOff == 1f && ratio > 1.6f && ratio < 2.5f;
        Check(partsOk && dealtOk && oneOff && busyBlocks && urgentFirst && lean,
            "city street events: only events for this place, act, day part and age are dealt; a dealt one rests 3 days and one-offs never come back; nothing is dealt during a fight or quest step; Act 4 dark districts deal their urgent events first; an event's own weekday doubles its chance",
            $"parts={partsOk} ({dawnDeck.Count}) dealt={dealt?.Id} ok={dealtOk} oneOff={oneOff} busy={busyBlocks} urgent={urgent?.Id}/{urgentFirst} lean={leanEv.Id} w={wOn}/{wOff} ratio={ratio:0.00}", "city");
        dealer.QueueFree();
        await Frames(2);

        CityClean(); CityLife.DeckOverride = null;
        foreach (var f in stamp) if (!StoryFlags.Has(f)) StoryFlags.Set(f);
    }

    static void Regular(DistrictLife life, string job, out DistrictLife.Regular r) => r = life.Regulars.First(x => x.Job == job);
}
