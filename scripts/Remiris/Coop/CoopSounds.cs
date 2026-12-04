using Godot;
using Remiris.Audio;

namespace Remiris.Coop;

/// <summary>
/// v9 co-op sounds (OPTION, coordinator 12/04): the Signals wheel, calls, emotes, paired emotes and trade. Each id has a
/// placeholder file in res://audio/sfx/ (Claude/scripts/coop_sounds.py, numpy synth, no samples) and a generated tone
/// registered here as the fallback, so the AudioCatalog stays the one list of ids. Replace a file one for one.
/// </summary>
public static class CoopSounds
{
    static bool _done;

    public static void Ensure()
    {
        if (_done) return;
        _done = true;
        void T(string id, ToneSpec t) => AudioCatalog.Tones.TryAdd(id, t);
        const string ui = "Interface";
        T("coop_wheel_open", new(Wave.Sine, 420, 640, 0.12f, -20f, Decay: 18f, Note: "co-op wheel opens", Bus: ui));
        T("coop_wheel_tick", new(Wave.Sine, 1500, 1500, 0.03f, -26f, Decay: 90f, NoiseMix: 0.4f, Note: "wheel pointer moves", Bus: ui));
        T("coop_wheel_page", new(Wave.Sine, 700, 940, 0.12f, -22f, Decay: 20f, Note: "wheel page swaps in", Bus: ui));
        T("coop_wheel_pick", new(Wave.Sine, 740, 1110, 0.1f, -20f, Decay: 18f, Note: "wheel pick", Bus: ui));
        T("coop_call", new(Wave.Sine, 880, 1320, 0.22f, -16f, Decay: 10f, Note: "co-op call", Bus: ui));
        T("coop_mark", new(Wave.Sine, 1760, 1760, 0.45f, -14f, Decay: 7f, Positional: true, Note: "mark ping"));
        T("coop_reply", new(Wave.Sine, 1050, 1050, 0.08f, -20f, Decay: 30f, Note: "reply", Bus: ui));
        T("coop_emote", new(Wave.Noise, 900, 900, 0.3f, -20f, Attack: 0.05f, Decay: 8f, Positional: true, Note: "emote cloth"));
        T("coop_offer", new(Wave.Sine, 520, 780, 0.22f, -18f, Attack: 0.01f, Decay: 7f, Positional: true, Note: "pair or trade asked"));
        T("coop_left_hanging", new(Wave.Sine, 600, 380, 0.35f, -18f, Attack: 0.01f, Decay: 5f, Positional: true, Note: "nobody joined"));
        T("coop_clap", new(Wave.Noise, 2000, 2000, 0.09f, -10f, Attack: 0.0005f, Decay: 45f, Positional: true, Note: "high five"));
        T("coop_clasp", new(Wave.Sine, 140, 70, 0.18f, -12f, Decay: 16f, NoiseMix: 0.4f, Positional: true, Note: "arm clasp"));
        T("coop_embrace", new(Wave.Noise, 600, 600, 0.5f, -20f, Attack: 0.08f, Decay: 5f, Positional: true, Note: "embrace"));
        T("coop_clink", new(Wave.Sine, 2400, 2400, 0.4f, -14f, Decay: 9f, Positional: true, Note: "toast clink"));
        T("coop_back_to_back", new(Wave.Sine, 110, 55, 0.25f, -14f, Decay: 12f, NoiseMix: 0.3f, Positional: true, Note: "back to back"));
        T("coop_trade_open", new(Wave.Sine, 500, 700, 0.12f, -20f, Decay: 18f, Note: "trade opens", Bus: ui));
        T("coop_trade_offer", new(Wave.Sine, 3600, 3600, 0.06f, -24f, Decay: 45f, NoiseMix: 0.3f, Note: "trade offer changes", Bus: ui));
        T("coop_trade_ready", new(Wave.Sine, 880, 1320, 0.12f, -18f, Decay: 18f, Note: "trade ready", Bus: ui));
        T("coop_trade_unready", new(Wave.Sine, 880, 587, 0.12f, -20f, Decay: 18f, Note: "trade ready cleared", Bus: ui));
        T("coop_trade_done", new(Wave.Sine, 784, 1175, 0.4f, -16f, Decay: 8f, NoiseMix: 0.2f, Note: "trade done", Bus: ui));
        T("coop_trade_close", new(Wave.Sine, 700, 470, 0.12f, -20f, Decay: 18f, Note: "trade called off", Bus: ui));
    }

    public static void Play(string id, Vector3? at = null) { Ensure(); AudioHooks.Play(id, at); }
}
