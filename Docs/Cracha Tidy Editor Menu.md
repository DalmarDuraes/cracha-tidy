# Crachá Tidy menu

Open **Crachá Tidy** in the Unity Editor menu bar. Finish any playtest before running an authoring command.

- **Bake Office Occlusion** marks or creates the office view volume and bakes visibility for fixed walls in Prototype Room. This writes the bake data. It does not turn on the camera's occlusion option.
- **Bake Packed Badge Carton** rebuilds the small, medium, large, and deep carton prefab meshes from their Inspector dimensions. Use it after changing a carton profile. Save Prototype Room before rebaking its roster assignments.
- **Bake Production Badge Rosters** rebuilds the 10,000-, 100,000-, and 1,000,000-badge assets and verifies that every ID has one source. Use it after changes to roster generation or authored carton capacities. A changed roster can make an existing save incompatible.
- **Bake Prototype Roster** rebuilds the 500-badge fallback data. Use it for early-scale work or when changing the fallback name, portrait, or placement rules.
- **Build Phase 5 Profile Player** builds a Windows development player at `Builds/Phase5/WhereIsMyIdBadge.exe`. The Phase 5 route measures the historical pile layout. Use the archive's legacy layout option for that comparison.
- **Mark Fixed Occlusion Walls** updates the static occlusion flags on permanent walls. Run it before rebaking if wall geometry changes. Movable doors and cartons should never occlude at bake time.
- **Open Prototype Room** opens the main scene and applies missing prototype setup. This command may save generated scene or asset changes.
- **Place Supply Shelves In Scene** creates the supply shelves and their prefab-linked cartons in a saved Prototype Room. Running it again leaves an existing shelf setup in place.
- **Bake Bulk Archive Shelves** places five archive shelves with ten deep cartons. It checks scene clearance and saves Prototype Room. The default production roster supplies 10,240 badges in their first batches.
- **Place Jumbo Badge Carton** bakes the single 10,240-badge prefab and places it on the Jumbo Badge Supply shelf in Executive Storage. It checks clearance and saves Prototype Room.
- **Developer → Locate Special Badges** opens an Editor-only locator for the player and CEO badges. During Play Mode it refreshes automatically and **Select in Hierarchy** selects the actual held or dropped badge. For a buried badge it selects the source carton. In Edit Mode it shows starting locations.
- **Developer → Skill Tree Cheats** opens an Editor-only window. In Play Mode, **Unlock All Skills** sets every node to its maximum rank without spending credits. Saving pauses for that Play Mode session, so existing saves are preserved.
- **Save Tools** shows the local checkpoint folder. **Delete All Saves** removes the primary, backup, and temporary game saves after confirmation in Edit Mode.
