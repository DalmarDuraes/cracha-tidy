# Where’s My ID Badge — Development Checklist

**Current phase:** 4. Office and CEO route

**Status:** Phase 5 implementation is complete. The standalone million-badge baseline passed the frame-time target on the available PC. Minimum-spec and visual validation are open below.

Update this checklist as implementation progresses. Check a substep when it is complete, and check its completion criterion once verified. Record milestones, changes in scope, and blockers in the progress log.

The [game design plan](Cracha%20Tidy%20-%20Game%20Design%20Plan.docx) describes the game. This checklist tracks implementation. Build power-ups and upgrades in Phase 7 and save/load in Phase 8.

The [roster and save design](Roster%20and%20Save%20Design.md) records the portrait capacity, collision behavior, regional name targets, and compact save format.

The [Phase 5 performance baseline](Phase%205%20Performance%20Baseline.md) records the standalone benchmark, the machine it ran on, and how to reproduce it.

Read the [art performance guide](Art%20Performance%20Guide.md) before changing any artwork, assets, shaders, lighting, or room geometry.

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

- [x] **3.1 Author portrait layers.** The creator previews the actual TMP badge layout. Players can edit their name and title and choose colors for skin, hair, eyes, eyebrows, nose, lips, shirt, accessories, and background. Separate buttons randomize the name or appearance. **Tab** reopens the onboarding reference. The default title is **Badge Records Assistant**, and CEO titles are reserved.
- [x] **3.2 Generate the roster.** Baked 500 stable IDs and eight reserve identities. The 499 fixed badge identities and eight reserves have distinct names and rendered portraits. A second bake produced identical bytes. Unity verified 6,912 distinct base looks and 1,024 independent color variants, guaranteeing at least 7,077,888 distinct portraits. The production name lists still need to be built.
- [x] **3.3 Handle conflicts.** Compare normalized names and rendered portrait fingerprints separately. Apply only the conflicting field overrides for the current run. Preserve the fixed CEO name and portrait.
- [x] **Completion check.** Unity verified name-only, portrait-only, same-employee, two-employee, CEO-name, and CEO-portrait cases. The creator opened with the real badge preview and no new Console errors. A complete hands-on creator-to-exit walkthrough is still open.

The prototype’s name button draws from U.S., Canadian (including French Canadian), English, Latin American, South American, and other European name pools. These pools suggest names and do not assign a nationality to an employee.

## 4. Office and CEO route — 500 badges

- [x] **4.1 Build the four zones.** Saved Records Intake, Open Office, Basement Archive, and Executive Storage as connected graybox rooms. The 500-badge roster has six desk cards and 494 badges assigned to seven containers. The player badge is in Archive Box B, replacing the temporary floor placement.
- [x] **4.2 Add the CEO badge and reader.** Helena’s fixed badge is in the executive credential case. Ordinary return readers reject both special cards. The executive reader unlocks the concealed door from Helena’s badge in hand or in the protected pocket.
- [x] **4.3 Build the Office Museum.** Seven desks, a founding memo, a staff photo, and a first-lost-badge prop support the matching puzzle. The correct match unlocks a brass frame for the player’s badge. The prop is separate from the 500-card roster.
- [x] **Completion check.** Unity verified placement counts, both reader routes, the wrong badge and desk rejections, and the brass-frame reward. The visual and manual walkthrough remains open.

- **Temporary reader-testing placement (superseded in 5.1):** Both special badges were placed near spawn for reader checks. They now have fixed locations in searchable piles.

## 4.5 Three-badge hand and pickup feedback

Implement this before Phase 5 so the new pile search uses the final pickup, inspection, and drop controls. This replaces the prototype’s separate tray and stow behavior.

- [x] **4.5.1 Carry up to three physical badges.** **E** picks up an eligible world card into the hand. A fourth stays where it is. The active card sits in front of the two fanned cards. The hand replaces the tray and hidden pocket.
- [x] **4.5.2 Cycle, focus, and drop.** **R** or scroll down cycles forward, and scroll up cycles backward. Hold **F** to center the active card while walking and looking remain enabled. Release **F** to lower it. **Q** drops the active card onto a reachable surface or stacks it on top of another flat badge. Stacked badges are picked up from the top first.
- **Stacking playtest:** Manual Editor verification is pending. Stack two cards on a third with **Q**, then use **E** to lift one at a time. Check desk cards, an open drawer, and an open box.
- [x] **4.5.3 Show which cards can be used.** The active card gets a **yellow outline**. A reachable world badge gets a **bluish outline** and a pickup prompt when there is a free slot. The effect uses one reusable outline per role and the same aimed hit as pickup.
- [x] **4.5.4 Update readers and the museum.** Each press of **E** at the ordinary reader returns only the active ordinary badge. The other cards stay in hand and the next card becomes active. With a special badge active, the reader points to the appropriate destination. The exit, executive reader, and museum desk use the active badge.
- [ ] **Completion check.** Scripted Play Mode checks passed for capacity, cycling while focused, walking controls remaining enabled, drop and recovery, mixed-hand returns, both door readers, and the outline target rules. The visual and hands-on walkthrough, including matching the museum prop from the new hand stack, remains open.

## 5. Searchable piles and one million badge identities

### 5.1 Build the search loop before scaling

- [x] **One finite stack per drawer.** Each drawer has a preassigned stack of up to 12 badges. Picking up the top card reveals the next one from that stack. Closing and reopening preserves the top card, and cleared drawers stay empty.
- [x] **Search the pile by hand.** Press **E** at a pile to peel back one layer. Each patch presents up to four real cards on its sorting ledge. Pick those up, set them aside, focus them, or return them before exposing more. The pile surface recedes as deeper layers are exposed. [Find The Needle](https://store.steampowered.com/app/5160800/Find_The_Needle/)
- [x] **Make special badges discoverable.** The player badge is in layer two of Archive Mound B, labeled **Current employee issue**. Helena’s badge is in layer two of Executive Overflow B, labeled **Executive credentials**. These replace the temporary floor positions. Longer clue paths and additional rooms remain for later phases.

The 500-card scene contains **410 badges in eight pile patches, 84 in seven drawer stacks, and six on the desk**. Play Mode checks confirmed that a drawer kept its top card when reopened, stopped after its 12 original cards, and stayed empty. Both special badges appeared on their intended second layers. Visual and hands-on playtesting remains open.

### 5.2 Expand the office while preserving the roster

- [x] **Create distinct search rooms.** Added Intake Sorting Bay, Mailroom, HR Records, Archive Vault, and Executive Staging, for nine searchable rooms plus the Office Museum. Each new room has a pile and a finite drawer. Mailroom and Archive Vault have local return readers.
- [x] **Build for short sightlines.** Staggered branch entrances break direct views. Doorway visibility keeps the current room and its open neighbors drawn ahead of a crossing, with sightline checks for farther rooms. This prototype keeps geometry and gameplay state resident while hiding room props and detailed card faces from rendering. Held cards remain visible.
- [x] **Assign each of the million IDs to exactly one initial location.** The placement rule assigns a stable room, source, and order. Unity checked the rule for one million IDs with no unassigned locations and a 12-card maximum per drawer. The scene still bakes and plays 500 complete badge identities. The production million-record bake remains open.

### 5.3 Render the visible surface

- [x] **Keep gameplay independent of the visual detail.** Pile IDs seed the surface pattern. The source owns the ordered badge IDs, remaining stock, and exposed cards independently from the renderer.
- [x] **Distant piles:** Opaque low-poly mounds use the shared card-edge texture. Only the disturbed mound shrinks as the player exposes a layer.
- [x] **Midrange piles:** Seeded, combined meshes add recognizable lightweight badge shapes. They use the shared atlas and carry no individual Rigidbody, collider, or world-space Canvas.
- [x] **Interactable cards:** Real cards reuse one beveled mesh with a lanyard slot, one opaque material, and one simple collider. The pool starts with 16 cards. The active badge and the badge under the crosshair get priority, and up to 16 visible badges show faces within five meters. A bounded shared portrait cache limits texture churn.
- [x] **Separate placement from simulation.** Buried cards have no physics or individual renderers. Room visibility suppresses distant props and card details. Proxy stock and movable cards are excluded from baked occluders.

#### 5.3a Open badge boxes

- [x] **Build an open crate with two visual layers.** Intake Sorting Bay and Executive Staging have open crates. Each shows six real surface badges and draws the lower stock as one opaque mesh. The buried stock has no colliders or individual faces.
- [x] **Reveal the next real card without a visible swap.** Each pickup promotes the next pooled badge into the same slot and orientation with a brief settling motion. The proxy stock slopes down as the box empties. Visual side-view and rapid-pickup checks remain open.
- [x] **Keep presentation and identity in sync.** Proxy stock uses generic badge details, while a pickable card carries its real ID and can show its actual identity. Unity verified that no ID repeats while draining a box, and that its empty mesh stays empty. Save the order and reveal position in Phase 8.
- [ ] **Verify from the player's view.** Test slow and rapid pickup, side views, focus while walking, a full hand, leaving and returning to a partly cleared box, and collecting the final card. Inspect frame-by-frame for popping or overlaps. Profile multiple boxes by an open doorway against the Phase 5 draw-call and interaction budgets.

### Phase 5 culling choice

- [x] **Baseline, free and built in:** Saved Unity 6.3’s baked occlusion data for fixed walls and the room view volume. Room visibility and card pooling remain active. Shrinking piles, moving doors, and carried badges are excluded from the static occluders. [Unity 6.3 occlusion culling](https://docs.unity.com/en-us/engine/6000.3/manual/cameras/occlusion-culling/occlusion-culling)
- [ ] **Optional PC comparison:** Profile URP GPU Occlusion with GPU Resident Drawer on supported Forward+ hardware after the baseline is working. Use Frame Debugger and the Profiler to confirm batching and whether frame time improves. The project’s PC URP asset currently has GPU Resident Drawer disabled. Unity lists a related culling issue that was not reproducible on 6000.3.19f1, so check this project’s 6000.3.14f1 patch before adopting the GPU route. [GPU occlusion](https://docs.unity.com/en-us/engine/6000.3/manual/analysis/graphics-performance-profiling/in-urp/gpu-culling) · [GPU Resident Drawer](https://docs.unity.com/en-us/engine/6000.3/manual/analysis/graphics-performance-profiling/in-urp/reduce-draw-calls-urp/reduce-rendering-work-on-cpu/gpu-resident-drawer) · [Unity issue tracker](https://issuetracker.unity3d.com/issues/23217/gpu-occlusion-culling-fails-to-cull-obstructed-instances-when-gpu-resident-drawer-is-enabled)
- [ ] **Free Asset Store candidate:** InstantOC Dynamic Occlusion Culling + LOD is free. Its listing shows a 2016 release for Unity 5.3.4 and does not establish Unity 6.3 URP compatibility. Evaluate it only in an isolated copy if the built-in baseline misses budget. No dependency is needed for the proposed implementation. [InstantOC](https://assetstore.unity.com/packages/tools/camera/instantoc-dynamic-occlusion-culling-lod-6391)

### Phase 5 roster bake

- [x] Curated regional name tokens give **1,710,720 unique three-part full-name combinations**, preserving accents. The original candidate-pair approach was replaced by given name, middle name, and surname indexes.
- [x] Baked **999,998 ordinary identities**, the player slot, the CEO, and **1,024 separate replacement slots**. The production portrait list is a unique subset of the previously verified rendered designs. Two bakes reproduced identical files at all three tiers. Unity verified safe substitutions for production cards at both ends of the roster.
- [x] The **16,000,596-byte** million-card file contains packed names, portraits, roles, and placement indexes. Each pile reads directly from its indexed range. Portraits are composed on demand, and collision lookup reverses the deterministic name and portrait ordering.

### 5.4 Prove performance in a standalone build

- [x] Started with working piles and finite drawers, then ran the standalone Windows game with 10,000, 100,000, and 1,000,000 baked records at 1080p.
- [x] Ran a ten-minute standalone cleanup route at one million badges with baked occlusion, plus a shorter version with room visibility alone and a final route through both open-box rooms. Recorded CPU and GPU timing, allocations, memory growth, and face counts. The pile-only draw count and optional GPU comparison are still separate checks.
- [ ] The ten-minute baked run met the 16.7 ms p95 frame-time budget at 1080p on the available Ryzen 7 5800X / RTX 3060 Ti PC. It measured 8.68 ms and returned 1,396 badges. Confirm minimum hardware, the 32-interactive-card target under user drops, and the pile-specific draw count in the main camera color pass.
- [ ] **Completion check.** Two bakes matched byte for byte. Unity verified all million locations, both target finds, both readers, finite drawers, and duplicate-return protection. The final visual walkthrough for doorway and pile transitions and the remaining budgets above still need sign-off.

## After Phase 5 — Visible badge stacks

Do this pass after the Phase 5 performance baseline and before Phase 6 polish. In Phase 5, establish the renderer inputs above and the interaction rules. The visible-stack pass changes the presentation of existing cards and piles while using the same roster, placements, and reveal order.

- [x] **World zoom.** Hold **Z** to narrow the first-person view and read exposed badges in drawers or piles before picking them up. Release **Z** to restore the normal view. Holding **F** with a badge in hand takes priority.
- [ ] **Playtest zoom and inspection.** Compilation passed in Edit Mode. Check the readability of exposed drawer and pile badges while holding **Z**, release both keys to check that normal view returns, and check cycling, dropping, and movement while holding **F**.
- [x] **Drawer stacks:** One prebuilt layered mesh per remaining count shows thin card edges and small fixed offsets. The real top badge stays pickable. Its height drops by one card thickness per pickup, and a closed drawer hides the stack.
- [x] **Pile surfaces:** Each mound has one seeded combined mesh of angled badge shapes with lanyard slots. Decorative cards share the atlas and have no colliders or readable identities.
- [x] **Distance detail:** Distant mounds use the opaque, mipmapped card-edge atlas. As the player gets closer, the pile adds its combined surface cards. Real exposed cards retain their existing readable faces.
- [x] **Limit rendering work:** Mounds, decorative cards, and drawer stacks use one shared opaque material, with bulk shadows disabled. The pile and drawer representations use the existing room visibility, and the reveal code and roster are unchanged.
- **Visible-stack verification:** Unity compiled and saved the scene assets in Edit Mode. Editor playtesting and the performance comparison are pending. Check drawer height and the final card, distant mound shimmer and detail transitions, pickup readability, and both open-box rooms.
- [ ] **Compare before and after:** Profile the same doorway and fullest-pile routes against the Phase 5 baseline. Check that a drawer reads as a stack, a mound reads as hundreds of badges, and every exposed card is still selectable and legible. Review draw calls, frame time, memory, and shimmer during walking. Keep the richer representation only if it meets the agreed Phase 5 budgets.

## 6. Polish the baseline game

- [ ] **6.1 Tune feedback.** Add pickup clicks, hand-stack shuffles, scan sounds, clear interaction prompts, and strong before/after cleanup feedback.
- [ ] **6.2 Check usability.** Add controls and audio options. Check long names and titles on focused cards, make reader targets clear while the card is centered, and use department labels alongside color.
- [ ] **6.3 Playtest the full route.** Check navigation, placement, readability, escape, and CEO discovery. Fix softlocks and calibrate the baseline search before pricing tools.
- [ ] **Completion check.** A new player understands the objective, can read the cards, and can finish with baseline tools.

## 7. Power-ups and upgrades

- [ ] **7.1 Connect the shop to credits.** Track a spendable balance separately from the lifetime returned-badge count. Define prices and ownership rules. Build purchase feedback and prevent duplicate purchases or negative balances.
- [ ] **7.2 Add handling upgrades.** Expand the physical hand stack’s capacity and implement the desk sweeper and auto feeder. Route bulk actions through the same unique-ID return and special-badge protection rules as manual reader use.
- [ ] **7.3 Add search upgrades.** Implement the batch reader and archive terminal. Narrow clues from zone to cabinet to drawer. Tune prices and timing with a complete playthrough.
- [ ] **Completion check.** Credits buy useful tools, the special badges survive every tool path, and clues always point at valid locations.

## 8. Save and load — final phase

- [ ] **8.1 Define the save format.** Store schema and roster versions, character and overrides, player location, container contents, dropped badge placements, returned badge IDs, spendable credits, upgrades, and both door and puzzle states. Persist the ordered hand-stack IDs and active index.
- [ ] **8.2 Implement writes and restoration.** Use a temporary file and replace the last valid save after a successful write. Restore from IDs and rebuild only nearby objects. Add Continue and safe recovery for incompatible or damaged saves.
- [ ] **8.3 Verify complete round trips.** Reload during searching, carrying, after purchases, after collecting each special badge, and after each ending or reward. Compare IDs and balances, and confirm returned badges cannot pay twice. Check an interrupted write.
- [ ] **Completion check.** A player can quit and resume at each major milestone with the same progress and no lost or duplicated badges.

### Phase 8 save layout

- [ ] Keep the shipped roster read-only. Save its version and content hash, the player profile and portrait recipe, and only the affected name or portrait overrides keyed by badge ID. Record the selected reserve IDs so loading never rerolls substitutes.
- [ ] Store returned IDs as a bitset or compact sparse list, whichever is smaller. A bitset for one million IDs is 125,000 bytes. Save changes to containers and dropped-card transforms separately from their shipped placements. Record the ordered hand stack and active index along with player position, credits, upgrades, and door and puzzle flags.
- [ ] Write a versioned checkpoint to a temporary file, replace the current save after a successful write, and retain the previous valid checkpoint. On load, verify the roster version and reconcile changes by badge ID before materializing nearby cards. Validate rollback, interrupted writes, and one location per badge.
