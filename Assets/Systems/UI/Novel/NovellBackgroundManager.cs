using System;
using System.Collections;
using CustomLogger;
using UnityEngine;
using UnityEngine.UIElements;

namespace Systems.UI.Novel
{
    public class NovellBackgroundManager
    {
        public event Action<Sprite> OnBackgroundChanged;

        private readonly Image _backgroundImage;
        private readonly VisualElement _bgOverlay;
        private readonly VisualElement _backgroundOverlay;
        private readonly MonoBehaviour _coroutineRunner;

        public NovellBackgroundManager(MonoBehaviour coroutineRunner, Image backgroundImage, VisualElement bgOverlay, VisualElement backgroundOverlay)
        {
            _coroutineRunner = coroutineRunner;
            _backgroundImage = backgroundImage;
            _bgOverlay = bgOverlay;
            _backgroundOverlay = backgroundOverlay;
        }

        public void SetBgOverlaySprite(Sprite sprite)
        {
            if (_bgOverlay == null)
            {
                CUL.LogError("[SetBgOverlay] BGOverlay не найден в UXML. Проверьте name=\"BGOverlay\".");
                return;
            }

            if (sprite == null)
                _bgOverlay.style.backgroundImage = StyleKeyword.Null;
            else
            {
                _bgOverlay.style.backgroundImage = new StyleBackground(sprite);
                _bgOverlay.MarkDirtyRepaint();
                CUL.SLog($"[SetBgOverlay] Фон установлен: {sprite.name}");
            }
        }

        public void ClearBgOverlay()
        {
            if (_bgOverlay == null)
            {
                CUL.LogWarning(" Ссылка на BGOverlay отсутствует.");
                return;
            }
            _bgOverlay.style.backgroundImage = StyleKeyword.Null;
        }

        public void SetBackground(Sprite backgroundSprite)
        {
            _coroutineRunner.StartCoroutine(SetBackgroundRoutine(backgroundSprite));
        }

        public void ClearBackground() => SetBackground(null);

        private IEnumerator SetBackgroundRoutine(Sprite backgroundSprite)
        {
            yield return FadeOverlayIn();

            if (_backgroundImage != null && backgroundSprite != null)
            {
                _backgroundImage.sprite = backgroundSprite;
                OnBackgroundChanged?.Invoke(backgroundSprite);
            }
            else if (_backgroundImage != null)
            {
                _backgroundImage.sprite = null;
            }

            yield return null;
            yield return FadeOverlayOut();
        }

        private IEnumerator FadeOverlayIn()
        {
            if (_backgroundOverlay == null) yield break;
            _backgroundOverlay.RemoveFromClassList("NovellScreen-BackscreenBackgroundOff");
            _backgroundOverlay.AddToClassList("NovellScreen-BackscreenBackgroundOn");
            yield return new WaitForSeconds(0.5f);
        }

        private IEnumerator FadeOverlayOut()
        {
            if (_backgroundOverlay == null) yield break;
            _backgroundOverlay.RemoveFromClassList("NovellScreen-BackscreenBackgroundOn");
            _backgroundOverlay.AddToClassList("NovellScreen-BackscreenBackgroundOff");
            yield return new WaitForSeconds(0.5f);
        }
    }
}
