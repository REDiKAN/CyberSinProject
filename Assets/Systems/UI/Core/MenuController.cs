using DialogueSystem.Editor.UI;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// Простой контроллер для управления главным меню.
/// Содержит методы для вызова через UIInteractionManager.
/// </summary>
public class MenuController : MonoBehaviour
{
    private UIManager _uiManager;
    
    
    [Header("UI Elements")]
    [SerializeField] private Button _playButton;
    [SerializeField] private Button _settingsButton;
    [SerializeField] private Button _exitButton;

    private void Awake()
    {
        // Автоматически находим UIManager на сцене (на том же объекте или через Find)
        _uiManager = GetComponent<UIManager>();
        if (_uiManager == null)
        {
            _uiManager = FindAnyObjectByType<UIManager>();
        }

        if (_uiManager == null)
        {
            Debug.LogError("MenuController: UIManager не найден!");
        }
    }

    /// <summary>
    /// Открывает главное меню как оверлей.
    /// </summary>
    public void OpenMainMenu()
    {
        if (_uiManager != null)
        {
            _uiManager.SwitchScreen(GameScreen.MainMenu);
        }
    }
    
    
    private void OnEnable()
    {
        if (_uiManager == null)
        {
            _uiManager = FindAnyObjectByType<UIManager>();
        }

        InitializeUI();
        RegisterCallbacks();
    }

    private void OnDisable()
    {
        UnregisterCallbacks();
    }

    private void InitializeUI()
    {
        var root = GetComponent<UIDocument>()?.rootVisualElement;
        if (root == null)
        {
            Debug.LogWarning("MenuController: UIDocument не найден на этом объекте!");
            return;
        }

        _playButton = root.Q<Button>("PlayButton");
        _settingsButton = root.Q<Button>("SettingsButton");
        _exitButton = root.Q<Button>("ExitButton");
    }

    private void RegisterCallbacks()
    {
        if (_playButton != null)
            _playButton.clicked += OnPlayButtonClicked;

        if (_settingsButton != null)
            _settingsButton.clicked += OnSettingsButtonClicked;

        if (_exitButton != null)
            _exitButton.clicked += OnExitButtonClicked;
    }

    private void UnregisterCallbacks()
    {
        if (_playButton != null)
            _playButton.clicked -= OnPlayButtonClicked;

        if (_settingsButton != null)
            _settingsButton.clicked -= OnSettingsButtonClicked;

        if (_exitButton != null)
            _exitButton.clicked -= OnExitButtonClicked;
    }

    /// <summary>
    /// Закрывает главное меню (верхний оверлей).
    /// </summary>
    /// <summary>
    /// Закрывает главное меню (верхний оверлей).
    /// </summary>
    public void CloseMainMenu()
    {
        if (_uiManager != null)
        {
            _uiManager.CloseOverlay();
        }
    }
    
    
    #region Button Click Handlers

    /// <summary>
    /// Заглушка для запуска новеллы. Вызывается через UIInteractionManager при нажатии кнопки "Играть".
    /// </summary>
    public void StartNovelGame()
    {
        Debug.Log("MenuController: Starting Novel game mode...");
        if (_uiManager != null)
        {
            _uiManager.SwitchScreen(GameScreen.Novell);
        }
    }

    private void OnPlayButtonClicked()
    {
        Debug.Log("MenuController: Play button clicked - loading game...");
        // Здесь будет логика загрузки игры
        // Например: SceneManager.LoadScene("GameScene");
        if (_uiManager != null)
        {
            _uiManager.SwitchScreen(GameScreen.Chat);
        }
    }

    private void OnSettingsButtonClicked()
    {
        Debug.Log("MenuController: Settings button clicked");
        if (_uiManager != null)
        {
            _uiManager.SwitchScreen(GameScreen.Settings);
        }
    }

    private void OnExitButtonClicked()
    {
        Debug.Log("MenuController: Exit button clicked");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    #endregion
}
