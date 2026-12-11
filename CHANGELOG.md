# Changelog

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
