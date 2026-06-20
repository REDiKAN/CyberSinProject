using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace DialogueSystem.Editor
{
    /// <summary>
    /// ��������� DialogueContainer � JSON, ����������� � AI-��������.
    /// �������� ������ API AIDialogueImporter. ��������� ������������ �� UI-������.
    /// </summary>
    public static class DialogueJsonExporter
    {
        /// <summary>
        /// ����������� ��������� ������� � ����������������� JSON-������.
        /// </summary>
        /// <param name="container">�������� ScriptableObject</param>
        /// <param name="validateBeforeExport">���� true, ��������� ����������� ����� ����� ���������</param>
        /// <returns>JSON-������ ��� null ��� ������ ���������</returns>
        public static string ExportToJson(DialogueContainer container, bool validateBeforeExport = true)
        {
            if (container == null) throw new ArgumentNullException(nameof(container));

            if (validateBeforeExport && !ValidateGraphIntegrity(container, out string validationError))
            {
                Debug.LogWarning($"[AI Exporter] Export aborted: {validationError}");
                return null;
            }

            var dto = new DialogueExportDto
            {
                EntryNodeData = container.EntryNodeData != null ? MapEntryNode(container.EntryNodeData) : null,
                NodeLinks = container.NodeLinks.Where(l => !string.IsNullOrEmpty(l.BaseNodeGuid)).Select(MapLink).ToList(),
                SpeechNodeDatas = container.SpeechNodeDatas.Select(MapSpeechNode).ToList(),
                OptionNodeDatas = container.OptionNodeDatas.Select(MapOptionNode).ToList(),
                EndNodeDatas = container.EndNodeDatas.Select(MapEndNode).ToList(),
                IntExposedProperties = container.IntExposedProperties.Select(MapIntProp).ToList(),
                StringExposedProperties = container.StringExposedProperties.Select(MapStringProp).ToList(),
                BaseCharacterGuid = container.BaseCharacterGuid ?? string.Empty
            };

            return JsonUtility.ToJson(dto, prettyPrint: true);
        }

        #region Validation

        public static bool ValidateGraphIntegrity(DialogueContainer container, out string errorMessage)
        {
            errorMessage = string.Empty;
            if (container.EntryNodeData == null || string.IsNullOrEmpty(container.EntryNodeData.Guid))
            {
                errorMessage = "Missing EntryNodeData or empty GUID.";
                return false;
            }

            var allGuids = new HashSet<string>(capacity: 512);
            foreach (var node in container.EnumerateAllNodes())
                if (node != null && !string.IsNullOrEmpty(node.Guid)) allGuids.Add(node.Guid);

            var invalidLink = container.NodeLinks.FirstOrDefault(l =>
                string.IsNullOrEmpty(l.TargetNodeGuid) || !allGuids.Contains(l.TargetNodeGuid));

            if (invalidLink != null)
            {
                errorMessage = $"Dangling link detected: '{invalidLink.BaseNodeGuid}' -> '{invalidLink.TargetNodeGuid}'";
                return false;
            }
            return true;
        }
        private static void AddGuid<T>(T node, HashSet<string> set, Func<T, string> guidSelector)
        {
            if (node == null) return;
            var guid = guidSelector(node);
            if (!string.IsNullOrEmpty(guid))
                set.Add(guid);
        }

        /// <summary>
        /// ��������� ��������� ����� � �������� �� GUID.
        /// </summary>
        private static void AddGuids<T>(IEnumerable<T> list, HashSet<string> set, Func<T, string> guidSelector)
        {
            if (list == null) return;
            foreach (var node in list)
                AddGuid(node, set, guidSelector);
        }

        #endregion

        #region Mapping Logic

        private static EntryNodeDto MapEntryNode(EntryNodeData data) =>
            new EntryNodeDto { Guid = data.Guid, Position = FormatPosition(data.Position) };

        private static NodeLinkDto MapLink(NodeLinkData data) =>
            new NodeLinkDto
            {
                BaseNodeGuid = data.BaseNodeGuid,
                PortName = data.PortName,
                TargetNodeGuid = data.TargetNodeGuid
            };

        private static SpeechNodeDto MapSpeechNode(SpeechNodeData data) =>
            new SpeechNodeDto
            {
                Guid = data.Guid,
                Position = FormatPosition(data.Position),
                DialogueText = data.DialogueText ?? string.Empty,
                SpeakerName = data.SpeakerName ?? string.Empty,
                NodeType = data.NodeType ?? "SpeechNodeText"
            };

        private static OptionNodeDto MapOptionNode(OptionNodeData data) =>
            new OptionNodeDto
            {
                Guid = data.Guid,
                Position = FormatPosition(data.Position),
                ResponseText = data.ResponseText ?? string.Empty,
                NodeType = data.NodeType ?? "OptionNodeText"
            };

        private static EndNodeDto MapEndNode(EndNodeData data) =>
            new EndNodeDto
            {
                Guid = data.Guid,
                Position = FormatPosition(data.Position),
                NextDialogueName = data.NextDialogueName ?? string.Empty
            };

        private static IntExposedDto MapIntProp(IntExposedProperty data) =>
            new IntExposedDto
            {
                PropertyName = data.PropertyName,
                IntValue = data.IntValue,
                MinValue = data.MinValue,
                MaxValue = data.MaxValue
            };

        private static StringExposedDto MapStringProp(StringExposedProperty data) =>
            new StringExposedDto
            {
                PropertyName = data.PropertyName,
                StringValue = data.StringValue ?? string.Empty
            };

        /// <summary>
        /// ����������� Vector2 � ������ "(x,y)" � ������� �� ������������ �������� ��.
        /// </summary>
        private static string FormatPosition(Vector2 pos) =>
            $"({pos.x.ToString("F1", CultureInfo.InvariantCulture)},{pos.y.ToString("F1", CultureInfo.InvariantCulture)})";

        #endregion

        #region DTO Structures (Strictly match AI template)

        [Serializable]
        public class DialogueExportDto
        {
            public EntryNodeDto EntryNodeData;
            public List<NodeLinkDto> NodeLinks = new List<NodeLinkDto>();
            public List<SpeechNodeDto> SpeechNodeDatas = new List<SpeechNodeDto>();
            public List<OptionNodeDto> OptionNodeDatas = new List<OptionNodeDto>();
            public List<EndNodeDto> EndNodeDatas = new List<EndNodeDto>();
            public List<IntExposedDto> IntExposedProperties = new List<IntExposedDto>();
            public List<StringExposedDto> StringExposedProperties = new List<StringExposedDto>();
            public string BaseCharacterGuid;
        }

        [Serializable] public class EntryNodeDto { public string Guid; public string Position; }
        [Serializable] public class NodeLinkDto { public string BaseNodeGuid; public string PortName; public string TargetNodeGuid; }
        [Serializable] public class SpeechNodeDto { public string Guid; public string Position; public string DialogueText; public string SpeakerName; public string NodeType; }
        [Serializable] public class OptionNodeDto { public string Guid; public string Position; public string ResponseText; public string NodeType; }
        [Serializable] public class EndNodeDto { public string Guid; public string Position; public string NextDialogueName; }
        [Serializable] public class IntExposedDto { public string PropertyName; public int IntValue; public int MinValue; public int MaxValue; }
        [Serializable] public class StringExposedDto { public string PropertyName; public string StringValue; }

        #endregion
    }
}