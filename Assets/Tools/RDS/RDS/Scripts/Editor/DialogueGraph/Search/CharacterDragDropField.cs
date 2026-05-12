#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace DialogueSystem.Editor
{
    internal sealed class CharacterDragDropField : VisualElement
    {
        public event System.Action<HashSet<string>> OnCharactersChanged;
        private readonly HashSet<string> _guids = new HashSet<string>();
        private readonly Dictionary<string, VisualElement> _badgeCache = new Dictionary<string, VisualElement>();
        private readonly VisualElement _container;

        public CharacterDragDropField()
        {
            style.flexDirection = FlexDirection.Column;
            style.paddingTop = 4; style.paddingBottom = 4;
            style.backgroundColor = new Color(0.15f, 0.15f, 0.15f);
            style.minHeight = 28;

            var label = new Label("Drag CharacterData here")
            { style = { fontSize = 10, color = Color.gray, marginLeft = 6, marginTop = 6 } };
            Add(label);

            _container = new VisualElement
            { style = { flexDirection = FlexDirection.Row, flexWrap = Wrap.Wrap, marginTop = 2 } };
            Add(_container);

            RegisterCallback<DragUpdatedEvent>(OnDragUpdated);
            RegisterCallback<DragPerformEvent>(OnDragPerform);
            RegisterCallback<DragLeaveEvent>(OnDragLeave);
        }

        private void OnDragUpdated(DragUpdatedEvent evt)
        {
            if (DragAndDrop.objectReferences.Any(o => o is CharacterData))
            {
                DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
                evt.StopPropagation();
            }
        }

        private void OnDragPerform(DragPerformEvent evt)
        {
            DragAndDrop.AcceptDrag();
            evt.StopPropagation();

            bool changed = false;
            foreach (var obj in DragAndDrop.objectReferences)
            {
                if (obj is CharacterData character)
                {
                    string guid = AssetDatabaseHelper.GetAssetGuid(character);
                    if (!string.IsNullOrEmpty(guid) && _guids.Add(guid))
                    {
                        AddBadge(guid, character.name);
                        changed = true;
                    }
                }
            }
            if (changed) NotifyChanged();
        }

        private void OnDragLeave(DragLeaveEvent evt) => DragAndDrop.visualMode = DragAndDropVisualMode.Rejected;

        private void AddBadge(string guid, string name)
        {
            var badge = new Label(name)
            {
                tooltip = guid,
                style = {
                    backgroundColor = new Color(0.25f, 0.35f, 0.6f, 0.8f),
                    color = Color.white, fontSize = 9,
                    paddingTop = 2, paddingBottom = 2, paddingLeft = 6, paddingRight = 6,
                    borderTopLeftRadius = 10, borderTopRightRadius = 10,
                    borderBottomLeftRadius = 10, borderBottomRightRadius = 10,
                    marginRight = 4, marginBottom = 2,
                    unityTextAlign = TextAnchor.MiddleCenter
                }
            };
            badge.RegisterCallback<PointerDownEvent>(e => {
                _guids.Remove(guid);
                _container.Remove(badge);
                _badgeCache.Remove(guid);
                NotifyChanged();
                e.StopPropagation();
            });

            _container.Add(badge);
            _badgeCache[guid] = badge;
        }

        private void NotifyChanged() => OnCharactersChanged?.Invoke(_guids);
        public void Clear() { _guids.Clear(); _container.Clear(); _badgeCache.Clear(); NotifyChanged(); }
        public HashSet<string> GetGuids() => _guids;
    }
}
#endif