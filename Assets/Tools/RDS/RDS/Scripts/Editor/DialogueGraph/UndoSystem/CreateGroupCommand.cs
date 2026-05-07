using System.Collections.Generic;
using UnityEngine;

namespace DialogueSystem.Editor
{
    public class CreateGroupCommand : GraphCommand
    {
        private DialogueGroup _group;
        private string _title;
        private Vector2 _position;
        private List<BaseNode> _selectedNodes;

        public CreateGroupCommand(DialogueGraphView graphView, string title, Vector2 position, List<BaseNode> selectedNodes) : base(graphView)
        {
            _title = title;
            _position = position;
            _selectedNodes = selectedNodes;
        }

        public override void Execute()
        {
            string guid = System.Guid.NewGuid().ToString();
            _group = new DialogueGroup(_title, guid, _position, graphView);

            graphView.AddElement(_group);

            if (_selectedNodes != null)
                foreach (var node in _selectedNodes)
                    if (node != null && node.parent != null)
                        _group.AddElement(node);

            graphView.MarkUnsavedChangeWithoutFile();
        }

        public override void Undo()
        {
            if (_group != null && _group.parent != null)
            {
                graphView.RemoveElement(_group);
                graphView.MarkUnsavedChangeWithoutFile();
            }
        }
    }
}