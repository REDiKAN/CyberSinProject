using System.Collections;
using System.Threading.Tasks;
using Systems.ResourceLoading;
using Systems.ResourceLoading.Managers;
using UnityEngine;
using UnityEngine.UIElements;

namespace Systems.ResourceLoading.UI
{
    /// <summary>
    /// Контроллер загрузочного экрана.
    /// Отображает прогресс загрузки ресурсов перед началом игры/сцены.
    /// </summary>
    public class LoadingScreenController : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private UIDocument loadingScreenDocument;

        [Header("Настройки")]
        [Tooltip("Минимальное время показа экрана загрузки (сек)")]
        [SerializeField] private float minDisplayTime = 1.0f;

        private VisualElement _rootElement;
        private VisualElement _progressBar;
        private Label _progressLabel;
        private Label _statusLabel;

        private bool _isLoadingComplete;
        private float _displayStartTime;

        private void Awake()
        {
            if (loadingScreenDocument == null)
            {
                Debug.LogError("[LoadingScreenController] UIDocument не назначен!");
                enabled = false;
                return;
            }

            _rootElement = loadingScreenDocument.rootVisualElement;
            
            // Находим элементы прогресс-бара
            _progressBar = _rootElement.Q<VisualElement>("ProgressBar");
            _progressLabel = _rootElement.Q<Label>("ProgressLabel");
            _statusLabel = _rootElement.Q<Label>("StatusLabel");

            // Скрываем экран изначально
            _rootElement.style.display = DisplayStyle.None;
        }

        /// <summary>
        /// Запускает процесс загрузки сцены.
        /// </summary>
        public async void StartLoadingScene(string[] assetAddresses)
        {
            Debug.Log("[LoadingScreenController] Начало загрузки сцены...");
            
            // Показываем экран загрузки
            Show();

            // Ждём инициализации системы загрузки
            await ResourceLoadingSystem.Instance.WaitUntilReady();

            // Загружаем ресурсы через SceneManager
            var sceneManager = ResourceLoadingSystem.Instance.SceneMgr;
            
            while (!sceneManager.IsLoading && sceneManager.LoadingProgress < 0.01f)
            {
                await Task.Delay(100);
            }

            // Обновляем прогресс во время загрузки
            while (sceneManager.IsLoading || sceneManager.LoadingProgress < 0.99f)
            {
                UpdateProgress(sceneManager.LoadingProgress, $"Загрузка ресурсов... {sceneManager.LoadingProgress:P0}");
                await Task.Delay(50);
            }

            // Гарантируем минимальное время показа
            _displayStartTime = Time.time;
            while (Time.time - _displayStartTime < minDisplayTime)
            {
                await Task.Delay(50);
            }

            // Скрываем экран
            Hide();
            
            Debug.Log("[LoadingScreenController] Загрузка завершена");
        }

        /// <summary>
        /// Запускает демо-загрузку для тестирования.
        /// </summary>
        public async void StartDemoLoading()
        {
            Show();
            
            await ResourceLoadingSystem.Instance.WaitUntilReady();

            // Имитация загрузки
            for (int i = 0; i <= 100; i += 5)
            {
                UpdateProgress(i / 100f, $"Демо загрузка... {i}%");
                await Task.Delay(100);
            }

            await Task.Delay((int)(minDisplayTime * 1000));
            Hide();
        }

        private void Show()
        {
            _rootElement.style.display = DisplayStyle.Flex;
            _isLoadingComplete = false;
        }

        private void Hide()
        {
            _isLoadingComplete = true;
            _rootElement.style.display = DisplayStyle.None;
        }

        private void UpdateProgress(float progress, string status)
        {
            if (_progressBar != null)
            {
                _progressBar.style.width = Length.Percent(progress * 100);
            }

            if (_progressLabel != null)
            {
                _progressLabel.text = $"{progress:P0}";
            }

            if (_statusLabel != null)
            {
                _statusLabel.text = status;
            }
        }
    }
}
