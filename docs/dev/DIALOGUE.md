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
