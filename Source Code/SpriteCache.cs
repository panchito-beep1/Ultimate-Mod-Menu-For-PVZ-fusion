using System.Collections.Concurrent;
using Il2Cpp;
using MelonLoader;
using UnityEngine;

namespace PVZFusionModMenu;

/// <summary>
/// Extracts Sprite information from the game's ResourcesManager on the Unity main
/// thread and stores it in a thread-safe cache that the ImGui render thread can read.
///
/// We deliberately only cache plain data (native texture pointer + UV rect + aspect)
/// because Unity API calls (SpriteRenderer / Sprite.texture / GetNativeTexturePtr)
/// must happen on the main thread.
/// </summary>
public static class SpriteCache
{
    public readonly record struct SpriteInfo(
        IntPtr Texture,
        float U0, float V0, float U1, float V1,
        float Aspect,
        int PixelWidth, int PixelHeight);

    private static readonly ConcurrentDictionary<PlantType, SpriteInfo> _plants = new();
    private static readonly ConcurrentDictionary<ZombieType, SpriteInfo> _zombies = new();
    private static readonly ConcurrentDictionary<PlantType, byte> _plantTried = new();
    private static readonly ConcurrentDictionary<ZombieType, byte> _zombieTried = new();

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
        => _plants.TryGetValue(type, out info);

    public static bool TryGetZombie(ZombieType type, out SpriteInfo info)
        => _zombies.TryGetValue(type, out info);

    /// <summary>Clear all cached sprite data so it is re-extracted on the next tick.</summary>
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

    /// <summary>Called once per frame from GameCheats.OnUnityUpdate (Unity main thread).</summary>
    public static void Tick()
    {
        if (ModState.SpriteCacheDirty)
            ForceRefresh();

        // Cheap throttle: only process a slice every other frame to avoid hitches.
        if (++_frameSkip % 2 != 0)
            return;

        ResourcesManager? rm = null;
        try { rm = GameAPP.resourcesManager; } catch { }
        if (rm == null)
            return;

        // Re-attempt previously failed types occasionally (resources may load late).
        _retryTimer += Time.unscaledDeltaTime;
        bool retry = false;
        if (_retryTimer >= 10f)
        {
            _retryTimer = 0f;
            retry = true;
        }

        var plantValues = GameCheats.PlantValues;
        var zombieValues = GameCheats.ZombieValues;

        int budget = 24;
        while (budget-- > 0 && _plantCursor < plantValues.Length)
        {
            var type = plantValues[_plantCursor++];
            if (_plants.ContainsKey(type)) continue;
            if (!retry && _plantTried.ContainsKey(type)) continue;
            try
            {
                if (ExtractPlant(rm, type, out var info))
                {
                    _plants[type] = info;
                    _plantTried.TryRemove(type, out _);
                }
                else
                {
                    _plantTried[type] = 1;
                }
            }
            catch (Exception ex)
            {
                _plantTried[type] = 1;
                if (!_plantErrorLogged)
                {
                    _plantErrorLogged = true;
                    MelonLogger.Warning($"[SpriteCache] Plant sprite extraction failed (e.g. {type}): {ex.Message}");
                }
            }
        }

        budget = 24;
        while (budget-- > 0 && _zombieCursor < zombieValues.Length)
        {
            var type = zombieValues[_zombieCursor++];
            if (_zombies.ContainsKey(type)) continue;
            if (!retry && _zombieTried.ContainsKey(type)) continue;
            try
            {
                if (ExtractZombie(rm, type, out var info))
                {
                    _zombies[type] = info;
                    _zombieTried.TryRemove(type, out _);
                }
                else
                {
                    _zombieTried[type] = 1;
                }
            }
            catch (Exception ex)
            {
                _zombieTried[type] = 1;
                if (!_zombieErrorLogged)
                {
                    _zombieErrorLogged = true;
                    MelonLogger.Warning($"[SpriteCache] Zombie sprite extraction failed (e.g. {type}): {ex.Message}");
                }
            }
        }

        // Log one summary once both passes have run through the full enum lists.
        if (!_summaryLogged && PlantPassFinished && ZombiePassFinished)
        {
            _summaryLogged = true;
            MelonLogger.Msg($"[SpriteCache] Loaded {_plants.Count} plant and {_zombies.Count} zombie sprites.");
        }
    }

    private static bool ExtractPlant(ResourcesManager rm, PlantType type, out SpriteInfo info)
    {
        info = default;
        GameObject? go = null;
        try
        {
            if (rm.plantPreviews != null)
                rm.plantPreviews.TryGetValue(type, out go);
            if (go == null && rm.plantPrefabs != null)
                rm.plantPrefabs.TryGetValue(type, out go);
        }
        catch { }

        if (go == null) return false;
        var sprite = FindSprite(go);
        if (sprite == null) return false;
        return TryMakeInfo(sprite, out info);
    }

    private static bool ExtractZombie(ResourcesManager rm, ZombieType type, out SpriteInfo info)
    {
        info = default;
        try
        {
            if (rm.zombieSprites != null &&
                rm.zombieSprites.TryGetValue(type, out var sprite) &&
                sprite != null)
            {
                return TryMakeInfo(sprite, out info);
            }
        }
        catch { }

        GameObject? go = null;
        try
        {
            if (rm.zombiePrefabs != null)
                rm.zombiePrefabs.TryGetValue(type, out go);
        }
        catch { }

        if (go == null) return false;
        var found = FindSprite(go);
        if (found == null) return false;
        return TryMakeInfo(found, out info);
    }

    private static Sprite? FindSprite(GameObject go)
    {
        try
        {
            var sr = go.GetComponent<SpriteRenderer>();
            if (sr != null && sr.sprite != null) return sr.sprite;
        }
        catch { }

        try
        {
            var children = go.GetComponentsInChildren<SpriteRenderer>(true);
            if (children != null)
            {
                foreach (var sr in children)
                {
                    if (sr != null && sr.sprite != null) return sr.sprite;
                }
            }
        }
        catch { }

        try
        {
            var sr = go.GetComponentInChildren<SpriteRenderer>(true);
            if (sr != null && sr.sprite != null) return sr.sprite;
        }
        catch { }

        return null;
    }

    private static bool TryMakeInfo(Sprite sprite, out SpriteInfo info)
    {
        info = default;
        Texture2D? texture = null;
        try { texture = sprite.texture; } catch { }
        if (texture == null) return false;

        IntPtr native = IntPtr.Zero;
        int texW = 0, texH = 0;
        try
        {
            native = texture.GetNativeTexturePtr();
            texW = texture.width;
            texH = texture.height;
        }
        catch { return false; }

        if (native == IntPtr.Zero || texW <= 0 || texH <= 0)
            return false;

        Rect tr = default;
        Rect lr = default;
        try
        {
            tr = sprite.textureRect;
            lr = sprite.rect;
        }
        catch { return false; }

        if (tr.width <= 0f || tr.height <= 0f)
            tr = lr;
        if (tr.width <= 0f || tr.height <= 0f)
            return false;

        float u0 = Math.Clamp(tr.x / texW, 0f, 1f);
        float u1 = Math.Clamp((tr.x + tr.width) / texW, 0f, 1f);
        // Unity textureRect is bottom-left origin; ImGui UV is top-left origin.
        float v0 = Math.Clamp(1f - (tr.y + tr.height) / texH, 0f, 1f);
        float v1 = Math.Clamp(1f - tr.y / texH, 0f, 1f);

        float aspect = lr.height > 0f
            ? lr.width / lr.height
            : tr.width / Math.Max(1f, tr.height);
        if (aspect <= 0f || float.IsNaN(aspect) || float.IsInfinity(aspect))
            aspect = 1f;

        info = new SpriteInfo(native, u0, v0, u1, v1, aspect, (int)tr.width, (int)tr.height);
        return true;
    }
}
