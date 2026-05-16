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
        private bool _isBottomBarHidden = true;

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
                _root.AddToClassList("blured");
                CUL.SLog("[SetBlur] Блюр включён.");
            }
            else
            {
                _root.RemoveFromClassList("blured");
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
            SetBlur(!_root.ClassListContains("blured"));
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
                _bottomBar.AddToClassList("BottomBarSizesHidden");
                _hideBottomBarButton.AddToClassList("HideBottomBarButtonFlipped");
                if (_nameLabel != null) _nameLabel.AddToClassList("NameHidden");
            }
            else
            {
                _bottomBar.RemoveFromClassList("BottomBarSizesHidden");
                _hideBottomBarButton.RemoveFromClassList("HideBottomBarButtonFlipped");
                if (_nameLabel != null) _nameLabel.RemoveFromClassList("NameHidden");
            }
        }
    }
}
