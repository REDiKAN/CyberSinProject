using System.Collections.Generic;
using System.Linq;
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

            // Стилизация окна (убраны устаревшие свойства)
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

            // ИСПРАВЛЕНО: Передаём НЕПУСТОЙ список статистики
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
                    {
                        maxDepth = Mathf.Max(maxDepth, TraverseDepth(nextNode, visited));
                    }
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