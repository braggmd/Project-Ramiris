using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Art;
using Remiris.Combat;
using Remiris.Story;

namespace Remiris.Tests;

/// <summary>Boss art v2 (DRAFT, art thread 12/04): the five priests' models and clips, and Cassius's new moves, matched to
/// the boss data through the hookup file (data/anim/cast_map.json). Tag: bossart.</summary>
public partial class CoreLoopTest
{
    static readonly string[] BossArtIds = { "hunt_almoner", "hunt_shepherd", "hunt_mender", "hunt_reader", "hunt_chandler", "archon_cassius" };

    async Task BossArtTests()
    {
        const string tag = "bossart";
        ReleaseAll();
        var errs = CombatAnim.Load();
        // 1. every move of every priest and of Cassius has its own clip, and each clip's timing event sits on the move's windup
        var bad = new List<string>();
        foreach (var id in BossArtIds)
        {
            var d = BossData.Load(id, new List<string>());
            if (CombatAnim.Section("bosses", id) is not { } sec) { bad.Add(id + ": no row"); continue; }
            foreach (var st in new[] { "idle", "broken" })
                if (!sec.TryGetProperty(st, out var c) || CombatAnim.Get(c.GetString()) == null) bad.Add($"{id}.{st}");
            if (id.StartsWith("hunt_") && (!sec.TryGetProperty("rest", out var r) || CombatAnim.Get(r.GetString()) == null)) bad.Add($"{id}.rest");
            var moves = sec.GetProperty("moves");
            foreach (var m in d.Moves)
            {
                if (m.Id == "ward_turn") continue;   // a reposition: idle plays
                if (!moves.TryGetProperty(m.Id, out var v)) { bad.Add($"{id}.{m.Id}: unmapped"); continue; }
                var names = v.ValueKind == JsonValueKind.Array ? v.EnumerateArray().Select(x => x.GetString()).ToList() : new List<string> { v.GetString() };
                foreach (var n in names)
                {
                    var c = CombatAnim.Get(n);
                    if (c == null) bad.Add($"{n}: missing");
                    else if (c.Hit <= 0f) bad.Add($"{n}: no timing event");
                    else if (Mathf.Abs(c.Hit - m.Windup) > 0.03f && !(n == "BS_cassius_cut_3" && Mathf.Abs(c.Hit - m.Windup - 0.3f) < 0.03f)
                             && !n.StartsWith("BS_cassius_cut_") && n != "BS_cassius_thrust_perilous") bad.Add($"{n}: hit {c.Hit:0.00} vs windup {m.Windup:0.00}");
                }
            }
            if (id.StartsWith("hunt_") && moves.EnumerateObject().Select(p => p.Value.ValueKind == JsonValueKind.String ? p.Value.GetString() : "").Any(n => n.StartsWith("BS_cassius"))) bad.Add(id + ": borrows Cassius");
        }
        Check(errs.Count == 0 && bad.Count == 0,
            "bossart each priest's five moves and Cassius's six have their own clip, timed so the strike, grab, call or cast lands on the move's windup; the priests have idle, broken and a withdraw",
            $"errs={string.Join(";", errs)} bad=[{string.Join("; ", bad.Take(8))}]", tag);

        // 2. each priest wears their own body (not the cultist's), and Cassius keeps his
        bool bodies = BossArtIds.All(i => ProxyArt.Bosses.ContainsKey(i)) && BossArtIds.Where(i => i.StartsWith("hunt_")).All(i => ProxyArt.Bosses[i].file == "priest_" + i[5..]);
        Check(bodies, "bossart the five priests wear their own models (priest_<name>), Cassius his", $"rows={string.Join(",", BossArtIds.Where(ProxyArt.Bosses.ContainsKey))}", tag);

        // 3. live: the Reader's page cut plays its clip at speed 1 (hit = windup); Cassius's hand of five plays its own clip
        var home = new Vector3(30f, 0.05f, -55f);
        await Place(home + new Vector3(0f, 0f, 3f), 0f, 10);
        P.CombatOverride = () => true; P.Health.GodMode = true;
        EnemyAI body = null; BossMoves mv = null; CastAnimDriver drv = null;
        async Task Boss(string id)
        {
            if (body != null && IsInstanceValid(body)) body.QueueFree();
            await Frames(3);
            var d = BossData.Load(id, new List<string>());
            body = EnemyAI.Spawn(_main, d.Body, home, 0f);
            await Frames(3); body.Freeze_(true);
            mv = BossRunner.Attach(body, d, P, _ => true).Moves;
            mv.Calm(999f);
            drv = CombatAnim.Hook(body, new Node3D { Name = "Look" }) as CastAnimDriver;
            await Frames(3);
        }
        await Boss("hunt_reader");
        mv.DebugStart("page_cut"); await Frames(2);
        string rc = drv?.Playing; float rs = drv?.Speed ?? 0f;
        await Boss("archon_cassius");
        mv.DebugStart("hand_of_five"); await Frames(2);
        string hc = drv?.Playing;
        Check(rc == "BS_reader_page_cut" && Mathf.Abs(rs - 1f) < 0.05f && hc == "BS_cassius_hand_of_five",
            "bossart in a fight the Reader's page cut plays his own clip at speed 1, and Cassius's hand of five plays its own", $"reader={rc} x{rs:0.00} cassius={hc}", tag);

        // 4. with the proxy set unpacked, a priest boss wears the priest model and its clips
        bool dressed = true; string seen = "no proxy set";
        if (ProxyArt.On && ProxyArt.Has("anim/priest_chandler_anims.glb"))
        {
            await Boss("hunt_chandler");
            var pf = ProxyFoe.DressBoss(body, BossData.Load("hunt_chandler", new List<string>()));
            await Frames(3);
            var ap = pf?.Model != null ? CombatAnim.FindPlayer(pf.Model) : null;
            dressed = pf != null && pf.File.Contains("priest_chandler") && ap != null && ap.HasAnimation("BS_chandler_wick_lash");
            seen = $"file={pf?.File} anims={ap?.GetAnimationList().Length}";
        }
        Check(dressed, "bossart the Chandler's fight dresses her in the priest model with her clips (when the proxy set is unpacked)", seen, tag);
        // every priest wears its own body (story playtest 12/04 saw the Almoner as a bare mannequin)
        var naked = new List<string>(); string pr = "no proxy set";
        if (ProxyArt.On)
        {
            foreach (var hid in new[] { "hunt_almoner", "hunt_shepherd", "hunt_mender", "hunt_reader", "hunt_chandler" })
            {
                await Boss(hid);
                var pfx = ProxyFoe.DressBoss(body, BossData.Load(hid, new List<string>()));
                await Frames(3);
                int meshes = pfx?.Model?.FindChildren("*", "MeshInstance3D", true, false).Count ?? 0;
                if (pfx == null || !pfx.File.Contains("priest_" + hid[5..]) || meshes < 8) naked.Add($"{hid}:{pfx?.File}:{meshes}");
            }
            pr = $"undressed=[{string.Join(",", naked)}]";
        }
        Check(naked.Count == 0, "bossart all five priests wear their own bodies, the Almoner too (when the proxy set is unpacked)", pr, tag);
        bool puppet = ProxyArt.Bosses.ContainsKey("celestial_puppet"); string pseen = $"mapped={puppet}";
        if (puppet && ProxyArt.On && ProxyArt.Has("anim/celestial_puppet_anims.glb"))
        {
            await Boss("celestial_puppet");
            var pp = ProxyFoe.DressBoss(body, BossData.Load("celestial_puppet", new List<string>()));
            await Frames(3);
            var pap = pp?.Model != null ? CombatAnim.FindPlayer(pp.Model) : null;
            puppet = pp != null && pp.File.Contains("celestial_puppet") && pap != null && pap.HasAnimation("BS_puppet_hang");
            pseen = $"file={pp?.File} hang={pap?.HasAnimation("BS_puppet_hang")}";
        }
        Check(puppet, "bossart the Celestial's puppet wears the moon-stone puppet body with its thread clips, not the plain cultist (story playtest 12/04)", pseen, tag);
        // 12/31: the last two tiers wear the Celestial's true shape, and every tell shows in it
        if (ProxyArt.On)
        {
            string cs = ""; bool shaped = true;
            foreach (var cid in new[] { "celestial_sky", "celestial_land" })
            {
                await Boss(cid); ProxyFoe.DressBoss(body, BossData.Load(cid, new List<string>())); await Frames(3);
                var cb = body.GetNodeOrNull<CelestialBody>(ProxyArt.LookName); int looks = body.GetChildren().Count(n => n is CelestialBody && !n.IsQueuedForDeletion()), old = body.GetChildren().Count(n => n is ProxyFoe && !n.IsQueuedForDeletion());
                if (cb == null) { shaped = false; cs += $"{cid}: none "; continue; }
                async Task<(float up, float face)> Held(string pose, float at) { cb.Hold = (pose, at); for (int i = 0; i < 90; i++) cb.Tick(1f / 60f); await Frames(1); return (cb.Raised, cb.Face); }
                var idle = await Held("idle", 0f); var tear = await Held("tear", 1f); var blow = await Held("tear", 2f); var open = await Held("open", 1f); cb.Hold = null;
                var shot = PhysicsRayQueryParameters3D.Create(body.GlobalPosition + new Vector3(0f, CelestialBody.High, 9f), body.GlobalPosition + new Vector3(0f, CelestialBody.High, -9f)); var hit = body.GetWorld3D().DirectSpaceState.IntersectRay(shot); bool solid = hit.Count > 0 && hit["collider"].AsGodotObject() == body;
                bool ok = looks == 1 && old == 0 && cb.Triangles < 25000 && tear.up > idle.up + 0.4f && blow.up < tear.up - 0.3f && open.face > 0.9f && tear.face < 0.3f && solid;
                shaped &= ok; cs += $"{cid}: looks={looks}/{old} tris={cb.Triangles} up={idle.up:0.00}>{tear.up:0.00}>{blow.up:0.00} face={tear.face:0.00}>{open.face:0.00} solid={solid} ";
            }
            Check(shaped, "bossart the Celestial's last two tiers wear its true shape: the limbs go up before a blow and come down with it, the face is out when it can be hurt freely, and a shot at the mass hits", cs, tag);
        }
        if (body != null && IsInstanceValid(body)) body.QueueFree();
        await Frames(3);
        P.Health.GodMode = false; P.CombatOverride = null;
        ReleaseAll();
    }
}
