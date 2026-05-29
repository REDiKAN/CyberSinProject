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

        /// <summary>
        /// ��������� ����������� ����� ����� ���������.
        /// ����������: ���������� �������� GUID ������ ���������� ������������ �� BaseNodeData,
        /// ��� ��� IntConditionNodeData � ������� ����������� �� ��������� BaseNodeData.
        /// </summary>
        public static bool ValidateGraphIntegrity(DialogueContainer container, out string errorMessage)
        {
            errorMessage = string.Empty;

            if (container.EntryNodeData == null || string.IsNullOrEmpty(container.EntryNodeData.Guid))
            {
                errorMessage = "Missing EntryNodeData or empty GUID.";
                return false;
            }

            var allGuids = new HashSet<string>(capacity: 512);
            AddGuid(container.EntryNodeData, allGuids, n => n.Guid);

            AddGuids(container.SpeechNodeDatas, allGuids, n => n.Guid);
            AddGuids(container.SpeechNodeImageDatas, allGuids, n => n.Guid);
            AddGuids(container.SpeechRandNodeDatas, allGuids, n => n.Guid);
            AddGuids(container.SpeechMessageNodeDatas, allGuids, n => n.Guid);
            AddGuids(container.SpeechNovellNodeDatas, allGuids, n => n.Guid);
            AddGuids(container.OptionNodeDatas, allGuids, n => n.Guid);
            AddGuids(container.OptionNodeImageDatas, allGuids, n => n.Guid);
            AddGuids(container.IntConditionNodeDatas, allGuids, n => n.Guid);
            AddGuids(container.StringConditionNodeDatas, allGuids, n => n.Guid);
            AddGuids(container.ModifyIntNodeDatas, allGuids, n => n.Guid);
            AddGuids(container.EndNodeDatas, allGuids, n => n.Guid);
            AddGuids(container.EventNodeDatas, allGuids, n => n.Guid);
            AddGuids(container.CharacterIntConditionNodeDatas, allGuids, n => n.Guid);
            AddGuids(container.CharacterModifyIntNodeDatas, allGuids, n => n.Guid);
            AddGuids(container.DebugLogNodeDatas, allGuids, n => n.Guid);
            AddGuids(container.DebugWarningNodeDatas, allGuids, n => n.Guid);
            AddGuids(container.DebugErrorNodeDatas, allGuids, n => n.Guid);
            AddGuids(container.RandomBranchNodeDatas, allGuids, n => n.Guid);
            AddGuids(container.NoteNodeDatas, allGuids, n => n.Guid);
            AddGuids(container.TimerNodeDatas, allGuids, n => n.Guid);
            AddGuids(container.PauseNodeDatas, allGuids, n => n.Guid);
            AddGuids(container.WireNodeDatas, allGuids, n => n.Guid);
            AddGuids(container.CharacterButtonPressNodeDatas, allGuids, n => n.Guid);
            AddGuids(container.SwitchUIModeNodeDatas, allGuids, n => n.Guid);
            AddGuids(container.ChangeChatIconNodeDatas, allGuids, n => n.Guid);
            AddGuids(container.ChangeChatNameNodeDatas, allGuids, n => n.Guid);
            AddGuids(container.SubDialogueNodeDatas, allGuids, n => n.Guid);
            AddGuids(container.ShowSpriteInSlotNodeDatas, allGuids, n => n.Guid);
            AddGuids(container.SetBackgroundNodeDatas, allGuids, n => n.Guid);
            AddGuids(container.ClearBackgroundNodeDatas, allGuids, n => n.Guid);
            AddGuids(container.CharacterStringConditionNodeDatas, allGuids, n => n.Guid);
            AddGuids(container.CharacterModifyStringNodeDatas, allGuids, n => n.Guid);
            AddGuids(container.CharacterFloatConditionNodeDatas, allGuids, n => n.Guid);
            AddGuids(container.CharacterModifyFloatNodeDatas, allGuids, n => n.Guid);
            AddGuids(container.CharacterBoolConditionNodeDatas, allGuids, n => n.Guid);
            AddGuids(container.CharacterModifyBoolNodeDatas, allGuids, n => n.Guid);
            AddGuids(container.PreviewDialogueNodeDatas, allGuids, n => n.Guid);
            AddGuids(container.RemoveSpriteFromSlotNodeDatas, allGuids, n => n.Guid);
            AddGuids(container.PhoneControlNodeDatas, allGuids, n => n.Guid);

            var invalidLink = container.NodeLinks.FirstOrDefault(l =>
                string.IsNullOrEmpty(l.TargetNodeGuid) || !allGuids.Contains(l.TargetNodeGuid));

            if (invalidLink != null)
            {
                errorMessage = $"Dangling link detected: '{invalidLink.BaseNodeGuid}' -> '{invalidLink.TargetNodeGuid}'";
                return false;
            }

            return true;
        }

        /// <summary>
        /// ��������� ��������� GUID ������ ���� � �����, ��������� �������-��������.
        /// �������� ����������� ������������ � ������������ ������� ���������.
        /// </summary>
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