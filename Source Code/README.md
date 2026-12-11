# PVZ Fusion - Ultimate Mod Menu

A MelonLoader mod menu for the singleplayer game **Plants vs. Zombies Fusion**
(`PlantsVsZombiesRH.exe`). Built with MelonLoader, Harmony, Dear ImGui
(ImGui.NET) and Vortice.Direct3D11.

Version: **2.2.0**

---

## What's new in 2.2.0

* Exactly one dedicated **Parallel Universe** tab separates mode-specific controls from the normal-board tabs.
* Parallel Universe plant and zombie mouse/hotkey paths use `Il2CppNewPVZ` APIs.
* Plant spawning clamps to the detected board size, validates the grid tile, and reports placement/API rejection clearly.
* Heal All Plants and huge-health actions now operate on Parallel Universe plant health components.
* Live runtime verification is still required for final confirmation of spawning and cheat behavior.

## What's new in 2.1.0

* Failed sprite lookups are retried after the initial cache pass, allowing previews to appear when game resources load later.
* Multi-place pattern sizes 2, 4, 6, and 8 now produce the requested number of rows or columns.
* Plant lists are built from the installed game's `PlantType` enum rather than a hard-coded list. Actual spawning remains subject to game mode and placement rules.
* This release syncs the repository with the newer local source, including parallel-universe tools and texture-cache cleanup on scene changes.

See the repository's [CHANGELOG.md](../CHANGELOG.md) for bug IDs. These are release-note identifiers, not GitHub issue numbers.

---

## What's new in 2.0

* **Insane Fire Rate Bypass** - directly invokes `Shooter.Shoot1()` on every
  shooter plant, completely bypassing the game's animation-event / burst-fire
  rate limiter. Configurable volleys per second (up to 1000/s per plant),
  optional `Shoot2()`, sound suppression, and a per-frame safety cap.
* **Sprite previews** in the plant and zombie spawners. Sprites are read from
  the game's `ResourcesManager` on the Unity main thread, cached as native
  texture pointers + UV rects, and bound as D3D11 shader resource views on the
  render thread.
* Many new cheats and bypasses: economy (including automatic money rain),
  plants, zombies, board limits, waves, tools, unlocks, Odyssey, doom-shroom,
  and more.
* NEW **Search & Spawn** tab: one search box searches every plant and zombie
  by name, shows real sprite previews, and spawns any result instantly, with
  quick actions (spawn all plant/zombie types, random spawns, kill or
  mind-control a selected type, doom all rows, heal/upgrade all, instant win).
* Rebranded UI and assembly metadata, **Crimson Red is the default theme**,
  opacity/font scaling, and fully rebindable hotkeys.
* Credits: **deepseek**.

---

## Requirements

* Plants vs. Zombies Fusion (`PlantsVsZombiesRH.exe`)
* .NET 6.0 Desktop Runtime (x64)
* MelonLoader v0.7.x (x64) installed on the game executable

---

## Build & auto-deploy

The project's MSBuild target `DeployMod` runs after every build and copies the
mod DLL to `<GameDir>\Mods` and all dependencies to `<GameDir>\UserLibs`.

### One command (recommended)

```powershell
./build-and-deploy.ps1 -GameDir "C:\Path\To\PVZ fusion"
```

If `-GameDir` is omitted, the script uses the `GameDir` MSBuild property, which
defaults to `C:\Users\User\Downloads\PVZ fusion`.

### Plain dotnet

```powershell
dotnet build -c Release -p:GameDir="C:\Path\To\PVZ fusion"
```

If the game is currently running it locks `Mods\UltimateModMenu.dll`. You can
still compile without deploying, then close the game and run the deploy step:

```powershell
dotnet build -c Release -p:SkipDeploy=true
```

Output: `bin\Release\net6.0\UltimateModMenu.dll`

---

## Project layout

| File | Purpose |
| --- | --- |
| `Plugin.cs` | MelonLoader entry point; loads cimgui, config, patches, overlay. |
| `ModState.cs` | All toggles, multipliers, keybinds, config persistence. |
| `GameCheats.cs` | Harmony patches + main-thread game manipulation, fire-rate bypass. |
| `ModMenuUI.cs` | ImGui tabs, spawner lists, sprite previews, keybind UI. |
| `D3D11ImGuiOverlay.cs` | D3D11 + ImGui renderer, texture registry, input hook. |
| `SpriteCache.cs` | Main-thread sprite extraction and thread-safe cache. |
| `MultiPlacePattern.cs` | Multi-place pattern options. |
| `Properties/AssemblyInfo.cs` | MelonLoader metadata and assembly version. |
| `PVZFusionModMenu.csproj` | Build + auto-deploy configuration. |

---

## How the fire-rate bypass works

`Shooter.Shoot1()` calls `CreateBullet.SetBullet(...)` directly, so it spawns a
real, fully functional bullet without going through the plant's animation
event or burst-fire cooldown. Each frame the mod accumulates
`deltaTime * FireRateShotsPerSecond` volleys and calls `Shoot1()` that many
times on every plant that casts to `Shooter`. This makes the rate independent
of the normal attack interval and the animation state machine.

`GameAPP.PlaySound(int, float, float)` is patched with a Harmony prefix that
returns `false` while the rapid-fire loop is running, so the extra bullets do
not produce a wall of sound.

---

## How sprite previews work

1. `SpriteCache.Tick()` runs on the Unity main thread (from
   `GameCheats.OnUnityUpdate`) and reads `ResourcesManager.plantPreviews`,
   `ResourcesManager.plantPrefabs`, `ResourcesManager.zombieSprites` and
   `ResourcesManager.zombiePrefabs`.
2. For each plant/zombie type it finds a `Sprite`, reads
   `Sprite.texture.GetNativeTexturePtr()`, `Sprite.textureRect` and
   `Sprite.rect`, and stores a plain-data record (native pointer + UVs +
   aspect).
3. The ImGui renderer lazily creates an `ID3D11ShaderResourceView` for each
   native texture pointer and binds it when drawing `ImGui.Image`.
4. Extraction is throttled (a slice every other frame, retried every 10s for
   types whose resources are not loaded yet), so it does not hitch the game.

If a sprite appears upside-down, enable **Flip Sprite Vertically** in
**Settings & Keybinds**.

---

## Notes

* Singleplayer only. Back up your save before using unlock/save cheats.
* Settings are stored in `<GameFolder>\UserData\PVZFusionModMenu.json`.
* Delete `<GameFolder>\Mods\PVZFusionModMenu.dll` if upgrading from the old
  build, otherwise MelonLoader will load two menus.
