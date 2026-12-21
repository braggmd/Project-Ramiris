# Audition sides for the 12 main speaking characters plus the Narrator (coordinator relay 23:37Z, 12/02/2026).
#   python3 audition_sides.py            writes voice/auditions/audition_sides.json, story/Audition_sides_v1_OPTION.md, and PDFs in project files
# Each side is 3 to 5 short lines. A line is either a real game line (it carries its line id, and the text is checked against voice/all_lines.csv)
# or an audition-only line written in the character's voice (source = null). Nothing here names an ending, a twist or a hidden identity:
# the spoiler list below fails the build if a side or a blurb contains one of those words. Run voice_prep.py first.
import csv, json, os, re, shutil, sys
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.dirname(HERE)
OUT = ROOT + "/voice/auditions"; MIRROR = "/mnt/project-files/v9-plan"; PDF = MIRROR + "/voice/pdf/auditions"
NO_PDF = "--no-pdf" in sys.argv
LINES = {r["line_id"]: r for r in csv.DictReader(open(ROOT + "/voice/all_lines.csv"))}
SPOILER = re.compile(r"celestial|ramiri|remiris|\blab\b|\btank|ascen|ending|nine hundred|immortal|veiled|\bwade\b|vestal|\bprison\b|cult-made|first war|hollow run|radiant", re.I)

# (name, who they are with no plot, what we are listening for, sides[(setup, text, direction, source line id or None)], range check)
CAST = [
 ("Saiya", "A wandering merchant with a pack frame and a hooded cloak. Everything on her cart is overpriced, and she will not say where she is from.",
  "Polite and guarded, strictly business. The warmth is real but kept behind the counter. We are listening for a smile you can hear and a door that stays closed.",
  [("A stranger asks what is in the crate.", "Everything's for sale. Some things cost more if you ask what they are.", "Pleasant, closed. A smile in the voice, no warmth let out.", "a1_saiya_stall:sell"),
   ("Asked where she is from.", "Somewhere with fewer questions.", "Light, final. The door shuts without a slam.", "a1_saiya_stall:from"),
   ("Haggling, and she is enjoying it.", "That's four marks. Five if you keep looking at it like that.", "Dry. Amused at you, not at the price.", None),
   ("Someone she cares for is about to walk into trouble.", "Go on. I'll be fine. Please, go.", "Steady. Hold back the crack in the voice; let it show once, on 'please'.", None)],
  "Read the first line twice: once as a pure salesperson, once as someone hiding something kind."),
 ("Rhen Windmane", "A lean rider of the open Reach who lives outdoors and talks like it. Blunt, warm, and amused by danger.",
  "An outdoor voice that never needed a hall. Laughs easily and means it, then goes serious at once when someone is actually in trouble.",
  [("Pulling a stranger back from a storm wall at the edge of the Reach.", "That's the White Wall. Don't. Nobody who walks into it walks out.", "Sharp, then plain. No panic. Just fact.", "a2_rhen_meet:pull"),
   ("Making his case.", "You need the way into Stormheart. I need the city to see the Clans. Ride with me.", "Direct and friendly. A hand held out, not a speech.", "a2_rhen_meet:join"),
   ("Someone has done the Clans a good turn.", "The Clans will sing about this, badly.", "Grinning. 'Badly' is the joke.", "a2_rhen_test:share_p2"),
   ("A gap in the weather.", "Two hours of good weather. Let's not waste them.", "Easy, already moving.", "a2_volt_rhen_door:with_p2"),
   ("Someone is thanking him too much.", "Don't thank me. Thank the horse.", "Dry, quick, embarrassed.", None)],
  "Read the second line as if he is nervous and covering it."),
 ("Kaelin Windreed", "A young warden of the groves who can hear what broken shards remember. Soft, careful, a little distracted by things nobody else can hear.",
  "Soft without being weak. The eyes never settle on the speaker, so the voice is a little off-mic and a little inward. She finishes other people's sentences by mistake.",
  [("A shard is playing, and she is the only one who can hear all of it.", "Do you hear it? No. Of course not. It's a memory, and it's only halfway through.", "Gentle, wondering. The 'No. Of course not.' is for herself.", "a3_kaelin_meet:shard"),
   ("Asked what she wants from it.", "If it's a lie, I'd rather know the whole lie.", "Quiet, certain. The most decided thing she says.", "a3_kaelin_test:ask"),
   ("Listening to something far away.", "Like a bell rung in another room.", "Hushed. Half to herself.", "ct_kaelin_1:a"),
   ("She has done it again.", "Sorry. I finished your sentence, didn't I. I do that.", "Light, rueful. A tiny laugh at herself.", None)],
  "Read the second line as if she is afraid of the answer."),
 ("Lirael Mossvein", "A keeper of the living forest, tall and dry-humoured, with dirt under her nails. She looks after green things and has little patience for waste.",
  "Dry and patient. Impatient only with waste, and never loud about it. Gentle voice for plants, level voice for people.",
  [("Seeing the city for the first time.", "Not one tree in your city. How do you breathe?", "Honest wonder, a little appalled. Not a joke.", "a3_lirael_meet:tree"),
   ("Looking at a wall of stone.", "Stone. Like the trees at the edge.", "Flat, careful. Something noticed and kept.", "bk_lirael_stone:b"),
   ("A drooping plant on a windowsill.", "That one's thirsty. Don't look at me like that. So are you.", "Dry, fond, not unkind.", None),
   ("Offering comfort.", "Everything grows back. It just doesn't ask your permission.", "Warm and plain. Not a platitude; she means it.", None)],
  "Read the first line as if she has just been told something sad about the city."),
 ("Katrina Novák", "A secretary at the Gate Ward Office, ink on her cuffs and a pen in her hair. Steady, practical, kind without any fuss.",
  "The voice that settles a room. Calm under pressure, a bit clipped at the edges. When she is upset she gets more orderly, not louder.",
  [("Climbing a stair with a frightened child on her arm.", "Eyes on me. On me. You're all right. Keep your hand where he put it, and climb.", "Steady and close. The voice is the handrail.", "pro_stair:steady"),
   ("The desk at the Gate Ward Office.", "Gate Ward Office. Name, business, and which door you came in by.", "Brisk, not rude. She has said it a thousand times.", None),
   ("Upset, and hiding it.", "I'm fine. Pass me that pen.", "Even. The only tell is the speed.", None),
   ("She has asked for something small, and it isn't small.", "Don't be. Just tell me if you see him.", "Quiet, controlled. Looks away on 'him'.", "a2_katrina_rumor:sorry")],
  "Read the second line as if you are about to lose a long argument with yourself."),
 ("Aldric Sterling", "Commander of the King's Guard, in a sun cuirass and a red cape. Formal and clipped, a man who has made too many speeches and keeps the kindness for his actions.",
  "Command without volume. We are listening for authority that doesn't push, and one line that shows the man under the cape.",
  [("Handing a prisoner over, with conditions.", "Bring him in alive. What you do with his ledger is your business, until it isn't.", "Level. The last four words are a warning.", "fl_guard_fence:open"),
   ("Recognising a stranger's courage.", "You ran the right way on the Spine, that night.", "Brief respect, not a compliment. Gone in a second.", "fl_guard_door:open"),
   ("Briefing the line before they march.", "Eyes front. Chin up. They watch the Commander when they're afraid. Give them something to watch.", "Parade ground, then quieter on the last sentence.", None),
   ("Stepping aside from a door.", "Whatever you pick, I'll hold the door.", "Plain, almost gentle. The heart of the character.", "ep_crown_council:crown")],
  "Read the fourth line as an order, then as a promise."),
 ("Cassius Thorne", "A tall aristocrat in a robe cut like a court coat, who addresses a festival crowd from a balcony. Patient and polite, never raises his voice.",
  "Courtesy as menace. We are listening for a voice that never needs to get louder, and warmth that comes a half-second too late.",
  [("Looking down at a festival crowd.", "Look at them. Singing to a moon.", "Soft, amused, almost fond.", "pro_speech:b"),
   ("Addressing the crowd.", "Every year this city thanks a King for a peace it never paid for.", "Even. Let the last four words land by themselves.", "pro_speech:c"),
   ("A promise.", "Somebody always pays. Tonight it won't be us.", "Quiet certainty. He is not threatening; he is informing.", "pro_speech:e"),
   ("Greeting a stranger at his table.", "Do sit. Patience is the one virtue I can afford to be generous with.", "Courteous, unhurried. A host.", None),
   ("Taking a name.", "Your name, please. I should like to thank you properly.", "Warm. A little too warm.", None)],
  "Read the second line as if you pity the crowd, then as if you despise it."),
 ("Elder Irena Havel", "An old woman of a hidden people, small and exact, with soft folds in her hood where long ears lie flat. She hears everything and never repeats herself.",
  "Slow and exact. Every sentence is placed. The kindness is in the pace, not in the pitch.",
  [("The first words to a visitor at a well.", "You owe one of ours a breath.", "Calm, immediate. A fact being stated, not a threat.", "a2_listening_well:opening"),
   ("Opening a door.", "Then the Well is open to you. Come down when you need to.", "Welcoming without warmth. Hospitality is a duty.", "a2_listening_well:open"),
   ("Giving the one rule of a home.", "Shoes off inside. That's the only rule we'll make you keep.", "A touch of dry humour, quickly gone.", "rf_home_good:take"),
   ("Putting a stranger at ease.", "Sit. Eat. Tomorrow someone will show you the burrow mouth.", "Tender but firm. It is an instruction.", "rf_road_4:l2"),
   ("When asked to say it again.", "I do not repeat myself. Listen.", "Level. Not harsh. Absolutely certain.", None)],
  "Read the first line as if you have been waiting for this visitor for years."),
 ("Dame Ysra Vale", "A knight with a dry sense of humour who runs her own small, quiet outfit and tests newcomers lightly. Amused and in command without showing it.",
  "Amused authority. The voice never rushes, and the joke is always one step ahead of the listener. A person who has already decided what you are worth.",
  [("A newcomer has come in by the back way.", "You used the door. Good. Most people knock on the front and ask for the King.", "Dry, pleased, gives you a second to catch up.", "vf_back_door:a"),
   ("A job done well.", "I'd have done the same at your age. Don't tell Orren.", "Wry, warm for exactly one beat.", "vf_test_passed:c"),
   ("A refusal.", "Pity. Mind the step on the way out.", "Light. The politeness is the closing of the door.", "vf_back_door:no"),
   ("A warning.", "Names are cheap. Faces are not. Keep yours somewhere nobody looks.", "Level, practical.", None)],
  "Read the first line as flattery, then as an interrogation."),
 ("Ysolde Varn", "A baker with flour on her sleeves who feeds half a district and writes every name in a small book. Tired, warm, and impossible to say no to.",
  "Kindness with a ledger behind it. We are listening for warmth that feels completely real, so the book makes the listener uneasy without our asking.",
  [("Setting a bowl in front of a stranger.", "Sit. You look hungry. Everyone who comes to me is hungry.", "Warm, unhurried, a little tired. A mother's voice.", "bs_hunt_almoner_pre:l"),
   ("Pouring tea.", "Eat first. Talk after.", "Gentle. The rule of the house.", None),
   ("Writing in her book.", "Your name's in my book. Everyone's name is in my book.", "Mild, not a threat. She is simply telling you.", "bs_hunt_almoner_ledger_call:l"),
   ("Brushing a speck from a sleeve.", "There. Now you look like someone's looked after you.", "Soft, fond.", None),
   ("A quiet observation.", "You give too. I've watched you.", "Warm, unreadable. Is it praise?", None)],
  "Read the third line as comfort, then as a warning."),
 ("Radomir Kessel", "A big, weathered keeper of beasts in a shepherd's cloak, who talks to his animals more than to people. Warm, practical, and sure that what he tends belongs to him.",
  "Warm and practical. The tenderness is real, which is the unsettling part. Ownership sounds like care.",
  [("At the pens.", "Mind the pens. Everything in them is mine, and I look after what's mine.", "Friendly, unhurried. A farmer's pride.", "bs_hunt_shepherd_pre:l"),
   ("Calling the flock.", "Come home, all of you. Come home to me.", "Big, warm, carrying across a field.", "bs_hunt_shepherd_herd_call:l"),
   ("To a nervous animal.", "Easy. Easy now. There's my good girl.", "Low, soothing, close.", None),
   ("To a stranger.", "I only ever wanted to serve. Is that so terrible, to want to serve everything?", "Honest, bewildered. Not a villain's line; a man's.", None)],
  "Read the last line as if you have never doubted it, then as if you are asking."),
 ("Hesper", "The keeper of a well-door for a hidden people. Calm, slightly teasing, and used to being underestimated.",
  "A door-keeper's calm. We are listening for amusement held just below the surface and a courtesy that tests you.",
  [("Opening the conversation with a visitor.", "You've been wondering why nobody in Warrenrow ever cheats you.", "Easy, knowing. A smile.", "rf_read_entry:ask"),
   ("A beat later.", "Or why some of them always do.", "Dry. The punchline.", "rf_read_entry:ask_s2"),
   ("Explaining, a little apologetic.", "Smelt you. We all do it. Not your sweat.", "Plain. A custom, not a trick.", "rf_read_entry:what"),
   ("Finishing the thought.", "What you'd do with a lost purse when nobody's looking.", "Quiet, even. The answer to the riddle.", "rf_read_entry:what_s2"),
   ("Declining to be flattered.", "Down here we go by what's under the deeds. You can't talk us round.", "Calm, friendly, immovable.", "rf_read_entry:fame_s2")],
  "Read the first two lines as one thought, then as two."),
 ("Narrator", "The voice that carries the story between scenes: close, level, unhurried. It never performs and never comments.",
  "A storyteller sitting very still. We are listening for warmth without sentiment and pace without hurry. The camera in words.",
  [("Winter, over a quiet street.", "Winter. The lamps come back on one cell at a time.", "Level, unhurried, lets the image land.", "shot:cs_1_time_skip:1"),
   ("Years passing.", "The household learns your name and stops asking for your story.", "Tender, but only just. Understate it.", "shot:cs_1_time_skip:2"),
   ("A shift in tone.", "Friends you keep. Rivals you keep closer.", "Crisp, a little wry. The turn in the middle is the whole line.", "shot:cs_1_time_skip:3"),
   ("The close.", "The streets are the same. You are not.", "Slow, plain, final. No extra weight.", "shot:cs_1_time_skip:4")],
  "Read the last line as if you are telling it to one person, then to a crowd."),
]

# build, check, write
out = []
for name, who, listen, sides, rng in CAST:
    s_out = []
    for setup, text, direction, src in sides:
        if src and src.startswith("shot:"):
            _, cf, k = src.split(":"); cd = json.loads(re.sub(r"^\s*//.*$", "", open(f"{HERE}/cutscenes/{cf}.json").read(), flags=re.M))
            assert cd["shots"][int(k) - 1]["line"].strip() == text.strip(), (name, src)
        elif src:
            r = LINES.get(src)
            assert r is not None, (name, src)
            assert text.strip() == r["text"].strip(), (name, src, text, "!=", r["text"])
        s_out.append({"setup": setup, "text": text, "direction": direction, "source_line": src})
    blob = " ".join([who, listen, rng] + [x["setup"] + " " + x["text"] + " " + x["direction"] for x in s_out])
    m = SPOILER.search(blob); assert not m, (name, m.group(0))
    assert 3 <= len(s_out) <= 5, name
    for x in s_out: assert len(x["text"]) <= 110, (name, x["text"])
    out.append({"character": name, "who_they_are": who, "listening_for": listen, "sides": s_out, "range_check": rng})
os.makedirs(OUT, exist_ok=True)
json.dump({"draft": True, "about": "Audition sides, 3 to 5 lines per character, spoiler-free. source_line is a real game line id (text verified); null means written for the audition only.",
           "characters": out}, open(OUT + "/audition_sides.json", "w"), indent=1, ensure_ascii=False)

n_real = sum(1 for c in out for s in c["sides"] if s["source_line"]); n_all = sum(len(c["sides"]) for c in out)
md = ["POSITION Audition sides v1 (Claude): OPTION, paper only. Short, spoiler-free sides for the 12 main speaking characters and the Narrator, so casting can start before the whole script is final. Luna owns wording, Oriid approves casting.", "",
      "# Audition sides v1 (DRAFT)", "", "Claude · 2026-12-02. Data: `Claude/voice/auditions/audition_sides.json`. Generated by `Claude/scripts/audition_sides.py`. PDFs (one page per character, and one pack of all of them) are in the project files, not the vault.", "",
      "## How to run an audition", "",
      "- **Send only the page, never the script.** Each page gives a spoiler-free description, what we are listening for, 3 to 5 sides and a range check. Nothing names an ending, a secret or what happens next.",
      "- **Cold read, two takes each.** Take one as written. Take two with the range check. No accent is asked for unless the page says so. Ask for a room-tone second at the start and end of each file.",
      "- **Ask for the voice, not the performance.** The brief for every role is to sound like a person who has known the character a long time, not a person acting them.",
      "- **The player and Wade are not auditioned here.** The player is not voiced in the plan. Wade has one line in the whole game, so it is cast and recorded with the first session, not auditioned.",
      f"- **{n_real} of {n_all} sides are real game lines** (their line ids are listed; the Narrator's four are cutscene captions, voiced only if a narrator is used); the rest are written for the audition and are in the character's voice.", "",
      "## Why these 12", "",
      "They are the four companions (Saiya, Rhen, Kaelin, Lirael), the two Guard-side leads who appear in the opening hours (Katrina, Aldric), the opening antagonist (Cassius), the three people who open the story's secret doors (Elder Irena, Dame Ysra, Hesper), and two of the Cult's public faces who players meet before Act 2 (Ysolde, Radomir). The Narrator is added because it is the largest role by line count. The other Cult leaders, the household parents and the keepers follow once the first twelve are cast, because their voices should be chosen against them.", ""]
for c in out:
    md += [f"## {c['character']}", "", c["who_they_are"], "", f"**Listening for:** {c['listening_for']}", "", "| # | Setup | Line | Direction | Source |", "|---|---|---|---|---|"]
    for i, s in enumerate(c["sides"], 1):
        md.append(f"| {i} | {s['setup']} | **{s['text']}** | {s['direction']} | {('`' + s['source_line'] + '`') if s['source_line'] else 'audition only'} |")
    md += ["", f"**Range check:** {c['range_check']}", ""]
open(ROOT + "/story/Audition_sides_v1_OPTION.md", "w").write("\n".join(md) + "\n")
shutil.copy(ROOT + "/story/Audition_sides_v1_OPTION.md", MIRROR + "/story/") if os.path.isdir(MIRROR + "/story") else None
shutil.copy(OUT + "/audition_sides.json", MIRROR + "/voice/audition_sides.json") if os.path.isdir(MIRROR + "/voice") else None

if not NO_PDF:
    from reportlab.lib.pagesizes import A4
    from reportlab.lib import colors
    from reportlab.lib.styles import ParagraphStyle
    from reportlab.lib.units import mm
    from reportlab.pdfbase import pdfmetrics
    from reportlab.pdfbase.ttfonts import TTFont
    from reportlab.platypus import SimpleDocTemplate, Paragraph, Spacer, Table, TableStyle, PageBreak
    pdfmetrics.registerFont(TTFont("DV", "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf")); pdfmetrics.registerFont(TTFont("DVB", "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf")); pdfmetrics.registerFontFamily("DV", normal="DV", bold="DVB", italic="DV", boldItalic="DVB")
    H1 = ParagraphStyle("h1", fontName="DVB", fontSize=18, leading=22, spaceAfter=4); P = ParagraphStyle("p", fontName="DV", fontSize=9.5, leading=13, spaceAfter=5)
    SM = ParagraphStyle("sm", fontName="DV", fontSize=7.8, leading=10, textColor=colors.HexColor("#444444")); LN = ParagraphStyle("ln", fontName="DVB", fontSize=12, leading=16)
    def esc(s): return s.replace("&", "&amp;").replace("<", "&lt;").replace(">", "&gt;")
    def page(c):
        st = [Paragraph(f"Audition: {esc(c['character'])}", H1), Paragraph("Project Ramiris · voice audition sides · confidential, please do not share", SM), Spacer(1, 6),
              Paragraph("<b>Who they are.</b> " + esc(c["who_they_are"]), P), Paragraph("<b>What we are listening for.</b> " + esc(c["listening_for"]), P),
              Paragraph("<b>How to record.</b> A quiet room, one mic, no processing. Two takes of each side: one as written, one for the range check. Slate your name and the character first. Leave a second of room tone at each end.", P), Spacer(1, 4)]
        data = [[Paragraph(x, SM) for x in ("#", "Setup", "Line", "Direction")]]
        for i, s in enumerate(c["sides"], 1): data.append([Paragraph(str(i), SM), Paragraph(esc(s["setup"]), SM), Paragraph(esc(s["text"]), LN), Paragraph(esc(s["direction"]), SM)])
        t = Table(data, colWidths=[8*mm, 42*mm, 82*mm, 48*mm], repeatRows=1)
        t.setStyle(TableStyle([("VALIGN", (0, 0), (-1, -1), "TOP"), ("GRID", (0, 0), (-1, -1), 0.25, colors.HexColor("#bbbbbb")), ("BACKGROUND", (0, 0), (-1, 0), colors.HexColor("#eeeeee")),
                               ("TOPPADDING", (0, 0), (-1, -1), 4), ("BOTTOMPADDING", (0, 0), (-1, -1), 4)]))
        return st + [t, Spacer(1, 8), Paragraph("<b>Range check.</b> " + esc(c["range_check"]), P)]
    os.makedirs(PDF, exist_ok=True)
    for f in os.listdir(PDF): os.remove(os.path.join(PDF, f))
    allst = []
    for c in out:
        SimpleDocTemplate(PDF + "/Audition_" + re.sub(r"[^A-Za-z0-9]+", "_", __import__("unicodedata").normalize("NFKD", c["character"]).encode("ascii", "ignore").decode()).strip("_") + ".pdf", pagesize=A4, leftMargin=14*mm, rightMargin=14*mm, topMargin=14*mm, bottomMargin=14*mm, title="Audition: " + c["character"]).build(page(c))
        allst += page(c) + [PageBreak()]
    SimpleDocTemplate(PDF + "/Audition_sides_ALL.pdf", pagesize=A4, leftMargin=14*mm, rightMargin=14*mm, topMargin=14*mm, bottomMargin=14*mm, title="Audition sides, all characters").build(allst[:-1])
print(len(out), "characters", n_all, "sides", n_real, "real")
