using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Characters;
using Remiris.Core;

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
        if (Signs() == null || _kid == null || quest.StartsWith("q_lab_") || quest.StartsWith("q_main_sc_p_")) return;
        string where = PlaceOf(quest);
        if (!PlaceGates.TryGetValue(where, out var gate)) { _atPlace = where; return; }
        if (_atPlace == where) return;
        var at = Clear(GatePoint(gate.Sign, Remiris.Shared.Constants.QuestPlaceGateInset));
        _atPlace = where;
        if (Flat(at - _kid.GlobalPosition) < 4f) return;
        string who = TalkBodies.GetValueOrDefault(talk) ?? FirstSpeaker(talk);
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
        while (Alive(g) && Flat(at - _kid.GlobalPosition) > Remiris.Shared.Constants.QuestPlaceReach)
        {
            Objective = goal.Length > 0 ? goal : "Go to " + gate.Name;
            if (_skip) { _skip = false; _kid.GlobalPosition = at + Vector3.Up * 0.3f; _kid.Velocity = Vector3.Zero; break; }
            await Frame();
        }
        ClearMarkers();
        PlacesWalked++; LastPlaceWalked = where;
    }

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
        foreach (var d in defs)
        {
            foreach (var wave in Encounters.Plan(d.Id))
            {
                var foes = wave.Foes;
                await Fight(g, d.Title, () =>
                {
                    var at = _kid.GlobalPosition; var list = new List<EnemyAI>(); int k = 0, n = foes.Sum(f => f.Count);
                    foreach (var f in foes)
                        for (int i = 0; i < f.Count; i++, k++)
                        {
                            float a = k * Mathf.Tau / Mathf.Max(1, n);
                            var e = Spawn(Remiris.Systems.BountyStage.DefFor(f.Kind), at + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * Remiris.Shared.Constants.QuestEncounterRing);
                            if (f.Kind.StartsWith("thrall_hulk_")) e.SetMeta("hulk_hand", f.Kind["thrall_hulk_".Length..]);
                            e.SetMeta("kind", f.Kind);
                            list.Add(e);
                        }
                    return list.ToArray();
                });
                if (!Alive(g)) return true;
            }
            Encounters.Report(d.Id, "won");
            QuestEncountersPlayed++;
        }
        string doneFlag = "quest." + quest[2..] + ".done";   // the quest's own "done" check is earned now, not forced
        if (Remiris.Systems.QuestCampaign.NonTalkChecks().Contains(doneFlag)) StoryFlags.Set(doneFlag);
        return true;
    }
}
