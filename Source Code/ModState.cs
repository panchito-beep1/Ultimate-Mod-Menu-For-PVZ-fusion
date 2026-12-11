using System;
using System.Collections.Concurrent;
using System.IO;
using System.Text.Json;
using MelonLoader;
using MelonLoader.Utils;

namespace PVZFusionModMenu;

public static class ModState
{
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

		public float FontScale { get; set; } = 1f;

		public float FastSpeedPreset { get; set; } = 3f;

		public int KeyToggleMenu { get; set; } = 45;

		public int KeyToggleMenuAlt { get; set; } = 112;

		public int KeySpawnPlant { get; set; } = 71;

		public int KeySpawnZombie { get; set; } = 72;

		public int KeyKillAllZombies { get; set; } = 75;

		public int KeyNukeAtMouse { get; set; } = 66;

		public int KeyFreezeZombies { get; set; } = 70;

		public int KeyInstantWin { get; set; } = 120;

		public int KeySpeedToggle { get; set; } = 113;

		public int KeyInsaneFireRate { get; set; } = 76;

		public int KeyAutoKill { get; set; } = 74;

		public int KeyNextWave { get; set; } = 78;

		public bool InsaneFireRate { get; set; }

		public float FireRateShotsPerSecond { get; set; } = 120f;

		public int FireRateMaxVolleysPerFrame { get; set; } = 25;

		public bool FireRateAlsoShoot2 { get; set; }

		public bool FireRateSoundSuppress { get; set; } = true;

		public bool FireRateOnlyWithZombies { get; set; } = true;

		public bool FireRateGodMode { get; set; }

		public bool OneHitKillBullets { get; set; }

		public bool AutoKillZombies { get; set; }

		public bool AutoMindControlZombies { get; set; }

		public bool ZombieNoAttack { get; set; }

		public bool ZombieNoArmor { get; set; }

		public bool AutoMaxUpgradePlants { get; set; }

		public bool PlantSuperSkills { get; set; }

		public bool NoPlantLimit { get; set; }

		public bool MaxCardSlots { get; set; }

		public bool AutoNextWave { get; set; }

		public bool DisableZombieSpawn { get; set; }

		public int CustomSun { get; set; } = 99999;

		public int CustomMoney { get; set; } = 99999;

		public bool ShowSprites { get; set; } = true;

		public bool FlipSpriteY { get; set; }

		public float SpriteIconSize { get; set; } = 26f;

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

	public static bool MenuOpen = true;

	public static readonly ConcurrentQueue<Action> MainThreadActions = new ConcurrentQueue<Action>();

	public static bool InfiniteSun = false;

	public static int TargetSun = 99999;

	public static bool NoSunCost = false;

	public static bool AutoCollectSunAndCoins = false;

	public static bool AutoCollectCards = false;

	public static bool MoneyRain = false;

	public static int MoneyRainPerSecond = 1000;

	public static bool NoPlantCooldown = false;

	public static bool NoToolCooldown = false;

	public static bool UnlockAllPlants = false;

	public static bool OdysseyEverywhere = false;

	public static bool DeveloperMode = false;

	public static bool SpawnAnywhere = false;

	public static int SelectedPlantIndex = 0;

	public static string PlantSearchFilter = "";

	public static int SpawnRow = 0;

	public static int SpawnCol = 0;

	public static bool SpawnAtMouseHotkey = true;

	public static MultiPlacePattern Pattern = MultiPlacePattern.Single;

	public static int PatternSize = 3;

	public static int PatternSpacing = 1;

	public static bool NoPlantDamage = false;

	public static bool HugePlantHealth = false;

	public static int HugePlantHealthValue = 999999999;

	public static bool PlantRapidFire = false;

	public static float PlantHealthMultiplier = 1f;

	public static float PlantDamageMultiplier = 1f;

	public static float PlantAttackSpeedMultiplier = 1f;

	public static float PlantSizeMultiplier = 1f;

	public static float ZombieHealthMultiplier = 1f;

	public static float ZombieArmorMultiplier = 1f;

	public static float ZombieSpeedMultiplier = 1f;

	public static float ZombieDamageMultiplier = 1f;

	public static float ZombieSizeMultiplier = 1f;

	public static bool FreezeAllZombies = false;

	public static bool OneHitKillZombies = false;

	public static float SunEfficiencyMultiplier = 1f;

	public static float MoneyEfficiencyMultiplier = 1f;

	public static float BulletDamageMultiplier = 1f;

	public static int SelectedZombieIndex = 0;

	public static string ZombieSearchFilter = "";

	public static int ZombieSpawnRow = 0;

	public static float ZombieSpawnX = 9f;

	public static bool SpawnMindControlledZombie = false;

	public static int ZombieSpawnCount = 1;

	public static float GameSpeed = 1f;

	public static float FastSpeedPreset = 3f;

	public static bool ShowHealthBars = false;

	public static bool PauseWaveTimer = false;

	public static bool RemoveFog = false;

	public static bool AutoRespawnLawnmowers = false;

	public static bool InsaneFireRate = false;

	public static float FireRateShotsPerSecond = 120f;

	public static int FireRateMaxVolleysPerFrame = 25;

	public static bool FireRateAlsoShoot2 = false;

	public static bool FireRateSoundSuppress = true;

	public static bool FireRateOnlyWithZombies = true;

	public static bool FireRateGodMode = false;

	public static bool OneHitKillBullets = false;

	public static bool AutoKillZombies = false;

	public static bool AutoMindControlZombies = false;

	public static bool ZombieNoAttack = false;

	public static bool ZombieNoArmor = false;

	public static bool AutoMaxUpgradePlants = false;

	public static bool PlantSuperSkills = false;

	public static bool NoPlantLimit = false;

	public static bool MaxCardSlots = false;

	public static bool AutoNextWave = false;

	public static bool DisableZombieSpawn = false;

	public static bool NoFusionFail = false;

	public static bool NoDamageCap = false;

	public static bool AutoHealPlants = false;

	public static bool AlwaysActivePlants = false;

	public static int CustomSun = 99999;

	public static int CustomMoney = 99999;

	public static bool SeparateUniverseGodBase = false;

	public static bool SeparateUniverseInfiniteResearch = false;

	public static bool SeparateUniverseMaxQuality = false;

	public static bool TravelRogueGodMode = false;

	public static bool ShowSprites = true;

	public static bool FlipSpriteY = false;

	public static float SpriteIconSize = 26f;

	public static bool SpriteCacheDirty = true;

	public static string GameSearchFilter = "";

	public static bool SearchPlants = true;

	public static bool SearchZombies = true;

	public static bool SuppressSound = false;

	public static int KeyToggleMenu = 45;

	public static int KeyToggleMenuAlt = 112;

	public static int KeySpawnPlant = 71;

	public static int KeySpawnZombie = 72;

	public static int KeyKillAllZombies = 75;

	public static int KeyNukeAtMouse = 66;

	public static int KeyFreezeZombies = 70;

	public static int KeyInstantWin = 120;

	public static int KeySpeedToggle = 113;

	public static int KeyInsaneFireRate = 76;

	public static int KeyAutoKill = 74;

	public static int KeyNextWave = 78;

	public static string? RebindingKeyTarget = null;

	public static int ThemeIndex = 1;

	public static float MenuAlpha = 0.94f;

	public static float FontScale = 1f;

	public static bool StyleDirty = true;

	public static bool InBoard = false;

	public static bool InZenGarden = false;

	public static bool InSeparateUniverse = false;

	public static bool InTravelRogue = false;

	public static bool InParallelUniverse = false;

	public static int ParallelUniversePlantIndex = 0;

	public static int ParallelUniverseZombieIndex = 0;

	public static int ParallelUniverseSpawnCol = 0;

	public static int ParallelUniverseSpawnRow = 0;

	public static int SeparateUniverseSun = 0;

	public static int SeparateUniverseHP = 0;

	public static int SeparateUniverseResearch = 0;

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

	private static string ConfigPath => Path.Combine(MelonEnvironment.UserDataDirectory, "PVZFusionModMenu.json");

	public static void SaveConfig()
	{
		try
		{
			Directory.CreateDirectory(MelonEnvironment.UserDataDirectory);
			ConfigDto value = new ConfigDto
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
			File.WriteAllText(ConfigPath, JsonSerializer.Serialize(value, new JsonSerializerOptions
			{
				WriteIndented = true
			}));
			StatusMessage = "Settings saved to UserData\\PVZFusionModMenu.json!";
		}
		catch (Exception ex)
		{
			StatusMessage = "Save failed: " + ex.Message;
		}
	}

	public static void LoadConfig()
	{
		try
		{
			if (File.Exists(ConfigPath))
			{
				ConfigDto configDto = JsonSerializer.Deserialize<ConfigDto>(File.ReadAllText(ConfigPath));
				if (configDto != null)
				{
					InfiniteSun = configDto.InfiniteSun;
					TargetSun = configDto.TargetSun;
					NoSunCost = configDto.NoSunCost;
					NoPlantCooldown = configDto.NoPlantCooldown;
					NoToolCooldown = configDto.NoToolCooldown;
					UnlockAllPlants = configDto.UnlockAllPlants;
					OdysseyEverywhere = configDto.OdysseyEverywhere;
					SpawnAnywhere = configDto.SpawnAnywhere;
					NoPlantDamage = configDto.NoPlantDamage;
					HugePlantHealth = configDto.HugePlantHealth;
					AutoCollectSunAndCoins = configDto.AutoCollectSunAndCoins;
					AutoCollectCards = configDto.AutoCollectCards;
					MoneyRain = configDto.MoneyRain;
					MoneyRainPerSecond = Math.Clamp(configDto.MoneyRainPerSecond, 0, 1000000);
					ShowHealthBars = configDto.ShowHealthBars;
					SpawnAtMouseHotkey = configDto.SpawnAtMouseHotkey;
					Pattern = (MultiPlacePattern)Math.Clamp(configDto.Pattern, 0, 10);
					PatternSize = Math.Clamp(configDto.PatternSize, 1, 9);
					PatternSpacing = Math.Clamp(configDto.PatternSpacing, 1, 3);
					ThemeIndex = Math.Clamp(configDto.ThemeIndex, 0, 3);
					MenuAlpha = Math.Clamp(configDto.MenuAlpha, 0.5f, 1f);
					FontScale = Math.Clamp(configDto.FontScale, 0.8f, 1.6f);
					FastSpeedPreset = Math.Clamp(configDto.FastSpeedPreset, 1.5f, 10f);
					KeyToggleMenu = configDto.KeyToggleMenu;
					KeyToggleMenuAlt = configDto.KeyToggleMenuAlt;
					KeySpawnPlant = configDto.KeySpawnPlant;
					KeySpawnZombie = configDto.KeySpawnZombie;
					KeyKillAllZombies = configDto.KeyKillAllZombies;
					KeyNukeAtMouse = configDto.KeyNukeAtMouse;
					KeyFreezeZombies = configDto.KeyFreezeZombies;
					KeyInstantWin = configDto.KeyInstantWin;
					KeySpeedToggle = configDto.KeySpeedToggle;
					KeyInsaneFireRate = configDto.KeyInsaneFireRate;
					KeyAutoKill = configDto.KeyAutoKill;
					KeyNextWave = configDto.KeyNextWave;
					InsaneFireRate = configDto.InsaneFireRate;
					FireRateShotsPerSecond = Math.Clamp(configDto.FireRateShotsPerSecond, 1f, 1000f);
					FireRateMaxVolleysPerFrame = Math.Clamp(configDto.FireRateMaxVolleysPerFrame, 1, 100);
					FireRateAlsoShoot2 = configDto.FireRateAlsoShoot2;
					FireRateSoundSuppress = configDto.FireRateSoundSuppress;
					FireRateOnlyWithZombies = configDto.FireRateOnlyWithZombies;
					FireRateGodMode = configDto.FireRateGodMode;
					OneHitKillBullets = configDto.OneHitKillBullets;
					AutoKillZombies = configDto.AutoKillZombies;
					AutoMindControlZombies = configDto.AutoMindControlZombies;
					ZombieNoAttack = configDto.ZombieNoAttack;
					ZombieNoArmor = configDto.ZombieNoArmor;
					AutoMaxUpgradePlants = configDto.AutoMaxUpgradePlants;
					PlantSuperSkills = configDto.PlantSuperSkills;
					NoPlantLimit = configDto.NoPlantLimit;
					MaxCardSlots = configDto.MaxCardSlots;
					AutoNextWave = configDto.AutoNextWave;
					DisableZombieSpawn = configDto.DisableZombieSpawn;
					CustomSun = Math.Max(0, configDto.CustomSun);
					CustomMoney = Math.Max(0, configDto.CustomMoney);
					ShowSprites = configDto.ShowSprites;
					FlipSpriteY = configDto.FlipSpriteY;
					SpriteIconSize = Math.Clamp(configDto.SpriteIconSize, 12f, 96f);
					PlantRapidFire = configDto.PlantRapidFire;
					PlantHealthMultiplier = Math.Clamp(configDto.PlantHealthMultiplier, 0.1f, 1000f);
					PlantDamageMultiplier = Math.Clamp(configDto.PlantDamageMultiplier, 0.1f, 1000f);
					PlantAttackSpeedMultiplier = Math.Clamp(configDto.PlantAttackSpeedMultiplier, 0.1f, 100f);
					PlantSizeMultiplier = Math.Clamp(configDto.PlantSizeMultiplier, 0.1f, 20f);
					ZombieHealthMultiplier = Math.Clamp(configDto.ZombieHealthMultiplier, 0.01f, 1000f);
					ZombieArmorMultiplier = Math.Clamp(configDto.ZombieArmorMultiplier, 0.01f, 1000f);
					ZombieSpeedMultiplier = Math.Clamp(configDto.ZombieSpeedMultiplier, 0f, 100f);
					ZombieDamageMultiplier = Math.Clamp(configDto.ZombieDamageMultiplier, 0f, 100f);
					ZombieSizeMultiplier = Math.Clamp(configDto.ZombieSizeMultiplier, 0.1f, 20f);
					SunEfficiencyMultiplier = Math.Clamp(configDto.SunEfficiencyMultiplier, 0.1f, 100f);
					MoneyEfficiencyMultiplier = Math.Clamp(configDto.MoneyEfficiencyMultiplier, 0.1f, 100f);
					BulletDamageMultiplier = Math.Clamp(configDto.BulletDamageMultiplier, 0.1f, 1000f);
					OneHitKillZombies = configDto.OneHitKillZombies;
					FreezeAllZombies = configDto.FreezeAllZombies;
					PauseWaveTimer = configDto.PauseWaveTimer;
					RemoveFog = configDto.RemoveFog;
					AutoRespawnLawnmowers = configDto.AutoRespawnLawnmowers;
					DeveloperMode = configDto.DeveloperMode;
					StyleDirty = true;
					SpriteCacheDirty = true;
				}
			}
		}
		catch (Exception ex)
		{
			MelonLogger.Warning("[ModState] Config load error: " + ex.Message);
		}
	}

	public static void SetKeybind(string target, int vk)
	{
		if (target == null)
		{
			return;
		}
		switch (target.Length)
		{
		case 13:
			switch (target[3])
			{
			case 'T':
				if (target == "KeyToggleMenu")
				{
					KeyToggleMenu = vk;
				}
				break;
			case 'S':
				if (target == "KeySpawnPlant")
				{
					KeySpawnPlant = vk;
				}
				break;
			case 'I':
				if (target == "KeyInstantWin")
				{
					KeyInstantWin = vk;
				}
				break;
			}
			break;
		case 16:
			switch (target[3])
			{
			case 'T':
				if (target == "KeyToggleMenuAlt")
				{
					KeyToggleMenuAlt = vk;
				}
				break;
			case 'F':
				if (target == "KeyFreezeZombies")
				{
					KeyFreezeZombies = vk;
				}
				break;
			}
			break;
		case 14:
			switch (target[5])
			{
			case 'a':
				if (target == "KeySpawnZombie")
				{
					KeySpawnZombie = vk;
				}
				break;
			case 'k':
				if (target == "KeyNukeAtMouse")
				{
					KeyNukeAtMouse = vk;
				}
				break;
			case 'e':
				if (target == "KeySpeedToggle")
				{
					KeySpeedToggle = vk;
				}
				break;
			}
			break;
		case 17:
			switch (target[3])
			{
			case 'K':
				if (target == "KeyKillAllZombies")
				{
					KeyKillAllZombies = vk;
				}
				break;
			case 'I':
				if (target == "KeyInsaneFireRate")
				{
					KeyInsaneFireRate = vk;
				}
				break;
			}
			break;
		case 11:
			switch (target[3])
			{
			case 'A':
				if (target == "KeyAutoKill")
				{
					KeyAutoKill = vk;
				}
				break;
			case 'N':
				if (target == "KeyNextWave")
				{
					KeyNextWave = vk;
				}
				break;
			}
			break;
		case 12:
		case 15:
			break;
		}
	}

	public static string GetKeyName(int vk)
	{
		switch (vk)
		{
		case 8:
			return "Backspace";
		case 9:
			return "Tab";
		case 13:
			return "Enter";
		case 16:
			return "Shift";
		case 17:
			return "Ctrl";
		case 18:
			return "Alt";
		case 27:
			return "Esc";
		case 32:
			return "Space";
		case 33:
			return "PageUp";
		case 34:
			return "PageDown";
		case 35:
			return "End";
		case 36:
			return "Home";
		case 45:
			return "Insert";
		case 46:
			return "Delete";
		case 48:
		case 49:
		case 50:
		case 51:
		case 52:
		case 53:
		case 54:
		case 55:
		case 56:
		case 57:
			return ((char)vk).ToString();
		case 65:
		case 66:
		case 67:
		case 68:
		case 69:
		case 70:
		case 71:
		case 72:
		case 73:
		case 74:
		case 75:
		case 76:
		case 77:
		case 78:
		case 79:
		case 80:
		case 81:
		case 82:
		case 83:
		case 84:
		case 85:
		case 86:
		case 87:
		case 88:
		case 89:
		case 90:
			return ((char)vk).ToString();
		case 112:
		case 113:
		case 114:
		case 115:
		case 116:
		case 117:
		case 118:
		case 119:
		case 120:
		case 121:
		case 122:
		case 123:
			return $"F{vk - 111}";
		case 96:
		case 97:
		case 98:
		case 99:
		case 100:
		case 101:
		case 102:
		case 103:
		case 104:
		case 105:
			return $"Num{vk - 96}";
		default:
			return $"VK_0x{vk:X2}";
		}
	}
}
