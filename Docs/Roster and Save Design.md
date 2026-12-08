# Where’s My ID Badge — Roster and Save Design

## Confirmed in the prototype

The current renderer supports **at least 7,077,888 visibly distinct portraits**. Unity checked 6,912 distinguishable base looks and 1,024 color combinations across five independent color channels. Their distinguishing pixels are separate, so these counts multiply. This is a lower bound, not a count of every possible render.

Player names are compared after whitespace, Unicode, and case normalization. Portraits are compared using a fingerprint of the rendered pixels. The game checks the two fields independently when the player confirms a new character:

- A name match replaces just the matching employee's name with a reserved name.
- A portrait match replaces just the matching employee's portrait with a reserved recipe.
- Matches on two cards change one field on each card. A match on both fields of one card changes both fields there.
- The CEO's name and portrait are reserved. The player must change a matching field before confirming.

The employee's badge ID, title, and location stay the same. The shared roster stays read-only. Reserve identities are data only and never add physical badges to the office.

## Phase 5 — Bake the million-badge roster

The prototype's name suggestions draw from U.S., Canadian (including French Canadian), English, Latin American, South American, and other European name pools. The production name pool has not been baked yet. Target six groups with 500 given names and 500 surnames each, giving 1.5 million candidate combinations before filtering. Preserve accents and multi-part surnames in display text, and deduplicate normalized full names across groups. The bake must find at least one million usable names plus reserves after filtering. Add candidates if the measured count falls short.

Bake the million badge records offline. Include 999,998 ordinary employees, one fixed CEO, and one player slot. Assign unique portrait recipes after rendered-pixel checks, and use the same versioned data for every install. Store names, titles, and placement references as compact integer IDs. Store portrait recipes and shared drawing layers, then compose portraits only when needed. Keep compact indexes for collision lookups and compare two bakes for reproducibility.

## Phase 8 — Save changes instead of the roster

Keep the master roster in the shipped game data. The save header records the schema version, roster version, and roster hash. Save the player's name, title, and recipe along with only the employee fields changed by collision handling. Record the reserve IDs chosen for those replacements so loading never rerolls them.

For cleanup progress, pick the smaller representation between a sparse list and a bitset. A one-million-ID return bitset takes **125,000 bytes** before compression. Track opened or modified containers and manually dropped badge transforms as changes to initial placement. Store the physical hand stack as ordered badge IDs and an active index. Persist credits, upgrades, exit and executive door flags, and the museum puzzle and reward.

Write a complete checkpoint to a temporary file, then replace the active save and retain the previous valid file. Check roster compatibility and badge ownership on load before creating nearby cards. Test interrupted writes, duplicate deposits after reload, and restores with a mixed hand that includes special badges. Save/load stays the final implementation phase.
