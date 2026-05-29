#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor.Experimental.GraphView;
using UnityEngine;

namespace DialogueSystem.Editor
{
    public static class DialogueNodeTreeBuilder
    {
        private static readonly Dictionary<string, string> DisplayNames = new()
        {
            {"SpeechMessageNode", "Speech Message (Text)"},
            {"SpeechNovellNode", "Speech Novell (Text)"},
            {"EntryNode", "Entry Node"}, {"EndNode", "End Node"}, {"WireNode", "Wire Node"},
            {"RandomBranchNode", "Random Branch Node"}, {"PauseNode", "Pause Node"}, {"SubDialogueNode", "Sub Dialogue Node"},
            {"SpeechNodeText", "Speech Node"}, {"SpeechNodeImage", "Speech Image Node"},
            {"SpeechNodeAudio", "Speech Audio Node"}, {"SpeechNodeRandText", "Speech Random Node"},
            {"OptionNodeText", "Option Node"}, {"OptionNodeImage", "Option Image Node"},
            {"OptionNodeAudio", "Option Audio Node"}, {"TimerNode", "Timer Node"},
            {"IntConditionNode", "Int Condition Node"}, {"StringConditionNode", "String Condition Node"},
            {"ModifyIntNode", "Modify Int Node"},
            {"CharacterIntConditionNode", "Character Int Condition Node"},
            {"CharacterModifyIntNode", "Character Modify Int Node"},
            {"CharacterButtonPressNode", "Character Button Press Node"},
            {"ShowSpriteInSlot", "Show Sprite In Slot"},
            {"CharacterStringConditionNode", "Character String Condition"},
            {"CharacterModifyStringNode", "Character Modify String"},
            {"CharacterFloatConditionNode", "Character Float Condition"},
            {"CharacterModifyFloatNode", "Character Modify Float"},
            {"CharacterBoolConditionNode", "Character Bool Condition"},
            {"CharacterModifyBoolNode", "Character Modify Bool"},
            {"SwitchUIModeNode", "Switch UI Mode"}, {"ChangeChatNameNode", "Change Chat Name Node"},
            {"ChangeChatIconNode", "Change Chat Icon Node"}, {"SetBackgroundNode", "Set Background"},
            {"ClearBackgroundNode", "Clear Background"},
            {"EventNode", "Event Node"}, {"DebugLogNode", "Debug Log Node"},
            {"DebugWarningNode", "Debug Warning Node"}, {"DebugErrorNode", "Debug Error Node"},
            {"NoteNode", "Note Node"}, {"RequestNode", "Request / Advance Mode"}, {"SetBgOverlayNode", "Set BG Overlay"},
            {"RemoveSpriteFromSlot", "Remove Sprite From Slot"},
            {"TranslateCharacterSpriteNode", "Translate Character"},
            {"PhoneControlNode", "Phone Control"}
        };

        private static readonly (string CategoryName, string[] NodeClasses)[] Categories =
        {
            ("Flow Control", new[] { "EntryNode", "EndNode", "WireNode", "RandomBranchNode", "PauseNode", "SubDialogueNode", "RequestNode" }),
            ("Dialogue Content", new[] { "SpeechNodeText", "SpeechNodeImage", "SpeechNodeAudio", "SpeechNodeRandText" }),
            ("Player Choice", new[] { "OptionNodeText", "OptionNodeImage", "OptionNodeAudio", "TimerNode" }),
            ("Conditions & Logic", new[] { "IntConditionNode", "StringConditionNode" }),
            ("Variables", new[] { "ModifyIntNode" }),
            ("Characters", new[] {
                "CharacterIntConditionNode", "CharacterModifyIntNode", "CharacterButtonPressNode",
                "ShowSpriteInSlot", "RemoveSpriteFromSlot", "TranslateCharacterSpriteNode",
                "CharacterStringConditionNode", "CharacterModifyStringNode",
                "CharacterFloatConditionNode", "CharacterModifyFloatNode",
                "CharacterBoolConditionNode", "CharacterModifyBoolNode"
            }),
            ("UI & Chat Control", new[] { "SwitchUIModeNode", "ChangeChatNameNode", "ChangeChatIconNode", "SetBackgroundNode",
                "ClearBackgroundNode", "PreviewDialogueNode", "SetBgOverlayNode", "PhoneControlNode" }),
            ("System & Events", new[] { "EventNode", "DebugLogNode", "DebugWarningNode", "DebugErrorNode" }),
            ("Utility", new[] { "NoteNode" })
        };

        public static List<SearchTreeEntry> BuildTree(DialogueSettingsData settings, HashSet<Type> allowedTypes, Texture2D indentationIcon = null)
        {
            var tree = new List<SearchTreeEntry>();
            tree.Add(new SearchTreeGroupEntry(new GUIContent("Create Node"), 0));

            try { AddFavorites(tree, settings, allowedTypes, indentationIcon); } catch (Exception e) { Debug.LogError($"[TreeBuilder] Favorites failed: {e.Message}"); }
            try
            {
                bool hasPinned = AddPinnedNodes(tree, allowedTypes, indentationIcon);
                if (hasPinned) tree.Add(new SearchTreeEntry(new GUIContent("────────────────────")) { level = 1, userData = null });
            }
            catch (Exception e) { Debug.LogError($"[TreeBuilder] Pinned failed: {e.Message}"); }

            try { AddCategories(tree, allowedTypes, indentationIcon); } catch (Exception e) { Debug.LogError($"[TreeBuilder] Categories failed: {e.Message}"); }

            return tree;
        }

        private static void AddFavorites(List<SearchTreeEntry> tree, DialogueSettingsData settings, HashSet<Type> allowedTypes, Texture2D icon)
        {
            var favorites = settings?.FavoriteNodeTypes ?? new List<string>();
            if (favorites.Count == 0) return;

            bool hasValid = false;
            foreach (var className in favorites) if (IsTypeValid(className, allowedTypes)) hasValid = true;
            if (!hasValid) return;

            tree.Add(new SearchTreeGroupEntry(new GUIContent("Favorite Nodes"), 1));
            foreach (var className in favorites)
            {
                if (!IsTypeValid(className, allowedTypes)) continue;
                DisplayNames.TryGetValue(className, out var displayName);
                tree.Add(new SearchTreeEntry(new GUIContent(displayName ?? className, icon)) { level = 2, userData = ResolveType(className) });
            }
            tree.Add(new SearchTreeEntry(new GUIContent("────────────────────")) { level = 1, userData = null });
        }

        private static bool AddPinnedNodes(List<SearchTreeEntry> tree, HashSet<Type> allowedTypes, Texture2D icon)
        {
            var pinned = new[] { "SpeechMessageNode", "SpeechNovellNode" };
            int addedCount = 0;
            foreach (var className in pinned)
            {
                if (!IsTypeValid(className, allowedTypes)) continue;
                DisplayNames.TryGetValue(className, out var displayName);
                tree.Add(new SearchTreeEntry(new GUIContent(displayName ?? className, icon)) { level = 1, userData = ResolveType(className) });
                addedCount++;
            }
            return addedCount > 0;
        }

        private static void AddCategories(List<SearchTreeEntry> tree, HashSet<Type> allowedTypes, Texture2D icon)
        {
            foreach (var (categoryName, nodeClasses) in Categories)
            {
                var validNodes = new List<(Type Type, string DisplayName)>();
                foreach (var className in nodeClasses)
                {
                    if (!IsTypeValid(className, allowedTypes)) continue;
                    DisplayNames.TryGetValue(className, out var displayName);
                    validNodes.Add((ResolveType(className), displayName ?? className));
                }
                if (validNodes.Count == 0) continue;

                tree.Add(new SearchTreeGroupEntry(new GUIContent(categoryName), 1));
                foreach (var (type, displayName) in validNodes)
                    tree.Add(new SearchTreeEntry(new GUIContent(displayName, icon)) { level = 2, userData = type });
            }
        }

        private static bool IsTypeValid(string className, HashSet<Type> allowedTypes)
        {
            var type = ResolveType(className);
            if (type == null) return false;
            if (allowedTypes == null || allowedTypes.Count == 0) return true;
            return allowedTypes.Contains(type);
        }

        private static Type ResolveType(string className)
        {
            return Type.GetType($"DialogueSystem.Editor.{className}") ??
                   Type.GetType($"DialogueSystem.{className}") ??
                   Type.GetType(className);
        }
    }
}
#endif