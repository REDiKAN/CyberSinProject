using CustomLogger;
using DialogueSystem.Editor.UI;
using UnityEngine.UIElements;

namespace Systems.UI.NavigationPanel
{
    /// <summary>
    /// Управляет боковой панелью навигации (Stats, Heart, Settings).
    /// </summary>
    public class NavigationPanelManager
    {
        private readonly UIManager _uiManager;
        private readonly VisualElement _container; // Сохраняем ссылку на контейнер
        
        private Button _statsButton;
        private Button _heartButton;
        private Button _settingsButton;

        public NavigationPanelManager(VisualElement root, UIManager uiManager)
        {
            _uiManager = uiManager;

            // Ищем контейнер панели и сохраняем его в поле
            _container = root.Q<VisualElement>("NavigationContainer");
            if (_container == null)
            {
                CUL.LogWarning("[NavigationPanelManager] NavigationContainer не найден в UI. Панель не будет работать.");
                return;
            }

            // Ищем и биндим кнопки
            _statsButton = ExtractButton(_container, "StatsButton");
            _heartButton = ExtractButton(_container, "HeartButton");
            _settingsButton = ExtractButton(_container, "SettingsButton");

            if (_statsButton != null) _statsButton.clicked += OnStatsClicked;
            if (_heartButton != null) _heartButton.clicked += OnHeartClicked;
            if (_settingsButton != null) _settingsButton.clicked += OnSettingsClicked;
        }

        public void Unregister()
        {
            if (_statsButton != null) _statsButton.clicked -= OnStatsClicked;
            if (_heartButton != null) _heartButton.clicked -= OnHeartClicked;
            if (_settingsButton != null) _settingsButton.clicked -= OnSettingsClicked;
        }

        #region Public API (Управление отображением и состоянием)

        /// <summary>
        /// Скрывает панель, но сохраняет её место в разметке (чтобы не сломать верстку).
        /// </summary>
        public void Hide()
        {
            if (_container != null)
            {
                _container.style.visibility = Visibility.Hidden;
            }
        }

        /// <summary>
        /// Показывает панель обратно.
        /// </summary>
        public void Show()
        {
            if (_container != null)
            {
                _container.style.visibility = Visibility.Visible;
            }
        }

        /// <summary>
        /// Делает панель неактивной (вешает класс inactive и отключает клики).
        /// </summary>
        public void Deactivate()
        {
            if (_container == null) return;

            _container.AddToClassList("inactive");
            SetButtonsPickingMode(PickingMode.Ignore); // Отключаем реакцию на мышь/тачи
        }

        /// <summary>
        /// Возвращает панель в активное состояние (убирает inactive и возвращает кликабельность).
        /// </summary>
        public void Activate()
        {
            if (_container == null) return;

            _container.RemoveFromClassList("inactive");
            SetButtonsPickingMode(PickingMode.Position); // Возвращаем стандартную реакцию
        }

        private void SetButtonsPickingMode(PickingMode mode)
        {
            if (_statsButton != null) _statsButton.pickingMode = mode;
            if (_heartButton != null) _heartButton.pickingMode = mode;
            if (_settingsButton != null) _settingsButton.pickingMode = mode;
        }

        #endregion

        #region Обработчики кликов

        private void OnSettingsClicked()
        {
            _uiManager?.SwitchScreen(GameScreen.PauseMenu);
        }

        private void OnStatsClicked()
        {
            CUL.Log("[NavigationPanel] Открытие Stats... (пока не реализовано)");
            // _uiManager?.SwitchScreen(GameScreen.Stats); 
        }

        private void OnHeartClicked()
        {
            CUL.Log("[NavigationPanel] Открытие Heart... (пока не реализовано)");
            // _uiManager?.SwitchScreen(GameScreen.Heart);
        }

        #endregion

        #region Вспомогательные методы

        /// <summary>
        /// Безопасно достает кнопку из <ui:Instance> шаблона.
        /// </summary>
        private Button ExtractButton(VisualElement container, string name)
        {
            var instanceElement = container.Q<VisualElement>(name);
            if (instanceElement == null) return null;

            return instanceElement as Button ?? instanceElement.Q<Button>();
        }

        #endregion
    }
}