using CustomLogger;
using DialogueSystem.Editor.UI;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Systems.UI.Messenger;
using Systems.UI.Novel;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;
using UnityEngine.UIElements;



/// <summary>
/// Класс для связки типа экрана (Enum) с его UXML ассетом и поведением.
/// Позволяет гибко настраивать экраны в инспекторе Unity.
/// </summary>
[System.Serializable]
public class ScreenMapping
{
    [Tooltip("Тип экрана из перечисления.")]
    public GameScreen Type;

    [Tooltip("UXML ассет этого экрана.")]
    public VisualTreeAsset Uxml;

    [Tooltip("Является ли этот экран оверлеем (поверх основного экрана)?")]
    public bool IsOverlay = false;

    [Tooltip("Ставить ли игру на паузу (Time.timeScale = 0) при открытии оверлея?")]
    public bool PauseGame = true;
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

    [Header("Screen Assets")]
    [Tooltip("Список всех экранов: укажите UXML, тип экрана и является ли он оверлеем.")]
    [SerializeField] private List<ScreenMapping> _screenMappings = new List<ScreenMapping>();

    [FormerlySerializedAs("Black Screen Uxml")]
    [Header("Transition Settings")]
    [Tooltip("UXML ассет черной шторки для анимации переходов.")]
    [SerializeField] private VisualTreeAsset _blackScreenUxml;
    
    [Tooltip("Цвет шторки для затемнения экрана.")]
    [SerializeField] private Color _fadeColor = Color.black;
    
    [Tooltip("Разрешить игроку пропустить затемнение (Fade) кликом мыши.")]
    [SerializeField] private bool _allowSkipFade = true;
    
    [Header("Transition Settings")]
    [Tooltip("Длительность анимации перехода (в секундах)")]
    [SerializeField] private float _transitionDuration = 0.3f;
    
    [Header("Overlay Settings")]
    [Tooltip("Длительность анимации появления/исчезновения оверлеев (сек)")]
    [SerializeField] private float _overlayFadeDuration = 0.25f;

    #endregion

    #region Приватные поля

    /// <summary>Словарь загруженных экранов: ключ - тип экрана, значение - корневой VisualElement.</summary>
    private Dictionary<GameScreen, VisualElement> _screens;

    /// <summary>Словарь настроек экранов для быстрого доступа к флагам (например, isOverlay).</summary>
    private Dictionary<GameScreen, ScreenMapping> _screenConfigs;

    /// <summary>Ссылка на элемент черной шторки для анимации переходов.</summary>
    private VisualElement _blackScreen;

    /// <summary>Текущий активный экран (из списка основных).</summary>
    private GameScreen _currentScreen;

    /// <summary>Признак выполнения анимации перехода (для предотвращения повторных переключений).</summary>
    private bool _isTransitioning;

    /// <summary>Ссылка на корутину перехода для возможности её остановки.</summary>
    private Coroutine _transitionCoroutine;

    /// <summary>Стек открытых оверлеев (для правильного закрытия).</summary>
    private Stack<GameScreen> _overlayStack = new Stack<GameScreen>();

    /// <summary>Ссылка на слой основных экранов.</summary>
    private VisualElement _mainLayer;

    /// <summary>Ссылка на слой оверлеев (поверх основных).</summary>
    private VisualElement _overlayLayer;
    
    /// <summary>Флаг: идет ли сейчас загрузка ресурсов?</summary>
    private bool _isLoadingResources = false;
    
    // Для отслеживания активных анимаций оверлеев, чтобы можно было их прервать
    private Dictionary<GameScreen, Coroutine> _activeOverlayAnimations = new Dictionary<GameScreen, Coroutine>();

    #endregion

    #region Свойства

    /// <summary>Текущий активный экран (только для чтения).</summary>
    public GameScreen CurrentScreen => _currentScreen;

    /// <summary>Проверка, выполняется ли в данный момент анимация перехода.</summary>
    public bool IsTransitioning => _isTransitioning;

    #endregion

    #region События (Events)

    public event Action<GameScreen, GameScreen> OnScreenSwitchStart;
    public event Action<GameScreen, VisualElement> OnScreenChanged;
    public event Action<GameScreen, VisualElement> OnOverlayOpened;
    public event Action<GameScreen> OnOverlayClosed;
    public event Action<bool> OnGamePauseChanged;
    public event Action<GameScreen> OnTransitionBlackout;

    #endregion

    #region Unity Lifecycle

    private void Awake()
    {
        InitializeUIManager();
    }

    #endregion

    #region Публичные методы API

    public void ShowChatUI() => SwitchScreen(GameScreen.Chat);
    public void ShowNovellUI() => SwitchScreen(GameScreen.Novell);
    public void ShowMainMenuUI() => SwitchScreen(GameScreen.MainMenu);
    public void ShowPauseMenu() => SwitchScreen(GameScreen.PauseMenu);
    public void ShowSettingsUI() => SwitchScreen(GameScreen.Settings);
    public void CloseCurrentOverlay() => CloseOverlay();
    public bool HasAnyOverlayOpen => _overlayStack.Count > 0;

    public void SwitchScreen(GameScreen screen)
    {
        if (_currentScreen == screen && _overlayStack.Count == 0) return;

        if (_isTransitioning && _transitionCoroutine != null)
        {
            CUL.LogWarning($"Прерываем переход для переключения на {screen}");
            StopCoroutine(_transitionCoroutine);
            _isTransitioning = false;
            _transitionCoroutine = null;
            ResetBlackScreenState();
        }

        bool isOverlay = IsScreenOverlay(screen);
        
        if (isOverlay)
        {
            ShowOverlay(screen);
        }
        else
        {
            OnScreenSwitchStart?.Invoke(_currentScreen, screen);
            CloseAllOverlaysImmediate();
            _transitionCoroutine = StartCoroutine(TransitionCoroutine(screen));
        }
    }

    public void CloseOverlay()
    {
        if (_overlayStack.Count == 0) return;

        GameScreen screenToClose = _overlayStack.Peek();
        
        if (_activeOverlayAnimations.ContainsKey(screenToClose)) return;

        StartCoroutine(CloseOverlayCoroutine(screenToClose));
    }

    public VisualElement GetScreenElement(GameScreen screen)
    {
        if (_screens == null) return null;
        if (_screens.TryGetValue(screen, out VisualElement element)) return element;
        CUL.LogWarning($"UIManager: Экран {screen} не найден в словаре.");
        return null;
    }

    public VisualElement GetCurrentScreenElement() => GetScreenElement(_currentScreen);
    
    public void StartLoading()
    {
        _isLoadingResources = true;
        CUL.Log("Началась загрузка. Переход приостановлен.");
    }

    public void EndLoading()
    {
        _isLoadingResources = false;
        CUL.Log("Загрузка завершена. Переход продолжается.");
    }

    #endregion

    #region Приватные методы

    private void SetGamePause(bool isPaused)
    {
        Time.timeScale = isPaused ? 0f : 1f;
        OnGamePauseChanged?.Invoke(isPaused);
    }

    public void InitializeUIManager()
    {
        if (_mainDocument == null)
        {
            CUL.LogError("mainDocument не назначен! Назначьте UIDocument в Inspector.");
            return;
        }

        _screens = new Dictionary<GameScreen, VisualElement>();
        _screenConfigs = new Dictionary<GameScreen, ScreenMapping>();
        
        _activeOverlayAnimations = new Dictionary<GameScreen, Coroutine>();

        VisualElement root = _mainDocument.rootVisualElement;
        root.Clear();

        _mainLayer = new VisualElement { name = "MainLayer" };
        _mainLayer.style.flexGrow = 1;
        root.Add(_mainLayer);

        _overlayLayer = new VisualElement { name = "OverlayLayer" };
        _overlayLayer.style.position = Position.Absolute;
        _overlayLayer.style.top = 0;
        _overlayLayer.style.left = 0;
        _overlayLayer.style.width = new Length(100, LengthUnit.Percent);
        _overlayLayer.style.height = new Length(100, LengthUnit.Percent);
        _overlayLayer.pickingMode = PickingMode.Ignore;
        root.Add(_overlayLayer);

        LoadBlackScreen(root);
        LoadAllScreens();
        HideAllScreens();

        _currentScreen = (GameScreen)(-1);
        
        CUL.Success("UIManager: Система UI успешно инициализирована.");
    }

    private void LoadBlackScreen(VisualElement container)
    {
        if (_blackScreenUxml == null)
        {
            CUL.LogError("UIManager: blackScreenUxml не назначен!");
            return;
        }

        VisualElement blackScreenRoot = _blackScreenUxml.Instantiate();
        VisualElement blackScreenElement = blackScreenRoot.Q<VisualElement>(BLACK_SCREEN_NAME);
        if (blackScreenElement != null) _blackScreen = blackScreenElement;
        else _blackScreen = blackScreenRoot;

        _blackScreen.name = BLACK_SCREEN_NAME;
        _blackScreen.style.position = Position.Absolute;
        _blackScreen.style.left = 0;
        _blackScreen.style.top = 0;
        _blackScreen.style.width = new Length(100, LengthUnit.Percent);
        _blackScreen.style.height = new Length(100, LengthUnit.Percent);
        _blackScreen.style.backgroundColor = _fadeColor;
        _blackScreen.style.opacity = 0f;
        _blackScreen.style.display = DisplayStyle.None;
        _blackScreen.pickingMode = PickingMode.Ignore;

        container.Add(_blackScreen);
        _blackScreen.BringToFront();
    }
    
    private IEnumerator WaitForSecondsOrClick(float seconds)
    {
        float elapsed = 0f;
        while (elapsed < seconds)
        {
            if (_allowSkipFade && WasPrimaryPointerReleasedThisFrame())
            {
                yield return null;
                break;
            }
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }
    }

    /// <summary>
    /// Загружает экраны динамически на основе списка _screenMappings.
    /// </summary>
    private void LoadAllScreens()
    {
        foreach (var mapping in _screenMappings)
        {
            if (mapping.Uxml == null)
            {
                CUL.LogWarning($"Пропущен экран {mapping.Type}, так как UXML не назначен.");
                continue;
            }

            VisualElement screen = mapping.Uxml.Instantiate();
            screen.name = mapping.Type.ToString();
            ApplyScreenStyles(screen);

            if (mapping.IsOverlay)
            {
                _overlayLayer.Add(screen);
                screen.style.position = Position.Absolute;
            }
            else
            {
                _mainLayer.Add(screen);
            }

            _screens[mapping.Type] = screen;
            _screenConfigs[mapping.Type] = mapping;
        }

        CUL.Success($"Загружено экранов: {_screens.Count}");
    }

    /// <summary>
    /// Проверяет, является ли экран оверлеем, используя конфигурацию.
    /// </summary>
    private bool IsScreenOverlay(GameScreen screen)
    {
        if (_screenConfigs != null && _screenConfigs.TryGetValue(screen, out ScreenMapping config))
        {
            return config.IsOverlay;
        }
        return false;
    }

    private void ApplyScreenStyles(VisualElement screenElement)
    {
        if (screenElement == null) return;
        screenElement.style.flexGrow = 1;
        screenElement.style.width = new Length(100, LengthUnit.Percent);
        screenElement.style.height = new Length(100, LengthUnit.Percent);
    }

    private void HideAllScreens()
    {
        foreach (var screen in _screens.Values)
        {
            if (screen != null) screen.style.display = DisplayStyle.None;
        }
    }

    private void ResetBlackScreenState()
    {
        if (_blackScreen == null) return;
        
        _blackScreen.style.display = DisplayStyle.None;
        _blackScreen.style.opacity = 0f;
        _blackScreen.pickingMode = PickingMode.Ignore;
    }

    #endregion

    #region Управление Оверлеями

    private void ShowOverlay(GameScreen screen)
    {
        if (!_screens.TryGetValue(screen, out VisualElement screenElement)) return;
        if (!_screenConfigs.TryGetValue(screen, out ScreenMapping config)) return;
        if (_overlayStack.Count > 0 && _overlayStack.Peek() == screen) return;

        // Прерываем анимацию закрытия, если она была запущена для этого экрана
        if (_activeOverlayAnimations.TryGetValue(screen, out Coroutine existingAnim))
        {
            StopCoroutine(existingAnim);
            _activeOverlayAnimations.Remove(screen);
        }

        _overlayLayer.pickingMode = PickingMode.Position;
        screenElement.BringToFront(); // <-- ДОБАВИТЬ ЭТУ СТРОКУ
        _overlayStack.Push(screen);

        // ПАУЗА СТАВИТСЯ СРАЗУ, ДО АНИМАЦИИ
        if (config.PauseGame) SetGamePause(true);

        // Запускаем анимацию появления
        Coroutine animCoroutine = StartCoroutine(AnimateOverlayOpacity(screenElement, 1f, _overlayFadeDuration, () =>
        {
            _activeOverlayAnimations.Remove(screen);
            OnOverlayOpened?.Invoke(screen, screenElement);
            CUL.Log($"Оверлей {screen} полностью открыт. Стек: {_overlayStack.Count}");
        }));

        _activeOverlayAnimations[screen] = animCoroutine;
    }

    private void CloseAllOverlaysImmediate()
    {
        // Останавливаем все активные анимации оверлеев
        foreach (var kvp in _activeOverlayAnimations)
        {
            if (kvp.Value != null) StopCoroutine(kvp.Value);
        }
        _activeOverlayAnimations.Clear();

        while (_overlayStack.Count > 0)
        {
            GameScreen screen = _overlayStack.Pop();

            if (_screens.TryGetValue(screen, out VisualElement element))
            {
                element.style.display = DisplayStyle.None;
                element.style.opacity = 0f; // Сбрасываем для следующего открытия
                OnOverlayClosed?.Invoke(screen);
            }
        }

        _overlayLayer.pickingMode = PickingMode.Ignore;

        bool anyPausedGame = false;
        foreach (var kvp in _screenConfigs)
        {
            if (kvp.Value.IsOverlay && kvp.Value.PauseGame)
            {
                anyPausedGame = true;
                break;
            }
        }

        if (anyPausedGame) SetGamePause(false);
    }
    
    private IEnumerator CloseOverlayCoroutine(GameScreen screenToClose)
    {
        if (!_screens.TryGetValue(screenToClose, out VisualElement screenElement)) yield break;
        if (!_screenConfigs.TryGetValue(screenToClose, out ScreenMapping config)) yield break;

        // Блокируем ввод на время анимации закрытия
        _overlayLayer.pickingMode = PickingMode.Ignore;

        // Ждем завершения анимации исчезновения
        yield return StartCoroutine(AnimateOverlayOpacity(screenElement, 0f, _overlayFadeDuration, null));

        // Только после анимации скрываем элемент
        screenElement.style.display = DisplayStyle.None;

        // Теперь можно безопасно убрать из стека
        if (_overlayStack.Count > 0 && _overlayStack.Peek() == screenToClose)
        {
            _overlayStack.Pop();
        }

        _activeOverlayAnimations.Remove(screenToClose);
        OnOverlayClosed?.Invoke(screenToClose);
        CUL.Log($"Закрыт оверлей {screenToClose}. Осталось: {_overlayStack.Count}");

        // Логика восстановления состояния
        if (_overlayStack.Count == 0)
        {
            if (config.PauseGame) SetGamePause(false);
        }
        else
        {
            // Возвращаем ввод, если под ним есть другой оверлей
            _overlayLayer.pickingMode = PickingMode.Position;
            GameScreen revealedScreen = _overlayStack.Peek();
            if (_screens.TryGetValue(revealedScreen, out VisualElement revealedElement)) // Если закомментировать эту часть - то проблема исчезает
                OnOverlayOpened?.Invoke(revealedScreen, revealedElement);
        }
    }

/// <summary>
/// Универсальная корутина для анимации прозрачности любого VisualElement
/// </summary>
private IEnumerator AnimateOverlayOpacity(VisualElement element, float targetOpacity, float duration, Action onComplete)
{
    if (element == null) yield break;

    // Если показываем - делаем видимым сразу, но прозрачным
    if (targetOpacity > 0f && element.style.display == DisplayStyle.None)
    {
        element.style.display = DisplayStyle.Flex;
        element.style.opacity = 0f;
    }

    float startOpacity = element.style.opacity.value;
    float timer = 0f;

    while (timer < duration)
    {
        timer += Time.unscaledDeltaTime;
        float t = Mathf.Clamp01(timer / duration);
        element.style.opacity = Mathf.Lerp(startOpacity, targetOpacity, t);
        yield return null;
    }

    element.style.opacity = targetOpacity;
    onComplete?.Invoke();
}


    #endregion


    #region Корутина перехода

    private IEnumerator TransitionCoroutine(GameScreen nextScreen)
    {
        _isTransitioning = true;

        // Фэйд-ин: плавно набираем непрозрачность до 100%
        // После завершения AnimateOpacity сам установит pickingMode = Position
        yield return StartCoroutine(AnimateOpacity(1.0f, _transitionDuration));
        
        OnTransitionBlackout?.Invoke(nextScreen);

        // Ждём окончания загрузки ресурсов
        while (_isLoadingResources) yield return null;

        // Сменяем экраны
        if (_screens.ContainsKey(_currentScreen)) _screens[_currentScreen].style.display = DisplayStyle.None;
        if (_screens.ContainsKey(nextScreen)) _screens[nextScreen].style.display = DisplayStyle.Flex;
        
        _currentScreen = nextScreen;

        // Перед фэйд-аутом разрешаем ввод (ховеры видны, но клики не сработают - blackscreen прозрачный)
        _blackScreen.pickingMode = PickingMode.Ignore;
        
        // Фэйд-аут: плавно набираем прозрачность до 0%
        yield return StartCoroutine(AnimateOpacity(0.0f, _transitionDuration));

        // После фэйд-аута скрываем и полностью отключаем blackscreen
        _blackScreen.style.display = DisplayStyle.None;
        _blackScreen.pickingMode = PickingMode.Ignore;
        _isTransitioning = false;
        _transitionCoroutine = null;

        OnScreenChanged?.Invoke(_currentScreen, _screens[_currentScreen]);
    }
    
    private IEnumerator AnimateOpacity(float targetOpacity, float duration)
    {
        float startOpacity = _blackScreen.style.opacity.value;
        float timer = 0f;

        if (_blackScreen.style.display == DisplayStyle.None) 
        {
            _blackScreen.style.display = DisplayStyle.Flex;
            // Во время анимации не блокируем ввод - ховеры видны, но клики не сработают
            // (так как мы управляем pickingMode из TransitionCoroutine)
            _blackScreen.pickingMode = PickingMode.Ignore;
        }

        while (timer < duration)
        {
            if (_allowSkipFade && WasPrimaryPointerReleasedThisFrame())
            {
                _blackScreen.style.opacity = targetOpacity;
                // Если это был фэйд-ин и мы прервали анимацию, всё равно блокируем ввод
                if (Mathf.Approximately(targetOpacity, 1.0f))
                {
                    _blackScreen.pickingMode = PickingMode.Position;
                }
                yield return null;
                yield break;
            }

            timer += Time.unscaledDeltaTime;
            _blackScreen.style.opacity = Mathf.Lerp(startOpacity, targetOpacity, timer / duration);
            yield return null;
        }

        _blackScreen.style.opacity = targetOpacity;
        
        // Если это был фэйд-ин (targetOpacity == 1.0f), то после завершения анимации
        // блокируем ввод до момента смены сцены
        if (Mathf.Approximately(targetOpacity, 1.0f))
        {
            _blackScreen.pickingMode = PickingMode.Position;
        }
    }

    private static bool WasPrimaryPointerReleasedThisFrame()
    {
        if (Mouse.current != null && Mouse.current.leftButton.wasReleasedThisFrame)
        {
            return true;
        }

        if (Touchscreen.current != null &&
            Touchscreen.current.primaryTouch.press.wasReleasedThisFrame)
        {
            return true;
        }

        return false;
    }

    #endregion

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (_mainDocument == null) _mainDocument = GetComponent<UIDocument>();
    }
#endif
}
