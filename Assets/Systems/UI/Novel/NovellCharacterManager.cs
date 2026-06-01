using System;
using System.Collections;
using System.Collections.Generic;
using CustomLogger;
using UnityEngine;
using UnityEngine.UIElements;

namespace Systems.UI.Novel
{
    public class NovellCharacterManager
    {
        public event Action<int, Sprite> OnCharacterSpriteChanged;
        public event Action<int> OnCharacterHidden;

        private readonly VisualElement[] _characterSlots;
        private readonly VisualElement _soloSlot;
        private readonly VisualElement[] _slotContainers;
        private readonly VisualElement _soloSlotContainer;
        private readonly bool[] _characterActive;
        private readonly Sprite[] _characterSprites;
        private readonly Coroutine[] _fadeCoroutines;
        private readonly MonoBehaviour _coroutineRunner;
        private readonly int _characterSlotsCount;
        private readonly float[] _characterOffsets;
        private float _soloOffset;
        private const float FADE_DURATION_SEC = 0.4f;
        private const float MOVE_DURATION_SEC = 0.35f;

        private Coroutine _soloFadeCoroutine;
        private Coroutine _soloMoveCoroutine;
        private readonly Coroutine[] _moveCoroutines;
        private bool _soloSlotActive;
        private Sprite _soloSlotSprite;
        private readonly Dictionary<int, string> _slotCharacterMap = new Dictionary<int, string>();


        public NovellCharacterManager(MonoBehaviour coroutineRunner, VisualElement[] characterSlots, VisualElement soloSlot)
        {
            _coroutineRunner = coroutineRunner;
            _characterSlots = characterSlots;
            _soloSlot = soloSlot;
            _characterSlotsCount = characterSlots.Length;
            _characterActive = new bool[_characterSlotsCount];
            _characterSprites = new Sprite[_characterSlotsCount];
            _fadeCoroutines = new Coroutine[_characterSlotsCount];
            _slotContainers = new VisualElement[_characterSlotsCount];
            for (int i = 0; i < _characterSlotsCount; i++)
            {
                _slotContainers[i] = characterSlots[i]?.parent;
            }
            _soloSlotContainer = soloSlot?.parent;
            _characterOffsets = new float[_characterSlotsCount];
            _moveCoroutines = new Coroutine[_characterSlotsCount];
        }

        public void SetCharacterInSlot(int slotIndex, string characterId)
        {
            if (slotIndex == -1)
                _slotCharacterMap[-1] = characterId;
            else
            {
                _slotCharacterMap[slotIndex] = characterId;
                _slotCharacterMap.Remove(-1);
            }
        }

        public void SetSoloSprite(Sprite sprite, bool flipped = false, bool instant = false, float heightScale = 1f)
        {
            if (_soloSlot == null) return;

            if (_soloFadeCoroutine != null)
            {
                _coroutineRunner.StopCoroutine(_soloFadeCoroutine);
                _soloFadeCoroutine = null;
            }

            bool isNewCharacter = _soloSlotSprite == null;

            for (int i = 0; i < _characterSlotsCount; i++)
            {
                if (_characterSlots[i] != null)
                    _characterSlots[i].style.display = DisplayStyle.None;
            }

            _soloSlot.style.display = DisplayStyle.Flex;
            _soloSlot.style.backgroundImage = Background.FromSprite(sprite);
            _soloSlotSprite = sprite;
            ApplyFlip(_soloSlot, flipped);

            _soloSlot.RemoveFromClassList("NovellScreen-CharInactive");
            _soloSlot.AddToClassList("NovellScreen-CharActive");
            _soloSlotActive = true;

            if (instant || !isNewCharacter)
            {
                _soloSlot.RemoveFromClassList("NovellScreen-imageTransitionAnimation");
                _soloSlot.RemoveFromClassList("NovellScreen-CharHidden");
            }
            else
            {
                _soloFadeCoroutine = _coroutineRunner.StartCoroutine(FadeInRoutine(_soloSlot));
            }

            OnCharacterSpriteChanged?.Invoke(-1, sprite);
            SetCharacterScale(-1, heightScale);
        }

        public void ClearSoloSlot(bool instant = false)
        {
            if (_soloSlot == null || _soloSlotSprite == null) return;

            if (_soloFadeCoroutine != null)
            {
                _coroutineRunner.StopCoroutine(_soloFadeCoroutine);
                _soloFadeCoroutine = null;
            }

            _soloSlotSprite = null;
            _soloSlotActive = false;

            if (instant)
            {
                ExecuteClearSoloSlot();
            }
            else
            {
                _soloFadeCoroutine = _coroutineRunner.StartCoroutine(FadeOutRoutine(_soloSlot, ExecuteClearSoloSlot));
            }

            OnCharacterHidden?.Invoke(-1);
        }

        private void ExecuteClearSoloSlot()
        {
            if (_soloSlot == null) return;

            _soloSlot.style.backgroundImage = StyleKeyword.Null;
            _soloSlot.RemoveFromClassList("NovellScreen-CharActive");
            _soloSlot.RemoveFromClassList("NovellScreen-CharInactive");
            _soloSlot.RemoveFromClassList("NovellScreen-CharHidden");
            _soloSlot.RemoveFromClassList("NovellScreen-imageTransitionAnimation");
            
            if (_soloSlotContainer != null)
                _soloSlotContainer.style.paddingTop = 0;

            for (int i = 0; i < _characterSlotsCount; i++)
                if (_characterSlots[i] != null)
                    _characterSlots[i].style.display = DisplayStyle.Flex;
            
            _soloOffset = 0f;
            _soloSlot.style.translate = new Translate(0, 0, 0);
        }

        public void SetCharacterSprite(int slotIndex, Sprite sprite, int horizontalOffset = 0, bool flipped = false, bool instant = false, float heightScale = 1f)
        {
            if (!IsValidSlot(slotIndex)) return;
            var slot = _characterSlots[slotIndex];
            if (slot == null) return;

            if (_fadeCoroutines[slotIndex] != null)
            {
                _coroutineRunner.StopCoroutine(_fadeCoroutines[slotIndex]);
                _fadeCoroutines[slotIndex] = null;
            }

            bool isNewCharacter = _characterSprites[slotIndex] == null;

            slot.style.display = DisplayStyle.Flex;
            slot.style.backgroundImage = Background.FromSprite(sprite);
            _characterSprites[slotIndex] = sprite;

            slot.RemoveFromClassList("NovellScreen-CharInactive");
            slot.AddToClassList("NovellScreen-CharActive");
            ApplyFlip(slot, flipped);
            _characterActive[slotIndex] = true;

            if (instant || !isNewCharacter)
            {
                slot.RemoveFromClassList("NovellScreen-imageTransitionAnimation");
                slot.RemoveFromClassList("NovellScreen-CharHidden");
            }
            else
            {
                _fadeCoroutines[slotIndex] = _coroutineRunner.StartCoroutine(FadeInRoutine(slot));
            }

            OnCharacterSpriteChanged?.Invoke(slotIndex, sprite);
            SetCharacterScale(slotIndex, heightScale);
        }

        public void ClearCharacterSlot(int slotIndex, bool instant = false)
        {
            if (_characterSlots == null || !IsValidSlot(slotIndex)) return;
            var slot = _characterSlots[slotIndex];
            if (slot == null) return;

            if (_fadeCoroutines[slotIndex] != null)
            {
                _coroutineRunner.StopCoroutine(_fadeCoroutines[slotIndex]);
                _fadeCoroutines[slotIndex] = null;
            }

            if (_characterSprites != null) _characterSprites[slotIndex] = null;
            if (_characterActive != null) _characterActive[slotIndex] = false;

            if (instant)
            {
                ExecuteClearSlot(slotIndex);
            }
            else
            {
                _fadeCoroutines[slotIndex] = _coroutineRunner.StartCoroutine(FadeOutRoutine(slot, () => ExecuteClearSlot(slotIndex)));
            }

            OnCharacterHidden?.Invoke(slotIndex);
        }

        public void ActivateSlot(int slotIndex)
        {
            if (!IsValidSlot(slotIndex) || _characterSlots[slotIndex] == null) return;
            var slot = _characterSlots[slotIndex];

            slot.AddToClassList("NovellScreen-imageTransitionAnimation");
            slot.RemoveFromClassList("NovellScreen-CharInactive");
            slot.AddToClassList("NovellScreen-CharActive");

            _characterActive[slotIndex] = true;
        }

        public void DeactivateSlot(int slotIndex)
        {
            if (!IsValidSlot(slotIndex) || _characterSlots[slotIndex] == null) return;
            var slot = _characterSlots[slotIndex];

            slot.AddToClassList("NovellScreen-imageTransitionAnimation");
            slot.RemoveFromClassList("NovellScreen-CharActive");
            slot.AddToClassList("NovellScreen-CharInactive");
        }

        public void FocusOnCharacter(int activeSlotIndex)
        {
            if (activeSlotIndex == -1) return;

            if (!IsValidSlot(activeSlotIndex))
            {
                CUL.LogWarning($" Неверный индекс слота для фокуса: {activeSlotIndex}");
                return;
            }

            if (_soloSlotActive)
            {
                CUL.LogWarning(" FocusOnCharacter проигнорирован: активен соло-слот.");
                return;
            }

            for (int i = 0; i < _characterSlotsCount; i++)
            {
                if (i == activeSlotIndex)
                    ActivateSlot(i);
                else if (_characterSprites[i])
                    DeactivateSlot(i);
            }
        }

        public void ActivateAllCharacters()
        {
            if (_soloSlotActive) return;

            for (int i = 0; i < _characterSlotsCount; i++)
            {
                if (_characterSprites[i] != null)
                    ActivateSlot(i);
            }
        }

        public void ClearAllCharacters()
        {
            ClearSoloSlot();
            for (int i = 0; i < _characterSlotsCount; i++) ClearCharacterSlot(i);
            _slotCharacterMap.Clear();
        }

        public bool HasCharacter(int slotIndex)
        {
            if (!IsValidSlot(slotIndex)) return false;
            return _characterSprites[slotIndex] != null;
        }

        public void SetCharacterOffset(int slotIndex, float offset)
        {
            offset = Mathf.Clamp(offset, -1f, 1f);

            if (slotIndex == -1)
            {
                if (_soloSlot == null) return;
                StartMove(-1, _soloSlot, _soloSlotContainer, _soloOffset, offset);
            }
            else
            {
                if (!IsValidSlot(slotIndex) || _characterSlots[slotIndex] == null) return;
                if (_characterSprites[slotIndex] == null) return; // пустой слот не двигаем
                StartMove(slotIndex, _characterSlots[slotIndex], _slotContainers[slotIndex], _characterOffsets[slotIndex], offset);
            }
        }


        public void MoveCharacterBy(int slotIndex, float delta)
        {
            float current = (slotIndex == -1) ? _soloOffset : 
                (IsValidSlot(slotIndex) ? _characterOffsets[slotIndex] : 0f);
            SetCharacterOffset(slotIndex, current + delta);
        }

        public void ResetCharacterOffset(int slotIndex)
        {
            SetCharacterOffset(slotIndex, 0f);
        }

        public void SetCharacterFlip(int slotIndex, bool flipped)
        {
            if (!IsValidSlot(slotIndex) || _characterSlots[slotIndex] == null) return;
            ApplyFlip(_characterSlots[slotIndex], flipped);
        }

        public int GetSlotIndexByCharacterGuid(string characterGuid)
        {
            if (string.IsNullOrEmpty(characterGuid)) return -1;

            foreach (var kvp in _slotCharacterMap)
            {
                if (kvp.Value == characterGuid)
                    return kvp.Key;
            }
            return -1;
        }
        
        public void SetCharacterScale(int slotIndex, float scale)
        {
            VisualElement container = null;
            if (slotIndex == -1)
                container = _soloSlotContainer;
            else if (IsValidSlot(slotIndex))
                container = _slotContainers[slotIndex];

            if (container == null) return;

            float clamped = Mathf.Clamp01(scale);   // 1 = полный рост, 0 = полностью сжат
            float cut = 1f - clamped;                 // насколько убираем сверху

            void Apply()
            {
                float h = container.resolvedStyle.height;
                if (h > 0)
                {
                    container.style.paddingTop = new Length(h * cut, LengthUnit.Pixel);
                }
                else
                {
                    // Layout ещё не рассчитан — отложим на кадр
                    container.schedule.Execute(_ => Apply()).StartingIn(16);
                }
            }

            Apply();
        }

        public void ResetCharacterScale(int slotIndex)
        {
            VisualElement container = null;
            if (slotIndex == -1)
                container = _soloSlotContainer;
            else if (IsValidSlot(slotIndex))
                container = _slotContainers[slotIndex];

            if (container != null)
                container.style.paddingTop = 0;
        }

        public bool IsSoloSlotActive => _soloSlotActive;
        public Sprite GetSoloSlotSprite => _soloSlotSprite;

        private void ExecuteClearSlot(int slotIndex)
        {
            var slot = _characterSlots[slotIndex];
            if (slot == null) return;

            slot.style.backgroundImage = StyleKeyword.Null;
            slot.RemoveFromClassList("NovellScreen-CharActive");
            slot.RemoveFromClassList("NovellScreen-CharInactive");
            slot.RemoveFromClassList("NovellScreen-CharFlipped");
            slot.RemoveFromClassList("NovellScreen-CharHidden");
            slot.RemoveFromClassList("NovellScreen-imageTransitionAnimation");
            
            
            if (_slotContainers[slotIndex] != null)
                _slotContainers[slotIndex].style.paddingTop = 0;
            
            _characterOffsets[slotIndex] = 0f;
            slot.style.translate = new Translate(0, 0, 0);
        }

        private IEnumerator FadeInRoutine(VisualElement slot)
        {
            slot.RemoveFromClassList("NovellScreen-imageTransitionAnimation");
            slot.AddToClassList("NovellScreen-CharHidden");
            yield return null;
            slot.AddToClassList("NovellScreen-imageTransitionAnimation");
            slot.RemoveFromClassList("NovellScreen-CharHidden");
            yield return new WaitForSeconds(FADE_DURATION_SEC);
        }

        private IEnumerator FadeOutRoutine(VisualElement slot, Action onComplete)
        {
            slot.AddToClassList("NovellScreen-imageTransitionAnimation");
            slot.AddToClassList("NovellScreen-CharHidden");
            yield return new WaitForSeconds(FADE_DURATION_SEC);
            onComplete?.Invoke();
        }

        private void ApplyFlip(VisualElement slot, bool flipped)
        {
            if (flipped) slot.AddToClassList("NovellScreen-CharFlipped");
            else slot.RemoveFromClassList("NovellScreen-CharFlipped");
        }
        
        private void StartMove(int slotIndex, VisualElement element, VisualElement container, float fromOffset, float toOffset)
        {
            // Прерываем текущую анимацию этого слота
            if (slotIndex == -1)
            {
                if (_soloMoveCoroutine != null)
                {
                    _coroutineRunner.StopCoroutine(_soloMoveCoroutine);
                    _soloMoveCoroutine = null;
                }
                _soloMoveCoroutine = _coroutineRunner.StartCoroutine(MoveRoutine(element, container, slotIndex, fromOffset, toOffset));
            }
            else
            {
                if (_moveCoroutines[slotIndex] != null)
                {
                    _coroutineRunner.StopCoroutine(_moveCoroutines[slotIndex]);
                    _moveCoroutines[slotIndex] = null;
                }
                _moveCoroutines[slotIndex] = _coroutineRunner.StartCoroutine(MoveRoutine(element, container, slotIndex, fromOffset, toOffset));
            }
        }

        private IEnumerator MoveRoutine(VisualElement element, VisualElement container, int slotIndex, float startOffset, float targetOffset)
        {
            float elapsed = 0f;

            while (elapsed < MOVE_DURATION_SEC)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / MOVE_DURATION_SEC);
                t = t * t * (3f - 2f * t); // Smoothstep — естественное замедление в начале и конце

                float currentOffset = Mathf.Lerp(startOffset, targetOffset, t);
                ApplyTranslate(element, container, currentOffset);
                yield return null;
            }

            ApplyTranslate(element, container, targetOffset);

            if (slotIndex == -1)
                _soloOffset = targetOffset;
            else
                _characterOffsets[slotIndex] = targetOffset;

            // Чистим ссылку на корутину
            if (slotIndex == -1)
                _soloMoveCoroutine = null;
            else
                _moveCoroutines[slotIndex] = null;
        }

        private void ApplyTranslate(VisualElement element, VisualElement container, float normalizedOffset)
        {
            float containerWidth = container?.resolvedStyle.width ?? 0f;

            if (containerWidth > 0f)
            {
                float pixelOffset = containerWidth * 0.5f * normalizedOffset;
                element.style.translate = new Translate(new Length(pixelOffset, LengthUnit.Pixel), 0, 0);
            }
            else
            {
                // Layout ещё не рассчитан — fallback на % от ширины элемента + пересчёт через кадр
                element.style.translate = new Translate(new Length(normalizedOffset * 50f, LengthUnit.Percent), 0, 0);
                container?.schedule.Execute(_ =>
                {
                    float w = container.resolvedStyle.width;
                    if (w > 0f)
                    {
                        float pixelOffset = w * 0.5f * normalizedOffset;
                        element.style.translate = new Translate(new Length(pixelOffset, LengthUnit.Pixel), 0, 0);
                    }
                }).StartingIn(16);
            }
        }

        private bool IsValidSlot(int slotIndex) => slotIndex >= 0 && slotIndex < _characterSlotsCount;
    }
}
