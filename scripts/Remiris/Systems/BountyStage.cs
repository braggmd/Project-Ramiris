using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Story;

namespace Remiris.Systems;

/// <summary>[DRAFT - Claude] quests thread 12/04: the plain stage for a bounty fight, used until the combat thread wires its
/// encounter stage into <see cref="Bounties.Stage"/>. Spawns each wave of the encounter at the site with the nearest plain
/// foe def (a clawed or shielded Hulk as a Hulk, beasts and wildlife as the beast def, cult kinds as cultists), the next
/// wave when the last is down, and reports won when all are down (lost if the player falls).</summary>
public partial class BountyStage : Node
{
    public string Encounter = "";
    public Vector3 At;
    public Node3D Player;
    public readonly List<EnemyAI> Live = new();
    List<Encounters.Wave> _waves = new();
    int _wave = -1;
    public bool Ended { get; private set; }
    public static int Runs { get; private set; }

    public static string DefFor(string kind)
    {
        if (EnemyDefs.Table.ContainsKey(kind)) return kind;
        if (kind.StartsWith("thrall_hulk")) return "thrall_hulk";
        if (kind.StartsWith("beast_") || kind.StartsWith("wl_")) return "beast";
        if (kind is "raider" or "cult_adept" or "herald" or "retainer") return "cultist";
        return "thrall_pack";
    }

    public static BountyStage Run(Node root, string encounterId, Vector3 at, Node3D player)
    {
        if (root == null || Encounters.Get(encounterId) == null) return null;
        var s = new BountyStage { Name = "BountyStage_" + encounterId, Encounter = encounterId, At = at, Player = player, _waves = Encounters.Plan(encounterId) };
        root.AddChild(s);
        Runs++;
        s.Next();
        return s;
    }

    void Next()
    {
        _wave++;
        Live.Clear();
        if (_wave >= _waves.Count) { End("won"); return; }
        int i = 0;
        foreach (var f in _waves[_wave].Foes)
            for (int n = 0; n < f.Count; n++, i++)
            {
                float a = i * 2.39996f, r = 4f + 1.2f * i;   // a loose spiral round the site
                var feet = At + new Vector3(Mathf.Cos(a) * r, 0.5f, Mathf.Sin(a) * r);
                var e = EnemyAI.Spawn(GetParent(), DefFor(f.Kind), feet, a + Mathf.Pi, tag: "bounty");
                if (e == null) continue;
                if (f.Kind.StartsWith("thrall_hulk_")) e.SetMeta("hulk_hand", f.Kind["thrall_hulk_".Length..]);   // the fight record reads the left hand
                e.SetMeta("kind", f.Kind);   // 12/04 loot: a beast tribe or a cult adept keeps its own drop table
                if (f.Boss) e.SetMeta("boss", "true");
                e.TakesTurns = !e.Def.IsThrall && !f.Boss;   // v10 polish: take turns like the campaign (a boss never waits)
                if (f.WardPower.Length > 0 && Remiris.Shared.Elements.TryParse(f.WardPower, out var pol)) EnemyWard.Attach(e, pol, 2);
                Live.Add(e);
            }
    }

    void End(string outcome)
    {
        if (Ended) return;
        Ended = true;
        Encounters.Report(Encounter, outcome);
        QueueFree();
    }

    public override void _Process(double delta)
    {
        if (Ended) return;
        if (Player is Remiris.Player.PlayerController p && IsInstanceValid(p) && p.Health != null && p.Health.IsDead) { End("lost"); return; }
        if (Live.All(e => !IsInstanceValid(e) || e.Health == null || e.Health.IsDead)) Next();
    }

    /// <summary>Tests: end the stage as if every foe fell.</summary>
    public void KillAll() { foreach (var e in Live.Where(IsInstanceValid)) e.Health?.Damage(99999f); }
}
