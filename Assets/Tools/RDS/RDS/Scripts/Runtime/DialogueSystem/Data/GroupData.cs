using System;
using System.Collections.Generic;
using UnityEngine;

namespace DialogueSystem
{
    [Serializable]
    public class GroupData
    {
        public string Guid;
        public string Title;
        public Vector2 Position;
        public Color BackgroundColor = new Color(0.15f, 0.15f, 0.15f, 0.5f);
        public List<string> NodeGuids = new List<string>();
    }
}