using System;
using System.Collections;
using System.Collections.Generic;
using UI.MobilePhoneMessager.Components.Buttons;
using UI.MobilePhoneMessager.Components.Messages;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI.MobilePhoneMessager
{
    /// <summary>
    /// Публичный контроллер чат-интерфейса с поддержкой событий и синглтон-архитектуры.
    /// Предоставляет API для управления сообщениями, опциями и диалоговыми сценариями.
    /// </summary>
    public class ChatUIController : MonoBehaviour
    {
        // ================================
        // Синглтон
        // ================================
        
        /// <summary>
        /// Единственный экземпляр контроллера для глобального доступа.
        /// </summary>
        public static ChatUIController Instance { get; private set; }
        
        // ================================
        // Конфигурация задержек
        // ================================
        
        [Header("Задержки")]
        [Tooltip("Задержка между сообщениями в секундах.")]
        [SerializeField] private float _defaultDelayBetweenMessages = 1.0f;
        
        [Tooltip("Использовать динамическую задержку (зависит от длины текста).")]
        [SerializeField] private bool _useDynamicTypingDelay = true;
        
        [Tooltip("Скорость набора текста: секунд на символ (для динамической задержки).")]
        [SerializeField] private float _typingSpeedFactor = 0.05f;
        
        [Tooltip("Фиксированная задержка набора (если динамическая отключена).")]
        [SerializeField] private float _fixedTypingDelay = 1.5f;
        
        [Tooltip("Задержка перед появлением сообщения пользователя.")]
        [SerializeField] private float _userMessageDelay = 0.3f;
        
        // ================================
        // Настройки чата
        // ================================
        
        [Header("Chat Settings")]
        [SerializeField] private int _maxMessages = 50;
        
        [Header("Default Message Settings")]
        [SerializeField] private string _defaultIncomeSenderName = "Отправитель";
        [SerializeField] private string _defaultUserSenderName = "Вы";
        [SerializeField] private Sprite _defaultAvatar;
        
        // ================================
        // События
        // ================================
        
        /// <summary>
        /// Событие отправки входящего сообщения (от персонажа).
        /// Параметры: текст сообщения, имя отправителя.
        /// </summary>
        public event Action<string, string> OnIncomeMessageSent;
        
        /// <summary>
        /// Событие отправки сообщения пользователя.
        /// Параметры: текст сообщения.
        /// </summary>
        public event Action<string> OnUserMessageSent;
        
        /// <summary>
        /// Событие показа панели опций.
        /// </summary>
        public event Action OnOptionsShown;
        
        /// <summary>
        /// Событие выбора опции пользователем.
        /// Параметры: индекс выбранной опции, текст опции.
        /// </summary>
        public event Action<int, string> OnOptionSelected;
        
        /// <summary>
        /// Событие очистки всех сообщений.
        /// </summary>
        public event Action OnMessagesCleared;
        
        /// <summary>
        /// Событие начала демонстрационного сценария.
        /// </summary>
        public event Action OnDemoStarted;
        
        /// <summary>
        /// Событие завершения демонстрационного сценария.
        /// </summary>
        public event Action OnDemoFinished;
        
        // ================================
        // Публичные свойства
        // ================================
        
        /// <summary>
        /// Задержка между сообщениями по умолчанию (в секундах).
        /// </summary>
        public float DefaultDelayBetweenMessages
        {
            get => _defaultDelayBetweenMessages;
            set => _defaultDelayBetweenMessages = value;
        }
        
        /// <summary>
        /// Использовать динамическую задержку набора текста.
        /// </summary>
        public bool UseDynamicTypingDelay
        {
            get => _useDynamicTypingDelay;
            set => _useDynamicTypingDelay = value;
        }
        
        /// <summary>
        /// Фактор скорости набора (секунды на символ).
        /// </summary>
        public float TypingSpeedFactor
        {
            get => _typingSpeedFactor;
            set => _typingSpeedFactor = value;
        }
        
        /// <summary>
        /// Фиксированная задержка набора текста.
        /// </summary>
        public float FixedTypingDelay
        {
            get => _fixedTypingDelay;
            set => _fixedTypingDelay = value;
        }
        
        // ================================
        // Приватные поля
        // ================================
        
        private VisualElement _messageHandler;
        private VisualElement _optionContainer;
        private VisualElement _contentContainer;
        private int _messageCount = 0;
        private bool _inputReceived = false;
        private Coroutine _demoCoroutine;
        
        // ================================
        // Инициализация
        // ================================
        
        private void Awake()
        {
            // Синглтон: уничтожаем дубликаты
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            
            InitializeUI();
        }
        
        private void InitializeUI()
        {
            var uidocument = GetComponent<UIDocument>();
            if (uidocument == null)
            {
                Debug.LogError("[ChatUIController] UIDocument не найден!");
                return;
            }
            
            var root = uidocument.rootVisualElement;
            _messageHandler = root.Q<VisualElement>("MessageHandler");
            _optionContainer = root.Q<VisualElement>("OptionContainer");
            _contentContainer = root.Q<VisualElement>("ContentContainer");
            
            if (_messageHandler == null || _optionContainer == null || _contentContainer == null)
            {
                Debug.LogError("[ChatUIController] Не все UI элементы найдены!");
            }
        }
        
        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }
        
        private void Start()
        {
            // Запускаем демонстрационный сценарий
            StartDemo();
        }
        
        // ================================
        // Публичное API: Сообщения
        // ================================
        
        /// <summary>
        /// Отправляет входящее сообщение от персонажа.
        /// </summary>
        /// <param name="text">Текст сообщения.</param>
        /// <param name="senderName">Имя отправителя (по умолчанию: настройка контроллера).</param>
        /// <param name="avatar">Аватар отправителя (по умолчанию: аватар по умолчанию).</param>
        /// <param name="delayMs">Ручная задержка в миллисекундах (null = использовать настройки).</param>
        public void SendIncomeMessage(
            string text, 
            string senderName = null, 
            Sprite avatar = null, 
            int? delayMs = null)
        {
            StartCoroutine(SendIncomeMessageRoutine(text, senderName, avatar, delayMs));
        }
        
        /// <summary>
        /// Отправляет сообщение пользователя.
        /// </summary>
        /// <param name="text">Текст сообщения.</param>
        /// <param name="delayMs">Задержка перед отправкой в миллисекундах.</param>
        public void SendUserMessage(string text, int? delayMs = null)
        {
            StartCoroutine(SendUserMessageRoutine(text, delayMs));
        }
        
        /// <summary>
        /// Отправляет сообщение с указанной задержкой (в секундах).
        /// </summary>
        public void SendIncomeMessageWithDelay(string text, float delaySeconds)
        {
            StartCoroutine(SendIncomeMessageRoutine(text, null, null, (int)(delaySeconds * 1000)));
        }
        
        // ================================
        // Публичное API: Опции
        // ================================
        
        /// <summary>
        /// Показывает панель опций с указанными вариантами выбора.
        /// </summary>
        /// <param name="options">Массив текстов вариантов.</param>
        public void ShowOptions(params string[] options)
        {
            StartCoroutine(ShowOptionsRoutine(options));
        }
        
        /// <summary>
        /// Показывает панель опций и ожидает выбора.
        /// </summary>
        /// <param name="options">Массив текстов вариантов.</param>
        /// <returns>Yield instruction для ожидания ввода.</returns>
        public WaitForChatInput WaitForInput(params string[] options)
        {
            ShowOptions(options);
            return new WaitForChatInput(this);
        }
        
        /// <summary>
        /// Скрывает панель опций.
        /// </summary>
        public void HideOptionsPanel()
        {
            _contentContainer?.RemoveFromClassList("UserMessageSelect");
        }
        
        // ================================
        // Публичное API: Управление
        // ================================
        
        /// <summary>
        /// Очищает все сообщения.
        /// </summary>
        public void ClearAllMessages()
        {
            _messageHandler?.Clear();
            _messageCount = 0;
            OnMessagesCleared?.Invoke();
        }
        
        /// <summary>
        /// Загружает аватарку из Resources.
        /// </summary>
        public Sprite LoadAvatar(string characterName, string avatarId)
        {
            var path = $"Characters/{characterName}/Avatars/{avatarId}"; 
            return Resources.Load<Sprite>(path);
        }
        
        // ================================
        // Публичное API: Демо
        // ================================
        
        /// <summary>
        /// Запускает демонстрационный сценарий.
        /// </summary>
        public void StartDemo()
        {
            if (_demoCoroutine != null)
            {
                StopCoroutine(_demoCoroutine);
            }
            _demoCoroutine = StartCoroutine(DemoRoutine());
        }
        
        /// <summary>
        /// Останавливает демонстрационный сценарий.
        /// </summary>
        public void StopDemo()
        {
            if (_demoCoroutine != null)
            {
                StopCoroutine(_demoCoroutine);
                _demoCoroutine = null;
                OnDemoFinished?.Invoke();
            }
        }
        
        // ================================
        // Корутины реализации
        // ================================
        
        private IEnumerator SendIncomeMessageRoutine(
            string text, 
            string senderName, 
            Sprite avatar, 
            int? delayMs)
        {
            // Вычисляем задержку
            float delay = CalculateDelay(delayMs, text);
            
            if (delay > 0)
            {
                yield return new WaitForSeconds(delay);
            }
            
            // Создаём сообщение
            var payload = new MessagePayload (text, senderName, avatar)
            {
                Text = text,
                SenderName = senderName ?? _defaultIncomeSenderName,
                Avatar = avatar ?? _defaultAvatar
            };
            
            CreateIncomeMessage(payload);
            
            // Вызываем событие
            OnIncomeMessageSent?.Invoke(text, payload.SenderName);
        }
        
        private IEnumerator SendUserMessageRoutine(string text, int? delayMs)
        {
            float delay = delayMs.HasValue 
                ? delayMs.Value / 1000f 
                : _userMessageDelay;
            
            if (delay > 0)
            {
                yield return new WaitForSeconds(delay);
            }
            
            var payload = new MessagePayload(text)
            {
                Text = text,
                SenderName = _defaultUserSenderName,
                Avatar = _defaultAvatar
            };
            
            CreateUserMessage(payload);
            
            // Вызываем событие
            OnUserMessageSent?.Invoke(text);
        }
        
        private IEnumerator ShowOptionsRoutine(string[] options)
        {
            Debug.Log($"[Debug] ShowOptionsRoutine вызван, опций: {options.Length}");
            Debug.Log($"[Debug] _optionContainer = {_optionContainer}");
    
            // Создаём новые кнопки с перегрузкой, принимающей индекс
            for (int i = 0; i < options.Length; i++)
            {
                int index = i;
                Debug.Log($"[Debug] Создаём кнопку: {options[i]}");
                CreateOptionButton(options[i], () =>
                {
                    HideOptionsPanel();
                    OnOptionSelected?.Invoke(index, options[index]);
                });
            }
    
            Debug.Log($"[Debug] Вызываем ShowOptionsPanel, _contentContainer = {_contentContainer}");
            ShowOptionsPanel();
            OnOptionsShown?.Invoke();
    
            yield break;
        }
        
        private IEnumerator DemoRoutine()
        {
            OnDemoStarted?.Invoke();
            // Очищаем перед началом
            ClearAllMessages();
            
            // Загружаем аватарку
            var avatarAlise = LoadAvatar("Alise", "01");
            
            // Сообщение 1: Привет от Алисы
            yield return SendIncomeMessageRoutine("Привет!", "Алиса", avatarAlise, 1000);
            // Сообщение 2: Ответ пользователя
            yield return SendUserMessageRoutine("Ну дарова", 1000);
            
            yield return new WaitForSeconds(1.0f);
            // Ожидаем ввод через события
            int selectedIndex = -1;
            Action<int, string> handler = (index, text) => 
            {
                selectedIndex = index;
            };
            
            OnOptionSelected += handler;
            ClearAllOptions();
            ShowOptions("Что как?", "Как настроение?");
            yield return new WaitForChatInput(this);
            
            // Обрабатываем выбор
            if (selectedIndex == 0)
            {
                HideOptionsPanel();
                yield return SendUserMessageRoutine("Что как?", 1000);
                yield return HideOptionsPanelWithDelay(1000);
            }
            else
            {
                yield return HideOptionsPanelWithDelay(1000);
                yield return SendUserMessageRoutine("Как настроение?", 2100);
            }
            
            OnOptionSelected -= handler;
            // Ответы
            yield return SendIncomeMessageRoutine("У меня всё хорошо", "Алиса", avatarAlise, 1000);
            yield return SendIncomeMessageRoutine("О, и у меня тоже!", "Кошатина", null, 1000);
            OnDemoFinished?.Invoke();
        }
        
        /// <summary>
        /// Скрывает панель опций с задержкой.
        /// </summary>
        /// <param name="milliseconds">Задержка в миллисекундах перед скрытием.</param>
        private IEnumerator HideOptionsPanelWithDelay(int milliseconds)
        {
            yield return new WaitForSeconds(milliseconds / 1000f);
            _contentContainer?.RemoveFromClassList("UserMessageSelect");
        }
        
        // ================================
        // Вспомогательные методы
        // ================================
        
        private float CalculateDelay(int? manualDelayMs, string text)
        {
            if (manualDelayMs.HasValue)
            {
                return manualDelayMs.Value / 1000f;
            }
            
            if (_useDynamicTypingDelay)
            {
                // Динамическая задержка: зависит от длины текста
                return Mathf.Max(_defaultDelayBetweenMessages, text.Length * _typingSpeedFactor);
            }
            
            return _fixedTypingDelay;
        }
        
        /// <summary>
        /// Создаёт кнопку выбора и добавляет её в OptionContainer.
        /// </summary>
        private OptionButton CreateOptionButton(string buttonText, System.Action onClick)
        {
            Debug.Log($"[Debug] CreateOptionButton: {buttonText}");
            var button = new OptionButton
            {
                ButtonText = buttonText
            };
    
            button.OnClick += onClick;
            _optionContainer.Add(button);
    
            Debug.Log($"[Debug] Кнопка добавлена в контейнер, _optionContainer.childCount = {_optionContainer.childCount}");
    
            return button;
        }
        
        /// <summary>
        /// Очищает все сообщения перед отображением новых.
        /// </summary>
        private void ClearAllMessagesOld()
        {
            _messageHandler.Clear();
            _messageCount = 0;
        }
        
        /// <summary>
        /// Обёртка для создания сообщений от персонажа.
        /// </summary>
        private IncomeMessage CreateIncomeMessage(MessagePayload payload)
        {
            var message = new IncomeMessage();
            ApplyPayloadToMessage(message, payload, _defaultIncomeSenderName);
            _messageHandler.Add(message);
            _messageCount++;
            return message;
        }
        
        /// <summary>
        /// Обёртка для создания сообщений от пользователя.
        /// </summary>
        private UserMessage CreateUserMessage(MessagePayload payload)
        {
            var message = new UserMessage();
            ApplyPayloadToMessage(message, payload, _defaultUserSenderName);
            _messageHandler.Add(message);
            _messageCount++;
            return message;
        }
        
        /// <summary>
        /// Применяет данные из пэйлоада к элементу сообщения.
        /// </summary>
        private void ApplyPayloadToMessage(MessageCustomElement message, MessagePayload payload, string defaultName)
        {
            message.MessageText = payload.Text ?? string.Empty;
            message.Name = !string.IsNullOrEmpty(payload.SenderName) ? payload.SenderName : defaultName;
            message.AvatarSprite = payload.Avatar;
        }
        
        /// <summary>
        /// Показывает панель с кнопками выбора (выдвигает снизу).
        /// </summary>
        private void ShowOptionsPanel()
        {
            _contentContainer?.AddToClassList("UserMessageSelect");
        }
        
        /// <summary>
        /// Скрывает панель с кнопками выбора и удаляет все кнопки.
        /// </summary>
        private void HideOptionsPanelOld()
        {
            _contentContainer?.RemoveFromClassList("UserMessageSelect");
        }
        
        /// <summary>
        /// Удаляет все кнопки выбора из OptionContainer.
        /// </summary>
        private void ClearAllOptions()
        {
            _optionContainer?.Clear();
        }
    }
    
    // ================================
    // Вспомогательные классы
    // ================================
    
    /// <summary>
    /// Yield instruction для ожидания ввода пользователя в чате.
    /// </summary>
    public class WaitForChatInput : CustomYieldInstruction
    {
        private readonly ChatUIController _controller;
        private bool _inputReceived;
        private Action<int, string> _handler;
        
        public WaitForChatInput(ChatUIController controller)
        {
            _controller = controller;
            _inputReceived = false;
            
            _handler = (index, text) =>
            {
                _inputReceived = true;
                _controller.OnOptionSelected -= _handler;
            };
            
            _controller.OnOptionSelected += _handler;
        }
        
        public override bool keepWaiting => !_inputReceived;
    }
    
    /// <summary>
    /// Конфигурация сообщения для публичного API.
    /// </summary>
    [Serializable]
    public class ChatMessageConfig
    {
        public string Text;
        public string SenderName;
        public Sprite Avatar;
        public int? DelayMs;
    }
}
