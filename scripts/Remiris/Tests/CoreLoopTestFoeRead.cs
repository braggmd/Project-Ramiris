using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Shared;

namespace Remiris.Tests;

/// <summary>12/31: can a player read every foe of Chapters 1 to 3? Each kind makes each of its moves at a player who stands
/// still, then at one who steps aside late. Prints a [foe-read] line a move. Tag: foeread.</summary>
public partial class CoreLoopTest
{
    public static readonly string[] EarlyFoes = { "raider", "cult_adept", "thrall", "thrall_pack", "thrall_warden", "herald", "paviser", "binder", "skirler", "beast_hollowhorn", "beast_brinejaw", "beast_rimeback", "beast_stiltwing", "wl_grey_wolf", "wl_bear" };

    sealed record FoeRead(string Kind, string Move, float Tell, float Fill, bool Hit, float HitAt, float Gap0, float GapHit, float Went, float Open, bool LateStepHit, float Stood = 9f, float Need = 0f);

    async Task<FoeRead> ReadMove(string kind, FoeMove m, float side)
    {
        var (def, tag) = Remiris.Story.EncounterStage.BodyFor(kind);
        if (kind.StartsWith("wl_")) tag = "";   // no temper of its own: a lone wolf would sooner run
        await Place(new Vector3(-40f, 0.05f, 40f), 0f, 4);
        P.Health.SetCurrent(P.Health.MaxHealth);
        var d = EnemyDefs.Get(def);
        float reach = d.AttackReach + (m?.ReachAdd ?? 0f) + (m?.Lunge ?? 0f) * 0.6f;
        float gap0 = Mathf.Max(d.Radius + 0.9f, reach - 0.2f);
        var foe = EnemyAI.Spawn(_main, def, P.GlobalPosition + new Vector3(0f, 0.05f, -gap0), Mathf.Pi, null, tag);
        await Frames(3);
        foe.Freeze_(true); foe.Target = P; foe.GlobalPosition = P.GlobalPosition + new Vector3(0f, 0.05f, -gap0); foe.LinearVelocity = Vector3.Zero;
        await Frames(6);
        float Gap() => (foe.GlobalPosition - P.GlobalPosition).Slide(Vector3.Up).Length();
        gap0 = Gap();
        var from = foe.GlobalPosition;
        foe.Freeze_(false); foe.ForceMoveId = m?.Id; foe.DebugForceWindup();
        float tell = foe.WindupLen, fill = 0f, t = 0f, hitAt = -1f, gapHit = -1f, open = 0f, stood = 9f, need = 0f; int hits = foe.Hits, att = foe.Attacks;
        for (int i = 0; i < 240; i++)
        {
            await Frame(); t += 1f / 60f;
            if (!IsInstanceValid(foe)) break;
            if (foe.State == AiState.Windup && foe.Attacks == att) { fill = foe.TellK; if (side > 0f && foe.WindupLeft < 0.3f) P.GlobalPosition += Vector3.Right * side / 60f; }
            else if (side > 0f && hitAt < 0f && foe.State == AiState.Strike) P.GlobalPosition += Vector3.Right * side / 60f;
            if (foe.Hits > hits && hitAt < 0f) { hitAt = t; gapHit = Gap(); }
            if (foe.State == AiState.Recover) { open += 1f / 60f; if (foe.Leapt && open > 0.3f) { stood = Mathf.Min(stood, Gap()); need = foe.NoseRoom; } }
            else if (open > 0f || foe.State is not (AiState.Windup or AiState.Strike or AiState.Recover)) break;
        }
        float went = IsInstanceValid(foe) ? (foe.GlobalPosition - from).Slide(Vector3.Up).Length() : 0f;
        if (IsInstanceValid(foe)) foe.QueueFree();
        await Frames(2);
        return new FoeRead(kind, m?.Id ?? "lunge", tell, fill, hitAt >= 0f, hitAt, gap0, gapHit, went, open, false, stood, need);
    }

    async Task FoeReadTests()
    {
        const string tag = "foeread";
        ReleaseAll();
        bool wasChild = P.ChildMode, wasGod = P.Health.GodMode;
        P.SetChildMode(false); P.Lock.Release("foeread");
        var rows = new List<FoeRead>();
        foreach (var kind in EarlyFoes)
        {
            var (def, etag) = Remiris.Story.EncounterStage.BodyFor(kind);
            var probe = EnemyAI.Spawn(_main, def, P.GlobalPosition + new Vector3(0f, 0.05f, -9f), Mathf.Pi, null, etag);
            await Frames(3); probe.Freeze_(true);
            var kit = probe.KitNow; probe.QueueFree(); await Frames(2);
            foreach (var m in kit ?? new FoeMove[] { null })
            {
                var r = await ReadMove(kind, m, 0f);
                var s = await ReadMove(kind, m, 4.5f);
                r = r with { LateStepHit = s.Hit }; rows.Add(r);
                GD.Print($"[foe-read] {r.Kind,-18} {r.Move,-12} tell {r.Tell:0.00} fill {r.Fill:0.00} {(r.Hit ? $"hit@{r.HitAt:0.00} gap {r.Gap0:0.0}->{r.GapHit:0.0}" : $"NO HIT gap {r.Gap0:0.0}")} went {r.Went:0.0} of {m?.Lunge ?? 0f:0.0} stood {r.Stood:0.0} open {r.Open:0.00} late step {(r.LateStepHit ? "still hit" : "clears")}");
            }
        }
        bool all = rows.All(r => r.Hit), full = rows.All(r => r.Fill >= 0.9f);
        var far = rows.Where(r => r.Hit && r.GapHit > 3.4f).ToList(); var lines = rows.Where(r => r.Gap0 - r.GapHit > 1.5f).ToList();
        Check(rows.Count >= 30 && all && full, "foeread every early foe's move lands on a player who stands still, when its ring is full", $"moves={rows.Count} missed={string.Join(",", rows.Where(r => !r.Hit).Select(r => r.Kind + "/" + r.Move))} early={string.Join(",", rows.Where(r => r.Fill < 0.9f).Select(r => $"{r.Kind}/{r.Move}:{r.Fill:0.00}"))}", tag);
        Check(lines.Count >= 7 && far.Count == 0, "foeread a leap or a charge brings the body to the player before it hurts (no blow lands from across the ground)", $"leaps={lines.Count} far={string.Join(",", far.Select(r => $"{r.Kind}/{r.Move}:{r.GapHit:0.0}"))}", tag);
        var stepped = rows.Where(r => r.Move is "thrust" or "drag_charge").ToList();
        Check(stepped.Count >= 2 && stepped.All(r => !r.LateStepHit), "foeread a thrust and a charge keep their line: a step to the side beats them", string.Join(" ", stepped.Select(r => $"{r.Kind}/{r.Move}:{(r.LateStepHit ? "hit" : "clear")}")), tag);

        var inside = rows.Where(r => r.Need > 0f && r.Stood < r.Need - 0.15f).ToList();
        Check(rows.Count(r => r.Need > 0f) >= 7 && inside.Count == 0, "foeread after a leap the body stands clear of the player, nose and all", $"leapt={rows.Count(r => r.Need > 0f)} inside={string.Join(",", inside.Select(r => $"{r.Kind}/{r.Move}:{r.Stood:0.00}<{r.Need:0.00}"))}", tag);

        // the model goes the way the body does: legs that run, feet that leave the ground, a flyer that comes down
        var seen = new List<string>(); bool looks = true, model = true;
        foreach (var (kind, move, want) in new[] { ("beast_hollowhorn", "drag_charge", Remiris.Art.ProxyFoe.LeapLook.Gallop), ("skirler", "dive", Remiris.Art.ProxyFoe.LeapLook.Spring), ("binder", "dive", Remiris.Art.ProxyFoe.LeapLook.Dip) })
        {
            var (def, etag) = Remiris.Story.EncounterStage.BodyFor(kind);
            await Place(new Vector3(-40f, 0.05f, 40f), 0f, 4);
            var foe = EnemyAI.Spawn(_main, def, P.GlobalPosition + new Vector3(0f, 0.05f, -5f), Mathf.Pi, null, etag);
            await Frames(4); foe.Target = P; foe.ForceMoveId = move; foe.DebugForceWindup();
            if (foe.GetNodeOrNull<Remiris.Art.ProxyFoe>(Remiris.Art.ProxyArt.LookName) is not { } pl) { model = false; foe.QueueFree(); continue; }
            string ran = "";
            for (int i = 0; i < 150 && foe.State == AiState.Windup; i++) { await Frame(); if (foe.Leapt && ran == "") ran = pl.LeapClip; }
            float peak = pl.LeapPeak; await Frames(60);
            bool down = Mathf.Abs(pl.Model.Position.Y) < 0.02f || foe.State is AiState.Windup or AiState.Strike;
            looks &= pl.Leaping == want && down && want switch { Remiris.Art.ProxyFoe.LeapLook.Gallop => ran.EndsWith("_run"), Remiris.Art.ProxyFoe.LeapLook.Spring => peak > 0.4f, _ => peak < -0.4f };
            seen.Add($"{kind}:{pl.Leaping} clip={ran} peak={peak:0.00} down={down}"); foe.QueueFree(); await Frames(2);
        }
        if (model) Check(looks, "foeread a leap shows on the model: a charge runs, a pounce leaves the ground, a dive comes down, and all stand level again", string.Join(" | ", seen), tag);
        else GD.Print("[foe-read] no models here: the look of a leap is not checked");

        // two foes at once: their blows come one after the other
        await Place(new Vector3(-40f, 0.05f, 40f), 0f, 4);
        var a = EnemyAI.Spawn(_main, "cultist", P.GlobalPosition + new Vector3(-1f, 0.05f, -1.2f), Mathf.Pi, null, "raider");
        var b = EnemyAI.Spawn(_main, "cultist", P.GlobalPosition + new Vector3(1f, 0.05f, -1.2f), Mathf.Pi, null, "raider");
        await Frames(3); a.Target = P; b.Target = P;
        a.ForceMoveId = "slash"; a.DebugForceWindup(); b.ForceMoveId = "slash"; b.DebugForceWindup();
        Check(b.LandWaits == 1 && b.WindupLen - a.WindupLen >= Constants.FoeLandGap - 0.01f, "foeread two foes who swing together land one after the other", $"first={a.WindupLen:0.00} second={b.WindupLen:0.00}", tag);
        a.QueueFree(); b.QueueFree();

        // a hit shows on the body of a foe that does not reel
        var w = EnemyAI.Spawn(_main, "thrall_warden", P.GlobalPosition + new Vector3(0f, 0.05f, -2f), Mathf.Pi);
        await Frames(5); w.Freeze_(true);
        if (w.GetNodeOrNull<Remiris.Art.ProxyFoe>(Remiris.Art.ProxyArt.LookName) is { } look)
        {
            w.Health.Damage(20f, P); float tilt = 0f;
            for (int i = 0; i < 20; i++) { await Frame(); tilt = Mathf.Max(tilt, look.Quaternion.GetAngle()); }
            Check(look.Jolts == 1 && tilt > 0.03f && look.Quaternion.GetAngle() < 0.001f, "foeread a blow rocks an elite's body for a moment, and it stands straight again", $"jolts={look.Jolts} tilt={tilt:0.000}", tag);
        }
        else GD.Print("[foe-read] no model on the Warden here: the jolt is not checked");
        w.QueueFree(); await Frames(2);
        P.Health.GodMode = wasGod; P.SetChildMode(wasChild);
    }
}
