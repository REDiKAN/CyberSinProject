using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

public sealed class ProjectAssetCache : MonoBehaviour
{
    public const string PreloadLabel = "project-preload";
    public const string GuidMapAddress = "Config/ProjectGuidMap";

    private static ProjectAssetCache _instance;

    private readonly Dictionary<string, UnityEngine.Object> _assetsByAddress = new(StringComparer.Ordinal);
    private readonly Dictionary<Type, List<UnityEngine.Object>> _assetsByType = new();
    private readonly HashSet<Type> _fullyIndexedTypes = new();
    private readonly List<AsyncOperationHandle> _handles = new();

    private ProjectGuidMap _guidMap;
    private bool _isInitializing;

    public static ProjectAssetCache Instance
    {
        get
        {
            EnsureInstance();
            return _instance;
        }
    }

    public bool IsInitialized { get; private set; }

    public event Action Initialized;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        EnsureInstance();
        _instance.BeginInitialize();
    }

    private static void EnsureInstance()
    {
        if (_instance != null)
        {
            return;
        }

        var go = new GameObject(nameof(ProjectAssetCache));
        DontDestroyOnLoad(go);
        _instance = go.AddComponent<ProjectAssetCache>();
    }

    public void BeginInitialize()
    {
        if (IsInitialized || _isInitializing)
        {
            return;
        }

        StartCoroutine(InitializeCoroutine());
    }

    public IEnumerator WaitUntilInitialized()
    {
        BeginInitialize();

        while (!IsInitialized)
        {
            yield return null;
        }
    }

    public T GetAsset<T>(string address) where T : UnityEngine.Object
    {
        if (string.IsNullOrWhiteSpace(address))
        {
            return null;
        }

        if (_assetsByAddress.TryGetValue(address, out var asset))
        {
            Debug.Log($"[ProjectAssetCache] GetAsset: Найдено в кэше '{address}' тип={asset?.GetType().Name}");
            return asset as T;
        }

        Debug.Log($"[ProjectAssetCache] GetAsset: Загрузка '{address}' тип={typeof(T).Name}");
        return LoadAssetSync<T>(address);
    }

    public T GetAssetByGuid<T>(string guid) where T : UnityEngine.Object
    {
        if (_guidMap == null || string.IsNullOrWhiteSpace(guid))
        {
            return null;
        }

        return _guidMap.TryGetAddress(guid, out var address) ? GetAsset<T>(address) : null;
    }

    public IReadOnlyList<T> GetAssetsOfType<T>() where T : UnityEngine.Object
    {
        EnsureAssetsOfTypeLoaded<T>();

        if (_assetsByType.TryGetValue(typeof(T), out var assets))
        {
            var result = new List<T>(assets.Count);
            foreach (var asset in assets)
            {
                if (asset is T typed)
                {
                    result.Add(typed);
                }
            }

            return result;
        }

        return Array.Empty<T>();
    }

    private IEnumerator InitializeCoroutine()
    {
        _isInitializing = true;

        var guidMapHandle = Addressables.LoadAssetAsync<ProjectGuidMap>(GuidMapAddress);
        yield return guidMapHandle;
        if (guidMapHandle.Status == AsyncOperationStatus.Succeeded)
        {
            _guidMap = guidMapHandle.Result;
            _handles.Add(guidMapHandle);
        }
        else
        {
            Debug.LogWarning($"[{nameof(ProjectAssetCache)}] Failed to load guid map at '{GuidMapAddress}'.");
        }

        IsInitialized = true;
        _isInitializing = false;
        Initialized?.Invoke();

        StartCoroutine(WarmupPreloadAssetsCoroutine());
    }

    private void CacheAsset(string address, UnityEngine.Object asset)
    {
        _assetsByAddress[address] = asset;

        var type = asset.GetType();
        if (!_assetsByType.TryGetValue(type, out var assets))
        {
            assets = new List<UnityEngine.Object>();
            _assetsByType[type] = assets;
        }

        assets.Add(asset);
    }

    private T LoadAssetSync<T>(string address) where T : UnityEngine.Object
    {
        Debug.Log($"[ProjectAssetCache] LoadAssetSync: Вызов Addressables.LoadAssetAsync для '{address}'");
        var handle = Addressables.LoadAssetAsync<T>(address);
        var asset = handle.WaitForCompletion();
        if (handle.Status != AsyncOperationStatus.Succeeded || asset == null)
        {
            Debug.LogError($"[ProjectAssetCache] LoadAssetSync: Ошибка загрузки '{address}'. Статус={handle.Status}, asset={(asset != null ? "OK" : "NULL")}");
            if (handle.IsValid())
            {
                Addressables.Release(handle);
            }

            if (typeof(T) == typeof(Sprite))
            {
                Debug.Log($"[ProjectAssetCache] LoadAssetSync: Попытка fallback для Sprite '{address}'");
                var sprite = LoadSpriteFallback(address);
                if (sprite != null)
                {
                    CacheAsset(address, sprite);
                    return sprite as T;
                }
                Debug.LogError($"[ProjectAssetCache] LoadAssetSync: Fallback тоже вернул NULL для '{address}'");
            }

            return null;
        }

        Debug.Log($"[ProjectAssetCache] LoadAssetSync: Успешно загружено '{address}', кэшируем.");
        CacheAsset(address, asset);
        _handles.Add(handle);
        return asset;
    }

    private void EnsureAssetsOfTypeLoaded<T>() where T : UnityEngine.Object
    {
        var targetType = typeof(T);
        if (_fullyIndexedTypes.Contains(targetType) || _guidMap == null)
        {
            return;
        }

        foreach (var entry in _guidMap.GetEntriesForType<T>())
        {
            if (string.IsNullOrWhiteSpace(entry.Address) || _assetsByAddress.ContainsKey(entry.Address))
            {
                continue;
            }

            LoadAssetSync<T>(entry.Address);
        }

        _fullyIndexedTypes.Add(targetType);
    }

    private Sprite LoadSpriteFallback(string address)
    {
        var subAssetHandle = Addressables.LoadAssetsAsync<Sprite>(address, null);
        var subAssets = subAssetHandle.WaitForCompletion();
    
        if (subAssetHandle.Status == AsyncOperationStatus.Succeeded && subAssets != null)
        {
            // Переименовали переменную цикла в 'subSprite', чтобы избежать конфликта
            foreach (var subSprite in subAssets) 
            {
                if (subSprite != null)
                {
                    _handles.Add(subAssetHandle);
                    return subSprite;
                }
            }
        }
    
        if (subAssetHandle.IsValid())
        {
            Addressables.Release(subAssetHandle);
        }

        var textureHandle = Addressables.LoadAssetAsync<Texture2D>(address);
        var texture = textureHandle.WaitForCompletion();
    
        if (textureHandle.Status != AsyncOperationStatus.Succeeded || texture == null)
        {
            if (textureHandle.IsValid())
            {
                Addressables.Release(textureHandle);
            }
            return null;
        }
    
        _handles.Add(textureHandle);
    
        // Здесь имя 'sprite' свободно для использования
        var sprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, texture.width, texture.height),
            new Vector2(0.5f, 0.5f),
            100f);
        
        return sprite;
    }

    private IEnumerator WarmupPreloadAssetsCoroutine()
    {
        var preloadHandle = Addressables.LoadResourceLocationsAsync(PreloadLabel);
        yield return preloadHandle;
        if (preloadHandle.Status != AsyncOperationStatus.Succeeded)
        {
            Debug.LogWarning($"[{nameof(ProjectAssetCache)}] Failed to query preload label '{PreloadLabel}'.");
            Addressables.Release(preloadHandle);
            yield break;
        }

        var locations = preloadHandle.Result?.ToList();
        Addressables.Release(preloadHandle);

        if (locations == null)
        {
            yield break;
        }

        foreach (var location in locations)
        {
            if (string.IsNullOrWhiteSpace(location.PrimaryKey) || _assetsByAddress.ContainsKey(location.PrimaryKey))
            {
                continue;
            }

            var loadHandle = Addressables.LoadAssetAsync<UnityEngine.Object>(location.PrimaryKey);
            yield return loadHandle;
            if (loadHandle.Status != AsyncOperationStatus.Succeeded || loadHandle.Result == null)
            {
                Debug.LogWarning($"[{nameof(ProjectAssetCache)}] Failed to preload '{location.PrimaryKey}'.");
                if (loadHandle.IsValid())
                {
                    Addressables.Release(loadHandle);
                }

                continue;
            }

            CacheAsset(location.PrimaryKey, loadHandle.Result);
            _handles.Add(loadHandle);
        }
    }

    private void OnDestroy()
    {
        foreach (var handle in _handles)
        {
            if (handle.IsValid())
            {
                Addressables.Release(handle);
            }
        }

        _handles.Clear();
    }
}
