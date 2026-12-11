# Where’s My ID Badge — Development Checklist

**Current phase:** 4. Office and CEO route

**Status:** Phase 5 implementation is complete. The standalone million-badge baseline passed the frame-time target on the available PC. Minimum-spec and visual validation are open below.

Update this checklist as implementation progresses. Check a substep when it is complete, and check its completion criterion once verified. Record milestones, changes in scope, and blockers in the progress log.

The [game design plan](Cracha%20Tidy%20-%20Game%20Design%20Plan.docx) describes the game. This checklist tracks implementation. Build packed cardboard badge boxes in Phase 7, the skill tree in Phase 8, and save/load in Phase 9.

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
- [ ] **Playtest aimed drops.** Tap **Q** for one badge or hold it to drop badges one at a time. Release **Q** to stop. Check that each badge aligns to the player's horizontal facing angle, stays in hand near an edge or wall, and can stack onto another badge. With no target in reach, check the clear-floor fallback. Returning a badge to a drawer requires aiming at the stack area.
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
- [x] **Keep presentation and identity in sync.** Proxy stock uses generic badge details, while a pickable card carries its real ID and can show its actual identity. Unity verified that no ID repeats while draining a box, and that its empty mesh stays empty. Save reveal progress in Phase 9.
- [ ] **Verify from the player's view.** Test slow and rapid pickup, side views, focus while walking, a full hand, leaving and returning to a partly cleared box, and collecting the final card. Inspect frame-by-frame for popping or overlaps. Profile multiple boxes by an open doorway against the Phase 5 draw-call and interaction budgets.

### Phase 5 culling choice

**Current setting.** Baked occlusion stays off for gameplay and new profiling runs. The saved camera and room builder use this setting, and the profiling runner reports it without changing it. The room visibility filter is temporarily off for the badge-angle diagnosis. Re-enable it on Prototype Room Visibility in the Inspector when the comparison is done.

**Badge rendering diagnosis.** Disabled filters are baked camera occlusion, room visibility, the badge detail distance limit (normally 5 m), and the camera-frame check for badge faces. The earlier 16-face cap is also disabled. The last three configurable filters are on Prototype Room Visibility in the Inspector. Check the same open carton from the same angles before restoring filters one at a time.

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
- [x] **Replace employee names with special characters before Phase 6.** Replace accented or punctuated name tokens in place. Verified all three baked roster tiers, 1,024 distinct production reserve names, and all 508 fallback names. Unity compiled in Edit Mode. In your next playtest, confirm that choosing a matching employee name still substitutes the reserve name on that badge.

## 6. Polish the baseline game

- [x] **6.1 Tune feedback.** Added pickup, hand shuffle, and reader sounds, contextual interaction prompts, and a badge return receipt that shows the credit balance before and after the return.
- [x] **6.2 Implement usability improvements.** Added an Esc options menu with look sensitivity, effects volume and mute, and a controls reference. A focused badge shows its full name, title, and department. Reader prompts remain visible while the badge is centered, and printed badge faces include department text.
- **Phase 6 verification.** Unity compiled in Edit Mode with zero errors or warnings. During the full-route playtest, check the sound levels, options and resume, long names and titles, printed department labels, and reader prompts while holding F.
- [ ] **6.3 Playtest the full route.** Check navigation, placement, readability, escape, and CEO discovery. Fix softlocks and calibrate the baseline search before pricing tools.
- [ ] **Completion check.** A new player understands the objective, can read the cards, and can finish with baseline tools.

## 7. Packed cardboard badge boxes

Extend the [Phase 5.3a open-box prototype](#53a-open-badge-boxes) into an open cardboard carton filled with horizontal stacks in rows and columns. A player can pick from any exposed stack. Each stack reveals its own next badge when its top badge is taken.

- [x] **7.1 Model and tune the carton.** Baked an open [Packed Badge Carton prefab](../Assets/CrachaTidy/Packed%20Carton/Packed%20Badge%20Carton.prefab) with folded flaps, five box colliders, and visual stock for **4 columns × 4 rows × 32 layers = 512 badges**. Designers can edit the prefab's Packed Badge Carton component, save the prefab, then run **Crachá Tidy → Bake Packed Badge Carton** to regenerate the shared meshes. Spacing is clamped to fit the badge footprint and top offsets.
- [ ] **7.1 Editor check.** The 512-badge carton starts closed on the shelf just ahead and to the right of spawn in Prototype Room. After opening it on the floor, inspect all 16 top shapes from above and at a low angle, and check access to the full opening from standing height.
- [x] **7.2 Bake badge IDs and positions.** The spawn carton uses roster source **3**. Moved 512 existing employee IDs from the two intake piles into that source in all three production tiers. Slots are ordered by row, then column, then depth from top to bottom. The grid and deterministic offsets supply each local transform, and the visible top shapes use the same positions. Verified identical carton assignments across tiers, exact-once ownership of every roster ID, and the original player and CEO placements. Runtime pickup and reachability playtesting remain with 7.4 and 7.6.
- [x] **7.3 Render the stock with a shared mesh and atlas.** One dynamic mesh shows the remaining stack heights with the shared opaque badge atlas. At a distance the same mesh includes simplified top surfaces. Stock rebuilds when a badge is taken or the carton switches detail levels. It uses the existing room visibility pass.
- [x] **7.4 Make each exposed top a real badge.** Each nonempty nearby column has one pooled top badge. A successful **E** pickup advances only its column. The next badge appears at its baked slot with a short, designer-tunable settling motion.
- [x] **7.5 Preserve gameplay and prepare for saves.** Pickup uses the existing hand, outline, focus, and reader rules. A full hand leaves the column untouched. The carton keeps a stable roster source and each column's pickup depth between visits. A loose badge placed on top stays separate from the carton roster, and its supporting card stays active until the loose stack is removed.
- [ ] **7.6 Verify and profile.** In the owner's Editor playtest, pick from different columns, alternate between fast and slow pickups, empty one column before its neighbors, take the last badge, and revisit a partly emptied carton. Check overhead, low-angle, and doorway views for popping and readable top faces. Compare 512, 1,024, and 2,048 badges using the Phase 5 standalone route and budgets. Record frame times, draw calls, allocations, active face counts, and peak pooled badge counts with multiple visible cartons. Adopt larger variants only when they satisfy the performance and reachability checks.
- [ ] **Completion check.** A 512-badge carton looks full, each exposed stack can be searched independently, and deeper stock becomes pickable only as the layer above it is removed.
- **Phase 7 verification.** Runtime and Editor assemblies compiled. Editor playtesting and profiling are pending. The archive shelf now includes a 1,024-badge carton for the deeper capacity check. To change a size, edit its prefab, run **Crachá Tidy → Bake Packed Badge Carton**, save Prototype Room, then run **Crachá Tidy → Bake Production Badge Rosters**. The roster bake uses the capacities of the placed cartons.

- **Badge-face diagnosis.** Baked camera occlusion and the 16-face cap are disabled for the comparison. The room visibility, camera framing, and face detail distance rules still apply. Unity compiled in Edit Mode.
- [ ] **Isolate blank carton faces.** Check all 16 tops from above with an empty hand and then with a badge held. If a face still blanks, aim directly at it, change the viewing angle, and pick it up.
  - If aiming or moving restores the print, inspect the badge's detail state, camera framing, and room visibility.
  - If the badge stays blank in hand, inspect its roster ID, portrait recipe, and the pooled badge's Printed face canvas and TextMesh Pro fields.
  - If the same slot blanks after its next badge is revealed, inspect the local pose, stock mesh overlap, and canvas depth from the side.
- [ ] **Profile uncapped face detail.** Record active face counts and frame times with the full carton, held badges, and nearby loose stock in view.

### 7.7 Shelf cartons

Start with one reachable shelf bay and one closed 512-badge carton. The first version uses a two-handed carry and keeps the carton on the floor after opening.

- [x] **7.7.1 Set up the shelf and closed carton.** The spawn carton uses intake shelf slot 01 and roster source 3. Closed flaps hide the entire stock, with no real badges spawned inside.
- [x] **7.7.2 Pick up and carry.** **E** lifts it from the shelf when both hands are free. The player can walk and look while carrying it. **Shift+E** lifts a closed carton again after placing it.
- [x] **7.7.3 Place on the floor.** The footprint preview shows whether the placement is clear. **E** or **Q** places a carried carton upright on supported floor. Press **E** again to open it. A rejected placement leaves the carton in hand.
- [x] **7.7.4 Open and search.** **E** on a placed carton checks lid clearance and opens the flaps before displaying the stock and spawning nearby top badges. The open carton stays in place and retains each stack's search progress.
- [x] **7.7.5 Keep visibility and saves consistent.** The carton stays visible while held and uses its current room after placement. Game designers can tune the shelf slot, carry offset, placement reach and clearance, and flap settings in the Inspector. The shelf, carry, and open state are available for Phase 9 save work.
- **7.7 verification.** Unity compiled in Edit Mode with zero errors or warnings. Verified the saved shelf connection, closed lid, hidden stock, and 512-badge roster configuration. The lift-to-open route remains for the owner playtest.
- [ ] **7.7.6 Owner playtest.** Lift the carton, carry it through a doorway, attempt a blocked placement, then set it on clear floor and open it. Check flap clearance, all four corner stacks, and progress after leaving and returning. Verify with Frame Debugger that closed cartons render no badge faces and that opening creates at most one real top badge per populated stack.

### 7.8 Carton sizes and shelf density

Use a mix of carton sizes to move badge stock from always-exposed piles onto shelves. Start with these capacities and tune the mix after profiling.

| Carton | Rows × columns × layers | Capacity | Maximum exposed tops | Placement |
| --- | --- | ---: | ---: | --- |
| Small | 2 × 2 × 24 | 96 | 4 | Short shelves and tight spaces |
| Medium | 3 × 3 × 32 | 288 | 9 | Standard shelf bays |
| Large | 4 × 4 × 32 | 512 | 16 | Wide shelves, including the intake carton |
| Deep | 4 × 4 × 64 | 1,024 | 16 | Tall lower shelf bays, pending reachability and profiling |

- [x] **7.8.1 Author shared size profiles.** The four prefabs expose rows, columns, layers, spacing, and physical settings. The Inspector reports capacity and maximum exposed tops. Each size has its own baked shell mesh and all four share the cardboard material.
- [x] **7.8.2 Bake multiple carton sources.** Sources **3, 145, 146, and 147** hold 512, 96, 288, and 1,024 badges respectively. All three production tiers use identical carton assignments. Verified that every roster ID appears once and the special badges remain in their original slots.
- [x] **7.8.3 Keep closed shelves cheap.** Each closed carton uses one shell renderer and one active box collider. Stock meshes are allocated on opening and real tops are pooled near the player. Distant open cartons use the simplified stock mesh while retaining per-column progress.
- [x] **7.8.4 Set shelf density by room.** The original 512 carton stays near spawn. The adjacent intake shelf holds the 96 and 288 cartons, and the lower archive shelf holds the 1,024 carton. Verified shelf footprints before placing the cartons in Edit Mode. Verify carrying access and reachability of the deepest layers during playtesting.
- [ ] **7.8.5 Profile an equal badge count.** Compare the same route and number of badges before and after replacing exposed pile stock with mixed closed cartons. Measure draw calls, CPU and GPU frame times, memory, active faces, and pooled tops with all cartons closed, one open, and several open. Check far and near transitions, the bottom layer of the deepest carton, and shelf, carry, and lid clearance in the owner's playtest. Choose the supported shelf density from those results.

### 7.9 Shelf replacement pass

- [x] Replace 13 legacy piles and exposed crates with shelf stations at their existing room locations. The 13 shelves and 39 prefab-linked cartons are saved in Prototype Room and visible in Edit Mode. Keep the original sources' badge order. The two special shelves are **Current employee issue** and **Executive credentials**. The archive's **Replace Piles With Shelves** setting defaults to enabled and can be turned off for historical profiling.
- [x] Display three independently selectable cartons per supply shelf, with different sizes. Aim at any closed carton and press **E** to lift it. After clearing one, aim at its own shelf board and press **E** for that slot's next batch. The three slots own disjoint slices of the original pile roster. Each opened box only materializes exposed tops near the player.
- [x] Include the current batch offset and column depths in saves. Restore carried and opened cartons. The shelf layout changes the compatibility hash, so pile-layout saves require the legacy layout setting.
- [x] Show stock from the start of the lid animation. The real top badges become pickable after the flaps finish.
- [ ] **Owner playtest.** Check the lid reveal at slow and normal flap speeds, shelf lift and refill, both special badges, the feeder, and saving or continuing across a refill.
- [ ] **Owner playtest multiple cartons.** Open the top carton first, leave cards inside, then lift and open a different size on the same shelf. Verify that each advances independently and that its shelf board only refills its own slot. The three-slot layout changes the checkpoint layout hash.
- **Scene view verification.** All 13 legacy pile objects are disabled in the saved Prototype Room. The shelf tiers are present in Edit Mode and receive their roster slices when the shift starts. The legacy profiling option explicitly reactivates the piles and hides the supply shelves during Play Mode.

### 7.10 Bulk archive shelves and Editor badge locator

- [x] Bake a 10,240-badge bulk storage bank as ten individually liftable 1,024-badge cartons on five two-tier shelves against the back wall of the Basement Archive. Draw stock from the ordinary archive source, preserving badge IDs and special shelves. Keep closed boxes lightweight and let reduced profiling rosters fill partial cartons.
- [x] Add **Crachá Tidy → Developer → Locate Special Badges**. The Editor-only window shows the player and CEO badge's source, batch, row, column, and depth. During a playtest it prefers the live badge or carton location. Use **Select in Hierarchy** to find the object.
- [ ] **Owner playtest.** Lift each bulk carton from a reachable tier and empty a column. Open multiple cartons and profile face counts and frame times. Check the locator with the badges buried, exposed, held, and dropped.
- **7.10 verification.** Edit Mode verified five bulk shelves, ten prefab-linked cartons, and 10,240 badges in their first batches on the million-badge roster. This storage layout changes the checkpoint compatibility hash.
- [ ] **Owner playtest locator tracking.** Open the locator while the player badge is buried, then pick up and drop it. Check that the window updates automatically and selects the live badge in the Hierarchy. The locator compiled in Edit Mode.

### 7.11 Single jumbo carton

- [x] Baked a single **8 × 8 × 160** carton with **10,240 badge slots** and saved it on the low **Jumbo Badge Supply** shelf at the back of Executive Storage. The office keeps its small, medium, large, and deep cartons alongside the jumbo size.
- [x] Assigned a distinct supply slot from ordinary executive stock. Verified the million-badge roster has enough badges to fill the first jumbo carton. Smaller profiling rosters may fill it partially.
- [x] Reused the carton renderer so buried stock uses one atlas-covered mesh and nearby stacks expose at most 64 real tops.
- [ ] **Owner playtest.** Check carry clearance, placement, last-layer reach, and the frame cost of 64 exposed tops. The jumbo slot changes the checkpoint layout hash.

### 7.12 Carton face stability and closing plan

- [x] Remove the combined stock's upper surface beneath real top badges and recess the side strips slightly. Keep the simplified top surface for distant cartons. Designers can tune Stock Surface Clearance in meters.
- [ ] **Owner playtest.** Open the box from the screenshot and orbit it from above and at a shallow angle. Check fresh and partially emptied columns during and after the flap animation. If the stripes persist with the stock renderer hidden in Frame Debugger, inspect the printed canvas and badge-body depth separately.
- **Angle-dependent body color follow-up.** Read-only runtime inspection found that the affected carton badges still had active body renderers and printed faces, with clear rays to their centers. Real carton badges now share an unlit material that reuses the badge atlas. Game designers can override the shared material on Prototype Archive. Recheck the cardboard-colored faces from the same camera angles.
- [x] **Close an open carton.** Aim at the shell and use **Shift+E**. The flaps reverse while the stock remains visible. Loose badges and blocked lid clearance prevent closing. A carton closed on the feeder pad stays paused until the reader resumes it.
- [x] **Lift and reopen.** Use **Shift+E** on a closed floor carton with empty hands, **E** or **Q** to place it, and **E** to reopen it. Closing releases the stock mesh and returns exposed tops to the pool. The Inspector exposes Flap Close Duration in seconds.
- [x] **Persist partly cleared closed cartons.** Store stack depths independently of lid state and restore them before materializing any tops. Save whether the feeder was suspended for that carton.
- [ ] **Owner playtest.** Remove cards from several stacks, close the carton, lift it, move it, and reopen it. Check clearance and loose badge rejection, save and Continue while closed and carried, and verify a carton closed at the feeder stays shut until resumed.

## 8. Skill tree

Use Office Credits earned on badge returns to unlock permanent skills during the run. Keep the three-card hand, manual reader, and baseline search available from the start. The exit and museum remain reachable without unlocking skills.

- [x] **8.0 Plan Handling and Returns.** Start with **Handling** and **Returns**. Handling expands the hand, then unlocks the desk sweeper for exposed badges within reach. Players can start either branch. Deeper nodes require earlier nodes in their branch.
  - **Baseline return.** Press **E** at the return reader to scan one active badge. Each eligible badge pays one Office Credit once.
  - **Handling.** Larger Hand has seven ranks. Each adds one slot, increasing capacity from three to ten. Desk Sweeper starts at rank 0 and can reach rank 10 after unlocking Larger Hand rank 1. By default, each rank adds one badge per **G** press. At rank 10, **G can sweep up to 10 badges per press** when at least 10 hand slots are free (requires Larger Hand rank 7); fewer free slots limit the amount. When aimed at an open drawer or box, G takes a random sample of its reachable tops. Each press samples the initial exposed badges once, so a replacement from the same column waits until the next sweep. Floor and desk sweeps use the horizontal angle, reach, and sightline checks.
  - **Returns 1 — Batch Scan.** Press **Shift+E** at a normal return reader to scan eligible employee badges in hand. **E** still scans just the active badge. Protected badges stay in hand.
  - **Returns 2 — Carton Auto Feeder.** Requires Batch Scan. Put a carton on the pad beside the dedicated reader in the Open Office. When unlocked, the feeder opens a closed carton if there is lid clearance, then scans one eligible exposed badge directly from the carton per interval. **E** at the feeder pauses or resumes scanning. The default interval is one second. Protected badges remain in their columns and can be retrieved manually.
- [x] **8.1 Define the progression data.** Spendable credits, lifetime returns, and unlocked skill IDs are tracked separately. The Inspector exposes the node costs, hand capacity bonus, sweep reach and angle, feeder position, dock position and reach, and scan interval. Unlocking checks prerequisites and deducts credits once.
- [x] **8.2 Build the skill tree screen.** **Esc → Skill Tree** shows both branches, costs, effects, and locked or unlocked states. **Esc** returns to Options and then gameplay.
- [x] **8.3 Implement node effects.** Sweep uses the existing pickup path. Batch and carton scanning share the same return rules and award one credit per accepted badge. The feeder advances only the accepted carton's column and leaves protected badges accessible.
- [ ] **8.4 Tune and verify progression.** In the owner's playtest, confirm the first unlock is attainable through ordinary returns, each branch helps a distinct part of the loop, and every special badge remains recoverable. Check insufficient credits, missing prerequisites, and repeat unlock attempts. Leave save/load implementation for Phase 9.
- [ ] **Owner playtest skill cheat.** In Play Mode, use **Crachá Tidy → Developer → Skill Tree Cheats → Unlock All Skills**. Verify max ranks, unchanged credits, and paused checkpoint writes. Restart the shift to exit the cheat session.
- [ ] **Completion check.** Credits unlock skills through the tree, prerequisites apply consistently, and the baseline route remains finishable.
- **Phase 8 verification.** Unity compiled with zero errors or warnings in Edit Mode. Verified clear floor and space for the feeder and pad in the Open Office. Owner playtesting is pending. Check a mixed hand at the batch reader, a partly emptied carton on the feeder pad, pause and resume, and player or CEO badges at the head of a column.

### Drawer grid follow-up

- [x] **Lay out independent stacks.** Drawers now distribute their existing roster IDs across a default **2 rows × 3 columns**. Designers can edit the grid and pitch in the Inspector. Each stack has one pickable top and shared mesh art for the stock underneath. Picking a top advances only its stack. Closing a drawer preserves every stack's order and returns idle tops to the pool.
- [ ] **Owner playtest.** Open a full drawer and check six separate tops. Pick from two stacks, close and reopen the drawer, and check that both stacks retain progress. At Desk Sweeper rank 10 and Larger Hand rank 7, empty your hand and press **G** while at least ten exposed badges are in reach; confirm up to ten enter your hand. Also verify lower ranks sweep one additional badge per rank and free hand space caps each sweep. At rank 2 or higher, aim at an open carton and then an open drawer; check that each sweep takes distinct tops and leaves another layer in each affected stack.
- **Floor carton sweep.** Aim at the carton rim or opening, or stand in front of an open, visible carton and press **G**. Check this from standing height. The sweep uses the carton's registered tops and measures reach from the player's body for containers. Pressing **G** before unlocking Desk Sweeper now shows a locked-skill message.

## 9. Save and load — final phase

- [x] **9.1 Define the save format.** Added version 1 checkpoint data and paths for the primary, backup, and temporary files. The schema covers the player and ordered hand, badge ownership and overrides, drawers, piles, cartons, Office Credits, skill ranks, doors, and museum progress. Unity compiled with zero errors or warnings in Edit Mode.
- [x] **9.1 Editor save tools.** Open **Crachá Tidy → Save Tools** for **Delete All Saves**. It requires confirmation and is enabled in Edit Mode when checkpoint files exist.
- [ ] **9.1 Owner check.** Open Save Tools and check the displayed folder and empty state. After Phase 9.2 can write saves, verify Cancel keeps all files and Delete All Saves removes the primary, backup, and temporary files.
- [x] **9.2 Implement writes and restoration.** The game saves at character confirmation, every 30 seconds by default, on quit, and from **Esc → Save Checkpoint**. **Continue** validates the primary checkpoint and tries the previous backup if the primary is unavailable or invalid. Restore uses the shipped roster and saved badge ownership, with pooled source objects rebuilt from the checkpoint. The Inspector exposes the autosave interval.
- [ ] **9.3 Verify complete round trips.** Reload during searching, carrying, after purchases, after collecting each special badge, and after each ending or reward. Compare IDs and balances, and confirm returned badges cannot pay twice. Check an interrupted write.
- [ ] **Completion check.** A player can quit and resume at each major milestone with the same progress and no lost or duplicated badges.
- **Phase 9 verification.** Unity compiled with zero errors or warnings in Edit Mode. An Edit Mode JSON check round-tripped hand IDs, a skill rank, and a carried carton state. The owner will verify runtime capture, restoration, backup recovery, save deletion, and quit-to-Continue in Play Mode or a standalone build.

### Phase 9 save layout

- [x] Keep the shipped roster read-only. Save its version and content hash, profile and portrait recipe, and the affected employee overrides with their reserve numbers. Restore the saved fields.
- [x] Store returned IDs as a compact sparse list or bitset. Save container changes and loose cards separately from their shipped placements. Record the ordered hand and active index, player pose, credits, skill ranks, and door and museum flags.
- [x] Flush the temporary checkpoint before replacing the primary and retaining a backup. Validate roster compatibility and badge ownership before restoring the scene. Keep the known-good backup after recovering it.

## GD improvements — badge access reveals

- [x] **Step 1.1–1.4.** Implemented exit and executive reader feedback, sliding door reveals, and silent restoration of unlocked doors on Continue. The shift completion banner appears after crossing the exit. Edit Mode compilation passed with zero errors and warnings.
- [ ] **Step 1.5 owner playtest.** Check both readers with correct and incorrect badges, listen for the latch while looking away, walk through the exit, and verify that Continue restores the doors without replaying the reveal. See [GD improvments](GD%20improvments.md).

- [x] **GD Step 2.1–2.5.** Optional shelf batch receipts, CLEARED stamps restored from saved returns, and distinct IDs for each restock. Unity compiled in Edit Mode with zero errors and warnings.
- [ ] **GD Step 2.6 owner playtest.** Finish and reload a shelf batch, verify the receipt plays once, then restock and complete the next batch. Verify that late returns from the earlier batch never clear the current one.
- [ ] **GD Step 1.5 owner test setup.** Start a New Shift in Unity Editor and check for both special badges on the floor ahead of spawn. Disable Special Badges At Spawn on the Archive to continue a checkpoint from the normal layout.
- [x] **GD Step 1 audio fix.** Unassigned Unity audio references now use generated fallbacks. Playback checks for a valid clip so a missing sound cannot interrupt the door animation. Edit Mode compilation passed with zero errors and warnings. Recheck the exit and executive reader sounds in the owner playtest.

- [x] **GD Step 3.1–3.6.** Added empty-container feedback, empty carton return to its shelf slot, drawer closing motion, optional notes, a minimum CLEARED display time, and saved CHECKED markers. The default marker key is M. Edit Mode compilation passed with zero errors and warnings.
- [ ] **GD Step 3.7 owner playtest.** Empty the small carton and first drawer, check their notes and sounds, and place the closed empty carton back in its bay. Toggle CHECKED and verify it survives Continue and clears on restock. Check that the CLEARED stamp remains visible for its configured delay.
- [ ] **GD Step 3 design review.** Review the current container finish and shelf feedback with the owner before expanding it. Decide which parts help the badge search and which should change or be removed.
