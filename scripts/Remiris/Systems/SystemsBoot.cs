using Godot;

namespace Remiris.Systems;

/// <summary>Autoload (one line in project.godot): starts the systems that listen to the world state, so they need no
/// hooks in game code. The Heart band follows every Heart change; the shelter builds its free stages as they open.</summary>
public partial class SystemsBoot : Node
{
    float _vitalsT;
    /// <summary>12/09 three stats: seat 1's health max follows Physical (four times a second; cheap).</summary>
    public override void _Process(double delta)
    {
        Builds.Tick((float)delta);   // 12/29: the perks that are rules
        _vitalsT -= (float)delta; if (_vitalsT > 0f) return; _vitalsT = 0.25f;
        foreach (var n in GetTree().GetNodesInGroup("player")) if (n is Remiris.Player.PlayerController p) { Growth.SyncVitals(p); Remiris.Characters.PlayerBuild.Sync(p); }   // 12/29: the body follows training, a step a day
    }

    public override void _Ready()
    {
        HeartBands.Hook();
        Virtues.Hook();
        Shelter.AutoBuild();
        Growth.Install();   // v9 progression: level table, string growth, smith caps, trust payoffs
        NgPlus.Install();   // v9 NG+: encounter remix and the gear and map carry
        Wealth.Install();   // v9 money scale: rich 20,000, the king 100,000; the Verge mark
        Remiris.UI.AccessOverlay.Install(this);   // 12/04: sound captions, the beat ring, text size
        Bounties.Install();   // 12/04: the work board's bounties (dawn postings, raid-watch seeds, pay on the fight's end)
        Bounties.Stage = (root, enc, at, p) => Remiris.Story.EncounterStage.BeginNear(root, enc, at, p as Remiris.Player.PlayerController);   // combat 0034 glue
        Remiris.Story.EncounterStage.WardOf = f => f.WardPower.Length > 0 && Remiris.Shared.Elements.TryParse(f.WardPower, out var pol) ? pol : null;   // combat 0034 glue
        RoadEvents.Stage = (root, enc, at, p) => Remiris.Story.EncounterStage.BeginNear(root, enc, at, p as Remiris.Player.PlayerController);   // quests 0022 glue: road fights on the combat stage
        RoadEvents.Scene = (parent, id, at, yaw) => Remiris.Art.ProxyProps.RoadScene(parent, id, at, yaw);   // verge art glue: the road event's scene
        RoadEvents.Look = (scene, word) => { if (scene is Node3D n) Remiris.Art.ProxyProps.SetAll(n, word); };   // verge art glue: doused, burnt, fixed ...
        var talkBeats = new Remiris.Levels.LevelBeats { Name = "CompanionTalkBeats", Player = () => GetTree()?.GetFirstNodeInGroup("player") as Remiris.Player.PlayerController };
        AddChild(talkBeats);
        CompanionTalks.Play = id => talkBeats.Play(id);
        AmbientLines.PlayTalk = id => talkBeats.Play(id);   // systems lane 12/10: a street meeting with a choice is a talk   // quests 0024 glue: camp, personal-quest, romance and pair talks play as level beats
        Remiris.Levels.RegionKit.FaunaSeen = (c, p) => Fauna.Seen(c, p as Remiris.Player.PlayerController);   // AI sea glue
        CityWorks.Look = (p, id, st, word) => Remiris.Art.ProxyProps.Work(p, id, st, word);   // quests 0025 + works art glue
        CityWorks.Say = (who, line) => (GetTree()?.GetFirstNodeInGroup("player") as Remiris.Player.PlayerController)?.Post((who.Length > 0 ? char.ToUpperInvariant(who[0]) + who[1..] : who) + ": " + line);   // a companion's first-sight bark
        Foci.Watch();   // 12/10: clearing a labyrinth gives the focus in its Keeper room
        Foci.Post = line => (GetTree()?.GetFirstNodeInGroup("player") as Remiris.Player.PlayerController)?.Post(line);
        QuestRemix.Tell = line => (GetTree()?.GetFirstNodeInGroup("player") as Remiris.Player.PlayerController)?.Post(line);   // 12/04 v10: a remixed quest's offer line (only the player remembers)
        // combat glue (v9-combat/on-eb4c310 README): smith works, boss arena art, captain duels, co-op combo feedback
        Remiris.Combat.SmithHooks.Value = SmithWork.Value;
        Remiris.Combat.SmithHooks.Worn = SmithWork.WornValue;
        Remiris.Levels.BossArenaChemistry.Dress = (n, id) => Remiris.Art.ProxyProps.SwapBoxes(n, id);
        Remiris.Levels.BossArenaChemistry.PriestLight = (n, id, on) => Remiris.Art.ProxyProps.PriestLight(n, id, on);
        Remiris.Levels.BossArenaChemistry.SetState = (n, st) => { if (n is Node3D p) Remiris.Art.ProxyProps.SetState(p, st); };
        Remiris.Levels.BossArenaChemistry.SkyProp = Remiris.Art.ProxyProps.SkyProp;
        Remiris.Levels.BossArenaChemistry.DressMote = m => Remiris.Art.ProxyProps.DressMote(m);
        Remiris.AI.CaptainDuel.Dress = e => Remiris.Art.ProxyFoe.DressCaptain(e);
        Remiris.AI.CaptainDuel.Play = (e, clip) => Remiris.Art.ProxyFoe.PlayCaptain(e, clip);
        Remiris.AI.CaptainDuel.Arena = (n, id) => n is Node3D p ? Remiris.Art.ProxyProps.Arena(p, id) : null;
        Remiris.World.ElementCombos.Combo += (r, at, a, b) => Remiris.Feedback.ComboFeedback.Fire(r.Name, r.Setup, r.Finish, at, a, b);
        // quests 0028 glue: a missable warning reaches the player
        Completion.Warn = (act, titles) => (GetTree()?.GetFirstNodeInGroup("player") as Remiris.Player.PlayerController)?.Post(Completion.LastWarning);
        Growth.Dress = (body, id) => { if (string.IsNullOrEmpty(id)) Remiris.Art.ArmourLook.Strip(body); else Remiris.Art.ArmourLook.Wear(body, id); };   // loot art glue (quests 0018)
        ItemArt.Icon = (id, size, grade) => Remiris.UI.UiKit.IconRect("item:" + id, size, grade);   // loot art glue (quests 0018)
        Remiris.Levels.RegionKit.HookNews();   // AI r5: the player's deeds become the townsfolk's news
        Remiris.AI.PacingDirector.Road.Install();   // AI r5: the director seeds bounties from trouble and paces the road (RoadEvents.Hold)
        Remiris.Levels.RegionKit.FaunaSeen = (c, p) => Fauna.Seen(c, p as Remiris.Player.PlayerController);   // AI sea glue: the director's sky whale tells the quests thread
        Remiris.AI.CultLife.Install(); EcologySpawner.CultWeight = Remiris.AI.CultLife.Weight;   // AI r6: the Cult's living-world layer
        Remiris.AI.AiTuning.Load();   // AI r10: the AI's prototype numbers from data/ai/ai_tuning.json
        Remiris.AI.StealthWorld.Install();   // AI r7: the open world's stealth layer (Shroud, lamps and fires at night, spotters, alarms)
        Remiris.AI.CoopAi.Install();   // AI r8: co-op threat, the reviver, the director for two, the companion's anchor
        GateStage.Stage = (root, gate, at, p) => Remiris.Story.GateFights.Stage(root, gate, at, p as Remiris.Player.PlayerController);   // combat: the gate guards (reckoning or the Back Way forcing fight)
        Remiris.Coop.GuestSaves.Seat2Marks = () => Remiris.Coop.CoopPurse.Marks(1);   // quests 0012 glue: seat 2 purse in saves
        Remiris.Coop.GuestSaves.SetSeat2Marks = m => { if (Remiris.Coop.CoopPurse.Guest != null) Remiris.Coop.CoopPurse.Guest.Marks = m; else Remiris.Coop.CoopPurse.SetLoose(m); };
        LabyrinthPlan.Install();   // 12/04: the labyrinth Provings pay on their first win
        RunStats.Install();   // 12/04: the fight record (ws.stats.*) and its feats
        Loot.Install();   // 12/04: foe drops to the pack, labyrinth rewards on their flags
        Fauna.Install();   // 12/04 Azure Expanse: charged fauna seen, calmed and killed (quest steps, the sky whale wonder)
        AddChild(new FaunaWatch { Name = "FaunaWatch" });
        RoadEvents.Install();   // 12/04: roadside world events (caravans, migrations, Cult patrols, weather)
        AddChild(new RoadWatch { Name = "RoadWatch" });
        ElementTrees.Install();   // 12/04 audit: tree.<power>.tier<n> from the power's skill (the own steps open at tier 5)
        CityWorks.Install();
        Deeds.Install();   // 12/30: what each district remembers of the player
        Deeds.Notice += line => (GetTree()?.GetFirstNodeInGroup("player") as Remiris.Player.PlayerController)?.Post(line);
        NightRules.Install();   // 12/30: the watch learns at dawn what it saw
        DistrictPosts.Install();   // 12/30: rebuilt districts at work (after CityWorks, whose dawn raises the houses)
        DistrictPosts.Notice += line => (GetTree()?.GetFirstNodeInGroup("player") as Remiris.Player.PlayerController)?.Post(line);
        DistrictPrice.Install();   // 12/13: a finished work wins back a dark district
        Completion.Install();
        QuestRemix.Install();   // 12/04: NG+ side quest remixes (ambush, early, richer)
        CompanionTalks.Install();   // 12/04 companion pass: camp talks, personal quests, romance, pair conversations
        TalkSpots.Install();        // 12/04 v10: a story road meeting's choice goes to WorldContent.Choose when its talk ends
        Coaching.Install();         // 12/09 v10 rulings: talks that speak a coaching line mark it taught (Help recall list)
        AddChild(new PlaceWatch { Name = "PlaceWatch" });
        AddChild(new AmbientVoice { Name = "AmbientVoice" });   // systems lane 12/10: barks, walking banter, law and street lines
    }
}
