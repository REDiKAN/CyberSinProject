using System;
using System.Collections;
using System.Collections.Generic;
using CustomLogger;
using UnityEngine;
using UnityEngine.UIElements;

namespace Systems.UI.Messenger
{
    /// <summary>
    /// Управляет созданием, отображением и удалением сообщений в чате.
    /// Инкапсулирует работу с кастомными элементами сообщений.
    /// </summary>
    public class ChatMessageManager
    {
        public event Action<string, string> OnIncomeMessageSent;
        public event Action<Sprite, string> OnIncomeImageSent;
        public event Action<string> OnUserMessageSent;
        public event Action OnMessagesCleared;

        private readonly VisualElement _messageHandler;
        private readonly ChatResourceManager _resourceManager;
        private readonly MonoBehaviour _coroutineRunner;
        private readonly int _maxMessages;
        private readonly string _defaultIncomeSenderName;
        private readonly string _defaultUserSenderName;
        private readonly Sprite _defaultAvatar;

        private int _messageCount = 0;
        private readonly List<Coroutine> _activeRoutines = new List<Coroutine>();

        // Пути к UXML-шаблонам (конфигурируемые)
        public string IncomeMessageTemplatePath { get; set; } = "UI/IncomeMessage_UXML";
        public string UserMessageTemplatePath { get; set; } = "UI/UserMessage_UXML";
        public string IncomeMessageImageTemplatePath { get; set; } = "UI/IncomeMessageImage_UXML";

        public ChatMessageManager(
            MonoBehaviour coroutineRunner,
            VisualElement messageHandler,
            ChatResourceManager resourceManager,
            int maxMessages,
            string defaultIncomeSenderName,
            string defaultUserSenderName,
            Sprite defaultAvatar)
        {
            _coroutineRunner = coroutineRunner;
            _messageHandler = messageHandler;
            _resourceManager = resourceManager;
            _maxMessages = maxMessages;
            _defaultIncomeSenderName = defaultIncomeSenderName;
            _defaultUserSenderName = defaultUserSenderName;
            _defaultAvatar = defaultAvatar;
        }

        #region Public API

        public void SendIncomeMessage(string text, string senderName, Sprite avatar, float delaySeconds)
        {
            var routine = _coroutineRunner.StartCoroutine(SendIncomeMessageRoutine(text, senderName, avatar, delaySeconds));
            TrackRoutine(routine);
        }

        public void SendIncomeMessageImage(Sprite image, string senderName, Sprite avatar, float delaySeconds)
        {
            var routine = _coroutineRunner.StartCoroutine(SendIncomeMessageImageRoutine(image, senderName, avatar, delaySeconds));
            TrackRoutine(routine);
        }

        public void SendUserMessage(string text, float delaySeconds)
        {
            var routine = _coroutineRunner.StartCoroutine(SendUserMessageRoutine(text, delaySeconds));
            TrackRoutine(routine);
        }

        public void ClearAllMessages()
        {
            StopAllTrackedRoutines();
            _messageHandler?.Clear();
            _messageCount = 0;
            OnMessagesCleared?.Invoke();
            CUL.Log("[ChatMessageManager] All messages cleared");
        }

        #endregion

        #region Routines

        private IEnumerator SendIncomeMessageRoutine(string text, string senderName, Sprite avatar, float delaySeconds)
        {
            if (delaySeconds > 0)
                yield return new WaitForSecondsRealtime(delaySeconds);

            CreateIncomeMessage(text, senderName ?? _defaultIncomeSenderName, avatar ?? _defaultAvatar);
            OnIncomeMessageSent?.Invoke(text, senderName ?? _defaultIncomeSenderName);
        }

        private IEnumerator SendIncomeMessageImageRoutine(Sprite image, string senderName, Sprite avatar, float delaySeconds)
        {
            if (delaySeconds > 0)
                yield return new WaitForSeconds(delaySeconds);

            CreateIncomeMessageImage(image, senderName ?? _defaultIncomeSenderName, avatar ?? _defaultAvatar);
            OnIncomeImageSent?.Invoke(image, senderName ?? _defaultIncomeSenderName);
        }

        private IEnumerator SendUserMessageRoutine(string text, float delaySeconds)
        {
            if (delaySeconds > 0)
                yield return new WaitForSeconds(delaySeconds);

            CreateUserMessage(text, _defaultUserSenderName, _defaultAvatar);
            OnUserMessageSent?.Invoke(text);
        }

        #endregion

        #region Message Creation

        private void CreateIncomeMessage(string text, string senderName, Sprite avatar)
        {
            if (_messageHandler == null)
            {
                CUL.LogWarning("[ChatMessageManager] MessageHandler is null");
                return;
            }

            var template = _resourceManager?.LoadTemplate(IncomeMessageTemplatePath);
            if (template == null)
            {
                CUL.LogError($"[ChatMessageManager] Failed to load template: {IncomeMessageTemplatePath}");
                return;
            }

            var messageElement = new IncomeMessageElement(template, text, senderName, avatar);
            _messageHandler.Add(messageElement);
            _messageCount++;
            EnforceMessageLimit();
        }

        private void CreateIncomeMessageImage(Sprite image, string senderName, Sprite avatar)
        {
            if (_messageHandler == null)
            {
                CUL.LogWarning("[ChatMessageManager] MessageHandler is null");
                return;
            }

            var template = _resourceManager?.LoadTemplate(IncomeMessageImageTemplatePath);
            if (template == null)
            {
                CUL.LogError($"[ChatMessageManager] Failed to load template: {IncomeMessageImageTemplatePath}");
                return;
            }

            var messageElement = new IncomeMessageImageElement(template, image, senderName, avatar);
            _messageHandler.Add(messageElement);
            _messageCount++;
            EnforceMessageLimit();
        }

        private void CreateUserMessage(string text, string senderName, Sprite avatar)
        {
            if (_messageHandler == null)
            {
                CUL.LogWarning("[ChatMessageManager] MessageHandler is null");
                return;
            }

            var template = _resourceManager?.LoadTemplate(UserMessageTemplatePath);
            if (template == null)
            {
                CUL.LogError($"[ChatMessageManager] Failed to load template: {UserMessageTemplatePath}");
                return;
            }

            var messageElement = new UserMessageElement(template, text, senderName, avatar);
            _messageHandler.Add(messageElement);
            _messageCount++;
            EnforceMessageLimit();
        }

        #endregion

        #region Limits & Tracking

        private void EnforceMessageLimit()
        {
            if (_maxMessages <= 0 || _messageHandler == null) return;
            while (_messageCount > _maxMessages && _messageHandler.childCount > 0)
            {
                _messageHandler.RemoveAt(0);
                _messageCount--;
            }
        }

        private void TrackRoutine(Coroutine routine)
        {
            if (routine != null)
                _activeRoutines.Add(routine);
        }

        private void StopAllTrackedRoutines()
        {
            foreach (var routine in _activeRoutines)
            {
                if (routine != null)
                    _coroutineRunner.StopCoroutine(routine);
            }
            _activeRoutines.Clear();
        }

        #endregion
    }
}
