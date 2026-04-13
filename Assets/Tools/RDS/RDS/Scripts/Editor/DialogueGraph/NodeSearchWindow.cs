using UnityEngine;
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEngine.UIElements;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DialogueSystem.Editor
{
    public class NodeSearchWindow : ScriptableObject, ISearchWindowProvider
    {
        private DialogueGraphView graphView;
        private EditorWindow editorWindow;
        private Texture2D indentationIcon;

        private Dictionary<string, string> _nodeTypeDisplayNames = new Dictionary<string, string>
        {
            {"SpeechNodeText", "Speech Node"}, {"SpeechNodeImage", "Speech Image Node"},
            {"SpeechNodeAudio", "Speech Audio Node"}, {"SpeechNodeRandText", "Speech Random Node"},
            {"OptionNodeText", "Option Node"}, {"OptionNodeImage", "Option Image Node"},
            {"OptionNodeAudio", "Option Audio Node"}, {"IntConditionNode", "Int Condition Node"},
            {"StringConditionNode", "String Condition Node"}, {"EntryNode", "Entry Node"},
            {"EndNode", "End Node"}, {"WireNode", "Wire Node"}, {"RandomBranchNode", "Random Branch Node"},
            {"PauseNode", "Pause Node"}, {"ModifyIntNode", "Modify Int Node"},
            {"CharacterIntConditionNode", "Character Int Condition Node"},
            {"CharacterModifyIntNode", "Character Modify Int Node"},
            {"CharacterButtonPressNode", "Character Button Press Node"},
            {"SwitchUIModeNode", "Switch UI Mode"}, {"ChangeChatNameNode", "Change Chat Name Node"},
            {"ChangeChatIconNode", "Change Chat Icon Node"}, {"EventNode", "Event Node"},
            {"DebugLogNode", "Debug Log Node"}, {"DebugWarningNode", "Debug Warning Node"},
            {"DebugErrorNode", "Debug Error Node"}, {"TimerNode", "Timer Node"},
            {"SubDialogueNode", "Sub Dialogue Node"}, {"NoteNode", "Note Node"},
            {"ShowSpriteInSlot", "Show Sprite In Slot"}, {"SetBackgroundNode", "Set Background"},
            {"ClearBackgroundNode", "Clear Background"}, {"CharacterStringConditionNode", "Character String Condition"},
            {"CharacterModifyStringNode", "Character Modify String"}, {"CharacterFloatConditionNode", "Character Float Condition"},
            {"CharacterModifyFloatNode", "Character Modify Float"}, {"CharacterBoolConditionNode", "Character Bool Condition"},
            {"CharacterModifyBoolNode", "Character Modify Bool"},
            {"SpeechMessageNode", "Speech Message (Text)"}, {"SpeechNovellNode", "Speech Novell (Text)"},
            {"PreviewDialogueNode", "Preview Dialogue" },
        };

        public void Init(EditorWindow editorWindow, DialogueGraphView graphView)
        {
            this.graphView = graphView;
            this.editorWindow = editorWindow;
            indentationIcon = new Texture2D(1, 1);
            indentationIcon.SetPixel(0, 0, new Color(0, 0, 0, 0));
            indentationIcon.Apply();
        }

        public List<SearchTreeEntry> CreateSearchTree(SearchWindowContext context)
        {
            var settings = LoadDialogueSettings();
            List<string> favoriteNodeTypes = settings?.FavoriteNodeTypes ?? new List<string>();

            if (favoriteNodeTypes.Count == 0)
                favoriteNodeTypes = new List<string> { "SpeechNodeText", "OptionNodeText", "IntConditionNode", "EndNode", "NoteNode" };

            var entries = new List<SearchTreeEntry> { new SearchTreeGroupEntry(new GUIContent("Create Node"), 0) };

            if (favoriteNodeTypes.Count > 0)
            {
                entries.Add(new SearchTreeGroupEntry(new GUIContent("Favorite Nodes"), 1));
                foreach (var nodeType in favoriteNodeTypes)
                {
                    if (!_nodeTypeDisplayNames.ContainsKey(nodeType)) continue;

                    Type type = Type.GetType($"DialogueSystem.Editor.{nodeType}") ??
                               Type.GetType($"DialogueSystem.{nodeType}") ??
                               Type.GetType(nodeType);

                    entries.Add(new SearchTreeEntry(new GUIContent(_nodeTypeDisplayNames[nodeType], indentationIcon))
                    {
                        userData = type,
                        level = 2
                    });
                }
                entries.Add(new SearchTreeEntry(new GUIContent("────────────────────"))
                {
                    level = 1,
                    userData = null
                });
            }

            AddGroup(entries, "Flow Control", 1, new[] { "EntryNode", "EndNode", "WireNode", "RandomBranchNode", "PauseNode", "SubDialogueNode" }, favoriteNodeTypes);
            AddGroup(entries, "Dialogue Content", 1, new[] { "SpeechNodeText", "SpeechNodeImage", "SpeechNodeAudio", "SpeechNodeRandText", "SpeechMessageNode", "SpeechNovellNode" }, favoriteNodeTypes);
            AddGroup(entries, "Player Choice", 1, new[] { "OptionNodeText", "OptionNodeImage", "OptionNodeAudio", "TimerNode" }, favoriteNodeTypes);
            AddGroup(entries, "Conditions & Logic", 1, new[] { "IntConditionNode", "StringConditionNode" }, favoriteNodeTypes);
            AddGroup(entries, "Variables", 1, new[] { "ModifyIntNode" }, favoriteNodeTypes);
            AddGroup(entries, "Characters", 1, new[] { "CharacterIntConditionNode", "CharacterModifyIntNode", "CharacterButtonPressNode", "CharacterStringConditionNode", "CharacterModifyStringNode", "CharacterFloatConditionNode", "CharacterModifyFloatNode", "CharacterBoolConditionNode", "CharacterModifyBoolNode" }, favoriteNodeTypes);
            AddGroup(entries, "UI & Chat Control", 1, new[] { "SwitchUIModeNode", "ChangeChatNameNode", "ChangeChatIconNode", "SetBackgroundNode", "ClearBackgroundNode", "PreviewDialogueNode" }, favoriteNodeTypes);
            AddGroup(entries, "System & Events", 1, new[] { "EventNode", "DebugLogNode", "DebugWarningNode", "DebugErrorNode" }, favoriteNodeTypes);
            AddGroup(entries, "Utility", 1, new[] { "NoteNode" }, favoriteNodeTypes);

            return entries;
        }

        private void AddGroup(List<SearchTreeEntry> entries, string groupName, int level, string[] nodeTypes, List<string> favorites)
        {
            var valid = nodeTypes.Where(t => !favorites.Contains(t) &&
                _nodeTypeDisplayNames.ContainsKey(t)).ToArray();
            if (valid.Length == 0) return;

            entries.Add(new SearchTreeGroupEntry(new GUIContent(groupName), level));
            foreach (var type in valid)
            {
                Type nodeType = Type.GetType($"DialogueSystem.Editor.{type}") ??
                               Type.GetType($"DialogueSystem.{type}") ??
                               Type.GetType(type);

                entries.Add(new SearchTreeEntry(new GUIContent(_nodeTypeDisplayNames[type], indentationIcon))
                {
                    userData = nodeType,  // ← Используем найденный тип
                    level = level + 1
                });
            }
        }

        public bool OnSelectEntry(SearchTreeEntry searchTreeEntry, SearchWindowContext context)
        {
            var worldMousePosition = editorWindow.rootVisualElement.ChangeCoordinatesTo(
                editorWindow.rootVisualElement.parent,
                context.screenMousePosition - editorWindow.position.position
            );
            var localMousePosition = graphView.contentViewContainer.WorldToLocal(worldMousePosition);

            if (searchTreeEntry.userData is Type nodeType)
            {
                if (nodeType == typeof(EntryNode))
                {
                    if (graphView.nodes.ToList().Any(n => n is EntryNode))
                    {
                        EditorUtility.DisplayDialog("Cannot Create Start Node",
                            "Only one Start Node is allowed.", "OK");
                        return false;
                    }
                }
                graphView.CreateNode(nodeType, localMousePosition);
                return true;
            }
            return false;
        }

        private DialogueSettingsData LoadDialogueSettings()
        {
            string[] guids = AssetDatabase.FindAssets("t:DialogueSettingsData");
            if (guids.Length == 0) return null;
            return AssetDatabase.LoadAssetAtPath<DialogueSettingsData>(AssetDatabase.GUIDToAssetPath(guids[0]));
        }
    }
}
