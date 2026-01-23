using UnityEngine;
using UnityEngine.UIElements;
using System;
using System.Collections;

namespace UI.NovellScreen
{
    /// <summary>
    /// Контроллер интерфейса классической новеллы.
    /// Отвечает за отображение диалогов, имен и спрайтов персонажей.
    /// </summary>
    public class NovellUiController : MonoBehaviour
    {
        public static NovellUiController Instance { get; private set; }

        [Header("Links")]
        [Tooltip("Ссылка на UIDocument (если на этом же объекте, найдется автоматически).")]
        [SerializeField] private UIDocument _uiDocument;

        [Header("Настройки текста")]
        [Tooltip("Скорость печати текста (секунды на символ).")]
        [SerializeField] private float _typingSpeed = 0.05f;
        
        [Tooltip("Задержка перед началом печати текста.")]
        [SerializeField] private float _startDelay = 0.2f;

        #region События

        /// <summary>
        /// Событие завершения печати текста.
        /// </summary>
        public event Action OnTextFinished;

        /// <summary>
        /// Событие начала печати текста.
        /// </summary>
        public event Action OnTextStarted;
        
        /// <summary>
        /// Событие смены персонажа (спрайта).
        /// </summary>
        public event Action<Sprite> OnCharacterChanged;
        
        #endregion

        #region Приватные поля

        private VisualElement _root;
        private Label _nameLabel;
        private Label _textLabel;
        private Image _backgroundImage;
        
        private Coroutine _typingCoroutine;
        private bool _isSkipping = false;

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
            InitializeUI();
        }

        /// <summary>
        /// Инициализация ссылок на UI элементы.
        /// </summary>
        public void InitializeUI()
        {
            if (_uiDocument == null)
                _uiDocument = GetComponent<UIDocument>();

            if (_uiDocument == null)
            {
                Debug.LogError("[NovellUiController] UIDocument не найден!");
                return;
            }

            _root = _uiDocument.rootVisualElement;

            // Ищем элементы по именам из UXML
            _backgroundImage = _root.Q<Image>("BG");
            _nameLabel = _root.Q<Label>("Name");
            _textLabel = _root.Q<Label>("Text");

            if (_nameLabel == null || _textLabel == null || _backgroundImage == null)
            {
                Debug.LogWarning("[NovellUiController] Не удалось найти элементы UI (BG, Name, Text). Проверьте имена в UXML.");
            }
            
            // Очищаем текст при старте
            if(_textLabel != null) _textLabel.text = "";
        }

        #endregion

        #region Публичное API

        /// <summary>
        /// Основной метод: показать диалог.
        /// </summary>
        /// <param name="text">Текст сообщения.</param>
        /// <param name="speakerName">Имя говорящего (если null - имя скрывается).</param>
        /// <param name="characterSprite">Спрайт персонажа/фон (опционально).</param>
        public void Say(string text, string speakerName = null, Sprite characterSprite = null)
        {
            if (characterSprite != null)
            {
                SetCharacterSprite(characterSprite);
            }

            SetSpeakerName(speakerName);
            
            if (_typingCoroutine != null)
            {
                StopCoroutine(_typingCoroutine);
            }
            
            _typingCoroutine = StartCoroutine(TypeTextRoutine(text));
        }

        /// <summary>
        /// Мгновенно завершить печать текста (если нужно скипать анимацию по клику).
        /// </summary>
        public void SkipTyping()
        {
            _isSkipping = true;
        }

        /// <summary>
        /// Установить спрайт фона/персонажа.
        /// </summary>
        public void SetCharacterSprite(Sprite sprite)
        {
            if (_backgroundImage != null)
            {
                _backgroundImage.sprite = sprite;
                OnCharacterChanged?.Invoke(sprite);
            }
        }

        /// <summary>
        /// Установить имя говорящего.
        /// </summary>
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

        /// <summary>
        /// Скрыть весь интерфейс диалога.
        /// </summary>
        public void HideDialogue()
        {
            if (_root != null)
                _root.style.display = DisplayStyle.None;
        }

        /// <summary>
        /// Показать интерфейс диалога.
        /// </summary>
        public void ShowDialogue()
        {
            if (_root != null)
                _root.style.display = DisplayStyle.Flex;
        }

        #endregion

        #region Корутины

        private IEnumerator TypeTextRoutine(string text)
        {
            OnTextStarted?.Invoke();
            
            if (_textLabel != null) _textLabel.text = "";
            
            if (_startDelay > 0)
                yield return new WaitForSeconds(_startDelay);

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
            
            // Убеждаемся, что текст полный (на случай прерывания или пропусков)
            _textLabel.text = text; 
            
            _typingCoroutine = null;
            OnTextFinished?.Invoke();
        }

        #endregion
    }
}