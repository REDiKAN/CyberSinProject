using CustomLogger;
using DialogueSystem;
using DialogueSystem.Editor.UI;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Systems.UI.Messenger
{
    public class PhoneController : MonoBehaviour
    {
        private UIManager _uiManager;
        private ChatUIController _chatUI;
        private DialogueManager _dialogueManager;

        private void Awake()
        {
            _uiManager = FindAnyObjectByType<UIManager>();
            _chatUI = ChatUIController.Instance;
            _dialogueManager = FindAnyObjectByType<DialogueManager>();

            if (_uiManager == null)
            {
                CUL.LogError("PhoneController: UIManager не найден на сцене!");
            }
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

            phoneRoot.RegisterCallback<PointerUpEvent>(evt =>
            {
                var activeOptions = phoneRoot.Query<Button>(className: "OptionButtonStyle").ToList();
                if (activeOptions.Count > 0)
                {
                    return;
                }

                VisualElement target = evt.target as VisualElement;
                bool isInteractive = false;

                while (target != null && target != phoneRoot)
                {
                    if (target is Button ||
                        target is TextField ||
                        target is Slider ||
                        target is Toggle ||
                        target is ScrollView)
                    {
                        isInteractive = true;
                        break;
                    }
                    target = target.parent;
                }

                if (!isInteractive) ClosePhone();
            });
        }

        public void ClosePhone()
        {
            if (_uiManager == null) return;

            if (!_uiManager.HasAnyOverlayOpen)
            {
                CUL.LogWarning("PhoneController: Нет открытых оверлеев. Игнорирую вызов ClosePhone.");
                return;
            }

            CUL.Log("Закрытие телефона");

            _uiManager.CloseOverlay();
        }
    }
}