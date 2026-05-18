using CustomLogger;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI.MobilePhoneMessager.Components.Buttons
{
    /// <summary>
    /// Custom icon button element for Unity UI Toolkit.
    /// Упрощённая версия: не загружает UXML самостоятельно.
    /// Оставлен как UxmlElement для использования в UXML-инспекторе.
    /// </summary>
    [UxmlElement]
    public partial class IconButton : VisualElement
    {
        private VectorImage _normalIcon;
        private VectorImage _hoverIcon;
        private string _eventPayload;

        public IconButton()
        {
            RegisterCallback<MouseEnterEvent>(OnMouseEnter);
            RegisterCallback<MouseLeaveEvent>(OnMouseLeave);
            RegisterCallback<ClickEvent>(OnClick);
        }

        /// <summary>
        /// VectorImage для нормального состояния.
        /// Перетащите SVG файл в инспекторе Unity.
        /// </summary>
        [UxmlAttribute]
        public VectorImage NormalIcon
        {
            get => _normalIcon;
            set
            {
                _normalIcon = value;
                UpdateNormalImage();
            }
        }

        /// <summary>
        /// VectorImage для состояния hover.
        /// Перетащите SVG файл в инспекторе Unity.
        /// </summary>
        [UxmlAttribute]
        public VectorImage HoverIcon
        {
            get => _hoverIcon;
            set => _hoverIcon = value;
        }

        /// <summary>
        /// Payload события при клике на кнопку.
        /// </summary>
        [UxmlAttribute]
        public string EventPayload
        {
            get => _eventPayload ?? string.Empty;
            set => _eventPayload = value;
        }

        private void UpdateNormalImage()
        {
            if (_normalIcon != null)
                style.backgroundImage = new StyleBackground(_normalIcon);
        }

        private void OnMouseEnter(MouseEnterEvent evt)
        {
            if (_hoverIcon != null)
                style.backgroundImage = new StyleBackground(_hoverIcon);
        }

        private void OnMouseLeave(MouseLeaveEvent evt)
        {
            UpdateNormalImage();
        }

        private void OnClick(ClickEvent evt)
        {
            if (string.IsNullOrEmpty(_eventPayload))
            {
                CUL.LogWarning("Clicked but no EventPayload is set");
                return;
            }

            var buttonEvent = new IconButtonEvent
            {
                Payload = _eventPayload
            };

            SendEvent(buttonEvent);
        }
    }

    /// <summary>
    /// Custom event for icon button clicks.
    /// </summary>
    public class IconButtonEvent : EventBase<IconButtonEvent>
    {
        public string Payload { get; set; }

        public IconButtonEvent()
        {
            bubbles = true;
            tricklesDown = false;
        }
    }
}
