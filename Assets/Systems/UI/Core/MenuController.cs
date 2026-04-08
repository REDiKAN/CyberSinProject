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
            Debug.LogError("MenuController: UIManager не найден!");
        }
    }

    /// <summary>
    /// Запускает игру (переход в чат). Вызывается через UIInteractionManager.
    /// </summary>
    public void StartGame()
    {
        Debug.Log("MenuController: Starting game...");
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
        Debug.Log("MenuController: Opening settings...");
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
        Debug.Log("MenuController: Exiting game...");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
