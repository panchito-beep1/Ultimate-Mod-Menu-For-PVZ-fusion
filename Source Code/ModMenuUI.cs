using System;
using Object = UnityEngine.Object;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Vector2 = System.Numerics.Vector2;
using Vector4 = System.Numerics.Vector4;
using Il2Cpp;
using ImGuiNET;
using UnityEngine;

namespace PVZFusionModMenu;

public static class ModMenuUI
{
	private static readonly string[] PatternNames = Enum.GetNames<MultiPlacePattern>();

	private static readonly string[] ThemeNames = new string[4] { "Fusion Green", "Crimson Red", "Cyber Blue", "Royal Gold" };

	private static readonly Vector4 AccentText = new Vector4(0.5f, 0.9f, 1f, 1f);

	private static readonly Vector4 GreenText = new Vector4(0.45f, 0.95f, 0.55f, 1f);

	private static readonly Vector4 RedText = new Vector4(0.95f, 0.5f, 0.5f, 1f);

	private static readonly Vector4 OrangeText = new Vector4(1f, 0.55f, 0.22f, 1f);

	private static readonly Vector4 GoldText = new Vector4(0.95f, 0.8f, 0.4f, 1f);

	public static void ApplyStyle()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_029e: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a3: Unknown result type (might be due to invalid IL or missing references)
		ImGuiStylePtr style = ImGui.GetStyle();
		style.WindowRounding = 8f;
		style.ChildRounding = 6f;
		style.FrameRounding = 5f;
		style.GrabRounding = 4f;
		style.TabRounding = 5f;
		style.ScrollbarRounding = 6f;
		style.WindowPadding = new Vector2(12f, 12f);
		style.FramePadding = new Vector2(8f, 4f);
		style.ItemSpacing = new Vector2(8f, 6f);
		(Vector4, Vector4, Vector4, Vector4) tuple = ModState.ThemeIndex switch
		{
			1 => (new Vector4(0.55f, 0.16f, 0.18f, 1f), new Vector4(0.72f, 0.22f, 0.25f, 1f), new Vector4(0.85f, 0.28f, 0.3f, 1f), new Vector4(0.28f, 0.09f, 0.1f, 1f)), 
			2 => (new Vector4(0.14f, 0.38f, 0.62f, 1f), new Vector4(0.2f, 0.52f, 0.8f, 1f), new Vector4(0.26f, 0.62f, 0.92f, 1f), new Vector4(0.08f, 0.2f, 0.34f, 1f)), 
			3 => (new Vector4(0.58f, 0.44f, 0.12f, 1f), new Vector4(0.74f, 0.56f, 0.16f, 1f), new Vector4(0.88f, 0.68f, 0.22f, 1f), new Vector4(0.28f, 0.22f, 0.06f, 1f)), 
			_ => (new Vector4(0.18f, 0.44f, 0.26f, 1f), new Vector4(0.25f, 0.58f, 0.35f, 1f), new Vector4(0.32f, 0.68f, 0.42f, 1f), new Vector4(0.11f, 0.24f, 0.15f, 1f)), 
		};
		Vector4 item = tuple.Item1;
		Vector4 item2 = tuple.Item2;
		Vector4 item3 = tuple.Item3;
		Vector4 item4 = tuple.Item4;
		RangeAccessor<Vector4> colors = style.Colors;
		colors[2] = new Vector4(0.08f, 0.09f, 0.1f, ModState.MenuAlpha);
		colors[3] = new Vector4(0.11f, 0.12f, 0.13f, 0.7f);
		colors[10] = item4;
		colors[11] = item;
		colors[24] = item;
		colors[25] = item2;
		colors[26] = item3;
		colors[21] = item;
		colors[22] = item2;
		colors[23] = item3;
		colors[7] = new Vector4(0.15f, 0.17f, 0.18f, 1f);
		colors[8] = new Vector4(0.21f, 0.24f, 0.25f, 1f);
		colors[9] = new Vector4(0.26f, 0.3f, 0.31f, 1f);
		colors[18] = item3;
		colors[19] = item2;
		colors[20] = item3;
		colors[34] = item4;
		colors[33] = item2;
		colors[35] = item;
	}

	public static void Draw()
	{
		ImGui.SetNextWindowSize(new Vector2(720f, 760f), (ImGuiCond)4);
		string text = ModState.GetKeyName(ModState.KeyToggleMenu) + " / " + ModState.GetKeyName(ModState.KeyToggleMenuAlt);
		if (!ImGui.Begin("PVZ Fusion Ultimate Mod Menu  [" + text + " to Toggle]", ref ModState.MenuOpen))
		{
			ImGui.End();
			return;
		}
		if (ModState.InParallelUniverse)
		{
			ImGui.TextColored(new Vector4(0.55f, 0.85f, 1f, 1f), $"IN PARALLEL UNIVERSE | Sun: {ModState.CurrentSun} | Wave: {ModState.CurrentWave}/{ModState.MaxWave} | Plants: {ModState.ActivePlantsCount} | Zombies: {ModState.ActiveZombiesCount}");
			ImGui.TextDisabled($"Grid: {ModState.BoardCols}x{ModState.BoardRows}  |  Speed: {ModState.GameSpeed:F1}x  |  All core cheats & spawners active!");
		}
		else if (ModState.InSeparateUniverse)
		{
			ImGui.TextColored(new Vector4(0.45f, 0.9f, 1f, 1f), $"IN SEPARATE UNIVERSE | Sun: {ModState.SeparateUniverseSun} | Base HP: {ModState.SeparateUniverseHP} | Research: {ModState.SeparateUniverseResearch}");
			if (ModState.InBoard)
			{
				ImGui.TextDisabled($"Board: Plants {ModState.ActivePlantsCount} | Zombies {ModState.ActiveZombiesCount} | Grid ({ModState.MouseCol}, {ModState.MouseRow})");
			}
		}
		else if (ModState.InTravelRogue)
		{
			ImGui.TextColored(new Vector4(0.9f, 0.55f, 1f, 1f), $"IN TRAVEL ROGUE | Plants: {ModState.ActivePlantsCount} | Zombies: {ModState.ActiveZombiesCount} | Wave: {ModState.CurrentWave}/{ModState.MaxWave}");
		}
		else if (ModState.InBoard)
		{
			ImGui.TextColored(GreenText, $"IN LEVEL | Sun: {ModState.CurrentSun} | Wave: {ModState.CurrentWave}/{ModState.MaxWave} | Plants: {ModState.ActivePlantsCount} | Zombies: {ModState.ActiveZombiesCount}");
			ImGui.TextDisabled($"Mouse Grid: Col {ModState.MouseCol}, Row {ModState.MouseRow}  |  Speed: {ModState.GameSpeed:F1}x  |  Sprites: {SpriteCache.PlantSpriteCount}p/{SpriteCache.ZombieSpriteCount}z");
		}
		else if (ModState.InZenGarden)
		{
			ImGui.TextColored(new Vector4(0.45f, 0.95f, 0.85f, 1f), "IN ZEN GARDEN");
		}
		else
		{
			ImGui.TextColored(GoldText, "IN MENU (Enter a level, Separate Universe, or Zen Garden)");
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
			if (ImGui.BeginTabItem("Parallel Universe"))
			{
				DrawParallelUniverseTab();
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
		ImGui.TextWrapped("Status: " + ModState.StatusMessage);
		ImGui.End();
	}

	private static void DrawSpriteImage(SpriteCache.SpriteInfo info, float maxHeight, float maxWidth = 240f)
	{
		IntPtr orCreateTexture = D3D11ImGuiOverlay.GetOrCreateTexture(info.Texture);
		if (orCreateTexture == IntPtr.Zero)
		{
			ImGui.TextDisabled("[texture unavailable]");
			return;
		}
		float num = ((info.Aspect > 0f) ? info.Aspect : 1f);
		float num2 = maxHeight;
		float num3 = num2 * num;
		if (num3 > maxWidth)
		{
			num3 = maxWidth;
			num2 = num3 / num;
		}
		Vector2 vector = new Vector2(info.U0, info.V0);
		Vector2 vector2 = new Vector2(info.U1, info.V1);
		if (ModState.FlipSpriteY)
		{
			ref float y = ref vector.Y;
			ref float y2 = ref vector2.Y;
			float y3 = vector2.Y;
			float y4 = vector.Y;
			y = y3;
			y2 = y4;
		}
		ImGui.Image(orCreateTexture, new Vector2(Math.Max(1f, num3), Math.Max(1f, num2)), vector, vector2);
	}

	private static void DrawPlantRowIcon(PlantType type)
	{
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		if (!ModState.ShowSprites)
		{
			return;
		}
		float num = Math.Clamp(ModState.SpriteIconSize, 12f, 64f);
		if (SpriteCache.TryGetPlant(type, out var info))
		{
			IntPtr orCreateTexture = D3D11ImGuiOverlay.GetOrCreateTexture(info.Texture);
			if (orCreateTexture != IntPtr.Zero)
			{
				float num2 = ((info.Aspect > 0f) ? info.Aspect : 1f);
				float x = Math.Clamp(num * num2, num * 0.35f, num * 2.5f);
				Vector2 vector = new Vector2(info.U0, info.V0);
				Vector2 vector2 = new Vector2(info.U1, info.V1);
				if (ModState.FlipSpriteY)
				{
					ref float y = ref vector.Y;
					ref float y2 = ref vector2.Y;
					float y3 = vector2.Y;
					float y4 = vector.Y;
					y = y3;
					y2 = y4;
				}
				ImGui.Image(orCreateTexture, new Vector2(x, num), vector, vector2);
				ImGui.SameLine();
				return;
			}
		}
		ImGui.Dummy(new Vector2(num, num));
		ImGui.SameLine();
	}

	private static void DrawZombieRowIcon(ZombieType type)
	{
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		if (!ModState.ShowSprites)
		{
			return;
		}
		float num = Math.Clamp(ModState.SpriteIconSize, 12f, 64f);
		if (SpriteCache.TryGetZombie(type, out var info))
		{
			IntPtr orCreateTexture = D3D11ImGuiOverlay.GetOrCreateTexture(info.Texture);
			if (orCreateTexture != IntPtr.Zero)
			{
				float num2 = ((info.Aspect > 0f) ? info.Aspect : 1f);
				float x = Math.Clamp(num * num2, num * 0.35f, num * 2.5f);
				Vector2 vector = new Vector2(info.U0, info.V0);
				Vector2 vector2 = new Vector2(info.U1, info.V1);
				if (ModState.FlipSpriteY)
				{
					ref float y = ref vector.Y;
					ref float y2 = ref vector2.Y;
					float y3 = vector2.Y;
					float y4 = vector.Y;
					y = y3;
					y2 = y4;
				}
				ImGui.Image(orCreateTexture, new Vector2(x, num), vector, vector2);
				ImGui.SameLine();
				return;
			}
		}
		ImGui.Dummy(new Vector2(num, num));
		ImGui.SameLine();
	}

	private static void DrawPlantPreviewPanel()
	{
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		if (!ModState.ShowSprites || GameCheats.PlantValues.Length == 0)
		{
			return;
		}
		int num = Math.Clamp(ModState.SelectedPlantIndex, 0, GameCheats.PlantValues.Length - 1);
		PlantType type = GameCheats.PlantValues[num];
		if (ImGui.BeginChild("PlantPreviewPanel", new Vector2(-1f, 118f), (ImGuiChildFlags)1))
		{
			if (SpriteCache.TryGetPlant(type, out var info))
			{
				DrawSpriteImage(info, 92f, 180f);
				ImGui.SameLine();
				ImGui.BeginGroup();
				ImGui.TextColored(AccentText, ((object)type/*cast due to constrained. prefix*/).ToString());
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
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		if (!ModState.ShowSprites || GameCheats.ZombieValues.Length == 0)
		{
			return;
		}
		int num = Math.Clamp(ModState.SelectedZombieIndex, 0, GameCheats.ZombieValues.Length - 1);
		ZombieType type = GameCheats.ZombieValues[num];
		if (ImGui.BeginChild("ZombiePreviewPanel", new Vector2(-1f, 118f), (ImGuiChildFlags)1))
		{
			if (SpriteCache.TryGetZombie(type, out var info))
			{
				DrawSpriteImage(info, 92f, 180f);
				ImGui.SameLine();
				ImGui.BeginGroup();
				ImGui.TextColored(OrangeText, ((object)type/*cast due to constrained. prefix*/).ToString());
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

	private static void DrawCheatsTab()
	{
		ImGui.Spacing();
		ImGui.TextColored(AccentText, "Economy & Cooldowns");
		ImGui.Checkbox("Infinite Sun", ref ModState.InfiniteSun);
		ImGui.SameLine();
		ImGui.SetNextItemWidth(140f);
		ImGui.InputInt("Target Sun", ref ModState.TargetSun, 1000, 10000);
		if (ModState.TargetSun < 0)
		{
			ModState.TargetSun = 0;
		}
		ImGui.Checkbox("No Sun Cost (0 Sun Cards)", ref ModState.NoSunCost);
		ImGui.Checkbox("No Plant Cooldown", ref ModState.NoPlantCooldown);
		ImGui.Checkbox("No Tool Cooldown (Shovel / Glove / Hammer)", ref ModState.NoToolCooldown);
		ImGui.Checkbox("Auto-Collect Sun & Coins", ref ModState.AutoCollectSunAndCoins);
		ImGui.Checkbox("Auto-Collect Dropped Cards", ref ModState.AutoCollectCards);
		ImGui.Checkbox("Money Rain (automatic coins)", ref ModState.MoneyRain);
		ImGui.SameLine();
		ImGui.SetNextItemWidth(160f);
		ImGui.SliderInt("Coins / Second", ref ModState.MoneyRainPerSecond, 0, 100000);
		if (ImGui.Button("+5,000 Sun"))
		{
			ModState.MainThreadActions.Enqueue(() =>
			{
				if ((Object)(object)Board.Instance != (Object)null)
				{
					Board.Instance.GetSun(5000f, false);
					ModState.StatusMessage = "Added 5,000 Sun!";
				}
			});
		}
		ImGui.SameLine();
		if (ImGui.Button("+99,999 Sun"))
		{
			ModState.MainThreadActions.Enqueue(() =>
			{
				if ((Object)(object)Board.Instance != (Object)null)
				{
					Board.Instance.GetSun(99999f, false);
					ModState.StatusMessage = "Added 99,999 Sun!";
				}
			});
		}
		ImGui.SameLine();
		if (ImGui.Button("+50,000 Coins"))
		{
			ModState.MainThreadActions.Enqueue(() =>
			{
				GameCheats.AddMoney(50000L);
			});
		}
		ImGui.SetNextItemWidth(140f);
		ImGui.InputInt("Set Sun To", ref ModState.CustomSun, 1000, 10000);
		ImGui.SameLine();
		if (ImGui.Button("Apply Sun"))
		{
			ModState.MainThreadActions.Enqueue(() =>
			{
				GameCheats.SetSunExact(ModState.CustomSun);
			});
		}
		ImGui.SetNextItemWidth(140f);
		ImGui.InputInt("Set Money To", ref ModState.CustomMoney, 1000, 10000);
		ImGui.SameLine();
		if (ImGui.Button("Apply Money"))
		{
			ModState.MainThreadActions.Enqueue(() =>
			{
				GameCheats.SetMoneyExact(ModState.CustomMoney);
			});
		}
		ImGui.Spacing();
		ImGui.Separator();
		ImGui.Spacing();
		ImGui.TextColored(AccentText, "Unlocks, Odyssey & Progression");
		ImGui.Checkbox("Unlock All Plants (Live Bypass)", ref ModState.UnlockAllPlants);
		ImGui.Checkbox("Odyssey Plants Everywhere (Use & Fuse Anywhere)", ref ModState.OdysseyEverywhere);
		if (ImGui.Button("Unlock All Plants & Levels in Save"))
		{
			ModState.MainThreadActions.Enqueue(GameCheats.UnlockAllInSave);
		}
		ImGui.SameLine();
		if (ImGui.Button("Unlock All Odyssey Plants"))
		{
			ModState.MainThreadActions.Enqueue(GameCheats.UnlockAllOdyssey);
		}
		ImGui.Spacing();
		ImGui.PushStyleColor((ImGuiCol)21, new Vector4(0.55f, 0.35f, 0.12f, 1f));
		if (ImGui.Button("Finish Current Game (Instant Victory) [" + ModState.GetKeyName(ModState.KeyInstantWin) + "]", new Vector2(-1f, 32f)))
		{
			ModState.MainThreadActions.Enqueue(GameCheats.FinishCurrentGame);
		}
		ImGui.PopStyleColor();
	}

	private static void DrawSearchSpawnTab()
	{
		//IL_01ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_031b: Unknown result type (might be due to invalid IL or missing references)
		ImGui.Spacing();
		ImGui.TextColored(AccentText, "Search the Game");
		ImGui.TextWrapped("Search every plant and zombie by name, preview its real sprite, and spawn it instantly. Spawn points are controlled here and on the Plant Spawner / Zombies tabs.");
		ImGui.SetNextItemWidth(-1f);
		ImGui.InputTextWithHint("##GameSearch", "Type to search plants and zombies...", ref ModState.GameSearchFilter, 96u);
		ImGui.Checkbox("Plants", ref ModState.SearchPlants);
		ImGui.SameLine();
		ImGui.Checkbox("Zombies", ref ModState.SearchZombies);
		ImGui.SameLine();
		if (ImGui.Button("Clear Search"))
		{
			ModState.GameSearchFilter = "";
		}
		ImGui.TextDisabled($"Plant spawn: ({ModState.SpawnCol}, {ModState.SpawnRow})   |   Zombie spawn: row {ModState.ZombieSpawnRow}, x {ModState.ZombieSpawnX:F1}");
		if (ImGui.BeginChild("##SearchResults", new Vector2(-1f, 320f), (ImGuiChildFlags)1))
		{
			string text = ModState.GameSearchFilter.Trim();
			int num = 0;
			if (ModState.SearchPlants)
			{
				string[] plantNames = GameCheats.PlantNames;
				PlantType[] plantValues = GameCheats.PlantValues;
				for (int i = 0; i < plantNames.Length; i++)
				{
					if (text.Length > 0 && !plantNames[i].Contains(text, StringComparison.OrdinalIgnoreCase))
					{
						continue;
					}
					num++;
					DrawPlantRowIcon(plantValues[i]);
					ImGui.AlignTextToFramePadding();
					ImGui.TextUnformatted(plantNames[i]);
					ImGui.SameLine(440f);
					if (ImGui.Button($"Spawn##spawn_p_{i}", new Vector2(70f, 0f)))
					{
						PlantType type = plantValues[i];
						ModState.MainThreadActions.Enqueue(() =>
						{
							//IL_0001: Unknown result type (might be due to invalid IL or missing references)
							GameCheats.SpawnPlantType(type);
						});
					}
					ImGui.SameLine();
					if (ImGui.Button($"Preview##prev_p_{i}", new Vector2(80f, 0f)))
					{
						ModState.SelectedPlantIndex = i;
						ModState.StatusMessage = $"Selected plant: {plantValues[i]}";
					}
				}
			}
			if (ModState.SearchZombies)
			{
				string[] zombieNames = GameCheats.ZombieNames;
				ZombieType[] zombieValues = GameCheats.ZombieValues;
				for (int num2 = 0; num2 < zombieNames.Length; num2++)
				{
					if (text.Length > 0 && !zombieNames[num2].Contains(text, StringComparison.OrdinalIgnoreCase))
					{
						continue;
					}
					num++;
					DrawZombieRowIcon(zombieValues[num2]);
					ImGui.AlignTextToFramePadding();
					ImGui.TextUnformatted(zombieNames[num2]);
					ImGui.SameLine(440f);
					if (ImGui.Button($"Spawn##spawn_z_{num2}", new Vector2(70f, 0f)))
					{
						ZombieType type2 = zombieValues[num2];
						ModState.MainThreadActions.Enqueue(() =>
						{
							//IL_0001: Unknown result type (might be due to invalid IL or missing references)
							GameCheats.SpawnZombieType(type2);
						});
					}
					ImGui.SameLine();
					if (ImGui.Button($"Preview##prev_z_{num2}", new Vector2(80f, 0f)))
					{
						ModState.SelectedZombieIndex = num2;
						ModState.StatusMessage = $"Selected zombie: {zombieValues[num2]}";
					}
				}
			}
			if (num == 0)
			{
				ImGui.TextDisabled("No matching plants or zombies.");
			}
		}
		ImGui.EndChild();
		ImGui.Spacing();
		ImGui.Separator();
		ImGui.Spacing();
		ImGui.TextColored(OrangeText, "Quick Actions");
		if (ImGui.Button("Spawn All Plant Types", new Vector2(180f, 28f)))
		{
			ModState.MainThreadActions.Enqueue(GameCheats.SpawnAllPlantTypes);
		}
		ImGui.SameLine();
		if (ImGui.Button("Spawn All Zombie Types", new Vector2(190f, 28f)))
		{
			ModState.MainThreadActions.Enqueue(GameCheats.SpawnAllZombieTypes);
		}
		ImGui.SameLine();
		if (ImGui.Button("Random Plant", new Vector2(120f, 28f)))
		{
			ModState.MainThreadActions.Enqueue(GameCheats.SpawnRandomPlant);
		}
		ImGui.SameLine();
		if (ImGui.Button("Random Zombie", new Vector2(-1f, 28f)))
		{
			ModState.MainThreadActions.Enqueue(GameCheats.SpawnRandomZombie);
		}
		if (ImGui.Button("Kill All Zombies", new Vector2(150f, 28f)))
		{
			ModState.MainThreadActions.Enqueue(GameCheats.KillAllZombies);
		}
		ImGui.SameLine();
		if (ImGui.Button("Mind-Control All", new Vector2(150f, 28f)))
		{
			ModState.MainThreadActions.Enqueue(GameCheats.MindControlAllZombies);
		}
		ImGui.SameLine();
		if (ImGui.Button("Freeze Board 15s", new Vector2(140f, 28f)))
		{
			ModState.MainThreadActions.Enqueue(GameCheats.FreezeBoardNow);
		}
		ImGui.SameLine();
		if (ImGui.Button("Doom All Rows", new Vector2(-1f, 28f)))
		{
			ModState.MainThreadActions.Enqueue(GameCheats.DoomAllRows);
		}
		if (ImGui.Button("Heal All Plants", new Vector2(150f, 28f)))
		{
			ModState.MainThreadActions.Enqueue(GameCheats.HealAllPlants);
		}
		ImGui.SameLine();
		if (ImGui.Button("Max Upgrade All", new Vector2(150f, 28f)))
		{
			ModState.MainThreadActions.Enqueue(GameCheats.MaxUpgradeAllPlants);
		}
		ImGui.SameLine();
		if (ImGui.Button("Trigger Super Skills", new Vector2(160f, 28f)))
		{
			ModState.MainThreadActions.Enqueue(GameCheats.TriggerSuperSkills);
		}
		ImGui.SameLine();
		if (ImGui.Button("Instant Victory", new Vector2(-1f, 28f)))
		{
			ModState.MainThreadActions.Enqueue(GameCheats.FinishCurrentGame);
		}
	}

	private static void DrawFireRateTab()
	{
		ImGui.Spacing();
		ImGui.TextColored(OrangeText, "INSANE FIRE RATE BYPASS");
		ImGui.TextWrapped("Directly invokes Shooter.Shoot1() on every shooter plant each tick. This bypasses the game's animation-event burst limiter entirely, so it can exceed any normal fire-rate cap. Higher values spawn more bullets per second.");
		ImGui.Checkbox("Enable Insane Fire Rate [" + ModState.GetKeyName(ModState.KeyInsaneFireRate) + "]", ref ModState.InsaneFireRate);
		ImGui.SliderFloat("Volleys / Second (per plant)", ref ModState.FireRateShotsPerSecond, 1f, 1000f, "%.0f");
		ImGui.SliderInt("Max Volleys / Frame (safety cap)", ref ModState.FireRateMaxVolleysPerFrame, 1, 100);
		ImGui.TextDisabled($"Approx. bullets/sec per shooter at 60 FPS: {ModState.FireRateShotsPerSecond:F0} (capped at {ModState.FireRateMaxVolleysPerFrame * 60}/s)");
		if (ImGui.Button("Preset: 60/s"))
		{
			ModState.FireRateShotsPerSecond = 60f;
		}
		ImGui.SameLine();
		if (ImGui.Button("Preset: 300/s"))
		{
			ModState.FireRateShotsPerSecond = 300f;
		}
		ImGui.SameLine();
		if (ImGui.Button("Preset: 1000/s (INSANE)"))
		{
			ModState.FireRateShotsPerSecond = 1000f;
		}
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
		if (ImGui.Button("Toggle Auto-Kill [" + ModState.GetKeyName(ModState.KeyAutoKill) + "]", new Vector2(220f, 28f)))
		{
			ModState.AutoKillZombies = !ModState.AutoKillZombies;
		}
		ImGui.SameLine();
		if (ImGui.Button("Doom Shroom All Rows", new Vector2(-1f, 28f)))
		{
			ModState.MainThreadActions.Enqueue(GameCheats.DoomAllRows);
		}
	}

	private static void DrawPlantSpawnerTab()
	{
		ImGui.Spacing();
		ImGui.Checkbox("Spawn Anywhere (Ignore Terrain / Occupied / Limits)", ref ModState.SpawnAnywhere);
		ImGui.Checkbox("Hotkey [" + ModState.GetKeyName(ModState.KeySpawnPlant) + "]: Multi-Place Pattern at Mouse Cursor", ref ModState.SpawnAtMouseHotkey);
		ImGui.Separator();
		ImGui.TextColored(AccentText, "Multi-Place Pattern & Size");
		int pattern = (int)ModState.Pattern;
		if (ImGui.Combo("Pattern", ref pattern, PatternNames, PatternNames.Length))
		{
			ModState.Pattern = (MultiPlacePattern)pattern;
		}
		ImGui.SliderInt("Pattern Size (Width/Radius)", ref ModState.PatternSize, 1, 9);
		ImGui.SliderInt("Pattern Spacing (Gap)", ref ModState.PatternSpacing, 1, 3);
		HashSet<(int, int)> hashSet = GameCheats.GetPatternCoords(ModState.SpawnCol, ModState.SpawnRow, ModState.Pattern, ModState.PatternSize, ModState.PatternSpacing, Math.Max(1, ModState.BoardCols), Math.Max(1, ModState.BoardRows)).ToHashSet();
		if (ImGui.BeginChild("PatternPreview", new Vector2(-1f, 86f), (ImGuiChildFlags)1))
		{
			ImGui.TextDisabled($"Pattern Preview ({hashSet.Count} tiles on {ModState.BoardCols}x{ModState.BoardRows} grid):");
			for (int i = 0; i < Math.Min(6, ModState.BoardRows); i++)
			{
				string text = "";
				for (int j = 0; j < Math.Min(9, ModState.BoardCols); j++)
				{
					text += (hashSet.Contains((j, i)) ? "[X]" : "[ ]");
				}
				ImGui.TextUnformatted(text);
			}
		}
		ImGui.EndChild();
		ImGui.Separator();
		DrawPlantPreviewPanel();
		ImGui.Checkbox("Show Sprites in Lists", ref ModState.ShowSprites);
		ImGui.SameLine();
		ImGui.SetNextItemWidth(140f);
		ImGui.SliderFloat("Icon Size", ref ModState.SpriteIconSize, 12f, 64f, "%.0f px");
		ImGui.InputText("Search Plant", ref ModState.PlantSearchFilter, 64u);
		if (ImGui.BeginListBox("##PlantList", new Vector2(-1f, 200f)))
		{
			string[] plantNames = GameCheats.PlantNames;
			PlantType[] plantValues = GameCheats.PlantValues;
			string text2 = ModState.PlantSearchFilter.Trim();
			for (int k = 0; k < plantNames.Length; k++)
			{
				if (text2.Length <= 0 || plantNames[k].Contains(text2, StringComparison.OrdinalIgnoreCase))
				{
					DrawPlantRowIcon(plantValues[k]);
					bool flag = k == ModState.SelectedPlantIndex;
					if (ImGui.Selectable(plantNames[k], flag))
					{
						ModState.SelectedPlantIndex = k;
					}
					if (flag)
					{
						ImGui.SetItemDefaultFocus();
					}
				}
			}
			ImGui.EndListBox();
		}
		int val = Math.Max(0, ModState.BoardCols - 1);
		int val2 = Math.Max(0, ModState.BoardRows - 1);
		ImGui.SliderInt("Center Column", ref ModState.SpawnCol, 0, Math.Max(8, val));
		ImGui.SliderInt("Center Row", ref ModState.SpawnRow, 0, Math.Max(5, val2));
		if (ImGui.Button("Spawn Pattern at (Col, Row)", new Vector2(260f, 28f)))
		{
			int c = ModState.SpawnCol;
			int r = ModState.SpawnRow;
			int idx = ModState.SelectedPlantIndex;
			ModState.MainThreadActions.Enqueue(() =>
			{
				if (idx >= 0 && idx < GameCheats.PlantValues.Length)
				{
					GameCheats.SpawnPattern(c, r, GameCheats.PlantValues[idx]);
				}
			});
		}
		ImGui.SameLine();
		if (ImGui.Button("Fill Entire Lawn", new Vector2(160f, 28f)))
		{
			ModState.MainThreadActions.Enqueue(GameCheats.FillLawnWithSelectedPlant);
		}
		ImGui.SameLine();
		if (ImGui.Button("Clear All Plants", new Vector2(-1f, 28f)))
		{
			ModState.MainThreadActions.Enqueue(GameCheats.ClearAllPlants);
		}
		if (!ImGui.Button("Spawn in Zen Garden at (Col, Row)", new Vector2(-1f, 26f)))
		{
			return;
		}
		int c2 = ModState.SpawnCol;
		int r2 = ModState.SpawnRow;
		int idx2 = ModState.SelectedPlantIndex;
		ModState.MainThreadActions.Enqueue(() =>
		{
			if (idx2 >= 0 && idx2 < GameCheats.PlantValues.Length)
			{
				GameCheats.SpawnInZenGarden(c2, r2, GameCheats.PlantValues[idx2]);
			}
		});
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
		{
			ModState.MainThreadActions.Enqueue(GameCheats.SetHugeHealthAllPlants);
		}
		ImGui.SameLine();
		if (ImGui.Button("Heal All Plants"))
		{
			ModState.MainThreadActions.Enqueue(GameCheats.HealAllPlants);
		}
		ImGui.SameLine();
		if (ImGui.Button("Max Upgrade All"))
		{
			ModState.MainThreadActions.Enqueue(GameCheats.MaxUpgradeAllPlants);
		}
		if (ImGui.Button("Trigger Super Skills Now"))
		{
			ModState.MainThreadActions.Enqueue(GameCheats.TriggerSuperSkills);
		}
		ImGui.SliderFloat("Plant Health Multiplier", ref ModState.PlantHealthMultiplier, 0.1f, 100f, "%.1fx");
		ImGui.SliderFloat("Plant Strength (Damage) Multiplier", ref ModState.PlantDamageMultiplier, 0.1f, 100f, "%.1fx");
		ImGui.SliderFloat("Plant Attack & Produce Speed", ref ModState.PlantAttackSpeedMultiplier, 0.5f, 20f, "%.1fx");
		ImGui.SliderFloat("Plant Size Scale", ref ModState.PlantSizeMultiplier, 0.2f, 4f, "%.2fx");
		ImGui.Separator();
		ImGui.TextColored(RedText, "Zombie Modifiers & Multipliers");
		ImGui.Checkbox("One-Hit Kill Zombies (1 HP, 0 Armor)", ref ModState.OneHitKillZombies);
		ImGui.Checkbox("Freeze All Zombies (0 Speed) [" + ModState.GetKeyName(ModState.KeyFreezeZombies) + "]", ref ModState.FreezeAllZombies);
		ImGui.SliderFloat("Zombie Health Multiplier", ref ModState.ZombieHealthMultiplier, 0.01f, 50f, "%.2fx");
		ImGui.SliderFloat("Zombie Armor Multiplier", ref ModState.ZombieArmorMultiplier, 0.01f, 50f, "%.2fx");
		ImGui.SliderFloat("Zombie Speed Multiplier", ref ModState.ZombieSpeedMultiplier, 0f, 10f, "%.2fx");
		ImGui.SliderFloat("Zombie Strength (Damage) Multiplier", ref ModState.ZombieDamageMultiplier, 0f, 20f, "%.2fx");
		ImGui.SliderFloat("Zombie Size Scale", ref ModState.ZombieSizeMultiplier, 0.2f, 4f, "%.2fx");
		ImGui.Separator();
		ImGui.TextColored(AccentText, "Board & Economy Multipliers");
		ImGui.SliderFloat("Bullet Strike Multiplier", ref ModState.BulletDamageMultiplier, 0.1f, 50f, "%.1fx");
		ImGui.SliderFloat("Sun Efficiency Multiplier", ref ModState.SunEfficiencyMultiplier, 0.1f, 20f, "%.1fx");
		ImGui.SliderFloat("Money Efficiency Multiplier", ref ModState.MoneyEfficiencyMultiplier, 0.1f, 20f, "%.1fx");
		if (ImGui.Button("Reset All Multipliers to 1.0x", new Vector2(-1f, 28f)))
		{
			ModState.PlantHealthMultiplier = 1f;
			ModState.PlantDamageMultiplier = 1f;
			ModState.PlantAttackSpeedMultiplier = 1f;
			ModState.PlantSizeMultiplier = 1f;
			ModState.ZombieHealthMultiplier = 1f;
			ModState.ZombieArmorMultiplier = 1f;
			ModState.ZombieSpeedMultiplier = 1f;
			ModState.ZombieDamageMultiplier = 1f;
			ModState.ZombieSizeMultiplier = 1f;
			ModState.BulletDamageMultiplier = 1f;
			ModState.SunEfficiencyMultiplier = 1f;
			ModState.MoneyEfficiencyMultiplier = 1f;
		}
	}

	private static void DrawZombiesCombatTab()
	{
		ImGui.Spacing();
		ImGui.TextColored(OrangeText, "Zombie Spawner");
		DrawZombiePreviewPanel();
		ImGui.Checkbox("Show Sprites in Lists", ref ModState.ShowSprites);
		ImGui.SameLine();
		ImGui.SetNextItemWidth(140f);
		ImGui.SliderFloat("Icon Size", ref ModState.SpriteIconSize, 12f, 64f, "%.0f px");
		ImGui.InputText("Search Zombie", ref ModState.ZombieSearchFilter, 64u);
		if (ImGui.BeginListBox("##ZombieList", new Vector2(-1f, 220f)))
		{
			string[] zombieNames = GameCheats.ZombieNames;
			ZombieType[] zombieValues = GameCheats.ZombieValues;
			string text = ModState.ZombieSearchFilter.Trim();
			for (int i = 0; i < zombieNames.Length; i++)
			{
				if (text.Length <= 0 || zombieNames[i].Contains(text, StringComparison.OrdinalIgnoreCase))
				{
					DrawZombieRowIcon(zombieValues[i]);
					bool flag = i == ModState.SelectedZombieIndex;
					if (ImGui.Selectable(zombieNames[i], flag))
					{
						ModState.SelectedZombieIndex = i;
					}
					if (flag)
					{
						ImGui.SetItemDefaultFocus();
					}
				}
			}
			ImGui.EndListBox();
		}
		ImGui.SliderInt("Zombie Row", ref ModState.ZombieSpawnRow, 0, Math.Max(5, ModState.BoardRows - 1));
		ImGui.SliderFloat("Zombie X Position", ref ModState.ZombieSpawnX, -6f, 12f, "%.1f");
		ImGui.SliderInt("Spawn Count", ref ModState.ZombieSpawnCount, 1, 25);
		ImGui.Checkbox("Spawn as Mind-Controlled (Friendly)", ref ModState.SpawnMindControlledZombie);
		if (ImGui.Button("Spawn Selected Zombie", new Vector2(260f, 28f)))
		{
			int r = ModState.ZombieSpawnRow;
			float x = ModState.ZombieSpawnX;
			bool mc = ModState.SpawnMindControlledZombie;
			int cnt = ModState.ZombieSpawnCount;
			int idx = ModState.SelectedZombieIndex;
			ModState.MainThreadActions.Enqueue(() =>
			{
				if (idx >= 0 && idx < GameCheats.ZombieValues.Length)
				{
					GameCheats.SpawnZombie(r, x, GameCheats.ZombieValues[idx], mc, cnt);
				}
			});
		}
		ImGui.SameLine();
		if (ImGui.Button("Spawn at Mouse [" + ModState.GetKeyName(ModState.KeySpawnZombie) + "]", new Vector2(-1f, 28f)))
		{
			ModState.MainThreadActions.Enqueue(GameCheats.SpawnZombieAtMouse);
		}
		if (ImGui.Button("Kill All of Selected Type", new Vector2(220f, 28f)))
		{
			int idx2 = ModState.SelectedZombieIndex;
			ModState.MainThreadActions.Enqueue(() =>
			{
				if (idx2 >= 0 && idx2 < GameCheats.ZombieValues.Length)
				{
					GameCheats.KillZombiesOfType(GameCheats.ZombieValues[idx2]);
				}
			});
		}
		ImGui.SameLine();
		if (ImGui.Button("Mind-Control Selected Type", new Vector2(-1f, 28f)))
		{
			int idx3 = ModState.SelectedZombieIndex;
			ModState.MainThreadActions.Enqueue(() =>
			{
				if (idx3 >= 0 && idx3 < GameCheats.ZombieValues.Length)
				{
					GameCheats.MindControlZombiesOfType(GameCheats.ZombieValues[idx3]);
				}
			});
		}
		ImGui.Spacing();
		ImGui.Separator();
		ImGui.Spacing();
		ImGui.TextColored(AccentText, "Combat & Board Powers");
		if (ImGui.Button("Kill All Zombies [" + ModState.GetKeyName(ModState.KeyKillAllZombies) + "]", new Vector2(200f, 28f)))
		{
			ModState.MainThreadActions.Enqueue(GameCheats.KillAllZombies);
		}
		ImGui.SameLine();
		if (ImGui.Button("Mind-Control All Zombies", new Vector2(200f, 28f)))
		{
			ModState.MainThreadActions.Enqueue(GameCheats.MindControlAllZombies);
		}
		ImGui.SameLine();
		if (ImGui.Button("Freeze Board 15s", new Vector2(-1f, 28f)))
		{
			ModState.MainThreadActions.Enqueue(GameCheats.FreezeBoardNow);
		}
		if (ImGui.Button("Cherry Nuke at Mouse [" + ModState.GetKeyName(ModState.KeyNukeAtMouse) + "]", new Vector2(260f, 28f)))
		{
			ModState.MainThreadActions.Enqueue(GameCheats.NukeAtMouse);
		}
		ImGui.SameLine();
		if (ImGui.Button("Jalapeno Fire All Rows", new Vector2(-1f, 28f)))
		{
			ModState.MainThreadActions.Enqueue(GameCheats.FireAllRows);
		}
	}

	private static void DrawBoardWorldTab()
	{
		ImGui.Spacing();
		ImGui.TextColored(AccentText, "Time & Waves");
		ImGui.SliderFloat("Game Speed (TimeScale)", ref ModState.GameSpeed, 0f, 10f, "%.1fx");
		ImGui.SliderFloat("Fast Speed Preset [" + ModState.GetKeyName(ModState.KeySpeedToggle) + "]", ref ModState.FastSpeedPreset, 1.5f, 10f, "%.1fx");
		if (ImGui.Button("Reset Speed (1.0x)"))
		{
			ModState.GameSpeed = 1f;
		}
		ImGui.SameLine();
		if (ImGui.Button("Pause Game (0.0x)"))
		{
			ModState.GameSpeed = 0f;
		}
		ImGui.SameLine();
		if (ImGui.Button("Next Wave"))
		{
			ModState.MainThreadActions.Enqueue(GameCheats.TriggerNextWave);
		}
		ImGui.SameLine();
		if (ImGui.Button("Jump to Final Wave"))
		{
			ModState.MainThreadActions.Enqueue(GameCheats.JumpToFinalWave);
		}
		ImGui.Spacing();
		ImGui.Separator();
		ImGui.Spacing();
		ImGui.TextColored(GoldText, "Board Limit Bypasses");
		ImGui.Checkbox("No Plant Limit (9999)", ref ModState.NoPlantLimit);
		ImGui.Checkbox("Max Card Slots / Card Count", ref ModState.MaxCardSlots);
		ImGui.Checkbox("Auto Next Wave", ref ModState.AutoNextWave);
		ImGui.Checkbox("Disable Zombie Spawning (stop new waves)", ref ModState.DisableZombieSpawn);
		ImGui.Checkbox("No Fusion Fail + Free StarUp", ref ModState.NoFusionFail);
		// GameAPP.MaxDamage is a compile-time const in the game, not writable state.
		// Writing it crashed the game (corrupted a static pointer field), so the toggle
		// is kept only so existing config files keep loading.
		ImGui.BeginDisabled();
		ImGui.Checkbox("No Damage Cap (not supported by this game build)", ref ModState.NoDamageCap);
		ImGui.EndDisabled();
		ImGui.Checkbox("Auto-Heal All Plants (Continuous)", ref ModState.AutoHealPlants);
		ImGui.Checkbox("Always Active Plants (No Sleep / No Disable)", ref ModState.AlwaysActivePlants);
		ImGui.Spacing();
		ImGui.TextColored(AccentText, "Board Helpers & Odyssey");
		ImGui.Checkbox("Show Plant & Zombie Health Bars", ref ModState.ShowHealthBars);
		ImGui.Checkbox("Pause Wave Countdown Timer", ref ModState.PauseWaveTimer);
		ImGui.Checkbox("Remove Fog", ref ModState.RemoveFog);
		ImGui.Checkbox("Auto-Respawn Lawnmowers", ref ModState.AutoRespawnLawnmowers);
		ImGui.Checkbox("Enable Game Developer Mode", ref ModState.DeveloperMode);
		if (ImGui.Button("Clear Craters, Graves & Ice Roads", new Vector2(260f, 26f)))
		{
			ModState.MainThreadActions.Enqueue(GameCheats.ClearCratersAndGraves);
		}
		ImGui.SameLine();
		if (ImGui.Button("Grant All Odyssey Buffs", new Vector2(-1f, 26f)))
		{
			ModState.MainThreadActions.Enqueue(GameCheats.GrantAllOdysseyBuffs);
		}
		ImGui.Spacing();
		ImGui.Separator();
		ImGui.Spacing();
		ImGui.TextColored(new Vector4(0.45f, 0.9f, 1f, 1f), "Separate Universe (HoverGarden) & Travel Rogue");
		ImGui.Checkbox("Separate Universe: God Mode Base HP & Emergencies", ref ModState.SeparateUniverseGodBase);
		ImGui.Checkbox("Separate Universe: Infinite Research Points", ref ModState.SeparateUniverseInfiniteResearch);
		ImGui.Checkbox("Separate Universe: Max Sun & Nursery Quality", ref ModState.SeparateUniverseMaxQuality);
		ImGui.Checkbox("Travel Rogue: God Mode & Free Shop Refreshes", ref ModState.TravelRogueGodMode);
		if (ImGui.Button("+5,000 Research Points", new Vector2(210f, 26f)))
		{
			ModState.MainThreadActions.Enqueue(() =>
			{
				GameCheats.GainSeparateUniverseResearch(5000);
			});
		}
		ImGui.SameLine();
		if (ImGui.Button("Win Separate Universe / Rogue", new Vector2(-1f, 26f)))
		{
			ModState.MainThreadActions.Enqueue(GameCheats.FinishCurrentGame);
		}
	}

	private static void DrawParallelUniverseTab()
	{
		ImGui.Spacing();
		if (!ModState.InParallelUniverse)
		{
			ImGui.TextColored(GoldText, "Parallel Universe board not detected.");
			ImGui.TextWrapped("Enter a Parallel Universe level before using these controls. Normal-board cheats are intentionally not shown in this mode-specific tab.");
			return;
		}

		ImGui.TextColored(AccentText, "Parallel Universe Status");
		ImGui.TextDisabled($"Grid: {ModState.BoardCols}x{ModState.BoardRows} | Sun: {ModState.CurrentSun} | Wave: {ModState.CurrentWave}/{ModState.MaxWave} | Plants: {ModState.ActivePlantsCount} | Zombies: {ModState.ActiveZombiesCount}");
		ImGui.Spacing();

		ImGui.TextColored(AccentText, "Economy & Cards");
		ImGui.Checkbox("Infinite / Target Sun", ref ModState.InfiniteSun);
		ImGui.InputInt("Target Sun", ref ModState.TargetSun, 1000, 10000);
		ModState.TargetSun = Math.Clamp(ModState.TargetSun, 0, 999999);
		ImGui.Checkbox("No Sun Cost", ref ModState.NoSunCost);
		ImGui.Checkbox("No Plant Cooldown", ref ModState.NoPlantCooldown);
		ImGui.Checkbox("No Tool Cooldown", ref ModState.NoToolCooldown);
		ImGui.Checkbox("Auto-Collect Sun", ref ModState.AutoCollectSunAndCoins);
		ImGui.Spacing();

		ImGui.TextColored(AccentText, "Plant & Zombie Powers");
		ImGui.Checkbox("Invincible Plants", ref ModState.NoPlantDamage);
		ImGui.Checkbox("Auto-Heal Plants", ref ModState.AutoHealPlants);
		ImGui.Checkbox("Huge Plant Health", ref ModState.HugePlantHealth);
		ImGui.Checkbox("Always Active Plants", ref ModState.AlwaysActivePlants);
		ImGui.Checkbox("Freeze Zombies", ref ModState.FreezeAllZombies);
		ImGui.Checkbox("One-Hit Zombie Health", ref ModState.OneHitKillZombies);
		ImGui.Checkbox("Remove Zombie Armor", ref ModState.ZombieNoArmor);
		ImGui.Checkbox("Auto-Kill Zombies", ref ModState.AutoKillZombies);
		ImGui.Spacing();

		if (ImGui.Button("Heal All Parallel Plants", new Vector2(220f, 28f)))
		{
			ModState.MainThreadActions.Enqueue(GameCheats.HealAllPlants);
		}
		ImGui.SameLine();
		if (ImGui.Button("Clear All Parallel Plants", new Vector2(-1f, 28f)))
		{
			ModState.MainThreadActions.Enqueue(GameCheats.ClearAllPlants);
		}
		if (ImGui.Button("Kill All Parallel Zombies", new Vector2(220f, 28f)))
		{
			ModState.MainThreadActions.Enqueue(GameCheats.KillAllZombies);
		}
		ImGui.SameLine();
		if (ImGui.Button("Next Parallel Wave", new Vector2(-1f, 28f)))
		{
			ModState.MainThreadActions.Enqueue(GameCheats.TriggerNextWave);
		}
		ImGui.Spacing();

		ImGui.Separator();
		ImGui.TextColored(AccentText, "Spawn Tools");
		int maxCol = Math.Max(0, ModState.BoardCols - 1);
		int maxRow = Math.Max(0, ModState.BoardRows - 1);
		ModState.ParallelUniverseSpawnCol = Math.Clamp(ModState.ParallelUniverseSpawnCol, 0, maxCol);
		ModState.ParallelUniverseSpawnRow = Math.Clamp(ModState.ParallelUniverseSpawnRow, 0, maxRow);
		ImGui.SliderInt("Plant Column", ref ModState.ParallelUniverseSpawnCol, 0, maxCol);
		ImGui.SliderInt("Plant Row", ref ModState.ParallelUniverseSpawnRow, 0, maxRow);

		if (GameCheats.NewPvzPlantNames.Length != 0)
		{
			ImGui.Combo("Parallel Plant", ref ModState.ParallelUniversePlantIndex, GameCheats.NewPvzPlantNames, GameCheats.NewPvzPlantNames.Length);
			if (ImGui.Button("Spawn at Tile", new Vector2(220f, 28f)))
			{
				int plantIndex = Math.Clamp(ModState.ParallelUniversePlantIndex, 0, GameCheats.NewPvzPlantValues.Length - 1);
				int col = ModState.ParallelUniverseSpawnCol;
				int row = ModState.ParallelUniverseSpawnRow;
				ModState.MainThreadActions.Enqueue(() =>
				{
					GameCheats.SpawnNewPvzPlant(col, row, GameCheats.NewPvzPlantValues[plantIndex]);
				});
			}
			ImGui.SameLine();
			if (ImGui.Button("Spawn at Mouse", new Vector2(-1f, 28f)))
			{
				ModState.MainThreadActions.Enqueue(GameCheats.SpawnParallelPlantAtMouse);
			}
			if (ImGui.Button("Fill Lawn", new Vector2(-1f, 28f)))
			{
				int plantIndex = Math.Clamp(ModState.ParallelUniversePlantIndex, 0, GameCheats.NewPvzPlantValues.Length - 1);
				ModState.MainThreadActions.Enqueue(() =>
				{
					GameCheats.FillNewPvzLawn(GameCheats.NewPvzPlantValues[plantIndex]);
				});
			}
		}
		else
		{
			ImGui.TextDisabled("No Parallel Universe plant types were enumerated.");
		}

		ImGui.Spacing();
		ImGui.SliderInt("Zombie Row", ref ModState.ZombieSpawnRow, 0, maxRow);
		ImGui.SliderInt("Zombie Spawn Count", ref ModState.ZombieSpawnCount, 1, 25);
		if (GameCheats.NewPvzZombieNames.Length != 0)
		{
			ImGui.Combo("Parallel Zombie", ref ModState.ParallelUniverseZombieIndex, GameCheats.NewPvzZombieNames, GameCheats.NewPvzZombieNames.Length);
			if (ImGui.Button("Spawn Zombie at Row", new Vector2(220f, 28f)))
			{
				int zombieIndex = Math.Clamp(ModState.ParallelUniverseZombieIndex, 0, GameCheats.NewPvzZombieValues.Length - 1);
				int row = ModState.ZombieSpawnRow;
				float x = ModState.ZombieSpawnX;
				int count = ModState.ZombieSpawnCount;
				ModState.MainThreadActions.Enqueue(() =>
				{
					GameCheats.SpawnNewPvzZombie(row, x, GameCheats.NewPvzZombieValues[zombieIndex], count);
				});
			}
			ImGui.SameLine();
			if (ImGui.Button("Spawn at Mouse", new Vector2(-1f, 28f)))
			{
				ModState.MainThreadActions.Enqueue(GameCheats.SpawnParallelZombieAtMouse);
			}
		}
		else
		{
			ImGui.TextDisabled("No Parallel Universe zombie types were enumerated.");
		}
	}

	private static void DrawSettingsTab()
	{
		ImGui.Spacing();
		ImGui.TextColored(AccentText, "Appearance");
		if (ImGui.Combo("Menu Theme", ref ModState.ThemeIndex, ThemeNames, ThemeNames.Length))
		{
			ModState.StyleDirty = true;
		}
		if (ImGui.SliderFloat("Menu Opacity", ref ModState.MenuAlpha, 0.5f, 1f, "%.2f"))
		{
			ModState.StyleDirty = true;
		}
		ImGui.SliderFloat("Font Scale", ref ModState.FontScale, 0.8f, 1.6f, "%.2fx");
		ImGui.Separator();
		ImGui.TextColored(AccentText, "Sprite Previews");
		ImGui.Checkbox("Show Sprites in Spawner Lists", ref ModState.ShowSprites);
		ImGui.Checkbox("Flip Sprite Vertically (if images are upside-down)", ref ModState.FlipSpriteY);
		ImGui.SliderFloat("Sprite Icon Size", ref ModState.SpriteIconSize, 12f, 64f, "%.0f px");
		ImGui.TextDisabled($"Cached sprites: {SpriteCache.PlantSpriteCount} plants, {SpriteCache.ZombieSpriteCount} zombies, {D3D11ImGuiOverlay.RegisteredTextureCount} GPU textures.");
		if (ImGui.Button("Reload Sprite Cache", new Vector2(220f, 28f)))
		{
			ModState.SpriteCacheDirty = true;
			D3D11ImGuiOverlay.ClearTextureCache();
			ModState.StatusMessage = "Sprite cache reload requested.";
		}
		ImGui.Separator();
		ImGui.TextColored(AccentText, "Custom Keybindings (Click a button, then press any key; ESC cancels)");
		DrawKeybindRow("Toggle Menu (Primary)", "KeyToggleMenu", ModState.KeyToggleMenu);
		DrawKeybindRow("Toggle Menu (Alt)", "KeyToggleMenuAlt", ModState.KeyToggleMenuAlt);
		DrawKeybindRow("Multi-Place Plant at Mouse", "KeySpawnPlant", ModState.KeySpawnPlant);
		DrawKeybindRow("Spawn Zombie at Mouse", "KeySpawnZombie", ModState.KeySpawnZombie);
		DrawKeybindRow("Kill All Zombies", "KeyKillAllZombies", ModState.KeyKillAllZombies);
		DrawKeybindRow("Cherry Nuke at Mouse", "KeyNukeAtMouse", ModState.KeyNukeAtMouse);
		DrawKeybindRow("Toggle Freeze Zombies", "KeyFreezeZombies", ModState.KeyFreezeZombies);
		DrawKeybindRow("Instant Victory", "KeyInstantWin", ModState.KeyInstantWin);
		DrawKeybindRow("Toggle Fast Game Speed", "KeySpeedToggle", ModState.KeySpeedToggle);
		DrawKeybindRow("Toggle Insane Fire Rate", "KeyInsaneFireRate", ModState.KeyInsaneFireRate);
		DrawKeybindRow("Toggle Auto-Kill Zombies", "KeyAutoKill", ModState.KeyAutoKill);
		DrawKeybindRow("Trigger Next Wave", "KeyNextWave", ModState.KeyNextWave);
		ImGui.Spacing();
		ImGui.Separator();
		if (ImGui.Button("Save Settings & Keybinds", new Vector2(260f, 30f)))
		{
			ModState.SaveConfig();
		}
		ImGui.SameLine();
		if (ImGui.Button("Reload Saved Settings", new Vector2(-1f, 30f)))
		{
			ModState.LoadConfig();
		}
	}

	private static void DrawKeybindRow(string label, string fieldName, int currentVk)
	{
		bool flag = ModState.RebindingKeyTarget == fieldName;
		string obj = (flag ? "Press any key..." : ModState.GetKeyName(currentVk));
		ImGui.AlignTextToFramePadding();
		ImGui.TextUnformatted(label);
		ImGui.SameLine(320f);
		if (ImGui.Button(obj + "##" + fieldName, new Vector2(150f, 0f)))
		{
			ModState.RebindingKeyTarget = (flag ? null : fieldName);
		}
	}
}
