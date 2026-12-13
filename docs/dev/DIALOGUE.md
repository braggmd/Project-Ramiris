# Conversations (data/dialogue)

Each file in `data/dialogue/` is one conversation. The game checks every file at start (`--validate-data`) and the
test suite fails if any has a problem, so a typo is caught before anyone plays it.

```jsonc
{
  "id": "morning_errand",          // must match the file name
  "draft": true,                   // true shows the [DRAFT] tag on the card
  "start": "ask",                  // the first node
  "nodes": [
    { "id": "ask", "who": "{speaker}", "line": "Can I count on that?",
      "options": [
        { "text": "You have my word.", "goto": "word",
          "promise":  { "id": "errand_back", "text": "come straight back from the errands" },
          "standing": { "{household}": 1 },     // or a group id: guard, court, undercroft, shelter, nomads
          "set":  ["some.flag"],                // story flags to set
          "need": ["other.flag", "!third.flag"], // hidden until these are set; "!flag" means must not be set
          "heart": "good",                      // "good" or "evil": moves the private Heart. Leave out for neither
          "adult": true }                        // hidden unless the player is in the adult age stage
      ] },
    { "id": "word", "who": "{speaker}", "line": "Go on.", "next": "" }   // no options: Continue, then "next" or the end
  ]
}
```

- `{speaker}` and `{household}` are filled in by the game.
- A promise shows in the journal under "What you did". Code marks it kept or broken with `Records.Keep(id)` / `Records.Break(id)`.
- Lines follow the same writing rules as the rest of the story text (the lint runs on them).
- To play one from code: `await Converse(g, "file_id", speakerName)` inside `Campaign`.

## The 12/13 style (Oriid's notes): paragraph cards

Read the full style guide before writing a talk: vault `Claude/systems/Dialogue_style_guide_v1_OPTION.md`. The short form:

- A card shows one **beat**: the whole of what someone says before the player answers, up to three paragraphs
  (`Dialogue.BeatMax`). One speaker's run of lines is one paragraph. Write one node per paragraph; never split a
  sentence across nodes (run `python3 tools/merge_dialogue_chains.py --check` after any generator).
- A paragraph stays under 520 characters and a reply under 240 (`tools/check_first_hours_dialogue.py`).
- Replies are what the player says, in their own words, as a sentence or three. Each carries
  `"tone": "kind" | "hard" | "investigate" | "reason"` and a `"short"` form (2-5 words) for the companion wheel.
- A cut-in: an option with `"interrupt": true`, a `"window"` in seconds and a `"short"`; at most one per talk.
- Lines react through `"alts"` on a node: `[{ "need": [...], "line": "..." }]`, first match wins. A need is any quest
  check (`flame.writ.taken`, `knows.<fact>`, `ws.heart.band=evil`, `time:night`, `remember.unlocked`), or
  `crowd:<loved|warm|neutral|wary|hostile>` (the city's mood), or `party:<companion>` (who walks with you).
- A reply only someone who remembers would say gets `"need": ["knows.<fact>"]` (facts in `data/story/knowledge.json`).
