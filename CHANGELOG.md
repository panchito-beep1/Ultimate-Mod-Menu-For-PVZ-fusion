# Changelog

## 2.2.0 - 2026-12-11

### Bug fixes

- **Bug #003 - Parallel Universe mouse/hotkey spawns used normal-board APIs.** Plant and zombie G/H-style mouse hotkeys now route to the installed `Il2CppNewPVZ` board and entity APIs while in Parallel Universe.
- **Bug #004 - Parallel Universe tile spawning could report success despite invalid/out-of-bounds grid state.** Plant placement now clamps to board dimensions, verifies the actual grid tile, and reports placement-rule/API rejection clearly.
- **Bug #005 - Heal All Plants and huge-health actions did not operate on Parallel Universe plants.** Those actions now address `Il2CppNewPVZ.PlantEntity` health components before falling back to normal-board plants.

### Improvements

- Added exactly one dedicated **Parallel Universe** tab. The previous embedded Parallel Universe controls were removed from Board & Odyssey, and normal-board cheats are not mixed into the mode-specific tab.
- Added Parallel Universe status, sun/card, plant/zombie power controls, explicit tile and mouse spawns, zombie counts, board cleanup, wave, and victory actions.
- Kept normal-board and Separate Universe support in their existing tabs; unsupported operations are not claimed as working in Parallel Universe.

### Verification

- Release build is compiled against the supplied PVZ Fusion 4.2/MelonLoader and `Il2CppNewPVZ` assemblies.
- Live in-game interaction remains unverified until the game is launched and tested in Parallel Universe.

## 2.1.0 - 2026-12-11

Bug IDs below are release-ledger identifiers, not GitHub issue numbers. The repository had no submitted issues to map to these fixes.

### Bug fixes

- **Bug #001 - Plant and zombie previews could stay blank after startup.** Sprite types whose resources were unavailable during the first cache pass are now retried every 10 seconds after the initial pass completes.
- **Bug #002 - Even multi-place sizes produced a smaller pattern.** Sizes 2, 4, 6, and 8 now create the requested count of rows and columns. Even footprints extend from the selected tile toward the upper-left because an even footprint has no single center tile.

### Compatibility and features

- Plant spawner choices are enumerated from the installed game's non-sentinel `PlantType` values rather than a hard-coded list. Actual spawning can still be restricted by game mode and placement rules.
- Synchronized the repository source with the newer local version, including parallel-universe tools and sprite texture-cache cleanup on scene changes.

### Verification

- Release build compiled against the PVZ Fusion/MelonLoader libraries in the supplied game folder.
- In-game runtime behavior was not verified in this environment.
