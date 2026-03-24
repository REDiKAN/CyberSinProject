using System.Linq;
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace DialogueSystem.Editor
{
    /// <summary>
    /// Нода для отображения спрайта персонажа в одном из 4 слотов экрана новеллы.
    /// Слоты: [0] SlotLeftFar (12%), [1] SlotLeftNear (32%), [2] SlotRightNear (68%), [3] SlotRightFar (88%)
    /// </summary>
    public class ShowSpriteInSlot : BaseNode
    {
        #region Данные ноды

        /// <summary>Выбранный спрайт персонажа</summary>
        public Sprite CharacterSprite { get; set; }

        /// <summary>Индекс выбранного слота (0-3)</summary>
        public int SelectedSlotIndex { get; set; } = 0;

        #endregion

        #region UI элементы

        private ObjectField spriteField;
        private DropdownField slotDropdown;
        private Image previewImage;
        private VisualElement previewContainer;

        #endregion

        #region Константы слотов

        private static readonly string[] SlotNames = new string[]
        {
            "SlotLeftFar (12%)",
            "SlotLeftNear (32%)",
            "SlotRightNear (68%)",
            "SlotRightFar (88%)"
        };

        private static readonly string[] SlotDisplayNames = new string[]
        {
            "[0] SlotLeftFar — левый дальний (12%)",
            "[1] SlotLeftNear — левый ближний (32%)",
            "[2] SlotRightNear — правый ближний (68%)",
            "[3] SlotRightFar — правый дальний (88%)"
        };

        #endregion

        #region Инициализация

        public override void Initialize(Vector2 position)
        {
            base.Initialize(position);
            title = "Show Sprite In Slot";

            // === Порты ===
            var inputPort = InstantiatePort(Orientation.Horizontal, Direction.Input, Port.Capacity.Multi, typeof(float));
            inputPort.portName = "Input";
            inputContainer.Add(inputPort);

            var outputPort = InstantiatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Multi, typeof(float));
            outputPort.portName = "Next";
            outputContainer.Add(outputPort);

            // === Поле выбора спрайта ===
            spriteField = new ObjectField("Sprite")
            {
                objectType = typeof(Sprite),
                allowSceneObjects = false
            };
            spriteField.RegisterValueChangedCallback(evt =>
            {
                CharacterSprite = evt.newValue as Sprite;
                UpdatePreview();
            });
            mainContainer.Add(spriteField);

            // === Выпадающий список слотов ===
            slotDropdown = new DropdownField("Slot", SlotDisplayNames.ToList(), SlotDisplayNames[0]);
            slotDropdown.RegisterValueChangedCallback(evt =>
            {
                // Извлекаем индекс из выбранной строки
                int newIndex = System.Array.FindIndex(SlotDisplayNames, s => s == evt.newValue);
                if (newIndex >= 0 && newIndex <= 3)
                {
                    SelectedSlotIndex = newIndex;
                }
            });
            mainContainer.Add(slotDropdown);

            // === Контейнер превью ===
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
                name = "SpritePreview",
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
                    borderRightWidth = 1,
                    //borderColor = new StyleColor(new Color(0.4f, 0.4f, 0.4f, 1f))
                }
            };
            previewImage.image = null; // Изначально пустое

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
        /// Обновляет превью изображения при выборе спрайта
        /// </summary>
        private void UpdatePreview()
        {
            if (previewImage == null) return;

            if (CharacterSprite != null)
            {
                previewImage.image = CharacterSprite.texture;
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
        private class ShowSpriteInSlotSerializedData
        {
            public string SpriteGuid;
            public int SlotIndex;
        }

        public override string SerializeNodeData()
        {
            string spriteGuid = string.Empty;
            if (CharacterSprite != null)
            {
                string assetPath = AssetDatabase.GetAssetPath(CharacterSprite);
                if (!string.IsNullOrEmpty(assetPath))
                {
                    spriteGuid = AssetDatabase.AssetPathToGUID(assetPath);
                }
            }

            var data = new ShowSpriteInSlotSerializedData
            {
                SpriteGuid = spriteGuid,
                SlotIndex = SelectedSlotIndex
            };

            return JsonUtility.ToJson(data);
        }

        public override void DeserializeNodeData(string jsonData)
        {
            if (string.IsNullOrEmpty(jsonData)) return;

            var data = JsonUtility.FromJson<ShowSpriteInSlotSerializedData>(jsonData);

            // Загружаем спрайт по GUID
            if (!string.IsNullOrEmpty(data.SpriteGuid))
            {
                string assetPath = AssetDatabase.GUIDToAssetPath(data.SpriteGuid);
                if (!string.IsNullOrEmpty(assetPath))
                {
                    CharacterSprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
                }
            }

            // Восстанавливаем индекс слота
            SelectedSlotIndex = Mathf.Clamp(data.SlotIndex, 0, 3);

            // Обновляем UI
            UpdateUIFromData();
        }

        /// <summary>
        /// Обновляет UI элементы из загруженных данных
        /// </summary>
        public void UpdateUIFromData()
        {
            if (spriteField != null)
            {
                spriteField.SetValueWithoutNotify(CharacterSprite);
            }

            if (slotDropdown != null && SelectedSlotIndex >= 0 && SelectedSlotIndex <= 3)
            {
                slotDropdown.SetValueWithoutNotify(SlotDisplayNames[SelectedSlotIndex]);
            }

            UpdatePreview();
        }

        #endregion
    }
}
