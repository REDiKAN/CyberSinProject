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
            {"PreviewDialogueNode", "Preview Dialogue" }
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
            List<SearchTreeEntry> tree = new List<SearchTreeEntry>();
            tree.Add(new SearchTreeGroupEntry(new GUIContent("Dialogue Nodes"), 0));

            // === Логика Favorite Nodes ===
            var allowedTypes = GetAllowedNodeTypes(_sourceNode);
            var settings = LoadDialogueSettings();
            var favorites = settings?.FavoriteNodeTypes ?? new List<string>();

            if (favorites.Count > 0)
            {
                tree.Add(new SearchTreeGroupEntry(new GUIContent("Favorite Nodes"), 1));
                bool hasValidFavorites = false;

                foreach (var nodeType in favorites)
                {
                    if (_nodeTypeDisplayNames.TryGetValue(nodeType, out string displayName))
                    {
                        Type type = Type.GetType($"DialogueSystem.Editor.{nodeType}") ??
                                    Type.GetType($"DialogueSystem.{nodeType}") ??
                                    Type.GetType(nodeType);

                        if (type != null && allowedTypes.Contains(type))
                        {
                            tree.Add(new SearchTreeEntry(new GUIContent(displayName)) { level = 2, userData = type });
                            hasValidFavorites = true;
                        }
                    }
                }

                if (hasValidFavorites)
                    tree.Add(new SearchTreeEntry(new GUIContent("────────────────────")) { level = 1, userData = null });
            }
            // === КОНЕЦ логики Favorite Nodes ===

            // ===== Group 1: Flow Control =====
            AddGroupIfHasEntries(tree, "Flow Control", 1, new[] {
                (typeof(EntryNode), "Entry Node"),
                (typeof(EndNode), "End Node"),
                (typeof(WireNode), "Wire Node"),
                (typeof(RandomBranchNode), "Random Branch Node"),
                (typeof(PauseNode), "Pause Node"),
                (typeof(SubDialogueNode), "Sub Dialogue Node")
            }, allowedTypes);

            // ===== Group 2: Dialogue Content =====
            AddGroupIfHasEntries(tree, "Dialogue Content", 1, new[] {
                (typeof(SpeechNodeText), "Speech Node"),
                (typeof(SpeechNodeImage), "Speech Image Node"),
                (typeof(SpeechNodeAudio), "Speech Audio Node"),
                (typeof(SpeechNodeRandText), "Speech Random Node"),
                (typeof(SpeechMessageNode), "Speech Message (Text)"),
                (typeof(SpeechNovellNode), "Speech Novell (Text)")
            }, allowedTypes);

            // ===== Group 3: Player Choice =====
            AddGroupIfHasEntries(tree, "Player Choice", 1, new[] {
                (typeof(OptionNodeText), "Option Node"),
                (typeof(OptionNodeImage), "Option Image Node"),
                (typeof(OptionNodeAudio), "Option Audio Node"),
                (typeof(TimerNode), "Timer Node")
            }, allowedTypes);

            // ===== Group 4: Conditions & Logic =====
            AddGroupIfHasEntries(tree, "Conditions & Logic", 1, new[] {
                (typeof(IntConditionNode), "Int Condition Node"),
                (typeof(StringConditionNode), "String Condition Node")
            }, allowedTypes);

            // ===== Group 5: Variables =====
            AddGroupIfHasEntries(tree, "Variables", 1, new[] {
                (typeof(ModifyIntNode), "Modify Int Node")
            }, allowedTypes);

            // ===== Group 6: Characters =====
            AddGroupIfHasEntries(tree, "Characters", 1, new[] {
                (typeof(CharacterIntConditionNode), "Character Int Condition Node"),
                (typeof(CharacterModifyIntNode), "Character Modify Int Node"),
                (typeof(CharacterButtonPressNode), "Character Button Press Node"),
                (typeof(ShowSpriteInSlot), "Show Sprite In Slot"),
                (typeof(CharacterStringConditionNode), "Character String Condition Node"),
                (typeof(CharacterModifyStringNode), "Character Modify String Node"),
                (typeof(CharacterFloatConditionNode), "Character Float Condition Node"),
                (typeof(CharacterModifyFloatNode), "Character Modify Float Node"),
                (typeof(CharacterBoolConditionNode), "Character Bool Condition Node"),
                (typeof(CharacterModifyBoolNode), "Character Modify Bool Node")
            }, allowedTypes);

            // ===== Group 7: UI & Chat Control =====
            AddGroupIfHasEntries(tree, "UI & Chat Control", 1, new[] {
                (typeof(SwitchUIModeNode), "Switch UI Mode"),
                (typeof(ChangeChatNameNode), "Change Chat Name Node"),
                (typeof(ChangeChatIconNode), "Change Chat Icon Node"),
                (typeof(SetBackgroundNode), "Set Background"),
                (typeof(ClearBackgroundNode), "Clear Background")

            }, allowedTypes);

            // ===== Group 8: System & Events =====
            AddGroupIfHasEntries(tree, "System & Events", 1, new[] {
                (typeof(EventNode), "Event Node"),
                (typeof(DebugLogNode), "Debug Log Node"),
                (typeof(DebugWarningNode), "Debug Warning Node"),
                (typeof(DebugErrorNode), "Debug Error Node")
            }, allowedTypes);

            // ===== Group 9: Utility =====
            AddGroupIfHasEntries(tree, "Utility", 1, new[] {
                (typeof(NoteNode), "Note Node")
            }, allowedTypes);

            return tree;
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
                typeof(TimerNode), typeof(PauseNode), typeof(RandomBranchNode), typeof(WireNode),

                // Variables & Characters
                typeof(ModifyIntNode), typeof(CharacterModifyIntNode),
                typeof(CharacterModifyStringNode), typeof(CharacterModifyFloatNode), typeof(CharacterModifyBoolNode),
                typeof(CharacterButtonPressNode),

                // UI & Environment
                typeof(SwitchUIModeNode), typeof(ChangeChatNameNode), typeof(ChangeChatIconNode),
                typeof(SetBackgroundNode), typeof(ClearBackgroundNode), typeof(ShowSpriteInSlot), typeof(PreviewDialogueNode),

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