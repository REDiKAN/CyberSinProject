using UnityEngine;

/// <summary>
/// Простой контроллер для управления главным меню.
/// Содержит методы для вызова через UIInteractionManager.
/// </summary>
public class MenuController : MonoBehaviour
{
    private UIManager _uiManager;

    private void Awake()
    {
        // Автоматически находим UIManager на сцене (на том же объекте или через Find)
        _uiManager = GetComponent<UIManager>();
        if (_uiManager == null)
        {
            _uiManager = FindObjectOfType<UIManager>();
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
            Debug.Log("MenuController: Запрос на открытие меню");
            _uiManager.SwitchScreen(GameScreen.MainMenu);
        }
    }

    /// <summary>
    /// Закрывает главное меню (верхний оверлей).
    /// </summary>
    /// <summary>
    /// Закрывает главное меню (верхний оверлей).
    /// </summary>
    public void CloseMainMenu()
    {
        Debug.Log($"<color=yellow>[MenuController] МЕТОД CloseMainMenu ВЫЗВАН!</color>");
        
        if (_uiManager != null)
        {
            Debug.Log($"<color=yellow>[MenuController] Попытка вызвать CloseOverlay...</color>");
            _uiManager.CloseOverlay();
        }
        else
        {
            Debug.LogError("[MenuController] UIManager равен null!");
        }
    }
}