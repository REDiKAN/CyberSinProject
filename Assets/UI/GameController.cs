using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// Контроллер для управления оверлейным меню.
/// Отвечает за открытие/закрытие меню по кнопке или клавише ESC.
/// </summary>
public class GameController : MonoBehaviour
{
    [Header("UI Documents")]
    [Tooltip("Основной экран игры (ChatUI)")]
    [SerializeField] private UIDocument mainScreenDocument;

    [Tooltip("Оверлей меню (MainMenu)")]
    [SerializeField] private UIDocument menuOverlayDocument;

    [Header("Настройки")]
    [Tooltip("Автоматически скрывать меню при старте")]
    [SerializeField] private bool hideMenuOnStart = true;

    [Tooltip("Реагировать на клавишу ESC")]
    [SerializeField] private bool useEscKey = true;

    // Ссылки на корневые элементы
    private VisualElement _menuRoot;
    private VisualElement _mainScreenRoot;

    // Состояние меню
    private bool _isMenuOpen;
    private bool _isMenuInitialized;

    // Кэшированные кнопки меню
    private Button _continueButton;
    private Button _saveLoadButton;
    private Button _settingsButton;
    private Button _exitButton;

    /// <summary>
    /// Свойство для проверки/установки состояния меню (открыто/закрыто)
    /// </summary>
    public bool IsMenuOpen
    {
        get => _isMenuOpen;
        private set
        {
            if (_isMenuOpen != value)
            {
                _isMenuOpen = value;
                OnMenuStateChanged?.Invoke(_isMenuOpen);
            }
        }
    }

    /// <summary>
    /// Событие изменения состояния меню
    /// </summary>
    public event System.Action<bool> OnMenuStateChanged;

    private void Start()
    {
        InitializeDocuments();
        InitializeMenu();
        SetupButtonBindings();

        if (hideMenuOnStart)
        {
            CloseMenu();
        }
        else
        {
            OpenMenu();
        }
    }

    private void InitializeDocuments()
    {
        // Получаем корневые элементы
        if (mainScreenDocument != null)
        {
            _mainScreenRoot = mainScreenDocument.rootVisualElement;
        }
        else
        {
            Debug.LogWarning("GameController: MainScreenDocument не назначен!");
        }

        if (menuOverlayDocument != null)
        {
            _menuRoot = menuOverlayDocument.rootVisualElement;
        }
        else
        {
            Debug.LogWarning("GameController: MenuOverlayDocument не назначен!");
        }
    }

    private void InitializeMenu()
    {
        if (_menuRoot == null)
        {
            Debug.LogError("GameController: Невозможно инициализировать меню - _menuRoot равен null");
            return;
        }
        _isMenuInitialized = true;
        Debug.Log("GameController: Меню успешно инициализировано");
    }

    private void SetupButtonBindings()
    {
        if (!_isMenuInitialized || _menuRoot == null)
        {
            return;
        }

        // Находим кнопки меню по именам
        _continueButton = _menuRoot.Q<Button>("ContinueButton");
        _saveLoadButton = _menuRoot.Q<Button>("SaveLoadButton");
        _settingsButton = _menuRoot.Q<Button>("SettingsButton");
        _exitButton = _menuRoot.Q<Button>("ExitButton");

        // Привязываем обработчики
        if (_continueButton != null)
        {
            _continueButton.clicked += OnContinueClicked;
        }
        else
        {
            Debug.LogWarning("GameController: Кнопка ContinueButton не найдена");
        }

        if (_saveLoadButton != null)
        {
            _saveLoadButton.clicked += OnSaveLoadClicked;
        }
        else
        {
            Debug.LogWarning("GameController: Кнопка SaveLoadButton не найдена");
        }

        if (_settingsButton != null)
        {
            _settingsButton.clicked += OnSettingsClicked;
        }
        else
        {
            Debug.LogWarning("GameController: Кнопка SettingsButton не найдена");
        }

        if (_exitButton != null)
        {
            _exitButton.clicked += OnExitClicked;
        }
        else
        {
            Debug.LogWarning("GameController: Кнопка ExitButton не найдена");
        }

        // Если есть кнопка открытия меню на главном экране
        var mainMenuButton = (Button)_mainScreenRoot?.Q("MainMenuButton")[0];
        
        mainMenuButton.clicked += ToggleMenu;
    }

    private void Update()
    {
        // Обработка клавиши ESC
        if (useEscKey && Input.GetKeyDown(KeyCode.Escape))
        {
            ToggleMenu();
        }
    }

    #region Методы управления меню

    /// <summary>
    /// Открыть меню
    /// </summary>
    public void OpenMenu()
    {
        if (!_isMenuInitialized || _menuRoot == null)
        {
            Debug.LogWarning("GameController: Невозможно открыть меню - оно не инициализировано");
            return;
        }

        Time.timeScale = 0;
        _menuRoot.style.display = DisplayStyle.Flex;
        _mainScreenRoot.Q("EmptyBackgroud").AddToClassList("blur10");
        IsMenuOpen = true;

        Debug.Log("GameController: Меню открыто");
    }

    /// <summary>
    /// Закрыть меню
    /// </summary>
    public void CloseMenu()
    {
        if (!_isMenuInitialized || _menuRoot == null)
        {
            return;
        }
        Time.timeScale = 1;
        _menuRoot.style.display = DisplayStyle.None;
        _mainScreenRoot.Q("EmptyBackgroud").RemoveFromClassList("blur10");
        IsMenuOpen = false;

        Debug.Log("GameController: Меню закрыто");
    }

    /// <summary>
    /// Переключить состояние меню
    /// </summary>
    public void ToggleMenu()
    {
        if (IsMenuOpen)
        {
            CloseMenu();
        }
        else
        {
            OpenMenu();
        }
    }

    #endregion

    #region Обработчики кнопок меню

    private void OnContinueClicked()
    {
        Debug.Log("GameController: Нажата кнопка Продолжить");
        CloseMenu();
    }

    private void OnSaveLoadClicked()
    {
        Debug.Log("GameController: Нажата кнопка Сохранение / Загрузка");
        // Здесь можно добавить логику для экрана сохранений
        // Например: UIManager.Instance.ShowSaveLoadScreen();
    }

    private void OnSettingsClicked()
    {
        Debug.Log("GameController: Нажата кнопка Настройки");
        // Здесь можно добавить логику для экрана настроек
        // Например: UIManager.Instance.ShowSettingsScreen();
    }

    private void OnExitClicked()
    {
        Debug.Log("GameController: Нажата кнопка Выход");

#if UNITY_EDITOR
        // В редакторе просто закрываем меню
        UnityEditor.EditorApplication.isPlaying = false;
#else
        // В билде выходим из приложения
        Application.Quit();
#endif
    }

    #endregion

    #region Управление игровой паузой

    /// <summary>
    /// Приостановить игру (остановить время)
    /// </summary>
    public void PauseGame()
    {
        Time.timeScale = 0f;
        Debug.Log("GameController: Игра приостановлена");
    }

    /// <summary>
    /// Возобновить игру (запустить время)
    /// </summary>
    public void ResumeGame()
    {
        Time.timeScale = 1f;
        Debug.Log("GameController: Игра возобновлена");
    }

    /// <summary>
    /// Открыть меню и приостановить игру
    /// </summary>
    public void OpenMenuWithPause()
    {
        OpenMenu();
        PauseGame();
    }

    /// <summary>
    /// Закрыть меню и возобновить игру
    /// </summary>
    public void CloseMenuWithResume()
    {
        CloseMenu();
        ResumeGame();
    }

    #endregion

    private void OnDestroy()
    {
        // Отписываемся от событий кнопок
        if (_continueButton != null)
            _continueButton.clicked -= OnContinueClicked;

        if (_saveLoadButton != null)
            _saveLoadButton.clicked -= OnSaveLoadClicked;

        if (_settingsButton != null)
            _settingsButton.clicked -= OnSettingsClicked;

        if (_exitButton != null)
            _exitButton.clicked -= OnExitClicked;
    }

#if UNITY_EDITOR
    /// <summary>
    /// Валидация в редакторе
    /// </summary>
    private void OnValidate()
    {
        // Проверяем наличие компонентов
        if (mainScreenDocument == null)
        {
            mainScreenDocument = GetComponent<UIDocument>();
        }
    }
#endif
}
