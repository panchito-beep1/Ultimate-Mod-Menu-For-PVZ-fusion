using HarmonyLib;
using Il2Cpp;
using MelonLoader;
using UnityEngine;

namespace PVZFusionModMenu;

/// <summary>
/// Harmony patches and main-thread game manipulation for PVZ Fusion.
/// </summary>
public static class GameCheats
{
    private static readonly Dictionary<IntPtr, PlantBaseStats> _plantBaseStats = new();
    private static readonly Dictionary<IntPtr, ZombieBaseStats> _zombieBaseStats = new();
    private static float _cleanupTimer;
    private static float _fireRateAccumulator;
    private static float _autoUpgradeTimer;
    private static float _moneyRainTimer;

    // Captured per-board originals so bypass toggles can be restored cleanly.
    private static IntPtr _capturedBoardPtr;
    private static int _origLimPlantCount;
    private static int _origCardCountLimit;
    private static bool _origAutoNextWave;

    private readonly record struct PlantBaseStats(int MaxHp, int AttackDamage, float AttackInterval, float ProduceInterval, float Speed);
    private readonly record struct ZombieBaseStats(long MaxHp, int Armor1, int Armor2, float Speed, int AttackDamage);

    public static string[] PlantNames { get; private set; } = Array.Empty<string>();
    public static PlantType[] PlantValues { get; private set; } = Array.Empty<PlantType>();
    public static string[] ZombieNames { get; private set; } = Array.Empty<string>();
    public static ZombieType[] ZombieValues { get; private set; } = Array.Empty<ZombieType>();

    public static void InitEnums()
    {
        try
        {
            var pVals = Enum.GetValues<PlantType>().Where(p => p != PlantType.Nothing).ToArray();
            PlantValues = pVals;
            PlantNames = pVals.Select(p => $"{(int)p}: {p}").ToArray();

            var zVals = Enum.GetValues<ZombieType>().ToArray();
            ZombieValues = zVals;
            ZombieNames = zVals.Select(z => $"{(int)z}: {z}").ToArray();
        }
        catch (Exception ex)
        {
            MelonLogger.Warning($"[GameCheats] InitEnums partial error: {ex.Message}");
        }
    }

    public static void ApplyHarmonyPatches(HarmonyLib.Harmony harmony)
    {
        try
        {
            harmony.PatchAll(typeof(Patches));
            MelonLogger.Msg("[GameCheats] Harmony patches applied.");
        }
        catch (Exception ex)
        {
            MelonLogger.Error($"[GameCheats] Harmony patch failed: {ex}");
        }
    }

    public static void OnUnityUpdate()
    {
        // Reset the transient sound-suppression flag every frame so an exception
        // during the rapid-fire loop can never leave the game permanently muted.
        ModState.SuppressSound = false;

        while (ModState.MainThreadActions.TryDequeue(out var action))
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                ModState.StatusMessage = $"Error: {ex.Message}";
                MelonLogger.Error($"[GameCheats] Action error: {ex}");
            }
        }

        if (Math.Abs(Time.timeScale - ModState.GameSpeed) > 0.01f)
            Time.timeScale = ModState.GameSpeed;

        GameAPP.developerMode = ModState.DeveloperMode;

        // Money rain (works in menus too, since coins are a global value).
        if (ModState.MoneyRain && ModState.MoneyRainPerSecond > 0)
        {
            _moneyRainTimer += Time.unscaledDeltaTime;
            if (_moneyRainTimer >= 1f)
            {
                _moneyRainTimer = 0f;
                try
                {
                    GameAPP.theMoneyCount += ModState.MoneyRainPerSecond;
                    if (Il2CppZenGarden.GardenUI.Instance != null)
                        Il2CppZenGarden.GardenUI.Instance.coinCount =
                            (int)Math.Min(int.MaxValue, GameAPP.theMoneyCount);
                }
                catch { }
            }
        }
        else
        {
            _moneyRainTimer = 0f;
        }

        // Sprite preview cache (main-thread Unity API access)
        SpriteCache.Tick();

        var garden = Il2CppZenGarden.GardenUI.Instance;
        ModState.InZenGarden = garden != null && garden.gameObject.activeInHierarchy;

        var board = Board.Instance;
        if (board == null)
        {
            ModState.InBoard = false;
            return;
        }

        ModState.InBoard = true;
        ModState.BoardRows = Math.Max(1, board.rowNum);
        ModState.BoardCols = Math.Max(1, board.columnNum);
        ModState.CurrentWave = board.theWave;
        ModState.MaxWave = board.theMaxWave;

        var mouse = Mouse.Instance;
        if (mouse != null)
        {
            ModState.MouseRow = mouse.theMouseRow;
            ModState.MouseCol = mouse.theMouseColumn;
        }

        // Infinite Sun
        if (ModState.InfiniteSun && board.theSun < ModState.TargetSun)
        {
            board.theSun = ModState.TargetSun;
            InGameUI.Instance?.UpdateSunDisplay();
        }
        ModState.CurrentSun = board.theSun;

        // Board & Economy Multipliers (always written so toggling back restores them)
        board.sunEfficiency = ModState.SunEfficiencyMultiplier;
        board.moneyEfficiency = ModState.MoneyEfficiencyMultiplier;
        board.bulletStrikeMultiplier = ModState.OneHitKillBullets
            ? 999999f
            : ModState.BulletDamageMultiplier;

        // Show HP bars, Pause Wave, Remove Fog
        board.showZombieHealth = ModState.ShowHealthBars;
        board.showPlantHealth = ModState.ShowHealthBars ? 1 : 0;
        board.eventWaveCountdownPaused = ModState.PauseWaveTimer;
        if (ModState.RemoveFog && board.fog != null && board.fog.activeSelf)
            board.fog.SetActive(false);

        // Auto-respawn Lawnmowers
        if (ModState.AutoRespawnLawnmowers && board.mowerArray != null && board.mowerArray.Count < board.rowNum)
        {
            try
            {
                if (board.roadType != null)
                    CreateMower.Instance?.SetMowers(board.roadType);
            }
            catch { }
        }

        // Odyssey plants everywhere
        if (ModState.OdysseyEverywhere)
        {
            var tag = board.boardTag;
            tag.enableTravelPlant = true;
            tag.enableAllTravelPlant = true;
            tag.enableTravelBuff = true;
            board.boardTag = tag;
        }

        // No plant cooldown & No sun cost
        if (ModState.NoPlantCooldown)
            board.freeCD = true;

        // --- Board limit bypasses ---
        // Capture the level's original limits the first time we see this board.
        if (_capturedBoardPtr != board.Pointer)
        {
            _capturedBoardPtr = board.Pointer;
            _origLimPlantCount = board.theLimPlantCount;
            _origCardCountLimit = board.cardCountLimit;
            _origAutoNextWave = board.autoNextWaveEnabled;
        }

        board.theLimPlantCount = ModState.NoPlantLimit ? 9999 : _origLimPlantCount;

        board.cardCountLimit = ModState.MaxCardSlots ? 99 : _origCardCountLimit;
        if (ModState.MaxCardSlots)
        {
            try
            {
                var csm = InGameUI.Instance?.CardSlotManager;
                if (csm != null)
                    csm.SetMaxCardCount(CardSlotManager.MaxSlotCount);
            }
            catch { }
        }

        board.autoNextWaveEnabled = ModState.AutoNextWave || _origAutoNextWave;

        var ui = InGameUI.Instance;
        if (ui != null && ui.cards != null)
        {
            foreach (var card in ui.cards)
            {
                if (card == null) continue;
                if (ModState.NoPlantCooldown)
                {
                    card.CD = card.fullCD;
                    card.isAvailable = true;
                    card.disabled = false;
                }
                if (ModState.NoSunCost)
                {
                    card.theSeedCost = 0;
                    card.snowAddCost = false;
                    card.nightAddCost = false;
                }
            }
        }

        // No tool cooldown
        if (ModState.NoToolCooldown)
        {
            ResetTool(Shovel.Instance);
            ResetTool(Glove.Instance);
            ResetTool(Hammer.Instance);
        }

        // Auto-collect sun, coins, dropped cards
        if (ModState.AutoCollectSunAndCoins)
        {
            foreach (var sun in UnityEngine.Object.FindObjectsOfType<CoinSun>())
                if (sun != null && sun.gameObject.activeInHierarchy) sun.Die();
            foreach (var coin in UnityEngine.Object.FindObjectsOfType<CoinMoney>())
                if (coin != null && coin.gameObject.activeInHierarchy) coin.Die();
        }
        if (ModState.AutoCollectCards)
        {
            foreach (var dc in UnityEngine.Object.FindObjectsOfType<DroppedCard>())
                if (dc != null && dc.gameObject.activeInHierarchy) dc.OnMouseDown();
        }

        // Plants update
        var plants = board.boardEntity?.plants;
        if (plants != null)
        {
            ModState.ActivePlantsCount = plants.Count;

            // --- INSANE FIRE RATE BYPASS ---
            // Accumulate fractional volleys so the configured rate is frame-rate
            // independent, then fire each shooter directly via Shooter.Shoot1().
            int fireVolleys = 0;
            if (ModState.InsaneFireRate)
            {
                bool zombiesPresent = board.zombieArray != null && board.zombieArray.Count > 0;
                if (!ModState.FireRateOnlyWithZombies || zombiesPresent)
                {
                    float rate = Math.Clamp(ModState.FireRateShotsPerSecond, 1f, 1000f);
                    _fireRateAccumulator += Time.deltaTime * rate;
                    fireVolleys = (int)_fireRateAccumulator;
                    _fireRateAccumulator -= fireVolleys;
                    if (fireVolleys > ModState.FireRateMaxVolleysPerFrame)
                        fireVolleys = ModState.FireRateMaxVolleysPerFrame;
                }
                else
                {
                    _fireRateAccumulator = 0f;
                }
            }

            bool prevSuppressSound = ModState.SuppressSound;
            if (fireVolleys > 0 && ModState.FireRateSoundSuppress)
                ModState.SuppressSound = true;

            bool doAutoUpgrade = false;
            if (ModState.AutoMaxUpgradePlants)
            {
                _autoUpgradeTimer += Time.unscaledDeltaTime;
                if (_autoUpgradeTimer >= 0.5f)
                {
                    _autoUpgradeTimer = 0f;
                    doAutoUpgrade = true;
                }
            }

            for (int i = 0; i < plants.Count; i++)
            {
                var p = plants[i];
                if (p == null) continue;

                // Insane fire rate: bypass the animation-event burst limiter entirely.
                if (fireVolleys > 0)
                    FireInsane(p, fireVolleys);

                if (ModState.NoPlantDamage)
                {
                    p.invincible = true;
                    p.uncrashable = true;
                    p.undead = true;
                }

                if (ModState.PlantRapidFire)
                {
                    p.thePlantAttackCountDown = Math.Min(p.thePlantAttackCountDown, 0.01f);
                    p.thePlantProduceCountDown = Math.Min(p.thePlantProduceCountDown, 0.01f);
                }

                if (doAutoUpgrade && p.theLevel < 10)
                {
                    try { p.Upgrade(p.theLevel + 1, true, false); } catch { }
                }

                if (ModState.PlantSuperSkills && Time.frameCount % 60 == 0)
                {
                    try { p.SuperSkill(); } catch { }
                }

                if (!_plantBaseStats.TryGetValue(p.Pointer, out var baseStats))
                {
                    baseStats = new PlantBaseStats(
                        Math.Max(1, p.thePlantMaxHealth),
                        p.attackDamage,
                        p.thePlantAttackInterval,
                        p.thePlantProduceInterval,
                        p.thePlantSpeed);
                    _plantBaseStats[p.Pointer] = baseStats;
                }

                if (ModState.HugePlantHealth)
                {
                    p.thePlantMaxHealth = ModState.HugePlantHealthValue;
                    p.thePlantHealth = ModState.HugePlantHealthValue;
                }
                else if (Math.Abs(ModState.PlantHealthMultiplier - 1.0f) > 0.01f)
                {
                    int targetMax = (int)Math.Clamp((double)baseStats.MaxHp * ModState.PlantHealthMultiplier, 1, int.MaxValue);
                    if (p.thePlantMaxHealth != targetMax)
                    {
                        float ratio = p.thePlantMaxHealth > 0 ? (float)p.thePlantHealth / p.thePlantMaxHealth : 1f;
                        p.thePlantMaxHealth = targetMax;
                        p.thePlantHealth = Math.Max(1, (int)(targetMax * Math.Clamp(ratio, 0f, 1f)));
                    }
                }

                if (Math.Abs(ModState.PlantDamageMultiplier - 1.0f) > 0.01f && baseStats.AttackDamage > 0)
                    p.attackDamage = (int)Math.Clamp((double)baseStats.AttackDamage * ModState.PlantDamageMultiplier, 1, int.MaxValue);

                if (Math.Abs(ModState.PlantAttackSpeedMultiplier - 1.0f) > 0.01f)
                {
                    float spd = Math.Max(0.1f, ModState.PlantAttackSpeedMultiplier);
                    if (baseStats.AttackInterval > 0f)
                        p.thePlantAttackInterval = Math.Max(0.02f, baseStats.AttackInterval / spd);
                    if (baseStats.ProduceInterval > 0f)
                        p.thePlantProduceInterval = Math.Max(0.05f, baseStats.ProduceInterval / spd);
                    p.thePlantSpeed = baseStats.Speed * spd;
                }

                if (Math.Abs(ModState.PlantSizeMultiplier - 1.0f) > 0.02f)
                    p.transform.localScale = Vector3.one * ModState.PlantSizeMultiplier;
            }

            ModState.SuppressSound = prevSuppressSound;
        }

        // Zombies update
        var zombies = board.zombieArray;
        if (zombies != null)
        {
            ModState.ActiveZombiesCount = zombies.Count;
            for (int i = 0; i < zombies.Count; i++)
            {
                var z = zombies[i];
                if (z == null || z.beforeDying) continue;

                if (!_zombieBaseStats.TryGetValue(z.Pointer, out var baseStats))
                {
                    baseStats = new ZombieBaseStats(
                        Math.Max(1, z.theMaxHealth),
                        z.theFirstArmorMaxHealth,
                        z.theSecondArmorMaxHealth,
                        z.theOriginSpeed > 0 ? z.theOriginSpeed : z.theSpeed,
                        z.theAttackDamage);
                    _zombieBaseStats[z.Pointer] = baseStats;
                }

                if (ModState.OneHitKillZombies)
                {
                    z.theHealth = Math.Min(z.theHealth, 1);
                    z.theFirstArmorHealth = 0;
                    z.theSecondArmorHealth = 0;
                }
                else
                {
                    if (Math.Abs(ModState.ZombieHealthMultiplier - 1.0f) > 0.01f)
                    {
                        long targetMax = (long)Math.Clamp((double)baseStats.MaxHp * ModState.ZombieHealthMultiplier, 1, long.MaxValue);
                        if (z.theMaxHealth != targetMax)
                        {
                            double ratio = z.theMaxHealth > 0 ? (double)z.theHealth / z.theMaxHealth : 1.0;
                            z.theMaxHealth = targetMax;
                            z.theHealth = Math.Max(1, (long)(targetMax * Math.Clamp(ratio, 0.0, 1.0)));
                        }
                    }

                    if (ModState.ZombieNoArmor)
                    {
                        z.theFirstArmorMaxHealth = 0;
                        z.theSecondArmorMaxHealth = 0;
                        z.theFirstArmorHealth = 0;
                        z.theSecondArmorHealth = 0;
                    }
                    else if (Math.Abs(ModState.ZombieArmorMultiplier - 1.0f) > 0.01f)
                    {
                        if (baseStats.Armor1 > 0)
                        {
                            int a1 = (int)Math.Clamp((double)baseStats.Armor1 * ModState.ZombieArmorMultiplier, 0, int.MaxValue);
                            if (z.theFirstArmorMaxHealth != a1)
                            {
                                z.theFirstArmorMaxHealth = a1;
                                z.theFirstArmorHealth = Math.Min(z.theFirstArmorHealth, a1);
                            }
                        }
                        if (baseStats.Armor2 > 0)
                        {
                            int a2 = (int)Math.Clamp((double)baseStats.Armor2 * ModState.ZombieArmorMultiplier, 0, int.MaxValue);
                            if (z.theSecondArmorMaxHealth != a2)
                            {
                                z.theSecondArmorMaxHealth = a2;
                                z.theSecondArmorHealth = Math.Min(z.theSecondArmorHealth, a2);
                            }
                        }
                    }
                }

                if (ModState.FreezeAllZombies)
                    z.theSpeed = 0f;
                else if (Math.Abs(ModState.ZombieSpeedMultiplier - 1.0f) > 0.01f)
                    z.theSpeed = baseStats.Speed * ModState.ZombieSpeedMultiplier;

                if (ModState.ZombieNoAttack)
                    z.theAttackDamage = 0;
                else if (Math.Abs(ModState.ZombieDamageMultiplier - 1.0f) > 0.01f)
                    z.theAttackDamage = (int)Math.Clamp((double)baseStats.AttackDamage * ModState.ZombieDamageMultiplier, 0, int.MaxValue);

                if (Math.Abs(ModState.ZombieSizeMultiplier - 1.0f) > 0.02f)
                    z.transform.localScale = Vector3.one * ModState.ZombieSizeMultiplier;
            }
        }

        // Auto mind-control / auto-kill are applied after iteration so we never
        // mutate the zombie list while walking it.
        if (zombies != null && ModState.AutoMindControlZombies)
        {
            for (int i = 0; i < zombies.Count; i++)
            {
                var z = zombies[i];
                if (z == null || z.beforeDying || z.isMindControlled) continue;
                try { z.SetMindControl(0); } catch { }
            }
        }
        if (zombies != null && ModState.AutoKillZombies)
        {
            for (int i = zombies.Count - 1; i >= 0; i--)
            {
                var z = zombies[i];
                if (z == null || z.isMindControlled) continue;
                try { z.Die(0); } catch { }
            }
        }

        _cleanupTimer += Time.unscaledDeltaTime;
        if (_cleanupTimer > 15f)
        {
            _cleanupTimer = 0f;
            if (_plantBaseStats.Count > 2000) _plantBaseStats.Clear();
            if (_zombieBaseStats.Count > 2000) _zombieBaseStats.Clear();
        }
    }

    /// <summary>
    /// Directly fires a Shooter plant, bypassing the game's animation-event /
    /// burst-fire rate limiter. Shoot1() internally calls CreateBullet.SetBullet,
    /// so this spawns real, fully functional bullets.
    /// </summary>
    private static void FireInsane(Plant p, int volleys)
    {
        if (p == null || p.dying || p.thePlantHealth <= 0) return;
        if (p.shoot == null) return;

        Shooter? shooter;
        try { shooter = p.TryCast<Shooter>(); }
        catch { return; }
        if (shooter == null) return;

        if (ModState.FireRateGodMode)
        {
            p.invincible = true;
            p.uncrashable = true;
            p.undead = true;
        }

        for (int i = 0; i < volleys; i++)
        {
            try { shooter.Shoot1(); } catch { }
            if (ModState.FireRateAlsoShoot2)
            {
                try { shooter.Shoot2(); } catch { }
            }
        }
    }

    public static void SetSunExact(int value)
    {
        var board = Board.Instance;
        if (board == null) { ModState.StatusMessage = "Not in a level!"; return; }
        board.SetSun(Math.Max(0, value));
        InGameUI.Instance?.UpdateSunDisplay();
        ModState.StatusMessage = $"Sun set to {value:N0}.";
    }

    public static void SetMoneyExact(int value)
    {
        var board = Board.Instance;
        if (board == null) { ModState.StatusMessage = "Not in a level!"; return; }
        board.SetMoney(Math.Max(0, value));
        ModState.StatusMessage = $"Money set to {value:N0}.";
    }

    public static void MaxUpgradeAllPlants()
    {
        var plants = Board.Instance?.boardEntity?.plants;
        if (plants == null) { ModState.StatusMessage = "No plants to upgrade."; return; }
        int count = 0;
        for (int i = 0; i < plants.Count; i++)
        {
            var p = plants[i];
            if (p == null) continue;
            try { if (p.Upgrade(10, true, false)) count++; } catch { }
        }
        ModState.StatusMessage = $"Upgraded {count} plant(s) toward max level.";
    }

    public static void TriggerSuperSkills()
    {
        var plants = Board.Instance?.boardEntity?.plants;
        if (plants == null) { ModState.StatusMessage = "No plants to trigger."; return; }
        int count = 0;
        for (int i = 0; i < plants.Count; i++)
        {
            var p = plants[i];
            if (p == null) continue;
            try { if (p.SuperSkill()) count++; } catch { }
        }
        ModState.StatusMessage = $"Triggered super skills on {count} plant(s).";
    }

    public static void DoomAllRows()
    {
        var board = Board.Instance;
        if (board?.boardAction == null) { ModState.StatusMessage = "Not in a level!"; return; }
        int col = Math.Max(0, board.columnNum / 2);
        int rows = Math.Max(1, board.rowNum);
        for (int r = 0; r < rows; r++)
        {
            try
            {
                board.boardAction.SetDoom(col, r, false, Vector2.zero, 999999, null, true,
                    PlantType.Nothing, ParticleType.Doom);
            }
            catch { }
        }
        ModState.StatusMessage = $"Doom Shroom dropped on all {rows} rows!";
    }

    private static void ResetTool(InGameTool? tool)
    {
        if (tool == null) return;
        tool.CD = 0f;
        tool.eventCooldown = 0f;
        tool.avaliable = true;
    }

    // --- Multi-Place Pattern Engine ---

    public static List<(int col, int row)> GetPatternCoords(int centerCol, int centerRow, MultiPlacePattern pattern, int size, int spacing, int maxCols, int maxRows)
    {
        var coords = new HashSet<(int, int)>();
        int half = Math.Max(0, (size - 1) / 2);

        switch (pattern)
        {
            case MultiPlacePattern.Single:
                coords.Add((centerCol, centerRow));
                break;

            case MultiPlacePattern.HorizontalLine:
                for (int i = -half; i <= half; i++)
                    coords.Add((centerCol + i * spacing, centerRow));
                break;

            case MultiPlacePattern.VerticalLine:
                for (int i = -half; i <= half; i++)
                    coords.Add((centerCol, centerRow + i * spacing));
                break;

            case MultiPlacePattern.Cross:
                for (int i = -half; i <= half; i++)
                {
                    coords.Add((centerCol + i * spacing, centerRow));
                    coords.Add((centerCol, centerRow + i * spacing));
                }
                break;

            case MultiPlacePattern.XShape:
                for (int i = -half; i <= half; i++)
                {
                    coords.Add((centerCol + i * spacing, centerRow + i * spacing));
                    coords.Add((centerCol + i * spacing, centerRow - i * spacing));
                }
                break;

            case MultiPlacePattern.HollowBox:
                for (int dc = -half; dc <= half; dc++)
                    for (int dr = -half; dr <= half; dr++)
                        if (Math.Abs(dc) == half || Math.Abs(dr) == half || half == 0)
                            coords.Add((centerCol + dc * spacing, centerRow + dr * spacing));
                break;

            case MultiPlacePattern.FilledBox:
                for (int dc = -half; dc <= half; dc++)
                    for (int dr = -half; dr <= half; dr++)
                        coords.Add((centerCol + dc * spacing, centerRow + dr * spacing));
                break;

            case MultiPlacePattern.Checkerboard:
                for (int dc = -half; dc <= half; dc++)
                    for (int dr = -half; dr <= half; dr++)
                        if (((dc + dr) & 1) == 0)
                            coords.Add((centerCol + dc * spacing, centerRow + dr * spacing));
                break;

            case MultiPlacePattern.FullRow:
                for (int c = 0; c < maxCols; c += spacing)
                    coords.Add((c, centerRow));
                break;

            case MultiPlacePattern.FullColumn:
                for (int r = 0; r < maxRows; r += spacing)
                    coords.Add((centerCol, r));
                break;

            case MultiPlacePattern.EntireLawn:
                for (int r = 0; r < maxRows; r += spacing)
                    for (int c = 0; c < maxCols; c += spacing)
                        coords.Add((c, r));
                break;
        }

        return coords.Where(p => p.Item1 >= 0 && p.Item1 < maxCols && p.Item2 >= 0 && p.Item2 < maxRows).ToList();
    }

    public static void SpawnPattern(int centerCol, int centerRow, PlantType plantType)
    {
        var board = Board.Instance;
        if (board == null || CreatePlant.Instance == null)
        {
            ModState.StatusMessage = "Must be in a level (Board) to spawn plants!";
            return;
        }

        int maxCols = Math.Max(1, board.columnNum);
        int maxRows = Math.Max(1, board.rowNum);
        var coords = GetPatternCoords(centerCol, centerRow, ModState.Pattern, ModState.PatternSize, ModState.PatternSpacing, maxCols, maxRows);

        int count = 0;
        foreach (var (c, r) in coords)
        {
            var p = CreatePlant.Instance.SetPlant(c, r, plantType, null, Vector2.zero, true, true, null, null);
            if (p != null) count++;
        }
        ModState.StatusMessage = $"Multi-placed {count}/{coords.Count}x {plantType} ({ModState.Pattern}).";
    }

    public static void SpawnPatternAtMouse()
    {
        if (Mouse.Instance == null || PlantValues.Length == 0) return;
        int col = Math.Clamp(Mouse.Instance.theMouseColumn, 0, Math.Max(0, ModState.BoardCols - 1));
        int row = Math.Clamp(Mouse.Instance.theMouseRow, 0, Math.Max(0, ModState.BoardRows - 1));
        var pt = PlantValues[Math.Clamp(ModState.SelectedPlantIndex, 0, PlantValues.Length - 1)];
        SpawnPattern(col, row, pt);
    }

    public static void FillLawnWithSelectedPlant()
    {
        if (Board.Instance == null || PlantValues.Length == 0) return;
        var pt = PlantValues[Math.Clamp(ModState.SelectedPlantIndex, 0, PlantValues.Length - 1)];
        var prev = ModState.Pattern;
        var prevSp = ModState.PatternSpacing;
        ModState.Pattern = MultiPlacePattern.EntireLawn;
        ModState.PatternSpacing = 1;
        SpawnPattern(0, 0, pt);
        ModState.Pattern = prev;
        ModState.PatternSpacing = prevSp;
    }

    public static void SpawnInZenGarden(int col, int row, PlantType plantType)
    {
        var garden = Il2CppZenGarden.GardenUI.Instance;
        if (garden == null)
        {
            ModState.StatusMessage = "Open Zen Garden first!";
            return;
        }
        CreatePlant.SetPlantInGarden(col, row, plantType, null, false, true, true);
        ModState.StatusMessage = $"Spawned {plantType} in Zen Garden at ({col}, {row}).";
    }

    public static void SpawnZombie(int row, float x, ZombieType zombieType, bool mindControlled, int count = 1)
    {
        if (Board.Instance == null || CreateZombie.Instance == null)
        {
            ModState.StatusMessage = "Must be in a level (Board) to spawn zombies!";
            return;
        }
        int spawned = 0;
        for (int i = 0; i < count; i++)
        {
            var z = CreateZombie.Instance.SetZombie(row, zombieType, x + i * 0.25f, mindControlled, true);
            if (z != null) spawned++;
        }
        ModState.StatusMessage = $"Spawned {spawned}x {zombieType} at row {row}, x={x:F1}.";
    }

    public static void SpawnZombieAtMouse()
    {
        if (Mouse.Instance == null || ZombieValues.Length == 0) return;
        int row = Math.Clamp(Mouse.Instance.theMouseRow, 0, Math.Max(0, ModState.BoardRows - 1));
        float x = Mouse.Instance.mouseX;
        var zt = ZombieValues[Math.Clamp(ModState.SelectedZombieIndex, 0, ZombieValues.Length - 1)];
        SpawnZombie(row, x, zt, ModState.SpawnMindControlledZombie, ModState.ZombieSpawnCount);
    }

    /// <summary>Spawn a single plant type at the current plant spawn point.</summary>
    public static void SpawnPlantType(PlantType plantType)
    {
        var board = Board.Instance;
        if (board == null || CreatePlant.Instance == null)
        {
            ModState.StatusMessage = "Must be in a level (Board) to spawn plants!";
            return;
        }

        int col = Math.Clamp(ModState.SpawnCol, 0, Math.Max(0, board.columnNum - 1));
        int row = Math.Clamp(ModState.SpawnRow, 0, Math.Max(0, board.rowNum - 1));
        var p = CreatePlant.Instance.SetPlant(col, row, plantType, null, Vector2.zero, true, true, null, null);
        ModState.StatusMessage = p != null
            ? $"Spawned {plantType} at ({col}, {row})."
            : $"Could not spawn {plantType}.";
    }

    /// <summary>Spawn a single zombie type at the current zombie spawn point.</summary>
    public static void SpawnZombieType(ZombieType zombieType)
    {
        SpawnZombie(
            Math.Clamp(ModState.ZombieSpawnRow, 0, Math.Max(0, ModState.BoardRows - 1)),
            ModState.ZombieSpawnX,
            zombieType,
            ModState.SpawnMindControlledZombie,
            Math.Max(1, ModState.ZombieSpawnCount));
    }

    public static void SpawnRandomPlant()
    {
        if (PlantValues.Length == 0) return;
        var type = PlantValues[UnityEngine.Random.Range(0, PlantValues.Length)];
        SpawnPlantType(type);
    }

    public static void SpawnRandomZombie()
    {
        if (ZombieValues.Length == 0) return;
        var type = ZombieValues[UnityEngine.Random.Range(0, ZombieValues.Length)];
        SpawnZombieType(type);
    }

    /// <summary>Spawn one of every plant type, distributed across the lawn.</summary>
    public static void SpawnAllPlantTypes()
    {
        var board = Board.Instance;
        if (board == null || CreatePlant.Instance == null)
        {
            ModState.StatusMessage = "Must be in a level (Board) to spawn plants!";
            return;
        }

        int cols = Math.Max(1, board.columnNum);
        int rows = Math.Max(1, board.rowNum);
        int count = 0;
        for (int i = 0; i < PlantValues.Length; i++)
        {
            int r = i % rows;
            int c = (i / rows) % cols;
            try
            {
                var p = CreatePlant.Instance.SetPlant(c, r, PlantValues[i], null, Vector2.zero, true, true, null, null);
                if (p != null) count++;
            }
            catch { }
        }
        ModState.StatusMessage = $"Spawned {count}/{PlantValues.Length} plant types across the lawn.";
    }

    /// <summary>Spawn one of every zombie type, spread across the rows.</summary>
    public static void SpawnAllZombieTypes()
    {
        var board = Board.Instance;
        if (board == null || CreateZombie.Instance == null)
        {
            ModState.StatusMessage = "Must be in a level (Board) to spawn zombies!";
            return;
        }

        int rows = Math.Max(1, board.rowNum);
        int count = 0;
        for (int i = 0; i < ZombieValues.Length; i++)
        {
            int r = i % rows;
            float x = 8.5f + (i / rows) * 0.55f;
            try
            {
                var z = CreateZombie.Instance.SetZombie(r, ZombieValues[i], x, ModState.SpawnMindControlledZombie, true);
                if (z != null) count++;
            }
            catch { }
        }
        ModState.StatusMessage = $"Spawned {count}/{ZombieValues.Length} zombie types.";
    }

    public static void KillZombiesOfType(ZombieType zombieType)
    {
        var zombies = Board.Instance?.zombieArray;
        if (zombies == null) { ModState.StatusMessage = "Not in a level!"; return; }
        int count = 0;
        for (int i = zombies.Count - 1; i >= 0; i--)
        {
            var z = zombies[i];
            if (z == null || z.beforeDying) continue;
            if (z.theZombieType != zombieType) continue;
            try { z.Die(0); count++; } catch { }
        }
        ModState.StatusMessage = $"Killed {count}x {zombieType}.";
    }

    public static void MindControlZombiesOfType(ZombieType zombieType)
    {
        var zombies = Board.Instance?.zombieArray;
        if (zombies == null) { ModState.StatusMessage = "Not in a level!"; return; }
        int count = 0;
        for (int i = 0; i < zombies.Count; i++)
        {
            var z = zombies[i];
            if (z == null || z.beforeDying || z.isMindControlled) continue;
            if (z.theZombieType != zombieType) continue;
            try { z.SetMindControl(0); count++; } catch { }
        }
        ModState.StatusMessage = $"Mind-controlled {count}x {zombieType}.";
    }

    public static void NukeAtMouse()
    {
        var board = Board.Instance;
        var mouse = Mouse.Instance;
        if (board?.boardAction == null || mouse == null) return;
        int row = Math.Clamp(mouse.theMouseRow, 0, Math.Max(0, board.rowNum - 1));
        var pos = new Vector2(mouse.mouseX, mouse.mouseY);
        board.boardAction.CreateCherryExplode(pos, row, CherryBombType.Normal, 999999, PlantType.CherryBomb, null, true);
        ModState.StatusMessage = $"Cherry Nuke dropped at row {row}!";
    }

    public static void FreezeBoardNow()
    {
        var board = Board.Instance;
        if (board?.boardAction == null) return;
        board.boardAction.CreateFreeze(Vector2.zero, 15.0f, true);
        ModState.StatusMessage = "Froze entire board for 15s!";
    }

    public static void FireAllRows()
    {
        var board = Board.Instance;
        if (board?.boardAction == null) return;
        for (int r = 0; r < board.rowNum; r++)
            board.boardAction.CreateFireLine(r, 99999, false, false, true, null, PlantType.Jalapeno);
        ModState.StatusMessage = $"Jalapeno Fire Line across all {board.rowNum} rows!";
    }

    public static void FinishCurrentGame()
    {
        var board = Board.Instance;
        if (board == null)
        {
            ModState.StatusMessage = "Not currently in a level!";
            return;
        }
        if (board.boardVicotry != null)
        {
            board.boardVicotry.Win();
            ModState.StatusMessage = "Triggered Board Victory!";
            return;
        }
        KillAllZombies();
        board.theWave = board.theMaxWave;
        ModState.StatusMessage = "Cleared zombies & jumped to final wave.";
    }

    public static void UnlockAllInSave()
    {
        foreach (var pt in PlantValues)
        {
            try { PlantDataManager.SetPlantUnlock(pt); } catch { }
        }
        PlantDataManager.UpdateUnlockStatus();

        var save = SaveInfo.Instance;
        if (save != null)
        {
            try
            {
                var data = save.CapturePlayerData();
                if (data != null)
                {
                    if (data.advLevelCompleted != null)
                        for (int i = 0; i < data.advLevelCompleted.Length; i++) data.advLevelCompleted[i] = true;
                    if (data.clgLevelCompleted != null)
                        for (int i = 0; i < data.clgLevelCompleted.Length; i++) data.clgLevelCompleted[i] = true;
                    if (data.IZLevelCompleted != null)
                        for (int i = 0; i < data.IZLevelCompleted.Length; i++) data.IZLevelCompleted[i] = true;
                    if (data.survivalLevelCompleted != null)
                        for (int i = 0; i < data.survivalLevelCompleted.Length; i++) data.survivalLevelCompleted[i] = true;
                    data.advLevel = Math.Max(data.advLevel, 45);
                    data.newAdvArrivedLevel = Math.Max(data.newAdvArrivedLevel, 45);
                    save.ApplyPlayerData(data, false);
                    save.SavePlayerData();
                }
            }
            catch (Exception ex)
            {
                MelonLogger.Warning($"[GameCheats] Save unlock partial: {ex.Message}");
            }
        }
        ModState.StatusMessage = "Unlocked all plants & levels!";
    }

    public static void UnlockAllOdyssey()
    {
        var tm = TravelMgr.Instance;
        if (tm != null)
        {
            foreach (var u in Enum.GetValues<TravelUnlocks>())
            {
                try { tm.UnlockPlant(u); } catch { }
            }
        }
        ModState.StatusMessage = "Unlocked all Odyssey plants in TravelMgr!";
    }

    public static void GrantAllOdysseyBuffs()
    {
        var tm = TravelMgr.Instance;
        if (tm == null)
        {
            ModState.StatusMessage = "TravelMgr not active (enter Odyssey/Travel mode first).";
            return;
        }
        int added = 0;
        foreach (var b in Enum.GetValues<AdvBuff>())
        {
            try { tm.GetNormalBuff(b); added++; } catch { }
        }
        foreach (var u in Enum.GetValues<UltiBuff>())
        {
            try { tm.GetUltiBuff(u, true); added++; } catch { }
        }
        ModState.StatusMessage = $"Granted {added} Odyssey buffs!";
    }

    public static void KillAllZombies()
    {
        var board = Board.Instance;
        if (board?.zombieArray == null) return;
        int count = 0;
        for (int i = board.zombieArray.Count - 1; i >= 0; i--)
        {
            var z = board.zombieArray[i];
            if (z != null && !z.isMindControlled)
            {
                z.Die(0);
                count++;
            }
        }
        ModState.StatusMessage = $"Killed {count} zombies.";
    }

    public static void MindControlAllZombies()
    {
        var board = Board.Instance;
        if (board?.zombieArray == null) return;
        int count = 0;
        for (int i = 0; i < board.zombieArray.Count; i++)
        {
            var z = board.zombieArray[i];
            if (z != null && !z.isMindControlled)
            {
                z.SetMindControl(0);
                count++;
            }
        }
        ModState.StatusMessage = $"Mind-controlled {count} zombies!";
    }

    public static void ClearAllPlants()
    {
        var plants = Board.Instance?.boardEntity?.plants;
        if (plants == null) return;
        int count = 0;
        for (int i = plants.Count - 1; i >= 0; i--)
        {
            var p = plants[i];
            if (p != null)
            {
                p.Die(Plant.DieReason.BySelf);
                count++;
            }
        }
        ModState.StatusMessage = $"Cleared {count} plants from the board.";
    }

    public static void HealAllPlants()
    {
        var plants = Board.Instance?.boardEntity?.plants;
        if (plants == null) return;
        for (int i = 0; i < plants.Count; i++)
        {
            var p = plants[i];
            if (p != null)
            {
                p.thePlantHealth = p.thePlantMaxHealth;
                p.UpdateText();
            }
        }
        ModState.StatusMessage = $"Healed {plants.Count} plants to full HP!";
    }

    public static void SetHugeHealthAllPlants()
    {
        var plants = Board.Instance?.boardEntity?.plants;
        if (plants == null) return;
        for (int i = 0; i < plants.Count; i++)
        {
            var p = plants[i];
            if (p != null)
            {
                p.thePlantMaxHealth = ModState.HugePlantHealthValue;
                p.thePlantHealth = ModState.HugePlantHealthValue;
                p.UpdateText();
            }
        }
        ModState.StatusMessage = $"Set {plants.Count} plants to {ModState.HugePlantHealthValue:N0} HP!";
    }

    public static void TriggerNextWave()
    {
        var board = Board.Instance;
        if (board == null) return;
        board.StartNextWave();
        ModState.StatusMessage = $"Triggered wave {board.theWave}/{board.theMaxWave}.";
    }

    public static void JumpToFinalWave()
    {
        var board = Board.Instance;
        if (board == null) return;
        board.theWave = Math.Max(0, board.theMaxWave - 1);
        board.StartNextWave();
        ModState.StatusMessage = $"Jumped to final wave ({board.theWave}/{board.theMaxWave})!";
    }

    public static void AddMoney(long amount)
    {
        GameAPP.theMoneyCount += amount;
        if (Il2CppZenGarden.GardenUI.Instance != null)
            Il2CppZenGarden.GardenUI.Instance.coinCount += (int)amount;
        ModState.StatusMessage = $"Added {amount:N0} coins!";
    }

    // --- Harmony Patches ---
    private static class Patches
    {
        [HarmonyPatch(typeof(PlantDataManager), nameof(PlantDataManager.IsUnlocked))]
        [HarmonyPrefix]
        private static bool Prefix_IsUnlocked(ref bool __result)
        {
            if (!ModState.UnlockAllPlants) return true;
            __result = true;
            return false;
        }

        [HarmonyPatch(typeof(PlantDataManager), nameof(PlantDataManager.CheckIfPlantUnlock))]
        [HarmonyPrefix]
        private static bool Prefix_CheckIfPlantUnlock(ref bool __result)
        {
            if (!ModState.UnlockAllPlants) return true;
            __result = true;
            return false;
        }

        [HarmonyPatch(typeof(SeedLibrary), nameof(SeedLibrary.IsUnlockedForCardLibrary))]
        [HarmonyPrefix]
        private static bool Prefix_SeedLibraryUnlocked(ref bool __result)
        {
            if (!ModState.UnlockAllPlants) return true;
            __result = true;
            return false;
        }

        [HarmonyPatch(typeof(AdvantureConfig), nameof(AdvantureConfig.CheckPlantUnlock))]
        [HarmonyPrefix]
        private static bool Prefix_AdvUnlock(ref bool __result)
        {
            if (!ModState.UnlockAllPlants) return true;
            __result = true;
            return false;
        }

        [HarmonyPatch(typeof(CreatePlant), nameof(CreatePlant.LimTravel))]
        [HarmonyPrefix]
        private static bool Prefix_LimTravel(ref bool __result)
        {
            if (!ModState.OdysseyEverywhere) return true;
            __result = false;
            return false;
        }

        [HarmonyPatch(typeof(TravelMgr), nameof(TravelMgr.WeakUltiPlantBuffUnlock))]
        [HarmonyPrefix]
        private static bool Prefix_WeakUlti(ref bool __result)
        {
            if (!ModState.OdysseyEverywhere) return true;
            __result = true;
            return false;
        }

        [HarmonyPatch(typeof(TravelMgr), nameof(TravelMgr.StrongUltiPlantBuffUnlock))]
        [HarmonyPrefix]
        private static bool Prefix_StrongUlti(ref bool __result)
        {
            if (!ModState.OdysseyEverywhere) return true;
            __result = true;
            return false;
        }

        [HarmonyPatch(typeof(CreatePlant), nameof(CreatePlant.CheckBox))]
        [HarmonyPrefix]
        private static bool Prefix_CheckBox(ref bool __result)
        {
            if (!ModState.SpawnAnywhere) return true;
            __result = true;
            return false;
        }

        [HarmonyPatch(typeof(CreatePlant), nameof(CreatePlant.Lim))]
        [HarmonyPrefix]
        private static bool Prefix_Lim(ref bool __result)
        {
            if (!ModState.SpawnAnywhere) return true;
            __result = false;
            return false;
        }

        [HarmonyPatch(typeof(Plant), nameof(Plant.TakeDamage))]
        [HarmonyPrefix]
        private static bool Prefix_PlantTakeDamage() => !ModState.NoPlantDamage;

        [HarmonyPatch(typeof(Plant), nameof(Plant.RealTakeDamage))]
        [HarmonyPrefix]
        private static bool Prefix_PlantRealTakeDamage() => !ModState.NoPlantDamage;

        [HarmonyPatch(typeof(Plant), nameof(Plant.DecreaseHealth))]
        [HarmonyPrefix]
        private static bool Prefix_PlantDecreaseHealth() => !ModState.NoPlantDamage;

        [HarmonyPatch(typeof(Plant), nameof(Plant.Crashed))]
        [HarmonyPrefix]
        private static bool Prefix_PlantCrashed() => !ModState.NoPlantDamage;

        [HarmonyPatch(typeof(InGameTool), nameof(InGameTool.CDUpdate))]
        [HarmonyPostfix]
        private static void Postfix_ToolCDUpdate(InGameTool __instance)
        {
            if (!ModState.NoToolCooldown || __instance == null) return;
            __instance.CD = 0f;
            __instance.eventCooldown = 0f;
            __instance.avaliable = true;
        }

        // Mute only the bullet-spawn sounds while our insane-fire loop is running.
        [HarmonyPatch(typeof(GameAPP), "PlaySound", new Type[] { typeof(int), typeof(float), typeof(float) })]
        [HarmonyPrefix]
        private static bool Prefix_PlaySound() => !ModState.SuppressSound;

        // Stop the wave spawner entirely when requested.
        [HarmonyPatch(typeof(BoardSpawner), nameof(BoardSpawner.SummonZombies))]
        [HarmonyPrefix]
        private static bool Prefix_SummonZombies() => !ModState.DisableZombieSpawn;
    }
}
