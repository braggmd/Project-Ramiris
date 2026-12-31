using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Shared;
using Remiris.Story;
using Remiris.World;
using SkillBook = Remiris.Skills.Skills;

namespace Remiris.Tests;

/// <summary>v9.0 M5 (OPTION): ladders, the moon's lighter gravity, the Draw and Dawnlight Trials and Awakenings, the five
/// ending places in the window room, and the New Game+ rebirth. Tag: levels.</summary>
public partial class CoreLoopTest
{
    async Task SidesEndingsRebirthTests(Vector3 origin)
    {
        StoryFlags.ClearPrefix("power."); StoryFlags.ClearPrefix("labyrinth."); StoryFlags.ClearPrefix("carried.");

        // ---- 14. ladders, the moon's gravity, the sides
        {
            var mp = Blockout.Build(this, "moon_prison", origin, null, spawnFoes: false);
            await Frames(3);
            var lad = mp.Ladders.First(l => l.Kind == "ladder");
            var feet = mp.ToGlobal(lad.Bottom + new Vector3(0.5f, 0, 0));
            bool idle = mp.Climb(feet, 0, Vector3.Forward, 0.1f) == null;
            var up1 = mp.Climb(feet, 1, Vector3.Forward, 1f);
            bool climbs = up1 is { } u && u.Y > feet.Y + 2f && mp.OnLadder == lad;
            bool holds = up1 is { } u2 && mp.Climb(u2, 0, Vector3.Forward, 1f) is { } h && Mathf.IsEqualApprox(h.Y, u2.Y);
            string topped = ""; mp.LadderTopped += id => topped = id;
            var at = up1 ?? feet;
            for (int i = 0; i < 10 && topped == ""; i++) at = mp.Climb(at, 1, Vector3.Forward, 1f) ?? at;
            bool top = topped == lad.Id && at.Y >= mp.ToGlobal(lad.Top).Y && mp.OnLadder == null;
            bool rungsSoft = mp.Markers.TryGetValue(lad.Id, out var n) && n.GetChildren().OfType<CsgBox3D>().All(b => !b.UseCollision);
            bool lighter = Mathf.IsEqualApprox(Ground.GravityScale, 1f / LevelTuning.MoonJump);
            mp.QueueFree(); await Frames(2);
            bool back = Ground.GravityScale == 1f;

            // Draw: the Trial with the Listener, and the Throne Well
            var dr = Blockout.Build(this, "draw", origin, null, spawnFoes: false);
            await Frames(3);
            var ds = (DrawSides)dr.Sides;
            bool shut = !ds.StartTrial();
            StoryFlags.Set("carried.draw");
            bool started = ds.StartTrial() && ds.Dark && !ds.Alone;
            var r6 = dr.Data.RoomById("draw_r6");
            ds.Feet = dr.World(r6, new Vector3(0, 0.1f, r6.L - 1f)); ds.Step(0.1f);
            bool waits = !StoryFlags.Has("labyrinth.draw.trial");
            ds.BeastDown();
            bool lantern = StoryFlags.Has("labyrinth.draw.trial") && StoryFlags.Has("campaign.grammar.6") && ds.Finish == "lantern";
            ds.EnterStep(); bool inWell = ds.Feet.Value.DistanceTo(ds.WellFloor) < 0.5f;
            var throne = ds.Pieces.First(p => p.Id == "p_throne").At;
            ds.Hit(Polarity.Gravitational, throne); for (int i = 0; i < 4; i++) ds.Step(0.25f);
            bool sat = ds.Sat == 1 && !ds.ThroneDown && ds.Feet.Value.DistanceTo(ds.WellFloor) < 0.5f;
            for (int i = 0; i < 16 && !ds.ThroneDown; i++) { ds.Hit(Polarity.Gravitational, throne); ds.Step(0.5f); }
            bool pride = ds.ThroneDown && ds.RubbleSteps >= 60 && StoryFlags.Has("labyrinth.draw.own_step");
            bool stairUp = FloorY(ds.WellFloor + Vector3.Up * 40f + dr.GlobalBasis * new Vector3(0, 0, 4.5f)) is { };
            dr.QueueFree(); await Frames(2);

            // Dawnlight: the night Trial and the Unanswered Hall
            StoryFlags.ClearPrefix("power."); StoryFlags.ClearPrefix("labyrinth."); StoryFlags.ClearPrefix("campaign.grammar");
            var dl = Blockout.Build(this, "dawnlight", origin, null, spawnFoes: false);
            await Frames(3);
            var ns = (DawnSides)dl.Sides; var waste = (DawnKit)dl.Kit;
            StoryFlags.Set("labyrinth.dawnlight.keeper");
            foreach (var (pw, _, _) in DawnSides.Sockets) StoryFlags.Set("power." + pw);
            ns.StartTrial();
            var d4 = dl.Data.RoomById("dawn_r4");
            ns.Feet = waste.Feet = dl.World(d4, new Vector3(3f, 0.1f, 3f));
            ns.Step(0.1f); waste.Step(0.1f);
            bool night = ns.Night && waste.Push == Vector3.Zero && !ns.MadeLight(ns.Feet.Value) && ns.DarkTime > 0f;
            ns.Hit(Polarity.Luminous, ns.Feet.Value); waste.Step(0.01f); bool made = ns.MadeLight(ns.Feet.Value);
            foreach (var (pw, pol, _) in DawnSides.Sockets.Where(s => s.power != "dawnlight")) ns.Hit(pol, ns.Pieces.First(p => p.Id == "socket_" + pw).At);
            var last = ns.Pieces.First(p => p.Id == "socket_dawnlight").At;
            for (int i = 0; i < 8; i++) { ns.Hit(Polarity.Luminous, last); ns.Step(0.5f); }
            bool seven = ns.Lit.Count == 7 && !StoryFlags.Has("labyrinth.dawnlight.trial");
            ns.BeastDown();
            bool patience = StoryFlags.Has("labyrinth.dawnlight.trial") && StoryFlags.Has("campaign.grammar.5") && ns.Finish != "";
            ns.EnterStep();
            ns.Feet = ns.EchoAt + dl.GlobalBasis.X * 4f; ns.Step(2.1f); bool struck = ns.EchoStruck == 1;
            ns.StruckShadow(); bool reset = ns.Resets == 1 && !StoryFlags.Has("labyrinth.dawnlight.own_step");
            ns.Feet = (ns.EchoAt + ns.ShadowAt) * 0.5f;
            for (int i = 0; i < 61; i++) ns.Step(1f);
            bool open = ns.ShadowOpen;
            ns.StruckShadow();
            bool wrath = StoryFlags.Has("labyrinth.dawnlight.own_step");
            dl.QueueFree(); await Frames(2);
            StoryFlags.ClearPrefix("power."); StoryFlags.ClearPrefix("labyrinth."); StoryFlags.ClearPrefix("carried."); StoryFlags.ClearPrefix("campaign.grammar");

            Check(idle && climbs && holds && top && rungsSoft && lighter && back && shut && started && waits && lantern && inWell && sat && pride && stairUp
                  && night && made && seven && patience && struck && reset && open && wrath,
                "levels (ladders and sides): ladders climb up and down and hold the player, stepping off at the top; the moon's gravity is lighter (jump x1.3) and comes back after; Draw's Trial runs dark behind the Listener and passes with its beast down (lantern finish); in the Throne Well a short pull sits the player and drops them, a 6 s hold brings the throne down into a stair; Dawnlight's night Trial pushes back from the dark, pools are the only light, seven sockets and the beast pass it; in the Unanswered Hall striking first resets it, guarding a full cycle opens the Shadow",
                $"ladder={idle}/{climbs}/{holds}/{top}/{rungsSoft} gravity={lighter}/{back} draw={shut}/{started}/{waits}/{lantern} well={inWell}/{sat}/{pride}/{stairUp} dawn={night}/{made}/{seven}/{patience} hall={struck}/{reset}/{open}/{wrath}", "levels");
        }

        // ---- 15. the ending places and the rebirth
        {
            StoryFlags.Clear();
            var mp = Blockout.Build(this, "moon_prison", origin, null, spawnFoes: false);
            await Frames(3);
            var e = ((MoonKit)mp.Kit).Endings;
            bool five = e != null && e.Spots.Count == 5 && e.Sockets.Count == 7;
            var fgWas = Remiris.Systems.Virtues.GrammarPct;
            Remiris.Systems.Virtues.GrammarPct = () => 70;   // design audit 12/16: a good run reaches Field Grammar 60 (the one ending rule)
            // a good run: the stair refuses (not ready), the seal stone answers
            e.Hit(Polarity.Thermal, e.Sockets[0]);
            bool stairDark = e.RefusalShown == "stair_of_seven" && e.SocketsLit == 0;
            var seal = e.Spots["seal_stone"].At;
            e.Feet = seal + mp.GlobalBasis.Z * -1.2f;
            e.Step(4f, true); e.Step(0.1f, false);
            bool stays = e.SealHeld > 0f; e.Step(LevelTuning.LetGoGrace, false);   // a moment off it is a parry, longer is letting go
            bool letGo = stays && e.SealHeld == 0f && e.Committed == "";
            for (int i = 0; i < 13 && e.Committed == ""; i++) e.Step(1f, true);
            bool sealed_ = e.Committed == "seal_stone" && StoryFlags.Has("ending.chosen") && EndingPlaces.Chosen != "";
            Remiris.Systems.Virtues.GrammarPct = fgWas;
            mp.QueueFree(); await Frames(2);

            // a dark run: the seal refuses, the seam pushes the armed out, the third step commits
            StoryFlags.Clear(); EndingPlaces.Reset();
            StoryFlags.Set("heart.evil_run");
            var mp2 = Blockout.Build(this, "moon_prison", origin, null, spawnFoes: false);
            await Frames(3);
            var e2 = ((MoonKit)mp2.Kit).Endings;
            e2.Feet = e2.Spots["seal_stone"].At + mp2.GlobalBasis.Z * -1.2f; e2.Step(1f, true);
            bool sealRefused = e2.RefusalShown == "seal_stone" && e2.SealHeld == 0f;
            bool armed = true; e2.Armed = () => armed;
            var sm = e2.Spots["black_seam"];
            e2.Feet = sm.At.Lerp(sm.To, 0.3f); e2.Step(0.1f);
            bool pushed = e2.PushedOut == 1 && e2.SeamSteps == 0;
            armed = false;
            foreach (var t in new[] { 0.1f, 0.3f, 0.55f, 0.8f }) { e2.Feet = sm.At.Lerp(sm.To, t); e2.Step(0.1f); }
            bool seam = e2.Committed == "black_seam" && EndingPlaces.Chosen != "";
            mp2.QueueFree(); await Frames(2);

            // the rebirth: gather the soul at an ending, write it, start the next life
            StoryFlags.Clear();
            SkillBook.Attrs.Reset();
            Remiris.Skills.SoulProgress.Reset(); Remiris.Skills.SoulProgress.NoteUse(250f);
            var skill = SkillBook.Defs[0].Id;
            if (!SkillBook.State.TryGetValue(skill, out var st)) SkillBook.State[skill] = st = new Remiris.Skills.SkillState();
            st.Xp = 123f; st.Learned = true;
            SkillBook.Attrs.Base[Remiris.Skills.Attr.Physical] += 7;
            StoryFlags.Set("labyrinth.pyre.trial"); StoryFlags.Set("power.volt");
            WorldState.Set("heart.major.01", "lift"); WorldState.Set(Remiris.Systems.Purse.MoneyKey, 4000);
            var carry = Rebirth.Gather("the_watch");
            bool gathered = carry.Run == 1 && carry.Powers.SequenceEqual(new[] { "volt" }) && carry.Seen.Contains("the_watch") && carry.Memory["01"] == "lift" && carry.Marks == 1000;
            string path = "user://test_soul_carry.json";
            bool wrote = Rebirth.Write(carry, path);
            var read = Rebirth.Read(path);
            DirAccess.RemoveAbsolute(ProjectSettings.GlobalizePath(path));
            StoryFlags.Clear(); Remiris.Skills.SoulProgress.Reset(); SkillBook.Attrs.Reset(); SkillBook.State.Remove(skill);
            var screen = new RebirthScreen { Carry = read };
            AddChild(screen);
            await Frames(1);
            screen.Cycle("Height", 1); screen.Cycle("Build", -1);
            var picked = screen.Pick.Copy();
            screen.Confirm(true);
            await Frames(1);
            bool soul = Mathf.IsEqualApprox(Remiris.Skills.SoulProgress.Xp, 250f) && SkillBook.State.TryGetValue(skill, out var st2) && Mathf.IsEqualApprox(st2.Xp, 123f) && st2.Learned
                        && SkillBook.Attrs.Base[Remiris.Skills.Attr.Physical] == Constants.AttributeStart + 7;
            bool carries = StoryFlags.Has("carried.volt") && StoryFlags.Has("power.volt") && StoryFlags.Has("ngplus.seen.the_watch") && WorldState.Get("ngplus.memory.01") == "lift"
                           && WorldState.GetInt("ngplus.run") == 1 && WorldState.GetInt(Remiris.Systems.Purse.MoneyKey) == 1000;
            bool resets = !StoryFlags.Has("labyrinth.pyre.trial") && WorldState.Get("heart.major.01") == "";
            bool body = screen.Reborn && Rebirth.CurrentBody().ToString() == picked.ToString() && picked.ToString() != new Rebirth.Body().ToString();
            StoryFlags.Clear(); Remiris.Skills.SoulProgress.Reset(); SkillBook.Attrs.Reset(); SkillBook.State.Remove(skill); EndingPlaces.Reset();
            Check(five && stairDark && letGo && sealed_ && sealRefused && pushed && seam && gathered && wrote && read != null && soul && carries && resets && body,
                "levels (endings and rebirth): the window room's five places are playable: the stair refuses a run that isn't ready, the seal stone takes 12 s of held hands (a hand off for a moment keeps it, letting go gives the powers back) and commits; on a dark run the seal refuses, the seam pushes the armed out and the third step commits. The rebirth gathers the soul at an ending (skills, attributes, Soul XP, the ending's power, what was seen, major choices, marks capped at 1000), writes and reads it, and the rebirth screen applies it with a new body while the rest resets",
                $"places={five} stair={stairDark} seal={letGo}/{sealed_} dark={sealRefused}/{pushed}/{seam} rebirth={gathered}/{wrote}/{read != null}/{soul}/{carries}/{resets}/{body}", "levels");
        }
    }
}
