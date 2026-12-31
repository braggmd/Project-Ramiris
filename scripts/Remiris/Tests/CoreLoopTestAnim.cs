using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Combat;
using Remiris.Core;
using Remiris.Items;
using Remiris.Shared;

namespace Remiris.Tests;

/// <summary>v9 combat round 5: the art thread's animation clips mapped onto combat timings. Tag: anim.</summary>
public partial class CoreLoopTest
{
    async Task AnimTests()
    {
        ReleaseAll();
        var errs = CombatAnim.Load();
        int foeClips = CombatAnim.Clips.Keys.Count(k => k.StartsWith("EN_")), plClips = CombatAnim.Clips.Keys.Count(k => k.StartsWith("PL_") && !k.EndsWith("_L") && !k.EndsWith("_R"));   // hand twins (_L) counted by the lefthand tag
        Check(errs.Count == 0 && foeClips >= 54 && plClips == 20 && CombatAnim.PlayerStepClip(WeaponClass.Slash, 2) == "PL_slash_3_cleave"
              && CombatAnim.PlayerStepClip(WeaponClass.Jab, 1) == "PL_jab_1_jab_x3" && CombatAnim.PlayerStepClip(WeaponClass.Jab, 3) == "PL_jab_2_gut_stab",
            "anim The clip list loads: at least six clips for each of nine foe families (art adds families), twenty for the player, mapped to the strings",
            $"errs={string.Join(";", errs)} foe={foeClips} pl={plClips}", "anim");

        var home = new Vector3(30f, 0.05f, -55f);
        await Place(home + new Vector3(0f, 0f, 2f), 0f, 10);
        P.CombatOverride = () => true;
        P.Health.GodMode = true;
        var model = CombatAnim.LoadModel(CombatAnim.FileOf("cultist"));
        var c = EnemyAI.Spawn(_main, "cultist", home + new Vector3(0f, 0.05f, 0.5f), 0f);
        c.Health.MaxHealth = 3000f; c.Health.Heal(3000f);
        await Frames(3);
        var drv = CombatAnimDriver.AttachFoe(c, model);
        await Frames(3);
        bool idle = drv?.Anim != null && drv.Playing == "EN_cultist_idle" && drv.Anim.IsPlaying();
        Check(idle, "anim A cultist model loads at runtime with its clips and idles", $"model={model != null} anim={drv?.Anim != null} playing={drv?.Playing}", "anim");
        if (drv?.Anim == null) { if (IsInstanceValid(c)) c.QueueFree(); P.Health.GodMode = false; P.CombatOverride = null; return; }

        // windup: the clip's hit lands on the frame our windup ends (any tell lead)
        async Task<(string clip, float hitAt, float ours)> Windup(string move)
        {
            c.Target = P; c.ForceMoveId = move; c.Enter(AiState.Windup);
            await Frames(2);
            var clip = CombatAnim.Get(drv.Playing);
            float at = clip == null ? -1f : (clip.Hit + Constants.FoeSwingThrough) / drv.Speed;   // 12/31: the arm is through a moment after the marked hit
            float ours = c.WindupLen;
            c.Enter(AiState.Recover); await Frames(40);
            return (drv.Playing, at, ours);
        }
        var (w1, h1, o1) = await Windup("slash");
        var (w2, h2, o2) = await Windup("thrust");
        CombatAssists.TellLead = 2;
        var (w3, h3, o3) = await Windup("slash");
        CombatAssists.TellLead = 0;
        Check(w1 == "EN_cultist_windup" && w2 == "EN_cultist_perilous" && Mathf.Abs(h1 - o1) < 0.017f && Mathf.Abs(h2 - o2) < 0.017f && Mathf.Abs(h3 - o3) < 0.017f,
            "anim A foe's windup clip (perilous for a perilous move) plays at the speed that brings its arm through on our windup end, tell lead included",
            $"{w1} {h1:0.00}/{o1:0.00}  {w2} {h2:0.00}/{o2:0.00}  lead {h3:0.00}/{o3:0.00}", "anim");

        // broken: stretched to the reel; a crushing blow plays the finisher
        c.AddPosture(c.PostureMax * 2f, P);
        await Frames(2);
        var bc = CombatAnim.Get("EN_cultist_broken");
        bool broken = drv.Playing == "EN_cultist_broken" && Mathf.Abs(bc.Seconds / drv.Speed - Constants.PostureBreakTime) < 0.1f;
        EnemyAI.BrokenDamageMult(c, true);
        await Frames(2);
        Check(broken && drv.Playing == "EN_cultist_finisher", "anim A break plays the broken clip stretched to the reel, and a crushing blow plays the finisher",
            $"broken={broken} now={drv.Playing} speed={drv.Speed:0.00}", "anim");
        c.QueueFree();

        // player: a string step's clip hits on our step's windup end
        var pm = CombatAnim.LoadModel("player_anims.glb");
        var pd = CombatAnimDriver.AttachPlayer(P, pm);
        EquipLeft(ItemDatabase.StreetCleaver);
        await Frames(4);
        P.Combat.TryAttack();
        await Frames(2);
        var sc = CombatAnim.Get(pd?.Playing);
        float ourHit = P.Combat.LastSwingDuration * StanceProfiles.WindupFraction;
        bool step = pd?.Playing == CombatAnim.Handed("PL_slash_1_rising_cut", pd.PlayerLeft) && sc != null && Mathf.Abs(sc.Hit / pd.Speed - ourHit) < 0.017f;
        for (int i = 0; i < 120 && P.Combat.Phase != CombatPhase.Idle; i++) await Frame();
        await Frames(20);
        bool ready = pd?.Playing == CombatAnim.Handed("PL_ready_slash", pd.PlayerLeft);
        Check(step && ready, "anim The player's rising cut clip hits on the step's windup end, and the ready loop returns after",
            $"clip={pd?.Playing} hit={(sc == null ? -1 : sc.Hit / pd.Speed):0.000}/{ourHit:0.000} ready={ready}", "anim");
        if (pm != null && IsInstanceValid(pm)) pm.QueueFree();
        if (pd != null && IsInstanceValid(pd)) pd.QueueFree();
        P.Health.GodMode = false;
        P.CombatOverride = null;
        await Frames(3);
    }
}
