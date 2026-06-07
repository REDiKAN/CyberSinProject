using CustomLogger;
using DialogueSystem.Editor.UI;
using System;
using System.Collections.Generic;
using Systems.ResourceLoading.Core;
using UnityEngine;
using UnityEngine.UIElements;
using Systems.UI.NavigationPanel;

namespace Systems.UI.Messenger
{
    public class ChatUIController : MonoBehaviour
    {
        public static ChatUIController Instance { get; private set; }

        [SerializeField] private UIManager _uiManager;
        [SerializeField] private float _defaultDelayBetweenMessages = 1.0f;
        [SerializeField] private bool _useDynamicTypingDelay = true;
        [SerializeField] private float _typingSpeedFactor = 0.05f;
        [SerializeField] private float _fixedTypingDelay = 1.5f;
        [SerializeField] private float _userMessageDelay = 0.3f;
        [SerializeField] private int _maxMessages = 50;
        [SerializeField] private string _defaultIncomeSenderName = "Отправитель";
        [SerializeField] private string _defaultUserSenderName = "Пользователь";
        [SerializeField] private Sprite _defaultAvatar;
        [SerializeField] private float _scrollDebounceMs = 250f;
        [SerializeField] private float _scrollSpeed = 3f;
        [SerializeField] private float _inertiaDrag = 5f;
        [SerializeField] private float _elasticityStrength = 800f;
        [SerializeField] private float _elasticityDrag = 20f;
        [SerializeField] private float _shortClickTimeThreshold = 0.25f;
        [SerializeField] private float _clickMovementThreshold = 10f;

        public event Action<Sprite, string> OnIncomeImageSent;
        public event Action<string, string> OnIncomeMessageSent;
        public event Action<string> OnUserMessageSent;
        public event Action OnOptionsShown;
        public event Action<int, string> OnOptionSelected;
        public event Action OnMessagesCleared;
        public event Action OnDemoStarted;
        public event Action OnDemoFinished;
        public event Action OnUserAdvanceInput;

        public float DefaultDelayBetweenMessages { get => _defaultDelayBetweenMessages; set => _defaultDelayBetweenMessages = value; }
        public bool UseDynamicTypingDelay { get => _useDynamicTypingDelay; set => _useDynamicTypingDelay = value; }
        public float TypingSpeedFactor { get => _typingSpeedFactor; set => _typingSpeedFactor = value; }
        public float FixedTypingDelay { get => _fixedTypingDelay; set => _fixedTypingDelay = value; }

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
        private NavigationPanelManager _navPanelManager;
        private ChatUiTester _tester;
        private Action _testerStartedHandler;
        private Action _testerFinishedHandler;
        private bool _isAdvanceInputEnabled = false;

        private Label _headerNameLabel;
        private AvatarCustomElement _headerAvatarImage;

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
            _navPanelManager?.Unregister();
            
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
                // Если это тот же самый корень, что и сейчас - игнорируем спам от UIManager
                if (_isUIInitialized && _rootVisualElement == screenRoot) return;
                InitializeUI(screenRoot); 
            } 
        }

        private void HandleOverlayOpened(GameScreen screen, VisualElement element)
        {
            if (screen == GameScreen.Phone)
            {
                _effectsManager?.SetOverlayActive(true);
            
                // АРХИТЕКТУРНАЯ ЗАЩИТА: Если UI уже инициализирован для этого же корня,
                // мы НЕ должны его переинициализировать. Иначе мы убьем рантайм-состояние 
                // (флаги ввода, сообщения, скролл).
                if (_isUIInitialized && _rootVisualElement == element)
                {
                    CUL.Log("[ChatUIController] Phone revealed. UI already initialized, skipping recreation.", this);
                    return;
                }

                if (element != null) InitializeUI(element);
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
                _isUIInitialized = false;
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
            // ==========================================
            // 1. TEARDOWN: Очистка старого состояния
            // ==========================================
            
            // Отписываем старые менеджеры от UI-элементов (кнопок, ScrollView).
            // Это критически важно, чтобы старые объекты не генерировали дублирующие события.
            _inputManager?.Unregister();
            _scrollManager?.Unregister();
            _effectsManager?.Unregister();
            _navPanelManager?.Unregister(); 

            // Отписываемся от событий старых менеджеров (используем именованные прокси-методы)
            if (_messageManager != null)
            {
                _messageManager.OnIncomeMessageSent -= OnProxyIncomeMessageSent;
                _messageManager.OnIncomeImageSent -= OnProxyIncomeImageSent;
                _messageManager.OnUserMessageSent -= OnProxyUserMessageSent;
                _messageManager.OnMessagesCleared -= OnProxyMessagesCleared;
            }
            if (_optionsManager != null)
            {
                _optionsManager.OnOptionsShown -= OnProxyOptionsShown;
                _optionsManager.OnOptionSelected -= OnProxyOptionSelected;
            }
            if (_inputManager != null)
            {
                _inputManager.OnUserAdvanceInput -= OnProxyUserAdvanceInput;
            }

            // Обнуляем ссылки, чтобы сборщик мусора (GC) мог безопасно уничтожить старые менеджеры
            _messageManager = null;
            _optionsManager = null;
            _inputManager = null;
            _scrollManager = null;
            _effectsManager = null;
            _navPanelManager = null;


            // ==========================================
            // 2. ПОИСК ЭЛЕМЕНТОВ
            // ==========================================
            var messageHandler = _rootVisualElement.Q<VisualElement>("MessageHandler");
            var optionContainer = _rootVisualElement.Q<VisualElement>("OptionContainer");
            var contentContainer = _rootVisualElement.Q<VisualElement>("ContentContainer");
            var scrollView = _rootVisualElement.Q<ScrollView>("ChatMessagesSrollView");
            var bottomBar = _rootVisualElement.Q<VisualElement>("BottomBar");
            var hideBottomBarButton = _rootVisualElement.Q<Button>("HideBottomBarButton");

            _headerNameLabel = _rootVisualElement.Q<Label>("HeaderNameLabel");
            _headerAvatarImage = _rootVisualElement.Q<AvatarCustomElement>("HeaderAvatarImage");

            CUL.Log($"[ChatUIController] FindUIElements: MessageHandler={(messageHandler == null ? "NULL!!!" : "OK")}, " +
                    $"OptionContainer={(optionContainer == null ? "NULL" : "OK")}, " +
                    $"ContentContainer={(contentContainer == null ? "NULL" : "OK")}, " +
                    $"ScrollView={(scrollView == null ? "NULL" : "OK")}", this);

            if (_resourceLoader != null && _resourceManager == null)
                _resourceManager = new ChatResourceManager(_resourceLoader);
            else if (_resourceLoader == null)
                CUL.LogWarning("[ChatUIController] ChatResourceManager не создан: ResourceLoader отсутствует.", this);


            // ==========================================
            // 3. SETUP: Создание новых менеджеров и подписка
            // ==========================================
            _messageManager = new ChatMessageManager(
                this, messageHandler, _resourceManager,
                _maxMessages, _defaultIncomeSenderName, _defaultUserSenderName, _defaultAvatar);

            _optionsManager = new ChatOptionsManager(this, optionContainer, contentContainer, _resourceManager);
            _inputManager = new ChatInputManager(_rootVisualElement);
            
            _inputManager.SetAdvanceInputEnabled(_isAdvanceInputEnabled);

            if (scrollView != null)
            {
                _scrollManager = new ChatScrollManager(
                    scrollView, _scrollSpeed, _inertiaDrag,
                    _elasticityStrength, _elasticityDrag,
                    _shortClickTimeThreshold, _clickMovementThreshold);
            }

            _effectsManager = new ChatEffectsManager(_rootVisualElement, bottomBar, hideBottomBarButton);
            
            // Инициализация NavigationPanelManager
            _navPanelManager = new NavigationPanelManager(_rootVisualElement, _uiManager);

            // Подписываемся на события через именованные методы-прокси
            _messageManager.OnIncomeMessageSent += OnProxyIncomeMessageSent;
            _messageManager.OnIncomeImageSent += OnProxyIncomeImageSent;
            _messageManager.OnUserMessageSent += OnProxyUserMessageSent;
            _messageManager.OnMessagesCleared += OnProxyMessagesCleared;
            
            _optionsManager.OnOptionsShown += OnProxyOptionsShown;
            _optionsManager.OnOptionSelected += OnProxyOptionSelected;
            
            _inputManager.OnUserAdvanceInput += OnProxyUserAdvanceInput;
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

        public void SetHeaderName(string name)
        {
            if (_headerNameLabel != null && !string.IsNullOrEmpty(name))
            {
                _headerNameLabel.text = name;
            }
        }

        public void SetHeaderIcon(Sprite sprite)
        {
            if (_headerAvatarImage != null && sprite != null)
            {
                _headerAvatarImage.AvatarSprite = sprite;
            }
        }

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

        public void SetBlur(bool enabled)
        {
            if (!_isUIInitialized)
            {
                _pendingCommands.Enqueue(() => SetBlur(enabled));
                return;
            }
            _effectsManager?.SetBlur(enabled);
        }

        public void ToggleBlur()
            => _effectsManager?.ToggleBlur();

        public void SetAdvanceInputEnabled(bool enabled)
        {
            _isAdvanceInputEnabled = enabled; // Сохраняем состояние на уровне контроллера
        
            if (!_isUIInitialized)
            {
                _pendingCommands.Enqueue(() => SetAdvanceInputEnabled(enabled));
                return;
            }
            _inputManager?.SetAdvanceInputEnabled(enabled);
        }

        public Sprite LoadAvatar(string characterName, string avatarId)
        { return _resourceManager?.LoadAvatar(characterName, avatarId); }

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
            => _tester?.StopSelfTest();

        private float CalculateDelay(int? manualDelayMs, string text)
        {
            if (manualDelayMs.HasValue) return manualDelayMs.Value / 1000f;
            if (_useDynamicTypingDelay && !string.IsNullOrEmpty(text))
                return Mathf.Max(_defaultDelayBetweenMessages, text.Length * _typingSpeedFactor);
            return _fixedTypingDelay;
        }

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
        
        
#region Event Proxies (для безопасной подписки/отписки от менеджеров)
    
        private void OnProxyIncomeMessageSent(string text, string sender) => OnIncomeMessageSent?.Invoke(text, sender);
        private void OnProxyIncomeImageSent(Sprite image, string sender) => OnIncomeImageSent?.Invoke(image, sender);
        private void OnProxyUserMessageSent(string text) => OnUserMessageSent?.Invoke(text);
        private void OnProxyMessagesCleared() => OnMessagesCleared?.Invoke();
        private void OnProxyOptionsShown() => OnOptionsShown?.Invoke();
        private void OnProxyOptionSelected(int index, string text) => OnOptionSelected?.Invoke(index, text);
        private void OnProxyUserAdvanceInput() => OnUserAdvanceInput?.Invoke();
    
#endregion
    }
}