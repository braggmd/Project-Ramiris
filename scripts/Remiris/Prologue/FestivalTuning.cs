using System.Collections.Generic;
using Godot;

namespace Remiris.AI;

/// <summary>One crowd look from Framer's Calm Festival crowd sheet v1 (colours + silhouette on simple meshes).</summary>
public sealed record NpcLook(string Id, string Name, float Height, string Body, string Legs, string Accent, string Hat, string HatKind,
    bool Skirt = false, string Prop = "", string Skin = "#C99B78");

/// <summary>A walk-up chat stop: who, where, the fest.* flag it sets, and its lines.</summary>
public sealed record FestStop(string Id, string Name, string Look, Vector3 At, float Yaw, string Flag, string Sign, string[] Lines);

/// <summary>
/// v5.6 Calm Festival section (played before the cutscene; "peace before the storm", no task goal). All numbers, spots and
/// lines live here. Layout follows the city-centre sketch (radial centre = the Equinox dais and its 16 conduit spokes;
/// stalls and shops round it; the six exits are the main paths, three alley mouths are the side streets).
/// </summary>
public static class FestivalTuning
{
    // ---- crowd looks (Framer's crowd sheet: 1 stallholder, 2 sweets-cart vendor, 3 father + son, 4 mother, 5 girl, 6 boy,
    // 7 house clerk, 8 Dustveil runner, 9 chime-seller, 10 Watch-Sergeant Brin Calder, 11 festival lamplighter)
    public static readonly Dictionary<string, NpcLook> Looks = new()
    {
        ["stallholder"] = new("stallholder", "Lumen Ring stallholder", 1.62f, "#D9C9A8", "#6B4A33", "#B23A2E", "#C9A27A", "scarf", Skirt: true, Prop: "basket"),
        ["sweets"]      = new("sweets", "Sweets-cart vendor", 1.72f, "#5A3B2A", "#8E2E2A", "#E6D7BC", "#4A3A2C", "flatcap"),
        ["father"]      = new("father", "Festival-goer (father)", 1.78f, "#5E4632", "#4E3B2C", "#A8303A", "#2E2620", "bowler"),
        ["son"]         = new("son", "Festival-goer (son)", 1.05f, "#4E5A6A", "#3F3328", "#D9CFBF", "", "none"),
        ["mother"]      = new("mother", "Festival-goer (mother)", 1.66f, "#2C3550", "#2C3550", "#F2C26B", "#3A3F5A", "bonnet", Skirt: true, Prop: "lantern"),
        ["girl"]        = new("girl", "Child (girl)", 1.12f, "#D8CDB8", "#7A4F3A", "#B98A5A", "", "none", Skirt: true),
        ["boy"]         = new("boy", "Child (boy)", 1.14f, "#D9CFBF", "#4E3D2E", "#E0C070", "#5C4A3A", "flatcap", Prop: "pinwheel"),
        ["clerk"]       = new("clerk", "House clerk", 1.76f, "#2E2E33", "#4A4A55", "#C9A44A", "", "none", Prop: "ledger"),
        ["runner"]      = new("runner", "Dustveil runner", 1.6f, "#6B5640", "#4A3E34", "#3C3A36", "#4D4236", "flatcap", Prop: "satchel"),
        ["chimes"]      = new("chimes", "Chime-seller", 1.74f, "#4F5A4E", "#4A4038", "#B8A36A", "#6A6052", "knit", Prop: "chimes"),
        ["brin"]        = new("brin", "Watch-Sergeant Brin Calder", 1.82f, "#1F2B4A", "#1F2B4A", "#C9A44A", "#1A2236", "peaked", Prop: "baton"),
        ["lamplighter"] = new("lamplighter", "Festival lamplighter", 1.75f, "#5A4636", "#3E342A", "#E6B860", "#4A3E32", "flatcap", Prop: "pole"),
    };

    // ---- the four walk-up chats (each sets a fest.* flag). Lines are placeholder writing for the alpha.
    public static readonly FestStop[] Stops =
    {
        new("brin", "Watch-Sergeant Brin Calder", "brin", new Vector3(3f, 0f, 12.2f), Mathf.Pi * 0.95f, "fest.brin", "THE DAIS",
            new[] { "BRIN CALDER: Easy there, little one. Lost your folks in all this?",
                    "BRIN CALDER: The rite starts at the dais any moment now - best view's right up front.",
                    "BRIN CALDER: Stay where the lamps are bright and the Watch can see you. Go on." }),
        new("pell", "Pell's House clerk", "clerk", new Vector3(15.5f, 0f, 23.5f), Mathf.Pi * 0.75f, "fest.pell", "PELL'S HOUSE - FESTIVAL LEDGER",
            new[] { "PELL CLERK: Name? ...No, children don't sign the festival ledger. House rules.",
                    "PELL CLERK: Pell's House underwrites every lantern on this ring tonight. Every single one.",
                    "PELL CLERK: Run along - and mind the conduit glass. It is not for stepping on." }),
        new("rook", "Rook's runner", "runner", new Vector3(-23.5f, 0f, -6.5f), Mathf.Pi * 0.35f, "fest.rook", "",
            new[] { "ROOK RUNNER: Oi - you're not Watch, are you? Good.",
                    "ROOK RUNNER: Rook's crew runs messages up from the Dustveil tonight. Quick feet, quiet mouths.",
                    "ROOK RUNNER: If it ever goes bad up here, the low ways are faster than the stairs. Remember that." }),
        new("tovik", "Tovik's chime-seller", "chimes", new Vector3(7.5f, 0f, -16.5f), -Mathf.Pi * 0.2f, "fest.tovik", "CHIMES - TOVIK & SONS",
            new[] { "CHIME-SELLER: Listen... hear that? Equinox chimes, tuned to the Speaker's Crane.",
                    "CHIME-SELLER: Tovik sets them himself, every year, all round the ring.",
                    "CHIME-SELLER: When the rite starts they all ring at once. You'll want to be near the dais for that." }),
    };
    public const float ChatRadius = 2.4f;      // walk up within this and press E (or just stand close for 1 s)
    public const float ChatAutoStart = 1.0f;   // standing in range this long starts the chat without E
    public const float ChatLineTime = 3.6f;    // a line stays this long (E skips ahead)

    // ---- what starts the attack (GW's call; Oriid to confirm)
    /// <summary>The dais area beside Brin: stepping in starts the attack (lamps flicker, the chatter cuts, the cutscene plays).</summary>
    public static readonly Vector3 DaisTriggerCenter = new(0f, 0f, 7.4f);
    public const float DaisTriggerRadius = 2.8f;
    /// <summary>... or this long after all four stops have been visited, wherever the kid is.</summary>
    public const float SoftTimerAfterAllStops = 20f;
    public const float AttackLeadIn = 2.2f;    // lamps flicker + chatter cuts for this long, then the cutscene

    // ---- walkers on fixed loops (look, loop points x/z). They bark when the kid passes.
    public static readonly (string look, Vector2[] loop)[] Walkers =
    {
        ("father",   new Vector2[] { new(12, 14), new(22, 10), new(27, -6), new(18, -14), new(10, -12) }),
        ("son",      new Vector2[] { new(13, 15), new(23, 11), new(28, -5), new(19, -13), new(11, -11) }),
        ("mother",   new Vector2[] { new(-10, 14), new(-16, 20), new(-26, 10), new(-27, -8), new(-14, -14) }),
        ("girl",     new Vector2[] { new(-10.8f, 15), new(-16.8f, 21), new(-26.8f, 11), new(-27.8f, -7), new(-14.8f, -13) }),
        ("stallholder", new Vector2[] { new(28, 20), new(31, 8), new(30, -10), new(26, -22) }),
        ("lamplighter", new Vector2[] { new(-6, 30), new(6, 31), new(14, 28), new(-14, 27) }),
        ("boy",      new Vector2[] { new(-4, -20), new(-12, -24), new(-20, -16), new(-14, -10), new(-6, -12) }),
        ("sweets",   new Vector2[] { new(4, 24), new(-6, 22), new(-12, 16), new(-2, 18) }),
        ("clerk",    new Vector2[] { new(20, -28), new(8, -30), new(-6, -30), new(-18, -28), new(-6, -26), new(10, -26) }),
        ("runner",   new Vector2[] { new(-30, 22), new(-35, 6), new(-36, -6), new(-30, 4) }),
    };
    public const float WalkSpeed = 1.15f;
    public const float BarkRadius = 3.2f, BarkTime = 2.6f, BarkCooldown = 9f;
    public static readonly Dictionary<string, string[]> Barks = new()
    {
        ["father"] = new[] { "Stay close, lad.", "Rite's soon - shoulders up, you'll see it all." },
        ["son"] = new[] { "Can we get candied nuts?", "Look, the crane!" },
        ["mother"] = new[] { "Mind your lantern, love.", "Such a crowd this year." },
        ["girl"] = new[] { "Hello!", "Are you here on your own?" },
        ["stallholder"] = new[] { "Fresh pretzels! Warm from the boiler!", "Two for a copper, dear." },
        ["lamplighter"] = new[] { "Every lamp lit for the Equinox.", "Watch the pole, little one." },
        ["boy"] = new[] { "Race you to the fountain!", "My pinwheel's faster than yours." },
        ["sweets"] = new[] { "Sugared nuts! Sweets for the Equinox!", "A taste, for a smile?" },
        ["clerk"] = new[] { "Excuse me. Ledger business.", "Out of the way, please." },
        ["runner"] = new[] { "Coming through!", "Didn't see me. Right?" },
    };
    // ---- pairs talking to each other (look A, look B, spot x/z, facing yaw, exchange)
    public static readonly (string a, string b, Vector2 at, string[] lines)[] Pairs =
    {
        ("mother", "stallholder", new(12f, -21f), new[] { "Is it true the Crown's coming down for the rite?", "So they say. First time in eleven years.", "Then I'm keeping my lantern lit all night.", "You and every soul on the ring." }),
        ("father", "clerk", new(-8.5f, 33.5f), new[] { "Busy night for the House, eh?", "Every night is a busy night for the House.", "Fair enough. Happy Equinox, then.", "...Yes. Quite." }),
        ("runner", "lamplighter", new(26f, -4f), new[] { "You lit the far side yet?", "All but the stair lamps. They keep going out.", "Wind off the Cascade, probably.", "Probably." }),
    };
    public const float PairLineTime = 3.2f, PairHearRadius = 9f;
    public const float ChatterEvery = 1.6f;   // ambient crowd murmur (Ambience bus) while the festival is calm

    // ---- dressing (the sketch): shopfronts on the ring wall, the inner guild rooms re-signed, alley mouths = side streets
    public static readonly (string name, float deg)[] Shopfronts =
    {
        ("WEAPON SHOP", 45f), ("HOMES", -8f), ("RESTAURANT", -44f), ("CLOTHING", -66f), ("BANK", -78f), ("BARBER", -115f), ("GROCERY", -172f),
    };
    public static readonly string[] GuildRoomSigns = { "PHARMACY", "BAR & HOTEL", "WATCH HQ", "PUBLIC AFFAIRS", "RESIDENCES" };   // GuildRoom0..4 (west -> east)
    public static readonly float[] AlleyMouths = { 140f, 20f, -138f };
    public static readonly Vector2 ParkAt = new(24f, 22f);
}
