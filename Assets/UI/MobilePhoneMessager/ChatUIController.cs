using System.Collections;
using UI.MobilePhoneMessager.Components.Buttons;
using UI.MobilePhoneMessager.Components.Messages;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI.MobilePhoneMessager
{
    public class ChatUIController : MonoBehaviour
    {
        [Header("Chat Settings")]
        [SerializeField] private int maxMessages = 50;

        [Header("Default Message Settings")]
        [SerializeField] private string defaultIncomeSenderName = "Отправитель";
        [SerializeField] private string defaultUserSenderName = "Вы";
        [SerializeField] private Sprite defaultAvatar;

        private VisualElement _messageHandler;
        private VisualElement _optionContainer;
        private VisualElement _contentContainer;
        private int _messageCount = 0;
        private bool _inputReceived = false;

        void Start()
        {
            var uidocument = GetComponent<UIDocument>();
            var root = uidocument.rootVisualElement;
            _messageHandler = root.Q<VisualElement>("MessageHandler");
            _optionContainer = root.Q<VisualElement>("OptionContainer");
            _contentContainer = root.Q<VisualElement>("ContentContainer");

            StartCoroutine(Sample());
        }

        /// <summary>
        /// Очищает все сообщения перед отображением новых.
        /// </summary>
        private void ClearAllMessages()
        {
            _messageHandler.Clear();
            _messageCount = 0;
        }

        /// <summary>
        /// Обёртка для создания сообщений от персонажа.
        /// </summary>
        /// <param name="payload">Конфигурация сообщения.</param>
        /// <returns>Созданный элемент сообщения.</returns>
        private IncomeMessage CreateIncomeMessage(MessagePayload payload)
        {
            var message = new IncomeMessage();

            ApplyPayloadToMessage(message, payload, defaultIncomeSenderName);

            _messageHandler.Add(message);
            _messageCount++;

            return message;
        }

        /// <summary>
        /// Обёртка для создания сообщений от пользователя.
        /// </summary>
        /// <param name="payload">Конфигурация сообщения.</param>
        /// <returns>Созданный элемент сообщения.</returns>
        private UserMessage CreateUserMessage(MessagePayload payload)
        {
            var message = new UserMessage();

            ApplyPayloadToMessage(message, payload, defaultUserSenderName);

            _messageHandler.Add(message);
            _messageCount++;

            return message;
        }

        /// <summary>
        /// Применяет данные из пэйлоада к элементу сообщения.
        /// </summary>
        /// <param name="message">Элемент сообщения.</param>
        /// <param name="payload">Данные для применения.</param>
        /// <param name="defaultName">Имя по умолчанию, если SenderName не указан.</param>
        private void ApplyPayloadToMessage(MessageCustomElement message, MessagePayload payload, string defaultName)
        {
            // Применяем текст
            message.MessageText = payload.Text ?? string.Empty;

            // Применяем имя: если указано — используем, иначе defaultName
            message.Name = !string.IsNullOrEmpty(payload.SenderName) ? payload.SenderName : defaultName;

            // Применяем аватарку: null обрабатывается внутри элемента
            message.AvatarSprite = payload.Avatar;
        }

        /// <summary>
        /// Создаёт кнопку выбора и добавляет её в OptionContainer.
        /// </summary>
        /// <param name="buttonText">Текст на кнопке.</param>
        /// <param name="onClick">Действие при клике.</param>
        private OptionButton CreateOptionButton(string buttonText, System.Action onClick)
        {
            var button = new OptionButton()
            {
                ButtonText = buttonText
            };

            button.OnClick += onClick;
            _optionContainer.Add(button);

            return button;
        }

        /// <summary>
        /// Показывает панель с кнопками выбора (выдвигает снизу).
        /// </summary>
        private void ShowOptionsPanel()
        {
            _contentContainer.AddToClassList("UserMessageSelect");
        }

        /// <summary>
        /// Скрывает панель с кнопками выбора и удаляет все кнопки.
        /// </summary>
        private void HideOptionsPanel()
        {
            _contentContainer.RemoveFromClassList("UserMessageSelect");
        }

        private IEnumerator HideOptionsPanelWhitDelay(int milliseconds)
        {
            yield return new WaitForSeconds(milliseconds / 1000f);
            _contentContainer.RemoveFromClassList("UserMessageSelect");
        }

        /// <summary>
        /// Удаляет все кнопки выбора из OptionContainer.
        /// </summary>
        private void ClearAllOptions()
        {
            _optionContainer.Clear();
        }

        /// <summary>
        /// Ожидание указанное количество миллисекунд (для использования в корутинах).
        /// </summary>
        /// <param name="milliseconds">Время задержки в миллисекундах.</param>
        private IEnumerator Delay(int milliseconds)
        {
            yield return new WaitForSeconds(milliseconds / 1000f);
        }

        /// <summary>
        /// Создаёт варианты выбора и ожидает клик пользователя.
        /// </summary>
        /// <param name="options">Массив текстов для кнопок.</param>
        /// <returns>Yield instruction для ожидания ввода.</returns>
        private WaitForInputResult WaitForInput(params (string text, System.Action onClick)[] options)
        {
            // Сбрасываем флаг ввода
            _inputReceived = false;

            // Создаём кнопки с обработчиками, которые сигнализируют о вводе
            foreach (var option in options)
            {
                CreateOptionButton(option.text, () =>
                {
                    option.onClick?.Invoke();
                    _inputReceived = true;
                });
            }

            ShowOptionsPanel();

            return new WaitForInputResult(this);
        }

        /// <summary>
        /// Внутренний класс для ожидания ввода пользователя.
        /// </summary>
        private class WaitForInputResult : CustomYieldInstruction
        {
            private readonly ChatUIController _controller;

            public WaitForInputResult(ChatUIController controller)
            {
                _controller = controller;
            }

            public override bool keepWaiting
            {
                get { return !_controller._inputReceived; }
            }
        }
        
        /// <summary>
        /// Загружает аватарку из Resources.
        /// </summary>
        /// <param name="characterName">Имя персонажа (папка).</param>
        /// <param name="avatarId">ID аватарки (имя файла без расширения).</param>
        /// <returns>Загруженный спрайт или null.</returns>
        private Sprite LoadAvatar(string characterName, string avatarId)
        {
            var path = $"Characters/{characterName}/Avatars/{avatarId}"; 
            return Resources.Load<Sprite>(path);
        }

        IEnumerator Sample()
        {
            yield return Delay(1000);
            var avatarAlise = LoadAvatar("Alise", "01");
            CreateIncomeMessage(new MessagePayload("Привет!", "Алиса", avatarAlise));

            yield return Delay(1000);
            CreateUserMessage(new MessagePayload("Ну дарова"));

            yield return Delay(2000);
            ClearAllOptions();

            ShowOptionsPanel();

            yield return WaitForInput(
                ("Что как?", () => {
                    HideOptionsPanel();
                }),
                ("Как настроение?", () => {
                    StartCoroutine(HideOptionsPanelWhitDelay(200));
                })
            );

            yield return Delay(600);
            CreateUserMessage(new MessagePayload("Что как?"));
            yield return Delay(1000);
            CreateIncomeMessage(new MessagePayload("У меня всё хорошо", "Алиса", avatarAlise));
            yield return Delay(1000);
            CreateIncomeMessage(new MessagePayload("О, и у меня тоже!", "Кошатина"));
        }
    }
}
