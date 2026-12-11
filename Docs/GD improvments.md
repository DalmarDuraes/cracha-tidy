# GD improvments

## Step 1 — Give the badge discovery a payoff

The player recognizes their own badge by inspecting its name, portrait, and job title. Both special badges use the normal pickup feedback. The reveal begins at the appropriate reader.

- [x] **1.1 Exit reader.** On accepting the player's badge, display **Identity confirmed**, play an acceptance chime, then release the lock audibly and open the door visibly. Keep movement and camera control available. Walking through the doorway finishes the run.
- [x] **1.2 Wrong badge.** Show **Your badge required** at the exit and **Executive badge required** at the secret reader. Play a short denial tone and leave the badge in hand.
- [x] **1.3 CEO reader.** On accepting the CEO badge, show **Executive access granted**. Follow a quieter confirmation tone with a latch sound at the concealed door and reveal the existing museum as it opens. Let the player enter at their own pace.
- [x] **1.4 Integration.** Reuse the badge validation, reader interactions, doors, and save state. Expose messages, sound clips, volume, and door opening duration to designers. Play each reveal once per unlock and restore the unlocked state on Continue.
- [ ] **1.5 Owner playtest.** Try a wrong badge at each reader, then the correct one. Scan while looking away and check that the sound helps locate the opening. Continue after each unlock and check that the door remains open without replaying the cue.

Edit Mode compilation passed with zero errors and warnings. The reader messages use the existing interaction HUD. Door timing, sound placement, doorway crossing, and Continue behavior are pending owner playtesting.

For the Step 1 owner playtest, a New Shift in Unity Editor places the player and CEO badges on the floor ahead of spawn. The Archive Inspector setting **Special Badges At Spawn** controls this layout. Turn it off before continuing a checkpoint made with the normal badge placement.

## Step 2 — Keep optional shelf returns visible and saved

Finding the player's badge is the main goal. Returning a full batch is optional. A **CLEARED** stamp records completed returns for a particular shelf bay and its current batch. A bay can still be searched or revisited while a batch is incomplete.

- [x] **2.1 Define completion.** Associate each batch with the stable bay ID and a saved batch generation. Use the roster IDs assigned to that batch to determine completion. Count successful returns from the manual reader, Batch Scan, and Auto Feeder. A badge in hand, dropped, or moved to a different location still belongs to its original batch. Exclude special badges that the return readers cannot accept from the required return count.
- [x] **2.2 Show the cleared state.** On the final qualifying return, add a small **CLEARED** stamp to the bay and show a short receipt such as **24 badges returned · Intake batch cleared**. Show feedback once per batch, including when the auto feeder completes it while the player is away from the reader.
- [x] **2.3 Persist the result.** Use the stable shelf source ID and saved carton offset as the batch ID. Derive the stamp from the same checkpoint's returned badge set. A batch that was already complete at load restores silently, and a prior batch only completes if its own outstanding badges are returned.
- [x] **2.4 Handle restocking.** Keep the stamp visible until the next batch is physically in place. Then increment the generation, bind the new roster IDs, and clear the stamp. The next batch earns its own receipt once. A fixed bay keeps its stamp for the rest of the run.
- [x] **2.5 Expose designer settings.** Make participation, bay display name, stamp presentation, and receipt duration editable. Prototype on one bay before enabling it elsewhere.
- [ ] **2.6 Owner playtest.** Drop the last badge and check that the stamp waits for a successful return. Complete batches through all three return paths. Save and reload before and after completion. Restock, then verify that the new batch can complete independently and old returns cannot advance it.

Edit Mode compilation passed with zero errors and warnings. The cleared stamp uses one world-space label per completed bay. Owner playtesting is pending.

## Step 3 — Make cartons, drawers, and shelf bays feel finished

**Design review needed.** The current implementation does not feel good enough. Revisit whether the empty-container cues, notes, CHECKED markers, and shelf delay make the badge search more satisfying. Decide what to keep, revise, or remove before expanding the feature.

Reaching the bottom should feel like progress in the search. Use the physical empty state, a sound, and occasional discoveries to make that moment satisfying.

- [x] **3.1 Prototype one small carton first.** When its last badge leaves the stock, expose the bare cardboard bottom and play a soft paper flick. Use the existing flap motion and add a crisp snap when the lid shuts. Let the player carry the empty carton back to a compatible vacant shelf slot. Keep the carton empty when placed back or reopened.
- [x] **3.2 Give the drawer a distinct finish.** Reveal the drawer liner as the last stack disappears. Add a rail glide and latch click to the normal closing motion. Reopen the drawer to show the same empty liner.
- [x] **3.3 Add occasional discoveries at the bottom.** Place a designer-authored shipping note inside selected cartons or a handwritten memo under selected drawer stacks. Keep the text short. Reveal it when the stock is gone and show it again after reopening or continuing. Use shared materials for the notes and keep buried badges represented by the existing stock system.
- [x] **3.4 Give empty shelf space time to register.** For a participating bay, leave the cleared batch and its stamp visible before the next restock. Use a designer-tunable minimum display time before the player can request a restock. Reuse the batch identity and receipt rules above. An empty carton can be closed and put away while the batch still has badges awaiting return.
- [x] **3.5 Let the player mark a search.** Aim at a carton or drawer and press **M** to toggle its **CHECKED** marker. The player can mark a partially searched or still-full container. Save the marker by container instance, carry it with a moved carton, and reset it when that source is restocked with a new batch. Label the action so it is distinct from the automatic **CLEARED** stamp earned through returns.
- [x] **3.6 Expose designer settings.** Expose finish clips and volume, optional note placement and text, checked marker presentation, and the minimum cleared display time. Route manual pickup, G sweep, and Auto Feeder through the same empty-state transition so the cue fires once when stock reaches zero. Restore existing empty and checked states silently on Continue.
- [ ] **3.7 Owner playtest.** Take the last badge from a carton and a drawer, close and reopen both, return the carton to a shelf, and Continue. Check that the notes stay readable and the sounds do not replay on reload. Mark and unmark a partly full carton, move it, and check that the marker follows it. Watch a cleared shelf restock and check that the new batch starts without the prior stamp or marker.

Edit Mode compilation passed with zero errors and warnings. The small carton and first drawer have sample notes. The shelf delay defaults to two seconds. Labels share TextMesh Pro materials and cast no shadows. Owner playtesting and any visual tuning are pending.
