#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace DialogueSystem.Editor
{
    /// <summary>
    /// DTO для предварительно извлечённых данных узла.
    /// Избегает повторных вызовов свойств и рефлексии в hot-path.
    /// </summary>
    internal readonly struct NodeSearchData
    {
        public readonly string Guid;
        public readonly string TextContent;
        public readonly string SpeakerGuid;
        public readonly Type NodeType;

        public NodeSearchData(string guid, string text, string speakerGuid, Type nodeType)
        {
            Guid = guid;
            TextContent = text;
            SpeakerGuid = speakerGuid;
            NodeType = nodeType;
        }
    }

    /// <summary>
    /// Критерии поиска. Изменяются из UI, передаются в evaluator.
    /// </summary>
    internal sealed class SearchCriteria
    {
        public string SearchText { get; set; } = string.Empty;
        public HashSet<string> CharacterGuids { get; } = new HashSet<string>();
        public HashSet<Type> SelectedNodeTypes { get; } = new HashSet<Type>();

        public SearchCriteria() { }

        internal SearchCriteria(string text, HashSet<string> chars, HashSet<Type> types)
        {
            SearchText = text;
            if (chars != null) foreach (var g in chars) CharacterGuids.Add(g);
            if (types != null) foreach (var t in types) SelectedNodeTypes.Add(t);
        }

        public bool HasActiveFilters =>
            !string.IsNullOrWhiteSpace(SearchText) ||
            CharacterGuids.Count > 0 ||
            SelectedNodeTypes.Count > 0;
    }

    /// <summary>
    /// Чистая функция фильтрации. Не создаёт объектов, не использует LINQ в цикле.
    /// </summary>
    internal static class SearchFilterEvaluator
    {
        private static readonly HashSet<Type> _cachedNodeTypes = InitializeNodeTypes();
        public static IReadOnlyList<Type> AvailableNodeTypes => _cachedNodeTypes.ToList().AsReadOnly();

        internal static NodeSearchData ExtractFromNode(BaseNode node)
        {
            if (node == null || string.IsNullOrEmpty(node.GUID))
                return new NodeSearchData(string.Empty, string.Empty, null, typeof(BaseNode));

            string text = node switch
            {
                SpeechMessageNode sm => sm.DialogueText,
                SpeechNovellNode sn => sn.DialogueText,
                SpeechNodeText st => st.DialogueText,
                SpeechNodeImage si => si.DialogueText,
                SpeechNodeRandText sr => sr.variantElements.FirstOrDefault()?.Data.Text ?? string.Empty,
                OptionNodeText ot => ot.ResponseText,
                DebugLogNode dl => dl.MessageText,
                DebugWarningNode dw => dw.MessageText,
                DebugErrorNode de => de.MessageText,
                NoteNode nn => nn.NoteText,
                SpeechNode speech => speech.DialogueText,
                _ => string.Empty
            };

            string speakerGuid = node switch
            {
                SpeechMessageNode sm => AssetDatabaseHelper.GetAssetGuid(sm.Speaker),
                SpeechNovellNode sn => AssetDatabaseHelper.GetAssetGuid(sn.Speaker),
                SpeechNodeText st => AssetDatabaseHelper.GetAssetGuid(st.Speaker),
                SpeechNodeImage si => AssetDatabaseHelper.GetAssetGuid(si.Speaker),
                SpeechNodeRandText sr => AssetDatabaseHelper.GetAssetGuid(sr.Speaker),
                SpeechNode speech => AssetDatabaseHelper.GetAssetGuid(speech.Speaker),
                _ => null
            };

            return new NodeSearchData(node.GUID, text ?? string.Empty, speakerGuid, node.GetType());
        }

        internal static bool IsMatch(in NodeSearchData data, in SearchCriteria criteria)
        {
            if (!criteria.HasActiveFilters) return false;

            if (!string.IsNullOrWhiteSpace(criteria.SearchText))
                if (data.TextContent.IndexOf(criteria.SearchText, StringComparison.OrdinalIgnoreCase) < 0)
                    return false;

            if (criteria.CharacterGuids.Count > 0)
                if (string.IsNullOrEmpty(data.SpeakerGuid) || !criteria.CharacterGuids.Contains(data.SpeakerGuid))
                    return false;

            if (criteria.SelectedNodeTypes.Count > 0)
                if (!criteria.SelectedNodeTypes.Contains(data.NodeType))
                    return false;

            return true;
        }

        private static HashSet<Type> InitializeNodeTypes()
        {
            var types = new HashSet<Type>();
            var assembly = Assembly.GetAssembly(typeof(BaseNode));

            if (assembly == null) return types;

            foreach (var type in assembly.GetTypes())
                if (!type.IsAbstract && type.IsSubclassOf(typeof(BaseNode)))
                    types.Add(type);

            return types;
        }
    }
}
#endif