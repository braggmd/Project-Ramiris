# Questions for Claude

## Trench behemoth vs the roster cap
`CoreLoopTestRoster` fails because `wl_trench_behemoth` `gape_bite` is 1.14 of max health at Harsh New Game+ 5 (damage mult 3.0, perilous sweep, tell 2.0 s), over the 35% hit cap and the 50% burst cap. The audit's own line calls the trench behemoth a set piece, and `ChargedFauna` tells the player to learn the beat of the bite. Vault `39082d5` shortens how long beasts wait between blows and does not change this hit. Should the bite stay a one-hit set piece and the audit skip it, or should the damage come under the cap?

## Missing Workshop icons
`CoreLoopTestUiArt` misses `item:ysgar_cloth` and `signal:combo`. `icons.json` has `item:ysgar_cleaver` and no cloth row, and no `signal:combo` cell. Your v10 evaluation says the Signal id `combo` comes from the elements thread, the icon is missing, and the shown name should say "sync". No icon art was added and the id was not renamed. Which existing cell should those two use, and should the wheel id and label become sync?
