using DialogueSystem.Editor.UI;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// Контроллер для главного меню.
/// Обрабатывает клики по кнопкам меню.
/// </summary>
public class MainMenuController : MonoBehaviour
{
    private UIManager _uiManager;
    private Button _playButton;
    private Button _settingsButton;
    private Button _creditsButton;
    private Button _quitButton;

    private void Awake()
    {
        _uiManager = FindFirstObjectByType<UIManager>();
        if (_uiManager == null)
        {
            Debug.LogError("MainMenuController: UIManager не найден!");
            return;
        }

        // Подписываемся на событие открытия меню
        _uiManager.OnOverlayOpened += HandleMenuOpened;
        _uiManager.OnScreenChanged += HandleMenuOpened;
    }

    private void OnDestroy()
    {
        if (_uiManager != null)
        {
            _uiManager.OnOverlayOpened -= HandleMenuOpened;
            _uiManager.OnScreenChanged -= HandleMenuOpened;
        }

        UnsubscribeFromButtons();
    }

    /// <summary>
    /// Вызывается, когда главное меню открывается.
    /// </summary>
    private void HandleMenuOpened(GameScreen screen, VisualElement screenRoot)
    {
        if (screen != GameScreen.MainMenu) return;

        UnsubscribeFromButtons();

        _playButton = screenRoot.Q<Button>("PlayButton");
        _settingsButton = screenRoot.Q<Button>("SettingsButton");
        _creditsButton = screenRoot.Q<Button>("CreditsButton");
        _quitButton = screenRoot.Q<Button>("QuitButton");

        if (_playButton != null)
            _playButton.clicked += OnPlayClicked;
        else
            Debug.LogWarning("MainMenuController: PlayButton не найдена!");

        if (_settingsButton != null)
            _settingsButton.clicked += OnSettingsClicked;
        else
            Debug.LogWarning("MainMenuController: SettingsButton не найдена!");

        if (_creditsButton != null)
            _creditsButton.clicked += OnCreditsClicked;
        else
            Debug.LogWarning("MainMenuController: CreditsButton не найдена!");

        if (_quitButton != null)
            _quitButton.clicked += OnQuitClicked;
        else
            Debug.LogWarning("MainMenuController: QuitButton не найдена!");
    }

    private void UnsubscribeFromButtons()
    {
        if (_playButton != null) _playButton.clicked -= OnPlayClicked;
        if (_settingsButton != null) _settingsButton.clicked -= OnSettingsClicked;
        if (_creditsButton != null) _creditsButton.clicked -= OnCreditsClicked;
        if (_quitButton != null) _quitButton.clicked -= OnQuitClicked;
    }

    private void OnPlayClicked()
    {
        Debug.Log("MainMenuController: Нажата кнопка ИГРАТЬ");
        _uiManager.SwitchScreen(GameScreen.Chat);
    }

    private void OnSettingsClicked()
    {
        Debug.Log("MainMenuController: Нажата кнопка НАСТРОЙКИ");
        _uiManager.SwitchScreen(GameScreen.Settings);
    }

    private void OnCreditsClicked()
    {
        Debug.Log("MainMenuController: Нажата кнопка РАЗРАБОТЧИКИ");
        // TODO: Реализовать экран разработчиков
    }

    private void OnQuitClicked()
    {
        Debug.Log("MainMenuController: Нажата кнопка ВЫХОД");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
