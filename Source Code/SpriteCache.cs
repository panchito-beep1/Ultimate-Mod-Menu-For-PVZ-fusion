using System;
using Object = UnityEngine.Object;
using System.Collections.Concurrent;
using Il2Cpp;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using MelonLoader;
using UnityEngine;

namespace PVZFusionModMenu;

public static class SpriteCache
{
	public readonly record struct SpriteInfo(IntPtr Texture, float U0, float V0, float U1, float V1, float Aspect, int PixelWidth, int PixelHeight);

	private static readonly ConcurrentDictionary<PlantType, SpriteInfo> _plants = new ConcurrentDictionary<PlantType, SpriteInfo>();

	private static readonly ConcurrentDictionary<ZombieType, SpriteInfo> _zombies = new ConcurrentDictionary<ZombieType, SpriteInfo>();

	private static readonly ConcurrentDictionary<PlantType, byte> _plantTried = new ConcurrentDictionary<PlantType, byte>();

	private static readonly ConcurrentDictionary<ZombieType, byte> _zombieTried = new ConcurrentDictionary<ZombieType, byte>();

	private static int _plantCursor;

	private static int _zombieCursor;

	private static int _frameSkip;

	private static float _retryTimer;

	private static bool _plantErrorLogged;

	private static bool _zombieErrorLogged;

	private static bool _summaryLogged;

	public static int PlantSpriteCount => _plants.Count;

	public static int ZombieSpriteCount => _zombies.Count;

	public static bool PlantPassFinished => _plantCursor >= GameCheats.PlantValues.Length;

	public static bool ZombiePassFinished => _zombieCursor >= GameCheats.ZombieValues.Length;

	public static bool TryGetPlant(PlantType type, out SpriteInfo info)
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		return _plants.TryGetValue(type, out info);
	}

	public static bool TryGetZombie(ZombieType type, out SpriteInfo info)
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		return _zombies.TryGetValue(type, out info);
	}

	public static void ForceRefresh()
	{
		_plants.Clear();
		_zombies.Clear();
		_plantTried.Clear();
		_zombieTried.Clear();
		_plantCursor = 0;
		_zombieCursor = 0;
		_frameSkip = 0;
		_retryTimer = 0f;
		_plantErrorLogged = false;
		_zombieErrorLogged = false;
		_summaryLogged = false;
		ModState.SpriteCacheDirty = false;
	}

	public static void Tick()
	{
		//IL_00e6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01da: Unknown result type (might be due to invalid IL or missing references)
		//IL_0113: Unknown result type (might be due to invalid IL or missing references)
		//IL_0207: Unknown result type (might be due to invalid IL or missing references)
		//IL_007d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0084: Unknown result type (might be due to invalid IL or missing references)
		//IL_0171: Unknown result type (might be due to invalid IL or missing references)
		//IL_0178: Unknown result type (might be due to invalid IL or missing references)
		//IL_0098: Unknown result type (might be due to invalid IL or missing references)
		//IL_018c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_019a: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b8: Unknown result type (might be due to invalid IL or missing references)
		if (ModState.SpriteCacheDirty)
		{
			ForceRefresh();
		}
		if (++_frameSkip % 2 != 0)
		{
			return;
		}
		ResourcesManager val = null;
		try
		{
			val = GameAPP.resourcesManager;
		}
		catch
		{
		}
		if (val == null)
		{
			return;
		}
		_retryTimer += Time.unscaledDeltaTime;
		bool flag = false;
		if (_retryTimer >= 10f)
		{
			_retryTimer = 0f;
			if (PlantPassFinished && ZombiePassFinished)
			{
				_plantCursor = 0;
				_zombieCursor = 0;
				_plantTried.Clear();
				_zombieTried.Clear();
				flag = true;
			}
		}
		PlantType[] plantValues = GameCheats.PlantValues;
		ZombieType[] zombieValues = GameCheats.ZombieValues;
		int num = 24;
		byte value;
		while (num-- > 0 && _plantCursor < plantValues.Length)
		{
			PlantType val2 = plantValues[_plantCursor++];
			if (_plants.ContainsKey(val2) || (!flag && _plantTried.ContainsKey(val2)))
			{
				continue;
			}
			try
			{
				if (ExtractPlant(val, val2, out var info))
				{
					_plants[val2] = info;
					_plantTried.TryRemove(val2, out value);
				}
				else
				{
					_plantTried[val2] = 1;
				}
			}
			catch (Exception ex)
			{
				_plantTried[val2] = 1;
				if (!_plantErrorLogged)
				{
					_plantErrorLogged = true;
					MelonLogger.Warning($"[SpriteCache] Plant sprite extraction failed (e.g. {val2}): {ex.Message}");
				}
			}
		}
		num = 24;
		while (num-- > 0 && _zombieCursor < zombieValues.Length)
		{
			ZombieType val3 = zombieValues[_zombieCursor++];
			if (_zombies.ContainsKey(val3) || (!flag && _zombieTried.ContainsKey(val3)))
			{
				continue;
			}
			try
			{
				if (ExtractZombie(val, val3, out var info2))
				{
					_zombies[val3] = info2;
					_zombieTried.TryRemove(val3, out value);
				}
				else
				{
					_zombieTried[val3] = 1;
				}
			}
			catch (Exception ex2)
			{
				_zombieTried[val3] = 1;
				if (!_zombieErrorLogged)
				{
					_zombieErrorLogged = true;
					MelonLogger.Warning($"[SpriteCache] Zombie sprite extraction failed (e.g. {val3}): {ex2.Message}");
				}
			}
		}
		if (!_summaryLogged && PlantPassFinished && ZombiePassFinished)
		{
			_summaryLogged = true;
			MelonLogger.Msg($"[SpriteCache] Loaded {_plants.Count} plant and {_zombies.Count} zombie sprites.");
		}
	}

	private static bool ExtractPlant(ResourcesManager rm, PlantType type, out SpriteInfo info)
	{
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		info = default;
		GameObject val = null;
		try
		{
			if (rm.plantPreviews != null)
			{
				rm.plantPreviews.TryGetValue(type, out val);
			}
			if ((Object)(object)val == (Object)null && rm.plantPrefabs != null)
			{
				rm.plantPrefabs.TryGetValue(type, out val);
			}
		}
		catch
		{
		}
		if ((Object)(object)val == (Object)null)
		{
			return false;
		}
		Sprite val2 = FindSprite(val);
		if ((Object)(object)val2 == (Object)null)
		{
			return false;
		}
		return TryMakeInfo(val2, out info);
	}

	private static bool ExtractZombie(ResourcesManager rm, ZombieType type, out SpriteInfo info)
	{
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		info = default;
		try
		{
			Sprite val = default;
			if (rm.zombieSprites != null && rm.zombieSprites.TryGetValue(type, out val) && (Object)(object)val != (Object)null)
			{
				return TryMakeInfo(val, out info);
			}
		}
		catch
		{
		}
		GameObject val2 = null;
		try
		{
			if (rm.zombiePrefabs != null)
			{
				rm.zombiePrefabs.TryGetValue(type, out val2);
			}
		}
		catch
		{
		}
		if ((Object)(object)val2 == (Object)null)
		{
			return false;
		}
		Sprite val3 = FindSprite(val2);
		if ((Object)(object)val3 == (Object)null)
		{
			return false;
		}
		return TryMakeInfo(val3, out info);
	}

	private static Sprite? FindSprite(GameObject go)
	{
		try
		{
			SpriteRenderer component = go.GetComponent<SpriteRenderer>();
			if ((Object)(object)component != (Object)null && (Object)(object)component.sprite != (Object)null)
			{
				return component.sprite;
			}
		}
		catch
		{
		}
		try
		{
			Il2CppArrayBase<SpriteRenderer> componentsInChildren = go.GetComponentsInChildren<SpriteRenderer>(true);
			if (componentsInChildren != null)
			{
				foreach (SpriteRenderer item in componentsInChildren)
				{
					if ((Object)(object)item != (Object)null && (Object)(object)item.sprite != (Object)null)
					{
						return item.sprite;
					}
				}
			}
		}
		catch
		{
		}
		try
		{
			SpriteRenderer componentInChildren = go.GetComponentInChildren<SpriteRenderer>(true);
			if ((Object)(object)componentInChildren != (Object)null && (Object)(object)componentInChildren.sprite != (Object)null)
			{
				return componentInChildren.sprite;
			}
		}
		catch
		{
		}
		return null;
	}

	private static bool TryMakeInfo(Sprite sprite, out SpriteInfo info)
	{
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_006b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0072: Unknown result type (might be due to invalid IL or missing references)
		//IL_0077: Unknown result type (might be due to invalid IL or missing references)
		//IL_007a: Unknown result type (might be due to invalid IL or missing references)
		//IL_007f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00aa: Unknown result type (might be due to invalid IL or missing references)
		info = default;
		Texture2D val = null;
		try
		{
			val = sprite.texture;
		}
		catch
		{
		}
		if ((Object)(object)val == (Object)null)
		{
			return false;
		}
		IntPtr zero = IntPtr.Zero;
		int num = 0;
		int num2 = 0;
		try
		{
			zero = ((Texture)val).GetNativeTexturePtr();
			num = ((Texture)val).width;
			num2 = ((Texture)val).height;
		}
		catch
		{
			return false;
		}
		if (zero == IntPtr.Zero || num <= 0 || num2 <= 0)
		{
			return false;
		}
		Rect val2 = default;
		Rect val3 = default;
		try
		{
			val2 = sprite.textureRect;
			val3 = sprite.rect;
		}
		catch
		{
			return false;
		}
		if (val2.width <= 0f || val2.height <= 0f)
		{
			val2 = val3;
		}
		if (val2.width <= 0f || val2.height <= 0f)
		{
			return false;
		}
		float u = Math.Clamp(val2.x / (float)num, 0f, 1f);
		float u2 = Math.Clamp((val2.x + val2.width) / (float)num, 0f, 1f);
		float v = Math.Clamp(1f - (val2.y + val2.height) / (float)num2, 0f, 1f);
		float v2 = Math.Clamp(1f - val2.y / (float)num2, 0f, 1f);
		float num3 = ((val3.height > 0f) ? (val3.width / val3.height) : (val2.width / Math.Max(1f, val2.height)));
		if (num3 <= 0f || float.IsNaN(num3) || float.IsInfinity(num3))
		{
			num3 = 1f;
		}
		info = new SpriteInfo(zero, u, v, u2, v2, num3, (int)val2.width, (int)val2.height);
		return true;
	}
}
