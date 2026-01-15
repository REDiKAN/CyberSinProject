using UnityEngine;
using UnityEngine.UIElements;

[RequireComponent(typeof(UIDocument))]
public class ChatScrollDrag : MonoBehaviour
{
    private const string ScrollViewName = "ChatMessagesSrollView";
    private const string MessageBoxName = "MessageBox";
    private const string ImageElementClass = "message-image";

    [Header("Скорость скролла")]
    [Tooltip("Множитель скорости прокрутки при drag")]
    [SerializeField] private float scrollSpeed = 3f;

    [Header("Инерция (после отпускания)")]
    [Tooltip("Начальная скорость инерции при отпускании")]
    [SerializeField] private float inertiaStrength = 100f;

    [Tooltip("Замедление инерции")]
    [SerializeField] private float inertiaDrag = 5f;

    [Header("Эластичность")]
    [Tooltip("Сила отскока при выходе за границы")]
    [SerializeField] private float elasticityStrength = 800f;

    [Tooltip("Замедление отскока")]
    [SerializeField] private float elasticityDrag = 20f;

    [Header("Поведение кликов")]
    [Tooltip("Максимальное время в секундах для определения короткого клика")]
    [SerializeField] private float shortClickTimeThreshold = 0.25f;

    [Tooltip("Максимальное смещение в пикселях для определения клика")]
    [SerializeField] private float clickMovementThreshold = 10f;

    private ScrollView _scrollView;
    private VisualElement _viewport;
    private VisualElement _contentContainer;
    private VisualElement _verticalScroller;
    private VisualElement _messageBox;

    private bool _isDragging;
    private bool _isPointerDown;  // Флаг: кнопка мыши нажата
    private Vector2 _lastMousePosition;
    private float _lastDragVelocity;
    private Vector2 _dragStartPosition;
    private float _dragStartTime;
    private bool _isClickOnImage;
    private VisualElement _clickedImageElement;
    
    // Флаг: был ли movement больше порога во время drag
    private bool _hasExceededMovementThreshold;

    // Состояния: Idle -> Dragging -> Inertia -> Elasticity -> Idle
    private enum ScrollState { Idle, Dragging, Inertia, Elasticity }
    private ScrollState _currentState = ScrollState.Idle;

    private float _inertiaVelocity;
    private float _elasticVelocity;
    private float _elasticTarget;

    private float MaxScrollY { get; set; }

    public delegate void OnNewMessageRequested();
    public event OnNewMessageRequested NewMessageRequested;

    public delegate void OnImageZoomRequested(VisualElement imageElement);
    public event OnImageZoomRequested ImageZoomRequested;

    private void Start()
    {
        var uidocument = GetComponent<UIDocument>();
        var root = uidocument.rootVisualElement;

        _scrollView = root.Q<ScrollView>(ScrollViewName);

        if (_scrollView == null)
        {
            Debug.LogWarning($"[ChatScrollDrag] Не найден ScrollView '{ScrollViewName}'");
            return;
        }

        _viewport = _scrollView.Q(className: "unity-scroll-view__content-viewport");
        _contentContainer = _scrollView.contentContainer;
        _verticalScroller = _scrollView.Q(className: "unity-scroller");
        _verticalScroller.pickingMode = PickingMode.Position;

        _messageBox = root.Q(MessageBoxName);

        // Отключаем встроенную инерцию ScrollView
        _scrollView.scrollDecelerationRate = 0f;
        _scrollView.elasticAnimationIntervalMs = 0;

        _viewport.RegisterCallback<MouseDownEvent>(OnMouseDown);
        _viewport.RegisterCallback<MouseMoveEvent>(OnMouseMove);
        _viewport.RegisterCallback<MouseUpEvent>(OnMouseUp);
        _viewport.RegisterCallback<PointerDownEvent>(OnPointerDown);
        _viewport.RegisterCallback<PointerUpEvent>(OnPointerUp);

        RecalculateMaxScroll();

        Debug.Log($"[ChatScrollDrag] Drag-прокрутка активирована для {ScrollViewName}");
        Debug.Log($"[ChatScrollDrag] Threshold settings - Time: {shortClickTimeThreshold}s, Movement: {clickMovementThreshold}px");
    }

    /// <summary>
    /// Проверяет, является ли элемент или его родители картинкой чата
    /// </summary>
    private bool IsImageElement(VisualElement element)
    {
        if (element == null) return false;

        var current = element;
        while (current != null)
        {
            if (current.ClassListContains(ImageElementClass))
                return true;
            if (current == _messageBox)
                return false;
            current = current.parent;
        }

        return false;
    }

    /// <summary>
    /// Проверяет, является ли элемент частью скроллбара
    /// </summary>
    private bool IsScrollerElement(VisualElement element)
    {
        if (element == null) return false;

        // Проверяем сам элемент и всех его родителей
        var current = element;
        while (current != null)
        {
            if (current == _verticalScroller)
                return true;
            current = current.parent;
        }

        // Также проверяем по классу
        return element.ClassListContains("unity-scroller") ||
               element.ClassListContains("unity-scroller__track") ||
               element.ClassListContains("unity-scroller__thumb");
    }

    private void OnPointerDown(PointerDownEvent evt)
    {
        Debug.Log($"[DEBUG] OnPointerDown called - button: {evt.button}, target: {evt.target}");
        
        _isPointerDown = true;  // Устанавливаем флаг нажатия
        
        if (evt.button != 0) return;

        var targetElement = evt.target as VisualElement;
        bool isImage = IsImageElement(targetElement);
        
        Debug.Log($"[DEBUG] OnPointerDown - IsImageElement: {isImage}");
        
        // Проверяем, является ли цель клика картинкой
        if (isImage)
        {
            _isClickOnImage = true;
            _clickedImageElement = targetElement;
            // Сохраняем начальную позицию для определения перемещения
            _dragStartPosition = evt.localPosition;
            _dragStartTime = Time.time;
            Debug.Log($"[DEBUG] OnPointerDown - Set _isClickOnImage = true");
        }
        else
        {
            _isClickOnImage = false;
            _clickedImageElement = null;
            Debug.Log("[DEBUG] OnPointerDown - Set _isClickOnImage = false");
        }
        
        // Сбрасываем флаг movement
        _hasExceededMovementThreshold = false;
    }

    private void OnMouseDown(MouseDownEvent evt)
    {
        Debug.Log($"[DEBUG] OnMouseDown called - button: {evt.button}, _isClickOnImage: {_isClickOnImage}");
        
        if (evt.button != 0) return;

        // Игнорируем если клик на скроллбаре
        if (IsScrollerElement(evt.target as VisualElement))
        {
            Debug.Log("[DEBUG] OnMouseDown - skipped (scroller element)");
            return;
        }

        // Если клик по картинке - не обрабатываем как скролл/новое сообщение
        if (_isClickOnImage)
        {
            Debug.Log("[DEBUG] OnMouseDown - skipped (click on image)");
            // Не вызываем StopPropagation(), чтобы событие дошло до обработчика картинки
            return;
        }

        // НЕ начинаем drag сразу! Только запоминаем параметры
        Debug.Log("[DEBUG] OnMouseDown - Just recording start position and time (NOT starting drag yet)");
        
        // Останавливаем любые анимации
        _currentState = ScrollState.Idle;
        _inertiaVelocity = 0;
        _elasticVelocity = 0;

        _isDragging = false;  // Пока не drag
        _lastMousePosition = evt.mousePosition;
        _dragStartPosition = evt.mousePosition;
        _dragStartTime = Time.time;
        _lastDragVelocity = 0;

        // НЕ делаем CaptureMouse и НЕ вызываем StopPropagation!
        // Оставляем возможность другим обработчикам получить событие
    }

    private void OnPointerUp(PointerUpEvent evt)
    {
        Debug.Log($"[DEBUG] OnPointerUp called - button: {evt.button}, _isClickOnImage: {_isClickOnImage}");
        
        _isPointerDown = false;  // Сбрасываем флаг нажатия
        
        if (_isClickOnImage && _clickedImageElement != null)
        {
            float pressDuration = Time.time - _dragStartTime;
            float movementDistance = Vector2.Distance(_dragStartPosition, evt.localPosition);
            
            Debug.Log($"[DEBUG] OnPointerUp - Image click check: duration={pressDuration:F2}s, movement={movementDistance:F1}px");

            // Если это короткий клик без значительного перемещения - зум
            bool isShortClick = pressDuration < shortClickTimeThreshold && 
                                movementDistance < clickMovementThreshold;
            
            Debug.Log($"[DEBUG] OnPointerUp - Is short click: {isShortClick}");

            if (isShortClick)
            {
                Debug.Log("[DEBUG] OnPointerUp - Triggering ImageZoomRequested");
                ImageZoomRequested?.Invoke(_clickedImageElement);
            }

            _isClickOnImage = false;
            _clickedImageElement = null;
        }
    }

    private void OnMouseMove(MouseMoveEvent evt)
    {
        // ИГНОРИРУЕМ если кнопка не нажата!
        if (!_isPointerDown)
        {
            Debug.Log($"[DEBUG] OnMouseMove - ignored (button not pressed)");
            return;
        }
        
        Debug.Log($"[DEBUG] OnMouseMove - pointer is down, processing...");
        
        // Если уже в режиме drag - обрабатываем прокрутку
        if (_isDragging && _viewport.HasMouseCapture())
        {
            float deltaY = evt.mousePosition.y - _lastMousePosition.y;
            _lastMousePosition = evt.mousePosition;

            if (Mathf.Abs(deltaY) < 0.1f) return;

            // Запоминаем скорость для инерции
            _lastDragVelocity = deltaY * scrollSpeed;

            // Применяем прокрутку
            float newScrollY = _scrollView.scrollOffset.y + _lastDragVelocity;
            _scrollView.scrollOffset = new Vector2(_scrollView.scrollOffset.x, newScrollY);

            evt.StopPropagation();
            return;
        }

        // Если ещё не в режиме drag - проверяем, нужно ли его начать
        
        // Проверяем, было ли превышено время зажатия
        float pressDuration = Time.time - _dragStartTime;
        bool timeExceeded = pressDuration >= shortClickTimeThreshold;
        
        // Проверяем, было ли превышено движение
        float totalMovement = Vector2.Distance(_dragStartPosition, evt.mousePosition);
        bool movementExceeded = totalMovement >= clickMovementThreshold;
        
        Debug.Log($"[DEBUG] OnMouseMove - pressDuration={pressDuration:F2}s, totalMovement={totalMovement:F1}px, timeExceeded={timeExceeded}, movementExceeded={movementExceeded}");

        // Начинаем drag если превышено время ИЛИ движение
        if (timeExceeded || movementExceeded)
        {
            Debug.Log("[DEBUG] OnMouseMove - STARTING DRAG (threshold exceeded)");
            
            _isDragging = true;
            _lastMousePosition = evt.mousePosition;
            _lastDragVelocity = 0;

            _scrollView.touchScrollBehavior = ScrollView.TouchScrollBehavior.Elastic;
            _viewport.CaptureMouse();
            evt.StopPropagation();
        }
    }

    private void OnMouseUp(MouseUpEvent evt)
    {
        Debug.Log($"[DEBUG] OnMouseUp called - button: {evt.button}, _isDragging: {_isDragging}");
        
        // Сбрасываем флаг нажатия (на случай если PointerUp не вызовется)
        _isPointerDown = false;
        
        if (evt.button != 0) return;

        if (_isDragging)
        {
            // Это был drag - обрабатываем инерцию
            Debug.Log("[DEBUG] OnMouseUp - Was dragging, processing inertia");
            
            _scrollView.touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped;
            _isDragging = false;
            _viewport.ReleaseMouse();
            evt.StopPropagation();

            _currentState = ScrollState.Inertia;

            // Проверяем границы сразу
            float currentScrollY = _scrollView.scrollOffset.y;

            if (currentScrollY < 0 || currentScrollY > MaxScrollY)
            {
                ApplyElasticity(currentScrollY);
            }
            else if (Mathf.Abs(_lastDragVelocity) > 1f)
            {
                _inertiaVelocity = _lastDragVelocity;
            }
            else
            {
                _currentState = ScrollState.Idle;
            }
        }
        else
        {
            // Это был короткий клик - создаём сообщение
            float pressDuration = Time.time - _dragStartTime;
            Debug.Log($"[DEBUG] OnMouseUp - Short click detected! duration={pressDuration:F2}s");
            Debug.Log("[DEBUG] OnMouseUp - Triggering NewMessageRequested");
            
            NewMessageRequested?.Invoke();
        }
    }

    private void RecalculateMaxScroll()
    {
        if (_viewport == null || _contentContainer == null) return;

        float contentHeight = _contentContainer.resolvedStyle.height;
        float viewportHeight = _viewport.resolvedStyle.height;

        MaxScrollY = Mathf.Max(0, contentHeight - viewportHeight);
    }

    private void ApplyElasticity(float currentScrollY)
    {
        _currentState = ScrollState.Elasticity;

        if (currentScrollY < 0)
        {
            _elasticVelocity = elasticityStrength;
            _elasticTarget = 0;
        }
        else
        {
            _elasticVelocity = -elasticityStrength;
            _elasticTarget = MaxScrollY;
        }
    }

    private void AnimateInertia()
    {
        float currentScrollY = _scrollView.scrollOffset.y;
        float newScrollY = currentScrollY + (_inertiaVelocity * Time.deltaTime);

        // Проверяем границы
        if (newScrollY < 0 || newScrollY > MaxScrollY)
        {
            ApplyElasticity(newScrollY);
            return;
        }

        // Замедляем инерцию
        _inertiaVelocity -= Mathf.Sign(_inertiaVelocity) * inertiaDrag * Time.deltaTime;

        // Останавливаем если скорость слишком маленькая
        if (Mathf.Abs(_inertiaVelocity) < 0.5f)
        {
            _currentState = ScrollState.Idle;
            newScrollY = currentScrollY;
        }

        _scrollView.scrollOffset = new Vector2(_scrollView.scrollOffset.x, newScrollY);
    }

    private void AnimateElasticity()
    {
        float currentScrollY = _scrollView.scrollOffset.y;
        float newScrollY = currentScrollY + (_elasticVelocity * Time.deltaTime);

        bool reachedTarget = false;

        if (_elasticTarget == 0 && newScrollY >= 0)
        {
            newScrollY = 0;
            reachedTarget = true;
        }
        else if (_elasticTarget == MaxScrollY && newScrollY <= MaxScrollY)
        {
            newScrollY = MaxScrollY;
            reachedTarget = true;
        }

        if (!reachedTarget)
        {
            _elasticVelocity -= Mathf.Sign(_elasticVelocity) * elasticityDrag * Time.deltaTime;

            if (Mathf.Abs(_elasticVelocity) < 0.5f)
            {
                newScrollY = _elasticTarget;
                reachedTarget = true;
            }
        }

        _scrollView.scrollOffset = new Vector2(_scrollView.scrollOffset.x, newScrollY);

        if (reachedTarget)
        {
            _currentState = ScrollState.Idle;
        }
    }

    private void LateUpdate()
    {
        if (_contentContainer != null)
        {
            RecalculateMaxScroll();
        }

        switch (_currentState)
        {
            case ScrollState.Inertia:
                AnimateInertia();
                break;
            case ScrollState.Elasticity:
                AnimateElasticity();
                break;
        }
    }

    private void OnDestroy()
    {
        if (_viewport != null)
        {
            _viewport.UnregisterCallback<MouseDownEvent>(OnMouseDown);
            _viewport.UnregisterCallback<MouseMoveEvent>(OnMouseMove);
            _viewport.UnregisterCallback<MouseUpEvent>(OnMouseUp);
            _viewport.UnregisterCallback<PointerDownEvent>(OnPointerDown);
            _viewport.UnregisterCallback<PointerUpEvent>(OnPointerUp);
        }
    }
}
