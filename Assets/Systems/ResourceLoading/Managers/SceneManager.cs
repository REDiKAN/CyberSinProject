using System;
using System.Collections.Generic;
using Systems.ResourceLoading.Core;
using UnityEngine;

namespace Systems.ResourceLoading.Managers
{
    /// <summary>
    /// Менеджер ресурсов для управления загрузкой и выгрузкой ассетов сцены.
    /// Отвечает за ограничение использования памяти и предварительную загрузку.
    /// </summary>
    public class SceneManager : MonoBehaviour
    {
        private static SceneManager _instance;
        public static SceneManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    var go = new GameObject(nameof(SceneManager));
                    DontDestroyOnLoad(go);
                    _instance = go.AddComponent<SceneManager>();
                }
                return _instance;
            }
        }

        [Header("Настройки памяти")]
        [Tooltip("Максимальный процент оперативной памяти для использования (0.3 = 30%)")]
        [Range(0.1f, 0.9f)]
        [SerializeField] private float maxMemoryUsageRatio = 0.3f;

        [Tooltip("Лимит памяти в МБ для текущей сцены (0 = авто-расчёт)")]
        [SerializeField] private int sceneMemoryLimitMB = 0;

        private IResourceLoader _resourceLoader;
        private readonly HashSet<string> _loadedAssets = new();
        private readonly Queue<string> _loadingQueue = new();
        private long _currentSceneMemoryUsage = 0;

        public bool IsLoading { get; private set; }
        public float LoadingProgress { get; private set; } = 0f;

        public void Initialize(IResourceLoader resourceLoader)
        {
            _resourceLoader = resourceLoader;
        }

        /// <summary>
        /// Предварительная загрузка ресурсов для сцены.
        /// </summary>
        public async System.Threading.Tasks.Task PreloadSceneAsync(List<string> assetAddresses)
        {
            if (_resourceLoader == null || !_resourceLoader.IsInitialized)
            {
                Debug.LogError("[SceneManager] ResourceLoader не инициализирован");
                return;
            }

            IsLoading = true;
            LoadingProgress = 0f;
            _currentSceneMemoryUsage = 0;

            int totalAssets = assetAddresses.Count;
            int loadedCount = 0;

            foreach (var address in assetAddresses)
            {
                if (_loadedAssets.Contains(address))
                {
                    loadedCount++;
                    continue;
                }

                // Проверяем лимит памяти перед загрузкой
                if (!CanLoadMoreAssets())
                {
                    Debug.LogWarning($"[SceneManager] Достигнут лимит памяти. Пропускаем загрузку '{address}'");
                    continue;
                }

                // Загружаем ресурс (тип определяется по адресу или метаданным)
                var sprite = await _resourceLoader.LoadAsync<UnityEngine.Sprite>(address);
                if (sprite != null)
                {
                    _loadedAssets.Add(address);
                    _currentSceneMemoryUsage += GetAssetMemorySize(sprite);
                    loadedCount++;
                }

                LoadingProgress = (float)loadedCount / totalAssets;
            }

            IsLoading = false;
            LoadingProgress = 1f;

            Debug.Log($"[SceneManager] Загрузка сцены завершена. Использовано памяти: {_currentSceneMemoryUsage / 1024 / 1024} MB");
        }

        /// <summary>
        /// Выгружает ресурсы, которые больше не нужны.
        /// </summary>
        public void UnloadUnusedAssets(List<string> keepAddresses)
        {
            var toUnload = new List<string>();

            foreach (var address in _loadedAssets)
            {
                if (!keepAddresses.Contains(address))
                {
                    toUnload.Add(address);
                }
            }

            foreach (var address in toUnload)
            {
                // В Production здесь нужно вызывать Addressables.Release
                _loadedAssets.Remove(address);
            }

            Resources.UnloadUnusedAssets();
            _currentSceneMemoryUsage = 0;

            Debug.Log($"[SceneManager] Выгружено {toUnload.Count} неиспользуемых ассетов");
        }

        private bool CanLoadMoreAssets()
        {
            long maxMemoryBytes = GetMaxMemoryBytes();
            return _currentSceneMemoryUsage < maxMemoryBytes;
        }

        private long GetMaxMemoryBytes()
        {
            if (sceneMemoryLimitMB > 0)
            {
                return sceneMemoryLimitMB * 1024 * 1024;
            }

            // Авто-расчёт: 30% от физической памяти
            long physicalMemory = SystemInfo.systemMemorySize * 1024 * 1024;
            return (long)(physicalMemory * maxMemoryUsageRatio);
        }

        private long GetAssetMemorySize(UnityEngine.Object asset)
        {
            // Приблизительный расчёт размера текстуры
            if (asset is Sprite sprite)
            {
                if (sprite.texture != null)
                {
                    int width = sprite.texture.width;
                    int height = sprite.texture.height;
                    // RGBA32 = 4 байта на пиксель
                    return width * height * 4;
                }
            }

            // Для других типов - заглушка
            return 1024 * 1024; // 1 MB по умолчанию
        }
    }
}
