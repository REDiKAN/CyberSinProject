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
    private bool _isPointerDown;
    private Vector2 _lastMousePosition;
    private float _lastDragVelocity;
    private Vector2 _dragStartPosition;
    private float _dragStartTime;
    private bool _isClickOnImage;
    private VisualElement _clickedImageElement;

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

    private bool IsScrollerElement(VisualElement element)
    {
        if (element == null) return false;

        var current = element;
        while (current != null)
        {
            if (current == _verticalScroller)
                return true;
            current = current.parent;
        }

        return element.ClassListContains("unity-scroller") ||
               element.ClassListContains("unity-scroller__track") ||
               element.ClassListContains("unity-scroller__thumb");
    }

    private void OnPointerDown(PointerDownEvent evt)
    {
        _isPointerDown = true;

        if (evt.button != 0) return;

        var targetElement = evt.target as VisualElement;
        bool isImage = IsImageElement(targetElement);

        if (isImage)
        {
            _isClickOnImage = true;
            _clickedImageElement = targetElement;
            _dragStartPosition = evt.localPosition;
            _dragStartTime = Time.time;
        }
        else
        {
            _isClickOnImage = false;
            _clickedImageElement = null;
        }
    }

    private void OnMouseDown(MouseDownEvent evt)
    {
        if (evt.button != 0) return;

        if (IsScrollerElement(evt.target as VisualElement))
        {
            return;
        }

        if (_isClickOnImage)
        {
            return;
        }

        _currentState = ScrollState.Idle;
        _inertiaVelocity = 0;
        _elasticVelocity = 0;

        _isDragging = false;
        _lastMousePosition = evt.mousePosition;
        _dragStartPosition = evt.mousePosition;
        _dragStartTime = Time.time;
        _lastDragVelocity = 0;
    }

    private void OnPointerUp(PointerUpEvent evt)
    {
        _isPointerDown = false;

        if (_isClickOnImage && _clickedImageElement != null)
        {
            float pressDuration = Time.time - _dragStartTime;
            float movementDistance = Vector2.Distance(_dragStartPosition, evt.localPosition);

            bool isShortClick = pressDuration < shortClickTimeThreshold &&
                                movementDistance < clickMovementThreshold;

            if (isShortClick)
            {
                ImageZoomRequested?.Invoke(_clickedImageElement);
            }

            _isClickOnImage = false;
            _clickedImageElement = null;
        }
    }

    private void OnMouseMove(MouseMoveEvent evt)
    {
        if (!_isPointerDown)
        {
            return;
        }

        if (_isDragging && _viewport.HasMouseCapture())
        {
            float deltaY = evt.mousePosition.y - _lastMousePosition.y;
            _lastMousePosition = evt.mousePosition;

            if (Mathf.Abs(deltaY) < 0.1f) return;

            _lastDragVelocity = deltaY * scrollSpeed;
            float newScrollY = _scrollView.scrollOffset.y + _lastDragVelocity;
            _scrollView.scrollOffset = new Vector2(_scrollView.scrollOffset.x, newScrollY);

            evt.StopPropagation();
            return;
        }

        float pressDuration = Time.time - _dragStartTime;
        float totalMovement = Vector2.Distance(_dragStartPosition, evt.mousePosition);

        if (pressDuration >= 1.0f && totalMovement >= clickMovementThreshold)
        {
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
        _isPointerDown = false;

        if (evt.button != 0) return;

        if (_isDragging)
        {
            _scrollView.touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped;
            _isDragging = false;
            _viewport.ReleaseMouse();
            evt.StopPropagation();

            _currentState = ScrollState.Inertia;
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

        if (newScrollY < 0 || newScrollY > MaxScrollY)
        {
            ApplyElasticity(newScrollY);
            return;
        }

        _inertiaVelocity -= Mathf.Sign(_inertiaVelocity) * inertiaDrag * Time.deltaTime;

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