using CustomLogger;
using DialogueSystem.Editor.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace Systems.UI.Messenger
{
    public class PhoneController : MonoBehaviour
    {
        private UIManager _uiManager;
        private ChatUIController _chatUI;
        private DialogueSystem.DialogueManager _dialogueManager;

        private void Awake()
        {
            _uiManager = FindAnyObjectByType<UIManager>();
            _chatUI = ChatUIController.Instance;
            _dialogueManager = FindAnyObjectByType<DialogueSystem.DialogueManager>();

            if (_uiManager == null)
                CUL.LogError("PhoneController: UIManager не найден на сцене!");
        }

        public void OpenPhone()
        {
            if (_uiManager == null) return;
            if (_uiManager.HasAnyOverlayOpen)
            {
                CUL.LogWarning("PhoneController: Телефон уже открыт. Игнорирую повторный вызов.");
                return;
            }
            CUL.Log("Открытие телефона");
            _uiManager.SwitchScreen(GameScreen.Phone);
            var phoneElement = _uiManager.GetScreenElement(GameScreen.Phone);
            if (phoneElement != null) OnPhoneOverlayOpened(phoneElement);
        }

        public void OnPhoneOverlayOpened(VisualElement phoneRoot)
        {
            if (_chatUI != null && phoneRoot != null)
            {
                _chatUI.InitializeUI(phoneRoot);
                _chatUI.ClearAllMessages();
                CUL.Log("ChatUI инициализирован для Phone-оверлея");
            }

            var closeButton = phoneRoot.Q<Button>("ClosePhoneButton");
            if (closeButton != null)
            {
                closeButton.clicked -= ClosePhone;
                closeButton.clicked += ClosePhone;
                 
                CUL.Log("Кнопка ClosePhoneButton найдена и подписана программно.");
            }
            else CUL.LogError("Кнопка ClosePhoneButton не найдена в UXML. Проверьте атрибут name.");
        }

        public void ClosePhone()
        {
            if (_uiManager == null) return;

            CUL.Log("[TRACE] ClosePhone вызван");

            if (!_uiManager.HasAnyOverlayOpen)
            {
                CUL.LogWarning("PhoneController: Нет открытых оверлеев. Игнорирую вызов ClosePhone.");
                return;
            }
            CUL.Log("Закрытие телефона");
            _uiManager.CloseCurrentOverlay();
        }
    }
}