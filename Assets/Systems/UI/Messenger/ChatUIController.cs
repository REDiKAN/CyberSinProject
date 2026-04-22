// Assets/UI/MobilePhoneMessager/ChatUIController.cs
using DialogueSystem.Editor.UI;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using Systems.ResourceLoading.Core;
using UI.MobilePhoneMessager.Components.Buttons;
using UI.MobilePhoneMessager.Components.Messages;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI.MobilePhoneMessager
{
    /// <summary>
    /// Публичный контроллер чат-интерфейса с поддержкой событий и синглтон-архитектуры.
    /// Предоставляет API для управления сообщениями, опциями и диалоговыми сценариями.
    /// Интегрирован с системой унифицированного ввода (DialogueInputUtility).
    /// </summary>
    public class ChatUIController : MonoBehaviour
    {
        public static ChatUIController Instance { get; private set; }

        [Header("Links")]
        [Tooltip("Ссылка на UIManager для отслеживания смены экранов.")]
        [SerializeField] private UIManager _uiManager;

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

        [Space(20)]
        [Header("Настройки чата")]
        [SerializeField] private int _maxMessages = 50;

        [Header("Default Message Settings")]
        [SerializeField] private string _defaultIncomeSenderName = "Отправитель";
        [SerializeField] private string _defaultUserSenderName = "Пользователь";
        [SerializeField] private Sprite _defaultAvatar;
        [SerializeField] private Sprite testImage;
        [Tooltip("Включить демку")]
        [SerializeField] private bool _demoOn = true;

        [Header("Input Settings")]
        [Tooltip("Задержка между срабатываниями скролла для продвижения диалога (мс)")]
        [SerializeField] private float _scrollDebounceMs = 250f;

        #region События
        public event Action<Sprite, string> OnIncomeImageSent;
        public event Action<string, string> OnIncomeMessageSent;
        public event Action<string> OnUserMessageSent;
        public event Action OnOptionsShown;
        public event Action<int, string> OnOptionSelected;
        public event Action OnMessagesCleared;
        public event Action OnDemoStarted;
        public event Action OnDemoFinished;

        // === НОВОЕ: Событие для DialogueManager (продвижение диалога) ===
        public event Action OnUserAdvanceInput;
        #endregion

        #region Публичные свойства
        public float DefaultDelayBetweenMessages
        {
            get => _defaultDelayBetweenMessages;
            set => _defaultDelayBetweenMessages = value;
        }
        public bool UseDynamicTypingDelay
        {
            get => _useDynamicTypingDelay;
            set => _useDynamicTypingDelay = value;
        }
        public float TypingSpeedFactor
        {
            get => _typingSpeedFactor;
            set => _typingSpeedFactor = value;
        }
        public float FixedTypingDelay
        {
            get => _fixedTypingDelay;
            set => _fixedTypingDelay = value;
        }
        #endregion

        #region Приватные поля
        private VisualElement _messageHandler;
        private VisualElement _optionContainer;
        private VisualElement _contentContainer;
        private VisualElement _rootVisualElement;
        private int _messageCount = 0;
        private Coroutine _demoCoroutine;
        private bool _isDemoStarted = false;

        private IResourceLoader _resourceLoader;

        private bool _isAdvanceInputEnabled = false;

        private readonly List<Coroutine> _activeMessageRoutines = new List<Coroutine>();

        /// <summary>
        /// Безопасный запуск корутин сообщений с автоматическим трекингом.
        /// Позволяет корректно отменять отложенные сообщения при смене диалога.
        /// </summary>
        private void StartTrackedCoroutine(IEnumerator routine)
        {
            var coroutine = StartCoroutine(routine);
            _activeMessageRoutines.Add(coroutine);
        }
        #endregion

        #region Инициализация

        /// <summary>
        /// Внедрение зависимости загрузчика ресурсов.
        /// Вызывается при создании контроллера через DI контейнер или фабрику.
        /// </summary>
        public void Construct(IResourceLoader resourceLoader)
        {
            _resourceLoader = resourceLoader ?? throw new ArgumentNullException(nameof(resourceLoader));
        }

        private void Awake()
        {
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
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
            if (_uiManager != null)
            {
                _uiManager.OnScreenChanged -= HandleScreenChanged;
            }

            if (_rootVisualElement != null)
                _rootVisualElement.UnregisterCallback<PointerUpEvent>(OnRootPointerUp);
        }

        private void Start()
        {
            // Инициализация загрузчика ресурсов по умолчанию, если не был внедрён через Construct
            if (_resourceLoader == null)
            {
                Debug.Log("[ChatUIController] Start: IResourceLoader не внедрён, используем ProjectResourceLoader по умолчанию...");
                
                // Проверяем, что ProjectAssetCache.Instance доступен перед запуском корутины
                var cache = ProjectAssetCache.Instance;
                if (cache == null)
                {
                    Debug.LogWarning("[ChatUIController] ProjectAssetCache.Instance ещё не готов. Повторная попытка через 0.5с...");
                    Invoke(nameof(TryInitializeResourceLoader), 0.5f);
                }
                else
                {
                    StartCoroutine(WaitForAssetCacheAndCreateLoader());
                }
            }

            if (_uiManager == null)
            {
                _uiManager = FindAnyObjectByType<UIManager>();
            }
            if (_uiManager != null)
            {
                _uiManager.OnScreenChanged += HandleScreenChanged;
                TryInitializeFromCurrentScreen();
            }
            else
            {
                Debug.LogWarning("ChatUIController: UIManager не найден! Запуск в fallback режиме.");
                InitializeUI();
            }

            DialogueInputUtility.ScrollDebounceMs = _scrollDebounceMs;
        }

        private IEnumerator WaitForAssetCacheAndCreateLoader()
        {
            // Ждём появления ProjectAssetCache.Instance
            var cache = ProjectAssetCache.Instance;
            int timeout = 0;
            while (cache == null && timeout < 50) // Максимум 50 кадров (~0.8 сек)
            {
                yield return null;
                cache = ProjectAssetCache.Instance;
                timeout++;
            }

            if (cache == null)
            {
                Debug.LogError("[ChatUIController] ProjectAssetCache.Instance не появился после ожидания. Загрузка ресурсов невозможна.");
                yield break;
            }

            // Ждём полной инициализации кэша
            yield return cache.WaitUntilInitialized();

            // Теперь безопасно создаём загрузчик
            _resourceLoader = new ProjectResourceLoader(cache);
            Debug.Log("[ChatUIController] ProjectResourceLoader успешно создан.");
        }

        private void TryInitializeResourceLoader()
        {
            if (_resourceLoader != null) return;
            
            var cache = ProjectAssetCache.Instance;
            if (cache == null)
            {
                Debug.LogWarning("[ChatUIController] TryInitializeResourceLoader: ProjectAssetCache.Instance всё ещё null. Повторная попытка через 0.5с...");
                Invoke(nameof(TryInitializeResourceLoader), 0.5f);
                return;
            }
            
            StartCoroutine(WaitForAssetCacheAndCreateLoader());
        }

        private void TryInitializeFromCurrentScreen()
        {
            if (_uiManager == null || _uiManager.CurrentScreen != GameScreen.Chat)
            {
                return;
            }

            var currentScreenRoot = _uiManager.GetCurrentScreenElement();
            if (currentScreenRoot == null)
            {
                Debug.LogWarning("[ChatUIController] UIManager reports Chat screen as active, but the screen root is missing.");
                return;
            }

            InitializeUI(currentScreenRoot);

            if (_demoOn && !_isDemoStarted)
            {
                StartDemo();
                _isDemoStarted = true;
            }
        }

        private void HandleScreenChanged(GameScreen screen, VisualElement screenRoot)
        {
            if (screen == GameScreen.Chat)
            {
                InitializeUI(screenRoot);
                if (_demoOn && !_isDemoStarted)
                {
                    StartDemo();
                    _isDemoStarted = true;
                }
            }
        }

        private void Update()
        {
            if (gameObject.activeInHierarchy && _rootVisualElement != null && _isAdvanceInputEnabled)
            {
                CheckDialogueAdvanceInput();
            }
        }

        private void CheckDialogueAdvanceInput()
        {
            // 1. Проверка через утилиту (Клавиатура, Геймпад, Скролл, Тач)
            if (DialogueInputUtility.CheckAdvanceInput())
            {
                OnUserAdvanceInput?.Invoke();
                return;
            }
        }

        public void SetAdvanceInputEnabled(bool enabled)
        {
            _isAdvanceInputEnabled = enabled;
            DialogueInputUtility.SetInputEnabled(enabled);
        }
        #endregion

        #region Публичное API: Сообщения
        public void SendIncomeMessageImage(Sprite image, string senderName = null, Sprite avatar = null, int? delayMs = null)
            => StartTrackedCoroutine(SendIncomeMessageImageRoutine(image, senderName, avatar, delayMs));

        public void SendIncomeMessage(string text, string senderName = null, Sprite avatar = null, int? delayMs = null)
            => StartTrackedCoroutine(SendIncomeMessageRoutine(text, senderName, avatar, delayMs));

        public void SendUserMessage(string text, int? delayMs = null)
            => StartTrackedCoroutine(SendUserMessageRoutine(text, delayMs));

        public void SendIncomeMessageWithDelay(string text, float delaySeconds)
            => StartTrackedCoroutine(SendIncomeMessageRoutine(text, null, null, (int)(delaySeconds * 1000)));

        private void EnforceMessageLimit()
        {
            if (_maxMessages <= 0 || _messageHandler == null) return;
            while (_messageCount > _maxMessages && _messageHandler.childCount > 0)
            {
                _messageHandler.RemoveAt(0);
                _messageCount--;
            }
        }
        #endregion

        #region Публичное API: Опции
        public void ShowOptions(params string[] options)
        {
            StartCoroutine(ShowOptionsRoutine(options));
        }

        public WaitForChatInput WaitForInput(params string[] options)
        {
            ShowOptions(options);
            return new WaitForChatInput(this);
        }

        public void HideOptionsPanel()
        {
            _contentContainer?.RemoveFromClassList("UserMessageSelect");
        }
        #endregion

        #region Публичное API: Управление
        public void InitializeUI(VisualElement screenRoot = null)
        {
            VisualElement root;

            if (screenRoot != null)
                root = screenRoot;
            else
            {
                var uidocument = GetComponent<UIDocument>();
                if (uidocument == null) return;
                root = uidocument.rootVisualElement;
            }

            _rootVisualElement = root;
            _messageHandler = root.Q<VisualElement>("MessageHandler");
            _optionContainer = root.Q<VisualElement>("OptionContainer");
            _contentContainer = root.Q<VisualElement>("ContentContainer");

            if (_messageHandler == null || _optionContainer == null || _contentContainer == null)
                Debug.LogWarning("[ChatUIController] Не все UI элементы найдены при инициализации.");

            if (_rootVisualElement != null)
            {
                _rootVisualElement.UnregisterCallback<PointerUpEvent>(OnRootPointerUp);
                _rootVisualElement.RegisterCallback<PointerUpEvent>(OnRootPointerUp);
            }
        }

        /// <summary>
        /// Очищает все сообщения и безопасно отменяет отложенные корутины рендера.
        /// Устраняет состояние гонки при быстрой смене диалогов.
        /// </summary>
        public void ClearAllMessages()
        {
            // 1. Жестко останавливаем все ожидающие сообщения (чтобы они не вызывали ошибку после очистки)
            foreach (var routine in _activeMessageRoutines)
            {
                if (routine != null) StopCoroutine(routine);
            }
            _activeMessageRoutines.Clear();

            // 2. Очищаем UI
            if (_messageHandler != null)
            {
                _messageHandler.Clear();
            }
            _messageCount = 0;

            OnMessagesCleared?.Invoke();
        }

        public Sprite LoadAvatar(string characterName, string avatarId)
        {
            var path = $"Characters/{characterName}/Avatars/{avatarId}";
            
            if (_resourceLoader == null || !_resourceLoader.IsInitialized)
            {
                Debug.LogWarning("[ChatUIController] LoadAvatar: ResourceLoader не инициализирован, пробуем загрузить напрямую...");
                return ProjectAssetCache.Instance.GetAsset<Sprite>(path);
            }
            
            var task = _resourceLoader.LoadAsync<Sprite>(path);
            task.Wait();

            return task.Result;
        }
        #endregion

        #region Публичное API: Демо
        public void StartDemo()
        {
            if (_demoCoroutine != null)
            {
                StopCoroutine(_demoCoroutine);
            }
            _demoCoroutine = StartCoroutine(DemoRoutine());
        }

        public void StopDemo()
        {
            if (_demoCoroutine != null)
            {
                StopCoroutine(_demoCoroutine);
                _demoCoroutine = null;
                OnDemoFinished?.Invoke();
            }
        }
        #endregion

        #region Корутины реализации
        private IEnumerator SendIncomeMessageRoutine(
            string text,
            string senderName,
            Sprite avatar,
            int? delayMs)
        {
            float delay = CalculateDelay(delayMs, text);
            if (delay > 0)
            {
                yield return new WaitForSeconds(delay);
            }
            var payload = new MessagePayload(text, senderName, avatar)
            {
                Text = text,
                SenderName = senderName ?? _defaultIncomeSenderName,
                Avatar = avatar ?? _defaultAvatar
            };
            CreateIncomeMessage(payload);
            OnIncomeMessageSent?.Invoke(text, payload.SenderName);
        }

        private IEnumerator SendIncomeMessageImageRoutine(
            Sprite image,
            string senderName,
            Sprite avatar,
            int? delayMs)
        {
            float delay = delayMs.HasValue
                ? delayMs.Value / 1000f
                : _defaultDelayBetweenMessages;
            if (delay > 0)
            {
                yield return new WaitForSeconds(delay);
            }
            var payload = new ImageMessagePayload(senderName, avatar, image)
            {
                SenderName = senderName ?? _defaultIncomeSenderName,
                Avatar = avatar ?? _defaultAvatar,
                Image = image
            };
            CreateIncomeMessageImage(payload);
            OnIncomeImageSent?.Invoke(image, payload.SenderName);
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
            OnUserMessageSent?.Invoke(text);
        }

        private IEnumerator ShowOptionsRoutine(string[] options)
        {
            for (int i = 0; i < options.Length; i++)
            {
                int index = i;
                CreateOptionButton(options[i], () =>
                {
                    HideOptionsPanel();
                    OnOptionSelected?.Invoke(index, options[index]);
                });
            }
            ShowOptionsPanel();
            OnOptionsShown?.Invoke();
            yield break;
        }

        private IEnumerator DemoRoutine()
        {
            OnDemoStarted?.Invoke();
            ClearAllMessages();
            
            // Ждём инициализации ResourceLoader перед загрузкой ассетов
            if (_resourceLoader != null && !_resourceLoader.IsInitialized)
            {
                Debug.Log("[ChatUIController] DemoRoutine: Ожидание инициализации ResourceLoader...");
                yield return new WaitUntil(() => _resourceLoader.IsInitialized);
                Debug.Log("[ChatUIController] DemoRoutine: ResourceLoader инициализирован.");
            }
            
            // Загружаем аватар через новый интерфейс
            var avatarAlise = LoadAvatar("Alise", "01");
            
            yield return SendIncomeMessageImageRoutine(testImage, "Алиса", avatarAlise, 1000);
            yield return SendIncomeMessageRoutine("Привет! Я собака - ты собака. 🐷", "Алиса", avatarAlise, 1000);
            yield return SendUserMessageRoutine("Ну дарова", 1000);
            yield return new WaitForSeconds(1.0f);
            int selectedIndex = -1;
            Action<int, string> handler = (index, text) =>
            {
                selectedIndex = index;
            };
            OnOptionSelected += handler;
            ClearAllOptions();
            ShowOptions("Что как?", "Как настроение?");
            yield return new WaitForChatInput(this);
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
            yield return SendIncomeMessageRoutine("У меня всё хорошо", "Алиса", avatarAlise, 1000);
            yield return SendIncomeMessageRoutine("О, и у меня тоже!", "Кошатина", null, 1000);
            OnDemoFinished?.Invoke();
        }

        private IEnumerator HideOptionsPanelWithDelay(int milliseconds)
        {
            yield return new WaitForSeconds(milliseconds / 1000f);
            _contentContainer?.RemoveFromClassList("UserMessageSelect");
        }
        #endregion

        #region Вспомогательные методы
        private float CalculateDelay(int? manualDelayMs, string text)
        {
            if (manualDelayMs.HasValue)
                return manualDelayMs.Value / 1000f;

            if (_useDynamicTypingDelay)
                return Mathf.Max(_defaultDelayBetweenMessages, text.Length * _typingSpeedFactor);

            return _fixedTypingDelay;
        }

        private OptionButton CreateOptionButton(string buttonText, System.Action onClick)
        {
            var button = new OptionButton
                { ButtonText = buttonText };

            button.OnClick += onClick;
            _optionContainer.Add(button);
            return button;
        }

        private IncomeMessage CreateIncomeMessage(MessagePayload payload)
        {
            if (_messageHandler == null)
            {
                Debug.LogWarning("[ChatUIController] _messageHandler is null. Trying to re-initialize UI.");
                InitializeUI();

                if (_messageHandler == null)
                {
                    Debug.LogError("[ChatUIController] Failed to create message: _messageHandler is still null. Make sure Chat screen is loaded.");
                    return null;
                }
            }

            var message = new IncomeMessage();
            ApplyPayloadToMessage(message, payload, _defaultIncomeSenderName);
            _messageHandler.Add(message);
            _messageCount++;
            EnforceMessageLimit();
            return message;
        }

        private IncomeMessageImage CreateIncomeMessageImage(ImageMessagePayload payload)
        {
            if (_messageHandler == null)
            {
                Debug.LogWarning("[ChatUIController] _messageHandler is null in CreateIncomeMessageImage. Trying to re-initialize UI.");
                InitializeUI();

                if (_messageHandler == null)
                {
                    Debug.LogError("[ChatUIController] Failed to create image message: _messageHandler is still null.");
                    return null;
                }
            }

            var message = new IncomeMessageImage();
            ApplyPayloadToMessage(message, payload, _defaultIncomeSenderName);
            ApplyImageToMessage(message, payload);
            _messageHandler.Add(message);
            _messageCount++;
            EnforceMessageLimit();
            return message;
        }

        private UserMessage CreateUserMessage(MessagePayload payload)
        {
            if (_messageHandler == null)
            {
                Debug.LogWarning("[ChatUIController] _messageHandler is null in CreateUserMessage. Trying to re-initialize UI.");
                InitializeUI();

                if (_messageHandler == null)
                {
                    Debug.LogError("[ChatUIController] Failed to create user message: _messageHandler is still null.");
                    return null;
                }
            }

            var message = new UserMessage();
            ApplyPayloadToMessage(message, payload, _defaultUserSenderName);
            _messageHandler.Add(message);
            _messageCount++;
            EnforceMessageLimit();
            return message;
        }

        private void ApplyPayloadToMessage(MessageCustomElement message, MessagePayload payload, string defaultName)
        {
            message.MessageText = payload.Text ?? string.Empty;
            message.Name = !string.IsNullOrEmpty(payload.SenderName) ? payload.SenderName : defaultName;
            message.AvatarSprite = payload.Avatar;
        }

        private void ApplyImageToMessage(IncomeMessageImage message, ImageMessagePayload payload)
        {
            message.Image = payload.Image;
        }

        private void ShowOptionsPanel()
        {
            _contentContainer?.AddToClassList("UserMessageSelect");
        }

        public void ClearAllOptions()
        {
            _optionContainer?.Clear();
        }
        #endregion

        #region Вспомогательные классы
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

        [Serializable]
        public class ChatMessageConfig
        {
            public string Text;
            public string SenderName;
            public Sprite Avatar;
            public int? DelayMs;
        }
        #endregion

        // === НОВОЕ: Обработчик клика по UI ===
        private void OnRootPointerUp(PointerUpEvent evt)
        {
            // Если клик был по самому корню или фону (не по кнопкам/тексту)
            if (evt.target is Button || evt.target is TextField || evt.target is Slider)
                return;

            // Проверяем, включено ли прослушивание
            if (_isAdvanceInputEnabled)
            {
                OnUserAdvanceInput?.Invoke();
            }
        }
    }
}
