using DialogueSystem.Editor.UI;
using UnityEngine;

/// <summary>
/// Контроллер меню паузы.
/// Содержит публичные методы для вызова через UIInteractionManager.
/// </summary>
public class PauseMenuController : MonoBehaviour
{
    private UIManager _uiManager;

    private void Awake()
    {
        _uiManager = FindAnyObjectByType<UIManager>();
        if (_uiManager == null)
        {
            Debug.LogError("PauseMenuController: UIManager не найден!");
        }
    }

    /// <summary>
    /// Продолжает игру (закрывает паузу). Вызывается через UIInteractionManager.
    /// </summary>
    public void ContinueGame()
    {
        Debug.Log("PauseMenu: Продолжение игры");
        if (_uiManager != null)
        {
            _uiManager.CloseCurrentOverlay();
        }
    }

    /// <summary>
    /// Открывает настройки из паузы. Вызывается через UIInteractionManager.
    /// </summary>
    public void OpenSettings()
    {
        Debug.Log("PauseMenu: Открытие настроек");
        if (_uiManager != null)
        {
            _uiManager.SwitchScreen(GameScreen.Settings);
        }
    }

    /// <summary>
    /// Выход в главное меню. Вызывается через UIInteractionManager.
    /// </summary>
    public void ExitToMainMenu()
    {
        Debug.Log("PauseMenu: Выход в главное меню");
        if (_uiManager != null)
        {
            _uiManager.SwitchScreen(GameScreen.MainMenu);
        }
    }
}
