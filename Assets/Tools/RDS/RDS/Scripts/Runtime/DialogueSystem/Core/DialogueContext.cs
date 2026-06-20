using System.Collections.Generic;
using CustomLogger;

namespace DialogueSystem
{
    public class DialogueContext
    {
        public DialogueContainer Container;
        public object CurrentNode;
        public List<object> VisitedNodes;
        public Dictionary<string, int> IntVariables;
        public Dictionary<string, string> StringVariables;
        public Dictionary<string, object> NodeCache;
        public string ReturnPortName;

        public DialogueContext(DialogueContainer container)
        {
            Container = container;
            VisitedNodes = new List<object>();
            IntVariables = new Dictionary<string, int>();
            StringVariables = new Dictionary<string, string>();
            NodeCache = new Dictionary<string, object>();
        }

        public void BuildNodeCache()
        {
            NodeCache.Clear();
            if (Container == null) return;

            foreach (var node in Container.EnumerateAllNodes())
                if (node != null && !string.IsNullOrEmpty(node.Guid)) NodeCache[node.Guid] = node;
        }

        public object GetNodeByGuid(string guid)
        {
            if (string.IsNullOrEmpty(guid)) return null;
            if (NodeCache.TryGetValue(guid, out var node)) return node;
            CUL.LogError("Node not found: " + guid);
            return null;
        }
    }
}