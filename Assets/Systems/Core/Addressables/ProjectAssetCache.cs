using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

/// <summary>
/// Централизованная система кэширования ассетов на основе Addressables.
/// Использует паттерн Async Singleton для гарантии корректной инициализации.
/// </summary>
[DefaultExecutionOrder(-1000)]
public sealed class ProjectAssetCache : MonoBehaviour
{
    public const string PreloadLabel = "project-preload";
    public const string GuidMapAddress = "Config/ProjectGuidMap";

    private static ProjectAssetCache _instance;
    private static bool _isShuttingDown;
    private static TaskCompletionSource<ProjectAssetCache> _initializationTcs;

    private readonly Dictionary<string, UnityEngine.Object> _assetsByAddress = new(StringComparer.Ordinal);
    private readonly Dictionary<Type, List<UnityEngine.Object>> _assetsByType = new();
    private readonly HashSet<Type> _fullyIndexedTypes = new();
    private readonly List<AsyncOperationHandle> _handles = new();
    private ProjectGuidMap _guidMap;
    private bool _isInitializing;

    /// <summary>
    /// Асинхронное получение инстанса с ожиданием инициализации.
    /// Это предпочтительный способ получения доступа к кэшу в современном коде.
    /// </summary>
    public static async Task<ProjectAssetCache> GetInstanceAsync()
    {
        if (_isShuttingDown) return null;
        
        // Если уже есть инициализированный инстанс - возвращаем сразу
        if (_instance != null && _instance.IsInitialized)
            return _instance;
        
        // Если идёт инициализация - ждём её завершения
        if (_initializationTcs != null)
            return await _initializationTcs.Task;
        
        // Если инстанс есть но не инициализирован - запускаем инициализацию
        if (_instance != null)
        {
            _instance.BeginInitialize();
            if (_initializationTcs != null)
                return await _initializationTcs.Task;
            return _instance;
        }
        
        // Инстанса нет - ищем на сцене или создаём
        _instance = FindObjectOfType<ProjectAssetCache>();
        if (_instance == null && !_isShuttingDown && Application.isPlaying)
        {
            var go = new GameObject("[ProjectAssetCache]");
            _instance = go.AddComponent<ProjectAssetCache>();
            go.hideFlags = HideFlags.HideAndDontSave;
            DontDestroyOnLoad(go);
        }
        
        if (_instance != null && Application.isPlaying)
        {
            _instance.BeginInitialize();
            if (_initializationTcs != null)
                return await _initializationTcs.Task;
        }
        
        return _instance;
    }

    /// <summary>
    /// Синхронный доступ к инстансу (legacy, может вернуть null если не готов).
    /// Для нового кода используйте GetInstanceAsync().
    /// </summary>
    public static ProjectAssetCache Instance
    {
        get
        {
            if (_isShuttingDown) return null;
            
            if (_instance == null)
            {
                _instance = FindObjectOfType<ProjectAssetCache>();
                if (_instance == null && !_isShuttingDown && Application.isPlaying)
                {
                    var go = new GameObject("[ProjectAssetCache]");
                    _instance = go.AddComponent<ProjectAssetCache>();
                    go.hideFlags = HideFlags.HideAndDontSave;
                    DontDestroyOnLoad(go);
                    _instance.BeginInitialize();
                }
            }
            return _instance;
        }
    }

    public bool IsInitialized { get; private set; }
    public event Action Initialized;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        // Полный сброс состояния перед запуском - критически важно для повторных запусков в редакторе
        _isShuttingDown = false;
        _instance = null;
        _initializationTcs = null;
    }

    private void Awake()
    {
        if (_instance != null && _instance != this) 
        { 
            Destroy(gameObject); 
            return; 
        }
        
        _instance = this;
        
        // Сбрасываем флаг shutting down при создании объекта
        _isShuttingDown = false;
        
        // Настраиваем объект для работы между сценами
        gameObject.hideFlags = HideFlags.HideAndDontSave;
        DontDestroyOnLoad(gameObject);
        
        if (!IsInitialized && Application.isPlaying && !_isInitializing)
        {
            BeginInitialize();
        }
    }

    public void BeginInitialize()
    {
        if (IsInitialized || _isInitializing || !Application.isPlaying) return;
        
        // Создаём TaskCompletionSource для отслеживания инициализации
        _initializationTcs = new TaskCompletionSource<ProjectAssetCache>();
        
        StartCoroutine(InitializeCoroutine());
    }

    public IEnumerator WaitUntilInitialized()
    {
        BeginInitialize();
        while (!IsInitialized) yield return null;
    }

    public T GetAsset<T>(string address) where T : UnityEngine.Object
    {
        if (string.IsNullOrWhiteSpace(address)) return null;
        if (_assetsByAddress.TryGetValue(address, out var asset)) return asset as T;
        if (!Application.isPlaying) return null;
        return LoadAssetSync<T>(address);
    }

    public T GetAssetByGuid<T>(string guid) where T : UnityEngine.Object
    {
        if (_guidMap == null || string.IsNullOrWhiteSpace(guid)) return null;
        return _guidMap.TryGetAddress(guid, out var address) ? GetAsset<T>(address) : null;
    }

    public IReadOnlyList<T> GetAssetsOfType<T>() where T : UnityEngine.Object
    {
        EnsureAssetsOfTypeLoaded<T>();
        return _assetsByType.TryGetValue(typeof(T), out var assets) 
            ? assets.OfType<T>().ToList() 
            : Array.Empty<T>();
    }

    private IEnumerator InitializeCoroutine()
    {
        _isInitializing = true;
        
        try
        {
            var handle = Addressables.LoadAssetAsync<ProjectGuidMap>(GuidMapAddress);
            yield return handle;

            if (handle.Status == AsyncOperationStatus.Succeeded)
            {
                _guidMap = handle.Result;
                _handles.Add(handle);
            }
            else
            {
                Debug.LogWarning($"[{nameof(ProjectAssetCache)}] Failed to load guid map.");
            }

            IsInitialized = true;
            _isInitializing = false;
            
            // Сообщаем ожидающим задачам об успешной инициализации
            _initializationTcs?.TrySetResult(this);
            Initialized?.Invoke();
            
            StartCoroutine(WarmupPreloadAssetsCoroutine());
        }
        catch (Exception e)
        {
            Debug.LogError($"[{nameof(ProjectAssetCache)}] Initialization failed: {e.Message}");
            _initializationTcs?.TrySetException(e);
            _isInitializing = false;
        }
    }

    private void CacheAsset(string address, UnityEngine.Object asset)
    {
        _assetsByAddress[address] = asset;
        var type = asset.GetType();
        if (!_assetsByType.TryGetValue(type, out var list)) _assetsByType[type] = list = new();
        list.Add(asset);
    }

    private T LoadAssetSync<T>(string address) where T : UnityEngine.Object
    {
        var handle = Addressables.LoadAssetAsync<T>(address);
        var asset = handle.WaitForCompletion();
        if (handle.Status != AsyncOperationStatus.Succeeded || asset == null)
        {
            Debug.LogError($"[ProjectAssetCache] Failed to load '{address}'");
            if (handle.IsValid()) Addressables.Release(handle);
            return null;
        }
        CacheAsset(address, asset);
        _handles.Add(handle);
        return asset;
    }

    private void EnsureAssetsOfTypeLoaded<T>() where T : UnityEngine.Object
    {
        var type = typeof(T);
        if (_fullyIndexedTypes.Contains(type) || _guidMap == null) return;
        foreach (var entry in _guidMap.GetEntriesForType<T>())
        {
            if (!string.IsNullOrWhiteSpace(entry.Address) && !_assetsByAddress.ContainsKey(entry.Address))
                LoadAssetSync<T>(entry.Address);
        }
        _fullyIndexedTypes.Add(type);
    }

    private IEnumerator WarmupPreloadAssetsCoroutine()
    {
        var handle = Addressables.LoadResourceLocationsAsync(PreloadLabel);
        yield return handle;
        if (handle.Status != AsyncOperationStatus.Succeeded) 
        { 
            Addressables.Release(handle); 
            yield break; 
        }

        var locations = handle.Result;
        Addressables.Release(handle);
        if (locations == null) yield break;

        foreach (var loc in locations)
        {
            if (string.IsNullOrWhiteSpace(loc.PrimaryKey) || _assetsByAddress.ContainsKey(loc.PrimaryKey)) continue;
            var loadHandle = Addressables.LoadAssetAsync<UnityEngine.Object>(loc.PrimaryKey);
            yield return loadHandle;
            if (loadHandle.Status == AsyncOperationStatus.Succeeded && loadHandle.Result != null)
            {
                CacheAsset(loc.PrimaryKey, loadHandle.Result);
                _handles.Add(loadHandle);
            }
            else if (loadHandle.IsValid()) Addressables.Release(loadHandle);
        }
    }

    private void OnDestroy()
    {
        if (_instance == this) 
        {
            _instance = null;
        }
        
        // Выгружаем все загруженные ассеты при уничтожении
        foreach (var h in _handles) 
        {
            if (h.IsValid()) Addressables.Release(h);
        }
        _handles.Clear();
        
        // Сбрасываем TCS чтобы новые запросы могли запустить новую инициализацию
        _initializationTcs = null;
    }

    private void OnApplicationQuit() 
    {
        _isShuttingDown = true;
    }
}