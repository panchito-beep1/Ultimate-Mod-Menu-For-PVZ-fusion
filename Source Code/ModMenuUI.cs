using System.Numerics;
using Il2Cpp;
using ImGuiNET;

namespace PVZFusionModMenu;

/// <summary>
/// Dear ImGui interface for PVZ Fusion Ultimate Mod Menu.
/// </summary>
public static class ModMenuUI
{
    private static readonly string[] PatternNames = Enum.GetNames<MultiPlacePattern>();
    private static readonly string[] ThemeNames = { "Fusion Green", "Crimson Red", "Cyber Blue", "Royal Gold" };

    private static readonly Vector4 AccentText = new(0.50f, 0.90f, 1.00f, 1f);
    private static readonly Vector4 GreenText = new(0.45f, 0.95f, 0.55f, 1f);
    private static readonly Vector4 RedText = new(0.95f, 0.50f, 0.50f, 1f);
    private static readonly Vector4 OrangeText = new(1.00f, 0.55f, 0.22f, 1f);
    private static readonly Vector4 GoldText = new(0.95f, 0.80f, 0.40f, 1f);

    public static void ApplyStyle()
    {
        var style = ImGui.GetStyle();
        style.WindowRounding = 8.0f;
        style.ChildRounding = 6.0f;
        style.FrameRounding = 5.0f;
        style.GrabRounding = 4.0f;
        style.TabRounding = 5.0f;
        style.ScrollbarRounding = 6.0f;
        style.WindowPadding = new Vector2(12, 12);
        style.FramePadding = new Vector2(8, 4);
        style.ItemSpacing = new Vector2(8, 6);

        var (accent, accentHover, accentActive, titleBg) = ModState.ThemeIndex switch
        {
            1 => (new Vector4(0.55f, 0.16f, 0.18f, 1f), new Vector4(0.72f, 0.22f, 0.25f, 1f), new Vector4(0.85f, 0.28f, 0.30f, 1f), new Vector4(0.28f, 0.09f, 0.10f, 1f)),
            2 => (new Vector4(0.14f, 0.38f, 0.62f, 1f), new Vector4(0.20f, 0.52f, 0.80f, 1f), new Vector4(0.26f, 0.62f, 0.92f, 1f), new Vector4(0.08f, 0.20f, 0.34f, 1f)),
            3 => (new Vector4(0.58f, 0.44f, 0.12f, 1f), new Vector4(0.74f, 0.56f, 0.16f, 1f), new Vector4(0.88f, 0.68f, 0.22f, 1f), new Vector4(0.28f, 0.22f, 0.06f, 1f)),
            _ => (new Vector4(0.18f, 0.44f, 0.26f, 1f), new Vector4(0.25f, 0.58f, 0.35f, 1f), new Vector4(0.32f, 0.68f, 0.42f, 1f), new Vector4(0.11f, 0.24f, 0.15f, 1f)),
        };

        var colors = style.Colors;
        colors[(int)ImGuiCol.WindowBg] = new Vector4(0.08f, 0.09f, 0.10f, ModState.MenuAlpha);
        colors[(int)ImGuiCol.ChildBg] = new Vector4(0.11f, 0.12f, 0.13f, 0.70f);
        colors[(int)ImGuiCol.TitleBg] = titleBg;
        colors[(int)ImGuiCol.TitleBgActive] = accent;
        colors[(int)ImGuiCol.Header] = accent;
        colors[(int)ImGuiCol.HeaderHovered] = accentHover;
        colors[(int)ImGuiCol.HeaderActive] = accentActive;
        colors[(int)ImGuiCol.Button] = accent;
        colors[(int)ImGuiCol.ButtonHovered] = accentHover;
        colors[(int)ImGuiCol.ButtonActive] = accentActive;
        colors[(int)ImGuiCol.FrameBg] = new Vector4(0.15f, 0.17f, 0.18f, 1.0f);
        colors[(int)ImGuiCol.FrameBgHovered] = new Vector4(0.21f, 0.24f, 0.25f, 1.0f);
        colors[(int)ImGuiCol.FrameBgActive] = new Vector4(0.26f, 0.30f, 0.31f, 1.0f);
        colors[(int)ImGuiCol.CheckMark] = accentActive;
        colors[(int)ImGuiCol.SliderGrab] = accentHover;
        colors[(int)ImGuiCol.SliderGrabActive] = accentActive;
        colors[(int)ImGuiCol.Tab] = titleBg;
        colors[(int)ImGuiCol.TabHovered] = accentHover;
        colors[(int)ImGuiCol.TabSelected] = accent;
    }

    public static void Draw()
    {
        ImGui.SetNextWindowSize(new Vector2(720, 760), ImGuiCond.FirstUseEver);
        string toggleHint = $"{ModState.GetKeyName(ModState.KeyToggleMenu)} / {ModState.GetKeyName(ModState.KeyToggleMenuAlt)}";
        if (!ImGui.Begin($"PVZ Fusion Ultimate Mod Menu  [{toggleHint} to Toggle]", ref ModState.MenuOpen))
        {
            ImGui.End();
            return;
        }

        // Status header
        if (ModState.InBoard)
        {
            ImGui.TextColored(GreenText,
                $"IN LEVEL | Sun: {ModState.CurrentSun} | Wave: {ModState.CurrentWave}/{ModState.MaxWave} | Plants: {ModState.ActivePlantsCount} | Zombies: {ModState.ActiveZombiesCount}");
            ImGui.TextDisabled($"Mouse Grid: Col {ModState.MouseCol}, Row {ModState.MouseRow}  |  Speed: {ModState.GameSpeed:F1}x  |  Sprites: {SpriteCache.PlantSpriteCount}p/{SpriteCache.ZombieSpriteCount}z");
        }
        else if (ModState.InZenGarden)
        {
            ImGui.TextColored(new Vector4(0.45f, 0.95f, 0.85f, 1f), "IN ZEN GARDEN");
        }
        else
        {
            ImGui.TextColored(GoldText, "IN MENU (Enter a level or Zen Garden for board cheats)");
        }

        ImGui.Separator();

        if (ImGui.BeginTabBar("MainTabs"))
        {
            if (ImGui.BeginTabItem("Cheats & Unlocks"))
            {
                DrawCheatsTab();
                ImGui.EndTabItem();
            }
            if (ImGui.BeginTabItem("Search & Spawn"))
            {
                DrawSearchSpawnTab();
                ImGui.EndTabItem();
            }
            if (ImGui.BeginTabItem("Fire Rate & Bypasses"))
            {
                DrawFireRateTab();
                ImGui.EndTabItem();
            }
            if (ImGui.BeginTabItem("Plant Spawner"))
            {
                DrawPlantSpawnerTab();
                ImGui.EndTabItem();
            }
            if (ImGui.BeginTabItem("Multipliers & Stats"))
            {
                DrawSlidersTab();
                ImGui.EndTabItem();
            }
            if (ImGui.BeginTabItem("Zombies & Combat"))
            {
                DrawZombiesCombatTab();
                ImGui.EndTabItem();
            }
            if (ImGui.BeginTabItem("Board & Odyssey"))
            {
                DrawBoardWorldTab();
                ImGui.EndTabItem();
            }
            if (ImGui.BeginTabItem("Settings & Keybinds"))
            {
                DrawSettingsTab();
                ImGui.EndTabItem();
            }

            ImGui.EndTabBar();
        }

        ImGui.Separator();
        ImGui.TextWrapped($"Status: {ModState.StatusMessage}");
        ImGui.End();
    }

    // ---------------------------------------------------------------------
    //  Sprite helpers
    // ---------------------------------------------------------------------

    private static void DrawSpriteImage(SpriteCache.SpriteInfo info, float maxHeight, float maxWidth = 240f)
    {
        var tex = D3D11ImGuiOverlay.GetOrCreateTexture(info.Texture);
        if (tex == IntPtr.Zero)
        {
            ImGui.TextDisabled("[texture unavailable]");
            return;
        }

        float aspect = info.Aspect > 0f ? info.Aspect : 1f;
        float h = maxHeight;
        float w = h * aspect;
        if (w > maxWidth)
        {
            w = maxWidth;
            h = w / aspect;
        }

        var uv0 = new Vector2(info.U0, info.V0);
        var uv1 = new Vector2(info.U1, info.V1);
        if (ModState.FlipSpriteY)
            (uv0.Y, uv1.Y) = (uv1.Y, uv0.Y);

        ImGui.Image(tex, new Vector2(Math.Max(1f, w), Math.Max(1f, h)), uv0, uv1);
    }

    private static void DrawPlantRowIcon(PlantType type)
    {
        if (!ModState.ShowSprites) return;

        float h = Math.Clamp(ModState.SpriteIconSize, 12f, 64f);
        if (SpriteCache.TryGetPlant(type, out var info))
        {
            var tex = D3D11ImGuiOverlay.GetOrCreateTexture(info.Texture);
            if (tex != IntPtr.Zero)
            {
                float aspect = info.Aspect > 0f ? info.Aspect : 1f;
                float w = Math.Clamp(h * aspect, h * 0.35f, h * 2.5f);
                var uv0 = new Vector2(info.U0, info.V0);
                var uv1 = new Vector2(info.U1, info.V1);
                if (ModState.FlipSpriteY)
                    (uv0.Y, uv1.Y) = (uv1.Y, uv0.Y);

                ImGui.Image(tex, new Vector2(w, h), uv0, uv1);
                ImGui.SameLine();
                return;
            }
        }

        ImGui.Dummy(new Vector2(h, h));
        ImGui.SameLine();
    }

    private static void DrawZombieRowIcon(ZombieType type)
    {
        if (!ModState.ShowSprites) return;

        float h = Math.Clamp(ModState.SpriteIconSize, 12f, 64f);
        if (SpriteCache.TryGetZombie(type, out var info))
        {
            var tex = D3D11ImGuiOverlay.GetOrCreateTexture(info.Texture);
            if (tex != IntPtr.Zero)
            {
                float aspect = info.Aspect > 0f ? info.Aspect : 1f;
                float w = Math.Clamp(h * aspect, h * 0.35f, h * 2.5f);
                var uv0 = new Vector2(info.U0, info.V0);
                var uv1 = new Vector2(info.U1, info.V1);
                if (ModState.FlipSpriteY)
                    (uv0.Y, uv1.Y) = (uv1.Y, uv0.Y);

                ImGui.Image(tex, new Vector2(w, h), uv0, uv1);
                ImGui.SameLine();
                return;
            }
        }

        ImGui.Dummy(new Vector2(h, h));
        ImGui.SameLine();
    }

    private static void DrawPlantPreviewPanel()
    {
        if (!ModState.ShowSprites || GameCheats.PlantValues.Length == 0) return;

        int idx = Math.Clamp(ModState.SelectedPlantIndex, 0, GameCheats.PlantValues.Length - 1);
        var type = GameCheats.PlantValues[idx];

        if (ImGui.BeginChild("PlantPreviewPanel", new Vector2(-1, 118), ImGuiChildFlags.Borders))
        {
            if (SpriteCache.TryGetPlant(type, out var info))
            {
                DrawSpriteImage(info, 92f, 180f);
                ImGui.SameLine();
                ImGui.BeginGroup();
                ImGui.TextColored(AccentText, type.ToString());
                ImGui.TextDisabled($"Texture: 0x{info.Texture.ToInt64():X}");
                ImGui.TextDisabled($"Pixels: {info.PixelWidth} x {info.PixelHeight}  |  Aspect: {info.Aspect:F2}");
                ImGui.TextDisabled("Click a plant below to preview it.");
                ImGui.EndGroup();
            }
            else
            {
                ImGui.TextDisabled("Plant preview not available yet.");
                ImGui.TextDisabled("The sprite cache loads in the background after entering a level.");
            }
        }
        ImGui.EndChild();
    }

    private static void DrawZombiePreviewPanel()
    {
        if (!ModState.ShowSprites || GameCheats.ZombieValues.Length == 0) return;

        int idx = Math.Clamp(ModState.SelectedZombieIndex, 0, GameCheats.ZombieValues.Length - 1);
        var type = GameCheats.ZombieValues[idx];

        if (ImGui.BeginChild("ZombiePreviewPanel", new Vector2(-1, 118), ImGuiChildFlags.Borders))
        {
            if (SpriteCache.TryGetZombie(type, out var info))
            {
                DrawSpriteImage(info, 92f, 180f);
                ImGui.SameLine();
                ImGui.BeginGroup();
                ImGui.TextColored(OrangeText, type.ToString());
                ImGui.TextDisabled($"Texture: 0x{info.Texture.ToInt64():X}");
                ImGui.TextDisabled($"Pixels: {info.PixelWidth} x {info.PixelHeight}  |  Aspect: {info.Aspect:F2}");
                ImGui.TextDisabled("Click a zombie below to preview it.");
                ImGui.EndGroup();
            }
            else
            {
                ImGui.TextDisabled("Zombie preview not available yet.");
                ImGui.TextDisabled("The sprite cache loads in the background after entering a level.");
            }
        }
        ImGui.EndChild();
    }

    // ---------------------------------------------------------------------
    //  Tabs
    // ---------------------------------------------------------------------

    private static void DrawCheatsTab()
    {
        ImGui.Spacing();
        ImGui.TextColored(AccentText, "Economy & Cooldowns");
        ImGui.Checkbox("Infinite Sun", ref ModState.InfiniteSun);
        ImGui.SameLine();
        ImGui.SetNextItemWidth(140);
        ImGui.InputInt("Target Sun", ref ModState.TargetSun, 1000, 10000);
        if (ModState.TargetSun < 0) ModState.TargetSun = 0;

        ImGui.Checkbox("No Sun Cost (0 Sun Cards)", ref ModState.NoSunCost);
        ImGui.Checkbox("No Plant Cooldown", ref ModState.NoPlantCooldown);
        ImGui.Checkbox("No Tool Cooldown (Shovel / Glove / Hammer)", ref ModState.NoToolCooldown);
        ImGui.Checkbox("Auto-Collect Sun & Coins", ref ModState.AutoCollectSunAndCoins);
        ImGui.Checkbox("Auto-Collect Dropped Cards", ref ModState.AutoCollectCards);
        ImGui.Checkbox("Money Rain (automatic coins)", ref ModState.MoneyRain);
        ImGui.SameLine();
        ImGui.SetNextItemWidth(160);
        ImGui.SliderInt("Coins / Second", ref ModState.MoneyRainPerSecond, 0, 100000);

        if (ImGui.Button("+5,000 Sun"))
            ModState.MainThreadActions.Enqueue(() =>
            {
                if (Il2Cpp.Board.Instance != null)
                {
                    Il2Cpp.Board.Instance.GetSun(5000, false);
                    ModState.StatusMessage = "Added 5,000 Sun!";
                }
            });
        ImGui.SameLine();
        if (ImGui.Button("+99,999 Sun"))
            ModState.MainThreadActions.Enqueue(() =>
            {
                if (Il2Cpp.Board.Instance != null)
                {
                    Il2Cpp.Board.Instance.GetSun(99999, false);
                    ModState.StatusMessage = "Added 99,999 Sun!";
                }
            });
        ImGui.SameLine();
        if (ImGui.Button("+50,000 Coins"))
            ModState.MainThreadActions.Enqueue(() => GameCheats.AddMoney(50000));

        ImGui.SetNextItemWidth(140);
        ImGui.InputInt("Set Sun To", ref ModState.CustomSun, 1000, 10000);
        ImGui.SameLine();
        if (ImGui.Button("Apply Sun"))
            ModState.MainThreadActions.Enqueue(() => GameCheats.SetSunExact(ModState.CustomSun));

        ImGui.SetNextItemWidth(140);
        ImGui.InputInt("Set Money To", ref ModState.CustomMoney, 1000, 10000);
        ImGui.SameLine();
        if (ImGui.Button("Apply Money"))
            ModState.MainThreadActions.Enqueue(() => GameCheats.SetMoneyExact(ModState.CustomMoney));

        ImGui.Spacing();
        ImGui.Separator();
        ImGui.Spacing();
        ImGui.TextColored(AccentText, "Unlocks, Odyssey & Progression");

        ImGui.Checkbox("Unlock All Plants (Live Bypass)", ref ModState.UnlockAllPlants);
        ImGui.Checkbox("Odyssey Plants Everywhere (Use & Fuse Anywhere)", ref ModState.OdysseyEverywhere);

        if (ImGui.Button("Unlock All Plants & Levels in Save"))
            ModState.MainThreadActions.Enqueue(GameCheats.UnlockAllInSave);
        ImGui.SameLine();
        if (ImGui.Button("Unlock All Odyssey Plants"))
            ModState.MainThreadActions.Enqueue(GameCheats.UnlockAllOdyssey);

        ImGui.Spacing();
        ImGui.PushStyleColor(ImGuiCol.Button, new Vector4(0.55f, 0.35f, 0.12f, 1.0f));
        if (ImGui.Button($"Finish Current Game (Instant Victory) [{ModState.GetKeyName(ModState.KeyInstantWin)}]", new Vector2(-1, 32)))
            ModState.MainThreadActions.Enqueue(GameCheats.FinishCurrentGame);
        ImGui.PopStyleColor();
    }

    private static void DrawSearchSpawnTab()
    {
        ImGui.Spacing();
        ImGui.TextColored(AccentText, "Search the Game");
        ImGui.TextWrapped("Search every plant and zombie by name, preview its real sprite, and spawn it instantly. " +
                          "Spawn points are controlled here and on the Plant Spawner / Zombies tabs.");

        ImGui.SetNextItemWidth(-1);
        ImGui.InputTextWithHint("##GameSearch", "Type to search plants and zombies...", ref ModState.GameSearchFilter, 96u);

        ImGui.Checkbox("Plants", ref ModState.SearchPlants);
        ImGui.SameLine();
        ImGui.Checkbox("Zombies", ref ModState.SearchZombies);
        ImGui.SameLine();
        if (ImGui.Button("Clear Search"))
            ModState.GameSearchFilter = "";

        ImGui.TextDisabled($"Plant spawn: ({ModState.SpawnCol}, {ModState.SpawnRow})   |   Zombie spawn: row {ModState.ZombieSpawnRow}, x {ModState.ZombieSpawnX:F1}");

        if (ImGui.BeginChild("##SearchResults", new Vector2(-1, 320), ImGuiChildFlags.Borders))
        {
            string filter = ModState.GameSearchFilter.Trim();
            int shown = 0;

            if (ModState.SearchPlants)
            {
                var names = GameCheats.PlantNames;
                var values = GameCheats.PlantValues;
                for (int i = 0; i < names.Length; i++)
                {
                    if (filter.Length > 0 && !names[i].Contains(filter, StringComparison.OrdinalIgnoreCase))
                        continue;

                    shown++;
                    DrawPlantRowIcon(values[i]);
                    ImGui.AlignTextToFramePadding();
                    ImGui.TextUnformatted(names[i]);
                    ImGui.SameLine(440);
                    if (ImGui.Button($"Spawn##spawn_p_{i}", new Vector2(70, 0)))
                    {
                        var type = values[i];
                        ModState.MainThreadActions.Enqueue(() => GameCheats.SpawnPlantType(type));
                    }
                    ImGui.SameLine();
                    if (ImGui.Button($"Preview##prev_p_{i}", new Vector2(80, 0)))
                    {
                        ModState.SelectedPlantIndex = i;
                        ModState.StatusMessage = $"Selected plant: {values[i]}";
                    }
                }
            }

            if (ModState.SearchZombies)
            {
                var names = GameCheats.ZombieNames;
                var values = GameCheats.ZombieValues;
                for (int i = 0; i < names.Length; i++)
                {
                    if (filter.Length > 0 && !names[i].Contains(filter, StringComparison.OrdinalIgnoreCase))
                        continue;

                    shown++;
                    DrawZombieRowIcon(values[i]);
                    ImGui.AlignTextToFramePadding();
                    ImGui.TextUnformatted(names[i]);
                    ImGui.SameLine(440);
                    if (ImGui.Button($"Spawn##spawn_z_{i}", new Vector2(70, 0)))
                    {
                        var type = values[i];
                        ModState.MainThreadActions.Enqueue(() => GameCheats.SpawnZombieType(type));
                    }
                    ImGui.SameLine();
                    if (ImGui.Button($"Preview##prev_z_{i}", new Vector2(80, 0)))
                    {
                        ModState.SelectedZombieIndex = i;
                        ModState.StatusMessage = $"Selected zombie: {values[i]}";
                    }
                }
            }

            if (shown == 0)
                ImGui.TextDisabled("No matching plants or zombies.");
        }
        ImGui.EndChild();

        ImGui.Spacing();
        ImGui.Separator();
        ImGui.Spacing();
        ImGui.TextColored(OrangeText, "Quick Actions");

        if (ImGui.Button("Spawn All Plant Types", new Vector2(180, 28)))
            ModState.MainThreadActions.Enqueue(GameCheats.SpawnAllPlantTypes);
        ImGui.SameLine();
        if (ImGui.Button("Spawn All Zombie Types", new Vector2(190, 28)))
            ModState.MainThreadActions.Enqueue(GameCheats.SpawnAllZombieTypes);
        ImGui.SameLine();
        if (ImGui.Button("Random Plant", new Vector2(120, 28)))
            ModState.MainThreadActions.Enqueue(GameCheats.SpawnRandomPlant);
        ImGui.SameLine();
        if (ImGui.Button("Random Zombie", new Vector2(-1, 28)))
            ModState.MainThreadActions.Enqueue(GameCheats.SpawnRandomZombie);

        if (ImGui.Button("Kill All Zombies", new Vector2(150, 28)))
            ModState.MainThreadActions.Enqueue(GameCheats.KillAllZombies);
        ImGui.SameLine();
        if (ImGui.Button("Mind-Control All", new Vector2(150, 28)))
            ModState.MainThreadActions.Enqueue(GameCheats.MindControlAllZombies);
        ImGui.SameLine();
        if (ImGui.Button("Freeze Board 15s", new Vector2(140, 28)))
            ModState.MainThreadActions.Enqueue(GameCheats.FreezeBoardNow);
        ImGui.SameLine();
        if (ImGui.Button("Doom All Rows", new Vector2(-1, 28)))
            ModState.MainThreadActions.Enqueue(GameCheats.DoomAllRows);

        if (ImGui.Button("Heal All Plants", new Vector2(150, 28)))
            ModState.MainThreadActions.Enqueue(GameCheats.HealAllPlants);
        ImGui.SameLine();
        if (ImGui.Button("Max Upgrade All", new Vector2(150, 28)))
            ModState.MainThreadActions.Enqueue(GameCheats.MaxUpgradeAllPlants);
        ImGui.SameLine();
        if (ImGui.Button("Trigger Super Skills", new Vector2(160, 28)))
            ModState.MainThreadActions.Enqueue(GameCheats.TriggerSuperSkills);
        ImGui.SameLine();
        if (ImGui.Button("Instant Victory", new Vector2(-1, 28)))
            ModState.MainThreadActions.Enqueue(GameCheats.FinishCurrentGame);
    }

    private static void DrawFireRateTab()
    {
        ImGui.Spacing();
        ImGui.TextColored(OrangeText, "INSANE FIRE RATE BYPASS");
        ImGui.TextWrapped("Directly invokes Shooter.Shoot1() on every shooter plant each tick. " +
                          "This bypasses the game's animation-event burst limiter entirely, so it can " +
                          "exceed any normal fire-rate cap. Higher values spawn more bullets per second.");

        ImGui.Checkbox($"Enable Insane Fire Rate [{ModState.GetKeyName(ModState.KeyInsaneFireRate)}]", ref ModState.InsaneFireRate);
        ImGui.SliderFloat("Volleys / Second (per plant)", ref ModState.FireRateShotsPerSecond, 1f, 1000f, "%.0f");
        ImGui.SliderInt("Max Volleys / Frame (safety cap)", ref ModState.FireRateMaxVolleysPerFrame, 1, 100);

        ImGui.TextDisabled($"Approx. bullets/sec per shooter at 60 FPS: {ModState.FireRateShotsPerSecond:F0} " +
                           $"(capped at {ModState.FireRateMaxVolleysPerFrame * 60}/s)");

        if (ImGui.Button("Preset: 60/s"))
            ModState.FireRateShotsPerSecond = 60f;
        ImGui.SameLine();
        if (ImGui.Button("Preset: 300/s"))
            ModState.FireRateShotsPerSecond = 300f;
        ImGui.SameLine();
        if (ImGui.Button("Preset: 1000/s (INSANE)"))
            ModState.FireRateShotsPerSecond = 1000f;

        ImGui.Checkbox("Also call Shoot2()", ref ModState.FireRateAlsoShoot2);
        ImGui.Checkbox("Mute Rapid-Fire Sounds", ref ModState.FireRateSoundSuppress);
        ImGui.Checkbox("Only Fire While Zombies Exist", ref ModState.FireRateOnlyWithZombies);
        ImGui.Checkbox("Keep Shooters Alive While Firing (God Mode)", ref ModState.FireRateGodMode);
        ImGui.Checkbox("Rapid Fire / Instant Produce (normal path)", ref ModState.PlantRapidFire);

        ImGui.Spacing();
        ImGui.Separator();
        ImGui.Spacing();
        ImGui.TextColored(RedText, "Combat Bypasses");
        ImGui.Checkbox("One-Hit Kill Bullets (massive bullet damage)", ref ModState.OneHitKillBullets);
        ImGui.Checkbox("Auto-Kill All Zombies (continuous)", ref ModState.AutoKillZombies);
        ImGui.Checkbox("Auto Mind-Control All Zombies", ref ModState.AutoMindControlZombies);
        ImGui.Checkbox("Zombies Deal No Damage", ref ModState.ZombieNoAttack);
        ImGui.Checkbox("Remove All Zombie Armor", ref ModState.ZombieNoArmor);
        ImGui.Checkbox("One-Hit Kill Zombies (1 HP)", ref ModState.OneHitKillZombies);
        ImGui.Checkbox("Freeze All Zombies", ref ModState.FreezeAllZombies);

        ImGui.Spacing();
        if (ImGui.Button($"Toggle Auto-Kill [{ModState.GetKeyName(ModState.KeyAutoKill)}]", new Vector2(220, 28)))
            ModState.AutoKillZombies = !ModState.AutoKillZombies;
        ImGui.SameLine();
        if (ImGui.Button("Doom Shroom All Rows", new Vector2(-1, 28)))
            ModState.MainThreadActions.Enqueue(GameCheats.DoomAllRows);
    }

    private static void DrawPlantSpawnerTab()
    {
        ImGui.Spacing();
        ImGui.Checkbox("Spawn Anywhere (Ignore Terrain / Occupied / Limits)", ref ModState.SpawnAnywhere);
        ImGui.Checkbox($"Hotkey [{ModState.GetKeyName(ModState.KeySpawnPlant)}]: Multi-Place Pattern at Mouse Cursor", ref ModState.SpawnAtMouseHotkey);

        ImGui.Separator();
        ImGui.TextColored(AccentText, "Multi-Place Pattern & Size");

        int patIdx = (int)ModState.Pattern;
        if (ImGui.Combo("Pattern", ref patIdx, PatternNames, PatternNames.Length))
            ModState.Pattern = (MultiPlacePattern)patIdx;

        ImGui.SliderInt("Pattern Size (Width/Radius)", ref ModState.PatternSize, 1, 9);
        ImGui.SliderInt("Pattern Spacing (Gap)", ref ModState.PatternSpacing, 1, 3);

        // Mini ASCII grid preview of current pattern
        var previewCoords = GameCheats.GetPatternCoords(
            ModState.SpawnCol, ModState.SpawnRow, ModState.Pattern, ModState.PatternSize, ModState.PatternSpacing,
            Math.Max(1, ModState.BoardCols), Math.Max(1, ModState.BoardRows)).ToHashSet();

        if (ImGui.BeginChild("PatternPreview", new Vector2(-1, 86), ImGuiChildFlags.Borders))
        {
            ImGui.TextDisabled($"Pattern Preview ({previewCoords.Count} tiles on {ModState.BoardCols}x{ModState.BoardRows} grid):");
            for (int r = 0; r < Math.Min(6, ModState.BoardRows); r++)
            {
                var line = "";
                for (int c = 0; c < Math.Min(9, ModState.BoardCols); c++)
                    line += previewCoords.Contains((c, r)) ? "[X]" : "[ ]";
                ImGui.TextUnformatted(line);
            }
        }
        ImGui.EndChild();

        ImGui.Separator();
        DrawPlantPreviewPanel();

        ImGui.Checkbox("Show Sprites in Lists", ref ModState.ShowSprites);
        ImGui.SameLine();
        ImGui.SetNextItemWidth(140);
        ImGui.SliderFloat("Icon Size", ref ModState.SpriteIconSize, 12f, 64f, "%.0f px");

        ImGui.InputText("Search Plant", ref ModState.PlantSearchFilter, 64);

        if (ImGui.BeginListBox("##PlantList", new Vector2(-1, 200)))
        {
            var names = GameCheats.PlantNames;
            var values = GameCheats.PlantValues;
            var filter = ModState.PlantSearchFilter.Trim();
            for (int i = 0; i < names.Length; i++)
            {
                if (filter.Length > 0 && !names[i].Contains(filter, StringComparison.OrdinalIgnoreCase))
                    continue;

                DrawPlantRowIcon(values[i]);
                bool selected = i == ModState.SelectedPlantIndex;
                if (ImGui.Selectable(names[i], selected))
                    ModState.SelectedPlantIndex = i;
                if (selected)
                    ImGui.SetItemDefaultFocus();
            }
            ImGui.EndListBox();
        }

        int maxCol = Math.Max(0, ModState.BoardCols - 1);
        int maxRow = Math.Max(0, ModState.BoardRows - 1);
        ImGui.SliderInt("Center Column", ref ModState.SpawnCol, 0, Math.Max(8, maxCol));
        ImGui.SliderInt("Center Row", ref ModState.SpawnRow, 0, Math.Max(5, maxRow));

        if (ImGui.Button("Spawn Pattern at (Col, Row)", new Vector2(260, 28)))
        {
            int c = ModState.SpawnCol;
            int r = ModState.SpawnRow;
            int idx = ModState.SelectedPlantIndex;
            ModState.MainThreadActions.Enqueue(() =>
            {
                if (idx >= 0 && idx < GameCheats.PlantValues.Length)
                    GameCheats.SpawnPattern(c, r, GameCheats.PlantValues[idx]);
            });
        }
        ImGui.SameLine();
        if (ImGui.Button("Fill Entire Lawn", new Vector2(160, 28)))
            ModState.MainThreadActions.Enqueue(GameCheats.FillLawnWithSelectedPlant);
        ImGui.SameLine();
        if (ImGui.Button("Clear All Plants", new Vector2(-1, 28)))
            ModState.MainThreadActions.Enqueue(GameCheats.ClearAllPlants);

        if (ImGui.Button("Spawn in Zen Garden at (Col, Row)", new Vector2(-1, 26)))
        {
            int c = ModState.SpawnCol;
            int r = ModState.SpawnRow;
            int idx = ModState.SelectedPlantIndex;
            ModState.MainThreadActions.Enqueue(() =>
            {
                if (idx >= 0 && idx < GameCheats.PlantValues.Length)
                    GameCheats.SpawnInZenGarden(c, r, GameCheats.PlantValues[idx]);
            });
        }
    }

    private static void DrawSlidersTab()
    {
        ImGui.Spacing();
        ImGui.TextColored(GreenText, "Plant Modifiers & Multipliers");
        ImGui.Checkbox("No Plant Damage (Invincible + Uncrashable)", ref ModState.NoPlantDamage);
        ImGui.Checkbox("Plants Health Really Big (999,999,999)", ref ModState.HugePlantHealth);
        ImGui.Checkbox("Rapid Fire / Instant Produce (0s Cooldown)", ref ModState.PlantRapidFire);
        ImGui.Checkbox("Auto Max-Upgrade Plants", ref ModState.AutoMaxUpgradePlants);
        ImGui.Checkbox("Trigger Super Skills Periodically", ref ModState.PlantSuperSkills);

        if (ImGui.Button("Set All Plants Huge HP Now"))
            ModState.MainThreadActions.Enqueue(GameCheats.SetHugeHealthAllPlants);
        ImGui.SameLine();
        if (ImGui.Button("Heal All Plants"))
            ModState.MainThreadActions.Enqueue(GameCheats.HealAllPlants);
        ImGui.SameLine();
        if (ImGui.Button("Max Upgrade All"))
            ModState.MainThreadActions.Enqueue(GameCheats.MaxUpgradeAllPlants);

        if (ImGui.Button("Trigger Super Skills Now"))
            ModState.MainThreadActions.Enqueue(GameCheats.TriggerSuperSkills);

        ImGui.SliderFloat("Plant Health Multiplier", ref ModState.PlantHealthMultiplier, 0.1f, 100.0f, "%.1fx");
        ImGui.SliderFloat("Plant Strength (Damage) Multiplier", ref ModState.PlantDamageMultiplier, 0.1f, 100.0f, "%.1fx");
        ImGui.SliderFloat("Plant Attack & Produce Speed", ref ModState.PlantAttackSpeedMultiplier, 0.5f, 20.0f, "%.1fx");
        ImGui.SliderFloat("Plant Size Scale", ref ModState.PlantSizeMultiplier, 0.2f, 4.0f, "%.2fx");

        ImGui.Separator();
        ImGui.TextColored(RedText, "Zombie Modifiers & Multipliers");
        ImGui.Checkbox("One-Hit Kill Zombies (1 HP, 0 Armor)", ref ModState.OneHitKillZombies);
        ImGui.Checkbox($"Freeze All Zombies (0 Speed) [{ModState.GetKeyName(ModState.KeyFreezeZombies)}]", ref ModState.FreezeAllZombies);

        ImGui.SliderFloat("Zombie Health Multiplier", ref ModState.ZombieHealthMultiplier, 0.01f, 50.0f, "%.2fx");
        ImGui.SliderFloat("Zombie Armor Multiplier", ref ModState.ZombieArmorMultiplier, 0.01f, 50.0f, "%.2fx");
        ImGui.SliderFloat("Zombie Speed Multiplier", ref ModState.ZombieSpeedMultiplier, 0.0f, 10.0f, "%.2fx");
        ImGui.SliderFloat("Zombie Strength (Damage) Multiplier", ref ModState.ZombieDamageMultiplier, 0.0f, 20.0f, "%.2fx");
        ImGui.SliderFloat("Zombie Size Scale", ref ModState.ZombieSizeMultiplier, 0.2f, 4.0f, "%.2fx");

        ImGui.Separator();
        ImGui.TextColored(AccentText, "Board & Economy Multipliers");
        ImGui.SliderFloat("Bullet Strike Multiplier", ref ModState.BulletDamageMultiplier, 0.1f, 50.0f, "%.1fx");
        ImGui.SliderFloat("Sun Efficiency Multiplier", ref ModState.SunEfficiencyMultiplier, 0.1f, 20.0f, "%.1fx");
        ImGui.SliderFloat("Money Efficiency Multiplier", ref ModState.MoneyEfficiencyMultiplier, 0.1f, 20.0f, "%.1fx");

        if (ImGui.Button("Reset All Multipliers to 1.0x", new Vector2(-1, 28)))
        {
            ModState.PlantHealthMultiplier = 1.0f;
            ModState.PlantDamageMultiplier = 1.0f;
            ModState.PlantAttackSpeedMultiplier = 1.0f;
            ModState.PlantSizeMultiplier = 1.0f;
            ModState.ZombieHealthMultiplier = 1.0f;
            ModState.ZombieArmorMultiplier = 1.0f;
            ModState.ZombieSpeedMultiplier = 1.0f;
            ModState.ZombieDamageMultiplier = 1.0f;
            ModState.ZombieSizeMultiplier = 1.0f;
            ModState.BulletDamageMultiplier = 1.0f;
            ModState.SunEfficiencyMultiplier = 1.0f;
            ModState.MoneyEfficiencyMultiplier = 1.0f;
        }
    }

    private static void DrawZombiesCombatTab()
    {
        ImGui.Spacing();
        ImGui.TextColored(OrangeText, "Zombie Spawner");
        DrawZombiePreviewPanel();

        ImGui.Checkbox("Show Sprites in Lists", ref ModState.ShowSprites);
        ImGui.SameLine();
        ImGui.SetNextItemWidth(140);
        ImGui.SliderFloat("Icon Size", ref ModState.SpriteIconSize, 12f, 64f, "%.0f px");

        ImGui.InputText("Search Zombie", ref ModState.ZombieSearchFilter, 64);

        if (ImGui.BeginListBox("##ZombieList", new Vector2(-1, 220)))
        {
            var names = GameCheats.ZombieNames;
            var values = GameCheats.ZombieValues;
            var filter = ModState.ZombieSearchFilter.Trim();
            for (int i = 0; i < names.Length; i++)
            {
                if (filter.Length > 0 && !names[i].Contains(filter, StringComparison.OrdinalIgnoreCase))
                    continue;

                DrawZombieRowIcon(values[i]);
                bool selected = i == ModState.SelectedZombieIndex;
                if (ImGui.Selectable(names[i], selected))
                    ModState.SelectedZombieIndex = i;
                if (selected)
                    ImGui.SetItemDefaultFocus();
            }
            ImGui.EndListBox();
        }

        ImGui.SliderInt("Zombie Row", ref ModState.ZombieSpawnRow, 0, Math.Max(5, ModState.BoardRows - 1));
        ImGui.SliderFloat("Zombie X Position", ref ModState.ZombieSpawnX, -6.0f, 12.0f, "%.1f");
        ImGui.SliderInt("Spawn Count", ref ModState.ZombieSpawnCount, 1, 25);
        ImGui.Checkbox("Spawn as Mind-Controlled (Friendly)", ref ModState.SpawnMindControlledZombie);

        if (ImGui.Button("Spawn Selected Zombie", new Vector2(260, 28)))
        {
            int r = ModState.ZombieSpawnRow;
            float x = ModState.ZombieSpawnX;
            bool mc = ModState.SpawnMindControlledZombie;
            int cnt = ModState.ZombieSpawnCount;
            int idx = ModState.SelectedZombieIndex;
            ModState.MainThreadActions.Enqueue(() =>
            {
                if (idx >= 0 && idx < GameCheats.ZombieValues.Length)
                    GameCheats.SpawnZombie(r, x, GameCheats.ZombieValues[idx], mc, cnt);
            });
        }
        ImGui.SameLine();
        if (ImGui.Button($"Spawn at Mouse [{ModState.GetKeyName(ModState.KeySpawnZombie)}]", new Vector2(-1, 28)))
            ModState.MainThreadActions.Enqueue(GameCheats.SpawnZombieAtMouse);

        if (ImGui.Button("Kill All of Selected Type", new Vector2(220, 28)))
        {
            int idx = ModState.SelectedZombieIndex;
            ModState.MainThreadActions.Enqueue(() =>
            {
                if (idx >= 0 && idx < GameCheats.ZombieValues.Length)
                    GameCheats.KillZombiesOfType(GameCheats.ZombieValues[idx]);
            });
        }
        ImGui.SameLine();
        if (ImGui.Button("Mind-Control Selected Type", new Vector2(-1, 28)))
        {
            int idx = ModState.SelectedZombieIndex;
            ModState.MainThreadActions.Enqueue(() =>
            {
                if (idx >= 0 && idx < GameCheats.ZombieValues.Length)
                    GameCheats.MindControlZombiesOfType(GameCheats.ZombieValues[idx]);
            });
        }

        ImGui.Spacing();
        ImGui.Separator();
        ImGui.Spacing();
        ImGui.TextColored(AccentText, "Combat & Board Powers");

        if (ImGui.Button($"Kill All Zombies [{ModState.GetKeyName(ModState.KeyKillAllZombies)}]", new Vector2(200, 28)))
            ModState.MainThreadActions.Enqueue(GameCheats.KillAllZombies);
        ImGui.SameLine();
        if (ImGui.Button("Mind-Control All Zombies", new Vector2(200, 28)))
            ModState.MainThreadActions.Enqueue(GameCheats.MindControlAllZombies);
        ImGui.SameLine();
        if (ImGui.Button("Freeze Board 15s", new Vector2(-1, 28)))
            ModState.MainThreadActions.Enqueue(GameCheats.FreezeBoardNow);

        if (ImGui.Button($"Cherry Nuke at Mouse [{ModState.GetKeyName(ModState.KeyNukeAtMouse)}]", new Vector2(260, 28)))
            ModState.MainThreadActions.Enqueue(GameCheats.NukeAtMouse);
        ImGui.SameLine();
        if (ImGui.Button("Jalapeno Fire All Rows", new Vector2(-1, 28)))
            ModState.MainThreadActions.Enqueue(GameCheats.FireAllRows);
    }

    private static void DrawBoardWorldTab()
    {
        ImGui.Spacing();
        ImGui.TextColored(AccentText, "Time & Waves");
        ImGui.SliderFloat("Game Speed (TimeScale)", ref ModState.GameSpeed, 0.0f, 10.0f, "%.1fx");
        ImGui.SliderFloat($"Fast Speed Preset [{ModState.GetKeyName(ModState.KeySpeedToggle)}]", ref ModState.FastSpeedPreset, 1.5f, 10.0f, "%.1fx");

        if (ImGui.Button("Reset Speed (1.0x)")) ModState.GameSpeed = 1.0f;
        ImGui.SameLine();
        if (ImGui.Button("Pause Game (0.0x)")) ModState.GameSpeed = 0.0f;
        ImGui.SameLine();
        if (ImGui.Button("Next Wave")) ModState.MainThreadActions.Enqueue(GameCheats.TriggerNextWave);
        ImGui.SameLine();
        if (ImGui.Button("Jump to Final Wave")) ModState.MainThreadActions.Enqueue(GameCheats.JumpToFinalWave);

        ImGui.Spacing();
        ImGui.Separator();
        ImGui.Spacing();
        ImGui.TextColored(GoldText, "Board Limit Bypasses");

        ImGui.Checkbox("No Plant Limit (9999)", ref ModState.NoPlantLimit);
        ImGui.Checkbox("Max Card Slots / Card Count", ref ModState.MaxCardSlots);
        ImGui.Checkbox("Auto Next Wave", ref ModState.AutoNextWave);
        ImGui.Checkbox("Disable Zombie Spawning (stop new waves)", ref ModState.DisableZombieSpawn);

        ImGui.Spacing();
        ImGui.TextColored(AccentText, "Board Helpers & Odyssey");

        ImGui.Checkbox("Show Plant & Zombie Health Bars", ref ModState.ShowHealthBars);
        ImGui.Checkbox("Pause Wave Countdown Timer", ref ModState.PauseWaveTimer);
        ImGui.Checkbox("Remove Fog", ref ModState.RemoveFog);
        ImGui.Checkbox("Auto-Respawn Lawnmowers", ref ModState.AutoRespawnLawnmowers);
        ImGui.Checkbox("Enable Game Developer Mode", ref ModState.DeveloperMode);

        ImGui.Spacing();
        if (ImGui.Button("Grant All Odyssey Buffs (in Travel Mode)", new Vector2(-1, 30)))
            ModState.MainThreadActions.Enqueue(GameCheats.GrantAllOdysseyBuffs);
    }

    private static void DrawSettingsTab()
    {
        ImGui.Spacing();
        ImGui.TextColored(AccentText, "Appearance");

        if (ImGui.Combo("Menu Theme", ref ModState.ThemeIndex, ThemeNames, ThemeNames.Length))
            ModState.StyleDirty = true;
        if (ImGui.SliderFloat("Menu Opacity", ref ModState.MenuAlpha, 0.5f, 1.0f, "%.2f"))
            ModState.StyleDirty = true;
        ImGui.SliderFloat("Font Scale", ref ModState.FontScale, 0.8f, 1.6f, "%.2fx");

        ImGui.Separator();
        ImGui.TextColored(AccentText, "Sprite Previews");
        ImGui.Checkbox("Show Sprites in Spawner Lists", ref ModState.ShowSprites);
        ImGui.Checkbox("Flip Sprite Vertically (if images are upside-down)", ref ModState.FlipSpriteY);
        ImGui.SliderFloat("Sprite Icon Size", ref ModState.SpriteIconSize, 12f, 64f, "%.0f px");
        ImGui.TextDisabled($"Cached sprites: {SpriteCache.PlantSpriteCount} plants, {SpriteCache.ZombieSpriteCount} zombies, {D3D11ImGuiOverlay.RegisteredTextureCount} GPU textures.");
        if (ImGui.Button("Reload Sprite Cache", new Vector2(220, 28)))
        {
            ModState.SpriteCacheDirty = true;
            D3D11ImGuiOverlay.ClearTextureCache();
            ModState.StatusMessage = "Sprite cache reload requested.";
        }

        ImGui.Separator();
        ImGui.TextColored(AccentText, "Custom Keybindings (Click a button, then press any key; ESC cancels)");

        DrawKeybindRow("Toggle Menu (Primary)", nameof(ModState.KeyToggleMenu), ModState.KeyToggleMenu);
        DrawKeybindRow("Toggle Menu (Alt)", nameof(ModState.KeyToggleMenuAlt), ModState.KeyToggleMenuAlt);
        DrawKeybindRow("Multi-Place Plant at Mouse", nameof(ModState.KeySpawnPlant), ModState.KeySpawnPlant);
        DrawKeybindRow("Spawn Zombie at Mouse", nameof(ModState.KeySpawnZombie), ModState.KeySpawnZombie);
        DrawKeybindRow("Kill All Zombies", nameof(ModState.KeyKillAllZombies), ModState.KeyKillAllZombies);
        DrawKeybindRow("Cherry Nuke at Mouse", nameof(ModState.KeyNukeAtMouse), ModState.KeyNukeAtMouse);
        DrawKeybindRow("Toggle Freeze Zombies", nameof(ModState.KeyFreezeZombies), ModState.KeyFreezeZombies);
        DrawKeybindRow("Instant Victory", nameof(ModState.KeyInstantWin), ModState.KeyInstantWin);
        DrawKeybindRow("Toggle Fast Game Speed", nameof(ModState.KeySpeedToggle), ModState.KeySpeedToggle);
        DrawKeybindRow("Toggle Insane Fire Rate", nameof(ModState.KeyInsaneFireRate), ModState.KeyInsaneFireRate);
        DrawKeybindRow("Toggle Auto-Kill Zombies", nameof(ModState.KeyAutoKill), ModState.KeyAutoKill);
        DrawKeybindRow("Trigger Next Wave", nameof(ModState.KeyNextWave), ModState.KeyNextWave);

        ImGui.Spacing();
        ImGui.Separator();
        if (ImGui.Button("Save Settings & Keybinds", new Vector2(260, 30)))
            ModState.SaveConfig();
        ImGui.SameLine();
        if (ImGui.Button("Reload Saved Settings", new Vector2(-1, 30)))
            ModState.LoadConfig();
    }

    private static void DrawKeybindRow(string label, string fieldName, int currentVk)
    {
        bool isRebinding = ModState.RebindingKeyTarget == fieldName;
        string btnText = isRebinding ? "Press any key..." : ModState.GetKeyName(currentVk);

        ImGui.AlignTextToFramePadding();
        ImGui.TextUnformatted(label);
        ImGui.SameLine(320);
        if (ImGui.Button($"{btnText}##{fieldName}", new Vector2(150, 0)))
        {
            ModState.RebindingKeyTarget = isRebinding ? null : fieldName;
        }
    }
}
