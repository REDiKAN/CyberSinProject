namespace DialogueSystem.Editor
{
    using UnityEditor;
    using UnityEditor.Experimental.GraphView;
    using UnityEditor.UIElements;
    using UnityEngine;
    using UnityEngine.UIElements;
    using System.Collections.Generic;

    public class ShowSpriteInSlot : BaseNode
    {
        public Sprite CharacterSprite { get; set; }
        public int SelectedSlotIndex { get; set; } = 0;
        public float Hue { get; set; } = 0f;
        public float Saturation { get; set; } = 0f;
        public float Brightness { get; set; } = 0f;

        private ObjectField spriteField;
        private DropdownField slotDropdown;
        private Image previewImage;
        private Slider hueSlider, satSlider, brightSlider;
        private FloatField hueField, satField, brightField;

        // Хранение временной текстуры для корректной очистки
        private Sprite _tempCorrectedSprite;

        private static readonly string[] SlotDisplayNames = new string[]
        {
            "[0] SlotLeftFar - Левый дальний (12%)",
            "[1] SlotLeftNear - Левый ближний (32%)",
            "[2] SlotRightNear - Правый ближний (68%)",
            "[3] SlotRightFar - Правый дальний (88%)"
        };

        public override void Initialize(Vector2 position)
        {
            base.Initialize(position);
            title = "Show Sprite In Slot";

            var inputPort = InstantiatePort(Orientation.Horizontal, Direction.Input, Port.Capacity.Multi, typeof(float));
            inputPort.portName = "Input"; inputContainer.Add(inputPort);
            var outputPort = InstantiatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Multi, typeof(float));
            outputPort.portName = "Next"; outputContainer.Add(outputPort);

            // === 1. Поле спрайта ===
            spriteField = new ObjectField("Sprite")
            {
                objectType = typeof(Sprite),
                allowSceneObjects = false
            };
            spriteField.RegisterValueChangedCallback(evt =>
            {
                CharacterSprite = evt.newValue as Sprite;
                UpdatePreview();
                MarkGraphDirty();
            });
            mainContainer.Add(spriteField);

            // === 2. Выбор слота ===
            slotDropdown = new DropdownField("Slot", new List<string>(SlotDisplayNames), SlotDisplayNames[0]);
            slotDropdown.RegisterValueChangedCallback(evt =>
            {
                int newIndex = System.Array.FindIndex(SlotDisplayNames, s => s == evt.newValue);
                if (newIndex >= 0) SelectedSlotIndex = newIndex;
                MarkGraphDirty();
            });
            mainContainer.Add(slotDropdown);

            // === 3. Цветокоррекция ===
            AddColorCorrectionUI();

            // === 4. Превью ===
            previewImage = new Image
            {
                style = { width = 100, height = 100, marginTop = 10, marginBottom = 5, alignSelf = Align.Center,
                          backgroundColor = new StyleColor(new Color(0.2f, 0.2f, 0.2f, 1f)),
                          borderTopLeftRadius = 4, borderTopRightRadius = 4,
                          borderBottomLeftRadius = 4, borderBottomRightRadius = 4 }
            };
            mainContainer.Add(previewImage);

            RefreshExpandedState();
            RefreshPorts();
            capabilities |= Capabilities.Deletable;
            SetPosition(new Rect(position, new Vector2(280, 420)));

            RegisterCallback<DetachFromPanelEvent>(OnDetachFromPanel);
        }

        private void AddColorCorrectionUI()
        {
            var header = new Label("Color Correction") { style = { unityFontStyleAndWeight = FontStyle.Bold, marginTop = 10, marginBottom = 5 } };
            mainContainer.Add(header);

            (hueSlider, hueField) = CreateSlider("Hue", -180f, 180f, Hue, 1, v => { Hue = v; UpdatePreview(); MarkGraphDirty(); });
            (satSlider, satField) = CreateSlider("Saturation", -1f, 1f, Saturation, 2, v => { Saturation = v; UpdatePreview(); MarkGraphDirty(); });
            (brightSlider, brightField) = CreateSlider("Brightness", -1f, 1f, Brightness, 2, v => { Brightness = v; UpdatePreview(); MarkGraphDirty(); });

            var resetBtn = new Button(() => {
                Hue = 0f; Saturation = 0f; Brightness = 0f;
                hueSlider.SetValueWithoutNotify(0f); satSlider.SetValueWithoutNotify(0f); brightSlider.SetValueWithoutNotify(0f);
                hueField.SetValueWithoutNotify(0f); satField.SetValueWithoutNotify(0f); brightField.SetValueWithoutNotify(0f);
                UpdatePreview();
                MarkGraphDirty();
            })
            { text = "Reset Color", style = { marginTop = 5 } };
            mainContainer.Add(resetBtn);
        }

        private (Slider slider, FloatField field) CreateSlider(string label, float min, float max, float startValue, int decimals, System.Action<float> onChanged)
        {
            var row = new VisualElement { style = { flexDirection = FlexDirection.Row, marginBottom = 4 } };
            var slider = new Slider(min, max) { value = startValue, style = { flexGrow = 1, marginRight = 5 } };
            var field = new FloatField { value = startValue, style = { width = 50 }, formatString = $"F{decimals}" };

            slider.RegisterValueChangedCallback(evt => {
                field.SetValueWithoutNotify(evt.newValue);
                onChanged(evt.newValue);
            });
            field.RegisterValueChangedCallback(evt => {
                slider.SetValueWithoutNotify(Mathf.Clamp(evt.newValue, min, max));
                onChanged(evt.newValue);
            });

            row.Add(new Label(label) { style = { width = 80 } });
            row.Add(slider);
            row.Add(field);
            mainContainer.Add(row);
            return (slider, field);
        }

        private void UpdatePreview()
        {
            if (previewImage == null) return;

            if (CharacterSprite == null || CharacterSprite.texture == null)
            {
                previewImage.image = null;
                return;
            }

            Texture texToRender = CharacterSprite.texture;

            if (NeedsColorCorrection(Hue, Saturation, Brightness))
            {
                // Очищаем предыдущую временную текстуру
                CleanupTempSprite();

                _tempCorrectedSprite = DialogueSystem.SpriteColorCorrection.ApplyColorCorrection(
                    CharacterSprite, Hue, Saturation, Brightness);

                if (_tempCorrectedSprite != null && _tempCorrectedSprite.texture != null)
                    texToRender = _tempCorrectedSprite.texture;
            }

            // === FIX: Прямое присваивание .image вместо SetValueWithoutNotify ===
            previewImage.image = texToRender;
        }

        private bool NeedsColorCorrection(float h, float s, float b) =>
            Mathf.Abs(h) > 0.01f || Mathf.Abs(s) > 0.01f || Mathf.Abs(b) > 0.01f;

        private void MarkGraphDirty()
        {
            GetFirstAncestorOfType<DialogueGraphView>()?.MarkUnsavedChangeWithoutFile();
        }

        private void CleanupTempSprite()
        {
            if (_tempCorrectedSprite != null)
            {
                if (_tempCorrectedSprite.texture != null)
                    Object.DestroyImmediate(_tempCorrectedSprite.texture);
                Object.DestroyImmediate(_tempCorrectedSprite);
                _tempCorrectedSprite = null;
            }
        }

        private void OnDetachFromPanel(DetachFromPanelEvent evt)
        {
            CleanupTempSprite();
            UnregisterCallback<DetachFromPanelEvent>(OnDetachFromPanel);
        }

        [System.Serializable]
        private class ShowSpriteInSlotSerializedData
        {
            public string SpriteGuid; public int SlotIndex;
            public float Hue, Saturation, Brightness;
        }

        public override string SerializeNodeData()
        {
            string spriteGuid = CharacterSprite != null ? AssetDatabaseHelper.GetAssetGuid(CharacterSprite) : "";
            var data = new ShowSpriteInSlotSerializedData { SpriteGuid = spriteGuid, SlotIndex = SelectedSlotIndex, Hue = Hue, Saturation = Saturation, Brightness = Brightness };
            return JsonUtility.ToJson(data);
        }

        public override void DeserializeNodeData(string jsonData)
        {
            if (string.IsNullOrEmpty(jsonData)) return;
            var data = JsonUtility.FromJson<ShowSpriteInSlotSerializedData>(jsonData);
            if (!string.IsNullOrEmpty(data.SpriteGuid)) CharacterSprite = AssetDatabaseHelper.LoadAssetFromGuid<Sprite>(data.SpriteGuid);
            SelectedSlotIndex = Mathf.Clamp(data.SlotIndex, 0, 3);
            Hue = data.Hue; Saturation = data.Saturation; Brightness = data.Brightness;
            UpdateUIFromData();
        }

        public void UpdateUIFromData()
        {
            spriteField?.SetValueWithoutNotify(CharacterSprite);
            slotDropdown?.SetValueWithoutNotify(SlotDisplayNames[SelectedSlotIndex]);
            hueSlider?.SetValueWithoutNotify(Hue); satSlider?.SetValueWithoutNotify(Saturation); brightSlider?.SetValueWithoutNotify(Brightness);
            hueField?.SetValueWithoutNotify(Hue); satField?.SetValueWithoutNotify(Saturation); brightField?.SetValueWithoutNotify(Brightness);
            UpdatePreview();
        }
    }
}