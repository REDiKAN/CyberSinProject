using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UIElements;

/// <summary>
/// Универсальный контроллер для автоматической привязки кнопок к функциям через инспектор.
/// Позволяет настроить UI логику без написания кода.
/// </summary>
public class UIInteractionManager : MonoBehaviour
{
    [Header("Ссылки")]
    [Tooltip("Ссылка на UIManager для отслеживания смены экранов.")]
    [SerializeField] private UIManager uiManager;

    [Header("Настройки кнопок")]
    [Tooltip("Список кнопок и действий для них.")]
    [SerializeField] private List<ButtonBinding> buttonBindings = new List<ButtonBinding>();

    /// <summary>
    /// Структура для хранения информации о привязке (чтобы потом корректно отписаться).
    /// </summary>
    private struct ButtonSubscription
    {
        public Button ButtonElement;
        public Action Callback;
    }

    /// <summary>
    /// Список активных подписок. Нужен для отписки при смене экрана.
    /// </summary>
    private List<ButtonSubscription> _activeSubscriptions = new List<ButtonSubscription>();

    private void Awake()
    {
        // 1. Пытаемся найти UIManager автоматически, если он не назначен вручную
        if (uiManager == null)
        {
            // Сначала ищем на этом же объекте
            uiManager = GetComponent<UIManager>();
            
            // Если не нашли, ищем на родителях или вообще в сцене (менее надежно, но работает)
            if (uiManager == null)
            {
                uiManager = FindObjectOfType<UIManager>();
            }
        }

        if (uiManager == null)
        {
            Debug.LogError("UIInteractionManager: UIManager не найден!");
            return;
        }

        // Подписываемся на событие смены экрана и открытия оверлея
        uiManager.OnScreenChanged += HandleScreenChanged;
        uiManager.OnOverlayOpened += HandleScreenChanged;
    }

    private void OnDestroy()
    {
        if (uiManager != null)
        {
            uiManager.OnScreenChanged -= HandleScreenChanged;
            uiManager.OnOverlayOpened -= HandleScreenChanged;
        }

        // При уничтожении объекта обязательно отписываемся от всех кнопок
        UnbindAll();
    }

    /// <summary>
    /// Основной метод: вызывается UIManager'ом каждый раз, когда меняется экран.
    /// </summary>
    private void HandleScreenChanged(GameScreen screenType, VisualElement screenRoot)
    {
        UnbindAll();

        foreach (var binding in buttonBindings)
        {
            if (IsTargetScreen(binding, screenType))
            {
                // Ищем элемент по имени (это может быть сама кнопка или TemplateContainer)
                VisualElement namedElement = screenRoot.Q(binding.buttonName);
                Button foundButton = null;

                if (namedElement != null)
                {
                    // Проверяем, является ли сам найденный элемент кнопкой
                    foundButton = namedElement as Button;

                    // Если сам элемент не кнопка (например, контейнер), ищем кнопку внутри него
                    if (foundButton == null)
                    {
                        foundButton = namedElement.Q<Button>();
                    }
                }

                // Если кнопку нашли — привязываем действие
                if (foundButton != null)
                {
                    Action action = () => binding.onClick.Invoke();
                    foundButton.clicked += action;
                    
                    _activeSubscriptions.Add(new ButtonSubscription
                    {
                        ButtonElement = foundButton,
                        Callback = action
                    });
                }
                else
                {
                    // === НОВОЕ: Логируем ошибку если кнопка не найдена ===
                    string screenInfo = binding.targetScreens != null && binding.targetScreens.Length > 0 
                        ? string.Join(", ", binding.targetScreens) 
                        : "все экраны (глобальная)";
                    
                    Debug.LogError($"UIInteractionManager: Кнопка '{binding.buttonName}' не найдена на экране '{screenType}' (целевые экраны: {screenInfo}). " +
                                   $"Проверьте правильность имени в UXML и назначение кнопки в инспекторе.");
                }
            }
        }
    }

    /// <summary>
    /// Проверяет, должен ли этот биндинг работать на указанном экране.
    /// </summary>
    private bool IsTargetScreen(ButtonBinding binding, GameScreen currentScreen)
    {
        // Если список экранов пуст, считаем, что кнопка глобальная (ищем везде)
        if (binding.targetScreens == null || binding.targetScreens.Length == 0)
        {
            return true;
        }

        // Проверяем, есть ли текущий экран в списке разрешенных
        foreach (GameScreen screen in binding.targetScreens)
        {
            if (screen == currentScreen) return true;
        }

        return false;
    }

    /// <summary>
    /// Отписывает все активные кнопки и очищает список подписок.
    /// </summary>
    private void UnbindAll()
    {
        foreach (var subscription in _activeSubscriptions)
        {
            // Проверяем на null на случай, если UI был уничтожен отдельно
            if (subscription.ButtonElement != null && subscription.Callback != null)
            {
                subscription.ButtonElement.clicked -= subscription.Callback;
            }
        }

        _activeSubscriptions.Clear();
    }

    #region Nested Classes (Классы для Инспектора)

    /// <summary>
    /// Настройка одной кнопки.
    /// </summary>
    [Serializable]
    public class ButtonBinding
    {
        [Tooltip("Имя кнопки в UXML (поле Name в VisualElement).")]
        public string buttonName;

        [Tooltip("На каких экранах искать эту кнопку. " +
                 "Оставь пустым, чтобы искать на всех экранах.")]
        public GameScreen[] targetScreens;

        [Tooltip("Действие при нажатии. Перетащи объект (GameController) и выбери функцию.")]
        public UnityEvent onClick;
    }

    #endregion
}