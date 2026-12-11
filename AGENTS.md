# Where’s My ID Badge

Before changing game art, room layouts, models, textures, materials, shaders, lighting, effects, or badge visuals, read [Art Performance Guide](Docs/Art%20Performance%20Guide.md). Use its constraints when planning the change and review the affected art against the guide before finishing.

Keep [Development Checklist](Docs/Development%20Checklist.md) current as phases and substeps are implemented. Record what was verified and any remaining manual or profiling checks.

Leave Unity Editor playtesting to the user. Verify compilation in Edit Mode and record manual checks in the development checklist.

Always expose gameplay tuning values to game designers through the Unity Inspector or an editable settings asset. Include clear labels, units, defaults, and valid ranges where applicable.

Whenever you add, rename, remove, or change a Crachá Tidy Editor menu command, update the [Editor Menu Guide](Docs/Cracha%20Tidy%20Editor%20Menu.md) in the same change.

Keep Unity's baked occlusion culling disabled on the gameplay camera, including in profiling runs, unless the user requests otherwise.

## Codex model delegation

Use GPT-6.2 Sol (`gpt-6.2-sol`) as the main model. When a task has a straightforward, independent subtask substantial enough to benefit from delegation, explicitly spawn a GPT-6 Luna subagent with `model: gpt-6-luna` and `reasoning_effort: high`. Good candidates include locating related code, summarizing logs, and checking documentation. Keep quick lookups, tightly coupled edits, integration, and final verification with the main agent. If Luna is unavailable, complete the work in the main chat.
