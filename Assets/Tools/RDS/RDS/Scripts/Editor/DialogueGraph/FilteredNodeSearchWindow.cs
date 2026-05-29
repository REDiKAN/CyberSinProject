namespace DialogueSystem.Editor
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using UnityEditor;
    using UnityEditor.Experimental.GraphView;
    using UnityEngine;

    public class FilteredNodeSearchWindow : ScriptableObject, ISearchWindowProvider
    {
        private EditorWindow _editorWindow;
        private DialogueGraphView _graphView;
        private BaseNode _sourceNode;
        private Action<Type> _onSelect;

        private Dictionary<string, string> _nodeTypeDisplayNames = new Dictionary<string, string>
        {
            {"SpeechNodeText", "Speech Node"},
            {"SpeechNodeImage", "Speech Image Node"},
            {"SpeechNodeAudio", "Speech Audio Node"},
            {"SpeechNodeRandText", "Speech Random Node"},
            {"OptionNodeText", "Option Node"},
            {"OptionNodeImage", "Option Image Node"},
            {"OptionNodeAudio", "Option Audio Node"},
            {"IntConditionNode", "Int Condition Node"},
            {"StringConditionNode", "String Condition Node"},
            {"EntryNode", "Entry Node"},
            {"EndNode", "End Node"},
            {"WireNode", "Wire Node"},
            {"RandomBranchNode", "Random Branch Node"},
            {"PauseNode", "Pause Node"},
            {"ModifyIntNode", "Modify Int Node"},
            {"CharacterIntConditionNode", "Character Int Condition Node"},
            {"CharacterModifyIntNode", "Character Modify Int Node"},
            {"CharacterButtonPressNode", "Character Button Press Node"},
            {"SwitchUIModeNode", "Switch UI Mode"},
            {"ChangeChatNameNode", "Change Chat Name Node"},
            {"ChangeChatIconNode", "Change Chat Icon Node"},
            {"EventNode", "Event Node"},
            {"DebugLogNode", "Debug Log Node"},
            {"DebugWarningNode", "Debug Warning Node"},
            {"DebugErrorNode", "Debug Error Node"},
            {"TimerNode", "Timer Node"},
            {"SubDialogueNode", "Sub Dialogue Node"},
            {"NoteNode", "Note Node"},
            {"ShowSpriteInSlot", "Show Sprite In Slot"},
            {"SetBackgroundNode", "Set Background"},
            {"ClearBackgroundNode", "Clear Background"},
            {"CharacterStringConditionNode", "Character String Condition"},
            {"CharacterModifyStringNode", "Character Modify String"},
            {"CharacterFloatConditionNode", "Character Float Condition"},
            {"CharacterModifyFloatNode", "Character Modify Float"},
            {"CharacterBoolConditionNode", "Character Bool Condition"},
            {"CharacterModifyBoolNode", "Character Modify Bool"},
            {"SpeechMessageNode", "Speech Message (Text)"},
            {"SpeechNovellNode", "Speech Novell (Text)"},
            {"PreviewDialogueNode", "Preview Dialogue" },
            {"RemoveSpriteFromSlot", "Remove Sprite From Slot"}
        };

        public void Init(EditorWindow editorWindow, DialogueGraphView graphView, BaseNode sourceNode, Action<Type> onSelect)
        {
            _editorWindow = editorWindow;
            _graphView = graphView;
            _sourceNode = sourceNode;
            _onSelect = onSelect;
        }

        public List<SearchTreeEntry> CreateSearchTree(SearchWindowContext context)
        {
            var settings = LoadDialogueSettings();
            var allowedTypes = GetAllowedNodeTypes(_sourceNode);
            return DialogueNodeTreeBuilder.BuildTree(settings, allowedTypes, indentationIcon: null);
        }

        private void AddGroupIfHasEntries(
            List<SearchTreeEntry> entries,
            string groupName,
            int level,
            (Type type, string label)[] candidates,
            HashSet<Type> allowed)
        {
            var valid = candidates.Where(c => allowed.Contains(c.type)).ToArray();
            if (valid.Length == 0) return;

            entries.Add(new SearchTreeGroupEntry(new GUIContent(groupName), level));
            foreach (var (type, label) in valid)
            {
                entries.Add(new SearchTreeEntry(new GUIContent(label))
                {
                    level = level + 1,
                    userData = type
                });
            }
        }

        public bool OnSelectEntry(SearchTreeEntry entry, SearchWindowContext context)
        {
            if (entry.userData is Type nodeType)
            {
                _onSelect?.Invoke(nodeType);
                return true;
            }
            return false;
        }

        private DialogueSettingsData LoadDialogueSettings()
        {
            string[] guids = AssetDatabase.FindAssets("t:DialogueSettingsData");
            if (guids.Length == 0) return null;
            string path = AssetDatabase.GUIDToAssetPath(guids[0]);
            return AssetDatabase.LoadAssetAtPath<DialogueSettingsData>(path);
        }

        private HashSet<Type> GetAllowedNodeTypes(BaseNode source)
        {
            var allowed = new HashSet<Type>();
            Type sourceType = source.GetType();

            allowed.UnionWith(new Type[] 
            {
                // Dialogue Content
                typeof(SpeechNodeText), typeof(SpeechNodeAudio), typeof(SpeechNodeImage), typeof(SpeechNodeRandText), typeof(SpeechMessageNode), typeof(SpeechNovellNode),

                // Player Choice
                typeof(OptionNodeText), typeof(OptionNodeAudio), typeof(OptionNodeImage),

                // Logic & Conditions
                typeof(IntConditionNode), typeof(StringConditionNode),
                typeof(CharacterIntConditionNode), typeof(CharacterStringConditionNode),
                typeof(CharacterFloatConditionNode), typeof(CharacterBoolConditionNode),

                // Flow Control
                typeof(SubDialogueNode), typeof(EndNode), typeof(EventNode),
                typeof(TimerNode), typeof(PauseNode), typeof(RandomBranchNode), typeof(WireNode), typeof(RequestNode),

                // Variables & Characters
                typeof(ModifyIntNode), typeof(CharacterModifyIntNode),
                typeof(CharacterModifyStringNode), typeof(CharacterModifyFloatNode), typeof(CharacterModifyBoolNode),
                typeof(CharacterButtonPressNode),

                // UI & Environment
                typeof(SwitchUIModeNode), typeof(ChangeChatNameNode), typeof(ChangeChatIconNode),
                typeof(SetBackgroundNode), typeof(ClearBackgroundNode), typeof(ShowSpriteInSlot), typeof(PreviewDialogueNode), typeof(PhoneControlNode),

                // Debug
                typeof(DebugLogNode), typeof(DebugWarningNode), typeof(DebugErrorNode)
        
            });

            // ===== Speech Node =====
            //if (sourceType == typeof(SpeechNodeText) ||
            //    sourceType == typeof(SpeechNodeAudio) ||
            //    sourceType == typeof(SpeechNodeImage) ||
            //    sourceType == typeof(SpeechNodeRandText))
            //{
            //    allowed.UnionWith(new Type[] {
            //        typeof(SpeechNodeText), typeof(SpeechNodeAudio), typeof(SpeechNodeImage), typeof(SpeechNodeRandText),
            //        typeof(OptionNodeText), typeof(OptionNodeAudio), typeof(OptionNodeImage),
            //        typeof(IntConditionNode), typeof(StringConditionNode),
            //        typeof(CharacterIntConditionNode), typeof(CharacterStringConditionNode),
            //        typeof(CharacterFloatConditionNode), typeof(CharacterBoolConditionNode),
            //        typeof(SubDialogueNode), typeof(EndNode), typeof(EventNode),
            //        typeof(ModifyIntNode), typeof(CharacterModifyIntNode),
            //        typeof(CharacterModifyStringNode), typeof(CharacterModifyFloatNode), typeof(CharacterModifyBoolNode),
            //        typeof(TimerNode), typeof(PauseNode), typeof(RandomBranchNode), typeof(WireNode)
            //    });
            //}
            //// ===== Option Node =====
            //else if (sourceType == typeof(OptionNodeText) ||
            //         sourceType == typeof(OptionNodeAudio) ||
            //         sourceType == typeof(OptionNodeImage))
            //{
            //    allowed.UnionWith(new Type[] {
            //        typeof(SpeechNodeText), typeof(SpeechNodeAudio), typeof(SpeechNodeImage), typeof(SpeechNodeRandText),
            //        typeof(IntConditionNode), typeof(StringConditionNode),
            //        typeof(CharacterIntConditionNode), typeof(CharacterStringConditionNode),
            //        typeof(CharacterFloatConditionNode), typeof(CharacterBoolConditionNode),
            //        typeof(SubDialogueNode), typeof(EndNode), typeof(EventNode),
            //        typeof(ModifyIntNode), typeof(CharacterModifyIntNode),
            //        typeof(CharacterModifyStringNode), typeof(CharacterModifyFloatNode), typeof(CharacterModifyBoolNode),
            //        typeof(RandomBranchNode), typeof(WireNode)
            //    });
            //}
            //// ===== Condition Node =====
            //else if (sourceType == typeof(IntConditionNode) ||
            //         sourceType == typeof(StringConditionNode) ||
            //         sourceType == typeof(CharacterIntConditionNode) ||
            //         sourceType == typeof(CharacterStringConditionNode) ||
            //         sourceType == typeof(CharacterFloatConditionNode) ||
            //         sourceType == typeof(CharacterBoolConditionNode))
            //{
            //    allowed.UnionWith(new Type[] {
            //        typeof(SpeechNodeText), typeof(SpeechNodeAudio), typeof(SpeechNodeImage), typeof(SpeechNodeRandText),
            //        typeof(OptionNodeText), typeof(OptionNodeAudio), typeof(OptionNodeImage),
            //        typeof(IntConditionNode), typeof(StringConditionNode),
            //        typeof(CharacterIntConditionNode), typeof(CharacterStringConditionNode),
            //        typeof(CharacterFloatConditionNode), typeof(CharacterBoolConditionNode),
            //        typeof(SubDialogueNode), typeof(EndNode), typeof(EventNode),
            //        typeof(ModifyIntNode), typeof(CharacterModifyIntNode),
            //        typeof(CharacterModifyStringNode), typeof(CharacterModifyFloatNode), typeof(CharacterModifyBoolNode),
            //        typeof(TimerNode), typeof(PauseNode), typeof(RandomBranchNode), typeof(WireNode)
            //    });
            //}
            //// ===== Modify Node =====
            //else if (sourceType == typeof(ModifyIntNode) ||
            //         sourceType == typeof(CharacterModifyIntNode) ||
            //         sourceType == typeof(CharacterModifyStringNode) ||
            //         sourceType == typeof(CharacterModifyFloatNode) ||
            //         sourceType == typeof(CharacterModifyBoolNode))
            //{
            //    allowed.UnionWith(new Type[] {
            //        typeof(SpeechNodeText), typeof(SpeechNodeAudio), typeof(SpeechNodeImage), typeof(SpeechNodeRandText),
            //        typeof(OptionNodeText), typeof(OptionNodeAudio), typeof(OptionNodeImage),
            //        typeof(IntConditionNode), typeof(StringConditionNode),
            //        typeof(CharacterIntConditionNode), typeof(CharacterStringConditionNode),
            //        typeof(CharacterFloatConditionNode), typeof(CharacterBoolConditionNode),
            //        typeof(SubDialogueNode), typeof(EndNode), typeof(EventNode),
            //        typeof(TimerNode), typeof(PauseNode), typeof(RandomBranchNode), typeof(WireNode)
            //    });
            //}
            //// ===== Timer Node =====
            //else if (sourceType == typeof(TimerNode))
            //{
            //    allowed.UnionWith(new Type[] {
            //        typeof(SpeechNodeText), typeof(SpeechNodeAudio), typeof(SpeechNodeImage), typeof(SpeechNodeRandText),
            //        typeof(OptionNodeText), typeof(OptionNodeAudio), typeof(OptionNodeImage),
            //        typeof(IntConditionNode), typeof(StringConditionNode),
            //        typeof(CharacterIntConditionNode), typeof(CharacterStringConditionNode),
            //        typeof(CharacterFloatConditionNode), typeof(CharacterBoolConditionNode),
            //        typeof(SubDialogueNode), typeof(EndNode), typeof(EventNode),
            //        typeof(ModifyIntNode), typeof(CharacterModifyIntNode),
            //        typeof(CharacterModifyStringNode), typeof(CharacterModifyFloatNode), typeof(CharacterModifyBoolNode),
            //        typeof(RandomBranchNode), typeof(WireNode)
            //    });
            //}
            //// ===== Pause Node =====
            //else if (sourceType == typeof(PauseNode))
            //{
            //    allowed.UnionWith(new Type[] {
            //        typeof(SpeechNodeText), typeof(SpeechNodeAudio), typeof(SpeechNodeImage), typeof(SpeechNodeRandText),
            //        typeof(IntConditionNode), typeof(StringConditionNode),
            //        typeof(CharacterIntConditionNode), typeof(CharacterStringConditionNode),
            //        typeof(CharacterFloatConditionNode), typeof(CharacterBoolConditionNode),
            //        typeof(SubDialogueNode), typeof(EndNode), typeof(EventNode),
            //        typeof(ModifyIntNode), typeof(CharacterModifyIntNode),
            //        typeof(CharacterModifyStringNode), typeof(CharacterModifyFloatNode), typeof(CharacterModifyBoolNode),
            //        typeof(TimerNode), typeof(PauseNode), typeof(RandomBranchNode), typeof(WireNode)
            //    });
            //}
            //// ===== RandomBranch Node =====
            //else if (sourceType == typeof(RandomBranchNode))
            //{
            //    allowed.UnionWith(new Type[] {
            //        typeof(SpeechNodeText), typeof(SpeechNodeAudio), typeof(SpeechNodeImage), typeof(SpeechNodeRandText),
            //        typeof(OptionNodeText), typeof(OptionNodeAudio), typeof(OptionNodeImage),
            //        typeof(IntConditionNode), typeof(StringConditionNode),
            //        typeof(CharacterIntConditionNode), typeof(CharacterStringConditionNode),
            //        typeof(CharacterFloatConditionNode), typeof(CharacterBoolConditionNode),
            //        typeof(SubDialogueNode), typeof(EndNode), typeof(EventNode),
            //        typeof(ModifyIntNode), typeof(CharacterModifyIntNode),
            //        typeof(CharacterModifyStringNode), typeof(CharacterModifyFloatNode), typeof(CharacterModifyBoolNode),
            //        typeof(TimerNode), typeof(PauseNode), typeof(WireNode)
            //    });
            //}
            //// ===== Wire Node =====
            //else if (sourceType == typeof(WireNode))
            //{
            //    allowed.UnionWith(new Type[] {
            //        typeof(SpeechNodeText), typeof(SpeechNodeAudio), typeof(SpeechNodeImage), typeof(SpeechNodeRandText),
            //        typeof(OptionNodeText), typeof(OptionNodeAudio), typeof(OptionNodeImage),
            //        typeof(IntConditionNode), typeof(StringConditionNode),
            //        typeof(CharacterIntConditionNode), typeof(CharacterStringConditionNode),
            //        typeof(CharacterFloatConditionNode), typeof(CharacterBoolConditionNode),
            //        typeof(SubDialogueNode), typeof(EndNode), typeof(EventNode),
            //        typeof(ModifyIntNode), typeof(CharacterModifyIntNode),
            //        typeof(CharacterModifyStringNode), typeof(CharacterModifyFloatNode), typeof(CharacterModifyBoolNode),
            //        typeof(TimerNode), typeof(PauseNode), typeof(RandomBranchNode)
            //    });
            //}
            //// ===== Entry Node =====
            //else if (sourceType == typeof(EntryNode))
            //{
            //    allowed.UnionWith(new Type[] {
            //        typeof(SpeechNodeText), typeof(SpeechNodeAudio), typeof(SpeechNodeImage), typeof(SpeechNodeRandText)
            //    });
            //}
            //// ===== Event Node =====
            //else if (sourceType == typeof(EventNode))
            //{
            //    allowed.UnionWith(new Type[] {
            //        typeof(SpeechNodeText), typeof(SpeechNodeAudio), typeof(SpeechNodeImage), typeof(SpeechNodeRandText),
            //        typeof(OptionNodeText), typeof(OptionNodeAudio), typeof(OptionNodeImage),
            //        typeof(IntConditionNode), typeof(StringConditionNode),
            //        typeof(CharacterIntConditionNode), typeof(CharacterStringConditionNode),
            //        typeof(CharacterFloatConditionNode), typeof(CharacterBoolConditionNode),
            //        typeof(SubDialogueNode), typeof(EndNode), typeof(EventNode),
            //        typeof(ModifyIntNode), typeof(CharacterModifyIntNode),
            //        typeof(CharacterModifyStringNode), typeof(CharacterModifyFloatNode), typeof(CharacterModifyBoolNode),
            //        typeof(TimerNode), typeof(PauseNode), typeof(RandomBranchNode), typeof(WireNode)
            //    });
            //}
            //// ===== Debug Nodes =====
            //else if (sourceType == typeof(DebugLogNode) ||
            //         sourceType == typeof(DebugWarningNode) ||
            //         sourceType == typeof(DebugErrorNode))
            //{
            //    allowed.UnionWith(new Type[] {
            //        typeof(SpeechNodeText), typeof(SpeechNodeAudio), typeof(SpeechNodeImage), typeof(SpeechNodeRandText),
            //        typeof(OptionNodeText), typeof(OptionNodeAudio), typeof(OptionNodeImage),
            //        typeof(IntConditionNode), typeof(StringConditionNode),
            //        typeof(CharacterIntConditionNode), typeof(CharacterStringConditionNode),
            //        typeof(CharacterFloatConditionNode), typeof(CharacterBoolConditionNode),
            //        typeof(SubDialogueNode), typeof(EndNode), typeof(EventNode),
            //        typeof(ModifyIntNode), typeof(CharacterModifyIntNode),
            //        typeof(CharacterModifyStringNode), typeof(CharacterModifyFloatNode), typeof(CharacterModifyBoolNode),
            //        typeof(TimerNode), typeof(PauseNode), typeof(RandomBranchNode), typeof(WireNode)
            //    });
            //}
            //// ===== CharacterButtonPress Node =====
            //else if (sourceType == typeof(CharacterButtonPressNode))
            //{
            //    allowed.UnionWith(new Type[] {
            //        typeof(SpeechNodeText), typeof(SpeechNodeAudio), typeof(SpeechNodeImage), typeof(SpeechNodeRandText),
            //        typeof(OptionNodeText), typeof(OptionNodeAudio), typeof(OptionNodeImage),
            //        typeof(IntConditionNode), typeof(StringConditionNode),
            //        typeof(CharacterIntConditionNode), typeof(CharacterStringConditionNode),
            //        typeof(CharacterFloatConditionNode), typeof(CharacterBoolConditionNode),
            //        typeof(SubDialogueNode), typeof(EndNode), typeof(EventNode),
            //        typeof(ModifyIntNode), typeof(CharacterModifyIntNode),
            //        typeof(CharacterModifyStringNode), typeof(CharacterModifyFloatNode), typeof(CharacterModifyBoolNode),
            //        typeof(TimerNode), typeof(PauseNode), typeof(RandomBranchNode), typeof(WireNode),
            //        typeof(CharacterButtonPressNode)
            //    });
            //}
            //// ===== SubDialogue Node =====
            //else if (sourceType == typeof(SubDialogueNode))
            //{
            //    allowed.UnionWith(new Type[] {
            //        typeof(SpeechNodeText), typeof(SpeechNodeAudio), typeof(SpeechNodeImage), typeof(SpeechNodeRandText),
            //        typeof(OptionNodeText), typeof(OptionNodeAudio), typeof(OptionNodeImage),
            //        typeof(IntConditionNode), typeof(StringConditionNode),
            //        typeof(CharacterIntConditionNode), typeof(CharacterStringConditionNode),
            //        typeof(CharacterFloatConditionNode), typeof(CharacterBoolConditionNode),
            //        typeof(SubDialogueNode), typeof(EndNode), typeof(EventNode),
            //        typeof(ModifyIntNode), typeof(CharacterModifyIntNode),
            //        typeof(CharacterModifyStringNode), typeof(CharacterModifyFloatNode), typeof(CharacterModifyBoolNode),
            //        typeof(TimerNode), typeof(PauseNode), typeof(RandomBranchNode), typeof(WireNode)
            //    });
            //}

            return allowed;
        }
    }
}