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

        public Vector2? ForcePosition = null;
        public Action<Type, Vector2> OnNodeCreated = null;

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
            {"PreviewDialogueNode", "Preview Dialogue" }, {"SetBgOverlayNode", "Set BG Overlay"},
            {"RequestNode", "Request / Advance Mode"}, {"RemoveSpriteFromSlot", "Remove Sprite From Slot"}
        };

        public void Init(EditorWindow editorWindow, DialogueGraphView graphView)
        {
            this.graphView = graphView;
            this.editorWindow = editorWindow;

            indentationIcon = new Texture2D(1, 1);
            indentationIcon.SetPixel(0, 0, new Color(0, 0, 0, 0));
            indentationIcon.Apply();

            ForcePosition = null;
            OnNodeCreated = null;
        }

        public List<SearchTreeEntry> CreateSearchTree(SearchWindowContext context)
        {
            var tree = new List<SearchTreeEntry>();
            tree.Add(new SearchTreeGroupEntry(new GUIContent("Create Node"), 0));

            var settings = LoadDialogueSettings();
            return DialogueNodeTreeBuilder.BuildTree(settings, allowedTypes: null, indentationIcon: indentationIcon);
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
                    userData = nodeType,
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

            Vector2 localMousePosition;

            if (ForcePosition.HasValue)
                localMousePosition = ForcePosition.Value;
            else
                localMousePosition = graphView.contentViewContainer.WorldToLocal(worldMousePosition);

            if (searchTreeEntry.userData is Type nodeType)
            {
                if (nodeType == typeof(EntryNode))
                {
                    if (graphView.nodes.ToList().Any(n => n is EntryNode))
                    {
                        EditorUtility.DisplayDialog("Cannot Create Start Node", "Only one Start Node is allowed.", "OK");
                        return false;
                    }
                }

                if (OnNodeCreated != null)
                    OnNodeCreated(nodeType, localMousePosition);
                else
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
