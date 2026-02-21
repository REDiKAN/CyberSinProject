using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Unity.VisualScripting;
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEditor.Search;
using UnityEngine;
using UnityEngine.UIElements;
using static UnityEngine.Rendering.DebugUI.MessageBox;

namespace DialogueSystem.Editor
{
    public class DialogueStatisticsWindow : VisualElement
    {
        private readonly DialogueGraphView _graphView;
        private readonly VisualElement _contentContainer;
        private bool _isVisible = false;
        private List<CharacterStat> _roleBalanceStats;
        private VisualElement _depthHistogramContainer;
        private Dictionary<int, List<BaseNode>> _depthDistributionCache;
        private List<VisualElement> _histogramBars = new List<VisualElement>();
        private BaseNode[] _highlightedNodesCache = null;
        private VisualElement _readingTimeContainer;
        private Label _readingTimeLabel;
        private VisualElement _readingTimeCircle;
        private Label _readingTimeValueLabel;
        private class CharacterStat
        {
            public string CharacterName;
            public int CharCount;
            public float Percentage;
            public Color Color;
        }
        public DialogueStatisticsWindow(DialogueGraphView graphView)
        {
            _graphView = graphView;
            name = "DialogueStatisticsWindow";
            style.position = Position.Absolute;
            style.top = 15;
            style.right = 15;
            style.width = 320;
            style.paddingTop = 12;
            style.paddingBottom = 12;
            style.paddingLeft = 15;
            style.paddingRight = 15;
            style.backgroundColor = new StyleColor(new Color(0.18f, 0.18f, 0.18f, 0.95f));
            style.borderTopLeftRadius = 6;
            style.borderTopRightRadius = 6;
            style.borderBottomLeftRadius = 6;
            style.borderBottomRightRadius = 6;
            // Убраны: boxShadow (устарело), zIndex (недоступно в текущей версии)
            // Заголовок окна
            var header = new VisualElement { style = { flexDirection = FlexDirection.Row, justifyContent = Justify.SpaceBetween, marginBottom = 10 } };
            var title = new Label("Dialogue Statistics") { style = { fontSize = 14, unityFontStyleAndWeight = FontStyle.Bold, color = new StyleColor(new Color(0.7f, 0.9f, 1f)) } };
            header.Add(title);
            Add(header);
            // Контейнер для статистики
            _contentContainer = new VisualElement { style = { flexDirection = FlexDirection.Column } };
            Add(_contentContainer);
            // Скрыть по умолчанию
            this.style.display = DisplayStyle.None;
        }
        public void ToggleVisibility()
        {
            _isVisible = !_isVisible;
            this.style.display = _isVisible ? DisplayStyle.Flex : DisplayStyle.None;
            if (_isVisible)
            {
                UpdateStatistics();
            }
        }
        public void Close()
        {
            _isVisible = false;
            this.style.display = DisplayStyle.None;
        }
        public bool IsVisible() => _isVisible;
        public void UpdateStatistics()
        {
            _contentContainer.Clear();
            var stats = CalculateStatistics();
            if (_depthHistogramContainer != null && _depthHistogramContainer.parent != null)
                _contentContainer.Remove(_depthHistogramContainer);
            AddStatisticRow("Total Nodes", stats.TotalNodes.ToString());
            AddStatisticRow("Total Connections", stats.TotalConnections.ToString());
            AddStatisticRow("Speech Nodes Ratio", $"{stats.SpeechNodePercentage:F1}%");
            AddStatisticRow("File Size (Est.)", stats.EstimatedFileSize);
            AddStatisticRow("Unique Characters", stats.UniqueCharacters.ToString());
            AddStatisticRow("Avg. Text Length", $"{stats.AverageTextLength:F0} chars");
            AddStatisticRow("Condition Nodes", stats.ConditionNodes.ToString());
            AddStatisticRow("End Nodes", stats.EndNodes.ToString());
            AddStatisticRow("Max Graph Depth", stats.MaxDepth.ToString());
            AddStatisticRow("Player Options", stats.PlayerOptions.ToString());
            AddStatisticRow("Wire Nodes", stats.WireNodes.ToString());
            AddStatisticRow("Random Branches", stats.RandomBranches.ToString());
            AddDepthHistogramSection();
            AddReadingTimeSection();

            AddRoleBalanceSection(_roleBalanceStats ?? new List<CharacterStat>());
        }
        private void AddRoleBalanceSection(List<CharacterStat> stats)
        {
            // Заголовок
            var headerRow = new VisualElement { style = { flexDirection = FlexDirection.Row, marginBottom = 6 } };
            string charCountText = stats?.Count > 0 ? $"{stats.Count} characters" : "0 characters";
            var headerLabel = new Label($"Role Balance ({charCountText})")
            {
                style =
{
fontSize = 11,
color = new StyleColor(new Color(0.85f, 0.85f, 0.85f)),
unityFontStyleAndWeight = FontStyle.Bold
}
            };
            headerRow.Add(headerLabel);
            _contentContainer.Add(headerRow);
            // Обработка отсутствия данных
            if (stats == null || stats.Count == 0)
            {
                var noDataLabel = new Label("No speech nodes with speakers found.")
                {
                    style =
{
fontSize = 10,
color = new StyleColor(Color.gray),
marginLeft = 10
}
                };
                _contentContainer.Add(noDataLabel);
                return;
            }
            // Контейнер полосы — фон серый для контраста
            var barContainer = new VisualElement
            {
                style =
{
flexDirection = FlexDirection.Row,
height = 24,
marginBottom = 12,
backgroundColor = new StyleColor(new Color(0.25f, 0.25f, 0.25f, 1f)), // серый фон
overflow = Overflow.Hidden
// УДАЛЕНО: borderRadius (ошибка 1 и 2) — закругление устанавливается через отдельные свойства
}
            };
            // Сегменты персонажей — ИСПРАВЛЕНО: добавлена высота и правильная установка тултипа
            foreach (var stat in stats)
            {
                if (stat.Percentage < 0.5f) continue; // Скрыть микросегменты
                Color displayColor = stat.Color;
                if (displayColor.a == 0) displayColor.a = 1f; // нормализация прозрачности
                var segment = new VisualElement
                {
                    style =
{
width = new StyleLength(new Length(stat.Percentage, LengthUnit.Percent)),
height = 24, // ← КЛЮЧЕВОЕ ИСПРАВЛЕНИЕ: явная высота!
backgroundColor = new StyleColor(displayColor),
// УДАЛЕНО: borderRadius — закругление не поддерживается для сегментов внутри полосы
}
                };
                // ИСПРАВЛЕНО (ошибка 3): тултип устанавливается НАПРЯМУЮ на элемент, а не через стиль
                segment.tooltip = $"{stat.CharacterName}: {stat.Percentage:F1}% ({stat.CharCount} chars)";
                barContainer.Add(segment);
            }
            _contentContainer.Add(barContainer);
        }
        private void AddStatisticRow(string label, string value)
        {
            var row = new VisualElement { style = { flexDirection = FlexDirection.Row, justifyContent = Justify.SpaceBetween, marginBottom = 6, alignItems = Align.Center } };
            var labelElement = new Label(label) { style = { fontSize = 11, color = new StyleColor(new Color(0.85f, 0.85f, 0.85f)) } };
            var valueElement = new Label(value) { style = { fontSize = 11, color = new StyleColor(new Color(0.6f, 0.9f, 0.7f)), unityFontStyleAndWeight = FontStyle.Bold } };
            row.Add(labelElement);
            row.Add(valueElement);
            _contentContainer.Add(row);
        }
        private DialogueStatistics CalculateStatistics()
        {
            var stats = new DialogueStatistics();
            var nodes = _graphView.nodes.ToList();
            var edges = _graphView.edges.ToList();
            // 1. Общее количество нодов (без EntryNode)
            stats.TotalNodes = nodes.Count(n => n is BaseNode && !(n is EntryNode));
            // 2. Количество связей
            stats.TotalConnections = edges.Count;
            // 3. Speech ноды (% от общего количества)
            var speechNodes = nodes.OfType<BaseNode>()
            .Count(n => n is SpeechNode || n is SpeechNodeText ||
            n is SpeechNodeImage || n is SpeechNodeRandText);
            stats.SpeechNodePercentage = stats.TotalNodes > 0 ? (speechNodes * 100f / stats.TotalNodes) : 0f;
            // 4. Оценка размера файла
            stats.EstimatedFileSize = EstimateFileSize();
            // 5. Баланс ролей
            _roleBalanceStats = CalculateRoleBalance(nodes);
            stats.RoleBalance = _roleBalanceStats;
            stats.UniqueCharacters = _roleBalanceStats.Count;
            // 6. Средняя длина текста
            var textLengths = new List<int>();
            foreach (var node in nodes.OfType<SpeechNodeText>())
            {
                if (!string.IsNullOrEmpty(node.DialogueText))
                    textLengths.Add(node.DialogueText.Length);
            }
            stats.AverageTextLength = (float)(textLengths.Count > 0 ? textLengths.Average() : 0f);
            // 7. Условные ноды
            stats.ConditionNodes = nodes.Count(n =>
            n is IntConditionNode || n is StringConditionNode ||
            n is CharacterIntConditionNode);
            // 8. End ноды
            stats.EndNodes = nodes.Count(n => n is EndNode);
            // 9. Максимальная глубина графа
            stats.MaxDepth = CalculateMaxDepth();
            // 10. Опции игрока
            stats.PlayerOptions = nodes.Count(n =>
            n is OptionNode || n is OptionNodeText ||
            n is OptionNodeImage || n is TimerNode);
            // 11. Wire ноды
            stats.WireNodes = nodes.Count(n => n is WireNode);
            // 12. Random Branch ноды
            stats.RandomBranches = nodes.Count(n => n is RandomBranchNode);
            return stats;
        }

        /// <summary>
        /// Расчёт баланса ролей — ИСПРАВЛЕНО: принимает IEnumerable для совместимости
        /// </summary>
        private List<CharacterStat> CalculateRoleBalance(IEnumerable<GraphElement> nodes)
        {
            var characterCharCounts = new Dictionary<string, int>();
            var characterColors = new Dictionary<string, Color>();
            // SpeechNodeText — подсчёт символов в тексте
            foreach (var node in nodes.OfType<SpeechNodeText>())
            {
                if (node.Speaker != null && !string.IsNullOrEmpty(node.Speaker.name) &&
                !string.IsNullOrEmpty(node.DialogueText))
                {
                    string charName = node.Speaker.name;
                    int charCount = node.DialogueText.Length;
                    if (!characterCharCounts.ContainsKey(charName))
                    {
                        characterCharCounts[charName] = 0;
                        characterColors[charName] = GetValidNameColor(node.Speaker.NameColor);
                    }
                    characterCharCounts[charName] += charCount;
                }
            }
            // SpeechNodeRandText — подсчёт средневзвешенного количества символов
            foreach (var node in nodes.OfType<SpeechNodeRandText>())
            {
                if (node.Speaker != null && !string.IsNullOrEmpty(node.Speaker.name))
                {
                    string charName = node.Speaker.name;
                    float totalWeight = node.variantElements.Sum(v => v.Data.WeightPercent);
                    int weightedCharCount = 0;
                    foreach (var variant in node.variantElements)
                    {
                        if (!string.IsNullOrEmpty(variant.Data.Text))
                        {
                            float weightRatio = totalWeight > 0 ? variant.Data.WeightPercent / totalWeight : 0f;
                            weightedCharCount += (int)(variant.Data.Text.Length * weightRatio);
                        }
                    }
                    if (weightedCharCount > 0)
                    {
                        if (!characterCharCounts.ContainsKey(charName))
                        {
                            characterCharCounts[charName] = 0;
                            characterColors[charName] = GetValidNameColor(node.Speaker.NameColor);
                        }
                        characterCharCounts[charName] += weightedCharCount;
                    }
                }
            }
            // SpeechNodeImage — фиксированный вес (100 символов за изображение)
            foreach (var node in nodes.OfType<SpeechNodeImage>())
            {
                if (node.Speaker != null && !string.IsNullOrEmpty(node.Speaker.name))
                {
                    string charName = node.Speaker.name;
                    int charCount = 100; // условный вес для изображений
                    if (!characterCharCounts.ContainsKey(charName))
                    {
                        characterCharCounts[charName] = 0;
                        characterColors[charName] = GetValidNameColor(node.Speaker.NameColor);
                    }
                    characterCharCounts[charName] += charCount;
                }
            }
            // Расчёт процентов
            int totalChars = characterCharCounts.Values.Sum();
            var roleBalance = new List<CharacterStat>();
            foreach (var kvp in characterCharCounts.OrderByDescending(x => x.Value))
            {
                string charName = kvp.Key;
                int count = kvp.Value;
                float percentage = totalChars > 0 ? (count * 100f / totalChars) : 0f;
                roleBalance.Add(new CharacterStat
                {
                    CharacterName = charName,
                    CharCount = count,
                    Percentage = percentage,
                    Color = characterColors[charName]
                });
            }
            return roleBalance;
        }
        private Dictionary<int, List<BaseNode>> CalculateDepthDistribution()
        {
            var distribution = new Dictionary<int, List<BaseNode>>();
            var visited = new HashSet<string>();
            var entryNode = _graphView.nodes.FirstOrDefault(n => n is EntryNode) as EntryNode;
            if (entryNode == null) return distribution;
            // BFS для определения глубины каждой ноды
            var queue = new Queue<(BaseNode node, int depth)>();
            queue.Enqueue((entryNode, 0));
            visited.Add(entryNode.GUID);
            while (queue.Count > 0)
            {
                var (currentNode, depth) = queue.Dequeue();
                // Инициализируем список для текущей глубины
                if (!distribution.ContainsKey(depth))
                    distribution[depth] = new List<BaseNode>();
                distribution[depth].Add(currentNode);
                // Обходим все исходящие соединения
                foreach (var port in currentNode.outputContainer.Children().OfType<Port>())
                {
                    foreach (var edge in port.connections)
                    {
                        var nextNode = edge.input?.node as BaseNode;
                        if (nextNode != null && !visited.Contains(nextNode.GUID) && !(nextNode is EntryNode))
                        {
                            visited.Add(nextNode.GUID);
                            queue.Enqueue((nextNode, depth + 1));
                        }
                    }
                }
            }
            return distribution;
        }

        /// <summary>
        /// Рассчитывает оценку времени чтения диалога на основе количества слов
        /// </summary>
        private float CalculateReadingTimeMinutes()
        {
            var nodes = _graphView.nodes.ToList();
            int totalWords = 0;

            // Подсчёт слов в обычных текстовых нодах
            foreach (var node in nodes.OfType<SpeechNodeText>())
            {
                if (!string.IsNullOrEmpty(node.DialogueText))
                    totalWords += CountWords(node.DialogueText);
            }

            // Подсчёт слов во взвешенных вариантах (с учётом вероятности)
            foreach (var node in nodes.OfType<SpeechNodeRandText>())
            {
                float totalWeight = node.variantElements.Sum(v => v.Data.WeightPercent);
                if (totalWeight <= 0) continue;

                foreach (var variant in node.variantElements)
                {
                    if (!string.IsNullOrEmpty(variant.Data.Text))
                    {
                        int words = CountWords(variant.Data.Text);
                        float weightRatio = variant.Data.WeightPercent / totalWeight;
                        totalWords += (int)(words * weightRatio);
                    }
                }
            }

            // Получаем скорость чтения из настроек
            int wordsPerMinute = GetReadingSpeedFromSettings();

            return totalWords / (float)wordsPerMinute;
        }

        private int GetReadingSpeedFromSettings()
        {
            // Загружаем настройки
            DialogueSettingsData settings = null;
            string[] guids = AssetDatabase.FindAssets("t:DialogueSettingsData");
            if (guids.Length > 0)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[0]);
                settings = AssetDatabase.LoadAssetAtPath<DialogueSettingsData>(path);
            }

            // Возвращаем настроенную скорость или значение по умолчанию
            return settings?.Statistics.ReadingSpeedWordsPerMinute ?? 200;
        }

        /// <summary>
        /// Подсчитывает количество слов в тексте, игнорируя TMP-теги
        /// </summary>
        private int CountWords(string text)
        {
            if (string.IsNullOrEmpty(text))
                return 0;

            // Удаляем все TMP-теги (<b>, <i>, <color=#...> и т.д.)
            string cleanText = Regex.Replace(text, @"<[^>]+>", "");

            // Разделяем по пробелам, знакам препинания и переносам строк
            var words = Regex.Split(cleanText, @"[\s\p{P}]+")
                .Where(w => !string.IsNullOrWhiteSpace(w))
                .ToList();

            return words.Count;
        }

        /// <summary>
        /// Добавляет секцию оценки времени чтения в статистику с улучшенным дизайном спидометра
        /// </summary>
        private void AddReadingTimeSection()
        {
            // Удаляем предыдущую секцию, если существует
            if (_readingTimeContainer != null && _readingTimeContainer.parent != null)
                _contentContainer.Remove(_readingTimeContainer);

            // Создаём контейнер секции
            _readingTimeContainer = new VisualElement
            {
                style =
        {
            flexDirection = FlexDirection.Column,
            alignItems = Align.Center,
            marginBottom = 15,
            marginTop = 10
        }
            };

            // Заголовок секции
            var headerLabel = new Label("Оценка времени чтения")
            {
                style =
        {
            fontSize = 14,
            color = new StyleColor(new Color(0.85f, 0.85f, 0.85f)),
            unityFontStyleAndWeight = FontStyle.Bold,
            marginBottom = 8
        }
            };
            _readingTimeContainer.Add(headerLabel);

            // Текстовое отображение времени (крупный шрифт)
            _readingTimeValueLabel = new Label("0 мин 0 сек")
            {
                style =
        {
            fontSize = 24,
            unityFontStyleAndWeight = FontStyle.Bold,
            color = new StyleColor(new Color(0.6f, 0.9f, 0.7f)),
            marginBottom = 4
        }
            };
            _readingTimeContainer.Add(_readingTimeValueLabel);

            // Описание
            _readingTimeLabel = new Label("Полное время прохождения диалога")
            {
                style =
        {
            fontSize = 11,
            color = new StyleColor(new Color(0.7f, 0.7f, 0.7f)),
            unityTextAlign = TextAnchor.MiddleCenter,
            maxWidth = 280
        }
            };
            _readingTimeContainer.Add(_readingTimeLabel);

            _contentContainer.Add(_readingTimeContainer);
            UpdateReadingTimeDisplay();
        }


        /// <summary>
        /// Создает сегмент градиентной шкалы без использования clipMode
        /// </summary>
        private void CreateGradientSegment(float startAngle, float endAngle, Color color, VisualElement parent)
        {
            // Создаем сегмент как треугольник через наложение элементов
            var segment = new VisualElement
            {
                style =
        {
            position = Position.Absolute,
            width = 180,
            height = 180,
            borderTopLeftRadius = 90,
            borderTopRightRadius = 90,
            borderBottomLeftRadius = 90,
            borderBottomRightRadius = 90,
            backgroundColor = new StyleColor(color),
            transformOrigin = new TransformOrigin { x = Length.Percent(50), y = Length.Percent(100) }
        }
            };

            // Поворачиваем сегмент на начальный угол
            segment.style.rotate = new StyleRotate(new Rotate(startAngle));

            // Создаем маску для обрезки сегмента до нужного угла
            var mask = new VisualElement
            {
                style =
        {
            position = Position.Absolute,
            width = 90,
            height = 180,
            backgroundColor = new StyleColor(new Color(0.18f, 0.18f, 0.18f, 1f)),
            overflow = Overflow.Hidden // ← ИСПРАВЛЕНО: вместо clipMode
        }
            };

            segment.Add(mask);
            parent.Add(segment);
        }

        /// <summary>
        /// Обновляет отображение времени чтения
        /// </summary>
        [System.Obsolete]
        private void UpdateReadingTimeDisplay()
        {
            float readingTime = CalculateReadingTimeMinutes();
            string formattedTime = FormatReadingTime(readingTime);

            if (_readingTimeValueLabel != null)
                _readingTimeValueLabel.text = formattedTime;

            // Добавляем цветовую индикацию в зависимости от длительности
            if (_readingTimeValueLabel != null)
            {
                if (readingTime < 5f)
                    _readingTimeValueLabel.style.color = new StyleColor(new Color(0.6f, 0.9f, 0.7f)); // Зелёный
                else if (readingTime < 15f)
                    _readingTimeValueLabel.style.color = new StyleColor(new Color(0.9f, 0.85f, 0.5f)); // Жёлтый
                else
                    _readingTimeValueLabel.style.color = new StyleColor(new Color(0.95f, 0.6f, 0.6f)); // Красный
            }
        }

        /// <summary>
        /// Создает цветовой сегмент дуги спидометра
        /// </summary>
        private void CreateArcSegment(float startAngle, float arcAngle, Color color, VisualElement parent)
        {
            var segment = new VisualElement
            {
                style =
        {
            position = Position.Absolute,
            width = 180,
            height = 180,
            borderTopLeftRadius = 90,
            borderTopRightRadius = 90,
            borderBottomLeftRadius = 90,
            borderBottomRightRadius = 90,
            backgroundColor = new StyleColor(color),
            transformOrigin = new TransformOrigin { x = Length.Percent(50), y = Length.Percent(100) },
            overflow = Overflow.Hidden
        }
            };
            segment.style.rotate = new StyleRotate(new Rotate(startAngle));

            // Маска для создания сектора (прямоугольник, обрезающий лишнее)
            var mask = new VisualElement
            {
                style =
        {
            position = Position.Absolute,
            width = 90,
            height = 180,
            backgroundColor = new StyleColor(new Color(0.18f, 0.18f, 0.18f, 1f)),
            overflow = Overflow.Hidden
        }
            };

            // Вторая маска для ограничения угла дуги
            if (arcAngle < 180f)
            {
                var angleMask = new VisualElement
                {
                    style =
            {
                position = Position.Absolute,
                width = 180,
                height = 180,
                borderTopLeftRadius = 90,
                borderTopRightRadius = 90,
                borderBottomLeftRadius = 90,
                borderBottomRightRadius = 90,
                backgroundColor = new StyleColor(new Color(0.18f, 0.18f, 0.18f, 1f)),
                transformOrigin = new TransformOrigin { x = Length.Percent(50), y = Length.Percent(100) },
                overflow = Overflow.Hidden
            }
                };
                angleMask.style.rotate = new StyleRotate(new Rotate(-arcAngle));
                segment.Add(angleMask);
            }

            segment.Add(mask);
            parent.Add(segment);
        }


        /// <summary>
        /// Форматирует время в формат "X мин Y сек"
        /// </summary>
        private string FormatReadingTime(float minutes)
        {
            int totalSeconds = (int)(minutes * 60);
            int mins = totalSeconds / 60;
            int secs = totalSeconds % 60;
            return $"{mins} мин {secs} сек";
        }

        private void AddDepthHistogramSection()
        {
            _histogramBars.Clear();

            var headerRow = new VisualElement { style = { flexDirection = FlexDirection.Row, marginBottom = 6 } };
            var headerLabel = new Label("Depth Analysis (Plot Structure)")
            {
                style =
                {
                    fontSize = 11,
                    color = new StyleColor(new Color(0.85f, 0.85f, 0.85f)),
                    unityFontStyleAndWeight = FontStyle.Bold
                }
            };
            headerRow.Add(headerLabel);
            _contentContainer.Add(headerRow);

            _depthHistogramContainer = new VisualElement
            {
                style =
                {
                    flexDirection = FlexDirection.Column,
                    marginBottom = 15,
                    backgroundColor = new StyleColor(new Color(0.2f, 0.2f, 0.2f, 1f)),
                    paddingTop = 8,
                    paddingBottom = 8,
                    paddingLeft = 8,
                    paddingRight = 8,
                    borderTopLeftRadius = 4,
                    borderTopRightRadius = 4,
                    borderBottomLeftRadius = 4,
                    borderBottomRightRadius = 4
                }
            };
            // Вычисляем распределение по глубине
            _depthDistributionCache = CalculateDepthDistribution();
            if (_depthDistributionCache.Count == 0)
            {
                var noDataLabel = new Label("No graph structure to analyze")
                {
                    style =
                    {
                        fontSize = 10,
                        color = new StyleColor(Color.gray),
                        marginLeft = 10,
                        marginTop = 5
                    }
                };
                _depthHistogramContainer.Add(noDataLabel);
                _contentContainer.Add(_depthHistogramContainer);
                return;
            }
            // Находим максимальное количество нод на уровне для нормализации высоты
            int maxNodesAtLevel = _depthDistributionCache.Values.Max(nodes => nodes.Count);
            int totalLevels = _depthDistributionCache.Keys.Max() + 1;
            // Создаем контейнер для баров гистограммы
            var barsContainer = new VisualElement
            {
                style =
                {
                    flexDirection = FlexDirection.Row,
                    height = 100,
                    alignItems = Align.FlexEnd,
                    justifyContent = Justify.FlexStart,
                    marginTop = 10
                }
            };
            // Создаем бары для каждого уровня глубины
            for (int depth = 0; depth < totalLevels; depth++)
            {
                if (!_depthDistributionCache.TryGetValue(depth, out var nodesAtDepth))
                    continue;
                int nodeCount = nodesAtDepth.Count;
                float barHeight = nodeCount > 0 ? (nodeCount * 100f / maxNodesAtLevel) : 0f;
                // Контейнер для бара и подписи
                var barColumn = new VisualElement
                {
                    style =
                    {
                        flexDirection = FlexDirection.Column,
                        alignItems = Align.Center,
                        marginRight = 4,
                        marginLeft = 4
                    }
                };
                // Бар гистограммы
                var bar = new VisualElement
                {
                    style =
                    {
                        width = 24,
                        backgroundColor = new StyleColor(new Color(0.4f, 0.7f, 1f, 1f)),
                        borderTopLeftRadius = 2,
                        borderTopRightRadius = 2,
                        height = barHeight > 0 ? new StyleLength(new Length(barHeight, LengthUnit.Percent)) : new StyleLength(1f)
                    }
                };
                // Подпись уровня (Act N)
                var depthLabel = new Label($"")
                {
                    style =
                    {
                        fontSize = 9,
                        color = new StyleColor(Color.white),
                        unityTextAlign = TextAnchor.MiddleCenter,
                        marginTop = 4,
                        width = 24
                    }
                };
                // Подпись количества нод
                var countLabel = new Label($"{nodeCount}")
                {
                    style =
                    {
                        fontSize = 9,
                        color = new StyleColor(Color.white),
                        unityTextAlign = TextAnchor.MiddleCenter,
                        position = Position.Absolute,
                        bottom = barHeight > 0 ? new StyleLength(new Length(barHeight, LengthUnit.Percent)) : 0f,
                        width = 24
                    }
                };
                // Интерактивность: подсветка нод при наведении
                bar.RegisterCallback<PointerEnterEvent>(evt =>
                {
                    HighlightNodesAtDepth(depth);
                    bar.style.backgroundColor = new StyleColor(new Color(0.6f, 0.9f, 1f, 1f));
                    countLabel.style.color = new StyleColor(new Color(0.3f, 0.3f, 1f));
                });
                bar.RegisterCallback<PointerLeaveEvent>(evt =>
                {
                    ClearNodeHighlights();
                    bar.style.backgroundColor = new StyleColor(new Color(0.4f, 0.7f, 1f, 1f));
                    countLabel.style.color = new StyleColor(Color.white);
                });
                barColumn.Add(countLabel);
                barColumn.Add(bar);
                barColumn.Add(depthLabel);
                barsContainer.Add(barColumn);
                _histogramBars.Add(bar);
            }
            // Подписи осей
            var axisLabels = new VisualElement
            {
                style =
                {
                    flexDirection = FlexDirection.Row,
                    justifyContent = Justify.SpaceBetween,
                    marginTop = 4
                }
            };
            var yLabel = new Label("Nodes")
            {
                style =
                {
                    fontSize = 8,
                    color = new StyleColor(new Color(0.7f, 0.7f, 0.7f)),
                    unityFontStyleAndWeight = FontStyle.Italic
                }
            };
            var xLabel = new Label("Depth Level")
            {
                style =
                {
                    fontSize = 8,
                    color = new StyleColor(new Color(0.7f, 0.7f, 0.7f)),
                    unityFontStyleAndWeight = FontStyle.Italic,
                    alignSelf = Align.FlexEnd,
                    marginTop = 5
                }
            };
            axisLabels.Add(yLabel);
            axisLabels.Add(xLabel);
            _depthHistogramContainer.Add(new Label("Nodes per depth level")
            {
                style = { fontSize = 9, color = new StyleColor(new Color(0.7f, 0.9f, 1f)), marginBottom = 5 }
            });
            _depthHistogramContainer.Add(barsContainer);
            _depthHistogramContainer.Add(axisLabels);
            _contentContainer.Add(_depthHistogramContainer);
        }
        private void HighlightNodesAtDepth(int depth)
        {
            if (_depthDistributionCache == null || !_depthDistributionCache.ContainsKey(depth))
                return;
            // Сохраняем текущие выделенные ноды
            _highlightedNodesCache = _graphView.selection.OfType<BaseNode>().ToArray();
            // Снимаем текущее выделение
            _graphView.ClearSelection();
            // Подсвечиваем ноды нужной глубины
            foreach (var node in _depthDistributionCache[depth])
            {
                if (node != null && node.parent != null)
                {
                    // Сохраняем оригинальный цвет фона
                    var originalColor = node.style.backgroundColor;
                    node.userData = originalColor; // Сохраняем в userData для восстановления
                                                   // Применяем подсветку
                    node.style.backgroundColor = new StyleColor(new Color(0.3f, 0.6f, 1f, 0.3f));
                    node.AddToClassList("depth-highlighted");
                }
            }
            // Прокручиваем к первой ноде уровня для лучшей видимости
            if (_depthDistributionCache[depth].Count > 0)
            {
                var firstNode = _depthDistributionCache[depth][0];
                if (firstNode != null)
                {
                    // ИСПРАВЛЕНО ОШИБКА 3: заменён прямой вызов приватного метода на публичный аналог
                    _graphView.ScrollToNode(firstNode.GUID);
                }
            }
        }
        private void ClearNodeHighlights()
        {
            if (_highlightedNodesCache == null)
                return;
            // Восстанавливаем оригинальные цвета нод
            foreach (var node in _graphView.nodes.OfType<BaseNode>())
            {
                if (node.ClassListContains("depth-highlighted"))
                {
                    node.RemoveFromClassList("depth-highlighted");
                    // Восстанавливаем оригинальный цвет из userData
                    if (node.userData is StyleColor originalColor)
                    {
                        node.style.backgroundColor = originalColor;
                        node.userData = null;
                    }
                    else
                    {
                        node.style.backgroundColor = StyleKeyword.Null;
                    }
                }
            }
            // Восстанавливаем предыдущее выделение
            _graphView.ClearSelection();
            foreach (var node in _highlightedNodesCache)
            {
                if (node != null && node.parent != null)
                {
                    _graphView.AddToSelection(node);
                }
            }
            _highlightedNodesCache = null;
        }
        /// <summary>
        /// Нормализация цвета (проверка прозрачности)
        /// </summary>
        private Color GetValidNameColor(Color color)
        {
            return color.a == 0 ? new Color(color.r, color.g, color.b, 1f) : color;
        }
        private string EstimateFileSize()
        {
            var container = _graphView.parent?.parent?.Q<ObjectField>("Dialogue File")?.value as DialogueContainer;
            if (container == null)
                return "~" + (50 + (_graphView.nodes.ToList().Count * 2) + (_graphView.edges.ToList().Count * 1.5f)).ToString("F0") + " KB";
            var path = AssetDatabase.GetAssetPath(container);
            if (string.IsNullOrEmpty(path) || !System.IO.File.Exists(path))
                return "~" + (50 + (_graphView.nodes.ToList().Count * 2) + (_graphView.edges.ToList().Count * 1.5f)).ToString("F0") + " KB";
            var fileInfo = new System.IO.FileInfo(path);
            if (fileInfo.Length < 1024)
                return $"{fileInfo.Length} B";
            else if (fileInfo.Length < 1048576)
                return $"{fileInfo.Length / 1024.0f:F1} KB";
            else
                return $"{fileInfo.Length / 1048576.0f:F2} MB";
        }
        private int CalculateMaxDepth()
        {
            // Упрощенный расчет глубины через обход графа от EntryNode
            var entryNode = _graphView.nodes.FirstOrDefault(n => n is EntryNode) as EntryNode;
            if (entryNode == null) return 0;
            var visited = new HashSet<string>();
            return TraverseDepth(entryNode, visited);
        }
        private int TraverseDepth(BaseNode node, HashSet<string> visited)
        {
            if (node == null || visited.Contains(node.GUID)) return 0;
            visited.Add(node.GUID);
            var maxDepth = 0;
            foreach (var port in node.outputContainer.Children().OfType<Port>())
            {
                foreach (var edge in port.connections)
                {
                    var nextNode = edge.input?.node as BaseNode;
                    if (nextNode != null && !(nextNode is EntryNode))
                        maxDepth = Mathf.Max(maxDepth, TraverseDepth(nextNode, visited));
                }
            }
            return 1 + maxDepth;
        }

        private class DialogueStatistics
        {
            public int TotalNodes { get; set; }
            public int TotalConnections { get; set; }
            public float SpeechNodePercentage { get; set; }
            public string EstimatedFileSize { get; set; }
            public int UniqueCharacters { get; set; }
            public float AverageTextLength { get; set; }
            public int ConditionNodes { get; set; }
            public int EndNodes { get; set; }
            public int MaxDepth { get; set; }
            public int PlayerOptions { get; set; }
            public int WireNodes { get; set; }
            public int RandomBranches { get; set; }
            public List<CharacterStat> RoleBalance { get; set; } = new List<CharacterStat>();
        }
    }
}