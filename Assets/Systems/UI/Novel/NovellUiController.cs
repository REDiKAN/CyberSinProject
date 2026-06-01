using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CustomLogger;
using DialogueSystem.Editor.UI;
using Systems.ResourceLoading.Core;
using Systems.UI.NavigationPanel;
using UnityEngine;
using UnityEngine.UIElements;

namespace Systems.UI.Novel
{
    public class NovellUiController : MonoBehaviour
    {
        public static NovellUiController Instance { get; private set; }

#region Inspector Settings

        [Header("Links")]
        [SerializeField] private UIManager _uiManager;

        [Header("Настройки текста")]
        [SerializeField] private float _typingSpeed = 0.05f;
        [SerializeField] private float _startDelay = 0.1f;
        [SerializeField] private bool _demoOn = true;

        [Header("Input Settings")]
        [SerializeField] private float _scrollDebounceMs = 250f;

        [Header("Character Slots")]
        [SerializeField] private int _characterSlotsCount = 4;

#endregion

#region Events (Public API preserved)

        public event Action OnTextFinished;
        public event Action OnTextStarted;
        public event Action<int, Sprite> OnCharacterSpriteChanged;
        public event Action<int> OnCharacterHidden;
        public event Action<Sprite> OnBackgroundChanged;
        public event Action OnDemoStarted;
        public event Action OnDemoFinished;
        public event Action OnUserAdvanceInput;
        public event Action OnOptionsShown;
        public event Action<int, string> OnOptionSelected;

#endregion

#region Private Fields

        private VisualElement _root;
        private bool _isUIInitialized = false;
        private Queue<Action> _pendingCommands = new Queue<Action>();

        private IResourceLoader _resourceLoader;
        private NovellBackgroundManager _bgManager;
        private NovellTextManager _textManager;
        private NovellCharacterManager _characterManager;
        private NovellOptionsManager _optionsManager;
        private NovellInputManager _inputManager;
        private NovellEffectsManager _effectsManager;
        private NovellUiTester _tester;
        private NavigationPanelManager _navPanelManager;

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
                CUL.LogWarning("[NovellUiController] Construct вызван повторно. Игнорирую.", this);
                return;
            }
            _resourceLoader = resourceLoader ?? throw new ArgumentNullException(nameof(resourceLoader));
            CUL.SLog("ResourceLoader внедрён в NovellUiController", this);
        }

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
                return;
            }
        }

        private void Start()
        {
            if (_resourceLoader == null)
            {
                CUL.LogWarning("[NovellUiController] ResourceLoader не инъектирован через Construct. Работа с ресурсами недоступна.", this);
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
                CUL.LogError(" UIManager не найден на сцене!");
            }

            DialogueInputUtility.ScrollDebounceMs = _scrollDebounceMs;

            _tester = GetComponent<NovellUiTester>();
            _testerStartedHandler = () => OnDemoStarted?.Invoke();
            _testerFinishedHandler = () => OnDemoFinished?.Invoke();

            if (_tester != null)
            {
                _tester.OnTestStarted += _testerStartedHandler;
                _tester.OnTestFinished += _testerFinishedHandler;
            }

            if (_demoOn && _tester != null && !_tester.IsRunning)
            {
                StartDemo();
            }
        }

        private void HandleOverlayOpened(GameScreen screen, VisualElement element)
        {
            SetBlur(true);
        }

        private void HandleOverlayClosed(GameScreen screen)
        {
            if (_uiManager != null && !_uiManager.HasAnyOverlayOpen)
                SetBlur(false);
        }

        private void TryInitializeFromCurrentScreen()
        {
            if (_uiManager == null || _uiManager.CurrentScreen != GameScreen.Novell)
                return;

            var currentScreenRoot = _uiManager.GetCurrentScreenElement();
            if (currentScreenRoot == null)
            {
                CUL.LogWarning(" UIManager reports Novell screen as active, but the screen root is missing.");
                return;
            }

            InitializeUI(currentScreenRoot);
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

            if (_tester != null)
            {
                _tester.OnTestStarted -= _testerStartedHandler;
                _tester.OnTestFinished -= _testerFinishedHandler;
            }
        }

        private void HandleScreenChanged(GameScreen screen, VisualElement screenRoot)
        {
            if (screen == GameScreen.Novell)
            {
                InitializeUI(screenRoot);
            }
        }

        public void InitializeUI(VisualElement screenRoot)
        {
            CUL.Log("[NovellUiController] InitializeUI STARTED.");
            _root = screenRoot;

            FindUIElementsAndCreateManagers();
            ValidateEssentialElements();
            ConfigureBackgroundOverlay();

            _isUIInitialized = true;
            int commandsCount = _pendingCommands.Count;
            CUL.Log("[NovellUiController] UI initialized. Pending commands: " + commandsCount);
            ProcessPendingCommands();

            CUL.Success("UI инициализирован. Выполнено " + commandsCount + " отложенных команд.");
        }

        private void FindUIElementsAndCreateManagers()
        {
            var backgroundImage = _root.Q<Image>("BG");
            var nameLabel = _root.Q<Label>("Name");
            var textLabel = _root.Q<Label>("Text");
            var optionContainer = _root.Q<VisualElement>("OptionContainer");
            var bottomBar = _root.Q<VisualElement>("BottomBar");
            var hideBottomBarButton = _root.Q<Button>("HideBottomBarButton");
            var backgroundOverlay = _root.Q<VisualElement>("BackgroundOverlay");
            var bgOverlay = _root.Q<VisualElement>("BGOverlay");
            _navPanelManager = new NavigationPanelManager(_root, _uiManager);

            CUL.Log("[NovellUiController] FindUIElements: OptionContainer=" + (optionContainer == null ? "NULL!!!" : "OK") + 
                      ", Name=" + (nameLabel == null ? "NULL" : "OK") + 
                      ", Text=" + (textLabel == null ? "NULL" : "OK") + 
                      ", BG=" + (backgroundImage == null ? "NULL" : "OK"));

            var characterSlots = new VisualElement[_characterSlotsCount];
            for (int i = 0; i < _characterSlotsCount; i++)
            {
                var slotContainer = _root.Q<VisualElement>("Slot" + (i + 1));
                if (slotContainer != null)
                    characterSlots[i] = slotContainer.Q<VisualElement>(className: "NovellScreen-image");

                if (characterSlots[i] == null)
                    CUL.LogWarning("Элемент с классом 'image' внутри Slot" + (i + 1) + " не найден.");
            }

            var soloSlotContainer = _root.Q<VisualElement>("SoloSlot");
            var soloSlot = soloSlotContainer?.Q<VisualElement>(className: "NovellScreen-image");

            _bgManager = new NovellBackgroundManager(this, backgroundImage, bgOverlay, backgroundOverlay);
            _textManager = new NovellTextManager(this, nameLabel, textLabel, _typingSpeed, _startDelay);
            _characterManager = new NovellCharacterManager(this, characterSlots, soloSlot);
            _optionsManager = new NovellOptionsManager(
                this, 
                optionContainer, 
                onShowPanel: () => _textManager?.HideText(),
                onHidePanel: () => _textManager?.ShowText()
            );
            _inputManager = new NovellInputManager(_root);
            _effectsManager = new NovellEffectsManager(_root, bottomBar, hideBottomBarButton, nameLabel);

            _bgManager.OnBackgroundChanged += sprite => OnBackgroundChanged?.Invoke(sprite);
            _textManager.OnTextStarted += () => OnTextStarted?.Invoke();
            _textManager.OnTextFinished += () => OnTextFinished?.Invoke();
            _characterManager.OnCharacterSpriteChanged += (i, s) => OnCharacterSpriteChanged?.Invoke(i, s);
            _characterManager.OnCharacterHidden += i => OnCharacterHidden?.Invoke(i);
            _optionsManager.OnOptionsShown += () => OnOptionsShown?.Invoke();
            _optionsManager.OnOptionSelected += (i, s) => OnOptionSelected?.Invoke(i, s);
            _inputManager.OnUserAdvanceInput += () => OnUserAdvanceInput?.Invoke();
        }

        private void ValidateEssentialElements()
        {
            if (_root.Q<VisualElement>("OptionContainer") == null)
                CUL.LogWarning("OptionContainer не найден в UXML.");

            if (_root.Q<Label>("Name") == null || _root.Q<Label>("Text") == null || _root.Q<Image>("BG") == null)
                CUL.LogWarning("Не все основные элементы найдены (BG, Name, Text) в корне NovellScreen.");

            if (_root.Q<VisualElement>("BGOverlay") == null)
                CUL.LogWarning("Элемент BGOverlay не найден в UXML.");

            if (_root.Q<VisualElement>("SoloSlot")?.Q<VisualElement>(className: "NovellScreen-image") == null)
                CUL.LogWarning("SoloSlot не найден в UXML.");
        }

        private void ConfigureBackgroundOverlay()
        {
            var overlay = _root.Q<VisualElement>("BackgroundOverlay");
            if (overlay == null) return;
            overlay.AddToClassList("NovellScreen-BackscreenBackgroundOff");
            overlay.RemoveFromClassList("NovellScreen-BackscreenBackgroundOn");
        }

        private void ProcessPendingCommands()
        {
            CUL.Log("[NovellUiController] Processing " + _pendingCommands.Count + " pending commands...");
            while (_pendingCommands.Count > 0)
            {
                var command = _pendingCommands.Dequeue();
                try
                {
                    command?.Invoke();
                }
                catch (Exception ex)
                {
                    CUL.LogError("[NovellUiController] Pending command failed: " + ex.Message);
                }
            }
            CUL.Log("[NovellUiController] Pending commands finished.");
        }

        private void Update()
        {
            if (gameObject.activeInHierarchy && _root != null && _inputManager != null)
                _inputManager.CheckDialogueAdvanceInput();
        }

        #endregion

#region Public API: Background (Proxy + Crossfade)

        /// <summary>
        /// Асинхронная смена фона с кроссфейдом.
        /// Fade OUT -> Load -> SetBackground -> Fade IN.
        /// </summary>
        public async Task SetBackgroundWithCrossfadeAsync(string address, float fadeDuration = 0.2f)
        {
            if (string.IsNullOrEmpty(address))
            {
                CUL.LogWarning("[NovellUiController] SetBackgroundWithCrossfadeAsync: пустой адрес");
                return;
            }

            if (_resourceLoader == null)
            {
                CUL.LogWarning("[NovellUiController] ResourceLoader не инъектирован. Прямая установка фона.");
                SetBackground(null);
                return;
            }

            var overlay = _root?.Q<VisualElement>("BackgroundOverlay");
            if (overlay != null)
            {
                overlay.AddToClassList("NovellScreen-BackscreenBackgroundOn");
                overlay.RemoveFromClassList("NovellScreen-BackscreenBackgroundOff");
            }

            // Ждём fade out
            await Task.Delay((int)(fadeDuration * 1000));

            Sprite sprite = null;
            try
            {
                sprite = await _resourceLoader.LoadAsync<Sprite>(address);
                if (sprite == null)
                {
                    var texture = await _resourceLoader.LoadAsync<Texture2D>(address);
                    if (texture != null)
                    {
                        sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f));
                    }
                }
            }
            catch (Exception ex)
            {
                CUL.LogError($"[NovellUiController] Ошибка загрузки фона {address}: {ex.Message}");
            }

            if (sprite != null)
            {
                _bgManager?.SetBackground(sprite);
                CUL.Log($"[NovellUiController] Фон установлен: {address}");
            }
            else
            {
                CUL.LogWarning($"[NovellUiController] Фон не найден: {address}. Экран остаётся затемнённым.");
            }

            if (overlay != null)
            {
                overlay.AddToClassList("NovellScreen-BackscreenBackgroundOff");
                overlay.RemoveFromClassList("NovellScreen-BackscreenBackgroundOn");
            }

            await Task.Delay((int)(fadeDuration * 1000));
        }

        public void SetBgOverlaySprite(Sprite sprite)
        {
            if (!_isUIInitialized) { _pendingCommands.Enqueue(() => SetBgOverlaySprite(sprite)); return; }
            _bgManager?.SetBgOverlaySprite(sprite);
        }

        public void ClearBgOverlay()
        {
            if (!_isUIInitialized) { _pendingCommands.Enqueue(() => ClearBgOverlay()); return; }
            _bgManager?.ClearBgOverlay();
        }

        public void SetBackground(Sprite backgroundSprite)
        {
            if (!_isUIInitialized) { _pendingCommands.Enqueue(() => SetBackground(backgroundSprite)); return; }
            _bgManager?.SetBackground(backgroundSprite);
        }

        public void ClearBackground() => SetBackground(null);

        #endregion

#region Public API: Text and Speaker (Proxy)

        public void SetCharacterInSlot(int slotIndex, string characterId)
        {
            _characterManager?.SetCharacterInSlot(slotIndex, characterId);
        }

        public void Say(string text, string speakerName = null, Color? nameColor = null, Sprite characterSprite = null)
        {
            if (!_isUIInitialized || _textManager == null)
            {
                CUL.LogWarning(" Say() вызван до инициализации UI! Добавлено в очередь: [" + text + "]");
                Color cachedColor = nameColor ?? Color.white;
                _pendingCommands.Enqueue(() => Say(text, speakerName, cachedColor, characterSprite));
                return;
            }

            if (characterSprite != null)
                _characterManager?.SetCharacterSprite(0, characterSprite);

            Color finalColor = nameColor ?? Color.white;
            _textManager.Say(text, speakerName, finalColor);
        }

        public void SkipTyping() => _textManager?.SkipTyping();
        public void SetSpeakerName(string name, Color? color = null) => _textManager?.SetSpeakerName(name, color);
        public void ClearSpeakerName() => _textManager?.ClearSpeakerName();

        #endregion

#region Public API: Characters (Proxy)

        public void SetSoloSprite(Sprite sprite, bool flipped = false, bool instant = false, float heightScale = 1f) => _characterManager?.SetSoloSprite(sprite, flipped, instant, heightScale);
        public void ClearSoloSlot(bool instant = false) => _characterManager?.ClearSoloSlot(instant);
        public void SetCharacterSprite(int slotIndex, Sprite sprite, int horizontalOffset = 0, bool flipped = false, bool instant = false, float heightScale = 1f) => _characterManager?.SetCharacterSprite(slotIndex, sprite, horizontalOffset, flipped, instant, heightScale);
        public void ClearCharacterSlot(int slotIndex, bool instant = false) => _characterManager?.ClearCharacterSlot(slotIndex, instant);
        public void ActivateSlot(int slotIndex) => _characterManager?.ActivateSlot(slotIndex);
        public void DeactivateSlot(int slotIndex) => _characterManager?.DeactivateSlot(slotIndex);
        public void FocusOnCharacter(int activeSlotIndex) => _characterManager?.FocusOnCharacter(activeSlotIndex);
        public void ActivateAllCharacters() => _characterManager?.ActivateAllCharacters();
        public void ClearAllCharacters() => _characterManager?.ClearAllCharacters();
        public bool HasCharacter(int slotIndex) => _characterManager?.HasCharacter(slotIndex) ?? false;
        public void SetCharacterOffset(int slotIndex, int offsetPercent) => _characterManager?.SetCharacterOffset(slotIndex, offsetPercent);
        public void SetCharacterFlip(int slotIndex, bool flipped) => _characterManager?.SetCharacterFlip(slotIndex, flipped);
        public int GetSlotIndexByCharacterGuid(string characterGuid) => _characterManager?.GetSlotIndexByCharacterGuid(characterGuid) ?? -1;
        public bool IsSoloSlotActive => _characterManager?.IsSoloSlotActive ?? false;
        public Sprite GetSoloSlotSprite => _characterManager?.GetSoloSlotSprite;
        public void SetCharacterOffset(int slotIndex, float offset) => _characterManager?.SetCharacterOffset(slotIndex, offset);
        public void MoveCharacterBy(int slotIndex, float delta) => _characterManager?.MoveCharacterBy(slotIndex, delta);
        public void ResetCharacterOffset(int slotIndex) => _characterManager?.ResetCharacterOffset(slotIndex);

        #endregion

#region Public API: Options (Proxy)

        public void ShowOptions(params string[] options)
        {
            CUL.Log("[NovellUiController] ShowOptions CALLED with " + (options?.Length ?? 0) + " options. Initialized=" + _isUIInitialized + ", Manager=" + (_optionsManager == null ? "NULL" : "OK"));
            if (!_isUIInitialized)
            {
                CUL.Log("[NovellUiController] UI not initialized. Enqueuing ShowOptions.");
                _pendingCommands.Enqueue(() => ShowOptions(options));
                return;
            }
            _optionsManager?.ShowOptions(options);
        }

        public WaitForNovellInput WaitForInput(params string[] options)
        {
            ShowOptions(options);
            return new WaitForNovellInput(this);
        }

        public void HideOptionsPanel() => _optionsManager?.HideOptionsPanel();
        public void ClearAllOptions() => _optionsManager?.ClearAllOptions();
        public void SetOptionsInputEnabled(bool enabled) => _optionsManager?.SetOptionsInputEnabled(enabled);

        #endregion

#region Public API: Effects (Proxy)

        public void SetBlur(bool enabled)
        {
            if (!_isUIInitialized) { _pendingCommands.Enqueue(() => SetBlur(enabled)); return; }
            _effectsManager?.SetBlur(enabled);
        }

        public void ToggleBlur() => _effectsManager?.ToggleBlur();

        #endregion

#region Public API: Input (Proxy)

        public void SetAdvanceInputEnabled(bool enabled) => _inputManager?.SetAdvanceInputEnabled(enabled);

        #endregion

#region Public API: Demo (Legacy Proxy to Tester)

        public void StartDemo()
        {
            if (_tester == null)
            {
                CUL.LogWarning("StartDemo: NovellUiTester не найден на этом GameObject. Добавьте компонент NovellUiTester.");
                return;
            }
            _tester.RunSelfTest();
        }

        public void StopDemo()
        {
            _tester?.StopSelfTest();
        }

        #endregion

#region Public API: Visual Helpers (Proxy)

        public void HideText() => _textManager?.HideText();
        public void ShowText() => _textManager?.ShowText();

        #endregion

#region Helper Classes

        public class WaitForNovellInput : CustomYieldInstruction
        {
            private readonly NovellUiController _controller;
            private bool _inputReceived;
            private Action<int, string> _handler;

            public int SelectedIndex { get; private set; } = -1;
            public string SelectedText { get; private set; } = "";

            public WaitForNovellInput(NovellUiController controller)
            {
                _controller = controller;
                _inputReceived = false;

                _handler = (index, text) =>
                {
                    _inputReceived = true;
                    SelectedIndex = index;
                    SelectedText = text;
                    _controller.OnOptionSelected -= _handler;
                };

                _controller.OnOptionSelected += _handler;
            }

            public override bool keepWaiting => !_inputReceived;
        }

        #endregion
    }
}