using UnityEngine;
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEngine.UIElements;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DialogueSystem.Editor
{
    public class FilteredNodeSearchWindow : ScriptableObject, ISearchWindowProvider
    {
        private EditorWindow _editorWindow;
        private DialogueGraphView _graphView;
        private BaseNode _sourceNode;
        private Action<Type> _onSelect;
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
            // Корневая папка
            tree.Add(new SearchTreeGroupEntry(new GUIContent("Dialogue Nodes"), 0));
            // ===== Group 1: Flow Control (Управление потоком) =====
            tree.Add(new SearchTreeGroupEntry(new GUIContent("Flow Control"), 1));
            tree.Add(new SearchTreeEntry(new GUIContent("Entry Node")) { level = 2, userData = typeof(EntryNode) });
            tree.Add(new SearchTreeEntry(new GUIContent("End Node")) { level = 2, userData = typeof(EndNode) });
            tree.Add(new SearchTreeEntry(new GUIContent("Wire Node")) { level = 2, userData = typeof(WireNode) });
            tree.Add(new SearchTreeEntry(new GUIContent("Random Branch Node")) { level = 2, userData = typeof(RandomBranchNode) });
            tree.Add(new SearchTreeEntry(new GUIContent("Pause Node")) { level = 2, userData = typeof(PauseNode) });
            tree.Add(new SearchTreeEntry(new GUIContent("Sub Dialogue Node")) { level = 2, userData = typeof(SubDialogueNode) });
            // ===== Group 2: Dialogue Content (Контент диалога) =====
            tree.Add(new SearchTreeGroupEntry(new GUIContent("Dialogue Content"), 1));
            tree.Add(new SearchTreeEntry(new GUIContent("Speech Node")) { level = 2, userData = typeof(SpeechNodeText) });
            tree.Add(new SearchTreeEntry(new GUIContent("Speech Image Node")) { level = 2, userData = typeof(SpeechNodeImage) });
            tree.Add(new SearchTreeEntry(new GUIContent("Speech Audio Node")) { level = 2, userData = typeof(SpeechNodeAudio) });
            tree.Add(new SearchTreeEntry(new GUIContent("Speech Random Node")) { level = 2, userData = typeof(SpeechNodeRandText) });
            // ===== Group 3: Player Choice (Выбор игрока) =====
            tree.Add(new SearchTreeGroupEntry(new GUIContent("Player Choice"), 1));
            tree.Add(new SearchTreeEntry(new GUIContent("Option Node")) { level = 2, userData = typeof(OptionNodeText) });
            tree.Add(new SearchTreeEntry(new GUIContent("Option Image Node")) { level = 2, userData = typeof(OptionNodeImage) });
            tree.Add(new SearchTreeEntry(new GUIContent("Option Audio Node")) { level = 2, userData = typeof(OptionNodeAudio) });
            tree.Add(new SearchTreeEntry(new GUIContent("Timer Node")) { level = 2, userData = typeof(TimerNode) });
            // ===== Group 4: Conditions & Logic (Условия и Логика) =====
            tree.Add(new SearchTreeGroupEntry(new GUIContent("Conditions & Logic"), 1));
            tree.Add(new SearchTreeEntry(new GUIContent("Int Condition Node")) { level = 2, userData = typeof(IntConditionNode) });
            tree.Add(new SearchTreeEntry(new GUIContent("String Condition Node")) { level = 2, userData = typeof(StringConditionNode) });
            // ===== Group 5: Variables (Переменные) =====
            tree.Add(new SearchTreeGroupEntry(new GUIContent("Variables"), 1));
            tree.Add(new SearchTreeEntry(new GUIContent("Modify Int Node")) { level = 2, userData = typeof(ModifyIntNode) });
            // ===== Group 6: Characters (Персонажи) =====
            tree.Add(new SearchTreeGroupEntry(new GUIContent("Characters"), 1));
            tree.Add(new SearchTreeEntry(new GUIContent("Character Int Condition Node")) { level = 2, userData = typeof(CharacterIntConditionNode) });
            tree.Add(new SearchTreeEntry(new GUIContent("Character Modify Int Node")) { level = 2, userData = typeof(CharacterModifyIntNode) });
            tree.Add(new SearchTreeEntry(new GUIContent("Character Button Press Node")) { level = 2, userData = typeof(CharacterButtonPressNode) });
            tree.Add(new SearchTreeEntry(new GUIContent("Show Sprite In Slot")) { level = 2, userData = typeof(ShowSpriteInSlot) });
            // === ДОБАВЛЕНО: String/Float/Bool Condition и Modify узлы ===
            tree.Add(new SearchTreeEntry(new GUIContent("Character String Condition Node")) { level = 2, userData = typeof(CharacterStringConditionNode) });
            tree.Add(new SearchTreeEntry(new GUIContent("Character Modify String Node")) { level = 2, userData = typeof(CharacterModifyStringNode) });
            tree.Add(new SearchTreeEntry(new GUIContent("Character Float Condition Node")) { level = 2, userData = typeof(CharacterFloatConditionNode) });
            tree.Add(new SearchTreeEntry(new GUIContent("Character Modify Float Node")) { level = 2, userData = typeof(CharacterModifyFloatNode) });
            tree.Add(new SearchTreeEntry(new GUIContent("Character Bool Condition Node")) { level = 2, userData = typeof(CharacterBoolConditionNode) });
            tree.Add(new SearchTreeEntry(new GUIContent("Character Modify Bool Node")) { level = 2, userData = typeof(CharacterModifyBoolNode) });
            // ===== Group 7: UI & Chat Control (Управление интерфейсом) =====
            tree.Add(new SearchTreeGroupEntry(new GUIContent("UI & Chat Control"), 1));
            tree.Add(new SearchTreeEntry(new GUIContent("Chat Switch Node")) { level = 2, userData = typeof(ChatSwitchNode) });
            tree.Add(new SearchTreeEntry(new GUIContent("Change Chat Name Node")) { level = 2, userData = typeof(ChangeChatNameNode) });
            tree.Add(new SearchTreeEntry(new GUIContent("Change Chat Icon Node")) { level = 2, userData = typeof(ChangeChatIconNode) });
            tree.Add(new SearchTreeEntry(new GUIContent("Set Background")) { level = 2, userData = typeof(SetBackgroundNode) });
            tree.Add(new SearchTreeEntry(new GUIContent("Clear Background")) { level = 2, userData = typeof(ClearBackgroundNode) });
            // ===== Group 8: System & Events (Система и События) =====
            tree.Add(new SearchTreeGroupEntry(new GUIContent("System & Events"), 1));
            tree.Add(new SearchTreeEntry(new GUIContent("Event Node")) { level = 2, userData = typeof(EventNode) });
            tree.Add(new SearchTreeEntry(new GUIContent("Debug Log Node")) { level = 2, userData = typeof(DebugLogNode) });
            tree.Add(new SearchTreeEntry(new GUIContent("Debug Warning Node")) { level = 2, userData = typeof(DebugWarningNode) });
            tree.Add(new SearchTreeEntry(new GUIContent("Debug Error Node")) { level = 2, userData = typeof(DebugErrorNode) });
            // ===== Group 9: Utility (Утилиты) - НОВАЯ ГРУППА =====
            tree.Add(new SearchTreeGroupEntry(new GUIContent("Utility"), 1));
            tree.Add(new SearchTreeEntry(new GUIContent("Note Node")) { level = 2, userData = typeof(NoteNode) }); // ДОБАВЛЕНО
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
        private HashSet<Type> GetAllowedNodeTypes(BaseNode source)
        {
            var allowed = new HashSet<Type>();
            Type sourceType = source.GetType();
            // ===== Speech Node =====
            if (sourceType == typeof(SpeechNodeText) ||
            sourceType == typeof(SpeechNodeAudio) ||
            sourceType == typeof(SpeechNodeImage) ||
            sourceType == typeof(SpeechNodeRandText))
            {
                allowed.UnionWith(new Type[] {
typeof(SpeechNodeText), typeof(SpeechNodeAudio), typeof(SpeechNodeImage), typeof(SpeechNodeRandText),
typeof(OptionNodeText), typeof(OptionNodeAudio), typeof(OptionNodeImage),
typeof(IntConditionNode), typeof(StringConditionNode),
typeof(CharacterIntConditionNode),
typeof(SubDialogueNode),
typeof(EndNode), typeof(EventNode),
typeof(ModifyIntNode), typeof(CharacterModifyIntNode),
typeof(TimerNode), typeof(PauseNode),
typeof(RandomBranchNode), typeof(WireNode),
// ✅ ДОБАВЛЕНО
typeof(CharacterStringConditionNode), typeof(CharacterModifyStringNode),
typeof(CharacterFloatConditionNode), typeof(CharacterModifyFloatNode),
typeof(CharacterBoolConditionNode), typeof(CharacterModifyBoolNode)
});
            }
            // ===== Option Node =====
            else if (sourceType == typeof(OptionNodeText) ||
            sourceType == typeof(OptionNodeAudio) ||
            sourceType == typeof(OptionNodeImage))
            {
                allowed.UnionWith(new Type[] {
typeof(SpeechNodeText), typeof(SpeechNodeAudio), typeof(SpeechNodeImage), typeof(SpeechNodeRandText),
typeof(IntConditionNode), typeof(StringConditionNode),
typeof(CharacterIntConditionNode),
typeof(SubDialogueNode),
typeof(EndNode), typeof(EventNode),
typeof(ModifyIntNode), typeof(CharacterModifyIntNode),
typeof(RandomBranchNode), typeof(WireNode),
// ✅ ДОБАВЛЕНО
typeof(CharacterStringConditionNode), typeof(CharacterModifyStringNode),
typeof(CharacterFloatConditionNode), typeof(CharacterModifyFloatNode),
typeof(CharacterBoolConditionNode), typeof(CharacterModifyBoolNode)
});
            }
            // ===== Condition Node =====
            else if (sourceType == typeof(IntConditionNode) ||
            sourceType == typeof(StringConditionNode) ||
            sourceType == typeof(CharacterIntConditionNode))
            {
                allowed.UnionWith(new Type[] {
typeof(SpeechNodeText), typeof(SpeechNodeAudio), typeof(SpeechNodeImage), typeof(SpeechNodeRandText),
typeof(OptionNodeText), typeof(OptionNodeAudio), typeof(OptionNodeImage),
typeof(IntConditionNode), typeof(StringConditionNode),
typeof(CharacterIntConditionNode),
typeof(SubDialogueNode),
typeof(EndNode), typeof(EventNode),
typeof(ModifyIntNode), typeof(CharacterModifyIntNode),
typeof(TimerNode), typeof(PauseNode),
typeof(RandomBranchNode), typeof(WireNode),
// ✅ ДОБАВЛЕНО
typeof(CharacterStringConditionNode), typeof(CharacterModifyStringNode),
typeof(CharacterFloatConditionNode), typeof(CharacterModifyFloatNode),
typeof(CharacterBoolConditionNode), typeof(CharacterModifyBoolNode)
});
            }
            // ===== Modify Node =====
            else if (sourceType == typeof(ModifyIntNode) ||
            sourceType == typeof(CharacterModifyIntNode))
            {
                allowed.UnionWith(new Type[] {
typeof(SpeechNodeText), typeof(SpeechNodeAudio), typeof(SpeechNodeImage), typeof(SpeechNodeRandText),
typeof(OptionNodeText), typeof(OptionNodeAudio), typeof(OptionNodeImage),
typeof(IntConditionNode), typeof(StringConditionNode),
typeof(CharacterIntConditionNode),
typeof(SubDialogueNode),
typeof(EndNode), typeof(EventNode),
typeof(TimerNode), typeof(PauseNode),
typeof(RandomBranchNode), typeof(WireNode),
// ✅ ДОБАВЛЕНО
typeof(CharacterStringConditionNode), typeof(CharacterModifyStringNode),
typeof(CharacterFloatConditionNode), typeof(CharacterModifyFloatNode),
typeof(CharacterBoolConditionNode), typeof(CharacterModifyBoolNode)
});
            }
            // ===== Timer Node =====
            else if (sourceType == typeof(TimerNode))
            {
                allowed.UnionWith(new Type[] {
typeof(SpeechNodeText), typeof(SpeechNodeAudio), typeof(SpeechNodeImage), typeof(SpeechNodeRandText),
typeof(OptionNodeText), typeof(OptionNodeAudio), typeof(OptionNodeImage),
typeof(IntConditionNode), typeof(StringConditionNode),
typeof(CharacterIntConditionNode),
typeof(SubDialogueNode),
typeof(EndNode), typeof(EventNode),
typeof(ModifyIntNode), typeof(CharacterModifyIntNode),
typeof(RandomBranchNode), typeof(WireNode),
// ✅ ДОБАВЛЕНО
typeof(CharacterStringConditionNode), typeof(CharacterModifyStringNode),
typeof(CharacterFloatConditionNode), typeof(CharacterModifyFloatNode),
typeof(CharacterBoolConditionNode), typeof(CharacterModifyBoolNode)
});
            }
            // ===== Pause Node =====
            else if (sourceType == typeof(PauseNode))
            {
                allowed.UnionWith(new Type[] {
typeof(SpeechNodeText), typeof(SpeechNodeAudio), typeof(SpeechNodeImage), typeof(SpeechNodeRandText),
typeof(IntConditionNode), typeof(StringConditionNode),
typeof(CharacterIntConditionNode),
typeof(SubDialogueNode),
typeof(EndNode), typeof(EventNode),
typeof(ModifyIntNode), typeof(CharacterModifyIntNode),
typeof(TimerNode), typeof(PauseNode),
typeof(RandomBranchNode), typeof(WireNode),
// ✅ ДОБАВЛЕНО
typeof(CharacterStringConditionNode), typeof(CharacterModifyStringNode),
typeof(CharacterFloatConditionNode), typeof(CharacterModifyFloatNode),
typeof(CharacterBoolConditionNode), typeof(CharacterModifyBoolNode)
});
            }
            // ===== RandomBranch Node =====
            else if (sourceType == typeof(RandomBranchNode))
            {
                allowed.UnionWith(new Type[] {
typeof(SpeechNodeText), typeof(SpeechNodeAudio), typeof(SpeechNodeImage), typeof(SpeechNodeRandText),
typeof(OptionNodeText), typeof(OptionNodeAudio), typeof(OptionNodeImage),
typeof(IntConditionNode), typeof(StringConditionNode),
typeof(CharacterIntConditionNode),
typeof(SubDialogueNode),
typeof(EndNode), typeof(EventNode),
typeof(ModifyIntNode), typeof(CharacterModifyIntNode),
typeof(TimerNode), typeof(PauseNode),
typeof(WireNode),
// ✅ ДОБАВЛЕНО
typeof(CharacterStringConditionNode), typeof(CharacterModifyStringNode),
typeof(CharacterFloatConditionNode), typeof(CharacterModifyFloatNode),
typeof(CharacterBoolConditionNode), typeof(CharacterModifyBoolNode)
});
            }
            // ===== Wire Node =====
            else if (sourceType == typeof(WireNode))
            {
                allowed.UnionWith(new Type[] {
typeof(SpeechNodeText), typeof(SpeechNodeAudio), typeof(SpeechNodeImage), typeof(SpeechNodeRandText),
typeof(OptionNodeText), typeof(OptionNodeAudio), typeof(OptionNodeImage),
typeof(IntConditionNode), typeof(StringConditionNode),
typeof(CharacterIntConditionNode),
typeof(SubDialogueNode),
typeof(EndNode), typeof(EventNode),
typeof(ModifyIntNode), typeof(CharacterModifyIntNode),
typeof(TimerNode), typeof(PauseNode),
typeof(RandomBranchNode),
// ✅ ДОБАВЛЕНО
typeof(CharacterStringConditionNode), typeof(CharacterModifyStringNode),
typeof(CharacterFloatConditionNode), typeof(CharacterModifyFloatNode),
typeof(CharacterBoolConditionNode), typeof(CharacterModifyBoolNode)
});
            }
            // ===== Entry Node =====
            else if (sourceType == typeof(EntryNode))
            {
                allowed.UnionWith(new Type[] {
typeof(SpeechNodeText), typeof(SpeechNodeAudio), typeof(SpeechNodeImage), typeof(SpeechNodeRandText)
});
            }
            // ===== End Node =====
            else if (sourceType == typeof(EndNode))
            {
                // Ничего не добавляем
            }
            // ===== Event Node =====
            else if (sourceType == typeof(EventNode))
            {
                allowed.UnionWith(new Type[] {
typeof(SpeechNodeText), typeof(SpeechNodeAudio), typeof(SpeechNodeImage), typeof(SpeechNodeRandText),
typeof(OptionNodeText), typeof(OptionNodeAudio), typeof(OptionNodeImage),
typeof(IntConditionNode), typeof(StringConditionNode),
typeof(CharacterIntConditionNode),
typeof(SubDialogueNode),
typeof(EndNode), typeof(EventNode),
typeof(ModifyIntNode), typeof(CharacterModifyIntNode),
typeof(TimerNode), typeof(PauseNode),
typeof(RandomBranchNode), typeof(WireNode),
// ✅ ДОБАВЛЕНО
typeof(CharacterStringConditionNode), typeof(CharacterModifyStringNode),
typeof(CharacterFloatConditionNode), typeof(CharacterModifyFloatNode),
typeof(CharacterBoolConditionNode), typeof(CharacterModifyBoolNode)
});
            }
            // ===== Debug Nodes =====
            else if (sourceType == typeof(DebugLogNode) ||
            sourceType == typeof(DebugWarningNode) ||
            sourceType == typeof(DebugErrorNode))
            {
                allowed.UnionWith(new Type[] {
typeof(SpeechNodeText), typeof(SpeechNodeAudio), typeof(SpeechNodeImage), typeof(SpeechNodeRandText),
typeof(OptionNodeText), typeof(OptionNodeAudio), typeof(OptionNodeImage),
typeof(IntConditionNode), typeof(StringConditionNode),
typeof(CharacterIntConditionNode),
typeof(SubDialogueNode),
typeof(EndNode), typeof(EventNode),
typeof(ModifyIntNode), typeof(CharacterModifyIntNode),
typeof(TimerNode), typeof(PauseNode),
typeof(RandomBranchNode), typeof(WireNode),
// ✅ ДОБАВЛЕНО
typeof(CharacterStringConditionNode), typeof(CharacterModifyStringNode),
typeof(CharacterFloatConditionNode), typeof(CharacterModifyFloatNode),
typeof(CharacterBoolConditionNode), typeof(CharacterModifyBoolNode)
});
            }
            // ===== CharacterButtonPress Node =====
            else if (sourceType == typeof(CharacterButtonPressNode))
            {
                allowed.UnionWith(new Type[] {
typeof(SpeechNodeText), typeof(SpeechNodeAudio), typeof(SpeechNodeImage), typeof(SpeechNodeRandText),
typeof(OptionNodeText), typeof(OptionNodeAudio), typeof(OptionNodeImage),
typeof(IntConditionNode), typeof(StringConditionNode),
typeof(CharacterIntConditionNode),
typeof(SubDialogueNode),
typeof(EndNode), typeof(EventNode),
typeof(ModifyIntNode), typeof(CharacterModifyIntNode),
typeof(TimerNode), typeof(PauseNode),
typeof(RandomBranchNode), typeof(WireNode),
typeof(CharacterButtonPressNode),
// ✅ ДОБАВЛЕНО
typeof(CharacterStringConditionNode), typeof(CharacterModifyStringNode),
typeof(CharacterFloatConditionNode), typeof(CharacterModifyFloatNode),
typeof(CharacterBoolConditionNode), typeof(CharacterModifyBoolNode)
});
            }
            // ===== SubDialogue Node =====
            else if (sourceType == typeof(DialogueSystem.Editor.SubDialogueNode))
            {
                allowed.UnionWith(new Type[] {
typeof(SpeechNodeText), typeof(SpeechNodeAudio), typeof(SpeechNodeImage), typeof(SpeechNodeRandText),
typeof(OptionNodeText), typeof(OptionNodeAudio), typeof(OptionNodeImage),
typeof(IntConditionNode), typeof(StringConditionNode),
typeof(CharacterIntConditionNode),
typeof(SubDialogueNode),
typeof(EndNode), typeof(EventNode),
typeof(ModifyIntNode), typeof(CharacterModifyIntNode),
typeof(TimerNode), typeof(PauseNode),
typeof(RandomBranchNode), typeof(WireNode),
// ✅ ДОБАВЛЕНО
typeof(CharacterStringConditionNode), typeof(CharacterModifyStringNode),
typeof(CharacterFloatConditionNode), typeof(CharacterModifyFloatNode),
typeof(CharacterBoolConditionNode), typeof(CharacterModifyBoolNode)
});
            }
            // ===== Character String/Float/Bool Condition Nodes =====
            else if (sourceType == typeof(CharacterStringConditionNode) ||
            sourceType == typeof(CharacterFloatConditionNode) ||
            sourceType == typeof(CharacterBoolConditionNode))
            {
                allowed.UnionWith(new Type[] {
typeof(SpeechNodeText), typeof(SpeechNodeAudio), typeof(SpeechNodeImage), typeof(SpeechNodeRandText),
typeof(OptionNodeText), typeof(OptionNodeAudio), typeof(OptionNodeImage),
typeof(IntConditionNode), typeof(StringConditionNode),
typeof(CharacterIntConditionNode),
typeof(CharacterStringConditionNode), typeof(CharacterFloatConditionNode), typeof(CharacterBoolConditionNode),
typeof(SubDialogueNode),
typeof(EndNode), typeof(EventNode),
typeof(ModifyIntNode), typeof(CharacterModifyIntNode),
typeof(CharacterModifyStringNode), typeof(CharacterModifyFloatNode), typeof(CharacterModifyBoolNode),
typeof(TimerNode), typeof(PauseNode),
typeof(RandomBranchNode), typeof(WireNode)
});
            }
            // ===== Character Modify String/Float/Bool Nodes =====
            else if (sourceType == typeof(CharacterModifyStringNode) ||
            sourceType == typeof(CharacterModifyFloatNode) ||
            sourceType == typeof(CharacterModifyBoolNode))
            {
                allowed.UnionWith(new Type[] {
typeof(SpeechNodeText), typeof(SpeechNodeAudio), typeof(SpeechNodeImage), typeof(SpeechNodeRandText),
typeof(OptionNodeText), typeof(OptionNodeAudio), typeof(OptionNodeImage),
typeof(IntConditionNode), typeof(StringConditionNode),
typeof(CharacterIntConditionNode),
typeof(CharacterStringConditionNode), typeof(CharacterFloatConditionNode), typeof(CharacterBoolConditionNode),
typeof(SubDialogueNode),
typeof(EndNode), typeof(EventNode),
typeof(ModifyIntNode), typeof(CharacterModifyIntNode),
typeof(CharacterModifyStringNode), typeof(CharacterModifyFloatNode), typeof(CharacterModifyBoolNode),
typeof(TimerNode), typeof(PauseNode),
typeof(RandomBranchNode), typeof(WireNode)
});
            }
            return allowed;
        }
    }
}