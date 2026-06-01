using System;
using System.Collections;
using CustomLogger;
using UnityEngine;
using UnityEngine.UIElements;

namespace Systems.UI.Novel
{
    public class NovellTextManager
    {
        public event Action OnTextStarted;
        public event Action OnTextFinished;

        private readonly Label _nameLabel;
        private readonly Label _textLabel;
        private readonly float _typingSpeed;
        private readonly float _startDelay;
        private readonly MonoBehaviour _coroutineRunner;

        private Coroutine _typingCoroutine;
        private bool _isSkipping;

        public NovellTextManager(MonoBehaviour coroutineRunner, Label nameLabel, Label textLabel, float typingSpeed, float startDelay)
        {
            _coroutineRunner = coroutineRunner;
            _nameLabel = nameLabel;
            _textLabel = textLabel;
            _typingSpeed = typingSpeed;
            _startDelay = startDelay;
        }

        public void Say(string text, string speakerName, Color nameColor)
        {
            if (nameColor == default && nameColor != Color.black)
                nameColor = Color.white;

            SetSpeakerName(speakerName, nameColor);

            if (_typingCoroutine != null) _coroutineRunner.StopCoroutine(_typingCoroutine);
            _typingCoroutine = _coroutineRunner.StartCoroutine(TypeTextRoutine(text));
        }

        public void SkipTyping() => _isSkipping = true;

        public void SetSpeakerName(string name, Color? color)
        {
            if (_nameLabel == null) return;

            if (color.HasValue)
                _nameLabel.style.color = new StyleColor(color.Value);

            if (string.IsNullOrEmpty(name))
            {
                _nameLabel.AddToClassList("NovellScreen-NameHidden");
            }
            else
            {
                _nameLabel.RemoveFromClassList("NovellScreen-NameHidden");
                _nameLabel.text = name;
            }
        }

        public void ClearSpeakerName()
        {
            if (_nameLabel == null) return;
            _nameLabel.AddToClassList("NovellScreen-NameHidden");
        }

        public void HideText()
        {
            if (_textLabel != null)
                _textLabel.AddToClassList("NovellScreen-TextHidden");
        }

        public void ShowText()
        {
            if (_textLabel != null)
                _textLabel.RemoveFromClassList("NovellScreen-TextHidden");
        }

        private IEnumerator TypeTextRoutine(string text)
        {
            OnTextStarted?.Invoke();

            if (_textLabel == null)
            {
                CUL.LogError(" _textLabel is null! Check UXML for Label with name 'Text'");
                _typingCoroutine = null;
                OnTextFinished?.Invoke();
                yield break;
            }

            _textLabel.text = "";
            if (_startDelay > 0) yield return new WaitForSeconds(_startDelay);

            _isSkipping = false;
            foreach (char c in text)
            {
                if (_isSkipping)
                {
                    _textLabel.text = text;
                    break;
                }
                _textLabel.text += c;
                yield return new WaitForSeconds(_typingSpeed);
            }

            _textLabel.text = text;
            _typingCoroutine = null;
            OnTextFinished?.Invoke();
        }
    }
}
