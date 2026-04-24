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
    private static bool _isShuttingDown = false;
    private static TaskCompletionSource<bool> _initTaskSource;

    private readonly Dictionary<string, UnityEngine.Object> _assetsByAddress = new(StringComparer.Ordinal);
    private readonly Dictionary<Type, List<UnityEngine.Object>> _assetsByType = new();
    
    // Кэш для активных задач загрузки (чтобы не грузить одно и то же дважды одновременно)
    private readonly Dictionary<string, Task> _loadingTasks = new();
    private readonly List<AsyncOperationHandle> _handles = new();
    
    private ProjectGuidMap _guidMap;
    public bool IsInitialized { get; private set; }
    public event Action Initialized;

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
        _isShuttingDown = false;
        DontDestroyOnLoad(gameObject);
    }

    public async Task InitializeAsync()
    {
        if (IsInitialized) return;
        if (_initTaskSource != null) { await _initTaskSource.Task; return; }

        _initTaskSource = new TaskCompletionSource<bool>();
        Debug.Log("[ProjectAssetCache] >>> Начинаю быструю инициализацию...");

        try
        {
            // 1. Загружаем карту GUID
            var handle = Addressables.LoadAssetAsync<ProjectGuidMap>(GuidMapAddress);
            _handles.Add(handle);
            _guidMap = await handle.Task;

            // 2. Параллельная предзагрузка по метке
            await PreloadByLabelAsync(PreloadLabel);

            IsInitialized = true;
            _initTaskSource.SetResult(true);
            Initialized?.Invoke();
            Debug.Log("[ProjectAssetCache] <<< Инициализация завершена.");
        }
        catch (Exception e)
        {
            Debug.LogError($"[ProjectAssetCache] Ошибка: {e.Message}");
            _initTaskSource.SetException(e);
        }
    }

    public async Task<T> GetAssetAsync<T>(string address) where T : UnityEngine.Object
    {
        if (string.IsNullOrEmpty(address)) return null;

        // Если уже в кэше — отдаем сразу
        if (_assetsByAddress.TryGetValue(address, out var cachedAsset))
            return cachedAsset as T;

        // Если ассет ПРЯМО СЕЙЧАС грузится — ждем уже запущенную задачу
        if (_loadingTasks.TryGetValue(address, out var loadingTask))
            return await (Task<T>)loadingTask;

        // Иначе запускаем новую загрузку
        var tcs = new TaskCompletionSource<T>();
        _loadingTasks[address] = tcs.Task;

        try
        {
            var handle = Addressables.LoadAssetAsync<T>(address);
            _handles.Add(handle);
            T asset = await handle.Task;

            if (handle.Status == AsyncOperationStatus.Succeeded)
            {
                CacheAsset(address, asset);
                tcs.SetResult(asset);
            }
            else
            {
                tcs.SetResult(null);
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"[ProjectAssetCache] Ошибка загрузки {address}: {e.Message}");
            tcs.SetResult(null);
        }
        finally
        {
            _loadingTasks.Remove(address);
        }

        return await tcs.Task;
    }

    public async Task LoadAssetsByTypeAsync<T>() where T : UnityEngine.Object
    {
        if (_guidMap == null) return;
        
        var entries = _guidMap.GetEntriesForType<T>();
        if (entries == null || !entries.Any()) return;

        Debug.Log($"[ProjectAssetCache] Параллельная загрузка типа {typeof(T).Name} ({entries.Count()} шт.)");

        // Создаем список задач для ПАРАЛЛЕЛЬНОГО запуска
        var tasks = entries
            .Where(e => !string.IsNullOrEmpty(e.Address))
            .Select(entry => GetAssetAsync<T>(entry.Address))
            .ToList();

        // Ждем выполнения всей пачки
        await Task.WhenAll(tasks);
    }

    private async Task PreloadByLabelAsync(string label)
    {
        var locationsHandle = Addressables.LoadResourceLocationsAsync(label);
        var locations = await locationsHandle.Task;
        
        if (locationsHandle.Status == AsyncOperationStatus.Succeeded && locations.Count > 0)
        {
            Debug.Log($"[ProjectAssetCache] Предзагрузка метки '{label}' ({locations.Count} ассетов) параллельно...");
            
            // Запускаем все загрузки одновременно
            var tasks = locations.Select(loc => GetAssetAsync<UnityEngine.Object>(loc.PrimaryKey));
            await Task.WhenAll(tasks);
        }
        Addressables.Release(locationsHandle);
    }

    // --- Методы совместимости ---

    public T GetAsset<T>(string address) where T : UnityEngine.Object => GetAssetInternal<T>(address);
    
    private T GetAssetInternal<T>(string address) where T : UnityEngine.Object
    {
        if (string.IsNullOrEmpty(address)) return null;
        return _assetsByAddress.TryGetValue(address, out var asset) ? asset as T : null;
    }

    public T GetAssetByGuid<T>(string guid) where T : UnityEngine.Object
    {
        if (_guidMap == null || string.IsNullOrEmpty(guid)) return null;
        return _guidMap.TryGetAddress(guid, out var address) ? GetAssetInternal<T>(address) : null;
    }

    public List<T> GetAssetsOfType<T>() where T : UnityEngine.Object
    {
        var type = typeof(T);
        if (_assetsByType.TryGetValue(type, out var list)) return list.Cast<T>().ToList();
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

    public IEnumerator WaitUntilInitialized()
    {
        if (IsInitialized) yield break;
        var task = InitializeAsync();
        while (!task.IsCompleted) yield return null;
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

    private void OnApplicationQuit() => _isShuttingDown = true;
}