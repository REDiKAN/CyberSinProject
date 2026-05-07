using UnityEditor.Experimental.GraphView;
using UnityEngine;

namespace DialogueSystem.Editor
{
    /// <summary>
    /// Визуальный элемент группы для объединения узлов в графе.
    /// </summary>
    public class DialogueGroup : Group
    {
        public string GroupGuid { get; set; }
        private DialogueGraphView _parentGraphView;

        public DialogueGroup(string title, string guid, Vector2 position, DialogueGraphView graphView)
        {
            GroupGuid = guid;
            _parentGraphView = graphView;

            SetPosition(new Rect(position, new Vector2(300, 200)));

            style.backgroundColor = new Color(0.15f, 0.15f, 0.15f, 0.5f);

            style.paddingTop = 20;
            style.paddingLeft = 10;
            style.paddingRight = 10;
            style.paddingBottom = 10;
        }
    }
}