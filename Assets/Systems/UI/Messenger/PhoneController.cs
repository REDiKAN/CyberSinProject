using CustomLogger;
using DialogueSystem.Editor.UI;
using UnityEngine;

namespace Systems.UI.Messenger
{
    /// <summary>
    /// Контроллер оверлея "Телефон".
    /// Открывает и закрывает Phone поверх текущего экрана.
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

        public void OpenPhone()
        {
            CUL.Log("Открытие телефона");
            _uiManager?.SwitchScreen(GameScreen.Phone);
        }

        public void ClosePhone()
        {
            CUL.Log("Закрытие телефона");
            _uiManager?.CloseCurrentOverlay();
        }
    }
}
