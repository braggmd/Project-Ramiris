using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Audio;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Systems;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>Sound feel pass (12/16, Claude DRAFT): repeated sounds vary, voices are limited and never doubled, footsteps
/// land on the rig's foot plants, the buses duck on a slope (tells, talk cards) and the score dips under a stinger, the
/// pack's struck-material, reaction and shop files are hooked, the menu highlight ticks once per move, and the files
/// themselves start at once, sit on zero and stay under full scale. Tag: soundfeel.</summary>
public partial class CoreLoopTest
{
    /// <summary>Peak and loudest-50-ms level (dBFS), the silent lead (ms) and the DC offset of a source .wav (16-bit PCM;
    /// the imports are compressed, so this reads the file itself). NaN peak: not readable here.</summary>
    static (float peak, float rms, float leadMs, float dc) WavStats(string path)
    {
        if (!Godot.FileAccess.FileExists(path)) return (float.NaN, 0f, 0f, 0f);
        var b = Godot.FileAccess.GetFileAsBytes(path);
        if (b == null || b.Length < 44 || b[0] != 'R' || b[8] != 'W') return (float.NaN, 0f, 0f, 0f);
        int ch = 1, rate = 44100, bits = 16, at = 12, start = -1, len = 0;
        while (at + 8 <= b.Length)
        {
            string tag = System.Text.Encoding.ASCII.GetString(b, at, 4); int size = BitConverter.ToInt32(b, at + 4);
            if (tag == "fmt ") { ch = BitConverter.ToInt16(b, at + 10); rate = BitConverter.ToInt32(b, at + 12); bits = BitConverter.ToInt16(b, at + 22); }
            if (tag == "data") { start = at + 8; len = Math.Min(size, b.Length - start); break; }
            at += 8 + size + (size & 1);
        }
        if (start < 0 || bits != 16 || ch < 1) return (float.NaN, 0f, 0f, 0f);
        int n = len / (2 * ch), win = Math.Max(1, rate / 20), lead = -1;
        if (n == 0) return (float.NaN, 0f, 0f, 0f);
        double peak = 0, sum = 0, best = 0, acc = 0;
        var sq = new double[n];
        for (int i = 0; i < n; i++)
        {
            double v = BitConverter.ToInt16(b, start + i * 2 * ch) / 32768.0;
            if (lead < 0 && Math.Abs(v) > 0.00316) lead = i;
            peak = Math.Max(peak, Math.Abs(v)); sum += v; sq[i] = v * v;
            acc += sq[i]; if (i >= win) acc -= sq[i - win];
            if (i >= win - 1 || i == n - 1) best = Math.Max(best, acc / Math.Min(win, i + 1));
        }
        float Db(double x) => x <= 1e-7 ? -120f : (float)(20.0 * Math.Log10(x));
        return (Db(peak), Db(Math.Sqrt(best)), (lead < 0 ? n : lead) * 1000f / rate, (float)(sum / n));
    }

    async Task SoundFeelTests()
    {
        const string T = "soundfeel";
        ReleaseAll();
        SoundFeel.ResetForTests(); SoundManager.ResetForTests(); MusicRules.Load();
        ElementAudio.Register(); Remiris.Coop.CoopSounds.Ensure();
        var keepTalk = SoundFeel.TalkOpen; var keepClock = SoundFeel.Clock;
        SoundManager sm = null; Node3D ear = null; Footsteps fs = null;
        var foes = new List<EnemyAI>();
        try
        {
            // ---- variety: a string of hits is a string
            var pitches = new List<float>(); var dbs = new List<float>();
            for (int i = 0; i < 12; i++) { AudioHooks.Play("hit_slash", null); pitches.Add(AudioHooks.LastPitch); dbs.Add(SoundFeel.Vary("hit_blunt").db); }
            bool neighbours = Enumerable.Range(1, 11).All(i => Mathf.Abs(pitches[i] - pitches[i - 1]) > 0.008f);
            bool inRange = pitches.All(p => Mathf.Abs(p - 1f) <= Constants.SoundJitterPitch + 0.0001f) && dbs.All(x => x <= 0f && x >= -Constants.SoundJitterDb - 0.0001f);
            AudioHooks.Play("enemy_tell"); float tellPitch = AudioHooks.LastPitch;
            AudioHooks.Play("enemy_tell"); bool tellSame = tellPitch == 1f && AudioHooks.LastPitch == 1f;
            float uiMax = Enumerable.Range(0, 11).Max(_ => Mathf.Abs(SoundFeel.Vary("ui_move").pitch - 1f));
            Check(neighbours && inRange && pitches.Distinct().Count() >= 8 && tellSame && uiMax <= Constants.SoundJitterPitch * Constants.SoundJitterUi + 0.0001f && uiMax > 0f,
                "Sound feel: a repeated hit never sounds the same twice in a row (pitch and level walk a pattern), a warning tone always sounds the same, a menu tick barely moves",
                $"hit pitches {string.Join(" ", pitches.Take(6).Select(p => p.ToString("0.000")))} distinct {pitches.Distinct().Count()}/12 tell {tellPitch:0.00} ui spread {uiMax:0.000}", T);

            // ---- voices: the picking rule
            var pool = new SoundFeel.Voice[4];
            int first = SoundFeel.PickVoice(pool, "hit_slash", 100);
            pool[0] = new SoundFeel.Voice { Id = "hit_slash", Seq = 1, Frame = 100, Ringing = true };
            int doubled = SoundFeel.PickVoice(pool, "hit_slash", 101);
            int other = SoundFeel.PickVoice(pool, "block", 101);
            pool[1] = new SoundFeel.Voice { Id = "hit_slash", Seq = 2, Frame = 104, Ringing = true };
            pool[2] = new SoundFeel.Voice { Id = "hit_slash", Seq = 3, Frame = 108, Ringing = true };
            int capped = SoundFeel.PickVoice(pool, "hit_slash", 120);   // three ring: the fourth takes the oldest copy, not the free player
            pool[3] = new SoundFeel.Voice { Id = "block", Seq = 4, Frame = 110, Ringing = true };
            int full = SoundFeel.PickVoice(pool, "parry", 120);   // nothing free: the oldest goes
            pool[0].Ringing = false;
            int freed = SoundFeel.PickVoice(pool, "parry", 121);   // a finished player first
            int drop0 = SoundFeel.Dropped, c0 = AudioHooks.Count("hit_blunt");
            await Frames(3);
            for (int i = 0; i < 4; i++) AudioHooks.Play("hit_blunt", P.GlobalPosition + new Vector3(i, 0f, 2f));   // four foes struck on one frame
            int dropped = SoundFeel.Dropped - drop0, counted = AudioHooks.Count("hit_blunt") - c0;
            Check(first == 0 && doubled == -1 && other is >= 1 and <= 3 && capped == 0 && full == 0 && freed == 0 && dropped == 3 && counted == 4,
                "Sound feel: the same sound on the same frame is one sound (a crowd fight does not stack copies), one sound rings three times at most, a new sound takes a free player before it cuts one off; every event still counts",
                $"first {first} doubled {doubled} other {other} capped {capped} full {full} freed {freed} | 4 hits on one frame: voiced {4 - dropped} counted {counted}", T);

            // ---- foes are heard from where they stand
            AudioHooks.Play("ai_sfx_thrall_alert", P.GlobalPosition + new Vector3(0f, 0f, -12f)); bool bark3d = AudioHooks.LastWas3D;
            AudioHooks.Play("ui_confirm", P.GlobalPosition); bool uiFlat = !AudioHooks.LastWas3D;
            var players3 = GetTree().Root.GetNodeOrNull("AudioHooks")?.GetChildren().OfType<AudioStreamPlayer3D>().ToList() ?? new();
            bool falloff = players3.Count >= 8 && players3.All(a => Mathf.IsEqualApprox(a.UnitSize, Constants.SoundFoeUnit) && Mathf.IsEqualApprox(a.MaxDistance, Constants.SoundFoeMax));
            bool barksPositional = new[] { "thrall", "pack", "hulk", "warden", "guard" }.All(a => new[] { "alert", "tell", "hurt", "death" }.All(ev => AudioCatalog.Tones[$"ai_sfx_{a}_{ev}"].Positional));
            Check(bark3d && uiFlat && falloff && barksPositional,
                "Sound feel: a foe's bark plays from where the foe stands (full inside 6 m, gone past 60 m); a menu sound is never positional",
                $"bark 3D {bark3d} ui flat {uiFlat} players {players3.Count} unit {Constants.SoundFoeUnit} max {Constants.SoundFoeMax} barks positional {barksPositional}", T);

            // ---- footsteps land on the rig's foot plants
            fs = Footsteps.AttachTo(P);
            await Place(new Vector3(-40f, 0.05f, 60f), 0f, 20);
            var rig = P.Rig;
            int s0 = fs.Steps, p0 = fs.PlantSteps, seen = 0, lefts = 0, flips = 0, lastSteps = fs.Steps;
            int plantWas = rig != null ? rig.Steps : 0;
            bool? lastLeft = null; var from = P.GlobalPosition;
            float lowL = 0f, lowR = 0f; int nL = 0, nR = 0;
            Input.ActionPress(InputActions.MoveForward);
            await Frames(20);   // up to speed
            s0 = fs.Steps; p0 = fs.PlantSteps; lastSteps = fs.Steps; from = P.GlobalPosition; plantWas = rig != null ? rig.Steps : 0;
            float speedSum = 0f; int speedN = 0;
            for (int i = 0; i < 150; i++)
            {
                await Frame();
                speedSum += (P.Velocity with { Y = 0f }).Length(); speedN++;
                if (rig != null) { int pi = rig.Steps; if (pi != plantWas) { seen += pi - plantWas; plantWas = pi; } }
                if (fs.Steps != lastSteps)
                {
                    lastSteps = fs.Steps;
                    if (fs.LastLeft) { lefts++; lowL += fs.LastFootBias; nL++; } else { lowR += fs.LastFootBias; nR++; }
                    if (lastLeft.HasValue && lastLeft.Value != fs.LastLeft) flips++;
                    lastLeft = fs.LastLeft;
                }
            }
            Input.ActionRelease(InputActions.MoveForward);
            float walkedM = Flat(P.GlobalPosition - from).Length(), speed = speedSum / Math.Max(1, speedN);
            int steps = fs.Steps - s0, onPlant = fs.PlantSteps - p0;
            float perStep = steps > 0 ? walkedM / steps : 0f, rigStride = rig != null ? rig.GaitStride : fs.RigStride(speed);
            await Frames(30);
            int stillFrom = fs.Steps; await Frames(40); int still = fs.Steps - stillFrom;
            Check(rig != null && steps >= 4 && onPlant == steps && Math.Abs(steps - seen) <= 1 && flips == steps - 1 && Mathf.Abs(perStep - rigStride) < rigStride * 0.25f && still == 0
                  && nL > 0 && nR > 0 && lowL / nL < lowR / nR,
                "Sound feel: a footstep sounds when a foot plants (one per plant of the rig's legs, left and right in turn, the left a touch lower), not on a separate 1.6 m timer; standing still is silent",
                $"walked {walkedM:0.0} m at {speed:0.0} m/s: steps {steps} on plants {onPlant} rig plants {seen} L/R flips {flips} m/step {perStep:0.00} (rig stride {rigStride:0.00}, old table {Footsteps.StrideAdult:0.00}) still {still}", T);

            // ---- the buses duck on a slope
            ear = new Node3D { Name = "SoundFeelEar" }; _main.AddChild(ear);
            sm = SoundManager.Attach(_main, ear); sm.ProcessMode = Node.ProcessModeEnum.Disabled;
            SoundFeel.TalkOpen = () => false;
            for (int i = 0; i < 40; i++) sm.Step(0.1f);   // settle
            float rest = SoundManager.DuckOn("Music");
            AudioHooks.Play("enemy_tell");
            sm.Step(1f / 60f); float f1 = SoundManager.DuckOn("Music");
            sm.Step(1f / 60f); sm.Step(1f / 60f); float f3 = SoundManager.DuckOn("Music");
            float maxUp = 0f, prev = f3, backAt = -1f;
            for (int i = 0; i < 40; i++)
            {
                sm.Step(0.1f);
                float now = SoundManager.DuckOn("Music");
                maxUp = Mathf.Max(maxUp, now - prev); prev = now;
                if (backAt < 0f && now >= rest - 0.01f) backAt = (i + 1) * 0.1f;
            }
            Check(Mathf.Abs(rest) < 0.01f && f1 < -2f && f1 > -8f && f3 <= -8f && maxUp <= Constants.SoundDuckReleaseDb * 0.1f + 0.01f && backAt > SoundManager.ClassHold && backAt <= SoundManager.ClassHold + 1.2f,
                "Sound feel: a tell pulls the music down within three frames and lets it back on a slope (no step up, no pumping), home in about two seconds",
                $"rest {rest:0.0} frame1 {f1:0.0} frame3 {f3:0.0} biggest rise per 0.1 s {maxUp:0.00} dB back after {backAt:0.0} s", T);

            // ---- a talk card makes room to read; it comes back when the card closes
            bool talk = true; SoundFeel.TalkOpen = () => talk;
            for (int i = 0; i < 10; i++) sm.Step(0.1f);
            float talkM = SoundManager.DuckOn("Music"), talkA = SoundManager.DuckOn("Ambience"), talkFx = SoundManager.DuckOn("Effects");
            talk = false;
            sm.Step(0.1f); float closing = SoundManager.DuckOn("Music");
            for (int i = 0; i < 10; i++) sm.Step(0.1f);
            float closed = SoundManager.DuckOn("Music");
            Check(Mathf.IsEqualApprox(talkM, Constants.SoundTalkDuckMusicDb) && Mathf.IsEqualApprox(talkA, Constants.SoundTalkDuckAmbienceDb) && Mathf.Abs(talkFx) < 0.01f
                  && closing > talkM && closing < 0f && Mathf.Abs(closed) < 0.01f,
                "Sound feel: an open talk card (text only) sits the music and the bed down a little, leaves the effects alone, and they ease back when it closes",
                $"card up: music {talkM:0.0} ambience {talkA:0.0} effects {talkFx:0.0} | 0.1 s after {closing:0.0} | 1 s after {closed:0.0}", T);

            // ---- the score dips under a stinger
            SoundFeel.ResetForTests();
            SoundFeel.StingStarted();
            float dipT = -1f, t = 0f, minDip = 0f; bool mono = true; float last = 0f;
            for (int i = 0; i < 20; i++) { SoundFeel.Tick(1f / 60f); t += 1f / 60f; if (SoundFeel.StingDip > last + 0.0001f) mono = false; last = SoundFeel.StingDip; if (dipT < 0f && SoundFeel.StingDip <= Constants.SoundStingDipDb + 0.01f) dipT = t; }
            minDip = SoundFeel.StingDip;
            for (int i = 0; i < 300; i++) SoundFeel.Tick(1f / 60f);
            Check(dipT > 0f && dipT <= 0.25f && mono && Mathf.IsEqualApprox(minDip, Constants.SoundStingDipDb) && Mathf.Abs(SoundFeel.StingDip) < 0.01f,
                "Sound feel: a stinger is heard over the layered score (the layers dip under it within a quarter second and come back after)",
                $"dip {minDip:0.0} dB reached in {dipT:0.00} s, back to {SoundFeel.StingDip:0.0} after 5 s", T);

            // ---- the unhooked pack: struck material, reaction accents, the shop
            var here = P.GlobalPosition;
            EnemyAI Foe(string id, Vector3 off) { var e = EnemyAI.Spawn(_main, id, here + off, 0f); e.Freeze_(true); foes.Add(e); return e; }
            var warden = Foe("thrall_warden", new Vector3(14f, 0f, 0f)); var thrall = Foe("thrall", new Vector3(16f, 0f, 3f)); var hulk = Foe("thrall_hulk", new Vector3(18f, 0f, -3f));
            await Frames(3);
            string mW = SoundFeel.MaterialOf(warden), mT = SoundFeel.MaterialOf(thrall), mH = SoundFeel.MaterialOf(hulk);
            string mD = SoundFeel.MaterialOf(_main.GetNode<TrainingDummy>("Dummies/DummyB")), mP = SoundFeel.MaterialOf(P);
            thrall.Host.Set(StatusIds.Frozen, 1, 4f);
            string mIce = SoundFeel.MaterialOf(thrall);
            int mat0 = AudioHooks.Count("mat_metal");
            SoundFeel.Struck(warden, warden.GlobalPosition); SoundFeel.Struck(P, here);
            bool matFiles = SoundFeel.Materials.All(m => AudioCatalog.Tones.ContainsKey("mat_" + m) && AudioHooks.HasFile("mat_" + m));
            Check(mW == "mat_metal" && mH == "mat_metal" && mT == "mat_sludge" && mIce == "mat_ice" && mD == "mat_wood" && mP == null && AudioHooks.Count("mat_metal") == mat0 + 1 && matFiles,
                "Sound feel: a blow rings by what it struck: plate on a Warden or a Hulk, a dull slap on a thrall, a crack on a frozen body, a knock on a wooden dummy; flesh adds nothing",
                $"warden {mW} hulk {mH} thrall {mT} frozen {mIce} dummy {mD} player {mP ?? "none"} played +{AudioHooks.Count("mat_metal") - mat0} files {matFiles}", T);

            var names = Remiris.Field.PolarityCaster.CrossReactions.Values.Concat(Remiris.Field.PolarityCaster.AquaReactions.Values).Select(r => r.Name).Distinct().ToList();
            var noAccent = names.Where(n => SoundFeel.ReactionId(n) == null).ToList();
            int rx0 = AudioHooks.Count("rx_steam_veil");
            SoundFeel.Reaction("Steam Veil", here); SoundFeel.Reaction("Sync burst", here);
            bool rxFiles = SoundFeel.Reactions.All(r => AudioHooks.HasFile("rx_" + r));
            Check(names.Count >= 18 && noAccent.Count == 0 && rxFiles && AudioHooks.Count("rx_steam_veil") == rx0 + 1 && SoundFeel.ReactionId("Sync burst") == null,
                "Sound feel: every cross reaction and Aqua reaction has its own accent over the two casts (18 files that had no hook)",
                $"{names.Count} reactions, without an accent [{string.Join(",", noAccent)}] files {rxFiles} steam veil +{AudioHooks.Count("rx_steam_veil") - rx0}", T);

            int b0 = AudioHooks.Count("ui_buy"), se0 = AudioHooks.Count("ui_sell"), d0 = AudioHooks.Count("ui_denied"), h0 = AudioHooks.Count("smith_hammer");
            SoundFeel.Shop("buy", true); SoundFeel.Shop("sell", true); SoundFeel.Shop("buy", false); SoundFeel.Shop("smith", true);
            bool shopBus = AudioCatalog.Tones["ui_buy"].Bus == "Interface" && AudioCatalog.Tones["ui_sell"].Bus == "Interface";
            Check(AudioHooks.Count("ui_buy") == b0 + 1 && AudioHooks.Count("ui_sell") == se0 + 1 && AudioHooks.Count("ui_denied") == d0 + 1 && AudioHooks.Count("smith_hammer") == h0 + 1 && shopBus
                  && AudioHooks.HasFile("ui_buy") && AudioHooks.HasFile("ui_sell") && AudioHooks.HasFile("smith_hammer"),
                "Sound feel: a shop answers: coins for a buy, a softer drop for a sell, the refusal tone when it does not go through, the hammer when the smith takes the work",
                $"buy +{AudioHooks.Count("ui_buy") - b0} sell +{AudioHooks.Count("ui_sell") - se0} denied +{AudioHooks.Count("ui_denied") - d0} hammer +{AudioHooks.Count("smith_hammer") - h0}", T);

            // ---- the menu highlight ticks once per move
            double clock = 100; SoundFeel.Clock = () => clock;
            var btn = new Button { Text = "row" }; AddChild(btn);
            await Frames(2);
            int m0 = AudioHooks.Count("ui_move"), ticks0 = SoundFeel.MenuTicks;
            SoundFeel.MenuFocus(btn, true); await Frames(2);
            int afterMove = AudioHooks.Count("ui_move") - m0;
            clock += 0.01; SoundFeel.MenuFocus(btn, true); await Frames(2);   // the page focused its first row on the same press
            int afterEcho = AudioHooks.Count("ui_move") - m0;
            clock += 1; SoundFeel.MenuFocus(btn, false); await Frames(2);   // no menu up: play has no highlight
            int afterPlay = AudioHooks.Count("ui_move") - m0;
            clock += 1; SoundFeel.MenuFocus(btn, true); AudioHooks.Play("ui_move"); await Frames(2);   // a page that plays its own tick
            int afterOwn = AudioHooks.Count("ui_move") - m0;
            btn.QueueFree();
            Check(afterMove == 1 && afterEcho == 1 && afterPlay == 1 && afterOwn == 2 && SoundFeel.MenuTicks - ticks0 == 1,
                "Sound feel: moving the highlight ticks once on every menu page (the shared focus tracker), never twice for one move, and not during play",
                $"move {afterMove} +echo {afterEcho} +no menu {afterPlay} +page's own {afterOwn} ticks {SoundFeel.MenuTicks - ticks0}", T);

            // ---- recorded takes (12/31): several of each blow and step, never the same one twice running; every take prompt and short
            var many = new[] { "step_stone", "step_wood", "step_grass", "hit_slash", "hit_heavy", "block", "parry", "swing_slash", "rock_impact", "mat_metal" };
            var few = many.Where(k => AudioHooks.Takes(k).Length < 4).ToList(); int twice = 0;
            foreach (var k in many) { AudioStream had = null; for (int i = 0; i < 12; i++) { var now = AudioHooks.NextTake(k); if (now == had) twice++; had = now; } }
            var stray = DirAccess.GetFilesAt("res://audio/sfx/takes").Select(f => f.Replace(".import", "")).Where(f => f.EndsWith(".ogg")).Distinct().Where(f => { string b = f[..f.LastIndexOf('_')]; int k = int.Parse(f[(b.Length + 1)..^4]); return !AudioCatalog.Tones.ContainsKey(b) || AudioHooks.Takes(b).Length < k; }).ToList();
            Check(few.Count == 0 && twice == 0 && stray.Count == 0, "Sound feel: footsteps, blows and guards have four or more recorded takes, the same take never plays twice running, and every take file is in use",
                $"too few [{string.Join(",", few)}] twice {twice} stray [{string.Join(",", stray)}]", T);
            var tells = Remiris.AI.BeastTribe.TellSounds.Values.Concat(Remiris.AI.FaunaFight.TellSounds.Values).Where(k => !AudioCatalog.Tones.ContainsKey(k)).ToList();
            Check(tells.Count == 0, "Sound feel: every beast's warning can be heard (most had no sound)", string.Join(",", tells), T);
            string root = ProjectSettings.GlobalizePath("res://scripts/Remiris");
            if (System.IO.Directory.Exists(root))
            {
                var mute = System.IO.Directory.GetFiles(root, "*.cs", System.IO.SearchOption.AllDirectories).Where(f => !f.Contains("Tests"))
                    .SelectMany(f => System.Text.RegularExpressions.Regex.Matches(System.IO.File.ReadAllText(f), "AudioHooks\\.Play\\((?:[^\"();]*\\?[^\"();]*)?\"([a-z0-9_]+)\"").Select(m => m.Groups[1].Value)).Distinct().Where(k => !AudioCatalog.Tones.ContainsKey(k) && k != "id").ToList();
                Check(mute.Count == 0, "Sound feel: every sound the game asks for by name is in the catalog (five in the story fights were not, and stayed silent)", string.Join(",", mute), T);
            }

            // ---- the files: reachable, prompt, centred, under full scale
            var files = DirAccess.GetFilesAt("res://audio/sfx").Where(f => f.EndsWith(".wav") || f.EndsWith(".ogg") || f.EndsWith(".wav.import") || f.EndsWith(".ogg.import"))
                .Select(f => f.Replace(".import", "")).Select(f => f[..f.LastIndexOf('.')]).Distinct().ToList();
            // st_oil stays out: there is no oil in the world (Oriid 12/04)
            var dead = files.Where(f => !AudioCatalog.Tones.ContainsKey(f) && f != "st_oil").ToList();
            var late = new List<string>(); var hot = new List<string>(); var off = new List<string>();
            var level = new Dictionary<string, List<float>>();
            var mix = new Dictionary<string, float>();
            int measured = 0;
            foreach (var id in files.Where(f => AudioCatalog.Tones.ContainsKey(f)))
            {
                var (peak, rms, lead, dc) = WavStats(AudioHooks.SfxFolder + id + ".wav");
                if (float.IsNaN(peak)) continue;
                measured++;
                if (lead > 5f) late.Add($"{id} {lead:0}ms");
                if (peak > -0.9f) hot.Add($"{id} {peak:0.0}");
                if (Mathf.Abs(dc) > 0.01f) off.Add($"{id} {dc:0.000}");
                string g = id.StartsWith("hit_") ? "hits" : id.StartsWith("swing") ? "swings" : id.StartsWith("ui_") ? "ui" : id.StartsWith("mat_") ? "mat" : id.StartsWith("ai_sfx_") ? "barks" : "";
                float inMix = rms + AudioCatalog.Tones[id].VolumeDb + SoundFeel.Trim(id);
                mix[id] = inMix;
                if (g != "") { if (!level.TryGetValue(g, out var l)) level[g] = l = new(); l.Add(inMix); }
            }
            float Med(string g) { if (!level.TryGetValue(g, out var l) || l.Count == 0) return -99f; l.Sort(); return l[l.Count / 2]; }
            float M(string id) => mix.GetValueOrDefault(id, -99f);
            // the mix order the ear needs: every hit clearly over its own swing, the heavy layer under the finisher's crush,
            // the seven casts in one band
            var pairs = new[] { ("hit_slash", "swing_slash"), ("hit_pierce", "swing_pierce"), ("hit_jab", "swing_jab"), ("hit_blunt", "swing_blunt"), ("hit_unarmed", "swing") };
            float minOver = pairs.Min(p => M(p.Item1) - M(p.Item2));
            var casts = AudioCatalog.Tones.Keys.Where(k => k.StartsWith("cast_") && k != "cast_refused" && mix.ContainsKey(k)).Select(M).ToList();
            float castSpread = casts.Count > 0 ? casts.Max() - casts.Min() : 99f;
            bool order = mix.Count == 0 || minOver >= 6f && M("hit_heavy") <= M("finisher_crush") && M("hit_heavy") > M("hit_slash") && castSpread <= 5f && casts.Count >= 7;
            Check(order, "Sound feel: in the mix every hit lands at least 6 dB over its own swing (a thrust's hit sat under its swing), the heavy layer sits under the finisher's crush, and the seven casts sit inside 5 dB (Draw was 14 dB over Pyre)",
                $"hit over swing min {minOver:0.0} dB (slash {M("hit_slash") - M("swing_slash"):0.0} pierce {M("hit_pierce") - M("swing_pierce"):0.0} blunt {M("hit_blunt") - M("swing_blunt"):0.0}) heavy {M("hit_heavy"):0.0} crush {M("finisher_crush"):0.0} casts {casts.Count} spread {castSpread:0.0} dB", T);
            Check(dead.Count == 0 && (measured >= 150 || !Godot.FileAccess.FileExists("res://audio/sfx/swing.wav")) && late.Count == 0 && hot.Count == 0 && off.Count == 0 && Med("hits") > Med("swings") && Med("hits") > Med("ui") && Med("mat") < Med("hits"),
                "Sound feel: every sound file is reachable from the game, starts within 5 ms of its trigger, sits on zero and stays under full scale; in the mix a hit is over its swing, its material layer and the menu",
                $"{files.Count} files, {measured} measured, unreachable [{string.Join(",", dead)}] late [{string.Join(",", late.Take(8))}] hot [{string.Join(",", hot.Take(8))}] dc [{string.Join(",", off.Take(8))}] | level in the mix (dB): hits {Med("hits"):0.0} swings {Med("swings"):0.0} mat {Med("mat"):0.0} barks {Med("barks"):0.0} ui {Med("ui"):0.0}", T);
        }
        finally
        {
            ReleaseAll();
            SoundFeel.TalkOpen = keepTalk; SoundFeel.Clock = keepClock;
            foreach (var e in foes) if (GodotObject.IsInstanceValid(e)) e.QueueFree();
            if (sm != null && GodotObject.IsInstanceValid(sm)) sm.QueueFree();
            if (ear != null && GodotObject.IsInstanceValid(ear)) ear.QueueFree();
            SoundFeel.ResetForTests(); SoundManager.ResetForTests();
            foreach (var bus in MusicRules.BusDefault.Keys) SoundManager.SetDuck(bus, 0f);
            await Frames(3);
        }
    }
}
