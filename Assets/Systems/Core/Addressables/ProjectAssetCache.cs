using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

[DefaultExecutionOrder(-1000)]
public sealed class ProjectAssetCache : MonoBehaviour
{
    public const string PreloadLabel = "project-preload";
    public const string GuidMapAddress = "Config/ProjectGuidMap";

    private static ProjectAssetCache _instance;
    private static bool _isShuttingDown = false; // Важно: сброс при старте
    private static TaskCompletionSource<bool> _initTaskSource;

    private readonly Dictionary<string, UnityEngine.Object> _assetsByAddress = new(StringComparer.Ordinal);
    private readonly Dictionary<Type, List<UnityEngine.Object>> _assetsByType = new();
    private readonly List<AsyncOperationHandle> _handles = new();
    
    private ProjectGuidMap _guidMap;
    public bool IsInitialized { get; private set; }
    public event Action Initialized;

    // ЭТОТ МЕТОД ОЧИЩАЕТ ПАМЯТЬ ПЕРЕД КАЖДЫМ ЗАПУСКОМ В РЕДАКТОРЕ
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        _isShuttingDown = false;
        _instance = null;
        _initTaskSource = null;
    }

    public static ProjectAssetCache Instance
    {
        get
        {
            if (_isShuttingDown) return null;
            if (_instance == null)
            {
                _instance = FindObjectOfType<ProjectAssetCache>();
                if (_instance == null && Application.isPlaying)
                {
                    var go = new GameObject("[ProjectAssetCache]");
                    _instance = go.AddComponent<ProjectAssetCache>();
                    DontDestroyOnLoad(go);
                }
            }
            return _instance;
        }
    }

    public static async Task<ProjectAssetCache> GetInstanceAsync()
    {
        var inst = Instance;
        if (inst == null) return null;
        if (!inst.IsInitialized) await inst.InitializeAsync();
        return inst;
    }

    private void Awake()
    {
        if (_instance != null && _instance != this) { Destroy(gameObject); return; }
        _instance = this;
        _isShuttingDown = false; // На всякий случай
        DontDestroyOnLoad(gameObject);
    }

    public void BeginInitialize() { _ = InitializeAsync(); }

    public async Task InitializeAsync()
    {
        if (IsInitialized) return;
        if (_initTaskSource != null) { await _initTaskSource.Task; return; }

        _initTaskSource = new TaskCompletionSource<bool>();
        Debug.Log("[ProjectAssetCache] Начало инициализации...");

        try
        {
            var handle = Addressables.LoadAssetAsync<ProjectGuidMap>(GuidMapAddress);
            _handles.Add(handle);
            _guidMap = await handle.Task;

            await PreloadByLabelAsync(PreloadLabel);

            IsInitialized = true;
            _initTaskSource.SetResult(true);
            Initialized?.Invoke();
            Debug.Log("[ProjectAssetCache] Инициализация завершена.");
        }
        catch (Exception e)
        {
            Debug.LogError($"[ProjectAssetCache] Ошибка: {e.Message}");
            _initTaskSource.SetException(e);
        }
    }

    public IEnumerator WaitUntilInitialized()
    {
        if (IsInitialized) yield break;
        var task = InitializeAsync();
        while (!task.IsCompleted) yield return null;
    }

    public T GetAsset<T>(string address) where T : UnityEngine.Object
    {
        if (string.IsNullOrEmpty(address)) return null;
        if (_assetsByAddress.TryGetValue(address, out var asset)) return asset as T;
        return null; 
    }

    public async Task<T> GetAssetAsync<T>(string address) where T : UnityEngine.Object
    {
        if (string.IsNullOrEmpty(address)) return null;
        if (_assetsByAddress.TryGetValue(address, out var cachedAsset)) return cachedAsset as T;

        try {
            var handle = Addressables.LoadAssetAsync<T>(address);
            _handles.Add(handle);
            T asset = await handle.Task;
            if (handle.Status == AsyncOperationStatus.Succeeded)
            {
                CacheAsset(address, asset);
                return asset;
            }
        } catch { }
        return null;
    }

    public T GetAssetByGuid<T>(string guid) where T : UnityEngine.Object
    {
        if (_guidMap == null || string.IsNullOrEmpty(guid)) return null;
        return _guidMap.TryGetAddress(guid, out var address) ? GetAsset<T>(address) : null;
    }

    public List<T> GetAssetsOfType<T>() where T : UnityEngine.Object
    {
        var type = typeof(T);
        if (_assetsByType.TryGetValue(type, out var list))
        {
            return list.Cast<T>().ToList();
        }
        // Если в списке пусто, попробуем поискать среди уже загруженных ассетов по-другому
        return _assetsByAddress.Values.OfType<T>().ToList();
    }

    private void CacheAsset(string address, UnityEngine.Object asset)
    {
        if (asset == null) return;
        _assetsByAddress[address] = asset;
        var type = asset.GetType();
        if (!_assetsByType.TryGetValue(type, out var list)) { list = new List<UnityEngine.Object>(); _assetsByType[type] = list; }
        if (!list.Contains(asset)) list.Add(asset);
    }

    private async Task PreloadByLabelAsync(string label)
    {
        var locationsHandle = Addressables.LoadResourceLocationsAsync(label);
        var locations = await locationsHandle.Task;
        if (locationsHandle.Status == AsyncOperationStatus.Succeeded)
        {
            foreach (var location in locations) await GetAssetAsync<UnityEngine.Object>(location.PrimaryKey);
        }
        Addressables.Release(locationsHandle);
    }

    private void OnDestroy()
    {
        if (_instance == this)
        {
            _instance = null;
            _initTaskSource = null;
            foreach (var h in _handles) if (h.IsValid()) Addressables.Release(h);
            _handles.Clear();
        }
    }

    private void OnApplicationQuit()
    {
        _isShuttingDown = true;
    }

    public async Task LoadAssetsByTypeAsync<T>() where T : UnityEngine.Object
{
    if (_guidMap == null) return;
    
    // Получаем все адреса для этого типа из карты GUID
    var entries = _guidMap.GetEntriesForType<T>();
    foreach (var entry in entries)
    {
        await GetAssetAsync<T>(entry.Address);
    }
}
}