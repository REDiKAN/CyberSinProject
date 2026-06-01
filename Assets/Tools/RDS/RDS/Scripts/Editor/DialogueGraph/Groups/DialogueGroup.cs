using UnityEditor.Experimental.GraphView;
using UnityEngine;

namespace DialogueSystem.Editor
{
    public class DialogueGroup : Group
    {
        public string GroupGuid { get; set; }
        public Color BackgroundColor { get; private set; }
        private DialogueGraphView _parentGraphView;

        public DialogueGroup(string title, string guid, Vector2 position, DialogueGraphView graphView)
        {
            GroupGuid = guid;
            _parentGraphView = graphView;
            SetPosition(new Rect(position, new Vector2(300, 200)));
            BackgroundColor = new Color(0.15f, 0.15f, 0.15f, 0.5f);
            style.backgroundColor = BackgroundColor;
            style.paddingTop = 20;
            style.paddingLeft = 10;
            style.paddingRight = 10;
            style.paddingBottom = 10;
        }

        public void SetBackgroundColor(Color color)
        {
            BackgroundColor = color;
            style.backgroundColor = color;
        }
    }
}