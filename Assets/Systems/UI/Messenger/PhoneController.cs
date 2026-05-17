using CustomLogger;
using DialogueSystem.Editor.UI;
using UnityEngine;

/// <summary>
/// Контроллер оверлея "Телефон".
/// Тупой: только открывает и закрывает Phone поверх текущего экрана.
/// </summary>
public class PhoneController : MonoBehaviour
{
    private UIManager _uiManager;

    private void Awake()
    {
        _uiManager = FindAnyObjectByType<UIManager>();
        if (_uiManager == null)
        {
            CUL.LogError("PhoneController: UIManager не найден на сцене!");
        }
    }

    /// <summary>
    /// Открывает Phone как оверлей.
    /// Вешай на кнопку через UIInteractionManager или вызывай из сценария новеллы.
    /// </summary>
    public void OpenPhone()
    {
        CUL.Log("Открытие телефона");
        _uiManager?.SwitchScreen(GameScreen.Phone);
    }

    /// <summary>
    /// Закрывает Phone (снимает текущий оверлей).
    /// </summary>
    public void ClosePhone()
    {
        CUL.Log("Закрытие телефона");
        _uiManager?.CloseCurrentOverlay();
    }
}