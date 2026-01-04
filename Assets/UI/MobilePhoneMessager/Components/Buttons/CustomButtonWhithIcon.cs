using UnityEngine;
using UnityEngine.UIElements;
using UnityEditor.UIElements;
using System;

[UxmlElement]
public partial class CustomButtonWithIcon : VisualElement
{
    // Ссылки на внутренние элементы
    private Image _iconImage;
    private VisualElement _buttonContainer;
    
    // Пути к ресурсам иконок
    private string _normalIconPath;
    private string _hoverIconPath;
    private string _pressedIconPath;
    
    // Цвета для разных состояний
    private Color _normalColor = new Color(0.525f, 0.173f, 0.161f);
    private Color _hoverColor = new Color(0.725f, 0.373f, 0.361f);
    private Color _pressedColor = new Color(0.425f, 0.073f, 0.061f);
    
    // Флаг загрузки шаблона
    private bool _isTemplateLoaded = false;
    
    // Событие нажатия
    public event Action Clicked;

    #region UXML Атрибуты
    
    [UxmlAttribute("normal-icon")]
    public string NormalIcon
    {
        get => _normalIconPath;
        set
        {
            _normalIconPath = value;
            UpdateIcon();
        }
    }
    
    [UxmlAttribute("hover-icon")]
    public string HoverIcon
    {
        get => _hoverIconPath;
        set
        {
            _hoverIconPath = value;
            UpdateIcon();
        }
    }
    
    [UxmlAttribute("pressed-icon")]
    public string PressedIcon
    {
        get => _pressedIconPath;
        set
        {
            _pressedIconPath = value;
            UpdateIcon();
        }
    }
    
    [UxmlAttribute("normal-color")]
    public Color NormalColor
    {
        get => _normalColor;
        set
        {
            _normalColor = value;
            if (GetCurrentState() == ButtonState.Normal)
                UpdateBackgroundColor();
        }
    }
    
    [UxmlAttribute("hover-color")]
    public Color HoverColor
    {
        get => _hoverColor;
        set
        {
            _hoverColor = value;
            if (GetCurrentState() == ButtonState.Hover)
                UpdateBackgroundColor();
        }
    }
    
    [UxmlAttribute("pressed-color")]
    public Color PressedColor
    {
        get => _pressedColor;
        set
        {
            _pressedColor = value;
            if (GetCurrentState() == ButtonState.Pressed)
                UpdateBackgroundColor();
        }
    }
    
    #endregion
    
    #region Внутренние состояния
    
    private enum ButtonState
    {
        Normal,
        Hover,
        Pressed
    }
    
    private ButtonState _currentState = ButtonState.Normal;
    
    private ButtonState GetCurrentState()
    {
        return _currentState;
    }
    
    #endregion
    
    #region Конструкторы
    
    public CustomButtonWithIcon()
    {
        // Включаем возможность получения фокуса для взаимодействия
        focusable = true;
        AddToClassList("custom-button-with-icon");
    }
    
    public CustomButtonWithIcon(string normalIcon, string hoverIcon = null) 
        : this()
    {
        NormalIcon = normalIcon;
        HoverIcon = hoverIcon ?? normalIcon;
    }
    
    #endregion
    
    #region Инициализация шаблона
    
    /// <summary>
    /// Загрузка UXML шаблона для визуального отображения
    /// </summary>
    public void LoadTemplate(VisualTreeAsset uxmlFile)
    {
        if (uxmlFile == null)
        {
            Debug.LogWarning("[CustomButtonWithIcon] UXML файл не может быть null");
            return;
        }
        
        // Очищаем предыдущее содержимое
        if (_isTemplateLoaded)
        {
            Clear();
        }
        
        // Клонируем шаблон в текущий элемент
        uxmlFile.CloneTree(this);
        
        // Находим внутренние элементы
        _iconImage = this.Q<Image>("ButtonImage");
        _buttonContainer = this.Q("ButtonContainer");
        
        // Если контейнер не найден, используем сам элемент как кнопку
        if (_buttonContainer == null)
        {
            _buttonContainer = this;
        }
        
        // Регистрируем обработчики событий
        RegisterCallbacks();
        
        // Применяем текущие значения
        UpdateIcon();
        UpdateBackgroundColor();
        
        _isTemplateLoaded = true;
    }
    
    #endregion
    
    #region Регистрация событий
    
    private void RegisterCallbacks()
    {
        // Регистрируем обработчики для псевдоклассов Unity
        _buttonContainer?.RegisterCallback<MouseEnterEvent>(OnMouseEnter);
        _buttonContainer?.RegisterCallback<MouseLeaveEvent>(OnMouseLeave);
        _buttonContainer?.RegisterCallback<MouseDownEvent>(OnMouseDown);
        _buttonContainer?.RegisterCallback<MouseUpEvent>(OnMouseUp);
        
        // Также поддерживаем стандартные USS псевдоклассы
        this.RegisterCallback<FocusInEvent>(OnFocusIn);
        this.RegisterCallback<FocusOutEvent>(OnFocusOut);
    }
    
    private void UnregisterCallbacks()
    {
        _buttonContainer?.UnregisterCallback<MouseEnterEvent>(OnMouseEnter);
        _buttonContainer?.UnregisterCallback<MouseLeaveEvent>(OnMouseLeave);
        _buttonContainer?.UnregisterCallback<MouseDownEvent>(OnMouseDown);
        _buttonContainer?.UnregisterCallback<MouseUpEvent>(OnMouseUp);
        
        this.UnregisterCallback<FocusInEvent>(OnFocusIn);
        this.UnregisterCallback<FocusOutEvent>(OnFocusOut);
    }
    
    #endregion
    
    #region Обработчики событий мыши
    
    private void OnMouseEnter(MouseEnterEvent evt)
    {
        SetState(ButtonState.Hover);
    }
    
    private void OnMouseLeave(MouseLeaveEvent evt)
    {
        SetState(ButtonState.Normal);
    }
    
    private void OnMouseDown(MouseDownEvent evt)
    {
        if (evt.button == 0) // Левая кнопка мыши
        {
            SetState(ButtonState.Pressed);
        }
    }
    
    private void OnMouseUp(MouseUpEvent evt)
    {
        if (evt.button == 0)
        {
            // Возвращаем состояние hover если мышь всё ещё над элементом
            var localPoint = _buttonContainer.WorldToLocal(evt.mousePosition);
            var rect = _buttonContainer.contentRect;
            
            if (rect.Contains(localPoint))
            {
                SetState(ButtonState.Hover);
                
                // Вызываем событие клика
                Clicked?.Invoke();
            }
            else
            {
                SetState(ButtonState.Normal);
            }
        }
    }
    
    private void OnFocusIn(FocusInEvent evt)
    {
        _buttonContainer?.AddToClassList("focused");
    }
    
    private void OnFocusOut(FocusOutEvent evt)
    {
        _buttonContainer?.RemoveFromClassList("focused");
    }
    
    #endregion
    
    #region Управление состоянием
    
    private void SetState(ButtonState newState)
    {
        if (_currentState == newState)
            return;
        
        _currentState = newState;
        
        // Обновляем визуальное состояние
        UpdateIcon();
        UpdateBackgroundColor();
        
        // Добавляем/убираем псевдоклассы для USS
        UpdatePseudoClasses();
    }
    
    private void UpdatePseudoClasses()
    {
        _buttonContainer?.RemoveFromClassList("button-normal");
        _buttonContainer?.RemoveFromClassList("button-hover");
        _buttonContainer?.RemoveFromClassList("button-pressed");
        
        switch (_currentState)
        {
            case ButtonState.Normal:
                _buttonContainer?.AddToClassList("button-normal");
                break;
            case ButtonState.Hover:
                _buttonContainer?.AddToClassList("button-hover");
                break;
            case ButtonState.Pressed:
                _buttonContainer?.AddToClassList("button-pressed");
                break;
        }
    }
    
    #endregion
    
    #region Обновление иконки
    
    private void UpdateIcon()
    {
        if (_iconImage == null)
            return;
        
        string iconPath = _normalIconPath;
        
        switch (_currentState)
        {
            case ButtonState.Hover:
                iconPath = !string.IsNullOrEmpty(_hoverIconPath) ? _hoverIconPath : _normalIconPath;
                break;
            case ButtonState.Pressed:
                iconPath = !string.IsNullOrEmpty(_pressedIconPath) ? _pressedIconPath : _hoverIconPath;
                break;
        }
        
        if (!string.IsNullOrEmpty(iconPath))
        {
            var texture = Resources.Load<Texture2D>(iconPath);
            if (texture != null)
            {
                _iconImage.image = texture;
            }
            else
            {
                // Пробуем загрузить как Sprite
                var sprite = Resources.Load<Sprite>(iconPath);
                if (sprite != null)
                {
                    _iconImage.image = sprite.texture;
                }
            }
        }
    }
    
    #endregion
    
    #region Обновление цвета фона
    
    private void UpdateBackgroundColor()
    {
        if (_buttonContainer == null)
            return;
        
        Color targetColor = _normalColor;
        
        switch (_currentState)
        {
            case ButtonState.Hover:
                targetColor = _hoverColor;
                break;
            case ButtonState.Pressed:
                targetColor = _pressedColor;
                break;
        }
        
        // Применяем цвет с использованием стиля
        _buttonContainer.style.backgroundColor = targetColor;
    }
    
    #endregion
    
    #region Публичные методы
    
    /// <summary>
    /// Установка иконок для всех состояний одной командой
    /// </summary>
    public void SetIcons(string normal, string hover = null, string pressed = null)
    {
        NormalIcon = normal;
        HoverIcon = hover ?? normal;
        PressedIcon = pressed ?? hover ?? normal;
    }
    
    /// <summary>
    /// Установка цветов для всех состояний
    /// </summary>
    public void SetColors(Color normal, Color hover, Color pressed)
    {
        _normalColor = normal;
        _hoverColor = hover;
        _pressedColor = pressed;
        UpdateBackgroundColor();
    }
    
    /// <summary>
    /// Программная имитация клика
    /// </summary>
    public void PerformClick()
    {
        Clicked?.Invoke();
    }
    
    #endregion
    
    #region IDisposable
    
    protected override void OnDetachFromPanel()
    {
        UnregisterCallbacks();
        base.OnDetachFromPanel();
    }
    
    #endregion
}
