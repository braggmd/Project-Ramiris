using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Story;
using Remiris.UI;

namespace Remiris.Tests;

/// <summary>Build thread 12/04: every row of options_combat.json is either on the COMBAT tab with its logic built, or
/// named as living on another tab or not built yet. The new rows: tell sounds, reduce flashes, camera follow, talk in
/// fights, and the Fights rows that follow the difficulty. Tag: cbopts.</summary>
public partial class CoreLoopTest
{
    async Task CombatOptionTests()
    {
        ReleaseAll();
        CombatAssists.ResetDefaults();
        bool flashWas = GameOptions.ReduceFlashes;
        var home = new Vector3(30f, 0.05f, -55f);
        await Place(home, 0f, 8);
        P.Health.SetCurrent(P.Health.MaxHealth);
        P.Health.GodMode = true;

        // ---- every row has a place
        var all = CombatOptionText.AllKeys();
        var loose = all.Where(k => !CombatOptionText.Shown.Contains(k) && !CombatOptionText.Elsewhere.ContainsKey(k)).ToList();
        var both = CombatOptionText.Shown.Where(CombatOptionText.Elsewhere.ContainsKey).ToList();
        var stale = CombatOptionText.Shown.Concat(CombatOptionText.Elsewhere.Keys).Where(k => !all.Contains(k)).ToList();
        Check(all.Count >= 40 && loose.Count == 0 && both.Count == 0 && stale.Count == 0,
            "cbopts Every combat option is on the COMBAT tab with its logic, or named as on another tab or not built",
            $"rows={all.Count} shown={CombatOptionText.Shown.Length} elsewhere={CombatOptionText.Elsewhere.Count} loose=[{string.Join(",", loose)}] both=[{string.Join(",", both)}] stale=[{string.Join(",", stale)}]", "cbopts");

        // ---- tell sounds: their own volume; 0 mutes them, the count still ticks (tests and captions read it)
        var spec = Remiris.Audio.AudioCatalog.Tones["enemy_tell"];
        CombatAssists.TellSounds = 0.5f;
        Remiris.Audio.AudioHooks.Play("enemy_tell", P.GlobalPosition);
        float half = Remiris.Audio.AudioHooks.LastVolumeDb;
        CombatAssists.TellSounds = 1f;
        Remiris.Audio.AudioHooks.Play("enemy_tell", P.GlobalPosition);
        float full = Remiris.Audio.AudioHooks.LastVolumeDb;
        Remiris.Audio.AudioHooks.Play("parry", P.GlobalPosition);
        float other = Remiris.Audio.AudioHooks.LastVolumeDb;
        CombatAssists.TellSounds = 0.5f;
        Remiris.Audio.AudioHooks.Play("parry", P.GlobalPosition);
        float otherHalf = Remiris.Audio.AudioHooks.LastVolumeDb;
        CombatAssists.TellSounds = 1f;
        Check(Mathf.Abs(half - (spec.VolumeDb - 6.02f)) < 0.1f && Mathf.IsEqualApprox(full, spec.VolumeDb) && Mathf.IsEqualApprox(other, otherHalf),
            "cbopts Tell sounds sets the warning tones' volume apart from the rest of the effects",
            $"half={half:0.0} full={full:0.0} spec={spec.VolumeDb:0.0} parry={other:0.0}/{otherHalf:0.0}", "cbopts");

        // ---- talk in fights: Story only stops foe barks; All lets them through
        var foe = EnemyAI.Spawn(_main, "thrall_warden", home + new Vector3(0f, 0f, -5f), Mathf.Pi);
        await Frames(3);
        foe.Freeze_(true);
        CombatBarks.ResetTimers();
        CombatAssists.FightChatter = 2;
        bool quiet = !CombatBarks.Foe(foe, "challenge");
        CombatAssists.FightChatter = 0;
        CombatBarks.ResetTimers();
        bool talks = CombatBarks.Foe(foe, "challenge");
        Check(quiet && talks, "cbopts Talk in fights: Story only silences foe barks, All lets them through",
            $"storyOnlyQuiet={quiet} allTalks={talks}", "cbopts");

        // ---- reduce flashes: the hurt flash is a softer glow
        foe.HurtFlashPeak = 0f;
        GameOptions.ReduceFlashes = false;
        foe.Health.Damage(5f, P);
        await Frames(2);
        float bright = foe.HurtFlashPeak;
        await Frames(30);
        foe.HurtFlashPeak = 0f;
        GameOptions.ReduceFlashes = true;
        foe.Health.Damage(5f, P);
        await Frames(2);
        float soft = foe.HurtFlashPeak;
        GameOptions.ReduceFlashes = flashWas;
        Check(bright > 0f && soft > 0f && soft < bright * 0.5f, "cbopts Reduce flashes softens a foe's hurt flash to a glow",
            $"normal={bright:0.00} reduced={soft:0.00}", "cbopts");

        // ---- camera follow: off by default; Strong turns the view toward a foe that is out of view
        await Place(home, 0f, 4);
        foe.GlobalPosition = home + new Vector3(6f, 0f, 0f);   // straight to the right, out of the view
        P.CombatOverride = () => true;
        P.Lock.Release("test");
        float yaw0 = P.Rotation.Y;
        await Frames(30);
        float offTurn = Mathf.Abs(Mathf.Wrap(P.Rotation.Y - yaw0, -Mathf.Pi, Mathf.Pi));
        CombatAssists.CameraFollow = 2;
        int t0 = P.CameraFollowTurns;
        await Frames(60);
        var to = foe.GlobalPosition - P.GlobalPosition; to.Y = 0f;
        float gapAfter = Mathf.Abs(Mathf.Wrap(Mathf.Atan2(-to.X, -to.Z) - P.Rotation.Y, -Mathf.Pi, Mathf.Pi));
        CombatAssists.CameraFollow = 0;
        P.CombatOverride = null;
        Check(offTurn < 0.05f && P.CameraFollowTurns > t0 && gapAfter <= Remiris.Shared.Constants.CameraFollowFreeAngle + 0.05f,
            "cbopts Camera follow is off by default; Strong turns the view to keep the foe in view",
            $"offTurn={offTurn:0.00} turns={P.CameraFollowTurns - t0} gapAfter={gapAfter:0.00}", "cbopts");

        foe.QueueFree();
        await Frames(2);
        CombatAssists.ResetDefaults();
        CombatBarks.ResetTimers();
        P.Health.GodMode = false;
    }
}
