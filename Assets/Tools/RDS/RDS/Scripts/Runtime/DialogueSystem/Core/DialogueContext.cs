using System.Collections.Generic;
using CustomLogger;
using UnityEngine;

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

            if (Container.EntryNodeData != null && !string.IsNullOrEmpty(Container.EntryNodeData.Guid))
                NodeCache[Container.EntryNodeData.Guid] = Container.EntryNodeData;

            foreach (var node in Container.SpeechNodeDatas)
                if (!string.IsNullOrEmpty(node.Guid)) NodeCache[node.Guid] = node;
            foreach (var node in Container.SpeechNodeImageDatas)
                if (!string.IsNullOrEmpty(node.Guid)) NodeCache[node.Guid] = node;
            foreach (var node in Container.OptionNodeDatas)
                if (!string.IsNullOrEmpty(node.Guid)) NodeCache[node.Guid] = node;
            foreach (var node in Container.OptionNodeImageDatas)
                if (!string.IsNullOrEmpty(node.Guid)) NodeCache[node.Guid] = node;
            foreach (var node in Container.IntConditionNodeDatas)
                if (!string.IsNullOrEmpty(node.Guid)) NodeCache[node.Guid] = node;
            foreach (var node in Container.StringConditionNodeDatas)
                if (!string.IsNullOrEmpty(node.Guid)) NodeCache[node.Guid] = node;
            foreach (var node in Container.ModifyIntNodeDatas)
                if (!string.IsNullOrEmpty(node.Guid)) NodeCache[node.Guid] = node;
            foreach (var node in Container.EndNodeDatas)
                if (!string.IsNullOrEmpty(node.Guid)) NodeCache[node.Guid] = node;
            foreach (var node in Container.EventNodeDatas)
                if (!string.IsNullOrEmpty(node.Guid)) NodeCache[node.Guid] = node;
            foreach (var node in Container.CharacterIntConditionNodeDatas)
                if (!string.IsNullOrEmpty(node.Guid)) NodeCache[node.Guid] = node;
            foreach (var node in Container.CharacterModifyIntNodeDatas)
                if (!string.IsNullOrEmpty(node.Guid)) NodeCache[node.Guid] = node;
            foreach (var node in Container.DebugLogNodeDatas)
                if (!string.IsNullOrEmpty(node.Guid)) NodeCache[node.Guid] = node;
            foreach (var node in Container.DebugWarningNodeDatas)
                if (!string.IsNullOrEmpty(node.Guid)) NodeCache[node.Guid] = node;
            foreach (var node in Container.DebugErrorNodeDatas)
                if (!string.IsNullOrEmpty(node.Guid)) NodeCache[node.Guid] = node;
            foreach (var node in Container.SpeechRandNodeDatas)
                if (!string.IsNullOrEmpty(node.Guid)) NodeCache[node.Guid] = node;
            foreach (var node in Container.RandomBranchNodeDatas)
                if (!string.IsNullOrEmpty(node.Guid)) NodeCache[node.Guid] = node;
            foreach (var node in Container.NoteNodeDatas)
                if (!string.IsNullOrEmpty(node.Guid)) NodeCache[node.Guid] = node;
            foreach (var node in Container.TimerNodeDatas)
                if (!string.IsNullOrEmpty(node.Guid)) NodeCache[node.Guid] = node;
            foreach (var node in Container.PauseNodeDatas)
                if (!string.IsNullOrEmpty(node.Guid)) NodeCache[node.Guid] = node;
            foreach (var node in Container.WireNodeDatas)
                if (!string.IsNullOrEmpty(node.Guid)) NodeCache[node.Guid] = node;
            foreach (var node in Container.CharacterButtonPressNodeDatas)
                if (!string.IsNullOrEmpty(node.Guid)) NodeCache[node.Guid] = node;
            foreach (var node in Container.SwitchUIModeNodeDatas)
                if (!string.IsNullOrEmpty(node.Guid)) NodeCache[node.Guid] = node;
            foreach (var node in Container.ChangeChatIconNodeDatas)
                if (!string.IsNullOrEmpty(node.Guid)) NodeCache[node.Guid] = node;
            foreach (var node in Container.ChangeChatNameNodeDatas)
                if (!string.IsNullOrEmpty(node.Guid)) NodeCache[node.Guid] = node;
            foreach (var node in Container.SubDialogueNodeDatas)
                if (!string.IsNullOrEmpty(node.Guid)) NodeCache[node.Guid] = node;
            foreach (var node in Container.ShowSpriteInSlotNodeDatas)
                if (!string.IsNullOrEmpty(node.Guid)) NodeCache[node.Guid] = node;
            foreach (var node in Container.SetBackgroundNodeDatas)
                if (!string.IsNullOrEmpty(node.Guid)) NodeCache[node.Guid] = node;
            foreach (var node in Container.ClearBackgroundNodeDatas)
                if (!string.IsNullOrEmpty(node.Guid)) NodeCache[node.Guid] = node;
            foreach (var node in Container.SetBgOverlayNodeDatas)
                if (!string.IsNullOrEmpty(node.Guid)) NodeCache[node.Guid] = node;
            foreach (var node in Container.SpeechMessageNodeDatas)
                if (!string.IsNullOrEmpty(node.Guid)) NodeCache[node.Guid] = node;
            foreach (var node in Container.SpeechNovellNodeDatas)
                if (!string.IsNullOrEmpty(node.Guid)) NodeCache[node.Guid] = node;
            foreach (var node in Container.RequestNodeDatas)
                if (!string.IsNullOrEmpty(node.Guid)) NodeCache[node.Guid] = node;
            foreach (var node in Container.RemoveSpriteFromSlotNodeDatas)
                if (!string.IsNullOrEmpty(node.Guid)) NodeCache[node.Guid] = node;
            foreach (var node in Container.PhoneControlNodeDatas)
                if (!string.IsNullOrEmpty(node.Guid)) NodeCache[node.Guid] = node;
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