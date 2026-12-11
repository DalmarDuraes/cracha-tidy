# Where’s My ID Badge — Art Performance Guide

Read this before replacing prototype art or adding rooms, props, textures, shaders, lighting, or effects. Preserve the lightweight representation underneath the finished artwork. The visual goal is a convincing office with large quantities of badges, with stable frame times while the player moves, uncovers a layer, or returns cards.

## What the prototype does today

- **Room visibility.** The prototype has nine searchable rooms plus the museum. The current room and open neighboring rooms remain ready at a crossing. Farther rooms render only through an eligible sightline. Hidden room props and detailed card faces stop rendering. Room geometry, physics, and game state remain resident in the prototype. A held badge stays visible through room transitions.
- **Buried cards.** The roster stores card identities and order. Distant piles draw an opaque mound with a mipmapped card-edge atlas. Closer piles add one combined layer of angled badge shapes. Each drawer stack reuses a prebuilt mesh for its remaining depth, and open boxes draw their lower stock as one mesh. Buried cards have no individual GameObjects, colliders, scripts, materials, or readable faces.
- **Exposed cards.** A real card has one beveled mesh with a slot, one opaque material, and one simple collider. A pool starts with 16 reusable cards and keeps up to 32 spare cards. It reuses cards after returns rather than allocating a new card each time. The spare limit does not cap the number of cards a player can leave on the floor.
- **Packed cartons.** Closed cartons use one shell renderer and one active box collider, with shared assets for each size. Opening allocates one combined stock mesh. Each nearby stack adds one pooled top badge. Buried layers are represented by the height of the atlas-covered stock. At a distance, the mesh represents the tops too, while the carton retains each stack's pickup depth. Keep the carton in the room visibility pass and check the detail transition while approaching or leaving it.
- **Shelf supply.** The default office replaces the legacy pile geometry with 13 shelves, each displaying three independently selectable closed cartons. Future batches stay in roster slices without allocating badge objects. Profile shelf and open-carton draw costs on the same route before adopting a density target.
- **Readable faces.** The active held card, onboarding preview, aimed badge, and visible badges within the Inspector's face detail distance can show their print. The distance defaults to five meters. The 16-face cap is disabled for carton diagnosis. Faces use TextMesh Pro and composited portraits from shared artwork. Profile active face counts and frame time with the cap disabled.
- **Occlusion.** Unity's baked camera occlusion is disabled for gameplay and profiling. The project retains the historical bake for fixed walls. The room visibility filter, badge detail distance, and badge framing checks are temporarily disabled for diagnosis.

## Rules for replacing art

| Area | Keep this when upgrading the art |
| --- | --- |
| Room and doorway layout | Prefer solid dividers and staggered entrances. Update room bounds and portal openings with geometry edits. Check both sides of doorways, the concealed museum door, and long sightlines. |
| Badge body and piles | Keep one shared mesh, one submesh and one opaque shared material for bulk badges. Use atlas UVs and vertex tint for variation. Keep a real lanyard slot and readable branding on the close card. Decorative stock represents quantity and has no independent physics. |
| Texture assets | Mipmap bulk atlases and look for edge shimmer while walking. Avoid per-badge textures, per-instance material copies, and transparency on dense surfaces. Use the scene’s shared logos and portrait layers. |
| Props and collisions | Reuse meshes and materials across room variants. Keep colliders simple and use them where they affect play. Add room props to the visibility pass and keep permanent walls and floors visible across transitions. |
| Lighting and effects | Start with shared lighting and limited shadow casters. Keep bulk cards and proxy stock out of shadow casting. Limit transparent effects and dynamic lights near piles. Measure expensive lighting or shader changes in the busiest room. |
| Pickup and stacking | Preserve the blue pickup indication, yellow active-card outline, readable focus view, and physical hand. Inspect open-box replacement from the side and above for flashing, overlap, and cards appearing out of thin air. |

## How to check an art change

1. Capture a standalone build of the same route before and after the change. Include the fullest pile, multiple open boxes, a doorway looking into more than one room, rapid pickup and return, and ten minutes of continuous cleanup.
2. Record resolution, hardware, quality settings, CPU and GPU frame times, 95th-percentile frame time, draw and SetPass counts, memory growth, and allocations during pickup. Inspect rendering in Frame Debugger and identify which objects account for any added calls.
3. Use the initial targets of 60 FPS at 1080p on the agreed minimum PC, a 95th-percentile frame time of 16.7 ms, at most 20 main-camera color draws for piles in the busiest room, and at most 16 detailed badge faces at once. The 32-interactive-card target needs to be measured with player drops. These are budgets for Phase 5.4, not measurements yet.
4. Check that the scan still reveals every badge in order, the room does not pop when crossing a threshold, a card never disappears from the hand, and the name and portrait can be read on the actual card. If a change exceeds budget, simplify it or record the measured tradeoff in the live checklist before adopting it.

The playable roster now contains one million badges. See the [Phase 5 performance baseline](Phase%205%20Performance%20Baseline.md) for the standalone 1080p runs and the hardware used. The ten-minute route measured 8.68 ms at p95 on the test PC.
