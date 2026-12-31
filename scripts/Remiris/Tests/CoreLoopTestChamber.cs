using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Tests;

/// <summary>12/30, the Preview Chamber as a room (Levels/CrucibleChamber.cs, Story/CampaignChamber.cs). Tag: chamber.</summary>
public partial class CoreLoopTest
{
    async Task ChamberTests()
    {
        ReleaseAll();
        var kept = StoryFlags.All.ToList();
        var told = new List<string>(); float off = 0f; string prompt = "";
        async Task<CrucibleChamber> Up(bool still = true)
        {
            told.Clear(); off += 300f;
            var r = CrucibleChamber.Raise(_main, new Vector3(-7000f - off, 300f, 9000f), P);
            r.Still = still; r.Tell = told.Add; r.Prompt = x => prompt = x;
            await Frames(6);
            P.ClearCrouch(); P.TeleportTo(r.W(CrucibleChamber.StartAt + Vector3.Up * 0.06f), 0f); P.Health.Heal(999f); await Frames(4);
            r.Begin();
            return r;
        }
        async Task Gone(CrucibleChamber r)
        {
            foreach (var e in r.Hunters.Append(r.Warden)) if (e != null && IsInstanceValid(e)) e.QueueFree();
            r.QueueFree(); await Frames(3);
        }
        async Task Stand(CrucibleChamber r, Vector3 at, int frames) { P.TeleportTo(r.W(at.LimitLength(CrucibleChamber.Radius - 1.6f) + Vector3.Up * 0.06f), 0f); await Frames(frames); }
        async Task Use(CrucibleChamber r) { r.DebugUse = true; await Frames(2); }

        // ---- the plates load the hands; the same sign shuts a vent, its opposite bursts it, any other does nothing
        {
            var r = await Up();
            var warm = r.Vents.First(v => v.Holds == CrucibleChamber.Sign.Warm);
            await Stand(r, r.Plates.First(p => p.Gives == CrucibleChamber.Sign.Warm).At, 60);
            bool loads = r.Carry == CrucibleChamber.Sign.Warm && r.CarryLeft > 10f && prompt.Contains("warm");
            float left = r.CarryLeft; P.TakeHit(5f, Vector3.Zero, r); await Frames(3); bool knocked = r.CarryLeft < left - Constants.ChamberHitLoses + 0.1f;
            await Stand(r, warm.At, 2); await Use(r);
            bool shut = warm.Shut && r.Carry == null && r.Shut == 1;
            var push = r.Vents.First(v => v.Holds == CrucibleChamber.Sign.Push); var foe = Remiris.AI.EnemyAI.Spawn(_main, "thrall_pack", r.W(push.In + Vector3.Up * 0.05f), 0f); foe.Freeze_(true); r.Hunters.Add(foe); await Frames(3);
            float hp = foe.Health.Current; await Stand(r, Vector3.Zero, 2);
            r.Give(push, CrucibleChamber.Sign.Cold); bool nothing = !push.Shut && r.Bursts == 0 && foe.Health.Current == hp;
            float mine = P.Health.Current; r.Give(push, CrucibleChamber.Sign.Pull); bool burst = !push.Shut && r.Bursts == 1 && foe.Health.Current < hp && P.Health.Current >= mine;
            r.Take(CrucibleChamber.Sign.Cold); for (int i = 0; i < 60 * 13 && r.Carry != null; i++) await Frames(1); bool fades = r.Carry == null && told.Contains(StoryDraft.ChamberFaded);
            Check(loads && knocked && shut && nothing && burst && fades, "chamber rule: a plate loads its sign, a blow knocks some of it out; the same sign shuts a vent, the opposite bursts it over whoever stands there, another pair does nothing", $"loads={loads} knocked={knocked} shut={shut} nothing={nothing} burst={burst} fades={fades}", "chamber");
            await Gone(r);
        }
        // ---- the water rises under open vents, slows a walker, and holds the door; shut the vents and it drops
        {
            var r = await Up();
            await Stand(r, new Vector3(0f, 0f, 9f), 60 * 30);
            bool deep = r.Water > 0.9f && P.HoldSpeedMult < 1f && told.Contains(StoryDraft.ChamberFlood);
            await Stand(r, Vector3.Up * Constants.ChamberIsleHigh, 5); bool dry = P.HoldSpeedMult == 1f && Remiris.World.ElementWorld.CellAt(r.W(new Vector3(0f, 0.05f, 9f)))?.Now == Remiris.World.Surface.Water && Remiris.World.ElementWorld.CellAt(r.W(new Vector3(0f, 0.05f, 0f)))?.Now != Remiris.World.Surface.Water;
            r.Give(r.Posts[0], CrucibleChamber.Sign.Warm); r.Give(r.Posts[1], CrucibleChamber.Sign.Cold); await Frames(5); bool held = !r.DoorOpen && told.Contains(StoryDraft.ChamberDeep);
            r.Give(r.Posts[0], CrucibleChamber.Sign.Cold); bool same = r.Posts.All(p => p.Holds == null);
            foreach (var v in r.Vents.Take(3)) r.Give(v, v.Holds); bool heard = r.WardenIn > 0f;
            for (int i = 0; i < 60 * 20 && r.Water > Constants.ChamberDoorWater; i++) await Frames(1);
            r.Give(r.Posts[0], CrucibleChamber.Sign.Push); r.Give(r.Posts[1], CrucibleChamber.Sign.Pull); await Frames(5); bool open = r.DoorOpen;
            await Frames(60); P.TeleportTo(r.W(CrucibleChamber.DoorAt + new Vector3(0f, 0.06f, 1.5f)), 0f); await Frames(4);
            for (int i = 0; i < 180 && !r.Gone; i++) { Input.ActionPress(InputActions.MoveForward); await Frames(1); }
            Input.ActionRelease(InputActions.MoveForward);
            bool through = r.Gone && P.HoldSpeedMult == 1f; string how = Campaign.ChamberSettled(r);
            Check(deep && dry && held && same && heard && open && through && how == "out", "chamber water: it rises while vents are open, slows a walker but not on the island, and leans on the door; with three vents shut it drops and a pair of opposites opens the way out", $"deep={deep} ({r.Water:0.00}) dry={dry} (x{P.HoldSpeedMult} {Remiris.World.ElementWorld.CellAt(r.W(new Vector3(0f, 0.05f, 9f)))?.Now} {Remiris.World.ElementWorld.CellAt(r.W(new Vector3(0f, 0.05f, 0f)))?.Now}) held={held} same={same} heard={heard} open={open} through={through} how={how} at={r.ToLocal(P.GlobalPosition).Snapped(0.1f)}", "chamber");
            await Gone(r);
        }
        // ---- the clever ways: out before the water is up; casts count as signs; the last vent shut in the Warden's face
        {
            var r = await Up();
            r.Cast(Polarity.Thermal, r.W(r.Posts[0].At + Vector3.Up)); r.Cast(Polarity.Kinetic, r.W(r.Posts[1].At + Vector3.Up)); await Frames(4);
            bool quick = r.DoorOpen && r.Quick && r.CastSigns == 2 && Campaign.ChamberSettled(r) == "quick" && StoryFlags.Has("preview.quick"); await Gone(r);
            r = await Up(false);
            foreach (var v in r.Vents.Take(3)) r.Give(v, v.Holds);
            await Frames(60); r.Give(r.Vents[3], r.Vents[3].Holds); await Frames(60 * 11);
            bool never = r.Warden == null && r.Shut == 4 && Campaign.ChamberSettled(r) == "sealed" && !StoryFlags.Has("preview.quick"); await Gone(r);
            r = await Up(false);
            for (int i = 0; i < 60 * (int)(Constants.ChamberHunterEvery * 4f) && r.Hunters.Count < 3; i++) { P.Health.Heal(999f); await Frames(1); }
            bool hunters = r.Hunters.Count == 3; foreach (var v in r.Vents.Take(3)) r.Give(v, v.Holds);
            for (int i = 0; i < 60 * 12 && r.Warden == null; i++) { P.Health.Heal(999f); await Frames(1); }
            bool comes = r.Warden != null && r.ToLocal(r.Warden.GlobalPosition).DistanceTo(r.Vents[3].At) < 4f; r.Warden?.Health.Damage(1e6f); await Frames(3);
            bool down = r.WardenDown && Campaign.ChamberSettled(r) == "warden"; await Gone(r);
            Check(quick && never && hunters && comes && down, "chamber clever: two casts on the posts open the door before the water is up; the last vent shut in time keeps the Warden out; left open, he walks in through it", $"quick={quick} never={never} hunters={hunters} comes={comes} down={down}", "chamber");
        }
        // ---- the story round it
        {
            var errs = new List<string>(); bool talks = new[] { "quick", "sealed", "warden", "out" }.All(x => Dialogue.Load("mb_preview_" + x, errs) != null);
            Check(talks && errs.Count == 0 && Campaign.HasSetPiece(Campaign.ChamberTalk) && QuestData.Load("q_main_sc_2_12", errs)?.Where == "civic_heart", "chamber story: the scholar's talk opens the room and has a word for each way out of it", string.Join(";", errs), "chamber");
        }
        StoryFlags.Clear(); foreach (var f in kept) StoryFlags.Set(f);
        ReleaseAll(); P.TeleportTo(new Vector3(0f, 0.2f, 0f), 0f); P.Health.Heal(999f); await Frames(4);
    }
}
