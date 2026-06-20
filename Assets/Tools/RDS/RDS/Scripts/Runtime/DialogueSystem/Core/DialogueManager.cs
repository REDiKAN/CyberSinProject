using CustomLogger;
using CustomLogger;
using DialogueSystem.Core;
using DialogueSystem.Editor.UI;
using DialogueSystem.ResourceLoading;
using DialogueSystem.ResourceLoading;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Systems.Core.Addressables;
using Systems.ResourceLoading.Pools;
using Systems.UI.Messenger;
using Systems.UI.Novel;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using Random = System.Random;

namespace DialogueSystem
{
    public class DialogueManager : MonoBehaviour
    {
        [Header("Основные настройки")]
        [SerializeField] private string _startDialogueAddress = string.Empty;
        private DialogueContainer _loadedStartDialogue;
        [SerializeField] private UIManager uiManager;
        [Header("ChatUIController")]
        [SerializeField] private ChatUIController chatUIController;
        [SerializeField] private NovellUiController novellUIController;
        [Header("Дополнительные настройки")]
        [SerializeField, Range(0, 1)] private float defaultMessageDelay = 0.5f;
        [SerializeField, Range(0, 5)] private float optionsDelay = 0.3f;
        [SerializeField] private bool showWaitingAnimation = true;
        [SerializeField] private List<ChatConfiguration> chatConfigurations = new List<ChatConfiguration>();
        [Header("События")]
        [SerializeField] private UnityEvent startDialogueEvent;
        [SerializeField] private UnityEvent endDialogueEvent;

        [Header("Fast-Forward / Skip")]
        [Tooltip("Разрешить игроку пропускать задержки диалога удержанием Left Ctrl")]
        [SerializeField] private bool _fastForwardEnabled = true;

        [Header("Настройки задержек")]
        [Tooltip("Задержка (в секундах) перед переключением UI-режима или загрузкой следующей главы. Позволяет анимациям завершиться.")]
        public float ChapterTransitionDelaySeconds = 3f;
        public bool IsFastForwardActive { get; private set; }
        private const int FAST_FORWARD_DELAY_MS = 30;

        private Stack<DialogueContext> dialogueStack = new Stack<DialogueContext>();
        private DialogueContext CurrentContext => dialogueStack.Count > 0 ? dialogueStack.Peek() : null;
        private bool isWaitingForInput = false;
        private int currentChatIndex = 0;
        private readonly Random random = new Random();
        private List<OptionData> currentOptions = new List<OptionData>();
        private OptionNodeData _pendingOptionNode;
        private OptionNodeImageData _pendingOptionImageNode;
        private bool _originalRequireButtonPress = false;

        private bool _isAdvanceInputBlocking = false;
        private bool _advanceInputReceived = false;
        private bool _skipMessageWait = false;

        private IDialogueResourceProvider _resourceProvider;
        private CharacterSpritePool _spritePool;

        private bool _isPhoneOverlayActive = false;

        private bool _isClosingPhoneViaScript = false;

        private bool _isWaitingForPhoneClose = false;
        private string _pendingPhoneCloseNodeGuid = string.Empty;

        private bool GetRequireButtonPress()
        {
            try {
                if (DialogueGlobalSettings.Instance != null)
                    return DialogueGlobalSettings.Instance.RequireButtonPress;
            } catch { }
            return false;
        }

        [Serializable]
        private class OptionData
        {
            public string Text;
            public string NextNodeGuid;
        }

        [Serializable]
        public class ChatConfiguration
        {
            public ChatHandler chatHandler;
        }


        public void Construct(IDialogueResourceProvider provider,
    ChatUIController chatUI, NovellUiController novellUI, UIManager uiMgr)
        {
            if (_resourceProvider != null)
            {
                Debug.LogWarning("[DialogueManager] Construct вызван повторно. Игнорирую.");
                return;
            }

            _resourceProvider = provider ?? throw new ArgumentNullException(nameof(provider));
            chatUIController = chatUI;
            novellUIController = novellUI;
            uiManager = uiMgr;

            if (novellUIController != null)
            {
                novellUIController.OnUserAdvanceInput += HandleDialogueAdvanceInput;
                novellUIController.OnOptionSelected += HandleOptionSelection;
            }
            if (chatUIController != null)
            {
                chatUIController.OnOptionSelected += HandleOptionSelection;
                chatUIController.OnUserAdvanceInput += HandleDialogueAdvanceInput;
            }

            if (uiManager != null)
            {
                uiManager.OnOverlayOpened += HandleOverlayOpened;
                uiManager.OnOverlayClosed += HandleOverlayClosed;
            }

            Debug.Log("[DialogueManager] Construct завершён.");
        }

        private void HandleOverlayOpened(GameScreen screen, VisualElement element)
        {
            if (screen == GameScreen.Phone)
                _isPhoneOverlayActive = true;
        }

        private void HandleOverlayClosed(GameScreen screen)
        {
            if (screen == GameScreen.Phone)
            {
                _isPhoneOverlayActive = false;
                if (_isClosingPhoneViaScript)
                {
                    _isClosingPhoneViaScript = false;
                    return;
                }
                var context = CurrentContext;
                if (context != null && context.CurrentNode != null && !isWaitingForInput)
                    ProcessNextNode();
            }
        }


        public void SetSpritePool(CharacterSpritePool pool)
        {
            _spritePool = pool;
            Debug.Log("[DialogueManager] SpritePool установлен.");
        }

        public async void BeginDialogue()
        {
            if (string.IsNullOrEmpty(_startDialogueAddress))
            {
                Debug.LogWarning("[DialogueManager] Start Dialogue Address is empty. No dialogue started.");
                return;
            }

            if (_resourceProvider == null)
            {
                Debug.LogError("[DialogueManager] Невозможно начать диалог: ResourceProvider не инициализирован.");
                return;
            }

            try
            {
                Debug.Log($"[DialogueManager] Loading start dialogue: {_startDialogueAddress}");
                DialogueContainer loadedDialogue = await _resourceProvider.LoadDialogueByPathAsync(_startDialogueAddress);

                if (loadedDialogue != null)
                {
                    Debug.Log($"[DialogueManager] Dialogue loaded: {loadedDialogue.name}");
                    StartCoroutine(StartDialogueAfterUIReady(loadedDialogue));
                }
                else
                {
                    Debug.LogError($"[DialogueManager] Failed to load dialogue: {_startDialogueAddress}");
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[DialogueManager] Error loading start dialogue: {e.Message}");
            }
        }

        public void SetPhoneOverlayActive(bool active)
        {
            _isPhoneOverlayActive = active;

            if (!active && !_isAdvanceInputBlocking)
                ProcessNextNode();
        }

        public void SendOverlayChatMessage(string text, string speakerName, Sprite avatar, int? delayMs = null)
        {
            if (chatUIController == null) return;
            chatUIController.SendIncomeMessage(text, speakerName, avatar, delayMs);
        }

        private void Start()
        {
            if (_resourceProvider == null)
            {
                Debug.LogError("[DialogueManager] Не инициализирован через Construct. Диалог не будет запущен. enabled = false.");
                enabled = false;
                return;
            }
        }

        private void Update()
        {
            if (!_fastForwardEnabled || isWaitingForInput)
            {
                if (IsFastForwardActive)
                {
                    IsFastForwardActive = false;
                    OnFastForwardStopped();
                }
                return;
            }

            bool ctrlPressed = Keyboard.current != null && Keyboard.current.leftCtrlKey.isPressed;

            if (ctrlPressed && !IsFastForwardActive)
            {
                IsFastForwardActive = true;
                OnFastForwardStarted();
            }
            else if (!ctrlPressed && IsFastForwardActive)
            {
                IsFastForwardActive = false;
                OnFastForwardStopped();
            }
        }

        private IEnumerator StartDialogueAfterUIReady(DialogueContainer dialogueContainer)
        {
            if (uiManager != null && uiManager.IsTransitioning)
            {
                Debug.Log("[DialogueManager] Ожидание завершения UI перехода...");
                yield return new WaitUntil(() => !uiManager.IsTransitioning);
                Debug.Log("[DialogueManager] UI готов, запускаем диалог");
            }

            yield return new WaitForSeconds(0.1f);
            StartDialogue(dialogueContainer);
        }

        private void OnFastForwardStarted()
        {
            if (novellUIController != null)
                novellUIController.SkipTyping();
            _skipMessageWait = true;
            _advanceInputReceived = true;
        }

        private void OnFastForwardStopped() { }

        private void OnDestroy()
        {
            StopAllCoroutines();
            dialogueStack.Clear();
            currentOptions.Clear();
            isWaitingForInput = false;

            if (chatUIController != null)
            {
                chatUIController.OnOptionSelected -= HandleOptionSelection;
                chatUIController.OnUserAdvanceInput -= HandleDialogueAdvanceInput;
            }
            if (novellUIController != null)
            {
                novellUIController.OnUserAdvanceInput -= HandleDialogueAdvanceInput;
                novellUIController.OnOptionSelected -= HandleOptionSelection;
            }

            try
            {
                var settings = FindObjectOfType<DialogueGlobalSettings>();
                if (settings != null) settings.RequireButtonPress = _originalRequireButtonPress;

                endDialogueEvent?.Invoke();
            }
            catch (Exception e)
            { Debug.LogWarning($"[DialogueManager] Error in OnDestroy: {e.Message}"); }
        }

        public void StartDialogue(DialogueContainer dialogueContainer)
        {
            var settings = DialogueGlobalSettings.Instance;
            if (settings != null)
            {
                _originalRequireButtonPress = settings.RequireButtonPress;
            }
            else
            {
                Debug.LogWarning("[DialogueManager] DialogueGlobalSettings не найден. Использую false.");
                _originalRequireButtonPress = false;
            }
            if (dialogueContainer == null)
            {
                Debug.LogError("[DialogueManager] StartDialogue: dialogueContainer is null!");
                return;
            }

            if (chatUIController == null)
            {
                Debug.LogError("[DialogueManager] StartDialogue: chatUIController is null!");
                return;
            }

            dialogueStack.Clear();

            var context = new DialogueContext(dialogueContainer);

            foreach (var prop in dialogueContainer.IntExposedProperties)
                context.IntVariables[prop.PropertyName] = prop.IntValue;

            foreach (var prop in dialogueContainer.StringExposedProperties)
                context.StringVariables[prop.PropertyName] = prop.StringValue;

            context.BuildNodeCache();
            context.CurrentNode = dialogueContainer.EntryNodeData;
            dialogueStack.Push(context);

            try { _originalRequireButtonPress = DialogueGlobalSettings.Instance.RequireButtonPress; }
            catch (Exception e)
            {
                Debug.LogWarning($"[DialogueManager] Failed to get DialogueGlobalSettings: {e.Message}");
                _originalRequireButtonPress = false;
            }

            startDialogueEvent?.Invoke();
            chatUIController.ClearAllMessages();
            ProcessNextNode();
        }

        private void ProcessNextNode()
        {
            var context = CurrentContext;
            if (context == null )
            {
                CUL.LogError("Context = null");
                return;
            }

            if (context.CurrentNode == null)
            {
                CUL.LogError("CurrentNode = null");
                return;
            }

            if (isWaitingForInput) return;

            if (!context.VisitedNodes.Contains(context.CurrentNode))
                context.VisitedNodes.Add(context.CurrentNode);

            if (_spritePool != null)
                if (context.CurrentNode is BaseNodeData nodeData)
                    PredictiveLoadAsync(nodeData, depth: 2);

            switch (context.CurrentNode)
            {
                case EntryNodeData entryNode:
                    ProcessEntryNode(entryNode);
                    break;
                case SpeechNodeData speechNode:
                    ProcessSpeechNode(speechNode);
                    break;
                case SpeechNodeImageData speechImageNode:
                    ProcessSpeechImageNode(speechImageNode);
                    break;
                case IntConditionNodeData intCondition:
                    ProcessIntCondition(intCondition);
                    break;
                case StringConditionNodeData stringCondition:
                    ProcessStringCondition(stringCondition);
                    break;
                case ModifyIntNodeData modifyNode:
                    ProcessModifyIntNode(modifyNode);
                    break;
                case EndNodeData endNode:
                    ProcessEndNode(endNode);
                    break;
                case OptionNodeData optionNode:
                    ProcessOptionNode(optionNode);
                    break;
                case OptionNodeImageData optionImageNode:
                    ProcessOptionImageNode(optionImageNode);
                    break;
                case EventNodeData eventNode:
                    eventNode.Event.Invoke();
                    var nextLink = context.Container.NodeLinks.FirstOrDefault(l => l.BaseNodeGuid == eventNode.Guid);
                    if (nextLink != null) { context.CurrentNode = context.GetNodeByGuid(nextLink.TargetNodeGuid); ProcessNextNode();}
                    else context.CurrentNode = null;
                    break;
                case CharacterIntConditionNodeData charIntCondition:
                    ProcessCharacterIntCondition(charIntCondition);
                    break;
                case CharacterModifyIntNodeData charModifyInt:
                    ProcessCharacterModifyInt(charModifyInt);
                    break;
                case DebugLogNodeData debugLog:
                    DialogueDebugHandler.HandleDebugLog(debugLog, context);
                    GoToNextNode(debugLog.Guid);
                    break;
                case DebugWarningNodeData debugWarn:
                    DialogueDebugHandler.HandleDebugWarning(debugWarn, context);
                    GoToNextNode(debugWarn.Guid);
                    break;
                case DebugErrorNodeData debugErr:
                    DialogueDebugHandler.HandleDebugError(debugErr, context);
                    GoToNextNode(debugErr.Guid);
                    break;
                case SpeechRandNodeData speechRandNode:
                    ProcessSpeechRandNode(speechRandNode);
                    break;
                case RandomBranchNodeData randomBranchNode:
                    ProcessRandomBranchNode(randomBranchNode);
                    break;
                case TimerNodeData timerNode:
                    ProcessTimerNode(timerNode);
                    break;
                case PauseNodeData pauseNode:
                    ProcessPauseNode(pauseNode);
                    break;
                case WireNodeData wireNode:
                    GoToNextNode(wireNode.Guid);
                    break;
                case CharacterButtonPressNodeData characterButtonPressNode:
                    ProcessCharacterButtonPressNode(characterButtonPressNode);
                    break;
                case SwitchUIModeNodeData switchUINode:
                    StartCoroutine(DelayedUISwitch(switchUINode));
                    break;
                case SubDialogueNodeData subDialogueNode:
                    ProcessSubDialogueNode(subDialogueNode);
                    break;
                case ShowSpriteInSlotNodeData showSpriteInSlot:
                    ProcessShowSpriteInSlot(showSpriteInSlot);
                    break;
                case SetBackgroundNodeData setBackground:
                    ProcessSetBackground(setBackground);
                    break;
                case ClearBackgroundNodeData clearBackground:
                    ProcessClearBackground(clearBackground);
                    break;
                case CharacterStringConditionNodeData stringCond: ProcessCharacterStringCondition(stringCond); break;
                case CharacterModifyStringNodeData stringMod: ProcessCharacterModifyString(stringMod); break;
                case CharacterFloatConditionNodeData floatCond: ProcessCharacterFloatCondition(floatCond); break;
                case CharacterModifyFloatNodeData floatMod: ProcessCharacterModifyFloat(floatMod); break;
                case CharacterBoolConditionNodeData boolCond: ProcessCharacterBoolCondition(boolCond); break;
                case CharacterModifyBoolNodeData boolMod: ProcessCharacterModifyBool(boolMod); break;
                case SpeechMessageNodeData msgNode:
                    ProcessSpeechMessageNode(msgNode);
                    break;
                case SpeechNovellNodeData novNode:
                    ProcessSpeechNovellNode(novNode);
                    break;
                case RequestNodeData requestNode:
                    ProcessRequestNode(requestNode);
                    break;
                case SetBgOverlayNodeData overlayData:
                    ProcessSetBgOverlayNode(overlayData);
                    break;
                case RemoveSpriteFromSlotNodeData removeSprite:
                    ProcessRemoveSpriteFromSlot(removeSprite);
                    break;
                case PreviewDialogueNodeData previewNode:
                    GoToNextNode(previewNode.Guid);
                    break;
                case TranslateCharacterSpriteNodeData transNode:
                    ProcessTranslateCharacterSpriteNode(transNode);
                    break;
                case PhoneControlNodeData phoneControl:
                    ProcessPhoneControlNode(phoneControl);
                    break;
                case SetChatHeaderNodeData chatHeaderNode:
                    ProcessSetChatHeaderNode(chatHeaderNode);
                    break;
                default:
                    Debug.LogWarning($"Неизвестный тип узла: {context.CurrentNode?.GetType().Name}");
                    context.CurrentNode = null;
                    break;
            }
        }

        private void ProcessSetChatHeaderNode(SetChatHeaderNodeData nodeData)
        {
            if (_isPhoneOverlayActive == false && (uiManager == null || uiManager.CurrentScreen != GameScreen.Chat))
            {
                CUL.LogWarning("[SetChatHeader] Вызвана не в мессенджер-режиме! Изменения хедера могут быть не видны.");
            }

            if (chatUIController == null)
            {
                CUL.LogError("[SetChatHeader] ChatUIController не назначен!");
                GoToNextNode(nodeData.Guid);
                return;
            }

            string name = nodeData.HeaderName?.Trim();
            if (!string.IsNullOrEmpty(name))
            {
                chatUIController.SetHeaderName(name);
                Debug.Log($"[SetChatHeader] Имя обновлено: \"{name}\"");
            }

            string avatarAddress = nodeData.AvatarSpriteAddress?.Trim();
            if (!string.IsNullOrEmpty(avatarAddress))
            {
                StartCoroutine(LoadAndSetHeaderIconAsync(nodeData));
                return;
            }

            GoToNextNode(nodeData.Guid);
        }

        private IEnumerator LoadAndSetHeaderIconAsync(SetChatHeaderNodeData nodeData)
        {
            string address = nodeData.AvatarSpriteAddress?.Trim();

            if (_resourceProvider == null || !_resourceProvider.IsInitialized)
            {
                CUL.LogWarning("[SetChatHeader] ResourceProvider не инициализирован. Пропуск загрузки аватарки.");
                GoToNextNode(nodeData.Guid);
                yield break;
            }

            var loadTask = _resourceProvider.LoadSpriteByPathAsync(address);
            while (!loadTask.IsCompleted)
                yield return null;

            if (loadTask.IsFaulted)
            {
                CUL.LogError($"[SetChatHeader] Ошибка загрузки аватарки: {loadTask.Exception?.InnerException?.Message}");
            }
            else
            {
                Sprite sprite = loadTask.Result;
                if (sprite != null)
                {
                    chatUIController.SetHeaderIcon(sprite);
                    Debug.Log($"[SetChatHeader] Аватарка обновлена: {address}");
                }
                else
                {
                    CUL.LogWarning($"[SetChatHeader] Спрайт не загружен по адресу: {address}");
                }
            }

            GoToNextNode(nodeData.Guid);
        }

        private void ProcessPhoneControlNode(PhoneControlNodeData node)
        {
            var phoneController = FindAnyObjectByType<Systems.UI.Messenger.PhoneController>();
            if (phoneController == null)
            {
                CUL.LogError($"[PhoneControlNode] PhoneController не найден! Node {node.Guid}");
                GoToNextNode(node.Guid);
                return;
            }

            switch (node.Action)
            {
                case PhoneAction.Open:
                    if (!_isPhoneOverlayActive)
                    {
                        StartCoroutine(WaitForPhoneOpenRoutine(phoneController, node.Guid));
                    }
                    else
                    {
                        CUL.LogWarning($"[PhoneControlNode] Телефон уже открыт, пропуск (Node {node.Guid})");
                        GoToNextNode(node.Guid);
                    }
                    break;

                case PhoneAction.Close:
                    if (_isPhoneOverlayActive)
                    {
                        _isWaitingForPhoneClose = true;
                        _pendingPhoneCloseNodeGuid = node.Guid;
                        _isAdvanceInputBlocking = true;
                        _advanceInputReceived = false;

                        chatUIController?.SetAdvanceInputEnabled(true);
                        novellUIController?.SetAdvanceInputEnabled(true);

                        CUL.Log($"[PhoneControlNode] Ожидание клика для закрытия телефона (Node {node.Guid})");
                    }
                    else
                    {
                        CUL.LogWarning($"[PhoneControlNode] Телефон уже закрыт, пропуск (Node {node.Guid})");
                        GoToNextNode(node.Guid);
                    }
                    break;
            }
        }

        private IEnumerator WaitForPhoneOpenRoutine(Systems.UI.Messenger.PhoneController phoneController, string nodeGuid)
        {
            phoneController.OpenPhone();
            Debug.Log($"[PhoneControlNode] Телефон открыт (Node {nodeGuid})");

            yield return new WaitUntil(() => _isPhoneOverlayActive);
            yield return null;

            _isAdvanceInputBlocking = true;
            _advanceInputReceived = false;
            chatUIController?.SetAdvanceInputEnabled(true);

            GoToNextNode(nodeGuid);
        }


        private async void PredictiveLoadAsync(BaseNodeData startNode, int depth)
        {
            if (_spritePool == null || startNode == null || depth <= 0) return;

            var addresses = new List<string>();
            var visited = new HashSet<string>();

            CollectSpriteAddresses(startNode, depth, visited, addresses);

            if (addresses.Count > 0)
                _spritePool.PredictiveLoadAsync(addresses);
        }

        private void CollectSpriteAddresses(BaseNodeData node, int depth, HashSet<string> visited, List<string> addresses)
        {
            if (node == null || depth <= 0 || !visited.Add(node.Guid)) return;

            switch (node)
            {
                case ShowSpriteInSlotNodeData showSprite:
                    if (!string.IsNullOrEmpty(showSprite.SpriteAddress))
                        addresses.Add(showSprite.SpriteAddress);
                    break;
                case SetBackgroundNodeData bg:
                    if (!string.IsNullOrEmpty(bg.SpritePath))
                        addresses.Add(bg.SpritePath);
                    break;
            }

            if (node is OptionNodeData || node is OptionNodeImageData || node is EndNodeData)
                return;

            var context = CurrentContext;
            if (context == null) return;

            var links = context.Container.NodeLinks.Where(l => l.BaseNodeGuid == node.Guid).ToList();

            foreach (var link in links)
            {
                var next = context.GetNodeByGuid(link.TargetNodeGuid);

                if (next is BaseNodeData nextNode)
                    CollectSpriteAddresses(nextNode, depth - 1, visited, addresses);
            }
        }

        private void ProcessTranslateCharacterSpriteNode(TranslateCharacterSpriteNodeData nodeData)
        {
            var wrapper = new DefaultNovelUiControllerWrapper();
            if (!wrapper.IsControllerReady)
            {
                Debug.LogWarning($"[TranslateCharacterSprite] Controller missing. Skipping node {nodeData.Guid}");
                GoToNextNode(nodeData.Guid);
                return;
            }

            if (nodeData.Mode == TranslateMode.Absolute)
                wrapper.SetCharacterOffset(nodeData.SlotIndex, nodeData.Offset);
            else
                wrapper.MoveCharacterBy(nodeData.SlotIndex, nodeData.Offset);

            StartCoroutine(WaitForAnimationThenContinue(nodeData));
        }

        private IEnumerator WaitForAnimationThenContinue(TranslateCharacterSpriteNodeData nodeData)
        {
            yield return new WaitForSecondsRealtime(nodeData.Duration);
            GoToNextNode(nodeData.Guid);
        }

        private void ProcessRemoveSpriteFromSlot(RemoveSpriteFromSlotNodeData nodeData)
        {
            if (novellUIController == null)
            {
                Debug.LogError("[RemoveSpriteFromSlot] NovellUiController не назначен!");
                GoToNextNode(nodeData.Guid);
                return;
            }

            switch (nodeData.RemoveMode)
            {
                case RemoveSpriteMode.SpecificSlot:
                    int slot = Mathf.Clamp(nodeData.SlotIndex, 0, 3);
                    novellUIController.ClearCharacterSlot(slot);
                    _spritePool?.Unpin($"slot_{slot}");
                    Debug.Log($"[RemoveSpriteFromSlot] Cleared slot {slot}");
                    break;
                case RemoveSpriteMode.SoloSlot:
                    novellUIController.ClearSoloSlot();
                    _spritePool?.Unpin("solo");
                    Debug.Log("[RemoveSpriteFromSlot] Cleared solo slot");
                    break;
                case RemoveSpriteMode.AllSlots:
                    novellUIController.ClearAllCharacters();
                    for (int i = 0; i < 4; i++) _spritePool?.Unpin($"slot_{i}");
                    _spritePool?.Unpin("solo");
                    Debug.Log("[RemoveSpriteFromSlot] Cleared all character slots");
                    break;
            }

            GoToNextNode(nodeData.Guid);
        }

        private void ProcessSetBgOverlayNode(SetBgOverlayNodeData nodeData)
        {
            if (novellUIController == null)
            {
                Debug.LogError("[SetBgOverlay] NovellUiController не назначен!");
                GoToNextNode(nodeData.Guid);
                return;
            }

            StartCoroutine(LoadAndSetBgOverlayByAddressAsync(nodeData));
        }

        private IEnumerator LoadAndSetBgOverlayByAddressAsync(SetBgOverlayNodeData nodeData)
        {
            if (novellUIController == null)
            {
                Debug.LogError("[SetBgOverlay] NovellUiController не назначен!");
                GoToNextNode(nodeData.Guid);
                yield break;
            }

            Sprite sprite = null;
            string address = nodeData.SpriteAddress?.Trim();

            if (!string.IsNullOrEmpty(address))
            {
                if (_resourceProvider == null || !_resourceProvider.IsInitialized)
                {
                    CUL.LogWarning("[SetBgOverlay] ResourceProvider не инициализирован. Пропуск загрузки.");
                    GoToNextNode(nodeData.Guid);
                    yield break;
                }

                var loadTask = _resourceProvider.LoadSpriteByPathAsync(address);
                while (!loadTask.IsCompleted)
                    yield return null;

                if (loadTask.IsFaulted)
                    CUL.LogError($"[SetBgOverlay] Критическая ошибка загрузки: {loadTask.Exception?.InnerException?.Message}");
                else
                {
                    sprite = loadTask.Result;
                    if (sprite == null)
                        CUL.LogWarning($"[SetBgOverlay] Спрайт не найден по адресу: '{address}'.");
                }
            }

            novellUIController.SetBgOverlaySprite(sprite);
            GoToNextNode(nodeData.Guid);
        }

        private void ProcessRequestNode(RequestNodeData nodeData)
        {
            var settings = DialogueGlobalSettings.Instance;
            if (settings != null)
            {
                bool currentState = settings.RequireButtonPress;
                switch (nodeData.AdvanceMode)
                {
                    case DialogueAdvanceMode.Auto:
                        settings.RequireButtonPress = false;
                        break;
                    case DialogueAdvanceMode.Manual:
                        settings.RequireButtonPress = true;
                        break;
                    case DialogueAdvanceMode.Toggle:
                        settings.RequireButtonPress = !currentState;
                        break;
                }
            }
            else Debug.LogWarning("[RequestNode] DialogueGlobalSettings не найден.");

            GoToNextNode(nodeData.Guid);
        }

        private IEnumerator DelayedUISwitch(SwitchUIModeNodeData nodeData)
        {
            //yield return new WaitForSeconds(ChapterTransitionDelaySeconds);
            int targetIndex = Mathf.Clamp(nodeData.TargetUIModeIndex, 0, 1);
            SwitchChat(targetIndex);
            
            if (uiManager != null)
            {
                while (uiManager.IsTransitioning)
                {
                    yield return null;
                }
            }
            
            Debug.Log($"[UI Switch] Режим переключен на {(targetIndex == 0 ? "Messenger" : "VisualNovel")} (Delay: {ChapterTransitionDelaySeconds:F1}s)");

            GoToNextNode(nodeData.Guid);
        }

        private IEnumerator DelayedChatSwitch(SwitchUIModeNodeData nodeData)
        {
            yield return new WaitForSeconds(ChapterTransitionDelaySeconds);

            int targetIndex = Mathf.Clamp(nodeData.TargetUIModeIndex, 0, 1);
            SwitchChat(targetIndex);

            Debug.Log($"[ChatSwitch] Режим переключен на {(targetIndex == 0 ? "Chat" : "Novell")} (Delay: {ChapterTransitionDelaySeconds:F1}s)");

            GoToNextNode(nodeData.Guid);
        }

        private void ProcessSpeechMessageNode(SpeechMessageNodeData node)
        {
            CharacterData speaker = GetCharacterByName(node.SpeakerName);
            if (speaker == null)
            {
                Debug.LogError($"Speaker not found for MessageNode {node.Guid}");
                GoToNextNode(node.Guid);
                return;
            }

            string messageText = DialogueVariableProcessor.ProcessText(node.DialogueText, speaker, CurrentContext);
            string displayName = SanitizeSpeakerName(speaker.FirstName);

            Sprite avatarToUse = speaker.Icon;
            if (!string.IsNullOrEmpty(node.SelectedAvatarName) && speaker.AvatarVariations != null)
            {
                var variation = speaker.AvatarVariations.Find(v => v.Name == node.SelectedAvatarName && v.Image != null);
                if (variation != null)
                {
                    avatarToUse = variation.Image;
                }
            }

            if (_isPhoneOverlayActive)
            {
                _isAdvanceInputBlocking = true;
                _advanceInputReceived = false;
                _skipMessageWait = false;
                chatUIController?.SetAdvanceInputEnabled(true);
                novellUIController?.SetAdvanceInputEnabled(false);
                int phoneDelayMs = 0;
                chatUIController?.SendIncomeMessage(messageText, displayName, avatarToUse, phoneDelayMs);
                StartCoroutine(WaitForMessageDisplayThenProcessOptions(node, phoneDelayMs));
                return;
            }

            int delayMs = CalculateMessageDelay(messageText);
            if (currentChatIndex != 0)
            {
                GoToNextNode(node.Guid);
                return;
            }

            _isAdvanceInputBlocking = DialogueGlobalSettings.Instance.RequireButtonPress;
            _advanceInputReceived = false;
            _skipMessageWait = false;
            chatUIController?.SetAdvanceInputEnabled(true);
            novellUIController?.SetAdvanceInputEnabled(false);

            int finalDelayMs = _isAdvanceInputBlocking ? 0 : (1000 + delayMs);
            chatUIController.SendIncomeMessage(messageText, displayName, avatarToUse, finalDelayMs);
            StartCoroutine(WaitForMessageDisplayThenProcessOptions(node, finalDelayMs));
        }

        private void ProcessSpeechNovellNode(SpeechNovellNodeData node)
        {
            if (currentChatIndex != 1)
            {
                GoToNextNode(node.Guid);
                return;
            }

            CharacterData speaker = GetCharacterByName(node.SpeakerName);
            string rawName = speaker != null ? speaker.FirstName : node.SpeakerName;
            string displayName = SanitizeSpeakerName(rawName);
            string messageText = DialogueVariableProcessor.ProcessText(node.DialogueText, speaker, CurrentContext);

            _isAdvanceInputBlocking = GetRequireButtonPress();
            _advanceInputReceived = false;
            _skipMessageWait = false;

            novellUIController?.SetAdvanceInputEnabled(true);
            chatUIController?.SetAdvanceInputEnabled(false);

            novellUIController?.Say(messageText, displayName, speaker.NameColor);

            if (node.FocusOnSpeaker && !string.IsNullOrEmpty(node.SpeakerGuid) && novellUIController != null)
            {
                int slotIndex = novellUIController.GetSlotIndexByCharacterGuid(node.SpeakerGuid);
                if (slotIndex != -1)
                    novellUIController.FocusOnCharacter(slotIndex);
            }
            else if (!node.FocusOnSpeaker && novellUIController != null)
                novellUIController.ActivateAllCharacters();

            StartCoroutine(WaitForNovellTextThenContinue(node, messageText));
        }

        /// <summary>
        /// Корутина ожидания завершения печати текста в режиме новеллы перед продолжением.
        /// Поддерживает режим быстрого пропуска (Fast-Forward).
        /// </summary>
        /// <param name="node">Текущий узел диалога</param>
        /// <param name="text">Текст сообщения для расчёта задержки</param>
        private IEnumerator WaitForNovellTextThenContinue(BaseNodeData node, string text)
        {
            if (IsFastForwardActive)
            {
                yield return new WaitForSeconds(CalculateMessageDelay(text) / 1000f + 0.2f);
                if (novellUIController != null)
                    novellUIController.SetAdvanceInputEnabled(false);
                ProcessOptionsAfterSpeechNode(node);
                yield break;
            }

            if (_isAdvanceInputBlocking)
            {
                while (!_advanceInputReceived)
                    yield return null;
            }
            else
                yield return new WaitForSecondsRealtime(CalculateMessageDelay(text) / 1000f + 0.2f);

            novellUIController?.SetAdvanceInputEnabled(false);
            ProcessOptionsAfterSpeechNode(node);
        }

        private void ProcessCharacterStringCondition(CharacterStringConditionNodeData cond)
        {
            var context = CurrentContext;
            if (context == null) return;

            if (!TryGetCharacterAndVariable(cond.CharacterName, cond.SelectedVariable, out var character, out var v))
            {
                context.CurrentNode = null;
                return;
            }

            bool result = cond.Comparison switch
            {
                StringComparisonType.Equal => v.StringValue == cond.CompareValue,
                StringComparisonType.NotEqual => v.StringValue != cond.CompareValue,
                StringComparisonType.IsNullOrEmpty => string.IsNullOrEmpty(v.StringValue),
                _ => false
            };

            NavigateToConditionResult(context, cond.Guid, result);
        }

        private void ProcessCharacterModifyString(CharacterModifyStringNodeData mod)
        {
            var context = CurrentContext;
            if (context == null) return;

            if (!TryGetCharacterAndVariable(mod.CharacterName, mod.SelectedVariable, out var character, out var v))
            {
                context.CurrentNode = null;
                return;
            }

            switch (mod.Operator)
            {
                case StringOperatorType.Set: v.StringValue = mod.Value; break;
                case StringOperatorType.Append: v.StringValue += mod.Value; break;
                case StringOperatorType.Prepend: v.StringValue = mod.Value + v.StringValue; break;
                case StringOperatorType.Clear: v.StringValue = ""; break;
            }

            GoToNextNode(mod.Guid);
        }

        private void ProcessCharacterFloatCondition(CharacterFloatConditionNodeData cond)
        {
            var context = CurrentContext;
            if (context == null) return;

            if (!TryGetCharacterAndVariable(cond.CharacterName, cond.SelectedVariable, out var character, out var v))
            {
                context.CurrentNode = null;
                return;
            }

            bool result = cond.Comparison switch
            {
                ComparisonType.Equal => Math.Abs(v.FloatValue - cond.CompareValue) < 0.0001f,
                ComparisonType.NotEqual => Math.Abs(v.FloatValue - cond.CompareValue) >= 0.0001f,
                ComparisonType.Greater => v.FloatValue > cond.CompareValue,
                ComparisonType.Less => v.FloatValue < cond.CompareValue,
                ComparisonType.GreaterOrEqual => v.FloatValue >= cond.CompareValue,
                ComparisonType.LessOrEqual => v.FloatValue <= cond.CompareValue,
                _ => false
            };

            NavigateToConditionResult(context, cond.Guid, result);
        }

        private void ProcessCharacterModifyFloat(CharacterModifyFloatNodeData mod)
        {
            var context = CurrentContext;
            if (context == null) return;

            if (!TryGetCharacterAndVariable(mod.CharacterName, mod.SelectedVariable, out var character, out var v))
            {
                context.CurrentNode = null;
                return;
            }

            switch (mod.Operator)
            {
                case FloatOperatorType.Set: v.FloatValue = mod.Value; break;
                case FloatOperatorType.Add: v.FloatValue += mod.Value; break;
                case FloatOperatorType.Subtract: v.FloatValue -= mod.Value; break;
                case FloatOperatorType.Multiply: v.FloatValue *= mod.Value; break;
                case FloatOperatorType.Divide: if (mod.Value != 0) v.FloatValue /= mod.Value; break;
            }

            GoToNextNode(mod.Guid);
        }


        private void ProcessCharacterBoolCondition(CharacterBoolConditionNodeData cond)
        {
            var context = CurrentContext;
            if (context == null) return;

            if (!TryGetCharacterAndVariable(cond.CharacterName, cond.SelectedVariable, out var character, out var v))
            {
                context.CurrentNode = null;
                return;
            }

            bool result = cond.Comparison == BoolComparisonType.IsTrue ? v.BoolValue : !v.BoolValue;
            NavigateToConditionResult(context, cond.Guid, result);
        }

        private void ProcessCharacterModifyBool(CharacterModifyBoolNodeData mod)
        {
            var context = CurrentContext;
            if (context == null) return;

            if (!TryGetCharacterAndVariable(mod.CharacterName, mod.SelectedVariable, out var character, out var v))
            {
                context.CurrentNode = null;
                return;
            }

            switch (mod.Operator)
            {
                case BoolOperatorType.SetTrue: v.BoolValue = true; break;
                case BoolOperatorType.SetFalse: v.BoolValue = false; break;
                case BoolOperatorType.Toggle: v.BoolValue = !v.BoolValue; break;
            }

            GoToNextNode(mod.Guid);
        }

        private void NavigateToConditionResult(DialogueContext context, string nodeGuid, bool result)
        {
            var nextLinks = context.Container.NodeLinks.Where(l => l.BaseNodeGuid == nodeGuid).ToList();
            foreach (var link in nextLinks)
            {
                if ((link.PortName == "True" && result) || (link.PortName == "False" && !result))
                {
                    context.CurrentNode = context.GetNodeByGuid(link.TargetNodeGuid);
                    ProcessNextNode(); return;
                }
            }
            context.CurrentNode = null;
        }

        // === SET BACKGROUND WITH CROSSFADE ===

        private async void ProcessSetBackground(SetBackgroundNodeData nodeData)
        {
            if (novellUIController == null)
            {
                Debug.LogError("[SetBackground] NovellUiController не назначен!");
                GoToNextNode(nodeData.Guid);
                return;
            }

            string address = ResolveBackgroundAddress(nodeData);
            if (string.IsNullOrEmpty(address))
            {
                Debug.LogWarning("[SetBackground] Не удалось определить адрес фона.");
                GoToNextNode(nodeData.Guid);
                return;
            }

            await novellUIController.SetBackgroundWithCrossfadeAsync(address);
            GoToNextNode(nodeData.Guid);
        }

        private string ResolveBackgroundAddress(SetBackgroundNodeData nodeData)
        {
            if (!string.IsNullOrEmpty(nodeData.SpritePath))
                return nodeData.SpritePath;

            if (!string.IsNullOrEmpty(nodeData.SpriteGuid) && ProjectAssetCache.Instance != null)
            {
                var map = ProjectAssetCache.Instance.GetAsset<ProjectGuidMap>("Config/ProjectGuidMap");
                if (map != null && map.TryGetAddress(nodeData.SpriteGuid, out var address))
                    return address;
            }
            return null;
        }

        private void ProcessClearBackground(ClearBackgroundNodeData nodeData)
        {
            if (novellUIController == null)
            {
                Debug.LogError("[ClearBackground] NovellUiController не назначен!");
                GoToNextNode(nodeData.Guid);
                return;
            }

            novellUIController.ClearBackground();
            Debug.Log("[ClearBackground] Фон очищен");
            GoToNextNode(nodeData.Guid);
        }

        // === SHOW SPRITE WITH POOL ===

        private async void ProcessShowSpriteInSlot(ShowSpriteInSlotNodeData nodeData)
        {
            if (novellUIController == null) { GoToNextNode(nodeData.Guid); return; }
            if (string.IsNullOrEmpty(nodeData.SpriteAddress)) { GoToNextNode(nodeData.Guid); return; }
            Sprite sprite = null;
            string address = nodeData.SpriteAddress;
            if (_spritePool != null)
            {
                sprite = await _resourceProvider.LoadSpriteByPathAsync(address);
            }
            else
            {
                Debug.LogWarning("[ShowSpriteInSlot] SpritePool не установлен. Fallback на прямую загрузку.");
                if (_resourceProvider != null)
                    sprite = await _resourceProvider.LoadSpriteByPathAsync(address);
            }
            if (sprite == null)
            {
                Debug.LogError($"[ShowSpriteInSlot] Failed to load sprite: {address}");
                GoToNextNode(nodeData.Guid);
                return;
            }
            Sprite finalSprite = sprite;
            if (nodeData.HasColorCorrection)
            {
                finalSprite = DialogueSystem.SpriteColorCorrection.ApplyColorCorrection(
                    sprite, nodeData.Hue, nodeData.Saturation, nodeData.Brightness);
            }
            bool instantMode = IsFastForwardActive;
            string charId = nodeData.CharacterGuid;
            if (nodeData.DisplayMode == SpriteDisplayMode.Solo)
            {
                novellUIController.ClearAllCharacters();
                novellUIController.SetSoloSprite(finalSprite, nodeData.Flipped, instantMode, nodeData.HeightScale);
                novellUIController.SetCharacterInSlot(-1, charId);
                _spritePool?.Pin("solo");
            }
            else
            {
                novellUIController.ClearSoloSlot();
                int slot = Mathf.Clamp(nodeData.SlotIndex, 0, 3);
                novellUIController.SetCharacterSprite(slot, finalSprite, 0, nodeData.Flipped, instantMode, nodeData.HeightScale);
                novellUIController.SetCharacterInSlot(slot, charId);
                _spritePool?.Pin($"slot_{slot}");
            }
            Debug.Log($"[ShowSpriteInSlot] Applied {nodeData.DisplayMode} sprite '{finalSprite.name}' to slot {(nodeData.DisplayMode == SpriteDisplayMode.Solo ? "Solo" : nodeData.SlotIndex)} (Instant: {instantMode})");
            GoToNextNode(nodeData.Guid);
        }

        private static string SanitizeSpeakerName(string rawName)
        {
            if (string.IsNullOrEmpty(rawName))
                return rawName;

            const string suffixRu = " (мысли)";
            const string suffixEn = " (thoughts)";
            const string suffixNoSpaceRu = "(мысли)";
            const string suffixNoSpaceEn = "(thoughts)";

            string lower = rawName.ToLowerInvariant();

            if (lower.EndsWith(suffixRu))
                return rawName.Substring(0, rawName.Length - suffixRu.Length).Trim();
            if (lower.EndsWith(suffixEn))
                return rawName.Substring(0, rawName.Length - suffixEn.Length).Trim();
            if (lower.EndsWith(suffixNoSpaceRu))
                return rawName.Substring(0, rawName.Length - suffixNoSpaceRu.Length).Trim();
            if (lower.EndsWith(suffixNoSpaceEn))
                return rawName.Substring(0, rawName.Length - suffixNoSpaceEn.Length).Trim();

            return rawName;
        }

        private void ProcessSubDialogueNode(SubDialogueNodeData nodeData)
            => StartCoroutine(LoadAndProcessSubDialogueAsync(nodeData));

        private IEnumerator LoadAndProcessSubDialogueAsync(SubDialogueNodeData nodeData)
        {
            DialogueContainer subDialogue = null;

            if (!string.IsNullOrEmpty(nodeData.SubDialogueGuid))
            {
                var loadTask = _resourceProvider.LoadDialogueByGuidAsync(nodeData.SubDialogueGuid);
                while (!loadTask.IsCompleted) yield return null;
                subDialogue = loadTask.Result;
            }

            if (subDialogue == null && !string.IsNullOrEmpty(nodeData.SubDialoguePath))
            {
                var loadTask = _resourceProvider.LoadDialogueByPathAsync(nodeData.SubDialoguePath);
                while (!loadTask.IsCompleted) yield return null;
                subDialogue = loadTask.Result;
            }

            if (subDialogue == null)
            {
                Debug.LogError($"SubDialogueNode: Не удалось загрузить диалог по GUID {nodeData.SubDialogueGuid} или пути {nodeData.SubDialoguePath}");
                GoToNextNode(nodeData.Guid);
                yield break;
            }

            var subContext = new DialogueContext(subDialogue);
            foreach (var prop in subDialogue.IntExposedProperties)
                subContext.IntVariables[prop.PropertyName] = prop.IntValue;
            foreach (var prop in subDialogue.StringExposedProperties)
                subContext.StringVariables[prop.PropertyName] = prop.StringValue;
            subContext.BuildNodeCache();
            subContext.CurrentNode = subDialogue.EntryNodeData;
            dialogueStack.Push(subContext);
            Debug.Log($"[SubDialogue] Запуск поддиалога: {subDialogue.name}");
            ProcessNextNode();
        }

        private void ProcessPauseNode(PauseNodeData pauseNode)
            => StartCoroutine(DelayedGoToNextNode(pauseNode));

        private IEnumerator DelayedGoToNextNode(string nextNodeGuid, float delay = -1f)
        {
            if (delay < 0f)
                delay = defaultMessageDelay;

            if (IsFastForwardActive)
                delay = 0.01f;

            yield return new WaitForSeconds(delay);

            var context = CurrentContext;
            if (context != null && !isWaitingForInput)
            {
                context.CurrentNode = context.GetNodeByGuid(nextNodeGuid);
                ProcessNextNode();
            }
        }

        private void ProcessCharacterButtonPressNode(CharacterButtonPressNodeData nodeData)
        {
            DialogueGlobalSettings.Instance.SetRequireButtonPress(nodeData.RequireButtonPress);
            GoToNextNode(nodeData.Guid);
        }

        private void ProcessTimerNode(TimerNodeData timerNode)
        {
            var context = CurrentContext;
            if (context == null) return;
            var outgoingLinks = context.Container.NodeLinks.Where(l => l.BaseNodeGuid == timerNode.Guid).ToList();
            var optionLinks = outgoingLinks.Where(link => link.PortName == "Options")
                .Select(link => context.GetNodeByGuid(link.TargetNodeGuid))
                .Where(node => node is OptionNodeData or OptionNodeImageData).ToList();
            string timeoutTargetGuid = null;
            var timeoutLink = outgoingLinks.FirstOrDefault(l => l.PortName == "Timeout");
            if (timeoutLink != null)
                timeoutTargetGuid = timeoutLink.TargetNodeGuid;
            currentOptions.Clear();
            foreach (var optNode in optionLinks)
            {
                string text = "Изображение";
                string nextGuid = null;
                if (optNode is OptionNodeData optionNode)
                {
                    text = !string.IsNullOrEmpty(optionNode.ResponseText) ? optionNode.ResponseText : "Неизвестный вариант";
                    var nextLink = context.Container.NodeLinks.FirstOrDefault(l => l.BaseNodeGuid == optionNode.Guid);
                    if (nextLink != null) nextGuid = nextLink.TargetNodeGuid;
                }
                else if (optNode is OptionNodeImageData)
                {
                    var nextLink = context.Container.NodeLinks.FirstOrDefault(l => l.BaseNodeGuid == ((OptionNodeImageData)optNode).Guid);
                    if (nextLink != null) nextGuid = nextLink.TargetNodeGuid;
                }
                if (nextGuid != null)
                    currentOptions.Add(new OptionData { Text = text, NextNodeGuid = nextGuid });
            }
            if (currentOptions.Count > 0)
            {
                string[] options = currentOptions.Select(o => o.Text).ToArray();
                StartCoroutine(ShowOptionsWithDelay(options));
            }
            else
            {
                Debug.LogError("No valid options found for TimerNode");
                if (!string.IsNullOrEmpty(timeoutTargetGuid))
                {
                    context.CurrentNode = context.GetNodeByGuid(timeoutTargetGuid);
                    ProcessNextNode();
                }
                else
                    context.CurrentNode = null;
            }
        }

        private void ProcessRandomBranchNode(RandomBranchNodeData randomBranchNode)
        {
            var context = CurrentContext;
            if (context == null) return;
            if (randomBranchNode.Variants.Count == 0)
            {
                Debug.LogError($"RandomBranchNode {randomBranchNode.Guid} has no variants");
                context.CurrentNode = null;
                return;
            }
            float totalWeight = randomBranchNode.Variants.Sum(v => v.WeightPercent);
            string selectedPort = "";
            if (totalWeight <= 0f)
                selectedPort = randomBranchNode.Variants[0].PortName;
            else
            {
                float pick = (float)random.NextDouble() * totalWeight;
                float current = 0f;
                foreach (var variant in randomBranchNode.Variants)
                {
                    current += variant.WeightPercent;
                    if (pick <= current)
                    {
                        selectedPort = variant.PortName;
                        break;
                    }
                }
            }
            var outgoingLinks = context.Container.NodeLinks
                .Where(l => l.BaseNodeGuid == randomBranchNode.Guid && l.PortName == selectedPort).ToList();
            if (outgoingLinks.Count > 0)
            {
                context.CurrentNode = context.GetNodeByGuid(outgoingLinks.First().TargetNodeGuid);
                ProcessNextNode();
            }
            else
            {
                Debug.LogWarning($"RandomBranchNode has no connection for port {selectedPort}");
                context.CurrentNode = null;
            }
        }

        private void ProcessSpeechRandNode(SpeechRandNodeData speechRandNode)
        {
            CharacterData speaker = null;
            if (!string.IsNullOrEmpty(speechRandNode.SpeakerName))
                speaker = CharacterManager.Instance?.GetCharacter(speechRandNode.SpeakerName);

            string selectedText = "";
            if (speechRandNode.Variants.Count > 0)
            {
                float totalWeight = speechRandNode.Variants.Sum(v => v.WeightPercent);
                if (totalWeight <= 0f)
                    selectedText = speechRandNode.Variants[0].Text;
                else
                {
                    float pick = (float)random.NextDouble() * totalWeight;
                    float current = 0f;
                    foreach (var v in speechRandNode.Variants)
                    {
                        current += v.WeightPercent;
                        if (pick <= current)
                        {
                            selectedText = DialogueVariableProcessor.ProcessText(v.Text, speaker, CurrentContext);
                            break;
                        }
                    }
                }
            }

            Sprite avatar = speaker?.Icon;
            string senderName = SanitizeSpeakerName(speaker?.FirstName ?? "Unknown");
            chatUIController.SendIncomeMessage(selectedText, senderName, avatar);
            ProcessOptionsAfterSpeechNode(speechRandNode);
        }

        private void ProcessEntryNode(EntryNodeData entryNode)
        {
            var context = CurrentContext;
            if (context == null) return;
            var nextLink = context.Container.NodeLinks.FirstOrDefault(l => l.BaseNodeGuid == entryNode.Guid);
            if (nextLink != null)
            {
                context.CurrentNode = context.GetNodeByGuid(nextLink.TargetNodeGuid);
                ProcessNextNode();
            }
            else
                context.CurrentNode = null;
        }

        private void ProcessSpeechNode(SpeechNodeData speechNode)
        {
            var context = CurrentContext;
            if (context == null) return;

            if (speechNode.NodeType == "SpeechNodeAudio" && currentChatIndex != 0)
            {
                GoToNextNode(speechNode.Guid);
                return;
            }

            CharacterData speaker = GetCharacterByName(speechNode.SpeakerName);
            if (speaker == null)
            {
                Debug.LogError($"SpeechNode '{speechNode.Guid}' has no valid speaker");
                return;
            }

            string messageText = DialogueVariableProcessor.ProcessText(speechNode.DialogueText, speaker, CurrentContext);
            _isAdvanceInputBlocking = DialogueGlobalSettings.Instance.RequireButtonPress;
            _advanceInputReceived = false;
            _skipMessageWait = false;

            if (chatUIController != null) chatUIController.SetAdvanceInputEnabled(true);
            if (novellUIController != null) novellUIController.SetAdvanceInputEnabled(true);

            int delayMs = _isAdvanceInputBlocking ? 0 : (1000 + CalculateMessageDelay(messageText));
            string displayName = SanitizeSpeakerName(speaker.FirstName);

            if (currentChatIndex == 0)
                chatUIController.SendIncomeMessage(messageText, displayName, speaker.Icon, delayMs);
            else if (currentChatIndex == 1)
                novellUIController.Say(messageText, displayName, speaker.NameColor);

            StartCoroutine(WaitForMessageDisplayThenProcessOptions(speechNode, delayMs));
        }

        private IEnumerator WaitForMessageDisplayThenProcessOptions(BaseNodeData node, int totalDelayMs)
        {
            if (IsFastForwardActive && !_isAdvanceInputBlocking)
            {
                yield return new WaitForSeconds(0.02f);
                if (chatUIController != null) chatUIController.SetAdvanceInputEnabled(false);
                if (novellUIController != null) novellUIController.SetAdvanceInputEnabled(false);
                ProcessOptionsAfterSpeechNode(node);
                yield break;
            }

            float waitTime = totalDelayMs / 1000f + 0.2f;
            float elapsed = 0f;

            if (_isAdvanceInputBlocking)
            {
                while (!_advanceInputReceived)
                    yield return null;
                _advanceInputReceived = false;
            }
            else
            {
                while (elapsed < waitTime)
                {
                    if (_skipMessageWait || _advanceInputReceived)
                        break;
                    elapsed += Time.unscaledDeltaTime;
                    yield return null;
                }
            }

            if (chatUIController != null) chatUIController.SetAdvanceInputEnabled(false);
            if (novellUIController != null) novellUIController.SetAdvanceInputEnabled(false);
            ProcessOptionsAfterSpeechNode(node);
        }

        private void ProcessOptionsAfterSpeechNode(BaseNodeData node)
        {
            var context = CurrentContext;
            if (context == null) return;

            var outgoingLinks = context.Container.NodeLinks.Where(l => l.BaseNodeGuid == node.Guid).ToList();
            var optionLinks = outgoingLinks.Where(link =>
            {
                var target = context.GetNodeByGuid(link.TargetNodeGuid);
                return target is OptionNodeData || target is OptionNodeImageData;
            }).ToList();

            if (optionLinks.Any())
            {
                if (currentChatIndex == 1) novellUIController?.ClearAllOptions();
                else chatUIController?.ClearAllOptions();

                currentOptions.Clear();
                foreach (var linkToOption in optionLinks)
                {
                    var optionNode = context.GetNodeByGuid(linkToOption.TargetNodeGuid);
                    if (optionNode == null) continue;

                    string text = "Изображение";
                    string nextGuid = null;

                    if (optionNode is OptionNodeData optNode)
                    {
                        text = !string.IsNullOrEmpty(optNode.ResponseText) ? optNode.ResponseText : "Неизвестный вариант";
                        var optionNextLink = context.Container.NodeLinks.FirstOrDefault(l => l.BaseNodeGuid == optNode.Guid);
                        if (optionNextLink != null) nextGuid = optionNextLink.TargetNodeGuid;
                    }
                    else if (optionNode is OptionNodeImageData)
                    {
                        var optionNextLink = context.Container.NodeLinks.FirstOrDefault(l => l.BaseNodeGuid == ((OptionNodeImageData)optionNode).Guid);
                        if (optionNextLink != null) nextGuid = optionNextLink.TargetNodeGuid;
                    }

                    if (nextGuid != null)
                        currentOptions.Add(new OptionData { Text = text, NextNodeGuid = nextGuid });
                }

                if (currentOptions.Count > 0)
                {
                    string[] options = currentOptions.Select(o => o.Text).ToArray();
                    StartCoroutine(ShowOptionsWithDelay(options, skipDelay: _isAdvanceInputBlocking));
                    return;
                }
                else
                {
                    Debug.LogError("Нет валидных вариантов!");
                    context.CurrentNode = null;
                    return;
                }
            }
            var speechLinks = outgoingLinks.Where(link =>
            {
                var target = context.GetNodeByGuid(link.TargetNodeGuid);
                return target is SpeechNodeData || target is SpeechNodeImageData;
            }).ToList();
            if (speechLinks.Any())
            {
                string nextGuid = speechLinks.First().TargetNodeGuid;
                StartCoroutine(DelayedGoToNextNode(nextGuid));
                return;
            }
            var nextLinearLink = outgoingLinks.FirstOrDefault();
            if (nextLinearLink != null)
            {
                context.CurrentNode = context.GetNodeByGuid(nextLinearLink.TargetNodeGuid);
                ProcessNextNode();
            }
            else
                context.CurrentNode = null;
        }

        private void ProcessSpeechImageNode(SpeechNodeImageData speechImageNode)
        {
            if (currentChatIndex != 0)
            {
                GoToNextNode(speechImageNode.Guid);
                return;
            }

            var context = CurrentContext;
            if (context == null) return;

            CharacterData speaker = GetCharacterByName(speechImageNode.SpeakerName);
            if (speaker == null)
            {
                Debug.LogError($"SpeechImageNode '{speechImageNode.Guid}' has no valid speaker");
                return;
            }

            _isAdvanceInputBlocking = DialogueGlobalSettings.Instance.RequireButtonPress;
            _advanceInputReceived = false;
            _skipMessageWait = false;

            if (chatUIController != null) chatUIController.SetAdvanceInputEnabled(true);
            if (novellUIController != null) novellUIController.SetAdvanceInputEnabled(true);

            StartCoroutine(LoadAndProcessSpeechImageAsync(speechImageNode, speaker));
        }

        private IEnumerator LoadAndProcessSpeechImageAsync(SpeechNodeImageData speechImageNode, CharacterData speaker)
        {
            Sprite imageSprite = null;
            if (!string.IsNullOrEmpty(speechImageNode.ImageSpriteGuid))
            {
                var loadTask = _resourceProvider.LoadSpriteByGuidAsync(speechImageNode.ImageSpriteGuid);
                while (!loadTask.IsCompleted) yield return null;
                imageSprite = loadTask.Result;
            }

            if (imageSprite == null && !string.IsNullOrEmpty(speechImageNode.ImageSpritePath))
            {
                var loadTask = _resourceProvider.LoadSpriteByPathAsync(speechImageNode.ImageSpritePath);
                while (!loadTask.IsCompleted) yield return null;
                imageSprite = loadTask.Result;
            }

            if (imageSprite != null)
            {
                string displayName = SanitizeSpeakerName(speaker.FirstName);
                chatUIController.SendIncomeMessageImage(imageSprite, displayName, speaker.Icon);
            }
            else
            {
                Debug.LogError($"Не удалось загрузить изображение для SpeechImageNode '{speechImageNode.Guid}'");
                string displayName = SanitizeSpeakerName(speaker.FirstName);
                chatUIController.SendIncomeMessage("Изображение не найдено", displayName, speaker.Icon);
            }

            ProcessOptionsAfterSpeechImageNode(speechImageNode);
        }

        private void ProcessOptionsAfterSpeechImageNode(SpeechNodeImageData speechImageNode)
        {
            var context = CurrentContext;
            if (context == null) return;
            var outgoingLinks = context.Container.NodeLinks.Where(l => l.BaseNodeGuid == speechImageNode.Guid).ToList();
            var optionLinks = outgoingLinks.Where(link =>
            {
                var target = context.GetNodeByGuid(link.TargetNodeGuid);
                return target is OptionNodeData || target is OptionNodeImageData;
            }).ToList();
            if (optionLinks.Any())
            {
                chatUIController.ClearAllOptions();
                currentOptions.Clear();
                foreach (var linkToOption in optionLinks)
                {
                    var optionNode = context.GetNodeByGuid(linkToOption.TargetNodeGuid);
                    if (optionNode == null) continue;
                    string text = "Изображение";
                    string nextGuid = null;
                    if (optionNode is OptionNodeData optNode)
                    {
                        text = !string.IsNullOrEmpty(optNode.ResponseText) ? optNode.ResponseText : "Неизвестный вариант";
                        var optionNextLink = context.Container.NodeLinks.FirstOrDefault(l => l.BaseNodeGuid == optNode.Guid);
                        if (optionNextLink != null) nextGuid = optionNextLink.TargetNodeGuid;
                    }
                    else if (optionNode is OptionNodeImageData)
                    {
                        var optionNextLink = context.Container.NodeLinks.FirstOrDefault(l => l.BaseNodeGuid == ((OptionNodeImageData)optionNode).Guid);
                        if (optionNextLink != null) nextGuid = optionNextLink.TargetNodeGuid;
                    }
                    if (nextGuid != null)
                        currentOptions.Add(new OptionData { Text = text, NextNodeGuid = nextGuid });
                }
                if (currentOptions.Count > 0)
                {
                    string[] options = currentOptions.Select(o => o.Text).ToArray();
                    StartCoroutine(ShowOptionsWithDelay(options));
                    return;
                }
                else
                {
                    Debug.LogError("Нет валидных вариантов!");
                    context.CurrentNode = null;
                    return;
                }
            }
            var speechLinks = outgoingLinks.Where(link =>
            {
                var target = context.GetNodeByGuid(link.TargetNodeGuid);
                return target is SpeechNodeData || target is SpeechNodeImageData;
            }).ToList();
            if (speechLinks.Any())
            {
                string nextGuid = speechLinks.First().TargetNodeGuid;
                StartCoroutine(DelayedGoToNextNode(nextGuid));
                return;
            }
            var nextLinearLink = outgoingLinks.FirstOrDefault();
            if (nextLinearLink != null)
            {
                context.CurrentNode = context.GetNodeByGuid(nextLinearLink.TargetNodeGuid);
                ProcessNextNode();
            }
            else
                context.CurrentNode = null;
        }

        private void ProcessOptionNode(OptionNodeData optionNode)
        {
            var context = CurrentContext;
            if (context == null) return;

            currentOptions.Clear();
            var optionLinks = context.Container.NodeLinks.Where(l => l.BaseNodeGuid == optionNode.Guid).ToList();

            foreach (var link in optionLinks)
            {
                var targetNode = context.GetNodeByGuid(link.TargetNodeGuid);
                if (targetNode is OptionNodeData optionTarget)
                {
                    currentOptions.Add(new OptionData
                    {
                        Text = !string.IsNullOrEmpty(optionNode.ResponseText) ? DialogueVariableProcessor.ProcessText(optionNode.ResponseText, null, CurrentContext) : "Неизвестный вариант",
                        NextNodeGuid = link.TargetNodeGuid
                    });
                }
                else if (targetNode is OptionNodeImageData)
                {
                    currentOptions.Add(new OptionData { Text = "Изображение", NextNodeGuid = link.TargetNodeGuid });
                }
            }

            if (currentOptions.Count > 0)
            {
                string[] options = currentOptions.Select(o => o.Text).ToArray();
                StartCoroutine(ShowOptionsWithDelay(options));
                _pendingOptionNode = optionNode;
            }
            else
            {
                var nextLink = context.Container.NodeLinks.FirstOrDefault(l => l.BaseNodeGuid == optionNode.Guid);
                if (nextLink != null)
                {
                    context.CurrentNode = context.GetNodeByGuid(nextLink.TargetNodeGuid);
                    ProcessNextNode();
                }
                else
                {
                    context.CurrentNode = null;
                }
            }
        }

        private void ProcessOptionImageNode(OptionNodeImageData optionImageNode)
        {
            var context = CurrentContext;
            if (context == null) return;
            currentOptions.Clear();
            var optionLinks = context.Container.NodeLinks.Where(l => l.BaseNodeGuid == optionImageNode.Guid).ToList();
            foreach (var link in optionLinks)
            {
                var targetNode = context.GetNodeByGuid(link.TargetNodeGuid);
                if (targetNode is OptionNodeData optionTarget)
                {
                    currentOptions.Add(new OptionData
                    {
                        Text = !string.IsNullOrEmpty(optionTarget.ResponseText) ? optionTarget.ResponseText : "Вариант ответа",
                        NextNodeGuid = link.TargetNodeGuid
                    });
                }
                else if (targetNode is OptionNodeImageData)
                {
                    currentOptions.Add(new OptionData { Text = "Изображение", NextNodeGuid = link.TargetNodeGuid });
                }
            }
            if (currentOptions.Count > 0)
            {
                string[] options = currentOptions.Select(o => o.Text).ToArray();
                StartCoroutine(ShowOptionsWithDelay(options));
                _pendingOptionImageNode = optionImageNode;
            }
            else
            {
                Debug.LogWarning($"No options found for OptionNodeImage {optionImageNode.Guid}");
                var nextLink = context.Container.NodeLinks.FirstOrDefault(l => l.BaseNodeGuid == optionImageNode.Guid);
                if (nextLink != null)
                {
                    context.CurrentNode = context.GetNodeByGuid(nextLink.TargetNodeGuid);
                    ProcessNextNode();
                }
                else
                    context.CurrentNode = null;
            }
        }

        private IEnumerator ShowOptionsWithDelay(string[] options, bool skipDelay = false)
        {
            isWaitingForInput = true;
            if (chatUIController != null) chatUIController.SetAdvanceInputEnabled(false);
            if (novellUIController != null) novellUIController.SetAdvanceInputEnabled(false);

            float actualDelay = (skipDelay || IsFastForwardActive) ? 0f : optionsDelay;
            yield return new WaitForSeconds(actualDelay);

            CUL.Success($"[ПОИСК КНОПОК] Пытаюсь показать {options.Length} кнопок. Чат индекс: {currentChatIndex}");
            if (currentChatIndex == 1)
            {
                novellUIController?.ClearSpeakerName();
                novellUIController?.ClearAllOptions();
                novellUIController?.ShowOptions(options);
            }
            else
            {
                chatUIController?.ClearAllOptions();
                chatUIController?.ShowOptions(options);
            }

            yield return new WaitUntil(() => !isWaitingForInput);
        }

        private void ProcessIntCondition(IntConditionNodeData intCondition)
        {
            var context = CurrentContext;
            if (context == null) return;
            bool conditionResult = ConditionHandler.EvaluateIntCondition(intCondition, context.IntVariables);
            var nextLinks = context.Container.NodeLinks.Where(l => l.BaseNodeGuid == intCondition.Guid).ToList();
            foreach (var link in nextLinks)
            {
                if (link.PortName == "True" && conditionResult)
                {
                    context.CurrentNode = context.GetNodeByGuid(link.TargetNodeGuid);
                    ProcessNextNode();
                    return;
                }
                else if (link.PortName == "False" && !conditionResult)
                {
                    context.CurrentNode = context.GetNodeByGuid(link.TargetNodeGuid);
                    ProcessNextNode();
                    return;
                }
            }
            Debug.LogWarning($"Не найден подходящий выход для условия IntConditionNode {intCondition.Guid}");
            context.CurrentNode = null;
        }

        private void ProcessStringCondition(StringConditionNodeData stringCondition)
        {
            var context = CurrentContext;
            if (context == null) return;
            bool conditionResult = ConditionHandler.EvaluateStringCondition(stringCondition, context.StringVariables);
            var nextLinks = context.Container.NodeLinks.Where(l => l.BaseNodeGuid == stringCondition.Guid).ToList();
            foreach (var link in nextLinks)
            {
                if (link.PortName == "True" && conditionResult)
                {
                    context.CurrentNode = context.GetNodeByGuid(link.TargetNodeGuid);
                    ProcessNextNode();
                    return;
                }
                else if (link.PortName == "False" && !conditionResult)
                {
                    context.CurrentNode = context.GetNodeByGuid(link.TargetNodeGuid);
                    ProcessNextNode();
                    return;
                }
            }
            Debug.LogWarning($"Не найден подходящий выход для условия StringConditionNode {stringCondition.Guid}");
            context.CurrentNode = null;
        }

        private void ProcessModifyIntNode(ModifyIntNodeData modifyNode)
        {
            var context = CurrentContext;
            if (context == null) return;
            if (!context.IntVariables.ContainsKey(modifyNode.SelectedProperty))
            {
                Debug.LogError($"Переменная {modifyNode.SelectedProperty} не найдена");
                context.CurrentNode = null;
                return;
            }
            switch (modifyNode.Operator)
            {
                case OperatorType.Set:
                    context.IntVariables[modifyNode.SelectedProperty] = modifyNode.Value;
                    break;
                case OperatorType.Add:
                    context.IntVariables[modifyNode.SelectedProperty] += modifyNode.Value;
                    break;
                case OperatorType.Subtract:
                    context.IntVariables[modifyNode.SelectedProperty] -= modifyNode.Value;
                    break;
                case OperatorType.Multiply:
                    context.IntVariables[modifyNode.SelectedProperty] *= modifyNode.Value;
                    break;
                case OperatorType.Divide:
                    if (modifyNode.Value != 0)
                        context.IntVariables[modifyNode.SelectedProperty] /= modifyNode.Value;
                    else
                        Debug.LogWarning("Деление на ноль в ModifyIntNode");
                    break;
                case OperatorType.Increment:
                    context.IntVariables[modifyNode.SelectedProperty]++;
                    break;
                case OperatorType.Decrement:
                    context.IntVariables[modifyNode.SelectedProperty]--;
                    break;
            }
            var nextLink = context.Container.NodeLinks.FirstOrDefault(l => l.BaseNodeGuid == modifyNode.Guid);
            if (nextLink != null)
            {
                context.CurrentNode = context.GetNodeByGuid(nextLink.TargetNodeGuid);
                ProcessNextNode();
            }
            else
                context.CurrentNode = null;
        }

        private void ProcessEndNode(EndNodeData endNode)
        {
            var context = CurrentContext;
            if (context == null) return;

            if (dialogueStack.Count > 1)
            {
                Debug.Log($"[SubDialogue] Завершение поддиалога: {context.Container.name} (End: {endNode.DialogueEndName})");
                string returnPortName = !string.IsNullOrEmpty(endNode.DialogueEndName)
                    ? endNode.DialogueEndName
                    : endNode.Guid;

                dialogueStack.Pop();
                var parentContext = CurrentContext;

                if (parentContext != null && parentContext.CurrentNode is SubDialogueNodeData subNode)
                {
                    var nextLink = parentContext.Container.NodeLinks
                        .FirstOrDefault(l => l.BaseNodeGuid == subNode.Guid && l.PortName == returnPortName);

                    if (nextLink != null)
                    {
                        Debug.Log($"[SubDialogue] Возврат в родительский граф через порт: {returnPortName}");
                        parentContext.CurrentNode = parentContext.GetNodeByGuid(nextLink.TargetNodeGuid);
                        ProcessNextNode();
                    }
                    else
                    {
                        Debug.LogWarning($"[SubDialogue] Не найдена связь для порта {returnPortName} в узле {subNode.Guid}");
                        parentContext.CurrentNode = null;
                    }
                }
            }
            else
            {
                dialogueStack.Pop();

                if (string.IsNullOrEmpty(endNode.NextDialogueName))
                {
                    chatUIController.SendIncomeMessage("Диалог завершен", "System");
                    context.CurrentNode = null;
                    endDialogueEvent?.Invoke();
                }
                else StartCoroutine(LoadAndStartNextDialogueAsync(endNode));
            }
        }

        private IEnumerator LoadAndStartNextDialogueAsync(EndNodeData endNode)
        {
            var loadTask = _resourceProvider.LoadDialogueByPathAsync(endNode.NextDialogueName);
            while (!loadTask.IsCompleted) yield return null;

            DialogueContainer nextDialogue = loadTask.Result;

            if (nextDialogue != null)
            {
                StartDialogue(nextDialogue);
            }
            else
            {
                Debug.LogError($"Диалог {endNode.NextDialogueName} не найден");
                var context = CurrentContext;
                if (context != null) context.CurrentNode = null;
                endDialogueEvent?.Invoke();
            }
        }

        private void HandleOptionSelection(int index, string optionText)
        {
            var context = CurrentContext;
            if (context == null || !isWaitingForInput || index < 0 || index >= currentOptions.Count)
                return;

            isWaitingForInput = false;

            if (currentChatIndex == 0)
            {
                chatUIController.SendUserMessage(optionText);
                chatUIController.ClearAllOptions();
            }
            else if (currentChatIndex == 1)
            {
                novellUIController?.ClearAllOptions();
            }

            string nextNodeGuid = currentOptions[index].NextNodeGuid;
            context.CurrentNode = context.GetNodeByGuid(nextNodeGuid);

            if (chatUIController != null) chatUIController.SetAdvanceInputEnabled(true);
            if (novellUIController != null) novellUIController.SetAdvanceInputEnabled(true);

            ProcessNextNode();
        }

        private IEnumerator DelayedGoToNextNode(PauseNodeData pauseNode)
        {
            float duration = IsFastForwardActive ? 0.01f : pauseNode.DurationSeconds;
            yield return new WaitForSecondsRealtime(duration);

            var context = CurrentContext;
            if (context != null)
            {
                var nextLink = context.Container.NodeLinks.FirstOrDefault(l => l.BaseNodeGuid == pauseNode.Guid);
                if (nextLink != null)
                {
                    context.CurrentNode = context.GetNodeByGuid(nextLink.TargetNodeGuid);
                    ProcessNextNode();
                }
                else
                    context.CurrentNode = null;
            }
        }

        private void GoToNextNode(string currentGuid)
        {
            var context = CurrentContext;
            if (context == null) return;
            var nextLink = context.Container.NodeLinks.FirstOrDefault(l => l.BaseNodeGuid == currentGuid);
            if (nextLink != null)
            {
                context.CurrentNode = context.GetNodeByGuid(nextLink.TargetNodeGuid);
                ProcessNextNode();
            }
            else
                context.CurrentNode = null;
        }

        public void ResetDialogue()
        {
            StopAllCoroutines();
            RestoreOriginalGlobalSettings();
            dialogueStack.Clear();
            currentOptions.Clear();
            isWaitingForInput = false;
            _advanceInputReceived = false;
            _skipMessageWait = false;
            _isWaitingForPhoneClose = false;
            _pendingPhoneCloseNodeGuid = string.Empty;
            endDialogueEvent?.Invoke();

            if (chatUIController != null)
                chatUIController.ClearAllMessages();
        }

        private void RestoreOriginalGlobalSettings()
            => DialogueGlobalSettings.Instance.RequireButtonPress = _originalRequireButtonPress;

        private CharacterData GetCharacterByName(string characterName)
        {
            if (string.IsNullOrEmpty(characterName)) return null;

            var character = CharacterManager.Instance?.GetCharacter(characterName);
            if (character != null) return character;

            var allCharacters = ProjectAssetCache.Instance.GetAssetsOfType<CharacterData>();
            var found = allCharacters.FirstOrDefault(c => c.name.Contains(characterName, StringComparison.OrdinalIgnoreCase));

            if (found == null)
            {
                Debug.LogWarning($"[DialogueManager] Персонаж '{characterName}' не найден в кэше. Проверь Addressables!");
            }

            return found;
        }

        private void ProcessCharacterIntCondition(CharacterIntConditionNodeData condition)
        {
            var context = CurrentContext;
            if (context == null) return;

            if (!TryGetCharacterAndVariable(condition.CharacterName, condition.SelectedVariable, out var character, out var variable))
            {
                context.CurrentNode = null;
                return;
            }

            bool result = false;
            switch (condition.Comparison)
            {
                case ComparisonType.Equal: result = variable.Value == condition.CompareValue; break;
                case ComparisonType.NotEqual: result = variable.Value != condition.CompareValue; break;
                case ComparisonType.Greater: result = variable.Value > condition.CompareValue; break;
                case ComparisonType.Less: result = variable.Value < condition.CompareValue; break;
                case ComparisonType.GreaterOrEqual: result = variable.Value >= condition.CompareValue; break;
                case ComparisonType.LessOrEqual: result = variable.Value <= condition.CompareValue; break;
            }

            var nextLinks = context.Container.NodeLinks.Where(l => l.BaseNodeGuid == condition.Guid).ToList();
            foreach (var link in nextLinks)
            {
                if ((link.PortName == "True" && result) || (link.PortName == "False" && !result))
                {
                    context.CurrentNode = context.GetNodeByGuid(link.TargetNodeGuid);
                    ProcessNextNode();
                    return;
                }
            }

            Debug.LogWarning($"No matching output for CharacterIntConditionNode {condition.Guid}");
            context.CurrentNode = null;
        }

        private void ProcessCharacterModifyInt(CharacterModifyIntNodeData modify)
        {
            var context = CurrentContext;
            if (context == null) return;

            if (!TryGetCharacterAndVariable(modify.CharacterName, modify.SelectedVariable, out var character, out var variable))
            {
                context.CurrentNode = null;
                return;
            }

            switch (modify.Operator)
            {
                case OperatorType.Set: variable.Value = modify.Value; break;
                case OperatorType.Add: variable.Value += modify.Value; break;
                case OperatorType.Subtract: variable.Value -= modify.Value; break;
                case OperatorType.Multiply: variable.Value *= modify.Value; break;
                case OperatorType.Divide:
                    if (modify.Value != 0) variable.Value /= modify.Value;
                    else Debug.LogWarning("[DialogueManager] Division by zero.");
                    break;
                case OperatorType.Increment: variable.Value++; break;
                case OperatorType.Decrement: variable.Value--; break;
            }

            var nextLink = context.Container.NodeLinks.FirstOrDefault(l => l.BaseNodeGuid == modify.Guid);
            if (nextLink != null)
            {
                context.CurrentNode = context.GetNodeByGuid(nextLink.TargetNodeGuid);
                ProcessNextNode();
            }
            else
            {
                context.CurrentNode = null;
            }
        }

        private bool TryGetCharacterAndVariable(string characterName, string variableName, out CharacterData character, out CharacterVariable variable)
        {
            character = null;
            variable = null;

            if (CharacterManager.Instance == null)
            {
                Debug.LogError("[DialogueManager] CharacterManager.Instance is NULL.");
                return false;
            }

            character = CharacterManager.Instance.GetCharacter(characterName);
            if (character == null)
            {
                Debug.LogError($"[DialogueManager] Character '{characterName}' not found.");
                return false;
            }

            if (character.Variables == null)
            {
                Debug.LogError($"[DialogueManager] Character '{characterName}' has a NULL Variables list.");
                return false;
            }

            if (!character.TryGetVariable(variableName, out variable))
            {
                Debug.LogError($"[DialogueManager] Variable '{variableName}' not found on character '{characterName}'.");
                return false;
            }

            return true;
        }


        private void SwitchChat(int targetChatIndex)
        {
            if (targetChatIndex < 0 || targetChatIndex > 1)
            {
                Debug.LogError($"[DialogueManager] Неверный индекс чата: {targetChatIndex}");
                return;
            }

            if (uiManager == null)
            {
                Debug.LogError("[DialogueManager] UIManager не назначен! Не могу переключить чат");
                return;
            }

            currentChatIndex = targetChatIndex;
            Debug.Log($"[DialogueManager] Переключение на чат индекс {targetChatIndex}");

            if (targetChatIndex == 0)
                uiManager.ShowChatUI();
            else if (targetChatIndex == 1)
                uiManager.ShowNovellUI();
        }

        private int CalculateMessageDelay(string messageText)
        {
            if (IsFastForwardActive)
                return FAST_FORWARD_DELAY_MS;

            if (string.IsNullOrEmpty(messageText))
                return (int)(defaultMessageDelay * 1000);

            float charDelay = messageText.Length * 50f;
            float totalDelayMs = defaultMessageDelay * 1000f + charDelay;
            return (int)Mathf.Min(totalDelayMs, 5000f);
        }

        private void SaveOriginalGlobalSettings()
            => _originalRequireButtonPress = DialogueGlobalSettings.Instance.RequireButtonPress;

        private void HandleDialogueAdvanceInput()
        {
            if (isWaitingForInput) return;

            if (_isWaitingForPhoneClose)
            {
                _isWaitingForPhoneClose = false;
                _isAdvanceInputBlocking = false;
                _isClosingPhoneViaScript = true;

                var phoneController = FindAnyObjectByType<Systems.UI.Messenger.PhoneController>();
                if (phoneController != null)
                {
                    phoneController.ClosePhone();
                }

                chatUIController?.SetAdvanceInputEnabled(false);
                novellUIController?.SetAdvanceInputEnabled(false);

                GoToNextNode(_pendingPhoneCloseNodeGuid);
                return;
            }

            if (_isAdvanceInputBlocking)
                _advanceInputReceived = true;
            else
            {
                _skipMessageWait = true;
                _advanceInputReceived = true;
            }
        }
    }
}
