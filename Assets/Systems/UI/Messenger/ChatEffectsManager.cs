using CustomLogger;
using UnityEngine.UIElements;

namespace Systems.UI.Messenger
{
    /// <summary>
    /// Управляет визуальными эффектами чата: blur, анимации панелей.
    /// Аналог NovellEffectsManager. Защищает от самозаблюривания при открытии Phone-оверлея.
    /// </summary>
    public class ChatEffectsManager
    {
        private readonly VisualElement _root;
        private readonly VisualElement _bottomBar;
        private readonly Button _hideBottomBarButton;
        private bool _isBottomBarHidden = true;
        private bool _isOverlayActive = false;

        public ChatEffectsManager(VisualElement root, VisualElement bottomBar, Button hideBottomBarButton)
        {
            _root = root;
            _bottomBar = bottomBar;
            _hideBottomBarButton = hideBottomBarButton;

            if (_hideBottomBarButton != null)
                _hideBottomBarButton.clicked += ToggleBottomBar;
        }

        /// <summary>
        /// Устанавливает флаг активности оверлея. Используется для защиты от самозаблюривания.
        /// </summary>
        public void SetOverlayActive(bool active)
        {
            _isOverlayActive = active;
        }

        public void SetBlur(bool enabled)
        {
            if (_root == null)
            {
                CUL.LogWarning("[SetBlur] Chat root не найден. Проверьте инициализацию UI.");
                return;
            }

            // Защита от самозаблюривания: если открыт оверлей (Phone), не применяем blur
            if (enabled && _isOverlayActive)
            {
                CUL.SLog("[SetBlur] Blur проигнорирован: активен оверлей.");
                return;
            }

            if (enabled)
            {
                _root.AddToClassList("ChatUI-blured");
                CUL.SLog("[SetBlur] Блюр включён.");
            }
            else
            {
                _root.RemoveFromClassList("ChatUI-blured");
                CUL.SLog("[SetBlur] Блюр выключен.");
            }
        }

        public void ToggleBlur()
        {
            if (_root == null)
            {
                SetBlur(false);
                return;
            }
            SetBlur(!_root.ClassListContains("ChatUI-blured"));
        }

        public void Unregister()
        {
            if (_hideBottomBarButton != null)
                _hideBottomBarButton.clicked -= ToggleBottomBar;
        }

        private void ToggleBottomBar()
        {
            if (_bottomBar == null || _hideBottomBarButton == null) return;

            _isBottomBarHidden = !_isBottomBarHidden;

            if (_isBottomBarHidden)
                _bottomBar.AddToClassList("ChatUI-BottomBarSizesHidden");
            else
                _bottomBar.RemoveFromClassList("ChatUI-BottomBarSizesHidden");
        }
    }
}
