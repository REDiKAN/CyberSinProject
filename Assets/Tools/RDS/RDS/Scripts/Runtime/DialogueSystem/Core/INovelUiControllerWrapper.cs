using UnityEngine;
using Systems.UI.Novel;

namespace DialogueSystem.Core
{
    /// <summary>
    /// Абстракция над NovellUiController для инъекции зависимостей и модульного тестирования.
    /// </summary>
    public interface INovelUiControllerWrapper
    {
        void SetCharacterOffset(int slot, float offset);
        void MoveCharacterBy(int slot, float delta);
        bool IsControllerReady { get; }
    }

    /// <summary>
    /// Реализация по умолчанию, делегирующая вызовы глобальному контроллеру.
    /// </summary>
    public class DefaultNovelUiControllerWrapper : INovelUiControllerWrapper
    {
        public bool IsControllerReady => NovellUiController.Instance != null;

        public void SetCharacterOffset(int slot, float offset)
        {
            var controller = NovellUiController.Instance;
            if (controller == null)
            {
                Debug.LogWarning("[TranslateCharacterSprite] NovellUiController.Instance is null. Skipping SetCharacterOffset.");
                return;
            }

            controller.SetCharacterOffset(slot, (int)offset);
        }

        public void MoveCharacterBy(int slot, float delta)
        {
            var controller = NovellUiController.Instance;
            if (controller == null)
            {
                Debug.LogWarning("[TranslateCharacterSprite] NovellUiController.Instance is null. Skipping MoveCharacterBy.");
                return;
            }

            controller.SetCharacterOffset(slot, (int)delta);
        }
    }
}