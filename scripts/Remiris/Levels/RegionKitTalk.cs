using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.AI;
using Remiris.Story;
using Remiris.Systems;
using Remiris.World;

namespace Remiris.Levels;

/// <summary>v9 living world (12/04): the townsfolk talk about the player and react to them.
///
/// News: the player's deeds become news (<see cref="Tell"/>), stamped with the day and the district they happened in:
/// a bounty paid, a roadside event helped or walked past, a Warden, Hulk, Binder or captain slain, the reef warden calmed,
/// a sky whale seen, a fire set in the streets. A district hears its own news the same day and the rest of the city
/// NewsSpreadDays later; news from the road reaches every district after that too. News is old after NewsDays and each
/// piece is told at most NewsSaysMax times. Fame and fear add up from the deeds (world values town.fame, town.fear).
///
/// Talk: when a player walks within TalkReach of someone out and about (not fleeing, not in a fight), at most one line
/// every TalkGap seconds and once per person every NpcTalkGap: a Guard warns a wanted or armed player; after a fight
/// "you look like you need a sit-down"; else fresh news, then the player's name on the street (known hero or feared),
/// then the weather, then a plain greeting. Lines: data/text/townsfolk_news.json (news) and the story thread's
/// living_world.json (player.*, guard.player, weather.*).
///
/// Reactions: while the player is wanted or feared, people within AsideReach step out of their way (and cower while
/// wanted); a known hero is looked at as they pass (people within FaceReach turn to them).
/// The schedules themselves (work, home at night, shelter from the weather) are the district files' and RegionKitLife's.
/// All numbers PROTOTYPE.</summary>
public partial class RegionKit
{
    public sealed record News(int Day, string Kind, string District, string What);
    public const string NewsKey = "town.news", FameKey = "town.fame", FearKey = "town.fear", TalkPath = "res://data/text/townsfolk_news.json";
    public static float TalkReach = 4f, AsideReach = 5f, FaceReach = 7f, TalkGap = 12f, NpcTalkGap = 120f, AsideStep = 2.5f;
    public static int NewsDays = 6, NewsSaysMax = 3, NewsSpreadDays = 1, FameNeeded = 3, NewsKept = 10;
    /// <summary>The district the players are in now ("" = out on the road). The live world level sets it.</summary>
    public static Func<string> NewsDistrict = () => "";
    public int Talks { get; private set; }
    public string LastTalk { get; private set; } = "";
    public string LastTalkKind { get; private set; } = "";
    public int AsideNow { get; private set; }

    static bool _newsHooked;
    static Dictionary<string, string[]> _newsLines;
    static readonly Dictionary<string, (string a, string b)[]> _pairs = new();
    static readonly Dictionary<string, int> _newsNext = new();
    readonly Dictionary<Npc, float> _talkedAt = new();
    readonly Dictionary<string, int> _told = new();   // news key -> times told
    float _talkT;

    // ------------------------------------------------------------------ deeds → news
    /// <summary>Hook the deed events once (Bounties, RoadEvents, deaths, Fauna).</summary>
    public static void HookNews()
    {
        if (_newsHooked) return;
        _newsHooked = true;
        Bounties.Paid += (id, _) => Tell("bounty_paid", Bounties.Show(id)?.Title ?? "", fame: 1);
        RoadEvents.Ended += (id, outcome) =>
        {
            var e = RoadEvents.Get(id);
            if (e == null) return;
            if (outcome is "won" or "helped") Tell("road_helped", e.Title, fame: 1, district: "");
            else if (outcome is "lost" or "lapsed") Tell("road_left", e.Title, fame: -1, district: "");
        };
        Remiris.Characters.HealthComponent.AnyDeath += (h, src) =>
        {
            if (h?.GetParent() is not EnemyAI e || !PropertyLaw.ByPlayer(src)) return;
            if (e.HasMeta("captain") && e.GetMeta("captain").AsString() is { Length: > 0 } cap) Tell("slew_captain", cap, fame: 2);
            else if (e.Def?.Id == "thrall_warden") Tell("slew_warden", "", fame: 2);
            else if (e.Def?.Id is "thrall_hulk" or "thrall_hulk_claw" or "thrall_hulk_shield") Tell("slew_hulk", "", fame: 1);
            else if (e.Def?.Id == "binder") Tell("slew_binder", "", fame: 1);
        };
        Fauna.FirstCalmed += c => { if (c == "reef_warden") Tell("calmed", "", fame: 1, district: ""); };
        Fauna.FirstSeen += c => { if (c == "sky_whale") Tell("sky_whale", "", district: ""); };
    }

    /// <summary>A deed becomes news in the district it happened in (null = where the players are now; "" = the road).</summary>
    public static void Tell(string kind, string what = "", int fame = 0, int fear = 0, string district = null)
    {
        var list = NewsNow();
        list.Add(new News(CityClock.Day, kind, district ?? NewsDistrict?.Invoke() ?? "", what ?? ""));
        while (list.Count > NewsKept) list.RemoveAt(0);
        WorldState.Set(NewsKey, string.Join(";", list.Select(n => $"{n.Day}|{n.Kind}|{n.District}|{n.What.Replace(';', ',').Replace('|', '/')}")));
        if (fame != 0) WorldState.Add(FameKey, fame);
        if (fear != 0) WorldState.Add(FearKey, fear);
    }

    public static List<News> NewsNow()
    {
        var list = new List<News>();
        foreach (var row in WorldState.Get(NewsKey).Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var p = row.Split('|');
            if (p.Length >= 4 && int.TryParse(p[0], out int day)) list.Add(new News(day, p[1], p[2], p[3]));
        }
        return list;
    }

    /// <summary>The news a person in this district has heard by now, freshest first.</summary>
    public static IEnumerable<News> HeardIn(string district, int? today = null)
    {
        int d = today ?? CityClock.Day;
        return NewsNow().Where(n => d - n.Day <= NewsDays && (n.District == district || d - n.Day >= NewsSpreadDays)).Reverse();
    }

    /// <summary>How the street sees the player: "wanted", "feared", "hero" or "".</summary>
    public static string Standing()
    {
        if (LawDriver.Wanted > 0) return "wanted";
        int fame = WorldState.GetInt(FameKey), fear = WorldState.GetInt(FearKey);
        if (fear > Math.Max(0, fame) + 1) return "feared";
        return fame >= FameNeeded ? "hero" : "";
    }

    public static void ResetNews() { WorldState.Set(NewsKey, ""); WorldState.Set(FameKey, 0); WorldState.Set(FearKey, 0); }

    /// <summary>The district a point is in ("" = none), level frame or global.</summary>
    public string DistrictOf(Vector3 at)
    {
        foreach (var (id, (c, r)) in DistrictAt) if ((c with { Y = 0 }).DistanceTo(at with { Y = 0 }) <= r) return id;
        return "";
    }

    // ------------------------------------------------------------------ the tick (from LifeStep)
    void TalkStep(Vector3 me, float d)
    {
        HookNews();
        _talkT -= d;
        if (me.X > 9e5f) return;
        foreach (var n in _talkedAt.Keys.ToList()) if ((_talkedAt[n] -= d) <= 0f) _talkedAt.Remove(n);
        if (_talkT > 0f) return;
        if (P != null && IsInstanceValid(P) && P.InCombat) return;
        var who = Npcs.Where(n => n.Body != null && !n.Directed && n.Word is not ("home" or "fleeing") && !Panicking(n) && !_talkedAt.ContainsKey(n)
                                  && (n.Pos with { Y = 0 }).DistanceTo(me with { Y = 0 }) <= TalkReach)
                      .OrderBy(n => (n.Pos with { Y = 0 }).DistanceTo(me with { Y = 0 })).FirstOrDefault();
        if (who == null) return;
        var (kind, line) = LineFor(who);
        if (line.Length == 0) return;
        _talkT = TalkGap;
        _talkedAt[who] = NpcTalkGap;
        Talks++;
        LastTalk = line; LastTalkKind = kind;
        Say(who, line);
    }

    /// <summary>What this person says to the player now (kind, line); ("", "") = nothing.</summary>
    public (string kind, string line) LineFor(Npc n)
    {
        string standing = Standing();
        bool guard = n.Job != null && n.Job.Contains("guard");
        bool armed = P != null && IsInstanceValid(P) && !Remiris.Player.StanceMode.SheathedFor(P.Seat);
        if (standing == "wanted") return guard ? ("guard", LivingWorldText.Next("guard.player")) : ("wanted", NextTalk("wanted"));
        if (guard && armed) return ("guard", LivingWorldText.Next("guard.player"));
        if (PacingDirector.Fight.Now == PacingDirector.Fight.Phase.Relax) return ("after_fight", LivingWorldText.Next("player.after_fight"));
        if (armed && Hash(n.Id) % 3 == 0) return ("armed", NextTalk("armed"));
        if (Deeds.StreetLine(n.District, guard, Hash(n.Id) & 0xffff) is { Line.Length: > 0 } deed) return (deed.Kind, deed.Line);   // 12/30: what this street remembers of the player
        foreach (var news in HeardIn(n.District))
        {
            string key = $"{news.Day}|{news.Kind}|{news.What}";
            if (_told.GetValueOrDefault(key) >= NewsSaysMax) continue;
            string line = NextTalk(NewsPath(news.Kind, n, standing)).Replace("{what}", news.What.Length > 0 ? news.What : "it");
            if (line.Length == 0) continue;
            _told[key] = _told.GetValueOrDefault(key) + 1;
            return ("news." + news.Kind, line);
        }
        if (standing == "hero") return ("hero", LivingWorldText.Next("player.known_hero"));
        if (standing == "feared") return ("feared", LivingWorldText.Next("player.known_feared"));
        string w = WeatherWordFor(n);
        if (w.Length > 0 && (Hash(n.Id) + CityClock.Day) % 3 == 0) { var wl = LivingWorldText.Next(w); if (wl.Length > 0) return ("weather", wl); }
        // 1/1: a word for the hour, or from their trade (the old three said good evening in the morning)
        string own = "greet.by_job." + n.Job;
        return ("greet", NextTalk(TalkLines(own) > 0 && (Hash(n.Id) + Talks) % 2 == 0 ? own : "greet." + WorldTime.PartWord(CityClock.Part)));
    }

    string WeatherWordFor(Npc n)
    {
        string word = Climate.Base(Weather.Now) switch
        {
            WeatherKind.Rain => "rain", WeatherKind.Storm => "storm", WeatherKind.Fog => "fog", WeatherKind.Heat => "heat",
            WeatherKind.Snow or WeatherKind.Blizzard => "snow", WeatherKind.Clear => "clear", _ => "",
        };
        if (Weather.Now == WeatherKind.Gale) word = "wind";
        if (Weather.Now == WeatherKind.Mist) word = "fog";
        if (word.Length == 0) return "";
        string where = DistrictAt.ContainsKey(n.District) ? "city" : RegionAt(Level.ToLocal(n.Pos));
        return where.Length == 0 ? "" : $"weather.{where}.{word}";
    }

    /// <summary>Which of a news kind's lists this person speaks from (story thread's shape): "good" to a known hero, "evil" to
    /// a feared or wanted one, their job's own lines about half the time, else "any". A flat list (older shape) is "news.kind".</summary>
    string NewsPath(string kind, Npc n, string standing)
    {
        string b = "news." + kind;
        if (TalkLines(b) > 0) return b;
        if (standing == "hero" && TalkLines(b + ".good") > 0 && (Hash(n.Id) + Talks) % 2 == 0) return b + ".good";
        if (standing is "feared" or "wanted" && TalkLines(b + ".evil") > 0) return b + ".evil";
        if (n.Job != null && TalkLines(b + ".by_job." + n.Job) > 0 && (Hash(n.Id) + Talks) % 2 == 0) return b + ".by_job." + n.Job;
        return b + ".any";
    }

    static string NextTalk(string path)
    {
        if (_newsLines == null)
        {
            _newsLines = new();
            try
            {
                if (FileAccess.FileExists(TalkPath))
                {
                    using var doc = JsonDocument.Parse(FileAccess.GetFileAsString(TalkPath));
                    void Walk(JsonElement e, string p)
                    {
                        if (e.ValueKind == JsonValueKind.Object) foreach (var c in e.EnumerateObject()) Walk(c.Value, p.Length == 0 ? c.Name : p + "." + c.Name);
                        else if (e.ValueKind == JsonValueKind.Array) _newsLines[p] = e.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString()).ToArray();
                    }
                    Walk(doc.RootElement, "");
                    if (doc.RootElement.TryGetProperty("news", out var nw))
                        foreach (var k in nw.EnumerateObject())
                            if (k.Value.ValueKind == JsonValueKind.Object && k.Value.TryGetProperty("overheard", out var oh))
                                _pairs[k.Name] = oh.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.Array && x.GetArrayLength() >= 2)
                                    .Select(x => (x[0].GetString() ?? "", x[1].GetString() ?? "")).ToArray();
                }
            }
            catch (JsonException e) { GD.PushWarning("[RegionKit] townsfolk news: " + e.Message); }
        }
        if (!_newsLines.TryGetValue(path, out var l) || l.Length == 0) return "";
        int i = _newsNext.GetValueOrDefault(path);
        _newsNext[path] = i + 1;
        return l[i % l.Length];
    }

    /// <summary>Tests: every news kind has lines.</summary>
    public static int TalkLines(string path) { NextTalk("_"); return _newsLines.TryGetValue(path, out var l) ? l.Length : 0; }

    // ------------------------------------------------------------------ overheard
    public static float OverheardGap = 30f, OverheardPair = 3f, OverheardReach = 9f, OverheardReply = 2f;
    public int Overheard { get; private set; }
    float _overT;
    (Npc b, string line, float t)? _reply;

    /// <summary>Two regulars standing together near the player trade the district's news between them (the story thread's
    /// "overheard" pairs): one says the first line, the other answers OverheardReply seconds later.</summary>
    void OverheardStep(Vector3 me, float d)
    {
        if (_reply is { } r)
        {
            float t = r.t - d;
            if (t <= 0f) { Say(r.b, r.line); _reply = null; } else _reply = (r.b, r.line, t);
            return;
        }
        if ((_overT -= d) > 0f || me.X > 9e5f) return;
        _overT = 2f;   // look again in a couple of seconds
        var near = Npcs.Where(n => n.Body != null && n.Word is not ("home" or "fleeing") && !Panicking(n)
                                   && (n.Pos with { Y = 0 }).DistanceTo(me with { Y = 0 }) <= OverheardReach).ToList();
        foreach (var a in near)
            foreach (var b in near)
            {
                if (a == b || a.District != b.District || (a.Pos - b.Pos).Length() > OverheardPair) continue;
                if (Deeds.Overheard(a.District, Hash(a.Id) & 0xffff) is { } deed)
                {   // 12/30: something nobody was caught for, with the one who did it walking by
                    Say(a, deed.A);
                    _reply = (b, deed.B, OverheardReply);
                    Overheard++; _overT = OverheardGap;
                    LastTalk = deed.A; LastTalkKind = "overheard." + deed.Kind;
                    return;
                }
                foreach (var news in HeardIn(a.District))
                {
                    if (!_pairs.TryGetValue(news.Kind, out var ps) || ps.Length == 0) continue;
                    string key = $"oh|{news.Day}|{news.Kind}|{news.What}";
                    if (_told.GetValueOrDefault(key) >= 1) continue;
                    _told[key] = 1;
                    var (la, lb) = ps[(Hash(a.Id) + Overheard) % ps.Length];
                    string w = news.What.Length > 0 ? news.What : "it";
                    Say(a, la.Replace("{what}", w));
                    _reply = (b, lb.Replace("{what}", w), OverheardReply);
                    Overheard++;
                    _overT = OverheardGap;
                    LastTalk = la.Replace("{what}", w); LastTalkKind = "overheard." + news.Kind;
                    return;
                }
            }
    }

    // ------------------------------------------------------------------ the city works
    /// <summary>Glue for the quests thread's CityWorks (quests 0025): <c>CityWorks.Finished += RegionKit.WorksFinished;</c>
    /// A finished work is news across the city (said "good" to a known hero, who paid for it), and the city lives with it:
    /// lit lanes (lamps) bring people out at night.</summary>
    public static void WorksFinished(string work, int stage)
    {
        WorldState.Set("town.works." + work, Math.Max(stage, WorldState.GetInt("town.works." + work)));
        Tell("works_" + work, "", fame: 1, district: "");
    }

    public static bool WorkDone(string work) => WorldState.GetInt("town.works." + work) > 0;
    /// <summary>The share of people out at night once the lanes are lit (WorldTime's street crowd is 0.25 at night).</summary>
    public static float LitNightCrowd = 0.6f;

    // ------------------------------------------------------------------ reactions
    /// <summary>While the player is wanted or feared, people near step out of their way.</summary>
    Vector3? AsideTarget(Npc n, Vector3 me)
    {
        if (me.X > 9e5f || Standing() is not ("wanted" or "feared") && Deeds.Band(n.District) != "shut") return null;   // 12/30: or their own street has turned its back
        if (n.Job != null && n.Job.Contains("guard")) return null;   // the Guard stands its ground
        var away = (n.Pos - me) with { Y = 0 };
        float dist = away.Length();
        if (dist > AsideReach) return null;
        AsideNow++;
        if (away.LengthSquared() < 0.01f) away = Vector3.Right;
        return n.Pos + away.Normalized() * AsideStep;
    }

    /// <summary>A known hero passing: people near turn to look.</summary>
    bool Facing(Npc n, Vector3 me) => me.X < 9e5f && Standing() == "hero" && (n.Pos with { Y = 0 }).DistanceTo(me with { Y = 0 }) <= FaceReach;

    bool Cowering(Npc n, Vector3 me) => Standing() == "wanted" && me.X < 9e5f && (n.Pos with { Y = 0 }).DistanceTo(me with { Y = 0 }) <= AsideReach
                                        && !(n.Job != null && n.Job.Contains("guard"));
}
