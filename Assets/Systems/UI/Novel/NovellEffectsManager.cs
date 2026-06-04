using CustomLogger;
using UnityEngine.UIElements;

namespace Systems.UI.Novel
{
    public class NovellEffectsManager
    {
        private readonly VisualElement _root;
        private readonly VisualElement _bottomBar;
        private readonly Button _hideBottomBarButton;
        private readonly Label _nameLabel;
        private bool _isBottomBarHidden = false;

        public NovellEffectsManager(VisualElement root, VisualElement bottomBar, Button hideBottomBarButton, Label nameLabel)
        {
            _root = root;
            _bottomBar = bottomBar;
            _hideBottomBarButton = hideBottomBarButton;
            _nameLabel = nameLabel;

            if (_hideBottomBarButton != null)
                _hideBottomBarButton.clicked += ToggleBottomBar;
        }

        public void SetBlur(bool enabled)
        {
            if (_root == null)
            {
                CUL.LogWarning("[SetBlur] NovellUIHandler (_root) не найден. Проверьте инициализацию UI.");
                return;
            }

            if (enabled)
            {
                _root.AddToClassList("NovellScreen-blured");
                CUL.SLog("[SetBlur] Блюр включён.");
            }
            else
            {
                _root.RemoveFromClassList("NovellScreen-blured");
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
            SetBlur(!_root.ClassListContains("NovellScreen-blured"));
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
            {
                _bottomBar.AddToClassList("NovellScreen-BottomBarSizesHidden");
            }
            else
            {
                _bottomBar.RemoveFromClassList("NovellScreen-BottomBarSizesHidden");
            }
        }
    }
}
