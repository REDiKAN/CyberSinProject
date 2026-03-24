using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI.NovellScreen
{
    /// <summary>
    /// Контроллер интерфейса классической новеллы.
    /// Работает в связке с UIManager. Инициализируется при открытии экрана Novell.
    /// Поддерживает систему отображения до 4 персонажей на сцене.
    /// </summary>
    public class NovellUiController : MonoBehaviour
    {
        public static NovellUiController Instance { get; private set; }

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

        private Queue<Action> _pendingCommands = new Queue<Action>();
        private bool _isUIInitialized = false;

        #endregion

        #region События

        public event Action OnTextFinished;
        public event Action OnTextStarted;
        public event Action<int, Sprite> OnCharacterSpriteChanged;
        public event Action<int> OnCharacterHidden;
        public event Action<Sprite> OnBackgroundChanged;
        public event Action OnDemoStarted;
        public event Action OnDemoFinished;
        public event Action OnUserAdvanceInput;

        #endregion

        #region Приватные поля

        private VisualElement _root;
        private VisualElement _rootVisualElement;
        private Label _nameLabel;
        private Label _textLabel;
        private Image _backgroundImage;
        
        // Система персонажей
        private Image[] _characterImages;
        private bool[] _characterActive;
        private Sprite[] _characterSprites;
        
        private Coroutine _typingCoroutine;
        private Coroutine _demoCoroutine;
        private bool _isSkipping = false;
        private bool _isDemoStarted = false;
        private bool _isAdvanceInputEnabled = false;

        #endregion

        #region Инициализация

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

        private void Start()
        {
            if (_uiManager == null)
            {
                _uiManager = FindObjectOfType<UIManager>();
            }
            if (_uiManager != null)
            {
                _uiManager.OnScreenChanged += HandleScreenChanged;
            }
            else
            {
                Debug.LogError("[NovellUiController] UIManager не найден на сцене!");
            }

            // Настройка утилиты ввода
            DialogueInputUtility.ScrollDebounceMs = _scrollDebounceMs;

            // Инициализация массивов персонажей
            _characterImages = new Image[_characterSlotsCount];
            _characterActive = new bool[_characterSlotsCount];
            _characterSprites = new Sprite[_characterSlotsCount];
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_uiManager != null)
            {
                _uiManager.OnScreenChanged -= HandleScreenChanged;
            }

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

            _backgroundImage = _root.Q<Image>("BG");
            _nameLabel = _root.Q<Label>("Name");
            _textLabel = _root.Q<Label>("Text");

            for (int i = 0; i < _characterSlotsCount; i++)
            {
                _characterImages[i] = _root.Q<Image>($"Character{i}");
                if (_characterImages[i] == null)
                {
                    Debug.LogWarning($"[NovellUiController] Слот персонажа Character{i} не найден в UXML.");
                }
            }

            if (_nameLabel == null || _textLabel == null || _backgroundImage == null)
            {
                Debug.LogWarning("[NovellUiController] Не все элементы найдены (BG, Name, Text) в корне NovellScreen.");
            }

            if (_root != null)
            {
                _root.UnregisterCallback<PointerUpEvent>(OnRootPointerUp);
                _root.RegisterCallback<PointerUpEvent>(OnRootPointerUp);
            }

            // === НОВОЕ: Флаг инициализации ===
            _isUIInitialized = true;

            // === НОВОЕ: Выполняем отложенные команды ===
            Debug.Log($"[NovellUiController] UI инициализирован. Выполняем {_pendingCommands.Count} отложенных команд");
            while (_pendingCommands.Count > 0)
            {
                var command = _pendingCommands.Dequeue();
                command?.Invoke();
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
            if (DialogueInputUtility.CheckAdvanceInput())
            {
                OnUserAdvanceInput?.Invoke();
            }
        }

        public void SetAdvanceInputEnabled(bool enabled)
        {
            _isAdvanceInputEnabled = enabled;
            DialogueInputUtility.SetInputEnabled(enabled);
        }

        #endregion

        #region Публичное API: Фон

        /// <summary>
        /// Устанавливает фоновое изображение сцены.
        /// </summary>
        /// <param name="backgroundSprite">Спрайт фона (Location)</param>
        public void SetBackground(Sprite backgroundSprite)
        {
            if (_backgroundImage != null && backgroundSprite != null)
            {
                _backgroundImage.sprite = backgroundSprite;
                OnBackgroundChanged?.Invoke(backgroundSprite);
            }
        }

        /// <summary>
        /// Очищает фоновое изображение.
        /// </summary>
        public void ClearBackground()
        {
            if (_backgroundImage != null)
            {
                _backgroundImage.sprite = null;
            }
        }

        #endregion

        #region Публичное API: Текст и говорящий

        /// <summary>
        /// Отображает реплику персонажа с опциональным спрайтом.
        /// Примечание: спрайт в этом методе устанавливается в первый слот.
        /// Для точного контроля используйте SetCharacterSprite().
        /// </summary>
        public void Say(string text, string speakerName = null, Sprite characterSprite = null)
        {
            // === ИСПРАВЛЕНИЕ: Добавляем в очередь если UI не готов ===
            if (!_isUIInitialized || _textLabel == null)
            {
                Debug.LogWarning($"[NovellUiController] Say() вызван до инициализации UI! Добавлено в очередь: '{text}'");
                _pendingCommands.Enqueue(() =>
                {
                    SayInternal(text, speakerName, characterSprite);
                });
                return;
            }

            SayInternal(text, speakerName, characterSprite);
        }

        private void SayInternal(string text, string speakerName = null, Sprite characterSprite = null)
        {
            if (characterSprite != null)
            {
                SetCharacterSprite(0, characterSprite);
            }
            SetSpeakerName(speakerName);

            if (_typingCoroutine != null) StopCoroutine(_typingCoroutine);
            _typingCoroutine = StartCoroutine(TypeTextRoutine(text));
        }

        public void SkipTyping() => _isSkipping = true;

        public void SetSpeakerName(string name)
        {
            if (_nameLabel != null)
            {
                if (string.IsNullOrEmpty(name))
                {
                    _nameLabel.style.display = DisplayStyle.None;
                }
                else
                {
                    _nameLabel.text = name;
                    _nameLabel.style.display = DisplayStyle.Flex;
                }
            }
        }

        #endregion

        #region Публичное API: Управление персонажами

        /// <summary>
        /// Устанавливает спрайт персонажа в указанный слот.
        /// </summary>
        /// <param name="slotIndex">Индекс слота (0-3)</param>
        /// <param name="sprite">Спрайт персонажа</param>
        /// <param name="horizontalOffset">Горизонтальный сдвиг в процентах (-50 до 50)</param>
        /// <param name="flipped">Отзеркалить спрайт по горизонтали</param>
        public void SetCharacterSprite(int slotIndex, Sprite sprite, int horizontalOffset = 0, bool flipped = false)
        {
            if (!IsValidSlot(slotIndex))
            {
                Debug.LogWarning($"[NovellUiController] Неверный индекс слота: {slotIndex}. Допустимо: 0-{_characterSlotsCount - 1}");
                return;
            }

            var img = _characterImages[slotIndex];
            if (img == null)
            {
                Debug.LogWarning($"[NovellUiController] Слот {slotIndex} не инициализирован.");
                return;
            }

            img.sprite = sprite;
            _characterSprites[slotIndex] = sprite;

            // Применяем сдвиг
            ApplyHorizontalOffset(img, horizontalOffset);

            // Применяем отражение
            ApplyFlip(img, flipped);

            // Делаем видимым
            img.AddToClassList("CharActive");
            img.RemoveFromClassList("CharInactive");
            _characterActive[slotIndex] = true;

            OnCharacterSpriteChanged?.Invoke(slotIndex, sprite);
        }

        /// <summary>
        /// Удаляет персонажа из указанного слота.
        /// </summary>
        /// <param name="slotIndex">Индекс слота (0-3)</param>
        public void ClearCharacterSlot(int slotIndex)
        {
            if (!IsValidSlot(slotIndex)) return;

            var img = _characterImages[slotIndex];
            if (img == null) return;

            img.sprite = null;
            _characterSprites[slotIndex] = null;
            _characterActive[slotIndex] = false;

            // Сбрасываем стили
            img.RemoveFromClassList("CharActive");
            img.RemoveFromClassList("CharInactive");
            img.RemoveFromClassList("Flipped");

            OnCharacterHidden?.Invoke(slotIndex);
        }

        /// <summary>
        /// Активирует слот персонажа (делает его полностью видимым).
        /// Используется для выделения говорящего персонажа.
        /// </summary>
        /// <param name="slotIndex">Индекс слота (0-3)</param>
        public void ActivateSlot(int slotIndex)
        {
            if (!IsValidSlot(slotIndex) || _characterImages[slotIndex] == null) return;

            var img = _characterImages[slotIndex];
            img.RemoveFromClassList("CharInactive");
            img.AddToClassList("CharActive");
            _characterActive[slotIndex] = true;
        }

        /// <summary>
        /// Деактивирует слот персонажа (затемняет его).
        /// Используется для визуального отделения неактивных персонажей.
        /// </summary>
        /// <param name="slotIndex">Индекс слота (0-3)</param>
        public void DeactivateSlot(int slotIndex)
        {
            if (!IsValidSlot(slotIndex) || _characterImages[slotIndex] == null) return;

            var img = _characterImages[slotIndex];
            img.RemoveFromClassList("CharActive");
            img.AddToClassList("CharInactive");
        }

        /// <summary>
        /// "Внимание на персонаже" — затемняет всех персонажей, кроме указанного.
        /// Полезно для моментального фокуса на говорящем.
        /// </summary>
        /// <param name="activeSlotIndex">Индекс слота, который останется активным</param>
        public void FocusOnCharacter(int activeSlotIndex)
        {
            if (!IsValidSlot(activeSlotIndex))
            {
                Debug.LogWarning($"[NovellUiController] Неверный индекс слота для фокуса: {activeSlotIndex}");
                return;
            }

            for (int i = 0; i < _characterSlotsCount; i++)
            {
                if (i == activeSlotIndex)
                {
                    ActivateSlot(i);
                }
                else if (_characterSprites[i] != null) // Только если там есть спрайт
                {
                    DeactivateSlot(i);
                }
            }
        }

        /// <summary>
        /// Активирует все слоты с персонажами (снимает затемнение).
        /// </summary>
        public void ActivateAllCharacters()
        {
            for (int i = 0; i < _characterSlotsCount; i++)
            {
                if (_characterSprites[i] != null)
                {
                    ActivateSlot(i);
                }
            }
        }

        /// <summary>
        /// Очищает все слоты персонажей.
        /// </summary>
        public void ClearAllCharacters()
        {
            for (int i = 0; i < _characterSlotsCount; i++)
            {
                ClearCharacterSlot(i);
            }
        }

        /// <summary>
        /// Проверяет, есть ли персонаж в указанном слоте.
        /// </summary>
        public bool HasCharacter(int slotIndex)
        {
            if (!IsValidSlot(slotIndex)) return false;
            return _characterSprites[slotIndex] != null;
        }

        /// <summary>
        /// Устанавливает горизонтальный сдвиг для персонажа.
        /// </summary>
        /// <param name="slotIndex">Индекс слота (0-3)</param>
        /// <param name="offsetPercent">Сдвиг в процентах (-50 до 50)</param>
        public void SetCharacterOffset(int slotIndex, int offsetPercent)
        {
            if (!IsValidSlot(slotIndex) || _characterImages[slotIndex] == null) return;
            ApplyHorizontalOffset(_characterImages[slotIndex], offsetPercent);
        }

        /// <summary>
        /// Устанавливает или снимает отражение персонажа.
        /// </summary>
        public void SetCharacterFlip(int slotIndex, bool flipped)
        {
            if (!IsValidSlot(slotIndex) || _characterImages[slotIndex] == null) return;
            ApplyFlip(_characterImages[slotIndex], flipped);
        }

        #endregion

        #region Публичное API: Демо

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
            var testSprite = Resources.Load<Sprite>("Characters/Shasha/Avatars/01");
            yield return new WaitForSeconds(1f);
            Say("Это режим визуальной новеллы.", "Система");
            while (_typingCoroutine != null) yield return null;
            yield return new WaitForSeconds(1f);
            Say("Здесь нет истории сообщений. Только текущая реплика.", "Дизайнер", testSprite);
            while (_typingCoroutine != null) yield return null;
            yield return new WaitForSeconds(1f);
            Say("Но архитектура управления UI такая же, как и в чате!", "Программист");
            while (_typingCoroutine != null) yield return null;
            OnDemoFinished?.Invoke();
        }

        #endregion

        #region Приватные методы

        private bool IsValidSlot(int slotIndex)
        {
            return slotIndex >= 0 && slotIndex < _characterSlotsCount;
        }

        private void ApplyHorizontalOffset(Image img, int offsetPercent)
        {
            // Ограничиваем диапазон
            offsetPercent = Mathf.Clamp(offsetPercent, -50, 50);
            
            // Получаем текущий left из USS класса или используем дефолт
            float baseLeft = GetBaseLeftForSlot(img);
            float newLeft = baseLeft + offsetPercent;
            
            img.style.left = new Length(newLeft, LengthUnit.Percent);
        }

        private float GetBaseLeftForSlot(Image img)
        {
            // Определяем базовую позицию по классам слотов
            if (img.ClassListContains("SlotLeftFar")) return 12f;
            if (img.ClassListContains("SlotLeftMid")) return 22f;
            if (img.ClassListContains("SlotLeftNear")) return 32f;
            if (img.ClassListContains("SlotCenter")) return 50f;
            if (img.ClassListContains("SlotRightNear")) return 68f;
            if (img.ClassListContains("SlotRightMid")) return 78f;
            if (img.ClassListContains("SlotRightFar")) return 88f;
            return 50f; // Дефолт
        }

        private void ApplyFlip(Image img, bool flipped)
        {
            if (flipped)
            {
                img.AddToClassList("Flipped");
            }
            else
            {
                img.RemoveFromClassList("Flipped");
            }
        }

        #endregion

        #region Корутины

        private IEnumerator TypeTextRoutine(string text)
        {
            OnTextStarted?.Invoke();

            if (_textLabel == null)
            {
                Debug.LogError("[NovellUiController] _textLabel is null! Check UXML for Label with name 'Text'");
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
    }
}
