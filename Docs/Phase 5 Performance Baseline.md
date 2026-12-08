# Where’s My ID Badge — Phase 5 baseline

## Build and route

Unity 6.3.14f1, Windows development player, Direct3D 11, 1920 × 1080, 120 FPS cap, and VSync off. Test machine: AMD Ryzen 7 5800X and NVIDIA GeForce RTX 3060 Ti. The camera follows a scripted route through the office while the script reveals layers and returns ordinary badges. It records CPU and GPU timings, managed allocations, used memory, and detailed badge faces. This is a repeatable diagnostic route, with manual pickup and art checks separate.

Use **Crachá Tidy → Bake Office Occlusion** after moving fixed occluders, then **Crachá Tidy → Build Phase 5 Profile Player**. The profiling build is generated in `Builds/Phase5`. To reproduce the one-million run, launch the actual game window with:

```powershell
& '.\Builds\Phase5\WhereIsMyIdBadge.exe' -screen-width 1920 -screen-height 1080 -screen-fullscreen 0 -force-d3d11 -badgePhase5Profile Builds/Phase5/profile.txt 600
```

Use `-badgeRosterSize 10000` or `-badgeRosterSize 100000` for the smaller data tiers. Add `-badgeNoOcclusion` to disable camera occlusion while leaving the room visibility system active. Hidden runs that report zero draw calls and no GPU timings are invalid for comparing FPS.

## Rendered measurements

| Roster | Camera occlusion | Duration | Frame p95 | CPU p95 | GPU p95 | Peak Unity used memory |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| 10,000 | Baked | 20 s | 8.69 ms | 8.69 ms | 3.38 ms | 233.7 MB |
| 100,000 | Baked | 20 s | 8.67 ms | 8.67 ms | 3.28 ms | 236.4 MB |
| 1,000,000 | Off, room visibility on | 40 s | 8.68 ms | 8.68 ms | 3.15 ms | 266.5 MB |
| 1,000,000 | Baked | 600 s | 8.68 ms | 8.68 ms | 3.12 ms | 270.0 MB |
| 1,000,000 | Baked, both open-box rooms | 70 s | 8.68 ms | 8.68 ms | 3.02 ms | 268.1 MB |

The ten-minute run measured 71,068 frames after warmup, returned 1,396 badges, and peaked 7.42 MB above its first measured Unity memory sample. It rendered at most five detailed faces along that route. The 8.68 ms p95 passed the 16.7 ms target on this test machine. The 40-second run is not the same duration as the baked run, and both are capped at 120 FPS, so this comparison does not establish an FPS win from baked occlusion. The final 70-second build used the fixed-size return bitset, crossed both open-box rooms, returned 170 badges, and reached six detailed faces.

These results establish a baseline on this machine. Neither the initial recorder nor the follow-up isolated pile-only draw calls in the main color pass. Use Frame Debugger for that budget. Minimum-spec hardware, the peak interactable count with manual drops, frame-by-frame doorway and crate visuals, and the optional GPU occlusion comparison remain separate checks.

## Roster integrity

The deterministic bake creates exactly 1,000,000 reachable badge IDs in the full build, including the reserved player and CEO slots. Validation checked one source per ID, the order stored in each source, and unique ordinary name and portrait IDs. A Play Mode check uncovered both special badges with baseline pile actions, opened both doors with the correct card, and verified that returning the same badge ID twice pays only once. The full file is 16,000,596 bytes, with SHA-256 `8a88d98b7a58f037539b6802efac41a5564fcb6efa0f556eaf18cea162df7ae8`. The same bake generated the 10,000- and 100,000-record files for scale checks.
