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

Supply shelves divide each former pile's roster slice into three contiguous, nonoverlapping slot ranges. The first slot keeps the pile source ID and the other two have stable derived carton IDs. Each slot serves consecutive batches from its own range. Save the active batch offset even if its carton is still shelved. Prior batches must be accounted for in the hand, on the floor, or among returned badges. The layout hash distinguishes the three-slot layout from earlier layouts.

Runtime returns use a fixed-size bitset to prevent duplicates without growing a hash table. One million return bits take **125,000 bytes** before compression, plus a small header. For the save file, pick the smaller representation between a sparse list and a bitset. Track opened or modified containers and manually dropped badge transforms as changes to initial placement. Store the physical hand stack as ordered badge IDs and an active index. Persist credits, upgrades, exit and executive door flags, and the museum puzzle and reward.

Write a complete checkpoint to a temporary file, then replace the active save and retain the previous valid file. Check roster compatibility and badge ownership on load before creating nearby cards. Test interrupted writes, duplicate deposits after reload, and restores with a mixed hand that includes special badges. Save/load stays the final implementation phase.

### Version 1 checkpoint contract

- Use UTF-8 JSON with the fields in `BadgeCheckpoint.cs`. The header identifies the schema version, roster resource and version, roster SHA-256, and a layout SHA-256. Build the layout hash from stable source and shelf IDs, slot ordering, and drawer and carton dimensions. Files live in `Application.persistentDataPath/Checkpoints` as `shift.json`, `shift.backup.json`, and `shift.tmp`.
- Use world coordinates for the player, floor cartons, and unparented loose badges. A loose badge with a nonzero parent source stores a pose relative to that source. A supporting badge ID records a physical stack link. Use zero for absent source or support IDs and reserve badge ID −1 for the museum exhibit. Empty hands use an active index of −1.
- Identify skill nodes with the stable keys `larger_hand`, `desk_sweeper`, `batch_scan`, and `carton_auto_feeder`. Omitted nodes have rank zero. Save the spendable balance and derive lifetime returns by counting unique accepted IDs. Sparse return IDs are sorted. For bitsets, bit zero represents badge ID 1 and bits are packed least-significant first within each byte before Base64 encoding. Pick the smaller encoded representation.
- Record only disturbed sources and stacks. Stack indices are zero-based and row-major. A changed drawer stack stores its remaining IDs from top to bottom. A changed carton stack stores how many badges were removed from the top. A pile stores the next roster index plus the exposed badge IDs and their slots. Save a stable shelf slot ID for shelved cartons, a world pose for floor cartons, and a carried state for the single carried carton.
- An override stores the resolved field plus its one-based reserve number. Zero means no reserve for that field. A null name and portrait recipe zero carry no override.

### Phase 9.2 runtime behavior

1. Capture the state after player interactions. Write on character confirmation, periodically, from **Esc → Save Checkpoint**, and on quit. A carton whose lid is moving resumes open. The game stores feeder pause state and starts its scan timer again on resume.
2. Continue validates schema and roster hashes, source and slot IDs, ranks and prerequisites, credits, and exact ownership before applying the checkpoint. It rejects combinations such as a carried carton alongside a filled hand or a returned special badge.
3. Restore the profile, returned IDs, skill ranks, and source progress. Place cartons and materialize any tops needed to support loose cards. Restore stack links, the hand, player pose, and story flags before enabling normal input.
4. Flush a complete temporary file before replacing the primary file and retaining the previous checkpoint. Continue tries the backup if the primary is missing, damaged, or incompatible. The next write preserves that known-good backup. Verify empty and partly cleared containers, protected badges, a carried carton, and interrupted writes in Phase 9.3.
