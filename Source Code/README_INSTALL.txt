========================================================
  PVZ FUSION - ULTIMATE MOD MENU  (MelonLoader)
========================================================
Version: 2.2.0
Game:    Plants vs. Zombies Fusion (PlantsVsZombiesRH.exe)
Type:    Singleplayer mod menu / cheat trainer
Loader:  MelonLoader v0.7.x (x64)

--------------------------------------------------------
REQUIREMENTS
--------------------------------------------------------
1. Plants vs. Zombies Fusion (PlantsVsZombiesRH.exe)
2. .NET 6.0 Desktop Runtime (x64) - required by MelonLoader:
   https://dotnet.microsoft.com/en-us/download/dotnet/6.0
3. MelonLoader v0.7.x (x64) installed onto PlantsVsZombiesRH.exe:
   https://github.com/LavaGang/MelonLoader/releases

--------------------------------------------------------
INSTALLATION
--------------------------------------------------------
1. Install MelonLoader onto PlantsVsZombiesRH.exe with the
   MelonLoader Installer (select the x64 game executable).

2. Launch PlantsVsZombiesRH.exe ONCE and wait for MelonLoader
   to generate the Il2Cpp assemblies (1-3 minutes on first
   launch). When the game reaches the main menu, close it.

3. Extract this zip so the "Mods" and "UserLibs" folders merge
   into your PVZ Fusion game folder (the folder that contains
   PlantsVsZombiesRH.exe). Click Yes to merge.

   You should end up with:
     <GameFolder>\Mods\UltimateModMenu.dll
     <GameFolder>\UserLibs\ImGui.NET.dll
     <GameFolder>\UserLibs\cimgui.dll
     <GameFolder>\UserLibs\Vortice.*.dll
     <GameFolder>\UserLibs\SharpGen.Runtime*.dll

   IMPORTANT: If you previously used an older build, delete
   <GameFolder>\Mods\PVZFusionModMenu.dll so MelonLoader does
   not load two copies of the menu.

4. Launch PlantsVsZombiesRH.exe. The menu appears automatically.
   Press INSERT or F1 to show/hide it.

--------------------------------------------------------
DEFAULT HOTKEYS (all rebindable in Settings & Keybinds)
--------------------------------------------------------
INSERT / F1 : Toggle mod menu
G           : Multi-place selected plant pattern at mouse
H           : Spawn selected zombie at mouse
K           : Kill all zombies
B           : Cherry bomb nuke at mouse
F           : Toggle freeze all zombies
L           : Toggle INSANE FIRE RATE
J           : Toggle auto-kill zombies
N           : Trigger next wave
F2          : Toggle fast game speed
F9          : Instant victory (finish current level)

--------------------------------------------------------
FEATURE HIGHLIGHTS
--------------------------------------------------------
* INSANE FIRE RATE BYPASS - calls Shooter.Shoot1() directly,
  bypassing the animation-event / burst-fire rate limiter.
  Configurable volleys per second (up to 1000/s per plant),
  optional Shoot2(), sound muting, and per-frame safety cap.

* Economy: infinite sun, set exact sun/money, no sun cost,
  no plant cooldown, no tool cooldown, auto-collect sun,
  coins and dropped cards, money rain (automatic coins),
  sun/money efficiency multipliers.

* Plants: invincibility, huge HP, rapid fire, auto max-upgrade,
  super skills, damage/health/attack-speed/size multipliers,
  one-click heal, and free spawner with sprite previews.

* Zombies: spawner with sprite previews, mind control, freeze,
  one-hit-kill, no armor, no damage, health/armor/speed/
  damage/size multipliers, kill-all, and nuke tools.

* Board & world: game speed 0-10x, pause, next wave, final
  wave, no plant limit, max card slots, auto next wave,
  disable zombie spawning, remove fog, HP bars, lawnmower
  auto-respawn, developer mode, doom-shroom all rows.

* Unlocks: live unlock-all-plants, Odyssey plants everywhere,
  unlock everything in the save, unlock all Odyssey plants,
  grant all Odyssey buffs, instant level victory.

* Plant & zombie spawners show real in-game sprites (loaded
  from the game's ResourcesManager) with search filters,
  click-to-preview, and adjustable icon size.

* NEW Search & Spawn tab: one search box searches every plant
  and zombie by name, shows real sprite previews, and lets you
  spawn any result instantly. Includes quick actions such as
  spawn all plant types, spawn all zombie types, random plant,
  random zombie, kill/mind-control the selected zombie type,
  doom all rows, heal/upgrade all plants, and instant victory.

* 4 menu themes (Crimson Red is the default), opacity, font
  scale, custom keybinds, and a status readout (sun, wave,
  plant/zombie counts, grid).

--------------------------------------------------------
CONFIG / SAVE LOCATION
--------------------------------------------------------
Settings and keybinds are saved to:
  <GameFolder>\UserData\PVZFusionModMenu.json

Delete that file to reset everything to defaults.

--------------------------------------------------------
TROUBLESHOOTING
--------------------------------------------------------
* Menu does not appear: check MelonLoader\Latest.log for
  "Ultimate Mod Menu" and confirm UserLibs contains
  ImGui.NET.dll and cimgui.dll.
* Game crashes on launch: make sure the .NET 6 x64 runtime
  is installed and that no old PVZFusionModMenu.dll remains.
* Sprites show as blank: enter a level once so the game's
  ResourcesManager loads, then click "Reload Sprite Cache"
  in Settings & Keybinds.
* If sprites are upside-down, enable "Flip Sprite Vertically"
  in Settings & Keybinds.

--------------------------------------------------------
NOTES
--------------------------------------------------------
This mod is intended for the singleplayer game only.
Back up your save folder before using unlock/save cheats.
Use at your own risk.

Credits: deepseek
