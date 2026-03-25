// ===== Исправленный DialogueNodeAligner.cs =====
using DialogueSystem.Editor;
using System.Collections.Generic;
using System.Linq;
using UnityEditor.Experimental.GraphView;  // ← ИСПРАВЛЕНО: был UnityEditor.Graphs
using UnityEngine;

/// <summary>
/// Класс для автоматического выравнивания узлов диалогового графа.
/// Использует алгоритм Sugiyama с минимизацией пересечений.
/// </summary>
public static class DialogueNodeAligner
{
    // === Константы ===
    private const float HORIZONTAL_SPACING = 350f;
    private const float VERTICAL_SPACING = 200f;
    private const float LAYER_SPACING = 450f;
    private const float START_X = 100f;
    private const float START_Y = 100f;
    private const float NODE_WIDTH = 250f;
    private const float NODE_HEIGHT = 150f;

    /// <summary>
    /// Главная функция выравнивания всех узлов графа.
    /// </summary>
    public static void Align(DialogueGraphView graphView, AlignSettings settings = null)
    {
        if (graphView == null)
        {
            Debug.LogWarning("[DialogueNodeAligner] GraphView is null");
            return;
        }

        var config = settings ?? new AlignSettings();

        // === Шаг 1: Подготовка данных ===
        var allNodes = graphView.nodes.ToList().Cast<BaseNode>().ToList();
        List<BaseNode> nodesToAlign;

        if (config.IgnoreNoteNodes)
        {
            nodesToAlign = allNodes.Where(n => !(n is NoteNode)).ToList();
            int ignoredCount = allNodes.Count - nodesToAlign.Count;
            Debug.Log($"[DialogueNodeAligner] Ignoring {ignoredCount} NoteNode(s)");
        }
        else
        {
            nodesToAlign = allNodes;
        }

        var edges = graphView.edges.ToList();  // ← Теперь правильный тип Edge

        if (nodesToAlign.Count == 0)
        {
            Debug.Log("[DialogueNodeAligner] No nodes to align");
            return;
        }

        // === Шаг 2: Инициализация ===
        var entryNode = nodesToAlign.FirstOrDefault(n => n.EntryPoint);
        if (entryNode == null)
        {
            Debug.LogWarning("[DialogueNodeAligner] EntryNode not found. Using first node as root.");
            entryNode = nodesToAlign.FirstOrDefault();
        }

        // === Шаг 3: Цикл расстановки ===
        // 3.1 Построение структуры графа
        var graphStructure = BuildGraphStructure(nodesToAlign, edges, entryNode);

        // 3.2 Расчёт слоёв (BFS)
        var layers = CalculateLayers(graphStructure, entryNode);

        // 3.3 Минимизация пересечений (Barycenter)
        if (config.MinimizeCrossings)
        {
            MinimizeCrossings(layers, graphStructure);
        }

        // 3.4 Расчёт финальных координат
        var positions = CalculatePositions(layers, config);

        // 3.5 Применение позиций
        ApplyPositions(nodesToAlign, positions);

        Debug.Log($"[DialogueNodeAligner] Aligned {nodesToAlign.Count} nodes in {layers.Count} layers");
    }

    // === ВСПОМОГАТЕЛЬНЫЕ МЕТОДЫ ===

    private static GraphStructure BuildGraphStructure(List<BaseNode> nodes, List<Edge> edges, BaseNode entryNode)
    {
        var structure = new GraphStructure
        {
            Nodes = nodes,
            EntryNode = entryNode,
            OutgoingEdges = new Dictionary<string, List<EdgeInfo>>(),
            IncomingEdges = new Dictionary<string, List<EdgeInfo>>()
        };

        // Инициализация пустых списков для каждого узла
        foreach (var node in nodes)
        {
            structure.OutgoingEdges[node.GUID] = new List<EdgeInfo>();
            structure.IncomingEdges[node.GUID] = new List<EdgeInfo>();
        }

        // Заполнение словарей связей
        foreach (var edge in edges)
        {
            var outputNode = edge.output?.node as BaseNode;  // ← Теперь работает
            var inputNode = edge.input?.node as BaseNode;    // ← Теперь работает
            if (outputNode == null || inputNode == null) continue;

            var edgeInfo = new EdgeInfo
            {
                SourceGuid = outputNode.GUID,
                TargetGuid = inputNode.GUID,
                PortName = edge.output.portName,  // ← Теперь работает
                Edge = edge
            };

            structure.OutgoingEdges[outputNode.GUID].Add(edgeInfo);
            structure.IncomingEdges[inputNode.GUID].Add(edgeInfo);
        }

        return structure;
    }

    private static List<List<BaseNode>> CalculateLayers(GraphStructure structure, BaseNode entryNode)
    {
        var layers = new List<List<BaseNode>>();
        var visited = new HashSet<string>();
        var nodeToLayer = new Dictionary<string, int>();
        var queue = new Queue<(BaseNode node, int layer)>();

        queue.Enqueue((entryNode, 0));
        visited.Add(entryNode.GUID);
        nodeToLayer[entryNode.GUID] = 0;

        // BFS обход
        while (queue.Count > 0)
        {
            var (currentNode, currentLayer) = queue.Dequeue();

            while (layers.Count <= currentLayer)
                layers.Add(new List<BaseNode>());

            layers[currentLayer].Add(currentNode);

            if (structure.OutgoingEdges.TryGetValue(currentNode.GUID, out var outgoingEdges))
            {
                var sortedEdges = outgoingEdges
                    .OrderBy(e => e.PortName)
                    .ThenBy(e => e.TargetGuid)
                    .ToList();

                foreach (var edge in sortedEdges)
                {
                    if (!visited.Contains(edge.TargetGuid))
                    {
                        visited.Add(edge.TargetGuid);
                        nodeToLayer[edge.TargetGuid] = currentLayer + 1;
                        var targetNode = structure.Nodes.FirstOrDefault(n => n.GUID == edge.TargetGuid);
                        if (targetNode != null)
                            queue.Enqueue((targetNode, currentLayer + 1));
                    }
                }
            }
        }

        // Обработка изолированных узлов
        foreach (var node in structure.Nodes)
        {
            if (!visited.Contains(node.GUID))
            {
                int layer = FindBestLayerForUnconnectedNode(node, structure, nodeToLayer, layers.Count);
                while (layers.Count <= layer)
                    layers.Add(new List<BaseNode>());
                layers[layer].Add(node);
                visited.Add(node.GUID);
            }
        }

        return layers;
    }

    private static int FindBestLayerForUnconnectedNode(BaseNode node, GraphStructure structure,
        Dictionary<string, int> nodeToLayer, int maxLayer)
    {
        if (structure.OutgoingEdges.TryGetValue(node.GUID, out var outgoing) && outgoing.Count > 0)
        {
            int minTargetLayer = int.MaxValue;
            foreach (var edge in outgoing)
            {
                if (nodeToLayer.TryGetValue(edge.TargetGuid, out int targetLayer))
                    minTargetLayer = Mathf.Min(minTargetLayer, targetLayer);
            }
            if (minTargetLayer != int.MaxValue)
                return minTargetLayer - 1;
        }
        return maxLayer;
    }

    private static void MinimizeCrossings(List<List<BaseNode>> layers, GraphStructure structure)
    {
        if (layers.Count < 2) return;

        // 3 итерации для стабилизации
        for (int iteration = 0; iteration < 3; iteration++)
        {
            // Сверху-вниз
            for (int i = 1; i < layers.Count; i++)
            {
                layers[i] = OrderLayerByBarycenter(layers[i], layers[i - 1], structure, true);
            }
            // Снизу-вверх
            for (int i = layers.Count - 2; i >= 0; i--)
            {
                layers[i] = OrderLayerByBarycenter(layers[i], layers[i + 1], structure, false);
            }
        }
    }

    private static List<BaseNode> OrderLayerByBarycenter(List<BaseNode> currentLayer,
        List<BaseNode> referenceLayer, GraphStructure structure, bool useIncomingEdges)
    {
        var nodeBarycenters = new List<(BaseNode node, float barycenter, int connections)>();

        foreach (var node in currentLayer)
        {
            var edges = useIncomingEdges
                ? structure.IncomingEdges.GetValueOrDefault(node.GUID, new List<EdgeInfo>())
                : structure.OutgoingEdges.GetValueOrDefault(node.GUID, new List<EdgeInfo>());

            float barycenter = 0f;
            int validConnections = 0;

            foreach (var edge in edges)
            {
                string connectedGuid = useIncomingEdges ? edge.SourceGuid : edge.TargetGuid;
                int index = referenceLayer.FindIndex(n => n.GUID == connectedGuid);
                if (index >= 0)
                {
                    barycenter += index;
                    validConnections++;
                }
            }

            barycenter = validConnections > 0 ? barycenter / validConnections : float.MaxValue;

            nodeBarycenters.Add((node, barycenter, validConnections));
        }

        return nodeBarycenters
            .OrderByDescending(x => x.connections > 0)
            .ThenBy(x => x.barycenter)
            .ThenBy(x => x.node.GUID)
            .Select(x => x.node)
            .ToList();
    }

    private static Dictionary<string, Vector2> CalculatePositions(List<List<BaseNode>> layers, AlignSettings config)
    {
        var positions = new Dictionary<string, Vector2>();
        float horizontalSpacing = config.HorizontalSpacing > 0 ? config.HorizontalSpacing : HORIZONTAL_SPACING;
        float verticalSpacing = config.VerticalSpacing > 0 ? config.VerticalSpacing : VERTICAL_SPACING;
        float layerSpacing = config.LayerSpacing > 0 ? config.LayerSpacing : LAYER_SPACING;
        float startX = config.StartX;
        float startY = config.StartY;

        for (int layerIndex = 0; layerIndex < layers.Count; layerIndex++)
        {
            var layer = layers[layerIndex];
            for (int nodeIndex = 0; nodeIndex < layer.Count; nodeIndex++)
            {
                var node = layer[nodeIndex];
                float x = startX + layerIndex * layerSpacing;
                float y = startY + nodeIndex * verticalSpacing;
                positions[node.GUID] = new Vector2(x, y);
            }
        }

        return positions;
    }

    private static void ApplyPositions(List<BaseNode> nodes, Dictionary<string, Vector2> positions)
    {
        foreach (var node in nodes)
        {
            if (positions.TryGetValue(node.GUID, out var position))
            {
                node.SetPosition(new Rect(position, new Vector2(NODE_WIDTH, NODE_HEIGHT)));
            }
        }
    }

    // === ВСПОМОГАТЕЛЬНЫЕ КЛАССЫ ===

    private class GraphStructure
    {
        public List<BaseNode> Nodes;
        public BaseNode EntryNode;
        public Dictionary<string, List<EdgeInfo>> OutgoingEdges;
        public Dictionary<string, List<EdgeInfo>> IncomingEdges;
    }

    private class EdgeInfo
    {
        public string SourceGuid;
        public string TargetGuid;
        public string PortName;
        public Edge Edge;
    }
}

[System.Serializable]
public class AlignSettings
{
    public float HorizontalSpacing = 350f;
    public float VerticalSpacing = 200f;
    public float LayerSpacing = 450f;
    public float StartX = 100f;
    public float StartY = 100f;
    public bool MinimizeCrossings = true;
    public bool IgnoreNoteNodes = true;
}