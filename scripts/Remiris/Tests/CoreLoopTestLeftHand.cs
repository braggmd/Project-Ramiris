using Remiris.Shared;
using Remiris.Core;
using Remiris.Items;
using Remiris.AI;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Combat;

namespace Remiris.Tests;

/// <summary>combat 12/04: a left-hand twin for every player move. Tag: lefthand.</summary>
public partial class CoreLoopTest
{
    async Task LeftHandTests()
    {
        var model = CombatAnim.LoadModel("player_anims.glb");
        if (model == null) { Check(false, "lefthand the player animation set loads", "no model", "lefthand"); return; }
        AddChild(model);
        await Frames(2);
        var ap = CombatAnim.FindPlayer(model);
        Skeleton3D skel = null;
        void Find(Node n) { if (n is Skeleton3D s) skel ??= s; foreach (var c in n.GetChildren()) Find(c); }
        Find(model);
        CombatAnim.Load();
        var right = ap.GetAnimationList().Select(s => s.ToString()).Where(s => s.StartsWith("PL_") && !s.EndsWith("_L")).ToList();
        var handMade = right.Where(c => ap.HasAnimation(c + "_L")).ToList();
        int added = ClipMirror.CoverLeft(ap, skel);
        var rig = ClipMirror.RigFor(ap, skel, ap.GetAnimation(right[0]));
        bool all = right.All(c => ap.HasAnimation(c + "_L") && CombatAnim.Handed(c, true) == c + "_L" && CombatAnim.Handed(c, false) == c);
        Check(right.Count >= 20 && handMade.Count + added == right.Count && all, "lefthand Every player weapon move (strings, dodge, parry, block, finisher, ready) has a left-hand twin that a left-hand swing plays; a hand-made one always wins over a mirror",
            $"moves={right.Count} handMade={handMade.Count} mirrored={added} all={all}", "lefthand");

        // art 12/04: the hand-made set keeps each move's timing: same length, same hit, same windows
        var timing = new List<string>();
        foreach (var c in right)
        {
            var r = CombatAnim.Get(c); var l = CombatAnim.Get(c + "_L");
            var a = ap.GetAnimation(c); var b = ap.GetAnimation(c + "_L");
            if (Mathf.Abs(a.Length - b.Length) > 0.02f || (r != null && (l == null || !Mathf.IsEqualApprox(r.Hit, l.Hit)))) timing.Add(c);
        }
        Check(timing.Count == 0, "lefthand Each left-hand clip has its move's length, hit time and windows, so parry and dodge timing are the same in either hand",
            timing.Count == 0 ? $"{right.Count} pairs" : string.Join(",", timing), "lefthand");

        // the mirror maths, for any move without a hand-made twin: the left hand goes where the right hand went
        float worst = 0f; string bad = "";
        foreach (var c in right.Take(6))
        {
            var a = ap.GetAnimation(c); var l = ClipMirror.Mirror(a, rig);
            var hit = CombatAnim.Get(c)?.Hit is float h && h > 0f ? h : a.Length * 0.5f;
            foreach (var t in new[] { 0.0, hit, a.Length * 0.9 })
            {
                var r = ClipMirror.BoneAt(a, rig, "RightHand", t);
                var lm = ClipMirror.BoneAt(l, rig, "LeftHand", t);
                float err = new Vector3(-r.X, r.Y, r.Z).DistanceTo(lm);
                if (err > worst) { worst = err; bad = $"{c}@{t:0.00}"; }
            }
        }
        Check(worst < 0.03f, "lefthand A mirrored twin moves the left hand as the mirror of the right (within 3 cm)",
            $"worst={worst:0.000} m at {bad}", "lefthand");

        // hand-made twins: at the hit the weapon hand is where the mirror puts it (the same reach and side), and the blade
        // is the mirror image of the right-hand one: its length and its edge point where the mirrored right-hand blade points.
        // The PL_ clips are authored with the weapon straight on the grip socket (blade along +Y, the cleaver's deep side on +X,
        // ProxyFoe's mount); EquipmentVisuals.ClipMount hangs the player's weapon that way while a PL_ clip plays. A plain rig
        // mirror turns the edge to the back; the hand-made set flips only the blade's thickness.
        float reachErr = 0f; string reachBad = ""; var edgeBad = new List<string>(); int mirrorFlipped = 0;
        foreach (var c in handMade)
        {
            var a = ap.GetAnimation(c); var b = ap.GetAnimation(c + "_L"); var m = ClipMirror.Mirror(a, rig);
            float hit = CombatAnim.Get(c)?.Hit is float hh && hh > 0f ? hh : (float)a.Length * 0.5f;
            var r = ClipMirror.BoneAt(a, rig, "RightHand", hit); var lh = ClipMirror.BoneAt(b, rig, "LeftHand", hit);
            float e = new Vector3(-r.X, r.Y, r.Z).DistanceTo(lh);
            if (e > reachErr) { reachErr = e; reachBad = c; }
            var br = ClipMirror.BoneXf(a, rig, "RightHand", hit).Basis; var bl = ClipMirror.BoneXf(b, rig, "LeftHand", hit).Basis;
            var bm = ClipMirror.BoneXf(m, rig, "LeftHand", hit).Basis;
            Vector3 Mir(Vector3 v) => new(-v.X, v.Y, v.Z);
            float edge = (bl * Vector3.Right).Normalized().Dot(Mir(br * Vector3.Right).Normalized());
            float blade = (bl * Vector3.Up).Normalized().Dot(Mir(br * Vector3.Up).Normalized());
            if ((bm * Vector3.Right).Normalized().Dot(Mir(br * Vector3.Right).Normalized()) < 0f) mirrorFlipped++;
            if (edge < 0.7f || blade < 0.7f) edgeBad.Add($"{c}(edge {edge:0.00}, blade {blade:0.00})");
        }
        // the player's weapon mount under a PL_ clip: GameGrip's half turn, the clip mount, then the pivot's Rx(-90) = the bare socket
        var mount = new Basis(Vector3.Up, Mathf.Pi) * Remiris.Player.EquipmentVisuals.ClipMount.Basis * new Basis(Vector3.Right, -Mathf.Pi / 2f);
        bool socketed = (mount * Vector3.Up).IsEqualApprox(Vector3.Up) && (mount * Vector3.Right).IsEqualApprox(Vector3.Right);
        Check(reachErr < 0.15f && edgeBad.Count == 0 && socketed, "lefthand Hand-made twins strike where the right-hand move strikes, mirrored (within 15 cm), with the blade and its edge mirrored, on the mount the clips were drawn for",
            $"reach worst={reachErr:0.000} m at {reachBad}; off=[{string.Join(", ", edgeBad)}]; a plain mirror would turn the edge back on {mirrorFlipped}/{handMade.Count}; mount={socketed}", "lefthand");
        // a second model shares the library: nothing is built twice, and a real _L clip is never replaced
        int again = ClipMirror.CoverLeft(ap, skel);
        Check(again == 0, "lefthand A model whose left-hand set is already there gets nothing built over it", $"again={again}", "lefthand");
        model.QueueFree();
        await Frames(2);
        await LeftHandPlayTests();
    }
}

public partial class CoreLoopTest
{
    void EquipHand(string id, bool left)
    {
        var inv = P.Inventory;
        if (inv.TwoHandedEquipped) inv.TwoHand(inv.TwoHandFrom.Value);
        var w = inv.Items.FirstOrDefault(i => i.Item.Def.Id == id)?.Item;
        if (w == null) { inv.TryAdd(Remiris.Items.ItemDatabase.Create(id)); w = inv.Items.FirstOrDefault(i => i.Item.Def.Id == id)?.Item; }
        inv.Unequip(Remiris.Inventory.EquipSlot.LeftHand); inv.Unequip(Remiris.Inventory.EquipSlot.RightHand);
        if (w != null) inv.EquipTo(w, left ? Remiris.Inventory.EquipSlot.LeftHand : Remiris.Inventory.EquipSlot.RightHand);
        P.Combat.ApplyWeapon(w?.Def);
    }

    /// <summary>combat 12/04: left-handed play in the game. The same foes are hit from either hand (the reach is the
    /// body's, not the hand's), the left swing plays the hand-made clip, and a guard raised on the same beat parries
    /// either way.</summary>
    async Task LeftHandPlayTests()
    {
        const string tag = "lefthand";
        ReleaseAll();
        var at = new Vector3(30f, 0.05f, -55f);
        await Place(at, 0f, 6);
        var fwd = (-P.GlobalBasis.Z with { Y = 0f }).Normalized();
        var foe = EnemyAI.Spawn(_main, "cultist", at + fwd * 3f, Mathf.Pi);
        await Frames(2);
        foe.Freeze_(true); foe.Health.MaxHealth = 9000f; foe.Health.Heal(9000f);
        P.CombatOverride = () => true;
        CombatAnimDriver Driver() { CombatAnimDriver d = null; void F(Node n) { if (n is CombatAnimDriver x) d ??= x; foreach (var c in n.GetChildren()) F(c); } F(P); return d; }
        var res = new Dictionary<bool, string>(); var clips = new Dictionary<bool, string>();
        foreach (bool left in new[] { false, true })
        {
            EquipHand(ItemDatabase.StreetCleaver, left);
            var hits = new List<string>();
            foreach (float deg in new[] { -40f, 0f, 40f })
            {
                await Place(at, 0f, 4);
                var dir = fwd.Rotated(Vector3.Up, Mathf.DegToRad(deg));
                foe.GlobalTransform = new Transform3D(new Basis(Vector3.Up, Mathf.Pi), at + dir * 1.4f);
                foe.Health.Heal(9000f); await Frames(2);
                float hp0 = foe.Health.Current;
                P.Combat.TryAttack();
                string seen = "";
                for (int i = 0; i < 90 && P.Combat.Phase != CombatPhase.Idle || i < 3; i++) { await Frame(); var d = Driver(); if (d != null && d.Playing.StartsWith("PL_slash")) seen = d.Playing; }
                await Frames(20);
                if (foe.Health.Current < hp0) hits.Add($"{deg:0}");
                if (deg == 0f) clips[left] = seen;
            }
            res[left] = string.Join(",", hits);
        }
        bool driver = Driver() != null;
        bool clipOk = !driver || clips[true].EndsWith("_L") && !clips[false].EndsWith("_L");
        Check(res[true] == res[false] && res[true].Contains("0") && clipOk,
            "lefthand A left-hand swing hits the same foes as a right-hand one (the reach is the body's), and plays the hand-made left clip",
            $"right=[{res[false]}] left=[{res[true]}] clips={clips.GetValueOrDefault(false)}/{clips.GetValueOrDefault(true)} driver={driver}", tag);

        // parry: the same guard beat parries a slash with the weapon in either hand
        var parried = new Dictionary<bool, bool>();
        foreach (bool left in new[] { false, true })
        {
            EquipHand(ItemDatabase.StreetCleaver, left);
            await Place(at, 0f, 4);
            foe.GlobalTransform = new Transform3D(new Basis(Vector3.Up, Mathf.Pi), at + fwd * 1.6f);
            foe.Freeze_(false); foe.Target = P; foe.ForceMoveId = "slash"; foe.Enter(AiState.Windup);
            int p0 = P.Parries, d0 = P.Deflects;
            for (int n = 0; n < 120 && foe.State == AiState.Windup; n++)
            {
                if (foe.CurMove != null && foe.StateTime >= foe.WindupLen - 0.1f && !Input.IsActionPressed(InputActions.Stealth)) Input.ActionPress(InputActions.Stealth);
                await Frame();
            }
            await Frames(30);
            Input.ActionRelease(InputActions.Stealth);
            parried[left] = P.Parries > p0 || P.Deflects > d0;
            foe.Enter(AiState.Recover); await Frames(30); foe.Freeze_(true);
        }
        Check(parried[false] && parried[true], "lefthand A guard raised 0.1 s before the cut lands parries with the weapon in either hand",
            $"right={parried[false]} left={parried[true]}", tag);
        P.CombatOverride = null;
        P.Inventory.Unequip(Remiris.Inventory.EquipSlot.LeftHand); P.Inventory.Unequip(Remiris.Inventory.EquipSlot.RightHand);
        foe.QueueFree(); await Frames(2);
    }
}
