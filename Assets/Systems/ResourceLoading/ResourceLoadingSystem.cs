using UnityEngine;
using Systems.ResourceLoading.Core;
using Systems.ResourceLoading.Providers;
using Systems.ResourceLoading.Managers;

namespace Systems.ResourceLoading
{
    /// <summary>
    /// Корневой класс для системы загрузки ресурсов.
    /// Инициализирует все компоненты и предоставляет единый доступ к ним.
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

        private void Start()
        {
            Initialize();
        }

        /// <summary>
        /// Инициализирует систему загрузки ресурсов.
        /// Вызывается автоматически при старте, но можно вызвать вручную.
        /// </summary>
        public async void Initialize()
        {
            if (IsInitialized)
            {
                Debug.LogWarning("[ResourceLoadingSystem] Уже инициализирована");
                return;
            }

            Debug.Log("[ResourceLoadingSystem] Начало инициализации...");

            // 1. Получаем ProjectAssetCache асинхронно с ожиданием готовности
            var assetCache = await ProjectAssetCache.GetInstanceAsync();
            
            if (assetCache == null)
            {
                Debug.LogError("[ResourceLoadingSystem] Не удалось получить ProjectAssetCache!");
                return;
            }
            
            // Ждем полной инициализации кэша
            while (!assetCache.IsInitialized)
            {
                await System.Threading.Tasks.Task.Yield();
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

            Debug.Log("[ResourceLoadingSystem] Инициализация завершена");
        }

        /// <summary>
        /// Асинхронно ожидает готовности системы.
        /// </summary>
        public async System.Threading.Tasks.Task WaitUntilReady()
        {
            if (!IsInitialized)
            {
                Initialize();
            }

            if (_resourceLoader != null && !_resourceLoader.IsInitialized)
            {
                await _resourceLoader.WaitUntilInitialized();
            }
        }
    }
}
