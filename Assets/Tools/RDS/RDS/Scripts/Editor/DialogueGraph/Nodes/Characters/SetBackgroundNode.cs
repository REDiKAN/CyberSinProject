using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace DialogueSystem.Editor
{
    public class SetBackgroundNode : BaseNode
    {
        public Sprite BackgroundSprite { get; set; }
        private ObjectField spriteField;
        private Image previewImage;

        public void SyncFromUI() => BackgroundSprite = spriteField?.value as Sprite ?? BackgroundSprite;

        public override void Initialize(Vector2 position)
        {
            base.Initialize(position);
            title = "Set Background";

            var inputPort = InstantiatePort(Orientation.Horizontal, Direction.Input, Port.Capacity.Multi, typeof(float));
            inputPort.portName = "Input";
            inputContainer.Add(inputPort);

            var outputPort = InstantiatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Multi, typeof(float));
            outputPort.portName = "Next";
            outputContainer.Add(outputPort);

            // === FIX 1: Запрет сценических объектов для стабильной сериализации ===
            spriteField = new ObjectField("Background Sprite")
            {
                objectType = typeof(Sprite),
                allowSceneObjects = false
            };
            spriteField.RegisterValueChangedCallback(evt =>
            {
                BackgroundSprite = evt.newValue as Sprite;
                UpdatePreview();
                // === FIX 2: Уведомление графа об изменении для Undo/Save ===
                GetFirstAncestorOfType<DialogueGraphView>()?.MarkUnsavedChangeWithoutFile();
            });
            mainContainer.Add(spriteField);

            previewImage = new Image
            {
                style = {
                    width = 100, height = 100, marginTop = 10, marginBottom = 5, alignSelf = Align.Center,
                    backgroundColor = new StyleColor(new Color(0.2f, 0.2f, 0.2f, 1f)),
                    borderTopLeftRadius = 4, borderTopRightRadius = 4,
                    borderBottomLeftRadius = 4, borderBottomRightRadius = 4
                }
            };
            mainContainer.Add(previewImage);

            RefreshExpandedState();
            RefreshPorts();
            capabilities |= Capabilities.Deletable;
            SetPosition(new Rect(position, new Vector2(280, 220)));
        }

        private void UpdatePreview()
        {
            if (previewImage == null) return;

            // === FIX 3: Безопасная проверка текстуры ===
            if (BackgroundSprite != null && BackgroundSprite.texture != null)
            {
                previewImage.image = BackgroundSprite.texture;
                previewImage.style.backgroundColor = new StyleColor(new Color(0.15f, 0.15f, 0.15f, 1f));
            }
            else
            {
                previewImage.image = null;
                previewImage.style.backgroundColor = new StyleColor(new Color(0.2f, 0.2f, 0.2f, 1f));
            }
        }

        [System.Serializable]
        private class SetBackgroundNodeSerializedData
        {
            public string SpriteGuid;
        }

        public override string SerializeNodeData()
        {
            string spriteGuid = string.Empty;
            if (BackgroundSprite != null)
            {
                string assetPath = AssetDatabase.GetAssetPath(BackgroundSprite);
                if (!string.IsNullOrEmpty(assetPath))
                    spriteGuid = AssetDatabase.AssetPathToGUID(assetPath);
            }
            return JsonUtility.ToJson(new SetBackgroundNodeSerializedData { SpriteGuid = spriteGuid });
        }

        public override void DeserializeNodeData(string jsonData)
        {
            if (string.IsNullOrEmpty(jsonData)) return;
            var data = JsonUtility.FromJson<SetBackgroundNodeSerializedData>(jsonData);
            if (!string.IsNullOrEmpty(data.SpriteGuid))
            {
                string assetPath = AssetDatabase.GUIDToAssetPath(data.SpriteGuid);
                if (!string.IsNullOrEmpty(assetPath))
                    BackgroundSprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            }
            UpdateUIFromData();
        }

        public void UpdateUIFromData()
        {
            spriteField?.SetValueWithoutNotify(BackgroundSprite);
            UpdatePreview();
        }
    }
}