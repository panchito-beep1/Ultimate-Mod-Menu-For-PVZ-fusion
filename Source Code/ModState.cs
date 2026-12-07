using System.Collections.Concurrent;
using System.Text.Json;
using MelonLoader;

namespace PVZFusionModMenu;

public enum MultiPlacePattern
{
    Single = 0,
    HorizontalLine = 1,
    VerticalLine = 2,
    Cross = 3,
    XShape = 4,
    HollowBox = 5,
    FilledBox = 6,
    Checkerboard = 7,
    FullRow = 8,
    FullColumn = 9,
    EntireLawn = 10
}

public static class ModState
{
    public static bool MenuOpen = true;
    public static readonly ConcurrentQueue<Action> MainThreadActions = new();

    // --- Sun & Economy ---
    public static bool InfiniteSun = false;
    public static int TargetSun = 99999;
    public static bool NoSunCost = false;
    public static bool AutoCollectSunAndCoins = false;
    public static bool AutoCollectCards = false;
    public static bool MoneyRain = false;
    public static int MoneyRainPerSecond = 1000;

    // --- Cooldowns & Unlocks ---
    public static bool NoPlantCooldown = false;
    public static bool NoToolCooldown = false;
    public static bool UnlockAllPlants = false;
    public static bool OdysseyEverywhere = false;
    public static bool DeveloperMode = false;

    // --- Placement, Multi-Place & Garden ---
    public static bool SpawnAnywhere = false;
    public static int SelectedPlantIndex = 0;
    public static string PlantSearchFilter = "";
    public static int SpawnRow = 0;
    public static int SpawnCol = 0;
    public static bool SpawnAtMouseHotkey = true;
    public static MultiPlacePattern Pattern = MultiPlacePattern.Single;
    public static int PatternSize = 3;
    public static int PatternSpacing = 1;

    // --- Plant Modifiers & Multipliers ---
    public static bool NoPlantDamage = false;
    public static bool HugePlantHealth = false;
    public static int HugePlantHealthValue = 999_999_999;
    public static bool PlantRapidFire = false;
    public static float PlantHealthMultiplier = 1.0f;
    public static float PlantDamageMultiplier = 1.0f;
    public static float PlantAttackSpeedMultiplier = 1.0f;
    public static float PlantSizeMultiplier = 1.0f;

    // --- Zombie Modifiers & Multipliers ---
    public static float ZombieHealthMultiplier = 1.0f;
    public static float ZombieArmorMultiplier = 1.0f;
    public static float ZombieSpeedMultiplier = 1.0f;
    public static float ZombieDamageMultiplier = 1.0f;
    public static float ZombieSizeMultiplier = 1.0f;
    public static bool FreezeAllZombies = false;
    public static bool OneHitKillZombies = false;

    // --- Board / Economy Multipliers ---
    public static float SunEfficiencyMultiplier = 1.0f;
    public static float MoneyEfficiencyMultiplier = 1.0f;
    public static float BulletDamageMultiplier = 1.0f;

    // --- Zombie Spawner ---
    public static int SelectedZombieIndex = 0;
    public static string ZombieSearchFilter = "";
    public static int ZombieSpawnRow = 0;
    public static float ZombieSpawnX = 9.0f;
    public static bool SpawnMindControlledZombie = false;
    public static int ZombieSpawnCount = 1;

    // --- World / Board ---
    public static float GameSpeed = 1.0f;
    public static float FastSpeedPreset = 3.0f;
    public static bool ShowHealthBars = false;
    public static bool PauseWaveTimer = false;
    public static bool RemoveFog = false;
    public static bool AutoRespawnLawnmowers = false;

    // --- INSANE FIRE RATE BYPASS ---
    // Directly invokes Shooter.Shoot1() on every shooter plant, completely
    // bypassing the animation-event / burst-fire rate limiter.
    public static bool InsaneFireRate = false;
    public static float FireRateShotsPerSecond = 120f;   // volleys per second (per plant)
    public static int FireRateMaxVolleysPerFrame = 25;   // safety cap
    public static bool FireRateAlsoShoot2 = false;       // also call Shoot2()
    public static bool FireRateSoundSuppress = true;     // mute the bullet-spawn sounds
    public static bool FireRateOnlyWithZombies = true;   // only fire while zombies exist
    public static bool FireRateGodMode = false;          // keep shooters alive while firing

    // --- Combat / Bypasses ---
    public static bool OneHitKillBullets = false;
    public static bool AutoKillZombies = false;
    public static bool AutoMindControlZombies = false;
    public static bool ZombieNoAttack = false;
    public static bool ZombieNoArmor = false;
    public static bool AutoMaxUpgradePlants = false;
    public static bool PlantSuperSkills = false;

    // --- Board Bypasses ---
    public static bool NoPlantLimit = false;
    public static bool MaxCardSlots = false;
    public static bool AutoNextWave = false;
    public static bool DisableZombieSpawn = false;
    public static int CustomSun = 99999;
    public static int CustomMoney = 99999;

    // --- Sprite Previews ---
    public static bool ShowSprites = true;
    public static bool FlipSpriteY = false;
    public static float SpriteIconSize = 26f;
    public static bool SpriteCacheDirty = true;

    // --- Unified game search (Search & Spawn tab) ---
    public static string GameSearchFilter = "";
    public static bool SearchPlants = true;
    public static bool SearchZombies = true;

    // --- Internal runtime flags (not persisted) ---
    public static bool SuppressSound = false;

    // --- Custom Keybindings (Windows Virtual-Key Codes) ---
    public static int KeyToggleMenu = 0x2D;      // INSERT
    public static int KeyToggleMenuAlt = 0x70;   // F1
    public static int KeySpawnPlant = 0x47;      // G
    public static int KeySpawnZombie = 0x48;     // H
    public static int KeyKillAllZombies = 0x4B;  // K
    public static int KeyNukeAtMouse = 0x42;     // B
    public static int KeyFreezeZombies = 0x46;   // F
    public static int KeyInstantWin = 0x78;      // F9
    public static int KeySpeedToggle = 0x71;     // F2
    public static int KeyInsaneFireRate = 0x4C;  // L
    public static int KeyAutoKill = 0x4A;        // J
    public static int KeyNextWave = 0x4E;        // N
    public static string? RebindingKeyTarget = null;

    // --- UI Appearance ---
    public static int ThemeIndex = 1; // 0=Fusion Green, 1=Crimson, 2=Cyber Blue, 3=Royal Gold
    public static float MenuAlpha = 0.94f;
    public static float FontScale = 1.0f;
    public static bool StyleDirty = true;

    // --- Live Status Cache ---
    public static bool InBoard = false;
    public static bool InZenGarden = false;
    public static int CurrentSun = 0;
    public static int CurrentWave = 0;
    public static int MaxWave = 0;
    public static int BoardRows = 5;
    public static int BoardCols = 9;
    public static int ActivePlantsCount = 0;
    public static int ActiveZombiesCount = 0;
    public static int MouseRow = -1;
    public static int MouseCol = -1;
    public static string StatusMessage = "Ready! Press INSERT or F1 to toggle menu.";

    private static string ConfigPath => Path.Combine(MelonLoader.Utils.MelonEnvironment.UserDataDirectory, "PVZFusionModMenu.json");

    private sealed class ConfigDto
    {
        public bool InfiniteSun { get; set; }
        public int TargetSun { get; set; } = 99999;
        public bool NoSunCost { get; set; }
        public bool NoPlantCooldown { get; set; }
        public bool NoToolCooldown { get; set; }
        public bool UnlockAllPlants { get; set; }
        public bool OdysseyEverywhere { get; set; }
        public bool SpawnAnywhere { get; set; }
        public bool NoPlantDamage { get; set; }
        public bool HugePlantHealth { get; set; }
        public bool AutoCollectSunAndCoins { get; set; }
        public bool AutoCollectCards { get; set; }
        public bool MoneyRain { get; set; }
        public int MoneyRainPerSecond { get; set; } = 1000;
        public bool ShowHealthBars { get; set; }
        public bool SpawnAtMouseHotkey { get; set; } = true;
        public int Pattern { get; set; }
        public int PatternSize { get; set; } = 3;
        public int PatternSpacing { get; set; } = 1;
        public int ThemeIndex { get; set; } = 1;
        public float MenuAlpha { get; set; } = 0.94f;
        public float FontScale { get; set; } = 1.0f;
        public float FastSpeedPreset { get; set; } = 3.0f;
        public int KeyToggleMenu { get; set; } = 0x2D;
        public int KeyToggleMenuAlt { get; set; } = 0x70;
        public int KeySpawnPlant { get; set; } = 0x47;
        public int KeySpawnZombie { get; set; } = 0x48;
        public int KeyKillAllZombies { get; set; } = 0x4B;
        public int KeyNukeAtMouse { get; set; } = 0x42;
        public int KeyFreezeZombies { get; set; } = 0x46;
        public int KeyInstantWin { get; set; } = 0x78;
        public int KeySpeedToggle { get; set; } = 0x71;
        public int KeyInsaneFireRate { get; set; } = 0x4C;
        public int KeyAutoKill { get; set; } = 0x4A;
        public int KeyNextWave { get; set; } = 0x4E;

        // Fire rate bypass
        public bool InsaneFireRate { get; set; }
        public float FireRateShotsPerSecond { get; set; } = 120f;
        public int FireRateMaxVolleysPerFrame { get; set; } = 25;
        public bool FireRateAlsoShoot2 { get; set; }
        public bool FireRateSoundSuppress { get; set; } = true;
        public bool FireRateOnlyWithZombies { get; set; } = true;
        public bool FireRateGodMode { get; set; }

        // Combat bypasses
        public bool OneHitKillBullets { get; set; }
        public bool AutoKillZombies { get; set; }
        public bool AutoMindControlZombies { get; set; }
        public bool ZombieNoAttack { get; set; }
        public bool ZombieNoArmor { get; set; }
        public bool AutoMaxUpgradePlants { get; set; }
        public bool PlantSuperSkills { get; set; }

        // Board bypasses
        public bool NoPlantLimit { get; set; }
        public bool MaxCardSlots { get; set; }
        public bool AutoNextWave { get; set; }
        public bool DisableZombieSpawn { get; set; }
        public int CustomSun { get; set; } = 99999;
        public int CustomMoney { get; set; } = 99999;

        // Sprites
        public bool ShowSprites { get; set; } = true;
        public bool FlipSpriteY { get; set; } = false;
        public float SpriteIconSize { get; set; } = 26f;

        // Multipliers / plant & zombie modifiers
        public bool PlantRapidFire { get; set; }
        public float PlantHealthMultiplier { get; set; } = 1f;
        public float PlantDamageMultiplier { get; set; } = 1f;
        public float PlantAttackSpeedMultiplier { get; set; } = 1f;
        public float PlantSizeMultiplier { get; set; } = 1f;
        public float ZombieHealthMultiplier { get; set; } = 1f;
        public float ZombieArmorMultiplier { get; set; } = 1f;
        public float ZombieSpeedMultiplier { get; set; } = 1f;
        public float ZombieDamageMultiplier { get; set; } = 1f;
        public float ZombieSizeMultiplier { get; set; } = 1f;
        public float SunEfficiencyMultiplier { get; set; } = 1f;
        public float MoneyEfficiencyMultiplier { get; set; } = 1f;
        public float BulletDamageMultiplier { get; set; } = 1f;
        public bool OneHitKillZombies { get; set; }
        public bool FreezeAllZombies { get; set; }
        public bool PauseWaveTimer { get; set; }
        public bool RemoveFog { get; set; }
        public bool AutoRespawnLawnmowers { get; set; }
        public bool DeveloperMode { get; set; }
    }

    public static void SaveConfig()
    {
        try
        {
            Directory.CreateDirectory(MelonLoader.Utils.MelonEnvironment.UserDataDirectory);
            var dto = new ConfigDto
            {
                InfiniteSun = InfiniteSun,
                TargetSun = TargetSun,
                NoSunCost = NoSunCost,
                NoPlantCooldown = NoPlantCooldown,
                NoToolCooldown = NoToolCooldown,
                UnlockAllPlants = UnlockAllPlants,
                OdysseyEverywhere = OdysseyEverywhere,
                SpawnAnywhere = SpawnAnywhere,
                NoPlantDamage = NoPlantDamage,
                HugePlantHealth = HugePlantHealth,
                AutoCollectSunAndCoins = AutoCollectSunAndCoins,
                AutoCollectCards = AutoCollectCards,
                MoneyRain = MoneyRain,
                MoneyRainPerSecond = MoneyRainPerSecond,
                ShowHealthBars = ShowHealthBars,
                SpawnAtMouseHotkey = SpawnAtMouseHotkey,
                Pattern = (int)Pattern,
                PatternSize = PatternSize,
                PatternSpacing = PatternSpacing,
                ThemeIndex = ThemeIndex,
                MenuAlpha = MenuAlpha,
                FontScale = FontScale,
                FastSpeedPreset = FastSpeedPreset,
                KeyToggleMenu = KeyToggleMenu,
                KeyToggleMenuAlt = KeyToggleMenuAlt,
                KeySpawnPlant = KeySpawnPlant,
                KeySpawnZombie = KeySpawnZombie,
                KeyKillAllZombies = KeyKillAllZombies,
                KeyNukeAtMouse = KeyNukeAtMouse,
                KeyFreezeZombies = KeyFreezeZombies,
                KeyInstantWin = KeyInstantWin,
                KeySpeedToggle = KeySpeedToggle,
                KeyInsaneFireRate = KeyInsaneFireRate,
                KeyAutoKill = KeyAutoKill,
                KeyNextWave = KeyNextWave,

                InsaneFireRate = InsaneFireRate,
                FireRateShotsPerSecond = FireRateShotsPerSecond,
                FireRateMaxVolleysPerFrame = FireRateMaxVolleysPerFrame,
                FireRateAlsoShoot2 = FireRateAlsoShoot2,
                FireRateSoundSuppress = FireRateSoundSuppress,
                FireRateOnlyWithZombies = FireRateOnlyWithZombies,
                FireRateGodMode = FireRateGodMode,

                OneHitKillBullets = OneHitKillBullets,
                AutoKillZombies = AutoKillZombies,
                AutoMindControlZombies = AutoMindControlZombies,
                ZombieNoAttack = ZombieNoAttack,
                ZombieNoArmor = ZombieNoArmor,
                AutoMaxUpgradePlants = AutoMaxUpgradePlants,
                PlantSuperSkills = PlantSuperSkills,

                NoPlantLimit = NoPlantLimit,
                MaxCardSlots = MaxCardSlots,
                AutoNextWave = AutoNextWave,
                DisableZombieSpawn = DisableZombieSpawn,
                CustomSun = CustomSun,
                CustomMoney = CustomMoney,

                ShowSprites = ShowSprites,
                FlipSpriteY = FlipSpriteY,
                SpriteIconSize = SpriteIconSize,

                PlantRapidFire = PlantRapidFire,
                PlantHealthMultiplier = PlantHealthMultiplier,
                PlantDamageMultiplier = PlantDamageMultiplier,
                PlantAttackSpeedMultiplier = PlantAttackSpeedMultiplier,
                PlantSizeMultiplier = PlantSizeMultiplier,
                ZombieHealthMultiplier = ZombieHealthMultiplier,
                ZombieArmorMultiplier = ZombieArmorMultiplier,
                ZombieSpeedMultiplier = ZombieSpeedMultiplier,
                ZombieDamageMultiplier = ZombieDamageMultiplier,
                ZombieSizeMultiplier = ZombieSizeMultiplier,
                SunEfficiencyMultiplier = SunEfficiencyMultiplier,
                MoneyEfficiencyMultiplier = MoneyEfficiencyMultiplier,
                BulletDamageMultiplier = BulletDamageMultiplier,
                OneHitKillZombies = OneHitKillZombies,
                FreezeAllZombies = FreezeAllZombies,
                PauseWaveTimer = PauseWaveTimer,
                RemoveFog = RemoveFog,
                AutoRespawnLawnmowers = AutoRespawnLawnmowers,
                DeveloperMode = DeveloperMode
            };
            File.WriteAllText(ConfigPath, JsonSerializer.Serialize(dto, new JsonSerializerOptions { WriteIndented = true }));
            StatusMessage = "Settings saved to UserData\\PVZFusionModMenu.json!";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Save failed: {ex.Message}";
        }
    }

    public static void LoadConfig()
    {
        try
        {
            if (!File.Exists(ConfigPath)) return;
            var dto = JsonSerializer.Deserialize<ConfigDto>(File.ReadAllText(ConfigPath));
            if (dto == null) return;

            InfiniteSun = dto.InfiniteSun;
            TargetSun = dto.TargetSun;
            NoSunCost = dto.NoSunCost;
            NoPlantCooldown = dto.NoPlantCooldown;
            NoToolCooldown = dto.NoToolCooldown;
            UnlockAllPlants = dto.UnlockAllPlants;
            OdysseyEverywhere = dto.OdysseyEverywhere;
            SpawnAnywhere = dto.SpawnAnywhere;
            NoPlantDamage = dto.NoPlantDamage;
            HugePlantHealth = dto.HugePlantHealth;
            AutoCollectSunAndCoins = dto.AutoCollectSunAndCoins;
            AutoCollectCards = dto.AutoCollectCards;
            MoneyRain = dto.MoneyRain;
            MoneyRainPerSecond = Math.Clamp(dto.MoneyRainPerSecond, 0, 1_000_000);
            ShowHealthBars = dto.ShowHealthBars;
            SpawnAtMouseHotkey = dto.SpawnAtMouseHotkey;
            Pattern = (MultiPlacePattern)Math.Clamp(dto.Pattern, 0, 10);
            PatternSize = Math.Clamp(dto.PatternSize, 1, 9);
            PatternSpacing = Math.Clamp(dto.PatternSpacing, 1, 3);
            ThemeIndex = Math.Clamp(dto.ThemeIndex, 0, 3);
            MenuAlpha = Math.Clamp(dto.MenuAlpha, 0.5f, 1.0f);
            FontScale = Math.Clamp(dto.FontScale, 0.8f, 1.6f);
            FastSpeedPreset = Math.Clamp(dto.FastSpeedPreset, 1.5f, 10.0f);
            KeyToggleMenu = dto.KeyToggleMenu;
            KeyToggleMenuAlt = dto.KeyToggleMenuAlt;
            KeySpawnPlant = dto.KeySpawnPlant;
            KeySpawnZombie = dto.KeySpawnZombie;
            KeyKillAllZombies = dto.KeyKillAllZombies;
            KeyNukeAtMouse = dto.KeyNukeAtMouse;
            KeyFreezeZombies = dto.KeyFreezeZombies;
            KeyInstantWin = dto.KeyInstantWin;
            KeySpeedToggle = dto.KeySpeedToggle;
            KeyInsaneFireRate = dto.KeyInsaneFireRate;
            KeyAutoKill = dto.KeyAutoKill;
            KeyNextWave = dto.KeyNextWave;

            InsaneFireRate = dto.InsaneFireRate;
            FireRateShotsPerSecond = Math.Clamp(dto.FireRateShotsPerSecond, 1f, 1000f);
            FireRateMaxVolleysPerFrame = Math.Clamp(dto.FireRateMaxVolleysPerFrame, 1, 100);
            FireRateAlsoShoot2 = dto.FireRateAlsoShoot2;
            FireRateSoundSuppress = dto.FireRateSoundSuppress;
            FireRateOnlyWithZombies = dto.FireRateOnlyWithZombies;
            FireRateGodMode = dto.FireRateGodMode;

            OneHitKillBullets = dto.OneHitKillBullets;
            AutoKillZombies = dto.AutoKillZombies;
            AutoMindControlZombies = dto.AutoMindControlZombies;
            ZombieNoAttack = dto.ZombieNoAttack;
            ZombieNoArmor = dto.ZombieNoArmor;
            AutoMaxUpgradePlants = dto.AutoMaxUpgradePlants;
            PlantSuperSkills = dto.PlantSuperSkills;

            NoPlantLimit = dto.NoPlantLimit;
            MaxCardSlots = dto.MaxCardSlots;
            AutoNextWave = dto.AutoNextWave;
            DisableZombieSpawn = dto.DisableZombieSpawn;
            CustomSun = Math.Max(0, dto.CustomSun);
            CustomMoney = Math.Max(0, dto.CustomMoney);

            ShowSprites = dto.ShowSprites;
            FlipSpriteY = dto.FlipSpriteY;
            SpriteIconSize = Math.Clamp(dto.SpriteIconSize, 12f, 96f);

            PlantRapidFire = dto.PlantRapidFire;
            PlantHealthMultiplier = Math.Clamp(dto.PlantHealthMultiplier, 0.1f, 1000f);
            PlantDamageMultiplier = Math.Clamp(dto.PlantDamageMultiplier, 0.1f, 1000f);
            PlantAttackSpeedMultiplier = Math.Clamp(dto.PlantAttackSpeedMultiplier, 0.1f, 100f);
            PlantSizeMultiplier = Math.Clamp(dto.PlantSizeMultiplier, 0.1f, 20f);
            ZombieHealthMultiplier = Math.Clamp(dto.ZombieHealthMultiplier, 0.01f, 1000f);
            ZombieArmorMultiplier = Math.Clamp(dto.ZombieArmorMultiplier, 0.01f, 1000f);
            ZombieSpeedMultiplier = Math.Clamp(dto.ZombieSpeedMultiplier, 0f, 100f);
            ZombieDamageMultiplier = Math.Clamp(dto.ZombieDamageMultiplier, 0f, 100f);
            ZombieSizeMultiplier = Math.Clamp(dto.ZombieSizeMultiplier, 0.1f, 20f);
            SunEfficiencyMultiplier = Math.Clamp(dto.SunEfficiencyMultiplier, 0.1f, 100f);
            MoneyEfficiencyMultiplier = Math.Clamp(dto.MoneyEfficiencyMultiplier, 0.1f, 100f);
            BulletDamageMultiplier = Math.Clamp(dto.BulletDamageMultiplier, 0.1f, 1000f);
            OneHitKillZombies = dto.OneHitKillZombies;
            FreezeAllZombies = dto.FreezeAllZombies;
            PauseWaveTimer = dto.PauseWaveTimer;
            RemoveFog = dto.RemoveFog;
            AutoRespawnLawnmowers = dto.AutoRespawnLawnmowers;
            DeveloperMode = dto.DeveloperMode;
            StyleDirty = true;
            SpriteCacheDirty = true;
        }
        catch (Exception ex)
        {
            MelonLogger.Warning($"[ModState] Config load error: {ex.Message}");
        }
    }

    public static void SetKeybind(string target, int vk)
    {
        switch (target)
        {
            case nameof(KeyToggleMenu): KeyToggleMenu = vk; break;
            case nameof(KeyToggleMenuAlt): KeyToggleMenuAlt = vk; break;
            case nameof(KeySpawnPlant): KeySpawnPlant = vk; break;
            case nameof(KeySpawnZombie): KeySpawnZombie = vk; break;
            case nameof(KeyKillAllZombies): KeyKillAllZombies = vk; break;
            case nameof(KeyNukeAtMouse): KeyNukeAtMouse = vk; break;
            case nameof(KeyFreezeZombies): KeyFreezeZombies = vk; break;
            case nameof(KeyInstantWin): KeyInstantWin = vk; break;
            case nameof(KeySpeedToggle): KeySpeedToggle = vk; break;
            case nameof(KeyInsaneFireRate): KeyInsaneFireRate = vk; break;
            case nameof(KeyAutoKill): KeyAutoKill = vk; break;
            case nameof(KeyNextWave): KeyNextWave = vk; break;
        }
    }

    public static string GetKeyName(int vk) => vk switch
    {
        0x08 => "Backspace",
        0x09 => "Tab",
        0x0D => "Enter",
        0x10 => "Shift",
        0x11 => "Ctrl",
        0x12 => "Alt",
        0x1B => "Esc",
        0x20 => "Space",
        0x21 => "PageUp",
        0x22 => "PageDown",
        0x23 => "End",
        0x24 => "Home",
        0x2D => "Insert",
        0x2E => "Delete",
        >= 0x30 and <= 0x39 => ((char)vk).ToString(),
        >= 0x41 and <= 0x5A => ((char)vk).ToString(),
        >= 0x70 and <= 0x7B => $"F{vk - 0x6F}",
        >= 0x60 and <= 0x69 => $"Num{vk - 0x60}",
        _ => $"VK_0x{vk:X2}"
    };
}
