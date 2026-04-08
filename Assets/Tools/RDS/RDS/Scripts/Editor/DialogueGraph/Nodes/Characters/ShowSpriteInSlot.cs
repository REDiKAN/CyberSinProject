namespace DialogueSystem.Editor
{
    using UnityEditor;
    using UnityEditor.Experimental.GraphView;
    using UnityEditor.UIElements;
    using UnityEngine;
    using UnityEngine.UIElements;

    /// <summary>
    /// Нода для отображения спрайта персонажа в одном из 4 слотов новеллы.
    /// Поддерживает цветокоррекцию (Hue, Saturation, Brightness).
    /// </summary>
    public class ShowSpriteInSlot : BaseNode
    {
        #region Публичные свойства (ИСПРАВЛЕНО: Добавлены поля цветокоррекции)
        public Sprite CharacterSprite { get; set; }
        public int SelectedSlotIndex { get; set; } = 0;

        public float Hue { get; set; } = 0f;
        public float Saturation { get; set; } = 0f;
        public float Brightness { get; set; } = 0f;
        #endregion

        #region UI Элементы
        private ObjectField spriteField;
        private DropdownField slotDropdown;
        private Image previewImage;

        private Slider hueSlider, satSlider, brightSlider;
        private FloatField hueField, satField, brightField;
        #endregion

        #region Константы слотов
        private static readonly string[] SlotDisplayNames = new string[]
        {
            "[0] SlotLeftFar • Слева вдали (12%)",
            "[1] SlotLeftNear • Слева вблизи (32%)",
            "[2] SlotRightNear • Справа вблизи (68%)",
            "[3] SlotRightFar • Справа вдали (88%)"
        };
        #endregion

        public override void Initialize(Vector2 position)
        {
            base.Initialize(position);
            title = "Show Sprite In Slot";

            var inputPort = InstantiatePort(Orientation.Horizontal, Direction.Input, Port.Capacity.Multi, typeof(float));
            inputPort.portName = "Input"; inputContainer.Add(inputPort);

            var outputPort = InstantiatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Multi, typeof(float));
            outputPort.portName = "Next"; outputContainer.Add(outputPort);

            spriteField = new ObjectField("Sprite") { objectType = typeof(Sprite), allowSceneObjects = false };
            spriteField.RegisterValueChangedCallback(evt => { CharacterSprite = evt.newValue as Sprite; UpdatePreview(); });
            mainContainer.Add(spriteField);

            slotDropdown = new DropdownField("Slot", new System.Collections.Generic.List<string>(SlotDisplayNames), SlotDisplayNames[0]);
            slotDropdown.RegisterValueChangedCallback(evt => {
                int newIndex = System.Array.FindIndex(SlotDisplayNames, s => s == evt.newValue);
                if (newIndex >= 0) SelectedSlotIndex = newIndex;
            });
            mainContainer.Add(slotDropdown);

            AddColorCorrectionUI();

            previewImage = new Image { style = { width = 100, height = 100, marginTop = 10, marginBottom = 5, alignSelf = Align.Center, backgroundColor = new StyleColor(new Color(0.2f, 0.2f, 0.2f, 1f)) } };
            mainContainer.Add(previewImage);

            RefreshExpandedState();
            RefreshPorts();
            capabilities |= Capabilities.Deletable;
            SetPosition(new Rect(position, new Vector2(280, 420)));
        }

        private void AddColorCorrectionUI()
        {
            var header = new Label("Color Correction") { style = { unityFontStyleAndWeight = FontStyle.Bold, marginTop = 10, marginBottom = 5 } };
            mainContainer.Add(header);

            // ИСПРАВЛЕНО: Используем деструктуризацию (решает CS0029)
            (hueSlider, hueField) = CreateSlider("Hue", -180f, 180f, Hue, 1, (v) => { Hue = v; UpdatePreview(); });
            (satSlider, satField) = CreateSlider("Saturation", -1f, 1f, Saturation, 2, (v) => { Saturation = v; UpdatePreview(); });
            (brightSlider, brightField) = CreateSlider("Brightness", -1f, 1f, Brightness, 2, (v) => { Brightness = v; UpdatePreview(); });

            var resetBtn = new Button(() => {
                Hue = 0f; Saturation = 0f; Brightness = 0f;
                hueSlider.SetValueWithoutNotify(0f); satSlider.SetValueWithoutNotify(0f); brightSlider.SetValueWithoutNotify(0f);
                hueField.SetValueWithoutNotify(0f); satField.SetValueWithoutNotify(0f); brightField.SetValueWithoutNotify(0f);
                UpdatePreview();
            })
            { text = "Reset Color", style = { marginTop = 5 } };
            mainContainer.Add(resetBtn);
        }

        private (Slider slider, FloatField field) CreateSlider(
    string label, float min, float max, float startValue, int decimals, System.Action<float> onChanged)
        {
            var row = new VisualElement { style = { flexDirection = FlexDirection.Row, marginBottom = 4 } };

            var slider = new Slider(min, max)
            {
                value = startValue,
                style = { flexGrow = 1, marginRight = 5 }
            };

            var field = new FloatField
            {
                value = startValue,
                style = { width = 50 },
                formatString = $"F{decimals}"
            };

            // Безопасный захват локальных переменных (решает CS1628)
            slider.RegisterValueChangedCallback(evt =>
            {
                field.SetValueWithoutNotify(evt.newValue);
                onChanged(evt.newValue);
            });

            field.RegisterValueChangedCallback(evt =>
            {
                slider.SetValueWithoutNotify(Mathf.Clamp(evt.newValue, min, max));
                onChanged(evt.newValue);
            });

            row.Add(new Label(label) { style = { width = 80 } });
            row.Add(slider);
            row.Add(field);
            mainContainer.Add(row);

            return (slider, field); // Возвращаем кортеж
        }

        private void UpdatePreview()
        {
            if (previewImage == null) return;
            if (CharacterSprite != null)
            {
                if (NeedsColorCorrection(Hue, Saturation, Brightness))
                {
                    Sprite corrected = DialogueSystem.SpriteColorCorrection.ApplyColorCorrection(CharacterSprite, Hue, Saturation, Brightness);
                    previewImage.image = corrected?.texture ?? CharacterSprite.texture;
                }
                else
                {
                    previewImage.image = CharacterSprite.texture;
                }
            }
            else previewImage.image = null;
        }

        private bool NeedsColorCorrection(float h, float s, float b) =>
            Mathf.Abs(h) > 0.01f || Mathf.Abs(s) > 0.01f || Mathf.Abs(b) > 0.01f;

        #region Сериализация
        [System.Serializable]
        private class ShowSpriteInSlotSerializedData
        {
            public string SpriteGuid; public int SlotIndex;
            public float Hue, Saturation, Brightness;
        }

        public override string SerializeNodeData()
        {
            string spriteGuid = CharacterSprite != null ? AssetDatabaseHelper.GetAssetGuid(CharacterSprite) : "";
            var data = new ShowSpriteInSlotSerializedData
            {
                SpriteGuid = spriteGuid,
                SlotIndex = SelectedSlotIndex,
                Hue = Hue,
                Saturation = Saturation,
                Brightness = Brightness
            };
            return JsonUtility.ToJson(data);
        }

        public override void DeserializeNodeData(string jsonData)
        {
            if (string.IsNullOrEmpty(jsonData)) return;
            var data = JsonUtility.FromJson<ShowSpriteInSlotSerializedData>(jsonData);
            if (!string.IsNullOrEmpty(data.SpriteGuid)) CharacterSprite = AssetDatabaseHelper.LoadAssetFromGuid<Sprite>(data.SpriteGuid);
            SelectedSlotIndex = Mathf.Clamp(data.SlotIndex, 0, 3);

            // === ИСПРАВЛЕНИЕ: Загрузка значений из JSON ===
            Hue = data.Hue;
            Saturation = data.Saturation;
            Brightness = data.Brightness;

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
        #endregion
    }
}