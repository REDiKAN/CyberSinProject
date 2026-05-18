using System;
using CustomLogger;
using UnityEngine;
using Systems.ResourceLoading.Core;
using Systems.ResourceLoading.Providers;
using Systems.ResourceLoading.Managers;
using System.Threading.Tasks;
using Systems.Core.Addressables;

namespace Systems.ResourceLoading
{
    /// <summary>
    /// Корневой класс для системы загрузки ресурсов.
    /// Инициализирует все компоненты и предоставляет единый доступ к ним.
    /// Живёт в DontDestroyOnLoad.
    /// </summary>
    public class ResourceLoadingSystem : MonoBehaviour
    {
        private static ResourceLoadingSystem _instance;
        public static ResourceLoadingSystem Instance
        {
            get
            {
                if (_instance == null)
                {
                    var go = new GameObject(nameof(ResourceLoadingSystem));
                    DontDestroyOnLoad(go);
                    _instance = go.AddComponent<ResourceLoadingSystem>();
                }
                return _instance;
            }
        }

        // Основные компоненты
        private ProjectResourceLoader _resourceLoader;
        private NovelAssetProvider _novelProvider;
        private ChatAssetProvider _chatProvider;
        private SceneManager _sceneManager;

        // Публичные свойства для доступа извне
        public IResourceLoader ResourceLoader => _resourceLoader;
        public INovelAssetProvider NovelProvider => _novelProvider;
        public IChatAssetProvider ChatProvider => _chatProvider;
        public SceneManager SceneMgr => _sceneManager;

        public bool IsInitialized { get; private set; }

        private TaskCompletionSource<bool> _initTcs;

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            DontDestroyOnLoad(gameObject);
        }

        /// <summary>
        /// Инициализирует систему загрузки ресурсов.
        /// Идемпотентный: повторные вызовы возвращают тот же Task.
        /// </summary>
        public async Task InitializeAsync()
        {
            if (IsInitialized)
            {
                CUL.LogWarning("Уже инициализирована");
                return;
            }

            if (_initTcs != null)
            {
                await _initTcs.Task;
                return;
            }

            _initTcs = new TaskCompletionSource<bool>();
            CUL.Log("Начало инициализации...");

            try
            {
                // 1. Получаем ProjectAssetCache асинхронно с ожиданием готовности
                var assetCache = await ProjectAssetCache.GetInstanceAsync();

                if (assetCache == null)
                {
                    CUL.LogError("Не удалось получить ProjectAssetCache!");
                    _initTcs.SetResult(false);
                    return;
                }

                // Ждем полной инициализации кэша
                while (!assetCache.IsInitialized)
                {
                    await Task.Yield();
                }

                // 2. Создаём ResourceLoader
                _resourceLoader = new ProjectResourceLoader(assetCache);

                // 3. Создаём провайдеры
                _novelProvider = new NovelAssetProvider(_resourceLoader);
                _chatProvider = new ChatAssetProvider(_resourceLoader);

                // 4. Инициализируем SceneManager
                _sceneManager = SceneManager.Instance;
                _sceneManager.Initialize(_resourceLoader);

                IsInitialized = true;
                _initTcs.SetResult(true);
                CUL.Log("Инициализация завершена");
            }
            catch (Exception ex)
            {
                CUL.LogError($"Ошибка инициализации: {ex.Message}");
                _initTcs.SetResult(false);
            }
        }

        /// <summary>
        /// Асинхронно ожидает готовности системы.
        /// </summary>
        public async Task WaitUntilReady()
        {
            if (!IsInitialized)
            {
                await InitializeAsync();
            }

            if (_resourceLoader != null && !_resourceLoader.IsInitialized)
            {
                await _resourceLoader.WaitUntilInitialized();
            }
        }
    }
}