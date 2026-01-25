using DialogueSystem;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UI.MobilePhoneMessager;
using UI.NovellScreen;
using UnityEditor;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Управляет выполнением диалогов в реальном времени, интегрированный с ChatUIController
/// </summary>
public class DialogueManager : MonoBehaviour
{
    [Header("Основные настройки")]
    [SerializeField] private DialogueContainer currentDialogue;
    [SerializeField] private UIManager uiManager;
    [Header("ChatUIController")]
    [SerializeField] private ChatUIController chatUIController;
    [SerializeField] private NovellUiController novellUIController;
    [Header("Дополнительные настройки")]
    [SerializeField, Range(0, 1)] private float defaultMessageDelay = 0.5f;
    [SerializeField, Range(0, 150)] private float perCharacterMs = 50;
    [SerializeField, Range(0, 5)] private float optionsDelay = 0.3f; //Delay before displaying the selection options (in seconds)
    [SerializeField] private bool showWaitingAnimation = true; // Show animation of waiting before options appear
    [SerializeField] private List<ChatConfiguration> chatConfigurations = new List<ChatConfiguration>();
    [Header("События")]
    [SerializeField] private UnityEvent startDialogueEvent;
    [SerializeField] private UnityEvent endDialogueEvent;

    private object currentNode;
    private Dictionary<string, int> intVariables = new Dictionary<string, int>();
    private Dictionary<string, string> stringVariables = new Dictionary<string, string>();
    private List<object> visitedNodes = new List<object>();
    private readonly System.Random random = new System.Random();
    private Dictionary<string, bool> _originalButtonPressStates = new Dictionary<string, bool>();
    private int currentChatIndex = 0;
    private bool isWaitingForInput = false;

    // Для обработки опций
    private List<OptionData> currentOptions = new List<OptionData>();
    private OptionNodeData _pendingOptionNode;
    private OptionNodeImageData _pendingOptionImageNode;

    // === ДОБАВЛЕНО: КЭШ НОДОВ ДЛЯ БЫСТРОГО ДОСТУПА ПО GUID ===
    private Dictionary<string, object> nodeCache = new Dictionary<string, object>();

    // Структура для хранения данных опции
    [System.Serializable]
    private class OptionData
    {
        public string Text;
        public string NextNodeGuid;
    }

    [System.Serializable]
    public class ChatConfiguration
    {
        public ChatHandler chatHandler;
    }

    private void Awake()
    {
        // Гарантируем создание CharacterManager при запуске
        if (CharacterManager.Instance == null)
        {
            GameObject managerObject = GameObject.Find("CharacterManager");
            if (managerObject == null)
            {
                managerObject = new GameObject("CharacterManager");
                managerObject.AddComponent<CharacterManager>();
            }
            else
            {
                managerObject.AddComponent<CharacterManager>();
            }
            DontDestroyOnLoad(managerObject);
        }
    }

    private void Start()
    {
        // Проверяем наличие ChatUIController
        if (chatUIController == null)
        {
            Debug.LogError("ChatUIController не назначен в инспекторе!");
            return;
        }

        // Подписываемся на события ChatUIController
        chatUIController.OnOptionSelected += HandleOptionSelection;

        // Проверяем, что хотя бы один ChatHandler настроен
        if (chatConfigurations.Count == 0)
        {
            Debug.LogWarning("No ChatHandlers configured in DialogueManager. Chat switching will not work.");
        }

        // Запускаем диалог, если он назначен
        if (currentDialogue != null)
        {
            StartDialogue(currentDialogue);
        }
    }

    private void OnDestroy()
    {
        // Отписываемся от событий при уничтожении
        if (chatUIController != null)
        {
            chatUIController.OnOptionSelected -= HandleOptionSelection;
        }

        // Восстанавливаем исходные состояния персонажей
        RestoreOriginalCharacterStates();

        // Вызываем событие завершения диалога
        if (currentNode != null)
        {
            endDialogueEvent?.Invoke();
        }
    }

    /// <summary>
    /// Запускает диалог по указанному контейнеру
    /// </summary>
    /// <param name="dialogueContainer">Контейнер диалога для запуска</param>
    public void StartDialogue(DialogueContainer dialogueContainer)
    {
        currentDialogue = dialogueContainer;
        ResetVariables();
        visitedNodes.Clear();

        // === ДОБАВЛЕНО: ОЧИСТКА И ЗАПОЛНЕНИЕ КЭША НОДОВ ===
        nodeCache.Clear();
        BuildNodeCache();

        // Сохраняем исходные состояния всех персонажей перед запуском диалога
        SaveOriginalCharacterStates();

        // Инициализация переменных из Exposed Properties
        foreach (var prop in currentDialogue.IntExposedProperties)
        {
            intVariables[prop.PropertyName] = prop.IntValue;
        }

        foreach (var prop in currentDialogue.StringExposedProperties)
        {
            stringVariables[prop.PropertyName] = prop.StringValue;
        }

        // Начинаем диалог с EntryNode
        currentNode = currentDialogue.EntryNodeData;

        // ВЫЗОВ СОБЫТИЯ ЗАПУСКА ДИАЛОГА
        startDialogueEvent?.Invoke();

        // Очищаем старые сообщения перед началом нового диалога
        chatUIController.ClearAllMessages();

        ProcessNextNode();
    }

    /// <summary>
    /// === ДОБАВЛЕНО: СОЗДАЕТ КЭШ ВСЕХ НОДОВ ДИАЛОГА ДЛЯ БЫСТРОГО ДОСТУПА ПО GUID ===
    /// </summary>
    private void BuildNodeCache()
    {
        nodeCache.Clear();

        // Добавляем все типы нодов в кэш

        // Speech Node Datas
        foreach (var node in currentDialogue.SpeechNodeDatas)
        {
            if (!string.IsNullOrEmpty(node.Guid) && !nodeCache.ContainsKey(node.Guid))
                nodeCache[node.Guid] = node;
        }

        // Speech Image Node Datas
        foreach (var node in currentDialogue.SpeechNodeImageDatas)
        {
            if (!string.IsNullOrEmpty(node.Guid) && !nodeCache.ContainsKey(node.Guid))
                nodeCache[node.Guid] = node;
        }

        // Option Node Datas
        foreach (var node in currentDialogue.OptionNodeDatas)
        {
            if (!string.IsNullOrEmpty(node.Guid) && !nodeCache.ContainsKey(node.Guid))
                nodeCache[node.Guid] = node;
        }

        // Option Image Node Datas
        foreach (var node in currentDialogue.OptionNodeImageDatas)
        {
            if (!string.IsNullOrEmpty(node.Guid) && !nodeCache.ContainsKey(node.Guid))
                nodeCache[node.Guid] = node;
        }

        // Int Condition Node Datas
        foreach (var node in currentDialogue.IntConditionNodeDatas)
        {
            if (!string.IsNullOrEmpty(node.Guid) && !nodeCache.ContainsKey(node.Guid))
                nodeCache[node.Guid] = node;
        }

        // String Condition Node Datas
        foreach (var node in currentDialogue.StringConditionNodeDatas)
        {
            if (!string.IsNullOrEmpty(node.Guid) && !nodeCache.ContainsKey(node.Guid))
                nodeCache[node.Guid] = node;
        }

        // Modify Int Node Datas
        foreach (var node in currentDialogue.ModifyIntNodeDatas)
        {
            if (!string.IsNullOrEmpty(node.Guid) && !nodeCache.ContainsKey(node.Guid))
                nodeCache[node.Guid] = node;
        }

        // End Node Datas
        foreach (var node in currentDialogue.EndNodeDatas)
        {
            if (!string.IsNullOrEmpty(node.Guid) && !nodeCache.ContainsKey(node.Guid))
                nodeCache[node.Guid] = node;
        }

        // Character Int Condition Node Datas
        foreach (var node in currentDialogue.CharacterIntConditionNodeDatas)
        {
            if (!string.IsNullOrEmpty(node.Guid) && !nodeCache.ContainsKey(node.Guid))
                nodeCache[node.Guid] = node;
        }

        // Character Modify Int Node Datas
        foreach (var node in currentDialogue.CharacterModifyIntNodeDatas)
        {
            if (!string.IsNullOrEmpty(node.Guid) && !nodeCache.ContainsKey(node.Guid))
                nodeCache[node.Guid] = node;
        }

        // Debug Log Node Datas
        foreach (var node in currentDialogue.DebugLogNodeDatas)
        {
            if (!string.IsNullOrEmpty(node.Guid) && !nodeCache.ContainsKey(node.Guid))
                nodeCache[node.Guid] = node;
        }

        // Debug Warning Node Datas
        foreach (var node in currentDialogue.DebugWarningNodeDatas)
        {
            if (!string.IsNullOrEmpty(node.Guid) && !nodeCache.ContainsKey(node.Guid))
                nodeCache[node.Guid] = node;
        }

        // Debug Error Node Datas
        foreach (var node in currentDialogue.DebugErrorNodeDatas)
        {
            if (!string.IsNullOrEmpty(node.Guid) && !nodeCache.ContainsKey(node.Guid))
                nodeCache[node.Guid] = node;
        }

        // Speech Rand Node Datas
        foreach (var node in currentDialogue.SpeechRandNodeDatas)
        {
            if (!string.IsNullOrEmpty(node.Guid) && !nodeCache.ContainsKey(node.Guid))
                nodeCache[node.Guid] = node;
        }

        // Timer Node Datas
        foreach (var node in currentDialogue.TimerNodeDatas)
        {
            if (!string.IsNullOrEmpty(node.Guid) && !nodeCache.ContainsKey(node.Guid))
                nodeCache[node.Guid] = node;
        }

        // Pause Node Datas
        foreach (var node in currentDialogue.PauseNodeDatas)
        {
            if (!string.IsNullOrEmpty(node.Guid) && !nodeCache.ContainsKey(node.Guid))
                nodeCache[node.Guid] = node;
        }

        // Wire Node Datas
        foreach (var node in currentDialogue.WireNodeDatas)
        {
            if (!string.IsNullOrEmpty(node.Guid) && !nodeCache.ContainsKey(node.Guid))
                nodeCache[node.Guid] = node;
        }

        // Character Button Press Node Datas
        foreach (var node in currentDialogue.CharacterButtonPressNodeDatas)
        {
            if (!string.IsNullOrEmpty(node.Guid) && !nodeCache.ContainsKey(node.Guid))
                nodeCache[node.Guid] = node;
        }

        // Chat Switch Node Datas
        foreach (var node in currentDialogue.ChatSwitchNodeDatas)
        {
            if (!string.IsNullOrEmpty(node.Guid) && !nodeCache.ContainsKey(node.Guid))
                nodeCache[node.Guid] = node;
        }

        // Change Chat Icon Node Datas
        foreach (var node in currentDialogue.ChangeChatIconNodeDatas)
        {
            if (!string.IsNullOrEmpty(node.Guid) && !nodeCache.ContainsKey(node.Guid))
                nodeCache[node.Guid] = node;
        }

        // Change Chat Name Node Datas
        foreach (var node in currentDialogue.ChangeChatNameNodeDatas)
        {
            if (!string.IsNullOrEmpty(node.Guid) && !nodeCache.ContainsKey(node.Guid))
                nodeCache[node.Guid] = node;
        }

        // Entry Node (добавляем отдельно)
        if (currentDialogue.EntryNodeData != null && !string.IsNullOrEmpty(currentDialogue.EntryNodeData.Guid))
        {
            nodeCache[currentDialogue.EntryNodeData.Guid] = currentDialogue.EntryNodeData;
        }

        // Логируем информацию о кэше для отладки
        Debug.Log($"Built node cache with {nodeCache.Count} nodes");
    }

    /// <summary>
    /// Рассчитывает задержку перед отправкой сообщения на основе количества символов
    /// </summary>
    /// <param name="messageText">Текст сообщения</param>
    /// <returns>Задержка в секундах</returns>
    private int CalculateMessageDelay(string messageText)
    {
        if (string.IsNullOrEmpty(messageText))
            return (int)(defaultMessageDelay * 1000);

        // 50 миллисекунд на символ
        float charDelay = messageText.Length * 50f;

        // Общая задержка в миллисекундах
        float totalDelayMs = defaultMessageDelay * 1000f + charDelay;

        // Ограничение: максимум 5 секунд = 5000 миллисекунд
        const float maxDelayMs = 5000f;
        return (int)Mathf.Min(totalDelayMs, maxDelayMs);
    }

    /// <summary>
    /// Переключает активный чат
    /// </summary>
    /// <param name="targetChatIndex">Индекс чата для переключения</param>
    private void SwitchChat(int targetChatIndex)
    {
        currentChatIndex = targetChatIndex;
        if (targetChatIndex == 0)
            uiManager.ShowChatUI();
        else if (targetChatIndex == 1)
            uiManager.ShowNovellUI();

        Debug.Log($"Switched to chat interface index: {targetChatIndex}");
    }

    /// <summary>
    /// Обрабатывает узел смены иконки чата
    /// </summary>
    private void ProcessChangeChatIconNode(ChangeChatIconNodeData nodeData)
    {
        // Получаем активный ChatHandler
        if (currentChatIndex >= 0 && currentChatIndex < chatConfigurations.Count)
        {
            var chatConfig = chatConfigurations[currentChatIndex];
            if (chatConfig != null && chatConfig.chatHandler != null)
            {
                var chatHandler = chatConfig.chatHandler;
                // ПРОВЕРКА: Используется ли иконка в этом хандлере?
                if (chatHandler.useIconPanel)
                {
                    if (chatHandler.iconChatPanel != null && !string.IsNullOrEmpty(nodeData.IconSpritePath))
                    {
                        // Убираем возможные расширения в пути
                        string cleanPath = nodeData.IconSpritePath;
                        if (cleanPath.EndsWith(".sprite"))
                            cleanPath = cleanPath.Substring(0, cleanPath.Length - 7);

                        var sprite = Resources.Load<Sprite>(cleanPath);
                        if (sprite != null)
                        {
                            chatHandler.iconChatPanel.sprite = sprite;
                        }
                        else
                        {
                            Debug.LogWarning($"Sprite not found in Resources for path: {cleanPath}. " +
                                $"Make sure the sprite is in Assets/Resources folder with correct path.");
                        }
                    }
                }
            }
        }

        // Всегда переходим к следующему узлу
        GoToNextNode(nodeData.Guid);
    }

    /// <summary>
    /// Обрабатывает узел смены названия чата
    /// </summary>
    private void ProcessChangeChatNameNode(ChangeChatNameNodeData nodeData)
    {
        // Получаем активный ChatHandler
        if (currentChatIndex >= 0 && currentChatIndex < chatConfigurations.Count)
        {
            var chatConfig = chatConfigurations[currentChatIndex];
            if (chatConfig != null && chatConfig.chatHandler != null)
            {
                var chatHandler = chatConfig.chatHandler;
                // ПРОВЕРКА: Используется ли название в этом хандлере?
                if (chatHandler.useNamePanel && chatHandler.nameChatPanel != null)
                {
                    chatHandler.nameChatPanel.text = nodeData.NewChatName;
                }
            }
        }

        // Всегда переходим к следующему узлу
        GoToNextNode(nodeData.Guid);
    }

    private void SaveOriginalCharacterStates()
    {
        _originalButtonPressStates.Clear();
        // Получаем всех персонажей из CharacterManager
        if (CharacterManager.Instance != null)
        {
            var allCharacters = CharacterManager.Instance.GetAllCharacters();
            foreach (var character in allCharacters)
            {
                if (!_originalButtonPressStates.ContainsKey(character.name))
                {
                    _originalButtonPressStates[character.name] = character.RequireButtonPressForMessages;
                }
            }
        }
    }

    /// <summary>
    /// Сбрасывает все переменные диалога к значениям по умолчанию
    /// </summary>
    private void ResetVariables()
    {
        intVariables.Clear();
        stringVariables.Clear();
    }

    private void ProcessNextNode()
    {
        if (currentNode == null || isWaitingForInput)
            return;

        if (!visitedNodes.Contains(currentNode))
            visitedNodes.Add(currentNode);

        switch (currentNode)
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
                var nextLink = currentDialogue.NodeLinks.FirstOrDefault(l => l.BaseNodeGuid == eventNode.Guid);
                if (nextLink != null)
                {
                    currentNode = GetNodeByGuid(nextLink.TargetNodeGuid);
                    ProcessNextNode();
                }
                else
                    currentNode = null;
                break;
            case CharacterIntConditionNodeData charIntCondition:
                ProcessCharacterIntCondition(charIntCondition);
                break;
            case CharacterModifyIntNodeData charModifyInt:
                ProcessCharacterModifyInt(charModifyInt);
                break;
            case DebugLogNodeData debugLog:
                Debug.Log(debugLog.MessageText);
                GoToNextNode(debugLog.Guid);
                break;
            case DebugWarningNodeData debugWarn:
                Debug.LogWarning(debugWarn.MessageText);
                GoToNextNode(debugWarn.Guid);
                break;
            case DebugErrorNodeData debugErr:
                Debug.LogError(debugErr.MessageText);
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
            case ChatSwitchNodeData chatSwitchNode:
                SwitchChat(chatSwitchNode.TargetChatIndex);
                GoToNextNode(chatSwitchNode.Guid);
                break;
            case ChangeChatIconNodeData changeChatIconNode:
                ProcessChangeChatIconNode(changeChatIconNode);
                break;
            case ChangeChatNameNodeData changeChatNameNode:
                ProcessChangeChatNameNode(changeChatNameNode);
                break;
            default:
                Debug.LogWarning($"Неизвестный тип узла: {currentNode?.GetType().Name}");
                currentNode = null;
                break;
        }
    }

    private void ProcessPauseNode(PauseNodeData pauseNode)
    {
        StartCoroutine(DelayedGoToNextNode(pauseNode));
    }

    private IEnumerator DelayedGoToNextNode(PauseNodeData pauseNode)
    {
        yield return new WaitForSeconds(pauseNode.DurationSeconds);
        var nextLink = currentDialogue.NodeLinks.FirstOrDefault(l => l.BaseNodeGuid == pauseNode.Guid);
        if (nextLink != null)
        {
            currentNode = GetNodeByGuid(nextLink.TargetNodeGuid);
            ProcessNextNode();
        }
        else
        {
            currentNode = null;
        }
    }

    private void ProcessCharacterButtonPressNode(CharacterButtonPressNodeData nodeData)
    {
        var character = CharacterManager.Instance.GetCharacter(nodeData.CharacterName);
        if (character == null)
        {
            Debug.LogError($"Character '{nodeData.CharacterName}' not found for button press node '{nodeData.Guid}'.");
            GoToNextNode(nodeData.Guid);
            return;
        }

        // Если мы впервые меняем этого персонажа в текущем диалоге, сохраняем исходное состояние
        if (!_originalButtonPressStates.ContainsKey(nodeData.CharacterName))
        {
            _originalButtonPressStates[nodeData.CharacterName] = character.RequireButtonPressForMessages;
        }

        character.RequireButtonPressForMessages = nodeData.RequireButtonPress;
        Debug.Log($"Changed RequireButtonPressForMessages for character '{nodeData.CharacterName}' to {nodeData.RequireButtonPress}");
        GoToNextNode(nodeData.Guid);
    }

    private void ProcessTimerNode(TimerNodeData timerNode)
    {
        var outgoingLinks = currentDialogue.NodeLinks
            .Where(l => l.BaseNodeGuid == timerNode.Guid)
            .ToList();

        var optionLinks = outgoingLinks
            .Where(link => link.PortName == "Options")
            .Select(link => GetNodeByGuid(link.TargetNodeGuid))
            .Where(node => node is OptionNodeData or OptionNodeImageData)
            .ToList();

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
                var nextLink = currentDialogue.NodeLinks.FirstOrDefault(l => l.BaseNodeGuid == optionNode.Guid);
                if (nextLink != null)
                    nextGuid = nextLink.TargetNodeGuid;
            }
            else if (optNode is OptionNodeImageData)
            {
                text = "Изображение";
                var nextLink = currentDialogue.NodeLinks.FirstOrDefault(l => l.BaseNodeGuid == ((OptionNodeImageData)optNode).Guid);
                if (nextLink != null)
                    nextGuid = nextLink.TargetNodeGuid;
            }

            if (nextGuid != null)
            {
                currentOptions.Add(new OptionData { Text = text, NextNodeGuid = nextGuid });
            }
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
                currentNode = GetNodeByGuid(timeoutTargetGuid);
                ProcessNextNode();
            }
            else
            {
                currentNode = null;
            }
        }
    }

    private IEnumerator TimerTimeout(float duration, string nextGuid)
    {
        yield return new WaitForSeconds(duration);
        if (isWaitingForInput)
        {
            isWaitingForInput = false;
            currentNode = GetNodeByGuid(nextGuid);
            ProcessNextNode();
        }
    }

    private void ProcessRandomBranchNode(RandomBranchNodeData randomBranchNode)
    {
        if (randomBranchNode.Variants.Count == 0)
        {
            Debug.LogError($"RandomBranchNode {randomBranchNode.Guid} has no variants");
            currentNode = null;
            return;
        }

        // Взвешенный случайный выбор
        float totalWeight = 0f;
        foreach (var variant in randomBranchNode.Variants)
            totalWeight += variant.WeightPercent;

        string selectedPort = "";

        if (totalWeight <= 0f)
        {
            // fallback: первый вариант
            selectedPort = randomBranchNode.Variants[0].PortName;
        }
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

        // Находим связь по выбранному порту
        var outgoingLinks = currentDialogue.NodeLinks
            .Where(l => l.BaseNodeGuid == randomBranchNode.Guid && l.PortName == selectedPort)
            .ToList();

        if (outgoingLinks.Count > 0)
        {
            if (outgoingLinks.Count > 1)
            {
                Debug.LogWarning($"RandomBranchNode {randomBranchNode.Guid} has multiple connections for port {selectedPort}. Using first.");
            }

            currentNode = GetNodeByGuid(outgoingLinks.First().TargetNodeGuid);
            ProcessNextNode();
        }
        else
        {
            Debug.LogWarning($"RandomBranchNode {randomBranchNode.Guid} has no connection for selected port {selectedPort}");
            currentNode = null;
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
            // Взвешенный случайный выбор
            float totalWeight = 0f;
            foreach (var v in speechRandNode.Variants)
                totalWeight += v.WeightPercent;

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
                        selectedText = v.Text;
                        break;
                    }
                }
            }
        }

        Sprite avatar = null;
        string senderName = speaker != null ? speaker.FirstName : "Unknown";

        if (speaker != null && speaker.Icon != null)
            avatar = speaker.Icon;

        chatUIController.SendIncomeMessage(selectedText, senderName, avatar);

        ProcessOptionsAfterSpeechNode(speechRandNode);
    }

    /// <summary>
    /// Обрабатывает EntryNodeData
    /// </summary>
    /// <param name="entryNode">Данные начального узла</param>
    private void ProcessEntryNode(EntryNodeData entryNode)
    {
        // Находим следующий узел после EntryNode
        var nextLink = currentDialogue.NodeLinks
            .FirstOrDefault(l => l.BaseNodeGuid == entryNode.Guid);

        if (nextLink != null)
        {
            currentNode = GetNodeByGuid(nextLink.TargetNodeGuid);
            ProcessNextNode();
        }
        else
        {
            // Если нет следующего узла, завершаем диалог
            currentNode = null;
        }
    }

    /// <summary>
    /// Обрабатывает SpeechNodeData
    /// </summary>
    /// <param name="speechNode">Данные узла речи</param>
    private void ProcessSpeechNode(SpeechNodeData speechNode)
    {
        CharacterData speaker = GetCharacterByName(speechNode.SpeakerName);
        if (speaker == null)
        {
            Debug.LogError($"SpeechNode '{speechNode.Guid}' has no valid speaker. Assign a CharacterData in the graph editor.");
            return;
        }

        string messageText = speechNode.DialogueText;
        Sprite avatar = speaker.Icon;
        int delayMs = 1000 + CalculateMessageDelay(messageText);

        // Отправляем сообщение через ChatUIController
        if (currentChatIndex == 0)
            chatUIController.SendIncomeMessage(messageText, speaker.FirstName, avatar, delayMs);
        else if (currentChatIndex == 1)
            novellUIController.Say(messageText, speaker.FirstName);

        Debug.Log($"{messageText} | {currentChatIndex}");

        StartCoroutine(WaitForMessageDisplayThenProcessOptions(speechNode, delayMs));
    }

    private IEnumerator WaitForMessageDisplayThenProcessOptions(BaseNodeData node, int totalDelayMs)
    {
        // Ждем полного отображения сообщения (задержка + дополнительное время для анимации)
        float waitTime = totalDelayMs / 1000f + 0.2f; // 0.2 секунды буфера на всякий случай

        yield return new WaitForSeconds(waitTime);
        ProcessOptionsAfterSpeechNode(node);
    }

    private void ProcessOptionsAfterSpeechNode(BaseNodeData node)
    {
        var outgoingLinks = currentDialogue.NodeLinks
            .Where(l => l.BaseNodeGuid == node.Guid)
            .ToList();

        // Проверяем: есть ли исходящие связи к OptionNode?
        var optionLinks = outgoingLinks.Where(link =>
        {
            var target = GetNodeByGuid(link.TargetNodeGuid);
            return target is OptionNodeData || target is OptionNodeImageData;
        }).ToList();

        if (optionLinks.Any())
        {
            // ОЧИЩАЕМ СТАРЫЕ ОПЦИИ ПЕРЕД ПОКАЗОМ НОВЫХ
            chatUIController.ClearAllOptions();
            currentOptions.Clear();

            foreach (var linkToOption in optionLinks)
            {
                var optionNode = GetNodeByGuid(linkToOption.TargetNodeGuid);
                if (optionNode == null) continue;

                string text = "Изображение";
                string nextGuid = null;

                if (optionNode is OptionNodeData optNode)
                {
                    text = !string.IsNullOrEmpty(optNode.ResponseText) ? optNode.ResponseText : "Неизвестный вариант";
                    var optionNextLink = currentDialogue.NodeLinks.FirstOrDefault(l => l.BaseNodeGuid == optNode.Guid);
                    if (optionNextLink != null)
                        nextGuid = optionNextLink.TargetNodeGuid;
                }
                else if (optionNode is OptionNodeImageData)
                {
                    text = "Изображение";
                    var optionNextLink = currentDialogue.NodeLinks.FirstOrDefault(l => l.BaseNodeGuid == ((OptionNodeImageData)optionNode).Guid);
                    if (optionNextLink != null)
                        nextGuid = optionNextLink.TargetNodeGuid;
                }

                if (nextGuid != null)
                {
                    currentOptions.Add(new OptionData { Text = text, NextNodeGuid = nextGuid });
                }
            }

            if (currentOptions.Count > 0)
            {
                string[] options = currentOptions.Select(o => o.Text).ToArray();
                StartCoroutine(ShowOptionsWithDelay(options));
                return;
            }
            else
            {
                Debug.LogError("Нет валидных вариантов для отображения!");
                currentNode = null;
            }
            return;
        }

        // Нет Option — проверяем: есть ли Speech-связи?
        var speechLinks = outgoingLinks.Where(link =>
        {
            var target = GetNodeByGuid(link.TargetNodeGuid);
            return target is SpeechNodeData || target is SpeechNodeImageData;
        }).ToList();

        if (speechLinks.Any())
        {
            // Цепочка Speech → Speech: запускаем следующее сообщение с задержкой
            if (speechLinks.Count > 1)
            {
                Debug.LogWarning($"SpeechNode {node.Guid} has multiple outgoing Speech links. Will use the first one.");
            }

            string nextGuid = speechLinks.First().TargetNodeGuid;
            StartCoroutine(DelayedGoToNextNode(nextGuid));
            return;
        }

        // Нет ни Option, ни Speech — линейный переход (к Condition, Modify, End и т.д.)
        var nextLinearLink = outgoingLinks.FirstOrDefault();
        if (nextLinearLink != null)
        {
            currentNode = GetNodeByGuid(nextLinearLink.TargetNodeGuid);
            ProcessNextNode();
        }
        else
        {
            currentNode = null;
        }
    }

    /// <summary>
    /// Обрабатывает SpeechNodeImageData
    /// </summary>
    /// <param name="speechImageNode">Данные узла изображения речи</param>
    private void ProcessSpeechImageNode(SpeechNodeImageData speechImageNode)
    {
        CharacterData speaker = GetCharacterByName(speechImageNode.SpeakerName);
        if (speaker == null)
        {
            Debug.LogError($"SpeechImageNode '{speechImageNode.Guid}' has no valid speaker...");
            return;
        }

        Sprite imageSprite = null;
        bool spriteLoaded = false;

        // Способ 1: Загрузка через Resources, если указан путь
        if (!string.IsNullOrEmpty(speechImageNode.ImageSpritePath))
        {
            imageSprite = Resources.Load<Sprite>(speechImageNode.ImageSpritePath);
            if (imageSprite != null)
            {
                spriteLoaded = true;
            }
            else
            {
                Debug.LogWarning($"Failed to load sprite from path: {speechImageNode.ImageSpritePath}");
            }
        }

        // Способ 2: Если путь не сработал, пробуем загрузить через GUID
        if (!spriteLoaded && !string.IsNullOrEmpty(speechImageNode.ImageSpriteGuid))
        {
            string assetPath = AssetDatabase.GUIDToAssetPath(speechImageNode.ImageSpriteGuid);
            if (!string.IsNullOrEmpty(assetPath))
            {
                imageSprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
                if (imageSprite != null)
                {
                    spriteLoaded = true;
                }
                else
                {
                    Debug.LogWarning($"Failed to load sprite from GUID path: {assetPath}");
                }
            }
        }

        // Если изображение загружено, отправляем сообщение с изображением
        if (spriteLoaded && imageSprite != null)
        {
            // Используем chatUIController вместо несуществующего chatPanel
            chatUIController.SendIncomeMessageImage(imageSprite, speaker.FirstName, speaker.Icon);
        }
        else
        {
            // Если изображение не загружено, отправляем текстовое сообщение с предупреждением
            string errorMessage = "Изображение не найдено";
            Debug.LogError($"Не удалось загрузить изображение для SpeechImageNode '{speechImageNode.Guid}'");
            chatUIController.SendIncomeMessage(errorMessage, speaker.FirstName, speaker.Icon);
        }

        ProcessOptionsAfterSpeechImageNode(speechImageNode);
    }

    private void ProcessOptionsAfterSpeechImageNode(SpeechNodeImageData speechImageNode)
    {
        var outgoingLinks = currentDialogue.NodeLinks
            .Where(l => l.BaseNodeGuid == speechImageNode.Guid)
            .ToList();

        // Проверяем: есть ли исходящие связи к OptionNode?
        var optionLinks = outgoingLinks.Where(link =>
        {
            var target = GetNodeByGuid(link.TargetNodeGuid);
            return target is OptionNodeData || target is OptionNodeImageData;
        }).ToList();

        if (optionLinks.Any())
        {
            // ОЧИЩАЕМ СТАРЫЕ ОПЦИИ ПЕРЕД ПОКАЗОМ НОВЫХ
            chatUIController.ClearAllOptions();
            currentOptions.Clear();

            foreach (var linkToOption in optionLinks)
            {
                var optionNode = GetNodeByGuid(linkToOption.TargetNodeGuid);
                if (optionNode == null) continue;

                string text = "Изображение";
                string nextGuid = null;

                if (optionNode is OptionNodeData optNode)
                {
                    text = !string.IsNullOrEmpty(optNode.ResponseText) ? optNode.ResponseText : "Неизвестный вариант";
                    var optionNextLink = currentDialogue.NodeLinks.FirstOrDefault(l => l.BaseNodeGuid == optNode.Guid);
                    if (optionNextLink != null)
                        nextGuid = optionNextLink.TargetNodeGuid;
                }
                else if (optionNode is OptionNodeImageData)
                {
                    text = "Изображение";
                    var optionNextLink = currentDialogue.NodeLinks.FirstOrDefault(l => l.BaseNodeGuid == ((OptionNodeImageData)optionNode).Guid);
                    if (optionNextLink != null)
                        nextGuid = optionNextLink.TargetNodeGuid;
                }

                if (nextGuid != null)
                {
                    currentOptions.Add(new OptionData { Text = text, NextNodeGuid = nextGuid });
                }
            }

            if (currentOptions.Count > 0)
            {
                string[] options = currentOptions.Select(o => o.Text).ToArray();
                StartCoroutine(ShowOptionsWithDelay(options));
                return;
            }
            else
            {
                Debug.LogError("Нет валидных вариантов для отображения!");
                currentNode = null;
            }
            return;
        }

        // Нет Option — проверяем Speech-связи
        var speechLinks = outgoingLinks.Where(link =>
        {
            var target = GetNodeByGuid(link.TargetNodeGuid);
            return target is SpeechNodeData || target is SpeechNodeImageData;
        }).ToList();

        if (speechLinks.Any())
        {
            if (speechLinks.Count > 1)
            {
                Debug.LogWarning($"SpeechImageNode {speechImageNode.Guid} has multiple outgoing Speech links. Will use the first one.");
            }

            string nextGuid = speechLinks.First().TargetNodeGuid;
            StartCoroutine(DelayedGoToNextNode(nextGuid));
            return;
        }

        // Линейный переход
        var nextLinearLink = outgoingLinks.FirstOrDefault();
        if (nextLinearLink != null)
        {
            currentNode = GetNodeByGuid(nextLinearLink.TargetNodeGuid);
            ProcessNextNode();
        }
        else
        {
            currentNode = null;
        }
    }

    /// <summary>
    /// Обрабатывает OptionNodeData
    /// </summary>
    private void ProcessOptionNode(OptionNodeData optionNode)
    {
        currentOptions.Clear();

        // Находим все связи от этого узла
        var optionLinks = currentDialogue.NodeLinks
            .Where(l => l.BaseNodeGuid == optionNode.Guid)
            .ToList();

        foreach (var link in optionLinks)
        {
            var targetNode = GetNodeByGuid(link.TargetNodeGuid);
            if (targetNode is OptionNodeData optionTarget)
            {
                currentOptions.Add(new OptionData
                {
                    Text = !string.IsNullOrEmpty(optionTarget.ResponseText) ?
                        optionTarget.ResponseText : "Вариант ответа",
                    NextNodeGuid = link.TargetNodeGuid
                });
            }
            else if (targetNode is OptionNodeImageData)
            {
                currentOptions.Add(new OptionData
                {
                    Text = "Изображение",
                    NextNodeGuid = link.TargetNodeGuid
                });
            }
        }

        // Показываем варианты ответа
        if (currentOptions.Count > 0)
        {
            string[] options = currentOptions.Select(o => o.Text).ToArray();
            StartCoroutine(ShowOptionsWithDelay(options));
            _pendingOptionNode = optionNode;
        }
        else
        {
            Debug.LogWarning($"No options found for OptionNode {optionNode.Guid}");
            // Пытаемся найти следующий узел
            var nextLink = currentDialogue.NodeLinks.FirstOrDefault(l => l.BaseNodeGuid == optionNode.Guid);
            if (nextLink != null)
            {
                currentNode = GetNodeByGuid(nextLink.TargetNodeGuid);
                ProcessNextNode();
            }
            else
            {
                currentNode = null;
            }
        }
    }

    /// <summary>
    /// Обрабатывает OptionNodeImageData
    /// </summary>
    /// <param name="optionImageNode">Данные узла изображения вариантов ответа</param>
    private void ProcessOptionImageNode(OptionNodeImageData optionImageNode)
    {
        currentOptions.Clear();

        // Получаем связи от этого узла
        var optionLinks = currentDialogue.NodeLinks
            .Where(l => l.BaseNodeGuid == optionImageNode.Guid)
            .ToList();

        foreach (var link in optionLinks)
        {
            var targetNode = GetNodeByGuid(link.TargetNodeGuid);
            if (targetNode is OptionNodeData optionTarget)
            {
                currentOptions.Add(new OptionData
                {
                    Text = !string.IsNullOrEmpty(optionTarget.ResponseText) ?
                        optionTarget.ResponseText : "Вариант ответа",
                    NextNodeGuid = link.TargetNodeGuid
                });
            }
            else if (targetNode is OptionNodeImageData)
            {
                currentOptions.Add(new OptionData
                {
                    Text = "Изображение",
                    NextNodeGuid = link.TargetNodeGuid
                });
            }
        }

        // Показываем опции
        if (currentOptions.Count > 0)
        {
            string[] options = currentOptions.Select(o => o.Text).ToArray();
            StartCoroutine(ShowOptionsWithDelay(options));
            _pendingOptionImageNode = optionImageNode;
        }
        else
        {
            Debug.LogWarning($"No options found for OptionNodeImage {optionImageNode.Guid}");
            var nextLink = currentDialogue.NodeLinks.FirstOrDefault(l => l.BaseNodeGuid == optionImageNode.Guid);
            if (nextLink != null)
            {
                currentNode = GetNodeByGuid(nextLink.TargetNodeGuid);
                ProcessNextNode();
            }
            else
            {
                currentNode = null;
            }
        }
    }

    /// <summary>
    /// Показывает варианты выбора с задержкой
    /// </summary>
    /// <param name="options">Массив текстов вариантов выбора</param>
    private IEnumerator ShowOptionsWithDelay(string[] options)
    {
        if (showWaitingAnimation)
        {
            // Временно закомментировано, так как методы ShowWaitingIndicator и HideWaitingIndicator отсутствуют в ChatUIController
            // chatUIController.ShowWaitingIndicator();
            yield return new WaitForSeconds(optionsDelay);
            // chatUIController.HideWaitingIndicator();
        }
        else
        {
            yield return new WaitForSeconds(optionsDelay);
        }

        // Очищаем старые опции перед показом новых
        chatUIController.ClearAllOptions();
        chatUIController.ShowOptions(options);
        isWaitingForInput = true;
    }

    /// <summary>
    /// Обрабатывает IntConditionNodeData
    /// </summary>
    /// <param name="intCondition">Данные числового условия</param>
    private void ProcessIntCondition(IntConditionNodeData intCondition)
    {
        // Проверяем условие
        bool conditionResult = ConditionHandler.EvaluateIntCondition(
            intCondition, intVariables);

        // Определяем следующий узел в зависимости от результата
        var nextLinks = currentDialogue.NodeLinks
            .Where(l => l.BaseNodeGuid == intCondition.Guid)
            .ToList();

        // Находим подходящий выход
        foreach (var link in nextLinks)
        {
            if (link.PortName == "True" && conditionResult)
            {
                currentNode = GetNodeByGuid(link.TargetNodeGuid);
                ProcessNextNode();
                return;
            }
            else if (link.PortName == "False" && !conditionResult)
            {
                currentNode = GetNodeByGuid(link.TargetNodeGuid);
                ProcessNextNode();
                return;
            }
        }

        // Если подходящий выход не найден, завершаем диалог
        Debug.LogWarning($"Не найден подходящий выход для условия IntConditionNode {intCondition.Guid}");
        currentNode = null;
    }

    /// <summary>
    /// Обрабатывает StringConditionNodeData
    /// </summary>
    /// <param name="stringCondition">Данные строкового условия</param>
    private void ProcessStringCondition(StringConditionNodeData stringCondition)
    {
        // Проверяем условие
        bool conditionResult = ConditionHandler.EvaluateStringCondition(
            stringCondition, stringVariables);

        // Определяем следующий узел в зависимости от результата
        var nextLinks = currentDialogue.NodeLinks
            .Where(l => l.BaseNodeGuid == stringCondition.Guid)
            .ToList();

        // Находим подходящий выход
        foreach (var link in nextLinks)
        {
            if (link.PortName == "True" && conditionResult)
            {
                currentNode = GetNodeByGuid(link.TargetNodeGuid);
                ProcessNextNode();
                return;
            }
            else if (link.PortName == "False" && !conditionResult)
            {
                currentNode = GetNodeByGuid(link.TargetNodeGuid);
                ProcessNextNode();
                return;
            }
        }

        // Если подходящий выход не найден, завершаем диалог
        Debug.LogWarning($"Не найден подходящий выход для условия StringConditionNode {stringCondition.Guid}");
        currentNode = null;
    }

    /// <summary>
    /// Обрабатывает ModifyIntNodeData
    /// </summary>
    /// <param name="modifyNode">Данные модификатора числа</param>
    private void ProcessModifyIntNode(ModifyIntNodeData modifyNode)
    {
        // Проверяем наличие переменной
        if (!intVariables.ContainsKey(modifyNode.SelectedProperty))
        {
            Debug.LogError($"Переменная {modifyNode.SelectedProperty} не найдена в intVariables");
            currentNode = null;
            return;
        }

        // Применяем операцию
        switch (modifyNode.Operator)
        {
            case OperatorType.Set:
                intVariables[modifyNode.SelectedProperty] = modifyNode.Value;
                break;
            case OperatorType.Add:
                intVariables[modifyNode.SelectedProperty] += modifyNode.Value;
                break;
            case OperatorType.Subtract:
                intVariables[modifyNode.SelectedProperty] -= modifyNode.Value;
                break;
            case OperatorType.Multiply:
                intVariables[modifyNode.SelectedProperty] *= modifyNode.Value;
                break;
            case OperatorType.Divide:
                if (modifyNode.Value != 0)
                    intVariables[modifyNode.SelectedProperty] /= modifyNode.Value;
                else
                    Debug.LogWarning("Деление на ноль в ModifyIntNode");
                break;
            case OperatorType.Increment:
                intVariables[modifyNode.SelectedProperty]++;
                break;
            case OperatorType.Decrement:
                intVariables[modifyNode.SelectedProperty]--;
                break;
        }

        // Находим следующий узел
        var nextLink = currentDialogue.NodeLinks
            .FirstOrDefault(l => l.BaseNodeGuid == modifyNode.Guid);

        if (nextLink != null)
        {
            currentNode = GetNodeByGuid(nextLink.TargetNodeGuid);
            ProcessNextNode();
        }
        else
        {
            currentNode = null;
        }
    }

    /// <summary>
    /// Обрабатывает EndNodeData
    /// </summary>
    /// <param name="endNode">Данные конечного узла</param>
    private void ProcessEndNode(EndNodeData endNode)
    {
        // Добавляем системное сообщение о завершении диалога
        chatUIController.SendIncomeMessage("Диалог завершен", "System");

        // Если указан следующий диалог, запускаем его
        if (!string.IsNullOrEmpty(endNode.NextDialogueName))
        {
            DialogueContainer nextDialogue = Resources.Load<DialogueContainer>(endNode.NextDialogueName);
            if (nextDialogue != null)
            {
                StartDialogue(nextDialogue);
            }
            else
            {
                Debug.LogError($"Диалог {endNode.NextDialogueName} не найден в ресурсах");
                // Явное завершение текущего диалога при ошибке
                currentNode = null;
                endDialogueEvent?.Invoke();
            }
        }
        else
        {
            // Завершаем текущий диалог
            currentNode = null;
            // ВЫЗОВ СОБЫТИЯ ЗАВЕРШЕНИЯ ДИАЛОГА
            endDialogueEvent?.Invoke();
        }
    }

    /// <summary>
    /// Обработка выбора опции игроком
    /// </summary>
    private void HandleOptionSelection(int index, string optionText)
    {
        if (!isWaitingForInput || index < 0 || index >= currentOptions.Count)
            return;

        isWaitingForInput = false;

        // Отправляем сообщение от игрока с текстом выбранной опции
        chatUIController.SendUserMessage(optionText);

        // Очищаем опции после выбора
        chatUIController.ClearAllOptions();

        // Определяем следующий узел на основе выбранной опции
        string nextNodeGuid = currentOptions[index].NextNodeGuid;
        currentNode = GetNodeByGuid(nextNodeGuid);

        // Продолжаем обработку диалога
        ProcessNextNode();
    }

    private IEnumerator DelayedGoToNextNode(string nextNodeGuid, float delay = -1f)
    {
        if (delay < 0f) delay = defaultMessageDelay;

        yield return new WaitForSeconds(delay);

        if (!isWaitingForInput)
        {
            currentNode = GetNodeByGuid(nextNodeGuid);
            ProcessNextNode();
        }
    }

    /// <summary>
    /// === ИСПРАВЛЕНО: ПОЛУЧАЕТ УЗЕЛ ПО ЕГО GUID ЧЕРЕЗ КЭШ ===
    /// </summary>
    /// <param name="guid">GUID узла</param>
    /// <returns>BaseNodeData или null</returns>
    private object GetNodeByGuid(string guid)
    {
        if (string.IsNullOrEmpty(guid))
            return null;

        // === ИСПОЛЬЗУЕМ КЭШ ДЛЯ БЫСТРОГО ПОИСКА ===
        if (nodeCache.TryGetValue(guid, out var node))
        {
            return node;
        }

        // Если узел не найден в кэше (что не должно происходить при корректной инициализации)
        Debug.LogWarning($"Node with GUID '{guid}' not found in cache. This indicates a potential issue with cache initialization.");

        // Резервный поиск (на случай, если кэш не был заполнен или узел был добавлен динамически)
        if (currentDialogue.EntryNodeData?.Guid == guid)
            return currentDialogue.EntryNodeData;

        return null;
    }

    private void GoToNextNode(string currentGuid)
    {
        var nextLink = currentDialogue.NodeLinks.FirstOrDefault(l => l.BaseNodeGuid == currentGuid);
        if (nextLink != null)
        {
            currentNode = GetNodeByGuid(nextLink.TargetNodeGuid);
            ProcessNextNode();
        }
        else
        {
            currentNode = null;
        }
    }

    /// <summary>
    /// Сбрасывает текущий диалог
    /// </summary>
    public void ResetDialogue()
    {
        // Восстанавливаем исходные состояния персонажей
        RestoreOriginalCharacterStates();

        currentDialogue = null;
        currentNode = null;
        visitedNodes.Clear();

        ResetVariables();
        currentOptions.Clear();
        isWaitingForInput = false;

        // === ДОБАВЛЕНО: ОЧИСТКА КЭША ===
        nodeCache.Clear();

        // ВЫЗОВ СОБЫТИЯ ЗАВЕРШЕНИЯ ДИАЛОГА ПРИ СБРОСЕ
        endDialogueEvent?.Invoke();

        // Очищаем сообщения в UI
        if (chatUIController != null)
        {
            chatUIController.ClearAllMessages();
        }
    }

    private void RestoreOriginalCharacterStates()
    {
        foreach (var kvp in _originalButtonPressStates)
        {
            var character = CharacterManager.Instance.GetCharacter(kvp.Key);
            if (character != null)
            {
                character.RequireButtonPressForMessages = kvp.Value;
            }
        }

        // Очищаем кэш после восстановления
        _originalButtonPressStates.Clear();
    }

    /// <summary>
    /// Получает персонажа по имени из Resources/Characters
    /// </summary>
    private CharacterData GetCharacterByName(string characterName)
    {
        if (string.IsNullOrEmpty(characterName))
            return null;

        // Ищем в кэше CharacterManager
        var character = CharacterManager.Instance?.GetCharacter(characterName);
        if (character != null)
            return character;

        // Fallback: загрузка напрямую из Resources
        character = Resources.Load<CharacterData>($"Characters/{characterName}");
        if (character == null)
            Debug.LogError($"Character '{characterName}' not found in Resources/Characters");

        return character;
    }

    private void ProcessCharacterIntCondition(CharacterIntConditionNodeData condition)
    {
        var character = CharacterManager.Instance.GetCharacter(condition.CharacterName);
        if (character == null)
        {
            Debug.LogError($"Character '{condition.CharacterName}' not found for condition node.");
            currentNode = null;
            return;
        }

        if (!character.TryGetVariable(condition.SelectedVariable, out var variable))
        {
            Debug.LogError($"Variable '{condition.SelectedVariable}' not found on character '{condition.CharacterName}'.");
            currentNode = null;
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
            default: result = false; break;
        }

        var nextLinks = currentDialogue.NodeLinks.Where(l => l.BaseNodeGuid == condition.Guid).ToList();

        foreach (var link in nextLinks)
        {
            if ((link.PortName == "True" && result) || (link.PortName == "False" && !result))
            {
                currentNode = GetNodeByGuid(link.TargetNodeGuid);
                ProcessNextNode();
                return;
            }
        }

        Debug.LogWarning($"No matching output port for CharacterIntConditionNode {condition.Guid}");
        currentNode = null;
    }

    private void ProcessCharacterModifyInt(CharacterModifyIntNodeData modify)
    {
        var character = CharacterManager.Instance.GetCharacter(modify.CharacterName);
        if (character == null)
        {
            Debug.LogError($"Character '{modify.CharacterName}' not found for modify node.");
            currentNode = null;
            return;
        }

        if (!character.TryGetVariable(modify.SelectedVariable, out var variable))
        {
            Debug.LogError($"Variable '{modify.SelectedVariable}' not found on character '{modify.CharacterName}'.");
            currentNode = null;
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
                else Debug.LogWarning("Division by zero in CharacterModifyIntNode");
                break;
            case OperatorType.Increment: variable.Value++; break;
            case OperatorType.Decrement: variable.Value--; break;
        }

        var nextLink = currentDialogue.NodeLinks.FirstOrDefault(l => l.BaseNodeGuid == modify.Guid);
        if (nextLink != null)
        {
            currentNode = GetNodeByGuid(nextLink.TargetNodeGuid);
            ProcessNextNode();
        }
        else currentNode = null;
    }
}