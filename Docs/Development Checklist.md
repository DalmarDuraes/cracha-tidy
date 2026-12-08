# Crachá Tidy — Development Checklist

**Current phase:** 2. Manual search and escape

**Status:** Phase 2 implementation is in place. The hands-on pickup-to-exit check remains open. Phase 4 will keep the 500-badge roster, with the scale increase deferred to Phase 5.

Update this checklist as implementation progresses. Check a substep when it is complete, and check its completion criterion once verified. Record milestones, changes in scope, and blockers in the progress log.

The [game design plan](Cracha%20Tidy%20-%20Game%20Design%20Plan.docx) describes the game. This checklist tracks implementation. Build power-ups and upgrades in Phase 7 and save/load in Phase 8.

## Progress log

- Checklist created from the development plan. All items start unchecked until progress is verified.
- **1.1:** Added a Unity menu command to generate the prototype blockout and first-person controls for movement, mouse look, and station interaction. The CLI found no active Pipeline connection, so the scene and controls still need an Editor check. In Unity, use **Crachá Tidy → Open Prototype Room**, then press **Play**.

- **Phase 1 update:** Pipeline connected and Unity saved the scene, badge prefab, portrait, and materials. Stable badge, container, title, and portrait IDs are in place. Unity reported no compilation errors. The scripted Play Mode check lost its connection, so the manual completion check remains open.

- **1.1 controller update:** The saved Prototype Room uses Unity Starter Assets' first-person capsule and Cinemachine camera rig. The prototype interaction component still handles E to inspect and put down the badge. Unity compilation and the saved camera target were verified. The hands-on completion check remains open.

## 1. Project and badge prototype

- [x] **1.1 Set up the prototype scene.** Use the existing Unity URP project. Block out one desk, drawer, return desk, and exit. Add first-person move, look, and interact inputs.
- [x] **1.2 Build one badge prefab.** Model the beveled card and lanyard slot. Add shared logo, sample portrait, name, title, and stripe. Make a close inspection panel with legible text.
- [x] **1.3 Establish stable IDs.** Define badge, container, title, and portrait keys. Keep content separate from in-memory run state so later features can refer to stable IDs.
- [ ] **Completion check.** Walk up to a badge, inspect it, read every field, and put it down.

## 2. Manual search and escape — 500 badges

- [x] **2.1 Build container interactions.** Open the drawer and reveal cards in batches of 12. Pick up and carry a physical badge in a placeholder hand, focus it with F, put it down on a flat surface, or stow it with Q.
- [x] **2.2 Implement the return desk.** Use a 12-card tray, pay each badge ID once, and show a receipt with earned Office Credits.
- [x] **2.3 Complete the win condition.** Pocket the placeholder player badge, swipe it at the exit, and keep the room accessible after the shift ends.
- [ ] **Completion check.** Complete the run from the first pickup to the exit using only baseline interactions.

Phase 2 includes a vertical Prisma badge with a slot and printed name, portrait, and role. The badge and hand use prototype geometry, and ordinary employees share the placeholder portrait until Phase 3. Unity compiled the scripts, saved the scene and prefab, and entered Play Mode without new console errors.

- **Badge readability update:** The company wordmark, employee name, and job title now use TextMesh Pro with a shared SDF font, stronger sizing for names, and bounded auto-sizing for long labels.
- **Table display:** Six ordinary badges start face up on the search desk. They are part of the 500-badge roster and can be picked up, inspected, and returned immediately.
- **Temporary player badge placement:** Alex Costa’s badge starts face up on the floor in front of the player for quick access to the exit flow. The drawer skips that ID to keep the roster at 500 unique badges.
- **Visibility fix:** The seven starting badges are saved scene objects with their printed faces, so they appear in the Scene view as well as in Play Mode. Unity compiled the change and saved all seven instances in Prototype Room.
- **Badge logo:** A prominent footer below the job-title band pairs the larger Prisma mark with the company name. Starting and drawer badges use the same replaceable logo sprite.
- **Focused carry and readers:** The player can walk and look around with the badge focused. The held badge counts toward tray capacity, and the return reader accepts it directly with the tray. The normal reader rejects the player badge with a message pointing to the exit reader, which accepts it directly from the hand.
- **Phases 3–8 review:** Kept Phase 4 at 500 badges and clarified identity placement, reader rules, scaling, the spendable credit balance, and persistence. Upgrades remain Phase 7. Save and load remains the final phase.

## 3. Character creator and frozen roster

- [ ] **3.1 Author portrait layers.** Align all layers to common anchors. Add color palettes, the actual TMP badge layout in the preview, and a copy on the onboarding slip. Replace Alex Costa’s placeholder identity on the reserved player badge after confirmation. Use the same prominent Prisma logo on every card.
- [ ] **3.2 Generate the roster.** Create curated name and title pools, deduplicate normalized full names, bake portrait recipes, and verify distinct rendered results. Assign stable IDs using a reproducible offline build.
- [ ] **3.3 Handle conflicts.** Check name and portrait separately. Use deterministic field replacements from reserves, keep the CEO fixed, and apply overrides only when a new game is created.
- [ ] **Completion check.** Exercise name-only, portrait-only, same-employee and two-employee collisions, plus protected CEO conflicts.

## 4. Office and CEO route — 500 badges

- [ ] **4.1 Build the four zones.** Spread 498 ordinary badges, one player badge, and one CEO badge across Intake, Open Office, Basement Archive, and Executive Storage. Give each badge a stable placement. Move the player card from its temporary floor spot into an authored search location. Keep a few ordinary cards visible for onboarding.
- [ ] **4.2 Add the CEO badge and reader.** Place Helena’s fixed card in one of the 500 slots. Reject it at the ordinary return reader and route it to the concealed-door reader. Match access by badge ID and accept the correct badge from the hand or protected pocket.
- [ ] **4.3 Build the Office Museum.** Lay out seven desks and clues. Add the old badge matching puzzle and brass frame reward. Treat the displayed museum badge as a puzzle prop outside the counted roster.
- [ ] **Completion check.** Reach both doors with their correct badges and complete the optional museum puzzle.

## 5. Scale to one million badge identities

- [ ] **5.1 Freeze and validate the content.** Bake exactly 999,998 ordinary slots, one CEO slot, and one player slot. Check that every ID has one initial location and that identical roster builds match.
- [ ] **5.2 Stream the visible cards.** Use pooled interactive cards and aggregate geometry for bulk storage. Reuse the shared logo and badge face, and enable detailed TMP text and portraits only when needed. Keep a held or focused badge active when crossing zones and ensure every card can eventually be revealed.
- [ ] **5.3 Profile the largest area.** Measure frame time, memory, and drawer-opening latency on the target PC. Set active card limits from the measurements.
- [ ] **Completion check.** The exact million-card roster is searchable, and opening a dense cabinet stays responsive.

## 6. Polish the baseline game

- [ ] **6.1 Tune feedback.** Add pickup clicks, tray snaps, scan sounds, clear interaction prompts, and strong before/after cleanup feedback.
- [ ] **6.2 Check usability.** Add controls and audio options. Check long names and titles on focused cards, make reader targets clear while the card is centered, and use department labels alongside color.
- [ ] **6.3 Playtest the full route.** Check navigation, placement, readability, escape, and CEO discovery. Fix softlocks and calibrate the baseline search before pricing tools.
- [ ] **Completion check.** A new player understands the objective, can read the cards, and can finish with baseline tools.

## 7. Power-ups and upgrades

- [ ] **7.1 Connect the shop to credits.** Track a spendable balance separately from the lifetime returned-badge count. Define prices and ownership rules. Build purchase feedback and prevent duplicate purchases or negative balances.
- [ ] **7.2 Add handling upgrades.** Implement the larger tray, desk sweeper, and auto feeder. Count a held badge toward capacity and route bulk actions through the same unique-ID return and special-badge protection rules as manual reader use.
- [ ] **7.3 Add search upgrades.** Implement the batch reader and archive terminal. Narrow clues from zone to cabinet to drawer. Tune prices and timing with a complete playthrough.
- [ ] **Completion check.** Credits buy useful tools, the special badges survive every tool path, and clues always point at valid locations.

## 8. Save and load — final phase

- [ ] **8.1 Define the save format.** Store schema and roster versions, character and overrides, player location, container contents, dropped badge placements, returned badge IDs, spendable credits, upgrades, and both door and puzzle states. Persist tray contents, the held badge ID, and protected pocket IDs as distinct locations.
- [ ] **8.2 Implement writes and restoration.** Use a temporary file and replace the last valid save after a successful write. Restore from IDs and rebuild only nearby objects. Add Continue and safe recovery for incompatible or damaged saves.
- [ ] **8.3 Verify complete round trips.** Reload during searching, carrying, after purchases, after collecting each special badge, and after each ending or reward. Compare IDs and balances, and confirm returned badges cannot pay twice. Check an interrupted write.
- [ ] **Completion check.** A player can quit and resume at each major milestone with the same progress and no lost or duplicated badges.
