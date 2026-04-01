// Assets/RDS/Scripts/Editor/DialogueGraph/Utilities/ResizeHandle.cs
using UnityEngine;
using UnityEngine.UIElements;

namespace DialogueSystem.Editor
{
    /// <summary>
    /// Компонент для изменения размера родительского VisualElement
    /// Размещается в левом нижнем углу окна
    /// </summary>
    public class ResizeHandle : VisualElement
    {
        private VisualElement _targetElement;
        private VisualElement _eventTarget;
        private bool _isDragging = false;
        private Vector2 _startPosition;
        private Vector2 _startSize;

        // Минимальные размеры окна
        private const float MIN_WIDTH = 400f;
        private const float MIN_HEIGHT = 300f;

        // Максимальные размеры окна
        private const float MAX_WIDTH = 3000f;
        private const float MAX_HEIGHT = 2250f;

        // Размер зоны захвата
        private const float HANDLE_SIZE = 20f;

        public ResizeHandle(VisualElement targetElement)
        {
            _targetElement = targetElement;
            _eventTarget = targetElement;
            InitializeHandle();
            RegisterCallbacks();
        }

        private void InitializeHandle()
        {
            style.position = Position.Absolute;
            style.bottom = 0;
            style.left = 0;
            style.width = HANDLE_SIZE;
            style.height = HANDLE_SIZE;

            style.backgroundImage = new StyleBackground(
                CreateResizeHandleTexture()
            );

            style.opacity = 0.6f;

            RegisterCallback<MouseEnterEvent>(OnMouseEnter);
            RegisterCallback<MouseLeaveEvent>(OnMouseLeave);
        }

        private void OnMouseEnter(MouseEnterEvent evt)
        {
            if (!_isDragging)
            {
                style.opacity = 1f;
                style.scale = new StyleScale(new Vector3(1.1f, 1.1f, 1f));
            }
        }

        private void OnMouseLeave(MouseLeaveEvent evt)
        {
            if (!_isDragging)
            {
                style.opacity = 0.6f;
                style.scale = new StyleScale(new Vector3(1f, 1f, 1f));
            }
        }

        private Texture2D CreateResizeHandleTexture()
        {
            var texture = new Texture2D(16, 16);
            Color[] pixels = new Color[256];

            for (int i = 0; i < 256; i++)
            {
                int x = i % 16;
                int y = i / 16;

                if ((x + y) % 4 == 0)
                {
                    pixels[i] = new Color(0.7f, 0.7f, 0.7f, 0.8f);
                }
                else
                {
                    pixels[i] = new Color(0, 0, 0, 0);
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();

            return texture;
        }

        private void RegisterCallbacks()
        {
            RegisterCallback<MouseDownEvent>(OnMouseDown, TrickleDown.TrickleDown);

            _eventTarget.RegisterCallback<MouseMoveEvent>(OnMouseMove, TrickleDown.TrickleDown);
            _eventTarget.RegisterCallback<MouseUpEvent>(OnMouseUp, TrickleDown.TrickleDown);
            _eventTarget.RegisterCallback<MouseLeaveEvent>(OnEventTargetLeave, TrickleDown.TrickleDown);
        }

        private void OnMouseDown(MouseDownEvent evt)
        {
            if (evt.button != 0) return;

            _isDragging = true;
            _startPosition = evt.mousePosition;
            _startSize = new Vector2(_targetElement.resolvedStyle.width, _targetElement.resolvedStyle.height);

            _eventTarget.CaptureMouse();

            style.opacity = 1f;
            style.scale = new StyleScale(new Vector3(1.1f, 1.1f, 1f));

            evt.StopPropagation();
        }

        private void OnMouseMove(MouseMoveEvent evt)
        {
            if (!_isDragging) return;

            Vector2 delta = evt.mousePosition - _startPosition;

            float newWidth = Mathf.Clamp(_startSize.x - delta.x, MIN_WIDTH, MAX_WIDTH);


            float newHeight = Mathf.Clamp(_startSize.y + delta.y, MIN_HEIGHT, MAX_HEIGHT);

            _targetElement.style.width = newWidth;
            _targetElement.style.height = newHeight;

            evt.StopPropagation();
        }

        private void OnMouseUp(MouseUpEvent evt)
        {
            if (evt.button != 0) return;

            EndDrag();
            evt.StopPropagation();
        }

        private void OnEventTargetLeave(MouseLeaveEvent evt)
        {
            // Не завершаем drag, пока кнопка не отпущена
        }

        private void EndDrag()
        {
            if (!_isDragging) return;

            _isDragging = false;

            if (_eventTarget.HasMouseCapture())
            {
                _eventTarget.ReleaseMouse();
            }

            style.opacity = 0.6f;
            style.scale = new StyleScale(new Vector3(1f, 1f, 1f));
        }

        public void Cleanup()
        {
            if (_isDragging && _eventTarget.HasMouseCapture())
            {
                _eventTarget.ReleaseMouse();
            }

            _eventTarget.UnregisterCallback<MouseMoveEvent>(OnMouseMove, TrickleDown.TrickleDown);
            _eventTarget.UnregisterCallback<MouseUpEvent>(OnMouseUp, TrickleDown.TrickleDown);
            _eventTarget.UnregisterCallback<MouseLeaveEvent>(OnEventTargetLeave, TrickleDown.TrickleDown);

            UnregisterCallback<MouseDownEvent>(OnMouseDown, TrickleDown.TrickleDown);
            UnregisterCallback<MouseEnterEvent>(OnMouseEnter);
            UnregisterCallback<MouseLeaveEvent>(OnMouseLeave);
        }
    }
}