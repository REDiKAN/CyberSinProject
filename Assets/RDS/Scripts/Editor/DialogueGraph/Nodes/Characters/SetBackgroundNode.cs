using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace DialogueSystem.Editor
{
    /// <summary>
    /// Нода для установки фонового изображения в Novel-режиме.
    /// Вызывает NovellUiController.Instance.SetBackground(sprite) при выполнении.
    /// </summary>
    public class SetBackgroundNode : BaseNode
    {
        #region Свойства данных

        /// <summary>Спрайт фонового изображения (локации)</summary>
        public Sprite BackgroundSprite { get; set; }

        #endregion

        #region UI элементы

        private ObjectField spriteField;
        private Image previewImage;
        private VisualElement previewContainer;

        #endregion

        #region Инициализация

        public override void Initialize(Vector2 position)
        {
            base.Initialize(position);
            title = "Set Background";

            // === Порты ===
            var inputPort = InstantiatePort(Orientation.Horizontal, Direction.Input, Port.Capacity.Multi, typeof(float));
            inputPort.portName = "Input";
            inputContainer.Add(inputPort);

            var outputPort = InstantiatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Multi, typeof(float));
            outputPort.portName = "Next";
            outputContainer.Add(outputPort);

            // === Поле выбора спрайта ===
            spriteField = new ObjectField("Background Sprite")
            {
                objectType = typeof(Sprite),
                allowSceneObjects = false
            };
            spriteField.RegisterValueChangedCallback(evt =>
            {
                BackgroundSprite = evt.newValue as Sprite;
                UpdatePreview();
            });
            mainContainer.Add(spriteField);

            // === Контейнер для превью ===
            previewContainer = new VisualElement
            {
                name = "PreviewContainer",
                style =
                {
                    marginTop = 10,
                    marginBottom = 5,
                    alignItems = Align.Center
                }
            };

            // === Превью изображение 100x100 ===
            previewImage = new Image
            {
                name = "BackgroundPreview",
                style =
                {
                    width = 100,
                    height = 100,
                    backgroundColor = new StyleColor(new Color(0.2f, 0.2f, 0.2f, 1f)),
                    borderTopLeftRadius = 4,
                    borderTopRightRadius = 4,
                    borderBottomLeftRadius = 4,
                    borderBottomRightRadius = 4,
                    borderBottomWidth = 1,
                    borderTopWidth = 1,
                    borderLeftWidth = 1,
                    borderRightWidth = 1
                }
            };
            previewImage.image = null;

            // Лейбл под превью
            var previewLabel = new Label("Preview (100x100)")
            {
                style =
                {
                    fontSize = 9,
                    color = new StyleColor(Color.gray),
                    marginTop = 2
                }
            };

            previewContainer.Add(previewImage);
            previewContainer.Add(previewLabel);
            mainContainer.Add(previewContainer);

            // === Финализация ===
            RefreshExpandedState();
            RefreshPorts();
            capabilities |= Capabilities.Deletable;

            // Установка размера ноды
            SetPosition(new Rect(position, new Vector2(280, 280)));
        }

        #endregion

        #region Превью

        /// <summary>
        /// Обновляет превью изображения для выбранного спрайта.
        /// </summary>
        private void UpdatePreview()
        {
            if (previewImage == null) return;

            if (BackgroundSprite != null)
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

        #endregion

        #region Сериализация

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
                {
                    spriteGuid = AssetDatabase.AssetPathToGUID(assetPath);
                }
            }

            var data = new SetBackgroundNodeSerializedData
            {
                SpriteGuid = spriteGuid
            };

            return JsonUtility.ToJson(data);
        }

        public override void DeserializeNodeData(string jsonData)
        {
            if (string.IsNullOrEmpty(jsonData)) return;

            var data = JsonUtility.FromJson<SetBackgroundNodeSerializedData>(jsonData);

            // Загружаем спрайт по GUID
            if (!string.IsNullOrEmpty(data.SpriteGuid))
            {
                string assetPath = AssetDatabase.GUIDToAssetPath(data.SpriteGuid);
                if (!string.IsNullOrEmpty(assetPath))
                {
                    BackgroundSprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
                }
            }

            // Обновляем UI
            UpdateUIFromData();
        }

        /// <summary>
        /// Обновляет UI элементы на основе загруженных данных.
        /// </summary>
        public void UpdateUIFromData()
        {
            if (spriteField != null)
            {
                spriteField.SetValueWithoutNotify(BackgroundSprite);
            }

            UpdatePreview();
        }

        #endregion
    }
}
