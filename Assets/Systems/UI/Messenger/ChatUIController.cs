using System;
using System.Collections;
using System.Collections.Generic;
using CustomLogger;
using DialogueSystem.Editor.UI;
using Systems.ResourceLoading.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Systems.UI.Messenger
{
    /// <summary>
    /// Публичный контроллер чат-интерфейса.
    /// Фасад: проксирует вызовы в специализированные менеджеры.
    /// Сохраняет публичное API для обратной совместимости с DialogueManager.
    /// </summary>
    public class ChatUIController : MonoBehaviour
    {
        /// <summary>
        /// Глобальная ссылка на экземпляр контроллера.
        /// </summary>
        public static ChatUIController Instance { get; private set; }

        [Header("Ссылки")]
        [SerializeField] private UIManager _uiManager;

        [Header("Настройки задержек")]
        [SerializeField] private float _defaultDelayBetweenMessages = 1.0f;
        [SerializeField] private bool _useDynamicTypingDelay = true;
        [SerializeField] private float _typingSpeedFactor = 0.05f;
        [SerializeField] private float _fixedTypingDelay = 1.5f;
        [SerializeField] private float _userMessageDelay = 0.3f;

        [Header("Лимиты и контент")]
        [SerializeField] private int _maxMessages = 50;
        [SerializeField] private string _defaultIncomeSenderName = "Отправитель";
        [SerializeField] private string _defaultUserSenderName = "Пользователь";
        [SerializeField] private Sprite _defaultAvatar;

        [Header("Ввод")]
        [SerializeField] private float _scrollDebounceMs = 250f;

        [Header("Scroll Settings")]
        [SerializeField] private float _scrollSpeed = 3f;
        [SerializeField] private float _inertiaDrag = 5f;
        [SerializeField] private float _elasticityStrength = 800f;
        [SerializeField] private float _elasticityDrag = 20f;
        [SerializeField] private float _shortClickTimeThreshold = 0.25f;
        [SerializeField] private float _clickMovementThreshold = 10f;

        #region События (Public API preserved)
        /// <summary> Вызывается при отправке входящего изображения. </summary>
        public event Action<Sprite, string> OnIncomeImageSent;
        /// <summary> Вызывается при отправке входящего текстового сообщения. </summary>
        public event Action<string, string> OnIncomeMessageSent;
        /// <summary> Вызывается при отправке сообщения пользователем. </summary>
        public event Action<string> OnUserMessageSent;
        /// <summary> Вызывается при отображении панели выбора вариантов. </summary>
        public event Action OnOptionsShown;
        /// <summary> Вызывается при выборе опции пользователем (индекс, текст). </summary>
        public event Action<int, string> OnOptionSelected;
        /// <summary> Вызывается после полной очистки истории чата. </summary>
        public event Action OnMessagesCleared;
        /// <summary> Событие начала демонстрационного режима. </summary>
        public event Action OnDemoStarted;
        /// <summary> Событие завершения демонстрационного режима. </summary>
        public event Action OnDemoFinished;
        /// <summary> Сигнал для продвижения диалога вперед. </summary>
        public event Action OnUserAdvanceInput;
        #endregion

        #region Публичные свойства
        public float DefaultDelayBetweenMessages { get => _defaultDelayBetweenMessages; set => _defaultDelayBetweenMessages = value; }
        public bool UseDynamicTypingDelay { get => _useDynamicTypingDelay; set => _useDynamicTypingDelay = value; }
        public float TypingSpeedFactor { get => _typingSpeedFactor; set => _typingSpeedFactor = value; }
        public float FixedTypingDelay { get => _fixedTypingDelay; set => _fixedTypingDelay = value; }
        #endregion

        #region Private Fields
        private VisualElement _rootVisualElement;
        private bool _isUIInitialized = false;
        private readonly Queue<Action> _pendingCommands = new Queue<Action>();
        private IResourceLoader _resourceLoader;

        private ChatResourceManager _resourceManager;
        private ChatMessageManager _messageManager;
        private ChatOptionsManager _optionsManager;
        private ChatInputManager _inputManager;
        private ChatScrollManager _scrollManager;
        private ChatEffectsManager _effectsManager;
        private ChatUiTester _tester;

        private Action _testerStartedHandler;
        private Action _testerFinishedHandler;
        #endregion

        #region Initialization

        /// <summary>
        /// Единственная точка получения IResourceLoader. Вызывается оркестратором (GameDirector) до Start().
        /// </summary>
        public void Construct(IResourceLoader resourceLoader)
        {
            if (_resourceLoader != null)
            {
                CUL.LogWarning("[ChatUIController] Construct вызван повторно. Игнорирую.", this);
                return;
            }
            _resourceLoader = resourceLoader ?? throw new ArgumentNullException(nameof(resourceLoader));
            CUL.SLog("Загрузчик ресурсов успешно внедрен через Construct", this);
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
                CUL.SLog("Удаление дубликата контроллера чата", this);
                Destroy(gameObject);
                return;
            }
        }

        private void Start()
        {
            if (_resourceLoader == null)
            {
                CUL.LogWarning("[ChatUIController] ResourceLoader не инъектирован через Construct. Работа с ресурсами недоступна.", this);
            }

            if (_uiManager == null)
                _uiManager = FindAnyObjectByType<UIManager>();

            if (_uiManager != null)
            {
                _uiManager.OnScreenChanged += HandleScreenChanged;
                _uiManager.OnOverlayOpened += HandleOverlayOpened;
                _uiManager.OnOverlayClosed += HandleOverlayClosed;
                TryInitializeFromCurrentScreen();
            }
            else
            {
                CUL.LogWarning("UIManager не найден! Запуск в fallback режиме.", this);
                InitializeUI();
            }

            DialogueInputUtility.ScrollDebounceMs = _scrollDebounceMs;

            _tester = GetComponent<ChatUiTester>();
            _testerStartedHandler = () => OnDemoStarted?.Invoke();
            _testerFinishedHandler = () => OnDemoFinished?.Invoke();

            if (_tester != null)
            {
                _tester.OnTestStarted += _testerStartedHandler;
                _tester.OnTestFinished += _testerFinishedHandler;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;

            if (_uiManager != null)
            {
                _uiManager.OnScreenChanged -= HandleScreenChanged;
                _uiManager.OnOverlayOpened -= HandleOverlayOpened;
                _uiManager.OnOverlayClosed -= HandleOverlayClosed;
            }

            _effectsManager?.Unregister();
            _inputManager?.Unregister();
            _scrollManager?.Unregister();

            if (_tester != null)
            {
                _tester.OnTestStarted -= _testerStartedHandler;
                _tester.OnTestFinished -= _testerFinishedHandler;
            }
        }

        private void Update()
        {
            if (gameObject.activeInHierarchy && _rootVisualElement != null)
            {
                _inputManager?.CheckDialogueAdvanceInput();
                _scrollManager?.Update();
            }
        }

        private void HandleScreenChanged(GameScreen screen, VisualElement screenRoot)
        {
            if (screen == GameScreen.Chat)
            {
                InitializeUI(screenRoot);
            }
        }

        private void HandleOverlayOpened(GameScreen screen, VisualElement element)
        {
            // Если открыт Phone (оверлей), не применяем blur к чату
            if (screen == GameScreen.Phone)
            {
                _effectsManager?.SetOverlayActive(true);
            }
            else
            {
                SetBlur(true);
            }
        }

        private void HandleOverlayClosed(GameScreen screen)
        {
            if (screen == GameScreen.Phone)
            {
                _effectsManager?.SetOverlayActive(false);
            }
            else if (_uiManager != null && !_uiManager.HasAnyOverlayOpen)
            {
                SetBlur(false);
            }
        }

        private void TryInitializeFromCurrentScreen()
        {
            if (_uiManager == null || _uiManager.CurrentScreen != GameScreen.Chat)
                return;

            var currentScreenRoot = _uiManager.GetCurrentScreenElement();
            if (currentScreenRoot == null)
            {
                CUL.LogWarning("UIManager reports Chat screen as active, but the screen root is missing.", this);
                return;
            }

            InitializeUI(currentScreenRoot);
        }

        public void InitializeUI(VisualElement screenRoot = null)
        {
            CUL.Log("[ChatUIController] InitializeUI STARTED.", this);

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

            FindUIElementsAndCreateManagers();
            ValidateEssentialElements();

            _isUIInitialized = true;
            int commandsCount = _pendingCommands.Count;
            CUL.Log($"[ChatUIController] UI initialized. Pending commands: {commandsCount}", this);
            ProcessPendingCommands();

            CUL.Success($"UI инициализирован. Выполнено {commandsCount} отложенных команд.", this);
        }

        private void FindUIElementsAndCreateManagers()
        {
            var messageHandler = _rootVisualElement.Q<VisualElement>("MessageHandler");
            var optionContainer = _rootVisualElement.Q<VisualElement>("OptionContainer");
            var contentContainer = _rootVisualElement.Q<VisualElement>("ContentContainer");
            var scrollView = _rootVisualElement.Q<ScrollView>("ChatMessagesSrollView");
            var bottomBar = _rootVisualElement.Q<VisualElement>("BottomBar");
            var hideBottomBarButton = _rootVisualElement.Q<Button>("HideBottomBarButton");

            CUL.Log($"[ChatUIController] FindUIElements: MessageHandler={(messageHandler == null ? "NULL!!!" : "OK")}, " +
                      $"OptionContainer={(optionContainer == null ? "NULL" : "OK")}, " +
                      $"ContentContainer={(contentContainer == null ? "NULL" : "OK")}, " +
                      $"ScrollView={(scrollView == null ? "NULL" : "OK")}", this);

            // Resource Manager — ленивое создание только если loader инъектирован
            if (_resourceLoader != null)
            {
                _resourceManager = new ChatResourceManager(_resourceLoader);
            }
            else
            {
                CUL.LogWarning("[ChatUIController] ChatResourceManager не создан: ResourceLoader отсутствует.", this);
            }

            // Message Manager
            _messageManager = new ChatMessageManager(
                this, messageHandler, _resourceManager,
                _maxMessages, _defaultIncomeSenderName, _defaultUserSenderName, _defaultAvatar);

            // Options Manager
            _optionsManager = new ChatOptionsManager(this, optionContainer, contentContainer, _resourceManager);

            // Input Manager
            _inputManager = new ChatInputManager(_rootVisualElement);

            // Scroll Manager (если ScrollView найден)
            if (scrollView != null)
            {
                _scrollManager = new ChatScrollManager(
                    scrollView, _scrollSpeed, _inertiaDrag,
                    _elasticityStrength, _elasticityDrag,
                    _shortClickTimeThreshold, _clickMovementThreshold);
            }

            // Effects Manager
            _effectsManager = new ChatEffectsManager(_rootVisualElement, bottomBar, hideBottomBarButton);

            // Проксирование событий
            _messageManager.OnIncomeMessageSent += (text, sender) => OnIncomeMessageSent?.Invoke(text, sender);
            _messageManager.OnIncomeImageSent += (image, sender) => OnIncomeImageSent?.Invoke(image, sender);
            _messageManager.OnUserMessageSent += text => OnUserMessageSent?.Invoke(text);
            _messageManager.OnMessagesCleared += () => OnMessagesCleared?.Invoke();
            _optionsManager.OnOptionsShown += () => OnOptionsShown?.Invoke();
            _optionsManager.OnOptionSelected += (index, text) => OnOptionSelected?.Invoke(index, text);
            _inputManager.OnUserAdvanceInput += () => OnUserAdvanceInput?.Invoke();
        }

        private void ValidateEssentialElements()
        {
            if (_rootVisualElement.Q<VisualElement>("MessageHandler") == null)
                CUL.LogWarning("MessageHandler не найден в UXML.", this);
            if (_rootVisualElement.Q<VisualElement>("OptionContainer") == null)
                CUL.LogWarning("OptionContainer не найден в UXML.", this);
            if (_rootVisualElement.Q<VisualElement>("ContentContainer") == null)
                CUL.LogWarning("ContentContainer не найден в UXML.", this);
        }

        private void ProcessPendingCommands()
        {
            CUL.Log($"[ChatUIController] Processing {_pendingCommands.Count} pending commands...", this);
            while (_pendingCommands.Count > 0)
            {
                var command = _pendingCommands.Dequeue();
                try
                {
                    command?.Invoke();
                }
                catch (Exception ex)
                {
                    CUL.LogError($"[ChatUIController] Pending command failed: {ex.Message}", this);
                }
            }
            CUL.Log("[ChatUIController] Pending commands finished.", this);
        }

        #endregion

        #region Public API: Messages (Proxy)

        public void SendIncomeMessageImage(Sprite image, string senderName = null, Sprite avatar = null, int? delayMs = null)
        {
            if (!_isUIInitialized)
            {
                _pendingCommands.Enqueue(() => SendIncomeMessageImage(image, senderName, avatar, delayMs));
                return;
            }

            float delay = CalculateDelay(delayMs, null);
            _messageManager?.SendIncomeMessageImage(image, senderName, avatar, delay);
        }

        public void SendIncomeMessage(string text, string senderName = null, Sprite avatar = null, int? delayMs = null)
        {
            if (!_isUIInitialized)
            {
                _pendingCommands.Enqueue(() => SendIncomeMessage(text, senderName, avatar, delayMs));
                return;
            }

            float delay = CalculateDelay(delayMs, text);
            _messageManager?.SendIncomeMessage(text, senderName, avatar, delay);
        }

        public void SendUserMessage(string text, int? delayMs = null)
        {
            if (!_isUIInitialized)
            {
                _pendingCommands.Enqueue(() => SendUserMessage(text, delayMs));
                return;
            }

            float delay = delayMs.HasValue ? delayMs.Value / 1000f : _userMessageDelay;
            _messageManager?.SendUserMessage(text, delay);
        }

        public void ClearAllMessages()
        {
            if (!_isUIInitialized)
            {
                _pendingCommands.Enqueue(() => ClearAllMessages());
                return;
            }
            _messageManager?.ClearAllMessages();
        }

        #endregion

        #region Public API: Options (Proxy)

        public void ShowOptions(params string[] options)
        {
            CUL.Log($"[ChatUIController] ShowOptions CALLED with {options?.Length ?? 0} options. Initialized={_isUIInitialized}", this);
            if (!_isUIInitialized)
            {
                _pendingCommands.Enqueue(() => ShowOptions(options));
                return;
            }
            _optionsManager?.ShowOptions(options);
        }

        public WaitForChatInput WaitForInput(params string[] options)
        {
            ShowOptions(options);
            return new WaitForChatInput(this);
        }

        public void HideOptionsPanel()
        {
            if (!_isUIInitialized)
            {
                _pendingCommands.Enqueue(() => HideOptionsPanel());
                return;
            }
            _optionsManager?.HideOptionsPanel();
        }

        public void ClearAllOptions()
        {
            if (!_isUIInitialized)
            {
                _pendingCommands.Enqueue(() => ClearAllOptions());
                return;
            }
            _optionsManager?.ClearAllOptions();
        }

        #endregion

        #region Public API: Effects (Proxy)

        public void SetBlur(bool enabled)
        {
            if (!_isUIInitialized)
            {
                _pendingCommands.Enqueue(() => SetBlur(enabled));
                return;
            }
            _effectsManager?.SetBlur(enabled);
        }

        public void ToggleBlur() => _effectsManager?.ToggleBlur();

        #endregion

        #region Public API: Input (Proxy)

        public void SetAdvanceInputEnabled(bool enabled)
        {
            if (!_isUIInitialized)
            {
                _pendingCommands.Enqueue(() => SetAdvanceInputEnabled(enabled));
                return;
            }
            _inputManager?.SetAdvanceInputEnabled(enabled);
        }

        #endregion

        #region Public API: Resource Loading (Proxy)

        public Sprite LoadAvatar(string characterName, string avatarId)
        {
            return _resourceManager?.LoadAvatar(characterName, avatarId);
        }

        #endregion

        #region Public API: Demo / Test (Legacy Proxy to Tester)

        public void StartDemo()
        {
            if (_tester == null)
            {
                CUL.LogWarning("StartDemo: ChatUiTester не найден на этом GameObject. Добавьте компонент ChatUiTester.", this);
                return;
            }
            _tester.RunSelfTest();
        }

        public void StopDemo()
        {
            _tester?.StopSelfTest();
        }

        #endregion

        #region Private Helpers

        private float CalculateDelay(int? manualDelayMs, string text)
        {
            if (manualDelayMs.HasValue) return manualDelayMs.Value / 1000f;
            if (_useDynamicTypingDelay && !string.IsNullOrEmpty(text))
                return Mathf.Max(_defaultDelayBetweenMessages, text.Length * _typingSpeedFactor);
            return _fixedTypingDelay;
        }

        #endregion

        #region Helper Classes

        /// <summary>
        /// Позволяет корутине ждать, пока пользователь не выберет вариант ответа.
        /// </summary>
        public class WaitForChatInput : CustomYieldInstruction
        {
            private bool _received = false;
            private Action<int, string> _handler;
            private ChatUIController _controller;

            public WaitForChatInput(ChatUIController controller)
            {
                _controller = controller;
                _handler = (i, t) => { _received = true; _controller.OnOptionSelected -= _handler; };
                _controller.OnOptionSelected += _handler;
            }

            public override bool keepWaiting => !_received;
        }

        #endregion
    }
}