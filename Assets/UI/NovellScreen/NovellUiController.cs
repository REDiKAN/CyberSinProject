using UnityEngine;
using UnityEngine.UIElements;
using System.Collections;
using System;

namespace UI.NovellScreen
{
    /// <summary>
    /// Контроллер интерфейса классической новеллы.
    /// Работает в связке с UIManager. Инициализируется при открытии экрана Novell.
    /// Поддерживает унифицированную систему ввода (Вариант Б).
    /// </summary>
    public class NovellUiController : MonoBehaviour
    {
        public static NovellUiController Instance { get; private set; }
        [Header("Links")]
        [Tooltip("Ссылка на UIManager для отслеживания смены экранов.")]
        [SerializeField] private UIManager _uiManager;
        [Header("Настройки текста")]
        [Tooltip("Скорость печати текста (секунды на символ).")]
        [SerializeField] private float _typingSpeed = 0.05f;
        [Tooltip("Задержка перед началом печати текста.")]
        [SerializeField] private float _startDelay = 0.1f;
        [Tooltip("Включитm демку")]
        [SerializeField] private bool _demoOn = true;

        [Header("Input Settings")]
        [SerializeField] private float _scrollDebounceMs = 250f;

        #region События
        public event Action OnTextFinished;
        public event Action OnTextStarted;
        public event Action<Sprite> OnCharacterChanged;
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
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_uiManager != null)
            {
                _uiManager.OnScreenChanged -= HandleScreenChanged;
            }

            // Отписка от событий UI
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

            if (_nameLabel == null || _textLabel == null || _backgroundImage == null)
            {
                Debug.LogWarning("[NovellUiController] Не все элементы найдены (BG, Name, Text) в корне NovellScreen.");
            }

            if (_root != null)
            {
                _root.UnregisterCallback<PointerUpEvent>(OnRootPointerUp);
                _root.RegisterCallback<PointerUpEvent>(OnRootPointerUp);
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
            // Клавиатура, Геймпад, Скролл, Тач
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

        #region Публичное API
        public void Say(string text, string speakerName = null, Sprite characterSprite = null)
        {
            if (characterSprite != null) SetCharacterSprite(characterSprite);
            SetSpeakerName(speakerName);
            if (_typingCoroutine != null) StopCoroutine(_typingCoroutine);
            _typingCoroutine = StartCoroutine(TypeTextRoutine(text));
        }

        public void SkipTyping() => _isSkipping = true;

        public void SetCharacterSprite(Sprite sprite)
        {
            if (_backgroundImage != null)
            {
                _backgroundImage.sprite = sprite;
                OnCharacterChanged?.Invoke(sprite);
            }
        }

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

        #region Корутины
        private IEnumerator TypeTextRoutine(string text)
        {
            OnTextStarted?.Invoke();
            if (_textLabel != null) _textLabel.text = "";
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

        private void OnRootPointerUp(PointerUpEvent evt)
        {
            // Игнорируем клики по интерактивным элементам
            if (evt.target is Button || evt.target is TextField)
                return;

            if (_isAdvanceInputEnabled)
            {
                OnUserAdvanceInput?.Invoke();
            }
        }
    }
}