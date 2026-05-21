using UnityEngine;
using UnityEngine.UIElements;

namespace Systems.UI.Core
{
    public abstract class BaseScreenController : MonoBehaviour
    {
        [Header("Screen Settings")]
        [Tooltip("К какому экрану привязан этот контроллер")]
        [SerializeField] protected DialogueSystem.Editor.UI.GameScreen _screenType;

        protected UIManager _uiManager;
        protected VisualElement _rootElement;

        /// <summary>
        /// Вызывается из GameDirector после инициализации UIManager.
        /// </summary>
        public virtual void Initialize(UIManager uiManager)
        {
            _uiManager = uiManager;
            _rootElement = _uiManager.GetScreenElement(_screenType);

            if (_rootElement != null)
            {
                BindUI();
            }
            else
            {
                CustomLogger.CUL.LogError($"[{GetType().Name}] Root element для {_screenType} не найден!");
            }
        }

        protected abstract void BindUI();
        protected abstract void UnbindUI();

        protected virtual void OnDestroy()
        {
            if (_rootElement != null)
            {
                UnbindUI();
            }
        }
    }
}