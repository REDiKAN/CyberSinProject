using CustomLogger;
using DialogueSystem.Editor.UI;
using UnityEngine;

/// <summary>
/// Простой контроллер для управления главным меню.
/// Содержит публичные методы для вызова через UIInteractionManager.
/// </summary>
public class MenuController : MonoBehaviour
{
    private UIManager _uiManager;
    
    private void Awake()
    {
        // Автоматически находим UIManager на сцене
        _uiManager = FindAnyObjectByType<UIManager>();
        if (_uiManager == null)
        {
            CUL.LogError("UIManager не найден!");
        }
    }

    /// <summary>
    /// Запускает игру (переход в чат). Вызывается через UIInteractionManager.
    /// </summary>
    public void StartGame()
    {
        CUL.Log("Starting game...");
        if (_uiManager != null)
        {
            _uiManager.SwitchScreen(GameScreen.Chat);
        }
    }

    /// <summary>
    /// Открывает настройки. Вызывается через UIInteractionManager.
    /// </summary>
    public void OpenSettings()
    {
        CUL.Log("Opening settings...");
        if (_uiManager != null)
        {
            _uiManager.SwitchScreen(GameScreen.Settings);
        }
    }

    /// <summary>
    /// Выход из игры. Вызывается через UIInteractionManager.
    /// </summary>
    public void ExitGame()
    {
        CUL.Log("Exiting game...");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
