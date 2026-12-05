using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Shared;

namespace Remiris.Tests;

/// <summary>combat 12/04: the enemy roster pass. Every foe body fights a player who stands still and takes everything, and
/// each hit is checked against what came before it: was there a tell, long enough to read, and is the hit fair at the
/// worst mode (Harsh, New Game+ run 5)? Tag: roster. Writes user://roster_audit.md.</summary>
public partial class CoreLoopTest
{
    public const float RosterTellMin = 0.30f, RosterPerilMin = 0.50f, RosterHitMax = 0.35f, RosterPerilHitMax = 0.45f, RosterBurstMax = 0.50f;
    public static float RosterWorstMult => 1.3f;   // Harsh damage x1.0, NG+ run 5 +30%

    async Task RosterTests()
    {
        ReleaseAll();
        var home = new Vector3(30f, 0.05f, -55f);
        await Place(home, 0f, 6);
        float maxHp = P.Health.MaxHealth;
        var fwd = (-P.GlobalBasis.Z with { Y = 0f }).Normalized();
        var ids = EnemyDefs.Table.Keys.Where(k => k != "wl_small" && k != "wl_trench_behemoth").ToList();   // the behemoth is a set piece (its own fight), as the note below says
        if (OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--only=")) is string only) ids = only[7..].Split(',').ToList();
        var md = new StringBuilder("| foe | hits | shortest tell (s) | shortest perilous (s) | untold | worst hit (share) | worst 1 s burst | flags |\n|---|---|---|---|---|---|---|---|\n");
        var outliers = new List<string>();
        foreach (var id in ids)
        {
            var e = EnemyAI.Spawn(_main, id, P.GlobalPosition + fwd * 1.8f, 0f);
            await Frames(2);
            if (!IsInstanceValid(e)) continue;
            e.Target = P; e.Sense.Awareness = 1f; e.Sense.LastKnown = P.GlobalPosition; e.Sense.HasLastKnown = true;
            if (e.Temper != WildTemper.None) e.Provoke(); else e.Enter(AiState.Chase);
            double now = 0, tellAt = -99, tellLen = 0; Peril tellPeril = Peril.None; bool inTell = false; int chains = 0;
            var hits = new List<(double t, float amt, double since, double len, Peril peril)>();
            var role = EnemyRole.Of(e);
            // a squeeze while a Binder holds the player rides the seize's tell (the hold is the told grab), so it counts as told
            void OnHit(float amt, Node src) { if (src == e && amt > 0f) hits.Add((now, amt, role?.Holding == P ? 0.0 : now - tellAt, tellLen, tellPeril)); }
            P.Health.OnDamaged += OnHit;
            for (int f = 0; f < 60 * 9 && IsInstanceValid(e) && !e.Health.IsDead; f++)
            {
                bool tellNow = e.State == AiState.Windup || e.BossTellLeft > 0f && e.BossTellTotal > 0f;
                if (tellNow && !inTell && e.ChainsStarted > chains) chains = e.ChainsStarted;   // a chained follow-up rides its first tell
                else if (tellNow && !inTell) { tellAt = now; tellLen = e.State == AiState.Windup ? e.WindupLen : e.BossTellTotal; tellPeril = e.CurrentPeril; }
                if (tellNow) tellPeril = e.CurrentPeril != Peril.None ? e.CurrentPeril : tellPeril;
                inTell = tellNow;
                await Frame();
                now += 1.0 / 60.0;
                P.Health.SetCurrent(maxHp);
                if (P.Grabbed || P.Stunned) ReleaseAll();
                if ((P.GlobalPosition - home).Length() > 6f) { P.Movement.Teleport(home, 0f); }
            }
            P.Health.OnDamaged -= OnHit;
            if (IsInstanceValid(e)) e.QueueFree();
            await Frames(2);
            P.Movement.Teleport(home, 0f);
            float worst = hits.Count == 0 ? 0f : hits.Max(h => h.amt) * RosterWorstMult / maxHp;
            float worstPlain = hits.Where(h => h.peril == Peril.None).Select(h => h.amt).DefaultIfEmpty(0f).Max() * RosterWorstMult / maxHp;
            float burst = 0f;
            foreach (var h in hits) burst = Mathf.Max(burst, hits.Where(x => x.t >= h.t && x.t < h.t + 1.0).Sum(x => x.amt) * RosterWorstMult / maxHp);
            // a hit counts as told when a tell started in the 2.5 s before it; chained follow-ups ride their first tell
            var told = hits.Where(h => h.since <= 2.5).ToList();
            int untold = hits.Count - told.Count;
            double shortTell = told.Where(h => h.peril == Peril.None).Select(h => h.len).DefaultIfEmpty(9).Min();
            double shortPeril = told.Where(h => h.peril != Peril.None).Select(h => h.len).DefaultIfEmpty(9).Min();
            var flags = new List<string>();
            if (untold > 0) flags.Add("untold hit");
            if (shortTell < RosterTellMin) flags.Add("short tell");
            if (shortPeril < RosterPerilMin) flags.Add("short perilous tell");
            if (worstPlain > RosterHitMax || worst > RosterPerilHitMax) flags.Add("heavy hit");
            if (burst > RosterBurstMax) flags.Add("burst");
            md.Append($"| {id} | {hits.Count} | {(shortTell > 8 ? "-" : shortTell.ToString("0.00"))} | {(shortPeril > 8 ? "-" : shortPeril.ToString("0.00"))} | {untold} | {worst:0.00} | {burst:0.00} | {string.Join(", ", flags)} |\n");
            if (flags.Count > 0) outliers.Add($"{id}: {string.Join(", ", flags)} (worst {worst:0.00}, burst {burst:0.00}, tell {shortTell:0.00}/{shortPeril:0.00}, untold {untold}/{hits.Count})");
        }
        // the moves a 9 s brawl may not show: every kit move and the Hulks' blows, from the numbers
        var paper = new List<string>();
        foreach (var (fam, kit) in FoeMoves.Table)
        {
            if (!EnemyDefs.Table.TryGetValue(fam, out var d)) continue;
            foreach (var m in kit)
            {
                float hit = d.AttackDamage * m.DmgMult * RosterWorstMult / maxHp;
                float wind = Mathf.Max(m.Peril != Peril.None ? Constants.FoePerilTellMin : Constants.FoeTellMin, m.Windup > 0f ? m.Windup : d.WindupTime);
                if (hit > (m.Peril == Peril.None ? RosterHitMax : RosterPerilHitMax) || hit * (m.Chain + 1) > RosterBurstMax || wind < (m.Peril == Peril.None ? RosterTellMin : RosterPerilMin))
                    paper.Add($"{fam}.{m.Id} hit={hit:0.00} x{m.Chain + 1} tell={wind:0.00}");
            }
        }
        foreach (var (name, dmg, peril) in new[] { ("hulk smash", Constants.BruteSmashDamage, false), ("hulk charge", Constants.BruteChargeDamage, true), ("hulk throw", Constants.HulkThrowDamage, true),
                     ("hulk snap", Constants.HulkSnapDamage, true), ("hulk bash", Constants.HulkBashDamage, false), ("hulk stamp", Constants.BruteStampDamage, false), ("warden rush", Constants.WardenRushDamage, true) })
            if (dmg * RosterWorstMult / maxHp > (peril ? RosterPerilHitMax : RosterHitMax)) paper.Add($"{name} hit={dmg * RosterWorstMult / maxHp:0.00}");
        md.Append("\nNot seen in the brawl (thrall: grabs, never strikes a grown player; pack hunters and the handler: no blow of their own here; the trench behemoth: a set piece). Kit and Hulk numbers checked on paper: " + (paper.Count == 0 ? "all within the caps." : string.Join("; ", paper)) + "\n");
        outliers.AddRange(paper.Select(x => "paper " + x));
        var path = ProjectSettings.GlobalizePath("user://roster_audit.md");
        System.IO.File.WriteAllText(path, md.ToString());
        GD.Print("[roster] " + path + "\n" + md);
        Check(outliers.Count == 0, "roster Every foe's hits come after a readable tell (0.30 s, perilous 0.50 s) and none takes more than 35% of health, or 50% in a second, at Harsh New Game+ 5",
            string.Join(" | ", outliers), "roster");

        // v10 fix: a pin holds the feet only. A pinned foe's swing and recovery keep their own time (a Binder holding the player
        // pinned itself and froze its own strike for seconds, so its next blow came long after its tell).
        {
            var pf = EnemyAI.Spawn(_main, "cultist", home + fwd * 6f, Mathf.Pi);
            await Frames(3);
            pf.Target = P; pf.Pin(3f); pf.Enter(AiState.Strike);
            int f = 0;
            for (; f < 120 && pf.State == AiState.Strike; f++) await Frame();
            for (; f < 240 && pf.State == AiState.Recover; f++) await Frame();
            Check(pf.PinnedT > 1f && f < 120, "roster a pinned foe's feet stay put, but its swing and recovery run at their own pace (no frozen strike)",
                $"frames to leave strike and recovery={f} pinLeft={pf.PinnedT:0.0}", "roster");
            pf.QueueFree();
            await Frames(2);
        }
        P.Health.SetCurrent(maxHp);
    }
}
