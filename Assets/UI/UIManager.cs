using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UIElements;

/// <summary>
/// Перечисление всех игровых экранов, доступных для переключения.
/// </summary>
public enum GameScreen
{
    /// <summary>Экран чата (основной игровой экран).</summary>
    Chat,

    /// <summary>Экран новеллы (альтернативный режим отображения).</summary>
    Novell,

    /// <summary>Главное меню игры.</summary>
    MainMenu,

    /// <summary>Экран настроек (оверлей).</summary>
    Settings,

    Room
}

/// <summary>
/// Система управления пользовательским интерфейсом.
/// Обеспечивает предзагрузку всех экранов, переключение с анимацией затемнения
/// для основных экранов и работу оверлеев для всплывающих окон.
/// Генерирует события для всех изменений состояния UI.
/// </summary>
public class UIManager : MonoBehaviour
{
    #region Константы
    /// <summary>Имя элемента черной шторки в UXML.</summary>
    private const string BLACK_SCREEN_NAME = "BlackScreen";

    #endregion

    #region Сериализуемые поля (Inspector)

    [FormerlySerializedAs("Main Document")]
    [Header("UI Documents")]
    [Tooltip("Основной компонент UIDocument на сцене.")]
    [SerializeField] private UIDocument _mainDocument;

    [FormerlySerializedAs("Chat Uxml")]
    [Header("Screen Assets")]
    [Tooltip("UXML ассет экрана чата.")]
    [SerializeField] private VisualTreeAsset _chatUxml;

    [FormerlySerializedAs("Novell Uxml")]
    [Tooltip("UXML ассет экрана новеллы.")]
    [SerializeField] private VisualTreeAsset _novellUxml;

    [FormerlySerializedAs("Main Menu Uxml")]
    [Tooltip("UXML ассет главного меню.")]
    [SerializeField] private VisualTreeAsset _mainMenuUxml;

    [FormerlySerializedAs("Settings Uxml")]
    [Tooltip("UXML ассет экрана настроек.")]
    [SerializeField] private VisualTreeAsset _settingsUxml;

    [FormerlySerializedAs("Black Screen Uxml")]
    [Tooltip("UXML ассет черной шторки для анимации переходов.")]
    [SerializeField] private VisualTreeAsset _blackScreenUxml;
    
    [Header("Transition Settings")]
    [Tooltip("Цвет шторки для затемнения экрана.")]
    [SerializeField] private Color _fadeColor = Color.black;

    [FormerlySerializedAs("Starting Screen")]
    [Header("Settings")]
    [Tooltip("Экран, отображаемый при старте игры.")]
    [SerializeField] private GameScreen _startScreen = GameScreen.Chat;
    
    [Tooltip("Разрешить игроку пропустить затемнение (Fade) кликом мыши.")]
    [SerializeField] private bool _allowSkipFade = true;

    [FormerlySerializedAs("Overlay Screens")]
    [Tooltip("Список экранов, которые являются оверлеями (поверх основных).")]
    [SerializeField] private GameScreen[] _overlayScreens = { GameScreen.Settings };

    #endregion

    #region Приватные поля

    /// <summary>Словарь загруженных экранов: ключ - тип экрана, значение - корневой VisualElement.</summary>
    private Dictionary<GameScreen, VisualElement> _screens;

    /// <summary>Ссылка на элемент черной шторки для анимации переходов.</summary>
    private VisualElement _blackScreen;

    /// <summary>Текущий активный экран (из списка основных).</summary>
    private GameScreen _currentScreen;

    /// <summary>Признак выполнения анимации перехода (для предотвращения повторных переключений).</summary>
    private bool _isTransitioning;

    /// <summary>Стек открытых оверлеев (для правильного закрытия).</summary>
    private Stack<GameScreen> _overlayStack = new Stack<GameScreen>();

    /// <summary>Ссылка на слой основных экранов.</summary>
    private VisualElement _mainLayer;

    /// <summary>Ссылка на слой оверлеев (поверх основных).</summary>
    private VisualElement _overlayLayer;
    
    /// <summary>Флаг: идет ли сейчас загрузка ресурсов?</summary>
    private bool _isLoadingResources = false;

    #endregion

    #region Свойства

    /// <summary>Текущий активный экран (только для чтения).</summary>
    public GameScreen CurrentScreen => _currentScreen;

    /// <summary>Проверка, выполняется ли в данный момент анимация перехода.</summary>
    public bool IsTransitioning => _isTransitioning;

    #endregion

    #region События (Events)

    /// <summary>
    /// Возникает, когда начинается процесс переключения между основными экранами (еще до затемнения).
    /// Аргументы: (fromScreen, toScreen).
    /// Использование: Проигрывание звуковых эффектов смены сцены, блокировка ввода.
    /// </summary>
    public event Action<GameScreen, GameScreen> OnScreenSwitchStart;

    /// <summary>
    /// Возникает, когда смена основных экранов полностью завершена (черная шторка убрана).
    /// Аргументы: (newScreen, screenRootVisualElement).
    /// Использование: Привязка кнопок на новом экране, загрузка данных.
    /// </summary>
    public event Action<GameScreen, VisualElement> OnScreenChanged;

    /// <summary>
    /// Возникает при открытии оверлея (меню, настройки).
    /// Аргументы: (overlayScreenType, overlayRootVisualElement).
    /// Использование: Фокусировка на кнопках меню, изменение состояния контроллера.
    /// </summary>
    public event Action<GameScreen, VisualElement> OnOverlayOpened;

    /// <summary>
    /// Возникает при закрытии оверлея.
    /// Аргументы: (closedOverlayScreenType).
    /// Использование: Возврат фокуса игре, сохранение настроек.
    /// </summary>
    public event Action<GameScreen> OnOverlayClosed;

    /// <summary>
    /// Возникает при изменении состояния паузы игры (Time Scale).
    /// Аргументы: (isPaused - true если игра на паузе).
    /// Использование: Приглушение музыки/звуков в Audio Manager, остановка физики.
    /// </summary>
    public event Action<bool> OnGamePauseChanged;
    
    /// <summary>
    /// Возникает в середине перехода, когда экран полностью черный (Black Screen).
    /// Аргументы: (targetScreen).
    /// Это безопасный момент для смены тяжелых ассетов (3D фоны, музыка), так как UI скрыт.
    /// </summary>
    public event Action<GameScreen> OnTransitionBlackout;

    #endregion

    #region Unity Lifecycle

    private void Awake()
    {
        InitializeUIManager();
    }

    #endregion

    #region Публичные методы API

    // --- Быстрые методы переключения (Шорткаты) ---

    /// <summary>Переключение на экран Чата.</summary>
    public void ShowChatUI() => SwitchScreen(GameScreen.Chat);

    /// <summary>Переключение на экран Новеллы.</summary>
    public void ShowNovellUI() => SwitchScreen(GameScreen.Novell);

    /// <summary>Открытие Главного Меню (как оверлея).</summary>
    public void ShowMainMenuUI() => SwitchScreen(GameScreen.MainMenu);

    /// <summary>Открытие Настроек (как оверлея).</summary>
    public void ShowSettingsUI() => SwitchScreen(GameScreen.Settings);

    /// <summary>Закрытие текущего верхнего оверлея.</summary>
    public void CloseCurrentOverlay() => CloseOverlay();

    // --- Базовые методы ---

    /// <summary>
    /// Переключает на указанный экран.
    /// Если экран - оверлей, открывает его поверх текущего.
    /// Если экран - основной, переключает через затемнение (скрывает оверлеи).
    /// </summary>
    /// <param name="screen">Целевой экран для переключения.</param>
    public void SwitchScreen(GameScreen screen)
    {
        // Игнорируем переключение на тот же экран (если нет открытых оверлеев)
        if (_currentScreen == screen && _overlayStack.Count == 0)
        {
            //Debug.Log("UIManager: Попытка переключения на уже активный экран.");
            return;
        }

        if (_isTransitioning)
        {
            Debug.LogWarning("UIManager: Переход уже выполняется.");
            return;
        }

        // Проверяем: является ли целевой экран оверлеем?
        bool isOverlay = System.Array.Exists(_overlayScreens, element => element == screen);

        if (isOverlay)
        {
            ShowOverlay(screen);
        }
        else
        {
            // Генерируем событие старта перехода между ОСНОВНЫМИ экранами
            OnScreenSwitchStart?.Invoke(_currentScreen, screen);

            // Основной экран: закрываем все оверлеи и запускаем переход
            CloseAllOverlaysImmediate();
            StartCoroutine(TransitionCoroutine(screen));
        }
    }

    /// <summary>
    /// Закрывает текущий верхний оверлей.
    /// Если оверлеев нет, ничего не происходит.
    /// </summary>
    public void CloseOverlay()
    {
        if (_overlayStack.Count == 0) return;

        GameScreen screenToClose = _overlayStack.Pop();
        if (_screens.TryGetValue(screenToClose, out VisualElement screenElement))
        {
            screenElement.style.display = DisplayStyle.None;
        }

        if (_overlayStack.Count == 0)
        {
            _overlayLayer.pickingMode = PickingMode.Ignore;
            SetGamePause(false);
            
            // Сообщаем, что вернулись на основной экран, чтобы перепривязать кнопки
            OnScreenChanged?.Invoke(_currentScreen, _screens[_currentScreen]);
        }
        else
        {
            GameScreen revealedScreen = _overlayStack.Peek();
            if (_screens.TryGetValue(revealedScreen, out VisualElement revealedElement))
            {
                OnOverlayOpened?.Invoke(revealedScreen, revealedElement);
            }
        }

        Debug.Log($"UIManager: Закрыт оверлей {screenToClose}. Осталось: {_overlayStack.Count}");
        OnOverlayClosed?.Invoke(screenToClose);
    }

    /// <summary>
    /// Возвращает корневой VisualElement указанного экрана.
    /// Используется другими контроллерами для доступа к элементам интерфейса.
    /// </summary>
    /// <param name="screen">Тип экрана для получения.</param>
    /// <returns>Корневой VisualElement экрана или null, если экран не найден.</returns>
    public VisualElement GetScreenElement(GameScreen screen)
    {
        if (_screens == null)
        {
            Debug.LogWarning("UIManager: Словарь экранов не инициализирован.");
            return null;
        }

        if (_screens.TryGetValue(screen, out VisualElement element))
        {
            return element;
        }

        Debug.LogWarning($"UIManager: Экран {screen} не найден в словаре.");
        return null;
    }

    /// <summary>
    /// Возвращает корневой VisualElement текущего активного экрана.
    /// </summary>
    /// <returns>Корневой VisualElement текущего экрана или null.</returns>
    public VisualElement GetCurrentScreenElement()
    {
        return GetScreenElement(_currentScreen);
    }
    
    /// <summary>
    /// Вызывается внешним скриптом, чтобы сообщить UIManager'у, что начинается тяжелая загрузка.
    /// UIManager "зависнет" на черном экране, пока не будет вызван EndLoading().
    /// </summary>
    public void StartLoading()
    {
        _isLoadingResources = true;
        Debug.Log("UIManager: Началась загрузка. Переход приостановлен.");
    }

    /// <summary>
    /// Вызывается внешним скриптом, когда загрузка завершена.
    /// UIManager продолжит анимацию затемнения.
    /// </summary>
    public void EndLoading()
    {
        _isLoadingResources = false;
        Debug.Log("UIManager: Загрузка завершена. Переход продолжается.");
    }


    #endregion

    #region Приватные методы

    /// <summary>
    /// Централизованное управление паузой и событием паузы.
    /// </summary>
    private void SetGamePause(bool isPaused)
    {
        Time.timeScale = isPaused ? 0f : 1f;
        OnGamePauseChanged?.Invoke(isPaused);
    }

    /// <summary>
    /// Инициализирует систему UI: создает слои, загружает ассеты.
    /// </summary>
    private void InitializeUIManager()
    {
        if (_mainDocument == null)
        {
            Debug.LogError("UIManager: mainDocument не назначен! Назначьте UIDocument в Inspector.");
            return;
        }

        _screens = new Dictionary<GameScreen, VisualElement>();
        VisualElement root = _mainDocument.rootVisualElement;
        root.Clear();

        // === 1. Создаем слои ===

        // Слой основных экранов (Chat, Novell, MainMenu)
        _mainLayer = new VisualElement { name = "MainLayer" };
        _mainLayer.style.flexGrow = 1; // Занимает все доступное место
        root.Add(_mainLayer);

        // Слой оверлеев (Settings и др.)
        // Он добавляется вторым, чтобы визуально находиться поверх MainLayer (по умолчанию в UI Toolkit)
        _overlayLayer = new VisualElement { name = "OverlayLayer" };
        _overlayLayer.style.position = Position.Absolute;
        _overlayLayer.style.top = 0;
        _overlayLayer.style.left = 0;
        _overlayLayer.style.width = new Length(100, LengthUnit.Percent);
        _overlayLayer.style.height = new Length(100, LengthUnit.Percent);
        
        // По умолчанию слой не должен перехватывать клики, чтобы они проходили к игре
        _overlayLayer.pickingMode = PickingMode.Ignore;
        
        // Оверлеи не должны перекрывать BlackScreen, поэтому BlackScreen добавим ниже
        root.Add(_overlayLayer);

        // === 2. Загружаем Черную Шторку ===
        // Шторка должна быть поверх ВСЕХ слоев (Main и Overlay), чтобы закрывать всё
        LoadBlackScreen(root);

        // === 3. Загружаем игровые экраны ===
        LoadAllScreens();

        // === 4. Начальная настройка ===
        HideAllScreens();

        // Сбрасываем текущий экран, чтобы гарантировать срабатывание SwitchScreen при старте
        _currentScreen = (GameScreen)(-1);

        // Переключаемся на стартовый экран
        SwitchScreen(_startScreen);

        Debug.Log("UIManager: Система UI успешно инициализирована с поддержкой слоев.");
    }

    /// <summary>
    /// Создает и настраивает черную шторку для переходов.
    /// </summary>
    private void LoadBlackScreen(VisualElement container)
    {
        if (_blackScreenUxml == null)
        {
            Debug.LogError("UIManager: blackScreenUxml не назначен!");
            return;
        }

        _blackScreen = _blackScreenUxml.Instantiate();
        
        // Если UXML имеет сложную структуру, ищем элемент по имени
        VisualElement blackScreenElement = _blackScreen.Q<VisualElement>(BLACK_SCREEN_NAME);
        if (blackScreenElement != null)
        {
            _blackScreen = blackScreenElement;
        }

        _blackScreen.name = BLACK_SCREEN_NAME;

        // --- НАСТРОЙКА ГЕОМЕТРИИ И ВИДА ---
        
        // Абсолютное позиционирование и полный размер экрана
        _blackScreen.style.position = Position.Absolute;
        _blackScreen.style.left = 0;
        _blackScreen.style.top = 0;
        _blackScreen.style.width = new Length(100, LengthUnit.Percent);
        _blackScreen.style.height = new Length(100, LengthUnit.Percent);
        
        // Гарантируем черный фон
        _blackScreen.style.backgroundColor = _fadeColor;
        
        // СТАРТУЕМ С НУЛЕВОЙ ПРОЗРАЧНОСТИ (чтобы работала анимация Fade In)
        _blackScreen.style.opacity = 0f;
        
        // Включаем элемент в DOM (он будет невидимым из-за opacity: 0)
        _blackScreen.style.display = DisplayStyle.Flex;

        // Добавляем в контейнер самым последним (поверх всего)
        container.Add(_blackScreen);
    }
    
    /// <summary>
    /// Ждет указанное количество секунд ИЛИ клик мыши (если разрешено).
    /// Использует unscaledDeltaTime, чтобы работать даже при Time.timeScale = 0.
    /// </summary>
    private IEnumerator WaitForSecondsOrClick(float seconds)
    {
        float elapsed = 0f;

        while (elapsed < seconds)
        {
            // Если разрешен скип и игрок отжал кнопку мыши
            if (_allowSkipFade && Input.GetMouseButtonUp(0))
            {
                Debug.Log("UIManager: Переход пропущен игроком (кликом).");
                yield return null; // Ждем один кадр, чтобы "проглотить" клик
                break;
            }

            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }
    }

    /// <summary>
    /// Загружает все игровые экраны и распределяет их по слоям.
    /// </summary>
    private void LoadAllScreens()
    {
        // Вспомогательный локальный метод для загрузки
        void LoadScreen(VisualTreeAsset uxml, GameScreen type)
        {
            if (uxml == null) return;

            VisualElement screen = uxml.Instantiate();
            screen.name = type.ToString();
            ApplyScreenStyles(screen);

            // Проверяем, является ли экран оверлеем
            bool isOverlay = System.Array.Exists(_overlayScreens, element => element == type);

            if (isOverlay)
            {
                _overlayLayer.Add(screen);
                // Для оверлеев часто нужно абсолютное позиционирование
                screen.style.position = Position.Absolute;
            }
            else
            {
                _mainLayer.Add(screen);
            }

            _screens[type] = screen;
        }

        LoadScreen(_chatUxml, GameScreen.Chat);
        LoadScreen(_novellUxml, GameScreen.Novell);
        LoadScreen(_mainMenuUxml, GameScreen.MainMenu);
        LoadScreen(_settingsUxml, GameScreen.Settings);

        Debug.Log($"UIManager: Загружено экранов: {_screens.Count}");
    }

    /// <summary>
    /// Применяет базовые стили к экрану.
    /// </summary>
    private void ApplyScreenStyles(VisualElement screenElement)
    {
        if (screenElement == null) return;

        screenElement.style.flexGrow = 1;
        screenElement.style.width = new Length(100, LengthUnit.Percent);
        screenElement.style.height = new Length(100, LengthUnit.Percent);
    }

    /// <summary>
    /// Скрывает все загруженные экраны (display: none).
    /// </summary>
    private void HideAllScreens()
    {
        foreach (var screen in _screens.Values)
        {
            if (screen != null)
            {
                screen.style.display = DisplayStyle.None;
            }
        }
    }

    #endregion

    #region Управление Оверлеями

    /// <summary>
    /// Показывает оверлей поверх текущего экрана.
    /// Добавляет его в стек и ставит игру на паузу.
    /// </summary>
    private void ShowOverlay(GameScreen screen)
    {
        if (!_screens.TryGetValue(screen, out VisualElement screenElement))
        {
            Debug.LogWarning($"UIManager: Экран {screen} не найден для показа как оверлея.");
            return;
        }
        
        // Активируем перехват кликов на слое оверлеев
        _overlayLayer.pickingMode = PickingMode.Position;

        // Добавляем в стек
        _overlayStack.Push(screen);

        // Показываем элемент
        screenElement.style.display = DisplayStyle.Flex;
        
        // Ставим игру на паузу (стандартное поведение для меню/настроек)
        SetGamePause(true);

        Debug.Log($"UIManager: Открыт оверлей {screen}. Стек: {_overlayStack.Count}");
        OnOverlayOpened?.Invoke(screen, screenElement);
    }

    /// <summary>
    /// Принудительно закрывает все открытые оверлеи.
    /// Используется перед переключением на другой основной экран.
    /// </summary>
    private void CloseAllOverlaysImmediate()
    {
        while (_overlayStack.Count > 0)
        {
            GameScreen screen = _overlayStack.Pop();
            if (_screens.TryGetValue(screen, out VisualElement element))
            {
                element.style.display = DisplayStyle.None;
                OnOverlayClosed?.Invoke(screen);
            }
        }
        
        _overlayLayer.pickingMode = PickingMode.Ignore;
        SetGamePause(false); // Возвращаем время
    }

    #endregion

    #region Корутина перехода

    /// <summary>
    /// Корутина анимации перехода между ОСНОВНЫМИ экранами.
    /// Последовательность: затемнение -> смена экрана -> проявление.
    /// На время загрузки ресурсов - экран заморожен.
    /// </summary>
    /// <param name="nextScreen">Целевой основной экран.</param>
    private IEnumerator TransitionCoroutine(GameScreen nextScreen)
    {
        _isTransitioning = true;
        Debug.Log($"UIManager: Переход с {_currentScreen} на {nextScreen}");

        // === ФАЗА 1: Затемнение (Fade In) ===
        // Мы явно говорим: "Покажи черный экран (прозрачность от текущей до 1)"
        // Предполагаем, что в начале он 0, но Lerp сам сработает корректно.
        yield return StartCoroutine(AnimateOpacity(1.0f, 1.0f));

        // === МОМЕНТ ПОЛНОЙ ТЕМНОТЫ ===
        OnTransitionBlackout?.Invoke(nextScreen);

        // === БЛОКИРОВКА НА ВРЕМЯ ЗАГРУЗКИ ===
        while (_isLoadingResources)
        {
            yield return null;
        }

        // === ФАЗА 2: Смена экрана ===
        if (_screens.ContainsKey(_currentScreen))
        {
            _screens[_currentScreen].style.display = DisplayStyle.None;
        }
        if (_screens.ContainsKey(nextScreen))
        {
            _screens[nextScreen].style.display = DisplayStyle.Flex;
        }
        _currentScreen = nextScreen;

        // === ФАЗА 3: Проявление (Fade Out) ===
        // Явно говорим: "Скрой черный экран (прозрачность от 1 до 0)"
        yield return StartCoroutine(AnimateOpacity(0.0f, 1.0f));

        // === ФАЗА 4: Финал ===
        // Когда прозрачность стала 0, скрываем сам элемент, чтобы не мешал кликам
        _blackScreen.style.display = DisplayStyle.None;
        _isTransitioning = false;

        Debug.Log($"UIManager: Переход завершен. Текущий экран: {_currentScreen}");
        OnScreenChanged?.Invoke(_currentScreen, _screens[_currentScreen]);
    }
    
    /// <summary>
    /// Плавно меняет прозрачность элемента _blackScreen.
    /// </summary>
    /// <param name="targetOpacity">Куда хотим прийти (0 или 1).</param>
    /// <param name="duration">Длительность анимации.</param>
    private IEnumerator AnimateOpacity(float targetOpacity, float duration)
    {
        // 1. Запоминаем текущее значение (откуда начнем)
        float startOpacity = _blackScreen.style.opacity.value;
        
        float timer = 0f;

        // Если элемент скрыт display: none, обязательно включаем его,
        // иначе opacity не будет визуально работать
        if (_blackScreen.style.display == DisplayStyle.None)
        {
            _blackScreen.style.display = DisplayStyle.Flex;
        }

        while (timer < duration)
        {
            // Логика скипа (если разрешено)
            if (_allowSkipFade && Input.GetMouseButtonUp(0))
            {
                // Если кликнули — сразу ставим конечное значение и выходим
                _blackScreen.style.opacity = targetOpacity;
                yield return null; // Ждем кадр, чтобы клик "проглотился"
                yield break;
            }

            // 2. Увеличиваем таймер (используем unscaled, чтобы работало при паузе)
            timer += Time.unscaledDeltaTime;

            // 3. Считаем промежуточное значение
            float currentOpacity = Mathf.Lerp(startOpacity, targetOpacity, timer / duration);

            // 4. Применяем к стилю
            _blackScreen.style.opacity = currentOpacity;

            yield return null; // Ждем следующий кадр
        }

        // 5. В конце гарантированно ставим точное значение, чтобы не было 0.9999
        _blackScreen.style.opacity = targetOpacity;
    }

    #endregion

#if UNITY_EDITOR
    /// <summary>
    /// Валидация в редакторе Unity.
    /// </summary>
    private void OnValidate()
    {
        if (_mainDocument == null)
        {
            _mainDocument = GetComponent<UIDocument>();
        }
    }
#endif
}