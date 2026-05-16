using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using CustomLogger;
using DialogueSystem;
using DialogueSystem.Editor.UI;
using Systems.ResourceLoading.Core;
using UnityEngine;
using UnityEngine.UIElements;
using OptionButton = Systems.UI.Messenger.Components.Messages.OptionButton;

namespace Systems.UI.Novel
{
    /// <summary>
    /// Контроллер интерфейса классической новеллы.
    /// Работает в связке с UIManager. Инициализируется при открытии экрана Novell.
    /// Поддерживает систему отображения до 4 персонажей на сцене, печать текста и выбор опций.
    /// </summary>
    public class NovellUiController : MonoBehaviour
    {
        public static NovellUiController Instance { get; private set; }

        private readonly Dictionary<int, string> _slotCharacterMap = new Dictionary<int, string>();


        #region Inspector Settings

        [Header("Links")]
        [Tooltip("Ссылка на UIManager для отслеживания смены экранов.")]
        [SerializeField] private UIManager _uiManager;

        [Header("Настройки текста")]
        [Tooltip("Скорость печати текста (секунды на символ).")]
        [SerializeField] private float _typingSpeed = 0.05f;

        [Tooltip("Задержка перед началом печати текста.")]
        [SerializeField] private float _startDelay = 0.1f;

        [Tooltip("Включить демо-режим при первом запуске.")]
        [SerializeField] private bool _demoOn = true;

        [Header("Input Settings")]
        [SerializeField] private float _scrollDebounceMs = 250f;

        [Header("Character Slots")]
        [Tooltip("Количество слотов для персонажей.")]
        [SerializeField] private int _characterSlotsCount = 4;

        #endregion

        #region Events

        public event Action OnTextFinished;
        public event Action OnTextStarted;
        public event Action<int, Sprite> OnCharacterSpriteChanged;
        public event Action<int> OnCharacterHidden;
        public event Action<Sprite> OnBackgroundChanged;
        public event Action OnDemoStarted;
        public event Action OnDemoFinished;
        public event Action OnUserAdvanceInput;
        

        // События для кнопок выбора
        public event Action OnOptionsShown;
        public event Action<int, string> OnOptionSelected;

        #endregion

        #region Private Fields

        private VisualElement _root;
        private VisualElement _rootVisualElement;
        
        // Зависимости
        private IResourceLoader _resourceLoader;
        
        // Элементы интерфейса
        private Label _nameLabel;
        private Label _textLabel;
        private Image _backgroundImage;
        private VisualElement _optionContainer;
        private VisualElement _optionBar;
        private VisualElement _bottomBar;
        private VisualElement _bgOverlay;
        private Button _hideBottomBarButton;
        private VisualElement _backgroundOverlay;
        private VisualElement _soloSlot;
        private bool _soloSlotActive;
        private Sprite _soloSlotSprite;

        // Система персонажей
        private VisualElement[] _characterSlots;
        private bool[] _characterActive;
        private Sprite[] _characterSprites;

        // Состояния
        private bool _isUIInitialized = false;
        private bool _isBottomBarHidden = true;
        private bool _isAdvanceInputEnabled = false;
        private bool _isDemoStarted = false;
        private bool _isSkipping = false;

        // Корутины
        private Coroutine _typingCoroutine;
        private Coroutine _demoCoroutine;
        
        private Coroutine[] _fadeCoroutines;
        private Coroutine _soloFadeCoroutine;

        // Очередь команд для инициализации
        private Queue<Action> _pendingCommands = new Queue<Action>();

        private Color _currentNameColor = Color.white;
        private const float FADE_DURATION_SEC = 0.4f;
        #endregion

        #region Initialization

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

        private async void Start()
        {
            if (_resourceLoader == null)
            {
                CUL.Log("Start: IResourceLoader не внедрён, используем ProjectResourceLoader по умолчанию...");
                
                // Начинаем процесс асинхронного ожидания и инициализации
                await WaitForAssetCacheAndCreateLoaderAsync();
            }

            // Убеждаемся, что загрузчик инициализирован
            if (_resourceLoader != null && !_resourceLoader.IsInitialized)
            {
                CUL.Log(" Start: Запуск инициализации ResourceLoader...");
            }

            if (_uiManager == null)
            {
                _uiManager = FindAnyObjectByType<UIManager>();
            }

            if (_uiManager != null)
            {
                _uiManager.OnScreenChanged += HandleScreenChanged;
                _uiManager.OnOverlayOpened += HandleOverlayOpened;   // ← добавь
                _uiManager.OnOverlayClosed += HandleOverlayClosed;   // ← добавь
                TryInitializeFromCurrentScreen();
            }
            else
            {
                CUL.LogError(" UIManager не найден на сцене!");
            }

            DialogueInputUtility.ScrollDebounceMs = _scrollDebounceMs;

            _characterSlots = new VisualElement[_characterSlotsCount];
            _characterActive = new bool[_characterSlotsCount];
            _characterSprites = new Sprite[_characterSlotsCount];
            _fadeCoroutines = new Coroutine[_characterSlotsCount]; 
        }
        
        private void HandleOverlayOpened(GameScreen screen, VisualElement element)
        {
            if (screen == GameScreen.PauseMenu || screen == GameScreen.Settings)
                SetBlur(true);
        }

        private void HandleOverlayClosed(GameScreen screen)
        {
            // Снимаем блюр только если вообще не осталось оверлеев
            if (_uiManager != null && !_uiManager.HasAnyOverlayOpen)
                SetBlur(false);
        }

        private async Task WaitForAssetCacheAndCreateLoaderAsync()
        {
            try
            {
                CUL.Log(" Ожидание инициализации ProjectAssetCache...");
                
                // Используем современный асинхронный метод получения инстанса
                var cache = await ProjectAssetCache.GetInstanceAsync();
                
                if (cache == null)
                {
                    CUL.LogError(" Не удалось получить ProjectAssetCache.Instance.");
                    return;
                }
                
                // Ждём полной инициализации кэша через UniTask-подобный паттерн
                while (!cache.IsInitialized)
                {
                    await Task.Yield();
                }

                // Теперь безопасно создаём загрузчик
                _resourceLoader = new Systems.ResourceLoading.Core.ProjectResourceLoader(cache);
                CUL.Log(" ProjectResourceLoader успешно создан.");
            }
            catch (Exception e)
            {
                CUL.LogError($" Ошибка создания ProjectResourceLoader: {e.Message}");
            }
        }

        private void TryInitializeFromCurrentScreen()
        {
            if (_uiManager == null || _uiManager.CurrentScreen != GameScreen.Novell)
            {
                return;
            }

            var currentScreenRoot = _uiManager.GetCurrentScreenElement();
            if (currentScreenRoot == null)
            {
                CUL.LogWarning(" UIManager reports Novell screen as active, but the screen root is missing.");
                return;
            }

            InitializeUI(currentScreenRoot);

            if (_demoOn && !_isDemoStarted)
            {
                StartDemo();
                _isDemoStarted = true;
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
            
            if (_hideBottomBarButton != null)
                _hideBottomBarButton.clicked -= ToggleBottomBar;

            if (_root != null)
                _root.UnregisterCallback<PointerUpEvent>(OnRootPointerUp);
        }

        private void HandleScreenChanged(GameScreen screen, VisualElement screenRoot)
        {
            if (screen == GameScreen.Novell)
            {
                InitializeUI(screenRoot);
                if (_demoOn && !_isDemoStarted)
                {
                    StartDemo();
                    _isDemoStarted = true;
                }
            }
        }

        public void InitializeUI(VisualElement screenRoot)
        {
            _root = screenRoot;
            _rootVisualElement = screenRoot;

            FindUIElements();
            ValidateEssentialElements();
            ConfigureBackgroundOverlay();
            RegisterClickHandler();

            _isUIInitialized = true;

            int commandsCount = _pendingCommands.Count;
            ProcessPendingCommands();

            CUL.Success($"UI инициализирован. Выполнено {commandsCount} отложенных команд.");
        }

        private void FindUIElements()
        {
            // Основные элементы
            _backgroundImage = _root.Q<Image>("BG");
            _nameLabel = _root.Q<Label>("Name");
            _textLabel = _root.Q<Label>("Text");

            // Элементы управления
            _optionContainer = _root.Q<VisualElement>("OptionContainer");
            _optionBar = _root.Q<VisualElement>("OptionBar");
            _bottomBar = _root.Q<VisualElement>("BottomBar");
            _hideBottomBarButton = _root.Q<Button>("HideBottomBarButton");
            _backgroundOverlay = _root.Q<VisualElement>("BackgroundOverlay");
            _bgOverlay = _root.Q<VisualElement>("BGOverlay");
            _hideBottomBarButton = _root.Q<Button>("HideBottomBarButton");
            if (_hideBottomBarButton != null)
            {
                _hideBottomBarButton.clicked += ToggleBottomBar;
            }
            
            for (int i = 0; i < _characterSlotsCount; i++)
            {
                // 1. Ищем родительский контейнер (Slot1, Slot2, Slot3, Slot4)
                var slotContainer = _root.Q<VisualElement>($"Slot{i + 1}");
        
                if (slotContainer != null)
                {
                    // 2. Ищем внутренний холст просто по классу "image"
                    _characterSlots[i] = slotContainer.Q<VisualElement>(className: "image");
                }
                else
                {
                    CUL.LogWarning($"Родительский контейнер Slot{i + 1} не найден в UXML.");
                }

                if (_characterSlots[i] == null)
                    CUL.LogWarning($"Элемент с классом 'image' внутри Slot{i + 1} не найден.");
            }

            // SoloSlot (вложенный элемент)
            var soloSlotContainer = _root.Q<VisualElement>("SoloSlot");
            _soloSlot = soloSlotContainer?.Q<VisualElement>(className: "image");
        }

        private void ValidateEssentialElements()
        {
            if (_optionContainer == null)
                CUL.LogWarning("OptionContainer не найден в UXML.");

            if (_nameLabel == null || _textLabel == null || _backgroundImage == null)
                CUL.LogWarning("Не все основные элементы найдены (BG, Name, Text) в корне NovellScreen.");

            if (_bgOverlay == null)
                CUL.LogWarning("Элемент BGOverlay не найден в UXML.");

            if (_soloSlot == null)
                CUL.LogWarning("SoloSlot не найден в UXML.");
        }

        private void ConfigureBackgroundOverlay()
        {
            if (_backgroundOverlay == null) return;
            _backgroundOverlay.AddToClassList("BackscreenBackgroundOff");
            _backgroundOverlay.RemoveFromClassList("BackscreenBackgroundOn");
        }

        private void RegisterClickHandler()
        {
            if (_root == null) return;
            _root.UnregisterCallback<PointerUpEvent>(OnRootPointerUp);
            _root.RegisterCallback<PointerUpEvent>(OnRootPointerUp);
        }

        private void ProcessPendingCommands()
        {
            while (_pendingCommands.Count > 0)
            {
                var command = _pendingCommands.Dequeue();
                command?.Invoke();
            }
        }

        private void Update()
        {
            if (gameObject.activeInHierarchy && _rootVisualElement != null && _isAdvanceInputEnabled)
                CheckDialogueAdvanceInput();
        }

        private void CheckDialogueAdvanceInput()
        {
            if (DialogueInputUtility.CheckAdvanceInput())
                OnUserAdvanceInput?.Invoke();
        }

        public void SetAdvanceInputEnabled(bool enabled)
        {
            _isAdvanceInputEnabled = enabled;
            DialogueInputUtility.SetInputEnabled(enabled);
        }

        #endregion

        #region Public API: Background

        /// <summary>
        /// Заменяет фоновое изображение элемента BGOverlay.
        /// Работает синхронно, с поддержкой очереди команд до инициализации UI.
        /// </summary>
        public void SetBgOverlaySprite(Sprite sprite)
        {
            if (!_isUIInitialized)
            {
                _pendingCommands.Enqueue(() => SetBgOverlaySprite(sprite));
                return;
            }

            if (_bgOverlay == null)
            {
                CUL.LogError("[SetBgOverlay] Визуальный элемент BGOverlay не найден в UXML. Проверьте атрибут name=\"BGOverlay\".");
                return;
            }

            if (sprite == null)
            {
                _bgOverlay.style.backgroundImage = StyleKeyword.Null;
            }
            else
            {
                _bgOverlay.style.backgroundImage = new StyleBackground(sprite);

                _bgOverlay.MarkDirtyRepaint();
                CUL.SLog($"[SetBgOverlay] Фон успешно установлен: {sprite.name}");
            }
        }

        /// <summary>
        /// Очищает фоновое изображение элемента BGOverlay.
        /// Поддерживает очередь команд до инициализации UI.
        /// </summary>
        public void ClearBgOverlay()
        {
            if (!_isUIInitialized)
            {
                _pendingCommands.Enqueue(() => ClearBgOverlay());
                return;
            }

            if (_bgOverlay == null)
            {
                CUL.LogWarning(" Ссылка на BGOverlay отсутствует.");
                return;
            }

            _bgOverlay.style.backgroundImage = StyleKeyword.Null;
        }

        /// <summary>
        /// Плавно меняет фон через затемнение.
        /// </summary>
        public void SetBackground(Sprite backgroundSprite)
        {
            if (!_isUIInitialized)
            {
                // Если UI не готов, просто ставим фон без анимации или ставим в очередь
                if (_backgroundImage != null && backgroundSprite != null)
                {
                    _backgroundImage.sprite = backgroundSprite;
                    OnBackgroundChanged?.Invoke(backgroundSprite);
                }
                return;
            }

            StartCoroutine(SetBackgroundRoutine(backgroundSprite));
        }

        private IEnumerator SetBackgroundRoutine(Sprite backgroundSprite)
        {
            // 1. Включаем затемнение (Fade In Black)
            yield return FadeOverlayIn();

            // 2. Меняем картинку, пока экран черный
            if (_backgroundImage != null && backgroundSprite != null)
            {
                _backgroundImage.sprite = backgroundSprite;
                OnBackgroundChanged?.Invoke(backgroundSprite);
            }
            else if (_backgroundImage != null)
            {
                _backgroundImage.sprite = null;
            }

            // Небольшая пауза, чтобы убедиться, что кадр отрендерился с новой текстурой
            yield return null; 

            // 3. Убираем затемнение (Fade Out Black)
            yield return FadeOverlayOut();
        }

        /// <summary>
        /// Анимация появления черной шторки.
        /// </summary>
        private IEnumerator FadeOverlayIn()
        {
            if (_backgroundOverlay == null) yield break;

            _backgroundOverlay.RemoveFromClassList("BackscreenBackgroundOff");
            _backgroundOverlay.AddToClassList("BackscreenBackgroundOn");

            // Ждем длительность анимации (0.5s как в CSS)
            yield return new WaitForSeconds(0.5f);
        }

        /// <summary>
        /// Анимация исчезновения черной шторки.
        /// </summary>
        private IEnumerator FadeOverlayOut()
        {
            if (_backgroundOverlay == null) yield break;

            _backgroundOverlay.RemoveFromClassList("BackscreenBackgroundOn");
            _backgroundOverlay.AddToClassList("BackscreenBackgroundOff");

            yield return new WaitForSeconds(0.5f);
        }

        public void ClearBackground() => SetBackground(null);

        #endregion

        #region Public API: Text and Speaker

        public void SetCharacterInSlot(int slotIndex, string characterId)
        {
            if (slotIndex == -1)
                _slotCharacterMap[-1] = characterId;
            else
            {
                _slotCharacterMap[slotIndex] = characterId;
                _slotCharacterMap.Remove(-1);
            }
        }

        public void Say(string text, string speakerName = null, Color? nameColor = null, Sprite characterSprite = null)
        {
            if (!_isUIInitialized || _textLabel == null)
            {
                CUL.LogWarning($" Say() вызван до инициализации UI! Добавлено в очередь: '{text}'");
                Color cachedColor = nameColor ?? Color.white;
                _pendingCommands.Enqueue(() => SayInternal(text, speakerName, cachedColor, characterSprite));
                return;
            }
            
            Color finalColor = nameColor ?? Color.white;
            SayInternal(text, speakerName, finalColor, characterSprite);
        }

        private void SayInternal(string text, string speakerName = null, Color nameColor = default, Sprite characterSprite = null)
        {
            if (nameColor == default && nameColor != Color.black)
                nameColor = Color.white;

            if (characterSprite != null)
                SetCharacterSprite(0, characterSprite);

            SetSpeakerName(speakerName, nameColor);

            if (_typingCoroutine != null) StopCoroutine(_typingCoroutine);
            _typingCoroutine = StartCoroutine(TypeTextRoutine(text));
        }

        public void SkipTyping() => _isSkipping = true;

        public void SetSpeakerName(string name, Color? color = null)
        {
            if (_nameLabel == null) return;

            if (color.HasValue)
                _currentNameColor = color.Value;

            if (string.IsNullOrEmpty(name))
            {
                _nameLabel.AddToClassList("NameHidden");
            }
            else
            {
                _nameLabel.RemoveFromClassList("NameHidden");
                _nameLabel.text = name;
                _nameLabel.style.color = new StyleColor(_currentNameColor);
            }
        }

        public void ClearSpeakerName()
        {
            if (_nameLabel == null) return;
            _nameLabel.AddToClassList("NameHidden");
        }
        #endregion

        #region Public API: Characters

        public void SetSoloSprite(Sprite sprite, bool flipped = false, bool instant = false)
        {
            if (_soloSlot == null) return;

            if (_soloFadeCoroutine != null)
            {
                StopCoroutine(_soloFadeCoroutine);
                _soloFadeCoroutine = null;
            }

            bool isNewCharacter = _soloSlotSprite == null;

            for (int i = 0; i < _characterSlotsCount; i++)
            {
                if (_characterSlots[i] != null)
                    _characterSlots[i].style.display = DisplayStyle.None;
            }

            _soloSlot.style.display = DisplayStyle.Flex;
            _soloSlot.style.backgroundImage = Background.FromSprite(sprite);
            _soloSlotSprite = sprite;
            ApplyFlip(_soloSlot, flipped);
            
            _soloSlot.RemoveFromClassList("CharInactive");
            _soloSlot.AddToClassList("CharActive");
            _soloSlotActive = true;

            if (instant || !isNewCharacter)
            {
                _soloSlot.RemoveFromClassList("imageTransitionAnimation");
                _soloSlot.RemoveFromClassList("CharHidden");
            }
            else
            {
                _soloFadeCoroutine = StartCoroutine(FadeInRoutine(_soloSlot));
            }

            OnCharacterSpriteChanged?.Invoke(-1, sprite);
        }

        public void ClearSoloSlot(bool instant = false)
        {
            if (_soloSlot == null || _soloSlotSprite == null) return;

            if (_soloFadeCoroutine != null)
            {
                StopCoroutine(_soloFadeCoroutine);
                _soloFadeCoroutine = null;
            }

            _soloSlotSprite = null;
            _soloSlotActive = false;

            if (instant)
            {
                ExecuteClearSoloSlot();
            }
            else
            {
                _soloFadeCoroutine = StartCoroutine(FadeOutRoutine(_soloSlot, ExecuteClearSoloSlot));
            }
            
            OnCharacterHidden?.Invoke(-1);
        }

        private void ExecuteClearSoloSlot()
        {
            if (_soloSlot == null) return;

            _soloSlot.style.backgroundImage = StyleKeyword.Null;
            _soloSlot.RemoveFromClassList("CharActive");
            _soloSlot.RemoveFromClassList("CharInactive");
            _soloSlot.RemoveFromClassList("CharHidden");
            _soloSlot.RemoveFromClassList("imageTransitionAnimation");

            for (int i = 0; i < _characterSlotsCount; i++)
                if (_characterSlots[i] != null)
                    _characterSlots[i].style.display = DisplayStyle.Flex;
        }

        public bool IsSoloSlotActive => _soloSlotActive;
        public Sprite GetSoloSlotSprite => _soloSlotSprite;

        public void SetCharacterSprite(int slotIndex, Sprite sprite, int horizontalOffset = 0, bool flipped = false, bool instant = false)
        {
            if (!IsValidSlot(slotIndex)) return;
            var slot = _characterSlots[slotIndex];
            if (slot == null) return;

            // Останавливаем идущую анимацию, если игрок быстро проскипал
            if (_fadeCoroutines[slotIndex] != null)
            {
                StopCoroutine(_fadeCoroutines[slotIndex]);
                _fadeCoroutines[slotIndex] = null;
            }

            bool isNewCharacter = _characterSprites[slotIndex] == null;

            slot.style.display = DisplayStyle.Flex;
            slot.style.backgroundImage = Background.FromSprite(sprite);
            _characterSprites[slotIndex] = sprite;

            slot.RemoveFromClassList("CharInactive");
            slot.AddToClassList("CharActive");
            ApplyFlip(slot, flipped);
            _characterActive[slotIndex] = true;

            if (instant || !isNewCharacter)
            {
                // Если персонаж уже стоял или сказано появиться моментально
                slot.RemoveFromClassList("imageTransitionAnimation");
                slot.RemoveFromClassList("CharHidden");
            }
            else
            {
                // Запускаем плавное появление
                _fadeCoroutines[slotIndex] = StartCoroutine(FadeInRoutine(slot));
            }

            OnCharacterSpriteChanged?.Invoke(slotIndex, sprite);
        }

        public void ClearCharacterSlot(int slotIndex, bool instant = false)
        {
            if (_characterSlots == null || !IsValidSlot(slotIndex)) return;
            var slot = _characterSlots[slotIndex];
            if (slot == null) return;

            // Останавливаем предыдущие анимации
            if (_fadeCoroutines[slotIndex] != null)
            {
                StopCoroutine(_fadeCoroutines[slotIndex]);
                _fadeCoroutines[slotIndex] = null;
            }

            // Очищаем логическое состояние сразу (чтобы следующий клик считал слот пустым)
            if (_characterSprites != null) _characterSprites[slotIndex] = null;
            if (_characterActive != null) _characterActive[slotIndex] = false;

            if (instant)
            {
                ExecuteClearSlot(slotIndex);
            }
            else
            {
                // Визуально плавно скрываем
                _fadeCoroutines[slotIndex] = StartCoroutine(FadeOutRoutine(slot, () => ExecuteClearSlot(slotIndex)));
            }
            
            OnCharacterHidden?.Invoke(slotIndex);
        }


        public void ActivateSlot(int slotIndex)
        {
            if (!IsValidSlot(slotIndex) || _characterSlots[slotIndex] == null) return;
            var slot = _characterSlots[slotIndex];
            
            slot.AddToClassList("imageTransitionAnimation"); // Включаем плавность для filter
            slot.RemoveFromClassList("CharInactive");
            slot.AddToClassList("CharActive");
            
            _characterActive[slotIndex] = true;
        }

        public void DeactivateSlot(int slotIndex)
        {
            if (!IsValidSlot(slotIndex) || _characterSlots[slotIndex] == null) return;
            var slot = _characterSlots[slotIndex];
            
            slot.AddToClassList("imageTransitionAnimation"); // Включаем плавность для filter
            slot.RemoveFromClassList("CharActive");
            slot.AddToClassList("CharInactive");
        }

        public void FocusOnCharacter(int activeSlotIndex)
        {
            if (activeSlotIndex == -1) return;

            if (!IsValidSlot(activeSlotIndex))
            {
                CUL.LogWarning($" Неверный индекс слота для фокуса: {activeSlotIndex}");
                return;
            }

            if (_soloSlotActive)
            {
                CUL.LogWarning(" FocusOnCharacter проигнорирован: активен соло-слот.");
                return;
            }

            for (int i = 0; i < _characterSlotsCount; i++)
            {
                if (i == activeSlotIndex)
                    ActivateSlot(i);
                else if (_characterSprites[i])
                    DeactivateSlot(i);
            }
        }

        public void ActivateAllCharacters()
        {
            if (_soloSlotActive)
            {
                return;
            }

            for (int i = 0; i < _characterSlotsCount; i++)
            {
                if (_characterSprites[i] != null)
                    ActivateSlot(i);
            }
        }

        public void ClearAllCharacters()
        {
            ClearSoloSlot();
            for (int i = 0; i < _characterSlotsCount; i++) ClearCharacterSlot(i);
            _slotCharacterMap.Clear();
        }

        public bool HasCharacter(int slotIndex)
        {
            if (!IsValidSlot(slotIndex)) return false;
            return _characterSprites[slotIndex] != null;
        }

        public void SetCharacterOffset(int slotIndex, int offsetPercent)
        {
            if (!IsValidSlot(slotIndex) || _characterSlots[slotIndex] == null) return;
            // ApplyHorizontalOffset(_characterSlots[slotIndex], offsetPercent);
        }

        public void SetCharacterFlip(int slotIndex, bool flipped)
        {
            if (!IsValidSlot(slotIndex) || _characterSlots[slotIndex] == null) return;
            ApplyFlip(_characterSlots[slotIndex], flipped);
        }
        
        private void ExecuteClearSlot(int slotIndex)
        {
            var slot = _characterSlots[slotIndex];
            if (slot == null) return;

            slot.style.backgroundImage = StyleKeyword.Null;
            slot.RemoveFromClassList("CharActive");
            slot.RemoveFromClassList("CharInactive");
            slot.RemoveFromClassList("CharFlipped");
            slot.RemoveFromClassList("CharHidden");
            slot.RemoveFromClassList("imageTransitionAnimation");
        }
        
        private IEnumerator FadeInRoutine(VisualElement slot)
        {
            // 1. Убираем анимацию и делаем невидимым моментально
            slot.RemoveFromClassList("imageTransitionAnimation");
            slot.AddToClassList("CharHidden");

            // Ждем 1 кадр, чтобы UI Toolkit применил opacity: 0 без анимации
            yield return null;

            // 2. Включаем анимацию и убираем невидимость (начинается плавное появление)
            slot.AddToClassList("imageTransitionAnimation");
            slot.RemoveFromClassList("CharHidden");

            // Ждем завершения анимации
            yield return new WaitForSeconds(FADE_DURATION_SEC);
        }

        private IEnumerator FadeOutRoutine(VisualElement slot, Action onComplete)
        {
            // Убеждаемся, что анимация включена
            slot.AddToClassList("imageTransitionAnimation");
            
            // Запускаем плавное исчезновение
            slot.AddToClassList("CharHidden");

            yield return new WaitForSeconds(FADE_DURATION_SEC);

            // Очищаем слот после завершения анимации
            onComplete?.Invoke();
        }

        #endregion

        #region Public API: Options

        /// <summary>
        /// Показывает кнопки выбора опций.
        /// </summary>
        public void ShowOptions(params string[] options)
        {
            StartCoroutine(ShowOptionsRoutine(options));
        }

        /// <summary>
        /// Показывает кнопки и ждёт выбора игрока (для корутин).
        /// </summary>
        public WaitForNovellInput WaitForInput(params string[] options)
        {
            ShowOptions(options);
            return new WaitForNovellInput(this);
        }

        /// <summary>
        /// Скрывает панель опций (визуально).
        /// </summary>
        public void HideOptionsPanel()
        {
            if (_optionContainer != null)
            {
                _optionContainer.RemoveFromClassList("OptionBarVisible");
                _optionContainer.AddToClassList("OptionBarHidden");
            }

            ShowText();
        }

        /// <summary>
        /// Очищает все кнопки опций внутри контейнера.
        /// Сам контейнер остаётся на месте.
        /// </summary>
        public void ClearAllOptions()
        {
            if (_optionContainer != null)
            {
                _optionContainer.Clear();
            }
        }

        /// <summary>
        /// Включает/выключает ввод выбора опций.
        /// </summary>
        public void SetOptionsInputEnabled(bool enabled)
        {
            if (_optionContainer != null)
            {
                _optionContainer.SetEnabled(enabled);
            }
        }
        
        /// <summary>
        /// Включает или выключает размытие всего UI новеллы (NovellUIHandler).
        /// Меню должно быть ВНЕ этого элемента, иначе оно тоже заблюрится.
        /// </summary>
        public void SetBlur(bool enabled)
        {
            if (!_isUIInitialized)
            {
                _pendingCommands.Enqueue(() => SetBlur(enabled));
                return;
            }

            if (_root == null)
            {
                CUL.LogWarning("[SetBlur] NovellUIHandler (_root) не найден. Проверьте инициализацию UI.");
                return;
            }

            if (enabled)
            {
                _root.AddToClassList("blured");
                CUL.SLog("[SetBlur] Блюр включён на NovellUIHandler.");
            }
            else
            {
                _root.RemoveFromClassList("blured");
                CUL.SLog("[SetBlur] Блюр выключен.");
            }
        }

        /// <summary>
        /// Переключает блюр текущего экрана новеллы.
        /// </summary>
        public void ToggleBlur()
        {
            if (_root == null)
            {
                SetBlur(false);
                return;
            }

            SetBlur(!_root.ClassListContains("blured"));
        }

        #endregion

        #region Public API: Demo

        public void StartDemo()
        {
            if (_demoCoroutine != null) StopCoroutine(_demoCoroutine);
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

        private IEnumerator DemoRoutine()
        {
            OnDemoStarted?.Invoke();

            // Ждём инициализации ResourceLoader перед загрузкой ассетов
            if (!_resourceLoader.IsInitialized)
            {
                CUL.Log(" DemoRoutine: Ожидание инициализации ResourceLoader...");
                yield return new WaitUntil(() => _resourceLoader.IsInitialized);
                CUL.Log(" DemoRoutine: ResourceLoader инициализирован.");
            }

            // Загрузка тестовых спрайтов через новый интерфейс IResourceLoader
            CUL.Log(" DemoRoutine: Начинаем загрузку ассетов через IResourceLoader...");
            
            // Загружаем Texture2D (так как в GuidMap указан этот тип), затем конвертируем в Sprite
            var backgroundTexTask = _resourceLoader.LoadAsync<Texture2D>("Characters/Backgrounds/Room1");
            var sprite1TexTask = _resourceLoader.LoadAsync<Texture2D>("Characters/Alise/Sprites/1");
            var sprite2TexTask = _resourceLoader.LoadAsync<Texture2D>("Characters/Alise/Sprites/2");

            // Ждём завершения всех загрузок
            yield return new WaitUntil(() => backgroundTexTask.IsCompleted && sprite1TexTask.IsCompleted && sprite2TexTask.IsCompleted);

            var backgroundTex = backgroundTexTask.Result;
            var sprite1Tex = sprite1TexTask.Result;
            var sprite2Tex = sprite2TexTask.Result;

            CUL.Log($" DemoRoutine: backgroundTex={(backgroundTex != null ? "OK" : "NULL")}, sprite1Tex={(sprite1Tex != null ? "OK" : "NULL")}, sprite2Tex={(sprite2Tex != null ? "OK" : "NULL")}");

            // Конвертируем Texture2D в Sprite если нужно
            Sprite background = backgroundTex != null ? Sprite.Create(backgroundTex, new Rect(0, 0, backgroundTex.width, backgroundTex.height), new Vector2(0.5f, 0.5f)) : null;
            Sprite sprite1 = sprite1Tex != null ? Sprite.Create(sprite1Tex, new Rect(0, 0, sprite1Tex.width, sprite1Tex.height), new Vector2(0.5f, 0.5f)) : null;
            Sprite sprite2 = sprite2Tex != null ? Sprite.Create(sprite2Tex, new Rect(0, 0, sprite2Tex.width, sprite2Tex.height), new Vector2(0.5f, 0.5f)) : null;

            CUL.Log($" DemoRoutine: После конвертации: background={(background != null ? "OK" : "NULL")}, sprite1={(sprite1 != null ? "OK" : "NULL")}, sprite2={(sprite2 != null ? "OK" : "NULL")}");

            if (background != null)
            {
                SetBackground(background);
            }
            else
            {
                CUL.LogWarning(" Demo background 'Characters/Backgrounds/Room1' was not found.");
            }

            // Проверка инициализации UI перед работой с персонажами
            if (!_isUIInitialized)
            {
                CUL.LogWarning(" DemoRoutine: UI ещё не инициализирован! Ожидание...");
                while (!_isUIInitialized)
                {
                    yield return null;
                }
                CUL.Log(" DemoRoutine: UI инициализирован, продолжаем.");
            }

            // 1. Показываем первого персонажа
            yield return new WaitForSeconds(1f);
            
            if (sprite1 != null)
            {
                CUL.Log($" DemoRoutine: Устанавливаем sprite1 в слот 0. Слот Image1={(_characterSlots[0] != null ? "OK" : "NULL")}");
                SetCharacterSprite(0, sprite1, horizontalOffset: -10, flipped: false);
            }
            else
            {
                CUL.LogError(" DemoRoutine: sprite1 равен NULL! Пропускаем установку первого персонажа.");
            }
            
            Say("Привет! Я первый персонаж.", "Персонаж 1");
            while (_typingCoroutine != null) yield return null;

            // 2. Показываем второго персонажа
            yield return new WaitForSeconds(0.5f);
            
            if (sprite2 != null)
            {
                CUL.Log($" DemoRoutine: Устанавливаем sprite2 в слот 1. Слот Image2={(_characterSlots[1] != null ? "OK" : "NULL")}");
                SetCharacterSprite(1, sprite2, horizontalOffset: 10, flipped: true);
            }
            else
            {
                CUL.LogError(" DemoRoutine: sprite2 равен NULL! Пропускаем установку второго персонажа.");
            }
            
            Say("А я второй! Нас теперь двое.", "Персонаж 2", Color.red);
            while (_typingCoroutine != null) yield return null;

            // 3. Диалог 1: Фокус на первом
            yield return new WaitForSeconds(0.5f);
            Say("Слушай, а давай я сейчас буду главным?", "Персонаж 1");
            while (_typingCoroutine != null) yield return null;
            
            yield return new WaitForSeconds(0.3f);
            FocusOnCharacter(0);
            Say("Вот так! Теперь я в центре внимания.", "Персонаж 1");
            while (_typingCoroutine != null) yield return null;

            // 4. Диалог 2: Фокус на втором
            yield return new WaitForSeconds(0.5f);
            Say("Эй, а как же я?!", "Персонаж 2");
            while (_typingCoroutine != null) yield return null;
            
            yield return new WaitForSeconds(0.3f);
            FocusOnCharacter(1);
            Say("Теперь моя очередь!", "Персонаж 2");
            while (_typingCoroutine != null) yield return null;

            // 5. Возвращаем активность обоим
            yield return new WaitForSeconds(0.5f);
            ActivateAllCharacters();
            Say("Ладно, хватит ссориться!", "Система");
            while (_typingCoroutine != null) yield return null;

            // 6. Панель выбора опций
            yield return new WaitForSeconds(0.5f);
            Say("А теперь сделай выбор, игрок:", "Система");
            while (_typingCoroutine != null) yield return null;

            // 7. Ожидание выбора игрока
            var waitForInput = WaitForInput("Поддержать Первого", "Поддержать Второго", "Не вмешиваться");
            yield return waitForInput;

            int selectedIndex = waitForInput.SelectedIndex;
            string selectedText = waitForInput.SelectedText;

            // 8. Реакция на выбор
            yield return new WaitForSeconds(0.3f);
            if (selectedIndex == 0)
            {
                FocusOnCharacter(0);
                Say($"Ты выбрал: \"{selectedText}\". Первый персонаж доволен!", "Система");
            }
            else if (selectedIndex == 1)
            {
                FocusOnCharacter(1);
                Say($"Ты выбрал: \"{selectedText}\". Второй персонаж рад!", "Система");
            }
            else
            {
                ActivateAllCharacters();
                Say($"Ты выбрал: \"{selectedText}\". Оба персонажа в недоумении.", "Система");
            }
            while (_typingCoroutine != null) yield return null;

            // 9. Завершение демо
            yield return new WaitForSeconds(1f);
            Say("Демо завершено. Архитектура готова к работе!", "Система");
            while (_typingCoroutine != null) yield return null;

            OnDemoFinished?.Invoke();
        }

        #endregion

        #region Private Methods: Options Logic

        /// <summary>
        /// Корутина создания и показа опций.
        /// </summary>
        private IEnumerator ShowOptionsRoutine(string[] options)
        {
            ClearAllOptions();

            for (int i = 0; i < options.Length; i++)
            {
                int index = i;
                string optionText = options[i];

                CreateOptionButton(optionText, () =>
                {
                    HideOptionsPanel();
                    OnOptionSelected?.Invoke(index, optionText);
                });
            }

            ShowOptionsPanel();
            OnOptionsShown?.Invoke();

            yield break;
        }

        /// <summary>
        /// Фабрика создания одной кнопки.
        /// </summary>
        private OptionButton CreateOptionButton(string buttonText, Action onClick)
        {
            var button = new OptionButton
            { ButtonText = buttonText };

            button.style.marginBottom = 12f;
            button.style.flexGrow = 1;

            button.AddToClassList("OptionButtonStyle");

            button.OnClick += onClick;
            _optionContainer?.Add(button);
            return button;
        }

        /// <summary>
        /// Включает видимость контейнера опций.
        /// </summary>
        private void ShowOptionsPanel()
        {
            HideText();

            if (_optionContainer != null)
            {
                _optionContainer.style.flexDirection = FlexDirection.Column;

                _optionContainer.RemoveFromClassList("OptionBarHidden");
                _optionContainer.AddToClassList("OptionBarVisible");
            }
        }

        public int GetSlotIndexByCharacterGuid(string characterGuid)
        {
            if (string.IsNullOrEmpty(characterGuid)) return -1;

            foreach (var kvp in _slotCharacterMap)
            {
                if (kvp.Value == characterGuid)
                {
                    return kvp.Key;
                }
            }
            return -1;
        }

        #endregion

        #region Private Methods: Visual Helpers

        /// <summary>
        /// Прячет текст диалога.
        /// </summary>
        public void HideText()
        {
            if (_textLabel != null)
            {
                _textLabel.AddToClassList("TextHidden");
            }
        }

        /// <summary>
        /// Показывает текст диалога.
        /// </summary>
        public void ShowText()
        {
            if (_textLabel != null)
            {
                _textLabel.RemoveFromClassList("TextHidden");
            }
        }

        private bool IsValidSlot(int slotIndex) => slotIndex >= 0 && slotIndex < _characterSlotsCount;

        // private void ApplyHorizontalOffset(VisualElement slot, int offsetPercent)
        // {
        //     offsetPercent = Mathf.Clamp(offsetPercent, -50, 50);
        //     slot.style.translate = new Translate(
        //         new Length(offsetPercent, LengthUnit.Percent),
        //         Length.Auto()
        //     );
        // }

        public void SetCharacterSpriteWithColorCorrection(int slotIndex, Sprite sprite, float hue, float saturation, float brightness, int horizontalOffset = 0, bool flipped = false, bool instant = false)
        {
            if (!IsValidSlot(slotIndex)) return;
            var slot = _characterSlots[slotIndex];
            if (slot == null) return;

            bool isNewCharacter = _characterSprites[slotIndex] == null;

            Sprite finalSprite = sprite;
            if (SpriteColorCorrection.NeedsColorCorrection(hue, saturation, brightness))
                finalSprite = SpriteColorCorrection.ApplyColorCorrection(sprite, hue, saturation, brightness);

            slot.style.backgroundImage = StyleKeyword.Null; // Сброс перед установкой
            slot.style.backgroundImage = new StyleBackground(finalSprite);

            slot.MarkDirtyRepaint();
            _characterSprites[slotIndex] = sprite;
            ApplyFlip(slot, flipped);
            slot.RemoveFromClassList("CharInactive");
            slot.AddToClassList("CharActive");
            _characterActive[slotIndex] = true;

            // ЛОГИКА ПЛАВНОГО ПОЯВЛЕНИЯ
            if (isNewCharacter && !instant)
            {
                slot.AddToClassList("CharHidden");
                slot.schedule.Execute(() => slot.RemoveFromClassList("CharHidden")).StartingIn(10);
            }
            else
            {
                slot.RemoveFromClassList("CharHidden");
            }

            OnCharacterSpriteChanged?.Invoke(slotIndex, sprite);
        }

        private void ApplyFlip(VisualElement slot, bool flipped)
        {
            if (flipped)
            {
                slot.AddToClassList("CharFlipped");
            }
            else
            {
                slot.RemoveFromClassList("CharFlipped");
            }
        }

        private void ToggleBottomBar()
        {
            if (_bottomBar == null || _hideBottomBarButton == null) return;

            _isBottomBarHidden = !_isBottomBarHidden;

            if (_isBottomBarHidden)
            {
                _bottomBar.AddToClassList("BottomBarSizesHidden");
                _hideBottomBarButton.AddToClassList("HideBottomBarButtonFlipped");
                if (_nameLabel != null) _nameLabel.AddToClassList("NameHidden");
            }
            else
            {
                _bottomBar.RemoveFromClassList("BottomBarSizesHidden");
                _hideBottomBarButton.RemoveFromClassList("HideBottomBarButtonFlipped");
                if (_nameLabel != null) _nameLabel.RemoveFromClassList("NameHidden");
            }
        }

        #endregion

        #region Coroutines

        private IEnumerator TypeTextRoutine(string text)
        {
            OnTextStarted?.Invoke();

            if (_textLabel == null)
            {
                CUL.LogError(" _textLabel is null! Check UXML for Label with name 'Text'");
                _typingCoroutine = null;
                OnTextFinished?.Invoke();
                yield break;
            }

            _textLabel.text = "";

            if (_startDelay > 0) yield return new WaitForSeconds(_startDelay);

            _isSkipping = false;

            foreach (char c in text)
            {
                if (_isSkipping)
                {
                    _textLabel.text = text;
                    break;
                }
                _textLabel.text += c;
                yield return new WaitForSeconds(_typingSpeed);
            }

            _textLabel.text = text;
            _typingCoroutine = null;
            OnTextFinished?.Invoke();
        }

        #endregion

        #region Input Handlers

        private void OnRootPointerUp(PointerUpEvent evt)
        {
            if (evt.target is Button || evt.target is TextField)
                return;

            if (_isAdvanceInputEnabled)
            {
                OnUserAdvanceInput?.Invoke();
            }
        }

        #endregion

        #region Helper Classes

        /// <summary>
        /// CustomYieldInstruction для ожидания выбора опции в новелле.
        /// </summary>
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
