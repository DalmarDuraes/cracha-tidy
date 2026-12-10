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

The roster uses curated U.S., Canadian (including French Canadian), English, Latin American, South American, and other European name tokens. Production names combine one given name, one middle name, and one surname. The bake rejects duplicate normalized tokens and tokens containing characters outside A–Z in each position. Each three-part name maps back to exactly one name index. The international office mixes name traditions without assigning employees a nationality.

The offline bake writes 999,998 ordinary employees, one fixed CEO, and one player slot, with 1,024 reserved name and portrait slots outside the active roster. Portrait recipes come from the visually verified subset above and are assigned without replacement. The bake stores a name index, portrait recipe, and packed title and placement in each 12-byte row, followed by four-byte ordered badge IDs grouped by source. The million-badge file is 16,000,596 bytes. The game reads piles from slices of this file and materializes names and portraits on demand. Name and portrait conflicts use the deterministic ordering to find a matching badge without a million-entry string or sprite dictionary.

## Phase 9 — Save changes instead of the roster

Keep the master roster in the shipped game data. The save header records the schema version, roster version, and roster hash. Save the player's name, title, and recipe along with only the employee fields changed by collision handling. Record the reserve IDs chosen for those replacements so loading never rerolls them.

For Phase 7 packed cartons, save a stable box ID and remaining depth for each disturbed column. The baked slot order and transforms reconstruct the exposed badge and buried stock on load. Track cards dropped into cartons as placed badges outside the baked grid.

For shelf cartons, also store whether the carton occupies a shelf slot, is being carried, or sits on the floor. Use a stable shelf slot ID for shelved cartons and a world transform for floor cartons. Store whether the carton has opened so restoring a closed one never spawns badge faces or colliders inside it.

For mixed carton sizes, the baked roster maps each stable carton source to its size profile and ordered badge IDs. Include the carton layout in the roster compatibility hash. Save a carton source ID and progress only for cartons whose placement, lid state, or stack depth changed.

Runtime returns use a fixed-size bitset to prevent duplicates without growing a hash table. One million return bits take **125,000 bytes** before compression, plus a small header. For the save file, pick the smaller representation between a sparse list and a bitset. Track opened or modified containers and manually dropped badge transforms as changes to initial placement. Store the physical hand stack as ordered badge IDs and an active index. Persist credits, upgrades, exit and executive door flags, and the museum puzzle and reward.

Write a complete checkpoint to a temporary file, then replace the active save and retain the previous valid file. Check roster compatibility and badge ownership on load before creating nearby cards. Test interrupted writes, duplicate deposits after reload, and restores with a mixed hand that includes special badges. Save/load stays the final implementation phase.
