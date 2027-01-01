using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Characters;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Shared;

namespace Remiris.Story;

/// <summary>[DRAFT - Claude] Ch1-2 slice pass, round 2 (12/13): a quest talk whose place is another district does not come
/// to the player. The speaker waits at the plaza gate that leads there, under a marker that names the place, and the
/// HUD goal says where to go; the talk plays when the player walks up. Talks in the Lumen Ring itself (or the city at
/// large) still come to the player, and the labyrinths and the Festival keep their own walks.
/// The plaza is a diorama, so its six gate signs are not laid out like the map: the table below is a minor call per
/// place (districts with a gate of their own use it; the rest use the gate the road would take).</summary>
public partial class Campaign
{
    /// <summary>Quest place (map.json district, region or place id) to the plaza gate sign and the name on the marker.</summary>
    public static readonly Dictionary<string, (string Sign, string Name)> PlaceGates = new()
    {
        ["citadel_spine"] = ("Sign_Citadel", "Citadel Spine"),
        ["parkside"] = ("Sign_Citadel", "Parkside"),
        ["crown_terraces"] = ("Sign_Crown", "Crown Terraces"),
        ["civic_heart"] = ("Sign_Crown", "Civic Heart"),
        ["warrenrow"] = ("Sign_Warrenrow", "Warrenrow"),
        ["dustveil"] = ("Sign_Dustveil", "Dustveil"),
        ["veinworks"] = ("Sign_Veinworks", "Veinworks"),
        ["inkward"] = ("Sign_Processional", "Inkward, by the Processional"),
        // outside the wall: the gate the road leaves by
        ["endless_reach"] = ("Sign_Veinworks", "The Endless Reach, by the raid gate"),
        ["w_lab_volt"] = ("Sign_Veinworks", "The Endless Reach, by the raid gate"),
        ["w_old_castle"] = ("Sign_Citadel", "The Old Castle, by the west road"),
        ["gr_kaelin"] = ("Sign_Citadel", "The Groves, by the west road"),
        ["verdant_veil"] = ("Sign_Citadel", "The Verdant Veil, by the west road"),
        ["w_lab_thrum"] = ("Sign_Citadel", "The Verdant Veil, by the west road"),
        ["azure_shallows"] = ("Sign_Dustveil", "The Azure Shallows, by the coast road"),
        ["azure_expanse"] = ("Sign_Dustveil", "The Azure Expanse, by the coast road"),
    };

    /// <summary>Talks the player walked to a gate for (tests).</summary>
    public int PlacesWalked { get; private set; }
    public string LastPlaceWalked { get; private set; } = "";
    string _atPlace = "";
    Node3D _waiter;

    /// <summary>The place a quest's talk happens: the current step's, else the quest's.</summary>
    public static string PlaceOf(string quest)
    {
        if (!QuestLog.All.TryGetValue(quest, out var q)) return "";
        var s = QuestLog.Current(quest);
        return s != null && s.Where.Length > 0 ? s.Where : q.Where;
    }

    /// <summary>The first person who speaks in a talk (not the narration), or "".</summary>
    static string FirstSpeaker(string talk)
    {
        var s = Dialogue.Load(talk, new List<string>());
        if (s == null) return "";
        var seen = new HashSet<string>();
        for (string id = s.Start; id.Length > 0 && seen.Add(id) && s.Nodes.TryGetValue(id, out var n);)
        {
            if (n.Who.Length > 0 && n.Who != "Narration") return n.Who;
            id = n.Next.Length > 0 ? n.Next : n.Options.FirstOrDefault()?.Goto ?? "";
        }
        return "";
    }

    /// <summary>Before a quest talk: if it happens in another district, walk there first. The speaker waits at the gate.</summary>
    async Task WalkToPlace(int g, string quest, string talk)
    {
        if (MoonUp || TowerUp) return;   // 12/31: what is said in the prison is said there (Cassius's memories waited for the player back on the plaza)
        if (Signs() == null || _kid == null || quest.StartsWith("q_lab_") || quest.StartsWith("q_main_sc_p_")) return;
        string where = PlaceOf(quest);
        WorldHere();   // (the world's away state, fresh: this can run the frame a labyrinth set the player back down)
        // 12/16 world home: a talk in the Ring (or the city at large) comes to the player only in the plaza; out in the
        // world's streets (after a district's talk) the player walks back first (the Second Cascade began 240 m away)
        bool backToRing = RingWalkBack(where, _kid.GlobalPosition, Center);
        if (!PlaceGates.TryGetValue(where, out var gate) && !backToRing) { _atPlace = where; return; }
        if (_atPlace == where && !backToRing) return;
        Vector3 at;
        if (backToRing)
        {
            var home = Flat(_kid.GlobalPosition - Center) > 0.1f ? ((_kid.GlobalPosition - Center) with { Y = 0f }).Normalized() : Vector3.Forward;
            at = Clear(Center + home * Remiris.Shared.Constants.WorldRingSpotIn);
            gate = ("", PlaceName("lumen_ring"));
            GD.Print($"[world-home] {quest} met back in the Lumen Ring (the player was {Flat(_kid.GlobalPosition - Center):0} m out)");
        }
        else
        {
            // 12/16 world home: with the world round the plaza the talk is met in the district itself (its edge facing the Ring)
            var spot = WorldSpot(where);
            if (spot != null) OpenPlace(Remiris.Levels.RegionKit.DistrictRing.Any(d => d.id == where) ? where : Land);
            if (spot is { } sp0) GD.Print($"[world-home] {quest} met in {where} at {(sp0 - Center).Snapped(0.1f)} from the plaza");
            at = spot ?? Clear(GatePoint(gate.Sign, Remiris.Shared.Constants.QuestPlaceGateInset));
            if (spot != null) gate = (gate.Sign, PlaceName(where) is var n && Remiris.Levels.RegionKit.DistrictRing.Any(d => d.id == where) ? n : gate.Name.Split(',')[0]);
        }
        _atPlace = where;
        if (Flat(at - _kid.GlobalPosition) < 4f) return;
        string who = DoorKeepers.GetValueOrDefault(talk) ?? TalkBodies.GetValueOrDefault(talk) ?? FirstSpeaker(talk);
        FreeWaiter();
        if (who.Length > 0)
        {
            _waiter = new Node3D { Name = "Waiter" };
            _waiter.SetMeta("who", who);
            AddChild(_waiter);
            _waiter.GlobalPosition = at + (Center - at).Normalized() * 1.2f;
            var to = Center - _waiter.GlobalPosition; to.Y = 0f;
            if (to.LengthSquared() > 0.01f) _waiter.LookAt(_waiter.GlobalPosition + to, Vector3.Up);
            HumanRig.MakeNpc(_waiter, HumanRig.CastHeight(who, 1.76f), HumanRig.CastLook(TalkFirstLook.GetValueOrDefault(talk) ?? who) ?? new HumanRig.Look());
            _waiter.AddChild(new Label3D { Text = "...", Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, FontSize = 64, PixelSize = 0.004f, OutlineSize = 10, Position = new Vector3(0f, 2.3f, 0f), Modulate = new Color(1f, 0.85f, 0.4f) });
            Speakers.Add(_waiter);   // Stand() sees the speaker already there and adds no second body
        }
        ClearMarkers();
        Marker(at, new Color("#F2C94C"), gate.Name);
        string goal = Remiris.Systems.QuestTracker.Objective(quest);
        var cart = CartFor(at, where, gate.Name);
        while (Alive(g) && Flat(at - _kid.GlobalPosition) > Remiris.Shared.Constants.QuestPlaceReach)
        {
            Objective = goal.Length > 0 ? goal : "Go to " + gate.Name;
            if (cart != null && CartTick(cart, at)) break;
            if (_skip) { _skip = false; _kid.GlobalPosition = at + Vector3.Up * 0.3f; _kid.Velocity = Vector3.Zero; break; }
            await Frame();
        }
        if (cart != null && IsInstanceValid(cart)) cart.QueueFree();
        CartNow = null;
        ClearMarkers();
        PlacesWalked++; LastPlaceWalked = where;
    }

    /// <summary>Rides taken from the plaza to a place far outside it (tests).</summary>
    public int CartRides { get; private set; }
    /// <summary>The carter's cart that waits for this trip, if any.</summary>
    public Node3D CartNow { get; private set; }

    /// <summary>Where the cart stands on the plaza and where it sets the player down, for a talk met at <paramref name="at"/>.</summary>
    public static (Vector3 Stand, Vector3 Down) CartPoints(Vector3 at, Vector3 plaza)
    {
        var dir = ((at - plaza) with { Y = 0f }).Normalized(); var side = dir.Cross(Vector3.Up);
        Vector3 Open(Vector3 p)
        {
            for (int i = 0; i < 24; i++) { var t = p + side * ((i % 6 + 1) / 2 * 2.4f * (i % 2 == 0 ? 1f : -1f)) - dir * (i / 6 * 3f); if (!StreetBlocked(t + Vector3.Up * 0.1f, 1.5f)) return t; }
            return p;
        }
        return (Open(plaza + dir * Constants.CartStandOut), Open(at - dir * Constants.CartSetDown));
    }

    /// <summary>[DRAFT - Claude] 12/31: a talk far from the plaza (the Old Castle's side door is 500 m out, 740 on foot from Ida's room)
    /// has a carter waiting at the plaza's edge on the way there. Use rides; whoever wants the streets can walk.</summary>
    Node3D CartFor(Vector3 at, string where, string name)
    {
        if (WorldHome.Kit == null || Flat(at - Center) < Constants.CartRideFrom || Remiris.Levels.RegionKit.DistrictRing.Any(d => d.id == where) || Flat(at - _kid.GlobalPosition) < Constants.CartRideFrom * 0.6f) return null;
        var dir = ((at - Center) with { Y = 0f }).Normalized(); var spot = GroundUnder(CartPoints(at, Center).Stand + Vector3.Up * 2f, 6f);
        var n = new Node3D { Name = "CarterCart" }; AddChild(n); n.GlobalPosition = spot; n.LookAt(spot + dir.Cross(Vector3.Up), Vector3.Up);
        var m = new Remiris.Art.Mason(12); Remiris.Art.BlockLook.Cart(m, Remiris.Art.BlockLook.Of("dustveil"), false); m.Build(n, 90f);
        var body = new StaticBody3D { Name = "CartBody" }; body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(2.1f, 1.4f, 1.1f) }, Position = Vector3.Up * 0.75f }); n.AddChild(body);
        n.SetMeta("to", name.Split(',')[0]); Marker(spot, new Color("#8FC7E8"), "A cart to " + (name.StartsWith("The ") ? "the " + name[4..].Split(',')[0] : name.Split(',')[0]), 1.9f);
        return CartNow = n;
    }

    /// <summary>True when the player took the ride and stands near the place.</summary>
    bool _cartUse = true;
    bool CartTick(Node3D cart, Vector3 at)
    {
        bool use = Input.IsActionPressed(InputActions.Use), pressed = use && !_cartUse; _cartUse = use;
        if (!IsInstanceValid(cart) || _kid.InCombat || _kid.CutsceneLock || Flat(cart.GlobalPosition - _kid.GlobalPosition) > Constants.CartRideReach) return false;
        string to = (string)cart.GetMeta("to", ""); if (to.StartsWith("The ")) to = "the " + to[4..];
        _kid.Hud?.SetRingPrompt($"{Remiris.UI.Keys.Bracket(InputActions.Use)}  Ride to {to}");
        if (!pressed) return false;
        Remiris.UI.LoadVeil.Cover(GetTree(), "cart"); Remiris.UI.LoadVeil.LiftWhenSettled("cart");
        var back = ((Center - at) with { Y = 0f }).Normalized(); var stand = GroundUnder(CartPoints(at, Center).Down + Vector3.Up * 2f, 6f);
        _kid.TeleportTo(stand + Vector3.Up * 0.1f, Mathf.Atan2(back.X, back.Z)); _kid.Velocity = Vector3.Zero;
        Remiris.World.CityClock.Advance(Constants.CartMinutes); CartRides++; cart.QueueFree(); CartNow = null; GD.Print($"[cart] rode to {to}, {Flat(at - _kid.GlobalPosition):0} m left to walk");
        return false;   // the last steps are walked
    }

    /// <summary>World home: does a talk set in <paramref name="where"/> first walk the player back into the plaza? Only a
    /// place with no gate of its own (the Ring, the city at large), with the world open, the player far out in it.</summary>
    public static bool RingWalkBack(string where, Vector3 player, Vector3 plaza)
        => !PlaceGates.ContainsKey(where) && WorldHome.Kit != null && !WorldHome.Away
           && ((player - plaza) with { Y = 0f }).Length() > Remiris.Shared.Constants.WorldRingWalkBack;

    void FreeWaiter()
    {
        if (_waiter != null && IsInstanceValid(_waiter)) { Speakers.Remove(_waiter); _waiter.QueueFree(); }
        _waiter = null;
    }
}

public partial class Campaign
{
    /// <summary>Chapters 4-5 pass (12/13): quests with no talk (the vaults, the Lattice, the leader hunts) were closed by
    /// force, so the journal listed beats the player never played. They now play their encounters (data/encounters,
    /// "quest" field) as campaign fights, after the journal's start line. Sparring drills ("spar") wait for their own
    /// sparring foe and are left out.</summary>
    public int QuestEncountersPlayed { get; private set; }

    async Task<bool> PlayQuestEncounters(int g, string quest)
    {
        if (!QuestLog.All.TryGetValue(quest, out var q) || q.Talk.Length > 0) return false;   // talks own their fights (SetPieces)
        var defs = Encounters.Ids().Select(Encounters.Get).Where(d => d != null).Where(d => d.Quest == quest && d.Win != "spar" && !Encounters.Over(d.Id)).OrderBy(d => d.Id).ToList();
        if (defs.Count == 0) return false;
        await WalkToPlace(g, quest, "");
        if (!Alive(g)) return true;
        if (QuestText.For(quest) is { Start.Length: > 0 } entry) Say(entry.Start);
        if (quest == RingQuest) { await RingHunt(g); if (!Alive(g)) return true; defs.Clear(); QuestEncountersPlayed++; }   // 12/31: the gallery over the core (CampaignCoreRing.cs)
        foreach (var d in defs)
        {
            await StageFight(g, d);   // 12/16: the encounter's own bodies, waves, wards and win rule (was a ring of stand-ins)
            if (!Alive(g)) return true;
            Encounters.Report(d.Id, "won");
            QuestEncountersPlayed++;
        }
        string doneFlag = "quest." + quest[2..] + ".done";   // the quest's own "done" check is earned now, not forced
        if (Remiris.Systems.QuestCampaign.NonTalkChecks().Contains(doneFlag)) StoryFlags.Set(doneFlag);
        return true;
    }

    // ------------------------------------------------------------------ 12/16 audit: story fights on the encounter stage
    public int StagedFights { get; private set; }
    public int FoesRescued { get; private set; }
    public string LastStagedFight { get; private set; } = "";
    /// <summary>Tests: the stage of the story fight being played.</summary>
    public EncounterStage Stage { get; private set; }

    /// <summary>Where a story fight is centred. In the plaza the spawn ring must fit on the floor: the fight bot met a vault
    /// fight started out on an exit road, with its Warden spawned past the road's end.</summary>
    Vector3 FightCentre(Vector3 at)
    {
        if (Signs() == null) return at;
        var flat = new Vector3(at.X - Center.X, 0f, at.Z - Center.Z);
        if (flat.Length() > Remiris.Shared.Constants.PlazaFightZone) return WorldFightCentre(at);   // an arena or a level of its own, or out in the city's streets
        if (flat.Length() > Remiris.Shared.Constants.PlazaFightRadius) flat = flat.Normalized() * Remiris.Shared.Constants.PlazaFightRadius;
        return new Vector3(Center.X + flat.X, at.Y, Center.Z + flat.Z);
    }

    /// <summary>A foe that dropped off the fight's floor comes back to the middle (a fight never waits on a body nobody can reach).</summary>
    void RescueFallen(Vector3 centre)
    {
        foreach (var e in Enemies)
            if (IsInstanceValid(e) && !e.Health.IsDead && e.GlobalPosition.Y < centre.Y - Remiris.Shared.Constants.FightFoeFallBelow)
            { e.GlobalPosition = Clear(centre) + Vector3.Up * 0.3f; e.LinearVelocity = Vector3.Zero; FoesRescued++; }
    }

    /// <summary>Play one encounter file as a story fight: EncounterStage spawns its bodies (Heralds, Pavisers, bosses, wards,
    /// waves on cue) and rules the win; the campaign keeps its own defeat, retry, skip and save rules round it.</summary>
    async Task StageFight(int g, Encounters.Def d, Arena road = null)
    {
        FightObjective = d.Title;
        var start = _kid.GlobalPosition;
        _kid.Health.Heal(_kid.Health.MaxHealth);   // 12/31: every story fight starts whole, as the built ones do
        var centre = road?.Camp is { } held ? road.W(held) : FightCentre(start);
        int turn = 0;   // 12/30: a defeat after an elite turn starts at that turn
        while (Alive(g))
        {
            Objective = d.Title;
            ClearEnemies();
            Vector3? past = null; var camp = centre;
            bool watch = turn == 0 && StoryAwareness.Watches(d);   // 12/29: they have not seen the player yet
            if (watch && road?.Camp == null) watch = FindWatch(start, StoryAwareness.CanSlip(d), out camp, out past);
            else if (watch && StoryAwareness.CanSlip(d) && road.Past is { } beyond) past = road.W(beyond);
            StoryAwareness.NewFight(_kid);
            var stage = Stage = watch ? EncounterStage.BeginWatch(_root, d, camp, _kid, past) : EncounterStage.BeginAt(_root, d, centre, _kid, turn);
            if (watch) { WatchOpenings++; ShowWatch(stage); }
            if (stage.Shelves is { } books) { books.Tell = line => Say(line); books.Prompt = line => { if (Ui != null) Ui.Prompt = line; }; }
            if (stage.Kept is { } keep) keep.Tell = line => Say(line);   // 12/30: Saiya's cart, the captives (Story/Charges.cs)
            stage.Quiet = true;   // the campaign reports the win itself; a defeat here is a retry, not a lost encounter
            Fighting = true; _died = false; HuntAll = d.Win == "survive";
            bool skipped = false;
            while (Alive(g) && !_died && IsInstanceValid(stage) && !stage.Ended)
            {
                foreach (var e in stage.Spawned.Append(stage.Captain))
                    if (e != null && IsInstanceValid(e) && !Enemies.Contains(e)) { Enemies.Add(e); e.TakesTurns = !e.Def.IsThrall && !e.HasMeta("boss"); }
                if (_skip)
                {
                    _skip = false; skipped = true;
                    foreach (var e in Enemies.Where(IsInstanceValid)) e.Health.Damage(1e6f);
                    stage.Kept?.Settle(true);
                    break;
                }
                RescueFallen(watch ? camp : centre);
                if (watch && stage.Hot && stage.Slip == null && _markers.Count > 0) ClearMarkers();   // seen: the camp's light goes (the way past stays lit)
                int left = Enemies.Count(e => IsInstanceValid(e) && !e.Health.IsDead && !e.HasMeta(EncounterStage.OwnMeta));
                string now = d.Win == "survive" ? $"{d.Title}: hold out" : watch && !stage.Hot ? $"{d.Title}: {(stage.Slip != null ? StoryDraft.WatchSlip : StoryDraft.WatchUnseen)}"
                    : StoryAwareness.Quiet > 3f ? $"{d.Title} ({left} left): {StoryDraft.WatchLost}" : $"{d.Title} ({left} left)";
                if (stage.Shelves is { } still) now += $"\nShelves standing: {still.Standing} of {still.Shelves.Count}";
                if (stage.Kept is { } kept) now += "\n" + kept.HudLine;
                Objective = now;   // 01/01: set once; set in two steps it wrote two new goals into the run log every frame
                await Frame();
            }
            Fighting = false; HuntAll = false;
            int shelves = IsInstanceValid(stage) && stage.Shelves != null ? stage.Shelves.Standing : -1;
            int shelfCount = shelves >= 0 ? stage.Shelves.Shelves.Count : 0;
            bool won = Alive(g) && !_died && (skipped || IsInstanceValid(stage) && stage.Outcome != "lost");
            if (IsInstanceValid(stage))
            {   // a wave that came in on the fight's last tick is the campaign's to clear too (it stayed for the retry)
                foreach (var e in stage.Spawned.Append(stage.Captain))
                    if (e != null && IsInstanceValid(e) && !Enemies.Contains(e)) Enemies.Add(e);
                stage.QueueFree();
            }
            bool slipped = IsInstanceValid(stage) && stage.Slipped;
            if (IsInstanceValid(stage)) turn = stage.Turn;
            Stage = null;
            if (watch) ClearMarkers();
            if (won && slipped) { SlippedPast++; _kid.Post(StoryDraft.WatchSlipped); }
            if (won && shelves >= 0) { ShelvesPay(shelves); Charges.Remember(d.Id, shelves * 100 / Mathf.Max(1, shelfCount), shelves == 0); }
            if (won) { StagedFights++; LastStagedFight = d.Id; BossWon(); break; }
            if (!Alive(g)) break;
            await Retry(g, start);
        }
        ClearEnemies();
    }

    /// <summary>12/30: what the archive's shelves were worth saving for. Pages of the Field Grammar, which the endings ask about.</summary>
    public static int ShelfPages(int standing) => standing >= Remiris.Shared.Constants.ShelvesForTwoPages ? 2 : standing >= Remiris.Shared.Constants.ShelvesForOnePage ? 1 : 0;
    void ShelvesPay(int standing)
    {
        WorldState.Set("archive.shelves", standing);
        GD.Print($"[shelves] {standing} standing");
        int pages = ShelfPages(standing);
        for (int i = 0; i < GrammarFragments && pages > 0; i++)
            if (!StoryFlags.Has(FlagGrammar + i)) { StoryFlags.Set(FlagGrammar + i); pages--; }
        Say(standing >= Remiris.Shared.Constants.ShelvesForTwoPages ? StoryDraft.ShelvesAll : standing >= Remiris.Shared.Constants.ShelvesForOnePage ? StoryDraft.ShelvesSome.Replace("{n}", standing.ToString()) : StoryDraft.ShelvesFew);
        _kid?.Post($"Field Grammar {GrammarPct()}%");
    }

    /// <summary>12/30: talks whose hand-built fight is only the scouts on the road there. The quest's own encounter (the birds over
    /// Kaelin's grove, the Binders in Lirael's Wound) still plays; it was skipped with the rest.</summary>
    public static readonly HashSet<string> RoadPieces = new() { "a3_scout_groves", "a3_scout_veil" };

    /// <summary>Off in tests that count a route's fights by hand.</summary>
    public static bool RouteEncountersOn = true;
    public int RouteEncountersPlayed { get; private set; }

    /// <summary>12/16 audit: 42 of the 47 encounters written for route quests never played, because a quest with a talk was
    /// left to its talk. A talk quest now plays its own encounter where its file says ("before" its last talk or "after"
    /// it), unless one of its talks already has a hand-built fight (SetPieces), it is a labyrinth, or the Open Board serves
    /// it. Where a quest lists several (the four District Price gates), one plays.</summary>
    public static List<Encounters.Def> RouteEncounters(string quest, string order)
    {
        var none = new List<Encounters.Def>();
        if (!RouteEncountersOn || quest.StartsWith("q_lab_") || BoardQuests.Contains(quest)) return none;
        if (!QuestLog.All.TryGetValue(quest, out var q) || q.Talk.Length == 0 || q.Talk.Any(t => HasSetPiece(t) && !RoadPieces.Contains(t))) return none;
        var all = Encounters.Ids().Select(Encounters.Get).Where(d => d != null && d.Quest == quest && d.Win != "spar").OrderBy(d => d.Id).ToList();
        if (all.Count(d => Encounters.Over(d.Id)) >= Remiris.Shared.Constants.RouteEncountersPerQuest) return none;
        return all.Where(d => !Encounters.Over(d.Id) && !(MoonOn && d.Id == ScaffoldFight) && (order == "" || d.Order == order)).Take(Remiris.Shared.Constants.RouteEncountersPerQuest).ToList();
    }

    async Task PlayRouteEncounters(int g, string quest, string order)
    {
        foreach (var d in RouteEncounters(quest, order))
        {
            if (d.Id == ScaffoldFight) await ScaffoldClimb(g);   // 12/31 (CampaignScaffold.cs)
            else if (FightRooms.TryGetValue(d.Id, out var room))
            {
                var here = _kid.GlobalPosition;
                await FightAt(g, d, room, 0f);
                if (!Alive(g)) return;
                Place(here);
            }
            else
            {
                if (d.Goal.Length > 0) Say(d.Goal);
                await StageFight(g, d);
            }
            if (!Alive(g)) return;
            Encounters.Report(d.Id, "won");
            RouteEncountersPlayed++;
        }
    }

    /// <summary>Is this the quest's last talk still to play (its "before" fight goes in front of it)?</summary>
    bool LastTalkOf(string quest, List<string> either)
        => QuestLog.All.TryGetValue(quest, out var q)
           && q.Talk.Where(t => !either.Contains(t)).All(t => StoryFlags.Has("scene." + t) || !Remiris.Systems.QuestCampaign.ForThisPlayer(t));
}
