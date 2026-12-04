using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Levels;

/// <summary>v9 (OPTION, story thread's big fight scripts gf_cas_ot_*): Overtime when every priest is dead. Cassius
/// walks the wagons' road himself ("You took all my fingers. So I'll use my hands."). At three farms along the road he
/// kneels with a palm on the earth; the ground greys for <see cref="KneelSeconds"/>. A power cast at him, or the bike
/// rammed into him, breaks his guard and saves the farm (gf_cas_ot_saved); a kneel that runs out takes it
/// (gf_cas_ot_lost, ws.overtime.rite.N=lost). With all three resolved he leaves (gf_cas_ot_end). Any farm taken loses
/// Overtime and the end district pays, as a wagon through the gate does. [DRAFT - Claude] numbers are guesses.</summary>
public partial class OvertimeKit
{
    public static float KneelSeconds = 10f, CassiusWalk = 4f;
    public static readonly float[] RiteAt = { 0.3f, 0.6f, 0.9f };
    /// <summary>True when Overtime runs as Cassius's walk (every priest dead when the race starts).</summary>
    public bool CassiusWalks { get; private set; }
    public CsgBox3D Cassius { get; private set; }
    public float CassiusS { get; private set; }
    public int Rite { get; private set; } = -1;   // the rite-point he is kneeling at, or -1
    public float KneelLeft { get; private set; }
    public readonly List<string> Rites = new();   // saved | lost, in order
    public LevelBeats Beats { get; private set; }
    public static System.Func<bool> AllPriestsDead = () => Campaign.PriestsDown() >= Campaign.PriestCount;

    void MakeBeats()
    {
        if (Beats != null) return;
        Beats = new LevelBeats { Name = "OvertimeBeats", Player = () => P };
        AddChild(Beats);
    }

    /// <summary>At the race start: Cassius walks instead of the wagons when no priest lives.</summary>
    bool StartCassius()
    {
        if (!AllPriestsDead()) return false;
        CassiusWalks = true;
        MakeBeats();
        foreach (var w in Wagons) { w.Stopped = true; w.Body.Visible = false; if (w.Body is CsgShape3D cs) cs.UseCollision = false; }
        Cassius = Block("Cassius", RoadAt(0f) + Vector3.Up * 1f, new Vector3(0.6f, 2f, 0.6f), Mat("#2A2630", 0.3f), true);
        Add("cassius", "cassius", RoadAt(0f), 2.2f, (pol, _) => BreakKneel());
        Beats.Play("gf_cas_ot_start");
        Remiris.Story.CombatBarks.Boss("archon_cassius", "ot_start", Cassius);   // boss fight lines v2
        Remiris.Story.CombatBarks.BossCompanion("archon_cassius", "start");
        return true;
    }

    void CassiusTick(float d)
    {
        if (Rite >= 0)
        {
            KneelLeft -= d;
            if (KneelLeft <= 0f) ResolveRite(false);
            return;
        }
        if (Rites.Count >= RiteAt.Length) return;
        CassiusS += CassiusWalk * d;
        float next = RiteAt[Rites.Count] * RoadLength;
        if (CassiusS >= next)
        {
            CassiusS = next;
            Rite = Rites.Count;
            KneelLeft = KneelSeconds;
            if (Cassius != null) Cassius.Size = new Vector3(0.6f, 1.1f, 0.6f);   // kneeling
            Beats.Play("gf_cas_ot_stop");
            Say("He kneels in a farmyard. The ground under the house starts to go grey.");
        }
        PlaceCassius();
    }

    void PlaceCassius()
    {
        var at = RoadAt(CassiusS);
        if (Cassius != null) Cassius.GlobalPosition = at + Vector3.Up * (Rite >= 0 ? 0.55f : 1f);
        var piece = Pieces.FirstOrDefault(p => p.Id == "cassius");
        if (piece != null) piece.At = at;
    }

    /// <summary>A cast or a ram while he kneels: the farm is saved.</summary>
    public bool BreakKneel()
    {
        if (!CassiusWalks || Rite < 0) return false;
        ResolveRite(true);
        return true;
    }

    void ResolveRite(bool saved)
    {
        int i = Rite;
        Rite = -1;
        Rites.Add(saved ? "saved" : "lost");
        WorldState.Set($"overtime.rite.{i + 1}", saved ? "saved" : "lost");
        if (Cassius != null) Cassius.Size = new Vector3(0.6f, 2f, 0.6f);
        Beats.Play(saved ? "gf_cas_ot_saved" : "gf_cas_ot_lost");
        Remiris.Story.CombatBarks.ResetSpeakerGap(null);
        Remiris.Story.CombatBarks.Boss("archon_cassius", saved ? "ot_saved" : "ot_lost", Cassius);
        Say(saved ? "He reels back off the earth. The grey drains out of the yard." : "The house is still standing. It's very quiet.");
        if (Rites.Count < RiteAt.Length) return;
        Beats.Play("gf_cas_ot_end");
        Remiris.Story.CombatBarks.BossCompanion("archon_cassius", "withdraw");   // he folds away
        if (Cassius != null) { Cassius.Visible = false; Cassius.UseCollision = false; }
        Finish(Rites.All(r => r == "saved"));
    }
}
