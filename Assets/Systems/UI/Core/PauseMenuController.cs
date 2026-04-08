using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// Контроллер меню паузы.
/// Обрабатывает кнопки продолжения, настроек и выхода.
/// </summary>
public class PauseMenuController : MonoBehaviour
{
    [Header("UI Elements")]
    [SerializeField] private Button _continueButton;
    [SerializeField] private Button _settingsButton;
    [SerializeField] private Button _exitButton;

    private UIManager _uiManager;

    private void Awake()
    {
        _uiManager = FindAnyObjectByType<UIManager>();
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
            Debug.LogWarning("PauseMenuController: UIDocument не найден на этом объекте!");
            return;
        }

        _continueButton = root.Q<Button>("ContinueButton");
        _settingsButton = root.Q<Button>("SettingsButton");
        _exitButton = root.Q<Button>("ExitButton");
    }

    private void RegisterCallbacks()
    {
        if (_continueButton != null)
            _continueButton.clicked += OnContinueButtonClicked;

        if (_settingsButton != null)
            _settingsButton.clicked += OnSettingsButtonClicked;

        if (_exitButton != null)
            _exitButton.clicked += OnExitButtonClicked;
    }

    private void UnregisterCallbacks()
    {
        if (_continueButton != null)
            _continueButton.clicked -= OnContinueButtonClicked;

        if (_settingsButton != null)
            _settingsButton.clicked -= OnSettingsButtonClicked;

        if (_exitButton != null)
            _exitButton.clicked -= OnExitButtonClicked;
    }

    private void OnContinueButtonClicked()
    {
        Debug.Log("PauseMenu: Продолжение игры");
        if (_uiManager != null)
        {
            _uiManager.CloseOverlay();
        }
    }

    private void OnSettingsButtonClicked()
    {
        Debug.Log("PauseMenu: Открытие настроек");
        if (_uiManager != null)
        {
            // Открываем настройки как вложенный оверлей
            _uiManager.SwitchScreen(GameScreen.Settings);
        }
    }

    private void OnExitButtonClicked()
    {
        Debug.Log("PauseMenu: Выход в главное меню");
        if (_uiManager != null)
        {
            // Закрываем все оверлеи и переходим в главное меню
            _uiManager.SwitchScreen(GameScreen.MainMenu);
        }
    }
}
