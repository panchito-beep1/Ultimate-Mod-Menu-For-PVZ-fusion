# Ultimate Mod Menu

A mod menu for **PVZ Fusion**, built with MelonLoader and ImGui.

Current release: **2.2.0** for PVZ Fusion 4.2 (single-player).

![In-game screenshot](https://github.com/user-attachments/assets/8b664a37-c784-48f9-b750-b5fe99f58f8a)

---

## 2.2.0 updates

- Added one dedicated **Parallel Universe** tab for mode-specific plant/zombie spawns, economy, entity powers, cleanup, waves, and victory actions.
- Parallel Universe mouse and hotkey spawns now use `Il2CppNewPVZ` board APIs instead of normal-board spawners.
- Tile spawning validates board dimensions and grid tiles, and reports placement rejection instead of only showing a generic success message.
- Heal and huge-health actions now support Parallel Universe plant entities; normal and Separate Universe behavior remains separated.
- Preserved the 2.1.0 bug fixes for sprite preview retry and even-sized multi-place patterns.

### Parallel Universe Notice

I genuinely don't know why, but Parallel Universe is weird. I don't recommend mixing non-Parallel Universe cheats with Parallel Universe cheats since it is really buggy. This update contains some Parallel Universe-specific cheats, but I have detected 2 errors: mouse spawn doesn't work, and no delay on plants also does not work; this will be fixed; don't worry.

## 2.1.0 updates

- Failed sprite lookups are retried after the first cache pass when game resources are not ready.
- Multi-place patterns now honor even sizes (2, 4, 6, and 8) instead of silently shrinking them.
- The plant spawner discovers non-sentinel plant values from the installed game's `PlantType` enum. Spawn success still depends on the active game mode and placement rules.
- This release syncs the repository with the newer local source, including parallel-universe tools and scene-transition texture-cache cleanup.

See [CHANGELOG.md](CHANGELOG.md) for the numbered bug-fix ledger. `Bug #NNN` is a release-note ID, not a GitHub issue number.

---

## Installation

1. **Install MelonLoader** on `PlantsVsZombiesRH.exe` using the MelonLoader Installer. Select the **x64** game executable when prompted.

2. **Launch the game once.** Run `PlantsVsZombiesRH.exe` and wait for MelonLoader to generate the Il2Cpp assemblies. This takes **1–3 minutes** on the first launch. When the game reaches the main menu, close it.

3. **Extract the release zip** into your PVZ Fusion game folder — the folder containing `PlantsVsZombiesRH.exe` — so that the `Mods` and `UserLibs` folders merge. Click **Yes** to merge.

After extraction you should have:
   <GameFolder>\Mods\UltimateModMenu.dll
  <GameFolder>\UserLibs\ImGui.NET.dll
  <GameFolder>\UserLibs\cimgui.dll
  <GameFolder>\UserLibs\Vortice.*.dll
  <GameFolder>\UserLibs\SharpGen.Runtime.dll


> **Important:** If you used an older build, delete `<GameFolder>\Mods\PVZFusionModMenu.dll` so MelonLoader doesn’t load two copies of the menu.

4. **Launch the game.** The menu appears automatically. Press **INSERT** or **F1** to show/hide it.

---

## Usage

- **INSERT** or **F1** — toggle the menu.
- Open **Settings & Keybinds** in the menu to rebind keys, reload the sprite cache, and flip sprites if needed.
- Plant and zombie spawner lists are populated from the installed game's enums; some entries may be unavailable in a particular mode.

Settings are stored in `<GameFolder>\UserData\PVZFusionModMenu.json`.

---

## Troubleshooting

| Symptom        |         Fix |
|---|---|
| Menu does not appear | Check `MelonLoader\Latest.log` for `Ultimate Mod Menu`. Confirm `UserLibs` contains `ImGui.NET.dll` and `cimgui.dll`. |
| Game crashes on launch | Make sure the **.NET 6 x64 runtime** is installed, and that no old `PVZFusionModMenu.dll` remains in `Mods`. |
| Sprites show as blank | Enter a level once so the game’s `ResourcesManager` loads, then click **Reload Sprite Cache** in *Settings & Keybinds*. |
| Sprites are upside-down | Enable **Flip Sprite Vertically** in *Settings & Keybinds*. |

---

## Bug Reports

Bug reports are very welcome — they genuinely help. To make them actionable, please:

- **Search existing issues first** to avoid duplicates.
- **Open one issue per bug.**
- **Include steps to reproduce.** Reports without reproduction steps may be deprioritized.
- **Describe expected vs. actual behavior** — not just “it crashed.”
- **Attach logs** (crash report, `MelonLoader\Latest.log`, etc.), plus your game/mod loader version and OS.
- **Test with only this mod enabled** if possible, and list any other mods you had installed. This helps rule out conflicts.
- **Be specific** about what you did leading up to the issue.

---

## Contributing

Contributions are welcome. Please open an issue to discuss significant changes before submitting a pull request.

By contributing, you agree that your contributions are licensed under the same MIT License as this project.

---

## AI Disclosure

I will be truthful about this: this project does indeed contain **AI-generated code, specifically code generated with DeepSeek**. I do not claim this project as fully handmade, and I disclose this openly so others can evaluate, use, and contribute to it with full context.

If you reuse this project’s source code, I would appreciate it if you would disclose that AI-assisted code was used. This is a polite request, not an additional condition of the license.

---

## License

Released under the **MIT License**. See [LICENSE](LICENSE) for the full terms. You’re welcome to use, modify, and distribute the source code under that license, including in your own projects.
