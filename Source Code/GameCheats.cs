using System;
using Object = UnityEngine.Object;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Il2Cpp;
using Il2CppInterop.Runtime.InteropTypes;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Npz = Il2CppNewPVZ;
using Il2CppZenGarden;
using MelonLoader;
using UnityEngine;

namespace PVZFusionModMenu;

public static class GameCheats
{
	private readonly record struct PlantBaseStats(int MaxHp, int AttackDamage, float AttackInterval, float ProduceInterval, float Speed);

	private readonly record struct ZombieBaseStats(long MaxHp, int Armor1, int Armor2, float Speed, int AttackDamage);

	private static class Patches
	{
		[HarmonyPatch(typeof(PlantDataManager), "IsUnlocked")]
		[HarmonyPrefix]
		private static bool Prefix_IsUnlocked(ref bool __result)
		{
			if (!ModState.UnlockAllPlants)
			{
				return true;
			}
			__result = true;
			return false;
		}

		[HarmonyPatch(typeof(PlantDataManager), "CheckIfPlantUnlock")]
		[HarmonyPrefix]
		private static bool Prefix_CheckIfPlantUnlock(ref bool __result)
		{
			if (!ModState.UnlockAllPlants)
			{
				return true;
			}
			__result = true;
			return false;
		}

		[HarmonyPatch(typeof(SeedLibrary), "IsUnlockedForCardLibrary")]
		[HarmonyPrefix]
		private static bool Prefix_SeedLibraryUnlocked(ref bool __result)
		{
			if (!ModState.UnlockAllPlants)
			{
				return true;
			}
			__result = true;
			return false;
		}

		[HarmonyPatch(typeof(AdvantureConfig), "CheckPlantUnlock")]
		[HarmonyPrefix]
		private static bool Prefix_AdvUnlock(ref bool __result)
		{
			if (!ModState.UnlockAllPlants)
			{
				return true;
			}
			__result = true;
			return false;
		}

		[HarmonyPatch(typeof(CreatePlant), "LimTravel")]
		[HarmonyPrefix]
		private static bool Prefix_LimTravel(ref bool __result)
		{
			if (!ModState.OdysseyEverywhere)
			{
				return true;
			}
			__result = false;
			return false;
		}

		[HarmonyPatch(typeof(TravelMgr), "WeakUltiPlantBuffUnlock")]
		[HarmonyPrefix]
		private static bool Prefix_WeakUlti(ref bool __result)
		{
			if (!ModState.OdysseyEverywhere)
			{
				return true;
			}
			__result = true;
			return false;
		}

		[HarmonyPatch(typeof(TravelMgr), "StrongUltiPlantBuffUnlock")]
		[HarmonyPrefix]
		private static bool Prefix_StrongUlti(ref bool __result)
		{
			if (!ModState.OdysseyEverywhere)
			{
				return true;
			}
			__result = true;
			return false;
		}

		[HarmonyPatch(typeof(CreatePlant), "CheckBox")]
		[HarmonyPrefix]
		private static bool Prefix_CheckBox(ref bool __result)
		{
			if (!ModState.SpawnAnywhere)
			{
				return true;
			}
			__result = true;
			return false;
		}

		[HarmonyPatch(typeof(CreatePlant), "Lim")]
		[HarmonyPrefix]
		private static bool Prefix_Lim(ref bool __result)
		{
			if (!ModState.SpawnAnywhere)
			{
				return true;
			}
			__result = false;
			return false;
		}

		[HarmonyPatch(typeof(Plant), "TakeDamage")]
		[HarmonyPrefix]
		private static bool Prefix_PlantTakeDamage()
		{
			return !ModState.NoPlantDamage;
		}

		[HarmonyPatch(typeof(Plant), "RealTakeDamage")]
		[HarmonyPrefix]
		private static bool Prefix_PlantRealTakeDamage()
		{
			return !ModState.NoPlantDamage;
		}

		[HarmonyPatch(typeof(Plant), "DecreaseHealth")]
		[HarmonyPrefix]
		private static bool Prefix_PlantDecreaseHealth()
		{
			return !ModState.NoPlantDamage;
		}

		[HarmonyPatch(typeof(Plant), "Crashed")]
		[HarmonyPrefix]
		private static bool Prefix_PlantCrashed()
		{
			return !ModState.NoPlantDamage;
		}

		[HarmonyPatch(typeof(InGameTool), "CDUpdate")]
		[HarmonyPostfix]
		private static void Postfix_ToolCDUpdate(InGameTool __instance)
		{
			if (ModState.NoToolCooldown && !((Object)(object)__instance == (Object)null))
			{
				__instance.CD = __instance.fullCD;
				__instance.eventCooldown = 0f;
				__instance.avaliable = true;
				if ((Object)(object)__instance.cdMask != (Object)null)
				{
					__instance.cdMask.fillAmount = 0f;
				}
			}
		}

		[HarmonyPatch(typeof(CreatePlant), "MixFail")]
		[HarmonyPrefix]
		private static bool Prefix_MixFail(ref bool __result)
		{
			if (!ModState.NoFusionFail)
			{
				return true;
			}
			__result = false;
			return false;
		}

		[HarmonyPatch(typeof(GameAPP), "PlaySound", new Type[]
		{
			typeof(int),
			typeof(float),
			typeof(float)
		})]
		[HarmonyPrefix]
		private static bool Prefix_PlaySound()
		{
			return !ModState.SuppressSound;
		}

		[HarmonyPatch(typeof(BoardSpawner), "SummonZombies")]
		[HarmonyPrefix]
		private static bool Prefix_SummonZombies()
		{
			return !ModState.DisableZombieSpawn;
		}
	}

	private static readonly Dictionary<IntPtr, PlantBaseStats> _plantBaseStats = new Dictionary<IntPtr, PlantBaseStats>();

	private static readonly Dictionary<IntPtr, ZombieBaseStats> _zombieBaseStats = new Dictionary<IntPtr, ZombieBaseStats>();

	private static float _cleanupTimer;

	private static float _fireRateAccumulator;

	private static float _autoUpgradeTimer;

	private static float _moneyRainTimer;


	private static IntPtr _capturedBoardPtr;

	private static int _origLimPlantCount;

	private static int _origCardCountLimit;

	private static bool _origAutoNextWave;

	public static string[] PlantNames { get; private set; } = Array.Empty<string>();

	public static PlantType[] PlantValues { get; private set; } = Array.Empty<PlantType>();

	public static string[] ZombieNames { get; private set; } = Array.Empty<string>();

	public static ZombieType[] ZombieValues { get; private set; } = Array.Empty<ZombieType>();

	public static string[] NewPvzPlantNames { get; private set; } = Array.Empty<string>();

	public static Npz.PlantType[] NewPvzPlantValues { get; private set; } = Array.Empty<Npz.PlantType>();

	public static string[] NewPvzZombieNames { get; private set; } = Array.Empty<string>();

	public static Npz.ZombieType[] NewPvzZombieValues { get; private set; } = Array.Empty<Npz.ZombieType>();

	public static void InitEnums()
	{
		try
		{
			PlantNames = (PlantValues = Enum.GetValues<PlantType>().Where((PlantType p) =>
			{
				//IL_0000: Unknown result type (might be due to invalid IL or missing references)
				//IL_0002: Invalid comparison between Unknown and I4
				return (int)p != -1;
			}).ToArray()).Select((PlantType p) =>
			{
				//IL_000b: Unknown result type (might be due to invalid IL or missing references)
				//IL_0011: Expected I4, but got Unknown
				//IL_001f: Unknown result type (might be due to invalid IL or missing references)
				return $"{(int)p}: {p}";
			}).ToArray();
			ZombieNames = (ZombieValues = Enum.GetValues<ZombieType>().ToArray()).Select((ZombieType z) =>
			{
				//IL_000b: Unknown result type (might be due to invalid IL or missing references)
				//IL_0011: Expected I4, but got Unknown
				//IL_001f: Unknown result type (might be due to invalid IL or missing references)
				return $"{(int)z}: {z}";
			}).ToArray();
			NewPvzPlantNames = (NewPvzPlantValues = Enum.GetValues<Npz.PlantType>().ToArray()).Select((Npz.PlantType p) => $"{(int)p}: {p}").ToArray();
			NewPvzZombieNames = (NewPvzZombieValues = Enum.GetValues<Npz.ZombieType>().ToArray()).Select((Npz.ZombieType z) => $"{(int)z}: {z}").ToArray();
		}
		catch (Exception ex)
		{
			MelonLogger.Warning("[GameCheats] InitEnums partial error: " + ex.Message);
		}
	}

	public static void ApplyHarmonyPatches(HarmonyLib.Harmony harmony)
	{
		try
		{
			harmony.PatchAll(typeof(Patches));
			MelonLogger.Msg("[GameCheats] Harmony patches applied.");
		}
		catch (Exception value)
		{
			MelonLogger.Error($"[GameCheats] Harmony patch failed: {value}");
		}
	}

	private static Board? GetActiveBoard()
	{
		try
		{
			if ((Object)(object)Board.Instance != (Object)null)
			{
				return Board.Instance;
			}
			HoverGardenManager instance = HoverGardenManager.Instance;
			if ((Object)(object)((instance != null) ? instance.board : null) != (Object)null)
			{
				return HoverGardenManager.Instance.board;
			}
			TravelRogueManager instance2 = TravelRogueManager.Instance;
			if ((Object)(object)((instance2 != null) ? instance2.board : null) != (Object)null)
			{
				return TravelRogueManager.Instance.board;
			}
		}
		catch
		{
		}
		return null;
	}

	public static void OnUnityUpdate()
	{
		//IL_0677: Unknown result type (might be due to invalid IL or missing references)
		//IL_067c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0697: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d2d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d37: Unknown result type (might be due to invalid IL or missing references)
		//IL_10a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_10ac: Unknown result type (might be due to invalid IL or missing references)
		ModState.SuppressSound = false;
		Action result;
		while (ModState.MainThreadActions.TryDequeue(out result))
		{
			try
			{
				result();
			}
			catch (Exception ex)
			{
				ModState.StatusMessage = "Error: " + ex.Message;
				MelonLogger.Error($"[GameCheats] Action error: {ex}");
			}
		}
		if (Math.Abs(Time.timeScale - ModState.GameSpeed) > 0.01f)
		{
			Time.timeScale = ModState.GameSpeed;
		}
		GameAPP.developerMode = ModState.DeveloperMode;

		// CRASH FIX: GameAPP.MaxDamage is a *compile-time const* (1000000) in the game, so it has
		// no writable storage. Il2CppInterop exposes it as a static property, and setting it made
		// il2cpp_field_static_set_value() write into whatever static slot sits at that metadata
		// offset. That overwrote an unrelated pointer field of GameAPP with the value 1000000,
		// and the next dereference crashed at an address ending in 0x0F4240
		// (see PlantsVsZombiesRH crash dumps: faulting address = base + 1000000).
		// Never write this field; it is a constant, not state. The "no damage cap" toggle is
		// therefore implemented by clamping damage where it is applied instead.

		if (ModState.NoFusionFail)
		{
			CreatePlant.canStarUp = true;
		}
		if (ModState.MoneyRain && ModState.MoneyRainPerSecond > 0)
		{
			_moneyRainTimer += Time.unscaledDeltaTime;
			if (_moneyRainTimer >= 1f)
			{
				_moneyRainTimer = 0f;
				try
				{
					GameAPP.theMoneyCount += ModState.MoneyRainPerSecond;
					if ((Object)(object)GardenUI.Instance != (Object)null)
					{
						GardenUI.Instance.coinCount = (int)Math.Min(2147483647L, GameAPP.theMoneyCount);
					}
				}
				catch
				{
				}
			}
		}
		else
		{
			_moneyRainTimer = 0f;
		}
		SpriteCache.Tick();
		GardenUI instance = GardenUI.Instance;
		ModState.InZenGarden = (Object)(object)instance != (Object)null && ((Component)instance).gameObject.activeInHierarchy;
		HoverGardenManager instance2 = HoverGardenManager.Instance;
		ModState.InSeparateUniverse = (Object)(object)instance2 != (Object)null && ((Component)instance2).gameObject.activeInHierarchy;
		if (ModState.InSeparateUniverse && (Object)(object)instance2 != (Object)null)
		{
			HoverGardenRunData run = instance2.Run;
			if (run != null)
			{
				if (ModState.InfiniteSun && (int)Math.Max(0f, run.totalSun - run.spentSun) < ModState.TargetSun)
				{
					run.totalSun = run.spentSun + (float)ModState.TargetSun;
					try
					{
						instance2.UpdateHud();
					}
					catch
					{
					}
				}
				if (ModState.NoToolCooldown && run.toolCooldowns != null)
				{
					for (int i = 0; i < ((Il2CppArrayBase<float>)(object)run.toolCooldowns).Length; i++)
					{
						((Il2CppArrayBase<float>)(object)run.toolCooldowns)[i] = 0f;
					}
				}
				if (ModState.SeparateUniverseGodBase)
				{
					run.health = Math.Max(run.health, 99999);
					run.emergencies = Math.Max(run.emergencies, 99);
				}
				if (ModState.SeparateUniverseInfiniteResearch)
				{
					run.researchPoints = Math.Max(run.researchPoints, 99999);
				}
				if (ModState.SeparateUniverseMaxQuality)
				{
					run.sunQuality = Math.Max(run.sunQuality, 10);
					run.nurseryQuality = Math.Max(run.nurseryQuality, 10);
				}
				ModState.SeparateUniverseSun = (int)Math.Max(0f, run.totalSun - run.spentSun);
				ModState.SeparateUniverseHP = run.health;
				ModState.SeparateUniverseResearch = run.researchPoints;
			}
			if (ModState.AutoCollectSunAndCoins && instance2.sunViews != null && instance2.sunViews.Count > 0)
			{
				List<string> list = new List<string>();
				Il2CppSystem.Collections.Generic.Dictionary<string, CoinSun>.Enumerator enumerator = instance2.sunViews.GetEnumerator();
				while (enumerator.MoveNext())
				{
					Il2CppSystem.Collections.Generic.KeyValuePair<string, CoinSun> current = enumerator.Current;
					list.Add(current.Key);
				}
				foreach (string item in list)
				{
					try
					{
						instance2.CollectGardenSun(item);
					}
					catch
					{
					}
				}
			}
		}
		TravelRogueManager instance3 = TravelRogueManager.Instance;
		ModState.InTravelRogue = (Object)(object)instance3 != (Object)null && ((Component)instance3).gameObject.activeInHierarchy;
		if (ModState.InTravelRogue && (Object)(object)instance3 != (Object)null)
		{
			TravelRogueRunData run2 = TravelRogueManager.run;
			if (run2 != null && ModState.TravelRogueGodMode)
			{
				run2.maxHealth = Math.Max(run2.maxHealth, 99999);
				run2.health = run2.maxHealth;
				run2.freeRefreshes = Math.Max(run2.freeRefreshes, 999);
			}
			if (instance3.activeCardSlots != null)
			{
				foreach (CardUI item2 in (Il2CppArrayBase<CardUI>)(object)instance3.activeCardSlots)
				{
					if (!((Object)(object)item2 == (Object)null))
					{
						if (ModState.NoPlantCooldown)
						{
							item2.CD = item2.fullCD;
							item2.isAvailable = true;
							item2.disabled = false;
						}
						if (ModState.NoSunCost)
						{
							item2.theSeedCost = 0;
							item2.snowAddCost = false;
							item2.nightAddCost = false;
						}
					}
				}
			}
		}
		try
		{
			Npz.Board instance4 = Npz.Board.Instance;
			ModState.InParallelUniverse = (Object)(object)instance4 != (Object)null;
			if ((Object)(object)instance4 != (Object)null)
			{
				UpdateParallelUniverse(instance4);
			}
		}
		catch
		{
			ModState.InParallelUniverse = false;
		}
		if (ModState.NoToolCooldown)
		{
			ResetTool((InGameTool?)(object)Shovel.Instance);
			ResetTool((InGameTool?)(object)Glove.Instance);
			ResetTool((InGameTool?)(object)Hammer.Instance);
		}
		Board activeBoard = GetActiveBoard();
		if ((Object)(object)activeBoard == (Object)null)
		{
			ModState.InBoard = false;
			return;
		}
		ModState.InBoard = true;
		ModState.BoardRows = Math.Max(1, activeBoard.rowNum);
		ModState.BoardCols = Math.Max(1, activeBoard.columnNum);
		ModState.CurrentWave = activeBoard.theWave;
		ModState.MaxWave = activeBoard.theMaxWave;
		Mouse instance5 = Mouse.Instance;
		if ((Object)(object)instance5 != (Object)null)
		{
			ModState.MouseRow = instance5.theMouseRow;
			ModState.MouseCol = instance5.theMouseColumn;
		}
		if (ModState.InfiniteSun && activeBoard.theSun < ModState.TargetSun)
		{
			activeBoard.theSun = ModState.TargetSun;
			InGameUI instance6 = InGameUI.Instance;
			if (instance6 != null)
			{
				instance6.UpdateSunDisplay();
			}
		}
		ModState.CurrentSun = activeBoard.theSun;
		activeBoard.sunEfficiency = ModState.SunEfficiencyMultiplier;
		activeBoard.moneyEfficiency = ModState.MoneyEfficiencyMultiplier;
		activeBoard.bulletStrikeMultiplier = (ModState.OneHitKillBullets ? 999999f : ModState.BulletDamageMultiplier);
		activeBoard.showZombieHealth = ModState.ShowHealthBars;
		activeBoard.showPlantHealth = (ModState.ShowHealthBars ? 1 : 0);
		activeBoard.eventWaveCountdownPaused = ModState.PauseWaveTimer;
		if (ModState.RemoveFog && (Object)(object)activeBoard.fog != (Object)null && activeBoard.fog.activeSelf)
		{
			activeBoard.fog.SetActive(false);
		}
		if (ModState.AutoRespawnLawnmowers && activeBoard.mowerArray != null && activeBoard.mowerArray.Count < activeBoard.rowNum)
		{
			try
			{
				if (activeBoard.roadType != null)
				{
					CreateMower instance7 = CreateMower.Instance;
					if (instance7 != null)
					{
						instance7.SetMowers(activeBoard.roadType);
					}
				}
			}
			catch
			{
			}
		}
		if (ModState.OdysseyEverywhere)
		{
			Board.BoardTag boardTag = activeBoard.boardTag;
			boardTag.enableTravelPlant = true;
			boardTag.enableAllTravelPlant = true;
			boardTag.enableTravelBuff = true;
			activeBoard.boardTag = boardTag;
		}
		if (ModState.NoPlantCooldown)
		{
			activeBoard.freeCD = true;
		}
		if (_capturedBoardPtr != ((Il2CppObjectBase)activeBoard).Pointer)
		{
			_capturedBoardPtr = ((Il2CppObjectBase)activeBoard).Pointer;
			_origLimPlantCount = activeBoard.theLimPlantCount;
			_origCardCountLimit = activeBoard.cardCountLimit;
			_origAutoNextWave = activeBoard.autoNextWaveEnabled;
		}
		activeBoard.theLimPlantCount = (ModState.NoPlantLimit ? 9999 : _origLimPlantCount);
		activeBoard.cardCountLimit = (ModState.MaxCardSlots ? 99 : _origCardCountLimit);
		if (ModState.MaxCardSlots)
		{
			try
			{
				InGameUI instance8 = InGameUI.Instance;
				CardSlotManager val = ((instance8 != null) ? instance8.CardSlotManager : null);
				if (val != null)
				{
					val.SetMaxCardCount(CardSlotManager.MaxSlotCount);
				}
			}
			catch
			{
			}
		}
		activeBoard.autoNextWaveEnabled = ModState.AutoNextWave || _origAutoNextWave;
		InGameUI instance9 = InGameUI.Instance;
		if ((Object)(object)instance9 != (Object)null && instance9.cards != null)
		{
			Il2CppSystem.Collections.Generic.HashSet<CardUI>.Enumerator enumerator4 = instance9.cards.GetEnumerator();
			while (enumerator4.MoveNext())
			{
				CardUI current4 = enumerator4.Current;
				if (!((Object)(object)current4 == (Object)null))
				{
					if (ModState.NoPlantCooldown)
					{
						current4.CD = current4.fullCD;
						current4.isAvailable = true;
						current4.disabled = false;
					}
					if (ModState.NoSunCost)
					{
						current4.theSeedCost = 0;
						current4.snowAddCost = false;
						current4.nightAddCost = false;
					}
				}
			}
		}
		if (ModState.NoToolCooldown)
		{
			ResetTool((InGameTool?)(object)Shovel.Instance);
			ResetTool((InGameTool?)(object)Glove.Instance);
			ResetTool((InGameTool?)(object)Hammer.Instance);
		}
		if (ModState.AutoCollectSunAndCoins)
		{
			foreach (CoinSun item3 in Object.FindObjectsOfType<CoinSun>())
			{
				if ((Object)(object)item3 != (Object)null && ((Component)item3).gameObject.activeInHierarchy)
				{
					item3.Die();
				}
			}
			foreach (CoinMoney item4 in Object.FindObjectsOfType<CoinMoney>())
			{
				if ((Object)(object)item4 != (Object)null && ((Component)item4).gameObject.activeInHierarchy)
				{
					item4.Die();
				}
			}
		}
		if (ModState.AutoCollectCards)
		{
			foreach (DroppedCard item5 in Object.FindObjectsOfType<DroppedCard>())
			{
				if ((Object)(object)item5 != (Object)null && ((Component)item5).gameObject.activeInHierarchy)
				{
					((CardUI)item5).OnMouseDown();
				}
			}
		}
		BoardEntity boardEntity = activeBoard.boardEntity;
		Il2CppSystem.Collections.Generic.List<Plant> val2 = ((boardEntity != null) ? boardEntity.plants : null);
		if (val2 != null)
		{
			ModState.ActivePlantsCount = val2.Count;
			int num = 0;
			if (ModState.InsaneFireRate)
			{
				bool flag = activeBoard.zombieArray != null && activeBoard.zombieArray.Count > 0;
				if (!ModState.FireRateOnlyWithZombies | flag)
				{
					float num2 = Math.Clamp(ModState.FireRateShotsPerSecond, 1f, 1000f);
					_fireRateAccumulator += Time.deltaTime * num2;
					num = (int)_fireRateAccumulator;
					_fireRateAccumulator -= num;
					if (num > ModState.FireRateMaxVolleysPerFrame)
					{
						num = ModState.FireRateMaxVolleysPerFrame;
					}
				}
				else
				{
					_fireRateAccumulator = 0f;
				}
			}
			bool suppressSound = ModState.SuppressSound;
			if (num > 0 && ModState.FireRateSoundSuppress)
			{
				ModState.SuppressSound = true;
			}
			bool flag2 = false;
			if (ModState.AutoMaxUpgradePlants)
			{
				_autoUpgradeTimer += Time.unscaledDeltaTime;
				if (_autoUpgradeTimer >= 0.5f)
				{
					_autoUpgradeTimer = 0f;
					flag2 = true;
				}
			}
			for (int j = 0; j < val2.Count; j++)
			{
				Plant val3 = val2[j];
				if ((Object)(object)val3 == (Object)null)
				{
					continue;
				}
				if (num > 0)
				{
					FireInsane(val3, num);
				}
				if (ModState.NoPlantDamage)
				{
					val3.invincible = true;
					val3.uncrashable = true;
					val3.undead = true;
				}
				if (ModState.AutoHealPlants && val3.thePlantHealth < val3.thePlantMaxHealth)
				{
					val3.thePlantHealth = val3.thePlantMaxHealth;
				}
				if (ModState.AlwaysActivePlants)
				{
					val3.alwaysLightUp = true;
					if (val3.disableCount > 0)
					{
						try
						{
							val3.TryBeActive(true);
						}
						catch
						{
						}
					}
				}
				if (ModState.PlantRapidFire)
				{
					val3.thePlantAttackCountDown = Math.Min(val3.thePlantAttackCountDown, 0.01f);
					val3.thePlantProduceCountDown = Math.Min(val3.thePlantProduceCountDown, 0.01f);
				}
				if (flag2 && val3.theLevel < 10)
				{
					try
					{
						val3.Upgrade(val3.theLevel + 1, true, false);
					}
					catch
					{
					}
				}
				if (ModState.PlantSuperSkills && Time.frameCount % 60 == 0)
				{
					try
					{
						val3.SuperSkill();
					}
					catch
					{
					}
				}
				if (!_plantBaseStats.TryGetValue(((Il2CppObjectBase)val3).Pointer, out var value))
				{
					value = new PlantBaseStats(Math.Max(1, val3.thePlantMaxHealth), val3.attackDamage, val3.thePlantAttackInterval, val3.thePlantProduceInterval, val3.thePlantSpeed);
					_plantBaseStats[((Il2CppObjectBase)val3).Pointer] = value;
				}
				if (ModState.HugePlantHealth)
				{
					val3.thePlantMaxHealth = ModState.HugePlantHealthValue;
					val3.thePlantHealth = ModState.HugePlantHealthValue;
				}
				else if (Math.Abs(ModState.PlantHealthMultiplier - 1f) > 0.01f)
				{
					int num3 = (int)Math.Clamp((double)value.MaxHp * (double)ModState.PlantHealthMultiplier, 1.0, 2147483647.0);
					if (val3.thePlantMaxHealth != num3)
					{
						float value2 = ((val3.thePlantMaxHealth > 0) ? ((float)val3.thePlantHealth / (float)val3.thePlantMaxHealth) : 1f);
						val3.thePlantMaxHealth = num3;
						val3.thePlantHealth = Math.Max(1, (int)((float)num3 * Math.Clamp(value2, 0f, 1f)));
					}
				}
				if (Math.Abs(ModState.PlantDamageMultiplier - 1f) > 0.01f && value.AttackDamage > 0)
				{
					val3.attackDamage = (int)Math.Clamp((double)value.AttackDamage * (double)ModState.PlantDamageMultiplier, 1.0, 2147483647.0);
				}
				if (Math.Abs(ModState.PlantAttackSpeedMultiplier - 1f) > 0.01f)
				{
					float num4 = Math.Max(0.1f, ModState.PlantAttackSpeedMultiplier);
					if (value.AttackInterval > 0f)
					{
						val3.thePlantAttackInterval = Math.Max(0.02f, value.AttackInterval / num4);
					}
					if (value.ProduceInterval > 0f)
					{
						val3.thePlantProduceInterval = Math.Max(0.05f, value.ProduceInterval / num4);
					}
					val3.thePlantSpeed = value.Speed * num4;
				}
				if (Math.Abs(ModState.PlantSizeMultiplier - 1f) > 0.02f)
				{
					((Component)val3).transform.localScale = Vector3.one * ModState.PlantSizeMultiplier;
				}
			}
			ModState.SuppressSound = suppressSound;
		}
		Il2CppSystem.Collections.Generic.List<Zombie> zombieArray = activeBoard.zombieArray;
		if (zombieArray != null)
		{
			ModState.ActiveZombiesCount = zombieArray.Count;
			for (int k = 0; k < zombieArray.Count; k++)
			{
				Zombie val4 = zombieArray[k];
				if ((Object)(object)val4 == (Object)null || val4.beforeDying)
				{
					continue;
				}
				if (!_zombieBaseStats.TryGetValue(((Il2CppObjectBase)val4).Pointer, out var value3))
				{
					value3 = new ZombieBaseStats(Math.Max(1L, val4.theMaxHealth), val4.theFirstArmorMaxHealth, val4.theSecondArmorMaxHealth, (val4.theOriginSpeed > 0f) ? val4.theOriginSpeed : val4.theSpeed, val4.theAttackDamage);
					_zombieBaseStats[((Il2CppObjectBase)val4).Pointer] = value3;
				}
				if (ModState.OneHitKillZombies)
				{
					val4.theHealth = Math.Min(val4.theHealth, 1L);
					val4.theFirstArmorHealth = 0;
					val4.theSecondArmorHealth = 0;
				}
				else
				{
					if (Math.Abs(ModState.ZombieHealthMultiplier - 1f) > 0.01f)
					{
						long num5 = (long)Math.Clamp((double)value3.MaxHp * (double)ModState.ZombieHealthMultiplier, 1.0, 9.223372036854776E+18);
						if (val4.theMaxHealth != num5)
						{
							double value4 = ((val4.theMaxHealth > 0) ? ((double)val4.theHealth / (double)val4.theMaxHealth) : 1.0);
							val4.theMaxHealth = num5;
							val4.theHealth = Math.Max(1L, (long)((double)num5 * Math.Clamp(value4, 0.0, 1.0)));
						}
					}
					if (ModState.ZombieNoArmor)
					{
						val4.theFirstArmorMaxHealth = 0;
						val4.theSecondArmorMaxHealth = 0;
						val4.theFirstArmorHealth = 0;
						val4.theSecondArmorHealth = 0;
					}
					else if (Math.Abs(ModState.ZombieArmorMultiplier - 1f) > 0.01f)
					{
						if (value3.Armor1 > 0)
						{
							int num6 = (int)Math.Clamp((double)value3.Armor1 * (double)ModState.ZombieArmorMultiplier, 0.0, 2147483647.0);
							if (val4.theFirstArmorMaxHealth != num6)
							{
								val4.theFirstArmorMaxHealth = num6;
								val4.theFirstArmorHealth = Math.Min(val4.theFirstArmorHealth, num6);
							}
						}
						if (value3.Armor2 > 0)
						{
							int num7 = (int)Math.Clamp((double)value3.Armor2 * (double)ModState.ZombieArmorMultiplier, 0.0, 2147483647.0);
							if (val4.theSecondArmorMaxHealth != num7)
							{
								val4.theSecondArmorMaxHealth = num7;
								val4.theSecondArmorHealth = Math.Min(val4.theSecondArmorHealth, num7);
							}
						}
					}
				}
				if (ModState.FreezeAllZombies)
				{
					val4.theSpeed = 0f;
				}
				else if (Math.Abs(ModState.ZombieSpeedMultiplier - 1f) > 0.01f)
				{
					val4.theSpeed = value3.Speed * ModState.ZombieSpeedMultiplier;
				}
				if (ModState.ZombieNoAttack)
				{
					val4.theAttackDamage = 0;
				}
				else if (Math.Abs(ModState.ZombieDamageMultiplier - 1f) > 0.01f)
				{
					val4.theAttackDamage = (int)Math.Clamp((double)value3.AttackDamage * (double)ModState.ZombieDamageMultiplier, 0.0, 2147483647.0);
				}
				if (Math.Abs(ModState.ZombieSizeMultiplier - 1f) > 0.02f)
				{
					((Component)val4).transform.localScale = Vector3.one * ModState.ZombieSizeMultiplier;
				}
			}
		}
		if (zombieArray != null && ModState.AutoMindControlZombies)
		{
			for (int l = 0; l < zombieArray.Count; l++)
			{
				Zombie val5 = zombieArray[l];
				if (!((Object)(object)val5 == (Object)null) && !val5.beforeDying && !val5.isMindControlled)
				{
					try
					{
						val5.SetMindControl(0);
					}
					catch
					{
					}
				}
			}
		}
		if (zombieArray != null && ModState.AutoKillZombies)
		{
			for (int num8 = zombieArray.Count - 1; num8 >= 0; num8--)
			{
				Zombie val6 = zombieArray[num8];
				if (!((Object)(object)val6 == (Object)null) && !val6.isMindControlled)
				{
					try
					{
						val6.Die(0);
					}
					catch
					{
					}
				}
			}
		}
		_cleanupTimer += Time.unscaledDeltaTime;
		if (_cleanupTimer > 15f)
		{
			_cleanupTimer = 0f;
			if (_plantBaseStats.Count > 2000)
			{
				_plantBaseStats.Clear();
			}
			if (_zombieBaseStats.Count > 2000)
			{
				_zombieBaseStats.Clear();
			}
		}
	}

	private static void FireInsane(Plant p, int volleys)
	{
		if ((Object)(object)p == (Object)null || p.dying || p.thePlantHealth <= 0 || (Object)(object)p.shoot == (Object)null)
		{
			return;
		}
		Shooter val;
		try
		{
			val = ((Il2CppObjectBase)p).TryCast<Shooter>();
		}
		catch
		{
			return;
		}
		if ((Object)(object)val == (Object)null)
		{
			return;
		}
		if (ModState.FireRateGodMode)
		{
			p.invincible = true;
			p.uncrashable = true;
			p.undead = true;
		}
		for (int i = 0; i < volleys; i++)
		{
			try
			{
				val.Shoot1();
			}
			catch
			{
			}
			if (ModState.FireRateAlsoShoot2)
			{
				try
				{
					val.Shoot2();
				}
				catch
				{
				}
			}
		}
	}

	public static void SetSunExact(int value)
	{
		Board activeBoard = GetActiveBoard();
		if ((Object)(object)activeBoard == (Object)null)
		{
			ModState.StatusMessage = "Not in a level!";
			return;
		}
		activeBoard.SetSun(Math.Max(0, value));
		InGameUI instance = InGameUI.Instance;
		if (instance != null)
		{
			instance.UpdateSunDisplay();
		}
		ModState.StatusMessage = $"Sun set to {value:N0}.";
	}

	public static void SetMoneyExact(int value)
	{
		Board activeBoard = GetActiveBoard();
		if ((Object)(object)activeBoard == (Object)null)
		{
			ModState.StatusMessage = "Not in a level!";
			return;
		}
		activeBoard.SetMoney(Math.Max(0, value));
		ModState.StatusMessage = $"Money set to {value:N0}.";
	}

	public static void MaxUpgradeAllPlants()
	{
		Board? activeBoard = GetActiveBoard();
		object obj;
		if (activeBoard == null)
		{
			obj = null;
		}
		else
		{
			BoardEntity boardEntity = activeBoard.boardEntity;
			obj = ((boardEntity != null) ? boardEntity.plants : null);
		}
		Il2CppSystem.Collections.Generic.List<Plant> val = (Il2CppSystem.Collections.Generic.List<Plant>)obj;
		if (val == null)
		{
			ModState.StatusMessage = "No plants to upgrade.";
			return;
		}
		int num = 0;
		for (int i = 0; i < val.Count; i++)
		{
			Plant val2 = val[i];
			if ((Object)(object)val2 == (Object)null)
			{
				continue;
			}
			try
			{
				if (val2.Upgrade(10, true, false))
				{
					num++;
				}
			}
			catch
			{
			}
		}
		ModState.StatusMessage = $"Upgraded {num} plant(s) toward max level.";
	}

	public static void TriggerSuperSkills()
	{
		Board? activeBoard = GetActiveBoard();
		object obj;
		if (activeBoard == null)
		{
			obj = null;
		}
		else
		{
			BoardEntity boardEntity = activeBoard.boardEntity;
			obj = ((boardEntity != null) ? boardEntity.plants : null);
		}
		Il2CppSystem.Collections.Generic.List<Plant> val = (Il2CppSystem.Collections.Generic.List<Plant>)obj;
		if (val == null)
		{
			ModState.StatusMessage = "No plants to trigger.";
			return;
		}
		int num = 0;
		for (int i = 0; i < val.Count; i++)
		{
			Plant val2 = val[i];
			if ((Object)(object)val2 == (Object)null)
			{
				continue;
			}
			try
			{
				if (val2.SuperSkill())
				{
					num++;
				}
			}
			catch
			{
			}
		}
		ModState.StatusMessage = $"Triggered super skills on {num} plant(s).";
	}

	public static void DoomAllRows()
	{
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		Board activeBoard = GetActiveBoard();
		if (((activeBoard != null) ? activeBoard.boardAction : null) == null)
		{
			ModState.StatusMessage = "Not in a level!";
			return;
		}
		int num = Math.Max(0, activeBoard.columnNum / 2);
		int num2 = Math.Max(1, activeBoard.rowNum);
		for (int i = 0; i < num2; i++)
		{
			try
			{
				activeBoard.boardAction.SetDoom(num, i, false, Vector2.zero, 999999, new Il2CppSystem.Collections.Generic.List<DoomEffect>(), true, (PlantType)(-1), (ParticleType)25);
			}
			catch
			{
			}
		}
		ModState.StatusMessage = $"Doom Shroom dropped on all {num2} rows!";
	}

	private static void ResetTool(InGameTool? tool)
	{
		if (!((Object)(object)tool == (Object)null))
		{
			tool.CD = tool.fullCD;
			tool.eventCooldown = 0f;
			tool.avaliable = true;
			if ((Object)(object)tool.cdMask != (Object)null)
			{
				tool.cdMask.fillAmount = 0f;
			}
		}
	}

	private static void UpdateParallelUniverse(Npz.Board npBoard)
	{
		//IL_0313: Unknown result type (might be due to invalid IL or missing references)
		//IL_031d: Unknown result type (might be due to invalid IL or missing references)
		//IL_04a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_04af: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			ModState.BoardRows = Math.Max(1, npBoard.RowNum);
			ModState.BoardCols = Math.Max(1, npBoard.ColumNum);
			if (npBoard.boardSpawner != null)
			{
				ModState.CurrentWave = npBoard.boardSpawner.currentWave;
				ModState.MaxWave = npBoard.boardSpawner.maxWave;
			}
			if (ModState.InfiniteSun && npBoard.theSun < ModState.TargetSun)
			{
				npBoard.theSun = ModState.TargetSun;
				try
				{
					npBoard.RefreshSun();
				}
				catch
				{
				}
			}
			ModState.CurrentSun = npBoard.theSun;
			npBoard.showZombieHealth = ModState.ShowHealthBars;
			npBoard.showPlantHealth = (ModState.ShowHealthBars ? 1 : 0);
			Npz.InGameUI inGameUI = npBoard.inGameUI;
			if ((Object)(object)inGameUI != (Object)null)
			{
				if (inGameUI.seedBankCards != null)
				{
					for (int i = 0; i < inGameUI.seedBankCards.Count; i++)
					{
						Npz.InGameUI.CardDisplay val = inGameUI.seedBankCards[i];
						if (((val != null) ? val.cards : null) != null)
						{
							for (int j = 0; j < val.cards.Count; j++)
							{
								ApplyNewPvzCard(val.cards[j]);
							}
						}
					}
				}
				if (inGameUI.cardsOnConveyBelt != null)
				{
					for (int k = 0; k < inGameUI.cardsOnConveyBelt.Count; k++)
					{
						ApplyNewPvzCard(inGameUI.cardsOnConveyBelt[k]);
					}
				}
				if (ModState.NoToolCooldown)
				{
					ResetNewPvzTool((Npz.InGameTool?)(object)inGameUI.gloveTool);
					ResetNewPvzTool((Npz.InGameTool?)(object)inGameUI.shovelTool);
					ResetNewPvzTool((Npz.InGameTool?)(object)inGameUI.fertilizerTool);
				}
			}
			if (ModState.AutoCollectSunAndCoins && npBoard.particles != null)
			{
				for (int num = npBoard.particles.Count - 1; num >= 0; num--)
				{
					Npz.Particle val2 = npBoard.particles[num];
					if (!((Object)(object)val2 == (Object)null))
					{
						Npz.Sun val3 = ((Il2CppObjectBase)val2).TryCast<Npz.Sun>();
						if ((Object)(object)val3 != (Object)null && !val3.IsCollecting)
						{
							try
							{
								val3.Collect();
							}
							catch
							{
							}
						}
					}
				}
			}
			if (npBoard.plants != null)
			{
				ModState.ActivePlantsCount = npBoard.plants.Count;
				int num2 = 0;
				if (ModState.InsaneFireRate)
				{
					bool flag = npBoard.zombies != null && npBoard.zombies.Count > 0;
					if (!ModState.FireRateOnlyWithZombies | flag)
					{
						float num3 = Math.Clamp(ModState.FireRateShotsPerSecond, 1f, 1000f);
						_fireRateAccumulator += Time.deltaTime * num3;
						num2 = (int)_fireRateAccumulator;
						_fireRateAccumulator -= num2;
						if (num2 > ModState.FireRateMaxVolleysPerFrame)
						{
							num2 = ModState.FireRateMaxVolleysPerFrame;
						}
					}
				}
				Npz.HealthComponent val6 = default;
				for (int l = 0; l < npBoard.plants.Count; l++)
				{
					Npz.GameEntity val4 = npBoard.plants[l];
					if ((Object)(object)val4 == (Object)null || val4.dying)
					{
						continue;
					}
					Npz.PlantEntity val5 = ((Il2CppObjectBase)val4).TryCast<Npz.PlantEntity>();
					if ((Object)(object)val5 == (Object)null)
					{
						continue;
					}
					if (ModState.AlwaysActivePlants && val5.isAsleep)
					{
						try
						{
							val5.SetSleeping(false);
						}
						catch
						{
						}
					}
					if (Math.Abs(ModState.PlantAttackSpeedMultiplier - 1f) > 0.01f)
					{
						val4.Speed = ModState.PlantAttackSpeedMultiplier;
					}
					if (Math.Abs(ModState.PlantSizeMultiplier - 1f) > 0.02f)
					{
						((Component)val4).transform.localScale = Vector3.one * ModState.PlantSizeMultiplier;
					}
					if (val4.TryGetEntityComponent<Npz.HealthComponent>(out val6) && val6 != null)
					{
						if (ModState.NoPlantDamage)
						{
							val6.unbreakable = true;
						}
						if (ModState.HugePlantHealth)
						{
							val6.MaxHealth = ModState.HugePlantHealthValue;
							val6.currentHealth = ModState.HugePlantHealthValue;
						}
						else if (ModState.AutoHealPlants && val6.currentHealth < val6.MaxHealth)
						{
							val6.currentHealth = val6.MaxHealth;
						}
					}
					if (num2 <= 0)
					{
						continue;
					}
					for (int m = 0; m < num2; m++)
					{
						try
						{
							val5.AnimShoot();
						}
						catch
						{
						}
					}
				}
			}
			if (npBoard.zombies == null)
			{
				return;
			}
			ModState.ActiveZombiesCount = npBoard.zombies.Count;
			for (int num4 = npBoard.zombies.Count - 1; num4 >= 0; num4--)
			{
				Npz.GameEntity val7 = npBoard.zombies[num4];
				if (!((Object)(object)val7 == (Object)null) && !val7.dying)
				{
					Npz.ZombieEntity val8 = ((Il2CppObjectBase)val7).TryCast<Npz.ZombieEntity>();
					if (!((Object)(object)val8 == (Object)null))
					{
						if (ModState.AutoKillZombies)
						{
							try
							{
								val8.Die((Npz.ZombieDeathReason)0);
							}
							catch
							{
							}
						}
						else
						{
							if (ModState.FreezeAllZombies)
							{
								val7.Speed = 0f;
							}
							else if (Math.Abs(ModState.ZombieSpeedMultiplier - 1f) > 0.01f)
							{
								val7.Speed = ModState.ZombieSpeedMultiplier;
							}
							if (Math.Abs(ModState.ZombieSizeMultiplier - 1f) > 0.02f)
							{
								((Component)val7).transform.localScale = Vector3.one * ModState.ZombieSizeMultiplier;
							}
							Npz.HealthComponent health = val8.health;
							if (health != null)
							{
								if (ModState.OneHitKillZombies)
								{
									health.currentHealth = Math.Min(health.currentHealth, 1f);
									if (health.FirstArmor != null)
									{
										((Npz.ArmorComponent)health.FirstArmor).Health = 0f;
									}
									if (health.SecondArmor != null)
									{
										((Npz.ArmorComponent)health.SecondArmor).Health = 0f;
									}
								}
								else if (ModState.ZombieNoArmor)
								{
									if (health.FirstArmor != null)
									{
										((Npz.ArmorComponent)health.FirstArmor).Health = 0f;
									}
									if (health.SecondArmor != null)
									{
										((Npz.ArmorComponent)health.SecondArmor).Health = 0f;
									}
								}
							}
						}
					}
				}
			}
		}
		catch
		{
		}
	}

	private static void ApplyNewPvzCard(Npz.Card? card)
	{
		if ((Object)(object)card == (Object)null)
		{
			return;
		}
		bool flag = false;
		if (ModState.NoPlantCooldown && card.CD < card.maxCD)
		{
			card.CD = card.maxCD;
			flag = true;
		}
		if (ModState.NoSunCost && card.cost != 0)
		{
			card.cost = 0;
			flag = true;
		}
		if (!flag)
		{
			return;
		}
		try
		{
			card.RefreshCostAndCD();
		}
		catch
		{
		}
	}

	private static void ResetNewPvzTool(Npz.InGameTool? tool)
	{
		if (!((Object)(object)tool == (Object)null))
		{
			tool.CooldownRemaining = 0f;
			try
			{
				tool.RefreshCooldown();
			}
			catch
			{
			}
			if ((Object)(object)tool.cooldownShadow != (Object)null)
			{
				tool.cooldownShadow.fillAmount = 0f;
			}
		}
	}

	public static void SpawnNewPvzPlant(int col, int row, Npz.PlantType plantType)
	{
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		Npz.Board instance = Npz.Board.Instance;
		Npz.EntityManager instance2 = Singleton<Npz.EntityManager>.Instance;
		if ((Object)(object)instance == (Object)null || instance2 == null)
		{
			ModState.StatusMessage = "Not in Parallel Universe!";
			return;
		}
		col = Math.Clamp(col, 0, Math.Max(0, instance.ColumNum - 1));
		row = Math.Clamp(row, 0, Math.Max(0, instance.RowNum - 1));
		try
		{
			Npz.Grid grid = null;
			if (!instance.TryGetGrid(col, row, out grid) || (Object)(object)grid == (Object)null)
			{
				ModState.StatusMessage = $"[Parallel] Invalid grid tile ({col}, {row}).";
				return;
			}
			Npz.PlantEntity created = instance2.CreatePlant(instance, plantType, col, row);
			ModState.StatusMessage = ((Object)(object)created != (Object)null)
				? $"[Parallel] Spawned {plantType} at ({col}, {row})."
				: $"[Parallel] Could not spawn {plantType} at ({col}, {row}); the grid or placement rules rejected it.";
		}
		catch (Exception ex)
		{
			ModState.StatusMessage = $"[Parallel] Spawn failed: {ex.Message}";
		}
	}

	public static void SpawnParallelPlantAtMouse()
	{
		Npz.Board board = Npz.Board.Instance;
		if ((Object)(object)board == (Object)null)
		{
			ModState.StatusMessage = "Not in Parallel Universe!";
			return;
		}
		try
		{
			Npz.Grid grid = board.MouseGrid;
			if ((Object)(object)grid == (Object)null)
			{
				ModState.StatusMessage = "[Parallel] No grid tile under the mouse.";
				return;
			}
			int index = Math.Clamp(ModState.ParallelUniversePlantIndex, 0, Math.Max(0, NewPvzPlantValues.Length - 1));
			if (NewPvzPlantValues.Length == 0)
			{
				ModState.StatusMessage = "[Parallel] No plant types are available.";
				return;
			}
			SpawnNewPvzPlant(grid.column, grid.row, NewPvzPlantValues[index]);
		}
		catch (Exception ex)
		{
			ModState.StatusMessage = $"[Parallel] Mouse spawn failed: {ex.Message}";
		}
	}

	public static void FillNewPvzLawn(Npz.PlantType plantType)
	{
		//IL_00a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		Npz.Board instance = Npz.Board.Instance;
		Npz.EntityManager instance2 = Singleton<Npz.EntityManager>.Instance;
		if ((Object)(object)instance == (Object)null || instance2 == null)
		{
			ModState.StatusMessage = "Not in Parallel Universe!";
			return;
		}
		int num = Math.Max(1, instance.RowNum);
		int num2 = Math.Max(1, instance.ColumNum);
		int num3 = 0;
		for (int i = 0; i < num; i++)
		{
			for (int j = 0; j < num2; j++)
			{
				if ((Object)(object)instance2.CreatePlant(instance, plantType, j, i) != (Object)null)
				{
					num3++;
				}
			}
		}
		ModState.StatusMessage = $"[Parallel] Filled lawn with {num3}x {plantType}!";
	}

	public static void SpawnNewPvzZombie(int row, float x, Npz.ZombieType zombieType, int count)
	{
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_007c: Unknown result type (might be due to invalid IL or missing references)
		Npz.Board instance = Npz.Board.Instance;
		Npz.EntityManager instance2 = Singleton<Npz.EntityManager>.Instance;
		if ((Object)(object)instance == (Object)null || instance2 == null)
		{
			ModState.StatusMessage = "Not in Parallel Universe!";
			return;
		}
		int num = 0;
		for (int i = 0; i < count; i++)
		{
			if ((Object)(object)instance2.CreateZombie(instance, zombieType, x + (float)i * 0.25f, row) != (Object)null)
			{
				num++;
			}
		}
		ModState.StatusMessage = $"[Parallel] Spawned {num}x {zombieType} at row {row}.";
	}

	public static void SpawnParallelZombieAtMouse()
	{
		Npz.Board board = Npz.Board.Instance;
		Npz.EntityManager manager = Singleton<Npz.EntityManager>.Instance;
		if ((Object)(object)board == (Object)null || manager == null)
		{
			ModState.StatusMessage = "Not in Parallel Universe!";
			return;
		}
		try
		{
			Npz.Grid grid = board.MouseGrid;
			if ((Object)(object)grid == (Object)null)
			{
				ModState.StatusMessage = "[Parallel] No grid tile under the mouse.";
				return;
			}
			int index = Math.Clamp(ModState.ParallelUniverseZombieIndex, 0, Math.Max(0, NewPvzZombieValues.Length - 1));
			if (NewPvzZombieValues.Length == 0)
			{
				ModState.StatusMessage = "[Parallel] No zombie types are available.";
				return;
			}
			int count = Math.Max(1, ModState.ZombieSpawnCount);
			int spawned = 0;
			for (int i = 0; i < count; i++)
			{
				Npz.ZombieEntity zombie = manager.CreateZombie(board, NewPvzZombieValues[index], grid.column, grid.row);
				if ((Object)(object)zombie != (Object)null)
				{
					spawned++;
				}
			}
			ModState.StatusMessage = $"[Parallel] Spawned {spawned}x {NewPvzZombieValues[index]} at ({grid.column}, {grid.row}).";
		}
		catch (Exception ex)
		{
			ModState.StatusMessage = $"[Parallel] Zombie mouse spawn failed: {ex.Message}";
		}
	}

	public static List<(int col, int row)> GetPatternCoords(int centerCol, int centerRow, MultiPlacePattern pattern, int size, int spacing, int maxCols, int maxRows)
	{
		HashSet<(int, int)> hashSet = new HashSet<(int, int)>();
		size = Math.Max(1, size);
		spacing = Math.Max(1, spacing);
		int firstOffset = -(size / 2);
		int lastOffset = firstOffset + size - 1;
		switch (pattern)
		{
		case MultiPlacePattern.Single:
			hashSet.Add((centerCol, centerRow));
			break;
		case MultiPlacePattern.HorizontalLine:
		{
			for (int num7 = firstOffset; num7 <= lastOffset; num7++)
			{
				hashSet.Add((centerCol + num7 * spacing, centerRow));
			}
			break;
		}
		case MultiPlacePattern.VerticalLine:
		{
			for (int k = firstOffset; k <= lastOffset; k++)
			{
				hashSet.Add((centerCol, centerRow + k * spacing));
			}
			break;
		}
		case MultiPlacePattern.Cross:
		{
			for (int num4 = firstOffset; num4 <= lastOffset; num4++)
			{
				hashSet.Add((centerCol + num4 * spacing, centerRow));
				hashSet.Add((centerCol, centerRow + num4 * spacing));
			}
			break;
		}
		case MultiPlacePattern.XShape:
		{
			for (int m = firstOffset; m <= lastOffset; m++)
			{
				hashSet.Add((centerCol + m * spacing, centerRow + m * spacing));
				hashSet.Add((centerCol + m * spacing, centerRow - m * spacing));
			}
			break;
		}
		case MultiPlacePattern.HollowBox:
		{
			for (int num8 = firstOffset; num8 <= lastOffset; num8++)
			{
				for (int num9 = firstOffset; num9 <= lastOffset; num9++)
				{
					if (num8 == firstOffset || num8 == lastOffset || num9 == firstOffset || num9 == lastOffset)
					{
						hashSet.Add((centerCol + num8 * spacing, centerRow + num9 * spacing));
					}
				}
			}
			break;
		}
		case MultiPlacePattern.FilledBox:
		{
			for (int num5 = firstOffset; num5 <= lastOffset; num5++)
			{
				for (int num6 = firstOffset; num6 <= lastOffset; num6++)
				{
					hashSet.Add((centerCol + num5 * spacing, centerRow + num6 * spacing));
				}
			}
			break;
		}
		case MultiPlacePattern.Checkerboard:
		{
			for (int num2 = firstOffset; num2 <= lastOffset; num2++)
			{
				for (int num3 = firstOffset; num3 <= lastOffset; num3++)
				{
					if (((num2 + num3) & 1) == 0)
					{
						hashSet.Add((centerCol + num2 * spacing, centerRow + num3 * spacing));
					}
				}
			}
			break;
		}
		case MultiPlacePattern.FullRow:
		{
			for (int n = 0; n < maxCols; n += spacing)
			{
				hashSet.Add((n, centerRow));
			}
			break;
		}
		case MultiPlacePattern.FullColumn:
		{
			for (int l = 0; l < maxRows; l += spacing)
			{
				hashSet.Add((centerCol, l));
			}
			break;
		}
		case MultiPlacePattern.EntireLawn:
		{
			for (int i = 0; i < maxRows; i += spacing)
			{
				for (int j = 0; j < maxCols; j += spacing)
				{
					hashSet.Add((j, i));
				}
			}
			break;
		}
		}
		return hashSet.Where(((int, int) p) => p.Item1 >= 0 && p.Item1 < maxCols && p.Item2 >= 0 && p.Item2 < maxRows).ToList();
	}

	public static void SpawnPattern(int centerCol, int centerRow, PlantType plantType)
	{
		//IL_0086: Unknown result type (might be due to invalid IL or missing references)
		//IL_0088: Unknown result type (might be due to invalid IL or missing references)
		//IL_0103: Unknown result type (might be due to invalid IL or missing references)
		Board activeBoard = GetActiveBoard();
		if ((Object)(object)activeBoard == (Object)null || (Object)(object)CreatePlant.Instance == (Object)null)
		{
			ModState.StatusMessage = "Must be in a level (Board) to spawn plants!";
			return;
		}
		int maxCols = Math.Max(1, activeBoard.columnNum);
		int maxRows = Math.Max(1, activeBoard.rowNum);
		List<(int, int)> patternCoords = GetPatternCoords(centerCol, centerRow, ModState.Pattern, ModState.PatternSize, ModState.PatternSpacing, maxCols, maxRows);
		int num = 0;
		foreach (var (num2, num3) in patternCoords)
		{
			if ((Object)(object)CreatePlant.Instance.SetPlant(num2, num3, plantType, (Plant)null, Vector2.zero, true, true, (Plant)null, (TravelRoguePlantData)null) != (Object)null)
			{
				num++;
			}
		}
		ModState.StatusMessage = $"Multi-placed {num}/{patternCoords.Count}x {plantType} ({ModState.Pattern}).";
	}

	public static void SpawnPatternAtMouse()
	{
		//IL_006b: Unknown result type (might be due to invalid IL or missing references)
		//IL_006d: Unknown result type (might be due to invalid IL or missing references)
		if (!((Object)(object)Mouse.Instance == (Object)null) && PlantValues.Length != 0)
		{
			int centerCol = Math.Clamp(Mouse.Instance.theMouseColumn, 0, Math.Max(0, ModState.BoardCols - 1));
			int centerRow = Math.Clamp(Mouse.Instance.theMouseRow, 0, Math.Max(0, ModState.BoardRows - 1));
			PlantType plantType = PlantValues[Math.Clamp(ModState.SelectedPlantIndex, 0, PlantValues.Length - 1)];
			SpawnPattern(centerCol, centerRow, plantType);
		}
	}

	public static void FillLawnWithSelectedPlant()
	{
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		if (!((Object)(object)GetActiveBoard() == (Object)null) && PlantValues.Length != 0)
		{
			PlantType plantType = PlantValues[Math.Clamp(ModState.SelectedPlantIndex, 0, PlantValues.Length - 1)];
			MultiPlacePattern pattern = ModState.Pattern;
			int patternSpacing = ModState.PatternSpacing;
			ModState.Pattern = MultiPlacePattern.EntireLawn;
			ModState.PatternSpacing = 1;
			SpawnPattern(0, 0, plantType);
			ModState.Pattern = pattern;
			ModState.PatternSpacing = patternSpacing;
		}
	}

	public static void SpawnInZenGarden(int col, int row, PlantType plantType)
	{
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)GardenUI.Instance == (Object)null)
		{
			ModState.StatusMessage = "Open Zen Garden first!";
			return;
		}
		CreatePlant.SetPlantInGarden(col, row, plantType, (Transform)null, false, true, true);
		ModState.StatusMessage = $"Spawned {plantType} in Zen Garden at ({col}, {row}).";
	}

	public static void SpawnZombie(int row, float x, ZombieType zombieType, bool mindControlled, int count = 1)
	{
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_0084: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)GetActiveBoard() == (Object)null || (Object)(object)CreateZombie.Instance == (Object)null)
		{
			ModState.StatusMessage = "Must be in a level (Board) to spawn zombies!";
			return;
		}
		int num = 0;
		for (int i = 0; i < count; i++)
		{
			if ((Object)(object)CreateZombie.Instance.SetZombie(row, zombieType, x + (float)i * 0.25f, mindControlled, true) != (Object)null)
			{
				num++;
			}
		}
		ModState.StatusMessage = $"Spawned {num}x {zombieType} at row {row}, x={x:F1}.";
	}

	public static void SpawnZombieAtMouse()
	{
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		if (!((Object)(object)Mouse.Instance == (Object)null) && ZombieValues.Length != 0)
		{
			int row = Math.Clamp(Mouse.Instance.theMouseRow, 0, Math.Max(0, ModState.BoardRows - 1));
			float mouseX = Mouse.Instance.mouseX;
			ZombieType zombieType = ZombieValues[Math.Clamp(ModState.SelectedZombieIndex, 0, ZombieValues.Length - 1)];
			SpawnZombie(row, mouseX, zombieType, ModState.SpawnMindControlledZombie, ModState.ZombieSpawnCount);
		}
	}

	public static void SpawnPlantType(PlantType plantType)
	{
		//IL_0062: Unknown result type (might be due to invalid IL or missing references)
		//IL_0064: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0092: Unknown result type (might be due to invalid IL or missing references)
		Board activeBoard = GetActiveBoard();
		if ((Object)(object)activeBoard == (Object)null || (Object)(object)CreatePlant.Instance == (Object)null)
		{
			ModState.StatusMessage = "Must be in a level (Board) to spawn plants!";
			return;
		}
		int num = Math.Clamp(ModState.SpawnCol, 0, Math.Max(0, activeBoard.columnNum - 1));
		int num2 = Math.Clamp(ModState.SpawnRow, 0, Math.Max(0, activeBoard.rowNum - 1));
		ModState.StatusMessage = (((Object)(object)CreatePlant.Instance.SetPlant(num, num2, plantType, (Plant)null, Vector2.zero, true, true, (Plant)null, (TravelRoguePlantData)null) != (Object)null) ? $"Spawned {plantType} at ({num}, {num2})." : $"Could not spawn {plantType}.");
	}

	public static void SpawnZombieType(ZombieType zombieType)
	{
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		SpawnZombie(Math.Clamp(ModState.ZombieSpawnRow, 0, Math.Max(0, ModState.BoardRows - 1)), ModState.ZombieSpawnX, zombieType, ModState.SpawnMindControlledZombie, Math.Max(1, ModState.ZombieSpawnCount));
	}

	public static void SpawnRandomPlant()
	{
		if (PlantValues.Length != 0)
		{
			SpawnPlantType(PlantValues[UnityEngine.Random.Range(0, PlantValues.Length)]);
		}
	}

	public static void SpawnRandomZombie()
	{
		if (ZombieValues.Length != 0)
		{
			SpawnZombieType(ZombieValues[UnityEngine.Random.Range(0, ZombieValues.Length)]);
		}
	}

	public static void SpawnAllPlantTypes()
	{
		//IL_0068: Unknown result type (might be due to invalid IL or missing references)
		Board activeBoard = GetActiveBoard();
		if ((Object)(object)activeBoard == (Object)null || (Object)(object)CreatePlant.Instance == (Object)null)
		{
			ModState.StatusMessage = "Must be in a level (Board) to spawn plants!";
			return;
		}
		int num = Math.Max(1, activeBoard.columnNum);
		int num2 = Math.Max(1, activeBoard.rowNum);
		int num3 = 0;
		for (int i = 0; i < PlantValues.Length; i++)
		{
			int num4 = i % num2;
			int num5 = i / num2 % num;
			try
			{
				if ((Object)(object)CreatePlant.Instance.SetPlant(num5, num4, PlantValues[i], (Plant)null, Vector2.zero, true, true, (Plant)null, (TravelRoguePlantData)null) != (Object)null)
				{
					num3++;
				}
			}
			catch
			{
			}
		}
		ModState.StatusMessage = $"Spawned {num3}/{PlantValues.Length} plant types across the lawn.";
	}

	public static void SpawnAllZombieTypes()
	{
		Board activeBoard = GetActiveBoard();
		if ((Object)(object)activeBoard == (Object)null || (Object)(object)CreateZombie.Instance == (Object)null)
		{
			ModState.StatusMessage = "Must be in a level (Board) to spawn zombies!";
			return;
		}
		int num = Math.Max(1, activeBoard.rowNum);
		int num2 = 0;
		for (int i = 0; i < ZombieValues.Length; i++)
		{
			int num3 = i % num;
			float num4 = 8.5f + (float)(i / num) * 0.55f;
			try
			{
				if ((Object)(object)CreateZombie.Instance.SetZombie(num3, ZombieValues[i], num4, ModState.SpawnMindControlledZombie, true) != (Object)null)
				{
					num2++;
				}
			}
			catch
			{
			}
		}
		ModState.StatusMessage = $"Spawned {num2}/{ZombieValues.Length} zombie types.";
	}

	public static void KillZombiesOfType(ZombieType zombieType)
	{
		//IL_0094: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		Board? activeBoard = GetActiveBoard();
		Il2CppSystem.Collections.Generic.List<Zombie> val = ((activeBoard != null) ? activeBoard.zombieArray : null);
		if (val == null)
		{
			ModState.StatusMessage = "Not in a level!";
			return;
		}
		int num = 0;
		for (int num2 = val.Count - 1; num2 >= 0; num2--)
		{
			Zombie val2 = val[num2];
			if (!((Object)(object)val2 == (Object)null) && !val2.beforeDying && val2.theZombieType == zombieType)
			{
				try
				{
					val2.Die(0);
					num++;
				}
				catch
				{
				}
			}
		}
		ModState.StatusMessage = $"Killed {num}x {zombieType}.";
	}

	public static void MindControlZombiesOfType(ZombieType zombieType)
	{
		//IL_009a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		Board? activeBoard = GetActiveBoard();
		Il2CppSystem.Collections.Generic.List<Zombie> val = ((activeBoard != null) ? activeBoard.zombieArray : null);
		if (val == null)
		{
			ModState.StatusMessage = "Not in a level!";
			return;
		}
		int num = 0;
		for (int i = 0; i < val.Count; i++)
		{
			Zombie val2 = val[i];
			if (!((Object)(object)val2 == (Object)null) && !val2.beforeDying && !val2.isMindControlled && val2.theZombieType == zombieType)
			{
				try
				{
					val2.SetMindControl(0);
					num++;
				}
				catch
				{
				}
			}
		}
		ModState.StatusMessage = $"Mind-controlled {num}x {zombieType}.";
	}

	public static void NukeAtMouse()
	{
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		Board activeBoard = GetActiveBoard();
		Mouse instance = Mouse.Instance;
		if (((activeBoard != null) ? activeBoard.boardAction : null) != null && !((Object)(object)instance == (Object)null))
		{
			int num = Math.Clamp(instance.theMouseRow, 0, Math.Max(0, activeBoard.rowNum - 1));
			Vector2 val = new Vector2(instance.mouseX, instance.mouseY);
			activeBoard.boardAction.CreateCherryExplode(val, num, (CherryBombType)0, 999999, (PlantType)2, (Action<Zombie>)null, true);
			ModState.StatusMessage = $"Cherry Nuke dropped at row {num}!";
		}
	}

	public static void FreezeBoardNow()
	{
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		Board activeBoard = GetActiveBoard();
		if (((activeBoard != null) ? activeBoard.boardAction : null) != null)
		{
			activeBoard.boardAction.CreateFreeze(Vector2.zero, 15f, true);
			ModState.StatusMessage = "Froze entire board for 15s!";
		}
	}

	public static void FireAllRows()
	{
		Board activeBoard = GetActiveBoard();
		if (((activeBoard != null) ? activeBoard.boardAction : null) != null)
		{
			for (int i = 0; i < activeBoard.rowNum; i++)
			{
				activeBoard.boardAction.CreateFireLine(i, 99999, false, false, true, (Action<Zombie>)null, (PlantType)16);
			}
			ModState.StatusMessage = $"Jalapeno Fire Line across all {activeBoard.rowNum} rows!";
		}
	}

	public static void FinishCurrentGame()
	{
		Npz.Board instance = Npz.Board.Instance;
		if ((Object)(object)instance != (Object)null)
		{
			instance.LeaveLevel(true);
			ModState.StatusMessage = "[Parallel Universe] Triggered Victory!";
			return;
		}
		Board activeBoard = GetActiveBoard();
		if ((Object)(object)activeBoard != (Object)null && activeBoard.boardVicotry != null)
		{
			activeBoard.boardVicotry.Win();
			ModState.StatusMessage = "Triggered Board Victory!";
		}
		else if ((Object)(object)HoverGardenManager.Instance != (Object)null)
		{
			HoverGardenManager.Instance.DropVictoryTrophy();
			ModState.StatusMessage = "Dropped Separate Universe Victory Trophy!";
		}
		else if ((Object)(object)TravelRogueManager.Instance != (Object)null)
		{
			TravelRogueManager.Instance.FinishRun();
			ModState.StatusMessage = "Finished Travel Rogue Run!";
		}
		else if ((Object)(object)activeBoard == (Object)null)
		{
			ModState.StatusMessage = "Not currently in a level!";
		}
		else
		{
			KillAllZombies();
			activeBoard.theWave = activeBoard.theMaxWave;
			ModState.StatusMessage = "Cleared zombies & jumped to final wave.";
		}
	}

	public static void GainSeparateUniverseResearch(int amount)
	{
		HoverGardenManager instance = HoverGardenManager.Instance;
		if (((instance != null) ? instance.Run : null) == null)
		{
			ModState.StatusMessage = "Not in Separate Universe!";
			return;
		}
		HoverGardenRunData run = instance.Run;
		run.researchPoints += amount;
		try
		{
			instance.UpdateHud();
		}
		catch
		{
		}
		ModState.StatusMessage = $"Added {amount} Research Points!";
	}

	public static void ClearCratersAndGraves()
	{
		Board activeBoard = GetActiveBoard();
		if ((Object)(object)activeBoard == (Object)null)
		{
			ModState.StatusMessage = "Not in a level!";
			return;
		}
		int num = 0;
		if (activeBoard.griditemArray != null)
		{
			for (int num2 = activeBoard.griditemArray.Count - 1; num2 >= 0; num2--)
			{
				GridItem val = activeBoard.griditemArray[num2];
				if (!((Object)(object)val == (Object)null))
				{
					try
					{
						Object.Destroy((Object)(object)((Component)val).gameObject);
						num++;
					}
					catch
					{
					}
				}
			}
			activeBoard.griditemArray.Clear();
		}
		if (activeBoard.iceRoads != null)
		{
			for (int num3 = activeBoard.iceRoads.Count - 1; num3 >= 0; num3--)
			{
				IceRoad val2 = activeBoard.iceRoads[num3];
				if (!((Object)(object)val2 == (Object)null))
				{
					try
					{
						Object.Destroy((Object)(object)((Component)val2).gameObject);
						num++;
					}
					catch
					{
					}
				}
			}
			activeBoard.iceRoads.Clear();
		}
		ModState.StatusMessage = $"Cleared {num} grid obstacles / ice roads.";
	}

	public static void UnlockAllInSave()
	{
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		PlantType[] plantValues = PlantValues;
		foreach (PlantType plantUnlock in plantValues)
		{
			try
			{
				PlantDataManager.SetPlantUnlock(plantUnlock);
			}
			catch
			{
			}
		}
		PlantDataManager.UpdateUnlockStatus();
		SaveInfo instance = SaveInfo.Instance;
		if ((Object)(object)instance != (Object)null)
		{
			try
			{
				PlayerSettings val = instance.CapturePlayerData();
				if (val != null)
				{
					if (((LevelCompletionSaveData)val).advLevelCompleted != null)
					{
						for (int j = 0; j < ((Il2CppArrayBase<bool>)(object)((LevelCompletionSaveData)val).advLevelCompleted).Length; j++)
						{
							((Il2CppArrayBase<bool>)(object)((LevelCompletionSaveData)val).advLevelCompleted)[j] = true;
						}
					}
					if (((LevelCompletionSaveData)val).clgLevelCompleted != null)
					{
						for (int k = 0; k < ((Il2CppArrayBase<bool>)(object)((LevelCompletionSaveData)val).clgLevelCompleted).Length; k++)
						{
							((Il2CppArrayBase<bool>)(object)((LevelCompletionSaveData)val).clgLevelCompleted)[k] = true;
						}
					}
					if (((LevelCompletionSaveData)val).IZLevelCompleted != null)
					{
						for (int l = 0; l < ((Il2CppArrayBase<bool>)(object)((LevelCompletionSaveData)val).IZLevelCompleted).Length; l++)
						{
							((Il2CppArrayBase<bool>)(object)((LevelCompletionSaveData)val).IZLevelCompleted)[l] = true;
						}
					}
					if (((LevelCompletionSaveData)val).survivalLevelCompleted != null)
					{
						for (int m = 0; m < ((Il2CppArrayBase<bool>)(object)((LevelCompletionSaveData)val).survivalLevelCompleted).Length; m++)
						{
							((Il2CppArrayBase<bool>)(object)((LevelCompletionSaveData)val).survivalLevelCompleted)[m] = true;
						}
					}
					val.advLevel = Math.Max(val.advLevel, 45);
					val.newAdvArrivedLevel = Math.Max(val.newAdvArrivedLevel, 45);
					instance.ApplyPlayerData(val, false);
					instance.SavePlayerData();
				}
			}
			catch (Exception ex)
			{
				MelonLogger.Warning("[GameCheats] Save unlock partial: " + ex.Message);
			}
		}
		ModState.StatusMessage = "Unlocked all plants & levels!";
	}

	public static void UnlockAllOdyssey()
	{
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		TravelMgr instance = TravelMgr.Instance;
		if ((Object)(object)instance != (Object)null)
		{
			TravelUnlocks[] values = Enum.GetValues<TravelUnlocks>();
			foreach (TravelUnlocks val in values)
			{
				try
				{
					instance.UnlockPlant(val);
				}
				catch
				{
				}
			}
		}
		ModState.StatusMessage = "Unlocked all Odyssey plants in TravelMgr!";
	}

	public static void GrantAllOdysseyBuffs()
	{
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		TravelMgr instance = TravelMgr.Instance;
		if ((Object)(object)instance == (Object)null)
		{
			ModState.StatusMessage = "TravelMgr not active (enter Odyssey/Travel mode first).";
			return;
		}
		int num = 0;
		AdvBuff[] values = Enum.GetValues<AdvBuff>();
		foreach (AdvBuff val in values)
		{
			try
			{
				instance.GetNormalBuff(val);
				num++;
			}
			catch
			{
			}
		}
		UltiBuff[] values2 = Enum.GetValues<UltiBuff>();
		foreach (UltiBuff val2 in values2)
		{
			try
			{
				instance.GetUltiBuff(val2, true);
				num++;
			}
			catch
			{
			}
		}
		ModState.StatusMessage = $"Granted {num} Odyssey buffs!";
	}

	public static void KillAllZombies()
	{
		Npz.Board instance = Npz.Board.Instance;
		if (((instance != null) ? instance.zombies : null) != null)
		{
			int num = 0;
			for (int num2 = instance.zombies.Count - 1; num2 >= 0; num2--)
			{
				Npz.GameEntity val = instance.zombies[num2];
				Npz.ZombieEntity val2 = ((val != null) ? ((Il2CppObjectBase)val).TryCast<Npz.ZombieEntity>() : null);
				if ((Object)(object)val2 != (Object)null && !((Npz.GameEntity)val2).dying)
				{
					try
					{
						val2.Die((Npz.ZombieDeathReason)0);
						num++;
					}
					catch
					{
					}
				}
			}
			ModState.StatusMessage = $"[Parallel Universe] Killed {num} zombies.";
			return;
		}
		Board activeBoard = GetActiveBoard();
		if (((activeBoard != null) ? activeBoard.zombieArray : null) == null)
		{
			return;
		}
		int num3 = 0;
		for (int num4 = activeBoard.zombieArray.Count - 1; num4 >= 0; num4--)
		{
			Zombie val3 = activeBoard.zombieArray[num4];
			if ((Object)(object)val3 != (Object)null && !val3.isMindControlled)
			{
				val3.Die(0);
				num3++;
			}
		}
		ModState.StatusMessage = $"Killed {num3} zombies.";
	}

	public static void MindControlAllZombies()
	{
		Board activeBoard = GetActiveBoard();
		if (((activeBoard != null) ? activeBoard.zombieArray : null) == null)
		{
			return;
		}
		int num = 0;
		for (int i = 0; i < activeBoard.zombieArray.Count; i++)
		{
			Zombie val = activeBoard.zombieArray[i];
			if ((Object)(object)val != (Object)null && !val.isMindControlled)
			{
				val.SetMindControl(0);
				num++;
			}
		}
		ModState.StatusMessage = $"Mind-controlled {num} zombies!";
	}

	public static void ClearAllPlants()
	{
		Npz.Board instance = Npz.Board.Instance;
		if (((instance != null) ? instance.plants : null) != null)
		{
			int num = 0;
			for (int num2 = instance.plants.Count - 1; num2 >= 0; num2--)
			{
				Npz.GameEntity val = instance.plants[num2];
				if ((Object)(object)val != (Object)null && !val.dying)
				{
					try
					{
						val.Die();
						num++;
					}
					catch
					{
					}
				}
			}
			ModState.StatusMessage = $"[Parallel Universe] Cleared {num} plants.";
			return;
		}
		Board? activeBoard = GetActiveBoard();
		object obj2;
		if (activeBoard == null)
		{
			obj2 = null;
		}
		else
		{
			BoardEntity boardEntity = activeBoard.boardEntity;
			obj2 = ((boardEntity != null) ? boardEntity.plants : null);
		}
		Il2CppSystem.Collections.Generic.List<Plant> val2 = (Il2CppSystem.Collections.Generic.List<Plant>)obj2;
		if (val2 == null)
		{
			return;
		}
		int num3 = 0;
		for (int num4 = val2.Count - 1; num4 >= 0; num4--)
		{
			Plant val3 = val2[num4];
			if ((Object)(object)val3 != (Object)null)
			{
				val3.Die((Plant.DieReason)8);
				num3++;
			}
		}
		ModState.StatusMessage = $"Cleared {num3} plants from the board.";
	}

	public static void HealAllPlants()
	{
		Npz.Board parallelBoard = Npz.Board.Instance;
		if ((Object)(object)parallelBoard != (Object)null && parallelBoard.plants != null)
		{
			int healed = 0;
			for (int i = 0; i < parallelBoard.plants.Count; i++)
			{
				Npz.GameEntity entity = parallelBoard.plants[i];
				Npz.PlantEntity plant = ((entity != null) ? ((Il2CppObjectBase)entity).TryCast<Npz.PlantEntity>() : null);
				if ((Object)(object)plant == (Object)null)
				{
					continue;
				}
				try
				{
					Npz.HealthComponent health = default;
					if (plant.TryGetEntityComponent<Npz.HealthComponent>(out health) && health != null)
					{
						health.currentHealth = health.MaxHealth;
						healed++;
					}
				}
				catch
				{
				}
			}
			ModState.StatusMessage = $"[Parallel Universe] Healed {healed} plants.";
			return;
		}
		Board? activeBoard = GetActiveBoard();
		object obj;
		if (activeBoard == null)
		{
			obj = null;
		}
		else
		{
			BoardEntity boardEntity = activeBoard.boardEntity;
			obj = ((boardEntity != null) ? boardEntity.plants : null);
		}
		Il2CppSystem.Collections.Generic.List<Plant> val = (Il2CppSystem.Collections.Generic.List<Plant>)obj;
		if (val == null)
		{
			return;
		}
		for (int i = 0; i < val.Count; i++)
		{
			Plant val2 = val[i];
			if ((Object)(object)val2 != (Object)null)
			{
				val2.thePlantHealth = val2.thePlantMaxHealth;
				val2.UpdateText();
			}
		}
		ModState.StatusMessage = $"Healed {val.Count} plants to full HP!";
	}

	public static void SetHugeHealthAllPlants()
	{
		Npz.Board parallelBoard = Npz.Board.Instance;
		if ((Object)(object)parallelBoard != (Object)null && parallelBoard.plants != null)
		{
			int changed = 0;
			for (int i = 0; i < parallelBoard.plants.Count; i++)
			{
				Npz.GameEntity entity = parallelBoard.plants[i];
				Npz.PlantEntity plant = ((entity != null) ? ((Il2CppObjectBase)entity).TryCast<Npz.PlantEntity>() : null);
				if ((Object)(object)plant == (Object)null)
				{
					continue;
				}
				try
				{
					Npz.HealthComponent health = default;
					if (plant.TryGetEntityComponent<Npz.HealthComponent>(out health) && health != null)
					{
						health.MaxHealth = ModState.HugePlantHealthValue;
						health.currentHealth = ModState.HugePlantHealthValue;
						changed++;
					}
				}
				catch
				{
				}
			}
			ModState.StatusMessage = $"[Parallel Universe] Set {changed} plants to {ModState.HugePlantHealthValue:N0} HP.";
			return;
		}
		Board? activeBoard = GetActiveBoard();
		object obj;
		if (activeBoard == null)
		{
			obj = null;
		}
		else
		{
			BoardEntity boardEntity = activeBoard.boardEntity;
			obj = ((boardEntity != null) ? boardEntity.plants : null);
		}
		Il2CppSystem.Collections.Generic.List<Plant> val = (Il2CppSystem.Collections.Generic.List<Plant>)obj;
		if (val == null)
		{
			return;
		}
		for (int i = 0; i < val.Count; i++)
		{
			Plant val2 = val[i];
			if ((Object)(object)val2 != (Object)null)
			{
				val2.thePlantMaxHealth = ModState.HugePlantHealthValue;
				val2.thePlantHealth = ModState.HugePlantHealthValue;
				val2.UpdateText();
			}
		}
		ModState.StatusMessage = $"Set {val.Count} plants to {ModState.HugePlantHealthValue:N0} HP!";
	}

	public static void TriggerNextWave()
	{
		Npz.Board instance = Npz.Board.Instance;
		if (((instance != null) ? instance.boardSpawner : null) != null)
		{
			Npz.BoardSpawner boardSpawner = instance.boardSpawner;
			int currentWave = boardSpawner.currentWave;
			boardSpawner.currentWave = currentWave + 1;
			instance.boardSpawner.SpawnWaveZombies(instance.boardSpawner.currentWave);
			ModState.StatusMessage = $"[Parallel Universe] Triggered wave {instance.boardSpawner.currentWave}/{instance.boardSpawner.maxWave}.";
		}
		else
		{
			Board activeBoard = GetActiveBoard();
			if (!((Object)(object)activeBoard == (Object)null))
			{
				activeBoard.StartNextWave();
				ModState.StatusMessage = $"Triggered wave {activeBoard.theWave}/{activeBoard.theMaxWave}.";
			}
		}
	}

	public static void JumpToFinalWave()
	{
		Board activeBoard = GetActiveBoard();
		if (!((Object)(object)activeBoard == (Object)null))
		{
			activeBoard.theWave = Math.Max(0, activeBoard.theMaxWave - 1);
			activeBoard.StartNextWave();
			ModState.StatusMessage = $"Jumped to final wave ({activeBoard.theWave}/{activeBoard.theMaxWave})!";
		}
	}

	public static void AddMoney(long amount)
	{
		GameAPP.theMoneyCount += amount;
		if ((Object)(object)GardenUI.Instance != (Object)null)
		{
			GardenUI instance = GardenUI.Instance;
			instance.coinCount += (int)amount;
		}
		ModState.StatusMessage = $"Added {amount:N0} coins!";
	}
}
