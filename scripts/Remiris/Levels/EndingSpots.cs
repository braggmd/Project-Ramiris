using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Levels;

/// <summary>v9.0 M5: the five ending places in the moon's window room, playable. Each takes the normal inputs
/// (walk, cast, hold Use) as data/endings/ending_places.json describes its act, and commits through the game's own
/// EndingPlaces.Act at the commit point. Before the commit nothing happens and the player can walk away. A place that will
/// not answer this run still takes the first input and gives its one-line refusal (RefusalShown; a dialogue id is raised
/// as Refused for the caller to play).
///   stair_of_seven  cast each power into its socket, bottom to top; with all seven lit, climb; at the top the next two
///                   casts are the two powers given up (GivenUp); the second commits.
///   seal_stone      hold Use with both hands on the stone: the powers go out one by one over 12 s (PowersOut);
///                   letting go gives them back; the last one commits. A sworn companion can kneel in the ring instead
///                   (CompanionKneels): stepping out of the ring commits with them as the vessel.
///   iron_ring       Use: set one full group's carried tokens (HasTokens(group)); the last token commits.
///   tether_line     hold Use on the anchor: one Ring district goes dark every 2 s (DistrictsDark); letting go before the
///                   sixth stops it; holding past the sixth commits. (The game's data still calls it lamp_line.)
///   black_seam      empty both hands and walk in; armed, the seam pushes the player out; the third marked step commits.</summary>
public partial class EndingSpots : SiteKit
{
    public sealed class Spot
    {
        public string Id = "", Place = "";
        public Vector3 At, To;
        public bool Refused;
    }
    public readonly Dictionary<string, Spot> Spots = new();
    public string Committed { get; private set; } = "";
    public string RefusalShown { get; private set; } = "";
    public event Action<string> Refused, Commit;
    /// <summary>Does the player carry a full set of this group's tokens (companion oaths, the Council's seal, ...)?
    /// The items are the game thread's; this reads flag token.&lt;group&gt; until they exist.</summary>
    public Func<string, bool> HasTokens = Carried;
    /// <summary>12/31: what the player really carries. Every sworn companion has given an oath token; the other three sets are items
    /// (ending_places.json groups).</summary>
    public static bool Carried(string g) => StoryFlags.Has("token." + g) || g switch
    {
        "companions" => EndingRun.Companions.Any(c => StoryFlags.Has($"companion.{c}.oath")),
        "council" => StoryFlags.Has("item.council_seal"),
        "veiled_flame" => StoryFlags.Has("item.flame_signet"),
        "guard_officers" => StoryFlags.Has("item.officer_badges"),
        _ => false,
    };
    /// <summary>Weapons or anything carried in either hand.</summary>
    public Func<bool> Armed;
    public string CompanionInRing { get; private set; } = "";
    public int RefusalsSaid { get; private set; }
    public bool StairLit => Sockets.Count > 0 && SocketsLit >= Sockets.Count;
    /// <summary>12/31: thrown back by the Celestial with a hand on the stone or the anchor: this long to get back to it.</summary>
    float _grace, _stepSafe;
    /// <summary>12/31: the player has stood in the ring since a companion knelt (asked from outside it, the seal closed at once).</summary>
    bool _inRing;

    // stair
    public int SocketsLit { get; private set; }
    public readonly List<Vector3> Sockets = new();
    public readonly List<string> GivenUp = new();
    static readonly (string power, Polarity pol)[] Order =
    {
        ("pyre", Polarity.Thermal), ("hoarfrost", Polarity.Kinetic), ("volt", Polarity.Electrostatic), ("aqua", Polarity.Aqua),
        ("thrum", Polarity.Resonant), ("draw", Polarity.Gravitational), ("dawnlight", Polarity.Luminous),
    };
    // seal, tether
    public float SealHeld { get; private set; }
    public int PowersOut => Mathf.Min(7, Mathf.FloorToInt(SealHeld / (LevelTuning.SealSeconds / 7f)));
    public float TetherHeld { get; private set; }
    public int DistrictsDark => Mathf.Min(LevelTuning.TetherStones, Mathf.FloorToInt(TetherHeld / LevelTuning.DistrictSeconds));
    // seam
    public int SeamSteps { get; private set; }
    public int PushedOut { get; private set; }
    bool _seamOut = true;
    public StoryUi Ui { get; private set; }
    bool _choosingTokens;
    List<string> _tokenGroups = new();

    protected override void Build()
    {
        Armed = () => P != null && IsInstanceValid(P) && (P.HeldIn(Remiris.Field.Hand.Left) != null || P.HeldIn(Remiris.Field.Hand.Right) != null || P.MaulDrawn);
        if (!EndingPlaces.Loaded) EndingPlaces.Load(new List<string>());
        foreach (var r in Level.Data.AllRooms)
            foreach (var o in r.Objects.Where(o => o.Kind == "ending_place"))
            {
                var s = new Spot { Id = o.Id, Place = o.Str("place"), At = Level.World(r, o.Pos), To = o.To is { } to ? Level.World(r, to) : Level.World(r, o.Pos) };
                Spots[s.Place] = s;
                if (s.Place == "stair_of_seven")
                {
                    foreach (var (power, _) in Order)   // the loader's socket markers, one per step
                        if (Level.Markers.TryGetValue($"{o.Id}_{power}", out var m)) Sockets.Add(m.GlobalPosition);
                    for (int i = 0; i < Sockets.Count; i++)
                    {
                        int k = i;
                        Add($"stair_socket_{i + 1}", "stair_socket", Sockets[i], 3.3f,   // (a step is 3.1 m deep: from below a cast can only meet its front edge)
                            (pol, _) => StairCast(k, pol));
                    }
                }
            }
        if (Spots.TryGetValue("seal_stone", out var seal)) Block("SealRing", seal.At, new Vector3(0.1f, 0.02f, 0.1f), Lit, false);
        for (int i = 0; i < 3 && Spots.TryGetValue("black_seam", out var seam); i++)
            Block($"SeamStep_{i + 1}", seam.At.Lerp(seam.To, (i + 1) / 4f) + Vector3.Up * 0.02f, new Vector3(1.2f, 0.03f, 0.6f), Mat("#3A3440", 0.3f), false);
    }

    EndingPlaces.Place PlaceOf(string place) => EndingPlaces.Of(place) ?? (place == "tether_line" ? EndingPlaces.Of("lamp_line") : null);

    /// <summary>The place's first input this run: refuse once, out loud, if it will not answer.</summary>
    bool Answers(string place)
    {
        var p = PlaceOf(place);
        if (p != null && EndingPlaces.Answers(p)) return true;
        if (Spots.TryGetValue(place, out var s) && !s.Refused)
        {
            s.Refused = true;
            RefusalShown = place; RefusalsSaid++;
            if (p != null && EndingPlaces.RefusalIsTalk(p)) Refused?.Invoke(p.Refusal);
            Say(p == null ? "Nothing here answers." : EndingPlaces.RefusalIsTalk(p) ? "It does not answer you. Not this time." : p.Refusal);
        }
        return false;
    }

    void Do(string place, string group = "", string vessel = "player")
    {
        if (Committed != "") return;
        var p = PlaceOf(place);
        var ending = p == null ? null : EndingPlaces.Act(p.Id, group, vessel);
        if (ending == null) { Say(EndingPlaces.LastRefusal); return; }
        Committed = place;
        EndingRun.Commit();
        Level.SetState($"{place}.committed");
        Commit?.Invoke(ending);
    }

    /// <summary>12/31: on the last run of all the seven sockets are burning before the player comes in (a5_final_king says so).</summary>
    public void LightStair()
    {
        while (SocketsLit < Sockets.Count) Block($"StepLit_{++SocketsLit}", Sockets[SocketsLit - 1], new Vector3(1f, 0.1f, 1f), Lit, false);
    }

    // ---- the Stair of Seven
    void StairCast(int socket, Polarity pol)
    {
        if (Committed != "" || !Answers("stair_of_seven")) return;
        if (SocketsLit < Sockets.Count)
        {
            if (socket != SocketsLit || Order[socket].pol != pol) return;
            SocketsLit++;
            Block($"StepLit_{socket + 1}", Sockets[socket], new Vector3(1f, 0.1f, 1f), Lit, false);
            Remiris.Field.StairFlair.StepLit(this, Sockets[socket], pol, SocketsLit == Sockets.Count, Sockets[^1]);
            Say(SocketsLit == Sockets.Count ? "Seven steps lit. Climb." : $"The {Order[socket].power} step lights.");
            return;
        }
        // at the top: the next two casts are the powers given up
        if (socket != Sockets.Count - 1 || PlayerAt.DistanceTo(Sockets[^1]) > LevelTuning.StairTopReach) return;
        var power = Order.First(o => o.pol == pol).power;
        if (GivenUp.Contains(power)) return;
        GivenUp.Add(power);
        Remiris.Field.StairFlair.GiveUp(this, Sockets[^1], pol);
        WorldState.Set($"ending.gave_up.{GivenUp.Count}", power);
        Say(GivenUp.Count == 1 ? $"You give {power} to the light." : $"And {power}. That is the cost.");
        if (GivenUp.Count == 2) Do("stair_of_seven");
    }

    /// <summary>Saiya's Ascension: with all seven sockets lit, the player gives Saiya the First King's lamp at the foot of
    /// the stair and lets go (ending_places.json companionVersion). She climbs; the player keeps all seven powers.</summary>
    public bool GiveSaiyaTheLamp()
    {
        if (Committed != "" || !Answers("stair_of_seven") || SocketsLit < Sockets.Count) return false;
        if (EndingRun.SaiyaClimbs() == null) { Say("She shakes her head. Not her climb. Not this time."); return false; }
        Committed = "stair_of_seven";
        Level.SetState("stair_of_seven.committed");
        Commit?.Invoke(EndingPlaces.Chosen);
        return true;
    }

    // ---- the seal stone and the tether anchor: held
    bool HeldAt(string place, float reach) => Spots.TryGetValue(place, out var s) && UseHeld && Near(s.At, reach);

    void TickSeal(float d)
    {
        if (!Spots.TryGetValue("seal_stone", out var s)) return;
        if (CompanionInRing != "")
        {
            float off = (PlayerAt with { Y = 0 }).DistanceTo(s.At with { Y = 0 });
            if (off <= LevelTuning.SealRing) _inRing = true;
            else if (_inRing) Do("seal_stone", "", CompanionInRing);
            return;
        }
        if (HeldAt("seal_stone", LevelTuning.SealReach))
        {
            if (SealHeld == 0f && !Answers("seal_stone")) return;
            int was = PowersOut;
            SealHeld += d; _grace = Mathf.Max(_grace, LevelTuning.LetGoGrace);   // 12/31: a hand off to parry is not letting go
            if (PowersOut > was && PowersOut < 7) Say($"A power goes out. {7 - PowersOut} left.");
            if (SealHeld >= LevelTuning.SealSeconds) Do("seal_stone");
        }
        else if (SealHeld > 0f && (_grace -= d) <= 0f) { SealHeld = 0f; Say("You let go. Your powers come back."); }
    }

    /// <summary>A sworn companion walks into the ring and kneels (the game thread's companion calls it).</summary>
    public bool CompanionKneels(string id)
    {
        if (Committed != "" || !Answers("seal_stone")) return false;
        CompanionInRing = id; _inRing = Feet == null && Spots.TryGetValue("seal_stone", out var s) && (PlayerAt with { Y = 0 }).DistanceTo(s.At with { Y = 0 }) <= LevelTuning.SealRing;
        Say("They kneel in the ring. Step out, and the seal closes on them.");
        return true;
    }

    public void CompanionStands() { if (Committed == "" && CompanionInRing != "") { CompanionInRing = ""; Say("They get up. The ring stays open."); } }

    /// <summary>A game of the Celestial's caught the player: the step in hand is undone (celestial.json onCaught). One step, never the
    /// whole act, and a hold can be taken up again for a few seconds (thrown 6 m off the stone, twelve seconds could never be held).</summary>
    public void Caught()
    {
        if (Committed != "" || GivenUp.Count > 0) return;
        _grace = LevelTuning.CaughtGrace;
        if (SealHeld > 0f || TetherHeld > 0f)
        {   // 12/31: as on the stair, thrown off again soon after costs the time but nothing more (at a throw every four seconds an average bot had hold of the anchor for two minutes and got nowhere)
            if (_stepSafe > 0f) { Say("Thrown off, but nothing slips back. Get your hands on it again."); return; }
            _stepSafe = LevelTuning.StepSafe;
        }
        if (SealHeld > 0f) { SealHeld = Mathf.Max(0.01f, SealHeld - LevelTuning.SealSeconds / 7f); Say("Thrown off the stone. One power comes back. Get your hands on it again."); }
        else if (TetherHeld > 0f) { TetherHeld = Mathf.Max(0.01f, TetherHeld - LevelTuning.DistrictSeconds); Say("Thrown off the anchor. One district lights again."); }
        else if (SocketsLit > 0 && !StairLit && _stepSafe <= 0f)
        {   // one step at a time: thrown again before it is lit once more, nothing further is lost (each slap took one, faster than Aqua's can be poured)
            _stepSafe = LevelTuning.StepSafe;
            SocketsLit--;
            GetNodeOrNull($"StepLit_{SocketsLit + 1}")?.Free();
            Say("Thrown back. The last step goes dark.");
        }
    }

    /// <summary>What the place in reach asks for, in one line ("" with none in reach). One that has already said no is not offered again.</summary>
    public string Hint()
    {
        if (Committed != "" || CompanionInRing != "") return CompanionInRing != "" ? "Step out of the ring to close the seal" : "";
        if (Spots.TryGetValue("stair_of_seven", out var stair) && Sockets.Count > 0)
        {
            if (StairLit && Near(Sockets[^1], LevelTuning.StairTopReach)) return GivenUp.Count == 0 ? "Whatever you cast now, you give" : "One more";
            int next = Mathf.Min(SocketsLit, Sockets.Count - 1);
            if (!StairLit && Near(Sockets[next], 9f)) return $"Cast {Order[next].power} into the step's socket";
        }
        if (Spots.TryGetValue("seal_stone", out var seal) && !seal.Refused && Near(seal.At, LevelTuning.SealReach + 0.6f)) return "Hold E: both hands on the stone";
        if (Spots.TryGetValue("tether_line", out var anchor) && !anchor.Refused && Near(anchor.At, LevelTuning.SealReach + 0.6f)) return "Hold E: pull the anchor stone";
        if (Spots.TryGetValue("iron_ring", out var ring) && !ring.Refused && Near(ring.At, LevelTuning.RingReach)) return "E: set tokens in the ring";
        if (Spots.TryGetValue("black_seam", out var seam) && !seam.Refused && Near(seam.At, 5f)) return Armed?.Invoke() == true ? "Empty both hands to walk into the seam" : "Walk into the seam";
        return "";
    }

    void TickTether(float d)
    {
        if (HeldAt("tether_line", LevelTuning.SealReach))
        {
            if (TetherHeld == 0f && !Answers("tether_line")) return;
            int was = DistrictsDark;
            TetherHeld += d; _grace = Mathf.Max(_grace, LevelTuning.LetGoGrace);
            if (DistrictsDark > was) Say($"Through the window, a district goes dark. {DistrictsDark}.");
            if (DistrictsDark >= LevelTuning.TetherCommit) Do("tether_line");
        }
        else if (TetherHeld > 0f && (_grace -= d) <= 0f)
        {
            int dark = DistrictsDark;
            TetherHeld = 0f;
            WorldState.Set("ending.tether.scarred", dark);
            if (dark > 0) Say($"You let go. {dark} districts will light again, scarred.");
        }
    }

    // ---- the iron ring
    void TickRing()
    {
        if (!Spots.TryGetValue("iron_ring", out var s)) return;
        if (_choosingTokens)
        {
            var ui = Card();
            if (ui.Choice < 0) return;
            int pick = ui.Choice;
            ui.Close();
            _choosingTokens = false;
            if (pick < _tokenGroups.Count) SetTokens(_tokenGroups[pick]);
            return;
        }
        if (!UsePressed || !Near(s.At, LevelTuning.RingReach) || !Answers("iron_ring")) return;
        _tokenGroups = (PlaceOf("iron_ring")?.Groups ?? Array.Empty<string>()).Where(g => HasTokens(g)).ToList();
        if (_tokenGroups.Count == 0) { Say("The ring is empty. It wants something set into it. You carry nothing that fits."); return; }
        _choosingTokens = true;
        Card().Open("THE IRON RING", "Six sockets at hip height. Whose tokens do you set into them?\n\n[color=#b08a3a]" + StoryDraft.Tag + "[/color]",
            _tokenGroups.Select(g => g.Replace('_', ' ')).Append("Not now").ToArray());
    }

    /// <summary>Set one group's tokens; the last one commits (tests call it).</summary>
    public void SetTokens(string group)
    {
        if (Committed != "" || !Answers("iron_ring") || !HasTokens(group)) return;
        Say("You set the tokens in, one by one. The last one bites.");
        Do("iron_ring", group);
    }

    StoryUi Card()
    {
        if (Campaign.Instance != null && IsInstanceValid(Campaign.Instance) && Campaign.Instance.Ui != null) return Campaign.Instance.Ui;
        if (Ui == null) { Ui = new StoryUi { Name = "EndingUi" }; AddChild(Ui); }
        return Ui;
    }

    // ---- the black seam
    void TickSeam()
    {
        if (!Spots.TryGetValue("black_seam", out var s)) return;
        var a = s.At with { Y = 0 }; var b = s.To with { Y = 0 }; var p = PlayerAt with { Y = 0 };
        var ab = b - a;
        float t = (p - a).Dot(ab) / ab.LengthSquared();
        bool inside = t >= 0f && t <= 1f && (a + ab * t).DistanceTo(p) <= LevelTuning.SeamWidth * 0.5f && Mathf.Abs(PlayerAt.Y - s.At.Y) < 2f;
        if (!inside) { _seamOut = true; if (SeamSteps < 3) SeamSteps = 0; return; }
        if (_seamOut)
        {
            _seamOut = false;
            if (!Answers("black_seam")) { PushOut(s, a, ab); return; }
            if (Armed?.Invoke() == true) { PushedOut++; Say("The seam pushes you back out. Empty your hands."); PushOut(s, a, ab); return; }
        }
        int step = Mathf.Clamp(Mathf.FloorToInt(t * 4f), 0, 3);
        if (step > SeamSteps)
        {
            SeamSteps = step;
            if (step < 3) Say(step == 1 ? "One step in. The light goes out around you." : "Two. You could still turn round.");
            else Do("black_seam");
        }
    }

    void PushOut(Spot s, Vector3 a, Vector3 ab)
    {
        var outside = s.At - ab.Normalized() * 1.5f;
        if (Feet != null) Feet = outside;
        else if (P != null && IsInstanceValid(P)) P.GlobalPosition = outside + Vector3.Up * 0.1f;
        _seamOut = true;
    }

    protected override void Tick(float d)
    {
        if (Committed != "") return;
        _stepSafe -= d;
        TickSeal(d);
        TickTether(d);
        TickRing();
        TickSeam();
    }
}
