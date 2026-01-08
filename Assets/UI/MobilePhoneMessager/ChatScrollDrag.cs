using UnityEngine;
using UnityEngine.UIElements;

[RequireComponent(typeof(UIDocument))]
public class ChatScrollDrag : MonoBehaviour
{
    private const string ScrollViewName = "ChatMessagesSrollView";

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

    private ScrollView _scrollView;
    private VisualElement _viewport;
    private VisualElement _contentContainer;
    private VisualElement _verticalScroller;

    private bool _isDragging;
    private Vector2 _lastMousePosition;
    private float _lastDragVelocity;

    // Состояния: Idle -> Dragging -> Inertia -> Elasticity -> Idle
    private enum ScrollState { Idle, Dragging, Inertia, Elasticity }
    private ScrollState _currentState = ScrollState.Idle;

    private float _inertiaVelocity;
    private float _elasticVelocity;
    private float _elasticTarget;

    private float MaxScrollY { get; set; }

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
        
        // Отключаем встроенную инерцию ScrollView
        _scrollView.scrollDecelerationRate = 0f;
        _scrollView.elasticAnimationIntervalMs = 0;

        _viewport.RegisterCallback<MouseDownEvent>(OnMouseDown);
        _viewport.RegisterCallback<MouseMoveEvent>(OnMouseMove);
        _viewport.RegisterCallback<MouseUpEvent>(OnMouseUp);

        RecalculateMaxScroll();

        Debug.Log($"[ChatScrollDrag] Drag-прокрутка активирована для {ScrollViewName}");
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

    private void RecalculateMaxScroll()
    {
        if (_viewport == null || _contentContainer == null) return;

        float contentHeight = _contentContainer.resolvedStyle.height;
        float viewportHeight = _viewport.resolvedStyle.height;

        MaxScrollY = Mathf.Max(0, contentHeight - viewportHeight);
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

    private void OnMouseDown(MouseDownEvent evt)
    {
        if (evt.button != 0) return;

        // Игнорируем если клик на скроллбаре
        if (IsScrollerElement(evt.target as VisualElement))
            return;

        // Останавливаем любые анимации
        _currentState = ScrollState.Dragging;
        _inertiaVelocity = 0;
        _elasticVelocity = 0;

        _isDragging = true;
        _lastMousePosition = evt.mousePosition;
        _lastDragVelocity = 0;
        
        _scrollView.touchScrollBehavior = ScrollView.TouchScrollBehavior.Elastic;
        _viewport.CaptureMouse();
        evt.StopPropagation();
    }

    private void OnMouseMove(MouseMoveEvent evt)
    {
        if (!_isDragging || !_viewport.HasMouseCapture()) return;

        float deltaY =evt.mousePosition.y - _lastMousePosition.y;
        _lastMousePosition = evt.mousePosition;

        if (Mathf.Abs(deltaY) < 0.1f) return;

        // Запоминаем скорость для инерции
        _lastDragVelocity = deltaY * scrollSpeed;

        // Применяем прокрутку
        float newScrollY = _scrollView.scrollOffset.y + _lastDragVelocity;
        _scrollView.scrollOffset = new Vector2(_scrollView.scrollOffset.x, newScrollY);

        evt.StopPropagation();
    }

    private void OnMouseUp(MouseUpEvent evt)
    {
        if (evt.button != 0) return;

        if (_isDragging)
        {
            _scrollView.touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped;
            _isDragging = false;
            _viewport.ReleaseMouse();
            evt.StopPropagation();

            _currentState = ScrollState.Inertia;

            // Проверяем границы сразу
            float currentScrollY = _scrollView.scrollOffset.y;

            if (currentScrollY < 0 || currentScrollY > MaxScrollY)
            {
                // Сразу переходим к эластичности
                ApplyElasticity(currentScrollY);
            }
            else if (Mathf.Abs(_lastDragVelocity) > 1f)
            {
                // Запускаем инерцию
                _inertiaVelocity = _lastDragVelocity;
            }
            else
            {
                _currentState = ScrollState.Idle;
            }
        }
    }

    private void AnimateInertia()
    {
        float currentScrollY = _scrollView.scrollOffset.y;
        float newScrollY = currentScrollY + (_inertiaVelocity * Time.deltaTime);

        // Проверяем границы
        if (newScrollY < 0 || newScrollY > MaxScrollY)
        {
            // Переходим к эластичности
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

    private void OnDestroy()
    {
        if (_viewport != null)
        {
            _viewport.UnregisterCallback<MouseDownEvent>(OnMouseDown);
            _viewport.UnregisterCallback<MouseMoveEvent>(OnMouseMove);
            _viewport.UnregisterCallback<MouseUpEvent>(OnMouseUp);
        }
    }
}
